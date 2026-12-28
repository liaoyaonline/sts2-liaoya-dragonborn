using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔的瘦身版战斗立绘（不使用 Spine）：
/// 按形态切换三阶段贴图（stage0 半龙人 / stage1 半人半龙悬空 / stage2 红龙），
/// 自带待机浮动、攻击冲刺、施法脉冲、受击震动与变身过渡动画。
/// 攻击/防御动作与台词按当前形态叠加在原有动作之上；形态无法判断时记录日志并回退原表现。
/// </summary>
public partial class DragonbornVisuals : NCreatureVisuals
{
    internal const string ClawStrikeTrigger = "DragonbornClawStrike";
    internal const string BreathCardTrigger = "DragonbornBreathCard";
    internal const float Stage2Boost = 1.15f;
    private const double LightFlameDuration = 0.35;
    private const double HeavyFlameDuration = 0.55;
    private const double GroundBurnDuration = 1.5;
    private const double ShieldDuration = 0.85;
    private const double HeavyShieldDuration = 1.15;
    private const long BlockFxCooldownMs = 320;

    private Node2D? _root;
    private Sprite2D? _sprite;
    private DragonbornRig2D? _rig0;
    private DragonbornRig2D? _rig1;
    private DragonbornRig2D? _rig2;
    private DragonbornRig2D? _activeRig;
    private bool _rigActive;
    private bool _boundsReady;
    private Control? _bounds;
    private Marker2D? _intent;
    private Marker2D? _center;
    private Tween? _idleTween;
    private DragonbornClipPlayer? _clipPlayer;
    private int _stage = -1;
    private long _lastVoiceMsec = -1;
    private long _lastBlockFxMsec = -1;

    public override void _Ready()
    {
        BuildNodes();
        _clipPlayer = DragonbornClipPlayer.TryCreate(this, _rig0, _rig1, _rig2);
        base._Ready();
        TreeExiting += CancelTransition;

        int stage = 0;
        try
        {
            if (GetParent() is NCreature nc && nc.Entity != null)
                stage = DragonbornRules.GetStage(nc.Entity);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("visuals stage sync failed: " + e.Message);
        }
        SetStage(stage, false);
        _boundsReady = true;
    }

    private void BuildNodes()
    {
        _root = new Node2D { Name = "Visuals" };
        _sprite = new Sprite2D { Name = "DragonSprite", Centered = true };
        _transitionPivot = new Node2D { Name = "TransformPose" };
        _transitionPivot.AddChild(_sprite);
        _root.AddChild(_transitionPivot);
        AddChild(_root);
        _root.Owner = this;
        _root.UniqueNameInOwner = true;

        _bounds = new Control { Name = "Bounds", MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_bounds);
        _bounds.Owner = this;
        _bounds.UniqueNameInOwner = true;

        _intent = new Marker2D { Name = "IntentPos", Position = new Vector2(0, -320) };
        AddChild(_intent);
        _intent.Owner = this;
        _intent.UniqueNameInOwner = true;

        _center = new Marker2D { Name = "CenterPos", Position = new Vector2(0, -160) };
        AddChild(_center);
        _center.Owner = this;
        _center.UniqueNameInOwner = true;

        var form = new Control { Name = "FormVfx", MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(form);
        form.Owner = this;
        form.UniqueNameInOwner = true;

        _rig0 = CreateRig(DragonbornRigConfigs.Stage0, "Stage0Rig");
        _rig1 = CreateRig(DragonbornRigConfigs.Stage1, "Stage1Rig");
        _rig2 = CreateRig(DragonbornRigConfigs.Stage2, "Stage2Rig");
    }

    private DragonbornRig2D? CreateRig(RigConfig cfg, string name)
    {
        try
        {
            var rig = new DragonbornRig2D(cfg) { Name = name };
            _transitionPivot!.AddChild(rig);
            rig.Build();
            rig.Visible = false;
            rig.SetProcess(false);
            return rig;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"rig init failed ({name}): {e.Message}");
            return null;
        }
    }

    private void ApplyStageArt(int stage)
    {
        if (_sprite == null || _root == null) return;
        Texture2D? tex = DragonArt.Load("characters/stage" + stage);
        tex ??= DragonArt.Load("characters/stage0");
        _sprite.Texture = tex;
        Vector2 size = tex?.GetSize() ?? new Vector2(560, 760);

        float targetH = stage >= 2 ? 335f : (stage == 1 ? 345f : 320f);
        float scale = targetH / Math.Max(1f, size.Y);
        if (size.X * scale > 540f) scale = 540f / size.X;
        float w = size.X * scale;
        float h = size.Y * scale;
        float lift = stage == 1 ? 72f : 0f;

        // Enlarge the hybrid art about its existing foot line, not the game-facing Bounds.
        // The final dragon grows its art and game-facing Bounds together by Stage2Boost.
        float artScale = scale * (stage == 1 ? 1.10f : 1f) * (stage == 2 ? Stage2Boost : 1f);
        float artHeight = size.Y * artScale;
        _sprite.Scale = Vector2.One * artScale;
        _sprite.Position = new Vector2(0f, -artHeight / 2f - lift);

        // 三形态优先使用 2D 骨骼立绘；部件缺失时回退到该形态的整张贴图
        DragonbornRig2D? rig = stage == 0 ? _rig0 : stage == 1 ? _rig1 : _rig2;
        bool rigActive = rig != null && rig.PartsOk;
        _rigActive = rigActive;
        _activeRig = rigActive ? rig : null;
        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            bool on = rigActive && ReferenceEquals(r, rig);
            r.Visible = on;
            r.SetProcess(on);
            if (on) r.Place(artScale, lift, size);
        }
        if (_sprite != null) _sprite.Visible = !rigActive;
        ModEntry.Logger.Info($"stage {stage} visuals: rigActive={rigActive}, rigCreated={rig != null}, partsOk={rig?.PartsOk}");
        float markerH = stage == 2 ? artHeight : h;
        if (_intent != null) _intent.Position = new Vector2(0f, -markerH - lift - 22f);
        if (_center != null) _center.Position = new Vector2(0f, -markerH / 2f - lift);
        if (_bounds != null)
        {
            float boundsScale = stage == 2 ? Stage2Boost : 1f;
            float boundsW = w * boundsScale;
            float boundsH = h * boundsScale;
            _bounds.Position = new Vector2(-boundsW / 2f, -boundsH - lift);
            _bounds.Size = new Vector2(boundsW, boundsH);
        }
        RefreshCreatureBounds(stage == 2);
        StartIdle();
    }

    private static readonly System.Reflection.FieldInfo? BlockTweenField = AccessTools.Field(typeof(NHealthBar), "_blockTween");
    private static readonly System.Reflection.FieldInfo? BlockHomeField = AccessTools.Field(typeof(NHealthBar), "_originalBlockPosition");

    private static void SettleBlockBeforeDragonResize(NCreature creature)
    {
        var bar = creature.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar")?.GetNodeOrNull<NHealthBar>("%HealthBar");
        if (bar == null || BlockTweenField?.GetValue(bar) is not Tween tween ||
            !GodotObject.IsInstanceValid(tween) || !tween.IsRunning() ||
            BlockHomeField?.GetValue(bar) is not Vector2 home ||
            bar.GetNodeOrNull<Control>("%BlockContainer") is not { } shield) return;

        // The live tween writes both axes towards the old bounds. Settle before the game records the new home.
        tween.Kill();
        shield.Position = home;
        Color color = shield.Modulate;
        color.A = 1f;
        shield.Modulate = color;
    }

    private void RefreshCreatureBounds(bool enteringRedDragon)
    {
        if (!_boundsReady) return;
        try
        {
            if (GetParent() is not NCreature creature || !creature.IsInsideTree()) return;
            var update = AccessTools.Method(typeof(NCreature), "UpdateBounds", new[] { typeof(Node) });
            if (update == null)
            {
                ModEntry.Logger.Warn("NCreature.UpdateBounds not found");
                return;
            }
            if (enteringRedDragon) SettleBlockBeforeDragonResize(creature);
            update.Invoke(creature, new object[] { this });
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("bounds refresh failed: " + e.Message);
        }
    }

    private void StartIdle()
    {
        if (_root == null) return;
        _idleTween?.Kill();
        _root.Position = Vector2.Zero;
        if (_clipPlayer != null && _transitionTween == null && _clipPlayer.Current != DragonbornClipPlayer.Dead)
            _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Idle);
        if (_rigActive) return; // 第二形态骨骼立绘自带悬浮呼吸动画
        _idleTween = _root.CreateTween().SetLoops();
        float dy = _stage >= 1 ? 14f : 5f;
        float dur = _stage >= 1 ? 1.7f : 1.2f;
        _idleTween.TweenProperty(_root, "position:y", -dy, dur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _idleTween.TweenProperty(_root, "position:y", dy * 0.35f, dur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    /// <summary>由 NCreature.SetAnimationTrigger 转发：攻击/施法/受击/死亡动作。</summary>
    public void PlayTrigger(string trigger)
    {
        if (_root == null) return;
        try
        {
            bool clawCard = trigger == ClawStrikeTrigger;
            bool breathCard = trigger == BreathCardTrigger;
            if (clawCard || breathCard || trigger == "Attack")
            {
                // CreatureCmd plays the default sound only for its stock Attack trigger.
                if ((clawCard || breathCard) && GetParent() is NCreature nc && nc.Entity.Player is { } player)
                    SfxCmd.Play(player.Character.AttackSfx);
                var stage = ResolveActionStage("Attack");
                if (stage.HasValue)
                {
                    if (clawCard)
                    {
                        _clipPlayer?.Play(DragonbornClipPlayer.Claw);
                        PlayClawCard(stage.Value);
                    }
                    else if (breathCard)
                    {
                        _clipPlayer?.Play(DragonbornClipPlayer.Breath);
                        PlayStageAttackFx(stage.Value, showGroundFire: false);
                        _activeRig?.PulseMouthGlow(0.9f);
                        if (_clipPlayer == null) _activeRig?.PlayAction(DragonRigAction.Attack);
                    }
                    else
                    {
                        _clipPlayer?.Play(DragonbornClipPlayer.Attack);
                        PlayStageAttackFx(stage.Value, showGroundFire: true);
                        if (_clipPlayer == null) _activeRig?.PlayAction(DragonRigAction.Attack);
                    }
                    PlayVoiceLine(attack: true);
                }
                if (_clipPlayer == null) PlayAttackDash();
                return;
            }

            switch (trigger)
            {
                case "Idle":
                {
                    if (_clipPlayer != null)
                    {
                        if (_transitionTween == null) _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Idle);
                    }
                    else if (_rigActive) _activeRig?.ResetPose();
                    break;
                }
                case "Cast":
                case "PowerUp":
                {
                    string clip = trigger == "Cast" ? DragonbornClipPlayer.Cast : DragonbornClipPlayer.PowerUp;
                    if (_clipPlayer != null) _clipPlayer.PlayIfNotCurrent(clip);
                    else
                    {
                        if (_rigActive) _activeRig?.PlayAction(DragonRigAction.Cast);
                        var tw = _root.CreateTween();
                        tw.TweenProperty(_root, "scale", new Vector2(1.12f, 1.12f), 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                        tw.TweenProperty(_root, "scale", Vector2.One, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
                    }
                    break;
                }
                case "Hit":
                case "Hurt":
                {
                    if (_clipPlayer != null) _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Hit);
                    else
                    {
                        if (_rigActive) _activeRig?.PlayAction(DragonRigAction.Hurt);
                        var tw = _root.CreateTween();
                        tw.TweenProperty(_root, "position:x", -14f, 0.06);
                        tw.TweenProperty(_root, "position:x", 0f, 0.14);
                    }
                    break;
                }
                case "Dead":
                {
                    if (_clipPlayer != null) _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Dead);
                    else
                    {
                        if (_rigActive) _activeRig?.PlayAction(DragonRigAction.Death);
                        var tw = _root.CreateTween();
                        tw.SetParallel(true);
                        tw.TweenProperty(_root, "modulate:a", 0f, 0.45);
                        tw.TweenProperty(_root, "rotation_degrees", -18f, 0.45);
                    }
                    break;
                }
                case "Revive":
                {
                    if (_clipPlayer != null) _clipPlayer.Play(DragonbornClipPlayer.Revive);
                    break;
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("trigger fx failed: " + e.Message);
        }
    }

    /// <summary>防御动作：由玩家龙裔获得格挡时触发。</summary>
    public void PlayBlock()
    {
        if (_root == null) return;
        try
        {
            long now = (long)Time.GetTicksMsec();
            if (_lastBlockFxMsec >= 0 && now - _lastBlockFxMsec < BlockFxCooldownMs) return;
            var stage = ResolveActionStage("Block");
            if (!stage.HasValue) return;
            _lastBlockFxMsec = now;
            PlayStageBlockFx(stage.Value);
            PlayVoiceLine(attack: false);
            if (_clipPlayer != null) _clipPlayer.Play(DragonbornClipPlayer.Block);
            else if (_rigActive) _activeRig?.PlayAction(DragonRigAction.Block);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("block fx failed: " + e.Message);
        }
    }

    private void PlayAttackDash()
    {
        if (_root == null) return;
        var tw = _root.CreateTween();
        tw.TweenProperty(_root, "position:x", 64f, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(_root, "position:x", 0f, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
    }

    private int? ResolveActionStage(string action)
    {
        try
        {
            if (GetParent() is NCreature nc && nc.Entity != null)
            {
                int stage = DragonbornRules.GetStage(nc.Entity);
                // 在旧形态尚未退出时，攻击特效跟随画面上的嘴部/手部；战斗结算仍使用真实形态。
                if (stage >= 0 && stage <= 2) return _transitionTween != null ? _stage : stage;
                ModEntry.Logger.Warn($"dragonborn stage invalid ({stage}) for {action}; falling back to default animation.");
                return null;
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"cannot determine dragonborn stage for {action}: {e.Message}; falling back to default animation.");
            return null;
        }
        ModEntry.Logger.Warn($"cannot determine dragonborn stage for {action}; falling back to default animation.");
        return null;
    }

    private void PlayVoiceLine(bool attack)
    {
        long now = (long)Time.GetTicksMsec();
        double minMs = Math.Max(0.0, DragonbornVoice.MinIntervalSeconds * 1000.0);
        if (_lastVoiceMsec >= 0 && now - _lastVoiceMsec < minMs) return;
        _lastVoiceMsec = now;
        var speaker = (GetParent() as NCreature)?.Entity;
        DragonbornVoice.PlayLine(speaker, attack);
    }

    // ---------------- 三形态攻击表现 ----------------

    private void PlayClawCard(int stage)
    {
        if (_clipPlayer == null)
            _activeRig?.PlayAction(stage == 0 ? DragonRigAction.Attack : DragonRigAction.Claw);
        double strikeAt = stage switch
        {
            2 => DragonbornRigConfigs.DragonClawFxAt,
            1 => DragonbornRigConfigs.HybridClawFxAt,
            _ => 0.075
        };
        var tween = CreateTween();
        tween.TweenInterval(strikeAt);
        tween.TweenCallback(Callable.From(() =>
        {
            if (_transitionDead || _stage != stage || _root == null) return;
            Vector2 source = stage switch { 2 => new(622f, 437f), 1 => new(444f, 443f), _ => new(484f, 225f) };
            Vector2 anchor = _activeRig?.BoneAnchorGlobal(stage == 2 ? "fore_r" : "arm_r", source)
                ?? _root.ToGlobal((_center?.Position ?? Vector2.Zero) + new Vector2(stage == 0 ? 26f : 54f, -8f));
            // Freeze the origin outside the dashing visual root; the lit trail hangs in the air.
            DragonbornFireClaw.Play(this, anchor, stage);
        }));
    }

    private void PlayStageAttackFx(int stage, bool showGroundFire)
    {
        if (_root == null || _sprite == null) return;
        Vector2 center = _center?.Position ?? new Vector2(0f, -160f);
        switch (stage)
        {
            case 0:
                PlayClawSlash(new Vector2(center.X + 26f, center.Y - 12f), guard: false);
                break;
            case 1:
                PlayFlameStream(1);
                break;
            case 2:
                PlayFlameStream(2);
                if (showGroundFire) PlayGroundBurn(MouthPosition(2));
                break;
        }
    }

    // ---------------- 三形态防御表现 ----------------

    private void PlayStageBlockFx(int stage)
    {
        if (_root == null) return;
        Vector2 center = _center?.Position ?? new Vector2(0f, -160f);
        switch (stage)
        {
            case 0:
                PlayClawSlash(new Vector2(center.X + 28f, center.Y - 8f), guard: true);
                break;
            case 1:
                PlayFlameShield(center, heavy: false);
                break;
            case 2:
                PlayFlameShield(center, heavy: true);
                break;
        }
    }

    // ---------------- 程序化特效 ----------------

    private void PlayClawSlash(Vector2 center, bool guard)
    {
        if (_root == null) return;
        var fx = new Node2D { Position = center, ZIndex = 70 };
        _root.AddChild(fx);
        for (int i = 0; i < 3; i++)
        {
            float y = (i - 1) * 22f;
            var pts = new Vector2[]
            {
                new Vector2(-18f, y + 28f),
                new Vector2(38f, y + 8f),
                new Vector2(94f, y - 10f),
                new Vector2(154f, y - 20f)
            };
            var line = new Line2D
            {
                Points = pts,
                DefaultColor = i == 1 ? new Color(1f, 0.82f, 0.48f, 0.95f) : new Color(1f, 0.35f, 0.15f, 0.85f),
                Width = i == 1 ? 10f : 7f,
                ZIndex = 70
            };
            fx.AddChild(line);
        }
        fx.Scale = guard ? new Vector2(0.65f, 0.8f) : new Vector2(0.45f, 0.65f);
        fx.Modulate = new Color(1f, 1f, 1f, 0f);
        var tw = fx.CreateTween();
        tw.TweenProperty(fx, "scale", guard ? new Vector2(1.05f, 1.0f) : new Vector2(1.25f, 1.15f), 0.1)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.Parallel().TweenProperty(fx, "modulate:a", 1f, 0.06);
        tw.TweenInterval(guard ? 0.28 : 0.12);
        tw.TweenProperty(fx, "modulate:a", 0f, guard ? 0.2 : 0.16);
        tw.TweenCallback(Callable.From(() => fx.QueueFree()));
    }

    /// <summary>嘴部世界坐标：按当前形态贴图尺寸/缩放把贴图上的嘴部像素换算到立绘局部坐标。</summary>
    private Vector2 MouthPosition(int stage)
    {
        if (_sprite?.Texture == null) return new Vector2(40f, -280f);
        Vector2 tex = _sprite.Texture.GetSize();
        Vector2 local = stage >= 2 ? new Vector2(528f, 122f) : new Vector2(388f, 247f);
        Vector2 point = _sprite.Position + (local - tex * 0.5f) * _sprite.Scale;
        return _transitionPivot == null ? point : _transitionPivot.Transform * point;
    }

    private void PlayFlameStream(int stage)
    {
        if (_root == null) return;
        bool heavy = stage >= 2;
        Vector2 mouth = MouthPosition(stage);
        var fx = new DragonbornFireBreath
        {
            Name = "DragonFireBreath",
            Heavy = heavy,
            DirectionDeg = heavy ? 4f : -2f,
            // 第二、第三形态射程整体 ×1.5：火舌主干与飞散火团/火星同步延长，时长与密度不变
            Length = (heavy ? 390f : 270f) * 1.5f,
            EmitTime = heavy ? 0.55 : 0.42,
            TotalTime = heavy ? 1.05 : 0.88,
            ParticleSpeedScale = 1.5f,
            Position = mouth,
            ZIndex = 12,
            // 只跟随嘴部位置；喷射方向仍是固定的 DirectionDeg，已喷出的粒子由特效内部留在世界原位
            FollowMouth = () => BreathMouthGlobal(stage),
        };
        _root.AddChild(fx);
        ModEntry.Logger.Info($"fire breath fx spawned: stage {stage}, heavy={heavy}, mouth=({mouth.X:0.#},{mouth.Y:0.#})");
    }

    /// <summary>当前帧嘴部的全局坐标：优先取骨骼头部锚点（随呼吸/攻击动画与前冲移动），回退到贴图换算位置。</summary>
    private Vector2 BreathMouthGlobal(int stage)
    {
        Vector2 source = stage >= 2 ? new Vector2(528f, 122f) : new Vector2(388f, 247f);
        if (_activeRig != null && _activeRig.PartsOk)
        {
            if (_activeRig.BoneAnchorGlobal("head", source) is { } anchor) return anchor;
        }
        return _root != null ? _root.ToGlobal(MouthPosition(stage)) : source;
    }

    private void PlayGroundBurn(Vector2 mouth)
    {
        if (_root == null) return;
        var fx = new DragonbornGroundFire
        {
            Name = "DragonGroundFire",
            RadiusX = 115f,
            Duration = (float)GroundBurnDuration + 0.2f,
            Position = new Vector2(mouth.X + 262f, -4f),
            ZIndex = 11
        };
        _root.AddChild(fx);
    }

    private void PlayFlameShield(Vector2 center, bool heavy)
    {
        if (_root == null) return;
        var fx = new Node2D { Position = center, ZIndex = 65, Scale = new Vector2(0.82f, 0.82f) };
        _root.AddChild(fx);
        float radius = heavy ? 138f : 112f;

        fx.AddChild(new Polygon2D
        {
            Polygon = CirclePoints(radius, 32),
            Color = heavy ? new Color(1f, 0.36f, 0.08f, 0.25f) : new Color(1f, 0.62f, 0.22f, 0.14f),
            ZIndex = 65
        });
        var ring = new Line2D
        {
            Points = RingPoints(radius, 36),
            DefaultColor = heavy ? new Color(1f, 0.48f, 0.12f, 0.9f) : new Color(1f, 0.72f, 0.32f, 0.62f),
            Width = heavy ? 10f : 5f,
            ZIndex = 66
        };
        fx.AddChild(ring);
        if (heavy)
        {
            fx.AddChild(new Line2D
            {
                Points = RingPoints(radius * 0.82f, 36),
                DefaultColor = new Color(1f, 0.86f, 0.42f, 0.55f),
                Width = 4f,
                ZIndex = 66
            });
        }

        double duration = heavy ? HeavyShieldDuration : ShieldDuration;
        var tw = fx.CreateTween().SetParallel(true);
        tw.TweenProperty(fx, "scale", Vector2.One, 0.1).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(fx, "modulate:a", 0f, 0.28).SetDelay(Math.Max(0.05, duration - 0.28));
        tw.Chain().TweenCallback(Callable.From(() => fx.QueueFree()));

        if (heavy) PlayLavaDrips(fx, radius, duration);
    }

    private void PlayLavaDrips(Node2D shield, float radius, double duration)
    {
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Pi * (0.18f + i * 0.16f);
            var pos = new Vector2(Mathf.Cos(a) * radius * 0.78f, Mathf.Sin(a) * radius * 0.78f);
            var drop = MakePolygon(shield, CirclePoints(5f + (i % 2) * 2f, 8),
                new Color(1f, 0.3f, 0.05f, 0.9f), pos, 67);
            var dt = drop.CreateTween().SetParallel(true);
            dt.TweenProperty(drop, "position:y", pos.Y + 46f + i * 7f, duration * 0.85)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            dt.TweenProperty(drop, "modulate:a", 0f, duration * 0.85);
            dt.Chain().TweenCallback(Callable.From(() => drop.QueueFree()));
        }
    }

    private float SpriteHeight()
    {
        if (_sprite == null) return 320f;
        Vector2 texSize = _sprite.Texture?.GetSize() ?? new Vector2(560f, 760f);
        return Math.Max(1f, texSize.Y * _sprite.Scale.Y);
    }

    private static Vector2[] CirclePoints(float radius, int segments)
    {
        var pts = new Vector2[segments];
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.Tau * i / segments;
            pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
        }
        return pts;
    }

    private static Vector2[] RingPoints(float radius, int segments)
    {
        var pts = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.Tau * i / segments;
            pts[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
        }
        return pts;
    }

    private static Polygon2D MakePolygon(Node2D parent, Vector2[] points, Color color, Vector2 position, int zIndex)
    {
        var poly = new Polygon2D { Polygon = points, Color = color, Position = position, ZIndex = zIndex };
        parent.AddChild(poly);
        return poly;
    }
}

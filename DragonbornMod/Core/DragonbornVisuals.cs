using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔的瘦身版战斗立绘（不使用 Spine）：
/// 按形态切换三阶段贴图（stage0 半龙人 / stage1 红龙魔悬空 / stage2 红龙），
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
    private const long BlockFxCooldownMs = 320;

    private Node2D? _root;
    private Sprite2D? _sprite;
    private DragonbornRig2D? _rig0;
    private DragonbornRig2D? _rig1;
    private DragonbornRig2D? _rig2;
    private DragonbornRig2D? _rig2g;
    private DragonbornRig2D? _activeRig;
    private bool _rigActive;
    private bool _glideActive;
    private float _standArtScale = 1f;
    private float _standLift;
    private Vector2 _standTexSize = new Vector2(800f, 600f);
    private bool _boundsReady;
    private Control? _bounds;
    private Marker2D? _intent;
    private Marker2D? _center;
    private Tween? _idleTween;
    private DragonbornClipPlayer? _clipPlayer;
    private int _stage = -1;
    private long _lastVoiceMsec = -1;
    private long _lastBlockFxMsec = -1;
    private AnimatedSprite2D? _flySprite;
    private bool _flyReady;
    private bool _flyActive;
    private Vector2 _flyBasePos;
    private float _flyBaseScale = 1f;
    private Tween? _flyTween;
    private const float FlyFps = 12f;
    private const int FlyMaxFrames = 64;


    public override void _Ready()
    {
        BuildNodes();
        _clipPlayer = DragonbornClipPlayer.TryCreate(this, _rig0, _rig1, _rig2, _rig2b);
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
        BuildGroundShadow();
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
        _rig2g = CreateRig(DragonbornRigConfigs.Stage2Glide, "Stage2GlideRig");
        _rig2b = CreateRig(DragonbornRigConfigs.Stage2Guard, "Stage2GuardRig");
        BuildFlyFrames();
    }

    /// <summary>红龙魔（stage1）整身扇翅帧动画：读 characters/fly/fly_00..NN；缺帧时自动回退骨骼立绘。</summary>
    private void BuildFlyFrames()
    {
        try
        {
            var frames = new SpriteFrames();
            frames.AddAnimation("fly");
            int count = 0;
            for (int i = 0; i < FlyMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/fly/fly_" + i.ToString("00"));
                if (tex == null) break;
                frames.AddFrame("fly", tex);
                count++;
            }
            if (count < 2) return;
            frames.SetAnimationSpeed("fly", FlyFps);
            frames.SetAnimationLoop("fly", true);
            _flySprite = new AnimatedSprite2D
            {
                Name = "FlyFrames",
                SpriteFrames = frames,
                Animation = "fly",
                Centered = false,
                Visible = false,
            };
            _transitionPivot!.AddChild(_flySprite);
            _flyReady = true;
            ModEntry.Logger.Info($"stage1 fly frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("fly frames init failed: " + e.Message);
        }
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
        ResetGuardStateForStageArt();
        Texture2D? tex = DragonArt.Load("characters/stage" + stage);
        tex ??= DragonArt.Load("characters/stage0");
        _sprite.Texture = tex;
        Vector2 size = tex?.GetSize() ?? new Vector2(560, 760);

        float targetH = stage >= 2 ? 335f : (stage == 1 ? 345f : 320f);
        float scale = targetH / Math.Max(1f, size.Y);
        // 红龙魔帧画布两侧为透明留白：宽度限幅按原 602 设计宽计算，避免加宽画布把角色整体缩小
        float clampW = stage == 1 && _flyReady ? 602f : size.X;
        if (clampW * scale > 540f) scale = 540f / clampW;
        float w = size.X * scale;
        float h = size.Y * scale;
        float lift = stage == 1 ? 72f : 0f;

        // Enlarge the hybrid art about its existing foot line, not the game-facing Bounds.
        // The final dragon grows its art and game-facing Bounds together by Stage2Boost.
        float artScale = scale * (stage == 1 ? 1.10f : 1f) * (stage == 2 ? Stage2Boost : 1f);
        float artHeight = size.Y * artScale;
        _sprite.Scale = Vector2.One * artScale;
        _sprite.Position = new Vector2(0f, -artHeight / 2f - lift);
        _standArtScale = artScale;
        _standLift = lift;
        _standTexSize = size;

        // 红龙魔（stage1）优先使用整身帧动画（熔岩翼龙）；缺帧时回退骨骼立绘。
        bool flyActive = stage == 1 && _flyReady && _flySprite != null;
        _flyActive = flyActive;
        // 三形态优先使用 2D 骨骼立绘；部件缺失时回退到该形态的整张贴图
        DragonbornRig2D? rig = stage == 0 ? _rig0 : stage == 1 ? _rig1 : _rig2;
        bool rigActive = rig != null && rig.PartsOk && !flyActive;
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
        if (_flySprite != null)
        {
            _flyTween?.Kill();
            _flyTween = null;
            _flySprite.Visible = flyActive;
            if (flyActive)
            {
                _flySprite.Scale = Vector2.One * artScale;
                _flyBaseScale = artScale;
                _flyBasePos = new Vector2(-size.X * artScale * 0.5f, -size.Y * artScale - lift);
                _flySprite.Position = _flyBasePos;
                _flySprite.Modulate = Colors.White;
                _flySprite.Frame = 0;
                _flySprite.Play("fly");
            }
            else _flySprite.Stop();
        }
        // 平飞滑翔形态只在变身飞行段由 EnterGlideRig 启用
        if (_rig2g != null)
        {
            _rig2g.Visible = false;
            _rig2g.SetProcess(false);
        }
        if (_sprite != null) _sprite.Visible = !rigActive && !flyActive;
        ModEntry.Logger.Info($"stage {stage} visuals: rigActive={rigActive}, rigCreated={rig != null}, partsOk={rig?.PartsOk}");
        float markerH = stage == 2 ? artHeight : h;
        if (_intent != null) _intent.Position = new Vector2(0f, -markerH - lift - 22f);
        if (_center != null) _center.Position = new Vector2(0f, -markerH / 2f - lift);
        if (_bounds != null)
        {
            float boundsScale = stage == 2 ? Stage2Boost : 1f;
            float boundsW = w * boundsScale;
            // 红龙魔帧画布加宽只用于两侧透明留白，游戏内 Bounds 仍按原 602 宽基准，不改变血条/点击范围
            if (stage == 1 && flyActive) boundsW *= 602f / Math.Max(1f, size.X);
            float boundsH = h * boundsScale;
            _bounds.Position = new Vector2(-boundsW / 2f, -boundsH - lift);
            _bounds.Size = new Vector2(boundsW, boundsH);
        }
        RefreshCreatureBounds(stage == 2);
        StartIdle();
        ApplyGroundShadow(ShadowFormForState(), _transitionTween != null ? 0.40f : 0f);
        // 进入第三形态时若已有格挡值（非变身演出/滑翔中），直接进入格挡形态；演出中由 FinishTransition 补判
        if (stage == 2 && _transitionTween == null && !_glideActive && OwnerBlockValue() > 0 && GuardRigReady)
            EnterGuardForm(false);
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
        if (_clipPlayer != null && _transitionTween == null)
            _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Idle);
        if (_flyActive)
        {
            if (_flySprite != null && !_flySprite.IsPlaying()) _flySprite.Play("fly");
            return; // 红龙魔整身帧动画自带悬浮扇翅
        }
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
            if (_flyActive) PlayFlyReaction(trigger, clawCard, breathCard);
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
                    // 不提供自定义死亡动作：只收拾掉变身/格挡等特殊状态，保持当前形态待机姿态交给游戏死亡暗幕
                    try
                    {
                        StopGuardTweenKeepingForm();
                        int deathStage = _stage;
                        if (GetParent() is NCreature nc && nc.Entity != null) deathStage = DragonbornRules.GetStage(nc.Entity);
                        SetStage(deathStage, false);
                    }
                    catch { CancelTransition(); }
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

    /// <summary>防御表现：第三形态（且格挡皮肤开启）播放熔岩盾；红龙魔（第二形态）播放“合翼成盾”肉身防御动作与翼盾火光；第一形态只按原开关播放防御台词。</summary>
    public void PlayBlock()
    {
        if (_root == null) return;
        try
        {
            // 第三形态获得格挡值即时切入四足格挡形态（过渡演出与旧熔岩盾/格挡动作叠加）
            try { NotifyBlockGainedForGuard(); }
            catch (Exception ge) { ModEntry.Logger.Warn("guard enter failed: " + ge.Message); }
            long now = (long)Time.GetTicksMsec();
            if (_lastBlockFxMsec >= 0 && now - _lastBlockFxMsec < BlockFxCooldownMs) return;
            var resolved = ResolveActionStage("Block");
            if (!resolved.HasValue) return;
            // 格挡外观始终跟随战斗真实形态，变身演出尚未落地时也和血条格挡条保持一致。
            int stage = resolved.Value;
            if (GetParent() is NCreature nc && nc.Entity != null)
                stage = DragonbornRules.GetStage(nc.Entity);
            _lastBlockFxMsec = now;
            if (DragonbornBlockStyle.Resolve(stage) == DragonbornBlockLook.Lava)
            {
                PlayStageBlockFx(stage);
                if (_clipPlayer != null) _clipPlayer.Play(DragonbornClipPlayer.Block);
                else if (_rigActive) _activeRig?.PlayAction(DragonRigAction.Block);
            }
            else if (stage == 1)
            {
                // 红龙魔：肉身合翼成盾，不走熔岩光盾；血条与格挡条保持原版蓝色。
                PlayStageWingGuardFx();
                if (_flyActive) PlayFlyBlockPulse();
                if (_clipPlayer != null) _clipPlayer.Play(DragonbornClipPlayer.Block);
                else if (_rigActive) _activeRig?.PlayAction(DragonRigAction.Block);
                _activeRig?.Kick(0.30f);
            }
            PlayVoiceLine(attack: false);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("block fx failed: " + e.Message);
        }
    }

    private void PlayFlyReaction(string trigger, bool clawCard, bool breathCard)
    {
        if (_flySprite == null) return;
        _flyTween?.Kill();
        Vector2 home = _flyBasePos;
        Vector2 s0 = Vector2.One * _flyBaseScale;
        if (trigger == "Attack" || clawCard || breathCard)
        {
            _flyTween = CreateTween();
            _flyTween.TweenProperty(_flySprite, "position", home + new Vector2(-12f, 0f), 0.07).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            _flyTween.TweenProperty(_flySprite, "position", home + new Vector2(58f, -4f), 0.09).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            _flyTween.TweenInterval(0.05);
            _flyTween.TweenProperty(_flySprite, "position", home, 0.24).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            return;
        }
        switch (trigger)
        {
            case "Cast":
            case "PowerUp":
                _flyTween = CreateTween();
                _flyTween.TweenProperty(_flySprite, "scale", s0 * 1.07f, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                _flyTween.TweenProperty(_flySprite, "scale", s0, 0.24).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
                break;
            case "Hit":
            case "Hurt":
                _flyTween = CreateTween();
                _flyTween.TweenProperty(_flySprite, "position", home + new Vector2(-16f, 3f), 0.06).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                _flyTween.TweenProperty(_flySprite, "position", home, 0.18).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
                break;
            case "Idle":
                _flySprite.Position = home;
                _flySprite.Scale = s0;
                _flySprite.Modulate = Colors.White;
                break;
        }
    }

    private void PlayFlyBlockPulse()
    {
        if (_flySprite == null || !_flyActive) return;
        _flyTween?.Kill();
        Vector2 s0 = Vector2.One * _flyBaseScale;
        _flyTween = CreateTween();
        _flyTween.TweenProperty(_flySprite, "scale", new Vector2(s0.X * 1.05f, s0.Y * 0.95f), 0.08).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _flyTween.TweenProperty(_flySprite, "scale", s0, 0.22).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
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
            Vector2 source = stage switch { 2 => _guardForm ? GuardClawPx : new(622f, 437f), 1 => new(444f, 443f), _ => new(484f, 225f) };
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
                // 一形态不再额外叠加三道直爪痕；龙息/攻击只保留动作与语音。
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
        Vector2 center = _guardForm ? GuardChestLocal() : (_center?.Position ?? new Vector2(0f, -160f));
        DragonbornFireShieldFx.Play(_root, center, stage);
    }

    /// <summary>红龙魔合翼格挡的翼盾火光：落点在双肩连线中点（胸口），随骨骼实际位置换算到立绘根坐标。</summary>
    private void PlayStageWingGuardFx()
    {
        if (_root == null) return;
        Vector2 center = _center?.Position ?? new Vector2(0f, -244f);
        if (_activeRig != null)
        {
            Vector2? left = _activeRig.BoneAnchorGlobal("wing_l", new Vector2(292f, 258f));
            Vector2? right = _activeRig.BoneAnchorGlobal("wing_r", new Vector2(410f, 300f));
            if (left.HasValue && right.HasValue)
                center = _root.ToLocal((left.Value + right.Value) * 0.5f) + new Vector2(0f, 42f);
        }
        DragonbornWingGuardFx.Play(_root, center);
    }

    // ---------------- 程序化特效 ----------------

    /// <summary>嘴部世界坐标：按当前形态贴图尺寸/缩放把贴图上的嘴部像素换算到立绘局部坐标。</summary>
    private Vector2 MouthPosition(int stage)
    {
        if (_guardForm && _rig2b != null)
        {
            if (_rig2b.BoneAnchorGlobal("head", GuardMouthPx) is { } mouthGlobal)
                return _root.ToLocal(mouthGlobal);
            Vector2 gp = _rig2b.Position + GuardMouthPx * _guardScale;
            return _transitionPivot == null ? gp : _transitionPivot.Transform * gp;
        }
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
        Vector2 source = stage >= 2
            ? (_glideActive ? new Vector2(GlideMouthX, GlideMouthY) : (_guardForm ? GuardMouthPx : new Vector2(528f, 122f)))
            : new Vector2(388f, 247f);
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

    private float SpriteHeight()
    {
        if (_sprite == null) return 320f;
        Vector2 texSize = _sprite.Texture?.GetSize() ?? new Vector2(560f, 760f);
        return Math.Max(1f, texSize.Y * _sprite.Scale.Y);
    }
}

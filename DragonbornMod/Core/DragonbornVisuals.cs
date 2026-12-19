using System;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔的瘦身版战斗立绘（不使用 Spine）：
/// 按形态切换三阶段贴图（stage0 半龙人 / stage1 半人半龙悬空 / stage2 红龙），
/// 自带待机浮动、攻击冲刺、施法脉冲、受击震动与变身爆闪动画。
/// 攻击/防御动作与台词按当前形态叠加在原有动作之上；形态无法判断时记录日志并回退原表现。
/// </summary>
public partial class DragonbornVisuals : NCreatureVisuals
{
    private const double LightFlameDuration = 0.35;
    private const double HeavyFlameDuration = 0.55;
    private const double GroundBurnDuration = 1.5;
    private const double ShieldDuration = 0.85;
    private const double HeavyShieldDuration = 1.15;
    private const long BlockFxCooldownMs = 320;

    private Node2D? _root;
    private Sprite2D? _sprite;
    private Control? _bounds;
    private Marker2D? _intent;
    private Marker2D? _center;
    private Tween? _idleTween;
    private int _stage = -1;
    private long _lastVoiceMsec = -1;
    private long _lastBlockFxMsec = -1;

    public override void _Ready()
    {
        BuildNodes();
        base._Ready();

        int stage = 0;
        try
        {
            if (GetParent() is NCreature nc && nc.Entity != null)
                stage = DragonbornRules.GetStage(nc.Entity);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] visuals stage sync failed: " + e.Message);
        }
        SetStage(stage, false);
    }

    private void BuildNodes()
    {
        _root = new Node2D { Name = "Visuals" };
        _sprite = new Sprite2D { Name = "DragonSprite", Centered = true };
        _root.AddChild(_sprite);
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
    }

    public void SetStage(int stage, bool animate)
    {
        stage = Math.Clamp(stage, 0, 2);
        if (stage == _stage) return;
        bool hadStage = _stage >= 0;
        _stage = stage;
        ApplyStageArt(stage);
        if (animate && hadStage) PlayTransformFx(stage);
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

        _sprite.Scale = Vector2.One * scale;
        _sprite.Position = new Vector2(0f, -h / 2f - lift);
        if (_intent != null) _intent.Position = new Vector2(0f, -h - lift - 22f);
        if (_center != null) _center.Position = new Vector2(0f, -h / 2f - lift);
        if (_bounds != null)
        {
            _bounds.Position = new Vector2(-w / 2f, -h - lift);
            _bounds.Size = new Vector2(w, h);
        }
        StartIdle();
    }

    private void StartIdle()
    {
        if (_root == null) return;
        _idleTween?.Kill();
        _root.Position = Vector2.Zero;
        _idleTween = _root.CreateTween().SetLoops();
        float dy = _stage >= 1 ? 14f : 5f;
        float dur = _stage >= 1 ? 1.7f : 1.2f;
        _idleTween.TweenProperty(_root, "position:y", -dy, dur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _idleTween.TweenProperty(_root, "position:y", dy * 0.35f, dur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    /// <summary>变身爆闪：火焰图标放大淡出 + 角色闪光哔变。</summary>
    private void PlayTransformFx(int newStage)
    {
        if (_root == null || _sprite == null) return;
        try
        {
            var burstTex = DragonArt.Load("powers/dragon_burn_power");
            if (burstTex != null && GetParent() is Node2D parent)
            {
                var burst = new Sprite2D
                {
                    Texture = burstTex,
                    Position = _sprite.Position,
                    Scale = Vector2.One * 0.55f,
                    Modulate = new Color(1f, 0.86f, 0.42f, 0.95f),
                    ZIndex = 60
                };
                parent.AddChild(burst);
                var bt = burst.CreateTween();
                bt.SetParallel(true);
                bt.TweenProperty(burst, "scale", Vector2.One * (newStage >= 2 ? 4.6f : 3.4f), 0.55)
                    .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                bt.TweenProperty(burst, "modulate:a", 0f, 0.55);
                bt.TweenProperty(burst, "rotation", 0.7f, 0.55);
                bt.Chain().TweenCallback(Callable.From(() => burst.QueueFree()));
            }

            var tw = _root.CreateTween();
            tw.SetParallel(true);
            tw.TweenProperty(_root, "scale", new Vector2(1.24f, 1.24f), 0.12).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tw.TweenProperty(_sprite, "modulate", new Color(1.9f, 1.3f, 0.72f), 0.1);
            tw.Chain().TweenProperty(_root, "scale", Vector2.One, 0.38).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
            tw.Parallel().TweenProperty(_sprite, "modulate", Colors.White, 0.38);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] transform fx failed: " + e.Message);
        }
    }

    /// <summary>由 NCreature.SetAnimationTrigger 转发：攻击/施法/受击/死亡动作。</summary>
    public void PlayTrigger(string trigger)
    {
        if (_root == null) return;
        try
        {
            if (trigger == "Attack")
            {
                var stage = ResolveActionStage("Attack");
                if (stage.HasValue)
                {
                    PlayStageAttackFx(stage.Value);
                    PlayVoiceLine(attack: true);
                }
                PlayAttackDash();
                return;
            }

            switch (trigger)
            {
                case "Cast":
                case "PowerUp":
                {
                    var tw = _root.CreateTween();
                    tw.TweenProperty(_root, "scale", new Vector2(1.12f, 1.12f), 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                    tw.TweenProperty(_root, "scale", Vector2.One, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
                    break;
                }
                case "Hit":
                case "Hurt":
                {
                    var tw = _root.CreateTween();
                    tw.TweenProperty(_root, "position:x", -14f, 0.06);
                    tw.TweenProperty(_root, "position:x", 0f, 0.14);
                    break;
                }
                case "Dead":
                {
                    var tw = _root.CreateTween();
                    tw.SetParallel(true);
                    tw.TweenProperty(_root, "modulate:a", 0f, 0.45);
                    tw.TweenProperty(_root, "rotation_degrees", -18f, 0.45);
                    break;
                }
            }
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] trigger fx failed: " + e.Message);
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
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] block fx failed: " + e.Message);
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
                if (stage >= 0 && stage <= 2) return stage;
                Log.Warn($"[DragonbornMod] dragonborn stage invalid ({stage}) for {action}; falling back to default animation.");
                return null;
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[DragonbornMod] cannot determine dragonborn stage for {action}: {e.Message}; falling back to default animation.");
            return null;
        }
        Log.Warn($"[DragonbornMod] cannot determine dragonborn stage for {action}; falling back to default animation.");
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

    private void PlayStageAttackFx(int stage)
    {
        if (_root == null || _sprite == null) return;
        Vector2 center = _center?.Position ?? new Vector2(0f, -160f);
        switch (stage)
        {
            case 0:
                PlayClawSlash(new Vector2(center.X + 26f, center.Y - 12f), guard: false);
                break;
            case 1:
                PlayFlameStream(heavy: false);
                break;
            case 2:
                PlayFlameStream(heavy: true);
                PlayGroundBurn();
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

    private void PlayFlameStream(bool heavy)
    {
        if (_root == null || _sprite == null) return;
        float h = SpriteHeight();
        Vector2 mouth = new Vector2(30f, _sprite.Position.Y - h * 0.30f);
        float length = heavy ? 360f : 220f;
        float halfW = heavy ? 24f : 10f;
        double duration = heavy ? HeavyFlameDuration : LightFlameDuration;

        var fx = new Node2D { Position = mouth, ZIndex = 72 };
        _root.AddChild(fx);
        AddFlameLayer(fx, length, halfW, new Color(0.95f, 0.18f, 0.04f, 0.82f));
        AddFlameLayer(fx, length * 0.88f, halfW * 0.68f, new Color(1f, 0.5f, 0.1f, 0.9f));
        AddFlameLayer(fx, length * 0.72f, halfW * 0.34f, new Color(1f, 0.92f, 0.55f, 0.95f));
        fx.Scale = new Vector2(0.22f, 0.65f);
        fx.Modulate = new Color(1f, 1f, 1f, 0.95f);
        var tw = fx.CreateTween().SetParallel(true);
        tw.TweenProperty(fx, "scale", new Vector2(1.05f, 1f), 0.08)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(fx, "modulate:a", 0f, 0.14).SetDelay(Math.Max(0.05, duration - 0.14));
        tw.Chain().TweenCallback(Callable.From(() => fx.QueueFree()));

        // 火星
        for (int i = 0; i < 5; i++)
        {
            float dy = (i - 2) * halfW * 0.55f;
            var spark = MakePolygon(_root, CirclePoints(5f + (i % 2) * 2f, 8),
                new Color(1f, 0.68f, 0.22f, 0.9f), mouth + new Vector2(20f, dy), 73);
            var st = spark.CreateTween().SetParallel(true);
            st.TweenProperty(spark, "position:x", mouth.X + length * (0.55f + i * 0.07f), duration * 0.85)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            st.TweenProperty(spark, "modulate:a", 0f, duration * 0.85);
            st.Chain().TweenCallback(Callable.From(() => spark.QueueFree()));
        }
    }

    private void AddFlameLayer(Node2D parent, float length, float halfW, Color color)
    {
        var pts = new Vector2[]
        {
            new Vector2(0f, -halfW),
            new Vector2(length * 0.42f, -halfW * 0.72f),
            new Vector2(length, 0f),
            new Vector2(length * 0.42f, halfW * 0.72f),
            new Vector2(0f, halfW)
        };
        parent.AddChild(new Polygon2D { Polygon = pts, Color = color, ZIndex = 72 });
    }

    private void PlayGroundBurn()
    {
        if (_root == null) return;
        var ground = new Node2D { Position = new Vector2(235f, -4f), ZIndex = 68, Modulate = new Color(1f, 1f, 1f, 0f) };
        _root.AddChild(ground);

        var ellipse = new Vector2[24];
        for (int i = 0; i < ellipse.Length; i++)
        {
            float a = Mathf.Tau * i / ellipse.Length;
            ellipse[i] = new Vector2(Mathf.Cos(a) * 105f, Mathf.Sin(a) * 20f);
        }
        ground.AddChild(new Polygon2D { Polygon = ellipse, Color = new Color(1f, 0.32f, 0.05f, 0.28f), ZIndex = 68 });

        for (int i = 0; i < 5; i++)
        {
            float x = (i - 2) * 38f;
            float h = 34f + (i % 2) * 16f;
            var flame = new Vector2[]
            {
                new Vector2(x - 14f, 0f),
                new Vector2(x, -h),
                new Vector2(x + 14f, 0f)
            };
            ground.AddChild(new Polygon2D { Polygon = flame, Color = new Color(1f, 0.5f + (i % 2) * 0.12f, 0.1f, 0.6f), ZIndex = 68 });
        }

        var tw = ground.CreateTween();
        tw.TweenProperty(ground, "modulate:a", 1f, 0.12).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(Math.Max(0.2, GroundBurnDuration - 0.45));
        tw.TweenProperty(ground, "modulate:a", 0f, 0.33).SetEase(Tween.EaseType.In);
        tw.TweenCallback(Callable.From(() => ground.QueueFree()));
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

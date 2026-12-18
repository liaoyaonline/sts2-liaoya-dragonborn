using System;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔的瘦身版战斗立绘（不使用 Spine）：
/// 按形态切换三阶段贴图（stage0 半龙人 / stage1 半人半龙悬空 / stage2 红龙），
/// 自带待机浮动、攻击冲刺、施法脉冲、受击震动与变身爆闪动画。
/// </summary>
public partial class DragonbornVisuals : NCreatureVisuals
{
    private Node2D? _root;
    private Sprite2D? _sprite;
    private Control? _bounds;
    private Marker2D? _intent;
    private Marker2D? _center;
    private Tween? _idleTween;
    private int _stage = -1;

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
            switch (trigger)
            {
                case "Attack":
                {
                    var tw = _root.CreateTween();
                    tw.TweenProperty(_root, "position:x", 64f, 0.12).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                    tw.TweenProperty(_root, "position:x", 0f, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
                    break;
                }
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
}

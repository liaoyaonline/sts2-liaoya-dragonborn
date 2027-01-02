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
    // 低配帧画布补偿：帧实际宽 1440 时缩放 ×2，画面几何与 2880 宽高清帧一致（换回 2880 帧自动为 1）
    private float _flyFrameBoost = 1f;
    private Tween? _flyTween;
    private const float FlyFps = 54f;   // 30→54：v1.4.34 新待机循环加速 1.8×（121 帧 ≈ 2.24s）
    private const int FlyMaxFrames = 128;
    private const float FlyCastFps = 45f;   // 30→45：v1.4.36 龙息施法整体加速 1.5×（63 帧 ≈ 1.4s）
    private const int FlyCastMaxFrames = 128;
    private bool _flyCastReady;
    private AnimatedSprite2D? _flyCastSprite;
    private Tween? _flyCastTween;
    private bool _flyCastActive;
    private float _flyCastDuration = 2.1f;
    private Tween? _flyCastFadeTween;
    private const float FlyCastReturnFade = 0.22f;  // 龙息末帧（初始姿态）与飞行循环第 0 帧交叉淡化时长
    private const float FlyClawFps = 54f;   // 30→54：v1.4.37 新爪击动画 1.8×（64 帧 ≈ 1.19s）
    private const int FlyClawMaxFrames = 128;
    private bool _flyClawReady;
    private AnimatedSprite2D? _flyClawSprite;
    private Tween? _flyClawTween;
    private bool _flyClawActive;
    private float _flyClawDuration = 1.8f;
    private Tween? _flyClawFadeTween;
    private const int FlyClawReturnFrame = 10;   // 新爪击末帧（收翼悬停）在新飞行循环中姿态最接近的一帧（第 10 帧，翼上扬），淡化时从这里接回飞行循环
    private const float FlyClawReturnFade = 0.22f;
    private const float FlyDefendFps = 45f;   // 防御牌双翼格挡帧动画：起手快进 8 帧 + 定格 14 帧(0.31s) + 收回逐帧 1:1 共 63 帧 ≈ 1.40s
    private const int FlyDefendMaxFrames = 128;
    private bool _flyDefendReady;
    private AnimatedSprite2D? _flyDefendSprite;
    private Tween? _flyDefendTween;
    private bool _flyDefendActive;
    private float _flyDefendDuration = 2.2f;
    private Tween? _flyDefendFadeTween;
    private const int FlyDefendReturnFrame = 0;   // 防御末帧姿态与飞行循环第 0 帧最接近
    private const float FlyDefendReturnFade = 0.22f;
    // 红龙魔帧动画（2880×1600 画布）逐帧嘴部坐标：基准帧口部像素 (1585,556) + 头部随呼吸/扇翅的跟踪偏移
    private const float FlyMouthBaseX = 1585f;
    private const float FlyMouthBaseY = 556f;
    private static readonly int[] FlyMouthDx =
    {
        0, 0, 0, 0, 0, 1, 1, 0, 0, 0, -1, -1, -2, -3, -3, -3, -3, -3, -3, -3, -2, -2, -2, -1, -2, -2, -2, -2, -2, -2, -2, -2, -2, -2, -2, -2, -2, -1, -1, -2, -2, -2, -2, -3, -4, -4, -4, -4, -4, -4, -4, -3, -3, -2, -2, -2, -2, -2, -2, -1, -1, -1, -1, -1, 0, 0, 0, 0, 0, 0, 0, -1, -1, -1, -2, -3, -3, -4, -3, -3, -2, -2, -2, -2, -1, -1, -1, -1, -1, -1, -1, -1, 0, 1, 1, 2, 3, 3, 3, 4, 4, 4, 4, 4, 5, 6, 7, 8, 11, 14, 16, 16, 16, 16, 19, 17, 16, 17, 16, 17, 16
    };
    private static readonly int[] FlyMouthDy =
    {
        0, 0, -2, -6, -12, -18, -26, -34, -42, -48, -55, -61, -67, -71, -74, -75, -73, -71, -67, -61, -54, -47, -40, -33, -26, -20, -14, -9, -4, 0, 2, 2, 0, -4, -7, -12, -18, -24, -31, -38, -45, -51, -57, -63, -69, -72, -74, -74, -72, -68, -63, -57, -52, -45, -39, -33, -27, -21, -16, -11, -7, -4, -1, -1, -2, -5, -9, -14, -20, -26, -35, -42, -48, -54, -60, -65, -69, -70, -68, -65, -58, -53, -47, -40, -33, -27, -20, -15, -9, -4, 0, 2, 1, -3, -7, -12, -19, -26, -34, -41, -48, -54, -60, -65, -68, -69, -68, -66, -61, -55, -50, -46, -40, -35, -27, -23, -17, -11, -6, -1, 2
    };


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
        BuildLandFrames();
        BuildThruFrames();
        BuildGuardFrames();
    }

    /// <summary>红龙魔（stage1）整身扇翅帧动画：读 characters/fly/fly_00..NN；缺帧时自动回退骨骼立绘。</summary>
    private void BuildFlyFrames()
    {
        try
        {
            if (!DragonbornSettings.FrameAnimEnabled)
            {
                DragonArt.PurgeFrameAnimCache();
                ModEntry.Logger.Info("frame anim off: stage1 uses 2D rig");
                return;
            }
            var frames = new SpriteFrames();
            frames.AddAnimation("fly");
            int count = 0;
            for (int i = 0; i < FlyMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/fly/fly_" + i.ToString("00"), true);
                if (tex == null) break;
                if (i == 0)
                {
                    float fw = tex.GetSize().X;
                    if (fw > 0f) _flyFrameBoost = 2880f / fw;
                }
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
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _transitionPivot!.AddChild(_flySprite);
            BuildFlyCast();
            BuildFlyClaw();
            BuildFlyDefend();
            _flyReady = true;
            ModEntry.Logger.Info($"stage1 fly frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("fly frames init failed: " + e.Message);
        }
    }

    /// <summary>龙息法术段（站立整身动作：抬爪蓄势→右爪喷火→收势）：独立精灵，避免污染/残留到飞行循环。</summary>
    private void BuildFlyCast()
    {
        try
        {
            var castFrames = new SpriteFrames();
            castFrames.AddAnimation("cast");
            int count = 0;
            for (int i = 0; i < FlyCastMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/fly_cast/fly_" + i.ToString("00"), true);
                if (tex == null) break;
                castFrames.AddFrame("cast", tex);
                count++;
            }
            if (count < 2) return;
            castFrames.SetAnimationSpeed("cast", FlyCastFps);
            castFrames.SetAnimationLoop("cast", false);
            _flyCastSprite = new AnimatedSprite2D
            {
                Name = "FlyCast",
                SpriteFrames = castFrames,
                Animation = "cast",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _transitionPivot!.AddChild(_flyCastSprite);
            _flyCastDuration = count / FlyCastFps;
            _flyCastReady = true;
            ModEntry.Logger.Info($"stage1 fly cast frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("fly cast init failed: " + e.Message);
        }
    }

    /// <summary>红龙魔龙息牌专属：隐藏飞行精灵，整身硬切到独立法术精灵播放 cast（初始→蓄力→喷火→余烬→回初始，约 2.1 秒），播完交叉淡化回飞行循环。</summary>
    private void PlayFlyCast()
    {
        if (_flySprite == null || !_flyActive || !_flyCastReady || _flyCastSprite == null) return;
        CancelFlyClaw();
        CancelFlyDefend();
        _flyClawFadeTween?.Kill();
        _flyClawFadeTween = null;
        _flyCastFadeTween?.Kill();
        _flyCastFadeTween = null;
        _flyTween?.Kill();
        _flyTween = null;
        _flyCastSprite.Position = _flyBasePos;
        _flyCastSprite.Scale = Vector2.One * _flyBaseScale;
        _flyCastSprite.Modulate = Colors.White;
        _flyCastSprite.Frame = 0;
        _flyCastSprite.Visible = true;
        _flyCastSprite.Play("cast");
        _flySprite.Visible = false;
        _flyCastActive = true;
        _flyCastTween?.Kill();
        _flyCastTween = CreateTween();
        _flyCastTween.TweenInterval(_flyCastDuration + 0.04f);
        _flyCastTween.TweenCallback(Callable.From(FinishFlyCast));
    }

    /// <summary>法术段结束：末帧（初始悬停姿态）定格，与飞行循环第 0 帧做 0.22 秒正弦交叉淡化，平滑接回待机循环。</summary>
    private void FinishFlyCast()
    {
        if (!_flyCastActive) return;
        _flyCastActive = false;
        _flyCastTween?.Kill();
        _flyCastTween = null;
        if (_flySprite == null || !_flyActive)
        {
            if (_flyCastSprite != null) { _flyCastSprite.Stop(); _flyCastSprite.Visible = false; }
            return;
        }
        _flyTween?.Kill();
        _flyTween = null;
        if (_flyCastSprite != null)
        {
            int last = Mathf.Max(0, _flyCastSprite.SpriteFrames.GetFrameCount("cast") - 1);
            _flyCastSprite.Frame = last;
            _flyCastSprite.Stop();
            _flyCastSprite.Modulate = Colors.White;
            _flyCastSprite.Visible = true;
        }
        _flySprite.Position = _flyBasePos;
        _flySprite.Scale = Vector2.One * _flyBaseScale;
        _flySprite.Modulate = new Color(1f, 1f, 1f, 0f);
        _flySprite.Visible = true;
        _flySprite.Play("fly");
        _flySprite.Frame = 0;
        _flyCastFadeTween?.Kill();
        _flyCastFadeTween = CreateTween();
        _flyCastFadeTween.TweenProperty(_flySprite, "modulate", Colors.White, FlyCastReturnFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _flyCastFadeTween.Parallel().TweenProperty(_flyCastSprite!, "modulate", new Color(1f, 1f, 1f, 0f), FlyCastReturnFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _flyCastFadeTween.TweenCallback(Callable.From(FinishFlyCastFade));
    }

    private void FinishFlyCastFade()
    {
        _flyCastFadeTween = null;
        if (_flyCastSprite != null)
        {
            _flyCastSprite.Stop();
            _flyCastSprite.Visible = false;
            _flyCastSprite.Modulate = Colors.White;
        }
        if (_flySprite != null) _flySprite.Modulate = Colors.White;
    }

    private void CancelFlyCast()
    {
        _flyCastActive = false;
        _flyCastTween?.Kill();
        _flyCastTween = null;
        _flyCastFadeTween?.Kill();
        _flyCastFadeTween = null;
        if (_flyCastSprite != null)
        {
            _flyCastSprite.Stop();
            _flyCastSprite.Visible = false;
            _flyCastSprite.Modulate = Colors.White;
        }
        if (_flySprite != null && _flyActive) _flySprite.Modulate = Colors.White;
    }

    /// <summary>右爪爪击段（攻击牌/爪击牌专属）：独立精灵，播完隐藏，不污染飞行循环。</summary>
    private void BuildFlyClaw()
    {
        try
        {
            var clawFrames = new SpriteFrames();
            clawFrames.AddAnimation("claw");
            int count = 0;
            for (int i = 0; i < FlyClawMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/fly_claw/fly_" + i.ToString("00"), true);
                if (tex == null) break;
                clawFrames.AddFrame("claw", tex);
                count++;
            }
            if (count < 2) return;
            clawFrames.SetAnimationSpeed("claw", FlyClawFps);
            clawFrames.SetAnimationLoop("claw", false);
            _flyClawSprite = new AnimatedSprite2D
            {
                Name = "FlyClaw",
                SpriteFrames = clawFrames,
                Animation = "claw",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _transitionPivot!.AddChild(_flyClawSprite);
            _flyClawDuration = count / FlyClawFps;
            _flyClawReady = true;
            ModEntry.Logger.Info($"stage1 fly claw frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("fly claw init failed: " + e.Message);
        }
    }

    /// <summary>红龙魔攻击/爪击：隐藏飞行精灵，整身硬切播放独立爪击精灵（右爪聚火→挥击→收势），计时器兜底切回。</summary>
    private void PlayFlyClaw()
    {
        if (_flySprite == null || !_flyActive || !_flyClawReady || _flyClawSprite == null) return;
        CancelFlyCast();
        CancelFlyDefend();
        _flyClawFadeTween?.Kill();
        _flyClawFadeTween = null;
        _flyClawTween?.Kill();
        _flyTween?.Kill();
        _flyTween = null;
        _flyClawSprite.Position = _flyBasePos;
        _flyClawSprite.Scale = Vector2.One * _flyBaseScale;
        _flyClawSprite.Modulate = Colors.White;
        _flyClawSprite.Frame = 0;
        _flyClawSprite.Visible = true;
        _flyClawSprite.Play("claw");
        _flySprite.Visible = false;
        _flyClawActive = true;
        _flyClawTween?.Kill();
        _flyClawTween = CreateTween();
        _flyClawTween.TweenInterval(_flyClawDuration + 0.04f);
        _flyClawTween.TweenCallback(Callable.From(FinishFlyClaw));
    }

    /// <summary>爪击播完：末帧定格，与最接近末帧姿态的飞行第 98 帧做 0.22 秒正弦交叉淡化，平滑接回飞行循环。</summary>
    private void FinishFlyClaw()
    {
        if (!_flyClawActive) return;
        _flyClawActive = false;
        _flyClawTween?.Kill();
        _flyClawTween = null;
        if (_flySprite == null || !_flyActive)
        {
            if (_flyClawSprite != null) { _flyClawSprite.Stop(); _flyClawSprite.Visible = false; }
            return;
        }
        _flyTween?.Kill();
        _flyTween = null;
        if (_flyClawSprite != null)
        {
            int last = Mathf.Max(0, _flyClawSprite.SpriteFrames.GetFrameCount("claw") - 1);
            _flyClawSprite.Frame = last;
            _flyClawSprite.Stop();
            _flyClawSprite.Modulate = Colors.White;
            _flyClawSprite.Visible = true;
        }
        _flySprite.Position = _flyBasePos;
        _flySprite.Scale = Vector2.One * _flyBaseScale;
        _flySprite.Modulate = new Color(1f, 1f, 1f, 0f);
        _flySprite.Visible = true;
        _flySprite.Play("fly");
        _flySprite.Frame = FlyClawReturnFrame;
        _flyClawFadeTween?.Kill();
        _flyClawFadeTween = CreateTween();
        _flyClawFadeTween.TweenProperty(_flySprite, "modulate", Colors.White, FlyClawReturnFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _flyClawFadeTween.Parallel().TweenProperty(_flyClawSprite!, "modulate", new Color(1f, 1f, 1f, 0f), FlyClawReturnFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _flyClawFadeTween.TweenCallback(Callable.From(FinishFlyClawFade));
    }

    private void FinishFlyClawFade()
    {
        _flyClawFadeTween = null;
        if (_flyClawSprite != null)
        {
            _flyClawSprite.Stop();
            _flyClawSprite.Visible = false;
            _flyClawSprite.Modulate = Colors.White;
        }
        if (_flySprite != null) _flySprite.Modulate = Colors.White;
    }

    private void CancelFlyClaw()
    {
        _flyClawActive = false;
        _flyClawTween?.Kill();
        _flyClawTween = null;
        _flyClawFadeTween?.Kill();
        _flyClawFadeTween = null;
        if (_flyClawSprite != null)
        {
            _flyClawSprite.Stop();
            _flyClawSprite.Visible = false;
            _flyClawSprite.Modulate = Colors.White;
        }
        if (_flySprite != null && !_flyCastActive) _flySprite.Modulate = Colors.White;
    }

    /// <summary>红龙魔双翼格挡防御段（防御牌专属）：独立精灵，读 characters/fly_defend/fly_00..NN。</summary>
    private void BuildFlyDefend()
    {
        try
        {
            var defendFrames = new SpriteFrames();
            defendFrames.AddAnimation("defend");
            int count = 0;
            for (int i = 0; i < FlyDefendMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/fly_defend/fly_" + i.ToString("00"), true);
                if (tex == null) break;
                defendFrames.AddFrame("defend", tex);
                count++;
            }
            if (count < 2) return;
            defendFrames.SetAnimationSpeed("defend", FlyDefendFps);
            defendFrames.SetAnimationLoop("defend", false);
            _flyDefendSprite = new AnimatedSprite2D
            {
                Name = "FlyDefend",
                SpriteFrames = defendFrames,
                Animation = "defend",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _transitionPivot!.AddChild(_flyDefendSprite);
            _flyDefendDuration = count / FlyDefendFps;
            _flyDefendReady = true;
            ModEntry.Logger.Info($"stage1 fly defend frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("fly defend init failed: " + e.Message);
        }
    }

    /// <summary>防御牌（CardTag.Defend）打出瞬间触发：仅红龙魔 3D 帧动画模式下播放双翼格挡帧动画，其他形态/2D 骨骼模式不做处理。</summary>
    public void PlayDefendCard()
    {
        if (_root == null || !_flyActive || _flySprite == null) return;
        if (_flyDefendReady && _flyDefendSprite != null) PlayFlyDefend();
    }

    /// <summary>红龙魔防御牌动作：隐藏飞行精灵，整身硬切播放独立防御精灵（起手→双翼合拢格挡定格→收回），播放一次不循环。</summary>
    private void PlayFlyDefend()
    {
        if (_flySprite == null || !_flyActive || !_flyDefendReady || _flyDefendSprite == null) return;
        CancelFlyCast();
        CancelFlyClaw();
        _flyDefendFadeTween?.Kill();
        _flyDefendFadeTween = null;
        _flyDefendTween?.Kill();
        _flyDefendTween = null;
        _flyTween?.Kill();
        _flyTween = null;
        _flyDefendSprite.Position = _flyBasePos;
        _flyDefendSprite.Scale = Vector2.One * _flyBaseScale;
        _flyDefendSprite.Modulate = Colors.White;
        _flyDefendSprite.Frame = 0;
        _flyDefendSprite.Visible = true;
        _flyDefendSprite.Play("defend");
        _flySprite.Visible = false;
        _flyDefendActive = true;
        _flyDefendTween = CreateTween();
        _flyDefendTween.TweenInterval(_flyDefendDuration + 0.04f);
        _flyDefendTween.TweenCallback(Callable.From(FinishFlyDefend));
    }

    /// <summary>防御动作播完：末帧定格，与飞行循环第 0 帧做 0.22 秒正弦交叉淡化，平滑接回待机扇翅。</summary>
    private void FinishFlyDefend()
    {
        if (!_flyDefendActive) return;
        _flyDefendActive = false;
        _flyDefendTween?.Kill();
        _flyDefendTween = null;
        if (_flySprite == null || !_flyActive)
        {
            if (_flyDefendSprite != null) { _flyDefendSprite.Stop(); _flyDefendSprite.Visible = false; }
            return;
        }
        _flyTween?.Kill();
        _flyTween = null;
        if (_flyDefendSprite != null)
        {
            int last = Mathf.Max(0, _flyDefendSprite.SpriteFrames.GetFrameCount("defend") - 1);
            _flyDefendSprite.Frame = last;
            _flyDefendSprite.Stop();
            _flyDefendSprite.Modulate = Colors.White;
            _flyDefendSprite.Visible = true;
        }
        _flySprite.Position = _flyBasePos;
        _flySprite.Scale = Vector2.One * _flyBaseScale;
        _flySprite.Modulate = new Color(1f, 1f, 1f, 0f);
        _flySprite.Visible = true;
        _flySprite.Play("fly");
        _flySprite.Frame = FlyDefendReturnFrame;
        _flyDefendFadeTween?.Kill();
        _flyDefendFadeTween = CreateTween();
        _flyDefendFadeTween.TweenProperty(_flySprite, "modulate", Colors.White, FlyDefendReturnFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _flyDefendFadeTween.Parallel().TweenProperty(_flyDefendSprite!, "modulate", new Color(1f, 1f, 1f, 0f), FlyDefendReturnFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _flyDefendFadeTween.TweenCallback(Callable.From(FinishFlyDefendFade));
    }

    private void FinishFlyDefendFade()
    {
        _flyDefendFadeTween = null;
        if (_flyDefendSprite != null)
        {
            _flyDefendSprite.Stop();
            _flyDefendSprite.Visible = false;
            _flyDefendSprite.Modulate = Colors.White;
        }
        if (_flySprite != null) _flySprite.Modulate = Colors.White;
    }

    private void CancelFlyDefend()
    {
        _flyDefendActive = false;
        _flyDefendTween?.Kill();
        _flyDefendTween = null;
        _flyDefendFadeTween?.Kill();
        _flyDefendFadeTween = null;
        if (_flyDefendSprite != null)
        {
            _flyDefendSprite.Stop();
            _flyDefendSprite.Visible = false;
            _flyDefendSprite.Modulate = Colors.White;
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
        // 红龙魔（stage1）优先使用整身帧动画（熔岩翼龙）；关闭3D动画或缺少帧动画资源时回退 2D 骨骼立绘。
        bool flyActive = stage == 1 && _flyReady && _flySprite != null;
        // 红龙魔 2D 骨骼回退：骨骼部件按 v1.4.2 原始 602×800 立绘画布布局，不能用现在 2880×1600 的高清贴图作布局基准，
        // 否则骨骼偏移、缩放与血条宽度（Bounds）都会错位。
        Vector2 layoutSize = stage == 1 && !flyActive ? new Vector2(602f, 800f) : size;

        // 第三形态（红龙站立/格挡）对齐多尼斯异鸟实战体型：站立可见高度 380→461px（约 ×1.215），335→407
        float targetH = stage >= 2 ? 407f : (stage == 1 ? 345f : 320f);
        float scale = targetH / Math.Max(1f, layoutSize.Y);
        // 红龙魔帧画布两侧为透明留白：宽度限幅按原 602 设计宽计算，避免加宽画布把角色整体缩小
        float clampW = stage == 1 && flyActive ? 602f : layoutSize.X;
        if (clampW * scale > 540f) scale = 540f / clampW;
        float w = layoutSize.X * scale;
        float h = layoutSize.Y * scale;
        float lift = stage == 1 ? 72f : 0f;

        // Enlarge the hybrid art about its existing foot line, not the game-facing Bounds.
        // The final dragon grows its art and game-facing Bounds together by Stage2Boost.
        // 红龙魔帧动画用 1.518 放大；回退 2D 骨骼时沿用 v1.4.2 的 1.10。
        float artScale = scale * (stage == 1 ? (flyActive ? 1.518f : 1.10f) : 1f) * (stage == 2 ? Stage2Boost : 1f);
        float artHeight = layoutSize.Y * artScale;
        // 整张贴图回退显示：红龙魔关闭3D动画时整图是高清新画布，按 602×800 设计高度换算显示倍率
        float spriteScale = stage == 1 && !flyActive ? artScale * layoutSize.Y / Math.Max(1f, size.Y) : artScale;
        _sprite.Scale = Vector2.One * spriteScale;
        _sprite.Position = new Vector2(0f, -artHeight / 2f - lift);
        _standArtScale = artScale;
        _standLift = lift;
        _standTexSize = layoutSize;

        _flyActive = flyActive;
        CancelFlyClaw();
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
            if (on) r.Place(artScale, lift, layoutSize);
        }
        CancelFlyCast();
        CancelFlyDefend();
        if (_flySprite != null)
        {
            _flyTween?.Kill();
            _flyTween = null;
            _flySprite.Visible = flyActive;
            if (flyActive)
            {
                _flySprite.Scale = Vector2.One * (artScale * _flyFrameBoost);
                _flyBaseScale = artScale * _flyFrameBoost;
                _flyBasePos = new Vector2(-layoutSize.X * artScale * 0.5f, -layoutSize.Y * artScale - lift);
                _flySprite.Position = _flyBasePos;
                _flySprite.Modulate = Colors.White;
                _flySprite.Frame = 0;
                _flySprite.Play("fly");
            }
            else
            {
                _flySprite.Stop();
            }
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
            // 红龙魔帧画布只用于两侧透明留白与高清像素密度，游戏内 Bounds 按 602×800 设计基准锁定，不随画布像素尺寸变化
            if (stage == 1 && flyActive) boundsW = 602f * (targetH / 800f);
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
                    bool guardClaw = false;
                    bool guardBreath = false;
                    if (clawCard)
                    {
                        _clipPlayer?.Play(DragonbornClipPlayer.Claw);
                        // 红龙魔飞行形态：改用整身爪击动画（自带挥击火光），去掉人物身前旧爪痕；怪物身上爪痕由卡牌结算保留
                        if (_flyActive && _flyClawReady && _flyClawSprite != null) PlayFlyClaw();
                        else if (PlayGuardClaw()) guardClaw = true;
                        else PlayClawCard(stage.Value);
                    }
                    else if (breathCard)
                    {
                        _clipPlayer?.Play(DragonbornClipPlayer.Breath);
                        if (PlayGuardBreath())
                        {
                            // 第三形态格挡形态：整身龙息帧动画自带喷火，跳过程序化嘴部火焰/嘴部光/骨骼动作
                            guardBreath = true;
                        }
                        else
                        {
                            PlayStageAttackFx(stage.Value, showGroundFire: false);
                            if (_flyActive) PlayFlyCast();
                            _activeRig?.PulseMouthGlow(0.9f);
                            if (_clipPlayer == null) _activeRig?.PlayAction(DragonRigAction.Attack);
                        }
                    }
                    else
                    {
                        _clipPlayer?.Play(DragonbornClipPlayer.Attack);
                        if (_flyActive && _flyClawReady && _flyClawSprite != null) PlayFlyClaw();
                        if (PlayGuardClaw())
                        {
                            // 第三形态格挡形态：整身爪击帧动画自带挥击火光，跳过嘴部火焰/地面火与骨骼动作
                            guardClaw = true;
                        }
                        else
                        {
                            PlayStageAttackFx(stage.Value, showGroundFire: true);
                            if (_clipPlayer == null) _activeRig?.PlayAction(DragonRigAction.Attack);
                        }
                    }
                    PlayVoiceLine(attack: true);
                    if (_clipPlayer == null && !guardClaw && !guardBreath) PlayAttackDash();
                    return;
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
                // 防御牌打出时已由 PlayDefendCard 播双翼格挡帧动画（替代弹跳）；其他来源的格挡仍走旧弹跳
                if (_flyActive && !_flyDefendActive) PlayFlyBlockPulse();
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
            // 龙息/爪击改用独立精灵播放自带动作，不再叠位移补间
            if (breathCard && _flyCastReady && _flyCastSprite != null) return;
            if (!breathCard && _flyClawReady && _flyClawSprite != null) return;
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
                // 红龙魔飞行形态已改用整身“cast”法术段（自带右爪火流），不再生成嘴部喷火特效
                if (!_flyActive) PlayFlameStream(1);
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

    /// <summary>红龙魔帧动画当前帧的嘴部位置（_root 局部坐标，跟随当前帧、冲刺位移与缩放）。</summary>
    private Vector2 FlyMouthLocal()
    {
        if (_flySprite == null) return new Vector2(44f, -414f);
        int f = Mathf.Clamp(_flySprite.Frame, 0, FlyMouthDx.Length - 1);
        Vector2 px = new Vector2(FlyMouthBaseX + FlyMouthDx[f], FlyMouthBaseY + FlyMouthDy[f]);
        Vector2 p = _flySprite.Position + px * _flySprite.Scale;
        return _transitionPivot == null ? p : _transitionPivot.Transform * p;
    }

    /// <summary>嘴部世界坐标：按当前形态贴图尺寸/缩放把贴图上的嘴部像素换算到立绘局部坐标。</summary>
    private Vector2 MouthPosition(int stage)
    {
        if (stage == 1 && _flyActive && _flySprite != null) return FlyMouthLocal();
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
        if (stage == 1 && _flyActive && _flySprite != null)
            return _root != null ? _root.ToGlobal(FlyMouthLocal()) : _flySprite.GlobalPosition;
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

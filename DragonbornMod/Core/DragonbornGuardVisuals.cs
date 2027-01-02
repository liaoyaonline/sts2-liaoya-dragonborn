using System;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace DragonbornMod.Core;

/// <summary>
/// 第三形态「格挡形态」（四足熔岩红龙，rig2b）：
/// - 触发：处于第三形态期间获得格挡值（或进入第三形态时已有格挡值）→ 切入；
/// - 重置：玩家回合开始（DragonFormPower.AfterSideTurnStart）→ 无条件切回站立形态；
/// - 过渡：用格挡形态自己的骨骼摆出“前身立起、双前肢抬起”的起始姿态，再向前下方摆肢落地成四足伏地，
///   回合开始时反向抬起前身并淡回现有站立立绘；纯视觉，不改动任何数值或规则。
/// </summary>
public partial class DragonbornVisuals
{
    private const float GuardScaleBoost = 1.0f;        // 与四足站立形态同一缩放系数（两形态一样大）
    private const float GuardEnterDuration = 0.50f;
    private const float GuardImpactAt = 0.36f;         // 前肢落地瞬间
    private const float GuardExitDuration = 0.42f;
    private const float GuardExitFadeAt = 0.24f;       // 抬起前身后开始淡回站立立绘
    private const float GuardFrameFps = 54f;           // 格挡待机帧循环：144 帧 × 54fps ≈ 2.67s 循环（源 24.1fps 的 2.25×；用户定 1.5× 加速）
    private const int GuardFrameMaxFrames = 160;
    private const float GuardFrameScale = 0.6815f;     // 帧为 1080P 源像素 1:1 紧画布（1804×960），显示 ×0.6815 后首帧高约 457px ≈ rig2b 462px
    private const float GuardFrameAnchorX = 880.0f;    // 帧画布锚点（新素材首帧龙体中心/爪底，裁切后坐标）
    private const float GuardFrameAnchorY = 811.0f;
    private const float GuardFrameFade = 0.20f;        // rig2b 骨骼 ↔ 格挡帧循环 交叉淡化时长
    private const float GuardClawFps = 72f;            // 格挡形态攻击爪击帧动画：121 帧 × 72fps ≈ 1.68s（源 24.12fps 的 3×）
    private const int GuardClawMaxFrames = 160;
    private const float GuardClawScale = 0.6805f;      // 帧为 720p 源 ×1.5 紧画布（1767×903），显示后首帧高约 457px 与格挡待机一致
    private const float GuardClawAnchorX = 810.0f;     // 帧画布锚点（首帧龙体中心/爪底，裁切升采样后坐标）
    private const float GuardClawAnchorY = 813.0f;
    private const float GuardClawFade = 0.16f;         // 爪击末帧 ↔ 格挡待机帧循环 交叉淡化时长
    private const float GuardBreathFps = 72f;          // 格挡形态龙息帧动画：121 帧 × 72fps ≈ 1.68s（源 24.12fps 的 3×）
    private const int GuardBreathMaxFrames = 160;
    private const float GuardBreathScale = 0.6805f;    // 帧为 720p 源 ×1.5 紧画布（1614×792），显示后首帧高约 457px 与格挡待机一致
    private const float GuardBreathAnchorX = 654.0f;   // 帧画布锚点（首帧龙体中心/爪底，裁切升采样后坐标）
    private const float GuardBreathAnchorY = 777.0f;
    private const float GuardBreathFade = 0.16f;       // 龙息末帧 ↔ 格挡待机帧循环 交叉淡化时长
    private static readonly Vector2 GuardCanvas = new(800f, 600f);
    private static readonly Vector2 GuardMouthPx = new(735f, 305f);
    private static readonly Vector2 GuardClawPx = new(560f, 555f);
    private static readonly Vector2 GuardChestPx = new(540f, 405f);

    private DragonbornRig2D? _rig2b;
    private AnimatedSprite2D? _guardFrameSprite;
    private bool _guardFrameReady;
    private bool _guardFramesShowing;
    private AnimatedSprite2D? _guardClawSprite;
    private bool _guardClawReady;
    private bool _guardClawActive;
    private float _guardClawDuration = 1.68f;
    private Tween? _guardClawTween;
    private AnimatedSprite2D? _guardBreathSprite;
    private bool _guardBreathReady;
    private bool _guardBreathActive;
    private float _guardBreathDuration = 1.68f;
    private Tween? _guardBreathTween;
    private Tween? _guardFrameFadeTween;
    private bool _guardForm;
    private bool _guardEntering;
    private bool _guardExiting;
    private bool _guardImpacted;
    private bool _guardOnTransformFinish;              // v1.4.48：本次 1→2 变身演出结束后默认进入格挡形态
    private Tween? _guardTween;
    private float _guardScale = 1f;
    private readonly RigBoneOffset[] _guardBones = new RigBoneOffset[16];
    private int _guardBoneCount;

    internal bool GuardFormActive => _guardForm;

    private bool GuardRigReady => _rig2b != null && _rig2b.PartsOk;

    private bool GuardFramesUsable => _guardFrameReady && _guardFrameSprite != null;

    /// <summary>第三形态格挡待机帧动画（3D 动画开启时）：读 characters/guard/guard_00..NN，关闭开关时不加载。</summary>
    private void BuildGuardFrames()
    {
        try
        {
            if (!DragonbornSettings.FrameAnimEnabled) return;
            var frames = new SpriteFrames();
            frames.AddAnimation("guard");
            int count = 0;
            for (int i = 0; i < GuardFrameMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/guard/guard_" + i.ToString("00"), true);
                if (tex == null) break;
                frames.AddFrame("guard", tex);
                count++;
            }
            if (count < 2) return;
            frames.SetAnimationSpeed("guard", GuardFrameFps);
            frames.SetAnimationLoop("guard", true);
            _guardFrameSprite = new AnimatedSprite2D
            {
                Name = "GuardFrames",
                SpriteFrames = frames,
                Animation = "guard",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _guardFrameSprite.Position = new Vector2(-GuardFrameAnchorX * GuardFrameScale, -GuardFrameAnchorY * GuardFrameScale);
            _guardFrameSprite.Scale = Vector2.One * GuardFrameScale;
            _transitionPivot!.AddChild(_guardFrameSprite);
            _guardFrameReady = true;
            ModEntry.Logger.Info($"stage2 guard idle frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("guard idle frames init failed: " + e.Message);
        }
        BuildGuardClaw();
        BuildGuardBreath();
    }

    /// <summary>第三形态格挡形态攻击爪击帧动画（3D 动画开启时）：读 characters/guard_claw/claw_00..NN。</summary>
    private void BuildGuardClaw()
    {
        try
        {
            if (!DragonbornSettings.FrameAnimEnabled) return;
            var frames = new SpriteFrames();
            frames.AddAnimation("claw");
            int count = 0;
            for (int i = 0; i < GuardClawMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/guard_claw/claw_" + i.ToString("00"), true);
                if (tex == null) break;
                frames.AddFrame("claw", tex);
                count++;
            }
            if (count < 2) return;
            frames.SetAnimationSpeed("claw", GuardClawFps);
            frames.SetAnimationLoop("claw", false);
            _guardClawSprite = new AnimatedSprite2D
            {
                Name = "GuardClaw",
                SpriteFrames = frames,
                Animation = "claw",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _guardClawSprite.Position = new Vector2(-GuardClawAnchorX * GuardClawScale, -GuardClawAnchorY * GuardClawScale);
            _guardClawSprite.Scale = Vector2.One * GuardClawScale;
            _transitionPivot!.AddChild(_guardClawSprite);
            _guardClawDuration = count / GuardClawFps;
            _guardClawReady = true;
            ModEntry.Logger.Info($"stage2 guard claw frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("guard claw frames init failed: " + e.Message);
        }
    }

    /// <summary>第三形态格挡形态「龙息」帧动画（3D 动画开启时）：读 characters/guard_breath/breath_00..NN。</summary>
    private void BuildGuardBreath()
    {
        try
        {
            if (!DragonbornSettings.FrameAnimEnabled) return;
            var frames = new SpriteFrames();
            frames.AddAnimation("breath");
            int count = 0;
            for (int i = 0; i < GuardBreathMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/guard_breath/breath_" + i.ToString("00"), true);
                if (tex == null) break;
                frames.AddFrame("breath", tex);
                count++;
            }
            if (count < 2) return;
            frames.SetAnimationSpeed("breath", GuardBreathFps);
            frames.SetAnimationLoop("breath", false);
            _guardBreathSprite = new AnimatedSprite2D
            {
                Name = "GuardBreath",
                SpriteFrames = frames,
                Animation = "breath",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            };
            _guardBreathSprite.Position = new Vector2(-GuardBreathAnchorX * GuardBreathScale, -GuardBreathAnchorY * GuardBreathScale);
            _guardBreathSprite.Scale = Vector2.One * GuardBreathScale;
            _transitionPivot!.AddChild(_guardBreathSprite);
            _guardBreathDuration = count / GuardBreathFps;
            _guardBreathReady = true;
            ModEntry.Logger.Info($"stage2 guard breath frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("guard breath frames init failed: " + e.Message);
        }
    }

    /// <summary>格挡帧循环显示中触发攻击（「攻击」牌/通用 Attack）：切出爪击帧动画，播完交叉淡化回格挡待机循环。返回是否接管。</summary>
    private bool PlayGuardClaw()
    {
        if (!_guardForm || _guardExiting || !_guardFramesShowing || _guardFrameFadeTween != null) return false;
        if (!_guardClawReady || _guardClawSprite == null) return false;
        StopGuardBreathImmediate();
        _guardClawTween?.Kill();
        _guardClawTween = null;
        if (_guardFrameSprite != null)
        {
            _guardFrameSprite.Stop();
            _guardFrameSprite.Visible = false;
            _guardFrameSprite.Modulate = Colors.White;
        }
        _guardClawSprite.Frame = 0;
        _guardClawSprite.Modulate = Colors.White;
        _guardClawSprite.Visible = true;
        _guardClawSprite.Play("claw");
        _guardClawActive = true;
        _guardClawTween = CreateTween();
        _guardClawTween.TweenInterval(_guardClawDuration);
        _guardClawTween.TweenCallback(Callable.From(ReturnGuardClawToIdle));
        return true;
    }

    private void ReturnGuardClawToIdle()
    {
        _guardClawTween = null;
        if (!_guardClawActive) return;
        if (!_guardForm || _guardExiting || !_guardFramesShowing || _guardFrameSprite == null || _guardClawSprite == null)
        {
            StopGuardClawImmediate();
            if (_guardForm && !_guardExiting && _guardFramesShowing && GuardFramesUsable) ShowGuardFramesIdle();
            return;
        }
        _guardFrameSprite.Modulate = new Color(1f, 1f, 1f, 0f);
        _guardFrameSprite.Frame = 0;
        _guardFrameSprite.Visible = true;
        _guardFrameSprite.Play("guard");
        _guardClawTween = CreateTween();
        _guardClawTween.TweenProperty(_guardClawSprite, "modulate", new Color(1f, 1f, 1f, 0f), GuardClawFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardClawTween.Parallel().TweenProperty(_guardFrameSprite, "modulate", Colors.White, GuardClawFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardClawTween.TweenCallback(Callable.From(FinishGuardClawFade));
    }

    private void FinishGuardClawFade()
    {
        _guardClawTween = null;
        _guardClawActive = false;
        if (_guardClawSprite != null)
        {
            _guardClawSprite.Stop();
            _guardClawSprite.Visible = false;
            _guardClawSprite.Modulate = Colors.White;
        }
        if (_guardFrameSprite != null && _guardFramesShowing) _guardFrameSprite.Modulate = Colors.White;
    }

    private void StopGuardClawImmediate()
    {
        _guardClawTween?.Kill();
        _guardClawTween = null;
        _guardClawActive = false;
        if (_guardClawSprite != null)
        {
            _guardClawSprite.Stop();
            _guardClawSprite.Visible = false;
            _guardClawSprite.Modulate = Colors.White;
        }
    }

    /// <summary>格挡帧循环显示中释放「龙息」牌：切出龙息喷火帧动画，播完交叉淡化回格挡待机循环。返回是否接管。</summary>
    private bool PlayGuardBreath()
    {
        if (!_guardForm || _guardExiting || !_guardFramesShowing || _guardFrameFadeTween != null) return false;
        if (!_guardBreathReady || _guardBreathSprite == null) return false;
        StopGuardClawImmediate();
        _guardBreathTween?.Kill();
        _guardBreathTween = null;
        if (_guardFrameSprite != null)
        {
            _guardFrameSprite.Stop();
            _guardFrameSprite.Visible = false;
            _guardFrameSprite.Modulate = Colors.White;
        }
        _guardBreathSprite.Frame = 0;
        _guardBreathSprite.Modulate = Colors.White;
        _guardBreathSprite.Visible = true;
        _guardBreathSprite.Play("breath");
        _guardBreathActive = true;
        _guardBreathTween = CreateTween();
        _guardBreathTween.TweenInterval(_guardBreathDuration);
        _guardBreathTween.TweenCallback(Callable.From(ReturnGuardBreathToIdle));
        return true;
    }

    private void ReturnGuardBreathToIdle()
    {
        _guardBreathTween = null;
        if (!_guardBreathActive) return;
        if (!_guardForm || _guardExiting || !_guardFramesShowing || _guardFrameSprite == null || _guardBreathSprite == null)
        {
            StopGuardBreathImmediate();
            if (_guardForm && !_guardExiting && _guardFramesShowing && GuardFramesUsable) ShowGuardFramesIdle();
            return;
        }
        _guardFrameSprite.Modulate = new Color(1f, 1f, 1f, 0f);
        _guardFrameSprite.Frame = 0;
        _guardFrameSprite.Visible = true;
        _guardFrameSprite.Play("guard");
        _guardBreathTween = CreateTween();
        _guardBreathTween.TweenProperty(_guardBreathSprite, "modulate", new Color(1f, 1f, 1f, 0f), GuardBreathFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardBreathTween.Parallel().TweenProperty(_guardFrameSprite, "modulate", Colors.White, GuardBreathFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardBreathTween.TweenCallback(Callable.From(FinishGuardBreathFade));
    }

    private void FinishGuardBreathFade()
    {
        _guardBreathTween = null;
        _guardBreathActive = false;
        if (_guardBreathSprite != null)
        {
            _guardBreathSprite.Stop();
            _guardBreathSprite.Visible = false;
            _guardBreathSprite.Modulate = Colors.White;
        }
        if (_guardFrameSprite != null && _guardFramesShowing) _guardFrameSprite.Modulate = Colors.White;
    }

    private void StopGuardBreathImmediate()
    {
        _guardBreathTween?.Kill();
        _guardBreathTween = null;
        _guardBreathActive = false;
        if (_guardBreathSprite != null)
        {
            _guardBreathSprite.Stop();
            _guardBreathSprite.Visible = false;
            _guardBreathSprite.Modulate = Colors.White;
        }
    }

    /// <summary>落地首次进入格挡形态等淡入透明度控制：帧循环显示时作用于帧精灵，否则作用于 rig2b。</summary>
    private void SetGuardVisualAlpha(float alpha)
    {
        float a = Mathf.Clamp(alpha, 0f, 1f);
        if (_guardBreathActive && _guardBreathSprite != null)
            _guardBreathSprite.Modulate = new Color(1f, 1f, 1f, a);
        else if (_guardClawActive && _guardClawSprite != null)
            _guardClawSprite.Modulate = new Color(1f, 1f, 1f, a);
        else if (_guardFramesShowing && _guardFrameSprite != null)
            _guardFrameSprite.Modulate = new Color(1f, 1f, 1f, a);
        else if (_rig2b != null)
            _rig2b.Modulate = new Color(1f, 1f, 1f, a);
    }

    /// <summary>直接进入格挡帧循环（无进场骨骼动画时，如落地淡入/取消退场/死亡保持）。</summary>
    private void ShowGuardFramesIdle(float alpha = 1f)
    {
        if (!GuardFramesUsable || _guardFrameSprite == null) return;
        StopGuardClawImmediate();
        StopGuardBreathImmediate();
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        _guardFrameSprite.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(alpha, 0f, 1f));
        _guardFrameSprite.Frame = 0;
        _guardFrameSprite.Visible = true;
        _guardFrameSprite.Play("guard");
        _guardFramesShowing = true;
        if (_rig2b != null)
        {
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
            _rig2b.Modulate = Colors.White;
        }
    }

    private void HideGuardFrames()
    {
        _guardFramesShowing = false;
        StopGuardClawImmediate();
        StopGuardBreathImmediate();
        if (_guardFrameSprite != null)
        {
            _guardFrameSprite.Stop();
            _guardFrameSprite.Visible = false;
            _guardFrameSprite.Modulate = Colors.White;
        }
    }

    /// <summary>rig2b 入场骨骼动作落定后：0.2s 交叉淡化切到格挡帧循环。</summary>
    private void SwitchGuardRigToFrames()
    {
        if (!GuardFramesUsable || _guardFrameSprite == null || _rig2b == null || !_guardForm) return;
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        _guardFrameSprite.Position = new Vector2(-GuardFrameAnchorX * GuardFrameScale, -GuardFrameAnchorY * GuardFrameScale);
        _guardFrameSprite.Scale = Vector2.One * GuardFrameScale;
        _guardFrameSprite.Modulate = new Color(1f, 1f, 1f, 0f);
        _guardFrameSprite.Frame = 0;
        _guardFrameSprite.Visible = true;
        _guardFrameSprite.Play("guard");
        _guardFramesShowing = true;
        _guardFrameFadeTween = CreateTween();
        _guardFrameFadeTween.TweenProperty(_guardFrameSprite, "modulate", Colors.White, GuardFrameFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardFrameFadeTween.Parallel().TweenProperty(_rig2b, "modulate", new Color(1f, 1f, 1f, 0f), GuardFrameFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardFrameFadeTween.TweenCallback(Callable.From(FinishGuardRigToFrames));
    }

    private void FinishGuardRigToFrames()
    {
        _guardFrameFadeTween = null;
        if (!_guardForm || !_guardFramesShowing || _guardExiting) return;
        if (_guardFrameSprite != null) _guardFrameSprite.Modulate = Colors.White;
        if (_rig2b != null)
        {
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
            _rig2b.Modulate = Colors.White;
        }
    }

    /// <summary>退场：从帧循环切回 rig2b 骨骼（0.2s 交叉淡化），随后照原样播抬起退场骨骼补间。</summary>
    private void SwitchGuardFramesToRig()
    {
        if (!_guardFramesShowing || !GuardFramesUsable || _guardFrameSprite == null || _rig2b == null)
        {
            _guardFramesShowing = false;
            StopGuardClawImmediate();
            if (_rig2b != null) _rig2b.Modulate = Colors.White;
            return;
        }
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        bool clawFading = _guardClawActive && _guardClawSprite != null;
        if (clawFading)
        {
            _guardClawTween?.Kill();
            _guardClawTween = null;
            _guardClawActive = false;
        }
        bool breathFading = _guardBreathActive && _guardBreathSprite != null;
        if (breathFading)
        {
            _guardBreathTween?.Kill();
            _guardBreathTween = null;
            _guardBreathActive = false;
        }
        _rig2b.Visible = true;
        _rig2b.SetProcess(true);
        _rig2b.Place(_guardScale, 0f, GuardCanvas);
        _rig2b.SetFlightPose(null, 0);
        _rig2b.SetGlowBoost(0f);
        _rig2b.Modulate = new Color(1f, 1f, 1f, 0f);
        _guardFrameFadeTween = CreateTween();
        _guardFrameFadeTween.TweenProperty(_rig2b, "modulate", Colors.White, GuardFrameFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardFrameFadeTween.Parallel().TweenProperty(_guardFrameSprite, "modulate", new Color(1f, 1f, 1f, 0f), GuardFrameFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        if (clawFading)
            _guardFrameFadeTween.Parallel().TweenProperty(_guardClawSprite!, "modulate", new Color(1f, 1f, 1f, 0f), GuardFrameFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        if (breathFading)
            _guardFrameFadeTween.Parallel().TweenProperty(_guardBreathSprite!, "modulate", new Color(1f, 1f, 1f, 0f), GuardFrameFade).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _guardFrameFadeTween.TweenCallback(Callable.From(FinishGuardFramesToRig));
    }

    private void FinishGuardFramesToRig()
    {
        _guardFrameFadeTween = null;
        StopGuardClawImmediate();
        StopGuardBreathImmediate();
        if (_guardFrameSprite != null)
        {
            _guardFrameSprite.Stop();
            _guardFrameSprite.Visible = false;
            _guardFrameSprite.Modulate = Colors.White;
        }
        _guardFramesShowing = false;
        if (_rig2b != null && _guardForm && !_guardExiting) _rig2b.Modulate = Colors.White;
    }

    private int OwnerBlockValue()
    {
        try
        {
            return GetParent() is NCreature nc && nc.Entity != null ? Math.Max(0, nc.Entity.Block) : 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>第三形态获得格挡时调用（PlayBlock 开头）：立即切入四足格挡形态。</summary>
    public void NotifyBlockGainedForGuard()
    {
        if (_root == null || _transitionDead) return;
        if (_guardForm)
        {
            // 退场到一半又获得格挡值：取消退场，留在格挡形态
            if (_guardExiting) CancelGuardExitKeepingForm();
            return;
        }
        if (_transitionTween != null || _glideActive) return; // 变身演出结束后由 FinishTransition 补判
        if (_stage != 2 || OwnerBlockValue() <= 0) return;
        if (!GuardRigReady)
        {
            ModEntry.Logger.Warn("guard rig unavailable; keeping standing form");
            return;
        }
        EnterGuardForm(true);
    }

    /// <summary>玩家回合开始（DragonFormPower.AfterSideTurnStart）：无条件恢复站立形态。</summary>
    public void OnPlayerTurnStartResetGuard()
    {
        if (!_guardForm) return;
        ExitGuardForm();
    }

    /// <summary>第三形态变身落地完成（或非动画切换）后：若已有格挡值则进入格挡形态。</summary>
    private void TryEnterGuardAfterStage()
    {
        if (_transitionDead || _stage != 2) return;
        if (OwnerBlockValue() <= 0 || _guardForm || !GuardRigReady) return;
        EnterGuardForm(true);
    }

    private void EnterGuardForm(bool animate)
    {
        if (_guardForm || _transitionDead || !GuardRigReady || _rig2b == null || _stage != 2) return;
        _guardTween?.Kill();
        _guardTween = null;
        _guardForm = true;
        _guardEntering = animate;
        _guardExiting = false;
        _guardImpacted = false;
        _guardScale = _standArtScale * GuardScaleBoost;

        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            bool keepStanding = animate && ReferenceEquals(r, _rig2);
            r.Visible = keepStanding;
            r.SetProcess(keepStanding);
            r.Modulate = Colors.White;
        }
        if (_sprite != null) _sprite.Visible = false;

        _rig2b.Visible = true;
        _rig2b.SetProcess(true);
        _rig2b.Place(_guardScale, 0f, GuardCanvas);
        _rig2b.ResetPose();
        _rig2b.SetIdleWeight(1f);
        _rig2b.SetFlightPose(null, 0);
        _rig2b.SetMouthGlow(0f);
        _rig2b.SetGlowBoost(0f);
        _rig2b.Modulate = animate ? new Color(1f, 1f, 1f, 0f) : Colors.White;
        _rigActive = true;
        _activeRig = _rig2b;
        ApplyGroundShadow(animate ? ShadowFormGuardRaised : ShadowFormGuard, animate ? 0.18f : 0f);

        if (animate)
        {
            WriteGuardRaisePose(1f, 0f);
            _guardTween = CreateTween();
            _guardTween.TweenMethod(Callable.From<float>(AdvanceGuardEnter), 0f, GuardEnterDuration, GuardEnterDuration);
            _guardTween.TweenCallback(Callable.From(FinishGuardEnter));
        }
        else
        {
            _guardEntering = false;
            if (GuardFramesUsable) ShowGuardFramesIdle();
            else _rig2b.Kick(0.45f);
        }
        ModEntry.Logger.Info("stage2 guard form entered (animate=" + animate + ")");
    }

    private void AdvanceGuardEnter(float t)
    {
        if (!_guardForm || _guardExiting || _rig2b == null) return;
        float alpha = Mathf.Clamp(t / 0.10f, 0f, 1f);
        _rig2b.Modulate = new Color(1f, 1f, 1f, alpha);
        if (_rig2 != null && _rig2.Visible)
        {
            if (alpha < 1f)
            {
                _rig2.Modulate = new Color(1f, 1f, 1f, 1f - alpha);
            }
            else
            {
                _rig2.Visible = false;
                _rig2.SetProcess(false);
                _rig2.Modulate = Colors.White;
            }
        }
        float w;
        if (t < 0.10f)
        {
            w = 1f;
        }
        else if (t < GuardImpactAt)
        {
            float u = Mathf.Clamp((t - 0.10f) / (GuardImpactAt - 0.10f), 0f, 1f);
            w = 1f - Mathf.Pow(u, 1.65f); // 前肢越来越快地向前下方落
        }
        else
        {
            w = 0f;
        }
        float settle = Mathf.Max(0f, t - GuardImpactAt);
        float bounce = settle > 0f ? Mathf.Exp(-10f * settle) * Mathf.Sin(settle * 30f) : 0f;
        WriteGuardRaisePose(w, bounce);
        if (!_guardImpacted && t >= GuardImpactAt)
        {
            _guardImpacted = true;
            ApplyGroundShadow(ShadowFormGuard, GuardEnterDuration - GuardImpactAt);
            _rig2b.Kick(1.25f);
            _rig2b.SetGlowBoost(0.25f);
        }
        else if (_guardImpacted && settle > 0.12f)
        {
            _rig2b.SetGlowBoost(0f);
        }
    }

    private void FinishGuardEnter()
    {
        _guardTween = null;
        _guardEntering = false;
        _guardBoneCount = 0;
        ApplyGroundShadow(ShadowFormGuard, 0f);
        if (_rig2b != null && _guardForm)
        {
            _rig2b.SetFlightPose(null, 0);
            _rig2b.SetGlowBoost(0f);
            _rig2b.Modulate = Colors.White;
        }
        if (_rig2 != null)
        {
            _rig2.Visible = false;
            _rig2.SetProcess(false);
            _rig2.Modulate = Colors.White;
        }
        // 3D 动画开启：入场骨骼动作落定后 0.2s 交叉淡化切到格挡帧循环
        SwitchGuardRigToFrames();
    }

    private void ExitGuardForm()
    {
        if (!_guardForm) return;
        if (_transitionDead || !IsInsideTree() || _stage != 2 || _rig2 == null || _rig2b == null)
        {
            CancelGuardFormInstant();
            return;
        }
        _guardTween?.Kill();
        _guardTween = null;
        _guardEntering = false;
        _guardExiting = true;
        _guardBoneCount = 0;
        if (_guardFramesShowing && GuardFramesUsable)
        {
            // 帧循环 → rig2b 骨骼（0.2s 交叉淡化），随后照原样抬起前身退场
            SwitchGuardFramesToRig();
        }
        else
        {
            _guardFrameFadeTween?.Kill();
            _guardFrameFadeTween = null;
            _guardFramesShowing = false;
            if (_guardFrameSprite != null)
            {
                _guardFrameSprite.Stop();
                _guardFrameSprite.Visible = false;
                _guardFrameSprite.Modulate = Colors.White;
            }
            _rig2b.Modulate = Colors.White;
            _rig2b.SetGlowBoost(0f);
        }
        _guardTween = CreateTween();
        _guardTween.TweenMethod(Callable.From<float>(AdvanceGuardExit), 0f, GuardExitDuration, GuardExitDuration);
        _guardTween.TweenCallback(Callable.From(FinishGuardExit));
        ApplyGroundShadow(2, GuardExitDuration * 0.75f);
        ModEntry.Logger.Info("stage2 guard form exit started");
    }

    private void AdvanceGuardExit(float t)
    {
        if (!_guardForm || !_guardExiting || _rig2b == null) return;
        if (t < GuardExitFadeAt)
        {
            float u = Mathf.Clamp(t / GuardExitFadeAt, 0f, 1f);
            float w = u * u * (3f - 2f * u);
            WriteGuardRaisePose(w, 0f);
            return;
        }
        WriteGuardRaisePose(1f, 0f);
        float f = Mathf.Clamp((t - GuardExitFadeAt) / (GuardExitDuration - GuardExitFadeAt), 0f, 1f);
        _rig2b.Modulate = new Color(1f, 1f, 1f, 1f - f);
        if (_rig2 != null)
        {
            _rig2.Visible = true;
            _rig2.SetProcess(true);
            _rig2.Place(_standArtScale, _standLift, _standTexSize);
            _rig2.SetIdleWeight(1f);
            _rig2.SetFlightPose(null, 0);
            _rig2.SetTransitionPose(null);
            _rig2.Modulate = new Color(1f, 1f, 1f, f);
        }
        if (_sprite != null) _sprite.Visible = false;
    }

    private void FinishGuardExit()
    {
        _guardTween = null;
        _guardExiting = false;
        _guardForm = false;
        _guardEntering = false;
        _guardBoneCount = 0;
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        HideGuardFrames();
        if (_rig2b != null)
        {
            _rig2b.SetFlightPose(null, 0);
            _rig2b.SetGlowBoost(0f);
            _rig2b.Modulate = Colors.White;
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
        }
        ActivateStandingRig2();
        ApplyGroundShadow(ShadowFormForState(), 0f);
        ModEntry.Logger.Info("stage2 guard form exited -> standing form");
    }

    /// <summary>退场途中又获得格挡：取消淡出、回到完整格挡形态。</summary>
    private void CancelGuardExitKeepingForm()
    {
        _guardTween?.Kill();
        _guardTween = null;
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        _guardExiting = false;
        _guardEntering = false;
        _guardBoneCount = 0;
        _guardScale = _standArtScale * GuardScaleBoost;
        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            r.Visible = false;
            r.SetProcess(false);
            r.Modulate = Colors.White;
        }
        if (_sprite != null) _sprite.Visible = false;
        if (GuardFramesUsable)
        {
            ShowGuardFramesIdle();
        }
        else if (_rig2b != null)
        {
            _rig2b.Visible = true;
            _rig2b.SetProcess(true);
            _rig2b.Place(_guardScale, 0f, GuardCanvas);
            _rig2b.SetFlightPose(null, 0);
            _rig2b.SetGlowBoost(0f);
            _rig2b.Modulate = Colors.White;
            _rig2b.Kick(0.5f);
        }
        _rigActive = true;
        _activeRig = _rig2b;
        ApplyGroundShadow(ShadowFormGuard, 0f);
    }

    /// <summary>立即结束格挡形态并恢复站立红龙（复活/异常打断用）。</summary>
    private void CancelGuardFormInstant()
    {
        _guardTween?.Kill();
        _guardTween = null;
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        HideGuardFrames();
        bool was = _guardForm;
        _guardForm = false;
        _guardEntering = false;
        _guardExiting = false;
        _guardImpacted = false;
        _guardBoneCount = 0;
        if (_rig2b != null)
        {
            _rig2b.SetFlightPose(null, 0);
            _rig2b.SetGlowBoost(0f);
            _rig2b.Modulate = Colors.White;
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
        }
        if (was && _stage == 2) ActivateStandingRig2();
        ApplyGroundShadow(ShadowFormForState(), 0f);
    }

    /// <summary>死亡：结束过渡但保留当前格挡形态待机（与既有“死亡保持当前形态”一致）。</summary>
    internal void StopGuardTweenKeepingForm()
    {
        if (!_guardForm)
        {
            CancelGuardFormInstant();
            return;
        }
        _guardTween?.Kill();
        _guardTween = null;
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        _guardEntering = false;
        _guardExiting = false;
        _guardBoneCount = 0;
        _guardScale = _standArtScale * GuardScaleBoost;
        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            r.Visible = false;
            r.SetProcess(false);
            r.Modulate = Colors.White;
        }
        if (_sprite != null) _sprite.Visible = false;
        if (GuardFramesUsable)
        {
            ShowGuardFramesIdle();
        }
        else if (_rig2b != null)
        {
            _rig2b.Visible = true;
            _rig2b.SetProcess(true);
            _rig2b.Place(_guardScale, 0f, GuardCanvas);
            _rig2b.SetFlightPose(null, 0);
            _rig2b.SetGlowBoost(0f);
            _rig2b.Modulate = Colors.White;
        }
        _rigActive = true;
        _activeRig = _rig2b;
        ApplyGroundShadow(ShadowFormGuard, 0f);
    }

    /// <summary>切换形态立绘时清理格挡状态（随后由 ApplyStageArt 统一设置各 rig 可见性）。</summary>
    private void ResetGuardStateForStageArt()
    {
        _guardTween?.Kill();
        _guardTween = null;
        _guardFrameFadeTween?.Kill();
        _guardFrameFadeTween = null;
        HideGuardFrames();
        _guardForm = false;
        _guardEntering = false;
        _guardExiting = false;
        _guardImpacted = false;
        _guardBoneCount = 0;
        if (_rig2b != null)
        {
            _rig2b.SetFlightPose(null, 0);
            _rig2b.SetGlowBoost(0f);
            _rig2b.Modulate = Colors.White;
            _rig2b.ResetPose();
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
        }
    }

    private void ActivateStandingRig2()
    {
        if (_rig2 != null && _rig2.PartsOk)
        {
            foreach (var r in new[] { _rig0, _rig1, _rig2 })
            {
                if (r == null) continue;
                bool on = ReferenceEquals(r, _rig2);
                r.Visible = on;
                r.SetProcess(on);
                if (on) r.Place(_standArtScale, _standLift, _standTexSize);
            }
            _rig2.Modulate = Colors.White;
            _rig2.SetIdleWeight(1f);
            _rig2.SetFlightPose(null, 0);
            _rig2.SetTransitionPose(null);
            _rigActive = true;
            _activeRig = _rig2;
            if (_sprite != null) _sprite.Visible = false;
        }
        else
        {
            _rigActive = false;
            _activeRig = null;
            if (_sprite != null)
            {
                _sprite.Visible = true;
                _sprite.Modulate = Colors.White;
            }
        }
    }

    private void AddGuardBone(string bone, float rot = 0f, float dx = 0f, float dy = 0f, float scale = 1f)
    {
        if (_guardBoneCount >= _guardBones.Length) return;
        _guardBones[_guardBoneCount++] = new RigBoneOffset(bone, rot, dx, dy, scale);
    }

    /// <summary>
    /// 格挡形态过渡姿势：w=1 前身立起、双前肢抬起悬空；w=0 四足伏地静止姿势。
    /// bounce 为前肢落地后的短促回弹波（0 表示无回弹）。
    /// </summary>
    private void WriteGuardRaisePose(float w, float bounce)
    {
        _guardBoneCount = 0;
        AddGuardBone("body", -9f * w + 1.8f * bounce);
        AddGuardBone("hind_l", 9f * w - 1.2f * bounce, 0f, 3f * w);
        AddGuardBone("hind_r", 9f * w - 1.2f * bounce, 0f, 3f * w);
        AddGuardBone("torso", -3.5f * w + 0.8f * bounce);
        AddGuardBone("neck", 8f * w - 3f * bounce);
        AddGuardBone("head", 5f * w - 2.5f * bounce);
        AddGuardBone("fore_r", -22f * w + 3f * bounce, -2f * w, -14f * w);
        AddGuardBone("fore_l", -17f * w + 2.5f * bounce, 0f, -11f * w);
        AddGuardBone("wing_l", 12f * w + 4.5f * bounce);
        AddGuardBone("wing_r", -12f * w - 4.5f * bounce);
        AddGuardBone("tail_0", 5f * w - 3f * bounce);
        AddGuardBone("tail_1", 4f * w - 2.5f * bounce);
        AddGuardBone("tail_2", 2f * w - 2f * bounce);
        AddGuardBone("tail_3", 2f * w - 1.5f * bounce);
        _rig2b?.SetFlightPose(_guardBones, _guardBoneCount);
    }

    /// <summary>格挡形态下胸口中心（立绘局部坐标），用于熔岩盾特效落点。</summary>
    private Vector2 GuardChestLocal()
    {
        if (_rig2b == null) return _center?.Position ?? new Vector2(0f, -160f);
        Vector2 p = _rig2b.Position + GuardChestPx * _guardScale;
        return _transitionPivot == null ? p : _transitionPivot.Transform * p;
    }
}

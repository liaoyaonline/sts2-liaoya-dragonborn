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
    private static readonly Vector2 GuardCanvas = new(800f, 600f);
    private static readonly Vector2 GuardMouthPx = new(735f, 305f);
    private static readonly Vector2 GuardClawPx = new(560f, 555f);
    private static readonly Vector2 GuardChestPx = new(540f, 405f);

    private DragonbornRig2D? _rig2b;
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
            _rig2b.Kick(0.45f);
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
        _rig2b.Modulate = Colors.White;
        _rig2b.SetGlowBoost(0f);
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
        if (_rig2b != null)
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
        if (_rig2b != null)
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

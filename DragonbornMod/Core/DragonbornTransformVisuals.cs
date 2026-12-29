using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace DragonbornMod.Core;

public partial class DragonbornVisuals
{
    private const float RiseReveal = 0.37f;
    private const float RisePeak = 0.84f;
    private const float RisePoolAt = RiseReveal + 0.22f;
    private const float LandReveal = 0.49f;
    private const string LandingLine = "虫子们，你们的末日。。。。来临了！！！";
    private const float RiseDuration = 1.17f;

    // ---- 1→2 飞龙变身时间线：空中揭示并滞空，再进入掠飞段 ----
    private const float FlightRevealHold = 1.00f;
    internal const float FlightJetStart = 0.08f;
    internal const float FlightLeg1 = 1.55f;      // 第一趟：家位置 → 屏幕右缘外（边飞边喷）
    private const float FlightLeg2 = 1.20f;      // 第二趟：左缘外 → 家位置上方（只飞不喷）
    private const float FlightHover = 0.14f;     // 悬停收势
    private const float FlightDrop = 0.50f;      // 俯冲落地
    private const float FlightSettle = 0.26f;    // 落地回弹收势
    private const float FlightTotal = FlightRevealHold + FlightLeg1 + FlightLeg2 + FlightHover + FlightDrop + FlightSettle;
    private const float FlightCooldownHold = 1.65f;
    private const float FlightCooldownFade = 1.15f;

    private static readonly Color HotRim = new(1.30f, 1.12f, 0.86f);

    private static readonly (string, float)[] Crouch =
        { ("torso", 9f), ("head", 8f), ("arm_l", -15f), ("arm_r", 16f), ("tail_0", -10f) };
    private static readonly (string, float)[] Unfold =
        { ("wing_l", 27f), ("wing_r", -31f), ("torso", -7f), ("head", 12f), ("leg_l", 12f), ("leg_r", -9f) };
    private static readonly (string, float)[] Sweep =
        { ("neck", 32f), ("head", 21f), ("wing_l", 10f), ("wing_r", -13f), ("fore_l", -8f), ("fore_r", 8f) };

    // ---- 红龙(Stage2)飞行专用姿势 ----
    private const float FlightRevealPitch = 6f;
    private const float FlightStartPitch = 16f;
    private const float FlightLaunchHeat = 0.26f;
    private const float FlightSprayPitch = 31f;
    private const float FlightReturnPitch = 26f;

    private static readonly (string, float)[] RevealHoverPose =
    {
        ("torso", 3f), ("neck", -6f), ("head", -3f), ("wing_l", 22f), ("wing_r", -29f),
        ("fore_l", 9f), ("fore_r", 6f), ("hind_l", 13f), ("hind_r", 16f),
        ("tail_0", -2f), ("tail_1", 2f), ("tail_2", 4f), ("tail_3", 3f)
    };
    private static readonly (string, float)[] FlightPose =
    {
        ("torso", 11f), ("neck", 10f), ("head", 6f), ("wing_l", 11f), ("wing_r", -23f),
        ("fore_l", 26f), ("fore_r", 21f), ("hind_l", 25f), ("hind_r", 29f),
        ("tail_0", 0f), ("tail_1", 5f), ("tail_2", 8f), ("tail_3", 7f)
    };
    private static readonly (string, float)[] ReturnFlightPose =
    {
        ("torso", 13f), ("neck", -8f), ("head", -10f), ("wing_l", 9f), ("wing_r", -20f),
        ("fore_l", 27f), ("fore_r", 22f), ("hind_l", 23f), ("hind_r", 28f),
        ("tail_0", 0f), ("tail_1", 4f), ("tail_2", 7f), ("tail_3", 6f)
    };
    private static readonly (string, float)[] FlarePose =
    {
        ("torso", -5f), ("neck", -10f), ("head", -4f), ("wing_l", 34f), ("wing_r", -38f),
        ("fore_l", -15f), ("fore_r", 14f), ("hind_l", -12f), ("hind_r", 12f),
        ("tail_0", 8f), ("tail_1", 6f), ("tail_2", 4f), ("tail_3", 2f)
    };
    private static readonly (string, float)[] DivePose =
    {
        ("torso", 12f), ("neck", 12f), ("head", 8f), ("wing_l", 8f), ("wing_r", -10f),
        ("fore_l", -16f), ("fore_r", 16f), ("hind_l", -14f), ("hind_r", 13f),
        ("tail_0", 10f), ("tail_1", 7f), ("tail_2", 5f), ("tail_3", 3f)
    };
    private static readonly (string, float)[] LandPose =
    {
        ("torso", 4f), ("neck", -6f), ("head", -4f), ("wing_l", 18f), ("wing_r", -20f),
        ("fore_l", 5f), ("fore_r", -5f), ("hind_l", 3f), ("hind_r", -3f)
    };

    private Node2D? _transitionPivot;
    private Tween? _transitionTween;
    private int _wantedStage = -1;
    private bool _transitionDead;
    private bool _transitionJetStarted;
    private Creature? _landingSpeaker;
    private NSpeechBubbleVfx? _landingBubble;
    private DragonbornTransformLava? _landingLava;
    private DragonbornRebirthBurst? _rebirthBurst;
    private ShaderMaterial? _rebirthMaterial;
    private bool _rebirthMaterialApplied;
    private int _rebirthPackets;

    // 飞龙变身状态
    private bool _flightActive;
    private bool _flightLanded;
    private float _flightArtH = 440f;
    private float _flightHalfW = 290f;
    private float _flightStartY = -72f;
    private float _flightCruiseY = -170f;
    private float _flightHoverY = -180f;
    private float _flightExitX = 1200f;
    private float _flightEnterX = -1200f;
    private float _flightFloorRight = 900f;
    private float _landingLavaProgress;
    private readonly (string, float)[] _poseBlend = new (string, float)[24];

    public void SetStage(int stage, bool animate)
    {
        stage = Math.Clamp(stage, 0, 2);
        if (_transitionDead && animate) return;
        if (!animate || _stage < 0 || stage < _stage || _transitionPivot == null || !IsInsideTree())
        {
            CancelTransition();
            _wantedStage = stage;
            ShowStage(stage);
            _activeRig?.ResetPose();
            return;
        }

        _wantedStage = Math.Max(_wantedStage, stage);
        PlayNextTransition();
    }

    internal void OnTransformOwnerDeath()
    {
        _transitionDead = true;
        CancelTransition();
    }

    internal void OnTransformOwnerRevive(int stage)
    {
        if (!_transitionDead) return;
        _transitionDead = false;
        SetStage(stage, false);
    }

    private void ShowStage(int stage)
    {
        if (_stage == stage) return;
        ClearTransformPose();
        _stage = stage;
        ApplyStageArt(stage);
        RefreshOwnerHealthBar();
    }

    private void RefreshOwnerHealthBar()
    {
        try
        {
            if (GetParent() is NCreature creature)
                creature.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar")?.GetNodeOrNull<NHealthBar>("%HealthBar")?.RefreshValues();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("block bar refresh on stage change failed: " + e.Message);
        }
    }

    private void PlayNextTransition()
    {
        if (_transitionDead || _transitionTween != null || _stage >= _wantedStage) return;
        int next = _stage + 1;
        try
        {
            _transitionJetStarted = false;
            _rebirthPackets = 0;
            _rebirthBurst = null;
            _landingLava = null;
            _flightActive = false;
            _flightLanded = false;
            if (next == 2 && GetParent() is NCreature owner)
            {
                _landingSpeaker = owner.Entity;
                DragonbornVoice.BeginLanding(_landingSpeaker);
            }
            _transitionTween = CreateTween();
            if (next == 2)
            {
                BeginFlight();
                _transitionTween.TweenMethod(Callable.From<float>(AdvanceFlight), 0f, FlightTotal, FlightTotal);
                _transitionTween.TweenCallback(Callable.From(() => FinishTransition(next)));
            }
            else
            {
                _transitionTween.TweenMethod(Callable.From<float>(time => AdvanceTransition(next, time)), 0f, RiseDuration, RiseDuration);
                _transitionTween.TweenCallback(Callable.From(() => FinishTransition(next)));
            }
            if (NCombatRoom.Instance is { } room) DragonbornTransformBorder.Play(room);
        }
        catch (Exception e)
        {
            FallBackToCurrentForm(e);
        }
    }

    private void AdvanceTransition(int next, float time)
    {
        if (_transitionDead || _transitionPivot == null) return;
        try
        {
            if (next == 1) AdvanceRise(time);
        }
        catch (Exception e)
        {
            FallBackToCurrentForm(e);
        }
    }

    // ---------------- 0 → 1：保留框架并强化演出 ----------------

    private void AdvanceRise(float t)
    {
        float heat = RebirthHeat(t, RiseReveal);
        if (t < RiseReveal)
        {
            // 更明显的蓄势下蹲（预压 + 回弹）
            float bend = Ease(0f, 0.17f, t) * (1f - Ease(0.25f, RiseReveal, t));
            float pulse = Mathf.Sin(Clamp01(t / RiseReveal) * Mathf.Pi) * 0.35f;
            float launch = Ease(0.22f, RiseReveal, t);
            ApplyTransformPose(Crouch, Clamp01(bend + pulse), 12f * bend - 18f * launch, 4f * bend,
                new Vector2(1f + 0.045f * bend, 1f - 0.06f * bend + 0.048f * launch), heat);
        }
        else
        {
            bool firstReveal = _stage != 1;
            ShowStage(1);
            if (firstReveal)
            {
                _activeRig?.Kick(1.25f);
                _activeRig?.PulseMouthGlow(0.35f);
            }
            float rise = Ease(RiseReveal, RisePeak, t);
            float settle = Ease(RisePeak, RiseDuration, t);
            float overshoot = Mathf.Sin(rise * Mathf.Pi);
            float y = Mathf.Lerp(Mathf.Lerp(56f, -46f, rise), 0f, settle) - Mathf.Sin(settle * Mathf.Pi) * 7f;
            float unfold = Clamp01(1f - Ease(0.53f, RisePeak, t) + 0.18f * overshoot * (1f - settle));
            ApplyTransformPose(Unfold, unfold, y, -4f * (1f - rise) + 1.5f * settle,
                new Vector2(1f + 0.035f * overshoot, 1f - 0.035f * overshoot + 0.05f * Mathf.Sin(rise * Mathf.Pi)), heat);
            if (t >= RisePoolAt) SpawnRisePool();
        }
        AdvanceRebirth(t, RiseReveal, heat, heavy: false);
    }

    // ---------------- 1 → 2：飞龙掠空喷吐变身 ----------------

    private void BeginFlight()
    {
        _flightActive = true;
        _flightLanded = false;
        _landingLavaProgress = 0f;
        ShowStage(2);
        try
        {
            PrepareFlightMetrics();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight metrics fallback: " + e.Message);
        }
        ApplyTransformPose(RevealHoverPose, 1f, _flightStartY, FlightRevealPitch, Vector2.One, 0.92f);
        _transitionPivot!.Position = FlightPivotPosition(0f, _flightStartY, FlightRevealPitch);
        _activeRig?.SetWingFlap(0f);
        _activeRig?.PulseMouthGlow(0.55f);
        _activeRig?.Kick(1.1f);
        // 揭示闪光和龙吼仍在空中变身时播放；台词只在触地时播放。
        PlayLandingReveal();
        AdvanceRebirth(LandReveal, LandReveal, 0.92f, heavy: true);
    }

    private void PrepareFlightMetrics()
    {
        float artScale = 1f;
        Vector2 texSize = _sprite?.Texture?.GetSize() ?? new Vector2(800f, 600f);
        if (_sprite != null && _sprite.Scale.X > 0.001f) artScale = _sprite.Scale.X;
        _flightArtH = Mathf.Max(120f, texSize.Y * artScale);
        _flightHalfW = Mathf.Max(80f, texSize.X * artScale * 0.5f);

        // 回退常量（可视区域按 1920x1080 近似）
        float left = -900f, right = 900f, top = -760f, bottom = 80f;
        try
        {
            var room = NCombatRoom.Instance;
            var canvasHost = room?.CombatVfxContainer ?? room?.BackCombatVfxContainer;
            if (canvasHost != null && canvasHost.IsInsideTree() && IsInsideTree())
            {
                var canvas = canvasHost.GetCanvasTransform();
                Rect2 vp = canvasHost.GetViewportRect();
                if (vp.Size.X > 10f && vp.Size.Y > 10f && Mathf.Abs(canvas.Determinant()) > 0.000001f)
                {
                    var inv = canvas.AffineInverse();
                    var toLocal = GetGlobalTransform().AffineInverse();
                    Vector2 lA = toLocal * (inv * vp.Position);
                    Vector2 lB = toLocal * (inv * vp.End);
                    float lx = Mathf.Min(lA.X, lB.X), rx = Mathf.Max(lA.X, lB.X);
                    float ty = Mathf.Min(lA.Y, lB.Y), by = Mathf.Max(lA.Y, lB.Y);
                    if (rx - lx > 240f && rx - lx < 12000f && by - ty > 200f && by - ty < 12000f)
                    {
                        left = lx; right = rx; top = ty; bottom = by;
                    }
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight viewport bounds unavailable: " + e.Message);
        }

        _flightFloorRight = right;
        // Pitch can extend the silhouette horizontally; still leave the screen completely.
        float exitMargin = _flightHalfW * 1.08f + 36f + 0.15f * _flightArtH;
        _flightExitX = right + exitMargin;
        _flightEnterX = left - exitMargin;

        float screenH = Mathf.Max(120f, bottom - top);
        float desiredTop = top + 0.27f * screenH; // 上半部中段：顶部留约 27% 屏高
        float desiredPivotY = desiredTop + _flightArtH;
        _flightStartY = -Mathf.Max(72f, 0.10f * _flightArtH);
        float cruise = Mathf.Min(desiredPivotY, _flightStartY - 64f);
        float topBound = top + 0.06f * screenH + _flightArtH; // 勿让龙顶越过屏幕上缘
        if (cruise < topBound) cruise = topBound;
        if (cruise > -24f) cruise = -24f;
        _flightCruiseY = cruise;
        _flightHoverY = cruise - 10f;
    }

    private void AdvanceFlight(float elapsed)
    {
        if (_transitionDead || _transitionPivot == null) return;
        try
        {
            if (elapsed < FlightRevealHold)
            {
                AdvanceRevealHover(elapsed);
                return;
            }
            // The lava subsystem uses time relative to the start of forward flight, not the reveal.
            float t = elapsed - FlightRevealHold;
            float x = 0f, y = 0f, rot = 0f;
            Vector2 scale = Vector2.One;
            float heat = 0f;
            (string, float)[] pose = FlightPose;
            float poseWeight = 1f;
            float wingFlap = 0f;
            float progress = 1f;

            const float T1 = FlightLeg1;
            const float T2 = FlightLeg1 + FlightLeg2;
            const float T3 = T2 + FlightHover;
            const float T4 = T3 + FlightDrop;

            if (t < T1)
            {
                // 第一趟：加速向右、持续喷吐
                float u = Clamp01(t / FlightLeg1);
                float p = AccelProgress(u, 0.16f);
                x = Mathf.Lerp(0f, _flightExitX, p);
                float climb = Ease(0f, 0.52f, t);
                y = Mathf.Lerp(_flightStartY, _flightCruiseY, climb) + Mathf.Sin(t * 7.4f + 0.5f) * 5f * climb;
                rot = Mathf.Lerp(FlightStartPitch, FlightSprayPitch, Ease(0f, 0.38f, t)) + Mathf.Sin(t * 6.2f) * 2f * climb;
                wingFlap = Mathf.Sin(t * 21.5f) * 23f * Ease(0f, 0.12f, t);
                pose = FlightPose;
                poseWeight = 1f;
                heat = FlightLaunchHeat * (1f - Ease(0f, 0.55f, t));
                progress = Clamp01(x / Mathf.Max(60f, _flightFloorRight));
                if (t >= FlightJetStart && _landingLava == null) SpawnFlightLava();
            }
            else if (t < T2)
            {
                // 第二趟：左缘外回到原位上方（只飞不喷）
                float u = Clamp01((t - T1) / FlightLeg2);
                float e = 1f - Mathf.Pow(1f - u, 1.75f);
                x = Mathf.Lerp(_flightEnterX, 0f, e);
                float flare = Ease(0.72f, 1f, u);
                y = _flightCruiseY - flare * 12f + Mathf.Sin(t * 6.5f) * 4f * (1f - 0.5f * u);
                rot = Mathf.Lerp(FlightReturnPitch + Mathf.Sin(t * 6.5f) * 2f, -9.5f, flare);
                wingFlap = Mathf.Sin(t * 19.5f) * 21f * (1f - 0.75f * Ease(0.78f, 1f, u));
                pose = flare > 0.001f ? BlendPose(ReturnFlightPose, FlarePose, flare) : ReturnFlightPose;
                poseWeight = 1f;
            }
            else if (t < T3)
            {
                // 悬停收势
                float u = Clamp01((t - T2) / FlightHover);
                x = 0f;
                y = _flightHoverY + Mathf.Sin(t * 15f) * 3f;
                rot = -9.5f - 2f * Mathf.Sin(u * Mathf.Pi);
                pose = FlarePose;
                poseWeight = 1f;
                wingFlap = Mathf.Sin(t * 26f) * 8f;
            }
            else if (t < T4)
            {
                // 俯冲落地
                float u = Clamp01((t - T3) / FlightDrop);
                float d = u * u;
                x = 0f;
                y = Mathf.Lerp(_flightHoverY, 0f, d);
                float brace = Ease(0.50f, 1f, u);
                rot = Mathf.Lerp(-9.5f, 18f, Ease(0f, 0.36f, u)) * (1f - brace);
                pose = u < 0.50f
                    ? BlendPose(FlarePose, DivePose, Ease(0f, 0.35f, u))
                    : BlendPose(DivePose, LandPose, brace);
                wingFlap = Mathf.Sin(t * 24f) * 10f * (1f - u);
                float stretch = d * (1f - brace);
                scale = new Vector2(1f + 0.05f * stretch, 1f - 0.03f * stretch);
            }
            else
            {
                // 落地回弹收势
                float u = Clamp01((t - T4) / FlightSettle);
                float wobble = Mathf.Sin(u * Mathf.Pi * 2.4f) * (1f - u);
                float squash = Mathf.Sin(Mathf.Min(1f, u * 1.15f) * Mathf.Pi) * (1f - 0.4f * u);
                x = 0f;
                y = 0f;
                rot = -1.8f * wobble;
                scale = new Vector2(1f + 0.075f * squash, 1f - 0.085f * squash);
                pose = LandPose;
                poseWeight = 1f - Ease(0.12f, 1f, u);
            }

            _landingLavaProgress = progress;
            ApplyTransformPose(pose, Clamp01(poseWeight), y, rot, scale, heat);
            _transitionPivot.Position = t < T4 ? FlightPivotPosition(x, y, rot) : new Vector2(x, y);
            _activeRig?.SetWingFlap(wingFlap);
            // Commit the touchdown pose/location first, even when a frame skips the last bit of the dive.
            if (!_flightLanded && t >= T4)
            {
                _flightLanded = true;
                OnFlightLanded();
            }

            if (_landingLava != null)
            {
                _landingLava.SetProgress(_landingLavaProgress);
                _landingLava.Advance(t);
            }
        }
        catch (Exception e)
        {
            FallBackToCurrentForm(e);
        }
    }

    private void AdvanceRevealHover(float elapsed)
    {
        float p = Clamp01(elapsed / FlightRevealHold);
        float launch = Ease(0.58f, 1f, p);
        float bob = -11f * Mathf.Sin(p * Mathf.Pi);
        float height = _flightStartY + bob;
        float pitch = Mathf.Lerp(FlightRevealPitch, FlightStartPitch, launch);
        float heat = Mathf.Lerp(0.92f, FlightLaunchHeat, Ease(0f, 0.76f, p));
        var pose = BlendPose(RevealHoverPose, FlightPose, launch);
        ApplyTransformPose(pose, 1f, height, pitch, Vector2.One, heat);
        _transitionPivot!.Position = FlightPivotPosition(0f, height, pitch);
        _activeRig?.SetWingFlap(Mathf.Sin(p * 3f * Mathf.Tau) * 17f);
        if (elapsed < 0.58f)
            AdvanceRebirth(LandReveal + elapsed, LandReveal, heat, heavy: true);
    }

    private Vector2 FlightPivotPosition(float x, float y, float degrees)
    {
        // Bank about the body centre, not the standing foot line, to preserve the flight path.
        Vector2 center = Vector2.Up * (_flightArtH * 0.50f);
        return new Vector2(x, y) + center - center.Rotated(Mathf.DegToRad(degrees));
    }

    private void OnFlightLanded()
    {
        ShowLandingLine();
        PlayLandingDust();
        try
        {
            _activeRig?.Kick(1.6f);
            DragonbornTransformSfx.PlayRoar();
            _landingLava?.TriggerLandingImpact();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight landing fx failed: " + e.Message);
        }
    }

    private void PlayLandingDust()
    {
        try
        {
            if (NCombatRoom.Instance?.BackCombatVfxContainer is not { } host || !host.IsInsideTree() ||
                GetParent() is not NCreature owner) return;
            Transform2D frame = host.GetGlobalTransform().AffineInverse() * owner.GetGlobalTransform();
            DragonbornLandingDust.Play(host, frame);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("landing dust failed: " + e.Message);
        }
    }

    private (string, float)[] BlendPose((string, float)[] a, (string, float)[] b, float t)
    {
        t = Clamp01(t);
        int n = 0;
        for (int i = 0; i < a.Length && n < _poseBlend.Length; i++)
        {
            string bone = a[i].Item1;
            float bv = 0f;
            for (int j = 0; j < b.Length; j++)
            {
                if (b[j].Item1 == bone) { bv = b[j].Item2; break; }
            }
            _poseBlend[n++] = (bone, Mathf.Lerp(a[i].Item2, bv, t));
        }
        for (int j = 0; j < b.Length && n < _poseBlend.Length; j++)
        {
            string bone = b[j].Item1;
            bool found = false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].Item1 == bone) { found = true; break; }
            }
            if (!found) _poseBlend[n++] = (bone, b[j].Item2 * t);
        }
        for (int k = n; k < _poseBlend.Length; k++) _poseBlend[k] = ("", 0f);
        return _poseBlend;
    }

    private static float AccelProgress(float u, float a)
    {
        u = Clamp01(u);
        a = Mathf.Clamp(a, 0.01f, 0.9f);
        float total = 1f - 0.5f * a;
        float dist = u < a ? 0.5f * u * u / a : 0.5f * a + (u - a);
        return Clamp01(dist / total);
    }

    private void PlayLandingReveal()
    {
        DragonbornTransformSfx.PlayRoar();
        try
        {
            if (NCombatRoom.Instance is not { } room || !room.IsInsideTree()) return;
            if (AnchorGlobal("torso", new Vector2(455f, 347f)) is not { } chest) return;
            DragonbornRevealFlash.Play(room, chest);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("reveal flash failed: " + e.Message);
        }
    }

    private void ApplyTransformPose((string, float)[] pose, float amount, float y, float degrees, Vector2 scale, float heat)
    {
        _activeRig?.SetTransitionPose(pose, amount);
        _transitionPivot!.Position = new Vector2(0f, y);
        _transitionPivot.RotationDegrees = degrees;
        _transitionPivot.Scale = scale;
        _transitionPivot.Modulate = Colors.White.Lerp(HotRim, heat);
        ApplyRebirthMaterial(heat);
    }

    private void FinishTransition(int stage)
    {
        _transitionTween = null;
        if (_transitionDead) return;
        bool wasFlight = _flightActive;
        _flightActive = false;
        ShowStage(stage);
        ClearTransformPose();
        if (_landingBubble == null) ReleaseLandingVoice(); // Normal completion lets the line finish on its own.
        if (wasFlight)
        {
            var lava = _landingLava;
            _landingLava = null;
            try { lava?.BeginCooldown(FlightCooldownHold, FlightCooldownFade); }
            catch (Exception e)
            {
                ModEntry.Logger.Warn("lava cooldown failed: " + e.Message);
                lava?.Stop();
            }
        }
        else
        {
            _landingLava?.Finish();
            _landingLava = null;
        }
        _rebirthBurst = null; // Its short ballistic tails finish independently.
        _activeRig?.Kick(0.9f);
        if (_clipPlayer != null && _clipPlayer.Current != DragonbornClipPlayer.Dead)
            _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Idle);
        PlayNextTransition();
    }

    private void CancelTransition()
    {
        _transitionTween?.Kill();
        _transitionTween = null;
        _flightActive = false;
        EndLandingDialogue();
        _landingLava?.Stop();
        _landingLava = null;
        _rebirthBurst?.Stop();
        _rebirthBurst = null;
        ClearTransformPose();
    }

    private void ReleaseLandingVoice()
    {
        if (_landingSpeaker is not { } speaker) return;
        _landingSpeaker = null;
        DragonbornVoice.EndLanding(speaker);
    }

    private void EndLandingDialogue()
    {
        ReleaseLandingVoice();
        var bubble = _landingBubble;
        _landingBubble = null;
        if (!GodotObject.IsInstanceValid(bubble) || bubble!.IsQueuedForDeletion()) return;
        bubble.Hide();
        bubble.QueueFree();
    }

    private void ClearTransformPose()
    {
        _activeRig?.SetTransitionPose(null);
        _activeRig?.SetWingFlap(0f);
        _activeRig?.SetMouthGlow(0f);
        ApplyRebirthMaterial(0f);
        if (_transitionPivot == null) return;
        _transitionPivot.Position = Vector2.Zero;
        _transitionPivot.RotationDegrees = 0f;
        _transitionPivot.Scale = Vector2.One;
        _transitionPivot.Modulate = Colors.White;
    }

    private void FallBackToCurrentForm(Exception e)
    {
        ModEntry.Logger.Warn("transform animation failed: " + e.Message);
        CancelTransition();
        if (!_transitionDead) ShowStage(_wantedStage);
    }

    private Vector2? AnchorGlobal(string bone, Vector2 pixel)
    {
        if (_activeRig?.BoneAnchorGlobal(bone, pixel) is { } point) return point;
        return _sprite?.Texture == null ? null : _sprite.ToGlobal(pixel - _sprite.Texture.GetSize() * 0.5f);
    }

    private Vector2? LandingMouth()
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _transitionDead || _stage != 2) return null;
        return AnchorGlobal("head", new Vector2(528f, 122f));
    }

    private void SpawnRisePool()
    {
        if (_transitionJetStarted) return;
        _transitionJetStarted = true;
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } host) return;
        Vector2 floor = ToGlobal(new Vector2(0f, -2f));
        var inv = host.GetGlobalTransform().AffineInverse();
        Vector2 at = inv * floor;
        float scale = (inv * ToGlobal(Vector2.Right * 128f)).DistanceTo(inv * ToGlobal(Vector2.Zero));
        if (scale > 1f) DragonbornLavaRing.Play(host, at, scale, duration: 2.75f, opening: 0.36f);
    }

    private void ShowLandingLine()
    {
        try
        {
            if (NCombatRoom.Instance?.CombatVfxContainer is not { } host || !host.IsInsideTree()) return;
            if (_sprite?.Texture == null) return;
            // Use the grounded silhouette: the live rig may still hold the previous frame's dive pose.
            Vector2 texCenter = _sprite.Texture.GetSize() * 0.5f;
            Vector2 hornLeft = _sprite.ToGlobal(new Vector2(414f, 25f) - texCenter);
            Vector2 hornRight = _sprite.ToGlobal(new Vector2(550f, 25f) - texCenter);
            var canvas = host.GetCanvasTransform();
            var hostToViewport = host.GetGlobalTransformWithCanvas();
            Vector2 left = canvas * hornLeft;
            Vector2 right = canvas * hornRight;
            float sx = hostToViewport.X.Length();
            float sy = hostToViewport.Y.Length();
            if (sx < 0.001f || sy < 0.001f) return;
            Rect2 viewport = host.GetViewportRect();
            float headY = Mathf.Min(left.Y, right.Y);
            float margin = (canvas * ToGlobal(Vector2.Up * 37f)).DistanceTo(canvas * GlobalPosition);
            Vector2 shown = new((left.X + right.X) * 0.5f, headY - margin);
            float widthFit = (viewport.Size.X - 16f) / (312f * sx);
            float heightFit = (shown.Y - viewport.Position.Y - 10f) / (151f * sy);
            float fit = Mathf.Clamp(Mathf.Min(widthFit, heightFit), 0.62f, 1f);
            float minX = viewport.Position.X + 8f + 88f * sx * fit;
            float maxX = viewport.End.X - 8f - 216f * sx * fit;
            float minY = viewport.Position.Y + 10f + 151f * sy * fit;
            if (shown.Y < minY)
            {
                // Exceptionally little room above the horns: put it to the side, never over them.
                float asideRight = Mathf.Max(left.X, right.X) + 34f * sx + 88f * sx * fit;
                float asideLeft = Mathf.Min(left.X, right.X) - 34f * sx - 216f * sx * fit;
                if (asideRight <= maxX) shown.X = asideRight;
                else if (asideLeft >= minX) shown.X = asideLeft;
                shown.Y = minY;
            }
            if (maxX > minX) shown.X = Mathf.Clamp(shown.X, minX, maxX);
            var bubble = NSpeechBubbleVfx.Create(LandingLine, DialogueSide.Left, canvas.AffineInverse() * shown, 3.25, VfxColor.Red);
            if (bubble == null) return;
            _landingBubble = bubble;
            bubble.TreeExited += () =>
            {
                if (!ReferenceEquals(_landingBubble, bubble)) return;
                _landingBubble = null;
                ReleaseLandingVoice();
            };
            bubble.MouseFilter = Control.MouseFilterEnum.Ignore;
            bubble.Scale = Vector2.One * fit;
            host.AddChild(bubble);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("transform speech failed: " + e.Message);
        }
    }

    private void SpawnFlightLava()
    {
        if (_transitionJetStarted) return;
        _transitionJetStarted = true;
        try
        {
            var room = NCombatRoom.Instance;
            if (_transitionDead || room == null || LandingMouth() is not { } mouth) return;
            if (GetParent() is not NCreature owner) return;
            var ownerSpace = owner.GetGlobalTransform();
            Vector2 floor = ownerSpace * (Vector2.Up * 2f);
            float unit = (ownerSpace * Vector2.Right).DistanceTo(ownerSpace.Origin);
            if (unit <= 0.001f) return;
            Vector2 rightWorld = GetGlobalTransform() * new Vector2(_flightFloorRight, 0f);
            float endX = (rightWorld.X - floor.X) / unit;
            if (endX < 120f) endX = 120f;
            _landingLava = DragonbornTransformLava.CreateFlight(room, floor, unit, endX, mouth, LandingMouth);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight lava failed: " + e.Message);
        }
    }

    private static float Clamp01(float x) => Mathf.Clamp(x, 0f, 1f);
    private static float Progress(float lo, float hi, float t) => Mathf.Clamp((t - lo) / (hi - lo), 0f, 1f);
    private static float Ease(float lo, float hi, float t)
    {
        float u = Progress(lo, hi, t);
        return u * u * (3f - 2f * u);
    }
}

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

    // ---- 1→2 飞龙变身时间线：平铺双翼滑翔（全程不扇翅）----
    private const float FlightRevealHold = 0.50f;  // 空中亮相：直接在巡航高度滞空亮相，衔接飞行
    internal const float FlightJetStart = 0.10f;
    internal const float FlightLeg1 = 1.60f;      // 第一趟：家位置 → 屏幕右缘外（边飞边喷）
    private const float FlightLeg2 = 1.20f;      // 第二趟：左缘外 → 家位置上方（只飞不喷，末段仰翼刹车）
    private const float FlightHover = 0.42f;     // 悬停蓄势：展翼滞空轻浮 + 下沉蓄力
    private const float FlightDrop = 0.50f;      // 俯冲：收翼后掠 → 展翼制动落地
    private const float FlightSettle = 0.46f;    // 落地回弹收势（切回站立红龙）
    private const float FlightTotal = FlightRevealHold + FlightLeg1 + FlightLeg2 + FlightHover + FlightDrop + FlightSettle;
    private const float FlightCooldownHold = 1.65f;
    private const float FlightCooldownFade = 1.15f;
    private const int FlightPoseCapacity = 16;

    // 平飞滑翔形态（rig2g）画布尺寸与龙体内容边界（母图像素，见 glide_art/build_glide_parts.py）
    private const float GlideCanvasW = 2496f;
    private const float GlideCanvasH = 1664f;
    private const float GlideCenterY = 860f;
    private const float GlideHalfSpan = 1220f;
    private const float GlideContentTop = 526f;
    private const float GlideContentBottom = 1283f;
    private const float GlideMouthX = 1675f;
    private const float GlideMouthY = 800f;

    private static readonly Color HotRim = new(1.30f, 1.12f, 0.86f);

    private static readonly (string, float)[] Crouch =
        { ("torso", 9f), ("head", 8f), ("arm_l", -15f), ("arm_r", 16f), ("tail_0", -10f) };
    private static readonly (string, float)[] Unfold =
        { ("wing_l", 27f), ("wing_r", -31f), ("torso", -7f), ("head", 12f), ("leg_l", 12f), ("leg_r", -9f) };
    private static readonly (string, float)[] Sweep =
        { ("neck", 32f), ("head", 21f), ("wing_l", 10f), ("wing_r", -13f), ("fore_l", -8f), ("fore_r", 8f) };

    // ---- 平飞滑翔姿态角（度） ----
    private const float FlightRevealPitch = 4f;   // 亮相
    private const float FlightStartPitch = 10f;   // 起飞
    private const float FlightSprayPitch = 22f;   // 喷吐时俯角
    private const float FlightReturnPitch = 10f;  // 回飞入画
    private const float FlightLaunchHeat = 0.26f;

    // 站立红龙(rig2)落地姿势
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

    // 平飞滑翔几何（PrepareFlightMetrics 用视口范围换算）
    private float _glideScale = 0.46f;
    private float _glideCenterUp = 375f;
    private float _glideExtUp = 145f;
    private float _glideExtDown = 145f;
    private float _flightLandY = 230f;

    // 飞行附加姿势缓冲（平飞段写 rig2g 骨骼，落地段写站立 rig2 骨骼）
    private readonly RigBoneOffset[] _flightBones = new RigBoneOffset[FlightPoseCapacity];
    private int _flightBoneCount;

    // 第三形态变身落地帧动画（v1.4.41 试验版）：art/characters/land/land_00..120（WebP，1220×632，30fps 121 帧 ≈ 4.03s；v0.10.6 换「巨龙降落准备动作」素材）
    private const int LandMaxFrames = 160;
    private const float LandFps = 30f;
    private const float LandReturnFade = 0.25f;      // 末帧站立姿态与 rig2 站立红龙交叉淡化时长
    private const float LandDisplayScale = 1.0491f;  // 1220×632 帧显示倍率：末帧站立龙可见高 438px → 459.5px（与 rig2 站立等高）
    private const float LandAnchorX = 640.0f;        // 末帧站立龙水平中心（1220 画布坐标）
    private const float LandAnchorY = 582.0f;        // 末帧站立龙脚底 y（1220 画布坐标）
    private const int LandTouchdownFrame = 78;       // 新落地素材（v0.10.6）：帧 78 四足落地稳定（底 y 582 起不变）= 30fps 下约 2.60s 触地
    private const float LandChestX = 10f;            // 开场亮相闪光胸口锚点（局部坐标）
    private const float LandChestY = -200f;
    private AnimatedSprite2D? _landSprite;
    private bool _landReady;
    private bool _landActive;
    private bool _landTouched;
    private bool _landFading;
    private float _landDuration = 4.467f;

    // 第三形态变身掠飞段（v1.4.44）：art/characters/flight/flight_00..51.png（1024×576，30fps 52 帧 ≈ 1.73s，源第 30–81 帧：起手抬翼→喷火→收火）
    // 路径：原位起手即向右掠飞喷吐、越飞越快直至完全飞出屏幕右缘；随后落地段整段从屏幕左缘外减速滑入原位，第 40 帧触地时到位收尾
    private const int ThruMaxFrames = 64;
    private const float ThruFps = 30f;
    private const float ThruDisplayScale = 0.93f;    // 新掠飞帧为源像素 1:1 紧画布（1236×640），显示 ×0.93 后首帧高约 469px（与旧掠飞一致）
    private const float ThruAnchorX = 612.5f;        // 首帧龙体水平中心（紧画布坐标）
    private const float ThruAnchorY = 632.0f;        // 首帧龙爪底 y（紧画布坐标）
    private const float ThruSkyFraction = 0.44f;     // 掠飞时龙爪底落在视口高度 44% 处（按视口本地坐标实时换算）
    private const float ThruExtLeft = 611.5f;        // 锚点左侧最大延伸（全片并集，紧画布像素）
    private const float ThruExitMargin = 24f;        // 出屏额外余量
    private const float ThruSpeedPow = 1.3f;         // 出屏缓加速指数：x = exitX * p^1.3
    private const float ThruJetStart = 0.10f;        // 掠飞喷吐段出火时刻（新动画源帧 18 起已大张嘴，起飞后 0.10s 出火）
    private const float ThruJetEnd = 1.05f;          // 收火时刻（源帧约 50 闭嘴 ≈ 输出帧 32 / 1.07s，尾段 drain 0.20s 淡出）
    private const float ThruMouthCanvasX = 932.0f;   // 新动画实测嘴部喷口（紧画布坐标）
    private const float ThruMouthCanvasY = 424.0f;
    private const float ThruJetAngleDeg = 57f;       // 喷流俯角（自水平向下）：嘴→地面落点，落点在龙前下方更近处
    private const float LandEnterMargin = 24f;       // 落地段入场：左缘外额外余量
    private const float LandSkyFraction = 0.175f;    // 落地段入场额外高度：起始比原位高出屏高 17.5%（约 -189px），触地前平稳降到 0
    private AnimatedSprite2D? _thruSprite;
    private bool _thruReady;
    private bool _thruActive;
    private float _thruDuration = 1.733f;
    private float _thruExitX = 1737f;
    private float _thruGroundY = -238f;
    private float _landEnterX = -1240f;
    private float _landEnterY = -189f;
    private float _thruImpactDx = 482f;              // 动画火焰射线延伸与地面交点相对龙 pivot 的前伸距离（按当前飞行高度换算）
    private float _thruLavaStartLocal = 0f;          // 岩浆带起点（首帧落点）本节点局部 x
    private float _thruLavaEndLocal = 1363f;         // 岩浆带终点（屏幕右缘）本节点局部 x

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
        StopGuardTweenKeepingForm();
    }

    internal void OnTransformOwnerRevive(int stage)
    {
        _transitionDead = false;
        CancelGuardFormInstant();
        SetStage(stage, false);
        if (stage == 2 && OwnerBlockValue() > 0 && GuardRigReady) EnterGuardForm(false);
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
            _guardOnTransformFinish = next == 2;
            if (next == 2 && GetParent() is NCreature owner)
            {
                _landingSpeaker = owner.Entity;
                DragonbornVoice.BeginLanding(_landingSpeaker);
            }
            _transitionTween = CreateTween();
            if (next == 2 && _thruReady && _thruSprite != null && _landReady && _landSprite != null)
            {
                // v1.4.42：整段变身 = 掠飞帧动画（右出屏→左缘入→回中）+ 落地帧动画（v1.4.41）
                BeginThruFlight();
                float total = _thruDuration + _landDuration + LandReturnFade;
                _transitionTween.TweenMethod(Callable.From<float>(AdvanceThruFlight), 0f, total, total);
                _transitionTween.TweenCallback(Callable.From(() => FinishTransition(next)));
            }
            else if (next == 2 && _landReady && _landSprite != null)
            {
                // v1.4.41 试验版：整段变身演出改播落地帧动画（不再掠飞与喷岩浆）；缺帧时回退旧滑翔骨架流程
                BeginLandIntro();
                float total = _landDuration + LandReturnFade;
                _transitionTween.TweenMethod(Callable.From<float>(AdvanceLandIntro), 0f, total, total);
                _transitionTween.TweenCallback(Callable.From(() => FinishTransition(next)));
            }
            else if (next == 2)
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

    /// <summary>第三形态变身落地段（v1.4.41 试验版）：加载 art/characters/land/land_00..NN；缺帧时自动回退旧滑翔骨架流程。</summary>
    private void BuildLandFrames()
    {
        try
        {
            if (!DragonbornSettings.FrameAnimEnabled)
            {
                DragonArt.PurgeFrameAnimCache();
                ModEntry.Logger.Info("frame anim off: stage2 transform uses 2D glide rig");
                return;
            }
            var frames = new SpriteFrames();
            frames.AddAnimation("land");
            int count = 0;
            for (int i = 0; i < LandMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/land/land_" + i.ToString("00"), false);
                if (tex == null) break;
                frames.AddFrame("land", tex);
                count++;
            }
            if (count < 2) return;
            frames.SetAnimationSpeed("land", LandFps);
            frames.SetAnimationLoop("land", false);
            _landSprite = new AnimatedSprite2D
            {
                Name = "LandFrames",
                SpriteFrames = frames,
                Animation = "land",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            };
            _transitionPivot!.AddChild(_landSprite);
            _landDuration = count / LandFps;
            _landReady = true;
            ModEntry.Logger.Info($"stage2 landing frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("landing frames init failed: " + e.Message);
        }
    }

    /// <summary>第三形态变身掠飞段（v1.4.42）：加载 art/characters/flight/flight_00..NN；缺帧时自动跳过掠飞只播落地。</summary>
    private void BuildThruFrames()
    {
        try
        {
            if (!DragonbornSettings.FrameAnimEnabled) return;
            var frames = new SpriteFrames();
            frames.AddAnimation("flight");
            int count = 0;
            for (int i = 0; i < ThruMaxFrames; i++)
            {
                Texture2D? tex = DragonArt.Load("characters/flight/flight_" + i.ToString("00"), false);
                if (tex == null) break;
                frames.AddFrame("flight", tex);
                count++;
            }
            if (count < 2) return;
            frames.SetAnimationSpeed("flight", ThruFps);
            frames.SetAnimationLoop("flight", false);
            _thruSprite = new AnimatedSprite2D
            {
                Name = "ThruFrames",
                SpriteFrames = frames,
                Animation = "flight",
                Centered = false,
                Visible = false,
                TextureFilter = CanvasItem.TextureFilterEnum.Linear,
            };
            _transitionPivot!.AddChild(_thruSprite);
            _thruDuration = count / ThruFps;
            _thruReady = true;
            ModEntry.Logger.Info($"stage2 flight-through frames loaded: {count}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight-through frames init failed: " + e.Message);
        }
    }

    private void PrepareThruMetrics()
    {
        // 回退常量（按 1920x1080 实测换算：魔王枢轴约在屏宽 29% / 屏高 66% 处）
        float left = -557f, right = 1363f, top = -713f, bottom = 367f;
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
            ModEntry.Logger.Warn("flight-through viewport bounds unavailable: " + e.Message);
        }
        // 高空巡航：龙爪底固定在视口高度 ThruSkyFraction 处（约 44%），龙体 400px 高 → 顶部约在屏高 7%
        float screenH = Mathf.Max(180f, bottom - top);
        _thruGroundY = top + ThruSkyFraction * screenH;
        // 掠飞右飞离屏：尾侧（左延伸）完全过右缘
        _thruExitX = right + ThruExtLeft * ThruDisplayScale + ThruExitMargin;
        // 落地段入场起点：锚点左侧整幅画布（LandAnchorX×缩放）完全在左缘外；起始高度比原位高出屏高 17.5%
        _landEnterX = left - LandAnchorX * LandDisplayScale - LandEnterMargin;
        _landEnterY = -LandSkyFraction * screenH;
        _flightFloorRight = right; // SpawnFlightLava 的地面岩浆带终点（屏幕右缘）
        // 引擎喷流落点：从新动画实测嘴部向下按 ThruJetAngleDeg 俯角斜喷，与地面线（画布 y = 锚点 y − 飞行高度）相交
        float canvasGroundY = ThruAnchorY - _thruGroundY / ThruDisplayScale;
        float tanAngle = Mathf.Tan(Mathf.DegToRad(ThruJetAngleDeg));
        float impactCanvasX = ThruMouthCanvasX + (canvasGroundY - ThruMouthCanvasY) / tanAngle;
        _thruImpactDx = (impactCanvasX - ThruAnchorX) * ThruDisplayScale;
    }

    private void BeginThruFlight()
    {
        _thruActive = true;
        _landActive = false;
        _landTouched = false;
        _landFading = false;
        ShowStage(2);
        PrepareThruMetrics();
        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            r.Visible = false;
            r.SetProcess(false);
        }
        if (_rig2b != null)
        {
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
        }
        _glideActive = false;
        _rigActive = false;
        _activeRig = null;
        if (_sprite != null) _sprite.Visible = false;
        if (_landSprite != null)
        {
            _landSprite.Stop();
            _landSprite.Visible = false;
            _landSprite.Modulate = Colors.White;
        }
        if (_thruSprite != null)
        {
            _thruSprite.Position = new Vector2(-ThruAnchorX * ThruDisplayScale, -ThruAnchorY * ThruDisplayScale);
            _thruSprite.Scale = Vector2.One * ThruDisplayScale;
            _thruSprite.Modulate = Colors.White;
            _thruSprite.Frame = 0;
            _thruSprite.Visible = true;
            _thruSprite.Play("flight");
        }
        _transitionPivot!.Position = new Vector2(0f, _thruGroundY);
        _transitionPivot.RotationDegrees = 0f;
        _transitionPivot.Scale = Vector2.One;
        _transitionPivot.Modulate = Colors.White;
        ApplyGroundShadow(ShadowFormAir, 0.22f);
        PlayLandingReveal();
        AdvanceRebirth(LandReveal, LandReveal, 0.92f, heavy: true);
    }

    private void AdvanceThruFlight(float elapsed)
    {
        if (_transitionDead || _transitionPivot == null) return;
        try
        {
            if (_thruActive)
            {
                if (elapsed < _thruDuration)
                {
                    // 掠飞喷吐段：原位 → 右缘外，缓加速（p^1.3），喷火帧随精灵一路播到完全出屏
                    float p = Clamp01(elapsed / _thruDuration);
                    float x = _thruExitX * Mathf.Pow(p, ThruSpeedPow);
                    _transitionPivot.Position = new Vector2(x, _thruGroundY);
                    // 掠飞喷吐：张嘴段出火后地面铺开岩浆坑带（落点 = 龙 pivot + 喷流射线地面交点），随龙右移铺到屏幕右缘
                    if (elapsed >= ThruJetStart && !_transitionJetStarted) SpawnFlightLava();
                    if (_landingLava != null)
                    {
                        float lavaSpan = Mathf.Max(1f, _thruLavaEndLocal - _thruLavaStartLocal);
                        _landingLava.SetProgress(Clamp01((x + _thruImpactDx - _thruLavaStartLocal) / lavaSpan));
                        _landingLava.Advance(elapsed);
                    }
                    return;
                }
                // 出屏结束：隐藏掠飞精灵，无缝切到落地段（自屏幕左缘外高空滑入入场）
                _thruActive = false;
                if (_thruSprite != null)
                {
                    _thruSprite.Stop();
                    _thruSprite.Visible = false;
                    _thruSprite.Modulate = Colors.White;
                }
                BeginLandIntro();
            }
            if (_landActive) AdvanceLandIntro(elapsed - _thruDuration);
            // 岩浆坑带在落地段继续保持沸腾/计时（落地结束由 FinishTransition 转入消散）
            _landingLava?.Advance(elapsed);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("thru flight advance failed: " + e.Message);
        }
    }

    private void BeginLandIntro()
    {
        _landActive = true;
        _landTouched = false;
        _landFading = false;
        ShowStage(2);
        try
        {
            PrepareThruMetrics();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("land metrics fallback: " + e.Message);
        }
        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            r.Visible = false;
            r.SetProcess(false);
        }
        if (_rig2b != null)
        {
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
        }
        _glideActive = false;
        _rigActive = false;
        _activeRig = null;
        if (_sprite != null) _sprite.Visible = false;
        if (_landSprite != null)
        {
            _landSprite.Position = new Vector2(-LandAnchorX * LandDisplayScale, -LandAnchorY * LandDisplayScale);
            _landSprite.Scale = Vector2.One * LandDisplayScale;
            _landSprite.Modulate = Colors.White;
            _landSprite.Frame = 0;
            _landSprite.Visible = true;
            _landSprite.Play("land");
        }
        _transitionPivot!.Position = new Vector2(_landEnterX, _landEnterY);
        _transitionPivot.RotationDegrees = 0f;
        _transitionPivot.Scale = Vector2.One;
        _transitionPivot.Modulate = Colors.White;
        ApplyGroundShadow(ShadowFormAir, 0.22f);
        PlayLandingReveal();
        AdvanceRebirth(LandReveal, LandReveal, 0.92f, heavy: true);
    }

    private void AdvanceLandIntro(float elapsed)
    {
        if (_transitionDead || _transitionPivot == null || !_landActive) return;
        try
        {
            // v1.4.44/45 入场：落地段整段从屏幕左缘外的高空滑入——横向减速滑到原位、纵向从高空（+屏高 17.5%）平滑降到 0，
            // 两条曲线都在第 LandTouchdownFrame(78) 帧触地（2.60s）时正好归零，平稳落地
            float enterDur = LandTouchdownFrame / LandFps;
            float enterP = Clamp01(elapsed / enterDur);
            float enterX = enterP >= 1f ? 0f : _landEnterX * (1f - enterP * (2f - enterP));
            float enterY = enterP >= 1f ? 0f : _landEnterY * (1f - enterP * enterP * (3f - 2f * enterP));
            _transitionPivot.Position = new Vector2(enterX, enterY);
            if (!_landTouched && elapsed >= LandTouchdownFrame / LandFps)
            {
                _landTouched = true;
                OnLandTouchdown();
            }
            if (!_landFading && elapsed >= _landDuration) StartLandReturn();
            if (_landFading)
            {
                float p = Clamp01((elapsed - _landDuration) / LandReturnFade);
                float e = p * p * (3f - 2f * p);
                if (_landSprite != null) _landSprite.Modulate = new Color(1f, 1f, 1f, 1f - e);
                if (_guardForm) SetGuardVisualAlpha(e);
                else if (_rig2 != null && _rig2.Visible) _rig2.Modulate = new Color(1f, 1f, 1f, e);
                else if (_sprite != null) _sprite.Modulate = new Color(1f, 1f, 1f, e);
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("land advance failed: " + e.Message);
        }
    }

    /// <summary>落地帧动画播完：末帧定格，交叉淡入下一形态（首次进入第三形态默认格挡形态 rig2b，其余为站立红龙 rig2；在 AdvanceLandIntro 中按 elapsed 驱动透明度）。</summary>
    private void StartLandReturn()
    {
        _landFading = true;
        if (_landSprite != null)
        {
            int last = Mathf.Max(0, _landSprite.SpriteFrames.GetFrameCount("land") - 1);
            _landSprite.Frame = last;
            _landSprite.Stop();
            _landSprite.Modulate = Colors.White;
            _landSprite.Visible = true;
        }
        if (_guardOnTransformFinish && GuardRigReady && _stage == 2 && !_guardForm)
        {
            // v1.4.48：首次进入第三形态 → 落地末帧直接交叉淡入格挡形态（四足 rig2b），不再先淡回站立 rig2
            EnterGuardForm(false);
            SetGuardVisualAlpha(0f);
            if (_rig2 != null)
            {
                _rig2.Visible = false;
                _rig2.SetProcess(false);
                _rig2.Modulate = Colors.White;
            }
        }
        else if (_rig2 != null && _rig2.PartsOk)
        {
            _rig2.Visible = true;
            _rig2.SetProcess(true);
            _rig2.Place(_standArtScale, _standLift, _standTexSize);
            _rig2.SetIdleWeight(0f);
            _rig2.SetFlightPose(null, 0);
            _rig2.SetMouthGlow(0f);
            _rig2.Modulate = new Color(1f, 1f, 1f, 0f);
            _rigActive = true;
            _activeRig = _rig2;
        }
        else if (_sprite != null)
        {
            _sprite.Visible = true;
            _sprite.Modulate = new Color(1f, 1f, 1f, 0f);
        }
    }

    private void OnLandTouchdown()
    {
        ShowLandingLine();
        PlayLandingDust();
        try
        {
            DragonbornTransformSfx.PlayRoar();
            ApplyGroundShadow(ShadowFormForState(), 0.20f);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("land touchdown fx failed: " + e.Message);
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
        _flightBoneCount = 0;
        ShowStage(2);
        try
        {
            PrepareFlightMetrics();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight metrics fallback: " + e.Message);
        }
        EnterGlideRig();
        ApplyTransformPose(LandPose, 0f, _flightStartY, FlightRevealPitch, Vector2.One, 0.92f);
        _transitionPivot!.Position = FlightPivotPosition(0f, _flightStartY, FlightRevealPitch);
        _activeRig?.PulseMouthGlow(0.55f);
        // 揭示闪光和龙吼仍在空中变身时播放；台词只在触地时播放。
        PlayLandingReveal();
        AdvanceRebirth(LandReveal, LandReveal, 0.92f, heavy: true);
    }

    /// <summary>切到平飞滑翔形态（rig2g）：隐藏站立 rig，平铺双翼悬空。</summary>
    private void EnterGlideRig()
    {
        if (_rig2g == null || !_rig2g.PartsOk)
        {
            _glideActive = false;
            return;
        }
        foreach (var r in new[] { _rig0, _rig1, _rig2 })
        {
            if (r == null) continue;
            r.Visible = false;
            r.SetProcess(false);
        }
        if (_rig2b != null)
        {
            _rig2b.Visible = false;
            _rig2b.SetProcess(false);
        }
        _glideActive = true;
        _rigActive = true;
        _activeRig = _rig2g;
        _rig2g.Visible = true;
        _rig2g.SetProcess(true);
        _rig2g.Place(_glideScale, 0f, new Vector2(GlideCanvasW, GlideCanvasH));
        _rig2g.SetIdleWeight(0f);
        _rig2g.SetFlightPose(null, 0);
        _rig2g.SetWingFlap(0f);
        _rig2g.SetMouthGlow(0f);
        if (_sprite != null) _sprite.Visible = false;
        ApplyGroundShadow(ShadowFormAir, 0.22f);
    }

    /// <summary>落地瞬间从平飞形态切回站立红龙（配落地尘土/冲击掩盖切换）。</summary>
    private void LeaveGlideRig()
    {
        if (!_glideActive) return;
        _glideActive = false;
        if (_rig2g != null)
        {
            _rig2g.Visible = false;
            _rig2g.SetProcess(false);
            _rig2g.SetFlightPose(null, 0);
            _rig2g.SetIdleWeight(1f);
            _rig2g.SetMouthGlow(0f);
        }
        if (_rig2 != null && _rig2.PartsOk)
        {
            _rig2.Visible = true;
            _rig2.SetProcess(true);
            _rig2.Place(_standArtScale, _standLift, _standTexSize);
            _rig2.SetIdleWeight(0f);
            _rig2.SetFlightPose(null, 0);
            _rig2.SetMouthGlow(0f);
            _rigActive = true;
            _activeRig = _rig2;
            if (_sprite != null) _sprite.Visible = false;
        }
        else
        {
            _rigActive = false;
            _activeRig = null;
            if (_sprite != null) _sprite.Visible = true;
        }
        ApplyGroundShadow(ShadowFormForState(), 0.20f);
    }

    private void PrepareFlightMetrics()
    {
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

        float screenW = Mathf.Max(240f, right - left);
        float screenH = Mathf.Max(180f, bottom - top);
        // 平飞形态缩放：翼展约占屏宽 62%，龙体内容中心即旋转中心
        float scale = Mathf.Clamp(0.62f * screenW / (GlideHalfSpan * 2f), 0.24f, 0.62f);
        _glideScale = scale;
        _glideCenterUp = (GlideCanvasH - GlideCenterY) * scale;
        _glideExtUp = (GlideCenterY - GlideContentTop) * scale;
        _glideExtDown = (GlideContentBottom - GlideCenterY) * scale;
        _flightHalfW = GlideHalfSpan * scale;
        _flightArtH = 2f * _glideCenterUp;            // FlightPivotPosition 绕内容中心旋转
        _flightFloorRight = right;
        float exitMargin = _flightHalfW * 1.05f + 24f;
        _flightExitX = right + exitMargin;
        _flightEnterX = left - exitMargin;

        // 巡航高度：龙体顶边在屏高 12% 处（高空滑翔，尽量远离地面战场）；兜底不低于屏高 70%
        float desiredTop = top + 0.12f * screenH;
        float cruiseCenterY = desiredTop + _glideExtUp;
        float lowestCenterY = bottom - 0.30f * screenH - _glideExtDown;
        if (cruiseCenterY > lowestCenterY) cruiseCenterY = lowestCenterY;
        _flightCruiseY = cruiseCenterY + _glideCenterUp;
        _flightHoverY = _flightCruiseY - 10f;
        // 第二形态红龙魔本就在空中：变身直接以巡航高度出场，不再有从地面升起的过程
        _flightStartY = _flightCruiseY;
        // 落地：龙体底边刚好贴地
        _flightLandY = _glideCenterUp - _glideExtDown;
    }

    private void AdvanceFlight(float elapsed)
    {
        if (_transitionDead || _transitionPivot == null) return;
        try
        {
            const float T1 = FlightLeg1;
            const float T2 = FlightLeg1 + FlightLeg2;
            const float T3 = T2 + FlightHover;
            const float T4 = T3 + FlightDrop;

            // The lava subsystem uses time relative to the start of forward flight, not the reveal.
            float t = elapsed - FlightRevealHold;
            float x = 0f, y = 0f, rot = 0f, heat = 0f;
            Vector2 scale = Vector2.One;
            (string, float)[] pose = LandPose;
            float poseWeight = 0f;
            float progress = 1f;
            float mouthGlow = 0f;
            Vector2? aimWorld = null;
            float aimWeight = 0f;

            // 平飞形态（rig2g）附加姿势：平铺翼面弹性 / 翼尖滞后 / 尾巴拖曳 / 四肢轻摆
            float gWingL = 0f, gWingR = 0f, gTipL = 0f, gTipR = 0f, gTail1 = 0f, gTail2 = 0f;
            float gDxWingL = 0f, gDxWingR = 0f, gDyWingL = 0f, gDyWingR = 0f, gSWingL = 1f, gSWingR = 1f;
            // 四肢（正角=向后摆/朝尾部方向，负角=向前摆）
            float gHindL = 0f, gHindR = 0f, gForeL = 0f, gForeR = 0f;
            // 落地段（站立 rig2）附加姿势
            float sWingL = 0f, sWingR = 0f, sWingScale = 1f, sNeck = 0f, sHead = 0f;
            float sTail0 = 0f, sTail1 = 0f, sTail2 = 0f, sTail3 = 0f;

            // 滑翔呼吸公共相位：翼面缓慢起伏带动身体上下浮动与轻微滚转，尾/四肢按各自相位滞后跟随
            float phW = elapsed * 2.15f;
            float phT = elapsed * 2.35f;
            float dih = 3.4f * Mathf.Sin(phW);                 // 翼根起伏
            float tipWave = 5.6f * Mathf.Sin(phW - 0.9f);      // 翼尖滞后
            float bodyBob = 9.0f * Mathf.Sin(phW - 0.55f);     // 身体随翼面浮沉
            float rollWave = 1.4f * Mathf.Sin(phW - 0.35f);    // 轻微滚转
            float wingScaleWave = 1f - 0.022f * Mathf.Sin(phW);
            float tailWave1 = 5.2f * Mathf.Sin(phT);
            float tailWave2 = 7.8f * Mathf.Sin(phT - 0.75f);
            float legWaveHL = 3.0f * Mathf.Sin(phW - 1.05f);
            float legWaveHR = 3.0f * Mathf.Sin(phW - 1.35f);
            float legWaveFL = 2.6f * Mathf.Sin(phW - 1.25f);
            float legWaveFR = 2.6f * Mathf.Sin(phW - 1.55f);

            if (elapsed < FlightRevealHold)
            {
                // ---- 空中变身亮相：直接在高空平铺双翼滞空 0.5 秒（不从地面升空），随后衔接掠飞 ----
                float p = Clamp01(elapsed / FlightRevealHold);
                float fadeOut = 1f - Ease(0.72f, 1f, p);                  // 末段收势，保证与下一段衔接平滑
                float floatY = 4f * Mathf.Sin(elapsed * 5.2f) * fadeOut;
                x = 0f;
                y = _flightCruiseY + floatY;
                rot = Mathf.Lerp(FlightRevealPitch, FlightStartPitch, Ease(0.2f, 1f, p))
                      + 1.2f * Mathf.Sin(elapsed * 2.5f) * fadeOut;
                heat = Mathf.Lerp(0.92f, FlightLaunchHeat, Ease(0f, 0.8f, p));
                mouthGlow = Mathf.Lerp(0.45f, 1f, Ease(0.1f, 0.9f, p));
                aimWorld = _root?.ToGlobal(new Vector2(10f, 0f));
                aimWeight = 0.25f;
                float settle = 1f - Ease(0.05f, 0.85f, p);                 // 亮相初段翼面略抬，随后压平
                float env = Ease(0.2f, 1f, p);                             // 滑翔弹性随展翼逐渐出现
                gWingL += 8f * settle + dih * env;
                gWingR -= 8f * settle + dih * env;
                gTipL += 5f * settle + tipWave * env;
                gTipR -= 5f * settle + tipWave * env;
                gTail1 += tailWave1 * env;
                gTail2 += tailWave2 * env;
                float legEnv = Ease(0.15f, 1f, p);
                gHindL += (1.5f + legWaveHL) * legEnv;
                gHindR += (1.5f + legWaveHR) * legEnv;
                gForeL += (-1.0f + legWaveFL) * legEnv;
                gForeR += (-1.0f + legWaveFR) * legEnv;
            }
            else if (t < T1)
            {
                // ---- 第一趟：平铺滑翔加速掠飞——先微抬拉高，再俯冲下压贴近落点喷吐岩浆 ----
                float u = Clamp01(t / FlightLeg1);
                float pe = AccelProgress(u, 0.16f);
                x = Mathf.Lerp(0f, _flightExitX, pe);
                float launchLift = -14f * Mathf.Sin(Clamp01(t / 0.36f) * Mathf.Pi);   // 起飞微抬
                float glideDown = 48f * Ease(0.05f, 0.62f, t);                         // 俯冲下压贴近岩浆落点
                float bobEnv = Ease(0f, 0.28f, t);
                y = _flightCruiseY + launchLift + glideDown + bodyBob * bobEnv + 3.0f * Mathf.Sin(t * 7.4f) * bobEnv;
                float spray = Ease(0.22f, 0.6f, t);
                rot = Mathf.Lerp(FlightStartPitch, FlightSprayPitch + 6f, Ease(0f, 0.46f, t))
                      + Mathf.Sin(t * 2.1f) * 1.8f
                      + rollWave
                      - 4f * Ease(0.82f, 1f, t)                                        // 离场前微微拉平
                      + Mathf.Sin(t * 29f) * 0.6f * spray;                             // 喷吐反冲微颤
                heat = FlightLaunchHeat * (1f - Ease(0f, 0.55f, t));
                mouthGlow = 1f;
                progress = Clamp01(x / Mathf.Max(60f, _flightFloorRight));
                aimWorld = _landingLava?.ImpactGlobal(progress)
                           ?? _root?.ToGlobal(new Vector2(progress * _flightFloorRight, 0f));
                aimWeight = 1f;
                float speed = Ease(0f, 0.7f, u);
                float buffet = 0.9f * spray * Mathf.Sin(t * 37f);                      // 喷吐气流微颤
                gWingL += -4.5f * speed + dih * 1.15f + buffet;
                gWingR += 4.5f * speed - dih * 1.15f - buffet;
                gTipL += -2.4f * speed + tipWave * 1.15f + buffet * 1.6f;
                gTipR += 2.4f * speed - tipWave * 1.15f - buffet * 1.6f;
                gSWingL *= wingScaleWave;
                gSWingR *= wingScaleWave;
                gTail1 += tailWave1 + 3.5f * speed;
                gTail2 += tailWave2 + 2.8f * speed;
                gHindL += 5.5f * speed + legWaveHL + buffet * 0.5f;
                gHindR += 5.5f * speed + legWaveHR + buffet * 0.5f;
                gForeL += 4.5f * speed + legWaveFL + buffet * 0.9f;
                gForeR += 4.5f * speed + legWaveFR + buffet * 0.9f;
                if (t >= FlightJetStart && _landingLava == null) SpawnFlightLava();
            }
            else if (t < T2)
            {
                // ---- 第二趟：左缘滑翔入画 → 爬升回原位上方（只飞不喷），末段仰翼刹车 ----
                float u = Clamp01((t - T1) / FlightLeg2);
                float e = 1f - Mathf.Pow(1f - u, 1.75f);
                x = Mathf.Lerp(_flightEnterX, 0f, e);
                float flare = Ease(0.62f, 1f, u);
                float entryY = _flightCruiseY + 44f;
                y = Mathf.Lerp(entryY, _flightCruiseY, Ease(0f, 0.55f, u))
                    - flare * 10f + bodyBob * (1f - 0.6f * flare);
                rot = Mathf.Lerp(FlightReturnPitch + Mathf.Sin(t * 2.0f) * 1.6f, -8f, flare)
                      - 5f * Mathf.Sin(flare * Mathf.Pi) * (1f - flare)                // 刹车仰头过头再回落
                      + rollWave * (1f - 0.5f * flare);
                mouthGlow = 0.15f;
                aimWorld = _root?.ToGlobal(new Vector2(0f, 0f));
                aimWeight = 0.5f;
                float speed = 1f - Ease(0.15f, 0.85f, u);
                float waveEnv = 1f - 0.55f * flare;
                gWingL += -4.5f * speed + dih * waveEnv + 14f * flare;
                gWingR += 4.5f * speed - dih * waveEnv - 14f * flare;
                gTipL += -2.4f * speed + tipWave * (1f - 0.5f * flare) + 10f * flare;
                gTipR += 2.4f * speed - tipWave * (1f - 0.5f * flare) - 10f * flare;
                gSWingL *= 1f + (wingScaleWave - 1f) * (1f - 0.5f * flare);
                gSWingR *= 1f + (wingScaleWave - 1f) * (1f - 0.5f * flare);
                float tailEnv = 1f - 0.4f * flare;
                gTail1 += (tailWave1 + 3.5f * speed) * tailEnv - 5f * flare;
                gTail2 += (tailWave2 + 2.8f * speed) * tailEnv - 3f * flare;
                float legEnv = 1f - 0.35f * flare;
                gHindL += 5.5f * speed + legWaveHL * legEnv - 1.5f * flare;
                gHindR += 5.5f * speed + legWaveHR * legEnv - 1.5f * flare;
                gForeL += 4.5f * speed + legWaveFL * legEnv - 4.0f * flare;
                gForeR += 4.5f * speed + legWaveFR * legEnv - 4.0f * flare;
            }
            else if (t < T3)
            {
                // ---- 悬停蓄势：平铺展翼滞空轻浮、锁定落点，末段下沉昂首蓄力 ----
                float u = Clamp01((t - T2) / FlightHover);
                float sink = Ease(0.72f, 1f, u);
                x = 0f;
                y = _flightHoverY + bodyBob * 0.6f * (1f - 0.5f * sink)
                    + 4.5f * Mathf.Sin((t - T2) * 6.2f) * (1f - sink) - 6f * sink;
                rot = -8f - 2.5f * Mathf.Sin(u * Mathf.Pi) - 5f * sink + rollWave;
                mouthGlow = Mathf.Lerp(0.6f, 1f, u);
                aimWorld = _root?.ToGlobal(new Vector2(0f, 0f));
                aimWeight = 1f;
                gWingL += 14f + dih * 1.2f;
                gWingR -= 14f + dih * 1.2f;
                gTipL += 10f + tipWave * 1.2f;
                gTipR -= 10f + tipWave * 1.2f;
                gSWingL *= wingScaleWave;
                gSWingR *= wingScaleWave;
                gTail1 += -3f + tailWave1;
                gTail2 += -2f + tailWave2;
                gHindL += 1.5f + legWaveHL;
                gHindR += 1.5f + legWaveHR;
                gForeL += -3.0f + legWaveFL;
                gForeR += -3.0f + legWaveFR;
            }
            else if (t < T4)
            {
                // ---- 俯冲：收翼后掠俯冲 → 末段骤然展翼制动，落地瞬间切回站立红龙 ----
                float u = Clamp01((t - T3) / FlightDrop);
                float d = u * u;
                x = 0f;
                y = Mathf.Lerp(_flightHoverY - 6f, _flightLandY, d);
                float brace = Ease(0.66f, 1f, u);
                float tuck = Ease(0f, 0.30f, u) * (1f - brace);
                rot = Mathf.Lerp(-15f, 25f, Ease(0f, 0.42f, u)) * (1f - brace) + rollWave * 0.5f * (1f - brace);
                mouthGlow = 0.55f;
                aimWorld = _root?.ToGlobal(new Vector2(0f, 0f));
                aimWeight = 0.7f;
                float stretch = d * (1f - brace);
                scale = new Vector2(1f + 0.07f * stretch, 1f - 0.045f * stretch);
                float release = 1f - Ease(0f, 0.30f, u);                 // 衔接悬停时的抬翼/垂尾姿态
                float env = 1f - brace;
                float hoverLift = 14f * release;
                float tipLift = 10f * release;
                gWingL += hoverLift + dih * 1.2f * env - 26f * tuck + 20f * brace;
                gWingR += -hoverLift - dih * 1.2f * env + 26f * tuck - 20f * brace;
                gTipL += tipLift + tipWave * 1.2f * env - 18f * tuck + 12f * brace;
                gTipR += -tipLift - tipWave * 1.2f * env + 18f * tuck - 12f * brace;
                gDxWingL += 10f * tuck;
                gDxWingR += -10f * tuck;
                gDyWingL += 6f * tuck;
                gDyWingR += 6f * tuck;
                float ws = 1f - 0.07f * tuck + 0.04f * brace;
                gSWingL *= ws;
                gSWingR *= ws;
                gTail1 += -3.5f * release + tailWave1 * env + 10f * tuck;
                gTail2 += -2.5f * release + tailWave2 * env + 8f * tuck;
                // 四肢：收翼俯冲时向后上方收拢，制动时前摆
                gHindL += 1.5f * release + legWaveHL * env + 8f * tuck - 2f * brace;
                gHindR += 1.5f * release + legWaveHR * env + 8f * tuck - 2f * brace;
                gForeL += -3.0f * release + legWaveFL * env + 7f * tuck - 5f * brace;
                gForeR += -3.0f * release + legWaveFR * env + 7f * tuck - 5f * brace;
            }
            else
            {
                // ---- 落地回弹收势：切回站立红龙，强挤压 → 拉伸回弹 → 二次回弹衰减 ----
                if (_glideActive) LeaveGlideRig();
                float u = Clamp01((t - T4) / FlightSettle);
                float sq = Mathf.Exp(-4.2f * u) * Mathf.Cos(u * Mathf.Pi * 3f);
                float wob = Mathf.Sin(u * Mathf.Pi * 2.4f) * (1f - u);
                x = 0f;
                y = -7f * Mathf.Exp(-4.5f * u) * Mathf.Sin(u * Mathf.Pi * 2.2f);
                rot = -3.2f * wob;
                scale = new Vector2(1f + 0.115f * sq, 1f - 0.125f * sq);
                pose = LandPose;
                poseWeight = 1f - Ease(0.35f, 1f, u);
                mouthGlow = 0.25f * (1f - u);
                // 落地双翼张开拍打 2 次并衰减回稳（站立形态的落地缓冲）
                float wingBeat = 22f * Mathf.Exp(-2.9f * u) * Mathf.Cos(u * Mathf.Pi * 2f);
                sWingL += wingBeat;
                sWingR -= wingBeat;
                sWingScale = 1f + 0.06f * Mathf.Exp(-2.9f * u);
                // 头颈惯性滞后回弹
                float nod = 9f * Mathf.Exp(-4.2f * u) * Mathf.Sin(u * Mathf.Pi * 3f) * (1f - u);
                sNeck += nod * 0.6f;
                sHead += nod;
                // 尾巴甩动余波（各节相位递减，落地瞬间从 0 起甩）
                float whip = 15f * Mathf.Exp(-2.6f * u) * Clamp01(u * 10f);
                sTail0 += whip * 0.55f * Mathf.Sin(u * Mathf.Pi * 2.6f);
                sTail1 += whip * 0.75f * Mathf.Sin(u * Mathf.Pi * 2.6f - 0.45f);
                sTail2 += whip * 0.95f * Mathf.Sin(u * Mathf.Pi * 2.6f - 0.9f);
                sTail3 += whip * 1.15f * Mathf.Sin(u * Mathf.Pi * 2.6f - 1.35f);
            }

            // ---- 头部追向岩浆/落地目标：落点越陡地在下方，机身越往下压一点 ----
            if (t < T4 && aimWeight > 0f && aimWorld != null)
            {
                float look = ComputeAimLook(aimWorld);
                rot += (look - 0.5f) * 3.6f * aimWeight;
            }

            // ---- 写入枢轴变换 + 基础姿势 + 附加姿势 ----
            ApplyTransformPose(pose, Clamp01(poseWeight), y, rot, scale, heat);
            _transitionPivot.Position = t < T4 ? FlightPivotPosition(x, y, rot) : new Vector2(x, y);

            _flightBoneCount = 0;
            if (t < T4)
            {
                AddFlightBone("wing_l", gWingL, gDxWingL, gDyWingL, gSWingL);
                AddFlightBone("wing_r", gWingR, gDxWingR, gDyWingR, gSWingR);
                AddFlightBone("wing_l_tip", gTipL);
                AddFlightBone("wing_r_tip", gTipR);
                AddFlightBone("tail_1", gTail1);
                AddFlightBone("tail_2", gTail2);
                AddFlightBone("hind_l", gHindL);
                AddFlightBone("hind_r", gHindR);
                AddFlightBone("fore_l", gForeL);
                AddFlightBone("fore_r", gForeR);
            }
            else
            {
                AddFlightBone("wing_l", sWingL, 0f, 0f, sWingScale);
                AddFlightBone("wing_r", sWingR, 0f, 0f, sWingScale);
                AddFlightBone("neck", sNeck);
                AddFlightBone("head", sHead);
                AddFlightBone("tail_0", sTail0);
                AddFlightBone("tail_1", sTail1);
                AddFlightBone("tail_2", sTail2);
                AddFlightBone("tail_3", sTail3);
            }
            _activeRig?.SetFlightPose(_flightBones, _flightBoneCount);
            _activeRig?.SetMouthGlow(mouthGlow);

            _landingLavaProgress = progress;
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

    private void AddFlightBone(string bone, float rot = 0f, float dx = 0f, float dy = 0f, float scale = 1f)
    {
        if (_flightBoneCount >= _flightBones.Length) return;
        _flightBones[_flightBoneCount++] = new RigBoneOffset(bone, rot, dx, dy, scale);
    }

    /// <summary>龙头瞄准系数 0..1：按目标点相对嘴部在骨骼坐标系里的方向计算（越陡地在下方越接近 1）。</summary>
    private float ComputeAimLook(Vector2? worldPoint)
    {
        if (_activeRig == null || worldPoint == null) return 0.5f;
        Vector2 mouth = _glideActive ? new Vector2(GlideMouthX, GlideMouthY) : new Vector2(528f, 122f);
        Vector2 targetRig = _activeRig.ToLocal(worldPoint.Value);
        Vector2 d = targetRig - mouth;
        if (d.LengthSquared() < 4f) return 1f;
        float ang = Mathf.RadToDeg(Mathf.Atan2(d.Y, d.X));
        return _glideActive ? Mathf.Clamp((ang - 5f) / 50f, 0f, 1f) : Mathf.Clamp((ang - 4f) / 46f, 0f, 1f);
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
            Vector2? chest;
            if ((_landActive || _thruActive) && _transitionPivot != null)
                chest = _transitionPivot.ToGlobal(new Vector2(LandChestX, LandChestY));
            else
                chest = AnchorGlobal("torso", _glideActive ? new Vector2(1450f, 895f) : new Vector2(455f, 347f));
            if (chest is not { } chestPoint) return;
            DragonbornRevealFlash.Play(room, chestPoint);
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
        _landActive = false;
        _landFading = false;
        _thruActive = false;
        if (_landSprite != null)
        {
            _landSprite.Stop();
            _landSprite.Visible = false;
            _landSprite.Modulate = Colors.White;
        }
        if (_thruSprite != null)
        {
            _thruSprite.Stop();
            _thruSprite.Visible = false;
            _thruSprite.Modulate = Colors.White;
        }
        if (_rig2 != null) _rig2.Modulate = Colors.White;
        if (_rig2b != null) _rig2b.Modulate = Colors.White;
        if (_guardForm) SetGuardVisualAlpha(1f);
        if (_sprite != null) _sprite.Modulate = Colors.White;
        ShowStage(stage);
        ClearTransformPose();
        ApplyGroundShadow(ShadowFormForState(), 0f);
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
        if (_clipPlayer != null)
            _clipPlayer.PlayIfNotCurrent(DragonbornClipPlayer.Idle);
        PlayNextTransition();
        if (_transitionTween == null)
        {
            if (_guardOnTransformFinish && !_guardForm && GuardRigReady && _stage == 2)
            {
                // v1.4.48 兜底：非落地位图路径（如旧滑翔回退）结束也默认进入格挡形态
                _guardOnTransformFinish = false;
                EnterGuardForm(false);
            }
            else
            {
                TryEnterGuardAfterStage();
            }
        }
    }

    private void CancelTransition()
    {
        _transitionTween?.Kill();
        _transitionTween = null;
        _flightActive = false;
        bool wasLand = _landActive || _thruActive;
        _landActive = false;
        _thruActive = false;
        _landFading = false;
        _guardOnTransformFinish = false;
        if (_landSprite != null)
        {
            _landSprite.Stop();
            _landSprite.Visible = false;
            _landSprite.Modulate = Colors.White;
        }
        if (_thruSprite != null)
        {
            _thruSprite.Stop();
            _thruSprite.Visible = false;
            _thruSprite.Modulate = Colors.White;
        }
        if (wasLand)
        {
            if (_rig2 != null && _rig2.PartsOk)
            {
                _rig2.Visible = true;
                _rig2.SetProcess(true);
                _rig2.Place(_standArtScale, _standLift, _standTexSize);
                _rig2.SetIdleWeight(1f);
                _rig2.SetFlightPose(null, 0);
                _rig2.SetMouthGlow(0f);
                _rigActive = true;
                _activeRig = _rig2;
            }
            else if (_sprite != null)
            {
                _sprite.Visible = true;
            }
        }
        if (_rig2 != null) _rig2.Modulate = Colors.White;
        if (_sprite != null) _sprite.Modulate = Colors.White;
        EndLandingDialogue();
        _landingLava?.Stop();
        _landingLava = null;
        _rebirthBurst?.Stop();
        _rebirthBurst = null;
        ClearTransformPose();
        ApplyGroundShadow(ShadowFormForState(), 0f);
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
        if (_glideActive) LeaveGlideRig();
        _activeRig?.SetTransitionPose(null);
        _activeRig?.SetWingFlap(0f);
        _activeRig?.SetFlightPose(null, 0);
        _activeRig?.SetIdleWeight(1f);
        _activeRig?.SetMouthGlow(0f);
        if (_rig2g != null)
        {
            _rig2g.SetFlightPose(null, 0);
            _rig2g.SetIdleWeight(1f);
            _rig2g.SetMouthGlow(0f);
        }
        _flightBoneCount = 0;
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
        return AnchorGlobal("head", _glideActive ? new Vector2(GlideMouthX, GlideMouthY) : new Vector2(528f, 122f));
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

    /// <summary>掠飞帧动画的龙头嘴部全局坐标（引擎岩浆喷流用）；按嘴部画布坐标换算为 pivot 本地偏移。</summary>
    private Vector2? ThruMouthGlobal()
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _transitionDead || _transitionPivot == null || !_thruActive) return null;
        var local = new Vector2((ThruMouthCanvasX - ThruAnchorX) * ThruDisplayScale, (ThruMouthCanvasY - ThruAnchorY) * ThruDisplayScale);
        return _transitionPivot.ToGlobal(local);
    }

    private void SpawnFlightLava()
    {
        if (_transitionJetStarted) return;
        _transitionJetStarted = true;
        try
        {
            var room = NCombatRoom.Instance;
            if (_transitionDead || room == null) return;
            bool thru = _thruActive && _thruSprite != null;
            Vector2? mouth = thru ? ThruMouthGlobal() : LandingMouth();
            if (mouth is not { } mouthPos) return;
            if (GetParent() is not NCreature owner) return;
            var ownerSpace = owner.GetGlobalTransform();
            Vector2 floor = ownerSpace * (Vector2.Up * 2f);
            float unit = (ownerSpace * Vector2.Right).DistanceTo(ownerSpace.Origin);
            if (unit <= 0.001f) return;
            Vector2 rightWorld = GetGlobalTransform() * new Vector2(_flightFloorRight, 0f);
            float endX = (rightWorld.X - floor.X) / unit;
            if (endX < 120f) endX = 120f;
            if (thru)
            {
                // 岩浆带从喷吐首帧的地面落点（龙位置 + 喷流落点前伸 _thruImpactDx）开始，到屏幕右缘结束；
                // 新动画无自带火焰（假喷吐烟雾已剔除），启用引擎喷流（withJet:true）从嘴部按俯角喷到该落点
                float dragonX = _transitionPivot != null ? _transitionPivot.Position.X : 0f;
                float impactLocal = dragonX + _thruImpactDx;
                Vector2 impactWorld = GetGlobalTransform() * new Vector2(impactLocal, 0f);
                float startX = (impactWorld.X - floor.X) / unit;
                _thruLavaStartLocal = impactLocal;
                _thruLavaEndLocal = _flightFloorRight;
                _landingLava = DragonbornTransformLava.CreateFlight(room, floor, unit, endX, mouthPos, ThruMouthGlobal,
                    ThruJetStart, ThruJetEnd, startX, withJet: true);
            }
            else
            {
                _landingLava = DragonbornTransformLava.CreateFlight(room, floor, unit, endX, mouthPos, LandingMouth);
            }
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

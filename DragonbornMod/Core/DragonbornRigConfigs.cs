using System.Collections.Generic;

namespace DragonbornMod.Core;

/// <summary>三种形态的 2D 骨骼立绘配置（骨骼表、待机通道、动作关键姿势）。由拆件脚本生成。</summary>
public static class DragonbornRigConfigs
{
    public static readonly RigConfig Stage0 = BuildStage0();

    public static readonly RigConfig Stage1 = BuildStage1();

    public static readonly RigConfig Stage2 = BuildStage2();

    /// <summary>第三形态格挡形态（四足熔岩红龙）：第三形态获得格挡值时切入，下一回合开始恢复站立形态。</summary>
    public static readonly RigConfig Stage2Guard = BuildStage2Guard();

    /// <summary>红龙平飞滑翔形态（变身飞行专用）：画布 2496x1664，水平躯干 + 平铺双翼 + 拖尾。</summary>
    public static readonly RigConfig Stage2Glide = BuildStage2Glide();

    internal const float HybridClawFxAt = 0.120f;
    internal const float DragonClawFxAt = 0.140f;

    private static RigConfig BuildStage0()
    {
        return new RigConfig
        {
            BlinkMin = 2.3f, BlinkMax = 5.2f, BlinkClose = 0.12f, QuirkMin = 4.0f, QuirkMax = 8.0f, GlowPulse = 0.9f,
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 300f, PivotY = 440f },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 188f, PivotY = 447f, Z = 0, Part = "characters/rig0/tail_0", PartX = 52f, PartY = 422f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 73f, PivotY = 528f, Z = 1, Part = "characters/rig0/tail_1", PartX = 0f, PartY = 493f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 41f, PivotY = 650f, Z = 2, Part = "characters/rig0/tail_2", PartX = 10f, PartY = 604f },
                new RigBoneDef { Name = "leg_l", Parent = "body", PivotX = 238f, PivotY = 462f, Z = 3, Part = "characters/rig0/leg_l", PartX = 88f, PartY = 411f },
                new RigBoneDef { Name = "leg_r", Parent = "body", PivotX = 398f, PivotY = 448f, Z = 4, Part = "characters/rig0/leg_r", PartX = 335f, PartY = 398f },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 300f, PivotY = 440f, Z = 5, Part = "characters/rig0/torso", PartX = 141f, PartY = 80f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig0/torso_glow", PartX = 141f, PartY = 80f, Z = 5, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "arm_l", Parent = "torso", PivotX = 210f, PivotY = 185f, Z = 6, Part = "characters/rig0/arm_l", PartX = 73f, PartY = 69f },
                new RigBoneDef { Name = "flame", Parent = "arm_r", PivotX = 512f, PivotY = 225f, Z = 8, Part = "characters/rig0/flame", PartX = 466f, PartY = 95f },
                // 补全持火肩后方被胸甲遮住的皮肤；前臂仍在前景层，挥击时不会钻到胸甲后面。
                new RigBoneDef { Name = "arm_r", Parent = "torso", PivotX = 378f, PivotY = 158f, Z = 9, Part = "characters/rig0/arm_r", PartX = 332f, PartY = 140f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig0/arm_r_joint", PartX = 345f, PartY = 145f, Z = 4 } } },
                new RigBoneDef { Name = "head", Parent = "torso", PivotX = 295f, PivotY = 140f, Z = 11, Part = "characters/rig0/head", PartX = 227f, PartY = 4f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig0/eyelid", PartX = 227f, PartY = 4f, Z = 11, Role = RigPartRole.Eyelid } } },
            },
            RotChannels = new[]
            {
                new RigRotChannel("torso", 0.6f, 0.0f, 2.8f),
                new RigRotChannel("head", 1.5f, 0.5f, 2.8f),
                new RigRotChannel("arm_l", 3.2f, 0.8f, 2.8f),
                new RigRotChannel("arm_r", -3.2f, 0.8f, 2.8f),
                new RigRotChannel("leg_l", 0.8f, 0.4f, 2.8f),
                new RigRotChannel("leg_r", -0.8f, 0.9f, 2.8f),
                new RigRotChannel("tail_0", 3.0f, 0.0f, 3.4f),
                new RigRotChannel("tail_1", 3.0f, -0.7f, 3.4f),
                new RigRotChannel("tail_2", 3.0f, -1.4f, 3.4f),
            },
            ScaleBone = "torso", ScaleAmp = 0.014f, ScalePeriod = 2.8f,
            BobBone = "body", BobAmp = 2.5f, BobPeriod = 2.8f,
            Springs = new()
            {
                new RigSpringDef { Bone = "tail_0", Stiffness = 8f, Damping = 1.2f, Drive = 0.20f, MaxDeg = 5f },
                new RigSpringDef { Bone = "tail_1", Stiffness = 8f, Damping = 1.0f, Drive = 0.24f, MaxDeg = 7f },
                new RigSpringDef { Bone = "tail_2", Stiffness = 7f, Damping = 0.95f, Drive = 0.28f, MaxDeg = 9f },
                new RigSpringDef { Bone = "head", Stiffness = 10f, Damping = 1.6f, Drive = 0.12f, MaxDeg = 3.5f },
                new RigSpringDef { Bone = "arm_l", Stiffness = 9f, Damping = 1.4f, Drive = 0.14f, MaxDeg = 5f },
                new RigSpringDef { Bone = "arm_r", Stiffness = 9f, Damping = 1.4f, Drive = 0.14f, MaxDeg = 5f },
            },
            IdleQuirks = new()
            {
                new RigIdleQuirk { Name = "look", Duration = 1.3f, Bones = new() { ["head"] = 6f, ["tail_0"] = -6f, ["tail_1"] = 4f } },
                new RigIdleQuirk { Name = "flame_sway", Duration = 1.1f, Bones = new() { ["arm_r"] = 6f, ["tail_0"] = 30f, ["tail_1"] = -14f, ["tail_2"] = 7f } },
                new RigIdleQuirk { Name = "shoulder", Duration = 1.0f, Bones = new() { ["torso"] = 2.5f, ["arm_l"] = -5f, ["head"] = -2f } },
            },
            HasFlame = true, FlameAmpX = 1.2f, FlameFreqX = 3.1f, FlameAmpY = 2.5f, FlameFreqY = 4.6f, FlameBobCouple = 1.0f, FlameRotAmp = 3.0f, FlameRotFreq = 5.3f, FlameScaleAmp = 0.05f, FlameScaleFreq = 5.6f,
            Actions = new Dictionary<DragonRigAction, RigActionDef>
            {
                [DragonRigAction.Attack] = new RigActionDef
                {
                    T1 = 0.16f, T2 = 0.28f, Dur = 0.56f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["head"] = 2.0f, ["arm_l"] = 16.0f, ["arm_r"] = -5.0f, ["tail_0"] = 4.0f, ["tail_1"] = 4.0f, ["leg_l"] = -2.0f, ["leg_r"] = 2.0f },
                    B = new Dictionary<string, float> { ["torso"] = 4.0f, ["head"] = -3.0f, ["arm_l"] = -26.0f, ["arm_r"] = 7.0f, ["tail_0"] = -5.0f, ["tail_1"] = -5.0f, ["leg_l"] = 2.0f, ["leg_r"] = -2.0f },
                },
                [DragonRigAction.Cast] = new RigActionDef
                {
                    T1 = 0.14f, T2 = 0.26f, Dur = 0.5f,
                    A = new Dictionary<string, float> { ["torso"] = -2.0f, ["head"] = 3.0f, ["arm_r"] = -18.0f, ["arm_l"] = 4.0f, ["tail_0"] = 3.0f },
                    B = new Dictionary<string, float> { ["torso"] = 2.0f, ["head"] = -2.0f, ["arm_r"] = -24.0f, ["arm_l"] = -3.0f, ["tail_0"] = -3.0f },
                },
                [DragonRigAction.Hurt] = new RigActionDef
                {
                    T1 = 0.07f, T2 = 0.16f, Dur = 0.34f,
                    A = new Dictionary<string, float> { ["torso"] = -4.0f, ["head"] = 5.0f, ["arm_l"] = 5.0f, ["arm_r"] = -5.0f, ["tail_0"] = 4.0f, ["tail_1"] = 4.0f },
                    B = new Dictionary<string, float> { ["torso"] = -1.0f, ["head"] = 1.0f, ["arm_l"] = 1.0f, ["arm_r"] = -1.0f },
                },
                [DragonRigAction.Block] = new RigActionDef
                {
                    T1 = 0.1f, T2 = 0.3f, Dur = 0.55f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["head"] = -2.0f, ["arm_l"] = 22.0f, ["arm_r"] = -18.0f, ["leg_l"] = 2.0f, ["leg_r"] = -2.0f },
                    B = new Dictionary<string, float> { ["torso"] = -2.0f, ["head"] = -1.0f, ["arm_l"] = 15.0f, ["arm_r"] = -11.0f, ["leg_l"] = 1.0f, ["leg_r"] = -1.0f },
                },
                [DragonRigAction.Death] = new RigActionDef
                {
                    T1 = 0.2f, T2 = 0.5f, Dur = 0.9f,
                    A = new Dictionary<string, float> { ["torso"] = -6.0f, ["head"] = 8.0f, ["arm_l"] = 8.0f, ["arm_r"] = -8.0f, ["tail_0"] = 6.0f, ["tail_1"] = 6.0f },
                    B = new Dictionary<string, float> { ["torso"] = -12.0f, ["head"] = 14.0f, ["arm_l"] = 20.0f, ["arm_r"] = -20.0f, ["tail_0"] = 10.0f, ["tail_1"] = 10.0f },
                },
            },
        };
    }

    private static RigConfig BuildStage1()
    {
        return new RigConfig
        {
            BlinkMin = 2.5f, BlinkMax = 5.8f, BlinkClose = 0.115f, QuirkMin = 4.6f, QuirkMax = 9.0f, GlowPulse = 1.0f, GlowPeriod = 3.0f,
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 330f, PivotY = 455f },
                new RigBoneDef { Name = "wing_l", Parent = "torso", PivotX = 292f, PivotY = 258f, Z = 0, Part = "characters/rig/lwing", PartX = 26f, PartY = 15f,
                    ExtraParts = new()
                    {
                        new RigPartDef { Part = "characters/rig/lwing_glow", PartX = 26f, PartY = 15f, Z = 0, Role = RigPartRole.SteadyGlow, Opacity = 0.92f },
                        // 格挡前景翼：Z=12 位于躯干/手臂（10）之上、头部（14）之下，合翼成盾时只露头角。
                        new RigPartDef { Part = "characters/rig/lwing", PartX = 26f, PartY = 15f, Z = 12, FrontWing = true },
                        new RigPartDef { Part = "characters/rig/lwing_glow", PartX = 26f, PartY = 15f, Z = 12, Role = RigPartRole.SteadyGlow, Opacity = 0.92f, FrontWing = true }
                    } },
                new RigBoneDef { Name = "wing_r", Parent = "torso", PivotX = 410f, PivotY = 300f, Z = 1, Part = "characters/rig/rwing", PartX = 355f, PartY = 85f,
                    ExtraParts = new()
                    {
                        new RigPartDef { Part = "characters/rig/rwing_glow", PartX = 355f, PartY = 85f, Z = 1, Role = RigPartRole.SteadyGlow, Opacity = 0.92f },
                        new RigPartDef { Part = "characters/rig/rwing", PartX = 355f, PartY = 85f, Z = 12, FrontWing = true },
                        new RigPartDef { Part = "characters/rig/rwing_glow", PartX = 355f, PartY = 85f, Z = 12, Role = RigPartRole.SteadyGlow, Opacity = 0.92f, FrontWing = true }
                    } },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 258f, PivotY = 462f, Z = 2, Part = "characters/rig/tail_0", PartX = 163f, PartY = 379f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 199.3f, PivotY = 568.4f, Z = 3, Part = "characters/rig/tail_1", PartX = 166f, PartY = 534f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 285.5f, PivotY = 633.4f, Z = 4, Part = "characters/rig/tail_2", PartX = 253f, PartY = 608f },
                new RigBoneDef { Name = "tail_3", Parent = "tail_2", PivotX = 379.3f, PivotY = 693.6f, Z = 5, Part = "characters/rig/tail_3", PartX = 267f, PartY = 668f },
                new RigBoneDef { Name = "tail_4", Parent = "tail_3", PivotX = 274.4f, PivotY = 725.8f, Z = 6, Part = "characters/rig/tail_4", PartX = 216f, PartY = 709f },
                // Same Z, earlier draw order: the chest occludes the right shoulder joint.
                new RigBoneDef { Name = "arm_r", Parent = "torso", PivotX = 368f, PivotY = 282f, Z = 7, Part = "characters/rig/arm_r", PartX = 326f, PartY = 251f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig/arm_r_glow", PartX = 326f, PartY = 251f, Z = 7, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 330f, PivotY = 455f, Z = 7, Part = "characters/rig/torso", PartX = 227f, PartY = 187f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig/torso_glow", PartX = 227f, PartY = 187f, Z = 7, Role = RigPartRole.Glow, Opacity = 0.9f } } },
                new RigBoneDef { Name = "leg_l", Parent = "body", PivotX = 295f, PivotY = 462f, Z = 8, Part = "characters/rig/leg_l", PartX = 216f, PartY = 442f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig/leg_l_glow", PartX = 216f, PartY = 442f, Z = 8, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "leg_r", Parent = "body", PivotX = 352f, PivotY = 452f, Z = 9, Part = "characters/rig/leg_r", PartX = 293f, PartY = 422f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig/leg_r_glow", PartX = 293f, PartY = 422f, Z = 9, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "arm_l", Parent = "torso", PivotX = 252f, PivotY = 262f, Z = 10, Part = "characters/rig/arm_l", PartX = 162f, PartY = 228f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig/arm_l_glow", PartX = 162f, PartY = 228f, Z = 10, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "head", Parent = "torso", PivotX = 352f, PivotY = 252f, Z = 14, Part = "characters/rig/head", PartX = 279f, PartY = 116f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig/eyelid", PartX = 279f, PartY = 116f, Z = 14, Role = RigPartRole.Eyelid } } },
                new RigBoneDef { Name = "flame", Parent = "body", PivotX = 370f, PivotY = 131f, Z = 15, Part = "characters/rig/flame", PartX = 354f, PartY = 75f },
            },
            RotChannels = new[]
            {
                new RigRotChannel("torso", 0.8f, 0.0f, 2.8f),
                new RigRotChannel("head", 1.8f, 0.5f, 2.8f),
                new RigRotChannel("wing_l", 9.5f, 0.0f, 2.2f),
                new RigRotChannel("wing_l", 2.5f, 1.3f, 1.1f),
                new RigRotChannel("wing_r", -9.5f, 0.0f, 2.2f),
                new RigRotChannel("wing_r", -2.5f, 1.3f, 1.1f),
                new RigRotChannel("arm_l", 3.2f, 0.8f, 2.8f),
                new RigRotChannel("arm_r", -3.2f, 0.8f, 2.8f),
                new RigRotChannel("leg_l", 1.8f, 0.4f, 2.8f),
                new RigRotChannel("leg_r", -1.6f, 0.9f, 2.8f),
                new RigRotChannel("tail_0", 3.6f, 0.0f, 3.4f),
                new RigRotChannel("tail_1", 3.6f, -0.75f, 3.4f),
                new RigRotChannel("tail_2", 3.6f, -1.5f, 3.4f),
                new RigRotChannel("tail_3", 3.6f, -2.25f, 3.4f),
                new RigRotChannel("tail_4", 3.6f, -3.0f, 3.4f),
            },
            ScaleBone = "torso", ScaleAmp = 0.019f, ScalePeriod = 2.8f,
            BobBone = "body", BobAmp = 5.0f, BobPeriod = 2.8f,
            Springs = new()
            {
                new RigSpringDef { Bone = "tail_0", Stiffness = 9f, Damping = 1.1f, Drive = 0.18f, MaxDeg = 5f },
                new RigSpringDef { Bone = "tail_1", Stiffness = 9f, Damping = 1.0f, Drive = 0.22f, MaxDeg = 6f },
                new RigSpringDef { Bone = "tail_2", Stiffness = 8.5f, Damping = 0.95f, Drive = 0.26f, MaxDeg = 7f },
                new RigSpringDef { Bone = "tail_3", Stiffness = 8f, Damping = 0.9f, Drive = 0.30f, MaxDeg = 8f },
                new RigSpringDef { Bone = "tail_4", Stiffness = 8f, Damping = 0.9f, Drive = 0.34f, MaxDeg = 10f },
                new RigSpringDef { Bone = "wing_l", Stiffness = 6f, Damping = 1.1f, Drive = 0.16f, MaxDeg = 7f },
                new RigSpringDef { Bone = "wing_r", Stiffness = 6f, Damping = 1.1f, Drive = 0.16f, MaxDeg = 7f },
                new RigSpringDef { Bone = "head", Stiffness = 10f, Damping = 1.8f, Drive = 0.10f, MaxDeg = 3f },
            },
            IdleQuirks = new()
            {
                new RigIdleQuirk { Name = "wing_flick", Duration = 1.0f, Bones = new() { ["wing_l"] = 8f, ["wing_r"] = -8f, ["tail_0"] = 5f } },
                new RigIdleQuirk { Name = "glide_turn", Duration = 1.4f, Bones = new() { ["torso"] = 2.5f, ["head"] = -5f, ["tail_1"] = 7f, ["wing_l"] = 4f, ["wing_r"] = -3f } },
                new RigIdleQuirk { Name = "tail_curl", Duration = 1.3f, Bones = new() { ["tail_0"] = 8f, ["tail_1"] = 6f, ["tail_2"] = -8f, ["tail_3"] = -6f } },
            },
            HasFlame = true, FlameAmpX = 1.5f, FlameFreqX = 3.1f, FlameAmpY = 3.5f, FlameFreqY = 4.6f, FlameBobCouple = 1.2f, FlameRotAmp = 4.0f, FlameRotFreq = 5.3f, FlameScaleAmp = 0.0f, FlameScaleFreq = 0.0f,
            Actions = new Dictionary<DragonRigAction, RigActionDef>
            {
                [DragonRigAction.Claw] = new RigActionDef
                {
                    T1 = 0.073f, T2 = 0.161f, Dur = 0.38f,
                    A = new() { ["torso"] = 5f, ["arm_r"] = 21f, ["arm_l"] = -12f, ["wing_l"] = -5f, ["wing_r"] = 7f },
                    B = new() { ["torso"] = -9f, ["arm_r"] = -61f, ["arm_l"] = 18f, ["head"] = 9f, ["wing_l"] = 12f, ["wing_r"] = -12f, ["tail_0"] = -7f },
                },
                [DragonRigAction.Attack] = new RigActionDef
                {
                    T1 = 0.18f, T2 = 0.3f, Dur = 0.62f,
                    A = new Dictionary<string, float> { ["torso"] = -4.0f, ["head"] = 3.0f, ["wing_l"] = -10.0f, ["wing_r"] = 10.0f, ["arm_l"] = 14.0f, ["arm_r"] = -8.0f, ["tail_0"] = 5.0f, ["tail_1"] = 5.0f, ["tail_2"] = -3.0f, ["tail_3"] = -4.0f, ["leg_l"] = -3.0f, ["leg_r"] = 2.0f },
                    B = new Dictionary<string, float> { ["torso"] = 5.0f, ["head"] = -4.0f, ["wing_l"] = 14.0f, ["wing_r"] = -14.0f, ["arm_l"] = -18.0f, ["arm_r"] = 8.0f, ["tail_0"] = -6.0f, ["tail_1"] = -6.0f, ["tail_2"] = 4.0f, ["tail_3"] = 5.0f, ["leg_l"] = 3.0f, ["leg_r"] = -2.0f },
                },
                [DragonRigAction.Cast] = new RigActionDef
                {
                    T1 = 0.16f, T2 = 0.28f, Dur = 0.52f,
                    A = new Dictionary<string, float> { ["torso"] = -2.0f, ["head"] = 4.0f, ["wing_l"] = -12.0f, ["wing_r"] = 12.0f, ["arm_l"] = 8.0f, ["arm_r"] = -12.0f, ["tail_0"] = 4.0f, ["tail_1"] = 4.0f },
                    B = new Dictionary<string, float> { ["torso"] = 2.0f, ["head"] = -3.0f, ["wing_l"] = 12.0f, ["wing_r"] = -12.0f, ["arm_l"] = -6.0f, ["arm_r"] = 10.0f, ["tail_0"] = -3.0f, ["tail_1"] = -3.0f },
                },
                [DragonRigAction.Hurt] = new RigActionDef
                {
                    T1 = 0.07f, T2 = 0.16f, Dur = 0.36f,
                    A = new Dictionary<string, float> { ["torso"] = -5.0f, ["head"] = 6.0f, ["wing_l"] = -8.0f, ["wing_r"] = 8.0f, ["arm_l"] = 5.0f, ["arm_r"] = -5.0f, ["tail_0"] = 5.0f, ["tail_1"] = 5.0f },
                    B = new Dictionary<string, float> { ["torso"] = -1.0f, ["head"] = 1.0f, ["wing_l"] = -3.0f, ["wing_r"] = 3.0f },
                },
                [DragonRigAction.Block] = new RigActionDef
                {
                    // 回退动作（片段层不可用时）：合翼成盾定格；主要分镜在 DragonbornAnimationClips.BuildBlock。
                    T1 = 0.235f, T2 = 0.40f, Dur = 0.64f,
                    A = new Dictionary<string, float> { ["torso"] = 7.0f, ["head"] = 9.0f, ["wing_l"] = -55.0f, ["wing_r"] = 48.0f, ["arm_l"] = 28.0f, ["arm_r"] = -32.0f, ["leg_l"] = 4.0f, ["leg_r"] = -3.0f, ["tail_0"] = -6.0f, ["tail_1"] = -7.0f, ["tail_2"] = -7.0f, ["tail_3"] = -6.0f, ["tail_4"] = -5.0f },
                    B = new Dictionary<string, float> { ["torso"] = 8.0f, ["head"] = 9.0f, ["wing_l"] = -54.0f, ["wing_r"] = 47.0f, ["arm_l"] = 29.0f, ["arm_r"] = -33.0f, ["leg_l"] = 4.0f, ["leg_r"] = -3.0f, ["tail_0"] = -7.0f, ["tail_1"] = -8.0f, ["tail_2"] = -8.0f, ["tail_3"] = -7.0f, ["tail_4"] = -6.0f },
                },
                [DragonRigAction.Death] = new RigActionDef
                {
                    T1 = 0.2f, T2 = 0.5f, Dur = 0.9f,
                    A = new Dictionary<string, float> { ["torso"] = -8.0f, ["head"] = 10.0f, ["wing_l"] = -15.0f, ["wing_r"] = 15.0f, ["arm_l"] = 8.0f, ["arm_r"] = -10.0f, ["tail_0"] = 8.0f, ["tail_1"] = 8.0f, ["tail_2"] = 6.0f },
                    B = new Dictionary<string, float> { ["torso"] = -14.0f, ["head"] = 16.0f, ["wing_l"] = -22.0f, ["wing_r"] = 22.0f, ["arm_l"] = 14.0f, ["arm_r"] = -14.0f, ["tail_0"] = 12.0f, ["tail_1"] = 12.0f, ["tail_2"] = 8.0f },
                },
            },
        };
    }

    private static RigConfig BuildStage2()
    {
        return new RigConfig
        {
            BlinkMin = 2.8f, BlinkMax = 6.2f, BlinkClose = 0.125f, QuirkMin = 4.8f, QuirkMax = 9.5f, GlowPulse = 1.15f, MouthGlowFade = 3.4f,
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 440f, PivotY = 430f },
                new RigBoneDef { Name = "wing_l", Parent = "torso", PivotX = 352f, PivotY = 225f, Z = 0, Part = "characters/rig2/lwing", PartX = 4f, PartY = 4f },
                new RigBoneDef { Name = "wing_r", Parent = "torso", PivotX = 544f, PivotY = 245f, Z = 1, Part = "characters/rig2/rwing", PartX = 504f, PartY = 22f },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 301f, PivotY = 438f, Z = 2, Part = "characters/rig2/tail_0", PartX = 192f, PartY = 373f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 228f, PivotY = 478f, Z = 3, Part = "characters/rig2/tail_1", PartX = 111f, PartY = 414f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 132.7f, PivotY = 467.7f, Z = 4, Part = "characters/rig2/tail_2", PartX = 86f, PartY = 330f },
                new RigBoneDef { Name = "tail_3", Parent = "tail_2", PivotX = 161f, PivotY = 359f, Z = 5, Part = "characters/rig2/tail_3", PartX = 148f, PartY = 306f },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 450f, PivotY = 430f, Z = 6, Part = "characters/rig2/torso", PartX = 252f, PartY = 253f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2/torso_glow", PartX = 252f, PartY = 253f, Z = 6, Role = RigPartRole.Glow, Opacity = 0.95f } } },
                new RigBoneDef { Name = "neck", Parent = "torso", PivotX = 480f, PivotY = 315f, Z = 7, Part = "characters/rig2/neck", PartX = 370f, PartY = 116f },
                new RigBoneDef { Name = "hind_l", Parent = "body", PivotX = 292f, PivotY = 420f, Z = 8, Part = "characters/rig2/hind_l", PartX = 221f, PartY = 386f },
                new RigBoneDef { Name = "hind_r", Parent = "body", PivotX = 486f, PivotY = 430f, Z = 9, Part = "characters/rig2/hind_r", PartX = 417f, PartY = 394f },
                new RigBoneDef { Name = "fore_l", Parent = "torso", PivotX = 412f, PivotY = 271f, Z = 10, Part = "characters/rig2/fore_l", PartX = 318f, PartY = 209f },
                new RigBoneDef { Name = "fore_r", Parent = "torso", PivotX = 585f, PivotY = 315f, Z = 11, Part = "characters/rig2/fore_r", PartX = 540f, PartY = 297f },
                new RigBoneDef { Name = "head", Parent = "neck", PivotX = 485f, PivotY = 155f, Z = 12, Part = "characters/rig2/head", PartX = 362f, PartY = 25f,
                    ExtraParts = new()
                    {
                        new RigPartDef { Part = "characters/rig2/mouth_glow", PartX = 362f, PartY = 25f, Z = 12, Role = RigPartRole.MouthGlow, Opacity = 1f },
                        new RigPartDef { Part = "characters/rig2/eyelid", PartX = 362f, PartY = 25f, Z = 13, Role = RigPartRole.Eyelid },
                    } },
            },
            RotChannels = new[]
            {
                new RigRotChannel("torso", 0.5f, 0.0f, 3.0f),
                new RigRotChannel("neck", 1.4f, 0.4f, 3.0f),
                new RigRotChannel("head", 2.0f, 0.8f, 3.0f),
                new RigRotChannel("wing_l", 10.5f, 0.0f, 1.9f),
                new RigRotChannel("wing_l", 2.8f, 1.3f, 0.95f),
                new RigRotChannel("wing_r", -10.0f, 0.0f, 1.9f),
                new RigRotChannel("wing_r", -2.6f, 1.3f, 0.95f),
                new RigRotChannel("fore_l", 1.8f, 0.5f, 3.0f),
                new RigRotChannel("fore_r", -1.8f, 0.7f, 3.0f),
                new RigRotChannel("hind_l", 1.2f, 0.3f, 3.0f),
                new RigRotChannel("hind_r", -1.2f, 0.6f, 3.0f),
                new RigRotChannel("tail_0", 3.4f, 0.0f, 3.6f),
                new RigRotChannel("tail_1", 3.4f, -0.75f, 3.6f),
                new RigRotChannel("tail_2", 3.4f, -1.5f, 3.6f),
                new RigRotChannel("tail_3", 3.4f, -2.25f, 3.6f),
            },
            ScaleBone = "torso", ScaleAmp = 0.015f, ScalePeriod = 3.0f,
            BobBone = "body", BobAmp = 3.0f, BobPeriod = 3.0f,
            Springs = new()
            {
                new RigSpringDef { Bone = "tail_0", Stiffness = 8f, Damping = 1.1f, Drive = 0.18f, MaxDeg = 5f },
                new RigSpringDef { Bone = "tail_1", Stiffness = 8f, Damping = 1.0f, Drive = 0.22f, MaxDeg = 6f },
                new RigSpringDef { Bone = "tail_2", Stiffness = 8f, Damping = 0.95f, Drive = 0.26f, MaxDeg = 7f },
                new RigSpringDef { Bone = "tail_3", Stiffness = 7.5f, Damping = 0.9f, Drive = 0.30f, MaxDeg = 9f },
                new RigSpringDef { Bone = "wing_l", Stiffness = 6f, Damping = 1.15f, Drive = 0.16f, MaxDeg = 7f },
                new RigSpringDef { Bone = "wing_r", Stiffness = 6f, Damping = 1.15f, Drive = 0.16f, MaxDeg = 7f },
                new RigSpringDef { Bone = "head", Stiffness = 10f, Damping = 1.8f, Drive = 0.11f, MaxDeg = 3.5f },
                new RigSpringDef { Bone = "neck", Stiffness = 9f, Damping = 1.8f, Drive = 0.10f, MaxDeg = 3f },
                new RigSpringDef { Bone = "fore_l", Stiffness = 9f, Damping = 1.4f, Drive = 0.12f, MaxDeg = 4f },
                new RigSpringDef { Bone = "fore_r", Stiffness = 9f, Damping = 1.4f, Drive = 0.12f, MaxDeg = 4f },
                new RigSpringDef { Bone = "hind_l", Stiffness = 9f, Damping = 1.5f, Drive = 0.10f, MaxDeg = 4f },
                new RigSpringDef { Bone = "hind_r", Stiffness = 9f, Damping = 1.5f, Drive = 0.10f, MaxDeg = 4f },
            },
            IdleQuirks = new()
            {
                new RigIdleQuirk { Name = "wing_rattle", Duration = 1.1f, Bones = new() { ["wing_l"] = 6f, ["wing_r"] = -6f, ["neck"] = 3f } },
                new RigIdleQuirk { Name = "stomp", Duration = 1.2f, Bones = new() { ["torso"] = 2.5f, ["fore_l"] = -7f, ["hind_r"] = 4f, ["tail_0"] = 5f } },
                new RigIdleQuirk { Name = "roar_breathe", Duration = 1.3f, Bones = new() { ["neck"] = -6f, ["head"] = -5f, ["torso"] = 3f } },
            },
            Actions = new Dictionary<DragonRigAction, RigActionDef>
            {
                [DragonRigAction.Claw] = new RigActionDef
                {
                    T1 = 0.091f, T2 = 0.177f, Dur = 0.51f,
                    A = new() { ["torso"] = -5f, ["fore_r"] = 22f, ["fore_l"] = -8f, ["wing_r"] = 9f, ["neck"] = 7f },
                    B = new() { ["torso"] = 9f, ["fore_r"] = -70f, ["fore_l"] = 16f, ["wing_r"] = -19f, ["wing_l"] = 14f, ["neck"] = -10f, ["hind_r"] = -4f, ["tail_0"] = -8f },
                },
                [DragonRigAction.Attack] = new RigActionDef
                {
                    T1 = 0.2f, T2 = 0.34f, Dur = 0.68f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["neck"] = 3.0f, ["head"] = 5.0f, ["wing_l"] = -11.0f, ["wing_r"] = 11.0f, ["tail_0"] = 4.0f, ["tail_1"] = 4.0f },
                    B = new Dictionary<string, float> { ["torso"] = 4.0f, ["neck"] = -4.0f, ["head"] = -9.0f, ["wing_l"] = 14.0f, ["wing_r"] = -14.0f, ["fore_l"] = 12.0f, ["hind_r"] = -4.0f, ["tail_0"] = -5.0f, ["tail_1"] = -5.0f },
                },
                [DragonRigAction.Cast] = new RigActionDef
                {
                    T1 = 0.18f, T2 = 0.32f, Dur = 0.6f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["neck"] = 4.0f, ["head"] = 5.0f, ["wing_l"] = -14.0f, ["wing_r"] = 14.0f, ["tail_0"] = 4.0f },
                    B = new Dictionary<string, float> { ["torso"] = -2.0f, ["neck"] = 2.0f, ["head"] = 3.0f, ["wing_l"] = -17.0f, ["wing_r"] = 17.0f, ["fore_l"] = -6.0f, ["fore_r"] = -6.0f, ["tail_0"] = 2.0f },
                },
                [DragonRigAction.Hurt] = new RigActionDef
                {
                    T1 = 0.08f, T2 = 0.18f, Dur = 0.38f,
                    A = new Dictionary<string, float> { ["torso"] = -4.0f, ["neck"] = 4.0f, ["head"] = 6.0f, ["wing_l"] = -9.0f, ["wing_r"] = 9.0f, ["tail_0"] = 4.0f, ["tail_1"] = 3.0f },
                    B = new Dictionary<string, float> { ["torso"] = -1.0f, ["neck"] = 1.0f, ["head"] = 2.0f, ["wing_l"] = -3.0f, ["wing_r"] = 3.0f },
                },
                [DragonRigAction.Block] = new RigActionDef
                {
                    T1 = 0.12f, T2 = 0.34f, Dur = 0.62f,
                    A = new Dictionary<string, float> { ["torso"] = -2.0f, ["neck"] = -3.0f, ["head"] = 4.0f, ["wing_l"] = 11.0f, ["wing_r"] = -11.0f, ["fore_l"] = 6.0f, ["fore_r"] = 6.0f },
                    B = new Dictionary<string, float> { ["torso"] = -1.0f, ["neck"] = -2.0f, ["head"] = 3.0f, ["wing_l"] = 8.0f, ["wing_r"] = -8.0f, ["fore_l"] = 4.0f, ["fore_r"] = 4.0f },
                },
                [DragonRigAction.Death] = new RigActionDef
                {
                    T1 = 0.22f, T2 = 0.55f, Dur = 1.0f,
                    A = new Dictionary<string, float> { ["torso"] = -5.0f, ["neck"] = 5.0f, ["head"] = 8.0f, ["wing_l"] = -11.0f, ["wing_r"] = 11.0f, ["hind_l"] = -5.0f, ["fore_l"] = 5.0f },
                    B = new Dictionary<string, float> { ["torso"] = -11.0f, ["neck"] = 9.0f, ["head"] = 12.0f, ["wing_l"] = -19.0f, ["wing_r"] = 19.0f, ["hind_l"] = -9.0f, ["fore_l"] = 9.0f, ["tail_0"] = 7.0f, ["tail_1"] = 7.0f },
                },
            },
        };
    }


    private static RigConfig BuildStage2Guard()
    {
        return new RigConfig
        {
            BlinkMin = 2.8f, BlinkMax = 6.2f, BlinkClose = 0.125f, QuirkMin = 4.8f, QuirkMax = 9.5f, GlowPulse = 1.15f, MouthGlowFade = 3.4f,
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 330f, PivotY = 400f },
                // 防御形态右翼整体左移 125px 贴回龙背（原位置悬在颈/头上方显得脱节）；枢轴随翼同步左移，扇动仍绕翼根
                new RigBoneDef { Name = "wing_r", Parent = "torso", PivotX = 520f, PivotY = 229f, Z = 0, Part = "characters/rig2b/wing_r", PartX = 305f, PartY = 89f, Scale = 1.5f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/wing_r_glow", PartX = 305f, PartY = 89f, Z = 0, Role = RigPartRole.SteadyGlow, Opacity = 0.88f } } },
                new RigBoneDef { Name = "wing_l", Parent = "torso", PivotX = 448f, PivotY = 292f, Z = 1, Part = "characters/rig2b/wing_l", PartX = 12f, PartY = 4f, Scale = 1.15f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/wing_l_glow", PartX = 12f, PartY = 4f, Z = 1, Role = RigPartRole.SteadyGlow, Opacity = 0.72f } } },
                new RigBoneDef { Name = "tail_3", Parent = "tail_2", PivotX = 48f, PivotY = 362f, Z = 2, Part = "characters/rig2b/tail_3", PartX = 11f, PartY = 252f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 140f, PivotY = 428f, Z = 3, Part = "characters/rig2b/tail_2", PartX = 16f, PartY = 359f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 208f, PivotY = 420f, Z = 4, Part = "characters/rig2b/tail_1", PartX = 139f, PartY = 343f },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 272f, PivotY = 415f, Z = 5, Part = "characters/rig2b/tail_0", PartX = 198f, PartY = 325f },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 420f, PivotY = 385f, Z = 6, Part = "characters/rig2b/torso", PartX = 227f, PartY = 287f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/torso_glow", PartX = 227f, PartY = 287f, Z = 6, Role = RigPartRole.Glow, Opacity = 0.95f } } },
                new RigBoneDef { Name = "hind_r", Parent = "body", PivotX = 355f, PivotY = 452f, Z = 7, Part = "characters/rig2b/hind_r", PartX = 270f, PartY = 441f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/hind_r_glow", PartX = 270f, PartY = 441f, Z = 7, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "hind_l", Parent = "body", PivotX = 298f, PivotY = 392f, Z = 8, Part = "characters/rig2b/hind_l", PartX = 164f, PartY = 335f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/hind_l_glow", PartX = 164f, PartY = 335f, Z = 8, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "neck", Parent = "torso", PivotX = 505f, PivotY = 365f, Z = 9, Part = "characters/rig2b/neck", PartX = 450f, PartY = 208f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/neck_glow", PartX = 450f, PartY = 208f, Z = 9, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "fore_r", Parent = "torso", PivotX = 498f, PivotY = 455f, Z = 10, Part = "characters/rig2b/fore_r", PartX = 405f, PartY = 415f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/fore_r_glow", PartX = 405f, PartY = 415f, Z = 10, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "fore_l", Parent = "torso", PivotX = 561f, PivotY = 425f, Z = 5, Part = "characters/rig2b/fore_l", PartX = 506f, PartY = 391f,
                    ExtraParts = new() { new RigPartDef { Part = "characters/rig2b/fore_l_glow", PartX = 506f, PartY = 391f, Z = 5, Role = RigPartRole.Glow, Opacity = 0.85f } } },
                new RigBoneDef { Name = "head", Parent = "neck", PivotX = 600f, PivotY = 315f, Z = 12, Part = "characters/rig2b/head", PartX = 543f, PartY = 168f,
                    ExtraParts = new()
                    {
                        new RigPartDef { Part = "characters/rig2b/head_glow", PartX = 543f, PartY = 168f, Z = 12, Role = RigPartRole.Glow, Opacity = 0.8f },
                        new RigPartDef { Part = "characters/rig2b/mouth_glow", PartX = 543f, PartY = 168f, Z = 12, Role = RigPartRole.MouthGlow, Opacity = 1f },
                        new RigPartDef { Part = "characters/rig2b/eyelid", PartX = 543f, PartY = 168f, Z = 13, Role = RigPartRole.Eyelid },
                    } },
            },
            RotChannels = new[]
            {
                new RigRotChannel("torso", 0.6f, 0.0f, 3.0f),
                new RigRotChannel("neck", 1.3f, 0.4f, 3.0f),
                new RigRotChannel("head", 1.8f, 0.8f, 3.0f),
                new RigRotChannel("wing_l", 9.0f, 0.0f, 2.1f),
                new RigRotChannel("wing_l", 2.4f, 1.3f, 1.05f),
                new RigRotChannel("wing_r", -8.5f, 0.0f, 2.1f),
                new RigRotChannel("wing_r", -2.2f, 1.3f, 1.05f),
                new RigRotChannel("fore_l", 1.6f, 0.5f, 3.0f),
                new RigRotChannel("fore_r", -1.8f, 0.7f, 3.0f),
                new RigRotChannel("hind_l", 1.2f, 0.3f, 3.0f),
                new RigRotChannel("hind_r", -1.0f, 0.6f, 3.0f),
                new RigRotChannel("tail_0", 3.4f, 0.0f, 3.6f),
                new RigRotChannel("tail_1", 3.4f, -0.75f, 3.6f),
                new RigRotChannel("tail_2", 3.4f, -1.5f, 3.6f),
                new RigRotChannel("tail_3", 3.4f, -2.25f, 3.6f),
            },
            ScaleBone = "torso", ScaleAmp = 0.015f, ScalePeriod = 3.0f,
            BobBone = "body", BobAmp = 2.6f, BobPeriod = 3.0f,
            Springs = new()
            {
                new RigSpringDef { Bone = "tail_0", Stiffness = 8f, Damping = 1.1f, Drive = 0.18f, MaxDeg = 5f },
                new RigSpringDef { Bone = "tail_1", Stiffness = 8f, Damping = 1.0f, Drive = 0.22f, MaxDeg = 6f },
                new RigSpringDef { Bone = "tail_2", Stiffness = 8f, Damping = 0.95f, Drive = 0.26f, MaxDeg = 7f },
                new RigSpringDef { Bone = "tail_3", Stiffness = 7.5f, Damping = 0.9f, Drive = 0.30f, MaxDeg = 9f },
                new RigSpringDef { Bone = "wing_l", Stiffness = 6f, Damping = 1.15f, Drive = 0.16f, MaxDeg = 7f },
                new RigSpringDef { Bone = "wing_r", Stiffness = 6f, Damping = 1.15f, Drive = 0.16f, MaxDeg = 7f },
                new RigSpringDef { Bone = "head", Stiffness = 10f, Damping = 1.8f, Drive = 0.11f, MaxDeg = 3.5f },
                new RigSpringDef { Bone = "neck", Stiffness = 9f, Damping = 1.8f, Drive = 0.10f, MaxDeg = 3f },
                new RigSpringDef { Bone = "fore_l", Stiffness = 9f, Damping = 1.4f, Drive = 0.12f, MaxDeg = 4f },
                new RigSpringDef { Bone = "fore_r", Stiffness = 9f, Damping = 1.4f, Drive = 0.12f, MaxDeg = 4f },
                new RigSpringDef { Bone = "hind_l", Stiffness = 9f, Damping = 1.5f, Drive = 0.10f, MaxDeg = 4f },
                new RigSpringDef { Bone = "hind_r", Stiffness = 9f, Damping = 1.5f, Drive = 0.10f, MaxDeg = 4f },
            },
            IdleQuirks = new()
            {
                new RigIdleQuirk { Name = "wing_rattle", Duration = 1.1f, Bones = new() { ["wing_l"] = 6f, ["wing_r"] = -6f, ["neck"] = 3f } },
                new RigIdleQuirk { Name = "stomp", Duration = 1.2f, Bones = new() { ["torso"] = 2.5f, ["fore_l"] = -7f, ["hind_r"] = 4f, ["tail_0"] = 5f } },
                new RigIdleQuirk { Name = "roar_breathe", Duration = 1.3f, Bones = new() { ["neck"] = -6f, ["head"] = -5f, ["torso"] = 3f } },
                new RigIdleQuirk { Name = "tail_swish", Duration = 1.2f, Bones = new() { ["tail_0"] = 6f, ["tail_1"] = 5f, ["tail_2"] = -6f, ["tail_3"] = -5f } },
            },
            Actions = new Dictionary<DragonRigAction, RigActionDef>
            {
                [DragonRigAction.Claw] = new RigActionDef
                {
                    T1 = 0.091f, T2 = 0.177f, Dur = 0.51f,
                    A = new() { ["torso"] = -5f, ["fore_r"] = 22f, ["fore_l"] = -8f, ["wing_r"] = 9f, ["neck"] = 7f },
                    B = new() { ["torso"] = 9f, ["fore_r"] = -70f, ["fore_l"] = 16f, ["wing_r"] = -19f, ["wing_l"] = 14f, ["neck"] = -10f, ["hind_r"] = -4f, ["tail_0"] = -8f },
                },
                [DragonRigAction.Attack] = new RigActionDef
                {
                    T1 = 0.2f, T2 = 0.34f, Dur = 0.68f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["neck"] = 3.0f, ["head"] = 5.0f, ["wing_l"] = -11.0f, ["wing_r"] = 11.0f, ["tail_0"] = 4.0f, ["tail_1"] = 4.0f },
                    B = new Dictionary<string, float> { ["torso"] = 4.0f, ["neck"] = -4.0f, ["head"] = -9.0f, ["wing_l"] = 14.0f, ["wing_r"] = -14.0f, ["fore_l"] = 12.0f, ["hind_r"] = -4.0f, ["tail_0"] = -5.0f, ["tail_1"] = -5.0f },
                },
                [DragonRigAction.Cast] = new RigActionDef
                {
                    T1 = 0.18f, T2 = 0.32f, Dur = 0.6f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["neck"] = 4.0f, ["head"] = 5.0f, ["wing_l"] = -14.0f, ["wing_r"] = 14.0f, ["tail_0"] = 4.0f },
                    B = new Dictionary<string, float> { ["torso"] = -2.0f, ["neck"] = 2.0f, ["head"] = 3.0f, ["wing_l"] = -17.0f, ["wing_r"] = 17.0f, ["fore_l"] = -6.0f, ["fore_r"] = -6.0f, ["tail_0"] = 2.0f },
                },
                [DragonRigAction.Hurt] = new RigActionDef
                {
                    T1 = 0.08f, T2 = 0.18f, Dur = 0.38f,
                    A = new Dictionary<string, float> { ["torso"] = -4.0f, ["neck"] = 4.0f, ["head"] = 6.0f, ["wing_l"] = -9.0f, ["wing_r"] = 9.0f, ["tail_0"] = 4.0f, ["tail_1"] = 3.0f },
                    B = new Dictionary<string, float> { ["torso"] = -1.0f, ["neck"] = 1.0f, ["head"] = 2.0f, ["wing_l"] = -3.0f, ["wing_r"] = 3.0f },
                },
                [DragonRigAction.Block] = new RigActionDef
                {
                    T1 = 0.12f, T2 = 0.34f, Dur = 0.62f,
                    A = new Dictionary<string, float> { ["torso"] = -2.0f, ["neck"] = -3.0f, ["head"] = 4.0f, ["wing_l"] = 11.0f, ["wing_r"] = -11.0f, ["fore_l"] = 6.0f, ["fore_r"] = 6.0f },
                    B = new Dictionary<string, float> { ["torso"] = -1.0f, ["neck"] = -2.0f, ["head"] = 3.0f, ["wing_l"] = 8.0f, ["wing_r"] = -8.0f, ["fore_l"] = 4.0f, ["fore_r"] = 4.0f },
                },
                [DragonRigAction.Death] = new RigActionDef
                {
                    T1 = 0.22f, T2 = 0.55f, Dur = 1.0f,
                    A = new Dictionary<string, float> { ["torso"] = -5.0f, ["neck"] = 5.0f, ["head"] = 8.0f, ["wing_l"] = -11.0f, ["wing_r"] = 11.0f, ["hind_l"] = -5.0f, ["fore_l"] = 5.0f },
                    B = new Dictionary<string, float> { ["torso"] = -11.0f, ["neck"] = 9.0f, ["head"] = 12.0f, ["wing_l"] = -19.0f, ["wing_r"] = 19.0f, ["hind_l"] = -9.0f, ["fore_l"] = 9.0f, ["tail_0"] = 7.0f, ["tail_1"] = 7.0f },
                },
            },
        };
    }

    private static RigConfig BuildStage2Glide()
    {
        return new RigConfig
        {
            BlinkMin = 9999f, BlinkMax = 9999f, QuirkMin = 9999f, QuirkMax = 9999f, GlowPulse = 0f, MouthGlowFade = 2.4f,
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 1246f, PivotY = 850f, Z = 10, Part = "characters/rig2g/body", PartX = 29f, PartY = 582f },
                new RigBoneDef { Name = "wing_l", Parent = "body", PivotX = 1335f, PivotY = 760f, Z = 1, Part = "characters/rig2g/wing_l", PartX = 632f, PartY = 526f },
                new RigBoneDef { Name = "wing_l_tip", Parent = "wing_l", PivotX = 600f, PivotY = 670f, Z = 0, Part = "characters/rig2g/wing_l_tip", PartX = 29f, PartY = 544f },
                new RigBoneDef { Name = "wing_r", Parent = "body", PivotX = 1770f, PivotY = 768f, Z = 3, Part = "characters/rig2g/wing_r", PartX = 1712f, PartY = 586f },
                new RigBoneDef { Name = "wing_r_tip", Parent = "wing_r", PivotX = 2035f, PivotY = 690f, Z = 2, Part = "characters/rig2g/wing_r_tip", PartX = 2002f, PartY = 609f },
                new RigBoneDef { Name = "tail_1", Parent = "body", PivotX = 982f, PivotY = 1055f, Z = 5, Part = "characters/rig2g/tail_mid", PartX = 817f, PartY = 930f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 820f, PivotY = 1062f, Z = 4, Part = "characters/rig2g/tail_tip", PartX = 527f, PartY = 930f },
                // 四肢（从 body 拆出，绘制在身体上层）：枢轴分别在髋 / 肩关节
                new RigBoneDef { Name = "hind_r", Parent = "body", PivotX = 1270f, PivotY = 1040f, Z = 11, Part = "characters/rig2g/hind_r", PartX = 1148f, PartY = 979f },
                new RigBoneDef { Name = "hind_l", Parent = "body", PivotX = 1100f, PivotY = 1010f, Z = 12, Part = "characters/rig2g/hind_l", PartX = 934f, PartY = 964f },
                new RigBoneDef { Name = "fore_r", Parent = "body", PivotX = 1345f, PivotY = 1075f, Z = 13, Part = "characters/rig2g/fore_r", PartX = 1282f, PartY = 1044f },
                new RigBoneDef { Name = "fore_l", Parent = "body", PivotX = 1580f, PivotY = 1020f, Z = 14, Part = "characters/rig2g/fore_l", PartX = 1472f, PartY = 971f },
                // 锚点骨骼（无部件）：枢轴即嘴部 / 胸口（母图像素坐标），供喷吐火流、落点瞄准与变身闪光取锚点
                new RigBoneDef { Name = "head", Parent = "body", PivotX = 1675f, PivotY = 800f, Z = 20 },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 1450f, PivotY = 895f, Z = 20 },
            },
            ScaleBone = "", ScaleAmp = 0f, ScalePeriod = 3f,
            BobBone = "body", BobAmp = 0f, BobPeriod = 3f,
            RotChannels = System.Array.Empty<RigRotChannel>(),
            // 滑翔惯性弹簧：翼根/翼尖/尾段/四肢在父骨与机身俯仰变化时产生滞后与过冲
            Springs = new()
            {
                new RigSpringDef { Bone = "wing_l", Stiffness = 9f, Damping = 1.6f, Drive = 0.10f, MaxDeg = 4f },
                new RigSpringDef { Bone = "wing_r", Stiffness = 9f, Damping = 1.6f, Drive = 0.10f, MaxDeg = 4f },
                new RigSpringDef { Bone = "wing_l_tip", Stiffness = 7f, Damping = 1.2f, Drive = 0.18f, MaxDeg = 5f },
                new RigSpringDef { Bone = "wing_r_tip", Stiffness = 7f, Damping = 1.2f, Drive = 0.18f, MaxDeg = 5f },
                new RigSpringDef { Bone = "tail_1", Stiffness = 8f, Damping = 1.2f, Drive = 0.14f, MaxDeg = 5f },
                new RigSpringDef { Bone = "tail_2", Stiffness = 7f, Damping = 1.0f, Drive = 0.22f, MaxDeg = 7f },
                new RigSpringDef { Bone = "hind_l", Stiffness = 9f, Damping = 1.4f, Drive = 0.16f, MaxDeg = 5f },
                new RigSpringDef { Bone = "hind_r", Stiffness = 9f, Damping = 1.4f, Drive = 0.16f, MaxDeg = 5f },
                new RigSpringDef { Bone = "fore_l", Stiffness = 9f, Damping = 1.4f, Drive = 0.16f, MaxDeg = 4.5f },
                new RigSpringDef { Bone = "fore_r", Stiffness = 9f, Damping = 1.4f, Drive = 0.16f, MaxDeg = 4.5f },
            },
            IdleQuirks = new(),
            Actions = new Dictionary<DragonRigAction, RigActionDef>(),
        };
    }

}

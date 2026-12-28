using System.Collections.Generic;

namespace DragonbornMod.Core;

/// <summary>三种形态的 2D 骨骼立绘配置（骨骼表、待机通道、动作关键姿势）。由拆件脚本生成。</summary>
public static class DragonbornRigConfigs
{
    public static readonly RigConfig Stage0 = BuildStage0();

    public static readonly RigConfig Stage1 = BuildStage1();

    public static readonly RigConfig Stage2 = BuildStage2();

    internal const float HybridClawFxAt = 0.120f;
    internal const float DragonClawFxAt = 0.140f;

    private static RigConfig BuildStage0()
    {
        return new RigConfig
        {
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 300f, PivotY = 440f },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 188f, PivotY = 447f, Z = 0, Part = "characters/rig0/tail_0", PartX = 66f, PartY = 461f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 73f, PivotY = 528f, Z = 1, Part = "characters/rig0/tail_1", PartX = 4f, PartY = 504f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 60.5f, PivotY = 642f, Z = 2, Part = "characters/rig0/tail_2", PartX = 47f, PartY = 596f },
                new RigBoneDef { Name = "leg_l", Parent = "body", PivotX = 238f, PivotY = 462f, Z = 3, Part = "characters/rig0/leg_l", PartX = 104f, PartY = 473f },
                new RigBoneDef { Name = "leg_r", Parent = "body", PivotX = 398f, PivotY = 448f, Z = 4, Part = "characters/rig0/leg_r", PartX = 348f, PartY = 412f },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 300f, PivotY = 440f, Z = 5, Part = "characters/rig0/torso", PartX = 141f, PartY = 126f },
                new RigBoneDef { Name = "arm_l", Parent = "torso", PivotX = 210f, PivotY = 185f, Z = 6, Part = "characters/rig0/arm_l", PartX = 84f, PartY = 76f },
                new RigBoneDef { Name = "flame", Parent = "arm_r", PivotX = 512f, PivotY = 225f, Z = 8, Part = "characters/rig0/flame", PartX = 466f, PartY = 95f },
                new RigBoneDef { Name = "arm_r", Parent = "torso", PivotX = 378f, PivotY = 158f, Z = 9, Part = "characters/rig0/arm_r", PartX = 332f, PartY = 128f },
                new RigBoneDef { Name = "head", Parent = "torso", PivotX = 295f, PivotY = 140f, Z = 11, Part = "characters/rig0/head", PartX = 227f, PartY = 4f },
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
            ScaleBone = "torso", ScaleAmp = 0.012f, ScalePeriod = 2.8f,
            BobBone = "body", BobAmp = 2.5f, BobPeriod = 2.8f,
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
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 330f, PivotY = 455f },
                new RigBoneDef { Name = "wing_l", Parent = "torso", PivotX = 292f, PivotY = 258f, Z = 0, Part = "characters/rig/lwing", PartX = 26f, PartY = 15f },
                new RigBoneDef { Name = "wing_r", Parent = "torso", PivotX = 410f, PivotY = 300f, Z = 1, Part = "characters/rig/rwing", PartX = 355f, PartY = 85f },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 258f, PivotY = 462f, Z = 2, Part = "characters/rig/tail_0", PartX = 163f, PartY = 408f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 199.3f, PivotY = 568.4f, Z = 3, Part = "characters/rig/tail_1", PartX = 166f, PartY = 553f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 285.5f, PivotY = 633.4f, Z = 4, Part = "characters/rig/tail_2", PartX = 275f, PartY = 613f },
                new RigBoneDef { Name = "tail_3", Parent = "tail_2", PivotX = 379.3f, PivotY = 693.6f, Z = 5, Part = "characters/rig/tail_3", PartX = 267f, PartY = 683f },
                new RigBoneDef { Name = "tail_4", Parent = "tail_3", PivotX = 274.4f, PivotY = 725.8f, Z = 6, Part = "characters/rig/tail_4", PartX = 216f, PartY = 709f },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 330f, PivotY = 455f, Z = 7, Part = "characters/rig/torso", PartX = 227f, PartY = 187f },
                new RigBoneDef { Name = "leg_l", Parent = "body", PivotX = 295f, PivotY = 462f, Z = 8, Part = "characters/rig/leg_l", PartX = 216f, PartY = 442f },
                new RigBoneDef { Name = "leg_r", Parent = "body", PivotX = 352f, PivotY = 452f, Z = 9, Part = "characters/rig/leg_r", PartX = 293f, PartY = 422f },
                new RigBoneDef { Name = "arm_l", Parent = "torso", PivotX = 252f, PivotY = 262f, Z = 10, Part = "characters/rig/arm_l", PartX = 162f, PartY = 228f },
                new RigBoneDef { Name = "arm_r", Parent = "torso", PivotX = 368f, PivotY = 282f, Z = 12, Part = "characters/rig/arm_r", PartX = 326f, PartY = 251f },
                new RigBoneDef { Name = "head", Parent = "torso", PivotX = 352f, PivotY = 252f, Z = 14, Part = "characters/rig/head", PartX = 279f, PartY = 116f },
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
            ScaleBone = "torso", ScaleAmp = 0.014f, ScalePeriod = 2.8f,
            BobBone = "body", BobAmp = 5.0f, BobPeriod = 2.8f,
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
                    T1 = 0.12f, T2 = 0.34f, Dur = 0.6f,
                    A = new Dictionary<string, float> { ["torso"] = -3.0f, ["head"] = -2.0f, ["wing_l"] = 10.0f, ["wing_r"] = -10.0f, ["arm_l"] = 14.0f, ["arm_r"] = -14.0f, ["leg_l"] = 3.0f, ["leg_r"] = -2.0f },
                    B = new Dictionary<string, float> { ["torso"] = -2.0f, ["head"] = -1.0f, ["wing_l"] = 7.0f, ["wing_r"] = -7.0f, ["arm_l"] = 10.0f, ["arm_r"] = -10.0f, ["leg_l"] = 2.0f, ["leg_r"] = -1.0f },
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
            Bones = new[]
            {
                new RigBoneDef { Name = "body", PivotX = 440f, PivotY = 430f },
                new RigBoneDef { Name = "wing_l", Parent = "torso", PivotX = 352f, PivotY = 225f, Z = 0, Part = "characters/rig2/lwing", PartX = 4f, PartY = 4f },
                new RigBoneDef { Name = "wing_r", Parent = "torso", PivotX = 542f, PivotY = 205f, Z = 1, Part = "characters/rig2/rwing", PartX = 554f, PartY = 22f },
                new RigBoneDef { Name = "tail_0", Parent = "body", PivotX = 338f, PivotY = 425f, Z = 2, Part = "characters/rig2/tail_0", PartX = 213f, PartY = 444f },
                new RigBoneDef { Name = "tail_1", Parent = "tail_0", PivotX = 225.5f, PivotY = 501.5f, Z = 3, Part = "characters/rig2/tail_1", PartX = 111f, PartY = 438f },
                new RigBoneDef { Name = "tail_2", Parent = "tail_1", PivotX = 132.7f, PivotY = 467.7f, Z = 4, Part = "characters/rig2/tail_2", PartX = 86f, PartY = 330f },
                new RigBoneDef { Name = "tail_3", Parent = "tail_2", PivotX = 161f, PivotY = 359f, Z = 5, Part = "characters/rig2/tail_3", PartX = 148f, PartY = 306f },
                new RigBoneDef { Name = "torso", Parent = "body", PivotX = 450f, PivotY = 430f, Z = 6, Part = "characters/rig2/torso", PartX = 252f, PartY = 253f },
                new RigBoneDef { Name = "neck", Parent = "torso", PivotX = 480f, PivotY = 315f, Z = 7, Part = "characters/rig2/neck", PartX = 370f, PartY = 116f },
                new RigBoneDef { Name = "hind_l", Parent = "body", PivotX = 292f, PivotY = 420f, Z = 8, Part = "characters/rig2/hind_l", PartX = 221f, PartY = 386f },
                new RigBoneDef { Name = "hind_r", Parent = "body", PivotX = 486f, PivotY = 430f, Z = 9, Part = "characters/rig2/hind_r", PartX = 417f, PartY = 394f },
                new RigBoneDef { Name = "fore_l", Parent = "torso", PivotX = 398f, PivotY = 300f, Z = 10, Part = "characters/rig2/fore_l", PartX = 328f, PartY = 240f },
                new RigBoneDef { Name = "fore_r", Parent = "torso", PivotX = 585f, PivotY = 315f, Z = 11, Part = "characters/rig2/fore_r", PartX = 540f, PartY = 297f },
                new RigBoneDef { Name = "head", Parent = "neck", PivotX = 485f, PivotY = 155f, Z = 12, Part = "characters/rig2/head", PartX = 362f, PartY = 25f },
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
            ScaleBone = "torso", ScaleAmp = 0.012f, ScalePeriod = 3.0f,
            BobBone = "body", BobAmp = 3.0f, BobPeriod = 3.0f,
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

}

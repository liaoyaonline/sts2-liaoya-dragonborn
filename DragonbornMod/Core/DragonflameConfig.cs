using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using MegaCrit.Sts2.Core.Logging;

namespace DragonbornMod.Core;

/// <summary>
/// 龙炎体系占位配置读取器。
/// 读取 mod 目录下 dragonflame_config.json；文件/字段缺失或 JSON 损坏时回退到代码内占位默认值，并记录日志，不抛出异常。
/// 所有卡牌与 Power 的数值均从此处读取，避免写死在逻辑中。
/// </summary>
public static class DragonflameConfig
{
    private static bool _loaded;
    private static JsonElement? _root;

    // ---- 占位默认值（仅作为配置缺失时的安全回退） ----
    private const int DefaultDamagePerStack = 2;
    private const int DefaultDurationTurns = 3;
    private const int DefaultMaxStacks = 99;
    private const int DefaultAttributeDurationTurns = 3;
    private const string DefaultRepeatMode = "stack";
    private const int DefaultScorchAddPerTurn = 1;
    private const int DefaultScorchMaxStacks = 10;
    private const int DefaultBurstStartTriggers = 1;
    private const int DefaultBurstEndTriggers = 1;
    private const int DefaultBaseEndTriggers = 1;
    private const string DefaultPierceRange = "all";
    private const int DefaultPierceExtraTargets = 2;
    private const int DefaultPierceTriggersPerTurn = 1;

    private const int DefaultScorchCost = 1;
    private const int DefaultScorchBaseStacks = 2;
    private const int DefaultScorchUpgradeStacks = 1;
    private const int DefaultBurstCost = 1;
    private const int DefaultBurstBaseStacks = 2;
    private const int DefaultBurstUpgradeStacks = 1;
    private const int DefaultPierceCost = 1;
    private const int DefaultPierceBaseStacks = 2;
    private const int DefaultPierceUpgradeStacks = 1;
    private const int DefaultDragonScaleCost = 1;
    private const int DefaultDragonScaleBlock = 8;
    private const int DefaultDragonScaleDuration = 2;
    private const int DefaultDragonScaleUpgradeBlock = 2;
    private const int DefaultDragonNestCost = 2;
    private const int DefaultDragonNestStacks = 1;
    private const int DefaultDragonNestUpgradeStacks = 1;
    private const int DefaultFireMonarchCost = 2;
    private const int DefaultFireMonarchDiscount = 1;
    private const int DefaultFireMonarchUpgradeCostReduction = 1;
    private const int DefaultAscensionRitualCost = 3;
    private const int DefaultAscensionStage0Energy = 1;
    private const int DefaultAscensionStage1Str = 1;
    private const int DefaultAscensionStage1Dex = 1;
    private const int DefaultAscensionStage1Discount = 1;
    private const int DefaultAscensionStage1Draw = 1;
    private const int DefaultAscensionStage2Str = 3;
    private const int DefaultAscensionStage2Dex = 3;
    private const int DefaultAscensionStage2Discount = 1;
    private const int DefaultAscensionStage2Cards = 2;
    private const int DefaultAscensionUpgradeCostReduction = 1;
    private const int DefaultFireSnakeCost = 1;
    private const int DefaultFireSnakeDamage = 6;
    private const int DefaultFireSnakeHitsNormal = 1;
    private const int DefaultFireSnakeHitsScorch = 2;
    private const int DefaultFireSnakeUpgradeDamage = 2;
    private const int DefaultFlameGiantCost = 2;
    private const int DefaultFlameGiantDamage = 10;
    private const int DefaultFlameGiantArmor = 6;
    private const int DefaultFlameGiantArmorDuration = 2;
    private const int DefaultFlameGiantUpgradeDamage = 3;
    private const int DefaultFlameGiantUpgradeArmor = 2;

    // ---- 龙炎机制 ----
    public static int DamagePerStack => GetInt("dragonflame", "damage_per_stack", DefaultDamagePerStack);
    public static int DurationTurns => Math.Max(1, GetInt("dragonflame", "duration_turns", DefaultDurationTurns));
    public static int MaxStacks => Math.Max(1, GetInt("dragonflame", "max_stacks", DefaultMaxStacks));
    public static int AttributeDurationTurns => Math.Max(1, GetInt("dragonflame", "attribute_duration_turns", DefaultAttributeDurationTurns));
    public static int AttributeApplyLayers => Math.Max(1, GetInt("dragonflame", "attribute_apply_layers", 1));
    public static string RepeatMode
    {
        get
        {
            string mode = GetString("dragonflame", "repeat_mode", DefaultRepeatMode).Trim().ToLowerInvariant();
            return mode == "refresh" ? "refresh" : "stack";
        }
    }
    public static int ScorchAddPerTurn => Math.Max(0, GetInt("dragonflame", "scorch_add_per_turn", DefaultScorchAddPerTurn));
    public static int ScorchMaxStacks => Math.Max(1, GetInt("dragonflame", "scorch_max_stacks", DefaultScorchMaxStacks));
    public static int BurstStartTriggers => Math.Max(0, GetInt("dragonflame", "burst_start_triggers", DefaultBurstStartTriggers));
    public static int BurstEndTriggers => Math.Max(0, GetInt("dragonflame", "burst_end_triggers", DefaultBurstEndTriggers));
    public static int BaseEndTriggers => Math.Max(1, GetInt("dragonflame", "base_end_triggers", DefaultBaseEndTriggers));
    public static int PierceExtraTargets => Math.Max(0, GetInt("dragonflame", "pierce_extra_targets", DefaultPierceExtraTargets));
    public static int PierceTriggersPerTurn => Math.Max(0, GetInt("dragonflame", "pierce_triggers_per_turn", DefaultPierceTriggersPerTurn));
    public static string PierceRange
    {
        get
        {
            string range = GetString("dragonflame", "pierce_range", DefaultPierceRange).Trim().ToLowerInvariant();
            return range == "adjacent" || range == "count" ? range : "all";
        }
    }

    // ---- 卡牌数值 ----
    public static int ScorchCost => NonNegative("cards", "scorch_cost", DefaultScorchCost);
    public static int ScorchBaseStacks => Math.Max(1, GetInt("cards", "scorch_base_stacks", DefaultScorchBaseStacks));
    public static int ScorchUpgradeStacks => Math.Max(0, GetInt("cards", "scorch_upgrade_stacks", DefaultScorchUpgradeStacks));
    public static int BurstCost => NonNegative("cards", "burst_cost", DefaultBurstCost);
    public static int BurstBaseStacks => Math.Max(1, GetInt("cards", "burst_base_stacks", DefaultBurstBaseStacks));
    public static int BurstUpgradeStacks => Math.Max(0, GetInt("cards", "burst_upgrade_stacks", DefaultBurstUpgradeStacks));
    public static int PierceCost => NonNegative("cards", "pierce_cost", DefaultPierceCost);
    public static int PierceBaseStacks => Math.Max(1, GetInt("cards", "pierce_base_stacks", DefaultPierceBaseStacks));
    public static int PierceUpgradeStacks => Math.Max(0, GetInt("cards", "pierce_upgrade_stacks", DefaultPierceUpgradeStacks));
    public static int DragonScaleCost => NonNegative("cards", "dragon_scale_cost", DefaultDragonScaleCost);
    public static int DragonScaleBlock => Math.Max(0, GetInt("cards", "dragon_scale_block", DefaultDragonScaleBlock));
    public static int DragonScaleDuration => Math.Max(1, GetInt("cards", "dragon_scale_duration", DefaultDragonScaleDuration));
    public static int DragonScaleUpgradeBlock => Math.Max(0, GetInt("cards", "dragon_scale_upgrade_block", DefaultDragonScaleUpgradeBlock));
    public static int DragonNestCost => NonNegative("cards", "dragon_nest_cost", DefaultDragonNestCost);
    public static int DragonNestStacks => Math.Max(1, GetInt("cards", "dragon_nest_stacks", DefaultDragonNestStacks));
    public static int DragonNestUpgradeStacks => Math.Max(0, GetInt("cards", "dragon_nest_upgrade_stacks", DefaultDragonNestUpgradeStacks));
    public static int FireMonarchCost => NonNegative("cards", "fire_monarch_cost", DefaultFireMonarchCost);
    public static int FireMonarchDiscount => Math.Max(0, GetInt("cards", "fire_monarch_discount", DefaultFireMonarchDiscount));
    public static int FireMonarchUpgradeCostReduction => Math.Max(0, GetInt("cards", "fire_monarch_upgrade_cost_reduction", DefaultFireMonarchUpgradeCostReduction));
    public static int AscensionRitualCost => NonNegative("cards", "ascension_ritual_cost", DefaultAscensionRitualCost);
    public static int AscensionStage0Energy => Math.Max(0, GetInt("cards", "ascension_stage0_energy", DefaultAscensionStage0Energy));
    public static int AscensionStage1Str => Math.Max(0, GetInt("cards", "ascension_stage1_str", DefaultAscensionStage1Str));
    public static int AscensionStage1Dex => Math.Max(0, GetInt("cards", "ascension_stage1_dex", DefaultAscensionStage1Dex));
    public static int AscensionStage1Discount => Math.Max(0, GetInt("cards", "ascension_stage1_discount", DefaultAscensionStage1Discount));
    public static int AscensionStage1Draw => Math.Max(0, GetInt("cards", "ascension_stage1_draw", DefaultAscensionStage1Draw));
    public static int AscensionStage2Str => Math.Max(0, GetInt("cards", "ascension_stage2_str", DefaultAscensionStage2Str));
    public static int AscensionStage2Dex => Math.Max(0, GetInt("cards", "ascension_stage2_dex", DefaultAscensionStage2Dex));
    public static int AscensionStage2Discount => Math.Max(0, GetInt("cards", "ascension_stage2_discount", DefaultAscensionStage2Discount));
    public static int AscensionStage2Cards => Math.Max(0, GetInt("cards", "ascension_stage2_cards", DefaultAscensionStage2Cards));
    public static int AscensionStage1Layers => Math.Max(1, GetInt("cards", "ascension_stage1_layers", 1));
    public static int AscensionStage2Layers => Math.Max(1, GetInt("cards", "ascension_stage2_layers", 1));
    public static int AscensionUpgradeCostReduction => Math.Max(0, GetInt("cards", "ascension_upgrade_cost_reduction", DefaultAscensionUpgradeCostReduction));
    public static int FireSnakeCost => NonNegative("cards", "fire_snake_cost", DefaultFireSnakeCost);
    public static int FireSnakeDamage => Math.Max(0, GetInt("cards", "fire_snake_damage", DefaultFireSnakeDamage));
    public static int FireSnakeHitsNormal => Math.Max(1, GetInt("cards", "fire_snake_hits_normal", DefaultFireSnakeHitsNormal));
    public static int FireSnakeHitsScorch => Math.Max(1, GetInt("cards", "fire_snake_hits_scorch", DefaultFireSnakeHitsScorch));
    public static int FireSnakeUpgradeDamage => Math.Max(0, GetInt("cards", "fire_snake_upgrade_damage", DefaultFireSnakeUpgradeDamage));
    public static int FlameGiantCost => NonNegative("cards", "flame_giant_cost", DefaultFlameGiantCost);
    public static int FlameGiantDamage => Math.Max(0, GetInt("cards", "flame_giant_damage", DefaultFlameGiantDamage));
    public static int FlameGiantArmor => Math.Max(0, GetInt("cards", "flame_giant_armor", DefaultFlameGiantArmor));
    public static int FlameGiantArmorDuration => Math.Max(1, GetInt("cards", "flame_giant_armor_duration", DefaultFlameGiantArmorDuration));
    public static int FlameGiantUpgradeDamage => Math.Max(0, GetInt("cards", "flame_giant_upgrade_damage", DefaultFlameGiantUpgradeDamage));
    public static int FlameGiantUpgradeArmor => Math.Max(0, GetInt("cards", "flame_giant_upgrade_armor", DefaultFlameGiantUpgradeArmor));

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            string? dir = ModDirectory();
            if (dir == null) return;
            string path = Path.Combine(dir, "dragonflame_config.json");
            if (!File.Exists(path))
            {
                Log.Info("[DragonbornMod] dragonflame_config.json not found; using placeholder defaults.");
                return;
            }
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
                _root = doc.RootElement.Clone();
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] dragonflame_config.json invalid; using placeholder defaults: " + e.Message);
        }
    }

    private static string? ModDirectory()
    {
        try
        {
            string asm = Assembly.GetExecutingAssembly().Location;
            return string.IsNullOrEmpty(asm) ? null : Path.GetDirectoryName(asm);
        }
        catch
        {
            return null;
        }
    }

    private static int GetInt(string section, string key, int fallback)
    {
        EnsureLoaded();
        try
        {
            if (_root.HasValue && _root.Value.TryGetProperty(section, out var sec) && sec.ValueKind == JsonValueKind.Object &&
                sec.TryGetProperty(key, out var val) && val.ValueKind == JsonValueKind.Number && val.TryGetInt32(out int n))
                return n;
        }
        catch
        {
            // fall through to placeholder default
        }
        return fallback;
    }

    private static int NonNegative(string section, string key, int fallback) => Math.Max(0, GetInt(section, key, fallback));

    private static string GetString(string section, string key, string fallback)
    {
        EnsureLoaded();
        try
        {
            if (_root.HasValue && _root.Value.TryGetProperty(section, out var sec) && sec.ValueKind == JsonValueKind.Object &&
                sec.TryGetProperty(key, out var val) && val.ValueKind == JsonValueKind.String)
                return val.GetString() ?? fallback;
        }
        catch
        {
            // fall through to placeholder default
        }
        return fallback;
    }
}

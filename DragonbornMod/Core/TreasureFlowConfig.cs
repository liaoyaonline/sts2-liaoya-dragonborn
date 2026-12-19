using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using MegaCrit.Sts2.Core.Logging;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔财宝流卡牌占位配置读取器。
/// 读取 mod 目录下 treasure_flow_config.json；缺失或损坏时使用占位默认值并记录日志。
/// </summary>
public static class TreasureFlowConfig
{
    private static bool _loaded;
    private static JsonElement? _root;

    private const int DefaultTemperingCost = 1;
    private const int DefaultTemperingUpgradeCostReduction = 1;
    private const int DefaultClaimCost = 0;
    private const bool DefaultClaimUpgradeCard = true;
    private const int DefaultRecoveryCost = 1;
    private const int DefaultRecoveryCopies = 2;
    private const int DefaultRecoveryUpgradeCopies = 1;
    private const int DefaultBountyCost = 1;
    private const int DefaultBountyDrawCount = 1;
    private const int DefaultBountyUpgradedCopies = 2;
    private const int DefaultBountyUpgradeCostReduction = 1;
    private const int DefaultOfferingCost = 1;
    private const int DefaultOfferingStrength = 1;
    private const int DefaultOfferingDexterity = 1;
    private const int DefaultOfferingUpgradeStatBonus = 1;
    private const int DefaultResonanceCost = 2;
    private const int DefaultResonanceCardsPerTurn = 1;
    private const int DefaultResonancePowerStacks = 1;
    private const int DefaultResonanceUpgradeCostReduction = 1;

    public static int TemperingCost => NonNegative("tempering_cost", DefaultTemperingCost);
    public static int TemperingUpgradeCostReduction => Math.Max(0, GetInt("tempering_upgrade_cost_reduction", DefaultTemperingUpgradeCostReduction));
    public static int ClaimCost => NonNegative("claim_cost", DefaultClaimCost);
    public static bool ClaimUpgradeCard => GetBool("claim_upgrade_card", DefaultClaimUpgradeCard);
    public static int RecoveryCost => NonNegative("recovery_cost", DefaultRecoveryCost);
    public static int RecoveryCopies => Math.Max(1, GetInt("recovery_copies", DefaultRecoveryCopies));
    public static int RecoveryUpgradeCopies => Math.Max(0, GetInt("recovery_upgrade_copies", DefaultRecoveryUpgradeCopies));
    public static int BountyCost => NonNegative("bounty_cost", DefaultBountyCost);
    public static int BountyDrawCount => Math.Max(1, GetInt("bounty_draw_count", DefaultBountyDrawCount));
    public static int BountyUpgradedCopies => Math.Max(0, GetInt("bounty_upgraded_copies", DefaultBountyUpgradedCopies));
    public static int BountyUpgradeCostReduction => Math.Max(0, GetInt("bounty_upgrade_cost_reduction", DefaultBountyUpgradeCostReduction));
    public static int OfferingCost => NonNegative("offering_cost", DefaultOfferingCost);
    public static int OfferingStrength => Math.Max(0, GetInt("offering_strength", DefaultOfferingStrength));
    public static int OfferingDexterity => Math.Max(0, GetInt("offering_dexterity", DefaultOfferingDexterity));
    public static int OfferingUpgradeStatBonus => Math.Max(0, GetInt("offering_upgrade_stat_bonus", DefaultOfferingUpgradeStatBonus));
    public static int ResonanceCost => NonNegative("resonance_cost", DefaultResonanceCost);
    public static int ResonanceCardsPerTurn => Math.Max(1, GetInt("resonance_cards_per_turn", DefaultResonanceCardsPerTurn));
    public static int ResonancePowerStacks => Math.Max(1, GetInt("resonance_power_stacks", DefaultResonancePowerStacks));
    public static int ResonanceUpgradeCostReduction => Math.Max(0, GetInt("resonance_upgrade_cost_reduction", DefaultResonanceUpgradeCostReduction));
    public static int TreasureCardUpgradeBonus => Math.Max(0, GetInt("treasure_card_upgrade_bonus", 1));

    private static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            string asm = Assembly.GetExecutingAssembly().Location;
            string? dir = string.IsNullOrEmpty(asm) ? null : Path.GetDirectoryName(asm);
            if (dir == null) return;
            string path = Path.Combine(dir, "treasure_flow_config.json");
            if (!File.Exists(path))
            {
                Log.Info("[DragonbornMod] treasure_flow_config.json not found; using placeholder defaults.");
                return;
            }
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
                _root = doc.RootElement.Clone();
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] treasure_flow_config.json invalid; using placeholder defaults: " + e.Message);
        }
    }

    private static int GetInt(string key, int fallback)
    {
        EnsureLoaded();
        try
        {
            if (_root.HasValue && _root.Value.TryGetProperty("cards", out var cards) && cards.ValueKind == JsonValueKind.Object &&
                cards.TryGetProperty(key, out var val) && val.ValueKind == JsonValueKind.Number && val.TryGetInt32(out int n))
                return n;
        }
        catch
        {
            // fall through to placeholder default
        }
        return fallback;
    }

    private static int NonNegative(string key, int fallback) => Math.Max(0, GetInt(key, fallback));

    private static bool GetBool(string key, bool fallback)
    {
        EnsureLoaded();
        try
        {
            if (_root.HasValue && _root.Value.TryGetProperty("cards", out var cards) && cards.ValueKind == JsonValueKind.Object &&
                cards.TryGetProperty(key, out var val) && (val.ValueKind == JsonValueKind.True || val.ValueKind == JsonValueKind.False))
                return val.GetBoolean();
        }
        catch
        {
            // fall through to placeholder default
        }
        return fallback;
    }
}

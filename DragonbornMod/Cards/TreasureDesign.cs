using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace DragonbornMod.Cards;

/// <summary>一张财宝卡的重设计元数据。</summary>
public readonly record struct TreasureCardDesign(
    CardType Type,
    CardRarity Rarity,
    int Cost,
    TargetType Target,
    bool IsRedesign,
    bool GainsBlock,
    bool UsesBurn,
    bool UsesEnergy);

/// <summary>127 张财宝卡的类型、费用、稀有度、目标与重设计标记。</summary>
public static class TreasureDesign
{
    private static readonly Dictionary<string, TreasureCardDesign> Designs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AEONGLASS"] = new(CardType.Power, CardRarity.Rare, 2, TargetType.Self, true, false, false, false),
        ["ARCHITECT"] = new(CardType.Skill, CardRarity.Rare, 1, TargetType.Self, false, false, true, true),
        ["ASSASSIN_RUBY_RAIDER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["ATTACK_MOVE_MONSTER"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, true, false),
        ["AXEBOT"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["AXE_RUBY_RAIDER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, true, false, false),
        ["BATTLE_FRIEND_V1"] = new(CardType.Power, CardRarity.Common, 0, TargetType.Self, true, false, false, false),
        ["BATTLE_FRIEND_V2"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["BATTLE_FRIEND_V3"] = new(CardType.Power, CardRarity.Common, 2, TargetType.Self, true, false, false, false),
        ["BIG_DUMMY"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["BOWLBUG_EGG"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, false),
        ["BOWLBUG_NECTAR"] = new(CardType.Power, CardRarity.Common, 0, TargetType.Self, true, true, true, false),
        ["BOWLBUG_ROCK"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, false),
        ["BOWLBUG_SILK"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, false, true, false),
        ["BRUTE_RUBY_RAIDER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, true, false, false),
        ["BYGONE_EFFIGY"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["BYRDINE_MONSTER"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["BYRDONIS"] = new(CardType.Attack, CardRarity.Uncommon, 0, TargetType.AnyEnemy, true, true, false, false),
        ["BYRDONIS_NEST"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["BYRDPIP"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["CALCIFIED_CULTIST"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["CEREMONIAL_BEAST"] = new(CardType.Power, CardRarity.Rare, 2, TargetType.Self, true, false, false, false),
        ["CHOMPER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["COCOON"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["CORPSE_SLUG"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["CROSSBOW_RUBY_RAIDER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["CRUSHER"] = new(CardType.Attack, CardRarity.Rare, 1, TargetType.AnyEnemy, true, true, false, false),
        ["CUBEX_CONSTRUCT"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, false),
        ["DAMP_CULTIST"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, false, true),
        ["DECIMILLIPEDE_SEGMENT"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, true, false),
        ["DEPRECATED_MONSTER"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, true, false),
        ["DEVOTED_SCULPTOR"] = new(CardType.Power, CardRarity.Common, 2, TargetType.Self, true, false, false, false),
        ["ENTOMANCER"] = new(CardType.Power, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["EXOSKELETON"] = new(CardType.Power, CardRarity.Common, 2, TargetType.Self, true, false, false, false),
        ["EYE_WITH_TEETH"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, false, false, true),
        ["FABRICATOR"] = new(CardType.Skill, CardRarity.Common, 2, TargetType.Self, true, true, false, false),
        ["FAKE_MERCHANT_MONSTER"] = new(CardType.Skill, CardRarity.Common, 2, TargetType.Self, true, false, false, false),
        ["FAT_GREMLIN"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, false),
        ["FLAIL_KNIGHT"] = new(CardType.Attack, CardRarity.Uncommon, 1, TargetType.AnyEnemy, true, false, false, false),
        ["FLYCONID"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["FOGMOG"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["FOSSIL_STALKER"] = new(CardType.Power, CardRarity.Uncommon, 2, TargetType.Self, true, false, false, false),
        ["FROG_KNIGHT"] = new(CardType.Power, CardRarity.Uncommon, 2, TargetType.Self, true, false, false, false),
        ["FUZZY_WURM_CRAWLER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["GAS_BOMB"] = new(CardType.Attack, CardRarity.Uncommon, 0, TargetType.AllEnemies, true, false, true, false),
        ["GAZING_MOTH"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["GEM_EATER"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, false, false, false, true),
        ["GLOBE_HEAD"] = new(CardType.Power, CardRarity.Common, 2, TargetType.Self, true, false, false, false),
        ["GREMLIN_MERC"] = new(CardType.Attack, CardRarity.Common, 1, TargetType.AnyEnemy, true, false, false, false),
        ["GUARDBOT"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, false),
        ["HATCHLING"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["HAUNTED_SHIP"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["HUNTER_KILLER"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["INFESTED_PRISM"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, true),
        ["INKLET"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, false, false, false),
        ["KIN_FOLLOWER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["KIN_PRIEST"] = new(CardType.Power, CardRarity.Rare, 2, TargetType.Self, true, true, false, false),
        ["KNOWLEDGE_DEMON"] = new(CardType.Skill, CardRarity.Rare, 1, TargetType.Self, true, false, false, false),
        ["LAGAVULIN_MATRIARCH"] = new(CardType.Power, CardRarity.Rare, 2, TargetType.Self, true, false, false, false),
        ["LEAF_SLIME_M"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, true, false),
        ["LEAF_SLIME_S"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, false, false, false),
        ["LIVING_FOG"] = new(CardType.Power, CardRarity.Common, 2, TargetType.Self, true, false, false, false),
        ["LIVING_SHIELD"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, true, false, false),
        ["LOUSE_PROGENITOR"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, true, true, false),
        ["MAGI_KNIGHT"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["MAWLER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["MECHA_KNIGHT"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, true, false, false),
        ["MOCK_ATTACK_AND_SUMMON_MINION_MONSTER"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, true, false),
        ["MOCK_ATTACK_MONSTER"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, true, false),
        ["MYSTERIOUS_KNIGHT"] = new(CardType.Power, CardRarity.Uncommon, 2, TargetType.Self, true, false, false, false),
        ["MYTE"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, true, false),
        ["NIBBIT"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, true, false, false),
        ["NOISEBOT"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, false, false, false),
        ["OSTY"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, false, false),
        ["OVICOPTER"] = new(CardType.Power, CardRarity.Uncommon, 2, TargetType.Self, true, false, false, false),
        ["OWL_MAGISTRATE"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["PAELS_LEGION"] = new(CardType.Skill, CardRarity.Rare, 1, TargetType.Self, false, false, true, true),
        ["PARAFRIGHT"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["PHANTASMAL_GARDENER"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["PHROG_PARASITE"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["PUNCH_CONSTRUCT"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["QUEEN"] = new(CardType.Power, CardRarity.Rare, 3, TargetType.Self, true, false, false, false),
        ["ROCKET"] = new(CardType.Attack, CardRarity.Rare, 1, TargetType.AnyEnemy, true, true, false, false),
        ["SCROLL_OF_BITING"] = new(CardType.Attack, CardRarity.Common, 1, TargetType.AnyEnemy, true, true, false, false),
        ["SEAPUNK"] = new(CardType.Attack, CardRarity.Common, 1, TargetType.AnyEnemy, true, false, false, true),
        ["SEWER_CLAM"] = new(CardType.Power, CardRarity.Common, 3, TargetType.Self, true, false, false, false),
        ["SHRINKER_BEETLE"] = new(CardType.Skill, CardRarity.Uncommon, 2, TargetType.AnyEnemy, true, false, false, false),
        ["SKULKING_COLONY"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["SLIMED_BERSERKER"] = new(CardType.Attack, CardRarity.Common, 1, TargetType.AnyEnemy, true, false, false, false),
        ["SLITHERING_STRANGLER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, true, false, false),
        ["SLUDGE_SPINNER"] = new(CardType.Attack, CardRarity.Common, 1, TargetType.AnyEnemy, true, false, true, false),
        ["SLUMBERING_BEETLE"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, true, false, false),
        ["SNAPPING_JAXFRUIT"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, false, true, true),
        ["SNEAKY_GREMLIN"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["SOUL_FYSH"] = new(CardType.Power, CardRarity.Rare, 2, TargetType.Self, true, false, false, false),
        ["SOUL_NEXUS"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.AnyEnemy, true, false, false, false),
        ["SPECTRAL_KNIGHT"] = new(CardType.Skill, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["SPINY_TOAD"] = new(CardType.Power, CardRarity.Common, 1, TargetType.Self, true, false, true, false),
        ["STABBOT"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["TERROR_EEL"] = new(CardType.Skill, CardRarity.Uncommon, 0, TargetType.Self, true, false, false, false),
        ["TEST_SUBJECT"] = new(CardType.Power, CardRarity.Rare, 3, TargetType.Self, true, false, false, false),
        ["THE_ADVERSARY_MK_ONE"] = new(CardType.Attack, CardRarity.Rare, 0, TargetType.AnyEnemy, true, false, false, false),
        ["THE_ADVERSARY_MK_THREE"] = new(CardType.Attack, CardRarity.Rare, 1, TargetType.AnyEnemy, true, false, false, false),
        ["THE_ADVERSARY_MK_TWO"] = new(CardType.Attack, CardRarity.Rare, 1, TargetType.AnyEnemy, true, false, true, false),
        ["THE_ARM"] = new(CardType.Skill, CardRarity.Rare, 0, TargetType.Self, false, false, true, false),
        ["THE_BELL"] = new(CardType.Skill, CardRarity.Rare, 0, TargetType.Self, false, false, true, false),
        ["THE_DREAMER"] = new(CardType.Skill, CardRarity.Rare, 0, TargetType.Self, false, false, true, false),
        ["THE_FORGOTTEN"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.AnyEnemy, true, false, false, false),
        ["THE_INSATIABLE"] = new(CardType.Attack, CardRarity.Rare, 1, TargetType.AnyEnemy, true, false, false, true),
        ["THE_LOST"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.AnyEnemy, true, false, false, false),
        ["THE_OBSCURA"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["THIEVING_HOPPER"] = new(CardType.Power, CardRarity.Uncommon, 1, TargetType.Self, true, false, false, false),
        ["TOADPOLE"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, true, false, false),
        ["TORCH_HEAD_AMALGAM"] = new(CardType.Attack, CardRarity.Uncommon, 1, TargetType.AnyEnemy, true, false, true, false),
        ["TOUGH_EGG"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, false, false),
        ["TRACKER_RUBY_RAIDER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["TUNNELER"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["TURRET_OPERATOR"] = new(CardType.Attack, CardRarity.Uncommon, 0, TargetType.AnyEnemy, true, false, false, false),
        ["TWIG_SLIME_M"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, true, true, true, false),
        ["TWIG_SLIME_S"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, true, true, false),
        ["TWO_TAILED_RAT"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["VANTOM"] = new(CardType.Power, CardRarity.Rare, 2, TargetType.Self, true, false, false, false),
        ["VINE_SHAMBLER"] = new(CardType.Skill, CardRarity.Common, 1, TargetType.Self, true, false, false, false),
        ["WATERFALL_GIANT"] = new(CardType.Skill, CardRarity.Rare, 2, TargetType.Self, true, false, false, false),
        ["WRIGGLER"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
        ["WUPPY"] = new(CardType.Skill, CardRarity.Common, 0, TargetType.Self, false, false, true, false),
        ["ZAPBOT"] = new(CardType.Attack, CardRarity.Common, 0, TargetType.AnyEnemy, true, false, false, false),
    };


    /// <summary>升级由卡牌效果自行处理的财宝卡（升级不减费，数值写在 PlayRedesignedAsync 里）。</summary>
    private static readonly HashSet<string> SelfUpgradeEntries = new(StringComparer.OrdinalIgnoreCase)
    {
        "AXEBOT", "BATTLE_FRIEND_V1", "BATTLE_FRIEND_V2", "BATTLE_FRIEND_V3", "CORPSE_SLUG", "CUBEX_CONSTRUCT", "DAMP_CULTIST", "ENTOMANCER", "EYE_WITH_TEETH", "FABRICATOR", "FAKE_MERCHANT_MONSTER", "FLYCONID", "FOGMOG", "FOSSIL_STALKER", "FROG_KNIGHT", "GLOBE_HEAD", "GREMLIN_MERC", "INKLET", "KIN_PRIEST", "KNOWLEDGE_DEMON", "LAGAVULIN_MATRIARCH", "LEAF_SLIME_M", "LOUSE_PROGENITOR", "MECHA_KNIGHT", "MYSTERIOUS_KNIGHT", "MYTE", "OWL_MAGISTRATE", "PARAFRIGHT", "PHANTASMAL_GARDENER", "PHROG_PARASITE", "SEWER_CLAM", "SKULKING_COLONY", "SOUL_FYSH", "SPINY_TOAD", "THE_FORGOTTEN", "THE_LOST", "THE_OBSCURA", "TOUGH_EGG", "TUNNELER", "VANTOM", "WATERFALL_GIANT", "WRIGGLER"
    };

    public static bool HasSelfUpgrade(string entry)
    {
        string key = entry.StartsWith("TREASURE_", StringComparison.OrdinalIgnoreCase)
            ? entry.Substring("TREASURE_".Length)
            : entry;
        return SelfUpgradeEntries.Contains(key);
    }

    public static TreasureCardDesign For(string entry)
    {
        string key = entry.StartsWith("TREASURE_", StringComparison.OrdinalIgnoreCase)
            ? entry.Substring("TREASURE_".Length)
            : entry;
        return Designs[key];
    }

    public static bool TryFor(string entry, out TreasureCardDesign design)
    {
        string key = entry.StartsWith("TREASURE_", StringComparison.OrdinalIgnoreCase)
            ? entry.Substring("TREASURE_".Length)
            : entry;
        return Designs.TryGetValue(key, out design);
    }
}

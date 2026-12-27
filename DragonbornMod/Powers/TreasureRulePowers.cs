using MegaCrit.Sts2.Core.Entities.Powers;

namespace DragonbornMod.Powers;

/// <summary>财宝能力牌持续规则的可见 Buff 标记；具体结算由 TreasureCombatPower 统一处理。</summary>
public abstract class TreasureMarkerPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => 0;
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_AEON_TIDE_POWER")]
public sealed class TreasureAeonTidePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_AXEBOT_REBOOT_POWER")]
public sealed class TreasureAxebotRebootPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_BOWLBUG_NECTAR_POWER")]
public sealed class TreasureBowlbugNectarPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_BYGONE_EFFIGY_POWER")]
public sealed class TreasureBygoneEffigyPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_CALCIFIED_RITUAL_POWER")]
public sealed class TreasureCalcifiedRitualPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_CUBEX_CADENCE_POWER")]
public sealed class TreasureCubexCadencePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_DAMP_RITE_POWER")]
public sealed class TreasureDampRitePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_DEVOTED_RITUAL_POWER")]
public sealed class TreasureDevotedRitualPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_ENTOMANCER_HIVE_POWER")]
public sealed class TreasureEntomancerHivePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_EXOSKELETON_SAVE_POWER")]
public sealed class TreasureExoskeletonSavePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_FABRICATOR_FLOW_POWER")]
public sealed class TreasureFabricatorFlowPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_KIN_PRIEST_PRAYER_POWER")]
public sealed class TreasureKinPriestPrayerPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_LAGAVULIN_BULWARK_POWER")]
public sealed class TreasureLagavulinBulwarkPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_LIVING_FOG_MIASMA_POWER")]
public sealed class TreasureLivingFogMiasmaPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_MAGI_SHIELD_POWER")]
public sealed class TreasureMagiShieldPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_MECHA_KNIGHT_FORGE_POWER")]
public sealed class TreasureMechaKnightForgePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_MYSTERIOUS_OATH_POWER")]
public sealed class TreasureMysteriousOathPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_PARAFRIGHT_ILLUSION_POWER")]
public sealed class TreasureParafrightIllusionPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_QUEEN_MAJESTY_POWER")]
public sealed class TreasureQueenMajestyPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_SPINY_TOAD_THORNS_POWER")]
public sealed class TreasureSpinyToadThornsPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_TEST_SUBJECT_REVIVE_POWER")]
public sealed class TreasureTestSubjectRevivePower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_THE_OBSCURA_STEP_POWER")]
public sealed class TreasureTheObscuraStepPower : TreasureMarkerPower { }
[BaseLib.Utils.Attributes.CustomID("TREASURE_WATERFALL_STEAM_POWER")]
public sealed class TreasureWaterfallSteamPower : TreasureMarkerPower { }

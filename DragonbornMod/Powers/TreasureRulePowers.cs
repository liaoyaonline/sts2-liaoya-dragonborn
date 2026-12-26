using MegaCrit.Sts2.Core.Entities.Powers;

namespace DragonbornMod.Powers;

/// <summary>财宝能力牌持续规则的可见 Buff 标记；具体结算由 TreasureCombatPower 统一处理。</summary>
public abstract class TreasureMarkerPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override int DisplayAmount => 0;
}

public sealed class TreasureAeonTidePower : TreasureMarkerPower { }
public sealed class TreasureAxebotRebootPower : TreasureMarkerPower { }
public sealed class TreasureBowlbugNectarPower : TreasureMarkerPower { }
public sealed class TreasureBygoneEffigyPower : TreasureMarkerPower { }
public sealed class TreasureCalcifiedRitualPower : TreasureMarkerPower { }
public sealed class TreasureCubexCadencePower : TreasureMarkerPower { }
public sealed class TreasureDampRitePower : TreasureMarkerPower { }
public sealed class TreasureDevotedRitualPower : TreasureMarkerPower { }
public sealed class TreasureEntomancerHivePower : TreasureMarkerPower { }
public sealed class TreasureExoskeletonSavePower : TreasureMarkerPower { }
public sealed class TreasureFabricatorFlowPower : TreasureMarkerPower { }
public sealed class TreasureKinPriestPrayerPower : TreasureMarkerPower { }
public sealed class TreasureLagavulinBulwarkPower : TreasureMarkerPower { }
public sealed class TreasureLivingFogMiasmaPower : TreasureMarkerPower { }
public sealed class TreasureMagiShieldPower : TreasureMarkerPower { }
public sealed class TreasureMechaKnightForgePower : TreasureMarkerPower { }
public sealed class TreasureMysteriousOathPower : TreasureMarkerPower { }
public sealed class TreasureParafrightIllusionPower : TreasureMarkerPower { }
public sealed class TreasureQueenMajestyPower : TreasureMarkerPower { }
public sealed class TreasureSpinyToadThornsPower : TreasureMarkerPower { }
public sealed class TreasureTestSubjectRevivePower : TreasureMarkerPower { }
public sealed class TreasureTheObscuraStepPower : TreasureMarkerPower { }
public sealed class TreasureWaterfallSteamPower : TreasureMarkerPower { }

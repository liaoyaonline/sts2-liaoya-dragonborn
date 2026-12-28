using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Relics;

/// <summary>风羽披风：回合开始恢复飞行后，额外获得1层飞行（在 DragonbornRules.RestoreFlightForTurnAsync 中结算）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_WIND_FEATHER_CLOAK")]
public sealed class DragonbornWindFeatherCloak : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonFlightPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipFlight };
}

/// <summary>寻宝护符（原驯服项圈）：购买财宝卡的费用 -1（逻辑在 DragonbornTreasure.GetPurchaseCost）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TAMING_COLLAR")]
public sealed class DragonbornTamingCollar : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("Discount", 1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };
}

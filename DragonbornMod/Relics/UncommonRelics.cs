using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using DragonbornMod.Core;

namespace DragonbornMod.Relics;

/// <summary>风羽披风：回合开始恢复飞行后，额外获得1层飞行（在 DragonbornRules.RestoreFlightForTurnAsync 中结算）。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_WIND_FEATHER_CLOAK")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
public sealed class DragonbornWindFeatherCloak : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}

/// <summary>寻宝护符（原驯服项圈）：购买财宝卡的费用 -1（逻辑在 DragonbornTreasure.GetPurchaseCost）。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TAMING_COLLAR")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
public sealed class DragonbornTamingCollar : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}

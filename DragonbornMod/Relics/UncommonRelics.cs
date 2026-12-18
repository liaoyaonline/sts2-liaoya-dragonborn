using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using DragonbornMod.Core;

namespace DragonbornMod.Relics;

/// <summary>风羽披风：回合开始恢复飞行后，额外获得1层飞行（在 DragonbornRules.RestoreFlightForTurnAsync 中结算）。</summary>
public sealed class DragonbornWindFeatherCloak : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}

/// <summary>寻宝护符（原驯服项圈）：购买财宝卡的费用 -1（逻辑在 DragonbornTreasure.GetPurchaseCost）。</summary>
public sealed class DragonbornTamingCollar : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
}

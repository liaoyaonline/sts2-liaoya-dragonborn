using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using DragonbornMod.Cards;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Relics;

/// <summary>龙血护符（初始）：战斗开始获得1点龙能；每回合首次打出带标签的牌时额外获得1点龙能。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLOOD_AMULET")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
public sealed class DragonbornBloodAmulet : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    private bool _triggeredThisTurn;

    public override async Task BeforeCombatStart()
    {
        _triggeredThisTurn = false;
        await TreasureCombatPower.EnsureAsync(DragonbornRules.Ctx(), base.Owner.Creature);
        Flash();
        await DragonbornRules.GainEnergyAsync(base.Owner.Creature, 1, base.Owner.Creature);
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == base.Owner) _triggeredThisTurn = false;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_triggeredThisTurn || cardPlay.Player != base.Owner) return;
        if (cardPlay.Card is not DragonCard dc || dc.Labels == DragonLabel.None) return;
        _triggeredThisTurn = true;
        Flash();
        await DragonbornRules.GainEnergyAsync(base.Owner.Creature, 1, base.Owner.Creature, cardPlay.Card);
    }
}

/// <summary>远古龙魂（初始升级版）：战斗开始获得2点龙能；每回合前两张带标签的牌各额外 +1；变身阈值 -2。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_ANCIENT_DRAGON_SOUL")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
public sealed class DragonbornAncientDragonSoul : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;
    private int _triggeredThisTurn;

    public override async Task BeforeCombatStart()
    {
        _triggeredThisTurn = 0;
        await TreasureCombatPower.EnsureAsync(DragonbornRules.Ctx(), base.Owner.Creature);
        Flash();
        await DragonbornRules.GainEnergyAsync(base.Owner.Creature, 2, base.Owner.Creature);
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == base.Owner) _triggeredThisTurn = 0;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_triggeredThisTurn >= 2 || cardPlay.Player != base.Owner) return;
        if (cardPlay.Card is not DragonCard dc || dc.Labels == DragonLabel.None) return;
        _triggeredThisTurn++;
        Flash();
        await DragonbornRules.GainEnergyAsync(base.Owner.Creature, 1, base.Owner.Creature, cardPlay.Card);
    }
}

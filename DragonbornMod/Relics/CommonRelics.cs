using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using DragonbornMod.Core;

namespace DragonbornMod.Relics;

/// <summary>炭火匣：对原本没有灼烧的敌人施加灼烧时，额外施加1层（逻辑在 DragonbornRules.ApplyBurnAsync）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_BOX")]
public sealed class DragonbornEmberBox : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
}

/// <summary>不熄的炭盆：每回合结束时对所有敌人施加1层灼烧。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EVERBURNING_BRAZIER")]
public sealed class DragonbornEverburningBrazier : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        var me = base.Owner.Creature;
        var state = me.CombatState;
        if (state == null) return;
        bool any = false;
        foreach (var enemy in state.HittableEnemies)
        {
            if (!enemy.IsAlive) continue;
            any = true;
            await DragonbornRules.ApplyBurnAsync(enemy, 1, me, fromTaggedCard: false);
        }
        if (any) Flash();
    }
}

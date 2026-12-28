using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Relics;

/// <summary>炭火匣：对原本没有灼烧的敌人施加灼烧时，额外施加1层（逻辑在 DragonbornRules.ApplyBurnAsync）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_BOX")]
public sealed class DragonbornEmberBox : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };
}

/// <summary>不熄的炭盆：每回合结束时对所有敌人施加1层灼烧。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EVERBURNING_BRAZIER")]
public sealed class DragonbornEverburningBrazier : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        var me = base.Owner.Creature;
        var state = me.CombatState;
        if (state == null) return;
        int layers = DynamicVars["DragonBurnPower"].IntValue;
        bool any = false;
        foreach (var enemy in state.HittableEnemies)
        {
            if (!enemy.IsAlive) continue;
            any = true;
            await DragonbornRules.ApplyBurnAsync(enemy, layers, me, fromTaggedCard: false);
        }
        if (any) Flash();
    }
}

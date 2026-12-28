using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using DragonbornMod.Core;
using DragonbornMod.Cards;
using DragonbornMod.Powers;

namespace DragonbornMod.Relics;

/// <summary>苍穹之翼：你的基础飞行层数额外+1（在 DragonbornRules.GetBaseFlight 中结算）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SKY_WING")]
public sealed class DragonbornSkyWing : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonFlightPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipFlight };
}

/// <summary>红龙之心：变身阈值各降低2点（逻辑在 DragonbornRules.GetStage1Threshold/GetStage2Threshold）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_RED_DRAGON_HEART")]
public sealed class DragonbornRedDragonHeart : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("ThresholdReduce", 2m) };
}

/// <summary>战利品王座：战斗胜利时额外获得 1 点财宝能量（逻辑在 DragonbornTreasure.SettleCombat）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SPOILS_THRONE")]
public sealed class DragonbornSpoilsThrone : DragonRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("BonusEnergy", 1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };
}

/// <summary>不灭余火：每场战斗一次，进入红龙形态时对所有敌人施加4层灼烧并立即触发一次。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_IMMORTAL_EMBER")]
public sealed class DragonbornImmortalEmber : DragonRelic, IRelicTransformListener
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    private bool _used;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(4m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public override Task BeforeCombatStart()
    {
        _used = false;
        return Task.CompletedTask;
    }

    public async Task OnTransformAsync(PlayerChoiceContext ctx, int newStage)
    {
        if (_used || newStage < 2) return;
        _used = true;
        var me = base.Owner.Creature;
        var state = me.CombatState;
        if (state == null) return;
        Flash();
        int layers = DynamicVars["DragonBurnPower"].IntValue;
        var enemies = state.HittableEnemies.ToList();
        foreach (var e in enemies)
            await DragonbornRules.ApplyBurnAsync(e, layers, me, fromTaggedCard: false);
        foreach (var e in enemies)
        {
            if (e.IsAlive) await DragonbornRules.TriggerBurnOnceAsync(e);
        }
    }
}

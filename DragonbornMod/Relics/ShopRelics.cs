using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Relics;

/// <summary>炼金龙血瓶（商店）：战斗开始获得3点龙能；每场战斗首次变身时抽2张牌。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_ALCHEMIST_BLOOD_VIAL")]
public sealed class DragonbornAlchemistBloodVial : DragonRelic, IRelicTransformListener
{
    public override RelicRarity Rarity => RelicRarity.Shop;
    private bool _drawn;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonEnergyPower>(3m),
        new CardsVar(2)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

    public override async Task BeforeCombatStart()
    {
        _drawn = false;
        Flash();
        await DragonbornRules.GainEnergyAsync(base.Owner.Creature, DynamicVars["DragonEnergyPower"].IntValue, base.Owner.Creature);
    }

    public async Task OnTransformAsync(PlayerChoiceContext ctx, int newStage)
    {
        if (_drawn) return;
        _drawn = true;
        Flash();
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.IntValue, base.Owner);
    }
}

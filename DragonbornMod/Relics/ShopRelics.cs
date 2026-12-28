using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using DragonbornMod.Core;

namespace DragonbornMod.Relics;

/// <summary>炼金龙血瓶（商店）：战斗开始获得3点龙能；每场战斗首次变身时抽2张牌。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_ALCHEMIST_BLOOD_VIAL")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornRelicPool))]
public sealed class DragonbornAlchemistBloodVial : DragonRelic, IRelicTransformListener
{
    public override RelicRarity Rarity => RelicRarity.Shop;
    private bool _drawn;

    public override async Task BeforeCombatStart()
    {
        _drawn = false;
        Flash();
        await DragonbornRules.GainEnergyAsync(base.Owner.Creature, 3, base.Owner.Creature);
    }

    public async Task OnTransformAsync(PlayerChoiceContext ctx, int newStage)
    {
        if (_drawn) return;
        _drawn = true;
        Flash();
        await CardPileCmd.Draw(ctx, 2, base.Owner);
    }
}

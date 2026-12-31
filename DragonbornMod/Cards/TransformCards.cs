using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>逆鳞：1费 8（10）伤；未变身为红龙时获得2点龙裔能量，已变身为红龙时改为下回合获得1点能量。[蓄能]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_REVERSE_SCALE")]
public sealed class DragonbornReverseScale : DragonCard
{
    public override string ArtFile => "claw";
    public override DragonLabel Labels => DragonLabel.Charge;
    public override string PlaceholderArt => "ashen_strike";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(8m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipEnergy });
    public DragonbornReverseScale() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        if (IsRedDragonForm)
            await GrantNextTurnEnergyAsync(1);
        else
            await AddDragonEnergyAsync(2);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}
/// <summary>蜕鳞：2费 获得5（7）点龙裔能量，抽2张牌；若已变身，费用降为1费（显示与实际支付均为 1 费）。[蓄能]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MOLTING")]
public sealed class DragonbornMolting : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Charge;
    public override string PlaceholderArt => "breakthrough";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonEnergyPower>(5m),
        new CardsVar(2)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipEnergy });
    public DragonbornMolting() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    // 已变身（红龙魔或红龙）时，费用直接降为 1 费（显示与实际支付都按 1 费）。
    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (!ReferenceEquals(card, this)) return false;
        if (!IsTransformed) return false;
        if (originalCost <= 1m) return false;
        modifiedCost = 1m;
        return true;
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AddDragonEnergyAsync(base.DynamicVars["DragonEnergyPower"].IntValue);
        await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner);
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonEnergyPower"].UpgradeValueBy(2m);
}

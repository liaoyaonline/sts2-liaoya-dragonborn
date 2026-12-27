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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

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

/// <summary>龙血觉醒：1费 能力；每回合首次打出带灼烧词条（灼烧/龙炎构筑标签）的牌时，额外获得 1（2）点龙裔能量。[变身][蓄能]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLOOD_AWAKENING")]
public sealed class DragonbornBloodAwakening : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Transform | DragonLabel.Charge;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<BloodAwakeningPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

    public DragonbornBloodAwakening() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BloodAwakeningPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BloodAwakeningPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["BloodAwakeningPower"].UpgradeValueBy(1m);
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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

    public DragonbornMolting() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    // 已变身（半人半龙或红龙）时，费用直接降为 1 费（显示与实际支付都按 1 费）。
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

/// <summary>龙血契约：2（1）费 能力；变身时抽2张牌并获得1点能量；变身阈值降低2点。[变身]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLOOD_PACT")]
public sealed class DragonbornBloodPact : DragonCard
{
    public override string ArtFile => "pact";
    public override DragonLabel Labels => DragonLabel.Transform;
    public override string PlaceholderArt => "burning_pact";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<BloodPactPower>(1m) };

    public DragonbornBloodPact() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BloodPactPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BloodPactPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>龙之愤怒：1费 消耗一张卡牌，获得1点力量与1点敏捷；若已变身，额外获得1点力量与1点敏捷。升级：基础改为2点。消耗。[蓄能][变身]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_WRATH")]
public sealed class DragonbornDragonWrath : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Charge | DragonLabel.Transform;
    public override string PlaceholderArt => "blood_wall";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<StrengthPower>(1m),
        new PowerVar<DexterityPower>(1m)
    };

    public DragonbornDragonWrath() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var selected = (await CardSelectCmd.FromHand(
            prefs: new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1),
            context: choiceContext,
            player: base.Owner,
            filter: null,
            source: this)).FirstOrDefault();
        if (selected != null)
            await CardCmd.Exhaust(choiceContext, selected);

        var me = base.Owner.Creature;
        int str = base.DynamicVars["StrengthPower"].IntValue + (IsTransformed ? 1 : 0);
        int dex = base.DynamicVars["DexterityPower"].IntValue + (IsTransformed ? 1 : 0);
        await PowerCmd.Apply<StrengthPower>(choiceContext, me, str, me, this);
        await PowerCmd.Apply<DexterityPower>(choiceContext, me, dex, me, this);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["StrengthPower"].UpgradeValueBy(1m);
        base.DynamicVars["DexterityPower"].UpgradeValueBy(1m);
    }
}

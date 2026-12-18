using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>血脉沸腾：1费 获得4（5）点龙裔能量。消耗。[蓄能][变身]</summary>
public sealed class DragonbornBloodBoil : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Charge | DragonLabel.Transform;
    public override string PlaceholderArt => "blood_wall";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonEnergyPower>(4m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

    public DragonbornBloodBoil() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AddDragonEnergyAsync(base.DynamicVars["DragonEnergyPower"].IntValue);
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonEnergyPower"].UpgradeValueBy(1m);
}

/// <summary>逆鳞：1费 8（10）伤；若已变身，获得2点龙裔能量。[蓄能]</summary>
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
        if (DragonbornRules.GetStage(base.Owner.Creature) >= 1)
            await AddDragonEnergyAsync(2);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>龙血觉醒：1费 能力；每回合首次打出带标签的牌时额外获得 1（2）点龙裔能量。[变身][蓄能]</summary>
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

/// <summary>蜕鳞：2费 获得5（7）点龙裔能量，抽2张牌；若已变身，额外获得2点龙裔能量。[蓄能]</summary>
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

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int gain = base.DynamicVars["DragonEnergyPower"].IntValue;
        if (DragonbornRules.GetStage(base.Owner.Creature) >= 1) gain += 2;
        await AddDragonEnergyAsync(gain);
        await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner);
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonEnergyPower"].UpgradeValueBy(2m);
}

/// <summary>龙血契约：2（1）费 能力；变身时抽2张牌并获得1点能量；变身阈值降低2点。[变身]</summary>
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

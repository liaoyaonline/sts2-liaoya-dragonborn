using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>红龙之息：2费 16（20）伤，施加5层灼烧。仅红龙形态可打出。保留。[红龙血脉][龙焰][灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_RED_DRAGON_BREATH")]
public sealed class DragonbornRedDragonBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.DragonFlame | DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(16m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(5m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornRedDragonBreath() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { }

    protected override bool IsPlayable => IsRedDragonForm;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(4m);
}

/// <summary>苍穹俯冲：1费 变身后（半人半龙或红龙）且拥有飞行层数时可打出；消耗1层飞行，造成14（17）伤，抽1张牌。保留。[红龙血脉][飞行]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SKY_DIVE")]
public sealed class DragonbornSkyDive : DragonCard
{
    public override string ArtFile => "wings";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.Flight;
    public override string PlaceholderArt => "ashen_strike";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(14m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipFlight };

    public DragonbornSkyDive() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override bool IsPlayable => IsTransformed
        && base.Owner?.Creature is MegaCrit.Sts2.Core.Entities.Creatures.Creature c
        && c.HasPower<DragonFlightPower>() && DragonbornRules.GetFlight(c) > 0;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var me = base.Owner.Creature;
        var flight = me.GetPower<DragonFlightPower>();
        if (flight != null) await PowerCmd.Decrement(flight);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await CardPileCmd.Draw(choiceContext, 1, base.Owner);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(3m);
}

/// <summary>龙翼风暴：1费 变身后（半人半龙或红龙）可打出；对所有敌人造成3（4）点伤害，每有1层飞行额外造成2点。保留。[红龙血脉][飞行]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_WING_STORM")]
public sealed class DragonbornWingStorm : DragonCard
{
    public override string ArtFile => "wings";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.Flight;
    public override string PlaceholderArt => "cascade";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(3m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipFlight };

    public DragonbornWingStorm() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { }

    protected override bool IsPlayable => IsTransformed;

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        int flight = DragonbornRules.GetFlight(base.Owner.Creature);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue + flight * 2).FromCard(this, cardPlay)
            .TargetingAllOpponents(base.CombatState!).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(1m);
}

/// <summary>红龙宝库：2（1）费 能力；每当你从财宝堆获得财宝卡时，额外随机获得1张财宝堆中财宝卡。保留。[红龙血脉][财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_LEGION_OVERLORD")]
public sealed class DragonbornLegionOverlord : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.Treasure;
    public override string PlaceholderArt => "demon_form";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<LegionOverlordPower>(1m) };

    public DragonbornLegionOverlord() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<LegionOverlordPower>(choiceContext, base.Owner.Creature, base.DynamicVars["LegionOverlordPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

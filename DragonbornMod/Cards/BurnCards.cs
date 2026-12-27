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

/// <summary>引燃：0费 施加2（3）层灼烧。消耗。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_IGNITE")]
public sealed class DragonbornIgnite : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "blaze";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(2m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornIgnite() : base(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonBurnPower"].UpgradeValueBy(1m);
}

/// <summary>烈焰吐息：2费 12（15）伤，施加4层灼烧。[龙焰][灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_BREATH")]
public sealed class DragonbornFlameBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.DragonFlame | DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(12m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(4m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornFlameBreath() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(3m);
}

/// <summary>火势蔓延：1（0）费 将目标灼烧层数的一半（向下取整，无上限）施加给其他所有敌人。[灼烧][龙焰]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SPREAD_FIRE")]
public sealed class DragonbornSpreadFire : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn | DragonLabel.DragonFlame;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornSpreadFire() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DragonbornRules.SpreadBurnAsync(cardPlay.Target, base.Owner.Creature, this);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>余烬重燃：1（0）费 立即触发一次目标的灼烧（不衰减）。[灼烧][龙焰]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_REKINDLE")]
public sealed class DragonbornEmberRekindle : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn | DragonLabel.DragonFlame;
    public override string PlaceholderArt => "battle_trance";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornEmberRekindle() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DragonbornRules.TriggerBurnOnceAsync(cardPlay.Target);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>燃尽之息：2费 对所有敌人施加4（6）层灼烧，并立即触发一次（随后正常结算）。[灼烧][龙焰]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BURN_OUT_BREATH")]
public sealed class DragonbornBurnOutBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.Burn | DragonLabel.DragonFlame;
    public override string PlaceholderArt => "dismantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(4m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornBurnOutBreath() : base(2, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        int layers = base.DynamicVars["DragonBurnPower"].IntValue;
        var enemies = base.CombatState!.HittableEnemies.ToList();
        foreach (var e in enemies)
            await DragonbornRules.ApplyBurnAsync(e, layers, me, fromTaggedCard: false, this);
        foreach (var e in enemies)
        {
            if (e.IsAlive) await DragonbornRules.TriggerBurnOnceAsync(e);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonBurnPower"].UpgradeValueBy(2m);
}

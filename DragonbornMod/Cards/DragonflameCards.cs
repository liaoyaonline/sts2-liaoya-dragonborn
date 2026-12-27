using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>龙息专精·焚烧：能力牌，2（1）费；敌方所有的灼烧层数每回合 +1。 [龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MASTERY_SCORCH")]
public sealed class DragonbornMasteryScorch : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "blaze";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<BurnOvergrowthPower>(1m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornMasteryScorch() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurnOvergrowthPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnOvergrowthPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>龙息专精·爆裂：能力牌，2（1）费；敌方受到的灼烧效果在回合开始和回合结束时各结算一次伤害。 [龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MASTERY_BURST")]
public sealed class DragonbornMasteryBurst : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "blaze";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<BurnBurstMasteryPower>(1m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornMasteryBurst() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurnBurstMasteryPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnBurstMasteryPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>龙息专精·穿透：能力牌，2费；当增加敌方前方怪物的灼烧层数时，该怪物后方的敌人额外获得 1（2）层灼烧。 [龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MASTERY_PIERCE")]
public sealed class DragonbornMasteryPierce : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<BurnPierceMasteryPower>(1m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornMasteryPierce() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurnPierceMasteryPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnPierceMasteryPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["BurnPierceMasteryPower"].UpgradeValueBy(1m);
}

/// <summary>龙鳞：技能牌。获得配置点护盾，持续配置回合或直到被打破。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_SCALE")]
public sealed class DragonbornDragonScale : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "barricade";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new BlockVar(DragonflameConfig.DragonScaleBlock, ValueProp.Move),
        new DynamicVar("Duration", DragonflameConfig.DragonScaleDuration)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonScale };

    public DragonbornDragonScale() : base(DragonflameConfig.DragonScaleCost, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DragonflameRules.ApplyPersistentShieldAsync(
            base.Owner.Creature,
            base.DynamicVars.Block.IntValue,
            base.DynamicVars["Duration"].IntValue,
            this,
            cardPlay);
    }

    protected override void OnUpgrade()
        => base.DynamicVars.Block.UpgradeValueBy(DragonflameConfig.DragonScaleUpgradeBlock);
}

/// <summary>龙巢：能力牌。每回合开始时对所有敌人施加配置层数灼烧，持续本场战斗。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_NEST")]
public sealed class DragonbornDragonNest : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonNestPower>(DragonflameConfig.DragonNestStacks)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornDragonNest() : base(DragonflameConfig.DragonNestCost, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DragonNestPower>(
            choiceContext,
            base.Owner.Creature,
            base.DynamicVars["DragonNestPower"].IntValue,
            base.Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["DragonNestPower"].UpgradeValueBy(DragonflameConfig.DragonNestUpgradeStacks);
}

/// <summary>火之君王：能力牌。所有具有灼烧词条（Burn 构筑标签）的卡牌费用 -1（配置值），最低 0；本场战斗可叠加。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FIRE_MONARCH")]
public sealed class DragonbornFireMonarch : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<FireMonarchPower>(DragonflameConfig.FireMonarchDiscount)
    };

    public DragonbornFireMonarch() : base(DragonflameConfig.FireMonarchCost, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FireMonarchPower>(
            choiceContext,
            base.Owner.Creature,
            base.DynamicVars["FireMonarchPower"].IntValue,
            base.Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-DragonflameConfig.FireMonarchUpgradeCostReduction);
}

/// <summary>成神仪式：能力牌。消耗财宝堆全部财宝卡（不影响藏宝库），按当前形态自动生效对应效果，持续本场战斗。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_ASCENSION_RITUAL")]
public sealed class DragonbornAscensionRitual : DragonCard
{
    public override string ArtFile => "pact";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("Stage0Energy", DragonflameConfig.AscensionStage0Energy),
        new DynamicVar("Stage1Str", DragonflameConfig.AscensionStage1Str),
        new DynamicVar("Stage1Dex", DragonflameConfig.AscensionStage1Dex),
        new DynamicVar("Stage1Discount", DragonflameConfig.AscensionStage1Discount),
        new DynamicVar("Stage1Draw", DragonflameConfig.AscensionStage1Draw),
        new DynamicVar("Stage2Str", DragonflameConfig.AscensionStage2Str),
        new DynamicVar("Stage2Dex", DragonflameConfig.AscensionStage2Dex),
        new DynamicVar("Stage2Cards", DragonflameConfig.AscensionStage2Cards)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipRitual };

    public DragonbornAscensionRitual() : base(DragonflameConfig.AscensionRitualCost, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 只清空本场战斗的财宝堆，不触碰龙裔藏宝库。
        DragonbornTreasure.For(base.Owner).ClearHeap();

        var me = base.Owner.Creature;
        int stage = DragonbornRules.GetStage(me);
        if (stage <= 0)
        {
            await PowerCmd.Apply<AscensionRiteStageZeroPower>(
                choiceContext, me, base.DynamicVars["Stage0Energy"].IntValue, me, this);
        }
        else if (stage == 1)
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, me, base.DynamicVars["Stage1Str"].IntValue, me, this);
            await PowerCmd.Apply<DexterityPower>(choiceContext, me, base.DynamicVars["Stage1Dex"].IntValue, me, this);
            await PowerCmd.Apply<AscensionRiteStageOnePower>(choiceContext, me, DragonflameConfig.AscensionStage1Layers, me, this);
        }
        else
        {
            await PowerCmd.Apply<StrengthPower>(choiceContext, me, base.DynamicVars["Stage2Str"].IntValue, me, this);
            await PowerCmd.Apply<DexterityPower>(choiceContext, me, base.DynamicVars["Stage2Dex"].IntValue, me, this);
            await PowerCmd.Apply<AscensionRiteStageTwoPower>(choiceContext, me, DragonflameConfig.AscensionStage2Layers, me, this);
            await DragonflameRules.GenerateRandomDragonblazeCardsAsync(
                me, base.DynamicVars["Stage2Cards"].IntValue, this);
        }
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-DragonflameConfig.AscensionUpgradeCostReduction);
}

/// <summary>火蛇：攻击牌。攻击配置次数；若目标带有焚烧（身上带焚烧属性，或拥有龙息专精·焚烧），则改为配置的高次数攻击。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FIRE_SNAKE")]
public sealed class DragonbornFireSnake : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "anger";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(DragonflameConfig.FireSnakeDamage, ValueProp.Move),
        new DynamicVar("Hits", DragonflameConfig.FireSnakeHitsNormal),
        new DynamicVar("ScorchHits", DragonflameConfig.FireSnakeHitsScorch)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn, TipScorch };

    public DragonbornFireSnake() : base(DragonflameConfig.FireSnakeCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool scorching = DragonbornRules.HasScorchEnhancement(cardPlay.Target, base.Owner.Creature);
        int hits = scorching
            ? Math.Max(1, DragonflameConfig.FireSnakeHitsScorch)
            : Math.Max(1, DragonflameConfig.FireSnakeHitsNormal);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
            .WithHitCount(hits)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target, hits);
    }

    protected override void OnUpgrade()
        => base.DynamicVars.Damage.UpgradeValueBy(DragonflameConfig.FireSnakeUpgradeDamage);
}

/// <summary>
/// 火焰巨人：攻击牌。攻击敌方 1 次，并给予龙裔配置点格挡，持续配置回合或直到被打破。（机制保持现状，仅文案按设计使用“格挡”）[龙炎]
/// </summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_GIANT")]
public sealed class DragonbornFlameGiant : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "conflagration";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(DragonflameConfig.FlameGiantDamage, ValueProp.Move),
        new BlockVar(DragonflameConfig.FlameGiantArmor, ValueProp.Move),
        new DynamicVar("Duration", DragonflameConfig.FlameGiantArmorDuration)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipDragonScale };

    public DragonbornFlameGiant() : base(DragonflameConfig.FlameGiantCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        await DragonflameRules.ApplyPersistentShieldAsync(
            base.Owner.Creature,
            base.DynamicVars.Block.IntValue,
            base.DynamicVars["Duration"].IntValue,
            this,
            cardPlay);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Damage.UpgradeValueBy(DragonflameConfig.FlameGiantUpgradeDamage);
        base.DynamicVars.Block.UpgradeValueBy(DragonflameConfig.FlameGiantUpgradeArmor);
    }
}

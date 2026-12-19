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

/// <summary>焚烧：技能牌。施加龙炎并附加焚烧属性，使龙炎每回合自加配置层数，直到配置上限。[龙炎]</summary>
public sealed class DragonbornScorch : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "blaze";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonBlazePower>(DragonflameConfig.ScorchBaseStacks),
        new PowerVar<DragonScorchPower>(DragonflameConfig.AttributeApplyLayers),
        new DynamicVar("ScorchAdd", DragonflameConfig.ScorchAddPerTurn),
        new DynamicVar("ScorchCap", DragonflameConfig.ScorchMaxStacks)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipScorch };

    public DragonbornScorch() : base(DragonflameConfig.ScorchCost, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DragonflameRules.ApplyScorchAsync(cardPlay.Target, base.DynamicVars["DragonBlazePower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["DragonBlazePower"].UpgradeValueBy(DragonflameConfig.ScorchUpgradeStacks);
}

/// <summary>爆裂：技能牌。施加龙炎并附加爆裂属性，使带有龙炎的目标在回合开始与结束时各受到一次龙炎伤害。[龙炎]</summary>
public sealed class DragonbornBurst : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "blaze";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonBlazePower>(DragonflameConfig.BurstBaseStacks),
        new PowerVar<DragonBurstPower>(DragonflameConfig.AttributeApplyLayers)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipBurst };

    public DragonbornBurst() : base(DragonflameConfig.BurstCost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DragonflameRules.ApplyBurstAsync(cardPlay.Target, base.DynamicVars["DragonBlazePower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["DragonBlazePower"].UpgradeValueBy(DragonflameConfig.BurstUpgradeStacks);
}

/// <summary>穿透：技能牌。对主目标施加龙炎并附加穿透，同时按配置范围对其他敌人各施加一次龙炎。[龙炎]</summary>
public sealed class DragonbornPierce : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonBlazePower>(DragonflameConfig.PierceBaseStacks),
        new PowerVar<DragonPiercePower>(DragonflameConfig.AttributeApplyLayers),
        new DynamicVar("PierceTriggers", DragonflameConfig.PierceTriggersPerTurn)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipPierce };

    public DragonbornPierce() : base(DragonflameConfig.PierceCost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var me = base.Owner.Creature;
        int stacks = base.DynamicVars["DragonBlazePower"].IntValue;
        await DragonflameRules.ApplyPierceAsync(cardPlay.Target, stacks, me, this);
        foreach (var other in DragonflameRules.GetPierceExtraTargets(cardPlay.Target))
            await DragonflameRules.ApplyDragonflameAsync(other, stacks, me, this);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["DragonBlazePower"].UpgradeValueBy(DragonflameConfig.PierceUpgradeStacks);
}

/// <summary>龙鳞：技能牌。获得配置点护盾，持续配置回合或直到被打破。[龙炎]</summary>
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

/// <summary>龙巢：能力牌。每回合对所有敌人施加配置层数龙炎，持续本场战斗。[龙炎]</summary>
public sealed class DragonbornDragonNest : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonNestPower>(DragonflameConfig.DragonNestStacks)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze };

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

/// <summary>火之君王：能力牌。所有具有龙炎词条的卡牌费用 -1（配置值），最低 0；本场战斗可叠加。[龙炎]</summary>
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
        new DynamicVar("Stage2Discount", DragonflameConfig.AscensionStage2Discount),
        new DynamicVar("Stage2Cards", DragonflameConfig.AscensionStage2Cards)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipRitual };

    public DragonbornAscensionRitual() : base(DragonflameConfig.AscensionRitualCost, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 只清空本场战斗的财宝堆，不触碰龙裔藏宝库。
        DragonbornTreasure.ClearHeap();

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

/// <summary>火蛇：攻击牌。攻击配置次数；若目标带有焚烧属性，则改为配置的高次数攻击。[龙炎]</summary>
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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipDragonBlaze, TipScorch };

    public DragonbornFireSnake() : base(DragonflameConfig.FireSnakeCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool scorching = cardPlay.Target.HasPower<DragonScorchPower>();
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
/// 火焰巨人：攻击牌。直接造成伤害为主要效果，因此归类为攻击牌；给予龙裔护甲为次要持续效果并在此备注。
/// 攻击敌方 1 次，并给予龙裔配置点护甲，持续配置回合或直到被打破。[龙炎]
/// </summary>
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

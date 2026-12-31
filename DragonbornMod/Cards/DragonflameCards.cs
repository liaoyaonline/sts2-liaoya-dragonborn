using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>龙息专精·焚烧：能力牌，2费 罕见；获得6（8）点临时生命；攻击带有灼烧的敌人时，随机给予某个敌人2（3）层灼烧。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MASTERY_SCORCH")]
public sealed class DragonbornMasteryScorch : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze | DragonLabel.Burn;
    public override string PlaceholderArt => "blaze";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("TempHp", 6m),
        new PowerVar<BurnOvergrowthPower>(2m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipTempHp });
    public DragonbornMasteryScorch() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
        await PowerCmd.Apply<BurnOvergrowthPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnOvergrowthPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["TempHp"].UpgradeValueBy(2m);
        base.DynamicVars["BurnOvergrowthPower"].UpgradeValueBy(1m);
    }
}

/// <summary>龙息专精·爆裂：能力牌，2费 罕见；获得6（8）点临时生命；敌方灼烧在回合开始和结束时各结算一次伤害。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MASTERY_BURST")]
public sealed class DragonbornMasteryBurst : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze | DragonLabel.Burn;
    public override string PlaceholderArt => "blaze";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("TempHp", 6m),
        new PowerVar<BurnBurstMasteryPower>(1m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipTempHp });
    public DragonbornMasteryBurst() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
        await PowerCmd.Apply<BurnBurstMasteryPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnBurstMasteryPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["TempHp"].UpgradeValueBy(2m);
}

/// <summary>龙息专精·穿透：能力牌，2费 罕见；获得6（7）点临时生命；攻击带有灼烧的敌人时，对所有其他敌人造成3（5）点伤害。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MASTERY_PIERCE")]
public sealed class DragonbornMasteryPierce : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.DragonBlaze | DragonLabel.Burn;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("TempHp", 6m),
        new PowerVar<BurnPierceMasteryPower>(3m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipTempHp });
    public DragonbornMasteryPierce() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
        await PowerCmd.Apply<BurnPierceMasteryPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnPierceMasteryPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["TempHp"].UpgradeValueBy(1m);
        base.DynamicVars["BurnPierceMasteryPower"].UpgradeValueBy(2m);
    }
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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipDragonScale });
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

/// <summary>
/// 成神仪式：能力牌。打出时消耗财宝堆中全部财宝卡（不影响藏宝库），获得「成神仪式印记」（本场战斗永久保留，可叠加）。
/// 印记按角色当前及后续达到的阶段自动解锁并保留加成：龙裔阶段 → 红龙魔阶段 → 红龙阶段。[龙炎]
/// </summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_ASCENSION_RITUAL")]
public sealed class DragonbornAscensionRitual : DragonCard
{
    public override string ArtFile => "pact";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipRitual });
    public DragonbornAscensionRitual() : base(DragonflameConfig.AscensionRitualCost, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 只清空本场战斗的财宝堆，不触碰龙裔藏宝库。
        DragonbornTreasure.For(base.Owner).ClearHeap();

        var me = base.Owner.Creature;
        await PowerCmd.Apply<AscensionRiteMarkPower>(choiceContext, me, 1, me, this);
        var mark = me.GetPower<AscensionRiteMarkPower>();
        if (mark != null)
            await mark.SyncAsync(choiceContext, this);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-DragonflameConfig.AscensionUpgradeCostReduction);
}

/// <summary>火蛇：攻击牌。造成配置伤害并攻击配置次数；若目标带有灼烧，改为攻击配置的高次数。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FIRE_SNAKE")]
public sealed class DragonbornFireSnake : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze | DragonLabel.Burn;
    public override string PlaceholderArt => "anger";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(DragonflameConfig.FireSnakeDamage, ValueProp.Move),
        new DynamicVar("Hits", DragonflameConfig.FireSnakeHitsNormal),
        new DynamicVar("ScorchHits", DragonflameConfig.FireSnakeHitsScorch)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornFireSnake() : base(DragonflameConfig.FireSnakeCost, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool burning = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        int hits = burning
            ? Math.Max(1, DragonflameConfig.FireSnakeHitsScorch)
            : Math.Max(1, DragonflameConfig.FireSnakeHitsNormal);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
            .WithHitCount(hits)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target, hits);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
        => base.DynamicVars.Damage.UpgradeValueBy(DragonflameConfig.FireSnakeUpgradeDamage);
}

/// <summary>火焰巨人：攻击牌，2费 罕见；造成12（15）点伤害；若目标没有灼烧，则施加5层灼烧。[龙炎]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_GIANT")]
public sealed class DragonbornFlameGiant : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze | DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(DragonflameConfig.FlameGiantDamage, ValueProp.Move),
        new PowerVar<DragonBurnPower>(DragonflameConfig.FlameGiantBurn)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornFlameGiant() : base(DragonflameConfig.FlameGiantCost, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hadBurn = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(choiceContext);
        if (!hadBurn && cardPlay.Target.IsAlive)
            await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
        => base.DynamicVars.Damage.UpgradeValueBy(DragonflameConfig.FlameGiantUpgradeDamage);
}

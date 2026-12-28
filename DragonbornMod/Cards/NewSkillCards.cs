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

/// <summary>临时鳞甲：1费 获得5（8）点临时血量。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TEMP_SCALE_ARMOR")]
public sealed class DragonbornTempScaleArmor : DragonCard
{
    public override string ArtFile => "scales";
    public override string PlaceholderArt => "armaments";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("TempHp", 5m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTempHp };

    public DragonbornTempScaleArmor() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
    }

    protected override void OnUpgrade() => base.DynamicVars["TempHp"].UpgradeValueBy(3m);
}

/// <summary>余烬护盾：1费 获得5（8）点格挡；若本回合打出过带有灼烧效果的牌，额外再获得5点格挡。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_SHIELD")]
public sealed class DragonbornEmberShield : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "barricade";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new BlockVar(5m, ValueProp.Move),
        new DynamicVar("BonusBlock", 5m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornEmberShield() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars.Block, cardPlay);
        if (BurnCardPlayedThisTurn)
            await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars["BonusBlock"].IntValue, ValueProp.Move, cardPlay);
    }

    protected override void OnUpgrade() => base.DynamicVars.Block.UpgradeValueBy(3m);
}

/// <summary>飞龙在天：1（0）费 本回合飞行层数+1（不改变阶段上限）。[飞行]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SKY_ASCENT")]
public sealed class DragonbornSkyAscent : DragonCard
{
    public override string ArtFile => "wings";
    public override DragonLabel Labels => DragonLabel.Flight;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipFlight };

    public DragonbornSkyAscent() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (TryGetMe(out var me))
            await DragonbornRules.GainFlightAsync(me, 1, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>拾荒：1（0）费 从消耗堆将一张财宝卡加入手牌；若没有财宝卡，抽1张牌。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SCAVENGE")]
public sealed class DragonbornScavenge : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "battle_trance";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornScavenge() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        int got = await DragonbornTreasure.TakeExhaustTreasureToHandAsync(me, choiceContext);
        if (got == 0)
            await CardPileCmd.Draw(choiceContext, 1, base.Owner);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>烈焰印记：1费 施加3（4）层灼烧；若目标已有灼烧，抽1张牌。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_MARK")]
public sealed class DragonbornFlameMark : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "brand";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(3m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornFlameMark() : base(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hadBurn = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        if (hadBurn)
            await CardPileCmd.Draw(choiceContext, 1, base.Owner);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonBurnPower"].UpgradeValueBy(1m);
}

/// <summary>龙血沸腾：1费 消耗2点血量，获得1点龙裔能量，抽1（2）张牌。[蓄能]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_BLOOD_BOIL")]
public sealed class DragonbornDragonBloodBoil : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Charge;
    public override string PlaceholderArt => "brand";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new HpLossVar(2m),
        new PowerVar<DragonEnergyPower>(1m),
        new CardsVar(1)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

    public DragonbornDragonBloodBoil() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await CreatureCmd.Damage(choiceContext, me, base.DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
        await AddDragonEnergyAsync(base.DynamicVars["DragonEnergyPower"].IntValue);
        await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner);
    }

    protected override void OnUpgrade() => base.DynamicVars.Cards.UpgradeValueBy(1m);
}

/// <summary>灼热凝视：1费 消耗；若目标带有灼烧，使其灼烧层数翻倍，否则施加2层灼烧。升级：去掉消耗。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SCORCHING_GAZE")]
public sealed class DragonbornScorchingGaze : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "battle_trance";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(2m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornScorchingGaze() : base(1, CardType.Skill, CardRarity.Rare, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        int cur = DragonbornRules.GetBurn(cardPlay.Target);
        int layers = cur > 0 ? cur : base.DynamicVars["DragonBurnPower"].IntValue;
        await ApplyBurnFromCardAsync(cardPlay.Target, layers);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

/// <summary>藏宝堆喷发：1费 消耗；财宝堆中每有1张财宝卡，对所有敌人失去5（6）点生命（不视为攻击伤害），使用后清空财宝堆。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_HOARD_ERUPTION")]
public sealed class DragonbornHoardEruption : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("PerCard", 5m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornHoardEruption() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        var treasure = DragonbornTreasure.For(base.Owner);
        int count = treasure.Heap.Count;
        treasure.ClearHeap();
        if (count <= 0)
        {
            DragonbornTreasure.NotifyHeapEmpty(me);
            return;
        }
        decimal dmg = count * base.DynamicVars["PerCard"].BaseValue;
        foreach (var e in base.CombatState!.HittableEnemies.ToList())
        {
            if (!e.IsAlive) continue;
            await CreatureCmd.Damage(choiceContext, e, dmg,
                ValueProp.Unblockable | ValueProp.Unpowered, me, this, null);
        }
    }

    protected override void OnUpgrade() => base.DynamicVars["PerCard"].UpgradeValueBy(1m);
}

/// <summary>炽热屏障：2费 获得10（13）点格挡，对所有敌人施加2（3）层灼烧。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLAZING_BARRIER")]
public sealed class DragonbornBlazingBarrier : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "barricade";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new BlockVar(10m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(2m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornBlazingBarrier() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        decimal gained = await CreatureCmd.GainBlock(me, base.DynamicVars.Block, cardPlay);
        ModEntry.Logger.Info($"blazing barrier block gained={gained} (base={base.DynamicVars.Block.BaseValue})");
        int layers = base.DynamicVars["DragonBurnPower"].IntValue;
        foreach (var e in base.CombatState!.HittableEnemies.ToList())
        {
            if (!e.IsAlive) continue;
            await DragonbornRules.ApplyBurnAsync(e, layers, me, fromTaggedCard: false, this);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Block.UpgradeValueBy(3m);
        base.DynamicVars["DragonBurnPower"].UpgradeValueBy(1m);
    }
}

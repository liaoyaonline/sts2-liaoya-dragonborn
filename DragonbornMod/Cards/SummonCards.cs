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
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>搜刮：0费 从财宝堆随机将1张财宝卡加入手牌；若财宝堆为空则抽1张牌。消耗(升级后移除)。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_MIGHT")]
public sealed class DragonbornDragonMight : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "dominate";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornDragonMight() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        int got = await DragonbornTreasure.For(base.Owner).GainRandomAsync(me, choiceContext, 1);
        if (got == 0)
            await CardPileCmd.Draw(choiceContext, 1, base.Owner);
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

/// <summary>龙威：1费 对所有敌人施加1（2）层虚弱，并从财宝堆随机将1张财宝卡加入手牌。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_AWE")]
public sealed class DragonbornDragonAwe : DragonCard
{
    public override string ArtFile => "roar";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "cruelty";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<WeakPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornDragonAwe() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await PowerCmd.Apply<WeakPower>(choiceContext, base.CombatState!.HittableEnemies, base.DynamicVars.Weak.IntValue, me, this);
        await DragonbornTreasure.For(base.Owner).GainRandomAsync(me, choiceContext, 1);
    }

    protected override void OnUpgrade() => base.DynamicVars.Weak.UpgradeValueBy(1m);
}

/// <summary>开库取宝：1（0）费 从财宝堆随机的三张牌中选择1张财宝卡置入手牌。[财宝][蓄能]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SACRIFICE")]
public sealed class DragonbornSacrifice : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure | DragonLabel.Charge;
    public override string PlaceholderArt => "bloodletting";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornSacrifice() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DragonbornTreasure.For(base.Owner).GainRandomChoiceAsync(base.Owner.Creature, choiceContext, 3);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>倾巢寻宝：1费 从财宝堆随机将2张财宝卡加入手牌；升级后这2张以升级状态加入手牌。消耗。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_COMMAND_VASSALS")]
public sealed class DragonbornCommandVassals : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "dominate";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornCommandVassals() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DragonbornTreasure.For(base.Owner).TakeRandomToHandAsync(base.Owner.Creature, choiceContext, 2, base.IsUpgraded);
    }

    protected override void OnUpgrade()
    {
        // 升级效果在 OnPlay 中通过 IsUpgraded 读取：获得的 2 张财宝卡以升级状态加入手牌。
    }
}

/// <summary>贪婪之龙：3（2）费 能力；每回合开始时，从财宝堆随机将1张财宝卡加入手牌。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EXPAND_LEGION")]
public sealed class DragonbornExpandLegion : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<ExpandLegionPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornExpandLegion() : base(3, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ExpandLegionPower>(choiceContext, base.Owner.Creature, base.DynamicVars["ExpandLegionPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>龙之宝库：2（1）费 能力；你的财宝卡效果数值 +1。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_VAULT")]
public sealed class DragonbornDragonVault : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "dark_embrace";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonVaultPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornDragonVault() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DragonVaultPower>(choiceContext, base.Owner.Creature, base.DynamicVars["DragonVaultPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>寻宝嗅觉：0费 抽1（2）张牌，若抽到的是攻击牌，将其升级。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TREASURE_SENSE")]
public sealed class DragonbornTreasureSense : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "warcry";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new CardsVar(1) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornTreasureSense() : base(0, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var drawn = (await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner)).ToList();
        foreach (var card in drawn)
        {
            if (card.Type == CardType.Attack && card.IsUpgradable && !card.IsUpgraded)
                CardCmd.Upgrade(card);
        }
    }

    protected override void OnUpgrade() => base.DynamicVars.Cards.UpgradeValueBy(1m);
}

/// <summary>寻宝直觉：1费 能力；每回合第一次从财宝堆取出财宝卡时，抽1（2）张牌。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TREASURE_INTUITION")]
public sealed class DragonbornTreasureIntuition : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<TreasureIntuitionPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornTreasureIntuition() : base(1, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<TreasureIntuitionPower>(choiceContext, base.Owner.Creature, base.DynamicVars["TreasureIntuitionPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["TreasureIntuitionPower"].UpgradeValueBy(1m);
}

/// <summary>财宝嗅觉：1费 能力；每回合开始时，若藏宝堆中有财宝卡，抽1（2）张牌。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TREASURE_SCENT")]
public sealed class DragonbornTreasureScent : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<TreasureScentPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornTreasureScent() : base(1, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<TreasureScentPower>(choiceContext, base.Owner.Creature, base.DynamicVars["TreasureScentPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["TreasureScentPower"].UpgradeValueBy(1m);
}

/// <summary>藏宝堆嗅探：0费 能力；每回合第一次将财宝卡存入财宝堆时，获得1（2）点龙裔能量。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_HOARD_SNIFF")]
public sealed class DragonbornHoardSniff : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<HoardSniffPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure, TipEnergy };

    public DragonbornHoardSniff() : base(0, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<HoardSniffPower>(choiceContext, base.Owner.Creature, base.DynamicVars["HoardSniffPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["HoardSniffPower"].UpgradeValueBy(1m);
}

/// <summary>宝库异能：1（0）费 将消耗堆中所有财宝卡存入财宝堆（移出战斗），每存入1张抽1张牌。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_VAULT_TRANSFER")]
public sealed class DragonbornVaultTransfer : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "battle_trance";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornVaultTransfer() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        int count = await DragonbornTreasure.For(base.Owner).StoreExhaustTreasureToHeapAsync(me);
        if (count <= 0) return;
        await DragonbornRules.NotifyHoardStoredAsync(me, count);
        await CardPileCmd.Draw(choiceContext, count, base.Owner);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

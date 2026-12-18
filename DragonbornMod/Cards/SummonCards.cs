using System.Collections.Generic;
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

/// <summary>搜刮：0费 从宝库随机将1张财宝卡加入手牌；若宝库为空则抽1张牌。消耗(升级后不再消耗)。[财宝]</summary>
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
        int got = await DragonbornTreasure.GainRandomAsync(me, choiceContext, 1);
        if (got == 0)
            await CardPileCmd.Draw(choiceContext, 1, base.Owner);
    }

    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

/// <summary>龙威咆哮：1费 对所有敌人施加1（2）层虚弱，并从宝库随机将1张财宝卡加入手牌。[财宝]</summary>
public sealed class DragonbornDragonRoar : DragonCard
{
    public override string ArtFile => "roar";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "cruelty";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<WeakPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornDragonRoar() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await PowerCmd.Apply<WeakPower>(choiceContext, base.CombatState!.HittableEnemies, base.DynamicVars.Weak.IntValue, me, this);
        await DragonbornTreasure.GainRandomAsync(me, choiceContext, 1);
    }

    protected override void OnUpgrade() => base.DynamicVars.Weak.UpgradeValueBy(1m);
}

/// <summary>开库取宝：1（0）费 抽取宝库中最先获得的1张财宝卡，并抽1张牌。[财宝][蓄能]</summary>
public sealed class DragonbornSacrifice : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure | DragonLabel.Charge;
    public override string PlaceholderArt => "bloodletting";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornSacrifice() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await DragonbornTreasure.GainFirstAsync(me, choiceContext, 1);
        await CardPileCmd.Draw(choiceContext, 1, base.Owner);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>倾巢寻宝：1（0）费 从宝库随机将2张财宝卡加入手牌。消耗。[财宝]</summary>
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
        await DragonbornTreasure.GainRandomAsync(base.Owner.Creature, choiceContext, 2);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>贪婪之龙：2（1）费 能力；每回合开始时，从宝库随机将1（2）张财宝卡加入手牌。[财宝]</summary>
public sealed class DragonbornExpandLegion : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<ExpandLegionPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornExpandLegion() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ExpandLegionPower>(choiceContext, base.Owner.Creature, base.DynamicVars["ExpandLegionPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["ExpandLegionPower"].UpgradeValueBy(1m);
}

/// <summary>龙之宝库：2（1）费 能力；你的财宝卡效果数值 +1。[财宝]</summary>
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

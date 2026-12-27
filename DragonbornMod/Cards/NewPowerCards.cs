using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>灼热血脉：1费 能力；每当你打出一张攻击牌，对随机敌人施加1（2）层灼烧。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BURNING_BLOODLINE")]
public sealed class DragonbornBurningBloodline : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<BurningBloodlinePower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornBurningBloodline() : base(1, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurningBloodlinePower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurningBloodlinePower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["BurningBloodlinePower"].UpgradeValueBy(1m);
}

/// <summary>不灭龙躯：1费 能力；每回合开始时，获得2（3）点临时血量。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_UNDYING_DRAGON_BODY")]
public sealed class DragonbornUndyingDragonBody : DragonCard
{
    public override string ArtFile => "scales";
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<UndyingDragonBodyPower>(2m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTempHp };

    public DragonbornUndyingDragonBody() : base(1, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<UndyingDragonBodyPower>(choiceContext, base.Owner.Creature, base.DynamicVars["UndyingDragonBodyPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["UndyingDragonBodyPower"].UpgradeValueBy(1m);
}

/// <summary>余烬收集：1费 能力；每当你攻击带有灼烧的敌人时，获得3（4）点格挡。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_HARVEST")]
public sealed class DragonbornEmberHarvest : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<EmberHarvestPower>(3m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornEmberHarvest() : base(1, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<EmberHarvestPower>(choiceContext, base.Owner.Creature, base.DynamicVars["EmberHarvestPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["EmberHarvestPower"].UpgradeValueBy(1m);
}

/// <summary>灼烧印记：1费 能力；你施加的灼烧层数额外+1（升级后+2）。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BURN_SIGIL")]
public sealed class DragonbornBurnSigil : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "dark_embrace";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<BurnSigilPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornBurnSigil() : base(1, CardType.Power, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurnSigilPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnSigilPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["BurnSigilPower"].UpgradeValueBy(1m);
}

/// <summary>灼烧之魂：2（1）费 能力；当一个敌人因灼烧死亡时，对所有其他敌人施加等同于其死亡时灼烧层数的灼烧。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BURN_SOUL")]
public sealed class DragonbornBurnSoul : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<BurnSoulPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornBurnSoul() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<BurnSoulPower>(choiceContext, base.Owner.Creature, base.DynamicVars["BurnSoulPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>火元素君王：2（1）费 能力；每当一个敌人触发灼烧时，你获得3点临时生命。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FIRE_ELEMENTAL_KING")]
public sealed class DragonbornFireElementalKing : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<FireElementalKingPower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn, TipTempHp };

    public DragonbornFireElementalKing() : base(2, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<FireElementalKingPower>(choiceContext, base.Owner.Creature, base.DynamicVars["FireElementalKingPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

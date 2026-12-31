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

/// <summary>龙之财宝：1费 4（6）伤，藏宝堆中每有1张财宝卡额外造成3（4）点伤害。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_TREASURE")]
public sealed class DragonbornDragonTreasure : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "dominate";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(4m, ValueProp.Move),
        new DynamicVar("PerTreasure", 3m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornDragonTreasure() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        int heap = DragonbornTreasure.For(base.Owner).Heap.Count;
        decimal total = base.DynamicVars.Damage.BaseValue + heap * base.DynamicVars["PerTreasure"].BaseValue;
        await DamageCmd.Attack(total).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Damage.UpgradeValueBy(2m);
        base.DynamicVars["PerTreasure"].UpgradeValueBy(1m);
    }
}

/// <summary>索取财宝：0费 造成6（8）点伤害，将敌方对应的财宝卡放入手牌（升级后放入升级状态）。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_PLUNDER_STRIKE")]
public sealed class DragonbornPlunderStrike : DragonCard
{
    public override string ArtFile => "claw";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "ashen_strike";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(6m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornPlunderStrike() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);

        var me = base.Owner.Creature;
        string? entry = DragonbornTreasure.GetMonsterTreasureEntry(cardPlay.Target);
        if (entry == null)
        {
            DragonbornTreasure.NotifyNoMonsterTreasure(me);
            return;
        }
        var card = DragonbornTreasure.CreateTreasureCard(base.Owner, entry, base.IsUpgraded);
        if (card != null)
            await CardPileCmd.AddGeneratedCardsToCombat(new[] { card }, PileType.Hand, base.Owner);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>余烬斩：1费 7（9）伤；若目标有灼烧，再施加3层灼烧。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_SLASH")]
public sealed class DragonbornEmberSlash : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "anger";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(7m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(3m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornEmberSlash() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hadBurn = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        if (hadBurn && cardPlay.Target.IsAlive)
            await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>龙牙撕咬：0费 3（5）伤；若龙裔处于二阶段或三阶段（已变身），施加1（2）层灼烧。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGON_FANG_BITE")]
public sealed class DragonbornDragonFangBite : DragonCard
{
    public override string ArtFile => "claw";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "ashen_strike";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(3m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(1m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornDragonFangBite() : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        if (IsTransformed && cardPlay.Target.IsAlive)
            await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Damage.UpgradeValueBy(2m);
        base.DynamicVars["DragonBurnPower"].UpgradeValueBy(1m);
    }
}

/// <summary>最后的龙息：1费 消耗3点血量，对所有敌人造成9（11）点伤害；每击杀一个敌人获得1点能量并抽1张牌。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_LAST_BREATH")]
public sealed class DragonbornLastBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "dismantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new HpLossVar(3m),
        new DamageVar(9m, ValueProp.Move)
    };

    public DragonbornLastBreath() : base(1, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await CreatureCmd.Damage(choiceContext, me, base.DynamicVars.HpLoss.BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, this, cardPlay);
        var attack = await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(base.CombatState!).WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        int kills = attack.Results.SelectMany(r => r).Count(r => r.WasTargetKilled);
        for (int i = 0; i < kills; i++)
        {
            await PlayerCmd.GainEnergy(1, base.Owner);
            await CardPileCmd.Draw(choiceContext, 1, base.Owner);
        }
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>焚世：3费 对所有敌人造成14（19）点伤害，并施加3层灼烧（已变身则为5层）。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_WORLD_BURN")]
public sealed class DragonbornWorldBurn : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(14m, ValueProp.Move),
        new DynamicVar("NormalBurn", 3m),
        new DynamicVar("StageBurn", 5m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    public DragonbornWorldBurn() : base(3, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(base.CombatState!).WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        int layers = IsTransformed
            ? base.DynamicVars["StageBurn"].IntValue
            : base.DynamicVars["NormalBurn"].IntValue;
        var me = base.Owner.Creature;
        foreach (var e in base.CombatState!.HittableEnemies.ToList())
        {
            if (!e.IsAlive) continue;
            await DragonbornRules.ApplyBurnAsync(e, layers, me, fromTaggedCard: false, this);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(5m);
}

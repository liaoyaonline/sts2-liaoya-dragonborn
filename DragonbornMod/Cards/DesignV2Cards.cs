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

/// <summary>龙鳞回旋：1费 造成7（9）点伤害；若目标带有灼烧，获得1点龙裔能量。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SCALE_WHIRL")]
public sealed class DragonbornScaleWhirl : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "anger";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(7m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipEnergy });
    public DragonbornScaleWhirl() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool burning = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        if (burning)
            await AddDragonEnergyAsync(1);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>灼心刺击：1费 造成8（11）点伤害；若目标带有灼烧，立即触发一次目标的灼烧。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BURN_HEART_STRIKE")]
public sealed class DragonbornBurnHeartStrike : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "ashen_strike";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(8m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornBurnHeartStrike() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool burning = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        if (burning && cardPlay.Target.IsAlive)
            await DragonbornRules.TriggerBurnTickAsync(cardPlay.Target);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(3m);
}

/// <summary>破空连爪：1费 造成4（5）点伤害2次；每段命中带灼烧的敌人时，获得2（3）点格挡。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SKY_RENDING_CLAW")]
public sealed class DragonbornSkyRendingClaw : DragonCard
{
    public override string ArtFile => "claw";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "aggression";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(4m, ValueProp.Move),
        new DynamicVar("BlockPerHit", 2m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornSkyRendingClaw() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var me = base.Owner.Creature;
        const int hits = 2;
        int blockPerHit = base.DynamicVars["BlockPerHit"].IntValue;
        for (int i = 0; i < hits; i++)
        {
            if (!cardPlay.Target.IsAlive) break;
            bool burning = DragonbornRules.GetBurn(cardPlay.Target) > 0;
            await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
                .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
            await ApplyStageBurnOnHitAsync(cardPlay.Target);
            if (burning)
                await CreatureCmd.GainBlock(me, blockPerHit, ValueProp.Move, cardPlay);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Damage.UpgradeValueBy(1m);
        base.DynamicVars["BlockPerHit"].UpgradeValueBy(1m);
    }
}

/// <summary>红龙裁决：2费 造成16（20）点伤害；若目标带有灼烧，将其灼烧层数翻倍并立即触发一次。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_RED_DRAGON_VERDICT")]
public sealed class DragonbornRedDragonVerdict : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "bludgeon";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(16m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornRedDragonVerdict() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool burning = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        if (burning && cardPlay.Target.IsAlive)
        {
            int cur = DragonbornRules.GetBurn(cardPlay.Target);
            if (cur > 0)
                await ApplyBurnFromCardAsync(cardPlay.Target, cur);
            if (cardPlay.Target.IsAlive)
                await DragonbornRules.TriggerBurnTickAsync(cardPlay.Target);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(4m);
}

/// <summary>盘鳞坚守：1费 获得7（10）点格挡。保留。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_COILED_SCALES")]
public sealed class DragonbornCoiledScales : DragonCard
{
    public override string ArtFile => "scales";
    public override string PlaceholderArt => "armaments";
    public override bool GainsBlock => true;
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new BlockVar(7m, ValueProp.Move) };
    public DragonbornCoiledScales() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars.Block, cardPlay);
    }

    protected override void OnUpgrade() => base.DynamicVars.Block.UpgradeValueBy(3m);
}

/// <summary>龙脉呼吸：1费 抽2（3）张牌；若其中有带灼烧词条的牌，获得1点龙裔能量。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGONLINE_BREATH")]
public sealed class DragonbornDragonlineBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override string PlaceholderArt => "warcry";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new CardsVar(2) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipEnergy });
    public DragonbornDragonlineBreath() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var drawn = (await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner)).ToList();
        bool hasBurnWord = drawn.Any(c => c != null && DragonbornRules.IsBurnWordCard(c));
        if (hasBurnWord)
            await AddDragonEnergyAsync(1);
    }

    protected override void OnUpgrade() => base.DynamicVars.Cards.UpgradeValueBy(1m);
}

/// <summary>炽鳞共鸣：1费 能力；每当你获得龙裔能量时，获得2（3）点格挡。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLAZING_SCALE_RESONANCE")]
public sealed class DragonbornBlazingScaleResonance : DragonCard
{
    public override string ArtFile => "scales";
    public override string PlaceholderArt => "flame_barrier";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<ScorchingResonancePower>(2m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipEnergy });
    public DragonbornBlazingScaleResonance() : base(1, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<ScorchingResonancePower>(choiceContext, base.Owner.Creature, base.DynamicVars["ScorchingResonancePower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.DynamicVars["ScorchingResonancePower"].UpgradeValueBy(1m);
}

/// <summary>红龙之瞳：2（1）费 能力；每回合首次对敌人施加灼烧时，获得1点力量。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_RED_DRAGON_EYE")]
public sealed class DragonbornRedDragonEye : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<RedDragonEyePower>(1m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornRedDragonEye() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<RedDragonEyePower>(choiceContext, base.Owner.Creature, base.DynamicVars["RedDragonEyePower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>虚假宝库：3（2）费 稀有 能力，虚无；每回合开始时，将1张随机财宝卡加入手牌，并使其拥有虚无与消耗（已拥有则不重复添加，与财宝堆无关）。[财宝]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FALSE_VAULT")]
public sealed class DragonbornFalseVault : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Ethereal };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipTreasure });
    public DragonbornFalseVault() : base(3, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        await PowerCmd.Apply<FalseVaultPower>(choiceContext, me, 1, me, this);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>熔鳞爆破：2费 罕见 攻击；对所有敌人造成8（11）点伤害，每命中一个带有灼烧的敌人获得1点龙裔能量。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_MOLTEN_BURST")]
public sealed class DragonbornMoltenBurst : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(8m, ValueProp.Move) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipEnergy });
    public DragonbornMoltenBurst() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var state = base.CombatState!;
        var burningHits = state.HittableEnemies.Count(e => e.IsAlive && DragonbornRules.GetBurn(e) > 0);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        foreach (var e in state.HittableEnemies.ToList())
        {
            if (e.IsAlive)
                await ApplyStageBurnOnHitAsync(e);
        }
        if (burningHits > 0)
            await AddDragonEnergyAsync(burningHits);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(3m);
}

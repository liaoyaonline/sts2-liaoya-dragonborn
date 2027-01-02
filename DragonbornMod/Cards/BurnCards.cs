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

/// <summary>引燃：0费 施加2（3）层灼烧；每有1个带有灼烧的敌人，获得3（5）点格挡。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_IGNITE")]
public sealed class DragonbornIgnite : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "blaze";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonBurnPower>(2m),
        new DynamicVar("BlockPerEnemy", 3m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornIgnite() : base(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var me = base.Owner.Creature;
        await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        int burning = base.CombatState!.HittableEnemies.Count(e => e.IsAlive && DragonbornRules.GetBurn(e) > 0);
        if (burning > 0)
            await CreatureCmd.GainBlock(me, burning * base.DynamicVars["BlockPerEnemy"].IntValue, ValueProp.Move, cardPlay);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["DragonBurnPower"].UpgradeValueBy(1m);
        base.DynamicVars["BlockPerEnemy"].UpgradeValueBy(2m);
    }
}

/// <summary>烈焰吐息：2费 造成13（16）点伤害；若目标带有灼烧，获得11点格挡。[龙焰][灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_BREATH")]
public sealed class DragonbornFlameBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.DragonFlame | DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(13m, ValueProp.Move),
        new BlockVar(11m, ValueProp.Move)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornFlameBreath() : base(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        bool hadBurn = DragonbornRules.GetBurn(cardPlay.Target) > 0;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        if (hadBurn)
            await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars.Block, cardPlay);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(3m);
}

/// <summary>火势蔓延：2费 施加5（7）层灼烧，并将目标的灼烧层数施加给其他所有敌人。[灼烧][龙焰]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SPREAD_FIRE")]
public sealed class DragonbornSpreadFire : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn | DragonLabel.DragonFlame;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(5m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornSpreadFire() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await ApplyBurnFromCardAsync(cardPlay.Target, base.DynamicVars["DragonBurnPower"].IntValue);
        await DragonbornRules.SpreadBurnAsync(cardPlay.Target, base.Owner.Creature, this);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonBurnPower"].UpgradeValueBy(2m);
}

/// <summary>余烬重燃：1（0）费 立即触发一次目标的灼烧（不衰减）。[灼烧][龙焰]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_REKINDLE")]
public sealed class DragonbornEmberRekindle : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn | DragonLabel.DragonFlame;
    public override string PlaceholderArt => "battle_trance";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornEmberRekindle() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DragonbornRules.TriggerBurnOnceAsync(cardPlay.Target);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

/// <summary>额外吐息：1费 对所有敌人施加4（6）层灼烧，并立即触发一次（随后正常结算）。[灼烧][龙焰]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BURN_OUT_BREATH")]
public sealed class DragonbornBurnOutBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.Burn | DragonLabel.DragonFlame;
    public override string PlaceholderArt => "dismantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(4m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornBurnOutBreath() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies) { }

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

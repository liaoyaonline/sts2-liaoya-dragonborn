using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>攻击：1费 6（8）伤。[打击]</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_CLAW_STRIKE")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
public sealed class DragonbornClawStrike : DragonCard
{
    public override string ArtFile => "claw";
    public override string PlaceholderArt => "strike_ironclad";
    protected override HashSet<CardTag> CanonicalTags => new HashSet<CardTag> { CardTag.Strike };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(6m, ValueProp.Move) };

    public DragonbornClawStrike() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithAttackerAnim(DragonbornVisuals.ClawStrikeTrigger, Owner.Character.AttackAnimDelay)
            .BeforeDamage(() =>
            {
                DragonbornFireClaw.PlayOnTarget(cardPlay.Target, Owner?.Creature);
                return Task.CompletedTask;
            })
            .Execute(choiceContext);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>防御：1费 5（8）格挡。[防御]</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SCALE_DEFEND")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
public sealed class DragonbornScaleDefend : DragonCard
{
    public override string ArtFile => "scales";
    public override string PlaceholderArt => "defend_ironclad";
    public override bool GainsBlock => true;
    protected override HashSet<CardTag> CanonicalTags => new HashSet<CardTag> { CardTag.Defend };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new BlockVar(5m, ValueProp.Move) };

    public DragonbornScaleDefend() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var creature = base.Owner?.Creature;
        if (creature == null) return;
        // 防御牌打出瞬间：红龙魔 3D 帧动画模式下播放双翼格挡帧动画
        try
        {
            if (creature.GetCreatureNode()?.Visuals is DragonbornVisuals dv)
                dv.PlayDefendCard();
        }
        catch { }
        await CreatureCmd.GainBlock(creature, base.DynamicVars.Block, cardPlay);
    }

    protected override void OnUpgrade() => base.DynamicVars.Block.UpgradeValueBy(3m);
}

/// <summary>龙息：1费 5（7）伤，施加 2（3）层灼烧。[龙焰][灼烧]</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BREATH")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
public sealed class DragonbornBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.DragonFlame | DragonLabel.Burn;
    public override string PlaceholderArt => "cinder";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(5m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(2m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornBreath() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target ?? throw new ArgumentNullException(nameof(cardPlay.Target));
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithAttackerAnim(DragonbornVisuals.BreathCardTrigger, Owner.Character.AttackAnimDelay)
            .BeforeDamage(() =>
            {
                DragonbornVisuals.PlayBreathCardImpact(target);
                return Task.CompletedTask;
            }).Execute(choiceContext);
        await ApplyBurnFromCardAsync(target, base.DynamicVars["DragonBurnPower"].IntValue);
        await ApplyStageBurnOnHitAsync(cardPlay.Target);
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Damage.UpgradeValueBy(2m);
        base.DynamicVars["DragonBurnPower"].UpgradeValueBy(1m);
    }
}

/// <summary>凝神蓄能：1费 获得 3（4）点龙裔能量；若已变身，下回合获得 2 点能量。[蓄能]</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_GATHER_ENERGY")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
public sealed class DragonbornGatherEnergy : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Charge;
    public override string PlaceholderArt => "bloodletting";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonEnergyPower>(3m) };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipEnergy });
    public DragonbornGatherEnergy() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await AddDragonEnergyAsync(base.DynamicVars["DragonEnergyPower"].IntValue);
        if (IsTransformed)
            await GrantNextTurnEnergyAsync(2);
    }

    protected override void OnUpgrade() => base.DynamicVars["DragonEnergyPower"].UpgradeValueBy(1m);
}
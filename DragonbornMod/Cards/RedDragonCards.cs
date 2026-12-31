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

/// <summary>红龙深深吸了口气：2费 稀有 保留；对所有敌人造成15（19）点伤害并施加5层灼烧。[红龙血脉][龙炎][灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_RED_DRAGON_BREATH")]
public sealed class DragonbornRedDragonBreath : DragonCard
{
    public override string ArtFile => "breath";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.DragonFlame | DragonLabel.Burn;
    public override string PlaceholderArt => "conflagration";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(15m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(5m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornRedDragonBreath() : base(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(base.CombatState!).WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        int layers = base.DynamicVars["DragonBurnPower"].IntValue;
        foreach (var e in base.CombatState!.HittableEnemies.ToList())
        {
            if (!e.IsAlive) continue;
            await ApplyBurnFromCardAsync(e, layers);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(4m);
}

/// <summary>苍穹俯冲：1费 造成9（12）点伤害；若拥有飞行则消耗1层飞行，对所有敌人再造成4（5）点伤害。[红龙血脉][飞行]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SKY_DIVE")]
public sealed class DragonbornSkyDive : DragonCard
{
    public override string ArtFile => "wings";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.Flight;
    public override string PlaceholderArt => "ashen_strike";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(9m, ValueProp.Move),
        new DamageVar("AoeDamage", 4m, ValueProp.Move)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipFlight });
    public DragonbornSkyDive() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        var me = base.Owner.Creature;
        bool hasFlight = DragonbornRules.GetFlight(me) > 0;
        if (hasFlight)
        {
            var flight = me.GetPower<DragonFlightPower>();
            if (flight != null) await PowerCmd.Decrement(flight);
        }
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target)
            .WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        if (hasFlight)
        {
            await DamageCmd.Attack(base.DynamicVars["AoeDamage"].BaseValue).FromCard(this, cardPlay)
                .TargetingAllOpponents(base.CombatState!).WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
        }
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars.Damage.UpgradeValueBy(3m);
        base.DynamicVars["AoeDamage"].UpgradeValueBy(1m);
    }
}

/// <summary>龙翼风暴：0费 普通；对所有敌人造成5（6）点伤害，并施加1层灼烧。[红龙血脉][灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_WING_STORM")]
public sealed class DragonbornWingStorm : DragonCard
{
    public override string ArtFile => "wings";
    public override DragonLabel Labels => DragonLabel.RedDragonBlood | DragonLabel.Burn;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(5m, ValueProp.Move),
        new PowerVar<DragonBurnPower>(1m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornWingStorm() : base(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner.Creature;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(base.CombatState!).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        int layers = base.DynamicVars["DragonBurnPower"].IntValue;
        foreach (var e in base.CombatState!.HittableEnemies.ToList())
        {
            if (!e.IsAlive) continue;
            await ApplyBurnFromCardAsync(e, layers);
        }
        await MarkBurnCardPlayedAsync();
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(1m);
}

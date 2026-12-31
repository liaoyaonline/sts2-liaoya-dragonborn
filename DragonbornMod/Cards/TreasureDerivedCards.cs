using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Pools;

namespace DragonbornMod.Cards;

/// <summary>蜂刺（蜂群术士·蜂巢衍生）：0 费攻击，保留+消耗；造成 2（4）点伤害。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_HIVE_STING")]
public sealed class TreasureHiveSting : CustomCardModel
{
    public TreasureHiveSting()
        : base(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy, false, false)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), Array.Empty<IHoverTip>());

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain, CardKeyword.Exhaust };

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(2m, ValueProp.Move)
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Target == null) return;
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
    }

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(2m);
}

/// <summary>新生（永世沙漏·时砂回潮衍生）：0 费技能，保留+消耗；抽 2（3）张牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_REBIRTH")]
public sealed class TreasureRebirthCard : CustomCardModel
{
    public TreasureRebirthCard()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), Array.Empty<IHoverTip>());

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain, CardKeyword.Exhaust };

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new CardsVar(2)
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (base.Owner == null) return;
        await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner);
    }

    protected override void OnUpgrade() => base.DynamicVars.Cards.UpgradeValueBy(1m);
}

/// <summary>仪式兽·冲撞（仪式兽·仪典衍生）：0 费攻击，保留+消耗；获得 1（2）点力量并对所有敌人造成 1（2）点伤害。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_CEREMONIAL_CHARGE")]
public sealed class TreasureCeremonialCharge : CustomCardModel
{
    public TreasureCeremonialCharge()
        : base(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies, false, false)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), Array.Empty<IHoverTip>());

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;

    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Retain, CardKeyword.Exhaust };

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<StrengthPower>(1m),
        new DamageVar(1m, ValueProp.Move)
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var me = base.Owner?.Creature;
        var state = base.CombatState;
        if (me == null || state == null) return;
        await PowerCmd.Apply<StrengthPower>(choiceContext, me, base.DynamicVars["StrengthPower"].IntValue, me, this);
        await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
            .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_blunt").Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["StrengthPower"].UpgradeValueBy(1m);
        base.DynamicVars.Damage.UpgradeValueBy(1m);
    }
}

/// <summary>灵魂异鱼·呼唤（灵魂异鱼·灵魂召唤衍生）：1 费技能（无保留、无消耗）；抽到时即释放：对随机敌人造成 6（9）点伤害并抽 1 张牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_SOUL_CALL")]
public sealed class TreasureSoulCall : CustomCardModel
{
    public TreasureSoulCall()
        : base(1, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), Array.Empty<IHoverTip>());

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DamageVar(6m, ValueProp.Move)
    };

    protected override void OnUpgrade() => base.DynamicVars.Damage.UpgradeValueBy(3m);

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var owner = base.Owner;
        var state = base.CombatState;
        if (owner == null || state == null) return;
        var enemies = state.HittableEnemies.Where(e => e.IsAlive).ToList();
        if (enemies.Count > 0)
        {
            var target = enemies[DragonbornTreasure.RandomIndex(enemies.Count, owner)];
            await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue).FromCard(this, cardPlay)
                .Targeting(target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
        }
        await CardPileCmd.Draw(choiceContext, 1, owner);
    }

    /// <summary>抽到时即释放。</summary>
    public override async Task AfterCardDrawnEarly(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (!ReferenceEquals(card, this)) return;
        var owner = base.Owner;
        if (owner?.Creature == null || !owner.Creature.IsAlive) return;
        if (base.CombatState == null) return;
        await CardCmd.AutoPlay(choiceContext, this, null);
    }
}

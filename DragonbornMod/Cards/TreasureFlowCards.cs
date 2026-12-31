using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>
/// 巢穴效应：技能牌（稀有），未升级 1 费、升级后 0 费；消耗，使用后财宝堆中所有财宝卡升级（只改变费用，不改变其他效果）。
/// </summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_HIVE_EFFECT")]
public sealed class DragonbornHiveEffect : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "demon_form";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipTreasure });
    public DragonbornHiveEffect()
        : base(TreasureFlowConfig.TemperingCost, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        int upgraded = DragonbornTreasure.For(base.Owner).UpgradeAllHeap();
        ModEntry.Logger.Info($"hive effect upgraded {upgraded} heap card(s)");
        if (DragonbornTreasure.For(base.Owner).Heap.Count == 0)
            DragonbornTreasure.NotifyHeapEmpty(me);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-TreasureFlowConfig.TemperingUpgradeCostReduction);
}

/// <summary>
/// 搜刮战场：技能牌；从消耗堆中最多 3 张财宝卡中选择 1 张加入手牌，并将其 2 份复制放入财宝堆。
/// 消耗堆没有财宝卡时不可使用；只有 1 张时直接获取；只有 2 张时只显示 2 张。复制品保留原卡升级状态。
/// </summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SCOUR_BATTLEFIELD")]
public sealed class DragonbornScourBattlefield : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "battle_trance";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("Copies", TreasureFlowConfig.RecoveryCopies)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipTreasure });
    protected override bool IsPlayable =>
        base.Owner != null && PileType.Exhaust.GetPile(base.Owner).Cards.Any(c => c is MonsterTreasureCard);

    public DragonbornScourBattlefield()
        : base(TreasureFlowConfig.RecoveryCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        var exhaustPile = PileType.Exhaust.GetPile(base.Owner);
        var candidates = exhaustPile.Cards.Where(c => c is MonsterTreasureCard).ToList();
        if (candidates.Count == 0)
        {
            ModEntry.Logger.Info("scour battlefield: no treasure card in exhaust pile");
            return;
        }
        CardModel? selected;
        if (candidates.Count == 1)
        {
            selected = candidates[0];
        }
        else
        {
            var allowed = candidates.Take(3).ToList();
            var allowedSet = new HashSet<CardModel>(allowed);
            var prefs = new CardSelectorPrefs(new LocString("cards", "DRAGONBORN_SCOUR_BATTLEFIELD.selection"), 1)
            {
                Cancelable = true
            };
            selected = (await CardSelectCmd.FromCombatPile(
                choiceContext,
                exhaustPile,
                base.Owner,
                prefs,
                c => allowedSet.Contains(c))).FirstOrDefault();
            if (selected == null) return;
        }

        bool upgraded = selected.IsUpgraded;
        string cardEntry = selected.Id.Entry;
        await CardPileCmd.Add(selected, PileType.Hand);

        int copies = Math.Max(1, base.DynamicVars["Copies"].IntValue);
        for (int i = 0; i < copies; i++)
            DragonbornTreasure.For(base.Owner).AddHeapEntry(cardEntry, upgraded);
        ModEntry.Logger.Info($"scour battlefield returned {cardEntry} (upgraded={upgraded}) and copied {copies} to heap");
    }

    protected override void OnUpgrade()
        => base.DynamicVars["Copies"].UpgradeValueBy(TreasureFlowConfig.RecoveryUpgradeCopies);
}

/// <summary>
/// 财宝馈赠：技能牌，1 费；从财宝堆抽取 1 张财宝卡放入手牌，并获得其升级版 1 张；
/// 升级后改为获得升级版 2 张。原卡从财宝堆移除。
/// </summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TREASURE_BOUNTY")]
public sealed class DragonbornTreasureBounty : DragonCard
{
    public override string ArtFile => "pact";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "cascade";
    protected override IEnumerable<DynamicVar> CanonicalVars
    {
        get
        {
            int draw = TreasureFlowConfig.BountyDrawCount;
            int copies = TreasureFlowConfig.BountyUpgradedCopies;
            return new DynamicVar[]
            {
                new DynamicVar("DrawCount", draw),
                new DynamicVar("UpgradedCopies", copies),
                new DynamicVar("Total", draw * (1 + copies))
            };
        }
    }
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipTreasure });
    protected override bool IsPlayable
    {
        get
        {
            return base.Owner != null && DragonbornTreasure.For(base.Owner).Heap.Count > 0;
        }
    }

    public DragonbornTreasureBounty()
        : base(TreasureFlowConfig.BountyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        if (DragonbornTreasure.For(base.Owner).Heap.Count == 0)
        {
            DragonbornTreasure.NotifyHeapEmpty(me);
            return;
        }
        int draw = Math.Max(1, TreasureFlowConfig.BountyDrawCount);
        int copies = Math.Max(0, base.DynamicVars["UpgradedCopies"].IntValue);
        var cards = new List<CardModel>();
        for (int d = 0; d < draw; d++)
        {
            var entry = DragonbornTreasure.For(base.Owner).TakeRandomEntry();
            if (!entry.HasValue)
            {
                if (d == 0) DragonbornTreasure.NotifyHeapEmpty(me);
                break;
            }
            var original = DragonbornTreasure.CreateTreasureCard(base.Owner, entry.Value.CardEntry, entry.Value.Upgraded);
            if (original != null) cards.Add(original);
            for (int c = 0; c < copies; c++)
            {
                var copy = DragonbornTreasure.CreateTreasureCard(base.Owner, entry.Value.CardEntry, true);
                if (copy != null) cards.Add(copy);
            }
        }
        if (cards.Count == 0)
        {
            ModEntry.Logger.Info("treasure bounty created no cards");
            return;
        }
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, base.Owner);
        await DragonbornRules.NotifyTreasureTakenAsync(me, choiceContext, cards.Count);
    }

    protected override void OnUpgrade()
        => base.DynamicVars["UpgradedCopies"].UpgradeValueBy(TreasureFlowConfig.BountyUpgradeCopies);
}

/// <summary>
/// 财宝共鸣：能力牌；每回合开始时随机自动使用财宝堆中的一张财宝卡，不支付费用、目标随机；
/// 使用后消耗进入消耗堆；财宝堆为空时跳过并提示。升级后费用降低（占位配置）。
/// </summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_TREASURE_RESONANCE")]
public sealed class DragonbornTreasureResonance : DragonCard
{
    public override string ArtFile => "roar";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("CardsPerTurn", TreasureFlowConfig.ResonanceCardsPerTurn)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipTreasure });
    public DragonbornTreasureResonance()
        : base(TreasureFlowConfig.ResonanceCost, CardType.Power, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<TreasureResonancePower>(
            choiceContext,
            base.Owner.Creature,
            TreasureFlowConfig.ResonancePowerStacks,
            base.Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-TreasureFlowConfig.ResonanceUpgradeCostReduction);
}

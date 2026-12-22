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
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>
/// 巢穴效应：技能牌（稀有），未升级 1 费、升级后 0 费；消耗，使用后财宝堆中所有财宝卡升级（只改变费用，不改变其他效果）。
/// </summary>
public sealed class DragonbornHiveEffect : DragonCard
{
    public override string ArtFile => "throne";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "demon_form";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornHiveEffect()
        : base(TreasureFlowConfig.TemperingCost, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        int upgraded = DragonbornTreasure.UpgradeAllHeap();
        Log.Info($"[DragonbornMod] hive effect upgraded {upgraded} heap card(s)");
        if (DragonbornTreasure.Heap.Count == 0)
            DragonbornTreasure.NotifyHeapEmpty(me);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-TreasureFlowConfig.TemperingUpgradeCostReduction);
}

/// <summary>
/// 索取财宝：技能牌，0 费；选择一名敌人，获取其怪物专属财宝卡并放入手牌。
/// 升级后额外将这张财宝卡升级后再放入手牌。不影响该次对战的卡牌掉落。不消耗，可重复使用。
/// </summary>
public sealed class DragonbornClaimTreasure : DragonCard
{
    public override string ArtFile => "vassal";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "dominate";
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    public DragonbornClaimTreasure()
        : base(TreasureFlowConfig.ClaimCost, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target);
        if (!TryGetMe(out var me)) return;
        string? entry = DragonbornTreasure.GetMonsterTreasureEntry(cardPlay.Target);
        if (entry == null)
        {
            DragonbornTreasure.NotifyNoMonsterTreasure(me);
            Log.Info("[DragonbornMod] claim treasure target has no mapped treasure card");
            return;
        }
        bool upgradeCard = base.IsUpgraded && TreasureFlowConfig.ClaimUpgradeCard;
        var card = DragonbornTreasure.CreateTreasureCard(base.Owner, entry, upgradeCard);
        if (card == null)
        {
            Log.Warn("[DragonbornMod] claim treasure failed to create card: " + entry);
            return;
        }
        await CardPileCmd.AddGeneratedCardsToCombat(new[] { card }, PileType.Hand, base.Owner);
    }

    protected override void OnUpgrade()
    {
        // 升级效果通过 IsUpgraded 与配置读取：获取的财宝卡升级后再放入手牌，费用不变。
    }
}

/// <summary>
/// 搜刮战场：技能牌；选择消耗堆中的一张财宝卡，将其移入手牌，并复制配置数量（默认 2，升级后 3）放入财宝堆。
/// 复制品保留原卡升级状态。若消耗堆中没有财宝卡，此牌不可使用。不消耗，可重复使用。
/// </summary>
public sealed class DragonbornScourBattlefield : DragonCard
{
    public override string ArtFile => "energy";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "battle_trance";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("Copies", TreasureFlowConfig.RecoveryCopies)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    protected override bool IsPlayable =>
        base.Owner != null && PileType.Exhaust.GetPile(base.Owner).Cards.Any(c => c is MonsterTreasureCard);

    public DragonbornScourBattlefield()
        : base(TreasureFlowConfig.RecoveryCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        var exhaustPile = PileType.Exhaust.GetPile(base.Owner);
        if (!exhaustPile.Cards.Any(c => c is MonsterTreasureCard))
        {
            Log.Info("[DragonbornMod] scour battlefield: no treasure card in exhaust pile");
            return;
        }
        var prefs = new CardSelectorPrefs(new LocString("cards", "DRAGONBORN_SCOUR_BATTLEFIELD.selection"), 1)
        {
            Cancelable = true
        };
        var selected = (await CardSelectCmd.FromCombatPile(
            choiceContext,
            exhaustPile,
            base.Owner,
            prefs,
            c => c is MonsterTreasureCard)).FirstOrDefault();
        if (selected == null) return;

        bool upgraded = selected.IsUpgraded;
        string cardEntry = selected.Id.Entry;
        await CardPileCmd.Add(selected, PileType.Hand);

        int copies = Math.Max(1, base.DynamicVars["Copies"].IntValue);
        for (int i = 0; i < copies; i++)
            DragonbornTreasure.AddHeapEntry(cardEntry, upgraded);
        await DragonbornRules.NotifyHoardStoredAsync(me, copies);
        Log.Info($"[DragonbornMod] scour battlefield returned {cardEntry} (upgraded={upgraded}) and copied {copies} to heap");
    }

    protected override void OnUpgrade()
        => base.DynamicVars["Copies"].UpgradeValueBy(TreasureFlowConfig.RecoveryUpgradeCopies);
}

/// <summary>
/// 财宝馈赠：技能牌，1 费；从财宝堆随机抽取财宝卡，并复制升级版本置入手牌；原卡从财宝堆移除。
/// 升级后费用降低（占位配置）。不消耗，可重复使用。
/// </summary>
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
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    protected override bool IsPlayable => base.Owner != null && DragonbornTreasure.Heap.Count > 0;

    public DragonbornTreasureBounty()
        : base(TreasureFlowConfig.BountyCost, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        if (DragonbornTreasure.Heap.Count == 0)
        {
            DragonbornTreasure.NotifyHeapEmpty(me);
            return;
        }
        int draw = Math.Max(1, TreasureFlowConfig.BountyDrawCount);
        int copies = Math.Max(0, TreasureFlowConfig.BountyUpgradedCopies);
        var cards = new List<CardModel>();
        for (int d = 0; d < draw; d++)
        {
            var entry = DragonbornTreasure.TakeRandomEntry();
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
            Log.Info("[DragonbornMod] treasure bounty created no cards");
            return;
        }
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, base.Owner);
        await DragonbornRules.NotifyTreasureTakenAsync(me, choiceContext);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-TreasureFlowConfig.BountyUpgradeCostReduction);
}

/// <summary>
/// 献宝淬身：技能牌；选择消耗财宝堆中的一张财宝卡（移入本场消耗堆），龙裔获得力量与敏捷。
/// 升级后力量与敏捷提高。不消耗，可重复使用。
/// </summary>
public sealed class DragonbornOfferingOfPower : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "bloodletting";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<StrengthPower>(TreasureFlowConfig.OfferingStrength),
        new PowerVar<DexterityPower>(TreasureFlowConfig.OfferingDexterity)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    protected override bool IsPlayable => base.Owner != null && DragonbornTreasure.Heap.Count > 0;

    public DragonbornOfferingOfPower()
        : base(TreasureFlowConfig.OfferingCost, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        var snapshot = DragonbornTreasure.Heap.ToList();
        if (snapshot.Count == 0)
        {
            DragonbornTreasure.NotifyHeapEmpty(me);
            return;
        }

        var display = new List<CardModel>();
        var map = new List<int>();
        for (int i = 0; i < snapshot.Count; i++)
        {
            var model = DragonbornTreasure.GetDisplayModel(snapshot[i], base.Owner);
            if (model == null) continue;
            display.Add(model);
            map.Add(i);
        }
        if (display.Count == 0)
        {
            DragonbornTreasure.NotifyHeapEmpty(me);
            return;
        }

        var prefs = new CardSelectorPrefs(new LocString("cards", "DRAGONBORN_OFFERING_OF_POWER.selection"), 1)
        {
            Cancelable = true
        };
        var selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, display, base.Owner, prefs)).FirstOrDefault();
        if (selected == null) return;
        int displayIndex = display.IndexOf(selected);
        if (displayIndex < 0 || displayIndex >= map.Count) return;
        int heapIndex = map[displayIndex];
        if (heapIndex < 0 || heapIndex >= snapshot.Count) return;

        var chosenEntry = snapshot[heapIndex];
        if (!DragonbornTreasure.RemoveHeapEntryAt(heapIndex)) return;

        var consumed = DragonbornTreasure.CreateTreasureCard(base.Owner, chosenEntry.CardEntry, chosenEntry.Upgraded);
        if (consumed != null)
        {
            try { await CardCmd.Exhaust(choiceContext, consumed); }
            catch (Exception e) { Log.Warn("[DragonbornMod] offering exhaust failed: " + e.Message); }
        }

        await PowerCmd.Apply<StrengthPower>(choiceContext, me, base.DynamicVars["StrengthPower"].IntValue, me, this);
        await PowerCmd.Apply<DexterityPower>(choiceContext, me, base.DynamicVars["DexterityPower"].IntValue, me, this);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["StrengthPower"].UpgradeValueBy(TreasureFlowConfig.OfferingUpgradeStatBonus);
        base.DynamicVars["DexterityPower"].UpgradeValueBy(TreasureFlowConfig.OfferingUpgradeStatBonus);
    }
}

/// <summary>
/// 财宝共鸣：能力牌；每回合开始时随机自动使用财宝堆中的一张财宝卡，不支付费用、目标随机；
/// 使用后消耗进入消耗堆；财宝堆为空时跳过并提示。升级后费用降低（占位配置）。
/// </summary>
public sealed class DragonbornTreasureResonance : DragonCard
{
    public override string ArtFile => "roar";
    public override DragonLabel Labels => DragonLabel.Treasure;
    public override string PlaceholderArt => "crimson_mantle";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("CardsPerTurn", TreasureFlowConfig.ResonanceCardsPerTurn)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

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
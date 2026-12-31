using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>蜂群术士·蜂巢：每回合开始将 Amount 张「蜂刺」加入手牌；升级后产出的蜂刺为升级版。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_HIVE_SWARM_POWER")]
public sealed class TreasureHivePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    private bool _upgraded;

    public void MarkUpgraded() => _upgraded = true;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive || Amount <= 0) return;
        var state = Owner.CombatState;
        if (state == null) return;
        int count = Math.Max(1, (int)Amount);
        for (int i = 0; i < count; i++)
        {
            var card = state.CreateCard(ModelDb.Card<TreasureHiveSting>(), player);
            if (card == null) continue;
            if (_upgraded) DragonbornTreasure.UpgradeCard(card);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        }
    }
}

/// <summary>仪式兽·仪典：每回合开始将 Amount 张「仪式兽·冲撞」加入手牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_RITUAL_BEAST_POWER")]
public sealed class TreasureRitualBeastPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "ritual_power";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive || Amount <= 0) return;
        var state = Owner.CombatState;
        if (state == null) return;
        int count = Math.Max(1, (int)Amount);
        for (int i = 0; i < count; i++)
        {
            var card = state.CreateCard(ModelDb.Card<TreasureCeremonialCharge>(), player);
            if (card == null) continue;
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        }
    }
}

/// <summary>灵魂异鱼·灵魂召唤：每回合开始将 Amount 张「灵魂异鱼·呼唤」加入抽牌堆。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_SOUL_SUMMON_POWER")]
public sealed class TreasureSoulSummonPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "soulbound_power";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive || Amount <= 0) return;
        var state = Owner.CombatState;
        if (state == null) return;
        int count = Math.Max(1, (int)Amount);
        for (int i = 0; i < count; i++)
        {
            var card = state.CreateCard(ModelDb.Card<TreasureSoulCall>(), player);
            if (card == null) continue;
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player);
        }
    }
}

/// <summary>永世沙漏·时砂回潮：每打出 6 张牌，将 1 张「新生」加入手牌（每层独立计数）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_REBIRTH_POWER")]
public sealed class TreasureRebirthPower : DragonPower
{
    public const int CardsPerTrigger = 6;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "encore_power";

    private int _played;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!Owner.IsAlive || Amount <= 0) return;
        if (cardPlay.Card == null || cardPlay.Player?.Creature != Owner) return;
        _played++;
        if (_played < CardsPerTrigger) return;
        _played -= CardsPerTrigger;
        var player = Owner.Player;
        var state = Owner.CombatState;
        if (player == null || state == null) return;
        Flash();
        var card = state.CreateCard(ModelDb.Card<TreasureRebirthCard>(), player);
        if (card == null) return;
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
    }
}

/// <summary>女王威仪：每回合按抽牌顺序，前 3×Amount 张抽到的牌本回合费用 -1。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_QUEEN_DRAW_POWER")]
public sealed class TreasureQueenDrawPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demesne_power";

    private int _drawnThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        _drawnThisTurn = 0;
        return Task.CompletedTask;
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (!Owner.IsAlive || Amount <= 0 || card == null) return Task.CompletedTask;
        if (card.Owner?.Creature != Owner) return Task.CompletedTask;
        int limit = 3 * Math.Max(1, (int)Amount);
        if (_drawnThisTurn >= limit) return Task.CompletedTask;
        if (card.EnergyCost.CostsX) return Task.CompletedTask;
        _drawnThisTurn++;
        card.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        return Task.CompletedTask;
    }
}

/// <summary>
/// 鬼祟珊瑚群·珊瑚盔甲：本回合内失去的生命不超过 Amount 点；多次使用不叠加（取更严格的上限）；下个玩家回合开始时移除。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_SHELL_TURN_POWER")]
public sealed class TreasureShellPower : DragonPower
{
    private sealed class Data
    {
        public decimal Lost;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string PlaceholderIcon => "hardened_shell_power";

    protected override object InitInternalData() => new Data();

    public override int DisplayAmount => (int)Math.Max(0m, (decimal)Amount - GetInternalData<Data>().Lost);

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }

    public override decimal ModifyHpLostBeforeOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner || amount <= 0m) return amount;
        if (timing == DamagePreviewTiming.Poison) return Math.Min(amount, Amount);
        return Math.Min(amount, Math.Max(0m, (decimal)Amount - GetInternalData<Data>().Lost));
    }

    public override Task AfterModifyingHpLostBeforeOsty()
    {
        Flash();
        return Task.CompletedTask;
    }

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || result.WasFullyBlocked) return Task.CompletedTask;
        var d = GetInternalData<Data>();
        d.Lost += (decimal)result.UnblockedDamage;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }
}

/// <summary>实验体·天罚：每 4 个玩家回合，获得 1 层天罚（NemesisPower）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_NEMESIS_TIMER_POWER")]
public sealed class TreasureNemesisTimerPower : DragonPower
{
    public const int TurnsPerCharge = 4;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "nemesis_power";

    private int _turns;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive || Amount <= 0) return;
        _turns++;
        if (_turns < TurnsPerCharge) return;
        _turns = 0;
        Flash();
        await PowerCmd.Apply<NemesisPower>(DragonbornRules.Ctx(), Owner, 1, Owner, null);
    }
}

/// <summary>瀑布巨兽·瀑布蒸汽：4 回合后对所有敌人造成伤害；每打出一张攻击牌，伤害 +3。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_WATERFALL_DELAY_POWER")]
public sealed class TreasureWaterfallDelayedPower : DragonPower
{
    public const int BonusPerAttack = 3;

    private sealed class Data
    {
        public int TurnsLeft = 4;
        public int BaseDamage = 40;
        public int Bonus;
        public bool SkipFirstEnd = true;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "hailstorm_power";

    protected override object InitInternalData() => new Data();

    public void Configure(int baseDamage)
    {
        GetInternalData<Data>().BaseDamage = baseDamage;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!Owner.IsAlive || Amount <= 0) return Task.CompletedTask;
        if (cardPlay.Card == null || cardPlay.Player?.Creature != Owner) return Task.CompletedTask;
        if (cardPlay.Card.Type != CardType.Attack) return Task.CompletedTask;
        GetInternalData<Data>().Bonus += BonusPerAttack;
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        var d = GetInternalData<Data>();
        if (d.SkipFirstEnd)
        {
            d.SkipFirstEnd = false;
            return;
        }
        d.TurnsLeft--;
        if (d.TurnsLeft > 0) return;
        var state = Owner.CombatState;
        if (state != null)
        {
            int dmg = d.BaseDamage + d.Bonus;
            Flash();
            await CreatureCmd.Damage(choiceContext, state.HittableEnemies, dmg, ValueProp.Unpowered, Owner);
        }
        await PowerCmd.Remove(this);
    }
}

/// <summary>下回合开始时，将指定财宝卡从消耗堆召回手牌（消耗堆里没有则不生效）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_RECALL_POWER")]
public sealed class TreasureRecallPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "rebound_power";

    private readonly List<string> _entries = new();

    public void AddEntry(string monsterEntry)
    {
        if (!string.IsNullOrEmpty(monsterEntry)) _entries.Add(monsterEntry);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive) return;
        var entries = _entries.ToList();
        var pile = PileType.Exhaust.GetPile(player);
        var recalls = new List<CardModel>();
        if (pile != null)
        {
            foreach (string entry in entries)
            {
                string id = entry.StartsWith("TREASURE_", StringComparison.OrdinalIgnoreCase) ? entry : "TREASURE_" + entry;
                var card = pile.Cards.FirstOrDefault(c => string.Equals(c.Id.Entry, id, StringComparison.OrdinalIgnoreCase));
                if (card != null) recalls.Add(card);
            }
        }
        await PowerCmd.Remove(this);
        foreach (var card in recalls)
        {
            Flash();
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }
}

/// <summary>同族神官·宝珠铸言：每当对敌人施加负面效果时，获得 Amount 点格挡并抽 1 张牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_KIN_PRIEST_DEBUFF_POWER")]
public sealed class TreasureKinPriestDebuffPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "vicious_power";

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (!Owner.IsAlive || Amount <= 0 || power == null) return;
        if (amount <= 0m) return;
        if (applier != Owner) return;
        if (power.Owner == null || !power.Owner.IsEnemy) return;
        if (power.Type != PowerType.Debuff) return;
        var player = Owner.Player;
        if (player == null) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
        await CardPileCmd.Draw(choiceContext, 1, player);
    }
}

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
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>方阵调律：N 个回合后获得力量（跳过打出的当回合结束）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_DELAYED_STRENGTH_POWER")]
public sealed class TreasureDelayedStrengthPower : DragonPower
{
    private sealed class Data
    {
        public int TurnsLeft;
        public int Strength;
        public bool SkipFirstEnd = true;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "ritual_power";

    protected override object InitInternalData() => new Data();

    public void Configure(int strength, int turns)
    {
        var d = GetInternalData<Data>();
        d.Strength = strength;
        d.TurnsLeft = Math.Max(1, turns);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0) return;
        var d = GetInternalData<Data>();
        if (d.SkipFirstEnd)
        {
            d.SkipFirstEnd = false;
            return;
        }
        d.TurnsLeft--;
        if (d.TurnsLeft > 0) return;
        Flash();
        if (Owner.IsAlive && d.Strength > 0)
            await PowerCmd.Apply<StrengthPower>(DragonbornRules.Ctx(), Owner, d.Strength, Owner, null);
        await PowerCmd.Remove(this);
    }
}

/// <summary>每回合结束时获得 StrengthPerTurn 点力量，持续 Turns 回合（仪式图标）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_RITUAL_TURNS_POWER")]
public sealed class TreasureRitualTurnsPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "ritual_power";

    private int _strengthPerTurn;
    private int _turnsLeft;
    private bool _configured;

    public override int DisplayAmount => _configured ? Math.Max(0, _turnsLeft) : base.DisplayAmount;

    public void Configure(int strengthPerTurn, int turns)
    {
        _strengthPerTurn = strengthPerTurn;
        _turnsLeft = turns;
        _configured = true;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        if (!_configured)
        {
            _strengthPerTurn = Math.Max(1, (int)Amount);
            _turnsLeft = 3;
            _configured = true;
        }
        if (_turnsLeft <= 0)
        {
            await PowerCmd.Remove(this);
            return;
        }
        Flash();
        if (Owner.IsAlive && _strengthPerTurn != 0)
            await PowerCmd.Apply<StrengthPower>(DragonbornRules.Ctx(), Owner, _strengthPerTurn, Owner, null);
        _turnsLeft--;
        if (_turnsLeft <= 0) await PowerCmd.Remove(this);
        else InvokeDisplayAmountChanged();
    }
}

/// <summary>饥饿：任意敌人死亡（不要求由你击杀、不限次数）后获得 Amount 点力量。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_KILL_STRENGTH_POWER")]
public sealed class TreasureKillStrengthPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "ravenous_power";

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || creature == null || Owner == null || !Owner.IsAlive || Amount <= 0) return;
        if (!creature.IsEnemy || creature.IsSecondaryEnemy) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(DragonbornRules.Ctx(), Owner, Amount, Owner, null);
    }
}

/// <summary>潜入地道：下回合开始时获得格挡。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_NEXT_TURN_BLOCK_POWER")]
public sealed class TreasureNextTurnBlockPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string PlaceholderIcon => "blur_power";

    private int _block;

    public void Configure(int block) => _block = block;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive) return;
        int block = _block;
        await PowerCmd.Remove(this);
        if (block > 0)
        {
            Flash();
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Move, null);
        }
    }
}

/// <summary>幻躯承伤：本回合每次受到的攻击伤害减少 Amount（下个玩家回合开始时移除）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_TURN_ATTACK_REDUCTION_POWER")]
public sealed class TreasureTurnAttackReductionPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flutter_power";

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || amount <= 0m || !props.IsPoweredAttack()) return 0m;
        return -Math.Min(Amount, amount);
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        // 持续到下一个龙裔回合开始（覆盖敌方回合），到点时移除。
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }
}

/// <summary>活雾弥漫：每回合第一张打出的技能牌费用 -Amount。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_FIRST_SKILL_DISCOUNT_POWER")]
public sealed class TreasureFirstSkillDiscountPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "smoggy_power";

    private bool _usedThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        _usedThisTurn = false;
        return Task.CompletedTask;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (_usedThisTurn || card == null || Owner == null || card.Owner?.Creature != Owner) return false;
        if (card.Type != CardType.Skill || originalCost <= 0m) return false;
        modifiedCost = Math.Max(0m, originalCost - Math.Max(1, Amount));
        return true;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card != null && cardPlay.Card.Owner?.Creature == Owner && cardPlay.Card.Type == CardType.Skill)
            _usedThisTurn = true;
        return Task.CompletedTask;
    }
}

/// <summary>流电护盾：每打出一张能力牌（不含提供此能力的那张牌本身）获得 Amount 点格挡。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_POWER_BLOCK_POWER")]
public sealed class TreasurePowerBlockPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demesne_power";

    private string? _sourceEntry;

    public void Configure(CardModel? source) => _sourceEntry = source?.Id?.Entry;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player?.Creature != Owner || Owner == null || !Owner.IsAlive || Amount <= 0) return;
        var card = cardPlay.Card;
        if (card == null || card.Type != CardType.Power) return;
        // 自身不触发（按条目比较，避免引用不一致导致自身多算一次）。
        if (string.Equals(card.Id?.Entry, _sourceEntry, StringComparison.Ordinal)) return;
        Flash();
        ModEntry.Logger.Info($"power block: card={card.Id?.Entry} amount={Amount}");
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Move, null);
    }
}

/// <summary>暗誓骑士：本场战斗中每打出一张能力牌获得 Amount 点力量（当前这张牌本身由卡面直接结算）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_POWER_STRENGTH_POWER")]
public sealed class TreasurePowerStrengthPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "enrage_power";

    private string? _sourceEntry;

    public void Configure(CardModel? source) => _sourceEntry = source?.Id?.Entry;

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player?.Creature != Owner || Owner == null || !Owner.IsAlive || Amount <= 0) return;
        var card = cardPlay.Card;
        if (card == null || card.Type != CardType.Power) return;
        if (string.Equals(card.Id?.Entry, _sourceEntry, StringComparison.Ordinal)) return;
        Flash();
        ModEntry.Logger.Info($"power strength: card={card.Id?.Entry} amount={Amount}");
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, card);
    }
}

/// <summary>机核：3 个回合内没有损失生命值（临时生命减少不算），第 3 个回合结束时获得力量与敏捷；期间生命值降低则直接失效。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_NO_DAMAGE_TIMER_POWER")]
public sealed class TreasureNoDamageTimerPower : DragonPower
{
    public const int TotalTurns = 3;

    private sealed class Data
    {
        public int Turns;
        public int Strength;
        public int Dexterity;
        public bool Done;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "battleworn_dummy_time_limit_power";

    protected override object InitInternalData() => new Data();

    public override int DisplayAmount => Math.Max(0, TotalTurns - GetInternalData<Data>().Turns);

    public void Configure(int strength, int dexterity)
    {
        var d = GetInternalData<Data>();
        d.Strength = strength;
        d.Dexterity = dexterity;
    }

    public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (creature != Owner || delta >= 0m) return;
        var d = GetInternalData<Data>();
        if (d.Done) return;
        d.Done = true;
        Flash();
        await PowerCmd.Remove(this);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        var d = GetInternalData<Data>();
        if (d.Done) return;
        d.Turns++;
        if (d.Turns < TotalTurns)
        {
            InvokeDisplayAmountChanged();
            return;
        }
        d.Done = true;
        Flash();
        var ctx = DragonbornRules.Ctx();
        if (Owner.IsAlive)
        {
            if (d.Strength > 0) await PowerCmd.Apply<StrengthPower>(ctx, Owner, d.Strength, Owner, null);
            if (d.Dexterity > 0) await PowerCmd.Apply<DexterityPower>(ctx, Owner, d.Dexterity, Owner, null);
        }
        await PowerCmd.Remove(this);
    }
}

/// <summary>虚无回手：本回合打出的牌进入消耗堆后，下个玩家回合开始时回到手牌；手牌满 10 张则进入弃牌堆。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_RETURN_FROM_EXHAUST_POWER")]
public sealed class TreasureReturnFromExhaustPower : DragonPower
{
    public const int HandLimit = 10;

    // 不再作为可见关键词/状态显示（只是回手机制的内部挂载）
    protected override bool IsVisibleInternal => false;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "rebound_power";
    public override bool ShouldPlayVfx => false;
    public override int DisplayAmount => 0;

    private readonly List<CardModel> _cards = new();

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        // MemberwiseClone 共享引用字段，这里无需复制内容（战斗内独立实例），仅保守处理
    }

    public void AddCard(CardModel card)
    {
        if (card == null || _cards.Contains(card)) return;
        _cards.Add(card);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player) return;
        var cards = _cards.ToList();
        _cards.Clear();
        var exhaust = PileType.Exhaust.GetPile(player);
        var hand = PileType.Hand.GetPile(player);
        foreach (var card in cards)
        {
            if (card == null || exhaust == null) continue;
            if (!exhaust.Cards.Contains(card)) continue;
            bool handFull = hand != null && hand.Cards.Count >= HandLimit;
            Flash();
            await CardPileCmd.Add(card, handFull ? PileType.Discard : PileType.Hand);
        }
        if (_cards.Count == 0) await PowerCmd.Remove(this);
    }
}

/// <summary>藤蔓绊缚：本回合所有攻击牌费用 -Amount（回合结束移除）。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_ATTACK_DISCOUNT_POWER")]
public sealed class TreasureAttackDiscountPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "borrowed_time_power";

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card == null || Owner == null || card.Owner?.Creature != Owner) return false;
        if (card.Type != CardType.Attack || originalCost <= 0m) return false;
        modifiedCost = Math.Max(0m, originalCost - Math.Max(1, Amount));
        return true;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }
}

/// <summary>蜷身（玩家侧）：第一次受到伤害时获得相当于层数的格挡，然后移除。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_CURL_UP_POWER")]
public sealed class TreasureCurlUpPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "curl_up_power";

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || !Owner.IsAlive || Amount <= 0) return;
        if (result == null || result.UnblockedDamage <= 0) return;
        int block = Amount;
        Flash();
        await PowerCmd.Remove(this);
        await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
    }
}

/// <summary>产卵护巢：每回合开始时将 Amount 张「直飞产卵虫」·产卵护巢加入手牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_OVIPOPTER_SPAWN_POWER")]
public sealed class TreasureOvipopterSpawnPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || !Owner.IsAlive || Amount <= 0) return;
        var state = Owner.CombatState;
        if (state == null) return;
        int count = Math.Max(1, (int)Amount);
        for (int i = 0; i < count; i++)
        {
            var card = state.CreateCard(ModelDb.Card<TreasureToughEgg>(), player);
            if (card == null) continue;
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        }
    }
}

/// <summary>贼手顺取（仅状态图标）：标记本场战斗结束后会获得随机药水与一次额外三选一卡牌奖励；实际发放在补丁里按财宝状态标记处理。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_HOPPER_REWARD_POWER")]
public sealed class TreasureHopperRewardPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "machine_learning_power";
    public override bool ShouldPlayVfx => false;
}

/// <summary>组装师仆从：玩家侧机器人仆从，每回合结束时按原版怪物 AI 行动一次；敌人攻击玩家时改由仆从承受。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_ROBOT_MINION_POWER")]
public sealed class TreasureRobotMinionPower : DragonPower
{
    private const decimal GuardBlock = 15m;
    private const decimal StabDamage = 11m;
    private const decimal ZapDamage = 14m;
    private const decimal ZapStrengthGain = 2m;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string PlaceholderIcon => "minion_power";
    public override bool ShouldPlayVfx => false;

    public override Creature? ModifyPreBlockDamageTarget(Creature originalTarget, Creature? target, decimal amount, ValueProp props, Creature? dealer)
    {
        if (Owner == null || Owner.IsDead) return target;
        var master = Owner.PetOwner?.Creature;
        if (master == null || originalTarget != master) return target;
        if (!props.IsPoweredAttack()) return target;
        // 龙裔拥有格挡时，敌人优先攻击龙裔本人；没有格挡时由仆从代为承受。
        if (master.Block > 0) return target;
        return Owner;
    }

    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
    {
        if (creature == Owner) return true;
        return base.ShouldCreatureBeRemovedFromCombatAfterDeath(creature);
    }

    public override bool ShouldPowerBeRemovedAfterOwnerDeath() => true;

    /// <summary>
    /// 玩家回合结束时，机器人仆从按自身类型行动一次（不使用原版怪物 PerformMove，
    /// 因为那套逻辑固定以玩家为攻击目标）。数量与原版怪物非进阶数值一致：
    /// 守护机器人给召唤者 15 格挡；戳刺机器人造成 11 点伤害并施加 1 层虚弱/脆弱（此处取原版的脆弱）；
    /// 电击机器人造成 14 点伤害，并于每回合结束获得 2 点力量（对应原版 HighVoltagePower）。
    /// </summary>
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        if (Owner == null || !Owner.IsAlive || Owner.Monster == null) return;
        var state = Owner.CombatState;
        if (state == null) return;
        try
        {
            if (Owner.Monster is Guardbot)
            {
                var master = Owner.PetOwner?.Creature;
                if (master != null && master.IsAlive)
                {
                    Flash();
                    await CreatureCmd.GainBlock(master, GuardBlock, ValueProp.Unpowered, null);
                }
                return;
            }

            bool isZap = Owner.Monster is Zapbot;
            decimal damage = isZap ? ZapDamage : StabDamage;
            var enemies = state.Enemies.Where(c => c.IsAlive && c.IsHittable).ToList();
            if (enemies.Count > 0)
            {
                var rng = (Owner.PetOwner?.RunState ?? state.RunState).Rng?.CombatTargets;
                Creature target = rng != null ? rng.NextItem(enemies) : enemies[0];
                Flash();
                try
                {
                    await CreatureCmd.TriggerAnim(Owner, "Attack", 0.5f);
                }
                catch
                {
                    // 动画失败不影响结算
                }
                await CreatureCmd.Damage(choiceContext, target, damage, ValueProp.Move, Owner, null, null);
                if (!isZap && target.IsAlive)
                {
                    await PowerCmd.Apply<FrailPower>(choiceContext, target, 1m, Owner, null);
                }
            }
            if (isZap && Owner.IsAlive)
            {
                await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, ZapStrengthGain, Owner, null);
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("minion turn failed: " + e.Message);
        }
    }
}

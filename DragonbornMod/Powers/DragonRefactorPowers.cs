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
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>
/// 临时血量：Amount = 当前可吸收的生命损失。
/// 在格挡结算之后、实际失去生命之前吸收等量损失；不随回合重置，吸收后层数减少。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_TEMP_HP_POWER")]
public sealed class DragonTempHpPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";
    protected override bool IsVisibleInternal => false;

    private int _absorbed;

    // 由于 v0.111.1 与 v0.115.x 的 ModifyHpLostAfterOsty 签名不同，不直接 override，
    // 由 Patches/DragonbornPatches.cs 动态补丁 AbstractModel.ModifyHpLostAfterOsty 后调用本方法。
    public decimal ComputeHpLossAfterOsty(Creature? target, decimal amount, ValueProp props, Creature? dealer)
    {
        if (target != Owner || Amount <= 0 || amount <= 0m) return amount;
        int absorb = Math.Min(Amount, (int)Math.Floor(amount));
        if (absorb <= 0) return amount;
        _absorbed = absorb;
        return amount - absorb;
    }

    public override async Task AfterModifyingHpLostAfterOsty()
    {
        if (_absorbed <= 0) return;
        int a = _absorbed;
        _absorbed = 0;
        Flash();
        await PowerCmd.ModifyAmount(DragonbornRules.Ctx(), this, -a, Owner, null, silent: true);
        DragonbornTempHpBadge.ScheduleRefreshFor(Owner);
    }

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        DragonbornTempHpBadge.ScheduleRefreshFor(Owner);
        return Task.CompletedTask;
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        DragonbornTempHpBadge.ScheduleRefreshFor(oldOwner);
        return Task.CompletedTask;
    }
}

/// <summary>下回合获得能量：Amount = 下个玩家回合开始时获得的能量点数。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_NEXT_TURN_ENERGY_POWER")]
public sealed class DragonNextTurnEnergyPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "dark_embrace";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Amount <= 0 || !Owner.IsAlive) return;
        int amount = Amount;
        Flash();
        await PlayerCmd.GainEnergy(amount, player);
        await PowerCmd.Remove(this);
    }
}

/// <summary>龙息专精·焚烧：玩家回合开始时，所有带有灼烧的敌人各获得 Amount 层灼烧（"敌方所有的灼烧层数每回合+1"）。</summary>
[BaseLib.Utils.Attributes.CustomID("BURN_OVERGROWTH_POWER")]
public sealed class BurnOvergrowthPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0 || !Owner.IsAlive) return;
        var state = Owner.CombatState;
        if (state == null) return;
        Flash();
        foreach (var enemy in state.HittableEnemies.ToList())
        {
            if (!enemy.IsAlive || DragonbornRules.GetBurn(enemy) <= 0) continue;
            await DragonbornRules.ApplyBurnAsync(enemy, Amount, Owner, fromTaggedCard: false, null, allowPierce: false);
        }
    }
}

/// <summary>龙息专精·爆裂：玩家回合开始时，所有带有灼烧的敌人立刻结算一次灼烧伤害（回合结束时的正常结算仍然保留）。</summary>
[BaseLib.Utils.Attributes.CustomID("BURN_BURST_MASTERY_POWER")]
public sealed class BurnBurstMasteryPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "poison_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0 || !Owner.IsAlive) return;
        var state = Owner.CombatState;
        if (state == null) return;
        Flash();
        for (int i = 0; i < Amount; i++)
        {
            foreach (var enemy in state.HittableEnemies.ToList())
            {
                if (!enemy.IsAlive || DragonbornRules.GetBurn(enemy) <= 0) continue;
                await DragonbornRules.TriggerBurnTickAsync(enemy);
            }
        }
    }
}

/// <summary>龙息专精·穿透：当你对某敌人施加灼烧时，其后方（下一槽位）的敌人额外获得等同于本 Power 层数的灼烧（1 层，升级后 2 层）。逻辑在 ApplyBurnAsync 中读取本 Power。</summary>
[BaseLib.Utils.Attributes.CustomID("BURN_PIERCE_MASTERY_POWER")]
public sealed class BurnPierceMasteryPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "cascade";
}

/// <summary>灼烧印记：你施加的灼烧层数额外 +Amount。</summary>
[BaseLib.Utils.Attributes.CustomID("BURN_SIGIL_POWER")]
public sealed class BurnSigilPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";
}

/// <summary>灼热血脉：每当你打出一张攻击牌，对随机敌人施加 Amount 层灼烧。</summary>
[BaseLib.Utils.Attributes.CustomID("BURNING_BLOODLINE_POWER")]
public sealed class BurningBloodlinePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (Amount <= 0 || !Owner.IsAlive) return;
        if (cardPlay.Player?.Creature != Owner) return;
        if (cardPlay.Card == null || cardPlay.Card.Type != CardType.Attack) return;
        var state = Owner.CombatState;
        if (state == null) return;
        var enemies = state.HittableEnemies.Where(e => e.IsAlive).ToList();
        if (enemies.Count == 0) return;
        var target = enemies[DragonbornTreasure.RandomIndex(enemies.Count, Owner.Player)];
        Flash();
        await DragonbornRules.ApplyBurnAsync(target, Amount, Owner, fromTaggedCard: false, cardPlay.Card, allowPierce: false);
    }
}

/// <summary>余烬收集：每当你攻击带有灼烧的敌人时，获得 Amount 点格挡。</summary>
[BaseLib.Utils.Attributes.CustomID("EMBER_HARVEST_POWER")]
public sealed class EmberHarvestPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (Amount <= 0 || !Owner.IsAlive) return;
        if (dealer != Owner || target == Owner || !target.IsEnemy) return;
        if (!props.IsPoweredAttack()) return;
        if (result.TotalDamage <= 0) return;
        if (!target.HasPower<DragonBurnPower>()) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>寻宝直觉：每回合第一次从财宝堆取出财宝卡时，抽 Amount 张牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_INTUITION_POWER")]
public sealed class TreasureIntuitionPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    private bool _triggeredThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player) _triggeredThisTurn = false;
        return Task.CompletedTask;
    }

    public async Task OnTreasureTakenAsync(PlayerChoiceContext ctx)
    {
        if (_triggeredThisTurn || Amount <= 0 || !Owner.IsAlive) return;
        var player = Owner.Player;
        if (player == null) return;
        _triggeredThisTurn = true;
        Flash();
        await CardPileCmd.Draw(ctx, Amount, player);
    }
}

/// <summary>财宝嗅觉：每回合开始时，若财宝堆中有财宝卡，抽 Amount 张牌。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_SCENT_POWER")]
public sealed class TreasureScentPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    // 与游戏内回合开始抽牌的能力（如 PagestormPower / ToolsOfTheTradePower）一致：
    // 在 AfterPlayerTurnStart 触发（此时起手抽牌已完成，且能拿到真实的 PlayerChoiceContext）。
    // 之前在 AfterSideTurnStart 里用 ThrowingPlayerChoiceContext 抽牌，与起手抽牌并发，实际未生效。
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Amount <= 0 || !Owner.IsAlive) return;
        int heapCount = DragonbornTreasure.For(player).Heap.Count;
        if (heapCount == 0)
        {
            ModEntry.Logger.Info("treasure scent skipped: heap empty.");
            return;
        }
        Flash();
        var drawn = await CardPileCmd.Draw(choiceContext, Amount, player);
        int drawnCount = drawn?.Count() ?? 0;
        ModEntry.Logger.Info($"treasure scent drew {drawnCount}/{Amount} card(s) (heap={heapCount}).");
    }
}

/// <summary>不灭龙躯：每回合开始时，获得 Amount 点临时血量。</summary>
[BaseLib.Utils.Attributes.CustomID("UNDYING_DRAGON_BODY_POWER")]
public sealed class UndyingDragonBodyPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || Amount <= 0 || !Owner.IsAlive) return;
        Flash();
        await PowerCmd.Apply<DragonTempHpPower>(DragonbornRules.Ctx(), Owner, Amount, Owner, null, silent: true);
    }
}

/// <summary>藏宝堆嗅探：每回合第一次将财宝卡存入财宝堆时，获得 Amount 点龙裔能量。</summary>
[BaseLib.Utils.Attributes.CustomID("HOARD_SNIFF_POWER")]
public sealed class HoardSniffPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    private bool _triggeredThisTurn;

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner.Player) _triggeredThisTurn = false;
        return Task.CompletedTask;
    }

    public async Task OnHoardStoredAsync()
    {
        if (_triggeredThisTurn || Amount <= 0 || !Owner.IsAlive) return;
        _triggeredThisTurn = true;
        Flash();
        await DragonbornRules.GainEnergyAsync(Owner, Amount, Owner, null);
    }
}

/// <summary>灼烧之魂：当一个敌人因灼烧死亡时，对所有其他敌人施加等同于其死亡时灼烧层数的灼烧（每层本 Power 结算一次）。</summary>
[BaseLib.Utils.Attributes.CustomID("BURN_SOUL_POWER")]
public sealed class BurnSoulPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "poison_power";

    // 由于 v0.111.1 与 v0.115.x 的 AfterDeath 签名不同，不直接 override，
    // 由 Patches/DragonbornPatches.cs 动态补丁 AbstractModel.AfterDeath 后调用本方法。
    public async Task HandleDeathAsync(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented)
    {
        if (wasRemovalPrevented || Amount <= 0 || !Owner.IsAlive) return;
        if (creature == Owner || !creature.IsEnemy) return;
        int layers = DragonbornRules.GetPendingBurnDeath(creature);
        if (layers <= 0) return;
        var state = Owner.CombatState;
        if (state == null) return;
        Flash();
        foreach (var other in state.HittableEnemies.ToList())
        {
            if (other == creature || !other.IsAlive) continue;
            await DragonbornRules.ApplyBurnAsync(other, layers * Amount, Owner, fromTaggedCard: false, null, allowPierce: false);
        }
    }
}

/// <summary>焚烬回生：每当一个敌人因灼烧死亡时，回复等同于层数的生命。</summary>
[BaseLib.Utils.Attributes.CustomID("EMBER_REBIRTH_POWER")]
public sealed class EmberRebirthPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "dark_embrace";

    // 由于 v0.111.1 与 v0.115.x 的 AfterDeath 签名不同，不直接 override，
    // 由 Patches/DragonbornPatches.cs 动态补丁 AbstractModel.AfterDeath 后调用本方法。
    public async Task HandleDeathAsync(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented)
    {
        if (wasRemovalPrevented || Amount <= 0 || !Owner.IsAlive) return;
        if (creature == Owner || !creature.IsEnemy) return;
        if (DragonbornRules.GetPendingBurnDeath(creature) <= 0) return;
        Flash();
        await CreatureCmd.Heal(Owner, Amount);
    }
}

/// <summary>火元素君王：每当一个敌人触发灼烧时，你获得 3 点临时生命（每层本 Power 结算一次）。</summary>
[BaseLib.Utils.Attributes.CustomID("FIRE_ELEMENTAL_KING_POWER")]
public sealed class FireElementalKingPower : DragonPower
{
    public const int TempHpPerTrigger = 3;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";
}
/// <summary>隐藏：本回合是否打出过带有灼烧效果的牌（供余烬护盾判定）；下个玩家回合开始时自动移除。</summary>
[BaseLib.Utils.Attributes.CustomID("BURN_PLAYED_THIS_TURN_POWER")]
public sealed class BurnPlayedThisTurnPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player) return;
        await PowerCmd.Remove(this);
    }
}

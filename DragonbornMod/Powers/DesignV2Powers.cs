using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>
/// 飞龙在天提供的独立飞行层数：跨回合保留、被攻击消耗后不自行恢复，也不受变身飞行上限/回合恢复影响。
/// 与 DragonFlightPower 同时存在时优先消耗变身飞行层数。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_PERSISTENT_FLIGHT_POWER")]
public sealed class DragonPersistentFlightPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";

    private long _halvedAtTick;
    private decimal _halvedOriginal;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || Amount <= 0 || amount <= 0m) return 1m;
        if (!props.IsPoweredAttack()) return 1m;
        if (DragonFlightPower.IgnoreForIntentPreview) return 1m;
        // 变身飞行存在时由 DragonFlightPower 统一提供减伤，避免双重减半。
        var regular = Owner?.GetPower<DragonFlightPower>();
        if (regular != null && regular.Amount > 0) return 1m;
        _halvedAtTick = Environment.TickCount64;
        _halvedOriginal = amount;
        return 0.5m;
    }

    /// <summary>兜底：与 DragonFlightPower.ComputeHpLossBeforeOsty 相同的扣血前减伤。</summary>
    public decimal ComputeHpLossBeforeOsty(Creature? target, decimal amount, ValueProp props, Creature? dealer)
    {
        if (target != Owner || Amount <= 0 || amount <= 0m) return amount;
        if (!props.IsPoweredAttack()) return amount;
        var regular = Owner?.GetPower<DragonFlightPower>();
        if (regular != null && regular.Amount > 0) return amount;
        long now = Environment.TickCount64;
        bool alreadyHalved = now - _halvedAtTick <= 500
            && amount <= _halvedOriginal * 0.5m + 0.05m;
        return alreadyHalved ? amount : amount * 0.5m;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Amount <= 0) return;
        if (!props.IsPoweredAttack()) return;
        // 同一次伤害事件已由 DragonFlightPower 处理（优先消耗变身飞行）时不重复消耗。
        if (DragonFlightPower.LastConsumedResult == result) return;
        var regular = Owner?.GetPower<DragonFlightPower>();
        if (regular != null && regular.Amount > 0) return;
        int intended = result?.IntendedHpLoss ?? 0;
        int total = result?.TotalDamage ?? 0;
        if (total <= 0 && intended <= 0) return;
        await PowerCmd.Decrement(this);
    }
}

/// <summary>炽鳞共鸣：每当你获得龙裔能量时，获得等同于层数的格挡。</summary>
[BaseLib.Utils.Attributes.CustomID("SCORCHING_RESONANCE_POWER")]
public sealed class ScorchingResonancePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public async Task OnDragonEnergyGainedAsync()
    {
        if (Amount <= 0 || Owner == null || !Owner.IsAlive) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>红龙之瞳：每回合首次对敌人施加灼烧时，获得等同于层数的力量。</summary>
[BaseLib.Utils.Attributes.CustomID("RED_DRAGON_EYE_POWER")]
public sealed class RedDragonEyePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "enrage_power";

    private bool _usedThisTurn;

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner != null && participants.Contains(Owner))
            _usedThisTurn = false;
        return Task.CompletedTask;
    }

    public async Task OnBurnAppliedAsync(Creature? target)
    {
        if (_usedThisTurn || Amount <= 0 || Owner == null || !Owner.IsAlive) return;
        if (target == null || !target.IsAlive || target.Side == Owner.Side) return;
        _usedThisTurn = true;
        Flash();
        await PowerCmd.Apply<StrengthPower>(DragonbornRules.Ctx(), Owner, Amount, Owner, null, silent: true);
    }
}

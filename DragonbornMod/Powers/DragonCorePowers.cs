using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>龙裔所有自定义 Power 的基类（供图标占位补丁识别）。</summary>
public abstract class DragonPower : PowerModel
{
    public virtual string PlaceholderIcon => "strength_power";
}

/// <summary>龙裔能量：0..20 累计计数，达到阈值自动变身。</summary>
public sealed class DragonEnergyPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>红龙形态：Amount = 当前阶段（1 半人半龙，2 红龙）。</summary>
public sealed class DragonFormPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;

        // 回合开始：清理余烬标记与溢出计数
        foreach (var enemy in combatState.HittableEnemies.ToList())
        {
            if (enemy.HasPower<EmberMarkPower>())
                await PowerCmd.Remove<EmberMarkPower>(enemy);
        }
        await PowerCmd.Remove<OverflowTrackerPower>(Owner);

        if (Amount >= 1)
        {
            Flash();
            await DragonbornRules.RestoreFlightForTurnAsync(Owner);
        }
    }
}

/// <summary>灼烧：不衰减、无层数上限；在角色（玩家）回合结束时立即造成等同层数的无视格挡伤害。</summary>
public sealed class DragonBurnPower : DragonPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "poison_power";

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player) return;
        if (Amount <= 0 || !Owner.IsAlive) return;
        await CreatureCmd.Damage(choiceContext, Owner, Amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
    }
}

/// <summary>飞行：每层抵消一次受到攻击的一半伤害，被攻击后消耗1层；不会在回合结束时消失。</summary>
public sealed class DragonFlightPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";

    /// <summary>为 true 时意图预览忽略飞行减伤，用于在怪物头顶显示未减半的全额伤害。</summary>
    public static bool IgnoreForIntentPreview;

    private static long _lastFlightDamageLogTick;
    private long _halvedAtTick;
    private decimal _halvedOriginal;
    private bool _decrementedThisTurn;

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            _decrementedThisTurn = false;
        await Task.CompletedTask;
    }

    // 标准减伤写法（与原版 FlutterPower/GuardedPower 一致）：受到攻击伤害 ×0.5
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target != Owner || Amount <= 0 || amount <= 0m) return 1m;
        if (!props.IsPoweredAttack()) return 1m;
        if (IgnoreForIntentPreview) return 1m;
        long now = Environment.TickCount64;
        _halvedAtTick = now;
        _halvedOriginal = amount;
        if (now - _lastFlightDamageLogTick > 1000)
        {
            _lastFlightDamageLogTick = now;
            MegaCrit.Sts2.Core.Logging.Log.Info($"[DragonbornMod] Flight halves incoming attack damage: {amount:0.##} -> {amount * 0.5m:0.##} (stacks={Amount}, targetIsOwner={target == Owner}, dealer={dealer?.Name ?? "null"}, props={props})");
        }
        return 0.5m;
    }

    // 兜底：若某条攻击结算路径没有经过 ModifyDamageMultiplicative，则在实际扣血前补上 50% 减伤。
    public override decimal ModifyHpLostBeforeOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
    {
        if (target != Owner || Amount <= 0 || amount <= 0m) return amount;
        if (!props.IsPoweredAttack()) return amount;
        long now = Environment.TickCount64;
        bool alreadyHalved = now - _halvedAtTick <= 500
            && amount <= _halvedOriginal * 0.5m + 0.05m;
        if (!alreadyHalved)
        {
            MegaCrit.Sts2.Core.Logging.Log.Info($"[DragonbornMod] Flight FALLBACK halves HP loss: {amount:0.##} -> {amount * 0.5m:0.##} (stacks={Amount}, dealer={dealer?.Name ?? "null"}, props={props})");
            return amount * 0.5m;
        }
        return amount;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || Amount <= 0) return;
        if (!props.IsPoweredAttack()) return;
        bool canDecrement = !_decrementedThisTurn;
        MegaCrit.Sts2.Core.Logging.Log.Info($"[DragonbornMod] Flight hit result: intended={result.IntendedHpLoss}, blocked={result.BlockedDamage}, unblocked={result.UnblockedDamage}, total={result.TotalDamage}, hp={Owner.CurrentHp}, stacks={Amount}, decremented={canDecrement}");
        if (result.TotalDamage <= 0 && result.IntendedHpLoss <= 0) return;
        if (!canDecrement) return;
        _decrementedThisTurn = true;
        await PowerCmd.Decrement(this);
    }

}

/// <summary>隐藏：每个敌人本回合因余烬获得的灼烧层数（上限 3）。</summary>
public sealed class EmberMarkPower : DragonPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;
}

/// <summary>隐藏：本回合红龙形态下龙能溢出转化为格挡的计数（上限 3）。</summary>
public sealed class OverflowTrackerPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;
}

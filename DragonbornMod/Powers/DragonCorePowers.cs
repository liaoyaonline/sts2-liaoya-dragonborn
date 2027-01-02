using System;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Helpers;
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
using DragonbornMod.Cards;

namespace DragonbornMod.Powers;

/// <summary>龙裔所有自定义 Power 的基类（供图标占位补丁识别）。</summary>
public abstract class DragonPower : CustomPowerModel
{
    public virtual string PlaceholderIcon => "strength_power";

    public override string? CustomPackedIconPath
    {
        get
        {
            string sprite = DragonPowerIcons.Resolve(this) ?? PlaceholderIcon ?? "strength_power";
            return ImageHelper.GetImagePath("atlases/power_atlas.sprites/" + sprite + ".tres");
        }
    }
}

/// <summary>龙裔能量：0..20 累计计数，达到阈值自动变身。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_ENERGY_POWER")]
public sealed class DragonEnergyPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>红龙形态：Amount = 当前阶段（1 红龙魔，2 红龙）。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_FORM_POWER")]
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
        // 第三形态格挡形态：玩家回合刚开始无条件恢复站立形态
        if (Amount >= 2 && Owner.IsAlive)
        {
            try
            {
                if (MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(Owner)?.Visuals is DragonbornVisuals guardVisuals)
                    guardVisuals.OnPlayerTurnStartResetGuard();
            }
            catch (Exception e)
            {
                ModEntry.Logger.Warn("guard form turn reset failed: " + e.Message);
            }
        }
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Amount < 2 || !Owner.IsAlive) return;
        Flash();
        await PlayerCmd.GainEnergy(1, player);
    }

    /// <summary>
    /// 变身后（阶段≥1）：龙裔打出的任意非龙裔攻击牌（其他角色牌、无色牌、事件奖励牌等）命中敌人时也施加灼烧。
    /// 龙裔自身卡牌（DragonCard / MonsterTreasureCard）已有各自的命中灼烧逻辑，不在此重复处理。
    /// </summary>
    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        try
        {
            if (Owner == null || !Owner.IsAlive) return;
            int stage = DragonbornRules.GetStage(Owner);
            if (stage < 1) return;
            if (dealer != Owner) return;
            if (target == null || !target.IsAlive || target.Side == Owner.Side) return;
            if (cardSource == null || cardSource.Type != CardType.Attack) return;
            if (cardSource is DragonCard || cardSource is MonsterTreasureCard) return;
            if (result == null || result.TotalDamage <= 0) return;
            int layers = stage >= 2 ? 2 : 1;
            await DragonbornRules.ApplyBurnAsync(target, layers, Owner, fromTaggedCard: false, cardSource);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("dragon form foreign attack burn failed: " + e.Message);
        }
    }
}

/// <summary>
/// 灼烧：不衰减、无层数上限；在玩家回合结束时立即造成等同层数的无视格挡伤害。
/// 同时结算附加在敌人身上的灼烧强化属性：焚烧（每回合自加层数）、爆裂（回合开始与结束时各结算一次）、穿透（每回合额外触发）。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_BURN_POWER")]
public sealed class DragonBurnPower : DragonPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "poison_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !Owner.IsAlive || Amount <= 0) return;
        var ctx = DragonbornRules.Ctx();

        // 焚烧属性：使灼烧每回合自加层数，直到配置上限。
        var scorch = Owner.GetPower<DragonScorchPower>();
        if (scorch != null && Amount > 0)
        {
            int add = DragonflameConfig.ScorchAddPerTurn * Math.Max(1, scorch.Amount);
            int cap = Math.Min(DragonflameConfig.ScorchMaxStacks, DragonflameConfig.MaxStacks);
            if (add > 0 && Amount < cap)
            {
                int delta = Math.Min(add, cap - Amount);
                if (delta > 0)
                    await PowerCmd.ModifyAmount(ctx, this, delta, null, null, silent: true);
            }
        }

        // 爆裂属性：回合开始时各结算一次灼烧伤害。
        var burst = Owner.GetPower<DragonBurstPower>();
        if (burst != null && Amount > 0)
        {
            int triggers = DragonflameConfig.BurstStartTriggers * Math.Max(1, burst.Amount);
            for (int i = 0; i < triggers && Owner.IsAlive; i++)
                await DragonbornRules.TriggerBurnTickAsync(Owner);
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Owner.IsAlive || Amount <= 0) return;

        // 默认回合结束结算一次；带爆裂属性时按配置次数结算。
        int endTriggers = DragonflameConfig.BaseEndTriggers;
        var burst = Owner.GetPower<DragonBurstPower>();
        if (burst != null)
            endTriggers = DragonflameConfig.BurstEndTriggers * Math.Max(1, burst.Amount);

        for (int i = 0; i < endTriggers && Owner.IsAlive; i++)
            await DragonbornRules.TriggerBurnTickAsync(Owner);

        // 穿透属性：每回合额外触发配置次数。
        var pierce = Owner.GetPower<DragonPiercePower>();
        if (pierce != null && Owner.IsAlive)
        {
            int triggers = DragonflameConfig.PierceTriggersPerTurn * Math.Max(1, pierce.Amount);
            for (int i = 0; i < triggers && Owner.IsAlive; i++)
                await DragonbornRules.TriggerBurnTickAsync(Owner);
        }
    }
}

/// <summary>飞行：每层抵消一次受到攻击的一半伤害，被攻击后消耗1层；不会在回合结束时消失。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_FLIGHT_POWER")]
public sealed class DragonFlightPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";

    /// <summary>为 true 时意图预览忽略飞行减伤，用于在怪物头顶显示未减半的全额伤害。</summary>
    public static bool IgnoreForIntentPreview;

    /// <summary>最近一次已消耗飞行层数的伤害事件，供独立飞行能力避免同一次伤害重复消耗。</summary>
    internal static DamageResult? LastConsumedResult;

    private static long _lastFlightDamageLogTick;
    private long _halvedAtTick;
    private decimal _halvedOriginal;

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
        {
            // 未变身时获得的飞行（如「飞龙在天」）只在当回合有效，玩家回合开始时清除。
            if (DragonbornRules.GetStage(Owner) < 1)
            {
                await PowerCmd.Remove(this);
                return;
            }
        }
    }

    // 标准减伤写法（与原版 FlutterPower/GuardedPower 一致）：受到攻击伤害 ×0.5
    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        bool hasPersistent = Owner != null && Owner.GetPowerAmount<DragonPersistentFlightPower>() > 0;
        if (target != Owner || (Amount <= 0 && !hasPersistent) || amount <= 0m) return 1m;
        if (!props.IsPoweredAttack()) return 1m;
        if (IgnoreForIntentPreview) return 1m;
        long now = Environment.TickCount64;
        _halvedAtTick = now;
        _halvedOriginal = amount;
        if (now - _lastFlightDamageLogTick > 1000)
        {
            _lastFlightDamageLogTick = now;
            ModEntry.Logger.Info($"Flight halves incoming attack damage: {amount:0.##} -> {amount * 0.5m:0.##} (stacks={Amount}, targetIsOwner={target == Owner}, dealer={dealer?.Name ?? "null"}, props={props})");
        }
        return 0.5m;
    }

    // 兜底：若某条攻击结算路径没有经过 ModifyDamageMultiplicative，则在实际扣血前补上 50% 减伤。
    // 由于 v0.111.1 与 v0.115.x 的 ModifyHpLostBeforeOsty 签名不同，不直接 override，
    // 由 Patches/DragonbornPatches.cs 动态补丁 AbstractModel.ModifyHpLostBeforeOsty 后调用本方法。
    public decimal ComputeHpLossBeforeOsty(Creature? target, decimal amount, ValueProp props, Creature? dealer)
    {
        bool hasPersistent = Owner != null && Owner.GetPowerAmount<DragonPersistentFlightPower>() > 0;
        if (target != Owner || (Amount <= 0 && !hasPersistent) || amount <= 0m) return amount;
        if (!props.IsPoweredAttack()) return amount;
        long now = Environment.TickCount64;
        bool alreadyHalved = now - _halvedAtTick <= 500
            && amount <= _halvedOriginal * 0.5m + 0.05m;
        if (!alreadyHalved)
        {
            ModEntry.Logger.Info($"Flight FALLBACK halves HP loss: {amount:0.##} -> {amount * 0.5m:0.##} (stacks={Amount}, dealer={dealer?.Name ?? "null"}, props={props})");
            return amount * 0.5m;
        }
        return amount;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner) return;
        if (!props.IsPoweredAttack()) return;
        var persistent = Owner.GetPower<DragonPersistentFlightPower>();
        bool hasRegular = Amount > 0;
        bool hasPersistent = persistent != null && persistent.Amount > 0;
        if (!hasRegular && !hasPersistent) return;
        int intended = GetDamageInt(result, "IntendedHpLoss");
        int blocked = GetDamageInt(result, "BlockedDamage");
        int unblocked = GetDamageInt(result, "UnblockedDamage");
        int total = GetDamageInt(result, "TotalDamage");
        if (total <= 0) total = blocked + unblocked;
        if (total <= 0 && intended <= 0) return;
        // 每次受到攻击（含多段攻击的每一段）都消耗 1 层飞行，直到层数归 0；优先消耗变身飞行，其次消耗飞龙在天的独立飞行。
        ModEntry.Logger.Info($"Flight hit result: intended={intended}, blocked={blocked}, unblocked={unblocked}, total={total}, hp={Owner.CurrentHp}, stacks={Amount}, persistent={persistent?.Amount ?? 0}");
        LastConsumedResult = result;
        if (hasRegular)
            await PowerCmd.Decrement(this);
        else if (persistent != null)
            await PowerCmd.Decrement(persistent);
    }

    /// <summary>
    /// 通过反射读取 DamageResult 上的整数属性，避免不同游戏版本删除/重命名属性时
    /// 触发 MissingMethodException 导致战斗回合循环崩溃。
    /// </summary>
    private static int GetDamageInt(DamageResult result, string propertyName)
    {
        try
        {
            var prop = result.GetType().GetProperty(propertyName, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            object? value = prop?.GetValue(result);
            if (value is int i) return i;
            if (value is decimal d) return (int)d;
        }
        catch
        {
            // 属性不存在或读取失败时按 0 处理。
        }
        return 0;
    }

}

/// <summary>隐藏：每个敌人本回合因余烬获得的灼烧层数（上限 3）。</summary>
[BaseLib.Utils.Attributes.CustomID("EMBER_MARK_POWER")]
public sealed class EmberMarkPower : DragonPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;
}

/// <summary>隐藏：本回合红龙形态下龙能溢出转化为格挡的计数（上限 3）。</summary>
[BaseLib.Utils.Attributes.CustomID("OVERFLOW_TRACKER_POWER")]
public sealed class OverflowTrackerPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    protected override bool IsVisibleInternal => false;
}

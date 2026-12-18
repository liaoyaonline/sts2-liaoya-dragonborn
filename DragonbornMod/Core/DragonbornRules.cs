using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Powers;
using DragonbornMod.Relics;

namespace DragonbornMod.Core;

public interface ITransformListener
{
    Task OnTransformAsync(PlayerChoiceContext ctx, int newStage);
}

public interface IRelicTransformListener
{
    Task OnTransformAsync(PlayerChoiceContext ctx, int newStage);
}

/// <summary>龙裔全部战斗规则的统一入口。</summary>
public static class DragonbornRules
{
    public const int MaxEnergy = 20;
    public const int MaxFlight = 9;
    public const int BaseStage1Threshold = 8;
    public const int BaseStage2Threshold = 20;
    public const int EmberPerEnemyPerTurn = 3;
    public const int EmberMainTargetThreshold = 4;
    public const int SpreadCap = 5;
    public const int OverflowPerTurn = 3;

    public static PlayerChoiceContext Ctx() => new ThrowingPlayerChoiceContext();

    public static int GetStage(Creature? c) => c == null ? 0 : c.GetPowerAmount<DragonFormPower>();
    public static int GetEnergy(Creature c) => c.GetPowerAmount<DragonEnergyPower>();
    public static int GetBurn(Creature c) => c.GetPowerAmount<DragonBurnPower>();
    public static int GetFlight(Creature c) => c.GetPowerAmount<DragonFlightPower>();
    public static int GetTreasureBonus(Creature? c) => c == null ? 0 : c.GetPowerAmount<DragonVaultPower>();

    public static int GetStage1Threshold(Creature c)
    {
        int t = BaseStage1Threshold;
        if (c.HasPower<BloodPactPower>()) t -= 2;
        var p = c.Player;
        if (p != null)
        {
            if (p.GetRelic<DragonbornRedDragonHeart>() != null) t -= 2;
            if (p.GetRelic<DragonbornAncientDragonSoul>() != null) t -= 2;
        }
        return Math.Max(2, t);
    }

    public static int GetStage2Threshold(Creature c)
    {
        int t = BaseStage2Threshold;
        if (c.HasPower<BloodPactPower>()) t -= 2;
        var p = c.Player;
        if (p != null)
        {
            if (p.GetRelic<DragonbornRedDragonHeart>() != null) t -= 2;
            if (p.GetRelic<DragonbornAncientDragonSoul>() != null) t -= 2;
        }
        return Math.Max(4, t);
    }

    // ---------------- 龙裔能量 / 变身 ----------------

    public static async Task GainEnergyAsync(Creature owner, int amount, Creature? applier = null, CardModel? card = null)
    {
        if (owner == null || amount <= 0 || !owner.IsAlive) return;
        var ctx = Ctx();
        if (GetStage(owner) < 2)
        {
            int add = Math.Min(amount, MaxEnergy - GetEnergy(owner));
            if (add > 0)
                await PowerCmd.Apply<DragonEnergyPower>(ctx, owner, add, applier ?? owner, card);
            await CheckTransformAsync(owner, ctx);
        }
        else
        {
            // 红龙形态后，每回合最多 3 点溢出龙能转化为格挡。
            int used = owner.GetPowerAmount<OverflowTrackerPower>();
            int over = Math.Min(amount, OverflowPerTurn - used);
            if (over > 0)
            {
                await PowerCmd.Apply<OverflowTrackerPower>(ctx, owner, over, owner, card, silent: true);
                await CreatureCmd.GainBlock(owner, over, ValueProp.Unpowered, null);
            }
        }
    }

    public static async Task CheckTransformAsync(Creature owner, PlayerChoiceContext? ctx = null)
    {
        ctx ??= Ctx();
        while (true)
        {
            int stage = GetStage(owner);
            if (stage == 0 && GetEnergy(owner) >= GetStage1Threshold(owner))
                await TransformAsync(owner, 1, ctx);
            else if (stage == 1 && GetEnergy(owner) >= GetStage2Threshold(owner))
                await TransformAsync(owner, 2, ctx);
            else
                break;
        }
    }

    public static async Task TransformAsync(Creature owner, int newStage, PlayerChoiceContext? ctx = null)
    {
        ctx ??= Ctx();
        int delta = newStage - GetStage(owner);
        if (delta <= 0) return;
        await PowerCmd.Apply<DragonFormPower>(ctx, owner, delta, owner, null);
        // 变身当下立即将飞行设为当前形态的基础层数（阶段1为2，阶段2为3；受遗物加成）
        if (newStage >= 1)
            await SetFlightAsync(owner, GetBaseFlight(owner), null);
        foreach (var p in owner.Powers.ToList())
        {
            if (p is ITransformListener listener)
                await listener.OnTransformAsync(ctx, newStage);
        }
        var player = owner.Player;
        if (player != null)
        {
            foreach (var r in player.Relics.ToList())
            {
                if (r is IRelicTransformListener listener)
                    await listener.OnTransformAsync(ctx, newStage);
            }
        }
        try
        {
            var visuals = MegaCrit.Sts2.Core.Nodes.Rooms.NCombatRoom.Instance?.GetCreatureNode(owner)?.Visuals as DragonbornVisuals;
            visuals?.SetStage(newStage, true);
        }
        catch (Exception e)
        {
            MegaCrit.Sts2.Core.Logging.Log.Error("[DragonbornMod] transform visual failed: " + e.Message);
        }
    }

    public static async Task GainFlightAsync(Creature owner, int amount, CardModel? card = null)
    {
        if (owner == null || amount <= 0 || !owner.IsAlive) return;
        int add = Math.Min(amount, MaxFlight - GetFlight(owner));
        if (add > 0)
            await PowerCmd.Apply<DragonFlightPower>(Ctx(), owner, add, owner, card);
    }

    /// <summary>当前形态的基础飞行层数：阶段1=2，阶段2=3；苍穹之翼额外+1。</summary>
    public static int GetBaseFlight(Creature owner)
    {
        if (owner == null) return 0;
        int stage = GetStage(owner);
        if (stage < 1) return 0;
        int baseValue = stage >= 2 ? 3 : 2;
        if (owner.Player?.GetRelic<DragonbornSkyWing>() != null)
            baseValue += 1;
        return Math.Min(baseValue, MaxFlight);
    }

    /// <summary>将飞行层数直接设置为指定值（0 则移除），而不是累加。</summary>
    public static async Task SetFlightAsync(Creature owner, int value, CardModel? card = null)
    {
        if (owner == null || !owner.IsAlive) return;
        value = Math.Max(0, Math.Min(value, MaxFlight));
        int cur = GetFlight(owner);
        if (value <= 0)
        {
            var existing = owner.GetPower<DragonFlightPower>();
            if (existing != null) await PowerCmd.Remove(existing);
            return;
        }
        if (cur <= 0)
        {
            await PowerCmd.Apply<DragonFlightPower>(Ctx(), owner, value, owner, card);
            return;
        }
        if (cur != value)
        {
            var power = owner.GetPower<DragonFlightPower>();
            if (power != null)
                await PowerCmd.ModifyAmount(Ctx(), power, value - cur, owner, card, silent: true);
        }
    }

    /// <summary>回合开始时把飞行恢复至当前形态基础层数（不累加）；风羽披风在恢复后额外+1。</summary>
    public static async Task RestoreFlightForTurnAsync(Creature owner)
    {
        if (owner == null || !owner.IsAlive) return;
        if (GetStage(owner) < 1) return;
        await SetFlightAsync(owner, GetBaseFlight(owner), null);
        if (owner.Player?.GetRelic<DragonbornWindFeatherCloak>() != null)
            await GainFlightAsync(owner, 1, null);
    }

    // ---------------- 灼烧（无层数上限、不衰减、角色回合结束时生效） ----------------

    public static async Task ApplyBurnAsync(Creature target, int layers, Creature? applier, bool fromTaggedCard, CardModel? card = null)
    {
        if (target == null || !target.IsAlive || layers <= 0) return;
        var ctx = Ctx();
        int cur = GetBurn(target);
        int add = layers;
        // 炭火匣：对原本没有灼烧的敌人施加灼烧时，额外施加 1 层
        if (cur == 0 && applier?.Player?.GetRelic<DragonbornEmberBox>() != null)
            add += 1;
        await PowerCmd.Apply<DragonBurnPower>(ctx, target, add, applier, card);

        if (!fromTaggedCard || applier == null || GetStage(applier) < 2) return;

        // 红龙形态「余烬」：带[灼烧]标签的牌使其他敌人获得较低层数
        var state = target.CombatState;
        if (state == null) return;
        int perOther = add >= EmberMainTargetThreshold ? 2 : 1;
        foreach (var other in state.HittableEnemies.ToList())
        {
            if (other == target || !other.IsAlive) continue;
            int granted = other.GetPowerAmount<EmberMarkPower>();
            int give = Math.Min(perOther, EmberPerEnemyPerTurn - granted);
            if (give <= 0) continue;
            await PowerCmd.Apply<DragonBurnPower>(ctx, other, give, applier, card, silent: true);
            await PowerCmd.Apply<EmberMarkPower>(ctx, other, give, applier, card, silent: true);
        }
    }

    public static async Task SpreadBurnAsync(Creature source, Creature? applier, CardModel? card)
    {
        if (source == null || !source.IsAlive) return;
        int amount = Math.Min(SpreadCap, GetBurn(source) / 2);
        if (amount <= 0) return;
        var state = source.CombatState;
        if (state == null) return;
        foreach (var other in state.HittableEnemies.ToList())
        {
            if (other == source || !other.IsAlive) continue;
            await ApplyBurnAsync(other, amount, applier, fromTaggedCard: false, card);
        }
    }

    /// <summary>立即触发一次目标的灼烧伤害（不衰减）。</summary>
    public static async Task TriggerBurnOnceAsync(Creature target)
    {
        if (target == null || !target.IsAlive) return;
        int amount = GetBurn(target);
        if (amount <= 0) return;
        await CreatureCmd.Damage(Ctx(), target, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
    }
}

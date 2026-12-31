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
using DragonbornMod.Cards;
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

    public static PlayerChoiceContext Ctx() => new ThrowingPlayerChoiceContext();

    public static int GetStage(Creature? c) => c == null ? 0 : c.GetPowerAmount<DragonFormPower>();
    public static int GetEnergy(Creature c) => c.GetPowerAmount<DragonEnergyPower>();
    public static int GetBurn(Creature c) => c.GetPowerAmount<DragonBurnPower>();
    public static int GetFlight(Creature c) => c.GetPowerAmount<DragonFlightPower>();
    public static int GetTreasureBonus(Creature? c) => c == null ? 0 : c.GetPowerAmount<DragonVaultPower>();

    public static int GetStage1Threshold(Creature c)
    {
        int t = BaseStage1Threshold;
        int bloodPact = c.GetPowerAmount<BloodPactPower>();
        if (bloodPact > 0) t -= 2 * bloodPact;
        var p = c.Player;
        if (p != null)
        {
            if (p.GetRelic<DragonbornRedDragonHeart>() is { } heart) t -= heart.DynamicVars["ThresholdReduce"].IntValue;
            if (p.GetRelic<DragonbornAncientDragonSoul>() is { } soul) t -= soul.DynamicVars["ThresholdReduce"].IntValue;
        }
        return Math.Max(2, t);
    }

    public static int GetStage2Threshold(Creature c)
    {
        int t = BaseStage2Threshold;
        int bloodPact = c.GetPowerAmount<BloodPactPower>();
        if (bloodPact > 0) t -= 2 * bloodPact;
        var p = c.Player;
        if (p != null)
        {
            if (p.GetRelic<DragonbornRedDragonHeart>() is { } heart) t -= heart.DynamicVars["ThresholdReduce"].IntValue;
            if (p.GetRelic<DragonbornAncientDragonSoul>() is { } soul) t -= soul.DynamicVars["ThresholdReduce"].IntValue;
        }
        return Math.Max(4, t);
    }

    // ---------------- 龙裔能量 / 变身 ----------------

    public static async Task GainEnergyAsync(Creature owner, int amount, Creature? applier = null, CardModel? card = null)
    {
        if (owner == null || amount <= 0 || !owner.IsAlive) return;
        var ctx = Ctx();
        var treasureState = owner.GetPower<TreasureCombatPower>();
        treasureState?.TryBoostEnergyGain(ref amount);
        int actualGained = 0;
        if (GetStage(owner) < 2)
        {
            int add = Math.Min(amount, MaxEnergy - GetEnergy(owner));
            if (add > 0)
            {
                await PowerCmd.Apply<DragonEnergyPower>(ctx, owner, add, applier ?? owner, card);
                actualGained = add;
            }
            await CheckTransformAsync(owner, ctx);
        }
        else
        {
            // 红龙形态后，溢出的龙裔能量全部转化为格挡（不再限制每回合 3 点）。
            ModEntry.Logger.Info($"red dragon overflow block +{amount}");
            await CreatureCmd.GainBlock(owner, amount, ValueProp.Unpowered, null);
            actualGained = amount;
        }
        if (actualGained > 0)
            treasureState?.NotifyEnergyGained(actualGained);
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
            ModEntry.Logger.Error("transform visual failed: " + e.Message);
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
        if (owner.Player?.GetRelic<DragonbornSkyWing>() is { } wing)
            baseValue += wing.DynamicVars["DragonFlightPower"].IntValue;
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

    /// <summary>红龙魔（阶段1）每回合恢复的飞行层数。</summary>
    public const int Stage1FlightRestorePerTurn = 1;
    /// <summary>红龙（阶段2）每回合恢复的飞行层数。</summary>
    public const int Stage2FlightRestorePerTurn = 2;

    /// <summary>
    /// 回合开始时恢复飞行：红龙魔每回合 +1 层、红龙每回合 +2 层，直到达到当前形态的飞行上限（基础 2 / 3 层，受苍穹之翼等加成影响）。
    /// 已达上限或额外获得层数时不会削减飞行层数；风羽披风在恢复后额外 +1 层。
    /// </summary>
    public static async Task RestoreFlightForTurnAsync(Creature owner)
    {
        if (owner == null || !owner.IsAlive) return;
        int stage = GetStage(owner);
        if (stage < 1) return;
        int cap = GetBaseFlight(owner);
        int restore = stage >= 2 ? Stage2FlightRestorePerTurn : Stage1FlightRestorePerTurn;
        int cur = GetFlight(owner);
        int target = Math.Min(cap, cur + restore);
        int cloakBonus = owner.Player?.GetRelic<DragonbornWindFeatherCloak>()?.DynamicVars["DragonFlightPower"].IntValue ?? 0;
        if (cloakBonus > 0)
            target = Math.Min(cap + cloakBonus, target + cloakBonus);
        if (target > cur)
            await GainFlightAsync(owner, target - cur, null);
    }

    // ---------------- 灼烧（无层数上限、不衰减、角色回合结束时生效；焚烧/爆裂/穿透为灼烧强化） ----------------

    private static readonly Dictionary<Creature, int> PendingBurnDeaths = new Dictionary<Creature, int>();

    /// <summary>是否为“带灼烧词条的牌”（构筑标签含 灼烧 或 龙炎）。</summary>
    public static bool IsBurnWordCard(CardModel? card)
    {
        return card is DragonCard dc && (dc.Labels & (DragonLabel.Burn | DragonLabel.DragonBlaze)) != 0;
    }

    /// <summary>目标是否被视为“带有焚烧”：身上带焚烧属性，或施放者拥有龙息专精·焚烧。</summary>
    public static bool HasScorchEnhancement(Creature? target, Creature? applier)
    {
        if (target == null || applier == null) return false;
        if (target.HasPower<DragonScorchPower>()) return true;
        return applier.GetPowerAmount<BurnOvergrowthPower>() > 0;
    }

    /// <summary>按 HittableEnemies（槽位顺序，前 → 后）返回目标后方的存活敌人。</summary>
    public static Creature? GetEnemyBehind(Creature? target)
    {
        if (target == null) return null;
        var state = target.CombatState;
        if (state == null) return null;
        var list = state.HittableEnemies;
        int idx = -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == target)
            {
                idx = i;
                break;
            }
        }
        if (idx < 0 || idx + 1 >= list.Count) return null;
        var behind = list[idx + 1];
        return behind != null && behind.IsAlive && behind != target ? behind : null;
    }

    public static async Task ApplyBurnAsync(Creature target, int layers, Creature? applier, bool fromTaggedCard, CardModel? card = null, bool allowPierce = true)
    {
        if (target == null || !target.IsAlive || layers <= 0) return;
        var ctx = Ctx();
        int cur = GetBurn(target);
        int add = layers;
        // 灼烧印记：你施加的灼烧层数额外 +Amount
        if (applier != null) add += applier.GetPowerAmount<BurnSigilPower>();
        if (add <= 0) return;
        // 炭火匣：对原本没有灼烧的敌人施加灼烧时，额外施加 1 层
        if (cur == 0 && applier?.Player?.GetRelic<DragonbornEmberBox>() is { } emberBox)
            add += emberBox.DynamicVars["DragonBurnPower"].IntValue;
        // 财宝卡：本回合下一次施加灼烧额外层数
        if (applier != null)
        {
            var treasureState = applier.GetPower<TreasureCombatPower>();
            int extraBurn = treasureState?.ConsumeNextBurnBonus() ?? 0;
            if (extraBurn > 0) add += extraBurn;
        }
        await PowerCmd.Apply<DragonBurnPower>(ctx, target, add, applier, card);
        await NotifyTreasureBurnAppliedAsync(applier, target, add, card);

        // 龙息专精·穿透：前方的敌人增加灼烧时，其后方敌人额外获得等同于 Power 层数的灼烧（基础 1 层，升级后 2 层）
        if (allowPierce && applier != null)
        {
            int pierceLayers = applier.GetPowerAmount<BurnPierceMasteryPower>();
            if (pierceLayers > 0)
            {
                var behind = GetEnemyBehind(target);
                if (behind != null)
                {
                    await PowerCmd.Apply<DragonBurnPower>(ctx, behind, pierceLayers, applier, card, silent: true);
                    await NotifyTreasureBurnAppliedAsync(applier, behind, pierceLayers, card);
                }
            }
        }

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
            await NotifyTreasureBurnAppliedAsync(applier, other, give, card);
            await PowerCmd.Apply<EmberMarkPower>(ctx, other, give, applier, card, silent: true);
        }
    }

    /// <summary>火势蔓延：将目标一半灼烧层数（向下取整，无上限）施加给其他所有敌人。</summary>
    public static async Task SpreadBurnAsync(Creature source, Creature? applier, CardModel? card)
    {
        if (source == null || !source.IsAlive) return;
        int amount = GetBurn(source) / 2;
        if (amount <= 0) return;
        var state = source.CombatState;
        if (state == null) return;
        foreach (var other in state.HittableEnemies.ToList())
        {
            if (other == source || !other.IsAlive) continue;
            await ApplyBurnAsync(other, amount, applier, fromTaggedCard: false, card, allowPierce: false);
        }
    }

    /// <summary>结算一次目标的灼烧伤害（不衰减），并触发“敌人触发灼烧”相关效果。</summary>
    public static async Task TriggerBurnTickAsync(Creature target)
    {
        if (target == null || !target.IsAlive) return;
        int amount = GetBurn(target);
        if (amount <= 0) return;
        // 每次受到灼烧伤害时复用原版着火特效；连续触发由辅助类去重，不改伤害结算。
        DragonbornBurnVfx.PlayOn(target);
        // 灼烧致死判定：预期会因此次灼烧死亡时，记录层数供死亡钩子读取（多个钩子可同时读取，结算后统一清理）
        if (amount >= target.CurrentHp)
            PendingBurnDeaths[target] = amount;
        await CreatureCmd.Damage(Ctx(), target, amount, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        await NotifyBurnTriggeredAsync(target);
        PendingBurnDeaths.Remove(target);
    }

    /// <summary>立即触发一次目标的灼烧伤害（不衰减）。</summary>
    public static Task TriggerBurnOnceAsync(Creature target) => TriggerBurnTickAsync(target);

    /// <summary>读取本次死亡是否由灼烧造成（不移除记录，允许多个死亡钩子同时判定）。</summary>
    public static int GetPendingBurnDeath(Creature? creature)
    {
        if (creature != null && PendingBurnDeaths.TryGetValue(creature, out int layers))
            return layers;
        return 0;
    }

    public static int ConsumePendingBurnDeath(Creature? creature)
    {
        if (creature != null && PendingBurnDeaths.TryGetValue(creature, out int layers))
        {
            PendingBurnDeaths.Remove(creature);
            return layers;
        }
        return 0;
    }

    /// <summary>敌人触发灼烧时通知：火元素君王使玩家获得临时生命。</summary>
    public static async Task NotifyTreasureBurnAppliedAsync(Creature? owner, Creature? target, int layers, CardModel? card)
    {
        if (owner == null || target == null || layers <= 0) return;
        var power = owner.GetPower<TreasureCombatPower>();
        if (power != null)
            await power.HandleBurnAppliedAsync(target, layers, card);
    }

    public static async Task NotifyBurnTriggeredAsync(Creature? target)
    {
        try
        {
            var state = target?.CombatState;
            if (state == null) return;
            var ctx = Ctx();
            foreach (var pc in state.PlayerCreatures.ToList())
            {
                if (pc == null || !pc.IsAlive) continue;
                int stacks = pc.GetPowerAmount<FireElementalKingPower>();
                if (stacks > 0)
                    await PowerCmd.Apply<DragonTempHpPower>(ctx, pc, FireElementalKingPower.TempHpPerTrigger * stacks, pc, null, silent: true);
                var treasurePower = pc.GetPower<TreasureCombatPower>();
                if (treasurePower != null && target != null)
                    await treasurePower.HandleBurnTickAsync(target);
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("burn trigger notify failed: " + e.Message);
        }
    }

    // ---------------- 跨系统通知（财宝堆 / 藏宝堆） ----------------

    public static async Task NotifyTreasureTakenAsync(Creature? me, PlayerChoiceContext ctx)
    {
        if (me == null || !me.IsAlive) return;
        var power = me.GetPower<TreasureIntuitionPower>();
        if (power == null) return;
        await power.OnTreasureTakenAsync(ctx);
    }

    public static async Task NotifyHoardStoredAsync(Creature? me, int count = 1)
    {
        if (me == null || !me.IsAlive || count <= 0) return;
        var power = me.GetPower<HoardSniffPower>();
        if (power == null) return;
        await power.OnHoardStoredAsync();
    }
}

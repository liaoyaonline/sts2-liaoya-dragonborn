using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Powers;

namespace DragonbornMod.Core;

/// <summary>龙炎体系统一规则：施加龙炎、附加焚烧/爆裂/穿透、持续护盾、随机生成龙炎牌。</summary>
public static class DragonflameRules
{
    /// <summary>对目标施加龙炎层数（自动遵循最大层数占位配置，并刷新持续时间）。</summary>
    public static async Task ApplyDragonflameAsync(Creature? target, int stacks, Creature? applier, CardModel? card)
    {
        if (target == null || !target.IsAlive || stacks <= 0) return;
        try
        {
            var ctx = DragonbornRules.Ctx();
            int max = DragonflameConfig.MaxStacks;
            int current = target.GetPowerAmount<DragonBlazePower>();
            int delta = Math.Min(stacks, Math.Max(0, max - current));
            if (delta > 0)
                await PowerCmd.Apply<DragonBlazePower>(ctx, target, delta, applier, card);
            var power = target.GetPower<DragonBlazePower>();
            power?.RefreshDuration();
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] ApplyDragonflame failed: " + e.Message);
        }
    }

    /// <summary>施加龙炎并附加焚烧属性。</summary>
    public static async Task ApplyScorchAsync(Creature? target, int stacks, Creature? applier, CardModel? card)
    {
        await ApplyDragonflameAsync(target, stacks, applier, card);
        await ApplyAttributeAsync<DragonScorchPower>(target, applier, card);
    }

    /// <summary>施加龙炎并附加爆裂属性。</summary>
    public static async Task ApplyBurstAsync(Creature? target, int stacks, Creature? applier, CardModel? card)
    {
        await ApplyDragonflameAsync(target, stacks, applier, card);
        await ApplyAttributeAsync<DragonBurstPower>(target, applier, card);
    }

    /// <summary>施加龙炎并附加穿透属性。</summary>
    public static async Task ApplyPierceAsync(Creature? target, int stacks, Creature? applier, CardModel? card)
    {
        await ApplyDragonflameAsync(target, stacks, applier, card);
        await ApplyAttributeAsync<DragonPiercePower>(target, applier, card);
    }

    /// <summary>附加龙炎属性；重复获得同一属性时按配置的 repeat_mode 叠加层数或仅刷新持续时间。</summary>
    public static async Task ApplyAttributeAsync<T>(Creature? target, Creature? applier, CardModel? card)
        where T : DragonBlazeAttributePower
    {
        if (target == null || !target.IsAlive) return;
        try
        {
            var existing = target.GetPower<T>();
            decimal layers = DragonflameConfig.AttributeApplyLayers;
            if (existing == null)
            {
                await PowerCmd.Apply<T>(DragonbornRules.Ctx(), target, layers, applier, card);
                target.GetPower<T>()?.RefreshDuration();
            }
            else if (DragonflameConfig.RepeatMode == "stack")
            {
                await PowerCmd.Apply<T>(DragonbornRules.Ctx(), target, layers, applier, card);
                existing.RefreshDuration();
            }
            else
            {
                existing.RefreshDuration();
            }
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] ApplyAttribute " + typeof(T).Name + " failed: " + e.Message);
        }
    }

    /// <summary>根据配置的范围返回穿透的额外目标（不包含主目标）。</summary>
    public static List<Creature> GetPierceExtraTargets(Creature primary)
    {
        var result = new List<Creature>();
        if (primary == null) return result;
        ICombatState? state = primary.CombatState;
        if (state == null) return result;
        var all = state.HittableEnemies.Where(e => e.IsAlive).ToList();
        if (all.Count <= 1) return result;

        string range = DragonflameConfig.PierceRange;
        if (range == "all")
        {
            result.AddRange(all.Where(e => e != primary));
            return result;
        }
        if (range == "count")
        {
            int count = DragonflameConfig.PierceExtraTargets;
            result.AddRange(all.Where(e => e != primary).Take(Math.Max(0, count)));
            return result;
        }
        // adjacent
        int index = all.IndexOf(primary);
        if (index < 0) return result;
        if (index - 1 >= 0 && all[index - 1] != primary) result.Add(all[index - 1]);
        if (index + 1 < all.Count && all[index + 1] != primary) result.Add(all[index + 1]);
        return result;
    }

    /// <summary>给予龙裔持续护盾/护甲：立即获得 Block，并在持续回合内每次回合结束补上 Block，被打破或到期移除。</summary>
    public static async Task ApplyPersistentShieldAsync(Creature? owner, int block, int duration, CardModel? card, CardPlay? cardPlay)
    {
        if (owner == null || !owner.IsAlive || block <= 0) return;
        try
        {
            if (cardPlay != null)
                await CreatureCmd.GainBlock(owner, block, ValueProp.Move, cardPlay);
            else
                await CreatureCmd.GainBlock(owner, block, ValueProp.Unpowered, null);
            await PowerCmd.Apply<DragonScaleShieldPower>(DragonbornRules.Ctx(), owner, block, owner, card);
            owner.GetPower<DragonScaleShieldPower>()?.Configure(Math.Max(1, duration));
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] ApplyPersistentShield failed: " + e.Message);
        }
    }

    /// <summary>生成指定数量的随机龙炎词条卡牌进入手牌，并将其本回合费用设为 0。</summary>
    public static async Task GenerateRandomDragonblazeCardsAsync(Creature? owner, int count, CardModel? sourceCard = null)
    {
        if (owner == null || !owner.IsAlive || count <= 0) return;
        Player? player = owner.Player;
        if (player == null) return;
        try
        {
            var candidates = ModelDb.AllCards
                .Where(c => c is DragonCard dc && (dc.Labels & DragonLabel.DragonBlaze) != 0)
                .ToList();
            if (candidates.Count == 0)
            {
                Log.Warn("[DragonbornMod] no DragonBlaze-tagged cards available for ritual generation");
                return;
            }
            var generated = CardFactory.GetDistinctForCombat(
                player,
                candidates,
                count,
                player.RunState.Rng.CombatCardGeneration).ToList();
            if (generated.Count == 0)
            {
                Log.Warn("[DragonbornMod] ritual generated 0 DragonBlaze cards");
                return;
            }
            foreach (var c in generated)
            {
                try { c.EnergyCost.SetThisTurn(0); }
                catch (Exception e) { Log.Warn("[DragonbornMod] set generated card cost 0 failed: " + e.Message); }
            }
            await CardPileCmd.AddGeneratedCardsToCombat(generated, PileType.Hand, player);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] GenerateRandomDragonblazeCards failed: " + e.Message);
        }
    }
}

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
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>
/// 龙炎：可叠加状态，默认每层每回合在玩家回合结束时造成配置伤害，持续配置回合。
/// 可与焚烧/爆裂/穿透三种属性共存；三种属性分别影响自加层数、回合开始/结束触发次数、额外触发次数。
/// </summary>
public sealed class DragonBlazePower : DragonPower
{
    private sealed class Data
    {
        public int TurnsLeft;
    }

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("DamagePerStack", DragonflameConfig.DamagePerStack),
        new DynamicVar("Duration", DragonflameConfig.DurationTurns)
    };

    protected override object InitInternalData() => new Data { TurnsLeft = DragonflameConfig.DurationTurns };

    public void RefreshDuration()
    {
        try
        {
            GetInternalData<Data>().TurnsLeft = DragonflameConfig.DurationTurns;
        }
        catch
        {
            // 内部数据缺失时不崩溃；下一次回合结算会按持续时间移除。
        }
    }

    private async Task DealDamageTickAsync()
    {
        if (!Owner.IsAlive || Amount <= 0) return;
        decimal damage = (decimal)Amount * DragonflameConfig.DamagePerStack;
        if (damage <= 0m) return;
        await CreatureCmd.Damage(DragonbornRules.Ctx(), Owner, damage, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !Owner.IsAlive) return;
        var ctx = DragonbornRules.Ctx();

        // 焚烧：使龙炎每回合自加层，直到配置的上限。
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

        // 爆裂：回合开始时按当前龙炎层数触发一次（可叠加次数由配置与爆裂层数决定）。
        var burst = Owner.GetPower<DragonBurstPower>();
        if (burst != null && Amount > 0)
        {
            int triggers = DragonflameConfig.BurstStartTriggers * Math.Max(1, burst.Amount);
            for (int i = 0; i < triggers && Owner.IsAlive; i++)
                await DealDamageTickAsync();
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Owner.IsAlive || Amount <= 0) return;

        // 默认回合结束触发；带爆裂时也触发（起始与结束各一次）。
        int endTriggers = DragonflameConfig.BaseEndTriggers;
        var burst = Owner.GetPower<DragonBurstPower>();
        if (burst != null)
            endTriggers = DragonflameConfig.BurstEndTriggers * Math.Max(1, burst.Amount);

        for (int i = 0; i < endTriggers && Owner.IsAlive; i++)
            await DealDamageTickAsync();

        // 穿透：每回合额外触发配置次数。
        var pierce = Owner.GetPower<DragonPiercePower>();
        if (pierce != null && Owner.IsAlive)
        {
            int triggers = DragonflameConfig.PierceTriggersPerTurn * Math.Max(1, pierce.Amount);
            for (int i = 0; i < triggers && Owner.IsAlive; i++)
                await DealDamageTickAsync();
        }

        if (!Owner.IsAlive) return;
        try
        {
            var data = GetInternalData<Data>();
            data.TurnsLeft--;
            if (data.TurnsLeft <= 0)
                await PowerCmd.Remove(this);
        }
        catch
        {
            // 内部数据异常时直接安全移除，避免残留失效状态。
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>龙炎属性基类：拥有独立持续时间；回合结束时递减，到期移除。</summary>
public abstract class DragonBlazeAttributePower : DragonPower
{
    protected sealed class AttributeData
    {
        public int TurnsLeft;
    }

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("Duration", DragonflameConfig.AttributeDurationTurns)
    };

    protected override object InitInternalData() => new AttributeData { TurnsLeft = DragonflameConfig.AttributeDurationTurns };

    public void RefreshDuration()
    {
        try
        {
            GetInternalData<AttributeData>().TurnsLeft = DragonflameConfig.AttributeDurationTurns;
        }
        catch
        {
            // ignore
        }
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !Owner.IsAlive) return;
        try
        {
            var data = GetInternalData<AttributeData>();
            data.TurnsLeft--;
            if (data.TurnsLeft <= 0)
                await PowerCmd.Remove(this);
        }
        catch
        {
            await PowerCmd.Remove(this);
        }
    }
}

/// <summary>焚烧：使带有龙炎的目标每回合自加配置层数（上限见 DragonflameConfig.ScorchMaxStacks）。</summary>
public sealed class DragonScorchPower : DragonBlazeAttributePower
{
}

/// <summary>爆裂：使带有龙炎的目标在回合开始和结束时各受到一次龙炎伤害。</summary>
public sealed class DragonBurstPower : DragonBlazeAttributePower
{
}

/// <summary>穿透：每回合额外触发配置次数的龙炎伤害。</summary>
public sealed class DragonPiercePower : DragonBlazeAttributePower
{
}

/// <summary>龙鳞/火焰巨人持续护盾：Amount = 每回合补充的护盾值；持续配置回合或直到被打破。</summary>
public sealed class DragonScaleShieldPower : DragonPower
{
    private sealed class Data
    {
        public int TurnsLeft;
        public bool SkipNextGrant;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "blur_power";

    protected override object InitInternalData() => new Data { TurnsLeft = DragonflameConfig.DragonScaleDuration, SkipNextGrant = true };

    public void Configure(int duration)
    {
        try
        {
            var data = GetInternalData<Data>();
            data.TurnsLeft = Math.Max(1, duration);
            // 卡牌打出时已立即给予一次护盾，本回合结束时不再重复补盾。
            data.SkipNextGrant = true;
        }
        catch
        {
            // ignore
        }
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || !Owner.IsAlive) return;
        try
        {
            var data = GetInternalData<Data>();
            data.TurnsLeft--;
            if (data.TurnsLeft <= 0)
                await PowerCmd.Remove(this);
        }
        catch
        {
            await PowerCmd.Remove(this);
        }
    }

    public override async Task BeforeSideTurnEndEarly(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || !Owner.IsAlive || Amount <= 0) return;
        try
        {
            var data = GetInternalData<Data>();
            if (data.SkipNextGrant)
            {
                data.SkipNextGrant = false;
                return;
            }
        }
        catch
        {
            // ignore
        }
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || !Owner.IsAlive) return;
        if (result.TotalDamage <= 0 && result.UnblockedDamage <= 0) return;
        // 护盾被打破（格挡归零）时提前结束。
        if (Owner.Block <= 0)
            await PowerCmd.Remove(this);
    }
}

/// <summary>龙巢：每回合开始时对所有敌人施加 Amount 层龙炎，持续本场战斗。</summary>
public sealed class DragonNestPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        if (Amount <= 0 || !Owner.IsAlive) return;
        var state = Owner.CombatState;
        if (state == null) return;
        Flash();
        foreach (var enemy in state.HittableEnemies.ToList())
        {
            if (!enemy.IsAlive) continue;
            await DragonflameRules.ApplyDragonflameAsync(enemy, Amount, Owner, null);
        }
    }
}

/// <summary>火之君王：所有具有龙炎词条的卡牌费用 -Amount，最低为 0；本场战斗可叠加。</summary>
public sealed class FireMonarchPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demon_form";

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (Amount <= 0 || originalCost <= 0m) return false;
        if (card.Owner != Owner.Player) return false;
        if (card.EnergyCost.CostsX) return false;
        if (card is not DragonCard dc || (dc.Labels & DragonLabel.DragonBlaze) == 0) return false;
        modifiedCost = Math.Max(0m, originalCost - Amount);
        return modifiedCost != originalCost;
    }
}

/// <summary>成神仪式·龙裔状态：每回合开始时获得 Amount 点能量。</summary>
public sealed class AscensionRiteStageZeroPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "dark_embrace";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Amount <= 0 || !Owner.IsAlive) return;
        Flash();
        await PlayerCmd.GainEnergy(Amount, player);
    }
}

/// <summary>成神仪式·第一阶段：每回合多抽牌、龙炎牌费用再减；可叠加。</summary>
public sealed class AscensionRiteStageOnePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demon_form";

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player || Amount <= 0) return count;
        return count + DragonflameConfig.AscensionStage1Draw * Amount;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (Amount <= 0 || originalCost <= 0m) return false;
        if (card.Owner != Owner.Player) return false;
        if (card.EnergyCost.CostsX) return false;
        if (card is not DragonCard dc || (dc.Labels & DragonLabel.DragonBlaze) == 0) return false;
        modifiedCost = Math.Max(0m, originalCost - DragonflameConfig.AscensionStage1Discount * Amount);
        return modifiedCost != originalCost;
    }
}

/// <summary>成神仪式·第二阶段：龙炎牌费用再减；可叠加（生成牌效果在卡牌打出时结算）。</summary>
public sealed class AscensionRiteStageTwoPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demon_form";

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (Amount <= 0 || originalCost <= 0m) return false;
        if (card.Owner != Owner.Player) return false;
        if (card.EnergyCost.CostsX) return false;
        if (card is not DragonCard dc || (dc.Labels & DragonLabel.DragonBlaze) == 0) return false;
        modifiedCost = Math.Max(0m, originalCost - DragonflameConfig.AscensionStage2Discount * Amount);
        return modifiedCost != originalCost;
    }
}

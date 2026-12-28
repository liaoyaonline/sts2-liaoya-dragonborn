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
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>
/// 灼烧强化属性基类（焚烧 / 爆裂 / 穿透）：附加在敌人身上，对灼烧进行加强；拥有独立持续时间，回合结束时递减，到期移除。
/// </summary>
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

/// <summary>焚烧：使带有灼烧的目标每回合自加配置层数（上限见 DragonflameConfig.ScorchMaxStacks）。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_SCORCH_POWER")]
public sealed class DragonScorchPower : DragonBlazeAttributePower
{
}

/// <summary>爆裂：使带有灼烧的目标在回合开始和结束时各结算一次灼烧伤害。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_BURST_POWER")]
public sealed class DragonBurstPower : DragonBlazeAttributePower
{
}

/// <summary>穿透：使带有灼烧的目标每回合额外触发配置次数的灼烧伤害。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_PIERCE_POWER")]
public sealed class DragonPiercePower : DragonBlazeAttributePower
{
}

/// <summary>龙鳞/火焰巨人持续护盾：Amount = 每回合补充的护盾值；持续配置回合或直到被打破。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_SCALE_SHIELD_POWER")]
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

/// <summary>龙巢：每回合开始时对所有敌人施加 Amount 层灼烧，持续本场战斗。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_NEST_POWER")]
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
            await DragonbornRules.ApplyBurnAsync(enemy, Amount, Owner, fromTaggedCard: false, null, allowPierce: false);
        }
    }
}

/// <summary>火之君王：所有具有灼烧（Burn）构筑标签的卡牌费用 -Amount，最低为 0；本场战斗可叠加。</summary>
[BaseLib.Utils.Attributes.CustomID("FIRE_MONARCH_POWER")]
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
        if (card is not DragonCard dc || (dc.Labels & DragonLabel.Burn) == 0) return false;
        modifiedCost = Math.Max(0m, originalCost - Amount);
        return modifiedCost != originalCost;
    }
}

/// <summary>成神仪式·龙裔状态：每回合开始时获得 Amount 点能量。</summary>
[BaseLib.Utils.Attributes.CustomID("ASCENSION_RITE_STAGE_ZERO_POWER")]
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

/// <summary>成神仪式·第一阶段：每回合多抽牌、灼烧词条牌费用再减；可叠加。</summary>
[BaseLib.Utils.Attributes.CustomID("ASCENSION_RITE_STAGE_ONE_POWER")]
public sealed class AscensionRiteStageOnePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demon_form";

    public override LocString Description
    {
        get
        {
            LocString loc = base.Description;
            int stacks = Math.Max(1, Amount);
            loc.Add("Draw", DragonflameConfig.AscensionStage1Draw * stacks);
            loc.Add("Discount", DragonflameConfig.AscensionStage1Discount * stacks);
            return loc;
        }
    }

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
        if (card is not DragonCard dc || (dc.Labels & DragonLabel.Burn) == 0) return false;
        modifiedCost = Math.Max(0m, originalCost - DragonflameConfig.AscensionStage1Discount * Amount);
        return modifiedCost != originalCost;
    }
}

/// <summary>成神仪式·第二阶段：形态标记（按设计文档，第二阶段不再提供费用减免；生成牌效果在卡牌打出时结算）。</summary>
[BaseLib.Utils.Attributes.CustomID("ASCENSION_RITE_STAGE_TWO_POWER")]
public sealed class AscensionRiteStageTwoPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demon_form";
}

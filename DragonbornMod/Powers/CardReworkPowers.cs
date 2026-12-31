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
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>炽热屏障：本回合内，对攻击你的敌人施加 Amount 层灼烧；下个玩家回合开始时移除。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_BLAZING_BARRIER_POWER")]
public sealed class BlazingBarrierPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (Amount <= 0 || !Owner.IsAlive) return;
        if (target != Owner) return;
        if (dealer == null || !dealer.IsAlive || !dealer.IsEnemy) return;
        if (result.TotalDamage <= 0 && result.UnblockedDamage <= 0 && result.BlockedDamage <= 0) return;
        Flash();
        await DragonbornRules.ApplyBurnAsync(dealer, Amount, Owner, fromTaggedCard: false, null, allowPierce: false);
    }
}

/// <summary>寻宝直觉（本回合）：每当你获得一张财宝卡，抽 Amount 张牌；下个玩家回合开始时移除。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_INSIGHT_TURN_POWER")]
public sealed class TreasureInsightTurnPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }

    public async Task OnTreasureTakenAsync(PlayerChoiceContext ctx, int gained)
    {
        if (Amount <= 0 || gained <= 0 || !Owner.IsAlive) return;
        var player = Owner.Player;
        if (player == null) return;
        int draw = Amount * gained;
        Flash();
        await CardPileCmd.Draw(ctx, draw, player);
    }
}

/// <summary>灼热血脉（本回合）：每当你打出一张攻击牌，对随机敌人施加 Amount 层灼烧；下个玩家回合开始时移除。</summary>
[BaseLib.Utils.Attributes.CustomID("BURNING_BLOODLINE_TURN_POWER")]
public sealed class BurningBloodlineTurnPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "flame_barrier_power";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        await PowerCmd.Remove(this);
    }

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

/// <summary>
/// 成神仪式印记：永久保留（本场战斗）。Amount = 印记层数（打出次数，可叠加）。
/// 按阶段自动解锁并累加：龙裔阶段（每回合 +Amount 能量）、红龙魔阶段（每层力量 +1 敏捷 +1、灼烧词条牌费用 -Amount）、
/// 红龙阶段（每层力量 +3 敏捷 +3、每回合多抽 Amount 张牌）。后续变身时自动补上对应阶段加成。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("ASCENSION_RITE_MARK_POWER")]
public sealed class AscensionRiteMarkPower : DragonPower, ITransformListener
{
    public const int Stage1Str = 1;
    public const int Stage1Dex = 1;
    public const int Stage1Discount = 1;
    public const int Stage2Str = 3;
    public const int Stage2Dex = 3;
    public const int Stage2Draw = 1;

    private sealed class Data
    {
        public int UnlockedStage = -1;
        public int Stage1AppliedLayers;
        public int Stage2AppliedLayers;
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "dark_embrace";

    protected override object InitInternalData() => new Data();

    private Data State
    {
        get
        {
            try
            {
                return GetInternalData<Data>();
            }
            catch
            {
                return new Data();
            }
        }
    }

    public override LocString Description
    {
        get
        {
            LocString loc = base.Description;
            int stacks = Math.Max(1, Amount);
            loc.Add("Stacks", stacks);
            loc.Add("Energy", stacks);
            loc.Add("Stage1Str", Stage1Str * stacks);
            loc.Add("Stage1Dex", Stage1Dex * stacks);
            loc.Add("Stage1Discount", Stage1Discount * stacks);
            loc.Add("Stage2Str", Stage2Str * stacks);
            loc.Add("Stage2Dex", Stage2Dex * stacks);
            loc.Add("Stage2Draw", Stage2Draw * stacks);
            return loc;
        }
    }

    /// <summary>按当前形态解锁阶段，并为每一层印记补齐一次性属性加成（力量/敏捷）。</summary>
    public async Task SyncAsync(PlayerChoiceContext ctx, CardModel? card)
    {
        var me = Owner;
        if (me == null || !me.IsAlive || Amount <= 0) return;
        var data = State;
        int stage = DragonbornRules.GetStage(me);
        if (stage > data.UnlockedStage) data.UnlockedStage = stage;

        if (data.UnlockedStage >= 1)
        {
            while (data.Stage1AppliedLayers < Amount)
            {
                data.Stage1AppliedLayers++;
                await PowerCmd.Apply<StrengthPower>(ctx, me, Stage1Str, me, card, silent: true);
                await PowerCmd.Apply<DexterityPower>(ctx, me, Stage1Dex, me, card, silent: true);
            }
        }
        if (data.UnlockedStage >= 2)
        {
            while (data.Stage2AppliedLayers < Amount)
            {
                data.Stage2AppliedLayers++;
                await PowerCmd.Apply<StrengthPower>(ctx, me, Stage2Str, me, card, silent: true);
                await PowerCmd.Apply<DexterityPower>(ctx, me, Stage2Dex, me, card, silent: true);
            }
        }
    }

    public async Task OnTransformAsync(PlayerChoiceContext ctx, int newStage)
    {
        await SyncAsync(ctx, null);
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner.Player || Amount <= 0 || !Owner.IsAlive) return;
        Flash();
        await PlayerCmd.GainEnergy(Amount, player);
    }

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player || Amount <= 0) return count;
        if (State.UnlockedStage < 2) return count;
        return count + Stage2Draw * Amount;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (Amount <= 0 || originalCost <= 0m) return false;
        if (card.Owner != Owner.Player) return false;
        if (card.EnergyCost.CostsX) return false;
        if (State.UnlockedStage < 1) return false;
        if (card is not DragonCard dc || (dc.Labels & DragonLabel.Burn) == 0) return false;
        modifiedCost = Math.Max(0m, originalCost - Stage1Discount * Amount);
        return modifiedCost != originalCost;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Logging;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>
/// 财宝共鸣：每回合开始时随机自动使用财宝堆中的一张财宝卡。
/// 自动使用不支付费用，目标随机；使用后消耗并进入本场消耗堆；财宝堆为空时跳过并提示。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_RESONANCE_POWER")]
public sealed class TreasureResonancePower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        if (Amount <= 0 || !Owner.IsAlive) return;
        int count = TreasureFlowConfig.ResonanceCardsPerTurn;
        if (count <= 0) return;
        var player = Owner.Player;
        if (player == null) return;
        var treasure = DragonbornTreasure.For(player);
        bool usedAny = false;
        for (int i = 0; i < count && Owner.IsAlive; i++)
        {
            var entry = treasure.TakeRandomEntry();
            if (!entry.HasValue)
            {
                if (!usedAny)
                    DragonbornTreasure.NotifyHeapEmpty(Owner);
                break;
            }

            Flash();
            var card = DragonbornTreasure.CreateTreasureCard(player, entry.Value.CardEntry, entry.Value.Upgraded);
            if (card == null)
            {
                Log.Warn("[DragonbornMod] treasure resonance could not create card: " + entry.Value.CardEntry);
                continue;
            }
            usedAny = true;
            try { card.ExhaustOnNextPlay = true; } catch { }

            try
            {
                await CardCmd.AutoPlay(DragonbornRules.Ctx(), card, null);
                if (card.Pile == null || card.Pile.Type != PileType.Exhaust)
                    await CardCmd.Exhaust(DragonbornRules.Ctx(), card);
            }
            catch (Exception e)
            {
                Log.Warn("[DragonbornMod] treasure auto-use failed: " + e.Message);
                try
                {
                    if (card.Pile == null || card.Pile.Type != PileType.Exhaust)
                        await CardCmd.Exhaust(DragonbornRules.Ctx(), card);
                }
                catch { }
            }
        }
    }
}

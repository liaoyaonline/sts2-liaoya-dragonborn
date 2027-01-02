using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>
/// 虚假宝库：每回合开始时，将 Amount 张完全随机的财宝卡（与财宝堆无关）加入手牌，
/// 并确保这些财宝卡拥有「虚无」与「消耗」（已拥有则不重复添加）。
/// </summary>
[BaseLib.Utils.Attributes.CustomID("FALSE_VAULT_POWER")]
public sealed class FalseVaultPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "machine_learning_power";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == null || Owner == null || !Owner.IsAlive || Amount <= 0) return;
        if (player != Owner.Player) return;
        try
        {
            var entries = TreasureRegistry.MonsterToCard.Values.Distinct().ToList();
            if (entries.Count == 0) return;
            var cards = new List<CardModel>();
            for (int i = 0; i < Amount; i++)
            {
                string entry = entries[DragonbornTreasure.RandomIndex(entries.Count, player)];
                var card = DragonbornTreasure.CreateTreasureCard(player, entry, upgraded: false);
                if (card == null) continue;
                // 避免重复添加已有关键词：虚无 / 消耗
                if (!card.Keywords.Contains(CardKeyword.Ethereal))
                    card.AddKeyword(CardKeyword.Ethereal);
                if (!card.Keywords.Contains(CardKeyword.Exhaust))
                    card.AddKeyword(CardKeyword.Exhaust);
                cards.Add(card);
            }
            if (cards.Count == 0) return;
            Flash();
            await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, player);
            await DragonbornRules.NotifyTreasureTakenAsync(Owner, choiceContext, cards.Count);
        }
        catch (System.Exception e)
        {
            ModEntry.Logger.Warn("false vault failed: " + e.Message);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.DevConsole;
using MegaCrit.Sts2.Core.DevConsole.ConsoleCommands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using DragonbornMod.Core;

namespace DragonbornMod.Patches;

/// <summary>
/// 调试控制台 `card` 指令补丁：财宝卡按设计不进入任何卡池（只在宝库/财宝堆流转），
/// 因此不在 ModelDb.AllCards 里，原版指令会报 "Card 'X' not found"。
/// 当原版查不到目标 ID 时，这里按模型 ID 兜底创建（仅限 Mod 已注册且不在卡池中的卡）。
/// </summary>
public static class TreasureConsolePatch
{
    public static void Apply(Harmony harmony)
    {
        var process = AccessTools.Method(typeof(CardConsoleCmd), nameof(CardConsoleCmd.Process));
        if (process == null)
        {
            ModEntry.Logger.Error("CardConsoleCmd.Process not found; treasure console patch skipped.");
        }
        else
        {
            harmony.Patch(process, prefix: new HarmonyMethod(typeof(TreasureConsolePatch), nameof(ProcessPrefix)));
        }

        var completions = AccessTools.Method(typeof(CardConsoleCmd), nameof(CardConsoleCmd.GetArgumentCompletions));
        if (completions != null)
        {
            harmony.Patch(completions, postfix: new HarmonyMethod(typeof(TreasureConsolePatch), nameof(CompletionsPostfix)));
        }
    }

    private static bool ProcessPrefix(Player? issuingPlayer, string[] args, ref CmdResult __result)
    {
        try
        {
            if (args == null || args.Length == 0) return true;
            if (!RunManager.Instance.IsInProgress) return true;
            string cardName = args[0].ToUpperInvariant();
            if (string.IsNullOrEmpty(cardName)) return true;
            // 卡池中的卡（含龙裔专属卡）交给原版处理。
            if (ModelDb.AllCards.Any(c => c.Id.Entry == cardName)) return true;

            CardModel? model = DragonbornTreasure.GetCardModel(cardName);
            if (model == null) return true;

            PileType pile = PileType.Hand;
            if (args.Length >= 2)
            {
                if (!(Enum.TryParse<PileType>(args[1], ignoreCase: true, out pile) && Enum.IsDefined(pile)))
                    return true; // 交给原版报 "Unknown pile"
            }
            if (pile == PileType.Hand)
            {
                if (issuingPlayer == null) return true;
                CardPile hand = pile.GetPile(issuingPlayer);
                if (hand.Cards.Count >= CardPile.MaxCardsInHand)
                {
                    __result = new CmdResult(false, $"The hand is full ({hand.Cards.Count}/{CardPile.MaxCardsInHand}).");
                    return false;
                }
            }
            ICardScope scope;
            if (pile.IsCombatPile())
            {
                scope = CombatManager.Instance.DebugOnlyGetState();
            }
            else
            {
                scope = RunManager.Instance.DebugOnlyGetState();
            }
            if (scope == null || issuingPlayer == null) return true;
            CardModel card = scope.CreateCard(model, issuingPlayer);
            Task task = CardPileCmd.Add(card, pile);
            __result = new CmdResult(task, true, $"Added card '{model.Id.Entry}' to '{pile}'");
            return false;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("console treasure card patch failed: " + e.Message);
            return true;
        }
    }

    private static void CompletionsPostfix(string[] args, ref CompletionResult __result)
    {
        try
        {
            if (args == null || args.Length > 1 || __result?.Candidates == null) return;
            string partial = args.Length == 1 ? args[0] : "";
            foreach (string id in TreasureRegistry.MonsterToCard.Values.Distinct())
            {
                if (!id.StartsWith(partial, StringComparison.OrdinalIgnoreCase)) continue;
                if (!__result.Candidates.Contains(id)) __result.Candidates.Add(id);
            }
            __result.Candidates.Sort(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            // 补全失败不影响指令本身
        }
    }
}

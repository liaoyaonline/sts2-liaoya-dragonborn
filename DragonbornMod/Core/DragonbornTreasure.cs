using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using DragonbornMod.Powers;
using DragonbornMod.Relics;

namespace DragonbornMod.Core;

public static class DragonbornTreasure
{
    public const int InitialEnergy = 5;
    public const int BasePurchaseCost = 3;
    public const int MaxEnergy = 99;

    private sealed class SavedState
    {
        public string RunKey { get; set; } = "";
        public int Energy { get; set; }
        public List<string> Vault { get; set; } = new List<string>();
        public List<string> ClaimedTags { get; set; } = new List<string>();
    }

    private static string _runKey = "";
    private static readonly List<string> VaultEntries = new List<string>();
    private static readonly List<string> ClaimedTags = new List<string>();
    private static readonly Random Rng = new Random();

    public static int Energy { get; private set; }
    public static IReadOnlyList<string> Vault => VaultEntries;
    public static string RunKey => _runKey;

    private static string FilePath => Path.Combine(OS.GetUserDataDir(), "dragonborn_treasure.json");
    private static string CardCategory => ModelDb.GetCategory(typeof(CardModel));

    public static void EnsureForRun(IRunState? runState)
    {
        if (runState == null) return;
        string key;
        try
        {
            string seed = runState.Rng?.StringSeed ?? "";
            string ch = runState.Players.Count > 0 ? runState.Players[0].Character.Id.Entry : "?";
            key = seed + "|" + ch;
        }
        catch
        {
            key = "unknown";
        }
        if (key == _runKey) return;

        _runKey = key;
        Energy = InitialEnergy;
        VaultEntries.Clear();
        ClaimedTags.Clear();

        try
        {
            if (File.Exists(FilePath))
            {
                var saved = JsonSerializer.Deserialize<SavedState>(File.ReadAllText(FilePath));
                if (saved != null && saved.RunKey == key)
                {
                    Energy = Math.Clamp(saved.Energy, 0, MaxEnergy);
                    VaultEntries.AddRange(saved.Vault ?? new List<string>());
                    ClaimedTags.AddRange(saved.ClaimedTags ?? new List<string>());
                }
            }
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] treasure load failed: " + e.Message);
        }
        Save();
    }

    private static void Save()
    {
        try
        {
            var state = new SavedState
            {
                RunKey = _runKey,
                Energy = Energy,
                Vault = VaultEntries.ToList(),
                ClaimedTags = ClaimedTags.TakeLast(80).ToList()
            };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(state));
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] treasure save failed: " + e.Message);
        }
        DragonbornHud.RefreshAll();
    }

    public static void AddEnergy(int amount)
    {
        if (amount == 0) return;
        Energy = Math.Clamp(Energy + amount, 0, MaxEnergy);
        Save();
    }

    public static int GetPurchaseCost(Player? player)
    {
        if (player != null && player.GetRelic<DragonbornTamingCollar>() != null)
            return Math.Max(1, BasePurchaseCost - 1);
        return BasePurchaseCost;
    }

    public static bool TryPurchase(Player player, string cardEntry)
    {
        EnsureForRun(player.RunState);
        int cost = GetPurchaseCost(player);
        if (Energy < cost) return false;
        Energy -= cost;
        VaultEntries.Add(cardEntry);
        Save();
        return true;
    }

    public static string RoomTag(IRunState runState, AbstractRoom room)
    {
        EnsureForRun(runState);
        return _runKey + "#" + runState.CurrentRoomCount + "#" + room.ModelId;
    }

    public static int GetCombatDrop(CombatRoom room, Player player)
    {
        int drop = room.RoomType switch
        {
            RoomType.Monster => 1,
            RoomType.Elite => 2,
            RoomType.Boss => 2,
            _ => 0
        };
        if (drop > 0 && player.GetRelic<DragonbornSpoilsThrone>() != null) drop += 1;
        return drop;
    }

    /// <summary>领取本场战斗的财宝能量奖励（每个房间只能领取一次）。</summary>
    public static bool TryClaimEnergy(Player player, string roomTag, int amount)
    {
        EnsureForRun(player.RunState);
        if (amount <= 0) return false;
        if (ClaimedTags.Contains(roomTag)) return false;
        ClaimedTags.Add(roomTag);
        Energy = Math.Clamp(Energy + amount, 0, MaxEnergy);
        Save();
        return true;
    }

    public static List<string> GetOfferedCards(CombatRoom room)
    {
        var result = new List<string>();
        var seen = new HashSet<string>();
        void AddMonster(MonsterModel? m)
        {
            string? entry = m?.Id.Entry?.ToUpperInvariant();
            if (entry == null) return;
            if (!TreasureRegistry.MonsterToCard.TryGetValue(entry, out var cardEntry)) return;
            if (seen.Add(cardEntry)) result.Add(cardEntry);
        }
        try
        {
            foreach (var e in room.Enemies) AddMonster(e.Monster);
            foreach (var m in room.Encounter.SpawnedEnemies) AddMonster(m);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] collect treasure offers failed: " + e.Message);
        }
        return result;
    }

    public static CardModel? GetCardModel(string cardEntry)
    {
        try
        {
            return ModelDb.GetByIdOrNull<CardModel>(new ModelId(CardCategory, cardEntry));
        }
        catch
        {
            return null;
        }
    }

    public static string GetCardTitle(string cardEntry)
    {
        return GetCardModel(cardEntry)?.Title ?? cardEntry;
    }

    private static string? PickRandomEntry()
    {
        if (VaultEntries.Count == 0) return null;
        return VaultEntries[Rng.Next(VaultEntries.Count)];
    }

    public static async Task<int> GainRandomAsync(Creature me, PlayerChoiceContext ctx, int count)
    {
        if (me == null || !me.IsAlive || count <= 0) return 0;
        EnsureForRun(me.Player?.RunState);
        if (VaultEntries.Count == 0) return 0;
        int wanted = count + (me.HasPower<LegionOverlordPower>() ? 1 : 0);
        var picks = new List<string>();
        for (int i = 0; i < wanted; i++)
        {
            var pick = PickRandomEntry();
            if (pick != null) picks.Add(pick);
        }
        return await AddPicksToHandAsync(me, ctx, picks);
    }

    public static async Task<int> GainFirstAsync(Creature me, PlayerChoiceContext ctx, int count)
    {
        if (me == null || !me.IsAlive || count <= 0) return 0;
        EnsureForRun(me.Player?.RunState);
        if (VaultEntries.Count == 0) return 0;
        int wanted = count + (me.HasPower<LegionOverlordPower>() ? 1 : 0);
        var picks = new List<string>();
        for (int i = 0; i < VaultEntries.Count && picks.Count < wanted; i++)
            picks.Add(VaultEntries[i]);
        return await AddPicksToHandAsync(me, ctx, picks);
    }

    private static async Task<int> AddPicksToHandAsync(Creature me, PlayerChoiceContext ctx, List<string> picks)
    {
        var player = me.Player;
        var state = me.CombatState;
        if (player == null || state == null || picks.Count == 0) return 0;
        var cards = new List<CardModel>();
        foreach (var entry in picks)
        {
            var canonical = GetCardModel(entry);
            if (canonical == null)
            {
                Log.Warn("[DragonbornMod] treasure card not found: " + entry);
                continue;
            }
            cards.Add(state.CreateCard(canonical, player));
        }
        if (cards.Count == 0) return 0;
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, player);
        return cards.Count;
    }
}

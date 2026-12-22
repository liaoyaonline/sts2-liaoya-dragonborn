using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using DragonbornMod.Cards;
using DragonbornMod.Powers;
using DragonbornMod.Relics;

namespace DragonbornMod.Core;

/// <summary>财宝堆条目：记录财宝卡条目与当前升级状态；与藏宝库完全独立。</summary>
public readonly struct TreasureHeapEntry
{
    public string CardEntry { get; }
    public bool Upgraded { get; }

    public TreasureHeapEntry(string cardEntry, bool upgraded = false)
    {
        CardEntry = cardEntry ?? "";
        Upgraded = upgraded;
    }
}

public static class DragonbornTreasure
{
    public const int InitialEnergy = 5;
    public const int BasePurchaseCost = 3;
    public const int MaxEnergy = 99;
    /// <summary>自定义奖励写入原版存档时的占位金币值；读档后由 ModifyRewards 补丁识别并重建。</summary>
    public const int SerializedPlaceholderGold = -777;

    /// <summary>房间结束时发放的财宝奖励记录（用于读档后恢复财宝卡选项）。</summary>
    public sealed class PendingRoomReward
    {
        public string RoomTag { get; set; } = "";
        public int EnergyAmount { get; set; }
        public bool EnergyClaimed { get; set; }
        public List<string> OfferedCards { get; set; } = new List<string>();
        public List<string> ClaimedCards { get; set; } = new List<string>();
    }

    private sealed class SavedState
    {
        public string RunKey { get; set; } = "";
        public int Energy { get; set; }
        public List<string> Vault { get; set; } = new List<string>();
        public List<string> ClaimedTags { get; set; } = new List<string>();
        public List<PendingRoomReward> PendingRewards { get; set; } = new List<PendingRoomReward>();
    }

    private static string _runKey = "";
    private static readonly List<string> VaultEntries = new List<string>();
    // 财宝堆：每场战斗开始时从藏宝库深拷贝出的独立快照（重复条目表示数量）。
    // 当前藏宝库数据仅包含卡牌 ID 列表（无额外强化/状态字段）；此列表与藏宝库完全分离，
    // 对财宝堆的增删改不会回写藏宝库或存档。升级状态仅保存在本场战斗的财宝堆条目中。
    private static readonly List<TreasureHeapEntry> HeapEntries = new List<TreasureHeapEntry>();
    private static readonly List<string> ClaimedTags = new List<string>();
    private static readonly List<PendingRoomReward> PendingRoomRewards = new List<PendingRoomReward>();
    private static readonly Random Rng = new Random();

    public static int Energy { get; private set; }
    public static IReadOnlyList<string> Vault => VaultEntries;
    public static IReadOnlyList<TreasureHeapEntry> Heap => HeapEntries;
    public static string RunKey => _runKey;
    public static int RandomIndex(int count) => count <= 0 ? 0 : Rng.Next(count);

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
        HeapEntries.Clear();
        ClaimedTags.Clear();
        PendingRoomRewards.Clear();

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
                    PendingRoomRewards.AddRange(saved.PendingRewards ?? new List<PendingRoomReward>());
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
                ClaimedTags = ClaimedTags.TakeLast(80).ToList(),
                PendingRewards = PendingRoomRewards.TakeLast(20).ToList()
            };
            File.WriteAllText(FilePath, JsonSerializer.Serialize(state));
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] treasure save failed: " + e.Message);
        }
        DragonbornHud.RefreshAll();
        DragonbornHeapHud.RefreshAll();
    }

    /// <summary>对战开始时从藏宝库深拷贝一份财宝堆快照；后续对财宝堆的增删/升级不影响藏宝库。</summary>
    public static void BeginCombatHeap(Player? player)
    {
        EnsureForRun(player?.RunState);
        HeapEntries.Clear();
        HeapEntries.AddRange(VaultEntries.Select(e => new TreasureHeapEntry(e, false)));
        Log.Info($"[DragonbornMod] heap initialized from vault with {HeapEntries.Count} card(s)");
        DragonbornHeapHud.RefreshAll();
    }

    public static bool AddHeapEntry(string cardEntry, bool upgraded = false)
        => AddHeapEntry(new TreasureHeapEntry(cardEntry, upgraded));

    public static bool AddHeapEntry(TreasureHeapEntry entry)
    {
        if (string.IsNullOrEmpty(entry.CardEntry)) return false;
        HeapEntries.Add(entry);
        DragonbornHeapHud.RefreshAll();
        return true;
    }

    public static bool RemoveHeapEntry(string cardEntry)
    {
        int index = HeapEntries.FindIndex(e => e.CardEntry == cardEntry);
        if (index < 0) return false;
        HeapEntries.RemoveAt(index);
        DragonbornHeapHud.RefreshAll();
        return true;
    }

    public static bool RemoveHeapEntryAt(int index)
    {
        if (index < 0 || index >= HeapEntries.Count) return false;
        HeapEntries.RemoveAt(index);
        DragonbornHeapHud.RefreshAll();
        return true;
    }

    public static void ClearHeap()
    {
        HeapEntries.Clear();
        DragonbornHeapHud.RefreshAll();
    }

    /// <summary>将财宝堆中所有财宝卡标记为已升级；只影响本场财宝堆，不影响藏宝库。</summary>
    public static int UpgradeAllHeap()
    {
        int upgraded = 0;
        for (int i = 0; i < HeapEntries.Count; i++)
        {
            if (HeapEntries[i].Upgraded) continue;
            HeapEntries[i] = new TreasureHeapEntry(HeapEntries[i].CardEntry, true);
            upgraded++;
        }
        if (upgraded > 0)
            DragonbornHeapHud.RefreshAll();
        return upgraded;
    }

    /// <summary>随机取出一张财宝堆条目并从财宝堆移除（不影响藏宝库）。</summary>
    public static TreasureHeapEntry? TakeRandomEntry()
    {
        if (HeapEntries.Count == 0) return null;
        int index = Rng.Next(HeapEntries.Count);
        var entry = HeapEntries[index];
        HeapEntries.RemoveAt(index);
        DragonbornHeapHud.RefreshAll();
        return entry;
    }

    /// <summary>获取怪物对应的财宝卡条目（用于卡牌效果与怪物悬浮预览）。</summary>
    public static string? GetMonsterTreasureEntry(Creature? enemy)
    {
        try
        {
            string? entry = enemy?.Monster?.Id.Entry?.ToUpperInvariant();
            if (entry == null) return null;
            return TreasureRegistry.MonsterToCard.TryGetValue(entry, out var cardEntry) ? cardEntry : null;
        }
        catch
        {
            return null;
        }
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

    /// <summary>取得（或新建）某房间的待领财宝奖励记录；同一房间重复调用不会覆盖已有选项。</summary>
    public static PendingRoomReward GetOrCreatePendingReward(string roomTag, int energyAmount, IEnumerable<string>? offered)
    {
        var rec = PendingRoomRewards.FirstOrDefault(r => r.RoomTag == roomTag);
        if (rec == null)
        {
            rec = new PendingRoomReward
            {
                RoomTag = roomTag,
                EnergyAmount = Math.Max(0, energyAmount),
                EnergyClaimed = ClaimedTags.Contains(roomTag)
            };
            if (offered != null)
                rec.OfferedCards.AddRange(offered.Where(e => !string.IsNullOrEmpty(e)).Distinct());
            PendingRoomRewards.Add(rec);
            Save();
        }
        else if (rec.OfferedCards.Count == 0 && offered != null)
        {
            var list = offered.Where(e => !string.IsNullOrEmpty(e)).Distinct().ToList();
            if (list.Count > 0)
            {
                rec.OfferedCards.AddRange(list);
                Save();
            }
        }
        return rec;
    }

    public static void MarkEnergyRewardClaimed(string roomTag)
    {
        if (string.IsNullOrEmpty(roomTag)) return;
        var rec = PendingRoomRewards.FirstOrDefault(r => r.RoomTag == roomTag);
        if (rec == null || rec.EnergyClaimed) return;
        rec.EnergyClaimed = true;
        Save();
    }

    public static void MarkCardRewardClaimed(string roomTag, string cardEntry)
    {
        if (string.IsNullOrEmpty(roomTag) || string.IsNullOrEmpty(cardEntry)) return;
        var rec = PendingRoomRewards.FirstOrDefault(r => r.RoomTag == roomTag);
        if (rec == null || rec.ClaimedCards.Contains(cardEntry)) return;
        rec.ClaimedCards.Add(cardEntry);
        Save();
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

    /// <summary>创建一张财宝卡实例；upgraded=true 时创建为已升级状态。</summary>
    public static CardModel? CreateTreasureCard(Player? player, string cardEntry, bool upgraded)
    {
        if (player == null || string.IsNullOrEmpty(cardEntry)) return null;
        try
        {
            var canonical = GetCardModel(cardEntry);
            if (canonical == null) return null;
            var state = player.Creature.CombatState;
            if (state == null) return null;
            var card = state.CreateCard(canonical, player);
            if (upgraded) UpgradeCard(card);
            return card;
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] create treasure card failed (" + cardEntry + "): " + e.Message);
            return null;
        }
    }

    /// <summary>将卡牌升级到当前升级等级上限（用于复制升级版本与财宝堆展示）。</summary>
    public static void UpgradeCard(CardModel? card)
    {
        if (card == null) return;
        try
        {
            if (card.IsUpgradable)
            {
                UpgradeInternalCompat(card);
                card.FinalizeUpgradeInternal();
            }
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] upgrade treasure card failed: " + e.Message);
        }
    }

    private static void UpgradeInternalCompat(CardModel card)
    {
        // v0.115.x: UpgradeInternal(bool silent = false)；v0.111.1: UpgradeInternal() 无参。
        var type = typeof(CardModel);
        var withBool = type.GetMethod("UpgradeInternal", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
            null, new[] { typeof(bool) }, null);
        if (withBool != null)
        {
            withBool.Invoke(card, new object[] { true });
            return;
        }
        var noArg = type.GetMethod("UpgradeInternal", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance,
            null, Type.EmptyTypes, null);
        noArg?.Invoke(card, null);
    }

    /// <summary>获取财宝堆条目用于界面展示的卡牌模型（保留升级状态）。</summary>
    public static CardModel? GetDisplayModel(TreasureHeapEntry entry, Player? owner = null)
    {
        var model = GetCardModel(entry.CardEntry);
        if (model == null) return null;
        try
        {
            var mutable = model.ToMutable();
            if (entry.Upgraded) UpgradeCard(mutable);
            if (owner != null) mutable.Owner = owner;
            return mutable;
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] treasure display setup failed: " + e.Message);
            return model;
        }
    }

    private static TreasureHeapEntry? PickRandomEntry()
    {
        if (HeapEntries.Count == 0) return null;
        return HeapEntries[Rng.Next(HeapEntries.Count)];
    }

    /// <summary>从财宝堆随机抽取并移除 count 张财宝卡加入手牌；不足时按实际数量并提示。</summary>
    public static async Task<int> GainRandomAsync(Creature me, PlayerChoiceContext ctx, int count)
        => await TakeRandomToHandAsync(me, ctx, count, false);

    /// <summary>从财宝堆随机抽取并移除 count 张财宝卡，以升级状态加入手牌；不足时按实际数量并提示。</summary>
    public static async Task<int> GainRandomUpgradedAsync(Creature me, PlayerChoiceContext ctx, int count)
        => await TakeRandomToHandAsync(me, ctx, count, true);

    /// <summary>
    /// 从财宝堆随机抽取并移除最多 count 张财宝卡（含红龙宝库额外 +1）加入手牌。
    /// 财宝堆不足时按实际数量抽取并弹出“财宝堆不足”提示；不会复制已有财宝卡。
    /// </summary>
    public static async Task<int> TakeRandomToHandAsync(Creature me, PlayerChoiceContext ctx, int count, bool forceUpgraded)
    {
        if (me == null || !me.IsAlive || count <= 0) return 0;
        EnsureForRun(me.Player?.RunState);
        if (HeapEntries.Count == 0)
        {
            NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");
            return 0;
        }
        int wanted = count + (me.HasPower<LegionOverlordPower>() ? 1 : 0);
        var picks = new List<TreasureHeapEntry>();
        for (int i = 0; i < wanted && HeapEntries.Count > 0; i++)
        {
            var entry = TakeRandomEntry();
            if (!entry.HasValue) break;
            picks.Add(forceUpgraded ? new TreasureHeapEntry(entry.Value.CardEntry, true) : entry.Value);
        }
        if (picks.Count < wanted)
        {
            Log.Info($"[DragonbornMod] treasure heap short: requested {wanted}, available {picks.Count}");
            NotifyHeapFailure(me, "DRAGON_HEAP_SHORT");
        }
        if (picks.Count == 0) return 0;
        return await AddPicksToHandAsync(me, ctx, picks);
    }

    /// <summary>从财宝堆按顺序取出最多 count 张财宝卡（并移除）加入手牌。</summary>
    public static async Task<int> GainFirstAsync(Creature me, PlayerChoiceContext ctx, int count)
    {
        if (me == null || !me.IsAlive || count <= 0) return 0;
        EnsureForRun(me.Player?.RunState);
        if (HeapEntries.Count == 0)
        {
            NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");
            return 0;
        }
        int wanted = count + (me.HasPower<LegionOverlordPower>() ? 1 : 0);
        var picks = new List<TreasureHeapEntry>();
        for (int i = 0; i < wanted && HeapEntries.Count > 0; i++)
        {
            picks.Add(HeapEntries[0]);
            HeapEntries.RemoveAt(0);
        }
        if (picks.Count > 0) DragonbornHeapHud.RefreshAll();
        if (picks.Count < wanted)
        {
            Log.Info($"[DragonbornMod] treasure heap short: requested {wanted}, available {picks.Count}");
            NotifyHeapFailure(me, "DRAGON_HEAP_SHORT");
        }
        return await AddPicksToHandAsync(me, ctx, picks);
    }

    /// <summary>开库取宝：从财宝堆随机的 options 张牌中选择 1 张财宝卡置入手牌，并把选中的那张从财宝堆移除。</summary>
    public static async Task<int> GainRandomChoiceAsync(Creature me, PlayerChoiceContext ctx, int options)
    {
        if (me == null || !me.IsAlive || options <= 0) return 0;
        EnsureForRun(me.Player?.RunState);
        var player = me.Player;
        if (player == null) return 0;
        if (HeapEntries.Count == 0)
        {
            NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");
            return 0;
        }
        var indices = new List<int>();
        var pool = Enumerable.Range(0, HeapEntries.Count).ToList();
        for (int i = 0; i < options && pool.Count > 0; i++)
        {
            int k = Rng.Next(pool.Count);
            indices.Add(pool[k]);
            pool.RemoveAt(k);
        }
        var display = new List<CardModel>();
        var map = new List<int>();
        foreach (int idx in indices)
        {
            var model = GetDisplayModel(HeapEntries[idx], player);
            if (model == null) continue;
            display.Add(model);
            map.Add(idx);
        }
        if (display.Count == 0)
        {
            NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");
            return 0;
        }
        CardModel? selected;
        if (display.Count == 1)
        {
            selected = display[0];
        }
        else
        {
            var prefs = new CardSelectorPrefs(new LocString("cards", "DRAGONBORN_SACRIFICE.selection"), 1)
            {
                Cancelable = true
            };
            selected = (await CardSelectCmd.FromSimpleGrid(ctx, display, player, prefs)).FirstOrDefault();
        }
        if (selected == null) return 0;
        int di = display.IndexOf(selected);
        if (di < 0 || di >= map.Count) return 0;
        int heapIndex = map[di];
        if (heapIndex < 0 || heapIndex >= HeapEntries.Count) return 0;
        var entry = HeapEntries[heapIndex];
        if (!RemoveHeapEntryAt(heapIndex)) return 0;
        Log.Info($"[DragonbornMod] sacrifice took {entry.CardEntry} from heap (remaining {HeapEntries.Count})");
        var card = CreateTreasureCard(player, entry.CardEntry, entry.Upgraded);
        if (card == null) return 0;
        await CardPileCmd.AddGeneratedCardsToCombat(new[] { card }, PileType.Hand, player);
        await DragonbornRules.NotifyTreasureTakenAsync(me, ctx);
        return 1;
    }

    /// <summary>拾荒：将消耗堆中的第一张财宝卡移入手牌；返回移入数量（0 表示消耗堆没有财宝卡）。</summary>
    public static async Task<int> TakeExhaustTreasureToHandAsync(Creature me, PlayerChoiceContext ctx)
    {
        var player = me?.Player;
        if (me == null || player == null || !me.IsAlive) return 0;
        var exhaustPile = PileType.Exhaust.GetPile(player);
        var card = exhaustPile.Cards.FirstOrDefault(c => c is MonsterTreasureCard);
        if (card == null) return 0;
        await CardPileCmd.Add(card, PileType.Hand);
        return 1;
    }

    /// <summary>宝库异能：将消耗堆中的所有财宝卡移出战斗并存入财宝堆；返回存入数量。</summary>
    public static async Task<int> StoreExhaustTreasureToHeapAsync(Creature me)
    {
        var player = me?.Player;
        if (me == null || player == null || !me.IsAlive) return 0;
        var exhaustPile = PileType.Exhaust.GetPile(player);
        var cards = exhaustPile.Cards.Where(c => c is MonsterTreasureCard).ToList();
        int count = 0;
        foreach (var card in cards)
        {
            string entry = card.Id.Entry;
            bool upgraded = card.IsUpgraded;
            try { await CardPileCmd.RemoveFromCombat(card); }
            catch (Exception e) { Log.Warn("[DragonbornMod] vault transfer remove failed: " + e.Message); continue; }
            if (AddHeapEntry(entry, upgraded)) count++;
        }
        return count;
    }

    public static void NotifyHeapEmpty(Creature? me) => NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");

    public static void NotifyNoMonsterTreasure(Creature? me) => NotifyHeapFailure(me, "DRAGON_NO_MONSTER_TREASURE");

    private static void NotifyHeapFailure(Creature? me, string locKey)
    {
        try
        {
            string text = new LocString("card_keywords", locKey).GetFormattedText();
            Log.Info("[DragonbornMod] treasure draw failed: " + text);
            if (me == null || !me.IsAlive) return;
            var bubble = NThoughtBubbleVfx.Create(text, me, 2.0);
            if (bubble == null) return;
            NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(bubble);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] treasure failure hint failed: " + e.Message);
        }
    }

    private static async Task<int> AddPicksToHandAsync(Creature me, PlayerChoiceContext ctx, List<TreasureHeapEntry> picks)
    {
        var player = me.Player;
        var state = me.CombatState;
        if (player == null || state == null || picks.Count == 0) return 0;
        var cards = new List<CardModel>();
        foreach (var entry in picks)
        {
            var card = CreateTreasureCard(player, entry.CardEntry, entry.Upgraded);
            if (card == null)
            {
                Log.Warn("[DragonbornMod] treasure card not found: " + entry.CardEntry);
                continue;
            }
            cards.Add(card);
        }
        if (cards.Count == 0) return 0;
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, player);
        await DragonbornRules.NotifyTreasureTakenAsync(me, ctx);
        return cards.Count;
    }
}

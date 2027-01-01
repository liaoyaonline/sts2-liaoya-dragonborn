using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using DragonbornMod.Cards;
using DragonbornMod.Characters;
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

public sealed class DragonbornTreasure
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

    // 游戏同步会更新既有 Player 实例；每个玩家对象持有独立状态，新开或重载不会复用旧对象。
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Player, DragonbornTreasure> States = new();
    private readonly Player _player;
    private readonly string _runKey;
    private readonly List<string> VaultEntries = new();
    private readonly List<TreasureHeapEntry> HeapEntries = new();
    private readonly List<string> ClaimedTags = new();
    private readonly List<PendingRoomReward> PendingRoomRewards = new();
    private ICombatState? _heapCombatState;

    public static DragonbornTreasure For(Player player) => States.GetValue(player, p => new DragonbornTreasure(p));

    private bool _hopperRewardPending;

    /// <summary>「偷窃草蜢」·贼手顺取：本场战斗结束后发放随机药水与一次额外三选一卡牌奖励。</summary>
    public bool HopperRewardPending
    {
        get => _hopperRewardPending;
        set => _hopperRewardPending = value;
    }

    /// <summary>读取并清除贼手顺取的待发放标记。</summary>
    public bool ConsumeHopperReward()
    {
        bool pending = _hopperRewardPending;
        _hopperRewardPending = false;
        return pending;
    }

    public int Energy { get; private set; } = InitialEnergy;
    public IReadOnlyList<string> Vault => VaultEntries;
    public IReadOnlyList<TreasureHeapEntry> Heap => EnsureCombatReady() ? HeapEntries : Array.Empty<TreasureHeapEntry>();

    // 回退不使用本地随机数，避免缺失 RNG 时各客户端选出不同结果。
    public static int RandomIndex(int count, Player? player)
        => count <= 1 ? 0 : player?.RunState?.Rng?.CombatCardGeneration?.NextInt(count) ?? 0;

    private static string FilePath => Path.Combine(OS.GetUserDataDir(), "dragonborn_treasure.json");
    private static string CardCategory => ModelDb.GetCategory(typeof(CardModel));
    private bool IsLocalPlayer => !LocalContext.NetId.HasValue || LocalContext.IsMe(_player);

    private DragonbornTreasure(Player player)
    {
        _player = player;
        var run = player.RunState;
        _runKey = (run.Rng?.StringSeed ?? "") + "|" + (run.Players.FirstOrDefault()?.Character.Id.Entry ?? "?");
        bool loadedFromRelic = ReadRelicState();
        if (!IsLocalPlayer || player.Character is not Dragonborn) return;
        try
        {
            if (File.Exists(FilePath))
            {
                var saved = JsonSerializer.Deserialize<SavedState>(File.ReadAllText(FilePath));
                if (saved?.RunKey == _runKey)
                {
                    if (!loadedFromRelic)
                    {
                        Energy = Math.Clamp(saved.Energy, 0, MaxEnergy);
                        VaultEntries.AddRange(saved.Vault ?? new List<string>());
                    }
                    ClaimedTags.AddRange(saved.ClaimedTags ?? new List<string>());
                    PendingRoomRewards.AddRange(saved.PendingRewards ?? new List<PendingRoomReward>());
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("treasure load failed: " + e.Message);
        }
        WriteRelicState();
    }

    private void WriteRelicState()
    {
        if (!IsLocalPlayer) return;
        try
        {
            string vaultData = string.Join("\n", VaultEntries);
            foreach (var relic in _player.Relics.OfType<DragonRelic>())
            {
                relic.TreasureVaultData = vaultData;
                relic.TreasureEnergyData = Energy;
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("write relic treasure state failed: " + e.Message);
        }
    }

    private bool ReadRelicState()
    {
        try
        {
            var relic = _player.Relics.OfType<DragonRelic>().FirstOrDefault(r => r.TreasureEnergyData >= 0);
            if (relic == null) return false;
            Energy = Math.Clamp(relic.TreasureEnergyData, 0, MaxEnergy);
            VaultEntries.Clear();
            foreach (string raw in (relic.TreasureVaultData ?? "").Split('\n'))
            {
                string entry = raw.Trim();
                if (entry.Length > 0) VaultEntries.Add(entry);
            }
            return true;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("read relic treasure state failed: " + e.Message);
            return false;
        }
    }

    private void Save()
    {
        if (!IsLocalPlayer || _player.Character is not Dragonborn) return;
        WriteRelicState();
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
            ModEntry.Logger.Warn("treasure save failed: " + e.Message);
        }
        DragonbornHud.RefreshAll();
        DragonbornHeapHud.RefreshAll();
    }

    // 仅在进入新的战斗时从该玩家自己的遗物快照初始化；绝不覆盖战斗中已消耗的财宝堆。
    public bool EnsureCombatReady()
    {
        var combat = _player.Creature.CombatState;
        if (combat == null) return false;
        if (ReferenceEquals(_heapCombatState, combat)) return true;
        // 新战斗开始：清理上一场遗留的待发放标记
        _hopperRewardPending = false;
        if (!IsLocalPlayer)
        {
            // 联机的开战同步会更新远端 Player 的遗物；只在新战斗开始时重读。
            Energy = InitialEnergy;
            VaultEntries.Clear();
            ReadRelicState();
        }
        HeapEntries.Clear();
        HeapEntries.AddRange(VaultEntries.Select(e => new TreasureHeapEntry(e, false)));
        _heapCombatState = combat;
        ModEntry.Logger.Info($"heap initialized for player {_player.NetId}: {HeapEntries.Count} card(s)");
        return true;
    }

    public bool AddHeapEntry(string cardEntry, bool upgraded = false)
    {
        if (string.IsNullOrEmpty(cardEntry) || !EnsureCombatReady()) return false;
        HeapEntries.Add(new TreasureHeapEntry(cardEntry, upgraded));
        DragonbornHeapHud.RefreshAll();
        return true;
    }

    public bool RemoveHeapEntryAt(int index)
    {
        if (!EnsureCombatReady() || index < 0 || index >= HeapEntries.Count) return false;
        HeapEntries.RemoveAt(index);
        DragonbornHeapHud.RefreshAll();
        return true;
    }

    public void ClearHeap()
    {
        if (!EnsureCombatReady()) return;
        HeapEntries.Clear();
        DragonbornHeapHud.RefreshAll();
    }

    public int UpgradeAllHeap()
    {
        if (!EnsureCombatReady()) return 0;
        int upgraded = 0;
        for (int i = 0; i < HeapEntries.Count; i++)
        {
            if (HeapEntries[i].Upgraded) continue;
            HeapEntries[i] = new TreasureHeapEntry(HeapEntries[i].CardEntry, true);
            upgraded++;
        }
        if (upgraded > 0) DragonbornHeapHud.RefreshAll();
        return upgraded;
    }

    public TreasureHeapEntry? TakeRandomEntry()
    {
        if (!EnsureCombatReady() || HeapEntries.Count == 0) return null;
        int index = RandomIndex(HeapEntries.Count, _player);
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

    public void AddEnergy(int amount)
    {
        if (amount == 0) return;
        Energy = Math.Clamp(Energy + amount, 0, MaxEnergy);
        Save();
    }

    public static int GetPurchaseCost(Player? player)
    {
        if (player != null && player.GetRelic<DragonbornTamingCollar>() is { } collar)
            return Math.Max(1, BasePurchaseCost - collar.DynamicVars["Discount"].IntValue);
        return BasePurchaseCost;
    }

    public bool TryPurchase(Player player, string cardEntry)
    {
        int cost = GetPurchaseCost(player);
        if (Energy < cost) return false;
        Energy -= cost;
        VaultEntries.Add(cardEntry);
        Save();
        return true;
    }

    public string RoomTag(IRunState runState, AbstractRoom room)
    {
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
        if (drop > 0 && player.GetRelic<DragonbornSpoilsThrone>() is { } throne) drop += throne.DynamicVars["BonusEnergy"].IntValue;
        return drop;
    }

    /// <summary>领取本场战斗的财宝能量奖励（每个房间只能领取一次）。</summary>
    public bool TryClaimEnergy(Player player, string roomTag, int amount)
    {
        if (amount <= 0) return false;
        if (ClaimedTags.Contains(roomTag)) return false;
        ClaimedTags.Add(roomTag);
        Energy = Math.Clamp(Energy + amount, 0, MaxEnergy);
        Save();
        return true;
    }

    /// <summary>取得（或新建）某房间的待领财宝奖励记录；同一房间重复调用不会覆盖已有选项。</summary>
    public PendingRoomReward GetOrCreatePendingReward(string roomTag, int energyAmount, IEnumerable<string>? offered)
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

    public void MarkEnergyRewardClaimed(string roomTag)
    {
        if (string.IsNullOrEmpty(roomTag)) return;
        var rec = PendingRoomRewards.FirstOrDefault(r => r.RoomTag == roomTag);
        if (rec == null || rec.EnergyClaimed) return;
        rec.EnergyClaimed = true;
        Save();
    }

    public void MarkCardRewardClaimed(string roomTag, string cardEntry)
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
            ModEntry.Logger.Warn("collect treasure offers failed: " + e.Message);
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
            ModEntry.Logger.Warn("create treasure card failed (" + cardEntry + "): " + e.Message);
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
            ModEntry.Logger.Warn("upgrade treasure card failed: " + e.Message);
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
            ModEntry.Logger.Warn("treasure display setup failed: " + e.Message);
            return model;
        }
    }

    /// <summary>从财宝堆随机抽取并移除 count 张财宝卡加入手牌；不足时按实际数量并提示。</summary>
    public async Task<int> GainRandomAsync(Creature me, PlayerChoiceContext ctx, int count)
        => await TakeRandomToHandAsync(me, ctx, count, false);

    /// <summary>从财宝堆随机抽取并移除 count 张财宝卡，以升级状态加入手牌；不足时按实际数量并提示。</summary>
    public async Task<int> GainRandomUpgradedAsync(Creature me, PlayerChoiceContext ctx, int count)
        => await TakeRandomToHandAsync(me, ctx, count, true);

    /// <summary>
    /// 从财宝堆随机抽取并移除最多 count 张财宝卡（含红龙宝库额外 +1）加入手牌。
    /// 财宝堆不足时按实际数量抽取并弹出“财宝堆不足”提示；不会复制已有财宝卡。
    /// </summary>
    public async Task<int> TakeRandomToHandAsync(Creature me, PlayerChoiceContext ctx, int count, bool forceUpgraded)
    {
        if (me == null || !me.IsAlive || count <= 0) return 0;
        if (!ReferenceEquals(me.Player, _player) || !EnsureCombatReady()) return 0;
        if (HeapEntries.Count == 0)
        {
            NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");
            return 0;
        }
        int wanted = count;
        var picks = new List<TreasureHeapEntry>();
        for (int i = 0; i < wanted && HeapEntries.Count > 0; i++)
        {
            var entry = TakeRandomEntry();
            if (!entry.HasValue) break;
            picks.Add(forceUpgraded ? new TreasureHeapEntry(entry.Value.CardEntry, true) : entry.Value);
        }
        if (picks.Count < wanted)
        {
            ModEntry.Logger.Info($"treasure heap short: requested {wanted}, available {picks.Count}");
            NotifyHeapFailure(me, "DRAGON_HEAP_SHORT");
        }
        if (picks.Count == 0) return 0;
        return await AddPicksToHandAsync(me, ctx, picks);
    }

    /// <summary>从财宝堆按顺序取出最多 count 张财宝卡（并移除）加入手牌。</summary>
    public async Task<int> GainFirstAsync(Creature me, PlayerChoiceContext ctx, int count)
    {
        if (me == null || !me.IsAlive || count <= 0) return 0;
        if (!ReferenceEquals(me.Player, _player) || !EnsureCombatReady()) return 0;
        if (HeapEntries.Count == 0)
        {
            NotifyHeapFailure(me, "DRAGON_HEAP_EMPTY");
            return 0;
        }
        int wanted = count;
        var picks = new List<TreasureHeapEntry>();
        for (int i = 0; i < wanted && HeapEntries.Count > 0; i++)
        {
            picks.Add(HeapEntries[0]);
            HeapEntries.RemoveAt(0);
        }
        if (picks.Count > 0) DragonbornHeapHud.RefreshAll();
        if (picks.Count < wanted)
        {
            ModEntry.Logger.Info($"treasure heap short: requested {wanted}, available {picks.Count}");
            NotifyHeapFailure(me, "DRAGON_HEAP_SHORT");
        }
        return await AddPicksToHandAsync(me, ctx, picks);
    }

    /// <summary>开库取宝：从财宝堆随机的 options 张牌中选择 1 张财宝卡置入手牌，并把选中的那张从财宝堆移除。</summary>
    public async Task<int> GainRandomChoiceAsync(Creature me, PlayerChoiceContext ctx, int options)
    {
        if (me == null || !me.IsAlive || options <= 0) return 0;
        if (!ReferenceEquals(me.Player, _player) || !EnsureCombatReady()) return 0;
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
            int k = RandomIndex(pool.Count, player);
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
        ModEntry.Logger.Info($"sacrifice took {entry.CardEntry} from heap (remaining {HeapEntries.Count})");
        var card = CreateTreasureCard(player, entry.CardEntry, entry.Upgraded);
        if (card == null) return 0;
        await CardPileCmd.AddGeneratedCardsToCombat(new[] { card }, PileType.Hand, player);
        await DragonbornRules.NotifyTreasureTakenAsync(me, ctx, 1);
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

    /// <summary>统计消耗堆中的财宝卡数量。</summary>
    public static int CountExhaustTreasure(Creature? me)
    {
        var player = me?.Player;
        if (me == null || player == null || !me.IsAlive) return 0;
        var exhaustPile = PileType.Exhaust.GetPile(player);
        return exhaustPile.Cards.Count(c => c is MonsterTreasureCard);
    }

    /// <summary>宝库召回：将消耗堆中的所有财宝卡移出战斗并存入财宝堆；返回存入数量。</summary>
    public async Task<int> StoreExhaustTreasureToHeapAsync(Creature me)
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
            catch (Exception e) { ModEntry.Logger.Warn("vault transfer remove failed: " + e.Message); continue; }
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
            ModEntry.Logger.Info("treasure draw failed: " + text);
            if (me == null || !me.IsAlive) return;
            DragonbornVoice.ShowCardBubble(me, () => NThoughtBubbleVfx.Create(text, me, 2.0));
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("treasure failure hint failed: " + e.Message);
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
                ModEntry.Logger.Warn("treasure card not found: " + entry.CardEntry);
                continue;
            }
            cards.Add(card);
        }
        if (cards.Count == 0) return 0;
        await CardPileCmd.AddGeneratedCardsToCombat(cards, PileType.Hand, player);
        await DragonbornRules.NotifyTreasureTakenAsync(me, ctx, cards.Count);
        return cards.Count;
    }
}

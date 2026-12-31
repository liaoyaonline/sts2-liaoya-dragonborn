using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Powers;

namespace DragonbornMod.Core;

/// <summary>
/// 卡牌提示文本（HoverTip）自动补全：
/// 扫描卡牌描述里染色的关键词（[gold]易伤[/gold]、[gold]灼烧[/gold] …），
/// 按当前语言的能力 / 关键词 / 卡牌名称匹配对应的提示方框，避免逐张卡手写 ExtraHoverTips 时漏掉关键词。
/// </summary>
public static class DragonHoverTips
{
    private static readonly Regex GoldSpan = new(@"\[gold\](.*?)\[/gold\]", RegexOptions.Compiled);
    private static readonly object Gate = new();
    private static Dictionary<string, IHoverTip>? _catalog;

    /// <summary>卡牌描述的原始本地化文本（含 [gold] 等标记）。</summary>
    public static string RawDescription(CardModel card)
    {
        try
        {
            return card.Description.GetRawText() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>把卡牌自己声明的提示与描述里关键词对应的提示合并（按标题去重）。</summary>
    public static IEnumerable<IHoverTip> FromDescription(string? raw, IEnumerable<IHoverTip>? declared)
    {
        var result = new List<IHoverTip>();
        if (declared != null)
        {
            foreach (var t in declared) result.Add(t);
        }
        if (string.IsNullOrEmpty(raw)) return result;

        Dictionary<string, IHoverTip> catalog;
        try
        {
            catalog = Catalog;
        }
        catch
        {
            return result;
        }
        if (catalog.Count == 0) return result;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tip in result)
        {
            if (tip is HoverTip ht && !string.IsNullOrEmpty(ht.Title)) seen.Add(ht.Title!);
        }

        foreach (Match m in GoldSpan.Matches(raw))
        {
            string word = m.Groups[1].Value.Trim();
            if (word.Length == 0 || seen.Contains(word)) continue;
            if (!catalog.TryGetValue(word, out var tip)) continue;
            if (!(tip is HoverTip h) || string.IsNullOrEmpty(h.Title)) continue;
            seen.Add(word);
            result.Add(tip);
        }
        return result;
    }

    private static Dictionary<string, IHoverTip> Catalog
    {
        get
        {
            if (_catalog != null) return _catalog;
            lock (Gate)
            {
                if (_catalog != null) return _catalog;
                _catalog = Build();
                return _catalog;
            }
        }
    }

    private static Dictionary<string, IHoverTip> Build()
    {
        var map = new Dictionary<string, IHoverTip>(StringComparer.OrdinalIgnoreCase);

        void Add(string? title, IHoverTip? tip)
        {
            if (tip == null || string.IsNullOrWhiteSpace(title)) return;
            string t = title!.Trim();
            if (t.Length == 0 || map.ContainsKey(t)) return;
            map[t] = tip;
        }

        // 能力（原版 + mod）：力量、敏捷、易伤、虚弱、覆甲、人工制品、灼烧、龙裔能量、飞行……
        try
        {
            foreach (var p in ModelDb.AllPowers)
            {
                try { Add(p.Title.GetFormattedText(), HoverTipFactory.FromPower(p)); }
                catch { }
            }
        }
        catch { }

        // 卡牌关键词：保留、消耗、虚无、固有、奇巧……
        try
        {
            foreach (CardKeyword k in Enum.GetValues(typeof(CardKeyword)))
            {
                try
                {
                    string prefix = MegaCrit.Sts2.Core.Helpers.StringHelper.Slugify(k.ToString());
                    string title = new LocString("card_keywords", prefix + ".title").GetFormattedText();
                    Add(title, HoverTipFactory.FromKeyword(k));
                }
                catch { }
            }
        }
        catch { }

        // 卡牌：晕眩、衍生物等
        try
        {
            foreach (var c in ModelDb.AllCards)
            {
                try { Add(c.Title, HoverTipFactory.FromCard(c)); }
                catch { }
            }
        }
        catch { }

        // mod 的 card_keywords 表：财宝、藏宝库、财宝堆、成神仪式、财宝能量……
        try
        {
            var table = LocManager.Instance?.GetTable("card_keywords");
            if (table != null)
            {
                foreach (string key in table.Keys)
                {
                    if (!key.EndsWith(".title", StringComparison.Ordinal)) continue;
                    string descKey = key.Substring(0, key.Length - ".title".Length) + ".description";
                    if (!table.HasEntry(descKey)) continue;
                    string descRaw = table.GetRawText(descKey) ?? string.Empty;
                    if (descRaw.Contains("{")) continue;
                    try
                    {
                        string title = (table.GetRawText(key) ?? string.Empty).Trim();
                        if (title.Length == 0) continue;
                        Add(title, new HoverTip(new LocString("card_keywords", key), new LocString("card_keywords", descKey)));
                    }
                    catch { }
                }
            }
        }
        catch { }

        // 常见别名（描述里习惯写法与状态名不一致时）
        try
        {
            var block = HoverTipFactory.Static(StaticHoverTip.Block);
            Add("格挡", block);
            Add("Block", block);
            var energy = HoverTipFactory.Static(StaticHoverTip.Energy);
            Add("能量", energy);
            Add("Energy", energy);
        }
        catch { }

        try
        {
            var tempHp = HoverTipFactory.FromPower(ModelDb.Power<DragonTempHpPower>());
            Add("临时生命", tempHp);
            Add("临时血量", tempHp);
            Add("Temp HP", tempHp);
        }
        catch { }

        try
        {
            var treasure = new HoverTip(
                new LocString("card_keywords", "DRAGON_TREASURE.title"),
                new LocString("card_keywords", "DRAGON_TREASURE.description"));
            foreach (var w in new[] { "财宝卡", "财宝", "Treasure Card", "Treasure card", "Treasure Cards", "Treasure Card(s)", "Treasure card(s)", "Treasure" })
                Add(w, treasure);
        }
        catch { }

        try
        {
            var form = HoverTipFactory.FromPower(ModelDb.Power<DragonFormPower>());
            foreach (var w in new[] { "红龙", "红龙魔", "龙裔阶段", "红龙魔阶段", "红龙阶段", "Dragonborn", "Red Dragon Fiend", "Red Dragon" })
                Add(w, form);
        }
        catch { }

        return map;
    }
}

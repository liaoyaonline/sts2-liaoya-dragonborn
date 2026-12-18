using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;

namespace DragonbornMod.Core;

/// <summary>
/// 在 LocManager 切语言时把 mod 目录下 localization/&lt;lang&gt;/*.json 合并进游戏 LocTable。
/// 不依赖 PCK：DLL 与 localization 同目录即可。
/// </summary>
public static class DragonLocalization
{
    private static string? _modDir;
    private static Dictionary<string, Dictionary<string, Dictionary<string, string>>>? _cache;

    public static void Install(Harmony harmony)
    {
        var target = AccessTools.Method(typeof(LocManager), "SetLanguageInternal");
        if (target == null)
        {
            Log.Error("[DragonbornMod] LocManager.SetLanguageInternal not found; localization will be missing.");
            return;
        }
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(DragonLocalization), nameof(SetLanguageInternalPostfix)));
    }

    private static void SetLanguageInternalPostfix(LocManager __instance, string language)
    {
        try
        {
            Inject(__instance, language);
        }
        catch (Exception e)
        {
            Log.Error("[DragonbornMod] localization inject failed: " + e);
        }
    }

    private static void Inject(LocManager manager, string language)
    {
        var tablesField = AccessTools.Field(typeof(LocManager), "_tables");
        if (tablesField == null) return;
        var tables = tablesField.GetValue(manager) as Dictionary<string, LocTable>;
        if (tables == null) return;

        var all = LoadAll();
        if (all.Count == 0) return;

        var eng = all.TryGetValue("eng", out var e) ? e : new Dictionary<string, Dictionary<string, string>>();
        var active = all.TryGetValue(language, out var a) ? a : new Dictionary<string, Dictionary<string, string>>();

        var tableNames = new HashSet<string>(eng.Keys);
        foreach (var k in active.Keys) tableNames.Add(k);

        foreach (var tableName in tableNames)
        {
            if (!tables.TryGetValue(tableName, out var table))
            {
                table = new LocTable(tableName, new Dictionary<string, string>());
                tables[tableName] = table;
            }
            if (eng.TryGetValue(tableName, out var engDict)) table.MergeWith(engDict);
            if (active.TryGetValue(tableName, out var actDict)) table.MergeWith(actDict);
        }
    }

    private static Dictionary<string, Dictionary<string, Dictionary<string, string>>> LoadAll()
    {
        if (_cache != null) return _cache;
        var result = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>();
        string? dir = FindModDir();
        if (dir != null)
        {
            string locRoot = Path.Combine(dir, "localization");
            if (Directory.Exists(locRoot))
            {
                foreach (var langDir in Directory.GetDirectories(locRoot))
                {
                    string lang = Path.GetFileName(langDir);
                    var tableMap = new Dictionary<string, Dictionary<string, string>>();
                    foreach (var file in Directory.GetFiles(langDir, "*.json"))
                    {
                        string tableName = Path.GetFileNameWithoutExtension(file);
                        try
                        {
                            using var doc = JsonDocument.Parse(File.ReadAllText(file));
                            var dict = new Dictionary<string, string>();
                            foreach (var prop in doc.RootElement.EnumerateObject())
                            {
                                if (prop.Value.ValueKind == JsonValueKind.String)
                                    dict[prop.Name] = prop.Value.GetString() ?? "";
                            }
                            tableMap[tableName] = dict;
                        }
                        catch (Exception ex)
                        {
                            Log.Error($"[DragonbornMod] bad localization file {file}: {ex.Message}");
                        }
                    }
                    result[lang] = tableMap;
                }
            }
        }
        _cache = result;
        return result;
    }

    private static string? FindModDir()
    {
        if (_modDir != null) return _modDir;
        try
        {
            string asm = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(asm))
            {
                string? d = Path.GetDirectoryName(asm);
                if (d != null && Directory.Exists(Path.Combine(d, "localization")))
                {
                    _modDir = d;
                    return d;
                }
            }
        }
        catch
        {
            // ignore
        }
        return null;
    }
}

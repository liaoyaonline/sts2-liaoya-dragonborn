using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using DragonbornMod.Core;
using DragonbornMod.Patches;

namespace DragonbornMod;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    /// <summary>与 BaseLib 使用同一套游戏日志模块，按 Mod 名标记上下文。</summary>
    public static readonly MegaCrit.Sts2.Core.Logging.Logger Logger =
        new("DragonbornMod", MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        try
        {
            var baseLib = typeof(BaseLib.BaseLibMain).Assembly.GetName().Version;
            Logger.Info("BaseLib dependency loaded: " + baseLib + " (initialized=" + BaseLib.BaseLibMain.IsMainThread + ")");
        }
        catch (Exception e)
        {
            Logger.Error("BaseLib dependency unavailable: " + e.Message);
        }

        var harmony = new Harmony("dragonbornmod.patches");
        try
        {
            DragonbornPatches.Apply(harmony);
            Logger.Info("Core Harmony patches installed.");
        }
        catch (Exception e)
        {
            Logger.Error("Core patch failed: " + e);
        }
        try
        {
            DragonLocalization.Install(harmony);
            Logger.Info("Localization patch installed.");
        }
        catch (Exception e)
        {
            Logger.Error("Localization patch failed: " + e);
        }
    }
}

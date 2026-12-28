using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using DragonbornMod.Core;
using DragonbornMod.Patches;

namespace DragonbornMod;

[ModInitializer(nameof(Initialize))]
public static class ModEntry
{
    public static void Initialize()
    {
        try
        {
            var baseLib = typeof(BaseLib.BaseLibMain).Assembly.GetName().Version;
            Log.Info("[DragonbornMod] BaseLib dependency loaded: " + baseLib + " (initialized=" + BaseLib.BaseLibMain.IsMainThread + ")");
        }
        catch (Exception e)
        {
            Log.Error("[DragonbornMod] BaseLib dependency unavailable: " + e.Message);
        }

        var harmony = new Harmony("dragonbornmod.patches");
        try
        {
            DragonbornPatches.Apply(harmony);
            Log.Info("[DragonbornMod] Core Harmony patches installed.");
        }
        catch (Exception e)
        {
            Log.Error("[DragonbornMod] Core patch failed: " + e);
        }
        try
        {
            DragonLocalization.Install(harmony);
            Log.Info("[DragonbornMod] Localization patch installed.");
        }
        catch (Exception e)
        {
            Log.Error("[DragonbornMod] Localization patch failed: " + e);
        }
    }
}

using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Powers;

namespace DragonbornMod.Core;

/// <summary>龙裔能力图标映射与原版图集读取辅助（与 BaseLib CustomPowerModel 图标钩子配合）。</summary>
public static class DragonPowerIcons
{
    public static string? Resolve(PowerModel power)
    {
        return power switch
        {
            DragonNextTurnEnergyPower => "energy_next_turn_power",
            DragonScaleShieldPower => "blur_power",
            DragonNestPower => "noxious_fumes_power",
            BurningBloodlinePower => "envenom_power",
            EmberHarvestPower => "rage_power",
            TreasureScentPower => "machine_learning_power",
            DragonTempHpPower => "buffer_power",
            BurnBurstMasteryPower => "accelerant_power",
            TreasureAxebotRebootPower => "buffer_power",
            TreasureBygoneEffigyPower => "intangible_power",
            TreasureCalcifiedRitualPower => "demon_form_power",
            TreasureCubexCadencePower => "adaptable_power",
            TreasureDevotedRitualPower => "ritual_power",
            TreasureEntomancerHivePower => "flame_barrier_power",
            TreasureExoskeletonSavePower => "hard_to_kill_power",
            TreasureKinPriestPrayerPower => "vicious_power",
            TreasureLagavulinBulwarkPower => "unmovable_power",
            TreasureLivingFogMiasmaPower => "noxious_fumes_power",
            TreasureMagiShieldPower => "curious_power",
            TreasureMechaKnightForgePower => "despair_power",
            TreasureMysteriousOathPower => "enrage_power",
            TreasureParafrightIllusionPower => "flutter_power",
            TreasureQueenMajestyPower => "demesne_power",
            TreasureSpinyToadThornsPower => "thorns_power",
            TreasureTheObscuraStepPower => "vigor_power",
            TreasureWaterfallSteamPower => "hailstorm_power",
            _ => null
        };
    }

    public static Texture2D? LoadPowerAtlasIcon(string spriteId)
    {
        try
        {
            string path = ImageHelper.GetImagePath("atlases/power_atlas.sprites/" + spriteId + ".tres");
            Texture2D? tex = null;
            if (ResourceLoader.Exists(path))
            {
                try { tex = PreloadManager.Cache.GetTexture2D(path); } catch { }
                if (tex == null || !GodotObject.IsInstanceValid(tex))
                    tex = ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse);
                if (tex != null && GodotObject.IsInstanceValid(tex))
                    return tex;
            }
            Log.Warn("[DragonbornMod] vanilla power icon missing: " + spriteId);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] vanilla power icon failed (" + spriteId + "): " + e.Message);
        }
        return null;
    }

    public static Texture2D? LoadFlightIcon()
    {
        try
        {
            string path = ImageHelper.GetImagePath("packed/modifiers/flight.png");
            Texture2D? tex = null;
            if (ResourceLoader.Exists(path))
            {
                try { tex = PreloadManager.Cache.GetTexture2D(path); } catch { }
                if (tex == null || !GodotObject.IsInstanceValid(tex))
                    tex = ResourceLoader.Load<Texture2D>(path);
                if (tex != null && GodotObject.IsInstanceValid(tex))
                    return tex;
            }
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] vanilla flight icon failed: " + e.Message);
        }
        return null;
    }
}

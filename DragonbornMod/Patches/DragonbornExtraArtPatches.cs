using System;
using System.Collections;
using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using DragonbornMod.Characters;
using DragonbornMod.Core;

namespace DragonbornMod.Patches;

/// <summary>
/// 角色专属外观补丁：商店龙裔商人、龙裔卡牌拖尾、联机猜拳/拾取手型。
/// 这些贴图走散装 PNG，不使用 BaseLib 的 ResourceLoader 资源路径，避免无 PCK 时加载失败。
/// </summary>
internal static class DragonbornExtraArtPatches
{
    private static readonly FieldInfo? MerchantPlayersField =
        AccessTools.Field(typeof(NMerchantRoom), "_players");
    private static readonly FieldInfo? MerchantVisualsField =
        AccessTools.Field(typeof(NMerchantRoom), "_playerVisuals");

    public static void Apply(Harmony harmony)
    {
        SafePatch(harmony,
            AccessTools.Method(typeof(NMerchantRoom), "AfterRoomIsLoaded"),
            postfix: new HarmonyMethod(typeof(DragonbornExtraArtPatches), nameof(MerchantAfterRoomIsLoadedPostfix)));
        SafePatch(harmony,
            AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation)),
            postfix: new HarmonyMethod(typeof(DragonbornExtraArtPatches), nameof(MerchantPlayAnimationPostfix)));

        SafePatch(harmony,
            AccessTools.Method(typeof(NCardTrailVfx), nameof(NCardTrailVfx.Create)),
            postfix: new HarmonyMethod(typeof(DragonbornExtraArtPatches), nameof(CardTrailCreatePostfix)));

        PatchGetter(harmony, typeof(CharacterModel), "ArmPointingTexture", nameof(ArmPointingTexturePrefix));
        PatchGetter(harmony, typeof(CharacterModel), "ArmRockTexture", nameof(ArmRockTexturePrefix));
        PatchGetter(harmony, typeof(CharacterModel), "ArmPaperTexture", nameof(ArmPaperTexturePrefix));
        PatchGetter(harmony, typeof(CharacterModel), "ArmScissorsTexture", nameof(ArmScissorsTexturePrefix));
    }

    private static void PatchGetter(Harmony harmony, Type type, string property, string prefixName)
    {
        try
        {
            PropertyInfo? prop = type.GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo? getter = prop?.GetGetMethod(true);
            SafePatch(harmony, getter,
                prefix: new HarmonyMethod(typeof(DragonbornExtraArtPatches), prefixName));
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"failed to patch {type.Name}.{property}: {e.Message}");
        }
    }

    private static void SafePatch(Harmony harmony, MethodInfo? target, HarmonyMethod? prefix = null, HarmonyMethod? postfix = null)
    {
        if (target == null)
        {
            ModEntry.Logger.Warn("extra art patch target missing: " + (prefix?.method?.Name ?? postfix?.method?.Name));
            return;
        }
        try
        {
            harmony.Patch(target, prefix: prefix, postfix: postfix);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn($"failed to patch {target.DeclaringType?.Name}.{target.Name}: {e.Message}");
        }
    }

    // ---------------- 商店龙裔商人 ----------------

    private static void MerchantAfterRoomIsLoadedPostfix(NMerchantRoom __instance)
    {
        try
        {
            if (__instance == null || !GodotObject.IsInstanceValid(__instance)) return;
            if (MerchantPlayersField == null || MerchantVisualsField == null) return;
            if (MerchantPlayersField.GetValue(__instance) is not IList players) return;
            if (MerchantVisualsField.GetValue(__instance) is not IList visuals) return;

            int count = Math.Min(players.Count, visuals.Count);
            for (int i = 0; i < count; i++)
            {
                if (players[i] is Player player && player.Character is Dragonborn &&
                    visuals[i] is NMerchantCharacter character)
                {
                    DragonbornMerchantVisual.Attach(character);
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("merchant room art patch failed: " + e.Message);
        }
    }

    private static void MerchantPlayAnimationPostfix(NMerchantCharacter __instance, string __0)
    {
        if (__instance == null) return;
        DragonbornMerchantVisual.OnPlayAnimation(__instance, __0);
    }

    // ---------------- 龙裔出牌拖尾 ----------------

    private static void CardTrailCreatePostfix(Control __0, NCardTrailVfx __result)
    {
        try
        {
            if (__result == null || !GodotObject.IsInstanceValid(__result)) return;
            if (DragonbornCardTrailStyle.IsDragonbornCard(__0))
                DragonbornCardTrailStyle.Style(__result);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("card trail postfix failed: " + e.Message);
        }
    }

    // ---------------- 联机猜拳 / 拾取手型 ----------------

    private static bool ArmPointingTexturePrefix(CharacterModel __instance, ref Texture2D __result)
        => UseDragonHand(__instance, "point", ref __result);

    private static bool ArmRockTexturePrefix(CharacterModel __instance, ref Texture2D __result)
        => UseDragonHand(__instance, "rock", ref __result);

    private static bool ArmPaperTexturePrefix(CharacterModel __instance, ref Texture2D __result)
        => UseDragonHand(__instance, "paper", ref __result);

    private static bool ArmScissorsTexturePrefix(CharacterModel __instance, ref Texture2D __result)
        => UseDragonHand(__instance, "scissors", ref __result);

    private static bool UseDragonHand(CharacterModel instance, string pose, ref Texture2D __result)
    {
        if (instance is not Dragonborn) return true;
        Texture2D? tex = DragonArt.Load("ui/hands/multiplayer_hand_dragonborn_" + pose);
        if (tex == null) return true;
        __result = tex;
        return false;
    }
}

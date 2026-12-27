using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Achievements;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.PotionLab;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using DragonbornMod.Cards;
using DragonbornMod.Characters;
using DragonbornMod.Core;
using DragonbornMod.Powers;
using DragonbornMod.Relics;
using DragonbornMod.Potions;
using DragonbornMod.Pools;

namespace DragonbornMod.Patches;

/// <summary>
/// 原生路线补丁：角色名单、角色占位资源路径、成就映射、自定义美术（卡图/Power/遗物/立绘/头像）、
/// 古老牙齿与欧洛巴斯映射。
/// </summary>
public static class DragonbornPatches
{
    public static void Apply(Harmony harmony)
    {
        // ---- 龙裔单人模式 A1-A10 难度选择 ----
        PatchDragonbornAscension(harmony);

        harmony.Patch(GetPropertyGetter(typeof(CharacterModel), nameof(CharacterModel.RunWonAchievement)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RunWonPrefix)));

        // ---- 自定义美术 ----
        SafePatch(harmony, GetPropertyGetter(typeof(CharacterModel), "IconTexture"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CharacterIconTexturePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(CharacterModel), "IconOutlineTexture"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CharacterIconOutlineTexturePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(CardModel), nameof(CardModel.Portrait)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CardPortraitPrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(PowerModel), nameof(PowerModel.Icon)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(PowerIconTexturePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(PowerModel), nameof(PowerModel.BigIcon)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(PowerIconTexturePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(RelicModel), nameof(RelicModel.Icon)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RelicIconPrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(RelicModel), nameof(RelicModel.IconOutline)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RelicIconOutlinePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(RelicModel), nameof(RelicModel.BigIcon)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RelicIconPrefix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCreature), nameof(NCreature.SetAnimationTrigger)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CreatureTriggerPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(Creature), nameof(Creature.GainBlockInternal)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CreatureGainBlockPostfix)));
        SafePatch(harmony, GetPropertyGetter(typeof(Creature), nameof(Creature.HoverTips)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CreatureHoverTipsPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCreature), "OnFocus"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CreatureOnFocusPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCharacterSelectButton), "Init"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(SelectButtonArtPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCharacterSelectButton), "UnlockIfPossible"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(SelectButtonArtPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.SelectCharacter)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CharacterSelectBgPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCharacterSelectScreen), "DoRandomCharacterChange"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CharacterSelectRandomBgPostfix)));

        // ---- 药水图标 ----
        SafePatch(harmony, GetPropertyGetter(typeof(PotionModel), nameof(PotionModel.Image)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(PotionImagePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(PotionModel), nameof(PotionModel.Outline)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(PotionOutlinePrefix)));
        SafePatch(harmony, GetPropertyGetter(typeof(PotionModel), nameof(PotionModel.LargeImage)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(PotionImagePrefix)));

        // ---- 怪物意图显示（飞行时显示全额伤害 + 括号减半后伤害） ----
        SafePatch(harmony, AccessTools.Method(typeof(AttackIntent), nameof(AttackIntent.GetSingleDamage)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(AttackIntentGetSingleDamagePrefix)));
        SafePatch(harmony, AccessTools.Method(typeof(NIntent), "UpdateVisuals"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(NIntentUpdateVisualsPostfix)));

        // ---- 百科大全 / 奖励界面 ----
        SafePatch(harmony, AccessTools.Method(typeof(NCardLibrary), "_Ready"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CardLibraryReadyPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCardLibraryGrid), "GetCardVisibility"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CardLibraryVisibilityPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCardLibraryGrid), "_Ready"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CardLibraryGridReadyPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCardLibrary), "ShowCardDetail"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CardLibraryShowDetailPrefix)));
        SafePatch(harmony, AccessTools.Method(typeof(NRelicCollectionCategory), "LoadRelicNodes"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RelicCollectionLoadNodesPrefix)));
        SafePatch(harmony, AccessTools.Method(typeof(NPotionLabCategory), "LoadPotions"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(PotionLabLoadPrefix)));

        // ---- 顶部栏财宝 HUD / 搜刮奖励 ----
        SafePatch(harmony, AccessTools.Method(typeof(NTopBar), nameof(NTopBar.Initialize)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(TopBarInitializePostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(Hook), nameof(Hook.ModifyRewards)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(ModifyRewardsPostfix)));

        // ---- 原版纪念检查：龙裔角色跳过（原版对未知角色会抛 ArgumentOutOfRangeException，导致战斗结算卡住） ----
        SafePatch(harmony, AccessTools.Method(typeof(ProgressSaveManager), "CheckFifteenElitesDefeatedEpoch"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(SkipLegacyEpochCheckPrefix)));
        SafePatch(harmony, AccessTools.Method(typeof(ProgressSaveManager), "CheckFifteenBossesDefeatedEpoch"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(SkipLegacyEpochCheckPrefix)));
        SafePatch(harmony, AccessTools.Method(typeof(ProgressSaveManager), "ObtainCharUnlockEpoch"),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(SkipLegacyEpochCheckPrefix)));

        // ---- 主菜单：龙裔 mod 设置入口 ----
        SafePatch(harmony, AccessTools.Method(typeof(NMainMenu), nameof(NMainMenu._Ready)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(MainMenuReadyPostfix)));

        // ---- 战斗财宝堆初始化与左下角入口 ----
        SafePatch(harmony, AccessTools.Method(typeof(CombatManager), nameof(CombatManager.SetUpCombat)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CombatSetupPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCombatUi), nameof(NCombatUi.Activate)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CombatUiActivatePostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCombatPilesContainer), nameof(NCombatPilesContainer.Disable)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CombatPilesDisablePostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NCombatPilesContainer), nameof(NCombatPilesContainer.Enable)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(CombatPilesEnablePostfix)));

        // ---- 火堆休息场景：龙裔替换铁甲战士立绘 ----
        SafePatch(harmony, AccessTools.Method(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter.Create)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RestSiteCharacterCreatePostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NRestSiteRoom), "BeforeExitingRoom"),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RestSiteBeforeExitingPostfix)));

        // ---- 商店场景：龙裔替换铁甲战士商人立绘 ----
        SafePatch(harmony, AccessTools.Method(typeof(NMerchantRoom), nameof(NMerchantRoom._Ready)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(MerchantRoomReadyPostfix)));
        SafePatch(harmony, AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter.PlayAnimation)),
            prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(MerchantCharacterPlayAnimationPrefix)));

        // ---- 生命条右端临时血量徽章 ----
        SafePatch(harmony, AccessTools.Method(typeof(NHealthBar), nameof(NHealthBar.RefreshValues)),
            postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(HealthBarRefreshValuesPostfix)));

        // ---- 跨版本 Hook：生命损失修正与死亡监听（v0.111.1 与 v0.115.x 方法签名不同） ----
        PatchAbstractModelHooks(harmony);

        // ---- 塔顶建筑师：为龙裔补充对话，修复胜利流程中断 ----
        PatchArchitectDialogues(harmony);

        // ---- 先古映射 ----
        var tooth = TryGetPropertyGetter(typeof(ArchaicTooth), "TranscendenceUpgrades");
        if (tooth != null)
            harmony.Patch(tooth, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(TranscendencePostfix)));
        else
            ModEntry.Logger.Error("ArchaicTooth.TranscendenceUpgrades not found; ancient upgrade mapping skipped.");

        var orobas = TryGetPropertyGetter(typeof(TouchOfOrobas), "RefinementUpgrades");
        if (orobas != null)
            harmony.Patch(orobas, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(RefinementPostfix)));
        else
            ModEntry.Logger.Error("TouchOfOrobas.RefinementUpgrades not found; starter relic upgrade skipped.");
    }

    private static void SafePatch(Harmony harmony, MethodInfo? target, HarmonyMethod? prefix = null, HarmonyMethod? postfix = null)
    {
        if (target == null)
        {
            ModEntry.Logger.Warn("patch target missing: " + (prefix?.method?.Name ?? postfix?.method?.Name));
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

    private static MethodInfo GetPropertyGetter(Type type, string propName)
    {
        return TryGetPropertyGetter(type, propName) ?? throw new MissingMethodException(type.FullName, "get_" + propName);
    }

    private static MethodInfo? TryGetPropertyGetter(Type type, string propName)
    {
        var prop = type.GetProperty(propName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        return prop?.GetGetMethod(true);
    }

    private static bool RunWonPrefix(CharacterModel __instance, ref Achievement __result)
    {
        if (__instance is not Dragonborn) return true;
        __result = Achievement.IroncladWin;
        return false;
    }

    // ---------------- 角色美术 ----------------

    private static bool CharacterIconTexturePrefix(CharacterModel __instance, ref Texture2D __result)
    {
        if (__instance is not Dragonborn) return true;
        var tex = DragonArt.Load("characters/icon");
        if (tex == null) return true;
        __result = tex;
        return false;
    }

    private static bool CharacterIconOutlineTexturePrefix(CharacterModel __instance, ref Texture2D __result)
    {
        if (__instance is not Dragonborn) return true;
        var tex = DragonArt.Load("characters/icon_outline");
        if (tex == null) return true;
        __result = tex;
        return false;
    }

    private static void CreatureTriggerPostfix(NCreature __instance, string trigger)
    {
        try
        {
            if (__instance.Visuals is DragonbornVisuals v) v.PlayTrigger(trigger);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("creature trigger fx failed: " + e.Message);
        }
    }

    private static void CreatureGainBlockPostfix(Creature __instance, decimal amount)
    {
        try
        {
            if (__instance == null || amount <= 0m) return;
            if (__instance.Player?.Character is not Dragonborn) return;
            var node = __instance.GetCreatureNode();
            if (node?.Visuals is DragonbornVisuals v) v.PlayBlock();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("creature block fx failed: " + e.Message);
        }
    }

    private static void SelectButtonArtPostfix(NCharacterSelectButton __instance)
    {
        try
        {
            var charField = AccessTools.Field(typeof(NCharacterSelectButton), "_character");
            var iconField = AccessTools.Field(typeof(NCharacterSelectButton), "_icon");
            var iconAddField = AccessTools.Field(typeof(NCharacterSelectButton), "_iconAdd");
            if (charField == null || iconField == null) return;
            if (charField.GetValue(__instance) is not Dragonborn) return;
            var tex = DragonArt.Load("characters/select");
            if (tex == null) return;
            if (iconField.GetValue(__instance) is TextureRect icon) icon.Texture = tex;
            if (iconAddField?.GetValue(__instance) is TextureRect iconAdd) iconAdd.Texture = tex;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("select button art failed: " + e.Message);
        }
    }

    private static void CharacterSelectBgPostfix(NCharacterSelectScreen __instance, NCharacterSelectButton charSelectButton)
    {
        try
        {
            if (charSelectButton == null || charSelectButton.IsLocked) return;
            if (charSelectButton.Character is not Dragonborn) return;
            ReplaceDragonbornSelectBg(__instance);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("select background failed: " + e.Message);
        }
    }

    private static void CharacterSelectRandomBgPostfix(NCharacterSelectScreen __instance, Player player)
    {
        try
        {
            if (player?.Character is not Dragonborn) return;
            ReplaceDragonbornSelectBg(__instance);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("random select background failed: " + e.Message);
        }
    }

    private static void ReplaceDragonbornSelectBg(NCharacterSelectScreen screen)
    {
        var bg = AccessTools.Field(typeof(NCharacterSelectScreen), "_bgContainer")?.GetValue(screen) as Control;
        if (bg == null) return;
        var tex = DragonArt.Load("characters/select_bg");
        if (tex == null) return;

        foreach (Node child in bg.GetChildren())
        {
            bg.RemoveChild(child);
            child.QueueFree();
        }

        var rect = new TextureRect
        {
            Name = "DragonbornSelectBgImage",
            Texture = tex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        rect.AnchorLeft = 0f;
        rect.AnchorTop = 0f;
        rect.AnchorRight = 1f;
        rect.AnchorBottom = 1f;
        rect.OffsetLeft = 0f;
        rect.OffsetTop = 0f;
        rect.OffsetRight = 0f;
        rect.OffsetBottom = 0f;
        bg.AddChild(rect);
    }

    // ---------------- 卡图 / Power / 遗物图标 ----------------

    private static bool CardPortraitPrefix(CardModel __instance, ref Texture2D __result)
    {
        string? art = null;
        if (__instance is DragonCard dc) art = dc.ArtFile;
        else if (__instance is MonsterTreasureCard tc)
        {
            var portrait = MonsterPortraitRenderer.GetPortrait(tc)
                ?? DragonTreasureArt.GetPortrait(tc.MonsterEntry);
            if (portrait != null)
            {
                __result = portrait;
                return false;
            }
            art = tc.ArtFile;
        }
        if (__instance is DragonCard && !string.IsNullOrEmpty(__instance.Id?.Entry))
        {
            // 重构后的逐卡专属卡图：art/cards_v2/<卡牌ID>.png 优先
            var own = DragonArt.Load("cards_v2/" + __instance.Id.Entry);
            if (own != null)
            {
                __result = own;
                return false;
            }
        }
        if (art != null)
        {
            var tex = DragonArt.Load("cards/" + art);
            if (tex != null)
            {
                __result = tex;
                return false;
            }
        }
        return true;
    }

    private static bool PotionImagePrefix(PotionModel __instance, ref Texture2D __result)
    {
        if (__instance is DragonPotion)
        {
            var tex = DragonArt.Load("potions/" + __instance.Id.Entry.ToLowerInvariant());
            if (tex != null)
            {
                __result = tex;
                return false;
            }
        }
        return true;
    }

    private static bool PotionOutlinePrefix(PotionModel __instance, ref Texture2D __result)
    {
        if (__instance is DragonPotion)
        {
            var tex = DragonArt.Load("potions/" + __instance.Id.Entry.ToLowerInvariant() + "_outline");
            if (tex != null)
            {
                __result = tex;
                return false;
            }
        }
        return true;
    }

    // ---------------- 百科大全 / 奖励界面 ----------------

    // ---------------- 怪物意图显示 / 百科大全 / 奖励界面 ----------------

    private static bool AttackIntentGetSingleDamagePrefix(AttackIntent __instance, IEnumerable<Creature> targets, Creature owner, ref int __result)
    {
        try
        {
            if (__instance?.DamageCalc == null || owner == null) return true;
            var me = LocalContext.GetMe(owner.CombatState);
            if (me == null || me.Creature == null) return true;
            if (me.Creature.GetPower<DragonFlightPower>() == null) return true;

            DragonFlightPower.IgnoreForIntentPreview = true;
            try
            {
                decimal num = Hook.ModifyDamage(me.RunState, me.Creature.CombatState, me.Creature, owner,
                    __instance.DamageCalc(), ValueProp.Move, null, null, ModifyDamageHookType.All,
                    CardPreviewMode.None, out IEnumerable<AbstractModel> _);
                __result = Math.Max(0, (int)num);
                return false;
            }
            finally
            {
                DragonFlightPower.IgnoreForIntentPreview = false;
            }
        }
        catch (Exception e)
        {
            DragonFlightPower.IgnoreForIntentPreview = false;
            ModEntry.Logger.Warn("attack intent full damage failed: " + e.Message);
            return true;
        }
    }

    private static void NIntentUpdateVisualsPostfix(NIntent __instance)
    {
        try
        {
            var intent = AccessTools.Field(typeof(NIntent), "_intent")?.GetValue(__instance) as AttackIntent;
            if (intent?.DamageCalc == null) return;
            var owner = AccessTools.Field(typeof(NIntent), "_owner")?.GetValue(__instance) as Creature;
            var label = AccessTools.Field(typeof(NIntent), "_valueLabel")?.GetValue(__instance) as MegaRichTextLabel;
            if (owner == null || label == null || string.IsNullOrEmpty(label.Text)) return;

            var me = LocalContext.GetMe(owner.CombatState);
            if (me == null || me.Creature == null) return;
            var flight = me.Creature.GetPower<DragonFlightPower>();
            if (flight == null || flight.Amount <= 0) return;

            var targets = AccessTools.Field(typeof(NIntent), "_targets")?.GetValue(__instance) as IEnumerable<Creature>
                ?? Array.Empty<Creature>();
            int full = intent.GetSingleDamage(targets, owner);
            decimal halvedDec = Hook.ModifyDamage(me.RunState, me.Creature.CombatState, me.Creature, owner,
                intent.DamageCalc(), ValueProp.Move, null, null, ModifyDamageHookType.All,
                CardPreviewMode.None, out IEnumerable<AbstractModel> _);
            int half = Math.Max(0, (int)halvedDec);
            if (half >= full) return;

            string halfText;
            if (intent.Repeats > 1)
            {
                var loc = new LocString("intents", "FORMAT_DAMAGE_MULTI");
                loc.Add("Damage", half);
                loc.Add("Repeat", intent.Repeats);
                halfText = loc.GetFormattedText();
            }
            else
            {
                var loc = new LocString("intents", "FORMAT_DAMAGE_SINGLE");
                loc.Add("Damage", half);
                halfText = loc.GetFormattedText();
            }
            if (string.IsNullOrEmpty(halfText)) return;
            label.Text = $"{label.Text}（{halfText}）";
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("intent label patch failed: " + e.Message);
        }
    }

    private static void CardLibraryGridReadyPostfix(NCardLibraryGrid __instance)
    {
        try
        {
            var field = AccessTools.Field(typeof(NCardLibraryGrid), "_allCards");
            if (field?.GetValue(__instance) is not List<CardModel> all) return;
            string category = ModelDb.GetCategory(typeof(CardModel));
            foreach (var cardEntry in TreasureRegistry.MonsterToCard.Values.Distinct())
            {
                var card = ModelDb.GetByIdOrNull<CardModel>(new ModelId(category, cardEntry));
                if (card != null && !all.Contains(card))
                    all.Add(card);
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("card library treasure registration failed: " + e.Message);
        }
    }

    private static void CardLibraryReadyPostfix(NCardLibrary __instance)
    {
        try
        {
            var iron = AccessTools.Field(typeof(NCardLibrary), "_ironcladFilter")?.GetValue(__instance) as NCardPoolFilter;
            if (iron == null) return;
            var parent = iron.GetParent();
            if (parent == null) return;

            // 龙裔角色筛选按钮由 BaseLib 的 CustomCharacterModel 自动创建；这里只补充财宝卡筛选。
            AddPoolFilter(__instance, iron, parent, "TreasureCardPoolFilter", "ui/vault_icon",
                "POOL_TREASURE_TIP", c => c is MonsterTreasureCard);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("card library filter setup failed: " + e.Message);
        }
    }

    private static void AddPoolFilter(NCardLibrary lib, NCardPoolFilter template, Node parent, string filterName,
        string iconPath, string locKey, Func<CardModel, bool> predicate)
    {
        if (parent.GetNodeOrNull(filterName) != null) return;

        var filter = (NCardPoolFilter)template.Duplicate();
        filter.Name = filterName;
        var imageNode = filter.GetNodeOrNull<Control>("Image");
        if (imageNode != null && imageNode.Material != null)
            imageNode.Material = (Material)imageNode.Material.Duplicate();
        var icon = DragonArt.Load(iconPath);
        if (icon != null && imageNode != null)
        {
            if (imageNode is TextureRect tr) tr.Texture = icon;
            else if (imageNode is TextureButton tb) tb.TextureNormal = icon;
            else
            {
                var inner = imageNode.FindChild("*", true, false) as TextureRect;
                if (inner != null) inner.Texture = icon;
            }
        }
        filter.Loc = new LocString("card_library", locKey);
        parent.AddChild(filter);

        var poolFiltersField = AccessTools.Field(typeof(NCardLibrary), "_poolFilters");
        if (poolFiltersField?.GetValue(lib) is Dictionary<NCardPoolFilter, Func<CardModel, bool>> poolFilters)
            poolFilters[filter] = predicate;
        filter.Visible = true;
        filter.Connect(NCardPoolFilter.SignalName.Toggled, Callable.From<NCardPoolFilter>(f => OnDragonbornPoolToggled(lib, f)));
    }

    private static void OnDragonbornPoolToggled(NCardLibrary lib, NCardPoolFilter filter)
    {
        try
        {
            AccessTools.Method(typeof(NCardLibrary), "UpdateCardPoolFilter")?.Invoke(lib, new object[] { filter });
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("card library filter toggle failed: " + e.Message);
        }
    }

    private static void CardLibraryVisibilityPostfix(CardModel card, ref ModelVisibility __result)
    {
        if (card is DragonCard || card is MonsterTreasureCard)
            __result = ModelVisibility.Visible;
    }

    private static bool CardLibraryShowDetailPrefix(NCardLibrary __instance, NCardHolder holder)
    {
        try
        {
            var card = holder.CardModel;
            if (card is not DragonCard && card is not MonsterTreasureCard) return true;
            var grid = AccessTools.Field(typeof(NCardLibrary), "_grid")?.GetValue(__instance) as NCardLibraryGrid;
            if (grid == null) return true;
            bool showUpgrades = AccessTools.Field(typeof(NCardLibrary), "_viewUpgrades")?.GetValue(__instance) is NLibraryStatTickbox tb && tb.IsTicked;
            var seen = SaveManager.Instance.Progress.DiscoveredCards;
            var list = grid.VisibleCards.Where(c => c is DragonCard || c is MonsterTreasureCard || seen.Contains(c.Id)).ToList();
            int idx = list.IndexOf(card);
            if (idx < 0)
            {
                list.Add(card);
                idx = list.Count - 1;
            }
            NGame.Instance.GetInspectCardScreen().Open(list, idx, showUpgrades);
            return false;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("card library detail failed: " + e.Message);
            return true;
        }
    }

    private static void RelicCollectionLoadNodesPrefix(object[] __args)
    {
        try
        {
            if (__args == null || __args.Length < 3) return;
            if (__args[0] is IEnumerable<RelicModel> relics && __args[1] is HashSet<RelicModel> seen && __args[2] is HashSet<RelicModel> unlocked)
            {
                foreach (var r in relics)
                {
                    if (r is DragonRelic)
                    {
                        seen.Add(r);
                        unlocked.Add(r);
                    }
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("relic collection visibility failed: " + e.Message);
        }
    }

    private static void PotionLabLoadPrefix(object[] __args)
    {
        try
        {
            if (__args == null || __args.Length < 5) return;
            foreach (var p in ModelDb.AllPotions)
            {
                if (p is not DragonPotion) continue;
                if (__args[2] is HashSet<PotionModel> seen) seen.Add(p);
                if (__args[4] is HashSet<PotionModel> unlocked) unlocked.Add(p);
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("potion lab visibility failed: " + e.Message);
        }
    }

    private static void TopBarInitializePostfix(NTopBar __instance, IRunState runState)
    {
        try
        {
            if (runState == null) return;
            var me = LocalContext.GetMe(runState);
            if (me?.Character is not Dragonborn) return;
            DragonbornHud.AttachToTopBar(__instance, me);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("top bar initialize failed: " + e.Message);
        }
    }

    private static void CombatSetupPostfix(CombatState state)
    {
        try
        {
            foreach (var player in state.Players)
                if (player.Character is Dragonborn)
                    DragonbornTreasure.For(player).EnsureCombatReady();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("combat treasure initialization failed: " + e.Message);
        }
    }

    private static void CombatUiActivatePostfix(NCombatUi __instance, CombatState state)
    {
        try
        {
            if (__instance == null || state == null) return;
            var me = LocalContext.GetMe(state);
            if (me?.Character is Dragonborn)
                DragonbornHeapHud.AttachToCombat(__instance, me);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("combat heap setup failed: " + e.Message);
        }
    }

    private static void CombatPilesDisablePostfix(NCombatPilesContainer __instance)
    {
        DragonbornHeapHud.SetCombatButtonsEnabled(__instance, false);
    }

    private static void CombatPilesEnablePostfix(NCombatPilesContainer __instance)
    {
        DragonbornHeapHud.SetCombatButtonsEnabled(__instance, true);
    }

    private static void ModifyRewardsPostfix(IRunState runState, Player player, List<Reward> rewards, AbstractRoom? room)
    {
        try
        {
            if (runState == null || player == null || rewards == null) return;
            if (player.Character is not Dragonborn) return;
            if (room is not CombatRoom cr) return;
            if (cr.RoomType != RoomType.Monster && cr.RoomType != RoomType.Elite && cr.RoomType != RoomType.Boss) return;
            var treasure = DragonbornTreasure.For(player);
            string tag = treasure.RoomTag(runState, cr);
            int drop = DragonbornTreasure.GetCombatDrop(cr, player);
            var offered = DragonbornTreasure.GetOfferedCards(cr);
            var record = treasure.GetOrCreatePendingReward(tag, drop, offered);

            // 移除本 mod 自定义奖励（含读档后由占位金币值还原出的条目），避免重复添加。
            rewards.RemoveAll(r => r is TreasureEnergyReward || r is TreasureCardReward
                || (r is GoldReward g && g.Amount == DragonbornTreasure.SerializedPlaceholderGold));

            int addedEnergy = 0;
            if (!record.EnergyClaimed && record.EnergyAmount > 0)
            {
                rewards.Add(new TreasureEnergyReward(player, record.EnergyAmount, tag));
                addedEnergy = record.EnergyAmount;
            }
            var addedCards = new List<string>();
            foreach (var entry in record.OfferedCards)
            {
                if (record.ClaimedCards.Contains(entry)) continue;
                rewards.Add(new TreasureCardReward(player, entry, tag));
                addedCards.Add(entry);
            }
            ModEntry.Logger.Info($"room end rewards: room={cr.RoomType}, energy={addedEnergy}, cards=[{string.Join(",", addedCards)}]");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("modify rewards failed: " + e);
        }
    }

    private static IHoverTip? BuildTreasureHoverTip(Creature creature)
    {
        string? cardEntry = DragonbornTreasure.GetMonsterTreasureEntry(creature);
        if (cardEntry == null) return null;
        var card = DragonbornTreasure.GetCardModel(cardEntry);
        if (card == null)
        {
            ModEntry.Logger.Warn("hover treasure card model missing: " + cardEntry);
            return null;
        }
        return HoverTipFactory.FromCard(card);
    }

    private static void CreatureHoverTipsPostfix(Creature __instance, ref IEnumerable<IHoverTip> __result)
    {
        try
        {
            if (__instance == null || !__instance.IsMonster) return;
            var tip = BuildTreasureHoverTip(__instance);
            if (tip == null) return;
            var list = (__result ?? Array.Empty<IHoverTip>()).ToList();
            if (!list.Any(t => string.Equals(t.Id, tip.Id, StringComparison.Ordinal)))
                list.Add(tip);
            __result = list;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("creature hover tips patch failed: " + e);
        }
    }

    /// <summary>NCreature.OnFocus 之后兜底：确保悬停怪物（含精英/Boss）时显示其财宝卡；选目标期间不显示。</summary>
    private static void CreatureOnFocusPostfix(NCreature __instance)
    {
        try
        {
            if (__instance?.Entity == null || !__instance.Entity.IsMonster) return;
            if (NTargetManager.Instance != null && NTargetManager.Instance.IsInSelection) return;
            var tip = BuildTreasureHoverTip(__instance.Entity);
            if (tip == null) return;
            var tips = (__instance.Entity.HoverTips ?? Array.Empty<IHoverTip>()).ToList();
            if (!tips.Any(t => string.Equals(t.Id, tip.Id, StringComparison.Ordinal)))
                tips.Add(tip);
            __instance.ShowHoverTips(tips);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("creature focus hover tips failed: " + e);
        }
    }

    private static bool SkipLegacyEpochCheckPrefix(Player localPlayer)
    {
        // Harmony 前缀返回 false 才会跳过原方法；true = 继续执行原方法。
        // 原版 CheckFifteenElitesDefeatedEpoch / CheckFifteenBossesDefeatedEpoch / ObtainCharUnlockEpoch
        // 只认识原版角色，遇到龙裔会抛 ArgumentOutOfRangeException / ArgumentException，
        // 导致 EndCombatInternal 中断、战斗结算卡住。龙裔跳过这些纪念检查（不做纪念解锁）。
        if (localPlayer?.Character is Dragonborn)
        {
            ModEntry.Logger.Info("skipped legacy epoch check for Dragonborn.");
            return false;
        }
        return true;
    }

    private static void MainMenuReadyPostfix(NMainMenu __instance)
    {
        try
        {
            if (__instance == null) return;
            var container = __instance.GetNodeOrNull<Control>("MainMenuTextButtons");
            if (container == null) return;
            if (container.GetNodeOrNull("DragonbornModSettingsButton") != null) return;
            var settingsBtn = container.GetNodeOrNull<NMainMenuTextButton>("SettingsButton");
            if (settingsBtn == null)
            {
                ModEntry.Logger.Warn("main menu SettingsButton not found; settings entry skipped.");
                return;
            }
            // Duplicate(4) = 仅复制脚本（保留 NMainMenuTextButton 类型），不复制原按钮的信号连接。
            if (settingsBtn.Duplicate(4) is not NMainMenuTextButton btn)
            {
                ModEntry.Logger.Warn("main menu settings button duplicate failed.");
                return;
            }
            btn.Name = "DragonbornModSettingsButton";
            container.AddChild(btn);
            container.MoveChild(btn, settingsBtn.GetIndex() + 1);
            try
            {
                typeof(NMainMenuTextButton)
                    .GetField("_locString", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.SetValue(btn, null);
            }
            catch { }
            var label = btn.GetChildOrNull<MegaLabel>(0);
            if (label != null) label.Text = "龙裔 mod 设置";
            else ModEntry.Logger.Warn("main menu settings button label missing.");
            btn.Connect(NClickableControl.SignalName.Released,
                Callable.From((Action<NButton>)(_ => DragonbornSettingsPanel.Toggle(__instance))));
            ModEntry.Logger.Info("main menu settings entry added.");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("main menu settings button failed: " + e);
        }
    }

    private static bool PowerIconTexturePrefix(PowerModel __instance, ref Texture2D __result)
    {
        if (__instance is DragonFlightPower)
        {
            var vanillaIcon = DragonPowerIcons.LoadFlightIcon();
            if (vanillaIcon != null)
            {
                __result = vanillaIcon;
                return false;
            }
        }
        if (__instance is DragonPower)
        {
            // 与原版效果一致或高度相似的能力，直接复用原版能力图标。
            string? vanillaSprite = DragonPowerIcons.Resolve(__instance);
            if (vanillaSprite != null)
            {
                var vanillaTex = DragonPowerIcons.LoadPowerAtlasIcon(vanillaSprite);
                if (vanillaTex != null)
                {
                    __result = vanillaTex;
                    return false;
                }
            }
            var tex = DragonArt.Load("powers/" + __instance.Id.Entry.ToLowerInvariant());
            if (tex != null)
            {
                __result = tex;
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// 龙裔能力 → 原版 power_atlas 图标 ID 映射（仅在效果与原版能力一致/高度相似时使用）。
    /// </summary>
    private static bool RelicIconPrefix(RelicModel __instance, ref Texture2D __result)
    {
        if (__instance is DragonRelic)
        {
            var tex = DragonArt.Load("relics/" + __instance.Id.Entry.ToLowerInvariant());
            if (tex != null)
            {
                __result = tex;
                return false;
            }
        }
        return true;
    }

    private static bool RelicIconOutlinePrefix(RelicModel __instance, ref Texture2D __result)
    {
        if (__instance is DragonRelic)
        {
            var tex = DragonArt.Load("relics/" + __instance.Id.Entry.ToLowerInvariant() + "_outline");
            if (tex != null)
            {
                __result = tex;
                return false;
            }
        }
        return true;
    }

    private static void RestSiteCharacterCreatePostfix(NRestSiteCharacter __result, Player player)
    {
        try
        {
            if (__result == null || player?.Character is not Dragonborn) return;
            // 移除原版铁甲战士的 Spine 节点（火堆场景中不再显示战士形象）。
            foreach (Node child in __result.GetChildren())
            {
                if (child is Node2D node2d && node2d.GetClass() == "SpineSprite")
                {
                    __result.RemoveChild(child);
                    child.QueueFree();
                }
            }
            var tex = DragonArt.Load("characters/rest_site");
            tex ??= DragonArt.Load("characters/stage0");
            if (tex == null) return;

            var hitbox = __result.GetNodeOrNull<Control>("%Hitbox");
            Vector2 center = hitbox != null
                ? hitbox.Position + hitbox.Size * 0.5f
                : new Vector2(0f, -150f);
            Vector2 bottom = hitbox != null
                ? new Vector2(center.X, hitbox.Position.Y + hitbox.Size.Y)
                : new Vector2(0f, 0f);
            float targetH = hitbox != null && hitbox.Size.Y > 40f
                ? Mathf.Clamp(hitbox.Size.Y * 1.12f, 220f, 420f)
                : 340f;

            Vector2 texSize = tex.GetSize();
            float scale = targetH / Mathf.Max(1f, texSize.Y);
            if (texSize.X * scale > 460f) scale = 460f / texSize.X;
            float drawH = texSize.Y * scale;

            var sprite = new Sprite2D
            {
                Name = "DragonbornRestSprite",
                Texture = tex,
                Centered = true,
                Scale = Vector2.One * scale,
                Position = new Vector2(bottom.X, bottom.Y - drawH * 0.5f),
                ZIndex = 0
            };
            __result.AddChild(sprite);
            __result.MoveChild(sprite, 0);
            ModEntry.Logger.Info("rest site visual replaced with Dragonborn.");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("rest site dragonborn visual failed: " + e);
        }
    }

    private static void RestSiteBeforeExitingPostfix(NRestSiteRoom __instance)
    {
        try
        {
            if (__instance == null) return;
            foreach (Node node in __instance.FindChildren("DragonbornRestSprite", "", true, false))
            {
                if (node is CanvasItem canvasItem) canvasItem.Visible = false;
                node.QueueFree();
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("rest site cleanup failed: " + e);
        }
    }

    private static void MerchantRoomReadyPostfix(NMerchantRoom __instance)
    {
        try
        {
            if (__instance == null) return;
            var visuals = __instance.PlayerVisuals;
            if (visuals == null || visuals.Count == 0) return;

            var players = AccessTools.Field(typeof(NMerchantRoom), "_players")?.GetValue(__instance) as IList<Player>;
            if (players == null) return;
            var tex = DragonArt.Load("characters/merchant");
            if (tex == null) return;

            int count = Math.Min(players.Count, visuals.Count);
            for (int i = 0; i < count; i++)
            {
                if (players[i]?.Character is not Dragonborn) continue;
                var visual = visuals[i];
                if (visual == null || !GodotObject.IsInstanceValid(visual)) continue;
                if (visual.GetNodeOrNull<Sprite2D>("DragonbornMerchantSprite") != null) continue;

                // 移除铁甲战士的 Spine 立绘，保留 NMerchantCharacter 的根节点与定位。
                foreach (Node child in visual.GetChildren())
                {
                    if (child is Node2D node2d && node2d.GetClass() == "SpineSprite")
                    {
                        visual.RemoveChild(child);
                        child.QueueFree();
                    }
                }

                Vector2 texSize = tex.GetSize();
                const float merchantScale = 0.6f;
                float drawH = texSize.Y * merchantScale;
                var sprite = new Sprite2D
                {
                    Name = "DragonbornMerchantSprite",
                    Texture = tex,
                    Centered = true,
                    Scale = Vector2.One * merchantScale,
                    Position = new Vector2(0f, -drawH * 0.5f)
                };
                visual.AddChild(sprite);
                visual.MoveChild(sprite, 0);
                ModEntry.Logger.Info("merchant visual replaced with Dragonborn.");
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("merchant dragonborn visual failed: " + e);
        }
    }

    private static bool MerchantCharacterPlayAnimationPrefix(NMerchantCharacter __instance)
    {
        if (__instance.GetChildCount() == 0) return false;
        if (__instance.GetChild(0) is GodotObject godotObj && godotObj.GetClass() != "SpineSprite") return false;
        return true;
    }

    private static void HealthBarRefreshValuesPostfix(NHealthBar __instance)
    {
        DragonbornTempHpBadge.Refresh(__instance);
    }

    /// <summary>
    /// 龙裔单人模式直接开放 A0-A10 难度选择：原版从角色存档的 MaxAscension 决定面板上限，
    /// 新角色默认为 0 会导致选人界面不显示难度面板。
    /// </summary>
    private static void PatchDragonbornAscension(Harmony harmony)
    {
        try
        {
            var method = typeof(StartRunLobby).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .FirstOrDefault(m => m.Name == "SetSingleplayerAscensionAfterCharacterChanged" && m.GetParameters().Length == 2);
            if (method != null)
                SafePatch(harmony, method, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(StartRunLobbyAscensionPostfix)));
            else
                ModEntry.Logger.Warn("StartRunLobby.SetSingleplayerAscensionAfterCharacterChanged not found; ascension panel patch skipped.");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("ascension patch failed: " + e.Message);
        }
    }

    private static void StartRunLobbyAscensionPostfix(StartRunLobby __instance, object[] __args)
    {
        try
        {
            if (__args == null || __args.Length < 1 || __args[0] is not ModelId characterId) return;
            if (characterId != ModelDb.GetId<Dragonborn>()) return;
            if (__instance.GameMode != GameMode.Standard) return;
            if (__instance.NetService?.Type != NetGameType.Singleplayer) return;

            const int maxDragonbornAscension = 10;
            CharacterStats? stats = null;
            try
            {
                stats = SaveManager.Instance.Progress.GetOrCreateCharacterStats(characterId);
                if (stats != null && stats.MaxAscension < maxDragonbornAscension)
                    stats.MaxAscension = maxDragonbornAscension;
            }
            catch (Exception e)
            {
                ModEntry.Logger.Warn("unlock dragonborn ascension stats failed: " + e.Message);
            }

            var maxProp = typeof(StartRunLobby).GetProperty("MaxAscension", BindingFlags.Public | BindingFlags.Instance);
            maxProp?.SetValue(__instance, maxDragonbornAscension);

            int preferred = stats?.PreferredAscension ?? 0;
            preferred = Math.Max(0, Math.Min(preferred, maxDragonbornAscension));

            __instance.LobbyListener?.MaxAscensionChanged();
            __instance.SyncAscensionChange(preferred);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("enable dragonborn ascension failed: " + e.Message);
        }
    }

    /// <summary>
    /// v0.111.1 与 v0.115.x 的 AbstractModel.ModifyHpLostBeforeOsty / ModifyHpLostAfterOsty / AfterDeath
    /// 参数列表不同，直接 override 会导致另一个版本类型加载失败或逻辑不生效。
    /// 这里按方法名动态查找基类方法并挂 Harmony 补丁，运行期显式分发给龙裔 Power。
    /// </summary>
    private static void PatchAbstractModelHooks(Harmony harmony)
    {
        try
        {
            var type = typeof(AbstractModel);
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;

            var before = type.GetMethods(flags).FirstOrDefault(m => m.Name == "ModifyHpLostBeforeOsty" && m.GetParameters().Length >= 5);
            if (before != null)
                SafePatch(harmony, before, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(AbstractModelModifyHpLostBeforeOstyPostfix)));
            else
                ModEntry.Logger.Warn("AbstractModel.ModifyHpLostBeforeOsty not found; flight fallback patch skipped.");

            var late = type.GetMethods(flags).FirstOrDefault(m => m.Name == "ModifyHpLostBeforeOstyLate" && m.GetParameters().Length >= 5);
            if (late != null)
                SafePatch(harmony, late, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(AbstractModelModifyHpLostBeforeOstyLatePostfix)));
            else
                ModEntry.Logger.Warn("AbstractModel.ModifyHpLostBeforeOstyLate not found; treasure lethal-save patch skipped.");

            var after = type.GetMethods(flags).FirstOrDefault(m => m.Name == "ModifyHpLostAfterOsty" && m.GetParameters().Length >= 5);
            if (after != null)
                SafePatch(harmony, after, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(AbstractModelModifyHpLostAfterOstyPostfix)));
            else
                ModEntry.Logger.Warn("AbstractModel.ModifyHpLostAfterOsty not found; temp hp patch skipped.");

            var death = type.GetMethods(flags).FirstOrDefault(m => m.Name == "AfterDeath" && m.GetParameters().Length >= 4);
            if (death != null)
                SafePatch(harmony, death, prefix: new HarmonyMethod(typeof(DragonbornPatches), nameof(AbstractModelAfterDeathPrefix)));
            else
                ModEntry.Logger.Warn("AbstractModel.AfterDeath not found; burn soul patch skipped.");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("cross-version hook patch failed: " + e);
        }
    }

    private static void AbstractModelModifyHpLostBeforeOstyPostfix(AbstractModel __instance, object[] __args, ref decimal __result)
    {
        if (__instance is not DragonFlightPower flight) return;
        var target = GetArgCreature(__args, 0);
        decimal amount = GetArgDecimal(__args, 1);
        ValueProp props = GetArgValueProp(__args, 2);
        var dealer = GetArgCreature(__args, 3);
        __result = flight.ComputeHpLossBeforeOsty(target, amount, props, dealer);
    }

    private static void AbstractModelModifyHpLostBeforeOstyLatePostfix(AbstractModel __instance, object[] __args, ref decimal __result)
    {
        if (__instance is not TreasureCombatPower treasure) return;
        var target = GetArgCreature(__args, 0);
        if (target == null) return;
        decimal amount = GetArgDecimal(__args, 1);
        ValueProp props = GetArgValueProp(__args, 2);
        var dealer = GetArgCreature(__args, 3);
        __result = treasure.ComputeHpLossBeforeOstyLate(target, amount, props, dealer);
    }

    private static void AbstractModelModifyHpLostAfterOstyPostfix(AbstractModel __instance, object[] __args, ref decimal __result)
    {
        if (__instance is not DragonTempHpPower tempHp) return;
        var target = GetArgCreature(__args, 0);
        decimal amount = GetArgDecimal(__args, 1);
        ValueProp props = GetArgValueProp(__args, 2);
        var dealer = GetArgCreature(__args, 3);
        __result = tempHp.ComputeHpLossAfterOsty(target, amount, props, dealer);
    }

    private static bool AbstractModelAfterDeathPrefix(AbstractModel __instance, object[] __args, ref Task __result)
    {
        if (__instance is not BurnSoulPower && __instance is not EmberRebirthPower) return true;
        PlayerChoiceContext? ctx = null;
        Creature? creature = null;
        bool prevented = false;
        if (__args != null)
        {
            foreach (var arg in __args)
            {
                if (arg is PlayerChoiceContext c) ctx = c;
                else if (arg is Creature cr) creature = cr;
                else if (arg is bool b) prevented = b;
            }
        }
        if (ctx == null || creature == null) return true;
        if (__instance is BurnSoulPower burnSoul)
        {
            __result = burnSoul.HandleDeathAsync(ctx, creature, prevented);
            return false;
        }
        if (__instance is EmberRebirthPower emberRebirth)
        {
            __result = emberRebirth.HandleDeathAsync(ctx, creature, prevented);
            return false;
        }
        return true;
    }

    /// <summary>
    /// 龙裔面对塔顶建筑师时注册对话：原版 TheArchitect 只为原版角色定义了对话，
    /// 龙裔没有对话时 Dialogue 为 null，胜利时 WinRun 访问 Dialogue.EndAttackers 会抛空引用异常，
    /// 导致击败建筑师后没有后续（无法进入胜利结算）。这里按原版结构为龙裔补 3 段来访对话与 1 段重复对话。
    /// </summary>
    private static void PatchArchitectDialogues(Harmony harmony)
    {
        try
        {
            var method = typeof(MegaCrit.Sts2.Core.Models.Events.TheArchitect)
                .GetMethod("DefineDialogues", BindingFlags.NonPublic | BindingFlags.Static);
            if (method != null)
                SafePatch(harmony, method, postfix: new HarmonyMethod(typeof(DragonbornPatches), nameof(TheArchitectDefineDialoguesPostfix)));
            else
                ModEntry.Logger.Warn("TheArchitect.DefineDialogues not found; architect dialogue patch skipped.");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("architect dialogue patch failed: " + e.Message);
        }
    }

    private static void TheArchitectDefineDialoguesPostfix(ref MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogueSet __result)
    {
        try
        {
            if (__result?.CharacterDialogues == null) return;
            string key = "DRAGONBORN";
            try { key = ModelDb.Character<Dragonborn>().Id.Entry; } catch { }
            __result.CharacterDialogues[key] = new List<MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue>
            {
                new MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue("", "")
                {
                    VisitIndex = 0,
                    EndAttackers = MegaCrit.Sts2.Core.Entities.Ancients.ArchitectAttackers.Both
                },
                new MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue("", "")
                {
                    VisitIndex = 1,
                    EndAttackers = MegaCrit.Sts2.Core.Entities.Ancients.ArchitectAttackers.Both
                },
                new MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue("", "")
                {
                    VisitIndex = 2,
                    EndAttackers = MegaCrit.Sts2.Core.Entities.Ancients.ArchitectAttackers.Both
                },
                new MegaCrit.Sts2.Core.Entities.Ancients.AncientDialogue("", "")
                {
                    VisitIndex = null,
                    EndAttackers = MegaCrit.Sts2.Core.Entities.Ancients.ArchitectAttackers.Both
                }
            };
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("register dragonborn architect dialogue failed: " + e.Message);
        }
    }

    private static Creature? GetArgCreature(object[]? args, int index)
        => args != null && args.Length > index ? args[index] as Creature : null;

    private static decimal GetArgDecimal(object[]? args, int index)
    {
        if (args == null || args.Length <= index || args[index] == null) return 0m;
        try { return Convert.ToDecimal(args[index]); }
        catch { return 0m; }
    }

    private static ValueProp GetArgValueProp(object[]? args, int index)
        => args != null && args.Length > index && args[index] is ValueProp vp ? vp : default;

    private static void TranscendencePostfix(ref Dictionary<ModelId, CardModel> __result)
    {
        __result[ModelDb.Card<DragonbornBreath>().Id] = ModelDb.Card<DragonbornAncestralBreath>();
    }

    private static void RefinementPostfix(ref Dictionary<ModelId, RelicModel> __result)
    {
        __result[ModelDb.Relic<DragonbornBloodAmulet>().Id] = ModelDb.Relic<DragonbornAncientDragonSoul>();
    }
}

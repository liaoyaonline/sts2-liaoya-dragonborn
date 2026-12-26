using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;

namespace DragonbornMod.Core;

/// <summary>顶部栏的龙裔财宝 HUD（财宝能量图标+数字、藏宝库图标按钮）；藏宝库直接复用原版牌组查看界面。</summary>
public static class DragonbornHud
{
    private const string DeckViewScenePath = "res://scenes/screens/deck_view_screen.tscn";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly List<Action> Refreshers = new List<Action>();
    private static NDeckViewScreen? _vaultScreen;

    public static void RefreshAll()
    {
        for (int i = Refreshers.Count - 1; i >= 0; i--)
        {
            try { Refreshers[i](); }
            catch { Refreshers.RemoveAt(i); }
        }
    }

    public static void AttachToTopBar(NTopBar topBar, Player player)
    {
        try
        {
            if (topBar == null) return;
            var right = GetTopBarRightContainer(topBar);
            if (right == null) return;
            if (right.GetNodeOrNull("DragonbornTreasureHud") != null) return;

            var box = new HBoxContainer { Name = "DragonbornTreasureHud" };
            box.AddThemeConstantOverride("separation", 12);

            // --- 财宝能量：专属图标 + 数字，悬停显示说明 ---
            var energyRoot = new HBoxContainer
            {
                Name = "DragonbornTreasureEnergy",
                MouseFilter = Control.MouseFilterEnum.Stop,
                CustomMinimumSize = new Vector2(92f, 52f),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            };
            energyRoot.AddThemeConstantOverride("separation", 4);
            var energyIcon = new TextureRect
            {
                Texture = DragonArt.Load("ui/treasure_energy_icon"),
                CustomMinimumSize = new Vector2(50f, 50f),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            };
            var energyLabel = new Label
            {
                Name = "DragonbornTreasureEnergyLabel",
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            energyLabel.AddThemeFontSizeOverride("font_size", 23);
            energyLabel.AddThemeColorOverride("font_color", new Color("F0C060"));
            energyLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
            energyLabel.AddThemeConstantOverride("outline_size", 6);
            energyRoot.AddChild(energyIcon);
            energyRoot.AddChild(energyLabel);
            ConnectHoverTip(energyRoot, "DRAGON_TREASURE_ENERGY");

            // --- 藏宝库：专属图标按钮 + 数量，悬停显示说明，点击打开原版牌组式界面 ---
            var vaultRoot = new HBoxContainer
            {
                Name = "DragonbornVaultButton",
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            };
            vaultRoot.AddThemeConstantOverride("separation", 4);
            var vaultButton = new TextureButton
            {
                Name = "DragonbornVaultIcon",
                TextureNormal = DragonArt.Load("ui/vault_icon"),
                IgnoreTextureSize = true,
                StretchMode = TextureButton.StretchModeEnum.KeepAspectCentered,
                CustomMinimumSize = new Vector2(50f, 50f),
                MouseFilter = Control.MouseFilterEnum.Stop,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
            };
            var vaultLabel = new Label
            {
                Name = "DragonbornVaultCount",
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            vaultLabel.AddThemeFontSizeOverride("font_size", 23);
            vaultLabel.AddThemeColorOverride("font_color", new Color("F0C060"));
            vaultLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
            vaultLabel.AddThemeConstantOverride("outline_size", 6);
            vaultRoot.AddChild(vaultButton);
            vaultRoot.AddChild(vaultLabel);
            ConnectHoverTip(vaultButton, "DRAGON_VAULT");
            ConnectHoverTip(vaultLabel, "DRAGON_VAULT");
            vaultButton.Pressed += () => ToggleVaultScreen(topBar);

            box.AddChild(energyRoot);
            box.AddChild(vaultRoot);

            void Refresh()
            {
                energyLabel.Text = DragonbornTreasure.For(player).Energy.ToString();
                vaultLabel.Text = DragonbornTreasure.For(player).Vault.Count.ToString();
            }
            Refresh();
            Refreshers.Add(Refresh);
            box.TreeExiting += () => Refreshers.Remove(Refresh);

            right.AddChild(box);
            var map = topBar.Map;
            if (map != null && map.GetParent() == right)
                right.MoveChild(box, map.GetIndex());
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] top bar hud failed: " + e.Message);
        }
    }

    private static Control? GetTopBarRightContainer(NTopBar topBar)
    {
        // v0.115.x 有公开属性 RightContainer；v0.111.1 没有该属性，但场景节点或 Map/Potion 父容器仍可用。
        try
        {
            var node = topBar.GetNodeOrNull<Control>("RightAlignedStuff");
            if (node != null) return node;
        }
        catch { }
        try
        {
            var prop = typeof(NTopBar).GetProperty("RightContainer", BindingFlags.Public | BindingFlags.Instance);
            if (prop?.GetValue(topBar) is Control c) return c;
        }
        catch { }
        try
        {
            var map = topBar.Map;
            if (map?.GetParent() is Control parent) return parent;
        }
        catch { }
        try
        {
            var potion = topBar.PotionContainer;
            if (potion?.GetParent() is Control parent) return parent;
        }
        catch { }
        return null;
    }

    private static void ConnectHoverTip(Control control, string locKey)
    {
        void Show()
        {
            try
            {
                if (!GodotObject.IsInstanceValid(control)) return;
                var tip = new HoverTip(new LocString("card_keywords", locKey + ".title"), new LocString("card_keywords", locKey + ".description"));
                NHoverTipSet.CreateAndShow(control, tip)?.SetGlobalPosition(control.GlobalPosition + new Vector2(0f, control.Size.Y + 14f));
            }
            catch { }
        }
        void Hide()
        {
            try
            {
                if (GodotObject.IsInstanceValid(control)) NHoverTipSet.Remove(control);
            }
            catch { }
        }
        control.MouseEntered += Show;
        control.MouseExited += Hide;
        control.FocusEntered += Show;
        control.FocusExited += Hide;
    }

    /// <summary>打开/关闭原版牌组查看界面，并将其卡牌列表替换为宝库中的财宝卡。</summary>
    private static void ToggleVaultScreen(NTopBar topBar)
    {
        try
        {
            var cap = NCapstoneContainer.Instance;
            if (cap == null) return;

            if (_vaultScreen != null && GodotObject.IsInstanceValid(_vaultScreen) && ReferenceEquals(cap.CurrentCapstoneScreen, _vaultScreen))
            {
                cap.Close();
                _vaultScreen = null;
                return;
            }

            Player? player = null;
            try { player = typeof(NTopBar).GetField("_player", PrivateInstance)?.GetValue(topBar) as Player; } catch { }
            if (player == null)
            {
                Log.Warn("[DragonbornMod] vault open failed: player is null");
                return;
            }

            var scene = PreloadManager.Cache.GetScene(DeckViewScenePath);
            if (scene == null)
            {
                Log.Warn("[DragonbornMod] vault open failed: deck_view_screen scene missing");
                return;
            }

            var screen = scene.Instantiate<NDeckViewScreen>(PackedScene.GenEditState.Disabled);
            // NDeckViewScreen._EnterTree 会用 _player 取牌堆，必须在加入场景树前注入玩家
            typeof(NDeckViewScreen).GetField("_player", PrivateInstance)?.SetValue(screen, player);
            cap.Open(screen);

            // 将原版牌组界面的卡牌集合替换为宝库财宝卡（排序按钮/点击详情/返回按钮全部沿用原版逻辑）
            var models = new List<CardModel>();
            foreach (var entry in DragonbornTreasure.For(player).Vault)
            {
                var model = DragonbornTreasure.GetCardModel(entry);
                if (model != null) models.Add(model);
            }

            var cardsField = typeof(NCardsViewScreen).GetField("_cards", PrivateInstance);
            if (cardsField != null)
                cardsField.SetValue(screen, models);
            else
                Log.Warn("[DragonbornMod] vault open failed: _cards field missing");

            var display = typeof(NDeckViewScreen).GetMethod("DisplayCards", PrivateInstance);
            if (display != null)
            {
                try { display.Invoke(screen, null); }
                catch (Exception e)
                {
                    var inner = e is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : e;
                    Log.Warn("[DragonbornMod] vault DisplayCards failed: " + inner.Message);
                }
            }
            else
            {
                Log.Warn("[DragonbornMod] vault open failed: DisplayCards method missing");
            }

            try
            {
                var bottom = screen.GetNodeOrNull<RichTextLabel>("%BottomLabel");
                if (bottom != null)
                    bottom.Text = models.Count > 0
                        ? $"[center]藏宝库 · 共 {models.Count} 张财宝卡 · 点击卡牌可查看详情[/center]"
                        : "[center]藏宝库还是空的 · 在搜刮环节花费财宝能量拾取财宝卡[/center]";
            }
            catch { }

            _vaultScreen = screen;
            Log.Info($"[DragonbornMod] vault screen opened with {models.Count} card(s)");
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] vault screen open failed: " + e.Message);
        }
    }
}

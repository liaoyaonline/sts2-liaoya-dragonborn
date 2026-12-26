using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;

namespace DragonbornMod.Core;

/// <summary>
/// 战斗左下角的「财宝堆」入口与面板。
/// 财宝堆在每场战斗开始时由 DragonbornTreasure.BeginCombatHeap 深拷贝藏宝库得到。
/// 面板复用原版牌组查看界面（网格布局、尺寸、间距、排序、滚动与查看详情）。
/// </summary>
public static class DragonbornHeapHud
{
    private const string DeckViewScenePath = "res://scenes/screens/deck_view_screen.tscn";
    private const string ButtonName = "DragonbornHeapButton";
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    private static readonly List<Action> Refreshers = new List<Action>();
    private static NDeckViewScreen? _heapScreen;
    private static Player? _combatPlayer;

    public static void RefreshAll()
    {
        for (int i = Refreshers.Count - 1; i >= 0; i--)
        {
            try { Refreshers[i](); }
            catch { Refreshers.RemoveAt(i); }
        }
    }

    public static void AttachToCombat(NCombatUi ui, Player player)
    {
        try
        {
            if (ui == null || player == null) return;
            var container = ui.GetNodeOrNull<NCombatPilesContainer>("%CombatPileContainer");
            if (container == null) return;
            if (container.GetNodeOrNull<Control>(ButtonName) != null) return;

            _combatPlayer = player;
            var btn = new NButton
            {
                Name = ButtonName,
                CustomMinimumSize = new Vector2(80f, 80f),
                Size = new Vector2(80f, 80f),
                PivotOffset = new Vector2(40f, 40f),
                MouseFilter = Control.MouseFilterEnum.Stop,
                MouseDefaultCursorShape = Control.CursorShape.PointingHand,
                FocusMode = Control.FocusModeEnum.All
            };
            btn.AnchorLeft = 0f;
            btn.AnchorRight = 0f;
            btn.AnchorTop = 1f;
            btn.AnchorBottom = 1f;
            btn.OffsetLeft = 15f;
            btn.OffsetRight = 95f;
            btn.OffsetTop = -188f;
            btn.OffsetBottom = -108f;

            var icon = new TextureRect
            {
                Name = "Icon",
                Texture = DragonArt.Load("ui/vault_icon"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                PivotOffset = new Vector2(40f, 40f)
            };
            icon.AnchorLeft = 0f;
            icon.AnchorTop = 0f;
            icon.AnchorRight = 1f;
            icon.AnchorBottom = 1f;
            icon.OffsetLeft = 0f;
            icon.OffsetTop = 0f;
            icon.OffsetRight = 0f;
            icon.OffsetBottom = 0f;
            btn.AddChild(icon);

            var label = new Label
            {
                Name = "HeapName",
                Text = "财宝堆",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            label.AnchorLeft = 0f;
            label.AnchorRight = 0f;
            label.AnchorTop = 0f;
            label.AnchorBottom = 0f;
            label.OffsetLeft = -14f;
            label.OffsetRight = 94f;
            label.OffsetTop = -28f;
            label.OffsetBottom = -2f;
            label.AddThemeFontSizeOverride("font_size", 17);
            label.AddThemeColorOverride("font_color", new Color("F0C060"));
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            label.AddThemeConstantOverride("outline_size", 6);
            btn.AddChild(label);

            var countContainer = new Control
            {
                Name = "CountContainer",
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            countContainer.AnchorLeft = 0f;
            countContainer.AnchorRight = 0f;
            countContainer.AnchorTop = 0f;
            countContainer.AnchorBottom = 0f;
            countContainer.OffsetLeft = 40f;
            countContainer.OffsetRight = 78f;
            countContainer.OffsetTop = 42f;
            countContainer.OffsetBottom = 80f;
            btn.AddChild(countContainer);

            var countBgTexture = LoadCountBackground();
            if (countBgTexture != null)
            {
                var countBg = new TextureRect
                {
                    Name = "Background",
                    Texture = countBgTexture,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                countBg.AnchorLeft = 0f;
                countBg.AnchorTop = 0f;
                countBg.AnchorRight = 1f;
                countBg.AnchorBottom = 1f;
                countBg.OffsetLeft = 0f;
                countBg.OffsetTop = 0f;
                countBg.OffsetRight = 0f;
                countBg.OffsetBottom = 0f;
                countContainer.AddChild(countBg);
            }

            var countLabel = new Label
            {
                Name = "Count",
                Text = "0",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            countLabel.AnchorLeft = 0f;
            countLabel.AnchorTop = 0f;
            countLabel.AnchorRight = 1f;
            countLabel.AnchorBottom = 1f;
            countLabel.OffsetLeft = 0f;
            countLabel.OffsetTop = -2f;
            countLabel.OffsetRight = 0f;
            countLabel.OffsetBottom = 2f;
            countLabel.AddThemeFontSizeOverride("font_size", 22);
            countLabel.AddThemeColorOverride("font_color", new Color("FFEFC8"));
            countLabel.AddThemeColorOverride("font_outline_color", new Color("7A1B1B"));
            countLabel.AddThemeConstantOverride("outline_size", 8);
            countContainer.AddChild(countLabel);

            container.AddChild(btn);
            btn.Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(OnHeapButtonReleased));
            AttachHover(btn, icon);

            void Refresh()
            {
                if (!GodotObject.IsInstanceValid(countLabel)) return;
                countLabel.Text = DragonbornTreasure.For(player).Heap.Count.ToString();
            }
            Refresh();
            Refreshers.Add(Refresh);
            btn.TreeExiting += () => Refreshers.Remove(Refresh);
            Log.Info("[DragonbornMod] heap entry attached to combat piles");
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] heap entry attach failed: " + e.Message);
        }
    }

    public static void SetCombatButtonsEnabled(NCombatPilesContainer container, bool enabled)
    {
        try
        {
            if (container == null) return;
            var btn = container.GetNodeOrNull<NButton>(ButtonName);
            if (btn != null) btn.SetEnabled(enabled);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] heap button enable state failed: " + e.Message);
        }
    }

    private static Texture2D? LoadCountBackground()
    {
        try
        {
            return PreloadManager.Cache.GetTexture2D(ImageHelper.GetImagePath("packed/combat_ui/pile_button_count.png"));
        }
        catch
        {
            return null;
        }
    }

    private static void AttachHover(NButton btn, TextureRect icon)
    {
        void Show()
        {
            try
            {
                if (!GodotObject.IsInstanceValid(btn)) return;
                var tip = new HoverTip(
                    new LocString("card_keywords", "DRAGON_HEAP.title"),
                    new LocString("card_keywords", "DRAGON_HEAP.description"));
                var shown = NHoverTipSet.CreateAndShow(btn, tip);
                shown?.SetGlobalPosition(new Vector2(btn.GlobalPosition.X - 150f, btn.GlobalPosition.Y - 170f));
                var tween = btn.CreateTween();
                tween.TweenProperty(icon, "scale", new Vector2(1.18f, 1.18f), 0.08).SetEase(Tween.EaseType.Out);
            }
            catch { }
        }
        void Hide()
        {
            try
            {
                if (GodotObject.IsInstanceValid(btn)) NHoverTipSet.Remove(btn);
                if (GodotObject.IsInstanceValid(icon))
                {
                    var tween = btn.CreateTween();
                    tween.TweenProperty(icon, "scale", Vector2.One, 0.18).SetEase(Tween.EaseType.Out);
                }
            }
            catch { }
        }
        btn.MouseEntered += Show;
        btn.MouseExited += Hide;
        btn.FocusEntered += Show;
        btn.FocusExited += Hide;
    }

    private static void OnHeapButtonReleased(NClickableControl _)
    {
        if (_combatPlayer != null)
            ToggleHeapScreen(_combatPlayer);
    }

    private static void ToggleHeapScreen(Player player)
    {
        try
        {
            var cap = NCapstoneContainer.Instance;
            if (cap == null) return;

            if (_heapScreen != null && GodotObject.IsInstanceValid(_heapScreen)
                && ReferenceEquals(cap.CurrentCapstoneScreen, _heapScreen))
            {
                cap.Close();
                _heapScreen = null;
                return;
            }

            var scene = PreloadManager.Cache.GetScene(DeckViewScenePath);
            if (scene == null)
            {
                Log.Warn("[DragonbornMod] heap open failed: deck_view_screen scene missing");
                return;
            }

            var screen = scene.Instantiate<NDeckViewScreen>(PackedScene.GenEditState.Disabled);
            typeof(NDeckViewScreen).GetField("_player", PrivateInstance)?.SetValue(screen, player);
            cap.Open(screen);

            var models = new List<CardModel>();
            foreach (var entry in DragonbornTreasure.For(player).Heap)
            {
                var model = DragonbornTreasure.GetDisplayModel(entry);
                if (model != null) models.Add(model);
            }

            var cardsField = typeof(NCardsViewScreen).GetField("_cards", PrivateInstance);
            if (cardsField != null)
                cardsField.SetValue(screen, models);
            else
                Log.Warn("[DragonbornMod] heap open failed: _cards field missing");

            var display = typeof(NDeckViewScreen).GetMethod("DisplayCards", PrivateInstance);
            if (display != null)
            {
                try { display.Invoke(screen, null); }
                catch (Exception e)
                {
                    var inner = e is TargetInvocationException tie && tie.InnerException != null ? tie.InnerException : e;
                    Log.Warn("[DragonbornMod] heap DisplayCards failed: " + inner.Message);
                }
            }
            else
            {
                Log.Warn("[DragonbornMod] heap open failed: DisplayCards method missing");
            }

            DecorateScreen(screen, models.Count);

            try
            {
                var bottom = screen.GetNodeOrNull<RichTextLabel>("%BottomLabel");
                if (bottom != null)
                    bottom.Text = models.Count > 0
                        ? $"[center]财宝堆 · 共 {models.Count} 张财宝卡 · 点击卡牌可查看详情[/center]"
                        : "[center]财宝堆是空的 · 每场战斗开始时从龙裔藏宝库复制当前财宝卡[/center]";
            }
            catch { }

            _heapScreen = screen;
            Log.Info($"[DragonbornMod] heap screen opened with {models.Count} card(s)");
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] heap screen open failed: " + e.Message);
        }
    }

    private static void DecorateScreen(NDeckViewScreen screen, int count)
    {
        try
        {
            var title = new Label
            {
                Name = "DragonbornHeapTitle",
                Text = "财宝堆",
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            title.AnchorLeft = 0f;
            title.AnchorRight = 0f;
            title.AnchorTop = 0f;
            title.AnchorBottom = 0f;
            title.OffsetLeft = 42f;
            title.OffsetRight = 320f;
            title.OffsetTop = 18f;
            title.OffsetBottom = 62f;
            title.AddThemeFontSizeOverride("font_size", 32);
            title.AddThemeColorOverride("font_color", new Color("F0C060"));
            title.AddThemeColorOverride("font_outline_color", Colors.Black);
            title.AddThemeConstantOverride("outline_size", 8);
            screen.AddChild(title);

            var countBadge = new Label
            {
                Name = "DragonbornHeapCountBadge",
                Text = $"{count} 张",
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            countBadge.AnchorLeft = 1f;
            countBadge.AnchorRight = 1f;
            countBadge.AnchorTop = 0f;
            countBadge.AnchorBottom = 0f;
            countBadge.OffsetLeft = -260f;
            countBadge.OffsetRight = -44f;
            countBadge.OffsetTop = 18f;
            countBadge.OffsetBottom = 62f;
            countBadge.AddThemeFontSizeOverride("font_size", 28);
            countBadge.AddThemeColorOverride("font_color", new Color("FFE4A8"));
            countBadge.AddThemeColorOverride("font_outline_color", Colors.Black);
            countBadge.AddThemeConstantOverride("outline_size", 8);
            screen.AddChild(countBadge);

            if (count == 0)
            {
                var empty = new Label
                {
                    Name = "DragonbornHeapEmptyLabel",
                    Text = "财宝堆是空的\n击败怪物后可获得财宝卡，下一场战斗开始时会从藏宝库复制到这里",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                empty.AnchorLeft = 0.5f;
                empty.AnchorRight = 0.5f;
                empty.AnchorTop = 0.5f;
                empty.AnchorBottom = 0.5f;
                empty.OffsetLeft = -360f;
                empty.OffsetRight = 360f;
                empty.OffsetTop = -70f;
                empty.OffsetBottom = 70f;
                empty.AddThemeFontSizeOverride("font_size", 26);
                empty.AddThemeColorOverride("font_color", new Color("E8D8B8"));
                empty.AddThemeColorOverride("font_outline_color", Colors.Black);
                empty.AddThemeConstantOverride("outline_size", 8);
                screen.AddChild(empty);
            }
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] heap screen decoration failed: " + e.Message);
        }
    }
}

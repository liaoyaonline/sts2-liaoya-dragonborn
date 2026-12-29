using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using DragonbornMod.Powers;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔「临时血量」在生命条右端的金色数值徽章（类似截图中箭头所指的金色数字）。
/// 有临时血量时显示在生命条右端，数量为 0 或角色死亡时隐藏。
/// </summary>
public static class DragonbornTempHpBadge
{
    private const string BadgeName = "DragonbornTempHpBadge";
    private const float BadgeSize = 46f;

    private static readonly FieldInfo? HealthBarCreatureField =
        typeof(NHealthBar).GetField("_creature", BindingFlags.Instance | BindingFlags.NonPublic);

    private sealed class Subscription
    {
        public PowerModel? Power;
        public Action? Handler;
    }

    private static readonly Dictionary<NHealthBar, Subscription> Subscriptions = new Dictionary<NHealthBar, Subscription>();

    public static void Refresh(NHealthBar bar)
    {
        try
        {
            if (bar == null || !GodotObject.IsInstanceValid(bar)) return;
            Control? container = bar.HpBarContainer;
            if (container == null || !GodotObject.IsInstanceValid(container)) return;

            Control? root = container.GetNodeOrNull<Control>(BadgeName);
            if (root == null)
            {
                root = BuildBadge();
                container.AddChild(root);
            }

            Creature? creature = HealthBarCreatureField?.GetValue(bar) as Creature;
            PowerModel? power = null;
            if (creature != null)
            {
                try { power = creature.GetPower<DragonTempHpPower>(); }
                catch { power = null; }
            }
            SyncSubscription(bar, power);
            UpdateBadge(root, container, creature, power);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("temp hp badge refresh failed: " + e.Message);
        }
    }

    /// <summary>角色身上的临时血量发生变化后，延迟刷新其生命条徽章。</summary>
    public static void ScheduleRefreshFor(Creature? creature)
    {
        try
        {
            if (creature == null) return;
            var node = NCombatRoom.Instance?.GetCreatureNode(creature);
            if (node == null) return;
            var stateDisplay = node.GetNodeOrNull<NCreatureStateDisplay>("%HealthBar");
            var healthBar = stateDisplay?.GetNodeOrNull<NHealthBar>("%HealthBar");
            if (healthBar == null) return;
            Callable.From(() =>
            {
                try
                {
                    if (GodotObject.IsInstanceValid(healthBar)) Refresh(healthBar);
                }
                catch { /* ignore */ }
            }).CallDeferred();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("temp hp badge schedule failed: " + e.Message);
        }
    }

    private static Control BuildBadge()
    {
        var root = new Control
        {
            Name = BadgeName,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            Size = new Vector2(BadgeSize, BadgeSize),
            // 与血条同级绘制，避免过高的 ZIndex 盖在暂停菜单遮罩之上。
            ZIndex = 0
        };
        var icon = new TextureRect
        {
            Name = "BadgeIcon",
            Texture = DragonArt.Load("ui/temp_hp_badge"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = Vector2.Zero,
            Size = new Vector2(BadgeSize, BadgeSize)
        };
        root.AddChild(icon);
        var label = new Label
        {
            Name = "BadgeLabel",
            Text = "0",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Position = new Vector2(0f, -1f),
            Size = new Vector2(BadgeSize, BadgeSize)
        };
        label.AddThemeColorOverride("font_color", new Color("FFF3B8"));
        label.AddThemeColorOverride("font_outline_color", new Color("3B1C02"));
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeFontSizeOverride("font_size", 22);
        root.AddChild(label);
        return root;
    }

    private static void SyncSubscription(NHealthBar bar, PowerModel? power)
    {
        if (!Subscriptions.TryGetValue(bar, out var sub))
        {
            sub = new Subscription();
            Subscriptions[bar] = sub;
        }
        if (ReferenceEquals(sub.Power, power)) return;
        if (sub.Power != null && sub.Handler != null)
        {
            try
            {
                sub.Power.DisplayAmountChanged -= sub.Handler;
                sub.Power.Removed -= sub.Handler;
            }
            catch { /* ignore */ }
        }
        sub.Power = power;
        sub.Handler = null;
        if (power != null)
        {
            Action handler = () =>
            {
                try
                {
                    if (GodotObject.IsInstanceValid(bar)) Refresh(bar);
                }
                catch { /* ignore */ }
            };
            sub.Handler = handler;
            power.DisplayAmountChanged += handler;
            power.Removed += handler;
        }
    }

    private static void UpdateBadge(Control root, Control container, Creature? creature, PowerModel? power)
    {
        int amount = 0;
        if (power != null)
        {
            try { amount = power.Amount; } catch { amount = 0; }
        }
        bool show = creature != null && creature.IsAlive && creature.CurrentHp > 0 && amount > 0;
        root.Visible = show;
        if (!show) return;

        var label = root.GetNodeOrNull<Label>("BadgeLabel");
        if (label != null) label.Text = amount.ToString();

        // 贴在生命条右端，垂直居中并略微超出条尾（与截图一致）。
        Vector2 containerSize = container.Size;
        float x = Math.Max(0f, containerSize.X - BadgeSize * 0.62f);
        float y = (containerSize.Y - BadgeSize) * 0.5f;
        root.Position = new Vector2(x, y);
        root.Size = new Vector2(BadgeSize, BadgeSize);
    }
}

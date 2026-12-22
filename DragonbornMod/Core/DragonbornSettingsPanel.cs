using System;
using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace DragonbornMod.Core;

/// <summary>主菜单“龙裔 mod 设置”面板：两个开关（卡牌音效、台词文字特效）。</summary>
public static class DragonbornSettingsPanel
{
    public const string OverlayName = "DragonbornModSettingsOverlay";

    public static void Toggle(Node host)
    {
        try
        {
            if (host == null) return;
            var existing = host.GetNodeOrNull<Control>(OverlayName);
            if (existing != null)
            {
                existing.QueueFree();
                return;
            }
            var overlay = Build();
            host.AddChild(overlay);
            Log.Info("[DragonbornMod] settings panel opened.");
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] settings panel failed: " + e.Message);
        }
    }

    private static Control Build()
    {
        var overlay = new Control
        {
            Name = OverlayName,
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        overlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);

        var dim = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.62f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        overlay.AddChild(dim);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        overlay.AddChild(center);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(560f, 0f) };
        panel.AddThemeStyleboxOverride("panel", MakePanelStyle());
        center.AddChild(panel);

        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", 28);
        margin.AddThemeConstantOverride("margin_right", 28);
        margin.AddThemeConstantOverride("margin_top", 24);
        margin.AddThemeConstantOverride("margin_bottom", 24);
        panel.AddChild(margin);

        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 16);
        margin.AddChild(box);

        var title = new Label { Text = "龙裔 mod 设置" };
        title.AddThemeFontSizeOverride("font_size", 34);
        title.AddThemeColorOverride("font_color", new Color("F0D8A0"));
        box.AddChild(title);

        var hint = new Label { Text = "以下开关只影响龙裔 mod，不影响原版与其他 mod。", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        hint.AddThemeFontSizeOverride("font_size", 18);
        hint.AddThemeColorOverride("font_color", new Color("BFB8AA"));
        box.AddChild(hint);

        var audio = new CheckBox
        {
            Text = "开启龙裔卡牌音效",
            ButtonPressed = DragonbornSettings.VoiceAudioEnabled,
            FocusMode = Control.FocusModeEnum.None
        };
        audio.AddThemeFontSizeOverride("font_size", 24);
        audio.Toggled += on => DragonbornSettings.SetVoiceAudio(on);
        box.AddChild(audio);

        var textFx = new CheckBox
        {
            Text = "开启龙裔文字特效（攻击/防御时龙裔头顶台词气泡）",
            ButtonPressed = DragonbornSettings.TextFxEnabled,
            FocusMode = Control.FocusModeEnum.None
        };
        textFx.AddThemeFontSizeOverride("font_size", 24);
        textFx.Toggled += on => DragonbornSettings.SetTextFx(on);
        box.AddChild(textFx);

        var footer = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        footer.AddThemeConstantOverride("separation", 12);
        box.AddChild(footer);

        var close = new Button
        {
            Text = "关闭",
            CustomMinimumSize = new Vector2(140f, 48f),
            FocusMode = Control.FocusModeEnum.None
        };
        close.AddThemeFontSizeOverride("font_size", 22);
        close.Pressed += () => overlay.QueueFree();
        footer.AddChild(close);

        return overlay;
    }

    private static StyleBoxFlat MakePanelStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.09f, 0.08f, 0.08f, 0.97f),
            BorderColor = new Color(0.72f, 0.55f, 0.26f, 0.95f)
        };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(8);
        return style;
    }
}

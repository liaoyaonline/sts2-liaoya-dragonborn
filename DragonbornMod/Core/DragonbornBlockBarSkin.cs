using System;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Combat;
using DragonbornMod.Characters;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔格挡条外观：受“第三形态格挡皮肤”总开关与当前形态控制。
/// - 关闭或非红龙形态：完全还原原版蓝色格挡条；
/// - 第三形态（红龙）且开关开启：现有熔岩/火焰主题皮肤（盾徽、数字配色、熔岩血条、橙金外框与暗岩底色）。
/// 格挡归零时恢复普通红色血条，其他角色完全保持原版。
/// </summary>
internal static class DragonbornBlockBarSkin
{
    private const string LavaBarShaderCode = """
        shader_type canvas_item;
        render_mode unshaded;

        varying vec2 local_pos;

        float hash21(vec2 p) {
            return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
        }

        float vnoise(vec2 p) {
            vec2 i = floor(p);
            vec2 f = fract(p);
            f = f * f * (3.0 - 2.0 * f);
            return mix(mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
                       mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x), f.y);
        }

        float fbm(vec2 p) {
            float v = 0.0;
            float a = 0.55;
            for (int i = 0; i < 3; i++) {
                v += a * vnoise(p);
                p = vec2(p.x * 1.8 - p.y * 1.15, p.x * 1.15 + p.y * 1.8) + vec2(3.7, 1.9);
                a *= 0.5;
            }
            return v;
        }

        void vertex() {
            local_pos = VERTEX;
        }

        void fragment() {
            vec4 base = texture(TEXTURE, UV);
            float lum = clamp(dot(base.rgb, vec3(0.299, 0.587, 0.114)), 0.0, 1.0);
            float shade = 0.62 + 0.55 * lum;

            vec2 q = vec2(local_pos.x * 0.042 - TIME * 0.55, local_pos.y * 0.16 + TIME * 0.04);
            float w = fbm(q * 1.3 + vec2(0.0, TIME * 0.18));
            float n1 = fbm(q * 1.9 + vec2(w * 1.25, -TIME * 0.25));
            float n2 = fbm(q * 3.4 + vec2(-TIME * 0.28, w * 1.5));
            float crack = abs(n1 - 0.5) * 2.0;
            float vein = 1.0 - smoothstep(0.04, 0.28, crack);
            float hot = smoothstep(0.45, 0.82, n2);
            float flow = 0.5 + 0.5 * sin(local_pos.x * 0.075 - TIME * 3.2 + n2 * 5.0);
            float molten = clamp(vein * (0.55 + 0.45 * hot) + flow * 0.38 + hot * 0.18, 0.0, 1.0);

            vec3 crust = vec3(0.34, 0.045, 0.012);
            vec3 orange = vec3(1.0, 0.28, 0.035);
            vec3 hot_col = vec3(1.0, 0.72, 0.22);
            vec3 lava = mix(orange, hot_col, clamp(molten * 1.05, 0.0, 1.0));
            vec3 col = mix(crust, lava, molten);
            col += vec3(1.0, 0.40, 0.07) * pow(flow, 3.0) * 0.28;
            COLOR = vec4(col * shade, base.a);
        }
        """;

    private const string OutlineShaderCode = """
        shader_type canvas_item;
        render_mode unshaded;

        void fragment() {
            vec4 base = texture(TEXTURE, UV);
            float lum = clamp(dot(base.rgb, vec3(0.333)), 0.0, 1.0);
            float pulse = 0.82 + 0.18 * sin(TIME * 4.2 + UV.x * 5.0);
            vec3 cool = vec3(1.0, 0.36, 0.05);
            vec3 hot = vec3(1.0, 0.82, 0.34);
            vec3 col = mix(cool, hot, 0.5 + 0.5 * sin(TIME * 2.4 + UV.x * 8.0));
            COLOR = vec4(col * pulse * (0.65 + 0.45 * lum), base.a);
        }
        """;

    private const string BadgeShaderCode = """
        shader_type canvas_item;
        render_mode unshaded;

        void fragment() {
            vec4 base = texture(TEXTURE, UV);
            float hot = smoothstep(0.35, 0.70, base.r - base.g * 0.62);
            float pulse = 0.90 + 0.10 * sin(TIME * 4.6 + (UV.x + UV.y) * 5.0);
            float glint = 0.5 + 0.5 * sin(UV.y * 11.0 - TIME * 6.0);
            vec3 col = base.rgb * pulse;
            col += vec3(1.0, 0.42, 0.06) * hot * (0.10 + 0.18 * glint);
            COLOR = vec4(col, base.a);
        }
        """;

    private static readonly FieldInfo? CreatureField =
        typeof(NHealthBar).GetField("_creature", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? HpForegroundField =
        typeof(NHealthBar).GetField("_hpForeground", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? HpLabelField =
        typeof(NHealthBar).GetField("_hpLabel", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? BlockContainerField =
        typeof(NHealthBar).GetField("_blockContainer", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? BlockLabelField =
        typeof(NHealthBar).GetField("_blockLabel", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo? BlockOutlineField =
        typeof(NHealthBar).GetField("_blockOutline", BindingFlags.Instance | BindingFlags.NonPublic);

    private static readonly Color DefaultBlockOutlineTint = new Color(0.705882f, 0.886275f, 1f, 1f);
    private static readonly Color DefaultHpBgTint = new Color(0.164706f, 0.376471f, 0.419608f, 0.752941f);
    private static readonly Color DefaultBlockLabelFont = new Color(1f, 0.964706f, 0.886275f, 1f);
    private static readonly Color DefaultBlockLabelOutline = new Color(0.042f, 0.3318f, 0.42f, 1f);
    private static readonly Color LavaTextColor = new Color("FFE7B0");
    private static readonly Color LavaTextOutlineColor = new Color("5A1406");
    private static readonly Color LavaHpBgTint = new Color(0.20f, 0.075f, 0.05f, 0.82f);
    private const string VanillaIconMeta = "dragonborn_vanilla_block_icon";

    private static ShaderMaterial? _barMaterial;
    private static ShaderMaterial? _outlineMaterial;
    private static ShaderMaterial? _badgeMaterial;

    public static void Refresh(NHealthBar bar)
    {
        try
        {
            if (bar == null || !GodotObject.IsInstanceValid(bar)) return;
            var creature = CreatureField?.GetValue(bar) as Creature;
            if (creature?.Player?.Character is not Dragonborn) return;

            var blockOutline = BlockOutlineField?.GetValue(bar) as NinePatchRect;
            var hpForeground = HpForegroundField?.GetValue(bar) as NinePatchRect;
            var blockContainer = BlockContainerField?.GetValue(bar) as Control;
            var blockLabel = BlockLabelField?.GetValue(bar) as Label;
            var hpLabel = HpLabelField?.GetValue(bar) as Label;
            var hpBackground = bar.GetNodeOrNull<NinePatchRect>("HpBarContainer/HpBackground");
            var blockIcon = blockContainer?.GetNodeOrNull<TextureRect>("BlockIcon");

            // 原版 RefreshBlockUi 在本 postfix 之前已经完成显隐与颜色赋值；
            // BlockOutline 可见即代表当前处于格挡状态（包含追踪来源格挡）。
            bool blockActive = blockOutline != null && blockOutline.Visible;
            var look = DragonbornBlockStyle.Resolve(StageOf(creature));
            bool lavaActive = look == DragonbornBlockLook.Lava && blockActive;

            // 先撤掉本 mod 可能留在控件上的自定义材质/缩放/配色，再按当前形态套用对应外观。
            if (hpForeground != null)
            {
                hpForeground.Material = null;
                if (lavaActive)
                {
                    hpForeground.SelfModulate = Colors.White;
                    hpForeground.Material = GetBarMaterial();
                }
                // 其余情况保留原版 RefreshBlockUi 写入的 SelfModulate（格挡蓝 / 非格挡红）。
            }
            if (blockOutline != null)
            {
                blockOutline.Material = null;
                blockOutline.Modulate = DefaultBlockOutlineTint;
                if (lavaActive)
                {
                    blockOutline.Modulate = Colors.White;
                    blockOutline.Material = GetOutlineMaterial();
                }
            }
            if (hpLabel != null && lavaActive)
                hpLabel.AddThemeColorOverride("font_outline_color", LavaTextOutlineColor);
            if (blockLabel != null)
            {
                blockLabel.AddThemeColorOverride("font_color", lavaActive ? LavaTextColor : DefaultBlockLabelFont);
                blockLabel.AddThemeColorOverride("font_outline_color", lavaActive ? LavaTextOutlineColor : DefaultBlockLabelOutline);
            }
            if (blockIcon != null)
            {
                Texture2D? vanillaIcon = GetVanillaIcon(blockIcon);
                blockIcon.Material = null;
                blockIcon.Scale = Vector2.One;
                blockIcon.PivotOffset = Vector2.Zero;
                if (vanillaIcon != null) blockIcon.Texture = vanillaIcon;
                if (lavaActive)
                {
                    var lavaTex = DragonArt.Load("ui/block_lava");
                    if (lavaTex != null) blockIcon.Texture = lavaTex;
                    blockIcon.Material = GetBadgeMaterial();
                    // 个位数保持原比例；十位数/百位数逐级放大盾徽，数字仍保持居中。
                    int blockValue = Math.Max(0, creature.Block);
                    int digits = blockValue.ToString().Length;
                    float badgeScale = digits >= 4 ? 1.60f : (digits == 3 ? 1.44f : (digits == 2 ? 1.26f : 1f));
                    blockIcon.PivotOffset = blockIcon.Size * 0.5f;
                    blockIcon.Scale = new Vector2(badgeScale, badgeScale);
                }
            }
            if (hpBackground != null) hpBackground.Modulate = lavaActive ? LavaHpBgTint : DefaultHpBgTint;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("block bar skin refresh failed: " + e.Message);
        }
    }

    private static int StageOf(Creature creature)
    {
        try { return DragonbornRules.GetStage(creature); }
        catch { return 0; }
    }

    private static Texture2D? GetVanillaIcon(TextureRect blockIcon)
    {
        if (!blockIcon.HasMeta(VanillaIconMeta))
        {
            var tex = blockIcon.Texture;
            if (tex != null) blockIcon.SetMeta(VanillaIconMeta, tex);
        }
        if (!blockIcon.HasMeta(VanillaIconMeta)) return null;
        return blockIcon.GetMeta(VanillaIconMeta).As<Texture2D>();
    }

    /// <summary>设置开关变化后立刻重绘场景里现有血条；主菜单无血条时会安静跳过。</summary>
    public static void RefreshAll()
    {
        try
        {
            if (Engine.GetMainLoop() is not SceneTree tree || tree.Root == null) return;
            foreach (Node node in tree.Root.FindChildren("*", "", true, false))
            {
                if (node is NHealthBar bar) bar.RefreshValues();
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("block bar refresh all failed: " + e.Message);
        }
    }

    private static ShaderMaterial GetBarMaterial()
    {
        return _barMaterial ??= MakeMaterial(LavaBarShaderCode);
    }

    private static ShaderMaterial GetOutlineMaterial()
    {
        return _outlineMaterial ??= MakeMaterial(OutlineShaderCode);
    }

    private static ShaderMaterial GetBadgeMaterial()
    {
        return _badgeMaterial ??= MakeMaterial(BadgeShaderCode);
    }

    private static ShaderMaterial MakeMaterial(string code)
    {
        return new ShaderMaterial { Shader = new Shader { Code = code } };
    }
}

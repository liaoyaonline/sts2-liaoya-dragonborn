using System;
using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;

namespace DragonbornMod.Core;

/// <summary>可重绘画布：把 _Draw 转发给委托，用于同一特效里的普通混合层（烟雾/焦痕）。</summary>
public partial class DragonbornFxCanvas : Node2D
{
    public Action? OnDraw;

    public override void _Draw()
    {
        OnDraw?.Invoke();
    }

    public void DrawSoft(Texture2D tex, Vector2 pos, float rx, float ry, Color color)
    {
        DrawTextureRect(tex, new Rect2(pos.X - rx, pos.Y - ry, rx * 2f, ry * 2f), false, color);
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================
    // 直接继承 Node2D：不写这份绑定，引擎不会回调虚方法（_Ready/_Process/_Draw 等），节点会“逻辑在跑但画面全空”。

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Draw = "_Draw";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(1);
        list.Add(new MethodInfo(MethodName._Draw,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Draw && args.Count == 0) { _Draw(); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Draw) return true;
        return base.HasGodotClassMethod(in method);
    }
}

/// <summary>程序化火焰共用工具：运行时生成柔边圆形贴图与火焰色带。</summary>
public static class DragonFireUtil
{
    private static Texture2D? _soft;

    /// <summary>64x64 高斯柔边白色圆点（径向 alpha），用于叠加出体积感火焰。</summary>
    public static Texture2D SoftDot()
    {
        if (_soft != null) return _soft;
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d2 = dx * dx + dy * dy;
                float a = d2 >= 1f ? 0f : Mathf.Exp(-d2 * 4.2f) * (1f - d2);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(a, 0f, 1f)));
            }
        }
        _soft = ImageTexture.CreateFromImage(img);
        return _soft;
    }

    private static Texture2D? _moltenDrop;
    private static Texture2D? _boilBubble;
    private static Texture2D? _emberSpark;

    private static Color Over(Color bottom, Color top)
    {
        float a = top.A + bottom.A * (1f - top.A);
        if (a <= 0.0001f) return Colors.Transparent;
        float inv = 1f / a;
        return new Color(
            (top.R * top.A + bottom.R * bottom.A * (1f - top.A)) * inv,
            (top.G * top.A + bottom.G * bottom.A * (1f - top.A)) * inv,
            (top.B * top.A + bottom.B * bottom.A * (1f - top.A)) * inv, a);
    }

    /// <summary>64x64 预渲染熔岩滴：外晕 + 橙红球 + 偏左上亮黄核。替代每帧 draw_circle(antialiased) 的多边形生成。</summary>
    public static Texture2D MoltenDrop()
    {
        if (_moltenDrop != null) return _moltenDrop;
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - half) / half;
                float ny = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float glow = Mathf.Exp(-d * d * 3.8f) * (1f - SmoothRange(0.74f, 1f, d)) * 0.70f;
                Color c = new Color(1f, 0.21f, 0.016f, glow);
                float body = 1f - SmoothRange(0.50f, 0.62f, d);
                if (body > 0.001f)
                {
                    float hx = nx + 0.17f, hy = ny + 0.23f;
                    float h = 1f - SmoothRange(0.10f, 0.50f, Mathf.Sqrt(hx * hx + hy * hy));
                    Color core = new Color(1f, 0.29f, 0.03f).Lerp(new Color(1f, 0.63f, 0.12f), h);
                    core = core.Lerp(new Color(1f, 0.88f, 0.40f), h * h);
                    core.A = body * 0.96f;
                    c = Over(c, core);
                }
                img.SetPixel(x, y, c);
            }
        }
        _moltenDrop = ImageTexture.CreateFromImage(img);
        return _moltenDrop;
    }

    /// <summary>64x64 预渲染沸腾气泡：椭圆柔晕 + 橙色鼓泡 + 高光。贴图主体半径约占半宽的 44%，绘制时按 r*2.02 放大。</summary>
    public static Texture2D BoilBubble()
    {
        if (_boilBubble != null) return _boilBubble;
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        const float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float gx = dx / 29f, gy = dy / 18f;
                float gd = Mathf.Sqrt(gx * gx + gy * gy);
                float glow = Mathf.Exp(-gd * gd * 2.8f) * (1f - SmoothRange(0.70f, 1f, gd)) * 0.60f;
                Color c = new Color(1f, 0.33f, 0.045f, glow);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float body = 1f - SmoothRange(12.6f, 14.4f, d);
                if (body > 0.001f)
                {
                    float ix = dx + 2.2f, iy = dy + 2.8f;
                    float inner = 1f - SmoothRange(2.5f, 8.5f, Mathf.Sqrt(ix * ix + iy * iy));
                    Color bc = new Color(1f, 0.46f, 0.08f).Lerp(new Color(1f, 0.82f, 0.30f), inner);
                    float sx = dx + 4.0f, sy = dy + 4.8f;
                    float spec = 1f - SmoothRange(1.0f, 3.0f, Mathf.Sqrt(sx * sx + sy * sy));
                    bc = bc.Lerp(new Color(1f, 0.98f, 0.82f), spec * 0.95f);
                    bc.A = body * 0.96f;
                    c = Over(c, bc);
                }
                img.SetPixel(x, y, c);
            }
        }
        _boilBubble = ImageTexture.CreateFromImage(img);
        return _boilBubble;
    }

    /// <summary>64x64 预渲染火星：红橙柔晕 + 亮黄小核。用于变身边框火星等粒子。</summary>
    public static Texture2D EmberSpark()
    {
        if (_emberSpark != null) return _emberSpark;
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - half) / half;
                float ny = (y + 0.5f - half) / half;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                float halo = Mathf.Exp(-d * d * 4.8f) * (1f - SmoothRange(0.70f, 1f, d)) * 0.85f;
                Color c = new Color(1f, 0.20f, 0.02f, halo);
                float core = 1f - SmoothRange(0.07f, 0.18f, d);
                if (core > 0.001f)
                    c = Over(c, new Color(1f, 0.73f, 0.30f, core * 0.95f));
                img.SetPixel(x, y, c);
            }
        }
        _emberSpark = ImageTexture.CreateFromImage(img);
        return _emberSpark;
    }

    /// <summary>火焰颜色随生命周期：白黄 → 金黄 → 橙红 → 暗红。</summary>
    public static Color Ramp(float t, float alpha)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        Color c;
        if (t < 0.14f)
            c = new Color(1f, 0.98f, 0.84f).Lerp(new Color(1f, 0.78f, 0.28f), t / 0.14f);
        else if (t < 0.42f)
            c = new Color(1f, 0.78f, 0.28f).Lerp(new Color(1f, 0.42f, 0.08f), (t - 0.14f) / 0.28f);
        else if (t < 0.72f)
            c = new Color(1f, 0.42f, 0.08f).Lerp(new Color(0.9f, 0.18f, 0.03f), (t - 0.42f) / 0.30f);
        else
            c = new Color(0.9f, 0.18f, 0.03f).Lerp(new Color(0.45f, 0.07f, 0.02f), (t - 0.72f) / 0.28f);
        return new Color(c.R, c.G, c.B, Mathf.Clamp(alpha, 0f, 1f));
    }

    // ---------------- 视觉升级用：程序化纹理与着色器 ----------------

    private static Texture2D? _white;
    private static Texture2D? _wisp;
    private static Texture2D? _tongue;
    private static Shader? _jetShader;
    private static Shader? _lavaPoolShader;
    private static Shader? _lavaVeinsShader;
    private static Shader? _lavaSurfaceShader;
    private static CanvasItemMaterial? _mixMaterial;

    /// <summary>1x1 白色贴图：给带着色的 Polygon2D 提供 UV 与采样。</summary>
    public static Texture2D WhitePixel()
    {
        if (_white != null) return _white;
        var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
        img.SetPixel(0, 0, Colors.White);
        _white = ImageTexture.CreateFromImage(img);
        return _white;
    }

    /// <summary>普通混合材质：用于烟、焦痕等不该发光的层（避免继承父节点的加色材质）。</summary>
    public static CanvasItemMaterial MixMaterial()
    {
        _mixMaterial ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mix };
        return _mixMaterial;
    }

    private static float C01(float x) => Mathf.Clamp(x, 0f, 1f);

    private static float SmoothRange(float a, float b, float x)
    {
        float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float Hash2(float x, float y)
    {
        float v = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f;
        return v - Mathf.Floor(v);
    }

    private static float ValueNoise(float x, float y)
    {
        float ix = Mathf.Floor(x), iy = Mathf.Floor(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash2(ix, iy), b = Hash2(ix + 1f, iy), c = Hash2(ix, iy + 1f), d = Hash2(ix + 1f, iy + 1f);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    private static float Fbm2(float x, float y)
    {
        float v = 0f, a = 0.55f;
        for (int i = 0; i < 3; i++)
        {
            v += a * ValueNoise(x, y);
            float nx = x * 1.9f - y * 1.1f + 7.3f;
            float ny = x * 1.1f + y * 1.9f + 3.1f;
            x = nx;
            y = ny;
            a *= 0.5f;
        }
        return v;
    }

    /// <summary>96x96 程序化火焰团贴图：不规则撕裂边缘 + 偏白黄亮芯，替换原来的纯柔边圆点。</summary>
    public static Texture2D FlameWisp()
    {
        if (_wisp != null) return _wisp;
        const int size = 96;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float ang = Mathf.Atan2(ny, nx);
                float lobes = 0.76f + 0.16f * Mathf.Sin(ang * 3f + 1.2f) + 0.10f * Mathf.Sin(ang * 5f - 0.7f);
                float r = Mathf.Sqrt(nx * nx + ny * ny * 1.08f) / Mathf.Max(0.2f, lobes);
                float n = Fbm2(nx * 3.2f + 5.1f, ny * 3.2f + 2.3f);
                float body = 1f - r;
                float a = C01((body * 1.25f + (n - 0.48f) * 0.95f - 0.10f) / 0.72f);
                a = a * a * (3f - 2f * a);
                if (body <= 0f) a = 0f;
                float core = C01(body * 1.7f);
                img.SetPixel(x, y, new Color(1f, 0.72f + 0.28f * core, 0.36f + 0.50f * core, C01(a)));
            }
        }
        _wisp = ImageTexture.CreateFromImage(img);
        return _wisp;
    }

    /// <summary>72x128 程序化竖直火舌贴图：底部宽、顶部收尖，边缘带撕裂与摇摆。</summary>
    public static Texture2D FlameTongue()
    {
        if (_tongue != null) return _tongue;
        const int w = 72, h = 128;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float v = 1f - (y + 0.5f) / h; // 0 底部 -> 1 顶部
                float nx = (x + 0.5f) / w * 2f - 1f;
                float sway = 0.24f * Mathf.Sin(v * 3.4f + 0.6f) * v;
                float width = Mathf.Sin(Mathf.Pow(C01(v * 0.96f + 0.04f), 0.72f) * Mathf.Pi);
                width *= 0.66f + 0.14f * Mathf.Sin(v * 9f);
                float dx = Mathf.Abs(nx - sway);
                float n = Fbm2(nx * 2.6f + 9.2f, v * 4.4f + 1.7f);
                float lick = width + (n - 0.5f) * 0.26f * (0.35f + 0.65f * v);
                float a = C01((lick - dx) / 0.22f);
                a *= SmoothRange(0f, 0.10f, v) * SmoothRange(0f, 0.08f, 1f - v);
                a = a * a * (3f - 2f * a);
                if (lick - dx <= 0f) a = 0f;
                float core = C01((lick - dx) / Mathf.Max(0.08f, width + 0.05f));
                img.SetPixel(x, y, new Color(1f, 0.66f + 0.34f * core, 0.28f + 0.58f * core, C01(a)));
            }
        }
        _tongue = ImageTexture.CreateFromImage(img);
        return _tongue;
    }

    private const string FireJetShaderCode = """
        shader_type canvas_item;
        render_mode blend_add, unshaded;

        uniform float u_time = 0.0;
        uniform float u_progress = 0.74;
        uniform float u_fade = 1.0;
        uniform float u_heavy = 0.0;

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
            for (int i = 0; i < 4; i++) {
                v += a * vnoise(p);
                p = vec2(p.x * 1.8 - p.y * 1.15, p.x * 1.15 + p.y * 1.8) + vec2(3.7, 1.9);
                a *= 0.5;
            }
            return v;
        }

        void fragment() {
            vec2 uv = UV;
            float x = uv.x;
            float y = uv.y * 2.0 - 1.0;
            float reach = clamp(u_progress, 0.001, 0.98);
            float speed = 4.6 + u_heavy * 1.4;
            vec2 q = vec2(x * (3.1 + u_heavy * 0.5) - u_time * speed, y * 1.15 + 0.5);
            float warp = fbm(q * 1.45 + vec2(u_time * 0.8, 0.0));
            float n = fbm(q * 1.9 + vec2(warp * 1.5, -u_time * 1.8));
            float n2 = fbm(q * 3.4 + vec2(-u_time * 2.2, warp * 2.2));
            float streak = fbm(vec2(q.x * 2.6 + 11.0, q.y * 2.2 - u_time * 1.2));

            float t = clamp(x / reach, 0.0, 1.0);
            float shape = sin(pow(t, 0.78) * 3.14159);
            float halfw = (0.13 + 0.52 * shape) * (0.90 + 0.16 * u_heavy);
            float yy = y + (warp - 0.5) * 0.85 * t;
            float d = abs(yy) / max(halfw, 0.001);
            float eat = n * 0.45 + n2 * 0.35 + streak * 0.35;
            float field = (1.0 - d) * 0.95 + (eat - 0.5) * 0.95;
            float flame = smoothstep(0.24, 0.58, field);
            flame *= 1.0 - smoothstep(reach * 0.72, reach, x + (eat - 0.5) * 0.26);
            flame *= step(x, reach);

            float dc = abs(yy) / max(halfw * 0.60, 0.001);
            float coreField = (1.0 - dc) + (n2 - 0.5) * 0.85;
            float core = smoothstep(0.42, 0.90, coreField);
            core *= 1.0 - smoothstep(reach * 0.36, reach * 0.78, x);
            core *= step(x, reach);

            vec3 c_edge = vec3(0.74, 0.075, 0.015);
            vec3 c_mid = vec3(1.0, 0.30, 0.045);
            vec3 c_hot = vec3(1.0, 0.64, 0.17);
            vec3 c_core = vec3(1.0, 0.90, 0.58);
            vec3 col = mix(c_edge, c_mid, smoothstep(0.26, 0.58, field));
            col = mix(col, c_hot, smoothstep(0.52, 0.95, field + core * 0.25));
            col = mix(col, c_core, clamp(core * 0.9, 0.0, 1.0));

            float a = flame * (0.62 + 0.38 * core) * u_fade;
            a *= 1.0 - smoothstep(0.88, 1.0, abs(y));
            a *= smoothstep(0.0, 0.035, reach);
            COLOR = vec4(col * (1.02 + 0.20 * core), clamp(a, 0.0, 1.0));
        }
        """;

    public static ShaderMaterial NewFireJetMaterial()
    {
        _jetShader ??= new Shader { Code = FireJetShaderCode };
        return new ShaderMaterial { Shader = _jetShader };
    }

    private const string LavaPoolShaderCode = """
        shader_type canvas_item;
        render_mode blend_add, unshaded;

        uniform float u_time = 0.0;
        uniform float u_intensity = 1.0;
        uniform float u_open = 1.0;
        // 掠空岩浆坑链的柔化过渡；独立岩浆坑不设置这些参数，权重保持 1。
        uniform float u_prev_on = 0.0;
        uniform float u_next_on = 0.0;
        uniform float u_prev_dist = 0.0;
        uniform float u_next_dist = 0.0;
        uniform float u_half_width = 1.0;
        uniform float u_axis = 1.0;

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
            for (int i = 0; i < 4; i++) {
                v += a * vnoise(p);
                p = vec2(p.x * 1.8 - p.y * 1.15, p.x * 1.15 + p.y * 1.8) + vec2(3.7, 1.9);
                a *= 0.5;
            }
            return v;
        }

        void fragment() {
            vec2 uv = UV;
            vec2 p = vec2(uv.x * 2.0 - 1.0, (uv.y * 2.0 - 1.0) / 0.42);
            float scale = mix(0.55, 1.0, smoothstep(0.0, 1.0, u_open));
            // 池面 ColorRect 的上下透明边占了大半面积：超出椭圆影响范围的像素直接输出透明，省掉后面的多重 fbm 采样。
            if (length(p) > 1.26 * scale) {
                COLOR = vec4(0.0);
            } else {
            float ang = atan(p.y, p.x);
            float wob = 0.06 * sin(ang * 5.0 + 1.3) + 0.035 * sin(ang * 9.0 - 0.7) + 0.025 * sin(ang * 14.0 + 0.4);
            float r = length(p) / max(0.15, scale * (0.90 + wob));
            float edgeNoise = fbm(p * 3.0 + vec2(u_time * 0.25, -u_time * 0.18));
            float inside = 1.0 - smoothstep(0.78, 1.04, r + (edgeNoise - 0.5) * 0.34);

            vec2 q = p * 2.45 + vec2(u_time * 0.22, -u_time * 0.15);
            float w = fbm(q * 1.6 + vec2(0.0, u_time * 0.12));
            float n1 = fbm(q * 1.9 + vec2(w * 1.4, w * 0.8));
            float n2 = fbm(q * 3.3 + vec2(-u_time * 0.33, w * 2.1));
            float crack = abs(n1 - 0.5) * 2.0;
            float vein = 1.0 - smoothstep(0.04, 0.26, crack);
            float hot = smoothstep(0.42, 0.82, n2);
            vec3 crust = vec3(0.44, 0.055, 0.012);
            vec3 c_lava = mix(vec3(1.0, 0.24, 0.03), vec3(1.0, 0.56, 0.12), clamp(vein * 0.75 + hot * 0.35, 0.0, 1.0));
            c_lava = mix(c_lava, vec3(1.0, 0.82, 0.40), smoothstep(0.55, 0.98, vein * (0.55 + 0.45 * hot) + hot * 0.30));
            float molten = clamp(vein * (0.55 + 0.45 * hot) + hot * 0.38, 0.0, 1.0);
            vec3 col = mix(crust, c_lava, molten);
            float core = 1.0 - smoothstep(0.0, 0.95, r);
            col += vec3(1.0, 0.42, 0.08) * core * core * 0.32;
            float pulse = 0.84 + 0.16 * sin(u_time * 11.0 + n1 * 4.0);
            float a = inside * u_intensity * (0.42 + 0.62 * molten) * pulse;
            a *= 1.0 - smoothstep(0.90, 1.0, abs(uv.y * 2.0 - 1.0));
            // 相邻坑之间做互补权重过渡：同一位置两层权重相加为 1，重叠处不再叠亮。
            float local_x = (uv.x * 2.0 - 1.0) * u_half_width * u_axis;
            float prev_w = u_prev_dist > 0.001 ? u_prev_on * (1.0 - smoothstep(-u_prev_dist, 0.0, local_x)) : 0.0;
            float next_w = u_next_dist > 0.001 ? u_next_on * smoothstep(0.0, u_next_dist, local_x) : 0.0;
            float seam_w = clamp((1.0 - prev_w) * (1.0 - next_w), 0.0, 1.0);
            a *= seam_w;
            COLOR = vec4(col * (1.02 + 0.28 * molten), clamp(a, 0.0, 1.0));
            }
        }
        """;

    public static ShaderMaterial NewLavaPoolMaterial()
    {
        _lavaPoolShader ??= new Shader { Code = LavaPoolShaderCode };
        return new ShaderMaterial { Shader = _lavaPoolShader };
    }

    private const string LavaVeinsShaderCode = """
        shader_type canvas_item;
        render_mode blend_add, unshaded;

        uniform float u_age = 0.0;
        uniform float u_open = 0.0;
        uniform float u_hot = 1.0;
        uniform float u_visible = 0.0;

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
            for (int i = 0; i < 4; i++) {
                v += a * vnoise(p);
                p = vec2(p.x * 1.8 - p.y * 1.15, p.x * 1.15 + p.y * 1.8) + vec2(3.7, 1.9);
                a *= 0.5;
            }
            return v;
        }

        void fragment() {
            vec2 p = vec2((UV.x * 2.0 - 1.0) * 1.45, (UV.y * 2.0 - 1.0) * 2.255);
            float ang = atan(p.y, p.x);
            float ripple = sin(ang * 7.0 + 1.17) * 0.064 + sin(ang * 13.0 - 0.32) * 0.032;
            float rn = length(p) / (0.94 + ripple);
            float scale = 0.46 + 0.54 * smoothstep(0.0, 1.0, u_open);
            float rr = rn / max(0.20, scale);
            float band = smoothstep(0.46, 0.72, rr) * (1.0 - smoothstep(0.98, 1.20, rr));

            float swirl = u_age * 0.35;
            vec2 dir = vec2(cos(ang + swirl), sin(ang + swirl));
            vec2 q = dir * 2.8 + vec2(rr * 1.7, u_age * 0.10);
            float w = fbm(q * 1.6 + vec2(0.0, rr * 1.4));
            float n1 = fbm(q * 2.1 + vec2(w * 1.5, 0.0));
            float n2 = fbm(q * 3.6 + vec2(0.0, w * 2.0 - u_age * 0.25));
            float ridge = 1.0 - smoothstep(0.015, 0.13, abs(n1 - 0.5));
            float pool = smoothstep(0.46, 0.78, n2);
            float molten = clamp(ridge * (0.55 + 0.45 * pool) + pool * 0.45, 0.0, 1.0);

            vec3 c_low = vec3(1.0, 0.22, 0.03);
            vec3 c_mid = vec3(1.0, 0.56, 0.14);
            vec3 c_hot = vec3(1.0, 0.92, 0.58);
            vec3 col = mix(c_low, c_mid, clamp(molten * 1.2, 0.0, 1.0));
            col = mix(col, c_hot, clamp(molten * u_hot * 1.05 - 0.18, 0.0, 1.0));
            float a = band * u_visible * (0.22 + 0.78 * u_hot) * (0.25 + 0.75 * molten);
            a *= 1.0 - smoothstep(0.90, 1.0, abs(UV.y * 2.0 - 1.0));
            COLOR = vec4(col * (1.0 + 0.30 * molten), clamp(a, 0.0, 1.0));
        }
        """;

    public static ShaderMaterial NewLavaVeinsMaterial()
    {
        _lavaVeinsShader ??= new Shader { Code = LavaVeinsShaderCode };
        return new ShaderMaterial { Shader = _lavaVeinsShader };
    }

    // 飞龙掠空熔岩带表面：按路径局部坐标取 UV，沿整段浆面无缝流动的碎岩暗壳 + 熔脉。
    private const string LavaSurfaceShaderCode = """
        shader_type canvas_item;
        render_mode blend_add, unshaded;

        uniform float u_time = 0.0;
        uniform float u_fade = 1.0;
        uniform float u_heat = 1.0;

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
            for (int i = 0; i < 4; i++) {
                v += a * vnoise(p);
                p = vec2(p.x * 1.8 - p.y * 1.15, p.x * 1.15 + p.y * 1.8) + vec2(3.7, 1.9);
                a *= 0.5;
            }
            return v;
        }

        void fragment() {
            vec2 p = UV * 2.2 + vec2(u_time * 0.16, -u_time * 0.11);
            float w = fbm(p * 1.6 + vec2(0.0, u_time * 0.10));
            float n1 = fbm(p * 1.9 + vec2(w * 1.4, w * 0.8));
            float n2 = fbm(p * 3.2 + vec2(-u_time * 0.25, w * 2.1));
            float crack = abs(n1 - 0.5) * 2.0;
            float vein = 1.0 - smoothstep(0.04, 0.26, crack);
            float hot = smoothstep(0.42, 0.82, n2);
            vec3 crust = mix(vec3(0.18, 0.020, 0.008), vec3(0.44, 0.055, 0.012), u_heat);
            vec3 c_lava = mix(vec3(1.0, 0.24, 0.03), vec3(1.0, 0.56, 0.12), clamp(vein * 0.75 + hot * 0.35, 0.0, 1.0));
            c_lava = mix(c_lava, vec3(1.0, 0.82, 0.40), smoothstep(0.55, 0.98, vein * (0.55 + 0.45 * hot) + hot * 0.30));
            float molten = clamp(vein * (0.55 + 0.45 * hot) + hot * 0.38, 0.0, 1.0) * (0.45 + 0.55 * u_heat);
            vec3 col = mix(crust, c_lava, clamp(molten * (0.55 + 0.45 * u_heat), 0.0, 1.0));
            float pulse = 0.84 + 0.16 * sin(u_time * 11.0 + n1 * 4.0);
            float a = u_fade * (0.52 + 0.58 * molten) * pulse;
            COLOR = vec4(col * (1.04 + 0.30 * molten), clamp(a, 0.0, 1.0));
        }
        """;

    public static ShaderMaterial NewLavaSurfaceMaterial()
    {
        _lavaSurfaceShader ??= new Shader { Code = LavaSurfaceShaderCode };
        return new ShaderMaterial { Shader = _lavaSurfaceShader };
    }
}

/// <summary>岩浆坑共用的沸腾鼓泡与岩浆液飞溅（普通混合或加色画布均可调用）。</summary>
internal static class DragonLavaPitFx
{
    private static float Fract(float x) => x - Mathf.Floor(x);
    private static float Noise(int i) => Fract(Mathf.Sin((i + 1) * 37.731f) * 1273.417f);
    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    internal static void DrawBoil(CanvasItem canvas, Vector2 center, float radiusX, float time, float intensity, int seed)
    {
        if (intensity <= 0.01f || radiusX <= 1f) return;
        Texture2D bubble = DragonFireUtil.BoilBubble();
        Texture2D drop = DragonFireUtil.MoltenDrop();
        float size = Mathf.Clamp(radiusX / 85f, 0.72f, 1.35f);
        var ringPoints = new Vector2[17];
        for (int i = 0; i < 4; i++)
        {
            int s = seed * 131 + i * 97 + 17;
            float bx = center.X + (Noise(s + 1) * 2f - 1f) * radiusX * 0.92f;
            float by = center.Y + (Noise(s + 2) * 2f - 1f) * radiusX * 0.13f;
            float period = (0.90f + 0.55f * Noise(s + 3)) / Mathf.Lerp(0.88f, 1.15f, (size - 0.72f) / 0.63f);
            float phase = Noise(s + 4);
            float cycle = Fract(time / Mathf.Max(0.2f, period) + phase);
            float bubbleRadius = radiusX * (0.095f + 0.075f * Noise(s + 5));
            const float swellShare = 0.60f;
            if (cycle < swellShare)
            {
                float p = cycle / swellShare;
                float grow = Smooth(p);
                float r = bubbleRadius * (0.25f + 0.95f * grow);
                Vector2 pos = new Vector2(bx, by - r * 0.34f * grow);
                float a = Mathf.Clamp(p / 0.14f, 0f, 1f) * intensity;
                canvas.DrawTextureRect(bubble, new Rect2(pos.X - r * 2.02f, pos.Y - r * 2.02f, r * 4.04f, r * 4.04f), false,
                    new Color(1f, 1f, 1f, a));
                continue;
            }
            float tailShare = 1f - swellShare;
            float tp = (cycle - swellShare) / tailShare;
            float popSeconds = Mathf.Max(0.12f, period * tailShare);
            float elapsed = tp * popSeconds;

            // 破裂涟漪
            float ringT = Mathf.Clamp(elapsed / 0.24f, 0f, 1f);
            float ringR = bubbleRadius * (1.1f + 2.1f * Smooth(ringT));
            float ringA = (1f - Smooth(ringT)) * intensity * 0.85f;
            if (ringA > 0.015f)
            {
                for (int k = 0; k <= 16; k++)
                {
                    float ang = k * Mathf.Tau / 16f;
                    ringPoints[k] = new Vector2(bx + Mathf.Cos(ang) * ringR, by + Mathf.Sin(ang) * ringR * 0.40f);
                }
                canvas.DrawPolyline(ringPoints, new Color(1f, 0.64f, 0.22f, ringA), 1.4f + 0.9f * size, true);
            }

            // 向上抛起再落回的岩浆飞溅
            for (int k = 0; k < 4; k++)
            {
                int ds = s + k * 37 + 61;
                float delay = 0.035f * Noise(ds + 1);
                float t = elapsed - delay;
                if (t <= 0f) continue;
                float vy = -(64f + 48f * Noise(ds + 2)) * size;
                const float g = 235f;
                float land = -2f * vy / g;
                if (t >= land) continue;
                float vx = (Noise(ds + 3) * 2f - 1f) * (26f + 24f * Noise(ds + 4)) * size + radiusX * 0.05f;
                Vector2 at = new Vector2(bx + vx * t, by + vy * t + 0.5f * g * t * t);
                float fade = (1f - Smooth((t - land * 0.68f) / (land * 0.32f))) * intensity;
                float r = (1.65f + 1.65f * Noise(ds + 5)) * size;
                if (fade <= 0.02f) continue;
                float halfDrop = r * 1.72f;
                canvas.DrawTextureRect(drop, new Rect2(at.X - halfDrop, at.Y - halfDrop, halfDrop * 2f, halfDrop * 2f), false,
                    new Color(1f, 1f, 1f, fade));
            }
        }
    }
}

/// <summary>
/// 龙息火焰喷吐：从嘴部沿指定方向喷出持续火流。
/// 组成：柔边火舌核心（锯齿波浪）+ 体积火团粒子（受浮力/阻力/湍流）+ 亮火星 + 延迟升起的烟。
/// 整体用加色混合，烟与暗部用普通混合层，全部运行时绘制，无外部贴图。
/// </summary>
public partial class DragonbornFireBreath : Node2D
{
    public bool Heavy;
    public float DirectionDeg;
    public float Length = 260f;
    public double EmitTime = 0.42;
    public double TotalTime = 0.9;
    public Func<Vector2?>? FollowMouth;
    public float ParticleSpeedScale = 1f;

    private sealed class Puff
    {
        public Vector2 Pos, Vel;
        public float Age, Life, Radius, Seed, Temp;
    }

    private readonly List<Puff> _puffs = new();
    private readonly List<Puff> _embers = new();
    private readonly List<Puff> _smoke = new();
    private Texture2D _tex = null!;
    private Texture2D _soft = null!;
    private DragonbornFxCanvas _smokeLayer = null!;
    private ColorRect _jet = null!;
    private ShaderMaterial _jetMat = null!;
    private RandomNumberGenerator _rng = new();
    private double _time;
    private float _emitAcc, _emberAcc;

    public override void _Ready()
    {
        _tex = DragonFireUtil.FlameWisp();
        _soft = DragonFireUtil.SoftDot();
        _rng.Seed = (ulong)(GetInstanceId() * 7919UL + 12345UL);
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        // 烟必须用普通混合，否则会继承父节点的加色材质
        _smokeLayer = new DragonbornFxCanvas { ZIndex = -1, Material = DragonFireUtil.MixMaterial() };
        _smokeLayer.OnDraw = DrawSmoke;
        AddChild(_smokeLayer);
        // 程序化火舌喷流：一块带着色器的面片替代原来的 78 个柔边圆点叠层
        _jetMat = DragonFireUtil.NewFireJetMaterial();
        _jetMat.SetShaderParameter("u_heavy", Heavy ? 1f : 0f);
        float halfH = Mathf.Max(64f, Length * 0.285f);
        float reachX = Length + 18f;
        // ColorRect 的着色器 UV 天然是 0..1；把旋转支点放在左中（嘴部）
        _jet = new ColorRect
        {
            Position = new Vector2(0f, -halfH),
            Size = new Vector2(reachX, halfH * 2f),
            PivotOffset = new Vector2(0f, halfH),
            Rotation = Mathf.DegToRad(DirectionDeg),
            Color = Colors.White,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = _jetMat,
            ZIndex = -1,
            Visible = false,
        };
        AddChild(_jet);
    }

    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.05);
        _time += dt;
        UpdateJetShader();

        if (FollowMouth != null && _time < EmitTime + 0.19)
        {
            if (FollowMouth() is { } worldMouth)
            {
                Vector2 offset = ToLocal(worldMouth);
                GlobalPosition = worldMouth;
                // Keep particles that have already left the mouth anchored in the fight.
                foreach (var p in _puffs) p.Pos -= offset;
                foreach (var p in _embers) p.Pos -= offset;
                foreach (var p in _smoke) p.Pos -= offset;
            }
            else
            {
                EmitTime = Math.Min(EmitTime, _time);
                FollowMouth = null;
            }
        }

        if (_time < EmitTime)
        {
            EmitPuffs(dt);
            EmitEmbers(dt);
        }

        float buoy = Heavy ? 95f : 75f;
        float drag = Heavy ? 0.55f : 0.72f;
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            var p = _puffs[i];
            p.Age += dt;
            if (p.Age >= p.Life)
            {
                if (p.Seed > 0.3f) SpawnSmoke(p);
                _puffs.RemoveAt(i);
                continue;
            }
            float t = p.Age / p.Life;
            p.Vel *= 1f - drag * dt;
            p.Vel.Y -= buoy * dt * (0.3f + t);
            float wob = Mathf.Sin((float)_time * 8.5f + p.Seed * 31f) * 150f
                      + Mathf.Cos((float)_time * 14f + p.Seed * 17f) * 100f;
            p.Vel.Y += wob * dt * (0.3f + t * 1.1f);
            p.Vel.X += Mathf.Sin((float)_time * 6.5f + p.Seed * 23f) * 70f * dt
                      + Mathf.Sin((float)_time * 5.2f + p.Seed * 47f) * 45f * dt + 16f * dt;
            p.Pos += p.Vel * dt;
        }

        for (int i = _embers.Count - 1; i >= 0; i--)
        {
            var e = _embers[i];
            e.Age += dt;
            if (e.Age >= e.Life)
            {
                _embers.RemoveAt(i);
                continue;
            }
            e.Vel *= 1f - 0.85f * dt;
            e.Vel.Y -= buoy * 0.55f * dt;
            e.Vel.X += Mathf.Sin((float)_time * 9f + e.Seed * 41f) * 120f * dt;
            e.Vel.Y += Mathf.Cos((float)_time * 13f + e.Seed * 29f) * 110f * dt;
            e.Pos += e.Vel * dt;
        }

        for (int i = _smoke.Count - 1; i >= 0; i--)
        {
            var s = _smoke[i];
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                _smoke.RemoveAt(i);
                continue;
            }
            s.Vel *= 1f - 0.9f * dt;
            s.Vel.Y -= 34f * dt;
            s.Pos += s.Vel * dt;
        }

        QueueRedraw();
        _smokeLayer.QueueRedraw();

        if (_time > EmitTime + 0.05 && _puffs.Count == 0 && _embers.Count == 0 && _smoke.Count == 0)
            QueueFree();
        else if (_time > TotalTime + 1.4)
            QueueFree();
    }

    private void UpdateJetShader()
    {
        if (_jet == null || _jetMat == null) return;
        float grow = Mathf.Clamp((float)_time / 0.075f, 0f, 1f);
        float fade = 1f - Mathf.Clamp(((float)_time - (float)EmitTime) / 0.18f, 0f, 1f);
        bool visible = grow > 0.01f && fade > 0.01f;
        _jet.Visible = visible;
        if (!visible) return;
        float reach = grow * (Heavy ? 0.79f : 0.74f) * (0.94f + 0.06f * Mathf.Sin((float)_time * 31f));
        _jetMat.SetShaderParameter("u_time", (float)_time);
        _jetMat.SetShaderParameter("u_progress", reach);
        _jetMat.SetShaderParameter("u_fade", fade);
    }

    private void EmitPuffs(float dt)
    {
        _emitAcc += dt * (Heavy ? 185f : 125f);
        int guard = 0;
        while (_emitAcc >= 1f && guard++ < 40)
        {
            _emitAcc -= 1f;
            _puffs.Add(NewPuff());
        }
    }

    private Puff NewPuff()
    {
        float baseAng = Mathf.DegToRad(DirectionDeg);
        float spread = Mathf.DegToRad(Heavy ? 12f : 8f);
        float rAng = _rng.Randf() * 2f - 1f;
        float ang = baseAng + rAng * spread;
        float sp = _rng.RandfRange(Heavy ? 300f : 220f, Heavy ? 720f : 520f);
        var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        // 中心线火色更黄亮，外缘偏红，避免整条火流颜色单一
        float temp = 0.02f + 0.16f * Mathf.Abs(rAng) + _rng.RandfRange(-0.05f, 0.05f);
        return new Puff
        {
            Pos = dir * _rng.RandfRange(4f, 18f) + new Vector2(0f, _rng.RandfRange(-6f, 6f)),
            Vel = dir * (sp * ParticleSpeedScale),
            Life = _rng.RandfRange(Heavy ? 0.50f : 0.40f, Heavy ? 0.86f : 0.68f),
            Radius = _rng.RandfRange(Heavy ? 10f : 7f, Heavy ? 20f : 14f),
            Seed = _rng.Randf(),
            Temp = temp
        };
    }

    private void EmitEmbers(float dt)
    {
        _emberAcc += dt * (Heavy ? 6f : 4f);
        int guard = 0;
        while (_emberAcc >= 1f && guard++ < 10)
        {
            _emberAcc -= 1f;
            float ang = Mathf.DegToRad(DirectionDeg + (_rng.Randf() * 2f - 1f) * (Heavy ? 24f : 16f));
            float sp = _rng.RandfRange(Heavy ? 200f : 160f, Heavy ? 720f : 540f);
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            _embers.Add(new Puff
            {
                Pos = dir * _rng.RandfRange(4f, 26f) + new Vector2(0f, _rng.RandfRange(-8f, 8f)),
                Vel = dir * (sp * ParticleSpeedScale),
                Life = _rng.RandfRange(0.45f, 1.15f),
                Radius = _rng.RandfRange(1.4f, 3.4f),
                Seed = _rng.Randf()
            });
        }
    }

    private void SpawnSmoke(Puff p)
    {
        _smoke.Add(new Puff
        {
            Pos = p.Pos,
            Vel = p.Vel * 0.28f + new Vector2(_rng.RandfRange(-18f, 18f), _rng.RandfRange(-42f, -16f)),
            Life = _rng.RandfRange(0.55f, 1.05f),
            Radius = p.Radius * _rng.RandfRange(1.25f, 1.85f),
            Seed = p.Seed
        });
    }

    public override void _Draw()
    {
        float t = (float)_time;
        float emitFade = 1f - Mathf.Clamp((t - (float)EmitTime) / 0.16f, 0f, 1f);
        float grow = Mathf.Clamp(t / 0.07f, 0f, 1f);
        float dirRad = Mathf.DegToRad(DirectionDeg);
        var fwd = new Vector2(Mathf.Cos(dirRad), Mathf.Sin(dirRad));
        var perp = new Vector2(-fwd.Y, fwd.X);

        // 1) 嘴部热光（喷射时最亮）
        float mouthGlow = emitFade * (0.55f + 0.2f * Mathf.Sin(t * 34f) + 0.1f * Mathf.Sin(t * 23.7f));
        if (mouthGlow > 0.02f)
        {
            float mr = (Heavy ? 34f : 25f) * (0.85f + 0.15f * Mathf.Sin(t * 27f));
            DrawTextureRect(_soft, new Rect2(-mr, -mr, mr * 2f, mr * 2f), false,
                new Color(1f, 0.74f, 0.32f, 0.30f * mouthGlow));
            float cr = mr * 0.45f;
            DrawTextureRect(_soft, new Rect2(-cr, -cr, cr * 2f, cr * 2f), false,
                new Color(1f, 0.95f, 0.74f, 0.44f * mouthGlow));
        }

        // 2) 火舌主干由带着色器的 _jet 面片绘制（见 _Ready / UpdateJetShader）。

        // 3) 体积火团粒子
        for (int i = 0; i < _puffs.Count; i++)
        {
            var p = _puffs[i];
            float u = p.Age / p.Life;
            float r = p.Radius * (0.64f + 1.88f * Mathf.Pow(u, 0.6f));
            float a = Mathf.Clamp(u / 0.05f, 0f, 1f) * Mathf.Pow(1f - u, 0.85f) * (Heavy ? 0.58f : 0.52f);
            if (a <= 0.005f) continue;
            var col = DragonFireUtil.Ramp(u * 0.78f + p.Temp, a);
            DrawTextureRect(_tex, new Rect2(p.Pos.X - r, p.Pos.Y - r, r * 2f, r * 2f), false, col);
        }

        // 4) 火星（带短拖尾）
        for (int i = 0; i < _embers.Count; i++)
        {
            var e = _embers[i];
            float u = e.Age / e.Life;
            float flick = 0.72f + 0.28f * Mathf.Sin(e.Age * 43f + e.Seed * 37f);
            float a = Mathf.Pow(1f - u, 1.1f) * flick;
            if (a <= 0.01f) continue;
            float r = e.Radius * (0.75f + 0.35f * Mathf.Sin(e.Age * 31f + e.Seed * 11f));
            var col = new Color(1f, 0.84f, 0.42f, Mathf.Clamp(a, 0f, 1f));
            Vector2 tail = e.Pos - e.Vel * 0.010f;
            DrawTextureRect(_soft, new Rect2(tail.X - r * 0.8f, tail.Y - r * 0.8f, r * 1.6f, r * 1.6f), false,
                new Color(col.R, col.G * 0.7f, col.B * 0.45f, col.A * 0.28f));
            DrawTextureRect(_soft, new Rect2(e.Pos.X - r, e.Pos.Y - r, r * 2f, r * 2f), false, col);
            float cr = r * 0.45f;
            DrawTextureRect(_soft, new Rect2(e.Pos.X - cr, e.Pos.Y - cr, cr * 2f, cr * 2f), false,
                new Color(1f, 0.97f, 0.8f, col.A * 0.85f));
        }
    }

    private void DrawSmoke()
    {
        for (int i = 0; i < _smoke.Count; i++)
        {
            var s = _smoke[i];
            float u = s.Age / s.Life;
            float r = s.Radius * (0.75f + 1.0f * u);
            float a = Mathf.Clamp(u / 0.18f, 0f, 1f) * Mathf.Pow(1f - u, 1.4f) * 0.22f;
            if (a <= 0.004f) continue;
            var col = new Color(0.24f, 0.14f, 0.11f).Lerp(new Color(0.4f, 0.34f, 0.32f), u);
            col.A = a;
            _smokeLayer.DrawSoft(_soft, s.Pos, r, r, col);
        }
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================
    // 直接继承 Node2D：不写这份绑定，引擎不会回调虚方法（_Ready/_Process/_Draw 等），节点会“逻辑在跑但画面全空”。

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Ready = "_Ready";
        public new static readonly StringName _Process = "_Process";
        public new static readonly StringName _Draw = "_Draw";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(3);
        list.Add(new MethodInfo(MethodName._Ready,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        list.Add(new MethodInfo(MethodName._Process,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, new List<PropertyInfo>
            {
                new PropertyInfo(Variant.Type.Float, "delta", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
            }, null));
        list.Add(new MethodInfo(MethodName._Draw,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Ready && args.Count == 0) { _Ready(); ret = default; return true; }
        if (method == MethodName._Process && args.Count == 1) { _Process(VariantUtils.ConvertTo<double>(in args[0])); ret = default; return true; }
        if (method == MethodName._Draw && args.Count == 0) { _Draw(); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Ready) return true;
        if (method == MethodName._Process) return true;
        if (method == MethodName._Draw) return true;
        return base.HasGodotClassMethod(in method);
    }
}

/// <summary>
/// 地面燃烧区：龙息落地后持续燃烧的火焰带。
/// 柔边橘红底光（跳动）+ 上升火团 + 弹跳火星 + 地面焦痕（普通混合）。
/// </summary>
public partial class DragonbornGroundFire : Node2D
{
    public float RadiusX = 105f;
    public float Duration = 1.5f;

    private sealed class Puff
    {
        public Vector2 Pos, Vel;
        public float Age, Life, Radius, Seed, Temp;
    }

    private readonly List<Puff> _flames = new();
    private readonly List<Puff> _embers = new();
    private Texture2D _tex = null!;
    private Texture2D _soft = null!;
    private Texture2D _tongue = null!;
    private DragonbornFxCanvas _darkLayer = null!;
    private ColorRect _pool = null!;
    private ShaderMaterial _poolMat = null!;
    private RandomNumberGenerator _rng = new();
    private double _time;
    private float _emitAcc, _emberAcc;

    public override void _Ready()
    {
        _tex = DragonFireUtil.FlameWisp();
        _soft = DragonFireUtil.SoftDot();
        _tongue = DragonFireUtil.FlameTongue();
        _rng.Seed = (ulong)(GetInstanceId() * 6151UL + 777UL);
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        // 焦痕必须用普通混合，否则会被父节点的加色材质吃掉明暗
        _darkLayer = new DragonbornFxCanvas { ZIndex = -2, Material = DragonFireUtil.MixMaterial() };
        _darkLayer.OnDraw = DrawDark;
        AddChild(_darkLayer);
        // 流动熔岩池着色器（替代原先两层扁椭圆柔光）
        _poolMat = DragonFireUtil.NewLavaPoolMaterial();
        float pw = RadiusX * 2.95f;
        float ph = Mathf.Max(96f, RadiusX * 1.24f);
        _pool = new ColorRect
        {
            Position = new Vector2(-pw * 0.5f, -ph * 0.5f - 4f),
            Size = new Vector2(pw, ph),
            Color = Colors.White,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = _poolMat,
            ZIndex = -1,
        };
        AddChild(_pool);
        Modulate = new Color(1f, 1f, 1f, 0f);
        var tw = CreateTween();
        tw.TweenProperty(this, "modulate:a", 1f, 0.14).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(Math.Max(0.05, Duration - 0.5));
        tw.TweenProperty(this, "modulate:a", 0f, 0.36).SetEase(Tween.EaseType.In);
    }

    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.05);
        _time += dt;
        if (_poolMat != null)
        {
            _poolMat.SetShaderParameter("u_time", (float)_time);
            _poolMat.SetShaderParameter("u_open", Mathf.Clamp((float)_time / 0.14f, 0f, 1f));
            _poolMat.SetShaderParameter("u_intensity", 0.88f + 0.12f * Mathf.Sin((float)_time * 13f) * Mathf.Sin((float)_time * 7.3f + 0.6f));
        }
        bool emitting = _time < Duration - 0.32;

        if (emitting)
        {
            _emitAcc += dt * 105f;
            int guard = 0;
            while (_emitAcc >= 1f && guard++ < 20)
            {
                _emitAcc -= 1f;
                float x = _rng.RandfRange(-1f, 1f) * RadiusX * 0.82f;
                float edge = 1f - Mathf.Abs(x) / Mathf.Max(1f, RadiusX);
                _flames.Add(new Puff
                {
                    Pos = new Vector2(x, -2f),
                    Vel = new Vector2(_rng.RandfRange(-22f, 22f), -_rng.RandfRange(50f, 120f) * (0.65f + 0.55f * edge)),
                    Life = _rng.RandfRange(0.34f, 0.68f),
                    Radius = _rng.RandfRange(9f, 17f) * (0.75f + 0.4f * edge),
                    Seed = _rng.Randf()
                });
            }
            _emberAcc += dt * 9f;
            guard = 0;
            while (_emberAcc >= 1f && guard++ < 5)
            {
                _emberAcc -= 1f;
                _embers.Add(new Puff
                {
                    Pos = new Vector2(_rng.RandfRange(-1f, 1f) * RadiusX * 0.8f, -4f),
                    Vel = new Vector2(_rng.RandfRange(-40f, 40f), -_rng.RandfRange(90f, 210f)),
                    Life = _rng.RandfRange(0.45f, 0.95f),
                    Radius = _rng.RandfRange(2f, 3.8f),
                    Seed = _rng.Randf()
                });
            }
        }

        for (int i = _flames.Count - 1; i >= 0; i--)
        {
            var p = _flames[i];
            p.Age += dt;
            if (p.Age >= p.Life) { _flames.RemoveAt(i); continue; }
            float u = p.Age / p.Life;
            p.Vel *= 1f - 1.3f * dt;
            p.Vel.Y -= 70f * dt * (0.4f + u);
            p.Vel.X += Mathf.Sin((float)_time * 10f + p.Seed * 27f) * 130f * dt * (0.4f + u);
            p.Pos += p.Vel * dt;
        }
        for (int i = _embers.Count - 1; i >= 0; i--)
        {
            var e = _embers[i];
            e.Age += dt;
            if (e.Age >= e.Life) { _embers.RemoveAt(i); continue; }
            e.Vel *= 1f - 0.6f * dt;
            e.Vel.Y += 190f * dt;
            e.Vel.X += Mathf.Sin((float)_time * 9f + e.Seed * 33f) * 90f * dt;
            e.Pos += e.Vel * dt;
        }

        QueueRedraw();
        _darkLayer.QueueRedraw();
        if (_time > Duration && _flames.Count == 0 && _embers.Count == 0)
            QueueFree();
        else if (_time > Duration + 1.2)
            QueueFree();
    }

    public override void _Draw()
    {
        float t = (float)_time;
        float flick = 0.72f + 0.18f * Mathf.Sin(t * 21f) + 0.1f * Mathf.Sin(t * 37f + 1.3f);

        // 沿地面排列的程序化火舌（带轻微倾斜摇摆，外焰 + 内焰两层）
        int tongues = 7;
        for (int i = 0; i < tongues; i++)
        {
            float ax = Mathf.Abs((i / (float)(tongues - 1) - 0.5f) * 2f);
            float fx = (i / (float)(tongues - 1) - 0.5f) * 2f * RadiusX * 0.74f;
            float seed = i * 1.73f;
            float edge = 1f - ax;
            float h = (54f + 20f * edge) + 18f * Mathf.Sin(t * (8.5f + i * 1.4f) + seed) + 9f * Mathf.Sin(t * 16f + seed * 2f);
            float w = h * 0.62f;
            float lean = Mathf.Sin(t * 6.5f + seed * 2.3f) * 0.18f + (fx / Mathf.Max(1f, RadiusX)) * 0.10f;
            float sway = Mathf.Sin(t * 7f + seed * 3f) * 4f;
            DrawSetTransform(new Vector2(fx + sway, 1f), lean, Vector2.One);
            DrawTextureRect(_tongue, new Rect2(-w * 0.5f, -h, w, h), false,
                new Color(1f, 0.60f, 0.20f, (0.62f + 0.16f * edge) * flick));
            float h2 = h * 0.78f, w2 = w * 0.66f;
            DrawTextureRect(_tongue, new Rect2(-w2 * 0.5f, -h2 + 2f, w2, h2), false,
                new Color(1f, 0.92f, 0.58f, (0.52f + 0.14f * edge) * flick));
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // 上升火焰团（程序化撕裂火团贴图）
        for (int i = 0; i < _flames.Count; i++)
        {
            var p = _flames[i];
            float u = p.Age / p.Life;
            float r = p.Radius * (0.62f + 1.68f * Mathf.Pow(u, 0.6f));
            float a = Mathf.Clamp(u / 0.08f, 0f, 1f) * Mathf.Pow(1f - u, 1.35f) * 0.58f;
            if (a <= 0.005f) continue;
            var col = DragonFireUtil.Ramp(0.16f + u * 0.78f, a);
            DrawTextureRect(_tex, new Rect2(p.Pos.X - r, p.Pos.Y - r, r * 2f, r * 2f), false, col);
        }

        // 沸腾鼓泡与岩浆飞溅（与掠空岩浆坑共用同一套绘制）
        float boil = Mathf.Clamp((float)_time / 0.12f, 0f, 1f) * Mathf.Clamp((Duration - (float)_time) / 0.6f, 0f, 1f);
        DragonLavaPitFx.DrawBoil(this, new Vector2(0f, -4f), RadiusX, t, boil, (int)(GetInstanceId() & 0x3FF));

        // 火星（亮芯 + 短拖尾）
        for (int i = 0; i < _embers.Count; i++)
        {
            var e = _embers[i];
            float u = e.Age / e.Life;
            float a = Mathf.Pow(1f - u, 1.1f) * (0.7f + 0.3f * Mathf.Sin(e.Age * 40f + e.Seed * 19f));
            if (a <= 0.01f) continue;
            float r = e.Radius;
            Vector2 tail = e.Pos - e.Vel * 0.012f;
            DrawTextureRect(_soft, new Rect2(tail.X - r * 0.75f, tail.Y - r * 0.75f, r * 1.5f, r * 1.5f), false,
                new Color(1f, 0.36f, 0.08f, 0.30f * Mathf.Clamp(a, 0f, 1f)));
            DrawTextureRect(_soft, new Rect2(e.Pos.X - r, e.Pos.Y - r, r * 2f, r * 2f), false,
                new Color(1f, 0.78f, 0.34f, Mathf.Clamp(a, 0f, 1f)));
            float cr = r * 0.45f;
            DrawTextureRect(_soft, new Rect2(e.Pos.X - cr, e.Pos.Y - cr, cr * 2f, cr * 2f), false,
                new Color(1f, 0.96f, 0.78f, Mathf.Clamp(a, 0f, 1f) * 0.9f));
        }
    }

    private void DrawDark()
    {
        // 焦痕：扁椭圆深色印记，随燃烧时间淡出
        float fade = 1f - Mathf.Clamp((float)_time / Mathf.Max(0.2f, Duration), 0f, 1f);
        float a = 0.34f * (0.35f + 0.65f * fade);
        _darkLayer.DrawSoft(_soft, new Vector2(0f, 0f), RadiusX * 0.95f, 17f, new Color(0.09f, 0.04f, 0.03f, a));
        _darkLayer.DrawSoft(_soft, new Vector2(0f, 0f), RadiusX * 0.62f, 10f, new Color(0.03f, 0.01f, 0.01f, a * 0.9f));
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================
    // 直接继承 Node2D：不写这份绑定，引擎不会回调虚方法（_Ready/_Process/_Draw 等），节点会“逻辑在跑但画面全空”。

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Ready = "_Ready";
        public new static readonly StringName _Process = "_Process";
        public new static readonly StringName _Draw = "_Draw";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(3);
        list.Add(new MethodInfo(MethodName._Ready,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        list.Add(new MethodInfo(MethodName._Process,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, new List<PropertyInfo>
            {
                new PropertyInfo(Variant.Type.Float, "delta", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
            }, null));
        list.Add(new MethodInfo(MethodName._Draw,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Ready && args.Count == 0) { _Ready(); ret = default; return true; }
        if (method == MethodName._Process && args.Count == 1) { _Process(VariantUtils.ConvertTo<double>(in args[0])); ret = default; return true; }
        if (method == MethodName._Draw && args.Count == 0) { _Draw(); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Ready) return true;
        if (method == MethodName._Process) return true;
        if (method == MethodName._Draw) return true;
        return base.HasGodotClassMethod(in method);
    }
}

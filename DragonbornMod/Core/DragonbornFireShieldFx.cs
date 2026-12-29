using System;
using Godot;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔格挡用火焰/熔岩盾：替换原版蓝盾视觉，盾面熔纹/龙鳞刻线/边缘火焰由着色器绘制，
/// 外加火舌、火星、阶段0弧形火爪与阶段2熔岩滴，全部运行时生成，无额外贴图资源。
/// </summary>
internal static class DragonbornFireShieldFx
{
    private const string ShieldShaderCode = """
        shader_type canvas_item;
        render_mode blend_mix, unshaded;

        uniform float u_time = 0.0;
        uniform float u_stage = 0.0;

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

        float shield_sdf(vec2 p) {
            float top = -0.88 + 0.055 * p.x * p.x;
            float bottom = 0.90;
            float taper = smoothstep(-0.10, bottom, p.y);
            float halfw = mix(0.78, 0.03, pow(taper, 1.55));
            float dx = abs(p.x) - halfw;
            float dy = max(top - p.y, p.y - bottom);
            return max(dx, dy);
        }

        void fragment() {
            vec2 p = vec2((UV.x - 0.5) * 2.0, (UV.y - 0.5) * 2.0);
            float stage = clamp(u_stage, 0.0, 2.0);
            float heavy = stage * 0.5;
            float d = shield_sdf(p);
            float inside = 1.0 - smoothstep(-0.025, 0.020, d);
            float edge_band = smoothstep(-0.17, -0.03, d) * inside;
            float rim = 1.0 - smoothstep(0.0, 0.042, abs(d + 0.018));

            float ang = atan(p.y * 1.1, p.x + 0.0001);
            float flick = fbm(vec2(ang * 2.4 + 4.2, u_time * 1.8 + p.y * 1.4));
            float halo = (1.0 - smoothstep(0.0, 0.20 + 0.06 * heavy, d - (flick - 0.5) * 0.22)) * (1.0 - inside);

            vec2 q = p * (2.8 + 0.35 * heavy);
            q.y += u_time * 0.30;
            float w = fbm(q * 1.25 + vec2(0.0, u_time * 0.55));
            float n1 = fbm(q * 1.75 + vec2(w * 1.2, -u_time * 0.22));
            float n2 = fbm(q * 3.15 + vec2(-u_time * 0.24, w * 1.6));
            float crack = abs(n1 - 0.5) * 2.0;
            float vein = 1.0 - smoothstep(0.034, 0.24, crack - heavy * 0.02);
            float hot = smoothstep(0.44, 0.82, n2);

            // 盾面细龙鳞刻线：错位半格的鱼鳞弧
            vec2 sp = vec2(p.x * 6.0 + mod(floor((p.y + 1.0) * 4.4), 2.0) * 0.5, (p.y + 1.0) * 4.4);
            vec2 sc = fract(sp) - vec2(0.5, 0.20);
            float scaleArc = 1.0 - smoothstep(0.015, 0.075, abs(length(sc * vec2(1.15, 1.0)) - 0.40));
            scaleArc *= inside;

            vec3 crust = mix(vec3(0.20, 0.022, 0.010), vec3(0.35, 0.038, 0.012), 0.5 + 0.5 * n2);
            vec3 lava = mix(vec3(1.0, 0.22, 0.025), vec3(1.0, 0.58, 0.13),
                clamp(vein * 0.72 + hot * 0.35 + heavy * 0.08, 0.0, 1.0));
            lava = mix(lava, vec3(1.0, 0.90, 0.55),
                smoothstep(0.62, 0.98, vein * (0.65 + 0.35 * hot) + hot * 0.25));
            float molten = clamp(vein * (0.55 + 0.45 * hot) + hot * 0.26, 0.0, 1.0);
            vec3 body = mix(crust, lava, molten);

            vec3 rim_col = mix(vec3(1.0, 0.47, 0.10), vec3(1.0, 0.88, 0.52), 0.55 + 0.45 * flick);
            vec3 halo_col = mix(vec3(0.95, 0.17, 0.025), vec3(1.0, 0.46, 0.08), flick);

            vec3 col = body;
            col = mix(col, rim_col * 1.05, clamp(rim * 0.92 + edge_band * 0.35, 0.0, 1.0));
            col += vec3(1.0, 0.50, 0.12) * scaleArc * (0.20 + 0.10 * heavy);

            float pulse = 0.86 + 0.14 * sin(u_time * 10.0 + n1 * 4.0);
            float bodyA = inside * (0.52 + 0.25 * molten + 0.10 * heavy) * pulse;
            bodyA = max(bodyA, rim * 0.96);

            vec3 out_col = mix(halo_col * 1.08, col, inside);
            float outA = max(bodyA, halo * (0.46 + 0.16 * heavy) * (0.7 + 0.3 * flick));
            COLOR = vec4(out_col * (1.0 + 0.18 * molten), clamp(outA, 0.0, 1.0));
        }
        """;

    private static Shader? _shieldShader;
    private static CanvasItemMaterial? _addMaterial;

    internal static void Play(Node2D host, Vector2 center, int stage)
    {
        if (host == null || !GodotObject.IsInstanceValid(host)) return;
        stage = Mathf.Clamp(stage, 0, 2);
        float height = stage >= 2 ? 292f : (stage == 1 ? 262f : 238f);
        float width = height * 0.80f;
        float duration = stage >= 2 ? 1.16f : (stage == 1 ? 0.92f : 0.82f);

        var fx = new Node2D
        {
            Name = "DragonbornFireShield",
            Position = center,
            ZIndex = 65,
            Scale = new Vector2(0.78f, 0.78f),
        };
        host.AddChild(fx);

        var mat = new ShaderMaterial
        {
            Shader = _shieldShader ??= new Shader { Code = ShieldShaderCode }
        };
        mat.SetShaderParameter("u_stage", (float)stage);
        mat.SetShaderParameter("u_time", 0f);
        fx.AddChild(new ColorRect
        {
            Position = new Vector2(-width * 0.5f, -height * 0.5f),
            Size = new Vector2(width, height),
            Color = Colors.White,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = mat,
        });

        _addMaterial ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        float age = 0f;
        DragonbornFxCanvas? canvas = null;
        canvas = new DragonbornFxCanvas
        {
            Name = "DragonbornFireShieldOverlay",
            Material = _addMaterial,
            OnDraw = () => DrawOverlay(canvas!, stage, age, duration, width, height),
        };
        fx.AddChild(canvas);

        var tw = fx.CreateTween().SetParallel(true);
        tw.TweenProperty(fx, "scale", Vector2.One, 0.14)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tw.TweenProperty(fx, "modulate:a", 0f, 0.24)
            .SetDelay(Math.Max(0.05f, duration - 0.24f));
        tw.TweenMethod(Callable.From<float>(t =>
        {
            age = t;
            mat.SetShaderParameter("u_time", t);
            canvas.QueueRedraw();
        }), 0f, duration, duration);
        tw.Chain().TweenCallback(Callable.From(() => fx.QueueFree()));
    }

    private static void DrawOverlay(DragonbornFxCanvas canvas, int stage, float age, float duration, float w, float h)
    {
        float intro = Mathf.Clamp(age / 0.10f, 0f, 1f);
        float outro = Mathf.Clamp((duration - age) / 0.24f, 0f, 1f);
        float life = intro * outro;
        if (life <= 0.004f) return;
        float animAge = age;
        Texture2D soft = DragonFireUtil.SoftDot();

        // 包住整面大盾的几何法阵圆环：亮金主线 + 内细圈 + 旋转分段弧光 + 刻度线。
        DrawMagicCircle(canvas, soft, stage, age, w, h, life);

        // 阶段1/2：盾周缓慢旋转的余烬点环（不是连续黄圈，避免盖住盾面）
        if (stage >= 1)
        {
            int count = stage >= 2 ? 30 : 20;
            float spin = animAge * (stage >= 2 ? 2.0f : 1.35f);
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.Tau / count + spin;
                float x = Mathf.Cos(a) * w * 0.54f;
                float y = Mathf.Sin(a) * h * 0.49f;
                float twinkle = 0.35f + 0.65f * Mathf.Max(0f, Mathf.Sin(animAge * 9f + i * 1.7f));
                float size = 1.1f + 1.8f * twinkle + stage * 0.35f;
                Color c = i % 3 == 0
                    ? new Color(1f, 0.82f, 0.40f, (0.45f + 0.25f * stage) * twinkle * life)
                    : new Color(1f, 0.36f, 0.06f, (0.40f + 0.18f * stage) * twinkle * life);
                canvas.DrawSoft(soft, new Vector2(x, y), size * 1.5f, size * 1.5f, c);
            }
        }

        // 沿盾牌上沿/两侧升起的火舌
        int flames = stage == 0 ? 4 : (stage == 1 ? 6 : 8);
        Texture2D tongue = DragonFireUtil.FlameTongue();
        for (int i = 0; i < flames; i++)
        {
            float spread = (i - (flames - 1) * 0.5f) / Mathf.Max(1f, flames - 1f);
            float fx = spread * w * 0.68f + Mathf.Sin(animAge * 6.5f + i * 1.9f) * 4.5f;
            float shoulder = Mathf.Abs(spread);
            float baseY = -h * 0.37f + shoulder * h * 0.17f;
            float flick = 0.5f + 0.5f * Mathf.Sin(animAge * 13f + i * 2.3f);
            float fh = (stage == 0 ? 28f : (stage == 1 ? 36f : 46f)) * (0.72f + 0.48f * flick) * life;
            float fw = fh * 0.42f;
            Color c = DragonFireUtil.Ramp(0.14f + 0.26f * (1f - flick), (0.58f + 0.30f * flick) * life);
            canvas.DrawTextureRect(tongue, new Rect2(fx - fw * 0.5f, baseY - fh * 0.92f, fw, fh), false, c);
            canvas.DrawSoft(soft, new Vector2(fx, baseY - fh * 0.28f), fw * 0.85f, fh * 0.50f,
                new Color(1f, 0.36f, 0.05f, 0.18f * life));
        }

        // 上升火星：三阶段数量/上升幅度逐步增加
        int sparks = stage == 0 ? 14 : (stage == 1 ? 22 : 32);
        for (int i = 0; i < sparks; i++)
        {
            int s = i * 53 + stage * 97 + 11;
            float seedA = Noise(s + 1);
            float phase = Fract(seedA + animAge * (0.62f + 0.55f * Noise(s + 2)));
            float a = -Mathf.Pi * (0.06f + 0.88f * Noise(s + 3));
            Vector2 start = new(Mathf.Cos(a) * w * 0.44f, Mathf.Sin(a) * h * 0.34f - h * 0.02f);
            float rise = phase * (h * (0.28f + 0.18f * stage * 0.5f) + Noise(s + 4) * h * 0.14f);
            float drift = Mathf.Sin(phase * 4.4f + Noise(s + 5) * 6.28f) * 11f;
            Vector2 pos = start + new Vector2(drift, -rise);
            float alpha = (1f - Mathf.Pow(phase, 1.65f)) * 0.88f * life;
            Color c = DragonFireUtil.Ramp(0.10f + phase * 0.62f, alpha);
            float size = (2.0f + stage * 0.65f + Noise(s + 6) * 2.5f) * (1f - phase * 0.55f);
            canvas.DrawSoft(soft, pos, size * 1.35f, size * 2.1f, c);
        }

        // 阶段0：格挡瞬间三道弧形火焰爪痕
        if (stage == 0 && age < 0.58f)
            DrawClawArcs(canvas, w, h, age);

        // 阶段2：盾底熔岩滴落
        if (stage >= 2)
            DrawLavaDrips(canvas, soft, w, h, age, duration, life);
    }

    private static void DrawMagicCircle(DragonbornFxCanvas canvas, Texture2D soft, int stage, float age, float w, float h, float life)
    {
        if (life <= 0.004f) return;
        // 盾体实际占据约 0.78w × 0.89h，取其外接圆再加少量余量，确保整面盾被圆环包住。
        float radius = Mathf.Sqrt((w * 0.39f) * (w * 0.39f) + (h * 0.445f) * (h * 0.445f)) + 16f;
        float lineW = stage >= 2 ? 4.2f : (stage == 1 ? 3.6f : 3.2f);
        Color glow = new Color(1f, 0.36f, 0.05f, 0.20f * life);
        Color main = new Color(1f, 0.82f, 0.36f, 0.95f * life);
        Color thin = new Color(1f, 0.58f, 0.16f, 0.72f * life);
        Color arc = new Color(1f, 0.88f, 0.46f, 0.95f * life);

        // 外发光 + 亮金主圆环 + 内层细圆
        DrawCircleLine(canvas, Vector2.Zero, radius, 0f, Mathf.Tau, 72, glow, lineW * 4.2f);
        DrawCircleLine(canvas, Vector2.Zero, radius, 0f, Mathf.Tau, 72, main, lineW);
        DrawCircleLine(canvas, Vector2.Zero, radius * 0.88f, 0f, Mathf.Tau, 64, thin, 1.5f);

        // 24 等距刻度线（每 4 条为主刻度），缓慢反向旋转
        float tickSpin = -age * 0.35f;
        const int Ticks = 24;
        for (int i = 0; i < Ticks; i++)
        {
            float a = tickSpin + i * Mathf.Tau / Ticks;
            bool major = i % 4 == 0;
            float ri = radius * (major ? 0.88f : 0.915f);
            float ro = radius * (major ? 1.00f : 0.965f);
            Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
            canvas.DrawLine(dir * ri, dir * ro, major ? main : thin, major ? 2.4f : 1.5f, true);
            if (major)
                canvas.DrawSoft(soft, dir * radius, 5.2f, 5.2f, new Color(1f, 0.76f, 0.30f, 0.78f * life));
        }

        // 外圈 4 段粗弧光顺时针旋转，形成显眼的几何法阵线条
        float spin = age * 0.90f;
        for (int i = 0; i < 4; i++)
        {
            float start = spin + i * Mathf.Tau / 4f;
            float end = start + 0.72f;
            DrawCircleLine(canvas, Vector2.Zero, radius * 1.06f, start, end, 14,
                new Color(1f, 0.38f, 0.05f, 0.22f * life), lineW * 3.2f);
            DrawCircleLine(canvas, Vector2.Zero, radius * 1.06f, start, end, 14, arc, lineW * 0.95f);
        }
    }

    private static void DrawCircleLine(DragonbornFxCanvas canvas, Vector2 center, float radius,
        float start, float end, int segments, Color color, float width)
    {
        var pts = new Vector2[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.Lerp(start, end, i / (float)segments);
            pts[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        canvas.DrawPolyline(pts, color, width, true);
    }

    private static void DrawClawArcs(DragonbornFxCanvas canvas, float w, float h, float age)
    {
        float grow = Smooth(age / 0.20f);
        float fade = 1f - Smooth((age - 0.30f) / 0.26f);
        if (grow <= 0.01f || fade <= 0.01f) return;
        const int Segments = 14;
        var pts = new Vector2[Segments + 1];
        for (int i = 0; i < 3; i++)
        {
            float yOff = (i - 1f) * h * 0.125f;
            Vector2 p0 = new(-w * 0.28f, -h * 0.06f + yOff * 0.78f);
            Vector2 ctrl = new(0f, -h * 0.015f + yOff * 0.94f);
            Vector2 p1 = new(w * 0.30f, -h * 0.13f + yOff * 0.78f);
            int n = Mathf.Max(1, Mathf.FloorToInt(Segments * grow));
            for (int k = 0; k <= n; k++)
            {
                float t = grow * k / Segments;
                pts[k] = p0.Lerp(ctrl, t).Lerp(ctrl.Lerp(p1, t), t);
            }
            Color glow = i == 1
                ? new Color(1f, 0.72f, 0.28f, 0.32f * fade)
                : new Color(1f, 0.25f, 0.04f, 0.34f * fade);
            Color core = i == 1
                ? new Color(1f, 0.95f, 0.70f, 0.95f * fade)
                : new Color(1f, 0.46f, 0.10f, 0.88f * fade);
            var draw = new Vector2[n + 1];
            Array.Copy(pts, draw, n + 1);
            canvas.DrawPolyline(draw, glow, i == 1 ? 11f : 9f, true);
            canvas.DrawPolyline(draw, core, i == 1 ? 4.2f : 3.4f, true);
        }
    }

    private static void DrawLavaDrips(DragonbornFxCanvas canvas, Texture2D soft, float w, float h,
        float age, float duration, float life)
    {
        float fall = Mathf.Clamp((age - 0.08f) / Mathf.Max(0.25f, duration * 0.78f), 0f, 1f);
        if (fall <= 0f) return;
        for (int i = 0; i < 5; i++)
        {
            float lane = (i - 2f) / 2f;
            float x = lane * w * 0.22f;
            float startY = h * (0.20f + 0.14f * (1f - Mathf.Abs(lane)));
            float length = 18f + 26f * Noise(700 + i * 31) + i * 3f;
            float y = startY + fall * length;
            float a = (1f - Smooth((fall - 0.72f) / 0.28f)) * life;
            if (a <= 0.01f) continue;
            Color trail = new Color(1f, 0.30f + 0.12f * Noise(710 + i), 0.04f, 0.78f * a);
            canvas.DrawLine(new Vector2(x, startY), new Vector2(x, y), trail, 4.2f, true);
            canvas.DrawSoft(soft, new Vector2(x, y), 5.2f, 6.8f,
                new Color(1f, 0.62f, 0.14f, 0.95f * a));
            canvas.DrawSoft(soft, new Vector2(x, startY), 7.5f, 5.5f,
                new Color(1f, 0.34f, 0.05f, 0.32f * a));
        }
    }

    private static float Fract(float x) => x - Mathf.Floor(x);
    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }
    private static float Noise(int i) => Fract(Mathf.Sin((i + 1) * 37.731f) * 1273.417f);
}

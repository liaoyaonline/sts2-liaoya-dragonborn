using System;
using Godot;

namespace DragonbornMod.Core;

/// <summary>
/// 红龙魔“合翼成盾”的防御瞬间特效：胸前翼盾轮廓与交叉翼缝的暖金火光，
/// 加上从双翼外侧崩散出去的余烬火星与焦红碎鳞。全部复用既有程序化贴图，不新增美术资源。
/// </summary>
internal sealed class DragonbornWingGuardFx
{
    private const float Life = 0.72f;
    private const float ImpactAt = 0.205f;
    private const float HalfW = 132f;
    private const float HalfH = 122f;

    private readonly record struct Ember(Vector2 Origin, Vector2 Velocity, float Birth, float Life, float Size, float Phase);
    private readonly record struct Shard(Vector2 Origin, Vector2 Velocity, float Birth, float Life, float Size, float Angle, float Spin, float Heat);

    private readonly DragonbornFxCanvas _canvas = new() { Name = "DragonbornWingGuardFx" };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Texture2D _spark = DragonFireUtil.EmberSpark();
    private readonly Ember[] _embers = new Ember[18];
    private readonly Shard[] _shards = new Shard[8];
    private readonly Vector2[] _quad = new Vector2[4];
    private float _age;

    private DragonbornWingGuardFx()
    {
        var rng = new Random(0x5EED);
        for (int i = 0; i < _embers.Length; i++)
        {
            bool left = i % 2 == 0;
            float ox = (left ? -1f : 1f) * Lerp(78f, 126f, (float)rng.NextDouble());
            float oy = Lerp(-58f, 52f, (float)rng.NextDouble());
            _embers[i] = new Ember(
                new Vector2(ox, oy),
                new Vector2((left ? -1f : 1f) * Lerp(130f, 290f, (float)rng.NextDouble()), Lerp(-200f, 15f, (float)rng.NextDouble())),
                (float)rng.NextDouble() * 0.045f,
                Lerp(0.22f, 0.42f, (float)rng.NextDouble()),
                Lerp(4.5f, 9.5f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * Mathf.Tau);
        }
        for (int i = 0; i < _shards.Length; i++)
        {
            bool left = i % 2 == 0;
            float ox = (left ? -1f : 1f) * Lerp(64f, 112f, (float)rng.NextDouble());
            float oy = Lerp(-46f, 40f, (float)rng.NextDouble());
            _shards[i] = new Shard(
                new Vector2(ox, oy),
                new Vector2((left ? -1f : 1f) * Lerp(95f, 215f, (float)rng.NextDouble()), Lerp(-170f, -20f, (float)rng.NextDouble())),
                (float)rng.NextDouble() * 0.04f,
                Lerp(0.34f, 0.46f, (float)rng.NextDouble()),
                Lerp(5f, 9f, (float)rng.NextDouble()),
                (float)rng.NextDouble() * Mathf.Tau,
                Lerp(-8f, 8f, (float)rng.NextDouble()),
                (float)rng.NextDouble());
        }
    }

    internal static void Play(Node2D host, Vector2 localCenter)
    {
        if (host == null || !GodotObject.IsInstanceValid(host)) return;
        try
        {
            var fx = new DragonbornWingGuardFx();
            fx._canvas.Position = localCenter;
            fx._canvas.OnDraw = fx.Draw;
            host.AddChild(fx._canvas);
            var tween = fx._canvas.CreateTween();
            tween.TweenMethod(Callable.From<float>(fx.Advance), 0f, Life, Life);
            tween.TweenCallback(Callable.From(fx.Release));
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("wing guard fx failed: " + e.Message);
        }
    }

    private void Advance(float age)
    {
        _age = age;
        _canvas.QueueRedraw();
    }

    private void Release()
    {
        _canvas.OnDraw = null;
        if (GodotObject.IsInstanceValid(_canvas)) _canvas.QueueFree();
    }

    private void Draw()
    {
        float t = _age - ImpactAt;
        if (t < 0f) return;

        // 合拢瞬间的冲击亮光（短促衰减）与随后余留的翼面火光。
        float flash = t < 0.035f ? t / 0.035f : 1f - Smooth((t - 0.035f) / 0.25f);
        float linger = Smooth(t / 0.07f) * (1f - Smooth((t - 0.13f) / 0.24f));
        float linePower = Mathf.Clamp(flash + linger * 0.35f, 0f, 1f);
        if (linePower > 0.004f)
        {
            float spread = 1f + 0.055f * (1f - Smooth(t / 0.22f));
            _canvas.DrawSoft(_soft, new Vector2(0f, 6f), HalfW * 0.92f * spread, HalfH * 0.96f * spread,
                new Color(1f, 0.36f, 0.06f, 0.24f * flash + 0.10f * linger));
            _canvas.DrawSoft(_soft, new Vector2(0f, 0f), HalfW * 0.50f * spread, HalfH * 0.48f * spread,
                new Color(1f, 0.75f, 0.32f, 0.30f * flash));

            Color outer = new Color(0.98f, 0.25f, 0.035f, 0.42f * linePower);
            Color core = new Color(1f, 0.82f, 0.38f, 0.86f * linePower);
            // 翼膜合拢后的椭圆盾廓：上拱 + 下兜。
            GlowArc(new Vector2(-HalfW * spread, -6f), new Vector2(0f, -HalfH * 2.05f * spread), new Vector2(HalfW * spread, -6f), 5.2f, outer, core);
            GlowArc(new Vector2(-HalfW * 0.90f * spread, 2f), new Vector2(0f, HalfH * 1.58f * spread), new Vector2(HalfW * 0.90f * spread, 2f), 4.4f, outer, core);

            // 双翼在胸前交叉的两道翼缝亮线。
            Color seamOuter = new Color(1f, 0.42f, 0.08f, 0.50f * flash + 0.22f * linger);
            Color seamCore = new Color(1f, 0.92f, 0.62f, 0.94f * flash + 0.34f * linger);
            GlowArc(new Vector2(-56f, -60f), new Vector2(-4f, -8f), new Vector2(46f, 58f), 6.4f, seamOuter, seamCore);
            GlowArc(new Vector2(56f, -60f), new Vector2(4f, -8f), new Vector2(-46f, 58f), 6.4f, seamOuter, seamCore);
        }

        DrawSparks(t);
    }

    private void DrawSparks(float t)
    {
        for (int i = 0; i < _embers.Length; i++)
        {
            ref readonly Ember e = ref _embers[i];
            float et = t - e.Birth;
            if (et < 0f || et > e.Life) continue;
            float f = et / e.Life;
            Vector2 pos = e.Origin + e.Velocity * et + new Vector2(0f, 0.5f * 430f * et * et);
            pos.X += Mathf.Sin(et * 24f + e.Phase) * 5f * et;
            float alpha = Mathf.Clamp(et / 0.025f, 0f, 1f) * (1f - f) * (1f - 0.35f * f);
            float size = e.Size * (1f - 0.45f * f);
            Color color = DragonFireUtil.Ramp(f * 0.86f, alpha);
            _canvas.DrawSoft(_spark, pos, size, size, color);
        }

        for (int i = 0; i < _shards.Length; i++)
        {
            ref readonly Shard s = ref _shards[i];
            float et = t - s.Birth;
            if (et < 0f || et > s.Life) continue;
            float f = et / s.Life;
            Vector2 pos = s.Origin + s.Velocity * et + new Vector2(0f, 0.5f * 560f * et * et);
            float alpha = Mathf.Clamp(et / 0.02f, 0f, 1f) * (1f - Smooth((f - 0.55f) / 0.45f));
            float ang = s.Angle + s.Spin * et;
            float r = s.Size * (1f - 0.35f * f);
            Diamond(pos, r * 1.35f, r * 0.95f, ang, new Color(0.74f, 0.12f + 0.22f * s.Heat, 0.035f, 0.90f * alpha));
            float r2 = r * 0.52f;
            Diamond(pos, r2 * 1.25f, r2 * 0.90f, ang, new Color(1f, 0.58f, 0.20f, 0.66f * alpha));
        }
    }

    private void Diamond(Vector2 center, float ry, float rx, float angle, Color color)
    {
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        Vector2 Up(float x, float y) => center + new Vector2(x * c - y * s, x * s + y * c);
        _quad[0] = Up(0f, -ry);
        _quad[1] = Up(rx, 0f);
        _quad[2] = Up(0f, ry);
        _quad[3] = Up(-rx, 0f);
        _canvas.DrawColoredPolygon(_quad, color);
    }

    /// <summary>二次贝塞尔发光描边：宽而暗的外晕 + 较窄而亮的内芯，两端收尖。</summary>
    private void GlowArc(Vector2 a, Vector2 c, Vector2 b, float width, Color outer, Color core)
    {
        const int Segments = 10;
        Vector2 prev = a;
        for (int i = 1; i <= Segments; i++)
        {
            float u = i / (float)Segments;
            Vector2 p = Quad(a, c, b, u);
            float e0 = Mathf.Sin((i - 1) * Mathf.Pi / Segments);
            float e1 = Mathf.Sin(i * Mathf.Pi / Segments);
            Ribbon(prev, p, e0, e1, width * 2.8f, outer);
            Ribbon(prev, p, e0, e1, width * 0.62f, core);
            prev = p;
        }
    }

    private void Ribbon(Vector2 a, Vector2 b, float envA, float envB, float width, Color color)
    {
        Vector2 dir = b - a;
        if (dir.LengthSquared() < 0.0001f) return;
        Vector2 n = new Vector2(-dir.Y, dir.X).Normalized() * (width * 0.5f);
        _quad[0] = a + n * envA;
        _quad[1] = b + n * envB;
        _quad[2] = b - n * envB;
        _quad[3] = a - n * envA;
        _canvas.DrawColoredPolygon(_quad, color);
    }

    private static Vector2 Quad(Vector2 a, Vector2 c, Vector2 b, float u)
    {
        float v = 1f - u;
        return v * v * a + 2f * v * u * c + u * u * b;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }
}

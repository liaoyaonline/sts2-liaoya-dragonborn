using System;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace DragonbornMod.Core;

/// <summary>A viewport-space, input-free frame shared by both transformations in a battle.</summary>
internal sealed class DragonbornTransformBorder
{
    private const float Duration = 5f;
    internal const float PulseRise = 0.08f;
    internal const float PulseSpan = 0.66f;
    private const int Segments = 40;
    private static readonly ConditionalWeakTable<NCombatRoom, DragonbornTransformBorder> Active = new();
    private readonly CanvasLayer _layer = new() { Name = "DragonbornTransformBorder", Layer = 1 };
    private readonly DragonbornFxCanvas _canvas = new() { Name = "FlameAndDrips" };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Texture2D _spark = DragonFireUtil.EmberSpark();
    private readonly Vector2[] _strip = new Vector2[(Segments + 1) * 2];
    private readonly Color[] _colors = new Color[(Segments + 1) * 2];
    private readonly Vector2[] _drop = new Vector2[7];
    private Tween? _tween;
    private float _age;
    private float _phase;
    private float _carry;
    private float _strength;
    private float _pulse;
    private float _pulseClock = -1000f;

    internal static void Play(NCombatRoom room)
    {
        if (!room.IsInsideTree()) return;
        DragonbornTransformBorder? effect = null;
        try
        {
            if (!Active.TryGetValue(room, out effect))
            {
                effect = new DragonbornTransformBorder();
                effect._canvas.OnDraw = effect.Draw;
                effect._layer.AddChild(effect._canvas);
                room.AddChild(effect._layer);
                Active.Add(room, effect);
                var entry = effect;
                effect._layer.TreeExiting += () =>
                {
                    if (Active.TryGetValue(room, out var current) && current == entry) Active.Remove(room);
                };
            }
            effect.Restart(room);
        }
        catch (Exception e)
        {
            effect?.Release(room);
            ModEntry.Logger.Warn("transform screen fx failed: " + e.Message);
        }
    }

    private void Restart(NCombatRoom room)
    {
        // A rapid double ascension gives the second event five seconds without a cut or a stacked overlay.
        _tween?.Kill();
        _phase += _age;
        _carry = _strength;
        _age = 0f;
        _tween = _canvas.CreateTween();
        _tween.TweenMethod(Callable.From<float>(Advance), 0f, Duration, Duration);
        _tween.TweenCallback(Callable.From(() => Release(room)));
    }

    internal static void Pulse(NCombatRoom room)
    {
        if (!room.IsInsideTree() || !Active.TryGetValue(room, out var effect) || effect._tween == null) return;
        if (!GodotObject.IsInstanceValid(effect._canvas) || effect._canvas.IsQueuedForDeletion()) return;
        effect._pulseClock = effect._phase + effect._age;
        effect._pulse = 0f;
        effect._canvas.QueueRedraw();
    }

    private void Advance(float age)
    {
        _age = age;
        _strength = Mathf.Lerp(_carry, 1f, Smooth(_age / 0.23f)) * (1f - Smooth((_age - 4.02f) / 0.98f));
        float pt = _phase + age - _pulseClock;
        _pulse = pt >= 0f && pt < PulseSpan ? (pt < PulseRise ? pt / PulseRise : 1f - Smooth((pt - PulseRise) / (PulseSpan - PulseRise))) : 0f;
        _canvas.QueueRedraw();
    }

    private void Release(NCombatRoom room)
    {
        Active.Remove(room);
        _tween = null;
        _canvas.OnDraw = null;
        if (GodotObject.IsInstanceValid(_layer)) _layer.QueueFree();
    }

    private void Draw()
    {
        if (_strength < 0.002f) return;
        Vector2 size = _canvas.GetViewportRect().Size;
        if (size.X < 1f || size.Y < 1f) return;
        float clock = _phase + _age;
        float u = Mathf.Min(size.Y, size.X * 0.71f);
        float side = Mathf.Min(u * 0.116f, size.X * 0.14f);
        float ridge = u * 0.098f;
        Edge(Vector2.Zero, Vector2.Down * size.Y, Vector2.Right, side, clock, 0.39f, 1.03f);
        Edge(Vector2.Right * size.X, Vector2.Down * size.Y, Vector2.Left, side, clock, 2.85f, 1.03f);
        Edge(Vector2.Zero, Vector2.Right * size.X, Vector2.Down, ridge, clock, 5.40f, 0.77f);
        Edge(Vector2.Down * size.Y, Vector2.Right * size.X, Vector2.Up, ridge * 0.33f, clock, 8.16f, 0.49f);
        DrawEmbers(size, side, u, clock);
        DrawDrips(size, u, clock);
    }

    private void Edge(Vector2 origin, Vector2 span, Vector2 inward, float reach, float clock, float salt, float intensity)
    {
        float alpha = _strength * intensity * (1f + 0.85f * _pulse);
        reach *= 1f + 0.22f * _pulse;
        WaveStrip(origin, span, inward, reach * 1.22f, clock, salt, false,
            new Color(0.74f, 0.028f, 0.008f, 0.48f * alpha), new Color(1f, 0.062f, 0.012f, 0f));
        WaveStrip(origin, span, inward, reach, clock, salt, false,
            new Color(0.94f, 0.074f, 0.014f, 0.85f * alpha), new Color(1f, 0.15f, 0.02f, 0.04f * alpha));
        WaveStrip(origin, span, inward, reach * 0.58f, clock, salt + 1.13f, true,
            new Color(1f, 0.37f, 0.064f, 0.70f * alpha), new Color(1f, 0.087f, 0.011f, 0.13f * alpha));
        WaveStrip(origin, span, inward, reach * 0.29f, clock, salt + 0.43f, true,
            new Color(1f, 0.65f, 0.18f, 0.57f * alpha), new Color(1f, 0.15f, 0.013f, 0f));
    }

    private void WaveStrip(Vector2 origin, Vector2 span, Vector2 inward, float reach, float clock, float salt,
        bool inner, Color root, Color tip)
    {
        // Every pair shares its along-edge coordinate. These bands cannot fold over themselves.
        for (int i = 0; i <= Segments; ++i)
        {
            float u = (float)i / Segments;
            float f = u * (inner ? 77f : 47f) + salt + clock * (inner ? 3.7f : 2.85f);
            f += 1.13f * Mathf.Sin(u * 19f - clock * 2.94f + salt);
            float rise = 0.5f + 0.5f * Mathf.Sin(f);
            float tongue = rise * rise * rise;
            float swell = 0.5f + 0.5f * Mathf.Sin(u * 14f - clock * 2.06f + salt * 0.65f);
            float lick = 0.5f + 0.5f * Mathf.Sin(u * 103f + clock * 5.17f + salt);
            float depth = reach * (0.12f + 0.61f * tongue + 0.17f * swell + 0.07f * lick);
            Vector2 at = origin + span * u;
            int j = 2 * Segments + 1 - i;
            _strip[i] = at;
            _strip[j] = at + inward * depth;
            _colors[i] = root;
            _colors[j] = tip;
        }
        _canvas.DrawPolygon(_strip, _colors);
    }

    private void DrawEmbers(Vector2 size, float side, float scale, float clock)
    {
        for (int i = 0; i < 22; ++i)
        {
            float u = Fract(clock * (0.54f + 0.29f * Noise(i + 21)) + Noise(i + 56));
            float x = side * (0.23f + (0.85f + Noise(i + 31) * 0.18f) * u
                + 0.12f * Mathf.Sin(u * 4f + i));
            float y = size.Y * (0.18f + 0.78f * Noise(i + 67) - u * 0.134f);
            var at = new Vector2(i % 2 == 0 ? x : size.X - x, y);
            float a = _strength * (1f + 0.60f * _pulse) * Mathf.Sin(u * Mathf.Pi) * (0.42f + 0.40f * Noise(i + 101));
            float r = scale * (0.0015f + 0.0017f * Noise(i + 73));
            float half = r * 3.75f;
            _canvas.DrawTextureRect(_spark, new Rect2(at.X - half, at.Y - half * 1.15f, half * 2f, half * 2.3f), false,
                new Color(1f, 1f, 1f, a));
        }
    }

    private void DrawDrips(Vector2 size, float scale, float clock)
    {
        for (int i = 0; i < 11; ++i)
        {
            float first = 0.11f + Noise(i + 151) * 0.74f;
            if (clock < first) continue;
            float cycle = 0.84f + Noise(i + 177) * 0.93f;
            float life = clock - first - cycle * Mathf.Floor((clock - first) / cycle);
            float x = size.X * (0.056f + 0.0888f * (i + 0.22f + 0.56f * Noise(i + 207)));
            float r = scale * (0.0040f + Noise(i + 247) * 0.0033f);
            float hang = 0.15f + 0.12f * Noise(i + 268);
            float falling = 0.47f + Noise(i + 283) * 0.19f;
            if (life < hang)
            {
                float plump = Smooth(life / hang);
                Drip(new Vector2(x, r * (1.8f + plump)), r * (0.28f + 0.72f * plump),
                    r * (2.5f + 2.0f * plump), _strength * plump);
            }
            else if (life < hang + falling)
            {
                float u = (life - hang) / falling;
                float y = r * 2.8f + Mathf.Min(scale * (0.09f + Noise(i + 306) * 0.051f), size.Y * 0.133f)
                    * (0.29f * u + 0.71f * u * u);
                x += scale * 0.007f * Mathf.Sin(i + 1f) * u;
                Drip(new Vector2(x, y), r * (1f - u * 0.25f), r * (4.5f + u * 3.2f),
                    _strength * (1f - Smooth((u - 0.59f) / 0.41f)));
            }
        }
    }

    private void Drip(Vector2 at, float radius, float trail, float a)
    {
        if (a < 0.003f) return;
        _canvas.DrawSoft(_soft, at - Vector2.Up * radius * 0.2f, radius * 3.2f, radius * 3.5f,
            new Color(1f, 0.098f, 0.008f, a * 0.65f));
        DropShape(at, radius * 1.17f, trail, new Color(0.74f, 0.053f, 0.012f, a * 0.91f));
        DropShape(at, radius * 0.86f, trail * 0.83f, new Color(1f, 0.29f, 0.036f, a * 0.94f));
        _canvas.DrawSoft(_soft, at + new Vector2(-radius * 0.21f, 0f), radius * 0.93f, radius * 1.2f,
            new Color(1f, 0.74f, 0.26f, a));
    }

    private void DropShape(Vector2 at, float r, float trail, Color color)
    {
        _drop[0] = at + new Vector2(-r * 0.15f, -trail);
        _drop[1] = at + new Vector2(r * 0.62f, -r * 1.36f);
        _drop[2] = at + new Vector2(r, 0f);
        _drop[3] = at + new Vector2(r * 0.63f, r * 0.82f);
        _drop[4] = at + new Vector2(0f, r * 1.04f);
        _drop[5] = at + new Vector2(-r * 0.78f, r * 0.65f);
        _drop[6] = at + new Vector2(-r, -r * 0.23f);
        _canvas.DrawColoredPolygon(_drop, color);
    }

    private static float Fract(float t) => t - Mathf.Floor(t);
    private static float Noise(int i) => Fract(Mathf.Sin((i + 1) * 31.6142f) * 917.713f);
    private static float Smooth(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace DragonbornMod.Core;

/// <summary>第三形态变身的三层原生音效：亮相龙吼、撞地重击、喷浆火焰。跟随龙裔音效开关与音量。</summary>
internal static class DragonbornTransformSfx
{
    internal const string RoarEvent = "event:/sfx/npcs/tanx/tanx_roar";
    internal const string ImpactEvent = "event:/sfx/enemy/enemy_attacks/kaiser_crab/kaiser_crab_attack_slam";
    internal const string JetEvent = "event:/sfx/characters/attack_fire";

    internal static void PlayRoar() => Play(RoarEvent, 0.95f);
    internal static void PlayImpact() => Play(ImpactEvent, 1f);
    internal static void PlayJet() => Play(JetEvent, 0.85f);

    private static void Play(string path, float scale)
    {
        try
        {
            if (!DragonbornSettings.VoiceAudioEnabled) return;
            float volume = Mathf.Clamp(DragonbornSettings.Volume * scale, 0f, 1f);
            if (volume <= 0.001f) return;
            SfxCmd.Play(path, volume);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Info("transform sfx unavailable: " + e.Message);
        }
    }
}

/// <summary>第三形态亮相：龙背后径向爆闪 + 背景一瞬压暗（只压背景容器，不碰龙、手牌与文字）。</summary>
internal sealed class DragonbornRevealFlash
{
    internal const float Duration = 0.62f;
    private readonly DragonbornFxCanvas _burst = new() { Name = "TransformRevealBurst" };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Vector2[] _ray = new Vector2[3];
    private readonly Vector2[] _quad = new Vector2[4];
    private DragonbornFxCanvas? _dim;
    private Vector2 _dimMin, _dimMax;
    private float _radius;
    private float _age;

    internal static void Play(NCombatRoom room, Vector2 chestGlobal)
    {
        if (!room.IsInsideTree() || room.BackCombatVfxContainer is not { } host || !host.IsInsideTree()) return;
        var inv = host.GetGlobalTransform().AffineInverse();
        Vector2 local = inv * chestGlobal;
        float perPixel = (inv * (chestGlobal + Vector2.Right * 128f)).DistanceTo(local) / 128f;
        float radius = host.GetViewportRect().Size.Y * 0.40f * perPixel;
        if (!float.IsFinite(radius) || radius < 8f) return;

        var fx = new DragonbornRevealFlash { _radius = radius };
        fx._burst.Position = local;
        fx._burst.OnDraw = fx.DrawBurst;
        host.AddChild(fx._burst);
        host.MoveChild(fx._burst, 0);

        if (room.GetNodeOrNull<Control>("%BgContainer") is { } bg && bg.IsInsideTree())
        {
            var dim = new DragonbornFxCanvas { Name = "TransformRevealDim" };
            bg.AddChild(dim);
            var toLocal = dim.GetGlobalTransformWithCanvas().AffineInverse();
            Rect2 view = dim.GetViewportRect();
            Vector2 a = toLocal * (view.Position - new Vector2(96f, 96f));
            Vector2 b = toLocal * (view.End + new Vector2(96f, 96f));
            fx._dim = dim;
            fx._dimMin = new Vector2(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y));
            fx._dimMax = new Vector2(Mathf.Max(a.X, b.X), Mathf.Max(a.Y, b.Y));
            dim.OnDraw = fx.DrawDim;
        }

        fx._burst.QueueRedraw();
        fx._dim?.QueueRedraw();
        var tween = fx._burst.CreateTween();
        tween.TweenMethod(Callable.From<float>(fx.Advance), 0f, Duration, Duration);
        tween.TweenCallback(Callable.From(fx.Release));
    }

    private void Advance(float age)
    {
        _age = age;
        if (GodotObject.IsInstanceValid(_burst) && !_burst.IsQueuedForDeletion()) _burst.QueueRedraw();
        if (_dim != null && GodotObject.IsInstanceValid(_dim) && !_dim.IsQueuedForDeletion()) _dim.QueueRedraw();
    }

    private void Release()
    {
        if (GodotObject.IsInstanceValid(_burst))
        {
            _burst.OnDraw = null;
            _burst.QueueFree();
        }
        if (_dim != null && GodotObject.IsInstanceValid(_dim))
        {
            _dim.OnDraw = null;
            _dim.QueueFree();
        }
        _dim = null;
    }

    private void DrawBurst()
    {
        float rise = Smooth(_age / 0.055f);
        float fall = 1f - Smooth((_age - 0.085f) / 0.50f);
        float a = rise * fall;
        if (a <= 0.004f) return;
        float grow = 0.62f + 0.38f * Smooth(_age / 0.30f);
        float r = _radius * grow;
        _burst.DrawSoft(_soft, Vector2.Zero, r * 1.28f, r * 1.28f, new Color(1f, 0.16f, 0.02f, 0.42f * a));
        _burst.DrawSoft(_soft, Vector2.Zero, r * 0.94f, r * 0.94f, new Color(1f, 0.40f, 0.06f, 0.62f * a));
        _burst.DrawSoft(_soft, Vector2.Zero, r * 0.50f, r * 0.50f, new Color(1f, 0.82f, 0.42f, 0.80f * a));
        for (int i = 0; i < 18; ++i)
        {
            float ang = i * Mathf.Tau / 18f + (Noise(i + 11) - 0.5f) * 0.24f + _age * (i % 2 == 0 ? 0.32f : -0.20f);
            bool longRay = i % 2 == 0;
            float len = r * (longRay ? 0.94f + 0.34f * Noise(i + 47) : 0.50f + 0.24f * Noise(i + 63));
            float inner = r * (0.17f + 0.05f * Noise(i + 31)) * (0.72f + 0.28f * grow);
            float half = (longRay ? 0.034f : 0.024f) + 0.012f * Noise(i + 77);
            Vector2 dir = new(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector2 side = new(-dir.Y, dir.X);
            _ray[0] = dir * inner;
            _ray[1] = dir * len + side * (len * half);
            _ray[2] = dir * len - side * (len * half);
            float rayAlpha = a * (0.46f + 0.36f * Noise(i + 91)) * (1f - 0.4f * Smooth((_age - 0.10f) / 0.42f));
            _burst.DrawColoredPolygon(_ray, new Color(1f, 0.74f, 0.32f, rayAlpha));
        }
    }

    private void DrawDim()
    {
        if (_dim == null) return;
        float a = 0.40f * Smooth(_age / 0.05f) * (1f - Smooth((_age - 0.10f) / 0.26f));
        if (a <= 0.003f) return;
        _quad[0] = _dimMin;
        _quad[1] = new Vector2(_dimMax.X, _dimMin.Y);
        _quad[2] = _dimMax;
        _quad[3] = new Vector2(_dimMin.X, _dimMax.Y);
        _dim.DrawColoredPolygon(_quad, new Color(0.035f, 0.012f, 0.008f, a));
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float Noise(int i)
    {
        float x = Mathf.Sin((i + 1) * 41.317f) * 913.211f;
        return x - Mathf.Floor(x);
    }
}

/// <summary>第三形态撞地：贴地尘环、外扩碎屑与熔亮地裂，约 0.85 秒散尽。</summary>
internal sealed class DragonbornImpactShockwave
{
    internal const float Duration = 0.85f;
    private readonly DragonbornFxCanvas _canvas = new() { Name = "TransformImpactShockwave" };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Vector2[] _ring = new Vector2[41];
    private readonly DragonbornGroundCracks _cracks;
    private readonly Vector2 _hit;
    private float _age;

    private DragonbornImpactShockwave(Vector2 hit)
    {
        _hit = hit;
        _cracks = new DragonbornGroundCracks(hit, seed: 0x2F17);
        _canvas.OnDraw = Draw;
    }

    internal static void Play(CanvasItem host, Transform2D frame, Vector2 hit)
    {
        if (!host.IsInsideTree()) return;
        var fx = new DragonbornImpactShockwave(hit);
        fx._canvas.Transform = frame;
        host.AddChild(fx._canvas);
        fx._canvas.QueueRedraw();
        var tween = fx._canvas.CreateTween();
        tween.TweenMethod(Callable.From<float>(fx.Advance), 0f, Duration, Duration);
        tween.TweenCallback(Callable.From(fx.Release));
    }

    private void Advance(float age)
    {
        _age = age;
        _canvas.QueueRedraw();
    }

    private void Release()
    {
        _canvas.OnDraw = null;
        _canvas.QueueFree();
    }

    private void Draw()
    {
        float open = Smooth(_age / 0.10f);
        if (open <= 0.002f) return;
        float spread = Mathf.Min(_age / 0.36f, 1f);
        float eased = 1f - (1f - spread) * (1f - spread) * (1f - spread);
        float ring = 26f + 104f * eased;
        float ringAlpha = open * (1f - Smooth((_age - 0.10f) / 0.52f));
        if (ringAlpha > 0.003f)
        {
            _canvas.DrawSoft(_soft, _hit + Vector2.Down * 2f, ring, ring * 0.34f, new Color(0.93f, 0.36f, 0.10f, 0.50f * ringAlpha));
            _canvas.DrawSoft(_soft, _hit + Vector2.Down * 1f, ring * 0.68f, ring * 0.22f, new Color(1f, 0.62f, 0.20f, 0.42f * ringAlpha));
            Outline(ring, new Color(1f, 0.44f, 0.10f, 0.62f * ringAlpha), 2.4f);
            Outline(ring * 0.60f, new Color(1f, 0.72f, 0.28f, 0.36f * ringAlpha), 1.5f);
        }
        float t = Mathf.Min(_age, 0.62f);
        float life = open * Mathf.Max(0f, 1f - Smooth((_age - 0.08f) / 0.52f));
        if (life > 0.003f)
        {
            for (int i = 0; i < 10; ++i)
            {
                float ang = i * Mathf.Tau / 10f + (Noise(i + 13) - 0.5f) * 0.6f;
                float speed = 70f + 95f * Noise(i + 37);
                Vector2 dir = new(Mathf.Cos(ang), Mathf.Sin(ang) * 0.40f);
                float hop = Mathf.Sin(Mathf.Min(t / 0.5f, 1f) * Mathf.Pi) * (7f + 8f * Noise(i + 59));
                Vector2 at = _hit + dir * (18f + speed * t) + Vector2.Up * hop;
                float r = 7f + 9f * Noise(i + 71);
                _canvas.DrawSoft(_soft, at, r * 1.7f, r, new Color(0.62f, 0.30f, 0.14f, 0.42f * life));
                _canvas.DrawSoft(_soft, at + Vector2.Up * 1.5f, r * 0.8f, r * 0.5f, new Color(1f, 0.46f, 0.10f, 0.55f * life));
            }
        }
        float reach = Smooth(_age / 0.16f);
        float crack = 1f - Smooth((_age - 0.22f) / 0.56f);
        if (crack > 0.004f)
            _cracks.Draw(_canvas, reach, new Color(0.36f, 0.05f, 0.015f, 0.72f * crack),
                new Color(1f, 0.58f, 0.16f, 0.95f * crack), 5.4f, 2.5f);
    }

    private void Outline(float radius, Color color, float width)
    {
        for (int i = 0; i <= 40; ++i)
        {
            float a = i * Mathf.Tau / 40f;
            _ring[i] = _hit + new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * 0.34f);
        }
        _canvas.DrawPolyline(_ring, color, width, true);
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static float Noise(int i)
    {
        float x = Mathf.Sin((i + 1) * 33.917f) * 1049.733f;
        return x - Mathf.Floor(x);
    }
}

/// <summary>红龙触地时从两侧向外滚动的尘团和碎土，独立于喷吐熔岩。</summary>
internal sealed class DragonbornLandingDust
{
    private const float Duration = 0.95f;
    private readonly DragonbornFxCanvas _canvas = new() { Name = "DragonbornLandingDust" };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private float _age;

    internal static void Play(CanvasItem host, Transform2D frame)
    {
        if (!host.IsInsideTree()) return;
        var dust = new DragonbornLandingDust();
        var canvas = dust._canvas;
        canvas.Transform = frame;
        canvas.OnDraw = dust.Draw;
        host.AddChild(canvas);
        var tween = canvas.CreateTween();
        tween.TweenMethod(Callable.From<float>(dust.Advance), 0f, Duration, Duration);
        tween.TweenCallback(Callable.From(dust.Release));
    }

    private void Advance(float age)
    {
        _age = age;
        _canvas.QueueRedraw();
    }

    private void Release()
    {
        _canvas.OnDraw = null;
        _canvas.QueueFree();
    }

    private void Draw()
    {
        for (int i = 0; i < 18; i++)
        {
            float t = (_age - Sample(i, 1) * 0.12f) / (0.52f + 0.30f * Sample(i, 2));
            if (t <= 0f || t >= 1f) continue;
            float sign = i % 2 == 0 ? -1f : 1f;
            float travel = 1f - (1f - t) * (1f - t);
            float x = sign * (22f + 17f * Sample(i, 3) + (33f + 128f * Sample(i, 4)) * travel);
            float y = 4f + 9f * Sample(i, 5) - Mathf.Sin(travel * Mathf.Pi * 0.83f) * (12f + 39f * Sample(i, 6));
            float r = 15f + 13f * Sample(i, 7) + 25f * travel;
            float a = Mathf.Clamp(t * 10f, 0f, 1f) * (1f - t) * (1f - t);
            Vector2 at = new(x, y);
            _canvas.DrawSoft(_soft, at + Vector2.Down * 5f, 1.35f * r, 0.65f * r, new Color(0.24f, 0.17f, 0.12f, 0.63f * a));
            _canvas.DrawSoft(_soft, at, r, 0.57f * r, new Color(0.69f, 0.53f, 0.37f, 0.61f * a));
            _canvas.DrawSoft(_soft, at + new Vector2(sign * r * 0.24f, -r * 0.27f), r * 0.63f, r * 0.33f,
                new Color(0.86f, 0.68f, 0.49f, 0.51f * a));
        }

        for (int i = 0; i < 14; i++)
        {
            float t = _age / (0.28f + 0.30f * Sample(i, 8));
            if (t <= 0f || t >= 1f) continue;
            float sign = i % 2 == 0 ? -1f : 1f;
            Vector2 at = new(sign * (31f + t * (30f + 125f * Sample(i, 9))),
                5f - 4f * t * (1f - t) * (13f + 50f * Sample(i, 10)));
            float alpha = Mathf.Clamp(t * 12f, 0f, 1f) * (1f - t);
            _canvas.DrawCircle(at, 1.3f + 2.0f * Sample(i, 11), new Color(0.78f, 0.59f, 0.39f, alpha * 0.84f), antialiased: true);
        }
    }

    private static float Sample(int index, int salt)
    {
        uint value = (uint)(index + 1) * 0x85ebca6bu ^ (uint)salt * 0xc2b2ae35u;
        value ^= value >> 16;
        value *= 0x7feb352du;
        return (value & 0xffffu) / 65535f;
    }
}

/// <summary>撞地后留在地面的焦痕与余烬裂纹，冷却后仍留到战斗结束，随房间释放。</summary>
internal sealed class DragonbornScorchMark
{
    internal const float SettleTime = 2.2f;
    private static readonly ConditionalWeakTable<NCombatRoom, DragonbornScorchMark> Active = new();
    private readonly DragonbornFxCanvas _canvas = new() { Name = "TransformScorchMark" };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private DragonbornGroundCracks? _cracks;
    private Tween? _tween;
    private Vector2 _hit;
    private float _age;

    internal static void Place(NCombatRoom room, CanvasItem host, Transform2D frame, Vector2 hit)
    {
        try
        {
            if (!room.IsInsideTree() || !host.IsInsideTree()) return;
            if (Active.TryGetValue(room, out var existing) &&
                (!GodotObject.IsInstanceValid(existing._canvas) || !existing._canvas.IsInsideTree() || existing._canvas.IsQueuedForDeletion()))
            {
                Active.Remove(room);
                existing = null;
            }
            if (existing == null)
            {
                var mark = new DragonbornScorchMark();
                mark._canvas.OnDraw = mark.Draw;
                host.AddChild(mark._canvas);
                host.MoveChild(mark._canvas, 0);
                Active.Add(room, mark);
                var entry = mark;
                mark._canvas.TreeExiting += () =>
                {
                    if (Active.TryGetValue(room, out var current) && current == entry) Active.Remove(room);
                };
                existing = mark;
            }
            existing.Refresh(frame, hit);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("scorch mark failed: " + e.Message);
        }
    }

    private void Refresh(Transform2D frame, Vector2 hit)
    {
        _hit = hit;
        _cracks = new DragonbornGroundCracks(hit, seed: 0x2F17);
        _canvas.Transform = frame;
        _age = 0f;
        _tween?.Kill();
        _tween = _canvas.CreateTween();
        _tween.TweenMethod(Callable.From<float>(Advance), 0f, SettleTime, SettleTime);
        _canvas.QueueRedraw();
    }

    private void Advance(float age)
    {
        _age = age;
        if (GodotObject.IsInstanceValid(_canvas) && !_canvas.IsQueuedForDeletion()) _canvas.QueueRedraw();
    }

    private void Draw()
    {
        if (_cracks == null) return;
        float cooling = Smooth(_age / SettleTime);
        float hot = 1f - cooling;
        _canvas.DrawSoft(_soft, _hit + Vector2.Down * 1f, 62f, 20f, new Color(0.045f, 0.024f, 0.016f, 0.62f));
        _canvas.DrawSoft(_soft, _hit + new Vector2(26f, 1f), 38f, 13f, new Color(0.05f, 0.026f, 0.016f, 0.50f));
        _canvas.DrawSoft(_soft, _hit + new Vector2(-30f, -1f), 40f, 13f, new Color(0.05f, 0.026f, 0.016f, 0.50f));
        _canvas.DrawSoft(_soft, _hit, 26f, 10f, new Color(0.02f, 0.012f, 0.01f, 0.55f));
        var rim = new Color(0.035f, 0.016f, 0.01f, 0.88f);
        Color core = new Color(0.60f, 0.10f, 0.026f, 0.80f).Lerp(new Color(1f, 0.52f, 0.15f, 1f), hot);
        _cracks.Draw(_canvas, 1f, rim, core, 4.8f, 2.0f + 0.8f * hot);
        float pulse = 0.78f + 0.22f * Mathf.Sin(_age * 3.1f);
        _canvas.DrawSoft(_soft, _hit, 30f, 10f, new Color(1f, 0.34f, 0.06f, 0.16f + 0.20f * hot * pulse));
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }
}

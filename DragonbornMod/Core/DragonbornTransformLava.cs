using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace DragonbornMod.Core;

internal sealed class DragonbornTransformLava
{
    internal readonly record struct Foot(Vector2 Global, float Radius);
    internal const float ImpactAt = 0.14f;
    internal const float SweepEnd = 1.60f;
    internal const float PoseEnd = 2.00f;
    private const float DrainDuration = 0.21f;
    internal const float FeedEnd = PoseEnd - DrainDuration;
    private const float FadeAt = PoseEnd + 1.50f;
    private const float EndTime = FadeAt + 1.55f;
    private const float SplashStep = 0.044f;
    private const float Gravity = 560f;
    private const double RumbleSeconds = 2.0;
    private const int JetSteps = 26, PoolSteps = 72;

    private readonly DragonbornFxCanvas _ground = new() { Name = "TransformLavaSheet" };
    private readonly DragonbornFxCanvas _jet = new() { Name = "TransformLavaColumn", ZIndex = 5 };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Vector2[] _column = new Vector2[(JetSteps + 1) * 2];
    private readonly Vector2[] _sheet = new Vector2[(PoolSteps + 1) * 2];
    private readonly Vector2[] _boilRing = new Vector2[17];
    private readonly DragonbornLavaSweepPath _path;
    private readonly NCombatRoom _room;
    private Func<Vector2?>? _readMouth;
    private Vector2 _mouth;
    private float _age;
    private bool _didImpact, _tailReleased, _didJetSfx;
    private NScreenShake? _rumbleHost;
    private ScreenRumbleInstance? _ownedRumble;

    private static class RumbleFields
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        internal static readonly FieldInfo? Host = typeof(NGame).GetField("_screenShake", PrivateInstance);
        internal static readonly FieldInfo? Current = typeof(NScreenShake).GetField("_rumbleInstance", PrivateInstance);
        internal static readonly FieldInfo? Duration = typeof(ShakeInstance).GetField("_duration", PrivateInstance);
        internal static readonly FieldInfo? StartDuration = typeof(ShakeInstance).GetField("_startDuration", PrivateInstance);
    }

    private DragonbornTransformLava(NCombatRoom room, DragonbornLavaSweepPath path, Func<Vector2?> mouth)
    {
        _room = room;
        _path = path;
        _readMouth = mouth;
    }

    internal static DragonbornTransformLava? Create(NCombatRoom room, Vector2 floor, float unit,
        IReadOnlyList<Foot> enemies, Vector2 initialMouth, Func<Vector2?> readMouth)
    {
        var groundHost = room.BackCombatVfxContainer;
        var jetHost = room.SceneContainer;
        if (!groundHost.IsInsideTree() || !jetHost.IsInsideTree()) return null;
        if (Mathf.Abs(groundHost.GetGlobalTransform().Determinant()) < 0.000001f ||
            Mathf.Abs(jetHost.GetGlobalTransform().Determinant()) < 0.000001f) return null;
        var feet = new DragonbornLavaSweepPath.Foot[enemies.Count];
        for (int i = 0; i < feet.Length; ++i)
            feet[i] = new DragonbornLavaSweepPath.Foot((enemies[i].Global - floor) / unit, enemies[i].Radius);

        var fx = new DragonbornTransformLava(room, DragonbornLavaSweepPath.Build(feet), readMouth)
        {
            _mouth = (initialMouth - floor) / unit
        };
        fx._ground.Transform = FrameFor(groundHost, floor, unit);
        fx._jet.Transform = FrameFor(jetHost, floor, unit);
        fx._ground.OnDraw = fx.DrawGround;
        fx._jet.OnDraw = fx.DrawJet;
        try
        {
            groundHost.AddChild(fx._ground);
            jetHost.AddChild(fx._jet);
            return fx;
        }
        catch
        {
            fx.Stop();
            throw;
        }
    }

    private static Transform2D FrameFor(CanvasItem host, Vector2 floor, float unit)
    {
        var inverse = host.GetGlobalTransform().AffineInverse();
        Vector2 origin = inverse * floor;
        return new Transform2D(inverse * (floor + Vector2.Right * unit) - origin,
            inverse * (floor + Vector2.Down * unit) - origin, origin);
    }

    internal void Advance(float age)
    {
        _age = age;
        if (!_didJetSfx)
        {
            _didJetSfx = true;
            DragonbornTransformSfx.PlayJet();
        }
        if (GodotObject.IsInstanceValid(_ground) && !_ground.IsQueuedForDeletion()) _ground.QueueRedraw();
        if (!_tailReleased && GodotObject.IsInstanceValid(_jet) && !_jet.IsQueuedForDeletion())
        {
            if (age <= FeedEnd + 0.20f && _readMouth?.Invoke() is { } mouth) _mouth = _jet.ToLocal(mouth);
            if (age > FeedEnd + 0.85f)
            {
                _tailReleased = true;
                Release(_jet);
            }
            else _jet.QueueRedraw();
        }

        if (!_didImpact && age >= ImpactAt && age < FeedEnd)
        {
            _didImpact = true;
            PlayImpactShake();
        }
    }

    private void PlayImpactShake()
    {
        if (!ReferenceEquals(NCombatRoom.Instance, _room) || !_room.IsInsideTree() || NGame.Instance is not { } game) return;
        DragonbornTransformSfx.PlayImpact();
        try
        {
            game.DoHitStop(ShakeStrength.Strong, ShakeDuration.Short);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] transform hit stop unavailable: " + e.Message);
        }
        game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 90f);
        game.ScreenRumble(ShakeStrength.Weak, ShakeDuration.Long, RumbleStyle.Rumble);
        DragonbornTransformBorder.Pulse(_room);
        PlayGroundImpact();
        try
        {
            // Keep the game's target, multiplier and falloff; extend only the newly created rumble.
            if (RumbleFields.Host?.GetValue(game) is not NScreenShake host || host.ShakeTarget != _room.SceneContainer ||
                RumbleFields.Current?.GetValue(host) is not ScreenRumbleInstance rumble ||
                RumbleFields.Duration is not { } duration || RumbleFields.StartDuration is not { } startDuration)
                return;
            startDuration.SetValue(rumble, RumbleSeconds);
            duration.SetValue(rumble, RumbleSeconds);
            _rumbleHost = host;
            _ownedRumble = rumble;
        }
        catch (Exception e)
        {
            // The stock rumble still plays if the game's internal duration fields change.
            Log.Warn("[DragonbornMod] custom landing rumble duration unavailable: " + e.Message);
        }
    }

    private void PlayGroundImpact()
    {
        try
        {
            var host = _room.BackCombatVfxContainer;
            if (!GodotObject.IsInstanceValid(host) || !host.IsInsideTree()) return;
            Vector2 hit = _path.Impact(0f);
            Transform2D frame = _ground.Transform;
            DragonbornImpactShockwave.Play(host, frame, hit);
            DragonbornScorchMark.Place(_room, host, frame, hit);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] landing impact fx failed: " + e.Message);
        }
    }

    private void StopOwnedRumble()
    {
        var host = _rumbleHost;
        var rumble = _ownedRumble;
        _rumbleHost = null;
        _ownedRumble = null;
        if (rumble != null && GodotObject.IsInstanceValid(host) && RumbleFields.Current is { } current &&
            ReferenceEquals(current.GetValue(host), rumble))
            current.SetValue(host, null);
    }

    internal void Finish()
    {
        _readMouth = null;
        if (!GodotObject.IsInstanceValid(_ground) || !_ground.IsInsideTree() || _ground.IsQueuedForDeletion())
        {
            Stop();
            return;
        }
        var tail = _ground.CreateTween();
        tail.TweenMethod(Callable.From<float>(Advance), PoseEnd, EndTime, EndTime - PoseEnd);
        tail.TweenCallback(Callable.From(Stop));
    }

    internal void Stop()
    {
        StopOwnedRumble();
        _readMouth = null;
        Release(_jet);
        Release(_ground);
    }

    private static void Release(DragonbornFxCanvas node)
    {
        if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion()) return;
        node.OnDraw = null;
        node.Hide();
        node.QueueFree();
    }

    private static float Sweep(float age)
    {
        float u = Mathf.Clamp((age - ImpactAt) / (SweepEnd - ImpactAt), 0f, 1f);
        return Mathf.Lerp(u, Smooth(u), 0.43f);
    }

    private void DrawJet()
    {
        Vector2 hit = _path.Impact(Sweep(_age));
        float front = Smooth(_age / ImpactAt);
        float tail = Smooth((_age - FeedEnd) / DrainDuration);
        float alpha = Smooth(_age / 0.09f) * (1f - 0.65f * tail);
        if (front - tail > 0.008f)
        {
            JetBand(hit, tail, front, 51f, 0f, new Color(0.69f, 0.055f, 0.014f, alpha * 0.81f));
            JetBand(hit, tail, front, 42f, 0f, new Color(0.95f, 0.16f, 0.024f, alpha * 0.96f));
            JetBand(hit, tail, front, 30f, 0f, new Color(1f, 0.34f, 0.046f, alpha * 0.95f));
            JetBand(hit, tail, front, 15.6f, 0.10f, new Color(1f, 0.75f, 0.245f, alpha * 0.89f));
            JetBand(hit, tail, front, 8.2f, -0.43f, new Color(1f, 0.52f, 0.105f, alpha * 0.78f));
            _jet.DrawSoft(_soft, _mouth, 27f, 21f, new Color(1f, 0.36f, 0.047f, alpha * (1f - tail)));
            DrawJetVeins(hit, tail, front, alpha);
        }
        if (_age < ImpactAt) return;

        float wet = 1f - Smooth((_age - FeedEnd) / 0.28f);
        if (wet > 0f)
        {
            _jet.DrawSoft(_soft, hit + Vector2.Up * 6f, 68f, 25f, new Color(1f, 0.31f, 0.03f, 0.81f * wet));
            _jet.DrawSoft(_soft, hit, 35f, 12f, new Color(1f, 0.80f, 0.22f, 0.82f * wet));
        }
        float open = _age - ImpactAt;
        for (int i = 0; i < 20; ++i) DrawDrop(_path.Impact(0f), open - i * 0.0045f, i + 439, 1.27f);
        int last = (int)(Mathf.Min(_age - ImpactAt, FeedEnd - ImpactAt) / SplashStep);
        int first = Mathf.Max(0, (int)((_age - ImpactAt - 0.85f) / SplashStep));
        for (int i = first; i <= last; ++i)
        {
            float born = ImpactAt + i * SplashStep;
            Vector2 impact = _path.Impact(Sweep(born));
            for (int j = 0; j < 5; ++j) DrawDrop(impact, _age - born - j * 0.0063f, 30 + i * 13 + j, 1f);
        }
    }

    private Vector2 JetPoint(Vector2 hit, float u, out Vector2 side)
    {
        Vector2 delta = hit - _mouth;
        float length = delta.Length();
        float arc = Mathf.Min(length * 0.21f, Mathf.Clamp(Mathf.Abs(delta.X) * 0.11f, 17f, 61f));
        // Parallel cross-sections keep every band simple even at short, nearly vertical angles.
        side = length > 0.01f ? (delta / length).Orthogonal() : Vector2.Right;
        Vector2 at = _mouth.Lerp(hit, u) + Vector2.Up * (arc * u * (1f - u));
        return at + side * (Mathf.Sin(u * Mathf.Pi) * (4.7f * Mathf.Sin(u * 32f - _age * 31f)
            + 1.9f * Mathf.Sin(u * 67f - _age * 52f)));
    }

    private void JetBand(Vector2 hit, float tail, float front, float width, float offset, Color color)
    {
        for (int i = 0; i <= JetSteps; ++i)
        {
            float s = i / (float)JetSteps;
            float u = Mathf.Lerp(tail, front, s);
            Vector2 at = JetPoint(hit, u, out Vector2 side);
            float taper = (0.23f + 0.77f * Smooth(u * 1.43f)) * (0.66f + 0.34f * Smooth((1f - u) / 0.12f));
            float ripple = 1f + 0.11f * Mathf.Sin(u * 27f - _age * 27f) + 0.05f * Mathf.Sin(u * 69f - _age * 46f);
            float thickness = width * taper * ripple * (0.57f + 0.43f * Smooth(s * 7f) * Smooth((1f - s) * 6f));
            at += side * offset * taper * 42f;
            _column[i] = at + side * thickness;
            _column[2 * JetSteps + 1 - i] = at - side * thickness;
        }
        _jet.DrawColoredPolygon(_column, color);
    }

    private void DrawJetVeins(Vector2 hit, float tail, float front, float alpha)
    {
        for (int i = 0; i < 24; ++i)
        {
            float u = Fract((i + 0.32f * Noise(i)) / 24f + _age * 1.72f);
            float len = 0.018f + Noise(i + 115) * 0.049f;
            if (u < tail + len || u > front - 0.025f) continue;
            Vector2 tip = JetPoint(hit, u, out Vector2 s1);
            Vector2 stem = JetPoint(hit, u - len, out Vector2 s0);
            float r = (Noise(i + 29) - 0.5f) * 62f * (0.24f + 0.76f * u);
            Color c = i % 3 == 0 ? new Color(0.47f, 0.084f, 0.027f, alpha * 0.72f)
                : new Color(1f, 0.87f, 0.39f, alpha * 0.81f);
            _jet.DrawLine(stem + s0 * r, tip + s1 * r, c, 1.9f + 2.8f * Noise(i + 57), true);
        }
    }

    private void DrawDrop(Vector2 impact, float t, int seed, float force)
    {
        if (t <= 0f) return;
        float up = (68f + 114f * Noise(seed + 17)) * force;
        float life = 2f * up / Gravity;
        float restitution = 0.17f + 0.11f * Noise(seed + 82);
        float hopTime = life * restitution;
        if (t > life + hopTime) return;
        float angle = Noise(seed + 27) * Mathf.Tau;
        float speed = (81f + 154f * Noise(seed + 3)) * force;
        Vector2 lateral = new(Mathf.Cos(angle) * speed + _path.Direction * 17f, Mathf.Sin(angle) * speed * 0.27f);
        float hop = Mathf.Max(0f, t - life);
        float air = hop > 0f ? hop : t;
        float v = hop > 0f ? up * restitution : up;
        float height = Mathf.Max(0f, (v - 0.5f * Gravity * air) * air);
        Vector2 at = impact + lateral * (Mathf.Min(t, life) + hop * 0.50f) + Vector2.Up * height;
        Vector2 velocity = lateral * (hop > 0f ? 0.50f : 1f) + Vector2.Down * (Gravity * air - v);
        float opacity = Smooth(t / 0.022f) * (1f - 0.87f * Smooth((t - life * 0.59f) / (life * 0.41f + hopTime)));
        float r = (2.2f + 4.2f * Noise(seed + 50)) * (1f - 0.43f * (t / (life + hopTime)));
        _jet.DrawLine(at - velocity * 0.034f, at, new Color(0.98f, 0.23f, 0.027f, opacity * 0.78f), r * 1.38f, true);
        _jet.DrawCircle(at, r * 0.71f, new Color(1f, 0.56f, 0.093f, opacity), antialiased: true);
        _jet.DrawCircle(at + Vector2.Up * r * 0.12f, r * 0.38f, new Color(1f, 0.84f, 0.28f, opacity * 0.95f), antialiased: true);
    }

    private void DrawGround()
    {
        if (_age <= ImpactAt) return;
        float u = Sweep(_age);
        float open = Smooth((_age - ImpactAt) / 0.31f);
        float fade = open * (1f - Smooth((_age - FadeAt) / (EndTime - FadeAt)));
        if (fade < 0.002f) return;
        float heat = 1f - 0.86f * Smooth((_age - SweepEnd) / (EndTime - SweepEnd));
        FillPool(u, open, 1.06f, new Color(0.27f, 0.038f, 0.015f, fade * 0.84f), 0f);
        FillPool(u, open, 0.96f, new Color(0.50f + 0.42f * heat, 0.064f + 0.18f * heat, 0.016f, fade * 0.95f), 0.17f);
        FillPool(u, open, 0.73f, new Color(0.62f + 0.375f * heat, 0.085f + 0.28f * heat, 0.024f, fade * 0.92f), 0.62f);
        FillPool(u, open, 0.49f, new Color(0.68f + 0.317f * heat, 0.094f + 0.37f * heat, 0.030f, fade * 0.84f), 1.38f);
        for (int i = 0; i < 56; ++i)
        {
            float q = 0.024f + 0.952f * Fract(Noise(i + 61) + _age * (0.016f + 0.029f * Noise(i + 56)));
            var slice = _path.PoolSlice(u, q);
            float side = Noise(i + 104) - 0.49f;
            Vector2 at = slice.At + Vector2.Down * (side * (side < 0f ? slice.Above : slice.Below) * 1.45f * open);
            float w = 3f + 9f * Noise(i + 256);
            float gleam = 0.52f + 0.48f * Mathf.Sin(_age * (1.8f + 4f * Noise(i + 39)) + i * 4.6f);
            _ground.DrawLine(at - Vector2.Right * w, at + new Vector2(w * 0.6f, Mathf.Sin(i) * 2.1f),
                new Color(1f, 0.65f + 0.18f * heat, 0.15f, fade * (0.19f + gleam * 0.57f) * heat), 1.1f + Noise(i + 90), true);
            if (i % 4 == 0)
            {
                _ground.DrawSoft(_soft, at, w * 1.46f, w * 0.55f, new Color(1f, 0.57f, 0.08f, gleam * heat * fade * 0.68f));
                if (gleam > 0.62f) _ground.DrawCircle(at, w * 0.18f, new Color(1f, 0.82f, 0.24f, gleam * heat * fade), antialiased: true);
            }
        }
        DrawBoil(u, open, fade, heat);
    }

    private void DrawBoil(float u, float open, float fade, float heat)
    {
        float boil = Smooth((heat - 0.20f) / 0.42f) * fade;
        if (boil <= 0.004f) return;
        for (int i = 0; i < DragonbornLavaBoil.SiteCount; ++i)
        {
            var site = DragonbornLavaBoil.GetSite(i);
            if (!DragonbornLavaBoil.TryLocate(_path, u, open, site, out Vector2 at, out float sizeScale)) continue;
            float rx = site.Radius * sizeScale;
            float cycle = DragonbornLavaBoil.Cycle(site, _age);
            if (cycle < DragonbornLavaBoil.SwellShare)
            {
                DrawBoilDome(at, rx, cycle / DragonbornLavaBoil.SwellShare, boil);
                continue;
            }
            float tailShare = 1f - DragonbornLavaBoil.SwellShare;
            float tp = (cycle - DragonbornLavaBoil.SwellShare) / tailShare;
            float popSeconds = site.Period * tailShare;
            DrawBoilPop(at, rx, tp, site.Big, boil);
            int drops = site.Big ? 9 : 4;
            float xDir = _path.Direction * (site.Q < 0.5f ? -1f : 1f);
            float bigFactor = site.Big ? 1.32f : 1f;
            for (int k = 0; k < drops; ++k)
            {
                if (!DragonbornLavaBoil.TryDroplet(xDir, popSeconds, bigFactor, site.Seed, k, tp * popSeconds,
                    out Vector2 offset, out Vector2 tailOffset, out float radius, out float alpha)) continue;
                Vector2 head = at + offset;
                Vector2 tail = at + tailOffset;
                float a = boil * alpha;
                _ground.DrawLine(tail, head, new Color(0.96f, 0.30f, 0.05f, a * 0.80f), radius * 1.55f, true);
                _ground.DrawCircle(head, radius, new Color(1f, 0.55f, 0.10f, a), antialiased: true);
                _ground.DrawCircle(head + Vector2.Up * radius * 0.22f, radius * 0.45f, new Color(1f, 0.86f, 0.36f, a * 0.95f), antialiased: true);
            }
        }
    }

    private void DrawBoilDome(Vector2 at, float rx, float p, float boil)
    {
        float grow = Smooth(p);
        float r = rx * (0.16f + 0.84f * grow);
        Vector2 pos = at + Vector2.Up * (r * 0.42f * grow);
        float a = boil * Mathf.Clamp(p / 0.16f, 0f, 1f);
        _ground.DrawSoft(_soft, pos + Vector2.Down * r * 0.10f, r * 1.16f, r * 0.52f, new Color(0.20f, 0.030f, 0.010f, a * 0.62f));
        _ground.DrawSoft(_soft, pos + Vector2.Up * r * 0.08f, r * 1.10f, r * 0.50f, new Color(1f, 0.42f, 0.075f, a * 0.58f));
        _ground.DrawSoft(_soft, pos + Vector2.Up * r * 0.22f, r * 0.64f, r * 0.30f, new Color(1f, 0.78f, 0.28f, a * (0.42f + 0.38f * grow)));
        if (r > 1.3f)
            _ground.DrawCircle(pos + new Vector2(-r * 0.24f, -r * 0.12f), Mathf.Max(0.7f, r * 0.16f),
                new Color(1f, 0.96f, 0.70f, a * 0.92f), antialiased: true);
    }

    private void DrawBoilPop(Vector2 at, float rx, float tp, bool big, float boil)
    {
        float ease = 1f - (1f - tp) * (1f - tp) * (1f - tp);
        float ring = rx * (0.78f + 1.55f * ease);
        float alpha = boil * (1f - Smooth(tp)) * 0.82f;
        if (alpha > 0.01f)
        {
            for (int i = 0; i <= 16; ++i)
            {
                float ang = i * Mathf.Tau / 16f;
                _boilRing[i] = at + new Vector2(Mathf.Cos(ang) * ring, Mathf.Sin(ang) * ring * 0.42f);
            }
            _ground.DrawPolyline(_boilRing, new Color(1f, 0.62f, 0.20f, alpha), 1.5f + (big ? 1.0f : 0f), true);
        }
        if (tp < 0.45f)
        {
            float crater = 1f - Smooth(tp / 0.45f);
            float rr = 1f - 0.4f * tp;
            _ground.DrawSoft(_soft, at + Vector2.Up * 1f, rx * 0.9f * rr, rx * 0.34f * rr, new Color(1f, 0.50f, 0.12f, boil * crater * 0.52f));
        }
    }

    private void FillPool(float u, float open, float depth, Color color, float salt)
    {
        for (int i = 0; i <= PoolSteps; ++i)
        {
            float s = i / (float)PoolSteps;
            var slice = _path.PoolSlice(u, s);
            float top = 0.97f + 0.036f * Mathf.Sin(s * 65f + _age * 3f + salt) + 0.025f * Mathf.Sin(s * 119f - _age * 1.8f);
            float bottom = 0.97f + 0.052f * Mathf.Sin(s * 74f - _age * 2.3f + salt) + 0.032f * Mathf.Sin(s * 151f + _age * 2.5f);
            float weight = open * depth;
            _sheet[i] = slice.At + Vector2.Up * (0.30f + slice.Above * weight * top);
            _sheet[2 * PoolSteps + 1 - i] = slice.At + Vector2.Down * (0.30f + slice.Below * weight * bottom);
        }
        _ground.DrawColoredPolygon(_sheet, color);
    }

    private static float Fract(float x) => x - Mathf.Floor(x);
    private static float Noise(int i) => Fract(Mathf.Sin((i + 1) * 37.731f) * 1273.417f);
    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }
}

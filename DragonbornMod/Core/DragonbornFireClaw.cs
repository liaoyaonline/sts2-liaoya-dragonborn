using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace DragonbornMod.Core;

/// <summary>The moving claws, their detached wakes and the short-lived red-hot gouges share one canvas, one Path/Birth sampling and one lifetime.</summary>
internal sealed class DragonbornFireClaw
{
    private const int Samples = 23;
    internal const float Sweep = 0.195f;
    internal const float RedHold = 0.36f;
    internal const float RedFade = 0.34f;
    internal const float Life = RedHold + RedFade;
    internal const float TargetMinScale = 0.72f, TargetMaxScale = 2.6f;
    internal const float TargetWidthDivisor = 220f, TargetHeightDivisor = 170f;
    internal const float TargetCoverage = 0.95f;
    internal const float BoundsCenterX = 58f, BoundsCenterY = -22f;
    private readonly DragonbornFxCanvas _canvas = new() { Name = "DragonbornFireClaw", ZIndex = 70 };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Vector2[] _hook = new Vector2[6];
    private float _age;

    internal static void Play(Node2D host, Vector2 worldAnchor, int stage)
    {
        float size = stage switch { 2 => 1.22f, 1 => 1.03f, _ => 0.86f };
        PlayAt(host, host.ToLocal(worldAnchor), size, faceLeft: false, zIndex: 70);
    }

    /// <summary>Creature hit mark: same three fire claws, scaled to the victim and mirrored when it stands left of the attacker.</summary>
    internal static void PlayOnTarget(Creature target, Creature? attacker)
    {
        try
        {
            var room = NCombatRoom.Instance;
            if (room?.CombatVfxContainer is not { } host || !host.IsInsideTree()) return;
            var node = room.GetCreatureNode(target);
            if (node == null || !GodotObject.IsInstanceValid(node) || !node.IsInsideTree()) return;
            Rect2 bounds = node.Hitbox.GetGlobalRect();
            if (bounds.Size.X < 1f || bounds.Size.Y < 1f) return;
            var inv = host.GetGlobalTransform().AffineInverse();
            Vector2 center = bounds.GetCenter();
            Vector2 localCenter = inv * center;
            float localW = (inv * (center + Vector2.Right * bounds.Size.X)).DistanceTo(localCenter);
            float localH = (inv * (center + Vector2.Down * bounds.Size.Y)).DistanceTo(localCenter);
            float scale = Mathf.Clamp(Mathf.Max(localW / TargetWidthDivisor, localH / TargetHeightDivisor) * TargetCoverage,
                TargetMinScale, TargetMaxScale);
            bool faceLeft = false;
            if (attacker != null && room.GetCreatureNode(attacker) is { } attackerNode &&
                GodotObject.IsInstanceValid(attackerNode) && attackerNode.IsInsideTree())
            {
                Vector2 attackerLocal = inv * attackerNode.GetGlobalTransform().Origin;
                faceLeft = localCenter.X < attackerLocal.X - 12f;
            }
            float sx = faceLeft ? -scale : scale;
            Vector2 canvasPosition = localCenter - new Vector2(BoundsCenterX * sx, BoundsCenterY * scale);
            PlayAt(host, canvasPosition, scale, faceLeft, zIndex: 0);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] target claw mark failed: " + e.Message);
        }
    }

    private static void PlayAt(CanvasItem host, Vector2 canvasPosition, float scale, bool faceLeft, int zIndex)
    {
        var fx = new DragonbornFireClaw();
        fx._canvas.ZIndex = zIndex;
        fx._canvas.Position = canvasPosition;
        fx._canvas.Scale = new Vector2(faceLeft ? -scale : scale, scale);
        fx._canvas.OnDraw = fx.Draw;
        host.AddChild(fx._canvas);
        var tween = fx._canvas.CreateTween();
        tween.TweenMethod(Callable.From<float>(fx.Advance), 0f, Life, Life);
        tween.TweenCallback(Callable.From(fx.Release));
    }

    private void Advance(float t)
    {
        _age = t;
        _canvas.QueueRedraw();
    }

    private void Release()
    {
        _canvas.OnDraw = null;
        _canvas.QueueFree();
    }

    private static Vector2 Path(int claw, float u)
    {
        // Claws fan apart along tangent arcs rather than expanding as three parallel strokes.
        float gap = claw - 1f;
        float x = -22f + 160f * u + 13f * Mathf.Sin(Mathf.Pi * u) + gap * 8f;
        float y = 26f - 34f * u - 39f * Mathf.Sin(Mathf.Pi * 0.74f * u)
            + gap * (12f + 10f * u) + gap * 12f * Mathf.Sin(Mathf.Pi * u);
        return new Vector2(x, y);
    }

    private static float Birth(int claw, float u) => claw * 0.012f + Sweep * (1f - Mathf.Pow(1f - u, 1.45f));

    private void Draw()
    {
        // The red-hot burn sits underneath the fire puffs so both read as one claw strike.
        DrawRedClaw();
        for (int claw = 0; claw < 3; claw++) DrawWake(claw);
        for (int claw = 0; claw < 3; claw++) DrawTip(claw);
    }

    private void DrawRedClaw()
    {
        float fade = 1f - Smooth((_age - RedHold) / RedFade);
        if (fade <= 0.004f) return;
        float heat = 1f - Smooth((_age - 0.10f) / 0.55f);
        float body = Mathf.Pow(fade, 0.65f);
        float halo = Mathf.Pow(fade, 1.15f);
        float shrink = 1f - 0.22f * Smooth(_age / Life);
        for (int claw = 0; claw < 3; claw++)
        {
            float head = Head(claw, _age);
            if (head <= 0f) continue;
            float clawSize = (claw == 1 ? 1.10f : 0.94f) * shrink;
            // Feathered crimson haze on the exact same Path samples as the fire claw.
            for (int n = 0; n <= 30; ++n)
            {
                float u = n / 30f;
                if (u > head) break;
                float taper = Taper(u);
                float flicker = 0.72f + 0.28f * Mathf.Sin(u * 31f - _age * 9f + claw * 2.1f);
                Vector2 p = Path(claw, u);
                _canvas.DrawSoft(_soft, p, 15f * clawSize * taper, 10f * clawSize * taper,
                    new Color(0.92f, 0.055f, 0.030f, 0.18f * halo * flicker));
                _canvas.DrawSoft(_soft, p + new Vector2(0f, -0.8f), 7.0f * clawSize * taper, 4.6f * clawSize * taper,
                    new Color(1f, 0.18f, 0.06f, 0.28f * body * flicker));
            }
            // Thin glowing gouges: wide dark-crimson edge, vivid red body, warm core that cools into red.
            for (int n = 0; n < Samples - 1; ++n)
            {
                float u0 = n / (float)(Samples - 1);
                float u1 = (n + 1) / (float)(Samples - 1);
                if (u0 >= head) break;
                float v1 = Mathf.Min(u1, head);
                if (v1 - u0 < 0.006f) continue;
                float t = Mathf.Max(Taper(u0), Taper(v1)) * clawSize;
                if (t * body < 0.04f) continue;
                Vector2 p0 = Path(claw, u0), p1 = Path(claw, v1);
                float noise = 0.78f + 0.22f * Hash(n * 7.3f + claw * 19.1f);
                _canvas.DrawLine(p0, p1, new Color(0.52f, 0.025f, 0.022f, 0.50f * body * noise), 5.2f * t * body, true);
                _canvas.DrawLine(p0, p1, new Color(0.93f, 0.08f, 0.045f, 0.76f * body * noise), 2.7f * t * body, true);
                _canvas.DrawLine(p0, p1,
                    new Color(1f, 0.38f + 0.34f * heat, 0.18f + 0.42f * heat, (0.56f + 0.32f * heat) * body * noise),
                    1.05f * t * body, true);
            }
        }
    }

    // The red gouge follows the exact same Path and Birth samples as the fire claw; Head is their exact inverse.
    private static float Head(int claw, float age)
    {
        float time = age - claw * 0.012f;
        if (time <= 0f) return 0f;
        if (time >= Sweep) return 1f;
        return 1f - Mathf.Pow(1f - time / Sweep, 1f / 1.45f);
    }

    private static float Taper(float u) => 0.08f + 0.92f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Clamp(u, 0f, 1f))), 0.75f);

    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    private void DrawWake(int claw)
    {
        for (int n = 0; n < Samples; n++)
        {
            float u = n / (float)(Samples - 1);
            float t = _age - Birth(claw, u);
            float seed = 4.21f * n + 9.37f * claw;
            float life = 0.26f + 0.14f * Hash(seed);
            if (t <= 0f || t >= life) continue;
            float f = t / life;
            float a = Mathf.Min(t * 74f, 1f) * (1f - f) * (1f - 0.45f * f);
            Vector2 basePos = Path(claw, u);
            Vector2 p = basePos + new Vector2(Mathf.Sin(seed + t * 17f) * 13f * f, -f * (16f + 20f * Hash(seed + 7f)));
            float r = (5.2f + 7f * Hash(seed + 3f)) * (0.75f + f * 0.40f);
            _canvas.DrawSoft(_soft, p, r * 1.42f, r * 1.60f, new Color(1f, 0.21f, 0.025f, 0.76f * a));
            _canvas.DrawSoft(_soft, p + Vector2.Up * 5f, r * 0.72f, r * 1.25f, DragonFireUtil.Ramp(0.16f + 0.57f * f, 0.69f * a));

            if (n % 3 != 1) continue;
            // Thin curling tongues and a few flying sparks continue upward after the tips are gone.
            Vector2 turn = p + new Vector2(Mathf.Sin(seed + t * 21f) * (5f + 6f * f), -r * (0.85f + f));
            Vector2 end = turn + new Vector2(Mathf.Cos(seed + t * 15f) * 7f, -r * (1.0f + f));
            _canvas.DrawLine(p, turn, new Color(1f, 0.32f, 0.052f, a * 0.66f), r * 0.39f, true);
            _canvas.DrawLine(turn, end, new Color(1f, 0.46f, 0.085f, a * 0.49f), r * 0.22f, true);
            Vector2 spark = basePos + new Vector2((11f + Hash(seed) * 35f) * f, -(22f + 32f * Hash(seed + 4f)) * f - 13f * f * f);
            _canvas.DrawCircle(spark, 1.2f + (1f - f) * 1.4f, new Color(1f, 0.73f, 0.31f, 0.88f * a), antialiased: true);
        }
    }

    private void DrawTip(int claw)
    {
        float time = _age - claw * 0.012f;
        if (time < 0f || time > Sweep + 0.052f) return;
        float u = 1f - Mathf.Pow(1f - Mathf.Clamp(time / Sweep, 0f, 1f), 1f / 1.45f);
        float a = Mathf.Clamp(time * 75f, 0f, 1f) * (1f - Mathf.Clamp((time - Sweep) / 0.052f, 0f, 1f));
        Vector2 p = Path(claw, u);
        Vector2 d = (Path(claw, u + 0.01f) - p).Normalized();
        Vector2 side = new(-d.Y, d.X);
        float size = claw == 1 ? 1.15f : 0.96f;
        _canvas.DrawSoft(_soft, p - d * 5f, 26f * size, 17f * size, new Color(1f, 0.24f, 0.027f, 0.89f * a));
        DrawHook(p, d, side, 1.28f * size, new Color(1f, 0.30f, 0.034f, 0.93f * a));
        DrawHook(p + d * 2f, d, side, size, new Color(1f, 0.72f, 0.22f, a));
        _canvas.DrawLine(p - d * (13f * size) - side * (2f * size), p + d * (9f * size),
            new Color(1f, 0.96f, 0.69f, a), 2.8f * size, true);
    }

    private void DrawHook(Vector2 p, Vector2 d, Vector2 s, float size, Color color)
    {
        _hook[0] = p + size * (-24f * d - 2f * s);
        _hook[1] = p + size * (-13f * d - 6f * s);
        _hook[2] = p + size * (3f * d - 4f * s);
        _hook[3] = p + size * (14f * d + 4f * s);
        _hook[4] = p + size * (-1f * d + 2f * s);
        _hook[5] = p + size * (-9f * d + 5f * s);
        _canvas.DrawColoredPolygon(_hook, color);
    }

    private static float Hash(float seed)
    {
        float value = Mathf.Sin(seed * 9.175f + 2.31f) * 1637.96f;
        return value - Mathf.Floor(value);
    }
}

using System;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace DragonbornMod.Core;

public partial class DragonbornVisuals
{
    internal static void PlayBreathCardImpact(Creature target)
    {
        try
        {
            var room = NCombatRoom.Instance;
            if (!target.IsAlive || room?.CombatVfxContainer is not { } host || !host.IsInsideTree()) return;
            var node = room.GetCreatureNode(target);
            if (node == null || !GodotObject.IsInstanceValid(node) || !node.IsInsideTree()) return;
            // Snapshot the position on the hit frame, before damage can remove the target node.
            var inv = host.GetGlobalTransform().AffineInverse();
            Vector2 at = inv * (node.GetGlobalTransform() * (Vector2.Up * 2f));
            var bounds = node.Hitbox.GetGlobalRect();
            float width = (inv * bounds.Position).DistanceTo(inv * (bounds.Position + Vector2.Right * bounds.Size.X));
            float radius = Mathf.Clamp(width * 0.52f + 12f, 50f, 120f);
            DragonbornLavaRing.Play(host, at, radius, duration: 1.76f, opening: 0.22f);
            host.AddChild(new DragonbornGroundFire
            {
                Name = "DragonBreathTargetGroundFire", Position = at, ZIndex = 11,
                RadiusX = radius * 0.90f, Duration = (float)GroundBurnDuration + 0.2f
            });
        }
        catch (Exception e)
        {
            // Presentation must never interrupt damage or status application.
            ModEntry.Logger.Warn("breath impact fx failed: " + e.Message);
        }
    }
}

/// <summary>Thin, uneven molten rock on the floor, not a ring attached to a creature.</summary>
internal sealed class DragonbornLavaRing
{
    private const int Sectors = 48;
    private readonly DragonbornFxCanvas _canvas = new() { Name = "DragonbornLavaRing", ZIndex = 1 };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Vector2[] _quad = new Vector2[4];
    private ColorRect _veins = null!;
    private ShaderMaterial _veinMat = null!;
    private readonly float _radius;
    private readonly float _duration;
    private readonly float _opening;
    private float _age;

    private DragonbornLavaRing(float radius, float duration, float opening)
    {
        _radius = radius;
        _duration = duration;
        _opening = opening;
    }

    internal static void Play(CanvasItem host, Vector2 localFloor, float radius, float duration, float opening)
    {
        var fx = new DragonbornLavaRing(radius, duration, opening);
        fx._canvas.Position = localFloor;
        fx._canvas.OnDraw = fx.Draw;
        // 叠加一层程序化流动熔脉，覆盖在原有熔岩碎岩环之上
        fx._veinMat = DragonFireUtil.NewLavaVeinsMaterial();
        float vw = radius * 2.90f;
        float vh = radius * 1.06f;
        fx._veins = new ColorRect
        {
            Position = new Vector2(-vw * 0.5f, -vh * 0.5f + 2f),
            Size = new Vector2(vw, vh),
            Color = Colors.White,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = fx._veinMat,
            Visible = false,
        };
        fx._canvas.AddChild(fx._veins);
        host.AddChild(fx._canvas);
        var tween = fx._canvas.CreateTween();
        tween.TweenMethod(Callable.From<float>(fx.Advance), 0f, duration, duration);
        tween.TweenCallback(Callable.From(fx.Release));
    }

    private void Advance(float time)
    {
        _age = time;
        if (_veinMat != null && _veins != null)
        {
            float open = Smooth(_age / _opening);
            float cooling = Smooth((_age / _duration - 0.44f) / 0.56f);
            float visible = Smooth(_age / 0.115f) * (1f - Smooth((_age / _duration - 0.64f) / 0.36f));
            float hot = 1f - cooling * 0.87f;
            _veins.Visible = visible > 0.004f;
            if (_veins.Visible)
            {
                _veinMat.SetShaderParameter("u_age", _age);
                _veinMat.SetShaderParameter("u_open", Mathf.Clamp(open, 0f, 1f));
                _veinMat.SetShaderParameter("u_hot", hot);
                _veinMat.SetShaderParameter("u_visible", visible);
            }
        }
        _canvas.QueueRedraw();
    }

    private void Release()
    {
        _canvas.OnDraw = null;
        _canvas.QueueFree();
    }

    private void Draw()
    {
        float open = Smooth(_age / _opening);
        float cooling = Smooth((_age / _duration - 0.44f) / 0.56f);
        float visible = Smooth(_age / 0.115f) * (1f - Smooth((_age / _duration - 0.64f) / 0.36f));
        if (visible <= 0.003f) return;
        float hot = 1f - cooling * 0.87f;
        float r = _radius * (0.46f + open * 0.54f);
        _canvas.DrawSoft(_soft, new Vector2(0f, 3f), r * 1.24f, r * 0.32f, new Color(0.92f, 0.18f, 0.017f, visible * hot * 0.48f));
        for (int i = 0; i < Sectors; i++)
        {
            float a = i * Mathf.Tau / Sectors;
            float b = (i + 1f) * Mathf.Tau / Sectors;
            float mid = (a + b) * 0.5f;
            float wave = (1f + Mathf.Sin(mid * 9f + 1.28f * Mathf.Sin(mid * 6f) - _age * 7.4f)) * 0.5f;
            float pulse = (1f + Mathf.Sin(mid * 17f - _age * 5.3f)) * 0.5f;
            var rock = new Color(0.25f + 0.32f * hot, 0.038f + 0.057f * hot, 0.015f, visible * 0.90f);
            Patch(a, b + 0.004f, r, -1.25f, 1.40f, rock);
            var molten = new Color(0.68f + 0.32f * hot, 0.095f + hot * (0.18f + 0.34f * wave),
                0.023f + 0.07f * wave * hot, visible * (0.58f + 0.28f * hot));
            Patch(a, b + 0.004f, r, -0.80f + 0.22f * wave, 0.69f + 0.17f * pulse, molten);
            if (hot * (wave + pulse * 0.32f) > 0.40f)
            {
                float line = -0.52f + pulse * 0.83f;
                Patch(a + 0.010f, b - 0.025f, r, line, line + 0.34f,
                    new Color(1f, 0.42f + 0.34f * wave, 0.08f + 0.10f * pulse, visible * hot * (0.43f + wave * 0.43f)));
            }
            if (i % 5 == 0 && hot > 0.3f)
            {
                Vector2 spill = Edge(mid, r, 1.42f + pulse * 0.86f);
                _canvas.DrawSoft(_soft, spill, 4f + pulse * 7f, 1.8f + pulse * 2.7f,
                    new Color(1f, 0.28f + 0.23f * pulse, 0.033f, 0.73f * hot * visible));
            }
        }
    }

    private void Patch(float a, float b, float r, float inner, float outer, Color color)
    {
        _quad[0] = Edge(a, r, outer);
        _quad[1] = Edge(b, r, outer);
        _quad[2] = Edge(b, r, inner);
        _quad[3] = Edge(a, r, inner);
        _canvas.DrawColoredPolygon(_quad, color);
    }

    private static Vector2 Edge(float angle, float r, float rim)
    {
        float ripple = Mathf.Sin(angle * 7f + 1.17f) * 0.064f + Mathf.Sin(angle * 13f - 0.32f) * 0.032f;
        float width = 0.15f + 0.041f * Mathf.Sin(angle * 5f + 1.2f);
        float distance = r * (0.94f + ripple + rim * width);
        return new Vector2(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * 0.235f);
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }
}

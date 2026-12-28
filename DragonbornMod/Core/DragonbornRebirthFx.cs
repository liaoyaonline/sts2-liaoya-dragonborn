using System;
using System.Collections.Generic;
using Godot;

namespace DragonbornMod.Core;

public partial class DragonbornVisuals
{
    private readonly record struct RebirthAnchor(string Bone, float X, float Y);

    private static readonly RebirthAnchor[] GroundAnchors =
    {
        new("torso", 303, 205), new("torso", 282, 347), new("head", 307, 95),
        new("arm_l", 133, 146), new("arm_r", 480, 216), new("leg_l", 176, 531),
        new("leg_r", 435, 518), new("tail_1", 82, 567)
    };
    private static readonly RebirthAnchor[] HybridAnchors =
    {
        new("torso", 318, 296), new("torso", 310, 385), new("head", 357, 177),
        new("arm_l", 196, 383), new("arm_r", 427, 412), new("leg_l", 254, 512),
        new("leg_r", 376, 489), new("wing_l", 154, 182), new("wing_r", 467, 252), new("tail_2", 297, 636)
    };
    private static readonly RebirthAnchor[] DragonAnchors =
    {
        new("neck", 467, 262), new("torso", 455, 347), new("head", 461, 106),
        new("fore_l", 380, 335), new("fore_r", 610, 394), new("hind_l", 269, 500),
        new("hind_r", 486, 502), new("wing_l", 200, 164), new("wing_r", 647, 165), new("tail_2", 127, 424)
    };

    private static Shader? _radiantRebirthShader;
    private const string RebirthShaderCode = """
        shader_type canvas_item;
        uniform float heat : hint_range(0.0, 1.0) = 0.0;
        varying vec4 vertex_tint;
        varying vec2 world_pos;

        void vertex() {
            vertex_tint = COLOR;
            world_pos = (MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy;
        }

        void fragment() {
            vec4 src = texture(TEXTURE, UV);
            float curl = sin(world_pos.x * 0.087 - TIME * 11.0 + sin(world_pos.y * 0.028) * 2.4);
            float flow = sin(world_pos.y * 0.064 + TIME * 16.0 + curl * 2.7) * 0.5 + 0.5;
            float seam = smoothstep(0.60, 0.96, flow) * (0.52 + 0.48 * abs(curl));
            float ember = smoothstep(0.06, 0.6, src.r - src.b * 0.70);
            vec3 flame = mix(vec3(1.0, 0.20, 0.045), vec3(1.0, 0.88, 0.53),
                clamp(0.14 + 0.57 * seam + 0.32 * ember, 0.0, 1.0));
            float amount = heat * (0.22 + 0.23 * ember + 0.30 * seam);
            COLOR = vec4(mix(src.rgb, flame, amount) * vertex_tint.rgb, src.a * vertex_tint.a);
        }
        """;

    private static float RebirthHeat(float time, float reveal)
    {
        float charge = 0.48f * Ease(0.05f, reveal - 0.035f, time) * (1f - Ease(reveal, reveal + 0.12f, time));
        float flash = 0.94f * Ease(reveal - 0.095f, reveal + 0.025f, time) * (1f - Ease(reveal + 0.05f, reveal + 0.45f, time));
        return Mathf.Clamp(charge + flash, 0f, 1f);
    }

    private void ApplyRebirthMaterial(float heat)
    {
        if (heat <= 0.001f)
        {
            if (!_rebirthMaterialApplied) return;
            _activeRig?.SetRebirthMaterial(null);
            if (_sprite != null) _sprite.Material = null;
            _rebirthMaterialApplied = false;
            return;
        }
        _radiantRebirthShader ??= new Shader { Code = RebirthShaderCode };
        _rebirthMaterial ??= new ShaderMaterial { Shader = _radiantRebirthShader };
        _rebirthMaterial.SetShaderParameter("heat", heat);
        if (_rebirthMaterialApplied) return;
        _activeRig?.SetRebirthMaterial(_rebirthMaterial);
        if (_sprite != null) _sprite.Material = _rebirthMaterial;
        _rebirthMaterialApplied = true;
    }

    private void AdvanceRebirth(float time, float reveal, float heat, bool heavy)
    {
        if (time < reveal - 0.20f || heat <= 0.001f) return;
        _rebirthBurst ??= new DragonbornRebirthBurst(this, heavy);
        var anchors = _stage == 0 ? GroundAnchors : _stage == 1 ? HybridAnchors : DragonAnchors;
        for (int i = 0; i < anchors.Length; ++i)
        {
            var a = anchors[i];
            if (AnchorGlobal(a.Bone, new Vector2(a.X, a.Y)) is { } point)
                _rebirthBurst.SetAnchor(i, _rebirthBurst.ToLocal(point));
        }
        _rebirthBurst.SetHeat(heat, anchors.Length);
        // The short outgoing packet, the reveal burst, then a weaker afterburst from the new form.
        if ((_rebirthPackets & 1) == 0 && time < reveal && time >= reveal - 0.13f)
        {
            _rebirthPackets |= 1;
            _rebirthBurst.Emit(anchors.Length, 2, 0.55f);
        }
        if ((_rebirthPackets & 2) == 0 && time >= reveal)
        {
            _rebirthPackets |= 2;
            _rebirthBurst.Emit(anchors.Length, heavy ? 8 : 6, 1f);
        }
        if ((_rebirthPackets & 4) == 0 && time >= reveal + 0.105f)
        {
            _rebirthPackets |= 4;
            _rebirthBurst.Emit(anchors.Length, heavy ? 4 : 3, 0.77f);
        }
        if (!heavy && _stage == 1)
        {
            if ((_rebirthPackets & 8) == 0 && time >= reveal + 0.16f)
            {
                _rebirthPackets |= 8;
                _rebirthBurst.EmitDrips(secondWave: false);
            }
            if ((_rebirthPackets & 16) == 0 && time >= reveal + 0.28f)
            {
                _rebirthPackets |= 16;
                _rebirthBurst.EmitDrips(secondWave: true);
            }
        }
    }
}

internal sealed class DragonbornRebirthBurst
{
    private readonly record struct Drop(Vector2 Position, Vector2 Velocity, float Birth, float Life, float Radius, float Seed, bool Drip = false);
    private readonly DragonbornFxCanvas _canvas = new() { Name = "RebirthLavaBurst", ZIndex = 23 };
    private readonly Vector2[] _anchors = new Vector2[10];
    private readonly List<Drop> _drops = new(144);
    private readonly RandomNumberGenerator _rng = new();
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly bool _heavy;
    private float _age, _heat, _heatUpdatedAt;
    private int _anchorCount;
    private const float Gravity = 685f;

    internal DragonbornRebirthBurst(Node2D owner, bool heavy)
    {
        _heavy = heavy;
        _canvas.OnDraw = Draw;
        owner.AddChild(_canvas);
        _rng.Seed = _canvas.GetInstanceId() * 104729UL;
        var tween = _canvas.CreateTween();
        tween.TweenMethod(Callable.From<float>(time => { _age = time; _canvas.QueueRedraw(); }), 0f, 1.57f, 1.57);
        tween.TweenCallback(Callable.From(Stop));
    }

    internal Vector2 ToLocal(Vector2 world) => _canvas.ToLocal(world);
    internal void SetAnchor(int i, Vector2 point) => _anchors[i] = point;
    internal void SetHeat(float heat, int count)
    {
        _heat = heat;
        _heatUpdatedAt = _age;
        _anchorCount = count;
    }

    internal void Emit(int count, int perAnchor, float force)
    {
        Vector2 chest = _anchors[0];
        for (int i = 0; i < count; i++)
        {
            Vector2 outwards = (_anchors[i] - chest).Normalized();
            for (int j = 0; j < perAnchor; j++)
            {
                float angle = _rng.RandfRange(0f, Mathf.Tau);
                Vector2 scatter = new(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 v = (outwards * 0.88f + scatter * 0.72f + Vector2.Up * 0.32f)
                    * (_heavy ? 1.10f : 1f) * force * _rng.RandfRange(95f, 240f);
                float r = j % 3 == 0 ? _rng.RandfRange(3.1f, 6f) : _rng.RandfRange(1.5f, 3.6f);
                _drops.Add(new Drop(_anchors[i] + scatter * 7f, v, _age + _rng.RandfRange(0f, 0.063f),
                    _rng.RandfRange(0.42f, 0.95f), r, _rng.Randf()));
            }
        }
    }

    internal void EmitDrips(bool secondWave)
    {
        // Chest, arms and legs, not the head. The second pass is sparser.
        for (int i = secondWave ? 1 : 0; i <= 6; i++)
        {
            if (i == 2 || (secondWave && i == 3)) continue;
            var start = _anchors[i] + new Vector2(_rng.RandfRange(-7f, 7f), 2f);
            var flow = new Vector2(Mathf.Clamp((start.X - _anchors[0].X) * 0.14f, -26f, 26f), _rng.RandfRange(48f, 83f));
            _drops.Add(new Drop(start, flow, _age + _rng.RandfRange(0f, 0.04f), 1.05f,
                _rng.RandfRange(3.0f, secondWave ? 5.0f : 6.3f), _rng.Randf(), Drip: true));
        }
    }

    private void Draw()
    {
        float glow = _heat * (1f - Mathf.Clamp((_age - _heatUpdatedAt) * 18f, 0f, 1f));
        if (glow > 0.015f)
        {
            for (int i = 0; i < _anchorCount; ++i)
            {
                var p = _anchors[i];
                float pulse = 0.76f + 0.24f * Mathf.Sin(i * 6.4f + _age * 46f);
                float size = (i < 2 ? 1.48f : 0.83f) * pulse * (_heavy ? 1.19f : 1f);
                _canvas.DrawSoft(_soft, p + Vector2.Up * 8f, 41f * size, 52f * size, new Color(1f, 0.24f, 0.025f, 0.49f * glow));
                _canvas.DrawSoft(_soft, p, 15f * size, 24f * size, new Color(1f, 0.65f, 0.18f, 0.70f * glow));
            }
        }

        foreach (var d in _drops)
        {
            float t = _age - d.Birth;
            if (t < 0f || t >= d.Life) continue;
            float a = Mathf.Clamp(t * 62f, 0f, 1f) * Mathf.Pow(1f - t / d.Life, 0.7f);
            float r = d.Radius * (1f - 0.42f * t / d.Life);
            Vector2 p = PositionAt(d, t);
            // The floor is fixed under the creature, not the visual pose. Finish with a small hot impact.
            if (p.Y >= -1f)
            {
                float touchdown = (-d.Velocity.Y + Mathf.Sqrt(d.Velocity.Y * d.Velocity.Y - 2f * Gravity * (d.Position.Y + 1f))) / Gravity;
                float after = t - touchdown;
                if (after >= 0f && after < 0.12f)
                    _canvas.DrawSoft(_soft, new Vector2(PositionAt(d, touchdown).X, -1f), r * (2f + after * 39f), r * 0.9f,
                        new Color(1f, 0.38f, 0.07f, a * (1f - after / 0.12f)));
                continue;
            }
            Vector2 tail = PositionAt(d, Mathf.Max(0f, t - (d.Drip ? 0.085f : 0.031f) - 0.026f * d.Seed));
            if (d.Drip)
            {
                _canvas.DrawLine(tail, p, new Color(0.73f, 0.12f, 0.021f, a * 0.85f), r * 1.85f, true);
                _canvas.DrawLine(tail.Lerp(p, 0.24f), p, new Color(1f, 0.53f, 0.1f, a * 0.72f), r * 0.72f, true);
            }
            else
                _canvas.DrawLine(tail, p, new Color(0.87f, 0.16f, 0.025f, a * 0.77f), Mathf.Max(1f, r * 1.20f), true);
            _canvas.DrawSoft(_soft, p, r * 3.1f, r * 3.1f, new Color(1f, 0.30f, 0.025f, 0.70f * a));
            _canvas.DrawCircle(p, r, new Color(0.91f, 0.20f, 0.026f, a), antialiased: true);
            _canvas.DrawCircle(p + Vector2.Up * r * 0.25f, r * 0.59f, new Color(1f, 0.77f, 0.32f, a), antialiased: true);
        }
    }

    private static Vector2 PositionAt(Drop d, float t) =>
        d.Position + d.Velocity * t + Vector2.Down * (Gravity * 0.5f * t * t);

    internal void Stop()
    {
        if (!GodotObject.IsInstanceValid(_canvas) || _canvas.IsQueuedForDeletion()) return;
        _canvas.OnDraw = null;
        _canvas.QueueFree();
    }
}

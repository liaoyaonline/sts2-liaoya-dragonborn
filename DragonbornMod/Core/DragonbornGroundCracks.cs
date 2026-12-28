using System;
using System.Collections.Generic;
using Godot;

namespace DragonbornMod.Core;

/// <summary>Ground fracture shared by the transient shockwave and the persistent scorch mark.</summary>
internal sealed class DragonbornGroundCracks
{
    private readonly List<Vector2[]> _rays = new(14);

    internal DragonbornGroundCracks(Vector2 origin, int seed)
    {
        for (int i = 0; i < 9; ++i)
        {
            float angle = i * Mathf.Tau / 9f + (Noise(seed + i * 3 + 1) - 0.5f) * 0.46f;
            float length = 46f + 62f * Noise(seed + i * 7 + 2);
            AddRay(origin, angle, length, seed + i * 13 + 5, 6);
            if (i % 2 != 0) continue;
            float side = Noise(seed + i * 11 + 9) < 0.5f ? -1f : 1f;
            float branchAngle = angle + side * (0.52f + 0.26f * Noise(seed + i * 17 + 3));
            Vector2 fork = origin + GroundDir(angle) * (length * (0.42f + 0.14f * Noise(seed + i * 19 + 4)));
            AddRay(fork, branchAngle, 22f + 26f * Noise(seed + i * 23 + 6), seed + i * 29 + 11, 4);
        }
    }

    private static Vector2 GroundDir(float angle) => new(Mathf.Cos(angle), Mathf.Sin(angle) * 0.40f);
    private static Vector2 GroundSide(float angle) => new(-Mathf.Sin(angle), Mathf.Cos(angle) * 0.40f);

    private void AddRay(Vector2 origin, float angle, float length, int salt, int points)
    {
        Vector2 dir = GroundDir(angle), side = GroundSide(angle);
        var pts = new Vector2[points];
        for (int s = 0; s < points; ++s)
        {
            float t = s / (float)(points - 1);
            float jag = s == 0 ? 0f : (Noise(salt + s * 11) - 0.5f) * 11.5f * (0.35f + 0.65f * t);
            pts[s] = origin + dir * (length * t) + side * jag;
        }
        _rays.Add(pts);
    }

    internal void Draw(CanvasItem canvas, float reach, Color rim, Color core, float rimWidth, float coreWidth)
    {
        if (reach <= 0.001f) return;
        foreach (var ray in _rays)
        {
            int segments = ray.Length - 1;
            for (int s = 0; s < segments; ++s)
            {
                float u = Mathf.Clamp(reach * segments - s, 0f, 1f);
                if (u <= 0f) break;
                Vector2 a = ray[s], b = ray[s].Lerp(ray[s + 1], u);
                canvas.DrawLine(a, b, rim, rimWidth, true);
                canvas.DrawLine(a, b, core, Mathf.Max(1f, coreWidth * (1f - 0.55f * s / segments)), true);
            }
        }
    }

    private static float Noise(int i)
    {
        float x = Mathf.Sin((i + 1) * 37.731f) * 1273.417f;
        return x - Mathf.Floor(x);
    }
}

using System;
using System.Collections.Generic;
using Godot;

namespace DragonbornMod.Core;

/// <summary>Static arena geometry shared by the descending jet, impact droplets and one ground pool.</summary>
internal readonly record struct DragonbornLavaSweepPath(
    float Direction, Vector2 Start, Vector2 End, float PoolLeft, float PoolRight, float Above, float Below)
{
    internal readonly record struct Foot(Vector2 At, float Radius);
    internal readonly record struct Slice(Vector2 At, float Above, float Below);

    /// <summary>飞龙掠空喷吐：地面路径从家位置(0)向右延伸到屏幕右缘，池子从起点向右铺开。</summary>
    internal static DragonbornLavaSweepPath BuildFlight(float startX, float rightX)
    {
        float endX = Mathf.Max(startX + 120f, rightX);
        return new DragonbornLavaSweepPath(1f, new Vector2(startX, 0f), new Vector2(endX, 0f),
            startX - 4f, endX, 44f, 54f);
    }

    internal static DragonbornLavaSweepPath Build(IReadOnlyList<Foot> feet)
    {
        float farRight = float.NegativeInfinity;
        float farLeft = float.PositiveInfinity;
        foreach (var foot in feet)
        {
            farRight = Mathf.Max(farRight, foot.At.X);
            farLeft = Mathf.Min(farLeft, foot.At.X);
        }
        float direction = feet.Count > 0 && farRight <= 1f && farLeft < -1f ? -1f : 1f;
        Vector2 end = new(435f, 0f);
        float firstX = float.PositiveInfinity;
        float firstY = 0f;
        float far = float.NegativeInfinity;
        foreach (var foot in feet)
        {
            float x = direction * foot.At.X;
            if (x > far)
            {
                far = x;
                end = new Vector2(x, foot.At.Y);
            }
            if (x > 0.5f && x < firstX)
            {
                firstX = x;
                firstY = foot.At.Y;
            }
        }

        float startX = Mathf.Min(222f, (float.IsFinite(firstX) ? firstX : Mathf.Max(0f, end.X)) * 0.53f);
        float startY = float.IsFinite(firstX) ? Mathf.Clamp(firstY * (startX / firstX), -23f, 23f) : 0f;
        Vector2 start = new(startX, startY);
        float left = start.X, right = Mathf.Max(start.X + 2f, end.X);
        float above = 36f, below = 45f;
        foreach (var foot in feet)
        {
            float x = foot.At.X * direction;
            float pad = foot.Radius * 0.27f + 24f;
            float floorL = FloorAt(start, end, x - foot.Radius);
            float floorR = FloorAt(start, end, x + foot.Radius);
            above = Mathf.Max(above, pad + Mathf.Max(floorL, floorR) - foot.At.Y);
            below = Mathf.Max(below, pad + foot.At.Y - Mathf.Min(floorL, floorR));
            left = Mathf.Min(left, x - foot.Radius - 8f);
            right = Mathf.Max(right, x + foot.Radius + 8f);
        }
        return new DragonbornLavaSweepPath(direction, start, end, left, right, above, below);
    }

    internal Vector2 Impact(float progress)
    {
        Vector2 p = Start.Lerp(End, progress);
        return new Vector2(p.X * Direction, p.Y);
    }

    internal Slice PoolSlice(float progress, float u)
    {
        const float capNear = 47f, capFar = 66f;
        float front = Mathf.Lerp(Start.X, End.X, progress);
        float swell = Mathf.SmoothStep(0.88f, 1f, progress);
        float wetRight = Mathf.Max(PoolLeft + 2f, Mathf.Lerp(front + 12f, PoolRight, swell));
        float x = Mathf.Lerp(PoolLeft - capNear, wetRight + capFar, u);
        float cap = Mathf.Clamp(Mathf.Min((x - PoolLeft + capNear) / capNear, (wetRight + capFar - x) / capFar), 0f, 1f);
        float rounded = Mathf.Sqrt(cap * (2f - cap));
        return new Slice(new Vector2(x * Direction, FloorAt(Start, End, x)),
            Above * rounded, Below * rounded);
    }

    private static float FloorAt(Vector2 start, Vector2 end, float x) => Mathf.Abs(end.X - start.X) < 0.001f
        ? end.Y : Mathf.Lerp(start.Y, end.Y, Mathf.Clamp((x - start.X) / (end.X - start.X), 0f, 1f));
}

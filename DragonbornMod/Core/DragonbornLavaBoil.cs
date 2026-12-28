using Godot;

namespace DragonbornMod.Core;

/// <summary>Deterministic rolling-boil sites, bubble cycles and splash ballistics for the ground lava pool.</summary>
internal static class DragonbornLavaBoil
{
    internal const int SiteCount = 24;
    internal const int BigStart = 20;
    internal const float SwellShare = 0.56f;

    internal readonly record struct Site(float Q, float V, float Period, float Phase, float Radius, int Seed, bool Big);

    internal static Site GetSite(int i)
    {
        bool big = i >= BigStart;
        int seed = i * 97 + 131;
        float q = 0.05f + 0.90f * Fract(0.372f * i + 0.63f * Noise(seed + 1) + 0.11f);
        float v = 0.16f + 0.68f * Noise(seed + 2);
        float period = big ? 2.1f + 0.8f * Noise(seed + 3) : 1.05f + 0.45f * Noise(seed + 4);
        float phase = Fract(0.618034f * i + 0.13f * Noise(seed + 5));
        float radius = big ? 7.5f + 3.5f * Noise(seed + 6) : 2.6f + 2.6f * Noise(seed + 7);
        return new Site(q, v, period, phase, radius, seed, big);
    }

    internal static float Cycle(in Site site, float age) => Fract(age / site.Period + site.Phase);

    internal static bool TryLocate(in DragonbornLavaSweepPath path, float u, float open, in Site site, out Vector2 at, out float scale)
    {
        at = default;
        scale = 1f;
        if (u <= 0.02f || open <= 0.01f) return false;
        Vector2 target = path.PoolSlice(1f, site.Q).At;
        var lo = path.PoolSlice(u, 0f);
        var hi = path.PoolSlice(u, 1f);
        float left = Mathf.Min(lo.At.X, hi.At.X), right = Mathf.Max(lo.At.X, hi.At.X);
        float inset = 14f + site.Radius;
        if (right - left < inset * 2f || target.X < left + inset || target.X > right - inset) return false;
        float span = hi.At.X - lo.At.X;
        if (Mathf.Abs(span) < 0.001f) return false;
        float t = (target.X - lo.At.X) / span;
        var slice = path.PoolSlice(u, t);
        at = new Vector2(target.X, slice.At.Y + Mathf.Lerp(-slice.Above, slice.Below, site.V) * 0.74f * open);
        scale = Mathf.Clamp(0.80f + 0.30f * (slice.Above + slice.Below) / 90f * open, 0.80f, 1.35f);
        return true;
    }

    internal static bool TryDroplet(float xDir, float popSeconds, float bigFactor, int seed, int k, float elapsed,
        out Vector2 offset, out Vector2 tailOffset, out float radius, out float fade)
    {
        offset = default;
        tailOffset = default;
        radius = 0f;
        fade = 0f;
        float delay = 0.055f * Noise(seed + k * 3 + 41);
        float t = elapsed - delay;
        if (t < 0f) return false;
        float life = popSeconds - delay;
        if (life <= 0.02f) return false;
        const float g = 310f;
        float vy = -(48f + 60f * Noise(seed + k * 7 + 43)) * bigFactor;
        float vx = xDir * (20f + 48f * Noise(seed + k * 11 + 47)) + (Noise(seed + k * 13 + 53) - 0.5f) * 30f;
        float end = Mathf.Min(-2f * vy / g, life);
        if (t >= end) return false;
        offset = new Vector2(vx * t, vy * t + 0.5f * g * t * t);
        float tt = Mathf.Max(0f, t - 0.030f);
        tailOffset = new Vector2(vx * tt, vy * tt + 0.5f * g * tt * tt);
        radius = (1.45f + 2.35f * Noise(seed + k * 23 + 61)) * bigFactor;
        fade = 1f - Smooth((t - end * 0.68f) / (end * 0.32f));
        return true;
    }

    private static float Fract(float x) => x - Mathf.Floor(x);
    private static float Noise(int i) => Fract(Mathf.Sin((i + 1) * 37.731f) * 1273.417f);
    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }
}

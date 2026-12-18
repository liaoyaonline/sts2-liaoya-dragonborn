using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using DragonbornMod.Cards;

namespace DragonbornMod.Core;

/// <summary>
/// 财宝卡专属卡面：读取怪物自身的 Spine 图集纹理，自动裁出最大的不透明怪物部件，
/// 合成到按财宝主题着色的卡面底板上，并缓存为 ImageTexture。
/// </summary>
public static class DragonTreasureArt
{
    private const int Size = 384;
    private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

    public static Texture2D? GetPortrait(string monsterEntry, TreasureTheme theme)
    {
        if (Cache.TryGetValue(monsterEntry, out var cached) && GodotObject.IsInstanceValid(cached))
            return cached;

        try
        {
            if (!TreasureArtRegistry.MonsterTexture.TryGetValue(monsterEntry, out var relPath))
                return null;

            string path = "res://" + relPath;
            if (!ResourceLoader.Exists(path))
                return null;

            var source = ResourceLoader.Load<Texture2D>(path);
            if (source == null || !GodotObject.IsInstanceValid(source))
                return null;

            var img = source.GetImage();
            if (img == null || img.IsEmpty())
                return null;

            if (img.IsCompressed()) img.Decompress();
            img.Convert(Image.Format.Rgba8);

            int maxDim = Math.Max(img.GetWidth(), img.GetHeight());
            if (maxDim > 512)
            {
                float s = 512f / maxDim;
                img.Resize(Math.Max(1, (int)(img.GetWidth() * s)), Math.Max(1, (int)(img.GetHeight() * s)), Image.Interpolation.Lanczos);
            }

            var bbox = LargestOpaqueRegion(img);
            Image crop = (bbox.Size.X > 2 && bbox.Size.Y > 2) ? img.GetRegion(bbox) : img;
            if (crop == null || crop.IsEmpty())
                return null;

            var canvas = BuildBackground(theme);
            if (canvas == null)
                return null;

            int maxW = Size - 52;
            int maxH = Size - 68;
            float scale = Math.Min((float)maxW / crop.GetWidth(), (float)maxH / crop.GetHeight());
            int nw = Math.Max(1, (int)Math.Round(crop.GetWidth() * scale));
            int nh = Math.Max(1, (int)Math.Round(crop.GetHeight() * scale));
            if (nw != crop.GetWidth() || nh != crop.GetHeight())
                crop.Resize(nw, nh, Image.Interpolation.Lanczos);

            int dx = (Size - nw) / 2;
            int dy = (Size - nh) / 2;
            canvas.BlendRect(crop, new Rect2I(0, 0, nw, nh), new Vector2I(dx, dy));

            var (_, _, accent) = Palette(theme);
            Color frame = accent;
            frame.A = 0.92f;
            int border = 8;
            canvas.FillRect(new Rect2I(0, 0, Size, border), frame);
            canvas.FillRect(new Rect2I(0, Size - border, Size, border), frame);
            canvas.FillRect(new Rect2I(0, 0, border, Size), frame);
            canvas.FillRect(new Rect2I(Size - border, 0, border, Size), frame);
            // 四角金属钉
            Color stud = accent.Lightened(0.35f);
            foreach (int cx in new[] { 10, Size - 28 })
            foreach (int cy in new[] { 10, Size - 28 })
                canvas.FillRect(new Rect2I(cx, cy, 18, 18), stud);

            var texture = ImageTexture.CreateFromImage(canvas);
            if (texture == null) return null;
            Cache[monsterEntry] = texture;
            return texture;
        }
        catch (Exception e)
        {
            Log.Warn($"[DragonbornMod] treasure art failed for {monsterEntry}: {e.Message}");
            return null;
        }
    }

    private static Image? BuildBackground(TreasureTheme theme)
    {
        var (top, bottom, accent) = Palette(theme);
        byte[] data = new byte[Size * Size * 4];
        int i = 0;
        for (int y = 0; y < Size; y++)
        {
            float t = y / (float)(Size - 1);
            Color row = top.Lerp(bottom, t);
            for (int x = 0; x < Size; x++)
            {
                float dx = (x - Size * 0.5f) / (Size * 0.58f);
                float dy = (y - Size * 0.5f) / (Size * 0.58f);
                float glow = Math.Max(0f, 1f - (dx * dx + dy * dy));
                Color c = row.Lerp(accent, glow * 0.24f);
                // 轻微斜向纹理
                int stripe = ((x + y) & 31) < 2 ? 1 : 0;
                float shade = 1f - stripe * 0.05f;
                data[i++] = ToByte(c.R * shade);
                data[i++] = ToByte(c.G * shade);
                data[i++] = ToByte(c.B * shade);
                data[i++] = 255;
            }
        }
        return Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, data);
    }

    private static byte ToByte(float v) => (byte)Math.Clamp((int)(v * 255f), 0, 255);

    private static Rect2I LargestOpaqueRegion(Image img)
    {
        int w = img.GetWidth();
        int h = img.GetHeight();
        int n = w * h;
        byte[] data = img.GetData();
        if (data == null || data.Length < n * 4)
            return new Rect2I(0, 0, 0, 0);

        var visited = new bool[n];
        var stack = new int[n];
        int bestArea = 0, bestX0 = 0, bestY0 = 0, bestX1 = 0, bestY1 = 0;

        for (int seed = 0; seed < n; seed++)
        {
            if (visited[seed]) continue;
            if (data[seed * 4 + 3] <= 24) continue;

            int sp = 0;
            stack[sp++] = seed;
            visited[seed] = true;
            int area = 0, minX = w, minY = h, maxX = 0, maxY = 0;

            while (sp > 0)
            {
                int p = stack[--sp];
                int x = p % w;
                int y = p / w;
                area++;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;

                if (x > 0) Push(p - 1);
                if (x + 1 < w) Push(p + 1);
                if (y > 0) Push(p - w);
                if (y + 1 < h) Push(p + w);
            }

            if (area > bestArea)
            {
                bestArea = area;
                bestX0 = minX; bestY0 = minY; bestX1 = maxX; bestY1 = maxY;
            }

            void Push(int q)
            {
                if (visited[q]) return;
                visited[q] = true;
                if (data[q * 4 + 3] > 24) stack[sp++] = q;
            }
        }

        if (bestArea == 0)
            return new Rect2I(0, 0, 0, 0);

        int bw = bestX1 - bestX0 + 1;
        int bh = bestY1 - bestY0 + 1;
        int pad = Math.Max(4, Math.Max(bw, bh) / 12);
        int x0 = Math.Max(0, bestX0 - pad);
        int y0 = Math.Max(0, bestY0 - pad);
        int x1 = Math.Min(w - 1, bestX1 + pad);
        int y1 = Math.Min(h - 1, bestY1 + pad);
        return new Rect2I(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    private static (Color top, Color bottom, Color accent) Palette(TreasureTheme theme) => theme switch
    {
        TreasureTheme.FANG => (new Color(0.20f, 0.05f, 0.05f), new Color(0.46f, 0.12f, 0.08f), new Color(1.00f, 0.55f, 0.22f)),
        TreasureTheme.CORRODE => (new Color(0.06f, 0.16f, 0.08f), new Color(0.18f, 0.34f, 0.12f), new Color(0.62f, 0.92f, 0.28f)),
        TreasureTheme.SWARM => (new Color(0.22f, 0.14f, 0.04f), new Color(0.44f, 0.30f, 0.08f), new Color(1.00f, 0.78f, 0.28f)),
        TreasureTheme.PLUNDER => (new Color(0.18f, 0.12f, 0.04f), new Color(0.42f, 0.30f, 0.08f), new Color(1.00f, 0.84f, 0.30f)),
        TreasureTheme.RITE => (new Color(0.12f, 0.05f, 0.20f), new Color(0.28f, 0.12f, 0.42f), new Color(0.80f, 0.45f, 1.00f)),
        TreasureTheme.CARAPACE => (new Color(0.08f, 0.11f, 0.16f), new Color(0.20f, 0.28f, 0.36f), new Color(0.62f, 0.82f, 0.95f)),
        TreasureTheme.WINGS => (new Color(0.05f, 0.14f, 0.20f), new Color(0.12f, 0.34f, 0.44f), new Color(0.55f, 0.90f, 1.00f)),
        TreasureTheme.SHADE => (new Color(0.08f, 0.05f, 0.16f), new Color(0.20f, 0.14f, 0.36f), new Color(0.62f, 0.55f, 1.00f)),
        TreasureTheme.DETONATE => (new Color(0.22f, 0.05f, 0.02f), new Color(0.50f, 0.16f, 0.04f), new Color(1.00f, 0.50f, 0.16f)),
        TreasureTheme.CRYSTAL => (new Color(0.04f, 0.14f, 0.18f), new Color(0.10f, 0.34f, 0.40f), new Color(0.40f, 0.95f, 0.95f)),
        TreasureTheme.THORNS => (new Color(0.05f, 0.14f, 0.06f), new Color(0.14f, 0.30f, 0.12f), new Color(0.55f, 0.85f, 0.35f)),
        TreasureTheme.REGALIA => (new Color(0.20f, 0.03f, 0.06f), new Color(0.46f, 0.08f, 0.10f), new Color(1.00f, 0.75f, 0.25f)),
        TreasureTheme.SIEGE => (new Color(0.10f, 0.11f, 0.13f), new Color(0.26f, 0.28f, 0.32f), new Color(0.82f, 0.86f, 0.92f)),
        TreasureTheme.VITAL => (new Color(0.04f, 0.16f, 0.08f), new Color(0.14f, 0.38f, 0.18f), new Color(0.65f, 1.00f, 0.45f)),
        TreasureTheme.HOURGLASS => (new Color(0.08f, 0.10f, 0.18f), new Color(0.20f, 0.26f, 0.42f), new Color(0.75f, 0.85f, 1.00f)),
        TreasureTheme.HEX => (new Color(0.12f, 0.03f, 0.14f), new Color(0.32f, 0.08f, 0.32f), new Color(0.95f, 0.40f, 0.85f)),
        _ => (new Color(0.12f, 0.08f, 0.08f), new Color(0.30f, 0.16f, 0.12f), new Color(1.00f, 0.70f, 0.35f))
    };
}

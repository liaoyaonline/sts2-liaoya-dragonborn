using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Logging;

namespace DragonbornMod.Core;

/// <summary>
/// 财宝卡专属卡面：读取怪物自身的 Spine 图集纹理，自动裁出最大的不透明怪物部件，
/// 合成到对应红龙军团背景上，并缓存为 ImageTexture。
/// </summary>
public static class DragonTreasureArt
{
    private const int Size = 384;
    private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

    public static Texture2D? GetPortrait(string monsterEntry)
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

            using var canvas = ComposePortrait(crop, monsterEntry);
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

    internal static Image ComposePortrait(Image crop, string? monsterEntry = null)
    {
        var canvas = Image.CreateEmpty(Size, Size, false, Image.Format.Rgba8);
        canvas.Fill(new Color(0f, 0f, 0f, 0f));
        using var background = LoadBackground(monsterEntry);
        if (background != null)
            canvas.BlitRect(background, new Rect2I(0, 0, Size, Size), Vector2I.Zero);

        float scale = Math.Min((float)(Size - 52) / crop.GetWidth(), (float)(Size - 68) / crop.GetHeight());
        int nw = Math.Max(1, (int)Math.Round(crop.GetWidth() * scale));
        int nh = Math.Max(1, (int)Math.Round(crop.GetHeight() * scale));
        if (nw != crop.GetWidth() || nh != crop.GetHeight())
            crop.Resize(nw, nh, Image.Interpolation.Lanczos);
        var destination = new Vector2I((Size - nw) / 2, (Size - nh) / 2);
        if (background == null)
        {
            canvas.BlitRect(crop, new Rect2I(0, 0, nw, nh), destination);
            return canvas;
        }
        CompositeOver(canvas, crop, destination);
        return canvas;
    }

    private static Image? LoadBackground(string? monsterEntry)
    {
        if (string.IsNullOrWhiteSpace(monsterEntry)) return null;
        Texture2D? texture = DragonArt.Load("treasure_bg/" + monsterEntry);
        if (texture == null || !GodotObject.IsInstanceValid(texture)) return null;
        Image? image = texture.GetImage();
        if (image == null || image.IsEmpty()) return null;
        if (image.IsCompressed() && image.Decompress() != Error.Ok) return null;
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        if (image.GetWidth() != Size || image.GetHeight() != Size)
            image.Resize(Size, Size, Image.Interpolation.Lanczos);
        if (image.GetWidth() != Size || image.GetHeight() != Size)
        {
            image.Dispose();
            return null;
        }
        return image;
    }

    // The monster stays a separate upper layer: its opaque pixels are copied verbatim
    // and only its partially transparent silhouette edge blends over the backdrop.
    private static void CompositeOver(Image canvas, Image sprite, Vector2I destination)
    {
        int sw = sprite.GetWidth();
        int sh = sprite.GetHeight();
        byte[] src = sprite.GetData();
        byte[] dst = canvas.GetData();
        if (src.Length < sw * sh * 4 || dst.Length < Size * Size * 4)
            throw new InvalidOperationException("unexpected portrait pixel buffer");
        for (int y = 0; y < sh; y++)
        {
            for (int x = 0; x < sw; x++)
            {
                int si = (y * sw + x) * 4;
                int alpha = src[si + 3];
                if (alpha == 0) continue;
                int di = ((destination.Y + y) * Size + destination.X + x) * 4;
                if (alpha == 255)
                {
                    dst[di] = src[si];
                    dst[di + 1] = src[si + 1];
                    dst[di + 2] = src[si + 2];
                }
                else
                {
                    int inv = 255 - alpha;
                    dst[di] = (byte)((src[si] * alpha + dst[di] * inv + 127) / 255);
                    dst[di + 1] = (byte)((src[si + 1] * alpha + dst[di + 1] * inv + 127) / 255);
                    dst[di + 2] = (byte)((src[si + 2] * alpha + dst[di + 2] * inv + 127) / 255);
                }
                dst[di + 3] = 255;
            }
        }
        canvas.SetData(Size, Size, false, Image.Format.Rgba8, dst);
    }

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
}

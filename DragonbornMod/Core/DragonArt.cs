using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Godot;

namespace DragonbornMod.Core;

/// <summary>运行时从 mod 目录 art/ 读取 PNG 并缓存为 Godot 贴图（不依赖 PCK/导入资产）。</summary>
public static class DragonArt
{
    private static string? _artRoot;
    private static readonly Dictionary<string, Texture2D?> Cache = new Dictionary<string, Texture2D?>(StringComparer.OrdinalIgnoreCase);

    private static string? ArtRoot
    {
        get
        {
            if (_artRoot != null) return _artRoot;
            try
            {
                string asm = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(asm))
                {
                    string? dir = Path.GetDirectoryName(asm);
                    if (dir != null)
                    {
                        string p = Path.Combine(dir, "art");
                        if (Directory.Exists(p))
                        {
                            _artRoot = p;
                            return p;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                ModEntry.Logger.Error("art root lookup failed: " + e.Message);
            }
            return null;
        }
    }

    /// <summary>静默检查 art/ 下是否存在对应 PNG/WebP（不写日志、不缓存）。</summary>
    public static bool Exists(string relative)
    {
        try
        {
            string? root = ArtRoot;
            if (root == null) return false;
            string stem = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(stem + ".png") || File.Exists(stem + ".webp");
        }
        catch
        {
            return false;
        }
    }

    public static Texture2D? Load(string relative, bool mipmaps = false)
    {
        string key = mipmaps ? relative + "#mip" : relative;
        if (Cache.TryGetValue(key, out var cached)) return cached;
        Texture2D? tex = null;
        try
        {
            string? root = ArtRoot;
            if (root != null)
            {
                string stem = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
                string png = stem + ".png";
                string webp = stem + ".webp";
                var img = new Image();
                Error err = Error.Failed;
                if (File.Exists(png))
                {
                    err = img.LoadPngFromBuffer(File.ReadAllBytes(png));
                }
                else if (File.Exists(webp))
                {
                    err = img.LoadWebpFromBuffer(File.ReadAllBytes(webp));
                }
                if (err == Error.Ok)
                {
                    if (mipmaps) img.GenerateMipmaps();
                    tex = ImageTexture.CreateFromImage(img);
                }
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Error($"failed to load art '{relative}': {e.Message}");
        }
        if (tex == null) ModEntry.Logger.Warn("missing art: " + relative);
        Cache[key] = tex;
        return tex;
    }

    private static readonly string[] FrameAnimPrefixes =
    {
        "characters/fly/", "characters/fly_cast/", "characters/fly_claw/", "characters/fly_defend/",
        "characters/guard/", "characters/guard_claw/", "characters/guard_breath/",
        "characters/flight/", "characters/land/"
    };

    /// <summary>丢弃已缓存的帧动画贴图（关闭 3D 帧动画开关时调用，回收当次会话的显存占用）。</summary>
    public static int PurgeFrameAnimCache()
    {
        int removed = 0;
        try
        {
            foreach (string key in new List<string>(Cache.Keys))
            {
                foreach (string p in FrameAnimPrefixes)
                {
                    if (key.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                    {
                        Cache.Remove(key);
                        removed++;
                        break;
                    }
                }
            }
            if (removed > 0) ModEntry.Logger.Info($"frame anim cache purged: {removed}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("frame anim cache purge failed: " + e.Message);
        }
        return removed;
    }
}

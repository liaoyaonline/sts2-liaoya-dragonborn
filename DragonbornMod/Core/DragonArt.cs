using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Logging;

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
                Log.Error("[DragonbornMod] art root lookup failed: " + e.Message);
            }
            return null;
        }
    }

    public static Texture2D? Load(string relative)
    {
        if (Cache.TryGetValue(relative, out var cached)) return cached;
        Texture2D? tex = null;
        try
        {
            string? root = ArtRoot;
            if (root != null)
            {
                string file = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar) + ".png");
                if (File.Exists(file))
                {
                    byte[] bytes = File.ReadAllBytes(file);
                    var img = new Image();
                    Error err = img.LoadPngFromBuffer(bytes);
                    if (err == Error.Ok) tex = ImageTexture.CreateFromImage(img);
                }
            }
        }
        catch (Exception e)
        {
            Log.Error($"[DragonbornMod] failed to load art '{relative}': {e.Message}");
        }
        if (tex == null) Log.Warn("[DragonbornMod] missing art: " + relative);
        Cache[relative] = tex;
        return tex;
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔 mod 设置：开启/关闭龙裔卡牌音效、台词文字气泡、第三形态格挡特效与格挡条皮肤、3D 帧动画。
/// 保存在 mod 目录的 voice_settings.json（与旧版字段兼容），只被龙裔 mod 自身代码读取，不影响原版与其他 mod。
/// </summary>
public static class DragonbornSettings
{
    private sealed class Data
    {
        [JsonPropertyName("voice_audio")] public bool? VoiceAudio { get; set; }
        [JsonPropertyName("text_fx")] public bool? TextFx { get; set; }
        [JsonPropertyName("subtitles")] public bool? Subtitles { get; set; }
        [JsonPropertyName("block_skin")] public bool? BlockSkin { get; set; }
        [JsonPropertyName("frame_anim")] public bool? FrameAnim { get; set; }
        [JsonPropertyName("volume")] public float? Volume { get; set; }
        [JsonPropertyName("min_interval_seconds")] public float? MinIntervalSeconds { get; set; }
    }

    private static bool _loaded;
    private static bool _voiceAudio = false;
    private static bool _textFx = true;
    private static bool _blockSkin = true;
    private static bool _frameAnim = true;
    private static float _volume = 1f;
    private static double _minIntervalSeconds = 1.0;

    /// <summary>龙裔卡牌音效（voice_attack / voice_defense）开关。</summary>
    public static bool VoiceAudioEnabled { get { EnsureLoaded(); return _voiceAudio; } }

    /// <summary>龙裔角色台词文字气泡开关（攻击/防御时头顶文字）。</summary>
    public static bool TextFxEnabled { get { EnsureLoaded(); return _textFx; } }

    /// <summary>龙裔第三形态格挡特效与格挡条皮肤开关（默认开启；关闭时三形态全部恢复原版）。</summary>
    public static bool BlockSkinEnabled { get { EnsureLoaded(); return _blockSkin; } }

    /// <summary>3D 帧动画开关（默认开启；关闭后红龙魔与第三形态变身全部改用原有 2D 骨骼动画，不加载任何帧序列贴图）。</summary>
    public static bool FrameAnimEnabled { get { EnsureLoaded(); return _frameAnim; } }

    public static float Volume { get { EnsureLoaded(); return _volume; } }

    public static double MinIntervalSeconds { get { EnsureLoaded(); return _minIntervalSeconds; } }

    public static void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            string? path = ConfigPath();
            if (path == null || !File.Exists(path)) return;
            var d = JsonSerializer.Deserialize<Data>(File.ReadAllText(path));
            if (d == null) return;
            if (d.VoiceAudio.HasValue) _voiceAudio = d.VoiceAudio.Value;
            if (d.TextFx.HasValue) _textFx = d.TextFx.Value;
            else if (d.Subtitles.HasValue) _textFx = d.Subtitles.Value;
            if (d.BlockSkin.HasValue) _blockSkin = d.BlockSkin.Value;
            if (d.FrameAnim.HasValue) _frameAnim = d.FrameAnim.Value;
            if (d.Volume.HasValue) _volume = Math.Clamp(d.Volume.Value, 0f, 2f);
            if (d.MinIntervalSeconds.HasValue) _minIntervalSeconds = Math.Clamp(d.MinIntervalSeconds.Value, 0.0, 10.0);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("voice_settings.json invalid, using defaults: " + e.Message);
        }
    }

    public static void SetVoiceAudio(bool enabled)
    {
        EnsureLoaded();
        _voiceAudio = enabled;
        Save();
    }

    public static void SetTextFx(bool enabled)
    {
        EnsureLoaded();
        _textFx = enabled;
        Save();
    }

    public static void SetBlockSkin(bool enabled)
    {
        EnsureLoaded();
        _blockSkin = enabled;
        Save();
    }

    public static void SetFrameAnim(bool enabled)
    {
        EnsureLoaded();
        _frameAnim = enabled;
        Save();
    }

    private static string? ConfigPath()
    {
        try
        {
            string asm = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrEmpty(asm)) return null;
            string? dir = Path.GetDirectoryName(asm);
            return dir == null ? null : Path.Combine(dir, "voice_settings.json");
        }
        catch
        {
            return null;
        }
    }

    private static void Save()
    {
        try
        {
            string? path = ConfigPath();
            if (path == null) return;
            var d = new Data
            {
                VoiceAudio = _voiceAudio,
                TextFx = _textFx,
                Subtitles = _textFx,
                BlockSkin = _blockSkin,
                FrameAnim = _frameAnim,
                Volume = _volume,
                MinIntervalSeconds = (float)_minIntervalSeconds
            };
            var options = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(path, JsonSerializer.Serialize(d, options));
            ModEntry.Logger.Info($"settings saved: voice_audio={_voiceAudio}, text_fx={_textFx}, block_skin={_blockSkin}, frame_anim={_frameAnim}");
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("settings save failed: " + e.Message);
        }
    }
}

using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Saves;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔战斗台词：显示字幕气泡，并在存在对应语音文件时按游戏音效音量播放。
/// 语音文件可选，放在 mod 目录 art/audio/voice_attack.(wav|ogg|mp3) 与 voice_defense.(wav|ogg|mp3)；
/// 缺失时只显示字幕，不报错。可选配置文件 mod 目录 voice_settings.json。
/// </summary>
public static class DragonbornVoice
{
    public const string AttackLine = "去死吧，虫子！！！";
    public const string DefenseLine = "你们的伤害不值一提！！";

    private sealed class VoiceConfig
    {
        [JsonPropertyName("subtitles")] public bool? Subtitles { get; set; }
        [JsonPropertyName("volume")] public float? Volume { get; set; }
        [JsonPropertyName("min_interval_seconds")] public float? MinIntervalSeconds { get; set; }
    }

    private static bool _loaded;
    private static bool _subtitles = true;
    private static float _volume = 1f;
    private static double _minIntervalSeconds = 1.0;

    public static double MinIntervalSeconds
    {
        get
        {
            EnsureConfig();
            return _minIntervalSeconds;
        }
    }

    private static void EnsureConfig()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            string? dir = ModDirectory();
            if (dir == null) return;
            string path = Path.Combine(dir, "voice_settings.json");
            if (!File.Exists(path)) return;
            var cfg = JsonSerializer.Deserialize<VoiceConfig>(File.ReadAllText(path));
            if (cfg == null) return;
            if (cfg.Subtitles.HasValue) _subtitles = cfg.Subtitles.Value;
            if (cfg.Volume.HasValue) _volume = Math.Clamp(cfg.Volume.Value, 0f, 2f);
            if (cfg.MinIntervalSeconds.HasValue) _minIntervalSeconds = Math.Clamp(cfg.MinIntervalSeconds.Value, 0.0, 10.0);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] voice_settings.json invalid, using defaults: " + e.Message);
        }
    }

    private static string? ModDirectory()
    {
        try
        {
            string asm = Assembly.GetExecutingAssembly().Location;
            return string.IsNullOrEmpty(asm) ? null : Path.GetDirectoryName(asm);
        }
        catch
        {
            return null;
        }
    }

    public static void PlayLine(Creature? speaker, bool attack)
    {
        if (speaker == null || !speaker.IsAlive) return;
        string text = attack ? AttackLine : DefenseLine;
        EnsureConfig();

        if (_subtitles)
        {
            try
            {
                var bubble = NSpeechBubbleVfx.Create(text, speaker, 2.2, VfxColor.Red);
                if (bubble != null)
                {
                    NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(bubble);
                }
                else
                {
                    var fallback = NThoughtBubbleVfx.Create(text, speaker, 2.2);
                    if (fallback != null)
                        NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(fallback);
                }
            }
            catch (Exception e)
            {
                Log.Warn("[DragonbornMod] voice subtitle failed: " + e.Message);
            }
        }

        TryPlayAudio(attack ? "voice_attack" : "voice_defense");
    }

    private static void TryPlayAudio(string baseName)
    {
        try
        {
            if (_volume <= 0.001f) return;
            string? dir = ModDirectory();
            if (dir == null) return;
            string audioDir = Path.Combine(dir, "art", "audio");
            if (!Directory.Exists(audioDir)) return;

            string? file = null;
            foreach (string ext in new[] { ".wav", ".ogg", ".mp3" })
            {
                string candidate = Path.Combine(audioDir, baseName + ext);
                if (File.Exists(candidate))
                {
                    file = candidate;
                    break;
                }
            }
            if (file == null)
            {
                Log.Info($"[DragonbornMod] voice audio '{baseName}' missing; subtitle only");
                return;
            }

            AudioStream? stream = null;
            if (file.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                stream = AudioStreamWav.LoadFromFile(file);
            else if (file.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
                stream = AudioStreamOggVorbis.LoadFromFile(file);
            else if (file.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                stream = AudioStreamMP3.LoadFromFile(file);

            if (stream == null)
            {
                Log.Info($"[DragonbornMod] voice audio '{baseName}' could not be loaded; subtitle only");
                return;
            }

            float gameVolume = 1f;
            try
            {
                gameVolume = SaveManager.Instance?.SettingsSave?.VolumeSfx ?? 1f;
            }
            catch { }
            float volume = Math.Clamp(_volume * Math.Clamp(gameVolume, 0f, 1f), 0f, 1f);
            if (volume <= 0.001f) return;

            var host = NCombatRoom.Instance?.CombatVfxContainer ?? (Node?)NCombatRoom.Instance;
            if (host == null) return;
            var player = new AudioStreamPlayer
            {
                Stream = stream,
                VolumeDb = Mathf.LinearToDb(volume)
            };
            host.AddChildSafely(player);
            player.Finished += () => player.QueueFree();
            player.Play();
        }
        catch (Exception e)
        {
            Log.Info("[DragonbornMod] voice audio unavailable; subtitle only: " + e.Message);
        }
    }
}

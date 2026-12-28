using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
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
/// 缺失时只显示字幕，不报错。开关存于 mod 目录 voice_settings.json（由 DragonbornSettings 管理）。
/// </summary>
public static class DragonbornVoice
{
    public const string AttackLine = "去死吧，虫子！！！";
    public const string DefenseLine = "你们的伤害不值一提！！";

    private sealed class SubtitleState
    {
        public int LandingCount;
        public readonly List<Control> CardBubbles = new();
    }

    private static readonly ConditionalWeakTable<Creature, SubtitleState> Subtitles = new();

    private static SubtitleState StateFor(Creature speaker) => Subtitles.GetValue(speaker, static _ => new SubtitleState());

    public static double MinIntervalSeconds => DragonbornSettings.MinIntervalSeconds;

    internal static void BeginLanding(Creature speaker)
    {
        var state = StateFor(speaker);
        state.LandingCount++;
        foreach (var bubble in state.CardBubbles)
        {
            if (!GodotObject.IsInstanceValid(bubble)) continue;
            // Hide synchronously; QueueFree alone still permits a frame of overlapping speech.
            bubble.Hide();
            if (!bubble.IsQueuedForDeletion()) bubble.QueueFree();
        }
        state.CardBubbles.Clear();
    }

    internal static void EndLanding(Creature speaker)
    {
        if (Subtitles.TryGetValue(speaker, out var state) && state.LandingCount > 0) state.LandingCount--;
    }

    internal static void ShowCardBubble(Creature speaker, Func<Control?> create)
    {
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } host || !host.IsInsideTree()) return;
        var state = StateFor(speaker);
        if (state.LandingCount != 0) return;
        if (create() is not { } bubble) return;
        state.CardBubbles.RemoveAll(b => !GodotObject.IsInstanceValid(b) || b.IsQueuedForDeletion());
        state.CardBubbles.Add(bubble);
        host.AddChildSafely(bubble);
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
        DragonbornSettings.EnsureLoaded();

        if (DragonbornSettings.TextFxEnabled)
        {
            try
            {
                ShowCardBubble(speaker, () => (Control?)NSpeechBubbleVfx.Create(text, speaker, 2.2, VfxColor.Red)
                    ?? NThoughtBubbleVfx.Create(text, speaker, 2.2));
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
            if (!DragonbornSettings.VoiceAudioEnabled) return;
            float modVolume = DragonbornSettings.Volume;
            if (modVolume <= 0.001f) return;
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
            // 关闭“龙裔卡牌音效”后不播放；开启时仍乘以游戏总 SFX 音量。
            float volume = Math.Clamp(modVolume * Math.Clamp(gameVolume, 0f, 1f), 0f, 1f);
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

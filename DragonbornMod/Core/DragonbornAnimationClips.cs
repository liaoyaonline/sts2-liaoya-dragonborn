using System;
using System.Collections.Generic;
using Godot;

namespace DragonbornMod.Core;

/// <summary>
/// 运行时构建的 Godot AnimationPlayer 片段层：
/// 动画命名与 BaseLib.Utils.CustomAnimation 对齐（Idle/Attack/Cast/PowerUp/Hit/Revive），
/// 额外提供 Claw/Breath/Block 供龙裔专属触发器直接播放；故意不提供 Dead/Die/die，避免被 BaseLib 当作角色死亡动画接管。
/// 轨道写入各形态骨骼的 Clip/Bone_&lt;name&gt;:rotation 与 Clip/Root 的位移/缩放/旋转/淡出，
/// 由 DragonbornRig2D 读取后与程序化呼吸/弹簧/眨眼层叠加。
/// </summary>
internal sealed class DragonbornClipPlayer
{
    internal const string Idle = "Idle";
    internal const string Attack = "Attack";
    internal const string Claw = "Claw";
    internal const string Breath = "Breath";
    internal const string Cast = "Cast";
    internal const string PowerUp = "PowerUp";
    internal const string Hit = "Hit";
    internal const string Block = "Block";
    // 故意不提供 "Dead"/"Die"/"die"：BaseLib 的 CustomAnimationPatch 会在死亡时扫描任何 AnimationPlayer 里同名动画并播放，
    // 会把模组自己的死亡表现覆盖掉；本模组死亡时只收拾状态并保持当前形态（无自定义死亡动作）。
    internal const string Revive = "Revive";

    private readonly AnimationPlayer _player;
    private readonly DragonbornRig2D?[] _rigs;

    public string Current => _player.CurrentAnimation.ToString();
    public bool IsPlaying => _player.IsPlaying();

    private DragonbornClipPlayer(AnimationPlayer player, DragonbornRig2D?[] rigs)
    {
        _player = player;
        _rigs = rigs;
    }

    internal static DragonbornClipPlayer? TryCreate(Node ownerRoot, DragonbornRig2D? r0, DragonbornRig2D? r1, DragonbornRig2D? r2, DragonbornRig2D? r2b)
    {
        try
        {
            var player = new AnimationPlayer { Name = "DragonbornAnimator" };
            ownerRoot.AddChild(player);
            player.RootNode = new NodePath("..");

            string?[] bases = new string?[4];
            bases[0] = PathTo(ownerRoot, r0);
            bases[1] = PathTo(ownerRoot, r1);
            bases[2] = PathTo(ownerRoot, r2);
            bases[3] = PathTo(ownerRoot, r2b);

            var lib = new AnimationLibrary();
            lib.AddAnimation(Idle, BuildIdle(bases));
            lib.AddAnimation(Attack, BuildAttack(bases));
            lib.AddAnimation(Claw, BuildClaw(bases));
            lib.AddAnimation(Breath, BuildBreath(bases));
            lib.AddAnimation(Cast, BuildCast(bases));
            lib.AddAnimation(PowerUp, BuildPowerUp(bases));
            lib.AddAnimation(Hit, BuildHit(bases));
            lib.AddAnimation(Block, BuildBlock(bases));
            lib.AddAnimation(Revive, BuildRevive(bases));
            Error addErr = player.AddAnimationLibrary("", lib);
            if (addErr != Error.Ok || !player.HasAnimation(Idle) || !player.HasAnimation(Attack))
                throw new InvalidOperationException($"AddAnimationLibrary failed ({addErr}) or clips missing");

            var clip = new DragonbornClipPlayer(player, new[] { r0, r1, r2, r2b });
            player.AnimationFinished += clip.OnAnimationFinished;
            clip.Play(Idle);
            ModEntry.Logger.Info("AnimationPlayer clips ready: " + string.Join(",", lib.GetAnimationList()));
            return clip;
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("AnimationPlayer clips unavailable: " + e.Message);
            return null;
        }
    }

    private static string? PathTo(Node ownerRoot, DragonbornRig2D? rig)
    {
        try
        {
            var clip = rig?.ClipRig;
            if (clip == null || !clip.IsInsideTree() || !ownerRoot.IsInsideTree()) return null;
            return ownerRoot.GetPathTo(clip).ToString();
        }
        catch
        {
            return null;
        }
    }

    internal void Play(string name)
    {
        try
        {
            foreach (var rig in _rigs) rig?.ResetClipNodes();
            if (_player.IsPlaying() && _player.CurrentAnimation.ToString() == name)
                _player.Seek(0.0, true);
            else
                _player.Play(name);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("clip play failed (" + name + "): " + e.Message);
        }
    }

    internal bool PlayIfNotCurrent(string name)
    {
        try
        {
            if (_player.IsPlaying() && _player.CurrentAnimation.ToString() == name) return false;
            Play(name);
            return true;
        }
        catch
        {
            return false;
        }
    }

    internal bool Has(string name)
    {
        try { return _player.HasAnimation(name); }
        catch { return false; }
    }

    private void OnAnimationFinished(StringName animName)
    {
        try
        {
            string name = animName.ToString();
            if (name == Idle) return;
            Play(Idle);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("clip auto-idle failed: " + e.Message);
        }
    }

    // ---------------- 动画构建辅助 ----------------

    private sealed class Builder
    {
        private readonly Animation _anim;
        private readonly string?[] _bases;

        public Builder(string name, float length, bool loop, string?[] bases)
        {
            _bases = bases;
            _anim = new Animation
            {
                Length = length,
                LoopMode = loop ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None,
            };
        }

        public Animation Anim => _anim;

        private string? BonePath(int stage, string bone)
        {
            if (stage < 0 || stage > 3 || _bases[stage] == null) return null;
            return _bases[stage] + "/Bone_" + bone + ":rotation";
        }

        public void Rot(int stage, string bone, params (float t, float deg)[] keys)
        {
            var path = BonePath(stage, bone);
            if (path == null || keys.Length == 0) return;
            int tr = _anim.AddTrack(Animation.TrackType.Value);
            _anim.TrackSetPath(tr, path);
            foreach (var k in keys) _anim.TrackInsertKey(tr, k.t, Mathf.DegToRad(k.deg));
        }

        public void RootRot(int stage, params (float t, float deg)[] keys)
        {
            if (stage < 0 || stage > 3 || _bases[stage] == null) return;
            int tr = _anim.AddTrack(Animation.TrackType.Value);
            _anim.TrackSetPath(tr, _bases[stage] + "/Root:rotation");
            foreach (var k in keys) _anim.TrackInsertKey(tr, k.t, Mathf.DegToRad(k.deg));
        }

        public void RootPos(int stage, params (float t, float x, float y)[] keys)
        {
            if (stage < 0 || stage > 3 || _bases[stage] == null) return;
            int tr = _anim.AddTrack(Animation.TrackType.Value);
            _anim.TrackSetPath(tr, _bases[stage] + "/Root:position");
            foreach (var k in keys) _anim.TrackInsertKey(tr, k.t, new Vector2(k.x, k.y));
        }

        public void RootScale(int stage, params (float t, float x, float y)[] keys)
        {
            if (stage < 0 || stage > 3 || _bases[stage] == null) return;
            int tr = _anim.AddTrack(Animation.TrackType.Value);
            _anim.TrackSetPath(tr, _bases[stage] + "/Root:scale");
            foreach (var k in keys) _anim.TrackInsertKey(tr, k.t, new Vector2(k.x, k.y));
        }

        public void RootAlpha(int stage, params (float t, float a)[] keys)
        {
            if (stage < 0 || stage > 3 || _bases[stage] == null) return;
            int tr = _anim.AddTrack(Animation.TrackType.Value);
            _anim.TrackSetPath(tr, _bases[stage] + "/Root:modulate");
            foreach (var k in keys) _anim.TrackInsertKey(tr, k.t, new Color(1f, 1f, 1f, k.a));
        }

    }

    // ---------------- Idle（循环，缓慢呼吸摆动；叠加程序化层） ----------------
    private static Animation BuildIdle(string?[] b)
    {
        var a = new Builder(Idle, 3.2f, true, b);
        for (int s = 0; s < 4; s++)
        {
            a.RootPos(s, (0f, 0f, 0f)); a.RootRot(s, (0f, 0f)); a.RootScale(s, (0f, 1f, 1f)); a.RootAlpha(s, (0f, 1f));
        }
        a.Rot(0, "torso", (0, 0f), (1.6f, 1.2f), (3.2f, 0f));
        a.Rot(0, "head", (0, 0f), (1.5f, -1.8f), (3.2f, 0f));
        a.Rot(0, "arm_l", (0, 0f), (1.7f, 2.2f), (3.2f, 0f));
        a.Rot(0, "arm_r", (0, 0f), (1.7f, -1.6f), (3.2f, 0f));
        a.Rot(0, "tail_0", (0, 0f), (1.6f, 2.6f), (3.2f, 0f));
        a.Rot(0, "tail_1", (0, 0f), (1.8f, 3.4f), (3.2f, 0f));
        a.Rot(1, "torso", (0, 0f), (1.6f, 1.0f), (3.2f, 0f));
        a.Rot(1, "head", (0, 0f), (1.5f, -2.0f), (3.2f, 0f));
        a.Rot(1, "wing_l", (0, 0f), (1.6f, 3.6f), (3.2f, 0f));
        a.Rot(1, "wing_r", (0, 0f), (1.6f, -3.6f), (3.2f, 0f));
        a.Rot(1, "arm_l", (0, 0f), (1.6f, 2.2f), (3.2f, 0f));
        a.Rot(1, "arm_r", (0, 0f), (1.6f, -2.2f), (3.2f, 0f));
        a.Rot(1, "tail_1", (0, 0f), (1.6f, 2.4f), (3.2f, 0f));
        a.Rot(1, "tail_3", (0, 0f), (1.6f, -2.4f), (3.2f, 0f));
        a.Rot(2, "torso", (0, 0f), (1.6f, 1.1f), (3.2f, 0f));
        a.Rot(3, "torso", (0, 0f), (1.6f, 1.1f), (3.2f, 0f));
        a.Rot(2, "neck", (0, 0f), (1.6f, -2.0f), (3.2f, 0f));
        a.Rot(3, "neck", (0, 0f), (1.6f, -2.0f), (3.2f, 0f));
        a.Rot(2, "head", (0, 0f), (1.6f, 1.8f), (3.2f, 0f));
        a.Rot(3, "head", (0, 0f), (1.6f, 1.8f), (3.2f, 0f));
        a.Rot(2, "wing_l", (0, 0f), (1.6f, 3.4f), (3.2f, 0f));
        a.Rot(3, "wing_l", (0, 0f), (1.6f, 3.4f), (3.2f, 0f));
        a.Rot(2, "wing_r", (0, 0f), (1.6f, -3.4f), (3.2f, 0f));
        a.Rot(3, "wing_r", (0, 0f), (1.6f, -3.4f), (3.2f, 0f));
        a.Rot(2, "tail_0", (0, 0f), (1.6f, 2.8f), (3.2f, 0f));
        a.Rot(3, "tail_0", (0, 0f), (1.6f, 2.8f), (3.2f, 0f));
        a.Rot(2, "tail_1", (0, 0f), (1.7f, 3.2f), (3.2f, 0f));
        a.Rot(3, "tail_1", (0, 0f), (1.7f, 3.2f), (3.2f, 0f));
        a.Rot(2, "fore_l", (0, 0f), (1.6f, 1.4f), (3.2f, 0f));
        a.Rot(3, "fore_l", (0, 0f), (1.6f, 1.4f), (3.2f, 0f));
        return a.Anim;
    }

    // ---------------- Attack（通用攻击：预备→爆发→跟随→回位） ----------------
    private static Animation BuildAttack(string?[] b)
    {
        var a = new Builder(Attack, 0.64f, false, b);
        for (int s = 0; s < 4; s++) { a.RootScale(s, (0f, 1f, 1f)); a.RootAlpha(s, (0f, 1f)); }
        // stage0
        a.RootPos(0, (0f, 0f, 0f), (0.15f, -14f, 4f), (0.28f, 78f, -10f), (0.42f, 54f, -2f), (0.64f, 0f, 0f));
        a.RootRot(0, (0f, 0f), (0.15f, -2.5f), (0.28f, 4.2f), (0.44f, 1.2f), (0.64f, 0f));
        a.Rot(0, "torso", (0f, 0f), (0.15f, -8f), (0.29f, 9f), (0.44f, 4f), (0.64f, 0f));
        a.Rot(0, "head", (0f, 0f), (0.16f, 4f), (0.30f, -6f), (0.46f, -2f), (0.64f, 0f));
        a.Rot(0, "arm_l", (0f, 0f), (0.15f, 12f), (0.30f, -24f), (0.44f, -10f), (0.64f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.15f, -14f), (0.30f, 28f), (0.45f, 12f), (0.64f, 0f));
        a.Rot(0, "tail_0", (0f, 0f), (0.15f, 5f), (0.30f, -7f), (0.45f, 3f), (0.64f, 0f));
        a.Rot(0, "tail_1", (0f, 0f), (0.16f, 6f), (0.31f, -8f), (0.46f, 3f), (0.64f, 0f));
        // stage1
        a.RootPos(1, (0f, 0f, 0f), (0.15f, -10f, -4f), (0.29f, 70f, -14f), (0.43f, 44f, -6f), (0.64f, 0f, 0f));
        a.RootRot(1, (0f, 0f), (0.15f, -3f), (0.29f, 5f), (0.44f, 1.2f), (0.64f, 0f));
        a.Rot(1, "torso", (0f, 0f), (0.15f, -7f), (0.29f, 8f), (0.44f, 3f), (0.64f, 0f));
        a.Rot(1, "head", (0f, 0f), (0.16f, 4f), (0.30f, -6f), (0.46f, -2f), (0.64f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.15f, -10f), (0.30f, 16f), (0.45f, 6f), (0.64f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.15f, 10f), (0.30f, -16f), (0.45f, -6f), (0.64f, 0f));
        a.Rot(1, "arm_l", (0f, 0f), (0.15f, 12f), (0.30f, -20f), (0.45f, -8f), (0.64f, 0f));
        a.Rot(1, "arm_r", (0f, 0f), (0.15f, -12f), (0.30f, -40f), (0.45f, -16f), (0.64f, 0f));
        a.Rot(1, "tail_0", (0f, 0f), (0.15f, 5f), (0.31f, -7f), (0.46f, 3f), (0.64f, 0f));
        // stage2
        a.RootPos(2, (0f, 0f, 0f), (0.16f, -12f, 4f), (0.30f, 72f, -8f), (0.44f, 50f, 0f), (0.64f, 0f, 0f));
        a.RootPos(3, (0f, 0f, 0f), (0.16f, -12f, 4f), (0.30f, 72f, -8f), (0.44f, 50f, 0f), (0.64f, 0f, 0f));
        a.RootRot(2, (0f, 0f), (0.16f, -2.2f), (0.30f, 5f), (0.45f, 1.2f), (0.64f, 0f));
        a.RootRot(3, (0f, 0f), (0.16f, -2.2f), (0.30f, 5f), (0.45f, 1.2f), (0.64f, 0f));
        a.Rot(2, "torso", (0f, 0f), (0.16f, -5f), (0.30f, 8f), (0.45f, 3f), (0.64f, 0f));
        a.Rot(3, "torso", (0f, 0f), (0.16f, -5f), (0.30f, 8f), (0.45f, 3f), (0.64f, 0f));
        a.Rot(2, "neck", (0f, 0f), (0.16f, 6f), (0.30f, -10f), (0.45f, -3f), (0.64f, 0f));
        a.Rot(3, "neck", (0f, 0f), (0.16f, 6f), (0.30f, -10f), (0.45f, -3f), (0.64f, 0f));
        a.Rot(2, "head", (0f, 0f), (0.16f, 5f), (0.30f, -9f), (0.45f, -2f), (0.64f, 0f));
        a.Rot(3, "head", (0f, 0f), (0.16f, 5f), (0.30f, -9f), (0.45f, -2f), (0.64f, 0f));
        a.Rot(2, "wing_l", (0f, 0f), (0.16f, -10f), (0.30f, 16f), (0.45f, 6f), (0.64f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.16f, -10f), (0.30f, 16f), (0.45f, 6f), (0.64f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.16f, 10f), (0.30f, -16f), (0.45f, -6f), (0.64f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.16f, 10f), (0.30f, -16f), (0.45f, -6f), (0.64f, 0f));
        a.Rot(2, "fore_l", (0f, 0f), (0.16f, -10f), (0.30f, 14f), (0.45f, 5f), (0.64f, 0f));
        a.Rot(3, "fore_l", (0f, 0f), (0.16f, -10f), (0.30f, 14f), (0.45f, 5f), (0.64f, 0f));
        a.Rot(2, "fore_r", (0f, 0f), (0.16f, 18f), (0.30f, -55f), (0.45f, -20f), (0.64f, 0f));
        a.Rot(3, "fore_r", (0f, 0f), (0.16f, 18f), (0.30f, -55f), (0.45f, -20f), (0.64f, 0f));
        a.Rot(2, "hind_r", (0f, 0f), (0.16f, 4f), (0.30f, -6f), (0.46f, -2f), (0.64f, 0f));
        a.Rot(3, "hind_r", (0f, 0f), (0.16f, 4f), (0.30f, -6f), (0.46f, -2f), (0.64f, 0f));
        a.Rot(2, "tail_0", (0f, 0f), (0.16f, 5f), (0.31f, -7f), (0.46f, 3f), (0.64f, 0f));
        a.Rot(3, "tail_0", (0f, 0f), (0.16f, 5f), (0.31f, -7f), (0.46f, 3f), (0.64f, 0f));
        return a.Anim;
    }

    // ---------------- Claw（爪击卡专属：抬爪蓄力→猛挥→收爪） ----------------
    private static Animation BuildClaw(string?[] b)
    {
        var a = new Builder(Claw, 0.52f, false, b);
        for (int s = 0; s < 4; s++) { a.RootScale(s, (0f, 1f, 1f)); a.RootAlpha(s, (0f, 1f)); }
        // stage0
        a.RootPos(0, (0f, 0f, 0f), (0.10f, -10f, 6f), (0.22f, 64f, -6f), (0.36f, 40f, 0f), (0.52f, 0f, 0f));
        a.RootRot(0, (0f, 0f), (0.10f, -3f), (0.22f, 4f), (0.38f, 1f), (0.52f, 0f));
        a.Rot(0, "torso", (0f, 0f), (0.10f, 5f), (0.22f, -10f), (0.36f, -4f), (0.52f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.11f, 32f), (0.22f, -75f), (0.35f, -30f), (0.52f, 0f));
        a.Rot(0, "arm_l", (0f, 0f), (0.12f, -12f), (0.24f, 16f), (0.38f, 6f), (0.52f, 0f));
        a.Rot(0, "head", (0f, 0f), (0.11f, 4f), (0.23f, -5f), (0.38f, -1f), (0.52f, 0f));
        a.Rot(0, "tail_0", (0f, 0f), (0.11f, -5f), (0.24f, 7f), (0.52f, 0f));
        // stage1
        a.RootPos(1, (0f, 0f, 0f), (0.11f, -8f, -6f), (0.24f, 58f, -12f), (0.37f, 36f, -4f), (0.52f, 0f, 0f));
        a.RootRot(1, (0f, 0f), (0.11f, -3f), (0.24f, 4.5f), (0.38f, 1f), (0.52f, 0f));
        a.Rot(1, "torso", (0f, 0f), (0.11f, 4f), (0.24f, -8f), (0.37f, -3f), (0.52f, 0f));
        a.Rot(1, "arm_r", (0f, 0f), (0.12f, 26f), (0.24f, -70f), (0.37f, -20f), (0.52f, 0f));
        a.Rot(1, "arm_l", (0f, 0f), (0.12f, -10f), (0.24f, 14f), (0.37f, 5f), (0.52f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.11f, 8f), (0.24f, -12f), (0.38f, -4f), (0.52f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.11f, -8f), (0.24f, 12f), (0.38f, 4f), (0.52f, 0f));
        a.Rot(1, "head", (0f, 0f), (0.11f, 4f), (0.24f, -5f), (0.52f, 0f));
        a.Rot(1, "tail_0", (0f, 0f), (0.12f, -5f), (0.25f, 7f), (0.52f, 0f));
        // stage2
        a.RootPos(2, (0f, 0f, 0f), (0.11f, -12f, 6f), (0.24f, 76f, -6f), (0.38f, 48f, 0f), (0.52f, 0f, 0f));
        a.RootPos(3, (0f, 0f, 0f), (0.11f, -12f, 6f), (0.24f, 76f, -6f), (0.38f, 48f, 0f), (0.52f, 0f, 0f));
        a.RootRot(2, (0f, 0f), (0.11f, -3f), (0.24f, 4.5f), (0.38f, 1f), (0.52f, 0f));
        a.RootRot(3, (0f, 0f), (0.11f, -3f), (0.24f, 4.5f), (0.38f, 1f), (0.52f, 0f));
        a.Rot(2, "torso", (0f, 0f), (0.11f, -4f), (0.24f, 10f), (0.37f, 3f), (0.52f, 0f));
        a.Rot(3, "torso", (0f, 0f), (0.11f, -4f), (0.24f, 10f), (0.37f, 3f), (0.52f, 0f));
        a.Rot(2, "fore_r", (0f, 0f), (0.11f, 32f), (0.23f, -78f), (0.36f, -26f), (0.52f, 0f));
        a.Rot(3, "fore_r", (0f, 0f), (0.11f, 32f), (0.23f, -78f), (0.36f, -26f), (0.52f, 0f));
        a.Rot(2, "fore_l", (0f, 0f), (0.11f, -12f), (0.24f, 16f), (0.38f, 5f), (0.52f, 0f));
        a.Rot(3, "fore_l", (0f, 0f), (0.11f, -12f), (0.24f, 16f), (0.38f, 5f), (0.52f, 0f));
        a.Rot(2, "neck", (0f, 0f), (0.11f, 8f), (0.24f, -10f), (0.37f, -2f), (0.52f, 0f));
        a.Rot(3, "neck", (0f, 0f), (0.11f, 8f), (0.24f, -10f), (0.37f, -2f), (0.52f, 0f));
        a.Rot(2, "head", (0f, 0f), (0.11f, 5f), (0.24f, -8f), (0.38f, -1f), (0.52f, 0f));
        a.Rot(3, "head", (0f, 0f), (0.11f, 5f), (0.24f, -8f), (0.38f, -1f), (0.52f, 0f));
        a.Rot(2, "wing_l", (0f, 0f), (0.11f, -8f), (0.24f, 14f), (0.38f, 4f), (0.52f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.11f, -8f), (0.24f, 14f), (0.38f, 4f), (0.52f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.11f, 12f), (0.24f, -18f), (0.38f, -5f), (0.52f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.11f, 12f), (0.24f, -18f), (0.38f, -5f), (0.52f, 0f));
        a.Rot(2, "hind_r", (0f, 0f), (0.11f, 4f), (0.24f, -5f), (0.52f, 0f));
        a.Rot(3, "hind_r", (0f, 0f), (0.11f, 4f), (0.24f, -5f), (0.52f, 0f));
        a.Rot(2, "tail_0", (0f, 0f), (0.11f, 4f), (0.25f, -8f), (0.52f, 0f));
        a.Rot(3, "tail_0", (0f, 0f), (0.11f, 4f), (0.25f, -8f), (0.52f, 0f));
        return a.Anim;
    }

    // ---------------- Breath（吐息卡：吸气蓄势→前探喷吐→收势） ----------------
    private static Animation BuildBreath(string?[] b)
    {
        var a = new Builder(Breath, 0.95f, false, b);
        for (int s = 0; s < 4; s++) { a.RootRot(s, (0f, 0f)); a.RootAlpha(s, (0f, 1f)); }
        // stage0
        a.RootPos(0, (0f, 0f, 0f), (0.26f, -14f, -2f), (0.46f, 40f, -2f), (0.78f, 22f, 0f), (0.95f, 0f, 0f));
        a.RootScale(0, (0f, 1f, 1f), (0.26f, 0.97f, 1.04f), (0.42f, 1.04f, 0.97f), (0.62f, 1f, 1f));
        a.Rot(0, "torso", (0f, 0f), (0.26f, -8f), (0.42f, 6f), (0.78f, 3f), (0.95f, 0f));
        a.Rot(0, "head", (0f, 0f), (0.28f, 8f), (0.44f, -8f), (0.78f, -2f), (0.95f, 0f));
        a.Rot(0, "arm_l", (0f, 0f), (0.26f, -10f), (0.44f, 6f), (0.80f, 2f), (0.95f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.26f, -12f), (0.44f, 8f), (0.80f, 2f), (0.95f, 0f));
        a.Rot(0, "tail_0", (0f, 0f), (0.26f, 5f), (0.46f, -6f), (0.95f, 0f));
        // stage1
        a.RootPos(1, (0f, 0f, 0f), (0.26f, -12f, -6f), (0.46f, 42f, -10f), (0.80f, 20f, -4f), (0.95f, 0f, 0f));
        a.RootScale(1, (0f, 1f, 1f), (0.26f, 0.97f, 1.04f), (0.42f, 1.04f, 0.97f), (0.62f, 1f, 1f));
        a.Rot(1, "torso", (0f, 0f), (0.26f, -7f), (0.42f, 6f), (0.80f, 2f), (0.95f, 0f));
        a.Rot(1, "head", (0f, 0f), (0.28f, 10f), (0.44f, -10f), (0.80f, -3f), (0.95f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.26f, -12f), (0.42f, 16f), (0.72f, 6f), (0.95f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.26f, 12f), (0.42f, -16f), (0.72f, -6f), (0.95f, 0f));
        a.Rot(1, "arm_l", (0f, 0f), (0.26f, -10f), (0.44f, 8f), (0.95f, 0f));
        a.Rot(1, "arm_r", (0f, 0f), (0.26f, -10f), (0.44f, 8f), (0.95f, 0f));
        a.Rot(1, "tail_0", (0f, 0f), (0.26f, 5f), (0.46f, -6f), (0.95f, 0f));
        // stage2
        a.RootPos(2, (0f, 0f, 0f), (0.26f, -16f, 2f), (0.46f, 46f, -2f), (0.80f, 24f, 0f), (0.95f, 0f, 0f));
        a.RootPos(3, (0f, 0f, 0f), (0.26f, -16f, 2f), (0.46f, 46f, -2f), (0.80f, 24f, 0f), (0.95f, 0f, 0f));
        a.RootScale(2, (0f, 1f, 1f), (0.26f, 0.97f, 1.04f), (0.42f, 1.04f, 0.96f), (0.64f, 1f, 1f));
        a.RootScale(3, (0f, 1f, 1f), (0.26f, 0.97f, 1.04f), (0.42f, 1.04f, 0.96f), (0.64f, 1f, 1f));
        a.Rot(2, "torso", (0f, 0f), (0.26f, -6f), (0.44f, 8f), (0.78f, 3f), (0.95f, 0f));
        a.Rot(3, "torso", (0f, 0f), (0.26f, -6f), (0.44f, 8f), (0.78f, 3f), (0.95f, 0f));
        a.Rot(2, "neck", (0f, 0f), (0.26f, 12f), (0.44f, -12f), (0.78f, -4f), (0.95f, 0f));
        a.Rot(3, "neck", (0f, 0f), (0.26f, 12f), (0.44f, -12f), (0.78f, -4f), (0.95f, 0f));
        a.Rot(2, "head", (0f, 0f), (0.28f, 10f), (0.44f, -10f), (0.78f, -3f), (0.95f, 0f));
        a.Rot(3, "head", (0f, 0f), (0.28f, 10f), (0.44f, -10f), (0.78f, -3f), (0.95f, 0f));
        a.Rot(2, "wing_l", (0f, 0f), (0.26f, -14f), (0.42f, 20f), (0.74f, 8f), (0.95f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.26f, -14f), (0.42f, 20f), (0.74f, 8f), (0.95f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.26f, 14f), (0.42f, -20f), (0.74f, -8f), (0.95f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.26f, 14f), (0.42f, -20f), (0.74f, -8f), (0.95f, 0f));
        a.Rot(2, "fore_l", (0f, 0f), (0.26f, -10f), (0.44f, 10f), (0.95f, 0f));
        a.Rot(3, "fore_l", (0f, 0f), (0.26f, -10f), (0.44f, 10f), (0.95f, 0f));
        a.Rot(2, "fore_r", (0f, 0f), (0.26f, -10f), (0.44f, 10f), (0.95f, 0f));
        a.Rot(3, "fore_r", (0f, 0f), (0.26f, -10f), (0.44f, 10f), (0.95f, 0f));
        a.Rot(2, "tail_0", (0f, 0f), (0.26f, 6f), (0.46f, -8f), (0.95f, 0f));
        a.Rot(3, "tail_0", (0f, 0f), (0.26f, 6f), (0.46f, -8f), (0.95f, 0f));
        return a.Anim;
    }

    // ---------------- Cast / PowerUp ----------------
    private static Animation BuildCast(string?[] b)
    {
        var a = new Builder(Cast, 0.6f, false, b);
        for (int s = 0; s < 4; s++)
        {
            a.RootPos(s, (0f, 0f, 0f), (0.20f, 0f, -4f), (0.33f, 0f, -10f), (0.55f, 0f, 0f));
            a.RootScale(s, (0f, 1f, 1f), (0.20f, 0.95f, 0.96f), (0.33f, 1.07f, 1.08f), (0.55f, 1f, 1f));
            a.RootRot(s, (0f, 0f)); a.RootAlpha(s, (0f, 1f));
            a.Rot(s, "torso", (0f, 0f), (0.20f, -5f), (0.33f, 4f), (0.60f, 0f));
            a.Rot(s, "head", (0f, 0f), (0.20f, 6f), (0.34f, -5f), (0.60f, 0f));
            a.Rot(s, "tail_0", (0f, 0f), (0.20f, 5f), (0.34f, -6f), (0.60f, 0f));
        }
        a.Rot(0, "arm_l", (0f, 0f), (0.20f, -12f), (0.34f, 16f), (0.60f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.20f, 12f), (0.34f, -16f), (0.60f, 0f));
        a.Rot(1, "arm_l", (0f, 0f), (0.20f, -12f), (0.34f, 16f), (0.60f, 0f));
        a.Rot(1, "arm_r", (0f, 0f), (0.20f, 12f), (0.34f, -16f), (0.60f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.20f, -15f), (0.34f, 22f), (0.60f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.20f, 15f), (0.34f, -22f), (0.60f, 0f));
        a.Rot(2, "fore_l", (0f, 0f), (0.20f, -12f), (0.34f, 14f), (0.60f, 0f));
        a.Rot(3, "fore_l", (0f, 0f), (0.20f, -12f), (0.34f, 14f), (0.60f, 0f));
        a.Rot(2, "fore_r", (0f, 0f), (0.20f, 12f), (0.34f, -14f), (0.60f, 0f));
        a.Rot(3, "fore_r", (0f, 0f), (0.20f, 12f), (0.34f, -14f), (0.60f, 0f));
        a.Rot(2, "wing_l", (0f, 0f), (0.20f, -14f), (0.34f, 20f), (0.60f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.20f, -14f), (0.34f, 20f), (0.60f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.20f, 14f), (0.34f, -20f), (0.60f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.20f, 14f), (0.34f, -20f), (0.60f, 0f));
        a.Rot(2, "neck", (0f, 0f), (0.20f, 4f), (0.34f, -6f), (0.60f, 0f));
        a.Rot(3, "neck", (0f, 0f), (0.20f, 4f), (0.34f, -6f), (0.60f, 0f));
        return a.Anim;
    }

    private static Animation BuildPowerUp(string?[] b)
    {
        var a = new Builder(PowerUp, 0.6f, false, b);
        for (int s = 0; s < 4; s++)
        {
            a.RootPos(s, (0f, 0f, 0f), (0.16f, 0f, 4f), (0.34f, 0f, -12f), (0.58f, 0f, 0f));
            a.RootScale(s, (0f, 1f, 1f), (0.16f, 1.04f, 0.94f), (0.34f, 1.06f, 1.05f), (0.58f, 1f, 1f));
            a.RootRot(s, (0f, 0f)); a.RootAlpha(s, (0f, 1f));
            a.Rot(s, "torso", (0f, 0f), (0.16f, 3f), (0.34f, -4f), (0.60f, 0f));
            a.Rot(s, "head", (0f, 0f), (0.16f, -4f), (0.34f, 5f), (0.60f, 0f));
        }
        a.Rot(0, "arm_l", (0f, 0f), (0.16f, 10f), (0.34f, -14f), (0.60f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.16f, -10f), (0.34f, 14f), (0.60f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.16f, 12f), (0.34f, -18f), (0.60f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.16f, -12f), (0.34f, 18f), (0.60f, 0f));
        a.Rot(2, "wing_l", (0f, 0f), (0.16f, 12f), (0.34f, -18f), (0.60f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.16f, 12f), (0.34f, -18f), (0.60f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.16f, -12f), (0.34f, 18f), (0.60f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.16f, -12f), (0.34f, 18f), (0.60f, 0f));
        a.Rot(2, "hind_l", (0f, 0f), (0.16f, -5f), (0.34f, 5f), (0.60f, 0f));
        a.Rot(3, "hind_l", (0f, 0f), (0.16f, -5f), (0.34f, 5f), (0.60f, 0f));
        a.Rot(2, "hind_r", (0f, 0f), (0.16f, 5f), (0.34f, -5f), (0.60f, 0f));
        a.Rot(3, "hind_r", (0f, 0f), (0.16f, 5f), (0.34f, -5f), (0.60f, 0f));
        return a.Anim;
    }

    // ---------------- Hit ----------------
    private static Animation BuildHit(string?[] b)
    {
        var a = new Builder(Hit, 0.42f, false, b);
        for (int s = 0; s < 4; s++)
        {
            a.RootPos(s, (0f, 0f, 0f), (0.08f, -22f, 2f), (0.18f, -10f, 0f), (0.42f, 0f, 0f));
            a.RootScale(s, (0f, 1f, 1f)); a.RootAlpha(s, (0f, 1f));
            a.RootRot(s, (0f, 0f), (0.08f, -3f), (0.20f, 1.5f), (0.42f, 0f));
            a.Rot(s, "torso", (0f, 0f), (0.08f, -8f), (0.20f, 4f), (0.42f, 0f));
            a.Rot(s, "head", (0f, 0f), (0.08f, 8f), (0.20f, -4f), (0.42f, 0f));
            a.Rot(s, "tail_0", (0f, 0f), (0.08f, 6f), (0.22f, -4f), (0.42f, 0f));
            a.Rot(s, "tail_1", (0f, 0f), (0.09f, 7f), (0.24f, -5f), (0.42f, 0f));
        }
        a.Rot(0, "arm_l", (0f, 0f), (0.08f, -8f), (0.22f, 5f), (0.42f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.08f, 8f), (0.22f, -5f), (0.42f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.08f, 10f), (0.22f, -5f), (0.42f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.08f, -10f), (0.22f, 5f), (0.42f, 0f));
        a.Rot(2, "wing_l", (0f, 0f), (0.08f, 9f), (0.22f, -4f), (0.42f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.08f, 9f), (0.22f, -4f), (0.42f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.08f, -9f), (0.22f, 4f), (0.42f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.08f, -9f), (0.22f, 4f), (0.42f, 0f));
        a.Rot(2, "neck", (0f, 0f), (0.08f, 7f), (0.22f, -3f), (0.42f, 0f));
        a.Rot(3, "neck", (0f, 0f), (0.08f, 7f), (0.22f, -3f), (0.42f, 0f));
        a.Rot(2, "fore_l", (0f, 0f), (0.08f, -6f), (0.22f, 4f), (0.42f, 0f));
        a.Rot(3, "fore_l", (0f, 0f), (0.08f, -6f), (0.22f, 4f), (0.42f, 0f));
        return a.Anim;
    }

    // ---------------- Block ----------------
    private static Animation BuildBlock(string?[] b)
    {
        var a = new Builder(Block, 0.66f, false, b);
        for (int s = 0; s < 4; s++)
        {
            if (s == 1) continue; // 红龙魔使用下方专属“合翼成盾”分镜
            a.RootPos(s, (0f, 0f, 0f), (0.14f, -6f, 3f), (0.34f, 4f, 0f), (0.65f, 0f, 0f));
            a.RootScale(s, (0f, 1f, 1f), (0.14f, 1.03f, 0.95f), (0.38f, 1f, 1f));
            a.RootRot(s, (0f, 0f)); a.RootAlpha(s, (0f, 1f));
            a.Rot(s, "torso", (0f, 0f), (0.14f, 4f), (0.38f, -3f), (0.65f, 0f));
            a.Rot(s, "head", (0f, 0f), (0.14f, 4f), (0.38f, 3f), (0.65f, 0f));
        }
        a.Rot(0, "arm_l", (0f, 0f), (0.18f, 18f), (0.45f, 12f), (0.65f, 0f));
        a.Rot(0, "arm_r", (0f, 0f), (0.18f, -22f), (0.45f, -14f), (0.65f, 0f));

        // 第二形态（红龙魔）·合翼成盾（0.66s）：
        // 0.00-0.09 张翼蓄势 → 0.235 双翼向前交叉合拢 → 0.30 受击压紧轻颤 → 0.40 定格 → 0.49 弹开 → 0.66 回位。
        // RootScale 绕画布原点缩放：竖向 0.974 约把脚抬高 21px，再以 RootPos 下移 17px 补偿，脚底几乎原地、上身下沉约 8px。
        a.RootPos(1, (0f, 0f, 0f), (0.09f, -3f, -3f), (0.235f, -9f, 15f), (0.30f, -8f, 18f),
            (0.40f, -8f, 17f), (0.50f, 2f, -1f), (0.66f, 0f, 0f));
        a.RootScale(1, (0f, 1f, 1f), (0.09f, 1.008f, 1.018f), (0.235f, 1.018f, 0.978f),
            (0.30f, 1.012f, 0.972f), (0.40f, 1.014f, 0.974f), (0.50f, 1f, 1.006f), (0.66f, 1f, 1f));
        a.RootRot(1, (0f, 0f)); a.RootAlpha(1, (0f, 1f));
        a.Rot(1, "torso", (0f, 0f), (0.09f, -3f), (0.235f, 7f), (0.30f, 9f), (0.40f, 8f), (0.50f, -1.5f), (0.66f, 0f));
        a.Rot(1, "head", (0f, 0f), (0.09f, 3f), (0.235f, 8f), (0.30f, 10f), (0.40f, 9f), (0.50f, 1f), (0.66f, 0f));
        a.Rot(1, "wing_l", (0f, 0f), (0.085f, 15f), (0.235f, -55f), (0.275f, -50f), (0.32f, -57f),
            (0.40f, -54f), (0.49f, 11f), (0.58f, -2f), (0.66f, 0f));
        a.Rot(1, "wing_r", (0f, 0f), (0.085f, -15f), (0.235f, 48f), (0.275f, 44f), (0.32f, 50f),
            (0.40f, 47f), (0.49f, -11f), (0.58f, 2f), (0.66f, 0f));
        a.Rot(1, "arm_l", (0f, 0f), (0.10f, -6f), (0.235f, 27f), (0.30f, 31f), (0.40f, 29f), (0.50f, 4f), (0.66f, 0f));
        a.Rot(1, "arm_r", (0f, 0f), (0.10f, 6f), (0.235f, -31f), (0.30f, -35f), (0.40f, -33f), (0.50f, -4f), (0.66f, 0f));
        a.Rot(1, "leg_l", (0f, 0f), (0.235f, 4f), (0.40f, 4f), (0.52f, 0f));
        a.Rot(1, "leg_r", (0f, 0f), (0.235f, -3f), (0.40f, -3f), (0.52f, 0f));
        a.Rot(1, "tail_0", (0f, 0f), (0.09f, 3f), (0.235f, -6f), (0.30f, -8f), (0.40f, -7f), (0.52f, 2f), (0.66f, 0f));
        a.Rot(1, "tail_1", (0f, 0f), (0.09f, 2f), (0.235f, -7f), (0.30f, -9f), (0.40f, -8f), (0.52f, 2f), (0.66f, 0f));
        a.Rot(1, "tail_2", (0f, 0f), (0.235f, -7f), (0.30f, -9f), (0.40f, -8f), (0.54f, 0f));
        a.Rot(1, "tail_3", (0f, 0f), (0.235f, -6f), (0.30f, -8f), (0.40f, -7f), (0.55f, 0f));
        a.Rot(1, "tail_4", (0f, 0f), (0.235f, -5f), (0.30f, -7f), (0.40f, -6f), (0.56f, 0f));

        a.Rot(2, "wing_l", (0f, 0f), (0.18f, 15f), (0.45f, 10f), (0.65f, 0f));
        a.Rot(3, "wing_l", (0f, 0f), (0.18f, 15f), (0.45f, 10f), (0.65f, 0f));
        a.Rot(2, "wing_r", (0f, 0f), (0.18f, -15f), (0.45f, -10f), (0.65f, 0f));
        a.Rot(3, "wing_r", (0f, 0f), (0.18f, -15f), (0.45f, -10f), (0.65f, 0f));
        a.Rot(2, "fore_l", (0f, 0f), (0.18f, 8f), (0.45f, 5f), (0.65f, 0f));
        a.Rot(3, "fore_l", (0f, 0f), (0.18f, 8f), (0.45f, 5f), (0.65f, 0f));
        a.Rot(2, "fore_r", (0f, 0f), (0.18f, -8f), (0.45f, -5f), (0.65f, 0f));
        a.Rot(3, "fore_r", (0f, 0f), (0.18f, -8f), (0.45f, -5f), (0.65f, 0f));
        a.Rot(2, "neck", (0f, 0f), (0.18f, 4f), (0.45f, 2f), (0.65f, 0f));
        a.Rot(3, "neck", (0f, 0f), (0.18f, 4f), (0.45f, 2f), (0.65f, 0f));
        return a.Anim;
    }

    // ---------------- Revive ----------------
    private static Animation BuildRevive(string?[] b)
    {
        var a = new Builder(Revive, 0.8f, false, b);
        for (int s = 0; s < 4; s++)
        {
            a.RootPos(s, (0f, 0f, 46f), (0.42f, 0f, -8f), (0.62f, 0f, 0f), (0.8f, 0f, 0f));
            a.RootRot(s, (0f, -14f), (0.42f, 2f), (0.62f, 0f), (0.8f, 0f));
            a.RootScale(s, (0f, 0.94f, 0.86f), (0.42f, 1.04f, 1.03f), (0.62f, 1f, 1f));
            a.RootAlpha(s, (0f, 0f), (0.22f, 1f), (0.8f, 1f));
            a.Rot(s, "torso", (0f, -16f), (0.42f, 5f), (0.62f, 0f));
            a.Rot(s, "head", (0f, 16f), (0.42f, -6f), (0.62f, 0f));
            a.Rot(s, "tail_0", (0f, -8f), (0.42f, 4f), (0.62f, 0f));
        }
        a.Rot(0, "arm_l", (0f, -12f), (0.42f, 6f), (0.8f, 0f));
        a.Rot(0, "arm_r", (0f, 12f), (0.42f, -6f), (0.8f, 0f));
        a.Rot(1, "wing_l", (0f, 18f), (0.42f, -10f), (0.8f, 0f));
        a.Rot(1, "wing_r", (0f, -18f), (0.42f, 10f), (0.8f, 0f));
        a.Rot(2, "wing_l", (0f, 18f), (0.42f, -10f), (0.8f, 0f));
        a.Rot(3, "wing_l", (0f, 18f), (0.42f, -10f), (0.8f, 0f));
        a.Rot(2, "wing_r", (0f, -18f), (0.42f, 10f), (0.8f, 0f));
        a.Rot(3, "wing_r", (0f, -18f), (0.42f, 10f), (0.8f, 0f));
        a.Rot(2, "neck", (0f, 14f), (0.42f, -5f), (0.8f, 0f));
        a.Rot(3, "neck", (0f, 14f), (0.42f, -5f), (0.8f, 0f));
        return a.Anim;
    }
}

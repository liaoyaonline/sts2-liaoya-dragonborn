using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace DragonbornMod.Core;

public partial class DragonbornVisuals
{
    private const float RiseReveal = 0.37f;
    private const float RisePeak = 0.84f;
    private const float RisePoolAt = RiseReveal + 0.22f;
    private const float LandReveal = 0.49f;
    private const float LandSprayAt = 0.65f;
    private const string LandingLine = "虫子们，你们的末日。。。。来临了！！！";
    private const float RiseDuration = 1.17f;
    private static readonly Color HotRim = new(1.30f, 1.12f, 0.86f);
    private static readonly (string, float)[] Crouch =
        { ("torso", 9f), ("head", 8f), ("arm_l", -15f), ("arm_r", 16f), ("tail_0", -10f) };
    private static readonly (string, float)[] Unfold =
        { ("wing_l", 27f), ("wing_r", -31f), ("torso", -7f), ("head", 12f), ("leg_l", 12f), ("leg_r", -9f) };
    private static readonly (string, float)[] Dive =
        { ("wing_l", 24f), ("wing_r", -28f), ("torso", 13f), ("head", 12f), ("leg_l", -17f), ("leg_r", 16f) };
    private static readonly (string, float)[] Sweep =
        { ("neck", 32f), ("head", 21f), ("wing_l", 10f), ("wing_r", -13f), ("fore_l", -8f), ("fore_r", 8f) };

    private Node2D? _transitionPivot;
    private Tween? _transitionTween;
    private int _wantedStage = -1;
    private bool _transitionDead;
    private bool _transitionJetStarted;
    private Creature? _landingSpeaker;
    private NSpeechBubbleVfx? _landingBubble;
    private DragonbornTransformLava? _landingLava;
    private DragonbornRebirthBurst? _rebirthBurst;
    private ShaderMaterial? _rebirthMaterial;
    private bool _rebirthMaterialApplied;
    private int _rebirthPackets;

    public void SetStage(int stage, bool animate)
    {
        stage = Math.Clamp(stage, 0, 2);
        if (_transitionDead && animate) return;
        if (!animate || _stage < 0 || stage < _stage || _transitionPivot == null || !IsInsideTree())
        {
            CancelTransition();
            _wantedStage = stage;
            ShowStage(stage);
            _activeRig?.ResetPose();
            return;
        }

        _wantedStage = Math.Max(_wantedStage, stage);
        PlayNextTransition();
    }

    internal void OnTransformOwnerDeath()
    {
        _transitionDead = true;
        CancelTransition();
    }

    internal void OnTransformOwnerRevive(int stage)
    {
        if (!_transitionDead) return;
        _transitionDead = false;
        SetStage(stage, false);
    }

    private void ShowStage(int stage)
    {
        if (_stage == stage) return;
        ClearTransformPose();
        _stage = stage;
        ApplyStageArt(stage);
    }

    private void PlayNextTransition()
    {
        if (_transitionDead || _transitionTween != null || _stage >= _wantedStage) return;
        int next = _stage + 1;
        try
        {
            _transitionJetStarted = false;
            _rebirthPackets = 0;
            _rebirthBurst = null;
            if (next == 2 && GetParent() is NCreature owner)
            {
                _landingSpeaker = owner.Entity;
                DragonbornVoice.BeginLanding(_landingSpeaker);
            }
            float revealPhase = next == 1 ? RiseDuration : LandSprayAt;
            _transitionTween = CreateTween();
            _transitionTween.TweenMethod(Callable.From<float>(time => AdvanceTransition(next, time)), 0f, revealPhase, revealPhase);
            if (next == 2)
            {
                _transitionTween.TweenCallback(Callable.From(SpawnLandingLava));
                _transitionTween.TweenMethod(Callable.From<float>(AdvanceLandingSpray), 0f,
                    DragonbornTransformLava.PoseEnd, DragonbornTransformLava.PoseEnd);
            }
            _transitionTween.TweenCallback(Callable.From(() => FinishTransition(next)));
            if (NCombatRoom.Instance is { } room) DragonbornTransformBorder.Play(room);
        }
        catch (Exception e)
        {
            FallBackToCurrentForm(e);
        }
    }

    private void AdvanceTransition(int next, float time)
    {
        if (_transitionDead || _transitionPivot == null) return;
        try
        {
            if (next == 1) AdvanceRise(time);
            else AdvanceLanding(time);
        }
        catch (Exception e)
        {
            FallBackToCurrentForm(e);
        }
    }

    private void AdvanceRise(float t)
    {
        float heat = RebirthHeat(t, RiseReveal);
        if (t < RiseReveal)
        {
            float bend = Ease(0f, 0.17f, t) * (1f - Ease(0.24f, RiseReveal, t));
            float launch = Ease(0.22f, RiseReveal, t);
            ApplyTransformPose(Crouch, bend, 11f * bend - 17f * launch, 4f * bend,
                new Vector2(1f + 0.035f * bend, 1f - 0.05f * bend + 0.04f * launch), heat);
        }
        else
        {
            ShowStage(1);
            float rise = Ease(RiseReveal, RisePeak, t);
            float settle = Ease(RisePeak, RiseDuration, t);
            float y = Mathf.Lerp(Mathf.Lerp(55f, -43f, rise), 0f, settle);
            ApplyTransformPose(Unfold, 1f - Ease(0.53f, RisePeak, t), y, -4f * (1f - rise),
                new Vector2(1f, 1f + 0.045f * Mathf.Sin(rise * Mathf.Pi)), heat);
            if (t >= RisePoolAt) SpawnRisePool();
        }
        AdvanceRebirth(t, RiseReveal, heat, heavy: false);
    }

    private void AdvanceLanding(float t)
    {
        float heat = RebirthHeat(t, LandReveal);
        if (t < LandReveal)
        {
            float tuck = Ease(0f, 0.22f, t);
            float drop = Progress(0.10f, LandReveal, t);
            ApplyTransformPose(Dive, tuck, -9f * tuck + 80f * drop * drop, 8f * tuck,
                new Vector2(1f - 0.05f * tuck, 1f), heat);
        }
        else
        {
            bool reveal = _stage != 2;
            ShowStage(2);
            float settle = Ease(LandReveal, 0.70f, t);
            float lean = Ease(LandReveal, 0.61f, t) * (1f - 0.50f * Ease(0.63f, 1.12f, t));
            ApplyTransformPose(Sweep, lean, 9f * (1f - settle), 3f * lean,
                new Vector2(1f + 0.042f * (1f - settle), 1f - 0.055f * (1f - settle)),
                heat);
            if (reveal)
            {
                ShowLandingLine();
                PlayLandingReveal();
            }
        }
        AdvanceRebirth(t, LandReveal, heat, heavy: true);
    }

    private void PlayLandingReveal()
    {
        DragonbornTransformSfx.PlayRoar();
        try
        {
            if (NCombatRoom.Instance is not { } room || !room.IsInsideTree()) return;
            if (AnchorGlobal("torso", new Vector2(455f, 347f)) is not { } chest) return;
            DragonbornRevealFlash.Play(room, chest);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] reveal flash failed: " + e.Message);
        }
    }

    private void AdvanceLandingSpray(float age)
    {
        if (_transitionDead || _transitionPivot == null) return;
        try
        {
            float t = LandSprayAt + age;
            float settle = Ease(LandReveal, 0.70f, t);
            float reach = Progress(DragonbornTransformLava.ImpactAt, DragonbornTransformLava.SweepEnd, age);
            float recoil = Mathf.Sin(age * 22f) * Ease(0f, 0.16f, age) * 0.023f;
            float lean = (Mathf.Lerp(0.998f, 0.45f, reach) + recoil)
                * (1f - Ease(DragonbornTransformLava.FeedEnd, DragonbornTransformLava.PoseEnd, age));
            float heat = RebirthHeat(t, LandReveal);
            ApplyTransformPose(Sweep, lean, 9f * (1f - settle), 3f * lean,
                new Vector2(1f + 0.042f * (1f - settle), 1f - 0.055f * (1f - settle)), heat);
            AdvanceRebirth(t, LandReveal, heat, heavy: true);
            _landingLava?.Advance(age);
        }
        catch (Exception e)
        {
            FallBackToCurrentForm(e);
        }
    }

    private void ApplyTransformPose((string, float)[] pose, float amount, float y, float degrees, Vector2 scale, float heat)
    {
        _activeRig?.SetTransitionPose(pose, amount);
        _transitionPivot!.Position = new Vector2(0f, y);
        _transitionPivot.RotationDegrees = degrees;
        _transitionPivot.Scale = scale;
        _transitionPivot.Modulate = Colors.White.Lerp(HotRim, heat);
        ApplyRebirthMaterial(heat);
    }

    private void FinishTransition(int stage)
    {
        _transitionTween = null;
        if (_transitionDead) return;
        ShowStage(stage);
        ClearTransformPose();
        EndLandingDialogue();
        _landingLava?.Finish();
        _landingLava = null;
        _rebirthBurst = null; // Its short ballistic tails finish independently.
        PlayNextTransition();
    }

    private void CancelTransition()
    {
        _transitionTween?.Kill();
        _transitionTween = null;
        EndLandingDialogue();
        _landingLava?.Stop();
        _landingLava = null;
        _rebirthBurst?.Stop();
        _rebirthBurst = null;
        ClearTransformPose();
    }

    private void EndLandingDialogue()
    {
        if (_landingSpeaker is { } speaker)
        {
            _landingSpeaker = null;
            DragonbornVoice.EndLanding(speaker);
        }
        if (GodotObject.IsInstanceValid(_landingBubble) && !_landingBubble!.IsQueuedForDeletion())
        {
            _landingBubble.Hide();
            _landingBubble.QueueFree();
        }
        _landingBubble = null;
    }

    private void ClearTransformPose()
    {
        _activeRig?.SetTransitionPose(null);
        ApplyRebirthMaterial(0f);
        if (_transitionPivot == null) return;
        _transitionPivot.Position = Vector2.Zero;
        _transitionPivot.RotationDegrees = 0f;
        _transitionPivot.Scale = Vector2.One;
        _transitionPivot.Modulate = Colors.White;
    }

    private void FallBackToCurrentForm(Exception e)
    {
        Log.Warn("[DragonbornMod] transform animation failed: " + e.Message);
        CancelTransition();
        if (!_transitionDead) ShowStage(_wantedStage);
    }

    private Vector2? AnchorGlobal(string bone, Vector2 pixel)
    {
        if (_activeRig?.BoneAnchorGlobal(bone, pixel) is { } point) return point;
        return _sprite?.Texture == null ? null : _sprite.ToGlobal(pixel - _sprite.Texture.GetSize() * 0.5f);
    }

    private Vector2? LandingMouth()
    {
        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || _transitionDead || _stage != 2) return null;
        return AnchorGlobal("head", new Vector2(528f, 122f));
    }

    private void SpawnRisePool()
    {
        if (_transitionJetStarted) return;
        _transitionJetStarted = true;
        if (NCombatRoom.Instance?.CombatVfxContainer is not { } host) return;
        Vector2 floor = ToGlobal(new Vector2(0f, -2f));
        var inv = host.GetGlobalTransform().AffineInverse();
        Vector2 at = inv * floor;
        float scale = (inv * ToGlobal(Vector2.Right * 128f)).DistanceTo(inv * ToGlobal(Vector2.Zero));
        if (scale > 1f) DragonbornLavaRing.Play(host, at, scale, duration: 2.75f, opening: 0.36f);
    }

    private void ShowLandingLine()
    {
        try
        {
            if (NCombatRoom.Instance?.CombatVfxContainer is not { } host || !host.IsInsideTree()) return;
            if (AnchorGlobal("head", new Vector2(414f, 25f)) is not { } hornLeft ||
                AnchorGlobal("head", new Vector2(550f, 25f)) is not { } hornRight) return;

            // Use the upper silhouette, not the mouth. Reserve space for head movement and rotation.
            var canvas = host.GetCanvasTransform();
            var hostToViewport = host.GetGlobalTransformWithCanvas();
            Vector2 left = canvas * hornLeft;
            Vector2 right = canvas * hornRight;
            float sx = hostToViewport.X.Length();
            float sy = hostToViewport.Y.Length();
            if (sx < 0.001f || sy < 0.001f) return;
            Rect2 viewport = host.GetViewportRect();
            float headY = Mathf.Min(left.Y, right.Y);
            float margin = (canvas * ToGlobal(Vector2.Up * 27f)).DistanceTo(canvas * GlobalPosition);
            Vector2 shown = new((left.X + right.X) * 0.5f, headY - margin);
            float widthFit = (viewport.Size.X - 16f) / (312f * sx);
            float heightFit = (shown.Y - viewport.Position.Y - 10f) / (151f * sy);
            float fit = Mathf.Clamp(Mathf.Min(widthFit, heightFit), 0.62f, 1f);
            float minX = viewport.Position.X + 8f + 88f * sx * fit;
            float maxX = viewport.End.X - 8f - 216f * sx * fit;
            float minY = viewport.Position.Y + 10f + 151f * sy * fit;
            if (shown.Y < minY)
            {
                // Exceptionally little room above the horns: put it to the side, never over them.
                float asideRight = Mathf.Max(left.X, right.X) + 34f * sx + 88f * sx * fit;
                float asideLeft = Mathf.Min(left.X, right.X) - 34f * sx - 216f * sx * fit;
                if (asideRight <= maxX) shown.X = asideRight;
                else if (asideLeft >= minX) shown.X = asideLeft;
                shown.Y = minY;
            }
            if (maxX > minX) shown.X = Mathf.Clamp(shown.X, minX, maxX);
            var bubble = NSpeechBubbleVfx.Create(LandingLine, DialogueSide.Left, canvas.AffineInverse() * shown, 3.25, VfxColor.Red);
            if (bubble == null) return;
            _landingBubble = bubble;
            bubble.MouseFilter = Control.MouseFilterEnum.Ignore;
            bubble.Scale = Vector2.One * fit;
            host.AddChild(bubble);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] transform speech failed: " + e.Message);
        }
    }

    private void SpawnLandingLava()
    {
        if (_transitionJetStarted) return;
        _transitionJetStarted = true;
        try
        {
            var room = NCombatRoom.Instance;
            if (_transitionDead || room == null || LandingMouth() is not { } mouth) return;
            if (GetParent() is not NCreature owner) return;
            var ownerSpace = owner.GetGlobalTransform();
            Vector2 floor = ownerSpace * (Vector2.Up * 2f);
            float unit = (ownerSpace * Vector2.Right).DistanceTo(ownerSpace.Origin);
            if (unit <= 0.001f) return;
            // Snapshot the arena contact points, never the moving combat sprites.
            var enemies = new List<DragonbornTransformLava.Foot>();
            foreach (var node in room.CreatureNodes)
            {
                if (!GodotObject.IsInstanceValid(node) || !node.IsInsideTree() || !node.Entity.IsEnemy || !node.Entity.IsAlive) continue;
                Vector2 feet = node.GetGlobalTransform() * (Vector2.Up * 2f);
                float width = node.Hitbox.GetGlobalRect().Size.X / unit;
                enemies.Add(new DragonbornTransformLava.Foot(feet, Mathf.Clamp(width * 0.42f, 28f, 176f)));
            }
            _landingLava = DragonbornTransformLava.Create(room, floor, unit, enemies, mouth, LandingMouth);
        }
        catch (Exception e)
        {
            Log.Warn("[DragonbornMod] transform lava failed: " + e.Message);
        }
    }

    private static float Progress(float lo, float hi, float t) => Mathf.Clamp((t - lo) / (hi - lo), 0f, 1f);
    private static float Ease(float lo, float hi, float t)
    {
        float u = Progress(lo, hi, t);
        return u * u * (3f - 2f * u);
    }
}

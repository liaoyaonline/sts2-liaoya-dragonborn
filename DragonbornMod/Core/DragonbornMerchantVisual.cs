using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;

namespace DragonbornMod.Core;

/// <summary>
/// 商店房间里的龙裔顾客外观：龙裔是进店消费的顾客，不是商人，因此直接使用第一形态日常立绘（characters/stage0），
/// 不换商旅服装。保留原版 NMerchantCharacter 节点（结算时仍会调用 PlayAnimation），隐藏其铁甲战士骨架立绘，
/// 在同一位置挂上第一形态立绘与待机动画（呼吸、轻摆、托火手火焰光斑闪动、余烬粒子、脚底阴影）。
/// </summary>
public static class DragonbornMerchantVisual
{
    private const string VisualName = "DragonbornMerchantCustomVisual";
    private const float DisplayHeight = 500f;
    private const float FlameU = 0.90f;
    private const float FlameV = 0.22f;

    private sealed class MerchantState
    {
        public Node2D Visual = null!;
        public Node2D BodyPivot = null!;
        public Sprite2D Aura = null!;
        public Sprite2D FlameGlow = null!;
        public CpuParticles2D Embers = null!;
        public readonly List<Tween> Tweens = new();
        public bool Dying;
    }

    private static readonly Dictionary<ulong, MerchantState> States = new();

    public static void Attach(NMerchantCharacter node)
    {
        try
        {
            if (node == null || !GodotObject.IsInstanceValid(node)) return;
            PruneInvalidStates();
            ulong id = node.GetInstanceId();
            if (States.ContainsKey(id) || node.GetNodeOrNull(VisualName) != null) return;

            Texture2D? tex = DragonArt.Load("characters/stage0");
            if (tex == null) return;

            // 保留原骨骼节点作为隐藏子节点：NMerchantCharacter.PlayAnimation 与结算退场仍会访问第一个子节点。
            foreach (Node child in node.GetChildren())
            {
                if (child is CanvasItem canvasItem) canvasItem.Visible = false;
            }

            var visual = new Node2D { Name = VisualName };
            node.AddChild(visual);

            var soft = DragonFireUtil.SoftDot();
            var additive = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

            var shadow = new Sprite2D
            {
                Name = "ContactShadow",
                Texture = soft,
                Position = new Vector2(0f, -2f),
                Scale = new Vector2(4.2f, 0.62f),
                Modulate = new Color(0.018f, 0.012f, 0.012f, 0.80f)
            };
            visual.AddChild(shadow);

            var aura = new Sprite2D
            {
                Name = "FireAura",
                Texture = soft,
                Material = additive,
                Position = new Vector2(0f, -250f),
                Scale = new Vector2(5.4f, 6.5f),
                Modulate = new Color(1f, 0.255f, 0.055f, 0.10f)
            };
            visual.AddChild(aura);

            var bodyPivot = new Node2D { Name = "BodyPivot" };
            visual.AddChild(bodyPivot);

            Vector2 texSize = tex.GetSize();
            float scale = DisplayHeight / Mathf.Max(1f, texSize.Y);
            float drawWidth = texSize.X * scale;
            var body = new Sprite2D
            {
                Name = "FirstFormBody",
                Texture = tex,
                Position = new Vector2(0f, -DisplayHeight * 0.5f),
                Scale = new Vector2(scale, scale)
            };
            bodyPivot.AddChild(body);

            // 第一形态立绘里龙裔左手托火：光斑只跟在这团火上做呼吸式闪烁，不额外添加任何职业道具。
            var flameGlow = new Sprite2D
            {
                Name = "FlameGlow",
                Texture = soft,
                Material = additive,
                Position = new Vector2((FlameU - 0.5f) * drawWidth, -DisplayHeight + FlameV * DisplayHeight),
                Scale = new Vector2(1.22f, 1.22f),
                Modulate = new Color(1f, 0.62f, 0.18f, 0.32f)
            };
            bodyPivot.AddChild(flameGlow);

            var embers = new CpuParticles2D
            {
                Name = "CustomerEmbers",
                Texture = DragonFireUtil.EmberSpark(),
                Material = additive,
                Position = new Vector2(62f, -255f),
                Amount = 12,
                Lifetime = 2.5,
                LifetimeRandomness = 0.65f,
                Preprocess = 1.2,
                Randomness = 0.75f,
                EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
                EmissionRectExtents = new Vector2(92f, 175f),
                Direction = new Vector2(0f, -1f),
                Spread = 34f,
                Gravity = new Vector2(0f, -12f),
                InitialVelocityMin = 8f,
                InitialVelocityMax = 26f,
                AngularVelocityMin = -28f,
                AngularVelocityMax = 28f,
                ScaleAmountMin = 0.045f,
                ScaleAmountMax = 0.115f,
                Color = Colors.White,
                ColorRamp = MakeRamp(
                    new[] { 0f, 0.15f, 0.60f, 1f },
                    new[]
                    {
                        new Color(1f, 0.90f, 0.50f, 0f),
                        new Color(1f, 0.73f, 0.28f, 0.95f),
                        new Color(1f, 0.27f, 0.055f, 0.72f),
                        new Color(0.36f, 0.02f, 0.01f, 0f)
                    }),
                Emitting = true
            };
            visual.AddChild(embers);

            var state = new MerchantState
            {
                Visual = visual,
                BodyPivot = bodyPivot,
                Aura = aura,
                FlameGlow = flameGlow,
                Embers = embers
            };
            States[id] = state;

            var breath = bodyPivot.CreateTween().SetLoops();
            breath.TweenProperty(bodyPivot, "position:y", -3.8f, 1.75)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            breath.TweenProperty(bodyPivot, "position:y", 0.5f, 2.05)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            state.Tweens.Add(breath);

            var sway = bodyPivot.CreateTween().SetLoops();
            sway.TweenProperty(bodyPivot, "rotation_degrees", 0.45f, 2.4)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            sway.TweenProperty(bodyPivot, "rotation_degrees", -0.35f, 2.7)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            state.Tweens.Add(sway);

            var auraPulse = aura.CreateTween().SetLoops();
            auraPulse.TweenProperty(aura, "modulate:a", 0.17f, 1.8)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            auraPulse.TweenProperty(aura, "modulate:a", 0.075f, 2.2)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            state.Tweens.Add(auraPulse);

            var flamePulse = flameGlow.CreateTween().SetLoops();
            flamePulse.TweenProperty(flameGlow, "scale", new Vector2(1.48f, 1.48f), 0.62)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            flamePulse.TweenProperty(flameGlow, "scale", new Vector2(1.08f, 1.08f), 0.86)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            state.Tweens.Add(flamePulse);

            var flameFlicker = flameGlow.CreateTween().SetLoops();
            flameFlicker.TweenProperty(flameGlow, "modulate:a", 0.56f, 0.62)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            flameFlicker.TweenProperty(flameGlow, "modulate:a", 0.24f, 0.86)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            state.Tweens.Add(flameFlicker);

            // 结算时游戏会先 PlayAnimation("die") 再把节点 Reparent 到结算容器；
            // 退场淡出期间不能清理 Tween，否则正在播放的淡出会被误杀。残留状态留到下次进店时清。
            node.TreeExiting += () =>
            {
                if (!state.Dying) Cleanup(id);
            };
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("merchant visual attach failed: " + e.Message);
        }
    }

    private static void PruneInvalidStates()
    {
        if (States.Count == 0) return;
        List<ulong>? dead = null;
        foreach (KeyValuePair<ulong, MerchantState> pair in States)
        {
            if (!GodotObject.IsInstanceValid(pair.Value.Visual))
                (dead ??= new List<ulong>()).Add(pair.Key);
        }
        if (dead == null) return;
        foreach (ulong key in dead) States.Remove(key);
    }

    public static void OnPlayAnimation(NMerchantCharacter node, string anim)
    {
        try
        {
            if (node == null || !GodotObject.IsInstanceValid(node)) return;
            if (!States.TryGetValue(node.GetInstanceId(), out MerchantState? state) || state.Dying) return;
            if (!string.Equals(anim, "die", StringComparison.OrdinalIgnoreCase)) return;

            state.Dying = true;
            foreach (Tween tween in state.Tweens)
            {
                try
                {
                    if (tween != null && GodotObject.IsInstanceValid(tween)) tween.Kill();
                }
                catch { /* ignore */ }
            }
            state.Tweens.Clear();
            if (GodotObject.IsInstanceValid(state.Embers)) state.Embers.Emitting = false;

            var fade = state.Visual.CreateTween().SetParallel();
            fade.TweenProperty(state.Visual, "rotation_degrees", -8f, 0.85)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            fade.TweenProperty(state.Visual, "position:y", 8f, 0.85)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
            fade.TweenProperty(state.Visual, "modulate:a", 0f, 0.85)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
            state.Tweens.Add(fade);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("merchant death animation failed: " + e.Message);
        }
    }

    private static void Cleanup(ulong id)
    {
        if (!States.TryGetValue(id, out MerchantState? state)) return;
        foreach (Tween tween in state.Tweens)
        {
            try
            {
                if (tween != null && GodotObject.IsInstanceValid(tween)) tween.Kill();
            }
            catch { /* ignore */ }
        }
        state.Tweens.Clear();
        States.Remove(id);
    }

    private static Gradient MakeRamp(float[] offsets, Color[] colors)
    {
        var gradient = new Gradient();
        gradient.SetOffsets(offsets);
        gradient.SetColors(colors);
        return gradient;
    }
}

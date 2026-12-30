using System;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using DragonbornMod.Cards;
using DragonbornMod.Characters;

namespace DragonbornMod.Core;

/// <summary>
/// 龙裔出牌拖尾：沿用原版 CardTrail 场景的 Line2D + 粒子结构，把铁甲战士的旧配色替换为
/// 三层熔火流线（暗红焰边 / 橙金焰心 / 白热细芯）与上飘余烬；只对龙裔的牌生效。
/// </summary>
public static class DragonbornCardTrailStyle
{
    private const string StyledMeta = "dragonborn_flame_trail";

    public static bool IsDragonbornCard(Control? card)
    {
        try
        {
            if (card is not NCard node) return false;
            CardModel? model = node.Model;
            if (model == null) return false;
            if (model.Owner?.Character is Dragonborn) return true;
            // 洗牌/生成等极早期阶段 Owner 可能尚未填入；模组自有卡牌类型同样可识别。
            return model is DragonCard || model is MonsterTreasureCard;
        }
        catch
        {
            return false;
        }
    }

    public static void Style(NCardTrailVfx vfx)
    {
        try
        {
            if (vfx == null || !GodotObject.IsInstanceValid(vfx)) return;
            if (vfx.HasMeta(StyledMeta)) return;
            vfx.SetMeta(StyledMeta, true);

            Node? trails = vfx.GetNodeOrNull("Trails");
            Node? sprites = vfx.GetNodeOrNull("Sprites");
            Line2D? outer = vfx.GetNodeOrNull<Line2D>("Trails/OuterTrail");
            Line2D? inner = vfx.GetNodeOrNull<Line2D>("Trails/InnerTrail");
            if (trails == null || sprites == null || outer == null || inner == null) return;

            // 外层：暗红余烬向橙红过渡，宽度更豪放。
            outer.Width = 112f;
            outer.Modulate = Colors.White;
            outer.DefaultColor = Colors.White;
            outer.Gradient = Ramp(
                new[] { 0f, 0.10f, 0.40f, 0.76f, 1f },
                new[]
                {
                    new Color(0.28f, 0.015f, 0.012f, 0f),
                    new Color(0.28f, 0.015f, 0.012f, 0.30f),
                    new Color(0.80f, 0.07f, 0.018f, 0.60f),
                    new Color(1f, 0.31f, 0.045f, 0.84f),
                    new Color(1f, 0.63f, 0.17f, 0.90f)
                });

            // 内层：熔金主焰。
            inner.Width = 48f;
            inner.Modulate = Colors.White;
            inner.DefaultColor = Colors.White;
            inner.Gradient = Ramp(
                new[] { 0f, 0.14f, 0.52f, 0.84f, 1f },
                new[]
                {
                    new Color(1f, 0.35f, 0.04f, 0f),
                    new Color(1f, 0.35f, 0.04f, 0.25f),
                    new Color(1f, 0.61f, 0.16f, 0.56f),
                    new Color(1f, 0.82f, 0.40f, 0.80f),
                    new Color(1f, 0.94f, 0.68f, 0.90f)
                });

            // 白热细芯：从内层复制，沿用 NCardTrail 脚本与宽度曲线。
            if (inner.Duplicate() is Line2D core)
            {
                core.Name = "CoreTrail";
                trails.AddChild(core);
                core.Width = 18f;
                core.Modulate = Colors.White;
                core.DefaultColor = Colors.White;
                core.Gradient = Ramp(
                    new[] { 0f, 0.24f, 0.58f, 0.86f, 1f },
                    new[]
                    {
                        new Color(1f, 0.88f, 0.52f, 0f),
                        new Color(1f, 0.88f, 0.52f, 0.18f),
                        new Color(1f, 0.90f, 0.58f, 0.42f),
                        new Color(1f, 0.96f, 0.78f, 0.74f),
                        new Color(1f, 1f, 0.93f, 0.94f)
                    });
            }

            // 拖尾后的小卡剪影：只保留暗红与金色两重，避免旧版红黄割裂。
            if (sprites.GetNodeOrNull<Sprite2D>("Sprite2D2") is Sprite2D silhouette)
                silhouette.Modulate = new Color(0.96f, 0.16f, 0.03f, 0.70f);
            if (sprites.GetNodeOrNull<Sprite2D>("Sprite2D3") is Sprite2D silhouetteGlow)
                silhouetteGlow.Modulate = new Color(1f, 0.63f, 0.17f, 0.48f);

            if (sprites.GetNodeOrNull<CpuParticles2D>("BigSparks") is CpuParticles2D big)
            {
                big.Amount = 36;
                big.Lifetime = 1.65;
                big.LifetimeRandomness = 0.75f;
                big.Randomness = 0.60f;
                big.EmissionRectExtents = new Vector2(20f, 22f);
                big.Direction = new Vector2(4f, -14f);
                big.Gravity = new Vector2(0f, -5f);
                big.InitialVelocityMin = 16f;
                big.InitialVelocityMax = 38f;
                big.DampingMin = 1f;
                big.DampingMax = 4f;
                big.AngularVelocityMin = -55f;
                big.AngularVelocityMax = 55f;
                big.ScaleAmountMin = 0.18f;
                big.ScaleAmountMax = 0.54f;
                big.Color = Colors.White;
                big.ColorRamp = Ramp(
                    new[] { 0f, 0.20f, 0.58f, 0.82f, 1f },
                    new[]
                    {
                        new Color(1f, 0.84f, 0.38f, 1f),
                        new Color(1f, 0.48f, 0.10f, 0.90f),
                        new Color(0.72f, 0.07f, 0.025f, 0.60f),
                        new Color(0.36f, 0.015f, 0.01f, 0.24f),
                        new Color(0.20f, 0.01f, 0.01f, 0f)
                    });
            }

            if (sprites.GetNodeOrNull<CpuParticles2D>("LittleSparks") is CpuParticles2D little)
            {
                little.Texture = DragonFireUtil.EmberSpark();
                little.Amount = 42;
                little.Lifetime = 0.56;
                little.Explosiveness = 0.46f;
                little.Randomness = 1f;
                little.LifetimeRandomness = 0.8f;
                little.EmissionRectExtents = new Vector2(18f, 20f);
                little.Direction = new Vector2(0f, -1f);
                little.Spread = 38f;
                little.Gravity = new Vector2(0f, 280f);
                little.InitialVelocityMin = 35f;
                little.InitialVelocityMax = 230f;
                little.AngularVelocityMin = -110f;
                little.AngularVelocityMax = 110f;
                little.ScaleAmountMin = 0.045f;
                little.ScaleAmountMax = 0.15f;
                little.Color = Colors.White;
                little.ColorRamp = Ramp(
                    new[] { 0f, 0.22f, 0.64f, 1f },
                    new[]
                    {
                        new Color(1f, 0.96f, 0.68f, 1f),
                        new Color(1f, 0.56f, 0.12f, 1f),
                        new Color(0.76f, 0.09f, 0.025f, 0.78f),
                        new Color(0.30f, 0.015f, 0.01f, 0f)
                    });
            }
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("card trail restyle failed: " + e.Message);
        }
    }

    private static Gradient Ramp(float[] offsets, Color[] colors)
    {
        var gradient = new Gradient();
        gradient.SetOffsets(offsets);
        gradient.SetColors(colors);
        return gradient;
    }
}

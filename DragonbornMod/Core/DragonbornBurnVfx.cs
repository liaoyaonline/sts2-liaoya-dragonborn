using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace DragonbornMod.Core;

/// <summary>
/// 灼烧受伤时复用游戏原版着火特效 vfx/vfx_fire_burning（与「火焰屏障」挂给角色的火焰同一场景）。
/// 同一目标连续结算（爆裂/穿透等）时只保留一个正在燃烧的特效，避免多个粒子节点叠在一起。
/// </summary>
internal static class DragonbornBurnVfx
{
    private static readonly Dictionary<Creature, Node> Active = new();

    internal static void PlayOn(Creature target)
    {
        try
        {
            if (target == null) return;
            Prune();
            var room = NCombatRoom.Instance;
            var host = room?.CombatVfxContainer;
            if (room == null || host == null || !GodotObject.IsInstanceValid(host) || !host.IsInsideTree()) return;
            if (Active.TryGetValue(target, out var existing) && IsPlaying(existing)) return;
            var fx = NFireBurningVfx.Create(target, 0.75f, goingRight: false);
            if (fx == null) return;
            host.AddChild(fx);
            Active[target] = fx;
        }
        catch (Exception e)
        {
            // 表现层不能影响灼烧伤害或回合结算。
            ModEntry.Logger.Warn("burn vfx failed: " + e.Message);
        }
    }

    private static bool IsPlaying(Node node) =>
        GodotObject.IsInstanceValid(node) && node.IsInsideTree() && !node.IsQueuedForDeletion();

    private static void Prune()
    {
        if (Active.Count == 0) return;
        List<Creature>? stale = null;
        foreach (var pair in Active)
            if (!IsPlaying(pair.Value)) (stale ??= new List<Creature>()).Add(pair.Key);
        if (stale == null) return;
        for (int i = 0; i < stale.Count; i++) Active.Remove(stale[i]);
    }
}

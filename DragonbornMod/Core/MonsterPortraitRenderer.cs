using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using DragonbornMod.Cards;

namespace DragonbornMod.Core;

/// <summary>Snapshot the game's complete combat sprite into an ordinary, cached card texture.</summary>
internal static class MonsterPortraitRenderer
{
    private const int CardWidth = 640;
    private const int CardHeight = 480;
    private const int CaptureSize = 768;
    // No verified matching combat scene. Keep the existing art, including for test entries
    // that borrow another character's visuals and the abstract decimillipede segment.
    private static readonly HashSet<string> KeepExisting = new(StringComparer.Ordinal)
    {
        "ATTACK_MOVE_MONSTER", "BIG_DUMMY", "BYRDONIS_NEST", "COCOON", "DECIMILLIPEDE_SEGMENT",
        "DEPRECATED_MONSTER", "GAZING_MOTH", "GEM_EATER", "MOCK_ATTACK_AND_SUMMON_MINION_MONSTER",
        "MOCK_ATTACK_MONSTER", "THE_ARM", "THE_BELL", "THE_DREAMER"
    };

    private sealed record Job(string Entry, string Path, MonsterModel Model, ImageTexture Target);
    private static readonly Dictionary<string, Texture2D> Portraits = new(StringComparer.Ordinal);
    private static readonly Queue<Job> Queue = new();
    private static bool _workerActive;

    public static Texture2D? GetPortrait(MonsterTreasureCard card)
    {
        string entry = card.MonsterEntry;
        return RenderPortrait(entry, () => DragonTreasureArt.GetPortrait(entry)
            ?? DragonArt.Load("cards/" + card.ArtFile)
            ?? ResourceLoader.Load<Texture2D>(card.PortraitPath));
    }

    /// <summary>按怪物条目渲染卡面（用于机器人三选一选项牌等非财宝卡的怪物立绘）。</summary>
    public static Texture2D? GetPortraitForEntry(string entry, string fallbackPortraitPath)
    {
        return RenderPortrait(entry, () => DragonTreasureArt.GetPortrait(entry)
            ?? ResourceLoader.Load<Texture2D>(fallbackPortraitPath));
    }

    private static Texture2D? RenderPortrait(string entry, Func<Texture2D?> fallbackProvider)
    {
        if (KeepExisting.Contains(entry)) return null;
        if (Portraits.TryGetValue(entry, out var portrait)) return portrait;
        if (Engine.GetMainLoop() is not SceneTree tree) return null;

        string path = $"res://scenes/creature_visuals/{entry.ToLowerInvariant()}.tscn";
        if (!ResourceLoader.Exists(path, "PackedScene")) return null;
        var model = ModelDb.GetByIdOrNull<MonsterModel>(new ModelId("MONSTER", entry));
        if (model == null) return null;

        // A TextureRect may already hold the texture by the time the viewport is drawn.
        // Update that same ImageTexture once ready rather than replacing it in the cache.
        var fallback = fallbackProvider();
        using var image = fallback?.GetImage();
        if (image == null || image.IsEmpty()) return null;
        if (image.IsCompressed() && image.Decompress() != Error.Ok) return null;
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        if (image.GetWidth() != CardWidth || image.GetHeight() != CardHeight)
            image.Resize(CardWidth, CardHeight, Image.Interpolation.Lanczos);
        var target = ImageTexture.CreateFromImage(image);
        Portraits.Add(entry, target);
        Queue.Enqueue(new Job(entry, path, model, target));
        if (!_workerActive)
        {
            _workerActive = true;
            Callable.From(() => { _ = RenderQueueAsync(tree); }).CallDeferred();
        }
        return target;
    }

    private static async Task RenderQueueAsync(SceneTree tree)
    {
        try
        {
            while (Queue.TryDequeue(out var job))
            {
                try { await RenderAsync(tree, job); }
                catch (Exception ex) { ModEntry.Logger.Warn($"monster portrait {job.Entry}: {ex.Message}"); }
            }
        }
        finally { _workerActive = false; }
    }

    private static Rect2 ProjectBounds(Transform2D transform, Rect2 local)
    {
        var position = local.Position;
        var end = local.End;
        return new Rect2(transform * position, Vector2.Zero)
            .Expand(transform * new Vector2(end.X, position.Y))
            .Expand(transform * new Vector2(position.X, end.Y))
            .Expand(transform * end);
    }

    private static async Task RenderAsync(SceneTree tree, Job job)
    {
        var scene = ResourceLoader.Load<PackedScene>(job.Path);
        if (scene == null) return;
        var viewport = new SubViewport
        {
            Size = new Vector2I(CaptureSize, CaptureSize),
            World2D = new World2D(),
            Disable3D = true,
            TransparentBg = true,
            GuiDisableInput = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
        };
        try
        {
            var anchor = new Node2D();
            viewport.AddChild(anchor);
            var visuals = scene.Instantiate<NCreatureVisuals>();
            anchor.AddChild(visuals);
            tree.Root.AddChild(viewport);
            var model = job.Model.ToMutable();
            if (visuals.SpineBody is { } spine)
            {
                _ = model.GenerateAnimator(spine);
                visuals.SetUpSkin(model);
            }
            visuals.UpdatePhobiaMode(model);

            // Allow Spine to apply its idle pose. Use the skeleton bounds like the
            // game's monster fade effect, and use the scene's Bounds for static sprites.
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            var hitbox = visuals.Bounds;
            var bounds = ProjectBounds(hitbox.GetGlobalTransform(), new Rect2(Vector2.Zero, hitbox.Size));
            if (!visuals.IsUsingPhobiaModeBody && visuals.SpineBody?.GetSkeleton() is { } skeleton)
            {
                var spineBounds = skeleton.GetBounds();
                if (spineBounds.Size.X > 0 && spineBounds.Size.Y > 0)
                    bounds = ProjectBounds(visuals.GetCurrentBody().GetGlobalTransform(), spineBounds);
            }
            var center = bounds.GetCenter();
            float scale = CaptureSize * 0.72f / Math.Max(64f, Math.Max(bounds.Size.X, bounds.Size.Y));
            for (int attempt = 0; attempt < 3; attempt++, scale *= 0.6f)
            {
                anchor.Scale = Vector2.One * scale;
                anchor.Position = Vector2.One * (CaptureSize / 2f) - center * scale;
                viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
                await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = viewport.GetTexture().GetImage();
                if (image == null || image.IsEmpty()) continue;
                var used = image.GetUsedRect();
                if (used.Size.X < 3 || used.Size.Y < 3 || used.Position.X <= 0 || used.Position.Y <= 0
                    || used.End.X >= CaptureSize || used.End.Y >= CaptureSize) continue;
                using var body = image.GetRegion(used);
                body.Convert(Image.Format.Rgba8);
                using var completed = DragonTreasureArt.ComposePortrait(body, job.Entry);
                job.Target.Update(completed);
                return;
            }
            throw new InvalidOperationException("no complete monster silhouette; retained existing portrait");
        }
        finally { viewport.QueueFree(); }
    }
}

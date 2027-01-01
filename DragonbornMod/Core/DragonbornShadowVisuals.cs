using Godot;

namespace DragonbornMod.Core;

public partial class DragonbornVisuals
{
    private const int ShadowTexSize = 128;
    private const int ShadowFormGuard = 3;
    private const int ShadowFormAir = 4;
    private const int ShadowFormGuardRaised = 5;
    private static readonly Color ShadowTint = new(0.046f, 0.038f, 0.050f);
    private static Texture2D? _shadowTexture;
    private readonly Sprite2D?[] _groundShadows = new Sprite2D?[3];
    private Tween? _shadowTween;

    private readonly record struct ShadowLayer(float Width, float Height, float X, float Y, float Alpha);
    private readonly record struct ShadowStyle(ShadowLayer Body, ShadowLayer Rear, ShadowLayer Front);

    private int ShadowFormForState()
    {
        if (_glideActive) return ShadowFormAir;
        if (_guardForm && !_guardExiting)
            return _guardEntering && !_guardImpacted ? ShadowFormGuardRaised : ShadowFormGuard;
        return Mathf.Clamp(_stage, 0, 2);
    }

    // 每组：身体的宽投影 + 后/左脚接触影 + 前/右脚接触影。坐标以立绘节点地面为基准。
    private static ShadowStyle GroundShadowStyle(int form) => form switch
    {
        0 => new(new(230f, 43f, 1f, -3f, 0.39f), new(91f, 24f, -54f, -1f, 0.32f), new(88f, 23f, 59f, -16f, 0.22f)),
        1 => new(new(304f, 49f, -5f, 3f, 0.30f), new(94f, 25f, -53f, -3f, 0f), new(91f, 25f, 59f, -12f, 0f)),
        2 => new(new(410f, 66f, -5f, -5f, 0.44f), new(143f, 33f, -80f, -2f, 0.32f), new(132f, 30f, 77f, -17f, 0.26f)),
        ShadowFormGuard => new(new(553f, 72f, 19f, -6f, 0.47f), new(187f, 33f, -128f, -10f, 0.30f), new(219f, 36f, 127f, -8f, 0.34f)),
        ShadowFormGuardRaised => new(new(467f, 64f, -10f, -6f, 0.41f), new(164f, 31f, -118f, -11f, 0.29f), new(156f, 29f, 114f, -8f, 0.03f)),
        _ => new(new(337f, 54f, -4f, -4f, 0f), new(118f, 27f, -66f, -2f, 0f), new(109f, 25f, 63f, -14f, 0f)),
    };

    private static Texture2D GroundShadowTexture()
    {
        if (_shadowTexture != null) return _shadowTexture;
        using var image = Image.CreateEmpty(ShadowTexSize, ShadowTexSize, false, Image.Format.Rgba8);
        for (int y = 0; y < ShadowTexSize; y++)
        for (int x = 0; x < ShadowTexSize; x++)
        {
            float u = (x + 0.5f) * (2f / ShadowTexSize) - 1f;
            float v = (y + 0.5f) * (2f / ShadowTexSize) - 1f;
            // 粒子的 SoftDot 衰减太陡，地面上只剩黑心；这里保留宽的软肩，再平滑衰减到透明。
            float t = Mathf.Clamp((Mathf.Sqrt(u * u + v * v) - 0.15f) / 0.85f, 0f, 1f);
            float alpha = 1f - t * t * (3f - 2f * t);
            image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        return _shadowTexture = ImageTexture.CreateFromImage(image);
    }

    private void BuildGroundShadow()
    {
        // 与移动的立绘根分开，攻击冲刺和起飞不把影子带走。
        var ground = new Node2D { Name = "GroundShadow" };
        AddChild(ground);
        MoveChild(ground, 0);
        for (int i = 0; i < _groundShadows.Length; i++)
        {
            var layer = new Sprite2D
            {
                Name = i == 0 ? "Body" : i == 1 ? "RearContact" : "FrontContact",
                Texture = GroundShadowTexture(),
                TextureFilter = CanvasItem.TextureFilterEnum.Linear,
                Modulate = new Color(ShadowTint.R, ShadowTint.G, ShadowTint.B, 0f),
            };
            ground.AddChild(layer);
            _groundShadows[i] = layer;
        }
    }

    private void ApplyGroundShadow(int form, float duration)
    {
        if (_groundShadows[0] == null) return;
        _shadowTween?.Kill();
        _shadowTween = duration > 0.001f && IsInsideTree()
            ? CreateTween().SetParallel(true).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut)
            : null;
        var style = GroundShadowStyle(form);
        ApplyShadowLayer(_groundShadows[0]!, style.Body, duration);
        ApplyShadowLayer(_groundShadows[1]!, style.Rear, duration);
        ApplyShadowLayer(_groundShadows[2]!, style.Front, duration);
    }

    private void ApplyShadowLayer(Sprite2D sprite, ShadowLayer layer, float duration)
    {
        var scale = new Vector2(layer.Width / ShadowTexSize, layer.Height / ShadowTexSize);
        var pos = new Vector2(layer.X, layer.Y);
        var tint = new Color(ShadowTint.R, ShadowTint.G, ShadowTint.B, layer.Alpha);
        if (_shadowTween == null)
        {
            sprite.Scale = scale;
            sprite.Position = pos;
            sprite.Modulate = tint;
            return;
        }
        _shadowTween.TweenProperty(sprite, "scale", scale, duration);
        _shadowTween.TweenProperty(sprite, "position", pos, duration);
        _shadowTween.TweenProperty(sprite, "modulate", tint, duration);
    }
}

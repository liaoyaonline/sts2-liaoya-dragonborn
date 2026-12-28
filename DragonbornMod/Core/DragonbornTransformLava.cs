using System;
using System.Collections.Generic;
using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;

namespace DragonbornMod.Core;

internal sealed class DragonbornTransformLava
{
    internal readonly record struct Foot(Vector2 Global, float Radius);
    private readonly record struct DropSpawn(float Age, Vector2 At, int Seed);

    internal const float ImpactAt = 0.14f;
    internal const float SweepEnd = 1.60f;
    internal const float PoseEnd = 2.00f;
    internal const float FeedEnd = 1.79f;
    private const float Gravity = 560f;
    private const double RumbleSeconds = 2.0;
    private const int JetSteps = 26, PoolSteps = 72;

    // 喷吐/熔岩时间参数（CreateFlight 会覆盖为飞行时间线；旧 Create 走默认落地模式）
    private float _jetStartAge = ImpactAt;
    private float _jetEndAge = SweepEnd;
    private float _drainDuration = 0.42f;
    private float _fadeStartAge = 3.50f;
    private float _fadeEndAge = 5.05f;
    private float _coolStartAge = SweepEnd;
    private float _coolEndAge = 5.05f;
    private float _progressOverride = -1f;

    private readonly DragonbornFxCanvas _ground = new() { Name = "TransformLavaSheet" };
    private readonly Node2D _pitRoot = new() { Name = "TransformLavaPits" };
    private readonly DragonbornFxCanvas _jet = new() { Name = "TransformLavaColumn", ZIndex = 5 };
    private readonly Texture2D _soft = DragonFireUtil.SoftDot();
    private readonly Texture2D _tongue = DragonFireUtil.FlameTongue();
    private readonly Vector2[] _column = new Vector2[(JetSteps + 1) * 2];
    private readonly Vector2[] _pitQuad = new Vector2[4];
    private readonly List<Pit> _pits = new();
    private readonly DragonbornLavaSweepPath _path;
    private readonly NCombatRoom _room;
    private Func<Vector2?>? _readMouth;
    private Vector2 _mouth;
    private float _age;
    private bool _tailReleased, _didJetSfx, _didFirstTouch, _didLanding;
    private readonly List<DropSpawn> _drops = new(240);
    private int _dropSeed;
    private float _lastDropProgress = -1f;
    private NScreenShake? _rumbleHost;
    private ScreenRumbleInstance? _ownedRumble;

    private sealed class Pit
    {
        public Vector2 At;
        public float RadiusX;
        public float RingRadius;
        public float Trigger;
        public int Seed;
        public ColorRect Pool = null!;
        public ShaderMaterial Mat = null!;
    }

    private static class RumbleFields
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        internal static readonly FieldInfo? Host = typeof(NGame).GetField("_screenShake", PrivateInstance);
        internal static readonly FieldInfo? Current = typeof(NScreenShake).GetField("_rumbleInstance", PrivateInstance);
        internal static readonly FieldInfo? Duration = typeof(ShakeInstance).GetField("_duration", PrivateInstance);
        internal static readonly FieldInfo? StartDuration = typeof(ShakeInstance).GetField("_startDuration", PrivateInstance);
    }

    private DragonbornTransformLava(NCombatRoom room, DragonbornLavaSweepPath path, Func<Vector2?> mouth)
    {
        _room = room;
        _path = path;
        _readMouth = mouth;
        // 沿飞行路径依次铺开的岩浆坑：池面用 ColorRect + 与龙息落点相同的熔岩池着色器
        BuildPits();
    }

    private void BuildPits()
    {
        float length = Mathf.Abs(_path.End.X - _path.Start.X);
        if (length < 1f) length = 1f;
        const float baseRadius = 78f;
        const float spacing = 112f;
        int count = Mathf.Clamp(Mathf.CeilToInt(length / spacing) + 1, 2, 22);
        for (int i = 0; i < count; i++)
        {
            float p = i / (float)(count - 1);
            Vector2 at = _path.Impact(p);
            float rx = baseRadius * (0.92f + 0.16f * Noise(i * 7 + 13));
            float pw = rx * 2.95f;
            float ph = Mathf.Max(96f, rx * 1.24f);
            var mat = DragonFireUtil.NewLavaPoolMaterial();
            var pool = new ColorRect
            {
                Position = at + new Vector2(-pw * 0.5f, -ph * 0.5f - 4f),
                Size = new Vector2(pw, ph),
                Color = Colors.White,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Material = mat,
                Visible = false,
            };
            _pitRoot.AddChild(pool);
            _pits.Add(new Pit
            {
                At = at, RadiusX = rx, RingRadius = rx / 0.90f,
                Trigger = 0.005f + 0.950f * p, Seed = i * 17 + 5,
                Pool = pool, Mat = mat,
            });
        }
    }

    internal static DragonbornTransformLava? Create(NCombatRoom room, Vector2 floor, float unit,
        IReadOnlyList<Foot> enemies, Vector2 initialMouth, Func<Vector2?> readMouth)
    {
        var groundHost = room.BackCombatVfxContainer;
        var jetHost = room.SceneContainer;
        if (!groundHost.IsInsideTree() || !jetHost.IsInsideTree()) return null;
        if (Mathf.Abs(groundHost.GetGlobalTransform().Determinant()) < 0.000001f ||
            Mathf.Abs(jetHost.GetGlobalTransform().Determinant()) < 0.000001f) return null;
        var feet = new DragonbornLavaSweepPath.Foot[enemies.Count];
        for (int i = 0; i < feet.Length; ++i)
            feet[i] = new DragonbornLavaSweepPath.Foot((enemies[i].Global - floor) / unit, enemies[i].Radius);

        var fx = new DragonbornTransformLava(room, DragonbornLavaSweepPath.Build(feet), readMouth)
        {
            _mouth = (initialMouth - floor) / unit
        };
        fx._ground.Transform = FrameFor(groundHost, floor, unit);
        fx._pitRoot.Transform = fx._ground.Transform;
        fx._jet.Transform = FrameFor(jetHost, floor, unit);
        fx._ground.OnDraw = fx.DrawGround;
        fx._jet.OnDraw = fx.DrawJet;
        try
        {
            // 先加岩浆坑池面层，再加地面绘制层（碎岩环/火苗/火星/沸腾飞溅/落滴）
            groundHost.AddChild(fx._pitRoot);
            groundHost.AddChild(fx._ground);
            jetHost.AddChild(fx._jet);
            return fx;
        }
        catch
        {
            fx.Stop();
            throw;
        }
    }

    /// <summary>飞龙掠空喷吐：地面路径为“家位置(0) → 屏幕右缘 endX”，进度由外部按龙的位置驱动。</summary>
    internal static DragonbornTransformLava? CreateFlight(NCombatRoom room, Vector2 floor, float unit,
        float endX, Vector2 initialMouth, Func<Vector2?> readMouth)
    {
        var groundHost = room.BackCombatVfxContainer;
        var jetHost = room.SceneContainer;
        if (!groundHost.IsInsideTree() || !jetHost.IsInsideTree()) return null;
        if (Mathf.Abs(groundHost.GetGlobalTransform().Determinant()) < 0.000001f ||
            Mathf.Abs(jetHost.GetGlobalTransform().Determinant()) < 0.000001f) return null;
        var fx = new DragonbornTransformLava(room, DragonbornLavaSweepPath.BuildFlight(0f, endX), readMouth)
        {
            _mouth = (initialMouth - floor) / unit,
            _jetStartAge = DragonbornVisuals.FlightJetStart,
            _jetEndAge = DragonbornVisuals.FlightLeg1,
            _drainDuration = 0.45f,
            _fadeStartAge = 1e9f,
            _fadeEndAge = 1e9f,
            _coolStartAge = 1e9f,
            _coolEndAge = 1e9f,
            _progressOverride = 0f,
        };
        fx._ground.Transform = FrameFor(groundHost, floor, unit);
        fx._pitRoot.Transform = fx._ground.Transform;
        fx._jet.Transform = FrameFor(jetHost, floor, unit);
        fx._ground.OnDraw = fx.DrawGround;
        fx._jet.OnDraw = fx.DrawJet;
        try
        {
            // 先加岩浆坑池面层，再加地面绘制层（碎岩环/火苗/火星/沸腾飞溅/落滴）
            groundHost.AddChild(fx._pitRoot);
            groundHost.AddChild(fx._ground);
            jetHost.AddChild(fx._jet);
            return fx;
        }
        catch
        {
            fx.Stop();
            throw;
        }
    }

    private static Transform2D FrameFor(CanvasItem host, Vector2 floor, float unit)
    {
        var inverse = host.GetGlobalTransform().AffineInverse();
        Vector2 origin = inverse * floor;
        return new Transform2D(inverse * (floor + Vector2.Right * unit) - origin,
            inverse * (floor + Vector2.Down * unit) - origin, origin);
    }

    internal void SetProgress(float progress)
    {
        _progressOverride = Mathf.Clamp(progress, 0f, 1f);
    }

    internal void Advance(float age)
    {
        _age = age;
        if (!_didJetSfx && age >= _jetStartAge)
        {
            _didJetSfx = true;
            DragonbornTransformSfx.PlayJet();
        }
        UpdatePits();
        if (GodotObject.IsInstanceValid(_ground) && !_ground.IsQueuedForDeletion()) _ground.QueueRedraw();
        if (!_tailReleased && GodotObject.IsInstanceValid(_jet) && !_jet.IsQueuedForDeletion())
        {
            if (age <= _jetEndAge + 0.14f && _readMouth?.Invoke() is { } mouth) _mouth = _jet.ToLocal(mouth);
            if (age > _jetEndAge + 0.92f)
            {
                _tailReleased = true;
                Release(_jet);
            }
            else _jet.QueueRedraw();
        }
        if (_progressOverride >= 0f && age >= _jetStartAge && age <= _jetEndAge + 0.05f)
            RecordDropSpawns(age);

        if (!_didFirstTouch && age >= _jetStartAge + 0.05f)
        {
            _didFirstTouch = true;
            PlayFirstTouch();
        }
    }

    private void RecordDropSpawns(float age)
    {
        float p = ProgressValue();
        if (_drops.Count > 0 && p - _lastDropProgress < 0.030f) return;
        _lastDropProgress = p;
        Vector2 hit = _path.Impact(p);
        int seed = ++_dropSeed;
        for (int j = 0; j < 2; ++j)
            _drops.Add(new DropSpawn(age - j * 0.0045f, hit, seed * 7 + j));
        if (_drops.Count > 140) _drops.RemoveRange(0, _drops.Count - 100);
    }

    /// <summary>第一趟首次触地的轻量冲击（重击留给回归落地）。</summary>
    private void PlayFirstTouch()
    {
        try
        {
            if (!ReferenceEquals(NCombatRoom.Instance, _room) || !_room.IsInsideTree() || NGame.Instance is not { } game) return;
            game.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short, 55f);
            DragonbornTransformBorder.Pulse(_room);
            var host = _room.BackCombatVfxContainer;
            if (GodotObject.IsInstanceValid(host) && host.IsInsideTree())
                DragonbornImpactShockwave.Play(host, _ground.Transform, _path.Impact(0f));
            DragonbornTransformSfx.PlayImpact();
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("flight first-touch fx failed: " + e.Message);
        }
    }

    /// <summary>回归落地重击：冲击波/焦痕/hitstop/强震屏/长 rumble/边框脉冲。</summary>
    internal void TriggerLandingImpact()
    {
        if (_didLanding) return;
        _didLanding = true;
        PlayImpactShake();
    }

    private void PlayImpactShake()
    {
        if (!ReferenceEquals(NCombatRoom.Instance, _room) || !_room.IsInsideTree() || NGame.Instance is not { } game) return;
        DragonbornTransformSfx.PlayImpact();
        try
        {
            game.DoHitStop(ShakeStrength.Strong, ShakeDuration.Short);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("transform hit stop unavailable: " + e.Message);
        }
        game.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short, 90f);
        game.ScreenRumble(ShakeStrength.Weak, ShakeDuration.Long, RumbleStyle.Rumble);
        DragonbornTransformBorder.Pulse(_room);
        PlayGroundImpact();
        try
        {
            // Keep the game's target, multiplier and falloff; extend only the newly created rumble.
            if (RumbleFields.Host?.GetValue(game) is not NScreenShake host || host.ShakeTarget != _room.SceneContainer ||
                RumbleFields.Current?.GetValue(host) is not ScreenRumbleInstance rumble ||
                RumbleFields.Duration is not { } duration || RumbleFields.StartDuration is not { } startDuration)
                return;
            startDuration.SetValue(rumble, RumbleSeconds);
            duration.SetValue(rumble, RumbleSeconds);
            _rumbleHost = host;
            _ownedRumble = rumble;
        }
        catch (Exception e)
        {
            // The stock rumble still plays if the game's internal duration fields change.
            ModEntry.Logger.Warn("custom landing rumble duration unavailable: " + e.Message);
        }
    }

    private void PlayGroundImpact()
    {
        try
        {
            var host = _room.BackCombatVfxContainer;
            if (!GodotObject.IsInstanceValid(host) || !host.IsInsideTree()) return;
            Vector2 hit = _path.Impact(0f);
            Transform2D frame = _ground.Transform;
            DragonbornImpactShockwave.Play(host, frame, hit);
            DragonbornScorchMark.Place(_room, host, frame, hit);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("landing impact fx failed: " + e.Message);
        }
    }

    private void StopOwnedRumble()
    {
        var host = _rumbleHost;
        var rumble = _ownedRumble;
        _rumbleHost = null;
        _ownedRumble = null;
        if (rumble != null && GodotObject.IsInstanceValid(host) && RumbleFields.Current is { } current &&
            ReferenceEquals(current.GetValue(host), rumble))
            current.SetValue(host, null);
    }

    internal void Finish()
    {
        BeginCooldown(1.50f, 1.55f);
    }

    /// <summary>落地后保持沸腾 hold 秒，再用 fade 秒渐暗消退，然后自行释放。</summary>
    internal void BeginCooldown(float hold, float fade)
    {
        _readMouth = null;
        if (!GodotObject.IsInstanceValid(_ground) || !_ground.IsInsideTree() || _ground.IsQueuedForDeletion())
        {
            Stop();
            return;
        }
        float from = Mathf.Max(_age, _jetEndAge);
        _fadeStartAge = from + Mathf.Max(0f, hold);
        _fadeEndAge = _fadeStartAge + Mathf.Max(0.05f, fade);
        _coolStartAge = _fadeStartAge;
        _coolEndAge = _fadeEndAge;
        var tail = _ground.CreateTween();
        tail.TweenMethod(Callable.From<float>(Advance), from, _fadeEndAge, _fadeEndAge - from);
        tail.TweenCallback(Callable.From(Stop));
    }

    internal void Stop()
    {
        StopOwnedRumble();
        _readMouth = null;
        Release(_jet);
        ReleasePits();
        Release(_ground);
    }

    private void ReleasePits()
    {
        if (!GodotObject.IsInstanceValid(_pitRoot) || _pitRoot.IsQueuedForDeletion()) return;
        _pitRoot.Hide();
        _pitRoot.QueueFree();
    }

    private static void Release(DragonbornFxCanvas node)
    {
        if (!GodotObject.IsInstanceValid(node) || node.IsQueuedForDeletion()) return;
        node.OnDraw = null;
        node.Hide();
        node.QueueFree();
    }

    private float ProgressValue()
    {
        if (_progressOverride >= 0f) return Mathf.Clamp(_progressOverride, 0f, 1f);
        float u = Mathf.Clamp((_age - _jetStartAge) / Mathf.Max(0.01f, _jetEndAge - _jetStartAge), 0f, 1f);
        return Mathf.Lerp(u, Smooth(u), 0.43f);
    }

    private void DrawJet()
    {
        float u = ProgressValue();
        Vector2 hit = _path.Impact(u);
        float front = Smooth((_age - _jetStartAge) / 0.10f);
        float tail = Smooth((_age - _jetEndAge) / Mathf.Max(0.05f, _drainDuration));
        float alpha = Smooth((_age - _jetStartAge) / 0.09f) * (1f - 0.65f * tail);
        if (_age >= _jetStartAge - 0.02f && front - tail > 0.008f)
        {
            JetBand(hit, tail, front, 51f, 0f, new Color(0.69f, 0.055f, 0.014f, alpha * 0.81f));
            JetBand(hit, tail, front, 42f, 0f, new Color(0.95f, 0.16f, 0.024f, alpha * 0.96f));
            JetBand(hit, tail, front, 30f, 0f, new Color(1f, 0.34f, 0.046f, alpha * 0.95f));
            JetBand(hit, tail, front, 15.6f, 0.10f, new Color(1f, 0.75f, 0.245f, alpha * 0.89f));
            JetBand(hit, tail, front, 8.2f, -0.43f, new Color(1f, 0.52f, 0.105f, alpha * 0.78f));
            _jet.DrawSoft(_soft, _mouth, 27f, 21f, new Color(1f, 0.36f, 0.047f, alpha * (1f - tail)));
            DrawJetVeins(hit, tail, front, alpha);
        }
        if (_age < _jetStartAge) return;

        float wet = 1f - Smooth((_age - _jetEndAge) / 0.42f);
        if (wet > 0f)
        {
            _jet.DrawSoft(_soft, hit + Vector2.Up * 6f, 68f, 25f, new Color(1f, 0.31f, 0.03f, 0.81f * wet));
            _jet.DrawSoft(_soft, hit, 35f, 12f, new Color(1f, 0.80f, 0.22f, 0.82f * wet));
        }
        float open = _age - _jetStartAge;
        for (int i = 0; i < 12; ++i) DrawDrop(_path.Impact(0f), open - i * 0.0045f, i + 439, 1.27f);
        for (int d = 0; d < _drops.Count; ++d)
        {
            var spawn = _drops[d];
            float age = _age - spawn.Age;
            if (age <= 0f || age > 2.4f) continue;
            for (int j = 0; j < 2; ++j) DrawDrop(spawn.At, age - j * 0.0063f, 30 + spawn.Seed + j, 1f);
        }
    }

    private Vector2 JetPoint(Vector2 hit, float u, out Vector2 side)
    {
        Vector2 delta = hit - _mouth;
        float length = delta.Length();
        float arc = Mathf.Min(length * 0.21f, Mathf.Clamp(Mathf.Abs(delta.X) * 0.11f, 17f, 61f));
        // Parallel cross-sections keep every band simple even at short, nearly vertical angles.
        side = length > 0.01f ? (delta / length).Orthogonal() : Vector2.Right;
        Vector2 at = _mouth.Lerp(hit, u) + Vector2.Up * (arc * u * (1f - u));
        return at + side * (Mathf.Sin(u * Mathf.Pi) * (4.7f * Mathf.Sin(u * 32f - _age * 31f)
            + 1.9f * Mathf.Sin(u * 67f - _age * 52f)));
    }

    private void JetBand(Vector2 hit, float tail, float front, float width, float offset, Color color)
    {
        for (int i = 0; i <= JetSteps; ++i)
        {
            float s = i / (float)JetSteps;
            float u = Mathf.Lerp(tail, front, s);
            Vector2 at = JetPoint(hit, u, out Vector2 side);
            float taper = (0.23f + 0.77f * Smooth(u * 1.43f)) * (0.66f + 0.34f * Smooth((1f - u) / 0.12f));
            float ripple = 1f + 0.11f * Mathf.Sin(u * 27f - _age * 27f) + 0.05f * Mathf.Sin(u * 69f - _age * 46f);
            float thickness = width * taper * ripple * (0.57f + 0.43f * Smooth(s * 7f) * Smooth((1f - s) * 6f));
            at += side * offset * taper * 42f;
            _column[i] = at + side * thickness;
            _column[2 * JetSteps + 1 - i] = at - side * thickness;
        }
        _jet.DrawColoredPolygon(_column, color);
    }

    private void DrawJetVeins(Vector2 hit, float tail, float front, float alpha)
    {
        for (int i = 0; i < 24; ++i)
        {
            float u = Fract((i + 0.32f * Noise(i)) / 24f + _age * 1.72f);
            float len = 0.018f + Noise(i + 115) * 0.049f;
            if (u < tail + len || u > front - 0.025f) continue;
            Vector2 tip = JetPoint(hit, u, out Vector2 s1);
            Vector2 stem = JetPoint(hit, u - len, out Vector2 s0);
            float r = (Noise(i + 29) - 0.5f) * 62f * (0.24f + 0.76f * u);
            Color c = i % 3 == 0 ? new Color(0.47f, 0.084f, 0.027f, alpha * 0.72f)
                : new Color(1f, 0.87f, 0.39f, alpha * 0.81f);
            _jet.DrawLine(stem + s0 * r, tip + s1 * r, c, 1.9f + 2.8f * Noise(i + 57), true);
        }
    }

    private void DrawDrop(Vector2 impact, float t, int seed, float force)
    {
        if (t <= 0f) return;
        float up = (68f + 114f * Noise(seed + 17)) * force;
        float life = 2f * up / Gravity;
        float restitution = 0.17f + 0.11f * Noise(seed + 82);
        float hopTime = life * restitution;
        if (t > life + hopTime) return;
        float angle = Noise(seed + 27) * Mathf.Tau;
        float speed = (81f + 154f * Noise(seed + 3)) * force;
        Vector2 lateral = new(Mathf.Cos(angle) * speed + _path.Direction * 17f, Mathf.Sin(angle) * speed * 0.27f);
        float hop = Mathf.Max(0f, t - life);
        float air = hop > 0f ? hop : t;
        float v = hop > 0f ? up * restitution : up;
        float height = Mathf.Max(0f, (v - 0.5f * Gravity * air) * air);
        Vector2 at = impact + lateral * (Mathf.Min(t, life) + hop * 0.50f) + Vector2.Up * height;
        Vector2 velocity = lateral * (hop > 0f ? 0.50f : 1f) + Vector2.Down * (Gravity * air - v);
        float opacity = Smooth(t / 0.022f) * (1f - 0.87f * Smooth((t - life * 0.59f) / (life * 0.41f + hopTime)));
        float r = (2.2f + 4.2f * Noise(seed + 50)) * (1f - 0.43f * (t / (life + hopTime)));
        _jet.DrawLine(at - velocity * 0.034f, at, new Color(0.98f, 0.23f, 0.027f, opacity * 0.78f), r * 1.38f, true);
        _jet.DrawCircle(at, r * 0.71f, new Color(1f, 0.56f, 0.093f, opacity), antialiased: true);
        _jet.DrawCircle(at + Vector2.Up * r * 0.12f, r * 0.38f, new Color(1f, 0.84f, 0.28f, opacity * 0.95f), antialiased: true);
    }

    private float GroundOpen() => Smooth((_age - _jetStartAge - 0.02f) / 0.28f);

    private float GroundFade()
    {
        if (_age <= _jetStartAge + 0.02f) return 0f;
        float fadeSpan = Mathf.Max(0.05f, _fadeEndAge - _fadeStartAge);
        return GroundOpen() * (1f - Smooth((_age - _fadeStartAge) / fadeSpan));
    }

    private float GroundHeat()
    {
        float coolSpan = Mathf.Max(0.05f, _coolEndAge - _coolStartAge);
        return 1f - 0.86f * Smooth((_age - _coolStartAge) / coolSpan);
    }

    private static float PitOpen(Pit pit, float progress)
    {
        float open = Mathf.Clamp((progress - pit.Trigger) / 0.035f + 0.02f, 0f, 1f);
        return open * open * (3f - 2f * open);
    }

    /// <summary>同步每个岩浆坑的池面着色器（与敌人脚下岩浆坑同一套 LavaPool 材质）。</summary>
    private void UpdatePits()
    {
        if (_pits.Count == 0) return;
        float progress = ProgressValue();
        float fade = GroundFade();
        float heat = GroundHeat();
        for (int i = 0; i < _pits.Count; i++)
        {
            var pit = _pits[i];
            float open = PitOpen(pit, progress);
            bool revealed = open > 0.001f && fade > 0.002f && _age > _jetStartAge;
            if (!GodotObject.IsInstanceValid(pit.Pool)) continue;
            if (pit.Pool.Visible != revealed) pit.Pool.Visible = revealed;
            if (!revealed) continue;
            float pulse = 0.90f + 0.10f * Mathf.Sin((_age + pit.Seed * 0.37f) * 11f);
            pit.Mat.SetShaderParameter("u_time", _age + pit.Seed * 0.43f);
            pit.Mat.SetShaderParameter("u_open", open);
            pit.Mat.SetShaderParameter("u_intensity", fade * Mathf.Lerp(0.80f, 1.0f, heat) * pulse);
            ApplyPitSeam(pit, i, progress, fade);
        }
    }

    /// <summary>相邻坑的浆面在重叠区按互补权重交叉淡化，去掉椭圆叠亮造成的分段。</summary>
    private void ApplyPitSeam(Pit pit, int index, float progress, float fade)
    {
        Pit? prev = index > 0 ? _pits[index - 1] : null;
        Pit? next = index + 1 < _pits.Count ? _pits[index + 1] : null;
        float prevOn = prev != null ? PitReveal(prev, progress, fade) : 0f;
        float nextOn = next != null ? PitReveal(next, progress, fade) : 0f;
        float axis = 1f;
        if (next != null && Mathf.Abs(next.At.X - pit.At.X) > 0.001f) axis = next.At.X < pit.At.X ? -1f : 1f;
        else if (prev != null && Mathf.Abs(pit.At.X - prev.At.X) > 0.001f) axis = prev.At.X > pit.At.X ? -1f : 1f;
        pit.Mat.SetShaderParameter("u_prev_on", prevOn);
        pit.Mat.SetShaderParameter("u_next_on", nextOn);
        pit.Mat.SetShaderParameter("u_prev_dist", prev != null ? Mathf.Abs(pit.At.X - prev.At.X) : 0f);
        pit.Mat.SetShaderParameter("u_next_dist", next != null ? Mathf.Abs(pit.At.X - next.At.X) : 0f);
        pit.Mat.SetShaderParameter("u_half_width", pit.Pool.Size.X * 0.5f);
        pit.Mat.SetShaderParameter("u_axis", axis);
    }

    private static float PitReveal(Pit pit, float progress, float fade)
    {
        float open = PitOpen(pit, progress);
        return open > 0.001f && fade > 0.002f ? Smooth(open) : 0f;
    }

    /// <summary>相邻池面覆盖的碎岩环不再绘制，让中间岩浆带只剩完整外轮廓。</summary>
    private bool CoveredByNeighborPool(int index, Vector2 point, float progress, float fade)
    {
        for (int step = -1; step <= 1; step += 2)
        {
            int other = index + step;
            if (other < 0 || other >= _pits.Count) continue;
            var pit = _pits[other];
            float open = PitOpen(pit, progress);
            if (open <= 0.001f || fade <= 0.002f || !GodotObject.IsInstanceValid(pit.Pool)) continue;
            float halfWidth = pit.Pool.Size.X * 0.5f;
            float yUnit = pit.Pool.Size.Y * 0.21f;
            if (halfWidth < 0.01f || yUnit < 0.01f) continue;
            float dx = (point.X - pit.At.X) / halfWidth;
            float dy = (point.Y - (pit.At.Y - 4f)) / yUnit;
            float radius = Mathf.Lerp(0.55f, 1f, Smooth(open));
            if (Mathf.Sqrt(dx * dx + dy * dy) < radius) return true;
        }
        return false;
    }

    private void DrawGround()
    {
        float fade = GroundFade();
        if (fade < 0.002f) return;
        float heat = GroundHeat();
        float heatVis = fade * Mathf.Clamp((heat - 0.10f) / 0.55f, 0f, 1f);
        float progress = ProgressValue();
        for (int i = 0; i < _pits.Count; i++)
        {
            var pit = _pits[i];
            float open = PitOpen(pit, progress);
            if (open <= 0.001f) continue;
            DrawPitRing(i, pit, open, fade, heat, progress);
            if (heatVis > 0.01f) DrawPitFireAndBoil(pit, open, heatVis, _age);
        }
    }

    /// <summary>每个岩浆坑外圈：与龙息落点同款的熔岩碎岩环；相邻池面覆盖的弧段跳过，仅保留外露边缘。</summary>
    private void DrawPitRing(int index, Pit pit, float open, float fade, float heat, float progress)
    {
        float hot = heat;
        float r = pit.RingRadius * (0.50f + 0.50f * open);
        float age = _age + pit.Seed * 0.31f;
        _ground.DrawSoft(_soft, pit.At + new Vector2(0f, 3f), r * 1.26f, r * 0.32f,
            new Color(0.92f, 0.18f, 0.017f, fade * hot * 0.46f));
        const int sectors = 22;
        for (int i = 0; i < sectors; i++)
        {
            float a = i * Mathf.Tau / sectors;
            float b = (i + 1f) * Mathf.Tau / sectors;
            float mid = (a + b) * 0.5f;
            float wave = (1f + Mathf.Sin(mid * 9f + 1.28f * Mathf.Sin(mid * 6f) - age * 7.4f)) * 0.5f;
            float pulse = (1f + Mathf.Sin(mid * 17f - age * 5.3f)) * 0.5f;
            var rock = new Color(0.25f + 0.32f * hot, 0.038f + 0.057f * hot, 0.015f, fade * 0.90f);
            PitPatch(index, pit.At, a, b + 0.004f, r, -1.25f, 1.40f, rock, progress, fade);
            var molten = new Color(0.68f + 0.32f * hot, 0.095f + hot * (0.18f + 0.34f * wave),
                0.023f + 0.07f * wave * hot, fade * (0.58f + 0.28f * hot));
            PitPatch(index, pit.At, a, b + 0.004f, r, -0.80f + 0.22f * wave, 0.69f + 0.17f * pulse, molten, progress, fade);
            if (hot * (wave + pulse * 0.32f) > 0.40f)
            {
                float line = -0.52f + pulse * 0.83f;
                PitPatch(index, pit.At, a + 0.010f, b - 0.025f, r, line, line + 0.34f,
                    new Color(1f, 0.44f + 0.32f * wave, 0.08f + 0.10f * pulse, fade * hot * (0.44f + wave * 0.44f)),
                    progress, fade);
            }
            if (i % 5 == 0 && hot > 0.3f)
            {
                Vector2 spill = PitEdge(pit.At, mid, r, 1.42f + pulse * 0.86f);
                if (!CoveredByNeighborPool(index, spill, progress, fade))
                    _ground.DrawSoft(_soft, spill, 4.5f + pulse * 7.5f, 2.0f + pulse * 2.8f,
                        new Color(1f, 0.30f + 0.23f * pulse, 0.033f, 0.72f * hot * fade));
            }
        }
    }

    private void PitPatch(int index, Vector2 center, float a, float b, float r, float inner, float outer,
        Color color, float progress, float fade)
    {
        _pitQuad[0] = PitEdge(center, a, r, outer);
        _pitQuad[1] = PitEdge(center, b, r, outer);
        _pitQuad[2] = PitEdge(center, b, r, inner);
        _pitQuad[3] = PitEdge(center, a, r, inner);
        Vector2 sample = PitEdge(center, (a + b) * 0.5f, r, (inner + outer) * 0.5f);
        if (CoveredByNeighborPool(index, sample, progress, fade)) return;
        _ground.DrawColoredPolygon(_pitQuad, color);
    }

    private static Vector2 PitEdge(Vector2 center, float angle, float r, float rim)
    {
        float ripple = Mathf.Sin(angle * 7f + 1.17f) * 0.064f + Mathf.Sin(angle * 13f - 0.32f) * 0.032f;
        float width = 0.15f + 0.041f * Mathf.Sin(angle * 5f + 1.2f);
        float distance = r * (0.94f + ripple + rim * width);
        return center + new Vector2(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance * 0.235f);
    }

    /// <summary>每个岩浆坑上方的火苗、火星与沸腾鼓泡/岩浆飞溅。</summary>
    private void DrawPitFireAndBoil(Pit pit, float open, float heatVis, float t)
    {
        int tongues = Mathf.Clamp(Mathf.RoundToInt(pit.RadiusX / 15f), 4, 6);
        for (int i = 0; i < tongues; i++)
        {
            float ax = Mathf.Abs((i / (float)(tongues - 1) - 0.5f) * 2f);
            float fx = (i / (float)(tongues - 1) - 0.5f) * 2f * pit.RadiusX * 1.02f;
            float seed = i * 1.73f + pit.Seed * 1.37f;
            float edge = 1f - ax;
            float h = pit.RadiusX * (0.52f + 0.18f * edge)
                + pit.RadiusX * (0.16f * Mathf.Sin(t * (8.5f + i * 1.4f) + seed) + 0.08f * Mathf.Sin(t * 16f + seed * 2f));
            h *= Mathf.Lerp(0.55f, 1f, heatVis) * Mathf.Clamp(open * 0.7f + 0.3f, 0f, 1f);
            if (h < 3f) continue;
            float w = h * 0.62f;
            float lean = Mathf.Sin(t * 6.5f + seed * 2.3f) * 0.18f + (fx / Mathf.Max(1f, pit.RadiusX)) * 0.10f;
            float sway = Mathf.Sin(t * 7f + seed * 3f) * 3f;
            float flick = 0.72f + 0.18f * Mathf.Sin(t * 21f + seed) + 0.10f * Mathf.Sin(t * 37f + seed * 1.3f);
            _ground.DrawSetTransform(pit.At + new Vector2(fx + sway, 1f), lean, Vector2.One);
            _ground.DrawTextureRect(_tongue, new Rect2(-w * 0.5f, -h, w, h), false,
                new Color(1f, 0.62f, 0.22f, (0.58f + 0.14f * edge) * flick * heatVis));
            float h2 = h * 0.78f, w2 = w * 0.66f;
            _ground.DrawTextureRect(_tongue, new Rect2(-w2 * 0.5f, -h2 + 1f, w2, h2), false,
                new Color(1f, 0.92f, 0.58f, 0.50f * heatVis * flick));
        }
        _ground.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // 沸腾鼓泡 + 岩浆液飞溅（与敌人脚下的龙息落点岩浆坑共用同一套绘制）
        DragonLavaPitFx.DrawBoil(_ground, pit.At + new Vector2(0f, -4f), pit.RadiusX, t + pit.Seed * 0.57f, heatVis, pit.Seed);

        // 上升火星
        int sparks = Mathf.Clamp(Mathf.RoundToInt(pit.RadiusX / 10f), 5, 9);
        for (int i = 0; i < sparks; i++)
        {
            float cycle = 1.15f + 0.85f * Noise(i * 17 + pit.Seed * 13 + 9);
            float phase = Noise(i * 23 + pit.Seed * 7 + 4);
            float life = Fract(t / cycle + phase);
            float nx = (Noise(i * 31 + pit.Seed * 11 + 3) * 2f - 1f) * 0.72f;
            Vector2 origin = pit.At + new Vector2(nx * pit.RadiusX, -4f);
            float rise = pit.RadiusX * (0.14f + 0.62f * life + 0.16f * Noise(i * 5 + 2));
            float drift = Mathf.Sin(t * 2.1f + phase * 9f) * (0.06f + 0.13f * life) * pit.RadiusX
                + pit.RadiusX * 0.18f * life;
            Vector2 pos = origin + new Vector2(drift, -rise);
            float a = Mathf.Sin(life * Mathf.Pi) * heatVis * (0.55f + 0.45f * Mathf.Sin(t * 21f + i * 1.7f));
            if (a <= 0.015f) continue;
            float r = 1.6f + 1.8f * Noise(i * 19 + pit.Seed);
            _ground.DrawTextureRect(_soft, new Rect2(pos.X - r, pos.Y - r, r * 2f, r * 2f), false,
                new Color(1f, 0.70f, 0.28f, Mathf.Clamp(a, 0f, 1f)));
            float cr = r * 0.45f;
            _ground.DrawTextureRect(_soft, new Rect2(pos.X - cr, pos.Y - cr, cr * 2f, cr * 2f), false,
                new Color(1f, 0.95f, 0.74f, Mathf.Clamp(a, 0f, 1f) * 0.9f));
        }
    }

    private static float Fract(float x) => x - Mathf.Floor(x);
    private static float Noise(int i) => Fract(Mathf.Sin((i + 1) * 37.731f) * 1273.417f);
    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }
}

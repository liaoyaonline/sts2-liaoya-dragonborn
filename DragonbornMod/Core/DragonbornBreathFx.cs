using System;
using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;

namespace DragonbornMod.Core;

/// <summary>可重绘画布：把 _Draw 转发给委托，用于同一特效里的普通混合层（烟雾/焦痕）。</summary>
public partial class DragonbornFxCanvas : Node2D
{
    public Action? OnDraw;

    public override void _Draw()
    {
        OnDraw?.Invoke();
    }

    public void DrawSoft(Texture2D tex, Vector2 pos, float rx, float ry, Color color)
    {
        DrawTextureRect(tex, new Rect2(pos.X - rx, pos.Y - ry, rx * 2f, ry * 2f), false, color);
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================
    // 直接继承 Node2D：不写这份绑定，引擎不会回调虚方法（_Ready/_Process/_Draw 等），节点会“逻辑在跑但画面全空”。

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Draw = "_Draw";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(1);
        list.Add(new MethodInfo(MethodName._Draw,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Draw && args.Count == 0) { _Draw(); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Draw) return true;
        return base.HasGodotClassMethod(in method);
    }
}

/// <summary>程序化火焰共用工具：运行时生成柔边圆形贴图与火焰色带。</summary>
public static class DragonFireUtil
{
    private static Texture2D? _soft;

    /// <summary>64x64 高斯柔边白色圆点（径向 alpha），用于叠加出体积感火焰。</summary>
    public static Texture2D SoftDot()
    {
        if (_soft != null) return _soft;
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float d2 = dx * dx + dy * dy;
                float a = d2 >= 1f ? 0f : Mathf.Exp(-d2 * 4.2f) * (1f - d2);
                img.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp(a, 0f, 1f)));
            }
        }
        _soft = ImageTexture.CreateFromImage(img);
        return _soft;
    }

    /// <summary>火焰颜色随生命周期：白黄 → 金黄 → 橙红 → 暗红。</summary>
    public static Color Ramp(float t, float alpha)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        Color c;
        if (t < 0.14f)
            c = new Color(1f, 0.98f, 0.84f).Lerp(new Color(1f, 0.78f, 0.28f), t / 0.14f);
        else if (t < 0.42f)
            c = new Color(1f, 0.78f, 0.28f).Lerp(new Color(1f, 0.42f, 0.08f), (t - 0.14f) / 0.28f);
        else if (t < 0.72f)
            c = new Color(1f, 0.42f, 0.08f).Lerp(new Color(0.9f, 0.18f, 0.03f), (t - 0.42f) / 0.30f);
        else
            c = new Color(0.9f, 0.18f, 0.03f).Lerp(new Color(0.45f, 0.07f, 0.02f), (t - 0.72f) / 0.28f);
        return new Color(c.R, c.G, c.B, Mathf.Clamp(alpha, 0f, 1f));
    }
}

/// <summary>
/// 龙息火焰喷吐：从嘴部沿指定方向喷出持续火流。
/// 组成：柔边火舌核心（锯齿波浪）+ 体积火团粒子（受浮力/阻力/湍流）+ 亮火星 + 延迟升起的烟。
/// 整体用加色混合，烟与暗部用普通混合层，全部运行时绘制，无外部贴图。
/// </summary>
public partial class DragonbornFireBreath : Node2D
{
    public bool Heavy;
    public float DirectionDeg;
    public float Length = 260f;
    public double EmitTime = 0.42;
    public double TotalTime = 0.9;
    public Func<Vector2?>? FollowMouth;
    public float ParticleSpeedScale = 1f;

    private sealed class Puff
    {
        public Vector2 Pos, Vel;
        public float Age, Life, Radius, Seed, Temp;
    }

    private readonly List<Puff> _puffs = new();
    private readonly List<Puff> _embers = new();
    private readonly List<Puff> _smoke = new();
    private Texture2D _tex = null!;
    private DragonbornFxCanvas _smokeLayer = null!;
    private RandomNumberGenerator _rng = new();
    private double _time;
    private float _emitAcc, _emberAcc;

    public override void _Ready()
    {
        _tex = DragonFireUtil.SoftDot();
        _rng.Seed = (ulong)(GetInstanceId() * 7919UL + 12345UL);
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        _smokeLayer = new DragonbornFxCanvas { ZIndex = -1 };
        _smokeLayer.OnDraw = DrawSmoke;
        AddChild(_smokeLayer);
    }

    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.05);
        _time += dt;

        if (FollowMouth != null && _time < EmitTime + 0.16)
        {
            if (FollowMouth() is { } worldMouth)
            {
                Vector2 offset = ToLocal(worldMouth);
                GlobalPosition = worldMouth;
                // Keep particles that have already left the mouth anchored in the fight.
                foreach (var p in _puffs) p.Pos -= offset;
                foreach (var p in _embers) p.Pos -= offset;
                foreach (var p in _smoke) p.Pos -= offset;
            }
            else
            {
                EmitTime = Math.Min(EmitTime, _time);
                FollowMouth = null;
            }
        }

        if (_time < EmitTime)
        {
            EmitPuffs(dt);
            EmitEmbers(dt);
        }

        float buoy = Heavy ? 95f : 75f;
        float drag = Heavy ? 0.55f : 0.72f;
        for (int i = _puffs.Count - 1; i >= 0; i--)
        {
            var p = _puffs[i];
            p.Age += dt;
            if (p.Age >= p.Life)
            {
                if (p.Seed > 0.3f) SpawnSmoke(p);
                _puffs.RemoveAt(i);
                continue;
            }
            float t = p.Age / p.Life;
            p.Vel *= 1f - drag * dt;
            p.Vel.Y -= buoy * dt * (0.3f + t);
            float wob = Mathf.Sin((float)_time * 8.5f + p.Seed * 31f) * 150f
                      + Mathf.Cos((float)_time * 14f + p.Seed * 17f) * 100f;
            p.Vel.Y += wob * dt * (0.3f + t * 1.1f);
            p.Vel.X += Mathf.Sin((float)_time * 6.5f + p.Seed * 23f) * 70f * dt
                      + Mathf.Sin((float)_time * 5.2f + p.Seed * 47f) * 45f * dt + 16f * dt;
            p.Pos += p.Vel * dt;
        }

        for (int i = _embers.Count - 1; i >= 0; i--)
        {
            var e = _embers[i];
            e.Age += dt;
            if (e.Age >= e.Life)
            {
                _embers.RemoveAt(i);
                continue;
            }
            e.Vel *= 1f - 0.85f * dt;
            e.Vel.Y -= buoy * 0.55f * dt;
            e.Vel.X += Mathf.Sin((float)_time * 9f + e.Seed * 41f) * 120f * dt;
            e.Vel.Y += Mathf.Cos((float)_time * 13f + e.Seed * 29f) * 110f * dt;
            e.Pos += e.Vel * dt;
        }

        for (int i = _smoke.Count - 1; i >= 0; i--)
        {
            var s = _smoke[i];
            s.Age += dt;
            if (s.Age >= s.Life)
            {
                _smoke.RemoveAt(i);
                continue;
            }
            s.Vel *= 1f - 0.9f * dt;
            s.Vel.Y -= 34f * dt;
            s.Pos += s.Vel * dt;
        }

        QueueRedraw();
        _smokeLayer.QueueRedraw();

        if (_time > EmitTime + 0.05 && _puffs.Count == 0 && _embers.Count == 0 && _smoke.Count == 0)
            QueueFree();
        else if (_time > TotalTime + 1.4)
            QueueFree();
    }

    private void EmitPuffs(float dt)
    {
        _emitAcc += dt * (Heavy ? 245f : 160f);
        int guard = 0;
        while (_emitAcc >= 1f && guard++ < 40)
        {
            _emitAcc -= 1f;
            _puffs.Add(NewPuff());
        }
    }

    private Puff NewPuff()
    {
        float baseAng = Mathf.DegToRad(DirectionDeg);
        float spread = Mathf.DegToRad(Heavy ? 12f : 8f);
        float rAng = _rng.Randf() * 2f - 1f;
        float ang = baseAng + rAng * spread;
        float sp = _rng.RandfRange(Heavy ? 300f : 220f, Heavy ? 720f : 520f);
        var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
        // 中心线火色更黄亮，外缘偏红，避免整条火流颜色单一
        float temp = 0.02f + 0.16f * Mathf.Abs(rAng) + _rng.RandfRange(-0.05f, 0.05f);
        return new Puff
        {
            Pos = dir * _rng.RandfRange(4f, 18f) + new Vector2(0f, _rng.RandfRange(-6f, 6f)),
            Vel = dir * (sp * ParticleSpeedScale),
            Life = _rng.RandfRange(Heavy ? 0.50f : 0.40f, Heavy ? 0.86f : 0.68f),
            Radius = _rng.RandfRange(Heavy ? 10f : 7f, Heavy ? 20f : 14f),
            Seed = _rng.Randf(),
            Temp = temp
        };
    }

    private void EmitEmbers(float dt)
    {
        _emberAcc += dt * (Heavy ? 6f : 4f);
        int guard = 0;
        while (_emberAcc >= 1f && guard++ < 10)
        {
            _emberAcc -= 1f;
            float ang = Mathf.DegToRad(DirectionDeg + (_rng.Randf() * 2f - 1f) * (Heavy ? 24f : 16f));
            float sp = _rng.RandfRange(Heavy ? 200f : 160f, Heavy ? 720f : 540f);
            var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            _embers.Add(new Puff
            {
                Pos = dir * _rng.RandfRange(4f, 26f) + new Vector2(0f, _rng.RandfRange(-8f, 8f)),
                Vel = dir * (sp * ParticleSpeedScale),
                Life = _rng.RandfRange(0.45f, 1.15f),
                Radius = _rng.RandfRange(1.4f, 3.4f),
                Seed = _rng.Randf()
            });
        }
    }

    private void SpawnSmoke(Puff p)
    {
        _smoke.Add(new Puff
        {
            Pos = p.Pos,
            Vel = p.Vel * 0.28f + new Vector2(_rng.RandfRange(-18f, 18f), _rng.RandfRange(-42f, -16f)),
            Life = _rng.RandfRange(0.55f, 1.05f),
            Radius = p.Radius * _rng.RandfRange(1.25f, 1.85f),
            Seed = p.Seed
        });
    }

    public override void _Draw()
    {
        float t = (float)_time;
        float emitFade = 1f - Mathf.Clamp((t - (float)EmitTime) / 0.16f, 0f, 1f);
        float grow = Mathf.Clamp(t / 0.07f, 0f, 1f);
        float dirRad = Mathf.DegToRad(DirectionDeg);
        var fwd = new Vector2(Mathf.Cos(dirRad), Mathf.Sin(dirRad));
        var perp = new Vector2(-fwd.Y, fwd.X);

        // 1) 嘴部热光（喷射时最亮）
        float mouthGlow = emitFade * (0.55f + 0.2f * Mathf.Sin(t * 34f) + 0.1f * Mathf.Sin(t * 23.7f));
        if (mouthGlow > 0.02f)
        {
            float mr = (Heavy ? 34f : 25f) * (0.85f + 0.15f * Mathf.Sin(t * 27f));
            DrawTextureRect(_tex, new Rect2(-mr, -mr, mr * 2f, mr * 2f), false,
                new Color(1f, 0.74f, 0.32f, 0.30f * mouthGlow));
            float cr = mr * 0.45f;
            DrawTextureRect(_tex, new Rect2(-cr, -cr, cr * 2f, cr * 2f), false,
                new Color(1f, 0.95f, 0.74f, 0.44f * mouthGlow));
        }

        // 2) 火舌核心：沿轴向的层层加色火舌（带行进波浪与舌尖收拢）
        if (grow * emitFade > 0.01f)
        {
            float jetLen = Length * (Heavy ? 0.74f : 0.70f) * grow * (0.88f + 0.12f * Mathf.Sin(t * 37f));
            for (int layer = 0; layer < 3; layer++)
            {
                float width = layer == 0 ? (Heavy ? 42f : 26f)
                            : layer == 1 ? (Heavy ? 26f : 16f)
                            : (Heavy ? 12f : 8f);
                Color col = layer == 0 ? new Color(1f, 0.28f, 0.04f, 0.14f * emitFade)
                          : layer == 1 ? new Color(1f, 0.60f, 0.15f, 0.22f * emitFade)
                          : new Color(1f, 0.93f, 0.64f, 0.27f * emitFade);
                float phase = layer * 1.37f;
                const int steps = 26;
                for (int i = 1; i <= steps; i++)
                {
                    float s = i / (float)steps;
                    float wave = Mathf.Sin(s * 5.6f - t * (19f + layer * 5f) + phase) * (Heavy ? 44f : 28f) * s * s * emitFade + 18f * s * s;
                    float wave2 = Mathf.Sin(s * 15f - t * 37f + phase * 2f) * (Heavy ? 9f : 6f) * s;
                    float r = width * (0.30f + 0.70f * Mathf.Sin(Mathf.Pow(s, 0.7f) * Mathf.Pi));
                    r *= 1f - 0.2f * s;
                    Vector2 pos = fwd * (jetLen * s) + perp * (wave + wave2) + fwd * 8f;
                    DrawTextureRect(_tex, new Rect2(pos.X - r, pos.Y - r, r * 2f, r * 2f), false, col);
                }
            }
        }

        // 3) 体积火团粒子
        for (int i = 0; i < _puffs.Count; i++)
        {
            var p = _puffs[i];
            float u = p.Age / p.Life;
            float r = p.Radius * (0.55f + 1.75f * Mathf.Pow(u, 0.6f));
            float a = Mathf.Clamp(u / 0.05f, 0f, 1f) * Mathf.Pow(1f - u, 0.85f) * (Heavy ? 0.50f : 0.44f);
            if (a <= 0.005f) continue;
            var col = DragonFireUtil.Ramp(u * 0.78f + p.Temp, a);
            DrawTextureRect(_tex, new Rect2(p.Pos.X - r, p.Pos.Y - r, r * 2f, r * 2f), false, col);
        }

        // 4) 火星（带短拖尾）
        for (int i = 0; i < _embers.Count; i++)
        {
            var e = _embers[i];
            float u = e.Age / e.Life;
            float flick = 0.72f + 0.28f * Mathf.Sin(e.Age * 43f + e.Seed * 37f);
            float a = Mathf.Pow(1f - u, 1.1f) * flick;
            if (a <= 0.01f) continue;
            float r = e.Radius * (0.75f + 0.35f * Mathf.Sin(e.Age * 31f + e.Seed * 11f));
            var col = new Color(1f, 0.84f, 0.42f, Mathf.Clamp(a, 0f, 1f));
            Vector2 tail = e.Pos - e.Vel * 0.010f;
            DrawTextureRect(_tex, new Rect2(tail.X - r * 0.8f, tail.Y - r * 0.8f, r * 1.6f, r * 1.6f), false,
                new Color(col.R, col.G * 0.7f, col.B * 0.45f, col.A * 0.28f));
            DrawTextureRect(_tex, new Rect2(e.Pos.X - r, e.Pos.Y - r, r * 2f, r * 2f), false, col);
            float cr = r * 0.45f;
            DrawTextureRect(_tex, new Rect2(e.Pos.X - cr, e.Pos.Y - cr, cr * 2f, cr * 2f), false,
                new Color(1f, 0.97f, 0.8f, col.A * 0.85f));
        }
    }

    private void DrawSmoke()
    {
        for (int i = 0; i < _smoke.Count; i++)
        {
            var s = _smoke[i];
            float u = s.Age / s.Life;
            float r = s.Radius * (0.75f + 1.0f * u);
            float a = Mathf.Clamp(u / 0.18f, 0f, 1f) * Mathf.Pow(1f - u, 1.4f) * 0.22f;
            if (a <= 0.004f) continue;
            var col = new Color(0.24f, 0.14f, 0.11f).Lerp(new Color(0.4f, 0.34f, 0.32f), u);
            col.A = a;
            _smokeLayer.DrawSoft(_tex, s.Pos, r, r, col);
        }
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================
    // 直接继承 Node2D：不写这份绑定，引擎不会回调虚方法（_Ready/_Process/_Draw 等），节点会“逻辑在跑但画面全空”。

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Ready = "_Ready";
        public new static readonly StringName _Process = "_Process";
        public new static readonly StringName _Draw = "_Draw";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(3);
        list.Add(new MethodInfo(MethodName._Ready,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        list.Add(new MethodInfo(MethodName._Process,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, new List<PropertyInfo>
            {
                new PropertyInfo(Variant.Type.Float, "delta", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
            }, null));
        list.Add(new MethodInfo(MethodName._Draw,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Ready && args.Count == 0) { _Ready(); ret = default; return true; }
        if (method == MethodName._Process && args.Count == 1) { _Process(VariantUtils.ConvertTo<double>(in args[0])); ret = default; return true; }
        if (method == MethodName._Draw && args.Count == 0) { _Draw(); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Ready) return true;
        if (method == MethodName._Process) return true;
        if (method == MethodName._Draw) return true;
        return base.HasGodotClassMethod(in method);
    }
}

/// <summary>
/// 地面燃烧区：龙息落地后持续燃烧的火焰带。
/// 柔边橘红底光（跳动）+ 上升火团 + 弹跳火星 + 地面焦痕（普通混合）。
/// </summary>
public partial class DragonbornGroundFire : Node2D
{
    public float RadiusX = 105f;
    public float Duration = 1.5f;

    private sealed class Puff
    {
        public Vector2 Pos, Vel;
        public float Age, Life, Radius, Seed, Temp;
    }

    private readonly List<Puff> _flames = new();
    private readonly List<Puff> _embers = new();
    private Texture2D _tex = null!;
    private DragonbornFxCanvas _darkLayer = null!;
    private RandomNumberGenerator _rng = new();
    private double _time;
    private float _emitAcc, _emberAcc;

    public override void _Ready()
    {
        _tex = DragonFireUtil.SoftDot();
        _rng.Seed = (ulong)(GetInstanceId() * 6151UL + 777UL);
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        _darkLayer = new DragonbornFxCanvas { ZIndex = -1 };
        _darkLayer.OnDraw = DrawDark;
        AddChild(_darkLayer);
        Modulate = new Color(1f, 1f, 1f, 0f);
        var tw = CreateTween();
        tw.TweenProperty(this, "modulate:a", 1f, 0.14).SetEase(Tween.EaseType.Out);
        tw.TweenInterval(Math.Max(0.05, Duration - 0.5));
        tw.TweenProperty(this, "modulate:a", 0f, 0.36).SetEase(Tween.EaseType.In);
    }

    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.05);
        _time += dt;
        bool emitting = _time < Duration - 0.32;

        if (emitting)
        {
            _emitAcc += dt * 105f;
            int guard = 0;
            while (_emitAcc >= 1f && guard++ < 20)
            {
                _emitAcc -= 1f;
                float x = _rng.RandfRange(-1f, 1f) * RadiusX * 0.82f;
                float edge = 1f - Mathf.Abs(x) / Mathf.Max(1f, RadiusX);
                _flames.Add(new Puff
                {
                    Pos = new Vector2(x, -2f),
                    Vel = new Vector2(_rng.RandfRange(-22f, 22f), -_rng.RandfRange(50f, 120f) * (0.65f + 0.55f * edge)),
                    Life = _rng.RandfRange(0.34f, 0.68f),
                    Radius = _rng.RandfRange(9f, 17f) * (0.75f + 0.4f * edge),
                    Seed = _rng.Randf()
                });
            }
            _emberAcc += dt * 9f;
            guard = 0;
            while (_emberAcc >= 1f && guard++ < 5)
            {
                _emberAcc -= 1f;
                _embers.Add(new Puff
                {
                    Pos = new Vector2(_rng.RandfRange(-1f, 1f) * RadiusX * 0.8f, -4f),
                    Vel = new Vector2(_rng.RandfRange(-40f, 40f), -_rng.RandfRange(90f, 210f)),
                    Life = _rng.RandfRange(0.45f, 0.95f),
                    Radius = _rng.RandfRange(2f, 3.8f),
                    Seed = _rng.Randf()
                });
            }
        }

        for (int i = _flames.Count - 1; i >= 0; i--)
        {
            var p = _flames[i];
            p.Age += dt;
            if (p.Age >= p.Life) { _flames.RemoveAt(i); continue; }
            float u = p.Age / p.Life;
            p.Vel *= 1f - 1.3f * dt;
            p.Vel.Y -= 70f * dt * (0.4f + u);
            p.Vel.X += Mathf.Sin((float)_time * 10f + p.Seed * 27f) * 130f * dt * (0.4f + u);
            p.Pos += p.Vel * dt;
        }
        for (int i = _embers.Count - 1; i >= 0; i--)
        {
            var e = _embers[i];
            e.Age += dt;
            if (e.Age >= e.Life) { _embers.RemoveAt(i); continue; }
            e.Vel *= 1f - 0.6f * dt;
            e.Vel.Y += 190f * dt;
            e.Vel.X += Mathf.Sin((float)_time * 9f + e.Seed * 33f) * 90f * dt;
            e.Pos += e.Vel * dt;
        }

        QueueRedraw();
        _darkLayer.QueueRedraw();
        if (_time > Duration && _flames.Count == 0 && _embers.Count == 0)
            QueueFree();
        else if (_time > Duration + 1.2)
            QueueFree();
    }

    public override void _Draw()
    {
        float t = (float)_time;
        float flick = 0.72f + 0.18f * Mathf.Sin(t * 21f) + 0.1f * Mathf.Sin(t * 37f + 1.3f);
        // 地面橘红底光（扁椭圆柔光）
        float rx = RadiusX * (0.92f + 0.08f * Mathf.Sin(t * 15f));
        DrawTextureRect(_tex, new Rect2(-rx, -20f, rx * 2f, 40f), false,
            new Color(1f, 0.36f, 0.06f, 0.46f * flick));
        float rx2 = rx * 0.62f;
        DrawTextureRect(_tex, new Rect2(-rx2, -13f, rx2 * 2f, 26f), false,
            new Color(1f, 0.62f, 0.16f, 0.4f * flick));

        // 沿地面排列的火舌（每处上下跳动的小火柱）
        int tongues = 7;
        for (int i = 0; i < tongues; i++)
        {
            float fx = (i / (float)(tongues - 1) - 0.5f) * 2f * RadiusX * 0.72f;
            float seed = i * 1.73f;
            float h = 26f + 14f * Mathf.Sin(t * (9f + i * 1.7f) + seed) + 8f * Mathf.Sin(t * 17f + seed * 2f);
            float sway = Mathf.Sin(t * 7f + seed * 3f) * 5f;
            for (int k = 0; k < 4; k++)
            {
                float u = k / 3f;
                float r = Mathf.Lerp(13f, 4.5f, u) * (0.9f + 0.1f * Mathf.Sin(t * 26f + seed + k));
                Vector2 pos = new Vector2(fx + sway * u, -h * u);
                Color col = k == 0 ? new Color(1f, 0.32f, 0.05f, 0.34f * flick)
                          : k == 1 ? new Color(1f, 0.5f, 0.12f, 0.38f * flick)
                          : k == 2 ? new Color(1f, 0.72f, 0.24f, 0.4f * flick)
                          : new Color(1f, 0.94f, 0.62f, 0.34f * flick);
                DrawTextureRect(_tex, new Rect2(pos.X - r, pos.Y - r, r * 2f, r * 2f), false, col);
            }
        }

        // 上升火团粒子
        for (int i = 0; i < _flames.Count; i++)
        {
            var p = _flames[i];
            float u = p.Age / p.Life;
            float r = p.Radius * (0.5f + 1.5f * Mathf.Pow(u, 0.6f));
            float a = Mathf.Clamp(u / 0.08f, 0f, 1f) * Mathf.Pow(1f - u, 1.35f) * 0.5f;
            if (a <= 0.005f) continue;
            var col = DragonFireUtil.Ramp(0.18f + u * 0.75f, a);
            DrawTextureRect(_tex, new Rect2(p.Pos.X - r, p.Pos.Y - r, r * 2f, r * 2f), false, col);
        }

        // 火星
        for (int i = 0; i < _embers.Count; i++)
        {
            var e = _embers[i];
            float u = e.Age / e.Life;
            float a = Mathf.Pow(1f - u, 1.1f) * (0.7f + 0.3f * Mathf.Sin(e.Age * 40f + e.Seed * 19f));
            if (a <= 0.01f) continue;
            float r = e.Radius;
            DrawTextureRect(_tex, new Rect2(e.Pos.X - r, e.Pos.Y - r, r * 2f, r * 2f), false,
                new Color(1f, 0.82f, 0.38f, Mathf.Clamp(a, 0f, 1f)));
        }
    }

    private void DrawDark()
    {
        // 焦痕：扁椭圆深色印记，随燃烧时间淡出
        float fade = 1f - Mathf.Clamp((float)_time / Mathf.Max(0.2f, Duration), 0f, 1f);
        float a = 0.34f * (0.35f + 0.65f * fade);
        _darkLayer.DrawSoft(_tex, new Vector2(0f, 0f), RadiusX * 0.95f, 17f, new Color(0.09f, 0.04f, 0.03f, a));
        _darkLayer.DrawSoft(_tex, new Vector2(0f, 0f), RadiusX * 0.62f, 10f, new Color(0.03f, 0.01f, 0.01f, a * 0.9f));
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================
    // 直接继承 Node2D：不写这份绑定，引擎不会回调虚方法（_Ready/_Process/_Draw 等），节点会“逻辑在跑但画面全空”。

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Ready = "_Ready";
        public new static readonly StringName _Process = "_Process";
        public new static readonly StringName _Draw = "_Draw";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(3);
        list.Add(new MethodInfo(MethodName._Ready,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        list.Add(new MethodInfo(MethodName._Process,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, new List<PropertyInfo>
            {
                new PropertyInfo(Variant.Type.Float, "delta", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
            }, null));
        list.Add(new MethodInfo(MethodName._Draw,
            new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
            MethodFlags.Normal, null, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Ready && args.Count == 0) { _Ready(); ret = default; return true; }
        if (method == MethodName._Process && args.Count == 1) { _Process(VariantUtils.ConvertTo<double>(in args[0])); ret = default; return true; }
        if (method == MethodName._Draw && args.Count == 0) { _Draw(); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Ready) return true;
        if (method == MethodName._Process) return true;
        if (method == MethodName._Draw) return true;
        return base.HasGodotClassMethod(in method);
    }
}

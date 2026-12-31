using System;
using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;

namespace DragonbornMod.Core;

public enum DragonRigAction
{
    None = 0,
    Attack = 1,
    Cast = 2,
    Hurt = 3,
    Block = 4,
    Death = 5,
    Claw = 6,
}

/// <summary>附加部件角色：普通、眼睑、脉动辉光、口部火光和固定亮度辉光。</summary>
public enum RigPartRole
{
    Normal = 0,
    Eyelid = 1,
    Glow = 2,
    MouthGlow = 3,
    SteadyGlow = 4,
}

public sealed class RigPartDef
{
    public string Part = "";
    public float PartX;
    public float PartY;
    public int Z;
    public RigPartRole Role = RigPartRole.Normal;
    public float Opacity = 1f;
    /// <summary>叠在身体前方的格挡前景翼：只有双翼深折成盾时才显示，用来遮住躯干前侧。</summary>
    public bool FrontWing;
}

public sealed class RigBoneDef
{
    public string Name = "";
    public string Parent = "";
    public float PivotX;
    public float PivotY;
    public string Part = "";
    public float PartX;
    public float PartY;
    public int Z;
    /// <summary>骨骼基础缩放（默认 1）；只放大该骨骼自身及子骨骼的部件，不改变枢轴与挂点。</summary>
    public float Scale = 1f;
    /// <summary>同一根骨骼上叠加的额外图层（眼睑/辉光/口部火光等）。</summary>
    public List<RigPartDef> ExtraParts = new();
}

public sealed class RigActionDef
{
    public float T1, T2, Dur;
    public Dictionary<string, float> A = new();
    public Dictionary<string, float> B = new();
}

public sealed class RigRotChannel
{
    public string Bone;
    public float Amp, Phase, Period;
    public RigRotChannel(string bone, float amp, float phase, float period)
    {
        Bone = bone; Amp = amp; Phase = phase; Period = period;
    }
}

/// <summary>二级惯性弹簧：父骨骼转动时产生滞后/过冲。</summary>
public sealed class RigSpringDef
{
    public string Bone = "";
    public float Stiffness = 8f;
    public float Damping = 1.1f;
    public float Drive = 0.22f;
    public float MaxDeg = 8f;
}

/// <summary>待机随机小动作：在 Duration 秒内以 sin 包络叠加到指定骨骼上。</summary>
public sealed class RigIdleQuirk
{
    public string Name = "";
    public float Duration = 1.1f;
    public Dictionary<string, float> Bones = new();
}

/// <summary>单个形态的骨骼立绘配置。</summary>
public sealed class RigConfig
{
    public RigBoneDef[] Bones = Array.Empty<RigBoneDef>();
    public RigRotChannel[] RotChannels = Array.Empty<RigRotChannel>();
    public string ScaleBone = "torso";
    public float ScaleAmp = 0f, ScalePeriod = 2.8f;
    public string BobBone = "body";
    public float BobAmp = 0f, BobPeriod = 2.8f;
    public bool HasFlame;
    public string FlameBone = "flame";
    public float FlameAmpX, FlameFreqX, FlameAmpY, FlameFreqY, FlameBobCouple, FlameRotAmp, FlameRotFreq, FlameScaleAmp, FlameScaleFreq;
    public Dictionary<DragonRigAction, RigActionDef> Actions = new();

    // ---- 表现层 v2 参数 ----
    public float BlinkMin = 2.4f;
    public float BlinkMax = 5.6f;
    public float BlinkClose = 0.115f;
    public float QuirkMin = 4.2f;
    public float QuirkMax = 8.6f;
    public float GlowPulse = 1f;
    public float GlowPeriod = 0f; // 使用单峰周期；0 保留原有双波形。
    public float MouthGlowFade = 3.2f;
    public List<RigSpringDef> Springs = new();
    public List<RigIdleQuirk> IdleQuirks = new();
}

/// <summary>飞行姿势层的单根骨骼附加变换：旋转（度）、骨骼局部像素位移、等比缩放。</summary>
internal readonly struct RigBoneOffset
{
    public readonly string? Bone;
    public readonly float Rot;
    public readonly float Dx;
    public readonly float Dy;
    public readonly float Scale;

    public RigBoneOffset(string bone, float rot = 0f, float dx = 0f, float dy = 0f, float scale = 1f)
    {
        Bone = bone;
        Rot = rot;
        Dx = dx;
        Dy = dy;
        Scale = scale;
    }
}

/// <summary>
/// 通用 2D 骨骼立绘 v2：
/// 1) 程序化底层：呼吸、惯性通道、弹簧二级动力学、眨眼、随机待机微动作、辉光脉动；
/// 2) 片段层：内部 Clip 节点（Clip/Root 与 Clip/Bone_&lt;name&gt;）由外部 AnimationPlayer 轨道驱动，
///    读取其旋转/位移并叠加到程序化结果之上，实现“关键帧片段 + 程序化叠加”的混合表现。
///
/// 注意：本类直接继承 Godot 的 Node2D，而工程用 Microsoft.NET.Sdk 编译（没有 Godot 源生成器），
/// 因此文件末尾手写了源生成器等价的 Godot 方法绑定（MethodName / GetGodotMethodList /
/// InvokeGodotClassMethod / HasGodotClassMethod），否则 _Ready / _Process 不会被引擎回调。
/// </summary>
public partial class DragonbornRig2D : Node2D
{
    private readonly RigConfig _cfg;
    private sealed class PartRec
    {
        public Node2D Bone = null!;
        public Sprite2D Sprite = null!;
        public Transform2D Base;
        public RigPartRole Role;
        public float BaseOpacity = 1f;
        public float Phase;
        public bool FrontWing;
    }

    private struct SpringState
    {
        public RigSpringDef Def;
        public float Angle;
        public float Vel;
        public float PrevParentRot;
        public bool Init;
    }

    private readonly Dictionary<string, Node2D> _bones = new();
    private readonly Dictionary<string, Vector2> _restPos = new();
    private readonly Dictionary<string, int> _index = new();
    private readonly Dictionary<string, Node2D> _clipBones = new();
    private readonly List<PartRec> _parts = new();
    private Node2D? _motion;
    private Node2D? _partsLayer;
    private Node2D? _clip;
    private Node2D? _clipRoot;
    private SpringState[] _springs = Array.Empty<SpringState>();
    private bool _built;

    private DragonRigAction _action = DragonRigAction.None;
    private float _actionTime;
    private float _t;
    private bool _dead;
    private bool _processLogged;

    private (string Bone, float Degrees)[]? _transitionPose;
    private float _transitionWeight;
    private float _wingFlap;
    private float _guardAlpha;
    private RigBoneOffset[]? _flightPose;
    private int _flightPoseCount;
    private float _idleWeight = 1f;
    private float _mouthGlow;
    private float _mouthGlowTarget;
    private float _mouthGlowHold;
    private float _glowBoost;
    private float _blinkTimer;
    private float _blinkLeft;
    private float _quirkTimer;
    private float _quirkLeft;
    private RigIdleQuirk? _quirk;
    private readonly Random _rng;
    private readonly float _seedPhase;

    /// <summary>全部主要部件贴图是否成功加载；为 false 时调用方应回退到整张形态 PNG。</summary>
    public bool PartsOk { get; private set; }

    /// <summary>为 AnimationPlayer 提供轨道路径的节点名（Clip / Clip/Root / Clip/Bone_x）。</summary>
    public Node2D? ClipRig => _clip;

    public DragonbornRig2D() : this(DragonbornRigConfigs.Stage0) { }

    public DragonbornRig2D(RigConfig cfg)
    {
        _cfg = cfg;
        _rng = new Random(GetHashCode() ^ System.Environment.TickCount);
        _seedPhase = (float)(_rng.NextDouble() * Math.PI * 2.0);
        _blinkTimer = NextRange(cfg.BlinkMin, cfg.BlinkMax);
        _quirkTimer = NextRange(cfg.QuirkMin, cfg.QuirkMax);
    }

    public override void _Ready()
    {
        Build();
    }

    /// <summary>创建骨骼、部件与供 AnimationPlayer 驱动的 Clip 节点（可重复调用）。</summary>
    public void Build()
    {
        if (_built) return;
        _built = true;
        bool ok = true;
        var defs = _cfg.Bones;
        for (int i = 0; i < defs.Length; i++) _index[defs[i].Name] = i;

        _motion = new Node2D { Name = "Motion" };
        AddChild(_motion);

        // 第一遍：建全部骨骼节点（根骨骼用源图绝对枢轴坐标，子骨骼用相对父骨骼枢轴的偏移）
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            var node = new Node2D { Name = "Bone_" + d.Name };
            _bones[d.Name] = node;
            _restPos[d.Name] = string.IsNullOrEmpty(d.Parent)
                ? new Vector2(d.PivotX, d.PivotY)
                : new Vector2(d.PivotX - defs[_index[d.Parent]].PivotX, d.PivotY - defs[_index[d.Parent]].PivotY);
        }
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            var node = _bones[d.Name];
            node.Position = _restPos[d.Name];
            node.Scale = new Vector2(d.Scale, d.Scale);
            if (string.IsNullOrEmpty(d.Parent)) _motion.AddChild(node);
            else _bones[d.Parent].AddChild(node);
        }

        // Clip 节点树：AnimationPlayer 通过轨道驱动 Clip/Root 与 Clip/Bone_<name>
        _clip = new Node2D { Name = "Clip" };
        AddChild(_clip);
        _clipRoot = new Node2D { Name = "Root" };
        _clip.AddChild(_clipRoot);
        for (int i = 0; i < defs.Length; i++)
        {
            var clipBone = new Node2D { Name = "Bone_" + defs[i].Name };
            _clip.AddChild(clipBone);
            _clipBones[defs[i].Name] = clipBone;
        }

        // 第二遍：把部件贴图按 Z 顺序平铺到独立图层（不使用 ZIndex，绘制顺序靠节点顺序）
        _partsLayer = new Node2D { Name = "Parts" };
        _motion.AddChild(_partsLayer);

        var order = new List<(int Z, int Seq, string Bone, RigPartDef Def)>();
        int seq = 0;
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            if (!string.IsNullOrEmpty(d.Part))
            {
                order.Add((d.Z, seq++, d.Name, new RigPartDef
                {
                    Part = d.Part, PartX = d.PartX, PartY = d.PartY, Z = d.Z, Role = RigPartRole.Normal
                }));
            }
            if (d.ExtraParts != null)
            {
                foreach (var extra in d.ExtraParts) order.Add((extra.Z, seq++, d.Name, extra));
            }
        }
        order.Sort((a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.Seq.CompareTo(b.Seq));

        int total = 0, loaded = 0;
        foreach (var item in order)
        {
            var def = item.Def;
            total++;
            Texture2D? tex = null;
            try { tex = DragonArt.Load(def.Part); }
            catch (Exception e) { ModEntry.Logger.Warn("rig part load failed: " + def.Part + " " + e.Message); }
            if (tex == null)
            {
                if (def.Role == RigPartRole.Normal && !def.FrontWing) ok = false;
                continue;
            }
            var bone = _bones[item.Bone];
            var sprite = new Sprite2D
            {
                Name = "Part_" + item.Bone + "_" + item.Seq,
                Texture = tex,
                Centered = false,
            };
            if (def.Role is RigPartRole.Glow or RigPartRole.MouthGlow or RigPartRole.SteadyGlow)
            {
                sprite.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
                sprite.Visible = def.Role != RigPartRole.MouthGlow && !def.FrontWing;
                // 固定翼光只在建图时设定亮度，骨骼更新不会套用胸口的脉动。
                float opacity = def.Role switch
                {
                    RigPartRole.MouthGlow => 0f,
                    RigPartRole.SteadyGlow => Mathf.Clamp(def.Opacity, 0f, 1f),
                    _ => 0.85f,
                };
                sprite.Modulate = new Color(1f, 1f, 1f, opacity);
            }
            else if (def.Role == RigPartRole.Eyelid)
            {
                sprite.Visible = false;
            }
            else if (def.FrontWing)
            {
                sprite.Visible = false;
            }
            _partsLayer.AddChild(sprite);
            int boneIdx = _index[item.Bone];
            _parts.Add(new PartRec
            {
                Bone = bone,
                Sprite = sprite,
                Base = new Transform2D(0f, new Vector2(def.PartX - defs[boneIdx].PivotX, def.PartY - defs[boneIdx].PivotY)),
                Role = def.Role,
                BaseOpacity = Mathf.Clamp(def.Opacity, 0f, 1.5f),
                FrontWing = def.FrontWing,
                // 同一形态的多块熔岩泛光保持同相位，避免躯干与四肢各自明灭。
                Phase = def.Role is RigPartRole.Glow or RigPartRole.SteadyGlow ? 0f : (float)(_rng.NextDouble() * Math.PI * 2.0),
            });
            loaded++;
        }

        // 弹簧初始化
        var springs = new List<SpringState>();
        if (_cfg.Springs != null)
        {
            foreach (var s in _cfg.Springs)
            {
                if (string.IsNullOrEmpty(s.Bone) || !_bones.ContainsKey(s.Bone)) continue;
                springs.Add(new SpringState { Def = s, Angle = 0f, Vel = 0f, Init = false });
            }
        }
        _springs = springs.ToArray();

        PartsOk = ok;
        UpdatePartTransforms();
        ModEntry.Logger.Info($"rig v2 built: parts {loaded}/{total}, ok={ok}, springs={_springs.Length}, quirks={_cfg.IdleQuirks?.Count ?? 0}");
        if (!ok) ModEntry.Logger.Warn("rig parts incomplete; falling back to static stage sprite.");
    }

    /// <summary>把骨骼坐标系对齐到整图立绘的摆放位置（与 DragonbornVisuals 的 _sprite 一致）。</summary>
    public void Place(float scale, float lift, Vector2 texSize)
    {
        Scale = Vector2.One * scale;
        float h = texSize.Y * scale;
        Position = new Vector2(-texSize.X * scale * 0.5f, -h - lift);
    }

    public void PlayAction(DragonRigAction action)
    {
        EnsureBuilt();
        _action = action;
        _actionTime = 0f;
        _quirk = null;
        if (action == DragonRigAction.Death) _dead = true;
        if (action == DragonRigAction.Attack || action == DragonRigAction.Claw || action == DragonRigAction.Cast)
            Kick(0.7f);
    }

    public void ResetPose()
    {
        EnsureBuilt();
        _action = DragonRigAction.None;
        _actionTime = 0f;
        _dead = false;
        _transitionPose = null;
        _transitionWeight = 0f;
        _wingFlap = 0f;
        _flightPose = null;
        _flightPoseCount = 0;
        _idleWeight = 1f;
    }

    /// <summary>变身/受击时的整体闪光。</summary>
    public void Flash()
    {
        try
        {
            Modulate = new Color(1.9f, 1.3f, 0.72f, 1f);
            var tw = CreateTween();
            tw.TweenProperty(this, "modulate", Colors.White, 0.38)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("rig flash failed: " + e.Message);
        }
    }

    internal void SetTransitionPose((string Bone, float Degrees)[]? pose, float weight = 0f)
    {
        _transitionPose = pose;
        _transitionWeight = weight;
    }

    /// <summary>飞行等场合的快速扇翼附加角：wing_l +deg，wing_r -deg。</summary>
    internal void SetWingFlap(float degrees)
    {
        _wingFlap = degrees;
    }

    /// <summary>飞行专属姿势层：每帧叠加 pose[0..count) 的旋转/位移/缩放；传 null 或 count=0 清空。</summary>
    internal void SetFlightPose(RigBoneOffset[]? pose, int count)
    {
        _flightPose = pose;
        _flightPoseCount = pose == null ? 0 : Mathf.Clamp(count, 0, pose.Length);
    }

    /// <summary>待机自动层权重：1 = 片段/摆动/呼吸/起伏/随机小动作全开；0 = 仅保留飞行姿势层与弹簧。</summary>
    internal void SetIdleWeight(float weight)
    {
        _idleWeight = Mathf.Clamp(weight, 0f, 1f);
    }

    /// <summary>死亡演出用：切换死亡外观（眼睑常闭），不走动作层。</summary>
    internal void SetDeadLook(bool dead)
    {
        _dead = dead;
    }

    /// <summary>口部火光强度（喷吐时点亮）。</summary>
    internal void SetMouthGlow(float level)
    {
        _mouthGlowTarget = Mathf.Clamp(level, 0f, 1.5f);
        _mouthGlowHold = 0f;
    }

    internal void PulseMouthGlow(float seconds)
    {
        _mouthGlowTarget = 1f;
        _mouthGlowHold = Mathf.Max(0.05f, seconds);
    }

    internal void SetGlowBoost(float value)
    {
        _glowBoost = value;
    }

    /// <summary>重置 Clip 节点（切换动画片段前调用，避免未被新片段驱动的骨骼/根部残留旧姿态）。</summary>
    internal void ResetClipNodes()
    {
        if (_clip == null) return;
        foreach (var child in _clip.GetChildren())
        {
            if (child is not Node2D n) continue;
            n.Position = Vector2.Zero;
            n.Rotation = 0f;
            n.Scale = Vector2.One;
            n.Modulate = Colors.White;
        }
    }

    /// <summary>给全部弹簧骨骼注入一次冲击（变身/落地/重击时产生余波）。</summary>
    internal void Kick(float strength)
    {
        if (strength <= 0f || _springs.Length == 0) return;
        for (int i = 0; i < _springs.Length; i++)
        {
            float sign = i % 2 == 0 ? 1f : -1f;
            _springs[i].Vel += sign * strength * (12f + 10f * (float)_rng.NextDouble());
        }
    }

    internal Vector2? BoneAnchorGlobal(string name, Vector2 sourcePixel)
    {
        return _bones.TryGetValue(name, out var bone) && _index.TryGetValue(name, out int i)
            ? bone.ToGlobal(sourcePixel - new Vector2(_cfg.Bones[i].PivotX, _cfg.Bones[i].PivotY))
            : null;
    }

    internal void SetRebirthMaterial(ShaderMaterial? material)
    {
        foreach (var part in _parts)
        {
            if (part.Role != RigPartRole.Normal) continue;
            part.Sprite.Material = material;
        }
    }

    private void EnsureBuilt()
    {
        if (!_built) Build();
    }

    private float NextRange(float lo, float hi)
    {
        if (hi <= lo) return lo;
        return lo + (float)_rng.NextDouble() * (hi - lo);
    }

    public override void _Process(double delta)
    {
        if (!PartsOk) return;
        if (!_processLogged)
        {
            _processLogged = true;
            ModEntry.Logger.Info("rig _Process callback active");
        }
        float dt = Mathf.Min((float)delta, 0.05f);
        _t += dt;
        if (_action != DragonRigAction.None && _cfg.Actions.TryGetValue(_action, out var running))
        {
            _actionTime += dt;
            if (_actionTime >= running.Dur)
            {
                _action = DragonRigAction.None;
                _actionTime = 0f;
            }
        }

        // 口部火光衰减
        if (_mouthGlowHold > 0f)
        {
            _mouthGlowHold -= dt;
            if (_mouthGlowHold <= 0f) _mouthGlowTarget = 0f;
        }
        _mouthGlow = Mathf.MoveToward(_mouthGlow, _mouthGlowTarget, dt * Mathf.Max(0.5f, _cfg.MouthGlowFade));

        UpdateBlink(dt);
        UpdateQuirks(dt);
        UpdateSprings(dt);
        ApplyPose();
    }

    private void UpdateBlink(float dt)
    {
        if (_blinkLeft > 0f)
        {
            _blinkLeft -= dt;
            if (_blinkLeft <= 0f) _blinkTimer = NextRange(_cfg.BlinkMin, _cfg.BlinkMax);
            return;
        }
        _blinkTimer -= dt;
        if (_blinkTimer <= 0f && _action != DragonRigAction.Death)
        {
            _blinkLeft = _cfg.BlinkClose;
        }
    }

    private void UpdateQuirks(float dt)
    {
        if (_quirk != null)
        {
            _quirkLeft -= dt;
            if (_quirkLeft <= 0f)
            {
                _quirk = null;
                _quirkTimer = NextRange(_cfg.QuirkMin, _cfg.QuirkMax);
            }
            return;
        }
        if (_idleWeight < 0.5f || _action != DragonRigAction.None || _dead || _cfg.IdleQuirks == null || _cfg.IdleQuirks.Count == 0) return;
        _quirkTimer -= dt;
        if (_quirkTimer <= 0f)
        {
            _quirk = _cfg.IdleQuirks[_rng.Next(_cfg.IdleQuirks.Count)];
            _quirkLeft = Mathf.Max(0.05f, _quirk.Duration);
        }
    }

    private void UpdateSprings(float dt)
    {
        if (_springs.Length == 0) return;
        for (int i = 0; i < _springs.Length; i++)
        {
            ref var s = ref _springs[i];
            var def = s.Def;
            if (!_bones.TryGetValue(def.Bone, out var node)) continue;
            Node? parent = node.GetParent();
            float parentRot = parent is Node2D pn ? pn.GlobalRotation : GlobalRotation;
            if (!s.Init)
            {
                s.Init = true;
                s.PrevParentRot = parentRot;
                continue;
            }
            float deltaDeg = Mathf.RadToDeg(Mathf.AngleDifference(s.PrevParentRot, parentRot));
            s.PrevParentRot = parentRot;
            float impulse = -deltaDeg * Mathf.Max(0f, def.Drive);
            impulse = Mathf.Clamp(impulse, -18f, 18f);
            s.Vel += impulse;
            float acc = -Mathf.Max(0.1f, def.Stiffness) * s.Angle - Mathf.Max(0f, def.Damping) * s.Vel;
            s.Vel += acc * dt;
            s.Angle += s.Vel * dt;
            float max = Mathf.Max(0.5f, def.MaxDeg);
            if (s.Angle > max) { s.Angle = max; s.Vel *= -0.25f; }
            else if (s.Angle < -max) { s.Angle = -max; s.Vel *= -0.25f; }
        }
    }

    private void ApplyPose()
    {
        float amp = _dead ? 0.25f : 1f;
        float idle = _idleWeight;

        // 每帧先清空所有骨骼的旋转/位移/缩放，再按片段/通道/动作/变身/飞行/弹簧各层叠加
        foreach (var kv in _bones)
        {
            kv.Value.RotationDegrees = 0f;
            if (_restPos.TryGetValue(kv.Key, out var rest)) kv.Value.Position = rest;
            float baseScale = _index.TryGetValue(kv.Key, out int defIndex) ? _cfg.Bones[defIndex].Scale : 1f;
            kv.Value.Scale = new Vector2(baseScale, baseScale);
        }

        // 片段层：Clip/Root 整体位移/旋转/缩放 + Clip/Bone_* 旋转（待机权重为 0 时整层关闭）
        if (_motion != null)
        {
            if (_clipRoot != null && idle > 0.001f)
            {
                _motion.Position = _clipRoot.Position * idle;
                _motion.Rotation = _clipRoot.Rotation * idle;
                _motion.Scale = Vector2.One.Lerp(_clipRoot.Scale, idle);
                _motion.Modulate = _clipRoot.Modulate;
            }
            else
            {
                _motion.Position = Vector2.Zero;
                _motion.Rotation = 0f;
                _motion.Scale = Vector2.One;
                _motion.Modulate = Colors.White;
            }
        }
        if (idle > 0.001f)
        {
            foreach (var kv in _clipBones)
            {
                if (Mathf.Abs(kv.Value.Rotation) > 0.00001f)
                    AddRot(kv.Key, Mathf.RadToDeg(kv.Value.Rotation) * idle);
            }
        }

        // 程序化惯性通道
        var channels = _cfg.RotChannels;
        for (int i = 0; i < channels.Length; i++)
        {
            var ch = channels[i];
            float ang = ch.Amp * amp * idle * Mathf.Sin(_t * Mathf.Tau / Mathf.Max(0.01f, ch.Period) + ch.Phase + _seedPhase * 0.12f);
            AddRot(ch.Bone, ang);
        }

        // 呼吸：躯干多谐波缩放 + 身体起伏/微侧摆
        if (_bones.TryGetValue(_cfg.ScaleBone, out var scaleNode))
        {
            float phase = _t * Mathf.Tau / Mathf.Max(0.01f, _cfg.ScalePeriod) + _seedPhase * 0.15f;
            float breath = 0.72f * Mathf.Sin(phase) + 0.28f * Mathf.Sin(phase * 2f + 0.8f);
            float sx = 1f - 0.30f * _cfg.ScaleAmp * breath * amp * idle;
            float sy = 1f + _cfg.ScaleAmp * breath * amp * idle;
            scaleNode.Scale = new Vector2(sx, sy);
        }
        if (_bones.TryGetValue(_cfg.BobBone, out var bobNode) && _restPos.TryGetValue(_cfg.BobBone, out var bobRest))
        {
            float phase = _t * Mathf.Tau / Mathf.Max(0.01f, _cfg.BobPeriod);
            float b = Mathf.Sin(phase) * 0.85f + Mathf.Sin(phase * 2f + 0.6f) * 0.15f;
            float sway = Mathf.Sin(phase * 0.5f + 0.9f) * 0.35f * Mathf.Abs(_cfg.BobAmp) * idle;
            bobNode.Position = bobRest + new Vector2(sway, _cfg.BobAmp * b * amp * idle);
        }
        // 火苗独立抖动
        if (_cfg.HasFlame && _bones.TryGetValue(_cfg.FlameBone, out var flame) && _restPos.TryGetValue(_cfg.FlameBone, out var flameRest))
        {
            float b = Mathf.Sin(_t * Mathf.Tau / Mathf.Max(0.01f, _cfg.BobPeriod));
            float fy = _cfg.FlameAmpY * Mathf.Sin(_t * _cfg.FlameFreqY + _seedPhase) - _cfg.FlameBobCouple * b * amp;
            flame.Position = flameRest + new Vector2(_cfg.FlameAmpX * Mathf.Sin(_t * _cfg.FlameFreqX + 1.1f), fy);
            flame.RotationDegrees = _cfg.FlameRotAmp * Mathf.Sin(_t * _cfg.FlameRotFreq);
            if (_cfg.FlameScaleAmp != 0f)
            {
                float sc = 1f + _cfg.FlameScaleAmp * Mathf.Sin(_t * _cfg.FlameScaleFreq);
                flame.Scale = new Vector2(sc, sc);
            }
        }

        // 旧式一次性动作（片段层不可用时的回退）
        if (_action != DragonRigAction.None && _cfg.Actions.TryGetValue(_action, out var def))
        {
            float t = _actionTime;
            float wa = 0f, wb = 0f;
            if (t < def.T1) wa = EaseOut(t / Mathf.Max(0.001f, def.T1));
            else if (t < def.T2)
            {
                float f = EaseOut((t - def.T1) / Mathf.Max(0.001f, def.T2 - def.T1));
                wa = 1f - f; wb = f;
            }
            else
            {
                float f = Smooth((t - def.T2) / Mathf.Max(0.001f, def.Dur - def.T2));
                wb = 1f - f;
            }
            foreach (var kv in def.A) AddRot(kv.Key, kv.Value * wa);
            foreach (var kv in def.B) AddRot(kv.Key, kv.Value * wb);
        }

        // 变身过渡姿势
        if (_transitionPose is { } pose)
        {
            foreach (var (bone, degrees) in pose) AddRot(bone, degrees * _transitionWeight);
        }

        // 飞行扇翼
        if (Mathf.Abs(_wingFlap) > 0.001f)
        {
            AddRot("wing_l", _wingFlap);
            AddRot("wing_r", -_wingFlap);
        }

        // 飞行姿势层：逐骨骼旋转 + 位移 + 缩放（右翼镜像由调用方给角度符号）
        if (_flightPose != null && _flightPoseCount > 0)
        {
            for (int i = 0; i < _flightPoseCount; i++)
            {
                ref readonly var p = ref _flightPose[i];
                if (string.IsNullOrEmpty(p.Bone) || !_bones.TryGetValue(p.Bone!, out var node)) continue;
                if (Mathf.Abs(p.Rot) > 0.0001f) node.RotationDegrees += p.Rot;
                if (p.Dx != 0f || p.Dy != 0f) node.Position += new Vector2(p.Dx, p.Dy);
                if (Mathf.Abs(p.Scale - 1f) > 0.0001f) node.Scale *= p.Scale;
            }
        }

        // 待机随机小动作
        if (_quirk != null && _action == DragonRigAction.None && !_dead && idle > 0.001f)
        {
            float dur = Mathf.Max(0.05f, _quirk.Duration);
            float p = 1f - _quirkLeft / dur;
            float env = Mathf.Sin(Mathf.Clamp(p, 0f, 1f) * Mathf.Pi) * idle;
            foreach (var kv in _quirk.Bones) AddRot(kv.Key, kv.Value * env);
        }

        // 弹簧二级动力学
        for (int i = 0; i < _springs.Length; i++)
        {
            ref var s = ref _springs[i];
            if (Mathf.Abs(s.Angle) > 0.001f) AddRot(s.Def.Bone, s.Angle);
        }

        // 格挡前景翼：双翼向内深折时（仅红龙魔格挡片段会超过约 20°）把前景翼淡入盖住躯干；头在更高层仍露出。
        float guardFold = 0f;
        if (_bones.TryGetValue("wing_l", out var guardL) && _bones.TryGetValue("wing_r", out var guardR))
            guardFold = Mathf.Min(-guardL.RotationDegrees, guardR.RotationDegrees);
        _guardAlpha = Smooth((guardFold - 14f) / 12f);
        UpdatePartTransforms();
    }

    /// <summary>按骨骼链当前变换逐帧写入各部件 Sprite 的变换；同时刷新眼睑/辉光/口部火光。</summary>
    private void UpdatePartTransforms()
    {
        bool blink = _blinkLeft > 0f || _dead;
        for (int i = 0; i < _parts.Count; i++)
        {
            var rec = _parts[i];
            if (rec.FrontWing)
            {
                bool guardShow = _guardAlpha > 0.012f && !_dead;
                rec.Sprite.Visible = guardShow;
                if (!guardShow) continue;
                float guardBase = rec.Role is RigPartRole.Glow or RigPartRole.SteadyGlow ? rec.BaseOpacity : 1f;
                rec.Sprite.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(guardBase * _guardAlpha, 0f, 1.4f));
            }
            else switch (rec.Role)
            {
                case RigPartRole.Eyelid:
                    rec.Sprite.Visible = blink;
                    break;
                case RigPartRole.Glow:
                {
                    rec.Sprite.Visible = true;
                    float pulse = _cfg.GlowPeriod > 0f
                        ? 0.62f - 0.38f * Mathf.Cos(_t * Mathf.Tau / _cfg.GlowPeriod)
                        : 0.62f + 0.26f * Mathf.Sin(_t * 2.15f + rec.Phase) + 0.12f * Mathf.Sin(_t * 5.4f + rec.Phase * 1.7f);
                    float a = Mathf.Clamp((pulse * _cfg.GlowPulse + _glowBoost) * rec.BaseOpacity, 0.05f, 1.35f) * (_dead ? 0.5f : 1f);
                    rec.Sprite.Modulate = new Color(1f, 1f, 1f, a);
                    break;
                }
                case RigPartRole.MouthGlow:
                {
                    float a = Mathf.Clamp(_mouthGlow * rec.BaseOpacity, 0f, 1.4f);
                    rec.Sprite.Visible = a > 0.015f;
                    rec.Sprite.Modulate = new Color(1f, 1f, 1f, a);
                    break;
                }
            }
            Transform2D m = rec.Base;
            Node? node = rec.Bone;
            while (node != null && !ReferenceEquals(node, this))
            {
                if (node is Node2D n2) m = n2.Transform * m;
                node = node.GetParent();
            }
            rec.Sprite.Transform = m;
        }
    }

    private void AddRot(string bone, float deg)
    {
        if (Mathf.Abs(deg) < 0.0001f) return;
        if (_bones.TryGetValue(bone, out var n)) n.RotationDegrees += deg;
    }

    private static float EaseOut(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return 1f - (1f - x) * (1f - x);
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    // ================= 手写 Godot 源生成器等价的绑定（工程无 Godot.NET.Sdk / 源生成器） =================

    public new class MethodName : Node2D.MethodName
    {
        public new static readonly StringName _Ready = "_Ready";
        public new static readonly StringName _Process = "_Process";
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    internal static List<MethodInfo> GetGodotMethodList()
    {
        List<MethodInfo> list = new List<MethodInfo>(2);
        list.Add(new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null));
        list.Add(new MethodInfo(MethodName._Process, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
        {
            new PropertyInfo(Variant.Type.Float, "delta", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
        }, null));
        return list;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
    {
        if (method == MethodName._Ready && args.Count == 0) { _Ready(); ret = default; return true; }
        if (method == MethodName._Process && args.Count == 1) { _Process(VariantUtils.ConvertTo<double>(in args[0])); ret = default; return true; }
        return base.InvokeGodotClassMethod(in method, args, out ret);
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    protected override bool HasGodotClassMethod(in godot_string_name method)
    {
        if (method == MethodName._Ready) return true;
        if (method == MethodName._Process) return true;
        return base.HasGodotClassMethod(in method);
    }
}

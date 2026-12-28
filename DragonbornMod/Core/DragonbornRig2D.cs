using System;
using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using MegaCrit.Sts2.Core.Logging;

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
}

/// <summary>
/// 通用 2D 骨骼立绘：按 RigConfig 的骨骼表把部件贴图挂成 Node2D 骨骼链，
/// 用 _Process 逐帧写入旋转/缩放/位移，实现待机呼吸与攻击/施法/受击/格挡/死亡动作。
/// 坐标沿用对应形态源 PNG 的像素坐标。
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
    }

    private readonly Dictionary<string, Node2D> _bones = new();
    private readonly Dictionary<string, Vector2> _restPos = new();
    private readonly Dictionary<string, int> _index = new();
    private readonly List<PartRec> _parts = new();
    private Node2D? _partsLayer;
    private bool _built;

    private DragonRigAction _action = DragonRigAction.None;
    private float _actionTime;
    private float _t;
    private bool _dead;
    private bool _processLogged;

    /// <summary>全部部件贴图是否成功加载；为 false 时调用方应回退到整张形态 PNG。</summary>
    public bool PartsOk { get; private set; }

    public DragonbornRig2D() : this(DragonbornRigConfigs.Stage0) { }

    public DragonbornRig2D(RigConfig cfg)
    {
        _cfg = cfg;
    }

    public override void _Ready()
    {
        Build();
    }

    /// <summary>创建骨骼与部件节点（可重复调用）。</summary>
    public void Build()
    {
        if (_built) return;
        _built = true;
        bool ok = true;
        var defs = _cfg.Bones;
        for (int i = 0; i < defs.Length; i++) _index[defs[i].Name] = i;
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
            if (string.IsNullOrEmpty(d.Parent)) AddChild(node);
            else _bones[d.Parent].AddChild(node);
        }
        // 第二遍：把部件贴图按 Z 顺序平铺到独立图层（不使用 ZIndex，绘制顺序靠节点顺序，
        // 这样游戏对 Visuals 的 Modulate/Visible（如奖励界面压暗）能正常作用到整幅立绘）
        _partsLayer = new Node2D { Name = "Parts" };
        AddChild(_partsLayer);
        var ordered = new List<RigBoneDef>();
        for (int i = 0; i < defs.Length; i++)
            if (!string.IsNullOrEmpty(defs[i].Part)) ordered.Add(defs[i]);
        ordered.Sort((x, y) => x.Z.CompareTo(y.Z));
        int total = ordered.Count, loaded = 0;
        foreach (var d in ordered)
        {
            Texture2D? tex = null;
            try { tex = DragonArt.Load(d.Part); }
            catch (Exception e) { Log.Warn("[DragonbornMod] rig part load failed: " + d.Part + " " + e.Message); }
            if (tex == null) { ok = false; continue; }
            var sprite = new Sprite2D
            {
                Name = "Part_" + d.Name,
                Texture = tex,
                Centered = false,
            };
            _partsLayer.AddChild(sprite);
            _parts.Add(new PartRec
            {
                Bone = _bones[d.Name],
                Sprite = sprite,
                Base = new Transform2D(0f, new Vector2(d.PartX - d.PivotX, d.PartY - d.PivotY)),
            });
            loaded++;
        }
        PartsOk = ok;
        UpdatePartTransforms();
        Log.Info($"[DragonbornMod] rig built: parts {loaded}/{total}, ok={ok}");
        if (!ok) Log.Warn("[DragonbornMod] rig parts incomplete; falling back to static stage sprite.");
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
        if (action == DragonRigAction.Death) _dead = true;
    }

    public void ResetPose()
    {
        EnsureBuilt();
        _action = DragonRigAction.None;
        _actionTime = 0f;
        _dead = false;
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
            Log.Warn("[DragonbornMod] rig flash failed: " + e.Message);
        }
    }

    private (string Bone, float Degrees)[]? _transitionPose;
    private float _transitionWeight;

    internal void SetTransitionPose((string Bone, float Degrees)[]? pose, float weight = 0f)
    {
        _transitionPose = pose;
        _transitionWeight = weight;
    }

    internal Vector2? BoneAnchorGlobal(string name, Vector2 sourcePixel)
    {
        return _bones.TryGetValue(name, out var bone) && _index.TryGetValue(name, out int i)
            ? bone.ToGlobal(sourcePixel - new Vector2(_cfg.Bones[i].PivotX, _cfg.Bones[i].PivotY))
            : null;
    }

    internal void SetRebirthMaterial(ShaderMaterial? material)
    {
        foreach (var part in _parts) part.Sprite.Material = material;
    }

    private void EnsureBuilt()
    {
        if (!_built) Build();
    }

    public override void _Process(double delta)
    {
        if (!PartsOk) return;
        if (!_processLogged)
        {
            _processLogged = true;
            Log.Info("[DragonbornMod] rig _Process callback active");
        }
        float dt = (float)delta;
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
        ApplyPose();
    }

    private void ApplyPose()
    {
        float amp = _dead ? 0.25f : 1f;

        // 每帧先清零所有骨骼旋转，再按通道叠加（同一骨骼可挂多条通道，形成非线性扇动）
        foreach (var kv in _bones) kv.Value.RotationDegrees = 0f;
        var channels = _cfg.RotChannels;
        for (int i = 0; i < channels.Length; i++)
        {
            var ch = channels[i];
            float ang = ch.Amp * amp * Mathf.Sin(_t * Mathf.Tau / Mathf.Max(0.01f, ch.Period) + ch.Phase);
            AddRot(ch.Bone, ang);
        }
        // 躯干呼吸缩放（Y 方向）
        if (_bones.TryGetValue(_cfg.ScaleBone, out var scaleNode))
        {
            float b = Mathf.Sin(_t * Mathf.Tau / Mathf.Max(0.01f, _cfg.ScalePeriod));
            scaleNode.Scale = new Vector2(1f, 1f + _cfg.ScaleAmp * b * amp);
        }
        // 身体悬浮/呼吸起伏
        if (_bones.TryGetValue(_cfg.BobBone, out var bobNode) && _restPos.TryGetValue(_cfg.BobBone, out var bobRest))
        {
            float b = Mathf.Sin(_t * Mathf.Tau / Mathf.Max(0.01f, _cfg.BobPeriod));
            bobNode.Position = bobRest + new Vector2(0f, _cfg.BobAmp * b * amp);
        }
        // 火苗独立抖动
        if (_cfg.HasFlame && _bones.TryGetValue(_cfg.FlameBone, out var flame) && _restPos.TryGetValue(_cfg.FlameBone, out var flameRest))
        {
            float b = Mathf.Sin(_t * Mathf.Tau / Mathf.Max(0.01f, _cfg.BobPeriod));
            float fy = _cfg.FlameAmpY * Mathf.Sin(_t * _cfg.FlameFreqY) - _cfg.FlameBobCouple * b * amp;
            flame.Position = flameRest + new Vector2(_cfg.FlameAmpX * Mathf.Sin(_t * _cfg.FlameFreqX), fy);
            flame.RotationDegrees = _cfg.FlameRotAmp * Mathf.Sin(_t * _cfg.FlameRotFreq);
            if (_cfg.FlameScaleAmp != 0f)
            {
                float sc = 1f + _cfg.FlameScaleAmp * Mathf.Sin(_t * _cfg.FlameScaleFreq);
                flame.Scale = new Vector2(sc, sc);
            }
        }

        // 动作偏移叠加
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

        if (_transitionPose is { } pose)
        {
            foreach (var (bone, degrees) in pose) AddRot(bone, degrees * _transitionWeight);
        }
        UpdatePartTransforms();
    }

    /// <summary>按骨骼链当前变换逐帧写入各部件 Sprite 的变换（部件平铺在同一图层，保持 Z 顺序）。</summary>
    private void UpdatePartTransforms()
    {
        for (int i = 0; i < _parts.Count; i++)
        {
            var rec = _parts[i];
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

using Godot;
using BaseLib.Abstracts;

namespace DragonbornMod.Pools;

/// <summary>龙裔卡池（内容通过 BaseLib [Pool] 属性自动归池，无需手动列举）。</summary>
public sealed class DragonbornCardPool : CustomCardPoolModel
{
    public override string Title => "dragonborn";
    public override string EnergyColorName => "ironclad";
    public override string CardFrameMaterialPath => "card_frame_red";
    public override Color DeckEntryCardColor => new Color("D62000");
    public override Color EnergyOutlineColor => new Color("802020");
    public override bool IsColorless => false;
}

/// <summary>龙裔遗物池（内容通过 BaseLib [Pool] 属性自动归池）。</summary>
public sealed class DragonbornRelicPool : CustomRelicPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override Color LabOutlineColor => new Color("D62000");
}

/// <summary>龙裔药水池（内容通过 BaseLib [Pool] 属性自动归池，同时在药水研究所展示）。</summary>
public sealed class DragonbornPotionPool : CustomPotionPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override Color LabOutlineColor => new Color("D62000");
}

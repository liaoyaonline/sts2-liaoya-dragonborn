using BaseLib.Abstracts;
using BaseLib.Utils.Attributes;
using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace DragonbornMod.Pools;

/// <summary>龙裔卡池。卡牌通过 [Pool(typeof(DragonbornCardPool))] 由 BaseLib 自动加入。</summary>
[CustomID("DRAGONBORN_CARD_POOL")]
public sealed class DragonbornCardPool : CustomCardPoolModel
{
    public override string Title => "dragonborn";
    public override string EnergyColorName => "ironclad";
    public override string CardFrameMaterialPath => "card_frame_red";
    public override Color DeckEntryCardColor => new Color("D62000");
    public override Color EnergyOutlineColor => new Color("802020");
    public override bool IsColorless => false;
}

/// <summary>龙裔遗物池。遗物通过 [Pool(typeof(DragonbornRelicPool))] 由 BaseLib 自动加入。</summary>
[CustomID("DRAGONBORN_RELIC_POOL")]
public sealed class DragonbornRelicPool : CustomRelicPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override Color LabOutlineColor => new Color("D62000");
}

/// <summary>龙裔药水池。药水通过 [Pool(typeof(DragonbornPotionPool))] 由 BaseLib 自动加入。</summary>
[CustomID("DRAGONBORN_POTION_POOL")]
public sealed class DragonbornPotionPool : CustomPotionPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override Color LabOutlineColor => new Color("D62000");
}

using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace DragonbornMod.Relics;

/// <summary>龙裔遗物基类：图标由 DragonbornMod.pck 提供，按 BaseLib 示例覆写三处图标路径。</summary>
public abstract class DragonRelic : CustomRelicModel
{
    protected DragonRelic() : base(true) { }

    private string ArtEntry => base.Id.Entry.ToLowerInvariant();

    public override string PackedIconPath => "res://images/relics/dragonborn/" + ArtEntry + ".ctex";
    protected override string PackedIconOutlinePath => "res://images/relics/dragonborn/" + ArtEntry + "_outline.ctex";
    protected override string BigIconPath => PackedIconPath;

    protected static IHoverTip TipEnergy => new HoverTip(new LocString("card_keywords", "DRAGON_ENERGY.title"), new LocString("card_keywords", "DRAGON_ENERGY.description"));
    protected static IHoverTip TipBurn => new HoverTip(new LocString("card_keywords", "DRAGON_BURN.title"), new LocString("card_keywords", "DRAGON_BURN.description"));
    protected static IHoverTip TipFlight => new HoverTip(new LocString("card_keywords", "DRAGON_FLIGHT.title"), new LocString("card_keywords", "DRAGON_FLIGHT.description"));
    protected static IHoverTip TipTreasure => new HoverTip(new LocString("card_keywords", "DRAGON_TREASURE.title"), new LocString("card_keywords", "DRAGON_TREASURE.description"));

    // 以下两个属性由游戏的 [SavedProperty] 机制随玩家存档保存，并在联机进入房间时
    // 通过 CombatStateSynchronizer（SerializablePlayer.Relics）同步给所有客户端，
    // 用于让其他客户端的财宝堆与龙裔玩家的藏宝库保持一致。
    private string _treasureVaultData = "";
    private int _treasureEnergyData = -1;

    /// <summary>藏宝库条目快照（每行一个卡牌条目）；联机同步与存档用。</summary>
    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string TreasureVaultData
    {
        get => _treasureVaultData;
        set => _treasureVaultData = value ?? "";
    }

    /// <summary>财宝能量；-1 表示尚未写入（旧存档 / 迁移前）。</summary>
    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int TreasureEnergyData
    {
        get => _treasureEnergyData;
        set => _treasureEnergyData = value;
    }
}

using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace DragonbornMod.Relics;

/// <summary>龙裔遗物基类：占位图标均指向铁甲战士的「燃烧之血」。</summary>
public abstract class DragonRelic : CustomRelicModel
{
    protected DragonRelic() : base(true) { }

    public override string PackedIconPath => ImageHelper.GetImagePath("atlases/relic_atlas.sprites/burning_blood.tres");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("atlases/relic_outline_atlas.sprites/burning_blood.tres");
    protected override string BigIconPath => ImageHelper.GetImagePath("relics/burning_blood.png");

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

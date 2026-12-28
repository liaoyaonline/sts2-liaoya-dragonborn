using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Pools;

namespace DragonbornMod.Cards;

/// <summary>知识恶魔「求知之价」选项：抽3张牌并消耗其中1张。</summary>
public sealed class TreasureKnowledgeDrawOption : CardModel
{
    public TreasureKnowledgeDrawOption()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, shouldShowInCardLibrary: false)
    {
    }

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

/// <summary>知识恶魔「求知之价」选项：获得2点龙裔能量并加入1张晕眩到弃牌堆。</summary>
public sealed class TreasureKnowledgeEnergyOption : CardModel
{
    public TreasureKnowledgeEnergyOption()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, shouldShowInCardLibrary: false)
    {
    }

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

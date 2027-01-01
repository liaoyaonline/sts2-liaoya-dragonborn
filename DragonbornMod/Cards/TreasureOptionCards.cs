using System;
using System.Collections.Generic;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.HoverTips;
using DragonbornMod.Core;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Pools;

namespace DragonbornMod.Cards;

/// <summary>知识恶魔「求知之价」选项：抽3张牌并消耗其中1张。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_KNOWLEDGE_DRAW_OPTION")]
public sealed class TreasureKnowledgeDrawOption : CustomCardModel
{
    public TreasureKnowledgeDrawOption()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), Array.Empty<IHoverTip>());

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

/// <summary>知识恶魔「求知之价」选项：获得2点龙裔能量并加入1张晕眩到弃牌堆。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_KNOWLEDGE_ENERGY_OPTION")]
public sealed class TreasureKnowledgeEnergyOption : CustomCardModel
{
    public TreasureKnowledgeEnergyOption()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), Array.Empty<IHoverTip>());

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

/// <summary>组装师（升级）仆从三选一：守护机器人。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_ROBOT_OPTION_GUARD")]
public sealed class TreasureRobotOptionGuard : CustomCardModel
{
    public TreasureRobotOptionGuard()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

/// <summary>组装师（升级）仆从三选一：戳刺机器人。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_ROBOT_OPTION_STAB")]
public sealed class TreasureRobotOptionStab : CustomCardModel
{
    public TreasureRobotOptionStab()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

/// <summary>组装师（升级）仆从三选一：电击机器人。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_ROBOT_OPTION_ZAP")]
public sealed class TreasureRobotOptionZap : CustomCardModel
{
    public TreasureRobotOptionZap()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;
}

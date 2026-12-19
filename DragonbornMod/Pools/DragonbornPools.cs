using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Cards;
using DragonbornMod.Relics;
using DragonbornMod.Potions;

namespace DragonbornMod.Pools;

/// <summary>龙裔卡池（Title 决定卡图目录名，这里固定为 dragonborn；占位卡图在卡牌基类重定向）。</summary>
public sealed class DragonbornCardPool : CardPoolModel
{
    public override string Title => "dragonborn";
    public override string EnergyColorName => "ironclad";
    public override string CardFrameMaterialPath => "card_frame_red";
    public override Color DeckEntryCardColor => new Color("D62000");
    public override Color EnergyOutlineColor => new Color("802020");
    public override bool IsColorless => false;

    protected override CardModel[] GenerateAllCards()
    {
        return new CardModel[]
        {
            // 基础
            ModelDb.Card<DragonbornClawStrike>(),
            ModelDb.Card<DragonbornScaleDefend>(),
            ModelDb.Card<DragonbornBreath>(),
            ModelDb.Card<DragonbornGatherEnergy>(),
            // 通用
            ModelDb.Card<DragonbornTrialBreath>(),
            ModelDb.Card<DragonbornFireTongue>(),
            ModelDb.Card<DragonbornTailSweep>(),
            ModelDb.Card<DragonbornScaleHardening>(),
            // 变身流
            ModelDb.Card<DragonbornBloodBoil>(),
            ModelDb.Card<DragonbornReverseScale>(),
            ModelDb.Card<DragonbornBloodAwakening>(),
            ModelDb.Card<DragonbornMolting>(),
            ModelDb.Card<DragonbornBloodPact>(),
            // 灼烧流
            ModelDb.Card<DragonbornIgnite>(),
            ModelDb.Card<DragonbornFlameBreath>(),
            ModelDb.Card<DragonbornSearingScales>(),
            ModelDb.Card<DragonbornSpreadFire>(),
            ModelDb.Card<DragonbornEmberRekindle>(),
            ModelDb.Card<DragonbornBurnOutBreath>(),
            // 召唤流
            ModelDb.Card<DragonbornDragonMight>(),
            ModelDb.Card<DragonbornDragonRoar>(),
            ModelDb.Card<DragonbornSacrifice>(),
            ModelDb.Card<DragonbornCommandVassals>(),
            ModelDb.Card<DragonbornExpandLegion>(),
            ModelDb.Card<DragonbornDragonVault>(),
            // 红龙形态专属
            ModelDb.Card<DragonbornRedDragonBreath>(),
            ModelDb.Card<DragonbornSkyDive>(),
            ModelDb.Card<DragonbornWingStorm>(),
            ModelDb.Card<DragonbornRedDragonDread>(),
            ModelDb.Card<DragonbornLegionOverlord>(),
            // 先古
            ModelDb.Card<DragonbornAncestralBreath>(),
            // 龙炎体系（新增 9 张）
            ModelDb.Card<DragonbornScorch>(),
            ModelDb.Card<DragonbornBurst>(),
            ModelDb.Card<DragonbornPierce>(),
            ModelDb.Card<DragonbornDragonScale>(),
            ModelDb.Card<DragonbornDragonNest>(),
            ModelDb.Card<DragonbornFireMonarch>(),
            ModelDb.Card<DragonbornAscensionRitual>(),
            ModelDb.Card<DragonbornFireSnake>(),
            ModelDb.Card<DragonbornFlameGiant>(),
            // 财宝流（新增 6 张）
            ModelDb.Card<DragonbornTreasureTempering>(),
            ModelDb.Card<DragonbornDraconicClaim>(),
            ModelDb.Card<DragonbornEmberRecovery>(),
            ModelDb.Card<DragonbornTreasureBounty>(),
            ModelDb.Card<DragonbornOfferingOfPower>(),
            ModelDb.Card<DragonbornTreasureResonance>()
        };
    }
}

public sealed class DragonbornRelicPool : RelicPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override Color LabOutlineColor => new Color("D62000");

    protected override IEnumerable<RelicModel> GenerateAllRelics()
    {
        return new RelicModel[]
        {
            ModelDb.Relic<DragonbornBloodAmulet>(),
            ModelDb.Relic<DragonbornAncientDragonSoul>(),
            ModelDb.Relic<DragonbornEmberBox>(),
            ModelDb.Relic<DragonbornEverburningBrazier>(),
            ModelDb.Relic<DragonbornWindFeatherCloak>(),
            ModelDb.Relic<DragonbornTamingCollar>(),
            ModelDb.Relic<DragonbornSkyWing>(),
            ModelDb.Relic<DragonbornRedDragonHeart>(),
            ModelDb.Relic<DragonbornSpoilsThrone>(),
            ModelDb.Relic<DragonbornImmortalEmber>(),
            ModelDb.Relic<DragonbornAlchemistBloodVial>()
        };
    }
}

/// <summary>龙裔药水池：4 种龙裔专属药水（同时在药水研究所展示）。</summary>
public sealed class DragonbornPotionPool : PotionPoolModel
{
    public override string EnergyColorName => "ironclad";
    public override Color LabOutlineColor => new Color("D62000");

    protected override IEnumerable<PotionModel> GenerateAllPotions()
    {
        return new PotionModel[]
        {
            ModelDb.Potion<DragonbornBloodPotion>(),
            ModelDb.Potion<DragonbornFlamePotion>(),
            ModelDb.Potion<DragonbornWingPotion>(),
            ModelDb.Potion<DragonbornGreedPotion>()
        };
    }
}

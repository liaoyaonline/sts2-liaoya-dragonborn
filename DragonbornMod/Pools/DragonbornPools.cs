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
            // 基础（4）
            ModelDb.Card<DragonbornClawStrike>(),
            ModelDb.Card<DragonbornScaleDefend>(),
            ModelDb.Card<DragonbornBreath>(),
            ModelDb.Card<DragonbornGatherEnergy>(),
            // 通用（10）
            ModelDb.Card<DragonbornConsumeFlame>(),
            ModelDb.Card<DragonbornFireTongue>(),
            ModelDb.Card<DragonbornTailSweep>(),
            ModelDb.Card<DragonbornScaleHardening>(),
            ModelDb.Card<DragonbornEmberSlash>(),
            ModelDb.Card<DragonbornDragonFangBite>(),
            ModelDb.Card<DragonbornFlameMark>(),
            ModelDb.Card<DragonbornScavenge>(),
            ModelDb.Card<DragonbornTempScaleArmor>(),
            ModelDb.Card<DragonbornEmberShield>(),
            // 变身流（7）
            ModelDb.Card<DragonbornReverseScale>(),
            ModelDb.Card<DragonbornDragonWrath>(),
            ModelDb.Card<DragonbornBloodAwakening>(),
            ModelDb.Card<DragonbornMolting>(),
            ModelDb.Card<DragonbornBloodPact>(),
            ModelDb.Card<DragonbornDragonBloodBoil>(),
            ModelDb.Card<DragonbornSkyAscent>(),
            // 灼烧流（14）
            ModelDb.Card<DragonbornIgnite>(),
            ModelDb.Card<DragonbornFlameBreath>(),
            ModelDb.Card<DragonbornSpreadFire>(),
            ModelDb.Card<DragonbornEmberRekindle>(),
            ModelDb.Card<DragonbornBurnOutBreath>(),
            ModelDb.Card<DragonbornScorchingGaze>(),
            ModelDb.Card<DragonbornBlazingBarrier>(),
            ModelDb.Card<DragonbornBurningBloodline>(),
            ModelDb.Card<DragonbornBurnSigil>(),
            ModelDb.Card<DragonbornUndyingDragonBody>(),
            ModelDb.Card<DragonbornEmberHarvest>(),
            ModelDb.Card<DragonbornLastBreath>(),
            ModelDb.Card<DragonbornWorldBurn>(),
            ModelDb.Card<DragonbornAncestralBreath>(),
            // 召唤流（10）
            ModelDb.Card<DragonbornDragonMight>(),
            ModelDb.Card<DragonbornDragonAwe>(),
            ModelDb.Card<DragonbornSacrifice>(),
            ModelDb.Card<DragonbornCommandVassals>(),
            ModelDb.Card<DragonbornExpandLegion>(),
            ModelDb.Card<DragonbornDragonVault>(),
            ModelDb.Card<DragonbornTreasureSense>(),
            ModelDb.Card<DragonbornTreasureIntuition>(),
            ModelDb.Card<DragonbornTreasureScent>(),
            ModelDb.Card<DragonbornHoardSniff>(),
            // 红龙形态专属（4）
            ModelDb.Card<DragonbornRedDragonBreath>(),
            ModelDb.Card<DragonbornSkyDive>(),
            ModelDb.Card<DragonbornWingStorm>(),
            ModelDb.Card<DragonbornLegionOverlord>(),
            // 龙炎体系（12）
            ModelDb.Card<DragonbornDragonScale>(),
            ModelDb.Card<DragonbornDragonNest>(),
            ModelDb.Card<DragonbornFireMonarch>(),
            ModelDb.Card<DragonbornAscensionRitual>(),
            ModelDb.Card<DragonbornFireSnake>(),
            ModelDb.Card<DragonbornFlameGiant>(),
            ModelDb.Card<DragonbornMasteryScorch>(),
            ModelDb.Card<DragonbornMasteryBurst>(),
            ModelDb.Card<DragonbornMasteryPierce>(),
            ModelDb.Card<DragonbornBurnSoul>(),
            ModelDb.Card<DragonbornFireElementalKing>(),
            ModelDb.Card<DragonbornIncinerateAll>(),
            // 灼烧 / 蓄能补充（4）
            ModelDb.Card<DragonbornFlameBulwark>(),
            ModelDb.Card<DragonbornEmberRebirth>(),
            ModelDb.Card<DragonbornDragonflameBaptism>(),
            ModelDb.Card<DragonbornScaleMaintenance>(),
            // 财宝流（9）
            ModelDb.Card<DragonbornHiveEffect>(),
            ModelDb.Card<DragonbornScourBattlefield>(),
            ModelDb.Card<DragonbornTreasureBounty>(),
            ModelDb.Card<DragonbornOfferingOfPower>(),
            ModelDb.Card<DragonbornTreasureResonance>(),
            ModelDb.Card<DragonbornDragonTreasure>(),
            ModelDb.Card<DragonbornPlunderStrike>(),
            ModelDb.Card<DragonbornHoardEruption>(),
            ModelDb.Card<DragonbornVaultTransfer>()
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

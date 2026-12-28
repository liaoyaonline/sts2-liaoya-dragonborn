using System;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace DragonbornMod.Powers;

/// <summary>财宝能力牌持续规则的可见 Buff 标记；图标数字为层数，描述按实际层数与财宝加成动态刷新。</summary>
public abstract class TreasureMarkerPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    /// <summary>对应的财宝规则（用于读取实际层数与加成）。</summary>
    protected virtual TreasureRule? Rule => null;

    protected virtual void AddDescriptionVars(LocString loc, int stacks, int bonus) { }

    protected static int V(int basePerStack, int stacks, int bonus) => basePerStack * stacks + bonus;

    public override LocString Description
    {
        get
        {
            LocString loc = base.Description;
            int stacks = Math.Max(1, Amount);
            int bonus = 0;
            try
            {
                if (IsMutable && Rule is TreasureRule rule)
                {
                    Creature? owner = Owner;
                    var state = owner?.GetPower<TreasureCombatPower>();
                    if (state != null)
                    {
                        int rs = state.RuleStacks(rule);
                        if (rs > 0) stacks = rs;
                        bonus = state.RuleBonus(rule);
                    }
                }
            }
            catch
            {
                // 图鉴或未上场状态按基础层数显示
            }
            AddDescriptionVars(loc, stacks, bonus);
            return loc;
        }
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_AEON_TIDE_POWER")]
public sealed class TreasureAeonTidePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.AeonTide;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Energy", V(1, stacks, bonus));
        loc.Add("Block", V(4, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_AXEBOT_REBOOT_POWER")]
public sealed class TreasureAxebotRebootPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.AxebotReboot;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Block", V(6, stacks, bonus));
        loc.Add("Charges", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_BOWLBUG_NECTAR_POWER")]
public sealed class TreasureBowlbugNectarPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.BowlbugNectar;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
        => loc.Add("Block", V(1, stacks, bonus));
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_BYGONE_EFFIGY_POWER")]
public sealed class TreasureBygoneEffigyPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.BygoneEffigy;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Strength", stacks * 2);
        loc.Add("Draw", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_CALCIFIED_RITUAL_POWER")]
public sealed class TreasureCalcifiedRitualPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.CalcifiedRitual;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Strength", stacks);
        loc.Add("Block", V(1, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_CUBEX_CADENCE_POWER")]
public sealed class TreasureCubexCadencePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.CubexCadence;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
        => loc.Add("Draw", V(1, stacks, bonus));
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_DAMP_RITE_POWER")]
public sealed class TreasureDampRitePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.DampRite;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
        => loc.Add("Energy", V(1, stacks, bonus));
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_DEVOTED_RITUAL_POWER")]
public sealed class TreasureDevotedRitualPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.DevotedRitual;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
        => loc.Add("Strength", stacks);
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_ENTOMANCER_HIVE_POWER")]
public sealed class TreasureEntomancerHivePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.EntomancerHive;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
        => loc.Add("Block", V(1, stacks, bonus));
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_EXOSKELETON_SAVE_POWER")]
public sealed class TreasureExoskeletonSavePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.ExoskeletonSave;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Draw", stacks);
        loc.Add("Charges", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_FABRICATOR_FLOW_POWER")]
public sealed class TreasureFabricatorFlowPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.FabricatorFlow;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Block", V(2, stacks, bonus));
        loc.Add("Draw", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_KIN_PRIEST_PRAYER_POWER")]
public sealed class TreasureKinPriestPrayerPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.KinPriestPrayer;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Block", V(2, stacks, bonus));
        loc.Add("Draw", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_LAGAVULIN_BULWARK_POWER")]
public sealed class TreasureLagavulinBulwarkPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.LagavulinBulwark;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Dexterity", stacks);
        loc.Add("Block", V(2, stacks, bonus));
        loc.Add("Draw", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_LIVING_FOG_MIASMA_POWER")]
public sealed class TreasureLivingFogMiasmaPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.LivingFogMiasma;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Weak", stacks);
        loc.Add("Burn", V(2, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_MAGI_SHIELD_POWER")]
public sealed class TreasureMagiShieldPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.MagiShield;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Block", V(3, stacks, bonus));
        loc.Add("Discount", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_MECHA_KNIGHT_FORGE_POWER")]
public sealed class TreasureMechaKnightForgePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.MechaKnightForge;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Strength", stacks);
        loc.Add("BlockPerTrigger", stacks);
        loc.Add("BlockMax", V(4, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_MYSTERIOUS_OATH_POWER")]
public sealed class TreasureMysteriousOathPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.MysteriousOath;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Strength", stacks);
        loc.Add("MaxExtra", stacks * 2);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_PARAFRIGHT_ILLUSION_POWER")]
public sealed class TreasureParafrightIllusionPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.ParafrightIllusion;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Reduce", V(3, stacks, bonus));
        loc.Add("Draw", stacks);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_QUEEN_MAJESTY_POWER")]
public sealed class TreasureQueenMajestyPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.QueenMajesty;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Block", V(2, stacks, bonus));
        loc.Add("Draw", stacks);
        loc.Add("Energy", V(1, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_SPINY_TOAD_THORNS_POWER")]
public sealed class TreasureSpinyToadThornsPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.SpinyToadThorns;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Damage", V(4, stacks, bonus));
        loc.Add("Burn", V(1, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_TEST_SUBJECT_REVIVE_POWER")]
public sealed class TreasureTestSubjectRevivePower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.TestSubjectRevive;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Charges", stacks);
        loc.Add("Energy", 1 + bonus);
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_THE_OBSCURA_STEP_POWER")]
public sealed class TreasureTheObscuraStepPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.TheObscuraStep;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Damage", V(3, stacks, bonus));
        loc.Add("Block", V(4, stacks, bonus));
    }
}

[BaseLib.Utils.Attributes.CustomID("TREASURE_WATERFALL_STEAM_POWER")]
public sealed class TreasureWaterfallSteamPower : TreasureMarkerPower
{
    protected override TreasureRule? Rule => TreasureRule.WaterfallSteam;
    protected override void AddDescriptionVars(LocString loc, int stacks, int bonus)
    {
        loc.Add("Burn", V(2, stacks, bonus));
        loc.Add("EnergyBurn", V(3, stacks, bonus));
        loc.Add("Block", V(4, stacks, bonus));
    }
}

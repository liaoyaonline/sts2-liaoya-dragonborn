using System.Collections.Generic;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Potions;

/// <summary>龙裔专属药水的基类（供药水研究所可见性补丁识别）。</summary>
public abstract class DragonPotion : CustomPotionModel
{
    protected DragonPotion() : base(true) { }

    // 图标由 DragonbornMod.pck 提供（res://images/potions/dragonborn/*.ctex），按 BaseLib CustomPotionModel 官方属性覆盖。
    private string ArtEntry => base.Id.Entry.ToLowerInvariant();

    public override string? CustomPackedImagePath => "res://images/potions/dragonborn/" + ArtEntry + ".ctex";
    public override string? CustomPackedOutlinePath => "res://images/potions/dragonborn/" + ArtEntry + "_outline.ctex";
    public override string? CustomLargeImagePath => CustomPackedImagePath;

    protected static IHoverTip TipEnergy => new HoverTip(new LocString("card_keywords", "DRAGON_ENERGY.title"), new LocString("card_keywords", "DRAGON_ENERGY.description"));
    protected static IHoverTip TipBurn => new HoverTip(new LocString("card_keywords", "DRAGON_BURN.title"), new LocString("card_keywords", "DRAGON_BURN.description"));
    protected static IHoverTip TipFlight => new HoverTip(new LocString("card_keywords", "DRAGON_FLIGHT.title"), new LocString("card_keywords", "DRAGON_FLIGHT.description"));
    protected static IHoverTip TipTreasure => new HoverTip(new LocString("card_keywords", "DRAGON_TREASURE.title"), new LocString("card_keywords", "DRAGON_TREASURE.description"));
}

/// <summary>龙血药剂：获得3点龙裔能量。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornPotionPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLOOD_POTION")]
public sealed class DragonbornBloodPotion : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonEnergyPower>(3m) };
    public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipEnergy };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var me = base.Owner.Creature;
        await DragonbornRules.GainEnergyAsync(me, DynamicVars["DragonEnergyPower"].IntValue, me, null);
    }
}

/// <summary>烈焰药剂：对所有敌人施加4层灼烧。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornPotionPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_POTION")]
public sealed class DragonbornFlamePotion : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonBurnPower>(4m) };
    public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipBurn };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var me = base.Owner.Creature;
        var state = me.CombatState;
        if (state == null) return;
        int layers = DynamicVars["DragonBurnPower"].IntValue;
        foreach (var e in state.HittableEnemies.ToList())
        {
            if (e.IsAlive)
                await DragonbornRules.ApplyBurnAsync(e, layers, me, fromTaggedCard: false, null);
        }
    }
}

/// <summary>龙翼药剂：获得2层飞行。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornPotionPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_WING_POTION")]
public sealed class DragonbornWingPotion : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new PowerVar<DragonFlightPower>(2m) };
    public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipFlight };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await DragonbornRules.GainFlightAsync(base.Owner.Creature, DynamicVars["DragonFlightPower"].IntValue, null);
    }
}

/// <summary>贪婪药剂：获得2点财宝能量（跨关卡保留）。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornPotionPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_GREED_POTION")]
public sealed class DragonbornGreedPotion : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DynamicVar("TreasureEnergy", 2m) };
    public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { TipTreasure };

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        DragonbornTreasure.For(base.Owner).AddEnergy(DynamicVars["TreasureEnergy"].IntValue);
        return Task.CompletedTask;
    }
}

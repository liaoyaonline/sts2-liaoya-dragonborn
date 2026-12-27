using System.Collections.Generic;
using BaseLib.Abstracts;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Core;

namespace DragonbornMod.Potions;

/// <summary>龙裔专属药水的基类（供图标补丁与药水研究所可见性补丁识别）。</summary>
public abstract class DragonPotion : CustomPotionModel
{
    protected DragonPotion() : base(true) { }
}

/// <summary>龙血药剂：获得3点龙裔能量。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornPotionPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_BLOOD_POTION")]
public sealed class DragonbornBloodPotion : DragonPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var me = base.Owner.Creature;
        await DragonbornRules.GainEnergyAsync(me, 3, me, null);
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

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var me = base.Owner.Creature;
        var state = me.CombatState;
        if (state == null) return;
        foreach (var e in state.HittableEnemies.ToList())
        {
            if (e.IsAlive)
                await DragonbornRules.ApplyBurnAsync(e, 4, me, fromTaggedCard: false, null);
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

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await DragonbornRules.GainFlightAsync(base.Owner.Creature, 2, null);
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

    protected override Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        DragonbornTreasure.For(base.Owner).AddEnergy(2);
        return Task.CompletedTask;
    }
}

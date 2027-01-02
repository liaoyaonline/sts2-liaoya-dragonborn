using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>焚焰壁垒：技能牌，1费 稀有（可调整）；获得等同于所有敌人灼烧层数之和2（3）倍的格挡。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_FLAME_BULWARK")]
public sealed class DragonbornFlameBulwark : DragonCard
{
    public override string ArtFile => "scales";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "barricade";
    public override bool GainsBlock => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("Multiplier", 2m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn });
    public DragonbornFlameBulwark() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        int totalBurn = 0;
        var state = me.CombatState;
        if (state != null)
        {
            foreach (var enemy in state.HittableEnemies.ToList())
            {
                if (enemy == null || !enemy.IsAlive) continue;
                totalBurn += DragonbornRules.GetBurn(enemy);
            }
        }
        int block = totalBurn * base.DynamicVars["Multiplier"].IntValue;
        if (block > 0)
            await CreatureCmd.GainBlock(me, block, ValueProp.Move, cardPlay);
    }

    protected override void OnUpgrade() => base.DynamicVars["Multiplier"].UpgradeValueBy(1m);
}

/// <summary>焚烬回生：能力牌，2费 罕见；获得6（8）点临时生命；每当一个敌人因灼烧死亡时，回复3（5）点生命。[灼烧]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_EMBER_REBIRTH")]
public sealed class DragonbornEmberRebirth : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.Burn;
    public override string PlaceholderArt => "demon_form";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("TempHp", 6m),
        new PowerVar<EmberRebirthPower>(3m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipBurn, TipTempHp });
    public DragonbornEmberRebirth() : base(2, CardType.Power, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
        await PowerCmd.Apply<EmberRebirthPower>(choiceContext, base.Owner.Creature, base.DynamicVars["EmberRebirthPower"].IntValue, base.Owner.Creature, this);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["TempHp"].UpgradeValueBy(2m);
        base.DynamicVars["EmberRebirthPower"].UpgradeValueBy(2m);
    }
}

/// <summary>龙焰洗礼：技能牌，2费 稀有；解除自身所有负面效果，获得3（5）点龙裔能量与6（8）点临时生命。[龙焰][蓄能]</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_DRAGONFLAME_BAPTISM")]
public sealed class DragonbornDragonflameBaptism : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonFlame | DragonLabel.Charge;
    public override string PlaceholderArt => "dark_embrace";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new PowerVar<DragonEnergyPower>(3m),
        new DynamicVar("TempHp", 6m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipEnergy, TipTempHp });
    public DragonbornDragonflameBaptism() : base(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        foreach (var power in me.Powers.ToList())
        {
            if (power == null) continue;
            if (power.TypeForCurrentAmount != PowerType.Debuff) continue;
            await PowerCmd.Remove(power);
        }
        await AddDragonEnergyAsync(base.DynamicVars["DragonEnergyPower"].IntValue);
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
    }

    protected override void OnUpgrade()
    {
        base.DynamicVars["DragonEnergyPower"].UpgradeValueBy(2m);
        base.DynamicVars["TempHp"].UpgradeValueBy(2m);
    }
}

/// <summary>焚鳞净火（原龙鳞保养）：技能牌，1（0）费 普通；随机烧掉抽牌堆中的1张状态牌或诅咒牌，获得3点临时血量，抽1张牌。</summary>
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_SCALE_MAINTENANCE")]
public sealed class DragonbornScaleMaintenance : DragonCard
{
    public override string ArtFile => "scales";
    public override string PlaceholderArt => "armaments";
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
    {
        new DynamicVar("TempHp", 3m)
    };
    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(new IHoverTip[] { TipTempHp });
    public DragonbornScaleMaintenance() : base(1, CardType.Skill, CardRarity.Common, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        var pile = PileType.Draw.GetPile(base.Owner);
        if (pile != null)
        {
            var candidates = pile.Cards
                .Where(c => c != null && (c.Type == CardType.Status || c.Type == CardType.Curse))
                .ToList();
            if (candidates.Count > 0)
            {
                var pick = candidates[DragonbornTreasure.RandomIndex(candidates.Count, base.Owner)];
                try
                {
                    if (pick.Pile != null && pick.Pile.Type == PileType.Draw)
                        await CardCmd.Exhaust(choiceContext, pick);
                }
                catch (Exception e)
                {
                    ModEntry.Logger.Warn("scale maintenance failed to exhaust " + pick.Id.Entry + ": " + e.Message);
                }
            }
        }
        await GainTempHpAsync(base.DynamicVars["TempHp"].IntValue);
        await CardPileCmd.Draw(choiceContext, 1, base.Owner);
    }

    protected override void OnUpgrade() => base.EnergyCost.UpgradeBy(-1);
}

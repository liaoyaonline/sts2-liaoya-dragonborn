using System;
using BaseLib.Abstracts;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Pools;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>财宝卡的怪物主题效果类别；逐怪分配见 MonsterTreasureCards.cs。</summary>
public enum TreasureTheme
{
    FANG, CORRODE, SWARM, PLUNDER, RITE, CARAPACE, WINGS, SHADE,
    DETONATE, CRYSTAL, THORNS, REGALIA, SIEGE, VITAL, HOURGLASS, HEX
}

/// <summary>
/// 龙裔财宝卡基类：每个怪物一张，存放于龙裔宝库（不进卡组），战斗中才能从宝库抽取/随机获得。
/// 财宝卡均具有保留与消耗词缀；效果、卡名与卡面均与掉落它的怪物绑定。
/// </summary>
public abstract partial class MonsterTreasureCard : CustomCardModel
{
    protected MonsterTreasureCard()
        : base(0, CardType.Skill, CardRarity.Common, TargetType.Self, false, false)
    {
    }

    protected MonsterTreasureCard(TreasureTheme theme)
        : base(0, TypeFor(theme), CardRarity.Common, TargetFor(theme), false, false)
    {
    }

    private TreasureCardDesign Design => TreasureDesign.For(MonsterEntry);

    public override CardType Type => Design.IsRedesign ? Design.Type : TypeFor(Theme);
    public override TargetType TargetType => Design.IsRedesign ? Design.Target : TargetFor(Theme);
    public override CardRarity Rarity => Design.Rarity;
    protected override int CanonicalEnergyCost => Design.Cost;

    /// <summary>对应怪物条目（大写），如 AXE_RUBY_RAIDER。</summary>
    public abstract string MonsterEntry { get; }

    /// <summary>该怪物财宝卡的主题效果类别。</summary>
    public abstract TreasureTheme Theme { get; }

    /// <summary>0=普通，1=精英，2=首领；只影响财宝卡稀有度，不参与数值加成。</summary>
    protected virtual int Tier => 0;

    public string ArtFile => ThemeArt(Theme);

    public override CardPoolModel Pool => ModelDb.CardPool<DragonbornCardPool>();
    public override CardPoolModel VisualCardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/anger.tres");
    public override string BetaPortraitPath => PortraitPath;

    public override bool GainsBlock => Design.IsRedesign ? Design.GainsBlock : HasBlock(Theme);

    public override IEnumerable<CardKeyword> CanonicalKeywords => MonsterEntry switch
    {
        // 「利齿之眼」·幻觉：去掉保留，改为虚无（消耗仍保留，用于下回合从消耗堆回手）
        "EYE_WITH_TEETH" => new[] { CardKeyword.Exhaust, CardKeyword.Ethereal },
        // 「双尾鼠」·双尾后援：去掉保留，改为虚无；不再有回手效果
        "TWO_TAILED_RAT" => new[] { CardKeyword.Exhaust, CardKeyword.Ethereal },
        // 「寄生惧魔」·幻躯承伤：去掉保留，为虚无 + 消耗（下回合从消耗堆回手）
        "PARAFRIGHT" => new[] { CardKeyword.Exhaust, CardKeyword.Ethereal },
        _ => Type == CardType.Power
            ? new[] { CardKeyword.Retain }
            : new[] { CardKeyword.Retain, CardKeyword.Exhaust }
    };

    protected static IHoverTip TipBurn => new HoverTip(new LocString("card_keywords", "DRAGON_BURN.title"), new LocString("card_keywords", "DRAGON_BURN.description"));
    protected static IHoverTip TipEnergy => new HoverTip(new LocString("card_keywords", "DRAGON_ENERGY.title"), new LocString("card_keywords", "DRAGON_ENERGY.description"));

    /// <summary>宝库能力（龙之宝库等）提供的数值加成。</summary>
    protected int Bonus => base.Owner?.Creature is Creature c ? DragonbornRules.GetTreasureBonus(c) : 0;

    /// <summary>该财宝卡的升级由效果代码自行处理（升级不减费，数值在 PlayRedesignedAsync 里按 IsUpgraded 取）。</summary>
    protected bool SelfUpgraded => Design.IsRedesign && TreasureDesign.HasSelfUpgrade(MonsterEntry);

    /// <summary>0 费重设计财宝卡的升级强化值（+1）；有费用的牌升级改为费用 -1。</summary>
    protected int UpgradeEffectBonus =>
        IsUpgraded && !SelfUpgraded && Design.Cost <= 0 ? TreasureFlowConfig.TreasureCardUpgradeBonus : 0;

    protected bool TryGetMe(out Creature me)
    {
        me = base.Owner?.Creature;
        return me != null && me.IsAlive;
    }

    private static CardType TypeFor(TreasureTheme theme) => theme switch
    {
        TreasureTheme.FANG => CardType.Attack,
        TreasureTheme.SWARM => CardType.Attack,
        TreasureTheme.PLUNDER => CardType.Attack,
        TreasureTheme.DETONATE => CardType.Attack,
        TreasureTheme.SIEGE => CardType.Attack,
        _ => CardType.Skill
    };

    private static TargetType TargetFor(TreasureTheme theme) => theme switch
    {
        TreasureTheme.FANG => TargetType.AnyEnemy,
        TreasureTheme.CORRODE => TargetType.AnyEnemy,
        TreasureTheme.PLUNDER => TargetType.AnyEnemy,
        TreasureTheme.HEX => TargetType.AnyEnemy,
        TreasureTheme.SWARM => TargetType.AllEnemies,
        TreasureTheme.DETONATE => TargetType.AllEnemies,
        TreasureTheme.SIEGE => TargetType.AllEnemies,
        _ => TargetType.Self
    };

    private static bool HasBlock(TreasureTheme theme) => theme is TreasureTheme.CARAPACE or TreasureTheme.WINGS
        or TreasureTheme.THORNS or TreasureTheme.REGALIA or TreasureTheme.SIEGE or TreasureTheme.VITAL;

    private static bool UsesBurn(TreasureTheme theme) => theme is not (TreasureTheme.PLUNDER or TreasureTheme.CARAPACE
        or TreasureTheme.CRYSTAL or TreasureTheme.VITAL or TreasureTheme.HOURGLASS);

    private static bool UsesEnergy(TreasureTheme theme) => theme is TreasureTheme.PLUNDER or TreasureTheme.RITE
        or TreasureTheme.CRYSTAL or TreasureTheme.REGALIA or TreasureTheme.HOURGLASS;

    private static string ThemeArt(TreasureTheme theme) => theme switch
    {
        TreasureTheme.FANG => "claw",
        TreasureTheme.CORRODE => "breath",
        TreasureTheme.SWARM => "roar",
        TreasureTheme.PLUNDER => "throne",
        TreasureTheme.RITE => "pact",
        TreasureTheme.CARAPACE => "scales",
        TreasureTheme.WINGS => "wings",
        TreasureTheme.SHADE => "vassal",
        TreasureTheme.DETONATE => "fire",
        TreasureTheme.CRYSTAL => "energy",
        TreasureTheme.THORNS => "scales",
        TreasureTheme.REGALIA => "throne",
        TreasureTheme.SIEGE => "energy",
        TreasureTheme.VITAL => "wings",
        TreasureTheme.HOURGLASS => "pact",
        TreasureTheme.HEX => "vassal",
        _ => "claw"
    };

    protected override IEnumerable<DynamicVar> CanonicalVars => Design.IsRedesign ? Array.Empty<DynamicVar>() : Theme switch
    {
        TreasureTheme.FANG => new DynamicVar[]
        {
            new DamageVar(6m, ValueProp.Move),
            new PowerVar<DragonBurnPower>(1m)
        },
        TreasureTheme.CORRODE => new DynamicVar[]
        {
            new PowerVar<DragonBurnPower>(3m),
            new PowerVar<WeakPower>(1m)
        },
        TreasureTheme.SWARM => new DynamicVar[]
        {
            new DamageVar(4m, ValueProp.Move),
            new PowerVar<DragonBurnPower>(1m)
        },
        TreasureTheme.PLUNDER => new DynamicVar[]
        {
            new DamageVar(7m, ValueProp.Move),
            new PowerVar<DragonEnergyPower>(1m)
        },
        TreasureTheme.RITE => new DynamicVar[]
        {
            new PowerVar<DragonEnergyPower>(1m),
            new PowerVar<DragonBurnPower>(2m)
        },
        TreasureTheme.CARAPACE => new DynamicVar[]
        {
            new BlockVar(7m, ValueProp.Move),
            new CardsVar(1)
        },
        TreasureTheme.WINGS => new DynamicVar[]
        {
            new BlockVar(3m, ValueProp.Move),
            new PowerVar<WeakPower>(1m),
            new CardsVar(1)
        },
        TreasureTheme.SHADE => new DynamicVar[]
        {
            new PowerVar<VulnerablePower>(1m),
            new PowerVar<DragonBurnPower>(2m)
        },
        TreasureTheme.DETONATE => new DynamicVar[]
        {
            new DamageVar(8m, ValueProp.Move),
            new PowerVar<DragonBurnPower>(3m)
        },
        TreasureTheme.CRYSTAL => new DynamicVar[]
        {
            new PowerVar<DragonEnergyPower>(1m),
            new CardsVar(2)
        },
        TreasureTheme.THORNS => new DynamicVar[]
        {
            new BlockVar(6m, ValueProp.Move),
            new PowerVar<DragonBurnPower>(2m)
        },
        TreasureTheme.REGALIA => new DynamicVar[]
        {
            new BlockVar(6m, ValueProp.Move),
            new PowerVar<DragonBurnPower>(2m),
            new PowerVar<WeakPower>(1m),
            new PowerVar<DragonEnergyPower>(1m)
        },
        TreasureTheme.SIEGE => new DynamicVar[]
        {
            new DamageVar(4m, ValueProp.Move),
            new BlockVar(4m, ValueProp.Move)
        },
        TreasureTheme.VITAL => new DynamicVar[]
        {
            new BlockVar(5m, ValueProp.Move),
            new CardsVar(1)
        },
        TreasureTheme.HOURGLASS => new DynamicVar[]
        {
            new PowerVar<DragonEnergyPower>(2m),
            new CardsVar(1)
        },
        TreasureTheme.HEX => new DynamicVar[]
        {
            new PowerVar<DragonBurnPower>(5m),
            new PowerVar<WeakPower>(2m),
            new PowerVar<VulnerablePower>(2m)
        },
        _ => new DynamicVar[] { new DamageVar(4m, ValueProp.Move) }
    };

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            var tips = new List<IHoverTip>();
            if (Design.IsRedesign)
            {
                if (Design.UsesBurn) tips.Add(TipBurn);
                if (Design.UsesEnergy) tips.Add(TipEnergy);
            }
            else
            {
                if (UsesBurn(Theme)) tips.Add(TipBurn);
                if (UsesEnergy(Theme)) tips.Add(TipEnergy);
            }
            // 衍生卡预览（悬停时展示会生成的衍生牌，同原版「精准」展示小刀）
            try
            {
                switch (MonsterEntry)
                {
                    case "ENTOMANCER":
                        tips.Add(HoverTipFactory.FromCard<TreasureHiveSting>(IsUpgraded));
                        break;
                    case "AEONGLASS":
                        tips.Add(HoverTipFactory.FromCard<TreasureRebirthCard>());
                        break;
                    case "CEREMONIAL_BEAST":
                        tips.Add(HoverTipFactory.FromCard<TreasureCeremonialCharge>());
                        break;
                    case "SOUL_FYSH":
                        tips.Add(HoverTipFactory.FromCard<TreasureSoulCall>());
                        break;
                    case "PHROG_PARASITE":
                        tips.Add(HoverTipFactory.FromCard<TreasureWriggler>());
                        break;
                    case "FOGMOG":
                        tips.Add(HoverTipFactory.FromCard<TreasureEyeWithTeeth>());
                        break;
                    case "THE_OBSCURA":
                        tips.Add(HoverTipFactory.FromCard<TreasureParafright>(IsUpgraded));
                        break;
                    case "OVICOPTER":
                        tips.Add(HoverTipFactory.FromCard<TreasureOvicopter>());
                        break;
                }
            }
            catch (Exception e)
            {
                ModEntry.Logger.Warn("treasure derived card tip failed (" + MonsterEntry + "): " + e.Message);
            }
            return DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), tips);
        }
    }

    private int V(string key) => base.DynamicVars[key].IntValue;

    /// <summary>
    /// 财宝卡升级：
    /// - 有费用的牌：费用 -1；
    /// - 0 费重设计牌：效果数值通过 UpgradeEffectBonus +1；
    /// - 0 费旧主题牌：动态数值 +1。
    /// </summary>
    protected override void OnUpgrade()
    {
        if (SelfUpgraded) return;
        if (Design.Cost > 0)
        {
            base.EnergyCost.UpgradeBy(-1);
            return;
        }
        if (Design.IsRedesign) return;
        int bonus = TreasureFlowConfig.TreasureCardUpgradeBonus;
        if (bonus <= 0) return;
        foreach (var key in base.DynamicVars.Keys.ToList())
            base.DynamicVars[key].UpgradeValueBy(bonus);
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!TryGetMe(out var me)) return;
        if (Design.IsRedesign)
        {
            await PlayRedesignedAsync(choiceContext, cardPlay, MonsterEntry);
            return;
        }
        int bonus = Bonus;
        var state = base.CombatState;

        switch (Theme)
        {
            case TreasureTheme.FANG:
            {
                if (cardPlay.Target == null) return;
                bool isArm = MonsterEntry == "THE_ARM";
                int armUpgrade = IsUpgraded ? TreasureFlowConfig.TreasureCardUpgradeBonus : 0;
                int fangDamage = isArm ? 9 + armUpgrade : base.DynamicVars.Damage.IntValue;
                int fangBurn = isArm ? 3 + armUpgrade : V("DragonBurnPower");
                await DamageCmd.Attack(fangDamage + bonus).FromCard(this, cardPlay)
                    .Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
                if (cardPlay.Target.IsAlive)
                {
                    await ApplyDragonStageBurnAsync(cardPlay.Target);
                    await DragonbornRules.ApplyBurnAsync(cardPlay.Target, fangBurn + bonus, me, fromTaggedCard: false, this);
                }
                break;
            }
            case TreasureTheme.CORRODE:
            {
                if (cardPlay.Target == null) return;
                await DragonbornRules.ApplyBurnAsync(cardPlay.Target, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                if (cardPlay.Target.IsAlive)
                    await PowerCmd.Apply<WeakPower>(choiceContext, cardPlay.Target, V("WeakPower"), me, this);
                break;
            }
            case TreasureTheme.SWARM:
            {
                if (state == null) return;
                var hitTargets = state.HittableEnemies.Where(e => e.IsAlive).ToList();
                await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue + bonus).FromCard(this, cardPlay)
                    .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
                foreach (var hit in hitTargets)
                    await ApplyDragonStageBurnAsync(hit);
                foreach (var e in state.HittableEnemies.ToList())
                    if (e.IsAlive)
                        await DragonbornRules.ApplyBurnAsync(e, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                break;
            }
            case TreasureTheme.PLUNDER:
            {
                if (cardPlay.Target == null) return;
                await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue + bonus).FromCard(this, cardPlay)
                    .Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
                await ApplyDragonStageBurnAsync(cardPlay.Target);
                await DragonbornRules.GainEnergyAsync(me, V("DragonEnergyPower") + bonus, me, this);
                break;
            }
            case TreasureTheme.RITE:
            {
                if (state == null) return;
                await DragonbornRules.GainEnergyAsync(me, V("DragonEnergyPower") + bonus, me, this);
                foreach (var e in state.HittableEnemies.ToList())
                    if (e.IsAlive)
                        await DragonbornRules.ApplyBurnAsync(e, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                break;
            }
            case TreasureTheme.CARAPACE:
            {
                await CreatureCmd.GainBlock(me, base.DynamicVars.Block.BaseValue + bonus, ValueProp.Move, cardPlay);
                await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner!);
                break;
            }
            case TreasureTheme.WINGS:
            {
                if (state == null) return;
                await CreatureCmd.GainBlock(me, base.DynamicVars.Block.BaseValue + bonus, ValueProp.Move, cardPlay);
                var enemies = state.HittableEnemies.Where(e => e.IsAlive).ToList();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<WeakPower>(choiceContext, enemies, V("WeakPower"), me, this);
                await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner!);
                break;
            }
            case TreasureTheme.SHADE:
            {
                if (state == null) return;
                var enemies = state.HittableEnemies.ToList();
                foreach (var e in enemies)
                    if (e.IsAlive)
                        await DragonbornRules.ApplyBurnAsync(e, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                var alive = enemies.Where(e => e.IsAlive).ToList();
                if (alive.Count > 0)
                    await PowerCmd.Apply<VulnerablePower>(choiceContext, alive, V("VulnerablePower"), me, this);
                break;
            }
            case TreasureTheme.DETONATE:
            {
                if (state == null) return;
                var hitTargets = state.HittableEnemies.Where(e => e.IsAlive).ToList();
                await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue + bonus).FromCard(this, cardPlay)
                    .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
                foreach (var hit in hitTargets)
                    await ApplyDragonStageBurnAsync(hit);
                foreach (var e in state.HittableEnemies.ToList())
                    if (e.IsAlive)
                        await DragonbornRules.ApplyBurnAsync(e, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                break;
            }
            case TreasureTheme.CRYSTAL:
            {
                await DragonbornRules.GainEnergyAsync(me, V("DragonEnergyPower") + bonus, me, this);
                await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner!);
                break;
            }
            case TreasureTheme.THORNS:
            {
                if (state == null) return;
                await CreatureCmd.GainBlock(me, base.DynamicVars.Block.BaseValue + bonus, ValueProp.Move, cardPlay);
                foreach (var e in state.HittableEnemies.ToList())
                    if (e.IsAlive)
                        await DragonbornRules.ApplyBurnAsync(e, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                break;
            }
            case TreasureTheme.REGALIA:
            {
                if (state == null) return;
                await CreatureCmd.GainBlock(me, base.DynamicVars.Block.BaseValue + bonus, ValueProp.Move, cardPlay);
                bool isPaels = MonsterEntry == "PAELS_LEGION";
                int regaliaBurn = isPaels ? 3 : V("DragonBurnPower");
                int regaliaWeak = isPaels ? 2 : V("WeakPower");
                var enemies = state.HittableEnemies.ToList();
                foreach (var e in enemies)
                    if (e.IsAlive)
                        await DragonbornRules.ApplyBurnAsync(e, regaliaBurn + bonus, me, fromTaggedCard: false, this);
                var alive = enemies.Where(e => e.IsAlive).ToList();
                if (alive.Count > 0)
                    await PowerCmd.Apply<WeakPower>(choiceContext, alive, regaliaWeak, me, this);
                if (!isPaels)
                    await DragonbornRules.GainEnergyAsync(me, V("DragonEnergyPower") + bonus, me, this);
                break;
            }
            case TreasureTheme.SIEGE:
            {
                if (state == null) return;
                var hitTargets = state.HittableEnemies.Where(e => e.IsAlive).ToList();
                await DamageCmd.Attack(base.DynamicVars.Damage.BaseValue + bonus).FromCard(this, cardPlay)
                    .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
                foreach (var hit in hitTargets)
                    await ApplyDragonStageBurnAsync(hit);
                await CreatureCmd.GainBlock(me, base.DynamicVars.Block.BaseValue + bonus, ValueProp.Move, cardPlay);
                break;
            }
            case TreasureTheme.VITAL:
            {
                await CreatureCmd.GainBlock(me, base.DynamicVars.Block.BaseValue + bonus, ValueProp.Move, cardPlay);
                await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner!);
                break;
            }
            case TreasureTheme.HOURGLASS:
            {
                await DragonbornRules.GainEnergyAsync(me, V("DragonEnergyPower") + bonus, me, this);
                await CardPileCmd.Draw(choiceContext, base.DynamicVars.Cards.IntValue, base.Owner!);
                break;
            }
            case TreasureTheme.HEX:
            {
                if (cardPlay.Target == null) return;
                var target = cardPlay.Target;
                await DragonbornRules.ApplyBurnAsync(target, V("DragonBurnPower") + bonus, me, fromTaggedCard: false, this);
                if (target.IsAlive)
                {
                    await PowerCmd.Apply<WeakPower>(choiceContext, target, V("WeakPower"), me, this);
                    await PowerCmd.Apply<VulnerablePower>(choiceContext, target, V("VulnerablePower"), me, this);
                }
                break;
            }
        }
    }
}

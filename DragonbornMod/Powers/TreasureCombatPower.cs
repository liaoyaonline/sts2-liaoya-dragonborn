using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

public enum TreasureRule
{
    AeonTide,
    BowlbugNectar,
    CalcifiedRitual,
    CubexCadence,
    DampRite,
    DevotedRitual,
    EntomancerHive,
    FabricatorFlow,
    KinPriestPrayer,
    LagavulinBulwark,
    LivingFogMiasma,
    MagiShield,
    MechaKnightForge,
    MysteriousOath,
    ParafrightIllusion,
    QueenMajesty,
    SpinyToadThorns,
    TestSubjectRevive,
    TheObscuraStep,
    ToughEggHatch,
    WaterfallSteam,
    AxebotReboot,
    BygoneEffigy,
    ExoskeletonSave,
    FlailTempo
}

public enum TreasureLethalSave
{
    None,
    Axebot,
    Exoskeleton,
    TestSubject
}

/// <summary>财宝卡共用的战斗状态：记录本回合事件、跨牌延迟效果与持续规则。</summary>
[BaseLib.Utils.Attributes.CustomID("TREASURE_COMBAT_POWER")]
public sealed class TreasureCombatPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "dark_embrace";
    public override bool ShouldPlayVfx => false;
    public override int DisplayAmount => 0;
    protected override bool IsVisibleInternal => false;

    private Dictionary<TreasureRule, int> _ruleStacks = new();
    private Dictionary<TreasureRule, int> _ruleBonus = new();

    /// <summary>
    /// AbstractModel.MutableClone() 用 MemberwiseClone()，引用类型字段会被战斗内副本与图鉴本体共享。
    /// 这里为每个克隆实例复制规则字典，避免财宝规则层数跨战斗 / 跨存档会话累积。
    /// </summary>
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _ruleStacks = new Dictionary<TreasureRule, int>(_ruleStacks);
        _ruleBonus = new Dictionary<TreasureRule, int>(_ruleBonus);
    }

    // 本回合计数与标记
    public int CardsPlayedThisTurn { get; private set; }
    public int AttacksPlayedThisTurn { get; private set; }
    public int SkillsPlayedThisTurn { get; private set; }
    public int PowersPlayedThisTurn { get; private set; }
    public bool BlockGainedThisTurn { get; private set; }
    public bool DamagedThisTurn { get; private set; }
    public bool EnergyGainedThisTurn { get; private set; }
    public bool DrewCardThisTurn { get; private set; }
    public bool EnemyDiedThisTurn { get; private set; }
    public bool BurnAppliedThisTurn { get; private set; }

    /// <summary>本场战斗中是否打出过「火箭·火箭爪击」/「碾碎爪·碾碎适应」（二者互相触发）。</summary>
    public bool UsedRocketThisCombat { get; set; }

    public bool UsedCrusherThisCombat { get; set; }
    private int _burnLayersAppliedThisTurn;

    // 跨牌延迟效果
    private int _nextAttackBonus;
    private CardModel? _nextAttackSource;
    private int _nextPowerDiscount;
    private int _nextBurnBonus;
    private int _pendingDamageReduction;
    private int _skillBlockCharges;
    private int _skillBlockBonus;
    private CardModel? _skillBlockSource;
    private CardModel? _pendingNextCardSource;
    private bool _pendingNextCardAttackEnergy;
    private bool _pendingNextCardSkillDraw;
    private int _pendingNextCardEnergy;
    private int _pendingNextCardDraw;

    // 每回合触发限制
    private bool _aeonEnergyTriggered;
    private bool _cubexDrawn;
    private bool _dampTriggered;
    private bool _devotedBurnTriggered;
    private bool _fabricatorTriggered;
    private bool _kinPriestTriggered;
    private bool _lagavulinTriggered;
    private bool _mechaKnightTriggered;
    private bool _obscuraAttackTriggered;
    private bool _obscuraBlockAwarded;
    private bool _parafrightTriggered;
    private int _parafrightPendingDraw;
    private bool _queenDebuffTriggered;
    private int _nectarTriggers;
    private int _entomancerTriggers;
    private int _mechaKnightBlockTriggers;
    private int _mechaKnightBlockGained;
    private int _spinyToadTriggers;
    private CardModel? _mysteriousOathSource;
    private int _mysteriousOathExtraStrength;

    // 持续状态
    private bool _inPlayerTurnEnd;
    private bool _bygoneActive;
    private TreasureLethalSave _pendingLethalSave;
    private CardModel? _pendingLethalSource;
    private int _bonusDrawNextTurn;
    private CardModel? _genericAttackCard;
    private int _genericAttackBonus;
    private bool _genericAttackBonusApplied;

    public static Task EnsureAsync(PlayerChoiceContext ctx, Creature owner, CardModel? card = null)
    {
        if (owner == null || !owner.IsAlive || owner.HasPower<TreasureCombatPower>()) return Task.CompletedTask;
        return PowerCmd.Apply<TreasureCombatPower>(ctx, owner, 1, owner, card, silent: true);
    }

    public static TreasureCombatPower? Find(Creature? owner)
    {
        return owner == null ? null : owner.GetPower<TreasureCombatPower>();
    }

    public bool HasRule(TreasureRule rule) => _ruleStacks.TryGetValue(rule, out int v) && v > 0;

    public int RuleStacks(TreasureRule rule) => _ruleStacks.TryGetValue(rule, out int v) ? v : 0;

    public int RuleBonus(TreasureRule rule) => _ruleBonus.TryGetValue(rule, out int v) ? v : 0;

    public int RuleValue(TreasureRule rule, int basePerStack)
        => basePerStack * RuleStacks(rule) + RuleBonus(rule);

    public void AddRule(TreasureRule rule, int stacks, int bonus)
    {
        if (stacks <= 0) stacks = 1;
        _ruleStacks[rule] = RuleStacks(rule) + stacks;
        _ruleBonus[rule] = RuleBonus(rule) + bonus;
    }

    public void RemoveRule(TreasureRule rule)
    {
        _ruleStacks.Remove(rule);
        _ruleBonus.Remove(rule);
    }

    public void ConsumeRuleStack(TreasureRule rule)
    {
        if (!_ruleStacks.TryGetValue(rule, out int v)) return;
        if (v <= 1) RemoveRule(rule);
        else _ruleStacks[rule] = v - 1;
    }

    public void GrantNextAttackBonus(int amount, CardModel source)
    {
        if (amount <= 0) return;
        _nextAttackBonus += amount;
        _nextAttackSource = source;
    }

    public int ConsumeNextAttackBonus()
    {
        int result = _nextAttackBonus;
        _nextAttackBonus = 0;
        _nextAttackSource = null;
        if (HasRule(TreasureRule.TheObscuraStep) && !_obscuraAttackTriggered)
        {
            _obscuraAttackTriggered = true;
            result += RuleValue(TreasureRule.TheObscuraStep, 3);
        }
        return result;
    }

    public void GrantNextPowerDiscount(int amount)
    {
        if (amount > 0) _nextPowerDiscount += amount;
    }

    public void GrantNextBurnBonus(int amount)
    {
        if (amount > 0) _nextBurnBonus += amount;
    }

    public int ConsumeNextBurnBonus()
    {
        int result = _nextBurnBonus;
        _nextBurnBonus = 0;
        return result;
    }

    public void GrantSkillBlockCharges(int charges, int bonusPerTrigger, CardModel source)
    {
        if (charges <= 0) return;
        _skillBlockCharges += charges;
        _skillBlockBonus += bonusPerTrigger;
        _skillBlockSource = source;
    }

    public void GrantNextCardConversion(CardModel source, int energyAmount, int drawAmount)
    {
        _pendingNextCardSource = source;
        _pendingNextCardAttackEnergy = energyAmount > 0;
        _pendingNextCardSkillDraw = drawAmount > 0;
        _pendingNextCardEnergy = energyAmount;
        _pendingNextCardDraw = drawAmount;
    }

    public void GrantDamageReduction(int amount)
    {
        if (amount > 0) _pendingDamageReduction += amount;
    }

    public void GrantNextTurnDraw(int amount)
    {
        if (amount > 0) _bonusDrawNextTurn += amount;
    }

    public void GrantMysteriousOath(CardModel source)
    {
        AddRule(TreasureRule.MysteriousOath, 1, 0);
        _mysteriousOathSource = source;
    }

    public void GrantBygoneEffigy()
    {
        AddRule(TreasureRule.BygoneEffigy, 1, 0);
        _bygoneActive = true;
    }

    public void GrantLethalSave(TreasureLethalSave kind, int charges, int bonus, CardModel source)
    {
        if (charges <= 0) return;
        TreasureRule rule = kind switch
        {
            TreasureLethalSave.Axebot => TreasureRule.AxebotReboot,
            TreasureLethalSave.Exoskeleton => TreasureRule.ExoskeletonSave,
            TreasureLethalSave.TestSubject => TreasureRule.TestSubjectRevive,
            _ => TreasureRule.ExoskeletonSave
        };
        AddRule(rule, charges, bonus);
        _pendingLethalSource = source;
    }

    public async Task GrantAeonTideAsync(int bonus)
    {
        AddRule(TreasureRule.AeonTide, 1, bonus);
    }

    public void TryBoostEnergyGain(ref int amount)
    {
        if (amount <= 0 || !HasRule(TreasureRule.AeonTide) || _aeonEnergyTriggered) return;
        _aeonEnergyTriggered = true;
        amount += RuleValue(TreasureRule.AeonTide, 1);
    }

    public void NotifyEnergyGained(int amount)
    {
        if (amount > 0) EnergyGainedThisTurn = true;
    }

    public async Task HandleBurnAppliedAsync(Creature target, int layers, CardModel? card)
    {
        if (target == null || layers <= 0 || target == Owner || !target.IsAlive) return;
        BurnAppliedThisTurn = true;
        _burnLayersAppliedThisTurn += layers;
        var ctx = DragonbornRules.Ctx();

        if (HasRule(TreasureRule.MechaKnightForge))
        {
            int limit = 4;
            if (_mechaKnightBlockTriggers < limit)
            {
                _mechaKnightBlockTriggers++;
                int stacks = RuleStacks(TreasureRule.MechaKnightForge);
                int baseTotal = Math.Min(_mechaKnightBlockTriggers * stacks, 4 * stacks);
                int targetTotal = baseTotal + RuleBonus(TreasureRule.MechaKnightForge);
                int gain = Math.Max(0, targetTotal - _mechaKnightBlockGained);
                if (gain > 0)
                {
                    _mechaKnightBlockGained += gain;
                    await CreatureCmd.GainBlock(Owner, gain, ValueProp.Unpowered, null);
                }
            }
        }

        if (HasRule(TreasureRule.DevotedRitual) && !_devotedBurnTriggered && _burnLayersAppliedThisTurn >= 4)
        {
            _devotedBurnTriggered = true;
            int strength = Math.Max(1, RuleStacks(TreasureRule.DevotedRitual));
            await PowerCmd.Apply<StrengthPower>(ctx, Owner, strength, Owner, card);
        }
    }

    public async Task HandleBurnTickAsync(Creature target)
    {
        if (target == null || !target.IsAlive || target == Owner || !_inPlayerTurnEnd) return;
        var ctx = DragonbornRules.Ctx();

        if (HasRule(TreasureRule.BowlbugNectar) && target.IsAlive && _nectarTriggers < 2)
        {
            _nectarTriggers++;
            int block = RuleValue(TreasureRule.BowlbugNectar, 1);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
        }

        if (HasRule(TreasureRule.EntomancerHive) && target.IsAlive && DragonbornRules.GetBurn(target) > 0 && _entomancerTriggers < 3)
        {
            _entomancerTriggers++;
            int block = RuleValue(TreasureRule.EntomancerHive, 1);
            ModEntry.Logger.Info($"hive pheromones block +{block} (stacks={RuleStacks(TreasureRule.EntomancerHive)}, bonus={RuleBonus(TreasureRule.EntomancerHive)}, trigger={_entomancerTriggers}/3, enemy={target.Name})");
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
        }
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (cardPlay.Player == null || Owner.Player == null || cardPlay.Player != Owner.Player) return Task.CompletedTask;
        var card = cardPlay.Card;
        if (card == null || card.Type != CardType.Attack) return Task.CompletedTask;
        bool handledByCard = card is MonsterTreasureCard treasure
            && TreasureDesign.For(treasure.MonsterEntry).IsRedesign;
        if (handledByCard) return Task.CompletedTask;

        _genericAttackCard = card;
        _genericAttackBonus = _nextAttackBonus;
        _genericAttackBonusApplied = false;
        _nextAttackBonus = 0;
        _nextAttackSource = null;
        if (HasRule(TreasureRule.TheObscuraStep) && !_obscuraAttackTriggered)
        {
            _obscuraAttackTriggered = true;
            _genericAttackBonus += RuleValue(TreasureRule.TheObscuraStep, 3);
        }
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        decimal additive = 0m;
        if (dealer == Owner && cardSource != null && cardSource == _genericAttackCard && !_genericAttackBonusApplied && _genericAttackBonus > 0)
        {
            _genericAttackBonusApplied = true;
            additive += _genericAttackBonus;
        }
        if (target == Owner && _bygoneActive && props.IsPoweredAttack())
            additive -= Math.Floor(amount * 0.5m);
        return additive;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Player == null || Owner.Player == null || cardPlay.Player != Owner.Player) return;
        var card = cardPlay.Card;
        if (card == null) return;

        CardsPlayedThisTurn++;
        if (card.Type == CardType.Attack) AttacksPlayedThisTurn++;
        else if (card.Type == CardType.Skill) SkillsPlayedThisTurn++;
        else if (card.Type == CardType.Power) PowersPlayedThisTurn++;

        // 下一张牌类型转化（感染棱柱等）
        if (_pendingNextCardSource != null && card != _pendingNextCardSource)
        {
            if (card.Type == CardType.Attack && _pendingNextCardAttackEnergy)
                await DragonbornRules.GainEnergyAsync(Owner, _pendingNextCardEnergy, Owner, card);
            else if (card.Type == CardType.Skill && _pendingNextCardSkillDraw && Owner.Player != null)
                await CardPileCmd.Draw(choiceContext, _pendingNextCardDraw, Owner.Player);
            _pendingNextCardSource = null;
            _pendingNextCardAttackEnergy = false;
            _pendingNextCardSkillDraw = false;
            _pendingNextCardEnergy = 0;
            _pendingNextCardDraw = 0;
        }

        // 一次性的下一张攻击牌加伤：若下一张不是攻击牌则过期
        if (_nextAttackSource != null && card != _nextAttackSource)
        {
            if (card.Type != CardType.Attack)
            {
                _nextAttackBonus = 0;
                _nextAttackSource = null;
            }
            else
            {
                _nextAttackSource = null;
            }
        }

        // 下一张能力牌费用减免：只对下一张能力牌生效
        if (card.Type == CardType.Power && _nextPowerDiscount > 0)
            _nextPowerDiscount = 0;

        if (_genericAttackCard == card)
        {
            _genericAttackCard = null;
            _genericAttackBonus = 0;
            _genericAttackBonusApplied = false;
        }

        // 产卵护巢：之后的前两张技能牌各额外获得格挡
        if (card.Type == CardType.Skill && card != _skillBlockSource && _skillBlockCharges > 0)
        {
            _skillBlockCharges--;
            int block = _skillBlockBonus;
            if (_skillBlockCharges <= 0) _skillBlockBonus = 0;
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Move, cardPlay);
        }

        // 潮湿仪轨：每回合第3张技能牌获得龙裔能量
        if (card.Type == CardType.Skill && SkillsPlayedThisTurn == 3 && HasRule(TreasureRule.DampRite) && !_dampTriggered)
        {
            _dampTriggered = true;
            int energy = RuleValue(TreasureRule.DampRite, 1);
            await DragonbornRules.GainEnergyAsync(Owner, energy, Owner, card);
        }

        // 流水铸造：每回合第3张牌若为技能牌，抽1张牌
        if (CardsPlayedThisTurn == 3 && card.Type == CardType.Skill && HasRule(TreasureRule.FabricatorFlow) && !_fabricatorTriggered)
        {
            _fabricatorTriggered = true;
            if (Owner.Player != null)
                await CardPileCmd.Draw(choiceContext, Math.Max(1, RuleStacks(TreasureRule.FabricatorFlow)), Owner.Player);
        }

        // 胧光幻步：第一张攻击牌结算后获得格挡
        if (card.Type == CardType.Attack && HasRule(TreasureRule.TheObscuraStep) && _obscuraAttackTriggered && !_obscuraBlockAwarded)
        {
            _obscuraBlockAwarded = true;
            int block = RuleValue(TreasureRule.TheObscuraStep, 4);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Move, cardPlay);
        }

        // 暗誓骑士：之后每打出一张能力牌额外+1力量，最多额外2次
        if (card.Type == CardType.Power && HasRule(TreasureRule.MysteriousOath) && card != _mysteriousOathSource && _mysteriousOathExtraStrength < 2 * Math.Max(1, RuleStacks(TreasureRule.MysteriousOath)))
        {
            _mysteriousOathExtraStrength++;
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 1, Owner, card);
        }
    }

    public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
    {
        if (creature != Owner || amount <= 0m) return;
        BlockGainedThisTurn = true;
        var ctx = DragonbornRules.Ctx();

        if (HasRule(TreasureRule.CubexCadence) && !_cubexDrawn && Owner.Player != null)
        {
            _cubexDrawn = true;
            int draw = 1 + RuleBonus(TreasureRule.CubexCadence);
            if (draw > 0) await CardPileCmd.Draw(ctx, draw, Owner.Player);
        }

        if (HasRule(TreasureRule.LagavulinBulwark) && !_lagavulinTriggered)
        {
            _lagavulinTriggered = true;
            int block = RuleValue(TreasureRule.LagavulinBulwark, 2);
            ModEntry.Logger.Info($"bulwark block +{block} (stacks={RuleStacks(TreasureRule.LagavulinBulwark)}, bonus={RuleBonus(TreasureRule.LagavulinBulwark)})");
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
            if (Owner.Player != null)
                await CardPileCmd.Draw(ctx, Math.Max(1, RuleStacks(TreasureRule.LagavulinBulwark)), Owner.Player);
        }
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (card.Owner == Owner.Player) DrewCardThisTurn = true;
        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner)
        {
            if (result.WasTargetKilled && target.IsEnemy)
                EnemyDiedThisTurn = true;
            return;
        }
        if (result.UnblockedDamage > 0) DamagedThisTurn = true;
        if (_pendingDamageReduction > 0) _pendingDamageReduction = 0;

        if (_pendingLethalSave != TreasureLethalSave.None)
        {
            var save = _pendingLethalSave;
            _pendingLethalSave = TreasureLethalSave.None;
            await ResolveLethalSaveAsync(choiceContext, save);
            return;
        }

        if (_parafrightPendingDraw > 0)
        {
            int pendingDraw = _parafrightPendingDraw;
            _parafrightPendingDraw = 0;
            if (Owner.Player != null)
                await CardPileCmd.Draw(choiceContext, pendingDraw, Owner.Player);
        }

        await ResolveSpinyToadAsync(choiceContext, props, dealer);
    }

    private async Task ResolveLethalSaveAsync(PlayerChoiceContext ctx, TreasureLethalSave save)
    {
        int bonus = 0;
        if (save == TreasureLethalSave.Axebot)
        {
            int stacks = Math.Max(1, RuleStacks(TreasureRule.AxebotReboot));
            bonus = RuleBonus(TreasureRule.AxebotReboot);
            ConsumeRuleStack(TreasureRule.AxebotReboot);
            decimal hp = Math.Max(1m, Math.Floor(Owner.MaxHp * 0.15m));
            await CreatureCmd.SetCurrentHp(Owner, hp);
            await CreatureCmd.GainBlock(Owner, 6 * stacks + bonus, ValueProp.Unpowered, null);
            var marker = Owner.GetPower<TreasureAxebotRebootPower>();
            if (marker != null)
            {
                if (stacks <= 1) await PowerCmd.Remove(marker);
                else await PowerCmd.Decrement(marker);
            }
        }
        else if (save == TreasureLethalSave.Exoskeleton)
        {
            int stacks = Math.Max(1, RuleStacks(TreasureRule.ExoskeletonSave));
            ConsumeRuleStack(TreasureRule.ExoskeletonSave);
            await CreatureCmd.SetCurrentHp(Owner, 1m);
            var marker = Owner.GetPower<TreasureExoskeletonSavePower>();
            if (marker != null)
            {
                if (stacks <= 1) await PowerCmd.Remove(marker);
                else await PowerCmd.Decrement(marker);
            }
            if (Owner.Player != null)
                await CardPileCmd.Draw(ctx, stacks, Owner.Player);
        }
        else if (save == TreasureLethalSave.TestSubject)
        {
            bonus = RuleBonus(TreasureRule.TestSubjectRevive);
            int stacks = RuleStacks(TreasureRule.TestSubjectRevive);
            if (stacks >= 2)
            {
                ConsumeRuleStack(TreasureRule.TestSubjectRevive);
                decimal hp = Math.Max(1m, Math.Floor(Owner.MaxHp * 0.30m));
                await CreatureCmd.SetCurrentHp(Owner, hp);
                await PowerCmd.Apply<StrengthPower>(ctx, Owner, 2, Owner, _pendingLethalSource);
                await DragonbornRules.GainEnergyAsync(Owner, 1 + bonus, Owner, _pendingLethalSource);
                var marker = Owner.GetPower<TreasureTestSubjectRevivePower>();
                if (marker != null)
                    await PowerCmd.Decrement(marker);
            }
            else
            {
                RemoveRule(TreasureRule.TestSubjectRevive);
                decimal hp = Math.Max(1m, Math.Floor(Owner.MaxHp * 0.20m));
                await CreatureCmd.SetCurrentHp(Owner, hp);
                if (Owner.HasPower<TreasureTestSubjectRevivePower>())
                    await PowerCmd.Remove<TreasureTestSubjectRevivePower>(Owner);
            }
        }
    }

    private async Task ResolveSpinyToadAsync(PlayerChoiceContext ctx, ValueProp props, Creature? dealer)
    {
        if (!HasRule(TreasureRule.SpinyToadThorns) || dealer == null || !dealer.IsAlive || !props.IsPoweredAttack()) return;
        if (_spinyToadTriggers >= 2) return;
        _spinyToadTriggers++;
        await CreatureCmd.Damage(ctx, dealer, RuleValue(TreasureRule.SpinyToadThorns, 4), ValueProp.Unpowered | ValueProp.SkipHurtAnim, Owner, null, null);
        if (dealer.IsAlive)
            await DragonbornRules.ApplyBurnAsync(dealer, RuleValue(TreasureRule.SpinyToadThorns, 1), Owner, fromTaggedCard: false, null);
    }

    public override async Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || amount <= 0m) return;

        if (_pendingDamageReduction > 0)
        {
            decimal reduce = Math.Min(_pendingDamageReduction, amount);
            _pendingDamageReduction = 0;
            await CreatureCmd.GainBlock(Owner, reduce, ValueProp.Unpowered, null);
        }

        if (HasRule(TreasureRule.ParafrightIllusion) && !_parafrightTriggered && props.IsPoweredAttack())
        {
            _parafrightTriggered = true;
            _parafrightPendingDraw = Math.Max(1, RuleStacks(TreasureRule.ParafrightIllusion));
            decimal reduce = Math.Min((decimal)RuleValue(TreasureRule.ParafrightIllusion, 3), amount);
            await CreatureCmd.GainBlock(Owner, reduce, ValueProp.Unpowered, null);
        }
    }

    public override decimal ModifyDamageCap(Creature? target, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        return decimal.MaxValue;
    }

    // v0.111.1 与 v0.115.x 的 ModifyHpLostBeforeOstyLate 参数列表不同（v0.115 多一个 DamagePreviewTiming），
    // 直接 override 会导致另一个版本编译失败，故不 override；
    // 由 Patches/DragonbornPatches.cs 动态补丁 AbstractModel.ModifyHpLostBeforeOstyLate 后调用本方法。
    public decimal ComputeHpLossBeforeOstyLate(Creature target, decimal amount, ValueProp props, Creature? dealer)
    {
        if (target != Owner || amount <= 0m || amount < Owner.CurrentHp) return amount;
        if (HasRule(TreasureRule.TestSubjectRevive))
        {
            _pendingLethalSave = TreasureLethalSave.TestSubject;
            return 0m;
        }
        if (HasRule(TreasureRule.AxebotReboot))
        {
            _pendingLethalSave = TreasureLethalSave.Axebot;
            return 0m;
        }
        if (HasRule(TreasureRule.ExoskeletonSave))
        {
            _pendingLethalSave = TreasureLethalSave.Exoskeleton;
            return 0m;
        }
        return amount;
    }

    public override bool TryModifyEnergyCostInCombat(CardModel card, decimal originalCost, out decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner != null && Owner.Player != null && card.Owner != Owner.Player) return false;
        if (card.Type != CardType.Power) return false;
        decimal discount = _nextPowerDiscount;
        if (HasRule(TreasureRule.MagiShield) && PowersPlayedThisTurn == 0)
            discount += Math.Max(1, RuleStacks(TreasureRule.MagiShield));
        if (discount <= 0) return false;
        modifiedCost = Math.Max(0m, originalCost - discount);
        return true;
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (applier != Owner || amount <= 0m) return;
        Creature? target = power.Owner;
        if (target == null || target == Owner || !target.IsAlive) return;
        bool weakOrVulnerable = power is WeakPower or VulnerablePower;
        if (!weakOrVulnerable) return;

        if (weakOrVulnerable && HasRule(TreasureRule.KinPriestPrayer) && !_kinPriestTriggered)
        {
            _kinPriestTriggered = true;
            int block = RuleValue(TreasureRule.KinPriestPrayer, 2);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
            if (Owner.Player != null)
                await CardPileCmd.Draw(choiceContext, Math.Max(1, RuleStacks(TreasureRule.KinPriestPrayer)), Owner.Player);
        }

        if (HasRule(TreasureRule.QueenMajesty) && !_queenDebuffTriggered)
        {
            _queenDebuffTriggered = true;
            int energy = RuleValue(TreasureRule.QueenMajesty, 1);
            await DragonbornRules.GainEnergyAsync(Owner, energy, Owner, cardSource);
        }
    }

    public override Task BeforeSideTurnEndEarly(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            _inPlayerTurnEnd = true;
        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner) || !Owner.IsAlive) return;

        if (HasRule(TreasureRule.AeonTide) && EnergyGainedThisTurn)
        {
            int block = RuleValue(TreasureRule.AeonTide, 4);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
        }

        if (HasRule(TreasureRule.CalcifiedRitual) && !BurnAppliedThisTurn)
        {
            await CreatureCmd.GainBlock(Owner, RuleValue(TreasureRule.CalcifiedRitual, 1), ValueProp.Unpowered, null);
        }

        if (HasRule(TreasureRule.LivingFogMiasma) && Owner.CombatState != null)
        {
            var enemies = Owner.CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
            if (enemies.Count > 0)
            {
                int weakAmount = Math.Max(1, RuleStacks(TreasureRule.LivingFogMiasma));
                foreach (var e in enemies)
                    await PowerCmd.Apply<WeakPower>(choiceContext, e, weakAmount, Owner, null);
                if (PowersPlayedThisTurn > 0)
                {
                    var burnTargets = Owner.CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
                    if (burnTargets.Count > 0)
                    {
                        var target = burnTargets[DragonbornTreasure.RandomIndex(burnTargets.Count, Owner.Player)];
                        int burn = RuleValue(TreasureRule.LivingFogMiasma, 2);
                        await DragonbornRules.ApplyBurnAsync(target, burn, Owner, fromTaggedCard: false, null);
                    }
                }
            }
        }

        if (HasRule(TreasureRule.WaterfallSteam) && Owner.CombatState != null)
        {
            var enemies = Owner.CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
            if (enemies.Count > 0)
            {
                if (EnergyGainedThisTurn)
                {
                    int burn = RuleValue(TreasureRule.WaterfallSteam, 3);
                    foreach (var e in enemies.ToList())
                        if (e.IsAlive)
                            await DragonbornRules.ApplyBurnAsync(e, burn, Owner, fromTaggedCard: false, null);
                    await CreatureCmd.GainBlock(Owner, RuleValue(TreasureRule.WaterfallSteam, 4), ValueProp.Unpowered, null);
                }
                else
                {
                    int burn = RuleValue(TreasureRule.WaterfallSteam, 2);
                    foreach (var e in enemies.ToList())
                        if (e.IsAlive)
                            await DragonbornRules.ApplyBurnAsync(e, burn, Owner, fromTaggedCard: false, null);
                }
            }
        }

        if (HasRule(TreasureRule.ToughEggHatch) && !DamagedThisTurn && Owner.Player != null)
        {
            RemoveRule(TreasureRule.ToughEggHatch);
            await CardPileCmd.Draw(choiceContext, 1, Owner.Player);
        }

        if (HasRule(TreasureRule.FlailTempo))
        {
            int amount = RuleStacks(TreasureRule.FlailTempo);
            RemoveRule(TreasureRule.FlailTempo);
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, -amount, Owner, null);
        }
    }

    public override Task AfterSideTurnEndLate(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            _inPlayerTurnEnd = false;
        return Task.CompletedTask;
    }

    public override Task AfterPlayerTurnStartEarly(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return Task.CompletedTask;
        ResetTurnState();
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || !Owner.IsAlive) return;

        if (_bygoneActive || HasRule(TreasureRule.BygoneEffigy))
        {
            int bygoneStacks = Math.Max(1, RuleStacks(TreasureRule.BygoneEffigy));
            _bygoneActive = false;
            RemoveRule(TreasureRule.BygoneEffigy);
            if (Owner.HasPower<TreasureBygoneEffigyPower>())
                await PowerCmd.Remove<TreasureBygoneEffigyPower>(Owner);
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, 2 * bygoneStacks, Owner, null);
            await CardPileCmd.Draw(choiceContext, bygoneStacks, player);
        }

        if (_bonusDrawNextTurn > 0)
        {
            int draw = _bonusDrawNextTurn;
            _bonusDrawNextTurn = 0;
            await CardPileCmd.Draw(choiceContext, draw, player);
        }

        if (HasRule(TreasureRule.CalcifiedRitual))
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Math.Max(1, RuleStacks(TreasureRule.CalcifiedRitual)), Owner, null);

        if (HasRule(TreasureRule.MechaKnightForge))
            await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Math.Max(1, RuleStacks(TreasureRule.MechaKnightForge)), Owner, null);

        if (HasRule(TreasureRule.FabricatorFlow))
        {
            int block = RuleValue(TreasureRule.FabricatorFlow, 2);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
        }

        if (HasRule(TreasureRule.MagiShield))
        {
            int block = RuleValue(TreasureRule.MagiShield, 3);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
        }

        if (HasRule(TreasureRule.QueenMajesty))
        {
            int block = RuleValue(TreasureRule.QueenMajesty, 2);
            await CreatureCmd.GainBlock(Owner, block, ValueProp.Unpowered, null);
            await CardPileCmd.Draw(choiceContext, Math.Max(1, RuleStacks(TreasureRule.QueenMajesty)), player);
        }
    }

    private void ResetTurnState()
    {
        CardsPlayedThisTurn = 0;
        AttacksPlayedThisTurn = 0;
        SkillsPlayedThisTurn = 0;
        PowersPlayedThisTurn = 0;
        BlockGainedThisTurn = false;
        DamagedThisTurn = false;
        EnergyGainedThisTurn = false;
        DrewCardThisTurn = false;
        EnemyDiedThisTurn = false;
        BurnAppliedThisTurn = false;
        _burnLayersAppliedThisTurn = 0;
        _nextAttackBonus = 0;
        _nextAttackSource = null;
        _nextPowerDiscount = 0;
        _nextBurnBonus = 0;
        _pendingDamageReduction = 0;
        _skillBlockCharges = 0;
        _skillBlockBonus = 0;
        _skillBlockSource = null;
        _pendingNextCardSource = null;
        _pendingNextCardAttackEnergy = false;
        _pendingNextCardSkillDraw = false;
        _pendingNextCardEnergy = 0;
        _pendingNextCardDraw = 0;
        _aeonEnergyTriggered = false;
        _cubexDrawn = false;
        _dampTriggered = false;
        _devotedBurnTriggered = false;
        _fabricatorTriggered = false;
        _kinPriestTriggered = false;
        _lagavulinTriggered = false;
        _mechaKnightTriggered = false;
        _obscuraAttackTriggered = false;
        _obscuraBlockAwarded = false;
        _parafrightTriggered = false;
        _parafrightPendingDraw = 0;
        _queenDebuffTriggered = false;
        _nectarTriggers = 0;
        _entomancerTriggers = 0;
        _mechaKnightBlockTriggers = 0;
        _mechaKnightBlockGained = 0;
        _spinyToadTriggers = 0;
        _pendingLethalSave = TreasureLethalSave.None;
        _genericAttackCard = null;
        _genericAttackBonus = 0;
        _genericAttackBonusApplied = false;
    }
}

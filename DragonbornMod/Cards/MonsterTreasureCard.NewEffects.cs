using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

public abstract partial class MonsterTreasureCard
{
    private async Task PlayRedesignedAsync(PlayerChoiceContext ctx, CardPlay play, string entry)
    {
        if (!TryGetMe(out var me)) return;
        await TreasureCombatPower.EnsureAsync(ctx, me, this);
        var state = TreasureCombatPower.Find(me);
        if (state == null) return;
        int b = Bonus + UpgradeEffectBonus;
        var combat = base.CombatState;
        if (combat == null) return;

        switch (entry)
        {
            case "AEONGLASS":
                await PowerCmd.Apply<TreasureRebirthPower>(ctx, me, 1, me, this, silent: true);
                break;
            case "ASSASSIN_RUBY_RAIDER":
            {
                var t = play.Target;
                if (t == null) return;
                bool low = t.MaxHp > 0 && (decimal)t.CurrentHp < (decimal)t.MaxHp * 0.5m;
                await AttackOneAsync(ctx, play, t, 7 + b, 1, state.ConsumeNextAttackBonus());
                if (low && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 4 + b, 1);
                break;
            }

            case "AXEBOT":
                state.GrantLethalSave(TreasureLethalSave.Axebot, 1, b, this);
                await PowerCmd.Apply<TreasureAxebotRebootPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "AXE_RUBY_RAIDER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                await GainBlockAsync(ctx, play, me, 5);
                break;
            }

            case "BOWLBUG_EGG":
                await GainBlockAsync(ctx, play, me, 6);
                if (!HandHasCardType(CardType.Attack))
                    await GainBlockAsync(ctx, play, me, 4);
                break;

            case "BOWLBUG_NECTAR":
                state.AddRule(TreasureRule.BowlbugNectar, 1, b);
                await PowerCmd.Apply<TreasureBowlbugNectarPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "BOWLBUG_ROCK":
                await GainBlockAsync(ctx, play, me, 7);
                if (state.SkillsPlayedThisTurn > 0)
                    await GainBlockAsync(ctx, play, me, 3);
                break;

            case "BOWLBUG_SILK":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1, me, this);
                foreach (var e in AliveEnemies())
                    await ApplyBurnAsync(e, 2);
                break;
            }

            case "BRUTE_RUBY_RAIDER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (state.BlockGainedThisTurn && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 4 + b, 1);
                break;
            }

            case "BYGONE_EFFIGY":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<SlowPower>(ctx, enemies, 1, me, this);
                break;
            }
            case "BYRDONIS":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 1 + b, 5, state.ConsumeNextAttackBonus());
                await GainBlockAsync(ctx, play, me, 5);
                break;
            }
            case "CALCIFIED_CULTIST":
                state.AddRule(TreasureRule.CalcifiedRitual, 1, b);
                await PowerCmd.Apply<TreasureCalcifiedRitualPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "CEREMONIAL_BEAST":
                await PowerCmd.Apply<TreasureRitualBeastPower>(ctx, me, 1, me, this, silent: true);
                break;
            case "CHOMPER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 4 + b, 2, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasVulnerable(t))
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "CORPSE_SLUG":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                if (t.IsAlive)
                    await PowerCmd.Apply<WeakPower>(ctx, t, 2 + UpgradeEffectBonus, me, this);
                break;
            }

            case "CROSSBOW_RUBY_RAIDER":
            {
                var t = play.Target;
                if (t == null) return;
                int dmg = state.AttacksPlayedThisTurn == 0 ? 12 + b : 6 + b;
                await AttackOneAsync(ctx, play, t, dmg, 1, state.ConsumeNextAttackBonus());
                break;
            }

            case "CRUSHER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                await GainBlockAsync(ctx, play, me, 4);
                if (state.UsedRocketThisCombat)
                {
                    await PowerCmd.Apply<StrengthPower>(ctx, me, 3, me, this);
                    await GainBlockAsync(ctx, play, me, 12);
                    await ScheduleRecallAsync(ctx, me, "ROCKET");
                }
                state.UsedCrusherThisCombat = true;
                break;
            }
            case "CUBEX_CONSTRUCT":
                state.AddRule(TreasureRule.CubexCadence, 1, UpgradeEffectBonus);
                await PowerCmd.Apply<TreasureCubexCadencePower>(ctx, me, 1, me, this, silent: true);
                break;

            case "DAMP_CULTIST":
                state.AddRule(TreasureRule.DampRite, 1, b);
                await PowerCmd.Apply<TreasureDampRitePower>(ctx, me, 1, me, this, silent: true);
                break;

            case "DECIMILLIPEDE_SEGMENT":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 8 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive)
                    await ApplyBurnAsync(t, 3);
                await ExcavateTreasureAsync(ctx);
                break;
            }
            case "DEVOTED_SCULPTOR":
                state.AddRule(TreasureRule.DevotedRitual, 1, b);
                await PowerCmd.Apply<TreasureDevotedRitualPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "ENTOMANCER":
            {
                var hive = await PowerCmd.Apply<TreasureHivePower>(ctx, me, 1, me, this, silent: true);
                if (IsUpgraded) hive?.MarkUpgraded();
                break;
            }
            case "EXOSKELETON":
                state.GrantLethalSave(TreasureLethalSave.Exoskeleton, 1, b, this);
                await PowerCmd.Apply<TreasureExoskeletonSavePower>(ctx, me, 1, me, this, silent: true);
                break;

            case "EYE_WITH_TEETH":
            {
                var drawn = await DrawCardsAsync(ctx, 1);
                if (drawn.Any(c => c.Type == CardType.Attack))
                    await GainDragonEnergyAsync(me, 1);
                break;
            }

            case "FABRICATOR":
                state.AddRule(TreasureRule.FabricatorFlow, 1, b);
                await PowerCmd.Apply<TreasureFabricatorFlowPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "FAKE_MERCHANT_MONSTER":
            {
                var drawn = await DrawCardsAsync(ctx, 2 + UpgradeEffectBonus);
                var bad = drawn.FirstOrDefault(c => c.Type is CardType.Status or CardType.Curse);
                if (bad != null)
                {
                    await CardCmd.Exhaust(ctx, bad);
                    await DrawAsync(ctx, 1);
                }
                break;
            }

            case "FAT_GREMLIN":
                await GainBlockAsync(ctx, play, me, 6);
                state.GrantNextTurnDraw(1);
                break;

            case "FLAIL_KNIGHT":
            {
                var t = play.Target;
                if (t == null) return;
                await PowerCmd.Apply<StrengthPower>(ctx, me, 2, me, this);
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                break;
            }
            case "FLYCONID":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                {
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                }
                break;
            }

            case "FOGMOG":
            {
                var t = play.Target;
                if (t == null) return;
                int first = state.ConsumeNextAttackBonus();
                if (TargetHasBurn(t))
                {
                    await AttackAllAsync(ctx, play, 3 + b, 1, first);
                    foreach (var e in AliveEnemies())
                        await ApplyBurnAsync(e, 1);
                }
                else
                {
                    await AttackOneAsync(ctx, play, t, 4 + b, 1, first);
                }
                break;
            }

            case "FOSSIL_STALKER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (state.DrewCardThisTurn)
                {
                    if (t.IsAlive)
                        await AttackOneAsync(ctx, play, t, 2 + b, 1);
                    await CreatureCmd.Heal(me, 1m);
                }
                break;
            }

            case "FROG_KNIGHT":
            {
                int first = state.ConsumeNextAttackBonus();
                bool half = (decimal)me.CurrentHp * 2m <= (decimal)me.MaxHp;
                if (half)
                    await AttackAllAsync(ctx, play, 20 + b, 1, first);
                else
                    await AttackAllAsync(ctx, play, 8 + b, 2, first);
                break;
            }

            case "FUZZY_WURM_CRAWLER":
            {
                var t = play.Target;
                if (t == null) return;
                int extra = Math.Min(2, state.SkillsPlayedThisTurn) * 2;
                await AttackOneAsync(ctx, play, t, 3 + b + extra, 1, state.ConsumeNextAttackBonus());
                break;
            }

            case "GAS_BOMB":
                await AttackAllAsync(ctx, play, 3 + b, 1, state.ConsumeNextAttackBonus());
                if (state.EnemyDiedThisTurn)
                {
                    foreach (var e in AliveEnemies())
                        await ApplyBurnAsync(e, 2);
                }
                break;

            case "GLOBE_HEAD":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 2 + b, 3, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await GainBlockAsync(ctx, play, me, 2);
                break;
            }

            case "GREMLIN_MERC":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                if (state.EnergyGainedThisTurn && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "GUARDBOT":
                await GainBlockAsync(ctx, play, me, 6);
                state.GrantNextPowerDiscount(1);
                break;

            case "HAUNTED_SHIP":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                {
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1, me, this);
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 1, me, this);
                }
                await DrawAsync(ctx, 1);
                break;
            }

            case "HUNTER_KILLER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 2 + b, 3, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasVulnerable(t))
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "INFESTED_PRISM":
                await GainBlockAsync(ctx, play, me, 3);
                state.GrantNextCardConversion(this, 1 + b, 1);
                break;

            case "INKLET":
                await DrawAsync(ctx, 1 + UpgradeEffectBonus);
                if ((base.Owner?.PlayerCombatState.Hand.Cards.Count ?? 0) < 3)
                    await DrawAsync(ctx, 1);
                break;

            case "KIN_FOLLOWER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                if (state.PowersPlayedThisTurn > 0)
                    await PowerCmd.Apply<StrengthPower>(ctx, me, 1, me, this);
                break;
            }

            case "KIN_PRIEST":
                await PowerCmd.Apply<TreasureKinPriestDebuffPower>(ctx, me, IsUpgraded ? 3 : 2, me, this, silent: true);
                break;
            case "KNOWLEDGE_DEMON":
                await ResolveKnowledgeDemonAsync(ctx, IsUpgraded);
                break;
            case "LAGAVULIN_MATRIARCH":
                await PowerCmd.Apply<PlatingPower>(ctx, me, IsUpgraded ? 15 : 12, me, this);
                break;
            case "LEAF_SLIME_M":
                await GainBlockAsync(ctx, play, me, 4);
                state.GrantNextBurnBonus(2 + b);
                break;

            case "LEAF_SLIME_S":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                await DrawAsync(ctx, 1);
                break;
            }

            case "LIVING_FOG":
                state.AddRule(TreasureRule.LivingFogMiasma, 1, b);
                await PowerCmd.Apply<TreasureLivingFogMiasmaPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "LIVING_SHIELD":
                await GainBlockAsync(ctx, play, me, 8);
                if (state.AttacksPlayedThisTurn == 0)
                    await GainBlockAsync(ctx, play, me, 6);
                break;

            case "LOUSE_PROGENITOR":
            {
                int burning = AliveEnemies().Count(e => TargetHasBurn(e));
                int count = Math.Min(4, burning);
                await GainBlockAsync(ctx, play, me, 6 + count * 2);
                break;
            }

            case "MAGI_KNIGHT":
            {
                var owner = base.Owner;
                if (owner == null) return;
                foreach (var c in owner.PlayerCombatState.Hand.Cards.ToList())
                    DragonbornTreasure.UpgradeCard(c);
                break;
            }
            case "MAWLER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                if (t.IsAlive && !TargetHasVulnerable(t))
                    await PowerCmd.Apply<VulnerablePower>(ctx, t, 2, me, this);
                break;
            }

            case "MECHA_KNIGHT":
            {
                await GainBlockAsync(ctx, play, me, IsUpgraded ? 11 : 8);
                await PowerCmd.Apply<ArtifactPower>(ctx, me, 1, me, this);
                break;
            }
            case "MYSTERIOUS_KNIGHT":
                await PowerCmd.Apply<StrengthPower>(ctx, me, 1, me, this);
                state.GrantMysteriousOath(this);
                await PowerCmd.Apply<TreasureMysteriousOathPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "MYTE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await CreatureCmd.Heal(me, 1m);
                break;
            }

            case "NIBBIT":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (state.AttacksPlayedThisTurn == 0)
                    await GainBlockAsync(ctx, play, me, 4);
                break;
            }

            case "NOISEBOT":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                var drawn = await DrawCardsAsync(ctx, 1);
                if (drawn.Any(c => c.Type == CardType.Skill))
                {
                    var remain = AliveEnemies();
                    if (remain.Count > 0)
                        await PowerCmd.Apply<WeakPower>(ctx, remain, 1 + UpgradeEffectBonus, me, this);
                }
                break;
            }

            case "OVICOPTER":
                await GainBlockAsync(ctx, play, me, 4);
                state.GrantSkillBlockCharges(2, 3 + b, this);
                break;

            case "OWL_MAGISTRATE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 14 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasVulnerable(t))
                {
                    await AttackOneAsync(ctx, play, t, 6 + b, 1);
                    if (t.IsAlive)
                        await PowerCmd.Apply<WeakPower>(ctx, t, 2, me, this);
                }
                break;
            }

            case "PARAFRIGHT":
                state.AddRule(TreasureRule.ParafrightIllusion, 1, b);
                await PowerCmd.Apply<TreasureParafrightIllusionPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "PHANTASMAL_GARDENER":
                await PowerCmd.Apply<SkittishPower>(ctx, me, IsUpgraded ? 9 : 7, me, this);
                break;
            case "PHROG_PARASITE":
            {
                var owner = base.Owner;
                var stateC = base.CombatState;
                if (owner == null || stateC == null) return;
                int count = IsUpgraded ? 3 : 2;
                for (int i = 0; i < count; i++)
                {
                    var card = stateC.CreateCard(ModelDb.Card<TreasureWriggler>(), owner);
                    if (card == null) continue;
                    await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner);
                }
                break;
            }
            case "PUNCH_CONSTRUCT":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 4 + b, 1, state.ConsumeNextAttackBonus());
                if (state.SkillsPlayedThisTurn == 0 && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "QUEEN":
                await PowerCmd.Apply<TreasureQueenDrawPower>(ctx, me, 1, me, this, silent: true);
                break;
            case "ROCKET":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 9 + b, 1, state.ConsumeNextAttackBonus());
                if (state.UsedCrusherThisCombat)
                {
                    await PowerCmd.Apply<StrengthPower>(ctx, me, 3, me, this);
                    await GainBlockAsync(ctx, play, me, 12);
                    await ScheduleRecallAsync(ctx, me, "CRUSHER");
                }
                state.UsedRocketThisCombat = true;
                break;
            }
            case "SCROLL_OF_BITING":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 4 + b, 2, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await GainBlockAsync(ctx, play, me, 1);
                break;
            }

            case "SEAPUNK":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 7 + b, 2, state.ConsumeNextAttackBonus());
                if (state.SkillsPlayedThisTurn > 0)
                    await GainDragonEnergyAsync(me, 1);
                break;
            }

            case "SEWER_CLAM":
                await GainBlockAsync(ctx, play, me, 10);
                if (state.AttacksPlayedThisTurn == 0)
                    await PowerCmd.Apply<StrengthPower>(ctx, me, 1, me, this);
                break;

            case "SHRINKER_BEETLE":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1, me, this);
                state.GrantNextAttackBonus(2 + b, this);
                break;
            }

            case "SKULKING_COLONY":
                await ApplyShellThisTurnAsync(ctx, me, IsUpgraded ? 5 : 10);
                break;
            case "SLIMED_BERSERKER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 8 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && HandHasStatusOrCurse())
                {
                    await AttackOneAsync(ctx, play, t, 4 + b, 1);
                    await DrawAsync(ctx, 1);
                }
                break;
            }

            case "SLITHERING_STRANGLER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasVulnerable(t))
                    await GainBlockAsync(ctx, play, me, 3);
                break;
            }

            case "SLUDGE_SPINNER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 4 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive)
                {
                    await PowerCmd.Apply<WeakPower>(ctx, t, 2, me, this);
                    if (TargetHasBurn(t))
                        await PowerCmd.Apply<StrengthPower>(ctx, me, 1, me, this);
                }
                break;
            }

            case "SLUMBERING_BEETLE":
                await GainBlockAsync(ctx, play, me, 6);
                state.GrantNextPowerDiscount(2);
                break;

            case "SNAPPING_JAXFRUIT":
                await GainDragonEnergyAsync(me, 1);
                state.GrantNextBurnBonus(1 + b);
                break;

            case "SNEAKY_GREMLIN":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 6 + b, 1, state.ConsumeNextAttackBonus());
                if (state.AttacksPlayedThisTurn == 0 && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "SOUL_FYSH":
                await PowerCmd.Apply<TreasureSoulSummonPower>(ctx, me, IsUpgraded ? 2 : 1, me, this, silent: true);
                break;
            case "SOUL_NEXUS":
            {
                var t = play.Target;
                if (t == null) return;
                await PowerCmd.Apply<WeakPower>(ctx, t, 3, me, this);
                await PowerCmd.Apply<VulnerablePower>(ctx, t, 3, me, this);
                await PowerCmd.Apply<DragonTempHpPower>(ctx, me, 3, me, this, silent: true);
                break;
            }
            case "SPECTRAL_KNIGHT":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                {
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 2, me, this);
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 2, me, this);
                }
                break;
            }
            case "SPINY_TOAD":
                state.AddRule(TreasureRule.SpinyToadThorns, 1, b);
                await PowerCmd.Apply<TreasureSpinyToadThornsPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "STABBOT":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasVulnerable(t))
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "TERROR_EEL":
                await PowerCmd.Apply<VigorPower>(ctx, me, 6 + b, me, this);
                break;
            case "TEST_SUBJECT":
                await PowerCmd.Apply<TreasureNemesisTimerPower>(ctx, me, 1, me, this, silent: true);
                break;
            case "THE_ADVERSARY_MK_ONE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 2, state.ConsumeNextAttackBonus());
                state.GrantNextAttackBonus(4 + b, this);
                break;
            }

            case "THE_ADVERSARY_MK_THREE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 7 + b, 2, state.ConsumeNextAttackBonus());
                if (state.AttacksPlayedThisTurn >= 2 && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 6 + b, 1);
                break;
            }

            case "THE_ADVERSARY_MK_TWO":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 12 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await AttackOneAsync(ctx, play, t, 6 + b, 1);
                break;
            }

            case "THE_FORGOTTEN":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                {
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 2 + UpgradeEffectBonus, me, this);
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                }
                if (AliveEnemies().Any(e => e.GetPowerAmount<StrengthPower>() > 0))
                    await PowerCmd.Apply<StrengthPower>(ctx, me, 2, me, this);
                break;
            }

            case "THE_INSATIABLE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 14 + b, 1, state.ConsumeNextAttackBonus());
                if (!t.IsAlive)
                {
                    await GainDragonEnergyAsync(me, 1);
                    await DrawAsync(ctx, 2);
                }
                break;
            }

            case "THE_LOST":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                {
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 2 + UpgradeEffectBonus, me, this);
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                }
                await DrawAsync(ctx, 1);
                if (base.Owner != null && base.Owner.PlayerCombatState.Hand.Cards.Count > 0)
                {
                    var discard = (await CardSelectCmd.FromHandForDiscard(
                        ctx,
                        base.Owner,
                        new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, 1),
                        null,
                        this)).FirstOrDefault();
                    if (discard != null)
                        await CardCmd.Discard(ctx, discard);
                }
                break;
            }

            case "THE_OBSCURA":
                state.AddRule(TreasureRule.TheObscuraStep, 1, b);
                await PowerCmd.Apply<TreasureTheObscuraStepPower>(ctx, me, 1, me, this, silent: true);
                break;

            case "THIEVING_HOPPER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await GainDragonEnergyAsync(me, 1);
                break;
            }

            case "TOADPOLE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                if (state.SkillsPlayedThisTurn > 0)
                    await GainBlockAsync(ctx, play, me, 2);
                break;
            }

            case "TORCH_HEAD_AMALGAM":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 4 + b, 2, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await AttackOneAsync(ctx, play, t, 4 + b, 1);
                break;
            }

            case "TOUGH_EGG":
                await GainBlockAsync(ctx, play, me, 5);
                state.AddRule(TreasureRule.ToughEggHatch, 1, 0);
                break;

            case "TRACKER_RUBY_RAIDER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 2, state.ConsumeNextAttackBonus());
                if (t.IsAlive)
                    await PowerCmd.Apply<WeakPower>(ctx, t, 1, me, this);
                break;
            }

            case "TUNNELER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 8 + b, 1, state.ConsumeNextAttackBonus());
                if (state.BlockGainedThisTurn && t.IsAlive)
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }

            case "TURRET_OPERATOR":
            {
                var t = play.Target;
                if (t == null) return;
                int hits = state.PowersPlayedThisTurn > 0 ? 6 : 4;
                await AttackOneAsync(ctx, play, t, 2 + b, hits, state.ConsumeNextAttackBonus());
                break;
            }

            case "TWIG_SLIME_M":
                await GainBlockAsync(ctx, play, me, 5);
                foreach (var e in AliveEnemies())
                    await ApplyBurnAsync(e, 1);
                break;

            case "TWIG_SLIME_S":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 3 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasBurn(t))
                    await GainBlockAsync(ctx, play, me, 2);
                break;
            }

            case "TWO_TAILED_RAT":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 1, me, this);
                await DrawAsync(ctx, 1);
                break;
            }

            case "VANTOM":
                await PowerCmd.Apply<SlipperyPower>(ctx, me, IsUpgraded ? 9 : 6, me, this);
                break;
            case "VINE_SHAMBLER":
            {
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1 + UpgradeEffectBonus, me, this);
                if (AliveEnemies().Any(e => TargetHasBurn(e)))
                {
                    var remain = AliveEnemies();
                    if (remain.Count > 0)
                        await PowerCmd.Apply<VulnerablePower>(ctx, remain, 1 + UpgradeEffectBonus, me, this);
                }
                break;
            }

            case "WATERFALL_GIANT":
            {
                var waterfall = await PowerCmd.Apply<TreasureWaterfallDelayedPower>(ctx, me, 1, me, this, silent: true);
                waterfall?.Configure(IsUpgraded ? 50 : 40);
                break;
            }
            case "WRIGGLER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, IsUpgraded ? 9 : 6, 1, state.ConsumeNextAttackBonus());
                await DrawAsync(ctx, 1);
                break;
            }
            case "ZAPBOT":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                if (t.IsAlive && TargetHasWeak(t))
                    await AttackOneAsync(ctx, play, t, 3 + b, 1);
                break;
            }
        }
    }

    private async Task ResolveKnowledgeDemonAsync(PlayerChoiceContext ctx, bool both)
    {
        if (base.Owner == null || base.CombatState == null) return;
        bool doDraw = both, doEnergy = both;
        if (!both)
        {
            var drawOption = base.CombatState.CreateCard(ModelDb.Card<TreasureKnowledgeDrawOption>(), base.Owner);
            var energyOption = base.CombatState.CreateCard(ModelDb.Card<TreasureKnowledgeEnergyOption>(), base.Owner);
            var picked = await CardSelectCmd.FromChooseACardScreen(
                ctx,
                new List<CardModel> { drawOption, energyOption },
                base.Owner);
            if (picked is TreasureKnowledgeDrawOption) doDraw = true;
            else if (picked is TreasureKnowledgeEnergyOption) doEnergy = true;
            else return;
        }

        if (doDraw)
        {
            await DrawAsync(ctx, 3);
            var selected = (await CardSelectCmd.FromHand(
                prefs: new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, 1),
                context: ctx,
                player: base.Owner,
                filter: null,
                source: this)).FirstOrDefault();
            if (selected != null)
                await CardCmd.Exhaust(ctx, selected);
        }

        if (doEnergy)
        {
            if (!TryGetMe(out var me)) return;
            await PlayerCmd.GainEnergy(3, base.Owner);
            var dazed = base.CombatState.CreateCard(ModelDb.Card<Dazed>(), base.Owner);
            await CardPileCmd.AddGeneratedCardToCombat(dazed, PileType.Discard, base.Owner);
        }
    }

    /// <summary>发掘：从消耗堆中的财宝卡里选 1 张加入手牌（没有则不生效，仅 1 张时直接获得）。</summary>
    private async Task ExcavateTreasureAsync(PlayerChoiceContext ctx)
    {
        var owner = base.Owner;
        if (owner == null) return;
        var pile = PileType.Exhaust.GetPile(owner);
        if (pile == null) return;
        var candidates = pile.Cards.Where(c => c is MonsterTreasureCard).ToList();
        if (candidates.Count == 0) return;
        CardModel? picked;
        if (candidates.Count == 1)
        {
            picked = candidates[0];
        }
        else
        {
            picked = await CardSelectCmd.FromChooseACardScreen(ctx, candidates, owner, canSkip: true);
        }
        if (picked == null) return;
        await CardPileCmd.Add(picked, PileType.Hand);
        ModEntry.Logger.Info($"excavate returned {picked.Id.Entry}");
    }

    /// <summary>登记「下回合开始时把指定财宝卡从消耗堆召回手牌」。</summary>
    private async Task ScheduleRecallAsync(PlayerChoiceContext ctx, Creature me, string monsterEntry)
    {
        var recall = await PowerCmd.Apply<TreasureRecallPower>(ctx, me, 1, me, this, silent: true);
        recall?.AddEntry(monsterEntry);
    }

    /// <summary>本回合硬化外壳（多次使用不叠加，取更严格的上限）。</summary>
    private async Task ApplyShellThisTurnAsync(PlayerChoiceContext ctx, Creature me, int cap)
    {
        var existing = me.GetPower<TreasureShellPower>();
        if (existing != null)
        {
            if (existing.Amount <= cap) return;
            await PowerCmd.Remove(existing);
        }
        await PowerCmd.Apply<TreasureShellPower>(ctx, me, cap, me, this, silent: true);
    }

    private async Task AttackOneAsync(PlayerChoiceContext ctx, CardPlay play, Creature target, int damage, int hits = 1, int firstBonus = 0)
    {
        for (int i = 0; i < hits; i++)
        {
            if (!target.IsAlive) break;
            int dmg = damage + (i == 0 ? firstBonus : 0);
            await DamageCmd.Attack(dmg).FromCard(this, play).Targeting(target)
                .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
            await ApplyDragonStageBurnAsync(target);
        }
    }

    private async Task AttackAllAsync(PlayerChoiceContext ctx, CardPlay play, int damage, int hits = 1, int firstBonus = 0)
    {
        var state = base.CombatState;
        if (state == null) return;
        for (int i = 0; i < hits; i++)
        {
            var hitTargets = state.HittableEnemies.Where(e => e.IsAlive).ToList();
            if (hitTargets.Count == 0) break;
            int dmg = damage + (i == 0 ? firstBonus : 0);
            await DamageCmd.Attack(dmg).FromCard(this, play)
                .TargetingAllOpponents(state).WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
            foreach (var target in hitTargets)
                await ApplyDragonStageBurnAsync(target);
        }
    }

    private async Task ApplyDragonStageBurnAsync(Creature? target)
    {
        if (target == null || !target.IsAlive || !TryGetMe(out var me)) return;
        int stage = DragonbornRules.GetStage(me);
        if (stage < 1) return;
        int layers = stage >= 2 ? 2 : 1;
        await DragonbornRules.ApplyBurnAsync(target, layers, me, fromTaggedCard: false, this);
    }

    private Task GainBlockAsync(PlayerChoiceContext ctx, CardPlay play, Creature me, int baseBlock)
    {
        return CreatureCmd.GainBlock(me, baseBlock + Bonus + UpgradeEffectBonus, ValueProp.Move, play);
    }

    private Task GainDragonEnergyAsync(Creature me, int baseEnergy)
    {
        return DragonbornRules.GainEnergyAsync(me, baseEnergy + Bonus + UpgradeEffectBonus, me, this);
    }

    private Task ApplyBurnAsync(Creature target, int baseLayers)
    {
        if (!TryGetMe(out var me) || target == null || !target.IsAlive) return Task.CompletedTask;
        return DragonbornRules.ApplyBurnAsync(target, baseLayers + Bonus + UpgradeEffectBonus, me, fromTaggedCard: false, this);
    }

    private Task DrawAsync(PlayerChoiceContext ctx, int count)
    {
        if (base.Owner == null || count <= 0) return Task.CompletedTask;
        return CardPileCmd.Draw(ctx, count, base.Owner);
    }

    private async Task<List<CardModel>> DrawCardsAsync(PlayerChoiceContext ctx, int count)
    {
        if (base.Owner == null || count <= 0) return new List<CardModel>();
        return (await CardPileCmd.Draw(ctx, count, base.Owner)).ToList();
    }

    private List<Creature> AliveEnemies()
    {
        return base.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
    }

    private bool HandHasCardType(CardType type)
    {
        return base.Owner?.PlayerCombatState.Hand.Cards.Any(c => c.Type == type) == true;
    }

    private bool HandHasStatusOrCurse()
    {
        return base.Owner?.PlayerCombatState.Hand.Cards.Any(c => c.Type is CardType.Status or CardType.Curse) == true;
    }

    private static bool TargetHasBurn(Creature target) => DragonbornRules.GetBurn(target) > 0;
    private static bool TargetHasWeak(Creature target) => target.GetPowerAmount<WeakPower>() > 0;
    private static bool TargetHasVulnerable(Creature target) => target.GetPowerAmount<VulnerablePower>() > 0;
}

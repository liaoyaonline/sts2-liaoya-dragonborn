using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using DragonbornMod.Pools;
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
                await PowerCmd.Apply<PlatingPower>(ctx, me, (IsUpgraded ? 6 : 4) + Bonus, me, this);
                break;
            case "AXE_RUBY_RAIDER":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, 5 + b, 1, state.ConsumeNextAttackBonus());
                await GainBlockAsync(ctx, play, me, 5);
                break;
            }

            case "BATTLE_FRIEND_V1":
            {
                var p = await PowerCmd.Apply<TreasureNoDamageTimerPower>(ctx, me, 1, me, this, silent: true);
                p?.Configure(IsUpgraded ? 3 : 2, IsUpgraded ? 3 : 2);
                break;
            }
            case "BATTLE_FRIEND_V2":
            {
                var p = await PowerCmd.Apply<TreasureNoDamageTimerPower>(ctx, me, 1, me, this, silent: true);
                p?.Configure(IsUpgraded ? 6 : 4, IsUpgraded ? 6 : 4);
                break;
            }
            case "BATTLE_FRIEND_V3":
            {
                var p = await PowerCmd.Apply<TreasureNoDamageTimerPower>(ctx, me, 1, me, this, silent: true);
                p?.Configure(IsUpgraded ? 9 : 6, IsUpgraded ? 9 : 6);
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
            {
                var ritual = await PowerCmd.Apply<TreasureRitualTurnsPower>(ctx, me, 1, me, this, silent: true);
                ritual?.Configure(1, 3);
                break;
            }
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
                await PowerCmd.Apply<TreasureKillStrengthPower>(ctx, me, (IsUpgraded ? 7 : 5) + Bonus, me, this, silent: true);
                break;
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
            {
                var delayed = await PowerCmd.Apply<TreasureDelayedStrengthPower>(ctx, me, 1, me, this, silent: true);
                delayed?.Configure((IsUpgraded ? 6 : 4) + Bonus, 2);
                break;
            }
            case "DAMP_CULTIST":
            {
                await PowerCmd.Apply<StrengthPower>(ctx, me, -6, me, this);
                var ritual = await PowerCmd.Apply<TreasureRitualTurnsPower>(ctx, me, 1, me, this, silent: true);
                ritual?.Configure(IsUpgraded ? 5 : 4, 3);
                break;
            }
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
            {
                var ritual = await PowerCmd.Apply<TreasureRitualTurnsPower>(ctx, me, 1, me, this, silent: true);
                ritual?.Configure(3, 3);
                break;
            }
            case "ENTOMANCER":
            {
                var hive = await PowerCmd.Apply<TreasureHivePower>(ctx, me, 1, me, this, silent: true);
                if (IsUpgraded) hive?.MarkUpgraded();
                break;
            }
            case "EXOSKELETON":
                if (!me.HasPower<HardToKillPower>())
                    await PowerCmd.Apply<HardToKillPower>(ctx, me, 9, me, this);
                break;
            case "EYE_WITH_TEETH":
            {
                int draw = IsUpgraded ? 2 : 1;
                await DrawAsync(ctx, draw);
                var owner = base.Owner;
                var st = base.CombatState;
                if (owner == null || st == null) return;
                for (int i = 0; i < draw; i++)
                {
                    var dazed = st.CreateCard(ModelDb.Card<Dazed>(), owner);
                    if (dazed == null) continue;
                    await CardPileCmd.AddGeneratedCardToCombat(dazed, PileType.Discard, owner);
                }
                await RegisterReturnFromExhaustAsync(ctx, me, this);
                break;
            }
            case "FABRICATOR":
            {
                string robotEntry = "GUARDBOT";
                if (IsUpgraded)
                {
                    var owner = base.Owner;
                    var st = base.CombatState;
                    if (owner == null || st == null) return;
                    var options = new List<CardModel>();
                    var g = st.CreateCard(ModelDb.Card<TreasureRobotOptionGuard>(), owner);
                    var s = st.CreateCard(ModelDb.Card<TreasureRobotOptionStab>(), owner);
                    var z = st.CreateCard(ModelDb.Card<TreasureRobotOptionZap>(), owner);
                    if (g != null) options.Add(g);
                    if (s != null) options.Add(s);
                    if (z != null) options.Add(z);
                    var picked = await CardSelectCmd.FromChooseACardScreen(ctx, options, owner);
                    if (picked is TreasureRobotOptionStab) robotEntry = "STABBOT";
                    else if (picked is TreasureRobotOptionZap) robotEntry = "ZAPBOT";
                    else robotEntry = "GUARDBOT";
                }
                else
                {
                    var bots = new[] { "GUARDBOT", "STABBOT", "ZAPBOT" };
                    var rng = base.Owner?.RunState?.Rng?.CombatCardGeneration;
                    robotEntry = rng != null ? bots[rng.NextInt(bots.Length)] : bots[0];
                }
                await SummonRobotMinionAsync(ctx, me, robotEntry);
                break;
            }
            case "FAKE_MERCHANT_MONSTER":
                await GrantRandomColorlessAsync(ctx, IsUpgraded ? 6 : 4);
                break;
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
                var t = play.Target;
                if (t == null) return;
                if (t.IsAlive)
                    await PowerCmd.Apply<VulnerablePower>(ctx, t, IsUpgraded ? 3 : 2, me, this);
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, 1, me, this);
                break;
            }
            case "FOGMOG":
            {
                var owner = base.Owner;
                var st = base.CombatState;
                if (owner == null || st == null) return;
                int count = IsUpgraded ? 3 : 2;
                for (int i = 0; i < count; i++)
                {
                    var card = st.CreateCard(ModelDb.Card<TreasureEyeWithTeeth>(), owner);
                    if (card == null) continue;
                    await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner);
                }
                break;
            }
            case "FOSSIL_STALKER":
                await PowerCmd.Apply<SuckPower>(ctx, me, IsUpgraded ? 3 : 2, me, this);
                break;
            case "FROG_KNIGHT":
                await PowerCmd.Apply<PlatingPower>(ctx, me, (IsUpgraded ? 8 : 6) + Bonus, me, this);
                break;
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
                var p = await PowerCmd.Apply<TreasurePowerBlockPower>(ctx, me, (IsUpgraded ? 8 : 6) + Bonus, me, this, silent: true);
                p?.Configure(this);
                break;
            }
            case "GREMLIN_MERC":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, (IsUpgraded ? 5 : 3) + b, 2, state.ConsumeNextAttackBonus());
                if (base.Owner != null)
                    await PlayerCmd.GainGold(IsUpgraded ? 30 : 20, base.Owner);
                break;
            }
            case "GUARDBOT":
                await GainBlockAsync(ctx, play, me, 6);
                state.GrantNextPowerDiscount(1);
                break;

            case "HAUNTED_SHIP":
            {
                await DrawAsync(ctx, 5);
                var owner = base.Owner;
                var st = base.CombatState;
                if (owner == null || st == null) return;
                for (int i = 0; i < 5; i++)
                {
                    var dazed = st.CreateCard(ModelDb.Card<Dazed>(), owner);
                    if (dazed == null) continue;
                    await CardPileCmd.AddGeneratedCardToCombat(dazed, PileType.Discard, owner);
                }
                break;
            }
            case "HUNTER_KILLER":
            {
                int played = Math.Max(0, state.CardsPlayedThisTurn) + b;
                if (played > 0)
                {
                    await PowerCmd.Apply<StrengthPower>(ctx, me, played, me, this);
                    await PowerCmd.Apply<DexterityPower>(ctx, me, played, me, this);
                }
                break;
            }
            case "INFESTED_PRISM":
                await GainBlockAsync(ctx, play, me, 3);
                state.GrantNextCardConversion(this, 1 + b, 1);
                break;

            case "INKLET":
                await PowerCmd.Apply<SlipperyPower>(ctx, me, IsUpgraded ? 2 : 1, me, this);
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
                await GrantRandomZeroCostCardsAsync(ctx, IsUpgraded ? 2 : 1);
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
            {
                var p = await PowerCmd.Apply<TreasureFirstSkillDiscountPower>(ctx, me, 1, me, this, silent: true);
                break;
            }
            case "LIVING_SHIELD":
                await GainBlockAsync(ctx, play, me, 8);
                if (state.AttacksPlayedThisTurn == 0)
                    await GainBlockAsync(ctx, play, me, 6);
                break;

            case "LOUSE_PROGENITOR":
                await PowerCmd.Apply<BlurPower>(ctx, me, 2, me, this);
                await PowerCmd.Apply<TreasureCurlUpPower>(ctx, me, (IsUpgraded ? 24 : 18) + Bonus, me, this);
                break;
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
            {
                await PowerCmd.Apply<StrengthPower>(ctx, me, (IsUpgraded ? 2 : 1) + Bonus, me, this);
                var p = await PowerCmd.Apply<TreasurePowerStrengthPower>(ctx, me, IsUpgraded ? 2 : 1, me, this, silent: true);
                p?.Configure(this);
                break;
            }
            case "MYTE":
            {
                var t = play.Target;
                if (t == null) return;
                await AttackOneAsync(ctx, play, t, (IsUpgraded ? 8 : 6) + b, 1, state.ConsumeNextAttackBonus());
                if (t.Powers.Any(pw => pw.Type == PowerType.Debuff))
                    await CreatureCmd.Heal(me, IsUpgraded ? 4 : 3);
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
                await PowerCmd.Apply<TreasureOvipopterSpawnPower>(ctx, me, 1, me, this, silent: true);
                break;
            case "OWL_MAGISTRATE":
            {
                await PowerCmd.Apply<DragonFlightPower>(ctx, me, IsUpgraded ? 2 : 1, me, this, silent: true);
                var enemies = AliveEnemies();
                if (enemies.Count > 0)
                    await PowerCmd.Apply<VulnerablePower>(ctx, enemies, IsUpgraded ? 3 : 2, me, this);
                break;
            }
            case "PARAFRIGHT":
                await PowerCmd.Apply<TreasureTurnAttackReductionPower>(ctx, me, (IsUpgraded ? 8 : 5) + Bonus, me, this, silent: true);
                await RegisterReturnFromExhaustAsync(ctx, me, this);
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
                bool unblocked = false;
                for (int i = 0; i < 2; i++)
                {
                    if (!t.IsAlive) break;
                    var cmd = await DamageCmd.Attack(4 + b).FromCard(this, play).Targeting(t)
                        .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
                    await ApplyDragonStageBurnAsync(t);
                    if (cmd != null && cmd.Results.Any(list => list.Any(r => r != null && r.UnblockedDamage > 0)))
                        unblocked = true;
                }
                if (unblocked)
                    await PowerCmd.Apply<DragonTempHpPower>(ctx, me, 4 + Bonus, me, this, silent: true);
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
                await PowerCmd.Apply<PlatingPower>(ctx, me, (IsUpgraded ? 10 : 8) + Bonus, me, this);
                break;
            case "SHRINKER_BEETLE":
            {
                var t = play.Target;
                if (t == null) return;
                await PowerCmd.Apply<ShrinkPower>(ctx, t, 5, me, this);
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
                await PowerCmd.Apply<ThornsPower>(ctx, me, (IsUpgraded ? 7 : 5) + Bonus, me, this);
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
                var t = play.Target;
                if (t == null) return;
                int v = (IsUpgraded ? 3 : 2) + Bonus;
                await PowerCmd.Apply<DexterityPower>(ctx, me, v, me, this);
                if (t.IsAlive)
                    await PowerCmd.Apply<DexterityPower>(ctx, t, -v, me, this);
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
                var t = play.Target;
                if (t == null) return;
                int v = (IsUpgraded ? 3 : 2) + Bonus;
                await PowerCmd.Apply<StrengthPower>(ctx, me, v, me, this);
                if (t.IsAlive)
                    await PowerCmd.Apply<StrengthPower>(ctx, t, -v, me, this);
                break;
            }
            case "THE_OBSCURA":
            {
                var owner = base.Owner;
                var st = base.CombatState;
                if (owner == null || st == null) return;
                for (int i = 0; i < 2; i++)
                {
                    var card = st.CreateCard(ModelDb.Card<TreasureParafright>(), owner);
                    if (card == null) continue;
                    if (IsUpgraded) DragonbornTreasure.UpgradeCard(card);
                    await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner);
                }
                break;
            }
            case "THIEVING_HOPPER":
            {
                // 能力在战斗结束时已被移除，因此实际发放在补丁里按玩家财宝状态标记处理；
                // 这里同时挂一个可见状态图标，让玩家看到本场结束后会获得药水与额外卡牌奖励。
                var hopperOwner = base.Owner;
                if (hopperOwner != null) DragonbornTreasure.For(hopperOwner).HopperRewardPending = true;
                await PowerCmd.Apply<TreasureHopperRewardPower>(ctx, me, 1, me, this, silent: true);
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
                await CreatureCmd.GainBlock(me, (IsUpgraded ? 6 : 4) + Bonus, ValueProp.Move, play);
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
                var p = await PowerCmd.Apply<TreasureNextTurnBlockPower>(ctx, me, 1, me, this, silent: true);
                p?.Configure((IsUpgraded ? 40 : 30) + Bonus);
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
                    await PowerCmd.Apply<WeakPower>(ctx, enemies, 1, me, this);
                await DrawAsync(ctx, 1);
                var owner = base.Owner;
                var st = base.CombatState;
                if (owner != null && st != null)
                {
                    var copy = st.CreateCard(ModelDb.Card<TreasureTwoTailedRat>(), owner);
                    if (copy != null)
                        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, owner);
                }
                break;
            }
            case "VANTOM":
                await PowerCmd.Apply<SlipperyPower>(ctx, me, IsUpgraded ? 9 : 6, me, this);
                break;
            case "VINE_SHAMBLER":
                await PowerCmd.Apply<TreasureAttackDiscountPower>(ctx, me, 1, me, this, silent: true);
                break;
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

    private async Task RegisterReturnFromExhaustAsync(PlayerChoiceContext ctx, Creature me, CardModel card)
    {
        if (card == null) return;
        var existing = me.GetPower<TreasureReturnFromExhaustPower>();
        if (existing != null)
        {
            existing.AddCard(card);
            return;
        }
        var p = await PowerCmd.Apply<TreasureReturnFromExhaustPower>(ctx, me, 1, me, this, silent: true);
        p?.AddCard(card);
    }

    private async Task SummonRobotMinionAsync(PlayerChoiceContext ctx, Creature me, string entry)
    {
        var state = base.CombatState;
        var player = base.Owner;
        if (state == null || player == null) return;
        MonsterModel model = entry switch
        {
            "STABBOT" => ModelDb.Monster<Stabbot>().ToMutable(),
            "ZAPBOT" => ModelDb.Monster<Zapbot>().ToMutable(),
            _ => ModelDb.Monster<Guardbot>().ToMutable()
        };
        // 只创建一次：PlayerCmd.AddPet 内部会设置 PetOwner 并调用 CreatureCmd.Add 加入战斗。
        // 不能先 CreatureCmd.Add 再 AddPet（会触发 “Creature is already in this combat” 异常导致出牌卡住）。
        Creature? creature = state.CreateCreature(model, CombatSide.Player, null);
        if (creature == null) return;
        try
        {
            await PlayerCmd.AddPet(creature, player);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("minion add failed: " + e.Message);
        }
        if (creature.CombatState == null || !state.ContainsCreature(creature)) return;
        await PowerCmd.Apply<TreasureRobotMinionPower>(ctx, creature, 1, me, this, silent: true);
        await PowerCmd.Apply<MinionPower>(ctx, creature, 1, me, this);
        AdjustRobotMinionVisuals(creature, player);
    }

    /// <summary>
    /// 仆从外观修正：
    /// 1) 水平翻转立绘，使其面向右侧的敌人（原版怪物立绘默认朝左）；
    /// 2) 放到龙裔右上方（前方），不遮挡龙裔立绘，多个机器人依次排开。
    /// </summary>
    private static void AdjustRobotMinionVisuals(Creature bot, Player player, bool retry = true)
    {
        try
        {
            var room = NCombatRoom.Instance;
            NCreature? botNode = room?.GetCreatureNode(bot);
            NCreature? playerNode = room?.GetCreatureNode(player.Creature);
            if (botNode == null) return;

            NCreatureVisuals? visuals = botNode.Visuals;
            if (visuals != null && visuals.Body != null)
            {
                if (visuals.Body.Scale.X > 0f)
                    visuals.Body.Scale = new Vector2(-visuals.Body.Scale.X, visuals.Body.Scale.Y);
                Node2D? phobia = visuals.GetNodeOrNull<Node2D>("%PhobiaModeVisuals");
                if (phobia != null && phobia.Scale.X > 0f)
                    phobia.Scale = new Vector2(-phobia.Scale.X, phobia.Scale.Y);
            }

            if (playerNode == null || botNode.Hitbox.Size.X <= 0f || playerNode.Hitbox.Size.X <= 0f)
            {
                if (retry) Callable.From(() => AdjustRobotMinionVisuals(bot, player, false)).CallDeferred();
                return;
            }

            float botW = botNode.Hitbox.Size.X;
            float botH = botNode.Hitbox.Size.Y;
            int index = player.PlayerCombatState?.Pets.Count(p => p != bot) ?? 0;
            // 目标：机器人左侧贴齐龙裔包围盒右侧再留 24 像素，底边略高于龙裔包围盒顶部
            float desiredLeft = playerNode.Hitbox.GlobalPosition.X + playerNode.Hitbox.Size.X + 24f + index * (botW + 12f);
            float desiredBottom = playerNode.Hitbox.GlobalPosition.Y - 6f - (index % 2) * (botH * 0.6f);
            Vector2 botLeft = botNode.Hitbox.GlobalPosition;
            float botBottom = botLeft.Y + botH;
            botNode.GlobalPosition += new Vector2(desiredLeft - botLeft.X, desiredBottom - botBottom);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("minion visual adjust failed: " + e.Message);
        }
    }

    private async Task GrantRandomZeroCostCardsAsync(PlayerChoiceContext ctx, int count)
    {
        var owner = base.Owner;
        var state = base.CombatState;
        if (owner == null || state == null || count <= 0) return;
        var pool = new List<CardModel>();
        try
        {
            pool.AddRange(ModelDb.CardPool<DragonbornCardPool>().AllCards);
            pool.AddRange(ModelDb.CardPool<ColorlessCardPool>().AllCards);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("zero-cost pool lookup failed: " + e.Message);
        }
        var candidates = pool
            .Where(c => c != null
                && !(c is MonsterTreasureCard)
                && !(c is TreasureHiveSting or TreasureRebirthCard or TreasureCeremonialCharge or TreasureSoulCall)
                && !(c is TreasureKnowledgeDrawOption or TreasureKnowledgeEnergyOption)
                && !(c is TreasureRobotOptionGuard or TreasureRobotOptionStab or TreasureRobotOptionZap)
                && c.Type is not (CardType.Status or CardType.Curse)
                && c.CanBeGeneratedInCombat
                && c.EnergyCost != null
                && c.EnergyCost.Canonical == 0)
            .GroupBy(c => c.Id.Entry)
            .Select(g => g.First())
            .ToList();
        if (candidates.Count == 0) return;
        var rng = owner.RunState?.Rng?.CombatCardGeneration;
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int idx = rng != null ? rng.NextInt(candidates.Count) : 0;
            var template = candidates[idx];
            candidates.RemoveAt(idx);
            var card = state.CreateCard(template, owner);
            if (card == null) continue;
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner);
        }
    }

    private async Task GrantRandomColorlessAsync(PlayerChoiceContext ctx, int count)
    {
        var owner = base.Owner;
        var state = base.CombatState;
        if (owner == null || state == null || count <= 0) return;
        var pool = new List<CardModel>();
        try
        {
            pool.AddRange(ModelDb.CardPool<ColorlessCardPool>().AllCards);
        }
        catch (Exception e)
        {
            ModEntry.Logger.Warn("colorless pool lookup failed: " + e.Message);
        }
        var candidates = pool
            .Where(c => c != null
                && c.Type is not (CardType.Status or CardType.Curse)
                && c.CanBeGeneratedInCombat)
            .GroupBy(c => c.Id.Entry)
            .Select(g => g.First())
            .ToList();
        if (candidates.Count == 0) return;
        var rng = owner.RunState?.Rng?.CombatCardGeneration;
        for (int i = 0; i < count && candidates.Count > 0; i++)
        {
            int idx = rng != null ? rng.NextInt(candidates.Count) : 0;
            var template = candidates[idx];
            candidates.RemoveAt(idx);
            var card = state.CreateCard(template, owner);
            if (card == null) continue;
            try { card.EnergyCost.SetThisTurnOrUntilPlayed(0); } catch { }
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, owner);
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

using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using DragonbornMod.Cards;
using DragonbornMod.Core;
using DragonbornMod.Pools;
using DragonbornMod.Relics;

namespace DragonbornMod.Characters;

/// <summary>龙裔：半龙人 → 半人半龙 → 红龙。</summary>
public sealed class Dragonborn : CharacterModel
{
    public override CharacterGender Gender => CharacterGender.Masculine;
    protected override CharacterModel? UnlocksAfterRunAs => null;
    public override Color NameColor => new Color("E0483C");
    public override int StartingHp => 75;
    public override int StartingGold => 99;

    public override CardPoolModel CardPool => ModelDb.CardPool<DragonbornCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<DragonbornRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<DragonbornPotionPool>();

    public override IEnumerable<CardModel> StartingDeck => new CardModel[]
    {
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornClawStrike>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornScaleDefend>(),
        ModelDb.Card<DragonbornBreath>(),
        ModelDb.Card<DragonbornGatherEnergy>()
    };

    public override IReadOnlyList<RelicModel> StartingRelics => new RelicModel[] { ModelDb.Relic<DragonbornBloodAmulet>() };

    public override float AttackAnimDelay => 0.15f;
    public override float CastAnimDelay => 0.25f;
    public override Color EnergyLabelOutlineColor => new Color("801212FF");
    public override Color DialogueColor => new Color("590700");
    public override VfxColor SpeechBubbleColor => VfxColor.Red;
    public override Color MapDrawingColor => new Color("CB282B");
    public override Color RemoteTargetingLineColor => new Color("E15847FF");
    public override Color RemoteTargetingLineOutline => new Color("801212FF");

    public override List<string> GetArchitectAttackVfx() => new List<string>
    {
        "vfx/vfx_attack_blunt",
        "vfx/vfx_attack_slash"
    };
}

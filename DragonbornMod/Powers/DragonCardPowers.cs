using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using DragonbornMod.Cards;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>龙血觉醒：每回合首次打出带灼烧词条（灼烧/龙炎构筑标签）的牌时，额外获得 Amount 点龙裔能量。</summary>
[BaseLib.Utils.Attributes.CustomID("BLOOD_AWAKENING_POWER")]
public sealed class BloodAwakeningPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    private bool _triggeredThisTurn;

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player && participants.Contains(Owner))
            _triggeredThisTurn = false;
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (_triggeredThisTurn) return;
        if (cardPlay.Player?.Creature != Owner) return;
        if (cardPlay.Card is not DragonCard dc || dc.Labels == DragonLabel.None) return;
        if ((dc.Labels & (DragonLabel.Burn | DragonLabel.DragonBlaze)) == 0) return;
        _triggeredThisTurn = true;
        Flash();
        await DragonbornRules.GainEnergyAsync(Owner, Amount, Owner, cardPlay.Card);
    }
}

/// <summary>龙血契约：每当变身时抽 2 张牌并获得 1 点能量（每层契约触发一次）。</summary>
[BaseLib.Utils.Attributes.CustomID("BLOOD_PACT_POWER")]
public sealed class BloodPactPower : DragonPower, ITransformListener
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public async Task OnTransformAsync(PlayerChoiceContext ctx, int newStage)
    {
        var player = Owner.Player;
        if (player == null) return;
        for (int i = 0; i < Amount; i++)
        {
            Flash();
            await CardPileCmd.Draw(ctx, 2, player);
            await PlayerCmd.GainEnergy(1, player);
        }
    }
}

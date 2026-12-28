using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Core;

namespace DragonbornMod.Cards;

/// <summary>
/// 让火焰焚烧一切：技能牌，稀有，1（0）费，消耗。
/// 将手牌、弃牌堆和抽牌堆中的所有状态牌与诅咒牌烧掉（消耗）；每烧掉1张，抽1张牌。[龙炎]
/// </summary>
[BaseLib.Utils.Attributes.CustomID("DRAGONBORN_INCINERATE_ALL")]
[BaseLib.Utils.Pool(typeof(DragonbornMod.Pools.DragonbornCardPool))]
public sealed class DragonbornIncinerateAll : DragonCard
{
    public override string ArtFile => "fire";
    public override DragonLabel Labels => DragonLabel.DragonBlaze;
    public override string PlaceholderArt => "blaze";
    public override IEnumerable<CardKeyword> CanonicalKeywords => new[] { CardKeyword.Exhaust };

    public DragonbornIncinerateAll() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self) { }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (base.Owner == null) return;
        var targets = new List<CardModel>();
        foreach (var pileType in new[] { PileType.Hand, PileType.Discard, PileType.Draw })
        {
            var pile = pileType.GetPile(base.Owner);
            if (pile == null) continue;
            foreach (var card in pile.Cards.ToList())
            {
                if (card == null) continue;
                if (card.Type == CardType.Status || card.Type == CardType.Curse)
                    targets.Add(card);
            }
        }

        int burned = 0;
        foreach (var card in targets)
        {
            try
            {
                if (card.Pile == null) continue;
                if (card.Pile.Type != PileType.Hand && card.Pile.Type != PileType.Discard && card.Pile.Type != PileType.Draw) continue;
                await CardCmd.Exhaust(choiceContext, card);
                burned++;
            }
            catch (Exception e)
            {
                Log.Warn("[DragonbornMod] incinerate all failed to exhaust " + card.Id.Entry + ": " + e.Message);
            }
        }

        Log.Info($"[DragonbornMod] incinerate all burned {burned} status/curse card(s).");
        if (burned > 0)
            await CardPileCmd.Draw(choiceContext, burned, base.Owner);
    }

    protected override void OnUpgrade()
        => base.EnergyCost.UpgradeBy(-1);
}

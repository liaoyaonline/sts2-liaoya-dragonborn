using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Core;

namespace DragonbornMod.Cards;

/// <summary>龙裔卡牌基类：提供占位卡图、构筑标签、关键词悬窗与常用辅助。</summary>
public abstract class DragonCard : CardModel
{
    protected DragonCard(int cost, CardType type, CardRarity rarity, TargetType target)
        : base(cost, type, rarity, target)
    {
    }

    /// <summary>构筑标签（蓄能/龙焰/变身/灼烧/飞行/财宝/红龙血脉）。</summary>
    public virtual DragonLabel Labels => DragonLabel.None;

    /// <summary>本卡的专属画作名（对应 art/cards/&lt;ArtFile&gt;.png）。</summary>
    public virtual string ArtFile => "claw";

    /// <summary>占位卡图（铁甲战士图集内的条目名，仅在缺图时）；画作加载失败时的回退。</summary>
    public virtual string PlaceholderArt => "anger";

    public override string PortraitPath => ImageHelper.GetImagePath("atlases/card_atlas.sprites/ironclad/" + PlaceholderArt + ".tres");
    public override string BetaPortraitPath => PortraitPath;

    protected bool IsRedDragonForm => base.Owner?.Creature is Creature c && DragonbornRules.GetStage(c) >= 2;

    protected static IHoverTip TipEnergy => new HoverTip(new LocString("card_keywords", "DRAGON_ENERGY.title"), new LocString("card_keywords", "DRAGON_ENERGY.description"));
    protected static IHoverTip TipBurn => new HoverTip(new LocString("card_keywords", "DRAGON_BURN.title"), new LocString("card_keywords", "DRAGON_BURN.description"));
    protected static IHoverTip TipFlight => new HoverTip(new LocString("card_keywords", "DRAGON_FLIGHT.title"), new LocString("card_keywords", "DRAGON_FLIGHT.description"));
    protected static IHoverTip TipTreasure => new HoverTip(new LocString("card_keywords", "DRAGON_TREASURE.title"), new LocString("card_keywords", "DRAGON_TREASURE.description"));

    protected Task AddDragonEnergyAsync(int amount)
    {
        var c = base.Owner?.Creature;
        if (c == null) return Task.CompletedTask;
        return DragonbornRules.GainEnergyAsync(c, amount, c, this);
    }

    protected async Task ApplyBurnFromCardAsync(Creature? target, int layers)
    {
        var me = base.Owner?.Creature;
        if (me == null || target == null) return;
        await DragonbornRules.ApplyBurnAsync(target, layers, me, Labels.HasFlag(DragonLabel.Burn), this);
    }

    /// <summary>阶段 1 起：攻击牌每次命中对目标施加 1 层灼烧。</summary>
    protected async Task ApplyStageBurnOnHitAsync(Creature? target, int hits = 1)
    {
        if (target == null || !target.IsAlive) return;
        var me = base.Owner?.Creature;
        if (me == null || DragonbornRules.GetStage(me) < 1) return;
        for (int i = 0; i < hits; i++)
        {
            if (!target.IsAlive) break;
            await DragonbornRules.ApplyBurnAsync(target, 1, me, fromTaggedCard: false, this);
        }
    }
}

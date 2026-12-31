using System.Collections.Generic;
using BaseLib.Abstracts;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using DragonbornMod.Core;
using DragonbornMod.Powers;

namespace DragonbornMod.Cards;

/// <summary>龙裔卡牌基类：提供占位卡图、构筑标签、关键词悬窗与常用辅助。</summary>
public abstract class DragonCard : CustomCardModel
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

    /// <summary>把卡牌自己声明的提示与描述里染色关键词（[gold]…[/gold]）对应的提示合并。</summary>
    protected IEnumerable<IHoverTip> WithAutoTips(IEnumerable<IHoverTip> declared)
        => DragonHoverTips.FromDescription(DragonHoverTips.RawDescription(this), declared);

    protected override IEnumerable<IHoverTip> ExtraHoverTips => WithAutoTips(Array.Empty<IHoverTip>());

    protected bool IsRedDragonForm => base.Owner?.Creature is Creature c && DragonbornRules.GetStage(c) >= 2;

    /// <summary>已变身（红龙魔或红龙，阶段 ≥ 1）。</summary>
    protected bool IsTransformed => base.Owner?.Creature is Creature tc && DragonbornRules.GetStage(tc) >= 1;

    /// <summary>获得临时血量（虚拟血量）。</summary>
    protected async Task GainTempHpAsync(int amount)
    {
        var me = base.Owner?.Creature;
        if (me == null || !me.IsAlive || amount <= 0) return;
        await PowerCmd.Apply<DragonTempHpPower>(DragonbornRules.Ctx(), me, amount, me, this, silent: true);
    }

    /// <summary>下个玩家回合开始时获得能量。</summary>
    protected async Task GrantNextTurnEnergyAsync(int amount)
    {
        var me = base.Owner?.Creature;
        if (me == null || !me.IsAlive || amount <= 0) return;
        await PowerCmd.Apply<DragonNextTurnEnergyPower>(DragonbornRules.Ctx(), me, amount, me, this, silent: true);
    }

    /// <summary>记录"本回合打出过带有灼烧效果的牌"（供余烬护盾判定）。</summary>
    protected async Task MarkBurnCardPlayedAsync()
    {
        var me = base.Owner?.Creature;
        if (me == null || !me.IsAlive) return;
        await PowerCmd.Apply<BurnPlayedThisTurnPower>(DragonbornRules.Ctx(), me, 1, me, this, silent: true);
    }

    protected bool BurnCardPlayedThisTurn => base.Owner?.Creature is Creature bc && bc.GetPowerAmount<BurnPlayedThisTurnPower>() > 0;

    protected bool TryGetMe(out Creature me)
    {
        Creature? c = base.Owner?.Creature;
        if (c != null && c.IsAlive)
        {
            me = c;
            return true;
        }
        me = null!;
        return false;
    }

    protected static IHoverTip TipEnergy => new HoverTip(new LocString("card_keywords", "DRAGON_ENERGY.title"), new LocString("card_keywords", "DRAGON_ENERGY.description"));
    protected static IHoverTip TipBurn => new HoverTip(new LocString("card_keywords", "DRAGON_BURN.title"), new LocString("card_keywords", "DRAGON_BURN.description"));
    protected static IHoverTip TipFlight => new HoverTip(new LocString("card_keywords", "DRAGON_FLIGHT.title"), new LocString("card_keywords", "DRAGON_FLIGHT.description"));
    protected static IHoverTip TipTreasure => new HoverTip(new LocString("card_keywords", "DRAGON_TREASURE.title"), new LocString("card_keywords", "DRAGON_TREASURE.description"));
    protected static IHoverTip TipScorch => new HoverTip(new LocString("powers", "DRAGON_SCORCH_POWER.title"), new LocString("powers", "DRAGON_SCORCH_POWER.description"));
    protected static IHoverTip TipBurst => new HoverTip(new LocString("powers", "DRAGON_BURST_POWER.title"), new LocString("powers", "DRAGON_BURST_POWER.description"));
    protected static IHoverTip TipPierce => new HoverTip(new LocString("powers", "DRAGON_PIERCE_POWER.title"), new LocString("powers", "DRAGON_PIERCE_POWER.description"));
    protected static IHoverTip TipDragonScale => new HoverTip(new LocString("powers", "DRAGON_SCALE_SHIELD_POWER.title"), new LocString("powers", "DRAGON_SCALE_SHIELD_POWER.description"));
    protected static IHoverTip TipTempHp => new HoverTip(new LocString("powers", "DRAGON_TEMP_HP_POWER.title"), new LocString("powers", "DRAGON_TEMP_HP_POWER.description"));
    protected static IHoverTip TipRitual => new HoverTip(new LocString("card_keywords", "DRAGON_ASCENSION_RITE.title"), new LocString("card_keywords", "DRAGON_ASCENSION_RITE.description"));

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

    /// <summary>阶段 1 起：攻击牌每次命中对目标施加灼烧（阶段1为1层，阶段2为2层）。</summary>
    protected async Task ApplyStageBurnOnHitAsync(Creature? target, int hits = 1)
    {
        if (target == null || !target.IsAlive) return;
        var me = base.Owner?.Creature;
        if (me == null) return;
        int stage = DragonbornRules.GetStage(me);
        if (stage < 1) return;
        int layersPerHit = stage >= 2 ? 2 : 1;
        for (int i = 0; i < hits; i++)
        {
            if (!target.IsAlive) break;
            await DragonbornRules.ApplyBurnAsync(target, layersPerHit, me, fromTaggedCard: false, this);
        }
    }
}

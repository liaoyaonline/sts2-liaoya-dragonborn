using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves.Runs;
using DragonbornMod.Cards;

namespace DragonbornMod.Core;

/// <summary>搜刮环节的财宝能量奖励：点击后增加顶部栏的财宝能量数字（类似金币，每房间只能领取一次）。</summary>
public sealed class TreasureEnergyReward : Reward
{
    private readonly int _amount;
    private readonly string _roomTag;

    public TreasureEnergyReward(Player player, int amount, string roomTag) : base(player)
    {
        _amount = amount;
        _roomTag = roomTag;
    }

    protected override RewardType RewardType => MegaCrit.Sts2.Core.Rewards.RewardType.None;
    public override int RewardsSetIndex => 90;
    public override bool IsPopulated => true;

    public override LocString Description
    {
        get
        {
            var loc = new LocString("dragonborn_rewards", "TREASURE_ENERGY");
            loc.Add("Amount", _amount);
            return loc;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            return new IHoverTip[]
            {
                new HoverTip(new LocString("card_keywords", "DRAGON_TREASURE_ENERGY.title"), new LocString("card_keywords", "DRAGON_TREASURE_ENERGY.description"))
            };
        }
    }

    public override Control? CreateIcon()
    {
        var tex = DragonArt.Load("ui/treasure_energy_icon");
        return MakeIcon(tex);
    }

    public override void Populate() { }
    public override void MarkContentAsSeen() { }

    protected override Task<bool> OnSelect()
    {
        if (Player == null) return Task.FromResult(false);
        bool ok = DragonbornTreasure.TryClaimEnergy(Player, _roomTag, _amount);
        if (ok)
        {
            DragonbornTreasure.MarkEnergyRewardClaimed(_roomTag);
            DragonbornHud.RefreshAll();
        }
        return Task.FromResult(ok);
    }

    public override SerializableReward ToSerializable()
    {
        // 原版存档不认识自定义奖励：写一个特殊占位金币值，读档后由 ModifyRewards 补丁按持久化记录重建。
        return new SerializableReward { RewardType = MegaCrit.Sts2.Core.Rewards.RewardType.Gold, GoldAmount = DragonbornTreasure.SerializedPlaceholderGold };
    }

    internal static Control MakeIcon(Texture2D? tex)
    {
        var rect = new TextureRect
        {
            Texture = tex,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return rect;
    }
}

/// <summary>搜刮环节的怪物财宝卡奖励：悬浮可看卡牌效果，点击花 3 点财宝能量存入藏宝库；能量不足时点击无效。</summary>
public sealed class TreasureCardReward : Reward
{
    private readonly string _cardEntry;
    private readonly string _roomTag;

    public TreasureCardReward(Player player, string cardEntry, string roomTag = "") : base(player)
    {
        _cardEntry = cardEntry;
        _roomTag = roomTag;
    }

    private CardModel? Card => DragonbornTreasure.GetCardModel(_cardEntry);

    protected override RewardType RewardType => MegaCrit.Sts2.Core.Rewards.RewardType.None;
    public override int RewardsSetIndex => 91;
    public override bool IsPopulated => true;

    public override LocString Description
    {
        get
        {
            var loc = new LocString("dragonborn_rewards", "TREASURE_CARD");
            loc.Add("CardName", DragonbornTreasure.GetCardTitle(_cardEntry));
            loc.Add("Cost", DragonbornTreasure.GetPurchaseCost(Player));
            return loc;
        }
    }

    // 参照原版单卡奖励（SpecialCardReward）：使用游戏自带单卡奖励图标 + 原生卡牌悬窗
    protected override string? IconPath => ImageHelper.GetImagePath("ui/reward_screen/reward_icon_special_card.png");

    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            try
            {
                var model = Card;
                if (model == null) return Array.Empty<IHoverTip>();
                return new IHoverTip[] { HoverTipFactory.FromCard(model) };
            }
            catch
            {
                return Array.Empty<IHoverTip>();
            }
        }
    }

    public override void Populate() { }
    public override void MarkContentAsSeen() { }

    protected override Task<bool> OnSelect()
    {
        if (Player == null) return Task.FromResult(false);
        DragonbornTreasure.EnsureForRun(Player.RunState);
        bool ok = DragonbornTreasure.TryPurchase(Player, _cardEntry);
        if (ok)
        {
            DragonbornTreasure.MarkCardRewardClaimed(_roomTag, _cardEntry);
            DragonbornHud.RefreshAll();
        }
        return Task.FromResult(ok);
    }

    public override SerializableReward ToSerializable()
    {
        // 原版存档不认识自定义奖励：写一个特殊占位金币值，读档后由 ModifyRewards 补丁按持久化记录重建。
        return new SerializableReward { RewardType = MegaCrit.Sts2.Core.Rewards.RewardType.Gold, GoldAmount = DragonbornTreasure.SerializedPlaceholderGold };
    }
}

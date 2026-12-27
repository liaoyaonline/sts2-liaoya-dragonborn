using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using DragonbornMod.Core;

namespace DragonbornMod.Powers;

/// <summary>贪婪之龙：每回合开始时，从财宝堆随机获得 Amount 张财宝卡加入手牌。</summary>
[BaseLib.Utils.Attributes.CustomID("EXPAND_LEGION_POWER")]
public sealed class ExpandLegionPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "crimson_mantle";

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player || !participants.Contains(Owner)) return;
        if (Amount <= 0 || !Owner.IsAlive) return;
        var player = Owner.Player;
        if (player == null) return;
        var treasure = DragonbornTreasure.For(player);
        if (treasure.Heap.Count == 0) return;
        Flash();
        await treasure.GainRandomAsync(Owner, DragonbornRules.Ctx(), Amount);
    }
}

/// <summary>龙之宝库：财宝卡效果数值 +Amount（伤害/格挡/灼烧/龙能/虚弱）。</summary>
[BaseLib.Utils.Attributes.CustomID("DRAGON_VAULT_POWER")]
public sealed class DragonVaultPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "dark_embrace";
}

/// <summary>红龙宝库：每当你从宝库获得财宝卡时，额外随机获得 1 张。</summary>
[BaseLib.Utils.Attributes.CustomID("LEGION_OVERLORD_POWER")]
public sealed class LegionOverlordPower : DragonPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override string PlaceholderIcon => "demon_form";

    public override int DisplayAmount => Amount;
}

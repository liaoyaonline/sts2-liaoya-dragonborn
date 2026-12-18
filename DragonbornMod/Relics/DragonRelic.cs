using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;

namespace DragonbornMod.Relics;

/// <summary>龙裔遗物基类：占位图标均指向铁甲战士的「燃烧之血」。</summary>
public abstract class DragonRelic : RelicModel
{
    public override string PackedIconPath => ImageHelper.GetImagePath("atlases/relic_atlas.sprites/burning_blood.tres");
    protected override string PackedIconOutlinePath => ImageHelper.GetImagePath("atlases/relic_outline_atlas.sprites/burning_blood.tres");
    protected override string BigIconPath => ImageHelper.GetImagePath("relics/burning_blood.png");
}

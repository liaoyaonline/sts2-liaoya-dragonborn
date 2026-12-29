namespace DragonbornMod.Core;

/// <summary>龙裔当前形态下应使用的格挡光盾与格挡条外观。</summary>
internal enum DragonbornBlockLook
{
    /// <summary>原版蓝盾与蓝色格挡条。</summary>
    Vanilla,
    /// <summary>龙裔自定义熔岩盾与熔岩格挡条皮肤。</summary>
    Lava
}

/// <summary>把“格挡皮肤总开关 + 当前形态”统一换算成格挡表现，供特效、血条和动作共用。</summary>
internal static class DragonbornBlockStyle
{
    public static DragonbornBlockLook Resolve(int stage)
    {
        if (!DragonbornSettings.BlockSkinEnabled) return DragonbornBlockLook.Vanilla;
        return stage == 2 ? DragonbornBlockLook.Lava : DragonbornBlockLook.Vanilla;
    }
}

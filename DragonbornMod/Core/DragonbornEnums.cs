using System;

namespace DragonbornMod.Core;

[Flags]
public enum DragonLabel
{
    None = 0,
    Charge = 1 << 0,
    DragonFlame = 1 << 1,
    Transform = 1 << 2,
    Burn = 1 << 3,
    Flight = 1 << 4,
    Treasure = 1 << 5,
    RedDragonBlood = 1 << 6,
    DragonBlaze = 1 << 7
}

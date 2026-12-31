#!/usr/bin/env python3
"""把 art/potions 与 art/relics 下的 PNG 转成 Godot 4.5 CompressedTexture2D (.ctex, 未压缩 RGBA8)。

生成的 .ctex 放进 pckbuild/content/images/{potions,relics}/dragonborn/，
由 godot-pck/v1 打包成 DragonbornMod.pck（挂载到 res://）。
BaseLib 的 CustomPotionModel.CustomPackedImagePath 等与 RelicModel 的图标路径覆盖
指向这些 res:// 资源。

.ctex 布局（Godot 4.5 compressed_texture.cpp）：
  0  "GST2"
  4  u32 版本 = 1
  8  u32 原始宽
  12 u32 原始高
  16 u32 flags = 0
  20 u32 mipmap_limit = 0
  24 12 字节保留 0
  36 u32 data_format = 0 (DATA_FORMAT_IMAGE)
  40 u16 宽
  42 u16 高
  44 u32 mipmaps = 0
  48 u32 Image::Format = 5 (FORMAT_RGBA8)
  52 RGBA8 像素数据 (width*height*4)

用法：python3 scripts/gen_pck_art_assets.py
"""
from __future__ import annotations

import pathlib
import struct

from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parent.parent
PCK_CONTENT = ROOT / "pckbuild" / "content" / "images"

POTIONS = [
    "dragonborn_blood_potion",
    "dragonborn_flame_potion",
    "dragonborn_wing_potion",
    "dragonborn_greed_potion",
]
RELICS = [
    "dragonborn_alchemist_blood_vial",
    "dragonborn_ancient_dragon_soul",
    "dragonborn_blood_amulet",
    "dragonborn_ember_box",
    "dragonborn_everburning_brazier",
    "dragonborn_immortal_ember",
    "dragonborn_red_dragon_heart",
    "dragonborn_sky_wing",
    "dragonborn_spoils_throne",
    "dragonborn_taming_collar",
    "dragonborn_wind_feather_cloak",
]
FORMAT_RGBA8 = 5
DATA_FORMAT_IMAGE = 0
HEADER_SIZE = 52


def to_ctex(png_path: pathlib.Path) -> bytes:
    im = Image.open(png_path).convert("RGBA")
    w, h = im.size
    raw = im.tobytes()
    if len(raw) != w * h * 4:
        raise ValueError(f"{png_path}: unexpected pixel size")
    # 显式按字段拼接，避免结构体对齐歧义
    buf = bytearray()
    buf += b"GST2"
    buf += struct.pack("<I", 1)
    buf += struct.pack("<I", w)
    buf += struct.pack("<I", h)
    buf += struct.pack("<I", 0)
    buf += struct.pack("<I", 0)
    buf += b"\x00" * 12
    buf += struct.pack("<I", DATA_FORMAT_IMAGE)
    buf += struct.pack("<H", w)
    buf += struct.pack("<H", h)
    buf += struct.pack("<I", 0)              # mipmaps
    buf += struct.pack("<I", FORMAT_RGBA8)
    assert len(buf) == HEADER_SIZE, len(buf)
    buf += raw
    return bytes(buf)


def generate(kind: str, names: list[str]) -> int:
    src_dir = ROOT / "DragonbornMod" / "art" / kind
    out_dir = PCK_CONTENT / kind / "dragonborn"
    out_dir.mkdir(parents=True, exist_ok=True)
    count = 0
    for name in names:
        for suffix in ("", "_outline"):
            src = src_dir / f"{name}{suffix}.png"
            if not src.is_file():
                raise SystemExit(f"missing source png: {src}")
            data = to_ctex(src)
            dst = out_dir / f"{name}{suffix}.ctex"
            dst.write_bytes(data)
            print(f"{dst.relative_to(ROOT)}  {len(data)} bytes")
            count += 1
    return count


def main() -> int:
    total = generate("potions", POTIONS) + generate("relics", RELICS)
    print(f"written {total} ctex")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

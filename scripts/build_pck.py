#!/usr/bin/env python3
"""Build StSValoMod.pck (Godot 4.5.1 PCK v2) with valid GST2 WebP .ctex textures."""
from __future__ import annotations

import hashlib
import io
import struct
import sys
from pathlib import Path

from PIL import Image

PCK_MAGIC = 0x43504447  # "GDPC"
PCK_FORMAT_VERSION = 2
GODOT_MAJOR, GODOT_MINOR, GODOT_PATCH = 4, 5, 1
PCK_FLAGS = 0
PCK_ALIGNMENT = 32

# Matches BaseLib v3.4.10 Godot 4.5.1 GST2 header flags (0x0d000000 little-endian bytes 00 00 00 0d)
GST2_FLAGS = 0x0D000000
DATA_FORMAT_WEBP = 2
PIXEL_FORMAT_RGBA8 = 5

ROOT = Path(__file__).resolve().parent.parent
SRC_DIR = ROOT / "StSValoMod"
BASE_PREFIX = "StSValoMod/"
DEFAULT_OUT = Path("/home/sota411/.local/share/Steam/steamapps/common/Slay the Spire 2/mods/StSValoMod/StSValoMod.pck")


def _pad_path(path_str: str) -> bytes:
    raw = path_str.encode("utf-8")
    # Godot PCK v2 pads path length to a multiple of 4 bytes with null bytes
    pad = (4 - (len(raw) % 4)) % 4
    if pad == 0:
        pad = 4
    return raw + b"\x00" * pad


def png_to_ctex_webp(png_path: Path) -> bytes:
    im = Image.open(png_path)
    if im.mode not in ("RGB", "RGBA"):
        im = im.convert("RGBA")
    width, height = im.size

    buf = io.BytesIO()
    im.save(buf, format="WEBP", lossless=True, method=4)
    webp_bytes = buf.getvalue()
    if webp_bytes[:4] != b"RIFF":
        raise ValueError(f"Unexpected WebP header for {png_path}: {webp_bytes[:8]!r}")

    header = struct.pack("<4sIIII", b"GST2", 1, width, height, GST2_FLAGS)
    header += struct.pack("<i", -1)  # mipmap limit
    header += b"\x00" * 12  # 3 reserved uint32s

    img_header = struct.pack(
        "<IHHII",
        DATA_FORMAT_WEBP,
        width & 0xFFFF,
        height & 0xFFFF,
        0,  # mipmap count (base only)
        PIXEL_FORMAT_RGBA8,
    )
    chunk = struct.pack("<I", len(webp_bytes)) + webp_bytes
    return header + img_header + chunk


def make_import_file(ctex_pck_path: str, original_pck_path: str) -> bytes:
    uid_hash = hashlib.md5(original_pck_path.encode("utf-8")).hexdigest()[:12]
    text = (
        "[remap]\n\n"
        'importer="texture"\n'
        'type="CompressedTexture2D"\n'
        f'uid="uid://{uid_hash}"\n'
        f'path="res://{ctex_pck_path}"\n'
        "metadata={\n"
        '"vram_texture": false\n'
        "}\n"
    )
    return text.encode("utf-8")


def build_pck(src_dir: Path, output_path: Path, base_prefix: str = BASE_PREFIX) -> None:
    entries: list[tuple[str, bytes]] = []
    textures = 0
    others = 0

    for fp in sorted(src_dir.rglob("*")):
        if not fp.is_file():
            continue
        rel = fp.relative_to(src_dir).as_posix()
        pck_path = base_prefix + rel

        if fp.suffix.lower() == ".png":
            ctex_data = png_to_ctex_webp(fp)
            digest = hashlib.md5(pck_path.encode("utf-8")).hexdigest()[:8]
            ctex_pck_path = f".godot/imported/{fp.stem}.png-{digest}.ctex"
            entries.append((ctex_pck_path, ctex_data))
            entries.append((pck_path + ".import", make_import_file(ctex_pck_path, pck_path)))
            entries.append((pck_path, fp.read_bytes()))
            textures += 1
        else:
            entries.append((pck_path, fp.read_bytes()))
            others += 1

    output_path.parent.mkdir(parents=True, exist_ok=True)
    with open(output_path, "wb") as f:
        f.write(struct.pack("<IIIIIIQ", PCK_MAGIC, PCK_FORMAT_VERSION, GODOT_MAJOR, GODOT_MINOR, GODOT_PATCH, PCK_FLAGS, 0))
        f.write(b"\x00" * 64)  # reserved header bytes
        f.write(struct.pack("<I", len(entries)))

        padded_paths: list[bytes] = []
        dir_positions: list[int] = []
        for pck_path, data in entries:
            pp = _pad_path(pck_path)
            padded_paths.append(pp)
            dir_positions.append(f.tell())
            f.write(struct.pack("<I", len(pp)))
            f.write(pp)
            f.write(struct.pack("<QQ", 0, len(data)))  # offset placeholder, size
            f.write(hashlib.md5(data).digest())
            f.write(struct.pack("<I", 0))  # flags

        # Align file_base
        pos = f.tell()
        pad = (PCK_ALIGNMENT - (pos % PCK_ALIGNMENT)) % PCK_ALIGNMENT
        if pad:
            f.write(b"\x00" * pad)
        file_base = f.tell()

        offsets: list[int] = []
        for _, data in entries:
            pos = f.tell()
            pad = (PCK_ALIGNMENT - (pos % PCK_ALIGNMENT)) % PCK_ALIGNMENT
            if pad:
                f.write(b"\x00" * pad)
            offsets.append(f.tell() - file_base)
            f.write(data)

        for i, off in enumerate(offsets):
            f.seek(dir_positions[i] + 4 + len(padded_paths[i]))
            f.write(struct.pack("<Q", off))

        f.seek(24)
        f.write(struct.pack("<Q", file_base))

    size = output_path.stat().st_size
    print(f"OK: built {output_path} ({textures} textures, {others} other files, {len(entries)} total entries, {size:,} bytes)")


if __name__ == "__main__":
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT_OUT
    build_pck(SRC_DIR, out)

#!/usr/bin/env python3
"""Sync SpringWater icons from log/spring_water_logo.svg.

Mac: Icon Composer vector only (AppIcon.icon/Assets/mark.svg).
  - No background in the SVG (fill is in icon.json).
  - No mark.png (a raster companion makes Dock prefer soft bitmaps).
  - No AppIcon.appiconset (same problem).

Windows: win/SpringWater/Resources/SpringWater.ico (raster is fine there).
"""

from __future__ import annotations

import re
import subprocess
import tempfile
from pathlib import Path

from PIL import Image, ImageDraw

REPO = Path(__file__).resolve().parents[2]
SOURCE_SVG = REPO / "log" / "spring_water_logo.svg"
ICON_DIR = REPO / "mac" / "SpringWaterMac" / "AppIcon.icon" / "Assets"
WINDOWS_ICO = REPO / "win" / "SpringWater" / "Resources" / "SpringWater.ico"

CANVAS = 1024
CORNER = 112 / 512


def foreground_mark_svg(logo_text: str) -> str:
    """Build a 1024 transparent foreground SVG (drop + rings + book only)."""
    # Strip the background rect from the logo; keep the rest inside scale(2).
    body = logo_text
    body = re.sub(
        r"\s*<!-- App Icon Background Rounded Square -->\s*"
        r"<rect width=\"512\" height=\"512\"[^/]*/>\s*",
        "\n",
        body,
        count=1,
    )
    # Also handle a rect without the comment.
    body = re.sub(
        r"\s*<rect width=\"512\" height=\"512\"[^/]*/>\s*",
        "\n",
        body,
        count=1,
    )
    # Drop bgGrad if unused; keep dropGrad.
    body = re.sub(
        r"\s*<!-- Background Gradient -->\s*"
        r"<linearGradient id=\"bgGrad\"[\s\S]*?</linearGradient>\s*",
        "\n",
        body,
        count=1,
    )
    # Extract defs + artwork between defs end and svg end.
    m = re.search(r"(<defs>[\s\S]*?</defs>)([\s\S]*)</svg>", body)
    if not m:
        raise SystemExit("could not parse logo svg")
    defs, art = m.group(1), m.group(2).strip()
    return (
        '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1024 1024">\n'
        f"  {defs}\n"
        '  <g transform="scale(2)">\n'
        f"    {art}\n"
        "  </g>\n"
        "</svg>\n"
    )


def quicklook_png(svg_path: Path, size: int) -> Image.Image:
    with tempfile.TemporaryDirectory() as tmp:
        subprocess.run(
            ["qlmanage", "-t", "-s", str(size), "-o", tmp, str(svg_path)],
            check=True,
            stdout=subprocess.DEVNULL,
            stderr=subprocess.DEVNULL,
        )
        out = next(Path(tmp).glob("*.png"))
        return Image.open(out).convert("RGBA")


def apply_round_mask(square: Image.Image) -> Image.Image:
    size = square.size[0]
    art = square.copy()
    scale = 4
    mask = Image.new("L", (size * scale, size * scale), 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        (0, 0, size * scale - 1, size * scale - 1),
        radius=int(size * scale * CORNER),
        fill=255,
    )
    mask = mask.resize((size, size), Image.Resampling.LANCZOS)
    art.putalpha(mask)
    return art


def write_windows_ico() -> None:
    """Raster ICO from the full logo SVG (with background)."""
    with tempfile.TemporaryDirectory() as tmp:
        text = SOURCE_SVG.read_text(encoding="utf-8")
        text = re.sub(r'width="100%" height="100%"', f'width="{CANVAS}" height="{CANVAS}"', text, count=1)
        text = re.sub(r'(<rect width="512" height="512") rx="\d+"', r"\1", text, count=1)
        path = Path(tmp) / "logo.svg"
        path.write_text(text, encoding="utf-8")
        rounded = apply_round_mask(quicklook_png(path, CANVAS))
        sizes = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
        WINDOWS_ICO.parent.mkdir(parents=True, exist_ok=True)
        master = rounded.resize((256, 256), Image.Resampling.LANCZOS)
        master.save(WINDOWS_ICO, format="ICO", sizes=sizes)
        print(f"wrote {WINDOWS_ICO.relative_to(REPO)}")


def main() -> None:
    logo = SOURCE_SVG.read_text(encoding="utf-8")
    ICON_DIR.mkdir(parents=True, exist_ok=True)
    (ICON_DIR / "mark.svg").write_text(foreground_mark_svg(logo), encoding="utf-8")
    png = ICON_DIR / "mark.png"
    if png.exists():
        png.unlink()
        print(f"removed {png.relative_to(REPO)}")
    print(f"wrote {(ICON_DIR / 'mark.svg').relative_to(REPO)}")

    appiconset = REPO / "mac" / "SpringWaterMac" / "Assets.xcassets" / "AppIcon.appiconset"
    if appiconset.exists():
        print(f"WARNING: remove {appiconset.relative_to(REPO)} (raster conflicts with vector icon)")

    write_windows_ico()


if __name__ == "__main__":
    main()

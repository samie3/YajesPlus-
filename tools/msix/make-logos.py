#!/usr/bin/env python3
"""Generates the MSIX / Microsoft Store logos in Installer/msix/Assets from app.ico (the 256 px frame).

Run from the repo root after the app icon changes:  python tools/msix/make-logos.py
Needs Pillow (pip install pillow). The PNGs are committed so the Windows build does not need Pillow.
"""
import os
import sys
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, "Installer", "msix", "Assets")


def icon():
    ico = Image.open(os.path.join(ROOT, "app.ico"))
    ico.size = max(ico.ico.sizes())
    return ico.convert("RGBA")


def canvas(src, width, height, fill):
    """The icon at `fill` of the shorter side, centred on a transparent width x height image."""
    side = max(1, round(min(width, height) * fill))
    art = src.resize((side, side), Image.LANCZOS)
    out = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    out.paste(art, ((width - side) // 2, (height - side) // 2), art)
    return out


def main():
    src = icon()
    os.makedirs(OUT, exist_ok=True)
    plan = {
        "StoreLogo.png": (50, 50, 1.0),
        "Square44x44Logo.png": (44, 44, 1.0),
        "Square71x71Logo.png": (71, 71, 0.8),
        "Square150x150Logo.png": (150, 150, 0.66),
        "Square310x310Logo.png": (310, 310, 0.66),
        "Wide310x150Logo.png": (310, 150, 0.66),
    }
    for size in (16, 24, 32, 48, 256):
        plan["Square44x44Logo.targetsize-%d.png" % size] = (size, size, 1.0)
        plan["Square44x44Logo.targetsize-%d_altform-unplated.png" % size] = (size, size, 1.0)
    for name, (w, h, fill) in sorted(plan.items()):
        canvas(src, w, h, fill).save(os.path.join(OUT, name), optimize=True)
        print("%-55s %dx%d" % (name, w, h))
    return 0


if __name__ == "__main__":
    sys.exit(main())

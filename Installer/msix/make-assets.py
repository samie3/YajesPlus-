"""Renders the Microsoft Store / MSIX logo assets from docs/brand/*.svg.

Run from the repository root:  python Installer/msix/make-assets.py
Needs: pip install cairosvg pillow. The PNGs are committed, so CI does not run this.
Large tiles use yajes-logo.svg; 48 px and smaller use yajes-logo-small.svg (thicker strokes stay legible).
"""
import io
import os
import sys

import cairosvg
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
BRAND = os.path.join(ROOT, "docs", "brand")
OUT = os.path.join(ROOT, "Installer", "msix", "Assets")
SCALES = (100, 125, 150, 200, 400)


def render(svg_name, size):
    png = cairosvg.svg2png(url=os.path.join(BRAND, svg_name), output_width=size, output_height=size)
    return Image.open(io.BytesIO(png)).convert("RGBA")


def logo(size):
    return render("yajes-logo-small.svg" if size <= 48 else "yajes-logo.svg", size)


def square(name, base, fill=0.8):
    """Square tile: the logo centred, taking `fill` of the edge, transparent around it."""
    for scale in SCALES:
        edge = round(base * scale / 100)
        inner = max(1, round(edge * fill))
        canvas = Image.new("RGBA", (edge, edge), (0, 0, 0, 0))
        canvas.alpha_composite(logo(inner), ((edge - inner) // 2, (edge - inner) // 2))
        canvas.save(os.path.join(OUT, "%s.scale-%d.png" % (name, scale)))


def wide(name, width, height, fill=0.7):
    for scale in SCALES:
        w, h = round(width * scale / 100), round(height * scale / 100)
        inner = max(1, round(h * fill))
        canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        canvas.alpha_composite(logo(inner), ((w - inner) // 2, (h - inner) // 2))
        canvas.save(os.path.join(OUT, "%s.scale-%d.png" % (name, scale)))


def targetsizes(name):
    # Taskbar / Start list / file icons. "altform-unplated" (and lightunplated) are shown without a plate.
    for size in (16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256):
        img = logo(size)
        for suffix in ("", "_altform-unplated", "_altform-lightunplated"):
            img.save(os.path.join(OUT, "%s.targetsize-%d%s.png" % (name, size, suffix)))


def main():
    os.makedirs(OUT, exist_ok=True)
    for f in os.listdir(OUT):
        if f.endswith(".png"):
            os.remove(os.path.join(OUT, f))
    square("Square44x44Logo", 44, fill=1.0)
    targetsizes("Square44x44Logo")
    square("Square71x71Logo", 71, fill=0.75)
    square("Square150x150Logo", 150, fill=0.66)
    square("Square310x310Logo", 310, fill=0.66)
    square("StoreLogo", 50, fill=1.0)
    wide("Wide310x150Logo", 310, 150)
    wide("SplashScreen", 620, 300, fill=0.6)
    print("Wrote %d files to %s" % (len([f for f in os.listdir(OUT) if f.endswith('.png')]), OUT))


if __name__ == "__main__":
    sys.exit(main())

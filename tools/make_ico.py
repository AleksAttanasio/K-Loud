"""Genera desktop/packaging/windows/k-loud.ico: il logo di docs/assets/logo.svg
(quattro cursori di un mixer su fondo scuro), come make-icon.swift per macOS.
Uso: python tools/make_ico.py   (richiede Pillow)"""
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "desktop" / "packaging" / "windows" / "k-loud.ico"


def render(px: int) -> Image.Image:
    scale = 8  # supersampling per bordi morbidi
    s = px * scale
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    u = s / 32
    d.rounded_rectangle([0, 0, s - 1, s - 1], radius=7 * u, fill=(0x16, 0x16, 0x16, 255))
    for x in (7, 13, 19, 25):
        d.line([(x * u, 6 * u), (x * u, 26 * u)], fill=(0x5A, 0x5A, 0x5A, 255), width=max(1, round(2 * u)))
    for x, y in ((5, 18), (11, 9), (17, 14), (23, 6)):
        d.rounded_rectangle([x * u, y * u, (x + 5) * u, (y + 4) * u], radius=u, fill=(0xFF, 0x6B, 0x00, 255))
    return img.resize((px, px), Image.LANCZOS)


if __name__ == "__main__":
    sizes = [16, 24, 32, 48, 64, 128, 256]
    render(256).save(OUT, sizes=[(n, n) for n in sizes])
    print(f"Creato {OUT}")

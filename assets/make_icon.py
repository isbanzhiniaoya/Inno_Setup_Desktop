"""Render the original Inno Setup Desktop application icon.

The drawing is done at 2x supersampling, then reduced to individual sizes for
the multi-resolution Windows .ico. Requires Pillow and NumPy.
"""

from __future__ import annotations

import os
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


BASE = 1024
SCALE = 2
SIZE = BASE * SCALE
HERE = Path(__file__).resolve().parent


def s(value: float) -> int:
    return int(round(value * SCALE))


def box(values: list[float]) -> tuple[int, int, int, int]:
    return tuple(s(v) for v in values)  # type: ignore[return-value]


def vertical_gradient(top: tuple[int, int, int], bottom: tuple[int, int, int]) -> Image.Image:
    y = np.linspace(0.0, 1.0, SIZE, dtype=np.float32)[:, None, None]
    top_color = np.array(top, dtype=np.float32)[None, None, :]
    bottom_color = np.array(bottom, dtype=np.float32)[None, None, :]
    array = top_color * (1.0 - y) + bottom_color * y
    array = np.repeat(array, SIZE, axis=1).clip(0, 255).astype(np.uint8)
    return Image.fromarray(array, "RGB").convert("RGBA")


def rounded_mask(radius: float) -> Image.Image:
    mask = Image.new("L", (SIZE, SIZE), 0)
    ImageDraw.Draw(mask).rounded_rectangle(box([36, 36, 988, 988]), radius=s(radius), fill=255)
    return mask


def add_glow(canvas: Image.Image) -> None:
    glow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse(box([-40, -120, 690, 600]), fill=(78, 132, 192, 72))
    gd.ellipse(box([590, 520, 1120, 1100]), fill=(34, 180, 150, 36))
    glow = glow.filter(ImageFilter.GaussianBlur(s(110)))
    canvas.alpha_composite(Image.composite(glow, Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0)), rounded_mask(222)))


def make_tray() -> Image.Image:
    tray = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    td = ImageDraw.Draw(tray)
    # A broad, bright open tray. The center is punched out so the navy
    # background remains visible inside the opening.
    td.rounded_rectangle(box([204, 540, 820, 856]), radius=s(118), fill=(250, 253, 255, 255))
    td.rounded_rectangle(box([286, 432, 738, 706]), radius=s(80), fill=(0, 0, 0, 0))

    # Soft blue shading on the lower right rim gives the flat icon some depth.
    shade = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    sd.rounded_rectangle(box([204, 540, 820, 856]), radius=s(118), outline=(96, 139, 178, 105), width=s(10))
    shade = shade.filter(ImageFilter.GaussianBlur(s(5)))
    # Keep the shade only where the white tray is solid.
    shade.putalpha(Image.composite(shade.getchannel("A"), Image.new("L", (SIZE, SIZE), 0), tray.getchannel("A")))
    tray.alpha_composite(shade)
    return tray


def make_arrow_mask() -> Image.Image:
    mask = Image.new("L", (SIZE, SIZE), 0)
    md = ImageDraw.Draw(mask)
    # Rounded shaft.
    md.rounded_rectangle(box([444, 166, 580, 565]), radius=s(38), fill=255)
    # Broad downward arrow head, passing into the tray opening.
    tip = (512, 758)
    left = (300, 482)
    right = (724, 482)
    md.polygon(
        [(s(444), s(458)), (s(580), s(458)), (s(724), s(482)), (s(tip[0]), s(tip[1])), (s(left[0]), s(left[1]))],
        fill=255,
    )
    return mask


def make_arrow() -> tuple[Image.Image, Image.Image]:
    mask = make_arrow_mask()
    gradient = vertical_gradient((104, 247, 201), (16, 190, 146))
    arrow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    arrow.paste(gradient, (0, 0), mask)

    # A gentle highlight along the left half of the shaft.
    highlight = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    hd = ImageDraw.Draw(highlight)
    hd.rounded_rectangle(box([464, 190, 490, 442]), radius=s(12), fill=(225, 255, 243, 70))
    highlight.putalpha(Image.composite(highlight.getchannel("A"), Image.new("L", (SIZE, SIZE), 0), mask))
    arrow.alpha_composite(highlight)

    # Soft drop shadow, mainly noticeable where the tip overlaps the tray rim.
    shadow_alpha = mask.filter(ImageFilter.GaussianBlur(s(17)))
    shadow = Image.new("RGBA", (SIZE, SIZE), (0, 14, 30, 0))
    shadow.putalpha(shadow_alpha.point(lambda p: int(p * 0.26)))
    return shadow, arrow


def main() -> None:
    canvas = vertical_gradient((34, 69, 112), (11, 29, 55))

    # Clip the decoration to the rounded tile.
    rounded = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    rounded.paste(canvas, (0, 0), rounded_mask(224))

    # Subtle top sheen.
    sheen = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    sh = ImageDraw.Draw(sheen)
    sh.arc(box([72, 48, 1080, 800]), start=208, end=340, fill=(159, 207, 255, 46), width=s(16))
    sheen = sheen.filter(ImageFilter.GaussianBlur(s(12)))
    sheen.putalpha(Image.composite(sheen.getchannel("A"), Image.new("L", (SIZE, SIZE), 0), rounded_mask(224)))
    rounded.alpha_composite(sheen)
    add_glow(rounded)

    # Rounded inner rim.
    rim = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    ImageDraw.Draw(rim).rounded_rectangle(box([45, 45, 979, 979]), radius=s(218), outline=(134, 177, 221, 110), width=s(7))
    rim.putalpha(Image.composite(rim.getchannel("A"), Image.new("L", (SIZE, SIZE), 0), rounded_mask(224)))
    rounded.alpha_composite(rim)

    tray = make_tray()
    shadow, arrow = make_arrow()

    # Shadow only under the arrow, then tray, then the arrow on top.
    arrow_shadow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    arrow_shadow.alpha_composite(shadow, dest=(0, s(12)))
    rounded.alpha_composite(arrow_shadow)
    rounded.alpha_composite(tray)
    rounded.alpha_composite(arrow)

    # Small white sparkle accent near the upper-left corner of the arrow.
    accent = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    ad = ImageDraw.Draw(accent)
    ad.ellipse(box([218, 264, 240, 286]), fill=(220, 247, 255, 220))
    ad.ellipse(box([264, 214, 278, 228]), fill=(160, 207, 246, 190))
    accent = accent.filter(ImageFilter.GaussianBlur(s(1)))
    rounded.alpha_composite(accent)

    # Downsample from the supersampled master.
    master = rounded.resize((512, 512), Image.Resampling.LANCZOS)
    master.save(HERE / "app-icon.png")

    ico_sizes = [(256, 256), (128, 128), (64, 64), (48, 48), (40, 40), (32, 32), (24, 24), (20, 20), (16, 16)]
    ico_frames = [master.resize(size, Image.Resampling.LANCZOS) for size in ico_sizes]
    ico_frames[0].save(
        HERE / "app.ico",
        format="ICO",
        sizes=ico_sizes,
        append_images=ico_frames[1:],
        bitmap_format="bmp",
    )

    # A few small-size previews on light and dark strips for visual review.
    sheet = Image.new("RGB", (600, 140), (240, 244, 248))
    ds = ImageDraw.Draw(sheet)
    ds.rectangle([0, 70, 600, 139], fill=(24, 36, 52))
    x = 24
    for size in (16, 24, 32, 48, 64):
        frame = master.resize((size, size), Image.Resampling.LANCZOS)
        sheet.paste(frame, (x, 35 - size // 2), frame)
        sheet.paste(frame, (x, 105 - size // 2), frame)
        x += size + 30
    sheet.save(HERE / "icon-size-preview.png")


if __name__ == "__main__":
    main()

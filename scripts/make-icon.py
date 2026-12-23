#!/usr/bin/env python3
"""Draws the app's icon from the same two things the program draws it from.

The mark in the title bar is a rounded square in the app's accent colour with a white Arabic dal in it, drawn by the
page's own CSS (`.mark` in ui/app.css). The .ico beside the program was not that: it was a stock dark square with three
bars on it, so the window, the taskbar, the tray, the Start Menu shortcut, the desktop shortcut and the installer's own
title bar all showed a picture of some other program. Bilal caught it in a screenshot.

So the icon is generated here from the same numbers: the accent colour, the corner radius and the letter, at every size
Windows asks for. Run it when either the colour or the mark changes:

    python3 scripts/make-icon.py

It writes src/Dastur.App/dastur.ico, which is what the app, the Inno Setup installer and the MSI all point at.
"""

import glob
import sys
from PIL import Image, ImageDraw, ImageFont

# The same numbers as `.mark` in src/Dastur.App/ui/app.css: a 22 px box, a 7 px corner, 12 px text at weight 700, in the
# accent colour. Anything that changes there has to change here.
ACCENT = (14, 106, 91, 255)          # --accent #0E6A5B
RADIUS = 7 / 22                      # of the box
LETTER = 12 / 22                     # of the box, the font size
# The smallest sizes get a bigger letter: a dal at 12/22 of sixteen pixels is a smudge, and the point of the small icon is
# that a person can pick it out in a title bar. This is what icon designers do by hand, said out loud.
LETTER_BY_SIZE = {16: 0.66, 24: 0.60}
MARK = "\u062f"                      # د, the Arabic dal the title bar shows

# Windows asks for these; 256 is what Explorer and the taskbar's large view use, 16 is the title bar.
SIZES = [16, 24, 32, 48, 64, 128, 256]
SUPERSAMPLE = 8                      # drawn this many times larger, then scaled down, so the letter is not ragged


def arabic_font(pixels: int) -> ImageFont.FreeTypeFont:
    """A bold Arabic face, the closest to what the page asks for. The page asks for Noto Sans Arabic first."""
    wanted = ["NotoSansArabic-Bold", "NotoSansArabic-SemiBold", "NotoSansArabic-Regular", "NotoKufiArabic-Bold"]
    roots = ["/usr/share/fonts", "/usr/local/share/fonts", str(glob.os.environ.get("HOME", "")) + "/.fonts"]
    for name in wanted:
        for root in roots:
            hits = glob.glob(f"{root}/**/{name}.ttf", recursive=True)
            if hits:
                return ImageFont.truetype(hits[0], pixels)
    raise SystemExit("no Arabic font found: the icon needs one that can draw the dal")


def draw(size: int, letter: float = LETTER) -> Image.Image:
    box = size * SUPERSAMPLE
    image = Image.new("RGBA", (box, box), (0, 0, 0, 0))
    pen = ImageDraw.Draw(image)
    pen.rounded_rectangle([0, 0, box - 1, box - 1], radius=round(box * RADIUS), fill=ACCENT)

    font = arabic_font(round(box * letter))
    left, top, right, bottom = pen.textbbox((0, 0), MARK, font=font)
    # Centred on the ink, not on the font's idea of a line: the dal has a lot of empty space above it, and centring the
    # line box puts the letter visibly low in the square.
    pen.text(((box - (right - left)) / 2 - left, (box - (bottom - top)) / 2 - top), MARK, font=font, fill=(255, 255, 255, 255))
    return image.resize((size, size), Image.LANCZOS)


def wizard_images() -> None:
    """The installer's own panel, from the same mark: the cream, the green spine, the mark and the name.

    Inno's wizard draws a tall image down the left of its pages and a small one in the corner. Both are cut from the app's
    own artwork so the first screen a person sees is not a different program - and the mark in them is drawn here rather
    than cropped out of the older artwork, so the green matches the icon exactly.
    """
    cream = (251, 250, 247)
    source = Image.open("installer/wix/dialog.bmp").convert("RGB")
    word = source.crop((47, 214, 157, 236))      # "Dastur"
    tag = source.crop((45, 250, 190, 264))       # "Keep what you repeat."

    tall = Image.new("RGB", (164, 314), cream)
    tall.paste(ACCENT[:3], (0, 0, 6, 314))
    # Pasted through its own transparency onto the cream: converting the RGBA mark straight to RGB makes every
    # transparent pixel black, which put a black square behind the mark on the first try.
    mark = draw(76)
    tall.paste(mark, (24, 58), mark)
    wide = 116
    tall.paste(word.resize((wide, round(word.height * wide / word.width)), Image.LANCZOS), (24, 160))
    tw = 110
    tall.paste(tag.resize((tw, round(tag.height * tw / tag.width)), Image.LANCZOS), (24, 192))
    tall.save("installer/dastur-wizard.bmp")

    small = Image.new("RGB", (58, 58), cream)
    small_mark = draw(44)
    small.paste(small_mark, (7, 7), small_mark)
    small.save("installer/dastur-wizard-small.bmp")
    print("wrote installer/dastur-wizard.bmp and installer/dastur-wizard-small.bmp")


def main() -> None:
    frames = [draw(size, LETTER_BY_SIZE.get(size, LETTER)) for size in SIZES]
    out = "src/Dastur.App/dastur.ico"
    # Pillow writes every size given to it into one .ico, largest last.
    frames[-1].save(out, format="ICO", sizes=[(s, s) for s in SIZES], append_images=frames[:-1])
    print(f"wrote {out} with sizes {', '.join(str(s) for s in SIZES)}")
    wizard_images()


if __name__ == "__main__":
    sys.exit(main())

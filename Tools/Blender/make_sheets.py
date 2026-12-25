# -*- coding: utf-8 -*-
"""
Atagi — сборка презентационных листов из рендеров персонажей.

    python Tools/Blender/make_sheets.py

Читает Docs/Characters/renders/*.png (рендеры Blender) и делает:
    Docs/Characters/<slug>_front_labeled.png   — вид спереди с подписью
    Docs/Characters/<slug>_poses_sheet.png     — Idle / Walk / Punch / Sit
    Docs/Characters/overview.png               — все четыре персонажа в ряд

Требует Pillow и шрифты DejaVu (есть в большинстве Linux-дистрибутивов).
"""

import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
RENDERS = ROOT / "Docs" / "Characters" / "renders"
OUT = ROOT / "Docs" / "Characters"

BG = (28, 33, 40)
BAR = (22, 26, 32)
ACCENT = (220, 190, 69)
TXT = (236, 238, 242)
MUTED = (150, 158, 170)

FONT_BOLD = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
FONT_REG = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"

CHARS = [
    # slug, русское имя, английское имя, палитра-акцент
    ("citizen", "ГРАЖДАНИН", "CITIZEN · pedestrian", (96, 132, 190)),
    ("taxi_driver", "ВОДИТЕЛЬ ТАКСИ", "TAXI DRIVER · job", ACCENT),
    ("bus_driver", "ВОДИТЕЛЬ АВТОБУСА", "BUS DRIVER · job", (120, 168, 220)),
    ("fsb", "БОЕЦ ФСБ", "FSB OPERATOR · police", (200, 90, 90)),
]
POSES = [("Idle", "IDLE · ожидание"), ("Walk", "WALK · ходьба"),
         ("Punch", "PUNCH · удар"), ("Sit", "SIT · за рулём")]


def font(path, size):
    try:
        return ImageFont.truetype(path, size)
    except OSError:
        return ImageFont.load_default()


def text(draw, xy, s, f, fill=TXT, anchor="la"):
    draw.text(xy, s, font=f, fill=fill, anchor=anchor)


def front_labeled(slug, ru, en, accent):
    src = RENDERS / f"{slug}_front.png"
    if not src.exists():
        print("skip (нет рендера):", slug)
        return None
    img = Image.open(src).convert("RGB")
    W, H = img.size
    head, foot = 122, 86
    canvas = Image.new("RGB", (W, H + head + foot), BG)
    canvas.paste(img, (0, head))
    d = ImageDraw.Draw(canvas)

    d.rectangle([0, 0, W, head], fill=BAR)
    d.rectangle([0, head - 4, W, head], fill=accent)
    text(d, (34, 24), ru, font(FONT_BOLD, 40))
    text(d, (36, 74), en.upper(), font(FONT_REG, 19), MUTED)
    text(d, (W - 34, 30), "ATAGI · 3D", font(FONT_BOLD, 20), accent, anchor="ra")

    d.rectangle([0, H + head, W, H + head + foot], fill=BAR)
    d.rectangle([0, H + head, W, H + head + 3], fill=accent)
    text(d, (34, H + head + 20), "Idle · Walk · Run · Punch · Arrest · Sit",
         font(FONT_REG, 20), TXT)
    text(d, (34, H + head + 50), "Humanoid-риг · 21 кость · FBX Binary · масштаб 1.0 · рост 1.80 м",
         font(FONT_REG, 17), MUTED)
    text(d, (W - 34, H + head + 24), "Assets/Resources/Models/Characters",
         font(FONT_REG, 15), MUTED, anchor="ra")
    out = OUT / f"{slug}_front_labeled.png"
    canvas.save(out, optimize=True)
    print("  ->", out.relative_to(ROOT))
    return canvas


def poses_sheet(slug, ru, accent):
    files = [(name, label) for name, label in POSES
             if (RENDERS / f"{slug}_pose_{name.lower()}.png").exists()]
    if not files:
        return None
    cell_w, cell_h = 470, 640
    cols, rows = 2, 2
    gap = 8
    W = cols * cell_w + gap * (cols + 1)
    H = rows * cell_h + gap * (rows + 1)
    head, foot = 96, 56
    canvas = Image.new("RGB", (W, H + head + foot), BG)
    d = ImageDraw.Draw(canvas)
    d.rectangle([0, 0, W, head], fill=BAR)
    d.rectangle([0, head - 4, W, head], fill=accent)
    text(d, (28, 20), f"{ru} — АНИМАЦИИ", font(FONT_BOLD, 30))
    text(d, (W - 28, 30), "Autodesk FBX · clips: Idle/Walk/Run/Punch/Arrest/Sit",
         font(FONT_REG, 15), MUTED, anchor="ra")

    for i, (name, label) in enumerate(files[:4]):
        img = Image.open(RENDERS / f"{slug}_pose_{name.lower()}.png").convert("RGB")
        img = img.resize((cell_w, cell_h), Image.LANCZOS)
        x = gap + (i % cols) * (cell_w + gap)
        y = head + gap + (i // cols) * (cell_h + gap)
        canvas.paste(img, (x, y))
        d.rectangle([x, y + cell_h - 34, x + cell_w, y + cell_h], fill=(0, 0, 0))
        text(d, (x + 12, y + cell_h - 28), label, font(FONT_BOLD, 18), TXT)

    d.rectangle([0, H + head, W, H + head + foot], fill=BAR)
    text(d, (28, H + head + 16), "Позы взяты из тех же ключей, что записаны в FBX-клипы",
         font(FONT_REG, 17), MUTED)
    out = OUT / f"{slug}_poses_sheet.png"
    canvas.save(out, optimize=True)
    print("  ->", out.relative_to(ROOT))
    return canvas


def overview(sheets):
    """Все четыре персонажа в один ряд (для быстрого просмотра)."""
    imgs = [Image.open(ROOT / "Docs" / "Characters" / f"{c[0]}_front_labeled.png")
            for c in CHARS if (ROOT / "Docs" / "Characters" / f"{c[0]}_front_labeled.png").exists()]
    if len(imgs) < 2:
        return None
    th = 760
    scaled = []
    for im in imgs:
        w = int(im.width * th / im.height)
        scaled.append(im.resize((w, th), Image.LANCZOS))
    gap = 10
    W = sum(i.width for i in scaled) + gap * (len(scaled) + 1)
    head = 92
    canvas = Image.new("RGB", (W, th + head + gap), BG)
    d = ImageDraw.Draw(canvas)
    d.rectangle([0, 0, W, head], fill=BAR)
    d.rectangle([0, head - 4, W, head], fill=ACCENT)
    text(d, (30, 18), "АТАГИНСК · ПЕРСОНАЖИ (часть 1)", font(FONT_BOLD, 34))
    text(d, (30, 60), "4 модели · Humanoid-риг · 6 анимаций · Blender → FBX → Unity 2022.3",
         font(FONT_REG, 18), MUTED)
    x = gap
    for im in scaled:
        canvas.paste(im, (x, head + gap))
        x += im.width + gap
    out = OUT / "overview.png"
    canvas.save(out, optimize=True)
    print("  ->", out.relative_to(ROOT))
    return out


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for slug, ru, en, accent in CHARS:
        front_labeled(slug, ru, en, accent)
        poses_sheet(slug, ru, accent)
    overview(None)


if __name__ == "__main__":
    sys.exit(main())

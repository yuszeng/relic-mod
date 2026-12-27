# -*- coding: utf-8 -*-
"""用现有 NPC 立绘拼出参考图式重叠半身构图（草稿，不覆盖正式封面）。"""
from PIL import Image, ImageDraw, ImageFont
import os

ROOT = r"d:\gitProject\relic-mod"
NPC_DIR = os.path.join(ROOT, "Textures", "Items")
OUT_DIR = os.path.join(ROOT, "WorkshopBanners")

# 封面只用女生；banner 可加男生。罗兰女版一律不出现。
FEMALES = [
    ("relic_npc_ruby.png", "露比"),
    ("relic_npc_researcher_a.png", "艾琳娜"),
    ("relic_npc_sylvie.png", "希尔薇"),
    ("relic_npc_collector.png", "伊芙琳"),
]
BANNER_CAST = [
    ("relic_npc_ruby.png", "露比"),
    ("relic_npc_researcher_a.png", "艾琳娜"),
    ("relic_npc_sam.png", "山姆·高"),
    ("relic_npc_sylvie.png", "希尔薇"),
    ("relic_npc_roland_m.png", "罗兰"),
    ("relic_npc_collector.png", "伊芙琳"),
]


def load_rgba(name):
    return Image.open(os.path.join(NPC_DIR, name)).convert("RGBA")


def content_bbox(im, alpha_min=12):
    alpha = im.split()[-1]
    mask = alpha.point(lambda a: 255 if a >= alpha_min else 0)
    return mask.getbbox()


def crop_bust(im, bust_ratio=0.62):
    """裁到头顶到胸口，贴近参考图的半身构图。"""
    box = content_bbox(im)
    if box is None:
        return im, (im.width // 2, 0)
    left, top, right, bottom = box
    height = bottom - top
    bust_bottom = min(im.height, top + int(height * bust_ratio))
    pad_x = int((right - left) * 0.03)
    left = max(0, left - pad_x)
    right = min(im.width, right + pad_x)
    top = max(0, top - 6)
    cropped = im.crop((left, top, right, bust_bottom))
    # 原图脸大致在画布水平中心，换算到裁切后坐标
    face_x = im.width // 2 - left
    return cropped, (face_x, 0)


def scale_to_height(im, face_x, target_h):
    scale = target_h / im.height
    target_w = max(1, int(round(im.width * scale)))
    scaled = im.resize((target_w, target_h), Image.Resampling.NEAREST)
    return scaled, int(round(face_x * scale))


def paste_by_face_centers(canvas, sprites_and_faces, centers, top):
    """按脸部中心均匀排布，头发和肩膀允许重叠。"""
    for (sprite, face_x), cx in zip(sprites_and_faces, centers):
        x = int(round(cx - face_x))
        canvas.alpha_composite(sprite, (x, top))


def even_centers(count, canvas_w, left_margin, right_margin=None):
    if right_margin is None:
        right_margin = left_margin
    if count == 1:
        return [canvas_w // 2]
    span = canvas_w - left_margin - right_margin
    step = span / (count - 1)
    return [left_margin + step * i for i in range(count)]


def make_cover():
    canvas = Image.new("RGBA", (1280, 720), (7, 9, 16, 255))
    prepared = []
    for name, _ in FEMALES:
        bust, (face_x, _) = crop_bust(load_rgba(name), 0.66)
        prepared.append(scale_to_height(bust, face_x, 590))

    # 右侧多留边，避免伊芙琳双马尾被裁切
    centers = even_centers(4, 1280, 188, 236)
    paste_by_face_centers(canvas, prepared, centers, top=128)

    draw = ImageDraw.Draw(canvas)
    title_font = ImageFont.truetype(r"C:\Windows\Fonts\msyhbd.ttc", 52)
    sub_font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 20)
    draw.text((42, 28), "旧时代遗物", font=title_font, fill=(236, 244, 255, 255))
    draw.text((318, 50), "RELIC ARCHIVE", font=sub_font, fill=(120, 196, 220, 255))
    return canvas.convert("RGB")


def make_banner():
    canvas = Image.new("RGBA", (1280, 420), (10, 8, 20, 255))
    overlay = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    for x in range(canvas.width):
        t = x / (canvas.width - 1)
        od.line([(x, 0), (x, canvas.height)], fill=(28, 16, 48, int(36 + 48 * t)))
    canvas = Image.alpha_composite(canvas, overlay)

    prepared = []
    for name, _ in BANNER_CAST:
        bust, (face_x, _) = crop_bust(load_rgba(name), 0.62)
        prepared.append(scale_to_height(bust, face_x, 318))

    centers = even_centers(6, 1280, 118, 156)
    paste_by_face_centers(canvas, prepared, centers, top=54)

    draw = ImageDraw.Draw(canvas)
    title_font = ImageFont.truetype(r"C:\Windows\Fonts\msyhbd.ttc", 26)
    name_font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 15)
    draw.text((24, 12), "奇怪的新客人，与暗影里的秘宝", font=title_font, fill=(232, 220, 255, 255))

    for cx, (_, label) in zip(centers, BANNER_CAST):
        tw = draw.textlength(label, font=name_font)
        draw.text((cx - tw / 2, 394), label, font=name_font, fill=(220, 214, 236, 255))
    return canvas.convert("RGB")


def main():
    cover = make_cover()
    banner = make_banner()
    cover_path = os.path.join(OUT_DIR, "preview_cover_cast_v5.png")
    banner_path = os.path.join(OUT_DIR, "banner_03_cast_v5.png")
    cover.save(cover_path)
    banner.save(banner_path)
    print(cover_path, cover.size)
    print(banner_path, banner.size)


if __name__ == "__main__":
    main()

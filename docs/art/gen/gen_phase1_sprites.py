import os
import random
from PIL import Image

PROJECT_ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", ".."))
OUT_DIR = os.path.join(PROJECT_ROOT, "Textures", "Items")
PREVIEW_DIR = os.path.join(PROJECT_ROOT, "docs", "art")
os.makedirs(OUT_DIR, exist_ok=True)
os.makedirs(PREVIEW_DIR, exist_ok=True)

# 100% 原版色板 + 1px 深色外描边 (参考 items_broken_machine & items_material)
OUTLINE = (34, 30, 44, 255)
DEEP    = (49, 44, 62, 255)

ICE_W   = (232, 244, 244, 255)
ICE_HI  = (176, 220, 226, 255)
ICE_M   = (114, 170, 190, 255)
ICE_SH  = (74, 122, 152, 255)
ICE_D   = (48, 80, 108, 255)

MET_HI  = (196, 204, 204, 255)
MET_M   = (146, 158, 164, 255)
MET_SH  = (102, 112, 120, 255)
MET_D   = (68, 74, 82, 255)

DIRT_HI = (188, 156, 118, 255)
DIRT_M  = (152, 120, 88, 255)
DIRT_SH = (114, 86, 62, 255)
DIRT_D  = (78, 58, 44, 255)

CLAY_HI = (202, 144, 102, 255)
CLAY_M  = (170, 106, 76, 255)
CLAY_SH = (122, 74, 60, 255)

STONE_HI = (218, 214, 192, 255)
STONE_M  = (184, 182, 162, 255)
STONE_SH = (140, 142, 130, 255)

GOLD_HI = (242, 224, 156, 255)
GOLD_M  = (212, 176, 102, 255)
GOLD_SH = (162, 122, 66, 255)

BRZ_HI  = (150, 190, 146, 255)
BRZ_M   = (100, 144, 106, 255)
BRZ_SH  = (66, 100, 76, 255)

PCB_HI  = (124, 176, 126, 255)
PCB_M   = (76, 130, 86, 255)
PCB_SH  = (50, 90, 64, 255)

PURP_HI = (178, 136, 176, 255)
PURP_M  = (122, 86, 124, 255)
PURP_SH = (82, 56, 88, 255)

RED_HI  = (208, 96, 88, 255)
RED_M   = (162, 58, 58, 255)


def make_canvas(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()

    def p(x, y, c):
        if 0 <= x < w and 0 <= y < h:
            px[x, y] = c

    def rect(x0, y0, x1, y1, c):
        for y in range(max(0, y0), min(h, y1 + 1)):
            for x in range(max(0, x0), min(w, x1 + 1)):
                px[x, y] = c

    def hline(x0, x1, y, c):
        rect(x0, y, x1, y, c)

    def vline(x, y0, y1, c):
        rect(x, y0, x, y1, c)

    def auto_outline():
        src = img.copy()
        spx = src.load()
        for y in range(h):
            for x in range(w):
                if spx[x, y][3] == 0:
                    for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                        if 0 <= nx < w and 0 <= ny < h and spx[nx, ny][3] > 0:
                            px[x, y] = OUTLINE
                            break

    return img, px, p, rect, hline, vline, auto_outline


# ---------------------------------------------------------
# 1. 8 种封存块 (32x32, 纯正视扁平 2D 压缩块，无侧面！参考 items_broken_machine)
# ---------------------------------------------------------
def draw_ice_block(grade):
    rng = random.Random(100 + grade)
    img, px, p, rect, hline, vline, auto_outline = make_canvas(32, 32)

    # 轮廓：1号不规则碎冰块，2-4号紧凑圆角方冰块（纯正视，无侧面）
    for y in range(4, 28):
        for x in range(4, 28):
            if grade == 1:
                if (x in (4, 27) and y in (4, 5, 26, 27)) or (y == 4 and x in (13, 14, 25)) or (y == 27 and x in (6, 19)):
                    continue
            else:
                if (x in (4, 27) and y in (4, 27)):
                    continue
            # 基础冰层纹理（上亮下暗 + 细碎结晶噪点）
            if y <= 7:
                c = ICE_HI if rng.random() > 0.25 else ICE_W
            elif y >= 24 or x >= 25:
                c = ICE_SH if rng.random() > 0.2 else ICE_D
            else:
                r = rng.random()
                c = ICE_HI if r < 0.22 else (ICE_SH if r > 0.78 else ICE_M)
            p(x, y, c)

    # 边缘高光与底边阴影（增加压缩厚度感，但不画侧面）
    hline(6, 24, 5, ICE_W)
    vline(5, 6, 23, ICE_HI)
    hline(6, 25, 26, ICE_D)

    # 冰层斜向裂纹
    for i in range(6):
        p(7 + i, 9 + i, ICE_W)
        p(21 - i, 18 + i // 2, ICE_HI)
    for i in range(4):
        p(18 + i, 7 + i, ICE_W)

    if grade == 1:
        # 内部冻住的生锈废铁片与弯曲铁丝
        rect(9, 14, 21, 18, MET_D)
        rect(10, 15, 19, 17, MET_SH)
        hline(11, 16, 15, MET_M)
        p(18, 16, CLAY_M); p(19, 16, CLAY_SH)
        p(8, 13, MET_D); p(21, 19, MET_D)
    elif grade == 2:
        # 内部冻住的工业齿轮与金属管
        rect(7, 13, 24, 20, ICE_D)
        rect(9, 12, 16, 19, MET_SH)
        rect(10, 13, 15, 18, MET_M)
        rect(12, 15, 13, 16, DEEP)
        p(12, 11, MET_HI); p(12, 20, MET_D); p(8, 15, MET_HI)
        rect(16, 15, 23, 17, MET_M); hline(16, 23, 15, MET_HI)
    elif grade == 3:
        # 内部冻住的绿色电路板与发光芯片
        rect(7, 11, 24, 22, ICE_D)
        rect(8, 12, 23, 21, PCB_SH)
        rect(9, 13, 21, 19, PCB_M)
        rect(12, 14, 18, 19, DEEP)
        rect(13, 15, 17, 18, ICE_M)
        rect(14, 16, 16, 17, ICE_W)
        for px_i in (10, 20):
            p(px_i, 14, GOLD_M); p(px_i, 18, GOLD_M)
        # 表面霜纹
        hline(8, 22, 10, ICE_HI)
    else:
        # 4号极寒晶封块：四角铜金卡扣 + 中央高能核心剪影
        rect(8, 10, 23, 22, ICE_D)
        rect(10, 12, 21, 20, DEEP)
        rect(12, 13, 19, 19, ICE_M)
        rect(13, 14, 18, 18, GOLD_M)
        rect(14, 15, 17, 17, GOLD_HI)
        p(15, 16, ICE_W)
        # 四角金属箍扣
        for cx, cy in ((5, 5), (24, 5), (5, 24), (24, 24)):
            rect(cx, cy, cx + 2, cy + 2, GOLD_SH)
            p(cx + 1, cy + 1, GOLD_HI)
        hline(9, 22, 7, ICE_W); hline(9, 22, 24, ICE_HI)

    auto_outline()
    return img


def draw_earth_block(grade):
    rng = random.Random(200 + grade)
    img, px, p, rect, hline, vline, auto_outline = make_canvas(32, 32)

    for y in range(4, 28):
        for x in range(4, 28):
            if grade == 1:
                if (x in (4, 27) and y in (4, 5, 26, 27)) or (y == 4 and x in (9, 21, 22)) or (y == 27 and x in (5, 16)):
                    continue
            else:
                if (x in (4, 27) and y in (4, 27)):
                    continue

            r = rng.random()
            if grade == 1:
                c = DIRT_HI if (y < 9 or r < 0.18) else (DIRT_D if (y > 23 or r > 0.82) else (DIRT_SH if r > 0.55 else DIRT_M))
            elif grade == 2:
                c = DIRT_M if y < 8 else (DIRT_D if y > 24 else (DIRT_SH if r > 0.4 else DIRT_M))
            elif grade == 3:
                c = CLAY_HI if y < 8 else (CLAY_SH if (y > 23 or r > 0.65) else CLAY_M)
            else:
                c = STONE_HI if y < 8 else (STONE_SH if (y > 24 or r > 0.72) else STONE_M)
            p(x, y, c)

    if grade == 1:
        # 碎石、根须与埋藏金属碎屑
        for sx, sy in ((8, 12), (19, 10), (13, 21), (22, 19), (10, 23)):
            rect(sx, sy, sx + 1, sy + 1, DIRT_D)
        p(15, 15, MET_M); p(16, 15, MET_HI); p(15, 16, MET_SH)
        p(7, 17, DIRT_HI); p(21, 14, DIRT_HI)
    elif grade == 2:
        # 古代砖石压实层与裂缝
        for y in (10, 16, 22):
            hline(5, 26, y, DIRT_D)
            hline(5, 26, y + 1, DIRT_HI if y == 10 else DIRT_SH)
        for vx, y0, y1 in ((12, 5, 10), (20, 11, 16), (9, 17, 22), (17, 23, 26)):
            vline(vx, y0, y1, DIRT_D)
        # 露出一角陶片
        rect(14, 13, 18, 15, CLAY_M); p(15, 13, CLAY_HI)
    elif grade == 3:
        # 封泥块 + 生锈铁箍 + 缝隙金光
        hline(5, 26, 9, MET_D); hline(5, 26, 10, MET_SH)
        hline(5, 26, 21, MET_D); hline(5, 26, 22, MET_SH)
        for rx in (8, 15, 23):
            p(rx, 9, MET_HI); p(rx, 21, MET_HI)
        # 中央裂缝透出黄金器物
        rect(11, 13, 20, 19, DIRT_D)
        rect(12, 14, 19, 18, GOLD_SH)
        rect(14, 15, 17, 17, GOLD_M)
        p(15, 16, GOLD_HI)
    else:
        # 4号石膏密匣：雕花石框 + 中央王室金徽红宝石
        rect(6, 6, 25, 25, STONE_M)
        hline(6, 25, 6, STONE_HI); vline(6, 6, 25, STONE_HI)
        hline(6, 25, 25, DIRT_SH); vline(25, 6, 25, DIRT_SH)
        rect(8, 8, 23, 23, DIRT_SH)
        rect(9, 9, 22, 22, CLAY_M)
        # 王室金徽
        rect(11, 11, 20, 20, GOLD_SH)
        rect(12, 12, 19, 19, GOLD_M)
        rect(13, 13, 18, 18, GOLD_HI)
        rect(14, 14, 17, 17, RED_M)
        p(15, 15, RED_HI)

    auto_outline()
    return img


# ---------------------------------------------------------
# 2. 10 种冰块科技遗物 (纯正视扁平 2D，高细节)
# ---------------------------------------------------------
def draw_ice_relic(rid):
    if rid == "relic_ice_elec_comp":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        rect(3, 3, 12, 12, PCB_M)
        hline(3, 12, 3, PCB_HI); hline(3, 12, 12, PCB_SH)
        rect(5, 5, 10, 10, DEEP)
        rect(6, 6, 9, 9, MET_D)
        p(6, 6, MET_HI); p(11, 4, GOLD_M); p(4, 11, GOLD_M)
        for x in (4, 6, 8, 10):
            p(x, 2, GOLD_M); p(x, 13, GOLD_M)
        auto_outline()
        return img

    if rid == "relic_ice_energy_cell":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        rect(6, 2, 9, 3, GOLD_M); p(6, 2, GOLD_HI)
        rect(4, 4, 11, 13, MET_M)
        vline(4, 4, 13, MET_HI); vline(11, 4, 13, MET_SH)
        rect(5, 6, 10, 11, ICE_D)
        rect(6, 7, 9, 10, ICE_M)
        rect(7, 8, 8, 9, ICE_W)
        auto_outline()
        return img

    if rid == "relic_ice_data_disk":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        rect(3, 2, 12, 13, ICE_D)
        hline(3, 12, 2, ICE_M); rect(5, 2, 10, 6, MET_HI); rect(7, 3, 8, 5, MET_D)
        rect(4, 8, 11, 12, STONE_HI); hline(5, 10, 9, ICE_M); hline(5, 9, 11, MET_SH)
        auto_outline()
        return img

    if rid == "relic_ice_metal_part":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        rect(4, 4, 11, 11, MET_M); rect(5, 5, 10, 10, MET_HI); rect(6, 6, 9, 9, MET_SH); rect(7, 7, 8, 8, DEEP)
        for dx, dy in ((7, 2), (8, 2), (7, 13), (8, 13), (2, 7), (2, 8), (13, 7), (13, 8), (3, 3), (12, 3), (3, 12), (12, 12)):
            p(dx, dy, MET_HI if dy < 8 else MET_SH)
        auto_outline()
        return img

    if rid == "relic_ice_comm_chip":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        vline(7, 1, 4, GOLD_HI); vline(8, 2, 4, GOLD_M)
        rect(4, 5, 11, 12, DEEP); rect(5, 6, 10, 11, ICE_D); rect(6, 7, 9, 10, ICE_HI); p(7, 8, ICE_W)
        for y in (6, 8, 10):
            p(3, y, GOLD_M); p(12, y, GOLD_M)
        auto_outline()
        return img

    # 32x32 高/顶级科技核心（纯正视精密机械结构，无侧面）
    img, px, p, rect, hline, vline, auto_outline = make_canvas(32, 32)
    if rid == "relic_ice_tech_core":
        rect(5, 5, 26, 26, MET_M)
        hline(5, 26, 5, MET_HI); hline(5, 26, 26, MET_D)
        vline(5, 5, 26, MET_HI); vline(26, 5, 26, MET_SH)
        # 散热片与中央核心
        for y in range(7, 25, 3):
            hline(6, 9, y, MET_D); hline(22, 25, y, MET_D)
        rect(10, 8, 21, 23, DEEP)
        rect(11, 9, 20, 22, ICE_D)
        rect(13, 11, 18, 20, ICE_M)
        rect(14, 13, 17, 18, ICE_W)
        p(10, 8, GOLD_M); p(21, 8, GOLD_M); p(10, 23, GOLD_M); p(21, 23, GOLD_M)
    elif rid == "relic_ice_high_energy_core":
        rect(7, 4, 24, 27, MET_D)
        rect(8, 3, 23, 6, MET_HI)
        rect(8, 25, 23, 28, MET_SH)
        rect(5, 9, 6, 22, MET_M); rect(25, 9, 26, 22, MET_SH)
        rect(10, 8, 21, 23, DEEP)
        rect(11, 9, 20, 22, CLAY_M)
        rect(13, 11, 18, 20, GOLD_M)
        rect(14, 13, 17, 18, GOLD_HI)
        hline(10, 21, 15, MET_D)
    elif rid == "relic_ice_quantum_data_core":
        rect(5, 5, 26, 26, MET_SH)
        hline(5, 26, 5, MET_HI); hline(5, 26, 6, MET_M)
        rect(7, 8, 24, 24, DEEP)
        for y in range(9, 24):
            half = 7 - abs(y - 16)
            hline(16 - half, 15 + half, y, PURP_M)
        for y in range(11, 22):
            half = 5 - abs(y - 16)
            hline(16 - half, 15 + half, y, PURP_HI if y < 16 else ICE_HI)
        rect(15, 15, 16, 16, ICE_W)
        for cx, cy in ((6, 6), (25, 6), (6, 25), (25, 25)):
            p(cx, cy, ICE_HI)
    elif rid == "relic_ice_central_core":
        for y in range(4, 28):
            dist = abs(y - 16)
            half = 11 if dist <= 4 else (10 if dist <= 7 else (8 if dist <= 9 else 5))
            hline(16 - half, 15 + half, y, STONE_M if y > 13 else STONE_HI)
        rect(8, 8, 23, 23, GOLD_M)
        rect(10, 10, 21, 21, DEEP)
        rect(12, 12, 19, 19, ICE_M)
        rect(14, 14, 17, 17, GOLD_HI)
        p(7, 7, RED_M); p(24, 7, RED_M); p(7, 24, RED_M); p(24, 24, RED_M)
    else:  # relic_ice_quantum_starmap
        rect(6, 22, 25, 27, MET_D); rect(7, 21, 24, 23, MET_HI); rect(10, 24, 21, 25, ICE_HI)
        for a in range(7, 25):
            p(a, 5, ICE_M); p(a, 19, ICE_D)
        for b in range(6, 19):
            p(7, b, ICE_M); p(24, b, ICE_D)
        rect(8, 6, 23, 18, DEEP)
        for k in range(10, 22, 2):
            p(k, k - 3, ICE_HI); p(k, 27 - k, ICE_HI)
        rect(14, 11, 17, 14, GOLD_HI)
        p(10, 8, ICE_W); p(21, 9, ICE_W); p(11, 16, GOLD_M); p(20, 15, ICE_W)

    auto_outline()
    return img


# ---------------------------------------------------------
# 3. 10 种土块历史收藏品 (纯正视扁平 2D)
# ---------------------------------------------------------
def draw_earth_relic(rid):
    if rid == "relic_earth_coin":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        for y in range(3, 13):
            half = 4 if 5 <= y <= 10 else 3
            hline(8 - half, 7 + half, y, CLAY_M if y > 8 else CLAY_HI)
        rect(6, 6, 9, 9, CLAY_SH); rect(7, 7, 8, 8, DEEP); p(5, 5, GOLD_M)
        auto_outline()
        return img

    if rid == "relic_earth_glass_ornament":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        rect(7, 2, 8, 3, GOLD_M)
        for y in range(4, 13):
            half = 3 if 6 <= y <= 10 else 2
            hline(8 - half, 7 + half, y, ICE_M if y > 8 else ICE_HI)
        p(6, 6, ICE_W); p(7, 6, ICE_W); p(6, 7, ICE_W); p(8, 10, GOLD_HI)
        auto_outline()
        return img

    if rid == "relic_earth_supply_voucher":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        rect(2, 4, 13, 11, GOLD_M); hline(2, 13, 4, GOLD_HI); hline(2, 13, 11, GOLD_SH)
        rect(4, 6, 11, 6, DEEP); rect(4, 8, 8, 8, RED_M); p(11, 9, GOLD_SH)
        auto_outline()
        return img

    if rid == "relic_earth_hist_doc":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 32)
        rect(4, 3, 11, 28, STONE_M); vline(4, 3, 28, STONE_HI); vline(11, 3, 28, STONE_SH)
        rect(3, 3, 12, 5, GOLD_SH); rect(3, 26, 12, 28, GOLD_SH)
        rect(3, 14, 12, 16, RED_M); hline(4, 11, 14, RED_HI)
        for y in range(8, 24, 3):
            if y not in (14, 15, 16):
                hline(6, 9, y, DIRT_D)
        auto_outline()
        return img

    if rid == "relic_earth_music_disc":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        for y in range(2, 14):
            half = 5 if 4 <= y <= 11 else 3
            hline(8 - half, 7 + half, y, DEEP)
        rect(5, 5, 10, 10, MET_D); rect(6, 6, 9, 9, GOLD_M)
        p(7, 7, OUTLINE); p(8, 8, OUTLINE); p(4, 4, MET_HI); p(11, 11, MET_SH)
        auto_outline()
        return img

    if rid == "relic_earth_royal_gold_coin":
        img, px, p, rect, hline, vline, auto_outline = make_canvas(16, 16)
        for y in range(3, 13):
            half = 4 if 5 <= y <= 10 else 3
            hline(8 - half, 7 + half, y, GOLD_M if y > 8 else GOLD_HI)
        rect(6, 5, 9, 10, GOLD_SH); rect(7, 6, 8, 9, GOLD_HI)
        auto_outline()
        return img

    img, px, p, rect, hline, vline, auto_outline = make_canvas(32, 32)
    if rid == "relic_earth_bronze_vessel":
        rect(6, 8, 25, 20, BRZ_M); hline(6, 25, 8, BRZ_HI); hline(7, 24, 9, BRZ_HI)
        rect(8, 12, 23, 15, BRZ_SH)
        for x in range(9, 23, 3):
            p(x, 13, GOLD_M); p(x + 1, 14, CLAY_M)
        rect(4, 5, 6, 11, BRZ_HI); rect(25, 5, 27, 11, BRZ_SH)
        rect(8, 20, 10, 27, BRZ_M); rect(15, 21, 16, 27, BRZ_SH); rect(21, 20, 23, 27, BRZ_M)
    elif rid == "relic_earth_gold_statue":
        rect(6, 23, 25, 27, CLAY_SH); hline(7, 24, 23, GOLD_M)
        rect(10, 12, 21, 22, GOLD_M); vline(10, 12, 22, GOLD_HI); vline(21, 12, 22, GOLD_SH)
        rect(11, 5, 20, 11, GOLD_HI); rect(13, 3, 18, 5, GOLD_M)
        p(13, 8, RED_M); p(18, 8, RED_M); rect(14, 15, 17, 19, GOLD_HI)
    elif rid == "relic_earth_imperial_seal":
        rect(5, 15, 26, 26, BRZ_M); hline(5, 26, 15, BRZ_HI); hline(5, 26, 25, BRZ_SH)
        rect(7, 20, 24, 23, GOLD_M); rect(11, 6, 20, 14, GOLD_M); rect(12, 7, 19, 11, GOLD_HI)
        rect(9, 12, 22, 14, GOLD_SH); p(14, 8, RED_M); p(17, 8, RED_M)
    else:  # relic_earth_lost_crown
        rect(5, 15, 26, 25, GOLD_M); hline(5, 26, 24, GOLD_SH); hline(5, 26, 25, CLAY_SH); hline(6, 25, 16, GOLD_HI)
        for sx, h_top in ((5, 9), (10, 7), (15, 5), (20, 7), (25, 9)):
            rect(sx, h_top, sx + 1, 15, GOLD_HI)
        rect(14, 18, 17, 21, RED_M); p(14, 18, RED_HI)
        rect(8, 19, 10, 21, ICE_HI); rect(21, 19, 23, 21, ICE_HI)

    auto_outline()
    return img


def main():
    items = {}
    for g in range(1, 5):
        items[f"relic_ice_block_{g}"] = draw_ice_block(g)
        items[f"relic_earth_block_{g}"] = draw_earth_block(g)

    ice_ids = [
        "relic_ice_elec_comp", "relic_ice_energy_cell", "relic_ice_data_disk", "relic_ice_metal_part", "relic_ice_comm_chip",
        "relic_ice_tech_core", "relic_ice_high_energy_core", "relic_ice_quantum_data_core", "relic_ice_central_core", "relic_ice_quantum_starmap",
    ]
    earth_ids = [
        "relic_earth_coin", "relic_earth_glass_ornament", "relic_earth_supply_voucher", "relic_earth_hist_doc", "relic_earth_music_disc",
        "relic_earth_royal_gold_coin", "relic_earth_bronze_vessel", "relic_earth_gold_statue", "relic_earth_imperial_seal", "relic_earth_lost_crown",
    ]
    for rid in ice_ids:
        items[rid] = draw_ice_relic(rid)
    for rid in earth_ids:
        items[rid] = draw_earth_relic(rid)

    for name, im in items.items():
        im.save(os.path.join(OUT_DIR, f"{name}.png"))

    cols = 7
    rows = 4
    cell_w, cell_h = 160, 160
    preview = Image.new("RGBA", (cols * cell_w, rows * cell_h), (41, 34, 52, 255))
    for idx, (name, im) in enumerate(items.items()):
        r, c = idx // cols, idx % cols
        scaled = im.resize((im.width * 4, im.height * 4), Image.Resampling.NEAREST)
        ox = c * cell_w + (cell_w - scaled.width) // 2
        oy = r * cell_h + (cell_h - scaled.height) // 2
        preview.paste(scaled, (ox, oy), scaled)
    preview_path = os.path.join(PREVIEW_DIR, "phase1_preview.png")
    preview.save(preview_path)
    print(f"Updated {len(items)} flat-2D sprites and preview at {preview_path}")


if __name__ == "__main__":
    main()

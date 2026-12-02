#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Unity_Ready_Sprites v3
  A. Player & skin: thay thỏ Make2D1 bằng 8 skin Poinpy (từ Poinpy_Unity_Assets).
  B. Gacha: thẻ skin thỏ -> thẻ nhân vật Poinpy; chuỗi lật thẻ cho từng skin.
  C. Quái & Boss: dựng Idle/Move/Attack/Hurt/Die (>= 4 frame) từ sprite gốc.
  D. Dải animation: mỗi nhân vật dùng CHUNG 1 ô vuông (bội số 16) cho mọi hành động,
     neo đáy-giữa, frame nối liền – giống bộ skin Poinpy.
Chạy: python build_v3.py <Unity_Ready_Sprites> <Poinpy_Unity_Assets> <Card_07_Devil_fixed.png>
"""
import csv
import glob
import math
import os
import re
import shutil
import sys

import cv2
import numpy as np
from PIL import Image

URS, PNY, DEVIL_CARD = sys.argv[1], sys.argv[2], sys.argv[3]
STRIPS = os.path.join(URS, "Animation_Strips")
SKINS = ["Classic_Cat", "Sakura_Cat", "Galaxy_Cat", "Golden_King",
         "Panda_Poinpy", "Dino_Poinpy", "Devil_Poinpy", "Angel_Poinpy"]
MANIFEST = []


# ---------------------------------------------------------------------------
# tiện ích ảnh
# ---------------------------------------------------------------------------
def load(p):
    return np.array(Image.open(p).convert("RGBA"))


def save(a, p):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    Image.fromarray(a, "RGBA").save(p, optimize=True)


def bbox(a):
    ys, xs = np.nonzero(a[..., 3])
    return (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1) if len(xs) else None


def trim(a):
    b = bbox(a)
    return a[b[1]:b[3], b[0]:b[2]] if b else a


def paste(dst, spr, x, y):
    H, W = dst.shape[:2]
    h, w = spr.shape[:2]
    xa, ya, xb, yb = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    if xa >= xb or ya >= yb:
        return dst
    s = spr[ya - y:yb - y, xa - x:xb - x].astype(np.float32)
    d = dst[ya:yb, xa:xb].astype(np.float32)
    a = s[..., 3:4] / 255.0
    out = d.copy()
    out[..., :3] = s[..., :3] * a + d[..., :3] * (1 - a)
    out[..., 3:4] = np.maximum(d[..., 3:4], s[..., 3:4])
    dst[ya:yb, xa:xb] = out.astype(np.uint8)
    return dst


def nearest(a, sx, sy):
    h, w = a.shape[:2]
    return cv2.resize(a, (max(1, round(w * sx)), max(1, round(h * sy))), interpolation=cv2.INTER_NEAREST)


def tint(a, rgb, k):
    out = a.copy()
    m = out[..., 3] > 0
    c = out[..., :3].astype(np.float32)
    c[m] = c[m] * (1 - k) + np.array(rgb, np.float32) * k
    out[..., :3] = c.clip(0, 255).astype(np.uint8)
    return out


def fade(a, k):
    out = a.copy()
    out[..., 3] = (out[..., 3].astype(np.float32) * k).astype(np.uint8)
    return out


class Pose:
    """Sprite đã trim; biến đổi neo ĐÁY-GIỮA. dx/dy tính theo chiều cao sprite."""

    def __init__(self, a):
        self.a = trim(a)
        self.h = self.a.shape[0]

    def make(self, sx=1.0, sy=1.0, dx=0.0, dy=0.0, rot=0.0, color=None, k=0.0, alpha=1.0):
        s = nearest(self.a, sx, sy)
        if rot:
            h, w = s.shape[:2]
            pad = int(max(h, w) * 0.3)
            s = cv2.copyMakeBorder(s, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=(0, 0, 0, 0))
            M = cv2.getRotationMatrix2D((s.shape[1] / 2, s.shape[0] - pad), rot, 1.0)
            s = trim(cv2.warpAffine(s, M, (s.shape[1], s.shape[0]), flags=cv2.INTER_NEAREST,
                                    borderMode=cv2.BORDER_CONSTANT, borderValue=(0, 0, 0, 0)))
        if color is not None and k > 0:
            s = tint(s, color, k)
        if alpha < 1:
            s = fade(s, alpha)
        return (s, dx * self.h, dy * self.h)       # (ảnh, lệch x, lệch y) – ghép vào ô sau


def compose(items):
    """items: list of (sprite, dx, dy) -> list ảnh cùng 1 hệ toạ độ đáy-giữa (chưa cắt ô)."""
    return items


def to_cells(groups, extra=4):
    """groups: {clip: [(spr,dx,dy),...]} của CÙNG 1 nhân vật -> ô vuông chung (bội số 16),
    neo đáy-giữa. Trả về {clip: [cell RGBA]} và cạnh ô."""
    half_w, up, down = 0, 0, 0
    for fr in groups.values():
        for s, dx, dy in fr:
            h, w = s.shape[:2]
            half_w = max(half_w, abs(dx) + w / 2)
            up = max(up, h - dy)                        # dy âm = đi lên
            down = max(down, dy)
    side = int(math.ceil(max(2 * half_w, up + down) + extra) / 16.0) * 16
    side = max(side, int(math.ceil((max(2 * half_w, up + down) + extra) / 16.0)) * 16)
    base = side - 2 - int(math.ceil(down))
    out = {}
    for clip, fr in groups.items():
        cells = []
        for s, dx, dy in fr:
            c = np.zeros((side, side, 4), np.uint8)
            x = int(round(side / 2 + dx - s.shape[1] / 2))
            y = int(round(base + dy - s.shape[0]))
            cells.append(paste(c, s, x, y))
        out[clip] = cells
    return out, side


def write_set(cells, side, frame_dir, strip_dir, prefix, fps_map, pivot="Bottom Center", ppu=""):
    for clip, fr in cells.items():
        for i, c in enumerate(fr):
            save(c, f"{frame_dir}/{prefix}_{clip}_F{i:02d}.png")
        fn = f"{prefix}_{clip}_Strip_{len(fr)}f_{side}px.png"
        save(np.hstack(fr), f"{strip_dir}/{fn}")
        fps, loop = fps_map.get(clip, (10, False))
        MANIFEST.append([os.path.relpath(f"{strip_dir}/{fn}", STRIPS).replace(os.sep, "/"),
                         len(fr), side, side, side * len(fr), side, pivot, fps, "loop" if loop else "once", ppu])


# ---------------------------------------------------------------------------
# A. PLAYER
# ---------------------------------------------------------------------------
PLR_FPS = {"Idle": (6, True), "Run": (10, True), "Crouch": (6, True), "Jump": (10, False), "Fly": (10, True),
           "Land": (10, False), "Slide": (10, True), "Dizzy": (8, True), "Win": (8, True), "JumpFull": (10, False),
           "Shoot": (10, False), "ShootFX": (12, True), "Hook": (10, False), "Hurt": (12, False),
           "Die": (8, False), "Fall": (10, False)}
LEGACY_ONLY = ["Fall", "Shoot", "Hook", "Hurt", "Die"]


def player():
    legacy = os.path.join(URS, "_Legacy_Make2D1_Bunny")
    os.makedirs(legacy, exist_ok=True)
    if os.path.isdir(os.path.join(URS, "Player_Animations")):
        shutil.move(os.path.join(URS, "Player_Animations"), os.path.join(legacy, "Player_Animations"))
    for d in ("Player_Animations",):
        p = os.path.join(STRIPS, d)
        if os.path.isdir(p):
            shutil.move(p, os.path.join(legacy, "Animation_Strips_Player"))
    base = os.path.join(URS, "Player_Animations")
    for skin in SKINS:
        groups = {}
        # bộ chính v2 (ô chung sẵn) – giữ nguyên vị trí trong ô gốc
        fdir = os.path.join(PNY, "Animations", skin, "Frames")
        clips = sorted(set(re.sub(r"_\d+\.png$", "", f) for f in os.listdir(fdir)))
        ref_h = None
        for clip in clips:
            fs = sorted(glob.glob(f"{fdir}/{clip}_[0-9][0-9].png"))
            arr = [load(f) for f in fs]
            H, W = arr[0].shape[:2]
            # quy về (sprite,dx,dy) theo đáy-giữa của Ô GỐC: giữ chuyển động sẵn có
            items = []
            for a in arr:
                b = bbox(a)
                if b is None:
                    continue
                s = a[b[1]:b[3], b[0]:b[2]]
                dx = (b[0] + b[2]) / 2 - W / 2
                dy = b[3] - (H - 7)
                items.append((s, dx, dy))
            groups[clip] = items
            if clip == "Idle":
                ref_h = np.median([s.shape[0] for s, _, _ in items])
        # hành động chỉ có ở bộ Legacy -> phóng x2 nearest (khớp cỡ nhân vật bộ chính)
        ldir = os.path.join(PNY, "Animations_Legacy", skin, "Frames")
        lid = [trim(load(f)).shape[0] for f in sorted(glob.glob(f"{ldir}/Idle_[0-9][0-9].png"))]
        k = max(1, int(round(ref_h / np.median(lid))))
        for clip in LEGACY_ONLY + ["ShootFX"]:
            fs = sorted(glob.glob(f"{ldir}/{clip}_[0-9][0-9].png"))
            if not fs:
                continue
            items = []
            for f in fs:
                a = load(f)
                H, W = a.shape[:2]
                b = bbox(a)
                if b is None:
                    continue
                s = nearest(a[b[1]:b[3], b[0]:b[2]], k, k)
                dx = ((b[0] + b[2]) / 2 - W / 2) * k
                dy = (b[3] - (H - 7)) * k
                items.append((s, dx, dy))
            if clip == "ShootFX":                          # đạn: ô riêng, neo giữa
                cells, side = to_cells({"ShootFX": [(s, 0, s.shape[0] / 2) for s, _, _ in items]})
                write_set(cells, side, f"{base}/Skins/{skin}/Frames", f"{STRIPS}/Player/{skin}", f"PLR_{skin}",
                          PLR_FPS, "Center", "38")
                continue
            groups[clip] = items
        hook = groups.pop("Hook", None)
        cells, side = to_cells(groups)
        write_set(cells, side, f"{base}/Skins/{skin}/Frames", f"{STRIPS}/Player/{skin}", f"PLR_{skin}", PLR_FPS, ppu="76")
        if hook:                                            # dây móc rất rộng -> ô riêng
            cells, side = to_cells({"Hook": hook})
            write_set(cells, side, f"{base}/Skins/{skin}/Frames", f"{STRIPS}/Player/{skin}", f"PLR_{skin}", PLR_FPS, ppu="76")
        # preview gif
        gif = os.path.join(PNY, "Animations", skin, f"Preview_{skin}.gif")
        if os.path.exists(gif):
            shutil.copy2(gif, f"{base}/Skins/{skin}/Preview_{skin}.gif")
    # thẻ & chân dung
    cd = f"{base}/Cards"
    os.makedirs(cd, exist_ok=True)
    for f in glob.glob(os.path.join(PNY, "Characters_Cards", "*.png")):
        shutil.copy2(f, cd)
    shutil.copy2(DEVIL_CARD, f"{cd}/Card_07_Devil_Poinpy.png")
    for f in glob.glob(os.path.join(PNY, "Large_Poses", "*.png")):
        os.makedirs(f"{base}/Large_Poses", exist_ok=True)
        shutil.copy2(f, f"{base}/Large_Poses")
    for f in glob.glob(os.path.join(PNY, "Asset_Pack_v1", "Portraits", "*.png")):
        os.makedirs(f"{base}/Portraits", exist_ok=True)
        shutil.copy2(f, f"{base}/Portraits")
    os.makedirs(f"{base}/Coop_Rope", exist_ok=True)
    shutil.copy2(os.path.join(PNY, "Asset_Pack_v1", "Rope_Coop", "Rope_Coop.png"), f"{base}/Coop_Rope/COOP_Rope_Poinpy.png")


# ---------------------------------------------------------------------------
# B. GACHA
# ---------------------------------------------------------------------------
def gacha():
    g = os.path.join(URS, "Gacha_Shop")
    leg = os.path.join(URS, "_Legacy_Make2D1_Bunny", "Gacha_Shop")
    os.makedirs(leg, exist_ok=True)
    for sub in ("Result", "Reveal"):
        if os.path.isdir(f"{g}/{sub}"):
            shutil.move(f"{g}/{sub}", f"{leg}/{sub}")
    os.makedirs(f"{leg}/Kit", exist_ok=True)
    for f in glob.glob(f"{g}/Kit/GACHA_Kit_Skin_Card_*.png"):
        shutil.move(f, f"{leg}/Kit/")
    p = os.path.join(STRIPS, "Gacha_Shop")
    if os.path.isdir(p):
        shutil.move(p, f"{leg}/Animation_Strips_Gacha")
    # thẻ skin Poinpy
    sc = f"{g}/Skin_Cards"
    os.makedirs(sc, exist_ok=True)
    cards = {}
    for i, skin in enumerate(SKINS, 1):
        src = DEVIL_CARD if skin == "Devil_Poinpy" else os.path.join(PNY, "Characters_Cards", f"Card_{i:02d}_{skin}.png")
        dst = f"{sc}/GACHA_SkinCard_{i:02d}_{skin}.png"
        shutil.copy2(src, dst)
        cards[skin] = load(dst)
    for f in glob.glob(os.path.join(PNY, "Asset_Pack_v1", "Rarity_Cards", "*.png")):
        shutil.copy2(f, f"{sc}/GACHA_Rarity_{os.path.basename(f)[5:]}")
    # mặt sau thẻ (3 frame gốc tím) -> phóng x3 nearest
    backs = [trim(load(f)) for f in sorted(glob.glob(f"{leg}/Reveal/GACHA_Card_Reveal_F0[0-2].png"))]
    backs = [nearest(b, 3, 3) for b in backs]
    os.makedirs(f"{g}/Card_Back", exist_ok=True)
    for i, b in enumerate(backs):
        save(b, f"{g}/Card_Back/GACHA_Card_Back_F{i:02d}.png")
    th = max(b.shape[0] for b in backs)
    for skin, card in cards.items():
        c = trim(card)
        c = cv2.resize(c, (round(c.shape[1] * th / c.shape[0]), th), interpolation=cv2.INTER_AREA)
        P = Pose(c)
        B = Pose(backs[-1])
        seq = [(backs[0], 0, 0), (backs[1], 0, 0), (backs[2], 0, 0),
               B.make(sx=0.55), B.make(sx=0.12), P.make(sx=0.12), P.make(sx=0.55),
               P.make(color=(255, 255, 255), k=0.6), P.make(color=(255, 255, 255), k=0.25), P.make()]
        seq = [(s, 0, 0) if not isinstance(s, tuple) else s for s in seq]
        cells, side = to_cells({"Reveal": seq})
        cells = {"Reveal": cells["Reveal"]}
        write_set(cells, side, f"{g}/Reveal/{skin}", f"{STRIPS}/Gacha_Shop", f"GACHA_{skin}",
                  {"Reveal": (12, False)}, "Center", "100")


# ---------------------------------------------------------------------------
# C. QUÁI & BOSS
# ---------------------------------------------------------------------------
RED, WHITE = (255, 60, 60), (255, 255, 255)
ENM_FPS = {"Idle": (6, True), "Move": (8, True), "Attack": (10, False), "Hurt": (12, False), "Die": (10, False)}
BOSS_FPS = {"Idle": (8, True), "Move": (8, True), "Telegraph": (10, False), "Attack": (10, False),
            "Hurt": (12, False), "Die": (8, False)}


def ground_set(P, alt):
    """P: tư thế chính, alt: list tư thế phụ (Pose) – quái đi trên mặt đất."""
    A = alt[0] if alt else P
    return {
        "Idle": [P.make(), P.make(sx=1.04, sy=0.96), A.make(), P.make(sx=0.97, sy=1.03)],
        "Move": [P.make(sx=1.10, sy=0.90), P.make(sx=0.94, sy=1.06, dy=-0.12), A.make(dy=-0.18),
                 P.make(sx=1.06, sy=0.94)],
        "Attack": [P.make(sx=1.16, sy=0.84), P.make(sx=0.90, sy=1.12, dy=-0.18, dx=0.05),
                   A.make(dy=-0.34, dx=0.14, rot=-8), A.make(dy=-0.18, dx=0.24, rot=-4),
                   P.make(sx=1.22, sy=0.80, dx=0.28), P.make(dx=0.22)],
        "Hurt": [P.make(color=RED, k=0.55), P.make(dx=-0.06, color=RED, k=0.25), P.make(dx=0.05),
                 P.make(color=WHITE, k=0.45), P.make()],
        "Die": [P.make(color=WHITE, k=0.6), P.make(sx=1.15, sy=0.82), P.make(sx=1.30, sy=0.55, alpha=0.8),
                P.make(sx=1.40, sy=0.35, alpha=0.5), P.make(sx=1.45, sy=0.2, alpha=0.2)],
    }


def flying_set(P, alt):
    A = alt[0] if alt else P
    return {
        "Idle": [P.make(), A.make(dy=-0.06), P.make(dy=-0.10), A.make(dy=-0.05)],
        "Move": [P.make(rot=-6), A.make(dy=-0.08, rot=-8), P.make(dy=-0.12, rot=-6), A.make(dy=-0.05, rot=-4)],
        "Attack": [P.make(dy=-0.18, sx=0.95, sy=1.06), A.make(dy=-0.26, rot=6), P.make(dy=-0.05, dx=0.18, rot=-25),
                   P.make(dy=0.06, dx=0.32, rot=-35), A.make(dy=-0.06, dx=0.26, rot=-10), P.make(dx=0.12)],
        "Hurt": [P.make(color=RED, k=0.55), P.make(dx=-0.06, dy=-0.04, color=RED, k=0.25), P.make(dx=0.05),
                 P.make(color=WHITE, k=0.45), P.make()],
        "Die": [P.make(color=WHITE, k=0.6), P.make(rot=25, dy=0.05), P.make(rot=60, dy=0.15, alpha=0.8),
                P.make(rot=100, dy=0.25, alpha=0.5), P.make(rot=140, dy=0.35, alpha=0.2)],
    }


def boss_set(P, alt, flying=False):
    A = alt[0] if alt else P
    B = alt[1] if len(alt) > 1 else A
    s = (flying_set if flying else ground_set)(P, alt)
    s["Idle"] = [P.make(), P.make(sx=1.03, sy=0.97), A.make() if flying else P.make(sx=1.05, sy=0.95),
                 P.make(sx=1.02, sy=0.98, dy=-0.02), P.make(sx=0.98, sy=1.02, dy=-0.03), P.make()]
    s["Telegraph"] = [P.make(color=RED, k=0.15), P.make(sx=1.05, sy=0.95, color=RED, k=0.35),
                      P.make(sx=1.08, sy=0.92, color=RED, k=0.55), P.make(sx=1.10, sy=0.90, color=WHITE, k=0.5)]
    s["Attack"] = [B.make(sx=1.1, sy=0.9), B.make(dy=-0.08, dx=0.05), P.make(dx=0.12, sx=1.06),
                   P.make(dx=0.14, sx=1.12, sy=0.92, color=WHITE, k=0.3), P.make(dx=0.08), P.make()]
    s["Die"] = s["Die"] + [P.make(alpha=0.0)]
    return s


ENEMY_FLY = {"Bat", "Bird", "Ghost"}


def enemies_and_bosses():
    E = os.path.join(URS, "Enemies")
    for d in sorted(glob.glob(f"{E}/*/")):
        name = os.path.basename(d.rstrip("/"))
        src = sorted(glob.glob(f"{d}ENM_{name}_Idle_F*.png"))
        if not src:
            continue
        os.makedirs(f"{d}_Source_Poses", exist_ok=True)
        for f in src:
            shutil.move(f, f"{d}_Source_Poses/")
        poses = [Pose(load(f)) for f in sorted(glob.glob(f"{d}_Source_Poses/*.png"))]
        P, alt = poses[0], poses[1:]
        sets = (flying_set if name in ENEMY_FLY else ground_set)(P, alt)
        cells, side = to_cells(sets)
        write_set(cells, side, f"{d}Frames", f"{STRIPS}/Enemies/{name}", f"ENM_{name}", ENM_FPS, ppu="38")
    old = os.path.join(STRIPS, "Enemies")
    for f in glob.glob(f"{old}/*/*_Idle_Strip_*.png"):
        if "_Idle_Strip_" in f and not os.path.basename(f).startswith("ENM_") is False:
            pass
    B = os.path.join(URS, "Bosses")
    specs = [("King_Slime", f"{B}/King_Slime/BOSS_King_Slime_01.png", [], False),
             ("Bat_King", f"{B}/Bat_King/BOSS_Bat_King_Main.png", [], True),
             ("Lava_Golem", f"{B}/Lava_Golem/BOSS_Lava_Golem_Main.png", [], False)]
    for name, main, alt, fly in specs:
        d = f"{B}/{name}"
        os.makedirs(f"{d}/_Source_Poses", exist_ok=True)
        for f in glob.glob(f"{d}/*.png"):
            if f != main:
                shutil.move(f, f"{d}/_Source_Poses/")
        P = Pose(load(main))
        sets = boss_set(P, [], fly)
        cells, side = to_cells(sets)
        write_set(cells, side, f"{d}/Frames", f"{STRIPS}/Bosses/{name}", f"BOSS_{name}", BOSS_FPS, ppu="38")


def clean_old_strips():
    """Bỏ dải Idle cũ của quái (chỉ 3-6 tư thế, ô khác) và dải boss ghép từ mảnh vụn."""
    for sub in ("Enemies", "Bosses"):
        p = os.path.join(STRIPS, sub)
        if os.path.isdir(p):
            shutil.rmtree(p)
    # bỏ dòng cũ trong manifest
    mf = os.path.join(STRIPS, "Strips_Manifest.csv")
    keep = []
    if os.path.exists(mf):
        rows = list(csv.reader(open(mf, encoding="utf-8")))[1:]
        for r in rows:
            if r[0].startswith(("Enemies", "Bosses", "Player_Animations", "Gacha_Shop")):
                continue
            keep.append(r + ["100" if r[0].startswith(("UI_", "HUD")) else "38"])
    return keep


if __name__ == "__main__":
    old_rows = clean_old_strips()
    player()
    gacha()
    enemies_and_bosses()
    with open(os.path.join(STRIPS, "Strips_Manifest.csv"), "w", newline="", encoding="utf-8") as fh:
        w = csv.writer(fh)
        w.writerow(["file", "frames", "cell_w", "cell_h", "strip_w", "strip_h", "pivot", "fps", "loop", "ppu"])
        w.writerows(old_rows + MANIFEST)
    for r in MANIFEST:
        print(f"{r[1]:>3}f {r[2]:>4}px  {r[0]}")
    print(len(MANIFEST), "strips mới")

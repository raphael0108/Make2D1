#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Make2D1 – cắt toàn bộ reference atlas thành sprite PNG trong suốt cho Unity
==========================================================================
Chạy:  python make_unity_sprites.py <thư_mục_Asset_e_đã_giải_nén> <thư_mục_xuất>
Yêu cầu: opencv-python, pillow, numpy (+ extract_core.py cùng thư mục)

Nguyên tắc:
- Mỗi atlas là vùng crop từ 1 trong 2 ảnh nguồn (00_Source_References). Script tự định vị
  atlas trong ảnh nguồn (template matching) và xử lý một cửa sổ RỘNG HƠN atlas 18px,
  nên sprite chạm mép atlas không bị xén; chỉ giữ sprite có tâm nằm trong atlas.
- Nền -> alpha; khung ô, đường kẻ, chữ nhãn/tiêu đề bị loại.
- Connected components + padding an toàn 6px; VFX/UI-animation giữ quầng sáng (alpha mềm).
- Chuỗi animation: mọi frame của cùng 1 hành động chung 1 canvas, neo đáy-giữa.
- Tile: khối vuông xuất bản gốc + bản chuẩn 32x32; props đặt trên canvas bội số 16.
- Frame đã cắt sẵn (PLR_Supplement_Row*_F*.png, rope sheet) được SAO CHÉP nguyên vẹn.
"""
import csv
import json
import math
import os
import shutil
import sys

import cv2
import numpy as np
from PIL import Image

import extract_core as E

PAD = 6
WIN = 18                 # mở rộng cửa sổ quanh atlas trong ảnh nguồn
REPORT = []              # (atlas, số sprite)
PREVIEWS = []            # (tên, ảnh BGR có khung đỏ)


# ---------------------------------------------------------------------------
# Tiện ích chung
# ---------------------------------------------------------------------------
def save(rgba, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(rgba, "RGBA").save(path, optimize=True)


def uniform(frames, anchor="bottom"):
    """Đưa các frame về chung 1 canvas; neo đáy-giữa (bottom) hoặc tâm (center)."""
    W = max(f.shape[1] for f in frames)
    H = max(f.shape[0] for f in frames)
    out = []
    for f in frames:
        c = np.zeros((H, W, 4), np.uint8)
        x = (W - f.shape[1]) // 2
        y = H - f.shape[0] if anchor == "bottom" else (H - f.shape[0]) // 2
        c[y:y + f.shape[0], x:x + f.shape[1]] = f
        out.append(c)
    return out


def save_sequence(frames, folder, base, anchor="bottom", strip=True):
    fr = uniform(frames, anchor)
    for i, f in enumerate(fr):
        save(f, f"{folder}/{base}_F{i:02d}.png")
    if strip and len(fr) > 1:
        save(np.hstack(fr), f"{folder}/_Strips/{base}_Strip_{len(fr)}f.png")
    return fr[0].shape[1], fr[0].shape[0]


class Sources:
    def __init__(self, root):
        self.root = root
        self.src = [E.load_rgba(f"{root}/00_Source_References/01_Complete_Asset_Overview_Source.png"),
                    E.load_rgba(f"{root}/00_Source_References/02_UI_Elements_Animation_Source.png")]

    def locate(self, atlas_path):
        t = cv2.imread(atlas_path)
        best = None
        for k, s in enumerate(self.src):
            r = cv2.matchTemplate(s[..., :3], t, cv2.TM_SQDIFF_NORMED)
            mn, _, loc, _ = cv2.minMaxLoc(r)
            if best is None or mn < best[0]:
                best = (mn, k, loc)
        mn, k, (x, y) = best
        if mn > 0.01:
            raise RuntimeError(f"Không định vị được {atlas_path} trong ảnh nguồn (err={mn:.4f})")
        return k, (x, y, x + t.shape[1], y + t.shape[0])

    def window(self, k, rect, grow=WIN):
        s = self.src[k]
        x0, y0, x1, y1 = rect
        X0, Y0 = max(0, x0 - grow), max(0, y0 - grow)
        X1, Y1 = min(s.shape[1], x1 + grow), min(s.shape[0], y1 + grow)
        return s[Y0:Y1, X0:X1].copy(), (X0, Y0), (x0 - X0, y0 - Y0, x1 - X0, y1 - Y0)


class Work:
    """Một atlas đã định vị: cửa sổ ảnh, mask foreground, toạ độ atlas trong cửa sổ."""

    def __init__(self, S, atlas_path=None, src_rect=None, src_k=0, text=True, image=None, bridge_k=3):
        if image is not None:                                   # ảnh độc lập (boss crops)
            self.img = image
            self.arect = (0, 0, image.shape[1], image.shape[0])
        else:
            if atlas_path:
                k, rect = S.locate(atlas_path)
            else:
                k, rect = src_k, src_rect
            self.img, self.off, self.arect = S.window(k, rect)
        self.fg, self.text_boxes = E.foreground(self.img[..., :3], text=text)
        raw = ~E.bg_mask(self.img[..., :3])
        raw = E.remove_frames_and_lines(raw, self.img[..., :3])
        self.removed = raw & ~self.fg                        # chữ/nhãn đã bị loại (để trả lại nếu nằm trong panel)
        self.fg = E.fill_small_holes(E.bridge(self.fg, bridge_k) & ~E.bg_mask_strict(self.img[..., :3]) | self.fg)
        self.boxes = []

    def a2w(self, r):
        """toạ độ atlas -> toạ độ cửa sổ"""
        ox, oy = self.arect[0], self.arect[1]
        return (r[0] + ox, r[1] + oy, r[2] + ox, r[3] + oy)

    def components(self, merge=1, rect=None, min_area=30, glow=False):
        if glow:
            core = E.glow_core(self.img[..., :3], self.fg)
            gs = E.split_glow(self.img[..., :3], self.fg, core, merge=merge, min_area=min_area)
        else:
            gs = E.groups(self.fg, merge=merge, min_area=min_area)
        x0, y0, x1, y1 = self.a2w(rect) if rect else self.arect
        ax0, ay0, ax1, ay1 = self.arect
        out = []
        h, w = self.fg.shape
        for g in gs:
            gw, gh = g[2] - g[0], g[3] - g[1]
            cx, cy = (g[0] + g[2]) / 2, (g[1] + g[3]) / 2
            if not (x0 <= cx < x1 and y0 <= cy < y1):
                continue
            touches = g[0] <= 0 or g[1] <= 0 or g[2] >= w or g[3] >= h
            if touches and min(gw, gh) < 14:                       # mảnh vụn của panel bên cạnh
                continue
            fillr = g[4].sum() / float(gw * gh)
            if max(gw, gh) >= 4 * max(1, min(gw, gh)) and (min(gw, gh) <= 8 or fillr < 0.25):   # sợi viền panel
                continue
            if rect is None and g[1] <= ay0 + 48 and g[0] < ax0 + 0.75 * (ax1 - ax0) and self._colorless(g):
                continue                                                # chữ tiêu đề
            if rect is None and g[3] <= ay0 + 48 and int(g[4].sum()) < 150:
                continue                                                # nét trang trí nhỏ trong dải tiêu đề
            out.append(g)
        return out

    def _colorless(self, g):
        hsv = cv2.cvtColor(self.img[..., :3], cv2.COLOR_BGR2HSV).astype(int)
        mm = g[4]
        colorful = (hsv[..., 1] > 90) & (hsv[..., 2] > 120) & ~((hsv[..., 0] >= 112) & (hsv[..., 0] <= 152))
        return colorful[mm].mean() < 0.10 and (g[3] - g[1]) <= 30

    def region_contrast(self, rect, thr=16, hull=False):
        """Tách vật thể trong 1 ô dựa trên độ chênh màu với nền của CHÍNH ô đó
        (dùng cho joystick: vòng đế tím-xám gần màu nền panel)."""
        x0, y0, x1, y1 = [int(v) for v in self.a2w(rect)]
        sub = self.img[y0:y1, x0:x1, :3]
        lab = cv2.cvtColor(sub, cv2.COLOR_BGR2LAB).astype(np.float32)
        refs = []
        for k in (1, 6):                                     # nền panel (mép ngoài) + nền ô (vành trong)
            ring = np.concatenate([lab[k:k + 2, k:-k].reshape(-1, 3), lab[-k - 2:-k, k:-k].reshape(-1, 3),
                                   lab[k:-k, k:k + 2].reshape(-1, 3), lab[k:-k, -k - 2:-k].reshape(-1, 3)])
            refs.append(np.median(ring, axis=0))
        fgl = np.ones(lab.shape[:2], bool)
        for ref in refs:
            fgl &= np.linalg.norm(lab - ref, axis=2) > thr
        fgl = cv2.morphologyEx(fgl.astype(np.uint8), cv2.MORPH_OPEN, np.ones((2, 2), np.uint8)) > 0
        n, lbl, st, _ = cv2.connectedComponentsWithStats(fgl.astype(np.uint8), connectivity=8)
        keep = np.zeros_like(fgl)
        h, w = fgl.shape
        for i in range(1, n):
            bx, by, bw, bh, a = st[i]
            if a < 12:
                continue
            if bx <= 0 or by <= 0 or bx + bw >= w or by + bh >= h:          # viền ô
                if a < 0.15 * h * w:
                    continue
            keep |= lbl == i
        keep = E.fill_small_holes(keep, max_hole=4000)
        if hull and keep.any():
            # nút/cần tròn: lấy mảng lớn nhất + tô kín bao lồi -> đĩa liền, bỏ mảnh rời ở góc ô
            n2, l2, s2, _ = cv2.connectedComponentsWithStats(keep.astype(np.uint8), connectivity=8)
            big = 1 + int(np.argmax(s2[1:, cv2.CC_STAT_AREA]))
            pts = cv2.findNonZero((l2 == big).astype(np.uint8))
            hm = np.zeros(keep.shape, np.uint8)
            cv2.fillConvexPoly(hm, cv2.convexHull(pts), 1)
            bx, by, bw, bh = cv2.boundingRect(pts)
            if hm.sum() > 0.88 * bw * bh:                     # gần vuông = còn dính nền ô -> giữ đĩa nội tiếp
                circ = np.zeros_like(hm)
                cv2.ellipse(circ, (bx + bw // 2, by + bh // 2), (bw // 2 - 3, bh // 2 - 3), 0, 0, 360, 1, -1)
                hm &= circ
            keep = hm > 0
        full = np.zeros(self.fg.shape, bool)
        full[y0:y1, x0:x1] = keep
        if not full.any():
            return None
        ys, xs = np.nonzero(full)
        return (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1, full)

    def region(self, rect, keep_text=False):
        """Gộp MỌI mảng có tâm nằm trong rect thành 1 sprite."""
        fg = self.fg
        if keep_text:
            fg = ~E.bg_mask(self.img[..., :3])
            fg = E.remove_frames_and_lines(fg, self.img[..., :3])
        x0, y0, x1, y1 = [int(round(v)) for v in self.a2w(rect)]
        clip = np.zeros_like(fg)
        clip[max(0, y0 - 3):y1 + 3, max(0, x0 - 3):x1 + 3] = True        # cho phép tràn 3px (quầng sáng/viền)
        fgc = fg & clip
        n, lbl, st, cen = cv2.connectedComponentsWithStats(fgc.astype(np.uint8), connectivity=8)
        m = np.zeros_like(fg)
        for i in range(1, n):
            if st[i, cv2.CC_STAT_AREA] < 4:
                continue
            cx, cy = cen[i]
            if x0 <= cx < x1 and y0 <= cy < y1:
                m |= lbl == i
        if not m.any():
            return None
        ys, xs = np.nonzero(m)
        return (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1, m)

    def cut(self, g, mode="hard"):
        x0, y0, x1, y1, m = g
        if (x1 - x0) * (y1 - y0) >= 2500:
            # chữ nằm GỌN trong sprite lớn (panel/bảng/nút lớn) là một phần của sprite -> trả lại
            inside = np.zeros_like(m)
            inside[y0 + 2:y1 - 2, x0 + 2:x1 - 2] = True
            n, lbl, st, _ = cv2.connectedComponentsWithStats((self.removed & inside).astype(np.uint8), connectivity=8)
            for i in range(1, n):
                bx, by, bw, bh, _ = st[i]
                if bx > x0 + 1 and by > y0 + 1 and bx + bw < x1 - 1 and by + bh < y1 - 1:
                    m = m | (lbl == i)
            m = E.fill_small_holes(m)
        self.boxes.append((x0, y0, x1, y1))
        rgba, _ = E.cutout(self.img, m, (x0, y0, x1, y1), pad=PAD, mode=mode)
        return rgba

    def preview(self, name):
        vis = self.img[..., :3].copy()
        dim = ~self.fg
        vis[dim] = (vis[dim] * 0.45).astype(np.uint8)
        x0, y0, x1, y1 = self.arect
        cv2.rectangle(vis, (x0, y0), (x1 - 1, y1 - 1), (255, 200, 0), 1)
        for b in self.text_boxes:
            cv2.rectangle(vis, (b[0], b[1]), (b[2], b[3]), (0, 200, 255), 1)
        for b in self.boxes:
            cv2.rectangle(vis, (int(b[0]) - 2, int(b[1]) - 2), (int(b[2]) + 1, int(b[3]) + 1), (0, 0, 255), 1)
        PREVIEWS.append((name, vis))


# ---------------------------------------------------------------------------
# Job: atlas chung (connected components, đánh số)
# ---------------------------------------------------------------------------
def job_components(S, atlas, folder, prefix, mode="hard", merge=1, min_area=30, split=None):
    """mode: cách cắt alpha ('hard' | 'glow'); split='glow': gom cụm theo lõi sáng (chỉ VFX thuần)."""
    w = Work(S, atlas)
    gs = w.components(merge=merge, min_area=min_area, glow=(split == "glow"))
    for i, g in enumerate(gs):
        save(w.cut(g, mode), f"{folder}/{prefix}_{i + 1:02d}.png")
    w.preview(prefix)
    REPORT.append((os.path.basename(atlas), len(gs)))
    return w


def job_named(S, atlas, folder, items, mode="hard", merge=1, previews_name=None, extra_components=None):
    """items: list of dict(kind='seq'|'region', name, rect, anchor, keep_text)."""
    w = Work(S, atlas)
    count = 0
    used = []
    for it in items:
        if it.get("kind") in ("region", "contrast"):
            g = (w.region_contrast(it["rect"], hull=it.get("hull", False)) if it["kind"] == "contrast"
                 else w.region(it["rect"], keep_text=it.get("keep_text", False)))
            if g is None:
                print("   ⚠ trống:", it["name"])
                continue
            save(w.cut(g, it.get("mode", mode)), f"{folder}/{it['name']}.png")
            count += 1
        else:
            gs = w.components(merge=it.get("merge", merge), rect=it["rect"], min_area=it.get("min_area", 30))
            gs.sort(key=lambda g: ((g[1] + g[3]) / 2 // it.get("row_h", 1000), g[0]))
            if not gs:
                print("   ⚠ trống:", it["name"])
                continue
            frames = [w.cut(g, it.get("mode", mode)) for g in gs]
            if it.get("separate"):
                for i, f in enumerate(frames):
                    save(f, f"{folder}/{it['name']}_{i + 1:02d}.png")
            else:
                save_sequence(frames, f"{folder}", it["name"], it.get("anchor", "bottom"))
            count += len(frames)
    w.preview(previews_name or os.path.basename(atlas).replace(".png", ""))
    REPORT.append((os.path.basename(atlas), count))
    return w


# ---------------------------------------------------------------------------
# Job: Tiles
# ---------------------------------------------------------------------------
def merge_tile_fragments(gs, max_side=48, gap=3):
    """Gộp các mảnh của CÙNG một ô tile (bị mạch vữa cắt rời) khi hộp gộp vẫn <= 1 ô."""
    gs = list(gs)
    changed = True
    while changed:
        changed = False
        for i in range(len(gs)):
            for j in range(i + 1, len(gs)):
                a, b = gs[i], gs[j]
                ux0, uy0 = min(a[0], b[0]), min(a[1], b[1])
                ux1, uy1 = max(a[2], b[2]), max(a[3], b[3])
                dx = max(0, max(a[0], b[0]) - min(a[2], b[2]))
                dy = max(0, max(a[1], b[1]) - min(a[3], b[3]))
                if dx <= gap and dy <= gap and max(ux1 - ux0, uy1 - uy0) <= max_side \
                        and min(a[2] - a[0], a[3] - a[1], b[2] - b[0], b[3] - b[1]) < 0.8 * max_side:
                    gs[i] = (ux0, uy0, ux1, uy1, a[4] | b[4])
                    del gs[j]
                    changed = True
                    break
            if changed:
                break
    gs.sort(key=lambda g: (g[1] // 12, g[0]))
    return gs


def job_tiles(S, atlas, folder, prefix):
    w = Work(S, atlas, bridge_k=5)
    gs = merge_tile_fragments(w.components(merge=0, min_area=12))
    nt = npr = 0
    for g in gs:
        x0, y0, x1, y1, m = g
        bw, bh = x1 - x0, y1 - y0
        fill = m.sum() / float(bw * bh)
        rgba = w.cut(g, "hard")
        if m.sum() < 120:                                   # mảnh vụn
            w.boxes.pop()
            continue
        sub = m[y0:y1, x0:x1]
        cs = max(3, int(0.22 * min(bw, bh)))
        corners = np.mean([sub[:cs, :cs].mean(), sub[:cs, -cs:].mean(), sub[-cs:, :cs].mean(), sub[-cs:, -cs:].mean()])
        bottom_full = sub[-cs:].mean() > 0.6                # khối tile: đáy đặc, góc dưới đầy
        if 0.72 <= bw / bh <= 1.4 and fill > 0.62 and 20 <= max(bw, bh) <= 52 and corners > 0.32 and bottom_full:
            nt += 1
            save(rgba, f"{folder}/Tiles_Original/{prefix}_Tile_{nt:02d}.png")
            core = rgba[PAD:-PAD, PAD:-PAD]
            t32 = cv2.resize(core, (32, 32), interpolation=cv2.INTER_AREA)
            t32[..., 3] = np.where(t32[..., 3] > 127, 255, 0).astype(np.uint8)
            save(t32, f"{folder}/Tiles_32x32/{prefix}_Tile_{nt:02d}.png")
        else:
            npr += 1
            H = int(math.ceil(rgba.shape[0] / 16.0) * 16)
            W = int(math.ceil(rgba.shape[1] / 16.0) * 16)
            c = np.zeros((H, W, 4), np.uint8)
            xo = (W - rgba.shape[1]) // 2
            c[H - rgba.shape[0]:, xo:xo + rgba.shape[1]] = rgba
            save(c, f"{folder}/Props/{prefix}_Prop_{npr:02d}.png")
    w.preview(prefix)
    REPORT.append((os.path.basename(atlas), nt + npr))
    return nt, npr


# ---------------------------------------------------------------------------
# Player (không có atlas riêng – cắt từ ảnh nguồn 01)
# ---------------------------------------------------------------------------
PLR_ROWS = [("Common_White", 88, 140), ("Rare_Blue", 144, 194), ("Epic_Pink", 200, 250), ("Legendary_Gold", 256, 312)]
PLR_COLS = [("Idle", 355, 474), ("Jump", 474, 583), ("Land", 583, 684)]


def job_player(S, out):
    w = Work(S, None, src_rect=(282, 82, 684, 314), src_k=0)
    for skin, y0, y1 in PLR_ROWS:
        for act, x0, x1 in PLR_COLS:
            r = (x0 - 282, y0 - 82, x1 - 282, y1 - 82)
            gs = w.components(merge=1, rect=r)
            gs.sort(key=lambda g: g[0])
            frames = [w.cut(g) for g in gs]
            if frames:
                save_sequence(frames, f"{out}/Player_Animations/Skins/{skin}", f"PLR_{skin}_{act}")
    w.preview("Player_Skins_from_Source01")
    REPORT.append(("Player & Skins (ảnh nguồn 01)", sum(1 for _ in w.boxes)))


def copy_supplement(root, out):
    sup = f"{root}/19_Supplemental_Assets/01_Player_Animations"
    clips = ["PLR_Idle_Supplement", "PLR_Aim_Fire_Supplement", "PLR_Jump_Fly_Supplement",
             "PLR_Hurt_Fall_Supplement", "PLR_Land_Rescue_Victory_Supplement", "PLR_Special_Buff_Supplement"]
    n = 0
    for r, clip in enumerate(clips, start=1):
        d = f"{out}/Player_Animations/Supplement/{clip}"
        os.makedirs(d, exist_ok=True)
        for f in range(8):
            srcf = f"{sup}/PLR_Supplement_Row{r}_F{f:02d}.png"
            if os.path.exists(srcf):
                shutil.copy2(srcf, f"{d}/{clip}_F{f:02d}.png")              # giữ nguyên pixel
                n += 1
        shutil.copy2(f"{sup}/{clip}.png", f"{d}/_Strips_{clip}_8f.png")
    shutil.copy2(f"{sup}/PLR_Supplement_Animation_Atlas_8x6.png",
                 f"{out}/Player_Animations/Supplement/PLR_Supplement_Animation_Atlas_8x6.png")
    for f in ("Player_Supplement_Animation_Manifest.csv", "Player_Supplement_Animation_Manifest.json"):
        shutil.copy2(f"{root}/19_Supplemental_Assets/{f}", f"{out}/Player_Animations/Supplement/{f}")
    # Co-op rope: giữ nguyên sheet + anchor, và tách 6 frame theo lưới 3x2 chính xác (không mất chất lượng)
    rd = f"{root}/19_Supplemental_Assets/02_Coop_Rope"
    od = f"{out}/Player_Animations/Coop_Rope"
    os.makedirs(od, exist_ok=True)
    shutil.copy2(f"{rd}/COOP_Elastic_Rope_Animation_3x2.png", f"{od}/COOP_Elastic_Rope_Animation_3x2.png")
    shutil.copy2(f"{rd}/COOP_Rope_Anchor.png", f"{od}/COOP_Rope_Anchor.png")
    sheet = np.array(Image.open(f"{rd}/COOP_Elastic_Rope_Animation_3x2.png").convert("RGBA"))
    ch, cw = sheet.shape[0] // 2, sheet.shape[1] // 3
    k = 0
    for r in range(2):
        for c in range(3):
            save(sheet[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw], f"{od}/COOP_Elastic_Rope_F{k:02d}.png")
            k += 1
    REPORT.append(("PLR_Supplement (sao chép nguyên vẹn)", n))
    REPORT.append(("COOP rope (sheet + 6 frame lưới)", 6))


# ---------------------------------------------------------------------------
# Boss tách riêng (Bat King, Lava Golem) – chỉ có trong Boss_Separated_References
# ---------------------------------------------------------------------------
def job_boss_crops(root, out):
    base = f"{root}/Boss_Separated_References"
    od = f"{out}/Bosses/_Source_Crops"
    os.makedirs(od, exist_ok=True)
    for f in ("00_Bosses_Overview.png", "01_Bat_King_Source_Crop.png", "02_Lava_Golem_Source_Crop.png",
              "README_VI.txt", "SOURCE_IMAGE_NOTE.txt"):
        shutil.copy2(f"{base}/{f}", f"{od}/{f}")
    specs = [("Bat_King", "01_Bat_King_Source_Crop.png", ["Idle", "Fly", "Shoot", "Dive", "Rain_Attack"]),
             ("Lava_Golem", "02_Lava_Golem_Source_Crop.png", ["Idle", "Punch", "Ground_Slam", "Fire_Beam", "Meteor_Rain"])]
    for boss, fn, labels in specs:
        img = E.load_rgba(f"{base}/{fn}")
        w = Work(None, image=img)
        # nhãn ở hàng đáy: lấy tâm x của các ô chữ phát hiện được ở 25% dưới cùng
        H = img.shape[0]
        lab = sorted([((b[0] + b[2]) / 2) for b in w.text_boxes if b[1] > 0.72 * H])
        gs = w.components(merge=2, min_area=60)
        gs = [g for g in gs if g[3] < 0.86 * H]
        if len(lab) >= len(labels):
            # gộp các ô chữ của nhãn nhiều từ ("Rain Attack") theo khoảng cách
            lab = cluster_1d(lab, len(labels))
            cuts = [(lab[i] + lab[i + 1]) / 2 for i in range(len(lab) - 1)]
        else:
            Wd = img.shape[1]
            cuts = [Wd * (i + 1) / len(labels) for i in range(len(labels) - 1)]
        buckets = {l: [] for l in labels}
        biggest = max(gs, key=lambda g: (g[2] - g[0]) * (g[3] - g[1]))
        for g in gs:
            if g is biggest:
                save(w.cut(g), f"{out}/Bosses/{boss}/BOSS_{boss}_Main.png")
                continue
            cx = (g[0] + g[2]) / 2
            col = int(np.searchsorted(cuts, cx))
            buckets[labels[col]].append(g)
        for l, lst in buckets.items():
            lst.sort(key=lambda g: (g[1] // 20, g[0]))
            frames = [w.cut(g) for g in lst]
            if frames:
                save_sequence(frames, f"{out}/Bosses/{boss}", f"BOSS_{boss}_{l}", "center")
        w.preview(f"Boss_{boss}")
        REPORT.append((fn, len(w.boxes)))


def cluster_1d(xs, k):
    xs = sorted(xs)
    while len(xs) > k:
        gaps = [xs[i + 1] - xs[i] for i in range(len(xs) - 1)]
        i = int(np.argmin(gaps))
        xs = xs[:i] + [(xs[i] + xs[i + 1]) / 2] + xs[i + 2:]
    return xs


# ---------------------------------------------------------------------------
# Cấu hình atlas
# ---------------------------------------------------------------------------
def run(root, out):
    S = Sources(root)
    A = lambda p: f"{root}/{p}"

    job_player(S, out)
    copy_supplement(root, out)

    # Enemies – tên theo nhãn ô
    en = [("Slime", (4, 60, 98, 182)), ("Mushroom", (98, 60, 212, 182)), ("Bird", (212, 60, 300, 182)),
          ("Cactus", (300, 60, 395, 182)), ("Bat", (4, 212, 124, 320)), ("Flower", (124, 212, 212, 320)),
          ("Ghost", (212, 212, 300, 320)), ("Snail", (300, 212, 395, 320))]
    job_named(S, A("02_Enemies/Enemies_Reference_Atlas.png"), f"{out}/Enemies",
              [dict(name=f"{n}/ENM_{n}_Idle", rect=r, row_h=55) for n, r in en])

    # Boss King Slime (atlas) + Bat King / Lava Golem (crop riêng)
    job_components(S, A("03_Bosses/Boss_Reference_Atlas.png"), f"{out}/Bosses/King_Slime", "BOSS_King_Slime", merge=1, min_area=60)
    job_boss_crops(root, out)

    job_named(S, A("04_Items_Fruits/Items_Fruits_Reference_Atlas.png"), f"{out}/Items_Fruits", [
        dict(kind="region", name="ITM_R1_C1", rect=(8, 34, 52, 90)),
        dict(kind="region", name="ITM_R1_C2", rect=(52, 34, 96, 90)),
        dict(kind="region", name="ITM_R1_C3", rect=(96, 34, 140, 90)),
        dict(kind="region", name="ITM_R1_C4", rect=(140, 34, 184, 90)),
        dict(kind="region", name="ITM_R1_C5", rect=(184, 34, 228, 90)),
        dict(kind="region", name="ITM_R1_C6", rect=(228, 34, 272, 90)),
        dict(kind="region", name="ITM_R1_C7", rect=(272, 34, 316, 90)),
        dict(kind="region", name="ITM_R2_C1", rect=(8, 90, 52, 135)),
        dict(kind="region", name="ITM_R2_C2", rect=(52, 90, 96, 135)),
        dict(kind="region", name="ITM_R2_C3", rect=(96, 90, 140, 135)),
        dict(kind="region", name="ITM_R2_C4", rect=(140, 90, 184, 135)),
        dict(kind="region", name="ITM_R2_C5", rect=(184, 90, 228, 135)),
        dict(kind="region", name="ITM_R2_C6", rect=(228, 90, 272, 135)),
        dict(kind="region", name="ITM_R2_C7", rect=(272, 90, 316, 135)),
        dict(kind="region", name="ITM_R3_C1", rect=(8, 135, 52, 181)),
        dict(kind="region", name="ITM_R3_C2", rect=(52, 135, 96, 181)),
        dict(kind="region", name="ITM_R3_C3", rect=(96, 135, 140, 181)),
        dict(kind="region", name="ITM_R3_C4", rect=(140, 135, 184, 181)),
        dict(kind="region", name="ITM_R3_C5", rect=(184, 135, 228, 181)),
        dict(kind="region", name="ITM_R3_C6", rect=(228, 135, 272, 181)),
        dict(kind="region", name="ITM_R3_C7", rect=(272, 135, 316, 181)),
        dict(kind="region", name="ITM_R4_C1", rect=(8, 181, 52, 228)),
        dict(kind="region", name="ITM_R4_C2", rect=(52, 181, 96, 228)),
        dict(kind="region", name="ITM_R4_C3", rect=(96, 181, 140, 228)),
        dict(kind="region", name="ITM_R4_C4", rect=(140, 181, 184, 228)),
        dict(kind="region", name="ITM_R4_C5", rect=(184, 181, 228, 228)),
        dict(kind="region", name="ITM_R4_C6", rect=(228, 181, 272, 228)),
        dict(kind="region", name="ITM_R4_C7", rect=(272, 181, 316, 228)),])
    job_tiles(S, A("05_Tiles_Environment/Tileset_Platforms_16x16_Reference_Atlas.png"), f"{out}/Tiles_Environment", "ENV_Platforms")
    job_tiles(S, A("05_Tiles_Environment/Environment_Tileset_16x16_Reference_Atlas.png"), f"{out}/Tiles_Environment", "ENV_Environment")

    job_components(S, A("06_Portals_Checkpoints/Portals_Checkpoints_Reference_Atlas.png"), f"{out}/Portals", "PORTAL_Atlas", merge=2, min_area=80)
    job_components(S, A("06_Portals_Checkpoints/Portals_Checkpoints_States_Reference.png"), f"{out}/Portals/States", "PORTAL_State", mode="glow", merge=3, min_area=80)

    job_components(S, A("07_VFX_Particles/VFX_Particles_Reference_Atlas.png"), f"{out}/VFX/Particles", "VFX_Particle", mode="glow", merge=2, split="glow")
    job_components(S, A("16_UI_Animation_Reference/InGame_Effects_Reference.png"), f"{out}/VFX/InGame_Effects", "VFX_InGame", mode="glow", merge=1)
    job_components(S, A("16_UI_Animation_Reference/Rope_Jump_FX_Animation_Reference.png"), f"{out}/VFX/Rope_Jump_FX", "VFX_RopeJump", mode="glow", merge=3)
    job_components(S, A("16_UI_Animation_Reference/UI_VFX_States_Reference.png"), f"{out}/VFX/UI_VFX", "VFX_UI", mode="glow", merge=4)

    # Nút: 4 trạng thái x 6 cột
    rows = [("Normal", 30, 76), ("Hover", 78, 124), ("Pressed", 126, 172), ("Disabled", 174, 222)]
    cols = [(86, 186), (200, 256), (262, 316), (320, 366), (372, 422), (424, 476)]
    items = []
    for ci, (x0, x1) in enumerate(cols, start=1):
        for st, y0, y1 in rows:
            items.append(dict(kind="region", name=f"States/BTN_{ci:02d}_{st}", rect=(x0, y0, x1, y1)))
    job_named(S, A("08_UI_Kit_Buttons/Button_States_Normal_Hover_Pressed_Disabled.png"), f"{out}/UI_Buttons", items)
    job_components(S, A("08_UI_Kit_Buttons/UI_Kit_Buttons_Reference_Atlas.png"), f"{out}/UI_Buttons/Kit", "UI_Button", merge=1)

    # HUD
    job_components(S, A("09_HUD/HUD_Reference_Atlas.png"), f"{out}/HUD/Kit", "HUD_Element", merge=1)
    job_named(S, A("09_HUD/HUD_States_Heart_Coin_Combo_Timer.png"), f"{out}/HUD", [
        dict(kind="contrast", name="Heart/HUD_Heart_Big_F00", rect=(99, 50, 141, 85)),
        dict(kind="contrast", name="Heart/HUD_Heart_Big_F01", rect=(143, 50, 185, 85)),
        dict(kind="contrast", name="Heart/HUD_Heart_Big_F02", rect=(185, 50, 227, 85)),
        dict(kind="contrast", name="Heart/HUD_Heart_Big_F03", rect=(227, 50, 269, 85)),
        dict(kind="contrast", name="Heart/HUD_Heart_Big_F04", rect=(271, 50, 313, 85)),
        dict(kind="contrast", name="Heart/HUD_Heart_Small_F00", rect=(99, 85, 141, 110)),
        dict(kind="contrast", name="Heart/HUD_Heart_Small_F01", rect=(143, 85, 185, 110)),
        dict(kind="contrast", name="Heart/HUD_Heart_Small_F02", rect=(185, 85, 227, 110)),
        dict(kind="contrast", name="Heart/HUD_Heart_Small_F03", rect=(227, 85, 269, 110)),
        dict(kind="contrast", name="Heart/HUD_Heart_Small_F04", rect=(271, 85, 313, 110)),
        dict(kind="region", name="Coin/HUD_Coin_Spin_F00", rect=(99, 112, 141, 162)),
        dict(kind="region", name="Coin/HUD_Coin_Spin_F01", rect=(143, 112, 185, 162)),
        dict(kind="region", name="Coin/HUD_Coin_Spin_F02", rect=(185, 112, 227, 162)),
        dict(kind="region", name="Coin/HUD_Coin_Spin_F03", rect=(227, 112, 269, 162)),
        dict(kind="region", name="Coin/HUD_Coin_Spin_F04", rect=(271, 112, 313, 162)),

        dict(kind="region", name="Combo/HUD_Combo_Bar", rect=(98, 165, 315, 207), keep_text=True),
        dict(name="Timer/HUD_Timer_Tick", rect=(98, 207, 315, 265), anchor="center", merge=2)])

    job_named(S, A("10_Joystick_Controls/Joystick_Controls_Reference_Atlas.png"), f"{out}/Joystick", [
        dict(kind="contrast", name="JOY_Stick_Base", hull=True, rect=(8, 52, 110, 158)),
        dict(kind="contrast", name="JOY_Jump_Button", hull=True, rect=(108, 62, 192, 150))])
    job_named(S, A("10_Joystick_Controls/Joystick_Controls_States.png"), f"{out}/Joystick/States", [
        dict(kind="contrast", name="JOY_Stick_Idle", hull=True, rect=(10, 46, 103, 141)),
        dict(kind="contrast", name="JOY_Stick_Touch", hull=True, rect=(103, 46, 197, 141)),
        dict(kind="contrast", name="JOY_DPad_Direction", hull=True, rect=(10, 148, 103, 243)),
        dict(kind="contrast", name="JOY_Jump_Pressed", hull=True, rect=(103, 148, 197, 243))])

    # Gacha
    job_named(S, A("11_Gacha_Shop/Gacha_Machine_Shaking_Spinning_Result_Reference.png"), f"{out}/Gacha_Shop", [
        dict(kind="region", name="Machine/GACHA_Machine_Idle", rect=(8, 55, 152, 206)),
        dict(kind="region", name="Machine/GACHA_Machine_Shake", rect=(152, 55, 302, 206), mode="glow"),
        dict(kind="region", name="Machine/GACHA_Machine_Spin", rect=(302, 55, 460, 206), mode="glow"),
        dict(kind="region", name="Result/GACHA_Result_Card_01", rect=(480, 72, 525, 150)),
        dict(kind="region", name="Result/GACHA_Result_Card_02", rect=(530, 72, 575, 150)),
        dict(kind="region", name="Result/GACHA_Result_Card_03", rect=(580, 72, 628, 150)),
        dict(kind="region", name="Result/GACHA_Result_Card_04", rect=(480, 154, 525, 232)),
        dict(kind="region", name="Result/GACHA_Result_Card_05", rect=(530, 154, 575, 232)),
        dict(kind="region", name="Result/GACHA_Result_Card_06", rect=(580, 154, 628, 232)),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F00", rect=(12, 236, 60, 300), mode="glow"),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F01", rect=(77, 236, 125, 300), mode="glow"),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F02", rect=(142, 236, 192, 300), mode="glow"),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F03", rect=(202, 236, 250, 300), mode="glow"),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F04", rect=(265, 236, 312, 300), mode="glow"),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F05", rect=(327, 236, 375, 300), mode="glow"),
        dict(kind="region", name="Reveal/GACHA_Card_Reveal_F06", rect=(390, 236, 438, 300), mode="glow"),

        dict(name="Shop_UI/GACHA_Shop_UI", rect=(466, 232, 646, 314), separate=True, merge=2, min_area=150)])
    job_named(S, A("11_Gacha_Shop/Gacha_Shop_Reference_Atlas.png"), f"{out}/Gacha_Shop/Kit", [
        dict(kind="region", name="GACHA_Kit_Machine", rect=(8, 35, 108, 192)),
        dict(kind="region", name="GACHA_Kit_Draw_1x", rect=(112, 55, 208, 113), keep_text=True),
        dict(kind="region", name="GACHA_Kit_Draw_10x", rect=(112, 115, 208, 175), keep_text=True),
        dict(kind="region", name="GACHA_Kit_Skin_Card_01", rect=(221, 45, 272, 119)),
        dict(kind="region", name="GACHA_Kit_Skin_Card_02", rect=(273, 45, 323, 119)),
        dict(kind="region", name="GACHA_Kit_Skin_Card_03", rect=(324, 45, 374, 119)),
        dict(kind="region", name="GACHA_Kit_Skin_Card_04", rect=(221, 120, 272, 194)),
        dict(kind="region", name="GACHA_Kit_Skin_Card_05", rect=(273, 120, 323, 194)),
        dict(kind="region", name="GACHA_Kit_Skin_Card_06", rect=(324, 120, 374, 194)),])

    job_components(S, A("12_Popups/Popups_Reference_Atlas.png"), f"{out}/Popups", "POPUP_Atlas", merge=2)
    job_components(S, A("12_Popups/Popup_States_Confirm_Reward.png"), f"{out}/Popups/States", "POPUP_State", merge=2)

    job_components(S, A("13_HUB_Menu_ModeSelect/HUB_Main_Menu_Reference_Atlas.png"), f"{out}/Menus/HUB_Main", "MENU_HUB", merge=2)
    job_components(S, A("13_HUB_Menu_ModeSelect/Menu_HUB_Buttons_Reference.png"), f"{out}/Menus/HUB_Buttons", "MENU_HUB_Btn", merge=2)
    job_components(S, A("13_HUB_Menu_ModeSelect/Mode_Select_Reference_Atlas.png"), f"{out}/Menus/Mode_Select", "MENU_Mode", merge=2)

    job_components(S, A("14_InGame_Panels/InGame_Pause_GameOver_Reference_Atlas.png"), f"{out}/Panels/InGame", "PANEL_InGame", merge=2)
    job_components(S, A("14_InGame_Panels/Pause_GameOver_Achievement_Notification_Tips_Quest.png"), f"{out}/Panels/InGame_States", "PANEL_State", merge=2)
    job_components(S, A("15_Settings_Achievements_Leaderboard/Settings_Reference_Atlas.png"), f"{out}/Panels/Settings", "PANEL_Settings", merge=2)
    job_components(S, A("15_Settings_Achievements_Leaderboard/Settings_UI_States_Reference.png"), f"{out}/Panels/Settings_States", "PANEL_SettingsState", merge=2)
    job_components(S, A("15_Settings_Achievements_Leaderboard/Achievement_Reference_Atlas.png"), f"{out}/Panels/Achievement", "PANEL_Achievement", merge=2)
    job_components(S, A("15_Settings_Achievements_Leaderboard/Leaderboard_Reference_Atlas.png"), f"{out}/Panels/Leaderboard", "PANEL_Leaderboard", merge=2)
    job_components(S, A("15_Settings_Achievements_Leaderboard/Leaderboard_Friends_Global_Reference.png"), f"{out}/Panels/Leaderboard_States", "PANEL_LeaderboardState", merge=2)
    job_components(S, A("15_Settings_Achievements_Leaderboard/Other_Icons_Reference.png"), f"{out}/Icons", "ICON", merge=1)

    # metadata gốc
    md = f"{out}/_Metadata"
    os.makedirs(md, exist_ok=True)
    for f in os.listdir(f"{root}/17_Unity_Metadata"):
        shutil.copy2(f"{root}/17_Unity_Metadata/{f}", f"{md}/{f}")


if __name__ == "__main__":
    root, out = sys.argv[1], sys.argv[2]
    run(root, out)
    os.makedirs(f"{out}/_QA_Previews", exist_ok=True)
    for name, vis in PREVIEWS:
        cv2.imwrite(f"{out}/_QA_Previews/{name}_bbox.png", cv2.resize(vis, None, fx=2, fy=2, interpolation=cv2.INTER_NEAREST))
    with open(f"{out}/_QA_Previews/extraction_report.csv", "w", newline="", encoding="utf-8") as fh:
        wtr = csv.writer(fh)
        wtr.writerow(["atlas", "sprites"])
        wtr.writerows(REPORT)
    for a, n in REPORT:
        print(f"  {n:>4}  {a}")

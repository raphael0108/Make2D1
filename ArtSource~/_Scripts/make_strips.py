#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Nối các frame *_F##.png của từng hành động thành 1 dải ngang (sprite strip) cho Unity.
  - Ô VUÔNG, mọi ô cùng cỡ = cạnh lớn nhất của các frame, làm tròn lên bội số 16.
  - Frame nối liền nhau, không khoảng cách, nền trong suốt.
  - Nhân vật/quái/boss: neo đáy-giữa (pivot Bottom Center); HUD/thẻ/dây/nút: neo giữa.
  - Frame giữ nguyên pixel (không co giãn) -> không giảm chất lượng.
Chạy: python make_strips.py <thư_mục_Unity_Ready_Sprites>
"""
import csv
import glob
import math
import os
import re
import shutil
import sys

import numpy as np
from PIL import Image

ROOT = sys.argv[1]
OUT = os.path.join(ROOT, "Animation_Strips")

FPS = [("Player_Animations/Skins", "_Idle", 8, True), ("Player_Animations/Skins", "_Jump", 10, False),
       ("Player_Animations/Skins", "_Land", 12, False), ("Player_Animations/Supplement", "PLR_Idle", 8, True),
       ("Player_Animations/Supplement", "", 10, False), ("Player_Animations/Coop_Rope", "", 10, True),
       ("Enemies", "", 6, True), ("Bosses", "_Idle", 10, True), ("Bosses", "_Fly", 10, True), ("Bosses", "", 10, False),
       ("HUD/Coin", "", 10, True), ("HUD", "", 8, False), ("Gacha_Shop", "", 10, False), ("UI_Buttons", "", 0, False)]


def fps_for(rel, name):
    for folder, key, fps, loop in FPS:
        if rel.startswith(folder) and key in name:
            return fps, loop
    return 10, False


def anchor_for(rel):
    return "bottom" if rel.startswith(("Player_Animations/Skins", "Player_Animations/Supplement", "Enemies", "Bosses")) else "center"


def bbox(a):
    ys, xs = np.nonzero(a[..., 3])
    return (xs.min(), ys.min(), xs.max() + 1, ys.max() + 1) if len(xs) else None


def build(frames, anchor):
    """Mọi frame cùng 1 nhóm đã chung canvas -> cắt theo bbox HỢP (giữ vị trí tương đối),
    rồi đặt vào ô vuông bội số 16."""
    arrs = [np.array(Image.open(f).convert("RGBA")) for f in frames]
    H = max(a.shape[0] for a in arrs)
    W = max(a.shape[1] for a in arrs)
    canv = []
    for a in arrs:                                   # đồng bộ canvas (neo đáy-giữa / giữa)
        c = np.zeros((H, W, 4), np.uint8)
        x = (W - a.shape[1]) // 2
        y = H - a.shape[0] if anchor == "bottom" else (H - a.shape[0]) // 2
        c[y:y + a.shape[0], x:x + a.shape[1]] = a
        canv.append(c)
    bs = [b for b in (bbox(c) for c in canv) if b]
    x0 = min(b[0] for b in bs); y0 = min(b[1] for b in bs)
    x1 = max(b[2] for b in bs); y1 = max(b[3] for b in bs)
    cx = (x0 + x1) / 2.0
    side = max(x1 - x0, y1 - y0) + 4                  # chừa 2px mỗi bên
    side = int(math.ceil(side / 16.0) * 16)
    cells = []
    for c in canv:
        crop = c[y0:y1, x0:x1]
        cell = np.zeros((side, side, 4), np.uint8)
        ox = int(round(side / 2.0 - (cx - x0)))
        oy = side - 2 - crop.shape[0] if anchor == "bottom" else (side - crop.shape[0]) // 2
        cell[oy:oy + crop.shape[0], ox:ox + crop.shape[1]] = crop
        cells.append(cell)
    return np.hstack(cells), side


def main():
    # gom nhóm frame *_F##.png
    groups = {}
    for f in glob.glob(os.path.join(ROOT, "**", "*_F[0-9][0-9].png"), recursive=True):
        if "Animation_Strips" in f:
            continue
        key = re.sub(r"_F\d+\.png$", "", f)
        groups.setdefault(key, []).append(f)
    # nút 4 trạng thái
    for n in sorted(set(re.sub(r"_(Normal|Hover|Pressed|Disabled)\.png$", "", f)
                        for f in glob.glob(os.path.join(ROOT, "UI_Buttons", "States", "BTN_*.png")))):
        groups[n + "_States"] = [f"{n}_{s}.png" for s in ("Normal", "Hover", "Pressed", "Disabled")]

    rows = []
    for key in sorted(groups):
        frames = sorted(groups[key]) if not key.endswith("_States") else groups[key]
        rel = os.path.relpath(os.path.dirname(frames[0]), ROOT).replace(os.sep, "/")
        name = os.path.basename(key)
        anchor = anchor_for(rel)
        strip, side = build(frames, anchor)
        fps, loop = fps_for(rel, name)
        cat = rel.split("/")[0]
        if rel.startswith("Player_Animations/Supplement"):
            sub = "Player_Animations/Supplement"
        else:
            sub = rel
        fn = f"{name}_Strip_{len(frames)}f_{side}px.png"
        os.makedirs(os.path.join(OUT, sub), exist_ok=True)
        Image.fromarray(strip, "RGBA").save(os.path.join(OUT, sub, fn), optimize=True)
        rows.append([f"{sub}/{fn}", len(frames), side, side, strip.shape[1], strip.shape[0],
                     "Bottom Center" if anchor == "bottom" else "Center", fps if fps else "-", "loop" if loop else "once"])
    with open(os.path.join(OUT, "Strips_Manifest.csv"), "w", newline="", encoding="utf-8") as fh:
        w = csv.writer(fh)
        w.writerow(["file", "frames", "cell_w", "cell_h", "strip_w", "strip_h", "pivot", "fps", "loop"])
        w.writerows(rows)
    with open(os.path.join(OUT, "README_STRIPS.txt"), "w", encoding="utf-8") as fh:
        fh.write(
            "ANIMATION STRIPS – mỗi file = 1 hành động, các frame VUÔNG cùng cỡ nối liền theo hàng ngang.\n"
            "Tên file: <Clip>_Strip_<số frame>f_<cạnh ô>px.png  (ví dụ ENM_Slime_Idle_Strip_4f_48px.png)\n\n"
            "Import Unity:\n"
            "  Texture Type = Sprite (2D and UI), Sprite Mode = Multiple, Filter Mode = Point (no filter),\n"
            "  Compression = None, Mip Maps = Off, PPU theo UNITY_IMPORT_GUIDE.txt.\n"
            "  Sprite Editor -> Slice -> Grid By Cell Size: X = Y = <cạnh ô>, Offset = 0, Padding = 0,\n"
            "  Pivot = cột 'pivot' trong Strips_Manifest.csv.\n"
            "  Chọn hết sprite con -> kéo vào Scene -> lưu Animation Clip; Samples = cột 'fps'.\n"
            "Frame lẻ gốc (*_F##.png) vẫn giữ nguyên trong các thư mục cũ.\n")
    return rows


if __name__ == "__main__":
    # bỏ các dải cũ (ô không vuông) để tránh trùng lặp
    for d in glob.glob(os.path.join(ROOT, "**", "_Strips"), recursive=True):
        shutil.rmtree(d)
    for f in glob.glob(os.path.join(ROOT, "Player_Animations", "Supplement", "*", "_Strips_*.png")):
        os.remove(f)
    rows = main()
    for r in rows:
        print(f"{r[1]:>3}f  {r[2]:>4}px  {r[0]}")
    print(len(rows), "strips")

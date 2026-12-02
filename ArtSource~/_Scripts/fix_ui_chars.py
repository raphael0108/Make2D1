#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Thay nhân vật thỏ (Make2D1) trong Menus / Panels / Popups / HUD bằng mèo Poinpy.
Cách làm cho mỗi chỗ: xoá vùng thỏ (inpaint nền xung quanh) -> dán mèo Poinpy (nearest)
-> dán lại các chi tiết cần giữ (nút, hộp quà, cà rốt...) lên trên.
Bản gốc được lưu vào _Legacy_Make2D1_Bunny/UI_Originals/.
Chạy: python fix_ui_chars.py <Unity_Ready_Sprites> <Poinpy_Unity_Assets>
"""
import os
import shutil
import sys

import cv2
import numpy as np
from PIL import Image

URS, PNY = sys.argv[1], sys.argv[2]
LEG = os.path.join(URS, "_Legacy_Make2D1_Bunny", "UI_Originals")


def load(p):
    return np.array(Image.open(p).convert("RGBA"))


def trim(a):
    ys, xs = np.nonzero(a[..., 3] > 8)
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def fit(a, w=None, h=None):
    """Co giãn giữ tỉ lệ (INTER_AREA khi thu nhỏ để không vỡ nét, nearest khi phóng)."""
    H, W = a.shape[:2]
    k = min((w or 1e9) / W, (h or 1e9) / H)
    interp = cv2.INTER_AREA if k < 1 else cv2.INTER_NEAREST
    out = cv2.resize(a, (max(1, round(W * k)), max(1, round(H * k))), interpolation=interp)
    out[..., 3] = np.where(out[..., 3] > 110, 255, 0).astype(np.uint8)       # alpha cứng kiểu pixel art
    return out


def over(dst, spr, x, y):
    H, W = dst.shape[:2]
    h, w = spr.shape[:2]
    xa, ya, xb, yb = max(0, x), max(0, y), min(W, x + w), min(H, y + h)
    s = spr[ya - y:yb - y, xa - x:xb - x].astype(np.float32)
    d = dst[ya:yb, xa:xb].astype(np.float32)
    a = s[..., 3:4] / 255.0
    d[..., :3] = s[..., :3] * a + d[..., :3] * (1 - a)
    d[..., 3:4] = np.maximum(d[..., 3:4], s[..., 3:4])
    dst[ya:yb, xa:xb] = d.astype(np.uint8)
    return dst


def erase(img, rect, keep=None, shape="rect"):
    """Inpaint vùng rect (trừ pixel keep) bằng màu nền xung quanh."""
    x0, y0, x1, y1 = rect
    m = np.zeros(img.shape[:2], np.uint8)
    if shape == "ellipse":
        cv2.ellipse(m, ((x0 + x1) // 2, (y0 + y1) // 2), ((x1 - x0) // 2, (y1 - y0) // 2), 0, 0, 360, 255, -1)
    else:
        m[y0:y1, x0:x1] = 255
    m[img[..., 3] < 128] = 0                     # chỉ vùng đang có nền đục
    if keep is not None:
        m[keep] = 0
    rgb = cv2.cvtColor(img[..., :3], cv2.COLOR_RGBA2BGR) if False else img[..., :3][..., ::-1].copy()
    fill = cv2.inpaint(rgb, m, 6, cv2.INPAINT_TELEA)
    # làm phẳng nhẹ vùng đã lấp để không thành vệt
    blur = cv2.GaussianBlur(fill, (0, 0), 2.0)
    out = img.copy()
    sel = m > 0
    out[..., :3][sel] = blur[..., ::-1][sel]
    return out


def keep_mask(img, rect, kind):
    x0, y0, x1, y1 = rect
    hsv = cv2.cvtColor(np.ascontiguousarray(img[..., :3]), cv2.COLOR_RGB2HSV).astype(int)
    H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    m = np.zeros(img.shape[:2], bool)
    sub = np.zeros_like(m)
    sub[y0:y1, x0:x1] = True
    if kind == "gift":            # hộp quà: tím/vàng/cam/đỏ đậm, không phải hồng nhạt của thỏ
        m = sub & (S > 120) & (V > 90) & ~((H >= 150) & (H <= 175) & (S < 170))
    elif kind == "carrot":        # cà rốt / đồ ăn: cam-đỏ-vàng-xanh lá
        m = sub & (S > 120) & (((H <= 25) | (H >= 170)) | ((H >= 35) & (H <= 90)))
    m = cv2.dilate(m.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    return m


# ---- nguồn mèo Poinpy -------------------------------------------------------
PORT = {k: trim(load(f"{PNY}/Asset_Pack_v1/Portraits/Portrait_{k}.png"))
        for k in ("Classic_Cat", "Sakura_Cat", "Galaxy_Cat", "Golden_King")}
POSE = {k: trim(load(f"{PNY}/Large_Poses/Pose_01_Classic_Cat.png")) for k in ("Classic_Cat",)}
ICON = [trim(load(f"{PNY}/Asset_Pack_v1/UI_Icons/{n}.png"))
        for n in ("01_head_classic", "02_head_ribbon", "03_head_royal", "04_head_king")]


def head(name, frac=0.62):
    p = PORT[name]
    return p[:int(p.shape[0] * frac)]          # phần đầu + vai (kiểu ló đầu như thỏ cũ)


def place(img, spr, cx, bottom):
    return over(img, spr, int(round(cx - spr.shape[1] / 2)), int(round(bottom - spr.shape[0])))


JOBS = []


def job(rel):
    def deco(fn):
        JOBS.append((rel, fn))
        return fn
    return deco


def hfill(im, rect, keep=None):
    """Lấp vùng bằng nội suy ngang giữa 2 mép trái/phải (nền trời/cảnh xa) – không loang màu."""
    x0, y0, x1, y1 = rect
    out = im.copy()
    L = im[y0:y1, x0 - 1, :3].astype(np.float32)
    R = im[y0:y1, x1, :3].astype(np.float32)
    t = np.linspace(0, 1, x1 - x0)[None, :, None]
    fill = (L[:, None, :] * (1 - t) + R[:, None, :] * t).astype(np.uint8)
    reg = out[y0:y1, x0:x1]
    m = np.ones(reg.shape[:2], bool) if keep is None else ~keep[y0:y1, x0:x1]
    reg[..., :3][m] = fill[m]
    return out


@job("Menus/HUB_Buttons/MENU_HUB_Btn_01.png")          # màn hình tiêu đề: thỏ ló đầu
def _(im):
    hsv = cv2.cvtColor(np.ascontiguousarray(im[..., :3]), cv2.COLOR_RGB2HSV).astype(int)
    ribbon = np.zeros(im.shape[:2], bool)
    ribbon[:72] = (hsv[:72, :, 1] > 90) & ((hsv[:72, :, 0] < 14) | (hsv[:72, :, 0] > 155))
    ribbon = cv2.dilate(ribbon.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
    im = hfill(im, (142, 64, 232, 127), keep=ribbon)
    return place(im, fit(head("Classic_Cat"), w=74, h=62), 186, 128)


@job("Menus/HUB_Buttons/MENU_HUB_Btn_04.png")          # icon nút
def _(im):
    h, w = im.shape[:2]
    out = np.zeros_like(im)
    return place(out, fit(ICON[0], w=w - 2, h=h - 2), w / 2, h - 1)


@job("Menus/HUB_Main/MENU_HUB_01.png")                 # HUB: thỏ đứng trên gốc cây
def _(im):
    im = erase(im, (28, 84, 108, 184))
    return place(im, fit(POSE["Classic_Cat"], h=100), 66, 182)


@job("Menus/Mode_Select/MENU_Mode_01.png")             # Solo / Co-op
def _(im):
    im = erase(im, (26, 64, 80, 116))
    im = erase(im, (128, 64, 184, 116))
    im = place(im, fit(head("Classic_Cat", 0.75), w=54, h=56), 52, 116)
    return place(im, fit(head("Sakura_Cat", 0.75), w=54, h=56), 156, 116)


@job("Panels/InGame/PANEL_InGame_01.png")              # Game Over
def _(im):
    im = erase(im, (24, 126, 80, 196))
    return place(im, fit(head("Classic_Cat", 0.75), w=56, h=62), 52, 196)


@job("Panels/InGame_States/PANEL_State_01.png")        # nhân vật Game Over (đứng riêng)
def _(im):
    h, w = im.shape[:2]
    out = np.zeros_like(im)
    return place(out, fit(POSE["Classic_Cat"], w=w - 10, h=h - 10), w / 2, h - 5)


@job("Panels/InGame_States/PANEL_State_09.png")        # thông báo +100: ló đầu cạnh đồ ăn
def _(im):
    keep = keep_mask(im, (0, 40, im.shape[1], im.shape[0]), "carrot")
    out = im.copy()
    a = out[..., 3] > 0
    out[a & ~keep] = 0                                  # nền trong suốt: bỏ thỏ, giữ đồ ăn
    spr = fit(head("Classic_Cat", 0.7), w=60, h=62)
    base = np.zeros_like(out)
    place(base, spr, 54, 66)
    return over(base, out, 0, 0)


@job("Panels/Leaderboard/PANEL_Leaderboard_01.png")
def _(im):
    for i, (y0, y1) in enumerate([(103, 126), (133, 156), (162, 185)]):
        im = erase(im, (54, y0, 80, y1))
        im = place(im, fit(ICON[i], w=24, h=23), 67, y1)
    return im


@job("Panels/Leaderboard_States/PANEL_LeaderboardState_01.png")
def _(im):
    for i, (y0, y1) in enumerate([(14, 53), (60, 98), (106, 146)]):
        im = erase(im, (39, y0, 77, y1))
        im = place(im, fit(ICON[i], w=36, h=37), 58, y1 - 1)
    return im


@job("Popups/POPUP_Atlas_01.png")                      # Reward: ôm hộp quà
def _(im):
    keep = keep_mask(im, (58, 100, 112, 142), "gift")
    orig = im.copy()
    im = erase(im, (52, 73, 118, 142), keep=keep)
    im = place(im, fit(head("Classic_Cat", 0.85), w=66, h=72), 85, 142)
    gift = np.zeros_like(orig)
    gift[keep] = orig[keep]
    return over(im, gift, 0, 0)


@job("Popups/POPUP_Atlas_02.png")                      # Confirm (nút đè lên dưới)
def _(im):
    orig = im.copy()
    im = erase(im, (38, 64, 124, 118))
    im = place(im, fit(head("Classic_Cat", 0.62), w=72, h=58), 79, 120)
    btn = np.zeros_like(orig)
    btn[118:] = orig[118:]
    return over(im, btn, 0, 0)


@job("Popups/States/POPUP_State_01.png")               # Confirm (đầu ở trên)
def _(im):
    im = erase(im, (42, 20, 106, 84))
    return place(im, fit(head("Classic_Cat", 0.62), w=60, h=60), 73, 82)


@job("HUD/Kit/HUD_Element_06.png")                     # nhân vật HUD
def _(im):
    h, w = im.shape[:2]
    out = np.zeros_like(im)
    return place(out, fit(POSE["Classic_Cat"], w=w - 10, h=h - 10), w / 2, h - 5)


if __name__ == "__main__":
    os.makedirs(LEG, exist_ok=True)
    for rel, fn in JOBS:
        p = os.path.join(URS, rel)
        bak = os.path.join(LEG, rel)
        os.makedirs(os.path.dirname(bak), exist_ok=True)
        if not os.path.exists(bak):
            shutil.copy2(p, bak)
        im = load(bak)
        Image.fromarray(fn(im), "RGBA").save(p, optimize=True)
        print("ok", rel)

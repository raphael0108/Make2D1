# -*- coding: utf-8 -*-
"""
Bộ tách sprite chung cho các reference atlas Make2D1.
  - Nền: mảng màu tím-xanh của panel (giống nền) ĐỦ LỚN hoặc chạm mép -> trong suốt.
    Chi tiết tím nằm bên trong sprite (dơi tím, viền tối) được giữ.
  - Khung ô bo góc / đường kẻ mảnh / chữ nhãn -> loại bỏ.
  - Connected components + gộp cụm gần nhau + padding an toàn.
  - Viền khử răng cưa 1px; chế độ 'glow' giữ quầng sáng bằng alpha mềm (VFX).
"""
import cv2
import numpy as np


def load_rgba(path):
    im = cv2.imread(path, cv2.IMREAD_UNCHANGED)
    if im.shape[2] == 3:
        im = cv2.cvtColor(im, cv2.COLOR_BGR2BGRA)
    return im


def bg_mask(bgr, big_frac=0.02):
    """Nền = (tím/xanh của panel, không quá tối, không quá nhạt) VÀ (mảng lớn hoặc chạm mép)."""
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(int)
    H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    cand = (H >= 112) & (H <= 152) & (S >= 95) & (V >= 70) & (V <= 215)
    # dải màu tối đậm của panel (đáy ảnh) – vẫn sáng hơn viền đen của sprite
    cand |= (H >= 112) & (H <= 152) & (S >= 150) & (V >= 55) & (V < 70)
    n, lbl, st, _ = cv2.connectedComponentsWithStats(cand.astype(np.uint8), connectivity=4)
    h, w = cand.shape
    edge = set(np.unique(np.concatenate([lbl[0], lbl[-1], lbl[:, 0], lbl[:, -1]])).tolist())
    keep = np.zeros(n, bool)
    for i in range(1, n):
        if st[i, cv2.CC_STAT_AREA] >= big_frac * h * w or i in edge:
            keep[i] = True
    return keep[lbl]


def remove_frames_and_lines(fg, bgr=None):
    """Bỏ khung ô bo góc (vòng mảnh, rỗng) và đường kẻ dài mảnh – CHỈ khi chúng mang màu tím
    của panel. Nét xám/trắng (quỹ đạo dây, vệt chuyển động) được giữ."""
    n, lbl, st, _ = cv2.connectedComponentsWithStats(fg.astype(np.uint8), connectivity=8)
    out = fg.copy()
    if bgr is not None:
        hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(int)
        purple = (hsv[..., 0] >= 112) & (hsv[..., 0] <= 155) & (hsv[..., 1] >= 45)
    for i in range(1, n):
        x, y, w, h, a = st[i]
        fill = a / float(w * h)
        thin = ((w >= 40 or h >= 40) and fill < 0.16) or (max(w, h) >= 14 and min(w, h) <= 3)
        if not thin:
            continue
        if bgr is not None and purple[lbl == i].mean() < 0.5:
            continue
        out[lbl == i] = False
    return out


def remove_text(fg, bgr, min_group=3):
    """Chữ nhãn: các mảng nhỏ gần-trắng, cao 4-16px, xếp thành hàng ngang (>= min_group mảng)."""
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(int)
    whiteish = (hsv[..., 1] < 70) & (hsv[..., 2] > 165)
    n, lbl, st, cen = cv2.connectedComponentsWithStats(fg.astype(np.uint8), connectivity=8)
    cand = []
    for i in range(1, n):
        x, y, w, h, a = st[i]
        if 3 <= h <= 17 and w <= 22 and a <= 220:
            wf = whiteish[lbl == i].mean()
            if wf > 0.55:
                cand.append((i, x, y, w, h, cen[i]))
    # gom theo hàng
    cand.sort(key=lambda c: (round(c[5][1] / 6), c[1]))
    used = set()
    out = fg.copy()
    removed_boxes = []
    for k, c in enumerate(cand):
        if c[0] in used:
            continue
        grp = [c]
        for d in cand[k + 1:]:
            if d[0] in used:
                continue
            last = grp[-1]
            if abs(d[5][1] - c[5][1]) <= 5 and 0 <= d[1] - (last[1] + last[3]) <= 7:
                grp.append(d)
        if len(grp) >= min_group:
            for g in grp:
                used.add(g[0])
                out[lbl == g[0]] = False
            xs = [g[1] for g in grp] + [g[1] + g[3] for g in grp]
            ys = [g[2] for g in grp] + [g[2] + g[4] for g in grp]
            removed_boxes.append((min(xs), min(ys), max(xs), max(ys)))
    return out, removed_boxes


def classify_text_and_frames(fg, bgr):
    """Loại: (1) nhãn chữ – mảng rộng gồm gần như toàn trắng + viền tối, rất ít màu;
    (2) mẩu khung/cung tím rỗng còn sót."""
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(int)
    H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    whiteish = (S < 70) & (V > 165)
    dark = V < 100
    colorful = (S > 90) & (V > 120) & ~((H >= 112) & (H <= 152))
    purple = (H >= 112) & (H <= 155)
    n, lbl, st, _ = cv2.connectedComponentsWithStats(fg.astype(np.uint8), connectivity=8)
    out = fg.copy()
    boxes = []
    for i in range(1, n):
        x, y, w, h, a = st[i]
        m = lbl == i
        wf, df, cf, pf = whiteish[m].mean(), dark[m].mean(), colorful[m].mean(), purple[m].mean()
        fill = a / float(w * h)
        is_text = 7 <= h <= 30 and w >= 1.7 * h and cf < 0.10 and wf > 0.25 and (wf + df) > 0.55 and fill >= 0.22
        is_scrap = pf > 0.75 and fill < 0.35 and cf < 0.05 and wf < 0.25
        if is_text or is_scrap:
            out[m] = False
            if is_text:
                boxes.append((x, y, x + w, y + h))
    return out, boxes


def foreground(bgr, text=True):
    fg = ~bg_mask(bgr)
    fg = remove_frames_and_lines(fg, bgr)
    boxes = []
    if text:
        fg, boxes = remove_text(fg, bgr)
        fg, b2 = classify_text_and_frames(fg, bgr)
        boxes += b2
    n, lbl, st, _ = cv2.connectedComponentsWithStats(fg.astype(np.uint8), connectivity=8)
    for i in range(1, n):
        if st[i, cv2.CC_STAT_AREA] < 4:
            fg[lbl == i] = False
    return fg, boxes


def groups(fg, merge=3, min_area=30, min_side=6):
    """Cụm sprite: gộp các mảnh cách nhau <= merge px. Trả về list (x0,y0,x1,y1,mask)."""
    k = np.ones((2 * merge + 1, 2 * merge + 1), np.uint8)
    grown = cv2.dilate(fg.astype(np.uint8), k)
    n, lbl, st, _ = cv2.connectedComponentsWithStats(grown, connectivity=8)
    out = []
    for i in range(1, n):
        m = (lbl == i) & fg
        a = int(m.sum())
        if a < min_area:
            continue
        ys, xs = np.nonzero(m)
        x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
        if max(x1 - x0, y1 - y0) < min_side:
            continue
        out.append((x0, y0, x1, y1, m))
    out.sort(key=lambda g: (g[1] // 12, g[0]))
    return out


def local_bg_color(bgr, mask, x0, y0, x1, y1, ring=6):
    """Màu nền quanh sprite (để khử viền / tách quầng sáng)."""
    h, w = mask.shape
    X0, Y0, X1, Y1 = max(0, x0 - ring), max(0, y0 - ring), min(w, x1 + ring), min(h, y1 + ring)
    sub = bgr[Y0:Y1, X0:X1].reshape(-1, 3)
    m = ~cv2.dilate(mask.astype(np.uint8), np.ones((3, 3), np.uint8))[Y0:Y1, X0:X1].reshape(-1).astype(bool)
    if m.sum() < 5:
        return np.array([140, 35, 50], np.float32)
    return np.median(sub[m], axis=0).astype(np.float32)


def cutout(bgra, m, box, pad=6, mode="hard"):
    """Cắt 1 sprite ra RGBA, padding trong suốt. mode: 'hard' (khử răng cưa 1px) | 'glow' (alpha mềm)."""
    bgr = bgra[..., :3]
    h, w = m.shape
    x0, y0, x1, y1 = box
    bgc = local_bg_color(bgr, m, x0, y0, x1, y1)
    grow = 4 if mode == "glow" else 1
    X0, Y0 = max(0, x0 - grow), max(0, y0 - grow)
    X1, Y1 = min(w, x1 + grow), min(h, y1 + grow)
    sub = bgr[Y0:Y1, X0:X1].astype(np.float32)
    mm = m[Y0:Y1, X0:X1]
    dist = np.linalg.norm(sub - bgc, axis=2)
    alpha = np.zeros(mm.shape, np.float32)
    if mode == "glow":
        ring = cv2.dilate(mm.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
        soft = np.clip((dist - 10) / 70.0, 0, 1)
        alpha = np.where(mm, np.maximum(soft, 0.55), np.where(ring, soft, 0))
        alpha = np.where(mm & (dist > 60), 1.0, alpha)
    else:
        inner = cv2.erode(mm.astype(np.uint8), np.ones((3, 3), np.uint8)) > 0
        edge_in = mm & ~inner
        alpha[mm] = 1.0
        soft = np.clip((dist - 8) / 45.0, 0.35, 1.0)                 # khử răng cưa mép trong
        alpha[edge_in] = soft[edge_in]
    a3 = alpha[..., None]
    # tách màu nền khỏi pixel bán trong suốt (un-premultiply theo nền)
    col = np.where(a3 > 0.02, (sub - (1 - a3) * bgc) / np.maximum(a3, 0.02), sub)
    col = np.clip(col, 0, 255)
    rgba = np.zeros((Y1 - Y0, X1 - X0, 4), np.uint8)
    rgba[..., :3] = cv2.cvtColor(col.astype(np.uint8), cv2.COLOR_BGR2RGB)
    rgba[..., 3] = (alpha * 255).round().astype(np.uint8)
    # bỏ pixel lạc (thuộc cụm khác) đã nằm ngoài mask khi mode hard
    return cv2.copyMakeBorder(rgba, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=(0, 0, 0, 0)), (X0, Y0)


def fill_small_holes(fg, max_hole=80, rel=0.10):
    """Lấp lỗ nhỏ bên trong silhouette (mạch vữa, khe) – giữ lỗ lớn (vòng lửa, cổng)."""
    inv = (~fg).astype(np.uint8)
    n, lbl, st, _ = cv2.connectedComponentsWithStats(inv, connectivity=4)
    h, w = fg.shape
    edge = set(np.unique(np.concatenate([lbl[0], lbl[-1], lbl[:, 0], lbl[:, -1]])).tolist())
    out = fg.copy()
    for i in range(1, n):
        if i in edge:
            continue
        x, y, ww, hh, a = st[i]
        if a <= max_hole:
            out[lbl == i] = True
    return out


def bridge(fg, k=3):
    """Nối khe 1-2px trong cùng một sprite (đóng hình thái học nhẹ)."""
    return cv2.morphologyEx(fg.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((k, k), np.uint8)) > 0


def glow_core(bgr, fg):
    """Lõi sáng của VFX (để gom cụm, không để quầng sáng nối các hiệu ứng với nhau)."""
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(int)
    H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    core = fg & ((V >= 175) | ((S >= 120) & (V >= 140) & ~((H >= 112) & (H <= 152))))
    return core


def bg_mask_strict(bgr):
    return bg_mask(bgr, big_frac=0.05)


def _watershed(bgr, fg, seeds):
    markers = seeds.astype(np.int32) + 1
    markers[~fg] = 1
    markers[fg & (seeds == 0)] = 0
    cv2.watershed(np.ascontiguousarray(bgr), markers)
    return [((markers == v) & fg) for v in np.unique(markers) if v > 1]


def split_glow(bgr, fg, core, merge=2, min_area=12):
    """VFX: (A) gom theo lõi sáng đã co (watershed), gộp mảnh nhỏ vào cụm gần;
    (B) cụm nào chứa >= 2 tâm trắng-nóng cách xa nhau thì tách tiếp theo các tâm đó."""
    k3 = np.ones((3, 3), np.uint8)
    seeds = cv2.erode(core.astype(np.uint8), k3, iterations=1)
    if merge > 0:
        seeds = cv2.dilate(seeds, np.ones((2 * merge - 1, 2 * merge - 1), np.uint8))
    n, lbl = cv2.connectedComponents(seeds, connectivity=8)
    rest = core & (lbl == 0)
    n2, l2 = cv2.connectedComponents(rest.astype(np.uint8), connectivity=8)
    lbl = np.where(l2 > 0, l2 + n, lbl)
    regions = [m for m in _watershed(bgr, fg, lbl) if m.sum() >= 3]
    # (B) tách cụm có nhiều tâm nóng
    hsv = cv2.cvtColor(np.ascontiguousarray(bgr), cv2.COLOR_BGR2HSV).astype(int)
    hot_all = fg & (hsv[..., 2] >= 235) & (hsv[..., 1] <= 100)
    refined = []
    for m in regions:
        hot = cv2.morphologyEx((hot_all & m).astype(np.uint8), cv2.MORPH_OPEN, k3)
        nh, lh, sh, ch = cv2.connectedComponentsWithStats(hot, connectivity=8)
        cents = [ch[i] for i in range(1, nh) if sh[i, cv2.CC_STAT_AREA] >= 8]
        far = len(cents) >= 2 and max(np.linalg.norm(a - b) for a in cents for b in cents) >= 22
        if not far:
            refined.append(m)
            continue
        sd = np.zeros(m.shape, np.int32)
        k = 0
        for i in range(1, nh):
            if sh[i, cv2.CC_STAT_AREA] >= 8:
                k += 1
                sd[cv2.dilate((lh == i).astype(np.uint8), k3) > 0] = k
        parts = _watershed(bgr, m, sd)
        refined += [p_ for p_ in parts if p_.sum() >= 3]
    regions = refined
    regions.sort(key=lambda m: -m.sum())
    big = [r for r in regions if r.sum() >= 60]
    small = [r for r in regions if r.sum() < 60]
    halos = [cv2.dilate(b.astype(np.uint8), np.ones((17, 17), np.uint8)) > 0 for b in big]
    leftovers = []
    for sm in small:
        hit = [j for j, h in enumerate(halos) if (h & sm).any()]
        if hit:
            big[hit[0]] = big[hit[0]] | sm
        else:
            leftovers.append(sm)
    out = []
    for m in big + leftovers:
        if m.sum() < min_area:
            continue
        ys, xs = np.nonzero(m)
        out.append((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1, m))
    out.sort(key=lambda g: (g[1] // 12, g[0]))
    return out

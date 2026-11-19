"""Houses, town layers, ground tiles and props."""
import numpy as np
from scipy import ndimage as ndi
from pix import *

OUT = hx('#0d0f1f')
WALLS = {
    'red':    ramp('#7a2430', '#b23a3c', '#d6604c'),
    'yellow': ramp('#a8722c', '#dba23a', '#f2cb68'),
    'blue':   ramp('#24477a', '#3568a6', '#5d93cf'),
    'green':  ramp('#245a4e', '#358069', '#5cb08b'),
    'teal':   ramp('#1f5a66', '#2f8791', '#5fc0bd'),
    'violet': ramp('#4a3470', '#6c4fa0', '#9a7fd0'),
}
TRIM = ramp('#9fb2dc', '#dfe8fb', '#ffffff')
ROOF = ramp('#1b1e33', '#2b3050', '#414a78')
SNOW = ramp('#7f95d1', '#c4d4f4', '#f6f9ff')
SNOW_D = hx('#5b6fb5')
CONC = ramp('#3d4460', '#596284', '#7d87aa')
WOOD = ramp('#3e2b3a', '#6b4a4c', '#9a745e')
WIN_LIT = ramp('#f08a34', '#ffc65c', '#fff3c2')
WIN_DARK = ramp('#18214a', '#27377a', '#4d68ad')
ROCK = ramp('#232842', '#353c5e', '#4f5880', '#6b7699')
METAL = ramp('#161a2e', '#2a3150', '#49537e')


class Sprite:
    """Albedo + emissive overlay + height map, all on the same canvas."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.c = Cv(w, h)
        self.e = Cv(w, h)
        self.hm = np.zeros((h, w), float)

    def normal(self, strength=1.0):
        return normal_from_height(self.hm, self.c.alpha, strength)


def snow_cap(sp, mask_top, thick=3, rng=None, droop=True, hmul=1.0):
    """Lay snow on the upward-facing edge of a mask. Returns the snow mask."""
    w, h = sp.w, sp.h
    top = mask_top & ~shift(mask_top, 0, 1)        # top edge pixels
    snow = np.zeros((h, w), bool)
    cols = np.where(top.any(axis=0))[0]
    if rng is None:
        rng = np.random.default_rng(1)
    if len(cols) == 0:
        return snow
    nz = vnoise1(w, 7, seed=int(rng.integers(0, 9999)), octaves=2)
    for x in cols:
        ys = np.where(top[:, x])[0]
        for y in ys:
            t = thick + int(round((nz[x] - 0.5) * 2.2))
            t = max(t, 1)
            y0 = max(y - t + 1, 0)
            snow[y0:y + 1 + (1 if droop and nz[x] > 0.62 else 0), x] = True
    # round the ends
    lab, n = ndi.label(snow)
    for i in range(1, n + 1):
        blob = lab == i
        xs = np.where(blob.any(axis=0))[0]
        if len(xs) > 4:
            for xe, sgn in ((xs[0], 1), (xs[-1], -1)):
                col = np.where(blob[:, xe])[0]
                if len(col) > 1:
                    snow[col[0], xe] = False
    sp.c.paint(snow, SNOW[1])
    sp.c.paint(snow & ~shift(snow, 0, 1), SNOW[2])
    sp.c.paint(snow & ~shift(snow, 0, -1) & shift(snow, 0, 1), SNOW[0])
    sp.hm[snow] = np.maximum(sp.hm[snow], 0) + dome(snow, 2.5)[snow] * 1.2 * hmul + 1.0
    return snow


def icicles(sp, y, x0, x1, rng, p=0.35):
    for x in range(int(x0), int(x1)):
        if rng.random() < p:
            ln = int(rng.integers(1, 4))
            for i in range(ln):
                sp.c.px(x, y + i, SNOW[2] if i == 0 else SNOW[1] if i == 1 else SNOW[0])


def window(sp, x, y, w, h, lit=True, rng=None, cross=True, sill=True, curtain=True):
    """Window with white trim. (x,y) top-left of the trim, w/h include the trim."""
    c, e = sp.c, sp.e
    W, H = sp.w, sp.h
    fr = m_rect(W, H, x, y, x + w - 1, y + h - 1)
    c.paint(fr, TRIM[1])
    c.paint(m_rect(W, H, x, y, x + w - 1, y), TRIM[2])
    c.paint(m_rect(W, H, x + w - 1, y + 1, x + w - 1, y + h - 1), TRIM[0])
    pane = m_rect(W, H, x + 1, y + 1, x + w - 2, y + h - 2)
    ph, pw = h - 2, w - 2
    yy, xx = np.mgrid[0:H, 0:W]
    if lit:
        cx, cy = x + w / 2 - 0.5, y + h / 2
        d = np.sqrt(((xx - cx) / max(pw, 1)) ** 2 + ((yy - cy) / max(ph, 1)) ** 2)
        col = np.zeros((H, W, 3), np.uint8)
        col[...] = WIN_LIT[1]
        col[d < 0.3] = WIN_LIT[2]
        col[d > 0.52] = WIN_LIT[0]
        c.a[pane, :3] = col[pane]; c.a[pane, 3] = 255
        if curtain and pw >= 5:
            cur = pane & ((xx == x + 1) | (xx == x + w - 2)) & (yy < y + 1 + ph * 0.75)
            c.paint(cur, hx('#ffe3a0'))
            c.paint(pane & (yy == y + 1), hx('#ffe3a0'))
        # silhouette of a plant / lamp on the sill sometimes
        if rng is not None and pw >= 6 and rng.random() < 0.5:
            px0 = x + 2 + int(rng.integers(0, max(pw - 3, 1)))
            for dy in range(3):
                c.px(px0, y + h - 2 - dy, hx('#8c4a2a'))
            c.px(px0 - 1, y + h - 4, hx('#8c4a2a')); c.px(px0 + 1, y + h - 3, hx('#8c4a2a'))
        e.a[pane] = c.a[pane]
    else:
        c.paint(pane, WIN_DARK[1])
        refl = pane & ((xx - x) + (yy - y) < (pw + ph) * 0.45)
        c.paint(refl, WIN_DARK[2])
        c.paint(pane & (yy == y + h - 2), WIN_DARK[0])
    if cross and pw >= 4:
        mx = x + w // 2
        mcol = TRIM[1] if not lit else hx('#b06a38')
        c.paint(pane & (xx == mx), mcol)
        if ph >= 6:
            c.paint(pane & (yy == y + 1 + ph // 2 - (1 if ph % 2 == 0 else 0)), mcol)
        e.a[pane & (e.a[..., 3] > 0)] = c.a[pane & (e.a[..., 3] > 0)]
    if sill:
        s = m_rect(W, H, x - 1, y + h, x + w, y + h)
        c.paint(s, TRIM[0])
        c.paint(m_rect(W, H, x - 1, y + h - 1, x + w, y + h - 1), SNOW[2])
    sp.hm[fr] = 1.2
    sp.hm[pane] = -1.0


def planks(sp, wall, rmp, step=4, rng=None, y_off=0):
    """Horizontal siding with soft variation."""
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    sp.c.paint(wall, rmp[1])
    groove = wall & ((yy + y_off) % step == step - 1)
    sp.c.paint(groove, rmp[0])
    hi = wall & ((yy + y_off) % step == 0)
    if rng is not None:
        nz = vnoise2(W, H, 18, seed=int(rng.integers(0, 9999)), octaves=2)
        hi &= nz > 0.5
        # a few board joints
        for _ in range(int(wall.sum() / 220)):
            x = int(rng.integers(0, W)); y = int(rng.integers(0, H))
            y -= (y + y_off) % step
            seg = m_rect(W, H, x, y, x, y + step - 2) & wall
            sp.c.paint(seg, rmp[0])
    sp.c.paint(hi, rmp[2])
    sp.hm[wall] = 0
    sp.hm[groove] = -0.9


def house(W=96, Hw=56, Hr=34, kind='gable', color='red', seed=0, detail=2, door=True, lit=(1, 1, 1), found=8,
          chimney=True, lamp=True):
    """Greenlandic wooden house. detail 2 = foreground, 1 = mid layer."""
    rng = np.random.default_rng(seed)
    rmp = WALLS[color]
    ov = 5 if detail == 2 else 3
    mg = 2
    cw = W + 2 * ov + 2 * mg
    top_extra = 12 if chimney else 4
    ch = top_extra + Hr + Hw + found + mg
    sp = Sprite(cw, ch)
    c = sp.c
    x0 = mg + ov; x1 = x0 + W - 1
    yr = top_extra                # roof top
    yw = yr + Hr                  # wall top (eave line)
    yb = yw + Hw - 1              # wall bottom
    yf = yb + found               # foundation bottom
    yy, xx = np.mgrid[0:ch, 0:cw]
    step = 4 if detail == 2 else 3
    tw = 2 if detail == 2 else 1
    # foundation
    fnd = m_rect(cw, ch, x0 + 1, yb + 1, x1 - 1, yf)
    c.paint(fnd, CONC[1])
    c.paint(fnd & (yy == yb + 1), CONC[0])
    c.paint(fnd & (yy == yb + 2), CONC[0])
    nzf = vnoise2(cw, ch, 5, seed=seed + 5, octaves=2)
    c.paint(fnd & (nzf > 0.66) & (yy > yb + 2), CONC[2])
    c.paint(fnd & (nzf < 0.3) & (yy > yb + 2), CONC[0])
    sp.hm[fnd] = -0.5
    if kind == 'gable':
        apex = ((x0 + x1) / 2.0, yr)
        wall = m_rect(cw, ch, x0, yw, x1, yb) | m_poly(cw, ch, [(x0, yw), apex, (x1, yw)])
        planks(sp, wall, rmp, step, rng)
        # under-roof shadow following the slopes
        slope = Hr / (W / 2.0)
        dist_roof = (yy - (yr + np.abs(xx - apex[0]) * slope))
        c.paint(wall & (dist_roof < (4 if detail == 2 else 2)) & (dist_roof >= 0), rmp[0])
        # corner boards
        for xa in (x0, x1 - tw + 1):
            cb = m_rect(cw, ch, xa, yw, xa + tw - 1, yb)
            c.paint(cb, TRIM[1]); sp.hm[cb] = 1.0
        c.paint(m_rect(cw, ch, x1, yw, x1, yb), TRIM[0])
        c.paint(m_rect(cw, ch, x0, yb - 1, x1, yb), TRIM[0] if detail == 2 else rmp[0])
        # roof: dark edge + barge boards + snow
        t_roof = 4 if detail == 2 else 3
        roof = np.zeros((ch, cw), bool)
        for sgn in (-1, 1):
            xe = x0 - ov if sgn < 0 else x1 + ov
            ye = yw + ov * slope
            p0 = (apex[0], apex[1] - 1); p1 = (xe, ye - 1)
            roof |= m_poly(cw, ch, [p0, p1, (p1[0], p1[1] + t_roof), (p0[0], p0[1] + t_roof + 1)])
        c.paint(roof, TRIM[1])
        c.paint(roof & ~shift(roof, 0, -1), TRIM[0])
        c.paint(roof & ~shift(roof, 0, 1) & ~shift(roof, 0, 2), ROOF[1])
        c.paint(roof & ~shift(roof, 0, 1), ROOF[2])
        sp.hm[roof] = 2.0
        sn = snow_cap(sp, roof, thick=4 if detail == 2 else 2, rng=rng)
        # slide-off gap on one side
        if detail == 2:
            icicles(sp, int(yw + ov * slope + t_roof - 1), x0 - ov, x0 - ov + 6, rng, 0.5)
            icicles(sp, int(yw + ov * slope + t_roof - 1), x1 + ov - 6, x1 + ov, rng, 0.5)
    else:
        wall = m_rect(cw, ch, x0, yw, x1, yb)
        planks(sp, wall, rmp, step, rng)
        c.paint(wall & (yy < yw + (5 if detail == 2 else 3)), rmp[0])
        for xa in (x0, x1 - tw + 1):
            cb = m_rect(cw, ch, xa, yw, xa + tw - 1, yb)
            c.paint(cb, TRIM[1]); sp.hm[cb] = 1.0
        c.paint(m_rect(cw, ch, x1, yw, x1, yb), TRIM[0])
        inset = int(W * 0.12)
        roof = m_poly(cw, ch, [(x0 - ov, yw + 1), (x0 + inset, yr), (x1 - inset, yr), (x1 + ov, yw + 1)])
        c.paint(roof, ROOF[1])
        # roofing seams
        c.paint(roof & ((xx + (yy // 2)) % 9 == 0), ROOF[0])
        c.paint(roof & ~shift(roof, 0, 1), ROOF[2])
        eave = m_rect(cw, ch, x0 - ov, yw, x1 + ov, yw + 1)
        c.paint(eave, TRIM[1]); c.paint(eave & (yy == yw + 1), TRIM[0])
        sp.hm[roof] = 1.0 + (yw - yy[roof]) * 0.35
        # snow blanket with ragged lower edge
        nz1 = vnoise1(cw, 13, seed=seed + 3, octaves=2)
        lim = yw - 3 - (nz1 * (Hr * 0.45)).astype(int)
        blanket = roof & (yy <= lim[None, :])
        blanket |= roof & (yy <= yr + 3)
        c.paint(blanket, SNOW[1])
        c.paint(blanket & ~shift(blanket, 0, 1), SNOW[2])
        c.paint(blanket & shift(blanket, 0, 1) & ~shift(blanket, 0, 2), SNOW[2])
        c.paint(blanket & ~shift(blanket, 0, -1), SNOW[0])
        soft = vnoise2(cw, ch, 10, seed=seed + 9, octaves=2)
        c.paint(blanket & (soft > 0.68) & shift(blanket, 0, -2), SNOW[0])
        sp.hm[blanket] += 1.5 + dome(blanket, 3)[blanket]
        topcap = m_rect(cw, ch, x0 + inset - 1, yr - 2, x1 - inset + 1, yr)
        c.paint(topcap, SNOW[2]); c.paint(topcap & (yy == yr), SNOW[1])
        if detail == 2:
            icicles(sp, yw + 2, x0 - ov, x1 + ov, rng, 0.3)
    # chimney
    if chimney:
        cx = int(x0 + W * (0.7 if kind == 'gable' else 0.28))
        if kind == 'gable':
            cyb = int(yr + abs(cx - (x0 + x1) / 2.0) * (Hr / (W / 2.0))) - 2
        else:
            cyb = yr + 2
        cwid = 6 if detail == 2 else 4
        chm = m_rect(cw, ch, cx, cyb - (9 if detail == 2 else 6), cx + cwid - 1, cyb)
        c.paint(chm, METAL[1]); c.paint(chm & (xx == cx), METAL[2]); c.paint(chm & (xx == cx + cwid - 1), METAL[0])
        cap = m_rect(cw, ch, cx - 1, cyb - (11 if detail == 2 else 7), cx + cwid, cyb - (10 if detail == 2 else 7))
        c.paint(cap, SNOW[2])
        sp.hm[chm] = 2
    # openings
    wy = yw + int(Hw * 0.22)
    if detail == 2:
        ww, wh = 15, 19
    else:
        ww, wh = 7, 9
    slots = []
    if kind == 'gable':
        dw = 15 if detail == 2 else 7
        dh = 30 if detail == 2 else 14
        dx = x0 + int(W * 0.14)
        if door:
            slots.append(('door', dx))
            xs = [x0 + int(W * 0.44), x0 + int(W * 0.70)]
        else:
            xs = [x0 + int(W * 0.14), x0 + int(W * 0.42), x0 + int(W * 0.70)]
        for i, xw in enumerate(xs):
            window(sp, xw, wy, ww, wh, lit=bool(lit[i % len(lit)]), rng=rng)
        # gable window
        gw = 11 if detail == 2 else 5
        gx = int((x0 + x1) / 2 - gw / 2) + 1
        gy = yr + int(Hr * 0.5)
        window(sp, gx, gy, gw, gw + (1 if detail == 2 else 0), lit=bool(lit[-1]), rng=None, sill=False, curtain=False)
    else:
        dw = 15 if detail == 2 else 7
        dh = 30 if detail == 2 else 14
        n = max(2, int(W // (ww + (14 if detail == 2 else 8))))
        gap = (W - n * ww) / (n + 1)
        di = int(rng.integers(0, n)) if door else -1
        for i in range(n):
            xw = int(x0 + gap + i * (ww + gap))
            if i == di:
                slots.append(('door', xw))
            else:
                window(sp, xw, wy, ww, wh, lit=bool(lit[i % len(lit)]), rng=rng)
    for kind_, dx in slots:
        dy = yb - dh + 1
        fr = m_rect(cw, ch, dx - 1, dy - 1, dx + dw, yb)
        c.paint(fr, TRIM[1])
        dm = m_rect(cw, ch, dx, dy, dx + dw - 1, yb)
        dcol = ramp('#27304f', '#3b466e', '#5a6796')
        c.paint(dm, dcol[1])
        c.paint(dm & (xx == dx), dcol[2]); c.paint(dm & (xx == dx + dw - 1), dcol[0])
        if detail == 2:
            c.paint(m_rect(cw, ch, dx + 3, dy + 3, dx + dw - 4, dy + 11), WIN_LIT[1])
            c.paint(m_rect(cw, ch, dx + 4, dy + 4, dx + dw - 5, dy + 9), WIN_LIT[2])
            sp.e.a[dy + 3:dy + 12, dx + 3:dx + dw - 3] = c.a[dy + 3:dy + 12, dx + 3:dx + dw - 3]
            c.paint(m_rect(cw, ch, dx + 3, dy + 15, dx + dw - 4, dy + 26), dcol[0])
            c.px(dx + dw - 3, dy + 16, hx('#ffd070')); c.px(dx + dw - 3, dy + 17, hx('#c98a3a'))
            # steps
            for i in range(3):
                st = m_rect(cw, ch, dx - 3 - i * 2, yb + 1 + i * 3, dx + dw + 2 + i * 2, yb + 3 + i * 3)
                st &= (yy <= yf)
                c.paint(st, WOOD[1]); c.paint(st & (yy == yb + 1 + i * 3), SNOW[2]); c.paint(st & (yy == yb + 3 + i * 3), WOOD[0])
                sp.hm[st] = 2 + i
            # porch lamp
            if lamp:
                lx, ly = dx + dw + 3, dy + 2
                c.paint(m_rect(cw, ch, lx, ly, lx + 2, ly + 3), hx('#fff3c2'))
                c.paint(m_rect(cw, ch, lx - 1, ly - 1, lx + 3, ly - 1), METAL[1])
                sp.e.a[ly:ly + 4, lx:lx + 3] = c.a[ly:ly + 4, lx:lx + 3]
        else:
            c.px(dx + dw - 2, dy + dh // 2, hx('#ffd070'))
        sp.hm[dm] = -0.8
    # snow drift at the base
    if detail == 2:
        nz2 = vnoise1(cw, 16, seed=seed + 21, octaves=2)
        for x in range(mg, cw - mg):
            hgt = int(nz2[x] * 6) - 1
            if hgt > 0 and x0 - 3 <= x <= x1 + 3:
                seg = m_rect(cw, ch, x, yf - hgt + 1, x, yf)
                seg &= ~((sp.e.a[..., 3] > 0))
                c.paint(seg, SNOW[1]); c.px(x, yf - hgt + 1, SNOW[2])
                sp.hm[seg] = 1.5
    outline(c, OUT)
    sp.meta = dict(x0=x0, x1=x1, yw=yw, yb=yb, yf=yf, base=yf + 1)
    return sp


def nightify(arr, amb=(0.40, 0.48, 0.80), haze=None, haze_t=0.0, keep=None):
    """Turn daylight albedo into unlit night colours (for backdrop layers)."""
    out = arr.copy().astype(float)
    out[..., :3] = out[..., :3] * np.array(amb)
    if haze is not None:
        out[..., :3] = out[..., :3] * (1 - haze_t) + np.asarray(haze, float) * haze_t
    out = np.clip(out, 0, 255).astype(np.uint8)
    if keep is not None:
        k = keep[..., 3] > 0
        out[k] = keep[k]
    out[arr[..., 3] == 0] = 0
    return out


def tile_ridge(w, base, amp, period, seed):
    y = base - amp * vnoise1(w, period, seed=seed, octaves=3)
    b = 96
    t = np.linspace(0, 1, b)
    y[-b:] = y[-b:] * (1 - t) + y[0] * t
    return y


def rocky_ground(cv, y, rng, rock=ROCK, snow=SNOW, snow_t=4, amb=None, seed=0):
    """Fill everything below ridge y with rock and a snow top."""
    w, h = cv.w, cv.h
    yy, xx = np.mgrid[0:h, 0:w]
    m = yy >= y[None, :]
    nz = vnoise2(w, h, 12, seed=seed + 3, octaves=3, tile_x=True)
    col = np.zeros((h, w, 3), np.uint8); col[...] = rock[1]
    col[nz > 0.58] = rock[2]
    col[nz < 0.36] = rock[0]
    crack = ((xx * 3 + yy * 2) % 29 == 0) & (nz > 0.45)
    col[crack] = rock[0]
    depth = yy - y[None, :]
    nt = vnoise1(w, 9, seed=seed + 8, octaves=2)
    st = snow_t + (nt * 3).astype(int)
    sn = depth < st[None, :]
    col[sn] = snow[1]
    col[depth < 1.2] = snow[2]
    col[sn & (depth >= (st[None, :] - 1))] = snow[0]
    patches = (vnoise2(w, h, 16, seed=seed + 11, octaves=2, tile_x=True) > 0.7) & (depth < 30) & ~sn
    col[patches] = snow[0]
    cv.a[m, :3] = col[m]; cv.a[m, 3] = 255
    return m


def tiny_house(cv, emit, x, yb, w, h, color, rng, lit=True):
    rmp = WALLS[color]
    W, H = cv.w, cv.h
    rh = max(3, int(w * 0.42))
    body = m_rect(W, H, x, yb - h + 1, x + w - 1, yb)
    cv.paint(body, rmp[1])
    cv.paint(body & shift(body, -1, 0) & ~shift(body, -2, 0), rmp[0]) if False else None
    yy, xx = np.mgrid[0:H, 0:W]
    cv.paint(body & (xx == x + w - 1), rmp[0])
    if rng.random() < 0.6:
        roof = m_poly(W, H, [(x - 1, yb - h), (x + w / 2 - 0.5, yb - h - rh), (x + w, yb - h)])
        gable = m_poly(W, H, [(x, yb - h), (x + w / 2 - 0.5, yb - h - rh + 1), (x + w - 1, yb - h)])
        cv.paint(roof, SNOW[1]); cv.paint(gable & shift(gable, 0, 1), rmp[1])
        cv.paint(roof & ~shift(roof, 0, 1), SNOW[2])
    else:
        roof = m_poly(W, H, [(x - 1, yb - h), (x + 1, yb - h - rh + 1), (x + w - 2, yb - h - rh + 1), (x + w, yb - h)])
        cv.paint(roof, ROOF[1]); cv.paint(roof & ~shift(roof, 0, 1), SNOW[2])
        cv.paint(roof & shift(roof, 0, 1) & ~shift(roof, 0, 2), SNOW[1])
    cv.paint(m_rect(W, H, x, yb - h + 1, x, yb), TRIM[1])
    n = max(1, w // 5)
    for i in range(n):
        wx = x + 2 + i * ((w - 3) // n)
        wyy = yb - h + 3 + int(rng.integers(0, 2))
        if lit and rng.random() < 0.7:
            for dx in (0, 1):
                for dy in (0, 1):
                    cv.px(wx + dx, wyy + dy, WIN_LIT[1]); emit.px(wx + dx, wyy + dy, WIN_LIT[1])
            emit.px(wx, wyy, WIN_LIT[2]); cv.px(wx, wyy, WIN_LIT[2])
        else:
            cv.px(wx, wyy, WIN_DARK[1]); cv.px(wx + 1, wyy, WIN_DARK[1])


def darken_emit(albedo, emit):
    """Lit windows live only in the emissive overlay: in the albedo they become dark glass (so they are off by day)."""
    m = emit[..., 3] > 0
    if not m.any():
        return
    lum = albedo[..., :3].astype(float).mean(axis=2)
    out = albedo
    out[m & (lum >= 215), :3] = WIN_DARK[2]
    out[m & (lum < 215) & (lum >= 150), :3] = WIN_DARK[1]
    out[m & (lum < 150), :3] = WIN_DARK[0]


def daylight_haze(arr, haze, t):
    out = arr.astype(float)
    out[..., :3] = out[..., :3] * (1 - t) + np.asarray(haze, float) * t
    out = np.clip(out, 0, 255).astype(np.uint8)
    out[arr[..., 3] == 0] = 0
    return out


BG_PAD = 280   # extra rock below every town layer so vertical parallax never opens a gap


def gen_far_town(w=640, h=150, seed=31):
    """Distant hillside town in daylight colours + a separate layer with the lit windows (tileable)."""
    rng = np.random.default_rng(seed)
    H = h + BG_PAD
    cv = Cv(w, H); em = Cv(w, H)
    y = tile_ridge(w, h * 0.70, 58, 150, seed)
    y2 = tile_ridge(w, h * 0.5, 40, 90, seed + 1)
    y = np.minimum(y, y2 + 26)
    rocky_ground(cv, y, rng, snow_t=3, seed=seed)
    cols = list(WALLS.keys())
    x = 8
    while x < w - 22:
        ww = int(rng.integers(9, 16)); hh = int(rng.integers(6, 10))
        seg = y[x:x + ww]
        if seg.max() - seg.min() < 5:
            yb = int(seg.max()) + 1
            tiny_house(cv, em, x, yb, ww, hh, cols[int(rng.integers(0, len(cols)))], rng)
            x += ww + int(rng.integers(3, 12))
        else:
            x += 4
    x = 20
    while x < w - 22:
        ww = int(rng.integers(10, 17)); hh = int(rng.integers(7, 11))
        yb = int(y[x:x + ww].max()) + int(rng.integers(16, 34))
        if yb < h - 4:
            tiny_house(cv, em, x, yb, ww, hh, cols[int(rng.integers(0, len(cols)))], rng)
        x += ww + int(rng.integers(8, 26))
    darken_emit(cv.a, em.a)
    r = Cv(w, H); r.a = daylight_haze(cv.a, hx('#b7cdec'), 0.36)
    return r, em


def gen_mid_town(w=640, h=210, seed=41):
    """Closer terrace of houses on snowy rock, daylight colours + lit-window layer (tileable)."""
    rng = np.random.default_rng(seed)
    H = h + BG_PAD
    cv = Cv(w, H); em = Cv(w, H)
    y = tile_ridge(w, h * 0.80, 40, 200, seed)
    y = np.round(y / 14) * 14
    y = ndi.gaussian_filter1d(y, 2.0, mode='wrap')
    cols = ['red', 'yellow', 'blue', 'green', 'teal', 'red', 'violet', 'yellow']
    x = 10; i = 0
    placed = []
    while x < w - 70:
        W_ = int(rng.integers(40, 58)); Hw = int(rng.integers(22, 30)); Hr = int(rng.integers(14, 22))
        kind = 'gable' if rng.random() < 0.55 else 'side'
        sp = house(W_, Hw, Hr, kind, cols[i % len(cols)], seed=seed * 7 + i, detail=1,
                   lit=tuple(int(v) for v in rng.integers(0, 2, 3) | np.array([1, 0, 0])), found=int(rng.integers(4, 10)),
                   chimney=rng.random() < 0.7)
        base = int(y[x:x + sp.w].max()) + 3
        placed.append((sp, x, base - sp.h))
        x += sp.w + int(rng.integers(6, 40)); i += 1
    rocky_ground(cv, y, rng, snow_t=5, seed=seed)
    for sp, px_, py_ in placed:
        cv.blit(sp.c, px_, py_)
        em.blit(sp.e, px_, py_)
    darken_emit(cv.a, em.a)
    r = Cv(w, H); r.a = daylight_haze(cv.a, hx('#b7cdec'), 0.13)
    return r, em


# ---------------------------------------------------------------- trash (what the fisherman cleans up)
def _finish(sp):
    sp.hm[sp.c.alpha] = 1.0
    outline(sp.c, OUT)
    return sp


def trash_bottle():
    sp = Sprite(11, 18); c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    body = m_rect(W, H, 3, 6, 7, 15)
    neck = m_rect(W, H, 4, 3, 6, 5)
    g = ramp('#1f8f7a', '#3fc7a6', '#a5f2dc')
    c.paint(body | neck, g[1]); c.paint((body | neck) & (xx == 4), g[2]); c.paint(body & (xx == 7), g[0])
    c.paint(m_rect(W, H, 3, 9, 7, 11), hx('#f2f6ff')); c.paint(m_rect(W, H, 3, 10, 7, 10), hx('#4a8fd0'))
    c.paint(m_rect(W, H, 4, 1, 6, 2), hx('#2864a8'))
    c.paint(m_rect(W, H, 3, 16, 7, 16), g[0])
    return _finish(sp)


def trash_can():
    sp = Sprite(12, 13); c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    b = m_poly(W, H, [(2, 4), (8, 2), (9.5, 10), (3.5, 11)])
    r = ramp('#8e2230', '#d13b3b', '#f47a66')
    c.paint(b, r[1]); c.paint(b & ~shift(b, 1, 0), r[2]); c.paint(b & ~shift(b, -1, 0), r[0])
    c.paint(b & ((yy + xx // 3) % 5 == 2), hx('#f2f6ff'))
    top = m_poly(W, H, [(2, 4), (8, 2), (8, 3), (2, 5)])
    c.paint(top, hx('#c4cede'))
    dent = m_rect(W, H, 5, 6, 6, 8) & b
    c.paint(dent, r[0])
    return _finish(sp)


def trash_bag():
    sp = Sprite(18, 15); c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    b = m_poly(W, H, [(2, 13), (3, 7), (6, 4), (11, 4), (15, 8), (15.5, 13)])
    r = ramp('#7f9fd0', '#c9dcf5', '#ffffff')
    c.paint(b, r[1]); c.paint(b & ~shift(b, 0, 1), r[2]); c.paint(b & ~shift(b, 0, -1), r[0])
    for (p0, p1) in (((6, 5), (5, 11)), ((10, 5), (12, 12)), ((8, 7), (8, 12))):
        c.paint(m_line(W, H, p0, p1) & b, r[0])
    for hx0 in (6, 10):
        c.paint(m_rect(W, H, hx0, 1, hx0 + 1, 4), r[1]); c.px(hx0, 1, r[2])
    c.paint(m_rect(W, H, 9, 8, 11, 9) & b, hx('#d13b3b'))
    return _finish(sp)


def trash_net():
    sp = Sprite(28, 15); c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    b = m_poly(W, H, [(2, 13), (4, 8), (9, 5), (16, 6), (22, 9), (25, 13)])
    r = ramp('#125863', '#1fa39a', '#62e3c6')
    c.paint(b, r[0])
    mesh = b & (((xx + yy) % 4 == 0) | ((xx - yy) % 4 == 0))
    c.paint(mesh, r[1]); c.paint(mesh & (yy < 8), r[2])
    rope = m_capsule(W, H, (5, 11), (13, 7), 0.9) | m_capsule(W, H, (13, 7), (23, 12), 0.9)
    c.paint(rope, hx('#e58a2e')); c.paint(rope & ((xx % 3) == 0), hx('#a85a1a'))
    fl = m_ellipse(W, H, 21, 6, 2.6, 2.6)
    c.paint(fl, hx('#f2a03a')); c.paint(fl & ~shift(fl, -1, 1), hx('#ffd27a')); c.paint(fl & ~shift(fl, 1, -1), hx('#b0601c'))
    return _finish(sp)


def trash_tire():
    sp = Sprite(22, 19); c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    o = m_ellipse(W, H, 10.5, 10, 9, 7.5); i_ = m_ellipse(W, H, 10.5, 10, 4.5, 3.4)
    ring = o & ~i_
    r = ramp('#14161f', '#2b2f3f', '#4a5068')
    c.paint(ring, r[1]); c.paint(ring & ~shift(ring, 0, 1), r[2]); c.paint(ring & ~shift(ring, 0, -1), r[0])
    c.paint(ring & ((xx + yy // 2) % 4 == 0) & ~m_ellipse(W, H, 10.5, 10, 7, 5.6), r[0])
    sn = ring & (yy < 5) & ((xx > 5) & (xx < 16))
    c.paint(sn, SNOW[2]); c.paint(shift(sn, 0, 1) & ring & ~sn, SNOW[1])
    return _finish(sp)


def trash_drum():
    sp = Sprite(30, 19); c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    b = m_poly(W, H, [(3, 6), (24, 3), (26, 14), (5, 17)])
    r = ramp('#5e2f24', '#a5532f', '#d98a4a')
    c.paint(b, r[1]); c.paint(b & ~shift(b, 0, 1) | (b & ~shift(b, 0, 2)), r[2]); c.paint(b & ~shift(b, 0, -1), r[0])
    for xr in (8, 15, 21):
        c.paint(b & (np.abs(xx - xr - (yy - 10) * 0.12) < 0.8), r[0])
    rust = b & (vnoise2(W, H, 5, seed=4, octaves=2) > 0.62)
    c.paint(rust, hx('#7a3a22'))
    end = m_ellipse(W, H, 4.5, 11.5, 2.4, 5.6)
    c.paint(end, hx('#3a2a2a')); c.paint(end & ~shift(end, 1, 0), hx('#6e4a3a'))
    spill = m_ellipse(W, H, 11, 17, 9, 1.4)
    c.paint(spill & ~b, hx('#20243a'))
    return _finish(sp)


TRASH = {'bottle': trash_bottle, 'can': trash_can, 'bag': trash_bag, 'net': trash_net, 'tire': trash_tire, 'drum': trash_drum}


def fjord_debris(w=640, h=40, seed=77):
    """Floating litter and an oily sheen on the fjord (fades away as the town gets cleaned)."""
    rng = np.random.default_rng(seed)
    cv = Cv(w, h)
    cols = [hx('#d13b3b'), hx('#f2f6ff'), hx('#3fc7a6'), hx('#e58a2e'), hx('#2b2f3f'), hx('#f2c94c')]
    for i in range(46):
        x = int(rng.integers(4, w - 8)); y = int(4 + rng.random() ** 0.7 * (h - 8))
        k = cols[int(rng.integers(0, len(cols)))]
        ln = int(rng.integers(2, 6) * (0.6 + y / h))
        cv.a[y, x:x + ln, :3] = k; cv.a[y, x:x + ln, 3] = 255
        if rng.random() < 0.5:
            cv.a[y - 1, x + 1:x + max(ln - 1, 2), :3] = k; cv.a[y - 1, x + 1:x + max(ln - 1, 2), 3] = 255
        cv.a[y + 1, x:x + ln, :3] = hx('#1f5596'); cv.a[y + 1, x:x + ln, 3] = 150
    for i in range(7):
        x = int(rng.integers(10, w - 60)); y = int(rng.integers(8, h - 6)); ln = int(rng.integers(24, 60))
        m = m_ellipse(w, h, x + ln / 2, y, ln / 2, 1.6)
        yy, xx = np.mgrid[0:h, 0:w]
        cv.paint(m & ((xx + yy) % 2 == 0), hx('#4a3a6a'), 150)
        cv.paint(m & ((xx + yy) % 5 == 0), hx('#b06ad0'), 170)
    return cv


# ---------------------------------------------------------------- ground tiles
def ground_top(variant=0, T=32):
    sp = Sprite(T, T)
    c = sp.c
    yy, xx = np.mgrid[0:T, 0:T]
    rng = np.random.default_rng(100 + variant)
    # surface line (tileable: fixed at edges)
    nz = vnoise1(T, 8, seed=200 + variant, octaves=2)
    fade = np.minimum(np.arange(T), np.arange(T)[::-1]) / 6.0
    fade = np.clip(fade, 0, 1)
    surf = np.round(2 + (nz - 0.5) * 3.5 * fade).astype(int)
    under = np.round(11 + (vnoise1(T, 6, seed=300 + variant, octaves=2) - 0.5) * 7 * fade).astype(int)
    earth = yy >= surf[None, :]
    nz2 = vnoise2(T, T, 8, seed=400 + variant, octaves=2, tile_x=True)
    col = np.zeros((T, T, 3), np.uint8); col[...] = ROCK[1]
    col[nz2 > 0.6] = ROCK[2]; col[nz2 < 0.34] = ROCK[0]
    c.a[earth, :3] = col[earth]; c.a[earth, 3] = 255
    # stones
    for _ in range(3):
        sx = int(rng.integers(3, T - 6)); sy = int(rng.integers(16, T - 5))
        st = m_ellipse(T, T, sx, sy, rng.integers(2, 4), rng.integers(1, 3))
        c.paint(st, ROCK[2]); c.paint(st & ~shift(st, 0, 1), ROCK[3]); c.paint(st & ~shift(st, 0, -1), ROCK[0])
        sp.hm[st] = 1.0
    snow = earth & (yy < under[None, :])
    c.paint(snow, SNOW[1])
    c.paint(snow & (yy < surf[None, :] + 2), SNOW[2])
    c.paint(snow & (yy >= under[None, :] - 2), SNOW[0])
    c.paint(snow & (yy >= under[None, :] - 1) & ((xx + variant) % 3 == 0), SNOW_D)
    # sparkle / footprints texture
    spk = snow & (yy > surf[None, :] + 2) & (yy < under[None, :] - 3) & (rng.random((T, T)) < 0.035)
    c.paint(spk, SNOW[2])
    dim = snow & (yy > surf[None, :] + 2) & (yy < under[None, :] - 3) & (vnoise2(T, T, 6, seed=500 + variant, tile_x=True) > 0.66)
    c.paint(dim, hx('#aebfe9'))
    # dangling ice under the snow lip
    for x in range(T):
        if rng.random() < 0.18:
            c.px(x, under[x], SNOW[0])
    sp.hm[snow] = 2.0 + (vnoise2(T, T, 7, seed=600 + variant, tile_x=True)[snow] - 0.5) * 2.5
    sp.hm[earth & ~snow] += (nz2[earth & ~snow] - 0.5) * 2.0
    return sp


def ground_fill(variant=0, T=32):
    sp = Sprite(T, T)
    c = sp.c
    rng = np.random.default_rng(700 + variant)
    nz2 = vnoise2(T, T, 9, seed=800 + variant, octaves=3, tile_x=True)
    yy, xx = np.mgrid[0:T, 0:T]
    col = np.zeros((T, T, 3), np.uint8); col[...] = ROCK[1]
    col[nz2 > 0.6] = ROCK[2]; col[nz2 < 0.38] = ROCK[0]
    strata = ((yy + (nz2 * 6).astype(int)) % 11 == 0)
    col[strata] = ROCK[0]
    c.a[..., :3] = col; c.a[..., 3] = 255
    for _ in range(2):
        sx = int(rng.integers(3, T - 6)); sy = int(rng.integers(4, T - 5))
        st = m_ellipse(T, T, sx, sy, rng.integers(2, 5), rng.integers(1, 3))
        c.paint(st, ROCK[2]); c.paint(st & ~shift(st, 0, 1), ROCK[3]); c.paint(st & ~shift(st, 0, -1), ROCK[0])
    # ice lens
    if variant % 2 == 0:
        ic = m_ellipse(T, T, 20, 22, 5, 1)
        c.paint(ic, hx('#3f5aa0')); c.paint(ic & ~shift(ic, 0, 1), hx('#6f8fd0'))
    sp.hm = (nz2 - 0.5) * 2.5
    return sp


def wood_platform(part='m', T=32):
    """Boardwalk segment 32x16: planks + snow dusting + beam."""
    sp = Sprite(T, 16)
    c = sp.c
    yy, xx = np.mgrid[0:16, 0:T]
    deck = m_rect(T, 16, 0, 2, T - 1, 7)
    c.paint(deck, WOOD[1]); c.paint(deck & (yy == 2), WOOD[2]); c.paint(deck & (yy >= 6), WOOD[0])
    c.paint(deck & (xx % 8 == 7), WOOD[0])
    rng = np.random.default_rng({'l': 1, 'm': 2, 'r': 3}[part])
    nz = vnoise1(T, 6, seed=900 + rng.integers(0, 99), octaves=2)
    fade = np.clip(np.minimum(np.arange(T), np.arange(T)[::-1]) / 5.0, 0, 1)
    for x in range(T):
        t = 2 + int(round((nz[x] - 0.5) * 2 * fade[x]))
        for i in range(t):
            c.px(x, 2 - i + 1, SNOW[2] if i == t - 1 else SNOW[1])
    beam = m_rect(T, 16, 0, 8, T - 1, 10)
    c.paint(beam, WOOD[0]); c.paint(beam & (yy == 8), hx('#2a1d2a'))
    if part in ('l', 'r'):
        px_ = 3 if part == 'l' else T - 7
        post = m_rect(T, 16, px_, 8, px_ + 3, 15)
        c.paint(post, WOOD[1]); c.paint(post & (xx == px_), WOOD[2]); c.paint(post & (xx == px_ + 3), WOOD[0])
    if part == 'l':
        c.erase(xx < 1)
    if part == 'r':
        c.erase(xx > T - 2)
    sp.hm[c.alpha] = 1.0
    return sp


def crate(seed=0, s=24):
    sp = Sprite(s + 2, s + 5)
    c = sp.c
    W, H = sp.w, sp.h
    yy, xx = np.mgrid[0:H, 0:W]
    b = m_rect(W, H, 1, 4, s, H - 2)
    c.paint(b, WOOD[1])
    c.paint(b & ((yy - 4) % 6 == 5), WOOD[0])
    fr = b & ~m_rect(W, H, 4, 7, s - 3, H - 5)
    c.paint(fr, WOOD[2]); c.paint(fr & ~shift(fr, 0, 1), hx('#b58a6c'))
    c.paint(fr & ~shift(fr, 0, -1), WOOD[1])
    diag = (np.abs((xx - 1) - (yy - 4)) <= 1) & m_rect(W, H, 4, 7, s - 3, H - 5)
    c.paint(diag, WOOD[2])
    sp.hm[b] = 0.5; sp.hm[fr] = 1.5; sp.hm[diag] = 1.2
    snow_cap(sp, b, thick=3, rng=np.random.default_rng(seed))
    outline(c, OUT)
    return sp


def barrel(color='blue', seed=0):
    W, H = 20, 28
    sp = Sprite(W, H)
    c = sp.c
    rmp = WALLS[color]
    yy, xx = np.mgrid[0:H, 0:W]
    b = m_rect(W, H, 3, 5, W - 4, H - 2)
    c.paint(b, rmp[1])
    c.paint(b & (xx <= 5), rmp[2]); c.paint(b & (xx >= W - 7), rmp[0])
    c.paint(b & (xx == 7), rmp[2])
    for ry in (9, 16, 23):
        c.paint(b & (yy == ry), rmp[0]); c.paint(b & (yy == ry - 1) & (xx < W - 7), rmp[2])
    sp.hm[b] = 3 - np.abs(xx[b] - W / 2) * 0.5
    snow_cap(sp, b, thick=3, rng=np.random.default_rng(seed + 5))
    outline(c, OUT)
    return sp


def lamp_post(h=92):
    W = 28
    sp = Sprite(W, h)
    c = sp.c
    yy, xx = np.mgrid[0:h, 0:W]
    px_ = 8
    pole = m_rect(W, h, px_, 14, px_ + 2, h - 2)
    c.paint(pole, METAL[1]); c.paint(pole & (xx == px_), METAL[2]); c.paint(pole & (xx == px_ + 2), METAL[0])
    base = m_rect(W, h, px_ - 2, h - 9, px_ + 4, h - 2)
    c.paint(base, METAL[1]); c.paint(base & (xx == px_ - 2), METAL[2]); c.paint(base & (yy == h - 9), METAL[2])
    band = m_rect(W, h, px_ - 1, 40, px_ + 3, 41)
    c.paint(band, METAL[2])
    # arm curving right
    arm = m_capsule(W, h, (px_ + 1, 14), (px_ + 4, 8), 1.2) | m_capsule(W, h, (px_ + 4, 8), (px_ + 12, 6), 1.2)
    c.paint(arm, METAL[1]); c.paint(arm & ~shift(arm, 0, 1), METAL[2])
    # lantern
    lx = px_ + 9
    hood = m_poly(W, h, [(lx - 1, 9), (lx + 3.5, 6), (lx + 8, 9)]) | m_rect(W, h, lx - 1, 9, lx + 8, 10)
    c.paint(hood, METAL[1]); c.paint(hood & ~shift(hood, 0, 1), METAL[2])
    glass = m_rect(W, h, lx + 1, 11, lx + 6, 17)
    c.paint(glass, WIN_LIT[1]); c.paint(m_rect(W, h, lx + 2, 12, lx + 5, 15), WIN_LIT[2])
    c.paint(glass & (yy == 17), WIN_LIT[0])
    cage = m_rect(W, h, lx, 11, lx, 18) | m_rect(W, h, lx + 7, 11, lx + 7, 18) | m_rect(W, h, lx, 18, lx + 7, 18)
    c.paint(cage, METAL[1])
    sp.e.a[glass] = c.a[glass]
    sn = m_rect(W, h, lx - 1, 5, lx + 8, 5) | m_rect(W, h, lx + 1, 4, lx + 6, 4)
    c.paint(sn, SNOW[2])
    c.paint(m_rect(W, h, px_ - 3, h - 3, px_ + 5, h - 2), SNOW[1]); c.paint(m_rect(W, h, px_ - 2, h - 4, px_ + 4, h - 4), SNOW[2])
    sp.hm[c.alpha] = 1.5
    outline(c, OUT)
    sp.meta = dict(light=(lx + 3.5, 14), base_x=px_ + 1)
    return sp


def fence(T=32):
    sp = Sprite(T, 22)
    c = sp.c
    yy, xx = np.mgrid[0:22, 0:T]
    for ry in (8, 14):
        r = m_rect(T, 22, 0, ry, T - 1, ry + 1)
        c.paint(r, WOOD[1]); c.paint(r & (yy == ry), WOOD[2])
        c.paint(m_rect(T, 22, 0, ry - 1, T - 1, ry - 1) & ((xx * 7 + ry) % 11 > 2), SNOW[2])
    for px_ in (4, 20):
        p = m_rect(T, 22, px_, 4, px_ + 2, 21)
        c.paint(p, WOOD[1]); c.paint(p & (xx == px_), WOOD[2]); c.paint(p & (xx == px_ + 2), WOOD[0])
        c.paint(m_rect(T, 22, px_ - 1, 2, px_ + 3, 3), SNOW[2]); c.paint(m_rect(T, 22, px_, 1, px_ + 2, 1), SNOW[2])
        c.paint(m_rect(T, 22, px_ - 1, 4, px_ + 3, 4), SNOW[1])
    sp.hm[c.alpha] = 1.0
    return sp


def drying_rack(seed=3):
    """Traditional fish drying rack."""
    W, H = 76, 60
    sp = Sprite(W, H)
    c = sp.c
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:H, 0:W]
    for xa, xb in ((6, 12), (W - 13, W - 7)):
        for (p0, p1) in (((xa, H - 2), (xa + 4, 8)), ((xb + 6, H - 2), (xb, 8))):
            leg = m_capsule(W, H, p0, p1, 1.3)
            c.paint(leg, WOOD[1]); c.paint(leg & ~shift(leg, -1, 0), WOOD[2]); c.paint(leg & ~shift(leg, 1, 0), WOOD[0])
    for by in (10, 26):
        bar = m_rect(W, H, 4, by, W - 5, by + 1)
        c.paint(bar, WOOD[1]); c.paint(bar & (yy == by), WOOD[2])
        c.paint(m_rect(W, H, 4, by - 1, W - 5, by - 1) & ((xx * 5 + by) % 9 > 1), SNOW[2])
        x = 9
        while x < W - 12:
            ln = int(rng.integers(9, 15))
            fish = m_poly(W, H, [(x, by + 2), (x + 3, by + 2), (x + 2.5, by + 2 + ln * 0.7), (x + 1.5, by + 2 + ln), (x + 0.5, by + 2 + ln * 0.7)])
            fc = ramp('#7a4a4a', '#b0685a', '#d99578') if rng.random() < 0.6 else ramp('#5a6690', '#8d9bc4', '#c0cbe6')
            c.paint(fish, fc[1]); c.paint(fish & (xx == x), fc[2]); c.paint(fish & ~shift(fish, -1, 0) & (xx > x + 1), fc[0])
            c.px(x + 1, by + 2 + ln, fc[0]); c.px(x + 2, by + 2 + ln, fc[0])
            x += int(rng.integers(5, 8))
    sp.hm[c.alpha] = 1.0
    outline(c, OUT)
    return sp


def rock(w=56, h=30, seed=0):
    sp = Sprite(w + 2, h + 4)
    c = sp.c
    W, H = sp.w, sp.h
    rng = np.random.default_rng(seed)
    pts = [(1, H - 1)]
    n = 7
    for i in range(n + 1):
        t = i / n
        x = 1 + t * (w - 1)
        y = H - 2 - (np.sin(t * np.pi) ** 0.6) * (h - 4) * rng.uniform(0.72, 1.0)
        pts.append((x, y))
    pts.append((w, H - 1))
    m = m_poly(W, H, pts)
    yy, xx = np.mgrid[0:H, 0:W]
    nz = vnoise2(W, H, 9, seed=seed + 2, octaves=2)
    col = np.zeros((H, W, 3), np.uint8); col[...] = ROCK[1]
    facet = (xx * 0.6 + yy + nz * 14)
    col[(facet % 17) < 6] = ROCK[2]
    col[(facet % 17) > 13] = ROCK[0]
    c.a[m, :3] = col[m]; c.a[m, 3] = 255
    c.paint(m & ~shift(m, -1, 0), ROCK[3])
    c.paint(m & ~shift(m, 1, 0), ROCK[0])
    sp.hm[m] = dome(m, 6)[m] + (nz[m] - 0.5) * 3
    snow_cap(sp, m, thick=4, rng=rng)
    outline(c, OUT)
    return sp


def snow_pile(w=44, h=14, seed=0):
    sp = Sprite(w, h)
    c = sp.c
    rng = np.random.default_rng(seed)
    yy, xx = np.mgrid[0:h, 0:w]
    prof = (np.sin(np.linspace(0, np.pi, w)) ** 0.7) * (h - 3) * (0.8 + 0.2 * vnoise1(w, 9, seed=seed))
    m = yy >= (h - 1 - prof)[None, :]
    c.paint(m, SNOW[1])
    c.paint(m & ~shift(m, 0, 1), SNOW[2]); c.paint(m & shift(m, 0, 1) & ~shift(m, 0, 2), SNOW[2])
    sh = m & (yy >= h - 3) & ((xx + yy) % 2 == 0)
    c.paint(sh, SNOW[0])
    c.paint(m & (yy == h - 1), SNOW[0])
    blue = m & (vnoise2(w, h, 7, seed=seed + 1) > 0.66) & (yy > (h - prof)[None, :] + 2)
    c.paint(blue, hx('#aebfe9'))
    sp.hm[m] = dome(m, 6)[m]
    return sp


def sled(seed=0):
    W, H = 52, 18
    sp = Sprite(W, H)
    c = sp.c
    yy, xx = np.mgrid[0:H, 0:W]
    run = m_rect(W, H, 3, H - 4, W - 8, H - 3) | m_capsule(W, H, (W - 8, H - 3.5), (W - 3, H - 9), 1.0)
    c.paint(run, WOOD[1]); c.paint(run & ~shift(run, 0, 1), WOOD[2])
    for x in range(8, W - 10, 7):
        st = m_rect(W, H, x, H - 9, x + 1, H - 4)
        c.paint(st, WOOD[0])
    deck = m_rect(W, H, 4, H - 11, W - 12, H - 10)
    c.paint(deck, WOOD[2]); c.paint(deck & (yy == H - 10), WOOD[1])
    up = m_capsule(W, H, (5, H - 10), (2, 2), 1.0)
    c.paint(up, WOOD[1]); c.paint(up & ~shift(up, -1, 0), WOOD[2])
    bundle = m_rect(W, H, 12, H - 16, 30, H - 12)
    c.paint(bundle, hx('#8a6a4a')); c.paint(bundle & (yy == H - 16), hx('#b08a60')); c.paint(bundle & (xx % 6 == 0), hx('#5a4032'))
    c.paint(m_rect(W, H, 12, H - 17, 30, H - 17), SNOW[2])
    c.paint(m_rect(W, H, 4, H - 12, W - 12, H - 12) & ((xx * 3) % 7 > 1) & ~bundle, SNOW[2])
    sp.hm[c.alpha] = 1.0
    outline(c, OUT)
    return sp


def blob_shadow(w=30, h=8):
    cv = Cv(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    d = ((xx - (w - 1) / 2) / (w / 2)) ** 2 + ((yy - (h - 1) / 2) / (h / 2)) ** 2
    thr = BAYER4[yy % 4, xx % 4]
    core = d < 0.45
    soft = (d < 1.0) & ((1.0 - d) * 1.6 > thr)
    cv.paint(soft, hx('#0b1030'), 110)
    cv.paint(core, hx('#0b1030'), 150)
    return cv


def light_glow(r=24):
    """Soft dithered radial glow sprite (unlit, tinted in engine)."""
    s = r * 2
    cv = Cv(s, s)
    yy, xx = np.mgrid[0:s, 0:s]
    d = np.sqrt((xx - r + 0.5) ** 2 + (yy - r + 0.5) ** 2) / r
    a = np.clip(1 - d, 0, 1) ** 1.8
    thr = BAYER8[yy % 8, xx % 8]
    lv = 6
    q = np.floor(a * lv) + ((a * lv - np.floor(a * lv)) > thr)
    cv.a[..., :3] = 255
    cv.a[..., 3] = np.clip(q / lv * 255, 0, 255).astype(np.uint8)
    return cv


def snowflake():
    cv = Cv(4, 4)
    cv.a[1:3, 1:3] = (255, 255, 255, 255)
    cv.a[0, 1] = cv.a[3, 2] = cv.a[1, 0] = cv.a[2, 3] = (255, 255, 255, 120)
    return cv


if __name__ == '__main__':
    import os, sys
    out = sys.argv[1] if len(sys.argv) > 1 else '../out/preview'
    os.makedirs(out, exist_ok=True)
    sheet = Cv(700, 420)
    sheet.a[...] = (70, 80, 120, 255)
    x = 6
    specs = [dict(W=100, Hw=58, Hr=40, kind='gable', color='red', seed=1, lit=(1, 0, 1)),
             dict(W=118, Hw=52, Hr=30, kind='side', color='yellow', seed=2, lit=(1, 1, 0)),
             dict(W=88, Hw=62, Hr=38, kind='gable', color='blue', seed=3, lit=(0, 1, 1)),
             dict(W=104, Hw=50, Hr=28, kind='side', color='green', seed=4, lit=(1, 0, 1))]
    for s in specs:
        sp = house(**s)
        sheet.blit(sp.c, x, 140 - sp.h)
        x += sp.w + 6
    x = 6
    for sp in [ground_top(0), ground_top(1), ground_top(2), ground_fill(0), ground_fill(1), wood_platform('l'), wood_platform('m'),
               wood_platform('r'), crate(), barrel('blue'), barrel('red'), lamp_post(), fence(), drying_rack(), rock(56, 30, 1),
               rock(84, 44, 2), snow_pile(), sled()]:
        sheet.blit(sp.c, x, 250 - sp.h)
        x += sp.w + (0 if sp.w == 32 and sp.h in (32, 16) else 6)
    sheet.blit(gen_far_town()[0].a[:150, :340], 6, 262)
    sheet.blit(gen_mid_town()[0].a[:210, :340], 352, 215)
    x = 400
    for k in TRASH:
        sp = TRASH[k](); sheet.blit(sp.c, x, 205 - sp.h); x += sp.w + 6
    Image.fromarray(upscale(sheet.a, 2), 'RGBA').save(f'{out}/town_sheet.png')
    print('ok')

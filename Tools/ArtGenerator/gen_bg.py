"""Unlit backdrop layers: sky, aurora, mountains, fjord."""
import numpy as np
from scipy import ndimage as ndi
from pix import *

SKY_W, SKY_H = 960, 540
HORIZON = 300  # y of the horizon glow in the sky image


def _sky_base(stops):
    k = (HORIZON / SKY_H) / 0.79
    stops = [(min(p * k, 1.0), c) for p, c in stops]
    stops[-1] = (1.0, stops[-1][1])
    warp = (vnoise2(SKY_W, SKY_H, 160, seed=3, octaves=2) - 0.5) * 0.035
    rgb = dither_gradient(SKY_W, SKY_H, stops, bayer=BAYER8, warp=warp)
    cv = Cv(SKY_W, SKY_H)
    cv.a[..., :3] = rgb
    cv.a[..., 3] = 255
    return cv


def gen_sky_day():
    return _sky_base([
        (0.00, hx('#2a66bd')), (0.18, hx('#3877cc')), (0.36, hx('#4d8dd9')), (0.52, hx('#6aa5e4')),
        (0.64, hx('#8cbdee')), (0.72, hx('#aed1f4')), (0.77, hx('#cfe4f9')), (0.79, hx('#e6f1fc')),
        (0.80, hx('#eef6fd')), (1.00, hx('#eef6fd'))])


def gen_sky_dusk():
    return _sky_base([
        (0.00, hx('#161d4a')), (0.16, hx('#252a66')), (0.30, hx('#3d3880')), (0.44, hx('#63478f')),
        (0.56, hx('#93528f')), (0.65, hx('#c45f85')), (0.72, hx('#e87a6c')), (0.765, hx('#f79a5e')),
        (0.79, hx('#ffc078')), (0.80, hx('#ffd696')), (1.00, hx('#ffd696'))])


def gen_sky(seed=7):
    stops = [
        (0.00, hx('#060a1c')), (0.14, hx('#0a1030')), (0.28, hx('#0f1840')),
        (0.40, hx('#152253')), (0.50, hx('#1d2f68')), (0.58, hx('#27407d')),
        (0.64, hx('#345590')), (0.69, hx('#4b6aa0')), (0.725, hx('#7577ab')),
        (0.752, hx('#a781ad')), (0.774, hx('#d68fa0')), (0.79, hx('#f2ab8e')),
        (0.80, hx('#f7c79c')), (1.00, hx('#f7c79c')),
    ]
    rng = np.random.default_rng(seed)
    cv = _sky_base(stops)
    # stars
    star_cols = [hx('#8fa5dc'), hx('#c9d6f5'), hx('#ffffff'), hx('#ffe9b8'), hx('#a8f0e0')]
    n = 520
    xs = rng.integers(0, SKY_W, n)
    ys = (rng.random(n) ** 1.6 * (HORIZON - 40)).astype(int)
    for x, y in zip(xs, ys):
        fade = 1.0 - y / (HORIZON - 30)
        r = rng.random()
        if r > fade * 1.25:
            continue
        b = rng.random()
        if b < 0.62:
            cv.px(x, y, mix(cv.a[y, x, :3], star_cols[0], 0.75))
        elif b < 0.9:
            cv.px(x, y, star_cols[1])
        elif b < 0.975:
            cv.px(x, y, star_cols[2 + int(rng.integers(0, 3))])
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                xx, yy = x + dx, y + dy
                if 0 <= xx < SKY_W and 0 <= yy < SKY_H:
                    cv.px(xx, yy, mix(cv.a[yy, xx, :3], star_cols[0], 0.6))
        else:
            c = star_cols[2]
            cv.px(x, y, c)
            for d in (1, 2):
                for dx, dy in ((d, 0), (-d, 0), (0, d), (0, -d)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < SKY_W and 0 <= yy < SKY_H:
                        cv.px(xx, yy, mix(cv.a[yy, xx, :3], star_cols[1], 0.9 if d == 1 else 0.45))
    return cv


def gen_aurora(w=960, h=300, seed=11, strength=1.35, n_ribbons=3):
    """Green/teal curtains with dithered alpha. Bottom edge bright, rays fading up."""
    rng = np.random.default_rng(seed)
    inten = np.zeros((h, w))
    hue = np.zeros((h, w))
    xs = np.arange(w)
    for r in range(n_ribbons):
        base = h * (0.52 + 0.14 * r) + rng.uniform(-10, 10)
        amp1 = rng.uniform(18, 34); f1 = rng.uniform(1.2, 2.2) * 2 * np.pi / w; p1 = rng.uniform(0, 6.28)
        amp2 = rng.uniform(6, 12); f2 = rng.uniform(4, 7) * 2 * np.pi / w; p2 = rng.uniform(0, 6.28)
        yb = base + amp1 * np.sin(xs * f1 + p1) + amp2 * np.sin(xs * f2 + p2)
        # ray structure along x
        rays = vnoise1(w, 9, seed=seed * 13 + r, octaves=2) * 0.75 + vnoise1(w, 60, seed=seed * 17 + r) * 0.5
        rays = np.clip((rays - 0.35) * 1.7, 0, 1)
        env = np.clip(vnoise1(w, 220, seed=seed * 29 + r) * 2.2 - 0.55, 0, 1)   # where the ribbon exists
        length = (60 + 80 * vnoise1(w, 120, seed=seed * 31 + r)) * (0.75 + 0.25 * (n_ribbons - r))
        yy = np.arange(h)[:, None]
        d = (yb[None, :] - yy)            # >0 above the bottom edge
        prof = np.where(d >= 0, np.exp(-d / (length[None, :] * 0.42)), np.exp(d / 2.2))
        prof = prof * (0.35 + 0.65 * rays[None, :]) * env[None, :]
        k = (1.0 - 0.22 * r)
        inten = np.maximum(inten, prof * k)
        hue = np.where(prof * k >= inten - 1e-9, np.clip(d / (length[None, :] + 1e-6), 0, 1), hue)
    inten = np.clip(inten * strength, 0, 1)
    # colour by height within the curtain
    c_bot = hx('#d8ffe6').astype(float); c_g = hx('#56f0a4').astype(float)
    c_t = hx('#22b8a0').astype(float); c_v = hx('#6d63c7').astype(float)
    t = hue[..., None]
    col = np.where(t < 0.08, c_bot + (c_g - c_bot) * (t / 0.08),
          np.where(t < 0.5, c_g + (c_t - c_g) * ((t - 0.08) / 0.42),
                   c_t + (c_v - c_t) * np.clip((t - 0.5) / 0.5, 0, 1)))
    # quantise colour a little + dithered alpha levels
    yy, xx = np.mgrid[0:h, 0:w]
    thr = BAYER8[yy % 8, xx % 8]
    levels = 5
    a = inten * levels
    ai = np.floor(a) + ((a - np.floor(a)) > thr)
    alpha = np.clip(ai / levels, 0, 1) * 0.9
    out = np.zeros((h, w, 4), np.uint8)
    out[..., :3] = (np.round(col / 12) * 12).clip(0, 255)
    out[..., 3] = (alpha * 255).astype(np.uint8)
    out[alpha <= 0, :3] = 0
    cv = Cv(w, h); cv.a = out
    return cv


def ridge(w, base, amp, period, seed, peaks=()):
    y = base - amp * (vnoise1(w, period, seed=seed, octaves=4) - 0.35)
    x = np.arange(w)
    for (px_, ph, pw, skew) in peaks:
        d = (x - px_) / pw
        d = np.where(d < 0, d * skew, d / skew)
        y -= ph * np.clip(1 - np.abs(d), 0, 1) ** 1.25
    # jaggedness
    y += (vnoise1(w, 5, seed=seed + 99, octaves=2) - 0.5) * 5
    return y


def gen_mountains(w=960, h=220, seed=5, far=False):
    """Snowy fjord mountains (one sharp horned peak), moonlit from the left."""
    from scipy.signal import find_peaks
    cv = Cv(w, h)
    x = np.arange(w)
    if far:
        y = ridge(w, h * 0.80, 30, 170, seed, peaks=[(120, 26, 120, 1.0), (700, 34, 160, 1.3), (900, 20, 90, 0.8)])
        rock = ramp('#8394b8', '#94a5c8'); snow_sh = hx('#bccbe8'); snow_lit = hx('#dfe8f8'); snow_hi = hx('#f2f6fd')
        haze_c = hx('#cfe0f5'); haze_amt = 0.55
    else:
        y = ridge(w, h * 0.86, 26, 150, seed,
                  peaks=[(470, 124, 135, 0.58), (585, 58, 80, 1.5), (250, 30, 130, 1.0), (820, 36, 150, 1.1)])
        rock = ramp('#4a5676', '#5f6c8e'); snow_sh = hx('#a4b6de'); snow_lit = hx('#e6eefc'); snow_hi = hx('#ffffff')
        haze_c = hx('#b4cbec'); haze_amt = 0.45
    yy, xx = np.mgrid[0:h, 0:w]
    m = yy >= y[None, :]
    K = 0.5
    ys = ndi.gaussian_filter1d(y, 3.0)
    pk, _ = find_peaks(-ys, prominence=5, distance=12)
    vl, _ = find_peaks(ys, prominence=5, distance=12)
    events = sorted([(p - K * ys[p], 1) for p in pk] + [(v - K * ys[v], 0) for v in vl])
    jit = (vnoise2(w, h, 14, seed=seed + 2, octaves=3) - 0.5) * 16
    u = xx - K * yy + jit
    shadow = np.zeros((h, w), bool)
    us = np.array([e[0] for e in events]); kinds = np.array([e[1] for e in events])
    idx = np.searchsorted(us, u, side='right') - 1
    valid = idx >= 0
    shadow[valid] = kinds[idx[valid]] == 1
    depth = yy - y[None, :]
    nz = vnoise2(w, h, 30, seed=seed + 1, octaves=3)
    snowline = 34 + 30 * vnoise1(w, 110, seed=seed + 4)[None, :] + (nz - 0.5) * 22 + (y.max() - y)[None, :] * 0.72
    is_snow = depth < snowline
    thr = BAYER4[yy % 4, xx % 4]
    edge = (depth - snowline)
    is_snow |= (edge < 7) & ((edge / 7.0) < thr)
    col = np.zeros((h, w, 3), np.uint8)
    col[...] = rock[0]
    col[~shadow] = rock[1]
    col[is_snow & shadow] = snow_sh
    col[is_snow & ~shadow] = snow_lit
    # bright crest highlights on lit faces
    hi = is_snow & ~shadow & (depth < 5 + 10 * nz)
    col[hi] = snow_hi
    # diagonal rock streaks following the fall line
    v = xx + K * 1.6 * yy
    sn = vnoise2(w, h, 6, seed=seed + 7, octaves=2)
    streak = is_snow & (depth > 8) & (((v + jit * 0.6) % 31) < 1.6) & (sn > 0.5)
    col[streak & shadow] = rock[1]
    col[streak & ~shadow] = snow_sh
    # soft terminator band
    du = u - us[np.clip(idx, 0, len(us) - 1)]
    band = is_snow & shadow & valid & (du < 5)
    col[band & (thr < 0.5)] = snow_lit
    # haze towards the base
    t = np.clip((yy - (h - 60)) / 60.0, 0, 1)
    hz = (t * haze_amt) > thr
    colf = col.astype(float)
    colf[hz] = colf[hz] * 0.35 + haze_c.astype(float) * 0.65
    col = colf.astype(np.uint8)
    cv.a[m, :3] = col[m]
    cv.a[m, 3] = 255
    rim = m & ~shift(m, 0, 1)
    cv.paint(rim, hx('#ffffff') if not far else hx('#f2f6fd'))
    return cv


def gen_fjord(w=960, h=96, seed=21, pad=280):
    """Daylight fjord water with glints and ice floes. Padded below so the layer never ends on screen."""
    H = h + pad
    k = h / H
    stops = [(0.0, hx('#d6e8f8')), (0.06 * k, hx('#a9cdee')), (0.16 * k, hx('#72aee2')), (0.38 * k, hx('#4a8fd0')),
             (0.7 * k, hx('#3476bc')), (1.0 * k, hx('#2864a8')), (1.0, hx('#2864a8'))]
    rgb = dither_gradient(w, H, stops, bayer=BAYER4)
    cv = Cv(w, H); cv.a[..., :3] = rgb; cv.a[..., 3] = 255
    rng = np.random.default_rng(seed)
    for i in range(int(520 * (1 + pad / h * 0.5))):
        y = int(rng.random() ** 1.5 * (H - 2))
        x = int(rng.integers(0, w))
        ln = int(rng.integers(2, 9) * (0.5 + min(y, h) / h))
        t = y / h
        c = hx('#ffffff') if t < 0.15 else (hx('#bfe0f8') if rng.random() < 0.5 else hx('#8fc3ee'))
        if t > 0.5 and rng.random() < 0.5:
            c = hx('#1f5596')
        cv.a[y, x:min(x + ln, w), :3] = c
    for i in range(26):
        fx = int(rng.integers(0, w)); fy = int(10 + rng.random() ** 0.8 * (h - 22))
        fw = int(rng.integers(8, 34) * (0.55 + fy / h)); fh = max(2, int(fw * rng.uniform(0.12, 0.22)))
        pts = []
        kk = 7
        for j in range(kk):
            ang = 2 * np.pi * j / kk
            pts.append((fx + np.cos(ang) * fw / 2 * rng.uniform(0.75, 1.0), fy + np.sin(ang) * fh / 2 * rng.uniform(0.7, 1.0)))
        m = m_poly(w, H, pts)
        if m.sum() < 4:
            continue
        cv.paint(shift(m, 0, 1) | shift(m, 0, 2), hx('#2f6fb0'))
        cv.paint(m, hx('#e9f1fd'))
        cv.paint(m & ~shift(m, 0, 1), hx('#ffffff'))
        cv.paint(m & ~shift(m, 0, -1), hx('#a9c6ec'))
    return cv


def gen_sun(r=10):
    s = 56
    cv = Cv(s, s)
    yy, xx = np.mgrid[0:s, 0:s]
    d = np.sqrt((xx - s / 2 + 0.5) ** 2 + (yy - s / 2 + 0.5) ** 2)
    thr = BAYER8[yy % 8, xx % 8]
    g = np.clip(1 - (d - r) / (s / 2 - r), 0, 1) ** 2.2
    lv = 5
    q = np.floor(g * lv) + ((g * lv - np.floor(g * lv)) > thr)
    cv.a[..., :3] = hx('#fff2b8')
    cv.a[..., 3] = np.clip(q / lv * 150, 0, 255).astype(np.uint8)
    disc = d <= r
    cv.paint(disc, hx('#fff6cf'))
    cv.paint(d <= r - 3, hx('#ffffff'))
    return cv


def gen_moon(r=9):
    s = 28
    cv = Cv(s, s)
    yy, xx = np.mgrid[0:s, 0:s]
    d = np.sqrt((xx - s / 2 + 0.5) ** 2 + (yy - s / 2 + 0.5) ** 2)
    disc = d <= r
    cv.paint(disc, hx('#dfe8fb'))
    cv.paint(disc & (np.sqrt((xx - s / 2 - 3) ** 2 + (yy - s / 2 - 2) ** 2) > r - 1), hx('#b4c3e6'))
    for cx, cy, cr in ((10, 11, 2), (16, 16, 1.6), (15, 9, 1.2)):
        cv.paint(disc & (np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) <= cr), hx('#a9b8dc'))
    cv.paint(disc & ~shift(disc, 1, 1) & ~shift(disc, 0, 1), hx('#ffffff'))
    return cv


def gen_cloud(w=150, h=46, seed=0):
    """Flat-bottomed cumulus built from overlapping puffs."""
    rng = np.random.default_rng(seed)
    cv = Cv(w, h)
    m = np.zeros((h, w), bool)
    base = h - 6
    n = max(5, w // 16)
    for i in range(n):
        cx = 10 + (w - 20) * (i + rng.uniform(0.1, 0.9)) / n
        env = np.sin(np.pi * (cx / w)) ** 0.7
        r = rng.uniform(0.28, 0.5) * h * (0.5 + 0.7 * env)
        m |= m_ellipse(w, h, cx, base - r * 0.55, r * 1.25, r)
    m |= m_rect(w, h, 12, base - 4, w - 13, base)
    yy, xx = np.mgrid[0:h, 0:w]
    m &= yy <= base
    cv.paint(m, hx('#eef3fb'))
    cv.paint(edge_toward(m, 0, -1, 2), hx('#ffffff'))
    low = m & (yy > base - 7)
    cv.paint(low, hx('#c6d4ec'))
    thr = BAYER4[yy % 4, xx % 4]
    mid = m & (yy > base - 13) & (yy <= base - 7) & (((yy - (base - 13)) / 6.0) > thr)
    cv.paint(mid, hx('#c6d4ec'))
    cv.paint(m & (yy == base), hx('#a9bbdc'))
    return cv


def gen_icebergs(w=1280, h=120, seed=3, big=False):
    """Icebergs standing on the waterline (bottom edge of the image), daylight colours."""
    rng = np.random.default_rng(seed)
    cv = Cv(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    n = 6 if big else 11
    xs = np.sort(rng.uniform(40, w - 40, n))
    for cx in xs:
        bw = rng.uniform(60, 150) if big else rng.uniform(22, 70)
        bh = min(h - 6, bw * rng.uniform(0.45, 0.8) * (1.0 if big else 0.8))
        k = int(rng.integers(4, 8))
        pts = [(cx - bw / 2, h)]
        for i in range(k + 1):
            t = i / k
            pts.append((cx - bw / 2 + t * bw, h - bh * (0.35 + 0.65 * rng.random()) * np.sin(np.pi * (0.12 + 0.76 * t)) ** 0.6))
        pts.append((cx + bw / 2, h))
        m = m_poly(w, h, pts)
        if m.sum() < 30:
            continue
        top = np.where(m.any(axis=0), np.argmax(m, axis=0), h)
        slope = np.gradient(ndi.gaussian_filter1d(top.astype(float), 2.0))
        lit = m & (slope[None, :] < 0.05)
        cv.paint(m, hx('#a9c6ec'))
        cv.paint(lit, hx('#eef4fd'))
        cv.paint(m & ~shift(m, 0, 1), hx('#ffffff'))
        streak = m & (((xx * 2 + yy) % 19) < 2) & (yy > top[None, :] + 4)
        cv.paint(streak, hx('#8fb3e2'))
        cv.paint(m & (yy >= h - 4), hx('#6fa0d8')); cv.paint(m & (yy >= h - 2), hx('#4a8fd0'))
    return cv


def gen_smog(w=480, h=270, seed=8):
    """Grey veil over the whole picture while the place is still dirty (alpha is driven by the game)."""
    nz = vnoise2(w, h, 70, seed=seed, octaves=3)
    yy, xx = np.mgrid[0:h, 0:w]
    cv = Cv(w, h)
    cv.a[..., :3] = hx('#8f8f88')
    cv.a[nz > 0.55, :3] = hx('#9a9890')
    cv.a[nz < 0.4, :3] = hx('#84857f')
    a = 0.72 + 0.28 * nz
    thr = BAYER4[yy % 4, xx % 4]
    cv.a[..., 3] = np.where(a > 0.72 + 0.28 * thr, 255, 200).astype(np.uint8)
    return cv


if __name__ == '__main__':
    import os, sys
    out = sys.argv[1] if len(sys.argv) > 1 else '../out/preview'
    os.makedirs(out, exist_ok=True)
    gen_sky().save(f'{out}/sky.png'); gen_sky_day().save(f'{out}/sky_day.png'); gen_sky_dusk().save(f'{out}/sky_dusk.png')
    gen_aurora().save(f'{out}/aurora_a.png')
    gen_mountains(far=True).save(f'{out}/mount_far.png')
    gen_mountains().save(f'{out}/mount_near.png')
    gen_fjord().save(f'{out}/fjord.png')
    print('ok')

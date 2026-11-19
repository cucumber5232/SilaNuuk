"""Unlit backdrop layers: sky, aurora, mountains, fjord."""
import numpy as np
from scipy import ndimage as ndi
from pix import *

SKY_W, SKY_H = 960, 540
HORIZON = 300  # y of the horizon glow in the sky image


def gen_sky(seed=7):
    stops = [
        (0.00, hx('#060a1c')), (0.14, hx('#0a1030')), (0.28, hx('#0f1840')),
        (0.40, hx('#152253')), (0.50, hx('#1d2f68')), (0.58, hx('#27407d')),
        (0.64, hx('#345590')), (0.69, hx('#4b6aa0')), (0.725, hx('#7577ab')),
        (0.752, hx('#a781ad')), (0.774, hx('#d68fa0')), (0.79, hx('#f2ab8e')),
        (0.80, hx('#f7c79c')), (1.00, hx('#f7c79c')),
    ]
    # horizon should sit at HORIZON px: scale t so that 0.79 -> HORIZON/SKY_H
    k = (HORIZON / SKY_H) / 0.79
    stops = [(min(p * k, 1.0), c) for p, c in stops]
    stops[-1] = (1.0, stops[-1][1])
    rng = np.random.default_rng(seed)
    warp = (vnoise2(SKY_W, SKY_H, 160, seed=3, octaves=2) - 0.5) * 0.035
    rgb = dither_gradient(SKY_W, SKY_H, stops, bayer=BAYER8, warp=warp)
    cv = Cv(SKY_W, SKY_H)
    cv.a[..., :3] = rgb
    cv.a[..., 3] = 255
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
        rock = ramp('#2b3e78', '#344a88'); snow_sh = hx('#40589a'); snow_lit = hx('#5f79b6'); snow_hi = hx('#7f97cc')
        haze_c = hx('#4b65a0'); haze_amt = 0.5
    else:
        y = ridge(w, h * 0.86, 26, 150, seed,
                  peaks=[(470, 124, 135, 0.58), (585, 58, 80, 1.5), (250, 30, 130, 1.0), (820, 36, 150, 1.1)])
        rock = ramp('#131938', '#1b234c'); snow_sh = hx('#2f3e78'); snow_lit = hx('#6278b6'); snow_hi = hx('#9db0df')
        haze_c = hx('#2a4480'); haze_amt = 0.45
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
    cv.paint(rim, hx('#9fe8cc') if not far else hx('#93aee0'))
    return cv


def gen_fjord(w=960, h=96, seed=21):
    """Dark water with horizon reflections and ice floes."""
    stops = [(0.0, hx('#b98aa2')), (0.06, hx('#6f70a6')), (0.16, hx('#3a5590')), (0.38, hx('#1f3470')),
             (0.7, hx('#131f4f')), (1.0, hx('#0c1436'))]
    rgb = dither_gradient(w, h, stops, bayer=BAYER4)
    cv = Cv(w, h); cv.a[..., :3] = rgb; cv.a[..., 3] = 255
    rng = np.random.default_rng(seed)
    # glints
    for i in range(520):
        y = int(rng.random() ** 1.5 * (h - 2))
        x = int(rng.integers(0, w))
        ln = int(rng.integers(2, 9) * (0.5 + y / h))
        t = y / h
        c = hx('#f2c0a8') if t < 0.12 else (hx('#7fe3c0') if rng.random() < 0.35 else hx('#5f7fc0'))
        if t > 0.5 and rng.random() < 0.5:
            c = hx('#2c4486')
        cv.a[y, x:min(x + ln, w), :3] = c
    # aurora reflection column bands
    refl = vnoise1(w, 140, seed=seed + 3) > 0.55
    yy, xx = np.mgrid[0:h, 0:w]
    band = refl[None, :] & ((yy + (xx // 3)) % 5 == 0) & (yy > 8) & (rng.random((h, w)) < 0.55)
    cv.paint(band, hx('#2f9f8c'))
    # ice floes
    for i in range(26):
        fx = int(rng.integers(0, w)); fy = int(10 + rng.random() ** 0.8 * (h - 22))
        fw = int(rng.integers(8, 34) * (0.55 + fy / h)); fh = max(2, int(fw * rng.uniform(0.12, 0.22)))
        pts = []
        k = 7
        for j in range(k):
            ang = 2 * np.pi * j / k
            pts.append((fx + np.cos(ang) * fw / 2 * rng.uniform(0.75, 1.0), fy + np.sin(ang) * fh / 2 * rng.uniform(0.7, 1.0)))
        m = m_poly(w, h, pts)
        if m.sum() < 4:
            continue
        cv.paint(shift(m, 0, 1) | shift(m, 0, 2), hx('#2b4a8a'))
        cv.paint(m, hx('#a9bde8'))
        cv.paint(m & ~shift(m, 0, 1), hx('#e4eeff'))
        cv.paint(m & ~shift(m, 0, -1), hx('#6f8fd0'))
    return cv


if __name__ == '__main__':
    import os, sys
    out = sys.argv[1] if len(sys.argv) > 1 else '../out/preview'
    os.makedirs(out, exist_ok=True)
    gen_sky().save(f'{out}/sky.png')
    gen_aurora().save(f'{out}/aurora_a.png')
    gen_mountains(far=True).save(f'{out}/mount_far.png')
    gen_mountains().save(f'{out}/mount_near.png')
    gen_fjord().save(f'{out}/fjord.png')
    print('ok')

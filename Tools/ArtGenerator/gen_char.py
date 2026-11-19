"""Protagonist: a young Greenlander in an orange parka with a fur hood and a teal scarf.
Procedurally posed so that every animation frame stays on-model."""
import numpy as np
from scipy import ndimage as ndi
from pix import *

CW, CH = 64, 64
G = 60            # y of the sole (feet rest on row G)
CX = 30
OUT = hx('#0d0f1f')

PARKA = ramp('#5e1c2c', '#8f2a2e', '#cf4a32', '#f07b45', '#ffa869')
FUR = ramp('#8c7a6c', '#b9a68c', '#e6d8bd', '#fff8e6')
SKIN = ramp('#a35f49', '#d89670', '#f2be95')
HAIR = ramp('#15101d', '#2b2034', '#463552')
SCARF = ramp('#125863', '#1c8f8c', '#2fc4ae', '#8ef5d6')
PANTS = ramp('#11162f', '#1c2348', '#2c376a', '#44538f')
BOOT = ramp('#7d6f6a', '#b8a996', '#e4d7c0', '#fff6e6')
MITT = ramp('#8a5216', '#c8882a', '#f0b942', '#ffe08a')
SOLE = hx('#15101d')

HEAD = [
    "......hhhHHH.....",
    "....hhhhhHHHHH...",
    "...hhhhhhhHHfFF..",
    "..dhhhhhhhffFFFF.",
    "..dhhhhhhffFFFFFF",
    ".ddhhhhhffgkkkkfF",
    ".ddhhhhffkkkKKkgF",
    ".ddhhhhfgkSSSSSgF",
    ".ddhhhhfgkSeSeSgF",
    ".ddhhhhfgsSeSeSgf",
    ".ddhhhhfgscSSSsgf",
    ".dddhhhffgsSmSgff",
    "..ddhhhhffgggfffg",
    "..dddhhhhfffffgg.",
    "...ddddhhhgggg...",
    ".....dddddd......",
]
HEAD_COL = {
    'H': PARKA[3], 'h': PARKA[2], 'd': PARKA[1],
    'F': FUR[3], 'f': FUR[2], 'g': FUR[1],
    'S': SKIN[2], 's': SKIN[1], 't': SKIN[0],
    'k': HAIR[1], 'K': HAIR[2],
    'e': hx('#1a1226'), 'w': hx('#ffffff'), 'm': hx('#b0584e'), 'c': hx('#f09a86'),
}
HEAD_Z = {'H': 3, 'h': 3, 'd': 3, 'F': 4.5, 'f': 4, 'g': 4, 'S': 2.5, 's': 2.5, 't': 2.5, 'k': 3, 'K': 3,
          'e': 2.3, 'w': 2.5, 'm': 2.4, 'c': 2.5}
for r in HEAD:
    assert len(r) == 17, (r, len(r))


def ik(p_root, p_end, a, b, bend=1):
    """Two-bone IK in 2D. Returns the joint. bend=+1 bends towards +x (forward)."""
    rx, ry = p_root; ex, ey = p_end
    dx, dy = ex - rx, ey - ry
    d = np.hypot(dx, dy)
    d = min(max(d, 1e-3), a + b - 1e-3)
    ux, uy = dx / np.hypot(dx, dy + 1e-9), dy / np.hypot(dx, dy + 1e-9)
    ex, ey = rx + ux * d, ry + uy * d
    t = (a * a - b * b + d * d) / (2 * d)
    hgt = np.sqrt(max(a * a - t * t, 0))
    mx, my = rx + ux * t, ry + uy * t
    # perpendicular; choose side by bend
    px_, py_ = -uy, ux
    if px_ * bend < 0:
        px_, py_ = -px_, -py_
    return (mx + px_ * hgt, my + py_ * hgt), (ex, ey)


class Fig:
    def __init__(self):
        self.c = Cv(CW, CH)
        self.hm = np.zeros((CH, CW), float)

    def part(self, m, rmp, z, r_dome=2.5, light=(1, -1), hi=1, sh=1, sep=None):
        """Paint a body part with a contour line against whatever is behind it."""
        c = self.c
        if sep is not None:
            ring = ndi.binary_dilation(m) & ~m & c.alpha
            c.paint(ring, sep)
        if len(rmp) == 3:
            shade(c, m, rmp, light=light, hi=hi, sh=sh)
        else:
            c.paint(m, rmp[1])
        self.hm[m] = z + dome(m, r_dome)[m]


def boot(fig, ankle, toe_dir=1.0, pitch=0.0, dark=False):
    """Soft kamik-style boot. ankle = joint position; sole sits ~3px below."""
    ax, ay = ankle
    c = fig.c
    b = BOOT[0:3] if dark else BOOT[1:4]
    # shaft
    shaft = m_capsule(CW, CH, (ax, ay - 1.2), (ax, ay + 1.0), 2.2)
    # foot
    tx = ax + 3.6 * toe_dir * np.cos(pitch); ty = ay + 1.6 + 3.6 * np.sin(pitch)
    foot = m_capsule(CW, CH, (ax - 0.4 * toe_dir, ay + 1.4), (tx, ty), 1.9)
    m = shaft | foot
    fig.part(m, b, z=1.5 if dark else 3.0, sep=PANTS[0])
    # sole: lowest row of the foot
    low = foot & ~shift(foot, 0, -1)
    c.paint(low, SOLE)
    # red band at the top of the shaft
    yy, xx = np.mgrid[0:CH, 0:CW]
    band = shaft & (yy == int(round(ay - 2)))
    c.paint(band, hx('#8e2a34') if dark else hx('#d0453c'))
    band2 = shaft & (yy == int(round(ay - 3)))
    c.paint(band2, b[2])


def leg(fig, hip, foot, dark=False, bend=1, toe_pitch=0.0):
    a, b = 7.2, 7.0
    knee, ankle = ik(hip, (foot[0], foot[1] - 3.0), a, b, bend)
    rmp = PANTS[0:3] if dark else PANTS[1:4]
    th = m_capsule(CW, CH, hip, knee, 2.7, 2.3)
    shn = m_capsule(CW, CH, knee, ankle, 2.3, 2.0)
    fig.part(th | shn, rmp, z=1.0 if dark else 2.5, r_dome=2.5, sep=PANTS[0])
    boot(fig, ankle, 1.0, toe_pitch, dark)


def arm(fig, shoulder, hand, dark=False, bend=-1):
    a, b = 5.6, 5.4
    elbow, wrist = ik(shoulder, hand, a, b, bend)
    rmp = PARKA[0:3] if dark else PARKA[1:4]
    up = m_capsule(CW, CH, shoulder, elbow, 2.6, 2.4)
    fo = m_capsule(CW, CH, elbow, wrist, 2.4, 2.2)
    fig.part(up | fo, rmp, z=0.5 if dark else 5.0, r_dome=2.5, sep=PARKA[0])
    # cuff + mitten
    dx, dy = wrist[0] - elbow[0], wrist[1] - elbow[1]
    n = np.hypot(dx, dy) + 1e-6
    ux, uy = dx / n, dy / n
    cuff = m_capsule(CW, CH, (wrist[0] - ux * 0.9, wrist[1] - uy * 0.9), (wrist[0] - ux * 0.2, wrist[1] - uy * 0.2), 2.5)
    fig.part(cuff, FUR[0:3] if dark else FUR[1:4], z=0.6 if dark else 5.2, hi=1, sh=1)
    mit = m_capsule(CW, CH, (wrist[0] + ux * 1.3, wrist[1] + uy * 1.3), (wrist[0] + ux * 2.9, wrist[1] + uy * 2.9), 2.3)
    fig.part(mit, MITT[0:3] if dark else MITT[1:4], z=0.7 if dark else 5.4, sep=OUT)


def scarf_tail(fig, pts):
    c = fig.c
    n = len(pts)
    whole = np.zeros((CH, CW), bool)
    for i in range(n - 1):
        r0 = 1.9 - 0.7 * i / (n - 1); r1 = 1.9 - 0.7 * (i + 1) / (n - 1)
        whole |= m_capsule(CW, CH, pts[i], pts[i + 1], r0, r1)
    c.paint(whole, SCARF[1])
    c.paint(whole & ~shift(whole, 0, 1), SCARF[2])
    c.paint(whole & ~shift(whole, 0, -1), SCARF[0])
    # stripes near the tip
    for k in (n - 2, n - 3):
        if k > 1:
            m = m_capsule(CW, CH, pts[k], pts[k], 1.6) & whole
            c.paint(m, SCARF[3])
    fig.hm[whole] = 0.2 + dome(whole, 2)[whole]
    return whole


def torso(fig, hip, sh, squash=0):
    """Parka body from shoulders to hem. hip/sh are centre points."""
    c = fig.c
    hx0, hy = hip; sx, sy = sh
    hem_y = hy + 2.5
    pts = [(sx - 5.2, sy), (sx + 4.4, sy), (sx + 5.8, sy + 4), (hx0 + 6.4, hem_y), (hx0 - 6.2, hem_y), (sx - 6.0, sy + 4)]
    m = m_poly(CW, CH, pts) | m_capsule(CW, CH, (sx - 2.5, sy + 1), (sx + 2.0, sy + 1), 3.0)
    yy, xx = np.mgrid[0:CH, 0:CW]
    fig.part(m, PARKA[1:4], z=3.0, r_dome=5, hi=1, sh=2, sep=PANTS[0])
    # back shading and belly highlight
    back = m & (xx <= np.interp(yy, [sy, hem_y], [sx - 4.2, hx0 - 4.4]))
    c.paint(back, PARKA[1])
    c.paint(m & ~shift(m, 1, 0) & (yy > sy + 2), PARKA[3])
    # hem band (traditional trim)
    hem_rows = m & (yy >= int(round(hem_y)) - 2)
    c.paint(hem_rows, FUR[2])
    c.paint(hem_rows & ~shift(hem_rows, 0, 1), FUR[1])
    c.paint(hem_rows & (yy == int(round(hem_y)) - 2) & (xx % 2 == 0), SCARF[2])
    c.paint(m & (yy == int(round(hem_y)) - 3), PARKA[1])
    # pocket
    pk = m_rect(CW, CH, hx0 + 0, hy - 4, hx0 + 3, hy - 3) & m
    c.paint(pk, PARKA[1])
    fig.hm[hem_rows] += 0.6
    return m


def head(fig, cx, top):
    c = fig.c
    ox = int(round(cx - 8)); oy = int(round(top))
    hm_mask = np.zeros((CH, CW), bool)
    for j, row in enumerate(HEAD):
        for i, ch_ in enumerate(row):
            if ch_ == '.':
                continue
            x, y = ox + i, oy + j
            if 0 <= x < CW and 0 <= y < CH:
                hm_mask[y, x] = True
    ring = ndi.binary_dilation(hm_mask) & ~hm_mask & c.alpha
    c.paint(ring, PARKA[0])
    for j, row in enumerate(HEAD):
        for i, ch_ in enumerate(row):
            if ch_ == '.':
                continue
            x, y = ox + i, oy + j
            if 0 <= x < CW and 0 <= y < CH:
                c.px(x, y, HEAD_COL[ch_])
                fig.hm[y, x] = 4.0 + HEAD_Z[ch_]
    d = dome(hm_mask, 6)
    fig.hm[hm_mask] += d[hm_mask] * 0.8


def neck_wrap(fig, cx, y):
    c = fig.c
    m = m_capsule(CW, CH, (cx - 4.5, y), (cx + 3.5, y + 0.6), 1.9)
    fig.part(m, SCARF[1:4], z=7.0, hi=1, sh=1, sep=PARKA[0])
    c.px(cx - 5, y + 2, SCARF[0])


def draw(pose):
    """pose keys: hip(dx,dy) lean head(dx,dy) legF legB (foot x,y rel. to ground under hip) armF armB (hand rel. shoulder)
    scarf: list of (dx,dy) from the nape; pitchF/pitchB toe pitch."""
    f = Fig()
    hipx = CX + pose.get('hip', (0, 0))[0]
    hipy = G - 16 + pose.get('hip', (0, 0))[1]
    lean = pose.get('lean', 0.0)
    shx = hipx + lean
    shy = hipy - 11 + pose.get('sh_dy', 0)
    hdx, hdy = pose.get('head', (0, 0))
    head_cx = shx + 1.0 + hdx + lean * 0.35
    head_top = shy - 13.5 + hdy
    nape = (head_cx - 5.0, shy + 0.5)
    # scarf tail (behind everything)
    pts = [nape] + [(nape[0] + dx, nape[1] + dy) for dx, dy in pose['scarf']]
    scarf_tail(f, pts)
    sh_b = (shx + 1.5, shy + 2.5); sh_f = (shx - 1.5, shy + 2.8)
    hb = pose['armB']; hf = pose['armF']
    arm(f, sh_b, (sh_b[0] + hb[0], sh_b[1] + hb[1]), dark=True, bend=pose.get('bendArmB', -1))
    fb = pose['legB']; ff = pose['legF']
    leg(f, (hipx + 1.0, hipy), (hipx + fb[0], G + fb[1]), dark=True, bend=pose.get('bendB', 1), toe_pitch=pose.get('pitchB', 0))
    leg(f, (hipx - 1.0, hipy), (hipx + ff[0], G + ff[1]), dark=False, bend=pose.get('bendF', 1), toe_pitch=pose.get('pitchF', 0))
    torso(f, (hipx, hipy), (shx, shy))
    head(f, head_cx, head_top)
    neck_wrap(f, shx + lean * 0.2, shy - 0.2)
    arm(f, sh_f, (sh_f[0] + hf[0], sh_f[1] + hf[1]), dark=False, bend=pose.get('bendArmF', -1))
    outline(f.c, OUT)
    return f


# ---------------------------------------------------------------- animations
def scarf_run(phase, amp=1.6, droop=0.35, seg=2.7, n=6, lift=0.0):
    return [(-k * seg, np.sin(phase + k * 0.9) * amp * (0.4 + k / n) + k * droop - lift * k) for k in range(1, n + 1)]


def scarf_hang(phase, n=6):
    return [(-1.2 - k * 0.55 + np.sin(phase + k * 0.7) * 0.5 * (k / n), k * 2.3) for k in range(1, n + 1)]


def idle(i, n=4):
    ph = 2 * np.pi * i / n
    b = [0, 0, 1, 1][i % 4]
    return dict(hip=(0, 0), lean=0.3, sh_dy=b, head=(0, 0),
                legF=(-1.5, 0), legB=(3.0, 0), bendF=1, bendB=1,
                armF=(0.6, 10.4 - b * 0.5), armB=(2.2, 10.0 - b * 0.5),
                scarf=scarf_hang(ph))


def run(i, n=8, stride=7.0, lift=5.0, lean=2.2, arm_amp=6.0, sprint=False):
    ph = 2 * np.pi * i / n

    def foot(p):
        p = p % (2 * np.pi)
        if p < np.pi:                       # stance: front -> back on the ground
            t = p / np.pi
            return (stride * np.cos(p) + 1.0, 0.0), -0.1 + 0.5 * t
        t = (p - np.pi) / np.pi              # swing: back -> front through the air
        x = -stride * np.cos(t * np.pi) + 1.0
        y = -lift * np.sin(t * np.pi) ** 0.85 - (2.2 if sprint else 1.2) * np.sin(t * np.pi * 0.9)
        pitch = 0.9 * (1 - t) - 0.25
        return (x, y), pitch

    (ffx, ffy), pf = foot(ph)
    (fbx, fby), pb = foot(ph + np.pi)
    bob = 1.3 * np.cos(2 * ph + 0.5)
    # arms swing opposite to the same-side leg
    def hand(p):
        s = np.sin(p)
        return (arm_amp * s + 1.5, 6.4 - 2.6 * abs(s) - (1.2 if sprint else 0))
    return dict(hip=(0, round(bob) - (1 if sprint else 0)), lean=lean, head=(0.6 if sprint else 0.2, 1 if sprint else 0),
                legF=(ffx, ffy), legB=(fbx, fby), pitchF=pf, pitchB=pb,
                armF=hand(ph + np.pi), armB=hand(ph), bendArmF=-1, bendArmB=-1,
                scarf=scarf_run(ph * 2 + i, amp=1.2 if sprint else 1.7, droop=0.1 if sprint else 0.4, seg=3.1 if sprint else 2.6,
                                n=7 if sprint else 6))


def jump(i):
    if i == 0:      # rising
        return dict(hip=(0, -1), lean=1.2, head=(0.2, -1), legF=(5.0, -6.5), legB=(-3.5, -1.0), pitchF=0.2, pitchB=0.9,
                    armF=(7.0, 2.5), armB=(-5.0, 5.5), scarf=[(-k * 1.3, k * 2.2) for k in range(1, 7)])
    return dict(hip=(0, -1), lean=0.8, head=(0.2, 0), legF=(4.0, -5.0), legB=(-1.0, -3.5), pitchF=0.3, pitchB=0.6,   # apex
                armF=(7.5, 4.0), armB=(-6.0, 4.0), scarf=[(-k * 2.2, k * 0.9 + np.sin(k) * 0.6) for k in range(1, 7)])


def fall(i):
    w = 0.8 if i == 0 else -0.8
    return dict(hip=(0, 0), lean=0.4, head=(0.2, 0), legF=(3.5, -2.0), legB=(-3.0, -3.0), pitchF=0.7, pitchB=0.9,
                armF=(8.0, 1.5 + w), armB=(-7.0, 1.0 - w), bendArmF=-1, bendArmB=1,
                scarf=[(-k * 1.5 + np.sin(k + i * 2) * 0.9, -k * 2.0) for k in range(1, 7)])


def land():
    return dict(hip=(0, 3), lean=1.6, sh_dy=1, head=(0.3, 1), legF=(-3.0, 0), legB=(4.0, 0), bendF=1, bendB=1,
                armF=(4.5, 7.0), armB=(-2.0, 8.0), scarf=[(-k * 1.6, k * 1.4 - (k ** 1.3) * 0.5) for k in range(1, 7)])


ANIMS = {
    'idle': [idle(i) for i in range(4)],
    'run': [run(i) for i in range(8)],
    'sprint': [run(i, stride=8.6, lift=6.0, lean=4.2, arm_amp=7.2, sprint=True) for i in range(8)],
    'jump': [jump(0), jump(1)],
    'fall': [fall(0), fall(1)],
    'land': [land()],
}


def all_frames():
    out = {}
    for name, poses in ANIMS.items():
        for i, p in enumerate(poses):
            out[f'{name}_{i}'] = draw(p)
    return out


if __name__ == '__main__':
    import os, sys
    out = sys.argv[1] if len(sys.argv) > 1 else '../out/preview'
    os.makedirs(out, exist_ok=True)
    fr = all_frames()
    names = list(fr.keys())
    cols = 8
    rows = int(np.ceil(len(names) / cols))
    sheet = np.zeros((rows * CH, cols * CW, 4), np.uint8)
    sheet[...] = (58, 70, 112, 255)
    for k, nme in enumerate(names):
        r, cc = divmod(k, cols)
        tile = Cv(CW, CH); tile.a[...] = (58 + (10 if (r + cc) % 2 else 0), 70, 112, 255)
        tile.a[G + 1, :, :3] = (200, 215, 245)
        tile.blit(fr[nme].c)
        sheet[r * CH:(r + 1) * CH, cc * CW:(cc + 1) * CW] = tile.a
    Image.fromarray(upscale(sheet, 3), 'RGBA').save(f'{out}/char_sheet.png')
    print(names)

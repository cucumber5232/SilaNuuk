"""The fisherman's dog: a small white Greenland-dog pup with a red bandana and a curled tail."""
import numpy as np
from pix import *

DW, DH = 48, 36
DG = 32          # paws rest on row DG
OUT = hx('#0d0f1f')
FURC = ramp('#93a0c0', '#c3cde2', '#eaf0fa', '#ffffff')
PINK = hx('#f29aa0')
RED = ramp('#8e2230', '#d13b2e', '#f4705a')
NOSE = hx('#15101d')


class DogFig:
    def __init__(self):
        self.c = Cv(DW, DH)
        self.hm = np.zeros((DH, DW), float)

    def part(self, m, z, r=3.0, dark=False):
        c = self.c
        ring = ndi_dilate(m) & ~m & c.alpha
        c.paint(ring, FURC[0])
        base, lit, shd = (FURC[1], FURC[2], FURC[0]) if dark else (FURC[2], FURC[3], FURC[1])
        c.paint(m, base)
        c.paint(m & ~shift(m, 0, 1), lit)
        c.paint(m & ~shift(m, 0, -1), shd)
        self.hm[m] = z + dome(m, r)[m]


def ndi_dilate(m):
    from scipy import ndimage as ndi
    return ndi.binary_dilation(m)


def draw_dog(body_dy=0.0, tilt=0.0, legs=((0, 0), (0, 0), (0, 0), (0, 0)), tail=0.0, head_dy=0.0, tongue=True,
             ears_back=0.0, lift=0.0):
    """legs: paw offsets (dx, dy) for back-far, back-near, front-far, front-near. tilt>0 raises the front."""
    f = DogFig()
    c = f.c
    by = DG - 11 + body_dy - lift
    cx = 22
    hip_b = (cx - 6.5, by + 2.5 + tilt * 1.5)
    hip_f = (cx + 6.0, by + 2.5 - tilt * 1.5)
    # far legs (darker)
    for hip, (dx, dy) in ((hip_b, legs[0]), (hip_f, legs[2])):
        paw = (hip[0] + 1.2 + dx, DG - 1.2 + dy - lift)
        m = m_capsule(DW, DH, (hip[0] + 1.2, hip[1]), paw, 2.0, 1.7)
        f.part(m, 0.5, 2, dark=True)
    # tail curled over the back
    tx, ty = cx - 10.5, by - 4.5 + tilt * 2
    tl = m_capsule(DW, DH, (cx - 8.5, by - 0.5 + tilt * 2), (tx, ty), 2.4) | \
        m_capsule(DW, DH, (tx, ty), (tx + 2.5 + tail, ty - 3.2), 2.6) | \
        m_capsule(DW, DH, (tx + 2.5 + tail, ty - 3.2), (tx + 5.5 + tail * 1.5, ty - 2.0), 2.3)
    f.part(tl, 1.0, 2.5)
    # body + fluffy chest
    body = m_capsule(DW, DH, (cx - 6.5, by + tilt * 2.0), (cx + 5.5, by - tilt * 2.0), 6.0, 5.6)
    chest = m_ellipse(DW, DH, cx + 7.5, by + 1.5 - tilt * 2.2, 5.0, 5.6)
    f.part(body | chest, 2.5, 5)
    yy, xx = np.mgrid[0:DH, 0:DW]
    belly = (body | chest) & (yy > by + 3.5)
    c.paint(belly & ((xx + yy) % 2 == 0), FURC[1])
    # near legs
    for hip, (dx, dy) in ((hip_b, legs[1]), (hip_f, legs[3])):
        paw = (hip[0] - 0.8 + dx, DG - 1.2 + dy - lift)
        m = m_capsule(DW, DH, (hip[0] - 0.8, hip[1]), paw, 2.2, 1.9)
        f.part(m, 3.0, 2)
        c.px(paw[0] + 1, paw[1] + 1, FURC[1])
    # head
    hx_, hy_ = cx + 10.5, by - 6.5 + head_dy - tilt * 3.0
    for ex, sgn in ((hx_ - 3.6 - ears_back, -1), (hx_ + 1.4 - ears_back, 1)):
        ear = m_poly(DW, DH, [(ex - 2.6, hy_ - 2.6), (ex + 0.2 - ears_back * 0.8, hy_ - 7.6), (ex + 3.0, hy_ - 3.0)])
        f.part(ear, 3.2, 2, dark=sgn < 0)
        c.paint(m_poly(DW, DH, [(ex - 0.6, hy_ - 3.6), (ex + 0.3 - ears_back * 0.8, hy_ - 6.0), (ex + 1.6, hy_ - 3.8)]) & ear, PINK)
    headm = m_ellipse(DW, DH, hx_, hy_, 5.6, 5.2) | m_ellipse(DW, DH, hx_ - 2.2, hy_ + 2.4, 4.4, 3.6)
    f.part(headm, 4.0, 4.5)
    snout = m_ellipse(DW, DH, hx_ + 5.0, hy_ + 1.8, 3.2, 2.4)
    f.part(snout, 4.6, 2.5)
    nose = m_rect(DW, DH, hx_ + 6.6, hy_ + 0.2, hx_ + 8.0, hy_ + 1.6)
    c.paint(nose, NOSE)
    c.px(hx_ + 6.8, hy_ + 0.2, hx('#4a5068'))
    # eye, cheek
    eye = m_rect(DW, DH, hx_ + 1.2, hy_ - 1.6, hx_ + 2.6, hy_ + 0.2)
    c.paint(eye, NOSE)
    c.px(hx_ + 2.4, hy_ - 1.4, hx('#ffffff'))
    c.px(hx_ - 0.8, hy_ + 2.4, PINK)
    mouth = m_line(DW, DH, (hx_ + 3.0, hy_ + 3.6), (hx_ + 6.6, hy_ + 3.4))
    c.paint(mouth, hx('#5a3a4a'))
    if tongue:
        c.paint(m_rect(DW, DH, hx_ + 4.2, hy_ + 4.2, hx_ + 5.6, hy_ + 5.8), hx('#f0707e'))
        c.px(hx_ + 5.0, hy_ + 6.4, hx('#d04a5e'))
    # bandana
    nx, ny = hx_ - 3.2, hy_ + 4.6
    ban = m_poly(DW, DH, [(nx - 3.4, ny - 0.8), (nx + 4.6, ny + 0.2), (nx + 1.6, ny + 5.6)])
    c.paint(ndi_dilate(ban) & ~ban & c.alpha, RED[0])
    c.paint(ban, RED[1]); c.paint(ban & ~shift(ban, 0, 1), RED[2]); c.paint(ban & ~shift(ban, -1, -1), RED[0])
    c.px(nx + 0.6, ny + 1.8, hx('#ffffff')); c.px(nx + 2.4, ny + 2.6, hx('#ffffff'))
    f.hm[ban] = 6.0
    outline(c, OUT)
    return f


def dog_frames():
    fr = {}
    for i in range(4):
        wag = [0.0, 1.2, 0.0, -1.0][i]
        fr[f'idle_{i}'] = draw_dog(body_dy=[0, 0, 1, 1][i] * 0.6, tail=wag, head_dy=[0, 0, 0.6, 0.6][i], tongue=i in (0, 1, 2))
    n = 6
    for i in range(n):
        ph = 2 * np.pi * i / n
        s, cph = np.sin(ph), np.cos(ph)
        # gallop: back pair and front pair swing in opposition; paws lift on the forward swing
        back = (4.2 * s, -max(0.0, cph) * 2.6)
        front = (-4.2 * s, -max(0.0, -cph) * 2.6)
        legs = ((back[0] - 1.0, back[1]), (back[0] + 1.0, back[1] * 0.7), (front[0] - 1.0, front[1]), (front[0] + 1.0, front[1] * 0.7))
        fr[f'run_{i}'] = draw_dog(body_dy=-abs(s) * 1.4, tilt=0.18 * cph, legs=legs, tail=1.5 + 0.6 * s, head_dy=-0.4 * cph,
                                  tongue=True, ears_back=1.4)
    fr['jump_0'] = draw_dog(tilt=0.35, legs=((-5.0, -1.0), (-3.6, -0.6), (4.6, -3.2), (6.0, -2.6)), tail=2.0, ears_back=1.8,
                            lift=2.0)
    fr['jump_1'] = draw_dog(tilt=-0.25, legs=((-4.6, -3.0), (-3.2, -2.4), (4.0, -0.6), (5.4, -0.2)), tail=1.0, ears_back=1.0,
                            lift=1.0)
    return fr


if __name__ == '__main__':
    import os, sys
    from PIL import Image
    out = sys.argv[1] if len(sys.argv) > 1 else '../out/preview'
    os.makedirs(out, exist_ok=True)
    fr = dog_frames()
    names = list(fr.keys())
    sheet = np.zeros((DH, len(names) * DW, 4), np.uint8); sheet[...] = (120, 150, 200, 255)
    for k, nme in enumerate(names):
        t = Cv(DW, DH); t.a[...] = (120, 150, 200, 255); t.a[DG, :, :3] = (235, 242, 255); t.blit(fr[nme].c)
        sheet[:, k * DW:(k + 1) * DW] = t.a
    Image.fromarray(upscale(sheet, 3), 'RGBA').save(f'{out}/dog_sheet.png')
    print(names)

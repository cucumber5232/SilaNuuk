"""Generate every sprite, lay out the level, render a lit preview and emit LevelData.cs."""
import os, sys, json
import numpy as np
from scipy import ndimage as ndi
from PIL import Image
from pix import *
import gen_bg, gen_town, gen_char, gen_dog

PPU = 32.0
ROOT = sys.argv[1] if len(sys.argv) > 1 else '../out'
ART = os.path.join(ROOT, 'Assets', 'Art')
PREV = os.path.join(ROOT, 'preview')
for d in ('Backgrounds', 'Player', 'Dog', 'Trash', 'Tiles', 'Props', 'FX'):
    os.makedirs(os.path.join(ART, d), exist_ok=True)
os.makedirs(PREV, exist_ok=True)

LIB = {}      # name -> dict(albedo, normal, emit, pivot(px from left, px from bottom))


def crop_to(arrs, alpha):
    ys, xs = np.where(alpha)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    return [a[y0:y1, x0:x1] if a is not None else None for a in arrs], (x0, y0)


def add(name, albedo, normal=None, emit=None, pivot='bc', crop=True, cut_bottom=0):
    a = albedo.a if isinstance(albedo, Cv) else albedo
    e = emit.a if isinstance(emit, Cv) else emit
    if e is not None and not (e[..., 3] > 0).any():
        e = None
    off = (0, 0)
    if crop:
        (a, normal, e), off = crop_to([a, normal, e], a[..., 3] > 0)
    if cut_bottom:
        a = a[:-cut_bottom]; normal = normal[:-cut_bottom] if normal is not None else None
        e = e[:-cut_bottom] if e is not None else None
    h, w = a.shape[:2]
    if pivot == 'bc':
        pv = (w / 2.0, 0.0)
    elif pivot == 'c':
        pv = (w / 2.0, h / 2.0)
    else:
        pv = pivot
    LIB[name] = dict(a=a, n=normal, e=e, pivot=pv, off=off, w=w, h=h)
    path = os.path.join(ART, name + '.png')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    save_rgba(np.ascontiguousarray(a), path)
    if normal is not None:
        save_rgba(np.ascontiguousarray(normal), os.path.join(ART, name + '_n.png'))
    if e is not None:
        save_rgba(np.ascontiguousarray(e), os.path.join(ART, name + '_emit.png'))
    return LIB[name]


def add_sp(name, sp, strength=1.0, **kw):
    return add(name, sp.c, sp.normal(strength), sp.e, **kw)


# ------------------------------------------------------------------ generate
print('backgrounds...')
add('Backgrounds/sky_night', gen_bg.gen_sky(), pivot='c', crop=False)
add('Backgrounds/sky_dusk', gen_bg.gen_sky_dusk(), pivot='c', crop=False)
add('Backgrounds/sky_day', gen_bg.gen_sky_day(), pivot='c', crop=False)
add('Backgrounds/sun', gen_bg.gen_sun(), pivot='c', crop=False)
add('Backgrounds/moon', gen_bg.gen_moon(), pivot='c', crop=False)
for i, (cw_, ch_) in enumerate(((150, 46), (210, 58), (110, 36))):
    add(f'Backgrounds/cloud_{i}', gen_bg.gen_cloud(cw_, ch_, seed=50 + i), pivot='c', crop=False)
add('Backgrounds/aurora_a', gen_bg.gen_aurora(960, 300, seed=11, strength=1.35), pivot='c', crop=False)
add('Backgrounds/aurora_b', gen_bg.gen_aurora(960, 300, seed=23, strength=1.0, n_ribbons=2), pivot='c', crop=False)
add('Backgrounds/mount_far', gen_bg.gen_mountains(1280, 220, seed=9, far=True), pivot=(640, 0), crop=False)
add('Backgrounds/mount_near', gen_bg.gen_mountains(1280, 220, seed=5), pivot=(640, 0), crop=False)
fj = gen_bg.gen_fjord(1280, 110)
add('Backgrounds/fjord', fj, pivot=(640, fj.h), crop=False)
add('Backgrounds/fjord_debris', gen_town.fjord_debris(), pivot=(0, 40), crop=False)
tf, tf_e = gen_town.gen_far_town()
add('Backgrounds/town_far', tf, pivot=(0, gen_town.BG_PAD), crop=False)
add('Backgrounds/town_far_lights', tf_e, pivot=(0, gen_town.BG_PAD), crop=False)
tm, tm_e = gen_town.gen_mid_town()
add('Backgrounds/town_mid', tm, pivot=(0, gen_town.BG_PAD), crop=False)
add('Backgrounds/town_mid_lights', tm_e, pivot=(0, gen_town.BG_PAD), crop=False)

print('props...')
HOUSES = [
    ('Props/house_red', dict(W=100, Hw=58, Hr=40, kind='gable', color='red', seed=1, lit=(1, 0, 1))),
    ('Props/house_yellow', dict(W=118, Hw=52, Hr=30, kind='side', color='yellow', seed=2, lit=(1, 1, 0))),
    ('Props/house_blue', dict(W=88, Hw=62, Hr=38, kind='gable', color='blue', seed=3, lit=(0, 1, 1))),
    ('Props/house_green', dict(W=104, Hw=50, Hr=28, kind='side', color='green', seed=4, lit=(1, 0, 1))),
    ('Props/house_teal', dict(W=92, Hw=56, Hr=36, kind='gable', color='teal', seed=8, lit=(1, 1, 0))),
]
HOUSE_LIGHTS = {}
for name, spec in HOUSES:
    sp = gen_town.house(**spec)
    gen_town.darken_emit(sp.c.a, sp.e.a)
    it = add_sp(name, sp, 0.9, cut_bottom=1)
    lab, n = ndi.label(it['e'][..., 3] > 0) if it['e'] is not None else (None, 0)
    pts = []
    for i in range(1, n + 1):
        ys, xs = np.where(lab == i)
        pts.append(((xs.mean() + 0.5 - it['pivot'][0]) / PPU, (it['h'] - ys.mean() - 0.5) / PPU, len(xs)))
    HOUSE_LIGHTS[name] = pts

lamp = gen_town.lamp_post()
gen_town.darken_emit(lamp.c.a, lamp.e.a)
it = add_sp('Props/lamp', lamp, 1.0, cut_bottom=1)
lx, ly = lamp.meta['light']
LAMP_LIGHT = ((lx - it['off'][0] + 0.5 - it['pivot'][0]) / PPU, (it['h'] + 1 - (ly - it['off'][1])) / PPU)
add_sp('Props/crate', gen_town.crate(), 1.0, cut_bottom=1)
add_sp('Props/barrel_blue', gen_town.barrel('blue', 1), 1.0, cut_bottom=1)
add_sp('Props/barrel_red', gen_town.barrel('red', 2), 1.0, cut_bottom=1)
add_sp('Props/fence', gen_town.fence(), 0.8, crop=False)
add_sp('Props/rack', gen_town.drying_rack(), 0.8, cut_bottom=1)
add_sp('Props/rock_a', gen_town.rock(56, 30, 1), 1.2, cut_bottom=1)
add_sp('Props/rock_b', gen_town.rock(96, 46, 2), 1.2, cut_bottom=1)
add_sp('Props/snowpile_a', gen_town.snow_pile(44, 14, 1), 1.0, crop=False)
add_sp('Props/snowpile_b', gen_town.snow_pile(28, 9, 2), 1.0, crop=False)
add_sp('Props/sled', gen_town.sled(), 0.8, cut_bottom=1)

print('tiles...')
tops = [gen_town.ground_top(i) for i in range(4)]
fills = [gen_town.ground_fill(i) for i in range(2)]
for i, t in enumerate(tops):
    add_sp(f'Tiles/ground_top_{i}', t, 1.0, pivot='c', crop=False)
for i, t in enumerate(fills):
    add_sp(f'Tiles/ground_fill_{i}', t, 1.0, pivot='c', crop=False)
for p in 'lmr':
    add_sp(f'Tiles/plat_wood_{p}', gen_town.wood_platform(p), 0.8, pivot='c', crop=False)

CHUNK_W, CHUNK_ROWS = 8, 5


def ground_chunk(seed):
    rng = np.random.default_rng(seed)
    w, h = CHUNK_W * 32, (1 + CHUNK_ROWS) * 32
    a = np.zeros((h, w, 4), np.uint8); hm = np.zeros((h, w))
    for x in range(CHUNK_W):
        t = tops[int(rng.integers(0, 4))]
        a[0:32, x * 32:(x + 1) * 32] = t.c.a; hm[0:32, x * 32:(x + 1) * 32] = t.hm
        for r in range(CHUNK_ROWS):
            f = fills[int(rng.integers(0, 2))]
            a[(r + 1) * 32:(r + 2) * 32, x * 32:(x + 1) * 32] = f.c.a; hm[(r + 1) * 32:(r + 2) * 32, x * 32:(x + 1) * 32] = f.hm
    # darken with depth
    yy = np.mgrid[0:h, 0:w][0]
    dark = np.clip((yy - 40) / 120.0, 0, 1)[..., None]
    a[..., :3] = (a[..., :3] * (1 - 0.45 * dark)).astype(np.uint8)
    return a, normal_from_height(hm, a[..., 3] > 0, 1.0)


for i in range(3):
    a, n = ground_chunk(40 + i)
    add(f'Tiles/ground_chunk_{i}', a, n, pivot=(0, a.shape[0]), crop=False)


def wood_run(n):
    parts = ['l'] + ['m'] * (n - 2) + ['r']
    sps = [gen_town.wood_platform(p) for p in parts]
    a = np.concatenate([s.c.a for s in sps], axis=1)
    hm = np.concatenate([s.hm for s in sps], axis=1)
    return a, normal_from_height(hm, a[..., 3] > 0, 0.8)


for n in (3, 4, 5):
    a, nm = wood_run(n)
    add(f'Tiles/plat_wood_{n}', a, nm, pivot=(a.shape[1] / 2.0, 16 - 2), crop=False)   # pivot on the walking surface

print('player...')
frames = gen_char.all_frames()
PLAYER_PIVOT = (gen_char.CX + 0.5, gen_char.CH - (gen_char.G + 1))
for nme, f in frames.items():
    add(f'Player/{nme}', f.c, normal_from_height(f.hm, f.c.alpha, 0.85), pivot=PLAYER_PIVOT, crop=False)

print('dog, trash...')
DOG_PIVOT = (22.5, gen_dog.DH - (gen_dog.DG + 1))
for nme, f in gen_dog.dog_frames().items():
    add(f'Dog/{nme}', f.c, normal_from_height(f.hm, f.c.alpha, 0.8), pivot=DOG_PIVOT, crop=False)
for k, fn in gen_town.TRASH.items():
    add_sp(f'Trash/{k}', fn(), 0.8, cut_bottom=1)
rain = np.zeros((2, 2, 4), np.uint8); rain[:, :, :3] = (214, 232, 255); rain[:, :, 3] = 255
add('FX/raindrop', rain, pivot='c', crop=False)
sh_small = gen_town.blob_shadow(20, 6)
add('FX/blob_shadow_small', sh_small, pivot='c', crop=False)
add('FX/blob_shadow', gen_town.blob_shadow(), pivot='c', crop=False)
add('FX/glow', gen_town.light_glow(24), pivot='c', crop=False)
add('FX/snowflake', gen_town.snowflake(), pivot='c', crop=False)

# ------------------------------------------------------------------ level layout
SPR = []      # dict(sprite,x,y,order,lit,emit,px,py,col=(w,h,ox,oy),group,alpha,tint)
LIGHTS = []   # dict(kind,x,y,color,intensity,inner,outer,falloff,flicker,group)
CAM0 = (7.5, 2.9)
LEVEL = (0.0, 64.0)
PLAYER_START = (4.0, 0.0)


def S(sprite, x, y, order, lit=True, px=0.0, py=0.0, col=None, group='Props', alpha=1.0, tint=(1, 1, 1), flip=False, oneway=False):
    it = LIB[sprite]
    SPR.append(dict(sprite=sprite, x=x, y=y, order=order, lit=lit, emit=(sprite + '_emit') if it['e'] is not None else '',
                    px=px, py=py, col=col, group=group, alpha=alpha, tint=tint, flip=flip, oneway=oneway))


def Lp(x, y, color, intensity, inner, outer, falloff=0.6, flicker=0.0, group='Lights', glow=0.0):
    LIGHTS.append(dict(kind=1, x=x, y=y, color=color, intensity=intensity, inner=inner, outer=outer, falloff=falloff,
                       flicker=flicker, group=group, glow=glow))


def backdrop(sprite, sx, sy, order, fx, fy, group='Backdrop', alpha=1.0):
    """sx, sy: where the sprite pivot sits (world) when the camera rests at CAM0."""
    S(sprite, sx - CAM0[0] * fx, sy - CAM0[1] * fy, order, lit=False, px=fx, py=fy, group=group, alpha=alpha)


def scr_y(py_from_top):   # screen px from top (270 view) -> world y at rest
    return CAM0[1] + (135 - py_from_top) / PPU


HOR = 150
SKY_Y = scr_y(HOR) + (gen_bg.HORIZON - 270) / PPU
backdrop('Backgrounds/sky_night', CAM0[0], SKY_Y, -100, 1.0, 1.0, group='SkyNight')
backdrop('Backgrounds/sky_dusk', CAM0[0], SKY_Y, -99, 1.0, 1.0, group='SkyDusk')
backdrop('Backgrounds/sky_day', CAM0[0], SKY_Y, -98, 1.0, 1.0, group='SkyDay')
backdrop('Backgrounds/moon', CAM0[0] - 4, scr_y(40), -97, 1.0, 1.0, group='Moon')
backdrop('Backgrounds/sun', CAM0[0] + 4, scr_y(40), -97, 1.0, 1.0, group='Sun')
backdrop('Backgrounds/aurora_b', CAM0[0] + 3, scr_y(52), -96, 0.985, 1.0, group='Aurora', alpha=0.7)
backdrop('Backgrounds/aurora_a', CAM0[0] - 1, scr_y(70), -95, 0.97, 1.0, group='Aurora')
CLOUDS = [(0, -19.0, 30), (1, -9.5, 64), (2, -1.0, 22), (0, 6.5, 84), (1, 15.0, 40), (2, 21.0, 96), (0, -15.0, 104), (2, 10.0, 56)]
for ci, cx_, cy_ in CLOUDS:
    backdrop(f'Backgrounds/cloud_{ci}', CAM0[0] + cx_, scr_y(cy_), -93, 0.96, 1.0, group='Clouds', alpha=0.9)
backdrop('Backgrounds/mount_far', CAM0[0] + 6, scr_y(HOR + 2), -90, 0.95, 0.97)
backdrop('Backgrounds/mount_near', CAM0[0] + 1.5, scr_y(HOR + 8), -88, 0.90, 0.95)
backdrop('Backgrounds/fjord', CAM0[0], scr_y(HOR), -85, 0.86, 0.94)
for i in range(-1, 3):
    backdrop('Backgrounds/fjord_debris', -8 + i * 20.0, scr_y(HOR + 3), -84, 0.86, 0.94, group='Pollution')
for i in range(-1, 3):
    backdrop('Backgrounds/town_far', -6 + i * 20.0, scr_y(248), -80, 0.72, 0.9)
    backdrop('Backgrounds/town_far_lights', -6 + i * 20.0, scr_y(248), -79, 0.72, 0.9, group='NightGlow')
for i in range(-1, 4):
    backdrop('Backgrounds/town_mid', -9 + i * 20.0, scr_y(254), -70, 0.46, 0.8)
    backdrop('Backgrounds/town_mid_lights', -9 + i * 20.0, scr_y(254), -69, 0.46, 0.8, group='NightGlow')

# ground
x = -24.0; i = 0
while x < 88:
    S(f'Tiles/ground_chunk_{i % 3}', x, 0.0, 0, group='Ground')
    x += CHUNK_W; i += 1
GROUND_COL = dict(x=32.0, y=-3.0, w=112.0, h=6.0)

# houses (backdrop of the play lane)
house_x = [(6.2, 'Props/house_red'), (16.6, 'Props/house_yellow'), (28.4, 'Props/house_blue'), (40.5, 'Props/house_green'),
           (51.0, 'Props/house_teal'), (61.0, 'Props/house_red'), (-4.5, 'Props/house_blue'), (71.0, 'Props/house_yellow')]
for hxw, nme in house_x:
    S(nme, hxw, 0.0, -20, group='Houses')
    for (dx, dy, area) in HOUSE_LIGHTS[nme]:
        big = area > 60
        Lp(hxw + dx, dy, (1.0, 0.74, 0.42), 0.6 if big else 0.42, 0.15, 2.0 if big else 1.2, 0.7, 0.04, group='WindowLights',
           glow=1.0 if big else 0.6)

for lxw in (2.6, 11.6, 21.9, 34.6, 46.2, 56.4, 66.0, -6.0):
    S('Props/lamp', lxw, 0.0, -10, group='Lamps')
    Lp(lxw + LAMP_LIGHT[0], LAMP_LIGHT[1], (1.0, 0.78, 0.46), 1.35, 0.4, 5.2, 0.55, 0.06, group='LampLights', glow=1.6)

# decor behind the player
for fx_ in (9.6, 10.6, 20.4, 21.4, 22.4, 36.6, 37.6, 44.0, 58.2, 59.2):
    S('Props/fence', fx_, 0.0, -15, group='Decor')
S('Props/rack', 13.6, 0.0, -14, group='Decor')
S('Props/rack', 47.6, 0.0, -14, group='Decor')
S('Props/sled', 45.5, 0.0, -13, group='Decor')
S('Props/sled', 54.0, 0.0, -13, group='Decor', flip=True)
S('Props/barrel_blue', 1.2, 0.0, -12, group='Decor')
S('Props/barrel_red', 31.6, 0.0, -12, group='Decor')
S('Props/barrel_blue', 32.3, 0.0, -12, group='Decor')
for sx_, nm in ((3.4, 'a'), (15.0, 'b'), (26.0, 'a'), (38.8, 'b'), (49.6, 'a'), (62.6, 'b'), (-2.0, 'a')):
    S(f'Props/snowpile_{nm}', sx_, -0.06, -11, group='Decor')

# platforms / obstacles (with colliders: w,h,ox,oy in units relative to the pivot)
S('Props/crate', 8.6, 0.0, 2, col=(0.75, 0.80, 0, 0.40), group='Solid')
S('Props/crate', 18.0, 0.0, 2, col=(0.75, 0.80, 0, 0.40), group='Solid')
S('Props/crate', 18.78, 0.0, 2, col=(0.75, 0.80, 0, 0.40), group='Solid')
S('Props/crate', 18.4, 0.78, 2, col=(0.75, 0.80, 0, 0.40), group='Solid')
S('Tiles/plat_wood_4', 13.0, 1.55, 2, col=(4.0, 0.25, 0, -0.125), group='Solid', oneway=True)
S('Props/rock_b', 24.3, 0.0, 2, col=(2.1, 1.1, 0, 0.55), group='Solid')
S('Tiles/plat_wood_5', 33.0, 1.9, 2, col=(5.0, 0.25, 0, -0.125), group='Solid', oneway=True)
S('Tiles/plat_wood_3', 38.4, 3.3, 2, col=(3.0, 0.25, 0, -0.125), group='Solid', oneway=True)
S('Props/rock_a', 43.2, 0.0, 2, col=(1.3, 0.72, 0, 0.36), group='Solid')
S('Props/crate', 50.2, 0.0, 2, col=(0.75, 0.80, 0, 0.40), group='Solid')
S('Tiles/plat_wood_4', 54.0, 1.6, 2, col=(4.0, 0.25, 0, -0.125), group='Solid', oneway=True)
S('Tiles/plat_wood_3', 58.6, 2.9, 2, col=(3.0, 0.25, 0, -0.125), group='Solid', oneway=True)
# foreground snow (in front of the player)
for sx_, nm in ((6.4, 'b'), (21.0, 'a'), (30.2, 'b'), (45.4, 'a'), (57.0, 'b')):
    S(f'Props/snowpile_{nm}', sx_, -0.12, 14, group='Foreground')

# rubbish to clean up: (kind, x, y of the surface it lies on)
TRASH = [
    ('bottle', 2.0, 0), ('bag', 5.4, 0), ('can', 7.3, 0), ('can', 8.6, 0.80), ('net', 10.4, 0), ('bottle', 12.3, 0),
    ('can', 12.0, 1.55), ('bag', 14.2, 1.55), ('tire', 15.8, 0), ('bottle', 18.4, 1.58), ('can', 20.2, 0), ('bag', 22.6, 0),
    ('net', 24.3, 1.10), ('drum', 27.4, 0), ('bottle', 29.6, 0), ('can', 31.0, 0), ('bottle', 31.6, 1.9), ('bag', 34.4, 1.9),
    ('tire', 36.0, 0), ('can', 38.4, 3.3), ('bag', 41.4, 0), ('can', 43.2, 0.72), ('net', 45.2, 0), ('bottle', 48.4, 0),
    ('drum', 52.0, 0), ('net', 53.2, 1.6), ('can', 55.4, 1.6), ('bag', 57.2, 0), ('bottle', 58.6, 2.9), ('net', 60.4, 0),
    ('tire', 62.4, 0), ('can', 63.2, 0),
]
DOG_START = (PLAYER_START[0] - 1.3, 0.0)

GLOBAL_LIGHT = dict(color=(0.50, 0.60, 1.0), intensity=0.62)
AURORA_LIGHTS = [dict(x=xx_, y=11.0, color=(0.35, 1.0, 0.75), intensity=0.38, inner=4.0, outer=17.0) for xx_ in (8, 30, 52)]


# ------------------------------------------------------------------ preview renderer (approximates URP 2D lighting)
TOD = {
    'night': dict(glob=(0.50, 0.60, 1.0), gi=0.62, tint=(0.36, 0.45, 0.80), dusk=0.0, day=0.0, night=1.0),
    'dusk': dict(glob=(1.0, 0.74, 0.62), gi=0.85, tint=(1.0, 0.72, 0.64), dusk=1.0, day=0.12, night=0.4),
    'day': dict(glob=(1.0, 0.98, 0.95), gi=0.96, tint=(1.0, 1.0, 1.0), dusk=0.0, day=1.0, night=0.0),
}


def render(cam=(7.5, 2.9), player=None, view=(480, 270), bloom=True, tod='night', dog=None, trash=True):
    T = TOD[tod]
    VW, VH = view
    col = np.zeros((VH, VW, 3), float)
    yy, xx = np.mgrid[0:VH, 0:VW]
    draws = []
    for s in SPR:
        draws.append((s['order'], s))

    def extra(sprite, x, y, order, lit=True, flip=False):
        draws.append((order, dict(sprite=sprite, x=x, y=y, order=order, lit=lit, emit='', px=0, py=0, alpha=1, tint=(1, 1, 1),
                                  flip=flip, group='Extra')))
    if trash:
        for k, tx, ty in TRASH:
            extra('Trash/' + k, tx, ty, 6)
    if player is not None:
        extra(player[0], player[1], player[2] - 2 / PPU, 10, flip=player[3] if len(player) > 3 else False)
        extra('FX/blob_shadow', player[1], player[4] if len(player) > 4 else 0.0, 5, lit=False)
    if dog is not None:
        extra(dog[0], dog[1], dog[2] - 1 / PPU, 9)
        extra('FX/blob_shadow_small', dog[1], dog[2], 5, lit=False)
    draws.sort(key=lambda t: t[0])
    lights = list(LIGHTS)
    night = T['night']

    def light_at(sx0, sy0, w, h, normal):
        ys = np.arange(sy0, sy0 + h); xs = np.arange(sx0, sx0 + w)
        X, Y = np.meshgrid(xs, ys)
        WX = cam[0] + (X + 0.5 - VW / 2) / PPU
        WY = cam[1] - (Y + 0.5 - VH / 2) / PPU
        acc = np.zeros((h, w, 3)) + np.array(T['glob']) * T['gi']
        if night <= 0.01:
            return acc
        if normal is not None:
            n = normal[..., :3].astype(float) / 255 * 2 - 1
        for L in lights + [dict(kind=1, x=a_['x'], y=a_['y'], color=a_['color'], intensity=a_['intensity'], inner=a_['inner'],
                                outer=a_['outer'], falloff=0.9) for a_ in AURORA_LIGHTS]:
            dx = L['x'] - WX; dy = L['y'] - WY
            d = np.sqrt(dx * dx + dy * dy)
            if d.min() > L['outer']:
                continue
            t = np.clip((L['outer'] - d) / max(L['outer'] - L['inner'], 1e-3), 0, 1)
            att = t ** (1.0 + 2.2 * L['falloff'])
            if normal is not None:
                dz = 3.0
                ln = np.sqrt(dx * dx + dy * dy + dz * dz)
                ndl = np.clip((n[..., 0] * dx + n[..., 1] * dy + n[..., 2] * dz) / ln, 0, 1)
                att = att * ndl * 1.25
            acc += att[..., None] * np.array(L['color']) * L['intensity'] * night
        return acc

    def put(arr, sx0, sy0, mul=None, alpha=1.0, add=False):
        h, w = arr.shape[:2]
        x0, y0 = max(sx0, 0), max(sy0, 0); x1, y1 = min(sx0 + w, VW), min(sy0 + h, VH)
        if x1 <= x0 or y1 <= y0:
            return
        sub = arr[y0 - sy0:y1 - sy0, x0 - sx0:x1 - sx0].astype(float)
        rgb = sub[..., :3] / 255.0
        if mul is not None:
            rgb = rgb * mul[y0 - sy0:y1 - sy0, x0 - sx0:x1 - sx0]
        a = sub[..., 3:4] / 255.0 * alpha
        if add:
            col[y0:y1, x0:x1] += rgb * a
        else:
            col[y0:y1, x0:x1] = col[y0:y1, x0:x1] * (1 - a) + rgb * a

    for _, s in draws:
        it = LIB[s['sprite']]
        px_ = s['x'] + cam[0] * s['px']; py_ = s['y'] + cam[1] * s['py']
        a = it['a']; n = it['n']; e = it['e']
        pvx = it['pivot'][0]
        if s.get('flip'):
            a = a[:, ::-1]; pvx = it['w'] - pvx
            if n is not None:
                n = n[:, ::-1].copy(); n[..., 0] = 255 - n[..., 0]
            if e is not None:
                e = e[:, ::-1]
        sx0 = int(round((px_ - cam[0]) * PPU + VW / 2 - pvx))
        sy0 = int(round(VH / 2 - (py_ - cam[1]) * PPU - (it['h'] - it['pivot'][1])))
        if sx0 > VW or sy0 > VH or sx0 + it['w'] < 0 or sy0 + it['h'] < 0:
            continue
        g = s['group']
        if s['lit']:
            put(a, sx0, sy0, mul=light_at(sx0, sy0, it['w'], it['h'], n), alpha=s['alpha'])
            if e is not None and night > 0.01:
                put(e, sx0, sy0, alpha=night)
        else:
            alpha = s['alpha']; tint = (1, 1, 1)
            if g == 'SkyDusk': alpha *= T['dusk']
            elif g == 'SkyDay': alpha *= T['day']
            elif g in ('Aurora', 'NightGlow', 'Moon'): alpha *= night
            elif g == 'Sun': alpha *= max(T['day'], T['dusk'] * 0.8)
            elif g in ('Backdrop', 'Clouds', 'Pollution'): tint = T['tint']
            elif g == 'Extra': tint = (1, 1, 1)
            if alpha <= 0.01:
                continue
            put(a * np.array(list(tint) + [1.0]), sx0, sy0, alpha=alpha)
    if night > 0.01:
        g = LIB['FX/glow']['a']
        for L in LIGHTS:
            if L.get('glow', 0) > 0:
                k = L['glow']
                size = 96 if k >= 1.5 else 48
                gi = np.array(Image.fromarray(g).resize((size, size), Image.NEAREST)).astype(float)
                gi[..., :3] = np.array(L['color']) * 255
                sx0 = int(round((L['x'] - cam[0]) * PPU + VW / 2 - size / 2)); sy0 = int(round(VH / 2 - (L['y'] - cam[1]) * PPU - size / 2))
                put(gi, sx0, sy0, alpha=0.28 * night, add=True)
    out = col
    if bloom:
        br = np.clip(out - 0.98, 0, None)
        bl = ndi.gaussian_filter(br, (5, 5, 0)) * 1.2 + ndi.gaussian_filter(br, (14, 14, 0)) * 0.8
        out = out + bl
    d = np.sqrt(((xx - VW / 2) / (VW / 2)) ** 2 + ((yy - VH / 2) / (VH / 2)) ** 2)
    out = out * (1 - 0.22 * np.clip(d - 0.55, 0, 1))[..., None]
    out = np.clip(out, 0, 1)
    return (out * 255).astype(np.uint8)


# ------------------------------------------------------------------ C# level data for the Unity scene builder
def f(v):
    s = ('%.4f' % float(v)).rstrip('0').rstrip('.')
    if s in ('-0', ''):
        s = '0'
    return s + 'f'


def b_(v):
    return 'true' if v else 'false'


def emit_cs(path):
    L = []
    A = L.append
    A('// <auto-generated>')
    A('// Generato da Tools/ArtGenerator/build_assets.py: non modificare a mano.')
    A('// Descrive sprite, disposizione del livello e luci usati da SceneBuilder.')
    A('// </auto-generated>')
    A('using UnityEngine;')
    A('')
    A('public static class LevelData')
    A('{')
    A('    public const int PixelsPerUnit = %d;' % int(PPU))
    A('    public const int ReferenceWidth = 480;')
    A('    public const int ReferenceHeight = 270;')
    A('    public static readonly Vector2 CameraStart = new Vector2(%s, %s);' % (f(CAM0[0]), f(CAM0[1])))
    A('    public static readonly Vector2 PlayerStart = new Vector2(%s, %s);' % (f(PLAYER_START[0]), f(PLAYER_START[1])))
    A('    public const float LevelMinX = %s;' % f(LEVEL[0]))
    A('    public const float LevelMaxX = %s;' % f(LEVEL[1]))
    A('    public static readonly Rect GroundCollider = new Rect(%s, %s, %s, %s);' % (
        f(GROUND_COL['x'] - GROUND_COL['w'] / 2), f(GROUND_COL['y'] - GROUND_COL['h'] / 2), f(GROUND_COL['w']), f(GROUND_COL['h'])))
    A('    public static readonly Color GlobalLightColor = new Color(%s, %s, %s, 1f);' % tuple(f(c) for c in GLOBAL_LIGHT['color']))
    A('    public const float GlobalLightIntensity = %s;' % f(GLOBAL_LIGHT['intensity']))
    A('    public static readonly Vector2 PlayerPivotPixels = new Vector2(%s, %s);' % (f(PLAYER_PIVOT[0]), f(PLAYER_PIVOT[1])))
    A('    public static readonly Vector2 DogStart = new Vector2(%s, %s);' % (f(DOG_START[0]), f(DOG_START[1])))
    A('')
    A('    public struct Art')
    A('    {')
    A('        public string path; public float pivotX, pivotY; public bool normal, emit;')
    A('        public Art(string path, float pivotX, float pivotY, bool normal, bool emit)')
    A('        { this.path = path; this.pivotX = pivotX; this.pivotY = pivotY; this.normal = normal; this.emit = emit; }')
    A('    }')
    A('')
    A('    public struct Item')
    A('    {')
    A('        public string sprite, group; public float x, y; public int order; public bool lit, flip, oneWay;')
    A('        public float parallaxX, parallaxY, alpha, colW, colH, colX, colY;')
    A('        public Item(string sprite, string group, float x, float y, int order, bool lit, bool flip, float parallaxX, float parallaxY,')
    A('            float alpha, float colW, float colH, float colX, float colY, bool oneWay)')
    A('        {')
    A('            this.sprite = sprite; this.group = group; this.x = x; this.y = y; this.order = order; this.lit = lit; this.flip = flip;')
    A('            this.parallaxX = parallaxX; this.parallaxY = parallaxY; this.alpha = alpha;')
    A('            this.colW = colW; this.colH = colH; this.colX = colX; this.colY = colY; this.oneWay = oneWay;')
    A('        }')
    A('    }')
    A('')
    A('    public struct Trash')
    A('    {')
    A('        public string sprite; public float x, y;')
    A('        public Trash(string sprite, float x, float y) { this.sprite = sprite; this.x = x; this.y = y; }')
    A('    }')
    A('')
    A('    public struct PointLight')
    A('    {')
    A('        public string group; public float x, y, r, g, b, intensity, inner, outer, falloff, flicker, glow;')
    A('        public PointLight(string group, float x, float y, float r, float g, float b, float intensity, float inner, float outer,')
    A('            float falloff, float flicker, float glow)')
    A('        {')
    A('            this.group = group; this.x = x; this.y = y; this.r = r; this.g = g; this.b = b; this.intensity = intensity;')
    A('            this.inner = inner; this.outer = outer; this.falloff = falloff; this.flicker = flicker; this.glow = glow;')
    A('        }')
    A('    }')
    A('')
    A('    /// <summary>Tutti gli sprite in Assets/Art (percorso senza estensione, pivot normalizzato).</summary>')
    A('    public static readonly Art[] Sprites =')
    A('    {')
    for name in sorted(LIB.keys()):
        it = LIB[name]
        A('        new Art("%s", %s, %s, %s, %s),' % (name, f(it['pivot'][0] / it['w']), f(it['pivot'][1] / it['h']), b_(it['n'] is not None), b_(it['e'] is not None)))
    A('    };')
    A('')
    A('    /// <summary>Oggetti della scena. Gli sfondi in parallasse sono posizionati per la camera in CameraStart.</summary>')
    A('    public static readonly Item[] Items =')
    A('    {')
    for s in SPR:
        x = s['x'] + CAM0[0] * s['px']; y = s['y'] + CAM0[1] * s['py']
        col = s['col'] or (0, 0, 0, 0)
        A('        new Item("%s", "%s", %s, %s, %d, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s),' % (
            s['sprite'], s['group'], f(x), f(y), s['order'], b_(s['lit']), b_(s['flip']), f(s['px']), f(s['py']), f(s['alpha']),
            f(col[0]), f(col[1]), f(col[2]), f(col[3]), b_(s.get('oneway'))))
    A('    };')
    A('')
    A('    /// <summary>Rifiuti da raccogliere (posizione del punto d\'appoggio).</summary>')
    A('    public static readonly Trash[] TrashItems =')
    A('    {')
    for k, tx, ty in TRASH:
        A('        new Trash("Trash/%s", %s, %s),' % (k, f(tx), f(ty)))
    A('    };')
    A('')
    A('    public static readonly PointLight[] Lights =')
    A('    {')
    for l in LIGHTS:
        A('        new PointLight("%s", %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s),' % (
            l['group'], f(l['x']), f(l['y']), f(l['color'][0]), f(l['color'][1]), f(l['color'][2]), f(l['intensity']), f(l['inner']),
            f(l['outer']), f(l['falloff']), f(l['flicker']), f(l['glow'])))
    for a in AURORA_LIGHTS:
        A('        new PointLight("AuroraLights", %s, %s, %s, %s, %s, %s, %s, %s, 0.9f, 0.35f, 0f),' % (
            f(a['x']), f(a['y']), f(a['color'][0]), f(a['color'][1]), f(a['color'][2]), f(a['intensity']), f(a['inner']), f(a['outer'])))
    A('    };')
    A('}')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', newline='\n') as fh:
        fh.write('\n'.join(L) + '\n')


emit_cs(os.path.join(ROOT, 'Assets', 'Editor', 'LevelData.cs'))


if __name__ == '__main__':
    shots = [
        ('shot_day', (7.5, 2.9), ('Player/idle_0', 4.0, 0.0, False, 0.0), 'day', ('Dog/idle_0', 2.7, 0.0)),
        ('shot_dusk', (14.0, 2.9), ('Player/run_2', 13.0, 0.0, False, 0.0), 'dusk', ('Dog/run_1', 11.6, 0.0)),
        ('shot_night', (29.0, 2.9), ('Player/sprint_2', 30.0, 0.0, False, 0.0), 'night', ('Dog/run_3', 28.4, 0.0)),
        ('shot_high', (38.5, 4.4), ('Player/idle_0', 38.6, 3.3, False, 3.3), 'day', ('Dog/idle_1', 37.6, 3.3)),
    ]
    for nme, cam, pl, tod, dg in shots:
        img = render(cam, pl, tod=tod, dog=dg)
        Image.fromarray(upscale(img, 2)).save(os.path.join(PREV, nme + '.png'))
    json.dump(dict(sprites=len(SPR), lights=len(LIGHTS), trash=len(TRASH)), sys.stdout)
    print()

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
for d in ('Backgrounds', 'Player', 'Dog', 'Trash', 'Tiles', 'Props', 'FX', 'Npc'):
    os.makedirs(os.path.join(ART, d), exist_ok=True)
os.makedirs(PREV, exist_ok=True)

LIB = {}      # name -> dict(albedo, normal, emit, pivot(px from left, px from bottom))
CLIPPED = []  # sprites whose drawing touches the canvas edge (by design for fences, snow piles, headlands)
FIXED = []    # sprites that reached the edge and got their outline completed


def crop_to(arrs, alpha):
    ys, xs = np.where(alpha)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    return [a[y0:y1, x0:x1] if a is not None else None for a in arrs], (x0, y0)


def add(name, albedo, normal=None, emit=None, pivot='bc', crop=True, cut_bottom=0):
    a = albedo.a if isinstance(albedo, Cv) else albedo
    e = emit.a if isinstance(emit, Cv) else emit
    # a drawing that reaches the top or the sides of its canvas has probably been clipped there (and lost its outline)
    if not name.startswith(('Backgrounds/', 'Tiles/', 'FX/')):
        al_ = (a[..., 3] > 0) & (a[..., :3] != np.array(gen_town.OUT, np.uint8)).any(axis=2)     # opaque and not outline
        touch = [n_ for n_, m_ in (('top', al_[0]), ('left', al_[:, 0]), ('right', al_[:, -1])) if m_.any()]
        if touch and crop:
            # the shape reaches the edge, so its dark outline could not be drawn there: give it one more pixel all round
            a = np.pad(a, ((1, 1), (1, 1), (0, 0)))
            if normal is not None:
                normal = np.pad(normal, ((1, 1), (1, 1), (0, 0)))
            if e is not None:
                e = np.pad(e, ((1, 1), (1, 1), (0, 0)))
            solid = a[..., 3] > 0
            ring = ndi.binary_dilation(solid) & ~solid
            ring[-1, :] = False                                   # not under the feet: that is where it stands
            a[ring, :3] = gen_town.OUT; a[ring, 3] = 255
            if normal is not None:
                normal[ring] = (128, 128, 255, 255)
            FIXED.append(name)
        elif touch:
            CLIPPED.append((name, touch))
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

print('harbour, coast, things to clean, townspeople...')
hf, hf_e = gen_town.gen_harbor_far()
add('Backgrounds/harbor_far', hf, pivot=(0, gen_town.BG_PAD), crop=False)
add('Backgrounds/harbor_far_lights', hf_e, pivot=(0, gen_town.BG_PAD), crop=False)
cm, cm_e = gen_town.gen_mid_town(seed=77, gap=(70, 150), palette=['red', 'teal', 'yellow', 'blue'])
add('Backgrounds/coast_mid', cm, pivot=(0, gen_town.BG_PAD), crop=False)
add('Backgrounds/coast_mid_lights', cm_e, pivot=(0, gen_town.BG_PAD), crop=False)
add('Backgrounds/icebergs_far', gen_bg.gen_icebergs(1280, 46, seed=3), pivot=(640, 0), crop=False)
add('Backgrounds/icebergs_near', gen_bg.gen_icebergs(1280, 92, seed=14, big=True), pivot=(640, 0), crop=False)
add('Backgrounds/smog', gen_bg.gen_smog(), pivot='c', crop=False)

add_sp('Props/bin', gen_town.bin_sprite(), 1.0, cut_bottom=1)
wc_sp, wc_dirt = gen_town.wc_cabin()
add_sp('Props/wc', wc_sp, 1.0, crop=False, pivot=(wc_sp.w / 2.0, 1.0))
add('Props/wc_dirt', wc_dirt, pivot=(wc_sp.w / 2.0, 1.0), crop=False)
for i in range(3):
    add(f'Props/stain_{i}', gen_town.stain(i), pivot='bc', crop=False)
add_sp('Props/oil', gen_town.oil_puddle(), 0.6, pivot=(21.0, 4.0), crop=False)
add_sp('Props/container_blue', gen_town.container('blue', 0), 1.0, cut_bottom=1)
add_sp('Props/container_red', gen_town.container('red', 1), 1.0, cut_bottom=1)
add_sp('Props/bollard', gen_town.bollard(), 1.0, cut_bottom=1)
boat_sp = gen_town.boat()
gen_town.darken_emit(boat_sp.c.a, boat_sp.e.a)
BOAT_DECK, BOAT_WL = boat_sp.meta['deck'], boat_sp.meta['waterline']
add('Props/boat', boat_sp.c.a[:BOAT_WL], boat_sp.normal(1.0)[:BOAT_WL], boat_sp.e.a[:BOAT_WL], pivot=(0.0, BOAT_WL - BOAT_DECK), crop=False)
PIER_H = 192
for i in range(2):
    add_sp(f'Tiles/pier_chunk_{i}', gen_town.pier_chunk(i, H=PIER_H), 1.0, pivot=(0, PIER_H - 2), crop=False)
add_sp('Tiles/water_chunk', gen_town.pier_chunk(5, H=PIER_H, open_water=True), 0.4, pivot=(0, PIER_H - 2), crop=False)
add('Tiles/water_front', gen_town.water_front(), pivot=(0, 12), crop=False)
add('FX/sparkle', gen_town.sparkle(), pivot='c', crop=False)
add('FX/splash', gen_town.splash(), pivot='c', crop=False)
HEAD_H = 236
add('Props/headland', gen_town.headland(W=768, H=HEAD_H), pivot=(384, 60), crop=False)
tank_sp, tank_leak, tank_valve = gen_town.fuel_tank()
add_sp('Props/tank', tank_sp, 1.0, crop=False, pivot=(tank_sp.w / 2.0, 1.0))
add('Props/tank_leak', tank_leak, pivot=(tank_sp.w / 2.0, 1.0), crop=False)
TANK_VALVE = ((tank_valve[0] - tank_sp.w / 2.0) / PPU, (tank_sp.h - 1.0 - tank_valve[1]) / PPU)
heap_fire, heap_ash = gen_town.burning_heap()
add('Props/heap_fire', heap_fire, pivot=(heap_fire.w / 2.0, 1.0), crop=False)
add_sp('Props/heap_ash', heap_ash, 0.8, crop=False, pivot=(heap_fire.w / 2.0, 1.0))
add('Props/ghost_net', gen_town.ghost_net(), pivot=(23.0, 6.0), crop=False)
tail_bad, tail_good = gen_town.tailings()
add('Props/tailings', tail_bad, pivot=(tail_bad.w / 2.0, 1.0), crop=False)
add_sp('Props/tundra', tail_good, 0.6, crop=False, pivot=(tail_bad.w / 2.0, 1.0))
add_sp('Props/barrel_rust', gen_town.rusty_barrel(), 1.0, cut_bottom=1)
add_sp('Props/skip', gen_town.scrap_skip(), 0.8, cut_bottom=1)
add_sp('Props/sign', gen_town.info_sign(), 0.8, cut_bottom=1)
add('FX/smoke', gen_town.smoke_puff(), pivot='c', crop=False)
NPC_STYLES = ('npc_red', 'npc_teal', 'npc_worker')
for st in NPC_STYLES:
    for nme, f in gen_char.npc_frames(st).items():
        add(f'Npc/{nme}', f.c, normal_from_height(f.hm, f.c.alpha, 0.85), pivot=PLAYER_PIVOT, crop=False)

# ------------------------------------------------------------------ the world: one continuous walk through three places
class Level:
    def __init__(self, key, scene, done, cam0=(7.5, 2.9), bounds=(0.0, 64.0), walls=None, player=(4.0, 0.0), hour=8.5, weather=0):
        self.key, self.scene, self.done = key, scene, done
        self.cam0, self.bounds, self.player, self.hour, self.weather = cam0, bounds, player, hour, weather
        self.walls = walls or bounds
        self.dog = (player[0] - 1.3, player[1])
        self.spr, self.lights, self.trash, self.bins, self.clean, self.npcs, self.roofs, self.ground = [], [], [], [], [], [], [], []
        self.aurora, self.zones, self.pushables, self.skips, self.signs = [], [], [], [], []
        self.boat = None
        self.story = dict(title='', subtitle='', opening=[], ending=[])


LEVELS = []
CUR = None
OX = 0.0          # x offset of the place being laid out
ZONE = -1         # zone a backdrop belongs to (-1 = always visible)


def begin(*a, **k):
    global CUR
    CUR = Level(*a, **k)
    LEVELS.append(CUR)
    return CUR


def S(sprite, x, y, order, lit=True, px=0.0, py=0.0, col=None, group='Props', alpha=1.0, tint=(1, 1, 1), flip=False, oneway=False,
      zone=-1):
    it = LIB[sprite]
    CUR.spr.append(dict(sprite=sprite, x=x, y=y, order=order, lit=lit, emit=(sprite + '_emit') if it['e'] is not None else '',
                        px=px, py=py, col=col, group=group, alpha=alpha, tint=tint, flip=flip, oneway=oneway, zone=zone))


def Lp(x, y, color, intensity, inner, outer, falloff=0.6, flicker=0.0, group='Lights', glow=0.0):
    CUR.lights.append(dict(kind=1, x=x, y=y, color=color, intensity=intensity, inner=inner, outer=outer, falloff=falloff,
                           flicker=flicker, group=group, glow=glow))


def backdrop(sprite, cam_x, dx, sy, order, fx, fy, group='Backdrop', alpha=1.0, zone=-1):
    """Parallax sprite whose pivot sits dx units from the screen centre when the camera is at cam_x; sy = world y at rest."""
    S(sprite, (cam_x + dx) - cam_x * fx, sy - CUR.cam0[1] * fy, order, lit=False, px=fx, py=fy, group=group, alpha=alpha, zone=zone)


def scr_y(py_from_top):   # screen px from top (270 view) -> world y at rest
    return CUR.cam0[1] + (135 - py_from_top) / PPU


_PROFILE = {}


def _rdp(pts, eps):
    if len(pts) < 3:
        return pts
    (x0, y0), (x1, y1) = pts[0], pts[-1]
    dx, dy = x1 - x0, y1 - y0
    L = max((dx * dx + dy * dy) ** 0.5, 1e-6)
    best, bi = 0.0, 0
    for i in range(1, len(pts) - 1):
        d = abs(dy * (pts[i][0] - x0) - dx * (pts[i][1] - y0)) / L
        if d > best:
            best, bi = d, i
    if best <= eps:
        return [pts[0], pts[-1]]
    return _rdp(pts[:bi + 1], eps)[:-1] + _rdp(pts[bi:], eps)


def top_profile(name, eps=1.6):
    """Silhouette seen from above (local units, relative to the pivot): what rain and snow land on."""
    if name not in _PROFILE:
        it = LIB[name]
        al = it['a'][..., 3] > 0
        cols = np.where(al.any(axis=0))[0]
        x0, x1 = int(cols.min()), int(cols.max())
        top = np.argmax(al, axis=0)
        raw = []
        for x in range(x0, x1 + 1):
            raw.append((float(x), float(top[x]))); raw.append((float(x + 1), float(top[x])))
        pts = _rdp(raw, eps)
        pvx, pvy = it['pivot']
        loc = [((x - pvx) / PPU, (it['h'] - y - pvy) / PPU) for x, y in pts]
        _PROFILE[name] = [(loc[0][0], 0.0)] + loc + [(loc[-1][0], 0.0)]
    return _PROFILE[name]


def roof(name, x, y=0.0, lane=False):
    CUR.roofs.append(dict(lane=lane, pts=[(x + px_, y + py_) for px_, py_ in top_profile(name)]))


HOR = 150


def tiles(name, sy, order, fx, fy, cam_a, cam_b, zone=-1, group='Backdrop', lights=True, phase=0.0, width=20.0):
    """Tile a parallax layer so that it fills the screen for every camera position between cam_a and cam_b."""
    drift = (cam_b - cam_a) * (1.0 - fx)
    n = int(np.ceil((18.0 + drift + phase) / width))
    for i in range(n):
        backdrop('Backgrounds/' + name, cam_a, -9.0 - phase + width * i, scr_y(sy), order, fx, fy, group=group, zone=zone)
        if lights:
            backdrop('Backgrounds/' + name + '_lights', cam_a, -9.0 - phase + width * i, scr_y(sy), order + 1, fx, fy, group='NightGlow',
                     zone=zone)


def common_backdrops():
    c0 = CUR.cam0
    mid = (CUR.bounds[0] + CUR.bounds[1]) / 2.0
    sky_y = scr_y(HOR) + (gen_bg.HORIZON - 270) / PPU
    backdrop('Backgrounds/sky_night', c0[0], 0, sky_y, -100, 1.0, 1.0, group='SkyNight')
    backdrop('Backgrounds/sky_dusk', c0[0], 0, sky_y, -99, 1.0, 1.0, group='SkyDusk')
    backdrop('Backgrounds/sky_day', c0[0], 0, sky_y, -98, 1.0, 1.0, group='SkyDay')
    backdrop('Backgrounds/moon', c0[0], -4, scr_y(40), -97, 1.0, 1.0, group='Moon')
    backdrop('Backgrounds/sun', c0[0], 4, scr_y(40), -97, 1.0, 1.0, group='Sun')
    backdrop('Backgrounds/aurora_b', mid, 3, scr_y(52), -96, 0.985, 1.0, group='Aurora', alpha=0.7)
    backdrop('Backgrounds/aurora_a', mid, -1, scr_y(70), -95, 0.97, 1.0, group='Aurora')
    for ci, cx_, cy_ in [(0, -19.0, 30), (1, -9.5, 64), (2, -1.0, 22), (0, 6.5, 84), (1, 15.0, 40), (2, 21.0, 96), (0, -15.0, 104), (2, 10.0, 56)]:
        backdrop(f'Backgrounds/cloud_{ci}', c0[0], cx_, scr_y(cy_), -93, 0.96, 1.0, group='Clouds', alpha=0.9)
    # mountains and fjord are shared by the whole walk: they drift slowly, like something really far away
    backdrop('Backgrounds/mount_far', mid, 3.0, scr_y(HOR + 2), -90, 0.97, 0.97)
    backdrop('Backgrounds/mount_near', mid, -1.5, scr_y(HOR + 8), -88, 0.95, 0.95)
    for k in (-40.0, 0.0, 40.0):
        backdrop('Backgrounds/fjord', mid, k, scr_y(HOR), -85, 0.86, 0.94)
    backdrop('Backgrounds/icebergs_far', mid, 2.0, scr_y(HOR + 9), -84, 0.86, 0.94)
    tiles('fjord_debris', HOR + 3, -83, 0.86, 0.94, SAIL_FROM - 10.0, CUR.bounds[1] - 7.5, group='Pollution', lights=False)
    CUR.aurora = [dict(x=xx_, y=11.0, color=(0.35, 1.0, 0.75), intensity=0.38, inner=4.0, outer=17.0)
                  for xx_ in np.arange(CUR.bounds[0] + 8, CUR.bounds[1], 22.0)]


def ground(x0, x1):
    x = x0; i = 0
    while x < x1:
        S(f'Tiles/ground_chunk_{i % 3}', x, 0.0, 0, group='Ground')
        x += CHUNK_W; i += 1


def house(name, x):
    x += OX
    S(name, x, 0.0, -20, group='Houses')
    roof(name, x)
    for (dx, dy, area) in HOUSE_LIGHTS[name]:
        big = area > 60
        Lp(x + dx, dy, (1.0, 0.74, 0.42), 0.6 if big else 0.42, 0.15, 2.0 if big else 1.2, 0.7, 0.04, group='WindowLights',
           glow=1.0 if big else 0.6)


def lamp_at(x):
    x += OX
    S('Props/lamp', x, 0.0, -10, group='Lamps')
    Lp(x + LAMP_LIGHT[0], LAMP_LIGHT[1], (1.0, 0.78, 0.46), 1.35, 0.4, 5.2, 0.55, 0.06, group='LampLights', glow=1.6)


CRATE_COL = (0.75, 0.80, 0, 0.40)


def crate(x, y=0.0):
    S('Props/crate', x + OX, y, 2, col=CRATE_COL, group='Solid')


def plat(n, x, y):
    S(f'Tiles/plat_wood_{n}', x + OX, y, 2, col=(float(n), 0.25, 0, -0.125), group='Solid', oneway=True)


CONT_W = LIB['Props/container_blue']['w'] / PPU
CONT_TOP = (LIB['Props/container_blue']['h'] - 4) / PPU     # walking surface (under the snow cap)


def container(color, x):
    S('Props/container_' + color, x + OX, 0.0, 2, col=(CONT_W - 0.12, CONT_TOP, 0, CONT_TOP / 2), group='Solid')


def rock(kind, x):
    S('Props/rock_' + kind, x + OX, 0.0, 2, col=(2.1, 1.1, 0, 0.55) if kind == 'b' else (1.3, 0.72, 0, 0.36), group='Solid')


def decor(name, x, order=-12, y=0.0, flip=False, group='Decor'):
    S('Props/' + name, x + OX, y, order, group=group, flip=flip)


def bin_at(x):
    CUR.bins.append((x + OX, 0.0))
    roof('Props/bin', x + OX, lane=True)


def cleanable(sprite, x, y, order, seconds, label, low=False, mash=0, reveal='', rise=0.0, fx='', fxx=0.0, fxy=0.0):
    CUR.clean.append(dict(sprite=sprite, x=x + OX, y=y, order=order, seconds=seconds, label=label, low=low, mash=mash, reveal=reveal,
                          rise=rise, fx=fx, fxx=fxx, fxy=fxy))


def wc_at(x, seconds=3.2):
    S('Props/wc', x + OX, 0.0, -9, group='Decor')
    roof('Props/wc', x + OX, lane=True)
    cleanable('Props/wc_dirt', x, 0.0, -8, seconds, 'Pulisci il WC')


def stain_at(i, x, y, seconds=2.4):
    cleanable(f'Props/stain_{i}', x, y, -18, seconds, 'Pulisci il muro')


def oil_at(x, seconds=2.0):
    cleanable('Props/oil', x, 0.0, 3, seconds, 'Asciuga la chiazza di olio', low=True)


def tank_at(x):
    """Leaking fuel tank: the valve is closed by holding E, the drip stops."""
    S('Props/tank', x + OX, 0.0, -9, group='Decor')
    roof('Props/tank', x + OX, lane=True)
    cleanable('Props/tank_leak', x, 0.0, -8, 2.6, 'Chiudi la valvola che perde', fx='drip', fxx=TANK_VALVE[0], fxy=TANK_VALVE[1])


def fire_at(x):
    """Burning rubbish heap: snow is shovelled on it by holding E, the smoke stops."""
    cleanable('Props/heap_fire', x, 0.0, -7, 3.0, 'Spegni il rogo con la neve', low=True, reveal='Props/heap_ash', fx='smoke', fxy=0.9)


def net_at(x):
    """Ghost net: hauled in with repeated presses."""
    cleanable('Props/ghost_net', x, 0.0, 4, 0.0, 'Tira su la rete fantasma (premi più volte)', low=True, mash=8, rise=0.5)


def tailings_at(x):
    """Mine spoil heap reclaimed into tundra."""
    cleanable('Props/tailings', x, 0.0, -6, 3.6, 'Bonifica gli scarti di miniera', low=True, reveal='Props/tundra')


def barrel_at(x):
    CUR.pushables.append((x + OX, 0.0))


def skip_at(x):
    CUR.skips.append((x + OX, 0.0))


def sign_at(x, text, source):
    CUR.signs.append(dict(x=x + OX, y=0.0, text=text, source=source))


def npc(style, x, x0, x1, lines):
    CUR.npcs.append(dict(style=style, x=x + OX, y=0.0, x0=x0 + OX, x1=x1 + OX, lines=lines))


def trash(items):
    CUR.trash += [(k, x + OX, y) for k, x, y in items]


def zone(name, title, subtitle, done, x0, x1):
    CUR.zones.append(dict(name=name, title=title, subtitle=subtitle, done=done, x0=x0, x1=x1))


def headland_at(x):
    S('Props/headland', x, 0.0, -25, group='Headlands')


SAIL_FROM = -52.0             # where the boat is when the opening cutscene begins (open sea, far left of the harbour)
PORTO, CITTA, COSTA = 0.0, 60.0, 126.0
END = 184.0
B1, B2 = 59.5, 125.5          # where one place hands over to the next (hidden behind a headland)

W = begin('nuuk', 'Nuuk', 'Nuuk è di nuovo pulita.\nQujanaq! (grazie)', bounds=(0.0, END), walls=(5.3, END), player=(6.5, 0.25),
          hour=7.5, weather=2)
BOAT_X = 3.3
W.dog = (5.6, 0.25)
zone('Il porto', 'Capitolo 1  ·  Il porto', "L'arrivo a Nuuk: tutto è grigio e sporco.", 'Il porto è pulito!', -100.0, B1)
zone('La città', 'Capitolo 2  ·  La città', 'Le strade di Nuuk aspettano una mano.', 'La città respira di nuovo!', B1, B2)
zone('La costa', 'Capitolo 3  ·  La costa', 'Tra gli iceberg il mare porta a riva di tutto.', 'La costa è tornata limpida!', B2, 1000.0)
common_backdrops()
tiles('harbor_far', 214, -80, 0.72, 0.9, 7.5, B1 + 1, zone=0)
tiles('town_far', 248, -80, 0.72, 0.9, B1 - 1, B2 + 1, zone=1, phase=3.0)
tiles('town_mid', 254, -70, 0.46, 0.8, B1 - 1, B2 + 1, zone=1)
tiles('coast_mid', 256, -70, 0.46, 0.8, B2 - 1, END - 6.5, zone=2)
backdrop('Backgrounds/icebergs_near', (B2 + END) / 2.0, 1.0, scr_y(HOR + 42), -82, 0.80, 0.92, zone=2)
headland_at(B1)
headland_at(B2)

# ground: open sea under the boat, the wooden quay, then land all the way to the end of the coast
for xw in np.arange(1.0, SAIL_FROM - 40.0, -8.0):
    S('Tiles/water_chunk', float(xw), 0.0, 0, group='Ground')
    S('Tiles/water_front', float(xw), -0.75, 3, lit=False, group='Water')
# what the fisherman sees on the way in: rubbish and oil drifting on the water (it fades as the world gets cleaner)
for k, xw in (('bottle', -44.0), ('bag', -40.5), ('can', -36.2), ('drum', -31.0), ('net', -27.4), ('bottle', -23.6), ('tire', -19.8),
              ('bag', -15.5), ('can', -12.0), ('drum', -8.4), ('bottle', -4.6), ('net', -1.2), ('can', 1.8)):
    S('Trash/' + k, xw, -0.98, 2, group='SeaTrash')
for xw in (-38.0, -25.0, -10.5, 0.4):
    S('Props/oil', xw, -0.80, 2, group='SeaTrash')
W.roofs.append(dict(lane=True, pts=[(SAIL_FROM - 45.0, -0.86), (9.0, -0.86)]))       # rain and snow land on the sea too
for i, xw in enumerate((9.0, 17.0, 25.0)):
    S(f'Tiles/pier_chunk_{i % 2}', xw, 0.0, 0, group='Ground')
ground(33.0, END + 24.0)
W.ground = [(9.0, END + 26.0, 0.0)]
W.boat = dict(sprite='Props/boat', x=BOAT_X, y=0.25, from_x=SAIL_FROM, col=(5.6, 0.3, 3.0, -0.15),
              roof=[(0.2, 0.0), (0.6, 0.0), (0.6, 34 / PPU), (2.06, 34 / PPU), (2.06, 0.0), (5.4, 0.0)],
              player_dx=W.player[0] - BOAT_X, dog_dx=W.dog[0] - BOAT_X, seconds=31.0)
W.story = dict(
    title='SILA', subtitle='Nuuk  ·  Groenlandia',
    opening=[
        "Malik ha pescato in questi fiordi per tutta la vita.",
        "Poi è andato a sud, con il suo cane Nanoq. Sono passati anni.",
        "Oggi torna a casa: Nuuk.",
        "Ma l'acqua non è più quella che ricordava.",
        "In groenlandese «sila» è il tempo, l'aria, il mondo intero. Ed è anche il giudizio.",
        "Quando la gente perde il giudizio, il tempo si guasta.",
        "Malik non sa aggiustare il mondo. Ma sa da dove cominciare.",
    ],
    ending=[
        "L'ultimo sacco è nel cassonetto. L'ultima macchia è sparita.",
        "Il porto, le strade, la costa: Nuuk è di nuovo pulita.",
        "Malik non ha aggiustato il mondo. Ha cominciato da casa sua.",
        "E quando la gente ritrova il giudizio, anche il tempo torna buono.",
        "Sila è serena. Qujanaq, Malik. Qujanaq, Nanoq.",
    ])

# ======================================================================= 1. the harbour
OX = PORTO
house('Props/house_yellow', 39.4)
house('Props/house_red', 52.6)
for lx_ in (16.4, 35.4, 46.6, 57.0):
    lamp_at(lx_)
for bx_ in (11.7, 20.3):
    decor('bollard', bx_, order=-12)
for fx_ in (44.6, 45.6, 55.4, 56.4):
    decor('fence', fx_, order=-15)
decor('barrel_blue', 11.0); decor('barrel_red', 36.6); decor('rack', 48.4, order=-14)
decor('snowpile_a', 37.2, y=-0.06, order=-11); decor('snowpile_b', 50.2, y=-0.06, order=-11)
crate(13.0); crate(13.78); crate(13.4, 0.78)
container('blue', 23.6)
plat(3, 27.6, 2.45)
container('red', 42.9)
crate(46.0)
rock('a', 55.0)
decor('snowpile_b', 28.2, y=-0.12, order=14, group='Foreground'); decor('snowpile_a', 49.0, y=-0.12, order=14, group='Foreground')
bin_at(18.4); bin_at(37.4); bin_at(53.6)
wc_at(29.6)
oil_at(21.3); oil_at(35.2)
stain_at(1, 38.3, 0.55); stain_at(0, 52.0, 0.3)
net_at(9.9)
tank_at(32.6)
sign_at(15.9, "Uno studio del 2019 sui rifiuti raccolti sulle spiagge della Groenlandia occidentale ha scoperto che sono quasi tutti "
              "di origine locale: tra quasi mille pezzi di plastica di provenienza riconoscibile, appena 4 arrivavano da fuori.", 'Università di Wageningen, 2019')
sign_at(30.9, "Nuuk, agosto 2025: al deposito di carburanti vicino al porto sono fuoriusciti circa 7.000 litri di carburante per aerei. "
              "La vasca di contenimento li ha trattenuti e quasi tutto è stato ripompato.", 'Sermitsiaq, 2025')
trash([('can', 11.0, 0), ('bottle', 12.2, 0), ('can', 13.4, 1.58), ('bag', 15.0, 0), ('drum', 17.2, 0), ('tire', 19.6, 0),
       ('can', 22.8, CONT_TOP), ('bottle', 24.4, CONT_TOP), ('net', 26.4, 0), ('bag', 27.6, 2.45), ('bottle', 31.4, 0),
       ('can', 34.2, 0), ('tire', 36.2, 0), ('bag', 40.4, 0), ('net', 42.4, CONT_TOP), ('can', 43.6, CONT_TOP),
       ('bottle', 45.0, 0), ('drum', 48.0, 0), ('bag', 50.8, 0), ('can', 55.0, 0.72), ('bottle', 56.6, 0)])
npc('npc_worker', 27.4, 25.9, 31.4, ["Benvenuto a Nuuk... o in quel che ne resta sotto i rifiuti.",
                                      "Ehi, il molo comincia a respirare. Continua così!",
                                      "Guarda che porto! Qujanaq, pescatore."])
npc('npc_red', 49.0, 46.9, 51.6, ["Con tutta questa sporcizia non esce più nessuno di casa.",
                                   "Si rivede persino il colore delle case!",
                                   "Oggi porto i bambini a vedere le barche."])

# ======================================================================= 2. the town
OX = CITTA
for hxw, nme in [(6.2, 'Props/house_red'), (16.6, 'Props/house_yellow'), (28.4, 'Props/house_blue'), (40.5, 'Props/house_green'),
                 (51.0, 'Props/house_teal'), (61.0, 'Props/house_red')]:
    house(nme, hxw)
for lxw in (2.6, 11.6, 21.9, 34.6, 46.2, 56.4):
    lamp_at(lxw)
for fx_ in (9.6, 10.6, 20.4, 21.4, 22.4, 36.6, 37.6, 44.0, 58.2, 59.2):
    decor('fence', fx_, order=-15)
decor('rack', 13.6, order=-14); decor('rack', 47.6, order=-14)
decor('sled', 45.5, order=-13); decor('sled', 54.0, order=-13, flip=True)
decor('barrel_blue', 1.2)
for sx_, nm in ((3.4, 'a'), (15.0, 'b'), (49.6, 'a'), (62.6, 'b')):
    decor(f'snowpile_{nm}', sx_, y=-0.06, order=-11)
crate(8.6)
crate(18.0); crate(18.78); crate(18.4, 0.78)
plat(4, 13.0, 1.55)
rock('b', 24.3)
plat(5, 33.0, 1.9)
plat(3, 38.4, 3.3)
rock('a', 43.2)
crate(50.2)
plat(4, 54.0, 1.6)
plat(3, 58.6, 2.9)
for sx_, nm in ((6.4, 'b'), (45.4, 'a'), (57.0, 'b')):
    decor(f'snowpile_{nm}', sx_, y=-0.12, order=14, group='Foreground')
bin_at(10.6); bin_at(26.2); bin_at(41.6); bin_at(60.2)
wc_at(37.2)
stain_at(0, 5.3, 0.3); stain_at(1, 17.6, 0.6); stain_at(2, 28.2, 0.35); stain_at(1, 40.0, 0.6); stain_at(0, 51.6, 0.3)
oil_at(15.9); oil_at(47.4)
fire_at(20.9)
skip_at(33.2); barrel_at(30.4); barrel_at(40.2)
sign_at(31.3, "A Ikateq, sulla costa est, la base aerea americana Bluie East Two fu abbandonata nel 1947 con migliaia di fusti di "
              "carburante (c'è chi ne stima 100.000). La gente del posto li chiama «fiori americani». La bonifica è cominciata nel 2019.",
        'National Geographic · ArcticToday')
sign_at(48.6, "Nel 2021 la Groenlandia ha smesso di concedere nuove licenze per cercare petrolio e gas e, a novembre, il parlamento "
              "ha vietato l'estrazione di uranio, bloccando il grande progetto minerario di Kuannersuit (terre rare e uranio).", 'Governo della Groenlandia · Reuters, 2021')
trash([('bottle', 2.0, 0), ('bag', 5.4, 0), ('can', 7.3, 0), ('can', 8.6, 0.80), ('bottle', 12.3, 0),
       ('can', 12.0, 1.55), ('bag', 14.2, 1.55), ('tire', 14.6, 0), ('bottle', 18.4, 1.58), ('can', 22.6, 0),
       ('net', 24.3, 1.10), ('drum', 27.4, 0), ('can', 31.6, 1.9), ('bag', 34.4, 1.9), ('bottle', 35.8, 0),
       ('tire', 38.6, 0), ('can', 38.4, 3.3), ('can', 43.2, 0.72), ('net', 45.2, 0), ('bottle', 49.4, 0),
       ('drum', 52.0, 0), ('net', 53.2, 1.6), ('can', 55.4, 1.6), ('bag', 57.2, 0), ('bottle', 58.6, 2.9),
       ('tire', 62.4, 0), ('can', 63.4, 0)])
npc('npc_red', 10.4, 9.4, 12.6, ["Una volta qui si sentiva solo il profumo del mare.",
                                  "La strada torna a brillare, lo vedi anche tu?",
                                  "Che bella la nostra Nuuk! Grazie, davvero."])
npc('npc_teal', 28.0, 26.6, 29.6, ["Quei fusti arrugginiti sono lì da una vita. Il cassone è laggiù.",
                                    "Ti do una mano con gli occhi: lì ce n'è ancora!",
                                    "Stasera si vedrà l'aurora, me lo sento."])
npc('npc_worker', 55.0, 52.5, 61.5, ["I cassonetti ci sono, ma nessuno li usa.",
                                      "Bravo: ogni sacco in meno è un giorno migliore.",
                                      "Pulita così non la vedevo da anni."])

# ======================================================================= 3. the coast
OX = COSTA
house('Props/house_teal', 12.4)
house('Props/house_green', 45.0)
for lxw in (8.2, 49.4):
    lamp_at(lxw)
for fx_ in (16.0, 17.0, 18.0, 40.2, 41.2):
    decor('fence', fx_, order=-15)
decor('rack', 6.0, order=-14); decor('rack', 20.6, order=-14); decor('rack', 37.0, order=-14)
decor('sled', 52.4, order=-13, flip=True)
decor('barrel_blue', 48.0)
for sx_, nm in ((15.0, 'b'), (24.6, 'a'), (43.0, 'a'), (55.6, 'b')):
    decor(f'snowpile_{nm}', sx_, y=-0.06, order=-11)
rock('a', 9.0)
rock('b', 23.0)
plat(4, 27.4, 2.3)
rock('b', 31.6)
plat(3, 35.2, 2.5)
crate(38.6); crate(39.38); crate(39.0, 0.78)
rock('a', 50.6)
plat(4, 54.0, 1.7)
for sx_, nm in ((5.0, 'b'), (41.6, 'a')):
    decor(f'snowpile_{nm}', sx_, y=-0.12, order=14, group='Foreground')
bin_at(7.2); bin_at(29.6); bin_at(47.0)
wc_at(42.4)
oil_at(21.0); oil_at(33.6); oil_at(52.2); oil_at(4.6)
stain_at(2, 11.6, 0.35); stain_at(1, 44.6, 0.6)
net_at(2.6); net_at(36.4)
tailings_at(27.0)
skip_at(17.4); barrel_at(14.4); barrel_at(20.2)
sign_at(25.0, "A Maarmorilik la miniera di piombo e zinco «Angelo Nero» (1973-1990) scaricò i suoi scarti nel fiordo: piombo e zinco "
              "finirono nell'acqua, nei sedimenti, nelle alghe, nelle cozze e nei pesci. Il fiordo è tuttora sotto controllo.",
        'Università di Aarhus (DCE)')
sign_at(34.6, "Kangaatsiaq, 2025: due sversamenti di idrocarburi hanno disperso in tutto circa 27.000 litri, secondo le stime.", 'KNR, 2025')
sign_at(53.4, "Camp Century, base americana scavata nel ghiaccio nel 1959, fu abbandonata con circa 200.000 litri di gasolio, PCB e "
              "rifiuti debolmente radioattivi. Uno studio del 2016 avverte: verso fine secolo il disgelo potrebbe riportarli alla luce.",
        'Geophysical Research Letters, 2016 · NASA')
trash([('drum', 5.6, 0), ('tire', 9.0, 0.72), ('net', 10.8, 0), ('bottle', 13.2, 0), ('bag', 16.0, 0),
       ('drum', 19.0, 0), ('net', 23.0, 1.10), ('tire', 25.2, 0), ('can', 26.4, 2.3), ('bag', 28.4, 2.3), ('bottle', 31.6, 1.10),
       ('net', 34.4, 2.5), ('can', 37.6, 0), ('bottle', 39.0, 1.58), ('drum', 40.8, 0), ('tire', 44.0, 0), ('net', 48.8, 0),
       ('bag', 50.6, 0.72), ('can', 53.2, 1.7), ('bottle', 55.0, 1.7), ('tire', 56.6, 0)])
npc('npc_teal', 16.0, 14.8, 16.2, ["Le reti abbandonate soffocano la riva. Fa male guardarla.",
                                    "Le foche si sono riaffacciate stamattina!",
                                    "Il mare ringrazia. E anche noi."])
npc('npc_red', 42.0, 40.3, 46.0, ["Quell'olio viene dai vecchi bidoni. Nessuno li ha mai tolti.",
                                   "L'acqua è già più chiara, guarda gli iceberg!",
                                   "Sila è tornata serena: il tempo, il cielo, tutto."])
OX = 0.0
GLOBAL_LIGHT = dict(color=(0.50, 0.60, 1.0), intensity=0.62)


def zone_of(x):
    for i, z in enumerate(W.zones):
        if z['x0'] <= x < z['x1']:
            return i
    return 0


# ------------------------------------------------------------------ preview renderer (approximates URP 2D lighting)
TOD = {
    'night': dict(glob=(0.50, 0.60, 1.0), gi=0.62, tint=(0.36, 0.45, 0.80), dusk=0.0, day=0.0, night=1.0),
    'dusk': dict(glob=(1.0, 0.74, 0.62), gi=0.85, tint=(1.0, 0.72, 0.64), dusk=1.0, day=0.12, night=0.4),
    'day': dict(glob=(1.0, 0.98, 0.95), gi=0.96, tint=(1.0, 1.0, 1.0), dusk=0.0, day=1.0, night=0.0),
}


def render(lv, cam=None, player=None, view=(480, 270), bloom=True, tod='day', dog=None, dirty=1.0, boat_x=None):
    """dirty: 1 = level as found (rubbish, stains, grey mood), 0 = cleaned up."""
    T = TOD[tod]
    cam = cam or lv.cam0
    VW, VH = view
    col = np.zeros((VH, VW, 3), float)
    yy, xx = np.mgrid[0:VH, 0:VW]
    zc = zone_of(cam[0])
    draws = [(s['order'], s) for s in lv.spr if s.get('zone', -1) < 0 or s['zone'] == zc]

    def extra(sprite, x, y, order, lit=True, flip=False, alpha=1.0):
        draws.append((order, dict(sprite=sprite, x=x, y=y, order=order, lit=lit, emit='', px=0, py=0, alpha=alpha, tint=(1, 1, 1),
                                  flip=flip, group='Extra')))
    if dirty > 0.01:
        for k, tx, ty in lv.trash:
            extra('Trash/' + k, tx, ty, 6)
        for c in lv.clean:
            extra(c['sprite'], c['x'], c['y'], c['order'], alpha=dirty)
        for bx, by in lv.pushables:
            extra('Props/barrel_rust', bx, by, 3)
    else:
        for c in lv.clean:
            if c['reveal']:
                extra(c['reveal'], c['x'], c['y'], c['order'])
    for sx_, sy_ in lv.skips:
        extra('Props/skip', sx_, sy_, 4)
    for sg in lv.signs:
        extra('Props/sign', sg['x'], sg['y'], -8)
    for bx, by in lv.bins:
        extra('Props/bin', bx, by, 3)
    for n_ in lv.npcs:
        extra(f"Npc/{n_['style']}_idle_0", n_['x'], n_['y'] - 2 / PPU, 8)
        extra('FX/blob_shadow', n_['x'], n_['y'], 5, lit=False)
    if lv.boat:
        extra(lv.boat['sprite'], lv.boat['x'] if boat_x is None else boat_x, lv.boat['y'], 1)
    if player is not None:
        extra(player[0], player[1], player[2] - 2 / PPU, 10, flip=player[3] if len(player) > 3 else False)
        extra('FX/blob_shadow', player[1], player[4] if len(player) > 4 else player[2], 5, lit=False)
    if dog is not None:
        extra(dog[0], dog[1], dog[2] - 1 / PPU, 9)
        extra('FX/blob_shadow_small', dog[1], dog[2], 5, lit=False)
    draws.sort(key=lambda t: t[0])
    lights = list(lv.lights)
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
        for L_ in lights + [dict(kind=1, x=a_['x'], y=a_['y'], color=a_['color'], intensity=a_['intensity'], inner=a_['inner'],
                                 outer=a_['outer'], falloff=0.9) for a_ in lv.aurora]:
            dx = L_['x'] - WX; dy = L_['y'] - WY
            d = np.sqrt(dx * dx + dy * dy)
            if d.min() > L_['outer']:
                continue
            t = np.clip((L_['outer'] - d) / max(L_['outer'] - L_['inner'], 1e-3), 0, 1)
            att = t ** (1.0 + 2.2 * L_['falloff'])
            if normal is not None:
                dz = 3.0
                ln = np.sqrt(dx * dx + dy * dy + dz * dz)
                ndl = np.clip((n[..., 0] * dx + n[..., 1] * dy + n[..., 2] * dz) / ln, 0, 1)
                att = att * ndl * 1.25
            acc += att[..., None] * np.array(L_['color']) * L_['intensity'] * night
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
            elif g == 'Sun': alpha *= max(T['day'], T['dusk'] * 0.8) * (1 - dirty)
            elif g == 'Pollution': tint = T['tint']; alpha *= dirty
            elif g in ('Backdrop', 'Clouds', 'Water'): tint = T['tint']
            if alpha <= 0.01:
                continue
            put(a * np.array(list(tint) + [1.0]), sx0, sy0, alpha=alpha)
    if night > 0.01:
        g = LIB['FX/glow']['a']
        for L_ in lv.lights:
            if L_.get('glow', 0) > 0:
                size = 96 if L_['glow'] >= 1.5 else 48
                gi = np.array(Image.fromarray(g).resize((size, size), Image.NEAREST)).astype(float)
                gi[..., :3] = np.array(L_['color']) * 255
                sx0 = int(round((L_['x'] - cam[0]) * PPU + VW / 2 - size / 2)); sy0 = int(round(VH / 2 - (L_['y'] - cam[1]) * PPU - size / 2))
                put(gi, sx0, sy0, alpha=0.28 * night, add=True)
    out = col
    if dirty > 0.01:      # the mood of a dirty level: washed-out colours under a grey veil (WorldMood in the game)
        grey = out.mean(axis=2, keepdims=True)
        out = grey + (out - grey) * (1 - 0.68 * dirty)
        out = out * (1 - 0.14 * dirty)
        sm = LIB['Backgrounds/smog']['a'].astype(float) / 255.0
        a = sm[..., 3:4] * 0.36 * dirty
        out = out * (1 - a) + sm[..., :3] * a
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


def q(s):
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', '\\n') + '"'


def v2(p):
    return 'new Vector2(%s, %s)' % (f(p[0]), f(p[1]))


def emit_cs(path):
    L = []
    A = L.append
    A('// <auto-generated>')
    A('// Generato da Tools/ArtGenerator/build_assets.py: non modificare a mano.')
    A('// Descrive gli sprite e, per ogni livello, disposizione, luci, rifiuti, cose da pulire e abitanti usati da SceneBuilder.')
    A('// </auto-generated>')
    A('using UnityEngine;')
    A('')
    A('public static class LevelData')
    A('{')
    A('    public const int PixelsPerUnit = %d;' % int(PPU))
    A('    public const int ReferenceWidth = 480;')
    A('    public const int ReferenceHeight = 270;')
    A('    public static readonly Color GlobalLightColor = new Color(%s, %s, %s, 1f);' % tuple(f(c) for c in GLOBAL_LIGHT['color']))
    A('    public const float GlobalLightIntensity = %s;' % f(GLOBAL_LIGHT['intensity']))
    A('''
    public struct Art
    {
        public string path; public float pivotX, pivotY; public bool normal, emit;
        public Art(string path, float pivotX, float pivotY, bool normal, bool emit)
        { this.path = path; this.pivotX = pivotX; this.pivotY = pivotY; this.normal = normal; this.emit = emit; }
    }

    public struct Item
    {
        public string sprite, group; public float x, y; public int order; public bool lit, flip, oneWay;
        public float parallaxX, parallaxY, alpha, colW, colH, colX, colY;
        public int zone;                    // -1 = sempre visibile, altrimenti lo sfondo di quel luogo
        public Item(string sprite, string group, float x, float y, int order, bool lit, bool flip, float parallaxX, float parallaxY,
            float alpha, float colW, float colH, float colX, float colY, bool oneWay, int zone)
        {
            this.sprite = sprite; this.group = group; this.x = x; this.y = y; this.order = order; this.lit = lit; this.flip = flip;
            this.parallaxX = parallaxX; this.parallaxY = parallaxY; this.alpha = alpha;
            this.colW = colW; this.colH = colH; this.colX = colX; this.colY = colY; this.oneWay = oneWay; this.zone = zone;
        }
    }

    public struct Trash
    {
        public string sprite; public float x, y;
        public Trash(string sprite, float x, float y) { this.sprite = sprite; this.x = x; this.y = y; }
    }

    /// <summary>
    /// Qualcosa da ripulire o sistemare con E. mash > 0: va premuto piu' volte (tirare una rete); altrimenti si tiene premuto.
    /// reveal: sprite che compare a lavoro finito; rise: di quanto sale lo sporco mentre si lavora;
    /// fx: "drip" (gocce che smettono) o "smoke" (fumo che smette), nel punto fxX, fxY.
    /// </summary>
    public struct Cleanable
    {
        public string sprite, label, reveal, fx; public float x, y, seconds, rise, fxX, fxY; public int order, mash; public bool low;
        public Cleanable(string sprite, float x, float y, int order, float seconds, string label, bool low, int mash, string reveal,
            float rise, string fx, float fxX, float fxY)
        {
            this.sprite = sprite; this.x = x; this.y = y; this.order = order; this.seconds = seconds; this.label = label; this.low = low;
            this.mash = mash; this.reveal = reveal; this.rise = rise; this.fx = fx; this.fxX = fxX; this.fxY = fxY;
        }
    }

    /// <summary>Cartello con un fatto reale sull'inquinamento in Groenlandia e la sua fonte.</summary>
    public struct Sign
    {
        public float x, y; public string text, source;
        public Sign(float x, float y, string text, string source) { this.x = x; this.y = y; this.text = text; this.source = source; }
    }

    /// <summary>Uno dei luoghi attraversati camminando: da fromX a toX.</summary>
    public struct Zone
    {
        public string name, title, subtitle, doneText; public float fromX, toX;
        public Zone(string name, string title, string subtitle, string doneText, float fromX, float toX)
        { this.name = name; this.title = title; this.subtitle = subtitle; this.doneText = doneText; this.fromX = fromX; this.toX = toX; }
    }

    /// <summary>Abitante che passeggia tra minX e maxX; le tre frasi dipendono da quanto e' pulito il livello.</summary>
    public struct Npc
    {
        public string style; public float x, y, minX, maxX; public string[] lines;
        public Npc(string style, float x, float y, float minX, float maxX, string[] lines)
        { this.style = style; this.x = x; this.y = y; this.minX = minX; this.maxX = maxX; this.lines = lines; }
    }

    /// <summary>Profilo su cui si fermano pioggia e neve. lane = oggetto sul piano del giocatore (ferma anche la pioggia davanti).</summary>
    public struct Roof
    {
        public bool lane; public Vector2[] points;
        public Roof(bool lane, Vector2[] points) { this.lane = lane; this.points = points; }
    }

    public struct PointLight
    {
        public string group; public float x, y, r, g, b, intensity, inner, outer, falloff, flicker, glow;
        public PointLight(string group, float x, float y, float r, float g, float b, float intensity, float inner, float outer,
            float falloff, float flicker, float glow)
        {
            this.group = group; this.x = x; this.y = y; this.r = r; this.g = g; this.b = b; this.intensity = intensity;
            this.inner = inner; this.outer = outer; this.falloff = falloff; this.flicker = flicker; this.glow = glow;
        }
    }

    /// <summary>La barca con cui il pescatore arriva (solo nel primo livello).</summary>
    public class Boat
    {
        public string sprite; public float x, y, fromX, seconds, playerOffsetX, dogOffsetX;
        public float colW, colH, colX, colY; public Vector2[] roof;
    }

    public class Level
    {
        public string key, scene, doneText;
        public string storyTitle, storySubtitle;
        public string[] openingLines, endingLines;      // frasi della cutscene iniziale e del finale
        public Vector2 cameraStart, playerStart, dogStart;
        public float minX, maxX, wallLeft, wallRight, startHour;
        public int startWeather;            // 0 sereno, 1 neve, 2 pioggia
        public Rect[] ground;
        public Boat boat;
        public Zone[] zones;
        public Item[] items; public Trash[] trash; public Vector2[] bins; public Cleanable[] cleanables; public Npc[] npcs;
        public Vector2[] pushables; public Vector2[] skips; public Sign[] signs;
        public Roof[] roofs; public PointLight[] lights;
    }
''')
    A('    /// <summary>Tutti gli sprite in Assets/Art (percorso senza estensione, pivot normalizzato).</summary>')
    A('    public static readonly Art[] Sprites =')
    A('    {')
    for name in sorted(LIB.keys()):
        it = LIB[name]
        A('        new Art("%s", %s, %s, %s, %s),' % (name, f(it['pivot'][0] / it['w']), f(it['pivot'][1] / it['h']), b_(it['n'] is not None), b_(it['e'] is not None)))
    A('    };')
    A('')
    A('    /// <summary>I livelli, nell\'ordine in cui si giocano.</summary>')
    A('    public static readonly Level[] Levels = { %s };' % ', '.join('Build%d()' % i for i in range(len(LEVELS))))
    for i, lv in enumerate(LEVELS):
        A('')
        A('    static Level Build%d()' % i)
        A('    {')
        A('        Level l = new Level();')
        A('        l.key = %s; l.scene = %s;' % (q(lv.key), q(lv.scene)))
        A('        l.doneText = %s;' % q(lv.done))
        A('        l.storyTitle = %s; l.storySubtitle = %s;' % (q(lv.story['title']), q(lv.story['subtitle'])))
        for nm, key in (('openingLines', 'opening'), ('endingLines', 'ending')):
            A('        l.%s = new string[]' % nm)
            A('        {')
            for ln in lv.story[key]:
                A('            %s,' % q(ln))
            A('        };')
        A('        l.zones = new Zone[]')
        A('        {')
        for z in lv.zones:
            A('            new Zone(%s, %s, %s, %s, %s, %s),' % (q(z['name']), q(z['title']), q(z['subtitle']), q(z['done']), f(z['x0']), f(z['x1'])))
        A('        };')
        A('        l.cameraStart = %s; l.playerStart = %s; l.dogStart = %s;' % (v2(lv.cam0), v2(lv.player), v2(lv.dog)))
        A('        l.minX = %s; l.maxX = %s; l.wallLeft = %s; l.wallRight = %s; l.startHour = %s; l.startWeather = %d;' % (
            f(lv.bounds[0]), f(lv.bounds[1]), f(lv.walls[0]), f(lv.walls[1]), f(lv.hour), lv.weather))
        A('        l.ground = new Rect[] { %s };' % ', '.join('new Rect(%s, %s, %s, 6f)' % (f(x0), f(top - 6), f(x1 - x0)) for x0, x1, top in lv.ground))
        if lv.boat:
            bt = lv.boat
            A('        l.boat = new Boat();')
            A('        l.boat.sprite = %s; l.boat.x = %s; l.boat.y = %s; l.boat.fromX = %s; l.boat.seconds = %s;' % (
                q(bt['sprite']), f(bt['x']), f(bt['y']), f(bt['from_x']), f(bt['seconds'])))
            A('        l.boat.playerOffsetX = %s; l.boat.dogOffsetX = %s;' % (f(bt['player_dx']), f(bt['dog_dx'])))
            A('        l.boat.colW = %s; l.boat.colH = %s; l.boat.colX = %s; l.boat.colY = %s;' % tuple(f(c) for c in bt['col']))
            A('        l.boat.roof = new Vector2[] { %s };' % ', '.join(v2(p) for p in bt['roof']))
        A('        l.items = new Item[]')
        A('        {')
        for s in lv.spr:
            x = s['x'] + lv.cam0[0] * s['px']; y = s['y'] + lv.cam0[1] * s['py']
            col = s['col'] or (0, 0, 0, 0)
            A('            new Item("%s", "%s", %s, %s, %d, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %d),' % (
                s['sprite'], s['group'], f(x), f(y), s['order'], b_(s['lit']), b_(s['flip']), f(s['px']), f(s['py']), f(s['alpha']),
                f(col[0]), f(col[1]), f(col[2]), f(col[3]), b_(s.get('oneway')), s.get('zone', -1)))
        A('        };')
        A('        l.trash = new Trash[]')
        A('        {')
        for k, tx, ty in lv.trash:
            A('            new Trash("Trash/%s", %s, %s),' % (k, f(tx), f(ty)))
        A('        };')
        A('        l.bins = new Vector2[] { %s };' % ', '.join(v2(p) for p in lv.bins))
        A('        l.cleanables = new Cleanable[]')
        A('        {')
        for c in lv.clean:
            A('            new Cleanable("%s", %s, %s, %d, %s, %s, %s, %d, %s, %s, %s, %s, %s),' % (
                c['sprite'], f(c['x']), f(c['y']), c['order'], f(c['seconds']), q(c['label']), b_(c['low']), c['mash'], q(c['reveal']),
                f(c['rise']), q(c['fx']), f(c['fxx']), f(c['fxy'])))
        A('        };')
        A('        l.pushables = new Vector2[] { %s };' % ', '.join(v2(p) for p in lv.pushables))
        A('        l.skips = new Vector2[] { %s };' % ', '.join(v2(p) for p in lv.skips))
        A('        l.signs = new Sign[]')
        A('        {')
        for sg in lv.signs:
            A('            new Sign(%s, %s, %s, %s),' % (f(sg['x']), f(sg['y']), q(sg['text']), q(sg['source'])))
        A('        };')
        A('        l.npcs = new Npc[]')
        A('        {')
        for n_ in lv.npcs:
            A('            new Npc("%s", %s, %s, %s, %s, new string[]' % (n_['style'], f(n_['x']), f(n_['y']), f(n_['x0']), f(n_['x1'])))
            A('            {')
            for ln in n_['lines']:
                A('                %s,' % q(ln))
            A('            }),')
        A('        };')
        A('        l.roofs = new Roof[]')
        A('        {')
        for r in lv.roofs:
            A('            new Roof(%s, new Vector2[] { %s }),' % (b_(r['lane']), ', '.join(v2(p) for p in r['pts'])))
        A('        };')
        A('        l.lights = new PointLight[]')
        A('        {')
        for l_ in lv.lights:
            A('            new PointLight("%s", %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s),' % (
                l_['group'], f(l_['x']), f(l_['y']), f(l_['color'][0]), f(l_['color'][1]), f(l_['color'][2]), f(l_['intensity']),
                f(l_['inner']), f(l_['outer']), f(l_['falloff']), f(l_['flicker']), f(l_['glow'])))
        for a in lv.aurora:
            A('            new PointLight("AuroraLights", %s, %s, %s, %s, %s, %s, %s, %s, 0.9f, 0.35f, 0f),' % (
                f(a['x']), f(a['y']), f(a['color'][0]), f(a['color'][1]), f(a['color'][2]), f(a['intensity']), f(a['inner']), f(a['outer'])))
        A('        };')
        A('        return l;')
        A('    }')
    A('}')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', newline='\n', encoding='utf-8') as fh:
        fh.write('\n'.join(L) + '\n')


emit_cs(os.path.join(ROOT, 'Assets', 'Editor', 'LevelData.cs'))


if __name__ == '__main__':
    shots = [
        ('A_porto_sporco', (22.0, 2.9), ('Player/idle_0', 20.4, 0.0), ('Dog/idle_1', 19.2, 0.0), 'day', 1.0),
        ('B_porto_valvola', (33.0, 2.9), ('Player/scrub_1', 33.0, 0.0), ('Dog/idle_1', 31.4, 0.0), 'day', 0.7),
        ('C_passaggio_1', (59.5, 2.9), ('Player/run_2', 59.0, 0.0), ('Dog/run_1', 57.6, 0.0), 'day', 0.6),
        ('D_citta_fusti', (92.0, 2.9), ('Player/run_3', 89.6, 0.0), ('Dog/run_2', 88.2, 0.0), 'dusk', 0.45),
        ('E_passaggio_2', (121.0, 2.9), ('Player/run_2', 120.0, 0.0), ('Dog/run_1', 118.6, 0.0), 'night', 0.3),
        ('F_costa_miniera', (152.0, 2.9), ('Player/pick_0', 152.0, 0.0), ('Dog/idle_0', 150.6, 0.0), 'day', 0.2),
        ('G_costa_pulita', (166.0, 2.9), ('Player/idle_0', 166.0, 0.0), ('Dog/idle_0', 164.6, 0.0), 'day', 0.0),
        ('H_passaggio_1b', (65.5, 2.9), ('Player/run_2', 65.0, 0.0), ('Dog/run_1', 63.6, 0.0), 'day', 0.6),
    ]
    sea = render(W, (-30.0, 2.9), ('Player/idle_0', -33.2 + 3.2, 0.25), tod='day', dog=('Dog/idle_0', -33.2 + 2.3, 0.25), dirty=1.0,
                 boat_x=-33.2)
    Image.fromarray(upscale(sea, 2)).save(os.path.join(PREV, '0_in_mare.png'))
    sea2 = render(W, (-2.0, 2.9), ('Player/idle_0', -6.0 + 3.2, 0.25), tod='day', dog=('Dog/idle_0', -6.0 + 2.3, 0.25), dirty=1.0,
                  boat_x=-6.0)
    Image.fromarray(upscale(sea2, 2)).save(os.path.join(PREV, '0_in_arrivo.png'))
    for nme, cam, pl, dg, tod, dirty in shots:
        img = render(W, cam, pl, tod=tod, dog=dg, dirty=dirty)
        Image.fromarray(upscale(img, 2)).save(os.path.join(PREV, nme + '.png'))
    print('edge check - outline completed:', FIXED, '| still touching (meant to):', CLIPPED)
    json.dump(dict(sprites=len(W.spr), lights=len(W.lights), trash=len(W.trash), clean=len(W.clean), bins=len(W.bins),
                   npcs=len(W.npcs), roofs=len(W.roofs), pushables=len(W.pushables), signs=len(W.signs)), sys.stdout)
    print()

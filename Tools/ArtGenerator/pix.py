"""Small pixel-art toolkit: masks, ramps, dithering, outlines, normal maps."""
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], float) / 16.0
BAYER8 = np.array([
    [0, 32, 8, 40, 2, 34, 10, 42], [48, 16, 56, 24, 50, 18, 58, 26],
    [12, 44, 4, 36, 14, 46, 6, 38], [60, 28, 52, 20, 62, 30, 54, 22],
    [3, 35, 11, 43, 1, 33, 9, 41], [51, 19, 59, 27, 49, 17, 57, 25],
    [15, 47, 7, 39, 13, 45, 5, 37], [63, 31, 55, 23, 61, 29, 53, 21]], float) / 64.0


def hx(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.uint8)


def ramp(*hexes):
    return [hx(h) for h in hexes]


def mix(a, b, t):
    a = np.asarray(a, float); b = np.asarray(b, float)
    return np.clip(a + (b - a) * t, 0, 255).astype(np.uint8)


class Cv:
    """RGBA canvas. Coordinates are (x, y) with y down."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.a = np.zeros((h, w, 4), np.uint8)

    def copy(self):
        c = Cv(self.w, self.h); c.a = self.a.copy(); return c

    @property
    def alpha(self):
        return self.a[..., 3] > 0

    def paint(self, mask, color, alpha=255):
        c = np.asarray(color, np.uint8)
        self.a[mask, 0:3] = c[:3]
        self.a[mask, 3] = alpha

    def px(self, x, y, color, alpha=255):
        x = int(round(x)); y = int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h:
            self.a[y, x, :3] = np.asarray(color, np.uint8)[:3]
            self.a[y, x, 3] = alpha

    def erase(self, mask):
        self.a[mask] = 0

    def blit(self, other, ox=0, oy=0):
        """Alpha-over blit of another canvas (hard or soft alpha)."""
        src = other.a if isinstance(other, Cv) else other
        sh, sw = src.shape[:2]
        x0, y0 = max(ox, 0), max(oy, 0)
        x1, y1 = min(ox + sw, self.w), min(oy + sh, self.h)
        if x1 <= x0 or y1 <= y0:
            return
        s = src[y0 - oy:y1 - oy, x0 - ox:x1 - ox].astype(float)
        d = self.a[y0:y1, x0:x1].astype(float)
        sa = s[..., 3:4] / 255.0
        da = d[..., 3:4] / 255.0
        oa = sa + da * (1 - sa)
        rgb = np.where(oa > 0, (s[..., :3] * sa + d[..., :3] * da * (1 - sa)) / np.maximum(oa, 1e-6), 0)
        self.a[y0:y1, x0:x1, :3] = np.clip(rgb, 0, 255).astype(np.uint8)
        self.a[y0:y1, x0:x1, 3] = np.clip(oa[..., 0] * 255, 0, 255).astype(np.uint8)

    def img(self):
        return Image.fromarray(self.a, 'RGBA')

    def save(self, path):
        self.img().save(path)

    def flipped(self):
        c = Cv(self.w, self.h); c.a = self.a[:, ::-1].copy(); return c


# ---------------------------------------------------------------- masks
def m_empty(w, h):
    return np.zeros((h, w), bool)


def m_rect(w, h, x0, y0, x1, y1):
    m = np.zeros((h, w), bool)
    x0, y0, x1, y1 = [int(round(v)) for v in (x0, y0, x1, y1)]
    m[max(y0, 0):max(y1 + 1, 0), max(x0, 0):max(x1 + 1, 0)] = True
    return m


def m_poly(w, h, pts):
    im = Image.new('L', (w, h), 0)
    ImageDraw.Draw(im).polygon([(float(x), float(y)) for x, y in pts], fill=255)
    return np.array(im) > 0


def m_ellipse(w, h, cx, cy, rx, ry):
    yy, xx = np.mgrid[0:h, 0:w]
    return ((xx - cx) / max(rx, 1e-6)) ** 2 + ((yy - cy) / max(ry, 1e-6)) ** 2 <= 1.0


def m_capsule(w, h, p0, p1, r0, r1=None):
    """Tapered capsule between two points (pixel centres)."""
    if r1 is None:
        r1 = r0
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    ax, ay = p0; bx, by = p1
    dx, dy = bx - ax, by - ay
    L2 = dx * dx + dy * dy
    if L2 < 1e-9:
        return (xx - ax) ** 2 + (yy - ay) ** 2 <= r0 * r0
    t = np.clip(((xx - ax) * dx + (yy - ay) * dy) / L2, 0, 1)
    px = ax + t * dx; py = ay + t * dy
    r = r0 + (r1 - r0) * t
    return (xx - px) ** 2 + (yy - py) ** 2 <= r * r


def m_line(w, h, p0, p1):
    """1px Bresenham-ish line."""
    im = Image.new('L', (w, h), 0)
    ImageDraw.Draw(im).line([tuple(map(float, p0)), tuple(map(float, p1))], fill=255, width=1)
    return np.array(im) > 0


def shift(m, dx, dy):
    """Shift a mask; (dx,dy) in pixels, empty fill."""
    out = np.zeros_like(m)
    h, w = m.shape[:2]
    xs0, xs1 = max(0, -dx), min(w, w - dx)
    ys0, ys1 = max(0, -dy), min(h, h - dy)
    if xs1 > xs0 and ys1 > ys0:
        out[ys0 + dy:ys1 + dy, xs0 + dx:xs1 + dx] = m[ys0:ys1, xs0:xs1]
    return out


def edge_toward(m, dx, dy, n=1):
    """Pixels of m within n px of the border facing direction (dx,dy)."""
    e = np.zeros_like(m)
    for i in range(1, n + 1):
        e |= m & ~shift(m, -dx * i, -dy * i)
    return e


def erode(m, n=1):
    return ndi.binary_erosion(m, iterations=n) if n > 0 else m


def dilate(m, n=1):
    return ndi.binary_dilation(m, iterations=n) if n > 0 else m


# ---------------------------------------------------------------- shading helpers
def shade(cv, m, rmp, light=(1, -1), hi=1, sh=1, base=None):
    """Fill mask with a ramp [dark, mid, light] using edge-facing shading."""
    if len(rmp) == 2:
        rmp = [rmp[0], rmp[1], rmp[1]]
    dark, mid, lightc = rmp[0], rmp[1], rmp[2]
    cv.paint(m, mid if base is None else base)
    lx, ly = light
    if sh > 0:
        cv.paint(edge_toward(m, -lx, -ly, sh), dark)
        if ly != 0:
            cv.paint(edge_toward(m, 0, -ly, sh), dark)
    if hi > 0:
        cv.paint(edge_toward(m, lx, ly, hi) & erode_safe(m), lightc)
        if ly != 0:
            cv.paint(edge_toward(m, 0, ly, hi), lightc)


def erode_safe(m):
    return m


def outline(cv, color, diagonal=False, mask=None):
    """Add a 1px outline outside the opaque area (canvas must have margin)."""
    a = cv.alpha
    st = np.ones((3, 3), bool) if diagonal else None
    d = ndi.binary_dilation(a, structure=st)
    o = d & ~a
    if mask is not None:
        o &= mask
    cv.paint(o, color)
    return o


def inner_outline(cv, color_fn_dark=0.55):
    """Darken the outermost opaque pixel ring (selective outline look)."""
    a = cv.alpha
    ring = a & ~ndi.binary_erosion(a)
    rgb = cv.a[..., :3].astype(float)
    rgb[ring] = rgb[ring] * color_fn_dark
    cv.a[..., :3] = rgb.astype(np.uint8)


def dither_gradient(w, h, stops, bayer=BAYER8, axis='y', warp=None):
    """Quantised gradient. stops: list of (pos0..1, colour). Returns HxWx3 uint8."""
    yy, xx = np.mgrid[0:h, 0:w]
    t = (yy / max(h - 1, 1)) if axis == 'y' else (xx / max(w - 1, 1))
    t = t.astype(float)
    if warp is not None:
        t = np.clip(t + warp, 0, 1)
    pos = np.array([s[0] for s in stops], float)
    cols = np.array([s[1] for s in stops], float)
    idx = np.clip(np.searchsorted(pos, t, side='right') - 1, 0, len(stops) - 2)
    p0 = pos[idx]; p1 = pos[idx + 1]
    f = np.clip((t - p0) / np.maximum(p1 - p0, 1e-6), 0, 1)
    thr = bayer[yy % bayer.shape[0], xx % bayer.shape[1]]
    pick = (f > thr).astype(int)
    out = cols[idx + pick]
    return out.astype(np.uint8)


# ---------------------------------------------------------------- noise
def vnoise1(n, period, seed=0, octaves=1):
    rng = np.random.default_rng(seed)
    out = np.zeros(n)
    amp = 1.0; tot = 0
    x = np.arange(n, dtype=float)
    for o in range(octaves):
        p = max(period / (2 ** o), 1.0)
        k = int(np.ceil(n / p)) + 2
        g = rng.random(k)
        xi = x / p
        i0 = np.floor(xi).astype(int); f = xi - i0
        f = f * f * (3 - 2 * f)
        out += amp * (g[i0] * (1 - f) + g[i0 + 1] * f)
        tot += amp; amp *= 0.5
    return out / tot


def vnoise2(w, h, period, seed=0, octaves=3, tile_x=False):
    rng = np.random.default_rng(seed)
    out = np.zeros((h, w)); amp = 1.0; tot = 0
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    for o in range(octaves):
        p = max(period / (2 ** o), 1.0)
        kx = int(np.ceil(w / p)) + 2; ky = int(np.ceil(h / p)) + 2
        g = rng.random((ky, kx))
        if tile_x:
            nx = max(int(round(w / p)), 1)
            g[:, nx:] = g[:, :kx - nx][:, :g[:, nx:].shape[1]]
            xi = xx * nx / w
        else:
            xi = xx / p
        yi = yy / p
        x0 = np.floor(xi).astype(int); y0 = np.floor(yi).astype(int)
        fx = xi - x0; fy = yi - y0
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
        x0 = np.clip(x0, 0, kx - 2); y0 = np.clip(y0, 0, ky - 2)
        v = (g[y0, x0] * (1 - fx) + g[y0, x0 + 1] * fx) * (1 - fy) + (g[y0 + 1, x0] * (1 - fx) + g[y0 + 1, x0 + 1] * fx) * fy
        out += amp * v; tot += amp; amp *= 0.5
    return out / tot


# ---------------------------------------------------------------- normal maps
def normal_from_height(hmap, alpha, strength=1.0):
    """Height (float, px units) -> tangent-space normal map RGBA (OpenGL / Unity, +Y up)."""
    hm = ndi.gaussian_filter(hmap.astype(float), 0.6)
    gx = ndi.sobel(hm, axis=1) / 8.0
    gy = ndi.sobel(hm, axis=0) / 8.0   # image y is down
    nx = -gx * strength
    ny = gy * strength
    nz = np.ones_like(nx)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx, ny, nz = nx / ln, ny / ln, nz / ln
    out = np.zeros(hmap.shape + (4,), np.uint8)
    out[..., 0] = np.clip((nx * 0.5 + 0.5) * 255, 0, 255)
    out[..., 1] = np.clip((ny * 0.5 + 0.5) * 255, 0, 255)
    out[..., 2] = np.clip((nz * 0.5 + 0.5) * 255, 0, 255)
    out[..., 3] = 255
    flat = ~alpha
    out[flat] = (128, 128, 255, 255)
    return out


def dome(mask, radius):
    """Rounded height profile from a mask using the distance transform."""
    d = ndi.distance_transform_edt(mask)
    t = np.clip(d / max(radius, 1e-6), 0, 1)
    return np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * radius


def save_rgba(arr, path):
    Image.fromarray(arr, 'RGBA').save(path)


def upscale(arr, k):
    return np.repeat(np.repeat(arr, k, axis=0), k, axis=1)


def on_bg(arr, bg=(40, 44, 70)):
    a = arr[..., 3:4].astype(float) / 255
    rgb = arr[..., :3].astype(float) * a + np.array(bg, float) * (1 - a)
    return rgb.astype(np.uint8)

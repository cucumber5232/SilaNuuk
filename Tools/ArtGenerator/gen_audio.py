"""Synthesise the typing sounds: soft, deep "tock" clicks (think lubed mechanical keyboard / wooden block), several variants.
Usage: python gen_audio.py <project root>   ->  Assets/Audio/tock_*.wav, tock_low_*.wav"""
import os, sys, wave
import numpy as np
from scipy import signal

SR = 44100


def _lp(x, hz, order=2):
    b, a = signal.butter(order, hz / (SR / 2), 'low')
    return signal.lfilter(b, a, x)


def _hp(x, hz, order=2):
    b, a = signal.butter(order, hz / (SR / 2), 'high')
    return signal.lfilter(b, a, x)


def tock(seed, low=False):
    """One key press: a damped low 'thock' body, two quick woody partials, a tiny muffled click, and the faint second
    tap of the key coming back up. No bright highs: it should feel close and soft."""
    rng = np.random.default_rng(seed)
    dur = 0.17 if low else 0.12
    n = int(SR * dur)
    t = np.arange(n) / SR
    f0 = rng.uniform(112, 132) if low else rng.uniform(168, 232)
    tau = rng.uniform(0.034, 0.042) if low else rng.uniform(0.020, 0.028)
    glide = 1.0 + 0.12 * np.exp(-t / 0.006)                       # the pitch sags a little right after the hit
    body = np.sin(2 * np.pi * np.cumsum(f0 * glide) / SR) * np.exp(-t / tau)
    f1 = f0 * rng.uniform(2.3, 2.9)
    f2 = f0 * rng.uniform(4.7, 5.8)
    p1 = 0.42 * np.sin(2 * np.pi * f1 * t + rng.uniform(0, 6.28)) * np.exp(-t / 0.010)
    p2 = 0.16 * np.sin(2 * np.pi * f2 * t + rng.uniform(0, 6.28)) * np.exp(-t / 0.0045)
    click = rng.standard_normal(n) * np.exp(-t / 0.0016)
    click = _lp(_hp(click, 900), 4200) * (0.16 if low else 0.26)
    hit = body + p1 + p2 + click
    hit *= 1.0 - np.exp(-t / 0.0005)                              # soft onset, no hard edge
    out = hit.copy()
    d = int(SR * rng.uniform(0.010, 0.015))                       # the key coming back up
    up = (0.5 * p1 + 0.8 * p2 + 1.2 * click) * 0.22
    out[d:] += up[:n - d]
    r = int(SR * 0.019)                                           # a hint of desk / room, very close
    out[r:] += _lp(hit, 1800)[:n - r] * 0.11
    out = _lp(out, 5200, order=3)
    fade = int(SR * 0.012)
    out[-fade:] *= np.linspace(1, 0, fade)
    out *= (0.50 if low else 0.56) / np.abs(out).max()
    return out


def save(path, x):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


def build(root):
    out = os.path.join(root, 'Assets', 'Audio')
    clips = {}
    for i in range(8):
        clips[f'tock_{i}'] = tock(100 + i * 7)
    for i in range(3):
        clips[f'tock_low_{i}'] = tock(500 + i * 11, low=True)
    for k, v in clips.items():
        save(os.path.join(out, k + '.wav'), v)
    return clips


def schedule(text, lps=17.0):
    """Same rhythm as Narrator.cs: slightly irregular, with a breath after punctuation."""
    times, t = [], 0.0
    for i, ch in enumerate(text):
        times.append(t)
        h = ((i * 7919 + 13) % 101) / 100.0
        step = (1.0 / lps) * (0.85 + 0.30 * h)
        if ch == ' ':
            step *= 0.6
        elif ch in ',;:':
            step += 0.16
        elif ch in '.!?':
            step += 0.30
        t += step
    return times, t


def demo(clips, text, path, lps=17.0):
    """Render what typing a sentence sounds like in the game."""
    rng = np.random.default_rng(3)
    times, total = schedule(text, lps)
    mix = np.zeros(int(SR * (total + 0.6)))
    names = [k for k in clips if 'low' not in k]
    lows = [k for k in clips if 'low' in k]
    last = None
    for ch, tm in zip(text, times):
        if ch.isspace():
            continue
        pool = lows if ch in '.,;:!?' else names
        k = pool[int(rng.integers(0, len(pool)))]
        while k == last and len(pool) > 1:
            k = pool[int(rng.integers(0, len(pool)))]
        last = k
        clip = clips[k]
        pitch = 1.0 + rng.uniform(-0.06, 0.06)
        res = signal.resample(clip, int(len(clip) / pitch))
        gain = 0.55 * rng.uniform(0.8, 1.0) * (0.8 if ch in '.,;:!?' else 1.0)
        s = int(SR * (tm + 0.1))
        mix[s:s + len(res)] += res * gain
    save(path, mix)
    return total


if __name__ == '__main__':
    root = sys.argv[1] if len(sys.argv) > 1 else '../..'
    c = build(root)
    for k, v in c.items():
        spec = np.abs(np.fft.rfft(v)); fr = np.fft.rfftfreq(len(v), 1 / SR)
        centroid = (spec * fr).sum() / spec.sum()
        above = spec[fr > 5000].sum() / spec.sum()
        print('%-11s %3d ms  peak %.2f  centroid %4d Hz  energy>5kHz %.3f' % (k, len(v) * 1000 // SR, np.abs(v).max(), centroid, above))


# =============================================================================================================
# Everything else you hear: actions, ambience, and the music that opens up as Nuuk gets cleaner.
# All of it is deliberately soft: low-passed, slow attacks, peaks well below full scale.
# =============================================================================================================
MR = 22050            # sample rate of loops and music (nothing in them lives above 8 kHz)


def save_sr(path, x, sr):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


def norm(x, peak):
    return x * (peak / max(np.abs(x).max(), 1e-9))


def env_ad(n, sr, attack, decay):
    t = np.arange(n) / sr
    return (1 - np.exp(-t / max(attack, 1e-5))) * np.exp(-t / decay)


def band_noise(n, sr, lo, hi, rng, tilt=0.0):
    """Noise built in the frequency domain: band-limited, and it loops seamlessly."""
    f = np.fft.rfftfreq(n, 1 / sr)
    mag = ((f >= lo) & (f <= hi)).astype(float)
    edge = np.clip((f - lo) / max(lo * 0.5, 1), 0, 1) * np.clip((hi - f) / max(hi * 0.25, 1), 0, 1)
    mag = mag * np.sqrt(np.clip(edge, 0, 1)) / np.maximum(f, 20) ** tilt
    spec = mag * np.exp(1j * rng.uniform(0, 2 * np.pi, len(f)))
    return np.fft.irfft(spec, n)


def circ_reverb(x, sr, seconds, mix, rng):
    """Soft room on a loop (circular convolution keeps the loop seamless)."""
    n = len(x)
    m = int(sr * seconds)
    ir = rng.standard_normal(m) * np.exp(-np.arange(m) / (sr * seconds / 5.0))
    ir = _lp_sr(ir, 3200, sr)
    ir[0] = 0
    ir /= np.sqrt((ir ** 2).sum())
    wet = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir, n), n)
    return x + mix * wet


def _lp_sr(x, hz, sr, order=2):
    b, a = signal.butter(order, min(hz / (sr / 2), 0.99), 'low')
    return signal.lfilter(b, a, x)


def _hp_sr(x, hz, sr, order=2):
    b, a = signal.butter(order, hz / (sr / 2), 'high')
    return signal.lfilter(b, a, x)


def _lp_loop(x, hz, sr, order=2):
    """Low-pass for loops: filtered over two turns so the seam stays clean."""
    return _lp_sr(np.concatenate([x, x]), hz, sr, order)[len(x):]


def note_hz(name):
    names = {'C': 0, 'C#': 1, 'D': 2, 'D#': 3, 'E': 4, 'F': 5, 'F#': 6, 'G': 7, 'G#': 8, 'A': 9, 'A#': 10, 'B': 11}
    return 440.0 * 2 ** ((names[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12.0)


def add_wrapped(buf, clip, start):
    """Mix a clip into a loop, letting its tail wrap round to the beginning."""
    n = len(buf)
    idx = (start + np.arange(len(clip))) % n
    np.add.at(buf, idx, clip)


# ------------------------------------------------------------------ one-shots
def sfx_step(seed, wood=False):
    rng = np.random.default_rng(seed)
    n = int(SR * (0.13 if wood else 0.16)); t = np.arange(n) / SR
    if wood:
        f0 = rng.uniform(95, 120)
        x = np.sin(2 * np.pi * f0 * t) * np.exp(-t / 0.030) + 0.3 * np.sin(2 * np.pi * f0 * 2.6 * t) * np.exp(-t / 0.012)
        x += 0.12 * _lp(rng.standard_normal(n), 2500) * np.exp(-t / 0.006)
    else:      # snow: a soft squeaky crunch made of many tiny grains
        grains = rng.standard_normal(n) * (rng.random(n) < 0.35)
        x = _lp(_hp(grains, 700), 3600) * env_ad(n, SR, 0.012, 0.045)
        x += 0.35 * np.sin(2 * np.pi * rng.uniform(70, 90) * t) * np.exp(-t / 0.035)
    x *= 1 - np.exp(-t / 0.002)
    return norm(_lp(x, 5000), 0.34)


def sfx_whoosh(seed, up=True):
    rng = np.random.default_rng(seed)
    n = int(SR * 0.20); t = np.arange(n) / SR
    x = _lp(rng.standard_normal(n), 1400 if up else 900) * np.sin(np.pi * t / t[-1]) ** (1.5 if up else 0.7)
    return norm(x, 0.22)


def sfx_land(seed):
    rng = np.random.default_rng(seed)
    n = int(SR * 0.22); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * 78 * t * (1 + 0.25 * np.exp(-t / 0.02))) * np.exp(-t / 0.05)
    x += 0.5 * sfx_step(seed + 1)[:n].sum() * 0 + 0.3 * _lp(_hp(rng.standard_normal(n), 600), 3000) * env_ad(n, SR, 0.004, 0.05)
    return norm(_lp(x, 4000), 0.38)


def sfx_blip(f_from, f_to, dur=0.11, peak=0.30):
    n = int(SR * dur); t = np.arange(n) / SR
    f = f_from + (f_to - f_from) * (t / t[-1]) ** 0.6
    x = np.sin(2 * np.pi * np.cumsum(f) / SR) * env_ad(n, SR, 0.004, dur / 3)
    x += 0.2 * np.sin(4 * np.pi * np.cumsum(f) / SR) * env_ad(n, SR, 0.004, dur / 6)
    return norm(x, peak)


def sfx_thunk(seed, f0=105, peak=0.36, rattle=0.25):
    rng = np.random.default_rng(seed)
    n = int(SR * 0.30); t = np.arange(n) / SR
    x = np.sin(2 * np.pi * f0 * t) * np.exp(-t / 0.06) + 0.35 * np.sin(2 * np.pi * f0 * 2.4 * t) * np.exp(-t / 0.03)
    r = _lp(_hp(rng.standard_normal(n), 800), 3200) * (np.exp(-t / 0.012) + 0.5 * np.exp(-np.abs(t - 0.07) / 0.012))
    x = (x + rattle * r) * (1 - np.exp(-t / 0.0015))
    return norm(_lp(x, 4500), peak)


def sfx_clunk(seed):
    """Hollow metal drum dropping into the skip."""
    rng = np.random.default_rng(seed)
    n = int(SR * 0.6); t = np.arange(n) / SR
    x = sum(a * np.sin(2 * np.pi * f * t + rng.uniform(0, 6)) * np.exp(-t / d)
            for f, a, d in ((142, 1.0, 0.16), (318, 0.5, 0.10), (537, 0.28, 0.07), (811, 0.12, 0.05)))
    x += 0.2 * _lp(rng.standard_normal(n), 2500) * np.exp(-t / 0.01)
    return norm(_lp(x * (1 - np.exp(-t / 0.002)), 3800), 0.36)


def sfx_swish(seed):
    """Wet rope and net being hauled a little."""
    rng = np.random.default_rng(seed)
    n = int(SR * 0.26); t = np.arange(n) / SR
    x = _lp(_hp(rng.standard_normal(n), 300), rng.uniform(1500, 2100)) * np.sin(np.pi * t / t[-1]) ** 1.2
    d = int(SR * rng.uniform(0.12, 0.17)); m = n - d; td = np.arange(m) / SR      # a drip at the end
    fd = rng.uniform(700, 900)
    x[d:] += 0.5 * np.sin(2 * np.pi * (fd + 900 * td) * td) * np.exp(-td / 0.02)
    return norm(x, 0.28)


def bell(freq, dur, sr, bright=0.2):
    """Soft bell / music-box tone."""
    n = int(sr * dur); t = np.arange(n) / sr
    x = np.sin(2 * np.pi * freq * t) * np.exp(-t / (dur / 4.0))
    x += bright * np.sin(2 * np.pi * freq * 2.0 * t) * np.exp(-t / (dur / 9.0))
    x += 0.5 * bright * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-t / (dur / 14.0))
    return x * (1 - np.exp(-t / 0.004))


def sfx_chime(notes, gap, dur=1.3, peak=0.30):
    total = int(SR * (gap * (len(notes) - 1) + dur))
    x = np.zeros(total)
    for i, nm in enumerate(notes):
        b = bell(note_hz(nm), dur, SR)
        s = int(SR * gap * i)
        x[s:s + len(b)] += b * (0.85 ** (len(notes) - 1 - i))
    fade = int(SR * 0.05); x[-fade:] *= np.linspace(1, 0, fade)
    return norm(_lp(x, 6000), peak)


# ------------------------------------------------------------------ loops
def loop_wind(rng, seconds=9.0):
    n = int(MR * seconds); t = np.arange(n) / MR
    a = band_noise(n, MR, 120, 900, rng, tilt=0.6)
    b = band_noise(n, MR, 500, 1900, rng, tilt=0.8)
    gust = 0.6 + 0.4 * np.sin(2 * np.pi * t / seconds + 1.0) * np.sin(2 * np.pi * 2 * t / seconds)
    return norm(a / np.abs(a).max() + 0.35 * b / np.abs(b).max() * gust, 0.30)


def loop_rain(rng, seconds=6.0):
    n = int(MR * seconds)
    x = band_noise(n, MR, 1400, 6500, rng, tilt=0.3)
    x = x / np.abs(x).max() * 0.6
    for _ in range(int(seconds * 55)):       # nearer drops
        d = int(MR * 0.012); td = np.arange(d) / MR
        f = rng.uniform(1800, 4200)
        add_wrapped(x, 0.35 * rng.uniform(0.3, 1) * np.sin(2 * np.pi * f * td) * np.exp(-td / 0.003), int(rng.integers(0, n)))
    return norm(x, 0.26)


def loop_sea(rng, seconds=12.0):
    n = int(MR * seconds); t = np.arange(n) / MR
    wash = band_noise(n, MR, 180, 1600, rng, tilt=0.5)
    hiss = band_noise(n, MR, 1200, 4200, rng, tilt=0.4)
    ph = (t / (seconds / 3.0)) % 1.0                                   # three slow waves per loop
    swell = np.where(ph < 0.35, (ph / 0.35) ** 1.6, ((1 - ph) / 0.65) ** 2.2)
    swell = 0.22 + 0.78 * swell
    return norm((wash / np.abs(wash).max() + 0.45 * hiss / np.abs(hiss).max() * swell) * swell, 0.30)


def loop_boat(rng, seconds=4.0):
    n = int(MR * seconds); x = np.zeros(n)
    beats = 26                                                           # put-put-put of a small diesel
    for i in range(beats):
        d = int(MR * 0.12); td = np.arange(d) / MR
        p = np.sin(2 * np.pi * rng.uniform(52, 58) * td) * np.exp(-td / 0.035) + 0.3 * _lp_sr(rng.standard_normal(d), 700, MR) * np.exp(-td / 0.02)
        add_wrapped(x, p * rng.uniform(0.85, 1.0), int(i * n / beats))
    return norm(_lp_loop(x, 900, MR), 0.28)


def loop_fire(rng, seconds=5.0):
    n = int(MR * seconds)
    x = band_noise(n, MR, 60, 700, rng, tilt=0.9)
    x = x / np.abs(x).max() * 0.5
    for _ in range(int(seconds * 14)):
        d = int(MR * 0.02); td = np.arange(d) / MR
        add_wrapped(x, rng.uniform(0.15, 0.6) * _lp_sr(rng.standard_normal(d), 3500, MR) * np.exp(-td / 0.004), int(rng.integers(0, n)))
    return norm(x, 0.28)


def loop_scrub(rng, seconds=1.1):
    """Two brush strokes, back and forth."""
    n = int(MR * seconds); t = np.arange(n) / MR
    x = band_noise(n, MR, 900, 5200, rng, tilt=0.2)
    ph = (t / (seconds / 2.0)) % 1.0
    stroke = np.sin(np.pi * ph) ** 1.4 * np.where((t / (seconds / 2.0)).astype(int) % 2 == 0, 1.0, 0.8)
    return norm(x * stroke, 0.24)


def loop_roll(rng, seconds=2.0):
    n = int(MR * seconds); t = np.arange(n) / MR
    x = band_noise(n, MR, 40, 320, rng, tilt=0.7)
    x = x / np.abs(x).max() * (0.7 + 0.3 * np.sin(2 * np.pi * 4 * t / seconds))
    for i in range(6):          # the ribs of the drum knocking on the ground
        d = int(MR * 0.05); td = np.arange(d) / MR
        add_wrapped(x, 0.35 * np.sin(2 * np.pi * 180 * td) * np.exp(-td / 0.012), int(i * n / 6))
    return norm(x, 0.28)


# ------------------------------------------------------------------ music: four layers of one calm loop in D major
BPM = 72.0
BARS = 8
CHORDS = [('D', ['D3', 'F#3', 'A3', 'C#4']), ('D', ['D3', 'F#3', 'A3', 'C#4']),
          ('Bm', ['B2', 'D3', 'F#3', 'A3']), ('Bm', ['B2', 'D3', 'F#3', 'A3']),
          ('G', ['G2', 'B2', 'D3', 'F#3']), ('G', ['G2', 'B2', 'D3', 'F#3']),
          ('A', ['A2', 'D3', 'E3', 'A3']), ('A', ['A2', 'C#3', 'E3', 'A3'])]
ARP = {'D': ['D4', 'A4', 'F#4', 'D5', 'A4', 'F#4'], 'Bm': ['B3', 'F#4', 'D4', 'B4', 'F#4', 'D4'],
       'G': ['G3', 'D4', 'B3', 'G4', 'D4', 'B3'], 'A': ['A3', 'E4', 'C#4', 'A4', 'E4', 'D4']}
MELODY = [(0, 'F#5', 2), (2, 'A5', 2), (4, 'E5', 3), (7, 'D5', 1), (8, 'D5', 2), (10, 'F#5', 2), (12, 'B4', 4),
          (16, 'D5', 2), (18, 'B4', 2), (20, 'A4', 3), (23, 'D5', 1), (24, 'E5', 3), (27, 'C#5', 1), (28, 'E5', 4)]


def music_layers(seed=7):
    rng = np.random.default_rng(seed)
    beat = 60.0 / BPM
    n = int(round(MR * beat * 4 * BARS))
    t = np.arange(n) / MR
    total = n / MR
    bar = n // BARS

    # 0. drone: the empty, grey beginning - root and fifth breathing slowly, a little air
    drone = np.zeros(n)
    for nm, a in (('D2', 1.0), ('A2', 0.55), ('D3', 0.30)):
        k = round(note_hz(nm) * total)                                   # whole cycles per loop: no click at the seam
        drone += a * np.sin(2 * np.pi * k * t / total) * (0.75 + 0.25 * np.sin(2 * np.pi * (2 + (k % 3)) * t / total))
    air = band_noise(n, MR, 300, 1400, rng, tilt=0.8)
    drone = drone / np.abs(drone).max() + 0.10 * air / np.abs(air).max()

    # 1. pad: warm, slow chords
    pad = np.zeros(n)
    for b, (_, notes) in enumerate(CHORDS):
        d = int(bar * 1.35); td = np.arange(d) / MR
        e = np.minimum(td / 0.9, 1.0) ** 1.5 * np.clip((d / MR - td) / 1.1, 0, 1)
        for nm in notes:
            f = note_hz(nm)
            v = np.sin(2 * np.pi * f * td) + 0.22 * np.sin(2 * np.pi * 2 * f * td) + 0.10 * np.sin(2 * np.pi * 3 * f * td)
            v *= 1 + 0.004 * np.sin(2 * np.pi * 0.4 * td)
            add_wrapped(pad, v * e * 0.25, b * bar)
    pad = _lp_loop(pad, 1800, MR)

    # 2. plucks: a gentle kalimba arpeggio, never on every step
    pluck = np.zeros(n)
    pattern = [0.0, 0.5, 1.5, 2.0, 2.5, 3.5]
    for b, (name, _) in enumerate(CHORDS):
        for i, off in enumerate(pattern):
            if rng.random() < 0.12:
                continue
            f = note_hz(ARP[name][i % len(ARP[name])])
            d = int(MR * 0.9); td = np.arange(d) / MR
            v = np.sin(2 * np.pi * f * td) * np.exp(-td / 0.22) + 0.22 * np.sin(2 * np.pi * 3 * f * td) * np.exp(-td / 0.06)
            v *= (1 - np.exp(-td / 0.003)) * rng.uniform(0.6, 1.0)
            add_wrapped(pluck, v, int(b * bar + off * beat * MR))

    # 3. bells: the tune that only arrives when Nuuk is nearly clean
    bells = np.zeros(n)
    for start, nm, length in MELODY:
        add_wrapped(bells, bell(note_hz(nm), 1.2 + 0.5 * length, MR, bright=0.16), int(start * beat * MR))
        if length >= 3:           # a quiet echo an octave down
            add_wrapped(bells, 0.3 * bell(note_hz(nm) / 2, 1.6, MR, bright=0.1), int((start + 1) * beat * MR))

    out = {}
    for key, x, wet, peak, lp in (('drone', drone, 0.25, 0.26, 1500), ('pad', pad, 0.45, 0.30, 2600),
                                  ('pluck', pluck, 0.50, 0.30, 5200), ('bells', bells, 0.60, 0.28, 6500)):
        y = circ_reverb(x, MR, 1.6, wet, rng)
        out['music_' + key] = norm(_lp_loop(y, lp, MR), peak)
    return out


def build_all(root):
    """Writes every sound of the game into Assets/Audio."""
    out = os.path.join(root, 'Assets', 'Audio')
    typing = build(root)
    rng = np.random.default_rng(11)
    one = {}
    for i in range(4):
        one[f'step_snow_{i}'] = sfx_step(200 + i)
    for i in range(3):
        one[f'step_wood_{i}'] = sfx_step(240 + i, wood=True)
    one['jump'] = sfx_whoosh(1, up=True)
    one['land'] = sfx_land(2)
    for i, (a, b) in enumerate(((520, 780), (580, 870), (490, 735))):
        one[f'pickup_{i}'] = sfx_blip(a, b)
    one['bin'] = sfx_thunk(3)
    for i in range(3):
        one[f'net_{i}'] = sfx_swish(300 + i)
    one['barrel_in'] = sfx_clunk(4)
    one['done'] = sfx_chime(['A4', 'D5'], 0.13, 1.2, 0.26)
    one['zone'] = sfx_chime(['D5', 'F#5', 'A5'], 0.16, 1.6, 0.28)
    one['finale'] = sfx_chime(['D5', 'F#5', 'A5', 'B5', 'D6'], 0.19, 2.4, 0.28)
    for i, nm in enumerate(('A6', 'D7', 'F#6')):
        one[f'sparkle_{i}'] = norm(bell(note_hz(nm), 0.35, SR, bright=0.1), 0.12)
    one['sign'] = sfx_blip(330, 440, 0.14, 0.22)
    for k, v in one.items():
        save_sr(os.path.join(out, k + '.wav'), v, SR)
    loops = dict(amb_wind=loop_wind(rng), amb_rain=loop_rain(rng), amb_sea=loop_sea(rng), amb_boat=loop_boat(rng),
                 amb_fire=loop_fire(rng), loop_scrub=loop_scrub(rng), loop_roll=loop_roll(rng))
    loops.update(music_layers())
    for k, v in loops.items():
        save_sr(os.path.join(out, k + '.wav'), v, MR)
    return typing, one, loops


if __name__ == '__main__' and len(sys.argv) > 2 and sys.argv[2] == 'all':
    typing, one, loops = build_all(sys.argv[1])
    for k, v in list(one.items()) + list(loops.items()):
        sr = SR if k in one else MR
        print('%-13s %5.2f s  peak %.2f  rms %.3f  seam %.3f' % (k, len(v) / sr, np.abs(v).max(), np.sqrt((v ** 2).mean()), abs(v[0] - v[-1])))

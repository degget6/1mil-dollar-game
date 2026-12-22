# All game audio, synthesised from code. Run:
#   /Applications/Blender.app/Contents/MacOS/Blender -b -P synth.py
# Verifies every file at the end; optional env SPEC_DIR=<folder> writes spectrogram PNGs.
import os, re, sys, wave, zlib, struct
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from measure import loudness  # same meter as the report

SR = 44100
OUT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Resources/Audio"))
rng = np.random.default_rng(7)
TAU = 2 * np.pi

# ---------- basics ----------
def N(d): return int(round(d * SR))
def T(d): return np.arange(N(d)) / SR
def noise(d): return rng.uniform(-1, 1, N(d))
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def osc(f):  # f: scalar-per-sample frequency array
    return np.sin(TAU * np.cumsum(f) / SR)
def sweep(f0, f1, d): return f0 * (f1 / f0) ** (T(d) / d)
def sine(f, d): return np.sin(TAU * f * T(d))
def saw(f, d, ph=0.0): return 2 * ((f * T(d) + ph) % 1) - 1
def dec(d, tau, a=0.002):  # attack + exponential decay
    t = T(d); return np.minimum(1, t / a) * np.exp(-t / tau)
def bump(d, peak=0.5, p=2.0):  # smooth swell peaking at fraction `peak`
    x = T(d) / d; w = np.where(x < peak, x / peak * 0.5, 0.5 + (x - peak) / (1 - peak) * 0.5)
    return np.sin(np.pi * np.clip(w, 0, 1)) ** p

def filt(x, lo=None, hi=None, order=2, circular=False):
    """zero-phase FFT filter; lo = highpass corner, hi = lowpass corner"""
    n = len(x) if circular else len(x) + N(0.2)
    X = np.fft.rfft(x, n); f = np.fft.rfftfreq(n, 1 / SR) + 1e-9
    if lo: X *= 1 / np.sqrt(1 + (lo / f) ** (2 * order))
    if hi: X *= 1 / np.sqrt(1 + (f / hi) ** (2 * order))
    return np.fft.irfft(X, n)[:len(x)]

def svf(x, fc, q=2.0, mode="bp"):  # time-varying state variable filter
    fc = np.broadcast_to(fc, x.shape)
    g = np.tan(np.pi * np.clip(fc, 20, SR * 0.45) / SR).tolist()
    k = 1.0 / q; a = b = 0.0; out = [0.0] * len(x)
    for i, (v0, gi) in enumerate(zip(x.tolist(), g)):
        a1 = 1.0 / (1.0 + gi * (gi + k)); v3 = v0 - b
        v1 = a1 * a + gi * a1 * v3; v2 = b + gi * v1
        a = 2 * v1 - a; b = 2 * v2 - b
        out[i] = v1 * k if mode == "bp" else v2 if mode == "lp" else v0 - k * v1 - v2
    return np.array(out)

def sat(x, drive=2.0): return np.tanh(x * drive) / np.tanh(drive)
def norm(x, p=1.0): return x * (p / (np.max(np.abs(x)) + 1e-12))

def mix(*parts, d=None):
    """parts: (signal, start_seconds, gain)"""
    n = N(d) if d else max(N(s) + len(x) for x, s, _ in parts)
    out = np.zeros(n)
    for x, s, g in parts:
        i = N(s); m = max(0, min(len(x), n - i)); out[i:i + m] += x[:m] * g
    return out

def put(buf, x, start, gain=1.0, pan=0.0):
    """add mono x into stereo circular buffer; tails wrap, so loops are seamless"""
    n = buf.shape[1]; i = N(start) % n
    idx = (np.arange(len(x)) + i) % n
    l, r = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
    np.add.at(buf[0], idx, x * gain * l * 1.414)
    np.add.at(buf[1], idx, x * gain * r * 1.414)

_irs = {}
def ir(rt, seed, bright=5000):
    key = (rt, seed, bright)
    if key not in _irs:
        t = T(rt); r = np.random.default_rng(seed)
        h = filt(r.standard_normal(len(t)) * np.exp(-6.9 * t / rt), 150, bright)
        h[:N(0.008)] = 0
        _irs[key] = h / np.sqrt(np.sum(h ** 2))
    return _irs[key]

def fftconv(x, h, n):
    return np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(h, n), n)

def verb(x, rt=0.3, wet=0.2, bright=5000):  # mono, adds tail
    n = len(x) + N(rt)
    y = fftconv(x, ir(rt, 1, bright), n) * wet * 0.6
    y[:len(x)] += x
    return y

def loop_verb(buf, rt, wet, bright=4500):  # stereo, circular
    n = buf.shape[1]
    send = [filt(buf[c], 180, None, circular=True) for c in (0, 1)]
    return np.stack([buf[c] + fftconv(send[c], ir(rt, 11 + c, bright), n) * wet * 0.6 for c in (0, 1)])

def db(v): return 10 ** (v / 20)

def save(name, x):
    os.makedirs(OUT, exist_ok=True)
    x = np.atleast_2d(x)
    pcm = np.clip(np.round(x.T * 32767), -32768, 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(x.shape[0]); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())

LOOPS = {"low_hp", "ambience_night", "music_run", "music_boss", "music_menu"}

# File loudness (LUFS) per base name = wanted loudness in game - 20*log10(call volume * 0.9).
LUFS = dict(player_hurt=-11.2, level_up=-10.4, boss_roar=-11.6, boss_slam=-11.5, boss_warn=-11.4, brute_roar=-11.6,
    explosion=-12.7, lightning=-14.7, crit=-14.9, hit=-16.2, swing=-21.6, moon_slash=-14.0, wave=-16.0, dash=-19.0,
    orbit_hit=-19.5, zap=-18.5, spit=-20.0, xp=-21.5, step=-28.0, zombie_groan=-19.5, zombie_death=-19.0,
    heal=-15.5, pickup_big=-15.5, forge=-15.5, rare_card=-14.5, scooter=-15.0, quest_start=-15.0, quest_done=-14.5,
    win=-16.0, lose=-16.0, parcel_drop=-22.0, stamina_empty=-19.5, card_pick=-18.0, card_hover=-24.0,
    ui_click=-24.0, ui_back=-24.0)
# repeated many times a second: (top cut Hz, depth of the 2-5 kHz dip)
SOFT = dict(swing=(5000, .5), hit=(5500, .4), crit=(6500, .35), orbit_hit=(5000, .4), zap=(4500, .55), xp=(5500, .35),
    step=(5000, .4), zombie_groan=(5000, .2), zombie_death=(5000, .2), spit=(6000, .4))

def soften(x, hi, dip):
    n = len(x) + N(.05); f = np.fft.rfftfreq(n, 1 / SR) + 1e-9
    g = (1 - dip * np.exp(-(np.log2(f / 3200) / .8) ** 2)) / np.sqrt(1 + (f / hi) ** 4)
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)]

def limit(x, top):  # soft knee limiter
    k = top * .6; a = np.abs(x)
    return np.where(a > k, np.sign(x) * (k + (top - k) * np.tanh((a - k) / (top - k))), x)

def sfx(name, x):
    key = re.sub(r"_\d+$", "", name)
    if name.startswith("xp_"): key = "xp"
    x = filt(x, 25); f = N(0.005)
    if key in SOFT: x = soften(x, *SOFT[key])
    # trim silent tail, keep the file short
    nz = np.nonzero(np.abs(x) > np.max(np.abs(x)) * 0.002)[0]
    x = x[:min(len(x), nz[-1] + N(0.02))].copy()
    w = np.ones(len(x)); w[:f] = np.linspace(0, 1, f); w[-f:] = np.linspace(1, 0, f)
    x = norm(x * w); g = 1.0; top = db(-1.6)
    for _ in range(6):  # reach the loudness target, peaks held by the limiter
        y = limit(x * g, top); y -= w * (y.sum() / w.sum())
        g = min(g * db(LUFS[key] - loudness(y[None], SR, len(y) < 3 * SR)), 6.0)
    save(name, y)

def master(name, buf, lufs, peak=-1.5):
    buf = np.stack([filt(b, 28, 16000, circular=True) for b in buf])
    buf -= buf.mean(axis=1, keepdims=True)
    buf *= db(lufs - loudness(buf, SR, False))
    buf = limit(buf, db(peak))
    save(name, buf - buf.mean(axis=1, keepdims=True))

# ---------- instruments ----------
def ping(f, d, tau, partials=(1, 2.76, 5.4, 8.93), amps=(1, .5, .28, .14)):
    return sum(a * sine(f * p, d) * dec(d, tau / (1 + i * .6), .001)
               for i, (p, a) in enumerate(zip(partials, amps)) if f * p < 18000)

def thump(f0, f1, d, tau):
    return osc(f1 + (f0 - f1) * np.exp(-T(d) / (tau * .35))) * dec(d, tau, .001)

def nburst(d, lo, hi, tau, a=.001): return filt(noise(d), lo, hi) * dec(d, tau, a)

def whoosh(d, f0, f1, f2, q=1.6, peak=.45, p=1.6):
    t = T(d) / d
    fc = np.where(t < peak, f0 * (f1 / f0) ** (t / peak), f1 * (f2 / f1) ** ((t - peak) / (1 - peak)))
    return svf(noise(d), fc, q) * bump(d, peak, p)

def bell(m, d, tau):  # soft glassy FM bell
    f = hz(m); t = T(d)
    mod = np.sin(TAU * f * 3.5 * t) * 1.6 * np.exp(-t / (tau * .25))
    return (np.sin(TAU * f * t + mod) + .3 * np.sin(TAU * f * 2 * t)) * dec(d, tau, .003)

def rhodes(m, d, vel=1.0):
    f = hz(m); full = d + .25; t = T(full)
    mod = np.sin(TAU * f * t) * (1.3 * vel * np.exp(-t / .6) + .25)
    tine = np.sin(TAU * f * 7 * t) * .12 * np.exp(-t / .08)
    y = np.sin(TAU * f * t + mod) + tine
    env = np.minimum(1, t / .008) * np.exp(-t / 1.8) * np.clip((full - t) / .25, 0, 1)
    return y * env * (1 + .12 * np.sin(TAU * 4.3 * t)) * vel

def bass(m, d, bright=900):
    f = hz(m); t = T(d)
    y = saw(f, d) * .6 + saw(f * 1.006, d, .3) * .3
    y = svf(y, 140 + bright * np.exp(-t / .12), 1.8, "lp") + np.sin(TAU * f * t) * .9
    return sat(y, 1.6) * np.minimum(1, t / .006) * np.clip((d - t) / .04, 0, 1)

def pad(notes, d, bright=1400, att=.4):
    y = sum(saw(hz(m) * dt, d, rng.random()) for m in notes for dt in (.995, 1.0, 1.006))
    t = T(d)
    return filt(y, 120, bright, 2) * np.minimum(1, t / att) * np.clip((d - t) / att, 0, 1) / (len(notes) * 2)

def lead(m, d, bright=3000):
    f = hz(m); t = T(d)
    ph = np.cumsum(f * (1 + .006 * np.sin(TAU * 5.5 * t) * np.clip((t - .12) * 5, 0, 1))) / SR
    y = np.where((ph % 1) < .35, 1.0, -1.0) * .5 + np.sin(TAU * ph)
    return filt(y, 200, bright) * np.minimum(1, t / .01) * np.exp(-t / 1.2) * np.clip((d - t) / .06, 0, 1)

def kick(f=110, tau=.16):
    return sat(thump(f * 1.6, 45, .4, tau) + nburst(.4, 1500, 6000, .004) * .3, 1.8)
def snare():
    return sat(nburst(.3, 900, 8500, .075) + thump(260, 180, .3, .06) * .8, 1.5)
def hat(tau=.025): return nburst(max(.06, tau * 5), 7000, 15000, tau)

# ---------- SFX ----------
def make_sfx():
    # swing: duration, sweep lo/hi, Q, swell position, then what makes each one different
    for i, (d, a, b, q, pk) in enumerate([(.20, 420, 2100, 1.8, .45), (.17, 600, 2700, 1.3, .35), (.24, 300, 1500, 2.4, .55),
                                          (.19, 500, 1900, 1.0, .5), (.22, 350, 2400, 2.0, .4), (.16, 700, 2300, 1.6, .5)], 1):
        parts = [(norm(whoosh(d, a, b, a * 1.3, q, pk)), 0, 1)]
        if i in (1, 5): parts.append((ping(1500 + 180 * i, d, .09, (1, 1.51), (1, .5)) * bump(d, pk, 1), 0, .05))  # faint blade ring
        if i in (2, 6): parts.append((norm(whoosh(d * .7, a * 1.8, b * 1.3, a, 3, .5, 3)), d * .25, .4))  # second edge
        if i in (3, 4): parts.append((norm(filt(noise(d), 120, 600) * bump(d, pk, 2)), 0, .6))  # heavy air
        if i in (4, 5): parts = [(x * (1 + .5 * sine(30 + 6 * i, len(x) / SR)[:len(x)]), s, g) for x, s, g in parts]  # flutter
        sfx(f"swing_{i}", mix(*parts))

    # hit: thump pitch/decay, wet band, squelch delay, click band
    for i, (f0, tau, wet, at, sn) in enumerate([(170, .050, 1300, .006, 2600), (140, .060, 900, .014, 3200), (205, .032, 1700, .003, 2000),
                                                (125, .070, 700, .022, 1500), (185, .040, 1100, .030, 2900), (155, .045, 1500, .010, 1100)], 1):
        squelch = svf(noise(.16), sweep(wet * 1.8, wet * .4, .16), 2 + i % 3) * dec(.16, tau * .8, .004)
        squelch *= 1 + .6 * filt(noise(.16), None, 50 + 25 * i) / .06
        parts = [(thump(f0 * 1.4, 55, .18, tau), 0, 1), (norm(squelch), at, (.8, .9, .4, .7, .6, .5)[i - 1]),
                 (norm(nburst(.04, sn, sn * 2.5, .006, .003)), 0, .45), (norm(nburst(.16, 200, 900, tau * .6, .003)), 0, .4)]
        if i in (3, 6): parts.append((norm(sine(f0 * 2.3, .1) * dec(.1, .018, .003)), 0, .35))  # wooden knock
        if i == 5: parts.append((norm(nburst(.05, 500, 2200, .012, .003)), .045, .7))  # double slap
        sfx(f"hit_{i}", sat(mix(*parts), 1.8)[:N(.12 + tau)])

    for i, (f, f0, tail) in enumerate([(1500, 240, .16), (1780, 200, .11), (1260, 290, .13), (2000, 170, .09)], 1):
        parts = [(thump(f0, 50, .3, .075), 0, 1), (norm(nburst(.12, 400 + 80 * i, 4200, .022 + .004 * i, .003)), 0, .7),
                 (ping(f, .35, tail * .6, ((1, 2.76), (1, 1.5, 2.2), (1, 2.32, 3.9), (1, 1.34))[i - 1], (1, .4, .2)), .004 * i, .25),
                 (sine(46 + 3 * i, .3) * dec(.3, .1, .01), 0, .6)]
        if i % 2 == 0: parts.append((norm(nburst(.08, 700, 2000, .02, .003)), .055, .6))
        sfx(f"crit_{i}", verb(sat(mix(*parts), 1.6), .2, .14))

    for i, (a, b) in enumerate([(300, 2600), (380, 3300)], 1):
        d = .55
        y = mix((norm(whoosh(d, a, b, a, 1.4, .25, 1.4)), 0, 1), (norm(whoosh(d, a * 3, b * 2.6, a * 2, 6, .3, 2)), .02, .45),
                (osc(sweep(a * 2.2, a, d)) * bump(d, .2, 2), 0, .25), (thump(130, 60, .2, .05), 0, .5))
        sfx(f"wave_{i}", verb(y, .4, .25))

    d = .9
    fifths = sum(osc(sweep(hz(m) * .94, hz(m) * 1.04, d)) * a for m, a in [(69, 1), (76, .8), (81, .5), (88, .35), (95, .18)])
    fifths *= bump(d, .3, 1.3) * (1 + .25 * sine(11, d))
    y = mix((norm(fifths), 0, .7), (norm(whoosh(d, 500, 5000, 1200, 2, .3, 1.5)), 0, .8),
            (bell(93, .6, .25), .12, .15), (bell(100, .5, .2), .22, .1))
    sfx("moon_slash", verb(y, .8, .35, 7000))

    for i, (a, b) in enumerate([(400, 2400), (500, 3100)], 1):
        d = .3
        flap = 1 + .7 * sine(34 + 6 * i, d)
        y = mix((norm(whoosh(d, a, b, a, 1.0, .35, 1.4) * flap), 0, 1), (norm(filt(noise(d), 150, 700) * bump(d, .3, 2)), 0, .5))
        sfx(f"dash_{i}", y)

    y = mix((thump(160, 70, .2, .05), 0, 1), (norm(nburst(.2, 250, 2200, .04)), 0, .9),
            (norm(nburst(.12, 900, 3500, .025)), .045, .4), (ping(1750, .1, .025, (1, 1.9), (1, .4)), .13, .25))
    sfx("parcel_drop", verb(y, .2, .12))

    for i, (f0, lp) in enumerate([(95, 3200), (80, 2600), (110, 4000)], 1):
        d = .9; t = T(d)
        crack = np.where(rng.random(len(t)) < .004, rng.uniform(-1, 1, len(t)), 0) * np.exp(-t / .3)
        body = svf(noise(d), lp * np.exp(-t / .18) + 150, .7, "lp") * dec(d, .2)
        y = mix((thump(f0 * 2, 34, d, .28), 0, 1), (norm(body), 0, 1), (norm(filt(crack, 700, 7000)), .03, .45),
                (norm(nburst(.05, 1000, 12000, .012)), 0, .7))
        sfx(f"explosion_{i}", verb(sat(y, 2.6), .5, .15, 3000)[:N(.9)])

    for i, gap in enumerate([.07, .11], 1):
        d = .6; t = T(d)
        gate = np.repeat(rng.random(int(d * 90) + 1) ** 3, SR // 90 + 1)[:len(t)]
        buzz = svf(saw(55 * i, d) + noise(d) * 1.5, 2500 + 2000 * gate, 1.2) * gate * np.exp(-t / .16)
        y = mix((norm(nburst(.08, 1500, 14000, .012)), 0, 1), (norm(buzz), .005, .9),
                (norm(nburst(.08, 1500, 14000, .01)), gap, .7), (thump(150, 38, .5, .16), .01, .9))
        sfx(f"lightning_{i}", verb(sat(y, 2), .5, .22, 6000))

    d = 1.2; t = T(d)
    dop = 1 - .12 * np.tanh((t - .6) * 5)  # doppler
    motor = (osc(420 * dop) + .5 * osc(840 * dop) + .25 * osc(1265 * dop)) * bump(d, .5, 2)
    tyre = whoosh(d, 500, 2200, 400, .9, .5, 2)
    def horn(m, du):
        y = np.where((T(du) * hz(m)) % 1 < .5, 1.0, -1.0) + np.where((T(du) * hz(m + 4)) % 1 < .5, 1.0, -1.0)
        return filt(y, 300, 3500) * np.clip(T(du) / .008, 0, 1) * np.clip((du - T(du)) / .02, 0, 1)
    y = mix((norm(motor), 0, .5), (norm(tyre), 0, .7), (norm(horn(76, .11)), .28, .45), (norm(horn(76, .18)), .43, .45))
    sfx("scooter", verb(y[:N(d)], .25, .1))

    for i, (f, f0, tau, ratios) in enumerate([(1180, 300, .045, (1, 1.5, 2.3)), (990, 250, .055, (1, 2.01)),
                                             (1400, 340, .03, (1, 1.34, 1.9)), (840, 220, .06, (1, 1.73, 2.6))], 1):
        y = mix((ping(f, .18, tau, ratios, (1, .4, .2)), 0, .6), (thump(f0, 120, .1, .025), 0, .8),
                (norm(nburst(.05, 700 + 300 * i, 4000, .01, .003)), .004 * i, .35))
        sfx(f"orbit_hit_{i}" if i > 1 else "orbit_hit", y)

    for i, (a, b, tau, sq, crackle) in enumerate([(2200, 240, .06, .5, .3), (1500, 320, .045, .15, .5),
                                                  (2600, 180, .05, .8, .15), (900, 1900, .04, .3, .35)], 1):
        d = .2
        y = osc(sweep(a, b, d)) * dec(d, tau, .004) + sq * sat(osc(sweep(a / 2, b / 2, d)) * 3) * dec(d, tau * .8, .004)
        if i == 3: y *= 1 + .6 * sine(70, d)
        sfx(f"zap_{i}" if i > 1 else "zap", verb(mix((y, 0, 1), (norm(nburst(.09, 1500, 5000, .02, .003)), .006 * i, crackle)), .12, .12))

# ---------- voices (formant-filtered glottal source) ----------
def voice(d, f0curve, formants, breath=.15, jit=.04, growl=0.0, rough=1.8):
    t = T(d); n = len(t)
    pts = np.linspace(0, d, len(f0curve))
    f0 = np.interp(t, pts, f0curve)
    j = filt(rng.standard_normal(n), None, 18); f0 = f0 * (1 + jit * j / (np.std(j) + 1e-9))
    ph = np.cumsum(f0) / SR
    p = ph % 1
    src = np.where(p < .6, .5 - .5 * np.cos(np.pi * p / .6), np.where(p < .75, np.cos(np.pi * (p - .6) / .3), 0.0))
    src = np.diff(src, prepend=src[0]) * 40  # glottal flow derivative
    sh = filt(rng.standard_normal(n), None, 30); src *= 1 + .35 * sh / (np.std(sh) + 1e-9)
    if growl: src *= 1 - growl * (.5 + .5 * np.sin(np.pi * ph))  # subharmonic
    src = src + noise(d) * breath
    out = 0
    for fa, fb, q, g in formants:  # formant glides fa -> fb
        out = out + svf(src, np.linspace(fa, fb, n), q) * g * q
    return sat(norm(out + filt(src, None, 300) * .25), rough)

V = {"a": (750, 1150, 2600), "o": (480, 850, 2500), "u": (330, 700, 2300), "e": (500, 1700, 2500), "uh": (600, 1050, 2400)}
def vow(a, b, s=1.0):
    return [(x * s, y * s, q, g) for x, y, q, g in zip(V[a], V[b], (5, 8, 9), (1, .6, .25))]

def make_voices():
    groans = [(1.1, [95, 130, 105, 70], "u", "a"), (.9, [140, 175, 120, 95], "o", "e"), (1.4, [80, 100, 115, 62], "uh", "o"),
              (.8, [120, 110, 190, 230], "o", "a"),  # questioning "uuh?"
              (1.2, [105, 150, 90, 125, 75], "a", "u"), (1.3, [70, 88, 72, 55], "e", "uh")]
    for i, (d, f, a, b) in enumerate(groans, 1):
        y = voice(d, f, vow(a, b), .12, .05, .25 if i % 2 == 0 else .45)
        wob = 1 + .18 * np.sin(TAU * (5 + i * .6) * T(d))
        sfx(f"zombie_groan_{i}", verb(y * bump(d, .35, .7) * wob, .3, .15))

    deaths = [([180, 150, 60], "a", "u", .42, .2, .3), ([220, 260, 80], "e", "o", .36, .14, .2), ([150, 120, 50], "o", "uh", .5, .27, .5),
              ([240, 170, 70], "a", "o", .32, .12, .1), ([110, 190, 90, 55], "u", "a", .46, .3, .35), ([200, 90, 130, 45], "uh", "e", .4, .18, .55)]
    for i, (f, a, b, d, at, growl) in enumerate(deaths, 1):
        y = mix((voice(d, f, vow(a, b, 1 + .06 * (i % 3 - 1)), .25, .08, growl) * dec(d, d * .42, .015), 0, 1),
                (norm(nburst(.2, 200 + 60 * i, 1600 + 250 * i, .03 + .008 * i, .004)), at, .35),
                (thump(90 + 9 * i, 50, .15, .04), at + .02, .5), d=d + .08)
        sfx(f"zombie_death_{i}", y)

    d = 1.5
    y = voice(d, [70, 115, 105, 80, 55], vow("o", "a", .75), .3, .07, .7, 3) * bump(d, .3, .6)
    sfx("brute_roar", verb(mix((y, 0, 1), (filt(noise(d), 40, 160) * bump(d, .4), 0, 1.5)), .5, .2))

    d = 2.0
    y = mix((voice(d, [55, 95, 130, 100, 75, 42], vow("uh", "a", .65), .35, .07, .75, 3.5), 0, 1),
            (voice(d, [82, 143, 196, 150, 112, 63], vow("o", "e", .8), .25, .1, .4, 3), 0, .45),
            (sine(41, d) * (1 + .5 * sine(23, d)), 0, .3), (filt(noise(d), 150, 2500) * .5, 0, .35))
    sfx("boss_roar", verb(y * bump(d, .25, .6), .9, .3, 3500)[:N(2.1)])

    d = 1.4; t = T(d)
    debris = np.where(rng.random(len(t)) < .003, rng.uniform(-1, 1, len(t)), 0) * np.exp(-t / .35)
    y = mix((thump(130, 28, d, .4), 0, 1), (norm(nburst(d, 40, 500, .25)), 0, .9), (norm(nburst(.15, 500, 6000, .03)), 0, .7),
            (norm(filt(debris, 300, 4000)), .05, .5))
    sfx("boss_slam", verb(sat(y, 2.5), .7, .2, 2500))

    d = 1.3; t = T(d)
    f = sweep(220, 660, d)
    alarm = sum(saw(1, d, 0) * 0 + np.sin(TAU * np.cumsum(f * m) / SR) * a for m, a in [(1, 1), (1.414, .7), (2.0, .35), (3, .2)])
    pulse = .55 + .45 * np.sin(TAU * np.cumsum(sweep(5, 16, d)) / SR)
    y = mix((sat(alarm, 1.5) * pulse * (t / d) ** .8 * np.clip((d - t) / .06, 0, 1), 0, 1),
            (norm(whoosh(d, 200, 3000, 4000, 1.5, .93, 2)), 0, .5), (sine(55, d) * (t / d), 0, .5))
    sfx("boss_warn", verb(norm(y), .4, .2))

    y = mix((norm(svf(noise(.1), sweep(600, 3500, .1), 2) * bump(.1, .7)), 0, .9),
            (norm(svf(noise(.22), sweep(2800, 500, .22), 3) * dec(.22, .08) * (1 + .8 * sine(45, .22))), .08, 1),
            (osc(sweep(520, 140, .2)) * dec(.2, .06), .08, .35))
    sfx("spit", y)

    for i, (f, br) in enumerate([(150, 1100), (125, 850)], 1):
        breath = svf(noise(.28), sweep(br * 1.3, br * .7, .28), 2.5) * bump(.28, .2, 1.3)
        y = mix((thump(f, 52, .2, .06), 0, 1), (norm(nburst(.1, 300, 3000, .02)), 0, .7),
                (norm(filt(breath, 300, 2200)), .04, .45))
        sfx(f"player_hurt_{i}", sat(y, 1.5))

    b = np.zeros((2, N(1.0)))
    for s, g, f in [(0.02, 1, 62), (.27, .65, 52)]:
        put(b, filt(thump(f * 1.5, f * .7, .3, .07), None, 220), s, g)
    save("low_hp", norm(b[0] - b[0].mean(), db(-6)))

# ---------- pickups / UI / jingles ----------
def notes(seq, inst=bell, d=.6, tau=.25, gain=1.0):
    return [(inst(m, d, tau), s, gain) for m, s in seq]

def brass(m, d):
    t = T(d)
    y = sum(saw(hz(m) * k * (1 + .004 * np.sin(TAU * 5 * t)).mean(), d, rng.random()) for k in (.996, 1.004))
    y = svf(y, 500 + 2800 * np.minimum(1, t / .05) * np.exp(-t / .9), .9, "lp")
    return y * np.minimum(1, t / .02) * np.clip((d - t) / .12, 0, 1) * .5

def make_ui():
    sfx("xp_1", (osc(sweep(1760, 1900, .07)) + .35 * sine(3520, .07) + .15 * sine(5290, .07)) * dec(.07, .022, .002))
    sfx("pickup_big", verb(mix(*notes([(76, 0), (83, .06), (88, .12)], d=.4, tau=.15),
                               (norm(whoosh(.3, 800, 5000, 3000)), 0, .2)), .4, .25, 8000))
    sfx("heal", verb(mix((pad([69, 73, 76], .8, 3000, .2), 0, 1.4), *notes([(81, .05), (85, .17), (88, .29), (93, .41)], gain=.3)),
                     .6, .35, 8000))
    arp = [69, 72, 76, 81, 84, 88, 93]
    y = mix(*notes([(m, i * .07) for i, m in enumerate(arp)], gain=.6), (pad([69, 76, 81, 85], .75, 4000, .1), .45, .9),
            *notes([(97, .52), (100, .6), (105, .68)], gain=.18), (norm(whoosh(.6, 1000, 9000, 6000, 2, .8)), 0, .15))
    sfx("level_up", verb(y, .6, .3, 9000)[:N(1.3)])
    sfx("card_hover", norm(nburst(.07, 2000, 7000, .012, .004)) * .5 + sine(1100, .07) * dec(.07, .015, .004) * .5)
    sfx("card_pick", verb(mix((norm(nburst(.08, 900, 6000, .018)), 0, .7), *notes([(81, .02), (88, .08)], d=.35, tau=.12, gain=.6)), .3, .2))

    anvil = ping(620, .9, .28, (1, 2.32, 3.9, 6.1, 8.4), (1, .8, .55, .35, .2))
    y = mix((anvil, 0, .55), (thump(200, 80, .2, .04), 0, .8), (norm(nburst(.05, 2000, 12000, .008)), 0, .8),
            *notes([(93, .28), (97, .37), (100, .46), (105, .56), (109, .66)], d=.5, tau=.2, gain=.2),
            (norm(filt(noise(.9), 6000, None) * bump(.9, .4)), .25, .12))
    sfx("forge", verb(y, .7, .25, 8000)[:N(1.3)])
    y = mix((pad([64, 71, 76, 79], 1.0, 2500, .15), 0, 1.3), *notes([(88, .08), (83, .2), (91, .32), (95, .44), (100, .56)], gain=.3),
            (sine(82.4, .8) * dec(.8, .3, .05), 0, .4))
    sfx("rare_card", verb(y, .8, .35, 8000)[:N(1.4)])
    sfx("ui_click", sine(1500, .05) * dec(.05, .01) + norm(nburst(.05, 2500, 8000, .004)) * .4)
    sfx("ui_back", osc(sweep(900, 520, .09)) * dec(.09, .03, .003))
    sfx("stamina_empty", mix((filt(osc(sweep(330, 180, .12)) + .4 * osc(sweep(660, 360, .12)), None, 1500) * dec(.12, .05), 0, 1),
                             (osc(sweep(250, 130, .16)) * dec(.16, .06), .11, .9),
                             (norm(nburst(.2, 400, 1600, .07, .04)), .05, .25)))
    # step: grain band, heel weight, toe delay, scuff
    for i, (lo, hi, heel, toe, scuff) in enumerate([(900, 4000, 220, .03, 0), (600, 2600, 170, .045, .3), (1300, 4800, 250, .022, 0),
                                                    (400, 1800, 150, .055, 0), (800, 3400, 200, .038, .6), (1100, 3000, 130, .015, .15)], 1):
        parts = [(norm(nburst(.03, lo, hi, .006, .003)), 0, .8), (thump(heel, heel / 2, .06, .012), 0, .8),
                 (norm(nburst(.08, lo / 2, hi * .7, .016, .004)), toe, .25 + .05 * i)]
        if scuff: parts.append((norm(filt(noise(.09), lo, hi) * bump(.09, .4)), .01, scuff * .4))
        sfx(f"step_{i}", mix(*parts))

    y = mix((bell(76, .7, .3), 0, 1), (bell(72, .9, .4), .28, 1))
    sfx("quest_start", verb(y, .4, .2))
    mel = [(76, 0, .14), (79, .14, .14), (81, .28, .24), (79, .52, .12), (84, .66, .5)]
    y = mix(*[(bell(m, ln + .2, .25), s, .8) for m, s, ln in mel], *[(brass(m - 12, ln), s, .35) for m, s, ln in mel],
            (bass(45, .25), 0, .5), (bass(48, .5), .66, .5), (brass(64, .5), .66, .25), (brass(67, .5), .66, .25),
            (hat(.04), .14, .2), (hat(.04), .52, .2), (snare(), .66, .2))
    sfx("quest_done", verb(y, .35, .18)[:N(1.35)])

    part = []
    for m, s, ln in [(69, 0, .22), (69, .25, .22), (69, .5, .22), (76, .75, .7), (74, 1.5, .25), (76, 1.75, .25),
                     (77, 2.0, .5), (79, 2.5, .5), (81, 3.0, 1.8)]:
        part += [(brass(m, ln), s, .8), (brass(m - 12, ln), s, .35), (bell(m + 12, ln + .2, .3), s, .15)]
    for ch, s, ln in [([57, 61, 64], .75, .7), ([62, 65, 69], 2.0, .5), ([59, 62, 67], 2.5, .5), ([57, 61, 64, 69], 3.0, 1.8)]:
        part += [(brass(m, ln), s, .25) for m in ch] + [(bass(ch[0] - 24, ln), s, .7), (kick(), s, .8), (snare(), s, .3)]
    part += [(snare(), 2.75 + i * .0625, .1 + i * .08) for i in range(4)]
    part += [(nburst(2.0, 4000, 14000, .6), 3.0, .3)]
    part += notes([(93, 3.3), (97, 3.45), (100, 3.6), (105, 3.75)], gain=.15)
    sfx("win", verb(mix(*part), .8, .22, 7000)[:N(5.0)])

    part = []
    for m, s, ln in [(69, 0, .5), (68, .55, .5), (67, 1.1, .5), (66, 1.65, 1.9)]:  # "wah wah wah waaah"
        d = ln; t = T(d)
        f = hz(m - 12) * (1 + (.025 * np.sin(TAU * 5.5 * t) if ln > 1 else 0) - .03 * (t / d) ** 3)
        ph = np.cumsum(f) / SR
        src = 2 * (ph % 1) - 1
        fc = 350 + 1300 * np.sin(np.pi * np.clip(t / min(d, .5), 0, 1)) ** 2 + (300 * np.sin(TAU * 2.8 * t) ** 2 if ln > 1 else 0)
        y = svf(src, fc, 2.5, "lp") * np.minimum(1, t / .03) * np.clip((d - t) / .15, 0, 1)
        part.append((y, s, .8))
    part += [(rhodes(m, 1.7, .7), 1.65, .25) for m in (57, 60, 63)]
    part += [(bass(33, .6), 1.65, .35), (bell(81, .8, .3), 3.3, .2), (bell(76, .8, .3), 3.55, .15), (kick(80), 3.3, .4)]
    y = verb(mix(*part), .7, .2)
    sfx("lose", np.pad(y, (0, max(0, N(4.0) - len(y))))[:N(4.0)])

# ---------- ambience ----------
def cnoise(n, lo=None, hi=None, order=2):  # periodic noise, loops with no seam
    y = filt(rng.standard_normal(n), lo, hi, order, circular=True)
    return y / np.std(y)

def make_ambience():
    d = 24.0; n = N(d); t = np.arange(n) / SR
    cyc = lambda k, ph=0.0: np.sin(TAU * k * t / d + ph)  # k cycles per loop
    buf = np.zeros((2, n))
    for c in (0, 1):
        traffic = cnoise(n, 30, 140) * (1 + .35 * cyc(2, c) + .2 * cyc(5, 2 + c))
        wind = (cnoise(n, 250, 650) * (.55 + .45 * cyc(3, c * 1.7)) + cnoise(n, 700, 1500) * (.3 + .3 * cyc(4, 1 + c)) ** 2 * .7)
        hum = sum(np.sin(TAU * f * t + c) * a for f, a in [(100, 1), (200, .5), (300, .25), (1200, .03)]) * (1 + .15 * cyc(31))
        buf[c] = traffic * .10 + wind * .035 + hum * .007 + cnoise(n, 3000, 9000) * .002
    ev = np.zeros((2, n))
    for s, pan in [(3.5, -.6), (15.0, .5)]:  # passing cars
        du = 5.0
        put(ev, filt(noise(du), 80, 800) * bump(du, .5, 3), s, .09, pan)
    du = 8.0; st = T(du)
    f = 620 + 180 * np.sin(TAU * st / 2.6)  # far siren
    put(ev, filt(osc(f) + .2 * osc(2 * f), 300, 1500) * bump(du, .5, 2), 7.0, .02, .7)
    def meow():
        du = .7
        return voice(du, [480, 700, 620, 430], [(700, 1200, 6, 1), (2400, 1500, 8, .6)], .02, .01, 0, 1.2) * bump(du, .35, 1.2)
    put(ev, filt(meow(), 300, 3000), 11.3, .03, -.7)
    def woof():
        du = .16
        return voice(du, [300, 420, 220], vow("o", "a", 1.1), .4, .05, .2, 2) * dec(du, .06, .012)
    for s, g in [(19.4, 1), (19.75, .8), (20.5, .6)]:
        put(ev, filt(woof(), 200, 1800), s, .045 * g, .35)
    for s in (1.7, 9.2, 17.6, 17.75):  # neon flicker
        put(ev, filt(saw(100, .09) * (rng.random(N(.09)) < .5), 1500, 7000) * bump(.09), s, .012, -.3)
    buf += loop_verb(ev, 2.0, .8, 2500)
    master("ambience_night", buf, -29, -4)

# ---------- music (A minor) ----------
CH = {"Am9": (33, [60, 64, 67, 71]), "Fmaj7": (29, [57, 60, 64, 69]), "Dm9": (38, [60, 64, 65, 69]),
      "E7": (28, [56, 62, 65, 71]), "Cmaj7": (36, [59, 64, 67, 72]), "G6": (31, [59, 62, 64, 67])}

class Song:
    def __init__(self, bpm, bars):
        self.beat = 60 / bpm; self.n = N(bars * 4 * self.beat)
        self.drums, self.low, self.keys, self.top = (np.zeros((2, self.n)) for _ in range(4))
        self.cache = {}
    def at(self, bar, beat): return (bar * 4 + beat) * self.beat
    def c(self, key, fn):
        if key not in self.cache: self.cache[key] = fn()
        return self.cache[key]
    def duck(self, buf, times, depth=.45):  # sidechain pump under the kick
        env = np.ones(self.n); h = 1 - depth * np.exp(-T(.3) / .09)
        h[:N(.004)] = np.linspace(1, h[N(.004)], N(.004))
        for s in times:
            idx = (np.arange(len(h)) + N(s)) % self.n
            env[idx] = np.minimum(env[idx], h)
        return buf * env

def make_run():
    s = Song(112, 40); b = s.beat; kicks = []
    prog = ["Am9", "Fmaj7", "Dm9", "E7"]; bprog = ["Fmaj7", "G6", "Am9", "Am9"]
    hook = [(0, 76, .75), (.75, 74, .25), (1, 72, .5), (2.5, 69, .5), (3, 72, 1)]
    hook2 = [(0, 74, .75), (.75, 76, .25), (1, 77, .75), (2, 76, .5), (2.5, 71, 1.5)]
    for bar in range(40):
        sec = "intro" if bar < 4 else "a" if bar < 12 else "b" if bar < 20 else "a2" if bar < 28 else "c" if bar < 32 else "a"
        root, chord = CH[(bprog if sec == "b" else prog)[bar % 4]]
        sw = .06  # swing on offbeats
        # keys: lazy syncopated Rhodes
        for beat, ln, v in [(0, 1.4, .9), (1.5 + sw, .5, .6), (2.5 + sw, 1.3, .75)]:
            for i, m in enumerate(chord):
                put(s.keys, s.c(("r", m, ln, v), lambda: rhodes(m, ln * b, v)), s.at(bar, beat) + i * .008, .16, -.4 + i * .27)
        # drums
        kp = [0, 1.75, 2.5 + sw] if bar % 2 == 0 else [0, .75 + sw, 2.5 + sw, 3.75]
        if bar < 2: kp = [0, 2.5]
        if sec == "c": kp = [0]
        for k in kp:
            put(s.drums, s.c("k", kick), s.at(bar, k), .75); kicks.append(s.at(bar, k))
        if bar >= 2:
            for k in (1, 3): put(s.drums, s.c("s", snare), s.at(bar, k) + .012, .4)
        for e in range(8):
            off = sw if e % 2 else 0
            put(s.drums, hat(.018), s.at(bar, e / 2 + off), (.10 if e % 2 else .16) * rng.uniform(.75, 1.1), .25)
        if sec in ("b", "a2"):
            for e in range(16):
                if e % 2: put(s.drums, hat(.01), s.at(bar, e / 4), .06, -.35)
        if bar % 4 == 3:
            put(s.drums, hat(.12), s.at(bar, 3.5 + sw), .16, .3)
            put(s.drums, s.c("s", snare), s.at(bar, 3.75), .16)
        # bass: synth-funk line
        if bar >= 2:
            line = [(0, 0, .65), (.75 + sw, 0, .2), (1.5 + sw, 12, .3), (2, 10, .4), (2.5 + sw, 7, .6), (3.5 + sw, 3 if root in (33, 38) else 5, .4)]
            if bar % 2: line = [(0, 0, .9), (1.5 + sw, 0, .25), (2, 7, .3), (2.75, 12, .2), (3, 10, .3), (3.5 + sw, -1, .4)]
            for beat, iv, ln in line:
                m = root + iv
                put(s.low, s.c(("b", m, ln), lambda: bass(m, ln * b)), s.at(bar, beat), .42)
        if sec == "b":
            put(s.keys, pad([m - 0 for m in chord], 4 * b, 1100, .5), s.at(bar, 0), .14)
        # hook
        if sec in ("a", "a2") and bar % 4 in (0, 2):
            for beat, m, ln in (hook if bar % 4 == 0 else hook2):
                put(s.top, lead(m, ln * b * .95, 2000), s.at(bar, beat), .11, .1)
        if sec in ("b", "c"):
            for beat, m in [(0, chord[2] + 12), (.75, chord[3] + 12), (1.5, chord[1] + 12), (3, chord[3] + 12)]:
                put(s.top, bell(m, .7, .25), s.at(bar, beat), .09, .5 if beat % 1 else -.5)
    echo = sum(np.roll(s.top, N(b * .75 * k), axis=1) * .38 ** k for k in (1, 2, 3))
    mixb = s.duck(s.keys, kicks) + s.duck(s.low, kicks, .35) + s.top + echo[::-1]
    out = s.drums + loop_verb(mixb, 1.4, .22) + loop_verb(s.drums, .4, .06) - s.drums
    # lo-fi dust
    crackle = np.where(rng.random(s.n) < .0004, rng.uniform(-1, 1, s.n), 0)
    out += filt(crackle, 1000, 6000, circular=True) * .08 + cnoise(s.n, 2000, 8000) * .0012
    master("music_run", sat(out * .8, 1.3), -19.7)

def make_boss():
    s = Song(136, 20); b = s.beat; kicks = []
    prog = ["Am9", "Am9", "Fmaj7", "E7"]
    for bar in range(20):
        root, chord = CH[prog[bar % 4]]
        sec = (bar // 4) % 5
        for k in [0, 1, 2, 3] + ([3.5] if bar % 2 else []):
            put(s.drums, s.c("k", lambda: kick(130, .18)), s.at(bar, k), .8); kicks.append(s.at(bar, k))
        for k in (1, 3): put(s.drums, s.c("s", snare), s.at(bar, k), .55)
        for e in range(16):
            put(s.drums, hat(.012), s.at(bar, e / 4), .16 if e % 4 == 2 else .07, .25)
        if bar % 4 == 3:
            for i in range(8):
                put(s.drums, s.c("s", snare), s.at(bar, 2 + i * .25), .12 + i * .045, -.2 + i * .06)
            for i, f in enumerate([180, 150, 120, 95]):
                put(s.drums, thump(f * 1.4, f * .7, .3, .1), s.at(bar, 3 + i * .25), .4, -.5 + i * .33)
        if bar % 4 == 0: put(s.drums, nburst(1.6, 3000, 13000, .45), s.at(bar, 0), .2)
        for e in range(8):
            iv = [0, 0, 12, 0, 0, 13 if bar % 4 == 3 else 10, 0, 7][e]
            m = root + iv
            put(s.low, s.c(("b", m), lambda: sat(bass(m, .46 * b, 1800), 2.2)), s.at(bar, e / 2), .45)
        stabs = [(0, .5), (.75, .4), (2.5, .6)] if bar % 2 == 0 else [(.5, .4), (1.5, .4), (2.75, .8)]
        for beat, ln in stabs:
            put(s.keys, pad(chord, ln * b, 2800, .01), s.at(bar, beat), .45, -.25)
            for i, m in enumerate(chord):
                put(s.keys, s.c(("r", m, ln), lambda: rhodes(m, ln * b, 1.3)), s.at(bar, beat), .12, -.3 + i * .25)
        if sec in (1, 3, 4):
            arp = [chord[i] + 12 for i in (0, 1, 2, 3, 2, 1)]
            for e in range(16):
                m = arp[e % 6]
                put(s.top, s.c(("a", m), lambda: lead(m, .22 * b, 2600)), s.at(bar, e / 4), .06, .45 * np.sin(e))
        if sec in (2, 4):
            mel = [(0, 69, 1.5), (1.5, 72, .5), (2, 71, 2)] if bar % 2 == 0 else [(0, 76, 1), (1, 75, 1), (2, 72, .5), (2.5, 68, 1.5)]
            for beat, m, ln in mel:
                put(s.top, sat(lead(m, ln * b, 2200) * 1.5, 2), s.at(bar, beat), .09)
        put(s.low, pad([root + 12, root + 19], 4 * b, 500, .05), s.at(bar, 0), .3)
    mixb = s.duck(s.keys, kicks, .55) + s.duck(s.low, kicks, .55) + s.duck(s.top, kicks, .25)
    out = loop_verb(mixb, 1.0, .2) + loop_verb(s.drums, .6, .1)
    master("music_boss", sat(out * .85, 1.7), -19.0)

def make_menu():
    s = Song(72, 9); b = s.beat
    prog = ["Am9", "Fmaj7", "Cmaj7", "G6", "Am9", "Fmaj7", "Dm9", "E7", "E7"]
    mel = [(0, 76), (2.5, 72), (4, 69), (8, 71), (9.5, 72), (11, 67), (12, 74), (16, 76), (17, 79), (18.5, 76),
           (20, 72), (24, 77), (25.5, 76), (26, 74), (28, 71), (32, 68), (34, 71)]
    for bar, name in enumerate(prog):
        root, chord = CH[name]
        put(s.keys, pad(chord, 4 * b + .8, 900, .9), s.at(bar, 0) - .4, .28)
        for i, m in enumerate(chord):
            put(s.keys, rhodes(m, 3.6 * b, .55), s.at(bar, 0) + i * .06, .13, -.45 + i * .3)
        put(s.low, filt(bass(root + 12 if root < 31 else root, 3.5 * b, 250), None, 500), s.at(bar, 0), .25)
        if bar >= 1:
            put(s.drums, filt(kick(80, .12), None, 500), s.at(bar, 0), .22)
            for e in range(8):
                put(s.drums, hat(.015), s.at(bar, e / 2 + (.07 if e % 2 else 0)), .025 if e % 2 else .04, .35)
    for beat, m in mel:
        put(s.top, bell(m, 1.8, .7), beat * b, .12, .35 * np.sin(beat))
    echo = sum(np.roll(s.top, N(b * .75 * k), axis=1) * .4 ** k for k in (1, 2, 3))
    out = s.drums + loop_verb(s.keys + s.low + s.top + echo[::-1], 2.6, .4) + cnoise(s.n, 300, 900) * .004
    master("music_menu", out, -19.7)

# ---------- verify ----------
NAMES = ([f"{a}_{i}" for a, k in [("swing", 6), ("hit", 6), ("crit", 4), ("wave", 2), ("dash", 2), ("explosion", 3),
          ("lightning", 2), ("zombie_groan", 6), ("zombie_death", 6), ("player_hurt", 2), ("step", 6)] for i in range(1, k + 1)]
         + ("moon_slash parcel_drop scooter orbit_hit orbit_hit_2 orbit_hit_3 orbit_hit_4 zap zap_2 zap_3 zap_4 brute_roar boss_roar boss_slam boss_warn spit low_hp xp_1 pickup_big "
            "heal level_up card_hover card_pick forge rare_card ui_click ui_back stamina_empty quest_start quest_done win lose "
            "ambience_night music_run music_boss music_menu").split())

def read(name):
    with wave.open(os.path.join(OUT, name + ".wav")) as w:
        assert w.getframerate() == SR and w.getsampwidth() == 2
        ch = w.getnchannels()
        return np.frombuffer(w.readframes(w.getnframes()), "<i2").reshape(-1, ch).T / 32768

def spectrogram(name, folder):
    x = read(name).mean(axis=0); size = 2048
    hop = max(64, len(x) // 1000)
    x = np.pad(x, (size // 2, size))
    fr = np.stack([x[i:i + size] * np.hanning(size) for i in range(0, len(x) - size, hop)])
    S = 20 * np.log10(np.abs(np.fft.rfft(fr)) / (size / 4) + 1e-6)
    H = 400
    bins = np.clip((40 * (18000 / 40) ** (np.arange(H)[::-1] / H) / (SR / size)).astype(int), 0, size // 2)
    img = (np.clip((S[:, bins].T + 90) / 80, 0, 1))
    rgb = (np.stack([np.clip(img * 1.8, 0, 1), np.clip(img * 1.8 - .7, 0, 1), np.clip(.5 * np.sin(img * np.pi) + img ** 4, 0, 1)], -1) * 255).astype(np.uint8)
    h, w, _ = rgb.shape
    chunk = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    png = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
           + chunk(b"IDAT", zlib.compress(b"".join(b"\0" + r.tobytes() for r in rgb))) + chunk(b"IEND", b""))
    open(os.path.join(folder, name + ".png"), "wb").write(png)

def verify():
    total = 0; bad = []
    print(f"{'name':18}{'ch':>3}{'sec':>7}{'peak':>7}{'rms':>7}{'dc':>9}{'seam':>7}")
    for n in NAMES:
        p = os.path.join(OUT, n + ".wav")
        if not os.path.exists(p): bad.append(n + " missing"); continue
        total += os.path.getsize(p); x = read(n)
        peak = 20 * np.log10(np.abs(x).max() + 1e-9); rms = 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-9)
        dc = np.abs(x.mean(axis=1)).max(); seam = ""
        if n in LOOPS:
            # seam step relative to the 99.9th percentile of ordinary sample steps
            r = np.abs(x[:, 0] - x[:, -1]).max() / (np.percentile(np.abs(np.diff(x)), 99.9) + 2 / 32768)
            seam = f"{r:.2f}"
            if r > 1: bad.append(n + " seam")
        elif np.abs(x[:, [0, -1]]).max() > .002: bad.append(n + " click")
        if not np.isfinite(x).all() or np.abs(x).max() >= .999: bad.append(n + " clip")
        if peak < -24 or dc > .002: bad.append(n + " level/dc")
        print(f"{n:18}{x.shape[0]:3}{x.shape[1] / SR:7.2f}{peak:7.1f}{rms:7.1f}{dc:9.5f}{seam:>7}")
    print(f"files {len(NAMES)}  total {total / 1e6:.1f} MB  problems: {bad or 'none'}")
    d = os.environ.get("SPEC_DIR")
    if d:
        os.makedirs(d, exist_ok=True)
        for n in ["swing_1", "hit_1", "explosion_1", "zombie_groan_1", "boss_roar", "moon_slash", "win", "ambience_night", "music_run", "music_boss"]:
            spectrogram(n, d)
    assert not bad, bad

if __name__ == "__main__": make_sfx(); make_voices(); make_ui(); make_ambience(); make_run(); make_boss(); make_menu(); verify()

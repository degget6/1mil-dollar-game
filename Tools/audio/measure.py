# Measures the game audio without playing it (numpy only). Run:
#   /Applications/Blender.app/Contents/MacOS/Blender -b -P measure.py -- [folder]
# Game loudness = file loudness + call volume * slider defaults. Positional sounds are at distance 0.
import os, re, sys, wave
import numpy as np

SFX, MUSIC = .9, .7
# call volume per base name, copied from FxView.cs / Hud.cs / Ui.cs / Game.cs (loudest call wins)
VOL = dict(swing=.75, hit=.45, crit=.6, zombie_death=.5, player_hurt=.9, dash=.8, stamina_empty=.6, xp=.32, heal=.8,
    pickup_big=.8, level_up=.8, forge=.9, parcel_drop=.6, explosion=.85, lightning=.6, wave=.5, moon_slash=.7, zap=.28,
    scooter=.55, orbit_hit=.25, spit=.5, boss_warn=.8, boss_slam=1, boss_roar=1, brute_roar=.9, quest_start=.7,
    quest_done=.9, step=.3, zombie_groan=.55, ui_click=.7, ui_back=.7, card_hover=.35, card_pick=.8, rare_card=.7,
    win=.9, lose=.9, jump=.5, jump_double=.6, land=.5, land_heavy=.8, gust=.6, tornado=.55, hurricane=.9, guard_hit=.45, guard_break=.7, charge_warn=.7)
MIX = {"ambience_night": .8 * SFX, "low_hp": .8 * SFX, **{f"music_{k}": .55 * MUSIC for k in ("run", "boss", "menu", "old", "cyber")}}
LOOPS = set(MIX)
CATS = [("top", "player_hurt boss_slam boss_roar boss_warn brute_roar level_up"),
    ("combat", "swing hit crit orbit_hit zap"), ("frequent", "xp_ step zombie_groan zombie_death"),
    ("ui", "ui_click ui_back card_hover card_pick stamina_empty"),
    ("bed", "music_run music_boss music_menu ambience_night"), ("other", "")]

def base(n): return re.sub(r"_\d+$", "", n)
def cat(n):
    for c, names in CATS:
        if base(n) in names.split() or base(n) + "_" in names.split(): return c
    return "other"
def dbv(v): return 20 * np.log10(max(float(v), 1e-9))

def load(p):
    with wave.open(p) as w:
        x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32767
        return x.reshape(-1, w.getnchannels()).T, w.getframerate()

def kweight(x, sr):  # BS.1770 pre-filter response applied in the frequency domain
    n = x.shape[1] + sr // 10
    z = np.exp(-2j * np.pi * np.fft.rfftfreq(n, 1 / sr) / 48000)
    z = np.where(np.fft.rfftfreq(n, 1 / sr) < 24000, z, -1)
    H = 1
    for b, a in [((1.53512485958697, -2.69169618940638, 1.19839281085285), (1, -1.69065929318241, .73248077421585)),
                 ((1, -2, 1), (1, -1.99004745483398, .99007225036621))]:
        H = H * np.polyval(b[::-1], z) / np.polyval(a[::-1], z)
    return np.fft.irfft(np.fft.rfft(x, n) * H, n)[:, :x.shape[1]]

def loudness(x, sr, short):
    y = kweight(x, sr); win, hop = int(.4 * sr), int(.1 * sr)
    if y.shape[1] < win: y = np.pad(y, ((0, 0), (0, win - y.shape[1])))
    c = np.concatenate([[0], np.cumsum((y ** 2).sum(0))])
    p = np.array([(c[i + win] - c[i]) / win for i in range(0, y.shape[1] - win + 1, hop)])
    lu = lambda v: -.691 + 10 * np.log10(v + 1e-12)
    if short: return lu(p.max())
    p = p[lu(p) > -70]; p = p[lu(p) > lu(p.mean()) - 10]
    return lu(p.mean())

def true_peak(x):  # 4x FFT oversampling
    return max(np.abs(np.fft.irfft(np.fft.rfft(np.pad(c, (0, 64))), 4 * (len(c) + 64)) * 4).max() for c in x)

def measure(path):
    name = os.path.basename(path)[:-4]; x, sr = load(path); a = np.abs(x); mono = x.mean(0)
    P = (np.abs(np.fft.rfft(x)) ** 2).sum(0); f = np.fft.rfftfreq(x.shape[1], 1 / sr); tot = P.sum() + 1e-20
    full = a.max(0) >= .9999
    lufs = loudness(x, sr, x.shape[1] < 3 * sr)
    seam = np.abs(x[:, 0] - x[:, -1]).max() / (np.percentile(np.abs(np.diff(x)), 99.9) + 1e-9)
    # attack: time for the 1 ms envelope to go from the start to half of the peak
    w = max(1, sr // 1000); env = np.sqrt(np.convolve(mono ** 2, np.ones(w) / w, "same"))
    vol = VOL.get(base(name), MIX.get(name, 1) / SFX) * SFX if name not in MIX else MIX[name]
    return dict(name=name, dur=x.shape[1] / sr, peak=dbv(a.max()), tp=dbv(true_peak(x)),
        clip=int((full[2:] & full[1:-1] & full[:-2]).sum()), lufs=lufs, game=lufs + dbv(vol),
        crest=dbv(a.max() / (np.sqrt(np.mean(x ** 2)) + 1e-12)), cent=(f * P).sum() / tot,
        harsh=100 * P[(f >= 2000) & (f < 5000)].sum() / tot, air=100 * P[f >= 8000].sum() / tot,
        dc=abs(x.mean()), first=a[:, 0].max(), last=a[:, -1].max(), seam=seam if name in LOOPS else 0,
        attack=1000 * np.argmax(env >= env.max() * .5) / sr)

def similarity(a, b):  # (waveform cross-correlation peak, spectrogram correlation), 1 = same
    n = max(len(a), len(b)); a, b = (np.pad(v, (0, n - len(v))) for v in (a, b))
    wav = np.abs(np.fft.irfft(np.fft.rfft(a, 2 * n) * np.conj(np.fft.rfft(b, 2 * n)))).max()
    wav /= np.linalg.norm(a) * np.linalg.norm(b) + 1e-12
    def spec(v):
        v = np.pad(v, (0, max(0, 1024 - len(v))))
        S = np.array([np.abs(np.fft.rfft(v[i:i + 1024] * np.hanning(1024))) ** 2 for i in range(0, len(v) - 1023, 512)])
        edges = np.unique(np.geomspace(2, 513, 25).astype(int))
        S = np.log10(np.add.reduceat(S, edges[:-1], axis=1) + 1e-3)
        return (S - S.mean()).ravel()
    A, B = spec(a), spec(b)
    return wav, float(A @ B / (np.linalg.norm(A) * np.linalg.norm(B) + 1e-12))

def main(folder):
    files = sorted(f for f in os.listdir(folder) if f.endswith(".wav"))
    R = [measure(os.path.join(folder, f)) for f in files]
    cols = "dur peak tp clip lufs game crest cent harsh air dc first last seam attack".split()
    print("name".ljust(18) + "".join(c.rjust(7) for c in cols))
    for r in R:
        print(r["name"].ljust(18) + "".join(f"{r[c]:7.3f}" if c in ("dc", "first", "last") else f"{r[c]:7.1f}" if c != "cent" else f"{r[c]:7.0f}" for c in cols))
    print("\ncategory: files, game loudness min/mean/max, harsh % mean, >8k % mean, attack ms mean, dur mean")
    for c, _ in CATS:
        g = [r for r in R if cat(r["name"]) == c]
        if g:
            m = lambda k: np.mean([r[k] for r in g])
            print(f"{c:9}{len(g):3}  {min(r['game'] for r in g):6.1f} {m('game'):6.1f} {max(r['game'] for r in g):6.1f}  harsh {m('harsh'):4.1f}  air {m('air'):4.1f}  attack {m('attack'):5.1f}  dur {m('dur'):.2f}")
    print("\nvariants: count, max waveform / spectrogram similarity")
    groups = {}
    for f in files: groups.setdefault(base(f[:-4]), []).append(load(os.path.join(folder, f))[0].mean(0))
    for k, v in groups.items():
        if len(v) > 1:
            s = [similarity(v[i], v[j]) for i in range(len(v)) for j in range(i)]
            print(f"{k:14}{len(v):2}  {max(p[0] for p in s):.2f} / {max(p[1] for p in s):.2f}")
    bad = [r["name"] for r in R if r["tp"] > -1 or r["clip"] or r["dc"] > .002 or (r["name"] not in LOOPS and max(r["first"], r["last"]) > .01) or r["seam"] > 1]
    print(f"\nfiles {len(files)}, folder {sum(os.path.getsize(os.path.join(folder, f)) for f in files) / 1e6:.2f} MB, failing {bad or 'none'}")

def selftest():
    sr = 48000; s = np.sin(2 * np.pi * 997 * np.arange(sr * 4) / sr)[None]
    assert abs(loudness(s, sr, False) + 3.01) < .1, loudness(s, sr, False)  # BS.1770 reference tone
    assert abs(dbv(true_peak(s))) < .1 and similarity(s[0, :4000], s[0, :4000])[0] > .99

here = os.path.dirname(os.path.abspath(__file__))
if __name__ == "__main__":
    selftest()
    main(sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(here, "../../Assets/Resources/Audio"))

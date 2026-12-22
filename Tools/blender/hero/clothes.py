"""Garments: draped over the anatomy, cut along clean curves, then folded. Fields live in base coordinates (b)."""
from figure import *
from props import *
from body import _F as FINGERS
class Part:
    """v0/n0: smooth cloth, v: with the big folds. b: base coordinates for painting. W: weights or a bone name. pid: panel per face (UV seams)."""
    def __init__(s, name, v, f, b=None, W=None, pid=None, uv=None, fold=None, kind='cloth', cull=True):
        s.name = name; s.v0 = np.asarray(v, float); s.f = np.asarray(f); s.b = s.v0.copy() if b is None else b; s.W = W; s.pid = np.zeros(len(s.f), int) if pid is None else pid; s.uv = uv; s.fold = fold; s.kind = kind
        s.n0 = normals(s.v0, s.f); s.v = s.v0 + s.n0 * fold(s.v0)[:, None] if fold else s.v0
def drape(B, keep, off, rounds=14, it=8, k=.5, ease=None):
    """Cloth over the kept faces: smoothed again and again, but never closer to the body than `off`."""
    v, f, b, n, W = sub(B.v, B.f, keep, B.b, B.n, B.W); x = v + n * off; pin = np.ones(len(v)); pin[[i for l in border(f) for i in l]] = 0      # open ends must not creep
    for _ in range(rounds): x = smooth(x, f, it, k, pin); x += n * np.maximum(off - ((x - v) * n).sum(1), 0)[:, None]
    if ease is not None: x = x + normals(x, f) * ease(b)[:, None]
    return x, f, b, smooth(W, f, 12), B.t[keep]
def rim(v, f, t, *more, pid=None, depth=3):
    """Gives an open sheet a turned-in edge: a lining `t` behind it, as deep as `depth` rows of faces."""
    n = normals(v, f); L = border(f); ed = {(a, b) for l in L for a, b in zip(l, l[1:] + l[:1])}; hot = {a for a, _ in ed}; near = np.zeros(len(f), bool)
    for _ in range(depth): near = np.isin(f, list(hot)).any(1); hot |= set(f[near].ravel().tolist())
    N = len(v); q = f[near][:, ::-1] + N; e = np.array([(b, a, a + N, b + N) for a, b in ed]); F = np.vstack([f, q, e]); V_ = np.vstack([v, v - n * t]); P = None if pid is None else np.r_[pid, pid[near] + 100, np.full(len(e), 200)]
    r = sub(V_, F, slice(None), *[np.concatenate([m, m]) for m in more]); return r if pid is None else (*r, P)
def sew(B, P, bone=None):
    """Weights for loose pieces: from the nearest cloth or skin, or one bone."""
    if bone: W = np.zeros((len(P.v0), len(B.N)), 'f'); W[:, B.N.index(bone)] = 1; P.W = W; return P
    if not hasattr(B, 'T'): B.T = tree(B.v, B.f)
    W = np.zeros((len(P.v0), len(B.N)), 'f')
    for i, p in enumerate(P.v0): h, _, k, _ = B.T.find_nearest(Vector(p)); q = B.f[k]; d = 1 / (np.linalg.norm(B.v[q] - np.array(h), axis=1) + 1e-4); W[i] = (B.W[q] * d[:, None]).sum(0) / d.sum()
    P.W = W; return P

def trunk(B, W, arm):
    """Cloth of the trunk follows the arms only a little and the neck not at all."""
    W = W.copy(); N = B.N; c = N.index('Chest'); a = [i for i, n in enumerate(N) if n.endswith(('_L', '_R')) and 'Leg' not in n and 'Foot' not in n]; t = W[:, a].sum(1) * (1 - arm); W[:, a] *= arm; W[:, c] += t
    for n in ('Neck', 'Head'): W[:, c] += W[:, N.index(n)]; W[:, N.index(n)] = 0
    return W
# ---------------------------------------------------------------- folds: strokes on the surface, metres
def strokes(S):
    """S: [(points, width, depth)] -> height field. Positive = ridge."""
    S = [(np.asarray(P, float), w, d) for P, w, d in S]
    def h(p):
        r = np.zeros(len(p))
        for P, w, d in S:
            lo, hi = P.min(0) - 3 * w, P.max(0) + 3 * w; i = np.flatnonzero(((p > lo) & (p < hi)).all(1))
            if not len(i): continue
            q = p[i]; best = np.full(len(i), 9.); tt = np.zeros(len(i)); m = len(P) - 1
            for k in range(m): a, ab = P[k], P[k + 1] - P[k]; t = np.clip(((q - a) @ ab) / max(ab @ ab, 1e-12), 0, 1); e = np.linalg.norm(q - a - t[:, None] * ab, axis=1); u = e < best; best[u] = e[u]; tt[u] = (k + t[u]) / m
            r[i] += d * (ga(best, w) - .45 * ga(best - 1.7 * w, .7 * w)) * np.minimum(1, 4 * np.minimum(tt, 1 - tt) + .12)
        return r
    return h
def on(T, pts, d=(0, -1, 0)):
    """Drops points on a surface: finds the nearest place on it."""
    return np.array([np.array(T.find_nearest(Vector(p))[0]) for p in pts])

# ---------------------------------------------------------------- the clothes
def neck_v(b):   # wine top: V-neck, high enough to run in
    ax = np.abs(b[:, 0]); f = curve([(0, 1.302), (.012, 1.3075), (.045, 1.348), (.066, 1.380), (.09, 1.41)], ax); k = curve([(0, 1.388), (.05, 1.390), (.09, 1.40)], ax); return np.where(b[:, 1] < -.015, mix(f, k, ss(-.040, -.010, b[:, 1])), k)
def arm_x(b, x0, scoop): z = b[:, 2]; return x0 + (1.37 - z) * .05 - scoop * np.sin(np.pi * np.clip((z - 1.225) / .15, 0, 1)) * np.where(b[:, 1] < 0, 1, .55)
def top(B):
    v, f, b, W, pid = drape(B, region(B, 'torso', 'armL', 'armR', 'headL', 'headR', 'leg') & (B.b[B.f][:, :, 2].min(1) > .90) & (B.b[B.f][:, :, 2].max(1) < 1.43), .0030, 16, 8); v = hang(v, f, b, .30)
    ax = np.abs(b[:, 0]); s = np.minimum.reduce([neck_v(b) - b[:, 2], arm_x(b, .149, .010) - ax, np.where(b[:, 2] < 1.235, side_x(b) - ax, 1), b[:, 2] - .974]); v, f, b, W, pid = cut(v, f, s, b, W, pid=pid); T = tree(v, f); S = []; rnd = np.random.RandomState(2)
    for sg in (1, -1):   # pulled by the arms, gathered above the belt
        S += [(on(T, spline([(sg * .135, -.075, up(1.245)), (sg * .095, -.125, up(1.232)), (sg * .045, -.140, up(1.238))], 9)), .0050, .0022), (on(T, spline([(sg * .130, -.085, up(1.215)), (sg * .085, -.135, up(1.155)), (sg * .050, -.140, up(1.100))], 9)), .0060, .0020)]
        for k in range(5): z = 1.000 + .023 * k + rnd.uniform(-.004, .004); x = rnd.uniform(.02, .06); S.append((on(T, spline([(sg * x, -.15, up(z)), (sg * (x + .035), -.14, up(z + rnd.uniform(-.012, .006))), (sg * .118, -.06, up(z + rnd.uniform(-.004, .016)))], 9)), .0048, .0026 * rnd.uniform(.7, 1.2)))
    v, f, b, W, pid = rim(v, f, .0025, b, W, pid=pid, depth=1); return Part('top', v, f, b, trunk(B, W, .35), pid, fold=strokes(S))
def vest_edge(b): return mix(side_x(b), arm_x(b, .160, .012), ss(1.225, 1.275, b[:, 2]))      # one smooth line: side of the trunk, armhole, shoulder
def vest_open(b): return curve([(.97, .088), (1.10, .082), (1.24, .070), (1.33, .060), (1.40, .058)], b[:, 2])
def vest_ease(b): z = b[:, 2]; ax = np.abs(b[:, 0]); return .017 * ss(1.190, 1.10, z) + .008 * ss(1.12, 1.00, z) + .006 * ss(1.225, 1.26, z) * ss(1.36, 1.32, z) * (b[:, 1] < -.03) + .003 * np.sin(ax * 60) * ss(1.12, 1.0, z)
def vest_sheet(B, off=.0105):
    v, f, b, W, pid = drape(B, region(B, 'torso', 'armL', 'armR', 'headL', 'headR', 'leg') & (B.b[B.f][:, :, 2].min(1) > .90) & (B.b[B.f][:, :, 2].max(1) < 1.44), off, 30, 16, ease=vest_ease); return hang(v, f, b, 1.), f, b, W, pid
def side_x(b): return curve([(1.00, .150), (1.15, .147), (1.18, .146), (1.20, .1435), (1.22, .1420), (1.245, .1465)], b[:, 2])      # between the trunk and the hanging arm
def hang(v, f, b, k):
    """Cloth falls straight from the chest instead of following it back in; the same above, up to the shoulder."""
    ax = np.abs(b[:, 0]); z = b[:, 2]; m = (z > 1.165) & (z < 1.225) & (b[:, 1] < -.02) & (ax < .16); g = np.linspace(0, .16, 17); Y = np.array([v[m & (np.abs(ax - q) < .012), 1].min(initial=-.02) for q in g]); Y = np.convolve(np.pad(Y, 2, 'edge'), [.1, .2, .4, .2, .1], 'valid'); y = np.interp(ax, g, Y)
    t = np.where(z < 1.195, y - .004 * ss(1.15, 1.0, z), mix(y, np.interp(ax, [0, .05, .10, .14], [-.078, -.082, -.080, -.05]), ss(1.19, 1.355, z))); w = k * (b[:, 1] < -.02) * ss(.165, .13, ax) * (z < 1.36); v = v.copy(); v[:, 1] += np.minimum(t - v[:, 1], 0) * w; return smooth(v, f, 10, .5, ss(1.37, 1.33, z))
def vest(B):
    v, f, b, W, pid = vest_sheet(B); ax = np.abs(b[:, 0]); fr = b[:, 1] < -.020; s = np.minimum.reduce([vest_edge(b) - ax, b[:, 2] - .996, 1.392 - b[:, 2], np.where(fr, np.abs(v[:, 0]) - vest_open(b), 1)]); v, f, b, W, pid = cut(v, f, s, b, W, pid=pid); T = tree(v, f); S = []; rnd = np.random.RandomState(7)
    for sg in (1, -1):
        for k in range(4): x = .10 + .012 * k; S.append((on(T, spline([(sg * x, -.12 + .03 * k, up(1.002)), (sg * (x + .004), -.12 + .03 * k, up(1.07)), (sg * (x - .006), -.12 + .03 * k, up(1.13 + .02 * k))], 8)), .0075, .0032 * rnd.uniform(.7, 1.2)))
        for k in range(4): x = .025 + .032 * k; S.append((on(T, spline([(sg * x, .10, up(1.010)), (sg * (x + .003), .10, up(1.06)), (sg * (x + .010), .10, up(1.12 + .015 * (k % 2)))], 8)), .0080, .0030 * rnd.uniform(.7, 1.2)))
        S += [(on(T, spline([(sg * .150, -.03, up(1.235)), (sg * .118, -.105, up(1.215)), (sg * .088, -.14, up(1.225))], 8)), .0065, .0026), (on(T, spline([(sg * .148, .03, up(1.235)), (sg * .11, .075, up(1.225)), (sg * .05, .09, up(1.245))], 8)), .0070, .0026), (on(T, spline([(sg * .145, .04, up(1.27)), (sg * .10, .08, up(1.275)), (sg * .05, .09, up(1.300))], 8)), .0060, .0018)]
    v, f, b, W, pid = rim(v, f, .0042, b, W, pid=pid, depth=4); return Part('vest', v, f, b, trunk(B, W, .30), pid, fold=strokes(S))
def collar(B):
    """Two pointed flaps in front, a low fold around the back of the neck: a sheet between the neck line and the outer edge."""
    v, f, b, W, pid = vest_sheet(B, .0150); T = tree(v, f); at = lambda x, z, fr: np.array(T.ray_cast(Vector((x, -.4 if fr else .4, up(z))), Vector((0, 1 if fr else -1, 0)))[0]); m = 21
    neck = spline([at(.0490, 1.374, 1), at(.0545, 1.388, 1), V(.0660, -.018, up(1.399)), at(.050, 1.4015, 0), at(.026, 1.4005, 0), at(0, 1.400, 0)], m); edge = np.vstack([spline([at(.0475, 1.283, 1), at(.078, 1.318, 1), at(.112, 1.360, 1)], 8)[:-1], spline([at(.112, 1.360, 1), V(.122, -.012, up(1.372)), at(.108, 1.362, 0), at(.060, 1.349, 0), at(0, 1.344, 0)], m - 7)])
    neck, edge = (np.vstack([q * (-1, 1, 1), q[-2::-1]]) for q in (neck, edge)); t = np.r_[0, .12, .26, .42, .58, .74, .88, 1]; R = []
    for u in t:
        q = on(T, neck + (edge - neck) * u); nn = np.array([np.array(T.find_nearest(Vector(p))[1]) for p in q]); nn = smooth(nn, np.array([[i, i + 1, i + 1, i] for i in range(len(nn) - 1)]), 4); R.append(q + unit(nn) * (.0060 + .0046 * math.sin(math.pi * min(u * 1.25, 1)) ** .8))
    c = R[0].mean(0); o = unit((R[0] - V(0, c[1] - .01, 0)) * (1, 1, 0)); R = [R[0] + V(0, 0, -.004) - o * .0105, R[0] + V(0, 0, .0070) - o * .0075, R[0] + V(0, 0, .0085) - o * .0035] + R; P = np.array(R)
    for _ in range(6): P[1:-1, 1:-1] = P[1:-1, 1:-1] * .5 + (P[:-2, 1:-1] + P[2:, 1:-1] + P[1:-1, :-2] + P[1:-1, 2:]) * .125
    v, f, uv = grid(P); f = f if (normals(v, f) * (v - V(0, -.02, up(1.30)))).sum() > 0 else f[:, ::-1]; v, f, uv, pid = rim(v, f, .0030, uv, pid=np.zeros(len(f), int), depth=2); p = sew(B, Part('collar', v, f, np.c_[uv, v[:, 2]], pid=pid)); p.W = trunk(B, p.W, .30); return p      # exactly as the vest under it, or the vest comes through
def trousers(B):
    v, f, b, W, pid = drape(B, region(B, 'torso', 'leg', 'foot') & (B.b[B.f][:, :, 2].max(1) < 1.10) & (B.b[B.f][:, :, 2].min(1) > .02), .0028, 18, 8, ease=lambda b: .0030 * ss(.30, .10, b[:, 2]) + .0015 * ss(.62, .50, b[:, 2]) * ss(.36, .46, b[:, 2]))
    q = v - np.c_[np.sign(b[:, 0]) * .1245, np.full(len(b), .044), v[:, 2]]; r = np.linalg.norm(q, axis=1); lim = np.interp(b[:, 2], [.06, .10, .15, .20], [.0465, .0460, .056, .09]); k = ss(.20, .13, b[:, 2]) * (r > lim); v = v + (q * (lim / np.maximum(r, 1e-6))[:, None] - q) * k[:, None]; v = smooth(v, f, 6, .5, ss(.21, .15, b[:, 2]) * ss(.045, .06, b[:, 2]))      # a straight cuff, not the shape of the foot
    v, f, b, W, pid = cut(v, f, np.minimum(b[:, 2] - .070, .984 - b[:, 2]), b, W, pid=pid); T = tree(v, f); S = []; rnd = np.random.RandomState(11)
    for sg in (1, -1):
        c = lambda z: np.array([sg * np.interp(z, [.07, .25, .49, .75], [.124, .121, .103, .095]), np.interp(z, [.07, .25, .49, .75], [.045, .040, -.004, -.015]), up(z)])
        def ring(z, a0, a1, w, d, dz=0): S.append((on(T, [c(z + dz * t) + V(math.cos(a), math.sin(a), 0) * .10 for t, a in zip(np.linspace(-1, 1, 9), np.radians(np.linspace(a0, a1, 9)))]), w, d))
        for k in range(6): a = rnd.uniform(0, 360); ring(.082 + .017 * k + rnd.uniform(-.003, .003), a, a + rnd.uniform(130, 230), .0042, .0030 * (1 - .11 * k), rnd.uniform(-.010, .010))   # stacked at the ankle
        for k in range(5): m = 90 + rnd.uniform(-25, 25); ring(.455 + .020 * k, m - 75, m + 75, .0046, .0026, rnd.uniform(-.012, .012))                                                           # behind the knee
        ring(.440, -140, -30, .0070, .0008, -.012)
        for k in range(2): S.append((on(T, spline([(sg * .018, -.13, up(.845 + .012 * k)), (sg * (.055 + .01 * k), -.12, up(.852 + .026 * k)), (sg * (.115 + .008 * k), -.09, up(.872 + .034 * k))], 9)), .0060, .0014 - .0004 * k))   # from the crotch to the hip
        for k in range(2): S.append((on(T, spline([(sg * .02, .06, up(.800 - .014 * k)), (sg * .07, .09, up(.792 - .012 * k)), (sg * .125, .06, up(.806 - .01 * k))], 9)), .0055, .0020))
    H = strokes(S); seam = lambda p: -.0009 * ga(p[:, 0], .0011) * (p[:, 2] > up(.80)); v, f, b, W, pid = rim(v, f, .003, b, W, pid=pid, depth=1); return Part('trousers', v, f, b, W, pid, fold=H)
def loop_on(Ps, z, n=56, off=0., cy=-.025):
    """Closed horizontal loop around the outermost of the parts at height z."""
    TT = [tree(P.v, P.f) for P in Ps]; o = []
    for a in np.linspace(0, 2 * np.pi, n, endpoint=False):
        d = V(math.sin(a), -math.cos(a), 0); H = [np.array(h) for h in (T.ray_cast(Vector(V(0, cy, z) + d * .4), Vector(-d))[0] for T in TT) if h is not None]; o.append(max(H, key=lambda q: q @ d) + d * off)
    return np.array(o)
def belt(*P):
    z = up(.9795); C = np.array([max(q, key=lambda c: np.hypot(c[0], c[1] + .025)) for q in zip(*(loop_on(P, z + h, 64, .0026) for h in (-.015, 0, .015)))]) * (1, 1, 0) + (0, 0, z);   # widest over its whole height, or the top pokes through
    C = smooth(C, np.array([[i, (i + 1) % 64, (i + 1) % 64, i] for i in range(64)]), 6); v = []; prof = [(-.0165, -.001), (-.0165, .0024), (-.0145, .0034), (0, .0036), (.0145, .0034), (.0165, .0024), (.0165, -.001)]; d = unit((C - V(0, -.025, z)) * (1, 1, 0))
    P_ = np.stack([C + d * o + V(0, 0, h) for h, o in prof]); v, f, uv = grid(np.concatenate([P_, P_[:, :1]], 1)); return Part('belt', v, f)
def glove_field(B, S):
    """> 0 inside a fingerless glove: from the wrist strap to the middle of the first finger bones."""
    g = 1 if S == 'L' else -1; q = B.b * (g, 1, 1); wr, kn = V(.335, -.022, .872), V(.389, -.066, .784); s = np.where(q[:, 0] > .25, np.minimum((q - wr) @ unit(kn - wr) + .030, .05), -1.)
    for n, p in FINGERS.items(): k = n == 'Thumb'; w = B.W[:, [B.N.index(f'{n}{i}_{S}') for i in (1, 2, 3)]].sum(1); a, c = np.array(p[1 if k else 0]), np.array(p[2 if k else 1]); t = (.0135 if k else .0285) - (q - a) @ unit(c - a); s = np.where(w > .5, np.minimum(s, t), s)
    return s
def gloves(B, S):
    keep = region(B, 'hand' + S, 'arm' + S) & (B.b[B.f][:, :, 2].max(1) < 1.0); v, f, b, n, W, s = sub(B.v, B.f, keep, B.b, B.n, B.W, glove_field(B, S)); x = smooth(v, f, 3) + n * (.0016 + .0007 * ga(s, .002))[:, None]
    x, f, b, W, pid = cut(x, f, s, b, W, pid=B.t[keep]); return Part('glove' + S, *(lambda r: (r[0], r[1], r[2], r[3], r[4]))(rim(x, f, .0012, b, W, pid=pid, depth=1)))
def bare(B):
    """The skin that shows: head, neck, arms, fingers. Everything clothes cover is dropped here."""
    b = B.b; ax = np.abs(b[:, 0]); z = b[:, 2]; isarm = np.isin(np.arange(len(b)), B.f[region(B, 'armL', 'armR', 'handL', 'handR')]); shoulder = np.where(isarm, .02, np.where(z > 1.16, np.minimum(ax - arm_x(b, .110, .010) - .020 * ss(1.26, 1.29, z) * ss(-.03, .02, b[:, 1]) - .010 * ss(1.26, 1.29, z), z - 1.18), -.02))      # reaches well under the top, so its cut edge never shows in the armhole
    neck = np.where(z > 1.40, .02, np.where(z > 1.25, z - neck_v(b) + .014, -.02))
    s = np.minimum(np.maximum(shoulder, neck), .010 - np.maximum(glove_field(B, 'L'), glove_field(B, 'R'))); keep = region(B, 'headL', 'headR', 'torso', 'armL', 'armR', 'handL', 'handR'); v, f, s, b2, W = sub(B.v, B.f, keep, s, b, B.W); v, f, b2, W, pid = cut(v, f, s, b2, W, pid=B.t[keep]); d = vest_edge(b2) - np.abs(b2[:, 0]); v = v - normals(v, f) * (ss(-.012, .012, d) * ss(1.19, 1.22, b2[:, 2]) * ss(1.38, 1.33, b2[:, 2]) * mix(.003, .010, ss(-.02, .03, b2[:, 1])))[:, None]      # the arm sinks under the armhole, or it pokes through when it hangs
    return Part('skin', v, f, b2, W, pid, kind='skin')

# ---------------------------------------------------------------- shoes: ankle high, block heel, almond toe (our rest space)
def shoe(S):
    g = 1 if S == 'L' else -1; Y = np.array([-.168, -.164, -.152, -.132, -.105, -.075, -.045, -.015, .012, .035, .055, .072, .084, .089]); bot = np.interp(Y, [-.168, -.15, -.12, -.075, -.045, -.01, .03, .06, .09], [.014, .0085, .006, .006, .012, .030, .050, .054, .055]); tp = np.interp(Y, [-.168, -.164, -.152, -.132, -.105, -.075, -.045, -.015, .012, .035, .06, .084, .089], [.020, .029, .039, .048, .058, .073, .096, .124, .138, .141, .141, .139, .120])
    w = np.interp(Y, [-.168, -.164, -.152, -.132, -.105, -.075, -.045, -.015, .012, .035, .06, .084, .089], [.004, .0135, .0235, .0330, .0385, .0398, .0375, .0350, .0345, .0345, .0320, .0190, .008]); cx = np.interp(Y, [-.17, -.10, -.04, .04, .09], [.146, .141, .134, .1255, .1235]); m = 24; R = []
    for y, b, t, a, c in zip(Y, bot, tp, w, cx):
        th = np.linspace(0, 2 * np.pi, m, endpoint=False); s, k = np.sin(th), -np.cos(th); h = (t - b) / 2; nar = np.where(k > 0, 1 - .30 * k.clip(0) ** 1.5 * ss(-.14, -.03, y) - .10 * k, 1); R.append(np.stack([c + np.sign(s) * np.abs(s) ** .85 * a * nar, np.full(m, y), b + h + np.sign(k) * np.abs(k) ** np.where(k < 0, .55, .95) * h], 1))
    v, f, uv = grid(np.array(R), True); k = len(v); i = np.arange(m); j = (i + 1) % m; e = (len(Y) - 1) * m; v = np.vstack([v, R[0].mean(0), R[-1].mean(0)]); f = np.vstack([f, np.c_[np.full(m, k), j, i, i], np.c_[np.full(m, k + 1), e + i, e + j, e + j]]); parts = [(v, f)]
    out = []   # welt and sole: outline of the shoe pushed out a little
    ys = np.linspace(-.1705, .090, 26); W_ = np.interp(ys, Y, w) + .0022; W_[0] = .004; W_[-1] = .004; C_ = np.interp(ys, Y, cx); zb = np.interp(ys, Y, bot)
    L = [(C_[a] - W_[a], ys[a], zb[a]) for a in range(26)] + [(C_[a] + W_[a], ys[a], zb[a]) for a in range(25, -1, -1)]; L = np.array(L); Q = np.stack([L * (1, 1, 1) + V(0, 0, h) for h in (.0045, .0035, -.0035, -.0045)]); mid = L.mean(0); Q[0, :, :2] = mix(Q[0, :, :2], mid[:2], .03); Q[3, :, :2] = mix(Q[3, :, :2], mid[:2], .03); sv, sf, _ = grid(Q, True); n = 52; bt = 3 * n; tpq = [[a, a + 1, 50 - a, 51 - a] for a in range(25)]; sf = np.vstack([sf, np.array(tpq)[:, ::-1] , np.array(tpq) + bt]); sole = (sv, sf)
    H = []; 
    for z_, sc, dy in ((.0535, 1, 0), (.045, .72, .005), (.032, .47, .010), (.014, .38, .011), (.002, .42, .011), (.000, .40, .011)):
        q = []; 
        for t in np.linspace(0, 2 * np.pi, 20, endpoint=False): c, s = math.cos(t), math.sin(t); q.append((.1245 + math.copysign(abs(s) ** .75, s) * .0265 * sc, .058 + dy + math.copysign(abs(c) ** .75, c) * .0285 * sc, z_))
        H.append(q)
    hv, hf, _ = grid(np.array(H), True); hv = np.vstack([hv, hv[-20:].mean(0)]); hf = np.vstack([hf, [[len(hv) - 1, 100 + (a + 1) % 20, 100 + a, 100 + a] for a in range(20)]]); out = []
    for nm, (v, f) in (('shoe', parts[0]), ('sole', sole), ('heel', (hv, hf))):
        v = np.asarray(v, float) * (g, 1, 1); f = np.asarray(f); c = v.mean(0); f = f if (normals(v, f) * (v - c)).sum() > 0 else f[:, ::-1]; out.append(Part(nm + S, v, f))
    return out

def buckle(P, z=None):
    """Square gold frame with a dark plate, on the front of the belt."""
    z = up(.9795); T = tree(P.v, P.f); y = T.ray_cast(Vector((0, -.5, z)), Vector((0, 1, 0)))[0].y; w, h = .0235, .0215; L = np.array([(-w, 0, -h), (w, 0, -h), (w, 0, h), (-w, 0, h)]); C = np.concatenate([L[i] + (L[(i + 1) % 4] - L[i]) * np.linspace(.12, .88, 4)[:, None] for i in range(4)]); C = np.vstack([C, C[:2]]) + V(0, y - .0050, z)
    v, f, _ = tube(C, (.0044, .0030), 10, False, flat=3.5); x = V(0, y - .0030, z); g = np.array([[x + V(a * (w - .003), 0, b * (h - .003)) for a in (-1, 1)] for b in (-1, 1)]); q = grid(g); pin = tube([x + V(-w - .002, -.0050, 0), x + V(-.002, -.0062, 0), x + V(w * .55, -.0050, 0)], .0021, 8)
    a = orient((v, f)); return Part('buckle', *join(a, pin[:2])), Part('plate', q[0], q[1] if normals(q[0], q[1])[0][1] < 0 else q[1][:, ::-1])
def pendant(B):
    """Red drop on a fine gold chain."""
    T = tree(B.v, B.f); g = np.array(T.ray_cast(Vector((0, -.5, up(1.3215))), Vector((0, 1, 0)))[0]); pts = [V(-.058, 0, up(1.392)), V(-.040, -.06, up(1.365)), V(-.017, -.09, up(1.342)), g + V(0, 0, .0125), V(.017, -.09, up(1.342)), V(.040, -.06, up(1.365)), V(.058, 0, up(1.392))]
    C = spline(on(T, spline(pts, 30)), 44); C = smooth(C, np.array([[i, i + 1, i + 1, i] for i in range(43)]), 3); C += unit(C - V(0, .02, 0) * 1 - (0, 0, 1) * C) * .0014; chain = tube(C, .00085 + .00035 * (np.arange(44) % 2), 5)[:2]
    th = np.linspace(0, np.pi, 8); ph = np.linspace(0, 2 * np.pi, 14, endpoint=False); G = np.array([[(math.sin(t) * math.cos(a) * .0062, -.0030 + math.sin(t) * math.sin(a) * .0036, -math.cos(t) * .0088 * (1 + .12 * math.cos(t))) for a in ph] for t in th.clip(.05, 3.09)]) + g - V(0, .0016, 0)
    r = np.array([(math.cos(a) * .0070, -.0020, math.sin(a) * .0098) for a in np.linspace(0, 2 * np.pi, 22)]); ring = tube(np.vstack([r, r[1:2]]) + g, .0010, 6, False)[:2]; v, f, _ = grid(G, True); return Part('gem', *orient((v, f))), Part('chain', *join(chain, ring))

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
    v, f, b, n, W = sub(B.v, B.f, keep, B.b, B.n, B.W); x = v + n * off
    for _ in range(rounds): x = smooth(x, f, it, k); x += n * np.maximum(off - ((x - v) * n).sum(1), 0)[:, None]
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
    v, f, b, W, pid = drape(B, region(B, 'torso', 'armL', 'armR', 'headL', 'headR', 'leg') & (B.b[B.f][:, :, 2].min(1) > .90) & (B.b[B.f][:, :, 2].max(1) < 1.43), .0030, 16, 8); v = hang(v, f, b, .45)
    ax = np.abs(b[:, 0]); s = np.minimum.reduce([neck_v(b) - b[:, 2], arm_x(b, .149, .010) - ax, np.where(b[:, 2] < 1.235, side_x(b) - ax, 1), b[:, 2] - .968]); v, f, b, W, pid = cut(v, f, s, b, W, pid=pid); T = tree(v, f); S = []; rnd = np.random.RandomState(2)
    for sg in (1, -1):   # pulled by the arms, gathered above the belt
        S += [(on(T, spline([(sg * .135, -.075, up(1.245)), (sg * .095, -.125, up(1.232)), (sg * .045, -.140, up(1.238))], 9)), .0050, .0022), (on(T, spline([(sg * .130, -.085, up(1.215)), (sg * .085, -.135, up(1.155)), (sg * .050, -.140, up(1.100))], 9)), .0060, .0020)]
        for k in range(5): z = 1.000 + .023 * k + rnd.uniform(-.004, .004); x = rnd.uniform(.02, .06); S.append((on(T, spline([(sg * x, -.15, up(z)), (sg * (x + .035), -.14, up(z + rnd.uniform(-.012, .006))), (sg * .118, -.06, up(z + rnd.uniform(-.004, .016)))], 9)), .0048, .0026 * rnd.uniform(.7, 1.2)))
    v, f, b, W, pid = rim(v, f, .0025, b, W, pid=pid, depth=1); return Part('top', v, f, b, W, pid, fold=strokes(S))
def vest_open(b): return curve([(.97, .088), (1.10, .082), (1.24, .070), (1.33, .060), (1.40, .058)], b[:, 2])
def vest_ease(b): z = b[:, 2]; ax = np.abs(b[:, 0]); return .017 * ss(1.190, 1.10, z) + .008 * ss(1.12, 1.00, z) + .006 * ss(1.225, 1.26, z) * ss(1.36, 1.32, z) * (b[:, 1] < -.03) + .003 * np.sin(ax * 60) * ss(1.12, 1.0, z)
def vest_sheet(B, off=.0105):
    v, f, b, W, pid = drape(B, region(B, 'torso', 'armL', 'armR', 'headL', 'headR', 'leg') & (B.b[B.f][:, :, 2].min(1) > .90) & (B.b[B.f][:, :, 2].max(1) < 1.44), off, 30, 16, ease=vest_ease); return hang(v, f, b, 1.), f, b, W, pid
def side_x(b): return curve([(1.00, .150), (1.15, .149), (1.20, .152), (1.235, .160)], b[:, 2])      # between the trunk and the hanging arm
def hang(v, f, b, k):
    """Cloth falls straight from the chest instead of following it back in; the same above, up to the shoulder."""
    ax = np.abs(b[:, 0]); z = b[:, 2]; m = (z > 1.165) & (z < 1.225) & (b[:, 1] < -.02) & (ax < .16); g = np.linspace(0, .16, 17); Y = np.array([v[m & (np.abs(ax - q) < .012), 1].min(initial=-.02) for q in g]); Y = np.convolve(np.pad(Y, 2, 'edge'), [.1, .2, .4, .2, .1], 'valid'); y = np.interp(ax, g, Y)
    t = np.where(z < 1.195, y - .004 * ss(1.15, 1.0, z), mix(y, np.interp(ax, [0, .05, .10, .14], [-.078, -.082, -.080, -.05]), ss(1.19, 1.355, z))); w = k * (b[:, 1] < -.02) * ss(.165, .13, ax) * (z < 1.36); v = v.copy(); v[:, 1] += np.minimum(t - v[:, 1], 0) * w; return smooth(v, f, 10, .5, ss(1.37, 1.33, z))
def vest(B):
    v, f, b, W, pid = vest_sheet(B); ax = np.abs(b[:, 0]); fr = b[:, 1] < -.020; s = np.minimum.reduce([arm_x(b, .163, .016) - ax, np.where(b[:, 2] < 1.235, side_x(b) - ax, 1), b[:, 2] - .976, 1.392 - b[:, 2], np.where(fr, np.abs(v[:, 0]) - vest_open(b), 1)]); v, f, b, W, pid = cut(v, f, s, b, W, pid=pid); T = tree(v, f); S = []; rnd = np.random.RandomState(7)
    for sg in (1, -1):
        for k in range(4): x = .10 + .012 * k; S.append((on(T, spline([(sg * x, -.12 + .03 * k, up(1.002)), (sg * (x + .004), -.12 + .03 * k, up(1.07)), (sg * (x - .006), -.12 + .03 * k, up(1.13 + .02 * k))], 8)), .0075, .0032 * rnd.uniform(.7, 1.2)))
        for k in range(4): x = .025 + .032 * k; S.append((on(T, spline([(sg * x, .10, up(1.010)), (sg * (x + .003), .10, up(1.06)), (sg * (x + .010), .10, up(1.12 + .015 * (k % 2)))], 8)), .0080, .0030 * rnd.uniform(.7, 1.2)))
        S += [(on(T, spline([(sg * .150, -.03, up(1.235)), (sg * .118, -.105, up(1.215)), (sg * .088, -.14, up(1.225))], 8)), .0065, .0026), (on(T, spline([(sg * .148, .03, up(1.235)), (sg * .11, .075, up(1.225)), (sg * .05, .09, up(1.245))], 8)), .0070, .0026), (on(T, spline([(sg * .145, .04, up(1.27)), (sg * .10, .08, up(1.275)), (sg * .05, .09, up(1.300))], 8)), .0060, .0018)]
    v, f, b, W, pid = rim(v, f, .0042, b, W, pid=pid, depth=4); return Part('vest', v, f, b, W, pid, fold=strokes(S))
def collar(B):
    """Two pointed flaps in front, a low fold around the back of the neck."""
    v, f, b, W, pid = vest_sheet(B, .0165); ax = np.abs(b[:, 0]); z = b[:, 2]; C, S = (.0475, 1.284), (.118, 1.368)     # tip of the flap, its corner on the shoulder
    low = ((S[0] - C[0]) * (z - C[1]) - (S[1] - C[1]) * (ax - C[0])) / math.hypot(S[0] - C[0], S[1] - C[1]); inner = ax - curve([(1.284, .0470), (1.33, .0500), (1.37, .0560), (1.40, .0590)], z); back = z - curve([(0, 1.347), (.06, 1.352), (.12, 1.366), (.16, 1.38)], ax)
    v, f, b, W, pid = cut(v, f, np.minimum(np.where(b[:, 1] < -.012, np.minimum(inner, low), back), 1.3935 - z), b, W, pid=pid); L = border(f)[0]; up_ = b[L][:, 2] > 1.3925; k = next(i for i in range(len(L)) if up_[i] and not up_[i - 1]); L = L[k:] + L[:k]; run = [i for i in L if b[i, 2] > 1.3925]
    P = v[run]; o = unit((P - P.mean(0)) * (1, 1, 0)); rings = [P + V(0, 0, h) - o * d for h, d in ((.0050, .0010), (.0072, .0040), (.0050, .0072), (-.0080, .0088))]; n = len(run); base = len(v); q = []
    for r in range(4): lo = run if r == 0 else list(range(base + (r - 1) * n, base + r * n)); hi = list(range(base + r * n, base + (r + 1) * n)); q += [[lo[i + 1], lo[i], hi[i], hi[i + 1]] for i in range(n - 1)]
    v = np.vstack([v, *rings]); f = np.vstack([f, q]); b = np.vstack([b] + [b[run]] * 4); W = np.vstack([W] + [W[run]] * 4); pid = np.r_[pid, np.full(len(q), 50)]
    v, f, b, W, pid = rim(v, f, .0030, b, W, pid=pid, depth=2); return Part('collar', v, f, b, W, pid)
def trousers(B):
    v, f, b, W, pid = drape(B, region(B, 'torso', 'leg', 'foot') & (B.b[B.f][:, :, 2].max(1) < 1.10) & (B.b[B.f][:, :, 2].min(1) > .02), .0028, 18, 8, ease=lambda b: .0030 * ss(.30, .10, b[:, 2]) + .0015 * ss(.62, .50, b[:, 2]) * ss(.36, .46, b[:, 2]))
    v, f, b, W, pid = cut(v, f, np.minimum(b[:, 2] - .070, .990 - b[:, 2]), b, W, pid=pid); T = tree(v, f); S = []; rnd = np.random.RandomState(11)
    for sg in (1, -1):
        c = lambda z: np.array([sg * np.interp(z, [.07, .25, .49, .75], [.124, .121, .103, .095]), np.interp(z, [.07, .25, .49, .75], [.045, .040, -.004, -.015]), up(z)])
        def ring(z, a0, a1, w, d, dz=0): S.append((on(T, [c(z + dz * t) + V(math.cos(a), math.sin(a), 0) * .10 for t, a in zip(np.linspace(-1, 1, 9), np.radians(np.linspace(a0, a1, 9)))]), w, d))
        for k in range(6): a = rnd.uniform(0, 360); ring(.082 + .017 * k + rnd.uniform(-.003, .003), a, a + rnd.uniform(130, 230), .0042, .0030 * (1 - .11 * k), rnd.uniform(-.010, .010))   # stacked at the ankle
        for k in range(5): m = 90 + rnd.uniform(-25, 25); ring(.455 + .020 * k, m - 75, m + 75, .0046, .0026, rnd.uniform(-.012, .012))                                                           # behind the knee
        ring(.535, -150, -40, .0060, .0018, .012); ring(.440, -140, -30, .0060, .0016, -.012)
        for k in range(3): S.append((on(T, spline([(sg * .018, -.13, up(.845 + .012 * k)), (sg * (.055 + .01 * k), -.12, up(.852 + .026 * k)), (sg * (.115 + .008 * k), -.09, up(.872 + .034 * k))], 9)), .0050, .0024 - .0004 * k))   # from the crotch to the hip
        for k in range(2): S.append((on(T, spline([(sg * .02, .06, up(.800 - .014 * k)), (sg * .07, .09, up(.792 - .012 * k)), (sg * .125, .06, up(.806 - .01 * k))], 9)), .0055, .0020))
    H = strokes(S); seam = lambda p: -.0009 * ga(p[:, 0], .0011) * (p[:, 2] > up(.80)); v, f, b, W, pid = rim(v, f, .003, b, W, pid=pid, depth=1); return Part('trousers', v, f, b, W, pid, fold=H)
def loop_on(P, z, n=56, off=0., cy=-.025):
    """Closed horizontal loop around part P at height z."""
    T = tree(P.v, P.f); o = []
    for a in np.linspace(0, 2 * np.pi, n, endpoint=False):
        d = V(math.sin(a), -math.cos(a), 0); h = T.ray_cast(Vector(V(0, cy, z) + d * .4), Vector(-d)); o.append(np.array(h[0]) + d * off)
    return np.array(o)
def belt(P):
    z = up(.9795); C = loop_on(P, z, 64, .0022); C = smooth(C, np.array([[i, (i + 1) % 64, (i + 1) % 64, i] for i in range(64)]), 6); v = []; prof = [(-.0165, -.001), (-.0165, .0024), (-.0145, .0034), (0, .0036), (.0145, .0034), (.0165, .0024), (.0165, -.001)]; d = unit((C - V(0, -.025, z)) * (1, 1, 0))
    P_ = np.stack([C + d * o + V(0, 0, h) for h, o in prof]); v, f, uv = grid(np.concatenate([P_, P_[:, :1]], 1)); return Part('belt', v, f, uv=uv * (8, 1))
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
    b = B.b; ax = np.abs(b[:, 0]); z = b[:, 2]; isarm = np.isin(np.arange(len(b)), B.f[region(B, 'armL', 'armR', 'handL', 'handR')]); shoulder = np.where(isarm, .02, np.where(z > 1.215, ax - arm_x(b, .119, .010), -.02)); neck = np.where(z > 1.40, .02, np.where(z > 1.25, z - neck_v(b) + .014, -.02))
    s = np.minimum(np.maximum(shoulder, neck), .010 - np.maximum(glove_field(B, 'L'), glove_field(B, 'R'))); keep = region(B, 'headL', 'headR', 'torso', 'armL', 'armR', 'handL', 'handR'); v, f, s, b2, W = sub(B.v, B.f, keep, s, b, B.W); v, f, b2, W, pid = cut(v, f, s, b2, W, pid=B.t[keep]); return Part('skin', v, f, b2, W, pid, kind='skin')

# ---------------------------------------------------------------- shoes: ankle high, block heel, almond toe (our rest space)
def shoe(S):
    g = 1 if S == 'L' else -1; Y = np.array([-.168, -.164, -.152, -.132, -.105, -.075, -.045, -.015, .012, .035, .055, .072, .084, .089]); bot = np.interp(Y, [-.168, -.15, -.12, -.075, -.045, -.01, .03, .06, .09], [.014, .0085, .006, .006, .012, .030, .050, .054, .055]); tp = np.interp(Y, [-.168, -.164, -.152, -.132, -.105, -.075, -.045, -.015, .012, .035, .06, .084, .089], [.020, .029, .039, .048, .058, .073, .096, .124, .138, .141, .141, .139, .120])
    w = np.interp(Y, [-.168, -.164, -.152, -.132, -.105, -.075, -.045, -.015, .012, .035, .06, .084, .089], [.004, .0105, .0190, .0285, .0365, .0400, .0375, .0350, .0345, .0345, .0320, .0190, .008]); cx = np.interp(Y, [-.17, -.10, -.04, .04, .09], [.146, .141, .134, .1255, .1235]); m = 24; R = []
    for y, b, t, a, c in zip(Y, bot, tp, w, cx):
        th = np.linspace(0, 2 * np.pi, m, endpoint=False); s, k = np.sin(th), -np.cos(th); h = (t - b) / 2; nar = np.where(k > 0, 1 - .30 * k ** 1.5 * ss(-.14, -.03, y) - .10 * k, 1); R.append(np.stack([c + np.sign(s) * np.abs(s) ** .85 * a * nar, np.full(m, y), b + h + np.sign(k) * np.abs(k) ** np.where(k < 0, .55, .95) * h], 1))
    v, f, uv = grid(np.array(R), True); k = len(v); i = np.arange(m); j = (i + 1) % m; e = (len(Y) - 1) * m; v = np.vstack([v, R[0].mean(0), R[-1].mean(0)]); f = np.vstack([f, np.c_[np.full(m, k), j, i, i], np.c_[np.full(m, k + 1), e + i, e + j, e + j]]); parts = [(v, f)]
    out = []   # welt and sole: outline of the shoe pushed out a little
    ys = np.linspace(-.1705, .090, 26); W_ = np.interp(ys, Y, w) + .0022; W_[0] = .004; W_[-1] = .004; C_ = np.interp(ys, Y, cx); zb = np.interp(ys, Y, bot)
    L = [(C_[a] - W_[a], ys[a], zb[a]) for a in range(26)] + [(C_[a] + W_[a], ys[a], zb[a]) for a in range(25, -1, -1)]; L = np.array(L); Q = np.stack([L * (1, 1, 1) + V(0, 0, h) for h in (.0045, .0035, -.0035, -.0045)]); mid = L.mean(0); Q[0, :, :2] = mix(Q[0, :, :2], mid[:2], .03); Q[3, :, :2] = mix(Q[3, :, :2], mid[:2], .03); sv, sf, _ = grid(Q, True); n = 52; bt = 3 * n; tpq = [[a, a + 1, 50 - a, 51 - a] for a in range(25)]; sf = np.vstack([sf, np.array(tpq)[:, ::-1] , np.array(tpq) + bt]); sole = (sv, sf)
    H = []; 
    for z_, sc, dy in ((.0535, 1, 0), (.045, .93, .001), (.030, .84, .003), (.012, .80, .003), (.002, .82, .002), (.000, .80, .002)):
        q = []; 
        for t in np.linspace(0, 2 * np.pi, 20, endpoint=False): c, s = math.cos(t), math.sin(t); q.append((.1245 + math.copysign(abs(s) ** .75, s) * .0265 * sc, .058 + dy + math.copysign(abs(c) ** .75, c) * .0285 * sc, z_))
        H.append(q)
    hv, hf, _ = grid(np.array(H), True); hv = np.vstack([hv, hv[-20:].mean(0)]); hf = np.vstack([hf, [[len(hv) - 1, 100 + (a + 1) % 20, 100 + a, 100 + a] for a in range(20)]]); out = []
    for nm, (v, f) in (('shoe', parts[0]), ('sole', sole), ('heel', (hv, hf))):
        v = np.asarray(v, float) * (g, 1, 1); f = np.asarray(f); c = v.mean(0); f = f if (normals(v, f) * (v - c)).sum() > 0 else f[:, ::-1]; out.append(Part(nm + S, v, f))
    return out

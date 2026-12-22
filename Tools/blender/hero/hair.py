"""Sleek bob: overlapping tapered locks that flow from the crown line, over a dark inner shell."""
from lib import *
C0 = V(0, -.047, 0); TOP = 1.6600                     # axis of the head, top of the hair
def profile(phi, z_end, off=0., n=60, curl=1.):
    """Dense curve from the crown to z_end for direction phi (0 = front, + = her left)."""
    c, s = math.cos(phi), math.sin(phi); a = .0920; b = .1105 if c > 0 else .1050; e = 2.25; R = 1 / ((abs(s) / a) ** e + (abs(c) / b) ** e) ** (1 / e) + off
    zw = 1.556; H = TOP + off - zw; o = V(.0, -.030 * c - .002, 0) + C0; d = V(s, -c, 0); th = np.linspace(.0, np.pi / 2, 40)
    P = np.array([o * (1 - np.sin(t)) + (C0 * math.sin(t) + d * R * math.sin(t) ** .96) for t in th]); P[:, 2] = zw + H * np.cos(th).clip(0) ** .94 - .0085 * c * c * np.sin(2 * th.clip(0, np.pi / 4) + 1e-3) * np.cos(th) - .004 * c * c * np.cos(th); zz = np.linspace(zw, 1.36, 60)[1:]; k = ss(1.50, 1.40, zz)
    g = abs(phi); side = .0205 * ss(math.radians(110), math.radians(70), g) * ss(math.radians(38), math.radians(50), g); low = np.array([C0 + d * (R * (1 + .015 * math.sin((zw - z) * 26)) - q * .016 * curl - side * ss(1.55, 1.44, z)) + V(0, 0, z) for z, q in zip(zz, k)]); P = np.vstack([P, low]); m = P[:, 2] >= z_end; m[:3] = True; i = m.sum(); Q = P[:i]
    if i < len(P): t = (P[i - 1, 2] - z_end) / max(P[i - 1, 2] - P[i, 2], 1e-9); Q = np.vstack([Q, P[i - 1] + (P[i] - P[i - 1]) * t])
    return spline(Q[::2] if len(Q) > 12 else Q, n), d
FR = math.radians(47)                                  # half width of the fringe
TEETH = np.radians([-47, -39, -30, -22, -14, -5, 3, 12, 19, 28, 37, 47]); DEEP_ = np.array([.006, .011, .008, .012, .009, .0115, .0075, .012, .009, .0115, .008, .006])
def jag(phi):
    """How far the drawn, uneven teeth of the fringe hang below its line."""
    i = np.clip(np.searchsorted(TEETH, phi) - 1, 0, len(TEETH) - 2); u = np.clip((phi - TEETH[i]) / (TEETH[i + 1] - TEETH[i]), 0, 1); return DEEP_[i] * (1 - np.abs(u - .62) / np.where(u < .62, .62, .38))
def end_z(phi, rnd):
    a = abs((phi + math.pi) % (2 * math.pi) - math.pi)
    if a < FR: return 1.5750 - .0050 * (a / FR) ** 2 + (rnd.uniform(-.0006, .0006) if rnd else 0)
    return 1.4270 + .008 * ss(math.radians(100), math.pi, a) + (rnd.uniform(-.0010, .0010) if rnd else 0)
def lock(phi, z_end, off, w, rnd, seg, ac, tip=.35, bulge=.0022):
    """One lock: ribbon of ac+1 points across, tapered at the crown and at the tip."""
    C, d = profile(phi, z_end, off, seg + 1); t = np.linspace(0, 1, seg + 1); P = np.zeros((seg + 1, ac + 1, 3)); u = np.linspace(-1, 1, ac + 1)
    wob = rnd.uniform(-1, 1) * .010 * t * t; W = w * np.minimum(1, .16 + 1.5 * t ** .8) * (1 - (1 - tip) * ss(.80, 1.0, t)); side = np.cross(V(0, 0, 1), d); T = unit(np.gradient(C, axis=0)); S = unit(np.cross(T, np.cross(side, T))); S = np.where((S @ side)[:, None] < 0, -S, S); N = unit(np.cross(S, T)); N = np.where((N @ d + N[:, 2] * .6)[:, None] < 0, -N, N)
    r = np.maximum(np.linalg.norm((C - C0)[:, :2], axis=1), .02)
    for j, q in enumerate(u): x = q * W; P[:, j] = C + S * (x + wob)[:, None] + N * (-x * x / (2 * r) * .9 + bulge * (1 - q * q) * np.minimum(1, t * 3))[:, None]
    if abs(phi) < FR: P[..., 2] -= jag(np.arctan2(P[..., 0], C0[1] - P[..., 1])) * ss(.70, 1, t)[:, None]
    v, f, uv = grid(P)
    if (normals(v, f) * np.repeat(N, ac + 1, 0)).sum() < 0: f = f[:, ::-1]
    return v, f, uv
def dark(r): return r + .04 if (r * 7.3) % 1 < .13 else r      # NightHeroMenu.shader paints a lock blue when frac(7.3 r) < .09: whole locks stay black
def build(seg=16, ac=4, layers=((.0000, 40, .0125), (.0022, 36, .0120), (.0042, 30, .0100)), fly=26, seed=5, blue=26):
    rnd = np.random.RandomState(seed); parts = []
    for li, (off, n, w) in enumerate(layers):
        for k in range(n):
            phi = (k + .5 * (li % 2) + rnd.uniform(-.22, .22)) / n * 2 * math.pi - math.pi; v, f, uv = lock(phi, end_z(phi, rnd), off + rnd.uniform(0, .0012), w * rnd.uniform(.85, 1.2), rnd, seg, ac * 3 if abs(phi) < FR else ac, tip=rnd.uniform(.90, 1.0) if abs(phi) < FR else rnd.uniform(.80, 1.0)); parts.append((v, f, uv, np.full(len(v), dark(rnd.rand()))))
    for k in range(fly):   # a few loose hairs keep the outline alive
        phi = rnd.uniform(-math.pi, math.pi); v, f, uv = lock(phi, end_z(phi, rnd) + rnd.uniform(-.006, .02), rnd.uniform(.0055, .0085), .0011, rnd, seg, 1, tip=.2, bulge=0); parts.append((v, f, uv * (.06, 1) + (.47, 0), np.full(len(v), dark(rnd.rand()))))
    for k in range(blue):  # thin blue strands all around, each on its own dark lock
        phi = (k + rnd.uniform(.15, .85)) / blue * 2 * math.pi - math.pi; v, f, uv = lock(phi, end_z(phi, rnd) + rnd.uniform(.0, .012), .0058, rnd.uniform(.0009, .0016), rnd, seg, 1, tip=.3, bulge=0); parts.append((v, f, uv * (.06, 1) + (.47, 0), np.full(len(v), (1 + k % 6 + .045) / 7.3)))
    return join(*parts)
def shell(seg=14, n=56):
    """Dark inner volume: closes every gap between the locks."""
    rnd = np.random.RandomState(1); P = []
    for k in range(n): phi = 2 * math.pi * k / n - math.pi; P.append(profile(phi, end_z(phi, None) + .008, -.0022, seg + 1)[0])
    v, f, uv = grid(np.array(P).transpose(1, 0, 2), True); return v, (f if (normals(v, f) * (v - V(0, -.047, 1.55))).sum() > 0 else f[:, ::-1]), uv
def strands_tex(w=512, h=1024, n=70, seed=3):
    """Lock texture: rgb = streak brightness, a = coverage; v = 0 root, 1 tip."""
    rnd = np.random.RandomState(seed); x = (np.arange(w) + .5) / w; y = (np.arange(h) + .5) / h; L = np.full((h, w), .32); X, Y = np.meshgrid(x, y); base = ss(0, .05, x) * ss(1, .95, x); A = np.where(Y < .982, base[None], 0)
    for k in range(n):
        c = rnd.uniform(.03, .97); wd = rnd.uniform(.010, .030); br = rnd.uniform(.20, .85); end = 1 - rnd.rand() ** 2 * .022 - .001; ph = rnd.uniform(0, 6); cx = c + .006 * np.sin(Y * rnd.uniform(2, 5) + ph) + (.5 - c) * .02 * ss(.80, 1.0, Y); ww = wd * (1 - .7 * ss(end - .03, end, Y)); m = ss(1, .55, np.abs(X - cx) / ww) * (Y < end)
        L = L + (br - L) * m * .75; A = np.maximum(A, m)
    return np.dstack([L, L, L, A])

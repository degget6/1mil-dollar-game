"""Glasses, katana, scabbard, pendant, buckle, badge."""
from lib import *
def glasses(n=40):
    """Thin black rectangular frame, two lenses."""
    def bend(p):   # wraps slightly around the face and leans in at the bottom
        p = p.copy(); p[:, 1] += 3.2 * p[:, 0] ** 2 + (p[:, 2] - 1.545) * .10; return p
    parts = []; lens = []; w, h, r, e = .0248, .0144, .0050, V(.0362, -.1500, 1.5325)
    for s in (1, -1):
        L = []
        for a in np.linspace(0, 2 * np.pi, n, endpoint=False):
            c, q = math.cos(a), math.sin(a); k = 5.; m = (abs(c) ** k + abs(q) ** k) ** (-1 / k); x, z = c * m, q * m; L.append((x * w * (1 - .035 * (z < 0) * -z), 0, z * h))
        L = np.array(L); L[:, 0] *= s; P = bend(L + e * (s, 1, 1)); C = np.vstack([P, P[:2]]); th = .00115 + .0009 * ss(0, h, np.r_[L[:, 2], L[:2, 2]]); v, f, uv = tube(C, np.c_[th, th * 1.35], 8, False, flat=3.); parts.append((v, f)); c = P.mean(0); k = len(P); lens.append((np.vstack([P, c]), np.array([[i, (i + 1) % k, k, k] if s < 0 else [(i + 1) % k, i, k, k] for i in range(k)])))
        hinge = V(s * (e[0] + w + .0006), e[1], e[2] + h * .55); P = bend(np.array([hinge])); a = P[0]; arm = spline([a, a + V(s * .0035, .006, 0), V(s * .0655, -.10, 1.5405), V(s * .0700, -.060, 1.5415), V(s * .0705, -.030, 1.5380), V(s * .068, -.018, 1.525)], 18); v, f, uv = tube(arm, (.0008, .0017), 6, flat=3., side=(s, 0, 0)); parts.append((v, f))
        pad = spline([V(s * .0115, e[1] + .002, 1.5290), V(s * .0100, e[1] + .0055, 1.5262), V(s * .0088, e[1] + .0072, 1.5225)], 5); v, f, uv = tube(pad, [.0004, .0006, .0012, .0016, .0008], 6); parts.append((v, f))
    b = bend(spline([V(-.0118, e[1], 1.5365), V(-.005, e[1] - .0008, 1.5392), V(.005, e[1] - .0008, 1.5392), V(.0118, e[1], 1.5365)], 12)); v, f, uv = tube(b, (.0010, .0011), 8, flat=3.); parts.append((v, f)); return join(*parts), join(*lens)

# ---------------------------------------------------------------- katana and scabbard. Local space: origin in the fist, +Z towards the tip, -Y = cutting edge
HILT, BLADE = .125, .66
def sori(z): return .030 * np.clip(z / BLADE, 0, 1.1) ** 2          # curves back, towards the spine
def orient(p):
    v, f = p[:2]; f = np.asarray(f); s = (normals(v, f) * (v - v.mean(0))).sum(); return (v, f if s > 0 else f[:, ::-1])
def katana(n=26):
    out = {}; z = np.linspace(0, 1, n); G = HILT * .42 + .0125                                       # guard above the fist
    prof = []                                                                                       # blade: spine, flat, ridge, edge
    for t in np.r_[z * .93, .955, .98, 1.0]:
        tip = float(ss(.90, 1.0, t)); w = .0152 * (1 - .25 * t); th = .0034 * (1 - .3 * t) * (1 - .55 * tip); y0 = sori(t * BLADE); back = w * (1 - tip * .05); fr = -w * (1 - 1.96 * tip); fr = min(fr, back - .0004); rd = mix(back, fr, .36)
        prof.append([(0, y0 + back, 0), (th, y0 + back - .0022 * (1 - tip), 0), (th * 1.06, y0 + rd, 0), (0, y0 + fr, 0), (-th * 1.06, y0 + rd, 0), (-th, y0 + back - .0022 * (1 - tip), 0)]); prof[-1] = [(a, b, G + .010 + t * BLADE) for a, b, _ in prof[-1]]
    v, f, _ = grid(np.array(prof), True); out['blade'] = orient((v, f)); disc = lambda r, z0, z1, m=28, sq=2.6: tube([(0, 0, z0), (0, 0, z1)], (r, r * .92), m, flat=sq, side=(1, 0, 0))
    out['guard'] = orient(join(tube([(0, 0, G - .0005), (0, 0, G + .0008), (0, 0, G + .0040), (0, 0, G + .0053)], np.array([[.0335, .0300], [.0350, .0315], [.0350, .0315], [.0335, .0300]]), 32, flat=2.5, side=(1, 0, 0))[:2])); out['collar_'] = orient(tube([(0, .0004, G + .005), (0, .0006, G + .026)], (.0052, .0150), 14, flat=2.6, side=(1, 0, 0)))
    zs = np.linspace(-HILT * .54, G - .001, 22); rx = .0118 + .0010 * np.cos((zs - zs[0]) / (zs[-1] - zs[0]) * 2 * np.pi); out['hilt'] = orient(tube(np.c_[0 * zs, 0 * zs + .0006 * np.sin(zs * 40), zs], np.c_[rx, rx * 1.28], 20, flat=2.4, side=(1, 0, 0))); e = zs[0]
    out['pommel'] = orient(tube([(0, 0, e + .004), (0, 0, e + .001), (0, 0, e - .008), (0, 0, e - .012)], np.array([[.0132, .0165], [.0140, .0176], [.0138, .0172], [.0100, .0135]]), 20, flat=2.6, side=(1, 0, 0))); out['ferrule'] = orient(tube([(0, 0, G - .015), (0, 0, G - .001)], (.0137, .0172), 20, flat=2.5, side=(1, 0, 0))); return out
def scabbard(n=22, grip=.10):
    """Mouth up, origin where the hand holds it, body goes to +Z."""
    out = {}; t = np.linspace(0, 1, n); L = BLADE + .03; C = np.c_[0 * t, sori(t * BLADE), t * L - grip]; r = .0150 * (1 - .12 * t); out['sheath'] = orient(tube(C, np.c_[r * .72, r * 1.22], 18, flat=2.7, side=(1, 0, 0))); at = lambda q: np.array([np.interp(q, t, C[:, k]) for k in range(3)])
    band = lambda a, b, k: orient(tube([at(a), at(a) * .7 + at(b) * .3, at(b)], (.0150 * .78 * k, .0150 * 1.30 * k), 18, flat=2.7, side=(1, 0, 0))); out['mouth'] = band(0, .028, 1.); e = at(1); e0 = at(.90); out['tipcap'] = orient(tube([e0, mix(e0, e, .5), e, e + V(0, .0015, .010)], np.array([[.0108, .0172], [.0108, .0172], [.0100, .0160], [.0055, .0090]]), 18, flat=2.6, side=(1, 0, 0))); out['cordband'] = band(.215, .262, 1.12); return out
def ribbon_strip(P, w, n=18, up=(1, 0, 0), wave=.0):
    C = spline(P, n); T = unit(np.gradient(C, axis=0)); S = unit(np.cross(T, up)); t = np.linspace(0, 1, n); S = unit(S + np.outer(np.sin(t * 9) * wave, unit(np.cross(S[0], T[0])))); W = w * (1 - .15 * t); Q = np.stack([C - S * W[:, None], C + np.cross(S, T) * w * .18, C + S * W[:, None]], 1); return grid(Q)[:2]

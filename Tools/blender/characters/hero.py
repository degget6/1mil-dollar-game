import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from human import *
reset()
PAL = {'skin': ('#f4c6a6', MATTE), 'yellow': ('#e8bb2a', MATTE), 'wine': ('#7a2a46', MATTE), 'wine_d': ('#471528', MATTE), 'black': ('#23212e', MATTE), 'edge_g': ('#5b6278', MATTE),
       'pants': ('#201f2b', GLOSS), 'shoe': ('#1b1a24', GLOSS), 'sole': ('#0f0e15', MATTE), 'belt': ('#5a3a2a', MATTE), 'gold': ('#e2b04a', GLOSS), 'hair': ('#1f1c2d', MATTE), 'strand': ('#59659a', MATTE),
       'hair_in': ('#14121d', MATTE), 'glass': ('#100f16', MATTE), 'white': ('#fbf3ea', MATTE), 'iris': ('#7d4a22', MATTE), 'iris2': ('#cf9440', MATTE), 'pupil': ('#120c10', MATTE), 'spark': ('#ffffff', MATTE),
       'lash': ('#17121a', MATTE), 'brow': ('#1d1822', MATTE), 'lip': ('#b0646f', MATTE), 'lip2': ('#914a57', MATTE), 'lipline': ('#5c2836', MATTE), 'shine': ('#d9a0a4', MATTE), 'nose': ('#b9775f', MATTE), 'lid': ('#d99d80', MATTE),
       'gem': ('#cf2b30', GLOSS), 'chain': ('#d9b04a', MATTE), 'badge': ('#e9e2d6', MATTE), 'ink': ('#2a2733', MATTE), 'glove': ('#24222e', MATTE), 'glove2': ('#3b384b', MATTE), 'ribbon': ('#d8342c', MATTE),
       'sheath': ('#1c1a26', GLOSS), 'blade': ('#cfd6e6', GLOSS), 'edge': ('#f4f7ff', GLOSS), 'wrap': ('#e8bb2a', MATTE), 'bolt': ('#3a2f52', MATTE)}
SH, EL, WR = (.158, .006, 1.362), (.332, .018, 1.168), (.492, -.016, .996)
J = joints(hip=(.088, 0, .90), knee=(.099, -.014, .50), ankle=(.106, .018, .118), toe=(.112, -.13, .02), sh=SH, el=EL, wr=WR, hips=(0, 0, .93), spine=(0, 0, 1.04),
           chest=(0, 0, 1.17), neck=(0, .008, 1.42), head=(0, -.004, 1.49), top=(0, -.004, 1.73),
           extra={'Ribbon_1': ((-.135, .17, 1.36), (-.15, .19, 1.24), 'Chest'), 'Ribbon_2': ((-.15, .19, 1.24), (-.16, .20, 1.10), 'Ribbon_1')})
rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p
BW = body_w(J)

# ---------------------------------------------------------------- torso, top, neck
def bust(x, y, z, th): return -.012 * gauss(x, .085) ** 1.5 * gauss(z - 1.255, .048) * (1 if y < 0 else 0)   # one soft form, no cleft
T = Torso([(1.00, .134, .092, .096, 0, 2.2), (1.055, .114, .086, .082, 0, 2.2), (1.12, .117, .088, .083, 0, 2.2), (1.20, .134, .100, .092, 0, 2.3), (1.27, .148, .108, .098, 0, 2.3), (1.33, .150, .096, .097, 0, 2.3),
           (1.37, .136, .078, .087, .002, 2.2), (1.40, .098, .060, .070, .005, 2.1), (1.425, .060, .047, .055, .008, 2.0), (1.45, .0465, .043, .048, .006, 2.0), (1.50, .0425, .042, .046, .000, 2.0), (1.53, .0425, .042, .048, -.002, 2.0)], bust)
cols = np.concatenate([np.linspace(0, 45, 8)[:-1], np.linspace(45, 180, 9)[:-1]]); th = np.radians(np.r_[cols, 360 - np.r_[cols, 180][::-1][:-1]]); th = np.unique(np.round(th, 6))
rows = [(1.01, 1.01), (1.05, 1.05), (1.09, 1.09), (1.13, 1.13), (1.17, 1.165), (1.205, 1.195), (1.24, 1.220), (1.275, 1.240), (1.31, 1.257), (1.35, 1.270), (1.385, 1.281), (1.41, 1.290), (1.422, 1.330), (1.437, 1.375), (1.455, 1.425), (1.48, 1.475), (1.52, 1.52)]
def rz(j, t):
    s, f = rows[j]; d = abs((t + math.pi) % (2 * math.pi) - math.pi); return s - (s - f) * max(0, 1 - d / math.radians(47))
P = np.array([[T(t, rz(j, t)) for t in th] for j in range(len(rows))])
def skin_paint(z, p, n, c):
    if z != 'skin': return None
    c = mix(c, hexc('#d98f78'), (.55 * sstep(1.50, 1.47, p[:, 2]) * sstep(1.40, 1.46, p[:, 2]))[:, None])          # shadow under the chin
    c = mix(c, hexc('#e8a184'), (.35 * gauss(np.linalg.norm(p - V(*EL) * np.sign(p[:, :1] + 1e-9) ** V(1, 0, 0), axis=1), .035))[:, None])  # warm elbows
    return c
def top_paint(z, p, n, c):
    if z == 'skin': return skin_paint(z, p, n, c)
    return c * (1 + .12 * gauss(p[:, 2] - 1.30, .05) - .14 * sstep(1.20, 1.06, p[:, 2]) + .05 * np.sin(p[:, 2] * 90 + p[:, 0] * 25))[:, None]
add(grid(P, lambda j, i: 'wine' if j < 11 else 'skin'), BW).paint(top_paint)
def loop_tube(pts, r, n, zone, out=0.0, cen=None):
    pts = np.asarray(pts); m = len(pts); rr = []; cen = pts.mean(0) if cen is None else cen
    for i in range(m):
        t = norm(pts[(i + 1) % m] - pts[i - 1]); o = norm(pts[i] - cen - t * ((pts[i] - cen) @ t)); b = np.cross(t, o); a = np.linspace(0, 2 * np.pi, n, endpoint=False)
        rr.append(pts[i] + o * out + np.outer(np.cos(a), o) * r + np.outer(np.sin(a), b) * r)
    R = np.array(rr); R = np.concatenate([R, R[:1]]); g = grid(R[:-1], zone, caps=(False, False)); k = (m - 1) * n
    g.f += [(k + i, k + (i + 1) % n, (i + 1) % n, i) for i in range(n)]; g.z += [zone] * n; return g
def band(a, b, off, zone, w, cen, wrap=False):   # one-sided ribbon: the game's outline pass never sees it from the front, so it stays thin
    a, b = np.asarray(a, float), np.asarray(b, float); m = (a + b) / 2; o = np.array([norm(q - V(*cen)) for q in m]) * off; p = grid(np.array([a + o * .6, m + o * 1.3, b + o * .6]), zone, wrap=wrap, caps=(False, False), closed=False)
    if (vnormals(p.v, p.f) * (p.v - V(*cen))).sum() < 0: p.f = [q[::-1] for q in p.f]
    return add(p, w)
nz = lambda t: rz(11, t); band([T(t, nz(t) + .001) for t in th], [T(t, nz(t) - .009) for t in th], .003, 'wine_d', BW, (0, 0, 1.33), True)

# ---------------------------------------------------------------- vest
def op(z): return math.radians(interp([(1.03, 50), (1.15, 46), (1.28, 43), (1.36, 40), (1.43, 40)], z)[0, 0])
AC, AR = (math.pi / 2, 1.325), (math.radians(35), .067)
def vpt(t, z):
    fl = float(sstep(1.22, 1.03, z)); d = min(t, 2 * math.pi - t); off = .013 + fl * (.020 + .006 * math.sin(t * 11)) + .003 * math.sin(t * 7 + z * 30) * float(sstep(1.32, 1.2, z)) - .006 * float(sstep(1.38, 1.42, z))
    return T(t, z, off)
nc, vz = 45, [1.022, 1.032, 1.058, 1.066, 1.10, 1.14, 1.18, 1.215, 1.245, 1.27, 1.295, 1.32, 1.345, 1.37, 1.39, 1.405, 1.42]
par = [[(mix(op(z), 2 * math.pi - op(z), i / (nc - 1)), z) for i in range(nc)] for z in vz]
def hole(t, z): t = min(t, 2 * math.pi - t); return math.hypot((t - AC[0]) / AR[0], (z - AC[1]) / AR[1])
f = []; zz = []; used = {}
for j in range(len(vz) - 1):
    for i in range(nc - 1):
        q = [(j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i)]
        if hole(*np.mean([par[a][b] for a, b in q], 0)) < 1 or vz[j] >= 1.39 and min(par[j][i][0], 2 * math.pi - par[j][i + 1][0]) < math.radians(72): continue
        f.append(tuple(a * nc + b for a, b in q)); zz.append('black' if j < 3 or vz[j] > 1.36 and min(i, nc - 2 - i) < 5 or vz[j] > 1.38 else 'yellow')
edge = {}
for q in f:
    for a, b in zip(q, q[1:] + q[:1]): edge[(a, b)] = 1
flat = [p for r in par for p in r]; rim = {a for (a, b) in edge if (b, a) not in edge} | {b for (a, b) in edge if (b, a) not in edge}
for i in rim:
    t, z = flat[i]
    if hole(t, z) < 1.6 and 1.24 < z < 1.41 and min(i % nc, nc - 1 - i % nc) > 1:
        k = 1 / hole(t, z); c = AC[0] if t < math.pi else 2 * math.pi - AC[0]; flat[i] = (c + (t - c) * k, AC[1] + (z - AC[1]) * k)
vest_o = clean(Part([vpt(*p) for p in flat], f, zz, False)); VB = bvh(vest_o)
def vest_paint(z, p, n, c):
    if z != 'yellow': return None
    c = mix(c, hexc('#94781f'), (.62 * sstep(1.20, 1.05, p[:, 2]) + .25 * sstep(.4, -.4, n[:, 2]))[:, None].clip(0, 1)); return mix(c, hexc('#f3d95a'), (.6 * sstep(1.27, 1.39, p[:, 2]))[:, None])
add(thicken(vest_o, .012, inner='black', keep=lambda k: False), BW).paint(vest_paint).ao = .5   # less baked shadow: it would push yellow to orange
for s in (0, 1):
    a = np.linspace(0, 2 * np.pi, 26, endpoint=False); c = AC[0] if s == 0 else 2 * math.pi - AC[0]
    lp = np.array([vpt(c + AR[0] * math.cos(q), AC[1] + AR[1] * math.sin(q)) for q in a]); add(loop_tube(lp, .0065, 5, 'black', -.002), BW)
# collar: two flat pointed flaps in front, a low fold behind the neck
CA = np.r_[30, 36, 42, 48, 54, 60, 68, 80, 95, 115, 135, 157]; CA = np.r_[CA, 180, 360 - CA[::-1]]; CP = np.zeros((8, len(CA), 3))
for i, a in enumerate(CA):
    d = min(a, 360 - a); sg = 1 if a <= 180 else -1; zi = interp([(30, 1.402), (62, 1.404), (100, 1.418), (180, 1.424)], d)[0, 0]; zo = interp([(30, 1.283), (36, 1.300), (60, 1.374), (68, 1.381), (100, 1.380), (180, 1.366)], d)[0, 0]
    zk = lambda k: mix(interp([(30, 1.402), (60, 1.402)], 30)[0, 0], 1.283, k); fx = lambda k: min(range(10, 80), key=lambda a_: abs(T(math.radians(a_), zk(k), .0205)[0] - mix(.047, .083, k)))   # the front edge is a straight line from the neck to the point
    tp = lambda k: math.radians((lambda q: q if sg > 0 else 360 - q)(d + (fx(k) - 30) * float(sstep(66, 30, d))))
    rl = float(sstep(30, 70, d)); CP[0, i] = T(tp(0), zi - .008, .002); CP[1, i] = V(*T(tp(0), zi, .009)) + V(0, 0, .007 * rl); CP[2, i] = V(*T(tp(0), zi, .0165)) + V(0, 0, .006 * rl)
    for j, k in enumerate((.2, .4, .6, .8, 1)): CP[3 + j, i] = T(tp(k), mix(zi, zo, k), .0205)
add(thicken(grid(CP, 'black', wrap=False, caps=(False, False), closed=False), -.006, keep=lambda k: False), BW).paint(lambda z, p, n, c: mix(c, hexc('#4c5268'), (.45 * sstep(.2, .9, n[:, 2]))[:, None]))
for s in (1, -1):   # grey stitched edge, as in the picture
    ii = [i for i, a in enumerate(CA) if (a <= 68 if s > 0 else a >= 292)]; ii = ii if s > 0 else ii[::-1]; e = np.array([CP[j, ii[0]] for j in range(3, 8)] + [CP[7, i] for i in ii[1:]]); q = np.array([CP[min(j, 6), ii[1]] * .5 + CP[min(j, 6), ii[0]] * .5 for j in range(3, 8)] + [CP[6, i] * .35 + CP[7, i] * .65 for i in ii[1:]])
    band(e, mix(e, q, .8), .003, 'edge_g', BW, (0, .03, 1.32))

# ---------------------------------------------------------------- decal helper on any surface
def stick(surf, o, ax, ay, d, pts, faces, zone, off, w):
    o, ax, ay, d = (np.asarray(q, float) for q in (o, ax, ay, d)); v = []
    for a, b in pts:
        p = o + ax * a + ay * b; h, n, _, _ = surf.ray_cast(Vector(p - d * .2), Vector(d))
        if h is None: h = Vector(p); n = Vector(-d)
        if n.dot(Vector(d)) > 0: n = -n
        v.append(np.array(h) + np.array(n) * off)
    p = Part(v, faces, zone, False)
    if vnormals(p.v, p.f).sum(0) @ d > 0: p.f = [q[::-1] for q in p.f]
    return add(p, w)
def envelope(surf, o, ax, ay, d, w, h, wt, rot=0.0):
    c, s = math.cos(rot), math.sin(rot); ax, ay = np.asarray(ax) * c + np.asarray(ay) * s, np.asarray(ay) * c - np.asarray(ax) * s
    g = [(x * w, y * h) for y in (-.5, -.17, .17, .5) for x in (-.5, -.25, 0, .25, .5)]; gf = [(j * 5 + i, j * 5 + i + 1, j * 5 + i + 6, j * 5 + i + 5) for j in range(3) for i in range(4)]
    k = 1 + .16 * h / w
    stick(surf, o, ax, ay, d, [(a * (1 + .16 * h / w), b * 1.16) for a, b in g], gf, 'ink', .0022, wt); stick(surf, o, ax, ay, d, g, gf, 'badge', .0036, wt)
    l = .075 * h
    for sg in (1, -1): stick(surf, o, ax, ay, d, [(sg * .5 * w, .5 * h), (sg * .25 * w, .2 * h), (0, -.08 * h), (0, -.08 * h - l * 1.6), (sg * .25 * w, .2 * h - l * 1.6), (sg * .5 * w, .5 * h - l * 1.6)], [(0, 1, 4, 5), (1, 2, 3, 4)], 'ink', .0048, wt)
envelope(VB, (.098, 0, 1.262), (1, 0, 0), (0, 0, 1), norm((-.35, 1, 0)), .036, .025, BW)

envelope(VB, (.040, 0, 1.315), (-1, 0, 0), (0, 0, 1), (0, -1, 0), .092, .062, BW, math.radians(-7))
# ---------------------------------------------------------------- arms and hands
def arm(S):   # slim but athletic
    g = 1 if S == 'L' else -1; s, e, w = (V(q[0], q[1], q[2]) for q in (SH, EL, WR)); L = lambda a, b, t: a + (b - a) * t
    k = [(*(s + norm(s - e) * .004), .046, .047), (*L(s, e, .14), .0465, .048), (*L(s, e, .34), .0415, .043), (*L(s, e, .6), .0365, .038), (*L(s, e, .85), .0325, .034), (*e, .0322, .0335),
         (*L(e, w, .13), .0345, .035), (*L(e, w, .3), .0345, .0355), (*L(e, w, .6), .0275, .029), (*L(e, w, .88), .0212, .024), (*L(e, w, 1.04), .021, .024)]
    k = [(*q[:3], q[3] * .94, q[4] * .94) for q in k]; p = tube(k, 14, 17, 'skin', side=(0, 1, 0), round_=(.8, 0)); return p if g == 1 else p.mirrored()
AL = arm('L'); ab = bvh(AL)
add(AL, arm_w(J, 'L')).paint(skin_paint); add(arm('R'), arm_w(J, 'R')).paint(skin_paint)
u = norm(V(*EL) - V(*SH)); o = V(*SH) + u * .115; dd = norm(np.cross(u, (0, 1, 0))); dd = dd if dd[0] < 0 else -dd; dd = norm(dd + V(0, .35, 0))
stick(ab, o, (0, -1, 0), -u, dd, [(.004, .036), (.022, .036), (.010, .008), (.022, .010), (-.012, -.040), (-.001, -.004), (-.016, -.004)], [(0, 1, 2, 6), (6, 2, 5), (2, 3, 5), (3, 4, 5)], 'bolt', .0034, arm_w(J, 'L'))
HK = 1.08
def hand(S, pose):
    gf = []; base = [palm('glove', 16, 9), ball((-.002, 0, .0008), .0252, 'glove', 12, 8)]; tips = []; wt = arm_w(J, S, wr=.022); fl = {}
    for nme in FINGERS:
        pth, r = finger_path(nme, pose, 1.0, 2.2); q = np.array(pth); fl[nme] = (q, r); ss = np.linspace(0, 1, len(q)); at = lambda t: interp(np.c_[ss, q], t)[0]
        cut = .40 if pose == 'grip' else .36; gf.append(tube([(*at(t), r * 1.10, r * 1.12) for t in np.linspace(0, cut, 5)], 8, 4, 'glove', side=(0, 1, 0), round_=(0, .15)))
        tips.append(tube([(*at(t), r * (1.02 - .16 * t), r * (1.0 - .2 * t)) for t in np.linspace(cut * .75, 1, 7)], 8, 7, 'skin', side=(0, 1, 0), round_=(0, .9)))
    pth, r = thumb_path(pose); q = np.array(pth); ss = np.linspace(0, 1, len(q)); at = lambda t: interp(np.c_[ss, q], t)[0]
    base.append(tube([(*at(t), r * mix(1.35, 1.12, t * 2), r * mix(1.3, 1.12, t * 2)) for t in np.linspace(0, .5, 5)], 10, 8, 'glove', side=(0, 0, 1)))
    tips.append(tube([(*at(t), r * (1.06 - .2 * t), r * (1.0 - .2 * t)) for t in np.linspace(.4, 1, 6)], 8, 7, 'skin', side=(0, 0, 1), round_=(0, .9)))
    gl = remesh(merge(base), .0022, 390, 5, 'glove'); cuff = tube([(-.030, 0, .0005, .0262, .0222), (-.024, 0, .0005, .0282, .0238), (-.012, 0, .0005, .0282, .0238), (-.006, 0, .0008, .0268, .0225)], 16, 4, 'glove2', side=(0, 1, 0), round_=(0, 0))
    for p in [gl, cuff] + gf + tips: add(to_hand(J, S, p, HK), wt)
    gl.paint(lambda z, p, n, c: mix(c, hexc('#4a4760'), (.5 * sstep(.1, .8, -(n @ hand_axes(J, S)[2])))[:, None]))
    for p in gf: p.paint(lambda z, p, n, c: mix(c, hexc('#4a4760'), .30))
    for p in tips: p.paint(lambda z, p, n, c: mix(c, hexc('#e79c80'), .22))
hand('R', 'grip'); hand('L', 'relax')

# ---------------------------------------------------------------- trousers, belt, shoes
def crease(p, t, cx, cy):
    z = p[2]; k = .035 * math.sin(z * 190 + 2 * math.sin(t)) * float(gauss(z - .165, .035)) + .022 * math.sin(z * 150 + 1.5 * math.cos(t)) * float(gauss(z - .51, .04)) * (1 if math.cos(t) < .3 else .3)
    return V(cx + (p[0] - cx) * (1 + k), cy + (p[1] - cy) * (1 + k), z)
PEL = [(1.045, .118, .090, .088, 0, 2.2), (1.01, .130, .095, .097, 0, 2.2), (.97, .146, .098, .106, .002, 2.2), (.92, .161, .099, .112, .004, 2.2), (.87, .168, .096, .109, .004, 2.2), (.85, .168, .092, .104, .004, 2.2)]
LEG = [(.85, .089, .003, .080, .090, .100), (.80, .092, .001, .0805, .087, .097), (.72, .094, -.002, .074, .082, .083), (.62, .097, -.006, .062, .071, .067), (.55, .099, -.010, .0535, .061, .056), (.50, .0995, -.012, .0505, .056, .050),
       (.44, .100, -.006, .0485, .048, .056), (.37, .102, .002, .0495, .044, .062), (.28, .104, .008, .042, .038, .052), (.19, .1055, .014, .033, .033, .038), (.135, .106, .017, .0305, .034, .034)]
def gloss_paint(z, p, n, c):
    x = np.abs(p[:, 0]); a = np.arctan2((x - .096), -p[:, 1]); lz = p[:, 2]
    st = gauss(a - .55, .20) * (sstep(.52, .60, lz) * sstep(.88, .78, lz) + .9 * sstep(.18, .24, lz) * sstep(.47, .38, lz)); bk = gauss(np.abs(a) - 2.55, .22) * (sstep(.55, .62, lz) * sstep(.86, .78, lz) + sstep(.24, .30, lz) * sstep(.46, .40, lz))
    hip = gauss(x - .125, .03) * gauss(lz - .955, .022) * .6
    c = mix(c, hexc('#a3b6ea'), (.72 * np.clip(st + hip, 0, 1) + .42 * bk)[:, None]); return mix(c, hexc('#7a4a52'), (.30 * gauss(a - 1.75, .22) * sstep(.2, .5, lz))[:, None])
add(pants([(1.022, *interp(PEL, 1.022)[0])] + PEL[1:], LEG, .85, K=12, m=5, prow=7, lz=list(np.linspace(.82, .58, 7)) + [.54, .51, .485, .455, .42, .38, .33, .28, .235, .20, .175, .155, .138], deform=crease), leg_w(J)).paint(gloss_paint)
def ring_band(z0, z1, off, n, zone, tq=.006):
    r = [[(*spt(t, *(interp(PEL if z < 1.03 else T.k, z)[0][:3] + o), 0, 2.2), z) for t in np.linspace(0, 2 * np.pi, n, endpoint=False)] for z, o in ((z0, off - .01), (z0, off), (z1, off), (z1, off - .01))]
    return grid(np.array(r), zone, caps=(True, True))
add(ring_band(1.004, 1.044, .009, 26, 'belt'), chain('Hips', [(J['Spine'][0], (0, 0, 1), .05, 'Spine')]))
bw = chain('Hips', [(J['Spine'][0], (0, 0, 1), .05, 'Spine')])
add(box((0, -.106, 1.024), (.046, .012, .044), 'gold', bevel=.005), bw); add(box((0, -.1125, 1.024), (.022, .004, .020), 'ink', bevel=.002), bw)
for S in ('L', 'R'):
    st = [(.052, .072, .105, .016), (.046, .066, .135, .026), (.026, .062, .158, .0315), (.004, .058, .158, .0325), (-.018, .053, .132, .0325), (-.045, .040, .104, .0330), (-.075, .021, .078, .0370), (-.105, .010, .061, .0385), (-.132, .007, .049, .0350), (-.155, .008, .040, .0265), (-.170, .012, .033, .014)]
    R = []
    for y, b, t, w in st:
        r = []
        for q in np.linspace(0, 2 * np.pi, 14, endpoint=False):
            s, c = math.sin(q), math.cos(q); zz = (b + t) / 2 + (t - b) / 2 * math.copysign(abs(c) ** .8, c); r.append((.107 + (.006 * sstep(0, -.17, y)) + s * w * (1 - .22 * max(0, c)), y, zz))
        R.append(r)
    sh = grid(np.array(R), 'shoe'); hl = tube([(.106, .040, .085, .021, .017), (.106, .040, .05, .015, .013), (.106, .038, .004, .0105, .011)], 10, 5, 'shoe', round_=(0, 0))
    so = tube([(.111, -.045, .030, .026, .005), (.112, -.08, .012, .036, .005), (.113, -.12, .005, .036, .004), (.1135, -.160, .008, .019, .004)], 6, 5, 'sole', side=(1, 0, 0))
    for p in (sh, hl, so):
        p = p if S == 'L' else p.mirrored(); add(p, rigid('Foot_' + S)).paint(lambda z, p, n, c: mix(c, hexc('#93a2cc'), (.65 * gauss(np.abs(p[:, 0]) - .118, .010) * sstep(.2, .8, n[:, 2]) * sstep(.02, -.03, p[:, 1]))[:, None]) if z == 'shoe' else None)

# ---------------------------------------------------------------- head and face
HC = V(0, -.008, 0); LZ = lambda z: z if z > 1.587 else 1.587 - (1.587 - z) * .80   # shorter lower face: younger and softer than the first version
HK_ = [(1.470, .012, .068, .010, 2.0), (1.474, .0205, .076, .020, 2.0), (1.482, .0315, .0835, .035, 2.0), (1.495, .0420, .0865, .050, 2.05), (1.515, .0520, .0865, .066, 2.1), (1.54, .0600, .0855, .078, 2.15), (1.565, .0665, .086, .085, 2.2), (1.59, .069, .0865, .090, 2.25), (1.62, .071, .0885, .093, 2.25),
       (1.65, .0695, .086, .091, 2.2), (1.675, .0615, .075, .081, 2.1), (1.695, .045, .054, .060, 2.0), (1.706, .024, .028, .030, 2.0)]
HK_ = [(LZ(k[0]), *k[1:]) for k in HK_]
def face(x, y, z):   # soft forms only: no overhangs, or the game's outline draws dark spots on the face
    fr = float(sstep(.02, -.05, y)); ax = abs(x); d = 0
    d += .0135 * gauss(x, mix(.0045, .0068, float(sstep(1.590, 1.562, z)))) * float(sstep(1.604, 1.562, z)) ** 1.3 * float(sstep(1.5470, 1.5600, z))   # slim nose
    d += .0022 * gauss(ax - .0080, .0042) * gauss(z - 1.5560, .0050) - .0062 * gauss(ax - .031, .018) * gauss(z - 1.587, .0135)
    d += .0030 * gauss(ax - .046, .016) * gauss(z - 1.562, .013) + .0032 * gauss(x, .019) * gauss(z - 1.5310, .011) - .0010 * gauss(x, .016) * gauss(z - 1.5160, .005) + .0030 * gauss(x, .015) * gauss(z - 1.5040, .008)
    return d * fr
fc = np.r_[np.linspace(0, 58, 17), [68, 80, 95, 115, 140, 180]]; ft = np.radians(np.r_[fc, 360 - fc[1:-1][::-1]])
fzs = np.array([LZ(z) for z in np.r_[1.470, 1.474, 1.480, np.linspace(1.487, 1.625, 27), 1.645, 1.67, 1.69, 1.703]])
FP = []
for z in fzs:
    a, bf, bb, e = interp(HK_, z)[0]; r = []
    for t in ft: x, y = spt(t, a, bf, bb, HC[1], e); r.append((x, y - face(x, y, z), z))
    FP.append(r)
def face_paint(z, p, n, c):   # p comes already widened, so go back to the profile space above
    ax = np.abs(p[:, 0]) / 1.18; x = p[:, 0] / 1.18; z = (p[:, 2] - 1.467) / 1.05 + 1.47; fr = 1.0 * (p[:, 1] < -.02); M = lambda c, h, k: mix(c, hexc(h), np.clip(k, 0, 1)[:, None])
    c = M(c, '#eb9f8c', .42 * gauss(ax - .043, .012) * gauss(z - 1.553, .010) * fr); c = M(c, '#fbdcc2', .55 * gauss(ax - .044, .010) * gauss(z - 1.567, .006) * fr)      # blush, cheekbone light
    c = M(c, '#d9a084', .50 * gauss(ax - .031, .016) * gauss(z - 1.6015, .0055) * fr); c = M(c, '#d99a80', .40 * gauss(ax - .0088, .0030) * gauss(z - 1.570, .013) * fr)   # eyelid, sides of the nose
    c = M(c, '#d08a74', .55 * gauss(x, .007) * gauss(z - 1.5500, .0028) * fr + .45 * gauss(x, .011) * gauss(z - 1.5165, .0030) * fr); c = M(c, '#fde3cc', .6 * gauss(x, .0030) * sstep(1.556, 1.566, z) * sstep(1.602, 1.588, z) * fr)
    return M(c, '#d79279', .45 * sstep(1.510, 1.492, z) + .28 * sstep(.052, .066, ax) * sstep(1.60, 1.53, z))
hd = grid(np.array(FP), 'skin'); hd = clean(Part(hd.v, [q for q in hd.f if not (np.mean([hd.v[i][1] for i in q]) > .025 and np.mean([hd.v[i][2] for i in q]) > 1.515)], 'skin')); hd.closed = False; add(hd, rigid('Head')).paint(face_paint); FB = bvh(hd); HW = rigid('Head')
def dec(x0, x1, top, bot, nx, nz, zone, off, bulge=0.0, mirror=False):
    for s in ((1, -1) if mirror else (1,)): add(decal(FB, x0 if s == 1 else -x1, x1 if s == 1 else -x0, (lambda x: top(abs(x))) if mirror else top, (lambda x: bot(abs(x))) if mirror else bot, nx, nz, zone, off, bulge), HW)
E0, E1 = .0125, .0500; eu = lambda x: min(max((x - E0) / (E1 - E0), 0), 1)
etop = lambda x: 1.5830 + .0050 * eu(x) + .0092 * max(0, math.sin(math.pi * eu(x) ** .86)) ** .60
ebot = lambda x: 1.5830 + .0050 * eu(x) - .0092 * max(0, math.sin(math.pi * eu(x) ** 1.12)) ** .75
dec(E0, E1, etop, ebot, 13, 4, 'white', .0010, mirror=True)
def disc(cx, cz, r, zone, off, n=9, sx=.89, clip=True, both=True):
    for s in ((1, -1) if both else (1,)):
        c = lambda x: math.sqrt(max(r * r - ((abs(x) if both else x) - cx) ** 2 / sx ** 2, 0))
        t = (lambda x: min(cz + c(x), etop(abs(x)) - .0002)) if clip else (lambda x: cz + c(x)); b = (lambda x: max(cz - c(x), ebot(abs(x)) + .0002)) if clip else (lambda x: cz - c(x))
        x0, x1 = (cx - r * sx, cx + r * sx); x0, x1 = (x0, x1) if s == 1 else (-x1, -x0); xs = (x0 + x1) / 2 - (x1 - x0) / 2 * np.cos(np.linspace(0, math.pi, n)); k = (x1 - x0) / (n - 1)
        m = lambda x: float(np.interp(x, x0 + k * np.arange(n), xs)); p = decal(FB, x0, x1, lambda x: max(t(m(x)), b(m(x)) + 1e-5), lambda x: b(m(x)), n, 3, zone, off); p.v[:, 0] = np.tile(xs, 3); add(p, HW)   # round, not faceted
IX, IZ = .0312, 1.5872
disc(IX, IZ, .0112, 'pupil', .0014, 13); disc(IX, IZ, .0100, 'iris', .0018, 13); disc(IX, IZ - .0030, .0068, 'iris2', .0021, 11); disc(IX, IZ, .0048, 'pupil', .0025, 9)
for s in (1, -1): disc(s * IX + .0036, IZ + .0040, .0030, 'spark', .0031, 7, clip=False, both=False); disc(s * IX - .0040, IZ - .0050, .0014, 'spark', .0031, 5, clip=False, both=False)
W1 = E1 + .0065; lt = lambda x: etop(min(x, E1)) + .0012 + .0042 * float(sstep(E0, E0 + .020, x)) * float(sstep(W1, E1 - .004, x)) + max(0, x - E1) * .85; lb = lambda x: etop(min(x, E1)) - .0012 + max(0, x - E1) * 1.05
dec(E0 - .001, W1, lt, lambda x: min(lb(x), lt(x) - .0002), 15, 2, 'lash', .0034, mirror=True)
dec(E0 + .008, E1, lambda x: ebot(x) + .0002, lambda x: ebot(x) - .0011, 9, 2, 'nose', .0014, mirror=True)
B0, B1 = .0135, .0545; bu = lambda x: (abs(x) - B0) / (B1 - B0)
for s, lift in ((1, .0034), (-1, .0)):   # one brow rides higher: cocky, not angry
    bc = lambda x, l=lift: float(interp([(0, 1.6085 + l * .5), (.35, 1.6128 + l), (.66, 1.6150 + l * 1.2), (1, 1.6098 + l * .8)], bu(x))[0, 0]); bh = lambda x: .0030 * (1 - .88 * float(sstep(.40, 1.0, bu(x)))) * (.75 + .25 * float(sstep(0, .15, bu(x))))
    x0, x1 = (B0, B1) if s == 1 else (-B1, -B0); add(decal(FB, x0, x1, lambda x: bc(x) + bh(x), lambda x: bc(x) - bh(x), 13, 2, 'brow', .0022), HW)
# lips with a slight one-sided smirk
LW = .0215; sm = lambda x: .0016 * (x / LW) ** 2 + .0026 * max(0, x / LW) ** 1.6
lm = lambda x: 1.5320 + sm(x) - .0010 * float(gauss(x, .005))
lu = lambda x: lm(x) + .0084 * max(0, 1 - (abs(x) / LW) ** 1.5) - .0020 * float(gauss(x, .0034)); ld = lambda x: lm(x) - .0108 * max(0, 1 - (abs(x) / LW) ** 2.1) ** .85
add(decal(FB, -LW, LW, lambda x: max(lu(x), lm(x) + .0001), lm, 17, 3, 'lip2', .0008, .0008), HW); add(decal(FB, -LW * .96, LW * .96, lm, lambda x: min(ld(x), lm(x) - .0001), 17, 4, 'lip', .0008, .0014), HW)
add(decal(FB, -.0062, .0072, lambda x: 1.5262 + .0011 * math.sqrt(max(0, 1 - ((x - .0005) / .0068) ** 2)), lambda x: 1.5262 - .0011 * math.sqrt(max(0, 1 - ((x - .0005) / .0068) ** 2)), 7, 2, 'shine', .0030), HW)
add(decal(FB, -LW * 1.10, LW * 1.24, lambda x: lm(x) + .0008, lambda x: lm(x) - .0008, 17, 2, 'lipline', .0026), HW)
for s in (1, -1): add(decal(FB, s * .0062 - .0021, s * .0062 + .0021, lambda x: 1.5528 + .10 * (abs(x) - .0062), lambda x: 1.5512 + .10 * (abs(x) - .0062), 3, 2, 'nose', .0010), HW)
# glasses: thin rounded rectangles bent round the face
GY = -.1035
GH = .0023   # half width of the frame; one-sided strips, so the 1.9 px outline of the game is not added
def gpt(x, z): return (x, GY + 5.72 * max(0, abs(x) - .012) ** 2, z)
def gstrip(path, wide, wrap=False, out=(0, -1, 0)):
    p, w = np.asarray(path, float), np.asarray(wide, float); g = grid(np.array([p - w, p + V(*out) * .0007, p + w]), 'glass', wrap=wrap, caps=(False, False), closed=False)
    if vnormals(g.v, g.f).sum(0) @ V(*out) < 0: g.f = [q[::-1] for q in g.f]
    return add(g, HW)
def lens(s):
    x0, x1, z0, z1, r = .0082, .0565, 1.5665, 1.6030, .0062; p = []
    for cx, cz, a0 in ((x1 - r, z1 - r, 0), (x0 + r, z1 - r, 90), (x0 + r, z0 + r, 180), (x1 - r, z0 + r, 270)):
        for a in (0, 30, 60, 90): q = math.radians(a0 + a); p.append((cx + r * math.cos(q), cz + r * math.sin(q)))
    d = []
    for i, a in enumerate(p):  # extra points on the long edges keep the bend smooth
        b = p[(i + 1) % len(p)]; d.append(a)
        if math.dist(a, b) > .02: d += [tuple(mix(np.array(a), np.array(b), t)) for t in (.25, .5, .75)]
    return np.array([gpt(s * x, z + .0022 * (x - .03) / .03) for x, z in d])
for s in (1, -1):
    L_ = lens(s); d = np.roll(L_, -1, 0) - np.roll(L_, 1, 0); gstrip(L_, [norm(np.cross(q, (0, 1, 0))) * GH for q in d], True)
    e = V(*gpt(s * .0575, 1.5985)); gstrip([e, V(s * .066, e[1] + .012, 1.5985), V(s * .0725, -.045, 1.5975), V(s * .0745, .0, 1.595)], [(0, 0, GH)] * 4, out=(s, -.6, 0))
gstrip([gpt(x, 1.5925 + .0022 * math.cos(x / .0095 * math.pi / 2)) for x in np.linspace(-.0095, .0095, 7)], [(0, 0, GH)] * 7)

# ---------------------------------------------------------------- hair
FE = 40.0; hc = np.r_[np.linspace(0, FE, 11), FE + 2.2, np.linspace(FE + 9, 180, 17)]; ht = np.radians(np.r_[hc, 360 - hc[1:-1][::-1]]); NH = len(ht)
HA = [(1.45, .101, .100, .100), (1.48, .1025, .103, .104), (1.53, .1000, .106, .108), (1.58, .0955, .1065, .110), (1.63, .0915, .106, .108)]
def hem(k):
    d = min(math.degrees(ht[k]), 360 - math.degrees(ht[k]))
    if d <= FE + .1: return 1.6245 + (-.0036, .0012, .0046)[(k if k < NH / 2 else NH - k) % 3] + .0040 * (d / FE) ** 2   # soft uneven zigzag
    return mix(1.4730, 1.4820, float(sstep(50, 130, d)))
def hp(k, phi=None, u=None):
    t = ht[k]; groove = [.5, .2, -.5, .2][(k if k <= NH / 2 else NH - k) % 4]
    if phi is not None: a, bf, bb = interp(HA, 1.63)[0]; z = 1.632 + .117 * math.cos(phi); s = math.sin(phi) ** .86; am = .0022 * s
    else: z = mix(1.632, hem(k), u); a, bf, bb = interp(HA, z)[0]; s = 1; am = .0028; 
    x, y = spt(t, a * s, bf * s, bb * s, HC[1] + .001, 2.12); n = norm(V(x, y - HC[1], 0)); c = 0
    if u is not None and hem(k) < 1.55: c = -.014 * max(0, (u - .7) / .3) ** 2 - .0045 * sstep(0, .5, u) * (min(math.degrees(t), 360 - math.degrees(t)) < 75)   # the bob tucks in at the ends; the fringe lies over the side locks
    return V(x, y, z) + n * (groove * am + c)
HR = [[hp(k, phi=p) for k in range(NH)] for p in np.radians([7, 18, 31, 45, 58, 70, 81])] + [[hp(k, u=u) for k in range(NH)] for u in (0, .18, .36, .54, .72, .87, 1.0)]
ho = grid(np.array(HR), 'hair', caps=(True, False), closed=False)
def hair_paint(z, p, n, c):
    a = np.arctan2(p[:, 0], -(p[:, 1] - HC[1])); out = (n[:, 0] * p[:, 0] + n[:, 1] * (p[:, 1] + .008) + n[:, 2] * (p[:, 2] - 1.6)) > 0
    halo = gauss(p[:, 2] - 1.690, .011) * (.55 + .45 * np.cos(a * 1.0)) + .30 * gauss(p[:, 2] - 1.535, .022)
    c = mix(c, hexc('#6a74a4'), (.62 * halo * out).clip(0, .9)[:, None]); return mix(c, hexc('#34264c'), (.55 * sstep(1.62, 1.50, p[:, 2]) * out)[:, None])
add(thicken(ho, -.011, inner='hair_in', keep=lambda k: 10 * NH <= k < 13 * NH), HW).paint(hair_paint)
HQ = np.array(HR); HN = vnormals(ho.v, ho.f); HN = HN * np.sign((HN * (ho.v - V(0, HC[1], 1.58))).sum())
for k in [k for k in range(NH) if (min(k, NH - k) % 3 == 0 if min(k, NH - k) <= 11 else min(k, NH - k) % 3 == 1)]:   # painted strands: thin tapered one-sided ribbons
    js = range(1, 14); q = np.array([HQ[j, k] + HN[j * NH + k] * .0013 for j in js]); q[-1] = mix(q[-1], q[-2], .25); q[0] = mix(q[0], q[1], .3)
    sd = np.array([norm(HQ[j, (k + 1) % NH] - HQ[j, k - 1]) for j in js]) * np.array([.0010 * min(1, .15 + i * .3, .1 + (12 - i) * .35) for i in range(13)])[:, None]
    kp = [0, 1, 2, 3, 4, 5, 6, 7, 9, 11, 12]; q, sd = q[kp], sd[kp]; g = grid(np.array([q - sd, q + sd]), 'strand', wrap=False, caps=(False, False), closed=False)
    if (vnormals(g.v, g.f) * (g.v - V(0, HC[1], 1.58))).sum() < 0: g.f = [f_[::-1] for f_ in g.f]
    add(g, HW)

# ---------------------------------------------------------------- necklace
ch = [V(*T(math.radians(a), interp([(0, 1.334), (25, 1.360), (45, 1.392), (90, 1.432)], abs(a))[0, 0], .0024)) for a in np.linspace(-44, 44, 13)]
band([p + V(0, 0, .0011) for p in ch], [p - V(0, 0, .0011) for p in ch], .0006, 'chain', BW, (0, .02, 1.33)); q = V(*T(0, 1.322, .004)); add(ball(q, (.0100, .005, .0125), 'gold', 12, 6), BW); add(ball(q + V(0, -.0030, 0), (.0082, .005, .0105), 'gem', 12, 6), BW)

# ---------------------------------------------------------------- scabbard with ribbon, on her back
A, B = V(-.165, .150, 1.415), V(.265, .158, .835); ax = norm(B - A); LN = np.linalg.norm(B - A); up = norm(np.cross(ax, (0, 1, 0)))
sp = lambda t: A + ax * LN * t + up * (-.030 * math.sin(math.pi * t)); CW = rigid('Chest')
add(tube([(*sp(t), .0215, .0160) for t in np.linspace(.04, .90, 9)], 12, 13, 'sheath', side=tuple(up), round_=(0, 0)), CW).paint(lambda z, p, n, c: mix(c, hexc('#8792bd'), (.55 * gauss(n @ up - .55, .18))[:, None]))
add(tube([(*sp(t), .0235, .0180) for t in (.88, .93, .985)], 12, 4, 'gold', side=tuple(up), round_=(0, .7)), CW); add(tube([(*sp(t), .0245, .0190) for t in (.0, .03, .055)], 12, 3, 'gold', side=tuple(up), round_=(0, 0)), CW)
add(tube([(*sp(t), .0262, .0205) for t in (.145, .17, .205)], 12, 4, 'ribbon', side=tuple(up), round_=(.2, .2)), CW)
K = sp(.175) + V(0, .024, 0); add(ball(K, (.015, .011, .013), 'ribbon', 8, 5), CW)
RW = chain('Chest', [(J['Ribbon_1'][0], (0, 0, -1), .02, 'Ribbon_1'), (J['Ribbon_2'][0], (0, 0, -1), .04, 'Ribbon_2')])
def strip(path, w, zone, wt, side, tk=.0025):
    p = np.array(path); P = np.array([[q[:3] - np.array(side) * q[3] * w, q[:3] + V(0, .004, 0), q[:3] + np.array(side) * q[3] * w] for q in p]); add(thicken(grid(P, zone, wrap=False, caps=(False, False), closed=False), tk), wt)
for s, dx, ln in ((1, .040, .27), (-1, -.034, .33)):
    strip([(*(K + V(dx * t + .010 * math.sin(t * 7 + s), .006 + .030 * t, -ln * t)), .55 + .45 * min(1, t * 3)) for t in np.linspace(0, 1, 9)], .015, 'ribbon', RW, norm((1, .25 * s, .1)))
for s in (1, -1):  # bow loops
    c = K + V(s * .036, .004, .010); a = np.linspace(0, 2 * np.pi, 12, endpoint=False); lp = np.array([c + V(s * .030 * math.cos(q), 0, .016 * math.sin(q) + .010 * math.cos(q)) for q in a])
    m = len(lp); sd = V(0, .010, 0); G = np.array([[p - sd for p in lp] + [], [p + sd for p in lp]]); add(thicken(grid(G, 'ribbon', caps=(False, False), closed=False), .003), CW)

# ---------------------------------------------------------------- katana (own mesh, right hand)
KD, KP = .078, .034; kt = []
def kring(t, c, w, h, n=0): return c
bl = []; BL = .80
for u_ in np.r_[0, .06, np.linspace(.15, .92, 9), .965, 1.0]:
    t = .100 + BL * u_; cur = -.070 * u_ ** 2; w = .0185 * (1 - .22 * u_) * (1 if u_ < .93 else max(.04, 1 - ((u_ - .93) / .07) ** 1.6)); th_ = .0052 * (1 - .35 * u_) * (1 if u_ < .95 else .4); sh = cur - (.0185 - w) * (.9 if u_ > .92 else 0)
    bl.append([(KD + sh + w, t, KP), (KD + sh + w * .30, t, KP + th_ * .9), (KD + sh - w * .75, t, KP + th_), (KD + sh - w, t, KP), (KD + sh - w * .75, t, KP - th_), (KD + sh + w * .30, t, KP - th_ * .9)])
kt.append(grid(np.array(bl), lambda j, i: 'edge' if i in (0, 5) else 'blade'))
kt.append(tube([(KD, t, KP, .0225, .0145) for t in (.085, .095, .105)], 10, 3, 'gold', side=(1, 0, 0), round_=(0, 0)))
kt.append(tube([(KD, .079, KP, .040, .033), (KD, .082, KP, .043, .036), (KD, .087, KP, .043, .036), (KD, .090, KP, .040, .033)], 18, 4, 'gold', side=(1, 0, 0), round_=(0, 0)))
kt.append(tube([(KD, .080, KP, .0170, .0140), (KD, 0, KP, .0165, .0135), (KD + .004, -.150, KP, .0175, .0145)], 12, 15, 'wrap', side=(1, 0, 0), round_=(0, 0)))
h = kt[-1]; h.z = ['ink' if (k // 12 + k % 12) % 4 == 0 or (k // 12 - k % 12) % 4 == 0 else 'wrap' for k in range(len(h.f))]
kt.append(tube([(KD + .004, -.146, KP, .0190, .0160), (KD + .004, -.172, KP, .0195, .0165)], 12, 3, 'gold', side=(1, 0, 0), round_=(0, .5)))
for p in kt: to_hand(J, 'R', tilt(p), HK).weight(rigid('Hand_R'))

for p in parts:   # the whole head is a touch wider than the profile above, like the approved picture
    if p.w is HW: p.v = (p.v - V(0, HC[1], 1.47)) * V(1.18, 1.10, 1.05) + V(0, HC[1], 1.467); p.ao = .45
    elif p.z[0] == 'skin': p.ao = .4
parts[0].ao = .4; body = build('Body', parts, PAL, rig, sharp=180); katana = build('Katana', kt, PAL, rig, ao=.35, sharp=180)   # shared normals everywhere: a split normal would crack the outline
def soft_face(ob):   # the face is lit like a smooth egg, small bumps stay as silhouette only
    me = ob.data; n = np.empty(len(me.vertices) * 3); me.vertex_normals.foreach_get('vector', n); n = n.reshape(-1, 3); i = 0
    for p in parts:
        k = len(p.v)
        if p.w is HW and p.z[0] not in ('hair', 'strand', 'glass'):
            q = (p.v - V(0, .015, 1.575)) * V(1, 1.05, .55); q /= np.linalg.norm(q, axis=1)[:, None]; w = .80 * sstep(1.488, 1.505, p.v[:, 2])[:, None]; b = n[i:i + k] * (1 - w) + q * w; n[i:i + k] = b / np.linalg.norm(b, axis=1)[:, None]
        elif p is parts[0]:   # neck and collarbones
            q = p.v * V(1, 1.2, 0) + V(0, 0, .012); q /= np.linalg.norm(q, axis=1)[:, None]; w = np.array([.85 if j >= 12 * len(th) or z > 1.42 else 0 for j, z in enumerate(p.v[:, 2])])[:, None]; b = n[i:i + k] * (1 - w) + q * w; n[i:i + k] = b / np.linalg.norm(b, axis=1)[:, None]
        i += k
    me.normals_split_custom_set_from_vertices(n.tolist())
soft_face(body)

# ================================================================ animation (hands and blade are in chest space)
tau = 2 * math.pi; S_ = lambda t, p=0: math.sin(tau * (t + p)); C_ = lambda t, p=0: math.cos(tau * (t + p))
def rib(P, t, base=0, amp=6, f=1): P['Ribbon_1'] = (base + amp * S_(t * f), amp * .8 * C_(t * f), 0); P['Ribbon_2'] = (base * .6 + amp * 1.5 * S_(t * f, -.18), amp * S_(t * f, -.25), 0); return P
def idle(t):
    b = S_(t); return rib({'hips': V(-.030, .0, -.018 + .003 * b), 'Hips': (0, -4, 6), 'Spine': (-1 + .5 * b, 4, -4), 'Chest': (-2 + 1.6 * b, 3, -5), 'Neck': (3 - .8 * b, -2, 4), 'Head': (1 - .8 * b, -4 + .8 * S_(t, .2), 5 + 1.5 * S_(t, .1)),
        'foot_L': (.055, -.075, 0, 0, 22), 'foot_R': (-.015, .03, 0, 0, -14), 'hand_R': (-.300, -.045, .925 + .004 * b), 'pole_R': (-.6, 1, 0), 'blade_R': (-.34, -.50, -.80 + .015 * b), 'hand_L': (.212, .040, 1.040 + .003 * b), 'pole_L': (1, .55, -.05), 'blade_L': (.05, -.45, .88), 'knuck_L': (-.7, -3.0, -1.6)}, t, 0, 3)
FOOT = [(0, -.27, .015, -8), (.10, -.10, 0, 0), (.22, .10, .005, 8), (.34, .33, .075, 42), (.46, .47, .27, 78), (.60, .20, .36, 72), (.74, -.16, .31, 30), (.88, -.38, .14, -4), (1, -.27, .015, -8)]
def step(t, x=0, k=FOOT): y, z, p = interp(k, t, True)[0]; return (x, y, z, p, 0)
def run(t):
    b = math.cos(2 * tau * (t - .12)); y = C_(t)   # t=0: left foot lands
    return rib({'hips': V(0, -.02, -.055 - .030 * b), 'Hips': (13, 2.5 * S_(t), -9 * y), 'Spine': (7, 0, 5 * y), 'Chest': (6, 0, 14 * y), 'Neck': (-9, 0, -5 * y), 'Head': (-11, 0, -6 * y), 'foot_L': step(t, -.045), 'foot_R': step(t + .5, .045),
        'hand_L': (.235 - .05 * y, -.06 + .24 * y, 1.045 + .07 * -y * (y < 0) + .02 * y), 'pole_L': (.6, 1, -.2), 'Hand_L': (0, 0, 0), 'hand_R': (-.335, .115 - .085 * y, 1.015 - .02 * y), 'pole_R': (-.7, .9, .2), 'blade_R': (-.46, .78, -.52 + .06 * b)}, t, 38, 9, 2)
READY = dict(hips=(0, 0, -.05), Hips=(4, 0, -8), Spine=(3, 0, 0), Chest=(3, 0, 0), Neck=(-3, 0, 3), Head=(-4, 0, 4), foot_L=(.03, -.17, 0, 0, 5), foot_R=(-.04, .15, 0, 4, -18), hand_R=(-.30, -.10, 1.02), blade_R=(-.45, -.55, -.55), pole_R=(-.7, .9, -.1), hand_L=(.27, -.12, 1.05), pole_L=(.8, .8, -.2), Hand_L=(0, 0, 0), Ribbon_1=(5, 0, 0), Ribbon_2=(5, 0, 0))
# The game plays only the Spine and its children, so all of the twist is in Spine and Chest. Blade crosses the front about 0.10 s in.
slash1 = keyed([(0, READY), (.14, dict(Spine=(2, 0, -24), Chest=(2, -4, -30), Neck=(-2, 0, 22), Head=(-3, 0, 26), hand_R=(-.52, -.10, 1.40), blade_R=(-.84, -.50, .20), hand_L=(.08, -.36, 1.24), pole_R=(-.5, .6, -.8), Ribbon_1=(8, -14, 0))),
    (.27, dict(Spine=(7, 0, 2), Chest=(6, 0, 4), Neck=(-4, 0, -2), Head=(-5, 0, -2), hand_R=(-.18, -.46, 1.34), blade_R=(-.10, -1, .02), hand_L=(.30, -.10, 1.12))),
    (.40, dict(Spine=(6, 0, 26), Chest=(5, 4, 34), Neck=(-4, 0, -24), Head=(-5, 0, -28), hand_R=(.20, -.38, 1.30), blade_R=(.56, -.82, .06), hand_L=(.36, .16, 1.10), Ribbon_1=(20, 28, 0), Ribbon_2=(20, 30, 0))),
    (.66, dict(Spine=(5, 0, 28), Chest=(4, 4, 37), hand_R=(.23, -.34, 1.27), blade_R=(.70, -.70, -.02))), (1, READY)])   # right to left, level
slash2 = keyed([(0, READY), (.14, dict(Spine=(10, 0, 22), Chest=(9, 4, 28), Neck=(-7, 0, -20), Head=(-8, 0, -24), hand_R=(.12, -.36, 1.03), blade_R=(.52, -.55, -.62), hand_L=(.35, .12, 1.10), Ribbon_1=(8, 14, 0))),
    (.27, dict(Spine=(2, 0, -2), Chest=(0, 0, -4), Neck=(-3, 0, 2), Head=(-4, 0, 3), hand_R=(-.14, -.47, 1.28), blade_R=(.02, -.97, .22), hand_L=(.30, -.12, 1.10))),
    (.40, dict(Spine=(-8, 0, -22), Chest=(-9, -6, -30), Neck=(5, 0, 20), Head=(4, 0, 26), hand_R=(-.44, -.20, 1.64), blade_R=(-.42, -.40, .82), hand_L=(.26, -.26, 1.00), pole_R=(-.8, .8, -.3), Ribbon_1=(20, -28, 0), Ribbon_2=(20, -30, 0))),
    (.66, dict(Spine=(-9, 0, -24), Chest=(-10, -6, -32), hand_R=(-.42, -.14, 1.67), blade_R=(-.22, -.12, .97))), (1, READY)])   # left to right, rising
slash3 = keyed([(0, READY), (.13, dict(hips=(0, .03, -.02), Hips=(-4, 0, -8), Spine=(-12, 0, -10), Chest=(-14, 0, -12), Neck=(8, 0, 8), Head=(8, 0, 10), hand_R=(-.10, -.10, 1.76), blade_R=(-.22, .30, .92), hand_L=(.00, -.13, 1.69), pole_R=(-1, -.1, .1), pole_L=(1, -.1, .1))),
    (.225, dict(hips=(0, -.03, -.08), Spine=(10, 0, 2), Chest=(12, 0, 4), Neck=(-4, 0, -2), Head=(-6, 0, -2), hand_R=(-.06, -.47, 1.44), blade_R=(-.05, -.86, .50), hand_L=(.04, -.44, 1.36))),
    (.38, dict(hips=(0, -.06, -.12), Hips=(8, 0, 2), Spine=(28, 0, 18), Chest=(24, 0, 24), Neck=(-20, 0, -16), Head=(-22, 0, -18), hand_R=(.12, -.42, 1.06), blade_R=(.50, -.84, -.06), hand_L=(.20, -.36, 1.08), foot_L=(.03, -.24, 0, 0, 5), foot_R=(-.04, .24, .04, 25, -10), Ribbon_1=(-25, 10, 0), Ribbon_2=(-30, 10, 0))),
    (.66, dict(Spine=(29, 0, 20), Chest=(25, 0, 26), hand_R=(.14, -.39, 1.03), blade_R=(.62, -.77, -.08), hand_L=(.22, -.33, 1.05))), (1, READY)])   # two-handed chop from above, body folds into a lunge
RUNP = {k: tuple(np.ravel(v)) for k, v in run(.0).items()}; IDP = {k: tuple(np.ravel(v)) for k, v in idle(0).items()}
dash = keyed([(0, {**RUNP}), (.35, dict(hips=(0, -.05, -.30), Hips=(34, 0, -10), Spine=(14, 0, 4), Chest=(8, 0, 12), Neck=(-22, 0, -4), Head=(-24, 0, -4), foot_L=(-.01, -.36, 0, 0, 0), foot_R=(.0, .50, .06, 48, 0), hand_L=(.20, -.30, 1.12), hand_R=(-.33, .27, 1.10), blade_R=(-.30, .63, -.70), Ribbon_1=(70, 0, 0), Ribbon_2=(25, 0, 0))),
    (.72, dict(hips=(0, -.05, -.28), foot_R=(.0, .46, .08, 50, 0))), (1, {**RUNP, 'hips': (0, -.03, -.12)})])
hurt = keyed([(0, READY), (.28, dict(hips=(.02, .07, -.07), Hips=(-8, 4, 6), Spine=(-10, 4, 8), Chest=(-13, 5, 12), Neck=(12, 0, -6), Head=(14, 8, -8), hand_R=(-.40, -.16, 1.14), blade_R=(-.72, -.45, -.25), hand_L=(.22, -.34, 1.28))), (1, READY)])
death = keyed([(0, READY), (.14, dict(hips=(0, .06, -.10), Hips=(-6, 0, 0), Spine=(-10, 0, 6), Chest=(-12, 0, 8), Neck=(12, 0, 0), Head=(16, 0, -6), hand_R=(-.40, -.12, 1.10), blade_R=(-.8, -.3, -.1), hand_L=(.34, -.10, 1.16))),
    (.42, dict(hips=(0, .0, -.485), Hips=(2, 0, 0), Spine=(12, 0, 0), Chest=(14, 0, 0), Neck=(18, 0, 0), Head=(14, 0, 6), foot_L=(.0, .36, -.045, 88, 0), foot_R=(.0, .38, -.045, 88, 0), hand_R=(-.36, -.05, .96), blade_R=(-.5, -.8, -.12), hand_L=(.30, -.05, .92))),
    (.56, dict(hips=(0, -.02, -.50), Hips=(12, 0, 0))), (.80, dict(hips=(0, -.42, -.815), Hips=(84, 0, 0), Spine=(2, 0, 0), Chest=(0, 0, 0), Neck=(-4, 0, 22), Head=(-6, 0, 42), foot_L=(.03, .47, -.040, 92, 0), foot_R=(-.02, .44, -.040, 92, 0), hand_R=(-.42, -.06, 1.56), pole_R=(-1, .2, -.4), blade_R=(-.45, -.02, .88), hand_L=(.40, -.03, 1.30), pole_L=(1, .2, .4))),
    (.87, dict(hips=(0, -.42, -.800))), (.94, dict(hips=(0, -.42, -.818))), (1, dict(hips=(0, -.42, -.818)))])
victory = keyed([(0, IDP), (.16, dict(Spine=(0, 0, -8), Chest=(-4, 0, -12), hand_R=(-.42, -.22, 1.16), blade_R=(-.72, -.60, .30), hand_L=(.225, .03, 1.035))), (.34, dict(Spine=(-3, 3, 2), Chest=(-6, 2, 4), Neck=(2, 0, 2), Head=(-6, -6, 6), hand_R=(-.27, -.29, 1.42), pole_R=(-1, .3, -.5), blade_R=(-.10, .55, .85), hand_L=(.212, .040, 1.040))),
    (.46, dict(hand_R=(-.235, -.225, 1.300), blade_R=(.10, .93, .36))), (.52, dict(hand_R=(-.235, -.225, 1.312), blade_R=(.10, .92, .40), Head=(-7, -9, 10))), (.60, dict(hand_R=(-.235, -.225, 1.300), blade_R=(.10, .93, .36))), (.8, dict(Chest=(-8, 2, 4), Head=(-8, -10, 12))), (1, dict(Chest=(-6, 2, 4)))])
for n, d, fn, lp in (('Idle', 2, idle, True), ('Run', .6, run, True), ('Dash', .3, dash, False), ('Slash1', .4, slash1, False), ('Slash2', .4, slash2, False), ('Slash3', .5, slash3, False), ('Hurt', .3, hurt, False), ('Death', 1.2, death, False), ('Victory', 2, victory, False)): rig.clip(n, d, fn, lp)
rig.ground(body)
f5 = (0, .15, .34, .55, .9)
finish('hero', rig, [body, katana], 1.74, (0, 0, 1.58), [('Idle', (0, .25, .5, .75), 25), ('Run', (0, .2, .4, .6, .8), 70), ('Run', (0, .2, .4, .6, .8), 180), ('Dash', (.1, .35, .6, .8, 1), 70), ('Slash1', f5, 20), ('Slash1', f5, 200), ('Slash2', f5, 20), ('Slash3', f5, 60), ('Hurt', (0, .3, .6), 60), ('Death', (.15, .42, .6, .8, 1), 60), ('Victory', (0, .16, .34, .5, .9), 20)])

if '--nopic' not in sys.argv:
    rig.show('Idle', 0); g = lambda b: tuple(np.array(rig.ob.pose.bones[b].tail)); [setattr(o.modifiers['Ink'], 'thickness', .0018) for o in (body, katana)]
    sheet('hero_close', [shot(TMP, g('Hand_R'), .75, -30, 5, size=(420, 420)), shot(TMP, g('Hand_R'), .75, 150, 10, size=(420, 420)), shot(TMP, g('Hand_L'), .75, 40, 5, size=(420, 420)), shot(TMP, (0, 0, 1.35), 1.7, 200, 12, size=(420, 420))], 4)
    [setattr(o.modifiers['Ink'], 'thickness', .005) for o in (body, katana)]
    sheet('hero_poses', [shot(TMP, (0, 0, .95), 3.6, yw, 14, size=(400, 400)) for nm, fr, yw in [('Run', 0, 200), ('Run', .3, 200), ('Run', .55, 200), ('Run', .3, 30), ('Dash', .5, 200), ('Slash1', .12, 200), ('Slash1', .24, 200), ('Slash1', .34, 200), ('Slash1', .5, 200), ('Slash2', .12, 200),
        ('Slash2', .24, 200), ('Slash2', .34, 200), ('Slash3', .13, 200), ('Slash3', .24, 200), ('Slash3', .34, 200), ('Hurt', .3, 30), ('Death', 1, 200), ('Victory', .34, 25), ('Victory', .7, 25), ('Victory', .7, 200)] if rig.show(nm, fr) is None], 5)

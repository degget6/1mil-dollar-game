import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from human import *
reset()
PAL = {'skin': ('#f4c6a6', MATTE), 'yellow': ('#f0b01e', MATTE), 'wine': ('#8c2338', MATTE), 'wine_d': ('#5a1426', MATTE), 'black': ('#23212e', MATTE),
       'pants': ('#201f2b', GLOSS), 'shoe': ('#1b1a24', GLOSS), 'sole': ('#0f0e15', MATTE), 'belt': ('#5a3a2a', MATTE), 'gold': ('#e2b04a', GLOSS), 'hair': ('#1b1926', GLOSS),
       'hair_in': ('#14121d', MATTE), 'glass': ('#14131b', GLOSS), 'white': ('#fbf3ea', MATTE), 'iris': ('#8a4a1c', MATTE), 'iris2': ('#c98235', MATTE), 'pupil': ('#120c10', MATTE), 'spark': ('#ffffff', MATTE),
       'lash': ('#17121a', MATTE), 'brow': ('#1d1822', MATTE), 'lip': ('#b5636a', MATTE), 'lip2': ('#9c4f59', MATTE), 'lipline': ('#6d2f3b', MATTE), 'nose': ('#b9775f', MATTE), 'lid': ('#d99d80', MATTE),
       'gem': ('#c62f35', GLOSS), 'badge': ('#e9e2d6', MATTE), 'ink': ('#2a2733', MATTE), 'glove': ('#24222e', MATTE), 'glove2': ('#3b384b', MATTE), 'ribbon': ('#d8342c', MATTE),
       'sheath': ('#1c1a26', GLOSS), 'blade': ('#cfd6e6', GLOSS), 'edge': ('#f4f7ff', GLOSS), 'wrap': ('#f0b01e', MATTE), 'bolt': ('#3a2f52', MATTE)}
SH, EL, WR = (.158, .006, 1.362), (.332, .018, 1.168), (.492, -.016, .996)
J = joints(hip=(.088, 0, .90), knee=(.099, -.014, .50), ankle=(.106, .018, .118), toe=(.112, -.13, .02), sh=SH, el=EL, wr=WR, hips=(0, 0, .93), spine=(0, 0, 1.04),
           chest=(0, 0, 1.17), neck=(0, .008, 1.42), head=(0, -.004, 1.49), top=(0, -.004, 1.73),
           extra={'Ribbon_1': ((-.135, .17, 1.36), (-.15, .19, 1.24), 'Chest'), 'Ribbon_2': ((-.15, .19, 1.24), (-.16, .20, 1.10), 'Ribbon_1')})
rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p
BW = body_w(J)

# ---------------------------------------------------------------- torso, top, neck
def bust(x, y, z, th): return -.013 * (gauss(abs(x) - .062, .034) * gauss(z - 1.262, .040)) * (1 if y < 0 else 0) - .004 * gauss(x, .03) * gauss(z - 1.36, .05) * (y < 0)
T = Torso([(1.00, .134, .092, .096, 0, 2.2), (1.055, .114, .086, .082, 0, 2.2), (1.12, .117, .088, .083, 0, 2.2), (1.20, .134, .100, .092, 0, 2.3), (1.27, .148, .108, .098, 0, 2.3), (1.33, .150, .096, .097, 0, 2.3),
           (1.37, .136, .078, .087, .002, 2.2), (1.40, .098, .060, .070, .005, 2.1), (1.425, .060, .047, .055, .008, 2.0), (1.45, .0465, .043, .048, .006, 2.0), (1.50, .0425, .042, .046, .000, 2.0), (1.53, .0425, .042, .048, -.002, 2.0)], bust)
cols = np.concatenate([np.linspace(0, 45, 8)[:-1], np.linspace(45, 180, 9)[:-1]]); th = np.radians(np.r_[cols, 360 - np.r_[cols, 180][::-1][:-1]]); th = np.unique(np.round(th, 6))
rows = [(1.01, 1.01), (1.05, 1.05), (1.09, 1.09), (1.13, 1.13), (1.17, 1.17), (1.205, 1.205), (1.24, 1.235), (1.275, 1.258), (1.31, 1.277), (1.35, 1.291), (1.385, 1.301), (1.41, 1.309), (1.422, 1.345), (1.437, 1.39), (1.455, 1.435), (1.48, 1.475), (1.52, 1.52)]
def rz(j, t):
    s, f = rows[j]; d = abs((t + math.pi) % (2 * math.pi) - math.pi); return s - (s - f) * max(0, 1 - d / math.radians(52))
P = np.array([[T(t, rz(j, t)) for t in th] for j in range(len(rows))])
def skin_paint(z, p, n, c):
    if z != 'skin': return None
    c = mix(c, hexc('#d98f78'), (.55 * sstep(1.50, 1.47, p[:, 2]) * sstep(1.40, 1.46, p[:, 2]))[:, None])          # shadow under the chin
    c = mix(c, hexc('#e8a184'), (.35 * gauss(np.linalg.norm(p - V(*EL) * np.sign(p[:, :1] + 1e-9) ** V(1, 0, 0), axis=1), .035))[:, None])  # warm elbows
    return c
def top_paint(z, p, n, c):
    if z == 'skin': return skin_paint(z, p, n, c)
    return c * (1 + .28 * gauss(p[:, 2] - 1.285, .04) - .30 * gauss(p[:, 2] - 1.195, .028) * (p[:, 1] < 0) + .05 * np.sin(p[:, 2] * 90 + p[:, 0] * 25))[:, None]
add(grid(P, lambda j, i: 'wine' if j < 11 else 'skin'), BW).paint(top_paint)
nl = [P[11][i] for i in range(len(th))]; nl = np.array(nl)
def loop_tube(pts, r, n, zone, out=0.0, cen=None):
    pts = np.asarray(pts); m = len(pts); rr = []; cen = pts.mean(0) if cen is None else cen
    for i in range(m):
        t = norm(pts[(i + 1) % m] - pts[i - 1]); o = norm(pts[i] - cen - t * ((pts[i] - cen) @ t)); b = np.cross(t, o); a = np.linspace(0, 2 * np.pi, n, endpoint=False)
        rr.append(pts[i] + o * out + np.outer(np.cos(a), o) * r + np.outer(np.sin(a), b) * r)
    R = np.array(rr); R = np.concatenate([R, R[:1]]); g = grid(R[:-1], zone, caps=(False, False)); k = (m - 1) * n
    g.f += [(k + i, k + (i + 1) % n, (i + 1) % n, i) for i in range(n)]; g.z += [zone] * n; return g
add(loop_tube(nl, .0045, 5, 'wine_d', .001, V(0, 0, 1.36)), BW)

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
        if hole(*np.mean([par[a][b] for a, b in q], 0)) < 1: continue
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
    c = mix(c, hexc('#c97716'), (.75 * sstep(1.20, 1.05, p[:, 2]) + .25 * sstep(.4, -.4, n[:, 2]))[:, None].clip(0, 1)); return mix(c, hexc('#ffd25e'), (.7 * sstep(1.27, 1.39, p[:, 2]))[:, None])
add(thicken(vest_o, .012, inner='black', keep=lambda k: False), BW).paint(vest_paint)
for s in (0, 1):
    a = np.linspace(0, 2 * np.pi, 26, endpoint=False); c = AC[0] if s == 0 else 2 * math.pi - AC[0]
    lp = np.array([vpt(c + AR[0] * math.cos(q), AC[1] + AR[1] * math.sin(q)) for q in a]); add(loop_tube(lp, .0065, 5, 'black', -.002), BW)
for s in (1, -1):  # front edge piping
    e = [vpt(op(z) if s == 1 else 2 * math.pi - op(z), z) for z in np.linspace(1.066, 1.36, 9)]; add(tube([(*p, .005, .005) for p in e], 6, 9, 'black'), BW)
# collar
cn = 31; CP = np.zeros((6, cn, 3))
for i, t in enumerate(np.radians(np.linspace(27, 333, cn))):
    d = min(t, 2 * math.pi - t); u = float(sstep(math.radians(27), math.radians(120), d)); zi = mix(1.372, 1.428, u); drop = mix(.088, .050, u) ; tip = float(sstep(math.radians(60), math.radians(27), d))
    q0 = V(*T(t, zi - .012, .004)); q1 = V(*T(t, zi, .010)) + V(0, 0, mix(.012, .026, u)); q2 = V(*T(t, zi - .004, .020)) + V(0, 0, mix(.013, .030, u))
    t3 = t + (.16 if t < math.pi else -.16) * tip
    q3 = V(*T(t3, zi - drop * .32, .028)); q4 = V(*T(t3, zi - drop * .68, .029)); q5 = V(*T(t3, zi - drop, .024)); CP[:, i] = (q0, q1, q2, q3, q4, q5)
add(thicken(grid(CP, 'black', wrap=False, caps=(False, False), closed=False), -.007, keep=lambda k: False), BW).paint(lambda z, p, n, c: mix(c, hexc('#5a6075'), (.55 * sstep(.2, .9, n[:, 2]))[:, None]))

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
    base = [palm('glove', 16, 9), ball((-.002, 0, .0008), .0252, 'glove', 12, 8)]; tips = []; wt = arm_w(J, S, wr=.022); fl = {}
    for nme in FINGERS:
        pth, r = finger_path(nme, pose); q = np.array(pth); fl[nme] = (q, r); ss = np.linspace(0, 1, len(q)); at = lambda t: interp(np.c_[ss, q], t)[0]
        cut = .40; base.append(tube([(*at(t), r * 1.18, r * 1.18) for t in np.linspace(0, cut, 5)], 10, 8, 'glove', side=(0, 1, 0)))
        tips.append(tube([(*at(t), r * (1.02 - .16 * t), r * (1.0 - .2 * t)) for t in np.linspace(cut * .75, 1, 7)], 8, 7, 'skin', side=(0, 1, 0), round_=(0, .9)))
    pth, r = thumb_path(pose); q = np.array(pth); ss = np.linspace(0, 1, len(q)); at = lambda t: interp(np.c_[ss, q], t)[0]
    base.append(tube([(*at(t), r * mix(1.35, 1.12, t * 2), r * mix(1.3, 1.12, t * 2)) for t in np.linspace(0, .5, 5)], 10, 8, 'glove', side=(0, 0, 1)))
    tips.append(tube([(*at(t), r * (1.06 - .2 * t), r * (1.0 - .2 * t)) for t in np.linspace(.4, 1, 6)], 8, 7, 'skin', side=(0, 0, 1), round_=(0, .9)))
    gl = remesh(merge(base), .0022, 540, 5, 'glove'); cuff = tube([(-.030, 0, .0005, .0262, .0222), (-.024, 0, .0005, .0282, .0238), (-.012, 0, .0005, .0282, .0238), (-.006, 0, .0008, .0268, .0225)], 16, 4, 'glove2', side=(0, 1, 0), round_=(0, 0))
    for p in [gl, cuff] + tips: add(to_hand(J, S, p, HK), wt)
    gl.paint(lambda z, p, n, c: mix(c, hexc('#4a4760'), (.5 * sstep(.1, .8, -(n @ hand_axes(J, S)[2])))[:, None]))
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
    c = mix(c, hexc('#8fa3d8'), (.62 * np.clip(st + hip, 0, 1) + .42 * bk)[:, None]); return mix(c, hexc('#7a4a52'), (.30 * gauss(a - 1.75, .22) * sstep(.2, .5, lz))[:, None])
add(pants(PEL, LEG, .85, K=12, m=5, prow=7, lz=list(np.linspace(.82, .58, 7)) + [.54, .51, .485, .455, .42, .38, .33, .28, .235, .20, .175, .155, .138], deform=crease), leg_w(J)).paint(gloss_paint)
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
HC = V(0, -.008, 0)
HK_ = [(1.470, .012, .068, .010, 2.0), (1.474, .0205, .076, .020, 2.0), (1.482, .0315, .0835, .035, 2.0), (1.495, .0420, .0865, .050, 2.05), (1.515, .0520, .0865, .066, 2.1), (1.54, .0600, .0855, .078, 2.15), (1.565, .0665, .086, .085, 2.2), (1.59, .069, .0865, .090, 2.25), (1.62, .071, .0885, .093, 2.25),
       (1.65, .0695, .086, .091, 2.2), (1.675, .0615, .075, .081, 2.1), (1.695, .045, .054, .060, 2.0), (1.706, .024, .028, .030, 2.0)]
def face(x, y, z):
    fr = float(sstep(.02, -.05, y)); ax = abs(x); d = 0
    d += .0170 * gauss(x, mix(.0050, .0085, float(sstep(1.585, 1.553, z)))) * (float(sstep(1.603, 1.556, z)) ** 1.5) * float(sstep(1.5385, 1.549, z))   # nose
    d += .0045 * gauss(ax - .0095, .0045) * gauss(z - 1.548, .0055)                                                   # nostril wings
    d -= .0085 * gauss(ax - .031, .0165) * gauss(z - 1.586, .0125); d += .0028 * gauss(ax - .030, .02) * gauss(z - 1.612, .008)
    d += .0040 * gauss(ax - .046, .015) * gauss(z - 1.556, .013); d += .0025 * gauss(x, .021) * gauss(z - 1.519, .012); d -= .0014 * gauss(x, .016) * gauss(z - 1.500, .006); d += .0025 * gauss(x, .016) * gauss(z - 1.486, .009)
    d -= .003 * gauss(ax - .046, .010) * gauss(z - 1.525, .012); return d * fr
fc = np.r_[np.linspace(0, 58, 17), [68, 80, 95, 115, 140, 180]]; ft = np.radians(np.r_[fc, 360 - fc[1:-1][::-1]])
fzs = np.r_[1.470, 1.474, 1.480, np.linspace(1.487, 1.625, 27), 1.645, 1.67, 1.69, 1.703]
FP = []
for z in fzs:
    a, bf, bb, e = interp(HK_, z)[0]; r = []
    for t in ft: x, y = spt(t, a, bf, bb, HC[1], e); r.append((x, y - face(x, y, z), z))
    FP.append(r)
def face_paint(z, p, n, c):
    ax = np.abs(p[:, 0]); z = p[:, 2]; fr = p[:, 1] < -.02
    c = mix(c, hexc('#e88f7c'), (.42 * gauss(ax - .043, .014) * gauss(z - 1.553, .012) * fr)[:, None]); c = mix(c, hexc('#e9a088'), (.35 * gauss(p[:, 0], .009) * gauss(z - 1.553, .007) * fr)[:, None])
    c = mix(c, hexc('#c98871'), (.55 * gauss(ax - .029, .015) * gauss(z - 1.600, .007) * fr)[:, None]); c = mix(c, hexc('#d79279'), (.5 * sstep(1.495, 1.470, z) + .30 * sstep(.052, .068, ax) * sstep(1.60, 1.52, z))[:, None])
    c = mix(c, hexc('#d08a74'), (.35 * gauss(p[:, 0], .012) * gauss(z - 1.5015, .0035) * fr)[:, None]); return mix(c, hexc('#fbdcc2'), (.4 * gauss(p[:, 0], .005) * sstep(1.545, 1.555, z) * sstep(1.61, 1.59, z) * fr + .25 * gauss(z - 1.572, .008) * gauss(ax - .047, .010) * fr)[:, None])
hd = grid(np.array(FP), 'skin'); hd = clean(Part(hd.v, [q for q in hd.f if not (np.mean([hd.v[i][1] for i in q]) > .025 and np.mean([hd.v[i][2] for i in q]) > 1.50)], 'skin')); hd.closed = False; add(hd, rigid('Head')).paint(face_paint); FB = bvh(hd); HW = rigid('Head')
def dec(x0, x1, top, bot, nx, nz, zone, off, bulge=0.0, mirror=False):
    for s in ((1, -1) if mirror else (1,)): add(decal(FB, x0 if s == 1 else -x1, x1 if s == 1 else -x0, (lambda x: top(abs(x))) if mirror else top, (lambda x: bot(abs(x))) if mirror else bot, nx, nz, zone, off, bulge), HW)
E0, E1 = .0135, .0490; eu = lambda x: (x - E0) / (E1 - E0)
etop = lambda x: 1.5835 + .0035 * eu(x) + .0088 * max(0, math.sin(math.pi * min(max(eu(x), 0), 1) ** .85)) ** .7
ebot = lambda x: 1.5835 + .0035 * eu(x) - .0074 * max(0, math.sin(math.pi * min(max(eu(x), 0), 1) ** 1.15)) ** .8
dec(E0, E1, etop, ebot, 11, 4, 'white', .0010, mirror=True)
def disc(cx, cz, r, zone, off, n=9, sx=1.0, clip=True):
    for s in (1, -1):
        X = lambda x: abs(x); c = lambda x: math.sqrt(max(r * r - ((abs(x) - cx) / sx) ** 2, 0))
        t = (lambda x: min(cz + c(x), etop(abs(x)) - .0002)) if clip else (lambda x: cz + c(x)); b = (lambda x: max(cz - c(x), ebot(abs(x)) + .0002)) if clip else (lambda x: cz - c(x))
        x0, x1 = (cx - r * sx, cx + r * sx); x0, x1 = (x0, x1) if s == 1 else (-x1, -x0); add(decal(FB, x0, x1, t, b, n, 3, zone, off), HW)
IX, IZ = .0310, 1.5870
disc(IX, IZ, .0088, 'pupil', .0014); disc(IX, IZ, .0079, 'iris', .0018); disc(IX, IZ - .0026, .0050, 'iris2', .0021, 7); disc(IX, IZ, .0040, 'pupil', .0025, 7)
for s in (1, -1): add(decal(FB, s * IX + .0008, s * IX + .0044, lambda x: 1.5922, lambda x: 1.5890, 3, 2, 'spark', .0030), HW)
W1 = E1 + .0055; lt = lambda x: etop(min(x, E1)) + (.0030 if x <= E1 else .0030 - .0002) * (1 if x > E0 + .003 else .5) + max(0, x - E1) * .75; lb = lambda x: etop(min(x, E1)) - .0004 + max(0, x - E1) * 1.05
dec(E0 - .001, W1, lt, lambda x: min(lb(x), lt(x) - .0002), 12, 2, 'lash', .0028, mirror=True)
dec(E0 + .008, E1, lambda x: ebot(x) + .0002, lambda x: ebot(x) - .0009, 7, 2, 'nose', .0014, mirror=True)
dec(E0 + .003, E1 + .002, lambda x: etop(min(x, E1)) + .0058, lambda x: etop(min(x, E1)) + .0045, 9, 2, 'lid', .0012, mirror=True)
B0, B1 = .0125, .0530; bu = lambda x: (x - B0) / (B1 - B0)
for s, lift in ((1, .0030), (-1, .0)):   # one brow rides higher: cocky, not angry
    bc = lambda x, l=lift: 1.6070 + l * .8 + (.0085 + l) * math.sin(min(bu(abs(x)) * .72, 1) * math.pi * .72) ; bh = lambda x: .0030 * (1 - .82 * max(0, bu(abs(x)) - .25) / .75)
    x0, x1 = (B0, B1) if s == 1 else (-B1, -B0); add(decal(FB, x0, x1, lambda x: bc(x) + bh(x), lambda x: bc(x) - bh(x), 11, 2, 'brow', .0020, .0008), HW)
# lips with a slight one-sided smirk
LW = .0205; sm = lambda x: .0022 * (x / LW) ** 2 + .0016 * max(0, x / LW)
lm = lambda x: 1.5200 + sm(x) + .0007 * math.cos(x / LW * 3 * math.pi) * (abs(x) < LW)
lu = lambda x: lm(x) + .0062 * (1 - (abs(x) / LW) ** 1.7) - .0016 * float(gauss(x, .0030)); ld = lambda x: lm(x) - .0084 * max(0, 1 - (abs(x) / LW) ** 2.2) ** .9
add(decal(FB, -LW, LW, lambda x: max(lu(x), lm(x) + .0001), lm, 13, 4, 'lip2', .0006, .0012), HW); add(decal(FB, -LW * .93, LW * .93, lm, lambda x: min(ld(x), lm(x) - .0001), 13, 4, 'lip', .0006, .0020), HW).paint(lambda z, p, n, c: mix(c, hexc('#e0a09f'), (.55 * gauss(p[:, 0] - .002, .006) * gauss(p[:, 2] - 1.5160, .0016))[:, None]))
add(decal(FB, -LW * 1.08, LW * 1.10, lambda x: lm(x) + .0007, lambda x: lm(x) - .0007, 13, 2, 'lipline', .0016), HW)
for s in (1, -1): add(decal(FB, s * .0058 - .0024, s * .0058 + .0024, lambda x: 1.5462, lambda x: 1.5444, 3, 2, 'nose', .0010), HW)
# glasses: thin rounded rectangles bent round the face
GY = -.1035
def gpt(x, z): return (x, GY + 2.6 * max(0, abs(x) - .012) ** 2 * 2.2, z)
def lens(s):
    x0, x1, z0, z1, r = .0075, .0570, 1.5672, 1.6042, .007; p = []
    for cx, cz, a0 in ((x1 - r, z1 - r, 0), (x0 + r, z1 - r, 90), (x0 + r, z0 + r, 180), (x1 - r, z0 + r, 270)):
        for a in (0, 45, 90): q = math.radians(a0 + a); p.append((cx + r * math.cos(q), cz + r * math.sin(q)))
    d = []
    for i, a in enumerate(p):  # extra points on the long edges keep the bend smooth
        b = p[(i + 1) % len(p)]; d.append(a)
        if math.dist(a, b) > .02: d += [tuple(mix(np.array(a), np.array(b), t)) for t in (.33, .66)]
    return np.array([gpt(s * x, z + .0012 * (x - .03) / .03) for x, z in d])
for s in (1, -1):
    L_ = lens(s); add(loop_tube(L_, .0011, 6, 'glass'), HW)
    e = gpt(s * .0560, 1.594); add(tube([(*e, .0013, .0017), (s * .068, e[1] + .020, 1.595, .0013, .0019), (s * .074, -.03, 1.594, .0013, .0019), (s * .075, .02, 1.59, .0013, .0019)], 6, 8, 'glass'), HW)
add(tube([(*gpt(-.0088, 1.5915), .0013, .0013), (0, GY - .0005, 1.5940, .0013, .0013), (*gpt(.0088, 1.5915), .0013, .0013)], 6, 7, 'glass'), HW)

# ---------------------------------------------------------------- hair
FE = 40.0; hc = np.r_[np.linspace(0, FE, 11), FE + 2.2, np.linspace(FE + 9, 180, 17)]; ht = np.radians(np.r_[hc, 360 - hc[1:-1][::-1]]); NH = len(ht)
HA = [(1.45, .101, .100, .100), (1.48, .1025, .103, .104), (1.53, .1000, .106, .108), (1.58, .0955, .1065, .110), (1.63, .0915, .106, .108)]
def hem(k):
    d = min(math.degrees(ht[k]), 360 - math.degrees(ht[k]))
    if d <= FE + .1: return 1.6250 + (.0040 if (k if k < NH / 2 else NH - k) % 2 else -.0035) - .004 * (d / FE) ** 2
    return mix(1.462, 1.476, float(sstep(50, 130, d)))
def hp(k, phi=None, u=None):
    t = ht[k]; groove = [1.0, .35, -.9, .35][(k if k <= NH / 2 else NH - k) % 4]
    if phi is not None: a, bf, bb = interp(HA, 1.63)[0]; z = 1.632 + .117 * math.cos(phi); s = math.sin(phi) ** .86; am = .0022 * s
    else: z = mix(1.632, hem(k), u); a, bf, bb = interp(HA, z)[0]; s = 1; am = .0028; 
    x, y = spt(t, a * s, bf * s, bb * s, HC[1] + .001, 2.12); n = norm(V(x, y - HC[1], 0)); c = 0
    if u is not None and u > .7 and hem(k) < 1.55: c = -.012 * ((u - .7) / .3) ** 2   # the bob tucks in at the ends
    return V(x, y, z) + n * (groove * am + c)
HR = [[hp(k, phi=p) for k in range(NH)] for p in np.radians([7, 18, 31, 45, 58, 70, 81])] + [[hp(k, u=u) for k in range(NH)] for u in (0, .18, .36, .54, .72, .87, 1.0)]
ho = grid(np.array(HR), 'hair', caps=(True, False), closed=False)
def hair_paint(z, p, n, c):
    a = np.degrees(np.arctan2(p[:, 0], -(p[:, 1] - HC[1]))); i = np.abs(np.abs(a)[:, None] - hc[None]).argmin(1); line = (i % 4 == 2) * 1.0; out = (n[:, 0] * p[:, 0] + n[:, 1] * (p[:, 1] + .008) + n[:, 2] * (p[:, 2] - 1.6)) > 0
    halo = gauss(p[:, 2] - 1.700 - .006 * np.cos(np.radians(a) * 9), .010); low = gauss(p[:, 2] - 1.505, .016) * .35
    c = mix(c, hexc('#5d6a96'), ((.42 * line + .60 * halo + low * .7) * out).clip(0, .9)[:, None]); return mix(c, hexc('#3b2a52'), (.35 * sstep(1.60, 1.48, p[:, 2]))[:, None])
add(thicken(ho, -.011, inner='hair_in', keep=lambda k: 10 * NH <= k < 13 * NH), HW).paint(hair_paint)

# ---------------------------------------------------------------- necklace
nk = [(s * x, T(math.atan2(x, 1) * 1.0, 1.4)[1], z) for s, x, z in ()]
ch = [T(math.radians(a), interp([(0, 1.338), (25, 1.362), (55, 1.408), (90, 1.432)], abs(a))[0, 0], .0022) for a in np.linspace(-56, 56, 13)]
add(tube([(*p, .0016, .0016) for p in ch], 4, 13, 'gold'), BW); q = V(*T(0, 1.330, .004)); add(ball(q, (.0085, .005, .0105), 'gold', 10, 6), BW); add(ball(q + V(0, -.0025, 0), (.0065, .005, .0085), 'gem', 10, 6), BW)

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
body = build('Body', parts, PAL, rig); katana = build('Katana', kt, PAL, rig, ao=.35)

# ================================================================ animation (hands and blade are in chest space)
tau = 2 * math.pi; S_ = lambda t, p=0: math.sin(tau * (t + p)); C_ = lambda t, p=0: math.cos(tau * (t + p))
def rib(P, t, base=0, amp=6, f=1): P['Ribbon_1'] = (base + amp * S_(t * f), amp * .8 * C_(t * f), 0); P['Ribbon_2'] = (base * .6 + amp * 1.5 * S_(t * f, -.18), amp * S_(t * f, -.25), 0); return P
def idle(t):
    b = S_(t); return rib({'hips': V(-.030, .0, -.018 + .003 * b), 'Hips': (0, -4, 6), 'Spine': (-1 + .5 * b, 4, -4), 'Chest': (-2 + 1.6 * b, 3, -5), 'Neck': (3 - .8 * b, -2, 4), 'Head': (1 - .8 * b, -4 + .8 * S_(t, .2), 5 + 1.5 * S_(t, .1)),
        'foot_L': (.055, -.075, 0, 0, 22), 'foot_R': (-.015, .03, 0, 0, -14), 'hand_R': (-.300, -.045, .925 + .004 * b), 'pole_R': (-.6, 1, 0), 'blade_R': (-.34, -.50, -.80 + .015 * b), 'hand_L': (.218, -.030, 1.045 + .003 * b), 'pole_L': (1, .55, -.05), 'blade_L': (.25, .75, .55), 'knuck_L': (-.3, -.9, -.5)}, t, 0, 3)
FOOT = [(0, -.27, .015, -8), (.10, -.10, 0, 0), (.22, .10, .005, 8), (.34, .33, .075, 42), (.46, .47, .27, 78), (.60, .20, .36, 72), (.74, -.16, .31, 30), (.88, -.38, .14, -4), (1, -.27, .015, -8)]
def step(t, x=0, k=FOOT): y, z, p = interp(k, t, True)[0]; return (x, y, z, p, 0)
def run(t):
    b = math.cos(2 * tau * (t - .12)); y = C_(t)   # t=0: left foot lands
    return rib({'hips': V(0, -.02, -.055 - .030 * b), 'Hips': (13, 2.5 * S_(t), -9 * y), 'Spine': (7, 0, 5 * y), 'Chest': (6, 0, 14 * y), 'Neck': (-9, 0, -5 * y), 'Head': (-11, 0, -6 * y), 'foot_L': step(t, -.045), 'foot_R': step(t + .5, .045),
        'hand_L': (.235 - .05 * y, -.06 + .24 * y, 1.045 + .07 * -y * (y < 0) + .02 * y), 'pole_L': (.6, 1, -.2), 'Hand_L': (0, 0, 0), 'hand_R': (-.335, .115 - .085 * y, 1.015 - .02 * y), 'pole_R': (-.7, .9, .2), 'blade_R': (-.46, .78, -.52 + .06 * b)}, t, 38, 9, 2)
READY = dict(hips=(0, 0, -.05), Hips=(4, 0, -8), Spine=(3, 0, 0), Chest=(3, 0, 0), Neck=(-3, 0, 3), Head=(-4, 0, 4), foot_L=(.03, -.17, 0, 0, 5), foot_R=(-.04, .15, 0, 4, -18), hand_R=(-.30, -.10, 1.02), blade_R=(-.45, -.55, -.55), pole_R=(-.7, .9, -.1), hand_L=(.27, -.12, 1.05), pole_L=(.8, .8, -.2), Hand_L=(0, 0, 0), Ribbon_1=(5, 0, 0), Ribbon_2=(5, 0, 0))
slash1 = keyed([(0, READY), (.12, dict(Hips=(4, 0, -16), Spine=(2, 0, -16), Chest=(2, -4, -26), Neck=(-2, 0, 16), Head=(-3, 0, 18), hand_R=(-.42, .03, 1.27), blade_R=(-.62, .72, .25), hand_L=(.16, -.32, 1.18), Ribbon_1=(8, -10, 0))),
    (.23, dict(Spine=(6, 0, 4), Chest=(6, 0, 8), Neck=(-4, 0, -4), Head=(-5, 0, -4), hand_R=(-.20, -.45, 1.24), blade_R=(-.50, -.86, .05), hand_L=(.30, -.10, 1.10))), (.34, dict(Hips=(6, 0, 6), Spine=(7, 0, 18), Chest=(6, 3, 26), Neck=(-4, 0, -16), Head=(-5, 0, -16), hand_R=(.13, -.40, 1.20), blade_R=(.93, -.32, -.02), hand_L=(.36, .12, 1.08), Ribbon_1=(20, 24, 0), Ribbon_2=(20, 26, 0))),
    (.52, dict(Spine=(6, 0, 20), Chest=(5, 3, 30), hand_R=(.17, -.31, 1.18), blade_R=(.80, .55, -.05))), (1, READY)])
slash2 = keyed([(0, READY), (.12, dict(Hips=(8, 0, 4), Spine=(9, 0, 16), Chest=(8, 4, 24), Neck=(-6, 0, -14), Head=(-7, 0, -14), hand_R=(.10, -.33, 1.02), blade_R=(.72, .10, -.66), hand_L=(.33, .10, 1.06))),
    (.23, dict(Spine=(3, 0, -2), Chest=(2, 0, -4), Neck=(-3, 0, 2), Head=(-4, 0, 3), hand_R=(-.14, -.47, 1.20), blade_R=(.10, -.97, .10))), (.34, dict(Hips=(0, 0, -14), Spine=(-4, 0, -16), Chest=(-5, -5, -24), Neck=(2, 0, 14), Head=(0, 0, 18), hand_R=(-.42, -.14, 1.50), blade_R=(-.74, -.08, .72), hand_L=(.20, -.30, 1.16), Ribbon_1=(20, -24, 0), Ribbon_2=(20, -26, 0))),
    (.52, dict(hand_R=(-.42, -.05, 1.53), blade_R=(-.52, .55, .72))), (1, READY)])
slash3 = keyed([(0, READY), (.13, dict(hips=(0, .03, -.02), Hips=(-4, 0, -14), Spine=(-9, 0, -12), Chest=(-11, 0, -14), Neck=(6, 0, 10), Head=(6, 0, 12), hand_R=(-.13, -.08, 1.68), blade_R=(-.12, .80, .55), hand_L=(-.02, -.10, 1.62), pole_R=(-1, -.1, .1), pole_L=(1, -.1, .1))),
    (.23, dict(hips=(0, -.03, -.08), Spine=(8, 0, 0), Chest=(8, 0, 2), Neck=(-2, 0, 0), Head=(-4, 0, 0), hand_R=(-.08, -.45, 1.42), blade_R=(-.04, -.62, .78), hand_L=(.03, -.42, 1.34))),
    (.34, dict(hips=(0, -.06, -.17), Hips=(12, 0, 2), Spine=(18, 0, 6), Chest=(16, 0, 10), Neck=(-12, 0, -6), Head=(-14, 0, -6), hand_R=(-.03, -.42, 1.06), blade_R=(.10, -.95, .27), hand_L=(.08, -.36, 1.00), foot_L=(.03, -.24, 0, 0, 5), foot_R=(-.04, .24, .04, 25, -10), Ribbon_1=(-25, 0, 0), Ribbon_2=(-30, 0, 0))),
    (.60, dict(hand_R=(-.02, -.37, 1.00), blade_R=(.22, -.94, .12))), (1, READY)])
RUNP = {k: tuple(np.ravel(v)) for k, v in run(.0).items()}; IDP = {k: tuple(np.ravel(v)) for k, v in idle(0).items()}
dash = keyed([(0, {**RUNP}), (.35, dict(hips=(0, -.05, -.30), Hips=(34, 0, -10), Spine=(14, 0, 4), Chest=(8, 0, 12), Neck=(-22, 0, -4), Head=(-24, 0, -4), foot_L=(-.01, -.36, 0, 0, 0), foot_R=(.0, .50, .06, 48, 0), hand_L=(.20, -.30, 1.12), hand_R=(-.33, .27, 1.10), blade_R=(-.30, .63, -.70), Ribbon_1=(70, 0, 0), Ribbon_2=(25, 0, 0))),
    (.72, dict(hips=(0, -.05, -.28), foot_R=(.0, .46, .08, 50, 0))), (1, {**RUNP, 'hips': (0, -.03, -.12)})])
hurt = keyed([(0, READY), (.28, dict(hips=(.02, .07, -.07), Hips=(-8, 4, 6), Spine=(-10, 4, 8), Chest=(-13, 5, 12), Neck=(12, 0, -6), Head=(14, 8, -8), hand_R=(-.40, -.16, 1.14), blade_R=(-.72, -.45, -.25), hand_L=(.22, -.34, 1.28))), (1, READY)])
death = keyed([(0, READY), (.14, dict(hips=(0, .06, -.10), Hips=(-6, 0, 0), Spine=(-10, 0, 6), Chest=(-12, 0, 8), Neck=(12, 0, 0), Head=(16, 0, -6), hand_R=(-.40, -.12, 1.10), blade_R=(-.8, -.3, -.1), hand_L=(.34, -.10, 1.16))),
    (.42, dict(hips=(0, .0, -.485), Hips=(2, 0, 0), Spine=(12, 0, 0), Chest=(14, 0, 0), Neck=(18, 0, 0), Head=(14, 0, 6), foot_L=(.0, .36, -.045, 88, 0), foot_R=(.0, .38, -.045, 88, 0), hand_R=(-.36, -.05, .96), blade_R=(-.5, -.8, -.12), hand_L=(.30, -.05, .92))),
    (.56, dict(hips=(0, -.02, -.50), Hips=(12, 0, 0))), (.80, dict(hips=(0, -.42, -.815), Hips=(84, 0, 0), Spine=(2, 0, 0), Chest=(0, 0, 0), Neck=(-4, 0, 22), Head=(-6, 0, 42), foot_L=(.03, .47, -.040, 92, 0), foot_R=(-.02, .44, -.040, 92, 0), hand_R=(-.42, -.06, 1.56), pole_R=(-1, .2, -.4), blade_R=(-.45, -.02, .88), hand_L=(.40, -.03, 1.30), pole_L=(1, .2, .4))),
    (.87, dict(hips=(0, -.42, -.800))), (.94, dict(hips=(0, -.42, -.818))), (1, dict(hips=(0, -.42, -.818)))])
victory = keyed([(0, IDP), (.16, dict(Spine=(0, 0, -8), Chest=(-4, 0, -12), hand_R=(-.42, -.22, 1.16), blade_R=(-.72, -.60, .30), hand_L=(.24, -.06, 1.03))), (.34, dict(Spine=(-3, 3, 2), Chest=(-6, 2, 4), Neck=(2, 0, 2), Head=(-6, -6, 6), hand_R=(-.27, -.29, 1.42), pole_R=(-1, .3, -.5), blade_R=(-.10, .55, .85), hand_L=(.218, -.03, 1.045))),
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

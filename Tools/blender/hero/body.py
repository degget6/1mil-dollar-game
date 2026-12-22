"""Anatomy: loads the CC0 base (see docs/credits.md), reshapes it into our heroine and paints her skin.
Painting works in the coordinates of the untouched base, so features stay on the anatomy whatever the warp does."""
from lib import *
EYE = V(.0329, -.1212, 1.5344); ER = .0120; ES = 1.60; OFF = V(.0020, .0040, -.0010)        # base eyeball, how much bigger ours is, where it moves (x outwards)
def load():
    return np.load(os.path.join(HERE, 'base.npz'))              # made by extract.py

def warp_face(p):
    p = p.copy(); ax = np.abs(p[:, 0]); sg = np.sign(p[:, 0]); front = ss(-.02, -.075, p[:, 1])
    d = p[:, 2] - curve([(0, 1.4670), (.012, 1.4667), (.018, 1.4664), (.021, 1.4656), (.0225, 1.4650)], ax); p[:, 2] -= d * np.exp(-(d / .0022) ** 4) * ss(.0245, .0225, ax) * front      # the scan's lips stand 2.7 mm apart: closed
    # jaw and chin: narrow, tapering; cheeks hollow a little under high cheekbones
    z = p[:, 2]; k = curve([(1.38, 1), (1.405, .94), (1.425, .770), (1.445, .815), (1.465, .865), (1.485, .915), (1.505, .965), (1.53, .975), (1.57, .98), (1.64, 1)], z); neck = ss(-.082, -.050, p[:, 1]) * ss(1.475, 1.44, z); k = mix(k, 1, neck)
    p[:, 0] *= k
    p += np.c_[sg * .0034, np.full(len(p), -.0030), np.zeros(len(p))] * (blob(np.c_[ax, p[:, 1:]], (.052, -.112, 1.514), (.016, .022, .011)))[:, None]
    p += np.c_[sg * -.0006, np.full(len(p), -.0008), np.zeros(len(p))] * (blob(np.c_[ax, p[:, 1:]], (.043, -.115, 1.482), (.016, .028, .016)))[:, None]                 # cheeks hollow a little
    p[:, 2] += (.0030 * ss(1.492, 1.474, z) + .0075 * ss(1.462, 1.425, z)) * front                                                       # shorter chin
    p[:, 1] -= .0030 * ga(p[:, 0], .014) * ga(z - 1.434, .010) * front                                    # pointed but soft
    # nose: slimmer, shorter, tip slightly up
    n = ga(ax, .016) * ss(1.482, 1.492, z) * ss(1.548, 1.525, z) * ss(-.128, -.140, p[:, 1]); p[:, 0] *= 1 - .36 * ss(.032, .014, ax) * ss(1.480, 1.490, z) * ss(1.530, 1.504, z) * ss(-.120, -.134, p[:, 1])
    y0 = -.1385; d = np.minimum(p[:, 1] - y0, 0); p[:, 1] -= d * .17 * ss(1.484, 1.494, z) * ss(1.545, 1.520, z) * ga(ax, .022)
    k = ss(1.480, 1.490, z) * ss(1.535, 1.510, z) * ss(-.130, -.142, p[:, 1]) * ga(ax, .020); p[:, 1] += (-.141 - p[:, 1]) * .10 * k; p[:, 2] -= .0034 * ss(-.150, -.163, p[:, 1]) * ss(1.482, 1.492, z) * ss(1.530, 1.505, z) * ga(ax, .012); p[:, 0] *= 1 - .10 * ss(.030, .012, ax) * ss(1.480, 1.488, z) * ss(1.512, 1.498, z) * ss(-.120, -.134, p[:, 1]);      # tip down, so the nostrils do not face us
    p[:, 1] += .0006 * ga(ax, .007) * ga(z - 1.524, .010) * front
    # brow ridge back, forehead smooth
    p[:, 1] += .0024 * ga(ax - .022, .018) * ga(z - 1.560, .010) * front
    # mouth: fuller lips, a little narrower, corners up, one corner more (the smirk)
    zm = .0030 + curve([(0, 1.4668), (.012, 1.4664), (.025, 1.4650), (.04, 1.465)], ax); z = p[:, 2]; w = ss(.036, .022, ax) * front; dz = z - zm; up = ss(.024, .010, dz) * ss(-.022, -.009, dz) * w
    p[:, 2] += dz * up * np.where(dz > 0, .02, .06); p[:, 1] += up * (.0024 * ga(dz - .0060, .0060) + .0016 * ga(dz + .0055, .0060)) * ss(.024, .010, ax)
    p[:, 0] *= 1 + .05 * ss(.045, .025, ax) * ga(dz, .016) * front
    c = ga(ax - .0245, .0080) * ga(dz, .0090) * front; p[:, 2] += c * np.where(p[:, 0] > 0, .0088, .0046); p[:, 0] += c * sg * np.where(p[:, 0] > 0, .0022, 0)
    # eyes: bigger, outer corner lifted
    for s in (1, -1):
        e = EYE * (s, 1, 1); q = p - e; r = np.linalg.norm(q * (1, .8, 1.05), axis=1); w = ss(mix(.036, .046, ss(-.014, .014, q[:, 0] * s)), .0150, r) * front
        a = math.radians(11.0) * s; rot = np.c_[q[:, 0] * math.cos(a) - q[:, 2] * math.sin(a), q[:, 1], q[:, 0] * math.sin(a) + q[:, 2] * math.cos(a)]
        p += ((rot * ES - q) * w[:, None]) + OFF * (s, 1, 1) * w[:, None]
        u = q[:, 2] / ER                                                                              # heavy, unimpressed lids
        p[:, 2] += w * (-.0047 * ss(.05, .5, u) * ss(1.9, .9, u) * ga(q[:, 0] * s + .002, .012) - .0010 * ss(-.1, -.4, u) * ss(-1.5, -.9, u) * ga(q[:, 0] * s - .003, .010))
        c = e + OFF * (s, 1, 1); d = p - c; r = np.linalg.norm(d, axis=1); lim = ER * ES + .0007; k = (r < lim) & (d[:, 1] < -.002) & (w > .2); p[k] = c + d[k] * (lim / r[k])[:, None]   # lids lie on the eyeball, never in it
    # shorter middle of the face: nose, mouth and chin come up towards the eyes
    z = p[:, 2]; p[:, 2] += curve([(1.38, 0), (1.415, .0075), (1.434, .0105), (1.468, .0130), (1.490, .0085), (1.510, .0036), (1.528, 0), (1.6, 0)], z) * ss(-.045, -.085, p[:, 1]); return p
def calm(v, f, base):
    """Irons out folds the warp squeezed around the eyes, and the scan's tear troughs."""
    q = np.c_[np.abs(base[:, 0]), base[:, 1:]]; r = np.linalg.norm((q - EYE)[:, [0, 2]] * (1, 1), axis=1); w = ss(.0165, .0215, r) * ss(.050, .030, r) * ss(-.06, -.09, base[:, 1]) * ss(1.552, 1.540, base[:, 2]); w = np.maximum(w, .7 * blob(q, (.022, -.13, 1.513), (.013, .03, .010))) * ss(.0135, .0175, q[:, 0]); w = np.maximum(w, .8 * blob(q, (.034, -.13, 1.484), (.016, .04, .020)) * ss(.0275, .0315, q[:, 0])); w = np.maximum(w, .9 * blob(q, (0, -.14, 1.558), (.030, .03, .016)) * ss(1.546, 1.551, q[:, 2]))
    w = np.maximum(w, .95 * blob(q, (.0268, -.134, 1.4650), (.0028, .012, .0028)))      # the pit at the corner of the mouth
    return smooth(v, f, 90, .5, w)
def eye_at(s): return EYE * (s, 1, 1) + OFF * (s, 1, 1), ER * ES

# ---------------------------------------------------------------- body proportions and skeleton
TRUNK = [(0, 1), (.40, .99), (.62, 1.01), (.74, .995), (.80, .960), (.86, .920), (.91, .885), (.96, .84), (1.01, .79), (1.06, .78), (1.11, .82), (1.17, .90), (1.26, .96), (1.34, .94), (1.40, 1)]      # width by height
LIFT = .050                                                      # heels
NECK = -.006                                                     # how much longer (shorter) the neck is than the scan
def warp_body(p):
    """Base -> our rest shape: calmer chest, slim neck, longer legs, standing on heels. The face warp comes first."""
    p = warp_face(p); ax = np.abs(p[:, 0]); z = p[:, 2].copy()
    b = blob(np.c_[ax, p[:, 1:]], (.072, -.150, 1.195), (.055, .040, .055)); p[:, 1] += np.maximum(-.108 - p[:, 1], 0) * .52 * b
    n = ss(1.352, 1.395, z) * ss(1.47, 1.425, z) * ss(.085, .060, ax) * ss(-.125, -.095, p[:, 1]); p[:, 0] *= 1 - .27 * n; p[:, 1] = mix(p[:, 1], -.022, .10 * n); p[:, 2] += NECK * ss(1.372, 1.418, z)
    # drawn proportions: narrow shoulders, a waist at the belt, hips; the arms only move in
    lo = curve([(.95, .205), (1.10, .170), (1.20, .140), (1.30, .085), (1.36, .060), (1.385, .20)], z); arm = ss(lo, lo + .055, ax); k = curve(TRUNK, z)
    p[:, 0] = mix(p[:, 0] * k, p[:, 0] - np.sign(p[:, 0]) * .022, arm); p[:, 1] = mix(p[:, 1], -.02 + (p[:, 1] + .02) * curve([(.87, 1), (.98, .90), (1.07, .88), (1.2, 1)], z), 1 - arm)
    p[:, 1] -= np.maximum(p[:, 1] - .045, 0) * .22 * ga(z - .87, .07)
    p[:, 2] += rise(z) - z + LIFT; return p
def rise(z): return np.where(z > 1.27, z + .061, curve([(0, 0), (.10, .105), (.49, .545), (.90, .970), (1.02, 1.090), (1.27, 1.331)], z))      # long legs, a short trunk
def up(z): return float(rise(z)) + LIFT
def joint(p): return warp_body(np.array([p], float))[0]
_F = {'Thumb': [(.345, -.068, .845), (.343, -.098, .829), (.351, -.122, .808), (.358, -.143, .791)], 'Index': [(.388, -.096, .786), (.4025, -.115, .7535), (.4045, -.1262, .7345), (.4076, -.1318, .7214)], 'Middle': [(.389, -.071, .784), (.410, -.0855, .745), (.4142, -.0965, .7205), (.4168, -.1028, .6978)],
      'Ring': [(.386, -.048, .779), (.4065, -.056, .743), (.409, -.0645, .7195), (.4107, -.0721, .6956)], 'Pinky': [(.377, -.024, .776), (.3945, -.0245, .748), (.3995, -.0252, .729), (.4043, -.0267, .7064)]}
def skeleton(fingers=True):
    """bone -> (head, tail, parent), our rest space."""
    q = lambda *p: tuple(joint(p)); J = {'Hips': (q(0, -.020, .925), q(0, -.030, 1.015), None), 'Spine': (q(0, -.030, 1.015), q(0, -.030, 1.14), 'Hips'), 'Chest': (q(0, -.030, 1.14), q(0, -.012, 1.365), 'Spine'), 'Neck': (q(0, -.012, 1.365), q(0, -.040, 1.462), 'Chest'), 'Head': (q(0, -.040, 1.462), q(0, -.040, 1.64), 'Neck')}
    for S, g in (('L', 1), ('R', -1)):
        m = lambda p: tuple(joint(p) * (g, 1, 1)); sh, el, wr, kn, hp, k, an, to = (.163, .015, 1.312), (.236, .031, 1.068), (.335, -.022, .872), (.389, -.066, .784), (.085, -.004, .880), (.104, -.008, .485), (.124, .045, .085), (.140, -.075, .012)
        J['UpperArm_' + S] = (m(sh), m(el), 'Chest'); J['LowerArm_' + S] = (m(el), m(wr), 'UpperArm_' + S); J['Hand_' + S] = (m(wr), m(kn), 'LowerArm_' + S); J['UpperLeg_' + S] = (m(hp), m(k), 'Hips'); J['LowerLeg_' + S] = (m(k), m(an), 'UpperLeg_' + S); J['Foot_' + S] = (m(an), m(to), 'LowerLeg_' + S)
        if fingers:
            for n, p in _F.items():
                for i in range(3): J[f'{n}{i + 1}_{S}'] = (m(p[i]), m(p[i + 1]), f'{n}{i}_{S}' if i else 'Hand_' + S)
    return J
def heat(v, f, J):
    """Smooth bone weights (Blender's bone heat; it fails on metre-sized fingers, so everything is 30 times bigger here). Returns names, (N, bones)."""
    ad = bpy.data.armatures.new('w'); a = bpy.data.objects.new('w', ad); bpy.context.collection.objects.link(a); bpy.context.view_layer.objects.active = a; bpy.ops.object.mode_set(mode='EDIT')
    for k, (h, t, p) in J.items(): e = ad.edit_bones.new(k); e.head, e.tail = V(*h) * 30, V(*t) * 30; e.parent = ad.edit_bones[p] if p else None
    bpy.ops.object.mode_set(mode='OBJECT'); o = make('w', v * 30, f); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); a.select_set(True); bpy.context.view_layer.objects.active = a; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    N = list(J); W = np.zeros((len(v), len(N)), 'f'); ix = {g.index: N.index(g.name) for g in o.vertex_groups}
    for i, vt in enumerate(o.data.vertices):
        for g in vt.groups: W[i, ix[g.group]] = g.weight
    bpy.data.objects.remove(o); bpy.data.objects.remove(a); return N, W / np.maximum(W.sum(1, keepdims=True), 1e-6)

# ---------------------------------------------------------------- skin paint, base coordinates
def lips(p):
    """0..1 mask of the red of the lips, and which lip (+ upper)."""
    ax = np.abs(p[:, 0]); zm = curve([(0, 1.4668), (.012, 1.4664), (.025, 1.4650), (.04, 1.465)], ax)
    top = curve([(0, 1.4752), (.0035, 1.4764), (.0070, 1.4768), (.012, 1.4742), (.018, 1.4705), (.0235, 1.4666), (.0262, 1.4648)], ax); bot = curve([(0, 1.4556), (.006, 1.4557), (.012, 1.4574), (.018, 1.4605), (.0235, 1.4637), (.0262, 1.4648)], ax)
    m = ss(.0009, -.0009, p[:, 2] - top) * ss(-.0010, .0008, p[:, 2] - bot) * ss(.0266, .0250, ax) * ss(-.128, -.134, p[:, 1]); return m, p[:, 2] - zm
def skin(p, n):
    """Albedo (sRGB) for base points p with normals n."""
    N = len(p); c = np.tile(hexc('#f2c5a7'), (N, 1)); ax = np.abs(p[:, 0]); x, y, z = p.T; fr = ss(-.05, -.09, y); M = lambda h, k: np.clip(k, 0, 1)[:, None] * (hexc(h) - c)
    q = np.c_[ax, y, z]; head = ss(1.40, 1.43, z)
    c += M('#e8998a', .42 * blob(q, (.046, -.128, 1.502), (.018, .03, .013)) * head)                         # blush
    c += M('#f8d6ba', .55 * blob(q, (.050, -.12, 1.519), (.014, .03, .006)) * head)                         # light on the cheekbone
    c += M('#d99279', .16 * blob(q, (0, -.165, 1.500), (.013, .014, .010)) * head + .25 * blob(q, (.012, -.150, 1.493), (.007, .012, .006)) * head)   # nose tip and wings
    c += M('#a9727a', .42 * blob(q, (.036, -.13, 1.543), (.016, .02, .006)) * head)                         # upper lids, warm
    c += M('#4a3644', .55 * blob(q, (.0455, -.125, 1.5400), (.008, .02, .0036)) * head)                      # smoky outer corner
    c += M('#d9a091', .12 * blob(q, (.030, -.13, 1.5225), (.013, .02, .004)) * head)                        # under the eye
    c += M('#d6a08a', .26 * ss(.050, .070, ax) * ss(1.54, 1.50, z) * head + .35 * ss(1.450, 1.425, z) * ss(-.10, -.06, y) * head)
    c += M('#d9937c', .28 * ga(z - 1.4495, .0035) * ga(x, .013) * fr)                                       # shadow under the lip
    c += M('#8a4a40', .55 * blob(q, (.0058, -.1548, 1.4985), (.0040, .0048, .0026)))                         # inside of the nostrils
    m, up = lips(p); lip = np.where(up[:, None] > 0, hexc('#9e4a55'), hexc('#ba6068')); lip = lip + (hexc('#d99290') - lip) * (.55 * ga(x - .003, .008) * ga(up + .0055, .0018))[:, None]; lip = lip + (hexc('#5e2630') - lip) * (.80 * ga(up, .0015))[:, None]
    lip = lip * (1 + .05 * np.sin(x * 5200 + 6 * noise(p * 300)))[:, None]; c = c + (lip - c) * m[:, None]
    c *= (1 + .010 * noise(p * 260, 3) + .008 * noise(p * 60, 5))[:, None]; return np.clip(c, 0, 1)

# ---------------------------------------------------------------- lashes, liner, brows (thin tapered strips on the finished face)
def strips(paths, width, prof=(.7, 1, .8, .05), n=4, sidev=(0, -1, 0)):
    vs, fs, uv, o = [], [], [], 0
    for k, P in enumerate(paths):
        P = spline(P, n); T = unit(np.gradient(P, axis=0)); S = unit(np.cross(T, sidev)); w = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, len(prof)), prof) * (width[k] if np.ndim(width) else width)
        vs.append(np.stack([P - S * w[:, None], P + S * w[:, None]], 1).reshape(-1, 3)); fs += [[o + 2 * i, o + 2 * i + 1, o + 2 * i + 3, o + 2 * i + 2] for i in range(n - 1)]; uv.append(np.stack(np.meshgrid([0, 1], np.linspace(0, 1, n)), -1).reshape(-1, 2)); o += 2 * n
    return np.concatenate(vs), np.array(fs), np.concatenate(uv)
def lid_edge(T, s, n=40):
    """Points of the upper and lower lid edge of the finished face; T = its BVH."""
    c, r = eye_at(s); up, lo = [], []
    for x in np.linspace(-.0235, .0240, n):
        zs = np.arange(-.014, .016, .00012); vis = []
        for z in zs:
            h = T.ray_cast(Vector((c[0] + s * x, -.3, c[2] + z)), Vector((0, 1, 0)))[0]; q = r * r - x * x - z * z; ey = c[1] - math.sqrt(q) if q > 0 else 1; vis.append(h is None or h.y > ey)
        k = np.flatnonzero(vis)
        if len(k) < 3: continue
        for z, L, d in ((zs[k[-1]], up, .0004), (zs[k[0]], lo, -.0004)): h = T.ray_cast(Vector((c[0] + s * x, -.3, c[2] + z + d)), Vector((0, 1, 0)))[0]; L.append(np.array(h) if h else V(c[0] + s * x, c[1] - r, c[2] + z))
    return np.array(up), np.array(lo)
def lashes(T, s, rnd):
    up, lo = lid_edge(T, s); U = spline(up, 60); L = spline(lo, 60); paths, wid = [], []
    wing = U[-1] + V(s * .0060, .0034, .0044); line = np.vstack([U[4:], wing]); W = np.r_[np.linspace(.0006, .0018, 40), np.linspace(.0018, .0026, 14), np.linspace(.0024, .00005, len(line) - 54)]
    liner = strips([line + V(0, -.0006, 0) + V(0, 0, .8) * W[:, None]], 1., prof=W, n=len(line))
    for q in liner[0]: h = T.ray_cast(Vector((q[0], -.3, q[2])), Vector((0, 1, 0)))[0]; q[1] = min(q[1], h.y - .0005) if h else q[1]      # paint on the lid, not under it
    for k in range(46):
        t = mix(.25, 1, (k + rnd.rand() * .7) / 46); i = min(int(t * 59), 59); b = U[i] + V(0, -.0005, .0012); ln = mix(.0018, .0062, ss(.15, .95, t)) * (1 - .25 * ss(.9, 1, t)) * rnd.uniform(.85, 1.1); d = unit(V(s * mix(-.25, 1.25, t), -1, .45) + rnd.normal(size=3) * .06)
        paths.append([b, b + d * ln * .5 + V(0, 0, .0004), b + d * ln * .85 + V(0, 0, ln * .30), b + d * ln * .98 + V(0, 0, ln * .55)]); wid.append(.00028)
    for k in range(12):
        t = mix(.50, 1, (k + rnd.rand() * .7) / 12); i = min(int(t * 59), 59); b = L[i] + V(0, -.0005, 0); ln = .0022 * rnd.uniform(.7, 1.1); d = unit(V(s * mix(-.2, .8, t), -.8, -.7)); paths.append([b, b + d * ln * .5, b + d * ln]); wid.append(.00012)
    return liner, strips(paths, wid)
def brow_line(u, lift):
    """Middle line and half thickness of a brow, u from 0 (nose) to 1 (temple)."""
    return 1.5490 + lift * mix(.1, 1, u) + curve([(0, 0), (.35, .0062), (.74, .0125), (1, .0105)], u), curve([(0, .0016), (.12, .0036), (.40, .0043), (.72, .0030), (1, .0002)], u)
LIFTS = {1: .0032, -1: 0.}                                          # her left brow is a little higher: the smirk
def brow_mask(q):
    """Soft painted base of the brows, on the finished face (face-warped base space)."""
    m = np.zeros(len(q))
    for s in (1, -1): u = (q[:, 0] * s - .0140) / .0450; z, h = brow_line(u.clip(0, 1), LIFTS[s]); m = np.maximum(m, ss(1.35, .55, np.abs(q[:, 2] - z) / h) * ss(-.02, .10, u) * ss(1.03, .92, u) * (q[:, 1] < -.05))
    return m
def brow(T, s, rnd, n=300):
    paths = []
    for k in range(n):
        u = rnd.rand() ** .92; x = mix(.0140, .0580, u); zc, h = brow_line(u, LIFTS[s]); e = rnd.uniform(-1, 1); z = zc + e * h * .7
        ln = mix(.0045, .0075, rnd.rand()) * mix(.75, 1, u); a = curve([(0, .80), (.2, .48), (.6, .34), (.8, .10), (1, -.25)], u) + rnd.normal() * .06 - .20 * e; P = []
        for t in np.linspace(0, 1, 4): h_ = T.ray_cast(Vector((s * (x + math.cos(a) * ln * t), -.3, z + math.sin(a) * ln * t)), Vector((0, 1, 0))); P.append(np.array(h_[0]) + np.array(h_[1]) * (.0003 + .0006 * math.sin(math.pi * t)) if h_[0] else None)
        if all(q is not None for q in P): paths.append(P)
    return strips(paths, .00017)
def eyeball(s, rings=26, seg=32, reach=1.9):
    c, r = eye_at(s); th = np.linspace(0, 1, rings) ** 1.2 * reach; th[0] = 1e-3; ph = np.linspace(0, 2 * np.pi, seg + 1); t, a = np.meshgrid(th, ph, indexing='ij'); d = np.stack([np.sin(t) * np.cos(a), -np.cos(t), np.sin(t) * np.sin(a)], -1); v, f, _ = grid(d * r + c); f = f[:, ::-1]
    q = t / reach * .5; return v, f, np.stack([.5 + q * np.cos(a), .5 + q * np.sin(a)], -1).reshape(-1, 2), t.ravel(), a.ravel()   # flat disc map, iris in the middle
IRIS = .54
def eye_paint(t, a):
    k = t / IRIS; N = len(t); c = np.tile(hexc('#f5ede8'), (N, 1)); c = mix(c, hexc('#d9a89c'), (.55 * ss(.75, 1.45, t))[:, None]); vein = np.abs(noise(np.c_[np.cos(a) * 7, np.sin(a) * 7, t * 2.2], 3)); c = mix(c, hexc('#c9786e'), (.35 * ss(.05, 0, vein) * ss(.85, 1.3, t))[:, None])
    fib = .5 + .5 * noise(np.c_[np.cos(a) * 20, np.sin(a) * 20, k * 1.3], 1); fib2 = .5 + .5 * noise(np.c_[np.cos(a) * 9, np.sin(a) * 9, k * 2.6], 2); i = mix(hexc('#552a13'), hexc('#a4612a'), (.65 * fib + .35 * fib2)[:, None]); i = mix(i, hexc('#d08a3c'), (.75 * ga(k - .52, .13) * fib)[:, None]); i = mix(i, hexc('#c27a35'), (.45 * ss(.1, 1, -np.sin(a)) * ss(.45, .7, k) * ss(1, .8, k))[:, None])
    i = mix(i, hexc('#170b08'), ss(.76, 1.0, k)[:, None]); i = mix(hexc('#080506'), i, ss(.36, .43, k)[:, None]); return np.clip(mix(i, c, ss(.97, 1.09, k)[:, None]), 0, 1)

"""All zombies. blender -b -P zombies.py -- walker runner brute spitter boss [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from human import *
BASE = {'skin': ('#7fa06a', MATTE), 'eye': ('#c6ff5a', GLOW), 'pup': ('#1d2415', MATTE), 'mouth': ('#3a1a2c', MATTE), 'tooth': ('#e6dfb4', MATTE), 'hair': ('#2c2536', MATTE), 'dark': ('#24202f', MATTE), 'shoe': ('#1f1b28', GLOSS)}
tau = 2 * math.pi

def skin_p(z, p, n, c):
    if z != 'skin': return None
    k = np.sin(p[:, 0] * 41 + 3 * np.sin(p[:, 2] * 19)) * np.sin(p[:, 2] * 33 + p[:, 1] * 27)
    c = mix(c, hexc('#5c7b56'), (.45 * sstep(.25, .8, k))[:, None]); return mix(c, hexc('#8a7a80'), (.35 * sstep(.35, .9, -k))[:, None])

def zhead(add, base, H, W=1.0, jaw=0.0, cols=(0, 13, 27, 44, 66, 98, 138, 180), us=(0, .07, .17, .27, .34, .42, .50, .56, .64, .76, .88, .97), eyes=(.085, .066), smile=1, lowteeth=2, ball_n=7, brow=.04, nose=.10):
    """base = chin point. Units inside are fractions of the head height H."""
    k = [(0, .11, .30, .05), (.06, .20, .37, .15), (.17, .27, .37, .26), (.32, .30, .35, .36), (.46, .33, .355, .40), (.60, .345, .37, .42), (.74, .33, .35, .42), (.88, .24, .26, .32), (.97, .11, .12, .15), (1, .04, .04, .05)]
    th = np.radians(np.r_[cols, 360 - np.array(cols[1:-1])[::-1]]); b = V(*base); HW = rigid('Head'); P = []
    def srf(t, u):
        a, bf, bb = interp(k, u)[0]; a *= 1 + jaw * float(gauss(u - .16, .12)); bf *= 1 + jaw * .5 * float(gauss(u - .12, .1)); x, y = spt(t, a * W, bf, bb, 0, 2.15); f = float(sstep(.05, -.12, y)); ax = abs(x) / W
        d = nose * gauss(x, .055) * gauss(u - .43, .055) - .06 * gauss(ax - .15, .07) * gauss(u - .54, .055) + brow * gauss(ax - .13, .12) * gauss(u - .645, .035) + .03 * gauss(ax - .22, .06) * gauss(u - .40, .05) - .03 * gauss(ax - .22, .05) * gauss(u - .27, .05)
        return x, y - float(d) * f, u
    P = np.array([[srf(t, u) for t in th] for u in us])
    def paint(z, p, n, c):
        c = skin_p(z, p, n, c); q = (p - b) / H; e = np.exp(-(((np.abs(q[:, 0]) / W - .15) / .10) ** 2 + ((q[:, 2] - .54) / .075) ** 2)) * (q[:, 1] < -.1)
        return mix(mix(c, hexc('#3f3550'), (.85 * e)[:, None]), hexc('#a4bd80'), (.45 * gauss(q[:, 0], .05) * gauss(q[:, 2] - .43, .05))[:, None])
    h = grid(P * H, 'skin').move(b); h.ao = .5; add(h, HW).paint(paint); FB = bvh(h); at = lambda x, u: V(b[0] + x * H * W, float(FB.ray_cast(Vector((b[0] + x * H * W, b[1] - H, b[2] + u * H)), Vector((0, 1, 0)))[0].y), b[2] + u * H)
    for s, r in zip((1, -1), eyes):  # one eye bigger than the other
        c = at(.15 * s, .54); e = ball(c + V(0, .012 * H, 0), (r * H, r * .62 * H, r * H), 'eye', ball_n, 4); add(e, HW)
        q = c + V(-.012 * s * H, .012 * H - r * .70 * H, -.008 * H * s); w = r * .30 * H; add(Part([q + V(-w, 0, -w), q + V(w, 0, -w), q + V(w, 0, w), q + V(-w, 0, w)], [(0, 1, 2, 3)], 'pup', False), HW)
    mz = lambda x: b[2] + H * (.215 + .035 * smile * (abs(x - b[0]) / (.2 * H)) ** 2 + .02 * (x - b[0]) / (.2 * H)); mw = .20 * H * W
    add(decal(FB, b[0] - mw, b[0] + mw, lambda x: mz(x) + .042 * H * (1 - (abs(x - b[0]) / mw) ** 3), lambda x: mz(x) - .062 * H * (1 - (abs(x - b[0]) / mw) ** 2), 7, 2, 'mouth', .006 * H, start=b[1] - H), HW)
    for x, w, up in [(-.10, .028, 1), (.02, .034, 1), (.11, .026, 1), (-.045, .030, 0), (.07, .026, 0)][:3 + lowteeth]:
        x0, x1 = b[0] + (x - w) * H * W, b[0] + (x + w) * H * W; t = (lambda z: z + .040 * H, lambda z: z - .008 * H) if up else (lambda z: z - .012 * H, lambda z: z - .056 * H)
        add(decal(FB, x0, x1, lambda q: t[0](mz(q)), lambda q: t[1](mz(q)), 2, 2, 'tooth', .014 * H, start=b[1] - H), HW)
    for s in (1, -1):  # ears
        c = b + V(s * .335 * H * W, .03 * H, .47 * H); add(Part([c + V(0, -.05 * H, -.07 * H), c + V(0, -.05 * H, .06 * H), c + V(0, .05 * H, .07 * H), c + V(0, .05 * H, -.05 * H), c + V(s * .11 * H, .05 * H, .10 * H), c + V(s * .07 * H, .05 * H, -.03 * H)],
            [(0, 1, 4, 5), (1, 2, 4), (2, 3, 5, 4), (3, 0, 5), (0, 3, 2, 1)], 'skin'), HW)
    return FB, at

def limb(pts, n, zone, side, cap=(0, 0)):
    """Low-poly loft whose rings sit exactly on the given rows."""
    k = np.array(pts, float); L = np.r_[0, np.cumsum(np.linalg.norm(np.diff(k[:, :3], axis=0), axis=1))]; return tube(pts, n, L / L[-1], zone, side=side, round_=cap)
def zarm(add, J, S, R, zone, n=7, tt=(-.05, .15, .5, .85, 1.0, 1.18, 1.55, 1.95)):
    """R: radius at each tt; tt 0..1 upper arm, 1..2 forearm."""
    s, e, w = (V(*J[b + S][0]) for b in ('UpperArm_', 'LowerArm_', 'Hand_')); P = lambda t: s + (e - s) * t if t < 1 else e + (w - e) * (t - 1)
    r = np.interp(tt, np.linspace(0, 2, len(R)), R); p = limb([(*P(t), a, a) for t, a in zip(tt, r)], n, zone, (0, 1, 0), (.5, 0)); L = np.linalg.norm(e - s); return add(p, arm_w(J, S, R[0] * .2, .22 * R[len(R) // 2] + .03, .02, R[0] * .95)).paint(skin_p)
def zhand(add, J, S, k=1.1, fat=1.0, pose='relax', n=6, fn=4, zone='skin', curl=.7, splay=1.35):
    w = rigid('Hand_' + S); P = limb([(-.02, 0, 0, .027 * fat, .021 * fat), (.03, .003, .002, .038, .021 * fat), (.082, .001, 0, .041, .014 * fat)], n, zone, (0, 1, 0)); add(to_hand(J, S, P, k), w).paint(skin_p)
    for f in list(FINGERS) + ['thumb']:
        q, r = thumb_path(pose) if f == 'thumb' else finger_path(f, pose, curl); q = [q[i] for i in ((0, 1, 3) if len(q) == 4 else (0, 2, 4) if len(q) == 5 else (0, 3, 6))]
        if pose != 'grip': q = [(a, b * (1 + (splay - 1) * i / 2), c) for i, (a, b, c) in enumerate(q)]
        add(to_hand(J, S, limb([(*a, r * fat * x, r * fat * x) for a, x in zip(q, (1.2, 1.12, .70))], fn, zone, (0, 0, 1) if f == 'thumb' else (0, 1, 0)), k), w)
def zshoe(add, J, S, sc, zone='shoe', n=7, big=1.0):
    a = V(*J['Foot_' + S][0]); g = 1 if S == 'L' else -1
    st = [(.055, .0, .07, .030), (.035, 0, .115, .040), (-.03, 0, .105, .043), (-.10, 0, .070, .050), (-.155, 0, .055, .046), (-.185, .008, .035, .026)]; R = []
    for y, b, t, w in st: R.append([(a[0] + (w * big * math.sin(q) * (1 - .25 * max(0, math.cos(q))) + g * .012 * (y < -.08)) * sc, a[1] + (y - .01) * sc, ((b + t) / 2 + (t - b) / 2 * math.copysign(abs(math.cos(q)) ** .6, math.cos(q))) * sc) for q in np.linspace(0, tau, n, endpoint=False)])
    p = grid(np.array(R), zone); p.v[:, 2] = np.maximum(p.v[:, 2], 0); add(p, rigid('Foot_' + S)).paint(skin_p)
def zlegs(add, J, pel, r, crotch, zone, K=5, m=2, prow=4, rows=(.2, .55, .82, .95, 1.08, 1.4, 1.95), **kw):
    """r = (thigh, knee, calf, hem) radii."""
    h, k, a = (V(*J[b][0]) for b in ('UpperLeg_L', 'LowerLeg_L', 'Foot_L')); P = lambda t: h + (k - h) * t if t < 1 else k + (a - k) * (t - 1); zt = crotch
    key = [(0, r[0] * 1.05), (.35, r[0]), (1, r[1]), (1.3, r[2]), (2, r[3])]; leg = []; lz = []
    for t in rows:
        p = P(t); q = interp(key, t)[0, 0]
        if p[2] < zt - .02: leg.append((p[2], p[0], p[1], q, q * 1.02, q * 1.08)); lz.append(p[2])
    leg.insert(0, (zt, h[0], h[1], r[0] * 1.05, r[0] * 1.06, r[0] * 1.15)); sc = r[0] / .08; return add(pants(pel, leg, crotch, K, m, prow, lz, zone, **kw), leg_w(J, .07 * sc, .05 * sc, .03 * sc))
# warp > 0 packs the columns towards the front
def ztorso(add, J, T, zs, n, zone, jag=0.0, seed=1, w=None, off=None, warp=0.0):
    th = np.linspace(0, tau, n, endpoint=False); th = th - warp * np.sin(th); rnd = np.random.RandomState(seed); jg = rnd.uniform(-1, 1, n) * jag; H = J['Neck'][0][2] / 1.46
    P = [[T(t, z + (jg[i] if j == 0 else 0), off(t, z) if off else 0) for i, t in enumerate(th)] for j, z in enumerate(zs)]; return add(grid(np.array(P), zone), w or body_w(J, .06 * H, .03 * H)).paint(skin_p)
def ribbon(add, path, side, w, zone, wt, tk): # flat closed strip along a path; w per point
    P = np.array([[V(*p) - V(*side) * a, V(*p) + V(*side) * a] for p, a in zip(path, w)]); return add(thicken(grid(P, zone, wrap=False, caps=(False, False), closed=False), tk), wt)
def on(T, t, z, off): return V(*T(t, z, off))

# ---------------------------------------------------------------- motion shared by every zombie
STEP = [(0, -.24, .0, -10), (.30, .02, 0, 0), (.55, .25, .03, 24), (.72, .10, .11, 32), (.88, -.18, .08, 2), (1, -.24, 0, -10)]
def foot(t, sc, st=1, lift=1, x=0, yaw=0, tab=STEP): y, z, p = interp(tab, t, True)[0]; return (x, y * sc * st, z * sc * lift, p, yaw)
def die(first, J, back, lie, arms, mid={}):
    """Buckle, then drop on the back (back=1) or on the face (back=-1). lie = height of the hips when flat."""
    h = J['Hips'][0][2]; L = h - J['Foot_L'][0][2]; a = J['Foot_L'][0][2]; s = back
    base = dict(Neck=(0, 0, 0), Head=(0, 0, 0)); end = {**dict(hips=(0, s * L * .30, lie - h), Hips=(-86 * s, 0, 6), Spine=(0, 4, 0), Chest=(-3 * s, -5, 0), Neck=(6 * s, 0, 14), Head=(4 * s, 8, 26), foot_L=(.06, -s * L * .55, lie * .75 - a, -70 if s > 0 else 95, 14), foot_R=(-.05, -s * L * .62, lie * .75 - a, -74 if s > 0 else 95, -10)), **arms}
    up = {**end, 'hips': (0, s * L * .30, lie - h + .05 * L)}
    return keyed([(0, {**base, **first}), (.18, dict(Head=(-18, 10, 0), Chest=(-12, 0, 8), hips=(0, .04, -.06 * L))), (.42, dict(hips=(0, s * .16 * L, -.46 * L), Hips=(-28 * s, 0, 4), Spine=(8, 0, 0), Head=(18, -8, 0), foot_L=(.03, -.10 * L, 0, 0, 14), foot_R=(-.03, .04 * L, 0, 10, -10), **mid)), (.70, end), (.80, up), (.90, end), (1, end)])
def flat(P): return {k: tuple(np.ravel(v)) for k, v in P.items()}
def common(rig): return rig.clips

# ================================================================ walker: office worker
def walker():
    PAL = {**BASE, 'coat': ('#5d4f7c', MATTE), 'coat2': ('#463b61', MATTE), 'shirt': ('#d9cfb6', MATTE), 'pants': ('#3b3550', MATTE), 'tie': ('#f0603c', MATTE), 'case': ('#7a4a34', MATTE), 'gold': ('#e2b04a', GLOSS)}
    J = joints((.095, 0, .89), (.106, -.022, .49), (.112, .02, .095), (.12, -.15, .03), (.182, .012, 1.365), (.342, .035, 1.175), (.490, -.005, 1.01), (0, 0, .93), (0, 0, 1.04), (0, 0, 1.19), (0, .012, 1.45), (0, -.012, 1.515), (0, 0, 1.75), extra={'Tie': ((0, -.155, 1.33), (0, -.17, .98), 'Chest')})
    rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p
    T = Torso([(.80, .205, .150, .160, 0, 2.3), (.90, .190, .140, .148, 0, 2.3), (1.05, .165, .128, .118, 0, 2.3), (1.20, .180, .140, .125, 0, 2.4), (1.32, .200, .130, .130, .005, 2.5), (1.40, .186, .098, .110, .012, 2.4), (1.445, .108, .068, .078, .014, 2.1), (1.47, .062, .060, .062, .010, 2), (1.54, .058, .056, .060, 0, 2)])
    ztorso(add, J, T, [.80, .92, 1.05, 1.18, 1.30, 1.395, 1.44, 1.475, 1.54], 12, lambda j, i: 'skin' if j >= 6 else 'shirt' if i in (0, 11) and j >= 1 else 'coat', .035, 3, warp=.35)
    zlegs(add, J, [(1.0, .150, .115, .110, 0, 2.2), (.84, .172, .110, .125, 0, 2.2)], (.080, .060, .064, .060), .84, 'pants', deform=lambda p, t, cx, cy: p + V(0, 0, .02 * math.sin(t * 3 + p[0] * 50) if p[2] < .15 else 0))
    zarm(add, J, 'L', (.062, .058, .050, .044, .034), lambda j, i: 'coat' if j < 5 else 'skin'); zarm(add, J, 'R', (.062, .058, .052, .052, .052), 'coat')
    for S_ in 'LR': zshoe(add, J, S_, 1.0, 'shoe' if S_ == 'R' else 'skin')
    zhand(add, J, 'L', 1.18); zhand(add, J, 'R', 1.1, pose='grip')
    # lapels, collar, loose tie, briefcase
    BW = body_w(J, .06, .03)
    for s in (1, -1):
        t = lambda d: math.radians(d) if s == 1 else tau - math.radians(d)
        ribbon(add, [on(T, t(13), 1.02, .010), on(T, t(24), 1.22, .018), on(T, t(34), 1.34, .018), on(T, t(48), 1.405, .012)], norm((.8 * s, 0, .5)), (.006, .034, .040, .024), 'coat2', BW, .012)
        ribbon(add, [on(T, t(3), 1.335, .012), on(T, t(34), 1.405, .012), on(T, t(85), 1.452, .012)], (0, -.5, 1), (.012, .014, .014), 'tie', BW, .010)
    TW = chain('Chest', [(J['Tie'][0], (0, -.2, -1), .05, 'Tie')]); add(ball((.012, -.142, 1.335), (.026, .020, .024), 'tie', 6, 4), rigid('Chest'))
    ribbon(add, [(.012, -.150, 1.32), (.016, -.172, 1.22), (.030, -.182, 1.10), (.026, -.186, 1.02), (.020, -.186, .965)], (1, 0, 0), (.018, .030, .042, .046, .006), 'tie', TW, .010)
    d, t_, p_ = hand_axes(J, 'R'); c = V(*J['Hand_R'][0]) + d * .085 + p_ * .034; down = norm(d * .75 + V(0, 0, -.5)); R = np.c_[V(0, 1, 0), norm(np.cross(down, V(0, 1, 0))), -down]
    add(box(c + down * .19, (.40, .10, .27), 'case', R, bevel=.02), rigid('Hand_R')); add(box(c, (.12, .022, .022), 'dark', R), rigid('Hand_R')); add(box(c + down * .10, (.05, .115, .035), 'gold', R), rigid('Hand_R'))
    FB, at = zhead(add, (0, -.030, 1.50), .262, .95); HW = rigid('Head')
    # hair: a horseshoe round the bald top and three comb-over strands
    a = np.radians(np.linspace(78, 282, 8)); hz = grid(np.array([[(math.sin(q) * r * .262, -.030 - math.cos(q) * r * 1.18 * .262, 1.50 + u * .262) for q in a] for u, r in ((.36, .345), (.58, .385), (.80, .33))]), 'hair', wrap=False, caps=(False, False), closed=False); add(thicken(hz, .02, keep=lambda k: False), HW)
    for k, y in enumerate((-.085, -.045, .0)): ribbon(add, [(.080, y + .02, 1.700), (.03, y, 1.760), (-.055, y - .006, 1.752), (-.118, y - .02, 1.690 - .02 * k)], (0, 1, 0), (.010, .014, .013, .004), 'hair', HW, .009)
    body = build('Body', parts, PAL, rig, ao=.45, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.035 * S(t + .02), -.02, -.055 + .018 * C(2 * t - .1)), Hips=(6, 5 * S(t), -8 * y), Spine=(12, -4 * S(t), 4 * y), Chest=(18, -5 * S(t), 8 * y), Neck=(-6, 4 * S(t), 0), Head=(-10 + 4 * C(2 * t), 12 + 5 * S(t - .1), 6), foot_L=foot(t, 1, 1, .9, .01, 8), foot_R=foot(t + .5, 1, .8, .35, -.01, -24),
            hand_L=(.13 + .03 * S(t), -.50 + .02 * C(2 * t), 1.44 + .035 * S(t - .1)), pole_L=(.9, .4, -.7), Hand_L=(-25 + 8 * S(2 * t), 0, 0), hand_R=(-.37, -.02 - .07 * y, .945), pole_R=(-.5, 1, 0), Hand_R=(0, -14, 0), Tie=(-26 + 9 * C(2 * t - .2), 10 * S(t - .1), 0))
    M = flat(move(0)); rig.clip('Move', 1.2, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(Spine=(2, 0, -10), Chest=(-4, 0, -14), Head=(-18, -6, 8), hips=(0, .05, -.06), hand_L=(.26, -.22, 1.72), hand_R=(-.34, .10, 1.20), Tie=(-10, 0, 0))), (.50, dict(Hips=(14, 0, 4), Spine=(22, 0, 12), Chest=(26, 0, 16), Head=(-26, 8, -6), hips=(0, -.14, -.12), foot_L=(.02, -.32, 0, 0, 8), hand_L=(.02, -.53, 1.18), hand_R=(-.28, -.42, 1.16), Tie=(-50, 0, 0))), (.66, dict(hand_L=(-.02, -.48, 1.08))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .15, dict(hand_L=(.52, -.02, 1.62), pole_L=(1, .1, -.5), hand_R=(-.50, -.16, 1.20), pole_R=(-1, .1, .4), Tie=(20, 30, 0)), dict(hand_R=(-.46, -.16, 1.24))), False); return rig, [body], 1.77, (0, 0, 1.62)
S = lambda t: math.sin(tau * t); C = lambda t: math.cos(tau * t)

# ================================================================ runner: tracksuit sprinter
def runner():
    PAL = {**BASE, 'suit': ('#2b3a6e', MATTE), 'stripe': ('#4fe0ea', MATTE), 'zip': ('#dfe6ee', MATTE), 'snk': ('#e8e4ee', MATTE), 'band': ('#4fe0ea', MATTE), 'hair': ('#a8367a', MATTE)}
    J = joints((.080, 0, .87), (.090, -.02, .475), (.095, .02, .09), (.10, -.14, .03), (.152, .010, 1.298), (.296, .035, 1.105), (.440, -.005, .930), (0, 0, .90), (0, 0, 1.00), (0, 0, 1.13), (0, .010, 1.375), (0, -.012, 1.435), (0, 0, 1.65))
    rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p
    T = Torso([(.86, .148, .108, .112, 0, 2.2), (.92, .152, .112, .114, 0, 2.2), (1.02, .124, .096, .090, 0, 2.2), (1.13, .138, .108, .098, 0, 2.3), (1.24, .160, .108, .108, .004, 2.4), (1.32, .156, .084, .096, .010, 2.4), (1.365, .078, .062, .068, .012, 2.1), (1.40, .066, .064, .066, .006, 2), (1.415, .046, .044, .046, .004, 2), (1.46, .044, .042, .046, 0, 2)])
    ztorso(add, J, T, [.86, .89, 1.02, 1.13, 1.24, 1.32, 1.365, 1.405, 1.417, 1.46], 13, lambda j, i: 'skin' if j >= 8 else 'stripe' if j in (0, 7) else 'suit', .008, 3)
    ribbon(add, [on(T, 0, z, .003) for z in (.93, 1.10, 1.25, 1.37)], (1, 0, 0), (.008, .008, .009, .010), 'zip', body_w(J, .06, .03), .008)
    zlegs(add, J, [(.94, .130, .098, .100, 0, 2.2), (.82, .146, .092, .106, 0, 2.2)], (.068, .048, .050, .038), .82, 'suit')
    q = parts[-1]; z = q.z; N, n, pr = 10, 8, 3 * 10; nl = (len(z) - pr - N) // 2   # stripe = the outermost column of faces
    for i in range(pr): z[i] = 'stripe' if i % N in (2, 7) else 'suit'
    for g in range(2):
        for i in range(nl - n): z[pr + N + g * nl + i] = 'stripe' if i % n == 2 else 'suit'
    for S_ in 'LR':
        zarm(add, J, S_, (.049, .044, .037, .036, .030), lambda j, i: 'stripe' if i == 5 and j < 8 else 'suit', n=8); zshoe(add, J, S_, .98, 'snk', big=1.1); zhand(add, J, S_, 1.12, .9, curl=1.0)
    FB, at = zhead(add, (0, -.032, 1.42), .235, .92, jaw=-.10, eyes=(.080, .080), smile=-1.2); HW = rigid('Head')
    b = V(0, -.032, 1.42); H = .235; th = np.linspace(0, tau, 12, endpoint=False)
    add(grid(np.array([[(math.sin(q) * a * H, b[1] - math.cos(q) * (f if math.cos(q) > 0 else g) * H, b[2] + u * H) for q in th] for u, a, f, g in ((.70, .33, .37, .43), (.705, .345, .39, .45), (.815, .315, .345, .415), (.82, .29, .32, .39))]), 'band'), HW)
    for y, z, l, tl in ((-.085, .90, .085, -.35), (-.045, .99, .125, -.05), (.0, 1.01, .135, .35), (.045, .95, .125, .75), (.078, .82, .10, 1.2), (.090, .64, .075, 1.6)):  # mohawk
        c = b + V(0, y + .032, z * H - .02); d = V(0, math.sin(tl), math.cos(tl)); add(limb([(*c, .017, .030), (*(c + d * l * .55), .012, .020), (*(c + d * l + V(0, .02, 0)), .002, .003)], 5, 'hair', (1, 0, 0)), HW)
    body = build('Body', parts, PAL, rig, ao=.45, seed=2); RT = [(0, -.30, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 45), (.45, .46, .27, 85), (.62, .14, .36, 72), (.80, -.32, .28, 18), (.92, -.42, .10, -6), (1, -.30, .02, -4)]
    def move(t):
        y = C(t); return dict(hips=V(0, -.06, -.09 - .035 * C(2 * t - .24)), Hips=(26, 3 * S(t), -10 * y), Spine=(12, 0, 6 * y), Chest=(10, 4 * S(t), 12 * y), Neck=(-18, 0, -4 * y), Head=(-24, 7 * S(2 * t), -5 * y), foot_L=foot(t, .98, tab=RT, x=-.03), foot_R=foot(t + .5, .98, tab=RT, x=.03),
            hand_L=(.33, .33 + .04 * y, 1.07 + .05 * S(2 * t)), pole_L=(.5, .3, -1), Hand_L=(20, 0, 0), hand_R=(-.33, .33 - .04 * y, 1.07 - .05 * S(2 * t)), pole_R=(-.5, .3, -1), Hand_R=(20, 0, 0))
    M = flat(move(0)); rig.clip('Move', .5, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.26, dict(hips=(0, .02, -.16), Hips=(10, 0, 0), Spine=(4, 0, 0), Chest=(-6, 0, 0), Neck=(-8, 0, 0), Head=(-10, 0, 0), foot_L=(0, -.16, 0, 0, 6), foot_R=(0, .22, .03, 25, -8), hand_L=(.36, -.05, 1.52), pole_L=(1, .4, -.3), hand_R=(-.36, -.05, 1.52), pole_R=(-1, .4, -.3), Hand_L=(-20, 0, 0), Hand_R=(-20, 0, 0))),
        (.50, dict(hips=(0, -.20, -.14), Hips=(30, 0, 0), Spine=(18, 0, 0), Chest=(16, 0, 0), Neck=(-22, 0, 0), Head=(-28, 0, 0), foot_L=(0, -.34, 0, 0, 6), foot_R=(0, .36, .06, 45, -8), hand_L=(.05, -.45, 1.16), hand_R=(-.05, -.45, 1.10))), (.64, dict(hand_L=(.02, -.42, 1.06), hand_R=(-.02, -.42, 1.02))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, -1, .12, dict(hand_L=(.34, -.10, 1.62), pole_L=(1, .2, 0), hand_R=(-.44, -.04, 1.34), pole_R=(-1, .2, .5))), False); return rig, [body], 1.67, (0, 0, 1.53)

# ================================================================ brute: road worker
def brute():
    PAL = {**BASE, 'vest': ('#ff7a1f', MATTE), 'band': ('#f2ff7a', MATTE), 'shirt': ('#39405f', MATTE), 'pants': ('#3a3450', MATTE), 'hat': ('#ffb21f', GLOSS), 'glove': ('#6a4a3a', MATTE)}
    J = joints((.175, 0, .98), (.205, -.04, .54), (.215, .03, .13), (.23, -.22, .04), (.42, .02, 1.88), (.68, .06, 1.50), (.80, -.05, 1.10), (0, 0, 1.06), (0, 0, 1.24), (0, 0, 1.50), (0, -.06, 2.06), (0, -.12, 2.13), (0, -.10, 2.45), hand=.25)
    rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p
    T = Torso([(.92, .30, .24, .24, 0, 2.3), (1.08, .31, .27, .24, 0, 2.3), (1.28, .33, .30, .24, 0, 2.3), (1.55, .43, .32, .30, .01, 2.4), (1.80, .50, .29, .34, .03, 2.5), (1.97, .46, .22, .32, .04, 2.4), (2.06, .27, .17, .22, .02, 2.1), (2.13, .15, .14, .15, -.04, 2), (2.20, .12, .11, .12, -.08, 2)])
    zn = lambda j, i: 'skin' if j >= 11 else 'pants' if j == 0 else 'shirt' if (i in (0, 15) or j >= 9) else 'band' if j in (3, 7) or (i in (3, 12) and j > 3) else 'vest'
    ztorso(add, J, T, [.93, 1.04, 1.16, 1.30, 1.39, 1.52, 1.64, 1.74, 1.83, 1.95, 2.05, 2.13, 2.20], 16, zn, .0, 4, warp=.45)
    zlegs(add, J, [(1.12, .27, .23, .22, 0, 2.2), (.86, .31, .20, .22, 0, 2.2)], (.150, .115, .115, .100), .86, 'pants', K=5, m=2)
    for S_ in 'LR':
        zarm(add, J, S_, (.190, .185, .155, .155, .175, .140, .088), lambda j, i: 'shirt' if j < 4 else 'skin', n=9, tt=(-.12, .05, .30, .55, .80, 1.0, 1.25, 1.6, 1.97)); zshoe(add, J, S_, 1.75, 'shoe', 7, 1.15); zhand(add, J, S_, 2.35, 1.35, n=8, fn=5, curl=1.5, splay=1.1)
    FB, at = zhead(add, (0, -.215, 2.10), .29, 1.1, jaw=.35, eyes=(.075, .060), smile=-1.6, brow=.07); HW = rigid('Head'); b = V(0, -.20, 2.10); H = .29
    th = np.linspace(0, tau, 12, endpoint=False); rg = lambda r, z, f=0: [(math.sin(q) * r * 1.02, b[1] + .01 - math.cos(q) * r * (1.1 + f * max(0, math.cos(q)) ** 2), b[2] + z) for q in th]
    add(grid(np.array([rg(.118, .195), rg(.160, .188, .30), rg(.160, .202, .30), rg(.128, .212), rg(.120, .275), rg(.085, .330), rg(.03, .352)]), 'hat'), HW)
    add(limb([(0, b[1] - .125, b[2] + .235, .022, .012), (0, b[1] - .075, b[2] + .345, .022, .014), (0, b[1] + .01, b[2] + .372, .022, .014), (0, b[1] + .10, b[2] + .34, .022, .014), (0, b[1] + .145, b[2] + .23, .022, .012)], 5, 'hat', (1, 0, 0)), HW)
    body = build('Body', parts, PAL, rig, ao=.45, ao_dist=.35, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.07 * S(t + .02), 0, -.035 - .035 * C(2 * t - .16)), Hips=(3, 6 * S(t), -9 * y), Spine=(4, -5 * S(t), 5 * y), Chest=(6, -7 * S(t), 12 * y), Neck=(-1, 4 * S(t), -4 * y), Head=(-8, 4 * S(t), -6 * y), foot_L=foot(t, 1.25, 1, 1.35, .04, 14), foot_R=foot(t + .5, 1.25, 1, 1.35, -.04, -14),
            hand_L=(.74, -.18 + .26 * y, 1.16), pole_L=(1, .5, 0), Hand_L=(-14, 0, 0), hand_R=(-.74, -.18 - .26 * y, 1.16), pole_R=(-1, .5, 0), Hand_R=(-14, 0, 0))
    M = flat(move(0)); rig.clip('Move', 1.3, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(hips=(0, .08, -.04), Hips=(-6, 0, 0), Spine=(-10, 0, 0), Chest=(-14, 0, 0), Neck=(6, 0, 0), Head=(2, 0, 0), foot_L=(.04, -.18, 0, 0, 12), foot_R=(-.04, .16, 0, 0, -12), hand_L=(.30, -.38, 2.62), pole_L=(1, .2, -.2), hand_R=(-.30, -.38, 2.62), pole_R=(-1, .2, -.2))),
        (.50, dict(hips=(0, -.12, -.24), Hips=(18, 0, 0), Spine=(22, 0, 0), Chest=(22, 0, 0), Neck=(-18, 0, 0), Head=(-20, 0, 0), hand_L=(.22, -.86, 1.42), hand_R=(-.22, -.86, 1.42))), (.68, dict(hips=(0, -.12, -.26))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, -1, .29, dict(hand_L=(.85, -.12, 2.35), pole_L=(1, .2, 0), hand_R=(-.95, -.10, 1.75), pole_R=(-1, .2, .5))), False); return rig, [body], 2.5, (0, -.1, 2.26)

# ================================================================ spitter: chef with a glowing belly
def spitter():
    PAL = {**BASE, 'coat': ('#c9b9a4', MATTE), 'coat2': ('#a08d86', MATTE), 'pants': ('#433a5c', MATTE), 'glow': ('#c6ff5a', GLOW), 'rim': ('#86b04c', MATTE), 'scarf': ('#c2304f', MATTE), 'hat': ('#e9dfcd', MATTE), 'steel': ('#aab0c4', GLOSS), 'btn': ('#c2304f', MATTE)}
    J = joints((.100, .01, .70), (.115, -.02, .40), (.118, .03, .09), (.13, -.14, .03), (.190, .03, 1.165), (.360, .06, 1.00), (.510, .0, .835), (0, .01, .76), (0, .01, .88), (0, .01, 1.02), (0, .015, 1.25), (0, -.01, 1.32), (0, 0, 1.56))
    rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p
    T = Torso([(.60, .225, .200, .170, 0, 2.1), (.72, .270, .290, .180, 0, 2.05), (.86, .295, .345, .185, 0, 2.0), (1.00, .270, .300, .170, .005, 2.05), (1.12, .222, .195, .145, .015, 2.2), (1.20, .195, .125, .118, .022, 2.3), (1.24, .105, .085, .080, .018, 2.1), (1.28, .080, .085, .070, .010, 2), (1.35, .068, .066, .064, 0, 2)])
    def belly(z, p, n, c):
        if z != 'glow': return skin_p(z, p, n, c)
        d = np.hypot(p[:, 0] / .24, (p[:, 2] - .87) / .20); c = mix(c, hexc('#5fae3c'), sstep(.35, 1.15, d)[:, None]); return mix(c, hexc('#f0ffb0'), (.8 * sstep(.55, 0, d))[:, None])
    def zn(j, i): d = min(i, 13 - i); return 'skin' if j >= 8 else 'glow' if d <= 2 and 1 <= j <= 4 else 'rim' if (d <= 2 and j in (0, 5)) else 'coat2' if d == 3 and j < 7 else 'coat'
    ztorso(add, J, T, [.60, .69, .78, .88, .98, 1.07, 1.13, 1.19, 1.245, 1.29, 1.35], 14, zn, .03, 5, warp=.32).paint(belly); spots = [(.10, .92, .03), (-.12, .82, .038), (.03, .76, .026), (-.05, .99, .024)]
    for x, z, r in spots: t = math.asin(x / .27); add(ball(on(T, t, z, -.004), (r, r * .55, r), 'rim', 5, 3), body_w(J, .06, .03))
    zlegs(add, J, [(.80, .180, .150, .140, .01, 2.2), (.62, .190, .120, .135, .01, 2.2)], (.090, .074, .078, .080), .62, 'pants')
    for S_ in 'LR': zarm(add, J, S_, (.062, .060, .054, .056, .058), 'coat', tt=(-.05, .15, .5, .9, 1.15, 1.95)); zshoe(add, J, S_, 1.05, 'shoe', big=1.15)
    zhand(add, J, 'L', 1.15); zhand(add, J, 'R', 1.1, pose='grip')
    add(limb([(*to_hand(J, 'R', tilt(Part([(.078, t, .034)], [], 'x')), 1.1).v[0], r, r) for t, r in ((-.09, .010), (.32, .010))], 5, 'steel', (1, 0, 0)), rigid('Hand_R')); add(to_hand(J, 'R', tilt(ball((.11, .345, .034), (.060, .045, .060), 'steel', 6, 4)), 1.1), rigid('Hand_R'))
    add(ball((0, -.100, 1.225), (.085, .075, .060), 'glow', 7, 4), chain('Chest', [(J['Neck'][0], (0, 0, 1), .05, 'Neck')]))
    a = np.radians(np.linspace(0, 360, 8, endpoint=False)); add(grid(np.array([[(math.sin(q) * r, .012 - math.cos(q) * r * .95, z - .035 * max(0, math.cos(q))) for q in a] for r, z in ((.115, 1.185), (.135, 1.20), (.110, 1.245), (.080, 1.24))]), 'scarf'), rigid('Chest'))
    for s in (1, -1): ribbon(add, [(0, -.135, 1.16), (s * .045, -.165, 1.11), (s * .07, -.19, 1.05)], (1, 0, 0), (.014, .026, .010), 'scarf', rigid('Chest'), .01)
    FB, at = zhead(add, (0, -.045, 1.285), .255, 1.18, jaw=.28, eyes=(.066, .090), smile=.4); HW = rigid('Head'); b = V(0, -.035, 1.285); H = .255
    th = np.linspace(0, tau, 10, endpoint=False); rg = lambda r, z, x=0, y=0, p=0: [(x + math.sin(q) * r * (1 + p * (-1) ** k), b[1] + y - math.cos(q) * r * 1.08 * (1 + p * (-1) ** k), z) for k, q in enumerate(th)]
    add(grid(np.array([rg(.088, 1.475), rg(.106, 1.472), rg(.106, 1.555), rg(.112, 1.565, .004, .005, .05), rg(.150, 1.625, .018, .015, .07), rg(.145, 1.685, .035, .03, .06), rg(.075, 1.715, .045, .04)]), 'hat'), HW)
    body = build('Body', parts, PAL, rig, ao=.45, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.055 * S(t + .02), 0, -.03 + .018 * C(2 * t - .1)), Hips=(-4, 9 * S(t), -10 * y), Spine=(-2, -5 * S(t), 5 * y), Chest=(-4, -6 * S(t), 7 * y), Neck=(8, 0, 0), Head=(2, 8 * S(t - .1), 0), foot_L=foot(t, .62, 1, 1.0, .03, 24), foot_R=foot(t + .5, .62, 1, 1.0, -.03, -24),
            hand_L=(.47, -.02 + .06 * y, .97 + .03 * S(2 * t)), pole_L=(.6, 1, .2), Hand_L=(0, 40, 0), hand_R=(-.44, -.20 - .05 * y, 1.02), pole_R=(-1, .5, -.3), blade_R=(-.35, -.35, .9))
    M = flat(move(0)); rig.clip('Move', 1.1, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.30, dict(hips=(0, .07, -.06), Hips=(-12, 0, 0), Spine=(-14, 0, 0), Chest=(-16, 0, 0), Neck=(-16, 0, 0), Head=(-26, 0, 0), foot_L=(.03, -.08, 0, 0, 20), foot_R=(-.03, .10, 0, 0, -20), hand_L=(.48, .10, 1.12))), (.50, dict(hips=(0, -.10, -.08), Hips=(16, 0, 0), Spine=(16, 0, 0), Chest=(14, 0, 0), Neck=(16, 0, 0), Head=(-6, 0, 0), hand_L=(.46, .20, 1.10), hand_R=(-.46, .14, 1.06))), (.62, dict(Head=(2, 0, 0))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .19, dict(hand_L=(.55, -.02, 1.30), pole_L=(1, .1, -.5), hand_R=(-.54, .02, .98), pole_R=(-1, .1, .4), blade_R=(-.9, -.1, .3))), False); return rig, [body], 1.74, (0, 0, 1.45)

# ================================================================ boss: the Mayor
def boss():
    PAL = {**BASE, 'coat': ('#2a2338', MATTE), 'lapel': ('#6b2746', MATTE), 'waist': ('#7d2440', MATTE), 'shirt': ('#ddd2bb', MATTE), 'pants': ('#4b4266', MATTE), 'pin': ('#5f547f', MATTE), 'sash': ('#e8b23a', MATTE), 'sash2': ('#b8324a', MATTE), 'gold': ('#f0bd4a', GLOSS), 'hat': ('#1f1a2b', GLOSS), 'band': ('#b8324a', MATTE), 'hair': ('#cfc8d6', MATTE), 'iron': ('#3b3f58', GLOSS), 'face': ('#fff0b8', GLOW), 'glass': ('#e8ffd0', GLOSS)}
    J = joints((.27, 0, 1.62), (.31, -.05, .90), (.32, .05, .20), (.35, -.34, .06), (.56, .03, 2.80), (.97, .08, 2.34), (1.28, -.06, 1.82), (0, 0, 1.76), (0, 0, 2.06), (0, 0, 2.40), (0, -.03, 3.02), (0, -.08, 3.12), (0, -.06, 3.75), hand=.40, extra={'Tail': ((0, .42, 1.85), (0, .52, .95), 'Hips')})
    rig = make_rig(J); parts = []; add = lambda p, w=None: (parts.append(p), w and p.weight(w))[0] or p; BW = body_w(J, .14, .07)
    T = Torso([(1.45, .50, .44, .40, 0, 2.2), (1.62, .55, .58, .41, 0, 2.15), (1.90, .60, .70, .41, 0, 2.1), (2.20, .60, .66, .40, 0, 2.15), (2.50, .60, .50, .40, .01, 2.3), (2.75, .59, .37, .39, .03, 2.4), (2.92, .53, .28, .34, .04, 2.3), (3.00, .30, .21, .24, .02, 2.1), (3.08, .20, .19, .20, -.01, 2), (3.25, .18, .17, .18, -.05, 2)])
    n = 28; zs = [1.45, 1.56, 1.68, 1.82, 1.96, 2.10, 2.24, 2.38, 2.50, 2.62, 2.74, 2.84, 2.92, 3.00, 3.07, 3.16, 3.25]
    def zn(j, i): d = min(i, n - 1 - i); return 'skin' if j >= 14 else 'shirt' if j >= 12 or d < (j - 8) * .9 else 'waist' if d < 6 else 'coat'
    ztorso(add, J, T, zs, n, zn, .0, 4, BW)
    cu = np.radians(np.linspace(52, 308, 25)); cz = [1.50, 1.60, 1.75, 1.95, 2.15, 2.35, 2.55, 2.72, 2.86, 2.95]  # tailcoat shell
    fr = lambda q, z: (lambda k: math.pi + (q - math.pi) * k)(interp([(1.5, .80), (1.8, .98), (2.2, 1.04), (2.6, 1.07), (2.95, 1.12)], z)[0, 0])
    add(thicken(grid(np.array([[T(fr(q, z), z - (.05 * math.sin(i * 2.4) if j == 0 else 0), .035 + .02 * float(sstep(2, 1.5, z))) for i, q in enumerate(cu)] for j, z in enumerate(cz)]), 'coat', wrap=False, caps=(False, False), closed=False), .03), BW)
    TW = chain('Hips', [(J['Tail'][0], (0, .1, -1), .15, 'Tail')])
    for s in (1, -1):
        P = [];
        for k, u in enumerate(np.linspace(0, 1, 8)): z = mix(1.72, .72, u); w = mix(.44, .30, u); P.append([(s * mix(.02, .02 + w, v), .385 + .10 * u - .16 * v * v * (1 - .5 * u), z - (.10 * math.sin(v * 9 + s) + .22 * (v - .3)) * (u == 1)) for v in np.linspace(0, 1, 6)])
        add(thicken(grid(np.array(P), 'coat', wrap=False, caps=(False, False), closed=False), .035), TW)
        t = lambda d: math.radians(d) if s == 1 else tau - math.radians(d)
        add(thicken(grid(np.array([[on(T, fr(t(52), z) - s * math.radians(o), z + dz, .06 + .02 * (o > 0)) for o, dz in ((-4, 0), (w * .5, .02), (w, .06))] for z, w in ((1.78, 1), (2.05, 9), (2.30, 15), (2.52, 21), (2.66, 24), (2.70, 9), (2.86, 12), (2.96, 7))]), 'lapel', wrap=False, caps=(False, False), closed=False), .03), BW)
        for S_ in ('L' if s == 1 else 'R',):
            zarm(add, J, S_, (.185, .175, .150, .142, .150, .135, .128), 'coat', n=12, tt=(-.08, .08, .25, .45, .65, .85, 1.0, 1.15, 1.4, 1.7, 1.90)); a, e = V(*J['Hand_' + S_][0]), V(*J['LowerArm_' + S_][0]); d = norm(a - e)
            add(limb([(*(a - d * o), r, r) for o, r in ((.12, .10), (.115, .150), (.02, .158), (.015, .10))], 12, 'shirt', (0, 1, 0)), rigid('Hand_' + S_)); zshoe(add, J, S_, 2.65, 'shoe', 10, 1.05); zhand(add, J, S_, 2.95, 1.2, 'grip' if S_ == 'R' else 'relax', 10, 6, curl=.9)
    zlegs(add, J, [(1.80, .50, .42, .38, 0, 2.2), (1.42, .49, .32, .36, 0, 2.2)], (.215, .155, .165, .150), 1.42, 'pants', K=9, m=4, prow=5, rows=(.18, .3, .45, .6, .75, .88, .96, 1.05, 1.18, 1.35, 1.55, 1.75, 1.88, 1.97))
    # sash, chain of office, waistcoat buttons
    sa = np.linspace(-62, 118, 15); lat = lambda q: interp([(-62, 2.84), (0, 2.20), (60, 1.78), (118, 1.70)], q)[0, 0]
    for w0, w1, zz, o in ((-.115, .115, 'sash', .050), (-.045, .045, 'sash2', .060)):
        add(thicken(grid(np.array([[on(T, math.radians(q), lat(q) + mix(w0, w1, v), o + (.02 if abs(q) > 48 else 0)) for v in (0, .5, 1)] for q in sa]), zz, wrap=False, caps=(False, False), closed=False), .02), BW)
    for q in np.linspace(-66, 66, 15): z = 2.36 + .56 * (abs(q) / 66) ** 1.5; p = on(T, math.radians(q), z, .095); add(ball(p, (.050, .026, .050), 'gold', 6, 4), BW)
    p = on(T, 0, 2.24, .10); add(tube([(*p, .15, .15), (*(p + V(0, -.05, 0)), .15, .15)], 16, 2, 'gold', side=(1, 0, 0), round_=(0, .15)), BW); add(tube([(*(p + V(0, -.05, 0)), .105, .105), (*(p + V(0, -.075, 0)), .10, .10)], 14, 2, 'face', side=(1, 0, 0), round_=(0, 0)), BW)
    for a, l in ((0, .085), (125, .060)): d = V(math.sin(math.radians(a)), 0, math.cos(math.radians(a))); c = p + V(0, -.082, 0); add(box(c + d * l * .5, (.014, .008, l), 'hat', np.c_[np.cross(d, V(0, 1, 0)), V(0, 1, 0), d]), BW)
    for z in (1.62, 1.80, 1.98): add(ball(on(T, 0, z, .005), (.035, .02, .035), 'gold', 7, 4), BW)
    FB, at = zhead(add, (0, -.16, 3.05), .68, 1.12, jaw=.30, cols=(0, 7, 14, 22, 31, 42, 56, 74, 98, 126, 154, 180), us=(0, .04, .10, .16, .22, .28, .34, .39, .43, .47, .51, .55, .59, .64, .70, .78, .87, .95), eyes=(.082, .066), ball_n=12, brow=.06, nose=.13); HW = rigid('Head'); b = V(0, -.16, 3.05); H = .68
    # moustache, side whiskers, monocle, top hat
    for s in (1, -1):
        m = at(.03 * s, .335); add(limb([(*(m + V(0, -.02, 0)), .040, .034), (m[0] + s * .10, m[1] - .02, m[2] - .035, .048, .036), (m[0] + s * .20, m[1] + .03, m[2] - .045, .036, .030), (m[0] + s * .285, m[1] + .07, m[2] + .01, .022, .020), (m[0] + s * .30, m[1] + .065, m[2] + .075, .010, .010)], 8, 'hair', (0, 0, 1), (.4, .5)), HW)
        for z, r in ((.62, .055), (.50, .070), (.38, .078), (.27, .055)): add(ball((s * .355 * H * 1.12, b[1] + .02, b[2] + z * H), (r * .7, r * 1.1, r * 1.15), 'hair', 7, 4), HW)
    c = at(.15, .54) + V(0, -.105, 0); a = np.linspace(0, tau, 18, endpoint=False); lp = [c + V(math.cos(q) * .082, 0, math.sin(q) * .082) for q in a]
    add(tube([(*q, .010, .010) for q in lp + [lp[0]]], 5, 19, 'gold', side=(0, 1, 0), round_=(0, 0)), HW); add(tube([(*(c + V(.075, .01, -.03)), .006, .006), (c[0] + .16, c[1] + .06, c[2] - .22, .006, .006), (c[0] + .12, c[1] + .05, 3.0, .006, .006)], 4, 7, 'gold', round_=(0, 0)), HW)
    th = np.linspace(0, tau, 20, endpoint=False); hr = lambda r, z, x=0, y=0, br=0: [(x + math.sin(q) * r * 1.03, -.10 + y - math.cos(q) * r * 1.06, z + br * math.sin(q) ** 2) for q in th]
    add(grid(np.array([hr(.24, 3.545), hr(.41, 3.54, 0, 0, .06), hr(.42, 3.56, 0, 0, .06), hr(.305, 3.575), hr(.295, 3.60), hr(.292, 3.70, .004), hr(.288, 3.86, .012, .01), hr(.305, 4.12, .04, .03), hr(.308, 4.15, .045, .035), hr(.282, 4.165, .045, .035), hr(.255, 4.13, .045, .035)]), lambda j, i: 'band' if j == 4 else 'hat'), HW)
    # club: the minute hand of the town-hall clock
    cl = []; U = 2.95 / 1.0; c0 = V(.078, 0, .034); L_ = lambda t, d=0, p=0: (c0[0] + d, t, c0[2] + p)
    cl.append(limb([(*L_(t), r, r) for t, r in ((-.15, .020), (-.13, .024), (-.12, .015), (.10, .015), (.42, .017))], 10, 'iron', (1, 0, 0)))
    def plate(o, tk, zone):
        k = len(o); v = [(c0[0] + x, y, c0[2] + s * tk) for s in (-1, 1) for x, y in o]; f = [tuple(range(k))[::-1], tuple(range(k, 2 * k))] + [(i, (i + 1) % k, (i + 1) % k + k, i + k) for i in range(k)]; return Part(v, f, zone)
    q = [(x, y) for x, y in ((0, .97), (.022, .86), (.055, .80), (.105, .735), (.115, .68), (.085, .635), (.045, .625), (.030, .600), (.040, .50), (.020, .41))]; ring = lambda sc: [(x * sc, .66 + (y - .66) * (1 - (1 - sc) * .55)) for x, y in q]
    def half(o): return o + [(-x, y) for x, y in o[::-1] if x > 0]
    def loft(o, tk, bv, zone): # bevelled plate: strips between mirrored outline points
        rows = []; 
        for x, y in o[::-1]: x = max(x, .002); xb = max(x - bv, .001); rows.append([(c0[0] - x, y, c0[2]), (c0[0] - xb, y, c0[2] + tk), (c0[0] + xb, y, c0[2] + tk), (c0[0] + x, y, c0[2]), (c0[0] + xb, y, c0[2] - tk), (c0[0] - xb, y, c0[2] - tk)])
        return grid(np.array(rows), zone)
    cl.append(loft(q, .017, .012, 'iron')); cl.append(loft([(0, .84), (.045, .765), (.070, .70), (.040, .665), (0, .655)], .022, .006, 'face')); cl.append(tube([(*L_(.44, 0, -.030), .048, .048), (*L_(.44, 0, .030), .048, .048)], 14, 2, 'gold', side=(1, 0, 0), round_=(.3, .3)))
    for p in cl: add(to_hand(J, 'R', tilt(p), 2.95), rigid('Hand_R'))
    body = build('Body', parts, PAL, rig, ao=.5, ao_dist=.55, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.12 * S(t + .02), 0, -.10 - .05 * C(2 * t - .16)), Hips=(0, 5 * S(t), -8 * y), Spine=(4, -4 * S(t), 4 * y), Chest=(4, -5 * S(t), 9 * y), Neck=(0, 3 * S(t), -3 * y), Head=(-4, 4 * S(t), -5 * y), foot_L=foot(t, 1.95, 1, 1.1, .05, 14), foot_R=foot(t + .5, 1.95, 1, 1.1, -.05, -14),
            hand_L=(1.02, -.20 + .34 * y, 1.92), pole_L=(1, .6, 0), Hand_L=(-10, 0, 0), hand_R=(-.92, -.42 - .10 * y, 2.42 + .04 * S(2 * t)), pole_R=(-1, .5, -.5), blade_R=(.05, .72, .72), Tail=(14 + 10 * C(2 * t - .2), 5 * S(t), 0))
    M = flat(move(0)); rig.clip('Move', 1.6, move, True)
    rig.clip('Attack', 1.4, keyed([(0, M), (.22, dict(hips=(0, .16, -.10), Hips=(-6, 0, -10), Spine=(-8, 0, -6), Chest=(-10, 0, -8), Neck=(4, 0, 6), Head=(2, 0, 8), foot_L=(.05, -.40, 0, 0, 12), foot_R=(-.05, .34, 0, 0, -14))), (.42, dict(Chest=(-14, 0, -8), hand_R=(-.36, -.30, 3.92), pole_R=(-1, .2, -.1), blade_R=(-.05, .85, .50), hand_L=(-.02, -.28, 3.75), pole_L=(1, .2, -.1), Tail=(5, 0, 0))), (.50, dict(hand_R=(-.36, -.24, 3.95), blade_R=(-.05, .95, .30))),
        (.60, dict(hips=(0, -.22, -.42), Hips=(18, 0, 4), Spine=(20, 0, 2), Chest=(20, 0, 4), Neck=(-18, 0, 0), Head=(-20, 0, 0), foot_L=(.05, -.60, 0, 0, 12), foot_R=(-.05, .50, .08, 22, -14), hand_R=(-.14, -1.12, 2.30), blade_R=(.02, -.74, .72), hand_L=(.16, -1.05, 2.20), Tail=(50, 0, 0))), (.66, dict(hips=(0, -.22, -.38), Tail=(0, 0, 0))), (.78, dict(hips=(0, -.22, -.42))), (1, M)]), False)
    CT = [(0, -.34, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 40), (.46, .44, .24, 72), (.64, .10, .30, 60), (.82, -.34, .22, 14), (.93, -.44, .08, -6), (1, -.34, .02, -4)]
    def charge(t):
        y = C(t); return dict(hips=V(0, -.15, -.24 - .07 * C(2 * t - .24)), Hips=(26, 3 * S(t), -9 * y), Spine=(16, 0, 5 * y), Chest=(12, 0, 10 * y), Neck=(-8, 0, -3 * y), Head=(-14, 4 * S(2 * t), -4 * y), foot_L=foot(t, 1.65, tab=CT, x=-.02, yaw=6), foot_R=foot(t + .5, 1.65, tab=CT, x=.02, yaw=-6),
            hand_L=(.70, -.62 + .30 * y, 2.35), pole_L=(1, .5, 0), Hand_L=(-10, 0, 0), hand_R=(-1.0, .10 - .10 * y, 2.15), pole_R=(-1, .5, .3), blade_R=(-.25, .95, .12), Tail=(62 + 10 * S(2 * t), 6 * S(t), 0))
    rig.clip('Charge', .6, charge, True)
    blows(rig, M, tail=lambda k: dict(Tail=(8 + 50 * k, 0, 0)))
    rig.clip('Death', .8, die(M, J, 1, .46, dict(hand_L=(1.45, .02, 3.1), pole_L=(1, .1, -.5), hand_R=(-1.32, .02, 2.3), pole_R=(-1, .1, .4), blade_R=(-.75, -.12, .65), Tail=(-12, 0, 0)), dict(blade_R=(-.62, -.35, .70), hand_R=(-1.15, -.30, 2.45), Tail=(-42, 0, 0))), False); return rig, [body], 4.2, (0, -.1, 3.45)

FIVE = (0, .25, .5, .7, .95)
if __name__ == '__main__':
  for name in [a for a in sys.argv if a in ('walker', 'runner', 'brute', 'spitter', 'boss')] or ['walker', 'runner', 'brute', 'spitter', 'boss']:
      reset(); rig, obs, H, head = globals()[name]()
      rig.ground(obs[0]); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', FIVE, 60), ('Death', (.15, .4, .6, .8, 1), 60)] + ([('Charge', (0, .2, .4, .6, .8), 70), ('Throw', (.18, .4, .55, .68, .8), 60), ('Sweep', (.15, .3, .5, .65, .85), 25)] if name == 'boss' else [])
      finish(name, rig, obs, H, head, clips)

"""Level 4 crowd of the abandoned amusement park. blender -b -P park.py -- park_walker park_runner park_stilt park_mime [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from oldtown import *
BASE = {**BASE, 'skin': ('#e9e6e2', MATTE), 'neck': ('#c9c2c6', MATTE), 'eye': ('#d3a044', GLOW), 'pup': ('#1a1018', MATTE), 'mouth': ('#2a1020', MATTE), 'tooth': ('#e6d9a6', MATTE), 'tooth2': ('#b89c58', MATTE), 'sock': ('#33253f', MATTE), 'lips': ('#b3262f', MATTE), 'nose': ('#d8342f', GLOSS), 'crack': ('#6a6070', MATTE), 'glove': ('#e8e2d4', MATTE)}

# ---------------------------------------------------------------- greasepaint
def chalk(b, H, W, dark='#5b4d68', k=.7):
    """White paint for a zhead: grey sockets and hollow cheeks, dirt where it has worn off."""
    def f(z, p, n, c):
        q = (p - b) / H; x = np.abs(q[:, 0]) / W; m = q[:, 1] < 0; e = np.exp(-(((x - .15) / .11) ** 2 + ((q[:, 2] - .54) / .09) ** 2)) * m; h = np.exp(-(((x - .27) / .07) ** 2 + ((q[:, 2] - .30) / .12) ** 2))
        d = sstep(.35, .95, np.sin(p[:, 0] * 47 + 2 * np.sin(p[:, 2] * 31)) * np.sin(p[:, 2] * 39 + p[:, 1] * 23)); return mix(mix(mix(c, hexc('#b9aeb4'), (.6 * d)[:, None]), hexc('#a79db4'), (.55 * h)[:, None]), hexc(dark), (k * e)[:, None])
    return f
def pface(add, parts, base, H, W, eyes, dark='#5b4d68', **kw):
    """zhead in white paint without its mouth. Returns the surface probe and three brushes that paint on it: strip, patch, grin."""
    n = len(parts); FB, at = zhead(add, base, H, W, **kw); del parts[n + 1:len(parts) - 2]; parts[n].paint(chalk(V(*base), H, W, dark)); HW = rigid('Head')
    def put(P, zone, wrap=False):
        p = grid(np.array(P), zone, wrap=False, caps=(False, False), closed=False)
        if vnormals(p.v, p.f)[:, 1].sum() > 0: p.f = [q[::-1] for q in p.f]
        add(p, HW)
    def strip(pts, zone, off=.010, vs=(-1, 1)):
        """Band along (x, u, half width) in head units; vs = rows across it."""
        k = np.array(pts, float); t = np.gradient(k[:, :2], axis=0); t /= np.linalg.norm(t, axis=1)[:, None]; put([[at(x - ty * w * v, u + tx * w * v) - V(0, off * H, 0) for (x, u, w), (tx, ty) in zip(k, t)] for v in vs], zone)
    def patch(c, out, zone, off=.010):
        """Flat spot: centre and outline in head units."""
        v = [at(*c)] + [at(max(-.31, min(.31, c[0] + x)), c[1] + u) for k in ((.55, 1) if zone == 'sock' else (1,)) for x, u in np.array(out) * k]; m = len(out); p = Part(np.array(v) - V(0, off * H, 0), [(0, i + 1, (i + 1) % m + 1) for i in range(m)] + [(i + 1, i + m + 1, (i + 1) % m + m + 1, (i + 1) % m + 1) for i in range(m) if len(v) > m + 1], zone, False)
        if vnormals(p.v, p.f)[0, 1] > 0: p.f = [q[::-1] for q in p.f]
        add(p, HW)
    for s, r in zip((1, -1), eyes):   # sunken eyes: a glowing coin with a pinprick, one bigger than the other
        patch((.15 * s, .54), [(x, min(u, r * .45 + .35 * x * s)) for x, u in oval(r, r * .92, 8, .4)], 'eye', .034); patch((.15 * s - .010 * s, .535), oval(r * .33, r * .42, 5), 'pup', .042)
    def grin(w, u0, up, h, teeth, lip=.026, bad=(), pw=2.2, lz='lips', vs=(-1, -.10, .14, 1)):
        """A smile w wide on each side whose corners climb by up; every tooth is a cell of one band."""
        cu = lambda x: u0 + up * (abs(x) / w) ** pw; hh = lambda x, e=0: (h + e) * (1 - (abs(x) / (w + e * .6)) ** 2.6) + .003
        strip([(x, cu(x), hh(x, lip)) for x in np.linspace(-w - lip * .5, w + lip * .5, 13)], lz, .013); e = np.linspace(-w * .93, w * .93, teeth + 1); g = w * .035; xs = sorted([x for k in range(teeth) for x in (e[k] + g, e[k + 1] - g)] + [-w, w])
        strip([(x, cu(x), hh(x)) for x in xs], lambda j, i: 'mouth' if j == 1 or i % 2 == 0 or (j, i // 2) in bad else 'tooth2' if (i * 7 + j) % 5 == 0 else 'tooth', .025, vs)
    return at, strip, patch, grin
def oval(a, b, n=9, r=0): return [(math.sin(q) * a, math.cos(q) * b) for q in np.linspace(0, tau, n, endpoint=False) + r]
def ruff(c, r0, r1, amp, zone, n=18, dy=0, h=.02, R=None):
    """Pleated collar or cuff: a disc whose rim waves up and down."""
    q = np.linspace(0, tau, n, endpoint=False); g = lambda r, z, a: [(math.sin(t) * r, -math.cos(t) * r, z + a * (-1) ** i) for i, t in enumerate(q)]; p = grid(np.array([g(r0, -h, 0), g(r1, dy - .004, amp), g(r1, dy + .004, amp), g(r0, h, 0)]), zone if callable(zone) else lambda j, i: zone, caps=(False, False))
    if R is not None: p.v = p.v @ np.array(R).T
    return p.move(c)
def cuff(add, J, S_, t, r0, r1, zone, n=8, bone='LowerArm_', end='Hand_', amp=.010):
    a, b = V(*J[bone + S_][0]), V(*J[end + S_][0]); add(ruff(a + (b - a) * t, r0, r1, amp, zone, n, R=frame(b - a, V(0, -1, 0))[:, [1, 2, 0]]), bone + S_)
def bigshoe(add, J, S_, L, w, zone, zone2, n=7, h=.075):
    """Shoe with a balloon toe: L from heel to tip."""
    a = V(*J['Foot_' + S_][0]); g = 1 if S_ == 'L' else -1; k = [(.00, .042, .075, 0), (.05, .056, .125, 0), (.24, .054, .120, 0), (.44, .062, h, .1), (.66, .088, h * 1.3, .35), (.88, .080, h * 1.15, .5), (1, .034, h * .7, .5)]
    R = [[(a[0] + g * o * .05 + math.sin(q) * w * r / .088, a[1] + .06 - u * L, max(0, t / 2 - math.copysign(abs(math.cos(q)) ** .6, math.cos(q)) * t / 2)) for q in np.linspace(0, tau, n, endpoint=False)] for u, r, t, o in k]; add(grid(np.array(R), lambda j, i: zone2 if j >= 4 else zone), 'Foot_' + S_)
SLAP = [(0, -.24, .045, -10), (.07, -.19, .0, 0), (.32, .02, 0, 0), (.55, .22, .0, 20), (.72, .10, .08, 26), (.88, -.18, .08, -4), (1, -.24, .045, -10)]   # flat-footed: the toe of a long shoe never digs in

# ================================================================ walker: the clown nobody booked
def park_walker():
    PAL = {**BASE, 'red': ('#a83c3a', MATTE), 'cream': ('#dccfa6', MATTE), 'pants': ('#b9903c', MATTE), 'patch': ('#4a6a8c', MATTE), 'cuff': ('#8e6a2c', MATTE), 'hair': ('#c9774a', MATTE), 'ruff': ('#d9d3cf', MATTE), 'pom': ('#4a6a8c', MATTE), 'shoe': ('#8a2b31', GLOSS), 'toe': ('#d9b04a', GLOSS), 'rust': ('#b0683a', GLOSS), 'rust2': ('#7c4128', GLOSS), 'rubber': ('#2c2733', GLOSS), 'blue': ('#4d6fa3', MATTE)}
    J = joints((.108, 0, .83), (.122, -.022, .46), (.135, .03, .095), (.150, -.24, .03), (.190, .012, 1.335), (.345, .035, 1.130), (.480, -.005, .950), (0, 0, .87), (0, 0, .98), (0, 0, 1.13), (0, .012, 1.41), (0, -.012, 1.475), (0, 0, 1.75))
    rig, parts, add = zkit(J, 500); BW = body_w(J, .06, .03)
    T = Torso([(.74, .265, .215, .215, 0, 2.1), (.86, .255, .235, .195, 0, 2.1), (1.00, .232, .225, .165, 0, 2.1), (1.14, .208, .175, .140, 0, 2.2), (1.28, .205, .140, .134, .005, 2.4), (1.365, .186, .100, .112, .012, 2.4), (1.41, .110, .070, .080, .014, 2.1), (1.44, .064, .060, .062, .010, 2), (1.51, .060, .056, .060, 0, 2)])
    ztorso(add, J, T, [.74, .90, 1.10, 1.26, 1.36, 1.41, 1.44, 1.51], 14, lambda j, i: 'neck' if j >= 6 else 'red' if i % 2 else 'cream', .050, 4)
    for z in (.93, 1.08, 1.23): add(ball(on(T, .0, z, .014), (.036, .030, .036), 'pom', 5, 3), BW)
    add(ruff((0, .004, 1.425), .070, .205, .030, lambda j, i: 'red' if j == 1 else 'ruff', 18, .010), 'Chest'); add(ruff((0, .000, 1.465), .055, .150, .024, 'ruff', 12, .016), 'Chest')
    zlegs(add, J, [(.96, .20, .165, .150, 0, 2.2), (.76, .215, .150, .165, 0, 2.2)], (.112, .108, .112, .092), .76, lambda z: 'cuff' if z < .20 else 'pants', K=4, prow=3, rows=(.25, .6, 1.0, 1.4, 1.74, 1.95))
    add(thicken(Part([(.150, -.140, .56), (.215, -.115, .57), (.205, -.125, .47), (.140, -.142, .46)], [(3, 2, 1, 0)], 'patch'), .012), 'UpperLeg_L')
    for S_ in 'LR': zarm(add, J, S_, (.072, .076, .068, .066, .070, .060, .050), lambda j, i: 'red' if i % 2 else 'cream', n=8, tt=(-.05, .2, .8, 1.0, 1.2, 1.95)); bigshoe(add, J, S_, .44, .102, 'shoe', 'toe'); cuff(add, J, S_, .86, .040, .092, 'ruff')
    zhand(add, J, 'L', 1.25, 1.15, zone='glove'); zhand(add, J, 'R', 1.2, 1.1, pose='grip', zone='glove')
    c0 = V(.078, 0, .034); inhand(add, J, 'R', 1.3, [ball(c0 + V(0, -.115, 0), (.052, .070, .052), 'rubber', 7, 5), shell(c0 + V(0, -.06, 0), c0 + V(0, .43, 0), [(0, .016, .016), (.55, .018, .018), (.72, .034, .034), (.9, .070, .070), (1, .108, .108), (.985, .090, .090), (.80, .030, .030)], lambda j, i: 'rust2' if j in (0, 5, 4) else 'rust', 8, 2)])
    b, H, W = V(0, -.040, 1.465), .300, 1.08; at, strip, patch, grin = pface(add, parts, b, H, W, (.054, .064), jaw=.22, brow=.07, nose=.05); HW = rigid('Head')
    for s in (1, -1): patch((.15 * s, .54), oval(.108, .100, 9), 'sock', .023); strip([(s * .07, .70, .012), (s * .13, .765, .024), (s * .19, .775, .020), (s * .235, .750, .004)], 'blue')
    grin(.270, .185, .240, .074, 8, bad=((0, 3), (2, 5)))
    for q in ([(-.06, .93, .003), (-.10, .86, .008), (-.07, .81, .007), (-.12, .74, .003)], [(.285, .40, .007), (.262, .46, .007), (.285, .52, .003)], [(-.10, .86, .006), (-.17, .85, .002)]): strip(q, 'crack', .010)
    add(ball(at(0, .425) - V(0, .010, 0), (.036, .034, .036), 'nose', 8, 5), HW)
    for x, z, y, r in ((.36, .74, .02, .062), (.42, .54, .04, .070), (.33, .36, .08, .055), (0, .42, .125, .062)):   # what is left of the wig: matted clumps, each with a wisp
        for s in (1, -1) if x else (1,): o = b + V(s * x * H * W, y, z * H); add(ball(o, (r, r * .95, r * .9), 'hair', 6, 4, R3(20 * s, 30, 25)), HW); q = norm(V(s * (.9 if x else .2), .35 if x else 1, z * 2.2 - 1.1)); add(limb([(*(o + q * r * .5), r * .62, r * .5), (*(o + q * r * 1.35), r * .36, r * .3), (*(o + q * r * 1.75 + V(0, 0, .035)), .003, .003)], 3, 'hair', (0, 1, .1)), HW)
    add(limb([(.02, b[1] + .01, b[2] + .96 * H, .022, .022), (.03, b[1] + .02, b[2] + 1.10 * H, .020, .020), (.075, b[1] + .03, b[2] + 1.22 * H, .003, .003)], 4, 'hair', (0, 1, 0)), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2); ft = lambda t, x, yaw: dfoot(J, t, .95, SLAP, x, yaw)
    def move(t):   # rolls from shoe to shoe, the head hangs over to one side and never straightens
        y = C(t); return dict(hips=V(.060 * S(t + .02), 0, -.040 + .020 * C(2 * t - .1)), Hips=(2, 9 * S(t), -9 * y), Spine=(4, -4 * S(t), 4 * y), Chest=(9, -7 * S(t), 9 * y), Neck=(4, 8, 0), Head=(-16 + 4 * C(2 * t), 15 + 6 * S(t - .1), 5), foot_L=ft(t, .02, 14), foot_R=ft(t + .5, -.02, -14),
            hand_L=(.40, -.20 + .13 * y, 1.02 + .02 * S(2 * t)), pole_L=(1, .5, 0), Hand_L=(-22, 0, 0), hand_R=(-.42, -.16 - .10 * y, .97), pole_R=(-1, .6, 0), blade_R=(-.20, -.75, .30))
    M = flat(move(0)); rig.clip('Move', 1.2, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(hips=(0, .05, -.03), Hips=(-4, 0, -6), Spine=(-8, 0, -10), Chest=(-12, 0, -16), Head=(-4, 18, 14), hand_R=(-.34, .02, 1.72), pole_R=(-1, .4, -.2), blade_R=(-.10, .45, .9), hand_L=(.34, -.42, 1.30))), (.50, dict(hips=(0, -.15, -.11), Hips=(12, 0, 6), Spine=(20, 0, 12), Chest=(22, 0, 14), Head=(-28, 12, -10), foot_L=(.02, -.32, 0, 0, 12), hand_R=(-.10, -.52, 1.12), blade_R=(.10, -.98, -.15), hand_L=(.44, .02, 1.10))), (.64, dict(hand_R=(-.08, -.50, 1.05))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .24, dict(hand_L=(.54, -.04, 1.52), pole_L=(1, .1, -.5), hand_R=(-.52, -.10, 1.10), pole_R=(-1, .1, .4), blade_R=(-.85, -.2, .2))), False); return rig, [body], 1.83, (0, 0, 1.62)

# ================================================================ runner: the acrobat who was always picked last
def park_runner():
    PAL = {**BASE, 'eye': ('#6fdcc0', GLOW), 'teal': ('#3b8b8a', MATTE), 'violet': ('#6a4a94', MATTE), 'cream': ('#d6cdb8', MATTE), 'hair': ('#4fa69d', MATTE), 'hat': ('#7d55a8', MATTE), 'band': ('#d8b75c', MATTE), 'nose': ('#7d4bb0', GLOSS), 'lips': ('#4a2f78', MATTE), 'shoe': ('#4b2f6b', GLOSS), 'toe': ('#3b8b8a', GLOSS), 'sock': ('#2b2140', MATTE)}
    J = joints((.080, 0, .74), (.092, -.02, .41), (.100, .02, .085), (.108, -.15, .03), (.140, .010, 1.085), (.285, .040, .850), (.415, -.010, .610), (0, 0, .77), (0, 0, .86), (0, 0, .96), (0, .010, 1.145), (0, -.012, 1.195), (0, 0, 1.45))
    rig, parts, add = zkit(J, 520); BW = body_w(J, .05, .03)
    T = Torso([(.74, .150, .112, .118, 0, 2.2), (.84, .118, .094, .094, 0, 2.2), (.96, .126, .100, .094, 0, 2.3), (1.05, .146, .100, .104, .004, 2.4), (1.11, .134, .078, .092, .010, 2.4), (1.145, .070, .054, .060, .012, 2.1), (1.17, .046, .044, .046, .004, 2), (1.24, .044, .042, .046, 0, 2)])
    ztorso(add, J, T, [.76, .85, .94, 1.03, 1.10, 1.145, 1.17, 1.24], 12, lambda j, i: 'neck' if j >= 6 else 'teal' if (i + j) % 2 else 'violet')
    add(ruff((0, .004, 1.155), .050, .165, .026, lambda j, i: 'band' if j == 1 else 'cream', 16, .012), 'Chest'); add(ruff((0, 0, .795), .09, .172, .020, lambda j, i: 'band' if j == 1 else 'cream', 16, 0), 'Hips')
    zlegs(add, J, [(.82, .125, .098, .100, 0, 2.2), (.68, .165, .115, .125, 0, 2.2)], (.098, .100, .042, .036), .68, lambda z: 'violet' if z > .44 else 'cream' if int(z / .062) % 2 else 'teal', K=4, prow=3, rows=(.35, .75, .92, 1.0, 1.2, 1.4, 1.6, 1.95))
    for S_, g in (('L', 1), ('R', -1)):
        zarm(add, J, S_, (.052, .046, .036, .036, .040, .034, .028), lambda j, i: 'teal' if (j + i) % 2 else 'violet', n=6, tt=(-.05, .15, .45, .8, 1.0, 1.25, 1.6, 1.95)); cuff(add, J, S_, .88, .030, .078, 'cream'); zhand(add, J, S_, 1.50, .95, zone='glove', curl=1.05, splay=1.4)
        bigshoe(add, J, S_, .31, .062, 'shoe', 'toe', h=.058); add(ball((g * .108, -.228, .066), .026, 'band', 5, 4), 'Foot_' + S_)
    b, H, W = V(0, -.045, 1.185), .290, .98; at, strip, patch, grin = pface(add, parts, b, H, W, (.080, .048), jaw=-.12, brow=.05, nose=.04); HW = rigid('Head')
    patch((.15, .54), [(math.sin(q) * r, math.cos(q) * r * 1.1) for q, r in zip(np.linspace(0, tau, 10, endpoint=False), (.185, .105) * 5)], 'sock', .023); patch((-.15, .54), oval(.090, .085, 8), 'sock', .023); strip([(-.24, .70, .005), (-.15, .74, .018), (-.07, .67, .008)], 'sock')
    grin(.255, .175, .215, .066, 7, bad=((0, 5),), vs=(-1, .05, .20, 1)); add(ball(at(0, .425) - V(0, .006, 0), (.022, .024, .022), 'nose', 6, 4), HW)
    for s in (1, -1):   # hair blown straight back
        for x, z, l, up, r in ((.30, .72, .20, .45, .046), (.34, .54, .24, .12, .050), (.28, .36, .18, -.25, .042)): o = b + V(s * x * H * W, .035, z * H); q = norm(V(s * .75, 1, up)); add(limb([(*(o - q * .02), r, r), (*(o + q * l * .5), r * .8, r * .7), (*(o + q * l + V(0, 0, .04)), .003, .003)], 5, 'hair', (0, 0, 1), (.4, 0)), HW)
    th = np.linspace(0, tau, 9, endpoint=False); hz = [(.115, .855, 0, .012), (.104, .90, .002, .014), (.078, 1.10, .008, .022), (.050, 1.32, .026, .050), (.026, 1.46, .054, .085)]   # a party hat somebody has sat on
    add(grid(np.array([[(x + math.sin(q) * r, b[1] + y - math.cos(q) * r, b[2] + u * H) for q in th] for r, u, x, y in hz]), lambda j, i: 'band' if j in (0, 2) else 'hat'), HW); add(ball((.060, b[1] + .095, b[2] + 1.52 * H), .036, 'band', 6, 4), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2); RT = [(0, -.30, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 45), (.45, .44, .25, 80), (.62, .14, .33, 66), (.80, -.32, .26, 14), (.92, -.42, .10, -6), (1, -.30, .02, -4)]
    def move(t):   # doubled up, knuckles almost on the ground
        y = C(t); return dict(hips=V(0, .02, -.10 - .045 * C(2 * t - .24)), Hips=(20, 4 * S(t), -10 * y), Spine=(16, 0, 6 * y), Chest=(18, 5 * S(t), 12 * y), Neck=(-16, 0, -4 * y), Head=(-34, 10 * S(t), -5 * y), foot_L=foot(t, .88, tab=RT, x=-.01), foot_R=foot(t + .5, .88, tab=RT, x=.01),
            hand_L=(.41, -.28 + .22 * y, .76 + .06 * abs(y)), pole_L=(1, .5, .3), Hand_L=(-20, 0, 0), hand_R=(-.41, -.28 - .22 * y, .76 + .06 * abs(y)), pole_R=(-1, .5, .3), Hand_R=(-20, 0, 0))
    M = flat(move(0)); rig.clip('Move', .5, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.26, dict(hips=(0, .06, -.16), Hips=(6, 0, 0), Spine=(2, 0, 0), Chest=(-8, 0, 0), Neck=(-4, 0, 0), Head=(-8, 0, 0), foot_L=(.02, -.18, 0, 0, 8), foot_R=(-.02, .20, 0, 12, -8), hand_L=(.44, .02, 1.42), pole_L=(1, .3, -.2), hand_R=(-.44, .02, 1.42), pole_R=(-1, .3, -.2), Hand_L=(20, 0, 0), Hand_R=(20, 0, 0))),
        (.48, dict(hips=(0, -.20, -.12), Hips=(26, 0, 0), Spine=(18, 0, 0), Chest=(16, 0, 0), Neck=(-20, 0, 0), Head=(-30, 0, 0), foot_L=(.02, -.36, 0, 0, 8), foot_R=(-.02, .34, .05, 40, -8), hand_L=(.10, -.52, .98), hand_R=(-.10, -.52, 1.02), Hand_L=(-20, 0, 0), Hand_R=(-20, 0, 0))), (.62, dict(hand_L=(-.04, -.42, .86), hand_R=(.04, -.44, .90))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, -1, .13, dict(hand_L=(.40, -.08, 1.40), pole_L=(1, .2, 0), hand_R=(-.36, -.02, 1.46), pole_R=(-1, .2, .3), Hand_L=(0, 0, 0), Hand_R=(0, 0, 0))), False); return rig, [body], 1.66, (0, 0, 1.33)

# ================================================================ stilt walker: looks down on everybody
def park_stilt():
    PAL = {**BASE, 'eye': ('#ff8a48', GLOW), 'coat': ('#2f5d4a', MATTE), 'coat2': ('#234536', MATTE), 'vest': ('#c79a3a', MATTE), 'stripe': ('#c9a23f', MATTE), 'stripe2': ('#2f5d4a', MATTE), 'bow': ('#a83c3a', MATTE), 'hair': ('#a83c3a', MATTE), 'hat': ('#2b2a3a', MATTE), 'wood': ('#9a6a3c', MATTE), 'iron': ('#4a4d63', GLOSS), 'cane': ('#e3dccb', GLOSS), 'cane2': ('#a83c3a', GLOSS), 'nose': ('#b3262f', GLOSS), 'lips': ('#2b2a3a', MATTE)}
    J = joints((.095, 0, 2.10), (.125, -.03, 1.50), (.170, .03, .10), (.175, -.10, .03), (.178, .012, 2.62), (.380, .045, 2.31), (.560, -.010, 2.01), (0, 0, 2.14), (0, 0, 2.26), (0, 0, 2.40), (0, .012, 2.69), (0, -.012, 2.755), (0, 0, 3.05), extra={'Tail': ((0, .13, 2.22), (0, .22, 1.72), 'Hips')})
    rig, parts, add = zkit(J, 420); BW = body_w(J, .06, .03)
    T = Torso([(2.04, .160, .118, .125, 0, 2.3), (2.20, .148, .112, .112, 0, 2.3), (2.32, .140, .110, .104, 0, 2.3), (2.46, .166, .126, .114, 0, 2.4), (2.58, .188, .116, .122, .005, 2.5), (2.64, .172, .088, .104, .012, 2.4), (2.685, .098, .062, .072, .014, 2.1), (2.71, .054, .052, .054, .010, 2), (2.79, .050, .048, .052, 0, 2)])
    ztorso(add, J, T, [2.06, 2.20, 2.32, 2.46, 2.58, 2.64, 2.69, 2.72, 2.79], 12, lambda j, i: 'neck' if j >= 7 else 'vest' if i in (0, 11, 1, 10) and 0 < j < 5 else 'coat', .0, 3, warp=.25)
    for z in (2.26, 2.39, 2.53): add(ball(on(T, .0, z, .010), (.015, .010, .015), 'hat', 5, 3), BW)
    add(ruff((0, .004, 2.695), .050, .135, .018, 'glove', 14, .010), 'Chest')
    for s in (1, -1): add(shell((0, -.105, 2.640), (s * .155, -.115, 2.650), [(0, .014, .014), (.6, .046, .020), (1, .060, .012)], 'bow', 6, 2.6, (0, 0, 1)), 'Chest'); ribbon(add, [(s * .070, .100, 2.24), (s * .085, .165, 2.05), (s * .105, .205, 1.86), (s * .115, .215, 1.68)], (1, 0, 0), (.062, .066, .052, .006), 'coat2', chain('Hips', [(J['Tail'][0], (0, .2, -1), .06, 'Tail')]), .014)
    add(ball((0, -.112, 2.640), .024, 'bow', 5, 4), 'Chest'); rw = [.35] + [1 + (1.50 - z) / 1.40 for z in np.linspace(1.62, .42, 11) if z < 1.49]; zs = np.linspace(1.62, .42, 11)
    zlegs(add, J, [(2.20, .150, .114, .114, 0, 2.2), (2.04, .162, .108, .122, 0, 2.2)], (.084, .074, .078, .118), 2.04, lambda z: 'coat2' if z > 1.99 else 'stripe' if int((z - .42) / .12 + 1e-3) % 2 else 'stripe2', K=4, prow=3, rows=[(2.10 - z) / .60 for z in (1.98, 1.86, 1.74, 1.62)] + [1 + (1.50 - z) / 1.40 for z in zs[1:]])
    for S_, g in (('L', 1), ('R', -1)):
        a = V(*J['Foot_' + S_][0]); k = V(*J['LowerLeg_' + S_][0]); add(shell(a + (k - a) * .36, a + (k - a) * .02, [(0, .036, .036), (1, .028, .028)], 'wood', 6, 2), 'LowerLeg_' + S_); parts[-1].ao = .2; add(shell(a + V(0, 0, .06), (a[0], a[1], 0), [(0, .034, .034), (.35, .042, .042), (.6, .040, .040), (1, .052, .052)], 'iron', 7, 2), 'Foot_' + S_)
        zarm(add, J, S_, (.062, .060, .048, .046, .050, .044, .038), lambda j, i: 'coat', n=6); cuff(add, J, S_, .90, .034, .076, 'glove', 7, amp=.006); zhand(add, J, S_, 1.45, .95, pose='grip' if S_ == 'R' else 'relax', zone='glove', splay=1.5)
    c0 = V(.078, 0, .034); q = np.linspace(0, math.pi, 5); hk = tube([(c0[0], -.24, c0[2], .017, .017)] + [(c0[0] - .070 + math.cos(a) * .070, -.27 - math.sin(a) * .075, c0[2], .017, .017) for a in q], 5, 6, 'cane2', side=(0, 0, 1), round_=(0, .3)); n = 8; y = np.linspace(-.25, 1.45, n)   # a cane striped like rock candy, sharpened over the years
    inhand(add, J, 'R', 1.35, [shell(c0 + V(0, y[0], 0), c0 + V(0, y[-1], 0), [(k / (n - 1), .018 - .004 * k / n, .018 - .004 * k / n) for k in range(n)], lambda j, i: 'cane2' if j % 2 else 'cane', 5, 2), shell(c0 + V(0, 1.43, 0), c0 + V(0, 1.60, 0), [(0, .026, .026), (.3, .024, .024), (1, .002, .002)], 'iron', 5, 2), hk])
    b, H, W = V(0, -.035, 2.750), .340, .88; at, strip, patch, grin = pface(add, parts, b, H, W, (.050, .058), jaw=.12, brow=.08, nose=.06); HW = rigid('Head')
    for s in (1, -1): patch((.15 * s, .54), [(0, .19), (.075, .06), (.095, -.02), (.05, -.10), (0, -.20), (-.05, -.10), (-.095, -.02), (-.075, .06)], 'sock', .023); add(ball(b + V(s * .335 * H * W, .03, .62 * H), (.042, .062, .058), 'hair', 6, 4), HW); o = b + V(s * .36 * H * W, .03, .60 * H); add(limb([(*o, .036, .036), (*(o + V(s * .070, .01, .012)), .026, .026), (*(o + V(s * .125, .02, .055)), .003, .003)], 4, 'hair', (0, 1, 0)), HW)
    grin(.245, .275, -.140, .060, 8, bad=((2, 2),), pw=2, vs=(-1, -.12, .12, 1)); add(ball(at(0, .425) - V(0, .010, 0), (.028, .040, .026), 'nose', 6, 4), HW)
    RZ = R3(6, 9, 0); o = b + V(.018, .020, .90 * H); add(Part(rev([(.10, -.004), (.172, -.002), (.185, .014), (.108, .012), (.112, .040), (.110, .085), (.080, .125), (.03, .140)], lambda j, i: 'bow' if j == 3 else 'hat', 9).v @ RZ.T + o, [], 'hat'), HW); parts[-1].f = (r_ := rev([(.1, k) for k in range(8)], 'hat', 9)).f; parts[-1].z = ['bow' if k // 9 == 3 else 'hat' for k in range(len(r_.f))]
    body = finish_mesh(parts, PAL, rig, False, ao=.45, ao_dist=.3, seed=2)
    def move(t):   # a wading bird: slow, very long steps, the body swings over the planted stilt
        y = C(t); return dict(hips=V(.085 * S(t + .02), 0, -.100 + .040 * C(2 * t - .5)), Hips=(4, 6 * S(t), -8 * y), Spine=(6, -5 * S(t), 4 * y), Chest=(10, -6 * S(t), 7 * y), Neck=(6, 0, 0), Head=(-18 + 4 * C(2 * t), 12 * S(t - .1), 4), foot_L=(lambda f: (f[0], f[1], f[2], f[3] * .4, f[4]))(foot(t, 1.9, 1, 2.6, -.03, 4)), foot_R=(lambda f: (f[0], f[1], f[2], f[3] * .4, f[4]))(foot(t + .5, 1.9, 1, 2.6, .03, -4)),
            hand_L=(.62, -.12 + .16 * y, 2.22 + .02 * S(2 * t)), pole_L=(1, .5, -.2), Hand_L=(-15, 0, 0), hand_R=(-.52, -.26 - .10 * y, 2.16), pole_R=(-1, .5, 0), blade_R=(-.16, -.74 - .05 * y, -.60), Tail=(10 + 10 * C(2 * t - .2), 6 * S(t), 0))
    M = flat(move(0)); rig.clip('Move', 1.4, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(hips=(0, .14, -.10), Hips=(-6, 0, -6), Spine=(-10, 0, -6), Chest=(-12, 0, -10), Neck=(14, 0, 6), Head=(16, 0, 8), foot_L=(0, -.40, 0, 0, 4), foot_R=(0, .36, 0, 0, -4), hand_R=(-.34, -.06, 3.10), pole_R=(-1, .3, -.2), blade_R=(-.05, -.55, .80), hand_L=(.50, -.42, 2.62), Tail=(-6, 0, 0))), (.48, dict(hips=(0, -.62, -.52), Hips=(22, 0, 6), Spine=(20, 0, 6), Chest=(18, 0, 10), Neck=(-16, 0, -4), Head=(-20, 0, -6), foot_L=(0, -1.25, 0, 0, 4), foot_R=(0, .50, .10, 14, -4), hand_R=(-.10, -.60, 2.66), blade_R=(-.40, -.92, .32), hand_L=(.66, .20, 2.60), Tail=(40, 0, 0))), (.62, dict(hips=(0, -.63, -.54), Tail=(4, 0, 0))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .15, dict(hand_L=(.70, -.22, 2.76), pole_L=(1, .1, -.5), hand_R=(-.60, -.30, 2.34), pole_R=(-1, .1, .4), blade_R=(-.45, -.18, -.85), Tail=(-26, 0, 0))), False); return rig, [body], 3.18, (0, 0, 2.90)

# ================================================================ mime: the wall is real, ask anyone it fell on
def park_mime():
    PAL = {**BASE, 'eye': ('#cfe8ff', GLOW), 'black': ('#25222f', MATTE), 'white': ('#e4dfe0', MATTE), 'pants': ('#2c2938', MATTE), 'brace': ('#b32f3a', MATTE), 'hair': ('#1f1c2a', GLOSS), 'glove': ('#f2efec', MATTE), 'tear': ('#3f62b8', GLOSS), 'lips': ('#1f1c2a', MATTE), 'sock': ('#1f1c2a', MATTE), 'gold': ('#e2b04a', GLOSS), 'shoe': ('#1f1b28', GLOSS)}
    J = joints((.086, 0, .92), (.096, -.022, .50), (.102, .02, .090), (.110, -.15, .03), (.172, .012, 1.385), (.320, .035, 1.165), (.455, -.005, .985), (0, 0, .96), (0, 0, 1.07), (0, 0, 1.20), (0, .012, 1.46), (0, -.012, 1.525), (0, 0, 1.78))
    rig, parts, add = zkit(J, 460); BW = body_w(J, .06, .03)
    T = Torso([(.94, .148, .110, .118, 0, 2.3), (1.06, .124, .098, .098, 0, 2.3), (1.20, .142, .112, .104, 0, 2.3), (1.34, .172, .112, .114, .005, 2.4), (1.41, .160, .084, .100, .012, 2.4), (1.455, .092, .060, .070, .014, 2.1), (1.48, .054, .052, .054, .010, 2), (1.56, .048, .046, .050, 0, 2)])
    ztorso(add, J, T, [1.075, 1.10, 1.145, 1.19, 1.245, 1.30, 1.355, 1.41, 1.455, 1.56], 10, lambda j, i: 'neck' if j >= 8 else 'black' if j % 2 else 'white', warp=.2); ztorso(add, J, T, [1.05, 1.055, 1.105, 1.11], 12, 'pants', off=lambda t, z: .016 if 1.052 < z < 1.108 else .002, warp=.2)
    zlegs(add, J, [(1.09, .132, .106, .104, 0, 2.2), (.98, .148, .108, .112, 0, 2.2), (.87, .160, .104, .120, 0, 2.2)], (.076, .054, .052, .044), .87, 'pants', K=4, prow=4, rows=(.25, .6, .92, 1.08, 1.4, 1.90))
    for s in (1, -1):
        ribbon(add, [on(T, s * math.radians(a) % tau, z, .012) for a, z in ((30, 1.06), (33, 1.22), (38, 1.36), (70, 1.440), (140, 1.425), (166, 1.28), (180 - s * 8, 1.16), (180 + 20, 1.05))], (1, 0, 0), (.017,) * 8, 'brace', BW, .010); add(ball(on(T, s * math.radians(30) % tau, 1.065, .018), (.018, .010, .018), 'gold', 5, 3), BW)
        S_ = 'L' if s > 0 else 'R'; zarm(add, J, S_, (.058, .056, .046, .044, .048, .040, .034), lambda j, i: 'black' if j % 2 else 'white', n=6, tt=(-.05, .18, .40, .62, .84, 1.06, 1.28, 1.50, 1.72, 1.95)); cuff(add, J, S_, .92, .034, .056, 'glove', 6, amp=.0); zhand(add, J, S_, 1.55, 1.10, zone='glove', curl=.12, splay=1.75); zshoe(add, J, S_, 1.05); add(rod(pt(J, 'LowerLeg_' + S_, .75), V(*J['Foot_' + S_][0]) - V(0, 0, .03), .034, 'white'), 'LowerLeg_' + S_)
    add(rev([(.056, 1.452), (.088, 1.462), (.084, 1.488), (.054, 1.505)], 'brace', 8, (0, .004)), 'Chest'); [ribbon(add, [(0, -.080, 1.470), (s * .028, -.118, 1.425), (s * .050, -.128, 1.375)], (1, 0, 0), (.012, .024, .005), 'brace', rigid('Chest'), .010) for s in (1, -1)]
    b, H, W = V(0, -.035, 1.515), .272, .93; at, strip, patch, grin = pface(add, parts, b, H, W, (.056, .066), '#8a7f9a', brow=.03, nose=.08); HW = rigid('Head')
    for s in (1, -1): patch((.15 * s, .54), [(0, .205), (.050, .09), (.105, 0), (.050, -.09), (0, -.185), (-.050, -.09), (-.105, 0), (-.050, .09)], 'sock', .023)
    for x, u, r in ((.155, .315, .030), (.215, .215, .024), (-.155, .305, .026)): patch((x, u), [(0, r * 2.2), (r, 0), (r * .6, -r * .8), (-r * .6, -r * .8), (-r, 0)], 'tear', .014)
    cu = lambda x: .185 + .115 * (abs(x) / .24) ** 2; strip([(x, cu(x), .016 + .010 * math.exp(-(x / .05) ** 2)) for x in np.linspace(-.24, .24, 9)], 'lips', .012)   # the smile is sewn shut
    for x in (-.17, -.085, 0, .085, .17): strip([(x, cu(x) + .050, .008), (x + .006, cu(x) - .050, .008)], 'lips', .020)
    n = 10; th = np.linspace(0, tau, n, endpoint=False); rg = lambda r, u, f, x=0, y=0, k=0: [(x + math.sin(q) * r * W * H, b[1] + y - math.cos(q) * r * f * H, b[2] + (u + k * max(0, math.cos(q)) + .30 * r * math.sin(q)) * H) for q in th]
    add(grid(np.array([[(math.sin(q) * w * H * W, b[1] + (.02 - math.cos(q) * d) * H, b[2] + (u + .30 * max(0, math.cos(q)) ** .5) * H) for q in th] for u, w, d in ((.34, .32, .34), (.46, .365, .40), (.84, .345, .40))]), 'hair', caps=(False, False)), HW)
    add(grid(np.array([rg(.345, .78, 1.16), rg(.375, .78, 1.16), rg(.375, .83, 1.14, .004), rg(.50, .89, 1.06, .022, .012), rg(.52, .98, 1.04, .030, .016), rg(.36, 1.085, 1.02, .026, .014), rg(.05, 1.11, 1, .020, .010)]), lambda j, i: 'brace' if j == 1 else 'black'), HW); add(limb([(.016, b[1] + .008, b[2] + 1.10 * H, .012, .012), (.024, b[1] + .010, b[2] + 1.24 * H, .008, .008)], 4, 'black', (1, 0, 0), (0, .4)), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2); rig.bend = 115; PL = dict(blade_L=(-1, 0, .1), knuck_L=(0, 1.8, 3.6), blade_R=(.88, .2, .42), knuck_R=(0, 1.8, 3.6), pole_L=(1, .3, -.9), pole_R=(-1, .3, -.9))
    TP = [(0, -.26, .010, 14), (.12, -.14, .0, 0), (.34, .06, 0, 0), (.55, .24, .06, 38), (.70, .06, .24, 46), (.86, -.22, .20, 26), (1, -.26, .010, 14)]
    def move(t):   # tiptoe, knees high, hands feeling the way
        y = C(t); s = S(t); return dict(hips=V(.040 * S(t + .02), 0, -.125 - .025 * C(2 * t - .1)), Hips=(8, 5 * s, -10 * y), Spine=(8, -4 * s, 5 * y), Chest=(10, -4 * s, 9 * y), Neck=(-4, 0, 0), Head=(-20, -10 * S(t - .1), -4), foot_L=foot(t, .95, tab=TP), foot_R=foot(t + .5, .95, tab=TP),
            **{**PL, 'hand_L': (.27, -.34 + .10 * y, 1.36 + .06 * s), 'hand_R': (-.27, -.34 - .10 * y, 1.36 - .06 * s), 'blade_L': (-1, .1, .25), 'blade_R': (.80, .1, .60)})
    M = flat(move(0)); rig.clip('Move', 1.1, move, True); F0 = dict(foot_L=(.02, -.24, 0, 0, 8), foot_R=(-.02, .28, 0, 0, -14))
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(PL, hips=(0, .10, -.10), Hips=(-4, 0, 0), Spine=(-6, 0, 0), Chest=(-8, 0, 0), Neck=(4, 0, 0), Head=(2, 0, 0), hand_L=(.20, -.20, 1.34), hand_R=(-.20, -.20, 1.34), foot_L=(.02, -.16, 0, 0, 8), foot_R=(-.02, .24, 0, 0, -14))), (.50, dict(hips=(0, -.18, -.13), Hips=(12, 0, 0), Spine=(10, 0, 0), Chest=(8, 0, 0), Neck=(-10, 0, 0), Head=(-18, 0, 0), foot_L=(.02, -.38, 0, 0, 8), foot_R=(-.02, .32, .03, 22, -14), hand_L=(.15, -.56, 1.46), hand_R=(-.15, -.56, 1.46), knuck_L=(0, 3, 4), knuck_R=(0, 3, 4))), (.66, dict(hips=(0, -.19, -.13), hand_L=(.15, -.57, 1.47), hand_R=(-.15, -.57, 1.47))), (1, M)]), False)
    rig.clip('Hold', .8, lambda t: dict(PL, **F0, hips=V(.018 * S(t), -.10 + .012 * C(t), -.10), Hips=(8, 0, -3 * S(t)), Spine=(6, 0, 2 * S(t)), Chest=(4, 3 * S(t), 0), Neck=(-4, 0, 0), Head=(-12, 8 * S(t), 5 * C(t)), hand_L=(.25 + .035 * S(t), -.48, 1.50 + .045 * C(t)), hand_R=(-.25 + .035 * S(t), -.48, 1.42 - .045 * C(t))), True)
    rig.clip('Death', .8, die(M, J, 1, .14, dict(hand_L=(.34, -.20, 1.72), pole_L=(1, .1, -.5), blade_L=(-.6, .3, .6), knuck_L=(0, 0, 2), hand_R=(-.46, -.04, 1.30), pole_R=(-1, .1, .4), blade_R=(.3, -.8, .4), knuck_R=(-2, 0, 0))), False); return rig, [body], 1.84, (0, 0, 1.66)

PARK = ['park_walker', 'park_runner', 'park_stilt', 'park_mime']
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in PARK] or PARK:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0]); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', FIVE, 60), ('Death', (.15, .4, .6, .8, 1), 60)] + ([('Hold', (0, .2, .4, .6, .8), 60)] if name == 'park_mime' else [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)

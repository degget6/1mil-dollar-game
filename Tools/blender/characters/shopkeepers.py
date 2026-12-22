"""Shopkeepers of the three upgrade shops: Idle (loop) and Greet. blender -b -P shopkeepers.py -- shop_grim shop_zhar shop_misyats [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from robots import *
BASE = {'white': ('#f7f2ea', MATTE), 'pup': ('#17121c', MATTE), 'spark': ('#ffffff', MATTE), 'mouth': ('#5a1f30', MATTE), 'tongue': ('#d9697a', MATTE), 'tooth': ('#f6efe0', MATTE), 'dark': ('#24202f', MATTE), 'shoe': ('#2b2433', GLOSS), 'steel': ('#aab2c9', GLOSS)}

# ---------------------------------------------------------------- faces and hands
def phead(add, base, H, prof, zone='flesh', blush='#e88a72', cols=(0, 8, 16, 25, 35, 46, 60, 78, 100, 125, 152, 180), rows=16, socket=.02, eye=(.17, .55), cheek=.03, exp=2.15):
    """Smooth head on the chin point. prof: (u, half width, front, back) in head heights. Returns its BVH and at(x, u) = point on the face."""
    b = V(*base); th = np.radians(np.r_[cols, 360 - np.array(cols[1:-1])[::-1]]); us = (1 - np.cos(np.linspace(.12, math.pi - .10, rows))) / 2; G = []
    for u in us:
        a, bf, bb = interp(prof, u)[0]; r = []
        for t in th:
            x, y = spt(t, a, bf, bb, 0, exp); f = float(sstep(.02, -.14, y)); ax = abs(x)
            d = -socket * gauss(ax - eye[0], .085) * gauss(u - eye[1], .07) + socket * .8 * gauss(u - eye[1] - .13, .035) * gauss(ax - eye[0], .11) + cheek * gauss(ax - eye[0] - .04, .07) * gauss(u - .34, .07); r.append((x, y - float(d) * f, u))
        G.append(r)
    def paint(z, p, n, c):
        if z != zone: return None
        q = (p - b) / H; fr = q[:, 1] < -.08; ax = np.abs(q[:, 0]); M = lambda c, h, k: mix(c, hexc(h), np.clip(k, 0, 1)[:, None])
        c = M(c, blush, .60 * gauss(ax - eye[0] - .05, .055) * gauss(q[:, 2] - .335, .050) * fr); return M(c, blush, .35 * sstep(.12, .0, q[:, 2]) + .25 * gauss(ax - eye[0], .07) * gauss(q[:, 2] - eye[1] - .08, .03) * fr)
    h = grid(np.array(G) * H, zone).move(b); h.ao = .3; add(h, 'Head').paint(paint); FB = bvh(h)
    return FB, lambda x, u: V(b[0] + x * H, float(FB.ray_cast(Vector((b[0] + x * H, b[1] - 1, b[2] + u * H)), Vector((0, 1, 0)))[0].y), b[2] + u * H)
def eyeball(add, c, r, iris, look=(0, 0), ir=.52, pr=.27, white='white', lid=None, open_=38):
    """Ball eye; the iris and pupil are caps lying on it. lid = zone of an upper lid turned by the bone Lids (Lids x=+60 closes)."""
    c = V(*c); add(ball(c, r, white, 14, 9), 'Head'); d = norm(V(look[0], -1, look[1])); R = frame(norm(np.cross(d, (0, 0, 1))), d)   # column 1 = outward
    for k, z, o in ((ir, iris, 1.012), (pr, 'pup', 1.03)):
        q = np.linspace(0, tau, 12, endpoint=False); rg = lambda s: [c + R @ V(math.cos(a) * s * r, math.sqrt(max(0, 1 - s * s)) * r * o + .0012, math.sin(a) * s * r) for a in q]; p = grid(np.array([rg(k), rg(k * .55)]), z, caps=(False, True), closed=False)
        if vnormals(p.v, p.f).sum(0) @ d < 0: p.f = [f[::-1] for f in p.f]
        add(p, 'Head')
    s = c + d * r * 1.05 + R @ V(0, 0, 0) + V(.20 * r, -.002, .24 * r); add(poly(s, [(math.cos(a) * r * .13, math.sin(a) * r * .13) for a in np.linspace(0, tau, 8, endpoint=False)], 'spark'), 'Head')
    if lid:
        ph = np.radians(np.linspace(open_, max(158, open_ + 125), 6)); ps = np.radians(np.linspace(-88, 88, 9)); R1 = r * 1.125; p = grid(np.array([[c + V(math.sin(a) * R1, -math.cos(a) * math.cos(f) * R1, math.cos(a) * math.sin(f) * R1) for a in ps] for f in ph]), lid, wrap=False, caps=(False, False), closed=False)
        if (vnormals(p.v, p.f) * (p.v - c)).sum() < 0: p.f = [f[::-1] for f in p.f]
        p = add(thicken(p, .10 * r, keep=lambda k: False), 'Lids'); p.ao = 0; add.lids = c[1:]
def phand(add, J, S_, k, zone, pose='relax', fat=1.0, tris=620, curl=.8, splay=1.8, cuff=None):
    """Five-finger hand fused into one skin."""
    ps = [palm(zone, 14, 8, 1.0)]
    for f in list(FINGERS) + ['thumb']:
        q, r = thumb_path(pose) if f == 'thumb' else finger_path(f, pose, curl, splay); r *= fat; m = len(q); ps.append(tube([(*p, r * (1.18 - .28 * i / (m - 1)), r * (1.12 - .24 * i / (m - 1))) for i, p in enumerate(q)], 9, 11, zone, side=(0, 0, 1) if f == 'thumb' else (0, 1, 0), round_=(.4, .9)))
    add(to_hand(J, S_, remesh(merge(ps), .0026, tris, 3, zone), k), 'Hand_' + S_)
def smile(add, FB, at, base, H, u, w, h, curve, teeth=1, gap=False, x0=0.0):
    b = V(*base); W = w * H; z0 = b[2] + u * H; X = lambda x: (x - b[0] - x0 * H) / W; mz = lambda x: z0 + curve * H * X(x) ** 2; D = lambda q0, q1, t, bt, nx, z, o: add(decal(FB, b[0] + x0 * H + q0 * W, b[0] + x0 * H + q1 * W, t, bt, nx, 3, z, o * H, start=-1.5), 'Head')
    lo = lambda x: mz(x) - h * H * max(0, 1 - X(x) ** 2) ** .7; D(-1.06, 1.06, lambda x: mz(x) + .010 * H, lambda x: lo(x) - .010 * H, 13, 'mouth', .010)
    if h > .03:
        D(-.62, .62, lambda x: max(lo(x) + .035 * H, lo(x) + .001), lambda x: lo(x) + .004 * H, 7, 'tongue', .018)
        if teeth: [D(p, q, lambda x: mz(x) - .001, lambda x: max(mz(x) - .036 * H, lo(x)), 5, 'tooth', .020) for p, q in (((-.80, -.06), (.16, .80)) if gap else ((-.82, .82),))]
def sleeve(add, J, S_, R, zone, n=12, tt=(-.05, .08, .22, .4, .6, .8, .92, 1.0, 1.08, 1.2, 1.4, 1.6, 1.8, 1.97)): return zarm(add, J, S_, R, zone, n, tt)
def star(r, k=.45, n=5, rot=0): return [((r if i % 2 == 0 else r * k) * math.sin(math.pi * i / n + rot), (r if i % 2 == 0 else r * k) * math.cos(math.pi * i / n + rot)) for i in range(2 * n)]
def badge(add, T, t, z, off, pts, zone, w):
    """Flat sign laid on a torso at angle t (0 = front) as a fan, so concave outlines are safe."""
    x0, y0, _ = T(t, z, off); u = norm(V(*T(t + .02, z, off)) - V(*T(t - .02, z, off))); n = norm(np.cross(u, (0, 0, 1))); out = V(x0, y0, 0); n = n if n @ out > 0 else -n; c = V(x0, y0, z); v = [c + n * .004] + [c + u * a + V(0, 0, b) + n * .002 for a, b in pts]; m = len(pts); p = Part(v, [(0, i + 1, (i + 1) % m + 1) for i in range(m)], zone, False)
    if vnormals(p.v, p.f).sum(0) @ n < 0: p.f = [q[::-1] for q in p.f]
    return add(p, w)
BOLT = [(.020, .085), (-.050, -.010), (-.008, -.006), (-.028, -.090), (.052, .020), (.010, .014), (.045, .085)]
def person(J): rig = make_rig(J); rig.sheet_w = 460; parts, add = kit(J); return rig, parts, add
STAND = dict(foot_L=(.02, -.04, 0, 0, 12), foot_R=(-.02, .03, 0, 0, -12))
def lids(t, at_, a_=64): return (a_ * max(gauss(t - a, .022) for a in at_), 0, 0)

# ================================================================ GRIM: the old electrician
def shop_grim():
    PAL = {**BASE, 'flesh': ('#eebc9a', MATTE), 'lidc': ('#d99a80', MATTE), 'hair': ('#f1eef8', MATTE), 'hair2': ('#c3bfdd', MATTE), 'brass': ('#d9a441', GLOSS), 'strap': ('#5a3a2e', MATTE), 'iris': ('#2f8fd0', MATTE), 'suit': ('#2c5fb8', MATTE), 'suit2': ('#234a92', MATTE), 'shirt': ('#f0dfc0', MATTE), 'stripe': ('#d9573f', MATTE), 'glove': ('#e8662c', MATTE), 'glove2': ('#b94a20', MATTE), 'bolt': ('#ffe14a', GLOW), 'bulb': ('#fff3a6', GLOW), 'pencil': ('#f0b429', MATTE), 'pearl': ('#fbf4f2', GLOSS)}
    J = joints((.085, 0, .80), (.095, -.02, .44), (.098, .02, .095), (.105, -.14, .03), (.150, .015, 1.185), (.285, .045, .985), (.410, -.02, .820), (0, 0, .83), (0, 0, .93), (0, 0, 1.03), (0, -.015, 1.255), (0, -.045, 1.33), (0, -.05, 1.62), extra={'Lids': ((0, -.128, 1.475), (0, -.228, 1.475), 'Head'), 'Hair': ((0, .0, 1.56), (0, .10, 1.80), 'Head')})
    rig, parts, add = person(J); BW = body_w(J, .05, .03)
    T = Torso([(.72, .155, .115, .125, 0, 2.2), (.82, .150, .115, .118, 0, 2.2), (.95, .128, .105, .098, 0, 2.2), (1.08, .142, .108, .110, .004, 2.3), (1.17, .150, .092, .112, .008, 2.3), (1.225, .120, .066, .088, .006, 2.2), (1.26, .062, .052, .058, -.010, 2), (1.30, .046, .044, .046, -.028, 2), (1.38, .042, .042, .044, -.040, 2)])
    ztorso(add, J, T, [.72, .80, .88, .96, 1.02, 1.08, 1.13, 1.17, 1.20, 1.225, 1.245, 1.26, 1.30, 1.38], 20, lambda j, i: 'flesh' if j >= 11 else 'shirt' if j >= 10 else 'suit' if j < 4 else 'stripe' if j % 2 else 'shirt', w=BW)
    # dungarees: bib, straps, a bolt, a pocket with tools
    bib = [[on(T, math.radians(a), z, .010) for a in np.linspace(-46 + 10 * k, 46 - 10 * k, 9)] for k, z in enumerate((.96, 1.03, 1.10, 1.155))]; add(thicken(grid(np.array(bib), 'suit', wrap=False, caps=(False, False), closed=False), .012, keep=lambda k: False), BW)
    for s in (1, -1): ribbon(add, [on(T, s * math.radians(a) % tau, z, .014) for a, z in ((18, 1.13), (28, 1.18), (48, 1.222), (95, 1.232), (135, 1.20), (155, 1.10), (165, .98))], (1, 0, 0), (.017,) * 7, 'suit2', BW, .010); add(ball(on(T, s * math.radians(18) % tau, 1.135, .024), (.014, .008, .014), 'brass', 6, 4), BW)
    badge(add, T, 0, 1.055, .018, [(x * .60, z * .60) for x, z in BOLT], 'bolt', BW); add(tube([(0, 0, .885, .150, .118), (0, 0, .930, .140, .112)], 20, 3, 'strap', round_=(.0, .0)), BW); add(box((0, -.118, .907), (.050, .014, .042), 'brass', bevel=.006), BW)
    zlegs(add, J, [(.92, .140, .108, .108, 0, 2.2), (.74, .158, .112, .122, 0, 2.2)], (.078, .066, .068, .072), .74, 'suit', K=6, m=3, prow=4, rows=(.3, .7, .95, 1.15, 1.5, 1.9))
    for S_ in 'LR':
        sleeve(add, J, S_, (.056, .054, .048, .044, .040, .034, .030), lambda j, i: 'shirt' if j % 2 else 'stripe', 9, tt=(-.05, .06, .18, .30, .42, .54, .66, .78, .90, 1.0, 1.1, 1.22, 1.36, 1.6, 1.97)); zshoe(add, J, S_, 1.0, 'shoe', 8, 1.15)
        a, d = V(*J['Hand_' + S_][0]), norm(V(*J['Hand_' + S_][0]) - V(*J['LowerArm_' + S_][0])); add(shell(a - d * .125, a + d * .006, [(0, .054, .054), (.10, .060, .060), (.16, .055, .055), (1, .034, .034)], lambda j, i: 'glove2' if j == 0 else 'glove', 14, 2, (0, 1, 0)), 'Hand_' + S_); phand(add, J, S_, 1.22, 'glove', 'grip', 1.12, 460)
    # head
    b = (0, -.055, 1.325); H = .285; FB, at = phead(add, b, H, [(0, .05, .27, .02), (.05, .13, .335, .10), (.16, .205, .335, .20), (.30, .262, .325, .30), (.45, .300, .33, .37), (.62, .325, .345, .41), (.78, .305, .32, .40), (.92, .19, .20, .26), (1, .05, .05, .08)], eye=(.17, .53), cheek=.045, rows=14)
    n0 = at(0, .36); add(tube([(0, n0[1] + .010, 1.325 + .52 * H, .012, .012), (0, n0[1] - .016, 1.325 + .45 * H, .015, .016), (0, n0[1] - .044, 1.325 + .385 * H, .021, .020), (0, n0[1] - .030, 1.325 + .345 * H, .019, .012)], 12, 9, 'flesh', side=(1, 0, 0), round_=(.3, .6)), 'Head')
    smile(add, FB, at, b, H, .215, .150, .085, .045, 1, True)
    for s in (1, -1):   # goggles pushed close: the lenses make her eyes huge
        c = V(s * .056, at(.17, .53)[1] + .006, 1.475); eyeball(add, c, .0495, 'iris', (-.10 * s, .02), .50 if s > 0 else .42, .24 if s > 0 else .19, lid='lidc', open_=52)
        q = np.linspace(0, tau, 19); add(tube([(c[0] + math.cos(a) * .0545, c[1] - .020, c[2] + math.sin(a) * .0545, .013, .022) for a in q], 6, 19, 'brass', side=(1, 0, .01), round_=(0, 0)), 'Head'); add(ball((s * .195 * H * 1.62, b[1] + .015, 1.325 + .47 * H), (.014, .026, .036), 'flesh', 9, 6), 'Head')
        add(tube([(c[0] + s * .058, c[1] - .008, c[2], .006, .017), (s * .108, -.075, c[2] + .004, .006, .017), (s * .108, .0, c[2] + .012, .006, .017), (s * .060, .062, c[2] + .018, .006, .017), (0, .078, c[2] + .020, .006, .017)], 4, 7, 'strap', side=(1, 0, 0), round_=(0, 0)), 'Head')
        add(tube([(s * .022, c[1] - .030, c[2] + .094 + .004 * s, .006, .008), (s * .058, c[1] - .036, c[2] + .092 + .006 * s, .007, .010), (s * .100, c[1] - .008, c[2] + .062 + .006 * s, .003, .004)], 6, 5, 'hair', side=(0, 1, 0), round_=(.5, .5)), 'Head')
    for k in np.linspace(-68, 68, 8): add(ball(on(T, math.radians(k), 1.232 - .020 * math.cos(math.radians(k * 1.2)), .010), .0115, 'pearl', 5, 4), BW)   # pearls and little lightning ear-rings: a lady after all
    for s in (1, -1):
        e = V(s * .100, b[1] + .004, 1.325 + .34 * H); add(ball(e, (.010, .010, .022), 'bolt', 6, 4), 'Head')
    add(cyl((-.012, n0[1] - .012, 1.475), (.012, n0[1] - .012, 1.475), .010, 'brass', 8), 'Head')
    hc = V(0, -.035, 1.325 + .60 * H); add(ball(hc + V(0, .018, .010), (.098, .108, .110), 'hair2', 12, 7), 'Head'); HWT = chain('Head', [(hc + V(0, 0, .03), (0, .5, 1), .06, 'Hair')]); rnd = np.random.RandomState(4)   # hair that has met high voltage
    for az, el, l in [(a + 11 * (k % 2), e, l) for k, (e, cnt, l) in enumerate(((-18, 7, .13), (12, 9, .155), (38, 8, .17), (64, 6, .175), (86, 2, .18))) for a in (np.linspace(62, 298, cnt) if e < 50 else np.linspace(0, 360, cnt, endpoint=False))]:
        a, e = math.radians(az + rnd.uniform(-9, 9)), math.radians(el + rnd.uniform(-7, 7)); d = V(math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)); l *= rnd.uniform(.82, 1.2); o = hc + d * .080; sd = norm(np.cross(d, (.2, .1, 1))); w = norm(np.cross(d, sd)); k = rnd.choice((-1, 1)); P = lambda t, z: o + d * l * t + (sd * z * k + w * z * .5) * .028
        add(tube([(*P(0, 0), .034, .026), (*P(.32, 1), .032, .024), (*P(.62, -.7), .020, .016), (*P(1, .9), .002, .002)], 5, 4, 'hair', side=sd, round_=(0, 0)), HWT).ao = .7
    o = hc + V(-.07, -.01, .085); add(cyl(o, o + V(-.10, -.035, .085), .0085, 'pencil', 6), HWT); add(cyl(o + V(-.10, -.035, .085), o + V(-.112, -.039, .095), .009, 'stripe', 6), HWT)
    g = lambda S_, *p: [add(to_hand(J, S_, tilt(q), 1.2), 'Hand_' + S_) for q in p]; r = lambda k, z, n=12: (lambda c0: shell(c0 + V(0, k[0][0], 0), c0 + V(0, k[-1][0], 0), [((a - k[0][0]) / (k[-1][0] - k[0][0]), x, x) for a, x in k], z, n, 2))(V(.078, 0, .034))
    g('L', r([(-.055, .012), (-.05, .020), (.045, .021), (.055, .026), (.075, .026), (.080, .022)], 'brass', 10), r([(.078, .020), (.10, .026), (.13, .046), (.165, .058), (.20, .054), (.225, .034), (.236, .010)], 'bulb', 12))
    g('R', r([(-.060, .010), (-.055, .019), (.035, .021), (.050, .014)], 'stripe', 10), r([(.045, .0065), (.165, .0065)], 'steel', 8), box((.078, .175, .034), (.018, .030, .006), 'steel', bevel=.002))
    rig.eyes = add.lids; body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2)
    def idle(t):
        b, q = S(t), S(2 * t); return dict(hips=V(.012 * b, 0, -.030 + .004 * q), Hips=(2, 2 * b, 4), Spine=(6 + q, -2 * b, 2), Chest=(8 + 1.5 * q, -3 * b, 3 + 3 * b), Neck=(-6, 3 * b, 4 * b), Head=(-8 + 3 * q, 8 * S(t + .1), 10 * S(t - .05)), **STAND, hand_L=(.300, -.265, 1.185 + .012 * q), pole_L=(1, .5, -.6), blade_L=(.18 + .06 * q, -.15, 1), hand_R=(-.250, -.275, 1.150 + .010 * C(2 * t)), pole_R=(-1, .6, -.4), blade_R=(.30, -.62, .62 + .10 * b), Lids=lids(t, (.22, .30, .74), 98), Hair=(4 * q, 3 * S(t + .2), 0))
    rig.clip('Idle', 2.4, idle, True); I = flat(idle(0))
    rig.clip('Greet', 1.6, keyed([(0, I), (.16, dict(Spine=(12, 0, 0), Chest=(12, 0, 0), Head=(4, -6, 0), hand_L=(.28, -.26, 1.10), Hair=(-8, 0, 0))), (.36, dict(hips=(0, -.01, .0), Spine=(0, 0, -3), Chest=(0, 0, -6), Neck=(-4, 0, 4), Head=(-10, 14, 6), hand_L=(.440, -.130, 1.500), pole_L=(1, .3, -.8), blade_L=(.25, -.1, 1), hand_R=(-.30, -.24, 1.13), Hair=(14, 0, 0))), (.48, dict(Head=(-6, 8, 4), blade_L=(-.35, -.1, 1), Lids=(0, 0, 0), Hair=(-6, 5, 0))), (.52, dict(Lids=(98, 0, 0))), (.57, dict(Lids=(0, 0, 0))), (.60, dict(blade_L=(.40, -.1, 1), Head=(-8, 15, 6), Hair=(5, -5, 0))), (.72, dict(blade_L=(-.25, -.1, 1), Head=(-6, 9, 4), Hair=(0, 0, 0))), (1, I)]), False)
    return rig, [body], 1.80, (0, -.05, 1.49)

# ================================================================ ZHAR: blacksmith and cook
def shop_zhar():
    PAL = {**BASE, 'flesh': ('#d99a72', MATTE), 'lidc': ('#c07f5c', MATTE), 'beard': ('#a8451f', MATTE), 'beard2': ('#c9602a', MATTE), 'iris': ('#6b4a24', MATTE), 'shirt': ('#efe3cf', MATTE), 'apron': ('#6a3f2c', MATTE), 'apron2': ('#4b2b22', MATTE), 'cloth': ('#c8322e', MATTE), 'spot': ('#f3e3c8', MATTE), 'pants': ('#3a3450', MATTE), 'iron': ('#34364a', GLOSS), 'brass': ('#e0a63e', GLOSS), 'fire': ('#ff7a1f', GLOW), 'fire2': ('#ffd84a', GLOW)}
    J = joints((.135, 0, .90), (.150, -.03, .50), (.155, .02, .11), (.165, -.17, .03), (.300, .02, 1.500), (.470, .05, 1.215), (.590, -.04, .975), (0, 0, .95), (0, 0, 1.08), (0, 0, 1.24), (0, -.01, 1.585), (0, -.035, 1.665), (0, -.03, 1.95), hand=.20, extra={'Lids': ((0, -.122, 1.812), (0, -.222, 1.812), 'Head'), 'Beard': ((0, -.13, 1.64), (0, -.22, 1.38), 'Head')})
    rig, parts, add = person(J); rig.sheet_w = 560; BW = body_w(J, .08, .04)
    T = Torso([(.80, .296, .262, .222, 0, 2.2), (.95, .290, .272, .218, 0, 2.15), (1.10, .295, .305, .210, 0, 2.1), (1.25, .305, .285, .215, .004, 2.15), (1.40, .315, .235, .215, .010, 2.3), (1.50, .290, .180, .190, .014, 2.3), (1.56, .200, .130, .140, .010, 2.2), (1.60, .118, .100, .110, .004, 2), (1.72, .100, .092, .100, -.02, 2)])
    ztorso(add, J, T, [.84, .93, 1.02, 1.11, 1.20, 1.29, 1.37, 1.44, 1.50, 1.545, 1.575, 1.60, 1.65, 1.72], 20, lambda j, i: 'flesh' if j >= 11 else 'shirt', w=BW)
    ap = [[on(T, math.radians(a), z, .014 + o) for a in np.linspace(-w, w, 13)] for z, w, o in ((.62, 62, .03), (.72, 66, .02), (.84, 72, .008), (.95, 76, 0), (1.05, 74, 0), (1.16, 60, 0), (1.27, 46, 0), (1.38, 36, 0), (1.44, 32, 0))]; ap[0] = [V(p[0], p[1], .60 + .02 * math.sin(i * 1.9)) for i, p in enumerate(ap[0])]
    add(thicken(grid(np.array(ap), lambda j, i: 'apron2' if j == 7 or i in (0, 11) else 'apron', wrap=False, caps=(False, False), closed=False), .014, keep=lambda k: False), BW)
    for s in (1, -1): ribbon(add, [on(T, s * math.radians(a) % tau, z, .018) for a, z in ((26, 1.42), (34, 1.50), (52, 1.558), (110, 1.572), (160, 1.560), (180, 1.548))], (1, 0, 0), (.020,) * 6, 'apron2', BW, .012); ribbon(add, [on(T, s * math.radians(a) % tau, z, .014) for a, z in [(q, 1.035) for q in range(74, 181, 15)] + [(180, 1.035)]], (0, 0, 1), (.018,) * 9, 'apron2', BW, .012)
    fl = [(0, .115), (.030, .060), (.046, .075), (.066, .015), (.058, -.045), (.030, -.080), (0, -.088), (-.030, -.080), (-.058, -.045), (-.066, .010), (-.044, .045), (-.024, .030)]; badge(add, T, 0, 1.215, .018, fl, 'fire', BW); badge(add, T, 0, 1.180, .023, [(x * .50, z * .52) for x, z in fl], 'fire2', BW)
    zlegs(add, J, [(1.0, .250, .230, .195, 0, 2.2), (.82, .270, .190, .195, 0, 2.2)], (.130, .105, .105, .098), .82, 'pants', K=6, m=3, prow=4, rows=(.3, .7, .95, 1.15, 1.5, 1.9))
    for S_ in 'LR':
        sleeve(add, J, S_, (.112, .110, .098, .090, .094, .080, .050), lambda j, i: 'shirt' if j < 7 else 'flesh', 11, tt=(-.08, .06, .22, .40, .56, .72, .86, 1.0, 1.14, 1.32, 1.6, 1.97)); u = lambda t: pt(J, 'UpperArm_' + S_, t); add(shell(u(.66), u(.80), [(0, .088, .088), (.2, .106, .106), (.8, .106, .106), (1, .088, .088)], 'shirt', 14, 2, (0, 1, 0)), 'UpperArm_' + S_); zshoe(add, J, S_, 1.35, 'shoe', 8, 1.15)
    phand(add, J, 'R', 1.55, 'flesh', 'grip', 1.18, 540); phand(add, J, 'L', 1.55, 'flesh', 'relax', 1.2, 560, .7, 2.2)
    b = (0, -.050, 1.640); H = .310; FB, at = phead(add, b, H, [(0, .10, .28, .05), (.06, .20, .34, .16), (.18, .27, .355, .27), (.32, .305, .35, .34), (.48, .320, .35, .37), (.64, .320, .345, .38), (.80, .285, .30, .35), (.93, .165, .175, .21), (1, .05, .05, .07)], blush='#c4603f', eye=(.155, .545), cheek=.05, socket=.03)
    n0 = at(0, .42); add(tube([(0, n0[1] + .012, b[2] + .57 * H, .018, .014), (0, n0[1] - .012, b[2] + .50 * H, .021, .020), (0, n0[1] - .032, b[2] + .425 * H, .034, .028), (0, n0[1] - .012, b[2] + .385 * H, .028, .014)], 10, 7, 'flesh', side=(1, 0, 0), round_=(.3, .6)), 'Head')
    smile(add, FB, at, b, H, .225, .125, .055, .040)
    for s in (1, -1):
        c = at(.155, .545) * V(s, 1, 1) + V(0, .016, 0); c[2] = 1.812; eyeball(add, c, .0335, 'iris', (-.06 * s, 0), .60, .33, lid='lidc', open_=32); add(ball((s * .325 * H, b[1] + .020, b[2] + .47 * H), (.020, .032, .044), 'flesh', 10, 6), 'Head')
        w = at(.15, .66); add(tube([(s * .024, at(.06, .72)[1] - .010, b[2] + .728 * H, .009, .010), (s * .054, w[1] - .016, b[2] + .732 * H, .012, .015), (s * .092, at(.28, .64)[1] - .006, b[2] + .650 * H, .005, .006)], 6, 6, 'beard', side=(0, 1, 0), round_=(.6, .6)), 'Head')   # brows high on the inside: kind, never angry
        m = at(.03, .345); add(tube([(s * .006, m[1] - .020, m[2] + .002, .022, .018), (s * .045, m[1] - .022, m[2] - .010, .025, .020), (s * .085, m[1] + .008, m[2] - .026, .018, .016), (s * .118, m[1] + .030, m[2] - .006, .003, .003)], 7, 7, 'beard2', side=(0, 0, 1), round_=(.5, .3)), 'Head')
    BD = chain('Head', [((0, -.12, 1.63), (0, -.15, -1), .06, 'Beard')])   # beard in thick locks, two of them in brass rings
    for k, (x, l, r0, dy) in enumerate(((-.098, .15, .034, .055), (-.075, .22, .040, .022), (-.040, .285, .044, .004), (0, .32, .048, -.006), (.040, .285, .044, .004), (.075, .22, .040, .022), (.098, .15, .034, .055))):
        y0 = b[1] - .335 * H + dy + .012; z0 = b[2] + (.13 + 1.6 * abs(x)) * H; add(tube([(x, y0 + .010, z0, r0 * .7, r0 * .6), (x * 1.08, y0 - .022, z0 - l * .25, r0, r0 * .85), (x * 1.0, y0 - .034, z0 - l * .55, r0 * .92, r0 * .8), (x * .72 + .010 * math.sin(k * 2.2), y0 - .036, z0 - l * .82, r0 * .60, r0 * .55), (x * .55 + .016 * math.sin(k * 2.2), y0 - .024, z0 - l, .004, .004)], 7, 6, 'beard' if k % 2 else 'beard2', side=(1, 0, 0), round_=(.5, 0)), BD)
        if k in (2, 4): add(tube([(x * .80, y0 - .036, z0 - l * .71, .036, .033), (x * .76, y0 - .036, z0 - l * .80, .034, .031)], 10, 2, 'brass', side=(1, 0, 0), round_=(.15, .15)), BD)
    for s in (1, -1): add(tube([(s * .318 * H, b[1] - .035, b[2] + .60 * H, .010, .020), (s * .318 * H, b[1] - .042, b[2] + .42 * H, .015, .030), (s * .290 * H, b[1] - .055, b[2] + .24 * H, .022, .036), (s * .235 * H, b[1] - .070, b[2] + .10 * H, .020, .030)], 6, 5, 'beard', side=(1, 0, 0), round_=(.4, .3)), 'Head')
    # red bandana with a knot at the back
    th = np.linspace(0, tau, 18, endpoint=False); kr = lambda u, o: interp([(.64, .320, .345, .38), (.80, .290, .32, .35), (.93, .175, .19, .21), (1, .05, .05, .07)], u)[0] + o
    add(grid(np.array([[(lambda q: (q[0] * H, b[1] + q[1] * H, b[2] + (u + .10 * max(0, math.cos(t)) * (u < .8) + .04 * max(0, math.cos(t)) * (.8 < u < .9)) * H))(spt(t, *kr(max(u, .64), o), 0, 2.15)) for t in th] for u, o in ((.66, .004), (.665, .030), (.75, .036), (.755, .022), (.84, .026), (.93, .026), (1.0, .020), (1.03, -.02))]), lambda j, i: 'spot' if j == 2 else 'cloth'), 'Head').ao = .6
    k = V(0, b[1] + .40 * H, b[2] + .66 * H); add(ball(k, (.026, .022, .022), 'cloth', 9, 6), 'Head')
    for s in (1, -1): add(tube([(*k, .016, .008), (s * .038, k[1] + .035, k[2] - .035, .026, .008), (s * .055, k[1] + .040, k[2] - .105, .020, .004)], 7, 6, 'cloth', side=(1, 0, 0), round_=(0, 0)), 'Head')
    # frying pan with a live flame. Local axes: x = knuckles (down when the pan is level), y = along the handle
    c0 = V(.078, 0, .034); Q = []; Q.append(shell(c0 + V(0, -.075, 0), c0 + V(0, .13, 0), [(0, .011, .009), (.08, .016, .012), (.6, .014, .010), (1, .011, .008)], 'iron', 8, 2)); pc = c0 + V(0, .250, 0); up = V(-1, 0, 0)
    ang = np.linspace(0, tau, 16, endpoint=False); Q.append(grid(np.array([[pc + V(0, math.cos(a), math.sin(a)) * r + up * h for a in ang] for r, h in ((.095, -.016), (.108, -.013), (.128, .022), (.122, .024), (.102, -.004), (.02, -.005))]), 'iron'))
    for i, (r, a, h, w) in enumerate(((.0, 0, .150, .034), (.050, .4, .105, .026), (.054, 1.9, .120, .027), (.052, 3.3, .095, .025), (.055, 4.7, .115, .026))): o = pc + V(0, math.cos(a), math.sin(a)) * r - up * .004; l = V(0, math.sin(i * 2.1), math.cos(i * 1.7)) * .014; Q.append(tube([(*o, w * .7, w * .7), (*(o + up * h * .28), w, w), (*(o + up * h * .62 + l), w * .55, w * .55), (*(o + up * h - l * .5), .002, .002)], 6, 6, 'fire2' if i == 0 else 'fire', side=(0, 1, 0), round_=(.2, 0)))
    for q in Q: add(to_hand(J, 'R', tilt(q), 1.5), 'Hand_R')
    rig.bend = 80; rig.eyes = add.lids; body = finish_mesh(parts, PAL, rig, False, ao=.45, ao_dist=.25, seed=2)
    def idle(t):
        b = S(t); return dict(hips=V(.014 * b, 0, -.012 + .004 * C(2 * t)), Hips=(-1, 1.5 * b, 3), Spine=(-1 + 1.2 * b, -1.5 * b, 0), Chest=(1 - 2.0 * b, -1 * b, 2), Neck=(2, 0, 0), Head=(4 + 2 * S(t + .15), 3 * S(t - .1), -5 + 4 * S(t + .1)), **STAND, hand_L=(.340, -.300, 1.115 + .008 * b), pole_L=(1, .5, -.2), blade_L=(.1, -.35, .9), hand_R=(-.360, -.290, 1.200 + .012 * S(t + .25)), pole_R=(-1, .35, .15), blade_R=(.16, -.98, .06 + .05 * S(t + .3)), knuck_R=(0, -.2, -3), Lids=lids(t, (.35, .82)), Beard=(3 * S(t - .15), 2 * S(t), 0))
    rig.clip('Idle', 3.0, idle, True); I = flat(idle(0))
    rig.clip('Greet', 1.6, keyed([(0, I), (.30, dict(Spine=(-2, 0, 2), Chest=(-3, 0, 5), Head=(-4, -8, 6), hand_L=(.480, -.170, 1.640), pole_L=(1, .3, -.7), blade_L=(-.95, .10, .30), knuck_L=(0, 0, 3), hand_R=(-.360, -.290, 1.225))), (.42, dict(hand_L=(.530, -.170, 1.620))), (.54, dict(hand_L=(.440, -.180, 1.650), Head=(4, -8, 6))), (.60, dict(Lids=(64, 0, 0))), (.66, dict(hand_L=(.525, -.170, 1.620), Head=(10, -4, 4), Beard=(6, 0, 0), Lids=(62, 0, 0))), (.74, dict(Lids=(0, 0, 0))), (1, {**I, 'knuck_L': (0, 0, 0)})]), False)
    return rig, [body], 1.98, (0, -.05, 1.75)

# ================================================================ MISYATS: the astronomer
def shop_misyats():
    PAL = {**BASE, 'flesh': ('#a9b8ea', MATTE), 'lidc': ('#7f8ed0', MATTE), 'white': ('#fdf6dc', MATTE), 'iris': ('#f2b23c', MATTE), 'coat': ('#2f2a72', MATTE), 'coat2': ('#463fa0', MATTE), 'lining': ('#8a5fd0', MATTE), 'trim': ('#e7c258', GLOSS), 'moon': ('#ffe9a0', GLOW), 'moon2': ('#f3cf6a', MATTE), 'star': ('#fff1b8', GLOW), 'cap': ('#221e50', MATTE), 'mouth': ('#4a3f86', MATTE), 'vest': ('#5a53b8', MATTE)}
    J = joints((.090, 0, .98), (.098, -.02, .54), (.102, .02, .10), (.11, -.15, .03), (.190, .015, 1.520), (.330, .045, 1.225), (.450, -.03, .965), (0, 0, 1.01), (0, 0, 1.14), (0, 0, 1.28), (0, 0, 1.60), (0, -.015, 1.71), (0, -.02, 2.05), hand=.20, extra={'Lids': ((0, -.094, 1.895), (0, -.194, 1.895), 'Head'), 'Hat': ((0, -.01, 2.02), (0, .05, 2.40), 'Head')})
    rig, parts, add = person(J); BW = body_w(J, .06, .04)
    T = Torso([(.14, .300, .270, .290, 0, 2.1), (.50, .245, .215, .235, 0, 2.1), (.90, .185, .155, .170, 0, 2.15), (1.12, .150, .122, .125, 0, 2.2), (1.32, .175, .128, .135, .004, 2.3), (1.46, .188, .108, .130, .010, 2.3), (1.54, .150, .082, .105, .010, 2.2), (1.585, .074, .062, .070, .006, 2), (1.62, .050, .048, .052, 0, 2), (1.76, .046, .046, .050, -.012, 2)])
    CW = chain('Hips', [((0, 0, 1.10), (0, 0, 1), .07, 'Spine'), (J['Chest'][0], (0, 0, 1), .06, 'Chest'), (J['Neck'][0], (0, 0, 1), .03, 'Neck'), (J['Head'][0], (0, 0, 1), .03, 'Head')]); wv = lambda t, z: .022 * math.sin(t * 9) * float(sstep(.95, .2, z))
    def dots(z, p, n, c): return mix(c, hexc('#5b54c4'), (.55 * sstep(1.0, .15, p[:, 2]))[:, None]) if z == 'coat' else None
    ztorso(add, J, T, [.14, .30, .50, .70, .88, 1.02, 1.12, 1.22, 1.32, 1.41, 1.48, 1.54, 1.575, 1.60, 1.66, 1.76], 28, lambda j, i: 'flesh' if j >= 13 else 'trim' if j == 0 else 'vest' if min(i, 27 - i) < 3 and j >= 1 else 'coat', w=CW, off=wv).paint(dots)
    for s in (1, -1): ribbon(add, [on(T, s * math.radians(a) % tau, z, .012 + wv(math.radians(a), z)) for a, z in ((36, .22), (36, .50), (36, .80), (37, 1.02), (38, 1.20), (38, 1.40), (42, 1.50))], (1, 0, 0), (.013,) * 7, 'trim', CW, .010)
    add(tube([(0, 0, 1.095, .166, .139), (0, 0, 1.140, .164, .137)], 26, 3, 'trim', round_=(0, 0)), CW)
    rnd = np.random.RandomState(7)   # the night sky on the coat
    for a, z, r in ((62, .42, .046), (95, .68, .034), (70, .92, .026), (54, 1.42, .030), (50, 1.22, .024), (100, 1.36, .022), (84, 1.20, .018), (130, .50, .040), (150, .86, .036), (180, 1.30, .060), (150, 1.42, .024), (130, 1.18, .028), (172, .62, .050), (110, .32, .026), (168, 1.06, .024)):
        for s in ((1, -1) if a < 180 else (1,)): A = math.radians(a + (0 if s > 0 else 9)); zz = z + (0 if s > 0 else .06); badge(add, T, (s * A) % tau, zz, .006 + wv(A, zz), star(r, .42, 5 if r > .03 else 4, .2 * s), 'star', CW)
    for s in (1, -1):   # tall collar with a violet lining
        g = np.array([[(s * x, y, z) for x, y, z in r] for r in (((.050, -.088, 1.545), (.112, -.055, 1.560), (.128, .030, 1.575), (.070, .092, 1.585), (0, .104, 1.588)), ((.085, -.118, 1.640), (.165, -.070, 1.690), (.172, .050, 1.730), (.095, .135, 1.755), (0, .152, 1.760)), ((.115, -.130, 1.700), (.196, -.078, 1.790), (.198, .070, 1.850), (.110, .165, 1.870), (0, .185, 1.865)))]); p = grid(g, 'coat', wrap=False, caps=(False, False), closed=False)
        if (vnormals(p.v, p.f) * (p.v * V(1, 1, 0))).sum() < 0: p.f = [q[::-1] for q in p.f]
        add(thicken(p, .012, rim='trim', inner='lining'), 'Chest')
    for S_ in 'LR':
        sleeve(add, J, S_, (.064, .060, .054, .050, .050, .052, .056), 'coat', 12, tt=(-.05, .08, .22, .4, .6, .8, .92, 1.0, 1.08, 1.2, 1.4)); a, w = V(*J['LowerArm_' + S_][0]), V(*J['Hand_' + S_][0]); d = norm(w - a); L_ = np.linalg.norm(w - a); g = 1 if S_ == 'L' else -1; zshoe(add, J, S_, 1.0, 'cap', 8)
        add(tube([(*(a + d * L_ * t + V(0, o, 0)), r, r2) for t, r, r2, o in ((.36, .050, .050, 0), (.60, .064, .062, .004), (.82, .096, .080, .016), (.97, .130, .098, .030))], 16, 6, 'coat', side=(0, 1, 0), round_=(0, 0)), 'LowerArm_' + S_); add(tube([(*(a + d * L_ * t + V(0, o, 0)), r, r2) for t, r, r2, o in ((.93, .124, .094, .0275), (.985, .136, .104, .031))], 16, 2, 'trim', side=(0, 1, 0), round_=(0, 0)), 'LowerArm_' + S_); parts[-1].z[-16:] = ['lining'] * 16
        add(tube([(*(a + d * L_ * t), .026, .026) for t in (.80, 1.04)], 10, 3, 'flesh', side=(0, 1, 0), round_=(0, 0)), 'Hand_' + S_); phand(add, J, S_, 1.34, 'flesh', 'relax', .86, 640, .45, 2.6)
    b = (0, -.030, 1.690); H = .365; FB, at = phead(add, b, H, [(0, .035, .20, .01), (.05, .075, .245, .06), (.16, .125, .255, .14), (.30, .180, .255, .22), (.45, .222, .262, .27), (.60, .240, .270, .295), (.76, .225, .245, .285), (.91, .135, .150, .185), (1, .04, .04, .06)], blush='#7d74d8', eye=(.112, .555), cheek=.022, socket=.018)
    n0 = at(0, .40); add(tube([(0, n0[1] + .010, b[2] + .555 * H, .008, .010), (0, n0[1] - .010, b[2] + .47 * H, .010, .012), (0, n0[1] - .024, b[2] + .385 * H, .014, .012), (0, n0[1] - .008, b[2] + .355 * H, .010, .007)], 10, 8, 'flesh', side=(1, 0, 0), round_=(.3, .6)), 'Head')
    smile(add, FB, at, b, H, .215, .088, .012, .036)
    for s in (1, -1):
        c = at(.112, .555) * V(s, 1, 1) + V(0, .018, 0); c[2] = 1.895; eyeball(add, c, .0340, 'iris', (-.05 * s, -.02), .66, .30, lid='lidc', open_=22); q = b[2] + .47 * H
        add(tube([(s * .205 * H, b[1] + .008, q - .030, .012, .012), (s * .250 * H, b[1] + .018, q + .005, .012, .024), (s * .330 * H, b[1] + .050, q + .055, .008, .016), (s * .400 * H, b[1] + .085, q + .105, .002, .003)], 8, 8, 'flesh', side=(1, 0, 0), round_=(.3, 0)), 'Head')   # long pointed ears
        add(tube([(s * .020, at(.05, .70)[1] - .004, b[2] + .705 * H, .004, .005), (s * .045, at(.12, .69)[1] - .006, b[2] + .708 * H, .006, .007), (s * .080, at(.20, .65)[1] - .002, b[2] + .655 * H, .002, .002)], 6, 7, 'cap', side=(0, 1, 0), round_=(.5, .5)), 'Head')
        for x, u, r in ((.125, .375, .0085), (.160, .405, .0055), (.105, .335, .0050)): p = at(x, u) * V(s, 1, 1); add(poly(p + V(0, -.0035, 0), star(r * 1.35, .5, 4), 'star'), 'Head')   # star freckles
    # skullcap and a crescent moon worn like a hat
    th = np.linspace(0, tau, 22, endpoint=False); kr = lambda u, o: interp([(.60, .240, .270, .295), (.76, .225, .245, .285), (.91, .135, .150, .185), (1, .04, .04, .06)], u)[0] + o
    add(grid(np.array([[(lambda q: (q[0] * H, b[1] + q[1] * H, b[2] + (u - .05 * math.cos(t) * -1 * (u < .8)) * H))(spt(t, *kr(max(u, .62), o), 0, 2.1)) for t in th] for u, o in ((.735, .002), (.74, .026), (.785, .030), (.79, .016), (.87, .018), (.95, .018), (1.02, -.01))]), lambda j, i: 'trim' if j in (1,) else 'cap'), 'Head').ao = .6
    cr = []; R0, c0 = .185, V(0, .0, 2.02 + .185 - .012)
    for a in np.linspace(-128, 128, 27): q = math.radians(a); k = max(.0, math.cos(math.pi / 2 * a / 129)) ** .8; r = R0 - .052 * k; cr.append((c0[0] + math.sin(q) * r, c0[1] + .01, c0[2] - math.cos(q) * r, .004 + .052 * k, .003 + .040 * k))
    cr = tube(cr, 12, 33, 'moon2', side=(0, 0, 1), round_=(0, 0)); tl = R3(6, -16, 0); cr.v = (cr.v - V(0, 0, 2.02)) @ tl.T + V(0, 0, 2.02); cc = tl @ (c0 - V(0, 0, 2.02)) + V(0, 0, 2.02); dc = [np.linalg.norm(cr.v[[16 * 12 + i, 16 * 12 + (i + 1) % 12]].mean(0) - cc) for i in range(12)]; lit = set(np.argsort(dc)[:4]); cr.z = ['moon' if k < 32 * 12 and k % 12 in lit else 'moon2' for k in range(len(cr.f))]; HT = chain('Head', [((0, 0, 2.03), (0, 0, 1), .02, 'Hat')]); add(cr, HT)
    st = cc + V(.0, .01, .045); add(cable([cc + tl @ V(0, 0, -.085), st], .003, 'trim', 4, 3), HT)
    for q in (star(.052, .45, 5),): v = np.array([(x, 0, z) for x, z in q]); m = len(q); add(Part(np.r_[[(0, -.016, 0), (0, .016, 0)], v] + st, [f for i in range(m) for f in ((0, 2 + i, 2 + (i + 1) % m), (1, 2 + (i + 1) % m, 2 + i))], 'star'), HT)
    # a little ringed moon rolling over the left palm
    d, t_, p_ = hand_axes(J, 'L'); o = V(*J['Hand_L'][0]) + d * .085 + p_ * .115; add(ball(o, .060, 'moon', 16, 10), 'Hand_L'); q = np.linspace(0, tau, 25); e1, e2 = norm(d + p_ * .30), norm(t_ + p_ * .15); add(thicken(grid(np.array([[o + (e1 * math.cos(a) + e2 * math.sin(a)) * r for a in q[:-1]] for r in (.076, .106)]), 'trim', caps=(False, False), closed=False), .006), 'Hand_L')
    rig.eyes = add.lids; body = finish_mesh(parts, PAL, rig, False, ao=.45, ao_dist=.25, seed=2)
    def idle(t):
        b = S(t); return dict(hips=V(.016 * b, 0, -.012), Hips=(0, 2 * b, 0), Spine=(1, -2 * b, -2), Chest=(2 + 1.2 * S(2 * t), -2.5 * b, -4 + 3 * b), Neck=(3, 2 * b, 3), Head=(5 + 2 * S(t + .2), 7 * S(t + .05), 8 + 5 * S(t - .1)), **STAND, hand_L=(.270, -.330, 1.330 + .018 * S(t + .1)), pole_L=(1, .5, -.5), blade_L=(.95, -.25, .10), hand_R=(-.200 + .02 * C(t), -.330, 1.440 + .015 * S(t + .4)), pole_R=(-1, .4, -.4), blade_R=(.30, -.35, .85), Lids=lids(t, (.28, .78)), Hat=(2 * S(t - .1), 3 * S(t - .15), 0))
    rig.clip('Idle', 3.0, idle, True); I = flat(idle(0))
    rig.clip('Greet', 1.8, keyed([(0, I), (.28, dict(Spine=(-2, 0, 0), Chest=(-3, 0, 4), Neck=(-2, 0, 0), Head=(-4, -6, 0), hand_L=(.420, -.250, 1.560), blade_L=(.95, -.1, -.1), hand_R=(-.330, -.270, 1.330))), (.52, dict(Hips=(6, 0, 0), Spine=(9, 0, 0), Chest=(9, 0, 6), Neck=(6, 0, 0), Head=(12, 0, 0), hand_L=(.470, -.230, 1.480), hand_R=(-.020, -.200, 1.400), pole_R=(-1, .1, -.3), blade_R=(.25, -.10, .95), Hat=(6, 0, 0), Lids=(0, 0, 0))), (.58, dict(Lids=(62, 0, 0))), (.66, dict(Head=(13, 0, 0), Lids=(62, 0, 0), Hat=(0, 0, 0))), (.74, dict(Lids=(0, 0, 0))), (1, I)]), False)
    return rig, [body], 2.42, (0, -.05, 1.90)

SHOPS = ['shop_grim', 'shop_zhar', 'shop_misyats']
def counter_view(name, rig, H, head):
    """The view the player gets: standing in front of a counter 1 m high."""
    me = box((0, -.62, .5), (2.4, .5, 1.0), 'x', bevel=.02); m = bpy.data.meshes.new('Counter'); m.from_pydata([tuple(v) for v in me.v], [], me.f); a = m.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); a.data.foreach_set('color_srgb', np.tile([.36, .24, .22, 1.0], len(m.loops)).astype('f')); m.materials.append(toon_mat()); o = bpy.data.objects.new('Counter', m); bpy.context.collection.objects.link(o)
    sheet(name + '_counter', [shot(TMP, (0, 0, .30 + .62 * H), 3.3, yw, 6, 26, (480, 480)) for nm, fr, yw in (('Idle', 0, 0), ('Idle', .35, 25), ('Idle', .75, -30), ('Greet', .3, 10), ('Greet', .42, 10), ('Greet', .55, 10), ('Greet', .66, -25), ('Greet', .9, 10))if rig.show(nm, fr) is None], 4); bpy.data.objects.remove(o)
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in SHOPS] or SHOPS:
        reset(); rig, obs, H, head = globals()[name](); assert np.linalg.norm(rig.b['Lids'][0][1:] - rig.eyes) < .003, ('move bone Lids to', rig.eyes); rig.ground(obs[0])
        finish(name, rig, obs, H, head, [('Idle', (0, .2, .4, .6, .8), 15), ('Greet', (0, .3, .45, .6, .8), 15), ('Greet', (0, .3, .45, .6, .8), 60)])
        if '--nopic' not in sys.argv: counter_view(name, rig, H, head)

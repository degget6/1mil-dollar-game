"""The last map: a lunar base nobody answers from. blender -b -P moon.py -- moon_walker moon_runner moon_brute moon_spitter moon_leaper moon_boss [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from park2 import *
BASE = {**BASE, 'white': ('#e4e0e4', MATTE), 'white2': ('#b3adc4', MATTE), 'ink': ('#3d3260', MATTE), 'ink2': ('#2a2246', MATTE), 'org': ('#f08a35', MATTE), 'org2': ('#b85a26', MATTE), 'cy': ('#6cf2ff', GLOW), 'steel': ('#a9aec8', GLOSS), 'iron': ('#565a7a', GLOSS), 'inner': ('#1d1834', MATTE), 'glass': ('#bdeaf5', GLOSS)}

def dust(z, p, n, c):
    """Moon dust climbing up from the boots and lying on whatever looks up."""
    k = .5 + .5 * np.sin(p[:, 0] * 29 + 2 * np.sin(p[:, 2] * 17)) * np.sin(p[:, 2] * 23 + p[:, 1] * 19); return mix(c, hexc('#8b83a4'), np.clip((.95 * sstep(.8, .05, p[:, 2]) + .30) * (.25 + k), 0, .75)[:, None])
def dome(c, r, a0, zone, inner, n=12, rows=4, t=.014, pitch=0.0, sc=(1, 1, 1)):
    """Round helmet open to the front: a0 = half angle of the opening."""
    q = np.linspace(0, tau, n, endpoint=False); R = R3(pitch); P = np.array([[V(*c) + R @ (V(math.sin(a) * math.sin(f), -math.cos(a), math.sin(a) * math.cos(f)) * r * V(*sc)) for f in q] for a in np.radians(np.linspace(a0, 180, rows + 1)[:-1])])
    p = grid(P, zone, caps=(False, True), closed=False)
    if (vnormals(p.v, p.f) * (p.v - V(*c))).sum() < 0: p.f = [f[::-1] for f in p.f]
    return thicken(p, t, inner=inner)
def on_dome(c, r, a, f, pitch=0.0, sc=(1, 1, 1)): a, f = math.radians(a), math.radians(f); return V(*c) + R3(pitch) @ (V(math.sin(a) * math.sin(f), -math.cos(a), math.sin(a) * math.cos(f)) * r * V(*sc))
def flat_part(v, f, zone, out):
    p = Part(v, f, zone, False)
    if vnormals(p.v, p.f).sum(0) @ V(*out) < 0: p.f = [q[::-1] for q in p.f]
    return p
def hit_(B, x, z, o=0): return V(x, float(B.ray_cast(Vector((x, -3, z)), Vector((0, 1, 0)))[0].y) - o, z)
def crack(surf, path, w, zone='cy', off=.006):
    """Glowing fissure: a tapering zigzag lying on surf (a BVH)."""
    path = [p for a, b in zip(path, path[1:]) for p in (V(*a), (V(*a) + V(*b)) / 2)] + [V(*path[-1])]; H = [surf.find_nearest(Vector(p)) for p in path]; P = [np.array(h[0]) for h in H]; N = [np.array(h[1]) for h in H]; v = []; m = len(P)
    for i in range(m):
        t = norm(P[min(i + 1, m - 1)] - P[max(i - 1, 0)]); s = norm(np.cross(N[i], t)); k = w * (.12 if i in (0, m - 1) else 1 if i % 4 < 2 else .72); v += [P[i] + N[i] * off - s * k, P[i] + N[i] * off + s * k]
    return flat_part(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(m - 1)], zone, sum(N))
def rock(a, b, keys, zone, n=5, seed=0, j=.16, side=(1, 0, 0)):
    """Chunk of moon rock from a to b, chipped at random; keys (t, r_side, r_other)."""
    p = shell(a, b, keys, zone, n, 2.0, side); rd = np.random.RandomState(seed); a, b = V(*a), V(*b); d = norm(b - a); q = p.v - a; r = q - np.outer(q @ d, d); p.v = p.v + r * rd.uniform(-j, j, len(p.v))[:, None] + d * rd.uniform(-j, j, len(p.v))[:, None] * np.mean([k[1] for k in keys]) * .5; return p

# ================================================================ walker: the shift that never flew home
def moon_walker():
    PAL = {**BASE, 'skin': ('#8fb58c', MATTE), 'eye': ('#a6ff5e', GLOW), 'glove': ('#e07c30', MATTE), 'boot': ('#4a3d70', MATTE), 'patch': ('#4f9fb0', MATTE)}
    J = joints((.105, 0, .92), (.118, -.022, .51), (.122, .02, .11), (.13, -.15, .03), (.215, .012, 1.40), (.385, .035, 1.19), (.530, -.005, 1.02), (0, 0, .97), (0, 0, 1.08), (0, 0, 1.23), (0, .012, 1.50), (0, -.012, 1.565), (0, 0, 1.80), extra={'Hose': ((.235, .16, 1.10), (.27, .10, .62), 'Chest')})
    rig, parts, add = zkit(J, 520); BW = body_w(J, .06, .03)
    T = Torso([(.84, .215, .17, .17, 0, 2.3), (.98, .215, .17, .165, 0, 2.3), (1.06, .195, .155, .15, 0, 2.3), (1.20, .235, .180, .16, 0, 2.4), (1.36, .245, .165, .16, .005, 2.5), (1.44, .210, .130, .14, .01, 2.4), (1.50, .150, .120, .12, 0, 2.1)])
    ztorso(add, J, T, [.88, .98, 1.03, 1.08, 1.20, 1.33, 1.43, 1.50], 12, lambda j, i: 'ink' if j == 2 else 'org' if j == 4 and i in (2, 3, 9, 10) else 'white', w=BW).paint(dust)
    add(shell((0, 0, 1.47), (0, -.005, 1.545), [(0, .165, .135), (.2, .185, .165), (.8, .185, .165), (1, .15, .13)], 'iron', 10, 2), 'Chest')   # neck ring
    zlegs(add, J, [(1.00, .205, .165, .160, 0, 2.2), (.86, .215, .15, .16, 0, 2.2)], (.108, .090, .092, .088), .86, lambda z: 'ink' if .44 < z < .555 else 'white', K=4, rows=(.2, .55, .88, 1.0, 1.12, 1.5, 1.95)).paint(dust)
    for S_ in 'LR':
        s = 1 if S_ == 'L' else -1; zarm(add, J, S_, (.092, .098, .080, .076, .082, .074, .062), lambda j, i: 'ink' if j in (4, 5) else 'org' if j == 2 else 'white', tt=(-.05, .15, .42, .62, .84, 1.0, 1.16, 1.5, 1.88)).paint(dust)
        a, e = V(*J['Hand_' + S_][0]), V(*J['LowerArm_' + S_][0]); d = norm(a - e); add(shell(a - d * .05, a + d * .015, [(0, .055, .055), (.1, .076, .076), (.9, .076, .076), (1, .05, .05)], 'iron', 6, 2, (0, 1, 0)), 'LowerArm_' + S_)
        zhand(add, J, S_, 1.25, 1.45, zone='glove', n=6, fn=3, curl=.8, splay=1.5); zshoe(add, J, S_, 1.36, 'boot', 7, 1.55); f = V(*J['Foot_' + S_][0]); k = V(*J['LowerLeg_' + S_][0]); add(shell(f, mix(f, k, .32), [(0, .09, .09), (.15, .112, .115), (.85, .118, .122), (1, .09, .09)], 'org', 7, 2), 'LowerLeg_' + S_)
    add(decal(bvh(parts[2]), .070, .165, lambda x: .775 - .2 * (x - .1), lambda x: .675 + .15 * (x - .1), 4, 3, 'patch', .010), 'UpperLeg_L')   # a patch on the thigh
    # chest box, one good hose, one torn
    c = V(0, -.205, 1.25); add(box(c, (.23, .09, .16), 'white2', bevel=.02), 'Chest'); add(poly(c + V(-.045, -.0465, .03), rrect(.045, .028, .01, 1), 'cy'), 'Chest'); add(poly(c + V(.055, -.0465, .035), rrect(.018, .018, .008, 1), 'org_g'), 'Chest'); PAL['org_g'] = ('#ff9a3c', GLOW); add(poly(c + V(0, -.0465, -.035), rrect(.08, .012, .005, 1), 'inner'), 'Chest')
    add(cable([(-.09, -.20, 1.32), (-.16, -.26, 1.40), (-.19, -.18, 1.50), (-.165, -.08, 1.525)], .020, 'ink2', 4, 6), 'Chest')
    add(cable([(.09, -.21, 1.20), (.15, -.29, 1.14), (.19, -.27, .98), (.16, -.25, .90)], .020, 'ink2', 4, 6), 'Chest'); add(shell((.165, -.253, .915), (.145, -.245, .865), [(0, .016, .016), (1, .034, .034)], 'org', 5, 2), 'Chest')
    HW2 = chain('Chest', [((.235, .16, 1.12), (0, 0, -1), .05, 'Hose')]); add(limb([(.17, .22, 1.20, .024, .024), (.235, .19, 1.14, .024, .024), (.262, .15, .98, .024, .024), (.255, .13, .82, .024, .024), (.285, .10, .70, .026, .026), (.295, .09, .665, .040, .040)], 6, 'ink2', (0, 1, 0)), HW2); add(ball((.298, .087, .655), (.026, .026, .030), 'cy', 5, 3), 'Hose')
    # life support pack: what the camera sees most
    b = V(0, .245, 1.25); add(box(b, (.38, .17, .46), 'white', bevel=.035), 'Chest').paint(dust); add(box(b + V(0, .015, .13), (.392, .165, .05), 'org'), 'Chest'); add(poly(b + V(-.07, .0865, .02), rrect(.075, .05, .012, 1), 'inner', True), 'Chest'); add(poly(b + V(-.07, .0885, .02), rrect(.055, .012, .005, 1), 'cy', True), 'Chest'); [add(poly(b + V(-.07, .0865, -.10 - .035 * i), rrect(.075, .010, .004, 1), 'ink', True), 'Chest') for i in (0, 1, 2)]
    add(cyl(b + V(.105, .10, -.21), b + V(.105, .10, .19), .072, 'org', 8, .45), 'Chest'); add(cyl(b + V(.105, .10, .18), b + V(.105, .10, .235), .028, 'iron', 6), 'Chest'); add(shell(b + V(.105, .10, -.06), b + V(.105, .10, .02), [(0, .076, .076), (1, .076, .076)], 'white', 8, 2), 'Chest')
    add(rod(b + V(-.14, 0, .22), b + V(-.17, .03, .52), .010, 'iron', 4), 'Chest'); add(rod(b + V(-.17, .03, .515), b + V(-.09, .05, .60), .008, 'iron', 4), 'Chest'); add(ball(b + V(-.085, .05, .605), .022, 'org_g', 5, 3), 'Chest')
    # the head and the broken bowl round it
    FB, at = zhead(add, (0, -.055, 1.560), .262, 1.0, jaw=.12, cols=(0, 15, 32, 58, 100, 180), us=(0, .08, .18, .27, .35, .43, .50, .57, .65, .80, .96), eyes=(.105, .085), smile=-.4, ball_n=7); H_ = rigid('Head')
    c, r = V(0, .0, 1.685), .215; add(dome(c, r, 58, 'white', 'inner', 12, 4), H_).paint(dust)
    add(tube([(*on_dome(c, r * .985, 57, f), .020, .020) for f in np.linspace(0, 360, 11)], 4, 11, 'org', side=(0, 1, 0), round_=(0, 0)), H_)
    for f0, f1, a, fm in ((-62, -28, 26, -38), (-28, 8, 33, -14), (30, 62, 40, 42), (120, 158, 36, 134), (196, 226, 42, 214), (252, 298, 34, 268)): add(flat_part([on_dome(c, r * .97, 55, f0), on_dome(c, r * .97, 55, f1), on_dome(c, r * .985, a, fm)], [(0, 1, 2)], 'glass', (0, -1, 0)), H_)   # what is left of the glass
    HB = bvh(parts[-7 - 1]); add(crack(HB, [on_dome(c, r, a, f) for a, f in ((60, -30), (78, -44), (96, -34), (116, -50), (136, -36))], .011, 'inner', .004), H_); add(crack(HB, [on_dome(c, r, a, f) for a, f in ((96, -34), (106, -14), (124, -8))], .009, 'inner', .004), H_)
    for s in (1, -1): add(cyl(c + V(s * .195, .02, 0), c + V(s * .245, .02, 0), .062, 'iron', 6), H_)
    add(box(c + V(.13, -.02, .205), (.075, .10, .055), 'iron', R3(0, 32, 0)), H_); q = c + V(.13, -.075, .205); add(poly(q, rrect(.026, .017, .006, 1), 'org_g', False, R3(0, 32, 0)), H_)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2)
    LP = [(0, -.36, .0, -12), (.26, .06, 0, 0), (.46, .36, .06, 30), (.62, .28, .24, 42), (.82, -.16, .26, 8), (.94, -.36, .09, -14), (1, -.36, 0, -12)]
    def move(t):   # one sixth of the weight: every step hangs in the air a moment too long
        y = C(t); return dict(hips=V(.05 * S(t + .02), 0, -.010 - .060 * C(2 * t - .10)), Hips=(4, 6 * S(t), -10 * y), Spine=(-2, -4 * S(t), 5 * y), Chest=(4, -5 * S(t), 8 * y), Neck=(2, 0, 0), Head=(-2, 9 * S(t - .12), 4 * S(t)), foot_L=foot(t, 1, 1, 1, .02, 10, LP), foot_R=foot(t + .5, 1, .9, 1, -.02, -14, LP),
            hand_L=(.42 + .02 * S(t), -.36 + .06 * y, 1.40 + .06 * C(2 * t - .25)), pole_L=(1, .5, -.6), Hand_L=(0, 0, 0), hand_R=(-.46, -.30 + .06 * y, 1.24 + .06 * C(2 * t - .35)), pole_R=(-1, .5, -.5), Hand_R=(0, 0, 0), Hose=(-10 + 22 * C(2 * t - .3), 10 * S(t - .1), 0))
    M = flat(move(0)); rig.clip('Move', 1.3, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(hips=(0, .06, -.04), Spine=(-10, 0, 0), Chest=(-14, 0, 0), Head=(8, 0, 0), foot_L=(.02, -.22, 0, 0, 10), foot_R=(-.02, .14, 0, 0, -14), hand_L=(.36, -.16, 1.80), hand_R=(-.36, -.14, 1.78), Hose=(10, 0, 0))), (.48, dict(hips=(0, -.16, -.12), Hips=(14, 0, 0), Spine=(16, 0, 0), Chest=(18, 0, 0), Neck=(-10, 0, 0), Head=(-20, 0, 0), foot_L=(.02, -.36, 0, 0, 8), hand_L=(.16, -.56, 1.26), hand_R=(-.16, -.56, 1.24), Hose=(-40, 0, 0))), (.64, dict(hand_L=(.10, -.50, 1.16), hand_R=(-.10, -.50, 1.14), Hose=(6, 0, 0))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .38, dict(hand_L=(.62, -.10, 1.62), pole_L=(1, .1, -.5), hand_R=(-.60, -.06, 1.26), pole_R=(-1, .1, .4), Hose=(-14, -30, 0))), False); return rig, [body], 1.90, (0, 0, 1.68)

# ================================================================ runner: a splinter of the moon that learnt to run
def moon_runner():
    PAL = {**BASE, 'rock': ('#594f82', MATTE), 'rock2': ('#7e76a6', MATTE), 'dustr': ('#a8a2bd', MATTE), 'core': ('#38c8e6', GLOW)}
    J = joints((.095, .04, .80), (.115, -.04, .45), (.115, .06, .13), (.12, -.13, .03), (.185, -.06, 1.20), (.340, .02, .84), (.420, -.06, .46), (0, .04, .84), (0, .06, .95), (0, .03, 1.08), (0, -.10, 1.27), (0, -.16, 1.32), (0, -.20, 1.56), hand=.17)
    rig, parts, add = zkit(J, 560); sd = [10]
    def R_(a, b, keys, zone, w, n=5, j=.16, side=(1, 0, 0)): sd[0] += 1; p = add(rock(a, b, keys, zone, n, sd[0], j, side), w); return p
    def vein(p, path, w, b, off=.007): add(crack(bvh(p), path, w, 'cy', off), b)
    # the light inside: seen wherever two stones do not quite meet
    add(limb([(0, .04, .78, .045, .045), (0, .06, .95, .040, .040), (0, .03, 1.08, .060, .055), (0, -.09, 1.26, .045, .045), (0, -.15, 1.36, .040, .040)], 5, 'core', (1, 0, 0)), body_w(J, .05, .03))
    ch = R_((0, .045, 1.02), (0, -.075, 1.285), [(0, .08, .075), (.25, .165, .125), (.70, .215, .150), (1, .10, .085)], 'rock', 'Chest', 8, .10); vein(ch, [(.02, -.3, 1.24), (-.03, -.3, 1.19), (.04, -.3, 1.14), (.0, -.3, 1.07)], .016, 'Chest'); vein(ch, [(.04, -.3, 1.14), (.10, -.25, 1.17), (.16, -.2, 1.15)], .012, 'Chest'); vein(ch, [(.03, .4, 1.28), (-.05, .4, 1.22), (.04, .4, 1.15), (-.02, .4, 1.08)], .020, 'Chest'); vein(ch, [(-.05, .4, 1.22), (-.13, .3, 1.24), (-.2, .2, 1.20)], .014, 'Chest')
    R_((0, .065, .895), (0, .05, 1.00), [(0, .07, .06), (.5, .115, .095), (1, .07, .06)], 'rock2', 'Spine', 6); R_((0, .03, .745), (0, .05, .875), [(0, .06, .06), (.45, .150, .115), (1, .09, .08)], 'rock', 'Hips', 7, .12)
    for x, y, z, dx, dy, dz, r in ((0, .13, 1.17, .0, .12, .25, .070), (.115, .08, 1.18, .10, .11, .19, .052), (-.105, .09, 1.19, -.07, .12, .15, .050), (.02, .13, 1.03, .02, .17, .06, .045)): R_((x, y, z), (x + dx, y + dy, z + dz), [(0, r, r), (.45, r * .85, r * .8), (1, r * .12, r * .12)], 'dustr' if x == 0 else 'rock2', 'Chest', 5, .14)   # a crest of splinters
    for S_, g in (('L', 1), ('R', -1)):
        P = lambda b, t=0: pt(J, b + S_, t); U, L_, H = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_; ax = (0, 1, 0)
        R_(P('UpperArm_', -.16), P('UpperArm_', .30), [(0, .04, .04), (.35, .105, .095), (1, .05, .05)], 'rock2', U, 6, .14, ax); q = R_(P('UpperArm_', .34), P('UpperArm_', .96), [(0, .035, .035), (.4, .055, .050), (1, .036, .036)], 'rock', U, 5, .14, ax)
        add(rod(P('UpperArm_', 0), P('UpperArm_', 1), .028, 'core', 4), U); add(ball(P('LowerArm_'), .038, 'core', 5, 3), L_); add(rod(P('LowerArm_', 0), P('LowerArm_', 1), .024, 'core', 4), L_)
        q = R_(P('LowerArm_', .08), P('LowerArm_', .92), [(0, .035, .035), (.45, .070, .062), (.8, .080, .068), (1, .045, .045)], 'rock' if g > 0 else 'rock2', L_, 6, .14, ax); vein(q, [P('LowerArm_', t) + V(g * x, y, 0) for t, x, y in ((.2, .2, .03), (.4, .2, -.03), (.6, .2, .03), (.82, .2, -.01))], .013, L_); a, e = P('LowerArm_', .55), P('LowerArm_', .3); R_(a + V(0, .05, 0), e + V(g * .05, .17, .03), [(0, .035, .035), (1, .005, .005)], 'dustr', L_, 4, .1)
        w = P('Hand_'); d, t, p = hand_axes(J, S_); R_(w + d * .0, w + d * .11, [(0, .028, .026), (.6, .062, .042), (1, .040, .030)], 'rock2', H, 5, .12, ax)
        for k, o, l in ((0, .046, .15), (1, .0, .18), (2, -.046, .14)): b = w + d * .09 + t * o; add(limb([(*b, .024, .020), (*(b + d * l * .55 + t * o * .45 - p * .010), .022, .018), (*(b + d * l + t * o * .3 + p * .035), .004, .004)], 4, 'dustr', ax), H)
        b = w + d * .03 + t * .05; add(limb([(*b, .020, .018), (*(b + d * .06 + t * .04 + p * .02), .018, .016), (*(b + d * .115 + t * .035 + p * .05), .003, .003)], 4, 'dustr', ax), H)
        U, L_, F_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_, 'Foot_' + S_; q = R_(P('UpperLeg_', -.05), P('UpperLeg_', .92), [(0, .05, .05), (.30, .100, .100), (.7, .070, .072), (1, .040, .040)], 'rock' if g < 0 else 'rock2', U, 6, .13); vein(q, [P('UpperLeg_', t) + V(g * x, y, 0) for t, x, y in ((.15, .15, .10), (.35, .15, .03), (.52, .15, .10), (.75, .15, .04))], .014, U)
        add(ball(P('LowerLeg_'), .044, 'core', 5, 3), L_); R_(P('LowerLeg_', -.10) + V(0, -.045, 0), P('LowerLeg_', .16) + V(0, -.05, 0), [(0, .025, .02), (.5, .052, .040), (1, .02, .02)], 'dustr', L_, 5, .12); q = R_(P('LowerLeg_', .12), P('LowerLeg_', .95), [(0, .040, .040), (.3, .066, .070), (.75, .046, .048), (1, .034, .034)], 'rock', L_, 5, .14); vein(q, [P('LowerLeg_', t) + V(0, .2, 0) + V(x, 0, 0) for t, x in ((.2, .02), (.4, -.02), (.6, .02), (.8, 0))], .013, L_)
        f = P('Foot_'); add(ball(f, .036, 'core', 5, 3), F_); q = R_(f + V(0, .075, -.055), f + V(g * .012, -.17, -.088), [(0, .035, .035), (.35, .058, .055), (.75, .062, .036), (1, .030, .015)], 'rock2', F_, 6, .10); q.v[:, 2] = np.maximum(q.v[:, 2], 0)
        for o in (-.035, .030): add(limb([(f[0] + o, -.09 + f[1], .030, .024, .024), (f[0] + o * 1.6, f[1] - .235, .010, .004, .008)], 4, 'dustr', (1, 0, 0)), F_)
    # a head like a chisel: two burning slits and a crooked cut for a mouth
    b = V(0, -.17, 1.31); W = [(0, .055, .16, .02), (.10, .085, .185, .07), (.28, .110, .175, .11), (.46, .122, .150, .125), (.58, .132, .185, .13), (.70, .115, .150, .135), (.90, .075, .085, .13), (1, .025, .03, .08)]; q = np.linspace(0, tau, 8, endpoint=False); q = q - .18 * np.sin(q)
    rd = np.random.RandomState(4); h = grid(np.array([[(math.sin(a) * w * (1 + .10 * rd.uniform(-1, 1)), b[1] - math.cos(a) * (f if math.cos(a) > 0 else k), b[2] + u * .27 + .014 * rd.uniform(-1, 1)) for a in q] for u, w, f, k in W]), 'rock2'); h.ao = .5; add(h, 'Head'); FB = bvh(h); at = lambda x, z: V(x, float(FB.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0].y), z)
    for g in (1, -1):
        z0 = b[2] + .128; v = [at(g * x, z0 + z) + V(0, -.010, 0) for x, z in ((.018, -.012), (.050, -.024), (.098, .004), (.094, .034), (.050, .014))]; add(flat_part(v, [(0, 1, 2, 3, 4)], 'cy', (0, -1, 0)), 'Head')
        R_((.075, -.16, 1.49), (.10, .10, 1.69), [(0, .062, .055), (.4, .046, .042), (1, .005, .005)], 'dustr', 'Head', 5, .12) if g > 0 else R_((-.10, -.10, 1.40), (-.20, .10, 1.47), [(0, .050, .045), (.4, .036, .034), (1, .005, .005)], 'rock', 'Head', 5, .12)
    add(crack(FB, [at(x, b[2] + z) for x, z in ((-.075, .066), (-.045, .040), (-.018, .060), (.012, .036), (.040, .058), (.078, .042))], .013, 'cy', .008), 'Head'); add(crack(FB, [at(x, b[2] + z) for x, z in ((.0, .235), (.020, .205), (-.004, .185), (.012, .165))], .010, 'cy', .007), 'Head'); vein(h, [(.03, .3, 1.55), (-.02, .3, 1.49), (.03, .3, 1.43), (0, .3, 1.36)], .015, 'Head')
    body = finish_mesh(parts, PAL, rig, False, ao=.40, seed=2, sharp=22); RT = [(0, -.36, .02, -8), (.12, -.08, 0, 0), (.32, .40, .08, 48), (.45, .46, .24, 74), (.62, .06, .32, 40), (.80, -.44, .30, -10), (.92, -.52, .14, -16), (1, -.36, .02, -8)]
    def move(t):   # four long strikes a second, the claws all but touch the ground
        y = C(t); P = dict(hips=V(0, -.04, -.085 - .055 * C(2 * t - .24)), Hips=(16, 5 * S(t), -14 * y), Spine=(8, 0, 8 * y), Chest=(8 + 5 * C(2 * t), 5 * S(t), 16 * y), Neck=(-10, 0, -4 * y), Head=(-16, 8 * S(t), -6 * y), foot_L=foot(t, .95, tab=RT, x=.02), foot_R=foot(t + .5, .95, tab=RT, x=-.02))
        a = lambda u: (-.42 - .42 * C(u), .50 + .26 * max(0, S(u)) ** 1.5 + .16 * max(0, -C(u))); (l, lz), (r, rz) = a(t + .5), a(t); return world(rig, P, hand_L=(.36, l, lz), pole_L=(1, .9, .1), hand_R=(-.36, r, rz), pole_R=(-1, .9, .1), **{}) | dict(Hand_L=(-22 - 22 * C(t + .5), 0, 0), Hand_R=(-22 - 22 * C(t), 0, 0))
    M = flat(move(0)); rig.clip('Move', .5, move, True)
    U1 = world(rig, dict(hips=(0, .06, -.06), Hips=(0, 0, -8), Spine=(-6, 0, -8), Chest=(-14, 0, -14), Neck=(4, 0, 8), Head=(4, 0, 14), foot_L=(.03, -.22, 0, 0, 12), foot_R=(-.03, .22, 0, 0, -14)), hand_R=(-.42, -.06, 1.80), pole_R=(-1, .5, .1), hand_L=(.42, -.46, 1.05), pole_L=(1, .6, .2))
    U2 = world(rig, dict(hips=(0, -.22, -.16), Hips=(18, 0, 10), Spine=(14, 0, 10), Chest=(12, 0, 18), Neck=(-12, 0, -10), Head=(-20, 0, -16), foot_L=(.03, -.40, 0, 0, 8), foot_R=(-.03, .30, .06, 34, -12)), hand_R=(.06, -.98, .84), pole_R=(-1, .5, .2), hand_L=(.52, .20, .95), pole_L=(1, .8, .2))
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(U1, Hand_R=(0, 0, 0), Hand_L=(0, 0, 0))), (.38, dict(hips=(0, .09, -.07))), (.52, dict(U2, Hand_R=(-20, 0, 0))), (.68, dict(hips=(0, -.22, -.18))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .19, dict(hand_L=(.72, -.10, 1.30), pole_L=(1, .1, -.5), hand_R=(-.70, .02, 1.0), pole_R=(-1, .1, .4), Hand_L=(0, 0, 0), Hand_R=(0, 0, 0))), False); return rig, [body], 1.62, (0, -.1, 1.44)

# ================================================================ brute: the digger that was told to dig and never told to stop
def about(d, deg): return dmap(Matrix.Rotation(math.radians(deg), 3, Vector(d)))
def moon_brute():
    PAL = {**BASE, 'eye': ('#a6ff5e', GLOW), 'lamp': ('#ffb04a', GLOW), 'haz': ('#f2b53a', MATTE), 'rock': ('#594f82', MATTE), 'rock2': ('#7e76a6', MATTE)}
    J = joints((.22, 0, .92), (.245, -.06, .54), (.25, .03, .17), (.26, -.22, .04), (.56, .02, 1.80), (.76, .08, 1.40), (.82, -.04, 1.03), (0, 0, 1.00), (0, 0, 1.18), (0, 0, 1.36), (0, -.14, 1.96), (0, -.18, 2.03), (0, -.18, 2.40), hand=.25)
    w0 = V(*J['Hand_R'][0]); dr = norm(V(*J['Hand_R'][1]) - w0); J['Drill'] = (tuple(w0 + dr * .10), tuple(w0 + dr * .75), 'Hand_R')
    rig, parts, add = zkit(J, 620); BW = chain('Hips', [((0, 0, 1.14), (0, 0, 1), .08, 'Spine'), ((0, 0, 1.30), (0, 0, 1), .06, 'Chest')])
    T = Torso([(1.28, .24, .22, .20, 0, 3.6), (1.38, .36, .31, .27, 0, 4), (1.62, .46, .37, .34, 0, 4.4), (1.86, .47, .33, .34, 0, 4.4), (1.98, .38, .24, .30, .01, 4), (2.01, .28, .17, .24, .01, 3.6)])
    ztorso(add, J, T, [1.28, 1.38, 1.50, 1.62, 1.86, 1.98, 2.01], 12, lambda j, i: 'ink' if j == 0 else 'org' if j == 2 else 'white', w=rigid('Chest')).paint(dust)
    add(shell((0, 0, 1.00), (0, 0, 1.34), [(0, .18, .16), (.2, .23, .19), (.4, .17, .15), (.6, .23, .19), (.8, .17, .15), (1, .22, .18)], 'ink2', 8, 2.4), BW); add(shell((0, 0, .76), (0, 0, 1.06), [(0, .18, .17), (.25, .31, .23), (.8, .31, .23), (1, .22, .17)], 'ink', 8, 4), 'Hips'); add(box((0, -.235, .92), (.26, .06, .18), 'org'), 'Hips')
    TB = bvh(parts[0]); hit = lambda B, x, z, o: V(x, float(B.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0].y) - o, z)
    for i in range(-2, 3): x = i * .115; add(flat_part([hit(TB, x + a, z, .016) for a, z in ((-.075, 1.395), (-.015, 1.395), (.045, 1.480), (-.015, 1.480))], [(0, 1, 2, 3)], 'haz', (0, -1, 0)), 'Chest')   # warning stripes on the belly plate
    add(cyl((0, -.36, 1.74), (0, -.395, 1.74), .115, 'iron', 9, .25), 'Chest'); add(cyl((0, -.38, 1.74), (0, -.402, 1.74), .080, 'cy', 8, .2), 'Chest'); [add(box((0, -.406, 1.74 + z), (.18, .016, .016), 'iron'), 'Chest') for z in (-.035, .035)]   # the reactor behind its grille
    # ore hopper with the last load
    b = V(0, .42, 1.72); q = [V(sx * w, d, z) for z, w, d0, d1 in ((-.24, .24, -.08, .07), (.20, .40, -.10, .20)) for sx, d in ((-1, d0), (1, d0), (1, d1), (-1, d1))]; hp = Part([b + V(*x) for x in q], [(0, 1, 2, 3), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0), (4, 7, 6, 5)], ['org'] * 5 + ['inner']); add(hp, 'Chest').paint(dust)
    add(box(b + V(0, .055, .205), (.86, .34, .055), 'iron'), 'Chest'); add(box(b + V(0, .115, -.02), (.36, .055, .11), 'inner', R3(-16, 0, 0)), 'Chest'); [add(box(b + V(x, .140, -.022), (.075, .03, .055), 'lamp', R3(-16, 0, 0)), 'Chest') for x in (-.11, 0, .11)]
    for k, (x, y, z, r) in enumerate(((-.22, .05, .27, .17), (.02, .09, .30, .19), (.24, .03, .26, .16))): c = b + V(x, y, z); add(rock(c - V(0, 0, r), c + V(.02, 0, r * .75), [(0, r * .7, r * .6), (.45, r, r * .85), (1, r * .45, r * .4)], ('rock', 'rock2', 'rock')[k], 6, 30 + k, .18), 'Chest')
    for x, y, dx, dy, l, r in ((-.10, .10, -.14, .10, .34, .050), (.13, .12, .16, .06, .40, .058), (-.31, .05, -.18, 0, .24, .040)): c = b + V(x, y, .26); add(shell(c, c + V(dx, dy, l), [(0, r, r), (.7, r * .95, r * .95), (1, .004, .004)], 'cy', 5, 2), 'Chest')
    # the driver: a little fishbowl between the shoulders
    c, r = V(0, -.215, 2.165), .165; add(shell((0, -.15, 1.96), (0, -.185, 2.06), [(0, .15, .13), (.8, .15, .13), (1, .11, .10)], 'iron', 10, 2), 'Neck'); add(ball(c, r, 'white', 10, 7), 'Head').paint(dust); vz = add(decal(bvh(parts[-1]), -.132, .132, lambda x: c[2] + .062 - .9 * x * x, lambda x: c[2] - .062 + 1.2 * x * x, 9, 4, 'inner', .008, bulge=.006), 'Head'); FB = bvh(vz)
    for s, k in ((1, 1), (-1, .8)): add(flat_part([hit(FB, s * x, c[2] + z, .010) for x, z in ((.022, -.020 * k), (.074, -.026 * k), (.092, .018), (.060, .034 * k), (.026, .010))], [(0, 1, 2, 3, 4)], 'eye', (0, -1, 0)), 'Head')
    add(box(c + V(0, -.02, r + .02), (.13, .15, .07), 'org', bevel=.02), 'Head'); add(cyl(c + V(0, -.08, r + .025), c + V(0, -.125, r + .025), .046, 'lamp', 8, .25), 'Head')
    for s in (1, -1): add(tube([(s * .24, -.26, 1.95, .022, .022), (s * .25, -.42, 2.06, .022, .022), (s * .24, -.36, 2.30, .022, .022), (s * .23, -.05, 2.33, .022, .022), (s * .24, .10, 1.98, .022, .022)], 4, 5, 'haz', side=(1, 0, 0), round_=(0, 0)), 'Chest')
    add(cyl((-.245, -.36, 2.30), (.245, -.36, 2.30), .022, 'haz', 4), 'Chest')
    def side(S_, g):
        U, L_, H, F_ = 'UpperArm_' + S_, 'LowerArm_' + S_, 'Hand_' + S_, 'Foot_' + S_; P = lambda b_, t: pt(J, b_, t); s0 = P(U, 0); K = 1.0 if g < 0 else .84
        add(shell(s0 + V(-g * .13, 0, .05), s0 + V(g * .17, 0, .03), [(0, .16, .14), (.15, .22, .19), (.7, .21, .18), (1, .13, .11)], 'org' if g < 0 else 'white', 8, 3, (0, 1, 0)), U); add(rod(P(U, .1), P(U, 1), .085, 'ink2', 7), U); add(rod(P(U, .2) + V(0, -.11, 0), P(U, .95) + V(0, -.10, 0), .024, 'steel', 5), U)
        e = P(L_, 0); add(cyl(e - V(.11, 0, 0), e + V(.11, 0, 0), .115 * K, 'iron', 8), L_); w = P(H, 0); d, t, p = hand_axes(J, S_); R = np.c_[t, p, d]
        if g < 0:   # motor and drill
            add(shell(P(L_, .10), w + d * .02, [(0, .12, .13), (.15, .175, .185), (.9, .205, .215), (1, .17, .18)], 'white', 8, 4), L_).paint(dust); add(shell(w - d * .16, w - d * .06, [(0, .215, .225), (1, .222, .232)], 'org', 8, 4), L_); add(cyl(w + d * .0, w + d * .11, .175, 'iron', 10, .25), H)
            n, m = 9, 9; x, y = norm(np.cross(d, (0, 1, 0))), None; y = np.cross(d, x); G = []
            for j in range(m + 1): u = j / m; rr = .185 * (1 - u) ** .8 + .012; G.append([w + d * (.10 + .70 * u) + (x * math.cos(a) + y * math.sin(a)) * rr * (1.30 if (i + j) % 3 == 0 else .90) for i, a in enumerate(np.linspace(0, tau, n, endpoint=False) + .10 * j)])
            add(grid(np.array(G), lambda j, i: 'lamp' if j == m - 1 else 'steel' if (i + j) % 3 == 0 else 'iron'), 'Drill')
            add(cable([(-.40, .30, 1.60), (-.72, .36, 1.52), (-.90, .22, 1.34), (-.86, .10, 1.22)], .030, 'ink2', 5, 5), chain('Chest', [((-.62, .3, 1.5), (-1, 0, -.6), .12, U), (P(L_, 0) + V(0, .15, 0), (0, -.3, -1), .10, L_)]))
        else:   # three-fingered grab
            add(shell(P(L_, .10), w, [(0, .09, .10), (.15, .125, .135), (.85, .145, .155), (1, .11, .12)], 'white', 8, 4), L_).paint(dust); add(shell(P(L_, .52), P(L_, .72), [(0, .148, .158), (1, .153, .163)], 'org', 8, 4), L_); add(cyl(w - d * .03, w + d * .10, .125, 'iron', 8, .3), H); add(cyl(w + d * .08, w + d * .115, .070, 'cy', 7, .2), H)
            for a in (-90, 30, 150): o = t * math.cos(math.radians(a)) + p * math.sin(math.radians(a)); sd_ = norm(np.cross(d, o)); add(limb([(*(w + d * .04 + o * .09), .050, .045), (*(w + d * .16 + o * .20), .055, .040), (*(w + d * .30 + o * .18), .046, .034), (*(w + d * .41 + o * .055), .010, .012)], 5, lambda j, i: 'steel' if j == 2 else 'org', sd_, (.3, 0)), H)
        U, L_ = 'UpperLeg_' + S_, 'LowerLeg_' + S_; add(cyl(P(U, 0) - V(.09, 0, 0), P(U, 0) + V(.10, 0, 0), .130, 'iron', 8), U); add(shell(P(U, .1), P(U, 1), [(0, .11, .12), (.2, .130, .145), (1, .085, .095)], 'white', 8, 4), U).paint(dust)
        q = P(L_, 0); add(cyl(q - V(.105, 0, 0), q + V(.105, 0, 0), .10, 'iron', 8), L_); add(shell(P(L_, .1), P(L_, .97), [(0, .11, .12), (.2, .150, .160), (.85, .185, .195), (1, .14, .15)], 'org', 8, 4), L_).paint(dust)
        a = P(F_, 0); add(box((a[0] + g * .01, a[1] - .075, .085), (.35, .50, .17), 'ink', bevel=.045, taper=.84), F_); add(box((a[0] + g * .01, a[1] - .32, .055), (.31, .07, .10), 'iron'), F_)
    mirror2(side)
    body = finish_mesh(parts, PAL, rig, ao=.45, ao_dist=.35, seed=2)
    turn = lambda f, n: (lambda t: {**f(t), 'Drill': about(dr, 360 * n * t)})
    def move(t):
        y = C(t); return dict(hips=V(.08 * S(t + .02), 0, -.03 - .035 * C(2 * t - .16)), Hips=(3, 6 * S(t), -9 * y), Spine=(4, -5 * S(t), 5 * y), Chest=(5, -7 * S(t), 10 * y), Neck=(0, 0, -4 * y), Head=(-6, 4 * S(t), -6 * y), foot_L=foot(t, 1.2, 1, 1.35, .03, 12), foot_R=foot(t + .5, 1.2, 1, 1.35, -.03, -12),
            hand_L=(.86, -.24 + .24 * y, 1.16), pole_L=(1, .6, 0), Hand_L=(0, 0, 0), hand_R=(-.84, -.36 - .12 * y, 1.26 + .02 * S(2 * t)), pole_R=(-1, 1, -.1), Hand_R=(0, 0, 0))
    M = flat(move(0)); rig.clip('Move', 1.3, turn(move, 1), True); UP = dict(hips=(0, .14, .02), Hips=(-6, 0, -8), Spine=(-10, 0, -8), Chest=(-13, 0, -14), Neck=(8, 0, 8), Head=(6, 0, 10), foot_L=(.06, -.28, 0, 0, 12), foot_R=(-.06, .20, 0, 0, -14), hand_R=(-.66, -.14, 2.52), pole_R=(-1, .5, -.1), hand_L=(.82, -.46, 1.36), pole_L=(1, .5, -.2))
    HIT = world(rig, dict(hips=(0, -.20, -.24), Hips=(16, 0, 8), Spine=(16, 0, 8), Chest=(14, 0, 16), Neck=(-14, 0, -8), Head=(-16, 0, -12)), hand_R=(-.34, -1.46, .98), pole_R=(-1, .2, .8), hand_L=(.98, .10, 1.25), pole_L=(1, .5, .1))
    rig.clip('Attack', .7, turn(keyed([(0, M), (.22, UP), (.42, dict(hips=(0, .17, .03), Chest=(-17, 0, -16), hand_R=(-.66, -.06, 2.55))), (.60, dict(HIT, foot_L=(.06, -.46, 0, 0, 8))), (.70, dict(hips=(0, -.20, -.28))), (.78, dict(hips=(0, -.20, -.24))), (1, M)]), 3), False)
    rig.clip('Death', .8, turn(die(M, J, 1, .56, dict(hand_L=(1.10, -.10, 2.05), pole_L=(1, .2, 0), hand_R=(-1.12, -.08, 1.45), pole_R=(-1, .2, .4))), .5), False); return rig, [body], 2.45, (0, -.2, 2.16)

# ================================================================ spitter: the technician who listened to the sky until it answered
def moon_spitter():
    PAL = {**BASE, 'suit': ('#5a4a86', MATTE), 'dish': ('#dcd8e4', MATTE), 'plasma': ('#7fe9ff', GLOW), 'coil': ('#b48cff', GLOW), 'glove': ('#2f2848', MATTE)}
    J = joints((.090, 0, .86), (.100, -.022, .47), (.104, .02, .095), (.112, -.15, .03), (.180, .012, 1.30), (.330, .035, 1.09), (.460, -.005, .915), (0, 0, .90), (0, 0, 1.00), (0, 0, 1.14), (0, .012, 1.385), (0, .0, 1.45), (0, 0, 1.70), hand=.16)
    w0 = V(*J['Hand_R'][0]); dr = norm(V(*J['Hand_R'][1]) - w0); J['Blob'] = (tuple(w0 + dr * .30), tuple(w0 + dr * .42), 'Hand_R')
    rig, parts, add = zkit(J, 520); BW = body_w(J, .06, .03)
    T = Torso([(.78, .180, .135, .140, 0, 2.3), (.92, .172, .130, .130, 0, 2.3), (1.02, .150, .115, .108, 0, 2.3), (1.16, .180, .135, .120, 0, 2.4), (1.27, .198, .125, .128, .005, 2.5), (1.34, .170, .092, .105, .012, 2.4), (1.39, .085, .070, .075, .010, 2)])
    ztorso(add, J, T, [.80, .90, .95, 1.02, 1.14, 1.25, 1.335, 1.39], 12, lambda j, i: 'org' if j == 1 else 'suit' if j == 0 else 'suit' if i in (0, 11) else 'white', w=BW).paint(dust)
    for s in (1, -1): ribbon(add, [on(T, s * .62 % tau, 1.02, .010), on(T, s * .62 % tau, 1.16, .012), on(T, s * .66 % tau, 1.27, .012), (s * .125, .0, 1.365), on(T, (math.pi - s * .6) % tau, 1.27, .012)], (1, 0, 0), (.022,) * 5, 'org', BW, .010)
    for x, h, z in ((.14, .10, 'iron'), (-.13, .12, 'ink')): add(box((x, -.125, .85), (.085, .06, h), z, R3(0, 0, 25 * np.sign(x)), bevel=.012), 'Hips')
    zlegs(add, J, [(.92, .168, .124, .125, 0, 2.2), (.80, .178, .118, .130, 0, 2.2)], (.086, .068, .068, .066), .80, lambda z: 'org' if .30 < z < .365 else 'suit', K=4, rows=(.2, .55, .85, 1.0, 1.28, 1.48, 1.95)).paint(dust)
    for S_ in 'LR': zshoe(add, J, S_, 1.15, 'boot', 7, 1.45)
    PAL['boot'] = ('#2f2848', MATTE); zarm(add, J, 'L', (.068, .074, .060, .058, .062, .054, .042), lambda j, i: 'org' if j == 4 else 'white' if j < 4 else 'suit', tt=(-.05, .15, .5, .85, 1.02, 1.14, 1.5, 1.9)).paint(dust); zhand(add, J, 'L', 1.2, 1.2, zone='glove', n=5, fn=3)
    # right arm: sleeve, then the cannon bolted over the forearm
    e = V(*J['LowerArm_R'][0]); s0 = V(*J['UpperArm_R'][0]); add(limb([(*mix(s0, e, t), r, r) for t, r in ((-.05, .068), (.15, .074), (.55, .062), (1.02, .060))], 7, 'white', (0, 1, 0), (.5, .4)), arm_w(J, 'R', .013, .03, .02, .06)); P = lambda t: e + (w0 - e) * t
    add(shell(P(.05), w0 + dr * .02, [(0, .060, .060), (.10, .100, .100), (.55, .112, .112), (.6, .112, .112), (1, .095, .095)], lambda j, i: 'org' if j == 2 else 'white', 9, 2, (0, 1, 0)), 'LowerArm_R'); add(rod(w0 - dr * .02, w0 + dr * .24, .056, 'iron', 7), 'Hand_R')
    for k in (0, 1, 2): c = w0 + dr * (.055 + .062 * k); add(shell(c - dr * .016, c + dr * .016, [(0, .058, .058), (.3, .088, .088), (.7, .088, .088), (1, .058, .058)], 'coil', 8, 2, (0, 1, 0)), 'Hand_R'); parts[-1].keep = True
    add(shell(w0 + dr * .215, w0 + dr * .30, [(0, .060, .060), (.2, .098, .098), (1, .118, .118)], 'org', 9, 2, (0, 1, 0)), 'Hand_R'); add(shell(w0 + dr * .285, w0 + dr * .302, [(0, .10, .10), (1, .100, .100)], 'inner', 9, 2, (0, 1, 0)), 'Hand_R')
    bl = add(ball(w0 + dr * .37, .105, 'plasma', 8, 6), 'Blob'); bl.paint(lambda z, p, n, c: mix(hexc('#3fb4f0'), hexc('#e8feff'), np.clip(.5 + .5 * np.sin(p[:, 0] * 60 + 3 * np.sin(p[:, 2] * 45)) * np.sin(p[:, 1] * 55), 0, 1)[:, None]))
    for a in (0, 120, 240): x = norm(np.cross(dr, (0, 1, 0))); y = np.cross(dr, x); o = x * math.cos(math.radians(a)) + y * math.sin(math.radians(a)); add(limb([(*(w0 + dr * .27 + o * .10), .016, .012), (*(w0 + dr * .37 + o * .150), .014, .010), (*(w0 + dr * .46 + o * .105), .003, .003)], 4, 'iron', np.cross(dr, o)), 'Hand_R')   # three electrodes hold the charge
    # battery pack and its cable
    b = V(0, .205, 1.17); add(box(b, (.30, .13, .32), 'ink', bevel=.025), 'Chest'); [add(cyl(b + V(x, .06, -.11), b + V(x, .06, .13), .040, 'cy' if x else 'cy', 6, .3), 'Chest') for x in (-.09, 0, .09)]; [add(box(b + V(0, .062, z), (.29, .095, .035), 'org' if z > 0 else 'iron'), 'Chest') for z in (.10, -.09)]
    add(cable([(-.13, .22, 1.10), (-.27, .30, 1.02), (-.40, .22, .98), (-.40, .09, 1.02)], .020, 'inner', 5, 6), chain('Chest', [((-.24, .2, 1.05), (-1, 0, -.4), .06, 'UpperArm_R'), (e + V(0, .08, 0), (-.3, -.4, -1), .06, 'LowerArm_R')]))
    # the head: a dish that turned to look back at us
    H_ = rigid('Head'); add(cyl((0, .04, 1.36), (0, .165, 1.50), .042, 'iron', 7), chain('Chest', [((0, .08, 1.42), (0, 0, 1), .03, 'Head')])); c = V(0, .050, 1.575); R = R3(-14, 0, 0); n = 14; q = np.linspace(0, tau, n, endpoint=False); D = lambda r, y, a: c + R @ V(math.sin(a) * r, y, math.cos(a) * r)
    prof = [(.035, .060), (.13, .040), (.23, -.018), (.305, -.110)]; back = [(.312, -.108), (.24, .010), (.13, .075), (.06, .095)]
    add(grid(np.array([[D(r, y, a) for a in q] for r, y in prof + back]), lambda j, i: 'glow_in' if j == 0 else 'org' if j == 3 else 'white2' if j > 3 and i % 2 else 'dish'), H_); PAL['glow_in'] = ('#4a3f78', MATTE); ds = parts[-1]
    add(cyl(c + R @ V(0, .10, 0), c + R @ V(0, .155, 0), .075, 'iron', 8), H_); add(cyl(c + R @ V(0, .14, 0), c + R @ V(0, .165, 0), .045, 'cy', 7), H_); add(box(c + R @ V(0, .145, -.10), (.09, .08, .13), 'iron', R), H_)
    f = c + R @ V(0, -.235, -.02)   # the feed horn is its nose
    for a in (0, 120, 240): z = D(.29, -.095, math.radians(a)); add(rod(z, f, .008, 'iron', 3), H_)
    add(cyl(f + R @ V(0, .05, 0), f - R @ V(0, .02, 0), .040, 'org', 7, .3), H_); add(ball(f - R @ V(0, .025, 0), .026, 'coil', 6, 4), H_)
    dv = lambda x, z: c + R @ V(x, float(np.interp(math.hypot(x, z), [p[0] for p in prof], [p[1] for p in prof])) - .012, z)
    for s in (1, -1): add(flat_part([dv(s * x, z) for x, z in ((.045, .030), (.115, .010), (.185, .055), (.180, .120), (.110, .095))], [(0, 1, 2, 3, 4)], 'cy', (0, -1, 0)), H_)
    w = [(-.165, -.085), (-.120, -.135), (-.085, -.080), (-.045, -.165), (-.005, -.085), (.040, -.170), (.080, -.085), (.120, -.140), (.165, -.080)]; v = []   # the mouth is a signal
    for i, (x, z) in enumerate(w): k = .014 if 0 < i < 8 else .005; v += [dv(x, z - k), dv(x, z + k)]
    add(flat_part(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(8)], 'cy', (0, -1, 0)), H_)
    body = finish_mesh(parts, PAL, rig, False, ao=.40, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.05 * S(t + .02), 0, -.04 + .020 * C(2 * t - .1)), Hips=(-2, 7 * S(t), -8 * y), Spine=(-2, -5 * S(t), 5 * y), Chest=(2, -6 * S(t), 7 * y), Neck=(0, 0, 0), Head=(3 * S(2 * t), 9 * S(t - .1), 16 * S(t + .1)), foot_L=foot(t, .85, 1, 1.1, .01, 12), foot_R=foot(t + .5, .85, 1, .8, -.01, -16),
            hand_L=(.38, -.10 + .18 * y, .98), pole_L=(1, .6, -.3), Hand_L=(0, 0, 0), hand_R=(-.36, -.28 - .04 * y, 1.08 + .015 * S(2 * t)), pole_R=(-1, .9, -.3), Hand_R=(-8, 0, 0), scale_Blob=.85 + .15 * S(2 * t))
    M = flat(move(0)); rig.clip('Move', 1.1, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.30, dict(hips=(0, .09, -.08), Hips=(-4, 0, -12), Spine=(-6, 0, -10), Chest=(-6, 0, -18), Neck=(0, 0, 14), Head=(4, 0, 22), foot_L=(.03, -.20, 0, 0, 12), foot_R=(-.03, .18, 0, 0, -20), hand_R=(-.36, -.10, 1.20), pole_R=(-1, .8, -.1), Hand_R=(-14, 0, 0), hand_L=(.10, -.36, 1.14), scale_Blob=1.35)), (.44, dict(scale_Blob=1.5)), (.50, dict(hips=(0, -.08, -.08), Hips=(4, 0, 4), Spine=(5, 0, 4), Chest=(4, 0, 6), Neck=(0, 0, -6), Head=(-8, 0, -8), hand_R=(-.20, -.50, 1.30), Hand_R=(-6, 0, 0), scale_Blob=1.2)), (.54, dict(scale_Blob=0)), (.60, dict(hips=(0, .02, -.09), hand_R=(-.26, -.34, 1.42), Hand_R=(-20, 0, 0))), (.76, dict(scale_Blob=0)), (.97, dict(scale_Blob=.85)), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .30, dict(hand_L=(.56, -.06, 1.46), pole_L=(1, .1, -.5), hand_R=(-.52, -.06, 1.16), pole_R=(-1, .1, .4), Hand_R=(0, 0, 0), Head=(-20, 8, 20), scale_Blob=.001)), False); return rig, [body], 1.86, (0, 0, 1.58)

# ================================================================ leaper: test pilot of a pack that has no brakes
def moon_leaper():
    PAL = {**BASE, 'suit': ('#e8823a', MATTE), 'suit2': ('#b4562a', MATTE), 'visor': ('#1d1834', GLOSS), 'flame': ('#ffb347', GLOW), 'flame2': ('#fff0b0', GLOW), 'glove': ('#e4e0e4', MATTE), 'boot': ('#e4e0e4', MATTE)}
    J = joints((.095, 0, .86), (.112, -.05, .56), (.116, .02, .285), (.12, -.13, .21), (.180, .012, 1.255), (.325, .035, 1.06), (.450, -.005, .895), (0, 0, .90), (0, 0, .99), (0, 0, 1.10), (0, .012, 1.345), (0, -.005, 1.40), (0, 0, 1.75), hand=.15, extra={'Flame_L': ((.115, .235, .93), (.115, .235, .70), 'Chest'), 'Flame_R': ((-.115, .235, .93), (-.115, .235, .70), 'Chest')})
    rig, parts, add = zkit(J, 540); rig.scaled.update({'Flame_L': 1, 'Flame_R': 1}); BW = body_w(J, .06, .03)
    T = Torso([(.78, .155, .118, .125, 0, 2.3), (.90, .150, .115, .115, 0, 2.3), (.98, .132, .102, .100, 0, 2.3), (1.10, .165, .122, .112, 0, 2.4), (1.22, .200, .125, .125, .005, 2.5), (1.30, .172, .095, .105, .012, 2.4), (1.36, .085, .075, .078, .010, 2)])
    ztorso(add, J, T, [.80, .88, .93, .99, 1.09, 1.20, 1.295, 1.36], 12, lambda j, i: 'ink' if j == 1 else 'white' if j in (4, 5) and i in (0, 1, 10, 11) else 'suit', w=BW).paint(dust)
    for s in (1, -1): ribbon(add, [on(T, s * .35 % tau, .95, .010), on(T, s * .85 % tau, 1.10, .012), on(T, s * .85 % tau, 1.24, .012), (s * .120, .0, 1.325), on(T, (math.pi - s * .7) % tau, 1.24, .012)], (1, 0, .2), (.020,) * 5, 'ink2', BW, .010)
    add(cyl(on(T, 0, 1.05, -.01), on(T, 0, 1.05, .022), .042, 'cy', 7, .3), BW)
    zlegs(add, J, [(.92, .130, .095, .095, 0, 2.2), (.80, .152, .106, .108, 0, 2.2)], (.080, .062, .058, .050), .80, lambda z: 'ink' if .52 < z < .60 else 'suit', K=4, rows=(.2, .5, .84, 1.0, 1.16, 1.5, 1.9)).paint(dust)
    for S_, g in (('L', 1), ('R', -1)):
        zarm(add, J, S_, (.064, .070, .056, .054, .058, .052, .042), lambda j, i: 'ink' if j == 4 else 'white' if j == 2 else 'suit', tt=(-.05, .15, .35, .55, .85, 1.04, 1.5, 1.85)).paint(dust); zhand(add, J, S_, 1.2, 1.25, zone='glove', n=5, fn=3, curl=.5)
        f = V(*J['Foot_' + S_][0]); k = V(*J['LowerLeg_' + S_][0]); F_ = 'Foot_' + S_; zshoe(add, J, S_, 1.10, 'boot', 7, 1.45); parts[-1].move((0, 0, f[2] - .095)); add(shell(f + V(0, 0, -.01), mix(f, k, .72), [(0, .078, .080), (.8, .094, .098), (1, .074, .076)], lambda j, i: 'suit2' if j else 'white', 7, 2), 'LowerLeg_' + S_)
        c = V(f[0] + g * .005, f[1] - .05, 0); a = np.linspace(0, tau * 3, 17); add(tube([(c[0] + math.cos(q) * .068, c[1] + math.sin(q) * .068, .030 + .165 * i / 16, .013, .013) for i, q in enumerate(a)], 4, 17, 'steel', side=(0, 0, 1), round_=(0, 0)), F_); add(cyl(c, c + V(0, 0, .036), .115, 'ink', 8, .3), F_); add(cyl(c + V(0, 0, .180), c + V(0, 0, .215), .085, 'iron', 6, .3), F_)   # spring boots
        # one rocket on each side
        r = V(g * .115, .235, 0); add(rev([(.030, .945), (.068, .965), (.088, 1.02), (.092, 1.30), (.086, 1.34), (.060, 1.43), (.006, 1.50)], lambda j, i: 'org' if j >= 4 else 'ink' if j == 0 else 'white', 9, r[:2]), 'Chest'); add(rev([(.090, 1.10), (.096, 1.105), (.096, 1.155), (.090, 1.16)], 'org', 9, r[:2]), 'Chest'); add(rev([(.030, .965), (.048, .955), (.072, .905), (.04, .925)], 'iron', 8, r[:2]), 'Chest')
        fin = Part([r + V(*p) for p in ((g * .085, 0, 1.12), (g * .085, 0, .98), (g * .19, .02, .90), (g * .185, .02, .98))] + [r + V(*p) for p in ((g * .085, .022, 1.12), (g * .085, .022, .98), (g * .19, .028, .90), (g * .185, .028, .98))], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 3, 7, 4), (3, 2, 6, 7), (2, 1, 5, 6)], 'org'); add(fin, 'Chest')
        add(rev([(.030, .925), (.054, .880), (.044, .80), (.004, .66)], lambda j, i: 'flame', 7, r[:2]), 'Flame_' + S_).paint(lambda z, p, n, c: mix(hexc('#ff7a2e'), hexc('#ffe48a'), sstep(.70, .90, p[:, 2])[:, None]))
    add(box((0, .175, 1.14), (.16, .10, .22), 'iron'), 'Chest')
    # a helmet turned like the nose of a rocket
    H_ = rigid('Head'); hy = -.012; add(shell((0, hy + .01, 1.335), (0, hy, 1.395), [(0, .095, .095), (.3, .135, .135), (1, .130, .130)], 'iron', 10, 2), H_); R = R3(6, 0, 0); hc = V(0, hy, 1.38); ro = lambda p: (setattr(p, 'v', (p.v - hc) @ R.T + hc), p)[1]
    h = ro(rev([(.125, 1.385), (.160, 1.43), (.172, 1.50), (.160, 1.58), (.128, 1.665), (.084, 1.735), (.042, 1.785), (.004, 1.815)], lambda j, i: 'org' if j >= 4 else 'white', 12, (0, hy))); add(h, H_).paint(dust); FB = bvh(h)
    at = lambda x, z, o=.008: V(x, float(FB.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))[0].y) - o, z)
    add(decal(FB, -.135, .135, lambda x: 1.575 - .25 * abs(x) ** 1.2, lambda x: 1.445 + .10 * abs(x), 8, 3, 'visor', .008, bulge=.012), H_); VB = bvh(parts[-1])
    for s in (1, -1): add(flat_part([V(s * x, float((VB.ray_cast(Vector((s * x, -1, z)), Vector((0, 1, 0)))[0] or Vector((0, -.17, 0))).y) - .019, z) for x, z in ((.022, 1.492), (.066, 1.480), (.100, 1.508), (.094, 1.536), (.060, 1.522))], [(0, 1, 2, 3, 4)], 'cy', (0, -1, 0)), H_)
    for a in (90, 180, 270): o = V(math.sin(math.radians(a)), -math.cos(math.radians(a)), 0); sd = V(-o[1], o[0], 0) * .012; b = [V(0, hy, 0) + o * r + V(0, 0, z) for r, z in ((.155, 1.50), (.120, 1.66), (.215, 1.53), (.235, 1.42), (.165, 1.45))]; add(ro(Part([p + sd for p in b] + [p - sd for p in b], [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(i, i + 5, (i + 1) % 5 + 5, (i + 1) % 5) for i in range(5)], 'org')), H_)
    body = finish_mesh(parts, PAL, rig, False, ao=.42, seed=2); HZ = [(0, -.02), (.12, -.17), (.30, .03), (.45, .24), (.62, .34), (.80, .20), (.93, .02), (1, -.02)]; FT = [(0, -.20, 0, -6), (.14, -.02, 0, 0), (.30, .24, .02, 26), (.42, .26, .25, 46), (.62, -.02, .46, 26), (.80, -.24, .24, 2), (.94, -.24, .02, -8), (1, -.20, 0, -6)]; FL = [(0, .25), (.12, .3), (.30, 1.5), (.48, 1.2), (.70, .45), (1, .25)]
    def move(t):   # one long hop after another, on springs
        z = interp(HZ, t, True)[0, 0]; k = float(np.clip(z / .34, -.6, 1)); a = S(t); f = float(interp(FL, t, True)[0, 0]); return dict(hips=V(0, .02 * a, z), Hips=(12 - 10 * k, 0, 4 * a), Spine=(8 - 10 * k, 0, 0), Chest=(8 - 12 * k, 0, 4 * a), Neck=(-6, 0, 0), Head=(-12 + 12 * k, 0, -4 * a), foot_L=foot(t, 1, tab=FT, x=.03, yaw=10), foot_R=foot(t + .05, .9, tab=FT, x=-.03, yaw=-10),
            hand_L=(.50 + .10 * k, -.12 + .10 * k, 1.02 + .30 * k), pole_L=(1, .6, -.3), Hand_L=(0, 0, 0), hand_R=(-.50 - .10 * k, -.12 + .10 * k, 1.02 + .30 * k), pole_R=(-1, .6, -.3), Hand_R=(0, 0, 0), scale_Flame_L=f, scale_Flame_R=f)
    M = flat(move(0)); rig.clip('Move', .9, move, True); fl = lambda x: dict(scale_Flame_L=x, scale_Flame_R=x)
    rig.clip('Attack', .7, keyed([(0, M), (.16, dict(hips=(0, .04, -.26), Hips=(18, 0, 0), Spine=(14, 0, 0), Chest=(12, 0, 0), Head=(-26, 0, 0), foot_L=(.04, -.06, 0, 0, 14), foot_R=(-.04, .04, 0, 0, -14), hand_L=(.42, .26, .96), hand_R=(-.42, .26, .96), **fl(.4))), (.27, dict(hips=(0, 0, .10), foot_L=(.03, .02, .03, 20, 10), foot_R=(-.03, .06, .03, 24, -10), **fl(1.7))),
        (.42, dict(hips=(0, -.04, .62), Hips=(-4, 0, 0), Spine=(4, 0, 0), Chest=(-6, 0, 0), Head=(6, 0, 0), foot_L=(.06, -.18, .84, 10, 16), foot_R=(-.06, -.12, .84, 10, -16), hand_L=(.44, -.14, 1.60), hand_R=(-.44, -.14, 1.60), **fl(1.1))), (.52, dict(hips=(0, -.12, .46), Hips=(-8, 0, 0), foot_L=(.07, -.26, .47, -6, 14), foot_R=(-.07, -.22, .47, -6, -14), **fl(.3))),
        (.60, dict(hips=(0, -.08, -.24), Hips=(16, 0, 0), Spine=(12, 0, 0), Chest=(14, 0, 0), Head=(-22, 0, 0), foot_L=(.09, -.24, 0, 0, 16), foot_R=(-.09, -.20, 0, 0, -16), hand_L=(.62, -.10, 1.00), hand_R=(-.62, -.10, 1.00), **fl(.15))), (.74, dict(hips=(0, -.06, -.16))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .36, dict(hand_L=(.54, -.06, 1.42), pole_L=(1, .1, -.5), hand_R=(-.52, .0, 1.10), pole_R=(-1, .1, .4), **fl(.001)), fl(1.4)), False); return rig, [body], 1.82, (0, 0, 1.56)

# ================================================================ boss: Місячний Король, crowned by the crescent he broke off the sky
def crater(surf, p, r, out, rim='stone', floor='pit', n=8, up=0):
    """Low ringed crater sitting on surf where a ray from p along -out lands."""
    o = V(*out) / np.linalg.norm(out); h = surf.ray_cast(Vector(V(*p) + o * 2), Vector(-o)); nn = np.array(h[1]); c, m = np.array(h[0]), norm(nn * np.sign(nn @ o) + o * .4); x = norm(np.cross(m, (.2, .1, 1))); y = np.cross(m, x); q = np.linspace(0, tau, n, endpoint=False)
    P = np.array([[np.array(surf.find_nearest(Vector(c + (x * math.cos(a) + y * math.sin(a)) * r * k))[0]) + m * r * (e + up * (e > 0)) for a in q] for k, e in ((1.34, -.03), (1.04, .24), (.76, .10))]); g = grid(P, lambda j, i: rim if j == 0 else floor, caps=(False, True), closed=False)
    if vnormals(g.v, g.f).sum(0) @ m < 0: g.f = [f[::-1] for f in g.f]
    return g
def moon_boss():
    PAL = {**BASE, 'stone': ('#cfcadb', MATTE), 'stone2': ('#a49dbb', MATTE), 'pit': ('#6d6490', MATTE), 'night': ('#2c2260', MATTE), 'lining': ('#54408c', MATTE), 'silver': ('#dfe4f2', GLOSS), 'moon': ('#e4faff', GLOW), 'gold': ('#f0a040', GLOSS), 'face': ('#b9b3cf', MATTE), 'cloth': ('#46357c', MATTE), 'blade': ('#9fa8c8', GLOSS), 'star2': ('#ffc27a', GLOW), 'ember': ('#ff9a3c', GLOW)}
    J = joints((.30, 0, 1.72), (.35, -.06, .98), (.36, .05, .20), (.38, -.34, .05), (.70, .04, 2.94), (1.06, .10, 2.34), (1.42, -.12, 1.90), (0, 0, 1.80), (0, 0, 2.06), (0, .01, 2.38), (0, -.05, 3.10), (0, -.12, 3.22), (0, -.12, 3.85), hand=.36)
    for k, x in (('L', .72), ('M', 0), ('R', -.72)): J[f'Cape_{k}1'] = ((x * .75, .38, 2.98), (x, .56, 1.72), 'Chest'); J[f'Cape_{k}2'] = ((x, .56, 1.72), (x * 1.3, .74, .5), f'Cape_{k}1')
    rig, parts, add = zkit(J, 700); rig.bend = 80; BW = body_w(J, .12, .06)
    ST = lambda z, p, n, c: mix(c, hexc('#8f86ad'), np.clip(.75 * sstep(.1, .9, np.sin(p[:, 0] * 9 + 2 * np.sin(p[:, 2] * 6)) * np.sin(p[:, 2] * 8 + p[:, 1] * 9)) + .35 * sstep(1.4, .0, p[:, 2]), 0, .8)[:, None]) if z in ('stone', 'stone2', 'face') else c
    T = Torso([(1.62, .40, .30, .30, 0, 2.3), (1.84, .40, .29, .28, 0, 2.3), (2.06, .37, .27, .25, 0, 2.3), (2.36, .50, .37, .31, 0, 2.5), (2.68, .64, .43, .36, .01, 2.6), (2.90, .62, .33, .34, .03, 2.5), (3.03, .42, .22, .27, .03, 2.2), (3.10, .22, .18, .20, -.02, 2), (3.24, .17, .15, .17, -.06, 2)])
    n = 16; add(grid(np.array([[T(q, z + .10 * max(0, math.cos(q)) * (z == 2.20)) for q in np.linspace(0, tau, n, endpoint=False)] for z in (1.64, 1.84, 2.02, 2.20, 2.42, 2.66, 2.86, 3.00, 3.10, 3.24)]), lambda j, i: 'cloth' if j < 2 else 'ink2' if j == 2 or j >= 7 else 'stone'), BW).paint(ST); TB = bvh(parts[0])
    add(shell((0, 0, 1.86), (0, 0, 2.06), [(0, .40, .30), (.12, .435, .335), (.88, .435, .335), (1, .40, .30)], 'gold', 14, 2.3), 'Hips'); add(cyl((0, -.30, 1.96), (0, -.395, 1.96), .16, 'silver', 10, .25), 'Hips'); add(cyl((0, -.38, 1.96), (0, -.41, 1.96), .10, 'ember', 8, .3), 'Hips')
    for x, z, r in ((.36, 2.72, .105), (.17, 2.42, .055), (.44, 2.48, .05), (-.40, 2.52, .10), (-.22, 2.74, .05)): add(crater(TB, (x, 0, z), r, (x * .9, -1, .1)), 'Chest').paint(ST)
    F = lambda x, z: hit_(TB, x, z)
    for path, w in (([(-.06, 2.86), (.03, 2.72), (-.05, 2.60), (.04, 2.46), (-.02, 2.32)], .036), ([(-.05, 2.60), (-.18, 2.64), (-.28, 2.61), (-.44, 2.70)], .026), ([(.04, 2.46), (.16, 2.54), (.30, 2.56)], .024)): add(crack(TB, [F(x, z) for x, z in path], w, 'cy', .014), 'Chest')
    # legs: cloth, greaves of moon rock, heavy sabatons
    zlegs(add, J, [(1.84, .37, .27, .26, 0, 2.2), (1.52, .39, .25, .27, 0, 2.2)], (.185, .135, .13, .12), 1.50, 'cloth', K=6, m=3, prow=3, rows=(.2, .5, .8, 1.0, 1.3))
    def side(S_, g):
        k, f, h = (V(*J[b + S_][0]) for b in ('LowerLeg_', 'Foot_', 'UpperLeg_')); L_, U = 'LowerLeg_' + S_, 'UpperLeg_' + S_
        q = add(shell(f + V(0, 0, -.02), k + V(0, -.02, -.02), [(0, .185, .195), (.12, .200, .215), (.65, .215, .235), (.92, .185, .20), (1, .14, .15)], 'stone', 9, 2.4), L_); q.paint(ST); b = bvh(q); add(crater(b, (f[0] + g * .05, 0, .72), .075, (g * .5, -1, 0)), L_).paint(ST); add(crack(b, [V(f[0] + g * x, -.4, z) for x, z in ((-.09, .88), (-.02, .74), (-.10, .60), (-.03, .46))], .022, 'cy', .012), L_); add(shell(f + V(0, 0, .02), f + V(0, 0, .10), [(0, .215, .23), (1, .218, .234)], 'gold', 9, 2.4), L_)
        add(ball(k + V(0, -.10, .02), (.155, .12, .17), 'silver', 8, 5), L_); add(shell(k + V(0, -.02, .24), h + V(g * .07, -.02, -.12), [(0, .17, .19), (.15, .20, .22), (.9, .225, .25), (1, .18, .2)], 'stone2', 9, 2.4), U).paint(ST)
        p = V(f[0] + g * .02, 0, 0); R = []
        for y, w, t in ((.20, .13, .16), (.12, .19, .24), (-.12, .20, .26), (-.32, .185, .17), (-.46, .10, .10)): R.append([(p[0] + w * math.copysign(abs(math.sin(a)) ** .8, math.sin(a)), f[1] - .05 + y, t / 2 + t / 2 * math.copysign(abs(math.cos(a)) ** .6, math.cos(a))) for a in np.linspace(0, tau, 9, endpoint=False)])
        add(grid(np.array(R), lambda j, i: 'silver' if j == 3 else 'stone2'), 'Foot_' + S_).paint(ST)
        # arms, gauntlets, a cratered half-moon over each shoulder
        zarm(add, J, S_, (.17, .18, .15, .14, .15, .13, .11), 'cloth', n=9, tt=(-.08, .1, .5, .85, 1.0, 1.15, 1.5, 1.84)); a, e, s_ = (V(*J[b + S_][0]) for b in ('Hand_', 'LowerArm_', 'UpperArm_')); d = norm(a - e); L2 = 'LowerArm_' + S_
        q = add(shell(e + d * .10, a - d * .02, [(0, .15, .16), (.10, .195, .205), (.75, .165, .175), (.80, .185, .195), (1, .15, .16)], lambda j, i: 'gold' if j == 3 else 'stone', 9, 2.4, (0, 1, 0)), L2); q.paint(ST); b = bvh(q); m = mix(e, a, .45); add(crater(b, m, .06, (g, -.6, .5)), L2).paint(ST); add(crack(b, [m + V(g * .1, -.3 + .0, 0) + d * t + V(0, 0, z) for t, z in ((-.18, .06), (-.08, -.02), (.02, .06), (.12, 0))], .020, 'cy', .012), L2); el = add(limb([(*(e + V(0, .08, 0)), .10, .10), (*(e + V(g * .02, .20, .06)), .075, .075), (*(e + V(g * .05, .36, .16)), .008, .008)], 6, 'silver', (1, 0, 0)), L2)
        zhand(add, J, S_, 2.6, 1.15, 'grip' if S_ == 'R' else 'relax', 7, 5, zone='ink2', curl=.8); PW = lambda p, U='UpperArm_' + S_: {U: .55, 'Chest': .45}
        c = s_ + V(g * .02, .0, .02); q = np.linspace(0, tau, 12, endpoint=False); Ry = R3(0, g * 24, 0); rows = [(.10, .30), (.24, .245), (.335, .12), (.36, -.03), (.375, -.13), (.30, -.10)]; P = np.array([[c + Ry @ V(math.sin(a) * r, -math.cos(a) * r * .95, z) for a in q] for r, z in rows]); dm = add(grid(P, lambda j, i: 'gold' if j >= 3 else 'stone'), PW); dm.paint(ST); b = bvh(dm)
        for o, r in (((g * .7, -.8, .7), .095), ((g * 1, .45, .6), .11), ((g * .15, -.9, .9), .05), ((g * .2, .7, 1.1), .06)): o = norm(o); add(crater(b, c, r, o, up=.10), PW).paint(ST)
        for t, w, l in ((-.55, .075, .40), (0, .10, .56), (.55, .075, .42)): z = c + Ry @ V(0, t * .36, .23 - .08 * abs(t)); dd = norm(V(g * .55, t * .5, 1)); add(shell(z, z + dd * l, [(0, w, w), (.6, w * .72, w * .72), (1, .006, .006)], 'cy' if t == 0 else 'silver', 5, 2), PW)   # shards driven into the pauldrons
    mirror2(side)
    # tabard, front only, with a gold hem; tassets over the hips
    LW = lap(J, 1.80, 1.30, rigid('Hips')); add(sheet3([[(x * w, -y - .03 * math.cos(x * 5), z + (.09 * abs(x) + (.05 if i % 2 else 0) if z < 1 else 0)) for i, x in enumerate(np.linspace(-1, 1, 7))] for z, w, y in ((1.90, .22, .335), (1.62, .24, .355), (1.25, .26, .37), (.95, .275, .375), (.84, .28, .375))], lambda j, i: 'gold' if j == 3 else 'cloth', .03), LW)
    v = []; cz = 1.38   # a crescent sewn on it
    for u in np.linspace(0, 1, 7): a = math.radians(-60 - 240 * u); k = math.sin(math.pi * u) * .055; v += [(math.cos(a) * .125, -.445, cz + math.sin(a) * .125), (math.cos(a) * (.125 - k) + .0, -.445, cz + math.sin(a) * (.125 - k))]
    add(flat_part(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(6)], 'moon', (0, -1, 0)), LW)
    for s in (1, -1):
        for a0, a1, z in ((40, 84, 1.40), (88, 132, 1.46)): add(sheet3([[V(*T(math.radians(s * a) % tau, 1.84, o)) * V(1, 1, 0) + V(0, 0, zz - .06 * math.sin(math.pi * (a - a0) / (a1 - a0)) * (zz == z)) for a in np.linspace(a0, a1, 4)] for zz, o in ((1.90, .05), (1.70, .09), (z, .16))], lambda j, i: 'stone', .04, 'pit'), lambda p, U='UpperLeg_L' if s > 0 else 'UpperLeg_R': {'Hips': .6, U: .4}).paint(ST)
    # the cape: a torn piece of night
    def cp(u, v, o=0): w = mix(.60, 1.38, v ** .85); return V(u * w, .40 + .44 * v - .30 * u * u * (1 - .4 * v) + .055 * v * math.sin(u * 10.5) + o, 3.10 - 2.72 * v - .10 * u * u * (1 - v))
    def CW(p):
        v = (3.10 - p[2]) / 2.72; u = p[0] / mix(.60, 1.38, max(v, 0) ** .85); l, r = float(sstep(.10, .70, u)), float(sstep(.10, .70, -u)); a, b = float(sstep(.04, .15, v)), float(sstep(.38, .62, v)); w = {'Chest': 1 - a}
        for k, x in (('L', l), ('M', 1 - l - r), ('R', r)): w[f'Cape_{k}1'] = x * a * (1 - b); w[f'Cape_{k}2'] = x * a * b
        return w
    rd = np.random.RandomState(7); jag = [(-.17 if i % 2 else .0) + rd.uniform(-.05, .05) for i in range(17)]; us = np.linspace(-1, 1, 17); vs = (0, .06, .20, .36, .52, .68, .84, 1)
    add(sheet3([[cp(u * (1 - .03 * (i % 2) * (v > .5)), v + (jag[i] if v == 1 else 0)) for i, u in enumerate(us)] for v in vs], 'night', .035, 'lining', cen=(0, -1)), CW).paint(lambda z, p, n, c: mix(c, hexc('#5a46b0'), (.75 * sstep(1.5, .2, p[:, 2]))[:, None]) if z == 'night' else c); CB = bvh(parts[-1])
    on_c = lambda u, v, o=.022: (lambda q: V(q[0], CB.ray_cast(Vector((q[0], 3, q[2])), Vector((0, -1, 0)))[0].y + o, q[2]))(cp(u, v))
    for k in range(30):
        u, v = rd.uniform(-.86, .86), rd.uniform(.10, .84)
        if abs(u) < .40 and .16 < v < .56: continue
        c = on_c(u, v); r = rd.choice([.030, .040, .062]); add(flat_part([c + V(x * r, .0, z * r) for x, z in ((0, 1.35), (.28, .28), (1, 0), (.28, -.28), (0, -1.35), (-.28, -.28), (-1, 0), (-.28, .28))], [(1, 3, 5, 7), (0, 1, 7), (1, 2, 3), (3, 4, 5), (5, 6, 7)], 'star2' if k % 5 == 0 else 'moon', (0, 1, 0)), CW)
    v = []; cu = lambda x, z: on_c(x / mix(.60, 1.38, ((3.10 - z) / 2.72) ** .85), (3.10 - z) / 2.72, .03)   # the great crescent everyone behind him sees
    for u in np.linspace(0, 1, 13): a = math.radians(-50 - 260 * u); k = math.sin(math.pi * u) * .15; v += [cu(math.cos(a) * .34, 2.14 + math.sin(a) * .34), cu(math.cos(a) * (.34 - k) + .03 * math.sin(math.pi * u), 2.14 + math.sin(a) * (.34 - k))]
    add(flat_part(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(12)], 'moon', (0, 1, 0)), CW)
    a = np.radians(np.linspace(58, 302, 11)); add(sheet3([[(math.sin(q) * w, .04 - math.cos(q) * d, z + h * max(0, -math.cos(q)) + .05 * (i % 2) * (z > 3.2)) for i, q in enumerate(a)] for z, w, d, h in ((2.98, .38, .30, .02), (3.14, .46, .36, .06), (3.30, .53, .42, .16))], 'stone2', .05, 'cloth', cen=(0, .04)), 'Chest').paint(ST)
    for s in (1, -1): add(cyl(V(s * .40, -.18, 2.98), V(s * .43, -.27, 3.0), .095, 'gold', 8, .3), 'Chest'); add(ball(V(s * .432, -.275, 3.0), .045, 'ember', 6, 4), 'Chest')
    # head: a face cut from the moon, a beard of stalactites
    b = V(0, -.17, 3.20); H = .66; HW = rigid('Head'); k = [(0, .14, .36, .05), (.10, .21, .39, .15), (.25, .27, .375, .27), (.42, .31, .355, .36), (.60, .325, .37, .40), (.78, .31, .35, .40), (.92, .22, .24, .30), (1, .05, .05, .06)]
    cols = (0, 8, 17, 28, 42, 58, 80, 110, 145, 180); th = np.radians(np.r_[cols, 360 - np.array(cols[1:-1])[::-1]])
    def srf(t, u):
        aw, bf, bb = interp(k, u)[0]; x, y = spt(t, aw, bf, bb, 0, 2.3); f = float(sstep(.06, -.12, y)); ax = abs(x); e = ax * .20
        d = .125 * gauss(x, .05) * gauss(u - .43, .06) + .06 * gauss(x, .05) * gauss(u - .53, .05) - .085 * gauss(ax - .155, .07) * gauss(u - .53 - e, .05) + .095 * gauss(ax - .14, .11) * gauss(u - .635 - e, .03) + .055 * gauss(ax - .22, .06) * gauss(u - .42, .05) - .04 * gauss(ax - .22, .05) * gauss(u - .27, .06)
        return x, y - float(d) * f, u
    def fp(z, p, n_, c): q = (p - b) / H; ax = np.abs(q[:, 0]); e = np.exp(-((ax - .155) / .09) ** 2 - ((q[:, 2] - .55 - ax * .2) / .075) ** 2) * (q[:, 1] < -.1); return mix(ST(z, p, n_, c), hexc('#372a5c'), np.clip(1.2 * e, 0, .95)[:, None])
    h = grid(np.array([[srf(t, u) for t in th] for u in (0, .08, .16, .25, .33, .40, .46, .52, .57, .62, .67, .74, .86, .97)]) * H, 'face').move(b); h.ao = .5; add(h, HW).paint(fp); FB = bvh(h); at = lambda x, u: V(x * H, float(FB.ray_cast(Vector((x * H, b[1] - H, b[2] + u * H)), Vector((0, 1, 0)))[0].y), b[2] + u * H)
    for s in (1, -1):
        c = at(.155 * s, .565); add(ball(c + V(0, .010, 0), (.072, .034, .036), 'cy', 8, 4, R3(0, -20 * s, 0)), HW)
        for x, u, w, l, dx in ((.045, .315, .055, .22, .07), (.155, .30, .058, .36, .06), (.27, .32, .055, .40, .02)): m = at(x * s * .95, u); add(shell(m + V(0, .03, .02), m + V(s * dx, -.05, -l), [(0, w, w * .8), (.35, w * 1.05, w * .85), (1, .005, .005)], 'silver' if x > .2 else 'stone', 5, 2), HW).paint(ST)
    for x, u, w, l in ((0, .13, .085, .50), (.10, .15, .075, .40), (-.10, .15, .075, .38), (.20, .20, .06, .30), (-.20, .20, .06, .32)): m = at(x, u); add(shell(m + V(0, .04, .05), m + V(x * .25, -.07, -l), [(0, w * .8, w * .7), (.3, w, w * .85), (1, .005, .005)], 'silver' if x == 0 else 'stone', 5, 2), HW).paint(ST)
    mw = .085 * H; add(decal(FB, -mw, mw, lambda x: b[2] + .285 * H, lambda x: b[2] + .235 * H, 4, 2, 'inner', .008, start=b[1] - H), HW); add(crack(FB, [at(x, u) for x, u in ((-.24, .73), (-.19, .64), (-.23, .52), (-.18, .42), (-.22, .35))], .015, 'cy', .008), HW)
    a = np.radians(np.linspace(75, 285, 11)); add(sheet3([[(math.sin(q) * w * H, b[1] - math.cos(q) * w * 1.25 * H, b[2] + (u - (.06 if i % 2 else 0) * (u < .2)) * H) for i, q in enumerate(a)] for u, w in ((.06, .40), (.42, .37), (.82, .34))], 'silver', .03, both=False, cen=(0, b[1])), HW)
    c = V(0, b[1] - .005, b[2] + .80 * H); add(shell(c, c + V(0, .01, .15), [(0, .225, .255), (.15, .25, .28), (.8, .26, .29), (1, .235, .265)], 'gold', 14, 2.1), HW); add(ball(c + V(0, -.28, .075), (.05, .035, .06), 'ember', 6, 4), HW)
    A = np.linspace(-68, 68, 15); Cc = c + V(0, -.02, .10 + .44); R0 = .46; P = []   # the crescent, horns up
    for u, t in zip(np.linspace(-1, 1, 15), np.linspace(-118, 118, 15)): t = math.radians(t); w = .150 * (1 - u * u) ** .75 + .003; o = V(math.sin(t), 0, -math.cos(t)); m = Cc + o * (R0 - w * .8) * V(1, 1, 1.02); y = V(0, .055 * (1 - u * u) ** .5 + .003, 0); P.append([m + o * w, m - y, m - o * w, m + y])
    add(grid(np.array(P), lambda j, i: 'moon' if i in (1, 2) else 'silver'), HW)
    # the scythe
    k_ = 2.6; c0 = V(.078, 0, .034); TT = .80; inhand(add, J, 'R', k_, [limb([(c0[0] + dx, y, c0[2], r, r) for y, r, dx in ((-.64, .003, 0), (-.56, .020, 0), (-.55, .013, 0), (-.30, .0125, .006), (0, .0125, 0), (.30, .0125, -.006), (.70, .014, 0), (.71, .024, 0), (.80, .026, 0), (.84, .004, 0))], 7, lambda j, i: 'silver' if j < 1 else 'gold' if j >= 6 else 'ink2', (1, 0, 0))])
    P = []
    for u in np.linspace(0, 1, 13): t = math.radians(168 - 190 * u); w = .070 * math.sin(math.pi * (.10 + .90 * u)) ** .8 + .0008; o = V(math.cos(t) * 1.12, math.sin(t), 0); m = V(c0[0] + .305, TT - .29, c0[2]) + o * .32; y = V(0, 0, .013 * (1 - u) + .001); P.append([m + o * w, m + y, m - o * w, m - y])
    inhand(add, J, 'R', k_, [grid(np.array(P), lambda j, i: 'blade' if i in (0, 3) else 'cy')]); hb = parts[-1]; hb.keep = True
    body = finish_mesh(parts, PAL, rig, False, ao=.5, ao_dist=.45, seed=2)
    def cape(back, low=0, spread=4, side_=0, tw=0): return dict(sway_Cape_M1=(back, side_, 0), sway_Cape_L1=(back - 1, -spread + side_, tw), sway_Cape_R1=(back - 1, spread + side_, -tw), Cape_M2=(low, 0, 0), Cape_L2=(low, -spread * .5, 0), Cape_R2=(low, spread * .5, 0))
    CP = lambda f: upright(rig, f, Cape_L1='Chest', Cape_M1='Chest', Cape_R1='Chest')
    def move(t):   # a slow king: the ground waits for him
        y = C(t); P = dict(hips=V(.10 * S(t + .02), 0, -.09 - .05 * C(2 * t - .16)), Hips=(3, 6 * S(t), -8 * y), Spine=(4, -4 * S(t), 5 * y), Chest=(5, -6 * S(t), 9 * y), Neck=(2, 0, -3 * y), Head=(2, 5 * S(t), -5 * y), foot_L=foot(t, 1.85, 1, 1.4, .0, 10), foot_R=foot(t + .5, 1.85, 1, 1.4, .0, -10), **cape(9 + 5 * C(2 * t - .2), 5 + 7 * C(2 * t - .4), 4 + 2 * S(2 * t), 3 * S(t - .1)))
        return world(rig, P, hand_L=(1.10, -.22 + .42 * y, 1.92), pole_L=(1, .7, 0), hand_R=(-1.12, -.72 - .12 * y, 2.28 + .04 * S(2 * t)), pole_R=(-1, .5, -.5), blade_R=(-.10, -.10 - .08 * y, 1), knuck_R=(.3, -1.5, 0))
    M = flat(move(0)); rig.clip('Move', 1.6, CP(move), True)
    B1 = world(rig, dict(hips=(0, .20, -.12), Hips=(-5, 0, -12), Spine=(-7, 0, -10), Chest=(-10, 0, -16), Neck=(6, 0, 12), Head=(6, 0, 14), foot_L=(0, -.50, 0, 0, 10), foot_R=(0, .40, 0, 0, -16)), hand_R=(-.72, .02, 3.92), pole_R=(-1, .3, -.3), blade_R=(-.20, .50, .85), knuck_R=(0, -1.5, .6), hand_L=(1.0, -.80, 2.75), pole_L=(1, .4, -.4))
    B2 = world(rig, dict(hips=(0, -.30, -.42), Hips=(16, 0, 8), Spine=(16, 0, 8), Chest=(16, 0, 16), Neck=(-16, 0, -8), Head=(-16, 0, -14), foot_L=(0, -.80, 0, 0, 10), foot_R=(0, .56, .06, 20, -16)), hand_R=(-.22, -1.46, 1.92), pole_R=(-1, .3, .3), blade_R=(.12, -1, -.10), knuck_R=(.1, 0, -3), hand_L=(1.25, .30, 2.35), pole_L=(1, .6, .1))
    rig.clip('Attack', 1.4, CP(keyed([(0, M), (.26, dict(B1, **cape(16, 10, 5))), (.46, dict(hips=(0, .24, -.14), hand_R=world(rig, B1, hand_R=(-.70, .10, 3.95))['hand_R'], **cape(18, 12, 6))), (.54, dict(hand_R=world(rig, B1, hand_R=(-.55, -.75, 3.75))['hand_R'], blade_R=(-.05, -.55, .85), **cape(12, 6, 8))), (.60, dict(B2, **cape(48, 14, 14))), (.70, dict(hips=(0, -.30, -.46), **cape(40, -8, 10))), (.82, dict(B2, **cape(24, 8, 6))), (1, M)])), False)
    CT = [(0, -.34, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 40), (.46, .44, .24, 72), (.64, .10, .30, 60), (.82, -.34, .22, 14), (.93, -.44, .08, -6), (1, -.34, .02, -4)]
    def charge(t):
        y = C(t); return world(rig, dict(hips=V(0, -.18, -.26 - .08 * C(2 * t - .24)), Hips=(22, 3 * S(t), -8 * y), Spine=(12, 0, 5 * y), Chest=(8, 0, 9 * y), Neck=(-12, 0, -3 * y), Head=(-18, 4 * S(2 * t), -4 * y), foot_L=foot(t, 1.7, tab=CT, x=.0, yaw=6), foot_R=foot(t + .5, 1.7, tab=CT, x=.0, yaw=-6), **cape(58 + 5 * S(2 * t), 10 + 12 * S(2 * t - .25), 8 + 4 * S(2 * t))),
            hand_L=(.95, -.95 + .40 * y, 2.45), pole_L=(1, .6, -.3), hand_R=(-1.05, -.05 - .10 * y, 2.05), pole_R=(-1, .8, 0), blade_R=(-.32, .92, .22), knuck_R=(-.2, 0, -2))
    rig.clip('Charge', .6, CP(charge), True)
    SM = world(rig, dict(hips=(0, .06, .02), Hips=(-4, 0, 0), Spine=(-7, 0, 0), Chest=(-10, 0, 0), Neck=(-4, 0, 0), Head=(-10, 0, 0), foot_L=(.10, -.22, 0, 0, 16), foot_R=(-.10, .16, 0, 0, -16)), hand_R=(-.92, -.35, 4.02), pole_R=(-1, .4, -.4), blade_R=(-.04, -.05, 1), knuck_R=(.2, -1.5, 0), hand_L=(1.45, -.50, 3.15), pole_L=(.4, .5, -1))
    DN = world(rig, dict(hips=(0, -.06, -.34), Hips=(6, 0, 0), Spine=(14, 0, 0), Chest=(14, 0, 0), Neck=(0, 0, 0), Head=(8, 0, 0)), hand_R=(-.80, -.85, 2.05), pole_R=(-1, .5, -.3), blade_R=(-.05, -.10, 1), knuck_R=(.3, -1.5, 0), hand_L=(.45, -.95, 2.10), pole_L=(1, .5, -.2))
    rig.clip('Summon', 1.2, CP(keyed([(0, M), (.22, dict(DN, **cape(14, 4, 2))), (.46, dict(SM, **cape(16, 6, 46))), (.60, dict(hips=(0, .06, .05), **cape(22, 12, 54))), (.76, dict(SM, **cape(18, 6, 48))), (1, M)])), False)
    blows(rig, M, 1.08, CP, hold=(-.12, -.10, 1), tail=lambda k: cape(10 + 40 * k, 6, 5 + 26 * k))
    rig.clip('Death', .8, CP(die({**M, 'knuck_R': M['knuck_R']}, J, 1, .66, dict(hand_L=(1.70, -.10, 2.85), pole_L=(1, .1, -.5), hand_R=(-1.62, -.14, 2.50), pole_R=(-1, .1, .4), blade_R=(-.12, -.10, 1), knuck_R=(0, 0, 0), **cape(81, 1, 12)), dict(**cape(62, 6, 14)))), False); return rig, [body], 4.62, (0, -.15, 3.62)

MOON = ['moon_walker', 'moon_runner', 'moon_brute', 'moon_spitter', 'moon_leaper', 'moon_boss']; EXTRA = {'moon_boss': [('Charge', (0, .2, .4, .6, .8), 70), ('Summon', FIVE, 25), ('Throw', (.18, .4, .55, .68, .8), 60), ('Sweep', (.15, .3, .5, .65, .85), 25)]}
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in MOON] or MOON:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0], ('Hand_', 'LowerArm_', 'Twist_', 'Cape', 'Hose', 'Flame', 'Drill', 'Blob')); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', (0, .3, .45, .6, .8), 60), ('Death', (.15, .4, .6, .8, 1), 60)] + EXTRA.get(name, [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)

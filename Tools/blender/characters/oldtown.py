"""Level 2 zombies of the old town, one per role, and the Clockmaker. blender -b -P oldtown.py -- old_walker old_runner old_brute old_spitter old_boss [--nopic] [--body --face --anim]"""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import zombies
from robots import *
BASE = {**zombies.BASE, 'cream': ('#efe0c0', MATTE), 'gold': ('#e2b04a', GLOSS), 'leather': ('#8a5632', MATTE), 'wood': ('#a86a36', MATTE), 'wood2': ('#8a5229', MATTE), 'iron': ('#4a4d63', GLOSS), 'ink': ('#4a4452', MATTE)}

def zkit(J, w=460): rig = make_rig(J); rig.sheet_w = w; rig.bend = 95; parts, add = kit(J); return rig, parts, add
def sheet3(rows, zone, t, inner=None, both=True, cen=(0, 0)):
    """Cloth from rows of points, wound outwards from the axis cen."""
    p = grid(np.array(rows), zone, wrap=False, caps=(False, False), closed=False)
    if (vnormals(p.v, p.f)[:, :2] * (p.v[:, :2] - V(*cen))).sum() < 0: p.f = [q[::-1] for q in p.f]
    p.z = [z for q, z in zip(p.f, p.z) for _ in q[2:]]; p.f = [(q[0], q[k], q[k + 1]) for q in p.f for k in range(1, len(q) - 1)]   # both sides split along the same diagonal, or folds poke through
    return thicken(p, t, inner=inner, keep=None if both else (lambda k: False))
def lap(J, top, low, bone=None):
    """Weights of a long apron: body above, below it rides on both thighs."""
    def f(p):
        w = float(sstep(top, low, p[2])) * .85; l = float(sstep(-.06, .06, p[0])); r = {k: v * (1 - w) for k, v in bone(p).items()}
        for k, v in (('UpperLeg_L', w * l), ('UpperLeg_R', w * (1 - l))): r[k] = r.get(k, 0) + v
        return r
    return f
def rev(rows, zone, n=12, c=(0, 0), side=(1, 0, 0)):
    """Turned shape about a vertical axis: rows of (radius, z[, dx, dy])."""
    q = np.linspace(0, tau, n, endpoint=False); return grid(np.array([[(c[0] + (r[2] if len(r) > 2 else 0) + math.sin(a) * r[0], c[1] + (r[3] if len(r) > 3 else 0) - math.cos(a) * r[0], r[1]) for a in q] for r in rows]), zone)
def inhand(add, J, S_, k, parts, pose_tilt=True):
    for p in parts: add(to_hand(J, S_, tilt(p) if pose_tilt else p, k), 'Hand_' + S_)
def on_palm(J, S_, part, k, d=.085, h=.03):
    """Part modelled with +Z up around the origin -> standing on the open palm."""
    a, t, p = hand_axes(J, S_); part.v = part.v @ np.c_[np.cross(t, p), t, p].T + V(*J['Hand_' + S_][0]) + (a * d + p * h) * k; return part

# ================================================================ walker: the waiter of a cafe that closed long ago
def old_walker():
    PAL = {**BASE, 'vest': ('#9c2740', MATTE), 'vest2': ('#6b1c33', MATTE), 'bow': ('#e0a52e', MATTE), 'pants': ('#3d3148', MATTE), 'steel': ('#c3c8da', GLOSS), 'coffee': ('#5a3020', MATTE), 'hair': ('#2b2536', GLOSS)}
    J = joints((.088, 0, .93), (.098, -.022, .51), (.104, .02, .095), (.112, -.15, .03), (.178, .012, 1.42), (.325, .035, 1.21), (.465, -.005, 1.035), (0, 0, .97), (0, 0, 1.08), (0, 0, 1.23), (0, .012, 1.50), (0, -.012, 1.565), (0, 0, 1.80), extra={'Apron': ((0, -.10, 1.04), (0, -.16, .45), 'Hips')})
    rig, parts, add = zkit(J); BW = body_w(J, .06, .03)
    T = Torso([(.86, .165, .125, .130, 0, 2.3), (1.00, .160, .122, .122, 0, 2.3), (1.12, .146, .112, .104, 0, 2.3), (1.26, .168, .128, .114, 0, 2.4), (1.38, .190, .118, .122, .005, 2.5), (1.45, .176, .090, .104, .012, 2.4), (1.495, .100, .062, .072, .014, 2.1), (1.52, .058, .056, .058, .010, 2), (1.60, .054, .052, .056, 0, 2)])
    ztorso(add, J, T, [.88, 1.00, 1.12, 1.24, 1.35, 1.44, 1.49, 1.525, 1.60], 12, lambda j, i: 'skin' if j >= 7 else 'cream' if j == 6 or i in (0, 11) and j >= 3 else 'vest2' if 4 <= i <= 7 else 'vest', .0, 3, warp=.35)
    for z in (1.06, 1.14, 1.22): add(ball(on(T, .0, z, .004), (.013, .010, .013), 'gold', 5, 3), BW)
    for s in (1, -1): add(shell((0, -.092, 1.492), (s * .100, -.082, 1.500), [(0, .012, .012), (.5, .026, .016), (1, .042, .012)], 'bow', 6, 2.6, (0, 0, 1)), 'Chest')
    add(ball((0, -.100, 1.492), .018, 'bow', 6, 4), 'Chest')
    zlegs(add, J, [(1.02, .148, .112, .110, 0, 2.2), (.88, .165, .108, .120, 0, 2.2)], (.076, .058, .058, .056), .88, 'pants', K=4, rows=(.2, .55, .85, 1.0, 1.35, 1.95))
    a = np.radians(np.linspace(-98, 98, 9)); AW = chain('Hips', [((0, 0, .98), (0, 0, -1), .07, 'Apron')])   # long white apron, a bow behind
    add(sheet3([[(math.sin(q) * w, -math.cos(q) * d + .012 * math.sin(q * 7 + z * 9) * (z < .8), z + (.030 * math.sin(i * 2.3) if z < .45 else 0)) for i, q in enumerate(a)] for z, w, d in ((.42, .225, .215), (.66, .215, .195), (.90, .190, .160), (1.075, .160, .126))], 'cream', .012), lap(J, .98, .70, AW))
    for s in (1, -1): add(tube([(0, .128, 1.04, .010, .012), (s * .060, .165, 1.075, .010, .028), (s * .105, .165, 1.04, .010, .024), (0, .128, 1.03, .006, .010)], 4, 5, 'cream', side=(0, 1, 0), round_=(0, 0)), 'Hips'); ribbon(add, [(0, .135, 1.04), (s * .035, .165, .92), (s * .065, .175, .78)], (1, 0, 0), (.012, .022, .028), 'cream', rigid('Hips'), .010)
    for S_ in 'LR':
        zarm(add, J, S_, (.064, .072, .058, .056, .064, .056, .040), lambda j, i: 'bow' if j == 4 else 'cream', tt=(-.05, .15, .45, .62, .72, .95, 1.1, 1.5, 1.85)); zshoe(add, J, S_, 1.05); zhand(add, J, S_, 1.18)
    add(on_palm(J, 'L', rev([(.02, -.006), (.185, -.004), (.215, .018), (.180, .004), (.02, .004)], 'steel', 12), 1.18), 'Hand_L')   # the tray and what is left of the order
    add(on_palm(J, 'L', rev([(.050, .004, -.05), (.072, .05, -.05), (.066, .10, -.05), (.036, .150, -.05), (.044, .162, -.05), (.008, .185, -.05), (.016, .200, -.05), (.002, .214, -.05)], lambda j, i: 'gold' if j > 4 else 'steel', 6), 1.18), 'Hand_L'); add(on_palm(J, 'L', tube([(.010, 0, .06, .012, .012), (.050, 0, .08, .010, .010), (.068, 0, .135, .008, .008)], 5, 4, 'steel', side=(0, 1, 0), round_=(0, .3)), 1.18), 'Hand_L')
    add(on_palm(J, 'L', rev([(.022, .004, .10, -.06), (.042, .030, .10, -.06), (.046, .062, .10, -.06), (.038, .060, .10, -.06), (.004, .056, .10, -.06)], lambda j, i: 'coffee' if j >= 3 else 'cream', 7), 1.18), 'Hand_L')
    HA = dict(hand_R=(-.150, -.300, 1.190), pole_R=(-1, .5, -.4), Hand_R=(0, 0, 0)); _, D, pos = rig.solve({**HA, 'foot_L': (0, 0, 0, 0, 0), 'foot_R': (0, 0, 0, 0, 0)}); D, o = D['LowerArm_R'], pos['LowerArm_R']   # towel hangs from the arm as he carries it
    ax = norm(D @ (V(*J['Hand_R'][0]) - V(*J['LowerArm_R'][0]))); sd = norm(np.cross(ax, V(0, 0, 1))); rows = [[J['LowerArm_R'][0] + D.T @ (ax * t + sd * y + V(0, 0, z)) for t in (.05, .13, .21)] for y, z in ((-.082, -.27), (-.080, -.21), (-.070, -.02), (0, .064), (.070, -.02), (.080, -.18))]
    p = grid(np.array(rows), lambda j, i: 'vest' if j == 0 else 'cream', wrap=False, caps=(False, False), closed=False); c = V(*J['LowerArm_R'][0]) + D.T @ (ax * .13 + V(0, 0, -.1))
    if (vnormals(p.v, p.f) * (p.v - c)).sum() < 0: p.f = [q[::-1] for q in p.f]
    add(thicken(p, .012, keep=lambda k: False), 'LowerArm_R')
    FB, at = zhead(add, (0, -.030, 1.55), .270, .90, smile=.6); HW = rigid('Head'); b = V(0, -.030, 1.55); H = .27
    th = np.linspace(0, tau, 10, endpoint=False); add(grid(np.array([[(math.sin(q) * w * H, b[1] + (.02 - math.cos(q) * d) * H, b[2] + (u + .10 * max(0, math.cos(q)) + (.05 if abs(math.sin(q)) < .3 and math.cos(q) > 0 else 0) * (u < .8)) * H) for q in th] for u, w, d in ((.60, .325, .37), (.63, .350, .41), (.82, .335, .41), (.95, .25, .33), (1.00, .06, .12))]), 'hair'), HW)   # hair parted in the middle, not a strand out of place
    for s in (1, -1): m = at(.03 * s, .345); add(limb([(m[0] - s * .008, m[1] - .008, m[2], .011, .010), (m[0] + s * .035, m[1] - .010, m[2] - .010, .013, .010), (m[0] + s * .072, m[1] + .004, m[2] + .006, .008, .008), (m[0] + s * .080, m[1] - .004, m[2] + .034, .003, .003)], 5, 'hair', (0, 0, 1), (.3, 0)), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2)
    def move(t):   # professional to the end: the tray stays level, the rest does not
        y = C(t); return dict(hips=V(.045 * S(t + .02), 0, -.045 + .018 * C(2 * t - .1)), Hips=(-2, 6 * S(t), -8 * y), Spine=(-3, -5 * S(t), 4 * y), Chest=(-2, -6 * S(t), 7 * y), Neck=(8, 4 * S(t), 0), Head=(6 + 3 * C(2 * t), 12 * S(t - .1), 6), foot_L=foot(t, 1, 1, 1.0, .01, 10), foot_R=foot(t + .5, 1, .9, .5, -.01, -20),
            hand_L=(.300 + .02 * S(t), -.200, 1.620 + .012 * C(2 * t)), pole_L=(1, .1, -.8), blade_L=(-1, .10 * S(t), .05), knuck_L=(0, 4, .2), hand_R=(-.150, -.300, 1.190 + .01 * S(2 * t)), pole_R=(-1, .5, -.4), Hand_R=(0, 0, 0), Apron=(-6 + 10 * C(2 * t - .2), 5 * S(t - .1), 0))
    M = flat(move(0)); rig.clip('Move', 1.2, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.28, dict(Spine=(-8, 0, 8), Chest=(-12, 0, 16), Head=(4, 0, -12), hips=(0, .05, -.04), hand_L=(.34, .02, 1.72), hand_R=(-.30, -.34, 1.30))), (.50, dict(Hips=(12, 0, -4), Spine=(20, 0, -10), Chest=(22, 0, -14), Head=(-24, 0, 10), hips=(0, -.14, -.12), foot_L=(.02, -.32, 0, 0, 8), hand_L=(.08, -.52, 1.36), blade_L=(-1, 0, .1), knuck_L=(0, .5, 4), hand_R=(-.36, .06, 1.16), Apron=(-24, 0, 0))), (.64, dict(hand_L=(.08, -.50, 1.28))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .15, dict(hand_L=(.50, -.06, 1.72), pole_L=(1, .1, -.5), blade_L=(-.2, 0, 1), knuck_L=(3, 0, 0), hand_R=(-.42, -.20, 1.20), pole_R=(-1, .1, .4), Apron=(16, 0, 0))), False); return rig, [body], 1.83, (0, 0, 1.68)

# ================================================================ runner: the newspaper boy, one hundred years late with the news
def old_runner():
    PAL = {**BASE, 'vest': ('#2f6b4c', MATTE), 'cap': ('#d99a2b', MATTE), 'cap2': ('#a86f1f', MATTE), 'scarf': ('#a92a3e', MATTE), 'short': ('#6d4a34', MATTE), 'sock': ('#e6d6b4', MATTE), 'paper': ('#f4ecd8', MATTE), 'hair': ('#b5562a', MATTE)}
    J = joints((.076, 0, .76), (.086, -.02, .42), (.090, .02, .085), (.096, -.14, .03), (.142, .010, 1.135), (.272, .035, .965), (.400, -.005, .810), (0, 0, .79), (0, 0, .88), (0, 0, .99), (0, .010, 1.205), (0, -.012, 1.26), (0, 0, 1.50), extra={'Scarf': ((.03, .075, 1.225), (.05, .30, 1.15), 'Chest'), 'Bag': ((.165, .0, .90), (.19, .0, .62), 'Hips')})
    rig, parts, add = zkit(J, 520); BW = body_w(J, .05, .03)
    T = Torso([(.74, .142, .108, .114, 0, 2.2), (.82, .142, .108, .110, 0, 2.2), (.90, .124, .098, .092, 0, 2.2), (1.00, .132, .106, .098, 0, 2.3), (1.09, .148, .102, .104, .004, 2.4), (1.16, .140, .080, .092, .010, 2.4), (1.20, .072, .056, .062, .012, 2.1), (1.23, .046, .044, .046, .004, 2), (1.30, .044, .042, .046, 0, 2)])
    ztorso(add, J, T, [.76, .86, .95, 1.04, 1.11, 1.165, 1.20, 1.23, 1.30], 12, lambda j, i: 'skin' if j >= 7 else 'cream' if j >= 5 else 'short' if j == 0 else 'cream' if i in (0, 11) and j > 1 else 'vest', .004, 3, warp=.2)
    zlegs(add, J, [(.84, .128, .100, .102, 0, 2.2), (.72, .146, .094, .108, 0, 2.2)], (.074, .064, .046, .036), .72, lambda z: 'short' if z > .425 else 'sock', rows=(.2, .55, .85, .98, 1.04, 1.35, 1.95))
    for S_ in 'LR': zarm(add, J, S_, (.050, .054, .046, .044, .046, .036, .030), lambda j, i: 'cream' if j < 6 else 'skin'); zshoe(add, J, S_, 1.0, big=1.25)
    zhand(add, J, 'L', 1.12); zhand(add, J, 'R', 1.12, pose='grip')
    # scarf round the neck and flying behind
    add(rev([(.075, 1.185), (.104, 1.195), (.108, 1.225), (.078, 1.250)], 'scarf', 9, (0, .006)), 'Chest'); SW = chain('Chest', [(J['Scarf'][0], (0, 1, -.3), .04, 'Scarf')])
    for x, l, z in ((.02, .46, 1.215), (.065, .36, 1.205)): q = [(x + .02 * math.sin(k * 1.4), .070 + l * k / 4, z - .06 * k / 4 + .028 * math.sin(k * 1.9)) for k in range(5)]; ribbon(add, q, (.95, 0, .3), (.020, .036, .040, .042, .046), 'scarf', SW, .010)
    # satchel full of yesterday's papers
    G = rigid('Bag'); add(box((.205, .010, .735), (.085, .260, .200), 'leather', bevel=.018), G); add(box((.250, .010, .775), (.018, .235, .115), 'wood2', bevel=.006), G); add(ball((.262, .010, .725), (.010, .016, .016), 'gold', 5, 3), G)
    for y, l, r_ in ((-.075, .15, .030), (.0, .19, .033), (.075, .13, .029)): add(shell((.205, y, .80), (.205 + .02, y * 1.5, .84 + l), [(0, r_, r_), (.92, r_, r_), (1, r_ * .7, r_ * .7)], 'paper', 7, 2), G)
    st = [(.175, .080, .86), (.145, .110, 1.00), (.03, .118, 1.12), (-.075, .075, 1.185), (-.100, -.02, 1.185), (-.060, -.100, 1.11), (.05, -.122, .98), (.150, -.075, .86)]; ribbon(add, st, (0, .5, .6), (.014,) * 8, 'leather', BW, .010)
    # the front page
    c0 = V(.078, 0, .034); sh = [shell(c0 + V(0, -.02, 0), c0 + V(0, .32, 0), [(0, .100, .010), (.22, .108, .018), (1, .112, .014)], 'paper', 6, 4.0)]
    for y, w, h in ((.265, .095, .016), (.205, .080, .007), (.165, .080, .007)):
        for s in (1, -1): sh.append(Part([c0 + V(x, yy, s * .0195) for x, yy in ((-w, y - h), (w, y - h), (w, y + h), (-w, y + h))], [(0, 1, 2, 3)[::s]], 'ink', False))
    inhand(add, J, 'R', 1.15, sh)
    FB, at = zhead(add, (0, -.034, 1.245), .262, 1.02, jaw=-.05, eyes=(.092, .080), smile=1.3, nose=.13); HW = rigid('Head'); b = V(0, -.034, 1.245); H = .262
    for s in (1, -1): add(ball(b + V(s * .30 * H, .02, .56 * H), (.030, .055, .040), 'hair', 6, 4), HW); add(limb([(s * .075, b[1] + .075, b[2] + .66 * H, .05, .035), (s * .098, b[1] + .095, b[2] + .50 * H, .036, .026), (s * .135, b[1] + .125, b[2] + .45 * H, .004, .004)], 5, 'hair', (0, 0, 1)), HW)
    n = 12; th = np.linspace(0, tau, n, endpoint=False); rg = lambda r, u, f=1.08, x=0, y=0: [(x + math.sin(q) * r * H, b[1] + y - math.cos(q) * r * f * H, b[2] + (u + .035 * math.cos(q)) * H) for q in th]   # a cap two sizes too big
    add(grid(np.array([rg(.35, .70, 1.15), rg(.375, .70, 1.15), rg(.385, .765, 1.15), rg(.53, .84, 1.08, .010, .012), rg(.56, .92, 1.08, .014, .016), rg(.44, 1.06, 1.05, .016, .016), rg(.20, 1.13, 1, .014, .010), rg(.04, 1.145, 1, .014, .010)]), lambda j, i: 'cap2' if j < 2 or i % 3 == 0 and j > 2 else 'cap'), HW); add(ball(b + V(.014, .010, 1.155 * H), (.018, .018, .012), 'cap2', 6, 3), HW)
    a = np.radians(np.linspace(-62, 62, 7)); pk = [[(math.sin(q) * r * H, b[1] - (math.cos(q) * r2) * H, b[2] + (.715 + dz * max(.2, math.cos(q))) * H) for q in a] for r, r2, dz in ((.36, .40, .035), (.42, .62, -.05))]; add(sheet3(pk, 'cap2', .012), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2); RT = [(0, -.30, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 45), (.45, .44, .25, 85), (.62, .14, .33, 72), (.80, -.32, .26, 18), (.92, -.42, .10, -6), (1, -.30, .02, -4)]
    def move(t):
        y = C(t); return dict(hips=V(0, -.04, -.06 - .040 * C(2 * t - .24)), Hips=(16, 3 * S(t), -10 * y), Spine=(9, 0, 6 * y), Chest=(6, 4 * S(t), 11 * y), Neck=(-12, 0, -4 * y), Head=(-14, 8 * S(2 * t), -5 * y), foot_L=foot(t, .90, tab=RT, x=-.02), foot_R=foot(t + .5, .90, tab=RT, x=.02),
            hand_L=(.27, -.12 + .24 * y, .96 + .05 * abs(y)), pole_L=(.6, 1, .1), Hand_L=(0, 0, 0), hand_R=(-.30, -.12, 1.50 + .025 * S(2 * t)), pole_R=(-1, .3, -.5), blade_R=(-.12 + .22 * S(2 * t), -.05, 1), Scarf=(12 * S(2 * t), 0, 10 * S(t)), Bag=(-14 + 12 * S(2 * t), -6 - 8 * abs(y), 0))
    M = flat(move(0)); rig.clip('Move', .5, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.26, dict(hips=(0, .02, -.12), Hips=(4, 0, 0), Spine=(0, 0, -10), Chest=(-8, 0, -14), Neck=(-4, 0, 6), Head=(-8, 0, 8), foot_L=(0, -.16, 0, 0, 6), foot_R=(0, .22, .03, 25, -8), hand_R=(-.30, .10, 1.52), blade_R=(-.1, .5, .8), hand_L=(.22, -.34, 1.12))),
        (.50, dict(hips=(0, -.18, -.12), Hips=(24, 0, 0), Spine=(16, 0, 10), Chest=(14, 0, 14), Neck=(-18, 0, -6), Head=(-24, 0, -8), foot_L=(0, -.34, 0, 0, 6), foot_R=(0, .34, .06, 45, -8), hand_R=(-.06, -.44, 1.08), blade_R=(.1, -.85, .5), hand_L=(.30, .12, .95), Scarf=(-20, 0, 0))), (.64, dict(hand_R=(-.04, -.42, 1.00))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, -1, .13, dict(hand_L=(.34, -.10, 1.40), pole_L=(1, .2, 0), hand_R=(-.34, -.04, 1.48), pole_R=(-1, .2, .5), blade_R=(-.2, 0, 1), Scarf=(-8, 0, 20), Bag=(0, -20, 0))), False); return rig, [body], 1.55, (0, 0, 1.37)

# ================================================================ brute: the cooper with a barrel
def old_brute():
    PAL = {**BASE, 'shirt': ('#2f6248', MATTE), 'apron': ('#a8683a', MATTE), 'apron2': ('#75452a', MATTE), 'pants': ('#4a3340', MATTE), 'hair': ('#b4552a', MATTE), 'cap': ('#8c2439', MATTE), 'oak': ('#c98a45', MATTE), 'oak2': ('#a96c33', MATTE), 'lid': ('#dba65e', MATTE)}
    J = joints((.175, 0, .94), (.205, -.04, .52), (.215, .03, .13), (.23, -.22, .04), (.42, .02, 1.80), (.68, .06, 1.42), (.80, -.05, 1.02), (0, 0, 1.02), (0, 0, 1.20), (0, 0, 1.44), (0, -.06, 1.98), (0, -.12, 2.05), (0, -.10, 2.36), hand=.25)
    rig, parts, add = zkit(J, 620); BW = body_w(J, .08, .04)
    T = Torso([(.88, .32, .27, .25, 0, 2.3), (1.04, .35, .33, .26, 0, 2.2), (1.24, .37, .37, .26, 0, 2.2), (1.48, .42, .35, .30, .01, 2.3), (1.72, .49, .29, .33, .03, 2.5), (1.89, .45, .22, .31, .04, 2.4), (1.98, .27, .17, .22, .02, 2.1), (2.05, .15, .14, .15, -.04, 2), (2.12, .12, .11, .12, -.08, 2)])
    ztorso(add, J, T, [.90, 1.05, 1.22, 1.40, 1.58, 1.74, 1.88, 1.97, 2.05, 2.12], 12, lambda j, i: 'skin' if j >= 7 else 'shirt', .0, 4, warp=.2)
    zlegs(add, J, [(1.08, .29, .25, .23, 0, 2.2), (.84, .32, .22, .23, 0, 2.2)], (.150, .115, .115, .105), .84, 'pants', K=4, rows=(.2, .55, .85, 1.0, 1.35, 1.95))
    ap = [[V(*T(math.radians(a), max(z, .90), .022 + o)) * V(1, 1, 0) + V(0, 0, z + (.03 * math.sin(i * 2.1) if z < .6 else 0)) for i, a in enumerate(np.linspace(-w, w, 9))] for z, w, o in ((.52, 66, .075), (.80, 74, .045), (1.04, 72, 0), (1.30, 60, 0), (1.55, 44, 0), (1.72, 36, 0))]; add(sheet3(ap, lambda j, i: 'apron2' if j == 4 or i in (0, 7) else 'apron', .02, both=False), lap(J, 1.05, .72, BW))
    for s in (1, -1): ribbon(add, [on(T, s * math.radians(a) % tau, z, .030) for a, z in ((30, 1.70), (42, 1.86), (75, 1.965), (150, 1.93), (180, 1.80))], (1, 0, 0), (.034,) * 5, 'apron2', BW, .018); ribbon(add, [on(T, s * math.radians(a) % tau, 1.12, .022) for a in (68, 105, 145, 180)], (0, 0, 1), (.030,) * 4, 'apron2', BW, .018)
    add(box(on(T, 0, 1.14, .040), (.26, .03, .15), 'apron2', bevel=.012), BW); add(cyl(on(T, 0, 1.10, .05) + V(.06, 0, 0), on(T, 0, 1.10, .05) + V(.075, 0, .22), .018, 'iron', 5), BW)
    for S_ in 'LR': zarm(add, J, S_, (.175, .175, .150, .150, .165, .135, .088), lambda j, i: 'shirt' if j < 5 else 'skin', n=8, tt=(-.12, .05, .30, .55, .72, .80, 1.0, 1.25, 1.6, 1.97)); zshoe(add, J, S_, 1.75, 'shoe', 7, 1.15); zhand(add, J, S_, 2.25, 1.35, n=7, fn=4, curl=.8, splay=1.2)
    # the barrel lies on the right palm: staves, hoops, a lid at each end
    n = 10; rr = [(-.46, .235), (-.42, .262), (-.30, .305), (-.24, .318), (0, .338), (.24, .318), (.30, .305), (.42, .262), (.46, .235)]; g = []
    d, t, p = hand_axes(J, 'R'); c = V(*J['Hand_R'][0]) + d * .14 + p * (.335 + .055); q = np.linspace(0, tau, n, endpoint=False) + .13
    add(grid(np.array([[c + t * y + (d * math.cos(a) + p * math.sin(a)) * r for a in q] for y, r in rr]), lambda j, i: 'iron' if j in (0, 2, 5, 7) else 'oak' if i % 2 else 'oak2', caps=(False, False)), 'Hand_R'); parts[-1].closed = False; bar = parts[-1]
    if (vnormals(bar.v, bar.f) * (bar.v - c)).sum() < 0: bar.f = [f[::-1] for f in bar.f]
    for s in (1, -1):
        e = c + t * s * .435; v = [e] + [e + (d * math.cos(a) + p * math.sin(a)) * .24 for a in q]; L_ = Part(v, [(0, i + 1, (i + 1) % n + 1) for i in range(n)], ['lid' if (i // 2) % 2 else 'oak' for i in range(n)], False)
        if vnormals(L_.v, L_.f).sum(0) @ t * s < 0: L_.f = [f[::-1] for f in L_.f]
        add(L_, 'Hand_R')
    add(cyl(c - t * .43 + d * .10, c - t * .54 + d * .10, .030, 'gold', 5), 'Hand_R')
    FB, at = zhead(add, (0, -.215, 2.02), .30, 1.12, jaw=.30, eyes=(.078, .062), smile=.4, brow=.06, nose=.14); HW = rigid('Head'); b = V(0, -.20, 2.02); H = .30
    for s in (1, -1):   # moustache like a broom, whiskers to match
        m = at(.02 * s, .345); add(limb([(m[0], m[1] - .012, m[2] + .004, .026, .024), (m[0] + s * .060, m[1] - .008, m[2] - .022, .034, .026), (m[0] + s * .125, m[1] + .035, m[2] - .055, .022, .020), (m[0] + s * .165, m[1] + .055, m[2] - .030, .005, .005)], 6, 'hair', (0, 0, 1), (.4, 0)), HW); add(limb([(s * .345 * H * 1.12, b[1] - .02, b[2] + .62 * H, .018, .03), (s * .365 * H * 1.12, b[1] - .03, b[2] + .36 * H, .030, .045), (s * .30 * H * 1.12, b[1] - .05, b[2] + .13 * H, .020, .03)], 5, 'hair', (1, 0, 0), (.4, .5)), HW)
    th = np.linspace(0, tau, 10, endpoint=False); rg = lambda r, u, x=0: [(x + math.sin(q_) * r * 1.08 * H, b[1] + .01 - math.cos(q_) * r * 1.15 * H, b[2] + (u + .05 * math.cos(q_)) * H) for q_ in th]; add(grid(np.array([rg(.345, .74), rg(.375, .75), rg(.375, .83), rg(.350, .85), rg(.31, .98, .01), rg(.14, 1.08, .02), rg(.03, 1.10, .02)]), lambda j, i: 'apron2' if j < 3 else 'cap'), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, ao_dist=.35, seed=2); HOLD = dict(blade_R=(0, -1, .05), knuck_R=(3, 0, .4), pole_R=(-1, .1, -.6))
    def move(t):   # leans away from the load, every step rolls
        y = C(t); return dict(hips=V(.07 * S(t + .02), 0, -.035 - .035 * C(2 * t - .16)), Hips=(0, 6 * S(t), -8 * y), Spine=(1, 5 - 5 * S(t), 5 * y), Chest=(3, 6 - 6 * S(t), 8 * y), Neck=(1, 0, -4 * y), Head=(-4, 6 + 4 * S(t), -4 * y), foot_L=foot(t, 1.25, 1, 1.35, .04, 14), foot_R=foot(t + .5, 1.25, 1, 1.35, -.04, -14),
            hand_L=(.76, -.16 + .26 * y, 1.10), pole_L=(1, .5, 0), Hand_L=(-14, 0, 0), hand_R=(-.640, -.10, 1.930 + .015 * C(2 * t)), **HOLD)
    M = flat(move(0)); rig.clip('Move', 1.3, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.22, dict(hips=(0, .10, .02), Hips=(-6, 0, 0), Spine=(-9, 0, 0), Chest=(-12, 0, 0), Neck=(8, 0, 0), Head=(4, 0, 0), foot_L=(.05, -.18, 0, 0, 12), foot_R=(-.05, .16, 0, 0, -12), hand_L=(.36, -.16, 2.40), pole_L=(1, .2, -.2), hand_R=(-.36, -.10, 2.42), pole_R=(-1, .2, -.2))), (.36, dict(hips=(0, .13, .03), Chest=(-16, 0, 0), hand_L=(.36, -.08, 2.44), hand_R=(-.36, -.02, 2.46))),
        (.50, dict(hips=(0, -.10, -.30), Hips=(20, 0, 0), Spine=(20, 0, 0), Chest=(20, 0, 0), Neck=(-18, 0, 0), Head=(-22, 0, 0), hand_L=(.36, -.74, 1.52), hand_R=(-.30, -.80, 1.48), knuck_R=(3, 0, .2))), (.68, dict(hips=(0, -.10, -.32))), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .33, dict(hand_L=(.90, -.10, 1.55), pole_L=(1, .2, .3), hand_R=(-.34, -.46, 1.36), pole_R=(-1, .1, .1), blade_R=(0, -.25, 1), knuck_R=(-3, 0, 0))), False); return rig, [body], 2.42, (0, -.1, 2.18)

# ================================================================ spitter: the chocolatier, serves it boiling
def old_spitter():
    PAL = {**BASE, 'coat': ('#7a452b', MATTE), 'coat2': ('#5a3022', MATTE), 'glow': ('#ffa53a', GLOW), 'copper': ('#d07c45', GLOSS), 'copper2': ('#a3562f', GLOSS), 'cherry': ('#c8283c', GLOSS), 'cocoa': ('#4a2416', GLOSS), 'pants': ('#3d3148', MATTE), 'mint': ('#7fc0a2', MATTE)}
    J = joints((.105, .01, .70), (.120, -.02, .40), (.122, .03, .09), (.13, -.14, .03), (.205, .03, 1.150), (.365, .06, .985), (.505, .0, .820), (0, .01, .76), (0, .01, .88), (0, .01, 1.02), (0, .010, 1.24), (0, -.01, 1.31), (0, 0, 1.55), hand=.16)
    J['Blob'] = (tuple(to_hand(J, 'R', tilt(Part([(.078, .42, .034)], [], 'x')), 1.1).v[0]), tuple(to_hand(J, 'R', tilt(Part([(.078, .50, .034)], [], 'x')), 1.1).v[0]), 'Hand_R')
    rig, parts, add = zkit(J, 520); BW = body_w(J, .06, .03)
    T = Torso([(.42, .335, .320, .290, 0, 2.05), (.58, .300, .290, .255, 0, 2.05), (.74, .275, .285, .215, 0, 2.05), (.90, .270, .300, .190, 0, 2.0), (1.02, .248, .250, .165, .005, 2.1), (1.12, .220, .175, .145, .015, 2.2), (1.19, .190, .115, .115, .020, 2.2), (1.235, .104, .080, .080, .016, 2.1), (1.27, .078, .078, .070, .010, 2), (1.34, .066, .064, .064, 0, 2)])   # a coat like a bell
    CW = chain('Hips', [(J['Spine'][0], (0, 0, 1), .06, 'Spine'), (J['Chest'][0], (0, 0, 1), .06, 'Chest'), (J['Neck'][0], (0, 0, 1), .03, 'Neck'), (J['Head'][0], (0, 0, 1), .03, 'Head')])
    ztorso(add, J, T, [.42, .47, .60, .74, .88, 1.00, 1.10, 1.18, 1.235, 1.275, 1.34], 12, lambda j, i: 'skin' if j >= 9 else 'mint' if j == 8 else 'cream' if j == 0 else 'coat2' if min(i, 11 - i) <= 1 and j < 8 else 'coat', .0, 5, w=CW, warp=.25)
    for s in (1, -1):
        for z in (.66, .82, .98): add(ball(on(T, s * .30 % tau, z, .004), (.020, .014, .020), 'gold', 5, 3), CW)
    for x, l in ((.055, .15),): p = on(T, x / .25 % tau, 1.10, .006); add(limb([(*p, .020, .010), (*(on(T, x / .25 % tau, 1.10 - l * .7, .008)), .013, .009), (*(on(T, x / .25 % tau, 1.10 - l, .010)), .020, .013)], 5, 'cocoa', (1, 0, 0), (.3, .6)), CW)   # he tastes everything himself
    for S_ in 'LR': add(rod(V(*J['UpperLeg_' + S_][0]) - V(0, 0, .12), J['LowerLeg_' + S_][0], .070, 'pants', 7), 'UpperLeg_' + S_); add(shell(V(*J['LowerLeg_' + S_][0]) + V(0, 0, .03), J['Foot_' + S_][0], [(0, .070, .074), (.6, .068, .072), (1, .074, .078)], 'pants', 7, 2), 'LowerLeg_' + S_); zshoe(add, J, S_, 1.05, big=1.15); zarm(add, J, S_, (.066, .068, .058, .060, .066, .060), lambda j, i: 'mint' if j >= 7 else 'coat', tt=(-.05, .15, .5, .9, 1.15, 1.62, 1.66, 1.95)); zhand(add, J, S_, 1.12, 1.05, pose='grip')
    # copper urn on the back: glowing gauge, tap, chimney
    k = V(0, .315, 1.00); add(rev([(.10, .72), (.160, .74), (.178, .84), (.178, 1.05), (.190, 1.06), (.190, 1.10), (.150, 1.17), (.06, 1.245)], lambda j, i: 'copper2' if j in (0, 1, 4) else 'copper', 10, k[:2]), 'Chest'); add(ball(k + V(0, 0, .265), .026, 'gold', 6, 4), 'Chest')
    add(box(k + V(0, .172, -.04), (.090, .030, .24), 'gold', bevel=.012), 'Chest'); add(poly(k + V(0, .189, -.04), rrect(.030, .100, .014), 'glow', True), 'Chest')
    add(tube([(.12, .33, 1.15, .024, .024), (.17, .35, 1.25, .024, .024), (.15, .36, 1.40, .024, .024), (.15, .36, 1.46, .036, .036)], 5, 5, 'copper2', side=(0, 1, 0), round_=(0, 0)), 'Chest')
    for s in (1, -1): ribbon(add, [(s * .13, .18, 1.13), (s * .145, .06, 1.200), (s * .150, -.075, 1.165), (s * .165, -.170, 1.06), (s * .20, -.12, .90)], (1, 0, 0), (.018,) * 5, 'coat2', CW, .012)
    # ladle with a helping of hot cocoa, mug in the other hand
    c0 = V(.078, 0, .034); inhand(add, J, 'R', 1.1, [shell(c0 + V(0, -.12, 0), c0 + V(0, .345, 0), [(0, .014, .014), (1, .011, .011)], 'copper2', 6, 2), shell(c0 + V(0, .335, 0), c0 + V(0, .420, 0), [(0, .030, .030), (.35, .070, .070), (.9, .092, .092), (1, .096, .096)], 'copper', 8, 2)]); parts[-1].z[-8:] = ['cocoa'] * 8
    add(to_hand(J, 'R', tilt(ball(c0 + V(0, .428, 0), (.082, .064, .082), 'glow', 8, 5)), 1.1), 'Blob')
    inhand(add, J, 'L', 1.12, [shell(c0 + V(.045, -.06, 0), c0 + V(.045, .08, 0), [(0, .044, .044), (.15, .052, .052), (1, .056, .056)], 'cream', 8, 2), ball(c0 + V(.045, .080, 0), (.046, .012, .046), 'glow', 7, 4)])
    FB, at = zhead(add, (0, -.045, 1.275), .255, 1.16, jaw=.28, eyes=(.066, .090), smile=1.1); HW = rigid('Head'); b = V(0, -.035, 1.275); H = .255
    sw = [(.095, 1.455), (.122, 1.450), (.122, 1.490), (.118, 1.492), (.155, 1.520), (.150, 1.560), (.118, 1.572), (.128, 1.605), (.112, 1.638), (.082, 1.645), (.088, 1.675), (.068, 1.705), (.040, 1.712), (.030, 1.740), (.004, 1.770)]   # whipped cream for a hat
    add(rev([(r, z, .012 * math.sin(j * 1.1) + .0016 * j, .003 * j) for j, (r, z) in enumerate(sw)], lambda j, i: 'coat2' if j < 3 else 'cream', 9, (0, b[1])), HW); add(ball((.030, b[1] + .040, 1.770), .034, 'cherry', 6, 4), HW)
    for s in (1, -1): m = at(.03 * s, .34); add(limb([(m[0] - s * .006, m[1] - .008, m[2], .012, .010), (m[0] + s * .040, m[1] - .006, m[2] - .004, .013, .010), (m[0] + s * .066, m[1] + .004, m[2] + .026, .004, .004)], 5, 'cocoa', (0, 0, 1), (.3, 0)), HW)
    body = finish_mesh(parts, PAL, rig, False, ao=.45, seed=2)
    def move(t):
        y = C(t); return dict(hips=V(.055 * S(t + .02), 0, -.03 + .018 * C(2 * t - .1)), Hips=(-2, 8 * S(t), -9 * y), Spine=(2, -5 * S(t), 5 * y), Chest=(3, -5 * S(t), 7 * y), Neck=(2, 0, 0), Head=(0, 8 * S(t - .1), 0), foot_L=foot(t, .62, 1, 1.0, .03, 20), foot_R=foot(t + .5, .62, 1, 1.0, -.03, -20),
            hand_L=(.36, -.30, 1.00 + .02 * S(2 * t)), pole_L=(1, .6, -.2), blade_L=(.1, 0, 1), hand_R=(-.42, -.24 - .03 * y, 1.10), pole_R=(-1, .5, -.4), blade_R=(-.22, -.12, 1))
    M = flat(move(0)); rig.clip('Move', 1.1, move, True)
    rig.clip('Attack', .7, keyed([(0, M), (.30, dict(hips=(0, .07, -.05), Hips=(-6, 0, -10), Spine=(-9, 0, -8), Chest=(-12, 0, -16), Neck=(4, 0, 10), Head=(2, 0, 16), foot_L=(.03, -.12, 0, 0, 16), foot_R=(-.03, .12, 0, 0, -20), hand_R=(-.40, .10, 1.44), pole_R=(-1, .1, -.4), blade_R=(-.15, .55, .85), hand_L=(.34, -.34, 1.12))), (.50, dict(hips=(0, -.10, -.06), Hips=(8, 0, 8), Spine=(12, 0, 8), Chest=(12, 0, 14), Neck=(-6, 0, -8), Head=(-8, 0, -12), hand_R=(-.20, -.42, 1.40), blade_R=(0, -.75, .75), hand_L=(.44, -.12, .96), scale_Blob=1)), (.54, dict(scale_Blob=0)),
        (.64, dict(hand_R=(-.18, -.42, 1.26), blade_R=(0, -1, .15))), (.76, dict(scale_Blob=0)), (.97, dict(scale_Blob=1)), (1, M)]), False)
    rig.clip('Death', .8, die(M, J, 1, .40, dict(hand_L=(.55, -.06, 1.20), pole_L=(1, .1, -.5), blade_L=(.8, 0, .4), hand_R=(-.56, .02, 1.10), pole_R=(-1, .1, .4), blade_R=(-.9, -.1, .4))), False); return rig, [body], 1.79, (0, 0, 1.45)

# ================================================================ boss: the Clockmaker
def gear(c, R, teeth, zone='gold', zone2='brass2', n_in=.62):
    """Cog facing +Y: hub, dark web, toothed rim."""
    k = teeth * 4; q = np.linspace(0, tau, k, endpoint=False); ro = [R if i % 4 in (1, 2) else R * .84 for i in range(k)]; c = V(*c); P = lambda r, y: [c + V(math.sin(a) * r_, y, math.cos(a) * r_) for a, r_ in zip(q, r)]
    p = grid(np.array([P(ro, -.05 * R), P(ro, .10 * R), P([R * n_in] * k, .10 * R), P([R * n_in] * k, .04 * R)]), zone, caps=(False, False), closed=False); v = [c + V(0, .04 * R, 0)] + [c + V(math.sin(a) * R * n_in, .04 * R, math.cos(a) * R * n_in) for a in q[::4]]; m = teeth; w = Part(v, [(0, i + 1, (i + 1) % m + 1) for i in range(m)], [zone2 if i % 2 else 'gold2' for i in range(m)], False)
    f = p.f[k + 3]; pn = np.cross(p.v[f[1]] - p.v[f[0]], p.v[f[2]] - p.v[f[0]])
    if pn[1] < 0: p.f = [x[::-1] for x in p.f]
    if vnormals(w.v, w.f).sum(0)[1] < 0: w.f = [x[::-1] for x in w.f]
    return [p, w, cyl(c, c + V(0, .16 * R, 0), .20 * R, zone, 8)]
def old_boss():
    PAL = {**BASE, 'coat': ('#1f5c49', MATTE), 'coat2': ('#174437', MATTE), 'lining': ('#8c2439', MATTE), 'vest': ('#c98f2c', MATTE), 'pants': ('#4b2f3c', MATTE), 'gold': ('#f0bd4a', GLOSS), 'gold2': ('#c48a35', GLOSS), 'brass2': ('#7d5128', MATTE), 'glow': ('#fff0b8', GLOW), 'lens': ('#c6ff5a', GLOW), 'hair': ('#d8cfc4', MATTE), 'roof': ('#a92a3e', MATTE), 'bird': ('#ffd23a', MATTE), 'dark': ('#2a2130', MATTE), 'green': ('#6f9a45', MATTE)}
    J = joints((.24, 0, 1.80), (.28, -.06, 1.00), (.29, .05, .20), (.32, -.34, .06), (.50, .06, 3.02), (.90, .14, 2.46), (1.16, -.04, 1.90), (0, 0, 1.94), (0, .02, 2.20), (0, .04, 2.50), (0, -.05, 3.24), (0, -.13, 3.34), (0, -.12, 4.0), hand=.40,
               extra={'Tail': ((0, .20, 2.10), (0, .45, .90), 'Hips'), 'GearA': ((-.20, .50, 2.86), (-.20, .70, 2.86), 'Chest'), 'GearB': ((.27, .50, 2.53), (.27, .70, 2.53), 'Chest'), 'GearC': ((.22, .48, 3.06), (.22, .68, 3.06), 'Chest'), 'ClockM': ((0, -.50, 2.62), (0, -.60, 2.62), 'Chest'), 'ClockH': ((0, -.49, 2.62), (0, -.59, 2.62), 'Chest'), 'Cuckoo': ((0, -.12, 4.49), (0, -.12, 4.55), 'Head')})
    rig, parts, add = zkit(J, 620); rig.bend = 60; BW = body_w(J, .14, .07)
    T = Torso([(1.62, .40, .34, .33, 0, 2.2), (1.90, .42, .36, .33, 0, 2.2), (2.20, .43, .38, .33, .01, 2.2), (2.55, .50, .41, .38, .03, 2.3), (2.85, .53, .36, .42, .05, 2.4), (3.05, .47, .26, .38, .06, 2.4), (3.18, .28, .20, .26, .03, 2.1), (3.26, .18, .17, .18, -.02, 2), (3.44, .165, .16, .17, -.07, 2)])
    n = 18; ztorso(add, J, T, [1.62, 1.78, 1.95, 2.15, 2.40, 2.65, 2.86, 3.02, 3.13, 3.21, 3.28, 3.44], n, lambda j, i: 'skin' if j >= 10 else 'cream' if j >= 8 else 'vest' if min(i, n - 1 - i) < 5 else 'coat2', w=BW, warp=.35)
    # long coat, open in front; the back half swings
    def CW(p): w = BW(p); s = float(sstep(2.14, 1.92, p[2]) * sstep(-.20, .18, p[1])); w = {b: x * (1 - s) for b, x in w.items()}; w['Tail'] = w.get('Tail', 0) + s; return w
    op = lambda z: float(interp([(.80, 26), (1.6, 34), (2.2, 48), (2.7, 60), (3.1, 60)], z)[0, 0]); cz = [.80, .92, 1.20, 1.50, 1.80, 2.05, 2.30, 2.58, 2.84, 3.02, 3.14]; fl = lambda z: float(interp([(.80, .30), (1.4, .17), (2.0, .055), (2.4, .05), (3.14, .045)], z)[0, 0])
    def cp(a, z): q = math.radians(a); return V(*T(q, max(z, 1.62), fl(z) + .030 * math.sin(a * .16) * float(sstep(1.9, 1.0, z)))) * V(1, 1, 0) + V(0, 0, z)
    add(sheet3([[cp(mix(op(z), 360 - op(z), i / 20), z) for i in range(21)] for z in cz], lambda j, i: 'gold' if j == 0 else 'coat', .035, 'lining'), CW).ao = .6
    for s in (1, -1):
        add(sheet3([[cp(s * (op(z) + o * w) % 360, z) + V(0, -.05 - .012 * o, 0) for o in (0, .5, 1)] for z, w in ((2.02, 3), (2.30, 15), (2.60, 24), (2.86, 30), (2.90, 13), (3.08, 16))], 'lining', .03, both=False), BW)   # lapels
        add(sheet3([[V(s * x, y, z) for x, y, z in r] for r in (((.12, -.25, 3.05), (.30, -.10, 3.14), (.34, .14, 3.17), (.16, .30, 3.18), (0, .33, 3.18)), ((.18, -.30, 3.20), (.38, -.13, 3.34), (.41, .20, 3.40), (.20, .40, 3.43), (0, .42, 3.43)))], 'coat2', .035, 'lining', cen=(0, .02)), 'Chest')
        for z in (1.55, 1.80, 2.05): add(ball(cp(s * (op(z) + 5) % 360, z), (.040, .030, .040), 'gold', 6, 4), CW)
    # clock face in the chest
    c = V(0, -.43, 2.62); add(cyl(c + V(0, .14, 0), c + V(0, -.035, 0), .40, 'gold', 20, .12), 'Chest'); add(poly(c + V(0, -.038, 0), [(math.sin(a) * .335, -math.cos(a) * .335) for a in np.linspace(0, tau, 20, endpoint=False)], 'glow'), 'Chest')
    for h in range(12): a = tau * h / 12; r0, w = (.235, .022) if h % 3 == 0 else (.275, .012); d = V(math.sin(a), 0, math.cos(a)); x = V(math.cos(a), 0, -math.sin(a)); add(Part([c + V(0, -.042, 0) + d * r + x * e for r, e in ((r0, -w), (r0, w), (.315, w), (.315, -w))], [(0, 1, 2, 3)], 'dark', False), 'Chest')
    def hand_(L_, w, y, bone): add(Part([c + V(x, y, z) for x, z in ((-w * .5, -.07), (w * .5, -.07), (w, L_ * .72), (0, L_), (-w, L_ * .72))], [(0, 1, 2, 3, 4)], 'dark', False), bone)
    hand_(.285, .026, -.052, 'ClockM'); hand_(.185, .036, -.047, 'ClockH'); add(cyl(c + V(0, -.03, 0), c + V(0, -.075, 0), .032, 'gold', 8), 'Chest')
    for i, p in enumerate(parts):   # flat signs must look forward
        if not p.closed and p.z[0] in ('dark', 'glow') and vnormals(p.v, p.f).sum(0)[1] > 0: p.f = [f[::-1] for f in p.f]
    # the works on his back
    for b, R, t in (('GearA', .33, 12), ('GearB', .24, 9), ('GearC', .17, 8)): [add(p, b) for p in gear(J[b][0], R, t)]; h = V(*J[b][0]); add(cyl(h - V(0, .20, 0), h, .05, 'gold2', 6), 'Chest')
    for S_, s in (('L', 1), ('R', -1)):
        zarm(add, J, S_, (.165, .180, .135, .115, .118, .108, .100), 'coat', n=10, tt=(-.08, .08, .25, .5, .8, 1.0, 1.15, 1.5, 1.84)); a, e = V(*J['Hand_' + S_][0]), V(*J['LowerArm_' + S_][0]); d = norm(a - e); add(limb([(*(a - d * o), r, r) for o, r in ((.24, .11), (.235, .150), (.10, .165), (.095, .11))], 10, 'lining', (0, 1, 0)), rigid('LowerArm_' + S_)); add(limb([(*(a - d * o), r, r) for o, r in ((.12, .095), (.03, .115), (.025, .07))], 10, 'cream', (0, 1, 0)), rigid('Hand_' + S_))
        zshoe(add, J, S_, 2.5, 'shoe', 9, 1.0); zhand(add, J, S_, 2.85, 1.05, 'grip' if S_ == 'R' else 'relax', 8, 5, curl=.9)
    zlegs(add, J, [(1.86, .38, .33, .31, 0, 2.2), (1.62, .39, .28, .31, 0, 2.2)], (.170, .120, .120, .110), 1.62, 'pants', K=6, m=3, prow=4, rows=(.2, .45, .7, .9, 1.05, 1.3, 1.6, 1.95))
    # head: long goatee, eyebrows, a jeweller's loupe
    b = V(0, -.20, 3.30); H = .66; FB, at = zhead(add, tuple(b), H, .96, jaw=-.05, cols=(0, 9, 19, 31, 46, 66, 92, 122, 152, 180), us=(0, .05, .12, .20, .28, .35, .42, .48, .54, .60, .66, .76, .87, .96), eyes=(.078, .064), ball_n=10, brow=.05, nose=.17, smile=1.5); HW = rigid('Head')
    e = at(.15, .54); add(cyl(e + V(0, .05, 0), e + V(0, -.10, 0), .098, 'gold', 12), HW); add(cyl(e + V(0, -.09, 0), e + V(.008, -.19, 0), .076, 'brass2', 12), HW); add(cyl(e + V(.008, -.18, 0), e + V(.012, -.23, 0), .088, 'gold', 12), HW); add(ball(e + V(.012, -.225, 0), (.070, .030, .070), 'lens', 10, 5), HW)
    th = np.radians(np.linspace(-150, 150, 11)); ribbon(add, [b + V(math.sin(q) * .345 * H, .02 * H - math.cos(q) * .375 * H if abs(q) > 1 else -.385 * H, (.60 + .06 * math.cos(q)) * H) for q in th if abs(q) > .55] if False else [e + V(.09, 0, .01), b + V(.345 * H, -.02, .60 * H), b + V(.30 * H, .22 * H, .62 * H), b + V(0, .43 * H, .62 * H), b + V(-.30 * H, .22 * H, .66 * H), b + V(-.345 * H, -.03, .72 * H)], (0, 0, 1), (.022,) * 6, 'brass2', HW, .02)
    m = at(0, .10); add(tube([(m[0], m[1] - .005, m[2] + .035, .060, .034), (0, m[1] - .040, m[2] - .10, .070, .050), (.012, m[1] - .050, m[2] - .26, .046, .036), (-.015, m[1] - .110, m[2] - .41, .006, .006)], 8, 8, 'hair', side=(1, 0, 0), round_=(.4, 0)), HW)
    for s in (1, -1):
        w = at(.15, .68); m = at(.03 * s, .33); add(limb([(m[0], m[1] - .02, m[2], .026, .024), (m[0] + s * .10, m[1] - .02, m[2] - .01, .030, .024), (m[0] + s * .19, m[1] + .03, m[2] + .06, .006, .006)], 6, 'hair', (0, 0, 1), (.4, 0)), HW)
        if s < 0: add(limb([(s * .035, w[1] - .02, w[2] + .060, .018, .020), (s * .10, w[1] - .03, w[2] + .050, .024, .028), (s * .20, w[1] + .05, w[2] - .005, .006, .006)], 6, 'hair', (0, 1, 0), (.4, 0)), HW)
        for z, l, a in ((.66, .22, .5), (.50, .26, .1), (.34, .20, -.35)): o = b + V(s * .30 * H, .10, z * H); q = V(s * math.cos(a), .45, math.sin(a)); add(limb([(*o, .075, .060), (*(o + q * l * .5), .060, .045), (*(o + q * l + V(0, 0, .05)), .004, .004)], 5, 'hair', (0, 1, 0)), HW)
    # a cuckoo clock for a hat; the bird has opinions
    RZ = R3(0, -5, 0); o = V(0, -.12, 3.88); A = lambda p, w='Head': (setattr(p, 'v', p.v * 1.28 @ RZ.T + o), add(p, w))[1]
    A(box((0, 0, .02), (.62, .54, .07), 'wood2', bevel=.02)); A(box((0, 0, .235), (.44, .38, .40), 'wood', bevel=.02))
    for s in (1, -1): A(box((s * .165, 0, .555), (.46, .56, .055), 'roof', R3(0, s * 42, 0), bevel=.016))
    A(Part([(x, y, z) for y in (-.19, .19) for x, z in ((-.22, .42), (.22, .42), (0, .64))], [(0, 1, 2), (5, 4, 3), (0, 2, 5, 3), (1, 4, 5, 2), (0, 3, 4, 1)], 'wood')); A(poly((0, -.196, .20), [(math.sin(a) * .115, -math.cos(a) * .115) for a in np.linspace(0, tau, 12, endpoint=False)], 'cream')); A(poly((0, -.200, .20), [(-.012, -.02), (.012, -.02), (.008, .085), (-.008, .085)], 'dark')); A(poly((0, -.201, .20), [(-.02, -.012), (-.02, .012), (-.075, .006), (-.075, -.006)][::-1], 'dark')); A(poly((0, -.196, .465), [(math.sin(a) * .070, -math.cos(a) * .070) for a in np.linspace(0, tau, 8, endpoint=False)], 'dark'))
    A(ball((0, -.31, .475), (.060, .075, .060), 'bird', 8, 5), 'Cuckoo'); A(shell((0, -.37, .475), (0, -.46, .465), [(0, .028, .022), (1, .004, .004)], 'roof', 5, 2), 'Cuckoo'); A(cyl((0, -.12, .455), (0, -.28, .455), .018, 'gold', 5), 'Cuckoo')
    for s in (1, -1): A(ball((s * .042, -.345, .495), .014, 'dark', 5, 3), 'Cuckoo'); A(rod((s * .25, -.10, .0), (s * .27, -.10, -.30 - .10 * s), .010, 'gold', 4)); A(shell((s * .27, -.10, -.28 - .10 * s), (s * .275, -.10, -.44 - .10 * s), [(0, .020, .020), (.3, .042, .042), (1, .012, .012)], 'wood2', 6, 2))
    # weapon: the minute hand of some very large clock
    c0 = V(.078, 0, .034)
    def leaf(rows, tk, bv, zone): return grid(np.array([[(c0[0] - x, y, c0[2]), (c0[0] - max(x - bv, .001), y, c0[2] + tk), (c0[0] + max(x - bv, .001), y, c0[2] + tk), (c0[0] + x, y, c0[2]), (c0[0] + max(x - bv, .001), y, c0[2] - tk), (c0[0] - max(x - bv, .001), y, c0[2] - tk)] for y, x in rows]), zone)
    q = np.linspace(0, tau, 17); W_ = [limb([(c0[0], y, c0[2], r, r) for y, r in ((-.24, .013), (.10, .015), (.36, .017))], 8, 'iron', (1, 0, 0)), leaf([(.515, .012), (.56, .040), (.63, .058), (.72, .040), (.90, .003)], .016, .014, 'gold'), leaf([(-.36, .003), (-.33, .050), (-.27, .034), (-.235, .012)], .015, .012, 'gold'),
        tube([(c0[0] + math.sin(a) * .078, .44 - math.cos(a) * .078, c0[2], .016, .016) for a in q], 6, 17, 'gold', side=(0, 0, 1), round_=(0, 0)), limb([(c0[0], y, c0[2], r, r) for y, r in ((.325, .018), (.33, .030), (.36, .030), (.365, .018))], 8, 'gold', (1, 0, 0))]
    v = [c0 + V(0, .44, 0)] + [c0 + V(math.sin(a) * .066, .44 - math.cos(a) * .066, 0) for a in q[:-1]]; W_.append(Part(v + v, [(0, i + 1, (i + 1) % 16 + 1) for i in range(16)] + [(17, 17 + (i + 1) % 16 + 1, 17 + i + 1) for i in range(16)], 'glow', False)); inhand(add, J, 'R', 2.95, W_)
    body = finish_mesh(parts, PAL, rig, False, ao=.5, ao_dist=.5, seed=2); rig.scaled['Cuckoo'] = 0; s0, s1 = V(.56, .03, 2.80), V(*J['UpperArm_L'][0])
    def h_(x, y, z): g = 1 if x > 0 else -1; q = s1 + (V(abs(x) if g * x > 0 else x, y, z) - s0) * 1.10; return (g * q[0], q[1], q[2])
    def works(t, k=1): return dict(GearA=(0, 360 * k * t, 0), GearB=(0, -360 * k * t, 0), GearC=(0, -360 * k * t, 0), ClockM=(0, 360 * t, 0), ClockH=(0, 360 * t, 0))
    def move(t):   # swings from side to side like a pendulum, one tick per step
        y = C(t); return dict(hips=V(.12 * S(t + .02), 0, -.09 - .045 * C(2 * t - .16)), Hips=(4, 5 * S(t), -8 * y), Spine=(8, -2 * S(t), 4 * y), Chest=(8, -8 * S(t), 8 * y), Neck=(-6, 0, -3 * y), Head=(-10, 9 * S(t), -4 * y), foot_L=foot(t, 1.95, 1, 1.1, .02, 12), foot_R=foot(t + .5, 1.95, 1, 1.1, -.02, -12),
            hand_L=h_(.86, -.42 + .22 * y, 2.02), pole_L=(1, .6, 0), Hand_L=(-20, 0, 0), hand_R=h_(-.86, -.46 - .08 * y, 2.36 + .03 * S(2 * t)), pole_R=(-1, .5, -.5), blade_R=(-.05, .30, .95), Tail=(8 + 8 * C(2 * t - .2), 5 * S(t), 0), **works(t))
    M = flat(move(0)); rig.clip('Move', 1.6, move, True); E_ = {**M, **{k: tuple(np.ravel(v)) for k, v in works(1).items()}}   # one full turn later everything meshes again
    rig.clip('Attack', 1.4, keyed([(0, M), (.22, dict(hips=(0, .16, -.10), Hips=(-6, 0, -10), Spine=(-8, 0, -6), Chest=(-10, 0, -8), Neck=(4, 0, 6), Head=(2, 0, 8), foot_L=(.05, -.40, 0, 0, 12), foot_R=(-.05, .34, 0, 0, -14), scale_Cuckoo=0)), (.28, dict(scale_Cuckoo=1.25)), (.32, dict(scale_Cuckoo=1)), (.42, dict(Chest=(-14, 0, -8), hand_R=h_(-.36, -.30, 3.92), pole_R=(-1, .2, -.1), blade_R=(-.05, .85, .50), hand_L=h_(.10, -.28, 3.75), pole_L=(1, .2, -.1), Tail=(0, 0, 0))), (.50, dict(hand_R=h_(-.36, -.24, 3.95), blade_R=(-.05, .95, .30), **{k: tuple(.35 * x for x in np.ravel(v)) for k, v in works(1).items()})),
        (.60, dict(hips=(0, -.24, -.50), Hips=(18, 0, 4), Spine=(20, 0, 2), Chest=(20, 0, 4), Neck=(-18, 0, 0), Head=(-20, 0, 0), foot_L=(.05, -.66, 0, 0, 12), foot_R=(-.05, .52, .08, 22, -14), hand_R=h_(-.14, -1.08, 2.36), blade_R=(.02, -.78, .62), hand_L=h_(.20, -1.02, 2.26), Tail=(34, 0, 0))), (.66, dict(hips=(0, -.24, -.46), Tail=(4, 0, 0))), (.78, dict(hips=(0, -.24, -.50), scale_Cuckoo=1)), (.86, dict(scale_Cuckoo=0)), (1, {**E_, 'scale_Cuckoo': (0,)})]), False)
    CT = [(0, -.34, .02, -4), (.12, -.08, 0, 0), (.32, .34, .07, 40), (.46, .44, .24, 72), (.64, .10, .30, 60), (.82, -.34, .22, 14), (.93, -.44, .08, -6), (1, -.34, .02, -4)]
    def charge(t):
        y = C(t); return dict(hips=V(0, -.15, -.26 - .07 * C(2 * t - .24)), Hips=(24, 3 * S(t), -9 * y), Spine=(14, 0, 5 * y), Chest=(10, 0, 9 * y), Neck=(-10, 0, -3 * y), Head=(-18, 5 * S(2 * t), -4 * y), foot_L=foot(t, 1.70, tab=CT, x=-.02, yaw=6), foot_R=foot(t + .5, 1.70, tab=CT, x=.02, yaw=-6),
            hand_L=h_(.80, .20 + .20 * y, 2.1), pole_L=(1, .6, .2), Hand_L=(-10, 0, 0), hand_R=h_(-.66, -.60 - .06 * y, 2.42), pole_R=(-1, .5, -.2), blade_R=(.06, -.68, .72), Tail=(40 + 10 * S(2 * t), 6 * S(t), 0), scale_Cuckoo=1, **works(t))
    rig.clip('Charge', .6, charge, True)
    blows(rig, {**M, 'scale_Cuckoo': (0,)}, 1.08, tail=lambda k: dict(Tail=(8 + 50 * k, 0, 0)), end={**E_, 'scale_Cuckoo': (0,)})
    rig.clip('Death', .8, die({**M, 'scale_Cuckoo': (0,)}, J, 1, .62, dict(hand_L=h_(1.40, -.10, 3.1), pole_L=(1, .1, -.5), hand_R=h_(-1.30, -.10, 2.3), pole_R=(-1, .1, .4), blade_R=(-.75, -.18, .65), Tail=(-8, 0, 0), scale_Cuckoo=1, GearA=(0, 40, 0), GearB=(0, -40, 0), GearC=(0, -40, 0), ClockM=(0, 60, 0), ClockH=(0, 60, 0)), dict(blade_R=(-.62, -.35, .70), hand_R=h_(-1.15, -.30, 2.45), Tail=(-30, 0, 0), scale_Cuckoo=0)), False); return rig, [body], 4.62, (0, -.1, 3.70)

OLD = ['old_walker', 'old_runner', 'old_brute', 'old_spitter', 'old_boss']
if __name__ == '__main__':
    for name in [a for a in sys.argv if a in OLD] or OLD:
        reset(); rig, obs, H, head = globals()[name]()
        rig.ground(obs[0]); clips = [('Move', (0, .2, .4, .6, .8), 70), ('Move', (0, .2, .4, .6, .8), 20), ('Attack', FIVE, 60), ('Death', (.15, .4, .6, .8, 1), 60)] + ([('Charge', (0, .2, .4, .6, .8), 70), ('Throw', (.18, .4, .55, .68, .8), 60), ('Sweep', (.15, .3, .5, .65, .85), 25)] if name == 'old_boss' else [])
        finish(name, rig, obs, H, head, clips)
        if '--nopic' not in sys.argv: game_view(name, rig, H)

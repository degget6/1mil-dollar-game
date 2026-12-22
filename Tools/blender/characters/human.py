"""Human building blocks shared by the hero and the zombies."""
from charlib import *

def spt(th, a, bf, bb, cy=0.0, e=2.0, cx=0.0):
    """Superellipse point, th: 0 = front (-Y), pi/2 = left (+X)."""
    s, c = math.sin(th), math.cos(th); p = 2 / e
    return cx + math.copysign(abs(s) ** p, s) * a, cy - math.copysign(abs(c) ** p, c) * (bf if c > 0 else bb)

class Torso:
    """keys: (z, half width, front, back, cy, exponent)"""
    def __init__(s, keys, extra=None): s.k = keys; s.extra = extra
    def __call__(s, th, z, off=0.0):
        a, bf, bb, cy, e = interp(s.k, z)[0]; x, y = spt(th, a + off, bf + off, bb + off, cy, e)
        if s.extra: y += s.extra(x, y, z, th)
        return x, y, z

def pants(pel, leg, crotch, K=16, m=7, prow=6, lz=None, zone='pants', hem=None, deform=None, dip=.02):
    """Trousers with a real crotch. pel: (z,a,bf,bb,cy,e) top..crotch; leg: (z,cx,cy,a,bf,bb) crotch..ankle, left leg."""
    zc = crotch; v = []; f = []; z = []
    zt = max(k[0] for k in pel); N = 2 * K; rows = np.linspace(zt, zc, prow)
    for q in rows:
        a, bf, bb, cy, e = interp(pel, q)[0]
        for i in range(N): x, y = spt(2 * math.pi * i / N, a, bf, bb, cy, e); v.append((x, y, q))
    zf = zone if callable(zone) else (lambda z: zone)
    for j in range(prow - 1):
        for i in range(N): k = (i + 1) % N; f.append((j * N + i, j * N + k, (j + 1) * N + k, (j + 1) * N + i)); z.append(zf(rows[j]))
    c = len(v); v.append((0, 0, zt))
    for i in range(N): f.append((c, i, (i + 1) % N)); z.append(zf(zt))
    base = (prow - 1) * N; a, bf, bb, cy, e = interp(pel, zc)[0]; cr = []
    for i in range(1, m + 1):
        u = i / (m + 1); y = mix(cy + bb, cy - bf, u); cr.append(len(v)); v.append((0, y, zc - dip * math.sin(math.pi * u)))
    ang = [math.pi * i / K for i in range(K + 1)] + [math.pi * (1 + i / (m + 1)) for i in range(1, m + 1)]
    for sg in (1, -1):
        ring = [base + (i if sg == 1 else (N - i) % N) for i in range(K + 1)] + cr; prev = ring
        for zz in lz:
            cx, cy, a, bf, bb = interp(leg, zz)[0]; cur = []
            for t in ang:
                x, y = spt(t, a, bf, bb, cy, 2.0, cx); p = V(x, y, zz)
                if deform: p = deform(p, t, cx, cy)
                cur.append(len(v)); v.append((sg * p[0], p[1], p[2]))
            n = len(cur)
            for i in range(n): k = (i + 1) % n; f.append((prev[i], prev[k], cur[k], cur[i])); z.append(zf(zz))
            prev = cur
        c = len(v); v.append(tuple(np.mean([v[i] for i in prev], 0))); n = len(prev)
        for i in range(n): f.append((c, prev[i], prev[(i + 1) % n])); z.append(hem or zf(lz[-1]))
    return Part(v, f, z)

def leg_w(J, r=.07, kr=.045, ar=.03):
    def f(p):
        side = float(sstep(-.022, .022, p[0])); out = {}
        for S, sg, sd in (('L', 1, side), ('R', -1, 1 - side)):
            if sd <= 0: continue
            h, k, a = J['UpperLeg_' + S][0], J['LowerLeg_' + S][0], J['Foot_' + S][0]
            w = chain('Hips', [(h, (sg * .45, 0, -1), r, 'UpperLeg_' + S), (k, V(*a) - V(*h), kr, 'LowerLeg_' + S), (a, V(*a) - V(*k), ar, 'Foot_' + S)])(p)
            for b, x in w.items(): out[b] = out.get(b, 0) + x * sd
        return out
    return f
def arm_w(J, S, r=.012, er=.03, wr=.018, inset=.045):
    # the shoulder ball turns as a whole: the blend plane sits inside the torso
    u, l, h = (V(*J[b + S][0]) for b in ('UpperArm_', 'LowerArm_', 'Hand_'))
    return chain('Chest', [(u - norm(l - u) * inset, l - u, r, 'UpperArm_' + S), (l, h - u, er, 'LowerArm_' + S), (h, h - l, wr, 'Hand_' + S)])
def body_w(J, r=.05, nr=.025):
    up = (0, 0, 1)
    return chain('Hips', [(J['Spine'][0], up, r, 'Spine'), (J['Chest'][0], up, r, 'Chest'), (J['Neck'][0], up, nr, 'Neck'), (J['Head'][0], up, nr, 'Head')])

def joints(hip, knee, ankle, toe, sh, el, wr, hips, spine, chest, neck, head, top, hand=.16, extra=None):
    """Left-side points; the right side is mirrored."""
    J = {'Hips': (hips, spine, None), 'Spine': (spine, chest, 'Hips'), 'Chest': (chest, neck, 'Spine'), 'Neck': (neck, head, 'Chest'), 'Head': (head, top, 'Neck')}
    tip = tuple(V(*wr) + norm(V(*wr) - V(*el)) * hand)
    for S, g in (('L', 1), ('R', -1)):
        q = lambda p: (p[0] * g, p[1], p[2])
        J['UpperArm_' + S] = (q(sh), q(el), 'Chest'); J['LowerArm_' + S] = (q(el), q(wr), 'UpperArm_' + S); J['Hand_' + S] = (q(wr), q(tip), 'LowerArm_' + S)
        J['UpperLeg_' + S] = (q(hip), q(knee), 'Hips'); J['LowerLeg_' + S] = (q(knee), q(ankle), 'UpperLeg_' + S); J['Foot_' + S] = (q(ankle), q(toe), 'LowerLeg_' + S)
    J.update(extra or {}); return J

def make_rig(J):
    r = Rig(J); r.pole = {'LowerLeg_L': V(0, -1, 0), 'LowerLeg_R': V(0, -1, 0), 'LowerArm_L': V(0, 1, 0), 'LowerArm_R': V(0, 1, 0)}; r.grip = {}
    for S in 'LR': d, t, p = hand_axes(J, S); r.grip[S] = (d, t if S == 'L' else t * math.cos(TILT) + d * math.sin(TILT))
    return r
TILT = math.radians(28)   # a hilt lies diagonally across the palm
def tilt(part):
    c, s, o = math.cos(TILT), math.sin(TILT), V(.078, 0, .034); q = part.v - o; part.v = np.c_[q[:, 0] * c + q[:, 1] * s, q[:, 1] * c - q[:, 0] * s, q[:, 2]] + o; return part
def hand_axes(J, S):
    """d: wrist to knuckles, t: thumb side (forward at rest), p: where the palm looks (towards the body)."""
    d = norm(V(*J['Hand_' + S][1]) - V(*J['Hand_' + S][0])); t = V(0, -1, 0); t = norm(t - d * (d @ t)); p = np.cross(d, t)
    if p[0] * (1 if S == 'R' else -1) < 0: p = -p
    return d, t, p
def to_hand(J, S, part, k=1.0):
    """Local (d, t, p) coordinates -> world at the wrist."""
    d, t, p = hand_axes(J, S); part.v = part.v @ np.c_[d, t, p].T * k + V(*J['Hand_' + S][0]); return part

FINGERS = {'index': (.030, .070, .0092), 'middle': (.0105, .078, .0096), 'ring': (-.009, .072, .0092), 'pinky': (-.027, .057, .0082)}
def finger_path(name, pose, curl=1.0, spread_=1.0):
    t, L, r = FINGERS[name]
    if pose == 'grip':  # wraps a hilt lying along t at d=.078, p=.034
        R = .0275; return [(.078 + t * math.tan(TILT) * .9 + R * math.sin(a) * 1.05, t * .93, .034 - R * math.cos(a)) for a in np.radians([-8, 35, 80, 125, 170, 215, 245])], r
    P = [(.078, t, .002)]; ang = math.radians(8 + (6 if name == 'pinky' else 0)); spread = t * spread_
    for seg, bend in ((.10, 0), (.40, 22 * curl), (.28, 34 * curl), (.22, 26 * curl)):
        ang += math.radians(bend); q = P[-1]; P.append((q[0] + L * 1.12 * seg * math.cos(ang), q[1] + spread * seg * .35, q[2] + L * 1.12 * seg * math.sin(ang)))
    return P, r
def thumb_path(pose):
    if pose == 'grip': return [(.018, .024, .010), (.042, .046, .024), (.070, .050, .050), (.096, .040, .067), (.112, .026, .068)], .0108
    return [(.015, .022, .008), (.036, .044, .020), (.058, .056, .030), (.078, .060, .036)], .0108
def palm(zone, n=16, m=8, fat=1.0):
    return tube([(-.022, 0, 0, .0235 * fat, .0185 * fat), (.004, 0, .001, .026 * fat, .019 * fat), (.035, .003, .002, .0375, .0185 * fat), (.065, .001, .001, .041, .0165 * fat), (.086, .001, .000, .0395, .0125 * fat)], n, m, zone, side=(0, 1, 0), exp=2.5)

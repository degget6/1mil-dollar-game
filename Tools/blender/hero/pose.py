"""Skeleton for charlib's solver, hands that really hold things, and posing by numpy (menu statue) or bones (game)."""
from clothes import *
sys.path.insert(0, os.path.join(HERE, '..', 'characters')); os.environ.setdefault('CHAR_OUT', WORK); import charlib as cl
def hand_axes(J, S):
    """Rest directions of a hand: along the forearm, across (to the little finger), out of the palm."""
    P = lambda k: np.array(J[k][0], float); d = unit(P('Hand_' + S) - P('LowerArm_' + S)); a = P('Pinky1_' + S) - P('Index1_' + S); a = unit(a - d * (a @ d)); p = np.cross(a, d); return d, a, p * (1 if p[0] * (1 if S == 'L' else -1) < 0 else -1)
SEAT = {20: (0.095, -0.006, 0.0226), 8: (0.095, -0.006, 0.0234)}                # where the handle passes the palm: along the hand, across, out of it
def grip_axes(J, S, tilt=20):
    """Where a handle lies in the closed fist (GRIP: tilt 20, HELD: 8): centre, axis (towards the thumb), direction of the knuckles."""
    B = np.stack(hand_axes(J, S)); t = math.radians(tilt); ax = unit(V(math.sin(t), -math.cos(t), -.07) @ B); return np.array(J['Hand_' + S][0]) + V(*SEAT[tilt]) @ B, ax, unit(B[0] - ax * (ax @ B[0]))
OVAL = dict(R=(.0122, .0156, 2.4), L=(.0108, .0183, 2.7))        # half thickness, half height and squareness of the handle and the scabbard
def handle(q, hold, S):
    """Distance of points to the surface of what the hand holds (inside: negative) and the way out."""
    c, ax, k = hold; a, b, n = OVAL[S]; r = q - c; r = r - np.outer(r @ ax, ax); l = np.linalg.norm(r, axis=1) + 1e-9; g = ((np.abs(r @ np.cross(k, ax)) / a) ** n + (np.abs(r @ k) / b) ** n) ** (1 / n); return l - l / g, r / l[:, None]
def seat(part, c, ax, edge):
    """Local prop space -> hand: +Z on ax, -Y on edge."""
    y = -unit(edge - ax * (edge @ ax)); x = np.cross(y, ax); return part @ np.stack([x, y, ax]) + c
RIB = {'Ribbon_1': ((-.115, .150, 1.36), (-.13, .175, 1.24), 'Chest'), 'Ribbon_2': ((-.13, .175, 1.24), (-.14, .185, 1.10), 'Ribbon_1')}
def make_rig(J, hold, extra=RIB):
    B = {k: j for k, j in J.items() if k[:-3] not in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')}; r = cl.Rig({**B, **extra}); r.pole = {'LowerLeg_L': V(0, -1, 0), 'LowerLeg_R': V(0, -1, 0), 'LowerArm_L': V(0, 1, 0), 'LowerArm_R': V(0, 1, 0)}; r.grip = {}
    for S in 'LR': d = unit(np.array(J['Hand_' + S][1]) - np.array(J['Hand_' + S][0])); r.grip[S] = (d, hold[S][1])
    r.arm = {S: (*hand_axes(J, S), hold[S][2], LIMIT) for S in 'LR'}; return r
def deltas(rig, P):
    """bone -> 4x4 from the rest shape to the pose P (channels of charlib.Rig.solve)."""
    _, D, pos = rig.solve(P); out = {}
    for k in D: M = np.eye(4); M[:3, :3] = D[k]; M[:3, 3] = pos[k] - D[k] @ rig.b[k][0]; out[k] = M
    return out
MENU = dict(hips=(0.064, 0.012, -0.026), Hips=(0, -6.5, 10), Spine=(2, 4, -4), Chest=(-2, 5.5, -6), Neck=(5, -1, 0), Head=(9, -2.5, -1), foot_L=(-0.03, 0.0, 0, 0, 6), foot_R=(-0.03, -0.07, 0, 0, -28), knee_out=0.1, hand_R=(-0.267, -0.03, 0.961), blade_R=(-0.17, -0.78, -0.61), pole_R=(-0.25, 1.0, -0.08), hand_L=(0.297, -0.008, 1.046), blade_L=(-0.1, -0.91, 0.39), pole_L=(0.21, 1.0, -0.01))      # the weight is on her left leg: that hip is high, that shoulder low, the right knee hangs loose

# What a living arm can do, degrees. twist + = the palm turns back (pronation), flex + = towards the palm, dev + = towards the little finger; 0 = thumb in front, straight wrist
LIMIT = dict(twist=(-75, 75), flex=(-60, 60), dev=(-20, 35), elbow=(0, 145))
def arm_angles(J, S, D):
    """What the joints of an arm do in a pose. D: bone -> 3x3 world rotation from the rest pose. The elbow is a hinge (roll: how far it is not), a fifth of the forearm's turning is in LowerArm."""
    P = lambda k: np.array(J[k][0], float); s, e, w = P('UpperArm_' + S), P('LowerArm_' + S), P('Hand_' + S); up, fo = unit(e - s), unit(w - e); h = unit(np.cross(V(0, 1, 0), w - s)); d, a, p = hand_axes(J, S); g = 1 if S == 'L' else -1; U = D['UpperArm_' + S]
    def turn(R): q = Matrix(R).to_quaternion(); q = q if q.w >= 0 else -q; return 2 * math.degrees(math.atan2(np.array(q[1:]) @ d, q.w))
    R = D['LowerArm_' + S].T @ D['Hand_' + S]; tw = turn(R); x = rot(d, tw).T @ R @ d; F = D['LowerArm_' + S] @ rot(d, -tw / 4); f = U.T @ F @ fo; E = D['Chest'].T @ U @ np.cross(up, h); deg = lambda v: math.degrees(math.asin(np.clip(v, -1, 1)))
    return dict(elbow=math.degrees(math.atan2(np.cross(up, f) @ h, up @ f)), roll=turn(U.T @ F), twist=tw * g * 1.25, flex=deg(x @ p), dev=deg(x @ a), out=E[0] * g, back=E[1])
def arm_faults(J, S, D, tol=3):
    """What a living arm could not do in this pose; empty = fine."""
    A = arm_angles(J, S, D); r = [f'{k}_{S} {A[k]:.0f}' for k, (a, b) in LIMIT.items() if not a - tol <= A[k] <= b + tol]
    if abs(A['roll']) > 20: r.append(f"elbow_{S} is no hinge, {A['roll']:.0f}")
    if A['out'] < -.65: r.append(f"elbow_{S} points inward {A['out']:.2f}")
    if A['back'] < -.7: r.append(f"elbow_{S} points forward {A['back']:.2f}")
    return r
def bind(o, W, names, rig):
    """Skins a Blender mesh to the rig: at most four bones per vertex."""
    W = W * (W >= np.sort(W, 1)[:, [-4]]) if W.shape[1] > 4 else W; W = np.where(W < .004, 0, W); W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
    for j, n in enumerate(names):
        i = np.flatnonzero(W[:, j]); 
        if len(i):
            g = o.vertex_groups.new(name=n)
            for k in i.tolist(): g.add([k], float(W[k, j]), 'REPLACE')
    o.parent = rig.ob; m = o.modifiers.new('Rig', 'ARMATURE'); m.object = rig.ob; return o

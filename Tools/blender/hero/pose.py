"""Skeleton for charlib's solver, hands that really hold things, and posing by numpy (menu statue) or bones (game)."""
from clothes import *
sys.path.insert(0, os.path.join(HERE, '..', 'characters')); os.environ.setdefault('CHAR_OUT', WORK); import charlib as cl
def grip_axes(J, S, M):
    """Where a hilt lies in the closed fist: centre, axis (towards the thumb), direction of the knuckles."""
    P = lambda k, e: (M[k] @ np.r_[np.array(J[k][e]), 1])[:3]; C = {n: np.mean([P(f'{n}1_{S}', 0), P(f'{n}1_{S}', 1), P(f'{n}2_{S}', 1), P(f'{n}3_{S}', 1)], 0) for n in ('Index', 'Middle', 'Ring', 'Pinky')}
    c = np.mean(list(C.values()), 0); ax = unit(C['Index'] - C['Pinky']); k = np.mean([P(f'{n}1_{S}', 1) for n in C], 0) - c; k = unit(k - ax * (k @ ax)); return c, ax, k
def seat(part, c, ax, edge):
    """Local prop space -> hand: +Z on ax, -Y on edge."""
    y = -unit(edge - ax * (edge @ ax)); x = np.cross(y, ax); return part @ np.stack([x, y, ax]) + c
RIB = {'Ribbon_1': ((-.115, .150, 1.36), (-.13, .175, 1.24), 'Chest'), 'Ribbon_2': ((-.13, .175, 1.24), (-.14, .185, 1.10), 'Ribbon_1')}
def make_rig(J, hold, extra=RIB):
    B = {k: j for k, j in J.items() if k[:-3] not in ('Thumb', 'Index', 'Middle', 'Ring', 'Pinky')}; r = cl.Rig({**B, **extra}); r.pole = {'LowerLeg_L': V(0, -1, 0), 'LowerLeg_R': V(0, -1, 0), 'LowerArm_L': V(0, 1, 0), 'LowerArm_R': V(0, 1, 0)}; r.grip = {}
    for S in 'LR': d = unit(np.array(J['Hand_' + S][1]) - np.array(J['Hand_' + S][0])); r.grip[S] = (d, hold[S][1])
    return r
def deltas(rig, P):
    """bone -> 4x4 from the rest shape to the pose P (channels of charlib.Rig.solve)."""
    _, D, pos = rig.solve(P); out = {}
    for k in D: M = np.eye(4); M[:3, :3] = D[k]; M[:3, 3] = pos[k] - D[k] @ rig.b[k][0]; out[k] = M
    return out
MENU = dict(hips=(.040, .010, -.014), Hips=(0, 6, 12), Spine=(2, -4, -5), Chest=(-3, -7, -6), Neck=(3, 1, -3), Head=(5, 7, 6), foot_L=(.0, -.005, 0, 0, 8), foot_R=(-.045, -.110, 0, 0, -24), knee_out=.10, hand_R=(-.262, -.050, .955), blade_R=(-.21, -.35, -.91), hand_L=(.208, -.055, 1.060), blade_L=(.32, .78, -.54), pole_R=(-.45, .9, 0), pole_L=(.95, .55, 0))

def bind(o, W, names, rig):
    """Skins a Blender mesh to the rig: at most four bones per vertex."""
    W = W * (W >= np.sort(W, 1)[:, [-4]]) if W.shape[1] > 4 else W; W = np.where(W < .004, 0, W); W = W / np.maximum(W.sum(1, keepdims=True), 1e-9)
    for j, n in enumerate(names):
        i = np.flatnonzero(W[:, j]); 
        if len(i):
            g = o.vertex_groups.new(name=n)
            for k in i.tolist(): g.add([k], float(W[k, j]), 'REPLACE')
    o.parent = rig.ob; m = o.modifiers.new('Rig', 'ARMATURE'); m.object = rig.ob; return o

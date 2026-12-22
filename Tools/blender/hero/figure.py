"""Puts the heroine together: anatomy, weights, garments, props. Bare skin that clothes cover is never kept."""
from body import *
def rot(axis, deg): return np.array(Matrix.Rotation(math.radians(deg), 3, Vector(axis)))
class Body:
    """Whole anatomy at one subdivision level; used as a last, never shown or exported as it is."""
    def __init__(s, L=1):
        D = load(); s.b = D[f'v{L}'].astype(float); s.f = D[f'vi{L}'].reshape(-1, 4); s.uv = D[f'uv{L}'].reshape(-1, 4, 2); s.tile = np.floor(s.uv.mean(1)).astype(int); s.t = s.tile[:, 0] + 10 * s.tile[:, 1]; s.v = warp_body(s.b)
        s.v = calm(s.v, s.f, s.b)
        for g in (1, -1): e, r = eye_at(g); e = e + V(0, 0, rise(e[2]) - e[2] + LIFT + NECK); q = s.v - e; l = np.linalg.norm(q, axis=1); k = (l < r + .0011) & (q[:, 1] < -.002) & (s.b[:, 1] < -.09); s.v[k] = e + q[k] * ((r + .0011) / l[k])[:, None]      # smoothing must not let the eyeball through the lids
        s.J = skeleton(); c = os.path.join(WORK, f'weights{L}.npz'); key = float(np.abs(s.v).sum() + sum(np.abs(np.array(j[:2])).sum() for j in s.J.values()))
        z = np.load(c, allow_pickle=True) if os.path.exists(c) else None
        if z is None or abs(float(z['key']) - key) > 1e-6: N, W = heat(s.v, s.f, s.J); np.savez(c, N=N, W=W, key=key); z = np.load(c, allow_pickle=True)
        s.N = [str(x) for x in z['N']]; s.W = z['W']
        for S in 'LR':   # slimmer arms: towards the bone
            for k, q in (('UpperArm_', .11), ('LowerArm_', .09)): h, t = (np.array(x) for x in s.J[k + S][:2]); u = np.clip(((s.v - h) @ (t - h)) / ((t - h) @ (t - h)), 0, 1); s.v += (h + u[:, None] * (t - h) - s.v) * (q * s.W[:, s.N.index(k + S)] * ss(0, .22, u))[:, None]
            # the lower half of the forearm turns with the hand, so a turned palm does not wring the skin at the wrist
            i = s.N.index('LowerArm_' + S); h, t = (np.array(x) for x in s.J['LowerArm_' + S][:2]); u = ((s.v - h) @ (t - h)) / ((t - h) @ (t - h)); w = s.W[:, i] * ss(.12, .88, u); s.N.append('Twist_' + S); s.W = np.c_[s.W, w]; s.W[:, i] -= w; s.J['Twist_' + S] = (tuple((h + t) / 2), tuple(t), 'LowerArm_' + S)
        s.n = normals(s.v, s.f)
TILES = {'headR': (0,), 'headL': (20,), 'mouth': (1, 21), 'torso': (10, 30, 11, 31, 12, 32), 'handR': (2,), 'handL': (22,), 'armR': (3,), 'armL': (23,), 'foot': (4, 24), 'leg': (5, 6, 7, 8, 25, 26, 27, 28)}
def region(B, *names): return np.isin(B.t, sum((TILES[n] for n in names), ()))
# curl angles per joint: grip around a hilt, and a loose open hand
# solved on the skin itself: every finger pad presses on the handle, which lies across the palm from its heel to the root of the index finger; the thumb closes over the middle finger
GRIP = {'Index': (7.6, 102.4, 5.0), 'Middle': (38.7, 98.2, 5.0), 'Ring': (68.0, 73.1, 15.0), 'Pinky': (88.6, 58.4, 29.0), 'Thumb': ((11.3, -5.1, 80.0), (-4.6, 3.3, 3.3), (-5.5, 4.0, 3.9))}
HELD = {'Index': (32.4, 108.0, 5.0), 'Middle': (47.8, 97.9, 5.4), 'Ring': (65.2, 74.1, 17.8), 'Pinky': (70.3, 70.2, 28.6), 'Thumb': ((-28.4, 14.0, 18.2), (33.7, -24.3, -24.1), (38.6, -27.8, -27.6))}      # the scabbard lies straighter across the palm, the thumb on top of it by the mouth
OPEN = ((.9, .45, 0), (.35, .75, .25))                             # bend planes of the thumb joints: palm, across, along the hand
LOOSE = {'Index': (10, 18, 10), 'Middle': (18, 24, 14), 'Ring': (24, 28, 16), 'Pinky': (28, 28, 16), 'Thumb': (6, 6, 8)}
def finger_pose(J, S, ang, spread=.0):
    """bone -> 4x4 world delta for a curled hand. The palm looks towards the body, fingers close towards it."""
    g = 1 if S == 'L' else -1; P = lambda k: np.array(J[k][0]); T = lambda k: np.array(J[k][1]); out = {}; d = unit(T('Hand_' + S) - P('Hand_' + S)); across = unit(P(f'Pinky1_{S}') - P(f'Index1_{S}')); palm = unit(np.cross(across, d)); palm = palm if palm[0] * g < 0 else -palm
    for n, a in ang.items():
        M = np.eye(4)
        for i in range(3):
            k = f'{n}{i + 1}_{S}'; h = P(k); fd = unit(T(k) - h)
            if n != 'Thumb': ax = unit(np.cross(fd, palm))
            elif np.ndim(a[i]): r = V(*a[i]) @ np.stack([palm, across, d]); r = r * (g, g, g); a = [*a[:i], np.linalg.norm(r) + 1e-9, *a[i + 1:]]; ax = r / a[i]      # rotation vector: palm, across, along
            else: ax = unit(np.cross(fd, unit(V(*OPEN[i > 0]) @ np.stack([palm, across, d]))))
            R = np.eye(4); R[:3, :3] = rot(ax, a[i]); 
            if i == 0 and n != 'Thumb': R[:3, :3] = R[:3, :3] @ rot(palm * g, {'Index': 9, 'Middle': 3, 'Ring': -3, 'Pinky': -9}[n] * spread)
            X = np.eye(4); X[:3, 3] = h; Y = np.eye(4); Y[:3, 3] = -h; M = M @ X @ R @ Y; out[k] = M
    return out, d, across, palm
def skin_to(v, W, N, mats):
    """Linear blend skinning with world delta matrices; bones without one stay."""
    A = np.tile(np.eye(4), (len(N), 1, 1)); 
    for k, M in mats.items(): A[N.index(k)] = M
    h = np.c_[v, np.ones(len(v))]; return np.einsum('nb,bij,nj->ni', W, A, h)[:, :3]

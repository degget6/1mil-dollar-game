# Moves of the coat: hangs from the hips like the sculpture, lags behind, is blown back in the run and pushed out by the legs. Worked out here once, the game only plays it.
NK = len(ANG); R0 = np.array([[T(pt(k, j)) for j in range(4)] for k in range(NK)]); HR = np.array(p0(T0, 'Hips')); AXT = T(np.array([AX[0], AX[1], 0]))[:2]; LEN = np.linalg.norm(R0[:, 1:] - R0[:, :-1], axis=2); U0 = np.stack([np.sin(ANG), np.cos(ANG), 0 * ANG], 1); V0 = np.stack([np.cos(ANG), -np.sin(ANG), 0 * ANG], 1); SIDE = np.linalg.norm(R0[1:] - R0[:-1], axis=2)
WIND = {'Run': (34, 0), 'Dash': (52, 4), 'Jump': (4, 10), 'Fall': (6, 24), 'SlashAir': (8, 20), 'Land': (0, 8), 'SlashSpin': (0, 18)}; LOOP = {'Run', 'Fall', 'Idle', 'Victory'}
def legs(P):
    o = []
    for s in 'LR':
        h, k, f = (np.array(P[n + s].translation) for n in ('UpperLeg_', 'LowerLeg_', 'Foot_')); q = P['Foot_' + s] @ T0['Foot_' + s].inverted(); sol = np.array([q @ v for v in SOLE[s]]); far_ = sol[np.argsort(-np.linalg.norm(sol - k, axis=1))[:6]]
        o += [(h + (k - h) * t, .105 - .02 * t) for t in np.linspace(.25, 1, 6)] + [(k + (f - k) * t, .085 - .01 * t) for t in np.linspace(.1, 1, 8)] + [(v, .045) for v in far_] + [(v, .045) for v in sol[::6]]
    return np.array([x[0] for x in o]), np.array([x[1] for x in o])
def rotv(axis, a_): return np.array(Matrix.Rotation(a_, 3, Vector(axis)))
def run(L, name):
    back, flare = WIND.get(name, (0, 0)); n = len(L); seq = [0] * 25 + list(range(n)) if name not in LOOP else list(range(n - 1)) * (6 if name == 'Run' else 3); x = xp = None; rec = {}; SUB = 6; dt = 1 / FPS / SUB
    prevP = None
    for c_, i in enumerate(seq):
        P = L[i]; H = P['Hips'] @ T0['Hips'].inverted(); H3 = np.array(rot(H)); d = H3 @ np.array([0, -1, 0]); yw = math.atan2(d[0], -d[1]); Hy = np.array(Z(yw)); hp = np.array(P['Hips'].translation); q, rho = legs(P)
        full = (R0 - HR) @ H3.T + hp; u, v = U0 @ Hy.T, V0 @ Hy.T
        hang = np.empty_like(full); hang[:, 0] = full[:, 0]
        settle = min(1, c_ / 15); W_ = rotv((1, 0, 0), math.radians(back * settle))
        for k in range(NK):
            fl = rotv(v[k], math.radians(-flare * settle))
            for j in range(3): e = Hy @ (R0[k, j + 1] - R0[k, j]); g_ = (1, 1.1, 1.2)[j]; hang[k, j + 1] = hang[k, j] + W_ @ (fl @ e)
        if x is None: x = hang.copy(); xp = x.copy()
        A0 = x[:, 0].copy()
        for s_ in range(SUB):
            t = (s_ + 1) / SUB; vel = (x - xp) * .93; xp = x.copy(); x = x + vel + (190 * (hang - x) + 30 * (full - x)) * dt * dt; x[:, 0] = A0 + (full[:, 0] - A0) * t
            for _ in range(6):
                dd = x[1:] - x[:-1]; ln = np.linalg.norm(dd, axis=2, keepdims=True); ex = np.maximum(0, ln - SIDE[..., None] * 1.18) / np.maximum(ln, 1e-6) * dd * .35; ex[:, 0] = 0; x[:-1] += ex; x[1:] -= ex
                for j in (1, 2, 3):
                    for f_ in (1, .5):   # the point itself and the middle of the piece above it
                        y = x[:, j - 1] + (x[:, j] - x[:, j - 1]) * f_; rel = q[None] - y[:, None]; lat = np.einsum('kpi,ki->kp', rel, v); dz = rel[..., 2]; w = np.clip(1.25 - abs(lat) / .2, 0, 1); ins = np.sqrt(np.maximum(0, rho ** 2 - np.minimum(dz * dz, rho ** 2))); side = np.einsum('pi,ki->kp', q - np.array([hp[0] , hp[1], 0]), u)
                        need = np.where((abs(dz) < rho) & (side > .02), np.einsum('kpi,ki->kp', rel, u) + ins, -9) * w; push = np.maximum(0, need.max(1)); x[:, j] += push[:, None] * u * (1 if f_ == 1 else 1.3)
                    d_ = x[:, j] - x[:, j - 1]; x[:, j] = x[:, j - 1] + d_ / np.linalg.norm(d_, axis=1, keepdims=True) * LEN[:, j - 1:j]
                x[:, 1:, 2] = np.maximum(x[:, 1:, 2], .03)
        rec[i] = (x.copy(), H3)
    X_ = np.array([rec[i][0] for i in range(n - 1 if name in LOOP else n)]); X_ = X_ if name not in LOOP else np.concatenate([X_, X_[:1]]); G = np.exp(-.5 * (np.arange(-3, 4) / 1.1) ** 2); G /= G.sum(); m = len(X_) - 1
    X_ = np.array([sum(G[t + 3] * (X_[(i + t) % m] if name in LOOP else X_[min(max(i + t, 0), m)]) for t in range(-3, 4)) for i in range(len(X_))]); top = np.array([L[i]['Hips'] @ T0['Hips'].inverted() @ Vector(R0[k, 0]) for i in range(n) for k in range(NK)]).reshape(n, NK, 3); X_ += (top - X_[:, :, 0])[:, :, None]
    for i, P in enumerate(L):
        Hq = rot(P['Hips'] @ T0['Hips'].inverted())
        for k in range(NK):
            g = Hq
            for j in range(3):
                b = f'Coat{k + 1}_{j + 1}'; e = g @ Vector(R0[k, j + 1] - R0[k, j]); g = e.rotation_difference(Vector(X_[i, k, j + 1] - X_[i, k, j])).to_matrix() @ g; at = Vector(X_[i, k, 0]) if j == 0 else P[f'Coat{k + 1}_{j}'] @ (T0[f'Coat{k + 1}_{j}'].inverted() @ p0(T0, b)); P[b] = Matrix.Translation(at) @ (g @ rot(T0[b])).to_4x4()
for n in CLIPS:
    if n == 'Idle':
        for i, P in enumerate(CLIPS[n]):
            for k in range(NK):
                g = rot(P['Hips'] @ T0['Hips'].inverted())
                for j in range(3): b = f'Coat{k + 1}_{j + 1}'; pr = 'Hips' if j == 0 else f'Coat{k + 1}_{j}'; g = Matrix.Rotation(math.radians(.7 * math.sin(i / 90 * 2 * math.pi - j * .7 - k * .5)), 3, Vector(V0[k])) @ g; P[b] = Matrix.Translation(P[pr] @ (T0[pr].inverted() @ p0(T0, b))) @ (g @ rot(T0[b])).to_4x4()
    else: run(CLIPS[n], n)

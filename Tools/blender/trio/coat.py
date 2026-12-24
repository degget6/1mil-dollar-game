# The long coat below the waist: 7 chains of 3 bones around the body. Finds which points are coat (the automatic weights give them to the hips, not to a leg) and shares them between the chains.
AX = np.array([.045, .13]); ZT, ZL = 1.0, [.92, .70, .50, .31]; ANG = np.radians(np.arange(-105, 81, 30)); Fc = l['f']
leg = sum(W[:, ix[a_ + s]] for a_ in ('UpperLeg_', 'LowerLeg_', 'Foot_') for s in 'LR'); armw = sum(W[:, ix[a_ + s]] for a_ in ('Clavicle_', 'UpperArm_', 'LowerArm_', 'Hand_') for s in 'LR')
def tube(p, q): d = q - p; t = np.clip(((raw - p) @ d) / (d @ d), 0, 1); return np.linalg.norm(raw - p - t[:, None] * d, axis=1)
arm_ = lambda s, t: J3['LowerArm_' + s] + t * (J3['Hand_' + s] - J3['LowerArm_' + s])
away = np.min([f_ for s in 'LR' for f_ in (tube(J3['UpperArm_' + s], arm_(s, 0)) - .1, tube(arm_(s, 0), arm_(s, .45)) - .098, tube(arm_(s, .45), arm_(s, 1)) - .064, tube(arm_(s, 1), np.array(END[who]['Hand_' + s])) - .075)], axis=0) > 0   # the forearms lean on the coat, the automatic weights mix them
_, wd = np.unique(np.round(raw, 5), axis=0, return_inverse=True); wd = wd.ravel(); nw = wd.max() + 1; ok = np.zeros(nw, bool); ok[wd] = (leg < .5) & away & ~hand & (raw[:, 2] < 1.3) & ((raw[:, 2] < 1.05) | (np.hypot(raw[:, 0] - AX[0], raw[:, 1] - AX[1]) < .215)) & ((raw[:, 1] > .05) | (armw < .3)); seed = np.zeros(nw, bool); seed[wd] = (leg < .3) & (armw < .3) & (raw[:, 2] < .74)
E_ = wd[np.concatenate([Fc[:, [0, 1]], Fc[:, [1, 2]], Fc[:, [2, 0]]])]; on = seed.copy()
for _ in range(400):
    n_ = on.copy(); n_[E_[on[E_[:, 0]], 1]] = True; n_[E_[on[E_[:, 1]], 0]] = True; n_ &= ok
    if (n_ == on).all(): break
    on = n_
coat = on[wd]; ang = np.arctan2(raw[:, 0] - AX[0], raw[:, 1] - AX[1]); rad = np.hypot(raw[:, 0] - AX[0], raw[:, 1] - AX[1]); print('coat points', coat.sum(), 'of', len(coat))
ss = lambda x: np.clip(x, 0, 1) ** 2 * (3 - 2 * np.clip(x, 0, 1)); t_ = ss((ZT - raw[:, 2]) / .14) * coat * ss((math.radians(135) - abs(ang)) / math.radians(15))
B_ = np.zeros_like(W); h1, h2 = ss((raw[:, 2] - .93) / .14), ss((raw[:, 2] - 1.08) / .14); B_[:, ix['Hips']] = 1 - h1; B_[:, ix['Spine']] = h1 * (1 - h2); B_[:, ix['Chest']] = h1 * h2; u_ = (ss((1.29 - raw[:, 2]) / .13) * coat)[:, None]; W = W * (1 - u_) + B_ * u_   # both layers of the cloth move alike
A = np.clip((ang - ANG[0]) / (ANG[1] - ANG[0]), 0, len(ANG) - 1); k0 = np.minimum(A.astype(int), len(ANG) - 2); fk = ss(A - k0); s1 = ss((ZL[1] + .05 - raw[:, 2]) / .10); s2 = ss((ZL[2] + .05 - raw[:, 2]) / .10); seg = np.stack([1 - s1, s1 * (1 - s2), s1 * s2], 1)
C = np.zeros((len(W), len(ANG) * 3)); r_ = np.arange(len(W))
for j in range(3): C[r_, k0 * 3 + j] += (1 - fk) * seg[:, j] * t_; C[r_, (k0 + 1) * 3 + j] += fk * seg[:, j] * t_
W = np.concatenate([W * (1 - t_)[:, None], C], 1); RAD = np.full((len(ANG), 4), np.nan)
for i, a_ in enumerate(ANG):
    for j, z in enumerate(ZL):
        m_ = coat & (abs(ang - a_) < .26) & (abs(raw[:, 2] - z) < .05)
        if m_.sum() > 3: RAD[i, j] = np.median(rad[m_])
for i in range(len(ANG)):   # no coat at that height there (the open front): carry on from the point below or above
    for j in (2, 1, 0): RAD[i, j] = RAD[i, j + 1] * .93 if np.isnan(RAD[i, j]) else RAD[i, j]
    for j in (1, 2, 3): RAD[i, j] = RAD[i, j - 1] * 1.07 if np.isnan(RAD[i, j]) else RAD[i, j]
print('radius', np.round(np.array(RAD, float), 2).tolist())
pt = lambda k, j: np.array([AX[0] + RAD[k][j] * np.sin(ANG[k]), AX[1] + RAD[k][j] * np.cos(ANG[k]), ZL[j]])
for k in range(len(ANG)):
    for j in range(3): b = f'Coat{k + 1}_{j + 1}'; EXTRA[b] = ('Hips' if j == 0 else f'Coat{k + 1}_{j}', pt(k, j), pt(k, j + 1)); BN.append(b); ix[b] = len(BN) - 1

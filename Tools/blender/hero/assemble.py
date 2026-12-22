"""The whole heroine as named parts, in the rest shape with closed fists, plus her skeleton and the menu pose."""
from pose import *; from hair import build as locks, shell, FR, strands_tex
UP = V(0, 0, .061 + LIFT + NECK)                                                 # face-warped base space -> rest space for the head
PIV, HEAD = V(0, -.035, 1.425 + UP[2]), 1.09                             # she has a slightly big drawn head
def big(v, z0=0., z1=1e-9): return PIV + (v - PIV) * (1 + (HEAD - 1) * ss(z0, z1, v[:, 2]))[:, None]
def two(p): v, f = p; n = normals(v, f); return join((v + n * .0005, f), (v - n * .0005, f[:, ::-1]))      # cloth seen from both sides
class Hero:
    def __init__(s, L=1, game=False):
        """game: the scabbard hangs on her left hip and the left hand is free."""
        s.B = B = Body(L); J = B.J; s.game = game; s.hold = {}; s.FM = {}; s.touch = []
        for S in 'LR': M, *_ = finger_pose(J, S, GRIP if S == 'R' else LOOSE if game else HELD, 0. if game and S == 'L' else -1.); s.FM.update(M); s.hold[S] = grip_axes(J, S, 20 if S == 'R' else 8)
        hd = lambda n, q, kind='cloth': sew(B, Part(n, q[0] + UP, q[1], kind=kind), 'Head')
        t, v = top(B), vest(B); tr = trousers(B); be = belt(tr, t); s.skin = [bare(B)]; s.cloth = [t, v, collar(B), tr] + [gloves(B, S) for S in 'LR'] + [sew(B, p, 'Foot_' + S) for S in 'LR' for p in shoe(S)] + [sew(B, be)]
        s.cloth += [sew(B, p, 'Hips') for p in buckle(be)] + [sew(B, p, 'Chest') for p in pendant(B)] + [hd('frame', glasses()[0])]; W = s.cloth[-5:-1]
        c, ax, k = s.hold['L']; s.hold['S'] = (c, -ax, k)      # the mouth is on the thumb side
        if game: s.hold['S'] = (V(.160, -.030, 1.055), unit(V(.20, .86, -.46)), unit(V(.10, -.45, -.88)))
        for pre, S, D in (('k_', 'R', katana()), ('s_', 'L', scabbard(grip=.10 if game else .086))):
            for n, (v_, f) in D.items(): s.cloth.append(sew(B, Part(pre + n, seat(v_, *s.hold['S' if S == 'L' else S]), f, v_), 'Hips' if game and S == 'L' else 'Hand_' + S))
        s.cloth.append(sew(B, s.ribbon(s.hold['S']), 'Hips' if game else 'Hand_L')); q = glasses()[1]; s.cloth.append(hd('lens', q)); s.cloth[-1].b = np.c_[q[2], np.repeat((1, -1), len(q[0]) // 2)]; s.lens = []
        T = tree(s.skin[0].v - UP, s.skin[0].f); rnd = np.random.RandomState(4); s.ink = []; s.lash = []; s.eyes = [];      # nobody sees lashes behind black shades, their tips would only stick out above
        s.T = T
        for g, S in ((1, 'L'), (-1, 'R')):
            li, la = lashes(T, g, rnd); s.lash += [hd('liner' + S, li), hd('lash' + S, la)]; s.ink.append(hd('brow' + S, brow(T, g, rnd))); v_, f, uv, th, a = eyeball(g); p = hd('eye' + S, (v_, f), 'eye'); p.uv = uv; p.t = th; p.a = a; s.eyes.append(p)
        v_, f, uv, r = locks(); p = hd('hair', (v_, f), 'hair'); p.uv = uv; p.rand = r; q = shell(); sh = hd('shell', q, 'hair'); sh.uv = np.c_[q[2][:, 0] * 0 + .5, q[2][:, 1] * .5 + .1]; sh.rand = np.zeros(len(q[0])); s.hair = [p, sh]
        for p in s.skin: p.v = p.v0 = big(p.v, 1.395 + UP[2], 1.443 + UP[2])
        for p in s.lash + s.ink + s.eyes + s.hair + [p for p in s.cloth if p.name in ('frame', 'lens')]: p.v = p.v0 = big(p.v)
        for p in s.all() + s.lash: s.fist(p)
    def all(s): return s.skin + s.cloth + s.lens + s.ink + s.eyes + s.hair
    def ribbon(s, hold):
        """Red cord ends on the scabbard."""
        c, ax, k = hold; loc = lambda *p: seat(np.array([p], float), c, ax, k)[0]; o = []
        if s.game: q = loc(.017, 0, .062); return Part('ribbon', *two(join(*[ribbon_strip([q, q + V(.012, .02 + d, -.04), q + V(.016, .035 + d, -h * .6), q + V(.018, .05 + d, -h)], .0085, 16, (1, 0, 0), .5) for d, h in ((-.012, .27), (.020, .22))])))
        for a, b, w in (((.012, -.020, .062), (.040, -.055, .20), .0065), ((.010, .022, .062), (.052, .020, .17), .0060)):
            P0, P3 = loc(*a), loc(*b); d = P3 - P0; o.append(ribbon_strip([P0, P0 + d * .30 + V(.012, -.012, .010), P0 + d * .65 + V(.004, -.016, 0), P3], w, 16, k, .35))
        return Part('ribbon', *two(join(*o)))
    def fist(s, p):
        """Fingers close around what she holds and from then on belong to the hand."""
        N = s.B.N; fi = [i for i, n in enumerate(N) if n in s.FM]
        p.vr = p.v; p.v = skin_to(p.v, p.W, N, s.FM) if p.W[:, fi].any() else p.v      # vr: cloth with folds before the hand closes, the shape textures are made on
        if p.name == 'skin' or p.name.startswith('glove'):      # flesh gives way to a handle and closes the last millimetres around it
            for S in 'R' if s.game else 'LR':
                h = np.flatnonzero(p.W[:, [i for i, n in enumerate(N) if n[-2:] == '_' + S and (n in s.FM or n.startswith('Hand'))]].sum(1) > .6); q = p.v[h]; n = normals(p.v, p.f)[h]
                d, o = handle(q, s.hold[S], S); face = ss(.05, .35, -(n * o).sum(1)); pull = np.where(d < .0004, d - .0004, (d - .0004) * face * ss(.0240, .0150, d)); p.v = p.v.copy(); p.v[h] = q - o * pull[:, None]
                s.touch.append((S, np.array(N)[p.W[h].argmax(1)], q, d, p.v[h], handle(p.v[h], s.hold[S], S)[0], np.abs((p.v[h] - s.hold[S][0]) @ s.hold[S][1])))
        W = p.W.copy()
        for i in fi: W[:, N.index('Hand_' + N[i][-1])] += W[:, i]; W[:, i] = 0
        p.W = W
def contact_faults(H):
    """The fist is closed: the palm and every finger pad within 3 mm of what they hold, nothing more than 2 mm inside it. Pads are measured before the flesh gives way, so the bones alone must bring them there."""
    r = []; low = lambda d, k=6: np.sort(d)[:k].mean() * 1000
    for S in sorted({t[0] for t in H.touch}):
        T = [t for t in H.touch if t[0] == S]; b, q, d, v, e, x = (np.concatenate([t[i] for t in T]) for i in range(1, 7)); m = {'palm': low(e[(b == 'Hand_' + S) & (x < .04)], 20)}
        for n in ('Index', 'Middle', 'Ring', 'Pinky') + (('Thumb',) if S == 'L' else ()): m[n] = low(d[b == f'{n}3_{S}'])
        if S == 'R': t = v[b == 'Thumb3_R']; w = v[np.isin(b, ['Middle2_R', 'Middle3_R'])]; m['Thumb to the middle finger'] = low(np.linalg.norm(t[:, None] - w[None], axis=2).min(1), 3)
        m['deepest'] = min(0, e.min() * 1000); print('contact', S, {k: round(float(y), 1) for k, y in m.items()}); r += [f'{S} {k} {y:.1f} mm' for k, y in m.items() if not -2 <= y <= 3]
    return r
def lids(H, p):
    """Weights of the upper lids: 1 on the edge, fading out under the brow."""
    q = p.b if p.kind == 'skin' else p.v0 - UP; w = np.zeros((len(p.v), 2))
    for i, g in ((0, 1), (1, -1)):
        if p.kind == 'skin': u = np.c_[q[:, 0] * g, q[:, 1:]] - EYE; r = np.hypot(u[:, 0] / 1.35, u[:, 2]); w[:, i] = ss(.0150, .0092, r) * ss(-.0010, .0008, u[:, 2] - .0012 * ss(.006, .013, np.abs(u[:, 0]))) * (u[:, 1] < .004) * ss(.0215, .0175, np.abs(u[:, 0]))
        elif p.name == 'liner' + 'LR'[i]: w[:, i] = 1
        elif p.name == 'lash' + 'LR'[i]: w[:78 * 8, i] = 1            # the first 78 hairs are the upper ones
    return w

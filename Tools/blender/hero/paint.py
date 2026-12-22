"""Hand of the painter: colour, gloss and fine relief of every part as functions of the place on it."""
from clothes import *
from body import _F
M = lambda c, h, k: c + (hexc(h) - c) * np.clip(k, 0, 1)[:, None]
def mirror(b): return np.c_[np.abs(b[:, 0]), b[:, 1:]]
def brushy(p, s=1., seed=0):
    """Long slanted strokes, -1..1."""
    q = np.c_[p[:, 0] * 22 + p[:, 2] * 9, p[:, 1] * 22, p[:, 2] * 60 - p[:, 0] * 26] * s; return .65 * noise(q, seed) + .35 * noise(q * 2.3, seed + 1)
line = lambda d, w=.0008: ga(d, w)
def dash(d, along, w=.0007, per=.0058): return ga(d, w) * ss(.18, .32, np.abs(np.mod(along / per, 1) - .5))
def flds(name, b, p):
    """Distances to the edges and seams of a garment, metres; >= 0 inside."""
    ax = np.abs(b[:, 0]); z = b[:, 2]
    if name == 'vest': return dict(front=np.where(b[:, 1] < -.02, np.abs(p[:, 0]) - vest_open(b), 1), arm=np.where(z > 1.232, arm_x(b, .163, .016) - .016 * ga(z - 1.238, .016) - ax, np.where(z > 1.20, side_x(b) - ax + (1.232 - z) * .8, 1)), hem=z - .996, yoke=np.where(b[:, 1] > .0, z - 1.318, 1), side=np.where(z < 1.24, b[:, 1] + .012, 1), dart=np.where(b[:, 1] < -.03, ax - .118 - .02 * (z - 1.1), 1))
    if name == 'top': return dict(neck=neck_v(b) - z, arm=np.where(z > 1.232, arm_x(b, .149, .010) - ax, 1), side=b[:, 1] + .012)
    if name == 'trousers':
        cy = np.interp(z, [.07, .25, .49, .75, .95], [.045, .040, -.004, -.008, -.02]); cx = np.interp(z, [.07, .25, .49, .75, .95], [.124, .121, .103, .090, .0]); return dict(out=np.where(ax > cx, b[:, 1] - cy, 1), inn=np.where((ax < cx) & (z < .79), b[:, 1] - cy, 1), mid=np.where(z > .81, b[:, 0], 1), hem=z - .070, k1=np.where(b[:, 1] < cy, z - .560 - .5 * (ax - cx) ** 2 * 60 * .02, 1), k2=np.where(b[:, 1] < cy, z - .425 + .5 * (ax - cx) ** 2 * 60 * .02, 1), pocket=np.where((b[:, 1] < -.01) & (z > .872) & (z < .965), (ax - .072) - (.965 - z) * .62, 1), fly=np.where((b[:, 1] < 0) & (z > .855), (b[:, 0] - .021) + .30 * ss(.885, .855, z) * .06, 1), back=np.where((b[:, 1] > .02) & (z > .89), z - .932 + .25 * ax, 1))
    return {}
BADGE = (.1085, 1.236, .0185, .0128); EMB = (0, 1.232, .050, .034)       # x, z, half sizes: chest badge and the big one on the back
def envelope(u, w):
    """u, w in -1..1: mask of the paper, ink lines, border."""
    a = np.maximum(np.abs(u), np.abs(w)); fl = np.abs(u) * 1.02 - .12; k = .10; ink = np.maximum(ga(w - fl, k * .55), ga(np.abs(u) - (1 - (w + 1) * .85), k * .40) * (w < fl) * .55); return ss(1.03, .97, a), np.maximum(ink * (a < 1), ss(.86, .93, a) * (a < 1.02)), ss(1.22, 1.16, a)
def height(p_, p, b):
    """Relief in metres: folds of the part plus seams, stitches, patches."""
    n = p_.name.rstrip('LR'); h = p_.fold(p) if p_.fold else np.zeros(len(p)); d = flds(n, b, p); z = b[:, 2]; al = np.arctan2(b[:, 0], -b[:, 1] - .03) * .13
    if n == 'vest':
        h += .0012 * ss(.0085, .0065, d['front']) + .0012 * ss(.0075, .0055, d['arm']) + .0010 * ss(.031, .029, d['hem']); h -= .0012 * line(d['yoke'], .0011) + .0010 * line(d['side'], .0010) + .0009 * line(d['dart'], .0009)
        for k, a in (('front', z), ('arm', z + b[:, 1]), ('hem', al)): h -= .0005 * dash(d[k] - (.0115 if k != 'hem' else .0265), a)
        h -= .0004 * dash(d['yoke'] - .005, al); u, w = (b[:, 0] - BADGE[0]) / BADGE[2], (z - BADGE[1]) / BADGE[3]; h += .0014 * envelope(u, w)[2] * (b[:, 1] < -.02); u, w = b[:, 0] / EMB[2], (z - EMB[1]) / EMB[3]; h += .0010 * envelope(u, w)[2] * (b[:, 1] > .02)
    elif n == 'top': h += .0010 * ss(.0085, .0065, d['neck']); h -= .0004 * dash(d['neck'] - .0065, al * .8) + .0007 * line(d['side'], .0009)
    elif n == 'trousers':
        for k in ('out', 'inn', 'mid', 'k1', 'k2', 'pocket', 'back'): h -= .0011 * line(d[k], .0010); 
        for k in ('out', 'k1', 'k2', 'pocket', 'back'): h -= .0004 * dash(d[k] - .0045, z if k == 'out' else al)
        h -= .0005 * dash(d['fly'], z) ; h += .0008 * ss(.0165, .0150, d['hem']) + .00006 * noise(p * (260, 260, 120), 4) * ss(.5, 1, np.abs(noise(p * 14, 5)) + .5)
    elif n == 'glove':
        q = mirror(b); t = (q - V(.335, -.022, .872)) @ unit(V(.054, -.044, -.088)); h += .0013 * ss(-.027, -.0255, t) * ss(-.006, -.0075, t); h -= .0008 * line(t - .046, .0010) * (q[:, 0] > 0) + .0004 * dash(t + .0245, q[:, 1]) + .0004 * dash(t + .0095, q[:, 1])
    elif n == 'shoe': y = b[:, 1]; h -= .0010 * line(y + .118 + .10 * (np.abs(b[:, 0]) - .143) ** 2 * 60, .0010) + .0004 * dash(y + .1135 + .10 * (np.abs(b[:, 0]) - .143) ** 2 * 60, b[:, 0]) + .0009 * line(y - .012 + (z - .08) * .35, .0010); h += .0008 * noise(p * (120, 200, 90), 2) * ga(y + .070, .018) * ss(.03, .06, z)
    elif n == 'k_hilt': pass
    return h
def nails(p, J, S):
    """0..1 on finger nails, our rest space."""
    m = np.zeros(len(p)); g = 1 if S == 'L' else -1
    for k in _F:
        a, t = (np.array(x) for x in J[f'{k}3_{S}'][:2]); d = unit(t - a); L = np.linalg.norm(t - a); q = p - a; u = (q @ d) / L; back = V(g * .92, 0, .38) if k != 'Thumb' else unit(V(g * .55, -.35, .75)); back = unit(back - d * (back @ d)); s = np.cross(d, back); x = q @ s; y = q @ back; r = .0044 if k != 'Pinky' else .0037; m = np.maximum(m, ss(1.0, .80, np.sqrt((x / r) ** 2 + ((u - .80) / .36) ** 2)) * (y > .0012))
    return m
BOLT = np.array([(.2, 1.), (1., 1.), (.35, .22), (.95, .22), (-.65, -1.), (-.12, -.10), (-.75, -.10)])
def inside(P, x, y):
    c = np.zeros(len(x), bool); d = np.full(len(x), 9.); j = len(P) - 1
    for i in range(len(P)):
        a, b = P[i], P[j]; c ^= ((a[1] > y) != (b[1] > y)) & (x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1] + 1e-12) + a[0]); e = b - a; t = np.clip(((x - a[0]) * e[0] + (y - a[1]) * e[1]) / (e @ e), 0, 1); d = np.minimum(d, np.hypot(x - a[0] - t * e[0], y - a[1] - t * e[1])); j = i
    return np.where(c, d, -d)
def skin_all(b, p, n, J):
    c = skin(b, n); g = np.abs(b[:, 0]); arm = (g > .14) & (b[:, 2] < 1.33); hnd = arm & (b[:, 2] < .88); q = mirror(b); el = V(.236, .055, 1.068)
    c = M(c, '#dd9a80', .50 * blob(q, el, (.030, .030, .036)) + .30 * arm * ss(.2, -.8, n[:, 0] * np.sign(b[:, 0])) + .25 * hnd); c = M(c, '#f6cfb2', .35 * arm * ss(.4, .95, n[:, 0] * np.sign(b[:, 0])))
    for k in _F: tip = np.array(_F[k][3]); jn = np.array(_F[k][1 if k != 'Thumb' else 2]); c = M(c, '#e08f7c', .55 * blob(q, tip, (.010, .010, .011)) + .40 * blob(q, jn, (.009, .009, .008)))
    c = M(c, '#d18b74', .45 * ss(1.445, 1.415, b[:, 2]) * ss(1.36, 1.385, b[:, 2]) * (b[:, 1] < -.03)); c = M(c, '#f7d3b6', .30 * ga(b[:, 2] - 1.352, .006) * (g > .02) * (g < .13) * (b[:, 1] < 0))      # under the jaw, collar bones
    m = np.maximum(nails(p, J, 'L'), nails(p, J, 'R')); c = mix(c, hexc('#2a1a26'), m[:, None]); s = BOLT; y, z = -(b[:, 1] - .018) / .020, (b[:, 2] - 1.222) / .040; k = np.where((b[:, 0] > .15) & (n[:, 0] > .15), inside(s, y * .9, z), -1.); t = ss(-.03, .05, k) * .86; c = mix(c, hexc('#33284a') * (1 + .10 * noise(b * 300, 9))[:, None], t[:, None]); return np.clip(c, 0, 1), m
def color(P, p, b, n, h, uv=None, L=None):
    """-> rgb (sRGB), smoothness, metal. L: local prop coordinates for the katana."""
    nm = P.name.rstrip('LR'); N = len(p); f = lambda q: np.tile(hexc(q), (N, 1)); d = flds(nm, b, p); z = b[:, 2]; al = np.arctan2(b[:, 0], -b[:, 1] - .03) * .13; br = brushy(p, 1., 3); r = ss(.0004, .0026, h); v = ss(-.0002, -.0016, h); g = np.full(N, .3); mt = np.zeros(N)
    if nm == 'vest':
        c = f('#e9ad1d'); c = M(c, '#c07c12', .75 * ss(1.18, .99, z) + .40 * v + .10); c = M(c, '#ffd55c', .55 * ss(1.24, 1.36, z) + .45 * r); c *= (1 + .07 * br)[:, None]; c = M(c, '#8a5410', .55 * line(d['yoke'], .002) + .5 * line(d['side'], .002) + .45 * line(d['dart'], .0018))
        for k, a in (('front', z), ('arm', z + b[:, 1])): c = M(c, '#fff0b8', .55 * dash(d[k] - .0115, a, .0008))
        blk = np.maximum.reduce([ss(.030, .0285, d['hem']), ss(.0072, .0060, d['arm']), ss(.0078, .0066, d['front'])]); k = f('#23222d') * (1 + .10 * br)[:, None]; k = M(k, '#565d76', .55 * ss(.4, 1, n[:, 2]) + .5 * ss(.0035, .0015, d['front']) + .4 * ss(.0025, .0005, d['arm']) + .55 * dash(d['hem'] - .0265, al, .0008)); c = mix(c, k, blk[:, None]); g = .34 + .12 * blk
        for (x0, z0, w, hh), side in ((BADGE, b[:, 1] < -.02), (EMB, b[:, 1] > .02)): u, w_ = (b[:, 0] - x0) / w, (z - z0) / hh; pa, ink, bd = envelope(u, w_); bd = bd * side; e = M(f('#ece4d6'), '#b9aeb4', .5 * ss(.4, -1, w_)); e = M(e, '#33283c', ink); e = mix(f('#2a2433'), e, pa[:, None]); c = mix(c, e, bd[:, None])
        inn = L is None and P.pid is not None
    elif nm == 'top':
        c = f('#8a2a45'); c = M(c, '#4c1429', .62 * ss(1.17, .98, z) + .55 * v + .3 * ss(.10, .15, np.abs(b[:, 0]))); c = M(c, '#b34a62', .40 * ss(1.20, 1.31, z) * (b[:, 1] < 0) + .5 * r); c *= (1 + .07 * br + .03 * noise(p * (900, 900, 120), 12))[:, None]; e = ss(.0092, .0075, d['neck']); c = mix(c, f('#5a1830') * (1 + .06 * br)[:, None], e[:, None]); c = M(c, '#c9707f', .5 * dash(d['neck'] - .0065, al * .8, .0007) + .35 * ss(.0018, .0004, d['neck'])); g[:] = .22
    elif nm == 'trousers':
        c = f('#1b1a24'); fr = -n[:, 1]; c = M(c, '#3d4560', .55 * ss(.3, .95, fr) * (.5 + .5 * ss(.2, .9, r + .3)) + .35 * r); c = M(c, '#3a2430', .35 * ss(.1, .9, n[:, 1]) + .25 * ss(.35, .10, z)); c = M(c, '#0c0b12', .8 * v + .35 * ss(.80, .86, z) * ss(.05, .0, np.abs(b[:, 0]))); c *= (1 + .10 * br)[:, None]
        for k in ('out', 'inn', 'mid', 'k1', 'k2', 'pocket', 'back'): c = M(c, '#08070d', .8 * line(d[k], .0014))
        for k in ('out', 'k1', 'k2', 'pocket', 'back'): c = M(c, '#5a6380', .55 * dash(d[k] - .0045, z if k == 'out' else al))
        c = M(c, '#5a6380', .5 * dash(d['fly'], z)); g = .70 + .07 * br - .16 * v - .12 * ss(.018, .012, d['hem'])
    elif nm == 'collar':
        u, t = b[:, 0], b[:, 1]; c = f('#24232e') * (1 + .10 * br)[:, None]; c = M(c, '#4a5068', .45 * ss(.2, 1, n[:, 2]) + .35 * r); e = np.minimum(np.minimum(u, 1 - u) * .42, (1 - t) * .10); c = M(c, '#6a728c', .85 * ga(e - .0055, .0011) * (t > .25)); c = M(c, '#4c5268', .5 * ss(.0020, .0004, e)); g[:] = .42
    elif nm == 'belt': c = M(f('#5f3b25'), '#8d5e3a', .4 + .4 * br); e = np.abs(z - z.mean()); zz = p[:, 2] - .5 * (p[:, 2].min() + p[:, 2].max()); c = M(c, '#2c170f', .8 * ss(.0125, .0165, np.abs(zz)) + .8 * line(np.abs(zz) - .0118, .0008)); c = M(c, '#d9a86a', .5 * dash(np.abs(zz) - .0118, np.arctan2(p[:, 0], -p[:, 1]) * .14)); a = np.arctan2(p[:, 0], -p[:, 1]) * .14; hole = ss(.0026, .0018, np.hypot(np.mod(a + .012, .024) - .012, zz)) * (np.abs(a) > .035) * (np.abs(a) < .11); c = M(c, '#140a08', hole); g[:] = .5
    elif nm == 'glove': q = mirror(b); t = (q - V(.335, -.022, .872)) @ unit(V(.054, -.044, -.088)); c = f('#25232e') * (1 + .12 * br)[:, None]; c = M(c, '#565b74', .45 * ss(.3, 1, n[:, 0] * np.sign(b[:, 0])) + .4 * ga(t - .098, .008) * ss(.2, .8, n[:, 0] * np.sign(b[:, 0]))); st = ss(-.027, -.0255, t) * ss(-.006, -.0075, t); c = mix(c, f('#15141b'), .8 * st[:, None]); c = M(c, '#6d7390', .6 * dash(t + .0245, q[:, 1]) + .6 * dash(t + .0095, q[:, 1])); stud = ss(.0052, .0044, np.hypot(t + .0165, (q[:, 1] + .024))) * (n[:, 0] * np.sign(b[:, 0]) > .4); c = M(c, '#e2b04a', stud); g = .46 + .3 * stud; mt = stud
    elif nm == 'shoe': y = b[:, 1]; c = f('#1a1922') * (1 + .10 * br)[:, None]; c = M(c, '#4b5470', .55 * ga(y + .135, .022) * ss(.3, .9, n[:, 2]) + .3 * ss(.5, 1, n[:, 2])); k = y + .118 + .10 * (np.abs(b[:, 0]) - .143) ** 2 * 60; c = M(c, '#07060b', .85 * line(k, .0014) + .8 * line(y - .012 + (z - .08) * .35, .0014)); c = M(c, '#6a728e', .6 * dash(k - .0045, b[:, 0])); g = .74 + .06 * br
    elif nm == 'sole': c = M(f('#0f0e14'), '#3b3a48', .5 * ss(.3, 1, np.abs(n[:, 0]))); g[:] = .35
    elif nm == 'heel': c = f('#17161f') * (1 + .16 * np.sin(p[:, 2] * 900))[:, None]; g[:] = .55
    elif nm in ('buckle', 'k_guard', 'k_collar_', 'k_pommel', 'k_ferrule', 's_mouth', 's_tipcap', 'chain'):
        c = M(f('#d9a23c'), '#fbe08a', .5 + .5 * br); c = M(c, '#7a4a14', .6 * ss(.2, -.9, n[:, 2]) * (nm == 'buckle')); g[:] = .72; mt[:] = 1
        if nm == 'k_guard' and L is not None: a = np.arctan2(L[:, 1], L[:, 0]); q = np.hypot(L[:, 0], L[:, 1]); k = ss(.0225, .0235, q) * ss(.0285, .0275, q) * ss(-.15, .15, np.sin(a * 8)); c = M(c, '#5a3410', .75 * k + .7 * line(q - .0305, .0007)); mt = 1 - .3 * k
    elif nm == 'plate': c = f('#2a1c18'); g[:] = .6
    elif nm == 'gem': c = M(f('#b3162a'), '#ff6a5a', ss(.1, 1, n[:, 2]) * .8); c = M(c, '#5c0616', ss(0, -1, n[:, 2]) * .7); g[:] = .95
    elif nm == 'frame': c = M(f('#0d0c12'), '#3a3c4c', .6 * ss(.4, 1, n[:, 2])); g[:] = .8
    elif nm == 'k_blade' and L is not None:
        zz = (L[:, 2] - .06) / BLADE; w = .0152 * (1 - .25 * zz.clip(0, 1)); q = (L[:, 1] - sori(zz * BLADE)) / w; c = M(f('#aab4c8'), '#e9eef8', .45 + .4 * ss(.2, .32, q)); ham = q + .52 + .10 * np.sin(zz * 95) + .05 * np.sin(zz * 41 + 1); c = M(c, '#f7faff', ss(.06, -.06, ham)); c = M(c, '#7f8aa3', .55 * line(q - .28, .05) + .25 * ga(ham, .05)); c = M(c, '#8a94b0', .35 * ss(.35, 1, zz)); g = .82 - .25 * ss(.06, -.06, ham); mt[:] = 1
    elif nm == 'k_hilt' and L is not None:
        a = np.arctan2(L[:, 0], -L[:, 1]) / np.pi; t = L[:, 2] / .0275; s1, s2 = np.mod(t + a, 1), np.mod(t - a, 1); w = np.maximum(ss(.36, .30, np.abs(s1 - .5)), ss(.36, .30, np.abs(s2 - .5))); over = np.sin(t * np.pi * 2) > 0; c = f('#efb521'); c = M(c, '#a86a10', .7 * np.maximum(ga(np.abs(s1 - .5) - .30, .05), ga(np.abs(s2 - .5) - .30, .05)) + .25 * (br > 0)); k = f('#15131c'); c = mix(k, c, w[:, None]); g[:] = .3
    elif nm == 's_sheath': c = M(f('#181621'), '#3a3f5c', .5 * ss(.4, 1, np.abs(n[:, 0])) + .2 * (br > .3)); g[:] = .88
    elif nm in ('s_cordband', 'ribbon'): c = M(f('#c3271f'), '#ff6a4a', .5 + .5 * br); c = M(c, '#6d0f12', .7 * ss(.1, -.7, br)); g[:] = .35
    else: c = f('#23222d')
    return np.clip(c, 0, 1), np.clip(g, 0, 1), np.clip(mt, 0, 1)

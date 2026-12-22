"""Glasses, katana, scabbard, pendant, buckle, badge."""
from lib import *
def glasses(n=40):
    """Thin black rectangular frame, two lenses."""
    def bend(p):   # wraps slightly around the face and leans in at the bottom
        p = p.copy(); p[:, 1] += 3.2 * p[:, 0] ** 2 + (p[:, 2] - 1.545) * .10; return p
    parts = []; lens = []; w, h, r, e = .0232, .0128, .0050, V(.0345, -.1490, 1.5325)
    for s in (1, -1):
        L = []
        for a in np.linspace(0, 2 * np.pi, n, endpoint=False):
            c, q = math.cos(a), math.sin(a); k = 5.; m = (abs(c) ** k + abs(q) ** k) ** (-1 / k); x, z = c * m, q * m; L.append((x * w * (1 - .035 * (z < 0) * -z), 0, z * h))
        L = np.array(L); L[:, 0] *= s; P = bend(L + e * (s, 1, 1)); C = np.vstack([P, P[:2]]); th = .00085 + .0004 * ss(0, h, np.r_[L[:, 2], L[:2, 2]]); v, f, uv = tube(C, np.c_[th, th * 1.35], 8, False, flat=3.); parts.append((v, f)); c = P.mean(0); k = len(P); lens.append((np.vstack([P, c]), np.array([[i, (i + 1) % k, k, k] if s < 0 else [(i + 1) % k, i, k, k] for i in range(k)])))
        hinge = V(s * (e[0] + w + .0006), e[1], e[2] + h * .55); P = bend(np.array([hinge])); a = P[0]; arm = spline([a, a + V(s * .0035, .006, 0), V(s * .0655, -.10, 1.5405), V(s * .0700, -.060, 1.5415), V(s * .0705, -.030, 1.5380), V(s * .068, -.018, 1.525)], 18); v, f, uv = tube(arm, (.0008, .0017), 6, flat=3., side=(s, 0, 0)); parts.append((v, f))
        pad = spline([V(s * .0115, e[1] + .002, 1.5290), V(s * .0100, e[1] + .0055, 1.5262), V(s * .0088, e[1] + .0072, 1.5225)], 5); v, f, uv = tube(pad, [.0004, .0006, .0012, .0016, .0008], 6); parts.append((v, f))
    b = bend(spline([V(-.0118, e[1], 1.5365), V(-.005, e[1] - .0008, 1.5392), V(.005, e[1] - .0008, 1.5392), V(.0118, e[1], 1.5365)], 12)); v, f, uv = tube(b, (.0010, .0011), 8, flat=3.); parts.append((v, f)); return join(*parts), join(*lens)

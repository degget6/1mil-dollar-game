using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Night.City
{
    // Vehicles: one sheet-metal builder and five bodies. Local space: +z is the front, the wheels stand on y = 0.
    public static partial class CityGenerator
    {
        class Body { public float L, W, belt, roof, r, ax0, ax1, zb0, zb1, zr0, zr1, wb, wr; public int bays, metal; public (float z, float top, float w)[] prof; } // cabin foot zb, cabin top zr, bays = side windows, metal = closed bays from the back
        static readonly Body Sedan = new() { L = 2.2f, W = 0.9f, belt = 0.91f, roof = 1.40f, r = 0.34f, ax0 = -1.35f, ax1 = 1.38f, zb0 = -1.5f, zb1 = 0.98f, zr0 = -0.95f, zr1 = 0.2f, wb = 0.93f, wr = 0.73f, bays = 2, prof = new[] { (-2.2f, 0.60f, 0.84f), (-2.12f, 0.80f, 0.92f), (-1.95f, 0.88f, 0.97f), (-1.4f, 0.91f, 1f), (0.95f, 0.91f, 1f), (1.5f, 0.86f, 0.99f), (1.92f, 0.79f, 0.96f), (2.11f, 0.71f, 0.91f), (2.2f, 0.57f, 0.84f) } };
        static readonly Body Hatch = new() { L = 1.85f, W = 0.88f, belt = 0.92f, roof = 1.47f, r = 0.33f, ax0 = -1.18f, ax1 = 1.18f, zb0 = -1.72f, zb1 = 0.82f, zr0 = -1.35f, zr1 = 0.1f, wb = 0.93f, wr = 0.75f, bays = 2, prof = new[] { (-1.85f, 0.62f, 0.86f), (-1.79f, 0.82f, 0.93f), (-1.62f, 0.91f, 0.98f), (-1.0f, 0.92f, 1f), (0.8f, 0.92f, 1f), (1.28f, 0.88f, 0.99f), (1.6f, 0.81f, 0.96f), (1.77f, 0.72f, 0.91f), (1.85f, 0.58f, 0.84f) } };
        static readonly Body Van = new() { L = 2.4f, W = 0.95f, belt = 1.04f, roof = 2.02f, r = 0.36f, ax0 = -1.5f, ax1 = 1.52f, zb0 = -2.33f, zb1 = 1.75f, zr0 = -2.26f, zr1 = 0.98f, wb = 0.98f, wr = 0.89f, bays = 3, metal = 2, prof = new[] { (-2.4f, 0.9f, 0.94f), (-2.33f, 1.02f, 0.985f), (-1.0f, 1.04f, 1f), (1.3f, 1.04f, 1f), (1.85f, 0.99f, 0.985f), (2.18f, 0.88f, 0.95f), (2.34f, 0.75f, 0.9f), (2.4f, 0.6f, 0.85f) } };
        static readonly Body Bus = new() { L = 3.9f, W = 1.2f, belt = 1.32f, roof = 2.62f, r = 0.46f, ax0 = -2.35f, ax1 = 2.45f, zb0 = -3.8f, zb1 = 3.8f, zr0 = -3.7f, zr1 = 3.55f, wb = 0.975f, wr = 0.92f, bays = 6, prof = new[] { (-3.9f, 1.05f, 0.88f), (-3.8f, 1.28f, 0.96f), (-3.5f, 1.32f, 1f), (3.5f, 1.32f, 1f), (3.8f, 1.26f, 0.96f), (3.9f, 1.0f, 0.88f) } };
        static readonly string[] CarCols = { "#a5322a", "#c08a2c", "#2c7078", "#3f5a94", "#6b2f45", "#cfc6b4", "#56774a", "#30353f", "#b0582e", "#7f8a96" };
        static readonly Color Rubber = C("#14161c"), Chrome = S("#949ca6"), Hollow = C("#0a0c12");
        static int carMax, carCount;

        // A window with a sunken frame. a b = bottom edge, c over b, d over a. glass: 0 whole, 1 smashed, 2 sheet metal, 3 hole
        static void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color body, int glass, Rnd r, float foot)
        {
            Vector3 n = Vector3.Cross(b - a, d - a).normalized, mid = (a + b + c + d) / 4; if (Vector3.Dot(n, mid - V3(0, mid.y, 0)) < 0) n = -n;
            if (glass == 2) { g.Quad(a, b, c, d, n, body, Mul(body, 1.06f)); return; }
            float u = 0.055f / Mathf.Max((b - a).magnitude, 0.2f), h = (d - a).magnitude, v0 = foot / h, v1 = 1 - 0.05f / h; Vector3 P(float s, float t, float deep) => Vector3.Lerp(Vector3.Lerp(a, b, s), Vector3.Lerp(d, c, s), t) - n * deep; Vector3 I(float s, float t, float deep) => P(Mathf.Lerp(u, 1 - u, s), Mathf.Lerp(v0, v1, t), deep);
            var q = new[] { a, b, c, d }; var i = new[] { I(0, 0, 0.035f), I(1, 0, 0.035f), I(1, 1, 0.035f), I(0, 1, 0.035f) }; var rim = Mul(body, 0.4f); for (int k = 0; k < 4; k++) g.Quad(q[k], q[(k + 1) % 4], i[(k + 1) % 4], i[k], n, body, rim);
            if (glass == 0) { g.Quad(i[0], i[1], i[2], i[3], n, S("#131c2a"), S("#3a5670")); g.Quad(I(0.16f, 0, 0.028f), I(0.34f, 0, 0.028f), I(0.62f, 1, 0.028f), I(0.44f, 1, 0.028f), n, S("#2a4054"), S("#688aa2")); return; }
            g.Quad(i[0], i[1], i[2], i[3], n, Hollow, C("#151a24")); if (glass == 3) return;
            void Shard(float s0, float t0, float s1, float t1, float s2, float t2) { var col = S("#7d9db0"); int k = g.V(I(s0, t0, 0.02f), n, col); g.V(I(s1, t1, 0.02f), n, col); g.V(I(s2, t2, 0.02f), n, Mul(col, 1.3f)); g.T(k, k + 1, k + 2); }
            for (int k = 0; k < 3; k++) { float s = k / 3f; Shard(s, 0, s + 0.333f, 0, s + r.F(0.05f, 0.3f), r.F(0.12f, 0.42f)); Shard(s, 1, s + 0.333f, 1, s + r.F(0.05f, 0.3f), 1 - r.F(0.1f, 0.35f)); } Shard(0, 0, 0, 1, r.F(0.08f, 0.2f), r.F(0.3f, 0.7f)); Shard(1, 0, 1, 1, 1 - r.F(0.08f, 0.2f), r.F(0.3f, 0.7f));
        }
        static void Wheel(float s, float x, float z, float r)
        {
            g.Cyl(V3(s * (x - 0.2f), r, z), V3(s * x, r, z), r, 10, Rubber); g.Cyl(V3(s * x, r, z), V3(s * (x + 0.025f), r, z), r * 0.66f, r * 0.58f, 8, S("#5d6672"), Chrome);
            for (int k = 0; k < 5; k++) { float t = k * Mathf.PI * 0.4f + z, c = Mathf.Cos(t), n = Mathf.Sin(t); Vector3 o = V3(s * (x + 0.03f), r, z), e = V3(0, c, n) * r, f = V3(0, -n, c) * r * 0.1f; g.Quad(o + e * 0.28f - f * 0.6f, o + e * 0.28f + f * 0.6f, o + e * 0.5f + f, o + e * 0.5f - f, Vector3.right * s, C("#20242c")); }
        }

        static bool Car(Vector2 p, float yaw, string col, int type, bool hazard = false, float margin = 0.15f)
        {   // 0 sedan 1 hatch 2 van 3 taxi 4 old bus
            var d = type == 1 ? Hatch : type == 2 ? Van : type == 4 ? Bus : Sedan; float L = d.L, W = d.W; var size = V2(W * 2 + 0.1f, L * 2); if (!Free(p, size, yaw, margin)) return false;
            var r = new Rnd(Mathf.RoundToInt(p.x * 73 + p.y * 311)); bool medic = type == 2 && col == "#cfc6b4"; float wreck = r.F(); int side = r.P(0.5f) ? 1 : -1, smashed = wreck < 0.3f ? r.I(0, 2 + d.bays * 2) : -1; float hinge = d.ax1 - d.r - 0.13f, doorL = 0.98f; Vector2 doorAt = Off(p, yaw, side * (W + 0.5f), hinge - 0.3f);
            bool open = type != 4 && (wreck > 0.87f || type == 3 && hazard) && Free(doorAt, V2(0.9f, 0.8f), yaw, 0); At(p, yaw); int before = g.Tris; Color body = S(col), up = type == 4 ? S("#c9bfa6") : body;

            // shell: slices along z that follow the wheel arches; the closed bottom is the dark underside
            float sill = type == 4 ? 0.36f : 0.25f, R = d.r + 0.075f; (float top, float w) At_(float z) { int k = 0; while (k < d.prof.Length - 2 && z > d.prof[k + 1].z) k++; var (z0, t0, w0) = d.prof[k]; var (z1, t1, w1) = d.prof[k + 1]; float t = Mathf.InverseLerp(z0, z1, z); return (Mathf.Lerp(t0, t1, t), Mathf.Lerp(w0, w1, t)); }
            Vector3[] Slice(float z)
            {
                var (top, w) = At_(z); w *= W; float lo = sill + (L - Mathf.Abs(z) < 0.1f ? 0.1f : 0); foreach (float a in new[] { d.ax0, d.ax1 }) { float dz = Mathf.Abs(z - a); if (dz < R) lo = Mathf.Max(lo, d.r + Mathf.Sqrt(R * R - dz * dz)); }
                float sh = top - 0.07f, m = Mathf.Lerp(lo, sh, 0.45f); var h = new[] { V3(w * 0.95f, lo, z), V3(w * 0.985f, lo + 0.045f, z), V3(w, m, z), V3(w * 0.985f, sh, z), V3(w * 0.93f, top - 0.012f, z), V3(w * 0.5f, top + 0.03f, z) }; return h.Concat(h.Reverse().Select(q => V3(-q.x, q.y, q.z))).ToArray();
            }
            var zs = new List<float>(d.prof.Select(q => q.z)); foreach (float a in new[] { d.ax0, d.ax1 }) foreach (float k in new[] { -1.0f, -0.92f, -0.5f, 0.5f, 0.92f, 1.0f }) zs.Add(a + k * R); zs.Sort(); for (int k = zs.Count - 2; k > 0; k--) if (zs[k + 1] - zs[k] < 0.03f) zs.RemoveAt(k);
            var rings = zs.Select(Slice).ToList(); var bottom = new HashSet<Vector3>(); foreach (var q in rings) { bottom.Add(q[0]); bottom.Add(q[^1]); } g.Loft(rings, body, true, q => bottom.Contains(q) ? Rubber : q.y > d.belt - 0.09f ? Mul(body, 1.1f) : q.y < 0.42f ? Mul(body, 0.72f) : body);
            g.Box(V3(0, 0.42f, 0), V3(W * 2 - 0.5f, 0.44f, L * 2 - 0.35f), Hollow, 2);
            foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { d.ax0, d.ax1 }) Wheel(s, W - 0.035f, z, d.r);

            // cabin: panes between body-coloured pillars, corners cut
            float yb = d.belt - 0.03f, wb = W * d.wb, wr = W * d.wr, cb = type == 4 ? 0.18f : 0.13f; int pane = 0; int G() => pane++ == smashed ? 1 : 0; Vector3 F(float s, float x, float z) => V3(s * x, yb, z); Vector3 T(float s, float x, float z) => V3(s * x, d.roof, z);
            foreach (var (b, t, e) in new[] { (d.zb1, d.zr1, -1f), (d.zb0, d.zr0, 1f) })
            {
                Pane(F(-1, wb * 0.87f, b), F(1, wb * 0.87f, b), T(1, wr * 0.87f, t), T(-1, wr * 0.87f, t), up, e > 0 && type == 2 ? (G() & 0) : G(), r, type == 2 && e > 0 ? 0.32f : 0.09f);
                foreach (float s in new[] { -1f, 1f }) g.Quad(F(s, wb * 0.87f, b), F(s, wb, b + e * cb), T(s, wr, t + e * cb), T(s, wr * 0.87f, t), V3(s, 0.2f, -e), up, Mul(up, 1.08f));
            }
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < d.bays; k++)
            {
                float f0 = k / (float)d.bays, f1 = (k + 1f) / d.bays, z0 = d.zb0 + cb, z1 = d.zb1 - cb, t0 = d.zr0 + cb, t1 = d.zr1 - cb; Vector3 a = F(s, wb, Mathf.Lerp(z0, z1, f0)), b = F(s, wb, Mathf.Lerp(z0, z1, f1)), c = T(s, wr, Mathf.Lerp(t0, t1, f1)), e = T(s, wr, Mathf.Lerp(t0, t1, f0)); int gl = G(); if (k < d.metal) gl = 2; else if (open && s == side && k == d.bays - 1) gl = 3; Pane(a, b, c, e, up, gl, r, 0.09f);
                if (k < d.metal)
                {   // painted on the van: a band, and an envelope or a cross
                    Vector3 n = V3(s, 0.09f, 0) * 0.008f; void Decal(float s0, float v0, float s1, float v1, Color cc) { Vector3 D(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(e, c, u), v) + n; g.Quad(D(s0, v0), D(s1, v0), D(s1, v1), D(s0, v1), n, cc); }
                    var ink = medic ? C("#b03028") : C("#e0b04a"); Decal(0, 0.12f, 1, 0.24f, ink); if (k == 1) { if (medic) { Decal(0.42f, 0.36f, 0.58f, 0.86f, ink); Decal(0.3f, 0.52f, 0.7f, 0.70f, ink); } else { Decal(0.22f, 0.40f, 0.78f, 0.84f, C("#d8ceb8")); n *= 1.6f; Vector3 E_(float u, float v) => Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(e, c, u), v) + n; foreach (float o in new[] { 0.22f, 0.78f }) g.Quad(E_(o, 0.84f), E_(0.5f, 0.6f), E_(0.5f, 0.54f), E_(o, 0.78f), n, C("#7a2c30")); } }
                }
            }
            Vector3[] Ring(float y, float w, float a, float b, float c) { var l = new Vector3[12]; for (int k = 0; k < 12; k++) { float t = (k + 0.5f) * Mathf.PI / 6, cs = Mathf.Cos(t), sn = Mathf.Sin(t); l[k] = V3(Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), c) * w, y, (a + b) / 2 + Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), c) * (b - a) / 2); } return l; }
            g.Loft(new[] { Ring(d.roof - 0.03f, wr + 0.025f, d.zr0 - 0.03f, d.zr1 + 0.04f, 0.3f), Ring(d.roof + 0.035f, wr + 0.005f, d.zr0 + 0.0f, d.zr1 + 0.01f, 0.34f), Ring(d.roof + 0.085f, wr - 0.13f, d.zr0 + 0.16f, d.zr1 - 0.14f, 0.45f) }, Mul(up, 1.1f), true, q => q.y < d.roof ? Mul(up, 0.6f) : Mul(up, 1.1f));

            // seams, handles, mirrors
            foreach (float s in new[] { -1f, 1f })
            {
                float mid = Mathf.Lerp(d.zb0 + cb, d.zb1 - cb, (d.bays - 1f) / d.bays); foreach (float z in type == 4 ? new[] { 1.55f, 3.2f } : type == 1 ? new[] { mid, hinge } : new[] { mid, hinge, d.ax0 + R + 0.06f }) { var a = Slice(z - 0.009f); var b = Slice(z + 0.009f); int o = s > 0 ? 0 : 6; for (int k = 0; k < 3; k++) { int k0 = s > 0 ? 1 + k : 10 - k, k1 = s > 0 ? k0 + 1 : k0 - 1; if (k == 2) break; Vector3 n = Vector3.right * s * 0.004f; g.Quad(a[k0] + n, b[k0] + n, b[k1] + n, a[k1] + n, n, Mul(body, 0.25f)); } }
                if (type != 4) { g.Box(V3(s * (W + 0.008f), d.belt - 0.16f, mid + 0.14f), V3(0.03f, 0.032f, 0.17f), Chrome, 0); if (type != 1) g.Box(V3(s * (W + 0.008f), d.belt - 0.16f, d.ax0 + R + 0.2f), V3(0.03f, 0.032f, 0.17f), Chrome, 0); }
                float mz = type == 4 ? d.zb1 - 0.05f : d.zb1 - 0.34f, my = d.belt + (type == 4 ? 0.75f : 0.13f); g.Ball(V3(s * (W + 0.1f), my, mz), V3(0.09f, type == 4 ? 0.19f : type == 2 ? 0.13f : 0.075f, 0.06f), Mul(body, 0.9f), Mul(body, 0.6f), 5, 3); g.Box(V3(s * (W + 0.0f), my - 0.05f, mz), V3(0.14f, 0.03f, 0.04f), Rubber, 8);
            }

            // nose and tail
            bool chrome = type == 0 || type == 3 || type == 4; float ly = type == 4 ? 0.86f : type == 2 ? 0.74f : 0.665f, lx = W * (type == 1 ? 0.62f : 0.64f); Color bump = chrome ? Chrome : C("#2b3038"), lampF = hazard ? E("#ffe6b0") : S("#cdd2cc"), lampB = hazard ? E("#ff3a2a") : S("#8c2024");
            foreach (float e in new[] { -1f, 1f }) { g.Soft(V3(0, type == 4 ? 0.5f : 0.42f, e * (L - 0.01f)), V3(W * 1.86f, 0.17f, 0.17f), bump, 0.05f); g.Box(V3(0, type == 4 ? 0.52f : e > 0 ? 0.43f : 0.62f, e * (L + (e > 0 ? 0.085f : 0.02f))), V3(0.44f, 0.115f, 0.025f), C("#d8d4c4"), e > 0 ? 4 : 0); g.Box(V3(0.02f, type == 4 ? 0.52f : e > 0 ? 0.43f : 0.62f, e * (L + (e > 0 ? 0.1f : 0.034f))), V3(0.32f, 0.05f, 0.01f), C("#2a2f3a"), 11); }
            foreach (float s in new[] { -1f, 1f })
            {
                if (type == 1 || type == 4) { g.Cyl(V3(s * lx, ly, L - 0.16f), V3(s * lx, ly, L + 0.012f), 0.14f, 0.135f, 9, Chrome, Chrome); g.Ball(V3(s * lx, ly, L + 0.005f), V3(0.108f, 0.108f, 0.045f), lampF, lampF, 7, 3); }
                else g.Soft(V3(s * lx, ly, L - 0.055f), V3(0.36f, 0.17f, 0.13f), lampF, 0.05f);
                g.Box(V3(s * W * 0.875f, ly - 0.02f, L - 0.12f), V3(0.1f, 0.13f, 0.14f), hazard ? E("#ff9a26") : S("#b0641e"), 0);
                if (type == 2 || type == 4) g.Box(V3(s * W * 0.82f, 0.82f, -L + 0.02f), V3(0.16f, 0.36f, 0.1f), lampB, 0); else { g.Box(V3(s * W * 0.66f, 0.68f, -L + 0.03f), V3(0.38f, 0.14f, 0.11f), lampB, 0); g.Box(V3(s * W * 0.53f, 0.68f, -L - 0.03f), V3(0.09f, 0.09f, 0.02f), S("#c9c4b8"), 11); }
            }
            float gw = lx * 2 - 0.42f; g.Box(V3(0, ly - 0.01f, L - 0.05f), V3(gw, 0.15f, 0.12f), C("#171a20"), 4); for (int k = 0; k < 2; k++) g.Box(V3(0, ly - 0.045f + k * 0.07f, L + 0.012f), V3(gw - 0.05f, 0.018f, 0.02f), Chrome, 12);
            if (type == 3)
            {
                g.Soft(V3(0, d.roof + 0.17f, -0.3f), V3(0.6f, 0.19f, 0.22f), E("#ffcf5a"), 0.05f); foreach (float o in new[] { -1f, 1f }) g.Box(V3(0, d.roof + 0.17f, -0.3f + o * 0.112f), V3(0.36f, 0.07f, 0.01f), Rubber, 11);
                foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 9; k++) { float z = -0.86f + k * 0.2f, y = 0.60f + (k % 2) * 0.075f, x = s * (W + 0.006f); g.Quad(V3(x, y, z), V3(x, y, z + 0.2f), V3(x, y + 0.075f, z + 0.2f), V3(x, y + 0.075f, z), Vector3.right * s, C("#1b1d22")); }
            }
            if (medic) foreach (float s in new[] { -1f, 1f }) g.Soft(V3(s * 0.4f, d.roof + 0.15f, 0.6f), V3(0.42f, 0.15f, 0.2f), hazard ? E("#4f9cff") : S("#2f5fae"), 0.05f);
            if (type < 2 && wreck > 0.42f && wreck < 0.56f)
            {   // somebody was leaving in a hurry
                foreach (float z in new[] { -0.75f, -0.05f }) g.Box(V3(0, d.roof + 0.12f, z), V3(wr * 1.7f, 0.03f, 0.05f), Iron, 0); g.Soft(V3(-0.14f, d.roof + 0.27f, -0.42f), V3(0.72f, 0.26f, 0.92f), C("#6d4632"), 0.05f); g.Push(V3(0.05f, d.roof + 0.48f, -0.36f), new Vector3(0, 24, 0)); g.Soft(Vector3.zero, V3(0.66f, 0.18f, 0.46f), C("#3f6470"), 0.05f); g.Pop();
            }
            if (open)
            {
                float y0 = 0.31f, y1 = d.belt - 0.06f, x = side * (W + 0.007f); var n = Vector3.right * side; g.Quad(V3(x, y0, hinge - doorL), V3(x, y0, hinge), V3(x, y1 + 0.02f, hinge), V3(x, y1 + 0.02f, hinge - doorL), n, Hollow, C("#1c222c")); g.Box(V3(side * (W - 0.02f), 0.62f, hinge - 0.72f), V3(0.06f, 0.4f, 0.3f), C("#5a4236"), 0); // seat
                g.Push(V3(side * W, 0, hinge), new Vector3(0, -side * 62, 0)); g.Box(V3(0, (y0 + y1) / 2, -doorL / 2), V3(0.07f, y1 - y0, doorL), body, 0); g.Box(V3(-side * 0.045f, 0.6f, -doorL / 2), V3(0.02f, 0.3f, doorL * 0.7f), C("#4a4038"), 0);
                float yt = d.roof - 0.05f; Vector3 a = V3(0, y1, -0.12f), b = V3(0, yt, -0.5f), c = V3(0, yt, -doorL + 0.03f), e = V3(0, y1, -doorL + 0.03f); foreach (var (q, w) in new[] { (a, b), (b, c), (c, e) }) g.Bar(q, w, 0.045f, body); g.Pop(); Block(doorAt, V2(0.9f, 0.6f), yaw);
            }
            int used = g.Tris - before; if (used > 1500) throw new System.Exception($"car type {type} has {used} triangles (open {open}, smashed {smashed})"); carMax = Mathf.Max(carMax, used); carCount++;
            g.Use(Mat.Far).Box(V3(0, (sill + d.belt) / 2, 0), V3(W * 2, d.belt - sill, L * 2), body); g.Box(V3(0, (d.belt + d.roof) / 2, (d.zb0 + d.zb1) / 2), V3(wr * 2, d.roof - d.belt, (d.zb1 - d.zb0) * 0.85f), S("#22303f"));
            if (hazard) { g.Use(Mat.Glow); foreach (float s in new[] { -1f, 1f }) { g.Halo(V3(s * W * 0.88f, ly, L), 0.7f, Hex("#ff9a26", 1), 0.6f); g.Halo(V3(s * W * 0.8f, 0.68f, -L), 0.8f, Hex("#ff5a26", 1), 0.6f); } Light(Off(p, yaw, 0, L + 1.2f), "#ffb45a", 4.5f, 0.7f); Light(Off(p, yaw, 0, -L - 0.9f), "#ff4a2a", 4, 0.6f); }
            Block(p, size - V2(0.1f, 0.1f), yaw, type == 4); return true;
        }
    }
}

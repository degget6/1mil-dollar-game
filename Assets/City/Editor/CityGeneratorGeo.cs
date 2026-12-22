using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Prop: seen up to about 110 m, Small: up to 70 m, Solid: always, Far: cheap stand-ins shown instead of Prop. All four share one material.
    enum Mat { Prop, Small, Solid, Far, Facade, Ground, Glow, Skyline }

    class Buf
    {
        public List<Vector3> v = new(), n = new(); public List<Color32> c = new(); public List<Vector4> a = new(), b = new(); public List<int> t = new();
    }

    // Deterministic random with the few shapes the generator needs.
    class Rnd
    {
        readonly System.Random r; public Rnd(int seed) { r = new System.Random(seed); }
        public float F(float a = 0, float b = 1) => a + (float)r.NextDouble() * (b - a);
        public int I(int a, int b) => r.Next(a, b); // b excluded
        public bool P(float p) => r.NextDouble() < p;
        public T Pick<T>(params T[] a) => a[r.Next(a.Length)];
    }

    // Collects geometry per material and 40 m chunk. Shapes are written in local space of the current placement.
    class Geo
    {
        public const float Chunk = 40;
        public static Vector2 Corner; public static int Count; // of the chunk grid, set per level
        public readonly Dictionary<(Mat, int, int), Buf> Bufs = new();
        public int Tris => cur.t.Count / 3;
        Buf cur; int cx, cz; Matrix4x4 m = Matrix4x4.identity; readonly Stack<Matrix4x4> stack = new();

        public Geo Place(Mat mat, Vector3 pos, float yaw = 0, float scale = 1)
        {
            cx = Mathf.Clamp(Mathf.FloorToInt((pos.x - Corner.x) / Chunk), 0, Count - 1); cz = Mathf.Clamp(Mathf.FloorToInt((pos.z - Corner.y) / Chunk), 0, Count - 1);
            m = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale); stack.Clear();
            return Use(mat);
        }
        // World-space geometry that belongs to the chunk of pos.
        public Geo World(Mat mat, Vector3 pos) { Place(mat, pos); m = Matrix4x4.identity; return this; }
        public Geo Use(Mat mat)
        {
            var k = mat == Mat.Skyline ? (mat, 0, 0) : (mat, cx, cz);
            if (!Bufs.TryGetValue(k, out cur)) Bufs[k] = cur = new Buf();
            return this;
        }
        public void Push(Vector3 pos, Vector3 euler = default, float s = 1) { stack.Push(m); m *= Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * s); }
        public void Push(Vector3 pos, Quaternion q) { stack.Push(m); m *= Matrix4x4.TRS(pos, q, Vector3.one); }
        public void Pop() => m = stack.Pop();
        public Vector3 ToWorld(Vector3 p) => m.MultiplyPoint3x4(p);

        public int V(Vector3 p, Vector3 n, Color c, Vector4 a = default, Vector4 b = default)
        {
            cur.v.Add(m.MultiplyPoint3x4(p)); cur.n.Add(m.MultiplyVector(n).normalized); cur.c.Add(c); cur.a.Add(a); cur.b.Add(b);
            return cur.v.Count - 1;
        }
        // Triangle whose front looks along the normals already stored.
        public void T(int a, int b, int c)
        {
            Vector3 g = Vector3.Cross(cur.v[b] - cur.v[a], cur.v[c] - cur.v[a]);
            if (g.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(g, cur.n[a] + cur.n[b] + cur.n[c]) < 0) (b, c) = (c, b);
            cur.t.Add(a); cur.t.Add(b); cur.t.Add(c);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color ca, Color cb)
        {   // ca colours a,b ; cb colours c,d
            n.Normalize(); int i = V(a, n, ca); V(b, n, ca); V(c, n, cb); V(d, n, cb); T(i, i + 1, i + 2); T(i, i + 2, i + 3);
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color col) => Quad(a, b, c, d, n, col, col);
        // Flat quad, normal from the points, turned to look away from 'inside'.
        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, Color ca, Color cb)
        {
            var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-10f) n = Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(n, (a + b + c + d) / 4 - inside) < 0) n = -n;
            Quad(a, b, c, d, n, ca, cb);
        }

        static Color Dim(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        // Plain box for buildings and thin bars. skip bits: 1 bottom, 2 top, 4 back (-z), 8 ends (x)
        public void Box(Vector3 c, Vector3 s, Color col, int skip = 1, float dark = 0.8f)
        {
            Vector3 h = s / 2; Color lo = col.a < 0.1f ? col : Dim(col, dark);
            for (int k = 0; k < 6; k++)
            {
                if (k == 0 && (skip & 1) != 0 || k == 1 && (skip & 2) != 0 || k == 4 && (skip & 4) != 0 || k > 1 && k < 4 && (skip & 8) != 0) continue;
                Vector3 n = k == 0 ? Vector3.down : k == 1 ? Vector3.up : k == 2 ? Vector3.left : k == 3 ? Vector3.right : k == 4 ? Vector3.back : Vector3.forward;
                Vector3 u = k < 2 ? Vector3.right : Vector3.up, w = k < 2 ? Vector3.forward : k < 4 ? Vector3.forward : Vector3.right;
                Vector3 o = c + Vector3.Scale(n, h), hu = Vector3.Scale(u, h), hw = Vector3.Scale(w, h);
                Color a = k == 1 ? col : lo, b = k == 0 ? lo : col;
                Quad(o - hu - hw, o - hu + hw, o + hu + hw, o + hu - hw, n, a, b);
            }
        }
        // Box with soft bevelled edges: 24 vertices, 44 triangles.
        public void Soft(Vector3 c, Vector3 s, Color col, float r = 0.05f, float dark = 0.75f)
        {
            if (r <= 0.041f || Mathf.Max(s.x, s.y, s.z) < 0.35f) { Box(c, s, col, 0); return; } // the bevel would be about a pixel wide
            Vector3 h = s / 2; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f); Color lo = col.a < 0.1f ? col : Dim(col, dark);
            var id = new int[3, 2, 2, 2];
            for (int ax = 0; ax < 3; ax++) for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++)
            {
                var sg = new Vector3(x * 2 - 1, y * 2 - 1, z * 2 - 1); var p = h - Vector3.one * r; p[ax] = h[ax]; var n = Vector3.zero; n[ax] = sg[ax];
                id[ax, x, y, z] = V(c + Vector3.Scale(p, sg), n, y == 0 ? lo : col);
            }
            void Q(int a, int b, int d, int e) { T(a, b, d); T(a, d, e); }
            for (int s0 = 0; s0 < 2; s0++)
            {
                Q(id[0, s0, 0, 0], id[0, s0, 0, 1], id[0, s0, 1, 1], id[0, s0, 1, 0]);
                Q(id[1, 0, s0, 0], id[1, 0, s0, 1], id[1, 1, s0, 1], id[1, 1, s0, 0]);
                Q(id[2, 0, 0, s0], id[2, 0, 1, s0], id[2, 1, 1, s0], id[2, 1, 0, s0]);
                for (int s1 = 0; s1 < 2; s1++)
                {
                    Q(id[0, s0, s1, 0], id[0, s0, s1, 1], id[1, s0, s1, 1], id[1, s0, s1, 0]);
                    Q(id[0, s0, 0, s1], id[0, s0, 1, s1], id[2, s0, 1, s1], id[2, s0, 0, s1]);
                    Q(id[1, 0, s0, s1], id[1, 1, s0, s1], id[2, 1, s0, s1], id[2, 0, s0, s1]);
                    for (int s2 = 0; s2 < 2; s2++) T(id[0, s0, s1, s2], id[1, s0, s1, s2], id[2, s0, s1, s2]);
                }
            }
        }
        // Flat convex shape standing in the XY plane, d thick.
        public void Slab(Vector2[] p, float z, float d, Color c)
        {
            int n = p.Length; Vector2 mid = Vector2.zero; foreach (var q in p) mid += q / n; Color side = Dim(c, 0.7f);
            foreach (float s in new[] { 1f, -1f }) { int i = cur.v.Count; for (int k = 0; k < n; k++) V(new Vector3(p[k].x, p[k].y, z + s * d / 2), Vector3.forward * s, c); for (int k = 2; k < n; k++) T(i, i + k - 1, i + k); }
            for (int k = 0; k < n; k++) { Vector2 a = p[k], b = p[(k + 1) % n]; if ((b - a).sqrMagnitude > 1e-5f) Panel(new Vector3(a.x, a.y, z - d / 2), new Vector3(b.x, b.y, z - d / 2), new Vector3(b.x, b.y, z + d / 2), new Vector3(a.x, a.y, z + d / 2), new Vector3(mid.x, mid.y, z), side, side); }
        }
        public void Bar(Vector3 a, Vector3 b, float w, Color c, float h = 0)
        {   // thin square bar between two points
            Vector3 d = b - a; float l = d.magnitude; if (l < 1e-4f) return;
            Push((a + b) / 2, Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.right : Vector3.up)); Box(Vector3.zero, new Vector3(w, h > 0 ? h : w, l), c, 0); Pop();
        }
        static Vector3 Side(Vector3 d) => Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        public void Cyl(Vector3 a, Vector3 b, float ra, float rb, int seg, Color ca, Color cb, bool capB = true, bool capA = false)
        {
            Vector3 d = (b - a).normalized, x = Side(d), y = Vector3.Cross(d, x); float sl = (ra - rb) / Mathf.Max((b - a).magnitude, 1e-4f);
            int i0 = -1;
            for (int k = 0; k <= seg; k++)
            {
                float t = k * Mathf.PI * 2 / seg; Vector3 o = x * Mathf.Cos(t) + y * Mathf.Sin(t), n = o + d * sl;
                int i = V(a + o * ra, n, ca); V(b + o * rb, n, cb); if (k == 0) i0 = i;
                else { T(i - 2, i - 1, i + 1); T(i - 2, i + 1, i); }
            }
            if (capB && rb > 0.001f) Disc(b, d, rb, seg, cb); if (capA && ra > 0.001f) Disc(a, -d, ra, seg, ca);
        }
        public void Cyl(Vector3 a, Vector3 b, float r, int seg, Color c, bool capB = true, bool capA = false) => Cyl(a, b, r, r, seg, c, c, capB, capA);
        public void Disc(Vector3 c, Vector3 n, float r, int seg, Color col)
        {
            Vector3 x = Side(n), y = Vector3.Cross(n, x); int i0 = V(c, n, col);
            for (int k = 0; k <= seg; k++) { float t = k * Mathf.PI * 2 / seg; int i = V(c + (x * Mathf.Cos(t) + y * Mathf.Sin(t)) * r, n, col); if (k > 0) T(i0, i - 1, i); }
        }
        public void Tube(IList<Vector3> p, float r, int seg, Color c, float rEnd = -1)
        {   // one shared ring per joint, so bends have no slits
            Vector3 x = Side((p[1] - p[0]).normalized); int n = p.Count, w = seg + 1;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = (p[Mathf.Min(i + 1, n - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; x = Vector3.ProjectOnPlane(x, d).normalized; Vector3 y = Vector3.Cross(d, x); float rr = Mathf.Lerp(r, rEnd < 0 ? r : rEnd, i / (n - 1f));
                for (int k = 0; k <= seg; k++) { float t = k * Mathf.PI * 2 / seg; var o = x * Mathf.Cos(t) + y * Mathf.Sin(t); int q = V(p[i] + o * rr, o, c); if (i > 0 && k > 0) { T(q - 1 - w, q - 1, q); T(q - 1 - w, q, q - w); } }
            }
        }
        public void Ball(Vector3 c, Vector3 r, Color top, Color bottom, int seg = 10, int rings = 7, float y0 = -1)
        {
            int start = 0;
            for (int j = 0; j <= rings; j++)
            {
                float yy = Mathf.Sin(Mathf.Lerp(Mathf.Asin(y0), Mathf.PI / 2, j / (float)rings)), rr = Mathf.Sqrt(Mathf.Max(0, 1 - yy * yy));
                for (int k = 0; k <= seg; k++)
                {
                    float t = k * Mathf.PI * 2 / seg; var o = new Vector3(Mathf.Cos(t) * rr, yy, Mathf.Sin(t) * rr);
                    int i = V(c + Vector3.Scale(o, r), new Vector3(o.x / r.x, o.y / r.y, o.z / r.z), Color.Lerp(bottom, top, yy * 0.5f + 0.5f)); if (j == 0 && k == 0) start = i;
                    if (j > 0 && k > 0) { int w = seg + 1; T(i - 1 - w, i - w, i); T(i - 1 - w, i, i - 1); }
                }
            }
        }
        // Profile (radius, height) turned round Y; hard between profile steps, smooth around.
        public void Lathe(Vector2[] p, int seg, Color c, Vector3 at = default)
        {
            for (int j = 0; j + 1 < p.Length; j++)
            {
                Vector2 d = p[j + 1] - p[j]; if (d.sqrMagnitude < 1e-8f) continue; var nn = new Vector2(d.y, -d.x).normalized;
                Color lo = Dim(c, 0.85f);
                for (int k = 0; k <= seg; k++)
                {
                    float t = k * Mathf.PI * 2 / seg; var o = new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)); var n = o * nn.x + Vector3.up * nn.y;
                    int i = V(at + o * p[j].x + Vector3.up * p[j].y, n, lo); V(at + o * p[j + 1].x + Vector3.up * p[j + 1].y, n, c);
                    if (k > 0) { T(i - 2, i - 1, i + 1); T(i - 2, i + 1, i); }
                }
            }
        }
        // Skin through rings of equal size, smooth normals. Points in order round the ring.
        public void Loft(IList<Vector3[]> rings, Color c, bool caps = true, Func<Vector3, Color> tint = null)
        {
            int w = rings[0].Length, h = rings.Count, i0 = cur.v.Count; Vector3 mid = Vector3.zero; foreach (var r in rings) foreach (var p in r) mid += p; mid /= w * h;
            for (int j = 0; j < h; j++)
            {
                Vector3 rc = Vector3.zero; foreach (var p in rings[j]) rc += p; rc /= w;
                for (int k = 0; k < w; k++)
                {
                    Vector3 du = rings[j][(k + 1) % w] - rings[j][(k + w - 1) % w], dv = rings[Mathf.Min(j + 1, h - 1)][k] - rings[Mathf.Max(j - 1, 0)][k], n = Vector3.Cross(du, dv);
                    if (Vector3.Dot(n, rings[j][k] - rc) < 0) n = -n;
                    V(rings[j][k], n, tint != null ? tint(rings[j][k]) : c);
                }
            }
            for (int j = 0; j + 1 < h; j++) for (int k = 0; k < w; k++)
            { int a = i0 + j * w + k, b = i0 + j * w + (k + 1) % w; T(a, b, b + w); T(a, b + w, a + w); }
            if (!caps) return;
            foreach (int j in new[] { 0, h - 1 })
            {
                Vector3 n = (rings[j][0] - rings[j == 0 ? 1 : h - 2][0]); n = new Vector3(0, 0, 0); Vector3 rc = Vector3.zero, oc = Vector3.zero;
                foreach (var p in rings[j]) rc += p; foreach (var p in rings[j == 0 ? 1 : h - 2]) oc += p; n = (rc - oc).normalized; rc /= w;
                int c0 = V(rc, n, tint != null ? tint(rc) : c); for (int k = 0; k <= w; k++) { var p = rings[j][k % w]; int i = V(p, n, tint != null ? tint(p) : c); if (k > 0) T(c0, i - 1, i); }
            }
        }
        // Rounded rectangle ring in the XY plane at depth z.
        public static Vector3[] RRect(float hw, float y0, float y1, float rTop, float rBot, float z, int n = 3)
        {
            var l = new List<Vector3>(); float rm = Mathf.Min(hw, (y1 - y0) / 2) * 0.98f; rTop = Mathf.Min(rTop, rm); rBot = Mathf.Min(rBot, rm);
            for (int q = 0; q < 4; q++)
            {
                bool top = q < 2; float r = top ? rTop : rBot; float x = (q == 0 || q == 3 ? 1 : -1) * (hw - r), y = top ? y1 - r : y0 + r;
                for (int k = 0; k <= n; k++) { float t = (q + k / (float)n) * Mathf.PI / 2; l.Add(new Vector3(x + Mathf.Cos(t) * r, y + Mathf.Sin(t) * r, z)); }
            }
            return l.ToArray();
        }

        static Vector3[] icoV; static int[] icoT;
        static void Ico()
        {
            if (icoV != null) return; float g = 1.618034f;
            var v = new List<Vector3> { new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0), new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g), new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1) };
            var t = new List<int> { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            var mid = new Dictionary<(int, int), int>(); var o = new List<int>();
            int M(int a, int b) { var k = a < b ? (a, b) : (b, a); if (!mid.TryGetValue(k, out int r)) { v.Add((v[a] + v[b]).normalized); mid[k] = r = v.Count - 1; } return r; }
            for (int i = 0; i < t.Count; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2], x = M(a, b), y = M(b, c), z = M(c, a); o.AddRange(new[] { a, x, z, b, y, x, c, z, y, x, y, z }); }
            icoV = v.ToArray(); icoT = o.ToArray();
        }
        // Lumpy painted foliage: a bumpy ball and loose leaves that break its outline.
        // Small plant: a low ball with a few loose leaves, a fifth of the cost of Leaves.
        public void Shrub(Vector3 c, float r, Color top, Color bottom, Rnd rnd, int leaves)
        {
            top.a = bottom.a = 0.75f; Ball(c, new Vector3(r, r * 0.8f, r), top, bottom, 6, 4); LooseLeaves(c, r, 1, 0.8f, 1, top, bottom, rnd, leaves);
        }
        public void Leaves(Vector3 c, float r, Color top, Color bottom, Rnd rnd, int leaves)
        {
            Ico(); int i0 = cur.v.Count; float sx = rnd.F(0.9f, 1.15f), sz = rnd.F(0.9f, 1.15f), sy = rnd.F(0.72f, 0.9f), ph = rnd.F(0, 50);
            foreach (var p in icoV)
            {
                float k = 0.86f + 0.3f * Mathf.PerlinNoise(p.x * 1.7f + ph, p.z * 1.7f + p.y * 1.3f + ph);
                V(c + new Vector3(p.x * sx, p.y * sy, p.z * sz) * r * k, p, Color.Lerp(bottom, top, Mathf.Clamp01(p.y * 0.55f + 0.5f)) * new Color(1, 1, 1, 0) + new Color(0, 0, 0, 0.75f));
            }
            for (int i = 0; i < icoT.Length; i += 3) T(i0 + icoT[i], i0 + icoT[i + 1], i0 + icoT[i + 2]);
            LooseLeaves(c, r, sx, sy, sz, top, bottom, rnd, leaves);
        }
        void LooseLeaves(Vector3 c, float r, float sx, float sy, float sz, Color top, Color bottom, Rnd rnd, int leaves)
        {
            for (int i = 0; i < leaves; i++)
            {
                var d = new Vector3(rnd.F(-1, 1), rnd.F(-0.75f, 1), rnd.F(-1, 1)).normalized; var p = c + new Vector3(d.x * sx, d.y * sy, d.z * sz) * r * rnd.F(0.92f, 1.14f);
                var u = Vector3.Cross(d, new Vector3(rnd.F(-1, 1), rnd.F(-1, 1), rnd.F(-1, 1))).normalized; var w = Vector3.Cross(d, u); u = (u + d * rnd.F(-0.6f, 0.6f)) * r * rnd.F(0.15f, 0.27f); w *= r * rnd.F(0.07f, 0.12f);
                Color col = Color.Lerp(bottom, top, Mathf.Clamp01(d.y * 0.5f + 0.55f + rnd.F(-0.15f, 0.35f))); col.a = 0.75f; int a = V(p - u, d, col); V(p + w, d, col); V(p + u, d, col); V(p - w, d, col); T(a, a + 1, a + 2); T(a, a + 2, a + 3);
            }
        }

        public void Retype(int count, Vector4 a) { for (int i = cur.a.Count - count; i < cur.a.Count; i++) cur.a[i] = a; }

        // Additive helpers (material Glow).
        public void Halo(Vector3 p, float size, Color c, float k)
        {
            int i = cur.v.Count;
            foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) V(p, Vector3.up, c, new Vector4(x, y, 1, k), new Vector4(size, 0));
            cur.t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        public void Cone(Vector3 top, Vector3 bottom, float r0, float r1, Color c, float k)
        {
            Vector3 d = (bottom - top).normalized, x = Side(d), y = Vector3.Cross(d, x); const int seg = 14; int i = 0;
            for (int s = 0; s <= seg; s++)
            {
                float t = s * Mathf.PI * 2 / seg; Vector3 o = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                i = V(top + o * r0, o, c, new Vector4(0, 0, 2, k)); V(bottom + o * r1, o, c, new Vector4(0, 1, 2, k)); if (s > 0) { T(i - 2, i - 1, i + 1); T(i - 2, i + 1, i); }
            }
        }
        public void SoftQuad(Vector3 c, Vector3 right, Vector3 up, Color col, float k)
        {
            var n = Vector3.Cross(up, right).normalized; int i = V(c - right - up, n, col, new Vector4(0, 0, 3, k)); V(c - right + up, n, col, new Vector4(0, 1, 3, k)); V(c + right + up, n, col, new Vector4(1, 1, 3, k)); V(c + right - up, n, col, new Vector4(1, 0, 3, k));
            T(i, i + 1, i + 2); T(i, i + 2, i + 3);
        }
        public void Glyph(Vector3 bl, Vector3 right, Vector3 up, Rect uv, Color col, float k)
        {
            var n = Vector3.Cross(up, right).normalized; int i = V(bl, n, col, new Vector4(uv.xMin, uv.yMin, 0, k)); V(bl + up, n, col, new Vector4(uv.xMin, uv.yMax, 0, k)); V(bl + up + right, n, col, new Vector4(uv.xMax, uv.yMax, 0, k)); V(bl + right, n, col, new Vector4(uv.xMax, uv.yMin, 0, k));
            T(i, i + 1, i + 2); T(i, i + 2, i + 3);
        }
    }
}

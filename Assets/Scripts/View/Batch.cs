using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Night
{
    // Collects small things during a frame and draws each kind in one instanced call.
    public class Batch
    {
        const int Max = 500; readonly Mesh mesh; readonly int part; readonly RenderParams rp; readonly Matrix4x4[] m = new Matrix4x4[Max]; int n;
        readonly Vector4[] a = new Vector4[Max], b = new Vector4[Max]; readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); readonly int ia, ib; readonly bool props;
        public Batch(Mesh mesh, Material mat, string pa = null, string pb = null, bool shadows = false, int part = 0, bool shadowOnly = false)
        {
            this.mesh = mesh; this.part = part; props = pa != null; if (props) { ia = Shader.PropertyToID(pa); ib = Shader.PropertyToID(pb); }
            rp = new RenderParams(mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 600), shadowCastingMode = shadowOnly ? ShadowCastingMode.ShadowsOnly : shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, matProps = props ? block : null };
        }
        public void Add(Matrix4x4 t, Vector4 pa = default, Vector4 pb = default) { if (n >= Max) Flush(); m[n] = t; a[n] = pa; b[n] = pb; n++; }
        public void Flush()
        {
            if (n == 0) return;
            if (props) { block.SetVectorArray(ia, a); block.SetVectorArray(ib, b); }
            Graphics.RenderMeshInstanced(rp, mesh, part, m, n); n = 0;
        }
    }

    public static class Shapes
    {
        public static Mesh Quad(bool flat)
        {
            var m = new Mesh(); m.vertices = flat ? new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) } : new[] { new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) };
            m.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; m.triangles = new[] { 0, 2, 1, 0, 3, 2 }; m.RecalculateNormals(); return m;
        }
        // Flat ribbon from z 0 to 1, x -1..1
        public static Mesh Lane(bool upright)
        {
            var m = new Mesh(); m.vertices = upright ? new[] { new Vector3(-1, 0), new Vector3(1, 0), new Vector3(1, 1), new Vector3(-1, 1), new Vector3(0, 0, -1), new Vector3(0, 0, 1), new Vector3(0, 1, 1), new Vector3(0, 1, -1) } : new[] { new Vector3(-1, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) };
            m.uv = upright ? new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up, Vector2.zero, Vector2.right, Vector2.one, Vector2.up } : new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            m.triangles = upright ? new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 } : new[] { 0, 2, 1, 0, 3, 2 }; return m;
        }
        // One stroke of air: a ribbon along z that is thin at both ends, flat and upright halves crossed.
        public static Mesh Streak()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int n = 8;
            for (int k = 0; k < 2; k++) for (int i = 0; i <= n; i++) for (int j = -1; j < 2; j += 2) { float z = i / (float)n, w = j * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(z, 1.6f))), .8f), bow = .5f * Mathf.Sin(Mathf.PI * z); int o = v.Count; v.Add(k == 0 ? new Vector3(w + bow, 0, z) : new Vector3(bow, w, z)); uv.Add(new Vector2(j * .5f + .5f, z)); if (i < n && j < 0) t.AddRange(new[] { o, o + 2, o + 1, o + 1, o + 2, o + 3 }); }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); return m;
        }
        // Three ribbons of air climbing a cone, 1 m high, 1 m wide at the top: a tornado.
        public static Mesh Twister()
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); const int n = 36;
            for (int k = 0; k < 4; k++) for (int i = 0; i <= n; i++) for (int j = 0; j < 2; j++)
            {
                float u = i / (float)n, h = Mathf.Lerp(k * .13f, .58f + k * .14f, u), r = .22f + .78f * Mathf.Pow(h, 1.5f), a = k * 1.7f - u * 7.4f, w = .085f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * u)), .6f) * (.6f + h); int o = v.Count;
                v.Add(new Vector3(Mathf.Sin(a) * r, h + (j * 2 - 1) * w, Mathf.Cos(a) * r)); uv.Add(new Vector2(j, u)); if (i < n && j == 0) t.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); return m;
        }
        // tip: both ends thin out to a point, like a real brush stroke.
        public static Mesh Strip(int n, bool tip = false)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++) for (int j = 0; j < 2; j++) { v.Add(new Vector3(i, 0, j)); uv.Add(new Vector2(i / (float)n, j == 0 && tip ? 1 - Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * i / n)), .45f) : j)); if (i < n && j == 0) t.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 1, i * 2 + 3, i * 2 + 2 }); }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); return m;
        }
        // Coloured low-poly solids. Alpha 0 = glowing, 0.5 = glossy, 1 = matte (see Night/Toon).
        class B { public List<Vector3> V = new List<Vector3>(); public List<Vector3> N = new List<Vector3>(); public List<Color> C = new List<Color>(); public List<int> T = new List<int>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Color k) { var n = Vector3.Cross(b - a, c - a).normalized; foreach (var p in new[] { a, b, c }) { T.Add(V.Count); V.Add(p); N.Add(n); C.Add(k); } }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k) { Tri(a, b, c, k); Tri(a, c, d, k); }
            public void Box(Vector3 c, Vector3 s, Color k)
            {
                Vector3 h = s / 2; Vector3 P(int x, int y, int z) => c + new Vector3(x * h.x, y * h.y, z * h.z);
                Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), k); Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), k); Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), k);
                Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), k); Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), k); Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), k);
            }
            public void Disc(Vector3 c, float r, float thick, int n, Color k) // faces z
            {
                Vector3 P(int i, float z) { float a = (i + .5f) * Mathf.PI * 2 / n; return c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z * thick / 2); }
                for (int i = 0; i < n; i++) { Tri(c + Vector3.forward * thick / 2, P(i, 1), P(i + 1, 1), k); Tri(c - Vector3.forward * thick / 2, P(i + 1, -1), P(i, -1), k); Quad(P(i + 1, -1), P(i + 1, 1), P(i, 1), P(i, -1), k); }
            }
            public void Tube(float y0, float r0, float y1, float r1, int n, Color k) { Vector3 P(int i, float y, float r) { float a = i * Mathf.PI * 2 / n; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); } for (int i = 0; i < n; i++) Quad(P(i, y0, r0), P(i, y1, r1), P(i + 1, y1, r1), P(i + 1, y0, r0), k); }
            public Mesh Done() { var m = new Mesh(); m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetTriangles(T, 0); m.RecalculateBounds(); return m; } }
        static Color K(string h, float a) => Pal.Hex(h, a);
        public static Mesh Gem(string hex, float w = 0.16f, float h = 0.3f)
        {
            var b = new B(); Color top = Color.Lerp(K(hex, 0), new Color(1, 1, 1, 0), 0.5f), low = K(hex, 0); low.a = 0; top.a = 0;
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3, c = a + Mathf.PI / 3; Vector3 p = new Vector3(Mathf.Cos(a) * w, h * .6f, Mathf.Sin(a) * w), q = new Vector3(Mathf.Cos(c) * w, h * .6f, Mathf.Sin(c) * w); Color k = Color.Lerp(low, top, (i % 3) * .35f); b.Tri(new Vector3(0, h, 0), q, p, k); b.Tri(Vector3.zero, p, q, k * new Color(.8f, .8f, .9f, 1)); }
            return b.Done();
        }
        public static Mesh Coin()
        {
            var b = new B(); int n = 10; Color g = K("#ffc23a", 0), d = K("#d98a1a", 0), l = K("#fff0b0", 0); Vector3 P(int i, float r, float z) { float a = i * Mathf.PI * 2 / n; return new Vector3(Mathf.Cos(a) * r, .2f + Mathf.Sin(a) * r, z); }
            for (int i = 0; i < n; i++) foreach (int s in new[] { -1, 1 }) { float z = s * .035f; Vector3 c = new Vector3(0, .2f, z); if (s < 0) { b.Tri(c, P(i + 1, .13f, z), P(i, .13f, z), l); b.Quad(P(i, .13f, z), P(i + 1, .13f, z), P(i + 1, .2f, z * .6f), P(i, .2f, z * .6f), g); b.Quad(P(i, .2f, -.02f), P(i + 1, .2f, -.02f), P(i + 1, .2f, .02f), P(i, .2f, .02f), d); } else { b.Tri(c, P(i, .13f, z), P(i + 1, .13f, z), l); b.Quad(P(i, .2f, z * .6f), P(i + 1, .2f, z * .6f), P(i + 1, .13f, z), P(i, .13f, z), g); } }
            return b.Done();
        }
        // Smooth low ball, darker below: a piece of cloud.
        public static Mesh Ball(string top, string low)
        {
            var b = new B(); int n = 9, m = 6; Color t = K(top, 1), l = K(low, 1); Vector3 P(int i, int j) { float a = i * Mathf.PI * 2 / n, c = j * Mathf.PI / m; return new Vector3(Mathf.Cos(a) * Mathf.Sin(c), -Mathf.Cos(c), Mathf.Sin(a) * Mathf.Sin(c)); }
            for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { var k = Color.Lerp(l, t, j / (m - 1f)); k.a = 1; if (j > 0) b.Tri(P(i, j), P(i, j + 1), P(i + 1, j), k); if (j < m - 1) b.Tri(P(i + 1, j), P(i, j + 1), P(i + 1, j + 1), k); }
            for (int i = 0; i < b.V.Count; i++) b.N[i] = b.V[i]; return b.Done();
        }
        // What shield bearers hide behind: a no-entry sign, a cafe door, a riot plate. All about the size of the chest and belly, facing z.
        public static Mesh Guard(int city)
        {
            var b = new B(); Color white = K("#ffefd2", 1);
            if (city == 0) { b.Disc(Vector3.zero, .56f, .05f, 14, white); b.Disc(Vector3.zero, .5f, .075f, 14, K("#d8342a", 1)); b.Box(Vector3.zero, new Vector3(.7f, .17f, .1f), white); b.Box(new Vector3(0, -.75f, -.03f), new Vector3(.07f, .5f, .05f), K("#8d93a8", .5f)); }
            else if (city == 1) { Color wood = K("#a8683a", 1), dark = K("#6b3d26", 1); b.Box(Vector3.zero, new Vector3(.98f, 1.42f, .06f), wood); foreach (float y in new[] { -.34f, .34f }) { b.Box(new Vector3(0, y, 0), new Vector3(.72f, .52f, .075f), dark); b.Box(new Vector3(0, y, 0), new Vector3(.56f, .38f, .09f), wood); } b.Box(new Vector3(.4f, -.02f, .05f), new Vector3(.08f, .08f, .1f), K("#ffc23a", .5f)); }
            else { Color steel = K("#aeb6cc", .5f), edge = K("#4b5168", 1), lit = K("#5affd8", 0); b.Box(Vector3.zero, new Vector3(.9f, 1.34f, .06f), edge); b.Box(Vector3.zero, new Vector3(.78f, 1.22f, .09f), steel); b.Box(new Vector3(0, .32f, 0), new Vector3(.6f, .12f, .11f), lit); b.Box(new Vector3(0, -.36f, 0), new Vector3(.78f, .2f, .1f), K("#ffc23a", 1)); foreach (int x in new[] { -1, 0, 1 }) b.Box(new Vector3(x * .26f, -.36f, 0), new Vector3(.11f, .2f, .11f), edge); }
            return b.Done();
        }
        // Chargers wear a traffic cone, flankers a pennant on a pole behind the back. The origin is the top of the head.
        public static Mesh Cone() { var b = new B(); Color o = K("#ff6a1e", 1), w = K("#ffefd2", 0); b.Box(new Vector3(0, -.02f, 0), new Vector3(.46f, .05f, .46f), o); b.Tube(0, .18f, .16f, .135f, 9, o); b.Tube(.16f, .135f, .3f, .095f, 9, w); b.Tube(.3f, .095f, .52f, .03f, 9, o); b.Tube(.52f, .03f, .53f, 0, 9, o); return b.Done(); }
        public static Mesh Flag() { var b = new B(); b.Box(new Vector3(0, -.12f, -.2f), new Vector3(.035f, 1.3f, .035f), K("#ffefd2", 1)); b.Tri(new Vector3(0, .53f, -.2f), new Vector3(0, .15f, -.2f), new Vector3(0, .36f, -.72f), K("#ff3fae", 0)); return b.Done(); }
        public static Mesh ParcelBox()
        {
            var b = new B(); b.Box(new Vector3(0, .25f, 0), new Vector3(.55f, .5f, .55f), K("#c98d4e", 1)); b.Box(new Vector3(0, .25f, 0), new Vector3(.14f, .515f, .565f), K("#8c2338", .5f)); b.Box(new Vector3(0, .25f, 0), new Vector3(.565f, .515f, .14f), K("#8c2338", .5f));
            b.Box(new Vector3(.1f, .56f, 0), new Vector3(.18f, .08f, .1f), K("#e2452b", 1)); b.Box(new Vector3(-.1f, .56f, 0), new Vector3(.18f, .08f, .1f), K("#e2452b", 1)); b.Box(new Vector3(0, .66f, 0), new Vector3(.09f, .09f, .09f), K("#ffc65a", 0)); return b.Done();
        }
        public static Mesh Crescent(string hex)
        {   // thick moon sickle in XZ, sharp outer edge
            var b = new B(); int n = 14; Color k = K(hex, 0), d = Color.Lerp(k, Color.white, .5f); d.a = 0;
            Vector3 O(int i, float s) { float a = Mathf.Lerp(-1.35f, 1.35f, i / (float)n); return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * s; }
            for (int i = 0; i < n; i++)
            {
                float t0 = Mathf.Sin(Mathf.PI * i / n), t1 = Mathf.Sin(Mathf.PI * (i + 1) / n); Vector3 a = O(i, 1), c = O(i + 1, 1), p = O(i, 1 - .55f * t0) + Vector3.back * .0f, q = O(i + 1, 1 - .55f * t1); Vector3 up = Vector3.up * .09f; Vector3 ma = Vector3.Lerp(a, p, .55f) + up * t0, mc = Vector3.Lerp(c, q, .55f) + up * t1, na = ma - up * 2 * t0, nc = mc - up * 2 * t1;
                b.Quad(a, ma, mc, c, d); b.Quad(ma, p, q, mc, k); b.Quad(c, nc, na, a, k); b.Quad(nc, q, p, na, k);
            }
            return b.Done();
        }
        // A moon altar: two worn steps, a waist, a slab on top and two horns that hold the light between them.
        public static Mesh Altar()
        {
            var b = new B(); Color d = K("#5c6190", 1), l = K("#8f95c4", 1), v = K("#b79bff", 0); /* only the heart glows */
            b.Box(new Vector3(0, .15f, 0), new Vector3(3.2f, .3f, 3.2f), d); b.Box(new Vector3(0, .42f, 0), new Vector3(2.4f, .26f, 2.4f), l); b.Box(new Vector3(0, .95f, 0), new Vector3(.95f, .8f, .95f), d); b.Box(new Vector3(0, 1.42f, 0), new Vector3(1.6f, .18f, 1.6f), l); b.Box(new Vector3(0, .95f, 0), new Vector3(.3f, .5f, 1f), v); b.Box(new Vector3(0, .95f, 0), new Vector3(1f, .5f, .3f), v);
            foreach (int s in new[] { -1, 1 }) { b.Box(new Vector3(.68f * s, 1.85f, 0), new Vector3(.2f, .7f, .26f), d); b.Box(new Vector3(.6f * s, 2.3f, 0), new Vector3(.15f, .3f, .2f), l); } return b.Done();
        }
        public static Mesh Rock(string hex, float alpha)
        {
            var b = new B(); Vector3[] v = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }; for (int i = 0; i < 6; i++) v[i] *= .75f + .25f * ((i * 37) % 5) / 4f; Color k = K(hex, alpha);
            int[][] f = { new[] { 0, 4, 3 }, new[] { 0, 3, 5 }, new[] { 0, 5, 2 }, new[] { 0, 2, 4 }, new[] { 1, 3, 4 }, new[] { 1, 5, 3 }, new[] { 1, 2, 5 }, new[] { 1, 4, 2 } }; int z = 0;
            foreach (var t in f) { var c = k * (0.8f + .08f * (z++ % 4)); c.a = alpha; b.Tri(v[t[0]], v[t[1]], v[t[2]], c); } return b.Done();
        }
        public static Mesh Scooter()
        {
            var b = new B(); Color g = K("#9db4ff", 0), y = K("#f0b01e", 1), k = K("#1b1a24", .5f); b.Box(new Vector3(0, .28f, 0), new Vector3(.32f, .1f, 1f), y); b.Box(new Vector3(0, .55f, -.45f), new Vector3(.38f, .45f, .45f), y); b.Box(new Vector3(0, .82f, -.42f), new Vector3(.34f, .1f, .6f), k);
            b.Box(new Vector3(0, .7f, .55f), new Vector3(.3f, .8f, .12f), y); b.Box(new Vector3(0, 1.12f, .5f), new Vector3(.75f, .07f, .07f), k); b.Box(new Vector3(0, .95f, .64f), new Vector3(.2f, .2f, .08f), K("#ffe9b8", 0)); b.Box(new Vector3(0, 1.12f, -.62f), new Vector3(.5f, .45f, .45f), K("#8c2338", 1));
            foreach (float z in new[] { -.55f, .6f }) { b.Box(new Vector3(0, .18f, z), new Vector3(.12f, .36f, .26f), k); b.Box(new Vector3(0, .18f, z), new Vector3(.12f, .26f, .36f), k); b.Box(new Vector3(0, .18f, z), new Vector3(.14f, .12f, .12f), g); } return b.Done();
        }
        public static Mesh Drone()
        {
            var b = new B(); b.Box(Vector3.zero, new Vector3(.34f, .14f, .34f), K("#f0b01e", 1)); b.Box(new Vector3(0, -.14f, 0), new Vector3(.22f, .18f, .22f), K("#c98d4e", 1)); b.Box(new Vector3(0, .0f, .18f), new Vector3(.12f, .08f, .04f), K("#5ad8ff", 0));
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { b.Box(new Vector3(x * .24f, .04f, z * .24f), new Vector3(.08f, .06f, .08f), K("#1b1a24", .5f)); b.Box(new Vector3(x * .24f, .09f, z * .24f), new Vector3(.32f, .015f, .05f), K("#9db4ff", .5f)); } return b.Done();
        }
        public static Mesh Pizza()
        {
            var b = new B(); Vector3 a = new Vector3(0, .05f, -.35f), c = new Vector3(-.26f, .05f, .25f), d = new Vector3(.26f, .05f, .25f), u = Vector3.up * .08f; Color ch = K("#ffc65a", 1); b.Tri(a + u, c + u, d + u, ch); b.Tri(a, d, c, ch); b.Quad(a, c, c + u, a + u, ch); b.Quad(d, a, a + u, d + u, ch); b.Box(new Vector3(0, .1f, .29f), new Vector3(.6f, .15f, .12f), K("#b8713a", 1));
            foreach (var p in new[] { new Vector3(0, .15f, .05f), new Vector3(-.09f, .15f, .15f), new Vector3(.1f, .15f, .16f), new Vector3(0, .15f, -.12f) }) b.Box(p, new Vector3(.08f, .03f, .08f), K("#e2452b", 1)); return b.Done();
        }
        // Plan 5: a street lamp, the wheel of a pizza cutter, a spike, a chest.
        public static Mesh LampPost() { var b = new B(); Color d = K("#2a2740", .5f); b.Tube(0, .22f, .12f, .16f, 8, d); b.Tube(.12f, .06f, 2.3f, .05f, 7, d); b.Tube(2.3f, .13f, 2.62f, .22f, 8, K("#ffe9b8", 0)); b.Tube(2.62f, .27f, 2.8f, .02f, 8, d); return b.Done(); }
        public static Mesh Wheel() { var b = new B(); b.Disc(Vector3.zero, 1, .05f, 18, K("#dfe6f8", .5f)); b.Disc(Vector3.zero, .8f, .08f, 14, K("#aeb6cc", .5f)); b.Disc(Vector3.zero, .24f, .16f, 8, K("#e2452b", 1)); foreach (int k in new[] { -1, 1 }) b.Box(new Vector3(k * .5f, 0, 0), new Vector3(.3f, .09f, .1f), K("#5ad8ff", 0)); return b.Done(); }
        // One wing of a night moth, from the body to the right; the body belongs to the left half.
        public static Mesh MothWing(bool body)
        {
            var b = new B(); Color w = K("#8f7be0", .2f), l = K("#e6dcff", 0), d = K("#3b2f66", 1), g = K("#ffd98a", 0);
            void Fan(Vector3 c, Color k, float y, params float[] xz) { Vector3 P(int i) => new Vector3(xz[i % xz.Length], y, xz[(i + 1) % xz.Length]); for (int i = 0; i < xz.Length; i += 2) { b.Tri(c + Vector3.up * y, P(i), P(i + 2), k); b.Tri(c - Vector3.up * y, P(i + 2) - Vector3.up * 2 * y, P(i) - Vector3.up * 2 * y, k); } } // both sides
            Fan(new Vector3(.17f, 0, .1f), l, .004f, .02f, .06f, .2f, .27f, .4f, .33f, .37f, .14f, .27f, .01f, .03f, 0); Fan(new Vector3(.17f, 0, .1f), w, .008f, .03f, .06f, .2f, .24f, .35f, .28f, .32f, .13f, .25f, .03f, .04f, .01f); // front wing with a pale rim
            Fan(new Vector3(.13f, 0, -.1f), l, .003f, .02f, .01f, .24f, 0, .29f, -.13f, .2f, -.26f, .09f, -.2f); Fan(new Vector3(.13f, 0, -.1f), w, .006f, .03f, 0, .21f, -.02f, .25f, -.13f, .18f, -.22f, .09f, -.17f); Fan(new Vector3(.22f, 0, .15f), g, .012f, .18f, .15f, .22f, .19f, .26f, .15f, .22f, .11f); // hind wing, the eye spot
            if (body) { b.Box(Vector3.zero, new Vector3(.05f, .05f, .27f), d); foreach (int x in new[] { -1, 1 }) b.Box(new Vector3(x * .04f, .04f, .19f), new Vector3(.014f, .014f, .12f), l); } return b.Done();
        }
        // The wall of a mime: only its edge and two palms can be seen. One unit to each side, one unit high.
        public static Mesh Pane() { var b = new B(); Color c = K("#9db4ff", 0); foreach (int x in new[] { -1, 1 }) { b.Box(new Vector3(x, .5f, 0), new Vector3(.03f, 1, .04f), c); b.Box(new Vector3(x * .5f, .98f, 0), new Vector3(1, .02f, .04f), c); b.Box(new Vector3(x * .22f, .58f, 0), new Vector3(.1f, .06f, .05f), c); for (int k = 0; k < 4; k++) b.Box(new Vector3(x * .22f + (k - 1.5f) * .027f, .635f, 0), new Vector3(.018f, .05f, .05f), c); } return b.Done(); }
        // A small carousel that comes down from above, one unit in radius.
        public static Mesh Carousel()
        {
            var b = new B(); Color red = K("#e2452b", 1), cream = K("#ffefd2", 1), gold = K("#ffc23a", 0); b.Tube(0, 1, .06f, 1, 16, red); b.Tube(.06f, 1, .061f, 0, 16, cream); b.Tube(.06f, .12f, 1.05f, .1f, 8, gold); b.Tube(1, 1.02f, 1.06f, 1.02f, 16, gold); b.Tube(1.06f, 1.02f, 1.5f, .02f, 16, red);
            for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3; var p = new Vector3(Mathf.Cos(a) * .74f, 0, Mathf.Sin(a) * .74f); b.Box(p + Vector3.up * .53f, new Vector3(.03f, .95f, .03f), gold); b.Box(p + Vector3.up * .45f, new Vector3(.16f, .14f, .16f), k % 2 == 0 ? cream : K("#5ad8ff", 1)); } return b.Done();
        }
        public static Mesh Knife() { var b = new B(); b.Box(new Vector3(0, .02f, 0), new Vector3(.05f, .26f, .05f), K("#8c2338", .5f)); b.Box(new Vector3(0, .16f, 0), new Vector3(.16f, .03f, .06f), K("#ffc23a", .5f)); b.Box(new Vector3(0, .5f, 0), new Vector3(.075f, .66f, .018f), K("#dfe6f8", .5f)); b.Tri(new Vector3(-.0375f, .83f, 0), new Vector3(.0375f, 1, 0), new Vector3(.0375f, .83f, 0), K("#dfe6f8", .5f)); b.Tri(new Vector3(.0375f, .83f, 0), new Vector3(.0375f, 1, 0), new Vector3(-.0375f, .83f, 0), K("#dfe6f8", .5f)); return b.Done(); }
        public static Mesh Umbrella() { var b = new B(); Color r = K("#e2452b", 1), c = K("#ffefd2", 1); b.Tube(0, .02f, .3f, .02f, 6, K("#2a2740", .5f)); for (int k = 0; k < 5; k++) b.Tube(.22f + .14f * k, .115f - .02f * k, .36f + .14f * k, .095f - .02f * k, 8, k % 2 == 0 ? r : c); b.Tube(.92f, .015f, 1.02f, .004f, 6, K("#ffc23a", .5f)); return b.Done(); }
        public static Mesh Spike() { var b = new B(); b.Tube(0, .09f, .62f, 0, 5, K("#dfe6f8", .5f)); return b.Done(); }
        public static Mesh ChestMesh() { var b = new B(); Color w = K("#a8683a", 1), y = K("#ffc23a", .5f); b.Box(new Vector3(0, .32f, 0), new Vector3(1.1f, .64f, .7f), w); b.Box(new Vector3(0, .74f, 0), new Vector3(1.12f, .2f, .72f), K("#c98d4e", 1)); b.Box(new Vector3(0, .87f, 0), new Vector3(1, .1f, .5f), K("#c98d4e", 1)); foreach (int x in new[] { -1, 1 }) b.Box(new Vector3(x * .38f, .47f, 0), new Vector3(.12f, .95f, .77f), y); b.Box(new Vector3(0, .64f, 0), new Vector3(1.15f, .07f, .76f), y); b.Box(new Vector3(0, .58f, .37f), new Vector3(.22f, .26f, .1f), K("#ffe27a", 0)); return b.Done(); }
        // The coin train: an engine and an open wagon full of gold, facing z, wheels on the street.
        static void Wheels(B b) { Color k = K("#1b1a24", .5f); foreach (int x in new[] { -1, 1 }) foreach (float z in new[] { -.36f, .36f }) { b.Box(new Vector3(x * .36f, .17f, z), new Vector3(.12f, .34f, .24f), k); b.Box(new Vector3(x * .36f, .17f, z), new Vector3(.12f, .24f, .34f), k); b.Box(new Vector3(x * .43f, .17f, z), new Vector3(.03f, .1f, .1f), K("#ffe27a", 0)); } }
        public static Mesh Loco() { var b = new B(); Color red = K("#e2452b", 1), y = K("#ffc23a", 0), d = K("#2a2740", .5f); Wheels(b); b.Box(new Vector3(0, .42f, 0), new Vector3(.66f, .2f, 1.2f), d); b.Box(new Vector3(0, .72f, .22f), new Vector3(.52f, .44f, .72f), red); b.Box(new Vector3(0, .9f, -.36f), new Vector3(.7f, .8f, .48f), red); b.Box(new Vector3(0, 1.34f, -.36f), new Vector3(.82f, .1f, .6f), y); b.Box(new Vector3(0, 1.08f, -.11f), new Vector3(.5f, .26f, .04f), K("#ffe9b8", 0)); foreach (int x in new[] { -1, 1 }) b.Box(new Vector3(x * .36f, 1.02f, -.36f), new Vector3(.04f, .3f, .3f), K("#ffe9b8", 0)); b.Box(new Vector3(0, 1.1f, .42f), new Vector3(.17f, .34f, .17f), d); b.Box(new Vector3(0, 1.31f, .42f), new Vector3(.27f, .09f, .27f), y); b.Box(new Vector3(0, .72f, .6f), new Vector3(.2f, .2f, .06f), K("#ffefd2", 0)); b.Box(new Vector3(0, .36f, .66f), new Vector3(.6f, .12f, .14f), y); return b.Done(); }
        // The tram that runs through the crowd: 11.2 m, front at +z. Its two lamps are eyes and its bumper has teeth.
        public static Mesh Tram()
        {
            var b = new B(); Color red = K("#b8382c", .5f), deep = K("#7a2430", 1), cream = K("#e6d2a8", 1), dark = K("#1b1a26", .5f), glow = K("#ffbe6a", 0), eye = K("#fff0b0", 0), steel = K("#8b95a6", .5f), gold = K("#ffc23a", 0); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            b.Box(V(0, .95f, 0), V(2.46f, 1.2f, 10.6f), red); b.Box(V(0, .42f, 0), V(2.1f, .3f, 10), dark); b.Box(V(0, 1.58f, 0), V(2.52f, .12f, 10.7f), cream); b.Box(V(0, 1.02f, 0), V(2.5f, .1f, 10.62f), deep); b.Box(V(0, 2.14f, 0), V(2.34f, 1.02f, 10.4f), glow); for (float z = -5.2f; z < 5.3f; z += 1.3f) b.Box(V(0, 2.14f, z), V(2.44f, 1.04f, .17f), red);
            b.Box(V(0, 2.8f, 0), V(2.54f, .3f, 10.9f), cream); b.Box(V(0, 3.02f, 0), V(1.9f, .18f, 9.6f), K("#c8b48c", 1)); foreach (float z in new[] { -2.4f, 2.4f }) b.Box(V(0, 3.2f, z), V(.9f, .2f, 1.4f), dark); foreach (float x in new[] { -.55f, .55f }) { b.Box(V(x, 3.55f, -.4f), V(.06f, .7f, .06f), dark); } b.Box(V(0, 3.92f, -.4f), V(1.7f, .07f, .1f), dark);
            foreach (int e in new[] { -1, 1 })
            {   // both ends: a narrower nose, the driver's window
                b.Box(V(0, .95f, e * 5.42f), V(2.1f, 1.16f, .4f), red); b.Box(V(0, 2.12f, e * 5.3f), V(2.0f, .98f, .36f), glow); foreach (float x in new[] { -1f, 0, 1 }) b.Box(V(x, 2.12f, e * 5.46f), V(.12f, 1.02f, .12f), red); b.Box(V(-.5f, 1.92f, e * 5.5f), V(.42f, .5f, .06f), dark); b.Box(V(-.5f, 2.26f, e * 5.5f), V(.22f, .24f, .06f), dark); b.Box(V(0, 2.86f, e * 5.5f), V(1.1f, .34f, .12f), dark); b.Box(V(0, 2.86f, e * 5.57f), V(.5f, .16f, .04f), gold);
                foreach (float x in new[] { -.66f, .66f }) { b.Disc(V(x, 1.1f, e * 5.66f), .29f, .1f, 12, dark); b.Disc(V(x, 1.1f, e * 5.7f), .22f, .1f, 12, e > 0 ? eye : K("#ff4030", 0)); } b.Box(V(0, .44f, e * 5.72f), V(2.2f, .26f, .24f), steel);
            }
            for (int k = 0; k < 7; k++) { float x = -.9f + k * .3f; b.Tri(V(x - .13f, .56f, 5.86f), V(x, .84f, 5.8f), V(x + .13f, .56f, 5.86f), cream); b.Tri(V(x - .13f, .34f, 5.86f), V(x + .13f, .34f, 5.86f), V(x, .1f, 5.8f), cream); }
            foreach (float z in new[] { -3.6f, -2.5f, 2.5f, 3.6f }) foreach (float x in new[] { -.8f, .8f }) b.Box(V(x, .3f, z), V(.16f, .56f, .62f), steel); return b.Done();
        }
        public static Mesh Wagon() { var b = new B(); Color blue = K("#4a6ad8", 1), y = K("#ffc23a", 0); Wheels(b); b.Box(new Vector3(0, .5f, 0), new Vector3(.68f, .36f, 1f), blue); b.Box(new Vector3(0, .7f, 0), new Vector3(.74f, .07f, 1.06f), y); b.Box(new Vector3(0, .8f, .05f), new Vector3(.46f, .16f, .6f), y); b.Box(new Vector3(0, .9f, -.05f), new Vector3(.26f, .12f, .34f), K("#ffe27a", 0)); b.Box(new Vector3(0, .4f, .58f), new Vector3(.08f, .06f, .2f), K("#2a2740", .5f)); return b.Done(); }
        public static Mesh MagnetMesh()
        {
            var b = new B(); Color r = K("#e2452b", .5f), w = K("#ffefd2", 0); b.Box(new Vector3(0, .1f, 0), new Vector3(.42f, .14f, .14f), r); foreach (int x in new[] { -1, 1 }) { b.Box(new Vector3(x * .14f, .24f, 0), new Vector3(.14f, .2f, .14f), r); b.Box(new Vector3(x * .14f, .39f, 0), new Vector3(.14f, .1f, .14f), w); } return b.Done();
        }
        public static Mesh Capsule(string body, string eyes)
        {   // stand-in body until a model is baked
            var b = new B(); int n = 8; float[] r = { .18f, .3f, .34f, .26f, .2f, .22f, .12f }, y = { 0, .3f, .9f, 1.25f, 1.35f, 1.55f, 1.72f }; Color k = K(body, 1);
            for (int j = 0; j < 6; j++) for (int i = 0; i < n; i++) { Vector3 P(int a, int q) { float t = a * Mathf.PI * 2 / n; return new Vector3(Mathf.Cos(t) * r[q], y[q], Mathf.Sin(t) * r[q]); } b.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), k); }
            foreach (int x in new[] { -1, 1 }) b.Box(new Vector3(x * .08f, 1.5f, .2f), Vector3.one * .06f, K(eyes, 0)); return b.Done();
        }
    }
}

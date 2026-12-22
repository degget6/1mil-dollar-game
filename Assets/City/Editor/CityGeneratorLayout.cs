using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Where everything stands. x east, z north, the square is at 0,0 and the moon stands over the north avenue.
    public static partial class CityGenerator
    {
        class Raise { public Vector2[] p; public Color c; public float type; }
        static readonly List<Raise> raises = new();
        static readonly Color Asphalt = C("#333b47"), Kerb = C("#626a73"), Paint = C("#b4b8b4");
        static Vector2[] RectP(float x0, float z0, float x1, float z1) => new[] { V2(x0, z0), V2(x1, z0), V2(x1, z1), V2(x0, z1) };
        static void Up(Vector2[] p, Color c, float type = 1) { raises.Add(new Raise { p = p, c = c, type = type }); StampPoly(p, CityMap.Raised); }
        static Vector2[] Grow(Vector2[] p, params float[] w)
        {   // push edge i outwards by w[i]
            int n = p.Length; var o = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                int h = (i + n - 1) % n; Vector2 b = p[i], d1 = (b - p[h]).normalized, d2 = (p[(i + 1) % n] - b).normalized, q = b + new Vector2(d1.y, -d1.x) * w[h], s = b + new Vector2(d2.y, -d2.x) * w[i] - q; float cr = d1.x * d2.y - d1.y * d2.x; o[i] = q + d1 * ((s.x * d2.y - s.y * d2.x) / cr);
            }
            return o;
        }
        static bool Inside(Vector2[] p, Vector2 q) { bool r = false; for (int i = 0, j = p.Length - 1; i < p.Length; j = i++) if (p[i].y > q.y != p[j].y > q.y && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) r = !r; return r; }
        static void StampPoly(Vector2[] p, byte set)
        {
            Vector2 lo = p[0], hi = p[0]; foreach (var q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            for (int j = 0; j < map.H; j++) for (int i = 0; i < map.W; i++) { var c = map.Origin + new Vector2(i + 0.5f, j + 0.5f) * CityMap.Cell; if (c.x > lo.x && c.x < hi.x && c.y > lo.y && c.y < hi.y && Inside(p, c)) map.Flags[j * map.W + i] |= set; }
        }

        struct BlockDef { public Vector2[] p; public float depth; public int seed; }
        static readonly List<BlockDef> blocks = new(); static readonly List<Vector2> openCorners = new(); // no trees near street corners and crossings
        // building block with pavement of the given width along every edge
        static void B(Vector2[] p, float[] w, float depth = 10) { blocks.Add(new BlockDef { p = p, depth = depth, seed = 100 + blocks.Count * 17 }); var pave = Grow(p, w); openCorners.AddRange(pave); Paved(pave); StampPoly(Chamfer(p), CityMap.Blocked | CityMap.Tall); }
        static void Paved(Vector2[] p) { var z = ZoneAt(Mean(p)); Up(p, C(z.slab), z.pave); }
        const float Cut = 2.2f; // corner houses have a cut corner
        static Vector2[] Chamfer(Vector2[] p) { var o = new List<Vector2>(); for (int i = 0; i < p.Length; i++) { o.Add(p[i] + (p[(i + p.Length - 1) % p.Length] - p[i]).normalized * Cut); o.Add(p[i] + (p[(i + 1) % p.Length] - p[i]).normalized * Cut); } return o.ToArray(); }

        static void Strip(Vector2 a, Vector2 b, float w, float y, Color c, float type)
        {
            Vector2 d = (b - a).normalized, s = new Vector2(d.y, -d.x) * w / 2; var t = new Vector4(type, 0); g.World(Mat.Ground, V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2));
            int i = g.V(V3(a.x - s.x, y, a.y - s.y), Vector3.up, c, t); g.V(V3(b.x - s.x, y, b.y - s.y), Vector3.up, c, t); g.V(V3(b.x + s.x, y, b.y + s.y), Vector3.up, c, t); g.V(V3(a.x + s.x, y, a.y + s.y), Vector3.up, c, t); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3);
        }
        static void Poly(Vector2[] p, float y, Color c, float type) { var m = Mean(p); g.World(Mat.Ground, V3(m.x, 0, m.y)); Cap(p, y, c); g.Retype(p.Length, new Vector4(type, 0)); }
        static Vector2[] Oval(Vector2 c, float rx, float rz, int n = 24) { var o = new Vector2[n]; for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2 / n; o[i] = c + new Vector2(Mathf.Cos(t) * rx, Mathf.Sin(t) * rz); } return o; }
        static void Path(float w, Color c, float type, float y, params Vector2[] p)
        {   // smooth curve through the points with a dark earth border under it
            var q = new List<Vector2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 6; k++) { float t = k / 6f, t2 = t * t, t3 = t2 * t; Vector2 a = p[Mathf.Max(i - 1, 0)], b = p[i], d = p[i + 1], e = p[Mathf.Min(i + 2, p.Length - 1)]; q.Add(0.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t2 + (3 * b - a - 3 * d + e) * t3)); }
            q.Add(p[^1]); Ribbon(q, w + 0.36f, K + 0.018f, Mul(c, 0.6f), type); Ribbon(q, w, y, c, type);
            for (int i = 0; i + 1 < q.Count; i++) Keep((q[i] + q[i + 1]) / 2, V2(w + 0.6f, (q[i + 1] - q[i]).magnitude), Yaw(q[i + 1] - q[i]));
        }
        static void Ribbon(List<Vector2> q, float w, float y, Color c, float type)
        {
            Vector2 Side(int i) { var d = (q[Mathf.Min(i + 1, q.Count - 1)] - q[Mathf.Max(i - 1, 0)]).normalized; return new Vector2(d.y, -d.x) * w / 2; }
            for (int i = 0; i + 1 < q.Count; i++)
            {
                Vector2 a = q[i], b = q[i + 1], s = Side(i), e = Side(i + 1); var t = new Vector4(type, 0); g.World(Mat.Ground, V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2));
                int v = g.V(V3(a.x - s.x, y, a.y - s.y), Vector3.up, c, t); g.V(V3(b.x - e.x, y, b.y - e.y), Vector3.up, c, t); g.V(V3(b.x + e.x, y, b.y + e.y), Vector3.up, c, t); g.V(V3(a.x + s.x, y, a.y + s.y), Vector3.up, c, t); g.T(v, v + 1, v + 2); g.T(v, v + 2, v + 3);
            }
        }

        static bool IsUp(Vector2 p) => (map.At(p.x, p.y) & CityMap.Raised) != 0;
        static bool Is(Vector2 p, byte f) => (map.At(p.x, p.y) & f) != 0;
        static void Zebra(Vector2 c, Vector2 along, float hw)
        {   // along = walking direction
            Vector2 s = new Vector2(along.y, -along.x); for (float t = -hw + 0.5f; t < hw - 0.2f; t += 0.95f) Strip(c + along * t - s * 1.5f, c + along * t + s * 1.5f, 0.5f, 0.016f, Paint, 5); Keep(c, V2(3.6f, hw * 2 + 3), Yaw(along)); for (float t = -hw - 2; t <= hw + 2; t += 1.5f) openCorners.Add(c + along * t);
        }
        static void Street(Vector2 a, Vector2 b, float hw, int lamp, float cars, int trees, Rnd r, bool zebra = true, bool dashes = true, string glow = null, float lampStep = 17)
        {
            Vector2 d = (b - a).normalized, s = new Vector2(d.y, -d.x); float L = (b - a).magnitude, yaw = Yaw(d);
            bool Bounded(Vector2 p) => IsUp(p + s * (hw + 0.8f)) && IsUp(p - s * (hw + 0.8f)) && !IsUp(p + s * (hw - 0.6f)) && !IsUp(p - s * (hw - 0.6f));
            if (zebra) foreach (float t in new[] { 2.2f, L - 2.2f }) if (Bounded(a + d * t)) Zebra(a + d * t, s, hw);
            if (dashes) for (float t = 5; t < L - 5; t += 5) if (Bounded(a + d * t)) Strip(a + d * t, a + d * (t + 2.4f), 0.16f, 0.014f, Paint, 5);
            for (float t = 9; t < L - 5; t += 31)
            {
                var m = a + d * t + s * r.F(-1.5f, 1.5f); At(m, 0, Mat.Small, 0.012f); g.Disc(Vector3.zero, Vector3.up, 0.42f, 12, C("#2a2839")); g.Disc(V3(0, 0.003f, 0), Vector3.up, 0.34f, 12, C("#4a4663"));
                for (int k = -2; k <= 2; k++) g.Box(V3(0, 0.006f, k * 0.12f), V3(0.5f, 0.006f, 0.04f), C("#2a2839"));
            }
            bool left = false;
            for (float t = 4.5f; t < L - 2; t += lampStep / 2) { left = !left; float q = left ? 1 : -1; var p = a + d * t + s * q * (hw + 0.55f); if (IsUp(p) && !IsUp(a + d * t + s * q * (hw - 0.8f))) StreetLamp(p, Yaw(-s * q), lamp, glow); }
            if (trees >= 0) foreach (float q in new[] { 1f, -1f }) for (float t = 7 + r.F(0, 2); t < L - 4; t += r.F(8.5f, 11))
            { var p = a + d * t + s * q * (hw + 0.85f); if (IsUp(p) && !IsUp(p - s * q * 1.6f) && Free(p, V2(1.2f, 2.2f), yaw, 0)) Tree(p, ZoneAt(p).tree, r.F(0.85f, 1.05f), r); }
            if (cars > 0) foreach (float q in new[] { 1f, -1f })
            {
                if (hw < 5 && q > 0) continue; // narrow streets: cars on one side only
                for (float t = 6; t < L - 6; t += r.F(5.6f, 7.5f))
                {
                    var p = a + d * t + s * q * (hw - 1.12f); if (!r.P(cars) || !Bounded(a + d * (t + 3)) || !Bounded(a + d * (t - 3))) continue;
                    int ty = r.Pick(0, 0, 1, 1, 2, 3); Car(p, yaw + (q > 0 ? 0 : 180) + r.F(-2.5f, 2.5f), ty == 3 ? "#e8b02c" : r.Pick(CarCols), ty, r.P(0.13f));
                }
            }
            foreach (float q in new[] { 1f, -1f }) for (float t = 5; t < L - 3; t += r.F(9, 15))
            {
                var p = a + d * t + s * q * (hw + 0.6f); if (!IsUp(p) || IsUp(p - s * q * 1.4f)) continue;
                switch (r.I(0, 7)) { case 0: Hydrant(p); break; case 1: if (r.P(0.4f)) PostBox(p, Yaw(-s * q)); else Bin(p); break; case 2: case 3: Bin(p); break; case 4: Bench(p + s * q * 0.15f, Yaw(-s * q)); break; case 5: for (int k = 0; k < 4; k++) Bollard(p + d * k * 1.4f); break; }
            }
        }
        static void Rails(params Vector2[] p)
        {
            int n = p.Length; bool ring = p[0] == p[n - 1]; Vector2 Side(int i) { var d = (p[i + 1] - p[i]).normalized; return new Vector2(d.y, -d.x); }
            Vector2 Joint(int i) // both rails meet exactly on the bisector, so curves have no steps
            {
                Vector2 a = i > 0 ? Side(i - 1) : ring ? Side(n - 2) : Side(0), b = i < n - 1 ? Side(i) : ring ? Side(0) : Side(n - 2), m = (a + b).normalized; return m * 0.72f / Vector2.Dot(m, a);
            }
            for (int i = 0; i + 1 < n; i++) foreach (float q in new[] { -1f, 1f })
            {
                Vector2 a = p[i] + Joint(i) * q, b = p[i + 1] + Joint(i + 1) * q, d = (b - a).normalized * 0.006f;
                Strip(a - d, b + d, 0.22f, 0.010f, C("#20262f"), 4); Strip(a - d, b + d, 0.08f, 0.020f, C("#7d8791"), 4);
            }
        }

        static void Plan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear();
            // pavement round the whole edge
            for (int k = 0; k < 7; k++) { float a = -119 + k * 34, b = a + 34; Paved(RectP(-119, a, -116, b)); Paved(RectP(Mathf.Max(a, -116), 116, Mathf.Min(b, 116), 119)); }
            Up(new[] { V2(-19, -25), V2(19, -25), V2(25, -19), V2(25, 19), V2(19, 25), V2(-19, 25), V2(-25, 19), V2(-25, -19) }, C("#4e534d"), 2);
            // widths: rectangles list south, east, north, west
            B(RectP(-60, 12, -37, 60), new[] { 4.5f, 4, 3, 3 }); B(RectP(-33, 37, -12, 60), new[] { 4, 4.5f, 3, 0 }); B(RectP(-60, 74, -38, 105), new[] { 3f, 4, 3, 3 }); B(RectP(-34, 74, -12, 105), new[] { 3, 4.5f, 3, 0 });
            B(new[] { V2(12, 37), V2(28, 37), V2(57, 66), V2(12, 66) }, new[] { 4f, 3, 3, 4.5f }); B(RectP(12, 78, 38, 105), new[] { 3f, 4, 3, 4.5f }); B(new[] { V2(42, 78), V2(69, 78), V2(96, 105), V2(42, 105) }, new[] { 3f, 3, 3, 0 });
            B(new[] { V2(37, 12), V2(67, 12), V2(67, 56), V2(37, 26) }, new[] { 4.5f, 3, 3, 4 }); B(RectP(79, 12, 105, 40), new[] { 4.5f, 3, 4, 3 });
            B(RectP(37, -62, 60, -12), new[] { 3, 3, 4.5f, 4 }); B(RectP(7, -62, 33, -37), new[] { 3f, 0, 4, 3 }); B(RectP(7, -105, 50, -76), new[] { 3f, 4, 3, 3 }); B(RectP(54, -105, 105, -76), new[] { 3f, 3, 3, 0 });
            B(RectP(-60, -50, -37, -12), new[] { 2f, 4, 4.5f, 3 }); B(RectP(-33, -50, -7, -37), new[] { 2f, 3, 4, 0 }, 6.5f); B(RectP(-21, -92, -7, -56), new[] { 0f, 3, 4, 0 }, 7); B(RectP(-62, -105, -40, -92), new[] { 3f, 4, 0, 3 }, 6.5f); B(RectP(-36, -105, -7, -92), new[] { 3f, 3, 0, 0 }, 6.5f);
            B(RectP(-105, -50, -76, -12), new[] { 3f, 3, 4.5f, 3 }); B(RectP(-105, -105, -76, -64), new[] { 3f, 3, 3, 3 });
            // open districts: park, playground, building site, market, parking edges, tram stop, green middle of the station avenue
            Paved(RectP(-116, 7.5f, -71, 63)); Paved(RectP(-116, 71, -71, 116)); Up(new[] { V2(76, 44), V2(108, 44), V2(108, 101.24f), V2(76, 69.24f) }, C("#5a4c40"), 4);
            Up(RectP(-65, -92, -21, -52), C("#4c483e"), 6); Paved(RectP(76, -11, 85, -7.5f)); Paved(RectP(95, -11, 116, -7.5f)); Paved(RectP(76, -65, 88, -62)); Paved(RectP(97, -65, 116, -62)); Paved(RectP(71, -54, 73.5f, -18));
            PlanSouthEast(); // after the old blocks: a house looks by its place in the list
            Paved(RectP(83, 3.5f, 97, 7.5f)); foreach (float x in new[] { -58f, -78f }) Paved(RectP(x - 7, -1.5f, x + 7, 1.5f)); Paved(RectP(-103, -6.2f, -94.6f, 6.2f));
            float mid = level.min.x + level.size / 2, mz = level.min.y + level.size / 2, half = level.size / 2 - 3; foreach (float s in new[] { -1f, 1f }) { map.Stamp(V2(mid, mz + s * half), V2(level.size, 6), 0, 3); map.Stamp(V2(mid + s * half, mz), V2(6, level.size), 0, 3); }
        }

        static void GroundMeshes()
        {
            for (int x = 0; x < Geo.Count; x++) for (int z = 0; z < Geo.Count; z++)
            {   // tiles with the canal cut out
                var tiles = new List<Rect> { new Rect(Geo.Corner.x + x * Geo.Chunk, Geo.Corner.y + z * Geo.Chunk, Geo.Chunk, Geo.Chunk) };
                foreach (var h in holes) { var cut = new List<Rect>(); foreach (var t in tiles) { if (!t.Overlaps(h)) { cut.Add(t); continue; } float z0 = Mathf.Max(t.yMin, h.yMin), z1 = Mathf.Min(t.yMax, h.yMax); cut.Add(Rect.MinMaxRect(t.xMin, t.yMin, t.xMax, z0)); cut.Add(Rect.MinMaxRect(t.xMin, z1, t.xMax, t.yMax)); cut.Add(Rect.MinMaxRect(t.xMin, z0, h.xMin, z1)); cut.Add(Rect.MinMaxRect(h.xMax, z0, t.xMax, z1)); } tiles = cut.FindAll(q => q.width > 0.01f && q.height > 0.01f); }
                foreach (var t in tiles) Poly(RectP(t.xMin, t.yMin, t.xMax, t.yMax), 0, level.ground, level.groundType);
            }
            foreach (var q in raises)
            {
                Poly(q.p, K, q.c, q.type); int n = q.p.Length;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = q.p[i], b = q.p[(i + 1) % n], d = (b - a).normalized, o = new Vector2(d.y, -d.x); float L = (b - a).magnitude; int k = Mathf.Max(1, Mathf.RoundToInt(L / 1.5f));
                    for (int j = 0; j < k; j++)
                    {   // kerb stones only where the pavement really ends
                        Vector2 u = a + d * L * j / k, w = a + d * L * (j + 1) / k, c = (u + w) / 2; if (IsUp(c + o * 0.4f) || Is(c + o * 0.4f, CityMap.Tall)) continue; Strip(u - o * 0.14f, w - o * 0.14f, 0.28f, K + 0.004f, Mul(Kerb, 0.92f + 0.16f * (j % 2)), 9);
                        g.Quad(V3(u.x, 0, u.y), V3(w.x, 0, w.y), V3(w.x, K + 0.004f, w.y), V3(u.x, K + 0.004f, u.y), V3(o.x, 0, o.y), Mul(Kerb, 0.5f), Kerb); g.Retype(4, new Vector4(9, 0));
                    }
                }
            }
        }

        // Big simple hall for landmarks at the edge: walls, cornice, roof slab. Edge 0 is the front.
        static void Hall(Vector2[] p, float H, int kind, float cw, float fh, float lit, int type, Color col, Color trim)
        {
            var m = Mean(p); g.World(Mat.Facade, V3(m.x, 0, m.y)); heights.Stamp(p, H);
            for (int i = 0; i < p.Length; i++) { Vector2 a = p[i], b = p[(i + 1) % p.Length]; float L = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / cw)); WallQ(a, b, 0, H, 0, n, 0, H / fh, 7.37f + type, i == 0 ? kind : 4, L / n, fh, lit, type, col); }
            g.Use(Mat.Solid);
            for (int i = 0; i < p.Length; i++) { Vector2 a = p[i], b = p[(i + 1) % p.Length], o = (b - a).normalized; o = new Vector2(o.y, -o.x) * 0.15f; foreach (var (y, w, h) in new[] { (H - 0.5f, 0.5f, 0.3f), (H, 0.9f, 0.35f) }) g.Bar(V3(a.x + o.x, y, a.y + o.y), V3(b.x + o.x, y, b.y + o.y), w, trim, h); }
            Cap(p, H + 0.1f, C("#2d333f"));
        }
        static void EdgeRows()
        {
            var r = new Rnd(77); float D = 12;
            Row(V2(-131, 119), V2(-14, 119), D, r); Row(V2(14, 119), V2(131, 119), D, r); r = new Rnd(78); Row(V2(131, 119), V2(229, 119), D, r); Row(V2(217, 119), V2(217, 15), D, r); Row(V2(217, -15), V2(217, -217), D, r);
            Row(V2(229, -217), V2(-37, -217), D, r); Row(V2(-55, -217), V2(-131, -217), D, r); Row(V2(-119, -217), V2(-119, -20), D, r); Row(V2(-119, 20), V2(-119, 119), D, r);
            {   // hotel between the garden and the fair
                Building(new[] { V2(-37, -217), V2(-55, -217), V2(-55, -229), V2(-37, -229) }, 1, 8, r, (ZOld.walls, 8, 8, 0f), false, 0); At(V2(-46, -217), 0, Mat.Solid, 0); g.Soft(V3(-5.2f, 16, 0.9f), V3(1.8f, 13.5f, 0.3f), C("#1d1a2c"), 0.08f);
                foreach (float x in new[] { -6.13f, -4.27f }) g.Bar(V3(x, 9.4f, 1.0f), V3(x, 22.6f, 1.0f), 0.1f, E("#ff4f8a")); TextV("ГОТЕЛЬ", V3(-5.2f, 22.2f, 1.1f), Vector3.left, 1.5f, "#ffd27a", 1.7f); g.Halo(V3(-5.2f, 16, 1.6f), 7, Hex("#ff4f8a", 1), 0.14f); Light(V2(-51, -213), "#ff4f8a", 11, 0.9f);
            }
            {   // theatre under the moon
                Color w = C("#6d5a8c"), t = C("#b3a0b4"); Hall(new[] { V2(-14, 119), V2(14, 119), V2(14, 133), V2(-14, 133) }, 10.5f, 5, 4, 8.4f, 1, 0, w, t); At(V2(0, 119), 180, Mat.Solid, 0);
                for (int k = 0; k < 4; k++) g.Box(V3(0, 0.12f + k * 0.16f, 1.6f - k * 0.35f), V3(21 - k * 0.7f, 0.17f, 3.0f - k * 0.7f), Mul(t, 0.8f));
                for (int k = 0; k < 6; k++) g.Lathe(new[] { V2(0.7f, 0.6f), V2(0.7f, 0.85f), V2(0.52f, 1.0f), V2(0.44f, 7.6f), V2(0.55f, 7.7f), V2(0.7f, 8.05f), V2(0.7f, 8.2f) }, 14, t, V3(-8.5f + k * 3.4f, 0, 1.6f));
                g.Soft(V3(0, 8.7f, 1.2f), V3(19.5f, 1.0f, 2.6f), t, 0.08f); g.Panel(V3(-10, 9.2f, 2.5f), V3(10, 9.2f, 2.5f), V3(0, 12.4f, 2.5f), V3(0, 12.4f, 2.5f), V3(0, 10, 0), Mul(w, 1.1f), t);
                foreach (float s in new[] { -1f, 1f }) { g.Panel(V3(s * 10.2f, 9.2f, 2.7f), V3(s * 10.2f, 9.2f, -4), V3(0, 12.6f, -4), V3(0, 12.6f, 2.7f), Vector3.zero, S("#2f6f73"), S("#2f6f73")); g.Bar(V3(s * 10.2f, 9.2f, 2.7f), V3(0, 12.6f, 2.7f), 0.35f, t); }
                g.Cyl(V3(0, 10.6f, 2.5f), V3(0, 10.6f, 2.7f), 0.75f, 16, E("#ffd98a"));
                g.Lathe(new[] { V2(6.2f, 10.5f), V2(6.2f, 12.2f), V2(6.6f, 12.3f), V2(6.4f, 12.8f), V2(5.8f, 14.4f), V2(4.2f, 16.1f), V2(1.6f, 17.2f), V2(0.7f, 17.3f), V2(0.7f, 18.4f), V2(0.1f, 19.4f), V2(0, 20.6f) }, 24, S("#2f6f73"), V3(0, 0, -7));
                Text("ТЕАТР", V3(0, 8.72f, 2.56f), Vector3.left, 0.8f, "#ffd27a", 1.6f); g.SoftQuad(V3(0, 4.5f, 0.5f), V3(10, 0, 0), V3(0, 4.5f, 0), Hex("#ffb95c", 1), 0.12f); Block(V2(0, 117.4f), V2(21, 3.2f), 0, true); for (float x = -9; x <= 9; x += 3) Light(V2(x, 115.6f), "#ffb95c", 9, 0.8f);
            }
            {   // railway station
                Color w = C("#8a5a58"), t = C("#b89c94"); Hall(new[] { V2(-119, -20), V2(-119, 20), V2(-131, 20), V2(-131, -20) }, 12, 5, 5, 10, 1, 0, w, t); At(V2(-119, 0), 90, Mat.Solid, 0);
                foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 17.4f, 8, -2), V3(5, 16, 5), w); g.Soft(V3(s * 17.4f, 16.2f, -2), V3(5.8f, 0.5f, 5.8f), t, 0.1f); Pyramid(V3(s * 17.4f, 16.4f, -2), 2.8f, 0.1f, 5, S("#2a5a5c")); g.Box(V3(s * 17.4f, 12.8f, 0.52f), V3(1.2f, 3, 0.06f), Mul(E("#ffb95c"), 0.7f), 0); }
                g.Box(V3(0, 13.4f, -1), V3(14, 3.2f, 2.6f), w); g.Soft(V3(0, 15.1f, -1), V3(15, 0.4f, 3.2f), t, 0.1f); g.Cyl(V3(0, 16.9f, -0.9f), V3(0, 16.9f, 0.2f), 1.9f, 24, t); g.Cyl(V3(0, 16.9f, 0.2f), V3(0, 16.9f, 0.28f), 1.55f, 24, E("#ffe2a0")); g.Box(V3(0.02f, 17.4f, 0.34f), V3(0.14f, 1.1f, 0.05f), C("#1b1a24"), 0); g.Box(V3(-0.35f, 16.9f, 0.34f), V3(0.8f, 0.16f, 0.05f), C("#1b1a24"), 0);
                Text("ВОКЗАЛ", V3(0, 13.4f, 0.5f), Vector3.left, 1.7f, "#5ad8ff", 1.6f); g.SoftQuad(V3(0, 13.4f, 0.6f), V3(7, 0, 0), V3(0, 2.6f, 0), Hex("#5ad8ff", 1), 0.16f); g.Use(Mat.Prop).Soft(V3(0, 4.6f, 1.5f), V3(30, 0.3f, 3.2f), S("#2f5a63"), 0.08f);
                for (float x = -14; x <= 14; x += 7) { g.Bar(V3(x, 0, 2.7f), V3(x, 4.5f, 2.7f), 0.18f, Iron); g.Bar(V3(x, 6.6f, 0.1f), V3(x, 4.7f, 2.8f), 0.06f, Iron); g.Box(V3(x, 4.4f, 1.4f), V3(1.6f, 0.08f, 0.4f), E("#ffd9a0"), 0); Light(V2(-116.6f, -x), "#ffc070", 9, 1.1f); Block1(V2(-116.3f, -x)); }
            }
            {   // tram depot, its middle gate is the door to the next level: the hall has a real opening there
                Color w = C("#54607e"), t = C("#9c98b4"); Hall(new[] { V2(217, 15), V2(217, 4), V2(229, 4), V2(229, 15) }, 9.5f, 3, 5.5f, 9.5f, 2, 2, w, t); Hall(new[] { V2(217, -4), V2(217, -15), V2(229, -15), V2(229, -4) }, 9.5f, 3, 5.5f, 9.5f, 2, 2, w, t); At(V2(217, 0), 270, Mat.Solid, 0);
                g.Panel(V3(-15, 9.6f, 0.2f), V3(15, 9.6f, 0.2f), V3(6, 13.5f, 0.2f), V3(-6, 13.5f, 0.2f), V3(0, 5, -5), w, Mul(w, 1.2f)); g.Bar(V3(-15, 9.8f, 0.2f), V3(-6, 13.6f, 0.2f), 0.4f, t); g.Bar(V3(15, 9.8f, 0.2f), V3(6, 13.6f, 0.2f), 0.4f, t); g.Bar(V3(-6, 13.6f, 0.2f), V3(6, 13.6f, 0.2f), 0.4f, t); g.Box(V3(0, 9.75f, -5.8f), V3(8.4f, 0.5f, 12.4f), Mul(w, 0.6f)); g.Box(V3(0, 5, -7), V3(8, 10, 0.3f), Mul(w, 0.25f));
                foreach (float x in new[] { -15f, -9.5f, 9.5f, 15f }) g.Soft(V3(x, 4.7f, 0.15f), V3(0.8f, 9.4f, 0.6f), Mul(t, 0.8f), 0.08f);
                Text("ДЕПО №7", V3(0, 11.6f, 0.45f), Vector3.left, 1.4f, "#ffb03a", 1.6f); g.SoftQuad(V3(0, 11.6f, 0.5f), V3(6.5f, 0, 0), V3(0, 2, 0), Hex("#ffb03a", 1), 0.14f); foreach (float x in new[] { -9.5f, -5.6f, 5.6f, 9.5f }) { g.Use(Mat.Prop).Lathe(new[] { V2(0.36f, 7.0f), V2(0.1f, 7.2f), V2(0, 7.26f) }, 8, Iron, V3(x, 0, 0.75f)); g.Bar(V3(x, 7.25f, 0), V3(x, 7.25f, 0.75f), 0.06f, Iron); g.Ball(V3(x, 6.98f, 0.75f), V3(0.18f, 0.13f, 0.18f), Warm, Warm, 7, 4); g.Use(Mat.Glow).Halo(V3(x, 6.9f, 0.8f), 1.6f, Hex("#ffb45a", 1), 0.5f); Light(V2(214.5f, x), "#ffb03a", 8.5f, 1.3f); }
                Door(V2(217, 0), 270);
            }
        }

        static void SquareAndAvenues()
        {
            var r = new Rnd(5); Pigeon(); Keep(V2(0, -15), V2(8, 10));
            for (int k = 0; k < 8; k++) { float a = k * 45 + 22.5f; var p = Dir(a) * 21.5f; StreetLamp(p, a + 180, 1); var q = Dir(a + 45) * 21.5f; Garland(V3(p.x, 5.7f, p.y), V3(q.x, 5.7f, q.y), 0.6f, new[] { "#ffc65a", "#ffe2a0", "#ff9a5a" }); }
            for (int k = 0; k < 8; k++) if (k != 4) Bench(Dir(k * 45) * 10.2f, k * 45);
            foreach (var (x, z) in new[] { (-19f, -14f), (19f, -14f), (-19f, 14f), (19f, 14f), (-14f, 20f), (14f, 20f), (14f, -20f), (-14f, -20f) }) Tree(V2(x, z), 1, 0.95f, r);
            foreach (var (x, z, y) in new[] { (-10f, 21.5f, 0f), (10f, 21.5f, 0f), (-22.4f, -8f, 90f), (22.4f, -8f, 90f), (-22.4f, 8f, 90f), (22.4f, 8f, 90f) }) Planter(V2(x, z), y, 4, x * z > 0 ? "#ff6a9a" : "#ffd05a");
            Kiosk(V2(16.5f, -10.5f), 235, "#8c2338", "#ffc65a", "КАВА"); Kiosk(V2(-17f, 5f), 105, "#2f6a72", "#5ad8ff", "ПРЕСА"); Column(V2(-12, -17), r); Column(V2(12, 16.5f), r); PhoneBox(V2(-20, -3), 90); PostBox(V2(9, -22), 180);
            foreach (float x in new[] { -6f, -3.6f, 3.6f, 6f }) foreach (float z in new[] { -24f, 24f }) { Bollard(V2(x, z)); Bollard(V2(z, x)); }
            foreach (float s in new[] { -1f, 1f }) { Zebra(V2(0, s * 29), V2(0, 1), 4); Zebra(V2(s * 29, 0), V2(1, 0), 4); }
            foreach (float q in new[] { -1f, 1f }) foreach (float s in new[] { -1f, 1f }) { TrafficLight(V2(s * 8.6f, q * 34.2f), q > 0 ? 180 : 0, s > 0 ? 2 : 0); TrafficLight(V2(q * 34.2f, s * 8.6f), q > 0 ? 270 : 90, s > 0 ? 0 : 1); }
            var loop = new List<Vector2>(); for (int c = 0; c < 4; c++) for (int k = 0; k <= 10; k++) { float a = (c * 90 + k * 9) * Mathf.Deg2Rad; var cc = new Vector2(c == 0 || c == 3 ? 23 : -23, c < 2 ? 23 : -23); loop.Add(cc + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6); }
            loop.Add(loop[0]); Rails(loop.ToArray()); Rails(V2(29, 1.9f), V2(205, 1.9f), V2(216.9f, 1.1f)); Rails(V2(29, -1.9f), V2(205, -1.9f), V2(216.9f, -1.1f));
            for (int k = 0; k < 4; k++) { var f = Dir(k * 90); var s = new Vector2(f.y, -f.x); foreach (float t in new[] { -26f, -15f, 15f, 26f }) StreetLamp(f * 33.6f + s * t, k * 90 + 180, 1); }
            foreach (var (x, z, yaw, c, t) in new[] { (-27.2f, 14f, 0f, "#2f7f86", 1), (-27.2f, -12f, 0f, "#e8b02c", 3), (13f, 31.6f, 90f, "#b8322f", 0), (-18f, -31.6f, 90f, "#4a5fae", 2), (31.6f, 16f, 0f, "#e8b02c", 3) }) Car(V2(x, z), yaw, c, t, t == 3 && z < 0);

            // moon avenue: low trees, bulbs across the road
            Street(V2(0, 36), V2(0, 108), 7.5f, 1, 0.62f, 2, new Rnd(11)); for (float z = 46; z < 104; z += 11.5f) Garland(V3(-12, 8.2f, z), V3(12, 8.2f, z + 2), 1.5f, new[] { "#ffc65a", "#ff7ab0", "#ffe2a0", "#7fd8ff" });
            foreach (float s in new[] { -1f, 1f }) { Kiosk(V2(s * 9.8f, s > 0 ? 52 : 86), s > 0 ? 270 : 90, s > 0 ? "#a03a5a" : "#46508f", s > 0 ? "#ff8ab0" : "#ffc65a", s > 0 ? "МОРОЗИВО" : "КВИТКИ"); Planter(V2(s * 8.6f, 113), 0, 3, "#ff9ac0"); }
            // tram avenue
            Street(V2(36, 0), V2(108, 0), 7.5f, 1, 0.5f, 3, new Rnd(12), true, false); Strip(V2(41, 0), V2(108, 0), 0.14f, 0.014f, Paint, 5); for (float x = 46; x < 108; x += 15.5f)
            {   // lamps hung on the tram wires
                At(V2(x, 0), 0, Mat.Prop, 0); Cable(V3(x, 6.7f, -11), V3(x, 6.7f, 11), 0.35f); At(V2(x, 0), 0, Mat.Prop, 0); g.Bar(V3(0, 5.95f, 0), V3(0, 6.4f, 0), 0.04f, Iron); g.Lathe(new[] { V2(0.42f, 5.72f), V2(0.12f, 5.92f), V2(0, 6.0f) }, 8, Iron); g.Ball(V3(0, 5.7f, 0), V3(0.2f, 0.14f, 0.2f), Warm, Warm, 8, 4); g.Use(Mat.Glow).Halo(V3(0, 5.65f, 0), 1.7f, Hex("#ffb45a", 1), 0.5f); g.Cone(V3(0, 5.6f, 0), V3(0, 0.1f, 0), 0.25f, 2.9f, Hex("#ffb45a", 1), 0.06f); Light(V2(x, 0), "#ffb45a", 11, 1.35f);
            } BusStop(V2(90, 5.6f), 180, "ПЛОЩА — ДЕПО"); Tram(V2(89, 1.9f), 90, "#b8322f", true);
            foreach (var (x, z, y) in new[] { (206.5f, -6.6f, 80f), (206.6f, 7.2f, 88f) }) Barrier(V2(x, z), y);
            for (float x = 44; x < 112; x += 17) Cable(V3(x, 7.2f, -12), V3(x, 7.2f, 12), 0.35f); foreach (float z in new[] { -1.9f, 1.9f }) for (float x = 44; x < 214; x += 17) Cable(V3(x, 6.0f, z), V3(Mathf.Min(x + 17, 216), 6.0f, z), 0.08f);
            // station avenue with a green middle
            Car(V2(-81, -6.0f), 91.5f, "#2c7078", 4); // abandoned bus
            Street(V2(-36, 0), V2(-114, 0), 7.5f, 1, 0.55f, 1, new Rnd(13), true, false); foreach (float x in new[] { -58f, -78f }) { foreach (float o in new[] { -4.4f, 4.4f }) Planter(V2(x + o, 0), 0, 4, o < 0 ? "#ff8a4a" : "#ffd05a"); Bench(V2(x, 0.6f), 0); Bench(V2(x, -0.7f), 180); } // no trees: the moon shop shows from the square
            foreach (float s in new[] { -1f, 1f }) { Car(V2(-112.5f, s * 5.2f), 90, "#e8b02c", 3, s > 0); Planter(V2(-114.4f, s * 12), 90, 3.5f, "#ffd05a"); }
        }

        static void Streets()
        {
            Street(V2(0, -36), V2(0, -116), 4, 0, 0.55f, 0, new Rnd(21)); Street(V2(-67, 7), V2(-67, 116), 4, 0, 0.6f, -1, new Rnd(22)); Street(V2(-116, 67), V2(-7.5f, 67), 4, 0, 0.55f, 2, new Rnd(23)); Street(V2(7.5f, 72), V2(64, 72), 3, 0, 0, 0, new Rnd(24));
            Street(V2(34, 33), V2(107, 106), 4, 0, 0.6f, 4, new Rnd(25)); Street(V2(73, 7.5f), V2(73, 67), 3, 0, 0.5f, -1, new Rnd(26)); Street(V2(67, -7.5f), V2(67, -66), 4, 0, 0.5f, -1, new Rnd(27)); Street(V2(4, -69), V2(108, -69), 4, 0, 0.6f, 3, new Rnd(28));
            Street(V2(-69, -7.5f), V2(-69, -108), 4, 0, 0.55f, -1, new Rnd(29)); Street(V2(-108, -57), V2(-65, -57), 4, 0, 0.4f, 1, new Rnd(30));
            Street(V2(-71, 112), V2(108, 112), 4, 0, 0.5f, -1, new Rnd(31), false); Street(V2(112, 108), V2(112, 8), 4, 0, 0.5f, 0, new Rnd(32), false); Street(V2(112, -66), V2(112, -116), 4, 0, 0.5f, -1, new Rnd(33), false); Street(V2(108, -112), V2(-108, -112), 4, 0, 0.5f, 1, new Rnd(34), false); Street(V2(-112, -116), V2(-112, -8), 4, 0, 0.5f, 3, new Rnd(35), false);
            var r = new Rnd(36); // alleys
            foreach (var (a, b, junk) in new[] { (V2(-35, 39), V2(-35, 59), true), (V2(-36, 75), V2(-36, 104), true), (V2(40, 79), V2(40, 104), true), (V2(35, -39), V2(35, -61), true), (V2(52, -77), V2(52, -104), true), (V2(-35, -13), V2(-35, -50), false), (V2(-38, -93), V2(-38, -104), true), (V2(80, 42), V2(104, 42), true) })
            {
                Vector2 d = (b - a).normalized, s = new Vector2(d.y, -d.x); float L = (b - a).magnitude;
                if (junk) for (float t = 4; t < L - 3; t += r.F(6, 9)) { float q = r.P(0.5f) ? 1 : -1; var p = a + d * t + s * q * 1.42f; if (r.P(0.6f)) Dumpster(p, Yaw(-s * q), r.Pick("#2f6a62", "#46508f", "#7a4a35")); else Crates(p, r); }
                for (float t = 3; t < L - 2; t += 7) { var c = a + d * t; Cable(V3(c.x - s.x * 2, 6.5f + r.F(-1, 1), c.y - s.y * 2), V3(c.x + s.x * 2, 6.8f + r.F(-1, 1), c.y + s.y * 2), 0.3f); if (junk && r.P(0.5f)) Garland(V3(c.x - s.x * 2, 5.2f, c.y - s.y * 2), V3(c.x + s.x * 2, 5.4f, c.y + s.y * 2), 0.35f, new[] { "#ff9a4a", "#ffc65a" }, 0.6f); }
            }
            foreach (var p in new[] { V2(-9.8f, 41), V2(41, -9.9f), V2(-41, 9.9f), V2(-9.8f, 78), V2(9.9f, 80), V2(-6, -61) }) Column(p, r); foreach (var (p, y) in new[] { (V2(41.5f, 9.6f), 180f), (V2(-41.5f, -9.6f), 0f), (V2(5.6f, -58), 270f) }) PhoneBox(p, y);
        }

        static void Park()
        {
            var r = new Rnd(41); Color grass = C("#34543f"), sand = C("#625c50"); Poly(RectP(-115.5f, 11.5f, -75, 59.5f), K + 0.012f, grass, 3); var pond = V2(-96, 37);
            Path(3.2f, sand, 4, K + 0.024f, V2(-75, 14), V2(-83, 21), V2(-87, 30), V2(-85, 40), V2(-82, 50), V2(-75, 57)); Path(2.8f, sand, 4, K + 0.034f, V2(-83, 21), V2(-95, 19), V2(-107, 22), V2(-111, 34), V2(-109, 48), V2(-98, 54), V2(-82, 50)); Path(2.6f, sand, 4, K + 0.044f, V2(-116, 13), V2(-107, 22)); Path(2.6f, sand, 4, K + 0.054f, V2(-116, 58), V2(-109, 48));
            Path(2.4f, sand, 4, K + 0.064f, V2(-75, 35), V2(-86, 35)); Path(2.4f, sand, 4, K + 0.074f, V2(-95, 11.5f), V2(-95, 19)); Path(2.4f, sand, 4, K + 0.084f, V2(-96, 60), V2(-98, 54));
            Vector2[] shore = Oval(pond, 10, 7.5f, 30); for (int i = 0; i < shore.Length; i++) shore[i] += (shore[i] - pond) * 0.10f * Mathf.Sin(i * 1.2566f);
            Poly(Inset(shore, -0.5f), K + 0.03f, C("#454c48"), 4); Poly(shore, K + 0.05f, C("#24406a"), 8); StampPoly(Inset(shore, -0.4f), CityMap.Blocked);
            for (int i = 0; i < shore.Length; i++)
            {
                At(shore[i], r.F(0, 360), Mat.Small, K);
                if (i % 5 == 2) for (int k = 0; k < 22; k++) { var b = V3(r.F(-0.9f, 0.9f), 0, r.F(-0.5f, 0.5f)); var t = b + V3(r.F(-0.25f, 0.25f), r.F(0.8f, 1.7f), r.F(-0.25f, 0.25f)); g.Cyl(b, t, 0.035f, 0.008f, 3, C("#5f8a5a"), C("#8fae6a"), false); if (k % 3 == 0) g.Cyl(t - Vector3.up * 0.3f, t, 0.05f, 5, Wood); }
                else g.Ball(Vector3.up * 0.05f, V3(r.F(0.35f, 0.65f), r.F(0.22f, 0.42f), r.F(0.3f, 0.5f)), C("#767e80"), C("#3a434a"), 7, 4, -0.2f); if (i % 5 != 2) { At((shore[i] + shore[(i + 1) % shore.Length]) / 2 + (shore[i] - pond).normalized * r.F(-0.1f, 0.25f), r.F(0, 360), Mat.Small, K); g.Ball(V3(0, 0.02f, 0), V3(r.F(0.35f, 0.6f), r.F(0.12f, 0.3f), r.F(0.25f, 0.4f)), C("#697274"), C("#343d44"), 7, 3, -0.2f); }
            }
            for (int i = 0; i < 6; i++) { var p = pond + new Vector2(r.F(-6, 6), r.F(-4, 4)); At(p, r.F(0, 360), Mat.Small, K + 0.07f); g.Disc(Vector3.zero, Vector3.up, r.F(0.35f, 0.6f), 9, C("#3f7a5a")); if (i % 2 == 0) for (int k = 0; k < 6; k++) { var d = Quaternion.Euler(0, k * 60, 0) * Vector3.forward; g.Ball(d * 0.12f + Vector3.up * 0.1f, V3(0.08f, 0.12f, 0.08f), C("#ff9ac0"), C("#c05a90"), 5, 3); } }
            // band stand: teal roof, warm inside
            var gz = V2(-80.4f, 28.5f); At(gz, 0); g.Lathe(new[] { V2(2.7f, 0), V2(2.7f, 0.35f), V2(2.6f, 0.4f), V2(0, 0.4f) }, 12, Stone);
            for (int k = 0; k < 6; k++)
            {
                var d = Quaternion.Euler(0, k * 60, 0) * Vector3.forward * 2.35f; var e = Quaternion.Euler(0, k * 60 + 60, 0) * Vector3.forward * 2.35f; g.Lathe(new[] { V2(0.16f, 0.4f), V2(0.1f, 0.7f), V2(0.09f, 2.9f), V2(0.16f, 3.05f) }, 8, Cream, d); g.Bar(d + Vector3.up * 3.0f, e + Vector3.up * 3.0f, 0.18f, Cream);
                if (k != 4) { g.Bar(d + Vector3.up * 1.15f, e + Vector3.up * 1.15f, 0.07f, Cream); for (int j = 1; j < 6; j++) { var q = Vector3.Lerp(d, e, j / 6f); g.Cyl(q + Vector3.up * 0.4f, q + Vector3.up * 1.15f, 0.03f, 4, Cream, false); } }
            }
            g.Lathe(new[] { V2(3.0f, 3.05f), V2(3.05f, 3.2f), V2(2.0f, 4.0f), V2(0.9f, 4.4f), V2(0.8f, 5.0f), V2(0.95f, 5.05f), V2(0.05f, 5.9f), V2(0, 6.4f) }, 12, S("#2f8a86")); g.Ball(V3(0, 2.7f, 0), Vector3.one * 0.25f, Warm, Warm, 9, 6); g.Use(Mat.Glow).Halo(V3(0, 2.7f, 0), 2.6f, Hex("#ffc65a", 1), 0.45f); Light(gz, "#ffc65a", 10, 1.8f); map.StampDisc(gz, 2.8f, CityMap.Blocked);
            foreach (var p in new[] { V2(-78, 19.5f), V2(-88.6f, 24), V2(-83, 44), V2(-79.5f, 55), V2(-101, 17.5f), V2(-112.8f, 28), V2(-112.5f, 42), V2(-103, 53.4f), V2(-91, 54.5f), V2(-93, 15), V2(-77, 37.6f), V2(-108, 53) }) StreetLamp(p, 0, 2, "#a8ffd8");
            foreach (var (p, y) in new[] { (V2(-89.3f, 31), 90f), (V2(-87.3f, 43), 100f), (V2(-100, 21.9f), 180f), (V2(-108.4f, 31), 270f), (V2(-104, 48.2f), 35f), (V2(-90, 50.3f), 0f) }) Bench(p, y);
            for (int i = 0; i < 260; i++) { var p = V2(r.F(-114, -76), r.F(13, 58)); if ((p - pond).magnitude > 10.5f && Free(p, V2(3.4f, 3.4f), 0, 0)) Tree(p, r.Pick(0, 0, 0, 1, 3), r.F(1.0f, 1.35f), r, false); }
            for (int i = 0; i < 90; i++) { var p = V2(r.F(-114, -76), r.F(13, 58)); if (Free(p, V2(1.4f, 1.4f), 0, 0.3f)) Bush(p, r.F(0.8f, 1.2f), r.Pick(0, 0, 2), r); }
            for (int i = 0; i < 1000; i++)
            {
                var p = V2(r.F(-115, -75.5f), r.F(12, 59)); if (!Free(p, V2(0.2f, 0.2f), 0, 0)) continue; At(p, r.F(0, 360), Mat.Small, K);
                if (i % 5 == 0) { var c = C(r.Pick("#ffd05a", "#ff9ac0", "#e8e0ff")); for (int k = 0; k < 4; k++) g.Ball(V3(r.F(-0.3f, 0.3f), r.F(0.12f, 0.22f), r.F(-0.3f, 0.3f)), Vector3.one * 0.055f, c, Mul(c, 0.7f), 5, 3); }
                else for (int k = 0; k < 6; k++) { var b = V3(r.F(-0.2f, 0.2f), 0, r.F(-0.2f, 0.2f)); g.Cyl(b, b + V3(r.F(-0.12f, 0.12f), r.F(0.2f, 0.42f), r.F(-0.12f, 0.12f)), 0.03f, 0, 3, C("#2f6a55"), C("#7ab07a"), false); }
            }
            for (float z = 14; z < 58; z += 7.2f) if (Free(V2(-74.4f, z), V2(0.7f, 4), 0, 0)) Fence(V2(-74.2f, z - 1.8f), V2(-74.2f, z + 1.8f), 0);
        }

        static void Play()
        {
            var r = new Rnd(51); Poly(RectP(-115.5f, 91.5f, -75, 115.5f), K + 0.012f, C("#426848"), 3); Poly(RectP(-111, 94, -79, 111), K + 0.024f, C("#2c5c6c"), 7); Poly(RectP(-109, 95.5f, -81, 109.5f), K + 0.036f, C("#7e4238"), 7);
            float y = K + 0.048f; void L(float x0, float z0, float x1, float z1) => Strip(V2(x0, z0), V2(x1, z1), 0.1f, y, C("#e8dccb"), 7);
            L(-109, 95.5f, -81, 95.5f); L(-109, 109.5f, -81, 109.5f); L(-109, 95.5f, -109, 109.5f); L(-81, 95.5f, -81, 109.5f); L(-95, 95.5f, -95, 109.5f);
            foreach (float s in new[] { -1f, 1f }) { float e = -95 + s * 14, i = -95 + s * 8.4f; Poly(RectP(Mathf.Min(e, i), 100.3f, Mathf.Max(e, i), 104.7f), y - 0.006f, C("#d99a3a"), 7); L(i, 100.3f, i, 104.7f); L(e, 100.3f, i, 100.3f); L(e, 104.7f, i, 104.7f); }
            foreach (var c in new[] { V2(-95, 102.5f), V2(-103.4f, 102.5f), V2(-86.6f, 102.5f) }) { var o = Oval(c, 1.8f, 1.8f, 20); for (int k = 0; k < 20; k++) L(o[k].x, o[k].y, o[(k + 1) % 20].x, o[(k + 1) % 20].y); }
            Hoop(V2(-109.8f, 102.5f), 90); Hoop(V2(-80.2f, 102.5f), 270); foreach (var (a, b) in new[] { (V2(-111, 111.5f), V2(-79, 111.5f)), (V2(-111.5f, 94), V2(-111.5f, 99)), (V2(-111.5f, 106), V2(-111.5f, 111)), (V2(-107, 93.5f), V2(-98, 93.5f)), (V2(-92, 93.5f), V2(-83, 93.5f)) }) Fence(a, b, 2);
            foreach (var p in new[] { V2(-110.8f, 93.4f), V2(-79, 93.4f), V2(-110.8f, 111), V2(-79, 111) }) StreetLamp(p, Yaw(V2(-95, 102.5f) - p), 1, "#e4ecc0"); At(V2(-93, 99), 0, Mat.Small, K); g.Ball(V3(0, 0.13f, 0), Vector3.one * 0.13f, C("#e8622a"), C("#a03a1a"), 9, 6);
            // playground on coloured rubber
            Poly(Oval(V2(-95, 82), 17, 7, 30), K + 0.012f, C("#46587a"), 7); Poly(Oval(V2(-101, 82), 7.5f, 5.4f, 24), K + 0.024f, C("#3f8a86"), 7); Poly(Oval(V2(-86, 82.5f), 5, 4, 24), K + 0.024f, C("#c8a070"), 4); Color ye = S("#e0a21f"), pk = S("#d2486a"), te = S("#3fa09a");
            {   // tower with a slide
                At(V2(-102, 83), 90); foreach (float x in new[] { -0.8f, 0.8f }) foreach (float z in new[] { -0.8f, 0.8f }) g.Cyl(V3(x, 0, z), V3(x, 3.1f, z), 0.09f, 7, ye); g.Soft(V3(0, 1.6f, 0), V3(1.8f, 0.12f, 1.8f), Wood, 0.03f); g.Lathe(new[] { V2(1.6f, 3.0f), V2(1.1f, 3.5f), V2(0.05f, 4.3f), V2(0, 4.6f) }, 6, pk); foreach (float x in new[] { -0.85f, 0.85f }) g.Box(V3(x, 2.05f, 0), V3(0.07f, 0.75f, 1.6f), te, 0);
                var sl = new List<Vector3[]>(); foreach (var (z, h) in new[] { (0.8f, 1.7f), (1.4f, 1.62f), (2.4f, 1.0f), (3.4f, 0.4f), (4.1f, 0.25f), (4.5f, 0.25f) }) sl.Add(new[] { V3(-0.42f, h + 0.24f, z), V3(-0.36f, h + 0.24f, z), V3(-0.32f, h + 0.03f, z), V3(0.32f, h + 0.03f, z), V3(0.36f, h + 0.24f, z), V3(0.42f, h + 0.24f, z), V3(0.38f, h - 0.05f, z), V3(-0.38f, h - 0.05f, z) }); g.Loft(sl, pk, false);
                g.Bar(V3(0, 0, 4.3f), V3(0, 0.22f, 4.3f), 0.2f, ye); foreach (float x in new[] { -0.35f, 0.35f }) g.Bar(V3(x, 0, -1.7f), V3(x, 1.65f, -0.85f), 0.07f, ye); for (int k = 1; k < 6; k++) g.Bar(V3(-0.35f, k * 0.28f, -1.7f + k * 0.145f), V3(0.35f, k * 0.28f, -1.7f + k * 0.145f), 0.06f, te); Block(V2(-100.6f, 83), V2(6.4f, 2.0f), 0);
            }
            {   // swings
                At(V2(-90.5f, 87.6f), 0); foreach (float x in new[] { -2.4f, 2.4f }) { g.Bar(V3(x, 0, -0.9f), V3(x, 2.6f, 0), 0.1f, te); g.Bar(V3(x, 0, 0.9f), V3(x, 2.6f, 0), 0.1f, te); } g.Bar(V3(-2.5f, 2.6f, 0), V3(2.5f, 2.6f, 0), 0.11f, te);
                foreach (var (x, k) in new[] { (-1.1f, 0.35f), (1.1f, -0.2f) }) { foreach (float o in new[] { -0.24f, 0.24f }) g.Bar(V3(x + o, 2.6f, 0), V3(x + o, 0.6f, k), 0.03f, Iron); g.Soft(V3(x, 0.58f, k), V3(0.6f, 0.07f, 0.28f), pk, 0.02f); } Block(V2(-90.5f, 87.6f), V2(5.2f, 1.8f), 0);
            }
            {   // climbing dome
                At(V2(-86, 82), 0); for (int k = 0; k < 6; k++) { var p = new List<Vector3>(); for (int j = 0; j <= 6; j++) { float t = j * Mathf.PI / 6; p.Add(Quaternion.Euler(0, k * 30, 0) * V3(Mathf.Cos(t) * 1.7f, Mathf.Sin(t) * 1.7f, 0)); } g.Tube(p, 0.045f, 5, k % 2 == 0 ? ye : pk); }
                foreach (var (h, rr) in new[] { (0.6f, 1.59f), (1.2f, 1.2f) }) { var p = new List<Vector3>(); for (int j = 0; j <= 12; j++) p.Add(Quaternion.Euler(0, j * 30, 0) * V3(rr, h, 0)); g.Tube(p, 0.04f, 5, te); } map.StampDisc(V2(-86, 82), 1.7f, CityMap.Blocked);
            }
            At(V2(-108, 78), 25); g.Bar(V3(0, 0, 0), V3(0, 0.6f, 0), 0.25f, Iron); g.Push(V3(0, 0.65f, 0), new Vector3(9, 0, 0)); g.Soft(Vector3.zero, V3(0.35f, 0.1f, 3.6f), pk, 0.03f); foreach (float s in new[] { -1f, 1f }) g.Bar(V3(-0.25f, 0.32f, s * 1.3f), V3(0.25f, 0.32f, s * 1.3f), 0.05f, Iron); g.Pop(); Block(V2(-108, 78), V2(0.6f, 3.6f), 25);
            foreach (var p in new[] { V2(-95, 74), V2(-105, 74), V2(-83, 74) }) Bench(p, 0); foreach (var p in new[] { V2(-111, 75), V2(-79, 78), V2(-96, 90.4f) }) StreetLamp(p, 180, 2, "#e4ecc0");
            for (int i = 0; i < 60; i++) { var p = V2(r.F(-115, -75), r.P(0.5f) ? r.F(72.5f, 76) : r.F(88, 115)); if (Free(p, V2(2.6f, 2.6f), 0, 0) && Mathf.Abs(p.x + 95) > 17) Tree(p, r.Pick(2, 0, 2), r.F(0.95f, 1.2f), r); }
        }

        static void Market()
        {
            var r = new Rnd(61); string[] cl = { "#b8322f", "#d99a2b", "#2f7f86", "#b04a7a", "#5a7f3a" };
            for (int row = 0; row < 4; row++) for (int c = 0; c < 6; c++) { if ((row == 1 || row == 2) && (c == 2 || c == 3)) continue; Stall(V2(-58.5f + c * 6.1f + (row % 2) * 1.2f, -59.5f - row * 8.2f), row % 2 == 0 ? 180 : 0, cl[(c + row * 2) % 5], r); }
            {   // giant borscht pot
                var m = V2(-43, -72); At(m, 0, Mat.Solid); g.Lathe(new[] { V2(1.9f, 0), V2(1.9f, 0.4f), V2(1.4f, 0.55f), V2(1.2f, 1.5f), V2(0.5f, 1.7f), V2(0.45f, 3.6f), V2(1.0f, 3.9f), V2(1.0f, 4.0f) }, 14, WoodD); g.Lathe(new[] { V2(0.6f, 4.0f), V2(1.7f, 4.35f), V2(2.15f, 5.1f), V2(2.1f, 6.0f), V2(1.8f, 6.35f), V2(2.0f, 6.45f), V2(2.0f, 6.6f), V2(1.75f, 6.6f), V2(1.7f, 6.35f) }, 20, S("#c23a30")); g.Disc(V3(0, 6.4f, 0), Vector3.up, 1.75f, 18, E("#ff6a4a"));
                foreach (float s in new[] { -1f, 1f }) { var h = new List<Vector3>(); for (int k = 0; k <= 6; k++) { float t = k * Mathf.PI / 6; h.Add(V3(s * (2.0f + Mathf.Sin(t) * 0.6f), 5.6f + Mathf.Cos(t) * 0.45f, 0)); } g.Tube(h, 0.12f, 6, Gold); }
                for (int k = 0; k < 12; k++) { var d = Quaternion.Euler(0, k * 30, 0) * Vector3.forward; var c = k % 2 == 0 ? Gold : S("#e8dccb"); g.Ball(d * 2.16f + Vector3.up * 5.3f, V3(0.16f, 0.26f, 0.16f), c, c, 6, 4); } g.Bar(V3(0.6f, 6.3f, 0.3f), V3(1.5f, 8.2f, 0.7f), 0.16f, Wood);
                g.Use(Mat.Glow).Halo(V3(0, 6.9f, 0), 3.4f, Hex("#ff7a4a", 1), 0.5f); g.Cone(V3(0, 10.5f, 0), V3(0, 6.5f, 0), 1.0f, 1.6f, Hex("#ff9a7a", 1), 0.22f); foreach (float s in new[] { -1f, 1f }) { g.Use(Mat.Prop).Soft(V3(0, 3.0f, s * 0.56f), V3(2.1f, 0.74f, 0.12f), C("#1d1a2c"), 0.05f); Text("БОРЩ", V3(0, 3.0f, s * 0.66f), Vector3.left * s, 0.42f, "#ff8a5a", 1.6f); } Light(m, "#ff7a4a", 9, 1.5f); map.StampDisc(m, 1.9f, CityMap.Blocked); for (int k = 0; k < 6; k++) Bench(m + Dir(k * 60) * 4.0f, k * 60);
            }
            var poles = new List<Vector2>(); foreach (float x in new[] { -62.5f, -52, -34.5f, -24 }) foreach (float z in new[] { -55.5f, -72, -88.5f }) { var p = V2(x, z); if (!Free(p, V2(0.3f, 0.3f), 0, 0.05f)) continue; At(p, 0); g.Lathe(new[] { V2(0.2f, 0), V2(0.12f, 0.4f), V2(0.07f, 5.6f), V2(0.14f, 5.7f), V2(0, 5.9f) }, 7, WoodD); Block1(p); poles.Add(p); }
            string[] bul = { "#ffc65a", "#ff7a4a", "#ffe2a0", "#ff5a7a" }; for (int i = 0; i < poles.Count; i++) for (int j = i + 1; j < poles.Count; j++) if ((poles[i] - poles[j]).magnitude < 18.2f) Garland(V3(poles[i].x, 5.5f, poles[i].y), V3(poles[j].x, 5.5f, poles[j].y), 0.9f, bul, 1.0f);
            {   // gate from the west
                At(V2(-64.2f, -72), 270); foreach (float x in new[] { -4.5f, 4.5f }) { g.Soft(V3(x, 2.4f, 0), V3(0.7f, 4.8f, 0.7f), C("#8c2338"), 0.08f); g.Ball(V3(x, 6.1f, 0), Vector3.one * 0.35f, Warm, Warm, 9, 6); } g.Soft(V3(0, 5.0f, 0), V3(9.6f, 1.5f, 0.4f), C("#1d1a2c"), 0.08f);
                foreach (float s in new[] { -1f, 1f }) { g.Use(Mat.Prop); foreach (float yy in new[] { 4.25f, 5.75f }) g.Bar(V3(-4.7f, yy, s * 0.2f), V3(4.7f, yy, s * 0.2f), 0.09f, E("#ff6a4a")); Text("НІЧНИЙ РИНОК", V3(0, 5.0f, s * 0.24f), Vector3.left * s, 0.75f, "#ffc65a", 1.7f); Block(V2(-64.2f, -72 + s * 4.5f), V2(0.8f, 0.8f), 0, true); }
                g.SoftQuad(V3(0, 5, 0.35f), V3(6, 0, 0), V3(0, 2, 0), Hex("#ff8a4a", 1), 0.16f); Light(V2(-66, -72), "#ff9a4a", 9, 1.0f); Light(V2(-61, -72), "#ffc65a", 8, 1.0f);
            }
            for (int i = 0; i < 40; i++) { var p = V2(r.F(-63, -23), r.F(-90.5f, -54)); if (Free(p, V2(3.6f, 3.6f), 0, 0)) { if (i % 3 == 0) Bin(p); else Crates(p, r); } }
        }

        static void Parking()
        {
            var r = new Rnd(71); float x0 = 78.5f, bay = 2.94f, x1 = x0 + bay * 10; // cars stand in twos at most, so a crowd can pass between them
            foreach (var (z, face, taken) in new[] { (-18.5f, 0f, new[] { 0, 3, 4, 8 }), (-32.5f, 180f, new[] { 1, 2, 6, 9 }), (-37.8f, 0f, new[] { 0, 4, 5, 8 }), (-52f, 180f, new[] { 1, 4, 7, 8 }) })
            {
                float q = face == 0 ? 1 : -1; for (int k = 0; k <= 10; k++) Strip(V2(x0 + k * bay, z - 2.5f), V2(x0 + k * bay, z + 2.5f), 0.13f, 0.014f, Paint, 5); Strip(V2(x0, z + q * 2.5f), V2(x1, z + q * 2.5f), 0.13f, 0.014f, Paint, 5);
                for (int k = 0; k < 10; k++) { var c = V2(x0 + (k + 0.5f) * bay, z + q * 2.2f); At(c, 0, Mat.Small, 0); g.Box(V3(0, 0.06f, 0), V3(1.8f, 0.12f, 0.16f), C("#8a8c86")); foreach (float x in new[] { -0.6f, 0.6f }) g.Box(V3(x, 0.062f, 0), V3(0.3f, 0.125f, 0.165f), C("#86733c")); }
                foreach (int k in taken) { int ty = r.Pick(0, 1, 1, 0, 2); Car(V2(x0 + (k + 0.5f) * bay, z - q * (ty == 1 ? 0 : 0.25f)), face + (r.P(0.3f) ? 180 : 0) + r.F(-3, 3), r.Pick(CarCols), ty, r.P(0.12f), 0.02f); }
            }
            foreach (var (z, dir) in new[] { (-25.5f, 1f), (-45f, -1f) }) for (float x = 82; x < 108; x += 11) { Strip(V2(x - dir * 1.3f, z), V2(x + dir * 0.5f, z), 0.22f, 0.014f, Paint, 5); Poly(dir > 0 ? new[] { V2(x + 0.4f, z - 0.55f), V2(x + 1.5f, z), V2(x + 0.4f, z + 0.55f) } : new[] { V2(x - 0.4f, z + 0.55f), V2(x - 1.5f, z), V2(x - 0.4f, z - 0.55f) }, 0.014f, Paint, 5); }
            foreach (float x in new[] { 79f, 93f, 107f }) StreetLamp(V2(x, -35.15f), x < 90 ? 0 : 180, 1); foreach (var p in new[] { V2(80, -9.4f), V2(100, -9.4f), V2(112, -9.4f), V2(82, -63.4f), V2(104, -63.4f) }) { Tree(p, 3, 0.95f, r); Bush(p + V2(2.4f, 0), 0.9f, 3, r); }
            for (float z = -50; z < -20; z += 7.5f) { Tree(V2(72.3f, z), 3, 0.85f, r); Bush(V2(72.3f, z + 3.5f), 0.8f, 0, r); }
            {   // parking tower sign
                var s = V2(86.2f, -13.2f); At(s, 0, Mat.Solid, 0); g.Soft(V3(0, 0.3f, 0), V3(1.6f, 0.6f, 1.6f), Stone, 0.08f); g.Box(V3(0, 4.2f, 0), V3(0.5f, 8, 0.4f), Iron, 0); g.Soft(V3(0, 7.6f, 0), V3(3.4f, 3.6f, 0.5f), S("#24408a"), 0.18f); foreach (float x in new[] { -1.72f, 1.72f }) g.Bar(V3(x, 6.0f, 0), V3(x, 9.2f, 0), 0.1f, E("#5ad8ff")); foreach (float y in new[] { 5.78f, 9.42f }) g.Bar(V3(-1.55f, y, 0), V3(1.55f, y, 0), 0.1f, E("#5ad8ff"));
                foreach (float q in new[] { 1f, -1f }) { Text("P", V3(0, 7.65f, q * 0.3f), Vector3.left * q, 2.4f, "#dff6ff", 1.25f); Text("НІЧ 24/7", V3(0, 5.2f, q * 0.26f), Vector3.left * q, 0.36f, "#5ad8ff", 1.5f); } g.Halo(V3(0, 7.6f, 0), 6, Hex("#5ad8ff", 1), 0.16f); Light(s, "#5ad8ff", 11, 1.2f); Block(s, V2(1.6f, 1.6f), 0, true);
            }
            Gate(V2(96.4f, -13.4f), -1, true); Gate(V2(88.0f, -59.6f), 1, false); Billboard(V2(114.4f, -40), 270);
            {   // trolley shelter and trolleys left all over the place
                var b = V2(111.6f, -20.5f); At(b, 270, Mat.Prop, 0); foreach (float x in new[] { -2.3f, 2.3f }) { foreach (float z in new[] { -0.8f, 0.8f }) g.Bar(V3(x, 0, z), V3(x, 2.1f, z), 0.07f, Iron); g.Bar(V3(x, 0.9f, -0.8f), V3(x, 0.9f, 0.8f), 0.05f, Iron); } g.Bar(V3(-2.3f, 0.9f, -0.8f), V3(2.3f, 0.9f, -0.8f), 0.05f, Iron); g.Push(V3(0, 2.18f, 0), new Vector3(7, 0, 0)); g.Soft(Vector3.zero, V3(5.0f, 0.08f, 2.1f), S("#2c6470"), 0.03f); g.Pop();
                for (int k = 0; k < 5; k++) Trolley(b + V2(0.1f, -1.4f + k * 0.42f), 0, false); Block(b, V2(4.8f, 1.8f), 270); Light(b, "#a4e0ff", 6, 0.8f);
                foreach (var (x, z, y, tip) in new[] { (91.6f, -22.6f, 40f, false), (104.2f, -28.2f, 200f, true), (84.4f, -46.6f, 110f, false), (99.0f, -47.4f, 320f, false), (110.4f, -31.0f, 75f, false), (94.0f, -56.6f, 15f, true) }) if (Free(V2(x, z), V2(1.1f, 1.1f), y, 0.1f)) { Trolley(V2(x, z), y, tip); Block(V2(x, z), V2(0.7f, 1.0f), y); }
                foreach (var p in new[] { V2(98.6f, -14.2f), V2(98.9f, -15.6f), V2(86.2f, -60.4f) }) Cone(p);
            }
            foreach (var (x, z, y) in new[] { (76.6f, -25.5f, 90f), (76.6f, -45f, 90f), (109.6f, -45f, 270f), (109.6f, -26.5f, 270f) }) StreetLamp(V2(x, z), y, 1);
            foreach (float z in new[] { -28f, -40f, -52f }) StreetLamp(V2(116.6f, z), 270, 1); foreach (float z in new[] { -34f, -46f }) Dumpster(V2(118.2f, z), 270, "#2f6a62");
        }

        static void Gate(Vector2 p, float s, bool whole)
        {   // ticket booth and a barrier across half of the way; the arm stands open or lies broken. s = side of the arm
            At(p, 0, Mat.Prop, 0); Color ye = C("#b8862c"), dk = C("#28343f"); g.Soft(V3(0, 0.1f, 0), V3(2.0f, 0.2f, 2.6f), C("#74787e"), 0.05f); g.Soft(V3(0, 0.68f, 0), V3(1.5f, 1.0f, 1.9f), ye, 0.06f); g.Box(V3(0, 1.75f, 0), V3(1.36f, 1.2f, 1.76f), Mul(E("#a4e0ff"), 0.5f), 3);
            foreach (float x in new[] { -0.7f, 0.7f }) { foreach (float z in new[] { -0.9f, 0f, 0.9f }) g.Box(V3(x, 1.75f, z), V3(0.1f, 1.2f, 0.1f), dk, 3); g.Box(V3(x, 1.3f, 0), V3(0.26f, 0.06f, 1.0f), dk, 0); } foreach (float z in new[] { -0.9f, 0.9f }) g.Box(V3(0, 1.75f, z), V3(0.07f, 1.2f, 0.07f), dk, 3);
            g.Soft(V3(0, 2.44f, 0), V3(2.0f, 0.2f, 2.5f), dk, 0.06f); foreach (float q in new[] { 1f, -1f }) { g.Use(Mat.Prop).Soft(V3(0, 2.78f, q * 0.5f), V3(1.5f, 0.46f, 0.1f), C("#14181f"), 0.045f); Text("КАСА", V3(0, 2.78f, q * 0.57f), Vector3.left * q, 0.3f, "#ffc65a", 1.5f); }
            var b = V3(s * 1.5f, 0, 0); g.Use(Mat.Prop).Soft(b + V3(0, 0.55f, 0), V3(0.36f, 1.1f, 0.36f), ye, 0.05f); void Arm(float len) { for (int k = 0; k * 0.5f < len; k++) g.Box(V3(s * (0.25f + k * 0.5f), 0, 0), V3(0.5f, 0.13f, 0.06f), k % 2 == 0 ? C("#b8322c") : Cream, 0); }
            g.Push(b + V3(0, 0.98f, 0.22f), new Vector3(0, 0, s * 68)); Arm(whole ? 4 : 1); g.Pop(); if (!whole) { g.Push(b + V3(s * 1.2f, 0.07f, 1.5f), new Vector3(90, 34, 0)); Arm(2.5f); g.Pop(); }
            g.Ball(b + V3(0, 1.18f, 0), V3(0.1f, 0.09f, 0.1f), E("#ff8a2a"), E("#ff8a2a"), 7, 4); g.Use(Mat.Glow).Halo(b + V3(0, 1.18f, 0), 0.8f, Hex("#ff8a2a", 1), 0.6f); Light(p, "#a4e0ff", 6.5f, 1.1f); Block(p, V2(1.9f, 2.4f), 0); Block(p + V2(s * 1.5f, 0), V2(0.5f, 0.5f), 0);
        }
        static void Trolley(Vector2 p, float yaw, bool tipped)
        {   // supermarket trolley: wire basket on a frame
            At(p, yaw, Mat.Small, 0); if (tipped) g.Push(V3(0.42f, 0.27f, 0), new Vector3(0, 0, 90)); else g.Push(Vector3.zero); Color w = S("#8d97a2"), rd = S("#b0382e"); Vector3 A(float x, float t, float y) => V3(x * Mathf.Lerp(0.2f, 0.27f, y), Mathf.Lerp(0.48f, 0.94f, y), Mathf.Lerp(Mathf.Lerp(-0.34f, -0.44f, y), Mathf.Lerp(0.36f, 0.5f, y), t));
            foreach (float y in new[] { 0f, 0.5f, 1f }) { g.Bar(A(-1, 0, y), A(-1, 1, y), 0.022f, w); g.Bar(A(1, 0, y), A(1, 1, y), 0.022f, w); g.Bar(A(-1, 1, y), A(1, 1, y), 0.022f, w); g.Bar(A(-1, 0, y), A(1, 0, y), 0.022f, w); } g.Panel(A(-1, 0, 0), A(1, 0, 0), A(1, 1, 0), A(-1, 1, 0), V3(0, 0, 0), Mul(w, 0.5f), Mul(w, 0.5f));
            foreach (float x in new[] { -1f, 1f }) { for (int k = 0; k <= 4; k++) g.Bar(A(x, k / 4f, 0), A(x, k / 4f, 1), 0.016f, w); g.Bar(V3(x * 0.2f, 0.48f, -0.32f), V3(x * 0.22f, 0.12f, 0.34f), 0.03f, w); g.Bar(V3(x * 0.22f, 0.14f, -0.38f), V3(x * 0.22f, 0.14f, 0.38f), 0.03f, w); g.Bar(V3(x * 0.27f, 0.94f, -0.44f), V3(x * 0.27f, 1.02f, -0.56f), 0.03f, w); foreach (float z in new[] { -0.36f, 0.36f }) g.Cyl(V3(x * 0.22f - 0.02f, 0.06f, z), V3(x * 0.22f + 0.02f, 0.06f, z), 0.06f, 6, Rubber, true, true); }
            g.Bar(V3(-0.29f, 1.02f, -0.56f), V3(0.29f, 1.02f, -0.56f), 0.05f, rd); g.Pop();
        }
        static void Billboard(Vector2 p, float yaw)
        {   // our own advert above the parked cars
            At(p, yaw, Mat.Solid, 0); foreach (float x in new[] { -2.6f, 2.6f }) { g.Box(V3(x, 0.25f, -0.2f), V3(0.7f, 0.5f, 0.7f), C("#74787e")); g.Box(V3(x, 3.6f, -0.2f), V3(0.28f, 7.0f, 0.28f), Iron); Block(Off(p, yaw, x, -0.2f), V2(0.8f, 0.8f), 0); }
            g.Soft(V3(0, 5.6f, 0), V3(9.0f, 3.9f, 0.3f), Iron, 0.08f); g.Box(V3(0, 5.6f, 0.16f), V3(8.6f, 3.5f, 0.04f), Mul(E("#1c4a62"), 0.62f), 4); g.Cyl(V3(-2.6f, 5.75f, 0.17f), V3(-2.6f, 5.75f, 0.2f), 1.35f, 22, Mul(E("#ffe2a4"), 0.82f)); foreach (var (x, y, q) in new[] { (-2.1f, 6.3f, 0.25f), (-3.1f, 5.9f, 0.32f), (-2.4f, 5.1f, 0.2f) }) g.Cyl(V3(x, y, 0.19f), V3(x, y, 0.206f), q, 12, Mul(E("#d8b478"), 0.82f));
            g.Push(V3(-2.5f, 5.3f, 0.24f), new Vector3(0, 0, -12)); g.Box(Vector3.zero, V3(1.15f, 0.9f, 0.08f), Mul(E("#c8742c"), 0.8f), 0); g.Box(V3(0, 0, 0.02f), V3(0.18f, 0.92f, 0.08f), Mul(E("#8c2430"), 0.8f), 0); g.Box(V3(0, 0.05f, 0.02f), V3(1.17f, 0.16f, 0.08f), Mul(E("#8c2430"), 0.8f), 0); g.Pop();
            Text("НІЧНА", V3(1.75f, 6.4f, 0.24f), Vector3.left, 0.8f, "#ffd06a", 1.15f); Text("ДОСТАВКА", V3(1.75f, 5.35f, 0.24f), Vector3.left, 0.58f, "#ffd06a", 1.15f); Text("ДОВЕЗЕМО ДО СВІТАНКУ", V3(1.75f, 4.5f, 0.24f), Vector3.left, 0.24f, "#a4e0ff", 1.1f); g.Use(Mat.Prop);
            for (int k = -1; k <= 1; k++) { g.Bar(V3(k * 2.8f, 7.5f, 0), V3(k * 2.8f, 7.95f, 1.0f), 0.05f, Iron); g.Box(V3(k * 2.8f, 7.92f, 1.05f), V3(0.5f, 0.12f, 0.22f), Iron, 0); g.Box(V3(k * 2.8f, 7.85f, 1.05f), V3(0.42f, 0.03f, 0.16f), E("#fff0c8"), 0); } Light(Off(p, yaw, 0, 2.5f), "#cfe8ff", 9, 0.9f);
        }

        static void Construction()
        {
            var r = new Rnd(81); Color con = C("#74787e"), yel = S("#e0a21f"); foreach (float o in new[] { -0.95f, 0.95f }) foreach (var tr in new[] { new[] { V2(77, 60 + o), V2(84, 68 + o), V2(92, 72 + o), V2(98, 78 + o), V2(103, 90) }, new[] { V2(107, 65.5f + o), V2(100, 67 + o), V2(90, 66 + o), V2(82, 58 + o), V2(80, 47) } }) Ribbon(new List<Vector2>(tr), 0.5f, K + 0.02f, C("#5e4638"), 4); // tyre tracks
            {   // unfinished house
                var f = V2(95.5f, 57); At(f, 0, Mat.Solid);
                for (int l = 0; l < 4; l++)
                {
                    g.Box(V3(0, 3.5f + l * 3.4f, 0), V3(12.4f, 0.35f, 10.4f), con, 0); foreach (float x in new[] { -5.7f, 0, 5.7f }) foreach (float z in new[] { -4.7f, 0, 4.7f }) if (l < 3 || x < 1) g.Box(V3(x, 1.7f + l * 3.4f, z), V3(0.55f, 3.4f, 0.55f), Mul(con, 0.9f));
                    if (l < 3) foreach (float x in new[] { -2.8f, 2.8f }) if (r.P(0.7f)) g.Box(V3(x, 1.7f + l * 3.4f, -4.7f), V3(5.2f, 3.0f, 0.25f), C("#7a4a50"), 0);
                    g.Box(V3(0, 1.9f + l * 2, 6.0f), V3(12.8f, 0.08f, 1.0f), Wood, 0); for (float x = -6.4f; x <= 6.5f; x += 3.2f) { g.Bar(V3(x, l * 2, 6.45f), V3(x, l * 2 + 2, 6.45f), 0.07f, yel); if (x < 6) g.Bar(V3(x, l * 2, 6.45f), V3(x + 3.2f, l * 2 + 2, 6.45f), 0.04f, yel); }
                }
                for (float x = -5.5f; x < 6; x += 1.4f) g.Bar(V3(x, 13.6f, 4.6f), V3(x + r.F(-0.1f, 0.1f), 15.2f, 4.6f), 0.05f, C("#8a5a48")); g.Push(V3(0, 7, -5.4f)); g.Soft(Vector3.zero, V3(8, 2.6f, 0.2f), C("#24305a"), 0.05f); Text("БУДУЄМО", V3(0, 0, -0.14f), Vector3.right, 0.9f, "#ffb03a", 1.5f); g.Pop();
                Block(f + V2(0, 0.6f), V2(12.8f, 12.0f), 0, true); heights.Stamp(RectP(89.3f, 51.8f, 101.7f, 62.2f), 14); foreach (float x in new[] { -4f, 0, 4 }) { g.Use(Mat.Glow).Halo(V3(x, 2.9f, 0), 1.6f, Hex("#ffb03a", 1), 0.5f); g.Use(Mat.Prop).Ball(V3(x, 2.9f, 0), Vector3.one * 0.13f, Warm, Warm, 7, 5); }
            }
            {   // tower crane
                var c = V2(84.5f, 63); At(c, 38, Mat.Solid); g.Soft(V3(0, 0.4f, 0), V3(3, 0.8f, 3), con, 0.08f); float H = 27;
                for (float y = 0.8f; y < H; y += 1.7f) { foreach (float x in new[] { -0.6f, 0.6f }) foreach (float z in new[] { -0.6f, 0.6f }) g.Bar(V3(x, y, z), V3(x, y + 1.7f, z), 0.13f, yel); for (int k = 0; k < 4; k++) { g.Push(Vector3.zero, new Vector3(0, k * 90, 0)); g.Bar(V3(-0.6f, y, 0.6f), V3(0.6f, y + 1.7f, 0.6f), 0.07f, yel); g.Pop(); } }
                foreach (float z1 in new[] { 24f, -9f }) { float s = Mathf.Sign(z1); for (float z = 0; Mathf.Abs(z) < Mathf.Abs(z1); z += 2 * s) { foreach (float x in new[] { -0.5f, 0.5f }) { g.Bar(V3(x, H, z), V3(x, H, z + 2 * s), 0.12f, yel); g.Bar(V3(x, H, z), V3(0, H + 1.2f, z + s), 0.07f, yel); g.Bar(V3(0, H + 1.2f, z + s), V3(x, H, z + 2 * s), 0.07f, yel); } g.Bar(V3(0, H + 1.2f, z), V3(0, H + 1.2f, z + 2 * s), 0.1f, yel); } }
                g.Box(V3(0, H - 0.6f, -8), V3(1.6f, 2.2f, 2), con, 0); g.Soft(V3(1.1f, H - 0.7f, 1.2f), V3(1.3f, 1.8f, 1.6f), S("#b8322f"), 0.1f); g.Bar(V3(0, H, 0), V3(0, H + 5, 0), 0.4f, yel); g.Bar(V3(0, H + 5, 0), V3(0, H + 1.2f, 18), 0.06f, Iron); g.Bar(V3(0, H + 5, 0), V3(0, H + 0.6f, -8), 0.06f, Iron); g.Bar(V3(0, H, 17), V3(0, 13, 17), 0.05f, Iron); g.Box(V3(0, 12.4f, 17), V3(2.4f, 0.5f, 0.5f), yel, 0);
                foreach (float z in new[] { 24f, -9f, 0f }) { float y = z == 0 ? H + 5.2f : H + 1.4f; g.Use(Mat.Prop).Ball(V3(0, y, z), Vector3.one * 0.2f, E("#ff4a3a"), E("#ff4a3a"), 7, 5); g.Use(Mat.Glow).Halo(V3(0, y, z), 2.2f, Hex("#ff4a3a", 1), 0.55f); } Block(c, V2(3, 3), 38, true);
            }
            var e = V2(93, 74); if (Free(e, V2(3, 5), 30, 0.2f))
            {   // excavator
                At(e, 30); foreach (float x in new[] { -0.95f, 0.95f }) g.Soft(V3(x, 0.45f, 0), V3(0.55f, 0.9f, 3.4f), C("#1d1b29"), 0.3f); g.Soft(V3(0, 1.35f, -0.5f), V3(2.2f, 0.9f, 2.6f), yel, 0.15f); g.Soft(V3(-0.5f, 2.2f, 0.2f), V3(1.1f, 1.4f, 1.4f), S("#24365a"), 0.12f); g.Soft(V3(-0.5f, 2.95f, 0.2f), V3(1.2f, 0.12f, 1.5f), yel, 0.05f);
                g.Bar(V3(0.4f, 1.5f, 0.6f), V3(0.4f, 3.6f, 2.4f), 0.36f, yel, 0.45f); g.Bar(V3(0.4f, 3.6f, 2.4f), V3(0.4f, 1.4f, 4.0f), 0.28f, yel, 0.36f); g.Soft(V3(0.4f, 1.0f, 3.9f), V3(1.0f, 0.8f, 0.8f), C("#4b4463"), 0.15f); Block(e, V2(2.6f, 3.6f), 30); Block(Off(e, 30, 0.4f, 3.3f), V2(1.2f, 2.6f), 30);
            }
            var pp = V2(83, 53); At(pp, 0); foreach (var (x, y) in new[] { (-1.05f, 0.52f), (0f, 0.52f), (1.05f, 0.52f), (-0.52f, 1.42f), (0.52f, 1.42f) }) { g.Cyl(V3(x, y, -1.8f), V3(x, y, 1.8f), 0.52f, 14, con, false); foreach (float z in new[] { -1f, 1f }) { g.Disc(V3(x, y, z * 1.8f), V3(0, 0, z), 0.52f, 14, con); g.Disc(V3(x, y, z * 1.81f), V3(0, 0, z), 0.4f, 12, C("#17151f")); } } Block(pp, V2(3.2f, 3.6f), 0);
            foreach (var (p, s) in new[] { (V2(101, 72), 2.0f), (V2(101.5f, 80), 1.6f) }) { At(p, 0); g.Lathe(new[] { V2(s, 0), V2(s * 0.7f, s * 0.35f), V2(s * 0.25f, s * 0.68f), V2(0, s * 0.72f) }, 12, C("#b08a68")); map.StampDisc(p, s * 0.85f, CityMap.Blocked); }
            foreach (var (a, b) in new[] { (V2(107.4f, 45), V2(107.4f, 62)), (V2(107.4f, 69), V2(107.4f, 97)), (V2(76.7f, 45), V2(76.7f, 57)), (V2(76.7f, 63), V2(76.7f, 69)), (V2(78.2f, 70.6f), V2(86, 78.4f)), (V2(91, 83.4f), V2(103, 95.4f)) }) Fence(a, b, 1);
            foreach (var p in new[] { V2(80, 47.5f), V2(103.5f, 66.5f), V2(97, 82) }) StreetLamp(p, Yaw(V2(92, 66) - p), 1, "#fff0c8"); foreach (var (p, y) in new[] { (V2(80.2f, 59.8f), 80f), (V2(103.6f, 63.6f), 20f), (V2(87, 77), 130f) }) if (Free(p, V2(2.4f, 0.8f), y, 0.1f)) Barrier(p, y);
            for (int i = 0; i < 9; i++) { var p = V2(r.F(80, 104), r.F(46, 80)); if (Free(p, V2(0.5f, 0.5f), 0, 0.3f)) Cone(p); } for (int i = 0; i < 14; i++) { var p = V2(r.F(80, 104), r.F(64, 88)); if (Inside(raises[Site].p, p) && Free(p, V2(3.4f, 3.4f), 0, 0)) Crates(p, r); }
        }
        static int Site => raises.FindIndex(q => q.type == 4);

        static void Cinema()
        {   // marquee over the pavement of the south street
            At(V2(28.5f, -76), 0, Mat.Solid, 0); g.Soft(V3(0, 4.7f, 1.5f), V3(13, 1.3f, 2.6f), C("#8c2338"), 0.12f); g.Box(V3(0, 4.02f, 1.5f), V3(12.4f, 0.06f, 2.3f), E("#ffe0a0"), 0); foreach (float y in new[] { 4.15f, 5.25f }) for (float x = -6.2f; x <= 6.3f; x += 0.52f) g.Ball(V3(x, y, 2.86f), Vector3.one * 0.075f, Warm, Warm, 5, 3);
            g.Box(V3(0, 4.7f, 2.83f), V3(11.6f, 0.78f, 0.05f), C("#1d1a2c"), 0); Text("СЬОГОДНІ: МІСЯЦЬ НАД МІСТОМ", V3(0, 4.7f, 2.9f), Vector3.left, 0.36f, "#ffe2a0", 1.4f);
            g.Use(Mat.Prop).Soft(V3(0, 11.2f, 1.1f), V3(2.4f, 11.4f, 0.6f), C("#1d1a2c"), 0.12f); foreach (float x in new[] { -1.25f, 1.25f }) g.Bar(V3(x, 5.8f, 1.1f), V3(x, 16.7f, 1.1f), 0.14f, E("#ff4f8a")); TextV("КІНО", V3(0, 16.5f, 1.46f), Vector3.left, 1.85f, "#ffd27a", 1.7f);
            g.Halo(V3(0, 11, 1.8f), 9, Hex("#ff4f8a", 1), 0.16f); g.SoftQuad(V3(0, 3, 2.2f), V3(7, 0, 0), V3(0, 2.4f, 0), Hex("#ffd28a", 1), 0.1f); for (float x = -5; x <= 5; x += 2.5f) Light(V2(28.5f + x, -74), "#ffd28a", 7.5f, 1.0f); Light(V2(28.5f, -71), "#ff4f8a", 13, 1.0f);
        }

        // Silhouettes behind the edge. Low under the moon so its disc stays free.
        static void Skyline()
        {   // rings round the old square map; the east and south sides stand further out behind the new districts and straight rows fill the gaps
            const float Out = 98; Rnd r = new Rnd(91), r2 = new Rnd(92); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, col, haze) in new[] { (168f, 26f, 40f, "#2d2348", 0.25f), (225f, 38f, 62f, "#3d2c58", 0.5f), (300f, 55f, 92f, "#54386a", 0.75f) })
            {
                for (float a = 0; a < 360;)
                {
                    var ax = Dir(a); float w = r.F(13, 27), far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg, m = a + da / 2, off = Mathf.Abs(Mathf.DeltaAngle(m, 0)), h = r.F(h0, h1) * (r.P(0.12f) ? 1.35f : 1), cap = far * Mathf.Tan(6.8f * Mathf.Deg2Rad);
                    if (off < 24) h = Mathf.Lerp(Mathf.Min(h, cap * r.F(0.75f, 1.05f)), h, Mathf.InverseLerp(13, 24, off));
                    var d = Dir(m); House(d * (far + r.F(-6, 6)) + (d.x > Mathf.Abs(d.y) ? V2(Out, 0) : -d.y > Mathf.Abs(d.x) ? V2(0, -Out) : default), d, w, h, r); a += da * 0.97f;
                }
                for (float t = R; t < R + Out;) { float w = r2.F(13, 27); foreach (var (c, d) in new[] { (V2(t, R), V2(0, 1)), (V2(t, -R - Out), V2(0, -1)), (V2(R + Out, -t), V2(1, 0)), (V2(-R, -t), V2(-1, 0)) }) House(c + d * r2.F(-6, 6), d, w, r2.F(h0, h1), r2); t += w * 0.97f; }

                void House(Vector2 c, Vector2 d, float w, float h, Rnd r)
                {
                    var s = new Vector2(d.y, -d.x); float D = 14, seed = Mathf.Floor(r.F(1, 200)); Color cc = Mul(C(col), r.F(0.9f, 1.12f)); var nn = V3(-d.x, 0, -d.y);
                    int P(Vector2 p, float y, float u, float v) => g.V(V3(p.x, y, p.y), nn, cc, new Vector4(u, v, seed, haze));
                    void Wall(Vector2 p, Vector2 q, float y1) { float L = (q - p).magnitude; int i = P(p, -2, 0, -2); P(p, y1, 0, y1); P(q, y1, L, y1); P(q, -2, L, -2); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3); }
                    Vector2 p0 = c - s * w * 0.52f, p1 = c + s * w * 0.52f; Wall(p0, p1, h); Wall(p0 + d * D, p0, h); Wall(p1, p1 + d * D, h); int top = r.I(0, 5);
                    if (top == 0) { Wall(c - s * w * 0.3f, c + s * w * 0.3f, h + w * 0.25f); Wall(c - s * 0.4f, c + s * 0.4f, h + w * 0.6f); } else if (top == 1) Wall(c - s * w * 0.4f, c - s * w * 0.1f, h + 4); else if (top == 2) { int i = P(p0, h, 0, -1); P(c, h + w * 0.35f, 0, -1); P(p1, h, 0, -1); g.T(i, i + 1, i + 2); }
                }
            }
        }
    }
}

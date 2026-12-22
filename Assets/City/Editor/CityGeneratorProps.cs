using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Street furniture, vehicles, trees and landmarks. Every prop draws itself and stamps its cells.
    public static partial class CityGenerator
    {
        const float K = CityMap.KerbHeight;
        static readonly Color Iron = C("#262437"), IronL = C("#3b3954"), Wood = C("#7a4a35"), WoodD = C("#4d2f33"), Warm = E("#ffa640"), Cream = C("#d8c3a8"), Gold = S("#e0a83a"), Stone = C("#6d6484"), StoneD = C("#4b4463");

        static Color Hex(string h, float a) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }
        static Color C(string h) => Hex(h, 1); // matte
        static Color S(string h) => Hex(h, 0.5f); // glossy
        static Color E(string h) => Hex(h, 0); // glowing
        static Color Mul(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 V2(float x, float z) => new Vector2(x, z);
        static Vector2 Dir(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        static float Yaw(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        static Vector2 Off(Vector2 p, float yaw, float x, float z) { var f = Dir(yaw); return p + f * z + new Vector2(f.y, -f.x) * x; }
        static float Ground(Vector2 p) => (map.At(p.x, p.y) & CityMap.Raised) != 0 ? K : 0;

        struct Lamp { public Vector2 p, dir; public Color col; public float r, k; }
        static List<Lamp> lights;
        static void Light(Vector2 p, string col, float r, float k, Vector2 dir = default) { ColorUtility.TryParseHtmlString(col, out var c); lights.Add(new Lamp { p = p, col = c.linear, r = r, k = k, dir = dir }); }

        // Is the rotated rectangle free of blocked and reserved cells?
        static bool Free(Vector2 c, Vector2 size, float yaw, float margin)
        {
            Vector2 f = Dir(yaw), r = new Vector2(f.y, -f.x), h = size / 2 + Vector2.one * margin;
            for (float x = -h.x; x <= h.x + 0.01f; x += Mathf.Max(0.05f, Mathf.Min(0.4f, h.x * 2)))
                for (float z = -h.y; z <= h.y + 0.01f; z += Mathf.Min(0.4f, h.y * 2))
                {
                    Vector2 p = c + r * x + f * z; int i = Mathf.FloorToInt((p.x - map.Origin.x) / CityMap.Cell), j = Mathf.FloorToInt((p.y - map.Origin.y) / CityMap.Cell);
                    if (i < 0 || j < 0 || i >= map.W || j >= map.H || (map.Flags[j * map.W + i] & CityMap.Blocked) != 0 || keep[j * map.W + i]) return false;
                }
            return true;
        }
        static void Block(Vector2 c, Vector2 size, float yaw, bool tall = false) => map.Stamp(c, size, yaw, (byte)(CityMap.Blocked | (tall ? CityMap.Tall : 0)));
        static void Block1(Vector2 p) { int i = Mathf.FloorToInt((p.x - map.Origin.x) / CityMap.Cell), j = Mathf.FloorToInt((p.y - map.Origin.y) / CityMap.Cell); map.Flags[j * map.W + i] |= CityMap.Blocked; }
        static bool Keep(Vector2 c, Vector2 size, float yaw = 0)
        {
            Vector2 f = Dir(yaw), r = new Vector2(f.y, -f.x);
            for (float x = -size.x / 2; x <= size.x / 2; x += 0.4f) for (float z = -size.y / 2; z <= size.y / 2; z += 0.4f)
            { Vector2 p = c + r * x + f * z; int i = Mathf.FloorToInt((p.x - map.Origin.x) / CityMap.Cell), j = Mathf.FloorToInt((p.y - map.Origin.y) / CityMap.Cell); if (i >= 0 && j >= 0 && i < map.W && j < map.H) keep[j * map.W + i] = true; }
            return true;
        }
        static Geo At(Vector2 p, float yaw, Mat m = Mat.Prop, float y = -1, float scale = 1) => g.Place(m, new Vector3(p.x, y < 0 ? Ground(p) : y, p.y), yaw, scale);

        // --- light sources
        static bool StreetLamp(Vector2 p, float yaw, int style, string glow = "#ffa844")
        {   // yaw: the arm looks along +z
            if (!Free(p, V2(0.3f, 0.3f), yaw, 0.1f)) return false;
            At(p, yaw); Vector3 head;
            if (style == 0)
            {   // old lantern with a curl
                g.Lathe(new[] { V2(0.26f, 0), V2(0.26f, 0.18f), V2(0.17f, 0.3f), V2(0.13f, 0.75f), V2(0.16f, 0.8f), V2(0.08f, 0.95f), V2(0.06f, 3.7f), V2(0.11f, 3.75f), V2(0.05f, 3.9f) }, 6, Iron);
                g.Tube(new[] { V3(0, 3.7f, 0), V3(0, 4.35f, 0.12f), V3(0, 4.62f, 0.5f), V3(0, 4.55f, 0.85f), V3(0, 4.3f, 0.95f) }, 0.045f, 4, Iron);
                g.Tube(new[] { V3(0, 3.45f, 0), V3(0, 3.6f, 0.3f), V3(0, 3.95f, 0.45f), V3(0, 4.2f, 0.3f) }, 0.025f, 3, Iron);
                head = V3(0, 3.95f, 0.95f);
                g.Lathe(new[] { V2(0.02f, 0.62f), V2(0.05f, 0.5f), V2(0.27f, 0.34f), V2(0.27f, 0.28f) }.Rev(), 6, Iron, head - V3(0, 0.25f, 0));
                g.Lathe(new[] { V2(0.12f, -0.18f), V2(0.22f, 0.26f) }, 6, E(glow), head - V3(0, 0.25f, 0)); g.Cyl(head - V3(0, 0.47f, 0), head - V3(0, 0.40f, 0), 0.06f, 0.13f, 6, Iron, Iron);
            }
            else if (style == 1)
            {   // tall avenue lamp, two arms
                g.Lathe(new[] { V2(0.24f, 0), V2(0.2f, 0.5f), V2(0.11f, 0.6f), V2(0.075f, 5.4f) }, 8, Iron);
                foreach (float s in new[] { 1f, -0.7f })
                {
                    g.Tube(new[] { V3(0, 5.2f, 0), V3(0, 5.75f, 0.35f * s), V3(0, 5.9f, 0.9f * s), V3(0, 5.85f, 1.35f * s) }, 0.045f, 4, Iron);
                    g.Ball(V3(0, 5.82f, 1.45f * s), V3(0.24f, 0.14f, 0.36f), Iron, Iron, 8, 3, 0); g.Ball(V3(0, 5.81f, 1.45f * s), V3(0.19f, 0.08f, 0.3f), E(glow), E(glow), 8, 3);
                }
                head = V3(0, 5.75f, 1.45f);
            }
            else
            {   // park globe
                g.Lathe(new[] { V2(0.2f, 0), V2(0.2f, 0.12f), V2(0.08f, 0.35f), V2(0.055f, 2.9f), V2(0.14f, 3.0f), V2(0.16f, 3.06f) }, 8, Iron);
                g.Ball(V3(0, 3.3f, 0), Vector3.one * 0.25f, E(glow), E(glow), 10, 7); g.Lathe(new[] { V2(0.12f, 3.5f), V2(0.02f, 3.68f) }, 8, Iron); head = V3(0, 3.3f, 0);
            }
            g.Use(Mat.Glow); g.Halo(head, style == 1 ? 1.9f : 1.5f, Hex(glow, 1), 0.55f);
            if (style < 2) g.Cone(head - V3(0, 0.2f, 0), V3(head.x, 0.1f, head.z), 0.25f, style == 1 ? 2.7f : 2.1f, Hex(glow, 1), 0.085f);
            var w = g.ToWorld(head); Light(V2(w.x, w.z), glow, style == 1 ? 11.5f : 9f, style == 1 ? 1.9f : 1.7f);
            Block1(p); return true;
        }

        static void TrafficLight(Vector2 p, float yaw, int on)
        {
            if (!Free(p, V2(0.3f, 0.3f), yaw, 0.05f)) return;
            At(p, yaw); g.Lathe(new[] { V2(0.16f, 0), V2(0.16f, 0.3f), V2(0.07f, 0.4f), V2(0.06f, 3.3f) }, 8, Iron); g.Soft(V3(0, 2.85f, 0.18f), V3(0.36f, 1.0f, 0.26f), S("#1d1b29"), 0.06f);
            string[] col = { "#ff4a35", "#ffb52e", "#4dff9a" };
            for (int i = 0; i < 3; i++) { float y = 3.17f - i * 0.31f; g.Cyl(V3(0, y, 0.30f), V3(0, y, 0.33f), 0.11f, 10, i == on ? E(col[i]) : Mul(C(col[i]), 0.25f)); g.Box(V3(0, y + 0.13f, 0.37f), V3(0.28f, 0.03f, 0.16f), Iron, 0); }
            g.Use(Mat.Glow).Halo(V3(0, 3.17f - on * 0.31f, 0.35f), 0.75f, Hex(col[on], 1), 0.6f); var w = Off(p, yaw, 0, 0.8f); Light(w, col[on], 4, 0.5f); Block1(p);
        }

        static void Garland(Vector3 a, Vector3 b, float sag, string[] cols, float step = 0.9f)
        {
            Vector3 mid = (a + b) / 2; g.World(Mat.Small, mid); int n = Mathf.Max(4, Mathf.RoundToInt((b - a).magnitude / step)); Vector3 prev = a; var pts = new List<Vector3>();
            for (int i = 1; i <= n; i++) { float t = i / (float)n; var p = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); g.Cyl(prev, p, 0.018f, 3, Iron, false); prev = p; if (i < n) pts.Add(p); }
            for (int i = 0; i < pts.Count; i++) { var c = cols[i % cols.Length]; g.Use(Mat.Small).Ball(pts[i] - V3(0, 0.11f, 0), V3(0.07f, 0.1f, 0.07f), E(c), E(c), 5, 3); g.Use(Mat.Glow).Halo(pts[i] - V3(0, 0.1f, 0), 0.5f, Hex(c, 1), 0.4f); if (i % 4 == 2) Light(V2(pts[i].x, pts[i].z), c, 6, 0.28f); }
        }
        static void Cable(Vector3 a, Vector3 b, float sag) { g.World(Mat.Small, (a + b) / 2); Vector3 prev = a; for (int i = 1; i <= 6; i++) { float t = i / 6f; var p = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); g.Cyl(prev, p, 0.02f, 3, C("#1b1a28"), false); prev = p; } }

        // --- vehicles
        static readonly string[] CarCols = { "#b8322f", "#d99a2b", "#2f7f86", "#4a5fae", "#8c2f5c", "#d8cbb8", "#5e8a4a", "#2c2a44", "#c65f33", "#6d4aa0" };
        static void Wheel(float x, float z, float r = 0.34f)
        {
            float s = Mathf.Sign(x); g.Cyl(V3(x - s * 0.12f, r, z), V3(x + s * 0.06f, r, z), r, 9, C("#17151f")); g.Cyl(V3(x, r, z), V3(x + s * 0.085f, r, z), r * 0.62f, r * 0.5f, 6, S("#5f5a78"), S("#8a84a0"));
        }
        static bool Car(Vector2 p, float yaw, string col, int type, bool hazard = false, float margin = 0.15f)
        {   // 0 sedan 1 hatch 2 van 3 taxi
            var size = type == 2 ? V2(2.0f, 4.8f) : V2(1.9f, type == 1 ? 3.7f : 4.4f); if (!Free(p, size, yaw, margin)) return false;
            At(p, yaw); Color body = S(col), glass = S("#1a2440"), dark = C("#15141f"); float L = size.y / 2, W = size.x / 2 - 0.05f;
            if (type == 2)
            {
                var r = new List<Vector3[]>(); foreach (var (z, h, w) in new[] { (-L, 1.75f, 0.92f), (-L + 0.12f, 1.95f, 1f), (0.4f, 2.0f, 1f), (0.95f, 1.92f, 0.99f), (1.55f, 1.2f, 0.98f), (L - 0.15f, 1.02f, 0.94f), (L, 0.85f, 0.88f) }) r.Add(Geo.RRect(W * w, 0.34f, h, 0.28f, 0.12f, z, 2));
                g.Loft(r, body, true, q => q.y < 0.45f ? Mul(body, 0.6f) : body);
                foreach (float s in new[] { -1f, 1f }) g.Panel(V3(s * (W + 0.012f), 1.15f, 0.45f), V3(s * (W + 0.012f), 1.15f, 1.3f), V3(s * (W - 0.05f), 1.7f, 0.98f), V3(s * (W - 0.05f), 1.7f, 0.45f), Vector3.zero, glass, glass);
                g.Panel(V3(-W * 0.86f, 1.24f, 1.56f), V3(W * 0.86f, 1.24f, 1.56f), V3(W * 0.8f, 1.83f, 1.06f), V3(-W * 0.8f, 1.83f, 1.06f), V3(0, 1, 0), glass, S("#35507a"));
                g.Box(V3(0, 1.05f, -0.6f), V3(W * 2 + 0.03f, 0.18f, 2.6f), C("#f0c14b"), 0);
            }
            else
            {
                float hood = 0.86f, tail = type == 1 ? 0.95f : 0.9f; var r = new List<Vector3[]>();
                foreach (var (z, h, w, b) in new[] { (-L, 0.68f, 0.84f, 0.40f), (-L + 0.10f, tail - 0.04f, 0.93f, 0.32f), (-L + 0.5f, tail, 0.99f, 0.27f), (-0.2f, 0.95f, 1f, 0.25f), (L - 1.3f, 0.93f, 1f, 0.25f), (L - 0.5f, hood, 0.98f, 0.27f), (L - 0.12f, hood - 0.1f, 0.92f, 0.32f), (L, 0.60f, 0.83f, 0.40f) }) r.Add(Geo.RRect(W * w, b, h, 0.2f, 0.14f, z, 2));
                g.Loft(r, body, true, q => q.y < 0.36f ? Mul(body, 0.5f) : q.y > 0.8f ? Mul(body, 1.12f) : body);
                float zb = type == 1 ? -L + 0.12f : -L + 0.55f, zf = L - 1.15f, rb = type == 1 ? zb + 0.35f : zb + 0.6f, rf = zf - 0.75f;
                Vector3[] Ring(float y, float w, float a, float b, float c) { var l = new List<Vector3>(); for (int k = 0; k < 12; k++) { float t = (k + 0.5f) * Mathf.PI / 6, cs = Mathf.Cos(t), sn = Mathf.Sin(t); l.Add(V3(Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), c) * w, y, (a + b) / 2 + Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), c) * (b - a) / 2)); } return l.ToArray(); }
                g.Loft(new[] { Ring(0.88f, W * 0.95f, zb, zf, 0.35f), Ring(1.36f, W * 0.78f, rb, rf, 0.4f) }, glass, false, q => q.y > 1.2f ? S("#34486f") : glass);
                g.Loft(new[] { Ring(1.33f, W * 0.80f, rb - 0.03f, rf + 0.03f, 0.4f), Ring(1.40f, W * 0.78f, rb, rf, 0.42f), Ring(1.46f, W * 0.62f, rb + 0.15f, rf - 0.15f, 0.5f) }, Mul(body, 1.1f));
                foreach (float s in new[] { -1f, 1f }) foreach (float e in new[] { -1f, 0f, 1f }) { float k0 = e == 0 ? 0.95f : 0.85f, k1 = e == 0 ? 0.78f : 0.685f; g.Bar(V3(s * W * k0, 0.9f, (zb + zf) / 2 + e * (zf - zb) * 0.445f), V3(s * W * k1, 1.36f, (rb + rf) / 2 + e * (rf - rb) * 0.44f), 0.075f, body); }
                foreach (float s in new[] { -1f, 1f }) { g.Ball(V3(s * (W + 0.07f), 0.98f, zf - 0.15f), V3(0.1f, 0.08f, 0.07f), body, body, 5, 3); g.Box(V3(s * (W + 0.002f), 0.72f, 0.05f), V3(0.02f, 0.03f, 0.22f), S("#c9c2d6"), 0); }
            }
            float ax = L - 0.82f; foreach (float s in new[] { -1f, 1f }) foreach (float z in new[] { -ax, ax }) { float x = s * (W - 0.05f); g.Disc(V3(x + s * 0.062f, 0.36f, z), Vector3.right * s, 0.43f, 9, dark); Wheel(x + s * 0.03f, z); }
            foreach (float s in new[] { -1f, 1f })
            {
                g.Ball(V3(s * W * 0.66f, 0.68f, L - 0.03f), V3(0.17f, 0.11f, 0.08f), hazard ? E("#ffe6b0") : S("#d8d2c8"), hazard ? E("#ffe6b0") : S("#9a94a8"), 7, 3);
                g.Soft(V3(s * W * 0.68f, 0.72f, -L + 0.0f), V3(0.3f, 0.13f, 0.08f), hazard ? E("#ff3a2a") : S("#8f1f26"), 0.03f);
                if (hazard) { g.Soft(V3(s * W * 0.9f, 0.62f, L - 0.16f), V3(0.14f, 0.09f, 0.14f), E("#ff9a26"), 0.02f); g.Soft(V3(s * W * 0.93f, 0.62f, -L + 0.12f), V3(0.12f, 0.09f, 0.14f), E("#ff9a26"), 0.02f); }
            }
            g.Soft(V3(0, 0.42f, L - 0.02f), V3(W * 1.7f, 0.16f, 0.14f), C("#2a2838"), 0.03f); g.Soft(V3(0, 0.42f, -L + 0.02f), V3(W * 1.7f, 0.16f, 0.14f), C("#2a2838"), 0.03f); g.Box(V3(0, 0.56f, -L - 0.03f), V3(0.42f, 0.12f, 0.03f), Cream, 0);
            if (type == 3) { g.Soft(V3(0, 1.55f, -0.25f), V3(0.62f, 0.2f, 0.22f), E("#ffcf5a"), 0.05f); for (int k = 0; k < 8; k++) foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (W + 0.008f), 0.8f - (k % 2) * 0.09f, -1.1f + k * 0.28f), V3(0.02f, 0.09f, 0.28f), C("#1b1a24"), 0); }
            if (hazard) { g.Use(Mat.Glow); foreach (float s in new[] { -1f, 1f }) { g.Halo(V3(s * W * 0.9f, 0.62f, L), 0.7f, Hex("#ff9a26", 1), 0.6f); g.Halo(V3(s * W * 0.9f, 0.65f, -L), 0.8f, Hex("#ff5a26", 1), 0.6f); } Light(Off(p, yaw, 0, L + 1.2f), "#ffb45a", 4.5f, 0.7f); Light(Off(p, yaw, 0, -L - 0.9f), "#ff4a2a", 4, 0.6f); }
            Block(p, size - V2(0.1f, 0.1f), yaw); return true;
        }

        static void Tram(Vector2 p, float yaw, string col, bool lit, float len = 13)
        {
            At(p, yaw); float L = len / 2; Color body = S(col), cream = S("#d9c39a"), glass = lit ? E("#ffb95c") : S("#1c2744");
            var lo = new List<Vector3[]>(); var up = new List<Vector3[]>(); var rf = new List<Vector3[]>();
            foreach (var (z, w) in new[] { (-L, 0.72f), (-L + 0.35f, 0.93f), (-L + 1.1f, 1f), (L - 1.1f, 1f), (L - 0.35f, 0.93f), (L, 0.72f) })
            { lo.Add(Geo.RRect(1.22f * w, 0.35f, 1.55f, 0.03f, 0.18f, z)); up.Add(Geo.RRect(1.17f * w, 1.5f, 2.75f, 0.05f, 0.02f, z * 0.985f)); rf.Add(Geo.RRect(1.24f * w, 2.68f, 3.12f, 0.3f, 0.05f, z)); }
            g.Loft(lo, body); g.Loft(up, Mul(glass, lit ? 0.55f : 1), true); g.Loft(rf, cream);
            for (float z = -L + 0.7f; z <= L - 0.6f; z += 1.3f) g.Box(V3(0, 2.12f, z), V3(2.40f, 1.2f, 0.16f), body, 0);
            foreach (float e in new[] { -1f, 1f }) { g.Box(V3(0, 2.12f, e * L * 0.99f), V3(0.09f, 1.2f, 0.06f), body, 0); foreach (float s in new[] { -1f, 1f }) g.Bar(V3(s * 0.84f, 1.5f, e * L * 0.985f), V3(s * 0.84f, 2.75f, e * L * 0.985f), 0.1f, body); g.Box(V3(0, 1.55f, e * (L + 0.01f)), V3(1.76f, 0.1f, 0.06f), cream, 0); if (lit) { g.Ball(V3(-0.42f, 2.05f, e * (L + 0.0f)), V3(0.13f, 0.16f, 0.03f), C("#2a2038"), C("#2a2038"), 8, 5); g.Soft(V3(-0.42f, 1.75f, e * (L + 0.0f)), V3(0.42f, 0.36f, 0.05f), C("#2a2038"), 0.02f); } } // window frame and the driver
            g.Box(V3(0, 1.62f, 0), V3(2.46f, 0.1f, len - 1.6f), cream, 0); g.Box(V3(0, 0.3f, 0), V3(1.9f, 0.4f, len - 2), C("#15141f"), 0);
            foreach (float e in new[] { -1f, 1f }) { g.Ball(V3(0, 1.05f, e * (L + 0.02f)), V3(0.2f, 0.2f, 0.1f), E("#ffe6b0"), E("#ffe6b0"), 10, 6); g.Soft(V3(0, 2.9f, e * (L - 0.05f)), V3(0.9f, 0.3f, 0.2f), C("#15141f"), 0.04f); foreach (float s in new[] { -1f, 1f }) g.Soft(V3(s * 0.62f, 0.75f, e * (L - 0.06f)), V3(0.16f, 0.12f, 0.12f), E("#ff3a2a"), 0.03f); Text("7", V3(0, 2.9f, e * (L + 0.07f)), e > 0 ? Vector3.left : Vector3.right, 0.26f, "#ffc65a", 1.3f); g.Use(Mat.Prop); }
            foreach (float z in new[] { -L + 2.2f, L - 2.2f }) foreach (float s in new[] { -0.75f, 0.75f }) foreach (float o in new[] { -0.6f, 0.6f }) g.Cyl(V3(s - 0.08f, 0.32f, z + o), V3(s + 0.08f, 0.32f, z + o), 0.32f, 10, Iron, true, true);
            g.Tube(new[] { V3(0, 3.1f, -0.8f), V3(0, 3.7f, 0.3f), V3(0, 4.6f, -0.5f) }, 0.04f, 4, Iron); g.Bar(V3(-0.8f, 4.62f, -0.5f), V3(0.8f, 4.62f, -0.5f), 0.06f, Iron);
            if (lit) { g.Use(Mat.Glow); foreach (float s in new[] { -1f, 1f }) { g.SoftQuad(V3(s * 1.7f, 2.0f, 0), V3(0, 0, L), V3(0, 1.1f, 0), Hex("#ffb95c", 1), 0.10f); for (float z = -L + 1.5f; z < L; z += 3) Light(Off(p, yaw, s * 2.2f, z), "#ffb95c", 5.5f, 0.55f); } }
            Block(p, V2(2.5f, len), yaw, true);
        }

        // --- street furniture
        static bool Bench(Vector2 p, float yaw)
        {
            if (!Free(p, V2(1.9f, 0.7f), yaw, 0.1f)) return false; At(p, yaw, Mat.Small);
            for (int i = 0; i < 4; i++) g.Soft(V3(0, 0.45f, -0.18f + i * 0.13f), V3(1.8f, 0.05f, 0.11f), Wood, 0.02f); for (int i = 0; i < 3; i++) g.Soft(V3(0, 0.6f + i * 0.14f, -0.28f - i * 0.03f), V3(1.8f, 0.11f, 0.05f), Wood, 0.02f);
            foreach (float s in new[] { -0.75f, 0.75f }) { g.Bar(V3(s, 0, 0.2f), V3(s, 0.43f, 0.18f), 0.06f, Iron); g.Bar(V3(s, 0, -0.32f), V3(s, 0.95f, -0.36f), 0.06f, Iron); g.Bar(V3(s, 0.66f, -0.3f), V3(s, 0.66f, 0.22f), 0.05f, Iron); g.Bar(V3(s, 0.43f, 0.2f), V3(s, 0.66f, 0.2f), 0.05f, Iron); }
            Block(p, V2(1.8f, 0.6f), yaw); return true;
        }
        static void Bin(Vector2 p, string col = "#2f6a62")
        {
            if (!Free(p, V2(0.4f, 0.4f), 0, 0.05f)) return; At(p, 0, Mat.Small); g.Lathe(new[] { V2(0.24f, 0), V2(0.28f, 0.75f), V2(0.32f, 0.78f), V2(0.32f, 0.86f), V2(0.2f, 0.98f), V2(0, 1.0f) }, 9, C(col)); g.Cyl(V3(0, 0.5f, 0), V3(0, 0.56f, 0), 0.29f, 9, Gold); Block1(p);
        }
        static void Hydrant(Vector2 p)
        {
            if (!Free(p, V2(0.4f, 0.4f), 0, 0.05f)) return; At(p, 20, Mat.Small); var r = S("#c23a30"); g.Lathe(new[] { V2(0.2f, 0), V2(0.2f, 0.08f), V2(0.14f, 0.1f), V2(0.14f, 0.55f), V2(0.19f, 0.57f), V2(0.17f, 0.7f), V2(0.05f, 0.8f), V2(0.05f, 0.86f), V2(0, 0.87f) }, 9, r);
            g.Cyl(V3(-0.25f, 0.42f, 0), V3(0.25f, 0.42f, 0), 0.075f, 8, r, true, true); g.Cyl(V3(0, 0.42f, 0), V3(0, 0.42f, 0.24f), 0.09f, 8, Gold); Block1(p);
        }
        static void PostBox(Vector2 p, float yaw)
        {
            if (!Free(p, V2(0.5f, 0.5f), yaw, 0.05f)) return; At(p, yaw, Mat.Small); var y = S("#e0a21f"); g.Soft(V3(0, 0.78f, 0), V3(0.56f, 0.9f, 0.46f), y, 0.04f); g.Loft(new[] { Geo.RRect(0.30f, 1.16f, 1.42f, 0.25f, 0.02f, -0.26f), Geo.RRect(0.30f, 1.16f, 1.42f, 0.25f, 0.02f, 0.28f) }, S("#8c2338")); g.Box(V3(0, 0.17f, 0), V3(0.44f, 0.34f, 0.36f), Iron, 0); g.Box(V3(0, 1.0f, 0.25f), V3(0.4f, 0.07f, 0.03f), C("#1b1a24"), 0); g.Box(V3(0, 0.72f, 0.255f), V3(0.36f, 0.24f, 0.02f), Cream, 0);
            g.Bar(V3(-0.17f, 0.83f, 0.27f), V3(0, 0.72f, 0.27f), 0.02f, C("#8c2338")); g.Bar(V3(0.17f, 0.83f, 0.27f), V3(0, 0.72f, 0.27f), 0.02f, C("#8c2338")); Block1(p);
        }
        static void Bollard(Vector2 p) { if (!Free(p, V2(0.2f, 0.2f), 0, 0)) return; At(p, 0, Mat.Small); g.Lathe(new[] { V2(0.13f, 0), V2(0.1f, 0.12f), V2(0.085f, 0.7f), V2(0.12f, 0.74f), V2(0.11f, 0.84f), V2(0, 0.92f) }, 6, Iron); g.Cyl(V3(0, 0.58f, 0), V3(0, 0.66f, 0), 0.105f, 6, Gold, false); Block1(p); }
        static void Cone(Vector2 p) { At(p, 13, Mat.Small); var o = C("#e8622a"); g.Box(V3(0, 0.03f, 0), V3(0.4f, 0.06f, 0.4f), o); g.Cyl(V3(0, 0.05f, 0), V3(0, 0.3f, 0), 0.16f, 0.1f, 9, o, o, false); g.Cyl(V3(0, 0.3f, 0), V3(0, 0.45f, 0), 0.1f, 0.07f, 9, Cream, Cream, false); g.Cyl(V3(0, 0.45f, 0), V3(0, 0.62f, 0), 0.07f, 0.03f, 9, o, o); }
        static void Planter(Vector2 p, float yaw, float len, string flower)
        {
            if (!Free(p, V2(len, 0.8f), yaw, 0.1f)) return; At(p, yaw, Mat.Small); g.Soft(V3(0, 0.28f, 0), V3(len, 0.56f, 0.75f), Stone, 0.06f); var r = new Rnd((int)(p.x * 31 + p.y * 7));
            for (float x = -len / 2 + 0.35f; x < len / 2 - 0.2f; x += 0.5f) g.Leaves(V3(x, 0.68f, r.F(-0.08f, 0.08f)), r.F(0.3f, 0.42f), C("#4f8a5e"), C("#1f3f46"), r, 10);
            for (int i = 0; i < len * 6; i++) { var c = C(flower); var q = V3(r.F(-len / 2 + 0.2f, len / 2 - 0.2f), r.F(0.88f, 1.06f), r.F(-0.28f, 0.28f)); g.Ball(q, Vector3.one * r.F(0.05f, 0.09f), Mul(c, 1.15f), Mul(c, 0.7f), 5, 3); }
            Block(p, V2(len, 0.7f), yaw);
        }
        static void Kiosk(Vector2 p, float yaw, string col, string glow, string word)
        {
            if (!Free(p, V2(3.0f, 2.4f), yaw, 0.1f)) return; At(p, yaw); Color c = C(col), d = Mul(c, 0.6f);
            g.Soft(V3(0, 0.55f, 0), V3(2.8f, 1.1f, 2.2f), c, 0.06f); g.Box(V3(0, 1.75f, -0.1f), V3(2.6f, 1.35f, 1.8f), Mul(E(glow), 0.62f), 0); foreach (float x in new[] { -1.32f, -0.45f, 0.45f, 1.32f }) g.Box(V3(x, 1.75f, 0.85f), V3(0.09f, 1.4f, 0.09f), d, 0);
            foreach (float x in new[] { -1.3f, 1.3f }) foreach (float z in new[] { -0.98f, 0f, 0.85f }) g.Box(V3(x, 1.75f, z), V3(0.1f, 1.4f, 0.1f), d, 0);
            var r = new Rnd((int)(p.x * 13 + p.y)); for (int i = 0; i < 14; i++) g.Box(V3(-1.15f + i * 0.17f, 1.12f + r.F(0.12f, 0.3f), 0.80f), V3(0.13f, r.F(0.25f, 0.6f), 0.08f), Mul(C(r.Pick(CarCols)), 0.8f), 0);
            g.Soft(V3(0, 2.52f, 0.05f), V3(3.2f, 0.18f, 2.7f), d, 0.05f); g.Lathe(new[] { V2(1.5f, 2.6f), V2(1.1f, 2.95f), V2(0.4f, 3.15f), V2(0.08f, 3.2f), V2(0.05f, 3.6f), V2(0, 3.65f) }, 8, c); Awning(V3(-1.45f, 2.42f, 1.35f), V3(1.45f, 2.42f, 1.35f), Vector3.forward, 0.7f, 0.35f, col, "#e8d6b8");
            g.Use(Mat.Prop).Soft(V3(0, 2.78f, 1.32f), V3(2.4f, 0.46f, 0.1f), C("#1b1a24"), 0.04f); Text(word, V3(0, 2.78f, 1.40f), Vector3.left, 0.34f, glow, 1.5f);
            g.Use(Mat.Glow).SoftQuad(V3(0, 1.8f, 1.0f), V3(1.8f, 0, 0), V3(0, 1.1f, 0), Hex(glow, 1), 0.10f); Light(Off(p, yaw, 0, 1.8f), glow, 6.5f, 1.3f); Block(p, V2(2.8f, 2.2f), yaw);
        }
        // striped cloth along a wall edge. a->b top line, out = direction away from the wall
        static void Awning(Vector3 a, Vector3 b, Vector3 dir, float reach, float drop, string c1, string c2)
        {
            float L = (b - a).magnitude; int n = Mathf.Max(3, Mathf.RoundToInt(L / 0.42f)); Vector3 s = (b - a) / n, o = dir * reach - Vector3.up * drop, nn = Vector3.Cross(s, o); if (nn.y < 0) nn = -nn;
            for (int i = 0; i < n; i++)
            {
                Color c = C(i % 2 == 0 ? c1 : c2); Vector3 p = a + s * i, q = p + s, v = Vector3.down * 0.24f; g.Quad(p, q, q + o, p + o, nn, Mul(c, 1.05f), c); g.Quad(p - Vector3.up * 0.02f, q - Vector3.up * 0.02f, q + o - Vector3.up * 0.02f, p + o - Vector3.up * 0.02f, -nn, Mul(c, 0.45f));
                Vector3 m = (p + q) / 2 + o + v * 1.25f; g.Quad(p + o, q + o, q + o + v * 0.7f, p + o + v * 0.7f, dir, c, Mul(c, 0.85f)); g.Quad(p + o + v * 0.7f, q + o + v * 0.7f, m, m, dir, Mul(c, 0.85f));
            }
            g.Panel(a, a + o, a + o + Vector3.down * 0.17f, a + Vector3.down * 0.05f, (a + b) / 2, C(c1), C(c1)); g.Panel(b, b + o, b + o + Vector3.down * 0.17f, b + Vector3.down * 0.05f, (a + b) / 2, C(c1), C(c1));
        }
        static void Stall(Vector2 p, float yaw, string c1, Rnd r)
        {
            if (!Free(p, V2(3.2f, 1.9f), yaw, 0.1f)) return; At(p, yaw); foreach (float x in new[] { -1.5f, 1.5f }) foreach (float z in new[] { -0.8f, 0.8f }) g.Bar(V3(x, 0, z), V3(x, z < 0 ? 2.75f : 2.45f, z), 0.07f, WoodD);
            g.Soft(V3(0, 0.78f, 0.1f), V3(3.0f, 0.08f, 1.3f), Wood, 0.02f); g.Box(V3(0, 0.38f, 0.1f), V3(2.9f, 0.76f, 1.15f), C(c1) * new Color(0.7f, 0.7f, 0.7f, 1)); Awning(V3(-1.65f, 2.9f, -0.95f), V3(1.65f, 2.9f, -0.95f), Vector3.forward, 2.3f, 0.5f, c1, "#ead9ba");
            string[][] goods = { new[] { "#e2622a", "#f0a030" }, new[] { "#c2333a", "#e05a4a" }, new[] { "#6fae4a", "#9cc65a" }, new[] { "#8b4aa0", "#b86ac0" }, new[] { "#f0d060", "#e8b040" } };
            for (int c = 0; c < 4; c++)
            {
                float cx = -1.1f + c * 0.73f; var gd = goods[r.I(0, goods.Length)]; g.Push(V3(cx, 0.92f, 0.22f), new Vector3(16, 0, 0)); g.Box(Vector3.zero, V3(0.66f, 0.16f, 0.85f), WoodD); for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) { var q = C(r.Pick(gd)); g.Ball(V3(-0.2f + i * 0.2f + r.F(-0.02f, 0.02f), 0.13f, -0.3f + j * 0.2f), Vector3.one * 0.115f, Mul(q, 1.15f), Mul(q, 0.7f), 6, 3, -0.2f); }
                g.Pop();
            }
            g.Ball(V3(0, 2.2f, 0.1f), Vector3.one * 0.11f, Warm, Warm, 7, 5); g.Bar(V3(0, 2.25f, 0.1f), V3(0, 2.7f, 0.1f), 0.02f, Iron); g.Use(Mat.Glow).Halo(V3(0, 2.2f, 0.1f), 1.1f, Hex("#ffc65a", 1), 0.55f); Light(Off(p, yaw, 0, 0.9f), "#ffa844", 6, 1.25f); Block(p, V2(3.1f, 1.7f), yaw);
        }
        static void Crates(Vector2 p, Rnd r)
        {
            float yaw = r.F(0, 90); if (!Free(p, V2(1.2f, 1.2f), yaw, 0.1f)) return; At(p, yaw, Mat.Small); int n = r.I(2, 5);
            for (int i = 0; i < n; i++) { float s = r.F(0.5f, 0.68f); var c = V3(i % 2 * 0.62f - 0.3f, (i / 2) * 0.6f + s / 2, i == 3 ? 0.1f : r.F(-0.1f, 0.1f)); g.Push(c, new Vector3(0, r.F(-14, 14), 0)); g.Soft(Vector3.zero, Vector3.one * s, r.P(0.5f) ? Wood : C("#a0703f"), 0.02f); foreach (float y in new[] { -0.33f, 0.33f }) g.Box(V3(0, y * s, 0), V3(s + 0.04f, s * 0.13f, s + 0.04f), WoodD, 0); g.Pop(); }
            Block(p, V2(1.1f, 0.8f), yaw);
        }
        static void Dumpster(Vector2 p, float yaw, string col)
        {
            if (!Free(p, V2(2.0f, 1.1f), yaw, 0.05f)) return; At(p, yaw); var c = C(col); var rr = new[] { V3(-0.9f, 0.2f, -0.4f), V3(0.9f, 0.2f, -0.4f), V3(0.9f, 0.2f, 0.35f), V3(-0.9f, 0.2f, 0.35f) }; var r2 = new[] { V3(-1f, 1.2f, -0.5f), V3(1f, 1.2f, -0.5f), V3(1f, 1.05f, 0.55f), V3(-1f, 1.05f, 0.55f) };
            for (int i = 0; i < 4; i++) g.Panel(rr[i], rr[(i + 1) % 4], r2[(i + 1) % 4], r2[i], V3(0, 0.6f, 0), Mul(c, 0.6f), c); g.Push(V3(0, 1.16f, 0.02f), new Vector3(8, 0, 0)); foreach (float x in new[] { -0.5f, 0.5f }) g.Soft(V3(x, 0, 0), V3(0.98f, 0.08f, 1.12f), Mul(c, 1.2f), 0.03f); g.Pop();
            for (int i = 0; i < 4; i++) g.Box(V3(-0.75f + i * 0.5f, 0.7f, 0.49f), V3(0.07f, 0.75f, 0.06f), Mul(c, 0.8f), 0); foreach (float x in new[] { -0.8f, 0.8f }) g.Cyl(V3(x - 0.05f, 0.12f, 0.3f), V3(x + 0.05f, 0.12f, 0.3f), 0.12f, 7, Iron, true, true); g.Ball(V3(1.35f, 0.26f, 0.1f), V3(0.33f, 0.3f, 0.3f), C("#2c2a44"), C("#17151f"), 7, 5); Block(p, V2(2.0f, 1.0f), yaw);
        }
        static void Fence(Vector2 a, Vector2 b, int style, bool block = true, string col = "#262437")
        {   // 0 iron rails, 1 construction panels, 2 mesh, 3 low hoop rail
            Vector2 d = b - a; float L = d.magnitude, yaw = Yaw(d); int n = Mathf.Max(1, Mathf.RoundToInt(L / 2.4f)); float st = L / n; var ir = C(col); float h = style == 0 ? 1.15f : style == 1 ? 2.2f : style == 2 ? 3.6f : 0.55f;
            for (int i = 0; i < n; i++)
            {
                At(a + d / L * st * i, yaw, style == 2 ? Mat.Small : Mat.Prop); g.Bar(V3(0, 0, 0), V3(0, h + 0.1f, 0), 0.08f, ir); if (i == n - 1) g.Bar(V3(0, 0, st), V3(0, h + 0.1f, st), 0.08f, ir);
                if (style == 1) { Color c = i % 2 == 0 ? C("#d08a2a") : C("#3c5f78"); g.Box(V3(0, 1.1f, st / 2), V3(0.05f, 1.95f, st - 0.1f), c, 0); for (int k = 1; k < 6; k++) g.Box(V3(0, 1.1f, st * k / 6), V3(0.09f, 1.95f, 0.05f), Mul(c, 0.8f), 0); if (i % 3 == 1) for (int k = 0; k < 5; k++) g.Bar(V3(0.05f, 0.35f, 0.3f + k * 0.42f), V3(0.05f, 0.75f, 0.55f + k * 0.42f), 0.03f, C("#1b1a24"), 0.2f); }
                else if (style == 2) { foreach (float y in new[] { 0.1f, 1.8f, h }) g.Bar(V3(0, y, 0), V3(0, y, st), 0.05f, ir); for (float t = -h; t < st; t += 0.42f) { float z0 = Mathf.Max(0, t), z1 = Mathf.Min(st, t + h); if (z1 > z0) { g.Bar(V3(0, z0 - t, z0), V3(0, z1 - t, z1), 0.014f, IronL); g.Bar(V3(0, z0 - t, st - z0), V3(0, z1 - t, st - z1), 0.014f, IronL); } } }
                else { g.Bar(V3(0, h, 0), V3(0, h, st), 0.05f, ir); g.Bar(V3(0, 0.14f, 0), V3(0, 0.14f, st), 0.04f, ir); int m = style == 0 ? 7 : 4; for (int k = 1; k < m; k++) g.Bar(V3(0, 0.14f, st * k / m), V3(0, h + (style == 0 ? 0.14f : 0), st * k / m), 0.028f, ir); }
            }
            if (block) for (float t = 0; t <= L; t += 0.25f) Block1(a + d / L * t);
        }
        static void Barrier(Vector2 p, float yaw, bool lampOn = true)
        {
            At(p, yaw, Mat.Prop); foreach (float x in new[] { -1f, 1f }) { g.Bar(V3(x, 0, 0.3f), V3(x, 1.05f, 0), 0.07f, Iron); g.Bar(V3(x, 0, -0.3f), V3(x, 1.05f, 0), 0.07f, Iron); }
            foreach (float y in new[] { 0.9f, 0.5f }) for (int i = 0; i < 6; i++) g.Box(V3(-1.12f + i * 0.45f, y, 0), V3(0.45f, 0.24f, 0.06f), i % 2 == 0 ? C("#d23b34") : Cream, 0); if (lampOn) foreach (float x in new[] { -1f, 1f }) { g.Ball(V3(x, 1.2f, 0), Vector3.one * 0.1f, E("#ff8a2a"), E("#ff8a2a"), 7, 5); g.Use(Mat.Glow).Halo(V3(x, 1.2f, 0), 0.7f, Hex("#ff8a2a", 1), 0.6f); g.Use(Mat.Prop); }
            Light(Off(p, yaw, 0, 0.6f), "#ff8a2a", 4, 0.6f); Block(p, V2(2.4f, 0.6f), yaw);
        }
        static void Poster(Vector3 p, Vector3 n, Rnd r, float s = 1)
        {   // on a wall, n = away from the wall
            g.Push(p, Quaternion.LookRotation(n) * Quaternion.Euler(0, 0, r.F(-3, 3))); string bg = r.Pick("#c2453a", "#d9a441", "#2f7f86", "#8c2f5c", "#d8cbb8", "#46508f"); float w = 0.75f * s, h = 1.05f * s; g.Box(V3(0, 0, 0.02f), V3(w, h, 0.03f), C(bg), 0, 0.9f);
            var ink = C(r.Pick("#1b1a24", "#f0e2c8", "#5a1f38")); int k = r.I(0, 3); if (k == 0) g.Disc(V3(0, 0.12f * s, 0.045f), Vector3.forward, 0.22f * s, 14, ink); else if (k == 1) for (int i = 0; i < 4; i++) g.Bar(V3(-0.25f * s, (-0.1f + i * 0.13f) * s, 0.045f), V3(0.25f * s, (0.02f + i * 0.13f) * s, 0.045f), 0.02f, ink, 0.06f * s); else { g.Disc(V3(0, 0.2f * s, 0.045f), Vector3.forward, 0.13f * s, 10, ink); g.Box(V3(0, -0.05f * s, 0.04f), V3(0.34f * s, 0.24f * s, 0.02f), ink, 0); }
            g.Box(V3(0, -0.36f * s, 0.04f), V3(0.5f * s, 0.06f * s, 0.015f), ink, 0); g.Box(V3(0, -0.45f * s, 0.04f), V3(0.36f * s, 0.035f * s, 0.015f), ink, 0); g.Pop();
        }
        static void Column(Vector2 p, Rnd r)
        {   // poster column
            if (!Free(p, V2(1.2f, 1.2f), 0, 0.1f)) return; At(p, 0); g.Lathe(new[] { V2(0.68f, 0), V2(0.68f, 0.25f), V2(0.58f, 0.32f), V2(0.58f, 2.45f), V2(0.74f, 2.5f), V2(0.74f, 2.65f), V2(0.6f, 2.72f), V2(0.35f, 3.05f), V2(0.08f, 3.2f), V2(0, 3.4f) }, 14, C("#2f5a63"));
            for (int i = 0; i < 6; i++) { var d = Quaternion.Euler(0, i * 60, 0) * Vector3.forward; Poster(d * 0.565f + Vector3.up * 1.4f, d, r, 0.85f); } Block(p, V2(1.2f, 1.2f), 0);
        }
        static void PhoneBox(Vector2 p, float yaw)
        {
            if (!Free(p, V2(1f, 1f), yaw, 0.1f)) return; At(p, yaw); var c = S("#b8322f"); g.Soft(V3(0, 0.1f, 0), V3(1.05f, 0.2f, 1.05f), c, 0.03f); g.Box(V3(0, 1.2f, 0), V3(0.78f, 2.0f, 0.78f), Mul(E("#ffd28a"), 0.6f), 0); foreach (float x in new[] { -0.45f, 0.45f }) foreach (float z in new[] { -0.45f, 0.45f }) g.Box(V3(x, 1.2f, z), V3(0.12f, 2.2f, 0.12f), c, 0); for (int i = 1; i < 6; i++) g.Box(V3(0, 0.25f + i * 0.36f, 0), V3(0.86f, 0.04f, 0.86f), c, 0); foreach (float o in new[] { -0.13f, 0.13f }) { g.Box(V3(o, 1.2f, 0), V3(0.03f, 2, 0.86f), c, 0); g.Box(V3(0, 1.2f, o), V3(0.86f, 2, 0.03f), c, 0); }
            g.Soft(V3(0, 2.42f, 0), V3(1.08f, 0.32f, 1.08f), c, 0.05f); g.Ball(V3(0, 2.55f, 0), V3(0.5f, 0.2f, 0.5f), c, c, 10, 4, 0); Light(Off(p, yaw, 0, 1), "#ffd28a", 4, 0.7f); Block(p, V2(1, 1), yaw);
        }
        static void BusStop(Vector2 p, float yaw, string name)
        {
            At(p, yaw); g.Soft(V3(0, 2.5f, 0.1f), V3(4.6f, 0.14f, 1.7f), C("#2f5a63"), 0.05f); foreach (float x in new[] { -2.1f, 2.1f }) { g.Bar(V3(x, 0, -0.6f), V3(x, 2.45f, -0.6f), 0.09f, Iron); g.Bar(V3(x, 0, 0.6f), V3(x, 2.45f, 0.6f), 0.07f, Iron); } g.Box(V3(0, 1.35f, -0.62f), V3(4.1f, 1.8f, 0.05f), S("#2a3f63"), 0); foreach (float x in new[] { -1.05f, 0, 1.05f }) g.Box(V3(x, 1.35f, -0.6f), V3(0.06f, 1.9f, 0.09f), Iron, 0);
            for (int i = 0; i < 3; i++) g.Soft(V3(-0.5f, 0.48f, -0.35f + i * 0.14f), V3(2.6f, 0.05f, 0.12f), Wood, 0.02f); foreach (float x in new[] { -1.6f, 0.6f }) g.Bar(V3(x, 0, -0.2f), V3(x, 0.46f, -0.2f), 0.07f, Iron);
            g.Soft(V3(2.12f, 1.35f, 0), V3(0.16f, 1.9f, 1.05f), C("#1b1a24"), 0.04f); g.Box(V3(2.22f, 1.35f, 0), V3(0.03f, 1.7f, 0.86f), Mul(E("#5ad8ff"), 0.55f), 0); g.Box(V3(2.02f, 1.35f, 0), V3(0.03f, 1.7f, 0.86f), Mul(E("#ff6aa8"), 0.5f), 0);
            g.Soft(V3(0, 2.78f, 0.7f), V3(3.4f, 0.4f, 0.12f), C("#1b1a24"), 0.04f); Text(name, V3(0, 2.78f, 0.79f), Vector3.left, 0.3f, "#5ad8ff", 1.4f); g.Use(Mat.Prop).Box(V3(0, 2.4f, 0.1f), V3(3.6f, 0.05f, 0.12f), E("#d8ecff"), 0); Light(p, "#9fdcff", 6.5f, 1.1f);
            Block(Off(p, yaw, 0, -0.35f), V2(4.4f, 1.0f), yaw); Block(Off(p, yaw, 2.12f, 0), V2(0.4f, 1.1f), yaw);
        }
        static void Hoop(Vector2 p, float yaw)
        {
            At(p, yaw); g.Tube(new[] { V3(0, 0, 0), V3(0, 2.6f, 0), V3(0, 3.3f, 0.5f), V3(0, 3.4f, 1.1f) }, 0.09f, 7, IronL); g.Box(V3(0, 3.55f, 1.15f), V3(1.8f, 1.1f, 0.06f), Cream, 0); g.Box(V3(0, 3.35f, 1.19f), V3(0.6f, 0.45f, 0.02f), C("#c2453a"), 0); g.Box(V3(0, 3.35f, 1.2f), V3(0.48f, 0.33f, 0.02f), Cream, 0);
            var ring = new List<Vector3>(); for (int k = 0; k <= 12; k++) ring.Add(V3(Mathf.Sin(k * Mathf.PI / 6) * 0.24f, 3.08f, 1.48f + Mathf.Cos(k * Mathf.PI / 6) * 0.24f)); g.Tube(ring, 0.02f, 4, S("#e8622a")); for (int k = 0; k < 12; k++) g.Bar(ring[k], V3(ring[k].x * 0.6f, 2.65f, 1.48f + (ring[k].z - 1.48f) * 0.6f), 0.012f, Cream); Block1(p);
        }

        // --- green things
        const float Leaf = 0.75f; // surface code: foliage
        static readonly string[][] Greens = { new[] { "#5fa07a", "#1d3b4a" }, new[] { "#d99a3a", "#6a2f3c" }, new[] { "#c8568a", "#4a2454" }, new[] { "#4f86a0", "#232a58" }, new[] { "#c2523a", "#4d1f3a" } };
        static bool Tree(Vector2 p, int pal, float s, Rnd r, bool pit = true)
        {
            if (!Free(p, V2(0.4f, 0.4f), 0, 0.15f) || pit && openCorners.Exists(q => (q - p).sqrMagnitude < 18)) return false; float yaw = r.F(0, 360); At(p, yaw, Mat.Prop, -1, s); Color top = C(Greens[pal][0]), bot = C(Greens[pal][1]), bark = C("#3d2a3a"); float h = (3.1f + r.F(0, 0.45f)) / s + 0.95f; // lowest leaves stay above 3 m
            if (pit) g.Use(Mat.Small).Lathe(new[] { V2(0.62f / s, 0), V2(0.62f / s, 0.05f), V2(0.5f / s, 0.05f), V2(0.45f / s, 0.02f), V2(0, 0.03f) }, 10, C("#38293a")); g.Use(Mat.Prop);
            var b = V3(r.F(-0.25f, 0.25f), h, r.F(-0.25f, 0.25f)); g.Tube(new[] { Vector3.zero, V3(b.x * 0.1f, h * 0.35f, b.z * 0.4f), V3(b.x * 0.8f, h * 0.7f, b.z * 0.7f), b }, 0.19f, 5, bark, 0.12f); g.Cyl(V3(0, -0.02f, 0), V3(0, 0.3f, 0), 0.32f, 0.18f, 5, bark, bark, false);
            int n = 4; for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n + r.F(-0.3f, 0.3f), d = r.F(0.8f, 1.15f); var c = b + V3(Mathf.Cos(a) * d, r.F(0.25f, 0.9f), Mathf.Sin(a) * d); g.Tube(new[] { b - Vector3.up * 0.5f, c }, 0.09f, 4, bark, 0.04f); float k = r.F(0.85f, 1.1f); g.Leaves(c, r.F(0.85f, 1.1f), Mul(top, k), Mul(bot, k), r, 16);
            }
            g.Leaves(b + V3(r.F(-0.2f, 0.2f), 1.35f, r.F(-0.2f, 0.2f)), r.F(1.05f, 1.3f), Mul(top, 1.12f), bot, r, 24); Block1(p); return true;
        }
        static void Bush(Vector2 p, float s, int pal, Rnd r, bool block = true)
        { if (block && !Free(p, V2(0.5f, 0.5f), 0, 0.1f)) return; At(p, r.F(0, 360), Mat.Small); int n = r.I(2, 4); for (int i = 0; i < n; i++) g.Leaves(V3(r.F(-0.4f, 0.4f) * s, 0.35f * s, r.F(-0.4f, 0.4f) * s), r.F(0.45f, 0.65f) * s, C(Greens[pal][0]), C(Greens[pal][1]), r, 16); if (block) Block(p, V2(0.9f, 0.9f) * s, 0); }

        // --- landmarks
        static void Pigeon()
        {   // giant bronze courier pigeon taking off from a fountain, silhouette against the moon
            var o = Vector2.zero; At(o, 180, Mat.Prop); Color br = S("#5a9c96"), brD = S("#3a6478"), gold = S("#e0a83a");
            g.Lathe(new[] { V2(6.0f, 0), V2(6.0f, 0.5f), V2(6.15f, 0.55f), V2(6.15f, 0.72f), V2(5.45f, 0.72f), V2(5.45f, 0.2f) }, 32, Stone);
            g.Lathe(new[] { V2(2.1f, 0.2f), V2(2.0f, 1.0f), V2(1.5f, 1.2f), V2(1.35f, 1.5f), V2(2.0f, 2.0f), V2(3.1f, 2.45f), V2(3.15f, 2.65f), V2(2.85f, 2.65f), V2(2.0f, 2.25f), V2(1.0f, 2.25f) }, 24, Stone);
            g.Lathe(new[] { V2(1.0f, 2.2f), V2(1.05f, 2.6f), V2(0.8f, 2.8f), V2(0.72f, 3.2f), V2(0.62f, 4.7f), V2(0.7f, 4.8f), V2(0.95f, 5.1f), V2(1.05f, 5.4f), V2(1.3f, 5.5f), V2(1.3f, 5.75f), V2(0, 5.8f) }, 16, StoneD);
            for (int k = 0; k < 2; k++) g.Lathe(new[] { V2(0.8f - k * 0.04f, 3.4f + k), V2(0.84f - k * 0.04f, 3.5f + k), V2(0.78f - k * 0.04f, 3.6f + k) }, 14, gold);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4 + 0.39f; Vector3 d = V3(Mathf.Cos(a), 0, Mathf.Sin(a)); g.Soft(d * 5.8f + Vector3.up * 0.85f, V3(0.45f, 0.3f, 0.45f), StoneD, 0.06f);
                var j = new List<Vector3>(); for (int t = 0; t <= 6; t++) { float u = t / 6f; j.Add(d * Mathf.Lerp(5.6f, 3.4f, u) + Vector3.up * (0.95f + 3.4f * u * (1 - u) + u * 1.1f)); } g.Tube(j, 0.05f, 5, S("#a8d8f0"), 0.03f);
                g.Cyl(d * 4.6f + Vector3.up * 0.25f, d * 4.6f + Vector3.up * 0.34f, 0.18f, 8, E("#ffd28a")); g.Use(Mat.Glow).Halo(d * 4.6f + Vector3.up * 0.6f, 1.5f, Hex("#7fd0ff", 1), 0.35f); g.Use(Mat.Prop); Light(V2(d.x, d.z) * 6.8f, k % 2 == 0 ? "#ffcf80" : "#7fd0ff", 6.5f, 0.75f);
            }
            g.Use(Mat.Ground).Disc(V3(0, 0.5f, 0), Vector3.up, 5.5f, 28, C("#26406a")); Retype(29 + 1, 8); g.Disc(V3(0, 2.5f, 0), Vector3.up, 2.75f, 20, C("#26406a")); Retype(21 + 1, 8); g.Use(Mat.Prop);
            // bird, faces local +z
            g.Push(V3(0, 7.7f, 0), new Vector3(-10, 0, 0), 1.15f);
            var body = new List<Vector3[]>(); foreach (var (z, w, y0, y1) in new[] { (-1.75f, 0.12f, -0.02f, 0.18f), (-1.2f, 0.5f, -0.42f, 0.36f), (-0.4f, 0.86f, -0.86f, 0.58f), (0.45f, 0.98f, -0.98f, 0.72f), (1.05f, 0.82f, -0.72f, 0.92f), (1.45f, 0.5f, -0.2f, 1.02f), (1.6f, 0.3f, 0.2f, 0.98f) }) body.Add(Geo.RRect(w, y0, y1, 2, 2, z, 4));
            g.Loft(body, br, true, q => Color.Lerp(brD, br, q.y * 0.6f + 0.6f)); g.Tube(new[] { V3(0, 0.45f, 0.95f), V3(0, 1.0f, 1.3f), V3(0, 1.5f, 1.45f) }, 0.55f, 10, S("#4a7f9a"), 0.4f); g.Ball(V3(0, 1.72f, 1.55f), V3(0.46f, 0.46f, 0.52f), br, br, 12, 8);
            g.Cyl(V3(0, 1.66f, 1.95f), V3(0, 1.55f, 2.45f), 0.17f, 0.03f, 8, gold, gold); foreach (float s in new[] { -1f, 1f }) { g.Ball(V3(s * 0.38f, 1.82f, 1.76f), Vector3.one * 0.12f, E("#ffd28a"), E("#ffd28a"), 8, 6); g.Ball(V3(s * 0.45f, 1.83f, 1.80f), Vector3.one * 0.06f, C("#15141f"), C("#15141f"), 6, 4); }
            g.Lathe(new[] { V2(0.5f, 2.0f), V2(0.5f, 2.16f), V2(0.44f, 2.3f), V2(0, 2.36f) }, 12, S("#8c2338"), V3(0, 0, 1.45f)); g.Push(V3(0, 2.05f, 1.9f), new Vector3(12, 0, 0)); g.Soft(Vector3.zero, V3(0.7f, 0.06f, 0.5f), S("#5f1a2c"), 0.02f); g.Pop();
            g.Push(V3(0, 1.12f, 2.5f), new Vector3(10, 0, 0), 0.82f); g.Soft(Vector3.zero, V3(1.0f, 0.62f, 0.07f), C("#d9c8ff"), 0.02f); foreach (float s in new[] { -1f, 1f }) foreach (float f in new[] { -1f, 1f }) g.Bar(V3(s * 0.46f, 0.28f, f * 0.045f), V3(0, -0.02f, f * 0.045f), 0.035f, C("#8c2338")); g.Ball(V3(0, -0.02f, 0.05f), Vector3.one * 0.09f, S("#c23a30"), S("#c23a30"), 8, 5); g.Pop();
            for (int k = -3; k <= 3; k++) { g.Push(V3(0, 0.08f, -1.45f), new Vector3(8, k * 13, k * 4)); g.Soft(V3(0, 0, -0.75f), V3(0.3f, 0.07f, 1.6f), k % 2 == 0 ? br : brD, 0.03f); g.Pop(); }
            foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 8; k++)
            {   // raised wings: long feathers in a fan, short covers over them
                float t = k / 7f; var root = V3(s * Mathf.Lerp(0.6f, 1.9f, t), Mathf.Lerp(0.5f, 1.75f, t), Mathf.Lerp(-0.5f, 0.35f, t)); var tip = root + V3(s * Mathf.Lerp(0.55f, 1.35f, t), Mathf.Lerp(0.15f, 1.75f, t * t), Mathf.Lerp(-1.7f, -0.35f, t));
                Feather(root, tip, 0.44f, k % 2 == 0 ? br : Mul(br, 0.82f)); Feather(root + V3(0, 0.08f, 0.08f), Vector3.Lerp(root, tip, 0.5f) + V3(0, 0.09f, 0.05f), 0.5f, S("#5a9a92"));
                if (k < 7) { float t2 = (k + 1) / 7f; g.Cyl(root + V3(0, 0, 0.1f), V3(s * Mathf.Lerp(0.6f, 1.9f, t2), Mathf.Lerp(0.5f, 1.75f, t2), Mathf.Lerp(-0.5f, 0.35f, t2) + 0.1f), 0.2f - t * 0.1f, 0.2f - t2 * 0.1f, 7, br, br); }
            }
            g.Tube(new[] { V3(-0.75f, 0.75f, 0.9f), V3(0, 0.35f, 1.42f), V3(0.75f, -0.35f, 0.9f), V3(0.98f, -0.6f, 0.2f) }, 0.08f, 6, S("#8c2338")); g.Soft(V3(1.02f, -0.75f, 0.0f), V3(0.42f, 0.8f, 1.1f), S("#c98a2a"), 0.1f); g.Soft(V3(1.2f, -0.6f, 0), V3(0.14f, 0.5f, 1.14f), S("#a86c22"), 0.05f); foreach (float s in new[] { -1f, 1f }) g.Tube(new[] { V3(s * 0.35f, -0.8f, 0.2f), V3(s * 0.4f, -1.5f, 0.05f), V3(s * 0.42f, -1.75f, 0.5f) }, 0.1f, 6, gold);
            g.Pop(); g.Use(Mat.Glow).Halo(V3(0, 9.5f, 2.4f), 2.2f, Hex("#ffd28a", 1), 0.35f);
            map.StampDisc(o, 6.2f, CityMap.Blocked); Block(o, V2(2, 2), 0, true);
        }
        static void Feather(Vector3 a, Vector3 b, float w, Color c)
        {
            Vector3 d = b - a, s = Vector3.Cross(d, Vector3.up).normalized * w / 2, u = Vector3.Cross(s, d).normalized * 0.05f; if (u.y < 0) u = -u; Vector3 m = a + d * 0.75f, mid = (a + b) / 2; Color t = Mul(c, 1.25f);
            foreach (float k in new[] { 1f, -1f }) { var n = u * k; g.Quad(a - s + n, a + s + n, m + s + n, m - s + n, n, c, c); g.Quad(m - s + n, m + s + n, b + n * 0.2f, b + n * 0.2f, n, c, t); }
            g.Panel(a - s + u, a - s - u, m - s - u, m - s + u, mid, c, c); g.Panel(a + s + u, a + s - u, m + s - u, m + s + u, mid, c, c);
        }
        // Ground discs come from shared shapes: set their surface type afterwards.
        static void Retype(int count, float type, float par = 0) => g.Retype(count, new Vector4(type, par, 0, 0));

        static void ClockTower(Vector2 c, float baseY)
        {
            At(c, 0, Mat.Prop, 0); float y = baseY; Color w = C("#7a5560"), tr = C("#a88878"), rf = S("#2f6f73");
            g.Box(V3(0, y + 6, 0), V3(6.4f, 12, 6.4f), w); foreach (float x in new[] { -3f, 3f }) foreach (float z in new[] { -3f, 3f }) g.Soft(V3(x, y + 6, z), V3(0.9f, 12, 0.9f), tr, 0.08f); g.Soft(V3(0, y + 0.3f, 0), V3(7.4f, 0.6f, 7.4f), tr, 0.1f);
            foreach (float yy in new[] { 5.2f, 12f }) { g.Soft(V3(0, y + yy, 0), V3(7.3f, 0.35f, 7.3f), tr, 0.08f); g.Soft(V3(0, y + yy + 0.3f, 0), V3(7.8f, 0.3f, 7.8f), tr, 0.08f); }
            for (int f = 0; f < 4; f++)
            {
                g.Push(V3(0, y, 0), new Vector3(0, f * 90, 0));
                foreach (float x in new[] { -1.2f, 0f, 1.2f }) { g.Box(V3(x, 3.0f, 3.21f), V3(0.6f, 2.4f, 0.08f), Mul(E("#ffa844"), 0.55f), 0); g.Box(V3(x, 1.7f, 3.3f), V3(0.9f, 0.14f, 0.3f), tr, 0); g.Box(V3(x, 3.0f, 3.26f), V3(0.06f, 2.4f, 0.04f), Iron, 0); g.Box(V3(x, 3.3f, 3.26f), V3(0.6f, 0.06f, 0.04f), Iron, 0); }
                g.Cyl(V3(0, 8.75f, 3.1f), V3(0, 8.75f, 3.45f), 2.55f, 2.45f, 32, tr, tr); g.Cyl(V3(0, 8.75f, 3.4f), V3(0, 8.75f, 3.5f), 2.2f, 32, E("#ffd98a"));
                for (int k = 0; k < 12; k++) { g.Push(V3(0, 8.75f, 3.52f), new Vector3(0, 0, k * 30)); g.Box(V3(0, 1.85f, 0), V3(k % 3 == 0 ? 0.17f : 0.09f, 0.42f, 0.04f), C("#1b1a24"), 0); g.Pop(); }
                foreach (var (a, l, wd) in new[] { (38f, 1.15f, 0.2f), (-62f, 1.7f, 0.13f) }) { g.Push(V3(0, 8.75f, 3.56f), new Vector3(0, 0, a)); g.Box(V3(0, l / 2 - 0.2f, 0), V3(wd, l, 0.05f), C("#1b1a24"), 0); g.Pop(); } g.Cyl(V3(0, 8.75f, 3.5f), V3(0, 8.75f, 3.64f), 0.17f, 10, Gold);
                g.Use(Mat.Glow).Halo(V3(0, 8.75f, 3.7f), 4.2f, Hex("#ffc65a", 1), 0.34f); g.Use(Mat.Prop);
                foreach (float x in new[] { -1.6f, 1.6f }) g.Soft(V3(x, 13.5f, 2.6f), V3(0.6f, 2.4f, 0.6f), tr, 0.08f); g.Pop();
            }
            g.Box(V3(0, y + 13.5f, 0), V3(4.4f, 2.4f, 4.4f), C("#2a2140")); g.Ball(V3(0, y + 13.4f, 0), V3(0.8f, 0.9f, 0.8f), Gold, Gold, 12, 8); g.Soft(V3(0, y + 14.9f, 0), V3(7.0f, 0.4f, 7.0f), tr, 0.1f); Pyramid(V3(0, y + 15.1f, 0), 3.4f, 1.5f, 3f, rf); Pyramid(V3(0, y + 18.1f, 0), 1.5f, 0.05f, 5.5f, rf); g.Ball(V3(0, y + 23.7f, 0), Vector3.one * 0.35f, Gold, Gold, 10, 7); g.Bar(V3(0, y + 23.7f, 0), V3(0, y + 25.6f, 0), 0.08f, Gold);
        }
        static void Pyramid(Vector3 c, float a, float b, float h, Color col)
        { for (int i = 0; i < 4; i++) { var q0 = Quaternion.Euler(0, i * 90, 0); Vector3 l = q0 * V3(-1, 0, 1), r = q0 * V3(1, 0, 1), up = Vector3.up * h; g.Panel(c + l * a, c + r * a, c + r * b + up, c + l * b + up, c, Mul(col, 0.8f), Mul(col, 1.15f)); } }

        static Vector2[] Rev(this Vector2[] a) { Array.Reverse(a); return a; }
        static void StampDisc(this CityMap m, Vector2 c, float r, byte set, byte clear = 0)
        {
            for (int j = 0; j < m.H; j++) for (int i = 0; i < m.W; i++) { float dx = m.Origin.x + (i + 0.5f) * CityMap.Cell - c.x, dz = m.Origin.y + (j + 0.5f) * CityMap.Cell - c.y; if (dx * dx + dz * dz <= r * r) m.Flags[j * m.W + i] = (byte)((m.Flags[j * m.W + i] & ~clear) | set); }
        }

        // --- letters
        class Glyphs { public Dictionary<char, (Rect uv, float x, float y, float w, float h, float adv)> d = new(); }
        static Glyphs glyphs;
        const float GlyphPad = 0.18f;
        static float TextWidth(string s) { float w = 0; foreach (char ch in s) w += glyphs.d[ch].adv; return w; }
        // Letters centred on p, running along right, height = cap height in metres.
        static void Text(string s, Vector3 p, Vector3 right, float height, string col, float k)
        {
            g.Use(Mat.Glow); float sc = height / 0.727f; Vector3 up = Vector3.up, o = p - right * TextWidth(s) * sc / 2 - up * height / 2; var c = Hex(col, 1);
            foreach (char ch in s) { var q = glyphs.d[ch]; if (q.w > 0) g.Glyph(o + right * q.x * sc + up * q.y * sc, right * q.w * sc, up * q.h * sc, q.uv, c, k); o += right * q.adv * sc; }
        }
        static void TextV(string s, Vector3 top, Vector3 right, float height, string col, float k)
        { float sc = height / 0.727f; for (int i = 0; i < s.Length; i++) if (s[i] != ' ') Text(s[i].ToString(), top - Vector3.up * (i + 0.5f) * height * 1.32f, right, height, col, k); }
    }
}

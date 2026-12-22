using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Rows of town houses: walls through Night/Facade, real geometry for everything that sticks out.
    public static partial class CityGenerator
    {
        class Style { public string[] walls; public string[] awn; public int kind; }
        // One night, nine moods: paint, neon, paving, lamp light and trees of a district.
        class Zone { public string[] walls, neon; public string slab, lamp; public int tree, pave = 1; public bool pink; }
        static readonly Zone
            ZSquare = new() { walls = new[] { "#8a7048", "#97794e", "#7f6750", "#8c5f46", "#5c6c60", "#94805c" }, neon = new[] { "#ffb03a", "#ff5a3c", "#ffe2a0", "#4fdcc8" }, slab = "#4b4f4b", lamp = "#ffb45c", tree = 1 },
            ZMoon = new() { walls = new[] { "#3f5680", "#4a6288", "#375272", "#544a7c", "#5a6a88", "#3d6278" }, neon = new[] { "#7fb4ff", "#ffe2a0", "#c79aff", "#8fe0ff" }, slab = "#485066", lamp = "#ffdca8", tree = 2 },
            ZOld = new() { walls = new[] { "#86443a", "#925440", "#78403a", "#96694a", "#6c463e", "#48605e" }, neon = new[] { "#ff7a2e", "#ffc04a", "#ff4a3a", "#ffe0a0" }, slab = "#48433f", lamp = "#ffae62", tree = 5, pave = 6 },
            ZMarket = new() { walls = new[] { "#8c7440", "#70744c", "#956c3e", "#5a6e50", "#805c3e" }, neon = new[] { "#ffb03a", "#9be05a", "#ff6a3a", "#ffe07a" }, slab = "#4a463d", lamp = "#ffcb74", tree = 0, pave = 6 },
            ZPark = new() { walls = new[] { "#2c625e", "#3a7066", "#4a725e", "#2d5964", "#647860" }, neon = new[] { "#6cffb0", "#4fdcd0", "#ffe2a0", "#a8f06a" }, slab = "#465149", lamp = "#c8ffd0", tree = 0 },
            ZStation = new() { walls = new[] { "#46586e", "#566678", "#385a72", "#6a727c", "#42687c", "#4c5470" }, neon = new[] { "#6fd0ff", "#e6f4ff", "#4f9cff", "#ffc86a" }, slab = "#444f5c", lamp = "#d2e6ff", tree = 4 },
            ZEast = new() { walls = new[] { "#5e7256", "#70805a", "#4c6c62", "#867e58", "#6a6250" }, neon = new[] { "#ffc65a", "#8fe07a", "#ff8a3a", "#e8f0b0" }, slab = "#4c5146", lamp = "#ffc46c", tree = 5 },
            ZNorthEast = new() { walls = new[] { "#8e5a3e", "#96764a", "#7c4a3c", "#7e7052", "#566a5c" }, neon = new[] { "#ff6a3a", "#ffb03a", "#ffe07a", "#5fd8e8" }, slab = "#524b43", lamp = "#ffd08c", tree = 4 },
            ZParking = new() { walls = new[] { "#2a5468", "#334a6e", "#2c6470", "#485876", "#6c4858" }, neon = new[] { "#4fdcff", "#ff4f9a", "#8a7bff", "#6cffd8" }, slab = "#3c4859", lamp = "#a4e0ff", tree = 3, pink = true },
            ZLuna = new() { walls = new[] { "#6e3f72", "#7c4a5e", "#5a4684", "#86584a" }, neon = new[] { "#ff5ab0", "#ffd24a", "#5fe8ff", "#ff7a3a" }, slab = "#55425c", lamp = "#ffb8d4", tree = 2, pink = true },
            ZGarden = new() { walls = new[] { "#36695c", "#4a7a62", "#5a7a56", "#2f5c62" }, neon = new[] { "#8fffb0", "#e8ffb0", "#5fe0c8", "#ffe2a0" }, slab = "#43544a", lamp = "#c4ffd4", tree = 3, pave = 6 },
            ZArcade = new() { walls = new[] { "#3a3478", "#4c2f70", "#2c4274", "#5c2f64", "#2f3a62" }, neon = new[] { "#ff4fd0", "#4fe8ff", "#a87aff", "#ffe04f" }, slab = "#3d3a56", lamp = "#cf9aff", tree = 2, pink = true },
            ZCanal = new() { walls = new[] { "#3c6a7a", "#8a5a44", "#4a7a80", "#a0765a", "#5a5f7c", "#6e4a50" }, neon = new[] { "#5fe0e8", "#ffb45a", "#ff7a5a", "#d8f4ff" }, slab = "#4a5058", lamp = "#ffd9a0", tree = 3, pave = 6 },
            ZStadium = new() { walls = new[] { "#4c6470", "#5e7480", "#6a6a5a", "#486458" }, neon = new[] { "#b8ff6a", "#e8f8ff", "#5fc8ff", "#ffd24a" }, slab = "#465158", lamp = "#e4f2ff", tree = 0 };
        static Zone ZoneAt(Vector2 p) => level.zone(p);
        static Zone NightZone(Vector2 p)
        {
            if (p.y < -114) return p.x < -46 ? ZGarden : p.x < 46 ? ZLuna : p.x < 114 ? ZArcade : ZStadium; if (p.x > 114) return ZCanal;
            float x = p.x, z = p.y; if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 47) return ZSquare; if (x < -50 && z > 8) return ZPark; if (x < 0 && z > -38 && z <= 8) return ZStation; if (Mathf.Abs(x) < 47 && z > 0) return ZMoon; if (x < 0 && z > 8) return ZMoon;
            if (x > -70 && x < -20 && z > -108 && z < 0) return ZMarket; if (x < 34 && z < 0) return ZOld; if (z > 41) return ZNorthEast; return z > -20 ? ZEast : ZParking;
        }
        static readonly string[] Roofs = { "#2f4f63", "#3a3e4a", "#2e4058", "#583a34", "#2a5a5c" };
        static readonly string[][] Awn = { new[] { "#b8322f", "#ead9ba" }, new[] { "#2f7f86", "#ead9ba" }, new[] { "#d99a2b", "#5a2f3c" }, new[] { "#8c2f6c", "#f0c9b0" }, new[] { "#3f5a9a", "#ead9ba" }, new[] { "#4f7a4a", "#f0e0b0" } };
        // name, neon colour index, interior tint, awning set
        static readonly (string, int, int, int)[] Shops = {
            ("КАВА 24", 0, 0, 2), ("АПТЕКА", 3, 3, 5), ("КВІТИ", 1, 1, 3), ("ПЕКАРНЯ", 6, 0, 0), ("РЕМОНТ ВЗУТТЯ", 4, 0, 2), ("КНИГИ", 2, 4, 1), ("ПРОДУКТИ", 3, 4, 5), ("ПЕРУКАРНЯ", 1, 4, 3), ("ВАРЕНИКИ", 4, 0, 0), ("ПЛАТІВКИ", 5, 1, 3),
            ("ГОДИННИКИ", 6, 0, 2), ("БОРЩ БАР", 1, 0, 0), ("ЗООСВІТ", 2, 2, 1), ("ХІМЧИСТКА", 2, 2, 4), ("ТКАНИНИ", 5, 4, 3), ("ІГРАШКИ", 1, 1, 0), ("ОПТИКА", 2, 4, 4), ("ФОТО", 6, 2, 1), ("СИР І МЕД", 0, 0, 2), ("АРКАДА", 1, 1, 3), ("ЛОМБАРД", 0, 4, 5),
            ("КЛЮЧІ", 2, 0, 4), ("ЧАЙНА", 3, 0, 5), ("ГАЛУШКИ", 4, 0, 0), ("ВЕЛОСИПЕДИ", 2, 4, 1), ("НОТАРІУС", 6, 4, 4), ("КАПЕЛЮХИ", 5, 0, 3), ("РИБА", 2, 2, 4), ("НІЧНА ЇЖА", 1, 0, 0), ("ВІНИЛ", 5, 1, 3) };
        static int shopNext;

        static (string[] walls, int min, int max, float residential) District(Vector2 p) => level.district(p);
        static (string[] walls, int min, int max, float residential) NightDistrict(Vector2 p)
        {
            float x = p.x, z = p.y; var w = ZoneAt(p).walls;
            if (z < -210) return Mathf.Abs(x) < 56 ? (w, 3, 3, 0.1f) : (w, 4, 6, 0.3f); // low behind the big wheel
            if (z < -114) return x > 46 && x < 114 ? (w, 3, 4, 0) : (w, 4, 7, 0.4f); if (x > 114) return x < 170 ? (w, 4, 5, 0.3f) : (w, 5, 7, 0.4f);
            if (z < -74 && x > 0) return (w, 4, 5, 0.2f); if (z < -90 && x > -64) return (w, 3, 5, 0.15f); // the wheel looks over these roofs
            if (Mathf.Abs(x) < 38 && z > 30 && z < 112) return (w, 4, z > 72 ? 5 : 6, 0.05f);   // moon avenue: low
            if (z >= 112 && Mathf.Abs(x) < 34) return (w, 4, 5, 0.1f);
            if (x < -56 && z > 4) return (w, 5, 8, 0.5f);      // park side
            if (x > 30 && z > 30) return (w, 5, 8, 0.35f);    // diagonal and construction
            if (x > 56 && z > -20) return (w, 6, 9, 0.3f);
            if (x < 0 && z < -34) return (w, 4, 7, 0.15f);    // old town and market
            if (x > 0 && z < -34) return (w, 5, 9, 0.2f);      // cinema and parking
            return (w, 5, 8, 0.1f);
        }

        static void WallQ(Vector2 a, Vector2 b, float y0, float y1, float u0, float u1, float v0, float v1, float seed, int kind, float cw, float fh, float lit, int type, Color col)
        {
            Vector2 d = (b - a).normalized; var n = V3(d.y, 0, -d.x); var uvb = new Vector4(cw, fh, lit, type); g.Use(Mat.Facade);
            int i = g.V(V3(a.x, y0, a.y), n, col, new Vector4(u0, v0, seed, kind), uvb); g.V(V3(a.x, y1, a.y), n, col, new Vector4(u0, v1, seed, kind), uvb); g.V(V3(b.x, y1, b.y), n, col, new Vector4(u1, v1, seed, kind), uvb); g.V(V3(b.x, y0, b.y), n, col, new Vector4(u1, v0, seed, kind), uvb);
            g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3);
        }
        static Vector2[] Inset(Vector2[] p, float t)
        {
            int n = p.Length; var o = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i + n - 1) % n], b = p[i], c = p[(i + 1) % n], d1 = (b - a).normalized, d2 = (c - b).normalized, n1 = new Vector2(-d1.y, d1.x), n2 = new Vector2(-d2.y, d2.x);
                float cr = d1.x * d2.y - d1.y * d2.x; if (Mathf.Abs(cr) < 0.05f) { o[i] = b + n1 * t; continue; }
                Vector2 q = b + n1 * t, w = b + n2 * t - q; o[i] = q + d1 * ((w.x * d2.y - w.y * d2.x) / cr);
            }
            return o;
        }
        static Vector2 Mean(Vector2[] p) { Vector2 s = default; foreach (var q in p) s += q; return s / p.Length; }
        static void Cap(Vector2[] p, float y, Color c, bool up = true) { var n = up ? Vector3.up : Vector3.down; int i = g.V(V3(p[0].x, y, p[0].y), n, c); for (int k = 1; k < p.Length; k++) { g.V(V3(p[k].x, y, p[k].y), n, c); if (k > 1) g.T(i, i + k - 1, i + k); } }

        // foot is counter-clockwise seen from above; its first 'open' edges look at a street.
        static float Building(Vector2[] foot, int open, int floors, Rnd r, (string[] walls, int min, int max, float residential) ds, bool corner, int force = -1)
        {
            int kind = force >= 0 ? force : r.Pick(0, 0, 0, 1, 1, 2); float fh = kind == 2 ? 3.0f : r.F(3.1f, 3.4f), gh = 4.1f, H = gh + (floors - 1) * fh, seed = Mathf.Floor(r.F(1, 90)) + 0.37f; var mid = Mean(foot);
            Color wall = Mul(C(r.Pick(ds.walls)), r.F(0.88f, 1.15f)), trim = Color.Lerp(Mul(wall, 1.35f), C("#9c978c"), 0.35f), roof = C(r.Pick(Roofs)); g.World(Mat.Facade, V3(mid.x, 0, mid.y)); heights.Stamp(foot, H + 1);
            bool mansard = kind == 0 && r.P(0.62f); float bays = r.F(), balc = kind == 2 ? 0.5f : r.F(0.05f, 0.35f);
            for (int e = 0; e < foot.Length; e++)
            {
                Vector2 a = foot[e], b = foot[(e + 1) % foot.Length], d = (b - a).normalized, n = new Vector2(d.y, -d.x); float L = (b - a).magnitude; if (L < 0.1f) continue;
                float wide = e < open ? map.Ray((a + b) / 2 + n * 0.8f, n, 40, CityMap.Tall) : 0;
                float cw0 = kind == 2 ? 3.4f : 2.55f; int nx = Mathf.Max(1, Mathf.RoundToInt(L / cw0)); float cw = L / nx;
                if (e >= open || wide < 1.5f) { WallQ(a, b, 0, H, 0, nx, 0, floors, seed, 4, cw, fh, 0.5f, 0, Mul(wall, 0.85f)); continue; }
                bool alley = wide < 7.5f; WallQ(a, b, gh, H, 0, nx, 1, floors, seed, alley && r.P(0.5f) ? 4 : kind, cw, fh, alley ? 0.3f : r.F(0.30f, 0.50f), 0, wall);
                GroundFloor(a, b, n, L, gh, seed + e * 7, r, alley, ds, wall, trim, wide);
                // everything below is local: x to the viewer's left, z towards the street, origin in the middle of the wall foot
                g.Use(Mat.Solid); g.Push(V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2), Quaternion.LookRotation(V3(n.x, 0, n.y))); float X(float t) => L / 2 - t;
                g.Box(V3(0, gh + 0.02f, 0.1f), V3(L + 0.12f, 0.2f, 0.3f), trim, 4); g.Box(V3(0, gh + 0.2f, 0.14f), V3(L + 0.2f, 0.1f, 0.42f), trim, 4);
                float top = H; g.Box(V3(0, top - 0.45f, 0.08f), V3(L + 0.1f, 0.16f, 0.22f), trim, 6); g.Box(V3(0, top - 0.1f, 0.18f), V3(L + 0.24f, 0.22f, 0.46f), trim, 6); g.Box(V3(0, top + 0.1f, 0.28f), V3(L + 0.4f, 0.18f, 0.72f), Mul(trim, 1.1f), 6);
                g.Use(Mat.Prop); if (kind == 0 && L > 4) for (float t = 0.4f; t < L; t += 0.8f) g.Box(V3(X(t), top - 0.29f, 0.17f), V3(0.24f, 0.2f, 0.28f), trim, 7); g.Use(Mat.Solid);
                if (kind != 2 && L > 5) foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (L / 2 - 0.24f), (gh + top) / 2, 0.02f), V3(0.42f, top - gh - 0.5f, 0.2f), Mul(trim, 0.85f), 7 & ~2 | 1);
                if (kind == 2) for (int f = 1; f < floors; f++) g.Box(V3(0, gh + (f - 1) * fh + 0.02f, 0.03f), V3(L, 0.12f, 0.14f), Mul(wall, 1.2f), 4);
                if (!mansard) { g.Box(V3(0, top + 0.55f, -0.05f), V3(L + 0.1f, 0.9f, 0.24f), Mul(wall, 0.9f), 1); g.Box(V3(0, top + 1.03f, -0.05f), V3(L + 0.16f, 0.1f, 0.36f), trim, 0); if (kind != 2 && L > 7 && r.P(0.4f)) { g.Box(V3(0, top + 1.3f, 0), V3(Mathf.Min(4, L * 0.4f), 1.2f, 0.3f), wall, 0); g.Box(V3(0, top + 1.95f, 0.02f), V3(Mathf.Min(4.4f, L * 0.45f), 0.16f, 0.46f), trim, 0); g.Cyl(V3(0, top + 1.3f, 0.1f), V3(0, top + 1.3f, 0.2f), 0.36f, 12, trim); } }
                int bayCol = -1;
                if (!alley && L > 7 && kind != 2 && bays < 0.4f)
                {   // bay window tower over the shop
                    bayCol = nx / 2; float x = X((bayCol + 0.5f) * cw), w = cw * 0.92f, dep = 0.85f, y0 = gh + 0.35f, y1 = gh + Mathf.Max(1, floors - 2) * fh; int fl = Mathf.Max(1, floors - 2); g.Pop(); Vector2 c0 = (a + b) / 2 - d * x; // d points to local -x
                    Vector2 p0 = c0 - d * w / 2, p1 = c0 - d * w * 0.32f + n * dep, p2 = c0 + d * w * 0.32f + n * dep, p3 = c0 + d * w / 2; var wc = Mul(wall, 1.12f);
                    WallQ(p0, p1, y0, y1, 0, 1, 1, 1 + fl, seed + 11, 0, (p1 - p0).magnitude, fh, 0.45f, 0, wc); WallQ(p1, p2, y0, y1, 1, 2, 1, 1 + fl, seed + 11, 0, (p2 - p1).magnitude, fh, 0.55f, 0, wc); WallQ(p2, p3, y0, y1, 2, 3, 1, 1 + fl, seed + 11, 0, (p3 - p2).magnitude, fh, 0.45f, 0, wc);
                    g.Use(Mat.Solid); var q = new[] { p0, p1, p2, p3 }; var ctr = V3(c0.x, y1, c0.y); for (int k = 0; k < 3; k++) { var A = V3(q[k].x, y1, q[k].y); var B = V3(q[k + 1].x, y1, q[k + 1].y); g.Panel(A, B, ctr + Vector3.up * 1.1f, ctr + Vector3.up * 1.1f, ctr - Vector3.up, Mul(roof, 0.8f), Mul(roof, 1.2f)); A.y = B.y = y0; ctr.y = y0; g.Panel(A, B, ctr - Vector3.up * 0.8f, ctr - Vector3.up * 0.8f, ctr + Vector3.up, trim, Mul(trim, 0.6f)); ctr.y = y1; for (int f = 0; f <= fl; f++) { float yy = Mathf.Lerp(y0, y1, f / (float)fl); g.Bar(V3(q[k].x, yy, q[k].y), V3(q[k + 1].x, yy, q[k + 1].y), 0.16f, trim, 0.2f); } }
                    g.Push(V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2), Quaternion.LookRotation(V3(n.x, 0, n.y)));
                }
                g.Use(Mat.Prop); // sills near the eye, balconies, air conditioners
                for (int c = 0; c < nx; c++)
                {
                    if (c == bayCol) continue; float x = X((c + 0.5f) * cw); bool bal = !alley && r.P(balc) && cw > 1.8f;
                    for (int f = 1; f < floors; f++)
                    {
                        float y = gh + (f - 1) * fh; bool here = bal && (f < floors - 1 || kind == 2) && !(kind == 2 && f % 2 == 0 && balc > 0.6f);
                        if (here) Balcony(V3(x, y + 0.1f, 0), Mathf.Min(cw - 0.35f, kind == 2 ? 2.8f : 1.9f), kind, trim, r, f); else if (f < 3 && kind != 2 && !alley) g.Box(V3(x, y + 0.61f, 0.1f), V3(1.55f, 0.12f, 0.24f), trim, 4);
                        if (!here && r.P(alley ? 0.16f : 0.035f)) { g.Soft(V3(x + cw * 0.36f, y + 0.55f, 0.24f), V3(0.8f, 0.55f, 0.36f), C("#a39cb0"), 0.05f); g.Cyl(V3(x + cw * 0.36f, y + 0.55f, 0.42f), V3(x + cw * 0.36f, y + 0.55f, 0.44f), 0.19f, 8, C("#4b4463")); }
                    }
                }
                if (kind == 1 && L > 6.5f && r.P(alley ? 0.8f : 0.45f)) FireEscape(X(cw * (nx > 3 ? 1 : 0.5f)), gh, fh, floors, Mathf.Min(3.4f, L * 0.5f));
                if (L > 4) { float x = -(L / 2 - 0.08f); g.Cyl(V3(x, 0.15f, 0.12f), V3(x, top - 0.4f, 0.12f), 0.065f, 5, Mul(roof, 0.8f), false); g.Soft(V3(x, top - 0.45f, 0.14f), V3(0.24f, 0.28f, 0.22f), Mul(roof, 0.9f), 0.03f); }
                if (e == (corner ? 1 : 0) && !alley) RoofFront(L, top + (mansard ? 0 : 1), r, kind, mansard, roof);
                g.Pop();
            }
            g.Use(Mat.Solid); float rh = H + 0.15f;
            if (mansard)
            {
                var up = Inset(foot, 1.35f); float mh = 2.7f, y1 = rh + mh; var m3 = V3(mid.x, rh, mid.y);
                for (int e = 0; e < foot.Length; e++)
                {
                    Vector2 a = foot[e], b = foot[(e + 1) % foot.Length], ua = up[e], ub = up[(e + 1) % foot.Length]; g.Panel(V3(a.x, rh, a.y), V3(b.x, rh, b.y), V3(ub.x, y1, ub.y), V3(ua.x, y1, ua.y), m3, Mul(roof, 0.75f), Mul(roof, 1.2f));
                    float L = (b - a).magnitude; if (e >= open || L < 3.4f) continue; Vector2 d = (b - a) / L, n = new Vector2(d.y, -d.x); int k = Mathf.Max(1, Mathf.RoundToInt(L / 3.4f)); g.Bar(V3(ua.x, y1, ua.y), V3(ub.x, y1, ub.y), 0.24f, trim);
                    for (int i = 0; i < k; i++)
                    {
                        Vector2 c = a + d * (L * (i + 0.5f) / k); g.Push(V3(c.x, rh, c.y), Quaternion.LookRotation(V3(n.x, 0, n.y))); bool on = r.P(0.55f);
                        g.Box(V3(0, 0.95f, -0.85f), V3(1.3f, 1.7f, 1.3f), trim, 7); g.Box(V3(0, 1.0f, -0.19f), V3(0.86f, 1.2f, 0.04f), on ? Mul(E("#ffb04a"), 0.72f) : S("#1c2747"), 15); g.Box(V3(0, 1.0f, -0.16f), V3(0.06f, 1.2f, 0.05f), Iron, 15); g.Box(V3(0, 1.15f, -0.16f), V3(0.86f, 0.06f, 0.05f), Iron, 15);
                        foreach (float s in new[] { -1f, 1f }) g.Panel(V3(s * 0.85f, 1.75f, 0f), V3(s * 0.85f, 1.75f, -1.6f), V3(0, 2.4f, -1.6f), V3(0, 2.4f, 0f), V3(0, 1.2f, -0.8f), Mul(roof, 0.8f), Mul(roof, 1.15f)); g.Panel(V3(-0.85f, 1.75f, -0.02f), V3(0.85f, 1.75f, -0.02f), V3(0, 2.4f, -0.02f), V3(0, 2.4f, -0.02f), V3(0, 1.8f, -1), trim, trim); g.Pop();
                    }
                }
                Cap(up, y1, Mul(roof, 0.8f));
            }
            else Cap(foot, rh, C("#2d333f"));
 RoofStuff(mid, rh + (mansard ? 2.7f : 0), foot, r, kind, wall);
            if (corner && kind != 2 && r.P(0.7f)) Turret((foot[1] + foot[2]) / 2, gh, H, floors, fh, seed, wall, trim, roof);
            return H;
        }
        static void Turret(Vector2 p, float gh, float H, int floors, float fh, float seed, Color wall, Color trim, Color roof)
        {
            float R = 1.75f; int s = 8; float y1 = H + 1.6f;
            for (int k = 0; k < s; k++) { float t0 = k * Mathf.PI * 2 / s, t1 = (k + 1) * Mathf.PI * 2 / s; Vector2 a = p + new Vector2(Mathf.Cos(t0), Mathf.Sin(t0)) * R, b = p + new Vector2(Mathf.Cos(t1), Mathf.Sin(t1)) * R; WallQ(a, b, gh + 0.3f, gh + (floors - 1) * fh, k, k + 1, 1, floors, seed + 23, 0, (b - a).magnitude, fh, 0.5f, 0, Mul(wall, 1.1f)); }
            g.Use(Mat.Solid); var at = V3(p.x, 0, p.y); g.Lathe(new[] { V2(0.3f, gh - 0.75f), V2(1.1f, gh - 0.4f), V2(R + 0.12f, gh + 0.1f), V2(R + 0.12f, gh + 0.4f), V2(R, gh + 0.45f) }, 10, trim, at);
            for (int f = 1; f < floors - 1; f++) g.Lathe(new[] { V2(R + 0.02f, gh + f * fh - 0.08f), V2(R + 0.14f, gh + f * fh + 0.02f), V2(R, gh + f * fh + 0.14f) }, 10, trim, at);
            g.Lathe(new[] { V2(R, H - 0.4f), V2(R + 0.35f, H), V2(R + 0.35f, H + 0.25f), V2(R - 0.1f, H + 0.3f), V2(R - 0.1f, y1), V2(R + 0.3f, y1 + 0.15f), V2(R + 0.3f, y1 + 0.35f) }, 10, trim, at);
            g.Lathe(new[] { V2(R + 0.2f, y1 + 0.35f), V2(R + 0.15f, y1 + 0.9f), V2(R * 0.85f, y1 + 1.7f), V2(R * 0.5f, y1 + 2.5f), V2(0.35f, y1 + 3.1f), V2(0.3f, y1 + 3.7f), V2(0.42f, y1 + 3.8f), V2(0.06f, y1 + 4.6f), V2(0.05f, y1 + 6.0f), V2(0, y1 + 6.1f) }, 10, S("#2f6f73"), at); g.Ball(at + Vector3.up * (y1 + 4.9f), Vector3.one * 0.2f, Gold, Gold, 7, 5);
        }
        static void Balcony(Vector3 c, float w, int kind, Color trim, Rnd r, int floor)
        {
            float dep = 0.95f; g.Box(c + V3(0, 0, dep / 2), V3(w, 0.16f, dep), trim, 4); if (kind != 2 && floor <= 3) foreach (float s in new[] { -1f, 1f }) g.Panel(c + V3(s * w * 0.36f - 0.07f, -0.08f, 0), c + V3(s * w * 0.36f + 0.07f, -0.08f, 0), c + V3(s * w * 0.36f + 0.07f, -0.08f, 0.6f), c + V3(s * w * 0.36f - 0.07f, -0.55f, 0), c + V3(0, 0.5f, 0), trim, trim);
            if (kind == 2) { Color p = C(r.Pick("#868c96", "#3f7a80", "#9a5a48", "#566c94")); g.Box(c + V3(0, 0.5f, dep), V3(w, 0.95f, 0.06f), p, 11); foreach (float s in new[] { -1f, 1f }) g.Box(c + V3(s * w / 2, 0.5f, dep / 2), V3(0.06f, 0.95f, dep), p, 7); g.Bar(c + V3(-w / 2, 1.03f, dep), c + V3(w / 2, 1.03f, dep), 0.09f, trim); }
            else
            {
                g.Bar(c + V3(-w / 2, 1.0f, dep - 0.04f), c + V3(w / 2, 1.0f, dep - 0.04f), 0.07f, Iron); if (floor <= 3) foreach (float s in new[] { -1f, 1f }) g.Bar(c + V3(s * (w / 2 - 0.03f), 1.0f, 0), c + V3(s * (w / 2 - 0.03f), 1.0f, dep), 0.06f, Iron);
                float gap = floor > 2 ? 0.4f : 0.24f; for (float x = -w / 2 + 0.05f; x <= w / 2; x += gap) g.Quad(c + V3(x - 0.022f, 0.08f, dep - 0.02f), c + V3(x + 0.022f, 0.08f, dep - 0.02f), c + V3(x + 0.022f, 1.0f, dep - 0.02f), c + V3(x - 0.022f, 1.0f, dep - 0.02f), Vector3.forward, Iron); if (floor <= 2) foreach (float s in new[] { -1f, 1f }) for (float z = 0.3f; z < dep - 0.1f; z += 0.3f) g.Quad(c + V3(s * (w / 2 - 0.01f), 0.08f, z - 0.02f), c + V3(s * (w / 2 - 0.01f), 0.08f, z + 0.02f), c + V3(s * (w / 2 - 0.01f), 1.0f, z + 0.02f), c + V3(s * (w / 2 - 0.01f), 1.0f, z - 0.02f), Vector3.right * s, Iron);
            }
            if (floor <= 3 && r.P(0.35f)) { var fl = C(r.Pick("#d8609a", "#b87ae0", "#f0c85a")); g.Box(c + V3(0, 0.92f, dep + 0.1f), V3(w - 0.2f, 0.2f, 0.2f), Wood, 0); for (float x = -w / 2 + 0.35f; x < w / 2 - 0.1f; x += 0.52f) g.Shrub(c + V3(x + r.F(-0.08f, 0.08f), r.F(1.02f, 1.14f), dep + 0.1f), r.F(0.15f, 0.27f), r.P(0.45f) ? fl : C("#5fa07a"), C("#24505a"), r, 4); }
            else if (r.P(0.2f)) { g.Bar(c + V3(-w / 2, 1.75f, dep), c + V3(w / 2, 1.75f, dep), 0.02f, Cream); for (float x = -w / 2 + 0.25f; x < w / 2 - 0.2f; x += 0.45f) g.Box(c + V3(x, 1.75f - 0.32f, dep), V3(0.36f, r.F(0.45f, 0.68f), 0.02f), C(r.Pick("#d8c3a8", "#b8424a", "#4a7fa6", "#d9a441", "#8f6fb0")), 11); }
        }
        static void FireEscape(float x, float gh, float fh, int floors, float w)
        {
            for (int f = 1; f < floors; f++)
            {
                float y = gh + (f - 1) * fh + 0.35f; g.Box(V3(x, y, 0.6f), V3(w, 0.06f, 1.1f), Iron, 0); g.Bar(V3(x - w / 2, y + 0.95f, 1.13f), V3(x + w / 2, y + 0.95f, 1.13f), 0.045f, Iron); if (f < 4) g.Bar(V3(x - w / 2, y + 0.5f, 1.13f), V3(x + w / 2, y + 0.5f, 1.13f), 0.03f, Iron); for (int k = 0; k <= 5; k++) { float u = x - w / 2 + w * k / 5; g.Quad(V3(u - 0.022f, y, 1.15f), V3(u + 0.022f, y, 1.15f), V3(u + 0.022f, y + 0.95f, 1.15f), V3(u - 0.022f, y + 0.95f, 1.15f), Vector3.forward, Iron); } foreach (float s in new[] { -1f, 1f }) g.Bar(V3(x + s * w / 2, y + 0.95f, 0), V3(x + s * w / 2, y + 0.95f, 1.13f), 0.04f, Iron);
                if (f < floors - 1) { float s = f % 2 == 0 ? 1 : -1; Vector3 a = V3(x - s * w * 0.38f, y, 0.85f), b = V3(x + s * w * 0.38f, y + fh, 0.85f); foreach (float o in new[] { -0.22f, 0.22f }) g.Bar(a + V3(0, 0, o), b + V3(0, 0, o), 0.05f, Iron); int st = f > 2 ? 5 : 9; for (int k = 1; k < st; k++) g.Box(Vector3.Lerp(a, b, k / (float)st), V3(0.2f, 0.03f, 0.44f), Iron, 13); }
            }
            foreach (float o in new[] { -0.2f, 0.2f }) g.Bar(V3(x + o, 2.6f, 1.0f), V3(x + o, gh + 0.4f, 1.0f), 0.04f, Iron); for (float y = 2.7f; y < gh + 0.3f; y += 0.3f) g.Bar(V3(x - 0.2f, y, 1.0f), V3(x + 0.2f, y, 1.0f), 0.03f, Iron);
        }
        static int roofSign; static readonly string[] ZSigns = { "#ffb03a", "#4fdcff", "#ff6a3a", "#6cffb0", "#ffe07a" }; static readonly string[] RoofWords = { "НІЧНА ПОШТА", "МІСТО", "РАДІО 106", "ЗОРЯ", "ТЕЛЕГРАФ", "МОЛОКО", "КУР'ЄР+", "КАШТАН", "НЕОН", "НІЧНА ЗМІНА", "ПРИЧАЛ", "АРКАДА", "КАНАЛ 7", "МАЯК" };
        static void RoofFront(float L, float y, Rnd r, int kind, bool mansard, Color roof)
        {
            if (mansard || L < 8.5f || r.F() > 0.34f || roofSign >= RoofWords.Length) return; string w = RoofWords[roofSign], c = ZSigns[roofSign++ % ZSigns.Length]; float h = Mathf.Min(1.7f, (L - 1.5f) * 0.727f / TextWidth(w)), tw = TextWidth(w) * h / 0.727f;
            for (float x = -tw / 2; x <= tw / 2 + 0.01f; x += tw / 6) { g.Bar(V3(x, y, -0.4f), V3(x, y + 1.0f + h, -0.4f), 0.07f, Iron); g.Bar(V3(x, y, -1.4f), V3(x, y + 0.8f + h * 0.7f, -0.45f), 0.05f, Iron); } foreach (float yy in new[] { 0.7f, 1.1f + h }) g.Bar(V3(-tw / 2, y + yy, -0.4f), V3(tw / 2, y + yy, -0.4f), 0.07f, Iron);
            Text(w, V3(0, y + 0.9f + h / 2, -0.28f), Vector3.left, h, c, 1.7f); g.SoftQuad(V3(0, y + 0.9f + h / 2, -0.5f), V3(tw * 0.62f, 0, 0), V3(0, h * 1.5f, 0), Hex(c, 1), 0.13f); g.Use(Mat.Prop);
        }
        static void RoofStuff(Vector2 mid, float y, Vector2[] foot, Rnd r, int kind, Color wall)
        {
            Vector2 front = ((foot[0] + foot[1]) / 2 - mid); Vector2 P(float k, float s) { var f = front; return mid + f * k + new Vector2(-f.y, f.x).normalized * s; } var gd = new Rnd(r.I(0, 9999));
            void ChimneyAt(Vector2 p) { var c = V3(p.x, y, p.y); float h = gd.F(1.6f, 2.6f); g.Box(c + Vector3.up * h / 2, V3(1.3f, h, 0.7f), Mul(C("#7a4a50"), 0.95f)); g.Box(c + Vector3.up * h, V3(1.5f, 0.16f, 0.9f), C("#9a7f8c"), 0); foreach (float o in new[] { -0.3f, 0.3f }) g.Cyl(c + V3(o, h, 0), c + V3(o, h + 0.45f, 0), 0.13f, 0.1f, 5, C("#9a5a48"), C("#6a3a3a")); }
            if (kind != 2) { ChimneyAt(P(0.2f, gd.F(-2.5f, 2.5f))); if (gd.P(0.5f)) ChimneyAt(P(-0.3f, gd.F(-3, 3))); }
            if (kind == 1 && gd.P(0.6f))
            {
                var p = P(0.35f, gd.F(-2, 2)); var c = V3(p.x, y, p.y); foreach (float a in new[] { -0.8f, 0.8f }) foreach (float b in new[] { -0.8f, 0.8f }) g.Bar(c + V3(a, 0, b), c + V3(a * 0.8f, 1.9f, b * 0.8f), 0.12f, Iron); g.Bar(c + V3(-0.8f, 0.2f, 0.8f), c + V3(0.7f, 1.8f, 0.7f), 0.06f, Iron); g.Box(c + Vector3.up * 1.9f, V3(2.3f, 0.12f, 2.3f), WoodD, 0);
                g.Lathe(new[] { V2(1.12f, 1.95f), V2(1.05f, 4.1f), V2(1.25f, 4.12f), V2(0.05f, 5.1f) }, 9, Wood, c); foreach (float h in new[] { 2.5f, 3.5f }) g.Lathe(new[] { V2(1.13f, h), V2(1.13f, h + 0.07f) }, 9, Iron, c);
            }
            if (gd.P(0.55f)) { var p = P(0.45f, gd.F(-3, 3)); var c = V3(p.x, y, p.y); float h = gd.F(2.5f, 4.5f); g.Cyl(c, c + Vector3.up * h, 0.035f, 4, Iron); for (int k = 0; k < 3; k++) g.Bar(c + V3(-0.7f + k * 0.1f, h - 0.2f - k * 0.3f, 0), c + V3(0.7f - k * 0.1f, h - 0.2f - k * 0.3f, 0), 0.03f, Iron); if (gd.P(0.4f)) { g.Ball(c + Vector3.up * h, Vector3.one * 0.12f, E("#ff4a3a"), E("#ff4a3a"), 6, 4); g.Use(Mat.Glow).Halo(c + Vector3.up * h, 1.2f, Hex("#ff4a3a", 1), 0.5f); g.Use(Mat.Solid); } }
            if (kind == 2) { var p = P(0, 0); g.Box(V3(p.x, y + 1.3f, p.y), V3(3.4f, 2.6f, 3), Mul(wall, 0.8f)); g.Box(V3(p.x, y + 2.65f, p.y), V3(3.8f, 0.14f, 3.4f), C("#4b4463"), 0); for (int k = 0; k < 3; k++) { var q = P(0.5f, -3 + k * 2.6f); g.Soft(V3(q.x, y + 0.45f, q.y), V3(1.2f, 0.9f, 1.0f), C("#6d6484"), 0.04f); } }
        }

        // Shops, doors and windows of the ground floor.
        static void GroundFloor(Vector2 a, Vector2 b, Vector2 n, float L, float gh, float seed, Rnd r, bool alley, (string[] walls, int min, int max, float residential) ds, Color wall, Color trim, float wide)
        {
            Vector2 d = (b - a) / L; Vector2 At2(float t) => a + d * t; var rot = Quaternion.LookRotation(V3(n.x, 0, n.y)); int nb = Mathf.Max(1, Mathf.RoundToInt(L / 3.7f)); float bw = L / nb; void In(float t) { var p = At2(t); g.Push(V3(p.x, 0, p.y), rot); }
            Color basec = Mul(wall, 0.8f); if (alley)
            {
                WallQ(a, b, 0, gh, 0, L / 2.6f, 0, 1, seed, 4, 2.6f, gh, 0.4f, 0, basec); In(L * r.F(0.3f, 0.7f)); g.Use(Mat.Prop); g.Box(V3(0, 1.1f, 0.03f), V3(1.1f, 2.2f, 0.1f), C("#5a2f3c"), 0); g.Box(V3(0, 2.3f, 0.1f), V3(1.3f, 0.12f, 0.34f), trim, 0); g.Ball(V3(0, 2.65f, 0.22f), V3(0.09f, 0.13f, 0.09f), Warm, Warm, 7, 5); g.Use(Mat.Glow).Halo(V3(0, 2.65f, 0.25f), 1.0f, Hex("#ffb048", 1), 0.45f); g.Pop(); Light(At2(L / 2) + n * 1.0f, "#ffb04a", 6.5f, 1.1f, n);
                g.Use(Mat.Small); for (int k = 0; k < L / 4; k++) { In(r.F(0.8f, L - 0.8f)); if (r.P(0.6f)) Poster(V3(0, r.F(1.3f, 1.8f), 0), Vector3.forward, r); else { g.Bar(V3(0, 0.2f, 0.1f), V3(0, gh, 0.1f), 0.1f, IronL); g.Soft(V3(0, 1.5f, 0.14f), V3(0.45f, 0.65f, 0.22f), C("#4f5a78"), 0.03f); } g.Pop(); }
                return;
            }
            int door = L > 6.5f ? r.I(0, nb) : -1; bool quiet = wide < 20;
            for (int i = 0; i < nb;)
            {
                if (i == door)
                {   // house entrance
                    WallQ(At2(i * bw), At2((i + 1) * bw), 0, gh, 0, 1, 0, 1, seed + i, 3, bw, gh, 0, 3, basec); In((i + 0.5f) * bw); g.Use(Mat.Prop); g.Box(V3(0, K + 0.08f, 0.35f), V3(2.0f, 0.16f, 0.7f), Stone); foreach (float s in new[] { -1f, 1f }) { g.Soft(V3(s * 1.15f, 1.75f, 0.1f), V3(0.24f, 3.2f, 0.26f), trim, 0.04f); g.Lathe(new[] { V2(0.07f, 2.2f), V2(0.12f, 2.5f), V2(0.02f, 2.62f) }, 6, Warm, V3(s * 1.45f, 0, 0.28f)); g.Bar(V3(s * 1.45f, 2.65f, 0), V3(s * 1.45f, 2.65f, 0.3f), 0.05f, Iron); g.Use(Mat.Glow).Halo(V3(s * 1.45f, 2.4f, 0.3f), 0.8f, Hex("#ffb048", 1), 0.45f); g.Use(Mat.Prop); }
                    g.Panel(V3(-1.4f, 3.35f, 0.02f), V3(1.4f, 3.35f, 0.02f), V3(1.2f, 3.2f, 1.0f), V3(-1.2f, 3.2f, 1.0f), V3(0, 2, 0), Mul(trim, 0.9f), trim); g.Box(V3(0, 3.38f, 0.45f), V3(2.7f, 0.14f, 0.95f), trim, 0); g.Pop(); Light(At2((i + 0.5f) * bw) + n * 1.0f, "#ffbd5e", 5, 0.8f, n); i++; continue;
                }
                int run = 1; while (i + run < nb && i + run != door && run < 3 && r.P(0.62f)) run++; float t0 = i * bw, gw = run * bw;
                if (quiet && r.P(ds.residential))
                {   // flats on the ground floor
                    WallQ(At2(t0), At2(t0 + gw), 0, gh, 0, run, 0, 1, seed + i, 1, bw, gh, 0.55f, 0, basec); In(t0 + gw / 2); g.Use(Mat.Prop); g.Box(V3(0, 0.35f, 0.05f), V3(gw, 0.7f, 0.14f), Mul(trim, 0.7f), 4); if (r.P(0.5f)) for (float x = -gw / 2 + 0.6f; x < gw / 2 - 0.4f; x += 0.9f) g.Shrub(V3(x + r.F(-0.2f, 0.2f), r.F(0.3f, 0.5f), r.F(0.28f, 0.42f)), r.F(0.28f, 0.52f), C("#4f8a6e"), C("#1f3f46"), r, 12); g.Pop(); i += run; continue;
                }
                var shop = Shops[shopNext++ * 7 % Shops.Length]; bool closed = quiet && r.P(0.22f); var zone = ZoneAt(a); string nc = zone.neon[shop.Item2 % zone.neon.Length]; if (shop.Item3 == 1 && !zone.pink) shop.Item3 = 0; Color panel = C(r.Pick("#4c2c30", "#28464f", "#583628", "#2a3850", "#3a3d46", "#2c473c")); int sdoor = r.I(0, run);
                for (int k = 0; k < run; k++) WallQ(At2(t0 + k * bw), At2(t0 + (k + 1) * bw), 0, gh, 0, 1, 0, 1, seed + i + (closed ? k : 0) * 3, 3, bw, gh, shop.Item3, closed && k != sdoor ? 2 : k == sdoor && run > 1 ? 1 : 0, panel);
                In(t0 + gw / 2); g.Use(Mat.Prop); foreach (float s in new[] { -1f, 1f }) { g.Soft(V3(s * (gw / 2 - 0.14f), gh / 2, 0.08f), V3(0.3f, gh, 0.28f), Mul(panel, 1.2f), 0.04f); g.Soft(V3(s * (gw / 2 - 0.14f), 0.3f, 0.1f), V3(0.38f, 0.6f, 0.36f), Mul(panel, 0.8f), 0.04f); }
                float fh2 = 0.44f, tw = TextWidth(shop.Item1); fh2 = Mathf.Min(fh2, (gw - 0.8f) * 0.727f / tw); g.Soft(V3(0, gh - 0.52f, 0.16f), V3(gw - 0.36f, 0.78f, 0.2f), C("#1d1a2c"), 0.05f);
                Text(shop.Item1, V3(0, gh - 0.52f, 0.30f), Vector3.left, fh2, nc, closed ? 0.7f : 1.75f); if (!closed) g.SoftQuad(V3(0, gh - 0.52f, 0.32f), V3(gw * 0.55f, 0, 0), V3(0, 0.9f, 0), Hex(nc, 1), 0.10f); g.Use(Mat.Prop);
                if (!closed && r.P(0.55f)) { var aw = Awn[shop.Item4]; Awning(V3(-gw / 2 + 0.2f, gh - 1.0f, 0.1f), V3(gw / 2 - 0.2f, gh - 1.0f, 0.1f), Vector3.forward, 1.25f, 0.42f, aw[0], aw[1]); }
                if (!closed && r.P(0.38f))
                {   // blade sign over the pavement
                    float x = (r.P(0.5f) ? 1 : -1) * (gw / 2 - 0.1f), h = 0.36f; string w = shop.Item1.Split(' ')[0]; if (w.Length > 7) w = w.Substring(0, 0); if (w.Length > 0) { float bh = w.Length * h * 1.32f + 0.4f, y = gh + 0.5f; g.Soft(V3(x, y + bh / 2, 0.75f), V3(0.16f, bh, 0.7f), C("#1d1a2c"), 0.05f); g.Bar(V3(x, y + 0.3f, 0), V3(x, y + 0.3f, 0.5f), 0.06f, Iron); g.Bar(V3(x, y + bh - 0.3f, 0), V3(x, y + bh - 0.3f, 0.5f), 0.06f, Iron); foreach (float z in new[] { 0.42f, 1.08f }) g.Bar(V3(x, y + 0.08f, z), V3(x, y + bh - 0.08f, z), 0.045f, Mul(E(nc), 0.9f)); TextV(w, V3(x + 0.1f, y + bh - 0.2f, 0.75f), Vector3.forward, h, nc, 1.6f); TextV(w, V3(x - 0.1f, y + bh - 0.2f, 0.75f), Vector3.back, h, nc, 1.6f); g.Halo(V3(x, y + bh / 2, 0.75f), 1.7f, Hex(nc, 1), 0.22f); }
                }
                if (shop.Item1 == "АПТЕКА") { float x = gw / 2 - 0.3f; g.Use(Mat.Prop); foreach (var s in new[] { V3(0.12f, 0.95f, 0.32f), V3(0.12f, 0.32f, 0.95f) }) g.Box(V3(x, gh + 1.0f, 0.75f), s, E("#58ff9a"), 0); g.Use(Mat.Glow).Halo(V3(x, gh + 1.0f, 0.75f), 1.6f, Hex("#58ff9a", 1), 0.4f); }
                g.Pop(); string spill = shop.Item3 switch { 1 => "#ff7ab0", 2 => "#6fd8ff", 3 => "#7dffb0", _ => "#ffbd5e" };
                if (!closed) for (int k = 0; k < run; k++) Light(At2(t0 + (k + 0.5f) * bw) + n * 0.7f, spill, 5.5f, 1.35f, n); Light(At2(t0 + gw / 2) + n * 1.2f, nc, 7.5f, closed ? 0.3f : 0.75f, n); i += run;
            }
        }

        // Houses along a line, faces to the right of a->b. ends: widths already taken by corner houses.
        static void Row(Vector2 a, Vector2 b, float depth, Rnd r, float skip0 = 0, float skip1 = 0)
        {
            Vector2 d = (b - a).normalized, inn = new Vector2(-d.y, d.x); float L = (b - a).magnitude - skip0 - skip1; if (L < 2) return; int n = Mathf.Max(1, Mathf.RoundToInt(L / 11.5f)); var w = new float[n]; float sum = 0; for (int i = 0; i < n; i++) sum += w[i] = r.F(0.75f, 1.3f); float t = skip0; int last = 0;
            for (int i = 0; i < n; i++)
            {
                float wi = w[i] / sum * L; Vector2 p = a + d * t, q = p + d * wi; t += wi; var ds = District((p + q) / 2); int f; do f = r.I(ds.min, ds.max + 1); while (f == last && ds.max > ds.min); last = f;
                Building(new[] { p, q, q + inn * depth, p + inn * depth }, 1, f, r, ds, false);
            }
        }
        // Closed block: chamfered corner houses, rows between them. poly counter-clockwise.
        static void Block(Vector2[] poly, Rnd r, float depth = 10)
        {
            int n = poly.Length; var wa = new float[n]; for (int i = 0; i < n; i++) { float l = (poly[(i + 1) % n] - poly[i]).magnitude; wa[i] = l < 21 ? l / 2 : Mathf.Min(10.5f, l * 0.36f); }
            for (int i = 0; i < n; i++)
            {
                Vector2 p = poly[i], prev = poly[(i + n - 1) % n], next = poly[(i + 1) % n], d1 = (p - prev).normalized, d2 = (next - p).normalized; float w0 = wa[(i + n - 1) % n], w1 = wa[i]; var ds = District(p);
                Building(new[] { p - d1 * w0, p - d1 * Cut, p + d2 * Cut, p + d2 * w1, p - d1 * w0 + d2 * w1 }, 3, r.I(ds.min, ds.max + 1), r, ds, true); Row(p, next, depth, r, w1, w1);
            }
            var inn = Inset(poly, Mathf.Min(depth, 6)); var c = Mean(poly); g.World(Mat.Solid, V3(c.x, 0, c.y)); Cap(inn, 9, C("#241f38"));
        }
    }
}

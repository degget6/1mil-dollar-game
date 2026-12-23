using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 3, the city of the future: plan, light and towers. x east, z north, -150..150.
    // A round plaza with the glowing core stands at 0,0, a ring road with a monorail runs round it (radius 47..63) and eight districts lie outside:
    // headquarters (north), neon street (south), roof garden (west), landing pad (east), drone depot, charging station, noodle market, living quarter in the corners.
    public static partial class CityGenerator
    {
        const float RingR = 55; // monorail
        static readonly Zone
            CCore = new() { walls = new[] { "#3c4a78", "#34508a", "#4a4684" }, neon = new[] { "#38d8ff", "#7ab8ff", "#38d8ff", "#b06aff" }, slab = "#333b5c", lamp = "#7fd4ff" },
            CHq = new() { walls = new[] { "#4a3a78", "#5a3a72", "#3c3a7c" }, neon = new[] { "#ff4fc8", "#c07aff", "#ff4fc8", "#7ab8ff" }, slab = "#3a365e", lamp = "#d49aff" },
            CNeon = new() { walls = new[] { "#5a3270", "#3a3a80", "#6a305e", "#2c4a7c" }, neon = new[] { "#ff3fb0", "#38e0ff", "#a86aff", "#ffc04a" }, slab = "#38325a", lamp = "#ff8ad8" },
            CGreen = new() { walls = new[] { "#2a5a68", "#34607c", "#2f5270" }, neon = new[] { "#4affc0", "#38d8ff", "#a8ff8a", "#7ab8ff" }, slab = "#31465a", lamp = "#8affd8" },
            CPad = new() { walls = new[] { "#3a5880", "#466288", "#34487a" }, neon = new[] { "#5ab8ff", "#ffb04a", "#d8f0ff", "#38d8ff" }, slab = "#364662", lamp = "#a8d8ff" },
            CDrone = new() { walls = new[] { "#4c5472", "#5a5670", "#3c5078" }, neon = new[] { "#ffc04a", "#38d8ff", "#ff7a4a", "#7ab8ff" }, slab = "#3a4058", lamp = "#ffd08a" },
            CCharge = new() { walls = new[] { "#2c5872", "#3a5a6c", "#2f4a78" }, neon = new[] { "#5affa0", "#38e0ff", "#b8ff5a", "#38d8ff" }, slab = "#30425a", lamp = "#90ffd0" },
            CNoodle = new() { walls = new[] { "#6a3a5c", "#70404c", "#503a74" }, neon = new[] { "#ff7a4a", "#ff4f9a", "#ffc04a", "#38e0ff" }, slab = "#413852", lamp = "#ffb07a" },
            CHome = new() { walls = new[] { "#4a4488", "#3a4c86", "#5c4280" }, neon = new[] { "#b07aff", "#38d8ff", "#ff6ac0", "#7ab8ff" }, slab = "#383a60", lamp = "#b8a8ff" };
        static Zone CyZone(Vector2 p)
        {
            if (p.magnitude < 64) return CCore; if (Mathf.Abs(p.x) < 60) return p.y > 0 ? CHq : CNeon; if (Mathf.Abs(p.y) < 60) return p.x < 0 ? CGreen : CPad;
            return p.x > 0 ? p.y > 0 ? CDrone : CCharge : p.y > 0 ? CHome : CNoodle;
        }

        static Level CyberLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -20), build = CyberCity, zone = CyZone, doorFrame = CyDoorFrame, doorLeaf = CyDoorLeaf, doorLight = "#ffc04a", doorLight2 = "#ff3a4a", district = p => (CyZone(p).walls, 3, 4, 0), minPlaces = 38,
            places = new[] { V2(0, 27), V2(27, 0), V2(-27, 0), V2(47, 47), V2(-47, 47), V2(47, -47), V2(-47, -47), V2(-22, 82), V2(22, 82), V2(0, 106), V2(-45, 118), V2(45, 118), V2(0, -78), V2(0, -104), V2(-32, -100), V2(32, -100), V2(-78, 0), V2(-104, 20), V2(-104, -20), V2(-80, -46), V2(-122, -46), V2(78, 0), V2(80, 45), V2(122, 28), V2(100, -14), V2(100, -45),
                V2(74, 74), V2(100, 74), V2(74, 100), V2(100, 104), V2(126, 104), V2(76, 128), V2(126, 129), V2(74, -74), V2(100, -76), V2(126, -74), V2(74, -98), V2(102, -100), V2(126, -100), V2(102, -128), V2(-74, -74), V2(-78, -92), V2(-100, -100), V2(-126, -102), V2(-76, -128), V2(-126, -128), V2(-100, 81), V2(-84, 118), V2(-100, 118), V2(138, 60), V2(-138, 60), V2(-138, -60), V2(138, -60), V2(-60, -138), V2(60, -138) },
            materials = m => { m[Mat.Facade] = Material_("City3 Facade", "Night/CyberFacade"); m[Mat.Ground] = Material_("City3 Ground", "Night/CyberGround"); m[Mat.Skyline] = Material_("City3 Skyline", "Night/CyberSkyline"); },
            mood = l =>
            {
                l.sky = Material_("City3 Sky", "Night/CyberSky"); l.fog = C("#34357a"); l.fogStart = 34; l.fogEnd = 290; l.ambientSky = C("#6a80d0"); l.ambientSide = C("#6266a8"); l.ambientGround = C("#464272"); l.moon.color = C("#8fb8ff"); l.moon.intensity = 0.95f;
            }
        };

        static void CyberCity()
        {
            CyPlan(); GroundMeshes(); foreach (var b in cyBlocks) b(); CyEdge(); CySkyline();
            ShopHouse(0, V2(131, 0), 270); ShopHouse(1, V2(0, -131), 0); ShopHouse(2, V2(-131, 0), 90);
            CyCore(); CyRing(); CyHeadquarters(); CyNeonStreet(); CyGarden(); CyLanding(); CyDepot(); CyCharging(); CyMarket(); CyLiving(); CyStreets();
        }

        static readonly List<System.Action> cyBlocks = new();
        // block of towers. stamps now, is drawn after the ground
        static void CyBlock(float x0, float z0, float x1, float z1, int seed, float up = 1) { StampPoly(RectP(x0, z0, x1, z1), CityMap.Blocked | CityMap.Tall); cyBlocks.Add(() => CyLots(x0, z0, x1, z1, new Rnd(seed), up)); }
        static void CyPave(float x0, float z0, float x1, float z1, float type = 1) => Up(RectP(x0, z0, x1, z1), C(CyZone(V2((x0 + x1) / 2, (z0 + z1) / 2)).slab), type);
        static Vector2 Pol(float yaw, float r) => Dir(yaw) * r;

        static void CyPlan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear(); cyBlocks.Clear();
            CyPave(-144, -144, -141, 144); CyPave(141, -144, 144, 144); CyPave(-141, -144, 141, -141); CyPave(-141, 141, -57, 144); CyPave(57, 141, 141, 144);
            Up(Oval(Vector2.zero, 46, 46, 72), C(CCore.slab), 2);
            foreach (float sx in new[] { 1f, -1f }) foreach (float sz in new[] { 1f, -1f })
            {   // little squares between the ring road and the corner districts; the fan starts in the far corner
                var p = new List<Vector2> { V2(60, 60) }; for (int k = 0; k <= 10; k++) p.Add(Pol(Mathf.Lerp(20.4f, 69.6f, k / 10f), 64)); for (int k = 0; k < p.Count; k++) p[k] = Vector2.Scale(p[k], V2(sx, sz)); if (sx * sz < 0) { p.Reverse(); p.Insert(0, p[^1]); p.RemoveAt(p.Count - 1); }
                Up(p.ToArray(), C("#363c5e"));
            }
            CyPave(-57, 64, 57, 144); CyPave(-57, -135, 57, -64); CyPave(-135, -57, -64, 57); CyPave(64, -57, 135, 57);
            foreach (float sx in new[] { 1f, -1f }) foreach (float sz in new[] { 1f, -1f }) CyPave(Mathf.Min(sx * 63, sx * 135), Mathf.Min(sz * 63, sz * 135), Mathf.Max(sx * 63, sx * 135), Mathf.Max(sz * 63, sz * 135));
            // server halls round the core: low, so that the core shows from everywhere
            for (int q = 0; q < 4; q++) for (int k = 0; k < 3; k++)
            {
                float a = q * 90 + 45 + (k - 1) * 15; int seed = 40 + q * 3 + k; var w = new[] { Pol(a - 7.5f, 34), Pol(a + 7.5f, 34), Pol(a + 7.5f, 42.5f), Pol(a - 7.5f, 42.5f) }; int side = k; // counter-clockwise: inner wall, side, outer wall, side
                StampPoly(w, CityMap.Blocked | CityMap.Tall); cyBlocks.Add(() => CyTower(w, 0b0101 | (side == 0 ? 0b1000 : 0) | (side == 2 ? 0b0010 : 0), new Rnd(seed), 0, 2));
            }
            CyBlock(-54, 68, -34, 110, 101); CyBlock(34, 68, 54, 110, 102); // headquarters square
            CyBlock(-54, -96, -11, -67, 103, 0.8f); CyBlock(11, -96, 54, -67, 104, 0.8f); CyBlock(-54, -132, -11, -104, 105, 0.8f); CyBlock(11, -132, 54, -104, 106, 0.8f);
            CyBlock(-132, 36, -104, 54, 107); CyBlock(-96, 36, -67, 54, 108); CyBlock(67, -54, 96, -36, 109); CyBlock(104, -54, 132, -36, 110);
            CyBlock(106, 66, 132, 94, 111); CyBlock(66, -132, 94, -106, 112); CyBlock(-132, -94, -106, -66, 113);
            CyBlock(-132, 66, -104, 96, 114, 1.3f); CyBlock(-96, 66, -66, 96, 115, 1.3f); CyBlock(-132, 104, -104, 132, 116, 1.3f);
            StampPoly(RectP(-34, 120, 34, 150), CityMap.Blocked | CityMap.Tall);
            foreach (float s in new[] { -1f, 1f }) { map.Stamp(V2(0, s * 147), V2(300, 6), 0, 3); map.Stamp(V2(s * 147, 0), V2(6, 300), 0, 3); }
        }

        // --- towers
        static void CyLots(float x0, float z0, float x1, float z1, Rnd r, float up)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / 15)), nz = z1 - z0 > 23 ? Mathf.RoundToInt((z1 - z0) / 15) : 1;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) CyTower(RectP(Mathf.Lerp(x0, x1, i / (float)nx), Mathf.Lerp(z0, z1, j / (float)nz), Mathf.Lerp(x0, x1, (i + 1f) / nx), Mathf.Lerp(z0, z1, (j + 1f) / nz)), (j == 0 ? 1 : 0) | (i == nx - 1 ? 2 : 0) | (j == nz - 1 ? 4 : 0) | (i == 0 ? 8 : 0), r, up, 0);
        }
        static void CyRow(Vector2 a, Vector2 b, Rnd r) { Vector2 d = (b - a).normalized, inn = new Vector2(-d.y, d.x) * 12; float L = (b - a).magnitude; int n = Mathf.RoundToInt(L / 14); for (int i = 0; i < n; i++) { Vector2 p = a + d * L * i / n, q = a + d * L * (i + 1) / n; CyTower(new[] { p, q, q + inn, p + inn }, 1, r, 1.2f, 0); } }
        static void CyEdge() { var r = new Rnd(131); CyRow(V2(-156, 144), V2(-34, 144), r); CyRow(V2(34, 144), V2(156, 144), r); CyRow(V2(144, 144), V2(144, -144), r); CyRow(V2(156, -144), V2(-156, -144), r); CyRow(V2(-144, -144), V2(-144, 144), r); }

        static void CyUpper(Vector2[] p, float y0, float y1, Color c, float seed, float haze)
        {   // tower walls of light. Not solid for the camera and without shadows: they start above the street
            g.Use(Mat.Skyline); var m = Mean(p);
            for (int e = 0; e < p.Length; e++)
            {
                Vector2 a = p[e], b = p[(e + 1) % p.Length], d = (b - a).normalized; float L = (b - a).magnitude; var n = V3(d.y, 0, -d.x);
                int i = g.V(V3(a.x, y0, a.y), n, c, new Vector4(e * 40, 0, seed, haze)); g.V(V3(a.x, y1, a.y), n, c, new Vector4(e * 40, y1 - y0, seed, haze)); g.V(V3(b.x, y1, b.y), n, c, new Vector4(e * 40 + L, y1 - y0, seed, haze)); g.V(V3(b.x, y0, b.y), n, c, new Vector4(e * 40 + L, 0, seed, haze)); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3);
            }
            int o = g.V(V3(p[0].x, y1, p[0].y), Vector3.up, c, new Vector4(0, -1, seed, haze)); for (int k = 1; k < p.Length; k++) { g.V(V3(p[k].x, y1, p[k].y), Vector3.up, c, new Vector4(0, -1, seed, haze)); if (k > 1) g.T(o, o + k - 1, o + k); }
        }
        
        // q counter-clockwise, open = bit per edge that looks at a street. The lower part is a solid house with shops, the upper part a set-back tower.
        static void CyTower(Vector2[] q, int open, Rnd r, float up, int low)
        {
            var mid = Mean(q); var z = CyZone(mid); float gh = 5.2f, fh = 3.4f; int fl = low > 0 ? low : r.I(2, 5); float top = gh + fl * fh, seed = Mathf.Floor(r.F(1, 90)) + 0.37f; int kind = r.Pick(0, 0, 1, 2, 2); Color wall = Mul(C(r.Pick(z.walls)), r.F(0.8f, 1.1f)), dark = Mul(wall, 0.45f); string neon = r.Pick(z.neon);
            g.World(Mat.Facade, V3(mid.x, 0, mid.y)); heights.Stamp(q, Mathf.Min(top, 13));
            for (int e = 0; e < q.Length; e++)
            {
                Vector2 a = q[e], b = q[(e + 1) % q.Length], d = (b - a).normalized, n = new Vector2(d.y, -d.x); float L = (b - a).magnitude; int nx = Mathf.Max(1, Mathf.RoundToInt(L / 3)); if ((open >> e & 1) == 0) { WallQ(a, b, 0, top, 0, nx, 0, fl + 1, seed, 4, L / nx, fh, 0, 0, Mul(wall, 0.7f)); continue; }
                WallQ(a, b, gh, top, 0, nx, 1, 1 + fl, seed + e * 7, kind, L / nx, fh, r.F(0.34f, 0.55f), 0, wall); CyShops(a, b, n, L, gh, z, r, Mul(wall, 0.8f), seed + e * 7);
                g.Use(Mat.Solid); g.Push(V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2), Quaternion.LookRotation(V3(n.x, 0, n.y)));
                g.Box(V3(0, gh + 0.05f, 0.25f), V3(L + 0.1f, 0.4f, 0.7f), dark, 4); g.Box(V3(0, gh - 0.02f, 0.62f), V3(L - 0.3f, 0.09f, 0.05f), Mul(E(neon), 0.9f), 0); g.Box(V3(0, top + 0.3f, 0.05f), V3(L + 0.2f, 0.9f, 0.5f), dark, 0);
                foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (L / 2 - 0.3f), (gh + top) / 2, 0.12f), V3(0.6f, top - gh, 0.34f), Mul(wall, 0.75f), 5); if (r.P(0.5f)) foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (L / 2 - 0.3f), (gh + top) / 2 + 0.2f, 0.31f), V3(0.09f, top - gh - 0.8f, 0.05f), E(neon), 0);
                if (r.P(0.35f)) g.Box(V3(0, top + 0.32f, 0.33f), V3(L - 0.8f, 0.09f, 0.05f), E(neon), 0);
                if (L > 8 && low == 0 && r.P(0.42f)) { float w = Mathf.Min(L - 2.4f, r.F(6, 9)), h = Mathf.Min(top - gh - 1.4f, w * 0.62f); CyScreen(V3(r.F(-0.5f, 0.5f) * (L - w - 1.6f), gh + 0.7f + h / 2, 0.3f), w, h, r); }
                else { CyDetails(L, gh, top, fh, fl, wall, r); if (L > 7 && r.P(0.55f)) CyBlade(V3((r.P(0.5f) ? 1 : -1) * (L / 2 - 1.2f), gh + 0.55f, 0), top - gh - 0.6f, r.Pick(CyBladeWords), r.Pick(z.neon)); }
                g.Pop();
            }
            g.Use(Mat.Solid); Cap(q, top + 0.1f, C("#1c2040"));
            {   // roof machines
                int k = r.I(1, 4); for (int i = 0; i < k; i++) { var p = mid + V2(r.F(-3, 3), r.F(-3, 3)); g.Box(V3(p.x, top + 0.8f, p.y), V3(r.F(1.4f, 3), r.F(1.2f, 2.2f), r.F(1.4f, 3)), Mul(wall, 0.6f)); }
                if (up == 0) { g.Bar(V3(mid.x, top, mid.y), V3(mid.x, top + 5, mid.y), 0.12f, Iron); g.Ball(V3(mid.x, top + 5, mid.y), Vector3.one * 0.16f, E(neon), E(neon), 6, 4); g.Use(Mat.Glow).Halo(V3(mid.x, top + 5, mid.y), 1.8f, Hex(neon, 1), 0.5f); return; }
            }
            float ss = Mathf.Floor(r.F(1, 200)), y1 = top + r.F(16, 60) * up; Color uc = Mul(wall, 0.9f); var t = Inset(q, r.F(1.2f, 2.4f)); if (r.P(0.45f)) { float ym = Mathf.Lerp(top, y1, r.F(0.4f, 0.7f)); CyUpper(t, top, ym, uc, ss, 0); t = Inset(t, r.F(1, 2)); CyUpper(t, ym, y1, uc, ss, 0); } else CyUpper(t, top, y1, uc, ss, 0);
            g.Use(Mat.Solid); if (r.P(0.4f)) { float h = r.F(4, 10); g.Bar(V3(mid.x, y1, mid.y), V3(mid.x, y1 + h, mid.y), 0.22f, Iron); g.Use(Mat.Glow).Halo(V3(mid.x, y1 + h, mid.y), 3.4f, Hex("#ff4a5a", 1), 0.5f); }
        }

        static readonly string[] CyNames = { "ОНОВЛЕННЯ 24/7", "ЛОКШИНА 3.0", "РЕМОНТ ЕМОЦІЙ", "КАВА І ОЛИВА", "ПАРОЛІ НА ВАГУ", "ХМАРА В ОРЕНДУ", "БОЛТИ ТА ГАЙКИ", "САЛОН АНТЕН", "ПРОКАТ ДРОНІВ", "ПІКСЕЛЬ", "СОН ОНЛАЙН", "ЧІПИ ТА ЧИПСИ", "ВЧОРАШНІ НОВИНИ", "КАБЕЛЬ І СИН", "ДРОТИ ТА ЗАЧІСКИ", "БАТАРЕЙКА БАР", "ЗАПАСНІ РУКИ", "МАСЛО МАСЛЯНЕ", "ЛАГОДИМО ВІ-ФІ",
            "АНТИВІРУС ВІД НЕЖИТЮ", "ГОЛОГРАМИ", "ОБІД У КАПСУЛІ", "СТОМАТОЛОГ ШЕСТЕРЕНЬ", "ЗНИЖКИ З МАЙБУТНЬОГО", "ПЕРЕЗАВАНТАЖЕННЯ", "КНОПКИ", "БОРЩ У ПОРОШКУ", "ДРУЗІ НА ГОДИНУ" };
        static readonly string[] CyBladeWords = { "ЛОКШИНА", "РОБОТИ", "НЕОН", "ОЛИВА", "ДРОНИ", "СОН", "КАВА", "ЧІПИ", "РЕМОНТ", "ОБІД", "24/7", "ХМАРА" };
        static readonly string[] CyLight = { "#38c8ff", "#ff4fb8", "#ffa850", "#9a6aff", "#4affb0" }; // same order as Tint() in CyberFacade.hlsl

        static void CyShops(Vector2 a, Vector2 b, Vector2 n, float L, float gh, Zone z, Rnd r, Color wall, float seed)
        {
            Vector2 d = (b - a) / L; var rot = Quaternion.LookRotation(V3(n.x, 0, n.y)); int nb = Mathf.Max(1, Mathf.RoundToInt(L / 4)); float bw = L / nb; Vector2 P(float t) => a + d * t;
            for (int i = 0; i < nb;)
            {
                int run = Mathf.Min(nb - i, r.I(2, 4)); float t0 = i * bw, w = run * bw; var c = P(t0 + w / 2);
                if (r.P(0.2f) || w < 5)
                {   // blind wall: a service door, pipes, a strip lamp
                    WallQ(P(t0), P(t0 + w), 0, gh, 0, run * 2, 0, 1, seed + i, 4, bw / 2, gh, 0, 0, wall); g.Use(Mat.Prop); g.Push(V3(c.x, 0, c.y), rot); g.Box(V3(0, 1.35f, 0.05f), V3(1.7f, 2.7f, 0.12f), Mul(wall, 0.55f)); g.Box(V3(0, 1.35f, 0.12f), V3(0.05f, 2.5f, 0.02f), C("#0c0e1c"), 0); g.Box(V3(0, 2.95f, 0.14f), V3(1.9f, 0.12f, 0.16f), E(z.lamp), 0);
                    foreach (float x in new[] { -w / 2 + 0.7f, w / 2 - 0.7f }) g.Cyl(V3(x, 0.1f, 0.22f), V3(x, gh, 0.22f), 0.14f, 6, Mul(wall, 1.3f), false); g.Pop(); Light(c + n, z.lamp, 6, 0.9f, n); i += run; continue;
                }
                int tint = r.P(0.45f) ? 0 : r.I(0, 5), door = r.I(0, run); bool shut = r.P(0.14f); for (int k = 0; k < run; k++) WallQ(P(t0 + k * bw), P(t0 + (k + 1) * bw), 0, gh, 0, 1, 0, 1, seed + i + k, 3, bw, gh, tint, shut ? 2 : k == door ? 1 : 0, wall);
                string word = CyNames[shopNext++ * 5 % CyNames.Length], nc = r.Pick(z.neon); g.Use(Mat.Prop); g.Push(V3(c.x, 0, c.y), rot); foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (w / 2 - 0.15f), gh / 2, 0.12f), V3(0.36f, gh, 0.3f), Mul(wall, 0.7f), 5);
                float h = Mathf.Min(0.62f, (w - 1.1f) * 0.727f / TextWidth(word)); g.Box(V3(0, 4.32f, 0.2f), V3(w - 0.5f, 1.05f, 0.28f), C("#0f1226"), 0); foreach (float y in new[] { 3.82f, 4.82f }) g.Box(V3(0, y, 0.35f), V3(w - 0.6f, 0.05f, 0.05f), Mul(E(nc), 0.8f), 0);
                Text(word, V3(0, 4.32f, 0.38f), Vector3.left, h, nc, shut ? 0.7f : 1.75f); if (!shut) g.SoftQuad(V3(0, 4.32f, 0.42f), V3(w * 0.55f, 0, 0), V3(0, 1.1f, 0), Hex(nc, 1), 0.11f); g.Pop();
                if (!shut) for (int k = 0; k < run; k++) Light(P(t0 + (k + 0.5f) * bw) + n * 0.7f, CyLight[tint], 6, 1.15f, n); Light(c + n * 1.4f, nc, 8, 0.7f, n); i += run;
            }
        }
        static void CyBlade(Vector3 at, float room, string w, string col)
        {   // upright sign on the wall
            float h = Mathf.Min(0.85f, (room - 0.5f) / (w.Length * 1.32f)), len = w.Length * h * 1.32f + 0.4f, y = at.y + len / 2; if (h < 0.4f) return; g.Use(Mat.Prop); g.Box(V3(at.x, y, 0.75f), V3(0.2f, len, h * 1.5f), C("#0f1226"), 0); foreach (float s in new[] { -1f, 1f }) g.Box(V3(at.x, y, 0.75f + s * h * 0.78f), V3(0.24f, len, 0.06f), E(col), 0);
            g.Bar(V3(at.x, at.y + 0.4f, 0), V3(at.x, at.y + 0.4f, 0.4f), 0.1f, Iron); g.Bar(V3(at.x, at.y + len - 0.4f, 0), V3(at.x, at.y + len - 0.4f, 0.4f), 0.1f, Iron); TextV(w, V3(at.x + 0.13f, at.y + len - 0.2f, 0.75f), Vector3.forward, h, col, 1.7f); TextV(w, V3(at.x - 0.13f, at.y + len - 0.2f, 0.75f), Vector3.back, h, col, 1.7f); g.Halo(V3(at.x, y, 0.75f), len * 0.6f, Hex(col, 1), 0.16f); g.Use(Mat.Solid);
        }
        static void CyDetails(float L, float gh, float top, float fh, int fl, Color wall, Rnd r)
        {   // cooling boxes, wall pipes, cables
            g.Use(Mat.Prop); for (int k = 0; k < L / 4; k++) { float x = r.F(-L / 2 + 1.2f, L / 2 - 1.2f), y = gh + r.I(0, fl) * fh + 0.35f; g.Box(V3(x, y + 0.35f, 0.35f), V3(1.1f, 0.75f, 0.6f), Mul(C("#8088a8"), r.F(0.6f, 0.9f)), 4); g.Disc(V3(x, y + 0.35f, 0.66f), Vector3.forward, 0.28f, 8, C("#1c2038")); }
            if (r.P(0.6f)) { float y = gh + r.F(0.5f, 0.9f); foreach (float o in new[] { 0f, 0.34f }) g.Cyl(V3(-L / 2 + 0.6f, y + o, 0.42f), V3(L / 2 - 0.6f, y + o, 0.42f), 0.13f, 6, Mul(o == 0 ? C("#7a5a9a") : C("#4a7a9a"), 0.9f), true, true); }
            if (r.P(0.5f)) { float x = r.F(-0.3f, 0.3f) * L; g.Cyl(V3(x, gh, 0.3f), V3(x, top, 0.3f), 0.2f, 7, Mul(wall, 1.25f), false); for (float y = gh + 1; y < top; y += 2.4f) g.Cyl(V3(x, y, 0.3f), V3(x, y + 0.2f, 0.3f), 0.27f, 7, Mul(wall, 0.7f)); }
        }
        static readonly (string, string, string, string, int)[] CyAds = { ("ЗАВТРА", "ВЖЕ НА СКЛАДІ", "#1a2f7a", "#38e0ff", 0), ("НЕ СПИ", "ПЛАТИ ЗА СВІТЛО", "#5a1a5a", "#ff6ad0", 1), ("ТОСТЕР", "ПРАЦІВНИК МІСЯЦЯ", "#5a3a1a", "#ffc04a", 2), ("РУКИ 2+1", "ТРЕТЯ У ПОДАРУНОК", "#1a4a5a", "#5affd0", 3), ("ЛОКШИНА", "ТЕПЕР З ЛОКШИНИ", "#6a2a2a", "#ff9a5a", 4), ("УСМІХ+", "УСМІШКА БЕЗ ЛЮДИНИ", "#2a2a7a", "#b08aff", 0), ("БОРЩ 9.1", "ВИПРАВЛЕНО БУРЯК", "#5a1a3a", "#ff7a9a", 4), ("ВІДПУСТКА", "ДОСТУПНА У 2199", "#1a4a7a", "#8ae0ff", 1) };
        static int cyAd;
        // advert on a wall, faces +z. Pictures: 0 smile, 1 moon and waves, 2 toaster, 3 hand, 4 bowl
        static void CyScreen(Vector3 c, float w, float h, Rnd r, int which = -1)
        {
            var (big, small, bg, col, pic) = CyAds[(which < 0 ? cyAd++ : which) % CyAds.Length]; g.Use(Mat.Solid).Box(c, V3(w + 0.4f, h + 0.4f, 0.4f), C("#0f1226"), 0); g.Box(c + V3(0, 0, 0.2f), V3(w, h, 0.06f), Mul(E(bg), 0.75f), 0); float z = c.z + 0.26f, u = h * 0.3f; var p = V3(c.x + w * 0.29f, c.y + h * 0.04f, z); Color q = Mul(E(col), 0.85f), k = Mul(E(bg), 0.5f);
            void D(float x, float y, float rr, Color cc, float o = 0.02f, int seg = 14) => g.Disc(p + V3(x * u, y * u, o), Vector3.forward, rr * u, seg, cc); void B(float x, float y, float sx, float sy, Color cc, float o = 0.02f) => g.Box(p + V3(x * u, y * u, o), V3(sx * u, sy * u, 0.02f), cc, 0);
            if (pic == 0) { D(0, 0, 1.15f, q, 0, 20); D(-0.4f, 0.3f, 0.16f, k); D(0.4f, 0.3f, 0.16f, k); for (int i = 0; i <= 6; i++) { float a = Mathf.Lerp(-150, -30, i / 6f) * Mathf.Deg2Rad; D(Mathf.Cos(a) * 0.65f, Mathf.Sin(a) * 0.65f + 0.05f, 0.09f, k, 0.02f, 6); } }
            else if (pic == 1) { D(0, 0.35f, 0.75f, q, 0, 18); for (int i = 0; i < 3; i++) B(0, -0.45f - i * 0.32f, 2.4f - i * 0.4f, 0.14f, q); }
            else if (pic == 2) { B(0, -0.15f, 1.9f, 1.3f, q, 0); B(-0.4f, 0.75f, 0.5f, 0.6f, Mul(E("#ffe0a0"), 0.8f)); B(0.4f, 0.65f, 0.5f, 0.4f, Mul(E("#ffe0a0"), 0.8f)); D(-0.4f, 0, 0.15f, k); D(0.4f, 0, 0.15f, k); B(0, -0.45f, 0.7f, 0.12f, k); }
            else if (pic == 3) { B(0, -0.55f, 0.9f, 0.9f, q, 0); for (int i = 0; i < 4; i++) B(-0.36f + i * 0.24f, 0.4f, 0.17f, 0.9f + (i == 1 || i == 2 ? 0.25f : 0), q); B(0.66f, -0.3f, 0.5f, 0.2f, q); B(0, -1.1f, 1.1f, 0.16f, Mul(E("#ffffff"), 0.7f)); }
            else { for (int i = 0; i < 7; i++) { float a = Mathf.PI * (1 + i / 6f), a2 = Mathf.PI * (1 + (i + 1) / 6f); if (i < 6) g.Slab(new[] { V2(p.x, p.y - 0.05f * u), V2(p.x + Mathf.Cos(a) * u * 1.1f, p.y + Mathf.Sin(a) * u), V2(p.x + Mathf.Cos(a2) * u * 1.1f, p.y + Mathf.Sin(a2) * u) }, z + 0.02f, 0.02f, q); } B(0, 0, 2.4f, 0.14f, q); for (int i = -1; i <= 1; i++) B(i * 0.45f, 0.55f, 0.1f, 0.6f, q); }
            float tw = w * 0.52f; Text(big, V3(c.x - w * 0.19f, c.y + h * 0.14f, z + 0.03f), Vector3.left, Mathf.Min(h * 0.26f, tw * 0.727f / TextWidth(big)), col, 1.35f); Text(small, V3(c.x - w * 0.19f, c.y - h * 0.2f, z + 0.03f), Vector3.left, Mathf.Min(h * 0.12f, tw * 0.727f / TextWidth(small)), "#e8f4ff", 1.1f);
            g.SoftQuad(c + V3(0, 0, 0.5f), V3(w * 0.75f, 0, 0), V3(0, h * 0.8f, 0), Hex(col, 1), 0.10f); g.Use(Mat.Solid);
        }

        static void CySkyline()
        {   // silhouettes behind the edge, three layers that sink into the haze
            var r = new Rnd(141); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, haze) in new[] { (178f, 40f, 85f, 0.30f), (225f, 55f, 125f, 0.55f), (285f, 80f, 175f, 0.78f) })
                for (float a = 0; a < 360;)
                {
                    var ax = Dir(a); float w = r.F(14, 28), far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg, m = a + da / 2, h = r.F(h0, h1); if (Mathf.Abs(Mathf.DeltaAngle(m, 0)) < 11) h = Mathf.Min(h, far * 0.17f); // the moon stands free over the headquarters
                    Vector2 c = Dir(m) * (far + r.F(-7, 7)), s = V2(w * r.F(0.40f, 0.52f), r.F(6, 9)); CyUpper(RectP(c.x - s.x, c.y - s.y, c.x + s.x, c.y + s.y), 0, h, Mul(C(r.Pick("#34407c", "#46387c", "#2c4a80")), r.F(0.8f, 1.1f)), Mathf.Floor(r.F(1, 200)), haze); if (r.P(0.35f)) CyUpper(RectP(c.x - s.x * 0.5f, c.y - s.y * 0.5f, c.x + s.x * 0.5f, c.y + s.y * 0.5f), h, h * 1.25f, C("#34407c"), Mathf.Floor(r.F(1, 200)), haze); a += da * 0.96f;
                }
        }
    }
}

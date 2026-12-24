using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 6, the shopping centre "Night" that never closes: plan, light, shop fronts, glass roof. x east, z north, -150..150. It takes turns with the city of the future as the third place of a night.
    // She starts in the entrance hall in the south. The atrium with the golden bag stands at 0,0; four galleries and four diagonal passages lead to a square walk (78..96) round eight islands of shops.
    // Halls outside the walk: administration with the door (north), fashion (west), electronics (east); in the corners food court (south-west), supermarket (south-east), children's town (north-west), car park (north-east). Dim service corridors join them.
    public static partial class CityGenerator
    {
        const float MaH = 10.6f, MaIn = 78, MaOut = 96, MaEnd = 141, MaSide = 82; // height of the shops, inner and outer side of the walk, outer wall, where the corners open
        static readonly Zone
            MaGold = new() { walls = new[] { "#8f7a72", "#84706e" }, neon = new[] { "#ffc46a", "#ff6fb0", "#ffe2b0" }, slab = "#6a5f70", lamp = "#ffd9a8" },
            MaPink = new() { walls = new[] { "#8a6078", "#7c5a7c" }, neon = new[] { "#ff5fa8", "#ffc0dc", "#c08aff" }, slab = "#66587a", lamp = "#ffb4d8" },
            MaCyan = new() { walls = new[] { "#566c86", "#4e6280" }, neon = new[] { "#4fe0ff", "#a0f0ff", "#7a9aff" }, slab = "#525f7c", lamp = "#a8e4ff" },
            MaFood = new() { walls = new[] { "#8c5c4a", "#84644a" }, neon = new[] { "#ff7a3a", "#ffc04a", "#ff4a5a" }, slab = "#6e5a58", lamp = "#ffc080" },
            MaMart = new() { walls = new[] { "#6a7c6c", "#748470" }, neon = new[] { "#9bff6a", "#eaffd0", "#ffd24a" }, slab = "#5c6a68", lamp = "#e0ffe4" },
            MaKids = new() { walls = new[] { "#6a5a94", "#5a6a9a" }, neon = new[] { "#ffd24a", "#7affc0", "#ff7ac8" }, slab = "#5e5a80", lamp = "#ffe49a" },
            MaCars = new() { walls = new[] { "#5a5c68", "#64626a" }, neon = new[] { "#ffc23a", "#fff0c0", "#ff8a3a" }, slab = "#41454f", lamp = "#ffe0a0" },
            MaBoss = new() { walls = new[] { "#7a3e5c", "#6a3658" }, neon = new[] { "#ff4f8a", "#ffc46a", "#ff9ac0" }, slab = "#64485e", lamp = "#ffb0b8" };
        static Zone MaZone(Vector2 p)
        {
            float x = Mathf.Abs(p.x), y = Mathf.Abs(p.y); if (x > 86 && y > 86) return p.x < 0 ? p.y < 0 ? MaFood : MaKids : p.y < 0 ? MaMart : MaCars;
            if (Mathf.Max(x, y) < 40) return MaGold; return y > x ? p.y > 0 ? MaBoss : MaGold : p.x < 0 ? MaPink : MaCyan;
        }

        static Level MallLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -118), build = MallCity, zone = MaZone, district = p => (MaZone(p).walls, 2, 2, 0), minPlaces = 38, sun = new(48, 180 + 24), outside = 12, doorFrame = CyDoorFrame, doorLeaf = CyDoorLeaf, doorLight = "#ffc04a", doorLight2 = "#ff3a4a",
            places = new[] { V2(0, 22), V2(22, 0), V2(-22, 0), V2(0, -24), V2(6, 56), V2(6, -56), V2(56, 6), V2(-56, -6), V2(52, 52), V2(-52, 52), V2(52, -52), V2(-52, -52), V2(0, 87), V2(30, 87), V2(-30, 87), V2(0, -87), V2(36, -87), V2(-36, -87), V2(87, 0), V2(87, 30), V2(87, -30), V2(-87, 0), V2(-87, 30), V2(-87, -30), V2(87, 87), V2(-87, 87), V2(87, -87), V2(-87, -87),
                V2(0, 112), V2(-34, 112), V2(34, 112), V2(-30, -116), V2(30, -116), V2(112, 28), V2(112, -28), V2(126, 0), V2(-112, 30), V2(-112, -30), V2(-130, 0), V2(110, 110), V2(130, 128), V2(106, 132), V2(110, -110), V2(130, -130), V2(-110, -110), V2(-130, -130), V2(-106, -132), V2(-110, 110), V2(-130, 130), V2(-108, 132), V2(70, 118), V2(-70, 118), V2(70, -118), V2(-70, -118), V2(118, 70), V2(118, -70), V2(-118, 70), V2(-118, -70) },
            materials = m => { m[Mat.Ground] = Material_("City6 Ground", "Night/CyberGround"); m[Mat.Skyline] = Material_("City6 Skyline", "Night/Skyline"); },
            mood = l =>
            {
                var sky = l.sky = Material_("City6 Sky", "Night/Sky"); sky.SetColor("_Top", C("#070a1e")); sky.SetColor("_Mid", C("#152448")); sky.SetColor("_Hor", C("#4a3f7a")); sky.SetColor("_MoonCol", C("#fff0d0")); sky.SetFloat("_MoonRadius", 9);
                l.fog = C("#33305c"); l.fogStart = 36; l.fogEnd = 270; l.ambientSky = C("#7484bc"); l.ambientSide = C("#6c6494"); l.ambientGround = C("#54465e"); l.moon.color = C("#a8c4ff"); l.moon.intensity = 1.05f;
            }
        };

        static void MallCity()
        {
            maFronts.Clear(); maName = 0; MaPlan(); GroundMeshes(); MaFloors(); foreach (var f in maFronts) f(); MaRoof(); MaSkyline(); Door(V2(0, 134), 180);
            MaAtrium(); MaEntrance(); MaOffice(); MaFashion(); MaElectronics(); MaFoodCourt(); MaSupermarket(); MaChildren(); MaCarPark(); MaGalleries(); MaService();
        }

        static readonly List<System.Action> maFronts = new();
        static int maName;
        // Solid piece with shop fronts on the edges named in fronts (bit per edge), nothing on those named four bits higher, plain walls on the others. Stamps now, is drawn after the ground.
        static void MaIsland(Vector2[] p, int fronts, int seed)
        {
            float area = 0; for (int i = 0; i < p.Length; i++) { var q = p[(i + 1) % p.Length]; area += p[i].x * q.y - q.x * p[i].y; }
            StampPoly(p, CityMap.Blocked | CityMap.Tall); heights.Stamp(p, MaH); bool turn = area < 0;
            maFronts.Add(() =>
            {
                var r = new Rnd(seed); int n = p.Length; var m = Mean(p); g.World(Mat.Solid, V3(m.x, 0, m.y)); Cap(p, MaH, C("#2c2a40"));
                for (int i = 0; i < n; i++) { Vector2 a = p[i], b = p[(i + 1) % n]; if (turn) (a, b) = (b, a); if ((fronts >> i + 4 & 1) != 0) continue; if ((fronts >> i & 1) != 0) MaFront(a, b, r); else MaBack(a, b, r); }
            });
        }
        // Wall of a hall, seen from the inside: a to b with the hall on the right hand.
        static void MaWall(Vector2 a, Vector2 b, bool shops, int seed) => maFronts.Add(() => { var r = new Rnd(seed); if (shops) MaFront(a, b, r); else MaBack(a, b, r); });

        static void MaPlan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear(); void F(float x0, float z0, float x1, float z1, Zone z, float type = 1) => Up(RectP(x0, z0, x1, z1), C(z.slab), type);
            // floors: strips that touch each other, one colour for every part of the house
            F(-150, -96, -96, -46, MaFood, 4); F(-96, -96, -78, -46, MaFood); F(-96, -46, -40, 46, MaPink); F(-150, -46, -96, 46, MaPink); F(40, -46, 96, 46, MaCyan); F(96, -46, 150, 46, MaCyan); F(-40, -150, 40, 46, MaGold); F(-40, 46, 40, 150, MaBoss); F(-78, -150, -40, -46, MaFood); F(40, -150, 78, -46, MaMart); F(-78, 46, -40, 150, MaKids); F(40, 46, 78, 150, MaCars);
            F(78, -96, 96, -46, MaMart); F(96, -96, 150, -46, MaMart, 4); F(-96, 46, -78, 96, MaKids); F(-150, 46, -96, 96, MaKids, 4); F(78, 46, 96, 96, MaCars); F(96, 46, 150, 96, MaCars, 4); F(-150, -150, -78, -96, MaFood); F(78, -150, 150, -96, MaMart); F(-150, 96, -78, 150, MaKids); F(78, 96, 150, 150, MaCars, 0);
            // eight islands round the atrium, mirrored from one: gallery side, walk side, passage side, atrium side
            float c = 38, d = 9.9f, near = Mathf.Sqrt(c * c - 144), k = (Mathf.Sqrt(2 * c * c - d * d) - d) / 2; int seed = 901;
            foreach (bool swap in new[] { false, true }) foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f })
            {
                Vector2 M(float x, float z) => swap ? V2(sx * z, sz * x) : V2(sx * x, sz * z); var p = new[] { M(12, near), M(12, MaIn), M(MaIn - d, MaIn), M(k, k + d) }; float area = 0; for (int i = 0; i < 4; i++) { var q = p[(i + 1) % 4]; area += p[i].x * q.y - q.x * p[i].y; }
                if (area < 0) p = new[] { p[0], p[3], p[2], p[1] }; MaIsland(p, 15, seed++);
            }
            // outside the walk: two rows of shops with a service corridor between them (112..124) between every hall and corner
            for (int side = 0; side < 4; side++) foreach (float s in new[] { -1f, 1f })
            {
                Vector2 M(float x, float z) { x *= s; return side == 0 ? V2(x, z) : side == 1 ? V2(z, -x) : side == 2 ? V2(-x, -z) : V2(-z, x); } void Row(float z0, float z1, int fronts) { var p = new[] { M(46, z0), M(MaSide, z0), M(MaSide, z1), M(46, z1) }; if (s < 0) { p = new[] { p[1], p[0], p[3], p[2] }; } MaIsland(p, fronts, seed++); }
                Row(MaOut, 112, 1 | 2 | 8); Row(124, 150, 2 | 8 | 64);
            }
            for (int k0 = 0; k0 < 4; k0++) { map.Stamp(Pol(k0 * 90, 145.5f), k0 % 2 == 0 ? V2(300, 9) : V2(9, 300), 0, 3); heights.Stamp(k0 == 0 ? RectP(-150, MaEnd, 150, 150) : k0 == 1 ? RectP(MaEnd, -150, 150, 150) : k0 == 2 ? RectP(-150, -150, 150, -MaEnd) : RectP(-150, -150, -MaEnd, 150), MaH); }
            // walls of the halls. The north has a hole for the door
            MaWall(V2(46, -MaEnd), V2(-46, -MaEnd), false, 951); MaWall(V2(-MaEnd, -46), V2(-MaEnd, 46), true, 952); MaWall(V2(MaEnd, 46), V2(MaEnd, -46), true, 953); map.Stamp(V2(0, 142), V2(92, 16), 0, 3); MaWall(V2(-46, 134), V2(-4.8f, 134), true, 954); MaWall(V2(4.8f, 134), V2(46, 134), true, 955);
            for (int k1 = 0; k1 < 4; k1++) { float a = k1 * 90 + 45; Vector2 R(Vector2 q) => Off(Vector2.zero, k1 * 90, q.x, q.y); MaWall(R(V2(MaSide, MaEnd)), R(V2(MaEnd, MaEnd)), k1 != 0, 960 + k1); MaWall(R(V2(MaEnd, MaEnd)), R(V2(MaEnd, MaSide)), k1 != 0, 970 + k1); }
        }

        static readonly string[] MaNames = { "ШКАРПЕТКА №2", "СОН ЗА ПІВЦІНИ", "ГУДЗИК І СИН", "КАПЕЛЮХИ БЕЗ ГОЛІВ", "ПАРФУМИ ВЧОРА", "СВІТ ПАРАСОЛЬ", "ВЗУТТЯ НА НІЧ", "ГОДИННИКИ БЕЗ ЧАСУ", "ДЗЕРКАЛА ТА ПИЛ", "ПОДУШКА ПЛЮС", "СУМКА В СУМЦІ", "ШТАНИ НА ВИРІСТ", "МИЛО І МІСЯЦЬ", "КАВА ДО РАНКУ", "ОКУЛЯРИ ДЛЯ НОЧІ", "ПОДАРУНКИ СОБІ", "СВІЧКИ ТА СІРНИКИ", "РУКАВИЧКА ОДНА", "ПІЖАМА ХОЛ", "НІТКА", "ЛЯЛЬКИ НА ПРОДАЖ", "СРІБЛО І ТІНЬ" };
        static readonly string[] MaBanners = { "МІНУС 50", "РОЗПРОДАЖ", "ДВА ЗА ТРИ", "ОСТАННІЙ ДЕНЬ", "МИ НЕ СПИМО", "МІНУС 90", "НОВА КОЛЕКЦІЯ" };
        static readonly string[] MaGoods = { "#c85a6a", "#5a8ac0", "#e0b060", "#7ab890", "#a878c0", "#d8d0c4", "#4a5078", "#e08a5a" };

        // A row of shops from a to b, looking to the right hand of the way: windows below, a balcony with a glass rail and dark windows above it.
        static void MaFront(Vector2 a, Vector2 b, Rnd r)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(d.y, -d.x); float L = (b - a).magnitude, yaw = Yaw(n); int bays = Mathf.Max(1, Mathf.RoundToInt(L / 8.5f)); float w = L / bays;
            for (int i = 0; i < bays; i++)
            {
                var c = a + d * w * (i + 0.5f); var z = MaZone(c + n * 3); Color wall = C(z.walls[(i + bays) % 2]), trim = Mul(wall, 1.25f), dark = Mul(wall, 0.5f), ink = C("#1a1726"); string neon = z.neon[r.I(0, 3)]; bool shut = r.P(0.22f); float o = w / 2 - 0.45f; int kind = r.I(0, 4); At(c, yaw, Mat.Solid, 0);
                // ground floor: plinth, pillars, sign band; the window lies 0.9 m deep in the wall
                g.Box(V3(0, 0.3f, -0.42f), V3(w, 0.6f, 0.9f), dark, 5); foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (w / 2 - 0.22f), 2.6f, -0.3f), V3(0.46f, 5.2f, 1.0f), trim, 5); g.Box(V3(0, 4.45f, -0.3f), V3(w - 0.88f, 1.5f, 0.8f), ink, 4);
                if (shut) { g.Box(V3(0, 2.15f, -0.35f), V3(o * 2, 3.2f, 0.1f), C("#6a6c7c"), 13); g.Use(Mat.Small); for (int k = 0; k < 10; k++) g.Box(V3(0, 0.8f + k * 0.3f, -0.28f), V3(o * 2, 0.05f, 0.05f), C("#44465a"), 13); g.Use(Mat.Solid); }
                else
                {
                    Color glow = Mul(E(r.Pick("#ffd8a8", "#ffc8dc", "#c8e8ff", "#e8dcff")), kind == 3 ? 0.30f : 0.52f); g.Quad(V3(-o, 0.6f, -0.88f), V3(o, 0.6f, -0.88f), V3(o, 3.7f, -0.88f), V3(-o, 3.7f, -0.88f), Vector3.forward, Mul(glow, 0.65f), glow); g.Box(V3(0, 0.62f, -0.42f), V3(o * 2, 0.06f, 0.9f), Mul(wall, 1.1f), 13);
                    MaWindow(kind, o, r); g.Use(Mat.Solid); foreach (float x in new[] { -o, 0, o }) g.Box(V3(x, 2.15f, 0.0f), V3(0.09f, 3.1f, 0.09f), ink, 3); g.Box(V3(0, 3.68f, 0), V3(o * 2, 0.1f, 0.1f), ink, 8); g.Use(Mat.Glow).SoftQuad(V3(-o * 0.4f, 2.1f, 0.05f), V3(0.35f, 0, 0) + V3(0.5f, 0, 0), V3(0.7f, 1.5f, 0), Hex("#cfe0ff", 1), 0.10f); Light(c + n * 0.9f, z.lamp, 7.5f, 1.25f, n); Light(c + n * 1.8f, neon, 8, 0.45f, n);
                }
                string word = MaNames[maName++ * 5 % MaNames.Length]; Text(word, V3(0, 4.42f, 0.14f), Vector3.left, Mathf.Min(0.62f, (w - 1.5f) * 0.727f / TextWidth(word)), neon, shut ? 0.45f : 1.7f); if (!shut) g.SoftQuad(V3(0, 4.42f, 0.2f), V3(w * 0.5f, 0, 0), V3(0, 1, 0), Hex(neon, 1), 0.10f);
                // balcony: slab with a line of light, glass, hand rail
                g.Use(Mat.Solid).Box(V3(0, 5.35f, 0.45f), V3(w, 0.36f, 1.7f), trim, 12); g.Box(V3(0, 5.13f, 1.22f), V3(w, 0.07f, 0.1f), Mul(E(z.lamp), 0.85f), 12); g.Box(V3(0, 6.5f, 1.2f), V3(w, 0.09f, 0.12f), S("#b89a6a"), 12); g.Use(Mat.Small); g.Box(V3(0, 5.98f, 1.2f), V3(w - 0.16f, 0.85f, 0.04f), S("#4a6a86"), 13); foreach (float x in new[] { -w / 2 + 0.05f, 0 }) g.Box(V3(x, 6.0f, 1.2f), V3(0.07f, 1, 0.08f), S("#8a8ca0"), 3);
                // upper floor
                g.Use(Mat.Solid).Box(V3(0, 8.0f, -0.25f), V3(w, 5.2f, 0.5f), wall, 15); foreach (float x in new[] { -w / 2 }) g.Box(V3(x, 8.0f, 0.1f), V3(0.6f, 5.2f, 0.5f), trim, 7); int up = r.I(0, 5);
                if (up < 2) { g.Box(V3(0, 7.5f, 0.03f), V3(o * 1.7f, 3.0f, 0.08f), Mul(E(r.Pick("#ffcf9a", "#9ac0ff", "#ffa8cc")), r.F(0.10f, 0.3f)), 13); g.Box(V3(0, 7.5f, 0.09f), V3(0.1f, 3, 0.06f), ink, 13); g.Box(V3(0, 8.3f, 0.09f), V3(o * 1.7f, 0.08f, 0.06f), ink, 13); }
                else if (up == 2) { string t = MaBanners[r.I(0, MaBanners.Length)]; g.Box(V3(0, 7.7f, 0.06f), V3(o * 1.7f, 1.7f, 0.14f), Mul(C(neon), 0.55f), 1); Text(t, V3(0, 7.7f, 0.16f), Vector3.left, Mathf.Min(0.8f, (o * 1.7f - 0.6f) * 0.727f / TextWidth(t)), "#fff4e0", 1.0f); g.Use(Mat.Solid); }
                else if (up == 3) { g.Box(V3(0, 7.3f, 0.03f), V3(o * 1.6f, 3.4f, 0.08f), C("#55586c"), 13); for (int k = 0; k < 6; k++) g.Box(V3(0, 5.9f + k * 0.55f, 0.08f), V3(o * 1.6f, 0.05f, 0.05f), C("#3c3e52"), 13); }
                g.Box(V3(0, MaH + 0.1f, 0.1f), V3(w, 0.7f, 1.0f), trim, 12); g.Box(V3(0, MaH - 0.32f, 0.42f), V3(w, 0.09f, 0.09f), Mul(E(z.neon[0]), 0.8f), 13);
            }
        }
        // What stands in a shop window: 0 clothes on dummies, 1 shelves, 2 screens, 3 an empty window with a poster.
        static void MaWindow(int kind, float o, Rnd r)
        {
            g.Use(Mat.Small); if (kind == 0) for (float x = -o + 0.8f; x < o - 0.4f; x += r.F(1.1f, 1.7f)) MaDummy(V3(x, 0.65f, -0.42f), r.F(-30, 30), C(r.Pick(MaGoods)), r, 0.92f);
            else if (kind == 1) for (int k = 0; k < 3; k++) { float y = 1.15f + k * 0.85f; g.Box(V3(0, y, -0.6f), V3(o * 1.9f, 0.06f, 0.4f), C("#3a3448"), 0); for (float x = -o + 0.45f; x < o - 0.3f; x += r.F(0.34f, 0.62f)) { float h = r.F(0.18f, 0.46f); g.Box(V3(x, y + 0.03f + h / 2, -0.58f), V3(r.F(0.16f, 0.32f), h, 0.24f), C(r.Pick(MaGoods)), 1); } }
            else if (kind == 2) for (int k = 0; k < 2; k++) for (float x = -o + 0.95f; x < o - 0.6f; x += 1.55f) { g.Box(V3(x, 1.5f + k * 1.25f, -0.62f), V3(1.4f, 0.95f, 0.1f), C("#14121e"), 0); g.Box(V3(x, 1.5f + k * 1.25f, -0.55f), V3(1.26f, 0.8f, 0.03f), Mul(E(r.Pick("#5ad0ff", "#ff7ab8", "#8affc8", "#d8e4ff")), r.F(0.35f, 0.9f)), 0); }
            else { g.Box(V3(0, 2.2f, -0.7f), V3(2.2f, 2.4f, 0.06f), C(r.Pick(MaGoods)), 0); g.Box(V3(0, 1.5f, -0.65f), V3(1.8f, 0.3f, 0.04f), Cream, 0); g.Ball(V3(0, 2.6f, -0.66f), V3(0.6f, 0.6f, 0.05f), Cream, Cream, 12, 5); }
        }
        // A shop dummy: smooth, no face, in a coat or a dress.
        static void MaDummy(Vector3 at, float yaw, Color cloth, Rnd r, float s = 1)
        {
            Color skin = S("#d8ccc4"); g.Push(at, new Vector3(0, yaw, 0), s); g.Cyl(V3(0, 0, 0), V3(0, 0.05f, 0), 0.26f, 10, C("#2a2838")); bool dress = r.P(0.5f);
            if (dress) g.Lathe(new[] { V2(0.3f, 0.55f), V2(0.17f, 1.05f), V2(0.2f, 1.36f), V2(0.07f, 1.45f) }, 8, cloth); else { g.Lathe(new[] { V2(0.21f, 0.82f), V2(0.18f, 1.05f), V2(0.23f, 1.36f), V2(0.07f, 1.45f) }, 8, cloth); foreach (float x in new[] { -0.09f, 0.09f }) g.Cyl(V3(x, 0.05f, 0), V3(x, 0.85f, 0), 0.06f, 0.09f, 6, Mul(cloth, 0.5f), Mul(cloth, 0.5f), false); }
            if (dress) foreach (float x in new[] { -0.08f, 0.08f }) g.Cyl(V3(x, 0.05f, 0), V3(x, 0.62f, 0), 0.045f, 0.06f, 5, skin, skin, false); g.Cyl(V3(0, 1.42f, 0), V3(0, 1.52f, 0), 0.05f, 6, skin, false); g.Ball(V3(0, 1.64f, 0), V3(0.1f, 0.14f, 0.12f), skin, Mul(skin, 0.7f), 8, 6);
            float t = r.F(0, 1); foreach (float x in new[] { -1f, 1f }) { var e = V3(x * 0.33f, 1.08f, x > 0 && t > 0.5f ? 0.16f : 0); var h = x > 0 && t > 0.7f ? V3(0.42f, 1.4f, 0.2f) : V3(x * 0.3f, 0.8f, 0.1f); g.Bar(V3(x * 0.2f, 1.33f, 0), e, 0.08f, cloth); g.Bar(e, h, 0.06f, skin); } g.Pop();
        }

        // The other side of the shops: painted blocks, pipes, steel doors, a tired lamp.
        static void MaBack(Vector2 a, Vector2 b, Rnd r)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(d.y, -d.x); float L = (b - a).magnitude, yaw = Yaw(n); int bays = Mathf.Max(1, Mathf.RoundToInt(L / 9f)); float w = L / bays;
            for (int i = 0; i < bays; i++)
            {
                var c = a + d * w * (i + 0.5f); var z = MaZone(c + n * 3); Color wall = Mul(C(z.walls[0]), 0.72f), band = Mul(C(z.neon[0]), 0.45f), dk = C("#2a2a38"); At(c, yaw, Mat.Solid, 0); g.Box(V3(0, 5.3f, -0.25f), V3(w, 10.6f, 0.5f), wall, 13); g.Box(V3(0, 1.3f, 0.02f), V3(w, 0.5f, 0.06f), band, 13); g.Box(V3(-w / 2, 5.3f, 0.1f), V3(0.7f, 10.6f, 0.6f), Mul(wall, 1.15f), 7); g.Box(V3(0, MaH + 0.1f, 0.1f), V3(w, 0.7f, 1.0f), Mul(wall, 1.1f), 12);
                g.Use(Mat.Prop); foreach (float y in new[] { 7.2f, 7.8f }) g.Cyl(V3(-w / 2, y, 0.45f), V3(w / 2, y, 0.45f), y < 7.5f ? 0.2f : 0.12f, 7, y < 7.5f ? S("#8a8ca0") : S("#b06a4a"), false);
                if (i % 2 == 0) { g.Box(V3(0.6f, 1.4f, 0.05f), V3(2.2f, 2.8f, 0.14f), C("#4a5468")); g.Box(V3(0.6f, 1.4f, 0.13f), V3(0.05f, 2.7f, 0.03f), dk, 0); g.Box(V3(0.6f, 3.15f, 0.2f), V3(1.8f, 0.14f, 0.24f), E(z.lamp), 0); Light(c + n * 1.2f, z.lamp, 9, 1.0f, n); }
                else { int k = r.I(0, 3); if (k == 0) { g.Box(V3(0, 2.4f, 0.3f), V3(1.5f, 1.1f, 0.6f), C("#7a7e8e"), 0); g.Cyl(V3(0, 2.4f, 0.55f), V3(0, 2.4f, 0.63f), 0.42f, 12, dk); } else if (k == 1) { g.Use(Mat.Small); Poster(V3(r.F(-1, 1), 2.2f, 0.08f), Vector3.forward, r, 1.6f); } else g.Box(V3(1, 2.3f, 0.14f), V3(0.8f, 1.2f, 0.24f), C("#a8382e"), 0); }
            }
        }

        // Bare ribs of the glass roof over every way and hall, a few panes that are still there and shafts of moonlight.
        static void MaRoof()
        {
            Color st = C("#3c4462"); var r = new Rnd(981);
            void Vault(Vector2 a, Vector2 b, float hw, float rise)
            {   // half barrel along a-b
                Vector2 d = (b - a).normalized; float L = (b - a).magnitude, yaw = Yaw(d); int n = Mathf.Max(1, Mathf.RoundToInt(L / 9)); const int S0 = 8; Vector3 Q(int k, float z) { float t = Mathf.PI * k / S0; return V3(-Mathf.Cos(t) * hw, MaH + 0.2f + Mathf.Sin(t) * rise, z); }
                for (int i = 0; i <= n; i++)
                {
                    float z = i * L / n; At(a + d * Mathf.Min(z, L - 0.1f), yaw, Mat.Solid, 0); g.Push(V3(0, 0, i == n ? 0.1f : 0)); for (int k = 0; k < S0; k++) g.Bar(Q(k, 0), Q(k + 1, 0), 0.2f, st, 0.34f); if (i < n) { for (int k = 1; k < S0; k++) g.Bar(Q(k, 0), Q(k, L / n), 0.1f, st); g.Use(Mat.Glow); for (int k = 1; k < S0 - 1; k++) if (r.P(0.3f)) { Vector3 p = (Q(k, 0) + Q(k + 1, L / n)) / 2, u = (Q(k + 1, 0) - Q(k, 0)) / 2; g.SoftQuad(p, u * 1.1f, V3(0, 0, L / n / 2), Hex("#9ab8ff", 1), 0.11f); } } g.Pop();
                    if (i < n && i % 2 == 1) { g.Use(Mat.Glow).Cone(V3(-hw * 0.3f, MaH + rise, L / n / 2), V3(hw * 0.25f, 0.2f, L / n / 2 + 2), 1.2f, 3.4f, Hex("#a8c0ff", 1), 0.045f); }
                }
            }
            foreach (float a in new[] { 0f, 90, 180, 270 }) { Vault(Pol(a, 38), Pol(a, MaIn), 12, 5); Vector2 c0 = Off(Vector2.zero, a, -MaOut, 87), c1 = Off(Vector2.zero, a, MaIn, 87); Vault(c0, c1, 9, 4); } foreach (float a in new[] { 45f, 135, 225, 315 }) Vault(Pol(a, 38), Pol(a, 109), 7, 3.4f);
            // flat lattice over the halls, higher than the shops
            void Lattice(float x0, float z0, float x1, float z1)
            {
                const float y = MaH + 4.6f, step = 9.6f; int nx = Mathf.RoundToInt((x1 - x0) / step), nz = Mathf.RoundToInt((z1 - z0) / step); float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz; void Beam(Vector3 p, Vector3 q, int n, bool leg)
                {
                    for (int k = 0; k < n; k++) { Vector3 a = Vector3.Lerp(p, q, k / (float)n), b = Vector3.Lerp(p, q, (k + 1f) / n), m = (a + b) / 2; g.World(Mat.Solid, m); g.Bar(a, b, 0.22f, st, 0.3f); g.Bar(a - Vector3.up * 1.4f, b - Vector3.up * 1.4f, 0.14f, st); g.Bar(a, m - Vector3.up * 1.4f, 0.1f, st); g.Bar(m - Vector3.up * 1.4f, b, 0.1f, st); }
                    if (leg) foreach (var e in new[] { p, q }) { g.World(Mat.Solid, e); g.Bar(V3(e.x, MaH, e.z), e, 0.3f, st); }
                }
                for (int i = 0; i <= nx; i++) Beam(V3(x0 + dx * i, y, z0), V3(x0 + dx * i, y, z1), nz, true); for (int j = 0; j <= nz; j++) Beam(V3(x0, y, z0 + dz * j), V3(x1, y, z0 + dz * j), nx, false);
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { var c = V3(x0 + dx * (i + 0.5f), y + 0.1f, z0 + dz * (j + 0.5f)); g.World(Mat.Glow, c); if (r.P(0.4f)) g.SoftQuad(c, V3(dx / 2, 0, 0), V3(0, 0, dz / 2), Hex("#9ab8ff", 1), 0.10f); if ((i + j) % 3 == 1) g.Cone(V3(c.x - 2.5f, y, c.z), V3(c.x + 2.5f, 0.2f, c.z + 1), 1.3f, 4.4f, Hex("#a8c0ff", 1), 0.035f); }
            }
            foreach (float s in new[] { -1f, 1f }) { Lattice(-46, s < 0 ? -MaEnd : MaOut, 46, s < 0 ? -MaOut : 134); Lattice(s < 0 ? -MaEnd : MaOut, -46, s < 0 ? -MaOut : MaEnd, 46); foreach (float q in new[] { -1f, 1f }) Lattice(s < 0 ? -MaEnd : MaSide, q < 0 ? -MaEnd : MaSide, s < 0 ? -MaSide : MaEnd, q < 0 ? -MaSide : MaEnd); }
            // dome of the atrium
            At(Vector2.zero, 0, Mat.Solid, 0); Vector3 D(float a, int j) { float t = Mathf.PI / 2 * j / 6; return V3(Mathf.Sin(a) * Mathf.Cos(t) * 38, MaH + 0.4f + Mathf.Sin(t) * 13, Mathf.Cos(a) * Mathf.Cos(t) * 38); } for (int k = 0; k < 24; k++) { float a = k * Mathf.PI / 12, b = a + Mathf.PI / 12; for (int j = 0; j < 5; j++) { g.Bar(D(a, j), D(a, j + 1), 0.22f, st, 0.36f); g.Bar(D(a, j), D(b, j), 0.12f, st); } g.Bar(D(a, 5), D(b, 5), 0.3f, st); }
            for (int k = 0; k < 6; k++) { var p = Pol(k * 60 + 20, 17); g.Use(Mat.Glow).Cone(V3(p.x * 0.5f - 2, 22, p.y * 0.5f), V3(p.x, 0.2f, p.y), 1.4f, 4.6f, Hex("#a8c0ff", 1), 0.05f); }
        }

        static void MaSkyline()
        {   // the town outside, seen through the roof: dark towers in two layers, low in the north under the moon
            var r = new Rnd(985); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, col, haze) in new[] { (190f, 26f, 44f, "#2a2650", 0.35f), (260f, 44f, 80f, "#3f386e", 0.65f) }) for (float a = 0; a < 360;)
            {
                var ax = Dir(a); float w = r.F(14, 27), far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg, h = r.F(h0, h1), off = Mathf.Abs(Mathf.DeltaAngle(a + da / 2, 0)); if (off < 20) h = Mathf.Min(h, far * 0.115f);
                Vector2 d = Dir(a + da / 2), c = d * far, s = new Vector2(d.y, -d.x) * w * 0.52f; float seed = Mathf.Floor(r.F(1, 200)); Color cc = Mul(C(col), r.F(0.9f, 1.12f)); var nn = V3(-d.x, 0, -d.y); void Wall(Vector2 p, Vector2 q) { float W = (q - p).magnitude; int i = g.V(V3(p.x, -2, p.y), nn, cc, new Vector4(0, -2, seed, haze)); g.V(V3(p.x, h, p.y), nn, cc, new Vector4(0, h, seed, haze)); g.V(V3(q.x, h, q.y), nn, cc, new Vector4(W, h, seed, haze)); g.V(V3(q.x, -2, q.y), nn, cc, new Vector4(W, -2, seed, haze)); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3); }
                Wall(c - s, c + s); Wall(c - s + d * 14, c - s); Wall(c + s, c + s + d * 14); a += da * 0.97f;
            }
        }
    }
}

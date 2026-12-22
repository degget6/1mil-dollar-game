using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 1, the night city: what stands where. The old square map fills x -119..119, z -119..119; this file adds the districts east and south of it:
    // canal (east), fair with the big wheel, botanical garden, neon street (south), stadium (south-east corner), and the three shops.
    public static partial class CityGenerator
    {
        static Level NightLevel => new Level
        {
            min = V2(-125, -223), size = 348, spawn = V2(0, -15), build = NightCity, zone = NightZone, doorFrame = DepotFrame, doorLeaf = DepotLeaf, doorLight = "#ffc45a", doorLight2 = "#ff6ac8", district = NightDistrict, minPlaces = 28,
            places = new[] { V2(0, 24), V2(0, 98), V2(-5, 60), V2(102, 5), V2(54, -5), V2(-107, 4), V2(-66, 5), V2(-85, 35), V2(-104, 56), V2(-95, 92), V2(-36, 68), V2(48, 48), V2(90, 90), V2(88, 70), V2(73, 40), V2(-30, -72), V2(-54, -88), V2(93, -45), V2(28, -72), V2(100, -112), V2(-90, -57), V2(-70, -111), V2(0, -98), V2(20, 112),
                V2(-79, -134), V2(-98, -180), V2(-62, -190), V2(-46, -160), V2(0, -150), V2(-28, -190), V2(28, -172), V2(79, -140), V2(79, -190), V2(46, -205), V2(160, -164), V2(136, -200), V2(195, -128), V2(148, 40), V2(173, 90), V2(148, 98), V2(173, 20), V2(148, -50), V2(173, -90), V2(210, -60), V2(210, 60), V2(195, 3), V2(130, 70), V2(210, -180), V2(-112, -160) }
        };
        static readonly List<Rect> holes = new(); // water below street level
        class Mover { public string name; public int shop = -1; public Vector3 at, axis = Vector3.forward; public float yaw, speed; public Geo turn; public Geo[] cabins; public Vector3[] hang; }
        static List<Mover> movers;
        static Geo Alone(System.Action draw) { var main = g; g = new Geo(); g.Place(Mat.Prop, Vector3.zero); draw(); var r = g; g = main; return r; }

        static void NightCity()
        {
            Plan(); GroundMeshes(); void Houses(bool added) { foreach (var b in blocks) if (added == (b.p[0].x > 117 || b.p[0].y < -117)) Block(b.p, new Rnd(b.seed), b.depth); }
            Houses(false); EdgeRows(); Houses(true); ClockTower(V2(-15.6f, 40.6f), 17); heights.Stamp(RectP(-19, 37.4f, -12.4f, 44), 34); Skyline();
            ShopHouse(0, V2(126.5f, 13.6f), 270); ShopHouse(1, V2(-13.2f, -123.6f), 0); ShopHouse(2, V2(-98, 0), 90);
            SquareAndAvenues(); Cinema(); Market(); Parking(); Construction(); Park(); Play(); Fair(); Garden(); NeonStreet(); Stadium(); Canal(); Streets(); StreetsSouthEast();
        }

        static void PlanSouthEast()
        {
            for (int k = 0; k < 3; k++) { Paved(RectP(-119, -217 + k * 32.67f, -116, -217 + (k + 1) * 32.67f)); Paved(RectP(116 + k * 32.67f, 116, 116 + (k + 1) * 32.67f, 119)); }
            for (int k = 0; k < 10; k++) { Paved(RectP(214, -217 + k * 33.6f, 217, -217 + (k + 1) * 33.6f)); Paved(RectP(-116 + k * 33, -217, -116 + (k + 1) * 33, -214)); }
            holes.Clear(); foreach (var (a, b) in new[] { (12f, 66.5f), (72.5f, 102f), (-35f, -12f), (-62f, -41f), (-102f, -76f) }) { holes.Add(Rect.MinMaxRect(154, a, 168, b)); map.Stamp(V2(161, (a + b) / 2), V2(14, b - a), 0, CityMap.Blocked); }
            // canal: houses, promenades 10 m wide on both banks, bridges
            B(RectP(119, 31, 141, 63), new[] { 3f, 3, 3, 3 }); B(RectP(119, 76, 141, 105), new[] { 3f, 3, 3, 3 }); B(RectP(181, 12, 203, 63), new[] { 4.5f, 3, 3, 3 }); B(RectP(181, 76, 203, 105), new[] { 3f, 3, 3, 3 });
            B(RectP(119, -62, 141, -12), new[] { 3f, 3, 4.5f, 3 }); B(RectP(181, -62, 203, -12), new[] { 3f, 3, 4.5f, 3 }); B(RectP(119, -105, 141, -76), new[] { 3f, 3, 3, 3 }); B(RectP(181, -105, 203, -76), new[] { 3f, 3, 3, 3 });
            Paved(RectP(116, 7.5f, 144, 28)); Paved(RectP(116, 66, 144, 73)); Paved(RectP(178, 66, 206, 73)); foreach (var (a, b) in new[] { (7.5f, 108f), (-65f, -7.5f), (-108f, -73f) }) { Paved(RectP(144, a, 154, b)); Paved(RectP(168, a, 178, b)); }
            foreach (var (a, b) in new[] { (7.5f, 12f), (66.5f, 72.5f), (102f, 108f), (-12f, -7.5f), (-41f, -35f), (-65f, -62f), (-76f, -73f), (-108f, -102f) }) Paved(RectP(154, a, 168, b));
            // south: garden, fair, neon street, stadium
            Paved(RectP(-108, -206, -51, -116)); Up(RectP(-41, -206, 41, -116), C(ZLuna.slab), 1); Up(RectP(75, -206, 84, -116), C(ZArcade.slab), 1); Paved(RectP(116, -206, 206, -116));
            B(RectP(54, -158, 72, -119), new[] { 3f, 3, 3, 3 }, 9); B(RectP(54, -203, 72, -164), new[] { 3f, 3, 3, 3 }, 9); B(RectP(87, -158, 105, -119), new[] { 3f, 3, 3, 3 }, 9); B(RectP(87, -203, 105, -164), new[] { 3f, 3, 3, 3 }, 9);
        }

        static void StreetsSouthEast()
        {
            Street(V2(116, 0), V2(206, 0), 7.5f, 1, 0.35f, -1, new Rnd(212), true, false); Street(V2(116, -69), V2(206, -69), 4, 0, 0.4f, -1, new Rnd(213)); Street(V2(116, -112), V2(206, -112), 4, 0, 0.45f, -1, new Rnd(214)); Street(V2(116, 112), V2(206, 112), 4, 0, 0.5f, -1, new Rnd(215), false);
            Street(V2(210, 108), V2(210, 8), 4, 0, 0.5f, 3, new Rnd(216), false); Street(V2(210, -8), V2(210, -206), 4, 0, 0.45f, 3, new Rnd(217), false); Street(V2(206, -210), V2(-108, -210), 4, 0, 0.4f, 0, new Rnd(218), false); Street(V2(-112, -116), V2(-112, -206), 4, 0, 0.45f, 3, new Rnd(219), false); Street(V2(112, -116), V2(112, -206), 4, 0, 0.45f, 0, new Rnd(220), false);
            foreach (float x in new[] { -46f, 46f }) Street(V2(x, -116), V2(x, -206), 5, 0, 0.35f, 2, new Rnd(221 + (int)x));
            foreach (float x in new[] { 129f, 185, 198 }) if (Is(V2(x, 12.7f), CityMap.Tall) && Is(V2(x, -12.7f), CityMap.Tall)) { var main = g; if (x < 130) g = houses[0]; /* this one hangs on the shop */ Cable(V3(x, 7.2f, -12), V3(x, 7.2f, 12), 0.35f); g = main; }
        }

        // --- shops
        static readonly string[] ShopName = { "ГРІМ", "ЖАР", "МІСЯЦЬ" }, ShopHot = { "#38dcff", "#ff5a1c", "#b088ff" }, ShopSoft = { "#ffe14a", "#ffc03a", "#f4f0ff" }, ShopWall = { "#1f3c56", "#6a2c22", "#3f3470" };
        // kind 0 lightning, 1 fire, 2 moon; c = middle of the house, the counter looks along yaw. 8 x 5 m, 8 x 8 m kept open in front.
        // The house is kept out of the merged city, so that ShopHouses.Hide can take it away; the build without shops draws what stands there instead.
        static bool shopless; static List<Geo> houses, instead;
        static void ShopHouse(int kind, Vector2 c, float yaw)
        {
            Keep(Off(c, yaw, 0, 7), V2(9.4f, 9), yaw); Keep(c, V2(13, 7), yaw); var (main, kept) = (g, keep); g = new Geo();
            if (shopless) { keep = new bool[kept.Length]; ShopRest(kind, c, yaw); keep = kept; instead.Add(g); } else { ShopBody(kind, c, yaw); houses.Add(g); } g = main;
        }
        static void ShopBody(int kind, Vector2 c, float yaw)
        {
            string hot = ShopHot[kind], soft = ShopSoft[kind]; Color w = C(ShopWall[kind]), dk = Mul(w, 0.5f), h = E(hot), so = E(soft), ink = C("#15131f"); var r = new Rnd(300 + kind);
            At(c, yaw, Mat.Solid, 0);
            g.Box(V3(0, K / 2 + 0.01f, 0), V3(8.6f, K + 0.02f, 5.6f), Stone); g.Box(V3(0, 2.1f, -2.4f), V3(8, 4.2f, 0.4f), w); foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 3.8f, 2.1f, -0.3f), V3(0.4f, 4.2f, 4.2f), w); g.Soft(V3(s * 3.85f, 2.1f, 2.25f), V3(0.7f, 4.2f, 0.7f), Mul(w, 1.4f), 0.08f); g.Bar(V3(s * 3.85f, 0.4f, 2.63f), V3(s * 3.85f, 3.9f, 2.63f), 0.1f, h); }
            g.Soft(V3(0, 0.62f, 2.15f), V3(7.0f, 1.0f, 0.7f), Mul(w, 1.25f), 0.06f); g.Soft(V3(0, 1.17f, 2.2f), V3(7.2f, 0.12f, 1.0f), Wood, 0.045f); g.Bar(V3(-3.4f, 1.02f, 2.56f), V3(3.4f, 1.02f, 2.56f), 0.07f, h); for (int k = -2; k <= 2; k++) g.Box(V3(k * 1.36f, 0.58f, 2.52f), V3(1.1f, 0.6f, 0.05f), Mul(w, 0.75f), 0);
            g.Box(V3(0, 2.2f, -2.17f), V3(7.2f, 3.8f, 0.06f), Mul(E(hot), 0.34f), 0); for (int j = 0; j < 3; j++) { float y = 1.1f + j * 0.85f; g.Box(V3(0, y, -1.95f), V3(6.8f, 0.08f, 0.45f), dk, 0); for (int k = 0; k < 11; k++) Goods(kind, V3(-3.0f + k * 0.6f + r.F(-0.08f, 0.08f), y + 0.05f, -1.9f), r); }
            for (int k = 0; k < 4; k++) if (k != 1 && k != 2) Goods(kind, V3(-2.7f + k * 1.8f, 1.23f, 2.2f), r, 1.5f); foreach (float x in new[] { -2f, 2f }) { g.Use(Mat.Solid).Bar(V3(x, 4.0f, 0.4f), V3(x, 3.2f, 0.4f), 0.03f, Iron); g.Ball(V3(x, 3.1f, 0.4f), Vector3.one * 0.18f, so, so, 8, 5); g.Use(Mat.Glow).Halo(V3(x, 3.1f, 0.4f), 1.8f, Hex(soft, 1), 0.5f); }
            g.Use(Mat.Solid).Soft(V3(0, 4.35f, 0.1f), V3(8.9f, 0.4f, 6.0f), Mul(w, 1.3f), 0.1f); g.Soft(V3(0, 5.2f, 2.5f), V3(7.4f, 1.5f, 0.35f), ink, 0.08f); foreach (float y in new[] { 4.52f, 5.88f }) g.Bar(V3(-3.6f, y, 2.7f), V3(3.6f, y, 2.7f), 0.09f, so); foreach (float x in new[] { -3.6f, 3.6f }) g.Bar(V3(x, 4.5f, 2.7f), V3(x, 5.9f, 2.7f), 0.09f, so);
            foreach (float x in new[] { -3f, 3f }) g.Bar(V3(x, 4.5f, 2.3f), V3(x, 5.6f, 0.4f), 0.1f, Iron); Text(ShopName[kind], V3(0, 5.2f, 2.72f), Vector3.left, 1.02f, hot, 2.0f); g.SoftQuad(V3(0, 5.2f, 2.8f), V3(6, 0, 0), V3(0, 1.9f, 0), Hex(hot, 1), 0.2f); g.SoftQuad(V3(0, 2.4f, 2.0f), V3(4, 0, 0), V3(0, 1.8f, 0), Hex(soft, 1), 0.10f);
            foreach (float s in new[] { -1f, 1f }) Poster(V3(s * 4.02f, 1.9f, -0.4f), Vector3.right * s, r, 1.5f);
            float px = kind == 1 ? 5.1f : -5.1f, tip; // on the side of the bigger street
            {   // tower sign with the name on all four sides, the turning symbol on top
                int n = ShopName[kind].Length; float lh = n > 4 ? 0.95f : 1.15f, len = n * lh * 1.32f, y0 = 3.0f, y1 = y0 + len + 0.7f; g.Use(Mat.Solid).Soft(V3(px, 0.35f, 1.6f), V3(1.7f, 0.7f, 1.7f), Stone, 0.08f); g.Box(V3(px, 1.8f, 1.6f), V3(0.5f, 2.6f, 0.5f), Iron); g.Soft(V3(px, (y0 + y1) / 2, 1.6f), V3(1.45f, y1 - y0, 1.45f), ink, 0.1f);
                foreach (float x in new[] { -0.74f, 0.74f }) foreach (float z in new[] { -0.74f, 0.74f }) g.Bar(V3(px + x, y0, 1.6f + z), V3(px + x, y1, 1.6f + z), 0.12f, h); for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); TextV(ShopName[kind], V3(px, y1 - 0.35f, 1.6f) + q * V3(0, 0, 0.78f), q * Vector3.left, lh, soft, 1.9f); }
                tip = y1 + 3.1f; g.Use(Mat.Solid).Bar(V3(px, y1, 1.6f), V3(px, tip - 1.8f, 1.6f), 0.25f, Iron); g.Use(Mat.Glow).Halo(V3(px, (y0 + y1) / 2, 1.6f), 5.5f, Hex(hot, 1), 0.3f); Block(Off(c, yaw, px, 1.6f), V2(1.5f, 1.5f), yaw, true);
            }
            g.Use(Mat.Solid);
            if (kind == 0) foreach (float x in new[] { -3.2f, 3.2f })
            {   // coils with an arc between them
                g.Lathe(new[] { V2(0.5f, 4.5f), V2(0.42f, 4.9f), V2(0.2f, 5.0f), V2(0.16f, 7.0f) }, 10, Iron, V3(x, 0, -1.4f)); for (int k = 0; k < 5; k++) g.Lathe(new[] { V2(0.2f, 5.1f + k * 0.38f), V2(0.36f, 5.2f + k * 0.38f), V2(0.2f, 5.3f + k * 0.38f) }, 10, S("#d08a3a"), V3(x, 0, -1.4f)); g.Ball(V3(x, 7.25f, -1.4f), Vector3.one * 0.45f, so, h, 10, 7); g.Use(Mat.Glow).Halo(V3(x, 7.25f, -1.4f), 3.2f, Hex(hot, 1), 0.6f); g.Use(Mat.Solid);
                if (x < 0) { var z = new List<Vector3>(); for (int k = 0; k <= 12; k++) z.Add(V3(-3.2f + k * 6.4f / 12, 7.25f + (k % 12 == 0 ? 0 : (k % 2 * 2 - 1) * r.F(0.15f, 0.45f)), -1.4f + r.F(-0.15f, 0.15f))); g.Tube(z, 0.05f, 4, E("#d8f8ff")); }
            }
            if (kind == 1)
            {
                foreach (float x in new[] { -2.9f, 2.9f }) { g.Box(V3(x, 5.6f, -1.5f), V3(1.3f, 2.6f, 1.3f), C("#7a3a2c")); g.Soft(V3(x, 6.95f, -1.5f), V3(1.6f, 0.3f, 1.6f), C("#94604a"), 0.06f); Flame(V3(x, 7.05f, -1.5f), 1.7f); }
                foreach (float x in new[] { -4.7f, 4.7f }) { g.Lathe(new[] { V2(0.4f, 0), V2(0.12f, 0.25f), V2(0.12f, 0.9f), V2(0.5f, 1.15f), V2(0.55f, 1.35f), V2(0.45f, 1.35f) }, 10, Iron, V3(x, 0, 3.3f)); Flame(V3(x, 1.25f, 3.3f), 1.1f); Block(Off(c, yaw, x, 3.3f), V2(0.6f, 0.6f), yaw); }
            }
            if (kind == 2)
            {
                g.Lathe(new[] { V2(2.5f, 4.5f), V2(2.5f, 5.2f), V2(2.65f, 5.25f), V2(2.65f, 5.45f) }, 18, Mul(w, 1.5f), V3(0, 0, -0.6f)); g.Ball(V3(0, 5.4f, -0.6f), V3(2.45f, 1.7f, 2.45f), S("#8a78d8"), S("#4a3a90"), 18, 6, 0); for (int k = 0; k < 9; k++) { float a = k * 0.7f; g.Push(V3(0, 5.4f, -0.6f), new Vector3(0, a * Mathf.Rad2Deg, 0)); Star(V3(0, 0.75f + k % 3 * 0.35f, 2.27f - k % 3 * 0.33f), 0.2f, so); g.Pop(); }
            }
            var sign = Alone(() => { g.Use(Mat.Solid); if (kind == 0) Bolt(); else if (kind == 1) Flame(V3(0, -2.4f, 0), 5.0f, true); else Crescent(); g.Use(Mat.Glow).Halo(Vector3.zero, 7.5f, Hex(hot, 1), 0.55f); }); var sp = Off(c, yaw, px, 1.6f); movers.Add(new Mover { name = "Shop sign " + kind, shop = kind, at = V3(sp.x, tip, sp.y), axis = Vector3.up, speed = 38, turn = sign, yaw = yaw });
            // light column over the roofs and light on the pavement
            At(c, yaw, Mat.Glow, 0); g.Cone(V3(px, tip, 1.6f), V3(px, 75, 1.6f), 1.5f, 3.4f, Hex(hot, 1), 0.55f); g.Cone(V3(px, tip, 1.6f), V3(px, 60, 1.6f), 0.5f, 1.2f, Hex(soft, 1), 0.5f); g.SoftQuad(V3(0, K + 0.05f, 6.6f), V3(4.6f, 0, 0), V3(0, 0, 4.2f), Hex(hot, 1), 0.22f);
            foreach (float x in new[] { -2.6f, 0, 2.6f }) Light(Off(c, yaw, x, 3.6f), x == 0 ? soft : hot, 11, 1.5f); Light(Off(c, yaw, 0, 8), hot, 13, 1.0f); Light(Off(c, yaw, 0, -4), hot, 9, 0.9f);
            Block(c, V2(8.4f, 5.4f), yaw, true); Vector2 a0 = Off(c, yaw, -4, -2.5f), a1 = Off(c, yaw, 4, 2.5f); heights.Stamp(RectP(Mathf.Min(a0.x, a1.x), Mathf.Min(a0.y, a1.y), Mathf.Max(a0.x, a1.x), Mathf.Max(a0.y, a1.y)), 4.5f); map.Shops.Add(new CityMap.Shop { Pos = Off(c, yaw, 0, 4.7f), Yaw = (yaw + 180) % 360, Keeper = Off(c, yaw, 0, 0.8f) });
        }
        // A quiet corner to sit in, along the back of the empty place; its middle stays open.
        static void ShopRest(int kind, Vector2 c, float yaw)
        {
            var r = new Rnd(330 + kind); int pal = new[] { 3, 1, 2 }[kind]; string flower = new[] { "#8fd8ff", "#ffb04a", "#d8b8ff" }[kind]; bool cyber = levelId == 3;
            if (cyber) CyLamp(Off(c, yaw, 0, -2.9f), yaw); else StreetLamp(Off(c, yaw, 0, -2.9f), yaw, 0);
            foreach (float s in new[] { -1f, 1f }) { Bench(Off(c, yaw, s * 1.7f, -2.7f), yaw); Planter(Off(c, yaw, s * 4.2f, -2.8f), yaw, 2.4f, flower); if (cyber) CyPlanter(Off(c, yaw, s * 5.2f, 0.6f), pal, r, ShopHot[kind]); else Tree(Off(c, yaw, s * 5.2f, 0.4f), pal, 1, r); }
        }
        static void Goods(int kind, Vector3 p, Rnd r, float s = 1)
        {   // small glowing things on the shelves
            var c = E(r.P(0.5f) ? ShopHot[kind] : ShopSoft[kind]); g.Use(Mat.Prop); g.Push(p, new Vector3(0, r.F(-25, 25), 0), s * 0.36f);
            if (kind == 0) { g.Cyl(Vector3.zero, V3(0, 0.9f, 0), 0.3f, 7, Iron); g.Cyl(V3(0, 0.2f, 0), V3(0, 0.75f, 0), 0.32f, 7, c, false); g.Cyl(V3(0, 0.9f, 0), V3(0, 1.05f, 0), 0.12f, 6, Gold); }
            else if (kind == 1) { g.Lathe(new[] { V2(0.25f, 0), V2(0.42f, 0.35f), V2(0.35f, 0.7f), V2(0.14f, 0.85f), V2(0.14f, 1.05f), V2(0, 1.06f) }, 8, c); g.Cyl(V3(0, 1.05f, 0), V3(0, 1.2f, 0), 0.17f, 6, Wood); }
            else { g.Ball(V3(0, 0.55f, 0), Vector3.one * 0.42f, c, c, 8, 5); g.Cyl(Vector3.zero, V3(0, 0.18f, 0), 0.32f, 0.2f, 7, Gold, Gold); }
            g.Pop(); g.Use(Mat.Solid);
        }
        static void Bolt()
        {
            foreach (var (k, col, d) in new[] { (1.14f, "#38dcff", 0.34f), (1f, "#ffe14a", 0.5f) }) { g.Slab(new[] { V2(0.35f, 2.5f) * k, V2(-1.25f, -0.35f) * k, V2(0.1f, -0.35f) * k, V2(1.45f, 2.5f) * k }, 0, d, E(col)); g.Slab(new[] { V2(-0.25f, 0.45f) * k, V2(-0.85f, -2.7f) * k, V2(1.45f, 0.45f) * k }, 0, d * 0.98f, E(col)); }
        }
        static void Crescent()
        {
            const int n = 16; Vector2 P(float t, bool outer) { float a = Mathf.Lerp(outer ? 51.2f : 73.5f, outer ? 308.8f : 286.5f, t) * Mathf.Deg2Rad; var d = V2(Mathf.Cos(a), Mathf.Sin(a)); return outer ? d * 2.4f : d * 1.95f + V2(0.95f, 0); } // two circles that meet in the tips
            for (int i = 0; i < n; i++) g.Slab(new[] { P(i / (float)n, true), P((i + 1f) / n, true), P((i + 1f) / n, false), P(i / (float)n, false) }, 0, 0.55f, E("#f6eeff")); Star(V3(1.15f, 0.55f, 0), 0.75f, E("#b088ff")); Star(V3(1.75f, -1.0f, 0), 0.42f, E("#ffe9b0"));
        }
        static void Star(Vector3 c, float s, Color col) { g.Push(c); for (int k = 0; k < 4; k++) { var d = V2(Mathf.Sin(k * Mathf.PI / 2), Mathf.Cos(k * Mathf.PI / 2)); var e = new Vector2(d.y, -d.x); g.Slab(new[] { d * s, (d + e) * s * 0.24f, Vector2.zero, (d - e) * s * 0.24f }, 0, 0.12f, col); } g.Pop(); }
        // Painted fire: three nested tongues, standing on p. crossed: the same again across, for small fires seen from all sides
        static void Flame(Vector3 p, float s, bool sign = false)
        {
            for (int f = 0; f < (sign ? 1 : 2); f++)
            {
                g.Push(p, new Vector3(0, f * 90, 0), s / 2.5f); int i = 0; foreach (var (k, col) in new[] { (1f, "#ff4216"), (0.7f, "#ff941e"), (0.42f, "#ffe65a") })
                {
                    float d = 0.2f + i++ * 0.12f; var c = E(col); g.Slab(new[] { V2(-0.62f, 0) * k, V2(-0.95f, 0.65f) * k, V2(-0.5f, 1.35f) * k, V2(0.5f, 1.35f) * k, V2(0.95f, 0.65f) * k, V2(0.62f, 0) * k }, 0, d, c);
                    g.Slab(new[] { V2(-0.5f, 1.3f) * k, V2(-0.08f, 2.5f) * k, V2(0.42f, 1.3f) * k }, 0, d, c); g.Slab(new[] { V2(-0.95f, 0.6f) * k, V2(-0.98f, 1.75f) * k, V2(-0.3f, 1.2f) * k }, 0, d, c); g.Slab(new[] { V2(0.95f, 0.6f) * k, V2(0.9f, 2.0f) * k, V2(0.2f, 1.25f) * k }, 0, d, c);
                }
                g.Pop();
            }
            if (!sign) { g.Use(Mat.Glow).Halo(p + Vector3.up * s * 0.45f, s * 1.5f, Hex("#ff7a2a", 1), 0.6f); g.Use(Mat.Solid); }
        }
    }
}

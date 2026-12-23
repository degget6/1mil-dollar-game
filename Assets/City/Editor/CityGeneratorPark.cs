using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 4, the abandoned amusement park "One more go": plan, light, fence and woods. x east, z north, -150..150.
    // She starts at the ticket gates in the south. The carousel stands at 0,0, promenades lead to the haunted house (west), the big wheel (east) and the forecourt of the circus with the rocket gate (north).
    // Corners: cups and shooting gallery (south-west), coaster (south-east), pond (north-west), bumper cars and chain swing (north-east). Everything between the paths is dead lawn, free to walk.
    public static partial class CityGenerator
    {
        static readonly Zone
            PkWarm = new() { walls = new[] { "#5a4a52" }, neon = new[] { "#ffc46a" }, slab = "#545468", lamp = "#ffb45c" },
            PkSick = new() { walls = new[] { "#4a5a4a" }, neon = new[] { "#a6ff4a" }, slab = "#545468", lamp = "#a4f060" },
            PkRed = new() { walls = new[] { "#5a4048" }, neon = new[] { "#ff5a3a" }, slab = "#545468", lamp = "#ff8a56" };
        static Zone PkZone(Vector2 p) => p.x < -60 && p.y > -50 ? PkSick : p.y > 48 && p.x < 66 || p.x > 60 && p.y < -50 ? PkRed : PkWarm;

        static Level ParkLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -118), build = ParkCity, zone = PkZone, district = p => (PkZone(p).walls, 1, 1, 0), minPlaces = 38, ground = C("#3f4234"), groundType = 3,
            doorFrame = PkDoorFrame, doorLeaf = PkDoorLeaf, doorLight = "#bfe0ff", doorLight2 = "#6a8aff",
            places = new[] { V2(0, -78), V2(0, -48), V2(-34, -120), V2(34, -120), V2(-40, -100), V2(40, -100), V2(0, 26), V2(26, 0), V2(-26, 0), V2(0, -24), V2(0, 50), V2(-60, 0), V2(60, 0), V2(-40, 70), V2(0, 70), V2(30, 74), V2(52, 60), V2(8, 104), V2(52, 112), V2(-56, 112), V2(-92, 0), V2(-98, 26), V2(-98, -26), V2(-130, 34), V2(-130, -34), V2(88, 0), V2(122, 22), V2(106, -24), V2(134, 0), V2(132, -40), V2(-78, -78), V2(-124, -78), V2(-124, -118), V2(-76, -118), V2(-60, -40), V2(-40, -62), V2(78, -78),
                V2(110, -84), V2(76, -112), V2(128, -60), V2(40, -62), V2(56, 36), V2(-56, 36), V2(-78, 78), V2(-128, 78), V2(-104, 126), V2(-72, 112), V2(74, 66), V2(110, 78), V2(82, 112), V2(112, 114), V2(134, 134), V2(26, 138), V2(130, 46), V2(-28, 40), V2(-48, 138) },
            materials = m =>
            {
                var gl = Material_("City4 Glow", "Night/ParkGlow"); gl.SetTexture("_Glyphs", m[Mat.Glow].GetTexture("_Glyphs")); m[Mat.Glow] = gl; m[Mat.Skyline] = Material_("City4 Skyline", "Night/Skyline");
            },
            mood = l =>
            {
                var sky = l.sky = Material_("City4 Sky", "Night/Sky"); sky.SetColor("_Top", C("#090d18")); sky.SetColor("_Mid", C("#1a2836")); sky.SetColor("_Hor", C("#465a52")); sky.SetColor("_MoonCol", C("#eef2b4")); sky.SetFloat("_MoonRadius", 10);
                sky.SetVector("_Halo", new Vector4(0.26f, 0.34f, 0.17f)); sky.SetVector("_CloudA", new Vector4(0.02f, 0.035f, 0.04f)); sky.SetVector("_CloudB", new Vector4(0.20f, 0.24f, 0.13f)); Material_("City4 Skyline", "Night/Skyline").SetVector("_Haze", new Vector4(0.032f, 0.056f, 0.058f));
                l.fog = C("#2b3c40"); l.fogStart = 16; l.fogEnd = 210; l.ambientSky = C("#62748a"); l.ambientSide = C("#565e70"); l.ambientGround = C("#403a42"); l.moon.color = C("#b0cccc"); l.moon.intensity = 0.85f;
            }
        };

        static void ParkCity()
        {
            PkPlan(); GroundMeshes(); PkFloors(); PkEdge(); PkSkyline(); Door(V2(30, 100), 180);
            PkGates(); PkCarousel(); PkTent(V2(-24, 110)); PkRocket(V2(30, 122)); PkWheel(V2(106, 2)); PkHouse(V2(-132, 2)); PkCups(V2(-100, -98)); PkGallery(V2(-101, -137)); PkCoaster(); PkPond(V2(-104, 106)); PkShip(V2(-104, 78)); PkBumpers(V2(112, 114)); PkSwing(V2(84, 82)); PkHead(V2(-68, -38), 40);
            PkDress(); PkLawn();
        }

        static void PkPlan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear(); Color c = C(PkWarm.slab); void W(float x0, float z0, float x1, float z1) => Up(RectP(x0, z0, x1, z1), c); // one colour and one type: they overlap
            W(-50, -141, 50, -92); W(-10, -94, 10, -36); Up(Oval(Vector2.zero, 42, 42, 64), c); W(-10, 36, 10, 58); W(-58, 54, 60, 86); W(18, 84, 42, 101);
            W(-80, -9, -36, 9); W(-122, -32, -78, 36); W(36, -9, 76, 9); W(74, -34, 138, 38);
            foreach (float a in new[] { 45f, 135, 225, 315 }) Up(new[] { Off(Pol(a, 38), a, -4.5f, 0), Off(Pol(a, 38), a, 4.5f, 0), Off(Pol(a, 99), a, 4.5f, 0), Off(Pol(a, 99), a, -4.5f, 0) }, c);
            foreach (float sx in new[] { -1f, 1f }) { foreach (float sz in new[] { -1f, 1f }) W(sx < 0 ? -136 : 66, sz < 0 ? -136 : 64, sx < 0 ? -66 : 136, sz < 0 ? -64 : 136); W(sx * 104 - 6, -66, sx * 104 + 6, -30); W(sx * 104 - 6, 34, sx * 104 + 6, 66); W(sx < 0 ? -68 : 48, -124, sx < 0 ? -48 : 68, -112); W(sx < 0 ? -68 : 58, 68, sx < 0 ? -56 : 68, 80); }
            foreach (float s in new[] { -1f, 1f }) { map.Stamp(V2(0, s * 147), V2(300, 6), 0, 3); map.Stamp(V2(s * 147, 0), V2(6, 300), 0, 3); }
        }
        // open ways: nothing may stand here
        static void PkFloors()
        {
            Color red = C("#8c3a38"), sand = C("#6a5a48"), line = C("#a89a7c"); void Edge(Vector2 a, Vector2 b) { float L = (b - a).magnitude; var d = (b - a) / L; for (float t = 0; t < L - 1; t += 3.2f) Strip(a + d * t, a + d * (t + 1.9f), 0.34f, K + 0.02f, (int)(t / 3.2f) % 2 == 0 ? red : line, 5); }
            Poly(Oval(Vector2.zero, 38, 38, 64), K + 0.012f, sand, 2); foreach (float a in new[] { 0f, 90, 180, 270 }) foreach (float s in new[] { -1f, 1f }) Edge(Off(Pol(a, 43), a, s * 8.4f, 0), Off(Pol(a, a == 180 ? 91 : a == 0 ? 53 : 73), a, s * 8.4f, 0));
            foreach (float a in new[] { 45f, 135, 225, 315 }) { Keep(Pol(a, 66), V2(8, 60), a); foreach (float s in new[] { -1f, 1f }) Edge(Off(Pol(a, 43), a, s * 3.6f, 0), Off(Pol(a, 90), a, s * 3.6f, 0)); }
            Poly(RectP(-54, 58, 56, 82), K + 0.012f, C("#66504a"), 6); foreach (float z in new[] { 58.4f, 81.6f }) Edge(V2(-54, z), V2(56, z)); Poly(Oval(V2(106, 2), 27, 27, 40), K + 0.012f, C("#5e5148"), 7); Poly(Oval(V2(-100, 2), 19, 28, 40), K + 0.012f, C("#4a5046"), 6); Poly(Oval(V2(-100, -98), 17, 17, 40), K + 0.012f, C("#664a4c"), 7); Poly(Oval(V2(101, -92), 22, 15, 40), K + 0.012f, C("#5e4a48"), 7); foreach (float rr in new[] { 14f, 5 }) CyCircle(V2(101, -92), rr, 0.3f, line, 5, K + 0.022f, 36); Poly(Oval(V2(84, 82), 13, 13, 32), K + 0.012f, C("#5c4a56"), 7);
            Poly(RectP(-46, -138, 46, -98), K + 0.012f, C("#5c524c"), 6); foreach (float s in new[] { -1f, 1f }) Edge(V2(s * 10, -137), V2(s * 10, -99));
            Keep(V2(0, -75), V2(14, 74)); Keep(V2(0, -120), V2(16, 40)); Keep(V2(0, 48), V2(14, 22)); Keep(V2(-60, 0), V2(40, 12)); Keep(V2(58, 0), V2(36, 12)); Keep(V2(4, 70), V2(96, 16)); foreach (float s in new[] { -1f, 1f }) { Keep(V2(s * 104, -48), V2(8, 32)); Keep(V2(s * 104, 50), V2(8, 28)); Keep(V2(s * 58, -118), V2(22, 8)); Keep(V2(s * 63, 74), V2(16, 8)); }
        }

        static void PkEdge()
        {   // board fence, 4 m, crooked, with posters and what is left of the bulbs
            var r = new Rnd(701); string[] cols = { "#6a3038", "#6e6656", "#34504c", "#54424a" }; int n = 0;
            for (int side = 0; side < 4; side++) for (float t = -141; t < 144; t += 6, n++)
            {
                float yaw = side * 90; var p = Off(Pol(yaw + 180, 144.2f), yaw, t, 0); if (side == 0 && Mathf.Abs(t) < 9) continue; At(p, yaw, Mat.Solid, 0); Color c = Mul(C(cols[(n + side) % 4]), r.F(0.8f, 1.1f)); float h = r.F(3.7f, 4.4f), lean = r.F(-1.6f, 1.6f); g.Push(Vector3.zero, new Vector3(r.F(-2, 3), 0, lean));
                g.Box(V3(0, h / 2, 0), V3(6.04f, h, 0.16f), c, 5, 0.6f); for (int k = 0; k < 4; k++) g.Box(V3(-2.3f + k * 1.5f, h / 2, 0.085f), V3(0.07f, h, 0.02f), Mul(c, 0.4f), 13); foreach (float y in new[] { 0.7f, h - 0.5f }) g.Box(V3(0, y, 0.12f), V3(6, 0.22f, 0.1f), Mul(c, 0.7f), 4);
                if (r.P(0.5f)) { g.Use(Mat.Small); float x = r.F(-1.8f, 1.8f); Poster(V3(x, 1.9f, 0.18f), Vector3.forward, r, 1.5f); if (r.P(0.5f)) Poster(V3(x + (x > 0 ? -1.6f : 1.6f), 1.8f, 0.18f), Vector3.forward, r, 1.3f); g.Use(Mat.Solid); } g.Pop(); g.Box(V3(-3, 2.3f, 0.05f), V3(0.3f, 4.6f, 0.36f), PkInk);
                if (n % 3 == 0) { string l = PkBulbs[n / 3 % 4]; bool on = r.P(0.6f); PkBulb(V3(-3, 4.8f, 0.05f), l, on, 0.2f); if (on) Light(Off(p, yaw, -3, 1.2f), l, 9, 0.9f); }
            }
            {   // the way out, locked
                At(V2(0, -144.2f), 0, Mat.Solid, 0); foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 8.4f, 3.4f, 0), V3(1.4f, 6.8f, 1.2f), C("#6a3038")); g.Ball(V3(s * 8.4f, 7.2f, 0), Vector3.one * 0.6f, S("#a07a34"), S("#5a4420"), 9, 5); for (int k = 0; k <= 16; k++) g.Bar(V3(s * (0.1f + k * 0.47f), 0.1f, 0), V3(s * (0.1f + k * 0.47f), 4.6f + 0.5f * Mathf.Sin(k * 0.2f), 0), 0.09f, PkInk); foreach (float y in new[] { 0.5f, 2.4f, 4.3f }) g.Bar(V3(s * 0.1f, y, 0), V3(s * 7.8f, y, 0), 0.12f, PkInk); }
                PkBoard(V3(0, 6.4f, 0.1f), 15, 1.5f, "ВИХІД НА ОБІДІ З 1987 РОКУ", "#ffc46a"); foreach (float x in new[] { -5f, 5 }) Light(V2(x, -141), "#ffb45c", 10, 1.0f);
            }
        }

        static void PkSkyline()
        {   // bare trees and firs in three layers, humps of a dead coaster in the east and west. The moon in the north stays free
            var r = new Rnd(711); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, col, haze) in new[] { (151f, 8f, 13f, "#0c1318", 0.1f), (166f, 11f, 19f, "#121d24", 0.35f), (200f, 17f, 28f, "#1a2a30", 0.6f), (250f, 26f, 42f, "#243640", 0.8f) }) for (float a = 0; a < 360;)
            {
                var ax = Dir(a); float w = r.F(4.5f, 8) * R / 160, far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg * 0.62f, off = Mathf.Abs(Mathf.DeltaAngle(a, 0)), h = r.F(h0, h1); if (off < 24) h = Mathf.Min(h, far * Mathf.Tan(Mathf.Lerp(4.4f, 9, off / 24) * Mathf.Deg2Rad));
                Vector2 d = Dir(a), c = d * (far + r.F(-3, 5)), s = new Vector2(d.y, -d.x); float seed = Mathf.Floor(r.F(1, 200)); Color cc = Mul(C(col), r.F(0.85f, 1.15f)); var nn = V3(-d.x, 0, -d.y);
                void T(float x0, float y0, float x1, float y1, float x2, float y2) { int i = 0; foreach (var (x, y) in new[] { (x0, y0), (x1, y1), (x2, y2) }) i = g.V(V3(c.x + s.x * x, y, c.y + s.y * x), nn, cc, new Vector4(x + 30, -1, seed, haze)); g.T(i - 2, i - 1, i); }
                if (r.P(R < 160 ? 0.25f : 0.8f)) for (int k = 0; k < 3; k++) T(-w * (0.55f - k * 0.13f), h * k * 0.27f - 1, w * (0.55f - k * 0.13f), h * k * 0.27f - 1, r.F(-0.2f, 0.2f), h * (0.5f + k * 0.25f)); // fir
                else { T(-0.5f, -1, 0.5f, -1, 0.3f, h); for (int k = 0; k < 7; k++) { float y = h * r.F(0.3f, 0.8f), q = (k % 2 == 0 ? 1 : -1) * r.F(1.2f, 3.4f); T(0, y - 0.25f, 0, y + 0.25f, q, y + Mathf.Abs(q) * r.F(0.5f, 1)); T(q * 0.5f, y + 0.3f, q * 0.5f, y + 0.7f, q * 0.75f, y + 2.4f); } } // bare
                a += da;
            }
            foreach (float s in new[] { -1f, 1f }) { float Y(float z) => 20 + 13 * Mathf.Sin(z * 0.045f + s) + 5 * Mathf.Sin(z * 0.1f); var c = Mul(C("#1c2c34"), 1); void Q(float z0, float y0, float z1, float y1, float th) { var n = V3(-s, 0, 0); var uv = new Vector4(30, -1, 5, 0.5f); int i = g.V(V3(s * 180, y0, z0), n, c, uv); g.V(V3(s * 180, y0 + th, z0), n, c, uv); g.V(V3(s * 180, y1 + th, z1), n, c, uv); g.V(V3(s * 180, y1, z1), n, c, uv); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3); } for (float z = -110; z < 100; z += 5) { Q(z, Y(z), z + 5, Y(z + 5), 0.9f); Q(z, 0, z + 0.5f, 0, Y(z)); Q(z, Y(z) * 0.5f, z + 5, Y(z + 5) - 1, 0.35f); } }
        }

        static void PkDress()
        {   // lamps, poles with strings, booths, benches
            var r = new Rnd(721);
            foreach (float a in new[] { 0f, 90, 180, 270 }) for (float d = 48; d < (a == 180 ? 92 : a == 0 ? 54 : 74); d += 15) foreach (float s in new[] { -1f, 1f }) PkLamp(Off(Pol(a, d + (s > 0 ? 5 : 0)), a, s * 9.3f, 0), r.F(0, 360), null, r.P(0.2f), r);
            foreach (float a in new[] { 45f, 135, 225, 315 }) foreach (float d in new[] { 50f, 64, 78 }) { float s = d == 64 ? 1 : -1; PkLamp(Off(Pol(a, d), a, s * 5.2f, 0), a, null, d == 64 && a > 200, r); }
            foreach (var (x, z) in new[] { (-28f, -106f), (28f, -106f), (-28f, -132f), (28f, -132f), (-46f, -118f), (46f, -118f), (-56f, -110f), (58f, -126f), (-56f, 60f), (-56f, 82f), (-20f, 56f), (20f, 56f), (56f, 60f), (54f, 84f), (12f, 88f), (46f, 92f), (4f, 134f), (50f, 124f), (-52f, 126f), (-80f, 30f), (-80f, -28f), (-98f, 34f), (-112f, -30f), (-110f, 40f), (-98f, 56f), (-98f, -44f), (-110f, -56f), (76f, 32f), (76f, -30f), (134f, 34f), (134f, -30f), (98f, 44f), (110f, 58f), (98f, -42f), (110f, -58f), (106f, 34f), (106f, -31f),
                (-70f, -70f), (-132f, -70f), (-132f, -104f), (-72f, -104f), (-72f, -130f), (-130f, -130f), (-104f, -70f), (70f, -72f), (100f, -70f), (120f, -96f), (72f, -100f), (92f, -100f), (-70f, 68f), (-132f, 68f), (-72f, 96f), (-72f, 130f), (-104f, 132f), (-132f, 124f), (68f, 68f), (100f, 68f), (132f, 68f), (70f, 104f), (72f, 130f), (132f, 90f), (90f, 96f) }) PkLamp(V2(x, z), r.F(0, 360), null, r.P(0.15f), r);
            // ring of poles round the carousel, strings to its top and between them
            var top = V3(0, 11.2f, 0); for (int k = 0; k < 10; k++) { Vector2 p = Pol(k * 36 + 18, 24), q = Pol(k * 36 + 54, 24); PkPole(p, 6.6f); if (k != 3 && k != 7) PkString(V3(p.x, 6.4f, p.y), top + V3(Pol(k * 36 + 18, 3).x, 0, Pol(k * 36 + 18, 3).y), 1.1f, r, 1.5f); if (k == 5) PkTorn(V3(p.x, 6.4f, p.y), r); else PkString(V3(p.x, 6.4f, p.y), V3(q.x, 6.4f, q.y), 1.0f, r, 1.4f); }
            // strings over the promenades and the forecourt
            foreach (float z in new[] { -88f, -74, -60, -46 }) { foreach (float s in new[] { -1f, 1f }) PkPole(V2(s * 8.2f, z), 7); if (z == -60) { PkTorn(V3(-8.2f, 6.8f, z), r); PkTorn(V3(8.2f, 6.8f, z), r); } else PkString(V3(-8.2f, 6.8f, z), V3(8.2f, 6.8f, z), 1.0f, r); }
            foreach (float s in new[] { -1f, 1f }) foreach (float d in new[] { 46f, 58, 70 }) { foreach (float o in new[] { -1f, 1f }) PkPole(V2(s * d, o * 8.2f), 7); if (d == 58 && s < 0) PkTorn(V3(s * d, 6.8f, 8.2f), r); else PkString(V3(s * d, 6.8f, -8.2f), V3(s * d, 6.8f, 8.2f), 1.0f, r); }
            var f = new[] { V2(-50, 57), V2(-30, 57), V2(-12, 57), V2(12, 57), V2(30, 57), V2(48, 57) }; var b = new[] { V2(-50, 84.5f), V2(0, 84.5f), V2(14, 84.5f), V2(48, 84.5f) }; foreach (var p in f) PkPole(p, 7.4f); foreach (var p in b) PkPole(p, 7.4f); foreach (var (i, j) in new[] { (0, 0), (1, 0), (2, 1), (3, 2), (4, 3), (5, 3) }) PkString(V3(f[i].x, 7.2f, f[i].y), V3(b[j].x, 7.2f, b[j].y), 1.6f, r, 1.7f);
            foreach (var (x, z, y, c, gl, w, bad) in new[] { (-14f, -80f, 90f, "#8c2f38", "#ffc46a", "ПОПКОРН ВЧОРАШНІЙ", 0), (14.2f, -70f, 270f, "#3a5a58", "#a6ff4a", "ЛИМОНАД СУХИЙ", 1), (-14f, -50f, 90f, "#8a6a34", "#ffc46a", "ЗДАЧІ НЕМА", 1), (14f, -46f, 270f, "#7a3a58", "#ff8a56", "ВАТА З ВАТИ", 0),
                (-24f, 24f, 135f, "#7a3a58", "#ff8a56", "СОЛОДКА ПАМ'ЯТЬ", 0), (24f, 24f, 225f, "#3a5a58", "#ffc46a", "МОРОЗИВО ГАРЯЧЕ", 1), (25f, -25f, 315f, "#8c2f38", "#ffc46a", "СУВЕНІРИ З ПИЛУ", 0), (-25f, -25f, 45f, "#8a6a34", "#a6ff4a", "НАПІЙ НЕВІДОМИЙ", 0), (-20f, 90f, 0f, "#8c2f38", "#ffc46a", "", 9),
                (56f, 68f, 270f, "#8c2f38", "#ffc46a", "КАСА ЦИРКУ", 0), (-55f, 72f, 90f, "#7a3a58", "#ff8a56", "НОСИ НА ПРОКАТ", 0), (-84f, 20f, 270f, "#3a5a58", "#a6ff4a", "АПТЕКА СМІЛИВИХ", 0), (-84f, -20f, 270f, "#8a6a34", "#a6ff4a", "КРИКИ НА ЗАМОВЛЕННЯ", 0), (78f, 20f, 90f, "#8c2f38", "#ffc46a", "КАСА КОЛЕСА", 0), (78f, -20f, 90f, "#7a3a58", "#ff8a56", "ПОНЧИК БЕЗ ДІРКИ", 1),
                (-74f, -92f, 270f, "#8c2f38", "#ffc46a", "ЧАЙ БЕЗ ЧАЮ", 0), (-130f, -92f, 90f, "#3a5a58", "#ffc46a", "ЗАГУБЛЕНІ ЧЕРЕВИКИ", 1), (74f, -92f, 90f, "#8a6a34", "#ff8a56", "ФОТО З ПЕРЕЛЯКУ", 0), (-74f, 84f, 270f, "#3a5a58", "#a6ff4a", "РЯТУВАЛЬНІ КРУГИ", 0), (74f, 96f, 45f, "#8c2f38", "#ffc46a", "ПРАВА ЗА 5 ХВИЛИН", 0) }) if (bad < 9) PkBooth(V2(x, z), y, c, gl, w, bad == 1, r);
            foreach (var (x, z, y) in new[] { (-20f, -30f, 30f), (20f, 31f, 210f), (31f, -14f, 280f), (-31f, 14f, 100f), (-32f, -14f, 80f), (32f, 14f, 260f), (-12f, -58f, 90f), (12f, -84f, 270f), (-46f, -106f, 90f), (46f, -106f, 270f), (-36f, 57f, 0f), (36f, 57f, 0f), (-82f, 10.6f, 180f), (-82f, -10.6f, 0f), (80f, 10.8f, 180f), (80f, -10.8f, 0f), (-84f, -112f, 270f), (-116f, -112f, 60f), (-80f, 104f, 270f), (-104f, 88f, 180f), (70f, 88f, 90f), (92f, 72f, 180f), (112f, 70f, 0f), (96f, -90f, 0f) }) Bench(V2(x, z), y);
            foreach (var (x, z) in new[] { (-16f, -100f), (16f, -100f), (-13f, -40f), (30f, 26f), (-30f, -26f), (-12f, 44f), (12f, 52f), (-86f, 36f), (86f, -28f), (-90f, -78f), (90f, -76f), (-92f, 70f), (74f, 74f), (124f, 72f) }) Column(V2(x, z), r);
            PkStriker(V2(88, -76), 180, r); PkStriker(V2(-88, 32), 180, r); PkStriker(V2(46, 34), 200, r); PkPopcorn(V2(118, -82), 30, r); PkPopcorn(V2(-60, 48), 200, r); PkPopcorn(V2(20, -34), 330, r);
            foreach (var (x, z) in new[] { (-14f, 87f), (62f, 88f), (-50f, 88f), (-12f, 62f), (-90f, -124f), (-114f, -84f), (76f, 118f), (-76f, 118f), (118f, -30f), (118f, 33f), (90f, -116f), (12f, -96f + 10) }) PkLolly(V2(x, z), r.F(0, 360), r);
            foreach (var (x, z, y) in new[] { (12f, -98f, 180f), (-28f, 5f, 90f), (13.5f, 39f, 200f), (-62f, -12f, 0f), (62f, 12f, 180f) }) PkSignpost(V2(x, z), y);
            foreach (var (x, z, y) in new[] { (-20f, -88f, 20f), (22f, -56f, 100f), (-34f, 32f, 60f), (40f, 22f, 10f), (48f, -20f, 80f), (-48f, 22f, 150f), (70f, 50f, 40f), (-60f, 100f, 10f) }) if (Free(V2(x, z), V2(2.6f, 0.8f), y, 0.1f)) Barrier(V2(x, z), y, false);
            foreach (var (x0, z0, x1, z1) in new[] { (-12f, -91f, -30f, -91f), (12f, -91f, 26f, -91f), (-40f, 52f, -56f, 52f), (22f, 52f, 40f, 52f), (72f, 12f, 72f, 30f), (-76f, 12f, -76f, 30f), (-76f, -14f, -76f, -30f), (72f, -14f, 72f, -28f), (-62f, -90f, -62f, -108f), (62f, -88f, 62f, -106f), (-62f, 86f, -62f, 104f), (62f, 86f, 62f, 110f) }) Fence(V2(x0, z0), V2(x1, z1), 0, true, "#2a2530");
        }

        static void PkLawn()
        {   // dead trees, leaves, litter, mist
            var r = new Rnd(731); int n = 0; for (int i = 0; i < 1500 && n < 105; i++) { var p = V2(r.F(-140, 140), r.F(-140, 140)); if (IsUp(p) || !Free(p, V2(5, 5), 0, 0)) continue; if (PkTree(p, r.F(0.9f, 1.35f), r)) n++; }
            for (int i = 0, m = 0; i < 900 && m < 45; i++) { var p = V2(r.F(-140, 140), r.F(-140, 140)); if (IsUp(p) || !Free(p, V2(1.6f, 1.6f), 0, 0.3f)) continue; m++; Bush(p, r.F(0.8f, 1.2f), r.Pick(3, 5, 5), r); }
            string[] dry = { "#a8542a", "#c08a3a", "#7a3a28", "#8a6a34", "#94502e" }; void Leaf_(Vector2 p, float y) { float a = r.F(0, 6.3f), s = r.F(0.10f, 0.2f); Vector3 u = V3(Mathf.Cos(a) * s, r.F(-0.03f, 0.05f), Mathf.Sin(a) * s), w = V3(-Mathf.Sin(a) * s * 0.6f, r.F(-0.02f, 0.04f), Mathf.Cos(a) * s * 0.6f); var c = V3(0, y, 0); g.Quad(c - u, c - w, c + u, c + w, Vector3.up, Mul(Hex(r.Pick(dry), 1), r.F(0.7f, 1.1f))); }
            for (int i = 0; i < 260; i++) { var c = V2(r.F(-141, 141), r.F(-141, 141)); float s = r.F(1, 4.5f); for (int k = 0; k < 11; k++) { var p = c + V2(r.F(-s, s), r.F(-s, s)); if (Is(p, 1)) continue; At(p, 0, Mat.Small); Leaf_(p, r.F(0.05f, 0.09f)); } }
            for (int i = 0; i < 150; i++) { var p = V2(r.F(-134, 134), r.F(-134, 134)); if (Is(p, 1) || !IsUp(p)) continue; At(p, r.F(0, 360), Mat.Small); if (i % 4 == 0) { g.Push(V3(0, 0.12f, 0), new Vector3(90, 0, r.F(0, 90))); for (int k = 0; k < 4; k++) g.Box(V3(-0.12f + k * 0.08f, 0, 0), V3(0.08f, 0.34f, 0.24f), k % 2 == 0 ? C("#b8343c") : C("#d8c8a4"), 0); g.Pop(); } else for (int k = 0; k < 3; k++) { g.Push(V3(r.F(-0.6f, 0.6f), 0.05f, r.F(-0.6f, 0.6f)), new Vector3(0, r.F(0, 360), 0)); g.Quad(V3(-0.16f, 0, -0.08f), V3(0.16f, 0.02f, -0.08f), V3(0.16f, 0, 0.08f), V3(-0.16f, 0.03f, 0.08f), Vector3.up, C(r.Pick("#d8c8a4", "#c86a5a", "#9ab0a0"))); g.Pop(); } }
            for (int i = 0, m = 0; i < 900 && m < 95; i++) { var p = V2(r.F(-136, 136), r.F(-136, 136)); if (Is(p, 1)) continue; m++; g.World(Mat.Glow, V3(p.x, 0, p.y)); float a = r.F(0, 6.3f), s = r.F(7, 13); g.SoftQuad(V3(p.x, r.F(0.35f, 0.7f), p.y), V3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * 1.7f, V3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * s, Hex("#a8bca0", 1), 0.05f); }
        }

        // pictures: name, hero x, z, yaw, pitch
        public static readonly (string, float, float, float, float)[] ParkSpots = {
            ("start", 0, -118, 0, 17), ("start_low", 0, -118, 0, 3), ("start_back", 0, -112, 180, 6), ("tickets", -20, -114, 40, 8), ("promenade", 0, -84, 0, 4), ("promenade_play", 3, -62, 10, 17), ("carousel", 0, -28, 0, 8), ("carousel_side", 22, -18, 300, 12), ("carousel_back", 4, 32, 190, 6), ("forecourt", 4, 56, 350, 5), ("circus", -24, 66, 0, 4), ("circus_play", -34, 76, 40, 17), ("rocket", 26, 62, 5, 2), ("door", 30, 90, 0, 2), ("door_open", 30, 88, 0, 3), ("door_half", 26, 92, 20, 2),
            ("wheel", 62, 0, 90, 2), ("wheel_play", 84, -16, 60, 14), ("wheel_back", 134, 20, 240, 4), ("house", -72, 0, 270, 3), ("house_near", -98, 2, 270, 5), ("house_play", -104, 22, 230, 17), ("cups", -80, -78, 225, 8), ("cups_play", -100, -80, 180, 17), ("gallery", -100, -122, 180, 6), ("gallery_side", -84, -124, 230, 10), ("coaster", 74, -74, 140, 4), ("coaster_loop", 40, -40, 110, 0), ("station", 104, -112, 180, 7), ("coaster_play", 84, -84, 60, 17), ("pond", -82, 86, 300, 9), ("ship", -104, 58, 0, 2), ("pond_play", -76, 112, 260, 17), ("bumpers", 88, 100, 60, 9), ("bumpers_in", 104, 108, 70, 15), ("swing", 66, 66, 45, 4), ("swing_play", 84, 68, 0, 15), ("head", -56, -48, 310, 6), ("lawn", 40, -40, 45, 8), ("lawn_west", -44, 40, 300, 10), ("edge", 130, 58, 80, 8), ("edge_north", -52, 130, 20, 6), ("behind_tent", -24, 137, 90, 8) };
        public static readonly (string, Vector3, Vector3)[] ParkClose = { ("air", new(-90, 70, -160), new(5, 0, -10)), ("air_east", new(160, 60, -140), new(40, 0, 0)), ("air_north", new(0, 55, 10), new(-5, 0, 110)), ("air_west", new(-40, 45, 0), new(-120, 0, 10)), ("air_coaster", new(40, 40, -120), new(85, 5, -80)), ("close_booth", new(-9, 2, -77), new(-14, 1.7f, -80)), ("close_carousel", new(9, 3.2f, -15), new(0, 3.5f, 0)), ("close_hung", new(-7, 5, -76), new(1, 11, -66)) };
    }
}

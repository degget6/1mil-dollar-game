using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Places of the outer districts of the night city: fair, botanical garden, neon street, stadium, canal.
    public static partial class CityGenerator
    {
        static void Rail(Vector2 a, Vector2 b, Color c, float h = 1.0f)
        {   // light railing: post and two bars every 2.6 m
            Vector2 d = b - a; float L = d.magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / 2.6f)); float st = L / n; for (int i = 0; i < n; i++) { At(a + d / L * st * i, Yaw(d), Mat.Prop, K); g.Bar(V3(0, 0, 0), V3(0, h + 0.12f, 0), 0.11f, c); g.Bar(V3(0, h, 0), V3(0, h, st), 0.07f, c); g.Bar(V3(0, h * 0.5f, 0), V3(0, h * 0.5f, st), 0.04f, c); }
            for (float t = 0; t <= L; t += 0.25f) Block1(a + d / L * t);
        }
        static void Lamps(int style, string glow, params Vector2[] p) { foreach (var q in p) StreetLamp(q, 0, style, glow); }

        // --- fair
        static void Fair()
        {
            var r = new Rnd(401); Color pinkS = C("#7c4a72"), sand = C("#8a6a4e"); string[] bulbs = { "#ffd24a", "#ff5ab0", "#5fe8ff", "#ffe9c0" };
            Poly(RectP(-7, -205, 7, -117), K + 0.012f, C("#6e4a66"), 7); foreach (float s in new[] { -1f, 1f }) Strip(V2(s * 7, -205), V2(s * 7, -117), 0.4f, K + 0.02f, C("#d8b06a"), 7); Poly(Oval(V2(-24, -148), 10.5f, 10.5f, 32), K + 0.014f, sand, 7); Poly(Oval(V2(24, -146), 11.5f, 11.5f, 32), K + 0.014f, pinkS, 7);
            Keep(V2(0, -150), V2(11, 66)); Wheel(V2(0, -181));
            {   // gate towards the start square
                var p = V2(0, -118.6f); At(p, 0, Mat.Solid); Color re = C("#a02a4a"), cr = C("#e6d2b0"); foreach (float s in new[] { -1f, 1f }) { for (int k = 0; k < 6; k++) g.Cyl(V3(s * 5.6f, k * 0.95f, 0), V3(s * 5.6f, (k + 1) * 0.95f, 0), 0.62f, 10, k % 2 == 0 ? re : cr, k == 5); g.Lathe(new[] { V2(0.95f, 5.7f), V2(0.6f, 6.5f), V2(0.1f, 7.9f), V2(0, 8.3f) }, 10, S("#e0a83a"), V3(s * 5.6f, 0, 0)); g.Ball(V3(s * 5.6f, 8.4f, 0), Vector3.one * 0.28f, E("#ffd24a"), E("#ffd24a"), 8, 5); Block(p + V2(s * 5.6f, 0), V2(1.3f, 1.3f), 0, true); }
                Vector2 A(float t, float rr) => V2(Mathf.Cos(t) * (5.2f + rr), 4.4f + Mathf.Sin(t) * (2.2f + rr)); for (int k = 0; k < 12; k++) { float t0 = k * Mathf.PI / 12, t1 = (k + 1) * Mathf.PI / 12; g.Slab(new[] { A(t0, 0), A(t1, 0), A(t1, 1.5f), A(t0, 1.5f) }, 0, 0.35f, k % 2 == 0 ? re : cr); }
                for (int k = 0; k <= 24; k++) { var q = A(k * Mathf.PI / 24, 1.55f); foreach (float z in new[] { -0.24f, 0.24f }) { var c = bulbs[k % 4]; g.Use(Mat.Solid).Ball(V3(q.x, q.y, z), Vector3.one * 0.13f, E(c), E(c), 5, 3); g.Use(Mat.Glow).Halo(V3(q.x, q.y, z * 1.4f), 0.75f, Hex(c, 1), 0.5f); } }
                foreach (float s in new[] { 1f, -1f }) { g.Use(Mat.Solid).Soft(V3(0, 6.05f, s * 0.28f), V3(9.4f, 1.35f, 0.16f), C("#1d1426"), 0.07f); Text("ЛУНА-ПАРК", V3(0, 6.05f, s * 0.42f), Vector3.left * s, 0.95f, "#ffd24a", 1.9f); } g.SoftQuad(V3(0, 6, 0.6f), V3(7, 0, 0), V3(0, 2.4f, 0), Hex("#ff5ab0", 1), 0.2f); foreach (float x in new[] { -5f, 0, 5 }) Light(p + V2(x, 2), x == 0 ? "#ffd24a" : "#ff5ab0", 11, 1.3f); Light(p + V2(0, -3), "#ffd24a", 11, 1.2f);
            }
            Carousel(V2(-24, -148)); Tent(V2(24, -146), r);
            foreach (var (x, z, y, c, gl, w) in new[] { (-10.6f, -128f, 90f, "#a02a4a", "#ffd24a", "КАСА"), (10.6f, -128f, 270f, "#2f6a92", "#5fe8ff", "КАСА"), (-11f, -166f, 90f, "#c0632a", "#ffd24a", "ПОПКОРН"), (11f, -163f, 270f, "#b04a8a", "#ff8ac8", "ВАТА"), (-13f, -192f, 45f, "#3a7f5a", "#b8ff8a", "ЛИМОНАД"), (33f, -166f, 270f, "#2f6a92", "#5fe8ff", "МОРОЗИВО"), (-34f, -128f, 90f, "#6a4aa0", "#c79aff", "ПОНЧИКИ") }) Kiosk(V2(x, z), y, c, gl, w);
            {   // shooting gallery with rows of ducks
                var p = V2(27, -180); At(p, 270); Color b = C("#8c2f4a"); g.Box(V3(0, 1.7f, -1.4f), V3(9, 3.4f, 0.3f), b); foreach (float x in new[] { -4.4f, 4.4f }) g.Box(V3(x, 1.7f, 0), V3(0.3f, 3.4f, 3), b); g.Soft(V3(0, 0.6f, 1.3f), V3(9, 1.1f, 0.5f), Wood, 0.05f); g.Soft(V3(0, 3.5f, 0.1f), V3(9.6f, 0.25f, 3.6f), C("#3a2140"), 0.05f); Awning(V3(-4.7f, 3.4f, 1.8f), V3(4.7f, 3.4f, 1.8f), Vector3.forward, 1.1f, 0.4f, "#ff5a5a", "#f4e0c0"); g.Box(V3(0, 2, -1.22f), V3(8.4f, 2.4f, 0.05f), Mul(E("#ffb95c"), 0.5f), 0);
                for (int j = 0; j < 3; j++) { g.Box(V3(0, 1.2f + j * 0.7f, -1.05f), V3(8.4f, 0.08f, 0.2f), Wood, 0); for (int k = 0; k < 8; k++) { var c = C(k % 3 == j ? "#ff6a4a" : "#ffd24a"); var q = V3(-3.6f + k * 1.03f, 1.42f + j * 0.7f, -1.0f); g.Ball(q, V3(0.24f, 0.15f, 0.1f), c, c, 6, 4); g.Ball(q + V3(0.18f, 0.2f, 0), Vector3.one * 0.1f, c, c, 5, 3); } }
                g.Soft(V3(0, 4.25f, 1.6f), V3(4.4f, 1.2f, 0.25f), C("#1d1426"), 0.06f); Text("ТИР", V3(0, 4.25f, 1.76f), Vector3.left, 0.85f, "#ff7a5a", 1.8f); g.SoftQuad(V3(0, 2, 0.6f), V3(5, 0, 0), V3(0, 1.4f, 0), Hex("#ffb95c", 1), 0.14f); g.Use(Mat.Far).Box(V3(0, 1.8f, 0), V3(9.2f, 3.6f, 3), b); Block(p, V2(9.2f, 3.3f), 270, true); foreach (float x in new[] { -3f, 0, 3 }) Light(Off(p, 270, x, 2.6f), "#ffb95c", 7, 1.2f);
            }
            // tall poles with strings of bulbs over the main way
            var poles = new List<Vector2>(); foreach (float z in new[] { -126f, -138, -150, -162 }) foreach (float s in new[] { -1f, 1f }) { var p = V2(s * 8.2f, z); if (!Free(p, V2(0.3f, 0.3f), 0, 0.05f)) continue; At(p, 0); g.Lathe(new[] { V2(0.3f, 0), V2(0.12f, 0.5f), V2(0.08f, 6.6f), V2(0.2f, 6.7f), V2(0, 7.1f) }, 7, S("#c23a6a")); Block1(p); poles.Add(p); }
            for (int i = 0; i < poles.Count; i++) for (int j = i + 1; j < poles.Count; j++) if ((poles[i] - poles[j]).magnitude < 17) Garland(V3(poles[i].x, 6.5f, poles[i].y), V3(poles[j].x, 6.5f, poles[j].y), 0.8f, bulbs, 1.1f);
            for (int k = 0; k < 6; k++) { var d = Dir(k * 60 + 30); Garland(V3(-24 + d.x * 2, 7.8f, -148 + d.y * 2), V3(-24 + d.x * 11, 4.4f, -148 + d.y * 11), 0.3f, bulbs, 1.1f); At(V2(-24 + d.x * 11, -148 + d.y * 11), 0); g.Bar(Vector3.zero, V3(0, 4.45f, 0), 0.12f, S("#c23a6a")); Block1(V2(-24 + d.x * 11, -148 + d.y * 11)); }
            Lamps(2, "#ffb8d4", V2(-38, -122), V2(-38, -140), V2(-38, -165), V2(-38, -200), V2(38, -122), V2(38, -157), V2(38, -200), V2(-18, -172), V2(18, -168), V2(-20, -202), V2(20, -202), V2(-14, -135), V2(13, -134));
            foreach (var (a, b) in new[] { (V2(-40.4f, -119), V2(-40.4f, -132)), (V2(-40.4f, -141), V2(-40.4f, -160)), (V2(-40.4f, -170), V2(-40.4f, -204)), (V2(40.4f, -119), V2(40.4f, -132)), (V2(40.4f, -141), V2(40.4f, -160)), (V2(40.4f, -170), V2(40.4f, -204)), (V2(-39, -205.4f), V2(-20, -205.4f)), (V2(20, -205.4f), V2(39, -205.4f)), (V2(-39, -117), V2(-24, -117)), (V2(10, -117), V2(24, -117)) }) Rail(a, b, S("#c23a6a"), 0.8f);
            foreach (var (x, z, y) in new[] { (-12f, -140f, 90f), (12f, -138f, 270f), (-34f, -160f, 90f), (-28f, -168f, 0f), (12f, -156f, 270f), (-12f, -156f, 90f), (28f, -200f, 0f), (-30f, -200f, 0f) }) Bench(V2(x, z), y); foreach (var (x, z) in new[] { (-9f, -131f), (9f, -160f), (-30f, -164f), (30f, -170f), (-16f, -188f) }) Bin(V2(x, z), "#b04a7a");
            foreach (var (x, z) in new[] { (-37f, -178f), (-32f, -186f), (-37f, -194f), (36f, -128f), (31f, -122f), (-28f, -121f), (37f, -192f), (30f, -196f), (-25f, -178f) }) Tree(V2(x, z), 2, 1.0f, r);
        }

        static void Wheel(Vector2 c)
        {   // 41 m tall. Legs, platform and booth stand still, wheel and cabins are their own objects
            const float R = 17.5f, hub = 21.5f; const int n = 16; Color steel = S("#c8bcd8"), leg = S("#5a4a86"), mag = E("#ff3f9a"), cy = E("#4fdcff"), go = E("#ffc83a"); At(c, 0, Mat.Solid);
            foreach (float z in new[] { -1f, 1f })
            {
                foreach (float x in new[] { -1f, 1f }) { Vector3 a = V3(x * 9.5f, 0, z * 4.4f), b = V3(0, hub, z * 2.1f); g.Bar(a, b, 0.75f, leg); g.Bar(Vector3.Lerp(a, b, 0.04f) + V3(0, 0, z * 0.42f), Vector3.Lerp(a, b, 0.97f) + V3(0, 0, z * 0.42f), 0.12f, x < 0 ? mag : cy); g.Soft(V3(x * 9.5f, 0.4f, z * 4.4f), V3(1.9f, 0.8f, 1.6f), Stone, 0.1f); Block(c + V2(x * 9.5f, z * 4.4f), V2(1.9f, 1.6f), 0); }
                foreach (float t in new[] { 0.36f, 0.68f }) g.Bar(V3(-9.5f * (1 - t), hub * t, z * Mathf.Lerp(4.4f, 2.1f, t)), V3(9.5f * (1 - t), hub * t, z * Mathf.Lerp(4.4f, 2.1f, t)), 0.35f, leg);
            }
            g.Cyl(V3(0, hub, -2.6f), V3(0, hub, 2.6f), 0.7f, 12, leg, true, true); g.Soft(V3(0, 0.2f, 0), V3(12, 0.4f, 7.4f), C("#6a4a78"), 0.08f); g.Soft(V3(0, 0.45f, 0), V3(10.8f, 0.14f, 6.2f), Wood, 0.05f); foreach (float z in new[] { -3.75f, 3.75f }) g.Bar(V3(-5.9f, 0.3f, z), V3(5.9f, 0.3f, z), 0.1f, go); Block(c, V2(12, 7.4f), 0);
            foreach (float x in new[] { -5.2f, 5.2f }) { g.Box(V3(x, 1.6f, 0), V3(1.6f, 2.2f, 2.2f), C("#a02a4a"), 0); g.Box(V3(x, 1.95f, 0), V3(1.64f, 0.8f, 1.7f), Mul(E("#ffd28a"), 0.75f), 0); g.Lathe(new[] { V2(1.7f, 2.7f), V2(0.8f, 3.3f), V2(0, 3.9f) }, 8, S("#e0a83a"), V3(x, 0, 0)); }
            foreach (float s in new[] { 1f, -1f }) { g.Use(Mat.Solid).Soft(V3(0, 9.2f, s * 4.1f), V3(10.4f, 1.3f, 0.2f), C("#1d1426"), 0.07f); Text("КОЛЕСО ОГЛЯДУ", V3(0, 9.2f, s * 4.24f), Vector3.left * s, 0.78f, "#5fe8ff", 1.8f); }
            foreach (float z in new[] { -7f, 7f }) for (float x = -12; x <= 12; x += 6) Light(c + V2(x, z), Mathf.Abs(x) == 6 ? "#ffc83a" : "#ff5ab0", 12, 1.15f); Light(c + V2(0, 5), "#5fe8ff", 14, 0.8f);
            heights.Stamp(RectP(c.x - 9, c.y - 2, c.x + 9, c.y + 2), 5);
            var turn = Alone(() =>
            {
                g.Use(Mat.Solid); List<Vector3> Ring(float rad, float z) { var l = new List<Vector3>(); for (int k = 0; k <= 48; k++) { float a = k * Mathf.PI / 24; l.Add(V3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, z)); } return l; }
                foreach (float z in new[] { -1.15f, 1.15f })
                {
                    float s = Mathf.Sign(z); g.Tube(Ring(R, z), 0.2f, 5, steel); g.Tube(Ring(R - 0.45f, z + s * 0.12f), 0.11f, 4, mag); g.Tube(Ring(R * 0.62f, z), 0.13f, 4, steel); g.Tube(Ring(R * 0.62f, z + s * 0.16f), 0.08f, 4, cy);
                    for (int k = 0; k < n; k++) { var d = Quaternion.Euler(0, 0, k * 360f / n) * Vector3.right; g.Bar(d * 1.2f + V3(0, 0, z), d * R + V3(0, 0, z), 0.16f, steel); g.Bar(d * 2.2f + V3(0, 0, z + s * 0.13f), d * (R - 0.8f) + V3(0, 0, z + s * 0.13f), 0.09f, k % 2 == 0 ? E("#8a5aff") : go); }
                    g.Cyl(V3(0, 0, z), V3(0, 0, z + s * 0.5f), 2.0f, 20, S("#e0a83a")); g.Cyl(V3(0, 0, z + s * 0.5f), V3(0, 0, z + s * 0.6f), 1.5f, 20, go);
                    for (int k = 0; k < 64; k++) { float a = k * Mathf.PI / 32; var q = V3(Mathf.Cos(a) * (R + 0.05f), Mathf.Sin(a) * (R + 0.05f), z + s * 0.26f); string c = new[] { "#ffd24a", "#ff5ab0", "#5fe8ff", "#fff2c8" }[k % 4]; g.Use(Mat.Solid).Ball(q, Vector3.one * 0.17f, E(c), E(c), 5, 3); g.Use(Mat.Glow).Halo(q, 1.3f, Hex(c, 1), 0.5f); } g.Use(Mat.Solid);
                }
                for (int k = 0; k < n; k++) { var d = Quaternion.Euler(0, 0, k * 360f / n) * Vector3.right; g.Bar(d * R - V3(0, 0, 1.15f), d * R + V3(0, 0, 1.15f), 0.18f, steel); g.Bar(d * R * 0.62f - V3(0, 0, 1.15f), d * R * 0.62f + V3(0, 0, 1.15f), 0.12f, steel); }
                g.Use(Mat.Glow).Halo(Vector3.zero, 25, Hex("#ff5ab0", 1), 0.20f); g.Halo(Vector3.zero, 6, Hex("#ffd24a", 1), 0.5f);
            });
            Geo Cabin(string col, string glow) => Alone(() =>
            {
                g.Use(Mat.Solid); Color b = S(col), t = C("#efe0c4"); g.Bar(Vector3.zero, V3(0, -0.5f, 0), 0.14f, Iron); g.Lathe(new[] { V2(0, -0.35f), V2(0.35f, -0.42f), V2(1.0f, -0.8f), V2(1.05f, -0.95f), V2(0.9f, -0.95f) }.Rev(), 10, b); for (int k = 0; k < 5; k++) { var d = Quaternion.Euler(0, k * 72, 0) * Vector3.forward * 0.86f; g.Bar(d + V3(0, -0.95f, 0), d + V3(0, -1.75f, 0), 0.07f, t); }
                g.Lathe(new[] { V2(0, -2.6f), V2(0.6f, -2.55f), V2(0.95f, -2.2f), V2(1.0f, -1.75f), V2(0.86f, -1.72f) }, 10, b); g.Lathe(new[] { V2(1.0f, -2.05f), V2(1.03f, -1.9f) }, 10, E(glow)); g.Ball(V3(0, -1.15f, 0), Vector3.one * 0.2f, E(glow), E(glow), 6, 4); g.Use(Mat.Glow).Halo(V3(0, -1.4f, 0), 2.4f, Hex(glow, 1), 0.5f);
            });
            var hang = new Vector3[n]; for (int k = 0; k < n; k++) hang[k] = Quaternion.Euler(0, 0, k * 360f / n) * Vector3.right * R;
            movers.Add(new Mover { name = "Ferris wheel", at = V3(c.x, hub, c.y), speed = 5, turn = turn, hang = hang, cabins = new[] { Cabin("#c23a4a", "#ffd24a"), Cabin("#2f7fa0", "#5fe8ff"), Cabin("#d08a2a", "#ffe9a0"), Cabin("#7a4ab0", "#ff8ad0") } });
        }

        static void Carousel(Vector2 c, System.Action<Color, int> rider = null) // rider: what goes round, horses if nothing is said
        {
            const float R = 6.2f; At(c, 0, Mat.Prop); g.Lathe(new[] { V2(R + 0.6f, 0), V2(R + 0.6f, 0.2f), V2(R + 0.1f, 0.22f), V2(R + 0.1f, 0.38f), V2(0, 0.4f) }, 28, C("#7c4a72")); g.Lathe(new[] { V2(R + 0.13f, 0.24f), V2(R + 0.13f, 0.34f) }, 28, E("#ffd24a")); map.StampDisc(c, R + 0.6f, CityMap.Blocked); map.StampDisc(c, 3.2f, CityMap.Tall);
            for (int k = 0; k < 6; k++) Light(c + Dir(k * 60) * 7.5f, k % 2 == 0 ? "#ffd24a" : "#ff7ab8", 8.5f, 1.1f); g.Use(Mat.Far).Cyl(V3(0, 0.4f, 0), V3(0, 4.6f, 0), 1.7f, 8, C("#d8b070"));
            var turn = Alone(() =>
            {
                g.Use(Mat.Solid); Color re = C("#b8304a"), cr = C("#f0dcb8"), gold = S("#e0a83a"); g.Lathe(new[] { V2(1.7f, 0.4f), V2(1.7f, 0.8f), V2(1.4f, 0.9f), V2(1.4f, 4.3f), V2(1.8f, 4.6f) }, 12, S("#d8b070")); for (int k = 0; k < 6; k++) { g.Push(Vector3.zero, new Vector3(0, k * 60 + 30, 0)); g.Box(V3(0, 2.5f, 1.32f), V3(0.95f, 2.4f, 0.1f), Mul(E(k % 2 == 0 ? "#ffd8a0" : "#ff9ac8"), 0.6f), 0); g.Pop(); }
                for (int k = 0; k < 24; k++)
                {   // striped roof with a scalloped rim
                    Vector3 P(float a, float rad, float y) => V3(Mathf.Sin(a) * rad, y, Mathf.Cos(a) * rad); float a0 = k * Mathf.PI / 12, a1 = (k + 1) * Mathf.PI / 12, am = (a0 + a1) / 2; Color q = k % 2 == 0 ? re : cr; g.Panel(P(a0, R + 0.4f, 4.9f), P(a1, R + 0.4f, 4.9f), P(a1, 0.7f, 7.2f), P(a0, 0.7f, 7.2f), V3(0, 3, 0), q, Mul(q, 1.1f)); g.Panel(P(a0, R + 0.4f, 4.9f), P(a1, R + 0.4f, 4.9f), P(a1, 1.5f, 4.6f), P(a0, 1.5f, 4.6f), V3(0, 9, 0), Mul(cr, 0.7f), Mul(cr, 0.5f));
                    g.Panel(P(a0, R + 0.45f, 5.0f), P(a1, R + 0.45f, 5.0f), P(a1, R + 0.45f, 4.35f), P(a0, R + 0.45f, 4.35f), V3(0, 4.6f, 0), gold, gold); g.Panel(P(a0, R + 0.45f, 4.36f), P(a1, R + 0.45f, 4.36f), P(am, R + 0.45f, 4.0f), P(am, R + 0.45f, 4.0f), V3(0, 4.6f, 0), q, q); string b = k % 2 == 0 ? "#ffe9a0" : "#ff8ac0"; g.Ball(P(am, R + 0.52f, 4.7f), Vector3.one * 0.13f, E(b), E(b), 5, 3); g.Use(Mat.Glow).Halo(P(am, R + 0.6f, 4.7f), 0.8f, Hex(b, 1), 0.5f); g.Use(Mat.Solid);
                }
                g.Lathe(new[] { V2(0.9f, 7.1f), V2(0.7f, 7.9f), V2(0.2f, 8.3f), V2(0, 9.2f) }, 10, gold); g.Ball(V3(0, 9.3f, 0), Vector3.one * 0.25f, E("#ffd24a"), E("#ffd24a"), 8, 5); g.Use(Mat.Glow).Halo(V3(0, 3, 0), 7.5f, Hex("#ffc070", 1), 0.22f); g.Use(Mat.Solid);
                string[] coats = { "#e8dcc8", "#c8782e", "#4a7fb0", "#d84a7a", "#6a4aa0", "#e0b040" }; for (int k = 0; k < 12; k++) { bool outer = k % 2 == 0; float a = k * 30, rad = outer ? 5.2f : 3.5f, up = 1.35f + 0.35f * Mathf.Sin(k * 2.2f); g.Push(Quaternion.Euler(0, a, 0) * V3(0, 0, rad), new Vector3(0, a + 90, 0)); g.Cyl(V3(0, 0.4f, 0), V3(0, 4.7f, 0), 0.05f, 5, gold); g.Push(V3(0, up, 0)); (rider ?? Horse)(C(coats[k / 2 % 6]), k); g.Pop(); g.Pop(); }
            });
            movers.Add(new Mover { name = "Carousel", at = V3(c.x, K, c.y), axis = Vector3.up, speed = 14, turn = turn });
        }
        static void Horse(Color c, int k)
        {   // faces +z, the pole goes through the saddle
            Color d = Mul(c, 0.55f), s = S(k % 2 == 0 ? "#b8304a" : "#2f7fa0"); g.Ball(Vector3.zero, V3(0.24f, 0.29f, 0.62f), c, Mul(c, 0.8f), 7, 5); g.Bar(V3(0, 0.1f, 0.45f), V3(0, 0.68f, 0.78f), 0.24f, c, 0.3f); g.Bar(V3(0, 0.72f, 0.7f), V3(0, 0.55f, 1.14f), 0.19f, c, 0.22f); g.Bar(V3(0, 0.25f, 0.36f), V3(0, 0.86f, 0.62f), 0.08f, d, 0.16f); g.Soft(V3(0, 0.27f, -0.02f), V3(0.42f, 0.12f, 0.5f), s, 0.045f); g.Bar(V3(0, 0.12f, -0.58f), V3(0, -0.35f, -0.85f), 0.12f, d);
            foreach (float x in new[] { -0.13f, 0.13f }) { g.Bar(V3(x, -0.15f, 0.42f), V3(x, -0.45f, 0.78f), 0.1f, c); g.Bar(V3(x, -0.45f, 0.78f), V3(x, -0.78f, 0.62f), 0.08f, d); g.Bar(V3(x, -0.15f, -0.42f), V3(x, -0.5f, -0.72f), 0.1f, c); g.Bar(V3(x, -0.5f, -0.72f), V3(x, -0.8f, -0.95f), 0.08f, d); }
        }
        static void Tent(Vector2 c, Rnd r)
        {   // circus tent, entrance to the west
            const float R = 8.2f; const int n = 20; Color re = C("#b8304a"), cr = C("#f0dcb8"); At(c, 270, Mat.Solid); Vector3 P(float k, float rad, float y) => V3(Mathf.Sin(k * Mathf.PI * 2 / n) * rad, y, Mathf.Cos(k * Mathf.PI * 2 / n) * rad);
            for (int k = 0; k < n; k++)
            {
                float a = k - 0.5f, b = k + 0.5f; Color q = k % 2 == 0 ? re : cr; var m = V3(0, 2, 0); if (k != 0) g.Panel(P(a, R, 0), P(b, R, 0), P(b, R - 0.1f, 3.5f), P(a, R - 0.1f, 3.5f), m, Mul(q, 0.75f), q); g.Panel(P(a, R + 0.55f, 3.35f), P(b, R + 0.55f, 3.35f), P(b, 3.0f, 6.6f), P(a, 3.0f, 6.6f), m, q, q); g.Panel(P(a, 3.0f, 6.6f), P(b, 3.0f, 6.6f), P(b, 0.35f, 10.6f), P(a, 0.35f, 10.6f), m, q, Mul(q, 1.15f));
                g.Panel(P(a, R + 0.56f, 3.4f), P(b, R + 0.56f, 3.4f), P(k, R + 0.56f, 2.85f), P(k, R + 0.56f, 2.85f), m, k % 2 == 0 ? cr : re, k % 2 == 0 ? cr : re); string l = k % 2 == 0 ? "#ffe9a0" : "#5fe8ff"; g.Ball(P(a, R + 0.6f, 3.45f), Vector3.one * 0.12f, E(l), E(l), 5, 3); g.Use(Mat.Glow).Halo(P(a, R + 0.7f, 3.45f), 0.8f, Hex(l, 1), 0.5f); g.Use(Mat.Solid);
            }
            g.Bar(V3(0, 10.5f, 0), V3(0, 13.2f, 0), 0.12f, Iron); g.Slab(new[] { V2(0, 13.1f), V2(0, 12.2f), V2(1.9f, 12.6f) }, 0, 0.05f, S("#ffd24a")); for (int k = 0; k < 4; k++) { var q = P(k * 5 + 2.5f, 8.5f, 0); g.Bar(P(k * 5 + 2.5f, R + 2.0f, 0), P(k * 5 + 2.5f, 3.2f, 6.6f), 0.04f, Iron); }
            g.Box(V3(0, 1.5f, R - 0.9f), V3(2.7f, 3.0f, 0.1f), Mul(E("#ffb95c"), 0.8f), 0); foreach (float x in new[] { -1.5f, 1.5f }) g.Soft(V3(x, 1.8f, R + 0.2f), V3(0.35f, 3.6f, 0.35f), S("#e0a83a"), 0.05f); g.Soft(V3(0, 4.5f, R + 0.35f), V3(4.8f, 1.5f, 0.3f), C("#1d1426"), 0.08f); Text("ЦИРК", V3(0, 4.5f, R + 0.54f), Vector3.left, 1.05f, "#ffd24a", 1.9f); g.SoftQuad(V3(0, 4.4f, R + 0.6f), V3(4, 0, 0), V3(0, 2, 0), Hex("#ff5ab0", 1), 0.2f); g.SoftQuad(V3(0, 1.6f, R - 0.6f), V3(2.4f, 0, 0), V3(0, 2, 0), Hex("#ffb95c", 1), 0.2f);
            map.StampDisc(c, R + 0.2f, CityMap.Blocked | CityMap.Tall); heights.Stamp(Oval(c, 6, 6), 6); for (int k = 0; k < 8; k++) Light(c + Dir(k * 45) * 10, k % 2 == 0 ? "#ffd8a0" : "#ff7ab8", 8, 0.95f); Light(Off(c, 270, 0, R + 1.6f), "#ffb95c", 9, 1.6f);
        }

        // --- botanical garden
        static void Palm(Vector2 p, float h, Rnd r)
        {
            if (!Free(p, V2(0.5f, 0.5f), 0, 0.15f)) return; At(p, r.F(0, 360)); PalmAt(Vector3.zero, h, r); g.Use(Mat.Far).Ball(V3(0, h, 0), V3(1.7f, 0.5f, 1.7f), Hex("#5fae6a", Leaf), Hex("#1c4a40", Leaf), 6, 3); g.Bar(Vector3.zero, V3(0, h, 0), 0.25f, C("#5a4636")); Block1(p);
        }
        static void PalmAt(Vector3 at, float h, Rnd r)
        {
            Color bark = C("#6a5240"), top = Hex("#6fbf6a", Leaf), bot = Hex("#1f5a48", Leaf); var c = at + V3(0.5f, h, 0.2f); g.Tube(new[] { at, at + V3(0.08f, h * 0.4f, 0), at + V3(0.25f, h * 0.75f, 0.1f), c }, 0.24f, 6, bark, 0.13f);
            for (int k = 0; k < 9; k++) { var d = Quaternion.Euler(0, k * 40 + r.F(-9, 9), 0) * Vector3.forward; var s = Vector3.Cross(Vector3.up, d); float l = r.F(1.7f, 2.3f), up = r.F(0.3f, 0.7f); Vector3 a = c, b = c + d * l * 0.5f + Vector3.up * up, e = c + d * l - Vector3.up * r.F(0.4f, 0.9f); g.Quad(a - s * 0.08f, a + s * 0.08f, b + s * 0.34f, b - s * 0.34f, Vector3.up, bot, top); g.Quad(b - s * 0.34f, b + s * 0.34f, e, e, Vector3.up, top, top); g.Quad(a - s * 0.08f, a + s * 0.08f, b + s * 0.34f, b - s * 0.34f, Vector3.down, bot, bot); g.Quad(b - s * 0.34f, b + s * 0.34f, e, e, Vector3.down, bot, bot); }
            for (int k = 0; k < 3; k++) g.Ball(c + Quaternion.Euler(0, k * 120, 0) * V3(0, -0.18f, 0.2f), Vector3.one * 0.13f, C("#8a5a34"), C("#4a2f22"), 5, 3);
        }
        static void Garden()
        {
            var r = new Rnd(431); var m = V2(-79.5f, -158); Color grass = C("#33593f"), sand = C("#8a7f66"); Poly(RectP(-107.4f, -205.4f, -51.6f, -116.6f), K + 0.012f, grass, 3);
            // wide sand ways: round the glasshouse and out through four gates
            foreach (var (x0, z0, x1, z1) in new[] { (-83f, -136f, -76f, -116f), (-83f, -206f, -76f, -180f), (-108f, -161.5f, -101f, -154.5f), (-58f, -161.5f, -51f, -154.5f), (-101f, -142f, -58f, -136f), (-101f, -180f, -58f, -174f), (-101f, -174f, -95f, -142f), (-64f, -174f, -58f, -142f) }) { Poly(RectP(x0, z0, x1, z1), K + 0.024f, sand, 4); Keep(V2((x0 + x1) / 2, (z0 + z1) / 2), V2(x1 - x0, z1 - z0)); }
            GlassHouse(m);
            string[] fl = { "#ff6a9a", "#ffd05a", "#b48cff", "#ff8a4a", "#f4e8ff", "#5fd8e8" }; int f = 0; // beds in rows
            foreach (float z in new[] { -120.5f, -125.5f, -130.5f, -185.5f, -190.5f, -195.5f, -200.5f }) foreach (var (x0, x1) in new[] { (-104f, -86f), (-73f, -55f) }) { string col = fl[f++ % 6]; At(V2((x0 + x1) / 2, z), 0, Mat.Small); g.Soft(V3(0, 0.12f, 0), V3(x1 - x0, 0.24f, 1.7f), C("#4a3a30"), 0.05f); for (int i = 0; i < 46; i++) { var q = V3(r.F(x0 - x1, x1 - x0) * 0.48f, 0.3f, r.F(-0.65f, 0.65f)); var c = C(i % 7 == 0 ? fl[(f + 2) % 6] : col); g.Cyl(q, q + V3(0, 0.22f, 0), 0.16f, 0.05f, 4, C("#2f6a48"), C("#4f8a58"), false); g.Ball(q + V3(0, 0.3f, 0), V3(0.13f, 0.1f, 0.13f), Mul(c, 1.15f), Mul(c, 0.7f), 5, 3); } Block(V2((x0 + x1) / 2, z), V2(x1 - x0, 1.6f), 0); }
            foreach (float z in new[] { -119f, -133f, -183f, -197f }) foreach (float x in new[] { -84.6f, -74.4f }) Palm(V2(x, z), r.F(4.2f, 5.2f), r); foreach (float x in new[] { -104.5f, -54.5f }) foreach (float z in new[] { -146f, -152f, -164f, -170f }) Palm(V2(x, z), r.F(4.0f, 5.4f), r);
            foreach (float x in new[] { -92f, -86f, -73f, -67f }) foreach (float z in new[] { -144.4f, -171.6f }) Bush(V2(x, z), 1.1f, r.Pick(0, 2, 3), r);
            Lamps(2, "#b8ffd8", V2(-85, -139), V2(-74, -139), V2(-85, -177), V2(-74, -177), V2(-98, -148), V2(-98, -168), V2(-61, -148), V2(-61, -168), V2(-84.4f, -125), V2(-74.6f, -127), V2(-84.4f, -190), V2(-74.6f, -192), V2(-105, -120), V2(-54, -120), V2(-105, -203), V2(-54, -203)); foreach (var (x, z, y) in new[] { (-90f, -142.8f, 0f), (-69f, -142.8f, 0f), (-90f, -173.2f, 180f), (-69f, -173.2f, 180f) }) Bench(V2(x, z), y);
            foreach (var (a, b) in new[] { (V2(-107.2f, -117), V2(-107.2f, -153)), (V2(-107.2f, -163), V2(-107.2f, -205)), (V2(-51.8f, -117), V2(-51.8f, -153)), (V2(-51.8f, -163), V2(-51.8f, -205)), (V2(-107, -116.8f), V2(-85, -116.8f)), (V2(-74, -116.8f), V2(-52, -116.8f)), (V2(-107, -205.2f), V2(-85, -205.2f)), (V2(-74, -205.2f), V2(-52, -205.2f)) }) Hedge(a, b);
            foreach (var (p, y) in new[] { (V2(-79.5f, -116.8f), 0f), (V2(-51.8f, -158), 90f) }) { At(p, y, Mat.Solid); foreach (float x in new[] { -4.6f, 4.6f }) { g.Soft(V3(x, 1.8f, 0), V3(0.8f, 3.6f, 0.8f), C("#4a6a62"), 0.08f); g.Ball(V3(x, 4.0f, 0), Vector3.one * 0.36f, E("#c4ffd4"), E("#c4ffd4"), 9, 6); Block(Off(p, y, x, 0), V2(0.9f, 0.9f), y, true); } g.Soft(V3(0, 5.2f, 0), V3(9.8f, 1.1f, 0.25f), C("#16261f"), 0.07f); foreach (float x in new[] { -4.6f, 4.6f }) g.Bar(V3(x, 3.6f, 0), V3(x, 5.6f, 0), 0.14f, Iron); foreach (float s in new[] { 1f, -1f }) Text("БОТАНІЧНИЙ САД", V3(0, 5.2f, s * 0.18f), Vector3.left * s, 0.62f, "#8fffb0", 1.8f); Light(p, "#8fffb0", 10, 1.3f); g.Use(Mat.Solid); }
        }
        static void Hedge(Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized; float L = (b - a).magnitude; int n = Mathf.RoundToInt(L / 4); for (int i = 0; i < n; i++) { At(a + d * L * (i + 0.5f) / n, Yaw(d), Mat.Prop, K); g.Soft(V3(0, 0.55f, 0), V3(0.8f, 1.1f, L / n), Hex("#3f7a55", Leaf), 0.16f, 0.45f); } Block((a + b) / 2, V2(0.8f, L), Yaw(d));
        }
        static void GlassHouse(Vector2 c)
        {   // palm house: a dome between two wings, lit green from inside
            At(c, 0, Mat.Solid); Color rib = C("#dfe8dc"), lo = Mul(E("#2f9a68"), 0.52f), hi = Mul(E("#a8f0b8"), 0.62f), sh = Mul(E("#0f4a3a"), 0.62f); var r = new Rnd(433);
            g.Soft(V3(0, 0.35f, 0), V3(30.6f, 0.7f, 18.6f), Stone, 0.1f); void Pane_(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 inside, Color ca, Color cb) => g.Panel(a, b, d, e, inside, ca, cb); void Ribs(Vector3 a, Vector3 b, Vector3 d, Vector3 e, int k) { for (int i = 0; i <= k; i++) g.Bar(Vector3.Lerp(a, b, i / (float)k), Vector3.Lerp(e, d, i / (float)k), 0.13f, rib); g.Bar(a, b, 0.16f, rib); g.Bar(e, d, 0.2f, rib); g.Bar(Vector3.Lerp(a, e, 0.5f), Vector3.Lerp(b, d, 0.5f), 0.09f, rib); }
            foreach (float s in new[] { -1f, 1f })
            {   // wings
                float x0 = s * 6.5f, x1 = s * 15; Vector3 ins = V3(s * 10, 2, 0); foreach (float z in new[] { -6f, 6f })
                {
                    Vector3 a = V3(x0, 0.7f, z), b = V3(x1, 0.7f, z), d = V3(x1, 4.6f, z), e = V3(x0, 4.6f, z), t1 = V3(x1, 7.4f, 0), t0 = V3(x0, 7.4f, 0); Pane_(a, b, d, e, ins, lo, hi); Ribs(a, b, d, e, 6); Pane_(e, d, t1, t0, ins, hi, Mul(lo, 1.2f)); Ribs(e, d, t1, t0, 6); float q = Mathf.Sign(z);
                    for (int k = 0; k < 4; k++) { float x = Mathf.Lerp(x0, x1, (k + 0.5f) / 4); for (int j = 0; j < 5; j++) { var dir = V2(Mathf.Sin((j - 2) * 0.62f), Mathf.Cos((j - 2) * 0.62f)); float l = r.F(1.2f, 2.6f); var e2 = new Vector2(dir.y, -dir.x) * 0.24f; g.Slab(new[] { V2(x, 0.8f), V2(x, 0.8f) + dir * l * 0.5f + e2, V2(x, 0.8f) + dir * l, V2(x, 0.8f) + dir * l * 0.5f - e2 }, z + q * 0.04f, 0.02f, sh); } }
                }
                Vector3 g0 = V3(x1, 0.7f, -6), g1 = V3(x1, 0.7f, 6), g2 = V3(x1, 4.6f, 6), g3 = V3(x1, 4.6f, -6); Pane_(g0, g1, g2, g3, ins, lo, hi); Ribs(g0, g1, g2, g3, 8); g.Panel(g3, g2, V3(x1, 7.4f, 0), V3(x1, 7.4f, 0), ins, hi, lo); g.Bar(g2, V3(x1, 7.4f, 0), 0.2f, rib); g.Bar(g3, V3(x1, 7.4f, 0), 0.2f, rib); g.Bar(V3(x0, 7.45f, 0), V3(x1, 7.45f, 0), 0.24f, rib);
            }
            const int n = 14; Vector3 D(float k, float rad, float y) => V3(Mathf.Sin(k * Mathf.PI * 2 / n) * rad, y, Mathf.Cos(k * Mathf.PI * 2 / n) * rad); var prof = new[] { V2(8.6f, 0.7f), V2(8.6f, 5.6f), V2(8.0f, 8.4f), V2(6.2f, 10.9f), V2(3.4f, 12.7f), V2(1.4f, 13.3f) };
            for (int k = 0; k < n; k++) for (int j = 0; j + 1 < prof.Length; j++) { Vector3 a = D(k, prof[j].x, prof[j].y), b = D(k + 1, prof[j].x, prof[j].y), d = D(k + 1, prof[j + 1].x, prof[j + 1].y), e = D(k, prof[j + 1].x, prof[j + 1].y); Pane_(a, b, d, e, V3(0, 3, 0), j == 0 ? lo : j % 2 == 0 ? Mul(hi, 0.9f) : hi, j == 0 ? hi : Mul(hi, 1 - j * 0.12f)); g.Bar(a, e, 0.17f, rib); g.Bar(e, d, 0.15f, rib); if (j == 0) { g.Bar(Vector3.Lerp(a, b, 0.5f), Vector3.Lerp(e, d, 0.5f), 0.09f, rib); g.Bar(Vector3.Lerp(a, e, 0.5f), Vector3.Lerp(b, d, 0.5f), 0.09f, rib); } }
            for (int k = 0; k < n; k++) { g.Push(Vector3.zero, new Vector3(0, (k + 0.5f) * 360f / n, 0)); float z = 8.6f * Mathf.Cos(Mathf.PI / n) + 0.04f, h = r.F(1.6f, 3.2f); g.Slab(new[] { V2(-0.07f, 0.8f), V2(-0.05f, h), V2(0.05f, h), V2(0.07f, 0.8f) }, z, 0.02f, sh); for (int j = 0; j < 7; j++) { float t = -1.9f + j * 0.63f; var dir = V2(Mathf.Sin(t), Mathf.Cos(t)); var e2 = new Vector2(dir.y, -dir.x) * 0.16f; g.Slab(new[] { V2(0, h), V2(0, h) + dir * 0.8f + e2, V2(0, h) + dir * 1.35f - V2(0, 0.2f), V2(0, h) + dir * 0.8f - e2 }, z, 0.02f, sh); } g.Pop(); }
            g.Lathe(new[] { V2(1.6f, 13.2f), V2(1.4f, 14.4f), V2(1.7f, 14.5f), V2(0.2f, 15.6f), V2(0, 17.2f) }, 12, S("#3f8a78")); foreach (float s in new[] { 1f, -1f }) { g.Use(Mat.Solid).Soft(V3(0, 2.2f, s * 8.7f), V3(3.4f, 3.2f, 0.7f), rib, 0.08f); g.Box(V3(0, 2.0f, s * 9.06f), V3(2.5f, 2.6f, 0.05f), Mul(E("#d8ffd0"), 0.75f), 0); g.Bar(V3(0, 0.7f, s * 9.1f), V3(0, 3.3f, s * 9.1f), 0.1f, rib); }
            g.Use(Mat.Glow).Halo(V3(0, 6.5f, 0), 15, Hex("#7dffb0", 1), 0.26f); foreach (float s in new[] { -1f, 1f }) g.Halo(V3(s * 11, 4, 0), 9, Hex("#7dffb0", 1), 0.16f); Block(c, V2(30.6f, 12.8f), 0, true); map.StampDisc(c, 9.4f, CityMap.Blocked | CityMap.Tall); heights.Stamp(RectP(c.x - 15, c.y - 6, c.x + 15, c.y + 6), 6); heights.Stamp(Oval(c, 8, 8), 10);
            for (int k = 0; k < 8; k++) foreach (float s in new[] { -1f, 1f }) Light(c + V2(-15 + k * 30 / 7f, s * (Mathf.Abs(k - 3.5f) < 2 ? 10.5f : 8)), k % 2 == 0 ? "#8fffb8" : "#d8ffc0", 9, 1.15f);
        }

        // --- neon street
        static void NeonStreet()
        {
            var r = new Rnd(451); string[] cols = { "#ff4fd0", "#4fe8ff", "#a87aff", "#ffe04f" }; int i = 0; const float X = 79.5f; Keep(V2(X, -161), V2(4, 88));
            for (float z = -121; z > -204; z -= 11.6f, i++)
            {   // frames of light across the way
                var p = V2(X, z); string a = cols[i % 4], b = cols[(i + 1) % 4]; At(p, 0, Mat.Solid); foreach (float s in new[] { -1f, 1f }) { g.Soft(V3(s * 6.6f, 0.3f, 0), V3(0.6f, 0.6f, 0.6f), Iron, 0.06f); Block(p + V2(s * 6.6f, 0), V2(0.6f, 0.6f), 0); }
                Vector2[] Shape(float k) => i % 3 == 0 ? new[] { V2(-6.6f, 0.5f), V2(-6.6f, 5.4f + k), V2(-3.6f, 7.6f + k), V2(3.6f, 7.6f + k), V2(6.6f, 5.4f + k), V2(6.6f, 0.5f) } : i % 3 == 1 ? new[] { V2(-6.6f, 0.5f), V2(-6.6f, 5.6f + k), V2(0, 8.4f + k), V2(6.6f, 5.6f + k), V2(6.6f, 0.5f) } : new[] { V2(-6.6f, 0.5f), V2(-6.6f, 7.0f + k), V2(6.6f, 7.0f + k), V2(6.6f, 0.5f) };
                foreach (var (z1, k, col) in new[] { (0.16f, 0f, a), (-0.16f, 0.5f, b) }) { var q = Shape(k); for (int j = 0; j + 1 < q.Length; j++) { g.Use(Mat.Solid).Bar(V3(q[j].x, q[j].y, z1), V3(q[j + 1].x, q[j + 1].y, z1), 0.13f, E(col)); g.Bar(V3(q[j].x, q[j].y, 0), V3(q[j + 1].x, q[j + 1].y, 0), 0.2f, Iron); Vector2 m = (q[j] + q[j + 1]) / 2, d = (q[j + 1] - q[j]) / 2; var n = new Vector2(-d.y, d.x).normalized * 0.9f; g.Use(Mat.Glow).SoftQuad(V3(m.x, m.y, z1), V3(d.x, d.y, 0) * 1.1f, V3(n.x, n.y, 0), Hex(col, 1), 0.3f); } }
                foreach (float x in new[] { -5f, 0, 5f }) Light(p + V2(x, 0), x == 0 ? a : b, 9, 1.0f); g.Use(Mat.Glow).SoftQuad(V3(0, K + 0.04f, 0), V3(6.4f, 0, 0), V3(0, 0, 1.6f), Hex(a, 1), 0.22f);
            }
            foreach (float s in new[] { 1f, -1f }) { var p = V2(X, s > 0 ? -118 : -204.4f); At(p, s > 0 ? 0 : 180, Mat.Solid); foreach (float x in new[] { -5.9f, 5.9f }) { g.Box(V3(x, 3.6f, 0), V3(0.5f, 7.2f, 0.5f), Iron); Block(p + V2(x, 0), V2(0.6f, 0.6f), 0); } g.Soft(V3(0, 7.4f, 0), V3(12.6f, 2.2f, 0.5f), C("#17142c"), 0.12f); foreach (float y in new[] { 6.4f, 8.4f }) foreach (float z in new[] { -0.3f, 0.3f }) g.Bar(V3(-6.1f, y, z), V3(6.1f, y, z), 0.12f, E(y < 7 ? "#4fe8ff" : "#ff4fd0")); foreach (float q in new[] { 1f, -1f }) Text("НЕОНОВА", V3(0, 7.4f, q * 0.34f), Vector3.left * q, 1.35f, "#ff6ad8", 2.0f); g.SoftQuad(V3(0, 7.4f, 0.5f), V3(9, 0, 0), V3(0, 3, 0), Hex("#ff4fd0", 1), 0.22f); Light(p, "#ff4fd0", 13, 1.4f); }
            for (float z = -127; z > -200; z -= 11.6f) foreach (float s in new[] { -1f, 1f }) { int k = r.I(0, 5); var p = V2(X + s * 5.6f, z + r.F(-1, 1)); if (Mathf.Abs(z + 161) < 5) continue; if (k < 3) { ArcadeBox(p, s > 0 ? 270 : 90, cols[r.I(0, 4)], cols[r.I(0, 4)]); ArcadeBox(p + V2(0, 1.25f), s > 0 ? 270 : 90, cols[r.I(0, 4)], cols[r.I(0, 4)]); } else if (k == 3) Bench(p, s > 0 ? 270 : 90); else Planter(p, 90, 3, "#ff6ad8"); }
            {   // giant joystick in the middle of the crossing
                var p = V2(X, -161); At(p, 0, Mat.Solid); g.Lathe(new[] { V2(2.4f, 0), V2(2.4f, 0.5f), V2(2.0f, 0.75f), V2(0, 0.8f) }, 20, C("#2c2750")); g.Lathe(new[] { V2(2.43f, 0.18f), V2(2.43f, 0.34f) }, 20, E("#4fe8ff")); g.Lathe(new[] { V2(0.8f, 0.75f), V2(0.5f, 1.1f) }, 12, Iron); g.Bar(V3(0, 0.9f, 0), V3(0.5f, 4.2f, 0.2f), 0.4f, Chrome); g.Ball(V3(0.55f, 4.8f, 0.2f), Vector3.one * 0.95f, S("#ff4a6a"), S("#a01a3a"), 14, 9); foreach (var (x, z, c) in new[] { (1.5f, 0.7f, "#ffe04f"), (-1.4f, 0.8f, "#4fe8ff"), (-0.3f, -1.6f, "#ff4fd0") }) g.Cyl(V3(x, 0.6f, z), V3(x, 0.95f, z), 0.36f, 10, E(c)); g.Use(Mat.Glow).Halo(V3(0.5f, 4.8f, 0.2f), 3.2f, Hex("#ff4a6a", 1), 0.4f); Light(p, "#ff4fd0", 11, 1.3f); map.StampDisc(p, 2.4f, CityMap.Blocked);
            }
        }
        static void ArcadeBox(Vector2 p, float yaw, string a, string b)
        {
            if (!Free(p, V2(1, 0.9f), yaw, 0)) return; At(p, yaw); Color c = C("#2a2650"); g.Box(V3(0, 0.55f, 0), V3(0.95f, 1.1f, 0.85f), c); g.Box(V3(0, 1.5f, -0.2f), V3(0.95f, 0.9f, 0.45f), c, 0); g.Box(V3(0, 2.1f, -0.05f), V3(0.98f, 0.34f, 0.7f), Mul(E(a), 0.85f), 0); g.Box(V3(0, 1.5f, 0.04f), V3(0.76f, 0.64f, 0.05f), Mul(E(b), 0.75f), 0); g.Box(V3(0.12f, 1.42f, 0.07f), V3(0.16f, 0.16f, 0.03f), E("#fff2c8"), 0); g.Box(V3(-0.2f, 1.62f, 0.07f), V3(0.22f, 0.1f, 0.03f), E(a), 0); foreach (float x in new[] { -0.49f, 0.49f }) g.Bar(V3(x, 0.05f, 0.42f), V3(x, 1.1f, 0.42f), 0.05f, E(a)); g.Ball(V3(-0.2f, 1.22f, 0.3f), Vector3.one * 0.07f, E("#ff4a4a"), E("#ff4a4a"), 5, 3);
            g.Use(Mat.Glow).Halo(V3(0, 1.6f, 0.3f), 1.4f, Hex(b, 1), 0.4f); Light(Off(p, yaw, 0, 1), b, 4.5f, 0.9f); Block(p, V2(1, 0.9f), yaw);
        }

        // --- stadium
        static void Stadium()
        {
            var c = V2(161, -160); float y = K + 0.03f, hx = 31, hz = 19.5f; Poly(RectP(c.x - 36, c.y - 24, c.x + 36, c.y + 24), K + 0.012f, C("#8a4636"), 7); for (int k = 0; k < 8; k++) Poly(RectP(c.x - 32 + k * 8, c.y - 20.5f, c.x - 24 + k * 8, c.y + 20.5f), K + 0.024f, C(k % 2 == 0 ? "#3f7a48" : "#4a8a50"), 3);
            void L(float x0, float z0, float x1, float z1) => Strip(c + V2(x0, z0), c + V2(x1, z1), 0.14f, y + 0.01f, C("#e8f0e4"), 7); L(-hx, -hz, hx, -hz); L(-hx, hz, hx, hz); L(-hx, -hz, -hx, hz); L(hx, -hz, hx, hz); L(0, -hz, 0, hz); var o = Oval(c, 5.5f, 5.5f, 28); for (int k = 0; k < 28; k++) Strip(o[k], o[(k + 1) % 28], 0.14f, y + 0.01f, C("#e8f0e4"), 7);
            foreach (float s in new[] { -1f, 1f })
            {
                L(s * hx, -9, s * (hx - 9), -9); L(s * hx, 9, s * (hx - 9), 9); L(s * (hx - 9), -9, s * (hx - 9), 9); L(s * hx, -4.5f, s * (hx - 3.6f), -4.5f); L(s * hx, 4.5f, s * (hx - 3.6f), 4.5f); L(s * (hx - 3.6f), -4.5f, s * (hx - 3.6f), 4.5f);
                var gp = c + V2(s * (hx + 0.1f), 0); At(gp, s > 0 ? 90 : 270); Color wh = C("#eef2f0"); foreach (float x in new[] { -3f, 3f }) { g.Bar(V3(x, 0, 0), V3(x, 2.4f, 0), 0.14f, wh); g.Bar(V3(x, 0, 1.6f), V3(x, 2.4f, 0.4f), 0.06f, wh); g.Bar(V3(x, 2.4f, 0), V3(x, 2.4f, 0.4f), 0.06f, wh); } g.Bar(V3(-3, 2.4f, 0), V3(3, 2.4f, 0), 0.14f, wh); g.Bar(V3(-3, 0.05f, 1.6f), V3(3, 0.05f, 1.6f), 0.06f, wh); for (int k = 0; k <= 12; k++) g.Bar(V3(-3 + k * 0.5f, 2.4f, 0.4f), V3(-3 + k * 0.5f, 0.05f, 1.6f), 0.02f, IronL); for (int k = 1; k < 5; k++) g.Bar(V3(-3, 2.4f - k * 0.47f, 0.4f + k * 0.24f), V3(3, 2.4f - k * 0.47f, 0.4f + k * 0.24f), 0.02f, IronL); Block(gp + V2(s * 0.8f, 0), V2(1.8f, 6.2f), 0);
            }
            At(c + V2(4, 3), 0, Mat.Small); g.Ball(V3(0, 0.17f, 0), Vector3.one * 0.16f, C("#f4f4ee"), C("#8a8a90"), 9, 6);
            foreach (float x in new[] { -34f, 34f }) foreach (float z in new[] { -22.5f, 22.5f })
            {   // floodlights
                var p = c + V2(x, z); At(p, Yaw(-V2(x, z)), Mat.Solid); g.Lathe(new[] { V2(0.8f, 0), V2(0.7f, 0.7f), V2(0.32f, 0.9f), V2(0.2f, 16) }, 8, IronL); g.Push(V3(0, 16.8f, 0.2f), new Vector3(24, 0, 0)); g.Box(Vector3.zero, V3(4.6f, 2.8f, 0.4f), Iron, 0); for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { var q = V3(-1.65f + i * 1.1f, -0.65f + j * 1.3f, 0.24f); g.Use(Mat.Solid).Cyl(q, q + V3(0, 0, 0.12f), 0.46f, 9, E("#eaf6ff")); g.Use(Mat.Glow).Halo(q + V3(0, 0, 0.2f), 2.2f, Hex("#d8f0ff", 1), 0.45f); } g.Cone(V3(0, 0, 0.4f), V3(0, -2, 26), 1.6f, 7, Hex("#d8f0ff", 1), 0.10f); g.Pop(); g.Use(Mat.Glow).Halo(V3(0, 16.8f, 0.6f), 7, Hex("#d8f0ff", 1), 0.35f); map.StampDisc(p, 0.9f, CityMap.Blocked); Light(p * 0.75f + c * 0.25f, "#dcf0ff", 17, 1.5f);
            }
            foreach (float x in new[] { -20f, 0, 20 }) foreach (float z in new[] { -10f, 10f }) Light(c + V2(x, z), "#dcf0ff", 17, 1.0f);
            Stand(c + V2(0, -30.5f), 0, 46); Stand(c + V2(0, 31), 180, 30);
            {   // scoreboard
                var p = c + V2(0, -36.6f); At(p, 0, Mat.Solid); foreach (float x in new[] { -4.5f, 4.5f }) g.Box(V3(x, 5, 0), V3(0.5f, 10, 0.5f), Iron); g.Soft(V3(0, 10.4f, 0.1f), V3(13, 4.6f, 0.6f), C("#10161c"), 0.12f); foreach (float yy in new[] { 8.25f, 12.55f }) g.Bar(V3(-6.3f, yy, 0.45f), V3(6.3f, yy, 0.45f), 0.12f, E("#b8ff6a")); Text("НІЧ 3:2 РАНОК", V3(0, 11.2f, 0.46f), Vector3.left, 1.05f, "#b8ff6a", 1.8f); Text("СТАДІОН ЗОРЯ", V3(0, 9.4f, 0.46f), Vector3.left, 0.85f, "#e8f8ff", 1.6f); g.Halo(V3(0, 10.4f, 0.9f), 9, Hex("#b8ff6a", 1), 0.18f); foreach (float x in new[] { -4.5f, 4.5f }) Block(p + V2(x, 0), V2(0.8f, 0.8f), 0);
            }
            var r = new Rnd(471); foreach (var (a, b) in new[] { (V2(120, -120), V2(120, -146)), (V2(120, -156), V2(120, -172)), (V2(120, -182), V2(120, -202)), (V2(202, -120), V2(202, -146)), (V2(202, -156), V2(202, -172)), (V2(202, -182), V2(202, -202)) }) Fence(a, b, 0, true, "#3a5568");
            foreach (var (x, z, yw, cc, gl, w) in new[] { (131f, -121.5f, 0f, "#3f7a48", "#b8ff6a", "ШАРФИ"), (190f, -121.5f, 0f, "#a0402a", "#ffb03a", "ХОТДОГИ") }) Kiosk(V2(x, z), yw, cc, gl, w); foreach (var (x, z) in new[] { (125f, -128f), (125f, -190f), (197f, -130f), (197f, -192f), (131f, -200f), (191f, -200f), (124f, -165f), (198f, -164f) }) Tree(V2(x, z), 0, 1.05f, r); Lamps(1, "#e4f2ff", V2(122, -151), V2(200, -151), V2(122, -177), V2(200, -177), V2(145, -119), V2(177, -119));
        }
        static void Stand(Vector2 p, float yaw, float len)
        {   // steps with coloured seats, front along +z
            At(p, yaw, Mat.Solid); Color con = C("#6d7680"); string[] seat = { "#3f7fae", "#e0c04a" }; for (int j = 0; j < 5; j++) { float h = 0.5f + j * 0.75f, z = 2.6f - j * 1.3f; g.Box(V3(0, h / 2, z), V3(len, h, 1.3f), con); for (float x = -len / 2 + 1; x < len / 2 - 3.4f; x += 4.4f) { g.Use(Mat.Prop).Box(V3(x + 1.8f, h + 0.22f, z - 0.15f), V3(3.6f, 0.1f, 0.5f), S(seat[((int)((x + 50) / 4.4f) + j) % 2]), 0); g.Box(V3(x + 1.8f, h + 0.5f, z - 0.42f), V3(3.6f, 0.5f, 0.08f), S(seat[((int)((x + 50) / 4.4f) + j) % 2]), 0); g.Use(Mat.Solid); } }
            g.Box(V3(0, 3.6f, -3.5f), V3(len, 7.2f, 0.3f), Mul(con, 0.8f)); for (int k = 0; k < 3; k++) g.Box(V3(0, 5.9f - k * 0.5f, -3.67f), V3(len, 0.3f, 0.06f), S(k == 1 ? "#e0c04a" : "#3f7fae"), 0); for (float x = -len / 2 + 7.5f; x < len / 2 - 5; x += 15.5f) { g.Soft(V3(x, 3.0f, -3.72f), V3(9, 2.2f, 0.14f), C("#10161c"), 0.05f); Text("СТАДІОН ЗОРЯ", V3(x, 3.0f, -3.82f), Vector3.right, 0.85f, "#b8ff6a", 1.7f); g.Use(Mat.Solid); } g.Push(V3(0, 7.3f, -0.6f), new Vector3(-9, 0, 0)); g.Box(Vector3.zero, V3(len + 0.6f, 0.2f, 6.4f), S("#3a5568"), 0); g.Bar(V3(-len / 2, -0.05f, 3.2f), V3(len / 2, -0.05f, 3.2f), 0.16f, E("#b8ff6a")); g.Pop(); for (float x = -len / 2 + 0.4f; x <= len / 2; x += (len - 0.8f) / 5) g.Bar(V3(x, 3, -3), V3(x, 7.4f, 0.5f), 0.18f, Iron); for (float x = -len / 2 + 4; x < len / 2; x += 8) Light(Off(p, yaw, x, 5), "#cfe8ff", 9, 0.9f); Block(p, V2(len, 7), yaw, true); heights.Stamp(RectP(p.x - len / 2, p.y - 3.5f, p.x + len / 2, p.y + 3.5f), 5);
        }

        // --- canal
        static void Canal()
        {
            var r = new Rnd(491); Color stone = C("#565e68"), dark = C("#0d1420"), ir = C("#2c3440"); const float x0 = 154, x1 = 168, W = -1.5f; string[] boats = { "#a03a34", "#2f7f86", "#d09a3a", "#46508f" }; int nb = 0;
            foreach (var h in holes)
            {
                float a = h.yMin, b = h.yMax; for (float z = a; z < b - 0.1f; z += 14) { float e = Mathf.Min(b, z + 14); Poly(RectP(x0, z, x1, e), W, C("#24506a"), 8); foreach (float x in new[] { x0, x1 }) { float s = x == x0 ? 1 : -1; g.World(Mat.Ground, V3(x, 0, z)); g.Quad(V3(x, W - 0.1f, z), V3(x, W - 0.1f, e), V3(x, K, e), V3(x, K, z), V3(s, 0, 0), Mul(stone, 0.45f), stone); g.Retype(4, new Vector4(9, 0)); } }
                foreach (float z in new[] { a, b })
                {   // bridge or quay face with a dark arch
                    float s = z == a ? 1 : -1; g.World(Mat.Ground, V3(161, 0, z)); g.Quad(V3(x0, W - 0.1f, z), V3(x1, W - 0.1f, z), V3(x1, K, z), V3(x0, K, z), V3(0, 0, s), Mul(stone, 0.45f), stone); g.Retype(4, new Vector4(9, 0)); g.World(Mat.Solid, V3(161, 0, z)); var arch = new List<Vector2>(); for (int k = 0; k <= 10; k++) { float t = Mathf.PI * k / 10; arch.Add(V2(161 + Mathf.Cos(t) * 5, W - 0.1f + Mathf.Sin(t) * 1.25f)); } g.Slab(arch.ToArray(), z, 0.06f, dark);
                    Rail(V2(x0, z - s * 0.35f), V2(x1, z - s * 0.35f), ir, 1.05f);
                }
                Rail(V2(x0 - 0.35f, a), V2(x0 - 0.35f, b), ir, 1.05f); Rail(V2(x1 + 0.35f, a), V2(x1 + 0.35f, b), ir, 1.05f);
                for (float z = a + 6; z < b - 5; z += r.F(13, 18)) { float s = r.P(0.5f) ? 1 : -1; Boat(V2(161 + s * 4.6f, z), r.F(-4, 4) + (r.P(0.5f) ? 180 : 0), boats[nb % 4], nb++ % 2 == 0, W); }
                for (float z = a + 4; z < b - 2; z += 12) foreach (float s in new[] { -1f, 1f }) { var p = V2(161 + s * 8.6f, z + (s > 0 ? 6 : 0)); if (p.y < b - 1) StreetLamp(p, s > 0 ? 270 : 90, 1); }
            }
            foreach (float s in new[] { -1f, 1f }) for (float z = -100; z < 104; z += 12) { var p = V2(161 + s * 11.6f, z + r.F(-1.5f, 1.5f)); if (!IsUp(p) || !IsUp(p + V2(0, 3)) || !IsUp(p - V2(0, 3))) continue; if (r.P(0.6f)) Tree(p, r.Pick(3, 3, 5, 1), r.F(0.9f, 1.05f), r); else Bench(p, s > 0 ? 270 : 90); }
            foreach (var (x, z, y, c, gl, w) in new[] { (147f, 52f, 90f, "#2f7f86", "#5fe0e8", "РИБА"), (175f, 30f, 270f, "#a0582a", "#ffb45a", "КАВА"), (147f, -46f, 90f, "#a0582a", "#ffb45a", "ЧАЙ"), (175f, 85f, 270f, "#8c2f4a", "#ff9a7a", "ВАРЕНИКИ"), (175f, -54f, 270f, "#46508f", "#8fe0ff", "ЧОВНИ") }) Kiosk(V2(x, z), y, c, gl, w);
            foreach (float z in new[] { 69.5f, -38f })
            {   // foot bridges carry a light arch, seen along the whole canal
                float q = z > 0 ? 3 : 3; foreach (float s in new[] { -1f, 1f }) { var arc = new List<Vector3>(); for (int k = 0; k <= 12; k++) { float t = k / 12f; arc.Add(V3(152.5f + t * 17, K + 4.6f * Mathf.Sin(t * Mathf.PI), z + s * q)); } g.World(Mat.Solid, V3(161, 0, z)); g.Tube(arc, 0.16f, 5, Iron); for (int k = 1; k < 12; k++) { g.Use(Mat.Solid).Bar(V3(arc[k].x, K + 1, arc[k].z), arc[k], 0.06f, Iron); g.Ball(arc[k] + V3(0, 0.12f, 0), Vector3.one * 0.12f, Warm, Warm, 5, 3); g.Use(Mat.Glow).Halo(arc[k] + V3(0, 0.12f, 0), 1.0f, Hex("#ffb45a", 1), 0.5f); } }
                foreach (float x in new[] { 154f, 161, 168 }) Light(V2(x, z), "#ffb45a", 9, 1.3f);
            }
            foreach (var (x, z) in new[] { (125f, 69.5f), (134f, 69.5f), (188f, 69.5f), (198f, 69.5f) }) { Stall(V2(x, z + 1.6f), 180, r.Pick("#2f7f86", "#b8322f", "#d99a2b"), r); } for (float x = 121; x < 144; x += 7) Garland(V3(x, 5.6f, 64), V3(x + 4, 5.6f, 75), 0.6f, new[] { "#ffc65a", "#5fe0e8", "#ff9a5a" }); for (float x = 180; x < 203; x += 7) Garland(V3(x, 5.6f, 64), V3(x + 4, 5.6f, 75), 0.6f, new[] { "#ffc65a", "#5fe0e8", "#ff9a5a" });
            foreach (var (x, z) in new[] { (139f, 24f), (131f, 25.5f), (120f, 25f) }) Tree(V2(x, z), 3, 1, r); Bench(V2(135, 24.5f), 180); Planter(V2(140, 12), 90, 4, "#5fe0e8"); Lamps(1, "#a4f0ff", V2(142, 9), V2(118.5f, 26));
        }
        static void Boat(Vector2 p, float yaw, string col, bool cabin, float water)
        {
            At(p, yaw, Mat.Prop, water + 0.05f); Color b = C(col); var hull = new List<Vector3[]>(); foreach (var (z, w, y) in new[] { (-3.4f, 0.85f, 0.95f), (-2.6f, 1.15f, 0.85f), (0.6f, 1.25f, 0.8f), (2.6f, 0.8f, 1.0f), (3.7f, 0.12f, 1.35f) }) hull.Add(new[] { V3(-w, y, z), V3(-w * 0.75f, -0.15f, z * 0.95f), V3(w * 0.75f, -0.15f, z * 0.95f), V3(w, y, z) }); g.Loft(hull, b);
            g.Box(V3(0, 0.86f, -0.6f), V3(2.0f, 0.06f, 4.6f), Wood, 0); foreach (float s in new[] { -1f, 1f }) g.Bar(V3(s * 1.2f, 0.92f, -3.3f), V3(s * 1.25f, 0.9f, 0.7f), 0.1f, Cream); if (cabin) { g.Soft(V3(0, 1.55f, -1.2f), V3(1.7f, 1.4f, 2.2f), Cream, 0.1f); g.Box(V3(0, 1.75f, -1.2f), V3(1.74f, 0.55f, 1.6f), Mul(E("#ffc070"), 0.75f), 0); g.Soft(V3(0, 2.32f, -1.2f), V3(2.0f, 0.14f, 2.6f), b, 0.05f); } else { g.Bar(V3(0, 0.9f, 0.4f), V3(0, 4.6f, 0.4f), 0.09f, Wood); g.Slab(new[] { V2(0, 1.4f), V2(0, 4.4f), V2(1.1f, 1.5f) }, 0.4f, 0.03f, Cream); }
            g.Ball(V3(0, 1.75f, 3.1f), Vector3.one * 0.14f, Warm, Warm, 6, 4); g.Bar(V3(0, 1.2f, 3.1f), V3(0, 1.7f, 3.1f), 0.05f, Iron); g.Use(Mat.Glow).Halo(V3(0, 1.75f, 3.1f), 1.4f, Hex("#ffb45a", 1), 0.55f); g.Use(Mat.Far).Box(V3(0, 0.5f, 0), V3(2, 1, 6), b); Light(p, "#ffb45a", 6, 0.8f);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 7, the old tram depot: plan, light, brick halls, the loop of rails. x east, z north, -150..150. It takes turns with the old town as the second place of a night.
    // She starts at the last stop in the south. The rails go round the yard with the turntable along TramWay, the same line the tram of the game runs on; the hangar in the north of the yard hides its beginning and its end.
    // Outside the loop: ticket hall (south-west), power station (south-east), workshop (west), old trams (east), store (north-west), water tower (north-east), the Dispatcher's tower and the gate (north).
    public static partial class CityGenerator
    {
        const float DpEnd = 141, DpH = 9.6f; // inner face of the outer wall, height of the halls
        static readonly Zone
            DpYardZ = new() { walls = new[] { "#8a4a38", "#7c4436" }, neon = new[] { "#ffb45a", "#ffd890" }, slab = "#565a60", lamp = "#ffb867" },
            DpStop = new() { walls = new[] { "#8f5a3c", "#7f5038" }, neon = new[] { "#ffc46a", "#ff8a4a" }, slab = "#5e5850", lamp = "#ffc070", tree = 1, pave = 6 },
            DpTick = new() { walls = new[] { "#9a6a40", "#8a5c3c" }, neon = new[] { "#ffd24a", "#ff9a4a" }, slab = "#645a4c", lamp = "#ffcb7a", tree = 5, pave = 6 },
            DpPow = new() { walls = new[] { "#4e6076", "#46566c" }, neon = new[] { "#6ad0ff", "#a8e8ff" }, slab = "#4c5660", lamp = "#9adcff" },
            DpWork = new() { walls = new[] { "#7a4636", "#6c4238" }, neon = new[] { "#ff9a4a", "#ffc46a" }, slab = "#50504e", lamp = "#ffa04c" },
            DpOld = new() { walls = new[] { "#5a5a52", "#54604e" }, neon = new[] { "#b8e07a", "#ffe08a" }, slab = "#4a524a", lamp = "#d8f0a0", tree = 0 },
            DpStoreZ = new() { walls = new[] { "#7c5a40", "#6e5240" }, neon = new[] { "#ffb45a", "#ffd890" }, slab = "#565048", lamp = "#ffb867" },
            DpWater = new() { walls = new[] { "#506a64", "#4a605e" }, neon = new[] { "#7adcc8", "#ffe2a0" }, slab = "#4c5852", lamp = "#c8ffe0", tree = 3 },
            DpGate = new() { walls = new[] { "#84404a", "#743c46" }, neon = new[] { "#ff5a4a", "#ffc46a" }, slab = "#5c5458", lamp = "#ffa878" };
        static Zone DpZone(Vector2 p)
        {
            if (Mathf.Abs(p.x) < 70 && Mathf.Abs(p.y) < 54) return DpYardZ; if (Mathf.Abs(p.x) < 48) return p.y > 0 ? DpGate : DpStop; if (Mathf.Abs(p.y) < 52) return p.x < 0 ? DpWork : DpOld;
            return p.x < 0 ? p.y < 0 ? DpTick : DpStoreZ : p.y < 0 ? DpPow : DpWater;
        }

        static Level DepotLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -124), build = DepotTown, zone = DpZone, minPlaces = 36, ground = C("#3d434c"), groundType = 10, sun = new(44, 180 + 32), outside = 12, doorFrame = OldDoorFrame, doorLeaf = OldDoorLeaf, doorLight = "#2fe6ff", doorLight2 = "#ff3fd0",
            places = new[] { V2(0, -94), V2(0, -66), V2(-30, -56), V2(30, -56), V2(0, -30), V2(0, 14), V2(-22, 8), V2(22, 8), V2(-46, 20), V2(46, 20), V2(-46, -28), V2(46, -28), V2(-74, 0), V2(74, 0), V2(-36, 58), V2(36, 58), V2(0, 74), V2(0, 98), V2(-24, 122), V2(26, 122), V2(-78, 54), V2(78, 54), V2(-78, -54), V2(78, -54), V2(-104, 0), V2(-126, 26),
                V2(-126, -26), V2(104, 0), V2(128, 26), V2(128, -26), V2(-72, -108), V2(-104, -84), V2(-126, -126), V2(-100, -128), V2(72, -108), V2(104, -84), V2(128, -128), V2(-72, 108), V2(-104, 84), V2(-128, 128), V2(-98, 128), V2(72, 108), V2(104, 84), V2(128, 128), V2(98, 130), V2(-128, -60), V2(128, -60), V2(-128, 60), V2(128, 60) },
            materials = m => m[Mat.Skyline] = Material_("City7 Skyline", "Night/Skyline"),
            mood = l =>
            {
                var sky = l.sky = Material_("City7 Sky", "Night/Sky"); sky.SetColor("_Top", C("#0a1226")); sky.SetColor("_Mid", C("#22344e")); sky.SetColor("_Hor", C("#a8705a")); sky.SetColor("_MoonCol", C("#ffe6b8")); sky.SetFloat("_MoonRadius", 9);
                l.fog = C("#3c4358"); l.fogStart = 30; l.fogEnd = 280; l.ambientSky = C("#6a84a8"); l.ambientSide = C("#6a6478"); l.ambientGround = C("#544840"); l.moon.color = C("#b4ccf0"); l.moon.intensity = 1.05f;
            }
        };

        static readonly List<System.Action> dpFaces = new();
        static void DepotTown()
        {
            dpFaces.Clear(); dpWord = 0; DpPlan(); GroundMeshes(); foreach (var f in dpFaces) f(); DpTrack(); DpSkyline(); Door(V2(0, 138), 180);
            DpHangar(); DpYard(); DpTicketHall(); DpPowerStation(); DpWorkshop(); DpGraveyard(); DpStore(); DpWaterTower(); DpNorth(); DpLastStop(); DpLamps(); DpMist();
        }

        static void DpPlan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear(); void F(float x0, float z0, float x1, float z1, float type = 1) => Up(RectP(x0, z0, x1, z1), C(DpZone(V2((x0 + x1) / 2, (z0 + z1) / 2)).slab), type);
            int seed = 1201; void H(float x0, float z0, float x1, float z1, float h = DpH) => DpHall(x0, z0, x1, z1, h, seed++);
            // halls between the loop and the districts, open ways between all of them
            H(-44, -104, -16, -72); H(16, -104, 44, -72); H(-44, 74, -18, 106); H(18, 74, 44, 106); H(-104, -70, -58, -62, 7.4f); H(58, -70, 104, -62, 7.4f); H(-104, 62, -58, 70, 7.4f); H(58, 62, 104, 70, 7.4f);
            H(-92, -44, -82, -16); H(-92, 16, -82, 44); H(82, -44, 92, -16); H(82, 16, 92, 44); H(-60, -141, -44, -118); H(44, -141, 60, -118); H(-60, 120, -44, 141); H(44, 120, 60, 141);
            // floors
            F(-44, -118, 44, -141, 6); F(-14, -118, 14, -62, 6); F(-141, -141, -60, -76, 6); F(60, -141, 141, -76); F(-141, -56, -96, 56); F(-141, 76, -60, 141); F(60, 76, 141, 141, 6); F(-44, 110, 44, 141, 6); F(-14, 66, 14, 110, 6);
            // outer wall
            for (int k = 0; k < 4; k++) { map.Stamp(Pol(k * 90, 145.5f), k % 2 == 0 ? V2(300, 9) : V2(9, 300), 0, 3); float a = k * 90; Vector2 p = Off(Vector2.zero, a, -DpEnd, DpEnd), q = Off(Vector2.zero, a, DpEnd, DpEnd); heights.Stamp(k == 0 ? RectP(-150, DpEnd, 150, 150) : k == 1 ? RectP(DpEnd, -150, 150, 150) : k == 2 ? RectP(-150, -150, 150, -DpEnd) : RectP(-150, -150, -DpEnd, 150), DpH); int s = 1290 + k; if (k == 0) { DpWall(p, V2(-4.8f, DpEnd), s); DpWall(V2(4.8f, DpEnd), q, s + 8); } else DpWall(p, q, s); }
            map.Stamp(V2(-24.4f, 141), V2(39.2f, 1), 0, 3); map.Stamp(V2(24.4f, 141), V2(39.2f, 1), 0, 3);
            // the hangar over the beginning of the loop
            StampPoly(RectP(-TramWay.Mouth, 36, TramWay.Mouth, 60), 3); heights.Stamp(RectP(-TramWay.Mouth, 36, TramWay.Mouth, 60), 11);
        }
        // The outer wall from the inside: a to b with the yard on the right hand.
        static void DpWall(Vector2 a, Vector2 b, int seed) => dpFaces.Add(() => DpFace(a, b, DpH, new Rnd(seed)));
        static void DpHall(float x0, float z0, float x1, float z1, float H, int seed)
        {
            var p = RectP(x0, z0, x1, z1); StampPoly(p, 3); heights.Stamp(p, H);
            dpFaces.Add(() =>
            {
                var r = new Rnd(seed); for (int i = 0; i < 4; i++) DpFace(p[i], p[(i + 1) % 4], H, r); var m = Mean(p); g.World(Mat.Solid, V3(m.x, 0, m.y)); Cap(p, H - 0.1f, C("#2b2a34"));
                // saw roof: glass looks north, slopes fall to the south
                bool along = x1 - x0 > z1 - z0; float L = along ? x1 - x0 : z1 - z0, W = along ? z1 - z0 : x1 - x0; int n = Mathf.Max(1, Mathf.RoundToInt(L / 7f)); float s = L / n; bool lit = r.P(0.6f);
                for (int i = 0; i < n; i++)
                {
                    At(along ? V2(x0 + s * (i + 0.5f), m.y) : V2(m.x, z0 + s * (i + 0.5f)), along ? 90 : 0, Mat.Solid, 0); float w = W / 2 - 0.3f, h0 = H - 0.1f, h1 = H + 2.4f; Color roof = Mul(C("#4a4a58"), r.F(0.85f, 1.1f)), glass = lit && r.P(0.7f) ? Mul(E(DpZone(m).lamp), 0.42f) : S("#2c3c54"); Vector3 ins = V3(0, H, 0);
                    g.Panel(V3(-w, h0, s / 2), V3(w, h0, s / 2), V3(w, h1, s / 2 - 0.5f), V3(-w, h1, s / 2 - 0.5f), ins, glass, glass); g.Panel(V3(-w, h0, -s / 2), V3(w, h0, -s / 2), V3(w, h1, s / 2 - 0.5f), V3(-w, h1, s / 2 - 0.5f), ins, roof, Mul(roof, 1.2f));
                    foreach (float x in new[] { -w, w }) { var o = V3(x < 0 ? -1 : 1, 0, 0); int v = g.V(V3(x, h0, -s / 2), o, Mul(roof, 0.8f)); g.V(V3(x, h0, s / 2), o, Mul(roof, 0.8f)); g.V(V3(x, h1, s / 2 - 0.5f), o, Mul(roof, 0.9f)); if (x > 0) g.T(v, v + 2, v + 1); else g.T(v, v + 1, v + 2); } g.Bar(V3(-w, h1, s / 2 - 0.5f), V3(w, h1, s / 2 - 0.5f), 0.2f, Mul(roof, 1.4f)); for (float x = -w + 2; x < w; x += 2.4f) g.Bar(V3(x, h0, s / 2 + 0.03f), V3(x, h1, s / 2 - 0.47f), 0.08f, Iron);
                }
            });
        }
        static readonly string[] DpWords = { "ДЕПО №7", "МАЙСТЕРНЯ", "СКЛАД ДЗВІНКІВ", "НЕ СТІЙ НА РЕЙКАХ", "ЗУПИНКА ДЛЯ СМІЛИВИХ", "КВИТКИ НА ВЧОРА", "БЮРО ЗАБУТИХ РЕЧЕЙ", "ЗМАЗУЙ РЕЙКИ", "ОСТАННІЙ РЕЙС", "ЇДАЛЬНЯ КОНДУКТОРА", "МАРШРУТ 13", "ТИХО. ТРАМВАЇ СПЛЯТЬ" };
        static int dpWord;
        static Vector2[] DpArch(float hw, float y0, float y1) { var o = new List<Vector2> { V2(-hw, y0), V2(hw, y0) }; for (int k = 0; k <= 8; k++) { float t = Mathf.PI * k / 8; o.Add(V2(Mathf.Cos(t) * hw, y1 - hw + Mathf.Sin(t) * hw)); } return o.ToArray(); }
        // Brick wall from a to b, seen from its right hand: pillars, arched windows, now and then a gate or a painted board.
        static void DpFace(Vector2 a, Vector2 b, float H, Rnd r)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(d.y, -d.x); float L = (b - a).magnitude, yaw = Yaw(n); int bays = Mathf.Max(1, Mathf.RoundToInt(L / 6.4f)); float w = L / bays; Color stone = C("#b09a80");
            for (int i = 0; i < bays; i++)
            {
                var c = a + d * w * (i + 0.5f); if (Mathf.Abs(c.x) > 142 || Mathf.Abs(c.y) > 142) continue; var z = DpZone(c + n * 4); Color wall = Mul(C(z.walls[(i + bays) % 2]), r.F(0.9f, 1.08f)), dk = Mul(wall, 0.55f), light = Mul(wall, 1.28f); At(c, yaw, Mat.Solid, 0); int kind = r.I(0, 9);
                g.Box(V3(0, H / 2, -0.3f), V3(w, H, 0.6f), wall, 15); g.Box(V3(0, 0.45f, 0.06f), V3(w, 0.9f, 0.3f), Mul(stone, 0.6f), 13); g.Box(V3(-w / 2, H / 2, 0.12f), V3(0.8f, H, 0.5f), light, 5); g.Box(V3(-w / 2, H - 1.5f, 0.2f), V3(1.0f, 0.3f, 0.56f), stone, 0);
                foreach (var (y, dz, hh) in new[] { (H - 0.2f, 0.45f, 0.4f), (H - 0.75f, 0.25f, 0.22f) }) g.Box(V3(0, y, dz / 2), V3(w, hh, dz), hh > 0.3f ? stone : light, 12); for (float x = -w / 2 + 0.8f; x < w / 2 - 0.4f; x += 0.62f) g.Box(V3(x, H - 1.05f, 0.1f), V3(0.26f, 0.4f, 0.22f), light, 5); // brick teeth
                bool on = r.P(0.62f); Color glow = on ? Mul(E(r.Pick("#ffc070", "#ffb45a", "#ffe0a8")), r.F(0.34f, 0.6f)) : S("#28344a"); float top = H - 1.9f;
                if (kind < 6)
                {   // tall window
                    float hw = Mathf.Min(1.5f, w * 0.27f); g.Slab(DpArch(hw + 0.26f, 1.5f, top + 0.22f), 0.08f, 0.1f, stone); g.Slab(DpArch(hw, 1.75f, top), 0.12f, 0.05f, glow); foreach (float x in new[] { -hw * 0.36f, hw * 0.36f }) g.Bar(V3(x, 1.75f, 0.15f), V3(x, top - hw * 0.08f, 0.15f), 0.08f, Iron); for (float y = 2.7f; y < top - hw * 0.7f; y += 1.05f) g.Bar(V3(-hw, y, 0.15f), V3(hw, y, 0.15f), 0.07f, Iron); g.Box(V3(0, 1.55f, 0.24f), V3(hw * 2.3f, 0.16f, 0.4f), stone, 0);
                    if (on) { Light(c + n * 1.6f, "#ffb867", 6.5f, 0.75f, n); g.Use(Mat.Glow).SoftQuad(V3(0, (1.75f + top) / 2, 0.3f), V3(hw * 1.5f, 0, 0), V3(0, top * 0.5f, 0), Hex("#ffb867", 1), 0.09f); }
                }
                else if (kind == 6)
                {   // closed gate with a lamp over it
                    float hw = Mathf.Min(2.1f, w * 0.34f), gh = Mathf.Min(4.6f, H - 3.2f); g.Slab(DpArch(hw + 0.3f, 0, gh + 0.9f), 0.08f, 0.12f, stone); g.Slab(DpArch(hw, 0, gh + 0.6f), 0.13f, 0.06f, S("#34485a")); for (float x = -hw + 0.35f; x < hw; x += 0.7f) g.Box(V3(x, gh * 0.42f, 0.17f), V3(0.08f, gh * 0.8f, 0.05f), C("#243442"), 0); foreach (float y in new[] { 0.7f, gh * 0.62f }) g.Box(V3(0, y, 0.19f), V3(hw * 2, 0.18f, 0.06f), S("#8a93a8"), 0); g.Box(V3(0, 1.6f, 0.2f), V3(0.09f, 3.2f, 0.06f), Iron, 0);
                    g.Bar(V3(0, gh + 1.5f, 0.1f), V3(0, gh + 1.7f, 0.9f), 0.07f, Iron); g.Cyl(V3(0, gh + 1.7f, 0.9f), V3(0, gh + 1.35f, 0.9f), 0.08f, 0.32f, 8, Iron, Iron); g.Ball(V3(0, gh + 1.33f, 0.9f), Vector3.one * 0.15f, E(z.lamp), E(z.lamp), 7, 4); g.Use(Mat.Glow).Halo(V3(0, gh + 1.3f, 0.95f), 1.3f, Hex(z.lamp, 1), 0.5f); g.Cone(V3(0, gh + 1.2f, 0.9f), V3(0, 0.1f, 1.6f), 0.3f, 2.2f, Hex(z.lamp, 1), 0.07f); Light(c + n * 1.8f, z.lamp, 9, 1.4f, n);
                }
                else if (kind == 7)
                {   // painted board
                    string t = DpWords[dpWord++ * 5 % DpWords.Length]; float hh = Mathf.Min(0.62f, (w - 1.6f) * 0.727f / TextWidth(t)); g.Box(V3(0, H * 0.62f, 0.12f), V3(w - 1.0f, hh + 0.75f, 0.14f), Iron, 0); g.Box(V3(0, H * 0.62f, 0.17f), V3(w - 1.2f, hh + 0.55f, 0.08f), C("#22303c"), 0); Text(t, V3(0, H * 0.62f, 0.23f), Vector3.left, hh, z.neon[0], 1.5f); g.Use(Mat.Glow).SoftQuad(V3(0, H * 0.62f, 0.4f), V3(w * 0.6f, 0, 0), V3(0, 1.4f, 0), Hex(z.neon[0], 1), 0.1f); Light(c + n * 1.6f, z.neon[0], 7, 0.7f, n);
                    g.Use(Mat.Small); Poster(V3(r.F(-1.4f, 1.4f), 2.2f, 0.06f), Vector3.forward, r, 1.5f);
                }
                else
                {   // pipes and a small box with a red eye
                    g.Use(Mat.Prop); foreach (var (x, rad, col) in new[] { (-0.9f, 0.2f, "#8a6a50"), (-0.35f, 0.13f, "#5e7a80") }) { g.Cyl(V3(x, 0, 0.35f), V3(x, H - 0.4f, 0.35f), rad, 8, S(col), false); for (float y = 1.2f; y < H - 1; y += 2.6f) g.Cyl(V3(x, y, 0.35f), V3(x, y + 0.16f, 0.35f), rad * 1.4f, 8, Iron); } g.Soft(V3(1.0f, 1.9f, 0.24f), V3(1.1f, 1.5f, 0.45f), S("#4a6070"), 0.05f); g.Ball(V3(1.0f, 2.35f, 0.5f), Vector3.one * 0.08f, E("#ff4a3a"), E("#ff4a3a"), 6, 4);
                }
            }
        }

        // The rails of the loop, a dark bed under them and a worn yellow line on both sides: here the tram runs.
        static void DpTrack()
        {
            var line = new List<Vector2>(); for (float s = TramWay.Mouth - 1; s < TramWay.Length - TramWay.Mouth + 1;) { line.Add(TramWay.At(s, out var d)); TramWay.At(s + 2.4f, out var e); s += Vector2.Dot(d, e) > 0.9999f ? 2.4f : 2.0f; } line.Add(TramWay.At(TramWay.Length - TramWay.Mouth + 1, out _));
            Ribbon(line, 3.5f, 0.005f, C("#2c3038"), 9); var r = new Rnd(1301);
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i], b = line[i + 1], d = (b - a).normalized, n = new Vector2(d.y, -d.x), m = (a + b) / 2; Keep(m, V2(5.4f, 3), Yaw(d)); Strip(m - n * 1.25f, m + n * 1.25f, 0.34f, 0.0075f, C("#4c4038"), 4); if (i % 2 == 0) foreach (float s in new[] { -1f, 1f }) if (r.P(0.86f)) Strip(m + n * (s * 1.95f) - d * 0.9f, m + n * (s * 1.95f) + d * 0.9f, 0.2f, 0.012f, Mul(C("#e0a83a"), r.F(0.7f, 1)), 9);
            }
            Rails(line.ToArray());
            // wooden ways over the rails and a lamp on a striped post at each
            foreach (float s in new[] { 72f, 108, 160, 198.8f, 238, 290, 326 }) { var p = TramWay.At(s, out var d); var n = new Vector2(d.y, -d.x); for (float k = -2.5f; k <= 2.5f; k += 0.5f) Strip(p + d * k - n * 1.7f, p + d * k + n * 1.7f, 0.42f, 0.0155f, Mul(C("#6a4a38"), r.F(0.8f, 1.15f)), 4); foreach (float q in new[] { -1f, 1f }) DpSignal(p + n * (q * 2.9f) + d * (q * 3.4f), Yaw(n * -q)); }
            // wire over the loop: posts outside of it with an arm
            Vector3 was = default; bool any = false; for (float s = 34; s < TramWay.Length - 22; s += 16.5f)
            {
                var p = TramWay.At(s, out var d); Vector2 o = new Vector2(-d.y, d.x); /* outside, the loop turns right */ var q = p + o * 4.2f; if (Mathf.Abs(q.x) < 7 && q.y < 0) q = p + o * 4.2f + d * 8; /* not in the middle of the way in */ At(q, Yaw(-o)); g.Lathe(new[] { V2(0.24f, 0), V2(0.2f, 0.5f), V2(0.12f, 0.6f), V2(0.08f, 6.6f) }, 7, Iron); g.Bar(V3(0, 6.2f, 0), V3(0, 6.2f, 4.4f), 0.08f, Iron); g.Bar(V3(0, 5.2f, 0), V3(0, 6.15f, 2.2f), 0.05f, Iron); Block1(q);
                var t = V3(p.x, 5.9f, p.y); if (any) { if (TramWay.Near((p + V2(was.x, was.z)) / 2, out _) < 0.6f) Cable(was, t, 0.12f); else { var m = TramWay.At(s - 8.25f, out _); Cable(was, V3(m.x, 5.85f, m.y), 0.05f); Cable(V3(m.x, 5.85f, m.y), t, 0.05f); } } was = t; any = true;
            }
        }
        // Small post that warns of the tram: striped, with two red eyes.
        static void DpSignal(Vector2 p, float yaw)
        {
            At(p, yaw); for (int k = 0; k < 6; k++) g.Cyl(V3(0, k * 0.45f, 0), V3(0, k * 0.45f + 0.45f, 0), 0.09f, 7, k % 2 == 0 ? C("#d8c8b0") : C("#a83a2e"), false); g.Soft(V3(0, 2.85f, 0.05f), V3(1.1f, 0.42f, 0.22f), C("#1d1b26"), 0.05f); foreach (float x in new[] { -0.3f, 0.3f }) { g.Cyl(V3(x, 2.85f, 0.15f), V3(x, 2.85f, 0.2f), 0.14f, 9, x < 0 ? E("#ff4030") : C("#5a1c18")); }
            foreach (float s in new[] { -1f, 1f }) g.Bar(V3(-0.55f, 3.4f - s * 0.28f, 0.02f), V3(0.55f, 3.4f + s * 0.28f, 0.02f), 0.13f, C("#e8dcc4"), 0.05f); g.Use(Mat.Glow).Halo(V3(-0.3f, 2.85f, 0.25f), 1.0f, Hex("#ff4030", 1), 0.55f); Light(Off(p, yaw, 0, 0.6f), "#ff5a40", 4.5f, 0.5f); Block1(p);
        }

        // Halls and walls of the yard are lit along their faces, the open ground by tall lamps.
        static void DpLamps()
        {
            foreach (var p in new[] { V2(-14, -112), V2(14, -112), V2(-14, -84), V2(14, -84), V2(-14, -68), V2(14, -68), V2(-14, 70), V2(14, 70), V2(-14, 90), V2(14, 90), V2(-14, 108), V2(14, 108), V2(-30, 118), V2(30, 118) }) StreetLamp(p, p.x < 0 ? 90 : 270, 0);
            foreach (var (x, z, y) in new[] { (-52f, -36f, 45f), (52f, -36f, 315f), (-52f, 26f, 135f), (52f, 26f, 225f), (-28f, -38f, 0f), (28f, -38f, 0f), (-19f, -18f, 45f), (19f, -20f, 315f), (-17f, 9f, 135f), (17f, 9f, 225f), (-70f, -58f, 0f), (70f, -58f, 0f), (-40f, -58f, 0f), (40f, -58f, 0f), (-72f, 20f, 90f), (72f, 20f, 270f), (-72f, -20f, 90f), (72f, -20f, 270f), (-52f, 58f, 180f), (52f, 58f, 180f), (-74f, 57f, 180f), (74f, 57f, 180f), (-50f, 112f, 180f), (50f, 112f, 180f), (-50f, -112f, 0f), (50f, -112f, 0f),
                (-98f, 8f, 270f), (-98f, -8f, 270f), (98f, 8f, 90f), (98f, -8f, 90f), (-118f, 50f, 180f), (-118f, -50f, 0f), (118f, 50f, 180f), (118f, -50f, 0f), (-110f, -74f, 0f), (110f, -74f, 0f), (-110f, 74f, 180f), (110f, 74f, 180f), (-138f, 0f, 90f), (138f, 0f, 270f), (-66f, -92f, 90f), (66f, -92f, 270f), (-66f, 92f, 90f), (66f, 92f, 270f), (-90f, -138f, 0f), (90f, -138f, 0f), (-90f, 138f, 180f), (90f, 138f, 180f), (-138f, -100f, 90f), (138f, -100f, 270f), (-138f, 100f, 90f), (138f, 100f, 270f) }) StreetLamp(V2(x, z), y, 1);
        }
        static void DpMist()
        {   // steam and low mist, warm over the yard and cold at the edges
            var r = new Rnd(1340); for (int n = 0, i = 0; i < 900 && n < 84; i++) { var p = V2(r.F(-136, 136), r.F(-136, 136)); if (Is(p, 1)) continue; n++; g.World(Mat.Glow, V3(p.x, 0, p.y)); float a = r.F(0, 6.3f), s = r.F(7, 13); g.SoftQuad(V3(p.x, r.F(0.3f, 0.55f), p.y), V3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * 1.7f, V3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * s, Hex(p.magnitude < 70 ? "#d8a078" : "#8aa4c4", 1), 0.05f); }
        }
        static void DpSkyline()
        {   // workers' quarter behind the wall: low houses, saw roofs, chimneys with a red light
            var r = new Rnd(1350); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, col, haze) in new[] { (180f, 14f, 21f, "#2a2c40", 0.25f), (240f, 22f, 34f, "#3a4058", 0.6f) }) for (float a = 0; a < 360;)
            {
                var ax = Dir(a); float w = r.F(12, 24), far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg, m = a + da / 2, off = Mathf.Abs(Mathf.DeltaAngle(m, 0)), h = r.F(h0, h1); if (off < 20) h = Mathf.Min(h, far * 0.1f); Vector2 d = Dir(m), c = d * far, s = new Vector2(d.y, -d.x); float seed = Mathf.Floor(r.F(1, 200)); Color cc = Mul(C(col), r.F(0.88f, 1.14f)); var nn = V3(-d.x, 0, -d.y);
                int P(float x, float y, float v) => g.V(V3(c.x + s.x * x, y, c.y + s.y * x), nn, cc, new Vector4(x + 30, v, seed, haze)); void Q(float x0, float x1, float y0, float x2, float x3, float y1, bool win = false) { int i = P(x0, y0, win ? y0 : -1); P(x1, y0, win ? y0 : -1); P(x3, y1, win ? y1 : -1); P(x2, y1, win ? y1 : -1); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3); }
                Q(-w * 0.52f, w * 0.52f, -2, -w * 0.52f, w * 0.52f, h, true); int top = r.I(0, 9); if (top < 4) for (int k = 0; k < 3; k++) { float x0 = -w * 0.52f + k * w * 0.347f; Q(x0, x0 + w * 0.347f, h, x0, x0 + 0.4f, h + 3); } else if (top < 6) Q(-w * 0.55f, w * 0.55f, h, -w * 0.05f, w * 0.05f, h + w * 0.35f); else if (top < 8 && off > 16) { float e = h + r.F(9, 17); Q(-1.7f, 1.7f, h, -1.1f, 1.1f, e); Q(-1.5f, 1.5f, e, -1.5f, 1.5f, e + 0.8f); }
                a += da * 0.97f;
            }
        }
    }
}

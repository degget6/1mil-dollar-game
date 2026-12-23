using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 5, the Moon: plan, light, edge. x east, z north, -150..150.
    // She lands in the south beside her rocket. The base with domes stands in the middle, a ring track runs round it and eight places lie outside:
    // pizza pad (south-west), rover yard (south-east), greenhouse (west), mining rig (east), radar (north-west), crystals (north-east) and the crater of the last boss in the far north, under the Earth.
    public static partial class CityGenerator
    {
        static readonly Color Dust = C("#717990"), MoWhite = C("#c3cbe0"), MoGrey = C("#78829e"), MoDark = C("#2b314b"), MoOrange = C("#d8772e"), MoRed = C("#b43a3a"), MoRockLo = C("#454d6b"), MoRockHi = C("#8b95b3");
        const string MoWarm = "#ffb052";
        static readonly Vector2 MoArena = V2(0, 104);

        static Level MoonLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -116), build = MoonCity, minPlaces = 38, sun = V2(24, 110), outside = 8, arena = 18, ground = Dust, groundType = 0,
            places = new[] { MoArena, V2(0, -88), V2(-34, -106), V2(32, -108), V2(-52, -84), V2(-78, -56), V2(-104, -62), V2(-98, -90), V2(-60, -112), V2(60, -112), V2(48, -78), V2(80, -52), V2(106, -72), V2(94, -98), V2(0, -46), V2(-46, -34), V2(46, -20), V2(0, -26), V2(-24, 24), V2(24, 24), V2(-52, 8), V2(56, 16), V2(0, 54), V2(-76, 16), V2(-108, 22), V2(-122, -14), V2(-92, -36), V2(78, 20),
                V2(120, 14), V2(118, -32), V2(76, -26), V2(-58, 50), V2(-104, 48), V2(-70, 88), V2(-46, 78), V2(56, 52), V2(104, 50), V2(98, 76), V2(66, 86), V2(44, 72), V2(-28, 66), V2(26, 62), V2(-128, 40), V2(126, 42), V2(-130, -40), V2(26, -72), V2(-26, -68) },
            materials = m => { m[Mat.Ground] = Material_("City5 Ground", "Night/MoonGround"); m[Mat.Skyline] = m[Mat.Prop]; },
            mood = l =>
            {
                l.sky = Material_("City5 Sky", "Night/MoonSky"); l.moonDir = Quaternion.Euler(-21, 0, 0) * Vector3.forward; l.fog = C("#0b0e20"); l.fogStart = 110; l.fogEnd = 520; l.ambientSky = C("#657098"); l.ambientSide = C("#565e80"); l.ambientGround = C("#46485c"); l.moon.color = C("#e4ecff"); l.moon.intensity = 1.35f;
            }
        };

        static void MoonCity()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear(); moTracks = 0; moWay.Clear(); moPits.Clear();
            Up(Oval(V2(0, 3), 42, 42, 72), C("#4b5573")); Up(RectP(60, -92, 100, -58), C("#4b5573")); Up(Oval(V2(-78, -76), 15, 15, 48), C("#56617f")); Up(Oval(V2(-86, 68), 13, 13, 40), C("#4b5573"));
            for (int j = 0; j < map.H; j++) for (int i = 0; i < map.W; i++)
            {
                var c = map.Origin + new Vector2(i + 0.5f, j + 0.5f) * CityMap.Cell; float over = c.magnitude - MoEdge(Yaw(c)); if (over < 0) continue;
                map.Flags[j * map.W + i] = CityMap.Blocked | CityMap.Tall; heights.h[j * map.W + i] = Mathf.Min(9, over * 0.9f);
            }
            GroundMeshes(); MoWall(); Keep(level.spawn, V2(12, 16)); Keep(MoArena, V2(34, 34)); Keep(MoArena, V2(34, 34), 45);
            MoTracks(); MoPlaces();
        }

        // Where the plain ends, by compass angle.
        static float MoEdge(float yaw)
        {
            var d = Dir(yaw); float x = Mathf.Abs(d.x), y = Mathf.Abs(d.y); return 134 / Mathf.Pow(x * x * x + y * y * y, 1 / 3f) + (Mathf.PerlinNoise(d.x * 5 + 20, d.y * 5 + 20) - 0.5f) * 11;
        }
        static void MoWall()
        {   // one skin: slope of the crater wall, its far side, and the mountains behind it
            const int N = 300; var prof = new[] { (0f, -0.1f), (1.6f, 2.2f), (4.2f, 6.4f), (6.5f, 9.4f), (10, 12.4f), (14, 13.4f), (22, 8), (48, 3), (74, 24), (104, 46), (150, 20), (200, -8) }; var p = new Vector3[N + 1, prof.Length];
            for (int i = 0; i <= N; i++) for (int k = 0; k < prof.Length; k++)
            {
                float yaw = i % N * 360f / N; var d = Dir(yaw); float n1 = Mathf.PerlinNoise(d.x * 14 + 60, d.y * 14 + 60 + k * 0.35f), n2 = Mathf.PerlinNoise(d.x * 38 + 90, d.y * 38 + 90 + k), big = Mathf.PerlinNoise(d.x * 6 + 120 + k * 0.4f, d.y * 6 + 120); var (o, y) = prof[k];
                if (k > 0 && k < 8) { y *= 0.72f + 0.5f * n1 + 0.22f * (n2 - 0.5f); o += (n2 - 0.5f) * Mathf.Min(k * 0.9f, 3); } else if (k >= 8) { y = y > 0 ? y * (0.25f + 2.1f * big * big + 0.45f * (n1 - 0.4f)) : y; o += (n1 - 0.5f) * 16; }
                var q = d * (MoEdge(yaw) + o); p[i, k] = V3(q.x, y, q.y);
            }
            Color Tint(Vector3 q, Vector3 n) => Color.Lerp(MoRockLo, MoRockHi, Mathf.Clamp01(n.y * 0.75f + 0.12f + (Mathf.PerlinNoise(q.x * 0.11f + 50, q.z * 0.11f + q.y * 0.3f + 50) - 0.5f) * 0.6f));
            MoSkin(p, null, Tint, k => k < 5 ? Mat.Solid : Mat.Skyline, 0.45f);
        }

        // Surface over a grid of points, shaded between flat facets (0) and smooth (1). core = a point inside, null = seen from above.
        static void MoSkin(Vector3[,] p, Vector3? core, Func<Vector3, Vector3, Color> tint, Func<int, Mat> mat, float soft)
        {
            int U = p.GetLength(0), V = p.GetLength(1); bool ring = (p[0, V / 2] - p[U - 1, V / 2]).sqrMagnitude < 1e-6f; var n = new Vector3[U, V];
            Vector3 Out(Vector3 f, Vector3 at) { var o = core.HasValue ? at - core.Value : Vector3.up; if (f.sqrMagnitude < 1e-10f) f = o; f.Normalize(); return Vector3.Dot(f, o) < 0 ? -f : f; }
            for (int i = 0; i < U; i++) for (int k = 0; k < V; k++) { Vector3 a = p[i > 0 ? i - 1 : ring ? U - 2 : 0, k], b = p[i < U - 1 ? i + 1 : ring ? 1 : U - 1, k]; n[i, k] = Out(Vector3.Cross(b - a, p[i, Mathf.Min(k + 1, V - 1)] - p[i, Mathf.Max(k - 1, 0)]), p[i, k]); }
            for (int i = 0; i + 1 < U; i++) for (int k = 0; k + 1 < V; k++)
            {
                Vector3 a = p[i, k], b = p[i + 1, k], c = p[i + 1, k + 1], d = p[i, k + 1], mid = (a + b + c + d) / 4, f = Out(Vector3.Cross(c - a, d - b), mid); var m = mat(k); if (core.HasValue) g.Use(m); else g.World(m, mid);
                int Vert(Vector3 q, Vector3 s) { var w = Vector3.Lerp(f, s, soft).normalized; return g.V(q, w, tint(q, w)); }
                int v = Vert(a, n[i, k]); Vert(b, n[i + 1, k]); Vert(c, n[i + 1, k + 1]); Vert(d, n[i, k + 1]); g.T(v, v + 1, v + 2); g.T(v, v + 2, v + 3);
            }
        }

        static int moTracks; static readonly List<(Vector2 p, float yaw)> moWay = new(); // places for lamps along the tracks
        // Rover road: two ruts in the dust along a smooth curve; stays free of things.
        static void MoTrack(params Vector2[] p)
        {
            float y = 0.010f + moTracks++ % 12 * 0.0022f; var q = new List<Vector2>(); int n = p.Length; bool loop = p[0] == p[n - 1];
            Vector2 P(int i) => loop ? p[(i + n - 1) % (n - 1)] : p[Mathf.Clamp(i, 0, n - 1)];
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 8; k++) { float t = k / 8f, t2 = t * t, t3 = t2 * t; Vector2 a = P(i - 1), b = P(i), d = P(i + 1), e = P(i + 2); q.Add(0.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t2 + (3 * b - a - 3 * d + e) * t3)); } q.Add(p[n - 1]);
            Vector2 Side(int i) { var d = (q[i < q.Count - 1 ? i + 1 : loop ? 1 : i] - q[i > 0 ? i - 1 : loop ? q.Count - 2 : 0]).normalized; return new Vector2(d.y, -d.x) * 1.9f; } float lamp = 8;
            for (int i = 0; i + 1 < q.Count; i++)
            {
                Vector2 a = q[i], b = q[i + 1], s = Side(i), e = Side(i + 1); int tr = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 0.42f)); if (IsUp(a) && IsUp(b)) continue; g.World(Mat.Ground, V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2));
                int v = g.V(V3(a.x - s.x, y, a.y - s.y), Vector3.up, Dust, new Vector4(13, -1, 0)); g.V(V3(b.x - e.x, y, b.y - e.y), Vector3.up, Dust, new Vector4(13, -1, tr)); g.V(V3(b.x + e.x, y, b.y + e.y), Vector3.up, Dust, new Vector4(13, 1, tr)); g.V(V3(a.x + s.x, y, a.y + s.y), Vector3.up, Dust, new Vector4(13, 1, 0)); g.T(v, v + 1, v + 2); g.T(v, v + 2, v + 3);
                Keep((a + b) / 2, V2(5.5f, (b - a).magnitude + 1), Yaw(b - a)); if ((lamp += (b - a).magnitude) > 19) { lamp = 0; moWay.Add(((a + b) / 2, Yaw(b - a))); }
            }
        }
        static void MoTracks()
        {
            var ring = new List<Vector2>(); for (int k = 0; k <= 16; k++) ring.Add(V2(0, 3) + Dir(k % 16 * 22.5f) * 49); MoTrack(ring.ToArray());
            MoTrack(V2(0, -104), V2(1, -84), V2(-1, -64), V2(0, -46)); MoTrack(V2(0, 52), V2(1, 59), V2(0, 66));
            MoTrack(V2(-4, -98), V2(-26, -90), V2(-46, -82), V2(-63, -78)); MoTrack(V2(4, -98), V2(24, -92), V2(42, -84), V2(60, -78)); MoTrack(V2(-94, -78), V2(-108, -60), V2(-112, -38), V2(-104, -22)); MoTrack(V2(-49, 3), V2(-62, 6), V2(-76, 8), V2(-88, 18), V2(-94, 36), V2(-90, 54));
            MoTrack(V2(100, -70), V2(112, -54), V2(112, -36), V2(108, -20)); MoTrack(V2(49, 3), V2(62, 6), V2(76, 10), V2(86, 22), V2(88, 40)); MoTrack(V2(-73, 72), V2(-56, 74), V2(-38, 66), V2(-20, 60), V2(-2, 62)); MoTrack(V2(70, 66), V2(52, 64), V2(34, 58), V2(16, 60), V2(2, 62));
        }

        public static readonly (string, float, float, float, float)[] MoonSpots = {
            ("start", 0, -116, 0, 12), ("start_rocket", -4, -112, 300, 8), ("start_back", 2, -92, 190, 8), ("plain", 14, -76, 10, 14), ("base", 0, -48, 0, 6), ("base_play", -7, -29, 40, 17), ("base_north", 6, 44, 185, 9), ("solar", 38, -26, 160, 13),
            ("pizza", -52, -80, 280, 10), ("pizza_in", -74, -86, 330, 15), ("yard", 56, -84, 62, 10), ("yard_in", 84, -78, 330, 13), ("green", -72, -2, 262, 7), ("green_side", -98, -26, 0, 11), ("rig", 72, -10, 80, 6), ("rig_side", 98, 22, 175, 10), ("radar", -60, 58, 290, 3), ("radar_play", -76, 52, 330, 14),
            ("crystals", 62, 56, 55, 9), ("crystals_in", 86, 72, 20, 12), ("arena_gate", 0, 64, 0, 6), ("arena", 0, 86, 0, 5), ("arena_play", 6, 104, 0, 15), ("arena_back", 0, 118, 180, 12), ("edge_west", -124, -18, 300, 9), ("edge_east", 122, 20, 60, 9), ("edge_south", 40, -120, 160, 9),
            ("jump_start", 0, -108, 0, 15), ("jump_base", 0, -36, 10, 17), ("jump_plain", 30, -70, 330, 17), ("jump_arena", 0, 72, 0, 17), ("jump_yard", 70, -74, 40, 20), ("jump_green", -80, -20, 300, 17) };
        public static readonly (string, Vector3, Vector3)[] MoonClose = { ("close_rover", new(66, 2.2f, -62), new(71, 0.8f, -66)), ("close_rocket", new(-6, 3, -114), new(-15, 5, -104)), ("air_south", new(0, 55, -150), new(0, 0, -50)), ("air_north", new(-30, 60, 10), new(0, 0, 90)), ("air_west", new(-40, 50, -40), new(-95, 0, 10)), ("air_east", new(40, 50, -40), new(95, 0, 10)), ("sky", new(0, 3, 40), new(0, 25, 104)), ("sky_sun", new(0, 3, 40), new(-90, 50, 70)) };
    }
}

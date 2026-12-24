using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 8, the winter square: plan, light, streets with snowy houses. x east, z north, -150..150. It takes turns with the night city as the first place of a night.
    // She comes from the south. In the middle stands the big tree; round it lie the ice rink (west), the fair (east), the slide (north-west), the town hall (north-east), the snowmen (south-west) and the gingerbread houses (south-east), the gate is in the north.
    // The street heaters stand at Lanterns.At, the same points the game lights them at.
    public static partial class CityGenerator
    {
        static bool Snowy => levelId == 8; // houses of the old town wear snow here
        static readonly Color Snow = C("#d3def0"), SnowD = C("#93a6cc"), Ice = S("#8fcdee"), WnRed = C("#b0302e"), WnGreen = C("#2f6a55");
        static readonly string[] WnBulbs = { "#ffc65a", "#ff6a4a", "#6ae0b0", "#7ab8ff" };
        static readonly Zone
            WnMid = new() { walls = new[] { "#5a6c94", "#7a5a78", "#4f7a88", "#8a6a62", "#64609a" }, neon = new[] { "#ffc46a" }, slab = "#8494b4", lamp = "#ffc878", tree = 3, pave = 6 },
            WnSouthZ = new() { walls = new[] { "#8a5450", "#5c6690", "#7c6a80", "#4c7282" }, neon = new[] { "#ffc46a" }, slab = "#7f8db0", lamp = "#ffc070", tree = 3, pave = 6 },
            WnRinkZ = new() { walls = new[] { "#486c96", "#56809a", "#5e6aa0" }, neon = new[] { "#8fe0ff" }, slab = "#8098bc", lamp = "#a8dcff", tree = 3, pave = 6 },
            WnFairZ = new() { walls = new[] { "#98544c", "#8a6450", "#74527a" }, neon = new[] { "#ffc46a" }, slab = "#8a8aa6", lamp = "#ffb867", tree = 1, pave = 6 },
            WnHillZ = new() { walls = new[] { "#526a9c", "#6472a4", "#4c7890" }, neon = new[] { "#a8d8ff" }, slab = "#8698c0", lamp = "#b8d8ff", tree = 3, pave = 6 },
            WnHallZ = new() { walls = new[] { "#806478", "#5a6a98", "#8c6c5c" }, neon = new[] { "#ffd890" }, slab = "#8792b0", lamp = "#ffd08a", tree = 3, pave = 6 },
            WnManZ = new() { walls = new[] { "#46587e", "#50607a", "#465a70" }, neon = new[] { "#9ab8ff" }, slab = "#7484a8", lamp = "#9ab4ff", tree = 3, pave = 6 },
            WnCakeZ = new() { walls = new[] { "#a06070", "#8c5a50", "#7a5a90" }, neon = new[] { "#ff9ac8" }, slab = "#8e88a8", lamp = "#ffb0c8", tree = 2, pave = 6 };
        static Zone WnZone(Vector2 p)
        {
            if (Mathf.Abs(p.x) < 57) return p.y > -54 ? WnMid : WnSouthZ; if (Mathf.Abs(p.y) < 50) return p.x < 0 ? WnRinkZ : WnFairZ; return p.x < 0 ? p.y < 0 ? WnManZ : WnHillZ : p.y < 0 ? WnCakeZ : WnHallZ;
        }

        static Level WinterLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -124), build = WinterTown, zone = WnZone, minPlaces = 36, ground = C("#a3aabd"), groundType = 7, sun = new(40, 180 + 34), outside = 14, doorFrame = OldDoorFrame, doorLeaf = OldDoorLeaf, doorLight = "#2fe6ff", doorLight2 = "#ff3fd0",
            places = new[] { V2(0, -92), V2(0, -62), V2(-24, -44), V2(24, -44), V2(-20, -8), V2(20, -8), V2(-20, 26), V2(20, 26), V2(-46, 4), V2(46, 4), V2(0, 46), V2(0, 78), V2(0, 104), V2(-30, 126), V2(30, 126), V2(-44, 122), V2(44, 122), V2(-30, -128), V2(30, -128), V2(-56, -114), V2(56, -114), V2(-78, 24), V2(-78, -24), V2(-98, 14), V2(-98, -14), V2(-134, 0), V2(-98, 40),
                V2(78, 24), V2(78, -24), V2(98, 40), V2(98, -40), V2(134, 0), V2(-70, 84), V2(-126, 84), V2(-126, 126), V2(-72, 126), V2(72, 84), V2(126, 84), V2(128, 126), V2(70, 126), V2(-70, -84), V2(-126, -84), V2(-126, -126), V2(-72, -126), V2(70, -84), V2(126, -84), V2(128, -126), V2(72, -126), V2(-98, -40) },
            materials = m => m[Mat.Skyline] = Material_("City8 Skyline", "Night/Skyline"),
            mood = l =>
            {
                var sky = l.sky = Material_("City8 Sky", "Night/Sky"); sky.SetColor("_Top", C("#071230")); sky.SetColor("_Mid", C("#1d3c74")); sky.SetColor("_Hor", C("#8ea6d8")); sky.SetColor("_MoonCol", C("#eef4ff")); sky.SetFloat("_MoonRadius", 10); sky.SetVector("_Halo", new Vector4(0.26f, 0.36f, 0.56f)); sky.SetVector("_CloudA", new Vector4(0.02f, 0.07f, 0.13f)); sky.SetVector("_CloudB", new Vector4(0.22f, 0.40f, 0.52f));
                l.fog = C("#43527c"); l.fogStart = 24; l.fogEnd = 250; l.ambientSky = C("#6c7ca6"); l.ambientSide = C("#66709a"); l.ambientGround = C("#646a88"); l.moon.color = C("#bccbf0"); l.moon.intensity = 0.95f;
            }
        };

        static void WinterTown()
        {
            oldShop = 0; WnPlan(); GroundMeshes(); WnWays(); foreach (var b in blocks) OldBlock(b.p, new Rnd(b.seed), b.depth); WnEdge(); WnSkyline(); Door(V2(0, 138), 180); for (int k = 0; k < Lanterns.At.Length; k++) WnHeater(Lanterns.At[k]);
            WnTree(); WnSquare(); WnRink(); WnFair(); WnSlide(); WnHall(); WnSnowmen(); WnSweets(); WnNorth(); WnSouth(); WnLamps(); WnFill(); WnDrifts();
        }

        static void WnPlan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear(); float[] w = { 3, 3, 3, 3 };
            foreach (float s in new[] { -1f, 1f })
            {
                void H(float x0, float z0, float x1, float z1, float depth = 10) => B(s < 0 ? RectP(-x1, z0, -x0, z1) : RectP(x0, z0, x1, z1), w, depth);
                H(20, -104, 52, -62); H(20, 66, 52, 106); H(64, 46, 92, 64, 9); H(64, -64, 92, -46, 9);
            }
            // outer ring of houses: cells and shadows, the fronts come in WnEdge
            for (int k = 0; k < 4; k++) map.Stamp(Pol(k * 90, 145.5f), k % 2 == 0 ? V2(300, 9) : V2(9, 300), 0, 3); map.Stamp(V2(-24.4f, 141), V2(39.2f, 1), 0, 3); map.Stamp(V2(24.4f, 141), V2(39.2f, 1), 0, 3);
        }
        static void WnEdge()
        {
            const float E1 = DpEnd; var r = new Rnd(1601); OldRow(V2(-E1, E1), V2(-5, E1), 9, r); OldRow(V2(5, E1), V2(E1, E1), 9, r); OldRow(V2(E1, E1), V2(E1, -E1), 9, r); OldRow(V2(E1, -E1), V2(-E1, -E1), 9, r); OldRow(V2(-E1, -E1), V2(-E1, E1), 9, r);
        }
        // Snow on a ledge and icicles under it, drawn in the space of a house front: x along it, +z the street.
        static void WnLedge(float L, float y, float z, float depth, Rnd r, bool drip)
        {
            g.Soft(V3(0, y, z), V3(L, 0.2f, depth), Snow, 0.07f); if (!drip) return; for (float x = -L / 2 + r.F(0.2f, 0.9f); x < L / 2 - 0.2f; x += r.F(0.35f, 1.5f)) { float h = r.F(0.25f, 0.8f), t = r.F(0.05f, 0.09f); g.Slab(new[] { V2(x - t, y - 0.3f), V2(x + t, y - 0.3f), V2(x, y - 0.3f - h) }, z + depth * 0.32f, 0.07f, S("#b8dcf4")); }
        }

        // Ways swept free of snow: old cobbles with a trodden edge, and the tracks of sledges beside them.
        static void WnWay(float w, float y, params Vector2[] p)
        {
            var q = new List<Vector2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 6; k++) { float t = k / 6f, t2 = t * t, t3 = t2 * t; Vector2 a = p[Mathf.Max(i - 1, 0)], b = p[i], d = p[i + 1], e = p[Mathf.Min(i + 2, p.Length - 1)]; q.Add(0.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t2 + (3 * b - a - 3 * d + e) * t3)); } q.Add(p[^1]);
            Ribbon(q, w + 1.5f, y, C("#8790a8"), 7); Ribbon(q, w, y + 0.0035f, C("#646a82"), 10); for (int i = 0; i + 1 < q.Count; i++) Keep((q[i] + q[i + 1]) / 2, V2(w + 0.4f, (q[i + 1] - q[i]).magnitude + 0.4f), Yaw(q[i + 1] - q[i]));
        }
        static void WnWays()
        {
            Vector2 c = V2(0, 6); Poly(Oval(c, 19.5f, 19.5f, 48), 0.003f, C("#8790a8"), 7); WnWay(9, 0.004f, V2(0, -141), V2(0, -80), V2(0, -10)); WnWay(9, 0.0042f, V2(0, 20), V2(0, 80), V2(0, 138)); WnWay(7, 0.0044f, V2(-15, 2), V2(-40, 0), V2(-68, 0)); WnWay(7, 0.0046f, V2(15, 2), V2(40, 0), V2(90, 0));
            foreach (float s in new[] { -1f, 1f }) { WnWay(4.4f, 0.0048f, V2(s * 11, -8), V2(s * 34, -36), V2(s * 58, -56), V2(s * 68, -78), V2(s * 92, -92)); WnWay(4.4f, 0.005f, V2(s * 11, 18), V2(s * 34, 38), V2(s * 58, 55), V2(s * 68, 76), V2(s * 92, 88)); WnWay(4, 0.0052f, V2(s * 4, 118), V2(s * 34, 120), V2(s * 62, 112), V2(s * 84, 98)); WnWay(4, 0.0054f, V2(s * 4, -120), V2(s * 34, -119), V2(s * 62, -110), V2(s * 82, -98)); WnWay(4, 0.0056f, V2(s * 134, -96), V2(s * 137, -40), V2(s * 137, 40), V2(s * 132, 92)); }
            Poly(Oval(c, 17.5f, 17.5f, 48), 0.0096f, C("#686e88"), 6); CyCircle(c, 17.2f, 0.5f, C("#7a83a4"), 9, 0.0105f); CyCircle(c, 9.4f, 0.4f, C("#7a83a4"), 9, 0.0105f); var r = new Rnd(1640);
            for (int k = 0; k < 46; k++)
            {   // tracks: two thin lines that bend
                var p = V2(r.F(-132, 132), r.F(-132, 132)); float a = r.F(0, 360), turn = r.F(-9, 9); var l = new List<Vector2>(); for (int i = 0; i < 9; i++) { if (Is(p, 1) || IsUp(p)) break; l.Add(p); p += Dir(a) * 2.6f; a += turn; } if (l.Count < 4) continue; foreach (float o in new[] { -0.33f, 0.33f }) { var q = new List<Vector2>(); for (int i = 0; i < l.Count; i++) { var d = (l[Mathf.Min(i + 1, l.Count - 1)] - l[Mathf.Max(i - 1, 0)]).normalized; q.Add(l[i] + V2(d.y, -d.x) * o); } Ribbon(q, 0.13f, 0.0025f, C("#6f7a9c"), 9); }
            }
        }
        // What stands between the big places: islands with a fir, stars of ice, low walls of swept snow.
        static void WnFill()
        {
            var r = new Rnd(1645); foreach (var (x, z) in new[] { (-30f, -40f), (30f, -40f), (-52f, 24f), (52f, 24f), (-58f, -34f), (58f, -34f), (-58f, 36f), (58f, 36f), (-92f, 78f), (94f, 72f), (-94f, -70f), (110f, -76f), (-66f, 116f), (66f, 116f), (-64f, -118f), (64f, -116f), (-122f, 66f), (124f, 64f), (-122f, -64f), (124f, -62f), (-24f, 116f), (24f, 116f), (84f, 96f), (122f, 100f), (-130f, 104f), (-74f, 72f) }) WnIsland(V2(x, z), r);
            foreach (var (x, z, y, k) in new[] { (-56f, 9f, 60f, 0), (-56f, -9f, 120f, 1), (56f, 9f, 300f, 2), (56f, -9f, 240f, 0), (-14f, 58f, 150f, 1), (14f, 58f, 210f, 0), (-24f, -30f, 20f, 2), (24f, -30f, 340f, 1), (-84f, 100f, 90f, 0), (82f, 104f, 300f, 2), (-14f, -54f, 0f, 0), (15f, -46f, 0f, 2) }) WnIce(V2(x, z), y, k, r);
            foreach (var (x0, z0, x1, z1) in new[] { (-54f, -46f, -46f, -52f), (54f, -46f, 46f, -52f), (-54f, 48f, -46f, 54f), (54f, 48f, 46f, 54f), (-60f, 64f, -60f, 76f), (60f, 64f, 60f, 76f), (-60f, -64f, -60f, -76f), (60f, -64f, 60f, -76f), (-66f, 44f, -66f, 36f), (66f, 44f, 66f, 36f), (-66f, -44f, -66f, -36f), (66f, -44f, 66f, -36f) }) WnIceWall(V2(x0, z0), V2(x1, z1), 0.9f, r, false);
            for (int i = 0, n = 0; i < 500 && n < 42; i++) { var p = V2(r.F(-136, 136), r.F(-136, 136)); if ((p - V2(0, 6)).magnitude < 24 || !Free(p, V2(7, 7), 0, 0.3f)) continue; if (WnFir(p, r.F(0.85f, 1.25f), r.P(0.35f), r)) { n++; Keep(p, V2(10, 10)); } }
        }

        static void WnLamps()
        {
            foreach (var p in new[] { V2(-14, -118), V2(14, -118), V2(-14, -98), V2(14, -98), V2(-14, -70), V2(14, -70), V2(-15, 72), V2(15, 72), V2(-15, 104), V2(15, 104), V2(-30, 112), V2(30, 112) }) StreetLamp(p, p.x < 0 ? 90 : 270, 0);
            foreach (var (x, z, y) in new[] { (-52f, -34f, 90f), (52f, -34f, 270f), (-52f, 40f, 90f), (52f, 40f, 270f), (-22f, -52f, 0f), (22f, -52f, 0f), (-24f, 56f, 180f), (24f, 56f, 180f), (-58f, -110f, 90f), (58f, -110f, 270f), (-58f, 112f, 90f), (58f, 112f, 270f), (-60f, -20f, 90f), (60f, -20f, 270f), (-60f, 20f, 90f), (60f, 20f, 270f), (-98f, 42f, 180f), (-98f, -42f, 0f), (98f, 44f, 180f), (98f, -44f, 0f), (-138f, 16f, 90f), (-138f, -16f, 90f), (138f, 16f, 270f), (138f, -16f, 270f),
                (-66f, 74f, 180f), (66f, 74f, 180f), (-66f, -74f, 0f), (66f, -74f, 0f), (-112f, 72f, 180f), (112f, 72f, 180f), (-112f, -72f, 0f), (112f, -72f, 0f), (-138f, 104f, 90f), (138f, 104f, 270f), (-138f, -104f, 90f), (138f, -104f, 270f), (-92f, 138f, 180f), (92f, 138f, 180f), (-92f, -138f, 0f), (92f, -138f, 0f), (-60f, 134f, 180f), (60f, 134f, 180f), (-60f, -134f, 0f), (60f, -134f, 0f) }) StreetLamp(V2(x, z), y, 0);
        }
        static void WnDrifts()
        {   // heaps along the walls, footprints of nobody, cold breath over the ground
            var r = new Rnd(1650); for (int i = 0, n = 0; i < 1200 && n < 170; i++) { var p = V2(r.F(-139, 139), r.F(-139, 139)); bool wall = false; for (int k = 0; k < 4; k++) wall |= Is(p + Dir(k * 90) * 2.4f, CityMap.Tall); if (!wall && r.P(0.7f)) continue; if (WnHeap(p, r.F(0.7f, wall ? 2.3f : 1.6f), r)) n++; }
            for (int n = 0, i = 0; i < 900 && n < 90; i++) { var p = V2(r.F(-136, 136), r.F(-136, 136)); if (Is(p, 1)) continue; n++; g.World(Mat.Glow, V3(p.x, 0, p.y)); float a = r.F(0, 6.3f), s = r.F(7, 14); g.SoftQuad(V3(p.x, r.F(0.3f, 0.6f), p.y), V3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * 1.7f, V3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * s, Hex("#a8c4f4", 1), 0.045f); }
        }
        static void WnSkyline()
        {   // roofs of the town under snow, behind them white hills
            var r = new Rnd(1660); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, col, haze, kind) in new[] { (178f, 15f, 22f, "#3a4a78", 0.25f, 0), (225f, 20f, 30f, "#5268a0", 0.5f, 0), (300f, 24f, 58f, "#a8bce4", 0.72f, 1) }) for (float a = 0; a < 360;)
            {
                var ax = Dir(a); float w = kind == 1 ? r.F(50, 90) : r.F(9, 17), far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg, m = a + da / 2, off = Mathf.Abs(Mathf.DeltaAngle(m, 0)), h = r.F(h0, h1); if (off < 20) h = Mathf.Min(h, far * 0.1f); Vector2 d = Dir(m), c = d * far, s = new Vector2(d.y, -d.x); float seed = Mathf.Floor(r.F(1, 200)); Color cc = Mul(C(col), r.F(0.88f, 1.14f)); var nn = V3(-d.x, 0, -d.y);
                int P(float x, float y, float v) => g.V(V3(c.x + s.x * x, y, c.y + s.y * x), nn, cc, new Vector4(x + 30, v, seed, haze)); void Q(float x0, float x1, float y0, float x2, float x3, float y1, bool win = false) { int i = P(x0, y0, win ? y0 : -1); P(x1, y0, win ? y0 : -1); P(x3, y1, win ? y1 : -1); P(x2, y1, win ? y1 : -1); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3); }
                if (kind == 1) { Q(-w, w, -2, -w * 0.45f, w * 0.4f, h * 0.7f); Q(-w * 0.45f, w * 0.4f, h * 0.7f, -w * 0.06f, w * 0.05f, h); a += da * 0.8f; continue; }
                Q(-w * 0.52f, w * 0.52f, -2, -w * 0.52f, w * 0.52f, h, true); cc = Mul(C("#a4b6dc"), r.F(0.8f, 1)); int top = r.I(0, 8); if (top < 6) Q(-w * 0.57f, w * 0.57f, h, -w * 0.05f, w * 0.05f, h + w * r.F(0.4f, 0.6f)); else if (top == 6 && off > 16) { cc = Mul(C(col), 0.95f); float e = h + r.F(8, 14); Q(-2.2f, 2.2f, h, -2, 2, e, true); cc = C("#a4b6dc"); Q(-2.8f, 2.8f, e, -0.1f, 0.1f, e + 8); } else Q(-w * 0.55f, w * 0.55f, h, -w * 0.4f, w * 0.4f, h + 3);
                a += da * 0.97f;
            }
        }
    }
}

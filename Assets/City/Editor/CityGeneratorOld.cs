using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 2, the old town inside a fortress wall: plan, mood, lamps, skyline. Houses are in CityGeneratorOldHouses.cs, landmarks and squares in CityGeneratorOldPlaces.cs.
    public static partial class CityGenerator
    {
        const float WallAt = 141; // inner face of the fortress wall
        static readonly Zone
            ZoMarket = new() { walls = new[] { "#a37a3e", "#98583c", "#6f7f5c", "#4f7480", "#a88d5c", "#8f5a54" }, neon = new[] { "#ffc46a" }, slab = "#5a5648", lamp = "#ffa63c", tree = 1, pave = 6 },
            ZoNorth = new() { walls = new[] { "#4f7a80", "#5c8a7c", "#8f8a68", "#a37a4a", "#46667c" }, neon = new[] { "#ffc46a" }, slab = "#4b5a58", lamp = "#ffb04e", tree = 3, pave = 6 },
            ZoChoc = new() { walls = new[] { "#8a5236", "#a86c40", "#74483a", "#b08a56", "#96604e" }, neon = new[] { "#ffc46a" }, slab = "#5c4c40", lamp = "#ff9c3a", tree = 1, pave = 6 },
            ZoChurch = new() { walls = new[] { "#7c8a78", "#9c8f6e", "#5f7c80", "#8c7058", "#6c8468" }, neon = new[] { "#ffc46a" }, slab = "#4e5a56", lamp = "#ffb456", tree = 5, pave = 6 },
            ZoSouth = new() { walls = new[] { "#8f4f3a", "#a3683e", "#7a5a44", "#5e7462", "#9c7848" }, neon = new[] { "#ffc46a" }, slab = "#544c42", lamp = "#ffa040", tree = 4, pave = 6 },
            ZoPark = new() { walls = new[] { "#54806c", "#7c8a60", "#4a7074", "#8f7c50" }, neon = new[] { "#ffc46a" }, slab = "#45574c", lamp = "#ffbe62", tree = 0, pave = 6 };
        static Zone OldZone(Vector2 p)
        {
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) < 46) return ZoMarket; if (p.y > 40) return p.x > 45 ? ZoChoc : p.x > -56 ? ZoNorth : ZoChurch; if (p.x < -40) return p.y > 0 ? ZoChurch : ZoPark; return p.y < 0 ? ZoSouth : ZoChoc;
        }

        static Level OldLevel => new Level
        {
            min = V2(-150, -150), size = 300, spawn = V2(0, -22), build = OldTown, zone = OldZone, doorFrame = OldDoorFrame, doorLeaf = OldDoorLeaf, doorLight = "#2fe6ff", doorLight2 = "#ff3fd0", minPlaces = 34, ground = C("#4a5650"), groundType = 10, materials = m => m[Mat.Skyline] = Material_("City Skyline2", "Night/Skyline"), mood = OldMood,
            places = new[] { V2(-22, -14), V2(24, -8), V2(-10, 30), V2(34, 32), V2(0, 58), V2(0, 88), V2(-14, 118), V2(38, 108), V2(48, 80), V2(41, 51), V2(66, 40), V2(100, 98), V2(76, 100), V2(134, 108), V2(136, 62), V2(108, 38), V2(120, -20), V2(94, -16), V2(100, 14), V2(60, 2), V2(56, -34), V2(62, -62), V2(88, -70), V2(136, -66), V2(120, -112), V2(84, -116), V2(56, -122), V2(35, -60), V2(20, -88), V2(0, -60), V2(0, -92), V2(-20, -124), V2(-51, -90), V2(-60, -60), V2(-96, -72), V2(-116, -110), V2(-80, -120), V2(-80, -22), V2(-60, 1), V2(-110, 0), V2(-136, -24), V2(-78, 20), V2(-100, 44), V2(-124, 62), V2(-92, 84), V2(-54, 88), V2(-48, 56), V2(-66, 53), V2(-34, 108), V2(-72, 109), V2(-136, 118) }
        };
        public static readonly (string, float, float, float, float)[] OldSpots = {
                ("market_moon", 0f, -22f, 0f, 3f), ("market_play", 0, -22, 0, 17), ("market_side", -24, 28, 140, 9), ("market_back", 4, 30, 195, 8), ("moon_avenue", -2, 56, 3, 4), ("moon_shop", 0, 116, 0, 5), ("north_lane", 20, 108.5f, 90, 8), ("chocolate", 72, 90, 60, 8), ("chocolate_wall", 116, 106, 225, 6), ("curved_lane", 42, 52, 60, 9), ("east_street", 48, -1, 90, 7), ("arsenal", 88, -28, 60, 8), ("bolt_shop", 118, 1, 90, 5), ("yard", 62, -52, 180, 9), ("yard_gate", 35.5f, -40, 180, 8), ("coopers", 74, -100, 125, 9),
                ("south_street", 1, -44, 180, 6), ("fire_shop", 0, -116, 180, 5), ("smith_square", -36, -120, 80, 9), ("park", -62, -58, 235, 9), ("rotunda", -96, -76, 190, 6), ("west_street", -44, 1, 270, 6), ("west_lane", -78.5f, 34, 180, 8), ("church", -112, 60, 0, 3), ("church_play", -96, 46, 330, 14), ("door", -128, 66, 270, 2), ("door_open", -124, 66, 270, 2), ("door_far", -92, 60, 278, 3), ("wall_lane", 136, -60, 0, 8), ("clock_far", -44, -1, 72, -4), ("clock_south", 1, -88, 2, 2), ("clock_east", 52, 0, 296, -4), ("clock_near", 0, -2, 28, -16), ("narrow", 41, 47, 200, 10), ("north_west", -52, 78, 190, 9) };

        static void OldMood(CityLight cl)
        {
            var sky = cl.sky = Material_("City Sky2", "Night/Sky"); var skyline = Material_("City Skyline2", "Night/Skyline");
            sky.SetColor("_Top", C("#081c30")); sky.SetColor("_Mid", C("#155060")); sky.SetColor("_Hor", C("#6fae94")); sky.SetColor("_MoonCol", C("#fff2c4")); sky.SetFloat("_MoonRadius", 9.5f);
            sky.SetVector("_Halo", new Vector4(0.24f, 0.46f, 0.36f)); sky.SetVector("_CloudA", new Vector4(0.015f, 0.075f, 0.095f)); sky.SetVector("_CloudB", new Vector4(0.20f, 0.36f, 0.30f)); skyline.SetVector("_Haze", new Vector4(0.075f, 0.19f, 0.185f));
            cl.moon.color = C("#96d2e4"); cl.moon.intensity = 1.05f; cl.ambientSky = C("#5c98a4"); cl.ambientSide = C("#567c80"); cl.ambientGround = C("#544a3c"); cl.fog = C("#2b5a5c"); cl.fogStart = 28; cl.fogEnd = 290;
        }

        static void OldTown()
        {
            oldShop = 0; OldPlan(); GroundMeshes(); for (int i = 0; i < blocks.Count; i++) OldBlock(blocks[i].p, new Rnd(500 + i * 13), blocks[i].depth);
            OldWalls(); OldYardWings(); OldSkyline(); OldClock(V2(13, 20)); OldHall(); Church(V2(-112, 111));
            ShopHouse(0, V2(131, 1), 270); ShopHouse(1, V2(0, -131), 0); ShopHouse(2, V2(0, 131), 180); Door(V2(-WallAt, 66), 90);
            foreach (var (x, z, yaw, w) in new[] { (-78.5f, 20f, 0f, 9f), (-80.5f, -22f, 0f, 9f), (35.4f, -56f, 0f, 9.4f), (20f, -87.4f, 90f, 11.4f), (-36f, 108.5f, 90f, 9f), (40f, 108.5f, 90f, 9f) }) OldArch(V2(x, z), yaw, w, 5, 1.2f);
            OldMarket(); OldChocolate(); OldChurchSquare(); OldPark(); OldArsenal(); OldSmiths(); OldCoopers(); OldYard(); OldNorthPlaza(); OldTram(); OldLamps(); OldMist();
        }

        static void OldPlan()
        {
            raises.Clear(); blocks.Clear(); openCorners.Clear(); holes.Clear();
            void P(float depth, params float[] c) { var p = new Vector2[c.Length / 2]; var w = new float[p.Length]; for (int i = 0; i < p.Length; i++) { p[i] = V2(c[i * 2], c[i * 2 + 1]); w[i] = 1.5f; } B(p, w, depth); }
            // north-east: lanes that bend round the market, chocolate square under the corner of the wall
            P(10, 6, 40, 38, 40, 42, 66, 6, 74); P(9, 6, 84, 46, 75, 54, 104, 6, 104); P(9, 38, 7, 74, 7, 80, 34, 50, 44, 38, 33); P(10, 48, 54, 82, 43, 100, 72, 56, 84); P(9, 110, 46, 132, 46, 132, 84, 114, 84); P(8, 60, 113, 100, 113, 100, 132, 60, 132); P(8, 24, 113, 51, 113, 51, 132, 24, 132);
            // north-west: church square
            P(10, -38, 40, -6, 40, -6, 72, -44, 64); P(9, -50, 73, -6, 81, -6, 104, -46, 104); P(10, -74, 7, -38, 7, -38, 28, -54, 48, -74, 48); P(9, -84, 57, -60, 57, -58, 104, -84, 104); P(9, -132, 7, -83, 7, -83, 30, -132, 30); P(8, -51, 113, -24, 113, -24, 132, -51, 132); P(8, -84, 113, -60, 113, -60, 132, -84, 132);
            // south-west: park; south-east: yard with galleries, coopers
            P(9, -76, -38, -38, -28, -38, -5, -76, -5); P(10, -132, -46, -85, -40, -85, -5, -132, -5); P(9, -42, -70, -6, -66, -6, -34, -30, -34); P(9, -46, -112, -6, -108, -6, -75, -43, -79);
            P(8, 38, -32, 74, -24, 74, -5, 38, -5); P(9, 6, -84, 31, -80, 30, -34, 6, -34); P(8, 6, -112, 60, -112, 60, -93, 6, -93); P(10, 93, -88, 132, -88, 132, -50, 93, -46);
            // squares
            Color sq = C("#625a4a"); Up(RectP(-30, -27, 30, -4), sq, 6); Up(RectP(-30, 6, 33, 34), sq, 6); Up(RectP(66, 88, 128, 108), C("#6a5240"), 6); Up(RectP(-140, 33, -86, 137), C("#56625c"), 1); Up(RectP(-137, -137, -54, -51), C("#4c5c50"), 6); Up(RectP(-44, -140, 44, -116), C("#5c4c42"), 6); Up(RectP(68, -137, 137, -95), C("#5c5040"), 6);
            Up(RectP(80, -36, 140, -6), C("#585c52"), 1); Up(RectP(114, -6, 140, 8), C("#585c52"), 1); Up(RectP(84, 8, 140, 34), C("#585c52"), 1); Up(RectP(-19, 109, 19, 140), C("#4e6064"), 6); Up(RectP(38.4f, -85.6f, 85.6f, -38.4f), C("#5e5546"), 6);
            foreach (var (x0, z0, x1, z1) in YardWings) StampPoly(RectP(x0, z0, x1, z1), 3);
            foreach (float s in new[] { -1f, 1f }) { map.Stamp(V2(0, s * 145.1f), V2(300, 9.8f), 0, 3); map.Stamp(V2(s * 145.1f, 0), V2(9.8f, 300), 0, 3); }
        }

        // Lanterns and small things along every house line; both sides of a lane, never opposite each other.
        static void OldLamps()
        {
            var r = new Rnd(620); int n = 0;
            foreach (var b in blocks) for (int e = 0; e < b.p.Length; e++)
            {
                Vector2 a = b.p[e], c = b.p[(e + 1) % b.p.Length], d = (c - a).normalized, o = new Vector2(d.y, -d.x); float L = (c - a).magnitude, y = Yaw(o);
                for (float t = 4 + n++ % 2 * 7; t < L - 2; t += 15) StreetLamp(a + d * t + o * 1.15f, y, 0);
                for (float t = 7; t < L - 5; t += r.F(5, 9))
                {
                    var p = a + d * t + o * 0.75f; switch (r.I(0, 9)) { case 0: case 1: Planter(p, y, r.F(1.4f, 2.4f), r.Pick("#ff8a4a", "#ffd05a", "#e86a7a", "#f4e6c0")); break; case 2: case 3: Barrel(p, r.F(0.9f, 1.1f), r); if (r.P(0.5f)) Barrel(p + d * 0.95f, 0.8f, r); break; case 4: Bench(p, y); break; case 5: Crates(p, r); break; case 6: for (int k = 0; k < 3; k++) Bollard(p + d * k * 1.5f + o * 0.5f); break; case 7: Bush(p, 0.8f, 5, r); break; }
                }
            }
        }
        static void OldMist()
        {   // thin glowing sheets just over the stones
            var r = new Rnd(640); for (int n = 0, i = 0; i < 900 && n < 90; i++) { var p = V2(r.F(-136, 136), r.F(-136, 136)); if (Is(p, 1)) continue; n++; g.World(Mat.Glow, V3(p.x, 0, p.y)); float a = r.F(0, 6.3f), s = r.F(7, 13); g.SoftQuad(V3(p.x, r.F(0.3f, 0.55f), p.y), V3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s * 1.7f, V3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * s, Hex("#7fc8bc", 1), 0.05f); }
        }

        static void OldSkyline()
        {   // steep roofs, domes and spires behind the wall
            var r = new Rnd(655); g.World(Mat.Skyline, Vector3.zero);
            foreach (var (R, h0, h1, col, haze) in new[] { (168f, 13f, 19f, "#123440", 0.2f), (205f, 19f, 27f, "#1a4a54", 0.45f), (270f, 28f, 40f, "#2a6468", 0.7f) }) for (float a = 0; a < 360;)
            {
                var ax = Dir(a); float w = r.F(9, 17), far = R / Mathf.Max(Mathf.Abs(ax.x), Mathf.Abs(ax.y)), da = w / far * Mathf.Rad2Deg, m = a + da / 2, off = Mathf.Abs(Mathf.DeltaAngle(m, 0)), h = r.F(h0, h1), cap = far * Mathf.Tan(5.6f * Mathf.Deg2Rad); int top = r.I(0, 14);
                if (off < 26) { h = Mathf.Lerp(Mathf.Min(h, cap * r.F(0.7f, 1)), h, Mathf.InverseLerp(12, 26, off)); if (off < 17 && top > 9) top = 0; }
                Vector2 d = Dir(m), c = d * (far + r.F(-5, 5)), s = new Vector2(d.y, -d.x); float seed = Mathf.Floor(r.F(1, 200)); Color cc = Mul(C(col), r.F(0.88f, 1.14f)); var nn = V3(-d.x, 0, -d.y);
                int P(float x, float y, float v) => g.V(V3(c.x + s.x * x, y, c.y + s.y * x), nn, cc, new Vector4(x + 30, v, seed, haze));
                void Q(float x0, float x1, float y0, float x2, float x3, float y1, bool win = false) { int i = P(x0, y0, win ? y0 : -1); P(x1, y0, win ? y0 : -1); P(x3, y1, win ? y1 : -1); P(x2, y1, win ? y1 : -1); g.T(i, i + 1, i + 2); g.T(i, i + 2, i + 3); }
                Q(-w * 0.52f, w * 0.52f, -2, -w * 0.52f, w * 0.52f, h, R < 170);
                if (top < 5) Q(-w * 0.52f, w * 0.52f, h, -w * 0.02f, w * 0.02f, h + w * r.F(0.45f, 0.7f)); else if (top < 8) Q(-w * 0.55f, w * 0.55f, h, -w * 0.32f, w * 0.32f, h + w * 0.35f); else if (top < 10) for (int k = 0; k < 4; k++) Q(-w * (0.5f - k * 0.12f), w * (0.5f - k * 0.12f), h + k * 1.6f, -w * (0.5f - k * 0.12f), w * (0.5f - k * 0.12f), h + k * 1.6f + 1.6f);
                else if (top < 12) { float e = h + h1 * 0.35f; Q(-2.2f, 2.2f, h, -2.2f, 2.2f, e, true); Q(-2.9f, 2.9f, e, -1.1f, 1.1f, e + 3); Q(-1.1f, 1.1f, e + 3, -0.1f, 0.1f, e + 13); } // spire
                else { float q = w * 0.42f, e = h + 3; Q(-q, q, h, -q, q, e, true); for (int k = 0; k < 6; k++) { float t0 = k * Mathf.PI / 12, t1 = (k + 1) * Mathf.PI / 12, u = q * 1.1f; Q(-Mathf.Cos(t0) * u, Mathf.Cos(t0) * u, e + Mathf.Sin(t0) * u * 1.15f, -Mathf.Cos(t1) * u, Mathf.Cos(t1) * u, e + Mathf.Sin(t1) * u * 1.15f); } e += q * 1.25f; Q(-1, 1, e, -1, 1, e + 2.4f); Q(-1.3f, 1.3f, e + 2.4f, -0.08f, 0.08f, e + 7); } // dome with a lantern
                a += da * 0.97f;
            }
        }
    }
}

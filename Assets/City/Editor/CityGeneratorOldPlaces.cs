using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Level 2: clock tower, town hall, church, fortress wall, squares and the door to the city of the future.
    public static partial class CityGenerator
    {
        static readonly Color OldStone = C("#7d7a6c"), OldTrim = C("#b5a88a"), Copper = S("#2f7a66");
        static readonly (float x0, float z0, float x1, float z1)[] YardWings = { (40, -84, 48, -65), (40, -59, 48, -40), (48, -84, 59, -76), (65, -84, 76, -76), (76, -84, 84, -65), (76, -59, 84, -40), (48, -48, 59, -40), (65, -48, 76, -40) };

        // --- the Clockmaker's tower: four big dials that can be read from the end of every main street
        static void OldClock(Vector2 c)
        {
            Color w = C("#8f7a58"), tr = OldTrim; const float a = 4.2f, cy = 19.5f; Block(c, V2(9.6f, 9.6f), 0, true); heights.Stamp(RectP(c.x - 4.6f, c.y - 4.6f, c.x + 4.6f, c.y + 4.6f), 38);
            var f4 = RectP(c.x - a, c.y - a, c.x + a, c.y + a); g.World(Mat.Facade, V3(c.x, 0, c.y)); for (int i = 0; i < 4; i++) WallQ(f4[i], f4[(i + 1) % 4], 0, 26, 0, 3, 0, 8, 12.37f, 4, 2.8f, 3.25f, 1, 0, w);
            At(c, 0, Mat.Solid, 0); foreach (float x in new[] { -a, a }) foreach (float z in new[] { -a, a }) g.Soft(V3(x, 13, z), V3(1.2f, 26, 1.2f), Mul(tr, 0.85f), 0.1f); foreach (var (y, s, h) in new[] { (0.7f, 10f, 1.4f), (6.5f, 9.6f, 0.4f), (13.6f, 9.6f, 0.4f), (25.4f, 9.8f, 0.5f), (26.1f, 10.8f, 0.6f) }) g.Soft(V3(0, y, 0), V3(s, h, s), tr, 0.1f);
            for (int f = 0; f < 4; f++)
            {
                g.Push(Vector3.zero, new Vector3(0, f * 90, 0)); g.Slab(new[] { V2(-1.3f, 0.2f), V2(1.3f, 0.2f), V2(1.3f, 3.2f), V2(0.8f, 4.1f), V2(0, 4.5f), V2(-0.8f, 4.1f), V2(-1.3f, 3.2f) }, a + 0.5f, 0.3f, C("#4a2f26")); foreach (float x in new[] { -1.5f, 1.5f }) g.Soft(V3(x, 1.9f, a + 0.55f), V3(0.4f, 3.6f, 0.5f), tr, 0.05f); foreach (float x in new[] { -1.6f, 0, 1.6f }) { g.Box(V3(x, 9.9f, a + 0.03f), V3(0.8f, 3.2f, 0.1f), Mul(E("#ffb04a"), 0.7f), 0); g.Box(V3(x, 9.9f, a + 0.09f), V3(0.07f, 3.2f, 0.05f), Iron, 0); g.Box(V3(x, 8.2f, a + 0.15f), V3(1.1f, 0.18f, 0.4f), tr, 0); }
                g.Cyl(V3(0, cy, a - 0.1f), V3(0, cy, a + 0.35f), 4.0f, 3.9f, 36, tr, tr); g.Cyl(V3(0, cy, a + 0.3f), V3(0, cy, a + 0.42f), 3.5f, 36, E("#ffd682")); g.Cyl(V3(0, cy, a + 0.4f), V3(0, cy, a + 0.45f), 2.2f, 28, E("#ffe9b4")); for (int k = 0; k < 16; k++) { float t = k * Mathf.PI / 8; g.Push(V3(Mathf.Sin(t) * 4.2f, cy + Mathf.Cos(t) * 4.2f, a + 0.15f), new Vector3(0, 0, -k * 22.5f)); g.Box(Vector3.zero, V3(0.7f, 0.7f, 0.35f), S("#b8843a"), 0); g.Pop(); }
                for (int k = 0; k < 12; k++) { float t = k * Mathf.PI / 6; g.Push(V3(Mathf.Sin(t) * 2.9f, cy + Mathf.Cos(t) * 2.9f, a + 0.46f), new Vector3(0, 0, -k * 30)); g.Box(Vector3.zero, V3(k % 3 == 0 ? 0.3f : 0.16f, k % 3 == 0 ? 0.95f : 0.65f, 0.06f), C("#1b1a24"), 0); g.Pop(); }
                g.Push(V3(0, cy, a + 0.52f), new Vector3(0, 0, 52)); g.Box(V3(0, 0.8f, 0), V3(0.34f, 2.1f, 0.06f), C("#1b1a24"), 0); g.Pop(); g.Use(Mat.Glow).Halo(V3(0, cy, a + 1.2f), 7.5f, Hex("#ffc65a", 1), 0.36f); g.SoftQuad(V3(0, cy, a + 0.8f), V3(6, 0, 0), V3(0, 6, 0), Hex("#ffb84a", 1), 0.16f); g.Use(Mat.Solid); g.Pop(); Light(c + Dir(f * 90) * 8, "#ffc860", 15, 1.0f);
            }
            for (int k = 0; k < 8; k++) { float t = k * 45 + 22.5f; var d = Dir(t) * 3.1f; g.Soft(V3(d.x, 29.4f, d.y), V3(0.9f, 6, 0.9f), tr, 0.08f); g.Push(Vector3.zero, new Vector3(0, k * 45, 0)); g.Box(V3(0, 29.2f, 2.4f), V3(1.5f, 4.4f, 0.1f), Mul(E("#ffb450"), 0.8f), 0); g.Bar(V3(0, 27, 2.5f), V3(0, 31.4f, 2.5f), 0.1f, Iron); g.Pop(); }
            foreach (float x in new[] { -4.3f, 4.3f }) foreach (float z in new[] { -4.3f, 4.3f }) { g.Lathe(new[] { V2(0.8f, 26.3f), V2(0.8f, 28.2f), V2(1.05f, 28.3f), V2(0.5f, 29.8f), V2(0.05f, 32.2f), V2(0, 32.4f) }, 8, Copper, V3(x, 0, z)); g.Ball(V3(x, 32.4f, z), Vector3.one * 0.22f, Gold, Gold, 6, 4); }
            g.Lathe(new[] { V2(3.6f, 32.2f), V2(4.3f, 32.6f), V2(4.3f, 33.1f), V2(4.0f, 33.6f), V2(3.7f, 35.2f), V2(2.9f, 36.8f), V2(1.7f, 37.9f), V2(1.3f, 38.4f), V2(1.3f, 40.6f), V2(1.7f, 40.8f), V2(1.4f, 41.8f), V2(0.6f, 42.8f), V2(0.2f, 44.5f), V2(0.08f, 50), V2(0, 50.1f) }, 16, Copper); g.Ball(V3(0, 45.6f, 0), Vector3.one * 0.55f, Gold, Gold, 10, 7); g.Push(V3(0, 49.2f, 0)); Star(Vector3.zero, 1.3f, Gold); g.Pop(); g.Use(Mat.Glow).Halo(V3(0, 30, 0), 9, Hex("#ffb450", 1), 0.3f);
            foreach (bool side in new[] { false, true })
            {   // minute hands creep all night: one pair on north and south, one on east and west
                var hands = Alone(() => { foreach (float s in new[] { -1f, 1f }) { Vector3 o = side ? V3(s * (a + 0.6f), 0, 0) : V3(0, 0, s * (a + 0.6f)); g.Use(Mat.Solid).Box(o + V3(0, 1.2f, 0), side ? V3(0.06f, 3.2f, 0.22f) : V3(0.22f, 3.2f, 0.06f), C("#1b1a24"), 0); g.Cyl(o * 0.99f, o * 1.02f, 0.36f, 12, Gold); } }); movers.Add(new Mover { name = "Clock hands " + (side ? "x" : "z"), at = V3(c.x, cy, c.y), axis = side ? Vector3.right : Vector3.forward, speed = -6, turn = hands });
            }
        }

        // --- town hall, leans on the tower
        static void OldHall()
        {
            Vector2[] p = RectP(17.2f, 13.5f, 31.5f, 26.5f); Vector2 c = Mean(p); Color w = C("#a08656"), tr = OldTrim, rf = C("#7c4234"); const float g0 = 5.2f, H = 11.2f; StampPoly(p, 3); heights.Stamp(p, H + 3); g.World(Mat.Facade, V3(c.x, 0, c.y));
            for (int e = 0; e < 4; e++) { Vector2 a = p[e], b = p[(e + 1) % 4]; int n = Mathf.RoundToInt((b - a).magnitude / 2.9f); float cw = (b - a).magnitude / n; if (e == 3) { WallQ(a, b, 0, H, 0, n, 0, 3, 5.37f, 4, cw, 3.7f, 0.5f, 0, w); continue; } WallQ(a, b, 0, g0, 0, n, 0, 1, 5.37f, 5, cw, g0, 1, 0, Mul(w, 0.85f)); WallQ(a, b, g0, H, 0, n, 1, 3, 8.37f, 0, cw, 3, 0.8f, 0, w); }
            var ins = Inset(p, 4.2f); g.Use(Mat.Solid); for (int e = 0; e < 4; e++)
            {
                Vector2 a = p[e], b = p[(e + 1) % 4], o = (b - a).normalized; o = new Vector2(o.y, -o.x) * 0.15f; foreach (var (y, t, h) in new[] { (g0, 0.45f, 0.35f), (H - 0.4f, 0.4f, 0.25f), (H, 0.9f, 0.3f) }) g.Bar(V3(a.x + o.x, y, a.y + o.y), V3(b.x + o.x, y, b.y + o.y), t, tr, h); Vector2 ia = ins[e], ib = ins[(e + 1) % 4]; g.Panel(V3(a.x, H + 0.1f, a.y), V3(b.x, H + 0.1f, b.y), V3(ib.x, H + 5, ib.y), V3(ia.x, H + 5, ia.y), V3(c.x, H, c.y), Mul(rf, 0.8f), Mul(rf, 1.25f));
                if (e != 1 && e != 2) continue; g.Lathe(new[] { V2(0.2f, 4.4f), V2(1.5f, 5.4f), V2(1.5f, H + 1), V2(1.8f, H + 1.2f), V2(1.8f, H + 1.6f) }, 10, w, V3(a.x, 0, a.y)); g.Lathe(new[] { V2(1.9f, H + 1.6f), V2(1.3f, H + 3), V2(0.4f, H + 4.6f), V2(0.05f, H + 7), V2(0, H + 7.1f) }, 10, Copper, V3(a.x, 0, a.y)); for (int k = 0; k < 6; k++) { var d = Dir(k * 60) * 1.5f; g.Push(V3(a.x + d.x, 8.4f, a.y + d.y), new Vector3(0, k * 60, 0)); g.Box(Vector3.zero, V3(0.6f, 1.6f, 0.08f), Mul(E("#ffb04a"), 0.8f), 0); g.Pop(); }
            }
            Cap(ins, H + 5, Mul(rf, 0.7f)); foreach (float s in new[] { -1f, 1f }) for (int k = 0; k < 4; k++) { At(V2(19.3f + k * 3.1f, c.y + s * 6.5f), s > 0 ? 0 : 180, Mat.Solid, 0); g.Box(V3(0, H + 1.2f, -1.1f), V3(1.3f, 1.7f, 1.8f), tr, 7); g.Box(V3(0, H + 1.25f, -0.18f), V3(0.85f, 1.1f, 0.05f), Mul(E("#ffb04a"), 0.75f), 15); g.Panel(V3(-0.9f, H + 2.05f, -0.1f), V3(0.9f, H + 2.05f, -0.1f), V3(0, H + 2.9f, -0.1f), V3(0, H + 2.9f, -0.1f), V3(0, H + 2.1f, -1), tr, tr); foreach (float q in new[] { -1f, 1f }) g.Panel(V3(q * 0.9f, H + 2.05f, 0), V3(q * 0.9f, H + 2.05f, -2.8f), V3(0, H + 2.9f, -2.8f), V3(0, H + 2.9f, 0), V3(0, H + 1.5f, -1), rf, Mul(rf, 1.2f)); }
            At(V2(24.3f, 13.5f), 180, Mat.Prop, 0); g.Soft(V3(0, 5.3f, 0.35f), V3(6.4f, 0.9f, 0.3f), C("#33211c"), 0.06f); Text("РАТУША", V3(0, 5.3f, 0.53f), Vector3.left, 0.6f, "#ffcf86", 1.1f); foreach (float x in new[] { 18.5f, 21.4f, 24.3f, 27.2f, 30 }) { Light(V2(x, 11.8f), "#ffb04c", 7, 1.2f); Light(V2(x, 28.2f), "#ffb04c", 7, 1.2f); } Light(V2(33, 20), "#ffb04c", 9, 1.2f);
        }

        // --- church with two towers and a dome, front to the south
        static void Church(Vector2 c)
        {
            Color w = C("#93917a"), tr = C("#c2b698"); var nave = RectP(c.x - 8, c.y - 13, c.x + 8, c.y + 17); Hall(nave, 13, 5, 5.3f, 11, 0.9f, 0, w, tr); StampPoly(nave, 3); At(c, 180, Mat.Solid, 0);
            foreach (float s in new[] { -1f, 1f }) { g.Panel(V3(s * 8.4f, 13, 13), V3(s * 8.4f, 13, -17), V3(0, 19, -17), V3(0, 19, 13), V3(0, 11, 0), C("#6c3a34"), C("#8a5038")); Tower(s * 9.5f); for (int k = 0; k < 4; k++) { float z = 5 - k * 5.6f; g.Soft(V3(s * 8.5f, 4.5f, z + 2.8f), V3(1.4f, 9, 1), Mul(w, 0.85f), 0.1f); g.Push(V3(s * 8.05f, 0, z), new Vector3(0, 90, 0)); g.Slab(new[] { V2(-0.9f, 3.5f), V2(0.9f, 3.5f), V2(0.9f, 8.4f), V2(0, 9.8f), V2(-0.9f, 8.4f) }, 0, 0.12f, Mul(E(k % 2 == 0 ? "#ffb04a" : "#5fd0c0"), 0.75f)); g.Bar(V3(0, 3.5f, 0), V3(0, 9.7f, 0), 0.22f, Iron); foreach (float y in new[] { 5, 6.6f, 8.2f }) g.Bar(V3(-0.9f, y, 0), V3(0.9f, y, 0), 0.2f, Iron); g.Pop(); } }
            void Tower(float x)
            {
                float z = 11; g.Box(V3(x, 12, z), V3(6.4f, 24, 6.4f), w); foreach (float q in new[] { -3.1f, 3.1f }) foreach (float u in new[] { -3.1f, 3.1f }) g.Soft(V3(x + q, 12, z + u), V3(0.9f, 24, 0.9f), tr, 0.08f); foreach (float y in new[] { 1, 13.4f, 23.8f }) g.Soft(V3(x, y, z), V3(7.4f, 0.6f, 7.4f), tr, 0.1f);
                for (int f = 0; f < 4; f++) { g.Push(V3(x, 0, z), new Vector3(0, f * 90, 0)); g.Slab(new[] { V2(-0.9f, 16), V2(0.9f, 16), V2(0.9f, 20.4f), V2(0, 21.6f), V2(-0.9f, 20.4f) }, 3.25f, 0.12f, Mul(E("#ffb04a"), 0.7f)); g.Slab(new[] { V2(-0.6f, 7), V2(0.6f, 7), V2(0.6f, 10), V2(0, 10.8f), V2(-0.6f, 10) }, 3.25f, 0.12f, S("#17323c")); g.Pop(); }
                g.Lathe(new[] { V2(4.6f, 24), V2(4.3f, 25), V2(3.7f, 27.4f), V2(2.5f, 29), V2(1.2f, 29.8f), V2(1.0f, 30.2f), V2(1.0f, 32), V2(1.4f, 32.3f), V2(1.1f, 33.3f), V2(0.3f, 34.4f), V2(0.07f, 37), V2(0, 37.1f) }, 12, Copper, V3(x, 0, z)); g.Ball(V3(x, 37.2f, z), Vector3.one * 0.4f, Gold, Gold, 8, 5);
            }
            g.Lathe(new[] { V2(6.2f, 14), V2(6.2f, 21), V2(6.8f, 21.4f), V2(6.8f, 22) }, 16, w, V3(0, 0, -7)); for (int k = 0; k < 8; k++) { g.Push(V3(0, 0, -7), new Vector3(0, k * 45, 0)); g.Slab(new[] { V2(-0.7f, 16.5f), V2(0.7f, 16.5f), V2(0.7f, 19.4f), V2(0, 20.3f), V2(-0.7f, 19.4f) }, 6.15f, 0.14f, Mul(E("#ffc060"), 0.8f)); g.Pop(); }
            g.Lathe(new[] { V2(7, 22), V2(6.7f, 24.6f), V2(5.6f, 27.4f), V2(3.8f, 29.6f), V2(1.7f, 30.8f), V2(1.4f, 31.2f), V2(1.4f, 33.6f), V2(1.9f, 33.9f), V2(1.3f, 35.2f), V2(0.3f, 36.4f), V2(0.08f, 39.5f), V2(0, 39.6f) }, 20, Copper, V3(0, 0, -7)); g.Ball(V3(0, 39.6f, -7), Vector3.one * 0.5f, Gold, Gold, 8, 5);
            g.Slab(new[] { V2(-7, 13), V2(7, 13), V2(3, 17.5f), V2(-3, 17.5f) }, 13, 0.8f, w); g.Slab(new[] { V2(-3.3f, 17.4f), V2(3.3f, 17.4f), V2(0, 20.4f) }, 13, 0.8f, tr); g.Cyl(V3(0, 15.2f, 13.3f), V3(0, 15.2f, 13.6f), 1.5f, 18, tr); g.Cyl(V3(0, 15.2f, 13.6f), V3(0, 15.2f, 13.66f), 1.15f, 18, E("#5fd0c0")); for (int k = 0; k < 3; k++) g.Box(V3(0, 0.15f + k * 0.16f, 14.2f - k * 0.4f), V3(12 - k, 0.17f, 2.6f - k * 0.8f), Mul(tr, 0.8f));
            foreach (float s in new[] { -1f, 1f }) Block(c + V2(s * 9.5f, -11), V2(7, 7), 0, true); Block(c + V2(0, -14), V2(12, 2.8f), 0); heights.Stamp(RectP(c.x - 13, c.y - 14.5f, c.x + 13, c.y - 7.5f), 26); foreach (float x in new[] { -6, 0, 6f }) Light(c + V2(x, -17), "#ffbe62", 10, 1.3f); foreach (float s in new[] { -1f, 1f }) for (float z = -4; z < 16; z += 6) Light(c + V2(s * 11, z), z % 4 == 0 ? "#ffb04a" : "#5fd0c0", 7, 0.8f);
        }

        // --- fortress wall round the whole town, round towers, two old gates
        static void OldWalls()
        {
            var r = new Rnd(670); for (int side = 0; side < 4; side++)
            {
                float yaw = side * 90; Vector2 f = Dir(yaw), s = new Vector2(f.y, -f.x); Vector2 W(float t, float z) => -f * (WallAt - z) + s * t; // inner face looks along f
                var cuts = side == 1 ? new[] { (-150f, -70f), (-62f, 150f) } : new[] { (-150f, 150f) };
                foreach (var (t0, t1) in cuts)
                {
                    int n = Mathf.RoundToInt((t1 - t0) / 12); float st = (t1 - t0) / n; for (int k = 0; k < n; k++)
                    {
                        float a = t0 + k * st, b = a + st; Vector2 p = W(b, 0), q = W(a, 0), m = (p + q) / 2; g.World(Mat.Facade, V3(m.x, 0, m.y)); WallQ(p, q, 0, 8.2f, 0, 3, 0, 0.99f, 31.37f + side, 4, 4, 8.2f, 0, 0, OldStone);
                        At(m, yaw, Mat.Solid, 0); g.Box(V3(0, 8.3f, -1.6f), V3(st, 0.5f, 3.9f), Mul(OldStone, 1.2f), 0); for (float x = -st / 2 + 1.2f; x < st / 2; x += 2.4f) g.Box(V3(x, 9.2f, 0), V3(1.3f, 1.4f, 0.7f), Mul(OldStone, r.F(0.95f, 1.2f))); for (float x = -st / 2 + 0.6f; x < st / 2; x += 1.2f) g.Box(V3(x, 7.7f, 0.14f), V3(0.36f, 0.7f, 0.4f), Mul(OldStone, 0.9f), 5);
                        if (Mathf.Abs(a - t0) > 1 || side != 1) { g.Push(V3(-st / 2, 0, 0)); g.Panel(V3(-0.8f, 0, 1.0f), V3(0.8f, 0, 1.0f), V3(0.8f, 6.2f, 0.1f), V3(-0.8f, 6.2f, 0.1f), V3(0, 2, -2), Mul(OldStone, 0.75f), Mul(OldStone, 1.1f)); foreach (float q2 in new[] { -0.8f, 0.8f }) g.Panel(V3(q2, 0, 0), V3(q2, 0, 1), V3(q2, 6.2f, 0.1f), V3(q2, 6.2f, 0), V3(0, 2, 0.2f), Mul(OldStone, 0.7f), OldStone); g.Pop(); Block(W(a, 0.5f), V2(1.6f, 1), yaw, true); }
                        g.Use(Mat.Prop); g.Bar(V3(0, 3.1f, 0), V3(0, 3.4f, 0.6f), 0.08f, Iron); g.Lathe(new[] { V2(0.1f, 3.2f), V2(0.26f, 3.6f), V2(0.2f, 3.62f) }, 6, Iron, V3(0, 0, 0.65f)); g.Slab(new[] { V2(-0.2f, 3.6f), V2(0.2f, 3.6f), V2(0.26f, 3.85f), V2(0, 4.5f), V2(-0.26f, 3.85f) }, 0.65f, 0.16f, E("#ff9a2e")); g.Use(Mat.Glow).Halo(V3(0, 3.9f, 0.75f), 2.6f, Hex("#ff9a3a", 1), 0.55f); Light(W((a + b) / 2, 1.4f), "#ff9636", 9.5f, 1.5f);
                    }
                }
                foreach (float t in new[] { -141f, -47, 47 }) if (side % 2 == 0 && t == 47) GateTower(W(t, 0), yaw); else RoundTower(W(t, -2));
            }
            void RoundTower(Vector2 c)
            {
                map.StampDisc(c, 5.4f, 3); heights.Stamp(Oval(c, 5.2f, 5.2f, 12), 18); At(c, 0, Mat.Solid, 0); Color st = Mul(OldStone, 1.05f), rf = C(r.Pick("#6c3a34", "#2f6058", "#7c4234")); g.Lathe(new[] { V2(5.6f, 0), V2(5.1f, 2), V2(5.0f, 10.5f), V2(5.7f, 11.4f), V2(5.7f, 14) }, 18, st); g.Lathe(new[] { V2(6.5f, 13.8f), V2(4.6f, 17), V2(2.2f, 21.6f), V2(0.1f, 26.5f), V2(0, 26.6f) }, 18, rf); g.Cyl(V3(0, 26.3f, 0), V3(0, 29, 0), 0.07f, 4, Iron); g.Slab(new[] { V2(0, 28.8f), V2(0, 27.6f), V2(1.9f, 28.1f) }, 0, 0.05f, S("#c0503a"));
                for (int k = 0; k < 9; k++) { g.Push(Vector3.zero, new Vector3(0, k * 40, 0)); g.Box(V3(0, 12.7f, 5.66f), V3(0.8f, 1.1f, 0.14f), Mul(E("#ffb04a"), 0.8f), 0); if (k % 2 == 0) g.Box(V3(0, 6.2f, 5.0f), V3(0.35f, 1.7f, 0.16f), Mul(E("#ffb04a"), 0.7f), 0); g.Pop(); }
                g.Use(Mat.Glow).Halo(V3(0, 12.7f, 0), 11, Hex("#ffb04a", 1), 0.14f);
            }
            void GateTower(Vector2 p, float yaw)
            {   // closed gate with an iron grid
                var c = Off(p, yaw, 0, -2); Block(c, V2(13, 7.4f), yaw, true); heights.Stamp(RectP(c.x - 6.5f, c.y - 3.7f, c.x + 6.5f, c.y + 3.7f), 18); At(c, yaw, Mat.Solid, 0); Color st = Mul(OldStone, 1.15f); g.Box(V3(0, 8.5f, 0), V3(12, 17, 7), st); foreach (float y in new[] { 0.6f, 9.2f, 16.6f }) g.Soft(V3(0, y, 0), V3(13, 0.7f, 7.8f), OldTrim, 0.1f); foreach (float x in new[] { -5.8f, 5.8f }) { g.Lathe(new[] { V2(1.5f, 0), V2(1.3f, 1), V2(1.3f, 18.5f), V2(1.7f, 19), V2(1.7f, 20) }, 10, st, V3(x, 0, 3.4f)); g.Lathe(new[] { V2(1.9f, 20), V2(1, 22.6f), V2(0.05f, 26), V2(0, 26.1f) }, 10, Copper, V3(x, 0, 3.4f)); }
                g.Slab(new[] { V2(-2.7f, 0), V2(2.7f, 0), V2(2.7f, 4.6f), V2(1.6f, 6.6f), V2(0, 7.6f), V2(-1.6f, 6.6f), V2(-2.7f, 4.6f) }, 3.5f, 0.12f, C("#141a1e")); for (int k = -4; k <= 4; k++) g.Bar(V3(k * 0.6f, 0, 3.65f), V3(k * 0.6f, 7.4f - Mathf.Abs(k) * 0.72f, 3.65f), 0.12f, Iron); for (float y = 0.6f; y < 5; y += 0.8f) g.Bar(V3(-2.6f, y, 3.68f), V3(2.6f, y, 3.68f), 0.1f, Iron); foreach (float x in new[] { -3, 0, 3f }) g.Box(V3(x, 12.6f, 3.52f), V3(1, 2.4f, 0.1f), Mul(E("#ffb04a"), 0.8f), 0);
                Pyramid(V3(0, 17, 0), 4.6f, 0.8f, 7.5f, C("#6c3a34")); foreach (float x in new[] { -3.6f, 3.6f }) { g.Use(Mat.Glow).Halo(V3(x, 4, 4.6f), 2.6f, Hex("#ffa040", 1), 0.5f); Light(Off(p, yaw, x, 3), "#ffa040", 10, 1.4f); }
            }
        }

        // --- squares
        static void Barrel(Vector2 p, float s, Rnd r)
        {
            if (!Free(p, V2(0.5f, 0.5f) * s, 0, 0.1f)) return; At(p, r.F(0, 90), Mat.Small, -1, s); BarrelAt(Vector3.zero, r); Block(p, V2(0.6f, 0.6f), 0);
        }
        static void BarrelAt(Vector3 at, Rnd r)
        {
            var c = Mul(C(r.Pick("#8a5a34", "#9a683c", "#7a4a2c")), r.F(0.9f, 1.1f)); g.Lathe(new[] { V2(0.3f, 0), V2(0.41f, 0.32f), V2(0.41f, 0.68f), V2(0.3f, 1), V2(0.26f, 0.96f), V2(0, 0.96f) }, 9, c, at); foreach (float y in new[] { 0.14f, 0.36f, 0.64f, 0.84f }) { float q = 0.345f + 0.075f * Mathf.Sin(y * Mathf.PI); g.Lathe(new[] { V2(q, y), V2(q, y + 0.05f) }, 9, Iron, at); }
        }
        static void BarrelPile(Vector2 c, float yaw, int n, Rnd r)
        {   // lying barrels, n in the bottom row
            At(c, yaw, Mat.Prop); for (int j = 0; j < n; j++) for (int i = 0; i < n - j; i++) { g.Push(V3((i - (n - j - 1) / 2f) * 0.86f, 0.42f + j * 0.73f, -0.5f), new Vector3(90, 0, 0)); BarrelAt(Vector3.zero, r); g.Pop(); } foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (n * 0.43f + 0.1f), 0.15f, 0), V3(0.2f, 0.3f, 1.1f), WoodD, 0); g.Use(Mat.Far).Box(V3(0, n * 0.33f, 0), V3(n * 0.7f, n * 0.66f, 1), Wood); Block(c, V2(n * 0.86f, 1.2f), yaw);
        }
        static void Cafe(Vector2 c, float yaw, int nx, int nz, string cloth)
        {   // tables with candles, 2.9 m apart so that a crowd can pass
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
            {
                var p = Off(c, yaw, (i - (nx - 1) / 2f) * 3.1f, (j - (nz - 1) / 2f) * 3.0f); if (!Free(p, V2(1.7f, 0.8f), yaw, 0.1f)) continue; At(p, yaw + (i * 37 + j * 53) % 40 - 20, Mat.Small); g.Cyl(Vector3.zero, V3(0, 0.72f, 0), 0.05f, 5, Iron); g.Cyl(V3(0, 0.7f, 0), V3(0, 0.76f, 0), 0.48f, 12, C(cloth), true, true); g.Lathe(new[] { V2(0.5f, 0.5f), V2(0.485f, 0.765f) }, 12, Mul(C(cloth), 0.85f)); g.Cyl(V3(0, 0.76f, 0), V3(0, 0.9f, 0), 0.05f, 5, C("#e8dcc0")); g.Ball(V3(0, 0.98f, 0), V3(0.04f, 0.09f, 0.04f), E("#ffc65a"), E("#ff9a3a"), 5, 3); foreach (float x in new[] { -0.22f, 0.24f }) g.Cyl(V3(x, 0.76f, 0.16f), V3(x, 0.86f, 0.16f), 0.05f, 0.07f, 6, Cream, Cream);
                foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 0.78f, 0.45f, 0), V3(0.42f, 0.06f, 0.42f), Wood, 0); g.Box(V3(s * 0.98f, 0.75f, 0), V3(0.05f, 0.5f, 0.4f), WoodD, 0); foreach (float z in new[] { -0.17f, 0.17f }) foreach (float x in new[] { 0.6f, 0.97f }) g.Bar(V3(s * x, 0, z), V3(s * x, 0.45f, z), 0.045f, Iron); }
                g.Use(Mat.Glow).Halo(V3(0, 0.98f, 0), 0.9f, Hex("#ffb04a", 1), 0.5f); Light(p, "#ffb04a", 4.5f, 0.9f); Block(p, V2(1.7f, 0.7f), yaw);
            }
        }
        static void OldFountain(Vector2 c, string water, string glow)
        {   // three bowls; chocolate or water
            map.StampDisc(c, 3.5f, 1); At(c, 0, Mat.Solid); Color st = C("#8a8270"), wt = Mul(E(water), 0.8f); g.Lathe(new[] { V2(3.5f, 0), V2(3.5f, 0.2f), V2(3.2f, 0.25f), V2(3.2f, 0.75f), V2(3.4f, 0.85f), V2(3.4f, 0.95f), V2(2.95f, 0.95f), V2(2.95f, 0.6f) }, 20, st); g.Disc(V3(0, 0.72f, 0), Vector3.up, 2.96f, 20, wt); g.Lathe(new[] { V2(0.7f, 0.6f), V2(0.4f, 1.2f), V2(0.35f, 2), V2(1.7f, 2.4f), V2(1.75f, 2.55f), V2(0.3f, 2.5f), V2(0.25f, 3.4f), V2(0.95f, 3.7f), V2(1, 3.8f), V2(0.2f, 3.75f), V2(0.18f, 4.3f), V2(0.35f, 4.6f), V2(0.1f, 5), V2(0, 5.1f) }, 12, st);
            g.Disc(V3(0, 2.57f, 0), Vector3.up, 1.6f, 14, wt); foreach (var (n, q, y0, y1) in new[] { (12, 1.72f, 2.5f, 0.72f), (8, 0.98f, 3.76f, 2.55f) }) for (int k = 0; k < n; k++) { var d = Dir(k * 360f / n); g.Tube(new[] { V3(d.x * q, y0, d.y * q), V3(d.x * (q + 0.2f), (y0 + y1) / 2 + 0.25f, d.y * (q + 0.2f)), V3(d.x * (q + 0.28f), y1, d.y * (q + 0.28f)) }, 0.07f, 4, wt, 0.12f); } g.Use(Mat.Glow).Halo(V3(0, 2, 0), 5.5f, Hex(glow, 1), 0.35f); Light(c, glow, 11, 1.2f); for (int k = 0; k < 4; k++) Light(c + Dir(k * 90) * 4, glow, 8, 0.7f);
        }

        static void OldMarket()
        {
            var r = new Rnd(601); Keep(V2(0, -22), V2(9, 8)); Keep(V2(0, 0), V2(12, 80));
            {   // sphere of rings on a stone foot, turns slowly
                var c = V2(-17, 19); map.StampDisc(c, 2.6f, 1); At(c, 0, Mat.Solid); g.Lathe(new[] { V2(2.6f, 0), V2(2.6f, 0.25f), V2(2.1f, 0.3f), V2(2.1f, 0.55f), V2(1.2f, 0.7f), V2(0.9f, 1.8f), V2(1.2f, 2), V2(1.2f, 2.2f), V2(0.2f, 2.3f) }, 14, OldTrim); g.Bar(V3(0, 2.2f, 0), V3(0, 3, 0), 0.2f, Gold); Light(c, "#ffc860", 9, 1.1f);
                var rings = Alone(() => { foreach (var (rot, q) in new[] { (new Vector3(90, 0, 0), 2f), (new Vector3(66, 0, 0), 1.85f), (new Vector3(0, 0, 0), 1.95f), (new Vector3(0, 90, 0), 1.9f) }) { g.Use(Mat.Solid).Push(Vector3.zero, rot); g.Lathe(new[] { V2(q, -0.09f), V2(q + 0.07f, 0), V2(q, 0.09f), V2(q - 0.07f, 0), V2(q, -0.09f) }, 26, S("#d09a3a")); g.Pop(); } g.Bar(V3(0, -2.2f, 0), V3(0, 2.4f, 0), 0.08f, Gold); g.Ball(Vector3.zero, Vector3.one * 0.55f, E("#ffe2a0"), E("#ffb04a"), 10, 7); g.Use(Mat.Glow).Halo(Vector3.zero, 4, Hex("#ffc65a", 1), 0.5f); }); movers.Add(new Mover { name = "Armillary", at = V3(c.x, 5.2f, c.y), axis = Vector3.up, speed = 14, turn = rings });
            }
            foreach (var (x, z, yaw, c) in new[] { (-25f, -9f, 90f, "#8c3a2c"), (-25, -16, 90, "#b07a2c"), (-25, -23, 90, "#2f6a5c"), (25, -9, 270, "#5a3a2c"), (25, -16, 270, "#8c3a2c"), (25, -23, 270, "#b07a2c"), (-14, -9, 180, "#2f6a5c"), (14, -9, 180, "#8c3a2c") }) Stall(V2(x, z), yaw, c, r);
            Cafe(V2(-26, 30), 0, 3, 2, "#b8483a"); Cafe(V2(20, 9.2f), 0, 4, 1, "#e0d0a8"); Cafe(V2(14, 31), 0, 5, 1, "#3a7a68"); Kiosk(V2(-24, 11), 90, "#6c3a2a", "#ffc65a", "КАВА"); Kiosk(V2(16, -24), 340, "#2f5c50", "#ffc65a", "ГАЗЕТИ");
            foreach (var (x, z, y) in new[] { (-28f, 2f, 0f), (28, 0, 0), (-18, -25, 90) }) Bench(V2(x, z), y); Lamps(1, "#ffa63c", V2(-9, -6), V2(9, -6), V2(-9, 9), V2(-9, 27), V2(-28, -5), V2(28, -5), V2(-28, 7), V2(-9, -26), V2(9, -26));
            string[] bulbs = { "#ffc65a", "#ffa63c", "#ffe2a0" }; foreach (var (a, b) in new[] { (V2(-9, -6), V2(-28, -5)), (V2(9, -6), V2(28, -5)), (V2(-9, -26), V2(-28, -5)), (V2(9, -26), V2(28, -5)), (V2(-9, 9), V2(-28, 7)), (V2(-9, 27), V2(-9, 9)) }) Garland(V3(a.x, 5.7f, a.y), V3(b.x, 5.7f, b.y), 0.9f, bulbs, 1.3f);
        }
        static void OldChocolate()
        {
            var r = new Rnd(602); OldFountain(V2(96, 98), "#8a4a22", "#ff9a44"); foreach (var (x, z, y, c) in new[] { (80f, 104f, 180f, "#5a3426"), (87, 104.5f, 180, "#b07a2c"), (106, 104.5f, 180, "#8c3a2c"), (113, 104, 180, "#5a3426") }) Stall(V2(x, z), y, c, r); Cafe(V2(80, 93), 0, 4, 1, "#e0c89a"); Cafe(V2(114, 92), 0, 3, 1, "#a04a34"); Kiosk(V2(124, 100), 270, "#5a3022", "#ffb45a", "ШОКОЛАД");
            Lamps(2, "#ffb04e", V2(70, 90), V2(70, 106), V2(88, 90), V2(104, 90), V2(126, 90), V2(126, 106)); foreach (var (x, z) in new[] { (74f, 98f), (104, 101), (120, 96) }) Tree(V2(x, z), 1, 0.95f, r); Garland(V3(70, 4.4f, 90), V3(88, 4.4f, 90), 0.5f, new[] { "#ffc65a", "#ff8a4a" }, 1.3f); Garland(V3(104, 4.4f, 90), V3(126, 4.4f, 90), 0.6f, new[] { "#ffc65a", "#ff8a4a" }, 1.3f);
        }
        static void OldChurchSquare()
        {
            var r = new Rnd(603); OldFountain(V2(-104, 66), "#2f8a80", "#7fe0c8"); foreach (var (x, z) in new[] { (-92f, 42f), (-92, 56), (-92, 78), (-122, 40), (-108, 40), (-92, 94), (-134, 92), (-134, 104), (-92, 108), (-134, 128), (-92, 126) }) Tree(V2(x, z), 1, r.F(0.9f, 1.1f), r); Lamps(2, "#ffbe62", V2(-114, 54), V2(-94, 66), V2(-114, 78), V2(-130, 56), V2(-130, 78), V2(-100, 86), V2(-124, 86), V2(-90, 118), V2(-134, 116));
            foreach (var (x, z, y) in new[] { (-104f, 60f, 180f), (-104, 72, 0), (-98, 66, 90), (-90, 49, 270), (-115, 37, 0) }) Bench(V2(x, z), y); foreach (float z in new[] { 44f, 88f }) Planter(V2(-114, z), 90, 3, "#f4e6c0"); Kiosk(V2(-90, 71), 270, "#33506a", "#ffc65a", "СВІЧКИ"); Column(V2(-101, 36), r);
        }
        static void OldPark()
        {
            var r = new Rnd(604); Color sand = C("#7a6e56"); Poly(RectP(-135.5f, -135.5f, -55.5f, -52.5f), K + 0.012f, C("#3a5a38"), 3); var c = V2(-96, -94); Path(4, sand, 4, K + 0.024f, V2(-54, -52), V2(-70, -66), V2(-86, -84), V2(-96, -94)); Path(4, sand, 4, K + 0.034f, V2(-96, -94), V2(-110, -108), V2(-124, -120), V2(-137, -130)); Path(3.4f, sand, 4, K + 0.044f, V2(-137, -56), V2(-122, -70), V2(-106, -84), V2(-96, -94)); Path(3.4f, sand, 4, K + 0.054f, V2(-96, -94), V2(-82, -106), V2(-68, -116), V2(-54, -122)); Poly(Oval(c, 12, 12, 32), K + 0.064f, sand, 4);
            {   // rotunda: ring of columns, dome high enough to walk under
                At(c, 0, Mat.Solid, 0); Color st = C("#a8a48c"); g.Lathe(new[] { V2(7.2f, K), V2(7.2f, K + 0.07f), V2(0, K + 0.071f) }, 24, C("#6d6c5e")); for (int k = 0; k < 8; k++) { var d = Dir(k * 45 + 22.5f) * 6; g.Lathe(new[] { V2(0.62f, 0), V2(0.62f, 0.4f), V2(0.42f, 0.55f), V2(0.36f, 5.6f), V2(0.6f, 5.8f), V2(0.6f, 6.1f) }, 9, st, V3(d.x, 0, d.y)); Block(c + d, V2(1, 1), 0); }
                g.Lathe(new[] { V2(5.5f, 6.1f), V2(6.6f, 6.1f), V2(6.6f, 6.9f), V2(7, 7), V2(7, 7.3f), V2(6.3f, 7.4f) }, 24, st); g.Lathe(new[] { V2(6.4f, 7.4f), V2(6.1f, 9), V2(5, 10.8f), V2(3.2f, 12.1f), V2(1.2f, 12.7f), V2(1, 13), V2(1, 14.4f), V2(1.4f, 14.6f), V2(0.4f, 15.8f), V2(0.05f, 17.4f), V2(0, 17.5f) }, 24, Copper); g.Disc(V3(0, 6.95f, 0), Vector3.down, 6, 20, C("#4a5a50")); g.Lathe(new[] { V2(0.3f, 5.6f), V2(0.6f, 6.2f) }, 8, E("#ffb850")); g.Use(Mat.Glow).Halo(V3(0, 5.8f, 0), 5, Hex("#ffb850", 1), 0.5f); Light(c, "#ffb850", 14, 1.7f); Keep(c, V2(14, 14)); heights.Stamp(Oval(c, 6.4f, 6.4f, 12), 12);
            }
            int made = 0; for (int i = 0; i < 400 && made < 34; i++) { var p = V2(r.F(-134, -57), r.F(-134, -54)); if ((p - c).magnitude < 15 || !Free(p, V2(4, 4), 0, 0.3f)) continue; if (Tree(p, r.Pick(0, 0, 5, 1), r.F(0.95f, 1.2f), r, false)) { made++; Keep(p, V2(7, 7)); } }
            for (int i = 0; i < 16; i++) Bush(V2(r.F(-134, -57), r.F(-134, -54)), r.F(0.9f, 1.3f), 0, r); foreach (float a in new[] { 0f, 90, 180, 270 }) { var q = c + Dir(a) * 10.4f; Bench(q, a + 180); } Lamps(2, "#ffbe62", V2(-72, -72), V2(-84, -78), V2(-110, -103), V2(-122, -114), V2(-120, -76), V2(-108, -78), V2(-84, -110), V2(-68, -120), V2(-88, -64), V2(-100, -122), V2(-62, -90));
        }
        static void OldArsenal()
        {
            var r = new Rnd(605); foreach (var (x, z, y) in new[] { (92f, -30f, 300f), (100, -30, 0), (108, -30, 60), (92, 28, 210), (102, 28, 180) }) Cannon(V2(x, z), y); foreach (var (x, z) in new[] { (86f, -10f), (86, 14), (124, -30), (124, 28), (112, 22) }) Tree(V2(x, z), 4, 1, r); Lamps(1, "#ffa63c", V2(98, -9), V2(98, 11), V2(112, -20), V2(84, -22), V2(114, 30), V2(134, -20), V2(134, 20)); Barrel(V2(136, -30), 1, r); Barrel(V2(135, -31), 1, r); Crates(V2(134, 30), r);
            foreach (float z in new[] { -14f, 17f }) foreach (float x in new[] { 92f, 106 }) Bench(V2(x, z), z < 0 ? 180 : 0); Column(V2(90, 11), r); Planter(V2(112, -9), 0, 3, "#ffd05a"); Planter(V2(112, 11), 0, 3, "#ffd05a");
            void Cannon(Vector2 p, float yaw)
            {
                if (!Free(p, V2(1.8f, 3), yaw, 0.1f)) return; At(p, yaw, Mat.Prop); g.Push(V3(0, 0.95f, 0), new Vector3(-9, 0, 0)); g.Cyl(V3(0, 0, -1.1f), V3(0, 0, 1.6f), 0.3f, 0.2f, 10, S("#3f5a52"), S("#3f5a52")); g.Cyl(V3(0, 0, 1.45f), V3(0, 0, 1.65f), 0.27f, 10, S("#3f5a52")); g.Ball(V3(0, 0, -1.2f), Vector3.one * 0.24f, S("#3f5a52"), S("#3f5a52"), 8, 5); g.Pop(); foreach (float s in new[] { -1f, 1f }) { g.Bar(V3(s * 0.36f, 0.85f, 0.3f), V3(s * 0.3f, 0.2f, -1.7f), 0.16f, Wood, 0.3f); g.Cyl(V3(s * 0.5f, 0.6f, 0.1f), V3(s * 0.64f, 0.6f, 0.1f), 0.6f, 14, WoodD, true, true); g.Cyl(V3(s * 0.62f, 0.6f, 0.1f), V3(s * 0.7f, 0.6f, 0.1f), 0.16f, 8, Gold); }
                for (int k = 0; k < 6; k++) g.Ball(V3(1.3f + k % 3 * 0.3f, k < 3 ? 0.15f : 0.38f, 0.6f + (k < 3 ? 0 : 0.1f)), Vector3.one * 0.15f, Iron, Iron, 6, 4); Block(p, V2(1.6f, 2.8f), yaw);
            }
        }
        static void OldSmiths()
        {   // square in front of the fire shop: braziers, anvils, iron
            var r = new Rnd(606); foreach (var (x, z) in new[] { (-14f, -122f), (14, -122), (-30, -130), (30, -130) }) { At(V2(x, z), 0, Mat.Prop); g.Lathe(new[] { V2(0.5f, 0), V2(0.15f, 0.3f), V2(0.15f, 0.8f), V2(0.7f, 1.1f), V2(0.8f, 1.4f), V2(0.65f, 1.4f) }, 9, Iron); Flame(V3(0, 1.25f, 0), 1.3f); Light(V2(x, z), "#ff8a34", 11, 1.7f); Block(V2(x, z), V2(1.2f, 1.2f), 0); }
            foreach (var (x, z) in new[] { (-22f, -124f), (22, -124), (-37, -122) }) { At(V2(x, z), x * 3, Mat.Prop); g.Cyl(Vector3.zero, V3(0, 0.55f, 0), 0.4f, 9, WoodD); g.Box(V3(0, 0.66f, 0), V3(0.4f, 0.22f, 0.5f), Iron); g.Box(V3(0, 0.86f, 0.05f), V3(0.36f, 0.2f, 1.0f), S("#59636c"), 0); g.Lathe(new[] { V2(0.16f, 0), V2(0, 0.4f) }, 6, S("#59636c"), V3(0, 0.8f, 0.5f)); Block(V2(x, z), V2(0.9f, 1.1f), x * 3); }
            foreach (var (x, y) in new[] { (-34f, 0f), (36, 0), (24, 0) }) Crates(V2(x, -137.5f), r); BarrelPile(V2(-22, -137.2f), 0, 3, r); BarrelPile(V2(38, -125), 270, 3, r); Lamps(0, "#ffa040", V2(-40, -118), V2(40, -118), V2(-18, -134), V2(18, -134)); Bench(V2(-12, -117), 180); Bench(V2(12, -117), 180);
        }
        static void OldCoopers()
        {   // coopers' yard: piles of barrels, one giant barrel, a cart
            var r = new Rnd(607); foreach (var (x, z, y, n) in new[] { (76f, -134f, 0f, 4), (84, -134, 0, 3), (118, -134.5f, 0, 5), (134, -120, 270, 4), (134, -106, 270, 3), (72, -112, 90, 3), (96, -98, 180, 3), (112, -98, 180, 4) }) BarrelPile(V2(x, z), y, n, r);
            {
                var c = V2(103, -117); At(c, 25, Mat.Solid); Color w = C("#8a5a34"); g.Push(V3(0, 3.0f, -3), new Vector3(90, 0, 0)); g.Lathe(new[] { V2(2.1f, 0), V2(2.7f, 2), V2(2.7f, 4), V2(2.1f, 6) }, 20, w); foreach (float y in new[] { 0.5f, 1.8f, 4.0f, 5.3f }) { float q = 2.12f + 0.6f * Mathf.Sin(y * Mathf.PI / 6); g.Lathe(new[] { V2(q + 0.02f, y), V2(q + 0.06f, y + 0.1f), V2(q + 0.02f, y + 0.25f) }, 20, S("#7a6a50")); } g.Pop(); foreach (float s in new[] { -3f, 3f }) g.Cyl(V3(0, 3, s * 0.96f), V3(0, 3, s), 2.1f, 20, Mul(w, 0.8f), true, true); g.Cyl(V3(0, 3, 3), V3(0, 3, 3.08f), 1.3f, 18, E("#ffc65a")); g.Slab(new[] { V2(-0.7f, 2.5f), V2(0.45f, 2.5f), V2(0.45f, 3.5f), V2(-0.7f, 3.5f) }, 3.1f, 0.05f, C("#4c2c26")); g.Box(V3(0.62f, 3.05f, 3.1f), V3(0.3f, 0.5f, 0.05f), C("#4c2c26"), 0); foreach (float z in new[] { -1.8f, 1.8f }) g.Box(V3(0, 0.35f, z), V3(4.4f, 0.7f, 0.7f), WoodD); g.Use(Mat.Glow).Halo(V3(0, 3, 3.4f), 4, Hex("#ffc65a", 1), 0.4f); Block(c, V2(5, 6.4f), 25, true); Light(Off(c, 25, 0, 5), "#ffc65a", 11, 1.4f); Light(Off(c, 25, 0, -5), "#ffa040", 9, 1);
            }
            foreach (var (x, z) in new[] { (88f, -110f), (120, -108), (124, -126), (90, -126), (75, -100) }) { Barrel(V2(x, z), 1.1f, r); Barrel(V2(x + 1.1f, z + 0.3f), 0.9f, r); Barrel(V2(x + 0.3f, z + 1.1f), 1, r); } Lamps(0, "#ffa040", V2(70, -128), V2(70, -104), V2(94, -104), V2(118, -114), V2(94, -128), V2(112, -128), V2(130, -98)); Crates(V2(128, -134), r); Crates(V2(100, -134), r); foreach (var (x, z) in new[] { (86f, -118f), (121, -118) }) { At(V2(x, z), 0, Mat.Prop); g.Lathe(new[] { V2(0.5f, 0), V2(0.15f, 0.3f), V2(0.15f, 0.8f), V2(0.7f, 1.1f), V2(0.8f, 1.4f), V2(0.65f, 1.4f) }, 9, Iron); Flame(V3(0, 1.25f, 0), 1.3f); Light(V2(x, z), "#ff9a3a", 14, 1.7f); Block(V2(x, z), V2(1.2f, 1.2f), 0); } BarrelPile(V2(78, -118), 90, 3, r); BarrelPile(V2(112, -104.5f), 0, 3, r); foreach (var (x, z) in new[] { (82f, -101f), (126, -101) }) Tree(V2(x, z), 4, 1, r);
        }

        // --- courtyard with wooden galleries, a vaulted passage on every side
        static void OldYardWings()
        {
            var r = new Rnd(608); void R(float ax, float az, float bx, float bz) => OldRow(V2(ax, az), V2(bx, bz), 8, r);
            R(40, -40, 40, -59); R(40, -65, 40, -84); R(48, -84, 59, -84); R(65, -84, 76, -84); R(84, -84, 84, -65); R(84, -59, 84, -40); R(76, -40, 65, -40); R(59, -40, 48, -40);
        }
        static void OldYard()
        {
            var m = V2(62, -62); foreach (var (x, z, yaw) in new[] { (44f, -62f, 90f), (80, -62, 90), (62, -80, 0), (62, -44, 0) }) OldArch(V2(x, z), yaw, 6, 8, 0); var r = new Rnd(609); Color w = C("#7a4a30"), l = C("#96623c");
            for (int f = 0; f < 4; f++)
            {
                float yaw = f * 90; var o = Off(m, yaw, 0, -14); At(o, yaw, Mat.Prop, 0); // wall behind, yard in front
                foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 8.5f, 3.6f, 0.8f), V3(11, 0.22f, 1.6f), w, 0); Block(Off(o, yaw, s * 8.5f, 0.8f), V2(11, 1.7f), yaw); Posts(s * 3.2f, s * 14, 0.12f, 3.5f, 3); Posts(s * 3.2f, s * 14, 3.7f, 6.9f, 3); RailY(s * 3.2f, s * 14, 3.7f); }
                g.Box(V3(0, 7, 0.8f), V3(28, 0.22f, 1.6f), w, 0); Posts(-14, 14, 7.1f, 9.9f, 8); RailY(-14, 14, 7.1f); g.Use(Mat.Solid).Panel(V3(-14, 9.7f, 2.1f), V3(14, 9.7f, 2.1f), V3(14, 11, -0.2f), V3(-14, 11, -0.2f), V3(0, 7, 0), C("#6c3a34"), C("#8a5038")); g.Panel(V3(-14, 9.65f, 2.1f), V3(14, 9.65f, 2.1f), V3(14, 9.9f, -0.2f), V3(-14, 9.9f, -0.2f), V3(0, 12, 0), WoodD, WoodD); g.Use(Mat.Prop);
                for (int k = 0; k < 5; k++) { float x = -11 + k * 5.5f, y = k == 2 ? 9 : k % 2 == 0 ? 3.1f : 6.3f; g.Use(Mat.Prop).Lathe(new[] { V2(0.1f, y - 0.35f), V2(0.18f, y - 0.05f) }, 6, E("#ffb04a"), V3(x, 0, 1.5f)); g.Lathe(new[] { V2(0.22f, y - 0.05f), V2(0, y + 0.15f) }, 6, Iron, V3(x, 0, 1.5f)); g.Use(Mat.Glow).Halo(V3(x, y - 0.2f, 1.55f), 1.7f, Hex("#ffb04a", 1), 0.5f); Light(Off(o, yaw, x, 2.4f), "#ffb04a", 7, 1.2f); }
                g.Use(Mat.Prop); for (int k = 0; k < 7; k++) { float x = r.F(4, 13) * (r.P(0.5f) ? 1 : -1); g.Shrub(V3(x, 4.8f, 1.66f), r.F(0.25f, 0.4f), C(r.Pick("#5c8a5a", "#e8705a", "#f0b04a")), C("#24463c"), r, 6); }
            }
            void Posts(float x0, float x1, float y0, float y1, int n) { for (int k = 0; k <= n; k++) { float x = Mathf.Lerp(x0, x1, (float)k / n); g.Bar(V3(x, y0, 1.5f), V3(x, y1, 1.5f), 0.2f, l); if (k < n) { float a = Mathf.Lerp(x0, x1, (k + 0.22f) / n), b = Mathf.Lerp(x0, x1, (k + 0.78f) / n), e = Mathf.Lerp(x0, x1, (k + 1f) / n); g.Bar(V3(x, y1 - 0.8f, 1.5f), V3(a, y1 - 0.08f, 1.5f), 0.13f, w); g.Bar(V3(e, y1 - 0.8f, 1.5f), V3(b, y1 - 0.08f, 1.5f), 0.13f, w); } } }
            void RailY(float x0, float x1, float y) { g.Bar(V3(x0, y + 1, 1.55f), V3(x1, y + 1, 1.55f), 0.12f, l); float L = Mathf.Abs(x1 - x0); int n = Mathf.RoundToInt(L / 0.4f); for (int k = 0; k <= n; k++) { float x = Mathf.Lerp(x0, x1, (float)k / n); g.Quad(V3(x - 0.05f, y, 1.56f), V3(x + 0.05f, y, 1.56f), V3(x + 0.05f, y + 1, 1.56f), V3(x - 0.05f, y + 1, 1.56f), Vector3.forward, w); } }
            {   // well in the middle
                map.StampDisc(m, 1.5f, 1); At(m, 0, Mat.Prop); g.Lathe(new[] { V2(1.4f, 0), V2(1.4f, 0.9f), V2(1.5f, 0.95f), V2(1.5f, 1.05f), V2(1.1f, 1.05f), V2(1.1f, 0.5f) }, 14, OldTrim); g.Disc(V3(0, 0.55f, 0), Vector3.up, 1.1f, 14, S("#123a42")); foreach (float s in new[] { -1f, 1f }) { g.Bar(V3(s * 1.25f, 0.9f, 0), V3(s * 1.25f, 3, 0), 0.16f, Wood); g.Panel(V3(-1.6f, 2.9f, s * 1.1f), V3(1.6f, 2.9f, s * 1.1f), V3(1.6f, 3.7f, 0), V3(-1.6f, 3.7f, 0), V3(0, 2.5f, 0), C("#6c3a34"), C("#8a5038")); } g.Bar(V3(-1.25f, 2.2f, 0), V3(1.25f, 2.2f, 0), 0.18f, WoodD); g.Bar(V3(0, 2.2f, 0), V3(0, 1.5f, 0), 0.03f, Iron); g.Lathe(new[] { V2(0.16f, 1.2f), V2(0.2f, 1.5f) }, 7, Wood);
            }
            Tree(V2(54.5f, -54), 1, 1, r); Tree(V2(69.5f, -70), 1, 1, r); Cafe(V2(69.5f, -54.5f), 0, 2, 1, "#b8483a"); Cafe(V2(54.5f, -70), 0, 2, 1, "#e0d0a8"); foreach (var (a, b) in new[] { (V2(49, -49), V2(75, -75)), (V2(49, -75), V2(75, -49)) }) Garland(V3(a.x, 7.5f, a.y), V3(b.x, 7.5f, b.y), 1.6f, new[] { "#ffc65a", "#ffa63c", "#ffe2a0" }, 1.5f);
        }
        static void OldNorthPlaza() { var r = new Rnd(610); foreach (float s in new[] { -1f, 1f }) { Tree(V2(s * 15, 116), 3, 1, r); Bench(V2(s * 15, 122), s > 0 ? 270 : 90); Planter(V2(s * 16, 128), 90, 3, "#e8d8f4"); Lamps(0, "#ffb04e", V2(s * 11, 111), V2(s * 17, 134)); } for (float z = 50; z < 105; z += 13) Garland(V3(-6, 7.2f, z), V3(6, 7.2f, z + 2), 0.9f, new[] { "#ffc65a", "#ffe2a0", "#ffa63c" }, 1.2f); for (float z = -46; z > -106; z -= 14) Garland(V3(-6, 7.2f, z), V3(6, 7.2f, z - 2), 0.9f, new[] { "#ffa63c", "#ff8a4a", "#ffc65a" }, 1.2f); }
        static void OldTram() { Rails(V2(-128, 1), V2(112, 1)); Tram(V2(-62, 1), 90, "#7a2f2a", true, 10); foreach (float x in new[] { -120f, -100, -80, -60, 44, 62 }) Cable(V3(x, 7, -5), V3(x, 7, 7), 0.4f); for (float x = -126; x < 110; x += 20) Cable(V3(x, 6, 1), V3(x + 20, 6, 1), 0.1f); }

        // --- door to level 3: an old stone gate that something from the future has grown into
        static void OldDoorFrame()
        {
            Color st = C("#77766a"), m = S("#232a3a"); string[] n = { "#2fe6ff", "#ff3fd0" }; g.Use(Mat.Solid); foreach (float x in new[] { -4.4f, 4.4f }) g.Box(V3(x, 5.4f, -3), V3(1.4f, 10.8f, 6), Mul(st, 0.6f)); g.Box(V3(0, 10.2f, -3), V3(10, 1.6f, 6.4f), Mul(st, 0.6f)); g.Box(V3(0, 5, -6), V3(9, 10, 0.3f), Mul(m, 0.5f));
            foreach (float s in new[] { -1f, 1f })
            {
                for (int k = 0; k < 7; k++) g.Soft(V3(s * (3.75f + k % 2 * 0.1f), 0.68f + k * 1.34f, 0.2f), V3(1.3f - k % 2 * 0.2f, 1.26f, 1.2f), Mul(st, 0.85f + k * 37 % 5 * 0.07f), 0.1f); g.Box(V3(s * 3.72f, 5, 0.86f), V3(0.42f, 8.6f, 0.14f), m, 0); g.Bar(V3(s * 3.62f, 0.5f, 0.96f), V3(s * 3.62f, 9.4f, 0.96f), 0.1f, E(n[0])); g.Bar(V3(s * 3.84f, 0.5f, 0.96f), V3(s * 3.84f, 9.4f, 0.96f), 0.07f, E(n[1]));
                float z = 0.72f; Vector3[] c = { V3(s * 4.4f, 8.2f, z), V3(s * 5.2f, 7.4f, 0.12f), V3(s * 5.2f, 5.6f, 0.12f), V3(s * 6.4f, 4.4f, 0.12f), V3(s * 6.4f, 2.6f, 0.12f) }; for (int k = 1; k < 4; k++) g.Bar(c[k], c[k + 1], 0.09f, E(n[s > 0 ? 0 : 1])); g.Bar(V3(s * 5.2f, 6.4f, 0.12f), V3(s * 7.2f, 6.4f, 0.12f), 0.07f, E(n[s > 0 ? 1 : 0])); foreach (var q in new[] { V3(s * 7.2f, 6.4f, 0.14f), V3(s * 6.4f, 2.6f, 0.14f), V3(s * 5.2f, 7.4f, 0.14f) }) g.Ball(q, Vector3.one * 0.16f, E("#e8fbff"), E(n[0]), 7, 5);
            }
            for (int k = -3; k <= 3; k++) g.Soft(V3(k * 1.35f, 9.75f + (k == 0 ? 0.35f : 0), 0.2f), V3(1.28f, k == 0 ? 2.2f : 1.4f, k == 0 ? 1.5f : 1.2f), Mul(st, 0.9f + (k + 3) * 3 % 4 * 0.06f), 0.1f); g.Cyl(V3(0, 10.2f, 0.9f), V3(0, 10.2f, 1.02f), 0.75f, 6, m); g.Cyl(V3(0, 10.2f, 1.02f), V3(0, 10.2f, 1.08f), 0.55f, 6, E(n[1])); g.Cyl(V3(0, 10.2f, 1.08f), V3(0, 10.2f, 1.12f), 0.3f, 6, E("#e8fbff"));
            g.Use(Mat.Glow).SoftQuad(V3(0, 5.5f, 1.3f), V3(9, 0, 0), V3(0, 7, 0), Hex(n[0], 1), 0.12f); foreach (float s in new[] { -1f, 1f }) g.Halo(V3(s * 5.6f, 5.6f, 0.6f), 4.5f, Hex(n[s > 0 ? 0 : 1], 1), 0.3f); foreach (float s in new[] { -1f, 1f }) { Light(Off(gateSpot.p, gateSpot.yaw, s * 4, 3), n[s > 0 ? 0 : 1], 12, 1.5f); Light(Off(gateSpot.p, gateSpot.yaw, s * 3, 9), n[s > 0 ? 1 : 0], 11, 0.8f); }
        }
        static (Vector2 p, float yaw) gateSpot => levelId >= 7 ? (new Vector2(0, 138), 180) : (new Vector2(-WallAt, 66), 90); // the tram depot and the winter square have the same gate
        static void OldDoorLeaf(int side)
        {   // dark steel plates, light lines, half of a hexagon in the middle
            float X(float x) => side * x; Color a = S("#26304a"), b = S("#182036"), rib = S("#5a6a86"); string p = side > 0 ? "#2fe6ff" : "#ff3fd0", q = side > 0 ? "#ff3fd0" : "#2fe6ff"; g.Use(Mat.Solid).Box(V3(X(1.49f), 4.5f, 0), V3(2.96f, 8.9f, 0.22f), b, 0);
            foreach (var (x, y, w, h) in new[] { (0.75f, 1.5f, 1.2f, 2.5f), (2.15f, 1.0f, 1.3f, 1.5f), (0.75f, 4.6f, 1.2f, 3.2f), (0.75f, 7.6f, 1.2f, 2.2f), (2.15f, 8.0f, 1.3f, 1.4f) }) { g.Soft(V3(X(x), y, 0.12f), V3(w, h, 0.12f), a, 0.04f); g.Bar(V3(X(x - w * 0.3f), y - h * 0.32f, 0.2f), V3(X(x + w * 0.3f), y - h * 0.32f, 0.2f), 0.06f, E(q)); }
            foreach (float y in new[] { 0.12f, 2.9f, 6.35f, 8.8f }) g.Box(V3(X(1.49f), y, 0.15f), V3(2.96f, 0.18f, 0.16f), rib, 0); Vector3[] l = { V3(X(0.2f), 0.3f, 0.24f), V3(X(0.2f), 5.6f, 0.24f), V3(X(1.0f), 6.3f, 0.24f), V3(X(1.0f), 8.7f, 0.24f) }; for (int k = 0; k < 3; k++) g.Bar(l[k], l[k + 1], 0.09f, E(p));
            Vector2 H(int k, float r) { float t = Mathf.PI * k / 3; return V2(X(3 - Mathf.Sin(t) * r), 4.7f + Mathf.Cos(t) * r); } for (int k = 0; k < 3; k++) { g.Slab(new[] { H(k, 1.5f), H(k + 1, 1.5f), H(k + 1, 1.2f), H(k, 1.2f) }, 0.3f, 0.14f, E(p)); g.Slab(new[] { H(k, 1.2f), H(k + 1, 1.2f), V2(X(3), 4.7f) }, 0.24f, 0.08f, b); g.Slab(new[] { H(k, 0.6f), H(k + 1, 0.6f), V2(X(3), 4.7f) }, 0.32f, 0.08f, E(q)); }
        }
    }
}

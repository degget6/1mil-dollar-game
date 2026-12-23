using UnityEngine;

namespace Night.City
{
    // Things of the abandoned park: lamps, bulb strings, booths, signs, dead trees, and the rocket gate to the Moon.
    public static partial class CityGenerator
    {
        static readonly Color PkInk = C("#1c1822"), PkCream = C("#cfbf9a"), PkCloth = C("#a02c38"), PkGold = S("#a8803a"), PkRust = C("#6a4636"), PkSteel = C("#5c6266"), PkWood = C("#5e483c");

        static void PkBulb(Vector3 p, string col, bool on, float s = 0.12f, Mat back = Mat.Solid)
        { Color c = on ? E(col) : C("#3a3640"); g.Use(back).Ball(p, V3(s, s * 1.2f, s), c, c, 5, 3); if (on) { g.Use(Mat.Glow).Halo(p, s * 6, Hex(col, 1), 0.5f); g.Use(back); } }
        // lit board, faces +z
        static void PkBoard(Vector3 c, float w, float h, string s, string col, float k = 1.6f, bool both = false)
        {
            g.Use(Mat.Solid).Box(c, V3(w, h, 0.24f), C("#1b1420"), 0); foreach (float y in new[] { -1f, 1f }) g.Box(c + V3(0, y * h / 2, 0), V3(w + 0.2f, 0.12f, 0.34f), PkGold, 0); foreach (float x in new[] { -1f, 1f }) g.Box(c + V3(x * w / 2, 0, 0), V3(0.12f, h, 0.34f), PkGold, 0);
            float t = Mathf.Min(h * 0.52f, (w - 0.7f) * 0.727f / TextWidth(s)); Text(s, c + V3(0, 0, 0.17f), Vector3.left, t, col, k); if (both) Text(s, c - V3(0, 0, 0.17f), Vector3.right, t, col, k); g.SoftQuad(c + V3(0, 0, 0.4f), V3(w * 0.62f, 0, 0), V3(0, h * 1.1f, 0), Hex(col, 1), 0.13f); g.Use(Mat.Solid);
        }

        static void PkLamp(Vector2 p, float yaw, string col, bool dead, Rnd r)
        {   // candy pole with a ball of light; the dead ones lean
            col ??= PkZone(p).lamp; if (!Free(p, V2(0.4f, 0.4f), yaw, 0.1f)) return; At(p, yaw); g.Lathe(new[] { V2(0.3f, 0), V2(0.3f, 0.22f), V2(0.16f, 0.4f) }, 6, PkInk); if (dead) g.Push(Vector3.zero, new Vector3(r.F(7, 15), 0, 0));
            for (int k = 0; k < 6; k++) g.Cyl(V3(0, 0.3f + k * 0.68f, 0), V3(0, 0.98f + k * 0.68f, 0), 0.085f, 5, k % 2 == 0 ? PkCloth : PkCream, false); g.Lathe(new[] { V2(0.1f, 4.35f), V2(0.24f, 4.5f), V2(0.2f, 4.58f) }, 7, PkInk); var c = dead ? C("#4a4a4c") : E(col); g.Ball(V3(0, 4.85f, 0), Vector3.one * 0.33f, c, c, 8, 5); g.Lathe(new[] { V2(0.2f, 5.12f), V2(0.05f, 5.3f), V2(0, 5.55f) }, 6, PkInk);
            if (!dead) { g.Use(Mat.Glow).Halo(V3(0, 4.85f, 0), 1.9f, Hex(col, 1), 0.5f); g.Cone(V3(0, 4.7f, 0), V3(0, 0.1f, 0), 0.3f, 2.4f, Hex(col, 1), 0.05f); Light(p, col, 12.5f, 1.75f); } g.Use(Mat.Far).Bar(V3(0, 0, 0), V3(0, 4.6f, 0), 0.17f, Mul(PkCloth, 0.9f)); g.Box(V3(0, 4.85f, 0), Vector3.one * 0.5f, c, 0); if (dead) g.Pop(); Block1(p);
        }
        static void PkPole(Vector2 p, float h) { if (Is(p, 1)) return; At(p, 0); g.Lathe(new[] { V2(0.3f, 0), V2(0.12f, 0.5f), V2(0.08f, h), V2(0.2f, h + 0.1f), V2(0, h + 0.45f) }, 6, PkCloth); g.Use(Mat.Far).Bar(Vector3.zero, V3(0, h, 0), 0.16f, PkCloth); Block1(p); }
        static void PkString(Vector3 a, Vector3 b, float sag, Rnd r, float step = 1.25f)
        {   // a third of the bulbs is dead
            g.World(Mat.Small, (a + b) / 2); int n = Mathf.Max(4, Mathf.RoundToInt((b - a).magnitude / step)); var prev = a; for (int i = 1; i <= n; i++) { float t = i / (float)n; var p = Vector3.Lerp(a, b, t) - Vector3.up * sag * 4 * t * (1 - t); g.Cyl(prev, p, 0.02f, 3, PkInk, false); prev = p; if (i == n) break; bool on = r.P(0.66f); string c = PkBulbs[i % 4 == 3 && r.P(0.7f) ? 0 : i % 4]; PkBulb(p - V3(0, 0.12f, 0), c, on, 0.085f, Mat.Small); if (on && i % 3 == 1) Light(V2(p.x, p.z), c, 7, 0.5f); }
        }
        static void PkTorn(Vector3 a, Rnd r)
        {   // a string that came down from its pole
            g.World(Mat.Small, a); var prev = a; for (int i = 1; i <= 9; i++) { var p = a + V3(0.25f + 0.13f * i + (i > 6 ? (i - 6) * 0.6f : 0), -Mathf.Min(i * 0.95f, a.y - 0.2f), 0.1f * i * Mathf.Sin(i)); g.Cyl(prev, p, 0.02f, 3, PkInk, false); prev = p; PkBulb(p, PkBulbs[i % 3], i % 4 == 1, 0.085f, Mat.Small); }
        }

        static void PkBooth(Vector2 p, float yaw, string col, string glow, string word, bool bad, Rnd r)
        {   // stall with a striped roof. bad = dark and boarded up
            if (!Free(p, V2(3.6f, 2.8f), yaw, 0.1f)) return; At(p, yaw); if (bad) g.Push(Vector3.zero, new Vector3(0, 0, r.P(0.5f) ? 2.5f : -2.5f)); Color c = C(col), d = Mul(c, 0.55f);
            g.Soft(V3(0, 0.6f, 0), V3(3.4f, 1.2f, 2.4f), c, 0.06f); for (int k = -3; k <= 3; k++) g.Box(V3(k * 0.48f, 0.62f, 1.21f), V3(0.22f, 1.1f, 0.03f), Mul(PkCream, 0.8f), 0); g.Box(V3(0, 1.24f, 0.2f), V3(3.6f, 0.1f, 2.5f), PkWood, 0); g.Box(V3(0, 1.95f, -0.6f), V3(3.2f, 1.5f, 1.1f), bad ? C("#15121c") : Mul(E(glow), 0.42f), 0); foreach (float x in new[] { -1.6f, 1.6f }) foreach (float z in new[] { -1.1f, 1.1f }) g.Box(V3(x, 1.95f, z), V3(0.13f, 1.5f, 0.13f), d, 0);
            if (bad) for (int k = 0; k < 3; k++) { g.Push(V3(0, 1.55f + k * 0.45f, 1.14f), new Vector3(0, 0, r.F(-9, 9))); g.Box(Vector3.zero, V3(3.6f, 0.26f, 0.06f), Mul(PkWood, r.F(0.7f, 1.1f)), 0); g.Pop(); }
            else for (int i = 0; i < 9; i++) g.Cyl(V3(-1.35f + i * 0.33f, 1.29f, 0.55f), V3(-1.35f + i * 0.33f, 1.29f + r.F(0.2f, 0.5f), 0.55f), 0.09f, 0.07f, 5, C(r.Pick("#c0503a", "#d8c8a4", "#6a8a5a", "#c08a3a")), PkCream);
            int n = 9; for (int k = 0; k < n; k++) { if (bad && (k == 2 || k == 6)) continue; float x0 = -1.95f + k * 3.9f / n, x1 = x0 + 3.9f / n; Color q = k % 2 == 0 ? c : PkCream; foreach (float s in new[] { -1f, 1f }) { g.Panel(V3(x0, 2.62f, s * 1.75f), V3(x1, 2.62f, s * 1.75f), V3(x1, 3.45f, 0), V3(x0, 3.45f, 0), V3(0, 2, 0), q, Mul(q, 1.1f)); g.Panel(V3(x0, 2.62f, s * 1.75f), V3(x1, 2.62f, s * 1.75f), V3((x0 + x1) / 2 + 0.12f, 2.32f, s * 1.78f), V3((x0 + x1) / 2 - 0.12f, 2.32f, s * 1.78f), V3(0, 2.4f, 0), q, Mul(q, 0.8f)); } }
            foreach (float x in new[] { -1.95f, 1.95f }) g.Panel(V3(x, 2.62f, -1.75f), V3(x, 2.62f, 1.75f), V3(x, 3.45f, 0), V3(x, 3.45f, 0), V3(0, 2.9f, 0), d, d); g.Box(V3(0, 2.6f, 0), V3(3.7f, 0.05f, 3.3f), Mul(d, 0.6f), 2);
            if (word != "") { g.Push(V3(0, 3.65f, 1.0f), new Vector3(0, 0, bad ? -5 : 0)); g.Box(Vector3.zero, V3(3.7f, 0.62f, 0.12f), C("#1b1420"), 0); foreach (float y in new[] { -0.33f, 0.33f }) g.Box(V3(0, y, 0.02f), V3(3.8f, 0.07f, 0.16f), PkGold, 0); foreach (float x in new[] { -1.5f, 1.5f }) g.Bar(V3(x, -0.8f, -0.1f), V3(x, 0, -0.1f), 0.08f, PkInk); Text(word, V3(0, 0, 0.08f), Vector3.left, Mathf.Min(0.36f, 3.4f * 0.727f / TextWidth(word)), glow, bad ? 0.75f : 1.5f); g.Pop(); }
            g.Use(Mat.Far).Box(V3(0, 1.3f, 0), V3(3.4f, 2.6f, 2.4f), c); g.Box(V3(0, 3.0f, 0), V3(3.9f, 0.6f, 2.4f), Mul(PkCream, 0.8f)); if (!bad) { g.Use(Mat.Glow).SoftQuad(V3(0, 1.9f, 1.3f), V3(2.1f, 0, 0), V3(0, 1.1f, 0), Hex(glow, 1), 0.11f); Light(Off(p, yaw, 0, 2.2f), glow, 8, 1.35f); } if (bad) g.Pop(); Block(p, V2(3.6f, 2.8f), yaw, true);
        }

        static void PkSignpost(Vector2 p, float yaw)
        {
            if (!Free(p, V2(0.5f, 0.5f), 0, 0.2f)) return; At(p, yaw); g.Cyl(Vector3.zero, V3(0, 3.9f, 0), 0.1f, 6, PkCloth); int i = 0; foreach (var (w, c) in new[] { ("ЦИРК", "#a02c38"), ("ГІРКИ", "#3a5a58"), ("КОЛЕСО", "#8a6a34"), ("ДОДОМУ", "#3a3640") })
            {
                g.Use(Mat.Prop); float s = i % 2 == 0 ? 1 : -1, y = 3.5f - i * 0.52f; g.Push(V3(0, y, 0.12f), new Vector3(0, 0, i == 3 ? -28 : (i - 1) * 3)); g.Slab(new[] { V2(-0.8f * s, -0.2f), V2(0.85f * s, -0.2f), V2(1.15f * s, 0), V2(0.85f * s, 0.2f), V2(-0.8f * s, 0.2f) }, 0, 0.07f, C(c)); Text(w, V3(0.05f * s, 0, 0.05f), Vector3.left, 0.22f, "#ffe6b0", 1.2f); g.Pop(); i++;
            }
            Block1(p);
        }

        static void PkStriker(Vector2 p, float yaw, Rnd r)
        {   // test of strength: hit the plate, ring the bell
            if (!Free(p, V2(2, 2), yaw, 0.2f)) return; At(p, yaw, Mat.Solid); g.Soft(V3(0, 0.25f, 0), V3(2, 0.5f, 2), PkWood, 0.06f); g.Cyl(V3(0, 0.5f, 0.6f), V3(0, 0.65f, 0.6f), 0.35f, 10, PkCloth); g.Box(V3(0, 4.2f, -0.6f), V3(1.1f, 7.4f, 0.3f), PkCream); for (int k = 0; k < 9; k++) g.Box(V3(0, 1.2f + k * 0.75f, -0.43f), V3(0.8f, 0.36f, 0.06f), k * 5 % 9 < 4 ? E(k > 5 ? "#ff5a3a" : k > 2 ? "#ffc46a" : "#a6ff4a") : C("#3a3640"), 0);
            foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * 0.62f, 4.2f, -0.6f), V3(0.16f, 7.4f, 0.4f), PkCloth); g.Ball(V3(0, 8.3f, -0.5f), Vector3.one * 0.55f, PkGold, PkGold, 10, 6); PkBoard(V3(0, 9.4f, -0.5f), 3.8f, 0.9f, "БИЙ І ТІКАЙ", "#ffc46a", 1.7f, true); g.Bar(V3(1.3f, 0.12f, 0.2f), V3(1.7f, 0.12f, 1.8f), 0.09f, PkWood); g.Cyl(V3(1.35f, 0.25f, 1.9f), V3(2.05f, 0.25f, 1.7f), 0.25f, 8, PkCloth, true, true); Light(Off(p, yaw, 0, 2), "#ffb45c", 8, 1.2f); Block(p, V2(2, 2), yaw);
        }
        static void PkPopcorn(Vector2 p, float yaw, Rnd r)
        {   // advert as big as a hut, tipped over
            if (!Free(p, V2(4.6f, 3.4f), yaw, 0.2f)) return; At(p, yaw, Mat.Solid); g.Push(V3(-0.6f, 1.35f, 0), new Vector3(0, 0, -76)); for (int k = 0; k < 8; k++) foreach (float s in new[] { -1f, 1f }) { float a = -1 + k * 0.25f, b = a + 0.25f; Color q = k % 2 == 0 ? PkCloth : PkCream; g.Panel(V3(a, -1.7f, s), V3(b, -1.7f, s), V3(b * 1.35f, 1.7f, s * 1.35f), V3(a * 1.35f, 1.7f, s * 1.35f), Vector3.zero, q, q); g.Panel(V3(s, -1.7f, a), V3(s, -1.7f, b), V3(s * 1.35f, 1.7f, b * 1.35f), V3(s * 1.35f, 1.7f, a * 1.35f), Vector3.zero, q, q); } g.Box(V3(0, -1.7f, 0), V3(2, 0.06f, 2), PkCream, 0); g.Box(V3(0, 1.3f, 0), V3(2.4f, 0.1f, 2.4f), C("#a8803a"), 0); g.Pop();
            for (int k = 0; k < 22; k++) { float d = r.F(0.2f, 3.4f), w = 1.1f + d * 0.35f; g.Ball(V3(1.0f + d, Mathf.Max(0.3f, 1.7f - d * 0.65f) * r.F(0.4f, 1), r.F(-w, w)), Vector3.one * r.F(0.32f, 0.5f), C(k % 4 == 0 ? "#d8a850" : "#e0d2a8"), C("#a88a50"), 6, 4); } Block(p, V2(3.8f, 2.6f), yaw); Block(Off(p, yaw, 2.4f, 0), V2(2, 3.4f), yaw); Light(Off(p, yaw, 1, 3), "#ffb45c", 9, 1.0f);
        }
        static void PkLolly(Vector2 p, float yaw, Rnd r)
        {
            if (!Free(p, V2(0.6f, 0.6f), 0, 0.3f)) return; At(p, yaw, Mat.Solid); float h = r.F(3.4f, 4.6f), R = r.F(1.0f, 1.3f); string[] c = { "#c0404a", "#d8c8a4", "#4a8a86", "#d8c8a4", "#c08a3a", "#d8c8a4" }; int o = r.I(0, 3) * 2; g.Push(Vector3.zero, new Vector3(0, 0, r.F(-9, 9))); g.Cyl(Vector3.zero, V3(0, h, 0), 0.1f, 6, PkCream, false); g.Push(V3(0, h + R * 0.8f, 0)); g.Cyl(V3(0, 0, -0.16f), V3(0, 0, 0.16f), R, 18, C(c[o]), true, true);
            foreach (float s in new[] { -1f, 1f }) for (int k = 1; k < 5; k++) g.Disc(V3(0.05f * k, 0.04f * k, s * (0.165f + k * 0.012f)), V3(0, 0, s), R * (1 - k * 0.2f), 16, C(c[k % 2 == 0 ? o : o + 1])); g.Pop(); g.Pop(); Block1(p);
        }

        static bool PkTree(Vector2 p, float s, Rnd r)
        {   // bare tree with crooked arms, the lowest over her head
            if (!Free(p, V2(0.6f, 0.6f), 0, 0.3f)) return false; At(p, r.F(0, 360), Mat.Prop, -1, s); Color bark = Mul(C("#40363a"), r.F(0.8f, 1.15f)); var top = V3(r.F(-0.9f, 0.9f), r.F(5.2f, 6.4f), r.F(-0.9f, 0.9f)); Vector3 At_(float t) => V3(top.x * t * t + 0.25f * Mathf.Sin(t * 7), top.y * t, top.z * t * t); g.Tube(new[] { At_(0), At_(0.3f), At_(0.65f), At_(1) }, 0.27f, 5, bark, 0.05f); g.Cyl(V3(0, -0.02f, 0), V3(0, 0.4f, 0), 0.46f, 0.24f, 5, bark, bark, false);
            for (int i = 0; i < 7; i++) { float t = 0.46f + i * 0.075f, a = i * 2.4f + r.F(-0.4f, 0.4f), l = r.F(1.6f, 2.8f) * (1.35f - t * 0.75f); var b = At_(t); var d = V3(Mathf.Cos(a), 0, Mathf.Sin(a)); Vector3 m = b + d * l * 0.55f + V3(0, l * 0.12f, 0), e = b + d * l + V3(0, l * r.F(0.35f, 0.8f), 0); g.Tube(new[] { b, m, e }, 0.1f, 4, bark, 0.015f); g.Cyl(m, m + d * 0.3f + V3(d.z * 0.5f, 0.75f, -d.x * 0.5f), 0.045f, 0.01f, 3, bark, bark, false); g.Cyl(Vector3.Lerp(m, e, 0.5f), Vector3.Lerp(m, e, 0.5f) + d * 0.5f + V3(-d.z * 0.5f, -0.25f, d.x * 0.5f), 0.035f, 0.01f, 3, bark, bark, false); if (i % 2 == 0) for (int k = 0; k < 4; k++) { var q = Vector3.Lerp(m, e, r.F(0.2f, 1)) + V3(r.F(-0.3f, 0.3f), r.F(-0.3f, 0.2f), r.F(-0.3f, 0.3f)); g.Quad(q - d * 0.13f, q + V3(d.z, 0.4f, -d.x) * 0.09f, q + d * 0.13f, q - V3(d.z, 0.4f, -d.x) * 0.09f, V3(d.z * 0.5f, 1, -d.x * 0.5f), C("#a8542a")); } }
            g.Use(Mat.Far).Bar(Vector3.zero, top * 0.7f, 0.3f, bark); for (int i = 0; i < 4; i++) { float a = i * 1.7f; g.Bar(top * 0.5f, top * 0.85f + V3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * 1.8f, 0.12f, bark); } Block1(p); return true;
        }

        // --- the door to the Moon: two boosters hold the gate, the rocket itself stands behind it
        static void PkBooster(float h, float R, Color a, Color b, int bands)
        {   // stands at the origin of the current placement
            for (int k = 0; k < bands; k++) g.Cyl(V3(0, 0.9f + k * h / bands, 0), V3(0, 0.9f + (k + 1) * h / bands, 0), R, 12, k % 2 == 0 ? a : b, false); float y = 0.9f + h; g.Lathe(new[] { V2(R, y), V2(R * 0.92f, y + R * 0.9f), V2(R * 0.6f, y + R * 1.9f), V2(R * 0.2f, y + R * 2.7f), V2(0, y + R * 2.9f) }, 12, a);
            g.Lathe(new[] { V2(R * 0.95f, 0), V2(R * 0.55f, 0.9f) }, 12, PkInk); for (int k = 0; k < 4; k++) { g.Push(Vector3.zero, new Vector3(0, k * 90 + 45, 0)); g.Slab(new[] { V2(R * 0.9f, 1.0f), V2(R * 2.0f, 0.1f), V2(R * 2.0f, 1.3f), V2(R * 0.9f, 1.4f + R * 2) }, 0, 0.14f, a); g.Pop(); }
        }
        static void PkDoorFrame()
        {
            Color st = C("#3c4654"), dk = C("#232a38"), wh = C("#d4d2c4"); g.Use(Mat.Solid); foreach (float x in new[] { -4.4f, 4.4f }) g.Box(V3(x, 5.4f, -3), V3(1.4f, 10.8f, 6), Mul(st, 0.75f)); g.Box(V3(0, 10.4f, -3), V3(10, 1.8f, 6.4f), Mul(st, 0.75f), 0); g.Box(V3(0, 5, -6), V3(9, 10, 0.3f), Mul(dk, 0.5f));
            foreach (float s in new[] { -1f, 1f })
            {
                g.Soft(V3(s * 3.75f, 4.7f, 0.1f), V3(1.3f, 9.4f, 1.0f), st, 0.08f); for (int k = 0; k < 7; k++) g.Slab(new[] { V2(s * 3.75f - 0.55f, 0.8f + k * 1.1f), V2(s * 3.75f + 0.55f, 1.2f + k * 1.1f), V2(s * 3.75f + 0.55f, 1.6f + k * 1.1f), V2(s * 3.75f - 0.55f, 1.2f + k * 1.1f) }, 0.62f, 0.03f, k % 2 == 0 ? PkGold : PkInk);
                g.Push(V3(s * 5.6f, 0, 0.4f)); PkBooster(9.4f, 0.95f, PkCloth, wh, 6); foreach (float y in new[] { 3.2f, 7.4f }) g.Bar(V3(0, y, 0), V3(-s * 1.6f, y, -0.2f), 0.3f, dk); g.Pop(); PkBulb(V3(s * 5.6f, 13.3f, 0.4f), "#ff5a3a", true, 0.2f);
            }
            g.Soft(V3(0, 10.1f, 0.3f), V3(8.6f, 1.9f, 1.2f), dk, 0.1f); for (int k = 0; k <= 14; k++) foreach (float y in new[] { 9.3f, 10.9f }) PkBulb(V3(-3.8f + k * 0.543f, y, 0.95f), k % 2 == 0 ? "#bfe0ff" : "#ffc46a", (k * 5 + (int)y) % 4 != 0, 0.1f); Text("РАКЕТА НА МІСЯЦЬ", V3(0, 10.1f, 0.95f), Vector3.left, 0.56f, "#d8ecff", 1.9f); g.SoftQuad(V3(0, 10.1f, 1.2f), V3(6, 0, 0), V3(0, 2, 0), Hex("#6a9aff", 1), 0.2f);
            g.Use(Mat.Solid); g.Push(V3(0, 13.0f, 0.2f)); for (int k = 0; k < 5; k++) { float a = k * Mathf.PI * 0.4f; Vector2 P(float an, float rr) => V2(Mathf.Sin(an) * rr, Mathf.Cos(an) * rr); g.Slab(new[] { Vector2.zero, P(a - 0.63f, 0.72f), P(a, 1.75f), P(a + 0.63f, 0.72f) }, 0, 0.4f, E("#ffd88a")); } g.Bar(V3(0, -2.2f, -0.1f), V3(0, 0, -0.1f), 0.2f, dk); g.Use(Mat.Glow).Halo(Vector3.zero, 5, Hex("#ffc46a", 1), 0.45f); g.Pop();
            foreach (float s in new[] { -1f, 1f }) { Light(V2(30 + s * 4, 97), "#a8ccff", 12, 1.5f); Light(V2(30 + s * 3, 90), "#8ab0ff", 11, 0.8f); }
        }
        static void PkDoorLeaf(int side)
        {   // riveted hull with portholes; the closed leaves show a moon and a small rocket on its way
            float X(float x) => side * x; Color a = S("#46566e"), b = S("#2c384c"), rib = S("#8a94a2"); const float cy = 5.6f; g.Use(Mat.Solid).Box(V3(X(1.49f), 4.5f, 0), V3(2.96f, 8.9f, 0.22f), b, 0); foreach (float y in new[] { 0.14f, 2.5f, 8.75f }) { g.Box(V3(X(1.49f), y, 0.15f), V3(2.96f, 0.26f, 0.14f), rib, 0); for (int k = 0; k < 6; k++) g.Ball(V3(X(0.25f + k * 0.5f), y, 0.23f), Vector3.one * 0.06f, PkGold, PkGold, 5, 3); } g.Box(V3(X(0.13f), 4.5f, 0.14f), V3(0.2f, 8.8f, 0.12f), rib, 0);
            foreach (float x in new[] { 0.85f, 2.1f }) { g.Cyl(V3(X(x), 1.32f, 0.1f), V3(X(x), 1.32f, 0.22f), 0.5f, 14, rib); g.Cyl(V3(X(x), 1.32f, 0.2f), V3(X(x), 1.32f, 0.25f), 0.36f, 14, Mul(E("#8ac0ff"), 0.7f)); }
            Vector2 R(float r, int k) { float t = Mathf.PI * k / 12; return V2(X(3 - Mathf.Sin(t) * r), cy + Mathf.Cos(t) * r); } for (int k = 0; k < 12; k++) { g.Slab(new[] { R(2.35f, k), R(2.35f, k + 1), R(2.1f, k + 1), R(2.1f, k) }, 0.26f, 0.12f, PkGold); g.Slab(new[] { R(2.1f, k), R(2.1f, k + 1), V2(X(3), cy) }, 0.18f, 0.06f, C("#131a30")); g.Slab(new[] { R(1.35f, k), R(1.35f, k + 1), V2(X(3), cy) }, 0.24f, 0.06f, Mul(E("#e4ecd0"), 0.8f)); }
            foreach (var (x, y, r) in side > 0 ? new[] { (2.4f, 6.2f, 0.26f), (2.7f, 5.1f, 0.18f) } : new[] { (2.55f, 5.0f, 0.3f), (2.2f, 5.9f, 0.15f) }) g.Disc(V3(X(x), y, 0.28f), Vector3.forward, r, 10, Mul(E("#a8b49a"), 0.8f)); if (side > 0) { g.Push(V3(X(1.4f), 6.9f, 0.32f), new Vector3(0, 0, -side * 35)); g.Slab(new[] { V2(-0.16f, -0.4f), V2(0.16f, -0.4f), V2(0.18f, 0.15f), V2(0, 0.6f), V2(-0.18f, 0.15f) }, 0, 0.1f, E("#ff5a3a")); g.Slab(new[] { V2(-0.12f, -0.45f), V2(0.12f, -0.45f), V2(0, -0.95f) }, 0, 0.08f, E("#ffd88a")); g.Pop(); } else foreach (var (x, y) in new[] { (1.5f, 6.8f), (1.25f, 5.4f), (1.7f, 4.4f) }) g.Ball(V3(X(x), y, 0.26f), Vector3.one * 0.08f, E("#ffe6b0"), E("#ffe6b0"), 5, 3);
            foreach (float y in new[] { 1.2f, 4.5f, 7.8f }) g.Cyl(V3(0, y - 0.3f, 0.1f), V3(0, y + 0.3f, 0.1f), 0.2f, 8, PkInk);
        }
    }
}

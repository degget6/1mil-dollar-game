using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Places of the Moon, one function each.
    public static partial class CityGenerator
    {
        static void MoPlaces() { MoPit(MoArena, 22, false); MoStart(); MoBase(); MoPizza(); MoYard(); MoGreenhouse(); MoRig(); MoRadar(); MoCrystalField(); MoBossCrater(); MoOpen(); }

        static void MoStart()
        {   // the delivery rocket came down hard: it leans, one leg is broken, parcels lie round the hatch
            var r = new Rnd(601); var p = V2(-17, -103); MoTall(Oval(p, 3.4f, 3.4f, 20), 13); At(p, 128, Mat.Solid, 0); Color body = S("#e8dcc4"), red = S("#c8402e"), yel = S("#f0b01e");
            g.Push(V3(0, -0.5f, 0), new Vector3(-7, 0, 11)); g.Lathe(new[] { V2(1.5f, 0), V2(1.0f, 1.3f) }, 18, MoDark); g.Lathe(new[] { V2(1.9f, 1.2f), V2(2.5f, 2.9f), V2(2.75f, 5.4f), V2(2.7f, 7.4f) }, 22, body); g.Lathe(new[] { V2(2.72f, 7.4f), V2(2.62f, 8.6f) }, 22, yel); g.Lathe(new[] { V2(2.6f, 8.6f), V2(2.25f, 10.4f), V2(1.75f, 11.8f) }, 22, body); g.Lathe(new[] { V2(1.8f, 11.8f), V2(1.1f, 13.2f), V2(0.35f, 14.3f), V2(0.12f, 15.4f), V2(0, 15.5f) }, 22, red);
            for (int k = 0; k < 4; k++) { g.Push(Vector3.zero, new Vector3(0, k * 90 + 45, 0)); g.Slab(new[] { V2(2.2f, 1.9f), V2(4.3f, -0.4f), V2(4.7f, 0.2f), V2(4.4f, 2.4f), V2(2.65f, 5.6f) }, 0, 0.32f, red); g.Pop(); }
            foreach (var (a, y) in new[] { (0f, 8.0f), (90f, 6.2f), (-90f, 6.2f), (180f, 8.0f) }) { g.Push(Vector3.zero, new Vector3(0, a, 0)); g.Cyl(V3(0, y, 2.5f), V3(0, y, 2.86f), 0.78f, 16, MoOrange); g.Cyl(V3(0, y, 2.6f), V3(0, y, 2.92f), 0.58f, 16, E("#ffd894")); g.Pop(); }
            g.Soft(V3(0, 3.7f, 2.55f), V3(2.1f, 2.9f, 0.5f), MoDark, 0.1f); g.Box(V3(0, 3.7f, 2.82f), V3(1.6f, 2.4f, 0.05f), E("#ffb860"), 0); g.Box(V3(0.35f, 3.1f, 2.86f), V3(0.7f, 1.2f, 0.05f), C("#7a4a2c"), 0);
            foreach (float a in new[] { 47f, -47f }) { g.Push(Vector3.zero, new Vector3(0, a, 0)); TextV("ДОСТАВКА", V3(0, 9.3f, 2.83f), Vector3.left, 0.39f, "#ff7a2a", 1.1f); g.Use(Mat.Solid); g.Pop(); } g.Pop();
            g.Push(V3(0, 1.1f, 4.4f), new Vector3(28, 0, 0)); g.Box(Vector3.zero, V3(1.7f, 0.12f, 4.4f), MoGrey, 0); for (int k = 0; k < 6; k++) g.Box(V3(0, 0.09f, -1.9f + k * 0.75f), V3(1.5f, 0.06f, 0.1f), MoOrange, 0); g.Pop(); Block(Off(p, 128, 0, 4.7f), V2(1.8f, 3.6f), 128); Light(Off(p, 128, 0, 5.5f), "#ffb860", 13, 2.0f); g.Use(Mat.Glow).Halo(V3(0, 3.6f, 3.2f), 4, Hex("#ffb860", 1), 0.35f); g.Halo(V3(-2.9f, 15, 0), 2.6f, Hex("#ff4a3a", 1), 0.6f);
            MoBank(p, 7.5f, 250, 350, 3, 1.3f, r); foreach (var (x, z, y) in new[] { (-9.5f, -108.5f, 20f), (-6.5f, -103, 70f), (-12, -112.5f, 110f) }) MoCrates(V2(x, z), y, 4, r); MoSign(V2(8.5f, -106), 180, "ПОВІТРЯ НЕМА — НЕ ДИХАТИ"); MoTank(V2(-24, -112), 60, "#d8772e", "ПАЛЬНЕ");
            {   // flag: stiff, there is no wind
                var f = V2(9, -99); if (Free(f, V2(0.4f, 0.4f), 0, 0)) { At(f, 0, Mat.Solid); g.Bar(Vector3.zero, V3(0, 6, 0), 0.1f, MoWhite); g.Box(V3(1.5f, 5.2f, 0), V3(2.9f, 1.6f, 0.06f), yel, 0); foreach (float s in new[] { -1f, 1f }) { g.Slab(new[] { V2(0.8f, 5.7f), V2(2.2f, 5.7f), V2(1.5f, 4.6f) }, s * 0.05f, 0.03f, C("#f0d070")); foreach (var (x, y) in new[] { (1.25f, 5.45f), (1.72f, 5.5f), (1.5f, 5.0f) }) g.Cyl(V3(x, y, s * 0.06f), V3(x, y, s * 0.09f), 0.13f, 8, red); } Block1(f); }
            }
        }

        static void MoBase()
        {
            var r = new Rnd(611); var hub = V2(0, 1); var side = new[] { (V2(-27, -9), 6.8f, 5.2f, 205f, "ЇДАЛЬНЯ"), (V2(27, -9), 6.8f, 5.2f, 155f, "СПАЛЬНЯ"), (V2(0, 29), 5.6f, 4.4f, 0f, "ЗВ'ЯЗОК") };
            foreach (var (c, R, _, _, _) in side) { var d = (c - hub).normalized; MoPipe(hub + d * 11.4f, c - d * (R + 0.5f)); } MoDome(hub, 180, 11, 8.5f, "ШЛЮЗ — ВИТИРАЙТЕ НОГИ"); foreach (var (c, R, h, yaw, w) in side) MoDome(c, yaw, R, h, w);
            At(side[2].Item1, 0, Mat.Solid); g.Cyl(V3(0, 7.5f, 0), V3(0, 9.8f, 0), 0.3f, 8, MoGrey); movers.Add(new Mover { name = "Base dish", at = V3(side[2].Item1.x, 10, side[2].Item1.y), axis = Vector3.up, speed = 26, turn = Alone(() => { g.Use(Mat.Solid).Push(V3(0, 0.7f, 0), new Vector3(58, 0, 0)); MoDishShape(2.2f, 12); g.Pop(); }) });
            movers.Add(new Mover { name = "Moon drones", at = V3(0, 0, 3), axis = Vector3.up, speed = -8, turn = Alone(() => { for (int k = 0; k < 6; k++) { g.Use(Mat.Solid); var q = Pol(k * 60 + k * k % 5 * 5, 34 + k % 3 * 2); g.Push(V3(q.x, 12 + k % 3, q.y), new Vector3(0, k * 60 - 90, 0)); CyDrone(Vector3.zero, k % 2 == 0 ? "#ffb052" : "#7ac8ff", 1.5f); g.Use(Mat.Glow).Halo(V3(0, -0.1f, 0), 1.9f, Hex(k % 2 == 0 ? "#ffb052" : "#7ac8ff", 1), 0.5f); g.Pop(); } }) });
            for (int k = 0; k < 12; k++) MoLamp(V2(0, 3) + Dir(k * 30 + 15) * 40, k * 30 + 195); foreach (var (x, z, y, c, w) in new[] { (-15f, -22f, 70f, "#c3cbe0", "ПОВІТРЯ"), (15, -22, 110, "#d8772e", "БОРЩ"), (-20, 17, 40, "#c3cbe0", "ВОДА"), (20, 17, 140, "#c3cbe0", "ПОВІТРЯ") }) MoTank(V2(x, z), y, c, w);
            MoSign(V2(-13, -31), 180, "ЛІФТ НА ЗЕМЛЮ НЕ ПРАЦЮЄ"); MoRover(V2(9.5f, -21), 200, "#c3cbe0", true); MoCrates(V2(-7, -19), 10, 5, r); MoCrates(V2(12, 24), 80, 5, r); MoCrates(V2(-33, 8), 30, 4, r);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) MoSolar(Off(V2(44, -53), 290, (j - 1) * 8.6f, (i - 1.5f) * 6), 290); MoSign(V2(28, -60), 215, "НЕ ЗАТУЛЯТИ СОНЦЕ", "#8ad0ff");
        }
        // Bowl looking up along y, R wide.
        static void MoDishShape(float R, int seg)
        {
            const int n = 5; var a = new Vector2[n + 1]; var b = new Vector2[n + 1]; for (int k = 0; k <= n; k++) { float x = R * (1 - k / (float)n); a[k] = V2(x, x * x / (R * 2)); b[n - k] = V2(x * 1.01f, x * x / (R * 2) - R * 0.045f); }
            g.Lathe(b, seg, MoGrey); g.Lathe(a, seg, MoWhite); float e = R / 2; g.Lathe(new[] { V2(R * 1.02f, e - R * 0.06f), V2(R * 1.05f, e), V2(R, e + R * 0.03f), V2(R * 0.93f, e - R * 0.055f) }, seg, MoOrange);
            for (int k = 0; k < 3; k++) { var d = Dir(k * 120); g.Bar(V3(d.x * R * 0.72f, R * 0.26f, d.y * R * 0.72f), V3(0, R * 0.66f, 0), R * 0.022f, MoGrey); } g.Ball(V3(0, R * 0.66f, 0), Vector3.one * R * 0.07f, E("#ff5a3a"), E("#ff5a3a"), 8, 5); g.Use(Mat.Glow).Halo(V3(0, R * 0.66f, 0), R * 0.4f, Hex("#ff5a3a", 1), 0.6f); g.Use(Mat.Solid);
        }

        static void MoPizza()
        {   // landing pad for whoever brings the dinner
            var r = new Rnd(621); var c = V2(-78, -76); const int S = 48; const float R = 14; g.World(Mat.Ground, V3(c.x, 0, c.y)); int v = g.V(V3(c.x, K + 0.012f, c.y), Vector3.up, Color.white, new Vector4(11, 0, 0)); for (int k = 0; k <= S; k++) { var d = Dir(k * 360f / S); g.V(V3(c.x + d.x * R, K + 0.012f, c.y + d.y * R), Vector3.up, Color.white, new Vector4(11, d.x, d.y)); if (k > 0) g.T(v, v + k, v + k + 1); }
            for (int k = 0; k < 16; k++) MoBeacon(c + Dir(k * 22.5f + 11) * 15.6f, k % 2 == 0 ? "#ff5a3a" : "#ffd05a"); MoSign(V2(-61, -70), 90, "ПІЦА АБО ПОСАДКА"); MoSign(V2(-84, -57), 0, "30 ХВИЛИН АБО 3 ДНІ", "#ff8a5a");
            {   // boxes as high as a house
                var b = V2(-88, -100); MoTall(RectP(b.x - 2.1f, b.y - 2.1f, b.x + 2.1f, b.y + 2.1f), 5); At(b, 0, Mat.Solid); for (int k = 0; k < 8; k++) { g.Push(V3(r.F(-0.15f, 0.15f), 0.33f + k * 0.62f, r.F(-0.15f, 0.15f)), new Vector3(0, r.F(-7, 7), 0)); g.Soft(Vector3.zero, V3(4, 0.58f, 4), k % 3 == 1 ? C("#c85a3a") : C("#e0cba4"), 0.06f); g.Box(V3(0, 0, 2.01f), V3(1.8f, 0.24f, 0.03f), k % 3 == 1 ? C("#e0cba4") : C("#c8402e"), 0); g.Pop(); } Light(b + V2(0, 4), MoWarm, 8, 1.2f);
            }
            {   // the turning slice
                var q = V2(-62, -94); MoTall(Oval(q, 0.8f, 0.8f, 8), 6); At(q, 0, Mat.Solid); g.Lathe(new[] { V2(0.9f, 0), V2(0.8f, 0.5f), V2(0.3f, 0.7f), V2(0.22f, 5.6f), V2(0, 5.6f) }, 10, MoGrey); Light(q, "#ffc04a", 15, 1.7f);
                movers.Add(new Mover { name = "Pizza slice", at = V3(q.x, 5.6f, q.y), axis = Vector3.up, speed = 30, turn = Alone(() => { g.Use(Mat.Solid).Slab(new[] { V2(0, 0), V2(2.5f, 4.6f), V2(-2.5f, 4.6f) }, 0, 0.36f, Hex("#ffc648", 0.2f)); g.Cyl(V3(-2.7f, 4.8f, 0), V3(2.7f, 4.8f, 0), 0.42f, 10, C("#b8702e"), true, true); foreach (float s in new[] { -1f, 1f }) foreach (var (x, y, k) in new[] { (-0.9f, 3.7f, 0.5f), (0.95f, 3.6f, 0.46f), (0.05f, 2.4f, 0.44f) }) g.Cyl(V3(x, y, s * 0.1f), V3(x, y, s * 0.26f), k, 12, Hex("#e0402a", 0.22f)); g.Use(Mat.Glow).Halo(V3(0, 3.2f, 0), 6.5f, Hex("#ffb84a", 1), 0.28f); }) });
            }
            MoCrates(V2(-94, -92), 40, 5, r); MoRover(V2(-98, -66), 150, "#f0b01e", true);
        }

        static void MoYard()
        {
            var r = new Rnd(631); string[] cols = { "#c8402e", "#c3cbe0", "#f0b01e", "#4a86b8" }; for (int i = 0; i < 4; i++) { MoRover(V2(69 + i * 6.2f, -64), 180 + r.F(-6, 6), cols[i], i % 2 == 1); if (i != 1) MoRover(V2(69 + i * 6.2f, -86), r.F(-8, 8), cols[(i + 2) % 4], i % 2 == 0); } MoRover(V2(51, -66), 215, "#4a86b8", false);
            {   // garage
                var c = V2(80, -99); At(c, 0, Mat.Solid, 0); MoTall(RectP(71, -103, 89, -95), 5.5f); g.Soft(V3(0, 2.5f, 0), V3(18, 5, 8), MoGrey, 0.3f); g.Soft(V3(0, 5.1f, 0), V3(18.8f, 0.5f, 8.8f), MoOrange, 0.15f); for (int i = -1; i <= 1; i++) { g.Box(V3(i * 5.6f, 1.9f, 4.0f), V3(4.6f, 3.8f, 0.2f), MoDark, 0); for (int k = 0; k < 5; k++) g.Box(V3(i * 5.6f, 0.5f + k * 0.68f, 4.12f), V3(4.2f, i == 0 ? 0.1f : 0.56f, 0.08f), i == 0 ? E("#ffc070") : MoWhite, 0); Light(c + V2(i * 5.6f, 6.5f), MoWarm, 8, 1.3f); }
                g.Box(V3(0, 6.2f, 3.6f), V3(12.6f, 1.5f, 0.25f), C("#141a30"), 0); foreach (float s in new[] { -5f, 5f }) g.Bar(V3(s, 5.2f, 3.4f), V3(s, 6.8f, 3.4f), 0.2f, MoGrey); Text("ПРОКАТ РОВЕРІВ", V3(0, 6.2f, 3.76f), Vector3.left, 0.85f, MoWarm, 1.7f); g.SoftQuad(V3(0, 6.2f, 3.85f), V3(7.5f, 0, 0), V3(0, 1.7f, 0), Hex(MoWarm, 1), 0.13f);
            }
            MoSign(V2(57.5f, -71), 270, "ПРАВА НЕ ПИТАЄМО"); foreach (var (x, z) in new[] { (62f, -90f), (98f, -90f), (98f, -60f), (62f, -60f) }) MoLamp(V2(x, z), Yaw(V2(80 - x, -75 - z))); foreach (var (x, z) in new[] { (65.5f, -92.5f), (93.5f, -93), (96, -84) }) { var p = V2(x, z); if (!Free(p, V2(1.4f, 1.4f), 0, 0.1f)) continue; At(p, 0); for (int k = 0; k < 3; k++) g.Lathe(new[] { V2(0.3f, 0.02f + k * 0.42f), V2(0.66f, 0.04f + k * 0.42f), V2(0.7f, 0.22f + k * 0.42f), V2(0.64f, 0.4f + k * 0.42f), V2(0.3f, 0.41f + k * 0.42f) }, 10, C("#23273a")); Block(p, V2(1.2f, 1.2f), 0); }
        }

        static void MoGreenhouse()
        {   // a cage of white bars full of green and pink light
            var r = new Rnd(641); var c = V2(-95, -5); const float R = 13, H = 10; MoTall(Oval(c, R + 0.4f, R + 0.4f, 36), 3); At(c, 90, Mat.Solid, 0); g.Lathe(new[] { V2(R + 0.6f, 0), V2(R + 0.6f, 1.1f), V2(R - 0.1f, 1.3f), V2(R - 0.3f, 0.9f) }, 36, MoWhite); g.Lathe(new[] { V2(R + 0.63f, 0.5f), V2(R + 0.63f, 0.72f) }, 36, E("#8affa0")); g.Disc(V3(0, 0.9f, 0), Vector3.up, R - 0.2f, 32, C("#4a3830"));
            Vector3 P(float a, float t) { var d = Dir(a); return V3(d.x * R * Mathf.Cos(t), 1.2f + H * Mathf.Sin(t), d.y * R * Mathf.Cos(t)); }
            for (int k = 0; k < 12; k++) for (int j = 0; j < 5; j++) { float t0 = j * 0.29f, t1 = (j + 1) * 0.29f; g.Bar(P(k * 30 + j * 15, t0), P(k * 30 + j * 15 + 15, t1), 0.17f, MoWhite); g.Bar(P(k * 30 + j * 15, t0), P(k * 30 + j * 15 - 15, t1), 0.17f, MoWhite); g.Bar(P(k * 30 + j * 15 - 15, t1), P(k * 30 + j * 15 + 15, t1), 0.17f, j % 2 == 0 ? MoOrange : MoWhite); }
            g.Lathe(new[] { V2(2.2f, H + 1.0f), V2(1.9f, H + 1.6f), V2(0, H + 1.7f) }, 12, MoGrey); foreach (float x in new[] { -6f, 0f, 6f }) { g.Box(V3(x, 6.4f, 0), V3(0.35f, 0.16f, x == 0 ? 17 : 13), E("#ff8ad8"), 0); foreach (float z in new[] { -4f, 4f }) g.Bar(V3(x, 6.4f, z), V3(x, 8.6f, z), 0.05f, MoGrey); }
            Color hi = C("#7ad06a"), lo = C("#1f5a3c"); for (int i = -3; i <= 3; i++) for (int j = -4; j <= 4; j++) { float x = i * 3, z = j * 2.5f; if (x * x + z * z > 118) continue; g.Use(Mat.Solid); if ((i + j) % 2 == 0) g.Shrub(V3(x, 1.7f, z), r.F(0.9f, 1.25f), hi, lo, r, 5); else { g.Bar(V3(x, 0.9f, z), V3(x, 4.2f, z), 0.08f, C("#3a7a48")); for (int k = 0; k < 4; k++) g.Shrub(V3(x + r.F(-0.4f, 0.4f), 1.7f + k * 0.8f, z + r.F(-0.4f, 0.4f)), 0.6f, hi, lo, r, 2); g.Ball(V3(x + 0.55f, 2.2f, z), Vector3.one * 0.3f, S("#ff5a3a"), S("#c82a22"), 7, 5); g.Ball(V3(x - 0.4f, 3.3f, z + 0.45f), Vector3.one * 0.26f, S("#ff5a3a"), S("#c82a22"), 7, 5); } }
            g.Use(Mat.Glow).Halo(V3(0, 5, 0), 15, Hex("#8aff9a", 1), 0.14f); g.Halo(V3(0, 6, 0), 9, Hex("#ff8ad8", 1), 0.20f); for (int k = 0; k < 16; k++) { var d = Dir(k * 22.5f); Light(c + d * (R + 1.6f), k % 2 == 0 ? "#8affa0" : "#ff9ade", 9, 1.3f, d); } g.Use(Mat.Solid);
            g.Soft(V3(0, 1.7f, R + 1.2f), V3(3.4f, 3.4f, 3), MoWhite, 0.2f); g.Box(V3(0, 1.4f, R + 2.74f), V3(1.9f, 2.4f, 0.08f), E("#a8ffb8"), 0); g.Box(V3(0, 1.4f, R + 2.8f), V3(0.1f, 2.4f, 0.06f), MoGrey, 0); MoTall(new[] { Off(c, 90, -1.7f, R), Off(c, 90, 1.7f, R), Off(c, 90, 1.7f, R + 2.7f), Off(c, 90, -1.7f, R + 2.7f) }, 3.4f);
            Keep(V2(-75, -5), V2(6, 9), 90); MoSign(V2(-74, -14), 90, "ОГІРКИ БЕЗ ГРАВІТАЦІЇ", "#9affa8"); MoTank(V2(-97, 14.5f), 80, "#4a86b8", "ПОЛИВ"); MoTank(V2(-112, -14), 10, "#4a86b8", "ПОЛИВ"); MoCrates(V2(-80, -21), 30, 5, r);
        }

        static void MoRig()
        {
            var r = new Rnd(651); var c = V2(95, -5); MoTall(RectP(c.x - 5.6f, c.y - 5.6f, c.x + 5.6f, c.y + 5.6f), 11); At(c, 270, Mat.Solid, 0); const float T = 23; Vector3 L(int k, float y) { float w = Mathf.Lerp(5, 1.5f, y / T); return V3((k == 0 || k == 3 ? -1 : 1) * w, y, (k < 2 ? -1 : 1) * w); }
            for (int k = 0; k < 4; k++) { var b = L(k, 0); g.Soft(V3(b.x, 0.3f, b.z), V3(1.7f, 0.7f, 1.7f), MoDark, 0.1f); g.Bar(L(k, 0), L(k, T), 0.42f, MoOrange); for (int j = 0; j < 5; j++) { float y0 = 6 + j * 3.4f, y1 = y0 + 3.4f; int o = (k + 1) % 4; g.Bar(L(k, y0), L(o, y0), 0.2f, MoOrange); g.Bar(L(k, y0), L(o, y1), 0.13f, MoGrey); g.Bar(L(o, y0), L(k, y1), 0.13f, MoGrey); } }
            g.Box(V3(0, 5.8f, 0), V3(9.6f, 0.5f, 9.6f), MoGrey, 0); foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 4.8f, 6.6f, 0), V3(0.12f, 0.12f, 9.6f), MoOrange, 0); g.Box(V3(0, 6.6f, s * 4.8f), V3(9.6f, 0.12f, 0.12f), MoOrange, 0); } g.Soft(V3(0, T + 0.5f, 0), V3(4.2f, 1.6f, 4.2f), MoDark, 0.2f); g.Soft(V3(-2.6f, 7.3f, 2.6f), V3(3.4f, 2.6f, 3.0f), MoWhite, 0.2f); g.Box(V3(-2.6f, 7.5f, 4.12f), V3(2.2f, 0.9f, 0.06f), E("#ffd08a"), 0);
            g.Lathe(new[] { V2(2.6f, 0), V2(2.2f, 0.7f), V2(1.5f, 0.9f), V2(1.4f, 0.2f) }, 14, MoRockLo); g.Box(V3(0, 4.6f, 5.0f), V3(8.6f, 1.4f, 0.25f), C("#141a30"), 0); Text("КОПАЄМО СИР", V3(0, 4.6f, 5.16f), Vector3.left, 0.72f, "#ffd84a", 1.7f); g.SoftQuad(V3(0, 4.6f, 5.3f), V3(5.4f, 0, 0), V3(0, 1.6f, 0), Hex("#ffd84a", 1), 0.13f);
            g.Halo(V3(0, T + 2, 0), 4, Hex("#ff4a3a", 1), 0.7f); for (int k = 0; k < 4; k++) { var l = L(k, 9.4f); g.Halo(l, 2, Hex(MoWarm, 1), 0.5f); Light(c + Dir(k * 90) * 8, MoWarm, 13, 1.6f); }
            movers.Add(new Mover { name = "Drill", at = V3(c.x, 0.2f, c.y), axis = Vector3.up, speed = 130, turn = Alone(() => { g.Use(Mat.Solid).Cyl(Vector3.zero, V3(0, T, 0), 0.32f, 8, MoGrey); const int n = 72; for (int k = 0; k < n; k++) { float a = k * 30 * Mathf.Deg2Rad, b = a + 30 * Mathf.Deg2Rad, y = k * 0.075f, y2 = y + 0.075f; Vector3 A(float t, float q, float yy) => V3(Mathf.Cos(t) * q, yy, Mathf.Sin(t) * q); foreach (float s in new[] { 1f, -1f }) g.Quad(A(a, 0.3f, y), A(b, 0.3f, y2), A(b, 1.25f, y2), A(a, 1.25f, y), Vector3.up * s, MoGrey, MoOrange); } }) });
            {   // belt, heap of cheese and one good piece of it
                var e = c + V2(16, 6); float yaw = Yaw(e - c); At(c, yaw, Mat.Solid, 0); g.Push(V3(0, 4.7f, 10.5f), new Vector3(8, 0, 0)); g.Box(Vector3.zero, V3(1.7f, 0.35f, 10.5f), MoDark, 0); foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * 0.9f, 0.25f, 0), V3(0.14f, 0.5f, 10.5f), MoOrange, 0); for (int k = 0; k < 5; k++) g.Box(V3(r.F(-0.3f, 0.3f), 0.42f, -4.2f + k * 2), V3(0.8f, 0.6f, 0.8f), C("#d8a83a"), 0); g.Pop(); foreach (float z in new[] { 8f, 13.5f }) foreach (float s in new[] { -0.8f, 0.8f }) g.Bar(V3(s * 1.5f, 0, z), V3(s, 4.6f, z), 0.18f, MoGrey); MoTall(new[] { Off(c, yaw, -1.3f, 5), Off(c, yaw, 1.3f, 5), Off(c, yaw, 1.3f, 14), Off(c, yaw, -1.3f, 14) }, 3);
                MoRock(Off(c, yaw, 0, 18.6f), 4.0f, 3.6f, 3.4f, yaw, r, true, C("#8a6420"), C("#e8bc4a")); foreach (var (x, z) in new[] { (5.5f, 17f), (-5.5f, 16.5f), (3, 24) }) MoRock(Off(c, yaw, x, z), 1.3f, 1.1f, 0.9f, x * 30, r, false, C("#8a6420"), C("#e8bc4a"));
                var w = V2(80, -17); if (Free(w, V2(4, 3), 255, 0.2f)) { At(w, 255, Mat.Solid); g.Soft(V3(0, 0.35f, 0), V3(4, 0.5f, 2.6f), MoGrey, 0.1f); g.Slab(new[] { V2(-1.8f, 0.6f), V2(1.8f, 0.6f), V2(1.8f, 2.0f), V2(-1.8f, 0.9f) }, 0, 2, C("#f0c040")); foreach (float s in new[] { -1f, 1f }) foreach (var (x, y, k) in new[] { (1.2f, 1.2f, 0.32f), (0.3f, 0.95f, 0.22f), (0.5f, 1.35f, 0.13f), (-0.7f, 0.9f, 0.16f) }) g.Cyl(V3(x, y, s * 1.0f), V3(x, y, s * 1.02f), k, 10, C("#a87818")); Light(w, "#ffd84a", 7, 1.1f); Block(w, V2(4, 2.6f), 255); }
            }
            MoSign(V2(76, -9), 270, "СИРУ ПОКИ НЕМА", "#ffd84a"); MoTank(V2(97, -17), 90, "#d8772e", "МАСЛО"); MoLamp(V2(84, 3), 270); MoLamp(V2(84, -13), 270);
        }

        static void MoRadar()
        {
            var r = new Rnd(661); var c = V2(-86, 68); MoTall(Oval(c, 6.2f, 6.2f, 24), 5); heights.Stamp(Oval(c, 1.6f, 1.6f, 8), 12); At(c, 145, Mat.Solid); g.Lathe(new[] { V2(6.2f, 0), V2(6.2f, 0.6f), V2(5.8f, 0.7f), V2(5.6f, 3.6f), V2(6.0f, 3.7f), V2(6.0f, 4.1f), V2(4.4f, 4.7f), V2(1.9f, 5.0f), V2(1.4f, 11.4f), V2(2.0f, 11.6f), V2(2.0f, 12.3f), V2(0, 12.3f) }, 24, MoWhite); g.Lathe(new[] { V2(5.74f, 1.9f), V2(5.70f, 2.9f) }, 24, E(MoWarm)); for (int k = 0; k < 16; k++) { var d = Dir(k * 22.5f); g.Push(V3(d.x * 5.72f, 2.4f, d.y * 5.72f), new Vector3(0, k * 22.5f, 0)); g.Box(Vector3.zero, V3(0.5f, 1.2f, 0.2f), MoGrey, 0); g.Pop(); Light(c + d * 7.5f, MoWarm, 6, 0.8f, d); }
            g.Soft(V3(0, 1.4f, 6.1f), V3(2.4f, 2.8f, 0.7f), MoOrange, 0.1f); g.Box(V3(0, 1.3f, 6.48f), V3(1.6f, 2.3f, 0.05f), E("#ffc880"), 0); g.Box(V3(0, 3.5f, 6.2f), V3(6.4f, 0.9f, 0.2f), C("#141a30"), 0); Text("АЛО ЗЕМЛЯ — ЦЕ МІСЯЦЬ", V3(0, 3.5f, 6.32f), Vector3.left, 6 * 0.727f / TextWidth("АЛО ЗЕМЛЯ — ЦЕ МІСЯЦЬ"), "#8ad8ff", 1.7f);
            movers.Add(new Mover { name = "Big dish", at = V3(c.x, K + 12.2f, c.y), axis = Vector3.up, speed = 7, turn = Alone(() => { g.Use(Mat.Solid); foreach (float s in new[] { -1f, 1f }) g.Bar(V3(s * 1.6f, 0, 0), V3(s * 1.6f, 3.2f, 0.4f), 0.5f, MoOrange); g.Cyl(V3(-1.9f, 2.9f, 0.3f), V3(1.9f, 2.9f, 0.3f), 0.45f, 10, MoDark, true, true); g.Soft(V3(0, 2.4f, -1.6f), V3(2.2f, 1.6f, 1.8f), MoGrey, 0.15f); g.Push(V3(0, 3.1f, 0.9f), new Vector3(52, 0, 0)); MoDishShape(9.5f, 28); g.Pop(); }) });
            foreach (var (x, z) in new[] { (-108f, 66f), (-100, 86), (-66, 54) }) { var p = V2(x, z); if (!Free(p, V2(3, 3), 0, 0.2f)) continue; At(p, 0, Mat.Solid); g.Lathe(new[] { V2(1.4f, 0), V2(1.3f, 0.5f), V2(0.4f, 0.7f), V2(0.3f, 2.2f) }, 10, MoGrey); g.Push(V3(0, 2.6f, 0), new Vector3(50, 0, 0)); MoDishShape(2.4f, 14); g.Pop(); MoTall(Oval(p, 1.5f, 1.5f, 10), 3.4f); }
            MoSign(V2(-64, 63), 120, "НЕ КРИЧАТИ В АНТЕНУ", "#8ad8ff"); MoRover(V2(-72, 80), 40, "#c3cbe0", true); foreach (float a in new[] { 100f, 215f, 290f }) MoLamp(c + Dir(a) * 11.6f, a + 180, "#8ad0ff", 1.4f);
        }

        static void MoCrystalField()
        {
            var r = new Rnd(671); string[] cols = { "#4ad8ff", "#a87aff", "#4ad8ff", "#ff6ad0" }; var c = V2(84, 66); MoSign(V2(65, 56), 235, "КРИСТАЛИ НЕ ЛИЗАТИ", "#c89aff"); foreach (var (x, z, h, k) in new[] { (84f, 68f, 8.5f, 0), (100, 62, 6.5f, 1), (72, 80, 6, 1), (96, 90, 7, 0), (62, 72, 5, 3), (108, 70, 5.5f, 3), (76, 54, 4.5f, 0) }) MoCrystals(V2(x, z), 2.4f + h * 0.12f, 8, h, cols[k], r);
            for (int i = 0; i < 60; i++) { var p = c + Dir(r.F(0, 360)) * Mathf.Sqrt(r.F()) * 32; if (p.magnitude < MoEdge(Yaw(p)) - 3 && (p - MoArena).magnitude > 40) MoCrystals(p, r.F(0.8f, 1.3f), r.I(4, 7), r.F(0.9f, 1.7f), cols[r.I(0, 4)], r); }
        }

        static void MoBossCrater()
        {
            var r = new Rnd(681); foreach (var (a, b) in new[] { (84f, 112f), (120, 150), (210, 240), (248, 276) }) MoBank(MoArena, 30.5f, a, b, 4.6f, 1.5f, r); foreach (var (a, h) in new[] { (30f, 6.5f), (60, 5), (300, 5), (330, 6.5f) }) MoCrystals(MoArena + Dir(a) * 26.5f, 2.6f, 8, h, "#ff4a4a", r);
            foreach (float s in new[] { -1f, 1f }) { MoLamp(V2(s * 7, 72), s * -90, "#ff7a4a", 1.6f); MoLamp(V2(s * 24, 84), s * -120, "#ff7a4a", 1.6f); } MoSign(V2(11.5f, 68), 200, "НЕ БУДИТИ КОМАНДОРА", "#ff6a5a", 0.5f); MoSign(V2(-11.5f, 68), 160, "ТИХА ГОДИНА", "#ff6a5a", 0.5f); for (int k = 0; k < 14; k++) MoBeacon(MoArena + Dir(k * 360f / 14 + 13) * 21.5f, "#ff4a3a");
        }

        static void MoOpen()
        {   // lamps along the tracks, craters, rims to leap over and stones
            var r = new Rnd(691); for (int i = 0; i < moWay.Count; i++) { var (p, yaw) = moWay[i]; float s = i % 2 == 0 ? 1 : -1; MoLamp(Off(p, yaw, s * 3.4f, 0), yaw - s * 90); }
            Vector2 Any(float inside) { while (true) { var p = V2(r.F(-140, 140), r.F(-140, 140)); if (p.magnitude < MoEdge(Yaw(p)) - inside && (p - MoArena).magnitude > 38 && !IsUp(p)) return p; } }
            for (int i = 0; i < 260; i++) MoPit(Any(10), r.F(3, i < 80 ? 9 : 5)); for (int i = 0; i < 120; i++) { var p = Any(12); float R = r.F(5, 11), a = r.F(0, 360); MoBank(p, R, a, a + r.F(70, 150), r.F(2.4f, 3.6f), r.F(0.9f, 1.5f), r); }
            for (int i = 0; i < 50; i++) { var p = Any(3); float d = MoEdge(Yaw(p)) - p.magnitude, R = r.F(1.6f, 3.2f); if (d < 16) MoRock(p, R, R * r.F(0.7f, 1), R * r.F(1.2f, 2), r.F(0, 360), r, true); } for (int i = 0; i < 230; i++) { float R = r.F(0.5f, 1.9f); MoRock(Any(3), R, R * r.F(0.65f, 1), R * r.F(0.5f, 0.8f), r.F(0, 360), r); }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Things of the Moon. Every prop draws itself and stamps its cells: low ones without Tall, she leaps over them.
    public static partial class CityGenerator
    {
        static void MoTall(Vector2[] p, float y) { StampPoly(p, CityMap.Blocked | CityMap.Tall); heights.Stamp(p, y); }
        static bool MoRock(Vector2 p, float rx, float rz, float h, float yaw, Rnd r, bool tall = false, Color? lo = null, Color? hi = null)
        {
            if (!Free(p, V2(rx, rz) * 1.9f, yaw, 0.2f)) return false; At(p, yaw, Mat.Solid, 0); const int U = 8, V = 5; var q = new Vector3[U + 1, V]; float ph = r.F(0, 90); Color a = lo ?? MoRockLo, b = hi ?? MoRockHi;
            for (int k = 0; k < V; k++) { float e = Mathf.Lerp(-0.12f, 1, k / (V - 1f)) * Mathf.PI / 2, c = k == V - 1 ? 0 : Mathf.Pow(Mathf.Cos(e), tall ? 0.9f : 0.62f); for (int i = 0; i <= U; i++) { float t = i % U * Mathf.PI * 2 / U, w = 0.60f + 0.78f * Mathf.PerlinNoise(Mathf.Cos(t) * 1.9f + ph, Mathf.Sin(t) * 1.9f + k * 0.8f + ph); t += (Mathf.PerlinNoise(i % U * 1.7f + ph, k * 1.3f) - 0.5f) * 0.7f; q[i, k] = V3(Mathf.Cos(t) * c * rx * w, Mathf.Sin(e) * h * (0.72f + 0.56f * Mathf.PerlinNoise(ph + k + i % U * 0.6f * (V - 1 - k), ph)), Mathf.Sin(t) * c * rz * w); } }
            MoSkin(q, V3(0, h * 0.25f, 0), (_, n) => Color.Lerp(a, b, Mathf.Clamp01(n.y * 0.7f + 0.22f)), _ => Mat.Solid, 0.3f); var o = Oval(Vector2.zero, rx * 0.86f, rz * 0.86f, 10); for (int i = 0; i < o.Length; i++) o[i] = Off(p, yaw, o[i].x, o[i].y);
            if (tall) StampPoly(o, CityMap.Blocked | CityMap.Tall); else StampPoly(o, CityMap.Blocked); return true;
        }
        // Piece of a crater rim, low enough to leap over: a bank along an arc from yaw a0 to a1.
        static void MoBank(Vector2 c, float R, float a0, float a1, float w, float h, Rnd r)
        {
            float len = (a1 - a0) * Mathf.Deg2Rad * R; int U = Mathf.Max(5, Mathf.RoundToInt(len / 1.1f)); const int V = 8; for (int i = 0; i <= U; i++) { float y = Mathf.Lerp(a0, a1, i / (float)U); if (IsUp(c + Dir(y) * R) || !Free(c + Dir(y) * R, V2(1, w), y, 0.4f)) return; }
            var q = new Vector3[U + 1, V]; float ph = r.F(0, 90); for (int i = 0; i <= U; i++)
            {
                float t = i / (float)U, end = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.02f, 0.98f)), 0.45f), ww = w * (0.55f + 0.45f * end), top = h * end * (0.74f + 0.5f * Mathf.PerlinNoise(t * len * 0.35f + ph, ph)); var d = Dir(Mathf.Lerp(a0, a1, t));
                for (int k = 0; k < V; k++) { float s = k / (V - 1f), x = (s - 0.5f) * ww, bump = Mathf.Pow(Mathf.Sin(Mathf.PI * (s < 0.4f ? s / 0.8f : 0.5f + (s - 0.4f) / 1.2f)), 1.25f); var at = c + d * (R + x + (Mathf.PerlinNoise(t * len * 0.5f, k + ph) - 0.5f) * 0.4f); q[i, k] = V3(at.x, k == 0 || k == V - 1 ? -0.05f : top * bump * (0.86f + 0.28f * Mathf.PerlinNoise(t * len * 0.8f + ph, k * 0.9f)), at.y); }
                if (i > 0 && i < U) map.Stamp(c + d * R, V2(len / U + 0.5f, ww * 0.62f), Yaw(d), CityMap.Blocked);
            }
            MoSkin(q, null, (_, n) => Color.Lerp(MoRockLo, Mul(Dust, 1.12f), Mathf.Clamp01((n.y - 0.35f) * 1.7f)), _ => Mat.Solid, 0.55f);
        }
        // A drawn bowl: walkable, only light and shade (type 12 of the ground).
        static readonly List<(Vector2 c, float R)> moPits = new();
        static bool MoPit(Vector2 c, float R, bool check = true)
        {
            if (check) { foreach (var (o, q) in moPits) if ((o - c).magnitude < (q + R) * 1.62f) return false; if (IsUp(c) || !Free(c, V2(R, R) * 2.6f, 0, 0) || !Free(c, V2(R, R) * 2.6f, 45, 0)) return false; for (int k = 0; k < 12; k++) if (IsUp(c + Dir(k * 30) * R * 1.6f)) return false; } moPits.Add((c, R)); const int S = 28; const float F = 1.7f; g.World(Mat.Ground, V3(c.x, 0, c.y)); int v = g.V(V3(c.x, 0.008f, c.y), Vector3.up, Dust, new Vector4(12, 0, 0));
            for (int k = 0; k <= S; k++) { var d = Dir(k * 360f / S); g.V(V3(c.x + d.x * R * F, 0.008f, c.y + d.y * R * F), Vector3.up, Dust, new Vector4(12, d.x * F, d.y * F)); if (k > 0) g.T(v, v + k, v + k + 1); } return true;
        }

        static bool MoLamp(Vector2 p, float yaw, string col = MoWarm, float k = 1.7f)
        {   // mast on three legs, the head looks along +z
            if (!Free(p, V2(0.5f, 0.5f), yaw, 0.1f)) return false; At(p, yaw); for (int i = 0; i < 3; i++) { var d = Dir(i * 120 + 60); g.Bar(V3(d.x * 0.62f, 0, d.y * 0.62f), V3(0, 1.0f, 0), 0.09f, MoDark); }
            g.Cyl(V3(0, 0.5f, 0), V3(0, 4.7f, 0), 0.1f, 0.07f, 6, MoGrey, MoWhite); g.Box(V3(0, 1.5f, 0.12f), V3(0.3f, 0.5f, 0.2f), MoOrange); g.Tube(new[] { V3(0, 4.6f, 0), V3(0, 5.1f, 0.2f), V3(0, 5.2f, 0.75f) }, 0.06f, 5, MoWhite); g.Lathe(new[] { V2(0.46f, 4.98f), V2(0.40f, 5.1f), V2(0.12f, 5.3f), V2(0, 5.32f) }, 10, MoOrange, V3(0, 0, 0.95f)); g.Ball(V3(0, 4.98f, 0.95f), V3(0.36f, 0.14f, 0.36f), E(col), E(col), 9, 4);
            g.Use(Mat.Glow).Halo(V3(0, 4.92f, 0.95f), 1.9f, Hex(col, 1), 0.55f); g.Cone(V3(0, 4.9f, 0.95f), V3(0, 0.1f, 1.1f), 0.3f, 2.8f, Hex(col, 1), 0.075f); g.Use(Mat.Far).Bar(Vector3.zero, V3(0, 5, 0), 0.16f, MoGrey); g.Box(V3(0, 5, 0.9f), V3(0.6f, 0.25f, 0.6f), E(col), 0); Light(Off(p, yaw, 0, 1.1f), col, 12.5f, k); Block1(p); return true;
        }
        static void MoBeacon(Vector2 p, string col = "#ff6a3a") { if (!Free(p, V2(0.3f, 0.3f), 0, 0.05f)) return; At(p, 0, Mat.Small); g.Lathe(new[] { V2(0.3f, 0), V2(0.26f, 0.16f), V2(0.13f, 0.24f), V2(0.11f, 0.6f) }, 7, MoDark); g.Ball(V3(0, 0.7f, 0), Vector3.one * 0.17f, E(col), E(col), 7, 5); g.Use(Mat.Glow).Halo(V3(0, 0.7f, 0), 0.9f, Hex(col, 1), 0.45f); Light(p, col, 4.5f, 0.8f); Block1(p); }
        static void MoSign(Vector2 p, float yaw, string word, string col = MoWarm, float h = 0.44f)
        {   // board on two legs, read from both sides
            float w = TextWidth(word) * h / 0.727f + 0.7f; if (!Free(p, V2(w, 0.4f), yaw, 0)) { Debug.Log("NIGHT no room for the sign " + word); return; } At(p, yaw); foreach (float s in new[] { -1f, 1f }) { g.Bar(V3(s * w * 0.36f, 0, 0), V3(s * w * 0.36f, 1.5f, 0), 0.12f, MoGrey); g.Box(V3(s * (w / 2 + 0.05f), 1.8f, 0), V3(0.14f, h + 0.66f, 0.24f), MoOrange, 0); } g.Soft(V3(0, 1.8f, 0), V3(w, h + 0.5f, 0.16f), C("#141a30"), 0.05f); g.Box(V3(0, 1.8f + h / 2 + 0.29f, 0), V3(w, 0.06f, 0.2f), Mul(E(col), 0.9f), 0);
            Text(word, V3(0, 1.8f, 0.11f), Vector3.left, h, col, 1.6f); Text(word, V3(0, 1.8f, -0.11f), Vector3.right, h, col, 1.6f); g.SoftQuad(V3(0, 1.8f, 0.2f), V3(w * 0.6f, 0, 0), V3(0, h * 1.6f, 0), Hex(col, 1), 0.10f); g.Use(Mat.Far).Box(V3(0, 1.8f, 0), V3(w, h + 0.5f, 0.16f), Mul(E(col), 0.35f), 0); Light(Off(p, yaw, 0, 0.8f), col, 5, 0.9f); Light(Off(p, yaw, 0, -0.8f), col, 5, 0.9f); Block(p, V2(w, 0.5f), yaw);
        }
        static void MoCrates(Vector2 p, float yaw, int n, Rnd r)
        {   // parcels: she could not leave them behind
            if (!Free(p, V2(2.2f, 1.6f), yaw, 0.1f)) return; At(p, yaw); for (int i = 0; i < n; i++) { float s = r.F(0.6f, 0.85f), y = i < 3 ? s / 2 : 1.0f; g.Push(V3(i < 3 ? -0.75f + i * 0.75f : -0.2f + (i - 3) * 0.6f, y, r.F(-0.2f, 0.2f)), new Vector3(0, r.F(-14, 14), 0)); Color c = C(r.Pick("#b07a48", "#a06a3c", "#c08a55")); g.Box(Vector3.zero, V3(s, s, s), c); g.Box(Vector3.zero, V3(s * 0.2f, s + 0.02f, s + 0.02f), C("#e6c98a"), 0); g.Pop(); } g.Use(Mat.Far).Box(V3(0, 0.5f, 0), V3(1.9f, 0.9f, 0.7f), C("#a06a3c")); Block(p, V2(2.1f, 1.0f), yaw);
        }
        static void MoRover(Vector2 p, float yaw, string col, bool cab)
        {
            if (!Free(p, V2(2.6f, 4.0f), yaw, 0.05f)) return; At(p, yaw); Color c = S(col), rub = C("#23273a"); foreach (float s in new[] { -1f, 1f }) { for (int k = -1; k <= 1; k++) { g.Cyl(V3(s * 0.88f, 0.46f, k * 1.3f), V3(s * 1.26f, 0.46f, k * 1.3f), 0.46f, 10, rub, true, true); g.Cyl(V3(s * 1.24f, 0.46f, k * 1.3f), V3(s * 1.30f, 0.46f, k * 1.3f), 0.2f, 7, MoOrange); } g.Bar(V3(s * 0.95f, 0.72f, -1.4f), V3(s * 0.95f, 0.72f, 1.4f), 0.14f, MoGrey); g.Soft(V3(s * 1.05f, 1.0f, 0), V3(0.5f, 0.1f, 3.5f), c, 0.05f); }
            g.Soft(V3(0, 0.82f, 0), V3(1.6f, 0.4f, 3.7f), c, 0.1f); g.Box(V3(0, 0.84f, 1.87f), V3(1.3f, 0.2f, 0.06f), MoDark, 0); foreach (float s in new[] { -0.5f, 0.5f }) g.Box(V3(s, 0.86f, 1.9f), V3(0.3f, 0.15f, 0.06f), E("#fff0c8"), 0);
            if (cab) { g.Ball(V3(0, 1.0f, 0.75f), V3(0.85f, 1.05f, 0.95f), S("#4a7ab0"), S("#223a68"), 12, 5, 0); g.Tube(new[] { V3(-0.87f, 1.0f, 0.75f), V3(-0.62f, 1.75f, 0.75f), V3(0, 2.08f, 0.75f), V3(0.62f, 1.75f, 0.75f), V3(0.87f, 1.0f, 0.75f) }, 0.06f, 4, MoWhite); }
            else { foreach (float s in new[] { -0.42f, 0.42f }) { g.Soft(V3(s, 1.15f, 0.35f), V3(0.6f, 0.16f, 0.6f), MoDark, 0.05f); g.Soft(V3(s, 1.5f, 0.05f), V3(0.6f, 0.7f, 0.14f), MoDark, 0.05f); } g.Bar(V3(-0.42f, 1.05f, 1.1f), V3(-0.42f, 1.45f, 0.95f), 0.06f, MoGrey); g.Soft(V3(-0.42f, 1.48f, 0.93f), V3(0.42f, 0.07f, 0.12f), MoDark, 0.03f); }
            g.Soft(V3(0, 1.4f, -1.1f), V3(1.25f, 0.85f, 1.1f), MoOrange, 0.08f); g.Box(V3(0, 1.4f, -1.67f), V3(0.8f, 0.4f, 0.03f), C("#f0d9a8"), 0); g.Bar(V3(0.7f, 1.0f, -0.4f), V3(0.7f, 2.6f, -0.4f), 0.05f, MoWhite); g.Ball(V3(0.7f, 2.65f, -0.4f), Vector3.one * 0.09f, E("#ff5a3a"), E("#ff5a3a"), 6, 4);
            g.Use(Mat.Glow).Halo(V3(0, 0.9f, 2.05f), 1.2f, Hex("#ffe2a8", 1), 0.4f); g.Use(Mat.Far).Box(V3(0, 0.9f, 0), V3(2.4f, 0.8f, 3.7f), c); Light(Off(p, yaw, 0, 3), "#ffe2a8", 5.5f, 0.9f, Dir(yaw)); Block(p, V2(2.5f, 3.8f), yaw);
        }
        static void MoSolar(Vector2 p, float yaw)
        {
            if (!Free(p, V2(6.2f, 2.0f), yaw, 0.1f)) return; At(p, yaw, Mat.Solid); foreach (float s in new[] { -2f, 2f }) { g.Bar(V3(s, 0, -0.2f), V3(s, 0.85f, 0), 0.14f, MoGrey); g.Box(V3(s, 0.06f, 0), V3(0.7f, 0.12f, 1.2f), MoDark); }
            g.Push(V3(0, 0.95f, 0), new Vector3(24, 0, 0)); g.Box(Vector3.zero, V3(6, 0.1f, 2.0f), MoWhite, 0); g.Box(V3(0, 0.06f, 0), V3(5.8f, 0.03f, 1.82f), S("#1d3f86"), 1); for (int k = 1; k < 6; k++) g.Box(V3(-2.9f + k * 5.8f / 6, 0.08f, 0), V3(0.05f, 0.02f, 1.82f), C("#8fa8d8"), 1); g.Box(V3(0, 0.08f, 0), V3(5.8f, 0.02f, 0.05f), C("#8fa8d8"), 1); g.Pop(); Block(p, V2(6, 1.6f), yaw);
        }
        static void MoCrystals(Vector2 p, float R, int n, float h, string col, Rnd r)
        {   // five-sided spikes, dark at the foot and glowing at the tip
            if (!Free(p, V2(R, R) * 1.7f, 0, 0.1f)) return; At(p, r.F(0, 360), Mat.Solid, 0); Color lo = Mul(C(col), 0.42f), hi = Hex(col, 0.17f); lo.a = 0.6f;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / Mathf.Max(1, n - 1) + r.F(-20, 20), q = i == 0 ? 0 : R * r.F(0.45f, 0.75f), H = i == 0 ? h : h * r.F(0.32f, 0.68f), w = H * r.F(0.13f, 0.17f) + 0.08f; var d = Dir(a); g.Push(V3(d.x * q, -0.2f, d.y * q), Quaternion.AngleAxis(i == 0 ? r.F(0, 9) : r.F(14, 34), V3(d.y, 0, -d.x)));
                Vector3 P(int j, float rr, float y) { float t = j * Mathf.PI * 0.4f; return V3(Mathf.Cos(t) * rr, y, Mathf.Sin(t) * rr); }
                for (int k = 0; k < 5; k++) { float side = k % 2 == 0 ? 1 : 0.8f; Color top = Mul(hi, side), mm = Mul(Color.Lerp(lo, hi, 0.55f), side); g.Panel(P(k, w * 0.8f, 0), P(k + 1, w * 0.8f, 0), P(k + 1, w, H * 0.72f), P(k, w, H * 0.72f), V3(0, H * 0.3f, 0), lo, mm); g.Panel(P(k, w, H * 0.72f), P(k + 1, w, H * 0.72f), V3(0, H, 0), V3(0, H, 0), V3(0, H * 0.5f, 0), mm, top); }
                g.Pop();
            }
            g.Use(Mat.Glow).Halo(V3(0, h * 0.55f, 0), h * 1.05f + 0.8f, Hex(col, 1), 0.30f); Light(p, col, 4.5f + h * 2.2f, 1.5f); var o = Oval(p, R * 0.8f, R * 0.8f, 12); if (h > 2.4f) MoTall(o, h * 0.6f); else StampPoly(o, CityMap.Blocked);
        }
        static void MoDome(Vector2 p, float yaw, float r, float h, string word)
        {   // white dome on a ring of warm windows, the airlock looks along +z
            At(p, yaw, Mat.Solid); int seg = r > 9 ? 32 : 24; g.Lathe(new[] { V2(r + 0.7f, 0), V2(r + 0.7f, 0.5f), V2(r + 0.2f, 0.9f), V2(r, 0.9f), V2(r, 2.9f), V2(r + 0.35f, 3.0f), V2(r + 0.35f, 3.35f), V2(r - 0.1f, 3.5f) }, seg, MoGrey); g.Lathe(new[] { V2(r + 0.03f, 1.45f), V2(r + 0.03f, 2.45f) }, seg, E(MoWarm)); g.Lathe(new[] { V2(r + 0.72f, 0.18f), V2(r + 0.72f, 0.34f) }, seg, MoOrange);
            int ribs = Mathf.RoundToInt(r * 1.4f); for (int k = 0; k < ribs * 2; k++) { float a = (k + 0.5f) * 180f / ribs; var d = Dir(a); g.Push(V3(d.x * (r + 0.05f), 1.95f, d.y * (r + 0.05f)), new Vector3(0, a, 0)); g.Box(Vector3.zero, V3(0.35f, 1.2f, 0.22f), MoGrey, 0); g.Pop(); }
            g.Ball(V3(0, 3.4f, 0), V3(r, h, r), MoWhite, Mul(MoWhite, 0.62f), seg, 8, 0); for (int k = 0; k < 8; k++) { var d = Dir(k * 45); var l = new List<Vector3>(); for (int j = 0; j <= 8; j++) { float t = j / 8f * 1.36f, q = Mathf.Cos(t) * r * 1.004f; l.Add(V3(d.x * q, 3.4f + Mathf.Sin(t) * h * 1.004f, d.y * q)); } g.Tube(l, 0.13f, 4, k % 4 == 0 ? MoOrange : MoGrey); }
            for (int k = 0; k < 4; k++) { float ct = Mathf.Cos(0.62f), st = Mathf.Sin(0.62f); var d = Dir(k * 90 + 22.5f); var o = V3(d.x * ct * r, 3.4f + st * h, d.y * ct * r); var nn = V3(d.x * ct / r, st / h, d.y * ct / r).normalized; g.Cyl(o - nn * 0.3f, o + nn * 0.14f, r * 0.115f, 14, MoGrey); g.Cyl(o, o + nn * 0.18f, r * 0.085f, 14, E("#ffd08a")); }
            g.Lathe(new[] { V2(r * 0.24f, 3.3f + h * 0.95f), V2(r * 0.24f, 3.75f + h), V2(r * 0.15f, 3.95f + h), V2(0, 3.95f + h) }, 14, MoGrey);
            float z = r + 1.3f; g.Soft(V3(0, 1.5f, z), V3(3.8f, 3.0f, 3.2f), MoWhite, 0.25f); g.Soft(V3(0, 3.05f, z), V3(4.1f, 0.3f, 3.4f), MoOrange, 0.1f); g.Soft(V3(0, 1.3f, z + 1.58f), V3(2.3f, 2.5f, 0.14f), MoDark, 0.06f); foreach (float s in new[] { -0.52f, 0.52f }) { g.Soft(V3(s, 1.25f, z + 1.66f), V3(0.96f, 2.1f, 0.08f), MoGrey, 0.04f); g.Box(V3(s, 1.7f, z + 1.71f), V3(0.42f, 0.5f, 0.03f), E("#ffd9a0"), 0); }
            float th = Mathf.Min(0.42f, 3.6f * 0.727f / TextWidth(word)); g.Box(V3(0, 3.55f, z + 1.3f), V3(4.1f, 0.75f, 0.2f), C("#141a30"), 0); Text(word, V3(0, 3.55f, z + 1.44f), Vector3.left, th, MoWarm, 1.7f); g.SoftQuad(V3(0, 3.55f, z + 1.5f), V3(2.4f, 0, 0), V3(0, 0.9f, 0), Hex(MoWarm, 1), 0.12f); g.Halo(V3(0, 1.8f, z + 2), 3, Hex(MoWarm, 1), 0.22f); Light(Off(p, yaw, 0, z + 3), MoWarm, 10, 1.7f);
            MoTall(new[] { Off(p, yaw, -1.9f, r), Off(p, yaw, 1.9f, r), Off(p, yaw, 1.9f, z + 1.6f), Off(p, yaw, -1.9f, z + 1.6f) }, 3.2f); int nl = Mathf.RoundToInt(r); for (int k = 0; k < nl; k++) { var d = Dir(k * 360f / nl); Light(p + d * (r + 1.6f), MoWarm, 6.5f, 1.0f, d); } MoTall(Oval(p, r + 0.5f, r + 0.5f, 32), 3.4f); foreach (var (q, y) in new[] { (0.9f, 0.45f), (0.7f, 0.72f), (0.42f, 0.92f) }) heights.Stamp(Oval(p, r * q, r * q, 24), 3.4f + h * y);
        }
        static void MoPipe(Vector2 a, Vector2 b)
        {   // half buried passage between the domes, 1.4 m high: she leaps over it
            float L = (b - a).magnitude, yaw = Yaw(b - a); var c = (a + b) / 2; At(c, yaw, Mat.Solid); g.Cyl(V3(0, 0.1f, -L / 2), V3(0, 0.1f, L / 2), 1.25f, 16, MoWhite, false); int n = Mathf.RoundToInt(L / 2.6f);
            for (int i = 0; i <= n; i++) { float z = -L / 2 + L * i / n; g.Cyl(V3(0, 0.1f, z - 0.16f), V3(0, 0.1f, z + 0.16f), 1.36f, 16, i % 2 == 0 ? MoOrange : MoGrey, true, true); if (i < n) foreach (float s in new[] { -1f, 1f }) { g.Push(V3(s * 0.98f, 0.92f, z + L / n / 2), new Vector3(0, 0, s * -49)); g.Box(Vector3.zero, V3(0.08f, 0.4f, 0.9f), E(MoWarm), 0); g.Pop(); Light(Off(c, yaw, s * 1.9f, z + L / n / 2), MoWarm, 4.5f, 0.7f); } }
            Block(c, V2(2.5f, L), yaw);
        }
        static void MoTank(Vector2 p, float yaw, string col, string word)
        {   // lying barrel of air or fuel
            if (!Free(p, V2(2.2f, 5), yaw, 0.1f)) return; At(p, yaw); g.Cyl(V3(0, 1.05f, -1.9f), V3(0, 1.05f, 1.9f), 0.95f, 14, S(col)); foreach (float s in new[] { -1f, 1f }) { g.Push(V3(0, 1.05f, s * 1.9f), new Vector3(s * 90, 0, 0)); g.Ball(Vector3.zero, V3(0.95f, 0.5f, 0.95f), S(col), S(col), 14, 4, 0); g.Pop(); g.Box(V3(0, 0.25f, s * 1.2f), V3(1.7f, 0.5f, 0.3f), MoDark); g.Cyl(V3(0, 1.05f, s * 1.1f - 0.08f), V3(0, 1.05f, s * 1.1f + 0.08f), 0.99f, 14, MoWhite, true, true); } foreach (float s in new[] { -1f, 1f }) Text(word, V3(s * 0.99f, 1.1f, 0), V3(0, 0, s), 0.42f, "#fff0d0", 0.9f);
            g.Use(Mat.Far).Box(V3(0, 1.05f, 0), V3(1.7f, 1.7f, 4.4f), S(col)); Block(p, V2(1.9f, 4.6f), yaw);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Night.City
{
    // Things of the future city: lamps, machines, stalls, drones, hover cars. Every prop draws itself and stamps its cells.
    public static partial class CityGenerator
    {
        static readonly Color CyInk = C("#0f1226"), CySteel = S("#7c88b0"), CyDark = C("#262c4c"), CyWhite = C("#c8d2ee");

        static bool CyLamp(Vector2 p, float yaw, string col = null, float k = 1.25f)
        {   // mast with a bent light bar, the arm looks along +z
            col ??= CyZone(p).lamp; if (!Free(p, V2(0.3f, 0.3f), yaw, 0.1f)) return false; At(p, yaw); g.Box(V3(0, 0.3f, 0), V3(0.5f, 0.6f, 0.5f), CyDark); g.Box(V3(0, 3.2f, 0), V3(0.18f, 6.4f, 0.24f), CySteel, 0); g.Bar(V3(0, 6.3f, 0), V3(0, 6.9f, 1.9f), 0.16f, CySteel); g.Bar(V3(0, 6.2f, 0.35f), V3(0, 6.76f, 1.85f), 0.12f, E(col)); g.Box(V3(0, 1.6f, 0.14f), V3(0.06f, 1.6f, 0.03f), Mul(E(col), 0.9f), 0);
            g.Use(Mat.Glow).Halo(V3(0, 6.5f, 1.3f), 1.8f, Hex(col, 1), 0.5f); g.Cone(V3(0, 6.4f, 1.3f), V3(0, 0.1f, 1.5f), 0.3f, 2.6f, Hex(col, 1), 0.07f); g.Use(Mat.Far).Box(V3(0, 3.2f, 0), V3(0.2f, 6.4f, 0.24f), CySteel, 3); g.Bar(V3(0, 6.3f, 0.2f), V3(0, 6.85f, 1.9f), 0.18f, E(col)); Light(Off(p, yaw, 0, 1.4f), col, 11.5f, k); Block1(p); return true;
        }
        static void CyLamps(Vector2 a, Vector2 b, float yaw, float step = 17) { float L = (b - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(L / step)); for (int i = 0; i <= n; i++) CyLamp(Vector2.Lerp(a, b, i / (float)n), yaw); }
        static void CyBollard(Vector2 p, string col) { if (!Free(p, V2(0.3f, 0.3f), 0, 0.05f)) return; At(p, 0, Mat.Small); g.Cyl(Vector3.zero, V3(0, 0.75f, 0), 0.16f, 6, CyDark); g.Cyl(V3(0, 0.75f, 0), V3(0, 0.9f, 0), 0.17f, 6, E(col)); Light(p, col, 3.5f, 0.6f); Block1(p); }

        static readonly (string, string)[] CyDrinks = { ("ОЛИВА", "#ffb04a"), ("ЕНЕРГІЯ", "#38e0ff"), ("СУП", "#ff7a4a"), ("ШУРУПИ", "#b08aff"), ("НАСТРІЙ", "#ff5ab8"), ("ПОВІТРЯ", "#5affc0") };
        static void CyVend(Vector2 p, float yaw, int kind)
        {
            if (!Free(p, V2(1.3f, 1), yaw, 0)) return; var (w, col) = CyDrinks[kind % CyDrinks.Length]; At(p, yaw); Color c = Mul(C(col), 0.42f); g.Box(V3(0, 1.1f, 0), V3(1.25f, 2.2f, 0.9f), c); g.Box(V3(-0.14f, 1.15f, 0.46f), V3(0.82f, 1.4f, 0.04f), Mul(E(col), 0.35f), 0); for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) g.Box(V3(-0.4f + i * 0.26f, 0.72f + j * 0.44f, 0.5f), V3(0.15f, 0.27f, 0.05f), E(CyLight[(i + j * 2 + kind) % 5]), 0);
            g.Box(V3(0.44f, 1.25f, 0.47f), V3(0.2f, 0.5f, 0.05f), E("#d8f4ff"), 0); g.Box(V3(-0.14f, 0.26f, 0.47f), V3(0.8f, 0.24f, 0.04f), CyInk, 0); g.Box(V3(0, 2.4f, 0.1f), V3(1.3f, 0.42f, 0.75f), CyInk, 0); Text(w, V3(0, 2.4f, 0.5f), Vector3.left, Mathf.Min(0.28f, 1.12f * 0.727f / TextWidth(w)), col, 1.7f); g.SoftQuad(V3(0, 1.3f, 0.6f), V3(0.9f, 0, 0), V3(0, 1.3f, 0), Hex(col, 1), 0.18f);
            g.Use(Mat.Far).Box(V3(0, 1.3f, 0), V3(1.25f, 2.6f, 0.9f), Mul(E(col), 0.3f)); Light(Off(p, yaw, 0, 1), col, 5, 1.0f); Block(p, V2(1.25f, 0.9f), yaw);
        }
        static void CyVendRow(Vector2 p, float yaw, int n, int kind) { for (int i = 0; i < n; i++) CyVend(Off(p, yaw, (i - (n - 1) / 2f) * 1.32f, 0), yaw, kind + i); }

        static void CyStall(Vector2 p, float yaw, string word, string col, Rnd r)
        {   // noodle counter: short cloths, pots with steam, a light bar round the roof
            if (!Free(p, V2(4.4f, 3.6f), yaw, 0.1f)) return; At(p, yaw); Color c = Mul(C(col), 0.45f); g.Box(V3(0, 0.55f, 0.75f), V3(4, 1.1f, 0.6f), c); g.Box(V3(0, 1.14f, 0.85f), V3(4.2f, 0.09f, 0.9f), CyWhite, 0); g.Box(V3(0, 1.5f, -1.1f), V3(4, 3, 0.25f), CyDark); g.Box(V3(0, 1.75f, -0.95f), V3(3.5f, 1.5f, 0.05f), Mul(E(col), 0.42f), 0); foreach (float x in new[] { -1.9f, 1.9f }) g.Box(V3(x, 1.5f, -0.2f), V3(0.18f, 3, 1.9f), CyDark);
            g.Box(V3(0, 2.0f, -1.26f), V3(3.4f, 1.0f, 0.08f), CyInk, 0); Text(word, V3(0, 2.0f, -1.32f), Vector3.right, Mathf.Min(0.42f, 3.1f * 0.727f / TextWidth(word)), col, 1.5f); g.Use(Mat.Prop); foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * 2.01f, 1.9f, -0.2f), V3(0.05f, 0.12f, 1.7f), E(col), 0); Light(Off(p, yaw, 0, -2.2f), col, 5, 0.8f); // back wall is seen from the street
            for (int k = 0; k < 9; k++) g.Box(V3(-1.55f + k * 0.39f, 1.35f + (k % 3) * 0.42f, -0.85f), V3(0.24f, 0.26f, 0.16f), C(r.Pick("#d8c8a8", "#ff8a5a", "#5ac8d8", "#d86a9a")), 0); foreach (float x in new[] { -1.1f, 0.2f }) { g.Lathe(new[] { V2(0.24f, 1.18f), V2(0.32f, 1.5f), V2(0.28f, 1.5f), V2(0.05f, 1.42f) }, 9, CySteel, V3(x, 0, 0.7f)); g.Use(Mat.Glow).Cone(V3(x, 2.6f, 0.7f), V3(x, 1.45f, 0.7f), 0.5f, 0.2f, Hex("#c8d8ff", 1), 0.12f); g.Use(Mat.Prop); }
            for (int k = 0; k < 7; k++) if (k != 3) g.Box(V3(-1.62f + k * 0.54f, 2.52f, 1.1f), V3(0.48f, 0.55f, 0.03f), k % 2 == 0 ? c : Mul(CyWhite, 0.8f), 0); g.Box(V3(0, 3.05f, 0.05f), V3(4.7f, 0.2f, 3.0f), CyInk, 0); foreach (float z in new[] { -1.46f, 1.56f }) g.Box(V3(0, 3.05f, z), V3(4.7f, 0.08f, 0.05f), E(col), 0); g.Box(V3(0, 3.6f, 1.2f), V3(3.9f, 0.85f, 0.2f), CyInk, 0);
            Text(word, V3(0, 3.6f, 1.34f), Vector3.left, Mathf.Min(0.56f, 3.5f * 0.727f / TextWidth(word)), col, 1.8f); g.SoftQuad(V3(0, 3.6f, 1.4f), V3(2.6f, 0, 0), V3(0, 0.9f, 0), Hex(col, 1), 0.16f); g.SoftQuad(V3(0, 1.9f, 1.0f), V3(2.3f, 0, 0), V3(0, 1.1f, 0), Hex(col, 1), 0.10f); g.Use(Mat.Small); for (int k = 0; k < 3; k++) { float x = -1.2f + k * 1.2f; g.Cyl(V3(x, 0, 1.7f), V3(x, 0.62f, 1.7f), 0.06f, 5, CySteel); g.Cyl(V3(x, 0.62f, 1.7f), V3(x, 0.72f, 1.7f), 0.22f, 8, C(col)); }
            g.Use(Mat.Far).Box(V3(0, 1.5f, -0.1f), V3(4.2f, 3, 2.2f), c); g.Box(V3(0, 1.8f, 0.05f), V3(3.6f, 1.2f, 2.2f), Mul(E(col), 0.4f), 3); Light(Off(p, yaw, 0, 2), col, 8, 1.4f); Block(p, V2(4.2f, 2.6f), yaw); Block(Off(p, yaw, 0, 1.7f), V2(3, 0.5f), yaw);
        }

        static readonly string[] CyCarCols = { "#3a6ac0", "#a83a78", "#c8ccd8", "#2f8a94", "#c87a2a", "#5a48a8", "#2a2e48" };
        static void CyCar(Vector2 p, float yaw, string col, bool taxi = false)
        {   // hover car: a smooth drop on a cushion of light
            if (!Free(p, V2(2.1f, 4.7f), yaw, 0.1f)) return; At(p, yaw); Color b = S(col); var body = new List<Vector3[]>(); foreach (var (z, w, y0, y1) in new[] { (-2.3f, 0.72f, 0.62f, 1.02f), (-1.9f, 0.95f, 0.45f, 1.18f), (0.4f, 1.0f, 0.40f, 1.12f), (1.7f, 0.88f, 0.42f, 0.92f), (2.35f, 0.55f, 0.50f, 0.74f) }) body.Add(Geo.RRect(w, y0, y1, 0.24f, 0.18f, z, 2)); g.Loft(body, b);
            var top = new List<Vector3[]>(); foreach (var (z, w, y1) in new[] { (-1.75f, 0.55f, 1.2f), (-0.9f, 0.76f, 1.62f), (0.2f, 0.74f, 1.60f), (1.35f, 0.52f, 1.02f) }) top.Add(Geo.RRect(w, 0.95f, y1, 0.24f, 0.05f, z, 2)); g.Loft(top, S("#141c3c")); g.Box(V3(0, 1.62f, -0.4f), V3(1.0f, 0.06f, 1.2f), b, 0);
            string under = taxi ? "#ffc04a" : "#38d8ff"; foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 0.96f, 0.62f, -0.2f), V3(0.09f, 0.07f, 3.0f), E(under), 0); g.Box(V3(s * 0.5f, 0.72f, 2.2f), V3(0.42f, 0.07f, 0.1f), E("#e8f8ff"), 0); g.Box(V3(s * 0.45f, 0.86f, -2.3f), V3(0.5f, 0.07f, 0.06f), E("#ff3a5a"), 0); g.Box(V3(s * 0.62f, 0.32f, -1.2f), V3(0.42f, 0.2f, 0.9f), CyDark, 0); g.Box(V3(s * 0.55f, 0.32f, 1.1f), V3(0.36f, 0.2f, 0.8f), CyDark, 0); }
            if (taxi) { g.Box(V3(0, 1.85f, -0.4f), V3(1.1f, 0.34f, 0.3f), CyInk, 0); foreach (float s in new[] { 1f, -1f }) Text("ТАКСІ", V3(0, 1.85f, -0.4f + s * 0.17f), Vector3.left * s, 0.2f, "#ffc04a", 1.6f); } g.Use(Mat.Glow).SoftQuad(V3(0, 0.2f, 0), V3(1.7f, 0, 0), V3(0, 0, 3.0f), Hex(under, 1), 0.3f); g.Use(Mat.Far).Box(V3(0, 0.85f, 0), V3(1.8f, 0.7f, 4.4f), b); Light(p, under, 4.5f, 0.55f); Block(p, V2(2.0f, 4.5f), yaw);
        }
        static void CyDrone(Vector3 c, string col, float s = 1)
        {
            g.Push(c, default, s); g.Box(Vector3.zero, V3(0.5f, 0.24f, 0.62f), CyWhite, 0); g.Box(V3(0, 0.02f, 0.32f), V3(0.3f, 0.12f, 0.04f), E(col), 0); g.Box(V3(0, -0.24f, 0), V3(0.36f, 0.24f, 0.36f), C("#b07a48"), 2); foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) { g.Bar(V3(x * 0.2f, 0.05f, z * 0.2f), V3(x * 0.6f, 0.12f, z * 0.6f), 0.07f, CyDark); g.Disc(V3(x * 0.6f, 0.17f, z * 0.6f), Vector3.up, 0.3f, 6, C("#4a5684")); } g.Pop();
        }
        static void CyRack(Vector2 p, float yaw, float len, string col, Rnd r)
        {   // shelves with sleeping drones
            if (!Free(p, V2(len + 0.4f, 1.8f), yaw, 0.1f)) return; At(p, yaw); int n = Mathf.RoundToInt(len / 1.7f); for (int i = 0; i <= n; i++) foreach (float z in new[] { -0.75f, 0.75f }) g.Box(V3(-len / 2 + i * len / n, 1.9f, z), V3(0.12f, 3.8f, 0.12f), C("#c87a2a"), 3); for (int j = 0; j < 3; j++) { float y = 0.35f + j * 1.2f; g.Box(V3(0, y, 0), V3(len, 0.1f, 1.6f), CyDark, 0); g.Box(V3(0, y, 0.82f), V3(len, 0.06f, 0.04f), Mul(E(col), 0.8f), 0); for (int i = 0; i < n; i++) if (r.P(0.72f)) CyDrone(V3(-len / 2 + (i + 0.5f) * len / n, y + 0.42f, 0), r.P(0.7f) ? "#5affa0" : "#ff5a5a"); }
            g.Box(V3(0, 3.8f, 0), V3(len + 0.1f, 0.12f, 1.7f), CyDark, 0); g.Use(Mat.Far).Box(V3(0, 1.9f, 0), V3(len, 3.8f, 1.5f), Mul(CyDark, 1.3f)); Light(Off(p, yaw, 0, 1.6f), col, 8, 0.9f); Light(Off(p, yaw, 0, -1.6f), col, 8, 0.9f); Block(p, V2(len + 0.2f, 1.7f), yaw, true);
        }
        static void CyBox(Vector2 p, float yaw, string col, string word, int high = 1)
        {   // freight container
            if (!Free(p, V2(2.6f, 6.2f), yaw, 0.1f)) return; At(p, yaw); for (int k = 0; k < high; k++) { Color c = Mul(C(col), k == 0 ? 0.75f : 0.55f); float y = 1.3f + k * 2.55f; g.Box(V3(0, y, 0), V3(2.4f, 2.5f, 6), c); for (int i = 0; i < 8; i++) foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * 1.22f, y, -2.6f + i * 0.74f), V3(0.08f, 2.2f, 0.3f), Mul(c, 0.75f), 3); g.Box(V3(0, y, 3.02f), V3(0.08f, 2.3f, 0.05f), CyInk, 0); foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * 0.55f, y, 3.04f), V3(0.07f, 2.1f, 0.08f), CySteel, 0); Text(word, V3(s * 1.28f, y + 0.2f, 0), V3(0, 0, s), 0.7f, "#e8f0ff", 0.6f); g.Use(Mat.Prop); } }
            g.Use(Mat.Far).Box(V3(0, 1.3f * high, 0), V3(2.4f, 2.5f * high, 6), Mul(C(col), 0.7f)); Block(p, V2(2.5f, 6.1f), yaw, true);
        }
        static void CyServer(Vector2 p, float yaw, string col, Rnd r)
        {   // cabinet of the data centre
            if (!Free(p, V2(3.4f, 1.3f), yaw, 0.1f)) return; At(p, yaw); g.Box(V3(0, 1.45f, 0), V3(3.3f, 2.9f, 1.2f), CyDark); g.Box(V3(0, 2.95f, 0), V3(3.5f, 0.14f, 1.4f), CySteel, 0); foreach (float s in new[] { 1f, -1f }) for (int i = 0; i < 3; i++) { g.Box(V3(-1.06f + i * 1.06f, 1.45f, s * 0.61f), V3(0.92f, 2.5f, 0.04f), CyInk, 0); for (int j = 0; j < 7; j++) g.Box(V3(-1.06f + i * 1.06f + r.F(-0.12f, 0.12f), 0.45f + j * 0.33f, s * 0.64f), V3(r.F(0.2f, 0.62f), 0.07f, 0.03f), E(r.P(0.75f) ? col : r.Pick("#ff4fb8", "#ffc04a", "#5affa0")), 0); }
            g.Use(Mat.Glow).SoftQuad(V3(0, 1.5f, 0.8f), V3(2.2f, 0, 0), V3(0, 1.8f, 0), Hex(col, 1), 0.10f); g.Use(Mat.Far).Box(V3(0, 1.45f, 0), V3(3.3f, 2.9f, 1.2f), Mul(CyDark, 1.4f)); Light(Off(p, yaw, 0, 1.3f), col, 6, 0.9f); Light(Off(p, yaw, 0, -1.3f), col, 6, 0.9f); Block(p, V2(3.3f, 1.2f), yaw, true);
        }
        static void CyHolo(Vector2 p, float yaw, string big, string small, string col, float y = 5.6f, float w = 6)
        {   // advert of light over a projector, read from both sides
            if (!Free(p, V2(1.4f, 1.4f), yaw, 0.1f)) return; At(p, yaw, Mat.Solid); g.Lathe(new[] { V2(0.8f, 0), V2(0.8f, 0.3f), V2(0.55f, 0.5f), V2(0.45f, 1.1f), V2(0.6f, 1.2f), V2(0.6f, 1.3f), V2(0.4f, 1.3f) }, 10, CyDark); g.Disc(V3(0, 1.25f, 0), Vector3.up, 0.42f, 10, E(col)); g.Use(Mat.Glow).Cone(V3(0, y, 0), V3(0, 1.3f, 0), w * 0.42f, 0.35f, Hex(col, 1), 0.16f); float h = w * 0.5f; g.SoftQuad(V3(0, y, 0), V3(w * 0.62f, 0, 0), V3(0, h * 0.75f, 0), Hex(col, 1), 0.20f); for (int k = 0; k <= 8; k++) g.SoftQuad(V3(0, y - h / 2 + k * h / 8, 0), V3(w * 0.52f, 0, 0), V3(0, 0.05f, 0), Hex(col, 1), 0.35f);
            foreach (float s in new[] { 1f, -1f }) { if (s < 0) continue; Text(big, V3(0, y + h * 0.16f, 0.05f), Vector3.left, Mathf.Min(h * 0.36f, w * 0.727f / TextWidth(big)), col, 1.6f); Text(small, V3(0, y - h * 0.26f, 0.05f), Vector3.left, Mathf.Min(h * 0.15f, w * 0.727f / TextWidth(small)), "#e8f4ff", 1.2f); }
            Light(p, col, 9, 1.1f); Block(p, V2(1.4f, 1.4f), yaw);
        }
        static void CyPlanter(Vector2 p, int pal, Rnd r, string col)
        {   // white tub with a light rim and a tree
            if (!Free(p, V2(2.6f, 2.6f), 0, 0.1f)) return; At(p, 0, Mat.Prop); g.Lathe(new[] { V2(1.0f, 0), V2(1.3f, 0.65f), V2(1.3f, 0.75f), V2(1.05f, 0.75f), V2(1.05f, 0.6f), V2(0, 0.6f) }, 10, C("#8a94b8")); g.Lathe(new[] { V2(1.12f, 0.16f), V2(1.18f, 0.3f) }, 10, E(col)); g.Push(V3(0, 0.5f, 0)); Tree(p, pal, 0.85f, r, false); map.StampDisc(p, 1.35f, CityMap.Blocked); Light(p, col, 5, 0.6f);
        }
        static void CyPipes(Vector3 a, Vector3 b, string col)
        {   // thick pipes over a street
            Vector3 d = (b - a).normalized, s = Vector3.Cross(Vector3.up, d); g.World(Mat.Solid, (a + b) / 2); int i = 0; foreach (var (o, y, r, c) in new[] { (-0.7f, 0f, 0.45f, "#5a5f94"), (0.45f, 0.1f, 0.32f, "#8a5a94"), (0, 0.8f, 0.24f, "#4a86a0") }) { g.Cyl(a + s * o + Vector3.up * y, b + s * o + Vector3.up * y, r, 9, S(c), false); for (float t = 1.5f + i++; t < (b - a).magnitude; t += 4.2f) g.Cyl(a + d * t + s * o + Vector3.up * y, a + d * (t + 0.3f) + s * o + Vector3.up * y, r + 0.09f, 9, t % 2 < 1 ? E(col) : CyDark, false); }
        }
        static void CyBeam(Vector2 a, Vector2 b, float w, Color c, float type = 5, float y = K + 0.03f) => Strip(a, b, w, y, c, type);
        static void CyCircle(Vector2 c, float r, float w, Color col, float type = 10, float y = K + 0.03f, int n = 48) { var o = Oval(c, r, r, n); for (int k = 0; k < n; k++) CyBeam(o[k], o[(k + 1) % n], w, col, type, y); }
    }
}

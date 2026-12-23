using UnityEngine;

namespace Night.City
{
    // Door of level 3 in the front of the headquarters: corporate steel that an old amusement park grows through.
    public static partial class CityGenerator
    {
        static void CyDoorWall(Vector2 a, Vector2 b, Color w)
        {   // front of the hall, 20 panes wide, with a hole of 2 panes and 11 m for the door
            Vector2 l = V2(-3.4f, 120), h = V2(3.4f, 120); foreach (var (p, q, u0, u1) in new[] { (a, l, 0, 9), (h, b, 11, 20) }) { WallQ(p, q, 0, 5, u0, u1, 0, 1, 7.37f, 1, 3.4f, 5, 0.6f, 0, w); WallQ(p, q, 5, 17, u0, u1, 1, 5, 9.37f, 2, 3.4f, 3, 0.45f, 0, w); } WallQ(l, h, 11, 17, 9, 11, 3, 5, 9.37f, 2, 3.4f, 3, 0.45f, 0, w);
        }
        static readonly string[] PkBulbs = { "#ffc46a", "#ff5a3a", "#ffe6b0", "#a6ff4a" };
        static void CyDoorFrame()
        {
            Color st = C("#3a3468"), dk = C("#241f48"), re = C("#c0303e"), cr = C("#ead8b4"); g.Use(Mat.Solid); foreach (float x in new[] { -4.2f, 4.2f }) g.Box(V3(x, 5.5f, -3), V3(1.2f, 11, 6), dk); g.Box(V3(0, 10.4f, -3), V3(9.4f, 1.6f, 6), dk, 0); g.Box(V3(0, 5, -6), V3(9, 10, 0.3f), Mul(dk, 0.5f));
            foreach (float s in new[] { -1f, 1f })
            {
                g.Soft(V3(s * 3.75f, 4.7f, 0.25f), V3(1.3f, 9.4f, 1.1f), st, 0.08f); g.Bar(V3(s * 3.2f, 0.3f, 0.84f), V3(s * 3.2f, 9.2f, 0.84f), 0.1f, E("#ff4fc8")); g.Lathe(new[] { V2(0.62f, 0), V2(0.62f, 0.3f), V2(0.46f, 0.45f) }, 10, S("#c08a3a"), V3(s * 3.95f, 0, 1.05f));
                for (int k = 0; k < 10; k++) g.Cyl(V3(s * 3.95f, 0.4f + k * 0.9f, 1.05f), V3(s * 3.95f, 1.3f + k * 0.9f, 1.05f), 0.42f, 10, k % 2 == 0 ? re : cr, false); g.Ball(V3(s * 3.95f, 9.75f, 1.05f), Vector3.one * 0.55f, E("#ffc46a"), E("#ff8a3a"), 10, 6); g.Use(Mat.Glow).Halo(V3(s * 3.95f, 9.75f, 1.1f), 3.2f, Hex("#ffb04a", 1), 0.5f); g.Use(Mat.Solid);
            }
            g.Soft(V3(0, 10.0f, 0.3f), V3(8.2f, 1.7f, 1.3f), C("#1d1226"), 0.1f); for (int k = 0; k <= 16; k++) foreach (float y in new[] { 9.3f, 10.7f }) { string c = PkBulbs[k % 3]; bool on = (k * 7 + (int)y) % 5 != 0; g.Ball(V3(-3.4f + k * 0.425f, y, 1.0f), Vector3.one * 0.1f, on ? E(c) : C("#3a3440"), on ? E(c) : C("#3a3440"), 5, 3); }
            Text("ОСТАННІЙ КВИТОК", V3(0, 10.0f, 0.99f), Vector3.left, 0.52f, "#ffc46a", 1.9f); g.SoftQuad(V3(0, 10, 1.2f), V3(6, 0, 0), V3(0, 2, 0), Hex("#ff8a3a", 1), 0.2f); foreach (float s in new[] { -1f, 1f }) { Light(V2(s * 4, 116.6f), "#ffb04a", 11, 1.4f); Light(V2(s * 3, 111), "#ff5a3a", 10, 0.7f); }
        }
        static void CyDoorLeaf(int side)
        {   // hinge at the origin; together the two leaves show a big wheel over a striped fence
            float X(float x) => side * x; Color b = S("#201a3c"), rib = S("#6a628e"), gold = S("#d09a3a"); const float cy = 5.4f; g.Use(Mat.Solid).Box(V3(X(1.49f), 4.5f, 0), V3(2.96f, 8.9f, 0.22f), b, 0);
            foreach (float y in new[] { 0.12f, 2.35f, 8.8f }) g.Box(V3(X(1.49f), y, 0.15f), V3(2.96f, 0.2f, 0.16f), rib, 0); g.Box(V3(X(0.12f), 4.5f, 0.15f), V3(0.2f, 8.8f, 0.14f), rib, 0); for (int k = 0; k < 6; k++) g.Box(V3(X(0.45f + k * 0.47f), 1.22f, 0.15f), V3(0.45f, 2.0f, 0.1f), k % 2 == 0 ? C("#b02c3a") : C("#e2d0ac"), 0);
            Vector2 R(float r, float k) { float t = Mathf.PI * k / 12; return V2(X(3 - Mathf.Sin(t) * r), cy + Mathf.Cos(t) * r); } foreach (var (r, w, c) in new[] { (2.45f, 0.16f, E("#ffc46a")), (1.5f, 0.1f, E("#ff5a3a")) }) for (int k = 0; k < 12; k++) g.Slab(new[] { R(r, k), R(r, k + 1), R(r - w, k + 1), R(r - w, k) }, 0.22f, 0.12f, c);
            string[] cab = { "#ff5a3a", "#a6ff4a", "#ffc46a", "#ff4fc8", "#38d8ff" }; for (int k = 0; k < 5; k++) { var q = R(2.4f, 1.2f + k * 2.4f); g.Bar(V3(X(3), cy, 0.2f), V3(q.x, q.y, 0.2f), 0.08f, gold); g.Soft(V3(q.x, q.y - 0.22f, 0.3f), V3(0.44f, 0.4f, 0.16f), E(cab[k]), 0.05f); }
            for (int k = 0; k < 6; k++) g.Slab(new[] { R(0.42f, k * 2), R(0.42f, k * 2 + 2), V2(X(3), cy) }, 0.3f, 0.12f, gold); foreach (float y in new[] { 1.2f, 4.5f, 7.8f }) g.Cyl(V3(0, y - 0.3f, 0.1f), V3(0, y + 0.3f, 0.1f), 0.2f, 8, C("#15122a"));
        }
    }
}

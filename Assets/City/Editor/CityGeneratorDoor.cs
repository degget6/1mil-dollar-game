using UnityEngine;

namespace Night.City
{
    // The door to the next level, 6 m wide and 9 m tall, kept apart from the city mesh so that it can open. Local z = 0 is the wall, +z the street.
    public static partial class CityGenerator
    {
        class BigDoor { public Vector2 p; public float yaw; public Geo frame, left, right, glow, beam; public Color lamp; }
        static BigDoor gate;

        // Each level draws its own frame and leaf (Level.doorFrame, Level.doorLeaf) and picks the colour of the light behind them.
        static void Door(Vector2 p, float yaw)
        {
            string a = level.doorLight, b = level.doorLight2; gate = new BigDoor { p = p, yaw = yaw, lamp = C(a), frame = Alone(level.doorFrame), left = Alone(() => level.doorLeaf(1)), right = Alone(() => level.doorLeaf(-1)) };
            gate.glow = Alone(() =>
            {   // light in the opening: bright sheet with an arch inside the arch, and its spill on the ground
                g.Use(Mat.Solid).Panel(V3(-3.6f, 0, -5), V3(3.6f, 0, -5), V3(3.6f, 9.4f, -5), V3(-3.6f, 9.4f, -5), V3(0, 4, -9), E(a), Mul(E(b), 0.8f));
                for (int j = 0; j < 4; j++) { float r = 3.1f - j * 0.7f, top = 8.6f - j * 1.3f; Vector3 Q(int k) { if (k == 0) return V3(-r, 0, -4.8f + j * 0.05f); if (k == 10) return V3(r, 0, -4.8f + j * 0.05f); float t = Mathf.PI * (9 - k) / 8; return V3(Mathf.Cos(t) * r, top - r + Mathf.Sin(t) * r, -4.8f + j * 0.05f); } for (int k = 0; k < 10; k++) g.Bar(Q(k), Q(k + 1), 0.16f, Mul(E("#fff6e0"), 0.75f + j * 0.12f)); }
                g.Use(Mat.Glow).SoftQuad(V3(0, 4.4f, -1), V3(4.6f, 0, 0), V3(0, 6, 0), Hex(a, 1), 0.5f); g.SoftQuad(V3(0, 5, 1.2f), V3(8, 0, 0), V3(0, 8, 0), Hex(b, 1), 0.28f); g.SoftQuad(V3(0, K + 0.05f, 4.5f), V3(5, 0, 0), V3(0, 0, 8), Hex(a, 1), 0.5f); g.Halo(V3(0, 4, 0.5f), 9, Hex(a, 1), 0.3f);
            });
            gate.beam = Alone(() => { g.Use(Mat.Glow).Cone(Vector3.zero, V3(0, 95, 0), 2.6f, 4.6f, Hex(a, 1), 1.3f); g.Cone(Vector3.zero, V3(0, 85, 0), 1.3f, 2.4f, Hex("#ffe9b8", 1), 1.1f); });
            map.Door = new CityMap.Shop { Pos = Off(p, yaw, 0, 4), Yaw = yaw - 180 }; Keep(Off(p, yaw, 0, 6), V2(12, 9)); Block(Off(p, yaw, 0, 0.1f), V2(9, 1.2f), yaw, true);
        }

        // --- level 1: gate of an old tram depot
        static void DepotFrame()
        {
            Color st = C("#8f8aa8"), dk = C("#3a4058"), br = S("#c08a3a"); g.Use(Mat.Solid);
            foreach (float s in new[] { -1f, 1f }) { g.Soft(V3(s * 3.65f, 4.6f, 0.15f), V3(1.1f, 9.2f, 1.0f), st, 0.1f); g.Soft(V3(s * 3.65f, 0.6f, 0.2f), V3(1.4f, 1.2f, 1.3f), Mul(st, 0.75f), 0.1f); for (int k = 0; k < 6; k++) g.Slab(new[] { V2(s * 3.65f - 0.5f, 1.4f + k * 0.5f), V2(s * 3.65f + 0.5f, 1.65f + k * 0.5f), V2(s * 3.65f + 0.5f, 1.9f + k * 0.5f), V2(s * 3.65f - 0.5f, 1.65f + k * 0.5f) }, 0.69f, 0.03f, k % 2 == 0 ? S("#e0a83a") : C("#1d1f2a")); }
            g.Soft(V3(0, 9.45f, 0.2f), V3(9.2f, 0.9f, 1.3f), st, 0.1f); g.Box(V3(0, 9.0f, 0.15f), V3(6.4f, 0.12f, 0.9f), dk, 0);
            for (int k = 0; k < 2; k++) { float x = k == 0 ? -3.65f : 3.65f; g.Cyl(V3(x, 9.9f, 0.4f), V3(x, 10.2f, 0.4f), 0.3f, 10, dk); g.Ball(V3(x, 10.35f, 0.4f), Vector3.one * 0.28f, E("#ff5a3a"), E("#ff5a3a"), 9, 6); g.Use(Mat.Glow).Halo(V3(x, 10.35f, 0.5f), 2.2f, Hex("#ff5a3a", 1), 0.6f); g.Use(Mat.Solid); }
            g.Slab(new[] { V2(-1.3f, 9.0f), V2(1.3f, 9.0f), V2(1.0f, 10.2f), V2(-1.0f, 10.2f) }, 0.86f, 0.12f, br); g.Cyl(V3(0, 9.6f, 0.92f), V3(0, 9.6f, 1.02f), 0.42f, 16, E("#ffe2a0"));
        }
        static void DepotLeaf(int side)
        {   // hinge at the origin, the leaf reaches 3 m along side * x; blue steel with ribs, studs, small lit panes and half of a moon crest
            Color a = S("#33587a"), b = S("#274560"), rib = S("#8a93a8"), br = S("#d09a3a"); float X(float x) => side * x; g.Use(Mat.Solid).Box(V3(X(1.49f), 4.5f, 0), V3(2.96f, 8.9f, 0.22f), b, 0);
            foreach (var (y, h) in new[] { (1.25f, 2.0f), (3.6f, 2.0f) }) foreach (float x in new[] { 0.8f, 2.15f }) g.Soft(V3(X(x), y, 0.12f), V3(1.15f, h, 0.1f), a, 0.04f); foreach (float x in new[] { 0.8f, 2.15f }) { g.Box(V3(X(x), 7.4f, 0.1f), V3(1.1f, 2.0f, 0.06f), Mul(E("#ffb45a"), 0.55f), 0); g.Bar(V3(X(x), 6.4f, 0.16f), V3(X(x), 8.4f, 0.16f), 0.07f, rib); foreach (float y in new[] { 7.07f, 7.73f }) g.Bar(V3(X(x - 0.55f), y, 0.16f), V3(X(x + 0.55f), y, 0.16f), 0.07f, rib); }
            foreach (float y in new[] { 0.15f, 2.42f, 4.8f, 6.25f, 8.55f }) { g.Box(V3(X(1.49f), y, 0.15f), V3(2.96f, 0.26f, 0.14f), rib, 0); for (int k = 0; k < 6; k++) g.Ball(V3(X(0.25f + k * 0.5f), y, 0.23f), Vector3.one * 0.065f, br, br, 5, 3); } foreach (float x in new[] { 0.13f, 1.47f, 2.85f }) g.Box(V3(X(x), 4.5f, 0.14f), V3(0.2f, 8.8f, 0.12f), rib, 0);
            Vector2 R(float r, int k) { float t = Mathf.PI * k / 10; return V2(X(3 - Mathf.Sin(t) * r), 5.5f + Mathf.Cos(t) * r); } for (int k = 0; k < 10; k++) { g.Slab(new[] { R(1.15f, k), R(1.15f, k + 1), R(0.92f, k + 1), R(0.92f, k) }, 0.3f, 0.12f, br); g.Slab(new[] { R(0.92f, k), R(0.92f, k + 1), V2(X(3), 5.5f) }, 0.24f, 0.06f, C("#1b2036")); }
            if (side > 0) for (int k = 0; k < 10; k++) { Vector2 M(int i, float r, float o) { float t = Mathf.PI * i / 10; return V2(X(3 - o - Mathf.Sin(t) * r), 5.5f + Mathf.Cos(t) * 0.74f); } g.Slab(new[] { M(k, 0.74f, 0), M(k + 1, 0.74f, 0), M(k + 1, 0.3f, 0), M(k, 0.3f, 0) }, 0.3f, 0.06f, E("#ffe2a0")); }
            else foreach (var (x, y) in new[] { (2.6f, 5.8f), (2.35f, 5.35f), (2.7f, 5.1f) }) g.Ball(V3(X(x), y, 0.3f), Vector3.one * 0.08f, E("#ffe2a0"), E("#ffe2a0"), 6, 4);
            g.Bar(V3(X(2.72f), 2.9f, 0.42f), V3(X(2.72f), 4.2f, 0.42f), 0.12f, br); foreach (float y in new[] { 2.95f, 4.15f }) g.Bar(V3(X(2.72f), y, 0.1f), V3(X(2.72f), y, 0.42f), 0.1f, br); foreach (float y in new[] { 1.2f, 4.5f, 7.8f }) g.Cyl(V3(0, y - 0.3f, 0.1f), V3(0, y + 0.3f, 0.1f), 0.2f, 8, C("#2a2f40"));
        }
    }
}

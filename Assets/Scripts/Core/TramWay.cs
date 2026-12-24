using UnityEngine;

namespace Night
{
    // The loop of rails in the tram depot: a rectangle with round corners. It starts and ends in the middle of its north side, inside the hangar, and goes clockwise seen from above.
    // The generator of the city lays its rails along the same line, so this file knows nothing about the game.
    public static class TramWay
    {
        public const float X = 62, Z = 46, R = 20, Half = 5.6f, Wide = 1.35f, Mouth = 22; // half sizes of the loop, radius of its corners, half length and half width of the car, how far the hangar covers the north side to both sides of the middle
        const float A = X - R, B = Z - R, C = Mathf.PI * R / 2;
        public const float Length = 4 * A + 4 * B + 4 * C;
        public static Vector2 At(float s, out Vector2 dir)
        {
            s = Mathf.Repeat(s, Length); if (s < A) { dir = new Vector2(1, 0); return new Vector2(s, Z); } s -= A; // north side, eastern half
            for (int k = 0; k < 4; k++)
            {
                float side = k == 0 || k == 2 ? 2 * B : k == 1 ? 2 * A : A;
                if (s < C) { float t = s / R, u = Mathf.Sin(t), w = Mathf.Cos(t); dir = Turn(new Vector2(w, -u), k); return Centre(k) + Turn(new Vector2(u, w), k) * R; } s -= C;
                if (s < side) { dir = Turn(new Vector2(0, -1), k); return Centre(k) + Turn(new Vector2(R, 0), k) + dir * s; } s -= side;
            }
            dir = new Vector2(1, 0); return new Vector2(0, Z);
        }
        static Vector2 Turn(Vector2 v, int k) => k == 0 ? v : k == 1 ? new Vector2(v.y, -v.x) : k == 2 ? -v : new Vector2(-v.y, v.x); // k quarters clockwise
        static Vector2 Centre(int k) => new Vector2(k < 2 ? A : -A, k == 0 || k == 3 ? B : -B);
        // How far p is from the middle of the rails; s: the place on the loop closest to it.
        public static float Near(Vector2 p, out float s)
        {
            float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y), qx = ax - A, qy = ay - B, d;
            if (qx > 0 && qy > 0)
            {
                float t = Mathf.Atan2(qx, qy); if (p.x * p.y < 0) t = Mathf.PI / 2 - t; d = Mathf.Abs(Mathf.Sqrt(qx * qx + qy * qy) - R);
                s = R * t + (p.x > 0 ? p.y > 0 ? A : A + C + 2 * B : p.y < 0 ? 3 * A + 2 * C + 2 * B : 3 * A + 3 * C + 4 * B); return d;
            }
            if (Mathf.Abs(ax - X) < Mathf.Abs(ay - Z) && ay <= B || ax > A) { d = Mathf.Abs(ax - X); s = p.x > 0 ? A + C + B - p.y : 3 * A + 3 * C + 3 * B + p.y; return d; }
            d = Mathf.Abs(ay - Z); s = p.y > 0 ? Mathf.Repeat(p.x, Length) : 2 * A + 2 * C + 2 * B - p.x; return d;
        }
    }
}

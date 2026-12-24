using UnityEngine;

namespace Night.City
{
    // Town houses of level 2: narrow plastered fronts of 3 or 4 floors, each with its own gable; warm shop windows and iron hanging signs, no neon.
    public static partial class CityGenerator
    {
        static readonly string[] OldRoofs = { "#7c4234", "#6c3a34", "#8a5038", "#45505a", "#2f6058", "#5c3c3c" };
        static readonly (string, int)[] OldShops = { ("КАВАРНЯ", 1), ("ШОКОЛАД", 3), ("ГОДИННИКАР", 0), ("ПЕКАРНЯ", 1), ("КНИГАРНЯ", 4), ("КЛЮЧІ", 2), ("ЦУКЕРНЯ", 3), ("ЛІХТАРНЯ", 5), ("КАПЕЛЮХИ", 4), ("СТАРА КАВА", 1), ("БОНДАР", 5), ("СВІЧКИ", 5), ("ЛЯЛЬКИ", 4), ("КАКАО", 1), ("НОТИ", 2), ("ГАЗЕТИ", 4), ("КРАВЕЦЬ", 2), ("ЧАСОВА КРАМНИЦЯ", 0), ("ТРЮФЕЛІ", 3), ("ВАРЕННЯ", 3), ("ПАРАСОЛІ", 5), ("ПЕРЛИ", 2) };
        static int oldShop;

        // foot counter-clockwise, its first 'open' edges look at a street. corner: five points with a cut corner and a pointed roof
        static void OldHouse(Vector2[] foot, int open, int floors, Rnd r, bool corner)
        {
            var mid = Mean(foot); var z = ZoneAt(mid); float fh = r.F(3.0f, 3.3f), gh = 4.1f, H = gh + (floors - 1) * fh, seed = Mathf.Floor(r.F(1, 90)) + 0.37f; Color wall = Mul(C(r.Pick(z.walls)), r.F(0.92f, 1.16f)), trim = Color.Lerp(Mul(wall, 1.4f), C("#cbbb96"), 0.45f), roof = Mul(Snowy ? Mul(Snow, 0.86f) : C(r.Pick(OldRoofs)), r.F(0.9f, 1.15f)), shut = C(r.Pick("#2f5c50", "#6c3228", "#33506a", "#5c4a2c")); bool shutters = r.P(0.45f);
            g.World(Mat.Facade, V3(mid.x, 0, mid.y)); heights.Stamp(foot, H + 2);
            for (int e = 0; e < foot.Length; e++)
            {
                Vector2 a = foot[e], b = foot[(e + 1) % foot.Length], d = (b - a).normalized, n = new Vector2(d.y, -d.x); float L = (b - a).magnitude; if (L < 0.1f) continue; int nx = Mathf.Max(1, Mathf.RoundToInt(L / 2.45f)); float cw = L / nx;
                if (e >= open || map.Ray((a + b) / 2 + n * 0.8f, n, 40, CityMap.Tall) < 1.5f) { WallQ(a, b, 0, H, 0, nx, 0, floors, seed, 4, cw, fh, 0.5f, 0, Mul(wall, 0.85f)); continue; }
                WallQ(a, b, gh, H, 0, nx, 1, floors, seed, 0, cw, fh, r.F(0.32f, 0.55f), 0, wall); OldGround(a, b, n, L, gh, seed + e * 7, r, wall, trim);
                g.Use(Mat.Solid); g.Push(V3((a.x + b.x) / 2, 0, (a.y + b.y) / 2), Quaternion.LookRotation(V3(n.x, 0, n.y))); float X(float t) => L / 2 - t;
                g.Box(V3(0, gh + 0.06f, 0.12f), V3(L + 0.1f, 0.24f, 0.34f), trim, 4); g.Box(V3(0, H - 0.3f, 0.1f), V3(L + 0.1f, 0.22f, 0.26f), trim, 6); g.Box(V3(0, H, 0.24f), V3(L + 0.3f, 0.24f, 0.62f), Mul(trim, 1.1f), 6); if (Snowy) { var q = new Rnd((int)(a.x * 13 + a.y * 7) + e); WnLedge(L + 0.3f, H + 0.2f, 0.26f, 0.66f, q, true); WnLedge(L + 0.1f, gh + 0.24f, 0.14f, 0.36f, q, q.P(0.4f)); }
                if (L > 4) foreach (float s in new[] { -1f, 1f }) g.Box(V3(s * (L / 2 - 0.22f), (gh + H) / 2, 0.03f), V3(0.4f, H - gh - 0.3f, 0.2f), Mul(trim, 0.88f), 7 & ~2 | 1);
                g.Use(Mat.Prop); int flower = r.P(0.45f) ? r.I(1, 3) : 0; if (Snowy) flower = 0; Color fl = C(r.Pick("#e8705a", "#f0b04a", "#e8d8b0", "#d8709a"));
                for (int c = 0; c < nx; c++) for (int f = 1; f < floors; f++)
                {
                    float x = X((c + 0.5f) * cw), y = gh + (f - 1) * fh; if (f < 3) g.Box(V3(x, y + 0.6f, 0.12f), V3(1.5f, 0.12f, 0.28f), trim, 4);
                    if (shutters && cw > 2.05f) foreach (float s in new[] { -1f, 1f }) { float x0 = x + s * 0.88f; g.Quad(V3(x0 - 0.24f, y + 0.72f, 0.07f), V3(x0 + 0.24f, y + 0.72f, 0.07f), V3(x0 + 0.24f, y + 2.58f, 0.07f), V3(x0 - 0.24f, y + 2.58f, 0.07f), Vector3.forward, Mul(shut, 0.8f), Mul(shut, 1.25f)); }
                    if (f == flower) { g.Box(V3(x, y + 0.72f, 0.3f), V3(1.25f, 0.2f, 0.24f), Wood, 0); for (int k = -1; k <= 1; k++) g.Shrub(V3(x + k * 0.4f, y + 0.9f, 0.32f), r.F(0.2f, 0.28f), k == 0 ? fl : C("#5c8a5a"), C("#24463c"), r, 4); }
                }
                if (L > 5 && r.P(corner ? 0.35f : 0.6f))
                {   // iron lantern on the wall
                    float x = (r.P(0.5f) ? 1 : -1) * (L / 2 - 0.35f); string lc = z.lamp; g.Tube(new[] { V3(x, 3.5f, 0.05f), V3(x, 3.95f, 0.35f), V3(x, 3.95f, 0.8f), V3(x, 3.7f, 0.95f) }, 0.035f, 4, Iron); g.Lathe(new[] { V2(0.12f, 3.2f), V2(0.21f, 3.55f) }, 6, E(lc), V3(x, 0, 0.95f)); g.Lathe(new[] { V2(0.27f, 3.55f), V2(0.05f, 3.75f), V2(0, 3.8f) }, 6, Iron, V3(x, 0, 0.95f)); g.Use(Mat.Glow).Halo(V3(x, 3.4f, 0.95f), 1.7f, Hex(lc, 1), 0.5f); Light((a + b) / 2 - d * x + n * 1.1f, lc, 7.5f, 1.3f);
                }
                if (e == 0 && !corner) OldGable(L, H, (foot[2] - foot[1]).magnitude, r, wall, trim, roof);
                g.Pop();
            }
            if (!corner) return;
            g.Use(Mat.Solid); var eave = Inset(foot, -0.35f); var tip = V3(mid.x, H + r.F(3.6f, 5.2f), mid.y); for (int e = 0; e < foot.Length; e++) { Vector2 a = eave[e], b = eave[(e + 1) % foot.Length]; g.Panel(V3(a.x, H + 0.1f, a.y), V3(b.x, H + 0.1f, b.y), tip, tip, V3(mid.x, H, mid.y), Mul(roof, 0.75f), Mul(roof, 1.25f)); }
            g.Cyl(tip - Vector3.up * 0.3f, tip + Vector3.up * 1.5f, 0.06f, 4, Iron); g.Ball(tip + Vector3.up * 0.5f, Vector3.one * 0.2f, Gold, Gold, 6, 4); if (r.P(0.5f)) Turret((foot[1] + foot[2]) / 2, gh, H, floors, fh, seed, wall, trim, roof);
        }

        // Local: x along the front, z = 0 the wall, +z the street; D = depth of the house.
        static void OldGable(float L, float H, float D, Rnd r, Color wall, Color trim, Color roof)
        {
            g.Use(Mat.Solid); int type = L > 10.5f ? r.I(4, 6) : r.Pick(0, 0, 1, 1, 2, 2, 3, 3, 4, 5); float rise = Mathf.Min(L * 0.55f, 5), ch = r.P(0.5f) ? 1 : -1;
            if (type < 4)
            {   // ridge runs away from the street
                foreach (float s in new[] { -1f, 1f }) g.Panel(V3(s * (L / 2 + 0.1f), H, 0), V3(s * (L / 2 + 0.1f), H, -D), V3(0, H + rise, -D), V3(0, H + rise, 0), V3(0, H - 1, -D / 2), Mul(roof, 0.75f), Mul(roof, 1.25f)); g.Panel(V3(-L / 2, H, -D), V3(L / 2, H, -D), V3(0, H + rise, -D), V3(0, H + rise, -D), V3(0, H, 0), Mul(wall, 0.7f), Mul(wall, 0.8f));
                g.Box(V3(ch * L * 0.27f, H + rise * 0.75f, -D * 0.5f), V3(0.8f, rise * 0.9f, 1.1f), C("#7a5648")); g.Box(V3(ch * L * 0.27f, H + rise * 1.2f, -D * 0.5f), V3(1, 0.16f, 1.3f), Mul(trim, 0.8f), 0); float w = L / 2;
                if (type == 0) { g.Slab(new[] { V2(-w, H), V2(w, H), V2(0, H + rise + 0.4f) }, 0, 0.36f, wall); foreach (float s in new[] { -1f, 1f }) { g.Bar(V3(s * (w + 0.1f), H + 0.15f, 0.05f), V3(0, H + rise + 0.55f, 0.05f), 0.5f, trim, 0.24f); g.Ball(V3(s * w, H + 0.6f, 0.05f), Vector3.one * 0.26f, trim, trim, 7, 4); } g.Lathe(new[] { V2(0.2f, H + rise + 0.6f), V2(0.28f, H + rise + 0.9f), V2(0.05f, H + rise + 1.7f), V2(0, H + rise + 1.8f) }, 6, trim); }
                else if (type == 1) { const int n = 5; float sh = (rise + 0.9f) / n; for (int k = 0; k < n; k++) { float ww = L * (1 - k * 0.185f); g.Box(V3(0, H + (k + 0.5f) * sh, 0), V3(ww, sh, 0.4f), wall, 1); g.Box(V3(0, H + (k + 1) * sh, 0), V3(ww + 0.12f, 0.14f, 0.52f), trim, 0); } }
                else if (type == 2)
                {   // baroque: scrolls, a round top and a ball
                    float t = H + rise * 0.72f; g.Box(V3(0, H + 0.45f, 0), V3(L, 0.9f, 0.4f), wall); g.Box(V3(0, H + 0.95f, 0.04f), V3(L + 0.15f, 0.14f, 0.55f), trim, 0); g.Box(V3(0, (H + 0.9f + t) / 2, 0), V3(L * 0.56f, t - H - 0.9f, 0.4f), wall); g.Box(V3(0, t, 0.05f), V3(L * 0.64f, 0.18f, 0.6f), trim, 0);
                    foreach (float s in new[] { -1f, 1f }) { float q = L * 0.2f, qh = Mathf.Max(0.8f, t - H - 1.3f); var p = new Vector2[6]; p[0] = V2(s * L * 0.28f, H + 1); for (int k = 0; k < 5; k++) { float a = k * Mathf.PI / 8; p[k + 1] = V2(s * (L * 0.28f + Mathf.Cos(a) * q), H + 1 + Mathf.Sin(a) * qh); } g.Slab(p, 0, 0.36f, Mul(wall, 1.08f)); g.Lathe(new[] { V2(0.22f, H + 1), V2(0.28f, H + 1.35f), V2(0.06f, H + 1.9f), V2(0, H + 2) }, 6, trim, V3(s * (w - 0.25f), 0, 0.05f)); }
                    var top = new Vector2[8]; for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 7; top[k] = V2(Mathf.Cos(a) * L * 0.27f, t + 0.05f + Mathf.Sin(a) * L * 0.2f); } g.Slab(top, 0, 0.4f, wall); g.Ball(V3(0, t + L * 0.2f + 0.3f, 0), Vector3.one * 0.28f, Gold, Gold, 7, 5);
                }
                else { var p = new[] { V2(-w, H), V2(w, H), V2(w * 0.86f, H + rise * 0.34f), V2(w * 0.52f, H + rise * 0.8f), V2(w * 0.26f, H + rise + 0.5f), V2(-w * 0.26f, H + rise + 0.5f), V2(-w * 0.52f, H + rise * 0.8f), V2(-w * 0.86f, H + rise * 0.34f) }; g.Slab(p, 0, 0.36f, wall); for (int k = 1; k < 7; k++) g.Bar(V3(p[k].x, p[k].y, 0.05f), V3(p[k + 1].x, p[k + 1].y, 0.05f), 0.46f, trim, 0.18f); g.Bar(V3(p[7].x, p[7].y, 0.05f), V3(p[0].x, p[0].y, 0.05f), 0.46f, trim, 0.18f); }
                float y = H + rise * 0.36f; bool on = r.P(0.65f); Color glass = on ? Mul(E("#ffb04a"), 0.75f) : S("#17323c"); if (type == 2) { g.Cyl(V3(0, y + 0.3f, 0.18f), V3(0, y + 0.3f, 0.3f), 0.62f, 12, trim); g.Cyl(V3(0, y + 0.3f, 0.3f), V3(0, y + 0.3f, 0.32f), 0.46f, 12, glass); } else { g.Box(V3(0, y, 0.2f), V3(1.15f, 1.5f, 0.1f), trim, 0); g.Box(V3(0, y, 0.27f), V3(0.8f, 1.15f, 0.04f), glass, 0); g.Box(V3(0, y, 0.3f), V3(0.06f, 1.15f, 0.04f), Iron, 0); }
            }
            else if (type == 4)
            {   // ridge along the street, dormers
                rise = Mathf.Min(D * 0.42f, 4); float m = -D / 2; g.Panel(V3(-L / 2, H + 0.1f, 0.5f), V3(L / 2, H + 0.1f, 0.5f), V3(L / 2, H + rise, m), V3(-L / 2, H + rise, m), V3(0, H - 2, m), Mul(roof, 0.75f), Mul(roof, 1.25f)); g.Panel(V3(-L / 2, H + 0.1f, -D), V3(L / 2, H + 0.1f, -D), V3(L / 2, H + rise, m), V3(-L / 2, H + rise, m), V3(0, H - 2, m), Mul(roof, 0.7f), roof);
                foreach (float s in new[] { -1f, 1f }) g.Panel(V3(s * L / 2, H, 0.3f), V3(s * L / 2, H, -D), V3(s * L / 2, H + rise, m), V3(s * L / 2, H + rise, m), V3(0, H + 1, m), Mul(wall, 0.8f), wall); g.Box(V3(ch * L * 0.36f, H + rise, m), V3(1.1f, 2, 0.8f), C("#7a5648")); g.Box(V3(ch * L * 0.36f, H + rise + 1.05f, m), V3(1.3f, 0.16f, 1), Mul(trim, 0.8f), 0);
                int n = Mathf.Max(1, Mathf.RoundToInt(L / 3.6f)); for (int k = 0; k < n; k++)
                {
                    g.Push(V3(L * ((k + 0.5f) / n - 0.5f), H + 0.35f, 0)); g.Box(V3(0, 0.8f, -1.1f), V3(1.3f, 1.6f, 1.9f), trim, 7); g.Box(V3(0, 0.85f, -0.14f), V3(0.85f, 1.1f, 0.05f), r.P(0.6f) ? Mul(E("#ffb04a"), 0.72f) : S("#17323c"), 15); g.Box(V3(0, 0.85f, -0.1f), V3(0.06f, 1.1f, 0.05f), Iron, 15);
                    foreach (float s in new[] { -1f, 1f }) g.Panel(V3(s * 0.85f, 1.55f, 0), V3(s * 0.85f, 1.55f, -2.6f), V3(0, 2.35f, -2.6f), V3(0, 2.35f, 0), V3(0, 1, -1), Mul(roof, 0.8f), Mul(roof, 1.2f)); g.Panel(V3(-0.85f, 1.55f, -0.04f), V3(0.85f, 1.55f, -0.04f), V3(0, 2.35f, -0.04f), V3(0, 2.35f, -0.04f), V3(0, 1.6f, -1), trim, trim); g.Pop();
                }
            }
            else
            {   // tall attic wall with blind arches and small spires, flat roof behind
                g.Box(V3(0, H + 1.1f, -0.05f), V3(L, 2.0f, 0.34f), wall, 1); g.Box(V3(0, H + 2.15f, 0), V3(L + 0.16f, 0.18f, 0.6f), trim, 0); g.Box(V3(0, H + 0.15f, -D / 2), V3(L, 0.2f, D), C("#33403f"), 1); int n = Mathf.Max(2, Mathf.RoundToInt(L / 1.7f));
                for (int k = 0; k <= n; k++) { float x = L * ((float)k / n - 0.5f) * 0.96f; g.Lathe(new[] { V2(0.2f, H + 2.2f), V2(0.26f, H + 2.5f), V2(0.05f, H + (k % 2 == 0 ? 3.6f : 3.0f)), V2(0, H + (k % 2 == 0 ? 3.7f : 3.1f)) }, 5, trim, V3(x, 0, 0)); if (k < n) g.Slab(new[] { V2(x + 0.35f, H + 0.45f), V2(x + L / n - 0.35f, H + 0.45f), V2(x + L / n - 0.35f, H + 1.3f), V2(x + L / n / 2, H + 1.75f), V2(x + 0.35f, H + 1.3f) }, 0.13f, 0.04f, Mul(wall, 0.6f)); }
                g.Box(V3(ch * L * 0.3f, H + 1.6f, -D * 0.6f), V3(1.1f, 3, 0.8f), C("#7a5648"));
            }
        }

        static void OldGround(Vector2 a, Vector2 b, Vector2 n, float L, float gh, float seed, Rnd r, Color wall, Color trim)
        {
            Vector2 d = (b - a) / L; Vector2 At2(float t) => a + d * t; var rot = Quaternion.LookRotation(V3(n.x, 0, n.y)); int nb = Mathf.Max(1, Mathf.RoundToInt(L / 3.3f)); float bw = L / nb; void In(float t) { var p = At2(t); g.Push(V3(p.x, 0, p.y), rot); }
            Color low = Mul(wall, 0.78f); int door = nb > 1 ? r.I(0, nb) : -1;
            for (int i = 0; i < nb;)
            {
                if (i == door)
                {
                    WallQ(At2(i * bw), At2((i + 1) * bw), 0, gh, 0, 1, 0, 1, seed + i, 3, bw, gh, 0, 3, low); In((i + 0.5f) * bw); g.Use(Mat.Prop); g.Box(V3(0, K + 0.08f, 0.32f), V3(1.9f, 0.16f, 0.6f), Stone); foreach (float s in new[] { -1f, 1f }) g.Soft(V3(s * 1.1f, 1.7f, 0.1f), V3(0.26f, 3.2f, 0.28f), trim, 0.04f); g.Slab(new[] { V2(-1.3f, 3.35f), V2(1.3f, 3.35f), V2(0, 3.95f) }, 0.14f, 0.24f, trim); g.Pop(); Light(At2((i + 0.5f) * bw) + n, "#ffb450", 5, 0.7f, n); i++; continue;
                }
                int run = i + 1 < nb && i + 1 != door && r.P(0.6f) ? 2 : 1; float t0 = i * bw, gw = run * bw;
                if (r.P(0.32f)) { WallQ(At2(t0), At2(t0 + gw), 0, gh, 0, run, 0, 1, seed + i, 0, bw, gh, 0.6f, 0, low); In(t0 + gw / 2); g.Use(Mat.Prop).Box(V3(0, 0.3f, 0.05f), V3(gw, 0.6f, 0.14f), Mul(trim, 0.65f), 4); g.Pop(); i += run; continue; }
                var (name, sign) = OldShops[oldShop++ * 5 % OldShops.Length]; Color panel = C(r.Pick("#4c2c26", "#26483e", "#5c3a24", "#2a4250", "#4a3a2a")); bool arch = r.P(0.35f); int sd = r.I(0, run);
                for (int k = 0; k < run; k++) if (arch) WallQ(At2(t0 + k * bw), At2(t0 + (k + 1) * bw), 0, gh, 0, 1, 0, 1, seed + i, 5, bw, gh, 1, 0, low); else WallQ(At2(t0 + k * bw), At2(t0 + (k + 1) * bw), 0, gh, 0, 1, 0, 1, seed + i, 3, bw, gh, r.P(0.5f) ? 0 : 4, k == sd && run > 1 ? 1 : 0, panel);
                In(t0 + gw / 2); g.Use(Mat.Prop); if (!arch) foreach (float s in new[] { -1f, 1f }) g.Soft(V3(s * (gw / 2 - 0.13f), gh / 2, 0.08f), V3(0.28f, gh, 0.26f), Mul(panel, 1.25f), 0.04f);
                float h = Mathf.Min(0.42f, (gw - 0.9f) * 0.727f / TextWidth(name)); g.Soft(V3(0, gh - 0.46f, 0.16f), V3(gw - 0.4f, 0.66f, 0.18f), C("#33211c"), 0.05f); Text(name, V3(0, gh - 0.46f, 0.28f), Vector3.left, h, "#ffcf86", 0.95f);
                g.Use(Mat.Prop); if (!arch && r.P(0.3f)) { var aw = r.Pick("#8c3a2c", "#2f6a5c", "#b07a2c", "#5a3a2c"); Awning(V3(-gw / 2 + 0.2f, gh - 0.95f, 0.1f), V3(gw / 2 - 0.2f, gh - 0.95f, 0.1f), Vector3.forward, 1.0f, 0.35f, aw, "#e4d2a8"); }
                if (r.P(0.6f)) HangSign(V3((r.P(0.5f) ? 1 : -1) * (gw / 2 - 0.1f), gh + 0.35f, 0), sign, panel);
                g.Pop(); for (int k = 0; k < run; k++) Light(At2(t0 + (k + 0.5f) * bw) + n * 0.7f, "#ffb04c", 5.5f, 1.35f, n); i += run;
            }
        }
        // Iron bracket with a painted sign: 0 clock, 1 cup, 2 key, 3 chocolate, 4 book, 5 candle. Seen from both ends of the lane.
        static void HangSign(Vector3 p, int kind, Color back)
        {
            g.Use(Mat.Prop); g.Bar(p + V3(0, 1.5f, 0), p + V3(0, 1.5f, 1.5f), 0.06f, Iron); g.Tube(new[] { p + V3(0, 0.7f, 0.03f), p + V3(0, 0.85f, 0.5f), p + V3(0, 1.45f, 0.75f) }, 0.03f, 3, Iron); foreach (float z in new[] { 0.5f, 1.2f }) g.Bar(p + V3(0, 1.15f, z), p + V3(0, 1.5f, z), 0.025f, Iron);
            g.Push(p + V3(0, 0.65f, 0.85f), new Vector3(0, 90, 0)); Color go = Mul(E("#ffc868"), 0.85f), br = C("#7a4428"); g.Cyl(V3(0, 0, -0.05f), V3(0, 0, 0.05f), 0.56f, 14, Mul(back, 0.9f), true, true); g.Lathe(new[] { V2(0.56f, -0.07f), V2(0.6f, 0), V2(0.56f, 0.07f) }, 1, Iron);
            foreach (float s in new[] { -1f, 1f }) { float z = s * 0.075f; void Q(float x0, float y0, float x1, float y1, Color c) => g.Box(V3((x0 + x1) / 2, (y0 + y1) / 2, z), V3(x1 - x0, y1 - y0, 0.05f), c, 0);
                switch (kind) { case 0: g.Cyl(V3(0, 0, z - s * 0.03f), V3(0, 0, z), 0.4f, 12, E("#ffe2a0")); Q(-0.03f, -0.03f, 0.03f, 0.32f, C("#1b1a24")); Q(-0.03f, -0.03f, 0.2f, 0.03f, C("#1b1a24")); break; case 1: Q(-0.28f, -0.2f, 0.18f, 0.16f, go); Q(0.18f, -0.08f, 0.3f, 0.08f, go); Q(-0.36f, -0.3f, 0.26f, -0.24f, go); break; case 2: g.Cyl(V3(-0.2f, 0, z - s * 0.03f), V3(-0.2f, 0, z), 0.18f, 9, go); Q(-0.1f, -0.04f, 0.38f, 0.04f, go); Q(0.26f, -0.2f, 0.34f, 0, go); break;
                    case 3: for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) Q(-0.33f + i * 0.23f, -0.24f + j * 0.25f, -0.13f + i * 0.23f, -0.02f + j * 0.25f, i + j == 3 ? go : Mul(br, 1.4f)); break; case 4: Q(-0.34f, -0.22f, -0.02f, 0.24f, go); Q(0.02f, -0.22f, 0.34f, 0.24f, go); break; default: Q(-0.09f, -0.34f, 0.09f, 0.08f, C("#e8dcc0")); Q(-0.06f, 0.12f, 0.06f, 0.36f, E("#ffb03a")); break; } }
            g.Pop();
        }

        static void OldRow(Vector2 a, Vector2 b, float depth, Rnd r, float skip0 = 0, float skip1 = 0)
        {
            Vector2 d = (b - a).normalized, inn = new Vector2(-d.y, d.x); float L = (b - a).magnitude - skip0 - skip1; if (L < 2) return; int n = Mathf.Max(1, Mathf.RoundToInt(L / 8.4f)); var w = new float[n]; float sum = 0; for (int i = 0; i < n; i++) sum += w[i] = r.F(0.8f, 1.25f); float t = skip0;
            for (int i = 0; i < n; i++) { float wi = w[i] / sum * L; Vector2 p = a + d * t, q = p + d * wi; t += wi; OldHouse(new[] { p, q, q + inn * depth, p + inn * depth }, 1, r.I(3, 5), r, false); }
        }
        static void OldBlock(Vector2[] poly, Rnd r, float depth)
        {
            int n = poly.Length; var wa = new float[n]; for (int i = 0; i < n; i++) { float l = (poly[(i + 1) % n] - poly[i]).magnitude; wa[i] = l < 19 ? l / 2 : Mathf.Min(9, l * 0.36f); }
            for (int i = 0; i < n; i++)
            {
                Vector2 p = poly[i], prev = poly[(i + n - 1) % n], next = poly[(i + 1) % n], d1 = (p - prev).normalized, d2 = (next - p).normalized; float w0 = wa[(i + n - 1) % n], w1 = wa[i];
                OldHouse(new[] { p - d1 * w0, p - d1 * Cut, p + d2 * Cut, p + d2 * w1, p - d1 * w0 + d2 * w1 }, 3, r.I(3, 5), r, true); OldRow(p, next, depth, r, w1, w1);
            }
            var c = Mean(poly); g.World(Mat.Solid, V3(c.x, 0, c.y)); Cap(Inset(poly, Mathf.Min(depth, 6)), 8, C("#1c2c30"));
        }

        // House over a lane with a vaulted passage. w = between the house lines, pier = width of each leg, yaw = walking direction. The vault stays above 5 m where people walk.
        static void OldArch(Vector2 c, float yaw, float w, float depth, float pier)
        {
            var r = new Rnd((int)(c.x * 7 + c.y * 3) + 900); Color wall = Mul(C(r.Pick(ZoneAt(c).walls)), 1.05f), trim = Color.Lerp(Mul(wall, 1.4f), C("#cbbb96"), 0.45f), roof = Snowy ? Mul(Snow, 0.86f) : C(r.Pick(OldRoofs)); float hw = w / 2 - pier, spring = 3.1f, top = 6.6f, H = 10.2f, rise = 3; Vector2 F(float x, float z) => Off(c, yaw, x, z);
            At(c, yaw, Mat.Solid, 0); if (pier > 0) foreach (float s in new[] { -1f, 1f }) { g.Box(V3(s * (w / 2 - pier / 2), top / 2, 0), V3(pier + 0.1f, top, depth), wall); Block(F(s * (w / 2 - pier / 2), 0), V2(pier, depth), yaw, true); }
            const int n = 10; Vector2 A(int k) { float t = Mathf.PI * k / n; return V2(Mathf.Cos(t) * hw, spring + Mathf.Sin(t) * (top - 0.5f - spring)); }
            for (int k = 0; k < n; k++) { Vector2 p = A(k), q = A(k + 1); foreach (float s in new[] { -1f, 1f }) { float z = s * depth / 2; g.Quad(V3(p.x, p.y, z), V3(q.x, q.y, z), V3(q.x, top, z), V3(p.x, top, z), V3(0, 0, s), wall); g.Bar(V3(p.x, p.y, z), V3(q.x, q.y, z), 0.3f, trim, 0.34f); } g.Quad(V3(p.x, p.y, -depth / 2), V3(q.x, q.y, -depth / 2), V3(q.x, q.y, depth / 2), V3(p.x, p.y, depth / 2), V3(-p.x - q.x, 2 * spring - p.y - q.y, 0), Mul(wall, 0.6f)); }
            Vector2 a0 = F(w / 2, depth / 2), b0 = F(-w / 2, depth / 2), a1 = F(-w / 2, -depth / 2), b1 = F(w / 2, -depth / 2); int nx = Mathf.Max(2, Mathf.RoundToInt(w / 2.4f)); foreach (var (a, b) in new[] { (a0, b0), (a1, b1) }) { g.World(Mat.Facade, V3(c.x, 0, c.y)); WallQ(a, b, top, H, 0, nx, 0, 1, 7.37f + r.I(0, 40), 0, w / nx, H - top, 0.75f, 0, wall); }
            At(c, yaw, Mat.Solid, 0); foreach (float s in new[] { -1f, 1f }) { g.Box(V3(0, top + 0.1f, s * (depth / 2 + 0.05f)), V3(w, 0.26f, 0.3f), trim, 0); g.Panel(V3(-w / 2, H, s * (depth / 2 + 0.4f)), V3(w / 2, H, s * (depth / 2 + 0.4f)), V3(w / 2, H + rise, 0), V3(-w / 2, H + rise, 0), V3(0, H - 2, 0), Mul(roof, 0.75f), Mul(roof, 1.25f)); g.Panel(V3(s * w / 2, H - 3.6f, -depth / 2), V3(s * w / 2, H - 3.6f, depth / 2), V3(s * w / 2, H, depth / 2), V3(s * w / 2, H, -depth / 2), V3(0, H, 0), wall, wall); }
            g.Use(Mat.Prop).Bar(V3(0, top - 0.5f, 0), V3(0, 5.0f, 0), 0.04f, Iron); g.Lathe(new[] { V2(0.12f, 4.55f), V2(0.24f, 4.95f) }, 6, E("#ffb04a")); g.Lathe(new[] { V2(0.3f, 4.95f), V2(0, 5.2f) }, 6, Iron); g.Use(Mat.Glow).Halo(V3(0, 4.75f, 0), 2, Hex("#ffb04a", 1), 0.55f); Light(c, "#ffa63c", 10, 1.7f);
        }
    }
}

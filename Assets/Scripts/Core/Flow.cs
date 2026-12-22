using UnityEngine;

namespace Night
{
    // One distance field from the hero over 1 m cells: every zombie reads its way from it.
    public class Flow
    {
        public const int Far = 1 << 28;
        const int Reach = 80; // metres around the hero
        readonly CityMap map; public CityMap Map => map;
        public readonly int W, H;
        public readonly bool[] Walk, Main; // Main: walkable and joined to the start, so the crowd can come there too
        public readonly int[] Dist;     // 5 per straight metre, 7 per diagonal
        public readonly int[] Visited; public int VisitedCount;
        readonly byte[] links; readonly int[] step = new int[8]; // open neighbours of a cell, one bit each, and where they are
        readonly int[] queue, slant; readonly bool[] done;
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public Flow(CityMap m)
        {
            map = m; W = Mathf.FloorToInt(m.W * CityMap.Cell); H = Mathf.FloorToInt(m.H * CityMap.Cell);
            Walk = new bool[W * H]; Dist = new int[W * H]; Visited = new int[W * H]; queue = new int[W * H]; slant = new int[W * H]; done = new bool[W * H];
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++) { var p = Center(j * W + i); Walk[j * W + i] = !m.Resolve(ref p, 0.45f); Dist[j * W + i] = Far; }
            links = new byte[W * H]; for (int k = 0; k < 8; k++) step[k] = DZ[k] * W + DX[k];
            for (int c = 0; c < links.Length; c++)
                for (int k = 0; k < 8 && Walk[c]; k++)
                {
                    int ci = c % W, cj = c / W, i = ci + DX[k], j = cj + DZ[k]; if (i < 0 || j < 0 || i >= W || j >= H || !Walk[j * W + i]) continue;
                    if (k > 3 && (!Walk[cj * W + i] || !Walk[j * W + ci])) continue; // no cutting corners
                    links[c] |= (byte)(1 << k);
                }
            Main = new bool[W * H]; int at = NearestWalk(m.Spawn), h0 = 0, t0 = 0; if (at >= 0) { Main[at] = true; queue[t0++] = at; }
            while (h0 < t0) { int c = queue[h0++]; for (int k = 0; k < 8; k++) if ((links[c] >> k & 1) != 0 && !Main[c + step[k]]) { Main[c + step[k]] = true; queue[t0++] = c + step[k]; } }
        }
        // A jump may end here: nothing under the body, and it is not a closed yard where nobody could follow.
        public bool Lands(Vector2 p, float r)
        {
            Vector2 q = p; if (map.Resolve(ref q, r)) return false; int c = CellOf(p), ci = c % W, cj = c / W;
            for (int j = Mathf.Max(0, cj - 1); j <= Mathf.Min(H - 1, cj + 1); j++)
                for (int i = Mathf.Max(0, ci - 1); i <= Mathf.Min(W - 1, ci + 1); i++)
                    if (Main[j * W + i]) { Vector2 o = Center(j * W + i) - p; float d = o.magnitude; if (map.Ray(p, o.normalized, d, CityMap.Blocked) >= d) return true; }
            return false;
        }

        public Vector2 Center(int c) => new Vector2(map.Origin.x + c % W + 0.5f, map.Origin.y + c / W + 0.5f);
        public int CellOf(Vector2 p)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(p.x - map.Origin.x), 0, W - 1), j = Mathf.Clamp(Mathf.FloorToInt(p.y - map.Origin.y), 0, H - 1);
            return j * W + i;
        }
        public int NearestWalk(Vector2 p)
        {
            int c = CellOf(p); if (Walk[c]) return c;
            int ci = c % W, cj = c / W;
            for (int r = 1; r < 12; r++)
            {
                int best = -1; float bd = 1e9f;
                for (int j = Mathf.Max(0, cj - r); j <= Mathf.Min(H - 1, cj + r); j++)
                    for (int i = Mathf.Max(0, ci - r); i <= Mathf.Min(W - 1, ci + r); i++)
                        if (Walk[j * W + i]) { float d = (Center(j * W + i) - p).sqrMagnitude; if (d < bd) { bd = d; best = j * W + i; } }
                if (best >= 0) return best;
            }
            return -1;
        }

        public void Build(Vector2 from, int reach = Reach)
        {
            for (int k = 0; k < VisitedCount; k++) { Dist[Visited[k]] = Far; done[Visited[k]] = false; }
            VisitedCount = 0;
            int s = NearestWalk(from); if (s < 0) return;
            // Two queues, one per step length: each is sorted by itself, so the nearer head is always the nearest cell and every cell is handled once.
            int head = 0, tail = 0, headS = 0, tailS = 0, si = s % W, sj = s / W;
            Dist[s] = 0; Visited[VisitedCount++] = s; queue[tail++] = s;
            while (head < tail || headS < tailS)
            {
                int c = headS == tailS || head < tail && Dist[queue[head]] <= Dist[slant[headS]] ? queue[head++] : slant[headS++]; if (done[c]) continue; done[c] = true; int d0 = Dist[c], open = links[c];
                for (int k = 0; k < 8; k++)
                {
                    if ((open >> k & 1) == 0) continue; int o = c + step[k], d = d0 + (k > 3 ? 7 : 5); if (d >= Dist[o]) continue;
                    int i = o % W - si, j = o / W - sj; if (i > reach || i < -reach || j > reach || j < -reach) continue;
                    if (Dist[o] == Far) Visited[VisitedCount++] = o;
                    Dist[o] = d; if (k > 3) slant[tailS++] = o; else queue[tail++] = o;
                }
            }
        }

        public float Metres(Vector2 p) { int d = Dist[CellOf(p)]; return d >= Far ? 1e6f : d / 5f; }

        // Direction downhill towards the hero. Zero when there is no route.
        public Vector2 Dir(Vector2 p)
        {
            int c = CellOf(p), ci = c % W, cj = c / W, best = Dist[c]; Vector2 t = default; bool ok = false;
            for (int k = 0; k < 8; k++)
            {
                int i = ci + DX[k], j = cj + DZ[k];
                if (i < 0 || j < 0 || i >= W || j >= H) continue;
                int o = j * W + i;
                if (Dist[o] >= best || (k > 3 && Dist[c] < Far && (!Walk[cj * W + i] || !Walk[j * W + ci]))) continue;
                best = Dist[o]; t = Center(o); ok = true;
            }
            return ok ? (t - p).normalized : default;
        }
    }
}

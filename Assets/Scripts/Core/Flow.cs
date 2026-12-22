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
        public readonly bool[] Walk;
        public readonly int[] Dist;     // 5 per straight metre, 7 per diagonal
        public readonly int[] Visited; public int VisitedCount;
        readonly int[] queue; readonly bool[] queued;
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public Flow(CityMap m)
        {
            map = m; W = Mathf.FloorToInt(m.W * CityMap.Cell); H = Mathf.FloorToInt(m.H * CityMap.Cell);
            Walk = new bool[W * H]; Dist = new int[W * H]; Visited = new int[W * H]; queue = new int[W * H]; queued = new bool[W * H];
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++) { var p = Center(j * W + i); Walk[j * W + i] = !m.Resolve(ref p, 0.45f); Dist[j * W + i] = Far; }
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

        public void Build(Vector2 from)
        {
            for (int k = 0; k < VisitedCount; k++) Dist[Visited[k]] = Far;
            VisitedCount = 0;
            int s = NearestWalk(from); if (s < 0) return;
            int head = 0, tail = 0, n = queue.Length, si = s % W, sj = s / W;
            Dist[s] = 0; Visited[VisitedCount++] = s; queue[tail++] = s; queued[s] = true;
            while (head != tail)
            {
                int c = queue[head]; head = (head + 1) % n; queued[c] = false;
                int ci = c % W, cj = c / W, d0 = Dist[c];
                for (int k = 0; k < 8; k++)
                {
                    int i = ci + DX[k], j = cj + DZ[k];
                    if (i < 0 || j < 0 || i >= W || j >= H || i - si > Reach || si - i > Reach || j - sj > Reach || sj - j > Reach) continue;
                    int o = j * W + i; if (!Walk[o]) continue;
                    if (k > 3 && (!Walk[cj * W + i] || !Walk[j * W + ci])) continue; // no cutting corners
                    int d = d0 + (k > 3 ? 7 : 5);
                    if (d >= Dist[o]) continue;
                    if (Dist[o] == Far) Visited[VisitedCount++] = o;
                    Dist[o] = d;
                    if (!queued[o]) { queued[o] = true; queue[tail] = o; tail = (tail + 1) % n; }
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

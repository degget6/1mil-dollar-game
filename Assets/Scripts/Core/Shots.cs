using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // Heroes who fight from afar. Volt's bolt leaps from one enemy to the next; Raven fires short bursts that go through the crowd.
    // Every card of the sword works for them: strength, crits, speed, and the elements, which still count the blows. A longer blade means a longer shot that finds more enemies.
    public partial class Sim
    {
        public const int Bolts = 1, Bullets = 2;
        public bool Ranged => Kit.shot > 0; public float Far => Range + Kit.far; // how far a shot reaches, metres from the hero
        float Grown { get { float g = Range / B.sword.range; return g * g; } } // a blade gains enemies by its area, so do the leaps and the bodies in the way of one bullet

        // The nearest one in sight, those in front a little sooner, a boss sooner still: a blade cuts him together with the crowd around him. guard: whoever carries it was a target already; least: how close to the direction fwd he must be, a cosine.
        int Aimed(int guard, Vector2 fwd, float least)
        {
            int n = Find(Pos, Far), best = -1; float bd = 1e9f;
            for (int k = 0; k < n; k++)
            {
                ref Enemy e = ref E[found[k]]; if (guard > 0 && e.LastShot == guard) continue;
                Vector2 o = e.Pos - Pos; float m = o.magnitude, q = m - e.Radius; Vector2 u = m > 0.01f ? o / m : Face; if (Vector2.Dot(u, fwd) < least) continue;
                if (Vector2.Dot(u, Face) > 0) q -= 0.6f; if (e.Type == 4) q -= 2; if (q >= bd || Map.Ray(Pos, u, m, CityMap.Tall) < m - e.Radius) continue; bd = q; best = found[k];
            }
            return best;
        }
        // The moment a blade would have cut.
        void Loose(float mul)
        {
            float dmg = W(0, WS.Dmg) * this[Stat.SwordDmg] * mul, push = B.sword.knock * Kit.knock * this[Stat.Knock] * W(0, WS.Knock) * mul; struck.Clear();
            if (Kit.shot == Bolts) { Discharge(dmg, push); ElementStrike(Dir(SwingYaw), dmg); return; }
            volley = 0; volleyN = Kit.hits + (int)this[Stat.Extra]; volleyT = 0; volleyGap = Mathf.Min(Kit.gap, SwingT * 0.7f / volleyN); volleyGuard = nextId++;
            volleyDmg = dmg * (Kit.hits + 0.5f * (volleyN - Kit.hits)) / volleyN; volleyPush = push; /* one more bullet is worth half of one: the powder is shared */ Volley(0); ElementStrike(Dir(SwingYaw), dmg); // the elements once a blow, not once a bullet
        }
        void Discharge(float dmg, float push)
        {
            int cur = Aimed(0, default, -1); if (cur < 0) return; int guard = nextId++, leaps = Mathf.RoundToInt(Kit.hits * Grown) + (int)this[Stat.Extra]; Vector2 last = Pos; SwingYaw = YawOf(E[cur].Pos - Pos);
            for (int k = 0; k < leaps && cur >= 0; k++) { E[cur].LastShot = guard; Vector2 at = E[cur].Pos; struck.Add((cur, (at - last).normalized * push)); Emit(Ev.Zap, last, leaps, k, at); last = at; cur = Nearest(at, Kit.leap, guard); }
            for (int k = 0; k < struck.Count; k++) SwordHit(struck[k].Item1, dmg * Mathf.Pow(Kit.fall, k), struck[k].Item2);
        }
        int volley, volleyN, volleyGuard; float volleyT, volleyGap, volleyDmg, volleyPush; // the burst that is leaving the barrel now
        void Volley(float dt) { volleyT -= dt; while (volley < volleyN && volleyT <= 0) { Bullet(volley == 0); volley++; volleyT += volleyGap; } }
        readonly List<(float at, int i)> inLine = new List<(float, int)>();
        // One bullet: at somebody this burst has not aimed at yet, through as many as it can take.
        void Bullet(bool first)
        {
            Vector2 u = Dir(SwingYaw); int to = Aimed(volleyGuard, u, first ? -1 : 0.77f); if (to < 0) to = Aimed(0, u, 0.5f); if (to >= 0) { E[to].LastShot = volleyGuard; u = (E[to].Pos - Pos).normalized; if (first) SwingYaw = YawOf(u); }
            float len = Map.Ray(Pos, u, Far, CityMap.Tall), wide = Kit.leap * Mathf.Min(2, Mathf.Sqrt(Grown)); int most = Mathf.RoundToInt(Kit.pierce * Grown), n = Find(Pos + u * (len / 2), len / 2 + 0.5f); inLine.Clear();
            for (int k = 0; k < n; k++) { Vector2 o = E[found[k]].Pos - Pos; float along = Vector2.Dot(o, u), side = Mathf.Abs(o.x * u.y - o.y * u.x), r = E[found[k]].Radius; if (along > -0.4f && along < len + r && side < wide + r) inLine.Add((along, found[k])); }
            inLine.Sort((a, b) => a.at.CompareTo(b.at)); if (inLine.Count >= most) { len = Mathf.Max(0.6f, inLine[most - 1].at); inLine.RemoveRange(most, inLine.Count - most); }
            Emit(Ev.Gun, Pos, wide, volley, Pos + u * len); foreach (var (_, i) in inLine) { if (first) struck.Add((i, u)); SwordHit(i, volleyDmg, u * volleyPush); }
        }
        // Where the blow lands: in front of a blade, at the first target of a shot.
        Vector2 Mark(float near) { if (!Ranged || struck.Count == 0) return Pos + Dir(SwingYaw) * near; Vector2 o = E[struck[0].Item1].Pos - Pos; return Pos + o.normalized * Mathf.Min(o.magnitude, 6); }

        // ---------- the same cards, told in the words of this weapon ----------
        Balance.Word Said(string id) => Kit.words == null ? null : System.Array.Find(Kit.words, w => w.id == id);
        static string Or(string own, string usual) => string.IsNullOrEmpty(own) ? usual : own;
        public string NameOf(string id, string usual) => Or(Said(id)?.name, usual); public string TextOf(string id, string usual) => Or(Said(id)?.text, usual); public string IconOf(string id, string usual) => Or(Said(id)?.icon, Ranged && usual == "icon_blade" ? Said("sword")?.icon ?? usual : usual); // a card about strength shows a blade: his own weapon instead
    }
}

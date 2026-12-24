using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The tram depot: the bell rings, a tram leaves the hangar, runs once round its loop and hits everybody on the rails, her and the crowd. Other places have no Lv.tram and never come here.
    public partial class Sim
    {
        public float TramAt = -1, TramIn; public int TramKills; // metres the front has gone, minus = the car stands inside; seconds till it leaves
        readonly List<int> runOver = new List<int>(); // big ones it has already hit on this round, -1 = her; the blows of the crowd do not save her from it
        public bool TramOut => Lv.tram > 0 && TramAt >= 0; public float TramSpeed => B.tram.speed;
        // The middle of the car whose front has gone so far: it stands on two pairs of wheels, so it cuts the corners a little.
        public static Vector2 Car(float front, out Vector2 dir) { Vector2 a = TramWay.At(front - 2, out _), b = TramWay.At(front - 2 * TramWay.Half + 2, out _); dir = (a - b).normalized; return (a + b) / 2; }
        // Seconds until the front comes to this place, 99 when it is not on the rails or nothing comes. The last car length counts as zero.
        public float TramDue(Vector2 p, float more = 0.6f)
        {
            if (Lv.tram <= 0 || TramWay.Near(p, out float s) > TramWay.Wide + more) return 99; float gone = TramOut ? TramAt : -Mathf.Max(0, TramIn) * B.tram.speed;
            return s - gone > 0 ? (s - gone) / B.tram.speed : s - gone > -2 * TramWay.Half - 1 ? 0 : 99;
        }
        void TramTick(float dt)
        {
            if (Lv.tram <= 0) return; var t = B.tram;
            if (TramAt < 0)
            {
                float was = TramIn; TramIn -= dt; if (was > t.bell && TramIn <= t.bell) Emit(Ev.TramBell, TramWay.At(TramWay.Mouth, out _));
                if (TramIn <= 0) { TramAt = 0; runOver.Clear(); } return;
            }
            TramAt += t.speed * dt; if (TramAt >= TramWay.Length + 2 * TramWay.Half) { TramAt = -1; TramIn = Mathf.Max(t.bell + 1, Lv.tram - TramWay.Length / t.speed); return; }
            Vector2 at = Car(TramAt, out var dir), side = new Vector2(dir.y, -dir.x);
            for (int i = 0; i < EN; i++)
            {
                ref Enemy e = ref E[i]; Vector2 o = e.Pos - at; if (e.Hp <= 0 || o.sqrMagnitude > 90) continue; float a = Vector2.Dot(o, dir), c = Vector2.Dot(o, side); if (Mathf.Abs(a) > TramWay.Half + e.Radius * 0.6f || Mathf.Abs(c) > TramWay.Wide + e.Radius * 0.6f) continue;
                bool big = e.Type == 4 || e.Champion || e.Elite; if (big && runOver.Contains(e.Id)) continue; float hit = big ? Mathf.Min(e.Hp, e.MaxHp * (e.Type == 4 ? t.boss : t.elite)) : e.Hp; if (big) runOver.Add(e.Id);
                e.Hp -= hit; e.Flash = 1; if (e.Type != 4) e.Push += dir * 9 + side * ((c < 0 ? -1 : 1) * 7); if (e.Hp <= 0) TramKills++; Emit(Ev.TramHit, e.Pos, hit, e.Type, dir);
            }
            Vector2 h = Pos - at; float ha = Vector2.Dot(h, dir), hc = Vector2.Dot(h, side), w = TramWay.Wide + B.hero.radius; if (Mathf.Abs(ha) > TramWay.Half + B.hero.radius || Mathf.Abs(hc) >= w) return;
            float s = hc < 0 ? -1 : 1, hp = HurtBy[15]; if (ha > TramWay.Half - 2 && !runOver.Contains(-1)) { HurtT = 0; Hurt(t.dmg * DmgMul, at, 15); if (HurtBy[15] > hp) { runOver.Add(-1); Vel = side * (s * 15) + dir * 6; Emit(Ev.TramHit, Pos, 0, 9, dir); } }
            if (Air < B.hero.chargeClear) { Map.Move(ref Pos, side * (s * (w - Mathf.Abs(hc))), B.hero.radius); if (Grounded) ground = Pos; } // nobody stands inside the car: she slides off its side
        }
    }
}

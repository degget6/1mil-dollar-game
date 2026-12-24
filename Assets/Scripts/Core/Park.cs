using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public struct Wall { public Vector2 Pos, Dir; public float T; public int By; } // of a mime: Dir = across the wall, By = the mime who holds it; solid from Sim.WallWarn on

    // The amusement park: four special clowns on top of the usual five bodies, and what the Director does. Other cities have no Lv.extra and never come here.
    public partial class Sim
    {
        public const int Stilt = 4, Mime = 5, Doll = 6, Balloon = 7, Leaper = 9; // roles with their own row in Lv.extra
        readonly int[] rowOf = new int[16]; // role -> row of Lv.extra
        public readonly List<Wall> Walls = new List<Wall>(); public Vector2 Look; // Look: where the player looks, for the dolls
        public float StickT, DarkT; bool dimmed; // seconds left in the candy, seconds left without light
        public float WallWarn => B.park.wallWarn; public float WallHalf => B.park.wallHalf;
        // The row of numbers of this very enemy. Type stays the body family, so old code and old pictures still have something to show.
        public Balance.Enemy Foe(in Enemy e) => e.Role < Stilt ? Foes[e.Type] : Lv.extra[rowOf[e.Role]];
        public int LookOf(in Enemy e) => e.Role < Stilt ? e.Type : 5 + rowOf[e.Role]; // which picture of the crowd of this city
        public static int By(in Enemy e) => e.Role < Stilt ? e.Type : 4 + e.Role; // in HurtBy: 8 stilts, 9 mime, 10 doll, 11 balloon, 12 ride or falling rock, 13 leaper, 14 the dust of the hunt
        public static bool Marks(in Enemy e) => e.Type == 2 || e.Role == Stilt || e.Role == Balloon; // hits a marked spot, not the hero
        public static float Blow(in Enemy e, Balance.Enemy d) => d.attack * (e.Role == Balloon ? 0.98f : 0.5f); // when the blow lands; a balloon bursts at the very end of its swelling
        float Area(in Enemy e) { float a = Foe(e).area; return a > 0 ? a : BruteR * e.Scale; }

        bool Special(int i)
        {
            if (Lv.extra == null || Lv.extra.Length == 0) return false; float z = Rng.F();
            for (int k = 0; k < Lv.extra.Length; k++) if (Danger >= Lv.extra[k].from) { if (z < Lv.extra[k].share) { SetRole(i, Lv.extra[k].role); return true; } z -= Lv.extra[k].share; }
            if (E[i].Type == 1 && Rng.F() < roles[0]) SetRole(i, Flanker); return true;
        }

        // A doll moves only behind her back. In the dark she sees them only close by.
        bool Watched(in Enemy e, Vector2 dir, float dist) => e.Sees && dist < (DarkT > 0 ? 7 : 24) && Vector2.Dot(-dir, Look) > 0.5f;

        // The leaper of the moon: marks the place, flies there, stomps, then gets its breath back.
        public const float LeapWarn = 0.45f, LeapTime = 0.85f, LeapTired = 1.1f;
        // Where her clip is: crouches while the circle is marked, is in the air during the leap, lands with the stomp. The hop itself is in the clip.
        public static float LeapPose(in Enemy e) => e.Mode == 1 ? 0.2f * Mathf.Clamp01(e.ModeT / LeapWarn) : e.Mode == 2 ? Mathf.Lerp(0.2f, 0.6f, e.ModeT / LeapTime) : Mathf.Lerp(0.6f, 1, e.ModeT / 0.5f);
        bool Hop(ref Enemy e, float dt, Vector2 dir, float dist, ref Vector2 want, ref float speed)
        {
            if (e.Role != Leaper) return false; float r = Foe(e).area;
            if (e.Mode == 0)
            {
                if (e.Cool > 0 || !e.Sees || dist < 3 || dist > 12) return false; int marks = 0; foreach (var w in Warns) if (w.By > 0) marks++; if (marks > 3) return false; // more circles than that cannot be read
                Vector2 at = Pos + Vel * 0.5f; if (!Map.Free(at)) at = Pos; e.Mode = 1; e.ModeT = 0; e.Struck = false; e.Aim = at; Warns.Add(new Warn { Pos = at, R = r, Max = LeapWarn + LeapTime, By = e.Id });
            }
            if (e.Mode < 3 && e.ModeT > 0 && e.Atk <= 0) { e.Mode = 3; e.ModeT = 0; } // stunned in between: the leap is off
            e.ModeT += dt; if (e.Mode < 3) e.Atk = Mathf.Min(0.3f, 0.001f + e.ModeT);
            if (e.Mode == 1 && e.ModeT >= LeapWarn) { e.Mode = 2; e.ModeT = 0; Emit(Ev.Leap, e.Pos); }
            else if (e.Mode == 2)
            {
                Vector2 to = e.Aim - e.Pos; float left = Mathf.Max(0.05f, LeapTime - e.ModeT); want = to.normalized; speed = Mathf.Min(18, to.magnitude / left); e.Vel = want * speed;
                if (e.ModeT >= LeapTime) { e.Mode = 3; e.ModeT = 0; e.Atk = 0; e.Vel = want = default; Emit(Ev.Stomp, e.Pos, r); if ((Pos - e.Pos).magnitude < r + 0.15f) Hurt(Foe(e).dmg * Weak(e) * DmgMul, e.Pos, By(e)); }
            }
            else if (e.Mode == 3 && e.ModeT > LeapTired) { e.Mode = 0; e.ModeT = 0; e.Cool = Rng.Range(3, 5.5f); return false; }
            return true;
        }

        // Puts an unseen wall across her way and holds it. True while he only stands and holds.
        bool Pantomime(ref Enemy e, float dt, Vector2 dir, float dist)
        {
            var p = B.park; if (e.Role != Mime) return false;
            if (e.Mode == 0)
            {
                if (e.Cool > 0 || !e.Sees || dist < 3 || dist > 11 || !Grounded || Vel.sqrMagnitude < 9 || Walls.Count >= p.walls) return false;
                Vector2 u = Vel.normalized, at = Pos + u * (B.hero.speed * this[Stat.Speed] * (p.wallWarn + 0.1f)); if (!Map.Free(at)) return false;
                Walls.Add(new Wall { Pos = at, Dir = u, By = e.Id }); Emit(Ev.Wall, at, YawOf(u)); e.Mode = 1; e.ModeT = 0;
            }
            e.ModeT += dt; if (e.ModeT > p.wallWarn + p.wallTime) { e.Mode = 0; e.ModeT = 0; e.Cool = Rng.Range(p.wallPause, p.wallPause * 1.7f); return false; }
            return dist > 2;
        }
        // A jump passes over the wall, a dash breaks it, walking stops at it.
        void Bump(Vector2 was)
        {
            for (int i = Walls.Count - 1; i >= 0; i--)
            {
                var w = Walls[i]; if (w.T < B.park.wallWarn || High) continue; Vector2 o = Pos - w.Pos; if (Mathf.Abs(o.x * w.Dir.y - o.y * w.Dir.x) > B.park.wallHalf + B.hero.radius) continue;
                float side = Vector2.Dot(was - w.Pos, w.Dir) >= 0 ? 1 : -1, now = Vector2.Dot(o, w.Dir) * side; if (now >= 0.45f) continue;
                if (DashT > 0) { Walls.RemoveAt(i); Emit(Ev.WallBreak, w.Pos); continue; }
                float into = Vector2.Dot(Vel, w.Dir) * side; if (into < -2) Emit(Ev.WallHit, Pos); if (into < 0) Vel -= w.Dir * (into * side);
                Vector2 p = Pos + w.Dir * (side * (0.45f - now)); Pos = Map.Free(p) ? p : was; if (Grounded) ground = Pos;
            }
        }
        void ParkTick(float dt)
        {
            StickT -= dt; DarkT -= dt;
            for (int i = Walls.Count - 1; i >= 0; i--) { var w = Walls[i]; w.T += dt; bool held = false; for (int k = 0; k < EN && !held; k++) held = E[k].Id == w.By && E[k].Hp > 0; if (!held || w.T > B.park.wallWarn + B.park.wallTime) Walls.RemoveAt(i); else Walls[i] = w; }
        }

        // ---------- the Director ----------
        void Whip(ref Enemy e, float dmg)
        {
            float len = Chief.whip; Vector2 o = Pos - e.Pos; Emit(Ev.Whip, e.Pos, len, 0, e.Aim); float a = Vector2.Dot(o, e.Aim);
            if (a > 0 && a < len + 0.3f && Mathf.Abs(o.x * e.Aim.y - o.y * e.Aim.x) < WhipR + 0.2f) Hurt(dmg, e.Pos, 4); // low: a jump clears it
        }
        const float WhipR = 0.9f;
        // Even: the coaster runs through a marked line, odd: a carousel swings around a marked circle. The Dispatcher has only lines, his trams run through them.
        void Rides(int n, float dmg)
        {
            var b = Chief;
            for (int k = 0; k < n; k++)
            {
                float wait = b.rideWarn + k * 0.35f; bool line = k % 2 == 0 || b.lines > 0; Vector2 at = Pos + (k == 0 ? Vel * 0.5f : Dir(Rng.F() * 360) * Rng.Range(1.5f, 4)), u = line ? Dir(Rng.F() * 360) : default; float r = line ? b.rideR * 0.45f : b.rideR;
                Shots.Add(new Projectile { Kind = Shot.Ride, Id = nextId++, Pos = at, Vel = u, Life = wait, Radius = r, Damage = dmg * b.rideDmg });
                Warns.Add(line ? new Warn { Pos = at - u * (RideLen / 2), Dir = u, R = r, Max = wait, Kind = 1, Len = RideLen } : new Warn { Pos = at, R = r, Max = wait });
            }
        }
        // The Commander of the moon calls stones from the sky: one where she runs, the others around her.
        void Rocks(int n, float dmg)
        {
            for (int k = 0; k < n; k++)
            {
                float wait = Chief.rideWarn + k * 0.2f; Vector2 at = Pos + (k == 0 ? Vel * 0.5f : Dir(Rng.F() * 360) * Rng.Range(2, 8));
                Shots.Add(new Projectile { Kind = Shot.Ride, Id = nextId++, Slot = 1, Pos = at, Life = wait, Radius = Chief.rideR, Damage = dmg * Chief.rideDmg }); Warns.Add(new Warn { Pos = at, R = Chief.rideR, Max = wait });
            }
        }
        public const float RideLen = 26;
        public static bool Under(in Projectile q, Vector2 p, float more) { Vector2 o = p - q.Pos; return q.Vel == default ? o.magnitude < q.Radius + more : Mathf.Abs(Vector2.Dot(o, q.Vel)) < RideLen / 2 && Mathf.Abs(o.x * q.Vel.y - o.y * q.Vel.x) < q.Radius + more; }
        void Ride(in Projectile q)
        {
            Emit(Ev.Ride, q.Pos, q.Radius, q.Slot > 0 ? 2 : q.Vel == default ? 1 : 0, q.Vel); if (!Under(q, Pos, 0.15f)) return;
            float hp = Hp; Hurt(q.Damage, q.Pos, 12); if (Hp < hp && DashT <= 0) Vel = (q.Vel == default ? (Pos - q.Pos).normalized : q.Vel) * 16; // thrown aside
        }
    }
}

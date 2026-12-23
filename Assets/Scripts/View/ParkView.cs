using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The park and the moon: walls of the mimes, rides and falling rocks, the whip, leaps, and the trail of her own jump.
    public partial class FxView
    {
        struct Pass { public Vector2 Pos, Dir; public float R, T; public int Kind; } // what goes on after the blow: 0 the coaster leaves, 1 the carousel lifts off, 2 nothing left but dust
        readonly List<Pass> passes = new List<Pass>(); Batch pane, car, wagon, wheel, stone; float trailT; const float Rush = .28f; // the coaster needs so long for half of its line
        void MakePark() { var a = GameAssets.I; pane = new Batch(Shapes.Pane(), a.toonGlow); car = new Batch(Shapes.Loco(), a.toonGlow, null, null, true); wagon = new Batch(Shapes.Wagon(), a.toonGlow, null, null, true); wheel = new Batch(Shapes.Carousel(), a.toonGlow, null, null, true); stone = new Batch(Shapes.Rock("#aeb0bc", 1), a.toon, null, null, true); }
        void ParkEvent(Event e, Vector3 at, float calm)
        {
            switch (e.Kind)
            {
                case Ev.Wall: Snd("shield_on", e.A, .35f, 1.5f); break;
                case Ev.WallHit: Snd("guard_hit_1", e.A, .5f, .8f, .25f); Burst(add, at, 5, Pal.Blue, 3, .12f, .3f); break;
                case Ev.WallBreak: Snd("guard_break", e.A, .8f, 1.2f); Jolt(.25f, e.A); Burst(add, at, 26, Pal.Blue, 6, .16f, .5f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = 2.4f, Life = .35f, Col = Pal.Blue * calm }); break;
                case Ev.Burst: Snd("explosion", e.A, .6f, 1.4f); Jolt(.3f, e.A); for (int k = 0; k < 4; k++) Burst(add, at, 8, k == 0 ? Pal.Pink : k == 1 ? Pal.Yellow : k == 2 ? Pal.Xp : Pal.Good, 6, .2f, .6f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.25f, Life = .4f, Col = Pal.Pink * 1.3f * calm }); break;
                case Ev.Whip: { Snd("swing_3", e.A, .9f, .6f); Snd("zap", e.A, .4f, .7f); Jolt(.4f, e.A); var d = new Vector2(e.B.x, e.B.y); for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Beam, Pos = W(e.A, 1.4f - k * .9f), To = W(e.A + d * e.V, .35f), Size = .3f, Life = .28f, P1 = 5, P2 = k * 9, P3 = 2, Col = Pal.Danger * 1.5f }); Burst(add, W(e.A + d * e.V, .3f), 12, Pal.Warm, 5, .14f, .35f); break; }
                case Ev.Ride:
                    Snd("boss_slam", e.A, .8f, e.N == 2 ? .8f : 1.1f); Jolt(e.N == 2 ? .4f : .55f, e.A); passes.Add(new Pass { Pos = e.A, Dir = e.B, R = e.V, Kind = e.N }); if (e.N > 0) { fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.3f, Life = .45f, Col = Pal.Danger * 1.4f * calm }); Skirt(W(e.A, .1f), 18, Pal.Hex(e.N == 2 ? "#b9bcc8" : "#8a84b8", .6f), 5, .7f, .7f); }
                    break;
                case Ev.LightsOut: AudioHub.Play("shield_off", .9f, .6f); Say?.Invoke("Директор вимкнув світло!", Pal.Danger); break;
                case Ev.Leap: Snd("jump_2", e.A, .4f, .7f); Skirt(W(e.A, .08f), 7, Pal.Hex("#b9bcc8", .5f), 2.4f, .4f, .5f); break;
                case Ev.Stomp: Snd("land_heavy", e.A, .5f, 1.1f); Jolt(.2f, e.A); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.3f, Life = .35f, Col = Pal.Danger * 1.2f * calm }); Skirt(W(e.A, .1f), 12, Pal.Hex("#b9bcc8", .6f), 4, .6f, .6f); break;
                case Ev.HuntOn: Say?.Invoke("Полювання на рекорд! Протримайся якомога довше", Pal.Yellow); AudioHub.Play("sky", .9f); break;
            }
        }
        void DrawPark(float dt, float tm)
        {
            if (pane == null) MakePark();
            foreach (var w in s.Walls)
            {
                bool solidNow = w.T > s.WallWarn; float k = Mathf.Clamp01(w.T / s.WallWarn), near = Mathf.InverseLerp(9, 2, (w.Pos - s.Pos).magnitude); var turn = Quaternion.LookRotation(new Vector3(w.Dir.x, 0, w.Dir.y));
                pane.Add(Matrix4x4.TRS(W(w.Pos), turn, new Vector3(s.WallHalf, 2.3f * k, 1))); b[4].Add(Matrix4x4.TRS(W(w.Pos, .12f) - turn * Vector3.right * s.WallHalf, turn * Quaternion.Euler(0, 90, 0), new Vector3(.25f, 1, s.WallHalf * 2)), Glow(Pal.Blue, solidNow ? .8f + near : .35f), new Vector4(1, s.WallHalf * 2, 0, 0));
            }
            foreach (var q in s.Shots) if (q.Kind == Shot.Ride) Ride(q.Pos, q.Vel, q.Radius, -q.Life, q.Slot > 0 ? 2 : q.Vel == default ? 1 : 0, tm);
            for (int i = passes.Count - 1; i >= 0; i--) { var p = passes[i]; p.T += dt; if (p.T > .8f) { passes.RemoveAt(i); continue; } passes[i] = p; if (p.Kind < 2) Ride(p.Pos, p.Dir, p.R, p.T, p.Kind, tm); }
            if (s.StickT > 0 && Random.value < dt * 30) Burst(solid, W(s.Pos, .2f), 1, Pal.Hex("#ff9ad8", .8f), 1, .4f, .5f);
            trailT -= dt; if ((!s.Grounded || s.DashT > 0) && trailT <= 0 && s.Phase == Phase.Running) { trailT = s.DashT > 0 ? .02f : .05f; if (s.DashT > 0 && s.Grounded) Burst(solid, W(s.Pos, .1f), 2, Pal.Hex("#8a84b8", .45f), 1.4f, .5f, .45f); else Burst(add, W(s.Pos, s.Air + .15f), 1, Pal.Element[s.Element] * .6f, .5f, .1f, .45f); }
        }
        // at: seconds to (minus) or after the blow.
        void Ride(Vector2 pos, Vector2 dir, float r, float at, int kind, float tm)
        {
            if (kind == 0)
            {
                if (at < -Rush || at > Rush) return; var turn = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)); float go = at / Rush * Sim.RideLen / 2, size = r * 1.15f, end = Mathf.Clamp01((Rush - Mathf.Abs(at)) * 14);
                for (int k = 0; k < 4; k++) { float z = go - k * size * 1.25f; if (z < -Sim.RideLen / 2) break; Vector3 p = W(pos + dir * z, .05f); (k == 0 ? car : wagon).Add(Matrix4x4.TRS(p, turn, Vector3.one * size * end)); }
                b[2].Add(Matrix4x4.TRS(W(pos + dir * go, 1), Q, Vector3.one * 3), Glow(Pal.Yellow, .5f));
            }
            else if (kind == 1) { float up = at < 0 ? -at * 11 : at * at * 30; if (up < 14) wheel.Add(Matrix4x4.TRS(W(pos, .1f + up), Quaternion.Euler(0, tm * 260, 0), Vector3.one * r)); }
            else if (at < 0) { Vector3 p = W(pos, .3f - at * 26) + new Vector3(at * 7, 0, at * 3); stone.Add(Matrix4x4.TRS(p, Quaternion.Euler(tm * 190, tm * 130, 0), Vector3.one * r * .62f)); if (at > -.8f) b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * r * 1.5f), Glow(Pal.Fire, .5f)); }
        }
        void FlushPark() { pane.Flush(); car.Flush(); wagon.Flush(); wheel.Flush(); stone.Flush(); }
    }
}

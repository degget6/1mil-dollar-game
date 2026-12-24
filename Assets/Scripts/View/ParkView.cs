using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The park, the moon and the night moths: walls of the mimes, rides and falling rocks, the whip, leaps, and the trail of her own jump.
    public partial class FxView
    {
        struct Pass { public Vector2 Pos, Dir; public float R, T; public int Kind; } // what goes on after the blow: 0 the coaster leaves, 1 the carousel lifts off, 2 nothing left but dust
        readonly List<Pass> passes = new List<Pass>(); Batch pane, car, wagon, wheel, stone, juggle, wingL, wingR; Batch[] hurled; float trailT; const float Rush = .28f; // the coaster needs so long for half of its line
        void MakePark() { var a = GameAssets.I; pane = new Batch(Shapes.Pane(), a.toonGlow); car = new Batch(Shapes.Loco(), a.toonGlow, null, null, true); wagon = new Batch(Shapes.Wagon(), a.toonGlow, null, null, true); wheel = new Batch(Shapes.Carousel(), a.toonGlow, null, null, true); wingL = new Batch(Shapes.MothWing(true), a.toonGlow); wingR = new Batch(Shapes.MothWing(false), a.toonGlow); stone = new Batch(Shapes.Rock("#aeb0bc", 1), a.toon, null, null, true); juggle = new Batch(Shapes.Ball("#ff8cc8", "#ff2f7a"), a.toonGlow, null, null, true); hurled = System.Array.ConvertAll(a.hurled ?? new Mesh[0], m => m ? new Batch(m, a.toon, null, null, true) : null); }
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
                case Ev.Throw: Snd("swing_4", e.A, 1, .5f); Snd("boss_roar", e.A, .5f, 1.3f); break;
                case Ev.Sweep: Snd("swing_3", e.A, 1, .45f); Jolt(.6f, e.A); for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .3f + k * .9f), Size = e.V * (1.35f - k * .15f), Life = .4f + k * .1f, Col = Pal.Danger * 1.5f * calm }); Skirt(W(e.A, .1f), 26, Pal.Hex("#5b4f78", .7f), 8, .9f, .7f); break;
                case Ev.LightsOut: AudioHub.Play("shield_off", .9f, .6f); Say?.Invoke("Директор вимкнув світло!", Pal.Danger); break;
                case Ev.Leap: Snd("jump_2", e.A, .4f, .7f); Skirt(W(e.A, .08f), 7, Pal.Hex("#b9bcc8", .5f), 2.4f, .4f, .5f); break;
                case Ev.Stomp: Snd("land_heavy", e.A, .5f, 1.1f); Jolt(.2f, e.A); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.3f, Life = .35f, Col = Pal.Danger * 1.2f * calm }); Skirt(W(e.A, .1f), 12, Pal.Hex("#b9bcc8", .6f), 4, .6f, .6f); break;
                case Ev.Dust: Burst(add, at, 9, Pal.Lunar, 4, .12f, .35f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .5f), Size = e.V, Life = .22f, Col = Pal.Violet * .7f * calm }); break;
                case Ev.Storm: Say?.Invoke("Місячний пил стискає коло! Тримайся всередині", Pal.Danger); AudioHub.Play("sky", .9f, .7f); break;
                case Ev.HuntOn: Say?.Invoke("Полювання на рекорд! Протримайся якомога довше", Pal.Yellow); AudioHub.Play("sky", .9f); break;
            }
        }
        void DrawPark(float dt, float tm)
        {
            if (pane == null) MakePark(); DrawTram(dt); if (crowd.Held > 0 && Thing != null) { Thing.Add(Matrix4x4.TRS(crowd.Hand, crowd.HandTurn, Vector3.one * InHand * crowd.Held)); if (s.Place == 2) b[2].Add(Matrix4x4.TRS(crowd.Hand, Q, Vector3.one * 2.4f * crowd.Held), Glow(Pal.Bolt, .5f)); }
            foreach (var w in s.Walls)
            {
                bool solidNow = w.T > s.WallWarn; float k = Mathf.Clamp01(w.T / s.WallWarn), near = Mathf.InverseLerp(9, 2, (w.Pos - s.Pos).magnitude); var turn = Quaternion.LookRotation(new Vector3(w.Dir.x, 0, w.Dir.y));
                pane.Add(Matrix4x4.TRS(W(w.Pos), turn, new Vector3(s.WallHalf, 2.3f * k, 1))); b[4].Add(Matrix4x4.TRS(W(w.Pos, .12f) - turn * Vector3.right * s.WallHalf, turn * Quaternion.Euler(0, 90, 0), new Vector3(.25f, 1, s.WallHalf * 2)), Glow(Pal.Blue, solidNow ? .8f + near : .35f), new Vector4(1, s.WallHalf * 2, 0, 0));
            }
            foreach (var q in s.Shots) if (q.Kind == Shot.Ride && q.Slot == 2) Thrown(q, tm); else if (q.Kind == Shot.Ride) Ride(q.Pos, q.Vel, q.Radius, -q.Life, q.Slot > 0 ? 2 : q.Vel == default ? 1 : 0, tm);
            for (int i = passes.Count - 1; i >= 0; i--) { var p = passes[i]; p.T += dt; if (p.T > .8f) { passes.RemoveAt(i); continue; } passes[i] = p; if (p.Kind < 2) Ride(p.Pos, p.Dir, p.R, p.T, p.Kind, tm); }
            for (int i = 0; i < s.Moths.Count; i++)
            {
                var q = s.Moths[i]; Vector3 p = W(q.Pos, 1.3f + .22f * Mathf.Sin(tm * 3 + i * 2)) + Vector3.up * s.Air * (q.Left > 0 ? 0 : 1); var turn = Quaternion.Euler(q.Left > 0 ? 12 : 0, q.Vel.sqrMagnitude > .1f ? Mathf.Atan2(q.Vel.x, q.Vel.y) * Mathf.Rad2Deg : i * 70, 0); float flap = 48 * Mathf.Sin(tm * (q.Left > 0 ? 42 : 24) + i);
                wingR.Add(Matrix4x4.TRS(p, turn * Quaternion.Euler(0, 0, flap), Vector3.one * 1.25f)); wingL.Add(Matrix4x4.TRS(p, turn * Quaternion.Euler(0, 0, 180 - flap), Vector3.one * 1.25f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .8f), Glow(Pal.Violet, q.Left > 0 ? .7f : .4f));
                if (q.Left > 0 && Random.value < dt * 26) Burst(add, p, 1, Pal.Lunar * .8f, .4f, .09f, .5f);
            }
            if (s.Flutters && s.DashT > 0) { float r = s.DustR; for (int k = 0; k < 3; k++) if (Random.value < dt * 60) { Vector2 at = s.Pos + Random.insideUnitCircle * r; Burst(k == 0 ? add : solid, W(at, .2f + Random.value), 1, k == 0 ? Pal.Lunar : Pal.Hex("#9b86e8", .4f), .7f, k == 0 ? .1f : .55f, 1.1f); } b[1].Add(Matrix4x4.TRS(W(s.Pos, .12f), Q, Vector3.one * r), Glow(Pal.Violet, .8f), new Vector4(.9f, 0, 0, 0)); }
            if (s.StickT > 0 && Random.value < dt * 30) Burst(solid, W(s.Pos, .2f), 1, Pal.Hex("#ff9ad8", .8f), 1, .4f, .5f);
            if (s.Flutters && s.Phase == Phase.Running && s.Vel.magnitude > 1 && Random.value < dt * 16) Burst(add, W(s.Pos - s.Face * .35f, s.Air + .5f + Random.value * .8f), 1, Pal.Lunar * .8f, .35f, .08f, .9f); // dust from her wings
            DrawDust(dt);
            trailT -= dt; if ((!s.Grounded || s.DashT > 0) && trailT <= 0 && s.Phase == Phase.Running) { trailT = s.DashT > 0 ? .02f : .05f; if (s.DashT > 0 && s.Grounded) Burst(solid, W(s.Pos, .1f), 2, Pal.Hex("#8a84b8", .45f), 1.4f, .5f, .45f); else Burst(add, W(s.Pos, s.Air + .15f), 1, Pal.Element[s.Element] * .6f, .5f, .1f, .45f); }
        }
        // The wall of dust that ends the hunt: only the part of the circle near her.
        void DrawDust(float dt)
        {
            float edge = s.DustEdge; if (edge > 1e8f) return; Color dust = Pal.Hex("#c8bfe0", .55f); if (s.InDust) for (int k = 0; k < 3; k++) if (Random.value < dt * 40) Burst(solid, W(s.Pos + Random.insideUnitCircle * 5, Random.value * 2.2f), 1, dust, 1, .9f, .8f);
            Vector2 o = s.Pos - s.DoorPos; if (edge < 1 || Mathf.Abs(o.magnitude - edge) > 45) return; float at = Mathf.Atan2(o.x, o.y), step = 3 / Mathf.Max(edge, 3);
            for (int k = -14; k <= 14; k++)
            {
                float a = at + k * step; if (Mathf.Abs(k * step) > Mathf.PI) continue; Vector2 d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), p = s.DoorPos + d * edge, side = new Vector2(d.y, -d.x);
                b[4].Add(Matrix4x4.TRS(W(p - side * 1.6f, .14f), Quaternion.LookRotation(new Vector3(side.x, 0, side.y)), new Vector3(.45f, 1, 3.2f)), Glow(Pal.Danger, 1), new Vector4(1, 3.2f, 0, 0));
                if (Random.value < dt * 9) Burst(solid, W(p + d * Random.value * 1.5f + side * Random.Range(-1.5f, 1.5f), Random.value * 3), 1, dust, .8f, 1.5f, 1.3f);
            }
        }
        // at: seconds to (minus) or after the blow.
        // What the boss threw: a taxi in the city, a gear of the tower clock in the old town, plasma in the city of robots, a juggler's ball in the park, a meteor on the Moon, a trolley in the shopping centre. It grows in his hand and flies on from there.
        const float InHand = 1.35f; Batch Thing => hurled != null && s.Place < hurled.Length ? hurled[s.Place] : null;
        void Thrown(in Projectile q, float tm)
        {
            float k = Mathf.Clamp01(q.T / (q.T + Mathf.Max(0, q.Life))); Vector3 from = W(q.To, 3.2f); if ((crowd.Hand - from).sqrMagnitude < 6) from = crowd.Hand; Vector3 p = Vector3.Lerp(from, W(q.Pos, .3f), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 3.2f; var turn = Quaternion.Euler(tm * 420 + q.Id * 40, q.Id * 67, tm * 150); float size = q.Radius * Mathf.Lerp(.35f, 1, k * 4); // small in his hand, whole a moment later
            if (Thing != null) Thing.Add(Matrix4x4.TRS(p, crowd.HandTurn * Quaternion.Euler(q.T * 400, q.T * 90, q.T * 170), Vector3.one * Mathf.Lerp(InHand, q.Radius * .95f, k * 4)));
            else if (s.Place == 0) scooter.Add(Matrix4x4.TRS(p, turn, Vector3.one * size * .62f)); else if (s.Place == 2) ball.Add(Matrix4x4.TRS(p, turn, Vector3.one * size * .5f)); else if (s.Place == 3) juggle.Add(Matrix4x4.TRS(p, turn, Vector3.one * size * .5f)); else stone.Add(Matrix4x4.TRS(p, turn, Vector3.one * size * .7f));
            b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * size * 1.5f), Glow(s.Place == 2 ? Pal.Bolt : s.Place is 3 or 5 ? Pal.Pink : Pal.Danger, .5f));
        }
        void Ride(Vector2 pos, Vector2 dir, float r, float at, int kind, float tm)
        {
            if (kind == 0)
            {
                if (at < -Rush || at > Rush) return; var turn = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)); float go = at / Rush * Sim.RideLen / 2, size = r * 1.15f, end = Mathf.Clamp01((Rush - Mathf.Abs(at)) * 14); if (tram != null && s.Lv.tram > 0) { tram.Add(Matrix4x4.TRS(W(pos + dir * go, .05f), turn, Vector3.one * 1.3f * end)); b[2].Add(Matrix4x4.TRS(W(pos + dir * (go + 7.6f), 1.5f), Q, Vector3.one * 5), Glow(Pal.Yellow, .6f)); return; }
                for (int k = 0; k < 4; k++) { float z = go - k * size * 1.25f; if (z < -Sim.RideLen / 2) break; Vector3 p = W(pos + dir * z, .05f); (k == 0 ? car : wagon).Add(Matrix4x4.TRS(p, turn, Vector3.one * size * end)); }
                b[2].Add(Matrix4x4.TRS(W(pos + dir * go, 1), Q, Vector3.one * 3), Glow(Pal.Yellow, .5f));
            }
            else if (kind == 1) { float up = at < 0 ? -at * 11 : at * at * 30; if (up < 14) wheel.Add(Matrix4x4.TRS(W(pos, .1f + up), Quaternion.Euler(0, tm * 260, 0), Vector3.one * r)); }
            else if (at < 0) { Vector3 p = W(pos, .3f - at * 26) + new Vector3(at * 7, 0, at * 3); stone.Add(Matrix4x4.TRS(p, Quaternion.Euler(tm * 190, tm * 130, 0), Vector3.one * r * .62f)); if (at > -.8f) b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * r * 1.5f), Glow(Pal.Fire, .5f)); }
        }
        void FlushPark() { tram?.Flush(); wingL.Flush(); wingR.Flush(); pane.Flush(); car.Flush(); wagon.Flush(); wheel.Flush(); stone.Flush(); juggle.Flush(); foreach (var h in hurled) h?.Flush(); }
    }
}

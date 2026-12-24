using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The tram of the depot: the car itself, red light on the rails in front of it, bell, rumble and what flies away from its nose.
    public partial class FxView
    {
        Batch tram; float tramAt; bool tramHeard, tramTold, tramHurt; const float Ahead = 40; // tramAt: where the car is drawn, it follows the rules smoothly between their steps; Ahead: metres of rails that glow in front of it
        void TramEvent(Event e, Vector3 at, float calm)
        {
            if (e.Kind == Ev.TramBell) { AudioHub.Play("tram_bell", Mathf.Lerp(.95f, .4f, (e.A - s.Pos).magnitude / 120)); if (!tramTold) { tramTold = true; Say?.Invoke("Дзвінок! Їде трамвай, тікай з рейок", Pal.Danger); } return; }
            if (e.N == 9) { AudioHub.Play("boss_slam", .9f); Jolt(1, e.A); Stop(.08f, e.A, 1); Burst(add, at + Vector3.up, 22, Pal.Danger, 8, .18f, .5f); if (!tramHurt) { tramHurt = true; Say?.Invoke("Трамвай не гальмує! Дивись на рейки", Pal.Danger); } return; }
            var fly = e.B * 16 + Random.insideUnitCircle * 7; blows[e.A] = fly; if (Numbers && e.N > 1) DamageNumber(e.A, e.V, true, e.N == 4 ? 4 : 2.8f); Snd("guard_break", e.A, .55f, .7f); Jolt(.16f, e.A); if (load < 14) { fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = 2, Life = .28f, Col = Pal.Warm * calm }); Burst(solid, at + Vector3.up * .6f, 5, Pal.Hex(SkinHex[Look], .7f), 5, .35f, .5f, new Vector3(fly.x, 0, fly.y) * .2f); }
        }
        void DrawTram(float dt)
        {
            if (s.Lv.tram <= 0) return; if (tram == null) tram = new Batch(Shapes.Tram(), GameAssets.I.toonGlow, null, null, true); float speed = s.TramSpeed;
            if (!s.TramOut)
            {   // the bell has rung: the rails at the gate blink
                tramHeard = false; tramAt = 0; if (s.TramIn < s.B.tram.bell) { float k = .4f + .6f * Mathf.Abs(Mathf.Sin(s.TramIn * 5)); RailGlow(TramWay.Mouth, 30, k); b[2].Add(Matrix4x4.TRS(W(TramWay.At(TramWay.Mouth + .5f, out _), 1.4f), Q, Vector3.one * 1.3f), Glow(Pal.Yellow, k)); } return;
            }
            if (s.Phase == Phase.Running) tramAt += speed * dt; tramAt = Mathf.Abs(tramAt - s.TramAt) > 5 ? s.TramAt : Mathf.Lerp(tramAt, s.TramAt, 1 - Mathf.Exp(-dt * 9)); var c = Sim.Car(tramAt, out var d); var turn = Quaternion.LookRotation(new Vector3(d.x, 0, d.y)); float shake = Mathf.Sin(tramAt * 1.7f) * .02f, far = (c - s.Pos).magnitude;
            tram.Add(Matrix4x4.TRS(W(c, .02f + Mathf.Abs(shake)), turn * Quaternion.Euler(0, 0, shake * 40), Vector3.one)); Vector2 nose = c + d * (TramWay.Half + .4f); RailGlow(tramAt, Ahead, 1);
            Lamps(nose, d, 1);
            if (far < 40) { if (Random.value < dt * 30) Burst(add, W(c - d * TramWay.Half * Random.value + new Vector2(d.y, -d.x) * (Random.value < .5f ? .8f : -.8f), .1f), 2, Pal.Warm, 3, .08f, .3f); if (Random.value < dt * 14) Burst(solid, W(c - d * TramWay.Half, .2f), 1, Dust(.35f), 1.5f, .9f, .7f); }
            if (far < 9 && s.Phase == Phase.Running) Jolt(dt * 2.2f * (1 - far / 9), s.Pos);
            float due = s.TramDue(s.Pos, 12); if (!tramHeard && due < 1.1f) { tramHeard = true; Snd("tram_pass", nose, 1); }
        }
        // A halo round each headlight, small enough not to reach the street: that would cut it in a straight line.
        void Lamps(Vector2 nose, Vector2 d, float size) { foreach (float x in new[] { -.66f, .66f }) b[2].Add(Matrix4x4.TRS(W(nose + new Vector2(d.y, -d.x) * (x * size), 1.15f * size), Q, Vector3.one * (1.05f * size)), Glow(Pal.Yellow, .8f)); }
        // Two red lines along the rails from s0 on, fading with the distance; only near her.
        void RailGlow(float s0, float length, float k)
        {
            const float step = 2.5f; for (float q = 0; q < length; q += step)
            {
                var p = TramWay.At(s0 + q, out var d); if (s0 + q > TramWay.Length - TramWay.Mouth || s0 + q < TramWay.Mouth || (p - s.Pos).sqrMagnitude > 2500) continue; var side = new Vector2(d.y, -d.x); float power = k * (1.1f - q / length); var turn = Quaternion.LookRotation(new Vector3(d.x, 0, d.y));
                foreach (int x in new[] { -1, 1 }) b[4].Add(Matrix4x4.TRS(W(p + side * (x * 1.45f), .13f), turn, new Vector3(.3f, 1, step + .1f)), Glow(Pal.Danger, power), new Vector4(1, step, 0, 0));
            }
        }
    }
}

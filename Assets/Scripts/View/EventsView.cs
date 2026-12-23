using System;
using UnityEngine;

namespace Night
{
    // Draws what Core/Events.cs tells and says it in a few words. It watches Sim.Happening, so no events of its own.
    public class EventsView
    {
        readonly Sim s; readonly HeroView hero; readonly Batch body, wagon, coin, glow, ring, beam, gold; readonly CrowdClip run; int was, caught, stage; float dark, age; readonly Vector3[] trail = new Vector3[64]; int head;
        public EventsView(Sim sim, HeroView h)
        {
            s = sim; hero = h; caught = s.GoldCaught; var a = GameAssets.I;
            body = new Batch(Shapes.Loco(), a.toonGlow); wagon = new Batch(Shapes.Wagon(), a.toonGlow); coin = new Batch(Shapes.Coin(), a.toonGlow);
            glow = new Batch(Shapes.Quad(false), a.fx[2], "_Col", "_Par"); ring = new Batch(Shapes.Quad(true), a.fx[1], "_Col", "_Par"); beam = new Batch(Shapes.Lane(true), a.fx[3], "_Col", "_Par");
            // the golden one is a runner of this city, painted
            var c = a.crowds[Mathf.Min(s.Stage, a.crowds.Length - 1)].kinds[1]; var m = new Material(c.mat); m.EnableKeyword("_SOLID"); m.SetFloat("_A2C", 0); gold = new Batch(c.mesh, m, "_Anim", "_Look"); run = Array.Find(c.clips, x => x.name == "Move") ?? c.clips[0]; stage = s.Stage;
        }
        static Vector4 Light(Color c, float p) { c = c.linear * p; c.a = 0; return c; }
        Vector3 At(Vector2 p, float y = 0) => new Vector3(p.x, s.Map.Height(p.x, p.y) + y, p.y);
        public void Draw(float dt, Action<string, Color> say)
        {
            bool live = s.Phase == Phase.Running;
            if (s.Happening != was)
            {
                if (live && s.GoldCaught != caught) { say?.Invoke("Упіймала! Тримай скарб", Pal.Yellow); AudioHub.Play("rare_card", .8f); }
                else if (live && s.Happening == 0 && was == Sim.Golden && s.BossIndex < 0) say?.Invoke("Золотий зомбі втік", Pal.Cream);
                else if (live && s.Happening == 0 && was == Sim.Blackout) say?.Invoke("Світло повернулось", Pal.Cream);
                if (s.Happening == Sim.Blackout) { say?.Invoke("Світло згасло! Монет і досвіду більше", Pal.Moon); AudioHub.Play("shield_off", .9f, .6f); }
                else if (s.Happening == Sim.Train) { say?.Invoke("Монетний потяг! Збирай монети", Pal.Yellow); AudioHub.Play("quest_start", .9f); age = 0; for (int i = 0; i < trail.Length; i++) trail[i] = At(s.EvPos - s.EvDir * i * .12f); head = 0; }
                else if (s.Happening == Sim.Golden) { say?.Invoke("Золотий зомбі! Дожени його", Pal.Yellow); AudioHub.Play("quest_start", .9f, 1.3f); }
                was = s.Happening;
            }
            caught = s.GoldCaught;
            dark = Mathf.MoveTowards(dark, s.DarkT > 0 ? Mathf.Clamp01(s.DarkT) : s.Happening == Sim.Blackout ? Mathf.Clamp01(s.HappeningT) : 0, dt * 1.6f); Shader.SetGlobalFloat("_Blackout", dark * .9f);
            if (dark > 0) { Vector3 h = hero.Root.position; ring.Add(Matrix4x4.TRS(h + Vector3.up * .05f, Quaternion.identity, Vector3.one * 5), Light(Pal.Warm, .12f * dark), new Vector4(0, 0, 0, 0)); glow.Add(Matrix4x4.TRS(h + Vector3.up, Quaternion.identity, Vector3.one * 4), Light(Pal.Warm, .14f * dark)); }
            float tm = Time.time; age += dt;
            if (s.Happening == Sim.Train)
            {
                // the wagons go where the engine has been: a point every 12 cm
                Vector3 now = At(s.EvPos); if ((now - trail[head]).sqrMagnitude > .0144f) { head = (head + 1) % trail.Length; trail[head] = now; }
                float grow = Mathf.Min(1, age * 4, s.HappeningT * 3); Vector3 front = now, look = new Vector3(s.EvDir.x, 0, s.EvDir.y);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = k == 0 ? now : trail[(head - k * 11 + trail.Length) % trail.Length], d = k == 0 ? look : front - p; d.y = 0; var turn = d.sqrMagnitude > .001f ? Quaternion.LookRotation(d) : Quaternion.LookRotation(look); front = p;
                    (k == 0 ? body : wagon).Add(Matrix4x4.TRS(p + Vector3.up * Mathf.Abs(Mathf.Sin(tm * 14 + k * 2)) * .04f, turn, Vector3.one * grow)); glow.Add(Matrix4x4.TRS(p + Vector3.up * .7f, Quaternion.identity, Vector3.one * 1.5f * grow), Light(Pal.Yellow, .22f));
                    if (k > 0) coin.Add(Matrix4x4.TRS(p + Vector3.up * .85f, Quaternion.Euler(0, tm * 200 + k * 60, 0), Vector3.one * 1.2f * grow));
                }
                beam.Add(Matrix4x4.TRS(now + Vector3.up * 1.6f, Quaternion.identity, new Vector3(.35f, 14, .35f)), Light(Pal.Yellow, .45f), Vector4.zero);
            }
            if (s.Happening == Sim.Golden)
            {
                Vector3 p = At(s.EvPos); var turn = Quaternion.LookRotation(new Vector3(s.EvDir.x, 0, s.EvDir.y + .0001f));
                float f = Mathf.Repeat(tm * 1.3f / run.length, 1) * (run.frames - 1); int a = Mathf.Min((int)f, Mathf.Max(0, run.frames - 2));
                if (stage == s.Stage) gold.Add(Matrix4x4.TRS(p, turn, Vector3.one * 1.15f), new Vector4(run.start + a, run.start + Mathf.Min(a + 1, run.frames - 1), f - a, .12f), new Vector4(5, 3.2f, .35f, 0));
                glow.Add(Matrix4x4.TRS(p + Vector3.up, Quaternion.identity, Vector3.one * 1.8f), Light(Pal.Yellow, .35f)); ring.Add(Matrix4x4.TRS(p + Vector3.up * .08f, Quaternion.identity, Vector3.one * 1.3f), Light(Pal.Yellow, 1.2f), new Vector4(Mathf.Repeat(tm, 1), 0, 0, 0));
                beam.Add(Matrix4x4.TRS(p + Vector3.up * 2.3f, Quaternion.identity, new Vector3(.35f, 14, .35f)), Light(Pal.Yellow, .6f), Vector4.zero);
                for (int k = 0; k < 3; k++) { float q = Mathf.Repeat(tm * .9f + k / 3f, 1); coin.Add(Matrix4x4.TRS(p + Quaternion.Euler(0, k * 120 + tm * 90, 0) * Vector3.forward * .6f + Vector3.up * (.4f + q * 1.6f), Quaternion.Euler(0, tm * 300, 0), Vector3.one * .5f * (1 - q))); }
            }
            body.Flush(); wagon.Flush(); coin.Flush(); gold.Flush(); ring.Flush(); glow.Flush(); beam.Flush();
        }
    }
}

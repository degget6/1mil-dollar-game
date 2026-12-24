using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The winter square: fire in the lanterns and the circle of warmth round each of them, snow that falls, her breath in the cold, and what is said about all that once.
    public partial class FxView
    {
        Batch pool; ParticleSystem snow; float breathT, creak; bool coldTold, warmTold, outTold, snuffTold; static readonly Color Amber = Pal.Hex("#ffb055"), Smoke = Pal.Hex("#b8c4dc", .4f); const float Wick = 2.78f; // height of the fire in a lantern
        void FrostEvent(Event e, Vector3 at, float calm)
        {
            float near = Mathf.Clamp01(1.2f - (e.A - s.Pos).magnitude / 45);
            if (e.Kind == Ev.LanternOn)
            {
                Snd("lantern_on", e.A, .9f); Flash(W(e.A, 1.5f), e.V * 1.7f, Amber, 2 * calm, .5f); Jolt(.3f, e.A); for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .14f), Size = e.V * (1.25f - k * .4f), Life = .5f + k * .12f, Col = Amber * (1.5f * calm) });
                Burst(add, W(e.A, Wick + .3f), 34, Amber, 5, .15f, .8f, Vector3.up * .4f); Skirt(W(e.A, .1f), 20, Pal.Hex("#dfe9fb", .6f), 8, .6f, .6f); if (!warmTold) { warmTold = true; Say?.Invoke("Ліхтар горить! Його тепло гріє й лікує", Amber); } return;
            }
            Snd("lantern_out", e.A, e.V > 0 ? .9f : .6f); if (near > 0) Burst(solid, W(e.A, Wick + .4f), 12, Smoke, 1.2f, .5f, 1.4f, Vector3.up * .8f);
            if (e.V > 0) { Vector3 from = s.BossIndex >= 0 ? W(s.E[s.BossIndex].Pos, 2.4f) : at; Vector3 way = W(e.A, Wick) - from; for (int k = 0; k < 26; k++) { float q = k / 26f; Burst(solid, from + way * q + Random.insideUnitSphere * (.3f + q), 1, Pal.Hex("#d8e8ff", .55f), 1.2f, .5f + q * .4f, .5f + q * .5f, way.normalized * 2.5f, 0); } Say?.Invoke(snuffTold ? "Ліхтар задуто!" : "Хуга задула ліхтар! У темряві вона б'є сильніше", Pal.Danger); snuffTold = true; }
            else if (!outTold && near > 0) { outTold = true; Say?.Invoke("Ліхтар догорів. Мерці з'їдають його вогонь, біжи до іншого", Pal.Cream); }
        }
        void DrawFrost(float dt, float tm)
        {
            if (!s.Icy) { if (snow) { Object.Destroy(snow.gameObject); snow = null; } return; }
            if (!snow) snow = Snowfall(add.transform.parent); pool ??= new Batch(Shapes.Quad(true), GameAssets.I.fx[9], "_Col", "_Par"); Vector3 me = hero.Root.position, look = Vector3.ProjectOnPlane(rig.Cam.transform.forward, Vector3.up).normalized; snow.transform.position = new Vector3(me.x, 9.5f, me.z) + look * 11;
            // the two closest burning lanterns really light her and the crowd, the others only have their circle
            int a = -1, z = -1; float da = 1e9f, dz = 1e9f; for (int k = 0; k < Lanterns.At.Length; k++) { if (!s.Lit(k)) continue; float d = (Lanterns.At[k] - s.Pos).sqrMagnitude; if (d < da) { z = a; dz = da; a = k; da = d; } else if (d < dz) { z = k; dz = d; } } Glare(2, a, da, tm); Glare(3, z, dz, tm);
            for (int k = 0; k < Lanterns.At.Length; k++)
            {
                Vector2 p = Lanterns.At[k]; float far = (p - s.Pos).magnitude; if (far > 75) continue; Vector3 top = W(p, Wick);
                if (s.Lit(k))
                {
                    float f = Live(k, tm); Fire(top, .8f, 1.05f * (.6f + .4f * f), k * 1.7f, 1); Fire(top + Vector3.up * .02f, .5f, .7f * f, k + 5.3f, .9f); b[2].Add(Matrix4x4.TRS(top + Vector3.up * .45f, Q, Vector3.one * 2.6f), Glow(Amber, .75f * f)); b[2].Add(Matrix4x4.TRS(top + Vector3.up * .45f, Q, Vector3.one * 6), Glow(Amber, .16f * f));
                    pool.Add(Matrix4x4.TRS(W(p, .17f), Q, Vector3.one * Lanterns.Warm), Glow(Amber, f), new Vector4(1, 44, .9f, .34f)); if (far < 40 && Random.value < dt * 7) Burst(add, top + Vector3.up * .5f, 1, Amber, .8f, .09f, 1.1f, Vector3.up * 1.2f); continue;
                }
                if (s.LampRest[k] > 0) { if (far < 35 && Random.value < dt * 1.6f) Burst(solid, top + Vector3.up * .5f, 1, Smoke, .3f, .35f, 1.6f, Vector3.up); continue; }
                if (far > 45) continue; float up = s.LampUp[k], pulse = .55f + .25f * Mathf.Sin(tm * 3 + k); pool.Add(Matrix4x4.TRS(W(p, .17f), Q, Vector3.one * s.B.frost.reach), Glow(Amber, pulse + up), new Vector4(1, 14, .8f, .25f + up * .6f)); b[2].Add(Matrix4x4.TRS(top + Vector3.up * .3f, Q, Vector3.one * 1.1f), Glow(Amber, .3f * pulse + up)); // it can be lit: come closer
                if (up > 0) { pool.Add(Matrix4x4.TRS(W(p, .19f), Q, Vector3.one * (s.B.frost.reach * 1.2f)), Glow(Pal.Yellow, 1.6f), new Vector4(up, 0, 1.6f, 0)); Fire(top, .5f, .75f * up, k, up); if (Random.value < dt * 30) Burst(add, top + Vector3.up * .3f, 1, Pal.Yellow, 2, .1f, .3f); }
            }
            pool.Flush(); if (s.Phase != Phase.Running) return;
            if ((breathT -= dt) < 0) { breathT = Mathf.Lerp(2.6f, 1.1f, s.Chill); if (!s.InWarmth || s.Chill > .3f) for (int k = 0; k < 3; k++) solid.Emit(new ParticleSystem.EmitParams { position = me + Vector3.up * (1.55f + .04f * k) + hero.Root.forward * .28f, velocity = hero.Root.forward * (.7f + .25f * k) + new Vector3(s.Vel.x, 0, s.Vel.y) * .6f + Vector3.up * .25f, startColor = Pal.Hex("#e6f0ff", .34f), startSize = .16f + .07f * k, startLifetime = .9f + .15f * k, rotation = Random.value * 360 }, 1); }
            if (s.Chill > .45f && !coldTold) { coldTold = true; Say?.Invoke("Ти мерзнеш і біжиш повільніше! До ліхтаря", Pal.Xp); }
            bool stiff = s.Chill > .62f; if (stiff && (creak -= dt) < 0) { creak = 5; AudioHub.Play("freeze", .7f, 1, .06f); } if (s.Chill < .4f) creak = 0; if (stiff && Random.value < dt * 9) Burst(add, me + new Vector3(Random.Range(-.3f, .3f), Random.Range(.4f, 1.6f), Random.Range(-.3f, .3f)), 1, Pal.Xp, .3f, .06f, .5f, Vector3.down, 0);
        }
        // How strong a fire burns: it dances a little, and in its last seconds it chokes.
        float Live(int k, float tm) { float f = .88f + .12f * Mathf.PerlinNoise(tm * 5, k * 3.7f), end = Mathf.Clamp01(s.LampT[k] / 8); return f * Mathf.Lerp(.35f + .5f * Mathf.PerlinNoise(tm * 11, k), 1, end); }
        void Glare(int slot, int k, float far, float tm) { if (k < 0 || far > 3600) { fl[slot] = 0; fp[slot].w = 0; return; } fl[slot] = 1; fp[slot] = W(Lanterns.At[k], 3.3f); fp[slot].w = 14; fc[slot] = (Vector4)(Amber.linear * (1.05f * Live(k, tm))); }
        static ParticleSystem Snowfall(Transform parent)
        {
            var g = new GameObject("Snow"); g.transform.SetParent(parent); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var main = p.main; main.maxParticles = 900; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startLifetime = 5; main.startSpeed = 0; main.startSize = new ParticleSystem.MinMaxCurve(.05f, .13f); main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); main.startColor = new Color(.93f, .96f, 1, .85f); main.gravityModifier = 0; main.loop = true; main.prewarm = true;
            var e = p.emission; e.rateOverTime = 170; var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44, .1f, 44); var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(.5f, 1.5f); v.y = new ParticleSystem.MinMaxCurve(-2.6f, -1.7f); v.z = new ParticleSystem.MinMaxCurve(-.6f, .3f);
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = GameAssets.I.partSolid; r.renderMode = ParticleSystemRenderMode.Billboard; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; p.Play(); return p;
        }
    }
}

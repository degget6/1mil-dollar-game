using System;
using UnityEngine;

namespace Night
{
    // The winter square: outside the light of the lanterns she gets cold and slower, inside it she thaws. A lantern burns for a while, the dead around it eat its fire.
    // She lights the next one by standing beside it, and its first heat burns the crowd. The boss blows them out and hits harder in the dark. Other places have no Lv.cold and never come here.
    public partial class Sim
    {
        public float Chill; public int Kindled; public bool InWarmth { get; private set; } // Chill: 0 warm, 1 frozen through
        public readonly float[] LampT = new float[Lanterns.At.Length], LampRest = new float[Lanterns.At.Length], LampUp = new float[Lanterns.At.Length]; // seconds it still burns; seconds until it can be lit again; 0..1 how far she is with lighting it
        public float SnuffT; public bool Icy => Lv.cold > 0; public bool Lit(int k) => LampT[k] > 0; public bool Ready(int k) => LampT[k] <= 0 && LampRest[k] <= 0;
        // The closest lantern to this place, -1 when there is none within far. lit: only burning ones; otherwise burning ones and those she could light now.
        public int LampNear(Vector2 p, float far, bool lit)
        {
            int best = -1; if (!Icy) return best; far *= far; for (int k = 0; k < Lanterns.At.Length; k++) { float d = (Lanterns.At[k] - p).sqrMagnitude; if (d < far && (Lit(k) || !lit && Ready(k))) { far = d; best = k; } } return best;
        }
        public bool WarmAt(Vector2 p) => LampNear(p, Lanterns.Warm, true) >= 0;
        // She feels nothing at first, then every step gets heavier.
        float Numb => Icy ? 1 - B.frost.slow * Mathf.Clamp01((Chill - B.frost.from) / (1 - B.frost.from)) : 1;
        float InDark(Vector2 boss) => Icy && !WarmAt(boss) ? B.frost.dark : 1;
        void FrostStart()
        {
            Chill = 0; SnuffT = Icy ? B.frost.snuff : 0; InWarmth = Icy; Array.Clear(LampRest, 0, LampRest.Length); Array.Clear(LampUp, 0, LampUp.Length); for (int k = 0; k < LampT.Length; k++) LampT[k] = Icy && k < Lanterns.First ? B.frost.burn : 0;
        }
        void FrostTick(float dt)
        {
            if (!Icy) return; var f = B.frost; bool warm = false;
            for (int k = 0; k < LampT.Length; k++)
            {
                Vector2 at = Lanterns.At[k]; float d = (at - Pos).magnitude;
                if (LampT[k] > 0)
                {
                    int eaters = Mathf.Min(Find(at, f.eatR), f.eaters); LampT[k] -= dt * (1 + f.eat * eaters); if (LampT[k] <= 0) { LampT[k] = 0; LampRest[k] = f.rest; Emit(Ev.LanternOut, at, 0, k); continue; } if (d < Lanterns.Warm) warm = true; continue;
                }
                LampRest[k] = Mathf.Max(0, LampRest[k] - dt); if (LampRest[k] > 0) { LampUp[k] = 0; continue; }
                LampUp[k] = d < f.reach ? LampUp[k] + dt / f.kindle : Mathf.Max(0, LampUp[k] - dt); if (LampUp[k] >= 1) { Kindle(k); warm = true; }
            }
            InWarmth = warm; if (warm) Hp = Mathf.Min(this[Stat.MaxHp], Hp + this[Stat.MaxHp] * f.heal * dt); Chill = Mathf.Clamp01(Chill + (warm ? -dt / f.melt : dt / Lv.cold));
            if (BossIndex < 0) { SnuffT = f.snuff; return; }
            if ((SnuffT -= dt) > 0) return; int out_ = LampNear(E[BossIndex].Pos, f.snuffR, true); if (out_ < 0) { SnuffT = 1; return; }
            SnuffT = f.snuff; LampT[out_] = 0; LampRest[out_] = LampUp[out_] = 0; Emit(Ev.LanternOut, Lanterns.At[out_], 1, out_); // his breath leaves the wick dry: she can light it again at once
        }
        // The first heat of a lantern runs over everybody around it.
        void Kindle(int k)
        {
            var f = B.frost; Vector2 at = Lanterns.At[k]; LampT[k] = f.burn; LampUp[k] = 0; Kindled++; Emit(Ev.LanternOn, at, f.heatR, k);
            int n = Find(at, f.heatR); for (int i = 0; i < n; i++)
            {
                ref Enemy e = ref E[found[i]]; bool big = e.Type == 4 || e.Champion || e.Elite; float hit = Mathf.Min(e.Hp, e.MaxHp * (e.Type == 4 ? f.boss : big ? f.elite : f.heat)); e.Hp -= hit; e.Flash = 1;
                if (e.Type != 4) e.Push += (e.Pos - at).normalized * f.push; Emit(Ev.Hit, e.Pos, hit, e.Type, (e.Pos - at).normalized);
            }
        }
    }
}

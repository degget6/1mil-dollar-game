using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // Draws every zombie from baked poses: one instanced call per type, no Animators.
    public class CrowdView
    {
        struct Corpse { public int Type; public Vector2 Pos, Vel; public float Yaw, Scale, T, Up, Spin; public bool Champ; }
        readonly Sim s; readonly Batch[][] sets; Batch[] draw; GameAssets.Crowd[] c; readonly List<Corpse> dead = new List<Corpse>(); public int Drawn; public float Entrance, EntranceYaw; // 1..0 while the Mayor is presented
        public CrowdView(Sim sim)
        {
            s = sim; sets = System.Array.ConvertAll(GameAssets.I.crowds, k => System.Array.ConvertAll(k.kinds, x => new Batch(x.mesh, x.mat, "_Anim", "_Look", true))); Stage();
        }
        public void Stage() { int i = Mathf.Min(s.Stage, sets.Length - 1); draw = sets[i]; c = GameAssets.I.crowds[i].kinds; dead.Clear(); } // every level has its own people
        public void Warm(Vector3 at) { for (int i = 0; i < draw.Length; i++) draw[i].Add(Matrix4x4.TRS(at, Quaternion.identity, Vector3.one * .001f), Vector4.zero, Vector4.one); }
        static CrowdClip Clip(GameAssets.Crowd c, string n) { foreach (var x in c.clips) if (x.name == n) return x; return c.clips[0]; }
        static Vector4 Row(CrowdClip k, float t, float flash)
        {
            if (k.frames < 2) return new Vector4(k.start, k.start, 0, flash);
            float f = k.loop ? Mathf.Repeat(t / k.length, 1) * (k.frames - 1) : Mathf.Clamp01(t / k.length) * (k.frames - 1); int a = Mathf.Min((int)f, k.frames - 2);
            return new Vector4(k.start + a, k.start + a + 1, f - a, flash);
        }
        // push: how hard the last blow was. The body flies along it, hops, slides and does not go through walls.
        public void Died(Event e, Vector2 push) { if (dead.Count < 90) { float m = Mathf.Min(push.magnitude, 9), h = e.N == 4 ? 0 : e.N == 2 ? .35f : 1; dead.Add(new Corpse { Type = e.N, Pos = e.A, Yaw = e.V, Scale = e.B.x, Champ = e.B.y > 0, Vel = m > .1f ? push / push.magnitude * (1.5f + m * 1.15f) * h : default, Up = (.8f + m * .42f) * h, Spin = Random.Range(-1f, 1f) * m * 45 * h }); } }
        static float Hop(ref Corpse d) { float air = d.Up / 9; return d.T < air * 2 ? d.Up * d.T - 4.5f * d.T * d.T : 0; }

        public void Draw(float dt, Camera cam)
        {
            Vector3 cp = cam.transform.position, cf = cam.transform.forward; Drawn = 0; if (Probe.NoCrowd) return; Vector3 heroAt = new Vector3(s.Pos.x, 1.1f, s.Pos.y) - cp; float heroD = heroAt.magnitude; heroAt /= Mathf.Max(heroD, .01f);
            for (int i = 0; i < s.EN; i++)
            {
                ref var e = ref s.E[i]; var k = c[e.Type]; Vector3 p = new Vector3(e.Pos.x, s.Map.Height(e.Pos.x, e.Pos.y), e.Pos.y);
                if (Vector3.Dot(p - cp, cf) < -6) continue; // behind the camera, its shadow cannot be seen either
                string clip = "Move"; float t = e.Anim * (e.Type == 4 || e.Champion ? 0.9f : 1); bool boss = e.Type == 4;
                if (boss && e.Mode == 3) clip = "Charge"; else if (e.Atk > 0 || (boss && e.Mode == 4)) { clip = "Attack"; t = boss && e.Mode == 4 ? e.ModeT * 0.6f : e.Atk; }
                var kc = Clip(k, clip); if (clip == "Attack") t = t / s.Foes[e.Type].attack * kc.length;
                if (boss && Entrance > 0) { clip = "Attack"; kc = Clip(k, clip); t = Mathf.Clamp01((1 - Entrance) * 1.5f - .25f) * kc.length * .55f; }
                Vector4 look = Tint(e.Id, e.Champion); if (e.Burn > 0) { float w = .85f + .25f * Mathf.Sin(Time.time * 17 + e.Id); look = Vector4.Scale(look, new Vector4(1.75f * w, 1.05f * w, .55f, 1)); } if (e.Stun > 0) look = Vector4.Scale(look, new Vector4(.7f, 1.15f, 1.6f, 1)); if (e.Lift > 0) p.y += Mathf.Min(1, e.Lift * 3) * (.75f + .15f * Mathf.Sin(Time.time * 4 + e.Id)); float tall = k.height * e.Scale; Vector3 mid = p + Vector3.up * Mathf.Min(tall * .55f, cp.y) - cp; float along = Vector3.Dot(mid, heroAt), off = (mid - heroAt * Mathf.Clamp(along, 0, heroD)).magnitude, wide = tall * .3f + .25f; if (e.Type == 2) { Vector3 top = mid + Vector3.up * tall * .5f; off = Mathf.Min(off, (top - heroAt * Mathf.Clamp(Vector3.Dot(top, heroAt), 0, heroD)).magnitude); } /* brutes lift barrels over their heads */ // whoever stands between the lens and her turns to glass
                float near = boss ? Mathf.InverseLerp(wide + 2.1f, wide + .9f, mid.magnitude) : Mathf.InverseLerp(wide * 3 + (e.Type == 2 ? 2.4f : 1), wide * 3 - (e.Type == 2 ? -.6f : .4f), mid.magnitude) * Mathf.InverseLerp(heroD + .3f, heroD - .8f, along); // the bigger the body, the earlier it clears the lens
                float hide = Entrance > 0 ? 0 : Mathf.Max(Mathf.InverseLerp(wide, wide * .55f, off) * Mathf.InverseLerp(heroD - .5f, heroD - 1.3f, along) * (boss ? .72f : .78f), near); if (Entrance > 0 && !boss && (along > 0 && mid.magnitude < 6 || s.BossIndex >= 0 && (e.Pos - s.E[s.BossIndex].Pos).sqrMagnitude < 9)) continue; if (hide > .97f && !boss) continue; look.w = -Mathf.Min(hide, boss ? .8f : 1);
                float hit = e.Flash * e.Flash, bend = Mathf.Min(e.Push.magnitude * 5, 26); var turn = Quaternion.Euler(0, e.Yaw, 0); if (bend > 1) turn = Quaternion.AngleAxis(bend, new Vector3(e.Push.y, 0, -e.Push.x)) * turn; if (boss && Entrance > 0) turn = Quaternion.Euler(0, EntranceYaw, 0);
                draw[e.Type].Add(Matrix4x4.TRS(p, turn, Vector3.one * e.Scale * (1 + hit * (boss ? .015f : .06f))), Row(kc, t, hit * (boss ? .3f : e.Type == 2 ? .6f : .9f)), look); Drawn++;
            }
            for (int i = dead.Count - 1; i >= 0; i--)
            {
                var d = dead[i]; d.T += dt; var k = c[d.Type]; var kc = Clip(k, "Death"); float hold = kc.length + 0.25f, fade = d.Type == 4 ? 2.5f : 0.7f;
                if (d.T > hold + fade) { dead[i] = dead[dead.Count - 1]; dead.RemoveAt(dead.Count - 1); continue; }
                d.Vel *= Mathf.Exp(-(d.T < d.Up / 4.5f ? 1.5f : 7) * dt); s.Map.Move(ref d.Pos, d.Vel * dt, .3f); d.Yaw += d.Spin * dt * Mathf.Exp(-3 * d.T); dead[i] = d; Vector4 look = Tint(i, d.Champ); look.w = Mathf.Clamp01((d.T - hold) / fade);
                draw[d.Type].Add(Matrix4x4.TRS(new Vector3(d.Pos.x, s.Map.Height(d.Pos.x, d.Pos.y) + Hop(ref d), d.Pos.y), Quaternion.Euler(0, d.Yaw, 0), Vector3.one * d.Scale), Row(kc, d.T, Mathf.Clamp01(1 - d.T * 12)), look);
            }
            foreach (var b in draw) b.Flush();
        }
        static Vector4 Tint(int id, bool champ)
        {
            if (champ) return new Vector4(1.5f, 0.85f, 0.65f, 0);
            float a = ((id * 73) % 17) / 17f, b = ((id * 41) % 13) / 13f; return new Vector4(0.86f + a * 0.28f, 0.88f + b * 0.24f, 0.86f + (1 - a) * 0.28f, 0);
        }
    }
}

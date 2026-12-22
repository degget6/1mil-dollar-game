using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // Draws every zombie from baked poses: one instanced call per type, no Animators.
    public class CrowdView
    {
        struct Corpse { public int Type; public Vector2 Pos; public float Yaw, Scale, T; public bool Champ; }
        readonly Sim s; readonly Batch[] draw; readonly GameAssets.Crowd[] c; readonly List<Corpse> dead = new List<Corpse>(); public int Drawn;
        public CrowdView(Sim sim)
        {
            s = sim; c = GameAssets.I.crowds; draw = new Batch[c.Length];
            for (int i = 0; i < c.Length; i++) draw[i] = new Batch(c[i].mesh, c[i].mat, "_Anim", "_Look", true);
        }
        static CrowdClip Clip(GameAssets.Crowd c, string n) { foreach (var x in c.clips) if (x.name == n) return x; return c.clips[0]; }
        static Vector4 Row(CrowdClip k, float t, float flash)
        {
            if (k.frames < 2) return new Vector4(k.start, k.start, 0, flash);
            float f = k.loop ? Mathf.Repeat(t / k.length, 1) * (k.frames - 1) : Mathf.Clamp01(t / k.length) * (k.frames - 1); int a = Mathf.Min((int)f, k.frames - 2);
            return new Vector4(k.start + a, k.start + a + 1, f - a, flash);
        }
        public void Died(Event e) { if (dead.Count < 90) dead.Add(new Corpse { Type = e.N, Pos = e.A, Yaw = e.V, Scale = e.B.x, Champ = e.B.y > 0 }); }

        public void Draw(float dt, Camera cam)
        {
            Vector3 cp = cam.transform.position, cf = cam.transform.forward; Drawn = 0; if (Probe.NoCrowd) return;
            for (int i = 0; i < s.EN; i++)
            {
                ref var e = ref s.E[i]; var k = c[e.Type]; Vector3 p = new Vector3(e.Pos.x, s.Map.Height(e.Pos.x, e.Pos.y), e.Pos.y);
                if (Vector3.Dot(p - cp, cf) < -6) continue; // behind the camera, its shadow cannot be seen either
                string clip = "Move"; float t = e.Anim * (e.Type == 4 || e.Champion ? 0.9f : 1); bool boss = e.Type == 4;
                if (boss && e.Mode == 3) clip = "Charge"; else if (e.Atk > 0 || (boss && e.Mode == 4)) { clip = "Attack"; t = boss && e.Mode == 4 ? e.ModeT * 0.6f : e.Atk; }
                var kc = Clip(k, clip); if (clip == "Attack") t = t / s.B.enemies[e.Type].attack * kc.length;
                Vector4 look = Tint(e.Id, e.Champion); float near = (p + Vector3.up * 1.2f - cp).magnitude; if (near < 3.2f && !boss) { if (near < 1.5f) continue; look.w = Mathf.InverseLerp(3.2f, 1.5f, near) * .95f; } // do not hide the hero behind a zombie at the lens
                draw[e.Type].Add(Matrix4x4.TRS(p, Quaternion.Euler(0, e.Yaw, 0), Vector3.one * e.Scale), Row(kc, t, e.Flash * (e.Type == 2 ? .22f : .5f)), look); Drawn++;
            }
            for (int i = dead.Count - 1; i >= 0; i--)
            {
                var d = dead[i]; d.T += dt; var k = c[d.Type]; var kc = Clip(k, "Death"); float hold = kc.length + 0.25f, fade = d.Type == 4 ? 2.5f : 0.7f;
                if (d.T > hold + fade) { dead[i] = dead[dead.Count - 1]; dead.RemoveAt(dead.Count - 1); continue; }
                dead[i] = d; Vector4 look = Tint(i, d.Champ); look.w = Mathf.Clamp01((d.T - hold) / fade);
                draw[d.Type].Add(Matrix4x4.TRS(new Vector3(d.Pos.x, s.Map.Height(d.Pos.x, d.Pos.y), d.Pos.y), Quaternion.Euler(0, d.Yaw, 0), Vector3.one * d.Scale), Row(kc, d.T, Mathf.Clamp01(1 - d.T * 8)), look);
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

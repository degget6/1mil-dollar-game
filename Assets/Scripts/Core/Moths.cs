using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public struct Moth { public Vector2 Pos, Vel; public float Rest; public int Left, Guard; } // Left: touches left in this flight, 0 = at home; Guard: marks whom it has touched

    // «Нічниця», a witch of the night moths: they fly at the crowd by themselves, and her Shift is a flutter with sleep dust.
    public partial class Sim
    {
        public const int MothArm = MaxArms - 1; // where their damage is counted
        public readonly List<Moth> Moths = new List<Moth>();
        public bool Flutters => B.heroes[Hero].moths > 0; public float DustR => B.moth.dustR * this[Stat.Dust];
        static bool Whole(Stat s) => s == Stat.Extra || s == Stat.Moths || s == Stat.MothJump || s == Stat.Dashes; // cards that add things, not shares
        bool Hers(Balance.Buff b) => !string.IsNullOrEmpty(b.hero);
        public Vector2 MothHome(int i) { float a = Total * 1.3f + i * 2.4f, r = 1.2f + 0.25f * (i % 3); return Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }

        void MothTick(float dt)
        {
            if (!Flutters) return; var m = B.moth; int many = B.heroes[Hero].moths + (int)this[Stat.Moths]; while (Moths.Count < many) Moths.Add(new Moth { Pos = Pos, Rest = 0.4f + 0.2f * Moths.Count });
            for (int i = 0; i < Moths.Count; i++)
            {
                var q = Moths[i]; q.Rest -= dt * this[Stat.MothRate] * this[Stat.AtkSpeed]; if (q.Left == 0 && q.Rest <= 0 && Nearest(Pos, m.reach, -1) >= 0) { q.Left = 1 + (int)this[Stat.MothJump]; q.Guard = nextId++; }
                Vector2 to = MothHome(i); int prey = q.Left > 0 ? Nearest(q.Guard > 0 && (q.Pos - Pos).sqrMagnitude > 9 ? q.Pos : Pos, m.reach, q.Guard) : -1; if (prey >= 0 && (E[prey].Pos - Pos).sqrMagnitude > m.reach * m.reach * 2.2f) prey = -1;
                if (prey >= 0) to = E[prey].Pos; else if (q.Left > 0) { q.Left = 0; q.Rest = m.rest; }
                Vector2 way = to - q.Pos; float far = way.magnitude; q.Vel = Vector2.MoveTowards(q.Vel, way / Mathf.Max(far, 0.01f) * Mathf.Min(m.speed, prey >= 0 ? m.speed : far * 6), 90 * dt); q.Pos += q.Vel * dt; if ((q.Pos - Pos).sqrMagnitude > 900) q.Pos = Pos;
                if (prey >= 0 && far < 0.8f)
                {
                    E[prey].LastShot = q.Guard; q.Left--; if (q.Left == 0) q.Rest = m.rest; float dmg = m.dmg * this[Stat.MothDmg] * this[Stat.SkillDmg]; Vector2 at = E[prey].Pos; Damage(prey, dmg, q.Vel.normalized * 1.5f, false, true, MothArm);
                    if (this[Stat.MothBurst] > 0) { int n = Find(at, m.burst * Broad(this[Stat.Area])); for (int k = 0; k < n; k++) if (found[k] != prey) Damage(found[k], dmg * this[Stat.MothBurst], default, false, true, MothArm); Emit(Ev.Dust, at, m.burst * Broad(this[Stat.Area])); }
                }
                Moths[i] = q;
            }
        }
        // While she flutters: whoever is under the dust falls asleep. StunIt keeps bosses awake and gives the rest a pause between two naps.
        void MothDust() { foreach (int i in Around(Pos, DustR)) if (E[i].Stun <= 0) StunIt(i, B.moth.sleep * this[Stat.Dust]); }
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace Night
{
    // What the player's own night was like, one piece of a line in runs.txt. The numbers of the game are tuned by it, so it says what the bots can't: does the crowd reach him, how long are the bosses, what does he build.
    public class NightLog
    {
        const float Close = 3, Every = .25f; // metres; seconds between two looks at the crowd
        readonly float[] woke, fight; float wait, looks, near, far; int kills;
        public NightLog(Sim s) { woke = new float[s.B.levels.Length]; fight = new float[woke.Length]; }

        // After the tick and before the events are cleared.
        public void Watch(Sim s, float dt)
        {
            foreach (var e in s.Events)
                if (e.Kind == Ev.Kill) { kills++; far += (e.A - s.Pos).magnitude; }
                else if (e.Kind == Ev.BossIn) woke[s.Stage] = s.Total;
                else if (e.Kind == Ev.Win && woke[s.Stage] > 0) fight[s.Stage] = s.Total - woke[s.Stage]; // a night resumed in the middle of a fight does not know when it began
            if ((wait += dt) < Every) return; wait = 0; looks++;
            for (int i = 0; i < s.EN; i++) if ((s.E[i].Pos - s.Pos).sqrMagnitude < Close * Close) { near++; break; }
        }

        public string Line(Sim s)
        {
            string F(float v, string f = "0") => v.ToString(f, CultureInfo.InvariantCulture); var part = new List<string>();
            for (int k = 0; k < woke.Length; k++) if (woke[k] > 0) part.Add($"{k + 1}:{F(woke[k])}{(fight[k] > 0 ? "+" + F(fight[k]) : "+lost")}");
            float all = Mathf.Max(1, s.DamageBy.Sum()); var arms = Enumerable.Range(0, Sim.MaxArms).Where(i => s.DamageBy[i] > 0 || s.Arm[i] > 0).OrderByDescending(i => s.DamageBy[i]).Select(i => $"{(i == Sim.MothArm ? "moths" : i < s.B.weapons.Length ? s.B.weapons[i].id : "slot" + i)}{(s.Arm[i] > 0 ? s.Arm[i].ToString() : "")}:{F(100 * s.DamageBy[i] / all)}%"); // the moths are nobody's weapon, but often most of the damage
            var buffs = Enumerable.Range(0, s.B.buffs.Length).Where(i => s.BuffLv[i] > 0).Select(i => s.B.buffs[i].id.Substring(2) + s.BuffLv[i]);
            return $"hero={s.B.heroes[s.Hero].id} blade={s.B.blades[s.BladeKind].id} near={F(100 * near / Mathf.Max(1, looks))}% killsAt={F(far / Mathf.Max(1, kills), "0.0")}m bosses={(part.Count > 0 ? string.Join(",", part) : "-")} arms={string.Join(",", arms)} buffs={string.Join(",", buffs)}";
        }
    }
}

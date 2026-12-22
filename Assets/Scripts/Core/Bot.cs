using UnityEngine;

namespace Night
{
    // Plays the real rules with human-like limits. skill 0 = first evening, 1 = got the hang of it, 2 = expert.
    public class Bot
    {
        readonly Sim s; readonly int skill; Rng rng; float think; Input2 last; float noise;
        static readonly float[] React = { 0.42f, 0.24f, 0.12f }, Noise = { 1.3f, 0.5f, 0.2f }, DashAt = { 6f, 3.6f, 2.6f };
        public Bot(Sim sim, int skill, int seed) { s = sim; this.skill = skill; rng = new Rng(seed * 31 + 7); }

        public Input2 Step(float dt)
        {
            Choose();
            think -= dt; last.Dash = false; if (think > 0) return last;
            think = React[skill] * rng.Range(0.7f, 1.3f);
            Vector2 goal = default; float gw = 0;
            if (s.BossIndex >= 0) { goal = s.E[s.BossIndex].Pos - s.Pos; gw = goal.magnitude > 3.4f ? 0.8f : -0.3f; }
            else if (skill > 0 && s.QuestStage > 0) { goal = -FlowDirTo(s.QuestStage == 1 ? s.QuestFrom : s.QuestTo); goal = -goal; gw = 0.9f; }
            else { float bd = 30; foreach (var g in s.Gems) { float d = (g.Pos - s.Pos).magnitude; if (d < bd && d > 0.5f) { bd = d; goal = g.Pos - s.Pos; gw = 0.7f; } } }
            if (s.BossIndex < 0 && s.QuestStage == 0) { int near = -1; float bd = 26; for (int i = 0; i < s.EN; i++) { float d = (s.E[i].Pos - s.Pos).magnitude; if (d < bd) { bd = d; near = i; } } if (near >= 0 && (bd > s.Range || goal == default) && Threat(s.Pos) < 3) { goal = goal.normalized * 0.7f + (s.E[near].Pos - s.Pos).normalized; gw = 1.1f; } }
            goal = goal.sqrMagnitude > 0 ? goal.normalized : default;
            bool rash = skill == 0 && rng.F() < 0.3f; // a beginner often runs for a crystal without looking
            int crowd = 0; for (int i = 0; i < s.EN; i++) if ((s.E[i].Pos - s.Pos).sqrMagnitude < 100) crowd++;
            float best = -1e9f, here = 0; Vector2 pick = default; noise = Noise[skill];
            for (int k = 0; k <= 12; k++)
            {
                Vector2 d = k == 12 ? default : new Vector2(Mathf.Sin(k * Mathf.PI / 6), Mathf.Cos(k * Mathf.PI / 6));
                float threat = Threat(s.Pos + d * 1.6f) + 0.7f * Threat(s.Pos + d * 3.6f); if (k == 12) { here = threat; threat += 0.4f; }
                if (rash) threat *= 0.2f;
                if (d != default) { float see = skill == 0 ? 5 : 11, w = s.Map.Ray(s.Pos, d, see, CityMap.Blocked); if (w < 1.2f) threat += 6; else if (w < 5) threat += (5 - w) * (skill == 0 ? 0.15f : 0.4f);
                    if (skill > 0) { threat += 0.55f * Threat(s.Pos + d * Mathf.Min(7, Mathf.Max(0, w - 0.6f))); if (crowd > 14) threat += (see - w) * 0.22f * skill; } } // in a crowd a practised player keeps to open streets
                float v = -threat + Vector2.Dot(d, goal) * gw + Vector2.Dot(d, last.Move) * 0.35f + rng.Range(-noise, noise);
                if (v > best) { best = v; pick = d; }
            }
            last.Move = pick; last.Dash = here > DashAt[skill] && s.Stamina >= s.DashCost && rng.F() < 0.75f; last.Sprint = skill > 0 && here > 2.2f && s.Stamina > 60;
            return last;
        }
        // A person knows where the marker is and walks the streets to it; the bot heads there and slides along walls.
        Vector2 FlowDirTo(Vector2 p) => (p - s.Pos).normalized;

        float Threat(Vector2 p)
        {
            float t = 0;
            for (int i = 0; i < s.EN; i++)
            {
                ref var e = ref s.E[i]; float d = (e.Pos + e.Vel * 0.3f - p).magnitude - e.Radius; if (d > 6) continue; if (skill == 0 && d > 2.2f && Vector2.Dot(e.Pos - s.Pos, last.Move) < 0) continue; // a beginner forgets what is behind
                float w = s.B.enemies[e.Type].dmg / 8f; if (e.Type == 3) w *= 0.3f; if (e.Champion) w *= 1 + 0.4f * skill;
                if (d < 1.3f) t += w * (1.9f - d) * 1.6f; else t += w * (skill == 0 ? 0.2f : 0.11f) / d; // sword reach is comfortable, touching is not
            }
            if (skill == 0 && t < 3) t *= 0.55f;
            int ring = 0; for (int i = 0; i < s.EN; i++) { float d = (s.E[i].Pos - p).magnitude - s.E[i].Radius; if (d > 1.2f && d < s.Range) ring++; }
            t -= Mathf.Min(ring, 6) * (0.3f + 0.12f * skill);
            foreach (var w in s.Warns)
                if (w.Kind == 0) { if ((w.Pos - p).magnitude < w.R + 0.4f) t += 3 + skill * 3; }
                else { Vector2 o = p - w.Pos; float a = Vector2.Dot(o, w.Dir); if (a > 0 && a < 20 && Mathf.Abs(o.x * w.Dir.y - o.y * w.Dir.x) < w.R + 0.6f) t += 3 + skill * 3; }
            foreach (var q in s.Shots) if (q.Kind == Shot.Ring && (q.Pos + q.Vel * 0.2f - p).magnitude < 1.4f) t += 2 + skill;
            return t;
        }

        static readonly string[] Good = { "core", "t1", "b1", "h1", "w1", "t2", "h3", "w3", "b2", "w5", "t3", "t5", "b3", "b5", "b4", "h2", "w2", "w4", "t4" };
        void Choose()
        {
            int guard = 0;
            while ((s.Phase == Phase.Cards || s.Phase == Phase.Forge) && guard++ < 200)
            {
                if (s.Phase == Phase.Forge)
                {
                    var a = s.Available(); if (a.Count == 0) return; var n = a[rng.Int(a.Count)];
                    if (skill > 0) { int b = 99; foreach (var q in a) { int r = System.Array.IndexOf(Good, q.id) + rng.Int(skill == 1 ? 8 : 3); if (r < b) { b = r; n = q; } } }
                    s.Take(n.id); continue;
                }
                int best = 0; float bs = -1;
                for (int i = 0; i < s.Cards.Count; i++) { float v = skill == 0 ? rng.F() : Value(s.Cards[i]) + rng.F() * (skill == 1 ? 1.2f : 0.3f); if (v > bs) { bs = v; best = i; } }
                s.Pick(best);
            }
        }
        float Value(Card c)
        {
            if (c.Kind == 1) return s.SkillLv[c.Index] > 0 ? 2.2f : 2;
            float m = s.B.rarities[c.Rarity].mul;
            switch (s.B.stats[c.Index].id) { case "damage": case "tempo": return 1.7f * m; case "hp": return 1.2f * m; case "armor": return 1.35f * m; case "regen": return 1.2f * m; case "xp": return s.Time < 240 ? 1.4f * m : 0.4f; case "crit": case "area": return 1.2f * m; case "speed": return 1.1f * m; default: return 0.7f * m; }
        }
    }
}

using UnityEngine;

namespace Night
{
    // Three things that happen now and then: the lights go out, a coin train drives by, a golden zombie runs off. None of them hurts her.
    // Only plain fields, so a run put away in the middle of one goes on with it.
    public partial class Sim
    {
        public const int Blackout = 1, Train = 2, Golden = 3;
        public int Happening, LastHappening, GoldCaught; public float HappeningT, HappeningIn, turnT, dropT; public Vector2 EvPos, EvDir; // HappeningIn: seconds to the next one, 0 = not chosen yet
        float DarkLoot => Happening == Blackout ? B.events.darkXp : 1;
        // Not in the first minute, not with a boss awake, not over the news of a delivery or its last seconds.
        bool Quiet => Total >= B.events.first && BossIndex < 0 && !(QuestStage > 0 && (QuestT < 15 || QuestT > B.run.questTime - 4));

        void Happen(float dt)
        {
            var e = B.events;
            if (Total >= e.first && HappeningIn == 0) HappeningIn = Rng.Range(20, 120); HappeningIn = HappeningIn > 0 ? Mathf.Max(.001f, HappeningIn - dt) : 0;
            if (Happening == 0)
            {
                if (HappeningIn <= 0 || HappeningIn > .001f || !Quiet) return;
                int k = 1 + Rng.Int(3); if (k == LastHappening) k = 1 + k % 3; StartHappening(k); return;
            }
            if (BossIndex >= 0 || (HappeningT -= dt) <= 0) { Happening = 0; return; }
            if (Happening == Train) Drive(dt); else if (Happening == Golden) Flee(dt);
        }
        // Also for tests and pictures. False: no free place for it now.
        public bool StartHappening(int k)
        {
            var e = B.events;
            if (k != Blackout)
            {
                if (Flow.VisitedCount == 0) return false; float best = -1e9f; var at = Pos;
                for (int i = 0; i < 30; i++) { var q = Flow.Center(Flow.Visited[Rng.Int(Flow.VisitedCount)]); Vector2 o = q - Pos; float d = o.magnitude, v = -Mathf.Abs(d - 9) + Vector2.Dot(o / Mathf.Max(d, .1f), Face) * 3 + (Map.Ray(Pos, o / Mathf.Max(d, .1f), d, CityMap.Blocked) >= d ? 8 : 0); if (v > best) { best = v; at = q; } } // ahead of her and in plain sight
                EvPos = at; EvDir = (at - Pos).normalized; if (k == Train) EvDir = new Vector2(EvDir.y, -EvDir.x); turnT = dropT = 0;
            }
            Happening = LastHappening = k; HappeningT = k == Blackout ? e.darkTime : k == Train ? e.trainTime : e.goldTime; HappeningIn = Rng.Range(e.everyMin, e.everyMax); return true;
        }
        // The open way closest to what it wants: sixteen are tried.
        Vector2 Way(Vector2 want, float pull, float keep)
        {
            Vector2 best = EvDir; float bs = -1e9f;
            for (int i = 0; i < 16; i++) { var d = Dir(i * 22.5f); float v = Mathf.Min(6, Map.Ray(EvPos, d, 7, CityMap.Blocked)) + Vector2.Dot(d, want) * pull + Vector2.Dot(d, EvDir) * keep + Rng.F() * .5f; if (v > bs) { bs = v; best = d; } }
            return best;
        }
        void Drive(float dt)
        {
            turnT -= dt; Vector2 home = Pos - EvPos;
            if (turnT <= 0 && (Map.Ray(EvPos, EvDir, 3, CityMap.Blocked) < 2.5f || home.sqrMagnitude > 250)) { EvDir = Way(home.normalized, home.sqrMagnitude > 250 ? 3 : .5f, 2.5f); turnT = .5f; } // straight on till a wall; never far from her
            if (Map.Move(ref EvPos, EvDir * (B.events.trainSpeed * dt), .4f)) turnT = 0;
            if ((dropT -= dt) <= 0) { dropT = B.events.trainDrop; var at = EvPos - EvDir * 2.4f; Map.Resolve(ref at, .3f); Gems.Add(new Gem { Pos = at, Kind = 3, Xp = Share(Loot) }); }
        }
        void Flee(float dt)
        {
            Vector2 o = EvPos - Pos; float d = o.magnitude;
            if (d < 1.4f) { Happening = 0; GoldCaught++; ChestPoints++; return; }
            if ((turnT -= dt) <= 0) { turnT = .25f; EvDir = Way(o / d, 4, 1); }
            float sp = B.hero.speed * this[Stat.Speed] * (d < 13 ? B.events.goldSpeed : .25f); // waits for her when she is far behind
            Map.Move(ref EvPos, EvDir * (sp * dt), .4f);
        }
    }
}

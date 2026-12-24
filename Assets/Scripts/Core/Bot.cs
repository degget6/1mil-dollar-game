using UnityEngine;

namespace Night
{
    // Plays the real rules with human-like limits. level -1 = first evening ever, 0 = beginner, 1 = got the hang of it, 2 = expert.
    // Level -1 is fitted to one real person: a newcomer whose best of 2-3 runs on the first balance was 2:57.
    // What separates them: reaction time, how well they judge the reach of a blow, whether they see a big swing coming,
    // when they dash, whether they plan a street ahead, and how they pick upgrades.
    public class Bot
    {
        public const int Owner = 3; // Owner: plans like a practised player, dodges almost like a beginner; fitted to one real run of 8:57 on 22.12.2026
        public string Prefer; public bool Hopper, NoJump, NoShops, NoQuests, NoCards, Dice; public int Branch; public string[] Want = {}, Never = {}; public float LeaveAt = 9; public const float ByFeel = 9; public bool Going; float health = 1, ripe, going; int scares; bool scared, walk, stepped, froze; // walk: crosses the city on purpose, so he runs. stepped: the open door lets in only who has stepped away from it and come back. LeaveAt: the danger at which he goes for the door, ByFeel: when it hurts too much or when the danger gets old. The rest: the balance bench forces builds: a card id to always take, a sword branch to finish first, Want and Never: weapons and buffs of the deck he takes before all others or not at all, Dice: any card at random
        readonly Sim s; readonly int skill, row; Flow way; float shopThink; int goShop = -1; Vector2 wayTo = new Vector2(1e6f, 0); Rng rng; float think, greed = 1; Input2 last; int stage; bool carry;
        readonly int[] near; int nearN;
        static readonly float[] React = { 0.65f, 0.45f, 0.32f, 0.2f, 0.4f }, Noise = { 1.5f, 1.3f, 0.7f, 0.3f, 0.85f }, Notice = { 0.03f, 0.15f, 0.55f, 0.92f, 0.35f }, Panic = { 8f, 6f, 4.5f, 3.4f, 6.2f }, Judge = { 0.78f, 0.85f, 0.93f, 1f, 0.84f }, Rash = { 0.4f, 0.3f, 0.08f, 0f, 0.14f }, Lost = { 0.06f, 0, 0, 0, 0 };
        public Bot(Sim sim, int level, int seed) { s = sim; skill = level == Owner ? 1 : Mathf.Max(0, level); row = level + 1; rng = new Rng(seed * 31 + 7); way = new Flow(sim.Map); Branch = 1 + rng.Int(4); near = new int[sim.E.Length]; ripe = rng.Range(0.65f, 1.05f); }

        public Input2 Step(float dt)
        {
            Choose(); if (way.Map != s.Map) { way = new Flow(s.Map); wayTo = new Vector2(1e6f, 0); Going = scared = stepped = false; health = 1; scares = 0; going = 0; ripe = rng.Range(0.65f, 1.05f); goShop = -1; }
            health = Mathf.Lerp(health, s.Hp / s[Stat.MaxHp], dt / 25); // how the last half a minute went
            if (!scared && s.Hp < s[Stat.MaxHp] * 0.35f) { scared = true; scares++; } else if (s.Hp > s[Stat.MaxHp] * 0.7f) scared = false;
            if (Going) going += dt; else Going = LeaveAt < ByFeel ? s.Danger >= LeaveAt : s.Danger >= ripe || s.Danger > 0.35f && (health < 0.5f || scares > 1);
            think -= dt; shopThink -= dt; last.Dash = last.Jump = false; if (Hopper && s.Grounded && s.LandT <= 0) last.Jump = true; if (think > 0) return last;
            think = React[row] * rng.Range(0.7f, 1.3f);
            if (rng.F() < Lost[row]) { last.Move = default; think += 0.5f; return last; } // stops to look at the keys or the screen
            nearN = 0; int crowd = 0; for (int i = 0; i < s.EN; i++) { float d = (s.E[i].Pos - s.Pos).sqrMagnitude; if (d < (s.DarkT > 0 ? 50 : 196)) near[nearN++] = i; if (d < 100) crowd++; }
            Glance(); Vector2 goal = Goal(out float gw); float speed = s.B.hero.speed * s[Stat.Speed], noise = Noise[row];
            float hp = s.Hp / s[Stat.MaxHp]; bool rash = hp > 0.5f && rng.F() < Rash[row]; // a beginner often runs for a crystal without looking, until it hurts
            greed = Mathf.Lerp(1 - 0.4f * skill, 1, hp * 1.4f); // the better the player, the more he backs off when health is low
            float best = -1e9f, here = 0, bestDash = -1e9f; Vector2 pick = default, leap = default;
            for (int k = 0; k <= 12; k++)
            {
                Vector2 d = k == 12 ? default : new Vector2(Mathf.Sin(k * Mathf.PI / 6), Mathf.Cos(k * Mathf.PI / 6));
                float threat = Threat(s.Pos + d * 1.6f, 0.26f) + 0.7f * Threat(s.Pos + d * 3.6f, 0.55f), wall = 0; if (k == 12) { here = threat; threat += 0.4f; }
                if (rash) threat *= 0.2f; else if (walk && skill > 0 && hp > 0.55f) threat *= 0.5f; // on the way to the door a healthy one cuts through the crowd instead of circling
                if (d != default) { float see = skill == 0 ? 5 : 11, w = s.Map.Ray(s.Pos, d, see, CityMap.Blocked); if (w < 1.2f) wall += 6; else if (w < 5) wall += (5 - w) * (skill == 0 ? 0.15f : 0.4f);
                    if (skill > 0) { wall += 0.55f * Threat(s.Pos + d * Mathf.Min(7, Mathf.Max(0, w - 0.6f)), 0.8f); if (crowd > 14) wall += (see - w) * 0.22f * skill; } // in a crowd a practised player keeps to open streets
                    float jump = -Threat(s.Pos + d * Mathf.Min(4.6f, Mathf.Max(0, w - 0.4f)), 0.25f) - (w < 3 ? 3 : 0) + Vector2.Dot(d, goal) * 0.5f; if (jump > bestDash) { bestDash = jump; leap = d; } }
                if (s.Walls.Count > 0 && Walled(d)) wall += 5; float v = -threat - wall + Vector2.Dot(d, goal) * gw + Vector2.Dot(d, last.Move) * 0.35f + rng.Range(-noise, noise);
                if (v > best) { best = v; pick = d; }
            }
            // Dash: a beginner only when already swamped and wherever he was running; a practised player also through a big blow he cannot walk out of.
            bool swamped = here > Panic[row] && rng.F() < 0.75f, sees = rng.F() < Notice[row] * (s.DarkT > 0 ? 0.8f : 1), blow = sees && Incoming(pick * speed, 0, s.B.hero.dashSafe, false) > s[Stat.MaxHp] * 0.08f;
            // Jump: over a low blow he saw coming, or out of a ring when there is no breath for a dash. A beginner mostly hops at random.
            bool can = !NoJump && !Hopper && s.Grounded && s.Stamina >= s.JumpCost;
            if (can && (sees && Incoming(pick * speed, 0.1f, 0.45f, true) > s[Stat.MaxHp] * 0.08f || swamped && s.Stamina < s.DashCost && -bestDash < here - 1 || skill == 0 && here > 2 && rng.F() < 0.05f)) { last.Jump = true; last.Dash = last.Sprint = false; last.Move = skill > 0 && leap != default ? leap : pick; return last; } // a practised one looks where she will land
            last.Move = pick; last.Dash = (blow || (s.StickT > 0.4f || last.Move != default && s.Vel.sqrMagnitude < 1 && s.Walls.Count > 0) && here > Panic[row] * 0.5f /* tears herself out of the candy or through the wall of a mime */ || swamped && (skill < 2 || s.BossIndex < 0 || Warned(s.Pos) || s.Stamina >= s.DashCost * 2)) && s.Stamina >= s.DashCost; // an expert keeps one dash for the boss
            if (last.Dash && skill > 0 && leap != default) last.Move = leap;
            last.Sprint = skill > 0 && (here > 2.2f || walk) && s.Stamina > (skill == 2 && s.BossIndex >= 0 ? s.DashCost * 2 : 60);
            return last;
        }

        Vector2 Goal(out float gw)
        {
            Vector2 goal = default; gw = 0; if (s.DustEdge < 1e8f && (s.Pos - s.DoorPos).magnitude > s.DustEdge - 6) { gw = 3; return WayTo(s.DoorPos); }
            if (s.Icy)
            {   // feels the cold: goes to a lantern that burns or can be lit, the closest one or one on his way out, and thaws there. Lights those he passes anyway
                froze = s.Chill > (froze ? 0.25f : 0.6f); int lamp = -1; float best = 1e9f; 
                for (int k = 0; k < Lanterns.At.Length; k++) { if (!s.Lit(k) && !s.Ready(k)) continue; float off = (Lanterns.At[k] - s.Pos).magnitude; if (off > (froze ? 18 : s.Lit(k) ? 0 : 8)) continue; if (Going) off += 0.8f * (Lanterns.At[k] - s.DoorPos).magnitude; if (off < best) { best = off; lamp = k; } }
                if (lamp >= 0) { Vector2 at = Lanterns.At[lamp]; gw = Going && s.BossIndex < 0 ? 2.4f + Mathf.Min(4, going * 0.03f) : froze ? 0.4f + s.Chill * 0.8f : 0.5f; /* on the way out he pushes on to the next light as hard as to the door */ if ((at - s.Pos).magnitude > (s.Lit(lamp) ? 6 : s.B.frost.reach * 0.7f)) return WayTo(at); if (!s.Lit(lamp)) return default; }
            }
            if (s.BossIndex >= 0) { goal = s.E[s.BossIndex].Pos - s.Pos; gw = goal.magnitude > 3.8f ? 0.8f : -0.3f; return goal.normalized; }
            walk = false; if (Going && !s.LastStage || s.LastStage && s.BossAsleep && s.Danger > ripe * 0.5f) { gw = 2.4f + Mathf.Min(4, going * 0.03f); walk = true; if (s.DoorOpen && !stepped) { Vector2 off = s.Pos - s.DoorPos; stepped = off.sqrMagnitude > 20; if (!stepped) return WayTo(s.Map.Spawn); } if (s.DoorOpen || s.Hp > s[Stat.MaxHp] * 0.45f) return WayTo(s.DoorPos); } // to the sleeping boss, or out
            Shopping(); bool rich = goShop >= 0 && (s.B.shops || goShop < s.Chests.Count) && s.Hp > s[Stat.MaxHp] * 0.2f * skill; if (rich && s.QuestStage == 0) { gw = 0.9f; return WayTo(s.B.shops ? s.Map.Shops[goShop].Pos : s.Chests[goShop].Pos); }
            if (s.QuestStage != stage) { stage = s.QuestStage; if (stage == 1) carry = rng.F() < (skill == 0 ? 0.3f : 1); } // a beginner mostly ignores the marker
            if (stage > 0 && carry && !NoQuests && s.Hp > s[Stat.MaxHp] * 0.2f * skill) { gw = 0.9f; return WayTo(s.QuestFrom); }
            if (rich) { gw = 0.9f; return WayTo(s.B.shops ? s.Map.Shops[goShop].Pos : s.Chests[goShop].Pos); }
            bool hurt = skill > 0 && s.Hp < s[Stat.MaxHp] * 0.6f; // food first when hurt
            float bd = 30; foreach (var g in s.Gems) { float d = (g.Pos - s.Pos).magnitude * (hurt && g.Kind == 1 ? 0.3f : 1); if (d < bd && d > 0.5f) { bd = d; goal = g.Pos - s.Pos; gw = 0.7f; } }
            int close = -1; bd = 26; for (int i = 0; i < s.EN; i++) { float d = (s.E[i].Pos - s.Pos).magnitude; if (d < bd) { bd = d; close = i; } }
            if (close >= 0 && (bd > s.Range || goal == default) && Threat(s.Pos, 0) < 3) { goal = goal.normalized * 0.7f + (s.E[close].Pos - s.Pos).normalized; gw = 1.1f; }
            return goal.normalized;
        }
        // Goes to a shop when the purse is full enough: a beginner notices late, an expert saves a trip by buying two at once.
        void Shopping()
        {
            if (!s.B.shops)
            {   // a chest he can pay for: a beginner often forgets that he has coins
                goShop = -1; if (NoShops || s.Coins < s.ChestPrice) return; if (row == 0 && s.Total % 60 > 25) return; float cd = 1e9f; for (int i = 0; i < s.Chests.Count; i++) { float d = (s.Chests[i].Pos - s.Pos).sqrMagnitude; if (d < cd) { cd = d; goShop = i; } } return;
            }
            if (NoShops) { goShop = -1; return; }
            if (goShop >= 0 && !Worth(goShop)) goShop = -1;
            if (goShop >= 0 || shopThink > 0) return; shopThink = row == 0 ? 20 : row == 1 ? 10 : 3; if (rng.F() < (row == 0 ? 0.5f : row == 1 ? 0.3f : 0)) return;
            float bd = 1e9f; for (int i = 0; i < s.Map.Shops.Count; i++) if (Worth(i)) { float d = (s.Map.Shops[i].Pos - s.Pos).magnitude - 0; if (d < bd) { bd = d; goShop = i; } }
        }
        // Nobody crosses the city for one cheap thing: the purse must hold two buys or a big one, unless the door is around the corner.
        bool Worth(int shop)
        {
            int cheap = 1 << 20, second = 1 << 20; float near = (s.Map.Shops[shop].Pos - s.Pos).magnitude;
            foreach (var n in s.B.nodes) if (s.CanTake(n)) { int p = s.Price(n); if (n.big && s.Coins >= p) return true; if (p < cheap) { second = cheap; cheap = p; } else if (p < second) second = p; }
            return s.Coins >= (row == 0 || near < 14 || second == 1 << 20 ? cheap : cheap * 2.5f);
        }
        // A person knows where the marker is and walks the streets to it.
        Vector2 WayTo(Vector2 p)
        {
            if (p != wayTo) { wayTo = p; way.Build(p, 999); }
            Vector2 d = way.Dir(s.Pos); return d == default ? (p - s.Pos).normalized : d;
        }

        // A person who knows the dolls keeps an eye on the one that comes nearest: always the practised one, a beginner when he remembers.
        void Glance()
        {
            last.Look = default; if (s.Lv.extra == null || s.Lv.extra.Length == 0 || rng.F() > Notice[row] + 0.3f) return; float bd = 9 + 2 * skill;
            for (int n = 0; n < nearN; n++) { ref var e = ref s.E[near[n]]; if (e.Role != Sim.Doll || !e.Sees) continue; float d = (e.Pos - s.Pos).magnitude; if (d < bd) { bd = d; last.Look = (e.Pos - s.Pos).normalized; } }
        }
        // The shimmer of a mime's wall is seen by some at once, by everybody after they have bumped into it.
        bool Walled(Vector2 d)
        {
            foreach (var w in s.Walls)
            {
                Vector2 o = s.Pos - w.Pos; float a = Vector2.Dot(o, w.Dir), b = Vector2.Dot(d, w.Dir); if (a * b >= 0 || Mathf.Abs(a) > 4) continue; if (Mathf.Abs(a) > 0.7f && w.By * 37 % 100 > (Notice[row] + 0.2f) * 100) continue;
                Vector2 at = o + d * (-a / b); if (Mathf.Abs(at.x * w.Dir.y - at.y * w.Dir.x) < s.WallHalf + s.B.hero.radius) return true;
            }
            return false;
        }

        // Centre to centre distance at which this enemy can hurt.
        float Reach(ref Enemy e) { var d = s.Foe(e); if (e.Role == Sim.Balloon) return d.area + 0.4f; return e.Type == 3 || e.Role == Sim.Stilt || e.Role == Sim.Leaper && e.Mode < 3 ? 0 : e.Type == 4 ? e.Radius + 0.9f : d.reach * e.Scale + e.Radius + s.B.hero.radius + 0.35f; }

        float Threat(Vector2 p, float ahead)
        {
            float t = 0; int ring = 0;
            for (int n = 0; n < nearN; n++)
            {
                ref var e = ref s.E[near[n]]; float d = (e.Pos + e.Vel * ahead - p).magnitude, k = d - Reach(ref e) * Judge[row]; if (k > 6) continue;
                if (k > 0 && d - e.Radius < s.Range) ring++;
                if (skill == 0 && d - e.Radius > 2.2f && Vector2.Dot(e.Pos - s.Pos, last.Move) < 0) continue; // a beginner forgets what is behind
                if (e.Role == Sim.Doll && e.Mode == 1) continue; float w = s.Foe(e).dmg / s.Foes[0].dmg; if (e.Type == 3 || e.Role == Sim.Stilt) w *= 0.3f; if (e.Champion) w *= 1 + 0.4f * skill;
                if (k < 0) t += w * (0.9f - k * 1.4f) * (e.Struck && e.Atk > 0 ? 0.6f : 1); else t += w * (skill == 0 ? 0.2f : 0.13f) / (k + 0.6f); // sword reach is comfortable, their reach is not
            }
            t -= Mathf.Min(ring, 6) * (0.3f + 0.12f * skill) * greed;
            if (s.BossAsleep && !walk && (p - s.DoorPos).sqrMagnitude < (s.WakeR + 1) * (s.WakeR + 1)) t += 12; // does not wake him by accident
            if (Warned(p)) t += 3 + skill * 3; if (s.Lv.tram > 0 && s.TramDue(p) < 0.8f + 0.3f * skill) t += 3 + skill * 3;
            foreach (var q in s.Shots) if (q.Kind == Shot.Ride) { if (Sim.Under(q, p, 0.5f)) t += 3 + skill * 3; } else if (q.Kind == Shot.Ring && (q.Pos + q.Vel * ahead - p).magnitude < 1.4f) t += 2 + skill;
            return t;
        }

        bool Warned(Vector2 p)
        {
            foreach (var w in s.Warns)
            {
                Vector2 o = p - w.Pos; float a = Vector2.Dot(o, w.Dir);
                if (w.Kind == 0 ? o.magnitude < w.R + 0.4f : a > 0 && a < (w.Len > 0 ? w.Len + 1 : 20) && Mathf.Abs(o.x * w.Dir.y - o.y * w.Dir.x) < w.R + 0.6f) return true;
            }
            return false;
        }

        // Damage of the readable blows that land between two moments from now if the hero keeps walking like this. low: only those a jump clears.
        float Incoming(Vector2 vel, float from, float to, bool low)
        {
            float sum = 0;
            for (int n = 0; n < nearN; n++)
            {
                ref var e = ref s.E[near[n]]; var d = s.Foe(e); Vector2 o = s.Pos - e.Pos;
                if (e.Type == 4) { if (s.Chief.rides > 0) { float hit = d.attack * 0.6f - e.ModeT; if (e.Mode == 1 && !e.Struck && hit >= from && hit < to) { Vector2 q = s.Pos + vel * hit - e.Pos; float a = Vector2.Dot(q, e.Aim); if (a > 0 && a < s.Chief.whip && Mathf.Abs(q.x * e.Aim.y - q.y * e.Aim.x) < 1.2f) sum += d.dmg * s.DmgMul; } continue; } if (!low && e.Mode == 3 && !e.Struck) { float a = Vector2.Dot(o, e.Aim); if (a > 0 && a < s.Chief.chargeSpeed * to + 2 && Mathf.Abs(o.x * e.Aim.y - o.y * e.Aim.x) < e.Radius + 0.9f) sum += d.dmg; } continue; }
                if (e.Role == Sim.Charger && e.Mode == 2 && !e.Struck) { float a = Vector2.Dot(o, e.Aim), t = a / s.B.roles.rushSpeed; if (a > 0 && t >= from * 0.5f && t < to && Mathf.Abs(o.x * e.Aim.y - o.y * e.Aim.x) < e.Radius + 0.7f) sum += d.dmg * s.B.roles.rushDmg * s.DmgMul; continue; }
                if (e.Role == Sim.Stilt || e.Role == Sim.Balloon) continue; /* their circles are counted below */ if ((e.Type != 2 && !e.Champion && !(low && skill > 0)) || e.Atk <= 0 || e.Struck) continue; // one small zombie in a crowd is not readable, raised hands of a whole ring are
                float left = Sim.Blow(e, d) - e.Atk; if (left >= from && left < to && (s.Pos + vel * left - e.Pos).magnitude < Reach(ref e)) sum += d.dmg * s.DmgMul * (e.Type < 2 ? skill == 2 ? 0.2f : 0.5f : 1); // an expert saves his breath for real blows
            }
            foreach (var w in s.Warns) { float left = w.Max - w.T; if (w.Kind == 0 && !(low && Burst(w)) && left >= from && left < to && (s.Pos + vel * left - w.Pos).magnitude < w.R + 0.2f) sum += s.Foes[w.R > 2 ? 4 : 3].dmg * s.DmgMul; }
            foreach (var q in s.Shots) if (q.Kind == Shot.Ride) { if (!low && q.Vel != default && q.Life >= from && q.Life < to && Sim.Under(q, s.Pos + vel * q.Life, 0.2f)) sum += q.Damage; } else if (q.Kind == Shot.Ring) { Vector2 o = q.Pos - s.Pos; if (o.sqrMagnitude < 9 && (o + (q.Vel - vel) * (from + 0.15f)).magnitude < 0.9f) sum += q.Damage; }
            return sum;
        }

        // No single jump clears a bursting balloon or a carousel.
        bool Burst(Warn w) { if (s.Lv.extra == null || s.Lv.extra.Length == 0) return false; for (int n = 0; n < nearN; n++) if (s.E[near[n]].Id == w.By) return s.E[near[n]].Role == Sim.Balloon; return s.Chief.rides + s.Chief.rocks > 0 && w.R == s.Chief.rideR; }

        void Choose()
        {
            int guard = 0;
            while ((s.Phase == Phase.Cards || s.Phase == Phase.Shop) && guard++ < 200)
            {
                float bs = -1e9f;
                if (s.Phase == Phase.Shop)
                {   // people pick a style and follow it
                    Balance.Node n = null; foreach (var q in s.B.nodes) if (s.CanTake(q) && s.Coins >= s.Price(q)) { float v = rng.F() + (q.big ? 2 : 0) + (q.branch == Branch ? 4 : q.branch == 0 ? -0.5f : 0); if (v > bs) { bs = v; n = q; } }
                    if (n == null || !s.Buy(n.id)) { s.LeaveShop(); goShop = -1; } continue;
                }
                int best = 0;
                for (int i = 0; i < s.Cards.Count; i++) { var c = s.Cards[i]; float v = row == 0 || Dice ? rng.F() : skill == 0 ? rng.F() * 2 + (c.Kind == 1 ? (s.SkillLv[c.Index] > 0 ? 1.4f : 2) : c.Kind == 2 ? 1 : c.Kind > 2 ? Deck(c) * 0.7f : s.B.rarities[c.Rarity].mul) : Value(c) + rng.F() * (skill == 0 ? 0 : skill == 1 ? 1.2f : 0.3f); if (Prefer != null && Prefer == (c.Kind == 1 ? s.B.skills[c.Index].id : c.Kind == 2 ? s.B.rewards[c.Index].id : c.Kind == 4 ? s.B.weapons[c.Index].id : c.Kind == 5 ? s.B.buffs[c.Index].id : s.B.stats[c.Index].id)) v += 99; if (c.Kind >= 2 && row > 0) { string id = c.Kind == 2 ? s.B.rewards[c.Index].id : c.Kind == 4 ? s.B.weapons[c.Index].id : s.B.buffs[c.Index].id; if (System.Array.IndexOf(Want, id) >= 0) v += c.Kind == 2 || (c.Kind == 4 ? s.Arm : s.BuffLv)[c.Index] == 0 ? 50 : 1; else if (System.Array.IndexOf(Never, id) >= 0) v -= 50; } if (v > bs) { bs = v; best = i; } }
                s.Pick(best);
            }
        }
        // How good a card of the deck looks to a person: fills the slots first, likes what he has, rare colours and his element.
        float Deck(Card c)
        {
            float m = s.B.rarities[c.Rarity].mul; if (c.Kind == 4) return s.Arm[c.Index] == 0 ? c.Index == Branch ? 3 : 2.3f : (c.Index == Branch ? 1.7f : 1.45f) * m * (c.U2 > 0 ? 1.25f : 1) + (c.Trick > 0 ? 1 : 0);
            switch (s.B.buffs[c.Index].id) { case "b_damage": case "b_tempo": return 1.8f * m; case "b_extra": return 2.2f; case "b_crit": case "b_area": return 1.6f * m; case "b_hp": case "b_armor": case "b_evade": return 1.5f * m; case "b_critd": return (s[Stat.Crit] > 0.3f ? 1.7f : 1) * m; case "b_xp": case "b_luck": return s.Total < 900 ? 1.5f * m : m; default: return (string.IsNullOrEmpty(s.B.buffs[c.Index].hero) ? 1.2f : 1.7f) * m; }
        }
        float Value(Card c)
        {
            if (c.Kind == 1) return s.SkillLv[c.Index] > 0 ? 2.2f : 2;
            if (c.Kind == 2 && !s.B.shops) return 2; if (c.Kind == 2) return s.B.rewards[c.Index].id == "r_glass" ? 1.5f : 2;
if (c.Kind > 2) return Deck(c);
            float m = s.B.rarities[c.Rarity].mul;
            switch (s.B.stats[c.Index].id) { case "damage": case "tempo": return 1.7f * m; case "hp": return 1.2f * m; case "armor": return 1.35f * m; case "regen": return 1.2f * m; case "xp": return s.Total < 600 ? 1.4f * m : 0.4f; case "crit": case "area": return 1.2f * m; case "speed": return 1.1f * m; default: return 0.7f * m; }
        }
    }
}

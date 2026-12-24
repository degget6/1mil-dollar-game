using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public struct Fire { public Vector2 Pos; public float R, T, Max; }

    // Four elements of the sword (lightning, fire, moon, wind), their mixes, coins and the shops that sell them.
    // Nodes are data in balance.json; what a node does is looked up here by its id.
    public partial class Sim
    {
        public const int Lightning = 1, Flame = 2, Moon = 3, Wind = 4, Mix = 5;
        public int Coins, Bought, ShopIndex = -1, ShopVisits, CoinsEarned; bool shopArmed = true;
        public readonly List<Fire> Fires = new List<Fire>();
        public float SlowT, StormT, SkyT = 6, NovaT = 3, EclipseT = 8, EclipseOn, ShieldT, TimeCool, RodT, StormEyeT, HurricaneT = 7; public bool Shield, PhoenixUsed, EyeOn; int reborn; float hurlT = -1; Vector2 hurlAt; public Vector2 ShadowPos; public float ShadowT = -1, ShadowYaw; float shadowDmg, burnClock, fireClock; int burning; bool inChain;
        public readonly int[] Owned = new int[6];
        // The look of the blade follows the element with the most nodes, 0 = plain steel.
        public int Element { get { var own = B.shops ? Owned : Arm; int b = 0; for (int i = 1; i < Mix; i++) if (own[i] > (b == 0 ? 0 : own[b])) b = i; return b; } }
        public int Burning => burning;
        public float EnemySpeed => EclipseOn > 0 ? 0.12f : SlowT > 0 ? 0.35f : 1;

        // ---------- statuses ----------
        void Ignite(int i, int spread = -1) // spread: her own flame leaps on so many times (magic.spread), a flame that has leapt once less, or one spark would burn down a street she never looked at
        {
            ref Enemy e = ref E[i]; if (e.Hp <= 0 || !Has("f1")) return; if (spread < 0) spread = B.magic.spread; e.Spread = e.Burn > 0 ? Mathf.Max(e.Spread, spread) : spread; if (e.Burn <= 0) Emit(Ev.Ignite, e.Pos);
            e.Burn = Mathf.Max(e.Burn, (Has("f2") ? B.magic.burnTime * (1.5f + 0.2f * Rank("f2")) : B.magic.burnTime) * this[Stat.Time]);
        }
        // One good push every magic.heels seconds, those between move him little: otherwise quick hands hold the whole crowd at arm's length for ever.
        Vector2 Shove(ref Enemy e, Vector2 push) { if (e.Heels > 0) return push * 0.25f; if (push.sqrMagnitude > 4) e.Heels = B.magic.heels; return push; }
        void StunIt(int i, float t) { ref Enemy e = ref E[i]; if (e.Firm > 0) return; if (e.Type == 4) t *= 0.15f; else if (e.Champion) t *= 0.4f; t *= grip; if (grip < 0.25f) return; /* deep in the hunt they shake it off */ e.Stun = t; e.Firm = t + B.magic.firm; if (e.Type == 4) return; e.Atk = 0; if (e.Role == Charger && e.Mode == 2) { e.Mode = 3; e.ModeT = 0; } } // without the pause a quick sword keeps the whole crowd asleep for ever
        void Chain(int cur, int jumps, float dmg, Vector2 from, bool stun, int w = Lightning)
        {
            if (inChain) return; inChain = true; bool sky = false; int guard = nextId++; Vector2 last = from; jumps += More(Lightning); if (Has("l2")) jumps += 1 + Rank("l2"); if (Has("x1")) dmg *= More("x1", 0.2f); float nap = B.magic.stun * More("l3", 0.25f); int sip = 1 + 3 * Rank("l7"); if (!B.shops) jumps = Mathf.Min(jumps, B.magic.leaps); /* a lone boss takes every one of them */ float fade = B.shops ? 0.92f : B.magic.fade;
            for (int k = 0; k < jumps && cur >= 0; k++)
            {
                E[cur].LastShot = guard; Vector2 at = E[cur].Pos; bool again = k > 0 && last == at; if (!again || !sky) Emit(Ev.Bolt, last, again ? 1 : 0, k, at); sky |= again; bool alive = E[cur].Hp > 0;
                Damage(cur, dmg * Mathf.Pow(fade, k), default, false, true, w); if (alive && E[cur].Hp <= 0 && Has("l7")) Stamina = Mathf.Min(this[Stat.Stamina], Stamina + sip);
                if (stun || Has("l3")) StunIt(cur, nap); if (Has("x1")) Ignite(cur); last = at;
                int to = Nearest(at, 5.5f, guard); // out of new targets: bounce back through the old ones, or strike a lone enemy (a boss) again
                if (to < 0) { guard = nextId++; E[cur].LastShot = guard; to = Nearest(at, 5.5f, guard); if (to < 0 && E[cur].Hp > 0) to = cur; }
                cur = to;
            }
            inChain = false;
        }
        bool Beyond(Vector2 p) => !B.shops && (p - Pos).sqrMagnitude > B.magic.leash * B.magic.leash; // what leaps from foe to foe by itself stays around her
        int Nearest(Vector2 p, float r, int guard)
        {
            int m = Find(p, r), best = -1; float bd = 1e9f;
            for (int q = 0; q < m; q++) { if (E[found[q]].LastShot == guard || Beyond(E[found[q]].Pos)) continue; float z = (E[found[q]].Pos - p).sqrMagnitude; if (z < bd) { bd = z; best = found[q]; } }
            return best;
        }
        int[] Around(Vector2 p, float r) { int n = Find(p, r); var a = new int[n]; Array.Copy(found, a, n); return a; } // a copy: what we do to them searches again
        void Pull(Vector2 to, float r)
        {
            Emit(Ev.Pull, to, r); float clash = Power(Moon) * B.magic.clash * More("m1", 0.4f), hang = 0.85f + 0.25f * Rank("m8");
            foreach (int i in Around(to, r))
            {
                ref Enemy e = ref E[i]; if (e.Type == 4) continue; Vector2 o = to - e.Pos; float d = o.magnitude; e.Push = Shove(ref e, o / Mathf.Max(d, 0.1f) * Mathf.Min(d * 4.5f, 17) / (e.Champion || e.Type == 2 ? 1.8f : 1));
                Damage(i, clash, default, false, true, Moon); if (Has("m8") && e.Firm <= 0) { StunIt(i, hang); if (!e.Champion) e.Lift = hang; }
            }
            if (Has("x5") && holeT <= 0) { holeT = 0.55f; holeAt = to; }
            if (Has("x3")) Whirl(to, default, 1.7f, 2.3f, Power(Moon) * 0.55f * More("x3", 0.35f));
        }
        // Moon and lightning: a moment after the pull the whole heap bursts.
        float holeT; Vector2 holeAt;
        void Hole(float dt)
        {
            dodgeT -= dt; if (holeT <= 0 || (holeT -= dt) > 0) return; float r = 2.8f * Wide(Moon); Emit(Ev.Hole, holeAt, r);
            foreach (int i in Around(holeAt, r)) { Damage(i, Power(Lightning) * 1.4f, default, false, true, Lightning); StunIt(i, 0.7f); }
        }
        // Wind: a tornado carries whoever it touches around itself and cuts again and again. The moon and the wind leave one standing still.
        void Whirl(Vector2 at, Vector2 v, float life, float r, float dmg)
        {
            int n = 0, old = -1; for (int i = Shots.Count - 1; i >= 0; i--) if (Shots[i].Kind == Shot.Tornado) { n++; old = i; }
            if (n >= 3) Shots.RemoveAt(old); Shoot(Shot.Tornado, at, v, life * this[Stat.Time], r * Wide(Wind), dmg, Wind); Emit(Ev.Tornado, at);
        }
        void Blow(int i, Vector2 push) { ref Enemy e = ref E[i]; if (e.Type == 4) return; bool held = e.Heels > 0; e.Push = Shove(ref e, push / (e.Champion || e.Type == 2 ? 2.2f : 1)); if (Has("w3") && !held) e.Blown = 0.6f; if (e.Type < 2 && !e.Champion) e.Atk = 0; }
        void Gust(Vector2 fwd)
        {
            float len = 7 * Wide(Wind); Emit(Ev.Gust, Pos, YawOf(fwd), 0, new Vector2(len, 0)); int bolts = 0; float cut = Power(Wind) * B.magic.gust * More("w1", 0.3f), storm = Power(Wind) * 0.8f * More("x4", 0.35f);
            foreach (int i in Around(Pos, len))
            {
                Vector2 o = E[i].Pos - Pos; float d = o.magnitude; if (d > 1.2f && Vector2.Dot(o / d, fwd) < 0.64f) continue; // who is too heavy to fly takes the whole blow
                Damage(i, cut * (E[i].Type == 4 || E[i].Type == 2 || E[i].Champion ? Has("w3") ? 3.4f : 2.4f : 1), default, false, true, Wind); if (Has("x6")) { if (E[i].Burn > 0) Damage(i, Power(Flame) * 1.5f, default, false, true, Flame); Ignite(i); } Blow(i, (fwd * 2 + o.normalized).normalized * ((17 - d) * W(Wind, WS.Knock))); if (Has("x4") && bolts < 4 && E[i].Hp > 0) { bolts++; Chain(i, 2, storm, E[i].Pos, false, Wind); }
            }
            if (Has("w7")) for (int k = Shots.Count - 1; k >= 0; k--)
            {
                var q = Shots[k]; if (q.Kind == Shot.Ring ? (q.Pos - Pos).sqrMagnitude > 30 : q.Kind != Shot.Spit || (q.To - Pos).sqrMagnitude > 12) continue;
                Shots.RemoveAt(k); if (q.Kind == Shot.Spit) Warns.RemoveAll(w => w.Kind == 0 && w.Pos == q.To);
            }
        }
        void Crash(int i, int with) // a blown zombie meets a wall or another one
        {
            E[i].Blown = 0; float d = Power(Wind) * B.magic.crash * More("w3", 0.4f) * W(Wind, WS.Knock); Damage(i, d, default, false, true, Wind); StunIt(i, 0.5f); if (with >= 0) { E[with].Blown = 0; Damage(with, d, default, false, true, Wind); }
        }
        void LandBlast(float fall)
        {
            float r = 3.1f * Wide(Wind), hit = Power(Wind) * 0.09f * More("w6", 0.4f); foreach (int i in Around(Pos, r)) { Damage(i, hit * Mathf.Min(fall, 14), default, false, true, Wind); Blow(i, (E[i].Pos - Pos).normalized * 11); }
        }
        void Winds(float dt)
        {
            if (Has("w9") && (StormEyeT -= dt) <= 0)
            {   // the eye of the storm: opens when she is surrounded, closes when nobody is left around
                int n = Find(Pos, 3.2f); EyeOn = n >= (EyeOn ? 3 : 6); StormEyeT = EyeOn ? 1.1f : 0.2f;
                if (EyeOn) { Emit(Ev.WindBlade, Pos, 4.6f, 1); float cut = Power(Wind) * 0.6f * More("w9", 0.4f); foreach (int i in Around(Pos, 4.6f)) { Damage(i, cut, default, false, true, Wind); Blow(i, (E[i].Pos - Pos).normalized * 8); } }
            }
            if (Has("w11") && (HurricaneT -= dt) <= 0)
            {
                if (Find(Pos, 11) < 6) HurricaneT = 0.5f;
                else { HurricaneT = 20; hurlT = 1.2f; hurlAt = Pos; Emit(Ev.Hurricane, Pos, 13); foreach (int i in Around(Pos, 13)) { StunIt(i, 1.4f); if (E[i].Type != 4) E[i].Lift = 1.2f; Vector2 o = E[i].Pos - Pos; E[i].Push = new Vector2(o.y, -o.x).normalized * 9; } }
            }
            if (hurlT > 0 && (hurlT -= dt) <= 0) foreach (int i in Around(hurlAt, 14)) Damage(i, Power(Wind) * 4.2f * More("w11", 0.35f), default, false, true, Wind);
        }
        void FireBurst(Vector2 at, float r, float dmg, float knock, int spread = -1)
        {
            Emit(Ev.FireBurst, at, r); foreach (int i in Around(at, r)) { Damage(i, dmg, (E[i].Pos - at).normalized * knock, false, true, Flame); if (spread != 0) Ignite(i, spread < 0 ? spread : spread - 1); }
        }

        // ---------- hooks called from the main rules ----------
        void ElementStrike(Vector2 fwd, float dmg) // after every swing of the sword
        {
            if (!B.shops && Has("f1")) foreach (int i in Around(Mark(SwingRange * 0.6f), SwingRange * 0.75f * Wide(Flame))) Ignite(i); // the flame reaches beyond the blade
            float r = Has("m2") ? 1.3f + 0.15f * Rank("m2") : 1;
            if (Has("l1") && swings % 3 == 0) for (int k = 0; k < struck.Count && k < B.magic.forks; k++) { Vector2 at = E[struck[k].Item1].Pos; int c = Nearest(at, 4, -1); if (c >= 0) Chain(c, 3, Power(Lightning) * B.magic.chain * More("l1", 0.3f), k == 0 ? Pos : at, false); } // a bolt out of every zombie the blade has just touched
            if (Has("l9") && swings % 7 == 0) { Shoot(Shot.Ball, Pos + fwd, fwd * 4.5f, 3.2f, 0.9f, Power(Lightning) * 0.7f * More("l9", 0.35f), Lightning); Emit(Ev.BallOut, Pos); }
            if (Has("f6") && swings % 4 == 0) { Shoot(Shot.FireWave, Pos + fwd, fwd * 14, 0.9f, 1.5f * Wide(Flame), Power(Flame) * 1.3f * More("f6", 0.35f), Flame); Emit(Ev.FireWave, Pos, SwingYaw); }
            if (Has("w1") && swings % 3 == 0) Gust(fwd);
            if (Has("w5") && swings % 7 == 0) Whirl(Pos + fwd * 1.5f, fwd * 5, 3.4f, 1.8f, Power(Wind) * 1.2f * More("w5", 0.35f));
            if (Has("m1") && swings % 3 == 0) Pull(Mark(2.2f), 5.5f * r * Mathf.Sqrt(B.shops ? 1 : Wide(Moon)));
            if (Has("m3") && swings % 4 == 0)
            {
                int c = 1 + Rank("m7") + (int)this[Stat.Extra]; float cut = Power(Moon) * 1.5f * More("m3", 0.35f) * More("x2", 0.25f); for (int k = 0; k < c; k++) Shoot(Shot.Moon, Pos + fwd, Dir(SwingYaw + k * Mathf.Min(50, 330f / c) - Mathf.Min(25, 165f / c) * (c - 1)) * 15, 1.9f, 1.7f * Wide(Moon), cut, Moon);
                Emit(Ev.MoonSlash, Pos, SwingYaw);
            }
            if (Has("m6"))
            {   // the double looks for the thickest crowd near the hero and repeats the swing there
                int best = -1, most = 0; for (int k = 0; k < 6 && EN > 0; k++) { int i = Rng.Int(EN); float d = (E[i].Pos - Pos).magnitude; if (d < 3 || d > 10) continue; int m = Find(E[i].Pos, 2.4f); if (m > most) { most = m; best = i; } }
                if (best >= 0) { ShadowPos = E[best].Pos - (E[best].Pos - Pos).normalized * 1.2f; ShadowYaw = YawOf(E[best].Pos - Pos); ShadowT = 0.35f; shadowDmg = dmg * 0.55f * More("m6", 0.25f) * (B.shops ? 1 : W(Moon, WS.Dmg) / B.weapons[Moon].dmg); Emit(Ev.Shadow, ShadowPos, ShadowYaw); foreach (int i in Around(ShadowPos, 2.7f)) SwordHit(i, shadowDmg, (E[i].Pos - ShadowPos).normalized * 2); }
            }
        }
        // Everything the blade itself touches.
        void SwordHit(int i, float dmg, Vector2 push)
        {
            bool eclipse = EclipseOn > 0 && E[i].Type < 4 && !E[i].Champion && E[i].Hp < E[i].MaxHp * 0.4f; if (eclipse) dmg = 1e6f;
            Damage(i, dmg, push, true); if (E[i].Hp <= 0 && !B.shops) { Fury = Mathf.Min(1, Fury + B.sword.furyGain); furyWait = 1.2f; } Ignite(i);
        }
        void ElementDash(Vector2 from) // while the dash runs
        {
            if (Has("l4")) foreach (int i in Around(Pos, 1.7f)) if (E[i].OrbitT <= 0) { E[i].OrbitT = 0.35f; Damage(i, Power(Lightning) * 1.2f * More("l4", 0.5f), DashDir * 3, false, true, Lightning); StunIt(i, B.magic.stun); Emit(Ev.Bolt, from, 0, 0, E[i].Pos); }
            if (Has("f4") && (Fires.Count == 0 || (Fires[Fires.Count - 1].Pos - Pos).sqrMagnitude > 1)) AddFire(Pos, (1 + 0.15f * Rank("f4")) * Broad(W(Flame, WS.Size)), 2.2f + Rank("f4"));
        }
        void AddFire(Vector2 p, float r, float time) { if (Fires.Count > 60) Fires.RemoveAt(0); Fires.Add(new Fire { Pos = p, R = r, Max = time }); }
        void ElementDashStart()
        {
            if (Has("m5") && TimeCool <= 0 && Find(Pos, 4.5f) > 0) { TimeCool = 8; SlowT = 1.7f + 0.5f * Rank("m5"); Emit(Ev.TimeSlow, Pos); }
        }
        bool ElementGuard(Vector2 from) // true when the blow is cancelled
        {
            if (Shield) { Shield = false; ShieldT = 16.5f - 2.5f * Rank("m9"); HurtT = 0.6f; Emit(Ev.ShieldOff, Pos); return true; }
            if (Has("l6") && RodT <= 0) { RodT = 4; foreach (int i in Around(Pos, 4.5f)) { Emit(Ev.Bolt, Pos, 0, 0, E[i].Pos); Damage(i, Power(Lightning) * 0.8f * More("l6", 0.6f), (E[i].Pos - Pos).normalized * 5, false, true, Lightning); StunIt(i, 1.2f); } }
            return false;
        }
        bool Reborn()
        {
            if (!Has("f11") || PhoenixUsed) return false; PhoenixUsed = ++reborn >= Rank("f11"); Hp = this[Stat.MaxHp] * 0.6f; SafeT = 2.5f; Emit(Ev.Phoenix, Pos); FireBurst(Pos, 9, Power(Flame) * 8, 12);
            for (int k = 0; k < 10; k++) AddFire(Pos + Dir(k * 36) * 3.4f, 1.2f, 4); return true;
        }
        readonly List<Enemy> fallen = new List<Enemy>(); // what the dead leave behind happens in the next tick, when the grid is fresh
        void ElementKill(in Enemy e)
        {
            if (e.Burn > 0)
            {
                if (Has("f3") && e.Spread > 0) { int left = 1 + Rank("f3"); foreach (int i in Around(e.Pos, 3.6f)) if (E[i].Burn <= 0 && !Beyond(E[i].Pos) && left-- > 0) Ignite(i, e.Spread - 1); }
                if (Has("f5") && burstBudget > 0) { burstBudget--; FireBurst(e.Pos, 2.3f * Broad(W(Flame, WS.Size)), Power(Flame) * 0.75f * More("f5", 0.35f), 3, e.Spread); }
            }
            if (e.Stun > 0 && Has("l10")) { int c = Nearest(e.Pos, 5, -1); if (c >= 0) Chain(c, 2, Power(Lightning) * 0.6f * More("l10", 0.4f), e.Pos, false); }
        }
        int burstBudget; float leechAcc;
        float LeechMost(float more = 0) => B.shops ? B.run.leechMax : B.run.leechFrom + B.run.leechMore * (this[Stat.Leech] + more); // health a second at most, however many fall: with one ceiling for all the second card gave nothing in a big crowd
        float Weak(in Enemy e) => e.Burn > 0 && Has("f8") ? 0.68f - 0.08f * Rank("f8") : 1;

        void Elements(float dt)
        {
            Hole(dt); burstBudget = 3; foodBudget = Mathf.Min(foodBudget + B.run.foodPerMin * (Has("f10") ? 1.3f + 0.5f * Rank("f10") : 1) * (1 + this[Stat.Luck] * 0.5f) * dt / 60, 4); float drink = Mathf.Min(leechAcc, LeechMost() * dt); leechAcc -= drink; Heal(drink); coinBudget = Mathf.Min(coinBudget + B.magic.coinsPerMin * dt / 60, 8); SlowT -= dt; EclipseOn -= dt; TimeCool -= dt; RodT -= dt; ShadowT -= dt; burning = 0;
            for (int i = 0, n = fallen.Count; i < n; i++) ElementKill(fallen[i]); fallen.Clear();
            // burning
            burnClock += dt * W(Flame, WS.Rate); bool tick = burnClock >= 0.5f; if (tick) burnClock = 0; float scorch = Power(Flame) * B.magic.burn * More("f1", 0.3f) * (Has("f2") ? 1.2f + 0.3f * Rank("f2") : 1);
            for (int i = 0; i < EN; i++)
            {
                ref Enemy e = ref E[i]; e.Stun -= dt; e.Firm -= dt; e.Heels -= dt; e.Blown -= dt; e.Lift = Mathf.Max(0, e.Lift - dt); if (e.Burn <= 0) continue; burning++; e.Burn -= dt;
                if (tick) Damage(i, scorch * (e.Type == 4 ? 2.2f : 1 + 0.004f * e.MaxHp / Mathf.Max(1, HpMul)), default, false, !B.shops, Flame);
            }
            fireClock += dt; bool ftick = fireClock >= 0.25f; if (ftick) fireClock = 0;
            for (int i = Fires.Count - 1; i >= 0; i--) { var f = Fires[i]; f.T += dt; Fires[i] = f; if (ftick) { int n = Find(f.Pos, f.R); for (int q = 0; q < n; q++) Ignite(found[q]); } if (f.T >= f.Max) Fires.RemoveAt(i); }
            if (Has("f7") && burning >= 5) Heal((1 + Rank("f7")) * dt);
            if (Has("f9") && (NovaT -= dt) <= 0) { if (Find(Pos, 6) > 3) { NovaT = 7; FireBurst(Pos, 6.5f * Wide(Flame), Power(Flame) * 1.6f * More("f9", 0.35f), 9); } else NovaT = 0.3f; }
            // storm
            if (Has("l5") && (StormT -= dt) <= 0) { int n = Find(Pos, 9); StormT = n > 0 ? 0.75f : 0.2f; if (n > 0) { int c = found[Rng.Int(n)]; Emit(Ev.Bolt, E[c].Pos, 1, 0, E[c].Pos); Chain(c, 2, Power(Lightning) * 1.1f * More("l5", 0.35f), E[c].Pos, false); } }
            if (Has("l11") && (SkyT -= dt) <= 0)
            {
                if (Find(Pos, 14) < 6) SkyT = 0.5f;
                else { SkyT = 18; Emit(Ev.Sky, Pos, 14); foreach (int i in Around(Pos, 14)) { Emit(Ev.Bolt, E[i].Pos, 1, 0, E[i].Pos); Damage(i, Power(Lightning) * 3.2f * More("l11", 0.35f), default, false, true, Lightning); StunIt(i, 1.6f); if (Has("x1")) Ignite(i); } }
            }
            Winds(dt);
            // moon
            if (Has("m9") && !Shield && (ShieldT -= dt) <= 0) { Shield = true; Emit(Ev.ShieldOn, Pos); }
            if (Has("m11") && (EclipseT -= dt) <= 0) { if (Find(Pos, 10) < 6) EclipseT = 0.5f; else { EclipseT = 24; EclipseOn = 3.5f + Rank("m11"); Emit(Ev.Eclipse, Pos); } }
        }

        // ---------- coins and shops ----------
        void DropCoins(in Enemy e)
        {
            if (e.Champion) { for (int k = 0; k < 5; k++) Gems.Add(new Gem { Pos = e.Pos + Dir(k * 72) * 0.9f, Kind = 3, Xp = Share(B.magic.championCoins * Loot / 5) }); return; }
            // The crowd grows a hundred times during the night, so coins come by a budget per minute, not by the number of the dead.
            if (coinBudget >= 1 && Rng.F() < B.magic.coinChance * Foe(e).coins) { coinBudget--; Gems.Add(new Gem { Pos = e.Pos - Vector2.right * 0.5f, Kind = 3, Xp = Share(Loot) }); }
        }
        float coinBudget = 3, foodBudget = 2, sweepAt;
        float payAcc; public void Pay(int c) { payAcc += c * this[Stat.CoinGain]; int w = (int)payAcc; payAcc -= w; Coins += w; CoinsEarned += w; }
        public int Price(Balance.Node n) => Mathf.RoundToInt(n.price * (1 + B.magic.priceStep * Bought) * (1 + B.magic.rankStep * (Rank(n.id) - (n.branch > 0 ? 0 : 1)))); // of the next rank
        // Every shop sells the whole circle.
        public bool CanAfford() { if (B.shops) foreach (var n in B.nodes) if (CanTake(n) && Coins >= Price(n)) return true; return false; }
        void Shops()
        {
            if (!B.shops) return;
            int near = -1; for (int i = 0; i < Map.Shops.Count; i++) if ((Map.Shops[i].Pos - Pos).sqrMagnitude < (shopArmed ? 4 : 30)) near = i;
            if (near < 0) { shopArmed = true; return; }
            if (!shopArmed || DashT > 0 || !Grounded) return; shopArmed = false; ShopIndex = near; ShopVisits++; Phase = Phase.Shop; Emit(Ev.ShopIn, Pos, 0, near);
        }
        public bool Buy(string id)
        {
            if (Phase != Phase.Shop) return false; var n = Array.Find(B.nodes, x => x.id == id); if (n == null || !CanTake(n) || Coins < Price(n)) return false;
            Coins -= Price(n); Bought++; Own(n); Emit(Ev.Node, Pos, 0, n.branch); return true;
        }
        void Own(Balance.Node n)
        {
            bool first = Nodes.Add(n.id); ranks[n.id] = Rank(n.id) + 1; if (first) Owned[n.branch]++; if (B.shops) Apply(Stat.SwordDmg, B.magic.swordStep + (n.branch > 0 ? 0 : B.magic.coreStep)); // every purchase also sharpens the blade
            if (n.id == "f11") PhoenixUsed = false; float part = first ? 1 : 0.5f; // the next ranks of a stat give half of the first
            if (!string.IsNullOrEmpty(n.stat)) Apply((Stat)Enum.Parse(typeof(Stat), n.stat), n.add * part); if (!string.IsNullOrEmpty(n.stat2)) Apply((Stat)Enum.Parse(typeof(Stat), n.stat2), n.add2 * part);
            if (!B.shops) foreach (var m in B.nodes) if (m.branch == Mix && Rank(m.id) == 0 && CanTake(m)) { Own(m); Emit(Ev.MixFound, Pos, 0, Array.IndexOf(B.nodes, m)); } // two elements meet
        }
        public void Give(string id) { var n = Array.Find(B.nodes, x => x.id == id); if (n != null && Rank(id) < MaxRank(n)) Own(n); } // tests
        // The keeper sweeps the crowd away from the door, so leaving is never a trap.
        public void LeaveShop()
        {
            if (Phase != Phase.Shop) return; Rehash(); Phase = Phase.Running; ShopIndex = -1; bool sweep = Total >= sweepAt; SafeT = Mathf.Max(SafeT, sweep ? 1.5f : 0.4f); Emit(Ev.ShopOut, Pos, sweep ? 7 : 0);
            if (sweep) { sweepAt = Total + 20;
            foreach (int i in Around(Pos, 7)) { E[i].Push = (E[i].Pos - Pos).normalized * 14; StunIt(i, 1); } } NextChoice(); // not twice in 20 seconds: the door must not be a shield
        }
    }
}

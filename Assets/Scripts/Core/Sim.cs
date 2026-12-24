using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public enum Phase { Running, Cards, Shop, Travel, Won, Lost }
    public enum Ev { Swing, Hit, Crit, Kill, PlayerHurt, Dash, Gem, Heal, Level, ParcelDrop, Explosion, Bolt, Wave, MoonSlash, Shot, Scooter, OrbitHit, Spit, Splash, Slam, Thud, SlamWarn, ChargeWarn, Ring, Roar, Horde, Champion, BossIn, QuestStart, QuestDone, QuestFail, Magnet, NoStamina, Death, Win, Node, Ignite, Pull, FireBurst, BallOut, FireWave, Shadow, TimeSlow, ShieldOn, ShieldOff, Phoenix, Sky, Eclipse, ShopIn, ShopOut, Coin, Disco, Siren, Snack, Airmail, Turbo, Thermos, DoorOpen, Travel, Jump, Land, Gust, Tornado, Hurricane, WindBlade, GuardHit, GuardBreak, Evade, LampOn, SawOut, Spikes, Bell, ChestOpen, ChestDear, MixFound, Hole, Wall, WallHit, WallBreak, Burst, Whip, Ride, LightsOut, Leap, Stomp, HuntOn, Dust, Storm, Throw, Sweep, RocketOut, Raid, Zap, Gun, SaleOn, SaleOff, TramBell, TramHit, LanternOn, LanternOut }
    public struct Event { public Ev Kind; public Vector2 A, B; public float V; public int N, K, Id; } // K and Id of Kill: which picture of the crowd, see Sim.LookOf, and who it was
    public struct Input2 { public Vector2 Move; public bool Dash, Sprint, Jump; public Vector2 Look; } // Look: where the camera looks, zero = where she runs

    public struct Enemy
    {
        public int Type, Id, LastShot, DashN; public ulong HitBy; // LastShot: one lightning chain, HitBy: a bit for every piercing shot that already hit
        public Vector2 Pos, Vel, Push; public float Hp, MaxHp, Yaw, Radius, Scale;
        public float Atk;      // > 0 while an attack plays, counts seconds
        public bool Struck;    // the attack already landed
        public float Cool, Flash, Anim, OrbitT, See; public bool Sees, Champion, Elite;
        public float Burn, Stun, Lift, Firm, Blown, Heels; public int Spread; // Spread: how many more times this fire can leap to a neighbour; the rest: seconds left; Heels: was just thrown back, stands firm against the next pushes; Firm: just woke up, cannot be stunned again yet; Blown: flies with the wind and may crash
        public int Mode; public float ModeT; public Vector2 Aim; // boss
        public float Slow; public int WetN; public int Role; public float Guard; // Role: 0 plain, 1 flanker, 2 charger, 3 shield bearer, 4-7 the park, 9 the moon (Sim.Stilt and on); Guard: what is left of the shield
    }
    public enum Shot { Wave, Moon, Bullet, Scooter, Spit, Ring, Ball, FireWave, Tornado, Saw, Ride, Rocket }
    public struct Projectile { public Shot Kind; public int Id, Slot, Arm; public Vector2 Pos, Vel; public float Life, Radius, Damage, T; public Vector2 To; }
    public struct Gem { public Vector2 Pos; public int Xp; public bool Pulled; public float V; public int Kind; } // 0 xp, 1 food, 2 magnet, 3 coin
    public struct Parcel { public Vector2 Pos; public float T, Dmg, R; public int By; } // Dmg > 0: dropped from the sky; By: the weapon it counts for when not the parcel itself, then R is its radius
    public struct Warn { public Vector2 Pos, Dir; public float R, T, Max, Len; public int Kind, By; } // 0 circle, 1 line; Len: how long the line is, 0 = the rush of the boss; By: the zombie it belongs to
    public struct Card { public int Kind, Index, Rarity, U1, U2, Trick; public float Value; } // kind 0 stat, 1 skill, 2 reward for a delivery; without shops 4 weapon, 5 buff, see Arms.cs

    // The whole game without any graphics. The view draws it; the balance bots play it thousands of times faster.
    public partial class Sim
    {
        public readonly Balance B; public CityMap Map { get; private set; } public Flow Flow { get; private set; }
        public Rng Rng; public Phase Phase = Phase.Running;
        public readonly float[] S = new float[(int)Stat.Count];
        public float Time, Hp, Stamina, StaminaWait, HurtT, SafeT, DashT, RushT, Yaw;
        public Vector2 Pos, Vel, DashDir, Face = Vector2.up; public float Air, AirV; public bool Grounded => Air <= 0 && AirV <= 0; // metres above the street, metres per second
        public int Level = 1, Xp, Kills, Rerolls, ChestPoints, LevelPoints, Deliveries; public float DamageDone, Healed;
        public readonly Enemy[] E = new Enemy[MaxE]; public int EN; public const int MaxE = 1100; // a boss and his helpers fit on top of a crowd of 1000
        public readonly List<Projectile> Shots = new List<Projectile>(); public readonly List<Gem> Gems = new List<Gem>();
        public readonly List<Parcel> Parcels = new List<Parcel>(); public readonly List<Warn> Warns = new List<Warn>();
        public readonly List<Event> Events = new List<Event>();
        public readonly int[] SkillLv; readonly float[] skillT; public readonly HashSet<string> Nodes = new HashSet<string> { "core" };
        public readonly List<Card> Cards = new List<Card>();
        public int BossIndex = -1; public float BossHp, BossMax;
        public float OrbitA; public int Combo; public float SwingT, SwingYaw, SwingArc, SwingRange; float hitT = -1, hitMul; bool hitWhirl; int swings; public float HitIn => hitT; // seconds until the blow lands
        public int QuestStage; public Vector2 QuestFrom; public float QuestT; // 0 none, 1 an altar has lit up at QuestFrom
        public float HordeT; int champN; float spawnAcc, flowT; int nextId = 1; Vector2 flowAt = new Vector2(1e6f, 0);
        int[] head; readonly int[] next = new int[MaxE]; const float HC = 2f; int hw, hh; struct Disc { public float X, Y, R; } readonly Disc[] body = new Disc[MaxE]; int ticks; // body: place and radius of everyone, close together in memory for the push-apart

        public Sim(Balance b, CityMap m, int seed, Flow flow = null, int stage = 0, int[] route = null)
        {
            B = b; Rng = new Rng(seed); Route = route ?? Straight(b);
            var h = b.hero;
            S[(int)Stat.MaxHp] = h.hp; S[(int)Stat.Regen] = h.regen; S[(int)Stat.Armor] = h.armor; S[(int)Stat.Crit] = h.crit; S[(int)Stat.CritDmg] = h.critDmg;
            S[(int)Stat.Stamina] = h.stamina; S[(int)Stat.Arc] = b.sword.arc;
            foreach (var one in new[] { Stat.CoinGain, Stat.Damage, Stat.AtkSpeed, Stat.Speed, Stat.Magnet, Stat.StaminaRegen, Stat.Area, Stat.XpGain, Stat.SwordDmg, Stat.Knock, Stat.BigDmg, Stat.Range, Stat.DashCost, Stat.SkillDmg, Stat.Time, Stat.MothDmg, Stat.MothRate, Stat.Dust }) S[(int)one] = 1;
            SkillLv = new int[b.skills.Length]; skillT = new float[b.skills.Length];
            Hp = h.hp; Stamina = h.stamina; Rerolls = h.rerolls; if (!b.shops) StartDeck(); Enter(m, stage, flow);
        }

        public float this[Stat s] => S[(int)s];
        public bool Has(string node) => Nodes.Contains(node);
        public float DashCost => B.hero.dashCost * this[Stat.DashCost];
        public float MagnetR => B.hero.magnet * this[Stat.Magnet];
        // Long blades are fun, but one swing must not clear the street: past reachSoft every next metre is harder to get, past reachMost there is none.
        public float Range => Soft(Blade); float Soft(float r) { float a = B.sword.reachSoft, b = B.sword.reachMost - a; return B.shops || b <= 0 || r <= a ? r : a + b * (1 - Mathf.Exp((a - r) / b)); }
        float Blade => B.sword.range * Kit.range * this[Stat.Range] * (B.shops ? Mathf.Sqrt(this[Stat.Area]) : Mathf.Pow(this[Stat.Area], 0.7f) * W(0, WS.Size)) * (1 + B.sword.fury * Fury);
        public float Fury; float furyWait; // 0..1: grows with every kill of the blade, melts when the killing stops
        public int Charges; float chargeT; int dashN; // dashes for free: they are spent first and come back by themselves
        public float ChargePart => Charges >= (int)this[Stat.Dashes] ? 1 : chargeT / B.sword.dashRest;
        void DashRest(float dt)
        {
            if ((furyWait -= dt) <= 0) Fury = Mathf.Max(0, Fury - B.sword.furyFade * dt);
            int most = (int)this[Stat.Dashes]; if (Charges >= most) { chargeT = 0; return; } chargeT += dt * this[Stat.StaminaRegen]; if (chargeT >= B.sword.dashRest) { chargeT = 0; Charges++; }
        }
        void DashCut()
        {
            if (B.sword.dash <= 0) return; float dmg = W(0, WS.Dmg) * this[Stat.SwordDmg] * B.sword.dash * (1 + B.sword.dashMore * this[Stat.Dashes]);
            foreach (int i in Around(Pos, B.sword.dashR * Mathf.Pow(Range / B.sword.range, 0.5f))) if (E[i].DashN != dashN) { E[i].DashN = dashN; SwordHit(i, dmg, ((E[i].Pos - Pos).normalized + DashDir) * 3); }
        }
        void Emit(Ev k, Vector2 a, float v = 0, int n = 0, Vector2 b = default) => Events.Add(new Event { Kind = k, A = a, B = b, V = v, N = n });
        static Vector2 Dir(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        static float YawOf(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        public void Tick(float dt, Input2 input)
        {
            if (Phase != Phase.Running) return;
            Time += dt; Total += dt; if (BossIndex >= 0) fought += dt;
            MoveHero(dt, input);
            flowT -= dt;
            if (flowT <= 0 || (Pos - flowAt).sqrMagnitude > 9) { Flow.Build(Pos); flowT = 0.3f; flowAt = Pos; }
            Sales(dt); Spawn(dt);
            Rehash();
            MoveEnemies(dt);
            Rehash();
            Attack(dt); Skills(dt); MoveShots(dt); MoveGems(dt); Quest(dt); Elements(dt); Rewards(dt); MothTick(dt); Boxes(dt); Happen(dt); ParkTick(dt); TramTick(dt); FrostTick(dt); if (Hunting) { HuntT += dt; grip = 1 / (1 + B.hunt.grip * Chase(B.hunt.hpDouble)); Choke(dt); }
            for (int i = Warns.Count - 1; i >= 0; i--) { var w = Warns[i]; w.T += dt; if (w.T >= w.Max || w.By > 0 && !Swinging(w.By)) Warns.RemoveAt(i); else Warns[i] = w; }
            for (int i = EN - 1; i >= 0; i--) if (E[i].Hp <= 0 && E[i].Mode >= 0) Kill(i);
            Rehash();
            if (Hp <= 0 && !Reborn()) { Hp = 0; Phase = Phase.Lost; Emit(Ev.Death, Pos); }
            if (Phase == Phase.Running) { Wake(); Door(); } if (Phase == Phase.Running) Shops(); if (Phase == Phase.Running) NextChoice();
        }

        // ---------- hero ----------
        void MoveHero(float dt, Input2 input)
        {
            var h = B.hero; Vector2 mv = Vector2.ClampMagnitude(input.Move, 1);
            SafeT -= dt; DashRest(dt); HurtT -= dt; RushT -= dt; StaminaWait -= dt;
            if (input.Dash && DashT <= 0)
            {
                if (Charges > 0 || Stamina >= DashCost)
                {
                    if (Charges > 0) Charges--; else { Stamina -= DashCost; StaminaWait = h.staminaDelay; } dashN = nextId++; DashT = h.dashTime; SafeT = h.dashSafe; if (Flutters) { DashT *= B.moth.time; SafeT = DashT + 0.1f; } DashDir = mv.sqrMagnitude > 0.01f ? mv.normalized : Face; AirV = 0; StickT = 0;
                    if (Has("l8")) RushT = 1.3f + 0.7f * Rank("l8"); RushT = Mathf.Max(RushT, rushDash); Emit(Ev.Dash, Pos, 0, 0, DashDir); ElementDashStart();
                    int p = Skill("parcel");
                    if (SkillLv[p] > 0 && skillT[p] <= 0) { skillT[p] = Every(p); for (int k = 0; k < Many(p); k++) Parcels.Add(new Parcel { Pos = Pos + DashDir * (k * 2.2f), T = 0.55f + k * 0.12f }); Emit(Ev.ParcelDrop, Pos); }
                }
                else Emit(Ev.NoStamina, Pos);
            }
            Jump(dt, input.Jump);
            float sp = h.speed * this[Stat.Speed] * (burning >= 5 && Has("f7") ? 1.2f : 1) * (LandT > 0 ? 0.6f : 1) * (StickT > 0 ? B.park.stickSlow : 1) * Numb; Vector2 was = Pos;
            if (DashT > 0) { DashT -= dt; Vel = DashDir * h.dashSpeed * (Flutters ? B.moth.dash : 1); }
            else
            {
                bool sprint = input.Sprint && mv.sqrMagnitude > 0.1f && Stamina > 0;
                if (sprint) { sp *= h.sprintMul; Stamina -= h.sprintCost * (Has("w10") ? 0.25f : 1) * dt; StaminaWait = h.staminaDelay; }
                Vel = Vector2.MoveTowards(Vel, mv * sp, (Grounded ? 55 : h.airTurn) * dt);
            }
            if (StaminaWait <= 0) Stamina = Mathf.Min(this[Stat.Stamina], Stamina + h.staminaRegen * this[Stat.StaminaRegen] * dt);
            Stamina = Mathf.Max(0, Stamina);
            Fly(Vel * dt, dt); if (Walls.Count > 0) Bump(was); if (DashT > 0) { DashCut(); ElementDash(was); if (Flutters) MothDust(); }
            if (Vel.sqrMagnitude > 0.5f) Face = Vel.normalized; Look = input.Look.sqrMagnitude > 0.01f ? input.Look.normalized : Face;
            Yaw = Mathf.MoveTowardsAngle(Yaw, YawOf(Face), 900 * dt);
            Hp = Mathf.Min(this[Stat.MaxHp], Hp + this[Stat.Regen] * dt);
        }

        public readonly float[] HurtBy = new float[16]; public int LastHurt = -1; public bool God; // for the run journal; God: tests see every blow, but health stays
        public void Hurt(float dmg, Vector2 from, int by = -1) // by: enemy type, 5 spit, 6 ring, 7 charge, 8-13 the park and the moon, 14 the dust of the hunt, 15 a tram, see By
        {
            if (SafeT > 0 && by >= 0) Dodged(); if (SafeT > 0 || HurtT > 0 || by >= 0 && Air > (by == 7 || by == 11 || by == 12 || by == 15 ? B.hero.chargeClear / B.hero.jumpClear : 1) * Clear) return; if (ElementGuard(from)) return; // blows land on the street, a jump clears them; a charging boss only from high up
            bool boss = by == 4 || by == 6 || by == 7 || by == 12 || by == 15; if (by >= 0 && this[Stat.Evade] > 0 && Rng.F() < Dodge * (boss ? 0.5f : 1)) { HurtT = B.hero.hurtPause; Emit(Ev.Evade, Pos); return; }
            if (Kit.block > 0 && Vector2.Dot(from - Pos, Face) > 0) dmg *= 1 - Kit.block; dmg *= Balance.ArmorMul(this[Stat.Armor] * (boss && !B.shops ? 0.5f : 1)); if (!B.shops) dmg = Softened(dmg); if (!God) Hp -= dmg; if (by >= 0) { HurtBy[by] += dmg; LastHurt = by; } if (by == 5 && Lv.sticky > 0) StickT = Lv.sticky; HurtT = B.hero.hurtPause; Emit(Ev.PlayerHurt, Pos, dmg, by, from);
        }
        // The chance that a blow misses. The first cards give what they say, a pile of them never more than half; bosses halve it, and the armour as well, or she could stand still in front of them.
        public float Dodge => DodgeAt(this[Stat.Evade]); public float DodgeAt(float evade) => B.shops ? 1 - 1 / (1 + evade) : 0.5f * evade / (0.5f + evade);
        void Heal(float v) { float b = Hp; Hp = Mathf.Min(this[Stat.MaxHp], Hp + v); Healed += Hp - b; }

        // ---------- enemies ----------
        // How strong the crowd is, in times the first minute. Megabonk's way: the minutes of the night add little and evenly, a new city is a step up, in every city tougher ones join by the minute, and once it is overrun it multiplies.
        // Nothing here looks at the hero: whoever grew well feels it, whoever ran on too early feels that as well.
        public float HpMul => (Night0(B.growth.hpMin) + Lv.hp + Mathf.Pow(B.growth.swarmHp, Swarm) - 1) * (1 + B.growth.rankHp * Mathf.Min(Stay, Lv.rise)) * Twice(Chase(B.hunt.hpDouble));
        public float DmgMul => (Night0(B.growth.dmgMin) + Lv.dmg + Mathf.Pow(B.growth.swarmDmg, Swarm) - 1) * (1 + B.growth.rankDmg * Mathf.Min(Stay, Lv.rise)) * Twice(Chase(B.hunt.dmgDouble));
        float Night0(float perMinute) => 1 + perMinute * Total / 60;
        public float SpeedMul => 1 + B.run.speedPerMin * Mathf.Min(Heat, 16) + B.run.speedLate * Mathf.Clamp(Danger - 1, 0, 2) + (Hunting ? Mathf.Min(3, B.hunt.speed * HuntT / 60) : 0); // past danger 1 running in circles stops helping, and in the hunt nobody outruns them for ever
        static float Twice(float times) => Mathf.Pow(2, Mathf.Min(80, times)); // after an hour of the hunt the numbers would run into infinity, and what comes out of infinity cannot be killed

        void WaveNow(out float alive, out float rate, float[] mix)
        {
            // One table of waves by danger; every city plays its own part of it.
            float at = Lv.waveTo > 0 ? Mathf.Min(1, Lv.waveFrom + (Lv.waveTo - Lv.waveFrom) * Danger) : Mathf.Lerp(Lv.waveFrom, 1, Danger); if (Stage > 0 && B.run.arrive > 0) at = Mathf.Min(at, Mathf.Lerp(B.run.arriveFrom, at, Time / B.run.arrive)); /* a new city lets her look around first */ if (Hunting) at = 1; /* waveTo: the row reached at danger 1, so a short stay does not mean a sudden crowd */ int k = 0; while (k < B.waves.Length - 2 && B.waves[k + 1].at <= at) k++;
            var a = B.waves[k]; var b = B.waves[k + 1]; float t = Mathf.Clamp01((at - a.at) / (b.at - a.at));
            float full = B.waves[B.waves.Length - 1].alive; alive = Mathf.Lerp(a.alive, b.alive, t); alive *= Mathf.Lerp(1, B.run.maxAlive / full, alive / full); /* another limit changes the peak, not the first minutes */ rate = Mathf.Lerp(a.rate, b.rate, t);
            for (int i = 0; i < mix.Length; i++) mix[i] = Mathf.Lerp(a.mix[i], b.mix[i], t); for (int i = 0; i < 3; i++) roles[i] = Mathf.Lerp(a.roles[i], b.roles[i], t);
        }
        readonly float[] mix = new float[4];
        void Spawn(float dt)
        {
            WaveNow(out float alive, out float rate, mix);
            var r = B.run;
            if (Due(ref hordeAt, r.hordeEvery)) { HordeT = r.hordeTime; Emit(Ev.Horde, Pos); }
            HordeT -= dt; if (HordeT > 0) { alive *= r.hordeCrowd; rate *= 2.5f; } else if (Sale) { alive *= Lv.saleCrowd; rate *= 2.5f; }
            if (Due(ref champAt, r.championEvery)) { champN++; int kind = champN % 3; if (SpawnAt(kind == 1 ? 2 : kind == 2 ? 0 : 1, 14, 30, true)) { SetRole(EN - 1, kind == 1 ? 0 : kind == 0 ? Flanker : Lv.sticky > 0 ? 0 : Bearer); Emit(Ev.Champion, E[EN - 1].Pos); } } // a brute, a shield bearer, a flanker in turn
            if (BossIndex >= 0) alive *= Chief.crowd; if (QuestStage > 0 && (Pos - QuestFrom).sqrMagnitude < 900) { alive *= B.run.carryCrowd; rate *= B.run.carryRate; } // the dead guard the altar
            alive *= 1 + this[Stat.Curse] * 0.6f; rate *= 1 + this[Stat.Curse] * 0.6f; alive = Mathf.Min(alive, HordeT > 0 ? r.hordeMax : r.maxAlive); spawnAcc = Mathf.Min(spawnAcc + rate * dt, 12);
            while (spawnAcc >= 1 && EN < alive)
            {
                spawnAcc -= 1; float x = Rng.F(); int t = 0; while (t < 3 && x > mix[t]) x -= mix[t++];
                bool elite = t < 2 && Rng.F() < B.growth.elite; if (!SpawnAt(t, 17, 38, false, elite) || elite || t > 1 || Special(EN - 1)) continue; float z = Rng.F(); SetRole(EN - 1, t == 1 ? z < roles[0] ? Flanker : 0 : z < roles[1] ? Charger : z < roles[1] + roles[2] ? Bearer : 0);
            }
        }
        bool Due(ref float at, float every) { if (Time < at) return false; bool missed = Time > at + 3; at = Time + every; return !missed; } // a test that starts late does not get everything it missed
        bool SpawnAt(int type, float min, float max, bool champion, bool elite = false)
        {
            if (EN >= E.Length - 1 || Flow.VisitedCount == 0) return false;
            Vector2 p = Pos; float bestScore = -1e9f; bool ambush = type < 4 && Vel.sqrMagnitude > 9 && Rng.F() < B.roles.ambush; // waits around the corner she runs to
            for (int k = 0; k < 14; k++)
            {
                int c = Flow.Visited[Rng.Int(Flow.VisitedCount)]; Vector2 q = Flow.Center(c); float air = (q - Pos).magnitude, d = Flow.Dist[c] / 5f;
                float s = -Mathf.Max(0, min - air) * 4 - Mathf.Max(0, d - max * 1.4f) - Mathf.Max(0, air - max) + Rng.F() * 6;
                if (air < 32 && Vector2.Dot((q - Pos).normalized, Face) > 0.5f && Map.Ray(Pos, (q - Pos).normalized, air, CityMap.Tall) >= air) s -= 14; // not in plain sight
                if (ambush && Vector2.Dot((q - Pos).normalized, Vel.normalized) > 0.4f) s += 9;
                if (s > bestScore) { bestScore = s; p = q; }
            }
            Add(type, p + new Vector2(Rng.Range(-.3f, .3f), Rng.Range(-.3f, .3f)), champion, elite); return true;
        }
        public void Add(int type, Vector2 p, bool champion, bool elite = false)
        {
            if (EN >= E.Length) return; var d = Foes[type]; float hp = (champion && type < 2 ? Foes[2].hp * 0.6f : d.hp) * HpMul * (1 + this[Stat.Curse]) * (champion ? B.run.championHp : 1); if (type == 4) hp = d.hp; else if (elite) hp = d.hp * HpMul * (1 + this[Stat.Curse]) * B.growth.eliteHp;
            float sc = elite ? 1.25f : champion ? 1.3f : type == 4 ? 1 : Rng.Range(0.92f, 1.08f);
            E[EN++] = new Enemy { Type = type, Id = nextId++, Pos = p, Hp = hp, MaxHp = hp, Radius = d.radius * sc, Scale = sc, Yaw = YawOf(Pos - p), Anim = Rng.F() * 10, Champion = champion, Elite = elite, See = Rng.F() * 0.3f, Cool = 0.4f, OrbitT = 0 };
        }

        void Rehash()
        {
            Array.Fill(head, -1);
            for (int i = 0; i < EN; i++) { ref Enemy e = ref E[i]; int c = Hash(e.Pos); next[i] = head[c]; head[c] = i; body[i] = new Disc { X = e.Pos.x, Y = e.Pos.y, R = e.Radius }; }
        }
        int Hash(Vector2 p) => Mathf.Clamp((int)((p.y - Map.Origin.y) / HC), 0, hh - 1) * hw + Mathf.Clamp((int)((p.x - Map.Origin.x) / HC), 0, hw - 1);
        // Collect enemies whose body touches the circle.
        readonly int[] found = new int[MaxE];
        int Find(Vector2 p, float r)
        {
            int n = 0; float R = r + 1.6f;
            int i0 = Mathf.Max(0, (int)((p.x - R - Map.Origin.x) / HC)), i1 = Mathf.Min(hw - 1, (int)((p.x + R - Map.Origin.x) / HC));
            int j0 = Mathf.Max(0, (int)((p.y - R - Map.Origin.y) / HC)), j1 = Mathf.Min(hh - 1, (int)((p.y + R - Map.Origin.y) / HC));
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                    for (int e = head[j * hw + i]; e >= 0; e = next[e])
                    { float rr = r + E[e].Radius; if ((E[e].Pos - p).sqrMagnitude < rr * rr && E[e].Hp > 0) found[n++] = e; }
            return n;
        }

        // Whoever is far away and only walks thinks on every third tick and keeps going straight in between.
        const float FarOff = 20; const int Lazy = 3;
        void Coast(int i, float dt)
        {
            ref Enemy e = ref E[i]; float edt = dt * EnemySpeed; e.Flash = Mathf.Max(0, e.Flash - dt * 7); e.OrbitT -= dt; e.Cool -= dt; e.See -= dt; e.Anim += edt * Mathf.Clamp(e.Vel.magnitude / Mathf.Max(0.1f, Foe(e).speed), 0.25f, 1.5f);
            Vector2 p = e.Pos + e.Vel * edt; if (Map.Free(p)) { e.Pos = p; body[i].X = p.x; body[i].Y = p.y; }
        }
        void MoveEnemies(float dt)
        {
            ticks++;
            float eager = B.roles.lunge * Mathf.Clamp01(Stage + Time / 120); // in the first two minutes they mostly swing on the spot
            for (int i = 0; i < EN; i++)
            {
                ref Enemy e = ref E[i]; var d = Foe(e); Vector2 to = Pos - e.Pos; float dist = to.magnitude; Vector2 dir = dist > 0.01f ? to / dist : Vector2.up;
                bool lazy = dist > FarOff && e.Type < 4 && e.Atk <= 0 && e.Stun <= 0 && e.Blown <= 0 && (e.Role != Charger || e.Mode == 0) && e.Role != Doll && e.Push.sqrMagnitude < 0.01f; if (lazy && (ticks + e.Id) % Lazy != 0) { Coast(i, dt); continue; } int late = lazy ? Lazy : 1; // late: ticks this thought stands for
                e.Flash = Mathf.Max(0, e.Flash - dt * 7); e.OrbitT -= dt; e.Cool -= dt; e.See -= dt;
                if (e.See <= 0) { e.See = 0.25f; e.Sees = dist < 40 && Map.Ray(e.Pos, dir, dist, CityMap.Blocked) >= dist; }
                float edt = dt * EnemySpeed; if (dist < 6 && Has("r_freeze")) edt *= B.shops || Cold == 1 ? 0.65f : 0.5f; if (e.Slow > 0) { e.Slow -= dt; edt *= 0.55f; } if (EyeOn && dist < 5) edt *= 0.55f; if (e.Stun > 0) edt = e.Type == 4 ? dt * 0.4f : 0; if (e.Role == Doll) { bool still = Watched(e, dir, dist); e.Mode = still ? 1 : 0; if (still) { edt = 0; e.Vel = default; } }
                if (e.Type == 4) { MoveBoss(i, edt, dir, dist); body[i].X = e.Pos.x; body[i].Y = e.Pos.y; continue; }
                float reach = d.reach * (e.Type == 3 ? 1 : e.Scale) + e.Radius + B.hero.radius, sp = d.speed * SpeedMul * (e.Champion ? B.run.championSpeed : 1);
                Vector2 want = default;
                if (Rush(ref e, edt, dir, dist, ref want, ref sp) || Hop(ref e, edt, dir, dist, ref want, ref sp) || Pantomime(ref e, edt, dir, dist)) { }
                else if (e.Atk > 0)
                {
                    e.Atk += edt; bool marks = Marks(e); if (e.Type < 2 && !marks && !e.Struck) want = dir * (e.Type == 1 ? eager * 1.6f : eager); // steps into the blow
                    if (!e.Struck && e.Type < 2 && !marks && High && e.Atk >= d.attack * 0.5f && (e.Type == 1 || e.Champion)) e.Atk = d.attack * 0.5f - 0.12f; // quick ones keep the hand raised and wait for her to land
                    if (!e.Struck && e.Atk >= Blow(e, d))
                    {
                        e.Struck = true; float dmg = d.dmg * Weak(e) * DmgMul * (e.Champion ? B.run.championDmg : e.Elite ? B.growth.eliteDmg : 1);
                        if (e.Type == 3)
                        {
                            Vector2 at = Pos + Vel * (Rng.F() < 0.5f ? 0.35f : 0.85f); Map.Resolve(ref at, 0.2f); // some spit where she is, some where she runs
                            Shots.Add(new Projectile { Kind = Shot.Spit, Id = nextId++, Pos = e.Pos, To = at, Life = 0.95f, Damage = dmg, Radius = 1.5f });
                            Warns.Add(new Warn { Pos = at, R = 1.5f, Max = 0.95f }); Emit(Ev.Spit, e.Pos);
                        }
                        else if (marks) { Vector2 at = e.Aim; float r = Area(e); Emit(e.Role == Balloon ? Ev.Burst : Ev.Thud, at, r); if ((Pos - at).magnitude < r + 0.15f) Hurt(dmg, e.Pos, By(e)); if (e.Role == Balloon) e.Hp = -999; } // bursts for good and leaves nothing
                        else if (dist < reach + 0.35f) Hurt(dmg, e.Pos, By(e));
                    }
                    if (e.Atk >= d.attack) { e.Atk = 0; e.Cool = marks ? 0.9f : e.Type == 3 ? Rng.Range(2.2f, 3.4f) : 0.35f; }
                }
                else if (dist < reach && e.Sees) { if (e.Cool <= 0) { e.Atk = 0.001f; e.Struck = false; if (Marks(e)) { e.Aim = e.Role == Stilt ? Pos + Vel * (Rng.F() < 0.5f ? 0 : d.attack * 0.4f) : e.Role == Balloon ? e.Pos : e.Pos + dir * (e.Radius + 0.95f); Warns.Add(new Warn { Pos = e.Aim, R = Area(e), Max = Blow(e, d), By = e.Id }); } } if (e.Type == 3 && dist < 5) want = -dir * 0.7f; }
                else want = Approach(ref e, dir, dist, edt * late) * (e.Role == Flanker ? 1.1f : e.Guard > 0 ? 0.85f : 1);
                // keep apart
                Vector2 sep = default; int c = Hash(e.Pos), ci = c % hw, cj = c / hw, seen = 0; float ex = e.Pos.x, ey = e.Pos.y, er = e.Radius;
                for (int y = Mathf.Max(0, cj - 1); y <= Mathf.Min(hh - 1, cj + 1); y++)
                    for (int x = Mathf.Max(0, ci - 1); x <= Mathf.Min(hw - 1, ci + 1); x++)
                        for (int o = head[y * hw + x]; o >= 0 && seen < 10; o = next[o])
                        {
                            ref Disc b = ref body[o]; float dx = ex - b.X, dy = ey - b.Y, rr = (er + b.R) * 1.05f, q = dx * dx + dy * dy;
                            if (q >= rr * rr || o == i) continue; seen++; Vector2 df = new Vector2(dx, dy);
                            float m = Mathf.Sqrt(q); sep += (m > 0.001f ? df / m : Dir(e.Id * 77)) * ((rr - m) / rr) * (b.R > er * 1.3f ? 2 : 1);
                            if (e.Blown > 0 && e.Push.sqrMagnitude > 20) Crash(i, o);
                        }
                e.Vel = Vector2.MoveTowards(e.Vel, want * sp, sp * (e.Mode == 2 ? 60 : 6) * edt * late); e.Push = Vector2.MoveTowards(e.Push, default, (e.Push.magnitude * 5 + 4) * dt / Mathf.Sqrt(Hang));
                Vector2 from = e.Pos; e.Pos += e.Vel * edt + (e.Push * grip + Vector2.ClampMagnitude(sep, 1.2f) * 4.5f) * dt;
                float room = e.Radius + B.hero.radius; Vector2 off = e.Pos - Pos; // never stand inside the hero
                if (off.sqrMagnitude < room * room && DashT <= 0 && !High) e.Pos = Pos + (off.sqrMagnitude > 1e-4f ? off.normalized : Vector2.up) * room;
                Vector2 go = e.Pos - from; e.Pos = from; if (Map.Move(ref e.Pos, go, Mathf.Min(e.Radius, 0.45f)) && e.Blown > 0 && e.Push.sqrMagnitude > 20) Crash(i, -1); body[i].X = e.Pos.x; body[i].Y = e.Pos.y;
                Vector2 look = e.Role == Charger && e.Mode > 0 && e.Mode < 3 ? e.Aim : e.Guard > 0 && dist < 9 ? dir : e.Atk > 0 ? (Marks(e) && e.Role != Balloon ? e.Aim - e.Pos : dir) : e.Vel.sqrMagnitude > 0.2f ? e.Vel : dir;
                e.Yaw = Mathf.MoveTowardsAngle(e.Yaw, YawOf(look), (e.Guard > 0 ? 110 : 420) * edt * late); e.Anim += edt * (e.Atk > 0 ? 1 : Mathf.Clamp(e.Vel.magnitude / Mathf.Max(0.1f, d.speed), 0.25f, 1.5f));
                if (dist > 62 && Rng.F() < dt * late) { e.Hp = -999; } // lost far behind: comes back near the hero as a new one
            }
        }

        // The brute hits a marked spot, not the hero: whoever leaves the circle in time is safe.
        bool Swinging(int id) { for (int i = 0; i < EN; i++) if (E[i].Id == id) return E[i].Hp > 0 && E[i].Atk > 0; return false; } // a dead brute takes its warning along
        const float BruteR = 1.35f;

        // Boss: walks, slams with a warned circle, charges along a warned line, calls helpers, second half adds rings of rubble.
        void MoveBoss(int i, float dt, Vector2 dir, float dist)
        {
            if (E[i].Mode < 0) { E[i].Yaw = YawOf(Map.Spawn - E[i].Pos); E[i].Anim += dt * 0.25f; E[i].Vel = E[i].Push = default; return; } // asleep with his back to the door
            ref Enemy e = ref E[i]; var d = Foes[4]; var b = Chief; float rage = 1 + (Time - wokeAt) / 60 * b.ragePerMin; BossHp = e.Hp; BossMax = e.MaxHp; BossIndex = i; skinHit = Mathf.Max(0, skinHit - B.run.bossSkin * e.MaxHp * dt); guardHit = Mathf.Max(0, guardHit - B.run.bossGuard * e.MaxHp * dt);
            bool angry = e.Hp < e.MaxHp * 0.5f; float rate = (angry ? 1.3f : 1) * rage; e.ModeT += dt * rate; e.Push = default; Vector2 v = default; float dmg = d.dmg * DmgMul * rage * InDark(e.Pos); if (angry && !dimmed && b.dark > 0) { dimmed = true; DarkT = b.dark; Emit(Ev.LightsOut, e.Pos, b.dark); }
            switch (e.Mode)
            {
                case 0:
                    v = (e.Sees ? dir : Flow.Dir(e.Pos)) * d.speed * rate; e.Yaw = Mathf.MoveTowardsAngle(e.Yaw, YawOf(v.sqrMagnitude > .1f ? v : dir), 200 * dt);
                    if (e.ModeT > b.pause)
                    {
                        // Never the same twice in a row, so every meeting with him looks different. With nothing else to do he walks on.
                        int pick = Rng.Int(10), next = NextBlow(b, dist, e.Sees, pick); for (int k = 1; k < 10 && next == lastBlow; k++) next = NextBlow(b, dist, e.Sees, (pick + k) % 10); if (next == lastBlow) break;
                        e.ModeT = 0; e.Struck = false; lastBlow = next; e.Mode = next; e.Aim = dir;
                        if (next == 1 && b.rides > 0) Warns.Add(new Warn { Pos = e.Pos, Dir = dir, R = WhipR, Max = d.attack * 0.6f / rate, Kind = 1, Len = b.whip });
                        else if (next == 1) { Vector2 at = e.Pos + dir * 2.6f; Warns.Add(new Warn { Pos = at, R = b.slamRadius, Max = d.attack * 0.6f / rate }); Emit(Ev.SlamWarn, at); }
                        else if (next == 2) { Warns.Add(new Warn { Pos = e.Pos, Dir = dir, R = e.Radius * 1.1f, Max = b.chargeWarn / rate, Kind = 1 }); Emit(Ev.ChargeWarn, e.Pos, 0, 0, dir); }
                        else if (next == 7) { Warns.Add(new Warn { Pos = e.Pos, R = b.sweepR, Max = SweepLen * SweepAt / rate }); Emit(Ev.SlamWarn, e.Pos); }
                        else if (next != 6) Emit(Ev.Roar, e.Pos, 0, next == 5 ? 1 : 0);
                    }
                    break;
                case 1:
                    e.Yaw = YawOf(e.Aim);
                    if (!e.Struck && e.ModeT >= d.attack * 0.6f)
                    {
                        e.Struck = true; if (b.rides > 0) { Whip(ref e, dmg); break; } Vector2 at = e.Pos + e.Aim * 2.6f; Emit(Ev.Slam, at, b.slamRadius); if ((Pos - at).magnitude < b.slamRadius) Hurt(dmg, at, 4);
                        if (angry) RingOfRubble(at, dmg * 0.3f);
                    }
                    if (e.ModeT >= d.attack) { e.Mode = 0; e.ModeT = 0; }
                    break;
                case 2: e.Yaw = YawOf(e.Aim); if (e.ModeT >= b.chargeWarn) { e.Mode = 3; e.ModeT = 0; e.Struck = false; } break;
                case 3:
                    v = e.Aim * b.chargeSpeed; if (!e.Struck && dist < e.Radius + 0.9f) { e.Struck = true; Hurt(dmg * 1.1f, e.Pos, 7); }
                    if (e.ModeT >= b.chargeTime) { e.Mode = 0; e.ModeT = 0; }
                    break;
                case 4:
                    if (!e.Struck && e.ModeT > 0.7f)
                    {
                        e.Struck = true; for (int k = 0; k < b.summon && EN < B.run.maxAlive; k++) { Vector2 p = e.Pos + Dir(k * 360f / b.summon) * 3.2f; Map.Resolve(ref p, 0.45f); if (!Map.Free(p)) p = e.Pos; Add(k % 3 == 0 ? 1 : 0, p, false); }
                        if (angry && b.ringCount > 0) RingOfRubble(e.Pos, dmg * 0.3f);
                    }
                    if (e.ModeT > 1.3f) { e.Mode = 0; e.ModeT = 0; }
                    break;
                case 6: e.Yaw = Mathf.MoveTowardsAngle(e.Yaw, YawOf(dir), 160 * dt); if (!e.Struck && e.ModeT > ThrowLen * ThrowAt) { e.Struck = true; Hurl(e.Pos + Dir(e.Yaw) * 1.4f - Dir(e.Yaw + 90) * 0.2f, b.throws + (angry ? 2 : 0), dmg * b.throwDmg); } if (e.ModeT > ThrowLen) { e.Mode = 0; e.ModeT = 0; } break;
                case 7: if (!e.Struck && e.ModeT > SweepLen * SweepAt) { e.Struck = true; Emit(Ev.Sweep, e.Pos, b.sweepR); if (dist < b.sweepR) Hurt(dmg * b.sweepDmg, e.Pos, 4); if (angry && b.ringCount > 0) RingOfRubble(e.Pos, dmg * 0.25f); } if (e.ModeT > SweepLen) { e.Mode = 0; e.ModeT = 0; } break;
                case 5: if (!e.Struck && e.ModeT > 0.5f) { e.Struck = true; if (b.rocks > 0) Rocks(b.rocks + (angry ? 2 : 0), dmg); else Rides(b.rides + (angry ? 1 : 0), dmg); } if (e.ModeT > 1.4f) { e.Mode = 0; e.ModeT = 0; } break;
            }
            e.Vel = v; Vector2 before = e.Pos; bool wall = Map.Move(ref e.Pos, v * dt, 0.45f);
            if (e.Mode == 3 && wall && (e.Pos - before).magnitude < b.chargeSpeed * dt * 0.4f) { e.Mode = 0; e.ModeT = -0.8f; Emit(Ev.Slam, e.Pos, 2.5f); }
            e.Atk = e.Mode == 1 ? e.ModeT : 0; e.Anim += dt * (v.sqrMagnitude > 0.1f ? rate : 0.3f);
        }
        public const float ThrowLen = 1.2f, ThrowAt = 0.55f, SweepLen = 1.3f, SweepAt = 0.62f, Flight = 0.95f; int lastBlow; // the clips Throw and Sweep strike at these moments
        // What he does next: 1 slam or whip, 2 charge, 4 calls people, 5 rides or stones from the sky, 6 throws something heavy, 7 turns around with both arms.
        static int NextBlow(Balance.Boss b, float dist, bool sees, int roll)
        {
            if (b.rides > 0) return dist < b.sweepR + 0.5f && roll < 3 ? 7 : dist < b.whip && roll < 5 ? 1 : roll < 7 && sees && b.throws > 0 ? 6 : roll < 9 ? 5 : 4;
            if (dist < 6.5f) return roll < 3 ? 1 : roll < 6 && b.sweepR > 0 ? 7 : roll < 7 && b.throws > 0 ? 6 : roll < 9 && sees ? 2 : b.rocks > 0 ? 5 : 4;
            return !sees ? b.rocks > 0 && roll < 6 ? 5 : 4 : roll < 4 && b.throws > 0 ? 6 : roll < 7 ? 2 : b.rocks > 0 && roll < 9 ? 5 : 4;
        }
        // The first flies where she will be if she just keeps running, the others beside her: a turn or a dash saves.
        // from: where his hand is when the arm swings.
        void Hurl(Vector2 from, int n, float dmg)
        {
            for (int k = 0; k < n; k++)
            {
                Vector2 to = Pos + Vel * Flight * 0.8f, side = (to - from).normalized; side = new Vector2(-side.y, side.x); if (k > 0) to += side * ((k % 2 == 0 ? 1 : -1) * (k + 1) / 2 * Chief.throwR * 1.9f); float fly = Flight + 0.12f * k;
                Shots.Add(new Projectile { Kind = Shot.Ride, Id = nextId++, Slot = 2, Pos = to, To = from, Life = fly, Radius = Chief.throwR, Damage = dmg }); Warns.Add(new Warn { Pos = to, R = Chief.throwR, Max = fly });
            }
            Emit(Ev.Throw, from);
        }
        void RingOfRubble(Vector2 at, float dmg)
        {
            for (int k = 0; k < Chief.ringCount; k++) Shots.Add(new Projectile { Kind = Shot.Ring, Id = nextId++, Pos = at, Vel = Dir(k * 360f / Chief.ringCount) * Chief.ringSpeed, Life = 2.6f, Radius = 0.45f, Damage = dmg });
            Emit(Ev.Ring, at);
        }

        // ---------- damage ----------
        void Damage(int i, float dmg, Vector2 push, bool sword, bool canCrit = true, int w = 0) // w: the weapon it came from
        {
            ref Enemy e = ref E[i]; if (e.Hp <= 0 || Shielded(i, sword)) return;
            bool big = e.Type == 2 || e.Type == 4 || e.Champion, crit = false; float extra = 1; if (canCrit) { float odds = this[Stat.Crit] + W(w, WS.Crit); crit = Rng.F() < odds; if (crit) extra = this[Stat.CritDmg] + W(w, WS.CritDmg) + (B.shops ? 0 : Mathf.Max(0, odds - 1)); if (crit && nChip > 0 && Rng.F() < 0.2f * nChip) extra *= 2; } dmg *= ItemMul(e); if (e.Stun > 0) dmg *= 1 + this[Stat.Sting]; // a chance over 100% goes into the strength
            dmg *= (this[Stat.Damage] + (B.shops ? B.run.dmgPerLevel * (Level - 1) : 0)) * Rng.Range(0.9f, 1.1f) * (big ? this[Stat.BigDmg] : 1) * extra;
            if (e.Type == 4 && !B.shops) dmg = Skin(dmg, e.MaxHp); dmg = Mathf.Min(dmg, e.Hp); e.Hp -= dmg; DamageDone += dmg; DamageBy[w] += dmg; e.Flash = 1; e.Push += Shove(ref e, push / (Foe(e).heavy * (1 + B.run.steady * Heat))); /* a hardened crowd is not kept at arm's length by blows alone */
            Emit(crit ? Ev.Crit : Ev.Hit, e.Pos, dmg, e.Type, push);
        }
        float skinHit, guardHit, magnetAt, grip = 1; // grip: how far pushes and stuns still work, fades in the hunt, or a quick blade would hold any crowd off for ever
        // A boss cannot lose more than a share of his health in a second: even the wildest build has to fight him for a while.
        // Before that comes his guard: bossGuard of his health a second he feels in full, from all beyond it only bossSoft. A weak build notices nothing, a wild one still wins sooner, but not in half a minute.
        float Skin(float dmg, float max) { if (B.run.bossGuard > 0) { float free = Mathf.Min(dmg, Mathf.Max(0, B.run.bossGuard * 6 * max - guardHit)); guardHit += free; dmg = free + (dmg - free) * B.run.bossSoft; } float room = Mathf.Max(0, B.run.bossSkin * max - skinHit), took = Mathf.Min(dmg, room); skinHit += took; return took + (dmg - took) * 0.01f / (1 + dmg / max); }
        int Share(float v) { int w = (int)v; return w + (Rng.F() < v - w ? 1 : 0); } // whole things, right on average
        void Kill(int i)
        {
            var e = E[i]; bool lost = e.Hp < -900; E[i] = E[--EN]; if (BossIndex == EN) BossIndex = i;
            if (lost) return;
            Kills++; leechAcc = Mathf.Min(leechAcc + this[Stat.Leech], LeechMost()); Events.Add(new Event { Kind = Ev.Kill, A = e.Pos, V = e.Yaw, N = e.Type, K = LookOf(e), Id = e.Id, B = new Vector2(e.Scale, e.Champion ? 1 : 0) });
            if (e.Burn > 0 || e.Stun > 0) fallen.Add(e);
            if (e.Type == 4) { BossIndex = -1; BossHp = 0; BossDead = true; DarkT = 0; Pay(B.magic.bossCoins); if (!B.shops) ChestPoints++; Emit(Ev.Win, Pos); if (!LastStage) OpenDoor(); else { HuntFrom = Kills; Emit(Ev.HuntOn, Pos); } return; }
            int xp = Share((e.Champion ? B.run.championXp : Foe(e).xp * (e.Elite ? B.growth.eliteXp : 1)) * Loot * DarkLoot);
            if (Gems.Count < 350) Gems.Add(new Gem { Pos = e.Pos, Xp = xp });
            else { int k = Rng.Int(Gems.Count); var g = Gems[k]; if (g.Kind == 0) { g.Xp += xp; Gems[k] = g; } else if (Gems.Count < 500) Gems.Add(new Gem { Pos = e.Pos, Xp = xp }); } // among food and coins the experience must not get lost
            DropCoins(e);
            float r = Rng.F(); if (Hp < this[Stat.MaxHp] * 0.35f) r /= B.run.healLuck; r /= (1 + this[Stat.Luck]) * (1 + B.run.healEarly * Mathf.Clamp01(1 - Total / 240)); // food turns up more often for the lucky, for a hero in trouble and in the first minutes
            if (e.Burn > 0 && Has("f10")) r /= 3; if (r < B.run.healChance) { if (foodBudget >= 1) { foodBudget--; Gems.Add(new Gem { Pos = e.Pos + Vector2.right * 0.6f, Kind = 1 }); } } // by a budget, like coins
            else if (r < B.run.healChance + B.run.magnetChance && Total >= magnetAt) { magnetAt = Total + B.run.magnetEvery; Gems.RemoveAll(g => g.Kind == 2); Gems.Add(new Gem { Pos = e.Pos + Vector2.right * 0.6f, Kind = 2 }); } // one at a time, the old one goes: by chance alone thousands of kills covered the street with them
        }

        // ---------- sword ----------
        void Attack(float dt)
        {
            SwingT -= dt;
            if (volley < volleyN) Volley(dt);
            if (hitT >= 0) { hitT -= dt; if (hitT < 0) Strike(); }
            if (SwingT > 0) return;
            int n = Ranged ? 0 : Find(Pos, Range * 1.12f), best = Ranged ? Aimed(0, default, -1) : -1; float bd = 1e9f;
            for (int k = 0; k < n; k++) { float q = (E[found[k]].Pos - Pos).magnitude - E[found[k]].Radius; if (Vector2.Dot((E[found[k]].Pos - Pos).normalized, Face) > 0) q -= 0.6f; if (q < bd) { bd = q; best = found[k]; } }
            if (best < 0) return;
            float speed = this[Stat.AtkSpeed] * W(0, WS.Rate) * Zeal * (RushT > 0 ? 1.7f : 1) * (TurboOn > 0 ? 2 : 1); swings++; Combo = (Combo + 1) % 3;
            hitWhirl = Has("w8") && swings % 5 == 0; hitMul = hitWhirl ? B.sword.thirdMul * More("w8", 0.25f) : Combo == 2 ? B.sword.thirdMul : 1;
            if (nCap > 0 && ranFar >= 12) { hitMul *= 1 + 1.5f * nCap; ranFar = 0; }
            SwingT = B.sword.cooldown * Kit.cooldown / speed; hitT = B.sword.hitDelay / Mathf.Max(1, speed); SwingYaw = YawOf(E[best].Pos - Pos);
            SwingArc = hitWhirl ? 360 : Mathf.Min(360, this[Stat.Arc] * Kit.arc + (Combo == 2 ? 30 : 0)); SwingRange = Range * (hitWhirl ? 1.1f + 0.1f * Rank("w8") : 1);
            Emit(Ev.Swing, Pos, SwingYaw, hitWhirl ? 3 : Combo, new Vector2(SwingArc, SwingRange));
        }
        void Strike()
        {
            if (Ranged && !hitWhirl) { Loose(hitMul); return; }
            struck.Clear(); if (SwingArc >= 359 && hitWhirl) Emit(Ev.WindBlade, Pos, SwingRange); int n = Find(Pos, SwingRange); Vector2 fwd = Dir(SwingYaw); float dmg = W(0, WS.Dmg) * this[Stat.SwordDmg] * hitMul, cos = Mathf.Cos(SwingArc * 0.5f * Mathf.Deg2Rad);
            for (int k = 0; k < n; k++)
            {
                Vector2 o = E[found[k]].Pos - Pos; float m = o.magnitude; Vector2 u = m > 0.01f ? o / m : fwd; float dot = Vector2.Dot(u, fwd), slack = E[found[k]].Radius / Mathf.Max(m, 0.5f);
                if (SwingArc >= 359 || dot + slack >= cos) struck.Add((found[k], u * (B.sword.knock * Kit.knock * this[Stat.Knock] * W(0, WS.Knock) * hitMul)));
            }
            foreach (var (i, push) in struck) SwordHit(i, dmg, push);
            if (Ranged) Loose(1); else ElementStrike(fwd, dmg); // a whirl around the shooter comes on top of the shot
        }
        // The small helpers hit a bunch, not one: everyone close to the place gets it too.
        void Splat(Vector2 at, float r, float dmg, int w, int but = -1) { foreach (int i in Around(at, r)) if (i != but) Damage(i, dmg, (E[i].Pos - at).normalized * 4, false, true, w); }
        readonly List<(int, Vector2)> struck = new List<(int, Vector2)>();
        // A piercing shot owns a free bit (1-63) while it flies, so it hits every enemy once even when shots overlap.
        public void Shoot(Shot k, Vector2 p, Vector2 v, float life, float r, float dmg, int w = 0)
        {
            int slot = 0;
            if (k != Shot.Bullet && k != Shot.Rocket) { ulong used = 1; foreach (var q in Shots) used |= 1UL << q.Slot; while (slot < 63 && (used >> slot & 1) != 0) slot++; for (int i = 0; i < EN; i++) E[i].HitBy &= ~(1UL << slot); }
            Shots.Add(new Projectile { Kind = k, Id = nextId++, Slot = slot, Pos = p, Vel = v, Life = life, Radius = r, Damage = dmg, Arm = w });
        }

        // ---------- the drone grows up ----------
        int droneShot; float raidAt; public int DroneLv => Arm[First + 2]; public bool Rockets => !B.shops && B.drone != null && DroneLv >= B.drone.rocketLevel; public bool Raids => !B.shops && B.drone != null && DroneLv >= B.drone.raidLevel;
        // Over the thickest of a few places near her: a row of parcels, from her side outwards.
        void Raid(int near, float dmg, int me)
        {
            raidAt = Time + B.drone.raidEvery / this[Stat.AtkSpeed]; near = Find(Pos, 13); if (near == 0) return; int m = Mathf.Min(6, near), most = -1; var at = new Vector2[m]; Vector2 best = Pos; for (int i = 0; i < m; i++) at[i] = E[found[Rng.Int(near)]].Pos;
            foreach (var a in at) { int c = Find(a, 3.5f); if (c > most) { most = c; best = a; } }
            Vector2 u = (best - Pos).sqrMagnitude > 0.1f ? (best - Pos).normalized : Face; float r = B.drone.raidR * Mathf.Max(1, Wide(me)); int n = B.drone.raidCount;
            for (int k = 0; k < n; k++) Parcels.Add(new Parcel { Pos = best + u * ((k - (n - 1) / 2f) * r * 0.9f), T = 0.5f + 0.09f * k, Dmg = dmg * B.drone.raidDmg, R = r, By = me }); Emit(Ev.Raid, best);
        }

        // ---------- skills ----------
        int Skill(string id) { for (int i = 0; i < B.skills.Length; i++) if (B.skills[i].id == id) return i; throw new Exception("balance.json has no skill " + id); }
        public float OrbitRadius(int lv) => Reach(1); public int OrbitCount => Many(1);
        void Skills(float dt)
        {
            float haste = !B.shops ? 1 + 0.3f * N("r_helpers") : Has("r_helpers") ? 1.5f : 1; dt *= haste; OrbitA += dt * 200;
            for (int s = 0; s < SkillLv.Length && s < Lamp_; s++)
            {
                skillT[s] -= dt; int lv = SkillLv[s] - 1; if (lv < 0) continue;
                var d = B.skills[s]; float dmg = Hits(s), area = Wide(First + s); int many = Many(s), me = First + s; float every = Every(s);
                if (d.id == "parcel")
                {   // a dash leaves it; who does not dash for a while still gets one when the crowd is close
                    if (B.shops || skillT[s] > -B.magic.mail || Find(Pos, 5) < 3) continue;
                    skillT[s] = every; for (int k = 0; k < many; k++) Parcels.Add(new Parcel { Pos = Pos + Dir(Rng.F() * 360) * (k * 2.2f), T = 0.55f + k * 0.12f }); Emit(Ev.ParcelDrop, Pos);
                }
                else if (d.id == "orbit")
                {
                    for (int k = 0; k < many; k++)
                    {
                        Vector2 c = Pos + Dir(OrbitA + k * 360f / many) * Reach(s); int n = Find(c, 0.65f * area);
                        for (int q = 0; q < n; q++) if (E[found[q]].OrbitT <= 0) { E[found[q]].OrbitT = every / haste; Damage(found[q], dmg, (E[found[q]].Pos - Pos).normalized * 1.6f, false, true, me); Emit(Ev.OrbitHit, c); }
                    }
                }
                else if (skillT[s] <= 0 && d.id == "drone")
                {
                    int n = Find(Pos, d.radius[B.shops ? lv : 2]); if (n == 0) { skillT[s] = 0.2f; continue; }
                    skillT[s] = every;
                    for (int k = 0; k < many; k++)
                    {
                        int best = -1; float bd = 1e9f; for (int q = 0; q < n; q++) { if (found[q] < 0) continue; float z = (E[found[q]].Pos - Pos).sqrMagnitude; if (z < bd) { bd = z; best = q; } }
                        if (best < 0) break; Vector2 from = Pos + Dir(Yaw + 130) * 0.9f, u = (E[found[best]].Pos - from).normalized; found[best] = -1;
                        if (Rockets && ++droneShot % B.drone.rocketEach == 0) { Shoot(Shot.Rocket, from, u * 17, 1.3f, 0.4f, dmg * B.drone.rocketDmg, me); Emit(Ev.RocketOut, from); }
                        else { Shoot(Shot.Bullet, from, u * 24, 0.9f, 0.3f, dmg, me); Emit(Ev.Shot, from); }
                    }
                    if (Raids && Time > raidAt) Raid(n, dmg, me);
                }
                else if (skillT[s] <= 0 && d.id == "disco")
                {
                    int n = Find(Pos, 12); if (n == 0) { skillT[s] = 0.3f; continue; }
                    skillT[s] = every; int cur = found[Rng.Int(n)]; Vector2 last = E[cur].Pos + new Vector2(0.01f, 0);
                    int guard = nextId++;
                    for (int k = 0; k < many && cur >= 0; k++)
                    {
                        E[cur].LastShot = guard; Vector2 at = E[cur].Pos; Emit(Ev.Disco, k == 0 ? Pos : last, k, 0, at); Damage(cur, dmg * Mathf.Pow(0.9f, k), default, false, true, me); last = at;
                        int m = Find(at, Reach(s)); cur = -1; float bd = 1e9f; for (int q = 0; q < m; q++) { if (E[found[q]].LastShot == guard) continue; float z = (E[found[q]].Pos - at).sqrMagnitude; if (z < bd) { bd = z; cur = found[q]; } }
                    }
                }
                else if (skillT[s] <= 0 && d.id == "scooter")
                {
                    int n = Find(Pos, 14); if (n == 0) { skillT[s] = 0.5f; continue; }
                    skillT[s] = every;
                    for (int k = 0; k < many; k++) { Vector2 u = (E[found[Rng.Int(n)]].Pos - Pos).normalized; if (u == default) u = Face; Shoot(Shot.Scooter, Pos - u * 5, u * 17, 1.7f, Reach(s), dmg, me); }
                    Emit(Ev.Scooter, Pos);
                }
                else if (skillT[s] <= 0 && d.id == "siren")
                {
                    float r = Reach(s); int n = Find(Pos, r * 0.7f); if (n < 3) { skillT[s] = 0.3f; continue; }
                    skillT[s] = every; Emit(Ev.Siren, Pos, r); n = Find(Pos, r);
                    for (int q = 0; q < n; q++) { ref Enemy e = ref E[found[q]]; Damage(found[q], dmg, (e.Pos - Pos).normalized * 11, false, true, me); if (e.Type < 4) e.Atk = 0; if (!B.shops) StunIt(found[q], B.magic.wail); }
                }
                else if (skillT[s] <= 0 && d.id == "snack")
                {
                    skillT[s] = every; for (int k = 0; k < many; k++) { Vector2 at = Pos + Dir(Rng.F() * 360) * 3; Map.Resolve(ref at, 0.4f); if (!B.shops) foreach (int q in Around(at, Reach(s))) Damage(q, dmg, (E[q].Pos - at).normalized * 5, false, true, me); Gems.Add(new Gem { Pos = at, Kind = 1 }); Emit(Ev.Snack, at, B.shops ? 0 : Reach(s)); }
                }
            }
            NewHelpers(dt / haste);
            for (int i = Parcels.Count - 1; i >= 0; i--)
            {
                var p = Parcels[i]; p.T -= dt; Parcels[i] = p; if (p.T > 0) continue; Parcels.RemoveAt(i);
                int s = Skill("parcel"); float r = p.By > 0 ? p.R : p.Dmg > 0 ? 3.4f * Broad(this[Stat.Area]) : Reach(s); Emit(Ev.Explosion, p.Pos, r); int n = Find(p.Pos, r);
                for (int q = 0; q < n; q++) Damage(found[q], p.Dmg > 0 ? p.Dmg : Hits(s), (E[found[q]].Pos - p.Pos).normalized * 7, false, true, p.By > 0 ? p.By : First + s);
            }
        }

        void MoveShots(float dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var p = Shots[i]; p.T += dt; p.Life -= dt; bool dead = p.Life <= 0;
                if (p.Kind == Shot.Ride) { if (dead) Ride(p); }
                else if (p.Kind == Shot.Spit) { if (dead) { Emit(Ev.Splash, p.To, p.Radius); if ((Pos - p.To).magnitude < p.Radius + 0.2f) Hurt(p.Damage, p.To, 5); } }
                else
                {
                    if (p.Kind == Shot.Moon)
                    {   // flies out, turns and comes back through the crowd once more
                        if (p.T > 0.65f) { if (p.T - dt <= 0.65f) for (int e = 0; e < EN; e++) E[e].HitBy &= ~(1UL << p.Slot); p.Vel = Vector2.MoveTowards(p.Vel, (Pos - p.Pos).normalized * 17, 75 * dt); if ((Pos - p.Pos).sqrMagnitude < 2) dead = true; }
                        if (Has("x2") && (p.To - p.Pos).sqrMagnitude > 3) { p.To = p.Pos; AddFire(p.Pos, 1.2f, 2.5f); }
                    }
                    if (p.Kind != Shot.Saw || !Bounce(ref p, dt)) p.Pos += p.Vel * dt;
                    if (p.Kind == Shot.Ball && (int)(p.T / 0.35f) != (int)((p.T - dt) / 0.35f)) { int c = Nearest(p.Pos, 4.5f, -1); if (c >= 0) Chain(c, 2, p.Damage, p.Pos, true); }
                    if (p.Kind == Shot.Tornado && (int)(p.T / 0.35f) != (int)((p.T - dt) / 0.35f)) for (int e = 0; e < EN; e++) E[e].HitBy &= ~(1UL << p.Slot); // cuts again
                    if (p.Kind == Shot.Ring) { if (!High && (Pos - p.Pos).magnitude < p.Radius + B.hero.radius) { Hurt(p.Damage, p.Pos, 6); dead |= SafeT <= 0; } }
                    else
                    {
                        int n = Find(p.Pos, p.Radius);
                        for (int q = 0; q < n && !dead; q++)
                        {
                            ulong bit = 1UL << p.Slot; if (p.Slot > 0) { if ((E[found[q]].HitBy & bit) != 0) continue; E[found[q]].HitBy |= bit; }
                            if (p.Kind == Shot.Tornado) { int c = found[q]; Vector2 o = p.Pos - E[c].Pos; Damage(c, p.Damage, default, false, true, p.Arm); if (Has("x6")) Ignite(c); if (E[c].Type != 4) { E[c].Push = Shove(ref E[c], (new Vector2(-o.y, o.x).normalized * 6 + o * 2.5f + p.Vel) / (E[c].Champion || E[c].Type == 2 ? 2 : 1)); StunIt(c, 0.9f); if (E[c].Stun > 0 && E[c].Type != 2 && !E[c].Champion) E[c].Lift = 0.45f; } continue; }
                            Vector2 push = p.Kind == Shot.Scooter ? ((E[found[q]].Pos - p.Pos).normalized + p.Vel.normalized) * 6 : p.Vel.normalized * 2.5f;
                            if (p.Kind == Shot.Rocket) { dead = true; float r = B.drone.rocketR * Mathf.Max(1, Wide(p.Arm)); Emit(Ev.Explosion, p.Pos, r); Splat(p.Pos, r, p.Damage, p.Arm); break; }
                            Damage(found[q], p.Damage, push, false, true, p.Arm); if (p.Kind == Shot.Bullet) { dead = true; if (!B.shops && p.Arm >= First) Splat(p.Pos, 1.5f * Mathf.Max(1, Wide(p.Arm)), p.Damage * 0.7f, p.Arm, found[q]); } else if (p.Kind == Shot.FireWave || p.Kind == Shot.Moon && Has("x2")) Ignite(found[q]);
                        }
                    }
                    if (p.Kind != Shot.Moon && p.Kind != Shot.Scooter && p.Kind != Shot.Ball && p.Kind != Shot.Tornado && p.Kind != Shot.Saw && (Map.At(p.Pos.x, p.Pos.y) & CityMap.Tall) != 0) dead = true;
                }
                if (dead) Shots.RemoveAt(i); else Shots[i] = p;
            }
        }

        void MoveGems(float dt)
        {
            float r = MagnetR;
            for (int i = Gems.Count - 1; i >= 0; i--)
            {
                var g = Gems[i]; Vector2 o = Pos - g.Pos; float d = o.magnitude;
                if (!g.Pulled && d < (g.Kind == 0 || g.Kind == 3 ? r : 1.6f)) g.Pulled = true;
                if (!g.Pulled) continue;
                g.V = Mathf.Min(g.V + 40 * dt, 26); g.Pos += o / Mathf.Max(d, 0.01f) * Mathf.Min(d, g.V * dt); Gems[i] = g;
                if (d > 0.6f) continue;
                Gems.RemoveAt(i);
                if (g.Kind == 1) { Heal(B.run.healAmount); if (nSauce > 0) sauceT = 8; Emit(Ev.Heal, Pos, B.run.healAmount); }
                else if (g.Kind == 2) { for (int k = 0; k < Gems.Count; k++) { var x = Gems[k]; if (x.Kind == 0 || x.Kind == 3) x.Pulled = true; Gems[k] = x; } Emit(Ev.Magnet, Pos); }
                else if (g.Kind == 3) { Pay(g.Xp); Emit(Ev.Coin, Pos, g.Xp); }
                else { Gain(g.Xp); Emit(Ev.Gem, Pos, g.Xp); }
            }
        }
        float xpPart;
        void Gain(int xp)
        {
            xpPart += xp * this[Stat.XpGain] * (1 + this[Stat.Curse]); int w = (int)xpPart; xpPart -= w; Xp += w;
            while (Xp >= B.XpFor(Level)) { Xp -= B.XpFor(Level); Level++; LevelPoints++; Emit(Ev.Level, Pos, 0, Level); if (!B.shops) Ring(); }
        }

        // ---------- moon altars: a reason to cross the map ----------
        void Quest(float dt)
        {
            if (Map.Places.Count < 2 || BossIndex >= 0) { QuestStage = 0; return; }
            QuestT -= dt;
            if (QuestStage == 0)
            {
                if (QuestT > 0) return;
                QuestFrom = PlaceNear(Pos, 45, 95); QuestStage = 1; QuestT = B.run.questTime; Emit(Ev.QuestStart, QuestFrom);
            }
            else if (QuestT <= 0) { QuestStage = 0; QuestT = B.run.questPause; Emit(Ev.QuestFail, Pos); }
            else if ((Pos - QuestFrom).sqrMagnitude < 9) { QuestStage = 0; QuestT = B.run.questPause; Deliveries++; ChestPoints++; Pay(B.magic.questCoins); Heal(25); Emit(Ev.QuestDone, Pos); }
        }
        Vector2 PlaceNear(Vector2 p, float min, float max)
        {
            Vector2 best = Map.Places[0]; float bs = -1e9f;
            foreach (var q in Map.Places) { float d = (q - p).magnitude, s = Rng.F() * 20 - Mathf.Max(0, min - d) * 5 - Mathf.Max(0, d - max); if (s > bs) { bs = s; best = q; } }
            return best;
        }

        // ---------- upgrades ----------
        public bool ChestOffer;
        void NextChoice()
        {
            BoxOffer = false; if (BoxPoints > 0) { BoxPoints--; BoxOffer = true; ChestOffer = false; Deal(); Phase = Phase.Cards; return; }
            if (ChestPoints > 0) { ChestPoints--; ChestOffer = true; Deal(); Phase = Phase.Cards; }
            else if (LevelPoints > 0) { LevelPoints--; ChestOffer = false; Deal(); Phase = Phase.Cards; }
        }
        void Deal()
        {
            Cards.Clear(); if (!B.shops && (ChestOffer || BoxOffer)) { DealItems(ChestOffer); if (Cards.Count > 0) return; }
            if (ChestOffer && B.shops)
            {   // rewards for a delivery come from their own pool, each once per run
                var left = new List<int>(); for (int i = 0; i < B.rewards.Length; i++) if (!Has(B.rewards[i].id) && B.rewards[i].city <= Stage) left.Add(i);
                while (Cards.Count < 3 && left.Count > 0) { int k = Rng.Int(left.Count); Cards.Add(new Card { Kind = 2, Index = left[k], Rarity = 3 }); left.RemoveAt(k); }
                if (Cards.Count > 0) return;
            }
            if (!B.shops) { DealArms(); return; }
            for (int slot = 0; slot < 3; slot++)
                for (int tries = 0; tries < 40; tries++)
                {
                    Card c;
                    if (Rng.F() < B.skillChance)
                    {
                        int s = Rng.Int(B.skills.Length); if (SkillLv[s] >= B.skills[s].damage.Length) continue; c = new Card { Kind = 1, Index = s };
                    }
                    else
                    {
                        int s = Rng.Int(B.stats.Length); if (B.stats[s].max > 0 && this[B.stats[s].S] >= B.stats[s].max) continue; int r = RollRarity(ChestOffer ? 2 : Has("r_gold") && slot < 1 ? 1 : 0); float v = B.stats[s].add * B.rarities[r].mul;
                        c = new Card { Index = s, Rarity = r, Value = v };
                    }
                    if (Cards.Exists(q => q.Kind == c.Kind && q.Index == c.Index)) continue;
                    Cards.Add(c); break;
                }
        }
        int RollRarity(int min)
        {
            float sum = 0; for (int i = min; i < B.rarities.Length; i++) sum += B.rarities[i].weight * (1 + this[Stat.Luck] * B.rarities[i].luck);
            float x = Rng.F() * sum; for (int i = min; i < B.rarities.Length; i++) { x -= B.rarities[i].weight * (1 + this[Stat.Luck] * B.rarities[i].luck); if (x <= 0) return i; }
            return min;
        }
        public bool Reroll() { if (Phase != Phase.Cards || Rerolls <= 0) return false; Rerolls--; Deal(); return true; }
        public void Pick(int i)
        {
            if (Phase != Phase.Cards || i < 0 || i >= Cards.Count) return;
            var c = Cards[i]; if (c.Kind == 1) SkillLv[c.Index]++; else if (c.Kind == 2) TakeReward(B.rewards[c.Index]); else if (c.Kind > 2) TakeArm(c); else { var d = B.stats[c.Index]; Apply(d.S, c.Value); if (d.add2 != 0) Apply(d.S2, d.add2 * B.rarities[c.Rarity].mul); }
            Phase = Phase.Running; NextChoice();
        }
        void Apply(Stat s, float v) { S[(int)s] += v; if (s == Stat.MaxHp) { S[(int)s] = Mathf.Max(20, S[(int)s]); Hp = Mathf.Clamp(Hp + v, 1, S[(int)s]); } if (s == Stat.Stamina) Stamina += v; }
        readonly Dictionary<string, int> ranks = new Dictionary<string, int> { ["core"] = 1 };
        public int Rank(string id) => ranks.TryGetValue(id, out int r) ? r : 0;
        public int MaxRank(Balance.Node n) => n.ranks > 0 ? n.ranks : int.MaxValue; // the blade itself can be sharpened for ever
        float More(string id, float step) => Mathf.Pow(1 + step, Mathf.Max(0, Rank(id) - 1)); // the ranks after the first: each one stronger by the same share, as its text says
        public bool CanTake(Balance.Node n) { if (Rank(n.id) >= MaxRank(n)) return false; foreach (var q in n.need) if (!Nodes.Contains(q)) return false; return true; }
        public List<Balance.Node> Available() { var l = new List<Balance.Node>(); foreach (var n in B.nodes) if (CanTake(n)) l.Add(n); return l; }
        public string CardText(Card c)
        {
            if (c.Kind == 1) return B.skills[c.Index].text; if (c.Kind == 2) return TextOf(B.rewards[c.Index].id, B.rewards[c.Index].text); if (c.Kind > 2) return ArmText(c);
            var s = B.stats[c.Index]; return string.Format(s.text, Number(s.S, c.Value), Number(s.S2, s.add2 * B.rarities[c.Rarity].mul));
        }
        // Points for health, regeneration, armour and stamina, percent for everything else.
        public static string Number(Stat s, float v) => s == Stat.MaxHp || s == Stat.Regen || s == Stat.Leech || s == Stat.Armor || s == Stat.Stamina || Whole(s) ? (Mathf.Round(v * 100) / 100).ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("uk-UA")) : Mathf.RoundToInt(v * 100).ToString();
    }
}

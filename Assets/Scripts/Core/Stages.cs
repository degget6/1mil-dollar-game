using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The way from city to city: a boss sleeps at the door, the hero wakes him when she likes, walks through and keeps everything she has.
    // There is no clock to survive. The longer she stays the stronger the crowd, until nobody can hold it.
    // Rewards for deliveries live here too.
    public partial class Sim
    {
        public int Stage { get; private set; } public Balance.Level Lv { get; private set; } public Balance.Enemy[] Foes { get; private set; } public Balance.Boss Chief { get; private set; }
        public float Total; public bool BossDead, DoorOpen, BossAsleep; public Vector2 DoorPos; float hordeAt, champAt, wokeAt; bool doorArmed; // DoorPos: in the last city there is no door, only the place where the boss sleeps
        public float WakeR => B.run.wakeR;
        // 0 when she comes to a city, 1 = the pressure a strong build can no longer hold, and on.
        public float Danger => Stay / Lv.rise;
        float fought; public float Stay => (Time - fought) / 60; public float Swarm => Mathf.Max(0, Stay - Lv.rise); // minutes in this city, and minutes since it was overrun; while she fights the boss the clock of the city stands still
        public int DangerStep => Mathf.Clamp((int)(Danger * 5), 0, 5);
        // How many times the crowd has doubled since the first minute, in one measure for all cities.
        public float Heat => 1.6f * Mathf.Log(Mathf.Max(1, HpMul), 2);
        public float Loot => 1 + B.run.lootDanger * Danger + B.run.lootStage * Stage; // coins and experience for one kill
        public bool LastStage => Stage >= B.levels.Length - 1;
        // The way of this night: which place waits at every stage. As long as nobody draws one it is the usual row of cities.
        public int[] Route; public int Place => Route[Stage]; public int Next => Route[Mathf.Min(Stage + 1, Route.Length - 1)];
        public static int[] Straight(Balance b) { var r = new int[b.levels.Length]; for (int i = 0; i < r.Length; i++) r[i] = i; return r; }
        public static int[] Draw(Balance b, int seed) { var r = Straight(b); var dice = new Rng(seed ^ 0x5bd1e995); for (int i = 0; i < r.Length; i++) { int n = 0; for (int k = 0; k < b.detours.Length; k++) if (b.detours[k].stage == i && dice.Int(++n + 1) == 0) r[i] = b.levels.Length + k; } return r; } // every place of a stage comes equally often
        // A sale: chests for half the price, and everyone wants one.
        public float SaleT; float saleAt; public bool Sale => SaleT > 0;
        void Sales(float dt)
        {
            if (Lv.sale <= 0) return; if (SaleT > 0) { SaleT -= dt; if (SaleT <= 0) Emit(Ev.SaleOff, Pos); return; }
            if (BossIndex < 0 && !BossDead && Due(ref saleAt, Lv.sale)) { SaleT = Lv.saleTime; chestT = 0; Emit(Ev.SaleOn, Pos); }
        }

        void Enter(CityMap m, int stage, Flow flow)
        {
            Stage = stage; Lv = B.Place(Place); fought = 0; Map = m; Flow = flow ?? new Flow(m); SaleT = 0; saleAt = Lv.sale; TramAt = -1; TramIn = Lv.tram * 0.6f; runOver.Clear(); FrostStart();
            Foes = Lv.enemies != null && Lv.enemies.Length == 5 ? Lv.enemies : B.enemies; Chief = Lv.boss != null && Lv.boss.slamRadius > 0 ? Lv.boss : B.boss; Array.Fill(rowOf, -1); if (Lv.extra != null) for (int i = 0; i < Lv.extra.Length; i++) rowOf[Lv.extra[i].role] = i;
            hw = Mathf.CeilToInt(m.W * CityMap.Cell / HC); hh = Mathf.CeilToInt(m.H * CityMap.Cell / HC); head = new int[hw * hh]; Array.Fill(head, -1);
            Time = 0; EN = 0; Shots.Clear(); Gems.Clear(); Parcels.Clear(); Warns.Clear(); Walls.Clear(); Fires.Clear(); fallen.Clear(); Lamps.Clear(); Puddles.Clear(); Moths.Clear(); Chests.Clear(); chestT = 8; raidAt = 0;
            BossIndex = -1; BossHp = 0; BossDead = DoorOpen = doorArmed = false; hordeAt = Lv.horde; champAt = Lv.champion; champN = 0; HordeT = spawnAcc = flowT = 0; flowAt = new Vector2(1e6f, 0);
            QuestStage = Happening = 0; QuestT = B.run.questFirst; ShopIndex = -1; shopArmed = true; ShadowT = -1; dimmed = false; StickT = DarkT = SlowT = EclipseOn = DashT = 0; hitT = -1; Pos = ground = m.Spawn; Vel = default; Air = AirV = LandT = jumpT = 0; hover = EyeOn = false; hurlT = -1;
            DoorPos = m.DoorPos; if (LastStage || m.Door.Pos == default) foreach (var p in m.Places) if ((p - Pos).sqrMagnitude > (DoorPos - Pos).sqrMagnitude) DoorPos = p;
            Add(4, DoorPos, false); E[0].Mode = -1; E[0].Hp = 0; BossMax = E[0].MaxHp; BossAsleep = true; // no health while he sleeps: every search and every blow passes him by
        }
        // The last city after its last boss: kills count, and the crowd grows without a limit until she falls.
        public bool Hunting => LastStage && BossDead; public float HuntT; public int HuntFrom; public int HuntKills => Hunting ? Kills - HuntFrom : 0;
        float Chase(float minutes) => Hunting ? Mathf.Pow(HuntT / 60 / minutes, B.hunt.pow) : 0; // how many times doubled
        // The end of every hunt: a wall of moon dust closes around the place of the boss. It is no blow, so nothing dodges, blocks or softens it, and once the circle is shut it only gets thicker.
        public float DustEdge => !Hunting || HuntT < B.hunt.ringFrom * 60 ? 1e9f : B.hunt.ringR * Mathf.Max(0, 1 - (HuntT / 60 - B.hunt.ringFrom) / B.hunt.ringTime);
        public bool InDust => (Pos - DoorPos).magnitude > DustEdge; float chokeT; bool stormy;
        void Choke(float dt)
        {
            if (!stormy && DustEdge < 1e8f) { stormy = true; Emit(Ev.Storm, DoorPos); }
            if ((chokeT -= dt) > 0 || !InDust) return; chokeT = 0.5f; float dmg = this[Stat.MaxHp] * B.hunt.ringDmg * 0.5f * (1 + Mathf.Max(0, HuntT / 60 - B.hunt.ringFrom - B.hunt.ringTime));
            if (!God) Hp -= dmg; HurtBy[14] += dmg; LastHurt = 14; Emit(Ev.PlayerHurt, Pos, dmg, 14, Pos);
        }
        // Only her own steps into the circle wake him, never time.
        void Wake()
        {
            if (!BossAsleep || (Pos - DoorPos).sqrMagnitude > WakeR * WakeR) return; BossAsleep = false;
            for (int i = 0; i < EN; i++) if (E[i].Type == 4 && E[i].Mode < 0)
            {
                ref Enemy e = ref E[i]; e.Mode = 0; e.ModeT = 0; e.Hp = e.MaxHp = Foes[4].hp * (Night0(B.growth.hpMin) + Lv.hp) * Lv.chief; BossIndex = i; BossHp = BossMax = e.Hp; wokeAt = Time; Emit(Ev.BossIn, e.Pos); return;
            }
        }
        // The view calls this when the next city is loaded.
        public void NextStage(CityMap m, Flow flow = null)
        {
            Enter(m, Stage + 1, flow); SafeT = 3; Hp = Mathf.Min(this[Stat.MaxHp], Hp + this[Stat.MaxHp] * 0.5f); Phase = Phase.Running;
        }
        void OpenDoor()
        {
            DoorOpen = true; doorArmed = false; // the crowd stays: she may leave now or loot on
            for (int i = 0; i < Gems.Count; i++) { var g = Gems[i]; g.Pulled = true; Gems[i] = g; }
            Emit(Ev.DoorOpen, DoorPos);
        }
        void Door()
        {
            if (!DoorOpen) return; float d = (Pos - DoorPos).sqrMagnitude; doorArmed |= d > 16; if (!doorArmed || !Grounded || d > 5) return; // nobody is thrown out where the boss fell: she has to come to the door again
            Emit(Ev.Travel, Pos); Phase = B.levels.Length > Stage + 1 ? Phase.Travel : Phase.Won;
        }

        // ---------- rewards for deliveries ----------
        public float TurboT = 8, TurboOn, ThermosT, MailT;
        void TakeReward(Balance.Reward r)
        {
            if (!B.shops) { TakeItem(Array.IndexOf(B.rewards, r)); return; }
            Nodes.Add(r.id); if (r.coins > 0) Pay(r.coins);
            if (!string.IsNullOrEmpty(r.stat)) Apply((Stat)Enum.Parse(typeof(Stat), r.stat), r.add); if (!string.IsNullOrEmpty(r.stat2)) Apply((Stat)Enum.Parse(typeof(Stat), r.stat2), r.add2);
        }
        // For tests and the balance bench.
        public void GiveReward(string id) { int i = Array.FindIndex(B.rewards, r => r.id == id); if (i >= 0) TakeReward(B.rewards[i]); }
        public void GiveCard(string id) { if (!B.shops && GiveArm(id)) return; int k = Array.FindIndex(B.skills, x => x.id == id); if (k >= 0) { SkillLv[k] = Mathf.Min(B.skills[k].damage.Length, SkillLv[k] + 1); return; } var d = Array.Find(B.stats, x => x.id == id); Apply(d.S, d.add); if (d.add2 != 0) Apply(d.S2, d.add2); }
        void Rewards(float dt)
        {
            TurboOn -= dt; ThermosT -= dt;
            if (Has("r_turbo") && (TurboT -= dt) <= 0) { if (Find(Pos, 6) == 0) TurboT = 0.3f; else { TurboT = 18; TurboOn = B.shops ? 6 : 3 + 3 * N("r_turbo"); Emit(Ev.Turbo, Pos); } }
            if (Has("r_thermos") && ThermosT <= 0 && Hp > 0 && Hp < this[Stat.MaxHp] * 0.35f) { ThermosT = B.shops ? 60 : 60f / N("r_thermos"); Heal(this[Stat.MaxHp] * 0.5f); Emit(Ev.Thermos, Pos); }
            if (Has("r_airmail") && (MailT -= dt) <= 0)
            {   // looks at a few random zombies and drops the parcel on the thickest crowd
                int best = -1, most = 0; for (int k = 0; k < 6 && EN > 0; k++) { int i = Rng.Int(EN); if ((E[i].Pos - Pos).sqrMagnitude > 170) continue; int m = Find(E[i].Pos, 3); if (m > most) { most = m; best = i; } }
                if (best < 0) MailT = 0.3f; else { MailT = B.shops ? 2.6f : 2.6f / N("r_airmail"); Parcels.Add(new Parcel { Pos = E[best].Pos, T = 0.7f, Dmg = B.sword.damage * (B.shops ? this[Stat.SwordDmg] : Level * 0.12f + 1) * this[Stat.SkillDmg] * 4 }); Emit(Ev.Airmail, E[best].Pos); }
            }
        }
    }
}

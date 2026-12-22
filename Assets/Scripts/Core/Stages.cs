using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    // The way from city to city: a boss opens a door, the hero walks through it and keeps everything she has.
    // Rewards for deliveries live here too.
    public partial class Sim
    {
        public int Stage { get; private set; } public Balance.Level Lv { get; private set; } public Balance.Enemy[] Foes { get; private set; } public Balance.Boss Chief { get; private set; }
        public float Total, StageT; public bool BossDead, DoorOpen; public Vector2 DoorPos; float endlessT, doorT;
        public float Minute => Lv.minute + Time / 60f + Lv.rush * Time * Time / 3600f; // how hard the night is by now; rush makes the endless level end
        public bool LastStage => Stage >= B.levels.Length - 1;

        void Enter(CityMap m, int stage, Flow flow)
        {
            Map = m; Flow = flow ?? new Flow(m); Stage = stage; Lv = B.levels[stage];
            Foes = Lv.enemies != null && Lv.enemies.Length == 5 ? Lv.enemies : B.enemies; Chief = Lv.boss != null && Lv.boss.slamRadius > 0 ? Lv.boss : B.boss;
            hw = Mathf.CeilToInt(m.W * CityMap.Cell / HC); hh = Mathf.CeilToInt(m.H * CityMap.Cell / HC); head = new int[hw * hh]; Array.Fill(head, -1);
            Time = 0; EN = 0; Shots.Clear(); Gems.Clear(); Parcels.Clear(); Warns.Clear(); Fires.Clear(); fallen.Clear();
            BossIndex = -1; BossCame = BossDead = DoorOpen = false; hordeN = champN = 0; HordeT = spawnAcc = flowT = endlessT = 0; flowAt = new Vector2(1e6f, 0);
            QuestStage = 0; QuestT = B.run.questFirst; ShopIndex = -1; shopArmed = true; ShadowT = -1; SlowT = EclipseOn = DashT = 0; hitT = -1; Pos = ground = m.Spawn; Vel = default; Air = AirV = LandT = jumpT = 0; hover = EyeOn = false; hurlT = -1;
        }
        // The view calls this when the next city is loaded.
        public void NextStage(CityMap m, Flow flow = null)
        {
            Enter(m, Stage + 1, flow); SafeT = 3; Hp = Mathf.Min(this[Stat.MaxHp], Hp + this[Stat.MaxHp] * 0.5f); Phase = Phase.Running;
        }
        void OpenDoor()
        {
            DoorOpen = true; DoorPos = Map.DoorPos; doorT = Time + 5; // nobody is thrown out the moment the boss falls
            QuestStage = 0; Warns.Clear(); Shots.Clear();
            for (int i = 0; i < EN; i++) E[i].Hp = 0; // the crowd falls together with its boss
            for (int i = 0; i < Gems.Count; i++) { var g = Gems[i]; g.Pulled = true; Gems[i] = g; }
            Emit(Ev.DoorOpen, DoorPos);
        }
        void Door()
        {
            if (!DoorOpen || Time < doorT || !Grounded || (Pos - DoorPos).sqrMagnitude > 5) return;
            Emit(Ev.Travel, Pos); Phase = B.levels.Length > Stage + 1 ? Phase.Travel : Phase.Won;
        }

        // ---------- rewards for deliveries ----------
        public float TurboT = 8, TurboOn, ThermosT, MailT;
        void TakeReward(Balance.Reward r)
        {
            Nodes.Add(r.id); if (r.coins > 0) Pay(r.coins);
            if (!string.IsNullOrEmpty(r.stat)) Apply((Stat)Enum.Parse(typeof(Stat), r.stat), r.add); if (!string.IsNullOrEmpty(r.stat2)) Apply((Stat)Enum.Parse(typeof(Stat), r.stat2), r.add2);
        }
        // For tests and the balance bench.
        public void GiveReward(string id) => TakeReward(Array.Find(B.rewards, r => r.id == id));
        public void GiveCard(string id) { int k = Array.FindIndex(B.skills, x => x.id == id); if (k >= 0) { SkillLv[k] = Mathf.Min(5, SkillLv[k] + 1); return; } var d = Array.Find(B.stats, x => x.id == id); Apply(d.S, d.add); if (d.add2 != 0) Apply(d.S2, d.add2); }
        void Rewards(float dt)
        {
            TurboOn -= dt; ThermosT -= dt;
            if (Has("r_turbo") && (TurboT -= dt) <= 0) { if (Find(Pos, 6) == 0) TurboT = 0.3f; else { TurboT = 18; TurboOn = 6; Emit(Ev.Turbo, Pos); } }
            if (Has("r_thermos") && ThermosT <= 0 && Hp > 0 && Hp < this[Stat.MaxHp] * 0.35f) { ThermosT = 60; Heal(this[Stat.MaxHp] * 0.5f); Emit(Ev.Thermos, Pos); }
            if (Has("r_airmail") && (MailT -= dt) <= 0)
            {   // looks at a few random zombies and drops the parcel on the thickest crowd
                int best = -1, most = 0; for (int k = 0; k < 6 && EN > 0; k++) { int i = Rng.Int(EN); if ((E[i].Pos - Pos).sqrMagnitude > 170) continue; int m = Find(E[i].Pos, 3); if (m > most) { most = m; best = i; } }
                if (best < 0) MailT = 0.3f; else { MailT = 2.6f; Parcels.Add(new Parcel { Pos = E[best].Pos, T = 0.7f, Dmg = ElementDmg * 4 }); Emit(Ev.Airmail, E[best].Pos); }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Night
{
    public struct Lamp { public Vector2 Pos; public float T, Max; }
    public struct Chest { public Vector2 Pos; public int Id; }

    // Things of the night that stack: six helpers of our own and what lies in the chests. Only with the deck, see Arms.cs.
    public partial class Sim
    {
        public readonly List<Lamp> Lamps = new List<Lamp>(); public readonly List<Fire> Puddles = new List<Fire>(); public readonly List<Chest> Chests = new List<Chest>();
        public readonly int[] Items = new int[64]; public int Opened; float puddleT, spikeT, ranFar, sauceT, calm, chestT; bool dearSaid; Vector2 wetAt; public float SauceOn => sauceT; public bool CapReady => N("r_cap") > 0 && ranFar >= 12;
        int N(string id) { for (int i = 0; i < B.rewards.Length; i++) if (B.rewards[i].id == id) return Items[i]; return 0; }
        int itemsFor = -1; int nScope, Cold, nWeight, nHello, nChip, nBattery, nWatch, nApron, nCrown, nCap, nSauce; // counted once per change: Damage asks a thousand times a tick
        void Count()
        {
            int sum = 0; foreach (int k in Items) sum += k; if (sum == itemsFor) return; itemsFor = sum;
            nScope = N("r_scope"); Cold = N("r_freeze"); nWeight = N("r_weight"); nHello = N("r_hello"); nChip = N("r_chip"); nBattery = N("r_battery"); nWatch = N("r_watch"); nApron = N("r_apron"); nCrown = N("r_crown"); nCap = N("r_cap"); nSauce = N("r_sauce");
        }
        // What the things add to one blow.
        float ItemMul(in Enemy e)
        {
            if (B.shops) return 1; float d = (e.Pos - Pos).sqrMagnitude, m = 1 + (d > 36 ? 0.25f * nScope : d < 9 ? 0.25f * nWeight : 0) + (e.Hp >= e.MaxHp ? 0.6f * nHello : 0) + (sauceT > 0 ? 0.3f * nSauce : 0);
            return m * (1 + nBattery * Mathf.Min(0.5f, Kills / 200 * 0.01f)) * (e.Type == 2 || e.Type == 4 || e.Champion ? 1 + 0.6f * nCrown : 1);
        }
        public float Zeal => B.shops ? 1 : 1 + nWatch * Mathf.Min(0.3f, calm * 0.01f); // speed of all weapons for every second without a blow
        float Softened(float dmg) { calm = 0; float part = this[Stat.MaxHp] * 0.25f; if (nApron > 0 && dmg > part) dmg = part + (dmg - part) * Mathf.Pow(0.5f, nApron); if (Arm[First + Spikes] > 0) Prick(4); return dmg; }

        // ---------- the new helpers ----------
        const int Lamp_ = 7, Pigeon = 8, Wet = 9, Spikes = 10, Saw = 11, Cat = 12; // places in Balance.skills
        public float LampR => Reach(Lamp_); public float WetR => Reach(Wet); public int SpikesLv => Arm[First + Spikes]; public float SpikesR => Reach(Spikes);
        float Long(int s) => W(First + s, WS.Time) * this[Stat.Time];
        void Prick(float mul)
        {
            float r = Reach(Spikes) * (mul > 1 ? 2.4f : 1); int me = First + Spikes; if (mul > 1) Emit(Ev.Spikes, Pos, r);
            foreach (int i in Around(Pos, r)) Damage(i, Hits(Spikes) * mul, (E[i].Pos - Pos).normalized * (mul > 1 ? 8 : 2.5f) * W(me, WS.Knock), false, true, me);
        }
        void NewHelpers(float dt)
        {
            if (B.shops) return; Count(); calm += dt; sauceT -= dt; Vector2 step = Vel * dt; if (Vel.sqrMagnitude > 9) ranFar += step.magnitude; else if (Vel.sqrMagnitude < 0.5f) ranFar = 0;
            float haste = 1 + 0.3f * N("r_helpers");
            for (int s = Lamp_; s < SkillLv.Length; s++) skillT[s] -= dt * haste;
            if (Arm[First + Lamp_] > 0 && skillT[Lamp_] <= 0)
            {   // where the crowd will be: a step ahead of her
                skillT[Lamp_] = Every(Lamp_); for (int k = 0; k < Many(Lamp_); k++) { Vector2 at = Pos + (k == 0 ? Face * 1.5f : Dir(Yaw + 360f * k / Many(Lamp_)) * Reach(Lamp_) * 1.4f); Map.Resolve(ref at, 0.4f); Lamps.Add(new Lamp { Pos = at, Max = 6 * Long(Lamp_) }); Emit(Ev.LampOn, at, Reach(Lamp_)); }
            }
            lampClock += dt; bool tick = lampClock >= 0.4f; if (tick) lampClock = 0;
            for (int i = Lamps.Count - 1; i >= 0; i--)
            {
                var l = Lamps[i]; l.T += dt; Lamps[i] = l; if (tick) foreach (int q in Around(l.Pos, Reach(Lamp_))) Damage(q, Hits(Lamp_), default, false, true, First + Lamp_); if (l.T >= l.Max) Lamps.RemoveAt(i);
            }
            if (Arm[First + Pigeon] > 0 && skillT[Pigeon] <= 0)
            {
                skillT[Pigeon] = Every(Pigeon); int n = Find(Pos, 15); if (n == 0) skillT[Pigeon] = 0.3f; var a = new int[n]; Array.Copy(found, a, n); Array.Sort(a, (x, y) => E[y].Hp.CompareTo(E[x].Hp));
                for (int k = 0; k < Many(Pigeon) && n > 0; k++) { int q = a[k % n]; Birds.Add(new Bird { Pos = Pos + Dir(Yaw + 90 + 180 * (k % 2)) * 1.5f, Id = E[q].Id, Aim = E[q].Pos }); if (k == 0) Emit(Ev.Pigeon, Pos); }
            }
            for (int i = Birds.Count - 1; i >= 0; i--)
            {
                var b = Birds[i]; b.T += dt; for (int q = 0; q < EN; q++) if (E[q].Id == b.Id) { b.Aim = E[q].Pos; break; }
                Vector2 o = b.Aim - b.Pos; float d = o.magnitude, go = (6 + b.T * 30) * dt; if (d > go && b.T < 3) { b.Pos += o / d * go; Birds[i] = b; continue; }
                Birds.RemoveAt(i); foreach (int q in Around(b.Aim, 0.9f * this[Stat.Area])) Damage(q, Hits(Pigeon), o.normalized * 3, false, true, First + Pigeon); Emit(Ev.OrbitHit, b.Aim);
            }
            if (Arm[First + Wet] > 0 && Grounded && (Pos - wetAt).sqrMagnitude > 1.7f * Reach(Wet)) { wetAt = Pos; if (Puddles.Count > 40) Puddles.RemoveAt(0); Puddles.Add(new Fire { Pos = Pos, R = Reach(Wet), Max = 3.5f * Long(Wet) }); }
            puddleT += dt; tick = puddleT >= 0.35f; if (tick) puddleT = 0; if (tick) wetNow++;
            for (int i = Puddles.Count - 1; i >= 0; i--)
            {   // a puddle never hurts the same one twice in one tick, however many of them overlap
                var f = Puddles[i]; f.T += dt; Puddles[i] = f; if (tick) { int n = Find(f.Pos, f.R); for (int q = 0; q < n; q++) { ref Enemy e = ref E[found[q]]; e.Slow = 0.6f; if (e.WetN == wetNow) continue; e.WetN = wetNow; Damage(found[q], Hits(Wet), default, false, true, First + Wet); } } if (f.T >= f.Max) Puddles.RemoveAt(i);
            }
            if (SpikesLv > 0 && (spikeT -= dt * haste) <= 0) { spikeT = Every(Spikes); if (Find(Pos, Reach(Spikes)) > 0) Prick(1); }
            if (Arm[First + Saw] > 0 && skillT[Saw] <= 0)
            {
                if (Find(Pos, 12) == 0) skillT[Saw] = 0.3f; else { skillT[Saw] = Every(Saw); int c = found[0], m = Many(Saw); Vector2 u = (E[c].Pos - Pos).normalized; for (int k = 0; k < m; k++) Shoot(Shot.Saw, Pos, Dir(YawOf(u) + (k - (m - 1) / 2f) * 24) * 11, 3 * Long(Saw), Reach(Saw), Hits(Saw), First + Saw); Emit(Ev.SawOut, Pos); }
            }
            if (Arm[First + Cat] > 0 && skillT[Cat] <= 0)
            {
                skillT[Cat] = Every(Cat); Vector2 from = Pos; int left = Many(Cat); bool any = false;
                for (int k = 0; k < 14 && left > 0; k++)
                {
                    int n = Find(from, k == 0 ? 9 : 5.5f), best = -1; float low = 1e30f; for (int q = 0; q < n; q++) if (E[found[q]].Hp < low) { low = E[found[q]].Hp; best = found[q]; } if (best < 0) break;
                    any = true; Vector2 at = E[best].Pos; Emit(Ev.Cat, from, 0, k, at); Damage(best, Hits(Cat), (at - from).normalized * 3, false, true, First + Cat); if (E[best].Hp > 0) left--; from = at; // a kill gives one more leap at once
                }
                if (!any) skillT[Cat] = 0.3f;
            }
        }
        public struct Bird { public Vector2 Pos, Aim; public int Id; public float T; } public readonly List<Bird> Birds = new List<Bird>(); float lampClock; int wetNow;
        // The wheel turns back from a wall and may cut everyone once more.
        bool Bounce(ref Projectile p, float dt)
        {
            Vector2 n = p.Pos + p.Vel * dt; if ((Map.At(n.x, n.y) & CityMap.Tall) == 0) return false; bool x = (Map.At(n.x, p.Pos.y) & CityMap.Tall) != 0, y = (Map.At(p.Pos.x, n.y) & CityMap.Tall) != 0;
            if (x || !y) p.Vel.x = -p.Vel.x; if (y || !x) p.Vel.y = -p.Vel.y; for (int e = 0; e < EN; e++) E[e].HitBy &= ~(1UL << p.Slot); return true;
        }

        // ---------- chests ----------
        public int ChestPrice => Mathf.RoundToInt(B.deck.chest * Mathf.Pow(B.deck.chestStep, Opened));
        void Boxes(float dt)
        {
            if (B.shops || Map.Places.Count < 8) return; chestT -= dt;
            if (Chests.Count < B.deck.chests && chestT <= 0) { chestT = Chests.Count == 0 ? 0 : 6; Vector2 p = PlaceNear(Pos, 25, 90); if (!Chests.Exists(c => (c.Pos - p).sqrMagnitude < 400) && (p - DoorPos).sqrMagnitude > 200) Chests.Add(new Chest { Pos = p, Id = nextId++ }); }
            for (int i = 0; i < Chests.Count; i++) if ((Chests[i].Pos - Pos).sqrMagnitude < 3.2f)
            {
                if (Coins < ChestPrice) { if (!dearSaid) { dearSaid = true; Emit(Ev.ChestDear, Chests[i].Pos, ChestPrice - Coins); } return; }
                Coins -= ChestPrice; Opened++; BoxPoints++; Emit(Ev.ChestOpen, Chests[i].Pos); Chests.RemoveAt(i); return;
            }
            dearSaid = false;
        }
        public int BoxPoints; public bool BoxOffer;
        // many: she chooses one of three good ones, a delivery or a boss; else one thing by luck
        void DealItems(bool many)
        {
            for (int tries = 0; tries < 200 && Cards.Count < (many ? 3 : 1); tries++)
            {
                int r = RollRarity(many ? 1 : 0), n = 0, pick = -1; for (int i = 0; i < B.rewards.Length; i++) if (B.rewards[i].rarity == r && (B.rewards[i].max == 0 || Items[i] < B.rewards[i].max) && !Cards.Exists(c => c.Index == i) && Rng.Int(++n) == 0) pick = i;
                if (pick >= 0) Cards.Add(new Card { Kind = 2, Index = pick, Rarity = r });
            }
        }
        void TakeItem(int i)
        {
            var r = B.rewards[i]; Items[i]++; itemsFor = -1; Count(); if (r.id == "r_pocket") WeaponSlots++; Nodes.Add(r.id);
            if (!string.IsNullOrEmpty(r.stat)) Apply((Stat)Enum.Parse(typeof(Stat), r.stat), r.add); if (!string.IsNullOrEmpty(r.stat2)) Apply((Stat)Enum.Parse(typeof(Stat), r.stat2), r.add2);
        }
        void Ring() { int n = N("r_bell"); if (n == 0) return; float r = 6 * this[Stat.Area]; Emit(Ev.Bell, Pos, r); foreach (int i in Around(Pos, r)) Damage(i, (20 + 6 * Level) * n, (E[i].Pos - Pos).normalized * 10, false); }
    }
}

using System;
using UnityEngine;

namespace Night
{
    public enum Stat { MaxHp, Regen, Armor, Damage, AtkSpeed, Crit, CritDmg, Speed, Magnet, Stamina, StaminaRegen, Area, XpGain, Luck, SwordDmg, Knock, BigDmg, Range, Arc, DashCost, SkillDmg, Count }

    // All numbers live in Resources/balance.json. The game and the balance simulation read the same file.
    [Serializable] public class Balance
    {
        [Serializable] public class Hero { public float hp, regen, armor, speed, crit, critDmg, magnet, radius, hurtPause, stamina, staminaRegen, staminaDelay, dashCost, dashSpeed, dashTime, dashSafe, sprintMul, sprintCost; public int rerolls; }
        [Serializable] public class Sword { public float damage, cooldown, range, arc, knock, thirdMul, hitDelay; }
        [Serializable] public class Run
        {
            public float length, xpBase, xpPow, xpMul, hpPow, championDmg, hpPerMin, dmgPerMin, dmgPow, speedPerMin, dmgPerLevel, hordeTime, championHp, championSpeed, questFirst, questPause, questTime, healChance, healLuck, healEarly, healAmount, magnetChance;
            public int forgeEvery, maxAlive, championXp; public float[] hordes, champions;
        }
        [Serializable] public class Wave { public float t, alive, rate; public float[] mix; }
        [Serializable] public class Enemy { public string id, name; public float hp, dmg, speed, radius, reach, attack, heavy; public int xp; }
        [Serializable] public class Boss { public float slamRadius, chargeSpeed, chargeTime, chargeWarn, ringSpeed, pause, ragePerMin, crowd; public int summon, ringCount; }
        [Serializable] public class Rarity { public string name; public float weight, luck, mul; }
        [Serializable] public class StatCard { public string id, stat, stat2, name, text, icon; public float add, add2; [NonSerialized] public Stat S, S2; }
        [Serializable] public class Skill { public string id, name, icon, text; public float[] damage, radius, cooldown; public int[] count; }
        [Serializable] public class Node { public string id, name, text, stat, stat2, special; public string[] need; public int x, y, branch; public float add, add2; public bool big; }

        public Hero hero; public Sword sword; public Run run; public Wave[] waves; public Enemy[] enemies; public Boss boss;
        public Rarity[] rarities; public float skillChance; public StatCard[] stats; public Skill[] skills; public Node[] nodes;

        public static Balance Parse(string json)
        {
            var b = JsonUtility.FromJson<Balance>(json);
            foreach (var s in b.stats) { s.S = (Stat)Enum.Parse(typeof(Stat), s.stat); if (!string.IsNullOrEmpty(s.stat2)) s.S2 = (Stat)Enum.Parse(typeof(Stat), s.stat2); }
            foreach (var n in b.nodes)
            {   // a typo in the data must fail at load, not in the middle of a run
                if (!string.IsNullOrEmpty(n.stat)) Enum.Parse(typeof(Stat), n.stat);
                if (!string.IsNullOrEmpty(n.stat2)) Enum.Parse(typeof(Stat), n.stat2);
                foreach (var q in n.need) if (Array.FindIndex(b.nodes, m => m.id == q) < 0) throw new Exception("balance.json: node " + n.id + " needs unknown " + q);
            }
            return b;
        }
        public static Balance Load() => Parse(Resources.Load<TextAsset>("balance").text);

        // XP for the next level. Shape (level + 3)^2 as in Brotato (see Reference/research.md).
        public int XpFor(int level) => Mathf.RoundToInt(run.xpMul * Mathf.Pow(level + run.xpBase, run.xpPow));
        // Damage taken multiplier, 1 / (1 + armor / 15) as in Brotato.
        public static float ArmorMul(float armor) => 1f / (1f + Mathf.Max(0, armor) / 15f);
    }

    public struct Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u + 1013904223u; if (s == 0) s = 1; }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float F() => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * F();
        public int Int(int n) => (int)(F() * n);
    }
}

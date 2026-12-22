using System;
using UnityEngine;

namespace Night
{
    public enum Stat { MaxHp, Regen, Armor, Damage, AtkSpeed, Crit, CritDmg, Speed, Magnet, Stamina, StaminaRegen, Area, XpGain, CoinGain, Leech, Luck, SwordDmg, Knock, BigDmg, Range, Arc, DashCost, SkillDmg, Count }

    // All numbers live in Resources/balance.json. The game and the balance simulation read the same file.
    [Serializable] public class Balance
    {
        [Serializable] public class Hero { public float hp, regen, armor, speed, crit, critDmg, magnet, radius, hurtPause, stamina, staminaRegen, staminaDelay, dashCost, dashSpeed, dashTime, dashSafe, sprintMul, sprintCost, jumpHeight, jumpTime, jumpCost, jumpBuffer, jumpClear, chargeClear, landPause, airTurn; public int rerolls; }
        [Serializable] public class Sword { public float damage, cooldown, range, arc, knock, thirdMul, hitDelay; }
        [Serializable] public class Run
        {
            public float xpBase, xpPow, xpMul, hpPow, championDmg, hpPerMin, dmgPerMin, dmgPow, speedPerMin, dmgPerLevel, hordeTime, hordeCrowd, championHp, championSpeed, questFirst, questPause, questTime, healChance, healLuck, healEarly, healAmount, foodPerMin, leechMax, magnetChance, carryCrowd, carryRate;
            public float wakeR, lootDanger, lootStage, hordeEvery, championEvery, bossHpPow, hpDouble, dmgDouble, speedLate; public int maxAlive, hordeMax, championXp;
        }
        [Serializable] public class Wave { public float at, alive, rate; public float[] mix, roles; }
        [Serializable] public class Roles { public float chargerHp, bearerHp, guard, rushWarn, rushSpeed, rushLength, rushDmg, rushTired, ambush, lunge; }
        [Serializable] public class Enemy { public string id, name; public float hp, dmg, speed, radius, reach, attack, heavy, coins, area, share, from; public int xp; } // area: radius of its marked blow, 0 = by size; share of the crowd and the danger it comes at: only for Level.extra
        [Serializable] public class Boss { public float slamRadius, chargeSpeed, chargeTime, chargeWarn, ringSpeed, pause, ragePerMin, crowd, whip, rideWarn, rideR, rideDmg, dark; public int summon, ringCount, rides; } // rides > 0: the Director, whip = its length, dark = seconds without light
        [Serializable] public class Rarity { public string name; public float weight, luck, mul; }
        [Serializable] public class StatCard { public string id, stat, stat2, name, text, icon; public float add, add2, max; [NonSerialized] public Stat S, S2; }
        [Serializable] public class Skill { public string id, name, icon, text; public float[] damage, radius, cooldown; public int[] count; }
        [Serializable] public class Node { public string id, name, text, up, stat, stat2, special; public string[] need; public int branch, price, ranks; public float x, y, add, add2; public bool big; }

        [Serializable] public class Magic { public float burnTime, burn, stun, firm, chain, clash, gust, crash, coinChance, coinsPerMin, priceStep, rankStep, swordStep, coreStep; public int forks, championCoins, questCoins, bossCoins; }
        [Serializable] public class Reward { public string id, name, text, icon, stat, stat2; public float add, add2; public int coins, city; } // city: offered from this city on; icon: a sprite in UI/, empty = reward_<id>
        [Serializable] public class Level { public string id, name, goal; public float relief, rise, climb, steep, waveFrom, waveTo, horde, champion; public bool endless; public Enemy[] enemies, extra; public Boss boss; public float sticky; } // extra: stilts, mime, doll, balloon (Sim.Stilt and on); sticky: seconds in the candy
        // mode 0: three cities as before. 1: the park is the last, endless place. 2: the park has a door too (for a place after it). cities: other numbers of the first cities when the park is on, a shorter stay in each.
        [Serializable] public class Park { public int mode, walls; public float wallWarn, wallTime, wallPause, wallHalf, stickSlow; public Level[] cities; public Level level; }

        public Magic magic; public Reward[] rewards; public Level[] levels; public Park park = new Park();
        public Hero hero; public Sword sword; public Run run; public Wave[] waves; public Roles roles; public Enemy[] enemies; public Boss boss;
        public Rarity[] rarities; public float skillChance; public StatCard[] stats; public Skill[] skills; public Node[] nodes;

        public static Balance Parse(string json)
        {
            var b = JsonUtility.FromJson<Balance>(json);
            foreach (var s in b.stats) { s.S = (Stat)Enum.Parse(typeof(Stat), s.stat); if (!string.IsNullOrEmpty(s.stat2)) s.S2 = (Stat)Enum.Parse(typeof(Stat), s.stat2); }
            if (b.park.mode > 0)
            {
                for (int i = 0; i < b.park.cities.Length; i++) { var c = b.park.cities[i]; var l = b.levels[i]; l.goal = c.goal; l.relief = c.relief; l.rise = c.rise; l.climb = c.climb; l.steep = c.steep; l.waveFrom = c.waveFrom; l.waveTo = c.waveTo; l.horde = c.horde; l.champion = c.champion; l.endless = false; }
                Array.Resize(ref b.levels, b.levels.Length + 1); b.levels[b.levels.Length - 1] = b.park.level;
            }
            foreach (var r in b.rewards) { if (!string.IsNullOrEmpty(r.stat)) Enum.Parse(typeof(Stat), r.stat); if (!string.IsNullOrEmpty(r.stat2)) Enum.Parse(typeof(Stat), r.stat2); }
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
        public uint s; // open for the saved run
        public Rng(int seed) { s = (uint)seed * 2654435761u + 1013904223u; if (s == 0) s = 1; }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float F() => (Next() & 0xFFFFFF) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * F();
        public int Int(int n) => (int)(F() * n);
    }
}

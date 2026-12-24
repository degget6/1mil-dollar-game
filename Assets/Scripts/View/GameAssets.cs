using System;
using TMPro;
using UnityEngine;

namespace Night
{
    [Serializable] public class CrowdClip { public string name; public int start, frames; public float length; public bool loop; public float pace; public Vector3[] hand; } // pace: metres a second at which the feet do not slide; hand: where the thing he throws lies, for every baked row

    // Everything the running game needs, wired by the editor builder (Night > Build everything).
    public class GameAssets : ScriptableObject
    {
        [Serializable] public class Crowd { public string id; public Mesh mesh; public Material mat; public CrowdClip[] clips; public float height; }
        [Serializable] public class Set { public Crowd[] kinds; public Twin[] twins; }
        // A second body for the same work: share of those who get it, or only the champions (and elites).
        [Serializable] public class Twin { public int of; public float share; public bool champ; public Crowd body; }
        public GameObject[] heroes; public GameObject menuHero; /* heroes: in the order of balance.json */ public GameObject[] keepers; public Set[] crowds; public Mesh[] hurled; /* what the boss of each city throws */ public Material toon, toonBold, toonGlow, fontPlain, seeThrough, partAdd, partSolid; public Material[] fx; public TMP_FontAsset font;
        static GameAssets it; public static GameAssets I => it ? it : it = Resources.Load<GameAssets>("GameAssets");
    }

    public static class Pal
    {
        public static Color Hex(string h, float a = 1) { ColorUtility.TryParseHtmlString(h, out var c); c.a = a; return c; }
        public static readonly Color Moon = Hex("#ffe9b8"), Blue = Hex("#9db4ff"), Warm = Hex("#ffc65a"), Yellow = Hex("#f0b01e"), Wine = Hex("#8c2338"), Ink = Hex("#14121f"), Night = Hex("#1a1838"), Violet = Hex("#4a2c5e"),
            Xp = Hex("#5ad8ff"), Danger = Hex("#e2452b"), Glow = Hex("#c6ff5a"), Cream = Hex("#ffefd2"), Good = Hex("#8fe06a"), Dim = Hex("#b9add0"), Bolt = Hex("#7fd8ff"), Fire = Hex("#ff7a2a"), Lunar = Hex("#a98bff"), Gale = Hex("#6ff0b8"), Pink = Hex("#ff7ad0");
        public static readonly Color[] Element = { Moon, Bolt, Fire, Lunar, Gale, Yellow }; // plain steel, lightning, fire, moon, wind, mix
        public static readonly Color[] Rarity = { Hex("#9fb4d8"), Hex("#5ad8ff"), Hex("#d47cff"), Hex("#ffc23a") };
    }
}

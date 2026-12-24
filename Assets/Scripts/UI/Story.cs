using System;
using UnityEngine;

namespace Night
{
    // The story of the night, words only: Resources/story.json holds the lines and night.meta remembers how many of them were heard, so every night tells the next piece.
    // "|" parts lines that follow each other on the banner, " // " parts what everybody hears from what Vesper hears.
    [Serializable] public class Story
    {
        [Serializable] public class Line { public int altars, dawns; public string text; }
        [Serializable] public class City { public string[] arrive, wake, fall, end, lost; } // end: her boss beat her, lost: the crowd did
        public Line[] menu; public City[] cities; public string[] altars, whispers, nights, dawns;

        static Story it; public static Story I => it ??= JsonUtility.FromJson<Story>(Resources.Load<TextAsset>("story").text);
        public static string For(string line, bool vesper) { int i = line.IndexOf(" // ", StringComparison.Ordinal); return i < 0 ? line : vesper ? line.Substring(i + 4) : line.Substring(0, i); }

        // The next line of a row nobody has heard yet; when all are heard, one of the later ones again.
        static string Next(string[] row, string key, Meta m) { int n = m.Hear(key); return n < row.Length ? row[n] : row[row.Length == 1 ? 0 : 1 + (n * 7 + m.Runs) % (row.Length - 1)]; }
        City Of(int stage) => cities[Mathf.Clamp(stage, 0, cities.Length - 1)];
        public string Menu(Meta m) { string t = menu[0].text; foreach (var l in menu) if (m.Heard("altar") >= l.altars && m.Heard("fall4") >= l.dawns) t = l.text; return t; }
        public string Arrive(int stage, Meta m) => Next(Of(stage).arrive, "arrive" + stage, m);
        public string Wake(int stage, Meta m) => Next(Of(stage).wake, "wake" + stage, m);
        public string Fall(int stage, Meta m) { var row = Of(stage).fall; int n = m.Hear("fall" + stage); return row[Mathf.Min(n, row.Length - 1)]; }
        public string Altar(Meta m) { int n = m.Hear("altar"); return n < altars.Length ? altars[n] : whispers[(n - altars.Length) % whispers.Length]; }
        // What stands under the title of the end: a won night, the boss who stopped her, and otherwise the nights and the city by turns.
        public string End(Sim s, Meta m)
        {
            if (s.LastStage && s.BossDead) return dawns[Mathf.Clamp(m.Heard("fall4") - 1, 0, dawns.Length - 1)]; if (s.BossIndex >= 0) return Next(Of(s.Stage).end, "end" + s.Stage, m);
            int n = m.Heard("night"); if (n < nights.Length && (n < 2 || m.Runs % 3 != 0)) return Next(nights, "night", m); return Next(Of(s.Stage).lost, "lost" + s.Stage, m);
        }
    }
}

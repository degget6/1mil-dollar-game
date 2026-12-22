using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Unity.Profiling;
using UnityEngine;

namespace Night
{
    // Where memory goes: add -mem [seconds between samples, 20] to a -probe run. Writes mem.txt: totals, how many objects of each kind live, and which names have multiplied since the first sample.
    // It survives restarts, so runs and cities can be compared. Never made in a normal launch.
    public class MemProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { var a = Environment.GetCommandLineArgs(); if (Array.IndexOf(a, "-probe") >= 0 && Array.IndexOf(a, "-mem") >= 0) DontDestroyOnLoad(new GameObject("MemProbe").AddComponent<MemProbe>().gameObject); }
        // What macOS itself counts for this process, the number of the activity monitor.
        [DllImport("libproc")] static extern int proc_pid_rusage(int pid, int flavor, ulong[] info); [DllImport("libc")] static extern int getpid();
        static ulong Footprint() { var r = new ulong[64]; return proc_pid_rusage(getpid(), 0, r) == 0 ? r[9] : 0; } // rusage_info_v0: 16 bytes of uuid, then ri_phys_footprint is the eighth number
        static readonly string[] Names = { "System Used Memory", "Total Used Memory", "Total Reserved Memory", "GC Used Memory", "GC Reserved Memory", "Gfx Used Memory" };
        static readonly Type[] Kinds = { typeof(Mesh), typeof(Material), typeof(Texture2D), typeof(RenderTexture), typeof(AudioClip), typeof(Sprite), typeof(GameObject), typeof(Component), typeof(ScriptableObject) };
        ProfilerRecorder[] rec; Game g; float next = 6; string path; Dictionary<string, int> first; int lap;
        void Start()
        {
            var a = Environment.GetCommandLineArgs(); path = Path.Combine(a[Array.IndexOf(a, "-probe") + 1], "mem.txt"); rec = Array.ConvertAll(Names, n => ProfilerRecorder.StartNew(ProfilerCategory.Memory, n));
            File.WriteAllText(path, "real\tlap\tcity\tnight_s\talive\tgems\tfootprint\t" + string.Join("\t", Names).Replace(" Memory", "") + "\t" + string.Join("\t", Array.ConvertAll(Kinds, k => k.Name)) + "\n");
        }
        void Update()
        {
            if (!g) { g = FindFirstObjectByType<Game>(); lap++; if (lap > 1) next = Mathf.Min(next, Time.unscaledTime + 6); } if (!g || Time.unscaledTime < next || g.Traveling) return;
            var arg = Environment.GetCommandLineArgs(); int i = Array.IndexOf(arg, "-mem"); next = Time.unscaledTime + (i + 1 < arg.Length && float.TryParse(arg[i + 1], out float every) ? every : 20);
            var by = new Dictionary<string, int>(); var line = $"{Time.unscaledTime:0}\t{lap}\t{g.Sim.Stage + 1}\t{g.Sim.Total:0}\t{g.Sim.EN}\t{g.Sim.Gems.Count}\t{Footprint() / 1048576f:0}\t" + string.Join("\t", Array.ConvertAll(rec, r => (r.LastValue / 1048576f).ToString("0.0")));
            foreach (var k in Kinds) { var all = Resources.FindObjectsOfTypeAll(k); line += "\t" + all.Length; foreach (var o in all) { string n = (k == typeof(Component) ? o.GetType().Name : k.Name + " " + o.name); by[n] = by.TryGetValue(n, out int c) ? c + 1 : 1; } }
            first ??= by; var more = new List<(int d, string n)>(); foreach (var p in by) { int d = p.Value - (first.TryGetValue(p.Key, out int c) ? c : 0); if (d > 0) more.Add((d, p.Key)); } more.Sort((x, y) => y.d - x.d);
            line += "\n    more: "; for (int k = 0; k < more.Count && k < 24; k++) line += $"+{more[k].d} {more[k].n}; "; File.AppendAllText(path, line + "\n");
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Night
{
    // Plays "hit" by picking one of hit_1, hit_2... Limits repeats so that a big crowd does not turn into noise.
    public class AudioHub : MonoBehaviour
    {
        static AudioHub it; readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly Dictionary<string, float> last = new Dictionary<string, float>();
        AudioSource[] pool; int cur = Kept; AudioSource a, b, amb, heart; string music; public static float Music, Sfx; public static int Played;
        public static void Boot()
        {
            var ear = FindFirstObjectByType<AudioListener>(); if (ear && !ear.GetComponent<SoftTop>()) ear.gameObject.AddComponent<SoftTop>(); // the camera is new in every run
            if (it) return; Music = PlayerPrefs.GetFloat("music", .7f); Sfx = PlayerPrefs.GetFloat("sfx", .9f);
            var g = new GameObject("Audio"); DontDestroyOnLoad(g); it = g.AddComponent<AudioHub>(); it.Init();
        }
        void Init()
        {
            foreach (var g in Resources.LoadAll<AudioClip>("Audio").GroupBy(c => { int u = c.name.LastIndexOf('_'); return u > 0 && int.TryParse(c.name.Substring(u + 1), out _) ? c.name.Substring(0, u) : c.name; })) clips[g.Key] = g.ToArray();
            AudioSource New(bool loop) { var x = gameObject.AddComponent<AudioSource>(); x.playOnAwake = false; x.loop = loop; return x; }
            pool = Enumerable.Range(0, 28).Select(_ => New(false)).ToArray(); a = New(true); b = New(true); amb = New(true); heart = New(true); a.volume = b.volume = 0;
            if (clips.TryGetValue("low_hp", out var n)) { heart.clip = n[0]; heart.volume = 0; heart.Play(); }
        }
        // Sounds that repeat for ten minutes: shortest gap in seconds, how many may ring at once, how much the pitch wanders.
        static readonly Dictionary<string, (float gap, int max, float vary)> Often = new Dictionary<string, (float, int, float)> { ["swing"] = (.12f, 2, .1f), ["hit"] = (.07f, 3, .1f), ["shot"] = (.045f, 5, .05f), ["crit"] = (.09f, 2, .07f), ["orbit_hit"] = (.12f, 2, .07f), ["zap"] = (.1f, 2, .08f), ["xp"] = (.05f, 3, .01f), ["zombie_groan"] = (.9f, 2, .12f), ["zombie_death"] = (.15f, 3, .07f), ["explosion"] = (.12f, 2, .07f), ["lightning"] = (.1f, 2, .07f), ["spit"] = (.12f, 2, .07f), ["step"] = (.1f, 2, .12f), ["moonstep"] = (.1f, 2, .12f), ["clown_laugh"] = (1.6f, 2, .1f), ["radio"] = (2, 1, .05f), ["coin"] = (.05f, 3, .03f), ["fire"] = (.14f, 2, .1f), ["fire_burst"] = (.13f, 2, .08f), ["disco"] = (.15f, 2, .1f), ["shadow"] = (.12f, 2, .1f), ["robot_talk"] = (.9f, 2, .12f), ["robot_death"] = (.15f, 3, .08f), ["airmail"] = (.2f, 2, .08f), ["gust"] = (.3f, 2, .08f), ["tornado"] = (.8f, 2, .08f), ["guard_hit"] = (.1f, 3, .09f), ["guard_break"] = (.15f, 2, .06f), ["charge_warn"] = (.5f, 2, .08f), ["land_heavy"] = (.3f, 2, .05f) };
        const int Kept = 6; int curKept; readonly Dictionary<string, int> lastClip = new Dictionary<string, int>(); // the first six sources belong to rare sounds, a crowd cannot cut them off
        public static void Play(string name, float vol = 1, float pitch = 1, float vary = .07f, float gap = .03f)
        {
            if (!it || !it.clips.TryGetValue(name, out var c)) return; bool often = Often.TryGetValue(name, out var o); if (often) { gap = Mathf.Max(gap, o.gap); vary = o.vary; } float now = Time.unscaledTime; if (it.last.TryGetValue(name, out float t) && now - t < gap) return; it.last[name] = now;
            if (often) { int ring = 0; foreach (var x in it.pool) if (x.isPlaying && System.Array.IndexOf(c, x.clip) >= 0) ring++; if (ring >= o.max) return; it.cur = Kept + Mathf.Max(0, it.cur - Kept + 1) % (it.pool.Length - Kept); } else { it.curKept = (it.curKept + 1) % Kept; if (it.pool[it.curKept].isPlaying) for (int i = 0; i < Kept; i++) if (!it.pool[i].isPlaying) it.curKept = i; it.cur = it.curKept; }
            int pick = Random.Range(0, c.Length); if (c.Length > 1 && it.lastClip.TryGetValue(name, out int was) && was == pick) pick = (pick + 1) % c.Length; it.lastClip[name] = pick;
            var s = it.pool[it.cur]; s.clip = c[pick]; s.pitch = pitch * Random.Range(1 - vary, 1 + vary); s.volume = vol * Sfx; s.panStereo = 0; s.Play(); Played++;
        }
        // Positional sounds: louder near the hero, panned by the camera.
        public static void At(string name, Vector2 p, Sim s, Camera cam, float vol = 1, float pitch = 1, float vary = .07f, float gap = .05f)
        {
            Vector2 d = p - s.Pos; float m = d.magnitude; if (m > 34) return; int n = Played; Play(name, vol / (1 + m * m * .012f), pitch, vary, gap); if (Played == n) return; var r = cam.transform.right; it.pool[it.cur].panStereo = m < .5f ? 0 : Mathf.Clamp((d.x * r.x + d.y * r.z) / 14, -.8f, .8f);
        }
        public static void Song(string name) { if (!it || it.music == name || !it.clips.TryGetValue(name, out var c)) return; it.music = name; (it.a, it.b) = (it.b, it.a); it.a.clip = c[0]; it.a.Play(); }
        // The sound of the place itself, swells up after a change.
        float air; public static void Air(string name) { if (!it || !it.clips.TryGetValue(name, out var c) || it.amb.clip == c[0]) return; it.air = 0; it.amb.volume = 0; it.amb.clip = c[0]; it.amb.Play(); }
        public static float Danger, Duck = 1;
        void Update()
        {
            float d = Time.unscaledDeltaTime; a.volume = Mathf.MoveTowards(a.volume, .55f * Music * Duck, d * .6f); b.volume = Mathf.MoveTowards(b.volume, 0, d * .5f); if (b.volume <= 0 && b.isPlaying) b.Stop();
            air = Mathf.MoveTowards(air, 1, d * .7f); amb.volume = .8f * Sfx * air; heart.volume = Mathf.MoveTowards(heart.volume, Danger * .8f * Sfx, d * 2);
        }
    }
    // The last thing before the speakers. A big fight adds up to twice what they can take: the tops are rounded instead of cut, so it never crackles.
    public class SoftTop : MonoBehaviour
    {
        public static float Round(float x) { float m = Mathf.Abs(x); return m < .75f ? x : Mathf.Sign(x) * (.75f + .24f * (float)System.Math.Tanh((m - .75f) / .24f)); }
        void OnAudioFilterRead(float[] d, int channels) { for (int i = 0; i < d.Length; i++) d[i] = Round(d[i]); }
    }
}

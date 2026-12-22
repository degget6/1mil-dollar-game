using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Night
{
    // Plays "hit" by picking one of hit_1, hit_2... Limits repeats so that a big crowd does not turn into noise.
    public class AudioHub : MonoBehaviour
    {
        static AudioHub it; readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly Dictionary<string, float> last = new Dictionary<string, float>();
        AudioSource[] pool; int cur; AudioSource a, b, amb, heart; string music; public static float Music, Sfx; public static int Played;
        public static void Boot()
        {
            if (it) return; Music = PlayerPrefs.GetFloat("music", .7f); Sfx = PlayerPrefs.GetFloat("sfx", .9f);
            var g = new GameObject("Audio"); DontDestroyOnLoad(g); it = g.AddComponent<AudioHub>(); it.Init();
        }
        void Init()
        {
            foreach (var g in Resources.LoadAll<AudioClip>("Audio").GroupBy(c => { int u = c.name.LastIndexOf('_'); return u > 0 && int.TryParse(c.name.Substring(u + 1), out _) ? c.name.Substring(0, u) : c.name; })) clips[g.Key] = g.ToArray();
            AudioSource New(bool loop) { var x = gameObject.AddComponent<AudioSource>(); x.playOnAwake = false; x.loop = loop; return x; }
            pool = Enumerable.Range(0, 28).Select(_ => New(false)).ToArray(); a = New(true); b = New(true); amb = New(true); heart = New(true); a.volume = b.volume = 0;
            if (clips.TryGetValue("ambience_night", out var n)) { amb.clip = n[0]; amb.Play(); } if (clips.TryGetValue("low_hp", out n)) { heart.clip = n[0]; heart.volume = 0; heart.Play(); }
        }
        public static void Play(string name, float vol = 1, float pitch = 1, float vary = .07f, float gap = .03f)
        {
            if (!it || !it.clips.TryGetValue(name, out var c)) return; float now = Time.unscaledTime; if (it.last.TryGetValue(name, out float t) && now - t < gap) return; it.last[name] = now;
            var s = it.pool[it.cur = (it.cur + 1) % it.pool.Length]; s.clip = c[Random.Range(0, c.Length)]; s.pitch = pitch * Random.Range(1 - vary, 1 + vary); s.volume = vol * Sfx; s.panStereo = 0; s.Play(); Played++;
        }
        // Positional sounds: louder near the hero, panned by the camera.
        public static void At(string name, Vector2 p, Sim s, Camera cam, float vol = 1, float pitch = 1, float vary = .07f, float gap = .05f)
        {
            Vector2 d = p - s.Pos; float m = d.magnitude; if (m > 34) return; Play(name, vol / (1 + m * m * .012f), pitch, vary, gap); var r = cam.transform.right; it.pool[it.cur].panStereo = m < .5f ? 0 : Mathf.Clamp((d.x * r.x + d.y * r.z) / 14, -.8f, .8f);
        }
        public static void Song(string name) { if (!it || it.music == name || !it.clips.TryGetValue(name, out var c)) return; it.music = name; (it.a, it.b) = (it.b, it.a); it.a.clip = c[0]; it.a.Play(); }
        public static float Danger, Duck = 1;
        void Update()
        {
            float d = Time.unscaledDeltaTime; a.volume = Mathf.MoveTowards(a.volume, .55f * Music * Duck, d * .6f); b.volume = Mathf.MoveTowards(b.volume, 0, d * .5f); if (b.volume <= 0 && b.isPlaying) b.Stop();
            amb.volume = .8f * Sfx; heart.volume = Mathf.MoveTowards(heart.volume, Danger * .8f * Sfx, d * 2);
        }
    }
}

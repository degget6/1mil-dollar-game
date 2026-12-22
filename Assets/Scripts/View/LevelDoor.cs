using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Night
{
    // The big door to the next level. Set Opened; the lock falls, the leaves swing by themselves and the light behind them comes on.
    public class LevelDoor : MonoBehaviour
    {
        public Transform left, right, glow, beam; public Light lamp;
        public bool Opened; [Range(0, 1)] public float Open; // 0 closed .. 1 open
        const float Seconds = 3.5f, Angle = 105, Bright = 6, LockY = 2.3f; Transform padlock, chains;
        void Awake()
        {
            Transform Part(string n, Mesh m) { var o = new GameObject(n); o.transform.SetParent(transform, false); o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = GameAssets.I.toon; return o.transform; }
            padlock = Part("Padlock", Iron.Padlock()); chains = Part("Chains", Iron.Chains(LockY)); Show();
        }
        void Update()
        {
            float to = Opened ? 1 : 0; if (Open == to) return; Open = Mathf.MoveTowards(Open, to, Time.deltaTime / Seconds); Show();
        }
        public void Show()
        {
            float e = Mathf.SmoothStep(0, 1, Open * 1.2f - .2f); left.localRotation = Quaternion.Euler(0, Angle * e, 0); right.localRotation = Quaternion.Euler(0, -Angle * e, 0);
            glow.gameObject.SetActive(Open > 0); beam.gameObject.SetActive(Open > 0); beam.localScale = new Vector3(e, 1, e); lamp.enabled = Open > 0; lamp.intensity = Bright * e;
            if (!padlock) return; // the city builder shows the door without a lock
            float fall = Mathf.Clamp01(Open / .16f); chains.gameObject.SetActive(Open == 0); padlock.gameObject.SetActive(Open < .3f); padlock.localPosition = new Vector3(0, Mathf.Lerp(LockY, .7f, fall * fall), .75f + .8f * fall); padlock.localRotation = Quaternion.Euler(-70 * fall, 0, 25 * fall);
        }
        // Chains and a padlock from bent rods. Vertex colour alpha: 0 glows, 0.5 glossy, 1 matte (see Night/Toon).
        class Iron
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
            void Rod(Vector3[] p, float r, Color k, bool loop)
            {
                const int n = 6; int first = v.Count, m = p.Length; Vector3 side = default;
                for (int i = 0; i < m; i++)
                {
                    Vector3 a = p[loop ? (i + m - 1) % m : Mathf.Max(0, i - 1)], b = p[loop ? (i + 1) % m : Mathf.Min(m - 1, i + 1)], d = (b - a).normalized; if (i == 0) side = Vector3.Cross(d, Mathf.Abs(d.y) < .9f ? Vector3.up : Vector3.right); side = Vector3.ProjectOnPlane(side, d).normalized; Vector3 up = Vector3.Cross(d, side);
                    for (int j = 0; j < n; j++) { float w = j * Mathf.PI * 2 / n; v.Add(p[i] + (side * Mathf.Cos(w) + up * Mathf.Sin(w)) * r); c.Add(k); }
                }
                for (int i = 0; i < (loop ? m : m - 1); i++) for (int j = 0; j < n; j++) { int a = first + i * n + j, b = first + i * n + (j + 1) % n, q = first + (i + 1) % m * n + j, z = first + (i + 1) % m * n + (j + 1) % n; t.AddRange(new[] { a, b, q, b, z, q }); }
            }
            void Box(Vector3 at, Vector3 size, Color k)
            {
                foreach (var d in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 a = new Vector3(d.y, d.z, d.x), b = Vector3.Cross(d, a); int o = v.Count; foreach (var q in new[] { d - a - b, d + a - b, d + a + b, d - a + b }) { v.Add(at + Vector3.Scale(q, size / 2)); c.Add(k); } t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                }
            }
            Mesh Done() { var m = new Mesh(); m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }
            public static Mesh Padlock()
            {
                var b = new Iron(); Color brass = Pal.Hex("#f0b01e", .5f), dark = Pal.Hex("#1b1a24", 1), steel = Pal.Hex("#c6cce0", .5f); b.Box(Vector3.zero, new Vector3(1.5f, 1.25f, .5f), brass); foreach (float y in new[] { -.52f, .52f }) b.Box(new Vector3(0, y, 0), new Vector3(1.6f, .16f, .58f), Pal.Hex("#b8713a", .5f)); b.Box(new Vector3(0, .08f, .26f), new Vector3(.3f, .3f, .06f), dark); b.Box(new Vector3(0, -.16f, .26f), new Vector3(.14f, .36f, .06f), dark);
                var p = new List<Vector3> { new Vector3(.45f, .5f, 0) }; for (int i = 0; i <= 10; i++) { float a = i * Mathf.PI / 10; p.Add(new Vector3(Mathf.Cos(a) * .45f, .95f + Mathf.Sin(a) * .45f, 0)); } p.Add(new Vector3(-.45f, .5f, 0)); b.Rod(p.ToArray(), .12f, steel, false); return b.Done();
            }
            public static Mesh Chains(float y)
            {
                var b = new Iron(); Color steel = Pal.Hex("#aeb6cc", .5f); Vector3 mid = new Vector3(0, y + .5f, .5f);
                foreach (var end in new[] { new Vector3(-3.3f, 5.2f, .5f), new Vector3(3.3f, 5.2f, .5f), new Vector3(-3.3f, .8f, .5f), new Vector3(3.3f, .8f, .5f) })
                {
                    Vector3 d = (end - mid).normalized, side = Vector3.Cross(d, Vector3.forward); int n = Mathf.RoundToInt((end - mid).magnitude / .4f);
                    for (int i = 0; i < n; i++) { Vector3 at = Vector3.Lerp(mid, end, (i + .5f) / n), w = i % 2 == 0 ? side : Vector3.forward; var p = new Vector3[10]; for (int j = 0; j < 10; j++) { float a = j * Mathf.PI / 5; p[j] = at + d * (Mathf.Cos(a) * .27f) + w * (Mathf.Sin(a) * .15f); } b.Rod(p, .055f, steel, true); }
                }
                return b.Done();
            }
        }
    }

    // The place where the boss sleeps: the circle that wakes him and his snoring. In the last city there is only this, no door.
    public class Lair
    {
        readonly Sim s; readonly Batch circle; readonly TextMeshPro[] z = new TextMeshPro[3];
        public Lair(Sim sim)
        {
            s = sim; circle = new Batch(Shapes.Quad(true), GameAssets.I.fx[1], "_Col", "_Par");
            for (int i = 0; i < 3; i++) { var t = z[i] = new GameObject("Zzz").AddComponent<TextMeshPro>(); t.font = GameAssets.I.font; t.text = "Z"; t.fontSize = 9; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.rectTransform.sizeDelta = new Vector2(4, 2); t.gameObject.SetActive(false); }
        }
        public void Draw(Camera cam)
        {
            float d = (s.Pos - s.DoorPos).magnitude; bool on = s.BossAsleep && d < 90; foreach (var t in z) if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return;
            float near = Mathf.InverseLerp(s.WakeR + 5, s.WakeR, d), y = s.Map.Height(s.DoorPos.x, s.DoorPos.y); Color c = Color.Lerp(Pal.Lunar, Pal.Danger, near).linear * (1 + .25f * Mathf.Sin(Time.time * (2 + 5 * near))); c.a = .3f;
            circle.Add(Matrix4x4.TRS(new Vector3(s.DoorPos.x, y + .17f, s.DoorPos.y), Quaternion.identity, Vector3.one * s.WakeR), c); circle.Flush();
            var kinds = GameAssets.I.crowds[Mathf.Min(s.Stage, GameAssets.I.crowds.Length - 1)].kinds; Vector3 head = new Vector3(s.DoorPos.x, y + kinds[4].height - .5f, s.DoorPos.y); float far = Mathf.Clamp((head - cam.transform.position).magnitude / 14, 1, 3);
            for (int i = 0; i < 3; i++) { float k = Mathf.Repeat(Time.time * .3f + i / 3f, 1); z[i].transform.SetPositionAndRotation(head + (cam.transform.right * (.8f + k * 2.1f) + Vector3.up * (k * 1.2f + .15f * Mathf.Sin(k * 9))) * far, cam.transform.rotation * Quaternion.Euler(0, 0, -12 + 20 * k)); z[i].transform.localScale = Vector3.one * (.5f + .7f * k) * far; z[i].color = Color.Lerp(Pal.Moon, Pal.Danger, near); z[i].alpha = Mathf.Clamp01(k * 6) * Mathf.Clamp01((1 - k) * 3); }
        }
    }
}

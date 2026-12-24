using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Night
{
    // Turns game events into light, strokes, sparks, numbers and sound.
    public partial class FxView
    {
        enum M { Slash, Circle, Glow, Beam, Lane, Ring, Streak, Arc }
        struct T { public M Mode; public Vector3 Pos; public float Yaw, Roll, Size, SizeZ, Age, Life, P1, P2, P3; public Color Col; public Vector3 To, Move; public float Grow, Spin, From; public bool Follow, Back; public int Hand; } // Age below 0: waits. Move: metres, Grow: times, Spin: degrees over its life, From: skips the first part of the stroke
        class Strokes : List<T> { public new void Add(T t) { if (Count < 220) base.Add(t); } } // a crowd of a thousand may not cover the picture with light
        readonly Sim s; readonly CameraRig rig; readonly HeroView hero; readonly CrowdView crowd; readonly Strokes fx = new Strokes(); readonly Batch[] b = new Batch[8]; readonly Batch ring, twister; readonly Dictionary<Vector2, Vector2> blows = new Dictionary<Vector2, Vector2>(); // last blow of this frame by place, a death happens on the same spot
        readonly Batch gem1, gem2, gem3, box, moon, bigMoon, rock, altar, scooter, drone, pizza, magnet, wave, coin, flame, ember, puff, ball, lamp, saw, spike, chest; readonly Batch[] solids; readonly ParticleSystem add, solid; readonly TextMeshPro[] nums = new TextMeshPro[18]; readonly float[] numT = new float[18], numSum = new float[18]; readonly Vector3[] numV = new Vector3[18]; readonly Vector2[] numP = new Vector2[18]; int numI; float stopWait, load; int warm = 6;
        readonly Vector4[] fp = new Vector4[4], fc = new Vector4[4]; readonly float[] fl = new float[4]; int fi; float stepT, gemPitch, gemT, slow, stop, thud; Vector2 stopAt; Vector3 dronePos; int hitsThisFrame;
        public static Color Paint = Pal.Moon; public System.Action<string> Mix; // the bought colour of a sword without elements; a secret mix is found
        public static bool Numbers = true; public System.Action<string, Color> Say; public System.Action Entrance; int combo;

        public FxView(Sim sim, CameraRig r, HeroView h, CrowdView c, Transform parent)
        {
            s = sim; rig = r; hero = h; crowd = c; var a = GameAssets.I; Mesh strip = Shapes.Strip(28), flat = Shapes.Quad(true), quad = Shapes.Quad(false), beam = Shapes.Lane(true), lane = Shapes.Lane(false); var ms = new[] { strip, flat, quad, beam, lane, flat };
            for (int i = 0; i < 6; i++) b[i] = new Batch(ms[i], a.fx[i], "_Col", "_Par"); b[6] = new Batch(Shapes.Streak(), a.fx[3], "_Col", "_Par"); b[7] = new Batch(Shapes.Strip(40, true), a.fx[0], "_Col", "_Par"); twister = new Batch(Shapes.Twister(), a.fx[3], "_Col", "_Par"); ring = new Batch(flat, a.fx[7], "_Col", "_Par");
            Batch O(Mesh m, bool sh = true) => new Batch(m, sh ? a.toon : a.toonGlow, null, null, sh);
            gem1 = O(Shapes.Gem("#5ad8ff"), false); gem2 = O(Shapes.Gem("#8f7bff", .2f, .38f), false); gem3 = O(Shapes.Gem("#ffc23a", .27f, .5f), false); box = O(Shapes.ParcelBox()); moon = O(Shapes.Crescent("#ffe9b8"), false); bigMoon = O(Shapes.Crescent("#bfe4ff"), false);
            spits = System.Array.ConvertAll(GooHex, h => O(Shapes.Rock(h, 0), false)); rock = O(Shapes.Rock("#ff8a4a", 0)); altar = O(Shapes.Altar()); scooter = O(Shapes.Scooter()); drone = O(Shapes.Drone()); pizza = O(Shapes.Pizza()); magnet = O(Shapes.MagnetMesh()); wave = O(Shapes.Crescent("#b8f4ff"), false); ember = O(Shapes.Crescent("#ff8a3a"), false); coin = O(Shapes.Coin(), false); flame = new Batch(Shapes.Quad(false), a.fx[8], "_Col", "_Par"); puff = O(Shapes.Ball("#6f7cc4", "#39407e"), false); ball = O(Shapes.Rock("#bdeeff", 0), false); solids = new[] { gem1, gem2, gem3, box, moon, bigMoon, rock, altar, scooter, drone, pizza, magnet, wave, coin, flame, ember, puff, ball, lamp = O(Shapes.LampPost()), saw = O(Shapes.Wheel()), spike = new Batch(Shapes.Spike(), a.toonBold) /* drawn with her, after her outline: that does not shine through the spikes on her back */, chest = O(Shapes.ChestMesh()) };
            add = Particles("Sparks", a.partAdd, parent); solid = Particles("Dust", a.partSolid, parent);
            for (int i = 0; i < nums.Length; i++)
            {
                var g = new GameObject("n"); g.transform.SetParent(parent); var t = g.AddComponent<TextMeshPro>(); t.font = a.font; t.fontSize = 4; t.alignment = TextAlignmentOptions.Center; t.fontStyle = FontStyles.Bold; t.rectTransform.sizeDelta = new Vector2(4, 1); g.SetActive(false); nums[i] = t;
            }
        }
        static ParticleSystem Particles(string n, Material m, Transform parent)
        {
            var g = new GameObject(n); g.transform.SetParent(parent); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var main = p.main; main.maxParticles = 1500; main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = false; main.gravityModifier = n == "Sparks" ? .9f : -.02f; main.loop = true;
            var e = p.emission; e.enabled = false; var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, n == "Sparks" ? AnimationCurve.EaseInOut(0, 1, 1, 0) : AnimationCurve.Linear(0, .5f, 1, 1.4f));
            var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .4f), new GradientAlphaKey(0, 1) }); c.color = gr;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.renderMode = n == "Sparks" ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard; r.velocityScale = .05f; r.lengthScale = 1.4f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.Play(); return p;
        }
        void Burst(ParticleSystem p, Vector3 at, int n, Color c, float speed, float size, float life, Vector3 dir = default, float up = .5f)
        {
            for (int i = 0; i < n; i++) { var v = Random.insideUnitSphere; v.y = Mathf.Abs(v.y) + up; p.Emit(new ParticleSystem.EmitParams { position = at + v * .15f, velocity = (v + dir) * speed * Random.Range(.5f, 1.2f), startColor = Color.Lerp(c, Color.white, Random.value * .25f), startSize = size * Random.Range(.6f, 1.3f), startLifetime = life * Random.Range(.6f, 1.2f), rotation = Random.value * 360 }, 1); }
        }
        static readonly string[] DustHex = { "#8a84b8", "#8a84b8", "#8a84b8", "#b79a8c", "#c4c2d2", "#a89c9c", "#a0948c", "#dfe9fb" }; Color Dust(float a) => Pal.Hex(DustHex[Mathf.Min(s.Place, DustHex.Length - 1)], a);
        Color Hue => s.Flutters ? Pal.Lunar : s.Hero == 1 ? Pal.Moon : Pal.Xp; // the trail behind each heroine
        // Dust along a dash, a puff where she stops, a thin tail under a jump.
        float puffT; bool rushed; void Trail(float dt)
        {
            bool now = s.DashT > 0; Vector3 go = new Vector3(s.Vel.x, 0, s.Vel.y).normalized; puffT -= dt; if (s.Phase != Phase.Running) { rushed = false; return; }
            if (now && s.Grounded && puffT <= 0) { puffT = .022f; Vector3 side = new Vector3(go.z, 0, -go.x) * Random.Range(-.3f, .3f); solid.Emit(new ParticleSystem.EmitParams { position = hero.Ground + side + Vector3.up * .12f, velocity = -go * 1.6f + side * 3 + Vector3.up * Random.Range(.5f, 1.3f), startColor = Dust(.55f), startSize = Random.Range(.35f, .6f), startLifetime = Random.Range(.35f, .55f), rotation = Random.value * 360 }, 1); Burst(add, hero.Ground + Vector3.up * Random.Range(.3f, 1.5f), 1, Hue, 1.2f, .11f, .35f); }
            if (rushed && !now && s.Grounded) for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(0, Random.Range(-50f, 50f), 0) * go; solid.Emit(new ParticleSystem.EmitParams { position = hero.Ground + d * .35f + Vector3.up * .08f, velocity = d * Random.Range(1.6f, 3.6f) + Vector3.up * .6f, startColor = Dust(.5f), startSize = Random.Range(.3f, .5f), startLifetime = Random.Range(.3f, .5f), rotation = Random.value * 360 }, 1); }
            if (!s.Grounded && s.AirV > 2 && puffT <= 0) { puffT = .03f; Burst(add, hero.Root.position + Vector3.up * .15f, 1, Hue, .6f, .07f, .26f, Vector3.down, 0); solid.Emit(new ParticleSystem.EmitParams { position = hero.Root.position + Vector3.up * .05f, velocity = Vector3.down * .4f, startColor = Dust(.3f), startSize = .3f, startLifetime = .3f, rotation = Random.value * 360 }, 1); }
            rushed = now;
        }
        // Dust that runs away from her feet in a ring.
        void Skirt(Vector3 at, int n, Color c, float speed, float size, float life)
        {
            for (int i = 0; i < n; i++) { float a = (i + Random.value * .7f) * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); solid.Emit(new ParticleSystem.EmitParams { position = at + d * .3f, velocity = d * speed * Random.Range(.7f, 1.1f) + Vector3.up * speed * .12f, startColor = c, startSize = size * Random.Range(.7f, 1.2f), startLifetime = life * Random.Range(.7f, 1.1f), rotation = Random.value * 360 }, 1); }
        }
        // Strokes of air flying out in a circle.
        void Star(Vector3 at, int n, float from, float go, float power) { for (int i = 0; i < n; i++) { float a = (i + Random.value * .6f) * 360f / n; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; fx.Add(new T { Mode = M.Streak, Pos = at + d * from + Vector3.up * Random.Range(-.2f, .3f), Yaw = a + 28, Move = d * go, Size = .08f, SizeZ = Random.Range(.9f, 1.6f), Life = Random.Range(.28f, .4f), P1 = 2, P2 = i * 3, P3 = 1, Col = Pal.Gale * power }); } }
        // A standing whirl: ribbons that climb a cone, two layers at different speeds, and flat strokes that sweep the street at its foot.
        void Funnel(Vector3 at, float r, float high, float seed, float tm, float power)
        {
            var lean = Quaternion.Euler(5 * Mathf.Sin(tm * 2.3f + seed), 0, 5 * Mathf.Cos(tm * 1.9f + seed));
            for (int k = 0; k < 2; k++) twister.Add(Matrix4x4.TRS(at, lean * Quaternion.Euler(0, -tm * (k == 0 ? 520 : 390) + seed * 50 + k * 100, 0), new Vector3(r, high, r) * (1 - .22f * k)), Glow(k == 0 ? Pal.Gale : Color.Lerp(Pal.Gale, Pal.Moon, .4f), power * (1.1f - .3f * k)), new Vector4(.2f, 5, seed + k * 3, 1));
            for (int k = 0; k < 3; k++) { Color c = Pal.Gale.linear * power * (.8f - .15f * k); c.a = .3f; float q = r * (.45f + .28f * k); b[7].Add(Matrix4x4.TRS(at + Vector3.up * (.1f + .12f * k), Quaternion.Euler(0, -tm * (430 - 70 * k) + k * 130, 0), new Vector3(-q, Mathf.Min(q, 1), q)), c, new Vector4(.5f, 300, k * 1.7f + seed, .55f)); }
        }
        public bool Cut(out float inner) { inner = 0; foreach (var t in fx) if (t.Mode == M.Slash && t.Follow && t.Roll < 80) { inner = t.P3 * t.Size; return true; } return false; } // where the light of her cut starts, metres from her
        EventsView happen;
        float storm, stormR; Vector2 stormAt; // the hurricane keeps turning until everyone falls
        Vector3 W(Vector2 p, float y = 0) => new Vector3(p.x, s.Map.Height(p.x, p.y) + y, p.y);
        void Flash(Vector3 p, float r, Color c, float power, float life) { int i = fi = (fi + 1) % (s.Icy ? 2 : 4); /* the other two belong to the lanterns there, see FrostView */ fp[i] = new Vector4(p.x, p.y + 1, p.z, r); fc[i] = (Vector4)(c.linear * power / (1 + .1f * Mathf.Max(0, load - 4))); fl[i] = life; }
        void Number(Vector2 p, string t, Color c, float size, float y = 1.9f)
        {
            int i = numI = (numI + 1) % nums.Length; var n = nums[i]; n.text = t; n.color = c; n.fontSize = size; n.transform.position = W(p, y) + Random.insideUnitSphere * .25f; numV[i] = new Vector3(Random.Range(-.8f, .8f), 2.6f, 0); numT[i] = 1; numSum[i] = -1; numP[i] = p; n.gameObject.SetActive(true);
        }
        // Blows that land close to each other within a moment become one growing number.
        void DamageNumber(Vector2 p, float v, bool crit, float y)
        {
            for (int i = 0; i < nums.Length; i++) if (numT[i] > .62f && numSum[i] >= 0 && (numP[i] - p).sqrMagnitude < (s.EN > 400 ? 6 : 2.2f)) { numSum[i] += v; nums[i].text = Mathf.Max(1, Mathf.RoundToInt(numSum[i])).ToString(); if (crit) { nums[i].color = Pal.Yellow; nums[i].fontSize = 4; } return; }
            if (!crit && numT[(numI + 1) % nums.Length] > .45f) return; // all busy: a small number is not worth covering the fight
            Number(p, Mathf.Max(1, Mathf.RoundToInt(v)).ToString(), crit ? Pal.Yellow : Pal.Cream, crit ? 4 : 2.6f, y); numSum[numI] = v;
        }
        // A heavy blow: a short freeze, a low thud under its own sound (deep: its pitch, 0 = none), a bigger ring and spark. The heaviest of the frame wins, and after it comes a rest of twenty such freezes, so they never take more than about 5% of the time.
        void Stop(float t, Vector2 at, float deep = 0) { if (t > stop) (stop, stopAt, thud) = (t, at, deep); }
        void Land(float calm)
        {
            float t = stop; stop = 0; if (t <= 0 || stopWait > 0) return; slow = t; stopWait = t * 20; stops++; if (thud == 0) return;
            Snd("land_heavy", stopAt, .55f, thud); fx.Add(new T { Mode = M.Ring, Pos = W(stopAt, .1f), Size = 30 * t + 1, Life = .34f, Col = Pal.Warm * 1.2f * calm }); fx.Add(new T { Mode = M.Glow, Pos = W(stopAt, 1), Size = 25 * t, Life = .14f, Col = Pal.Warm * calm }); Burst(add, W(stopAt, 1), 10, Pal.Yellow, 7, .15f, .32f);
        }
        float lived, frozen, shaken, told; int stops;
        // Asked once a frame by the clock. A freeze is rounded to whole frames. Tests get its share of the time in their log.
        public bool Frozen(float real)
        {
            bool on = slow > real * .5f; slow -= real; if (!Application.isBatchMode || s.Phase != Phase.Running || s.Time <= 0) return on;
            lived += real; if (on) frozen += real; if (rig.Shake > .15f) shaken += real; if (lived > told + 10) { told = lived; Debug.Log($"NIGHT juice {lived:0} s: frozen {frozen / lived:P1}, {stops * 60 / lived:0} a minute, shaking {shaken / lived:P0}, alive {s.EN}"); } return on;
        }
        void Jolt(float v, Vector2 p) => rig.Hit(v / (1 + (p - s.Pos).sqrMagnitude * .01f)); // far away is felt less
        bool Champion(Vector2 p) { for (int i = 0; i < s.EN; i++) if (s.E[i].Champion && (s.E[i].Pos - p).sqrMagnitude < 1) return true; return false; }
        void Snd(string n, Vector2 p, float v = 1, float pitch = 1, float gap = .05f) => AudioHub.At(n, p, s, rig.Cam, v, pitch, .07f, gap);

        public void Consume()
        {
            hitsThisFrame = 0; ignites = 0; leaps = 0; int falls = 0, bolts = 0; blows.Clear(); stopWait -= Game.Step; load = Mathf.Lerp(load, fx.Count, .2f); float calm = 1 / (1 + .07f * Mathf.Max(0, load - 4)); bool struck = false, chief = false;
            foreach (var e in s.Events)
            {
                hero.On(e); Vector3 at = W(e.A, 1);
                switch (e.Kind)
                {
                    case Ev.Zap: Zap(e, calm); break;
                    case Ev.Gun: Gun(e, calm); break;
                    case Ev.Swing when s.Ranged: combo = -1; break; // no blade, no crescent: the shot itself is drawn when it leaves
                    case Ev.Swing:
                    {
                        int el = s.Element; Color c = el > 0 ? Pal.Element[el] * (e.N == 2 ? 1.25f : 1) : e.N == 2 && Paint == Pal.Moon ? Pal.Yellow : Paint * (e.N == 2 ? 1.25f : 1); combo = e.N; if (s.TurboOn > 0) c = Color.Lerp(c, Pal.Yellow, .5f); if (s.Flutters && el == 0) c = Pal.Lunar; c *= Mathf.Clamp(3.2f / e.B.y, .4f, 1) * calm; // a long late-game sword must not paint the whole screen white
                        ElementSwing(el, e);
                        // The light follows the cut she really makes: flat from the right or from the left, rising, overhead, a stab, a full turn. All show the same reach and width.
                        string cut = hero.Cut; if (s.Flutters) { cut = ""; Vector3 way = Quaternion.Euler(0, e.V, 0) * Vector3.forward; Burst(add, W(s.Pos, 1.25f) + way * .6f, 9, c, 4, .13f, .4f, way, .2f); } /* a spell, not a blade: one crescent and a puff of dust */ bool whole = cut == "SlashSpin" || e.N == 3, stab = cut == "Slash5", over = cut == "Slash3" || cut == "SlashAir", left = cut == "Slash2" || cut == "Slash4", rise = cut == "Slash2", big = e.N >= 2;
                        fx.Add(new T { Mode = M.Slash, Follow = true, Pos = Vector3.up * (rise ? 1.1f : over ? .55f : 1), Yaw = e.V, Spin = whole ? 200 : 0, Size = e.B.y * 1.08f, SizeZ = left ? 1 : -1, Roll = rise ? 24 : over || whole ? 0 : left ? -6 : 5, Life = big ? .3f : .22f, P1 = whole ? 360 : e.B.x + 15, P2 = Random.value * 9, P3 = e.N == 3 ? .74f : big ? .72f : (rise ? .5f : .42f) + (stab ? .3f : 0) + (el == Sim.Wind ? .18f : 0), Col = c * (big ? .7f : stab ? .55f : 1) });
                        if (over) fx.Add(new T { Mode = M.Slash, Follow = true, Pos = Vector3.up * 1.1f, Yaw = e.V, Size = e.B.y * 1.05f, SizeZ = -1, Roll = 80, Life = .26f, P1 = 210, P2 = Random.value * 9, P3 = .5f, Col = c * (big ? 1.15f : .7f) });
                        if (stab) { Vector3 d = Quaternion.Euler(0, e.V, 0) * Vector3.forward; for (int k = -1; k < 2; k++) fx.Add(new T { Mode = M.Streak, Follow = true, Pos = Vector3.up * (1.05f + k * .1f) + d * e.B.y * .25f, Yaw = e.V + k * 7, Move = d * e.B.y * .55f, Size = k == 0 ? .2f : .09f, SizeZ = e.B.y * (k == 0 ? .9f : .6f), Life = .2f, P1 = 2, P2 = Random.value * 9, P3 = 1, Col = c * 1.3f }); }
                        AudioHub.Play("swing", e.N >= 2 ? .75f : .55f, e.N >= 2 ? .85f : 1); break;
                    }
                    case Ev.Hit: case Ev.Crit:
                    {
                        blows[e.A] = blows.TryGetValue(e.A, out var old) ? old + e.B : e.B; bool cr = e.Kind == Ev.Crit; if (Numbers) DamageNumber(e.A, e.V, cr, e.N == 2 ? 2.8f : e.N == 4 ? 4 : 1.9f); if (combo >= 0 && e.B.sqrMagnitude > 9 && (e.A - s.Pos).magnitude < s.SwingRange + 2) { struck = true; chief |= e.N == 4; }
                        if (cr && stopWait <= 0 && (e.N == 2 || e.N == 4 || Champion(e.A))) { Stop(.05f, e.A, .75f); Snd("crit", e.A, .75f, .8f); Jolt(.34f, e.A); } if (hitsThisFrame++ > (load > 8 ? 3 : 6)) break; var d = new Vector3(e.B.x, 0, e.B.y).normalized;
                        Burst(add, at, cr ? 6 : 3, cr ? Pal.Yellow : Goo[Look], 5, cr ? .12f : .09f, .25f, d, .3f); if (cr && load < 9) fx.Add(new T { Mode = M.Glow, Pos = at, Size = .9f, Life = .1f, Col = Pal.Warm * calm });
                        Snd(cr ? "crit" : "hit", e.A, cr ? .6f : .45f, e.N == 4 ? .8f : 1, .035f); break;
                    }
                    case Ev.Kill:
                        blows.TryGetValue(e.A, out var blow); crowd.Died(e, blow); if (falls++ > 7 && e.N != 2 && e.B.y == 0) break; Burst(solid, at, load > 8 ? 2 : 4, Pal.Hex(SkinHex[Look], .7f), 1.6f, .45f, .45f); Burst(add, at, load > 8 ? 3 : 6, Goo[Look], 4, .1f, .35f, new Vector3(blow.x, 0, blow.y) * .12f); if (Random.value < .35f || e.N == 2) Snd((s.Place == 2 ? "robot_death" : "zombie_death"), e.A, .5f, e.N == 2 ? .7f : 1, .09f);
                        if (e.N == 2 || e.N == 4 || e.B.y > 0) { Jolt(e.N == 4 ? .8f : .42f, e.A); Stop(.07f, e.A, e.N == 4 ? .55f : .65f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = 3, Life = .45f, Col = Pal.Warm }); } break;
                    case Ev.PlayerHurt: rig.Hit(.5f); Stop(.045f, s.Pos); AudioHub.Play("player_hurt", .9f); Burst(add, W(s.Pos, 1.2f), 10, Pal.Danger, 5, .18f, .35f); if (Numbers) Number(s.Pos, "-" + Mathf.CeilToInt(e.V), Pal.Danger, s.EN > 150 ? 3.6f : 6, s.EN > 150 ? 2.7f : 1.9f); break;
                    case Ev.Dash: rig.Kick = 1; AudioHub.Play("dash", .8f); Burst(solid, W(s.Pos, .2f), 12, Dust(.5f), 2.2f, .55f, .5f, -new Vector3(e.B.x, 0, e.B.y), .1f); fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .08f), Size = 1.8f, Life = .3f, Col = Pal.Blue }); { var d = new Vector3(e.B.x, 0, e.B.y); var sd = new Vector3(e.B.y, 0, -e.B.x); for (int k = -1; k < 2; k++) { var from = W(s.Pos, 1.05f + k * .45f) + sd * k * .22f; fx.Add(new T { Mode = M.Beam, Pos = from + d * (s.B.hero.dashSpeed * s.B.hero.dashTime), To = from, Size = .13f, Life = .34f, P1 = 2, P2 = 1, P3 = 3, Col = Hue * .8f }); } } break;
                    case Ev.Jump:
                        if (e.N == 1) { Vector3 feet = W(e.A, s.Air); AudioHub.Play("jump_double", .6f); fx.Add(new T { Mode = M.Ring, Pos = feet, Size = 1.7f, Life = .32f, Col = Pal.Gale * 1.1f }); Skirt(feet, 12, Pal.Hex("#d9fff0", .55f), 3, .42f, .38f); for (int k = 0; k < 5; k++) fx.Add(new T { Mode = M.Streak, Pos = feet + new Vector3(Mathf.Sin(k * 1.26f), -.1f, Mathf.Cos(k * 1.26f)) * .35f, Yaw = k * 72 + 60, Roll = 35, Size = .06f, SizeZ = .8f, Move = Vector3.down * .5f, Life = .28f, P1 = 1, P2 = k, P3 = 1, Col = Pal.Gale }); }
                        else { AudioHub.Play("jump", .5f, 1, .04f); Skirt(W(e.A, .08f), 14, Dust(.55f), 3, .45f, .45f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .08f), Size = 1.15f, Life = .25f, Col = Pal.Moon * .5f }); } break;
                    case Ev.Land:
                        rig.Land(e.V + e.N * 5); Skirt(W(e.A, .08f), e.N == 1 ? 26 : 14, Dust(e.N == 1 ? .65f : .5f), e.N == 1 ? 6.5f : 3.2f, e.N == 1 ? .7f : .45f, e.N == 1 ? .6f : .42f);
                        if (e.N == 0) { AudioHub.Play("land", .5f, 1, .05f); break; }
                        AudioHub.Play("land_heavy", .8f); rig.Hit(.34f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = 3.4f * s.Broad(s[Stat.Area]), Life = .42f, Col = Pal.Gale * 1.2f * calm }); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = 2.2f * s.Broad(s[Stat.Area]), Life = .3f, Col = Pal.Moon * .8f * calm }); Star(W(e.A, .35f), 12, 1.2f, 2.2f * s.Broad(s[Stat.Area]), .7f * calm); break;
                    case Ev.Gust:
                    {
                        Snd("gust", e.A, .6f); float len = e.B.x; for (int k = 0; k < 3; k++) fx.Add(new T { Mode = M.Arc, Pos = W(e.A, .55f + k * .45f), Yaw = e.V, Size = len * .34f, Grow = 1.9f, SizeZ = k == 1 ? -1 : 1, Roll = k * 6 - 6, Life = .42f, From = .42f, Age = -.16f * k, P1 = 118, P2 = Random.value * 9, P3 = .6f, Col = Pal.Gale * (.8f - .12f * k) * calm });
                        int n = load > 9 ? 9 : 16; for (int k = 0; k < n; k++) { float a = e.V + Random.Range(-46f, 46f); var d = Quaternion.Euler(0, a, 0) * Vector3.forward; fx.Add(new T { Mode = M.Streak, Pos = W(e.A, Random.Range(.25f, 2)) + d * Random.Range(.6f, 2), Yaw = a, Move = d * len * Random.Range(.55f, .85f), Size = Random.Range(.05f, .1f), SizeZ = Random.Range(1.4f, 2.8f), Life = Random.Range(.3f, .45f), Age = -Random.value * .35f, P1 = 2, P2 = Random.value * 50, P3 = 1, Col = Color.Lerp(Pal.Gale, Color.white, Random.value * .35f) * .85f * calm }); if (k % 2 == 0) solid.Emit(new ParticleSystem.EmitParams { position = W(e.A, .15f) + d * Random.Range(1f, 3), velocity = d * Random.Range(6f, 11f) + Vector3.up * .6f, startColor = Dust(.4f), startSize = Random.Range(.35f, .7f), startLifetime = Random.Range(.3f, .5f), rotation = Random.value * 360 }, 1); }
                        break;
                    }
                    case Ev.WindBlade:
                        if (e.N == 1) { Snd("gust", e.A, .25f, 1.25f); for (int k = 0; k < 3; k++) fx.Add(new T { Mode = M.Arc, Follow = true, Pos = Vector3.up * (.25f + k * .5f), Yaw = Random.value * 360, Spin = -260, Size = e.V * .55f, Grow = .8f, SizeZ = -1, Life = .95f, Age = -.12f * k, From = .42f, P1 = 260, P2 = Random.value * 9, P3 = .9f, Col = Pal.Gale * .42f * calm }); break; } // the eye of the storm, every second: quiet
                        AudioHub.Play("gust", .5f, 1.2f); rig.Hit(.16f); for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Arc, Follow = true, From = .42f, Pos = Vector3.up * (.6f + k * .6f), Yaw = e.B.x + k * 180, Spin = 300, Size = e.V * (.98f + .06f * k), SizeZ = 1, Roll = k * 5 - 5, Life = .36f, Age = -.07f * k, P1 = 350, P2 = Random.value * 9, P3 = .82f, Col = Pal.Gale * .5f * Mathf.Clamp(3.4f / e.V, .45f, 1) * calm }); Star(W(e.A, .9f), 9, e.V * .7f, 1.4f, .7f * calm); break;
                    case Ev.Tornado: Snd("tornado", e.A, .55f, 1, .3f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = 2.4f, Life = .4f, Col = Pal.Gale * calm }); break;
                    case Ev.Hurricane:
                        AudioHub.Play("hurricane", .9f, 1, .02f); Say?.Invoke("Ураган!", Pal.Gale); rig.Hit(.4f); Flash(at, 18, Pal.Gale, .9f, .8f); storm = 1.35f; stormAt = e.A; stormR = e.V;
                        for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .15f), Size = e.V * (1 - k * .3f), Life = .5f, Age = -2.4f - k * .15f, Col = Pal.Gale * 1.2f }); break; // the rings are for the moment when everyone hits the ground
                    case Ev.GuardHit: crowd.GuardHit(e.A); Snd("guard_hit", e.A, .45f, 1, .09f); { Vector3 d = new Vector3(s.Pos.x - e.A.x, 0, s.Pos.y - e.A.y).normalized; Burst(add, at + d * .6f, load > 8 ? 3 : 7, Pal.Warm, 5, .1f, .25f, d * .5f, .2f); if (load < 9) fx.Add(new T { Mode = M.Glow, Pos = at + d * .65f, Size = .55f, Life = .1f, Col = Pal.Moon * calm }); } break;
                    case Ev.GuardBreak: crowd.GuardBreak(e.A); Snd("guard_break", e.A, .7f); Jolt(.3f, e.A); Stop(.05f, e.A, .8f); Burst(add, at, 14, Pal.Warm, 6, .12f, .35f); Burst(solid, at, 8, Pal.Hex(s.Place == 1 ? "#a8683a" : "#aeb6cc", .8f), 4, .28f, .5f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = 2, Life = .3f, Col = Pal.Moon * calm }); break;
                    case Ev.NoStamina: AudioHub.Play("stamina_empty", .6f, 1, .02f, .3f); break;
                    case Ev.Gem: if (gemT < Time.time) gemPitch = 0; gemT = Time.time + .5f; gemPitch = Mathf.Min(gemPitch + 1, 10); AudioHub.Play("xp", .32f, 1 + gemPitch * .045f, .01f, .035f); if (Random.value < .5f) Burst(add, W(s.Pos, 1), 2, Pal.Xp, 2, .1f, .3f); break;
                    case Ev.Heal: AudioHub.Play("heal", .8f); Burst(add, W(s.Pos, .6f), 16, Pal.Good, 2.4f, .16f, .7f, Vector3.up); Number(s.Pos, "+" + (int)e.V, Pal.Good, 6); break;
                    case Ev.Magnet: AudioHub.Play("pickup_big", .8f); Flash(at, 14, Pal.Xp, 1.5f, .4f); break;
                    case Ev.Level: AudioHub.Play("level_up", .8f, 1, 0); Flash(at, 11, Pal.Yellow, 2, .6f); fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .1f), Size = 6, Life = .7f, Col = Pal.Yellow * 1.4f }); Burst(add, at, 26, Pal.Yellow, 5, .13f, .6f, Vector3.up); break;
                    case Ev.Node: AudioHub.Play("buy", .9f, 1, 0); Flash(at, 10, Pal.Element[e.N], 2, .5f); Burst(add, at, 22, Pal.Element[e.N], 5, .13f, .6f, Vector3.up); break;
                    case Ev.Ignite: if (ignites++ < 3) { Burst(add, at, 4, Pal.Fire, 2.5f, .14f, .4f, Vector3.up); Snd("fire", e.A, .3f, 1, .12f); } break;
                    case Ev.FireBurst: Snd("fire_burst", e.A, .6f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.2f, Life = .4f, Col = Pal.Fire * 1.4f * calm }); fx.Add(new T { Mode = M.Glow, Pos = at, Size = e.V * .7f, Life = .16f, Col = Pal.Fire * calm }); Burst(add, at, load > 8 ? 8 : 16, Pal.Fire, 6, .17f, .4f); if (e.V > 5) { Jolt(.3f, e.A); Flash(at, e.V * 1.8f, Pal.Fire, 1.6f, .3f); } break;
                    case Ev.FireWave: AudioHub.Play("fire_burst", .55f, 1.2f); break;
                    case Ev.BallOut: AudioHub.Play("lightning", .5f, .8f); break;
                    case Ev.Pull: AudioHub.Play("pull", .5f); fx.Add(new T { Mode = M.Ring, Back = true, Pos = W(e.A, .12f), Size = e.V * 1.05f, Life = .4f, Col = Pal.Lunar * 1.5f * calm }); fx.Add(new T { Mode = M.Glow, Pos = at, Size = 1.6f, Life = .35f, Col = Pal.Lunar * .8f * calm }); if (s.Has("x3")) for (int k = 0; k < 4; k++) fx.Add(new T { Mode = M.Arc, Pos = W(e.A, .3f + k * .35f), Yaw = k * 90, Spin = -420, Size = e.V * .95f, Grow = -.72f, SizeZ = -1, Life = .55f, From = .4f, Age = -.08f * k, P1 = 230, P2 = k * 3, P3 = .8f, Col = Color.Lerp(Pal.Lunar, Pal.Gale, k / 3f) * .6f * calm }); break; // black hole: the air is drawn in along a spiral
                    case Ev.Shadow: Snd("shadow", e.A, .35f, 1, .15f); fx.Add(new T { Mode = M.Slash, Pos = W(e.A, 1), Yaw = e.V, Size = 2.8f, SizeZ = 1, Life = .28f, P1 = 170, P2 = Random.value * 9, P3 = .45f, Col = Pal.Lunar * .9f }); break;
                    case Ev.TimeSlow: AudioHub.Play("time_slow", .8f); fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .12f), Size = 14, Life = .9f, Col = Pal.Lunar * 1.5f }); break;
                    case Ev.ShieldOn: AudioHub.Play("shield_on", .5f); break;
                    case Ev.ShieldOff: AudioHub.Play("shield_off", .8f); Burst(add, W(s.Pos, 1.2f), 24, Pal.Lunar, 6, .15f, .5f); fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .8f), Size = 2.4f, Life = .35f, Col = Pal.Moon * 1.5f }); break;
                    case Ev.Phoenix: AudioHub.Play("phoenix", 1); Say?.Invoke("Фенікс! Ти знову в грі", Pal.Fire); Flash(at, 22, Pal.Fire, 3, .9f); rig.Hit(.7f); Burst(add, at, 60, Pal.Yellow, 9, .2f, 1, Vector3.up * 2); fx.Add(new T { Mode = M.Beam, Pos = W(s.Pos), Size = 2.2f, SizeZ = 18, Life = .9f, Col = Pal.Fire * 1.6f }); break;
                    case Ev.Sky: AudioHub.Play("sky", 1); rig.Hit(.6f); Flash(at, 26, Pal.Bolt, 2.2f, .5f); break;
                    case Ev.Eclipse: AudioHub.Play("eclipse", .9f); Say?.Invoke("Затемнення! Добивай поранених", Pal.Lunar); break;
                    case Ev.ShopIn: AudioHub.Play("shop_in", .8f); break;
                    case Ev.ShopOut: AudioHub.Play("shop_out", .6f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = 8, Life = .5f, Col = Pal.Yellow * 1.2f }); break;
                    case Ev.Coin: AudioHub.Play("coin", .4f, 1, .03f, .05f); Burst(add, W(s.Pos, 1), 2, Pal.Yellow, 2.5f, .1f, .3f); break;
                    case Ev.Disco: { Vector3 from = e.V > 0 ? at : ballPos; fx.Add(new T { Mode = M.Beam, Pos = from, To = W(e.B, 1), Size = .2f, Life = .22f, P1 = 0, P3 = 2, Col = Color.HSVToRGB(Mathf.Repeat(.86f + e.V * .07f, 1), .55f, 1) * 1.3f * calm }); Burst(add, W(e.B, 1), 3, Pal.Pink, 4, .13f, .3f); if (e.V == 0) AudioHub.Play("disco", .4f); break; }
                    case Ev.Siren: AudioHub.Play("siren", .55f); for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .12f + k * .1f), Size = e.V * (1.1f + k * .25f), Life = .4f + k * .15f, Col = (k == 0 ? Pal.Danger : Pal.Blue) * 1.4f }); break;
                    case Ev.Snack: AudioHub.Play("parcel_drop", .5f, 1.3f); Burst(add, at, 12, Pal.Good, 3, .13f, .5f, Vector3.up); if (e.V > 0) { fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.25f, Life = .42f, Col = Pal.Warm * 1.2f * calm }); fx.Add(new T { Mode = M.Glow, Pos = at, Size = e.V * .5f, Life = .12f, Col = Pal.Yellow * calm }); Burst(solid, W(e.A, .1f), 10, Dust(.6f), 3, .7f, .5f); } break;
                    case Ev.Airmail: AudioHub.Play("airmail", .3f); break;
                    case Ev.Turbo: AudioHub.Play("turbo", .6f); Burst(add, at, 24, Pal.Yellow, 6, .14f, .5f, Vector3.up); break;
                    case Ev.Thermos: AudioHub.Play("thermos", .8f); Burst(add, W(s.Pos, .6f), 30, Pal.Good, 3, .18f, .9f, Vector3.up); Say?.Invoke("Термос рятує!", Pal.Good); break;
                    case Ev.DoorOpen: AudioHub.Play("door_open", 1); break;
                    case Ev.Travel: AudioHub.Play("travel", .9f); break;
                    case Ev.ParcelDrop: AudioHub.Play("parcel_drop", .6f); break;
                    case Ev.Explosion: Snd("explosion", e.A, .85f); Jolt(.42f, e.A); Flash(at, e.V * 2.2f, Pal.Warm, 1.8f * calm, .25f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.25f, Life = .42f, Col = Pal.Warm * 1.2f * calm }); fx.Add(new T { Mode = M.Glow, Pos = at, Size = e.V * .8f, Life = .12f, Col = Pal.Yellow * calm }); Burst(add, at, load > 8 ? 10 : 18, Pal.Yellow, 8, .15f, .32f); Burst(solid, at, 14, Pal.Hex("#4a2c5e", .75f), 3, 1.2f, .8f); break;
                    case Ev.Bolt:
                        if (bolts++ > 9) break;
                        if (e.V > 0) { fx.Add(new T { Mode = M.Beam, Pos = W(e.A), Size = .7f, SizeZ = 16, Life = .18f, P1 = 14, P2 = Random.value * 50, P3 = 1, Col = Pal.Blue * 1.5f * calm }); Snd("lightning", e.A, .6f); Flash(at, 6, Pal.Blue, 1.5f * calm, .12f); }
                        else { bool self = (e.A - e.B).sqrMagnitude < .01f; if (self && !s.Has("x4")) break; fx.Add(new T { Mode = M.Beam, Pos = self ? W(e.A + new Vector2(.4f, .3f), 6) : at, To = W(e.B, 1), Size = .32f, Life = .24f, P1 = 5, P2 = Random.value * 50, P3 = 2, Col = Pal.Blue * 1.4f * calm }); Burst(add, W(e.B, 1), 5, Pal.Blue, 5, .15f, .3f); } break;
                    case Ev.Wave: AudioHub.Play("wave", .5f); break;
                    case Ev.MoonSlash: AudioHub.Play("moon_slash", .7f); Flash(at, 7, Pal.Moon, calm, .25f); break;
                    case Ev.Shot: AudioHub.Play("zap", .28f, 1, .08f, .06f); break;
                    case Ev.Scooter: AudioHub.Play("scooter", .55f); break;
                    case Ev.Evade: Number(s.Pos, "Повз!", Pal.Xp, 5); Snd("dash_1", e.A, .4f, 1.3f); for (int k = -1; k < 2; k += 2) fx.Add(new T { Mode = M.Streak, Pos = W(s.Pos, 1 + .3f * k), Yaw = s.Yaw + 90 * k, Size = .12f, SizeZ = 1.8f, Life = .25f, P1 = 2, P3 = 1, Col = Pal.Xp * calm }); break;
                    case Ev.LampOn: Snd("shield_on", e.A, .45f, 1.25f); Flash(W(e.A, 2), 8, Pal.Moon, 1.4f, .3f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = e.V, Life = .4f, Col = Pal.Moon * calm }); break;
                    case Ev.SawOut: Snd("orbit_hit_2", e.A, .5f, .7f); break;
                    case Ev.Spikes: Snd("guard_hit_2", e.A, .5f, 1.2f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .5f), Size = e.V, Life = .28f, Col = Pal.Moon * calm }); Star(W(e.A, .9f), 14, .5f, e.V * .8f, 1.1f * calm); break;
                    case Ev.RocketOut: AudioHub.Play("swing_4", .4f, .7f, .08f, .06f); break;
                    case Ev.Raid: Snd("jump_2", e.A, .7f, .6f); break;
                    case Ev.MixFound: { var n = s.B.nodes[e.N]; Mix?.Invoke(n.id); Say?.Invoke("Таємна комбінація: " + n.name + "!", Pal.Yellow); AudioHub.Play("phoenix", .7f); AudioHub.Play("rare_card", .8f); Flash(at, 16, Pal.Yellow, 3, .8f); for (int k = 0; k < 3; k++) fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .1f + k * .5f), Size = 5 + 2 * k, Life = .6f + .15f * k, Col = Pal.Element[k == 0 ? 5 : s.B.nodes[e.N].id == "x1" ? k : 5] * 1.5f }); Burst(add, at, 40, Pal.Yellow, 8, .16f, .8f, Vector3.up); break; }
                    case Ev.Hole: Snd("explosion_2", e.A, .6f, .7f); Snd("zap", e.A, .5f); Flash(at, 9, Pal.Lunar, 2, .3f); fx.Add(new T { Mode = M.Glow, Pos = at, Size = e.V * 1.1f, Life = .25f, Col = Pal.Lunar * 1.3f * calm }); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = e.V, Life = .35f, Col = Pal.Lunar * 1.5f * calm }); Star(at, 9, .3f, e.V, 1.2f * calm); break;
                    case Ev.Bell: AudioHub.Play("quest_done", .4f, 1.5f); for (int k = 0; k < 3; k++) fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f + .5f * k), Size = e.V * (1 - .16f * k), Life = .4f + .1f * k, Col = Pal.Yellow * 1.2f * calm }); break;
                    case Ev.ChestOpen: AudioHub.Play("buy", .8f); AudioHub.Play("rare_card", .5f); Burst(add, at, 40, Pal.Yellow, 6, .16f, .7f, Vector3.up); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = 3, Life = .5f, Col = Pal.Yellow * 1.4f }); break;
                    case Ev.ChestDear: AudioHub.Play("ui_back", .5f); Number(e.A, "Ще " + (int)e.V + " монет", Pal.Cream, 5); break;
                    case Ev.OrbitHit: Snd("orbit_hit", e.A, .25f, 1, .07f); break;
                    case Ev.Spit: Snd("spit", e.A, .5f); break;
                    case Ev.Splash: Snd("spit", e.A, .4f, .7f); Burst(solid, W(e.A, .2f), 9, Pal.Hex(GooHex[Look], .8f), 2.5f, .5f, .45f); Burst(add, W(e.A, .2f), 6, Goo[Look], 4, .15f, .4f); break;
                    case Ev.SlamWarn: case Ev.ChargeWarn: AudioHub.Play("boss_warn", .7f); break;
                    case Ev.Slam: Snd("boss_slam", e.A, 1); Jolt(.85f, e.A); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.4f, Life = .6f, Col = Pal.Danger * 1.8f }); Burst(solid, W(e.A, .2f), 30, Pal.Hex("#5b4f78", .8f), 6, 1.3f, .9f); Flash(at, 12, Pal.Danger, 2, .3f); break;
                    case Ev.Thud: Snd("boss_slam", e.A, .45f, 1.35f); Jolt(.24f, e.A); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.3f, Life = .35f, Col = Pal.Danger * 1.2f }); Burst(solid, W(e.A, .1f), 8, Pal.Hex("#5b4f78", .7f), 3, .6f, .5f); break;
                    case Ev.Ring: AudioHub.Play("explosion", .5f, .7f); break;
                    case Ev.Roar: Snd("boss_roar", e.A, .9f); rig.Hit(.5f); break;
                    case Ev.Horde: AudioHub.Play("boss_warn", .8f, .8f); AudioHub.Play("brute_roar", .5f); Say?.Invoke("Орда йде!", Pal.Danger); break;
                    case Ev.SaleOn: AudioHub.Play("disco", .8f); AudioHub.Play("buy", .7f); Say?.Invoke("Розпродаж! Скрині за пів ціни", Pal.Yellow); break;
                    case Ev.SaleOff: AudioHub.Play("ui_back", .6f); Say?.Invoke("Розпродаж закінчено", Pal.Dim); break;
                    case Ev.Champion: AudioHub.Play("brute_roar", .9f); Say?.Invoke("Велетень! У нього повні кишені монет", Pal.Yellow); break;
                    case Ev.BossIn: AudioHub.Play("boss_roar", 1); AudioHub.Song("music_boss"); rig.Hit(.7f); Entrance?.Invoke(); break;
                    case Ev.QuestStart: AudioHub.Play("quest_start", .7f); break;
                    case Ev.QuestDone: AudioHub.Play("quest_done", .9f); Burst(add, at, 40, Pal.Yellow, 7, .2f, 1, Vector3.up); Say?.Invoke("Місяць почув тебе! Обирай дар", Pal.Good); break;
                    case Ev.Wall: case Ev.WallHit: case Ev.WallBreak: case Ev.Burst: case Ev.Whip: case Ev.Ride: case Ev.LightsOut: case Ev.Leap: case Ev.Stomp: case Ev.HuntOn: case Ev.Storm: case Ev.Throw: case Ev.Sweep: ParkEvent(e, at, calm); break;
                    case Ev.TramBell: case Ev.TramHit: TramEvent(e, at, calm); break;
                    case Ev.LanternOn: case Ev.LanternOut: FrostEvent(e, at, calm); break;
                    case Ev.QuestFail: AudioHub.Play("ui_back", .7f); Say?.Invoke("Вівтар згас", Pal.Dim); break;
                }
            }
            if (struck)
            {   // an ordinary cut neither stops nor shakes anything
                Vector2 f = s.Pos + new Vector2(Mathf.Sin(s.SwingYaw * Mathf.Deg2Rad), Mathf.Cos(s.SwingYaw * Mathf.Deg2Rad)) * 1.7f; bool third = combo >= 2; combo = -1;
                if (chief || third) { Stop(chief ? .055f : .045f, f, chief ? .62f : .85f); rig.Hit(chief && third ? .38f : .3f); } if (third) Burst(solid, W(f, .1f), 7, Dust(.5f), 3, .4f, .4f);
            }
            Land(calm);
            s.Events.Clear();
        }

        void Fire(Vector3 p, float w, float h, float seed, float k) => flame.Add(Matrix4x4.TRS(p, Q, new Vector3(w, h, w)), Pal.Fire.linear * 1.3f, new Vector4(0, 0, seed, k));
        // Zombies are green inside, old-town waiters are full of cocoa, robots of glowing coolant.
        static readonly string[] GooHex = { "#c6ff5a", "#ffa53a", "#5affd8", "#ff7ad0", "#bfe4ff", "#ffb0dc", "#ffd27a", "#ff9a5a" }, SkinHex = { "#7fa06a", "#8a5a3a", "#8d93a8", "#d8586a", "#c8cede", "#a08a9a", "#8a94a0", "#b4c4dc" }; static readonly Color[] Goo = System.Array.ConvertAll(GooHex, h => Pal.Hex(h)); Batch[] spits; int Look => Mathf.Min(s.Place, GooHex.Length - 1);
        int ignites; Vector3 ballPos; float bladeT;
        // Each element cuts in its own way: sparks jump off lightning, fire leaves tongues, the moon leaves a second pale crescent.
        void ElementSwing(int el, Event e)
        {
            if (el == 0) return; Color c = Pal.Element[el]; float r = e.B.y;
            for (int k = 0; k < (load > 9 ? 4 : 9); k++)
            {
                float a = (e.V + (Random.value - .5f) * e.B.x) * Mathf.Deg2Rad; Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), at = W(s.Pos, 1) + d * r * Random.Range(.6f, 1);
                if (el == Sim.Lightning && k < 3) { Vector3 to = at + Quaternion.Euler(0, 70, 0) * d * Random.Range(.6f, 1.3f) + Vector3.up * Random.Range(-.4f, .5f); fx.Add(new T { Mode = M.Beam, Pos = at, To = to, Size = .16f, Life = .16f, P1 = 6, P2 = Random.value * 50, P3 = 2, Col = c * 1.4f }); }
                if (el == Sim.Wind) { if (k < 4) fx.Add(new T { Mode = M.Streak, Pos = at + Vector3.up * Random.Range(-.5f, .5f), Yaw = a * Mathf.Rad2Deg + Random.Range(35, 75) * (e.N == 0 ? -1 : 1), Move = d * .9f, Size = .07f, SizeZ = Random.Range(1f, 1.7f), Life = .3f, Age = -Random.value * .4f, P1 = 2, P2 = Random.value * 50, P3 = 1, Col = c * .9f }); continue; }
                Burst(add, at, 1, c, el == Sim.Flame ? 2.2f : 3.4f, el == Sim.Flame ? .2f : .12f, el == Sim.Flame ? .5f : .3f, el == Sim.Flame ? Vector3.up * .7f : d);
            }
            if (el == Sim.Wind) for (int k = 0; k < 2; k++) fx.Add(new T { Mode = M.Arc, Follow = true, Pos = Vector3.up * (.75f + k * .5f), Yaw = e.V, Size = r * (1.1f + k * .14f), SizeZ = e.N == 0 ? -1 : 1, Roll = k * 9 - 4, Grow = .14f, Life = .34f, Age = -.12f * (k + 1), P1 = e.B.x * .7f, P2 = Random.value * 9, P3 = .86f, Col = c * .6f * Mathf.Clamp(3.2f / r, .4f, 1) }); // thin lines of air that run after the blade
            if (el == Sim.Moon) fx.Add(new T { Mode = M.Slash, Follow = true, Pos = Vector3.up * .8f, Yaw = e.V, Size = r * 1.22f, SizeZ = -1, Roll = 8, Life = .36f, P1 = e.B.x * .8f, P2 = Random.value * 9, P3 = .8f, Col = Pal.Moon * .8f * Mathf.Clamp(3.2f / r, .4f, 1) });
        }
        // ---------- Volt and Raven ----------
        int leaps; float idleT; static readonly Color Volt = Pal.Hex("#59e6ff"), Brass = Pal.Hex("#ffd27a");
        Color Tone(Color own, float share) { int el = s.Element; return el > 0 ? Color.Lerp(own, Pal.Element[el], share) : own; } // the strongest element colours the shot
        void Arc(Vector3 a, Vector3 z, float size, float life, float wait, Color c, int hand = 0) => fx.Add(new T { Mode = M.Beam, Hand = hand, Pos = a, To = z, Size = size, Life = life, Age = -wait / life, P1 = Mathf.Round(Mathf.Clamp((z - (hand > 0 ? hero.Held(hand) : a)).magnitude * 1.7f, 3, 12)), P2 = Mathf.Floor(Random.value * 50), P3 = 3, Col = c });
        // One leap of his bolt. It runs from body to body a little later each time, so the eye can follow it through the crowd.
        void Zap(Event e, float calm)
        {
            if (leaps++ > 16) return; Color c = Tone(Volt, .55f) * calm; float wait = e.N * .014f, thin = Mathf.Max(.45f, 1 - e.N * .05f); Vector3 to = W(e.B, 1.05f);
            if (e.N > 0) { Arc(W(e.A, 1.05f), to, .6f * thin, .2f, wait, c * 1.5f); }
            else
            {
                bool big = hero.Both; for (int k = 0; k < 2; k++) if (big || hero.Side == k) { Vector3 from = hero.Fist(k); Arc(default, to, big ? .8f : .7f, .22f, 0, c * 1.8f, k + 1); fx.Add(new T { Mode = M.Glow, Hand = k + 1, Size = .7f, Life = .14f, Col = c * 1.4f }); Burst(add, from, 5, c, 4, .06f, .2f, (to - from).normalized); }
                Flash(W(e.B), big ? 7 : 5, c, (big ? 1.7f : 1.1f) * calm, .13f); AudioHub.Play(big ? "lightning" : "zap", big ? .55f : .5f, big ? 1.25f : 1, .08f, .05f); if (big) rig.Hit(.2f);
                Vector3 side = Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * (to - hero.Root.position).normalized; Arc(to, to + side * 1.6f + Vector3.up * Random.Range(-.6f, .9f), .45f, .16f, .03f, c); // a stray branch
            }
            if (e.N < 10) { fx.Add(new T { Mode = M.Glow, Pos = to, Size = .9f * thin, Life = .13f, Age = -wait / .13f, Col = c * 1.1f }); Burst(add, to, load > 9 ? 2 : 4, c, 4.5f, .07f, .28f); }
        }
        // One bullet: fire at the muzzle, a streak that flies the whole way, sparks where it stops.
        void Gun(Event e, float calm)
        {
            Vector3 from = hero.Muzzle, to = W(e.B, 1.05f), way = to - from; if (way.sqrMagnitude < .04f) way = hero.Root.forward; Vector3 dir = way.normalized; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(dir.y) * Mathf.Rad2Deg, wide = Mathf.Clamp(e.V / .35f, 1, 2); Color c = Tone(Brass, .6f) * calm; bool heavy = s.Combo == 2;
            fx.Add(new T { Mode = M.Beam, Hand = 3, To = to, Size = .07f * wide, Life = .1f, P1 = 0, P3 = 2, Col = c * (heavy ? 1.7f : 1.2f) }); fx.Add(new T { Mode = M.Streak, Pos = from + dir * .6f, Yaw = yaw, Roll = pitch, Move = way * .9f, Size = .12f * wide, SizeZ = Mathf.Min(2.4f, way.magnitude), Life = .11f, P1 = 0, P3 = 1, Col = Color.Lerp(c, Color.white, .5f) * 1.8f });
            fx.Add(new T { Mode = M.Glow, Hand = 3, Pos = dir * .12f, Size = heavy ? .85f : .6f, Life = .07f, Col = c * 1.8f }); for (int k = 0; k < 3; k++) { var q = Quaternion.Euler(pitch + Random.Range(-28f, 28f), yaw + (k - 1) * 38 + Random.Range(-9f, 9f), 0); fx.Add(new T { Mode = M.Streak, Hand = 3, Pos = q * Vector3.forward * .2f, Yaw = q.eulerAngles.y, Roll = q.eulerAngles.x, Size = .1f, SizeZ = k == 1 ? .8f : .45f, Life = .06f, P1 = 0, P3 = 1, Col = c * 1.6f }); }
            if (e.N == 0) Flash(from - Vector3.up, 5, c, heavy ? 1.5f : 1, .08f); Burst(add, to, load > 9 ? 2 : 5, c, 5, .1f, .22f, -dir); Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right; Burst(solid, from - dir * .45f + Vector3.up * .05f, 1, Pal.Hex("#d9a441"), .6f, .06f, .45f, right * 3 + Vector3.up * 1.5f); // the case flies out to the right
            AudioHub.Play("shot", heavy ? .6f : .5f, heavy ? .92f : 1, .05f, .03f); if (e.N == 0) rig.Hit(heavy ? .16f : .1f);
        }
        // Between the blows: sparks crawl over Volt's gloves, and an element glows at the muzzle.
        void Charged(float dt, bool alive)
        {
            if (!s.Ranged || !alive) return; bool bolt = s.Kit.shot == Sim.Bolts; Color c = Tone(bolt ? Volt : Brass, bolt ? .55f : 1); if (!bolt) { if (s.Element > 0) b[2].Add(Matrix4x4.TRS(hero.Muzzle, Q, Vector3.one * .28f), Glow(c, .55f)); return; }
            for (int k = 0; k < 2; k++) b[2].Add(Matrix4x4.TRS(hero.Fist(k), Q, Vector3.one * .36f), Glow(c, .35f)); if ((idleT -= dt) > 0) return; idleT = Random.Range(.05f, .16f); Vector3 at = hero.Fist(Random.Range(0, 2)); Arc(at + Random.insideUnitSphere * .12f, at + Random.insideUnitSphere * .3f, .22f, .1f, 0, c * 1.2f);
        }
        // What her upgrades look like while they work: the blade, shield, cloud, burning ground.
        void Magic(float dt, float tm, Transform cam)
        {
            int el = s.Element; Vector3 me = hero.Root.position; bool alive = s.Phase != Phase.Lost && s.Time > 0; Charged(dt, alive);
            if (el > 0 && hero.HasBlade && alive)
            {
                Vector3 a = hero.Guard, z = hero.Tip, d = z - a; Color c = Pal.Element[el]; b[3].Add(Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d), new Vector3(el == Sim.Flame ? .17f : .12f, d.magnitude * 1.06f, el == Sim.Flame ? .17f : .12f)), Glow(c, 1.1f), new Vector4(.25f, el == Sim.Lightning ? 9 : el == Sim.Flame ? 4 : 0, Mathf.Floor(tm * (el == Sim.Lightning ? 22 : 12)) * 3.7f, el == Sim.Moon ? .001f : 1));
                b[2].Add(Matrix4x4.TRS(z, Q, Vector3.one * .3f), Glow(c, .6f)); if ((bladeT -= dt) < 0) { bladeT = el == Sim.Flame ? .035f : .07f; Vector3 p = Vector3.Lerp(a, z, Random.value); if (el == Sim.Flame) Burst(add, p, 1, c, .7f, .15f, .4f, Vector3.up); else Burst(add, p, 1, c, 1.2f, .08f, .3f); }
                if (el == Sim.Wind) for (int k = 0; k < 3; k++) { var turn = Quaternion.LookRotation(d) * Quaternion.Euler(0, 0, tm * 520 + k * 120); b[6].Add(Matrix4x4.TRS(a + d * (.1f + .12f * k) + turn * Vector3.up * .05f, turn, new Vector3(.05f, .05f, d.magnitude * .85f)), Glow(c, .8f), new Vector4(0, 2, k * 5, 1)); } // air wound round the blade
            }
            else if (alive && Paint != Pal.Moon && hero.HasBlade) { Vector3 a = hero.Guard, d = hero.Tip - a; b[3].Add(Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, d), new Vector3(.1f, d.magnitude * 1.05f, .1f)), Glow(Paint, .9f), new Vector4(.25f, 0, 0, .001f)); }
            foreach (var f in s.Fires)
            {
                Vector3 p = W(f.Pos); if (Vector3.Dot(p - cam.position, cam.forward) < 0) continue; float k = Mathf.Clamp01(f.T * 5) * Mathf.Clamp01((f.Max - f.T) * 2);
                for (int i = 0; i < 4; i++) { float an = i * 2.4f + f.Pos.x * 5, q = i == 0 ? 0 : f.R * .62f; Fire(p + new Vector3(Mathf.Sin(an) * q, 0, Mathf.Cos(an) * q), .42f, (i == 0 ? 1.15f : .8f) * (.6f + .4f * k), an, k); }
                b[2].Add(Matrix4x4.TRS(p + Vector3.up * .3f, Q, Vector3.one * f.R * 1.3f), Glow(Pal.Fire, .3f * k / (1 + .08f * s.Fires.Count))); // a long trail must not burn out to white
            }
            int lit = 0; for (int i = 0; i < s.EN && lit < 40; i++) { ref var e = ref s.E[i]; if (e.Blown > 0 && e.Push.sqrMagnitude > 12 && load < 14 && Random.value < dt * 14) { float a = Mathf.Atan2(e.Push.x, e.Push.y) * Mathf.Rad2Deg; fx.Add(new T { Mode = M.Streak, Pos = W(e.Pos, Random.Range(.4f, 1.6f)) - Quaternion.Euler(0, a, 0) * Vector3.forward, Yaw = a, Size = .06f, SizeZ = 1.5f, Life = .22f, P1 = 2, P2 = i, P3 = 1, Col = Pal.Gale * .7f }); } if (e.Burn <= 0 && e.Stun <= 0) continue; Vector3 p = W(e.Pos, 1.5f * e.Scale + (e.Lift > 0 ? .7f : 0)); if (Vector3.Dot(p - cam.position, cam.forward) < 1) continue; lit++; if (e.Burn > 0) { Fire(p - Vector3.up * .55f * e.Scale, .36f * e.Scale, .85f * e.Scale, e.Id * .37f, Mathf.Min(1, e.Burn * 3)); if (Random.value < dt * 3) Burst(add, p, 1, Pal.Fire, 1, .13f, .5f, Vector3.up); } if (e.Stun > 0 && Random.value < dt * 9) Burst(add, p, 1, Pal.Bolt, 2.5f, .11f, .25f); }
            if (!alive) return;
            if (s.Shield) { bigMoon.Add(Matrix4x4.TRS(me + Vector3.up * 1.1f, Quaternion.Euler(0, tm * 150, 14), new Vector3(1.05f, 1.6f, 1.05f))); b[2].Add(Matrix4x4.TRS(me + Vector3.up * 1.1f, Q, Vector3.one * 1.9f), Glow(Pal.Lunar, .16f)); }
            if (s.Has("l5")) for (int i = 0; i < 6; i++) puff.Add(Matrix4x4.TRS(me + new Vector3(Mathf.Sin(i * 1.05f) * (i == 0 ? 0 : .42f), 3.05f + (i == 0 ? .1f : 0) + .05f * Mathf.Sin(tm * 2 + i), Mathf.Cos(i * 1.05f) * (i == 0 ? 0 : .3f)), Q, new Vector3(.3f, .24f, .28f) * (i == 0 ? 1.25f : .8f + .1f * (i % 3))));
            if (s.SkillLv[3] > 0) { ballPos = me - Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * -1.25f + Vector3.up * (2.35f + .08f * Mathf.Sin(tm * 2.2f)); ball.Add(Matrix4x4.TRS(ballPos, Quaternion.Euler(0, tm * 140, 0), Vector3.one * .24f)); b[2].Add(Matrix4x4.TRS(ballPos, Q, Vector3.one * .6f), Glow(Color.HSVToRGB(Mathf.Repeat(tm * .25f, 1), .5f, 1), .5f)); }
        }
        static readonly Color Lantern = Pal.Hex("#ff9e5e"); // every shop sells everything, so all of them have one light; the parcel and the door are yellow
        // Shops and the open door are seen from far away.
        void Places(float tm)
        {
            if (s.B.shops) for (int i = 0; i < s.Map.Shops.Count; i++) { Vector2 q = s.Map.Shops[i].Pos; if ((q - s.Pos).sqrMagnitude < 36) continue; Color c = Lantern; bool can = s.CanAfford(); b[3].Add(Matrix4x4.TRS(W(q), Q, new Vector3(.9f, 38, .9f)), Glow(c, can ? .75f + .2f * Mathf.Sin(tm * 4) : .2f)); if (can) b[1].Add(Matrix4x4.TRS(W(q, .15f), Q, Vector3.one * 1.9f), Glow(c, 1), new Vector4(Mathf.Repeat(tm * .7f, 1), 0, 0, 0)); }
            foreach (var c in s.Chests)
            {   // bright when she can pay
                bool can = s.Coins >= s.ChestPrice; chest.Add(Matrix4x4.TRS(W(c.Pos, can ? .06f * Mathf.Abs(Mathf.Sin(tm * 4)) : 0), Quaternion.Euler(0, c.Id * 47 % 360, 0), Vector3.one * 1.1f)); b[1].Add(Matrix4x4.TRS(W(c.Pos, .12f), Q, Vector3.one * 1.7f), Glow(Pal.Yellow, can ? 1 : .3f), new Vector4(can ? Mathf.Repeat(tm * .7f, 1) : .9f, 0, 0, 0));
                if (can && (c.Pos - s.Pos).sqrMagnitude > 25) b[3].Add(Matrix4x4.TRS(W(c.Pos), Q, new Vector3(.8f, 26, .8f)), Glow(Pal.Yellow, .55f + .15f * Mathf.Sin(tm * 4)));
            }
            if (s.DoorOpen) { b[3].Add(Matrix4x4.TRS(W(s.DoorPos), Q, new Vector3(2.4f, 70, 2.4f)), Glow(Pal.Yellow, .9f + .2f * Mathf.Sin(tm * 3))); b[1].Add(Matrix4x4.TRS(W(s.DoorPos, .15f), Q, Vector3.one * 2.6f), Glow(Pal.Yellow, 1.2f), new Vector4(Mathf.Repeat(tm * .8f, 1), 0, 0, 0)); }
        }
        // The helpers of plan 5: lamp, wet floor, spikes, pizza cutter.
        void New(float dt, float tm)
        {
            foreach (var l in s.Lamps)
            {
                float k = Mathf.Min(1, l.T * 6, (l.Max - l.T) * 3), r = s.LampR; Vector3 p = W(l.Pos); lamp.Add(Matrix4x4.TRS(p, Q, new Vector3(1, k, 1))); b[2].Add(Matrix4x4.TRS(p + Vector3.up * 2.45f * k, Q, Vector3.one * 1.1f), Glow(Pal.Moon, .8f * k)); b[2].Add(Matrix4x4.TRS(p + Vector3.up * .3f, Q, Vector3.one * r * 1.3f), Glow(Pal.Moon, .22f * k));
                b[1].Add(Matrix4x4.TRS(p + Vector3.up * .12f, Q, Vector3.one * r), Glow(Pal.Moon, .7f * k), new Vector4(.93f, 0, 0, 0));
            }
            foreach (var f in s.Puddles) { float k = Mathf.Min(1, f.T * 5, (f.Max - f.T) * 2); b[1].Add(Matrix4x4.TRS(W(f.Pos, .1f), Q, Vector3.one * f.R * (.7f + .3f * k)), Glow(Pal.Xp, .38f * k), new Vector4(.55f + .1f * Mathf.Sin(tm * 3 + f.Pos.x), 0, 0, 0)); }
            if (s.SpikesLv > 0) { float r = .55f, o = Mathf.Min(1, s.SpikesR / 3); for (int k = 0; k < 7; k++) { var q = hero.Root.rotation * Quaternion.Euler(0, 90 + k * 30, 0); spike.Add(Matrix4x4.TRS(hero.Root.position + Vector3.up * (1 + .16f * (k % 3)) + q * Vector3.forward * r * .5f, q * Quaternion.Euler(80, 0, 0), new Vector3(1, .7f + o, 1))); } }
        }
        static readonly Quaternion Q = Quaternion.identity;
        public void Draw(float dt)
        {
            var cam = rig.Cam.transform; float tm = Time.time;
            for (int i = fx.Count - 1; i >= 0; i--)
            {
                var t = fx[i]; t.Age += dt / t.Life; if (t.Age < 0) { fx[i] = t; continue; } if (t.Age >= 1) { fx[i] = fx[fx.Count - 1]; fx.RemoveAt(fx.Count - 1); continue; } fx[i] = t; Matrix4x4 m; float ease = 1 - (1 - t.Age) * (1 - t.Age), size = t.Size * (1 + t.Grow * ease); Vector3 p = (t.Hand > 0 ? hero.Held(t.Hand) + t.Pos : t.Follow ? hero.Root.position + t.Pos : t.Pos) + t.Move * ease; /* Hand: stays at his fist or muzzle while he runs, see HeroView.Held */ Color c = t.Col.linear; c.a = 0; var par = new Vector4(t.Back ? 1 - t.Age : Mathf.Lerp(t.From, 1, t.Age), t.P1, t.P2, t.P3);
                if (t.Mode == M.Slash || t.Mode == M.Arc) { m = Matrix4x4.TRS(p, Quaternion.Euler(0, t.Yaw + t.Spin * t.Age, t.Roll), new Vector3(size * t.SizeZ, size, size)); c.a = .3f; }
                else if (t.Mode == M.Streak) m = Matrix4x4.TRS(p, Quaternion.Euler(t.Roll, t.Yaw + t.Spin * t.Age, 0), new Vector3(size, size, t.SizeZ));
                else if (t.Mode == M.Beam)
                {
                    if (t.P3 > 1.5f) { Vector3 d = t.To - p; m = Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, d), new Vector3(t.Size, d.magnitude, t.Size)); } else m = Matrix4x4.TRS(p, Q, new Vector3(t.Size, t.SizeZ, t.Size));
                }
                else m = Matrix4x4.TRS(p, Q, Vector3.one * size * (t.Mode == M.Glow ? 1 - t.Age * .5f : 1)); if (t.Mode == M.Glow) c *= 1 - t.Age; b[(int)t.Mode].Add(m, c, par);
            }
            if (s.Phase != Phase.Lost && s.Time > 0) { Color k = Color.Lerp(Pal.Danger, Pal.Yellow, Mathf.Clamp01(s.Hp / s[Stat.MaxHp] * 1.6f)).linear * (s.SafeT > 0 ? 1.5f : .75f); k.a = 1; ring.Add(Matrix4x4.TRS(hero.Ground + Vector3.up * .06f, Quaternion.Euler(0, s.Yaw, 0), Vector3.one * Mathf.Max(.6f, .95f - .13f * s.Air)), k); } // stays on the street under a jump
            if (s.BossIndex >= 0) { Color k = Pal.Danger.linear * 1.1f; k.a = 1; ring.Add(Matrix4x4.TRS(W(s.E[s.BossIndex].Pos, .07f), Quaternion.Euler(0, s.E[s.BossIndex].Yaw, 0), Vector3.one * 2.5f), k); }
            if (warm > 0) Warm(cam);
            foreach (var w in s.Warns)
            {
                Color c = (Pal.Danger * 1.5f).linear; c.a = .35f; float k = w.T / w.Max;
                if (w.Kind == 0) b[1].Add(Matrix4x4.TRS(W(w.Pos, .16f), Q, Vector3.one * w.R), c, new Vector4(k, 0, 0, 0)); else { if (w.Len > 0 && w.T < .06f) Snd("charge_warn", w.Pos, .7f, 1, .25f); float len = w.Len > 0 ? w.Len : s.Chief.chargeSpeed * s.Chief.chargeTime; b[4].Add(Matrix4x4.TRS(W(w.Pos, .17f), Quaternion.LookRotation(new Vector3(w.Dir.x, 0, w.Dir.y)), new Vector3(w.R, 1, len)), c, new Vector4(k, len, 0, 0)); }
            }
            Magic(dt, tm, cam); DrawPark(dt, tm); Places(tm); New(dt, tm); (happen ??= new EventsView(s, hero)).Draw(dt, Say);
            if (storm > 0)
            {
                storm -= dt; float k = Mathf.Clamp01((1.35f - storm) * 3) * Mathf.Clamp01(storm * 5); Vector3 c = W(stormAt, .2f); Funnel(c, stormR * .8f, 6, 2, tm * .6f, .09f * k); Funnel(c, stormR * .36f, 5, 5, tm * .8f, .11f * k);
                for (int i = 0; i < 3; i++) if (Random.value < dt * 40) { float an = Random.value * 6.28f, far = stormR * Random.Range(.3f, .95f); var o = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)); fx.Add(new T { Mode = M.Streak, Pos = c + o * far + Vector3.up * Random.Range(0, 3.5f), Yaw = an * Mathf.Rad2Deg + 95, Spin = 40, Move = new Vector3(o.z, .25f, -o.x) * 5, Size = .1f, SizeZ = Random.Range(2f, 3.6f), Life = .4f, P1 = 2, P2 = an * 9, P3 = 1, Col = Pal.Gale * .7f }); Skirt(c + o * far, 1, Dust(.4f), 4, .9f, .6f); }
            }
            foreach (var g in s.Gems)
            {
                Vector3 p = W(g.Pos, .28f + Mathf.Sin(tm * 3 + g.Pos.x) * .07f + (g.Pulled ? .5f : 0)); if (Vector3.Dot(p - cam.position, cam.forward) < 0 || (p - cam.position).sqrMagnitude > 5000) continue; var r = Quaternion.Euler(0, tm * 120 + g.Pos.y * 50, 0);
                if (g.Kind == 1) { pizza.Add(Matrix4x4.TRS(p, r, Vector3.one * 1.3f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .9f), Glow(Pal.Good, .5f)); } else if (g.Kind == 2) { magnet.Add(Matrix4x4.TRS(p, r, Vector3.one * 1.5f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .9f), Glow(Pal.Danger, .5f)); }
                else if (g.Kind == 3) { coin.Add(Matrix4x4.TRS(p, r, Vector3.one * (g.Xp > 1 ? 1.5f : 1))); if (g.Xp > 1) b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .6f), Glow(Pal.Yellow, .4f)); }
                else (g.Xp >= 20 ? gem3 : g.Xp >= 3 ? gem2 : gem1).Add(Matrix4x4.TRS(p, r, Vector3.one));
            }
            foreach (var q in s.Parcels) { float k = Mathf.Clamp01(q.T / .55f); box.Add(Matrix4x4.TRS(W(q.Pos, q.Dmg > 0 ? q.T * 14 : 0), Quaternion.Euler(0, 20, 0), Vector3.one * (1 + (1 - k) * .35f + Mathf.Sin(tm * 40) * .04f))); b[2].Add(Matrix4x4.TRS(W(q.Pos, .75f), Q, Vector3.one * (.5f + (1 - k))), Glow(Pal.Warm, 1.2f)); }
            int ol = s.SkillLv[1];
            if (ol > 0) { int n = s.OrbitCount; float ar = s.Broad(s[Stat.Area]); for (int k = 0; k < n; k++) { float a = s.OrbitA + k * 360f / n; Vector2 d = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)); Vector3 p = W(s.Pos + d * s.OrbitRadius(ol), 1); moon.Add(Matrix4x4.TRS(p, Quaternion.Euler(18, a + 90 + tm * 300, 0), Vector3.one * .6f * ar)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .9f * ar), Glow(Pal.Moon, .18f)); } }
            if (s.SkillLv[2] > 0) { Vector3 want = hero.Root.position - Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * 1.35f + Vector3.up * (2.15f + Mathf.Sin(tm * 2.6f) * .1f); dronePos = (dronePos - want).sqrMagnitude > 30 ? want : Vector3.Lerp(dronePos, want, 1 - Mathf.Exp(-9 * dt)); drone.Add(Matrix4x4.TRS(dronePos, Quaternion.Euler(Mathf.Sin(tm * 2) * 5, s.Yaw, Mathf.Sin(tm * 3) * 5), Vector3.one * (s.Raids ? 1.6f : s.Rockets ? 1.3f : 1))); }
            foreach (var q in s.Shots)
            {
                float a = Mathf.Atan2(q.Vel.x, q.Vel.y) * Mathf.Rad2Deg; var r = Quaternion.Euler(0, a, 0); Vector3 p = W(q.Pos, .9f);
                switch (q.Kind)
                {
                    case Shot.Wave: wave.Add(Matrix4x4.TRS(p - r * Vector3.forward * q.Radius * .5f, r, new Vector3(q.Radius, 1, q.Radius) * 1.1f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * q.Radius), Glow(Pal.Xp, .2f)); break;
                    case Shot.Moon: (s.Has("x2") ? ember : bigMoon).Add(Matrix4x4.TRS(p, Quaternion.Euler(0, tm * 900, 12), new Vector3(q.Radius, 2, q.Radius) * 1.15f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * q.Radius * 1.2f), Glow(Pal.Moon, .22f)); if (Random.value < .5f) Burst(add, p, 1, Pal.Moon, 1.5f, .2f, .5f); break;
                    case Shot.Ball: ball.Add(Matrix4x4.TRS(p, Quaternion.Euler(tm * 200, tm * 300, 0), Vector3.one * .42f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * (1.5f + .2f * Mathf.Sin(tm * 25))), Glow(Pal.Bolt, .7f)); if (Random.value < .5f) Burst(add, p, 1, Pal.Bolt, 5, .12f, .25f); break;
                    case Shot.FireWave: ember.Add(Matrix4x4.TRS(p - r * Vector3.forward * q.Radius * .5f, r, new Vector3(q.Radius, 2.4f, q.Radius) * 1.15f)); for (int k = -1; k < 2; k++) Fire(W(q.Pos) + r * new Vector3(k * q.Radius * .6f, 0, -.3f * k * k), .75f, 1.7f, k + 3, 1); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * q.Radius * 1.4f), Glow(Pal.Fire, .35f)); Burst(add, p, 1, Pal.Fire, 2, .2f, .5f); break;
                    case Shot.Tornado:
                    {
                        float k = Mathf.Min(1, q.T * 4, q.Life * 3), rr = q.Radius * k; p = W(q.Pos); Funnel(p + Vector3.up * .05f, rr * 1.05f, 3.6f, q.Id % 7, tm, .45f * k / (1 + .06f * Mathf.Max(0, load - 4))); b[2].Add(Matrix4x4.TRS(p + Vector3.up * .5f, Q, Vector3.one * rr), Glow(Pal.Gale, .16f * k));
                        if (Random.value < dt * 22) { float an = Random.value * 6.28f; var o = new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)); solid.Emit(new ParticleSystem.EmitParams { position = p + o * rr * .7f + Vector3.up * .15f, velocity = new Vector3(-o.z, .5f, o.x) * 4 + new Vector3(q.Vel.x, 0, q.Vel.y), startColor = Dust(.45f), startSize = .5f, startLifetime = .45f, rotation = an * 57 }, 1); }
                        break;
                    }
                    case Shot.Saw: saw.Add(Matrix4x4.TRS(W(q.Pos, q.Radius * .8f), r * Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, -tm * 900), Vector3.one * q.Radius * .85f)); if (Random.value < dt * 20) Burst(add, W(q.Pos, .1f), 1, Pal.Yellow, 3, .1f, .25f); break;
                    case Shot.Bullet: b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .5f), Glow(Pal.Xp, 2.2f)); break;
                    case Shot.Rocket: box.Add(Matrix4x4.TRS(W(q.Pos, 1.1f), r * Quaternion.Euler(90, 0, tm * 500), new Vector3(.45f, 1.1f, .45f))); b[2].Add(Matrix4x4.TRS(W(q.Pos, 1.1f) - r * Vector3.forward * .6f, Q, Vector3.one * 1.3f), Glow(Pal.Warm, 1.6f)); if (Random.value < dt * 40) Burst(add, W(q.Pos, 1.1f), 1, Pal.Warm, 1, .2f, .4f); break;
                    case Shot.Scooter: scooter.Add(Matrix4x4.TRS(W(q.Pos, Mathf.Abs(Mathf.Sin(tm * 22)) * .06f), r * Quaternion.Euler(-6, 0, Mathf.Sin(tm * 9) * 6), Vector3.one * Mathf.Min(q.Radius / 1.1f, 1.35f) * Mathf.InverseLerp(2.2f, 4.5f, (p - cam.position).magnitude))); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * 1.8f), Glow(Pal.Blue, .45f)); if (Random.value < .7f) Burst(add, W(q.Pos, .3f), 1, Pal.Yellow, 2, .2f, .5f); break;
                    case Shot.Spit: { float k = Mathf.Clamp01(q.T / .95f); Vector3 c = Vector3.Lerp(W(q.Pos, 1.5f), W(q.To, .1f), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.6f; spits[Look].Add(Matrix4x4.TRS(c, Quaternion.Euler(tm * 300, tm * 200, 0), Vector3.one * .1f)); b[2].Add(Matrix4x4.TRS(c, Q, Vector3.one * .4f), Glow(Goo[Look], .5f)); break; }
                    case Shot.Ring: rock.Add(Matrix4x4.TRS(W(q.Pos, .45f), Quaternion.Euler(tm * 400, a, 0), Vector3.one * .42f)); b[2].Add(Matrix4x4.TRS(W(q.Pos, .45f), Q, Vector3.one * .9f), Glow(Pal.Danger, .8f)); break;
                }
            }
            if (s.QuestStage > 0)
            {
                Vector2 q = s.QuestFrom; Color c = Pal.Violet; b[3].Add(Matrix4x4.TRS(W(q), Q, new Vector3(1.1f, 45, 1.1f)), Glow(c, .8f), new Vector4(0, 0, 0, 0)); b[1].Add(Matrix4x4.TRS(W(q, .15f), Q, Vector3.one * 2.1f), Glow(c, 1), new Vector4(Mathf.Repeat(tm * .7f, 1), 0, 0, 0));
                // the altar with a small moon that turns above it
                altar.Add(Matrix4x4.TRS(W(q), Quaternion.Euler(0, 35, 0), Vector3.one)); float up = 2.7f + Mathf.Sin(tm * 2) * .15f;
                bigMoon.Add(Matrix4x4.TRS(W(q, up), Quaternion.Euler(90, tm * 60, 0), Vector3.one * .8f)); b[2].Add(Matrix4x4.TRS(W(q, up), Q, Vector3.one * 2.6f), Glow(Pal.Moon, .4f));
            }
            ring.Flush(); twister.Flush(); foreach (var x in b) x.Flush(); foreach (var x in solids) x.Flush(); foreach (var x in spits) x.Flush(); FlushPark();
            for (int i = 0; i < nums.Length; i++)
            {
                if (numT[i] <= 0) continue; numT[i] -= dt * 1.7f; var n = nums[i]; if (numT[i] <= 0) { n.gameObject.SetActive(false); continue; } numV[i].y -= dt * 5; n.transform.position += (cam.right * numV[i].x + Vector3.up * numV[i].y) * dt; n.transform.rotation = cam.rotation; float a = 1 - numT[i]; n.transform.localScale = Vector3.one * Mathf.Min(1, (n.transform.position - cam.position).magnitude / 7) * (a < .15f ? Mathf.Lerp(.4f, 1.25f, a / .15f) : Mathf.Lerp(1.25f, .8f, a)); n.alpha = Mathf.Clamp01(numT[i] * 3);
                if (numSum[i] >= 0) { Vector2 off = cam.InverseTransformPoint(n.transform.position) - cam.InverseTransformPoint(hero.Root.position + Vector3.up); float clear = Mathf.InverseLerp(1, 2.4f, off.magnitude); n.alpha *= clear; n.transform.localScale *= Mathf.Lerp(.5f, s.EN > 150 ? .72f : 1, clear); } // damage never covers her, and in a crowd it is smaller
            }
            for (int i = 0; i < 4; i++) { fl[i] -= dt; if (fl[i] <= 0) fp[i].w = 0; else fc[i] *= Mathf.Exp(-6 * dt); } Shader.SetGlobalVectorArray("_FlashPos", fp); Shader.SetGlobalVectorArray("_FlashCol", fc); Shader.SetGlobalVector("_HeroPos", hero.Root.position);
            Trail(dt); stepT -= dt * s.Vel.magnitude / 6; if (stepT < 0 && s.DashT <= 0 && s.Grounded && s.Vel.magnitude > 1) { stepT = .3f; AudioHub.Play(s.Place == 4 ? "moonstep" : s.Icy ? "snowstep" : "step", s.Icy ? .2f : .3f); Burst(solid, W(s.Pos, .05f), 2, Dust(.25f), .8f, .3f, .35f); }
            if (s.EN > 0 && Random.value < dt * .9f) { var e = s.E[Random.Range(0, s.EN)]; Snd(s.Place switch { 2 => "robot_talk", 3 => "clown_laugh", 4 => "radio", _ => "zombie_groan" }, e.Pos, .55f, e.Type == 2 ? .7f : e.Type == 1 ? 1.25f : 1, .5f); }
        }
        // Draw one speck of everything behind the opening fade, so the first real use does not wait for the graphics driver.
        void Warm(Transform cam)
        {
            warm--; Vector3 p = cam.position + cam.forward * 3; var m = Matrix4x4.TRS(p, Q, Vector3.one * .001f); twister.Add(m); foreach (var x in b) x.Add(m); foreach (var x in solids) x.Add(m); crowd.Warm(p);
            foreach (var x in new[] { add, solid }) x.Emit(new ParticleSystem.EmitParams { position = p, startSize = .001f, startLifetime = .05f }, 1); if (warm == 5) Number(s.Pos, "0123456789-+", new Color(0, 0, 0, 0), .01f);
        }
        static Vector4 Glow(Color c, float p) { c = c.linear * p; c.a = 0; return c; }
    }
}

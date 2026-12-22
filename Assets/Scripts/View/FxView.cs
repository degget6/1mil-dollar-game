using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Night
{
    // Turns game events into light, strokes, sparks, numbers and sound.
    public class FxView
    {
        enum M { Slash, Circle, Glow, Beam, Lane, Ring }
        struct T { public M Mode; public Vector3 Pos; public float Yaw, Roll, Size, SizeZ, Age, Life, P1, P2, P3; public Color Col; public Vector3 To; public bool Follow; }
        readonly Sim s; readonly CameraRig rig; readonly HeroView hero; readonly CrowdView crowd; readonly List<T> fx = new List<T>(); readonly Batch[] b = new Batch[6]; readonly Batch ring; readonly Dictionary<Vector2, Vector2> blows = new Dictionary<Vector2, Vector2>(); // last blow of this frame by place, a death happens on the same spot
        readonly Batch gem1, gem2, gem3, box, moon, bigMoon, spit, rock, scooter, drone, pizza, magnet, wave; readonly ParticleSystem add, solid; readonly TextMeshPro[] nums = new TextMeshPro[18]; readonly float[] numT = new float[18], numSum = new float[18]; readonly Vector3[] numV = new Vector3[18]; readonly Vector2[] numP = new Vector2[18]; int numI; float stopWait, load; int warm = 6;
        readonly Vector4[] fp = new Vector4[4], fc = new Vector4[4]; readonly float[] fl = new float[4]; int fi; float stepT, gemPitch, gemT; public float Slow; Vector3 dronePos; int hitsThisFrame;
        public static bool Numbers = true; public System.Action<string, Color> Say; public System.Action Entrance; int combo;

        public FxView(Sim sim, CameraRig r, HeroView h, CrowdView c, Transform parent)
        {
            s = sim; rig = r; hero = h; crowd = c; var a = GameAssets.I; Mesh strip = Shapes.Strip(28), flat = Shapes.Quad(true), quad = Shapes.Quad(false), beam = Shapes.Lane(true), lane = Shapes.Lane(false); var ms = new[] { strip, flat, quad, beam, lane, flat };
            for (int i = 0; i < 6; i++) b[i] = new Batch(ms[i], a.fx[i], "_Col", "_Par"); ring = new Batch(flat, a.fx[7], "_Col", "_Par");
            Batch O(Mesh m, bool sh = true) => new Batch(m, sh ? a.toon : a.toonGlow, null, null, sh);
            gem1 = O(Shapes.Gem("#5ad8ff"), false); gem2 = O(Shapes.Gem("#8f7bff", .2f, .38f), false); gem3 = O(Shapes.Gem("#ffc23a", .27f, .5f), false); box = O(Shapes.ParcelBox()); moon = O(Shapes.Crescent("#ffe9b8"), false); bigMoon = O(Shapes.Crescent("#bfe4ff"), false);
            spit = O(Shapes.Rock("#c6ff5a", 0), false); rock = O(Shapes.Rock("#ff8a4a", 0)); scooter = O(Shapes.Scooter()); drone = O(Shapes.Drone()); pizza = O(Shapes.Pizza()); magnet = O(Shapes.MagnetMesh()); wave = O(Shapes.Crescent("#b8f4ff"), false);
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
        Vector3 W(Vector2 p, float y = 0) => new Vector3(p.x, s.Map.Height(p.x, p.y) + y, p.y);
        void Flash(Vector3 p, float r, Color c, float power, float life) { int i = fi = (fi + 1) % 4; fp[i] = new Vector4(p.x, p.y + 1, p.z, r); fc[i] = (Vector4)(c.linear * power); fl[i] = life; }
        void Number(Vector2 p, string t, Color c, float size, float y = 1.9f)
        {
            int i = numI = (numI + 1) % nums.Length; var n = nums[i]; n.text = t; n.color = c; n.fontSize = size; n.transform.position = W(p, y) + Random.insideUnitSphere * .25f; numV[i] = new Vector3(Random.Range(-.8f, .8f), 2.6f, 0); numT[i] = 1; numSum[i] = -1; numP[i] = p; n.gameObject.SetActive(true);
        }
        // Blows that land close to each other within a moment become one growing number.
        void DamageNumber(Vector2 p, float v, bool crit, float y)
        {
            for (int i = 0; i < nums.Length; i++) if (numT[i] > .62f && numSum[i] >= 0 && (numP[i] - p).sqrMagnitude < 2.2f) { numSum[i] += v; nums[i].text = Mathf.Max(1, Mathf.RoundToInt(numSum[i])).ToString(); if (crit) { nums[i].color = Pal.Yellow; nums[i].fontSize = 4; } return; }
            if (!crit && numT[(numI + 1) % nums.Length] > .45f) return; // all busy: a small number is not worth covering the fight
            Number(p, Mathf.Max(1, Mathf.RoundToInt(v)).ToString(), crit ? Pal.Yellow : Pal.Cream, crit ? 4 : 2.6f, y); numSum[numI] = v;
        }
        // A short freeze when a blow lands. Never twice in a row, or fast swords would stutter.
        void Stop(float t) { if (stopWait > 0 && t < .06f) return; stopWait = .32f; Slow = Mathf.Max(Slow, t); }
        void Snd(string n, Vector2 p, float v = 1, float pitch = 1, float gap = .05f) => AudioHub.At(n, p, s, rig.Cam, v, pitch, .07f, gap);

        public void Consume()
        {
            hitsThisFrame = 0; blows.Clear(); stopWait -= Time.unscaledDeltaTime; load = Mathf.Lerp(load, fx.Count, .2f); float calm = 1 / (1 + .07f * Mathf.Max(0, load - 4)); int swingHits = 0;
            foreach (var e in s.Events)
            {
                hero.On(e); Vector3 at = W(e.A, 1);
                switch (e.Kind)
                {
                    case Ev.Swing:
                    {
                        Color c = e.N == 3 ? Pal.Xp : e.N == 2 ? Pal.Yellow : Pal.Moon; if (s.RushT > 0) c = Color.Lerp(c, Pal.Xp, .5f); combo = e.N;
                        // 1: flat cut from the right. 2: rising cut from the left. 3: overhead blow plus the wide sweep that shows its reach. 4: full circle
                        fx.Add(new T { Mode = M.Slash, Follow = true, Pos = Vector3.up * (e.N == 1 ? 1.1f : e.N == 2 ? .55f : 1), Yaw = e.V, Size = e.B.y * 1.08f, SizeZ = e.N == 0 ? -1 : 1, Roll = e.N == 0 ? 5 : e.N == 1 ? 24 : 0, Life = e.N >= 2 ? .3f : .22f, P1 = e.B.x + 15, P2 = Random.value * 9, P3 = e.N == 2 ? .72f : e.N == 1 ? .5f : .42f, Col = c * (e.N == 2 ? .7f : 1) });
                        if (e.N == 2) fx.Add(new T { Mode = M.Slash, Follow = true, Pos = Vector3.up * 1.1f, Yaw = e.V, Size = e.B.y * 1.05f, SizeZ = -1, Roll = 80, Life = .26f, P1 = 210, P2 = Random.value * 9, P3 = .5f, Col = c * 1.15f });
                        if (s.Has("t2") && e.N < 3) fx.Add(new T { Mode = M.Slash, Follow = true, Pos = Vector3.up * .9f, Yaw = e.V + 180, Size = e.B.y, SizeZ = 1, Life = .24f, P1 = 360 - e.B.x, P2 = Random.value * 9, P3 = .5f, Col = Pal.Blue * .9f });
                        AudioHub.Play("swing", e.N >= 2 ? .75f : .55f, e.N >= 2 ? .85f : 1); break;
                    }
                    case Ev.Hit: case Ev.Crit:
                    {
                        blows[e.A] = blows.TryGetValue(e.A, out var old) ? old + e.B : e.B; bool cr = e.Kind == Ev.Crit; if (Numbers) DamageNumber(e.A, e.V, cr, e.N == 2 ? 2.8f : e.N == 4 ? 4 : 1.9f); if (e.B.sqrMagnitude > 9) swingHits++; if (hitsThisFrame++ > (load > 8 ? 3 : 6)) break; var d = new Vector3(e.B.x, 0, e.B.y).normalized;
                        Burst(add, at, cr ? 6 : 3, cr ? Pal.Yellow : Pal.Glow, 5, cr ? .12f : .09f, .25f, d, .3f); if (cr && load < 9) fx.Add(new T { Mode = M.Glow, Pos = at, Size = .9f, Life = .1f, Col = Pal.Warm * calm });
                        Snd(cr ? "crit" : "hit", e.A, cr ? .6f : .45f, 1, .035f); break;
                    }
                    case Ev.Kill:
                        blows.TryGetValue(e.A, out var blow); crowd.Died(e, blow); Burst(solid, at, load > 8 ? 2 : 4, Pal.Hex("#7fa06a", .7f), 1.6f, .45f, .45f); Burst(add, at, load > 8 ? 3 : 6, Pal.Glow, 4, .1f, .35f, new Vector3(blow.x, 0, blow.y) * .12f); if (Random.value < .35f || e.N == 2) Snd("zombie_death", e.A, .5f, e.N == 2 ? .7f : 1, .09f);
                        if (e.N == 2 || e.B.y > 0) { rig.Hit(.4f); Stop(.07f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .1f), Size = 3, Life = .45f, Col = Pal.Warm }); } break;
                    case Ev.PlayerHurt: rig.Hit(.55f); Stop(.06f); AudioHub.Play("player_hurt", .9f); Burst(add, W(s.Pos, 1.2f), 10, Pal.Danger, 5, .18f, .35f); if (Numbers) Number(s.Pos, "-" + Mathf.CeilToInt(e.V), Pal.Danger, 6); break;
                    case Ev.Dash: rig.Kick = 1; AudioHub.Play("dash", .8f); Burst(solid, W(s.Pos, .2f), 12, Pal.Hex("#8a84b8", .5f), 2.2f, .55f, .5f, -new Vector3(e.B.x, 0, e.B.y), .1f); fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .08f), Size = 1.8f, Life = .3f, Col = Pal.Blue }); { var d = new Vector3(e.B.x, 0, e.B.y); var sd = new Vector3(e.B.y, 0, -e.B.x); for (int k = -1; k < 2; k++) { var from = W(s.Pos, 1.05f + k * .45f) + sd * k * .22f; fx.Add(new T { Mode = M.Beam, Pos = from + d * (s.B.hero.dashSpeed * s.B.hero.dashTime), To = from, Size = .13f, Life = .34f, P1 = 2, P2 = 1, P3 = 3, Col = Pal.Xp * .8f }); } } break;
                    case Ev.NoStamina: AudioHub.Play("stamina_empty", .6f, 1, .02f, .3f); break;
                    case Ev.Gem: if (gemT < Time.time) gemPitch = 0; gemT = Time.time + .5f; gemPitch = Mathf.Min(gemPitch + 1, 10); AudioHub.Play("xp", .32f, 1 + gemPitch * .045f, .01f, .035f); if (Random.value < .5f) Burst(add, W(s.Pos, 1), 2, Pal.Xp, 2, .1f, .3f); break;
                    case Ev.Heal: AudioHub.Play("heal", .8f); Burst(add, W(s.Pos, .6f), 16, Pal.Good, 2.4f, .16f, .7f, Vector3.up); Number(s.Pos, "+" + (int)e.V, Pal.Good, 6); break;
                    case Ev.Magnet: AudioHub.Play("pickup_big", .8f); Flash(at, 14, Pal.Xp, 1.5f, .4f); break;
                    case Ev.Level: AudioHub.Play("level_up", .8f, 1, 0); Flash(at, 11, Pal.Yellow, 2, .6f); fx.Add(new T { Mode = M.Ring, Pos = W(s.Pos, .1f), Size = 6, Life = .7f, Col = Pal.Yellow * 1.4f }); Burst(add, at, 26, Pal.Yellow, 5, .13f, .6f, Vector3.up); break;
                    case Ev.Node: AudioHub.Play("forge", .9f, 1, 0); Flash(at, 10, Pal.Xp, 2, .5f); Burst(add, at, 22, Pal.Xp, 5, .13f, .6f, Vector3.up); break;
                    case Ev.ParcelDrop: AudioHub.Play("parcel_drop", .6f); break;
                    case Ev.Explosion: Snd("explosion", e.A, .85f); rig.Hit(.42f); Flash(at, e.V * 2.2f, Pal.Warm, 1.8f * calm, .25f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.25f, Life = .42f, Col = Pal.Warm * 1.2f * calm }); fx.Add(new T { Mode = M.Glow, Pos = at, Size = e.V * .8f, Life = .12f, Col = Pal.Yellow * calm }); Burst(add, at, load > 8 ? 10 : 18, Pal.Yellow, 8, .15f, .32f); Burst(solid, at, 14, Pal.Hex("#4a2c5e", .75f), 3, 1.2f, .8f); break;
                    case Ev.Bolt:
                        if (e.V > 0) { fx.Add(new T { Mode = M.Beam, Pos = W(e.A), Size = .7f, SizeZ = 16, Life = .18f, P1 = 14, P2 = Random.value * 50, P3 = 1, Col = Pal.Blue * 1.5f * calm }); Snd("lightning", e.A, .6f); Flash(at, 6, Pal.Blue, 1.5f * calm, .12f); }
                        else { fx.Add(new T { Mode = M.Beam, Pos = at, To = W(e.B, 1), Size = .32f, Life = .24f, P1 = 5, P2 = Random.value * 50, P3 = 2, Col = Pal.Blue * 1.4f * calm }); Burst(add, W(e.B, 1), 5, Pal.Blue, 5, .15f, .3f); } break;
                    case Ev.Wave: AudioHub.Play("wave", .5f); break;
                    case Ev.MoonSlash: AudioHub.Play("moon_slash", .7f); Flash(at, 7, Pal.Moon, calm, .25f); break;
                    case Ev.Shot: AudioHub.Play("zap", .28f, 1, .08f, .06f); break;
                    case Ev.Scooter: AudioHub.Play("scooter", .55f); break;
                    case Ev.OrbitHit: Snd("orbit_hit", e.A, .25f, 1, .07f); break;
                    case Ev.Spit: Snd("spit", e.A, .5f); break;
                    case Ev.Splash: Snd("spit", e.A, .4f, .7f); Burst(solid, W(e.A, .2f), 9, Pal.Hex("#c6ff5a", .8f), 2.5f, .5f, .45f); Burst(add, W(e.A, .2f), 6, Pal.Glow, 4, .15f, .4f); break;
                    case Ev.SlamWarn: case Ev.ChargeWarn: AudioHub.Play("boss_warn", .7f); break;
                    case Ev.Slam: Snd("boss_slam", e.A, 1); rig.Hit(.85f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.4f, Life = .6f, Col = Pal.Danger * 1.8f }); Burst(solid, W(e.A, .2f), 30, Pal.Hex("#5b4f78", .8f), 6, 1.3f, .9f); Flash(at, 12, Pal.Danger, 2, .3f); break;
                    case Ev.Thud: Snd("boss_slam", e.A, .45f, 1.35f); rig.Hit(.2f); fx.Add(new T { Mode = M.Ring, Pos = W(e.A, .12f), Size = e.V * 1.3f, Life = .35f, Col = Pal.Danger * 1.2f }); Burst(solid, W(e.A, .1f), 8, Pal.Hex("#5b4f78", .7f), 3, .6f, .5f); break;
                    case Ev.Ring: AudioHub.Play("explosion", .5f, .7f); break;
                    case Ev.Roar: Snd("boss_roar", e.A, .9f); rig.Hit(.5f); break;
                    case Ev.Horde: AudioHub.Play("boss_warn", .8f, .8f); AudioHub.Play("brute_roar", .5f); Say?.Invoke("Орда йде!", Pal.Danger); break;
                    case Ev.Champion: AudioHub.Play("brute_roar", .9f); Say?.Invoke("Великий громило! У нього вузол меча", Pal.Yellow); break;
                    case Ev.BossIn: AudioHub.Play("boss_roar", 1); AudioHub.Song("music_boss"); rig.Hit(.7f); Entrance?.Invoke(); break;
                    case Ev.QuestStart: AudioHub.Play("quest_start", .7f); break;
                    case Ev.QuestPick: AudioHub.Play("pickup_big", .8f); break;
                    case Ev.QuestDone: AudioHub.Play("quest_done", .9f); Burst(add, at, 40, Pal.Yellow, 7, .2f, 1, Vector3.up); Say?.Invoke("Доставлено! Бонусна картка", Pal.Good); break;
                    case Ev.QuestFail: AudioHub.Play("ui_back", .7f); Say?.Invoke("Замовлення скасовано", Pal.Dim); break;
                }
            }
            if (swingHits > 0) { Stop(combo >= 2 ? .055f : .028f); rig.Hit(combo >= 2 ? .24f : .1f); if (combo == 2) { Vector2 f = s.Pos + new Vector2(Mathf.Sin(s.SwingYaw * Mathf.Deg2Rad), Mathf.Cos(s.SwingYaw * Mathf.Deg2Rad)) * 1.7f; fx.Add(new T { Mode = M.Ring, Pos = W(f, .1f), Size = 1.9f, Life = .32f, Col = Pal.Warm * calm }); Burst(solid, W(f, .1f), 7, Pal.Hex("#8a84b8", .5f), 3, .4f, .4f); } }
            s.Events.Clear();
        }

        static readonly Quaternion Q = Quaternion.identity;
        public void Draw(float dt)
        {
            var cam = rig.Cam.transform; float tm = Time.time;
            for (int i = fx.Count - 1; i >= 0; i--)
            {
                var t = fx[i]; t.Age += dt / t.Life; if (t.Age >= 1) { fx[i] = fx[fx.Count - 1]; fx.RemoveAt(fx.Count - 1); continue; } fx[i] = t; Matrix4x4 m; Vector3 p = t.Follow ? hero.Root.position + t.Pos : t.Pos; Color c = t.Col.linear; c.a = 0; var par = new Vector4(t.Age, t.P1, t.P2, t.P3);
                if (t.Mode == M.Slash) { m = Matrix4x4.TRS(p, Quaternion.Euler(0, t.Yaw, t.Roll), new Vector3(t.Size * t.SizeZ, t.Size, t.Size)); c.a = .3f; }
                else if (t.Mode == M.Beam)
                {
                    if (t.P3 > 1.5f) { Vector3 d = t.To - t.Pos; m = Matrix4x4.TRS(t.Pos, Quaternion.FromToRotation(Vector3.up, d), new Vector3(t.Size, d.magnitude, t.Size)); } else m = Matrix4x4.TRS(p, Q, new Vector3(t.Size, t.SizeZ, t.Size));
                }
                else m = Matrix4x4.TRS(p, Q, Vector3.one * t.Size * (t.Mode == M.Glow ? 1 - t.Age * .5f : 1)); if (t.Mode == M.Glow) c *= 1 - t.Age; b[(int)t.Mode].Add(m, c, par);
            }
            if (s.Phase != Phase.Lost && s.Time > 0) { Color k = Color.Lerp(Pal.Danger, Pal.Yellow, Mathf.Clamp01(s.Hp / s[Stat.MaxHp] * 1.6f)).linear * (s.SafeT > 0 ? 1.5f : .75f); k.a = 1; ring.Add(Matrix4x4.TRS(hero.Root.position + Vector3.up * .06f, Quaternion.Euler(0, s.Yaw, 0), Vector3.one * .95f), k); }
            if (s.BossIndex >= 0) { Color k = Pal.Danger.linear * 1.1f; k.a = 1; ring.Add(Matrix4x4.TRS(W(s.E[s.BossIndex].Pos, .07f), Quaternion.Euler(0, s.E[s.BossIndex].Yaw, 0), Vector3.one * 2.5f), k); }
            if (warm > 0) Warm(cam);
            foreach (var w in s.Warns)
            {
                Color c = (Pal.Danger * 1.5f).linear; c.a = .35f; float k = w.T / w.Max;
                if (w.Kind == 0) b[1].Add(Matrix4x4.TRS(W(w.Pos, .16f), Q, Vector3.one * w.R), c, new Vector4(k, 0, 0, 0)); else { float len = s.B.boss.chargeSpeed * s.B.boss.chargeTime; b[4].Add(Matrix4x4.TRS(W(w.Pos, .17f), Quaternion.LookRotation(new Vector3(w.Dir.x, 0, w.Dir.y)), new Vector3(w.R, 1, len)), c, new Vector4(k, len, 0, 0)); }
            }
            foreach (var g in s.Gems)
            {
                Vector3 p = W(g.Pos, .28f + Mathf.Sin(tm * 3 + g.Pos.x) * .07f + (g.Pulled ? .5f : 0)); if (Vector3.Dot(p - cam.position, cam.forward) < 0 || (p - cam.position).sqrMagnitude > 5000) continue; var r = Quaternion.Euler(0, tm * 120 + g.Pos.y * 50, 0);
                if (g.Kind == 1) { pizza.Add(Matrix4x4.TRS(p, r, Vector3.one * 1.3f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .9f), Glow(Pal.Good, .5f)); } else if (g.Kind == 2) { magnet.Add(Matrix4x4.TRS(p, r, Vector3.one * 1.5f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .9f), Glow(Pal.Danger, .5f)); }
                else (g.Xp >= 20 ? gem3 : g.Xp >= 3 ? gem2 : gem1).Add(Matrix4x4.TRS(p, r, Vector3.one));
            }
            foreach (var q in s.Parcels) { float k = Mathf.Clamp01(q.T / .55f); box.Add(Matrix4x4.TRS(W(q.Pos), Quaternion.Euler(0, 20, 0), Vector3.one * (1 + (1 - k) * .35f + Mathf.Sin(tm * 40) * .04f))); b[2].Add(Matrix4x4.TRS(W(q.Pos, .75f), Q, Vector3.one * (.5f + (1 - k))), Glow(Pal.Warm, 1.2f)); }
            int ol = s.SkillLv[1];
            if (ol > 0) { int n = s.B.skills[1].count[ol - 1]; float ar = s[Stat.Area]; for (int k = 0; k < n; k++) { float a = s.OrbitA + k * 360f / n; Vector2 d = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)); Vector3 p = W(s.Pos + d * s.OrbitRadius(ol), 1); moon.Add(Matrix4x4.TRS(p, Quaternion.Euler(18, a + 90 + tm * 300, 0), Vector3.one * .6f * ar)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .9f * ar), Glow(Pal.Moon, .18f)); } }
            if (s.SkillLv[2] > 0) { Vector3 want = hero.Root.position - Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized * 1.35f + Vector3.up * (2.15f + Mathf.Sin(tm * 2.6f) * .1f); dronePos = (dronePos - want).sqrMagnitude > 30 ? want : Vector3.Lerp(dronePos, want, 1 - Mathf.Exp(-9 * dt)); drone.Add(Matrix4x4.TRS(dronePos, Quaternion.Euler(Mathf.Sin(tm * 2) * 5, s.Yaw, Mathf.Sin(tm * 3) * 5), Vector3.one)); }
            foreach (var q in s.Shots)
            {
                float a = Mathf.Atan2(q.Vel.x, q.Vel.y) * Mathf.Rad2Deg; var r = Quaternion.Euler(0, a, 0); Vector3 p = W(q.Pos, .9f);
                switch (q.Kind)
                {
                    case Shot.Wave: wave.Add(Matrix4x4.TRS(p - r * Vector3.forward * q.Radius * .5f, r, new Vector3(q.Radius, 1, q.Radius) * 1.1f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * q.Radius), Glow(Pal.Xp, .2f)); break;
                    case Shot.Moon: bigMoon.Add(Matrix4x4.TRS(p - r * Vector3.forward * q.Radius * .4f, r * Quaternion.Euler(0, 0, 12), new Vector3(q.Radius, 2, q.Radius) * 1.15f)); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * q.Radius * 1.2f), Glow(Pal.Moon, .22f)); if (Random.value < .5f) Burst(add, p, 1, Pal.Moon, 1.5f, .2f, .5f); break;
                    case Shot.Bullet: b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * .5f), Glow(Pal.Xp, 2.2f)); break;
                    case Shot.Scooter: scooter.Add(Matrix4x4.TRS(W(q.Pos, Mathf.Abs(Mathf.Sin(tm * 22)) * .06f), r * Quaternion.Euler(-6, 0, Mathf.Sin(tm * 9) * 6), Vector3.one * Mathf.Min(q.Radius / 1.1f, 1.35f) * Mathf.InverseLerp(2.2f, 4.5f, (p - cam.position).magnitude))); b[2].Add(Matrix4x4.TRS(p, Q, Vector3.one * 1.8f), Glow(Pal.Blue, .45f)); if (Random.value < .7f) Burst(add, W(q.Pos, .3f), 1, Pal.Yellow, 2, .2f, .5f); break;
                    case Shot.Spit: { float k = Mathf.Clamp01(q.T / .95f); Vector3 c = Vector3.Lerp(W(q.Pos, 1.5f), W(q.To, .1f), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.6f; spit.Add(Matrix4x4.TRS(c, Quaternion.Euler(tm * 300, tm * 200, 0), Vector3.one * .1f)); b[2].Add(Matrix4x4.TRS(c, Q, Vector3.one * .4f), Glow(Pal.Glow, .5f)); break; }
                    case Shot.Ring: rock.Add(Matrix4x4.TRS(W(q.Pos, .45f), Quaternion.Euler(tm * 400, a, 0), Vector3.one * .42f)); b[2].Add(Matrix4x4.TRS(W(q.Pos, .45f), Q, Vector3.one * .9f), Glow(Pal.Danger, .8f)); break;
                }
            }
            if (s.QuestStage > 0)
            {
                Vector2 q = s.QuestStage == 1 ? s.QuestFrom : s.QuestTo; Color c = s.QuestStage == 1 ? Pal.Yellow : Pal.Good; b[3].Add(Matrix4x4.TRS(W(q), Q, new Vector3(1.1f, 45, 1.1f)), Glow(c, .8f), new Vector4(0, 0, 0, 0)); b[1].Add(Matrix4x4.TRS(W(q, .15f), Q, Vector3.one * 2.1f), Glow(c, 1), new Vector4(Mathf.Repeat(tm * .7f, 1), 0, 0, 0));
                if (s.QuestStage == 1) box.Add(Matrix4x4.TRS(W(q, .4f + Mathf.Sin(tm * 2.5f) * .15f), Quaternion.Euler(0, tm * 60, 0), Vector3.one * 1.5f)); else box.Add(Matrix4x4.TRS(hero.Root.position + Vector3.up * 2.25f, Quaternion.Euler(0, tm * 60, 0), Vector3.one * .6f));
            }
            ring.Flush(); foreach (var x in b) x.Flush(); foreach (var x in new[] { gem1, gem2, gem3, box, moon, bigMoon, spit, rock, scooter, drone, pizza, magnet, wave }) x.Flush();
            for (int i = 0; i < nums.Length; i++)
            {
                if (numT[i] <= 0) continue; numT[i] -= dt * 1.7f; var n = nums[i]; if (numT[i] <= 0) { n.gameObject.SetActive(false); continue; } numV[i].y -= dt * 5; n.transform.position += (cam.right * numV[i].x + Vector3.up * numV[i].y) * dt; n.transform.rotation = cam.rotation; float a = 1 - numT[i]; n.transform.localScale = Vector3.one * Mathf.Min(1, (n.transform.position - cam.position).magnitude / 7) * (a < .15f ? Mathf.Lerp(.4f, 1.25f, a / .15f) : Mathf.Lerp(1.25f, .8f, a)); n.alpha = Mathf.Clamp01(numT[i] * 3);
            }
            for (int i = 0; i < 4; i++) { fl[i] -= dt; if (fl[i] <= 0) fp[i].w = 0; else fc[i] *= Mathf.Exp(-6 * dt); } Shader.SetGlobalVectorArray("_FlashPos", fp); Shader.SetGlobalVectorArray("_FlashCol", fc); Shader.SetGlobalVector("_HeroPos", hero.Root.position);
            stepT -= dt * s.Vel.magnitude / 6; if (stepT < 0 && s.DashT <= 0 && s.Vel.magnitude > 1) { stepT = .3f; AudioHub.Play("step", .3f); Burst(solid, W(s.Pos, .05f), 2, Pal.Hex("#8a84b8", .25f), .8f, .3f, .35f); }
            if (s.EN > 0 && Random.value < dt * .9f) { var e = s.E[Random.Range(0, s.EN)]; Snd("zombie_groan", e.Pos, .55f, e.Type == 2 ? .7f : e.Type == 1 ? 1.25f : 1, .5f); }
        }
        // Draw one speck of everything behind the opening fade, so the first real use does not wait for the graphics driver.
        void Warm(Transform cam)
        {
            warm--; Vector3 p = cam.position + cam.forward * 3; var m = Matrix4x4.TRS(p, Q, Vector3.one * .001f); foreach (var x in b) x.Add(m); foreach (var x in new[] { gem1, gem2, gem3, box, moon, bigMoon, spit, rock, scooter, drone, pizza, magnet, wave }) x.Add(m); crowd.Warm(p);
            foreach (var x in new[] { add, solid }) x.Emit(new ParticleSystem.EmitParams { position = p, startSize = .001f, startLifetime = .05f }, 1); if (warm == 5) Number(s.Pos, "0123456789-+", new Color(0, 0, 0, 0), .01f);
        }
        static Vector4 Glow(Color c, float p) { c = c.linear * p; c.a = 0; return c; }
    }
}

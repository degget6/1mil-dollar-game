using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Night
{
    // Owner of a run: input, clock, screens. The rules are in Sim, the picture is in the *View classes.
    public class Game : MonoBehaviour
    {
        public enum St { Title, Play, Paused, Grid }
        public Camera Cam; public St State; public Sim Sim; public CameraRig Rig; public Hud Hud; public Texture2D MapTexture; public float EndAge; public bool Leaving; public bool Testing => probe != null;
        HeroView hero; CrowdView crowd; FxView fx; static bool skipTitle; float leaveT; bool leaveSkip; Probe probe;

        Vector2 spawn; static readonly Vector2 MenuSpot = new Vector2(-3, 52); const float MoonYaw = 0; // the city generator puts the moon at the end of the north avenue
        void Awake()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; CameraRig.Sens = PlayerPrefs.GetFloat("sens", 1); AudioHub.Boot();
            var bytes = Resources.Load<TextAsset>("citymap"); var map = bytes ? CityMap.Load(bytes.bytes) : TestMap.Make(); probe = Probe.Make(); var bal = Balance.Load();
            Sim = new Sim(bal, map, probe != null ? probe.Seed : Environment.TickCount); if (!Cam) Cam = Camera.main; Rig = new CameraRig(Cam, Sim); hero = new HeroView(Sim); crowd = new CrowdView(Sim); fx = new FxView(Sim, Rig, hero, crowd, transform); MapTexture = DrawMap(map);
            if (!UnityEngine.EventSystems.EventSystem.current) new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            Hud = new Hud(this, Cam); fx.Say = Hud.Say; fx.Entrance = () => { Rig.StartIntro(); Hud.Entrance(); }; Rig.Yaw = Sim.Yaw; State = St.Title; spawn = Sim.Pos; if (skipTitle || (probe != null && !probe.StayOnTitle)) Begin(); else AudioHub.Song("music_menu"); SetScale(); probe?.Start(this);
        }
        static Texture2D DrawMap(CityMap m)
        {
            var t = new Texture2D(m.W, m.H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[m.W * m.H]; Color32 road = Pal.Hex("#5a5488"), walk = Pal.Hex("#77709f"), wall = Pal.Hex("#241f3a"), low = Pal.Hex("#3d3560");
            for (int i = 0; i < px.Length; i++) { byte f = m.Flags[i]; px[i] = (f & CityMap.Tall) != 0 ? wall : (f & CityMap.Blocked) != 0 ? low : (f & CityMap.Raised) != 0 ? walk : road; } t.SetPixels32(px); t.Apply(); return t;
        }
        public void Begin() { if (State != St.Title) return; State = St.Play; Sim.Pos = spawn; Rig.Yaw = MoonYaw; Sim.Yaw = MoonYaw; Sim.Face = new Vector2(Mathf.Sin(MoonYaw * Mathf.Deg2Rad), Mathf.Cos(MoonYaw * Mathf.Deg2Rad)); AudioHub.Song("music_run"); }
        public void Pause(bool on) { if (State == St.Title || EndAge > 0) return; State = on ? St.Paused : St.Play; }
        public void Restart(bool play) { if (Leaving) return; Leaving = true; leaveSkip = play; leaveT = .4f; }
        public void Quit() => Application.Quit();
        // One line per run in a local file: what a real player died from and how smooth it was. Nothing leaves the computer.
        float played, worst; int ticks, bumps;
        public static string JournalPath => System.IO.Path.Combine(Application.persistentDataPath, "runs.txt");
        void OnDestroy()
        {
            if (State == St.Title || Sim == null || ticks < 60) return; var inv = System.Globalization.CultureInfo.InvariantCulture; var hurt = ""; for (int i = 0; i < Sim.HurtBy.Length; i++) if (Sim.HurtBy[i] > 0) hurt += " " + HurtNames[i] + "=" + Sim.HurtBy[i].ToString("0", inv);
            string line = string.Format(inv, "{0:yyyy-MM-dd HH:mm} {1} time={2:0}s level={3} kills={4} deliveries={5} hp={6:0} | hurt{7} last={8} | frame avg={9:0.0}ms worst={10:0}ms over50ms={11} {12}x{13}\n", DateTime.Now, Sim.Phase, Sim.Time, Sim.Level, Sim.Kills, Sim.Deliveries, Sim.Hp, hurt, Sim.LastHurt < 0 ? "-" : HurtNames[Sim.LastHurt], played / ticks, worst, bumps, UnityEngine.Screen.width, UnityEngine.Screen.height);
            try { System.IO.File.AppendAllText(probe != null ? probe.Journal : JournalPath, line); } catch (Exception e) { Debug.LogWarning("run journal: " + e.Message); }
        }
        static readonly string[] HurtNames = { "walker", "runner", "brute", "spitter", "slam", "spit", "ring", "charge" };
        void OnApplicationFocus(bool f) { if (!f && probe == null && State == St.Play && Sim.Phase == Phase.Running) Pause(true); }

        void Update()
        {
            float real = Mathf.Min(Time.unscaledDeltaTime, .1f); if (Leaving) { leaveT -= real; if (leaveT <= 0) { skipTitle = leaveSkip; Time.timeScale = 1; SceneManager.LoadScene(0); return; } }
            if (probe != null && probe.Keys) probe.Press(real); Keys(); if (Rig.IntroT > 0 && Rig.IntroT < CameraRig.IntroLength - .4f && skip) Rig.IntroT = .001f; bool cine = Rig.IntroT > 0, run = State == St.Play && Sim.Phase == Phase.Running && !cine, over = Sim.Phase == Phase.Won || Sim.Phase == Phase.Lost; float speed = over ? (EndAge < 1.2f ? .35f : 1) : fx.Slow > 0 ? .12f : 1; fx.Slow -= real; Time.timeScale = run || ((over || cine) && State == St.Play) || State == St.Title ? speed : 0; crowd.Entrance = cine ? Mathf.Max(.001f, Rig.IntroT / CameraRig.IntroLength) : 0; crowd.EntranceYaw = Rig.IntroYaw; float dt = real * Time.timeScale;
            AudioHub.Duck = run || over ? 1 : .45f;
            if (run) { float ms = Time.unscaledDeltaTime * 1000; played += ms; ticks++; worst = Mathf.Max(worst, ms); if (ms > 50) bumps++; }
            if (run)
            {
                if (probe != null && !probe.Keys) { probe.Drive(real, dt); }
                else { var mv = Move(); int steps = Mathf.CeilToInt(dt / .034f); for (int i = 0; i < steps; i++) { Sim.Tick(dt / steps, new Input2 { Move = mv, Dash = dash && i == 0, Sprint = sprint }); } }
            }
            else if (probe != null && !probe.Keys) probe.Choices(real);
            if (over) { if (EndAge == 0) { AudioHub.Song("music_menu"); AudioHub.Play(Sim.Phase == Phase.Won ? "win" : "lose", .9f, 1, 0); } EndAge += real; }
            fx.Consume(); hero.Update(dt);
            if (State == St.Title) { Sim.Yaw = MoonYaw + 182; Sim.Pos = MenuSpot; } else if (over && EndAge > .5f) Rig.Yaw += real * 14;
            bool free = State != St.Play || (Sim.Phase != Phase.Running && !(over && EndAge < 1.9f)); if (probe == null) { Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free; }
        }
        void LateUpdate() { float real = Mathf.Min(Time.unscaledDeltaTime, .1f); if (State == St.Title) Rig.Portrait(Time.unscaledTime, MoonYaw); else Rig.Update(State == St.Play ? real : 0); float dt = real * Time.timeScale; crowd.Draw(dt, Cam); fx.Draw(dt); Hud.Update(real); if (probe == null || !probe.Measuring) Resolution(Time.unscaledDeltaTime); probe?.Frame(this, crowd.Drawn); }

        // Keeps the picture smooth on a Retina screen: at most 1200 lines inside, fewer while frames are slow. The interface stays sharp.
        float slow, scaleAge, scale = 1; readonly FrameTiming[] ft = new FrameTiming[1];
        void Resolution(float real)
        {
            FrameTimingManager.CaptureFrameTimings(); float ms = real * 1000; if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && QualitySettings.vSyncCount > 0) ms = Mathf.Max((float)ft[0].cpuMainThreadFrameTime, (float)(ft[0].cpuFrameTime - ft[0].cpuMainThreadPresentWaitTime));
            slow = Mathf.Lerp(slow, Mathf.Max(ms, QualitySettings.vSyncCount > 0 && real > .0195f ? real * 1000 : 0), .03f); if ((scaleAge += real) < 2) return;
            if (slow > 17.5f && scale > .7f) scale -= .1f; else if (slow < 11 && scale < 1) scale += .1f; else return; scaleAge = 0; SetScale();
        }
        void SetScale() { var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset; if (rp) rp.renderScale = Mathf.Min(1, 1200f / Cam.pixelHeight) * scale; }

        bool dash, sprint, skip;
        void Keys()
        {
            var k = Keyboard.current; var m = Mouse.current; var p = Gamepad.current; dash = skip = false; bool playing = State == St.Play && Sim.Phase == Phase.Running;
            if (k != null)
            {
                skip |= k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
                if (k.escapeKey.wasPressedThisFrame) { if (State == St.Grid) State = St.Play; else if (State == St.Paused) Pause(false); else if (playing) Pause(true); } if (k.tabKey.wasPressedThisFrame) { if (State == St.Grid) State = St.Play; else if (playing) State = St.Grid; }
                if (playing) dash |= k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame; sprint = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                if (Sim.Phase == Phase.Cards && State == St.Play) { if (k.digit1Key.wasPressedThisFrame) Hud.Pick(0); if (k.digit2Key.wasPressedThisFrame) Hud.Pick(1); if (k.digit3Key.wasPressedThisFrame) Hud.Pick(2); if (k.rKey.wasPressedThisFrame) Hud.Reroll(); }
                if (Hud.Open("end") && k.enterKey.wasPressedThisFrame) Restart(true); if (State == St.Title && k.enterKey.wasPressedThisFrame) Begin();
            }
            if (m != null && playing) { dash |= m.rightButton.wasPressedThisFrame; if (probe == null) Rig.Look(m.delta.ReadValue() * .075f); }
            if (p != null)
            {
                skip |= p.buttonSouth.wasPressedThisFrame;
                if (playing) { dash |= p.buttonSouth.wasPressedThisFrame || p.rightTrigger.wasPressedThisFrame; sprint |= p.rightTrigger.isPressed; Rig.Look(p.rightStick.ReadValue() * Time.unscaledDeltaTime * 170); if (p.selectButton.wasPressedThisFrame) State = St.Grid; } else if (State == St.Grid && (p.selectButton.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame)) State = St.Play;
                if (p.startButton.wasPressedThisFrame) Pause(State == St.Play);
                if (Sim.Phase == Phase.Cards && State == St.Play) { if (p.buttonWest.wasPressedThisFrame) Hud.Pick(0); if (p.buttonNorth.wasPressedThisFrame || p.buttonSouth.wasPressedThisFrame) Hud.Pick(1); if (p.buttonEast.wasPressedThisFrame) Hud.Pick(2); }
            }
        }
        Vector2 Move()
        {
            Vector2 v = default; var k = Keyboard.current; if (k != null) { if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x++; if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x--; }
            if (Gamepad.current != null) v += Gamepad.current.leftStick.ReadValue(); v = Vector2.ClampMagnitude(v, 1); var r = Quaternion.Euler(0, Rig.Yaw, 0) * new Vector3(v.x, 0, v.y); return new Vector2(r.x, r.z);
        }
    }

    // Test driver for a built app: -probe <folder> [-skill 0..2] [-every sec] [-speed x] [-quitat sec] [-from sec] [-god] [-title] [-seed n] [-levels n: start with n upgrades] [-burst sec: 24 pictures in a row, 1/30 s apart]
    // A bot plays, screenshots and frame times go to the folder. Never active in a normal launch.
    public class Probe
    {
        // Tests are always silent, from before the first scene. Only a normal launch has sound.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Mute() { if (Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(), "-probe") >= 0) { AudioListener.volume = 0; AudioListener.pause = true; } }
        public bool Keys => Array.IndexOf(Environment.GetCommandLineArgs(), "-keys") >= 0; public int Seed; public bool StayOnTitle; public bool Measuring => pc >= 0; bool win; int kl; static bool second; string hitches = ""; string dir; int skill, shot; float every, speed, quit, from, next, wait, real; bool god; Bot bot; Game g; readonly List<float> frames = new List<float>(); readonly HashSet<string> seen = new HashSet<string>(); int peak; float quitReal = -1; string best = "";
        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        static float Num(string n, float d) => float.Parse(Arg(n, d.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        public string Journal => Path.Combine(dir, "runs.txt");
        public static Probe Make()
        {
            string d = Arg("-probe", null); if (d == null) return null; Directory.CreateDirectory(d); var a = Environment.GetCommandLineArgs();
            return new Probe { dir = d, skill = (int)Num("-skill", 2), every = Num("-every", 20), speed = Num("-speed", 1), quit = Num("-quitat", 120), from = Num("-from", 0), Seed = (int)Num("-seed", 1), god = Array.IndexOf(a, "-god") >= 0, win = Array.IndexOf(a, "-win") >= 0, StayOnTitle = Array.IndexOf(a, "-title") >= 0 };
        }
        public void Start(Game game) { g = game; Windowless(g.Cam); bot = new Bot(g.Sim, skill, Seed); if (second) from = 0; if (from > 0) g.Sim.Time = from; int lv = (int)Num("-levels", 0); if (lv > 0) { g.Sim.LevelPoints = lv; g.Sim.ForgePoints = lv / 3; g.Sim.Tick(.001f, default); bot.Step(0); } burst = Num("-burst", -1); next = StayOnTitle ? 5 : 3.5f; QualitySettings.vSyncCount = 0; Application.runInBackground = true; }
        public void Drive(float real, float dt)
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-perf") >= 0 && Perf(real)) return;
            int n = Mathf.Max(1, Mathf.CeilToInt(speed * dt / .034f)); for (int i = 0; i < n && g.Sim.Phase == Phase.Running; i++) { if (god) g.Sim.Hp = 1e6f; g.Sim.Tick(speed * dt / n, bot.Step(speed * dt / n)); }
            if (win && !second) for (int i = 0; i < g.Sim.EN; i++) if (g.Sim.E[i].Type == 4 && this.real > 22) g.Sim.E[i].Hp = 1; // -win: the bot only has to land one hit
            var f = g.Sim.Face; float want = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg; g.Rig.Yaw = Mathf.LerpAngle(g.Rig.Yaw, want, 1 - Mathf.Exp(-1.1f * real));
        }
        // -perf: fill the street, freeze it, then switch one feature off at a time and write what each costs
        static readonly string[] Cases = { "all", "no msaa", "no shadows", "no crowd", "no city", "half resolution" }; int pc = -1; float pt; readonly List<List<float>> cpu = new List<List<float>>(), gpu = new List<List<float>>(), all = new List<List<float>>(); readonly FrameTiming[] ft = new FrameTiming[1]; GameObject[] city;
        public static bool NoCrowd;
        bool Perf(float real)
        {
            if (pc < 0) { if (g.Sim.EN < 280 && this.real < 60) return false; pc = 0; pt = 0; for (int i = 0; i < Cases.Length; i++) { cpu.Add(new List<float>()); gpu.Add(new List<float>()); all.Add(new List<float>()); } }
            var rp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; int k = pc % Cases.Length; if (pt == 0) Apply(rp, k); pt += real; FrameTimingManager.CaptureFrameTimings();
            if (pt > .35f) { all[k].Add(real * 1000); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu[k].Add((float)ft[0].cpuMainThreadFrameTime); gpu[k].Add((float)ft[0].gpuFrameTime); } }
            if (pt < 1) return true; pt = 0; if (++pc < Cases.Length * 6) return true; // six short rounds, so a busy moment on the Mac hits every case alike
            string t = $"zombies {g.Sim.EN}\n"; float Q(List<float> l, float q) { if (l.Count == 0) return 0; l.Sort(); return l[(int)(q * (l.Count - 1))]; }
            for (k = 0; k < Cases.Length; k++) t += $"{Cases[k],-16} frame p25 {Q(all[k], .25f):0.00} median {Q(all[k], .5f):0.00} p95 {Q(all[k], .95f):0.00} | cpu {Q(cpu[k], .5f):0.00} | gpu p25 {Q(gpu[k], .25f):0.00} median {Q(gpu[k], .5f):0.00}\n";
            File.WriteAllText(Path.Combine(dir, "perf.txt"), t); quitReal = this.real; return true;
        }
        void Apply(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset rp, int k)
        {
            rp.msaaSampleCount = k == 1 ? 1 : 4; rp.shadowDistance = k == 2 ? 0 : 52; NoCrowd = k == 3; rp.renderScale = k == 5 ? .5f : 1;
            city ??= Array.ConvertAll(Array.FindAll(UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude), r => r.sharedMaterial && r.sharedMaterial.name.StartsWith("City")), r => r.gameObject); foreach (var c in city) c.SetActive(k != 4);
        }
        public void Choices(float dt) { if (g.Sim.Phase != Phase.Cards && g.Sim.Phase != Phase.Forge) return; wait += dt; if (wait < (seen.Contains(g.Sim.Phase + "x") ? .15f : 1.4f)) { if (wait > 1.1f && seen.Add(g.Sim.Phase.ToString())) Snap(g.Sim.Phase.ToString()); return; } seen.Add(g.Sim.Phase + "x"); wait = 0; bot.Step(0); }
        // -keys: the real keyboard and mouse path, with key events queued into the input system. Use with -title
        int ks, bn; float burst = -1; float kt, stam; Vector2 at; string keys = "";
        void K(params Key[] k) { InputSystem.QueueStateEvent(Keyboard.current ?? InputSystem.AddDevice<Keyboard>(), new UnityEngine.InputSystem.LowLevel.KeyboardState(k)); }
        void Say(string what, bool ok) { keys += (ok ? "ok   " : "FAIL ") + what + "\n"; File.WriteAllText(Path.Combine(dir, "keys.txt"), keys); }
        public void Press(float dt)
        {
            if ((kt += dt) < (ks == 0 ? 3 : .5f)) return; kt = 0; var s = g.Sim;
            switch (ks++)
            {
                case 0: K(Key.Enter); break;
                case 1: Say("Enter starts the run", g.State == Game.St.Play); K(Key.W); at = s.Pos; break;
                case 2: Say("W runs forward, into the picture", s.Pos.y - at.y > 1); at = s.Pos; K(Key.D); break;
                case 3: Say("D runs right", s.Pos.x - at.x > 1); stam = s.Stamina; K(Key.D, Key.LeftShift); break;
                case 4: Say("Shift dashes and spends stamina", s.Stamina < stam - 5); K(); break;
                case 5: at = s.Pos; break;
                case 6: Say("no keys, she stands", (s.Pos - at).magnitude < .1f); K(Key.Tab); break;
                case 7: Say("Tab opens the sword grid", g.State == Game.St.Grid); Snap("grid"); K(); break;
                case 8: K(Key.Tab); break;
                case 9: Say("Tab closes it", g.State == Game.St.Play); K(Key.Escape); break;
                case 10: Say("Esc pauses", g.State == Game.St.Paused); stam = s.Time; Snap("pause"); K(); break;
                case 11: Say("time stands still in pause", s.Time == stam); K(Key.Escape); break;
                case 12: Say("Esc continues", g.State == Game.St.Play); K(); break;
                case 13: s.Gems.Add(new Gem { Pos = s.Pos, Xp = 10 }); break;
                case 14: Say("level gives cards", s.Phase == Phase.Cards); kt = -1; break;
                case 15: kl = s.LevelPoints; K(Key.Digit2); break;
                case 16: K(); break;
                case 17: Say("key 2 takes a card", s.Phase != Phase.Cards || s.LevelPoints < kl); quitReal = real; break;
            }
        }
        void Snap(string n) => Photo($"{shot++ + (second ? 50 : 0):00}_{n}.png");
        // -batchmode: no window at all. The camera and the interface draw into a texture and pictures are read from it.
        static RenderTexture rt; Texture2D page, pixel;
        void Photo(string name)
        {
            string path = Path.Combine(dir, name); if (!rt) { ScreenCapture.CaptureScreenshot(path); return; }
            var old = RenderTexture.active; RenderTexture.active = rt; if (!page) page = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); page.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); page.Apply(); RenderTexture.active = old; File.WriteAllBytes(path, page.EncodeToPNG());
        }
        public void Windowless(Camera cam)
        {
            if (!Application.isBatchMode) return; if (!rt) rt = new RenderTexture((int)Num("-screen-width", 1920), (int)Num("-screen-height", 1080), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; cam.targetTexture = rt; g.Hud.DrawInto(cam);
        }
        public void Frame(Game game, int drawn)
        {
            if (rt) { Canvas.ForceUpdateCanvases(); g.Cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; if (!pixel) pixel = new Texture2D(1, 1, TextureFormat.RGB24, false); pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = old; } // without a window nothing is drawn by itself; reading a pixel waits for the graphics chip, so times stay honest
            real += Time.unscaledDeltaTime; var s = g.Sim; peak = Mathf.Max(peak, s.EN); if (real > 4 && s.Phase == Phase.Running) { frames.Add(Time.unscaledDeltaTime * 1000); if (Time.unscaledDeltaTime > .06f) hitches += $" {real:0.0}s:{Time.unscaledDeltaTime * 1000:0}ms"; }
            if (burst >= 0 && real > burst && s.Phase == Phase.Running) { Time.captureDeltaTime = 1 / 30f; if (bn < 24) Photo($"burst_{bn:00}.png"); if (bn++ == 24) { Time.captureDeltaTime = 0; quitReal = real + .5f; burst = -1; } }
            if (second && real > 9 && quitReal < 0) { Snap("restarted"); quitReal = real + 1; }
            if (StayOnTitle && !Keys && real > 7 && seen.Add("setup")) g.Hud.OpenSetup();
            if (real >= next && (s.Phase == Phase.Running || StayOnTitle)) { next = real + every / Mathf.Max(1, speed); Snap("t" + (int)s.Time + "_z" + s.EN); }
            if (g.Hud.Open("end") && g.EndAge > 3 && seen.Add("end")) { Snap("end"); if (win && !second) { second = true; string l = $"first run: {s.Phase}, level {s.Level}, kills {s.Kills}; "; File.WriteAllText(Path.Combine(dir, "win.txt"), l); foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude)) { var t = b.GetComponentInChildren<TMPro.TMP_Text>(); if (t && t.text == "Ще раз" && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); break; } } } else quitReal = real + 1; }
            if (quitReal < 0 && real > quit) quitReal = real; if (quitReal < 0 || real < quitReal) return;
            frames.Sort(); float P(float q) => frames.Count == 0 ? 0 : frames[(int)(q * (frames.Count - 1))]; float sum = 0; foreach (var x in frames) sum += x;
            File.WriteAllText(Path.Combine(dir, "report.txt"), $"phase {s.Phase} time {s.Time:0} level {s.Level} kills {s.Kills} zombies now {s.EN} peak {peak}\nframes {frames.Count} avg {sum / Mathf.Max(1, frames.Count):0.00} ms median {P(.5f):0.00} p95 {P(.95f):0.00} p99 {P(.99f):0.00} max {P(1):0.00}\n{g.Cam.pixelWidth}x{g.Cam.pixelHeight} {SystemInfo.graphicsDeviceName} {SystemInfo.batteryStatus} sounds {AudioHub.Played} listener volume {AudioListener.volume} paused {AudioListener.pause}\nhitches{hitches}\n"); quitReal = 1e9f; Application.Quit();
        }
    }
}

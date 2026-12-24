using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        public HeroView Hero => hero; public FxView Fx => fx; HeroView hero; readonly MenuHero menuHero = new MenuHero(); internal CrowdView crowd; FxView fx; static bool skipTitle; static int planned; bool elsewhere; float leaveT; bool leaveSkip; Probe probe;

        Vector2 spawn; static readonly Vector2 MenuSpot = new Vector2(-2.85f, 52.5f); const float MoonYaw = 0; // the city generator puts the moon at the end of the north avenue
        void Awake()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; CameraRig.Sens = PlayerPrefs.GetFloat("sens", 1); CameraRig.Tremor = Mathf.Clamp(PlayerPrefs.GetInt("shake", 2), 0, 2); AudioHub.Boot();
            probe = Probe.Make(); Meta = Meta.Load(probe != null ? probe.MetaPath : Path.Combine(Home, "night.meta")); var bal = Balance.Load(); bool back = Revive(bal); int stage = back ? Sim.Stage : probe != null ? probe.Stage : 0; int seed = probe != null ? probe.Seed : planned != 0 ? planned : Environment.TickCount; planned = 0; var way = back ? Sim.Route : probe != null ? probe.Route(bal, seed) : Sim.Draw(bal, seed); elsewhere = !back && !skipTitle && (probe == null || probe.StayOnTitle) && way[0] != 0; if (elsewhere) { planned = seed; way[0] = 0; } /* the title is always laid over the first city; a night that begins in another place loads it when she sets out */ var map = LoadCity(way[stage], back ? Sim.Map : null);
            if (Sim == null) { Sim = new Sim(bal, map, seed, null, stage, way); Sim.Hero = probe?.Hero ?? Meta.HeroIn(bal); } if (!Cam) Cam = Camera.main; Rig = new CameraRig(Cam, Sim); hero = new HeroView(Sim); crowd = new CrowdView(Sim); fx = new FxView(Sim, Rig, hero, crowd, transform); MapTexture = DrawMap(map, Sim.Lv.tram > 0);
            if (!UnityEngine.EventSystems.EventSystem.current) new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            keepers = new Keepers(Sim); lair = new Lair(Sim); Hud = new Hud(this, Cam); Debug.Log($"NIGHT {Application.productName}, {Application.identifier}, data in {Home}, saved night: {SavedText ?? "none"}, stars {Meta.Stars}, best night {PlayerPrefs.GetFloat("best", 0)}"); fx.Say = Hud.Say; fx.Entrance = () => { Rig.StartIntro(); Hud.Entrance(); }; Rig.Yaw = Sim.Yaw; State = St.Title; spawn = Sim.Pos; fx.Mix = id => { Meta.Found(id); }; if (back) { State = St.Play; Dress(); Arrive(); } else if (skipTitle || (probe != null && !probe.StayOnTitle)) Begin(); else { AudioHub.Song("music_menu"); AudioHub.Air(Airs[0]); } SetScale(); probe?.Start(this); probe?.Place(); if (again) StartCoroutine(Sweep()); again = true;
        }
        // Unity cleans up while the finished run is still held by its scripts, so its meshes, materials, map and rules (about 20 MB) would stay until the next city. Once more a frame later, behind the opening fade.
        static bool again; System.Collections.IEnumerator Sweep() { yield return null; GC.Collect(); yield return Resources.UnloadUnusedAssets(); }
        static Texture2D DrawMap(CityMap m, bool rails)
        {
            var t = new Texture2D(m.W, m.H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color32[m.W * m.H]; Color32 road = Pal.Hex("#5a5488"), walk = Pal.Hex("#77709f"), wall = Pal.Hex("#241f3a"), low = Pal.Hex("#3d3560");
            for (int i = 0; i < px.Length; i++) { byte f = m.Flags[i]; px[i] = (f & CityMap.Tall) != 0 ? wall : (f & CityMap.Blocked) != 0 ? low : (f & CityMap.Raised) != 0 ? walk : road; } if (rails) { Color32 track = Pal.Hex("#b8584a"); for (float q = 0; q < TramWay.Length; q += CityMap.Cell / 2) { var p = TramWay.At(q, out var d); for (int k = -1; k < 2; k += 2) { var o = (p + new Vector2(d.y, -d.x) * (k * TramWay.Wide * .7f) - m.Origin) / CityMap.Cell; int x = Mathf.FloorToInt(o.x), y = Mathf.FloorToInt(o.y); if (x >= 0 && y >= 0 && x < m.W && y < m.H) px[y * m.W + x] = track; } } } t.SetPixels32(px); t.Apply(); return t;
        }
        public Meta Meta;
        void Dress() { var p = Array.Find(Sim.B.prizes, x => x.id == Meta.Look); FxView.Paint = p == null ? Pal.Moon : Pal.Hex(p.color); hero.Wear(); hero.Hold(Sim.Kit.id); }
        public void Choose(string id) { Meta.Choose(Array.Find(Sim.B.prizes, p => p.id == id)); if (State != St.Title) return; Sim.Hero = Meta.HeroIn(Sim.B); hero.Wear(); } // seen at once on the title
        public void Begin() { if (State != St.Title || Leaving) return; SaveFile.Delete(SavePath); if (elsewhere) { Restart(true); return; } if (!Sim.B.shops) Meta.Dress(Sim); probe?.Dress(Sim); Dress(); State = St.Play; Sim.Pos = spawn; Rig.Yaw = MoonYaw; Sim.Yaw = MoonYaw; Sim.Face = new Vector2(Mathf.Sin(MoonYaw * Mathf.Deg2Rad), Mathf.Cos(MoonYaw * Mathf.Deg2Rad)); Arrive(); Hud.Tell(Story.I.Of(Sim.Place).arrive); }
        static readonly string[] Songs = { "music_run", "music_old", "music_cyber", "music_old", "music_cyber", "music_old", "music_run", "music_old" }; // by place, see Balance.Place
        static readonly string[] Airs = { "ambience_night", "ambience_night", "ambience_night", "ambience_park", "ambience_moon", "ambience_park", "ambience_night", "ambience_winter" };
        void Arrive() { AudioHub.Air(Airs[Mathf.Min(Sim.Place, Airs.Length - 1)]); AudioHub.Song(Sim.BossIndex >= 0 ? "music_boss" : Songs[Mathf.Min(Sim.Place, Songs.Length - 1)]); Hud.Say(Sim.Lv.name, Pal.Yellow); }
        // Cities are separate scenes laid over the main one. A level without its own city yet borrows the first.
        string city; Keepers keepers; LevelDoor door; Lair lair; public bool Traveling;
        CityMap LoadCity(int place, CityMap map)
        {
            string id = "City" + place; if (!Application.CanStreamedLevelBeLoaded(id)) { id = "City0"; place = 0; } city = id; SceneManager.LoadScene(id, LoadSceneMode.Additive); return map ?? MapOf(place);
        }
        // Shops wait behind a switch: without them their houses go too, on the map and in the scene.
        CityMap Bare(CityMap m) { if (!(bal ??= Balance.Load()).shops) m.DropShops(); return m; }
        void Strip(Scene s, LoadSceneMode m) { if (!Sim.B.shops) ShopHouses.Hide(); }
        void OnEnable() => SceneManager.sceneLoaded += Strip; void OnDisable() => SceneManager.sceneLoaded -= Strip;
        Balance bal;
        CityMap MapOf(int place) => Bare(RawMap(place));
        static CityMap RawMap(int place) { var bytes = Resources.Load<TextAsset>("citymap" + (place == 0 ? "" : (place + 1).ToString())); return bytes ? CityMap.Load(bytes.bytes) : TestMap.Make(); }
        System.Collections.IEnumerator Travel()
        {
            Traveling = true; yield return new WaitForSecondsRealtime(.45f); int next = Sim.Next; string id = "City" + next; bool own = Application.CanStreamedLevelBeLoaded(id); if (!own) id = "City0";
            yield return SceneManager.UnloadSceneAsync(city); yield return Resources.UnloadUnusedAssets(); yield return SceneManager.LoadSceneAsync(id, LoadSceneMode.Additive); city = id;
            Sim.NextStage(MapOf(own ? next : 0)); door = null; crowd.Stage(); keepers.Stage(); Destroy(MapTexture); MapTexture = DrawMap(Sim.Map, Sim.Lv.tram > 0); Hud.NewMap(); Sim.Yaw = Rig.Yaw = MoonYaw; Sim.Face = Vector2.up; yield return null; Arrive(); Hud.Tell(Story.I.Of(Sim.Place).arrive); Traveling = false; Keep();
        }
        public void Greet() => keepers.Greet();
        public void Pause(bool on) { if (State == St.Title || EndAge > 0 || Traveling) return; State = on ? St.Paused : St.Play; if (!on) ease = 1; else Keep(); }
        public void Restart(bool play) { if (Leaving) return; if (!play) Keep(true); Leaving = true; leaveSkip = play; leaveT = .4f; }
        public void Quit() => Application.Quit();
        public float MaxDanger; int endless = -1; public int AfterBoss => endless < 0 ? 0 : Sim.Kills - endless; // the hottest moment in any city; kills after the last boss
        // ---------- a run put away: on a pause, every 20 seconds, in a new city and on every way out. It is gone when the night ends or a new one begins ----------
        public Dictionary<string, string> Saved { get; private set; } static bool resume; float saveT; bool away; string run = DateTime.Now.ToString("MMddHHmmss"); int part = 1; string SavePath => probe != null ? probe.Save : Path.Combine(Home, "night.save");
        public void Continue() { if (Leaving || Saved == null) return; resume = true; Restart(true); }
        bool Revive(Balance bal)
        {
            Saved = SaveFile.Read(SavePath); bool go = Saved != null && (resume || probe != null && probe.Resume); resume = false; if (Saved == null) return false;
            try
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture; int st = int.Parse(Saved["stage"]); var way = Sim.RouteOf(bal, Saved); SavedText = bal.Place(way[st]).name + ", " + Mathf.FloorToInt(float.Parse(Saved["Total"], inv) / 60) + " хв, рівень " + int.Parse(Saved["Level"]); if (!go) return false;
                run = Saved["run"]; part = int.Parse(Saved["part"]) + 1; MaxDanger = float.Parse(Saved["hot"], inv); endless = int.Parse(Saved["endless"]); var s = new Sim(bal, MapOf(way[st]), 1, null, st, way); s.Restore(Saved); Sim = s; return true;
            }
            catch (Exception e) { Debug.LogWarning("the saved run does not fit: " + e.Message); Saved = null; skipTitle = false; SaveFile.Delete(SavePath); return false; }
        }
        public string SavedText { get; private set; }
        void Keep(bool leaving = false)
        {
            if (State == St.Title || Sim == null || Sim.Phase == Phase.Lost || Sim.Phase == Phase.Won) return; saveT = 0; away |= leaving; if (SaveFile.Error != null) { Debug.LogWarning("save: " + SaveFile.Error); SaveFile.Error = null; }
            SaveFile.Write(SavePath, Sim.Save(string.Format(System.Globalization.CultureInfo.InvariantCulture, "run={0}\npart={1}\nhot={2:R}\nendless={3}\n", run, part, MaxDanger, endless)), leaving);
        }
        // One line per sitting in a local file, a run taken up again keeps its name and counts parts; "saved" = it was put away, not finished. What it says: what a real player died from and how smooth it was. Nothing leaves the computer.
        float played, worst, ease; int ticks, bumps; readonly int[] frames = new int[201]; // frames: how many took 0, 0.5, 1 ... 100 ms, for the median. ease: 1..0 after a pause, the street speeds up gently
        // Where his nights and records lie. By the identifier and never by the name of the game: Unity takes its own folder from the name, so a new name would lose them.
        public static string Home
        {
            get
            {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                return Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library/Application Support", Application.identifier)).FullName;
#else
                return Application.persistentDataPath;
#endif
            }
        }
        public static string JournalPath => System.IO.Path.Combine(Home, "runs.txt");
        void OnDestroy() => Journal();
        // Every way out comes here: the button, Cmd+Q, tests. Unity's own shutdown sometimes never ends (PreloadManager::Stop waits with nothing of ours loading), so once all is saved the process leaves at once.
        void OnApplicationQuit()
        {
            Keep(true); Journal(); PlayerPrefs.Save();
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            _exit(0);
#endif
        }
        [System.Runtime.InteropServices.DllImport("libc")] static extern void _exit(int code);
        bool written; NightLog log;
        void Journal()
        {
            if (written || State == St.Title || Sim == null || ticks < 60) return; written = true; var inv = System.Globalization.CultureInfo.InvariantCulture; var hurt = ""; for (int i = 0; i < Sim.HurtBy.Length; i++) if (Sim.HurtBy[i] > 0) hurt += " " + HurtNames[i] + "=" + Sim.HurtBy[i].ToString("0", inv); int ranks = -1; foreach (var n in Sim.B.nodes) ranks += Sim.Rank(n.id); int mid = 0; for (int sum = frames[0]; sum * 2 < ticks && mid < 200;) sum += frames[++mid];
            string line = string.Format(inv, "{0:yyyy-MM-dd HH:mm} {1} stage={14} time={2:0}s level={3} kills={4} coins={15} bought={16} deliveries={5} hp={6:0} | hurt{7} last={8} | frame avg={9:0.0}ms worst={10:0}ms over50ms={11} {12}x{13} | total={17:0}s city={18} danger={19:0.00} ranks={20} afterboss={21} median={22:0.0}ms run={23} part={24}{25} | {26}\n", DateTime.Now, Sim.Phase, Sim.Total, Sim.Level, Sim.Kills, Sim.Deliveries, Sim.Hp, hurt, Sim.LastHurt < 0 ? "-" : HurtNames[Sim.LastHurt], played / ticks, worst, bumps, UnityEngine.Screen.width, UnityEngine.Screen.height, Sim.Stage + 1, Sim.CoinsEarned, Sim.Bought, Sim.Total, Sim.Stage + 1, MaxDanger, ranks, AfterBoss, mid * .5f, run, part, away ? " saved" : "", (log ??= new NightLog(Sim)).Line(Sim));
            try { System.IO.File.AppendAllText(probe != null ? probe.Journal : JournalPath, line); } catch (Exception e) { Debug.LogWarning("run journal: " + e.Message); }
        }
        internal static readonly string[] HurtNames = { "walker", "runner", "brute", "spitter", "slam", "spit", "ring", "charge", "stilts", "mime", "doll", "balloon", "ride", "leaper", "dust", "tram" };
        void OnApplicationFocus(bool f) { if (!f) Away(); }
        void Away() { if (probe == null && State == St.Play && Sim.Phase == Phase.Running) Pause(true); }

        void Update()
        {
            float real = Real; if (Leaving) { leaveT -= real; if (leaveT <= 0) { skipTitle = leaveSkip; Time.timeScale = 1; SceneManager.LoadScene(0); return; } }
            if (probe != null && probe.Keys) probe.Press(real); Keys(); if (Rig.IntroT > 0 && Rig.IntroT < CameraRig.IntroLength - .4f && skip) Rig.IntroT = .001f; bool cine = Rig.IntroT > 0, run = State == St.Play && Sim.Phase == Phase.Running && !cine, over = Sim.Phase == Phase.Won || Sim.Phase == Phase.Lost; float speed = over ? (EndAge < 1.2f ? .35f : 1) : (fx.Frozen(real) ? .12f : 1) * (1 - .85f * ease); Time.timeScale = run || ((over || cine) && State == St.Play) || State == St.Title ? speed : 0; crowd.Entrance = cine ? Mathf.Max(.001f, Rig.IntroT / CameraRig.IntroLength) : 0; crowd.EntranceYaw = Rig.IntroYaw; float dt = real * Time.timeScale;
            if (!Application.isFocused) Away(); /* the window was left while the next city was loading */ ease = Mathf.MoveTowards(ease, 0, real / .9f); if (Sim.Phase == Phase.Travel && !Traveling) StartCoroutine(Travel());
            if (!door && !Sim.LastStage) door = FindFirstObjectByType<LevelDoor>(); if (door) door.Opened = Sim.DoorOpen; if (Sim.BossDead && !calm) { calm = true; AudioHub.Song(Songs[Mathf.Min(Sim.Place, Songs.Length - 1)]); } else if (!Sim.BossDead) calm = false; MaxDanger = Mathf.Max(MaxDanger, Sim.Danger); if (endless < 0 && Sim.LastStage && Sim.BossDead) endless = Sim.Kills;
            keepers.Update(real); AudioHub.Duck = run || over ? 1 : .45f;
            if (run) { float ms = Time.unscaledDeltaTime * 1000; played += ms; ticks++; worst = Mathf.Max(worst, ms); if (ms > 50) bumps++; frames[Mathf.Min(200, Mathf.RoundToInt(ms * 2))]++; if ((saveT += real) > 20) Keep(); }
            if (run)
            {
                if (probe != null && !probe.Keys) { probe.Drive(real, dt); }
                else { var mv = Move(); float ya = Rig.Yaw * Mathf.Deg2Rad; var look = new Vector2(Mathf.Sin(ya), Mathf.Cos(ya)); int steps = Mathf.CeilToInt(dt / .034f); for (int i = 0; i < steps; i++) { Sim.Tick(dt / steps, new Input2 { Move = mv, Dash = dash && i == 0, Jump = jump && i == 0, Sprint = sprint, Look = look }); } }
            }
            else if (probe != null && !probe.Keys) probe.Choices(real); ran = run;
            if (over) { if (EndAge == 0) { SaveFile.Delete(SavePath); AudioHub.Song("music_menu"); AudioHub.Play(Sim.Phase == Phase.Won ? "win" : "lose", .9f, 1, 0); } EndAge += real; }
            if (run) (log ??= new NightLog(Sim)).Watch(Sim, dt); fx.Consume(); hero.Update(dt);
            if (State == St.Title) { Sim.Yaw = MoonYaw + 182; Sim.Pos = MenuSpot; } else if (over && EndAge > .5f) Rig.Yaw += real * 14;
            bool free = State != St.Play || (Sim.Phase != Phase.Running && !(over && EndAge < 1.9f)); if (probe == null) { Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free; }
        }
        internal static float Step => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime; static float Real => Mathf.Min(Step, .1f); // a series of test pictures steps evenly, however long one takes to write
        void LateUpdate() { hero.Late(); float real = Real; Shader.SetGlobalFloat("_TitleLight", State == St.Title ? 1 : 0); hero.Near(State == St.Title || Probe.Whole); if (State == St.Title) { Rig.Portrait(Time.unscaledTime, MoonYaw); MenuHero.Frame(hero.Root, Cam); } else Rig.Update(State == St.Play ? real : 0); probe?.Aim(Cam); menuHero.Update(State == St.Title && Sim.B.heroes[Sim.Hero].model == "hero", hero.Root, Cam, real); float dt = real * Time.timeScale; crowd.Draw(dt, Cam); fx.Draw(dt); if (State != St.Title) lair.Draw(Cam); Hud.Update(real); if (probe == null || !probe.Measuring) Resolution(Time.unscaledDeltaTime); probe?.Frame(this, crowd.Drawn); }

        // Keeps the picture smooth on a Retina screen: at most 1200 lines inside, fewer while frames are slow. The interface stays sharp.
        float slow, slowWas, scaleAge, scale = 1, patience = 60; readonly FrameTiming[] ft = new FrameTiming[1];
        void Resolution(float real)
        {
            FrameTimingManager.CaptureFrameTimings(); float ms = real * 1000; if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && QualitySettings.vSyncCount > 0) ms = Mathf.Max((float)ft[0].cpuMainThreadFrameTime, (float)(ft[0].cpuFrameTime - ft[0].cpuMainThreadPresentWaitTime));
            slow = Mathf.Lerp(slow, Mathf.Max(ms, QualitySettings.vSyncCount > 0 && real > .0195f ? real * 1000 : 0), .03f); if ((scaleAge += real) < 2) return;
            if (slow > 17.5f && scale > .75f) { if (scale > .95f) slowWas = slow; scale -= .1f; } // slowWas: how slow the sharp picture was
            else if (slow > 17.5f && slowWas > 0) { bool won = slow < slowWas * .95f; slowWas = 0; if (won) { patience = 60; return; } scale = 1; scaleAge = -patience; patience = Mathf.Min(patience * 2, 960); SetScale(); return; } // judged once at the softest: it won nothing (Low Power Mode holds the screen at 30), so sharp again, next try in a minute, then in two, four and so on
            else if (slow < 11 && scale < 1) scale += .1f; else return; scaleAge = 0; SetScale();
        }
        internal void SetScale() { var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset; if (rp) rp.renderScale = Mathf.Min(1, 1200f / Cam.pixelHeight) * scale; }

        bool dash, jump, sprint, skip, calm, ran; // ran: the street was already moving a frame ago, so the press that closed a card, a shop or the Mayor's entrance is not a jump
        void Keys()
        {
            var k = Keyboard.current; var m = Mouse.current; var p = Gamepad.current; dash = jump = skip = false; bool playing = State == St.Play && Sim.Phase == Phase.Running;
            if (k != null)
            {
                skip |= k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
                if (k.escapeKey.wasPressedThisFrame) { if (State == St.Grid) State = St.Play; else if (State == St.Paused) Pause(false); else if (playing || Sim.Phase == Phase.Cards && State == St.Play) Pause(true); } if (k.tabKey.wasPressedThisFrame) { if (State == St.Grid) State = St.Play; else if (!Sim.B.shops) { if (playing || State == St.Paused) Pause(State == St.Play); } else if (playing) State = St.Grid; }
                if (playing) dash |= k.leftShiftKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame; jump |= playing && ran && k.spaceKey.wasPressedThisFrame; sprint = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                if (Sim.Phase == Phase.Cards && State == St.Play) { int one = k.digit1Key.wasPressedThisFrame ? 0 : k.digit2Key.wasPressedThisFrame ? 1 : k.digit3Key.wasPressedThisFrame ? 2 : -1; if (one >= 0) { if (sprint && !Sim.B.shops) Hud.Ban(one); else Hud.Pick(one); } if (k.qKey.wasPressedThisFrame) Hud.Skip(); if (k.rKey.wasPressedThisFrame) Hud.Reroll(); }
                if (Sim.Phase == Phase.Shop && State == St.Play && (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) Hud.LeaveShop();
                if (Hud.Open("end") && k.enterKey.wasPressedThisFrame) Restart(true); if (State == St.Title && k.enterKey.wasPressedThisFrame) { if (Saved != null) Continue(); else Begin(); }
            }
            if (m != null && playing) { dash |= m.rightButton.wasPressedThisFrame; if (probe == null && ran) Rig.Look(m.delta.ReadValue() * .075f); }
            if (p != null)
            {
                skip |= p.buttonSouth.wasPressedThisFrame;
                if (playing) { jump |= ran && p.buttonSouth.wasPressedThisFrame; dash |= ran && p.buttonEast.wasPressedThisFrame || p.rightTrigger.wasPressedThisFrame; sprint |= p.rightTrigger.isPressed; Rig.Look(p.rightStick.ReadValue() * Time.unscaledDeltaTime * 170); if (p.selectButton.wasPressedThisFrame) { if (Sim.B.shops) State = St.Grid; else Pause(true); } } else if (State == St.Grid && (p.selectButton.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame)) State = St.Play;
                if (p.startButton.wasPressedThisFrame) Pause(State == St.Play);
                if (Sim.Phase == Phase.Shop && p.buttonEast.wasPressedThisFrame) Hud.LeaveShop();
                if (Sim.Phase == Phase.Cards && State == St.Play) { if (p.buttonWest.wasPressedThisFrame) Hud.Pick(0); if (p.buttonNorth.wasPressedThisFrame || p.buttonSouth.wasPressedThisFrame) Hud.Pick(1); if (p.buttonEast.wasPressedThisFrame) Hud.Pick(2); if (p.leftShoulder.wasPressedThisFrame) Hud.Reroll(); if (p.rightShoulder.wasPressedThisFrame) Hud.Skip(); }
            }
        }
        Vector2 Move()
        {
            Vector2 v = default; var k = Keyboard.current; if (k != null) { if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x++; if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x--; }
            if (Gamepad.current != null) v += Gamepad.current.leftStick.ReadValue(); v = Vector2.ClampMagnitude(v, 1); var r = Quaternion.Euler(0, Rig.Yaw, 0) * new Vector3(v.x, 0, v.y); return new Vector2(r.x, r.z);
        }
    }

    // Test driver for a built app: -probe <folder> [-skill 0..2] [-every sec] [-speed x] [-quitat sec] [-from sec] [-god] [-title] [-stage 0..4] [-hero n] [-give id,id: sword nodes, r_ rewards or cards, card:8 = so many times] [-card id: this card lies in the middle of the first three] [-blow 6 or 7: the boss is awake and begins this blow when the burst starts, use with -door, -burst and -god] [-coins n] [-chest n: rewards for deliveries] [-shop 0..2: start at its counter] [-seed n] [-element 0..4: what the bot builds first, 0 = sharpens the blade whenever it can] [-prefer id: card it always takes] [-levels n: start with n upgrades] [-burst sec: 24 pictures in a row, 1/30 s apart] [-mode 1..7: the burst starts when the boss begins this blow by himself, use with -burst 99] [-raid: the burst starts as soon as the drone drops its row, use with -burst 99] [-jump: she jumps during the burst, twice; -dash: she dashes] [-danger 0..1+: start at this danger] [-door m: stand still so far from the door, face to it] [-pos x,z,yaw: stand still at this spot] [-open: the boss is beaten already] [-leave d: the bot goes for the door at this danger] [-crowd n: keeps n alive around her and writes what the frame is spent on, use with -god; -nap: next to the sleeping boss] [-win: through all the cities, dies and presses "Once more"; -laps n: so many times, -die s: instead of the cities, after s seconds; -stay d: until this danger in the second and third city] [-mem s: see MemProbe] [-close m, -view deg, -at height: the lens near her] [-parade: all enemies of the city in a row, then each near; -cuts: her own blows instead] [-foes deg: six who never fall stay so far round from where he runs, -far m away; -go: he runs, otherwise stands] [-perf: what each feature costs, see perf.txt; -first n: only the cases from n on; -whole: she keeps all her triangles in the street] [-gauge: writes how far her feet slide in the run and where the light of a cut starts] [-resume: goes on with the run this folder has saved, with -title offers it in the menu]
    // A bot plays, screenshots and frame times go to the folder. Never active in a normal launch.
    public class Probe
    {
        // Tests are always silent, from before the first scene. Only a normal launch has sound.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Mute() { if (Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(), "-probe") >= 0) { AudioListener.volume = 0; AudioListener.pause = true; if (Array.IndexOf(Environment.GetCommandLineArgs(), "-even") >= 0) { Time.captureDeltaTime = 1 / 30f; UnityEngine.Random.InitState(1); } /* -even: the same steps and the same chance every time, so pictures of two builds can be compared dot by dot */ } }
        public bool Keys => Array.IndexOf(Environment.GetCommandLineArgs(), "-keys") >= 0; public int Seed; public bool StayOnTitle; public bool Measuring => pc >= 0 || crowd > 0; bool win; int kl, stageSeen; float bossT; static int lap; static bool second => lap >= Mathf.Max(1, Num("-laps", 1)); string hitches = ""; readonly float[] left = new float[5]; string dir; int skill, shot; float every, speed, quit, from, next, wait, real; bool god; Bot bot; Game g; readonly List<float> frames = new List<float>(); readonly HashSet<string> seen = new HashSet<string>(); int peak; float quitReal = -1; string best = "";
        static string Arg(string n, string d) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : d; }
        static float Num(string n, float d) => float.Parse(Arg(n, d.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        public string Journal => Path.Combine(dir, "runs.txt"); public string Save => Path.Combine(dir, "night.save"); public string MetaPath => Path.Combine(dir, "night.meta"); public void Dress(Sim s) { string b = Arg("-blade", null); if (b != null) s.Outfit(b); s.SetHero(Hero); } public int Hero => (int)Num("-hero", 1); static bool booted; public bool Resume; // the player's own run and journal are never touched by a test
        public int Stage => lap > 0 ? 0 : (int)Num("-stage", 0);
        public int[] Route(Balance b, int seed) { int d = (int)Num("-detour", 0); if (d < 0) return Sim.Draw(b, seed); var r = Sim.Straight(b); if (d > 0) r[b.detours[d - 1].stage] = b.levels.Length + d - 1; return r; } // -detour 0: the usual cities, 1: through the first detour, -1: drawn as for a player
        public static Probe Make()
        {
            string d = Arg("-probe", null); if (d == null) return null; Directory.CreateDirectory(d); var a = Environment.GetCommandLineArgs(); bool old = Array.IndexOf(a, "-resume") >= 0, title = Array.IndexOf(a, "-title") >= 0, now = !booted && old && !title; if (!booted && !old) SaveFile.Delete(Path.Combine(d, "night.save")); booted = true;
            return new Probe { dir = d, skill = (int)Num("-skill", 2), every = Num("-every", 20), speed = Num("-speed", 1), quit = Num("-quitat", 120), from = Num("-from", 0), Seed = (int)Num("-seed", 1), crowd = (int)Num("-crowd", 0), god = Array.IndexOf(a, "-god") >= 0, win = Array.IndexOf(a, "-win") >= 0 || Array.IndexOf(a, "-die") >= 0, StayOnTitle = title, Resume = now };
        }
        public void Start(Game game) { g = game; Windowless(g.Cam); bot = new Bot(g.Sim, skill, Seed); int el = (int)Num("-element", -1); if (el >= 0) bot.Branch = el; bot.Prefer = Arg("-prefer", null); if (lap > 0) from = 0; if (from > 0) g.Sim.Time = from; int lv = (int)Num("-levels", 0); if (lv > 0) { g.Sim.LevelPoints = lv; g.Sim.Tick(.001f, default); bot.Step(0); }
            if (lap == 0) { foreach (var id in Arg("-give", "").Split(',', StringSplitOptions.RemoveEmptyEntries)) if (id.StartsWith("r_")) g.Sim.GiveReward(id); else if (Array.Exists(g.Sim.B.nodes, n => n.id == id)) g.Sim.Give(id); else { var x = id.Split(':'); for (int i = 0; i < (x.Length > 1 ? int.Parse(x[1]) : 3); i++) g.Sim.GiveCard(x[0]); } g.Sim.Coins += (int)Num("-coins", 0); g.Sim.ChestPoints += (int)Num("-chest", 0); int sh = (int)Num("-shop", -1); if (sh >= 0) g.Sim.Pos = g.Sim.Map.Shops[sh].Pos; } force = (int)Num("-event", 0); burst = Num("-burst", -1); next = StayOnTitle ? 5 : 3.5f; QualitySettings.vSyncCount = 0; Application.runInBackground = true; }
        bool still, forced; float after; int force; // -event 1..3: starts the lights out, the coin train or the golden zombie at once
        public void Place()
        {
            var s = g.Sim; if (second) return; var spot = Arg("-pos", null); if (spot != null) { var q = Array.ConvertAll(spot.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); still = true; s.Pos = new Vector2(q[0], q[1]); s.Yaw = g.Rig.Yaw = q[2]; s.Face = new Vector2(Mathf.Sin(q[2] * Mathf.Deg2Rad), Mathf.Cos(q[2] * Mathf.Deg2Rad)); } s.TramIn = Num("-tram", s.TramIn); float d = Num("-danger", -1), m = Num("-door", -1); bot.LeaveAt = Num("-leave", win ? 0 : Bot.ByFeel); if (d >= 0) s.Total = s.Time = d * s.Lv.rise * 60; if (m < 0) return;
            Vector2 out_ = s.Map.Door.Pos == default ? (s.Map.Spawn - s.DoorPos).normalized : -new Vector2(Mathf.Sin(s.Map.Door.Yaw * Mathf.Deg2Rad), Mathf.Cos(s.Map.Door.Yaw * Mathf.Deg2Rad)); if (Array.IndexOf(Environment.GetCommandLineArgs(), "-open") >= 0) { s.God = true; s.Pos = s.DoorPos; s.Tick(.01f, default); s.E[s.BossIndex].Hp = 0; s.Tick(.01f, default); s.Events.RemoveAll(e => e.Kind != Ev.DoorOpen); s.EN = 0; } still = true; s.Pos = s.DoorPos + out_ * m; s.Face = -out_; s.Yaw = g.Rig.Yaw = Mathf.Atan2(-out_.x, -out_.y) * Mathf.Rad2Deg;
        }
        public void Drive(float real, float dt)
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-perf") >= 0 && Perf(real)) return;
            if (crowd > 0) { Swarm(dt); return; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-parade") >= 0) { Parade(dt); return; }
            if (Num("-foes", -1) >= 0) { Drill(dt); return; }
            if (Num("-blow", 0) > 0) Blow((int)Num("-blow", 0));
            if (force > 0 && !forced && this.real > 7) forced = g.Sim.StartHappening(force); int n = Mathf.Max(1, Mathf.CeilToInt(speed * dt / .034f)); for (int i = 0; i < n && g.Sim.Phase == Phase.Running; i++) { g.Sim.God = god; var press = bot.Step(speed * dt / n); press.Jump |= hop && i == 0; press.Dash |= sprintNow && i == 0; if (still) press = default; g.Sim.Tick(speed * dt / n, press); } hop = sprintNow = false;
            float die = Num("-die", 0); if (die > 0) { if (!second && this.real > die) { g.Sim.PhoenixUsed = true; g.Sim.Hp = -99; g.Sim.Tick(.001f, default); } }
            else if (win && !second)
            {   // -win: through all the cities; the bot only has to land one hit on every boss, at the end she falls
                var q = g.Sim; if (q.BossIndex >= 0) { if ((bossT += real) > 6) q.E[q.BossIndex].Hp = 1; } else bossT = 0; if (q.BossAsleep && q.Danger > (q.Stage > 0 ? Num("-stay", 0) : .45f) && q.Time > 6) q.Pos = q.DoorPos; if (q.LastStage && q.BossDead && (after += real) > 7) { q.PhoenixUsed = true; q.Hp = -99; } if (q.DoorOpen && (after += real) > 6) q.Pos = q.DoorPos; if (stageSeen != q.Stage) { stageSeen = q.Stage; next = this.real + 2; after = 0; } if (q.DoorOpen && seen.Add("door" + q.Stage)) next = this.real + 1.6f;
            }
            var f = force > Sim.Blackout && g.Sim.Happening == force ? (g.Sim.EvPos - g.Sim.Pos).normalized : g.Sim.Face; float want = Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg; g.Rig.Yaw = Mathf.LerpAngle(g.Rig.Yaw, want, 1 - Mathf.Exp(-1.1f * real));
        }
        // -foes: the same few enemies always on one side of him, for pictures of an attack on the run
        void Drill(float dt)
        {
            var s = g.Sim; bool go = Array.IndexOf(Environment.GetCommandLineArgs(), "-go") >= 0; if (turn == 0) { turn = s.Yaw * Mathf.Deg2Rad; s.EN = 0; } if (go) turn += dt * .3f; var way = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
            s.God = true; s.EN = Mathf.Min(s.EN, 6); while (s.EN < 6) s.Add(s.EN % 3 == 0 ? 1 : 0, s.Pos, false); float a = turn + Num("-foes", 0) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var r = new Vector2(d.y, -d.x);
            for (int i = 0; i < 6; i++) { ref var e = ref s.E[i]; e.Pos = s.Pos + d * (Num("-far", 4.5f) + i / 3 * 1.4f) + r * (i % 3 - 1) * 1.3f; e.Hp = e.MaxHp = 1e6f; e.Push = default; }
            s.Tick(dt, new Input2 { Move = go ? way * Num("-slow", 1) : default, Jump = hop, Dash = sprintNow }); hop = sprintNow = false; if (!go) { s.Face = way; s.Yaw = turn * Mathf.Rad2Deg; } g.Rig.Yaw = turn * Mathf.Rad2Deg;
        }
        bool struck;
        void Blow(int mode)
        {
            var s = g.Sim; if (s.BossAsleep) { var p = s.Pos; s.Pos = s.DoorPos; s.Tick(.001f, default); s.Pos = p; } if (s.BossIndex < 0) return; s.E[0] = s.E[s.BossIndex]; s.BossIndex = 0; s.EN = 1; ref var e = ref s.E[0];
            if (bn == 0) { e.Mode = 0; e.ModeT = 0; e.Pos = s.DoorPos; } else if (!struck) { struck = true; e.Mode = mode; e.ModeT = 0; e.Struck = false; if (mode == 7) s.Warns.Add(new Warn { Pos = e.Pos, R = s.Chief.sweepR, Max = Sim.SweepLen * Sim.SweepAt }); }
        }
        // -close d: the lens d metres from her, -view a: degrees from her face. For pictures only.
        public void Aim(Camera cam)
        {
            var s = g.Sim; if (lens >= 0 && lens < s.EN) { var e = s.E[lens]; float tall = g.crowd.Tall(e); var m = new Vector3(e.Pos.x, s.Map.Height(e.Pos.x, e.Pos.y) + tall * .52f, e.Pos.y); cam.transform.position = m + Quaternion.Euler(0, e.Yaw + 25, 0) * new Vector3(0, tall * .15f, tall * 1.6f); cam.transform.rotation = Quaternion.LookRotation(m - cam.transform.position); cam.fieldOfView = 45; return; }
            float d = Num("-close", 0); if (d <= 0) return; var c = new Vector3(s.Pos.x, s.Map.Height(s.Pos.x, s.Pos.y) + s.Air + Num("-at", 1), s.Pos.y); cam.transform.position = c + Quaternion.Euler(0, s.Yaw + Num("-view", 30), 0) * new Vector3(0, .3f + d * .08f, d); cam.transform.rotation = Quaternion.LookRotation(c - cam.transform.position); cam.fieldOfView = 45;
        }
        // -parade: everybody of this city stands in a row before her and plays walk, blow and tricks; a picture of each. The rules stand still.
        int pose = -1, lens = (int)Num("-lens", -1), cuts; /* -lens i: the lens on the i-th enemy, with -blow 0 is the boss */ float poseT;
        void Parade(float dt)
        {
            var s = g.Sim; var second = Array.IndexOf(Environment.GetCommandLineArgs(), "-twins") < 0 ? null : Array.FindAll(GameAssets.I.crowds[s.Stage].twins, x => x.of != 4); int n = second?.Length ?? 4 + (s.Lv.extra?.Length ?? 0); // -twins: only the second bodies
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cuts") >= 0)
            {   // her blows one after another, three pictures of each, the last ones in the air
                Time.captureDeltaTime = 1 / 30f; s.EN = 0; if (real < 4) return; int at = cuts++ % 24, k = cuts / 24; if (k > 11) { quitReal = real; return; } s.Air = k > 9 ? 1.2f : 0; if (at == 0) s.Events.Add(new Event { Kind = Ev.Swing, A = s.Pos, V = s.Yaw, N = k % 4, B = new Vector2(k % 4 == 3 ? 360 : 150, 2.7f) }); if (at == 3 || at == 5 || at == 8) Snap($"cut{k:00}_{at}"); return;
            }
            if (pose < 0) { s.EN = 0; Vector2 f = s.Face, r = new Vector2(f.y, -f.x); for (int i = 0; i <= n; i++) { bool boss = i == n; int like = boss ? 4 : second?[i].of ?? i; s.Add(like < 5 ? like : 0, s.Pos + f * (boss ? 7.5f : 4) + r * (boss ? 0 : (i - (n - 1) / 2f) * 1.75f), false); if ((second == null ? i > 3 : like > 4) && !boss) s.SetRole(s.EN - 1, s.Lv.extra[second == null ? i - 4 : like - 5].role); ref var e = ref s.E[s.EN - 1]; e.Yaw = s.Yaw + 155; e.Scale = 1; if (second == null || boss) continue; e.Champion = second[i].champ; e.Id = 1000 * (i + 1); while (g.crowd.Body(e) != GameAssets.I.crowds[s.Stage].kinds.Length + Array.IndexOf(GameAssets.I.crowds[s.Stage].twins, second[i])) e.Id++; } pose = 0; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dead") >= 0)
            {   // -dead: everybody falls at once, four pictures of it
                if (real < 5) return; Time.captureDeltaTime = 1 / 30f; if (cuts++ == 0) { for (int i = 0; i <= n; i++) { var e = s.E[i]; s.Events.Add(new Event { Kind = Ev.Kill, A = e.Pos, V = e.Yaw, N = e.Type, K = s.LookOf(e), Id = e.Id, B = new Vector2(e.Scale, e.Champion ? 1 : 0) }); } s.EN = 0; }
                if (cuts % 8 == 0) Snap("dead" + cuts); if (cuts == 34) quitReal = real; return;
            }
            poseT += dt; for (int i = 0; i <= n; i++)
            {
                ref var e = ref s.E[i]; float a = s.Foe(e).attack; e.Anim += dt; e.Atk = 0; e.Mode = 0; if (Array.IndexOf(Environment.GetCommandLineArgs(), "-run") >= 0) e.Vel = new Vector2(Mathf.Sin(e.Yaw * Mathf.Deg2Rad), Mathf.Cos(e.Yaw * Mathf.Deg2Rad)) * s.Foe(e).speed; float[] at = { 0, .3f, .5f, .75f, .97f };
                if (pose < 5) { if (pose > 0) { if (e.Role == Sim.Leaper) { e.Mode = pose < 2 ? 1 : pose < 4 ? 2 : 3; e.ModeT = pose == 1 ? .4f : pose == 2 ? .3f : pose == 3 ? .6f : .2f; } else { e.Atk = a * at[pose]; if (e.Type == 4) { e.Mode = 1; e.ModeT = e.Atk; } } } } else if (pose == 5) { e.Mode = e.Type == 4 ? 3 : e.Role == Sim.Mime || e.Role == Sim.Doll ? 1 : 0; e.ModeT = .6f; } else if (pose == 6) { if (e.Type == 4) { e.Mode = 4; e.ModeT = .75f; } } else if (pose == 7 && e.Type == 4) e.Mode = -1;
            }
            if (poseT < .8f || real < 4) return; Snap(lens < 0 ? "pose" + pose : "near" + lens); poseT = 0; if (++pose <= 7) return; pose = 8; if (++lens > n) quitReal = real; else if (lens == n) for (int i = 0; i < n; i++) s.E[i].Pos -= s.Face * 30;
        }
        // -crowd: she runs in a wide ring and cuts, whoever falls is replaced at once by the mix of the tenth minute
        int crowd; float turn; double aliveSum, drawnSum, simMs, renderMs, waitMs; readonly List<float>[] part = { new List<float>(), new List<float>(), new List<float>(), new List<float>() }; Rng dice = new Rng(4);
        void Swarm(float dt)
        {
            var s = g.Sim; s.God = god; var w = s.B.waves[s.B.waves.Length - 1]; var f = s.Flow; bool first = turn == 0; crowd = Mathf.Min(crowd, Sim.MaxE - 20);
            for (int tries = 0; s.EN < crowd && f.VisitedCount > 0 && tries < 9000; tries++)
            {
                Vector2 p = f.Center(f.Visited[dice.Int(f.VisitedCount)]); float d = (p - s.Pos).magnitude; if (d > 38 || d < (first ? 4 : 15)) continue;
                float x = dice.F(), z = dice.F(); int t = 0; while (t < 3 && x > w.mix[t]) x -= w.mix[t++]; s.Add(t, p, false); s.SetRole(s.EN - 1, t == 1 && z < w.roles[0] ? Sim.Flanker : t == 0 && z < w.roles[1] ? Sim.Charger : t == 0 && z < w.roles[1] + w.roles[2] ? Sim.Bearer : 0);
            }
            bool nap = Array.IndexOf(Environment.GetCommandLineArgs(), "-nap") >= 0 && s.BossAsleep; if (nap) { s.Pos = s.DoorPos + (s.Map.Spawn - s.DoorPos).normalized * (s.WakeR + 1); s.Face = (s.DoorPos - s.Pos).normalized; }
            long at = System.Diagnostics.Stopwatch.GetTimestamp(); turn += dt * .45f; s.Tick(dt, new Input2 { Move = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) }); simMs = CrowdView.Since(at);
            var q = nap ? s.DoorPos - s.Pos : s.Face; g.Rig.Yaw = Mathf.LerpAngle(g.Rig.Yaw, Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-1.1f * dt));
        }
        // -gauge: how fast the standing foot slides over the street while she runs, and how far the light of a cut starts beyond the tip of the blade. Goes to gauge.txt
        readonly List<(Transform t, List<Vector3> p)> soles = new List<(Transform, List<Vector3>)>(); readonly List<float> slips = new List<float>(), gaps = new List<float>(), jumps = new List<float>(); bool swung; Vector3 tipWas; string gauge = ""; Vector3[] stood; float runs;
        void Gauge(float dt)
        {
            var s = g.Sim; var h = g.Hero; if (s.Phase != Phase.Running || dt <= 0) { stood = null; swung = false; return; }
            if (soles.Count == 0) foreach (var k in h.Root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (k.name == "See through") continue; var v = k.sharedMesh.vertices; var w = k.sharedMesh.boneWeights;
                foreach (var n in new[] { "Foot_L", "Foot_R" }) { int b = Array.FindIndex(k.bones, x => x && x.name == n); if (b < 0) continue; var l = new List<Vector3>(); for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == b && w[i].weight0 > .6f) l.Add(v[i]); if (l.Count < 20) continue; float low = l.Min(x => x.y); var bind = k.sharedMesh.bindposes[b]; soles.Add((k.bones[b], l.Where(x => x.y < low + .03f).Select(x => bind.MultiplyPoint3x4(x)).ToList())); }
            }
            float street = h.Ground.y; bool go = s.Grounded && s.DashT <= 0 && s.Vel.magnitude > 5; runs = go ? runs + dt : 0; var now = new List<Vector3>(); foreach (var (t, l) in soles) foreach (var x in l) now.Add(t.TransformPoint(x)); int from = 0;
            if (stood != null && runs > .3f) foreach (var (t, l) in soles)
            {   // the lowest point of a sole that stands: it should not move at all
                int c = from; for (int i = from; i < from + l.Count; i++) if (stood[i].y < stood[c].y) c = i; from += l.Count; if (stood[c].y > street + .03f || now[c].y > street + .04f) continue; var d = now[c] - stood[c]; d.y = 0; slips.Add(d.magnitude / dt);
            }
            if (h.HasBlade) { var tip = h.Root.InverseTransformPoint(h.Tip); if (swung && !h.Cutting) { jumps.Add((tip - tipWas).magnitude); gauge += $"{real:0.000} {h.Cut} is over, the tip moves {(tip - tipWas).magnitude:0.00} m in this frame\n"; } swung = h.Cutting; tipWas = tip; }
            stood = now.ToArray(); if (h.HasBlade && g.Fx.Cut(out float inner)) { var d = h.Tip - h.Root.position; d.y = 0; gaps.Add(inner - d.magnitude); gauge += $"{real:0.000} {h.Cut} tip {d.magnitude:0.00} light from {inner:0.00} speed {s.Vel.magnitude:0.0}\n"; }
        }
        string Gauged() { float Q(List<float> l, float q) { l.Sort(); return l.Count == 0 ? -1 : l[(int)(q * (l.Count - 1))]; } return $"foot slides, m/s: median {Q(slips, .5f):0.00} p90 {Q(slips, .9f):0.00} of {slips.Count} moments\nlight starts beyond the tip, m: median {Q(gaps, .5f):0.00} p10 {Q(gaps, .1f):0.00} p90 {Q(gaps, .9f):0.00} of {gaps.Count}\nblade jumps when a cut ends, m: median {Q(jumps, .5f):0.00} worst {Q(jumps, 1):0.00} of {jumps.Count}\n" + gauge; }
        // -perf: fill the street, freeze it, then switch one feature off at a time and write what each costs
        static readonly string[] Cases = { "all", "no msaa", "no shadows", "no crowd", "no city", "half resolution", "no silhouette", "no heroine", "no her outline", "no her shadow", "whole body", "posed once", "no her body", "no post", "no hud", "one cascade" }; int pc = -1; float pt; readonly List<List<float>> cpu = new List<List<float>>(), gpu = new List<List<float>>(), all = new List<List<float>>(); readonly FrameTiming[] ft = new FrameTiming[1]; GameObject[] city;
        public static bool NoCrowd, Whole = Array.IndexOf(Environment.GetCommandLineArgs(), "-whole") >= 0;
        int[] only; GameObject still3; // -cases 0,7,11: only these
        bool Perf(float real)
        {
            int first = (int)Num("-first", 0); only ??= Array.ConvertAll(Arg("-cases", "").Split(',', StringSplitOptions.RemoveEmptyEntries), int.Parse); if (pc < 0) { if (g.Sim.EN < 140 && this.real < 60) return false; pc = 0; pt = 0; for (int i = 0; i < Cases.Length; i++) { cpu.Add(new List<float>()); gpu.Add(new List<float>()); all.Add(new List<float>()); } }
            var rp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; int k = pc % Cases.Length; if (k > 0 && k < first || only.Length > 0 && Array.IndexOf(only, k) < 0) { pc++; if (pc < Cases.Length * 6) return true; } if (pt == 0) Apply(rp, k); pt += real; FrameTimingManager.CaptureFrameTimings();
            if (pt > .35f) { all[k].Add(real * 1000); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { cpu[k].Add((float)ft[0].cpuMainThreadFrameTime); gpu[k].Add((float)ft[0].gpuFrameTime); } }
            if (pt < 1) return true; pt = 0; if (++pc < Cases.Length * 6) return true; // six short rounds, so a busy moment on the Mac hits every case alike
            string t = $"zombies {g.Sim.EN}\n"; float Q(List<float> l, float q) { if (l.Count == 0) return 0; l.Sort(); return l[(int)(q * (l.Count - 1))]; }
            for (k = 0; k < Cases.Length; k++) t += $"{Cases[k],-16} frame p25 {Q(all[k], .25f):0.00} median {Q(all[k], .5f):0.00} p95 {Q(all[k], .95f):0.00} | cpu {Q(cpu[k], .5f):0.00} | gpu p25 {Q(gpu[k], .25f):0.00} median {Q(gpu[k], .5f):0.00}\n";
            File.WriteAllText(Path.Combine(dir, "perf.txt"), t); quitReal = this.real; return true;
        }
        string Split()
        {
            if (crowd == 0 || frames.Count == 0) return ""; string t = Hz > 0 ? $"late {late} of {beats}, over 20 ms {frames.Count(x => x > 20)}\n" : ""; t += $"crowd {crowd} alive {aliveSum / frames.Count:0} drawn {drawnSum / frames.Count:0}\n"; string[] names = { "sim", "crowd view", "render cpu", "gpu wait" };
            for (int i = 0; i < 4; i++) { var l = part[i]; l.Sort(); t += $"{names[i],-11} median {l[l.Count / 2]:0.00} p95 {l[(int)(l.Count * .95f)]:0.00}\n"; } return t; // gpu wait: how long the processor stood after handing the picture over
        }
        void Apply(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset rp, int k)
        {
            rp.msaaSampleCount = k == 1 ? 1 : 4; rp.shadowDistance = k == 2 ? 0 : 52; NoCrowd = k == 3; Whole = k == 10; rp.shadowCascadeCount = k == 15 ? 1 : 2; g.Cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = k != 13; foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include)) c.enabled = k != 14;
            if (still3) UnityEngine.Object.Destroy(still3); if (k == 11) { still3 = new GameObject("still"); foreach (var r in g.Hero.Root.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); r.BakeMesh(m, true); var o = new GameObject("p"); o.transform.SetParent(still3.transform); o.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); o.transform.localScale = r.transform.lossyScale; o.AddComponent<MeshFilter>().sharedMesh = m; var q = o.AddComponent<MeshRenderer>(); q.sharedMaterials = r.sharedMaterials; q.shadowCastingMode = r.shadowCastingMode; } }
            foreach (var r in g.Hero.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { bool copy = r.name == "See through"; r.enabled = k != 7 && k != 11 && (k != 6 || !copy); if (copy) continue; r.sharedMaterial.SetShaderPassEnabled("SRPDefaultUnlit", k != 8); r.sharedMaterial.SetShaderPassEnabled("UniversalForward", k != 12); r.shadowCastingMode = k == 9 ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; } g.SetScale(); if (k == 5) rp.renderScale *= .5f;
            city ??= Array.ConvertAll(Array.FindAll(UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude), r => r.sharedMaterial && r.sharedMaterial.name.StartsWith("City")), r => r.gameObject); foreach (var c in city) c.SetActive(k != 4);
        }
        public void Choices(float dt) { if (g.Sim.Phase != Phase.Cards && g.Sim.Phase != Phase.Shop) return; string lay = Arg("-card", null); if (lay != null && g.Sim.Phase == Phase.Cards && g.Sim.Cards.Count > 1 && seen.Add("lay")) { int buff = Array.FindIndex(g.Sim.B.buffs, b => b.id == lay); g.Sim.Cards[1] = buff >= 0 ? new Card { Kind = 5, Index = buff, Value = g.Sim.B.buffs[buff].add } : new Card { Kind = 4, Index = Array.FindIndex(g.Sim.B.weapons, w => w.id == lay), Rarity = 3, U1 = (int)Num("-up", 2), U2 = 1 }; g.Hud.Fresh(); } wait += dt; if (wait < (seen.Contains(g.Sim.Phase + "x") ? .15f : 1.4f)) { if (wait > 1.1f && Begin == 0 && seen.Add(g.Sim.Phase.ToString())) Snap(g.Sim.Phase.ToString()); return; } seen.Add(g.Sim.Phase + "x"); wait = 0; if (crowd > 0) { if (g.Sim.Phase == Phase.Cards) g.Sim.Pick(0); else g.Sim.LeaveShop(); } else bot.Step(0); }
        // -keys: the real keyboard and mouse path, with key events queued into the input system. Use with -title
        int bn, dashes; float burst = -1; bool hop, sprintNow; float kt, stam, peak1; Vector2 at; static int ks; static string keys = "", before; // the test goes on after the menu
        void K(params Key[] k) { InputSystem.QueueStateEvent(Keyboard.current ?? InputSystem.AddDevice<Keyboard>(), new UnityEngine.InputSystem.LowLevel.KeyboardState(k)); }
        void Say(string what, bool ok) { keys += (ok ? "ok   " : "FAIL ") + what + "\n"; File.WriteAllText(Path.Combine(dir, "keys.txt"), keys); }
        public void Press(float dt)
        {
            var s = g.Sim; peak1 = Mathf.Max(peak1, s.Air); if (s.DashT > 0) dashes++; if (ks == 23 && Keyboard.current.spaceKey.wasPressedThisFrame) g.Hud.Pick(0); /* the interface takes a card before the game reads the same key */ if (g.Leaving || (kt += dt) < (ks == 0 || real < 2 ? 3 : .5f)) return; kt = 0;
            switch (ks++)
            {
                case 0: K(Key.Enter); break;
                case 1: Say("Enter starts the run", g.State == Game.St.Play); K(Key.W); at = s.Pos; break;
                case 2: Say("W runs forward, into the picture", s.Pos.y - at.y > 1); at = s.Pos; K(Key.D); break;
                case 3: Say("D runs right", s.Pos.x - at.x > 1); stam = s.Stamina; K(Key.D, Key.LeftShift); break;
                case 4: Say("Shift dashes and spends stamina", s.Stamina < stam - 5); K(); break;
                case 5: peak1 = 0; dashes = 0; K(Key.Space); break;
                case 6: Say($"Space jumps ({peak1:0.00} m) and does not dash", peak1 > .5f && dashes == 0); K(); kt = -.6f; break;
                case 7: Say("she lands", s.Air == 0 && s.Grounded); break;
                case 8: K(); break;
                case 9: at = s.Pos; break;
                case 10: Say("no keys, she stands", (s.Pos - at).magnitude < .1f); K(Key.Tab); break;
                case 11: Say(s.B.shops ? "Tab opens the sword shelf" : "Tab shows what is collected", g.State == (s.B.shops ? Game.St.Grid : Game.St.Paused)); Snap("grid"); K(); break;
                case 12: K(Key.Tab); break;
                case 13: Say("Tab closes it", g.State == Game.St.Play); K(Key.Escape); break;
                case 14: Say("Esc pauses", g.State == Game.St.Paused); stam = s.Time; Snap("pause"); K(); break;
                case 15: Say("time stands still in pause", s.Time == stam); K(Key.Escape); break;
                case 16: Say("Esc continues", g.State == Game.St.Play); K(); break;
                case 17: s.Gems.Add(new Gem { Pos = s.Pos, Xp = 10 }); break;
                case 18: Say("level gives cards", s.Phase == Phase.Cards); kt = -1; break;
                case 19: kl = s.LevelPoints; K(Key.Digit2); break;
                case 20: K(); break;
                case 21: Say("key 2 takes a card", s.Phase != Phase.Cards || s.LevelPoints < kl); while (s.Phase == Phase.Cards) s.Pick(0); s.LevelPoints = 1; kt = -1; break;
                case 22: peak1 = 0; K(Key.Space); break;
                case 23: K(); break;
                case 24: Say("a card taken with Space does not make her jump", s.Phase == Phase.Running && peak1 == 0); while (s.Phase == Phase.Cards) s.Pick(0); for (int i = 0; i < s.EN; i++) s.E[i].Hp = -999; if (!s.B.shops) { foreach (var id in new[] { "fire", "fire", "orbit", "b_hp", "b_crit" }) s.GiveArm(id); s.LevelPoints = 1; kt = -1.2f; break; }
                    if (s.Map.Shops.Count == 0) { quitReal = real; break; } s.Coins = 500; s.Pos = s.Map.Shops[1].Pos; kt = -1.2f; break;
                case 25 when !s.B.shops: Say("a new level gives cards, no shops on the map", s.Phase == Phase.Cards && s.Map.Shops.Count == 0); kt = -.6f; s.Cards[1] = new Card { Kind = 4, Index = Sim.Flame, Rarity = 1, U1 = 1, Trick = Array.FindIndex(s.B.nodes, n => n.id == "f3") }; g.Hud.Fresh(); break;
                case 26 when !s.B.shops: Snap("cards"); K(Key.Digit2); break;
                case 27 when !s.B.shops: Say("key 2 takes the fire card", s.Has("f3")); K(); while (s.Phase == Phase.Cards) s.Pick(0); Say("the run goes on", s.Phase == Phase.Running && g.State == Game.St.Play); if (s.EN < 5) for (int i = 0; i < 6; i++) s.Add(0, s.DoorPos + Vector2.up * i, false); s.Hp = 41; s.LevelPoints = 0; break;
                case 25: Say("walking up to the counter opens the shop", s.Phase == Phase.Shop && g.Hud.Open("shop")); Snap("shop"); g.Hud.BuyNode("f1"); break;
                case 26: Say("a click buys fire and takes the coins", s.Has("f1") && s.Coins < 500); Snap("bought"); K(Key.Escape); break;
                case 27: Say("Esc leaves the shop, not into pause", s.Phase == Phase.Running && g.State == Game.St.Play); K(); if (s.EN < 5) for (int i = 0; i < 6; i++) s.Add(0, s.DoorPos + Vector2.up * i, false); s.Hp = 41; s.LevelPoints = 0; break;
                case 28: K(Key.Escape); break;
                case 29: K(); before = Mark(s); Snap("pause_saved"); Press("Головне меню"); break;
                case 30: Say("the menu offers to go on: " + g.SavedText, g.State == Game.St.Title && g.Saved != null); Snap("menu_saved"); Press("Почати ніч"); break;
                case 31: Say("a new night asks first, the run is still there", g.State == Game.St.Title && !g.Leaving && File.Exists(Save)); Snap("menu_sure"); K(Key.Enter); break;
                case 32: K(); Say($"Enter goes on: {before}, now {Mark(s)}, {s.EN} around", g.State == Game.St.Play && Same(before, Mark(s)) && s.EN > 5); Snap("resumed"); break;
                case 33: s.Hp = -99; kt = -2.4f; break;
                case 34: Say("the end of the night takes the save away", s.Phase == Phase.Lost && g.Hud.Open("end") && !File.Exists(Save)); Snap("end_stars"); int stars = g.Meta.Stars; Say("even a short night gives stars, they are kept", stars >= 10 && Meta.Load(MetaPath).Stars == stars); Press("Головне меню"); kt = -1.5f; break;
                case 35: Say("the menu knows the stars", g.State == Game.St.Title && g.Meta.Stars >= 10); Press("Нагороди"); kt = -.5f; break;
                case 36: Snap("prizes"); Say("the first look can be opened after the first night", g.Meta.Buy(Array.Find(s.B.prizes, p => p.id == "look_neon")) && Meta.Load(MetaPath).Look == "look_neon"); g.Hud.ShowPrizes(); kt = -.5f; break;
                case 37: Snap("prizes_neon"); quitReal = real + .5f; break;
            }
        }
        // health, level, coins, kills, bought, city, minutes
        static string Mark(Sim s) => FormattableString.Invariant($"{s.Hp:0} {s.Level} {s.Coins} {s.Kills} {s.Bought} {s.Stage} {s.Total:0}");
        static bool Same(string a, string b) { var x = a.Split(' '); var y = b.Split(' '); for (int i = 0; i < x.Length; i++) if (Mathf.Abs(int.Parse(x[i]) - int.Parse(y[i])) > (i == 0 || i == 6 ? 4 : i == 3 ? 3 : 0)) return false; return true; }
        static void Press(string label) { foreach (var b in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude)) { var t = b.GetComponentInChildren<TMPro.TMP_Text>(); if (t && t.text == label && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return; } } }
        void Snap(string n) => Photo($"{shot++ + lap * 50:00}_{n}.png");
        // -batchmode: no window at all. The camera and the interface draw into a texture and pictures are read from it.
        // -title -begin s: the night is started from the menu after s seconds and no pictures are taken (writing one takes 0.1 s); the report names the five slowest frames of the first minute after the button.
        static float Begin => Num("-begin", 0); float begun = -1; int sweeps; double wasRender, wasWait; readonly List<(float ms, float at, string why)> slow = new List<(float, float, string)>();
        void Opening()
        {
            if (begun >= 0 && real - begun < 60) { float ms = Time.unscaledDeltaTime * 1000; slow.Add((ms, real - begun, $"draw {wasRender:0} wait {wasWait:0} rest {ms - wasRender - wasWait:0} gc {GC.CollectionCount(0) - sweeps} foes {g.Sim.EN}")); }
            sweeps = GC.CollectionCount(0); wasRender = renderMs; wasWait = waitMs; if (begun < 0 && real > Begin) { begun = real; g.Begin(); }
        }
        string Slowest() { if (slow.Count == 0) return ""; slow.Sort((x, y) => y.ms.CompareTo(x.ms)); return "\nslowest after the button: " + string.Join("; ", slow.GetRange(0, Mathf.Min(5, slow.Count)).ConvertAll(x => $"{x.ms:0} ms at {x.at:0.00} s ({x.why})")); }
        // -flow: two pictures on their way, as in a window. Without it the graphics chip stands idle while the processor works, may slow its clock, and the times jump between 12 and 24 ms.
        static readonly bool Flow = Array.IndexOf(Environment.GetCommandLineArgs(), "-flow") >= 0; readonly Queue<UnityEngine.Rendering.AsyncGPUReadbackRequest> onway = new Queue<UnityEngine.Rendering.AsyncGPUReadbackRequest>();
        static readonly double Hz = Num("-hz", 0); double beat; int late, beats; // -hz 60, with -flow: a new picture only on the beat of a 60 Hz screen; late = how many beats were missed
        static RenderTexture rt; Texture2D page, pixel;
        void Photo(string name)
        {
            string path = Path.Combine(dir, name); if (!rt) { ScreenCapture.CaptureScreenshot(path); return; }
            var old = RenderTexture.active; RenderTexture.active = rt; if (!page) page = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); page.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); page.Apply(); RenderTexture.active = old; File.WriteAllBytes(path, page.EncodeToPNG());
        }
        public void Windowless(Camera cam)
        {
            if (!Application.isBatchMode) return; if (!rt) rt = new RenderTexture((int)Num("-screen-width", 1920), (int)Num("-screen-height", 1080), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 }; cam.targetTexture = rt; g.SetScale(); if (Array.IndexOf(Environment.GetCommandLineArgs(), "-even") < 0) g.Hud.DrawInto(cam); /* the interface lives by the real clock */
        }
        public void Frame(Game game, int drawn)
        {
            if (rt) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Canvas.ForceUpdateCanvases(); g.Cam.Render(); renderMs = CrowdView.Since(t0); t0 = System.Diagnostics.Stopwatch.GetTimestamp(); if (Flow) { onway.Enqueue(UnityEngine.Rendering.AsyncGPUReadback.Request(rt, 0, 0, 1, 0, 1, 0, 1)); if (onway.Count > 2) onway.Dequeue().WaitForCompletion(); } else { var old = RenderTexture.active; RenderTexture.active = rt; if (!pixel) pixel = new Texture2D(1, 1, TextureFormat.RGB24, false); pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = old; } waitMs = CrowdView.Since(t0); } // without a window nothing is drawn by itself; reading a pixel waits for the graphics chip, so times stay honest
            if (Hz > 0) { double now = Time.realtimeSinceStartupAsDouble; if (now > beat + .0005) { late++; beat += Math.Ceiling((now - beat) * Hz) / Hz; } double left = beat - now; if (left > .002) System.Threading.Thread.Sleep((int)(left * 1000) - 1); while (Time.realtimeSinceStartupAsDouble < beat) { } beat += 1 / Hz; beats++; }
            real += Game.Step; var s = g.Sim; peak = Mathf.Max(peak, s.EN); left[s.Stage] = s.Total; if (real > 4 && s.Phase == Phase.Running) { frames.Add(Time.unscaledDeltaTime * 1000); if (crowd > 0) { part[0].Add((float)simMs); part[1].Add((float)CrowdView.Ms); part[2].Add((float)renderMs); part[3].Add((float)waitMs); aliveSum += s.EN; drawnSum += drawn; } } if (real > .5f && s.Phase == Phase.Running && (burst < 0 || bn == 0)) { if (Time.unscaledDeltaTime > .06f) hitches += $" {real:0.0}s:{Time.unscaledDeltaTime * 1000:0}ms"; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-gauge") >= 0) Gauge(Time.deltaTime);
            if (burst > real && s.BossIndex >= 0 && s.E[s.BossIndex].Mode == (int)Num("-mode", -9)) burst = 0;
            if (burst > real && s.TramAt >= Num("-when", 1e9f)) burst = 0; // -tram s: the first tram leaves after s seconds; -when m, with -burst 99: the pictures begin when its front has gone m metres
            if (burst > real && s.Icy) { float c = Num("-chill", -1); if (c >= 0) { s.Chill = c; Array.Clear(s.LampUp, 0, s.LampUp.Length); } if (Array.IndexOf(Environment.GetCommandLineArgs(), "-lit") >= 0) { Array.Fill(s.LampT, s.B.frost.burn); s.SnuffT = .4f; } } // winter square, until the pictures begin: -chill 0..1: so cold is she, and she lights nothing; -lit: every lantern burns and the boss waits with blowing one out
            if (burst > real && real > 6 && s.Parcels.Exists(p => p.By > 0) && Array.IndexOf(Environment.GetCommandLineArgs(), "-raid") >= 0) burst = 0;
            if (burst >= 0 && real > burst && s.Phase == Phase.Running) { Time.captureDeltaTime = 1 / 30f; if (bn == 2 || bn == 11) hop = Array.IndexOf(Environment.GetCommandLineArgs(), "-jump") >= 0; if (bn == 5) sprintNow = Array.IndexOf(Environment.GetCommandLineArgs(), "-dash") >= 0; int many = (int)Num("-shots", 24); if (bn < many) Photo($"burst_{bn:00}.png"); if (bn++ == many) { Time.captureDeltaTime = 0; quitReal = real + .5f; burst = -1; } }
            if (second && real > 9 && quitReal < 0) { Snap("restarted"); quitReal = real + 1; }
            if (Begin > 0) Opening(); else if (StayOnTitle && !Keys && real > 7 && seen.Add("setup")) g.Hud.OpenSetup();
            if (real >= next && Begin == 0 && (s.Phase == Phase.Running || StayOnTitle)) { next = real + every / Mathf.Max(1, speed); Snap("t" + (int)s.Time + "_z" + s.EN); }
            if (g.Hud.Open("end") && g.EndAge > 3 && seen.Add("end")) { Snap("end"); if (win && !second) { lap++; string l = $"run {lap}: {s.Phase}, city {s.Stage + 1}, level {s.Level}, kills {s.Kills}, bought {s.Bought}; "; File.WriteAllText(Path.Combine(dir, "win.txt"), l); Press("Ще раз"); } else quitReal = real + 1; }
            if (quitReal < 0 && real > quit) quitReal = real; if (quitReal < 0 || real < quitReal) return;
            frames.Sort(); float P(float q) => frames.Count == 0 ? 0 : frames[(int)(q * (frames.Count - 1))]; float sum = 0; foreach (var x in frames) sum += x;
            string way = ""; for (int c = 0; c <= s.Stage; c++) way += $" city {c + 1}: {(left[c] - (c > 0 ? left[c - 1] : 0)) / 60:0.0} min,"; string by = s.LastHurt < 0 ? "-" : Game.HurtNames[s.LastHurt];
            if (slips.Count > 0) File.WriteAllText(Path.Combine(dir, "gauge.txt"), Gauged());
            File.WriteAllText(Path.Combine(dir, "report.txt"), $"run {s.Total / 60:0.0} min,{way} end {(s.Phase == Phase.Lost ? "fell" : s.Phase.ToString())} in city {s.Stage + 1} at danger {s.Danger:0.00}, last blow {by}, element {bot.Branch}, seed {Seed}, blade +{s.Rank("core") - 1}\nphase {s.Phase} city {s.Stage + 1} time {s.Time:0} coins {s.CoinsEarned} bought {s.Bought} deliveries {s.Deliveries} level {s.Level} kills {s.Kills} zombies now {s.EN} peak {peak}\nframes {frames.Count} avg {sum / Mathf.Max(1, frames.Count):0.00} ms median {P(.5f):0.00} p95 {P(.95f):0.00} p99 {P(.99f):0.00} max {P(1):0.00}\n{g.Cam.pixelWidth}x{g.Cam.pixelHeight} {SystemInfo.graphicsDeviceName} {SystemInfo.batteryStatus} sounds {AudioHub.Played} listener volume {AudioListener.volume} paused {AudioListener.pause}\nhitches{hitches}{Slowest()}\n{Split()}"); quitReal = 1e9f; Application.Quit();
        }
    }
}

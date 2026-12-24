using System.Linq;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Night
{
    // Every screen of the game. All text is simple Ukrainian.
    public class Hud
    {
        readonly Game g; readonly Canvas canvas; Sim S => g.Sim; readonly Dictionary<string, RectTransform> screens = new Dictionary<string, RectTransform>(); string shown; float shownAt;
        Image spell, hp, hpGhost, st, xp, bossBar, hurt, fade, questArrow; TextMeshProUGUI hpT, lvl, time, goal, kills, banner, questT, bossT, hint, dashT; RectTransform bossBox, questBox, map, mapPin, bannerBox, trackBox, hintBox, setup, bars1, bars2, nameBox; TextMeshProUGUI trackT, hintKey; RawImage mapImg; readonly List<Image> skillIcons = new List<Image>(); readonly List<TextMeshProUGUI> skillLv = new List<TextMeshProUGUI>();
        RectTransform cardsRoot; TextMeshProUGUI cardsTitle, rerollT, endTitle, endText, dangerT, lootT, pauseT; RectTransform endRows, meter, goalBox; readonly Image[] dangerBar = new Image[5]; int stepShown; bool doorLeft; float meterPop; Button reroll, skip; TextMeshProUGUI skipT, banT; float bannerAt = -99, hpShown = 1, xpShown; 
        readonly List<RectTransform> cardRects = new List<RectTransform>();
        static readonly Vector2 C = Vector2.one / 2, TL = new Vector2(0, 1), TR = Vector2.one, T = new Vector2(.5f, 1), B = new Vector2(.5f, 0), BL = Vector2.zero, BR = new Vector2(1, 0);

        public Hud(Game game, Camera uiCam)
        {
            g = game; stepShown = S.DangerStep; var o = new GameObject("Hud", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); canvas = o.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = o.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
            BuildHud(); BuildTitle(); BuildCards(); BuildShop(); BuildPause(); BuildEnd(); BuildIntro();
            fade = Ui.Img(Ui.Fill(canvas.transform, "fade"), null, Pal.Ink); foreach (var r in screens.Values) r.gameObject.SetActive(false);
        }
        public void DrawInto(Camera cam) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = cam.nearClipPlane + .02f; canvas.sortingOrder = 100; } // tests without a window
        RectTransform Screen(string n) { var r = Ui.Fill(canvas.transform, n); screens[n] = r; return r; }
        void Dim(RectTransform r, float a) { var i = Ui.Img(Ui.Fill(r, "dim"), null, Pal.Hex("#0f0d1c", a)); i.raycastTarget = true; }
        Image Bar(Transform p, Vector2 anchor, Vector2 pos, Vector2 size, Color c, out Image ghost)
        {
            var back = Ui.Box(p, "bar", anchor, pos, size); Ui.Img(back, "bar_back", Color.white, true); Image F(Color k) { var r = Ui.Fill(back, "fill"); r.offsetMin = new Vector2(5, 5); r.offsetMax = new Vector2(-5, -5); var i = Ui.Img(r, "bar_fill", k); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }
            ghost = F(Pal.Cream * new Color(1, 1, 1, .7f)); return F(c);
        }
        readonly Image[] pips = new Image[6], pipsBack = new Image[6];
        void BuildHud()
        {
            var r = Screen("hud"); spell = Ui.Img(Ui.Fill(r, "spell"), null, new Color(0, 0, 0, 0)); hurt = Ui.Img(Ui.Fill(r, "hurt"), "vignette_hurt", new Color(1, 1, 1, 0)); frost = Ui.Img(Ui.Fill(r, "frost"), "vignette_frost", new Color(1, 1, 1, 0));
            xp = Bar(r, T, new Vector2(0, -8), new Vector2(1880, 26), Pal.Xp, out var gx); gx.gameObject.SetActive(false);
            var hpF = Bar(r, TL, new Vector2(118, -52), new Vector2(430, 42), Pal.Danger, out hpGhost); hp = hpF; hpT = Ui.Text(hp.transform.parent, "", 24, Pal.Cream, C, Vector2.zero, new Vector2(400, 36), bold: true);
            st = Bar(r, TL, new Vector2(118, -98), new Vector2(330, 26), Pal.Yellow, out var gs); gs.gameObject.SetActive(false); 
            for (int i = 0; i < pips.Length; i++) { pipsBack[i] = Ui.Icon(r, "dot", TL, new Vector2(462 + i * 18, -111), 17, Pal.Hex("#6a5f96", .9f)); pips[i] = Ui.Icon(r, "dot", TL, new Vector2(462 + i * 18, -111), 14, Pal.Yellow); } // free dashes, filled when ready
            Ui.Icon(r, "hex_on", TL, new Vector2(66, -84), 104); lvl = Ui.Text(r, "1", 40, Pal.Cream, TL, new Vector2(66, -82), new Vector2(100, 60), bold: true);
            goalBox = Ui.Box(r, "goal", T, new Vector2(0, -95), new Vector2(800, 112), C); Ui.Img(goalBox, "bar_back", new Color(1, 1, 1, .85f), true); meter = Ui.Box(r, "danger", T, new Vector2(0, -76), new Vector2(760, 60), C); goal = Ui.Text(r, "", 25, Pal.Moon, T, new Vector2(0, -128), new Vector2(800, 34));
            time = Ui.Text(meter, "0:00", 24, Pal.Dim, C, new Vector2(-290, 14), new Vector2(170, 32)); dangerT = Ui.Text(meter, "", 32, Pal.Good, C, new Vector2(0, 15), new Vector2(400, 40), bold: true); lootT = Ui.Text(meter, "", 24, Pal.Yellow, C, new Vector2(290, 14), new Vector2(190, 32), bold: true);
            for (int i = 0; i < 5; i++) { var seg = Ui.Box(meter, "step", C, new Vector2((i - 2) * 96, -17), new Vector2(92, 16)); Ui.Img(seg, null, Pal.Hex("#3d3560", .9f)); var f = Ui.Img(Ui.Fill(seg, "fill"), "bar_fill", Danger[i + 1]); f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; dangerBar[i] = f; }
            var m = Ui.Box(r, "map", TR, new Vector2(-34, -52), Vector2.one * 230); var mask = Ui.Box(m, "mask", C, Vector2.zero, Vector2.one * 214); Ui.Img(mask, "dot", Color.white); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; map = Ui.Box(mask, "turn", C, Vector2.zero, Vector2.one * 214); mapImg = Ui.Fill(map, "img").gameObject.AddComponent<RawImage>(); mapImg.raycastTarget = false; mapPin = Ui.Icon(mask, "icon_moon", C, Vector2.zero, 40).rectTransform; Ui.Icon(mask, "icon_arrow", C, Vector2.zero, 30, Pal.Yellow); Ui.Icon(m, "ring_white", C, Vector2.zero, 234, Pal.Violet);
            Ui.Img(Ui.Box(r, "kills", TR, new Vector2(-140, -318), new Vector2(250, 62), C), "brush_line", Pal.Hex("#14121f", .72f)); Ui.Icon(r, "icon_skull", TR, new Vector2(-200, -318), 46); kills = Ui.Text(r, "0", 34, Pal.Cream, TR, new Vector2(-98, -318), new Vector2(150, 44), TextAlignmentOptions.Left, true);
            Ui.Img(Ui.Box(r, "coins", TR, new Vector2(-140, -388), new Vector2(250, 62), C), "brush_line", Pal.Hex("#14121f", .72f)); coinIcon = Ui.Icon(r, "icon_coin", TR, new Vector2(-200, -388), 46); coins = Ui.Text(r, "0", 34, Pal.Yellow, TR, new Vector2(-98, -388), new Vector2(150, 44), TextAlignmentOptions.Left, true);
            for (int i = 0; i < S.B.deck.chests && !S.B.shops; i++) chestPins.Add(Ui.Icon(mask, "icon_chest", C, Vector2.zero, 30));
            tramPin = Ui.Icon(mask, "icon_bell", C, Vector2.zero, 34, Pal.Yellow);
            for (int i = 0; i < 4; i++) { shopPins.Add(Ui.Icon(mask, i < 3 ? "icon_shop" : "icon_door", C, Vector2.zero, i < 3 ? 34 : 44)); arrows.Add(new Arrow(r, i < 3 ? "icon_shop" : "icon_door", i < 3 ? "Крамниця" : "Двері")); }
            bossArrow = new Arrow(r, "icon_skull", "Бос"); lampArrow = new Arrow(r, "icon_lantern", "Ліхтар"); if (S.Icy) for (int i = 0; i < Lanterns.At.Length; i++) lampPins.Add(Ui.Icon(mask, "icon_lantern", C, Vector2.zero, 32));
            if (S.B.shops) for (int i = 0; i < S.B.skills.Length; i++) { var ic = Ui.Icon(r, "icon_" + S.B.skills[i].icon, BL, new Vector2(54 + i * 68, 58), 62); skillIcons.Add(ic); skillLv.Add(Ui.Text(ic.transform, "", 24, Pal.Yellow, BR, new Vector2(-8, 10), new Vector2(40, 30), bold: true)); }
            if (!S.B.shops) have = Ui.Box(r, "have", BL, new Vector2(20, 20), Vector2.one);
            questBox = Ui.Box(r, "quest", C, Vector2.zero, Vector2.one * 90, C); questArrow = Ui.Icon(questBox, "icon_arrow", C, Vector2.zero, 50, Pal.Yellow); Ui.Img(Ui.Box(questBox, "back", C, new Vector2(0, -62), new Vector2(170, 64), C), "brush_line", Pal.Hex("#14121f", .7f)); questT = Ui.Text(questBox, "", 24, Pal.Cream, C, new Vector2(0, -62), new Vector2(200, 56), bold: true);
            bossBox = Ui.Box(r, "boss", T, new Vector2(0, -118), new Vector2(900, 76)); bossBar = Bar(bossBox, T, new Vector2(0, -34), new Vector2(880, 34), Pal.Danger, out var gb); gb.gameObject.SetActive(false); bossT = Ui.Text(bossBox, "Мер", 30, Pal.Cream, T, new Vector2(0, -14), new Vector2(500, 36), bold: true);
            bannerBox = Ui.Box(r, "banner", T, new Vector2(0, -192), new Vector2(860, 60), C); Ui.Img(Ui.Fill(bannerBox, "line"), "bar_back", new Color(1, 1, 1, .85f), true); banner = Ui.Text(bannerBox, "", 30, Pal.Cream, C, Vector2.zero, new Vector2(800, 44), bold: true);
            trackBox = Ui.Box(r, "track", TL, new Vector2(24, -146), new Vector2(520, 58)); Ui.Img(Ui.Fill(trackBox, "line"), "brush_line", Pal.Hex("#14121f", .72f)); Ui.Icon(trackBox, "icon_moon", new Vector2(0, .5f), new Vector2(36, 0), 46); trackT = Ui.Text(trackBox, "", 24, Pal.Cream, C, new Vector2(38, 0), new Vector2(420, 40), TextAlignmentOptions.Left, true);
            hintBox = Ui.Box(r, "hint", B, new Vector2(0, 72), new Vector2(880, 76), C); Ui.Img(Ui.Fill(hintBox, "line"), "panel", Color.white, true); hintKey = Ui.Text(hintBox, "", 28, Pal.Yellow, new Vector2(0, .5f), new Vector2(136, 0), new Vector2(180, 44), bold: true); hint = Ui.Text(hintBox, "", 26, Pal.Cream, C, new Vector2(118, 0), new Vector2(630, 44), TextAlignmentOptions.Left);
            hintsDone = g.Testing ? 0 : PlayerPrefs.GetInt("hints2", 0);
        }
        // What she has: weapons in one row, buffs in the row below, empty slots as dim frames. On the screen of the run and, bigger, on pause.
        RectTransform have, haveBig; int haveShown = -1;
        int Sum() { int n = S.WeaponSlots * 7 + S.BuffSlots; foreach (int k in S.Arm) n = n * 31 + k; foreach (int k in S.BuffLv) n = n * 31 + k; return n; }
        static Color Tone(int w) => w <= Sim.Wind ? Pal.Element[w] : Pal.Yellow;
        void Have(RectTransform box, float size)
        {
            foreach (Transform t in box) UnityEngine.Object.Destroy(t.gameObject);
            void Slot(int k, int row, string icon, Color c, int level)
            {
                var at = new Vector2((k + .5f) * size * 1.08f, (row + .5f) * size * 1.08f); Ui.Icon(box, "dot", BL, at, size, Pal.Hex("#14121f", icon == null ? .4f : .8f)); if (icon == null) return;
                Ui.Icon(box, "ring_white", BL, at, size, c); Ui.Round(box, icon, BL, at, size * .78f); Ui.Text(box, level.ToString(), size * .36f, Pal.Cream, BL, at + new Vector2(size * .32f, -size * .3f), new Vector2(size, size * .45f), bold: true);
            }
            int n = 0; for (int w = 0; w < S.B.weapons.Length; w++) if (S.Arm[w] > 0) Slot(n++, 1, S.IconOf(S.B.weapons[w].id, S.B.weapons[w].icon), Tone(w), S.Arm[w]); while (n <= S.WeaponSlots) Slot(n++, 1, null, default, 0);
            n = 0; bool Hers(int b) => !string.IsNullOrEmpty(S.B.buffs[b].hero); for (int b = 0; b < S.B.buffs.Length; b++) if (S.BuffLv[b] > 0 && !Hers(b)) Slot(n++, 0, S.IconOf(S.B.buffs[b].id, S.B.buffs[b].icon), Pal.Good, S.BuffLv[b]); while (n < S.BuffSlots) Slot(n++, 0, null, default, 0);
            for (int b = 0; b < S.B.buffs.Length; b++) if (S.BuffLv[b] > 0 && Hers(b)) Slot(n++, 0, S.IconOf(S.B.buffs[b].id, S.B.buffs[b].icon), Pal.Violet, S.BuffLv[b]); // her own cards take no slot
        }
        // Six names for how hot the city is, by Sim.DangerStep. The last one means it is time to go.
        static readonly Color[] Danger = { Pal.Good, Pal.Glow, Pal.Yellow, Pal.Fire, Pal.Danger, Pal.Pink };
        public static readonly string[] DangerNames = { "Тихенько", "Галасливо", "Гаряченько", "Ой-ой-ой", "Вже не смішно", "Тікай звідси!" };
        static readonly string[] DangerNews = { "", "Галасливо. Зате здобич уже краща", "Гаряченько! Монет більше, кулаків теж", "Ой-ой-ой! Вороги добряче посильнішали", "Вже не смішно. Приглядай за дверима", "Тут уже не втримати. Час іти далі!" };
        string Goal(Sim s)
        {
            float d = (s.Pos - s.DoorPos).magnitude; string boss = s.Foes[4].name; bool hot = s.DangerStep >= 5;
            if (s.LastStage && s.BossDead) return "На рекорд! Після боса: " + g.AfterBoss + ", рекорд: " + Mathf.Max(g.AfterBoss, PlayerPrefs.GetInt("bestafter", 0));
            if (s.DoorOpen) return d < 4 && !doorLeft ? "Хочеш далі? Відійди від дверей і зайди знову" : hot ? "Час іти! Двері відчинені" : "Двері відчинені. Лутай далі або йди";
            if (d < 28) return boss + " спить. Ступиш у коло, прокинеться";
            if (hot) return s.LastStage ? "Далі буде тільки гірше. Час будити боса" : "Час іти! Розбуди боса біля дверей"; return s.DangerStep == 4 && !s.LastStage ? "Скоро час іти. Двері стереже " + boss : s.Lv.goal;
        }
        void Meter(float dt, bool live)
        {
            var s = S; int k = s.DangerStep; if (k < stepShown) stepShown = k; if (!s.DoorOpen) doorLeft = false; else doorLeft |= (s.Pos - s.DoorPos).sqrMagnitude > 16;
            if (!s.BossDead) bossLeft = true; else if (live && bossLeft) { bossLeft = false; Say(s.Foes[4].name + (s.Foes[4].name.EndsWith("а") ? " впала! " : " впав! ") + (s.LastStage ? "Тепер на рекорд" : "Двері відчинено"), Pal.Yellow); tale.Clear(); /* what was still to say about the arrival is late now */ Tell(Story.I.Of(s.Place).fall); }
            if (live && k > stepShown && s.BossIndex < 0 && Time.unscaledTime - bannerAt > Mathf.Max(2, bannerFor)) { stepShown = k; meterPop = 1; Say(k == 5 && s.LastStage ? s.BossDead ? "Тут уже не втримати. Тримайся заради рекорду!" : "Тут уже не втримати. Час будити боса!" : DangerNews[k], Danger[k]); AudioHub.Play("boss_warn", .45f, .8f); }
            meterPop = Mathf.MoveTowards(meterPop, 0, dt * 1.4f); meter.localScale = Vector3.one * (1 + .3f * meterPop * meterPop + (k == 5 ? .025f * Mathf.Sin(Time.unscaledTime * 4) : 0)); dangerT.text = DangerNames[k]; dangerT.color = Danger[k]; lootT.text = "Здобич x" + s.Loot.ToString("0.0", Uk);
            for (int i = 0; i < 5; i++) { dangerBar[i].fillAmount = s.Danger * 5 - i; dangerBar[i].color = k == 5 ? Danger[5] : Danger[i + 1]; }
        }
        bool bossLeft; static readonly System.Globalization.CultureInfo Uk = System.Globalization.CultureInfo.GetCultureInfo("uk-UA");
        // Labels at the edge of the screen never cover each other: a later one steps towards the middle.
        static readonly List<Vector2> placed = new List<Vector2>();
        static float side = 1; // straight ahead is her face: the mark stands beside it and keeps its side until the target is clearly on the other one
        static Vector2 Edge(Vector2 dir)
        {
            var p = new Vector2(dir.x * 640, Mathf.Clamp(dir.y * 350 - 20, -270, 220)); if (Mathf.Abs(p.x) > 120) side = Mathf.Sign(p.x); if (p.y > -150 && Mathf.Abs(p.x) < 300) p.x = 300 * side; float to = Mathf.Sign(p.x) * (Mathf.Abs(p.x) > 460 ? -1 : 1);
            for (int n = 0; n < 6; n++) { int hit = placed.FindIndex(q => Mathf.Abs(q.x - p.x) < 170 && Mathf.Abs(q.y - p.y) < 150); if (hit < 0) break; p.x = placed[hit].x + to * 171; } placed.Add(p); return p;
        }
        readonly List<Image> chestPins = new List<Image>(); readonly List<Image> shopPins = new List<Image>(); readonly List<Arrow> arrows = new List<Arrow>(); readonly List<Image> lampPins = new List<Image>(); Arrow bossArrow, lampArrow; Image coinIcon, tramPin, frost; TextMeshProUGUI coins; int coinsShown = -1; float coinPop;
        // An icon with an arrow at the edge of the screen: where to go and how far.
        class Arrow
        {
            readonly RectTransform box, arrow; public readonly Image Pic; readonly TextMeshProUGUI text; readonly string name;
            public Arrow(Transform p, string icon, string label) { name = label + "\n"; box = Ui.Box(p, "arrow", C, Vector2.zero, Vector2.one * 90, C); Pic = Ui.Icon(box, icon, C, Vector2.zero, 62); arrow = Ui.Box(box, "turn", C, Vector2.zero, Vector2.one, C); Ui.Icon(arrow, "icon_arrow", C, new Vector2(0, 52), 30, Pal.Yellow); Ui.Img(Ui.Box(box, "back", C, new Vector2(0, -60), new Vector2(170, 64), C), "brush_line", Pal.Hex("#14121f", .7f)); text = Ui.Text(box, "", 22, Pal.Cream, C, new Vector2(0, -60), new Vector2(200, 56), bold: true); }
            public void Set(bool on, Vector2 local, float size = 1)
            {
                box.gameObject.SetActive(on); if (!on) return; Vector2 d = local.normalized; box.anchoredPosition = Edge(d); arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg); text.text = name + Mathf.RoundToInt(local.magnitude) + " м"; box.localScale = Vector3.one * size * (1 + .06f * Mathf.Sin(Time.unscaledTime * 5));
            }
        }
        // First run: one short tip at a time, gone as soon as the player has done it. Remembered between runs.
        int hintsDone, hintNow = -1; float hintT, moved, turned, lastYaw; Vector2 lastPos;
        static readonly (string key, string text)[] Tips = { ("WASD", "Біжи вулицями"), ("Миша", "Озирнись навколо"), ("Меч", "Б'є сам. Підійди ближче до ворогів"), ("Shift", "Ривок. У ривку тебе не можна поранити"), ("Кристали", "Збирай їх: це досвід і нові картки"), ("Стрілка", "Веде до місячного вівтаря. Добіжи, і він дасть сильну нагороду"), ("Червоне", "Сюди зараз вдарять. Відбіжи!"), ("Tab", "Показує бафи твого меча"), ("Монети", "Випадають із ворогів. За них крамниці покращують меч"), ("Крамниця", "Вистачає на баф! Іди за стрілкою до променя"), ("Бос", "Відбігай із червоного, а потім бий"), ("Двері", "За ними нове місто. Меч, монети й бафи лишаться"), ("Пробіл", "Стрибок. Перестрибуй удари по землі"), ("Двері", "Тут спить бос. Зайди в коло, коли буде досить сили"), ("Небезпека", "Вороги сильнішають, зате здобич багатша") }; // a new tip goes to the end: its place is its bit in the saved number
        void Tip(float dt)
        {
            var s = S; moved += Mathf.Min(1, (s.Pos - lastPos).magnitude); lastPos = s.Pos; turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, g.Rig.Yaw)); lastYaw = g.Rig.Yaw; if (s.DashT > 0) dashed = true; if (!s.Grounded) jumped = true; if (hintNow == 7 && (g.State == Game.St.Grid || g.State == Game.St.Paused)) hintT = 99;
            bool Due(int i) => i switch { 0 => true, 1 => true, 2 => s.EN > 0, 3 => s.Kills > 4, 4 => s.Gems.Count > 0, 5 => s.QuestStage > 0, 6 => s.Warns.Count > 0, 7 => s.Bought > 0, 8 => s.Coins > 0, 9 => s.B.shops && s.CanAfford(), 10 => s.BossIndex >= 0, 11 => s.DoorOpen, 13 => s.BossAsleep && !s.LastStage && (s.Pos - s.DoorPos).sqrMagnitude < 900, 14 => s.DangerStep > 0, _ => s.Kills > 9 };
            bool Did(int i) => i switch { 0 => moved > 6, 1 => turned > 70, 2 => s.Kills > 1, 3 => dashed, 4 => s.Level > 1, 5 => s.Deliveries > 0, 9 => s.ShopVisits > 0, 10 => s.BossDead, 11 => s.Stage > 0, 12 => jumped, 13 => !s.BossAsleep, _ => false };
            if (hintNow < 0) { for (int i = 0; i < Tips.Length && hintNow < 0; i++) if ((hintsDone & 1 << i) == 0 && Due(i)) { hintNow = i; hintT = 0; hintKey.text = Tips[i].key; if (i == 2 && (s.Flutters || s.B.heroes[s.Hero].bare)) hintKey.text = s.Flutters ? "Мотилі" : "Удар"; hint.text = i == 2 && s.Flutters ? "Б'ють самі. Підійди ближче до ворогів" : i == 0 && s.Stage > 2 ? s.Stage == 3 ? "Біжи парком" : "Біжи по Місяцю" : s.B.shops ? Tips[i].text : i == 7 ? "Показує все, що вже зібрано" : i == 8 ? "Відкривають скрині" : i == 11 ? "За ними нове місто. Усе зібране лишиться з тобою" : Tips[i].text; if (i == 3) dashed = false; if (i == 12) jumped = false; } }
            else if ((hintT += dt) > (hintNow > 4 && hintNow < 9 || hintNow == 14 ? 6 : 12) || (hintT > 1.6f && Did(hintNow))) { hintsDone |= 1 << hintNow; hintNow = -1; if (!g.Testing) { PlayerPrefs.SetInt("hints2", hintsDone); PlayerPrefs.Save(); } }
            hintBox.gameObject.SetActive(hintNow >= 0); hintBox.localScale = Vector3.one * Mathf.Clamp01(hintT * 5 + .01f);
        }
        bool dashed, jumped; public void OpenSetup() => setup.gameObject.SetActive(true);
        void BuildIntro()
        {
            var r = Screen("intro"); RectTransform Bar(float y) { var b = Ui.Box(r, "bar", new Vector2(.5f, y), Vector2.zero, new Vector2(4000, 120)); Ui.Img(b, null, Pal.Ink); return b; } bars1 = Bar(0); bars2 = Bar(1);
            nameBox = Ui.Box(r, "name", new Vector2(0, 0), new Vector2(110, 175), new Vector2(760, 190)); Ui.Img(Ui.Fill(nameBox, "line"), "brush_line", Pal.Hex("#14121f", .85f)); introName = Ui.Text(nameBox, "", 80, Pal.Danger, C, new Vector2(0, 26), new Vector2(740, 110), bold: true); introLine = Ui.Text(nameBox, "", 28, Pal.Cream, C, new Vector2(0, -48), new Vector2(700, 40));
        }
        float introAt; TextMeshProUGUI introName, introLine; public void Entrance() { introAt = Time.unscaledTime; introName.text = S.Foes[4].name; introName.fontSize = introName.text.Length > 12 ? 54 : 88; introLine.text = Story.I.Of(S.Place).wake; }
        static readonly string[] Shakes = { "Вимкнено", "Слабке", "Увімкнено" }; readonly List<TextMeshProUGUI> shakeT = new List<TextMeshProUGUI>();
        void Settings(Transform p, float y)
        {
            void Row(string label, float v, Action<float> set, int k)
            {
                Ui.Text(p, label, 28, Pal.Cream, C, new Vector2(-165, y - k * 62), new Vector2(300, 40), TextAlignmentOptions.Left); var r = Ui.Box(p, "slider", C, new Vector2(140, y - k * 62), new Vector2(330, 34), C); var bg = Ui.Img(Ui.Fill(r, "bg"), "bar_back", Color.white, true); bg.raycastTarget = true;
                var fa = Ui.Fill(r, "fill area"); fa.offsetMin = new Vector2(6, 6); fa.offsetMax = new Vector2(-6, -6); var f = Ui.Fill(fa, "fill"); Ui.Img(f, "bar_fill", Pal.Yellow, true); var ha = Ui.Fill(r, "handle area"); var h = Ui.Box(ha, "handle", C, Vector2.zero, new Vector2(34, 6)); h.anchorMin = Vector2.zero; h.anchorMax = new Vector2(0, 1); h.pivot = C; var hi = Ui.Img(h, "dot", Pal.Cream); hi.raycastTarget = true; hi.preserveAspect = true;
                var s = r.gameObject.AddComponent<Slider>(); s.fillRect = f; s.handleRect = h; s.targetGraphic = hi; s.value = v; s.onValueChanged.AddListener(x => { set(x); PlayerPrefs.Save(); });
            }
            Row("Музика", AudioHub.Music, v => { AudioHub.Music = v; PlayerPrefs.SetFloat("music", v); }, 0); Row("Звуки", AudioHub.Sfx, v => { AudioHub.Sfx = v; PlayerPrefs.SetFloat("sfx", v); }, 1); Row("Чутливість миші", CameraRig.Sens / 2, v => { CameraRig.Sens = Mathf.Max(.1f, v * 2); PlayerPrefs.SetFloat("sens", CameraRig.Sens); }, 2);
            Ui.Text(p, "Тремтіння екрана", 28, Pal.Cream, C, new Vector2(-165, y - 186), new Vector2(300, 40), TextAlignmentOptions.Left);
            shakeT.Add(Ui.Button(p, Shakes[CameraRig.Tremor], C, new Vector2(140, y - 186), new Vector2(330, 52), () => { CameraRig.Tremor = (CameraRig.Tremor + 2) % 3; foreach (var t in shakeT) t.text = Shakes[CameraRig.Tremor]; if (!g.Testing) { PlayerPrefs.SetInt("shake", CameraRig.Tremor); PlayerPrefs.Save(); } }, 24).GetComponentInChildren<TextMeshProUGUI>()); // one label in the menu, one in the pause
        }
        void BuildTitle()
        {
            var r = Screen("title"); var logo = Ui.Icon(r, "logo", new Vector2(.29f, .7f), Vector2.zero, 10); logo.rectTransform.sizeDelta = new Vector2(930, 410);
            Ui.Img(Ui.Box(r, "tagline", new Vector2(.29f, .4905f), Vector2.zero, new Vector2(900, 168), C), "brush_line", Pal.Hex("#14121f", .92f)); Ui.Text(r, Story.I.menu, 28, Pal.Moon, new Vector2(.29f, .5095f), Vector2.zero, new Vector2(800, 40)); tagline = Ui.Text(r, "", 32, Pal.Cream, new Vector2(.29f, .47f), Vector2.zero, new Vector2(800, 44));
            bool saved = g.Saved != null; Vector2 At(float y, float low) => new Vector2(.29f, saved ? low : y); // a run put away: one more button, the rest moves down and gets a little smaller
            if (saved) { Ui.Button(r, "Продовжити ніч\n<size=23>" + g.SavedText + "</size>", At(0, .383f), Vector2.zero, new Vector2(540, 108), g.Continue, 38); Twice(r, "Почати ніч", At(0, .292f), 0, 70, g.Begin); } else Ui.Button(r, "Почати ніч", At(.375f, 0), Vector2.zero, new Vector2(420, 96), g.Begin, 40);
            Ui.Button(r, "Налаштування", At(.285f, .224f), new Vector2(-158, 0), new Vector2(300, saved ? 62 : 68), () => setup.gameObject.SetActive(true), 26); Ui.Button(r, "Нагороди: " + g.Meta.Stars, At(.285f, .224f), new Vector2(158, 0), new Vector2(300, saved ? 62 : 68), ShowPrizes, 26); HeroPick(r); Ui.Button(r, "Вийти", At(.21f, .163f), Vector2.zero, new Vector2(240, saved ? 56 : 60), g.Quit, 26); float best = PlayerPrefs.GetFloat("best", 0);
            if (best > 0) Ui.Text(r, "Найдовша ніч: " + Clock(best) + (PlayerPrefs.GetInt("wins", 0) > 0 ? "     Подолано босів: " + PlayerPrefs.GetInt("wins") : ""), 26, Pal.Moon, At(.15f, .112f), Vector2.zero, new Vector2(700, 36));
            Ui.Text(r, "WASD рух     Миша огляд     Пробіл стрибок     Shift ривок     1, 2, 3 вибір картки     Esc пауза", 24, Pal.Dim, B, new Vector2(0, 40), new Vector2(1400, 34));
            setup = Ui.Fill(r, "setup"); Dim(setup, .7f); var p = Ui.Box(setup, "panel", C, Vector2.zero, new Vector2(760, 670), C); Ui.Img(p, "panel", Color.white, true).raycastTarget = true; Ui.Text(p, "Налаштування", 50, Pal.Cream, C, new Vector2(0, 250), new Vector2(600, 70), bold: true); Settings(p, 145);
            Button tips = null; tips = Ui.Button(p, "Показати підказки знову", C, new Vector2(0, -138), new Vector2(460, 64), () => { hintsDone = 0; hintNow = -1; if (!g.Testing) PlayerPrefs.SetInt("hints2", 0); tips.interactable = false; tips.GetComponentInChildren<TextMeshProUGUI>().text = "Підказки ввімкнено"; }, 24); Ui.Button(p, "Готово", C, new Vector2(0, -230), new Vector2(320, 76), () => setup.gameObject.SetActive(false), 30); setup.gameObject.SetActive(false);
        }
        // Who plays: arrows turn her on the title, her talent is said below.
        TextMeshProUGUI tagline;
        void HeroPick(RectTransform r)
        {
            var cast = Meta.Cast(S.B); var at = new Vector2(.74f, .13f); Ui.Img(Ui.Box(r, "who", at, Vector2.zero, new Vector2(700, 104), C), "brush_line", Pal.Hex("#14121f", .8f)); var name = Ui.Text(r, "", 34, Pal.Cream, at, new Vector2(0, 26), new Vector2(420, 44), bold: true); var line = Ui.Text(r, "", 22, Pal.Moon, at, new Vector2(0, -14), new Vector2(620, 32));
            void Show() { var h = S.B.heroes[S.Hero]; name.text = h.name; line.text = h.text; tagline.text = "Одна ніч. " + (h.moths > 0 ? "Рій мотилів" : h.bare ? "Один герой" : "Один меч") + ". Ціле місто зомбі."; } void Next(int by) { int n = cast.Length, i = Array.FindIndex(cast, q => q.id == S.B.heroes[S.Hero].id); g.Choose(cast[(i + by + n) % n].id); Show(); }
            Show(); if (cast.Length < 2) return; Ui.Button(r, "<", at, new Vector2(-250, 26), new Vector2(64, 58), () => Next(-1), 30); Ui.Button(r, ">", at, new Vector2(250, 26), new Vector2(64, 58), () => Next(1), 30);
        }
        // ---------- what stays: stars buy looks, weapons are free, nothing adds strength; below them the secret mixes, hidden until found ----------
        RectTransform prizes; public void ShowPrizes()
        {
            if (!prizes) { prizes = Ui.Fill(screens["title"], "prizes"); Dim(prizes, .82f); prizes.GetComponentInChildren<Image>().raycastTarget = true; }
            prizes.gameObject.SetActive(true); prizes.SetAsLastSibling(); for (int i = prizes.childCount - 1; i >= 0; i--) if (prizes.GetChild(i).name == "page") UnityEngine.Object.Destroy(prizes.GetChild(i).gameObject);
            var m = g.Meta; var b = S.B; var p = Ui.Box(prizes, "page", C, Vector2.zero, new Vector2(1640, 780), C); Ui.Img(p, "panel", Color.white, true).raycastTarget = true;
            Ui.Text(p, "Нагороди", 50, Pal.Cream, T, new Vector2(0, -62), new Vector2(700, 64), bold: true); Ui.Icon(p, "icon_star", TR, new Vector2(-210, -66), 52); Ui.Text(p, m.Stars.ToString(), 40, Pal.Yellow, TR, new Vector2(-110, -66), new Vector2(140, 50), TextAlignmentOptions.Left, true); Ui.Text(p, "Зірки дають за кожну ніч. Вони лише для краси", 22, Pal.Dim, TL, new Vector2(300, -66), new Vector2(520, 30));
            void Head(string s, float x, float y) => Ui.Text(p, s, 25, Pal.Moon, TL, new Vector2(x, y), new Vector2(600, 32), TextAlignmentOptions.Left, true, TL);
            RectTransform Tile(float x, float y, string icon, Color light, string name, string text, string foot, Color footCol, bool lit)
            {
                var r = Ui.Box(p, "tile", TL, new Vector2(x, y), new Vector2(212, 218), TL); Ui.Img(r, lit ? "button" : "panel_light", lit ? new Color(1, .86f, .5f, 1) : new Color(.72f, .68f, .86f, 1), true).raycastTarget = true; Ui.Icon(r, "circle_soft", T, new Vector2(0, -54), 120, light); Ui.Round(r, icon, T, new Vector2(0, -54), 82);
                Ui.Text(r, name, 21, lit ? Pal.Ink : Pal.Cream, T, new Vector2(0, -108), new Vector2(200, 28), bold: true); Ui.Text(r, text, 15, lit ? Pal.Ink : Pal.Moon, T, new Vector2(0, -150), new Vector2(184, 62)); Ui.Text(r, foot, 19, footCol, B, new Vector2(0, 20), new Vector2(190, 26), bold: true); return r;
            }
            void Goods(string kind, float x, float y)
            {
                foreach (var q in b.prizes) if (q.kind == kind)
                {
                    bool has = m.Has(q), on = has && (q.id == m.Look || q.id == m.Blade), can = q.price > 0 && m.Stars >= q.price; Color light = string.IsNullOrEmpty(q.color) ? new Color(1, 1, 1, .2f) : Pal.Hex(q.color, .8f);
                    var r = Tile(x, y, q.icon, light, q.name, q.text, q.price < 0 ? "Замкнено" : on ? "Обрано" : has ? "Обрати" : can ? "Відкрити: " + q.price : "Зірок: " + q.price, on ? Pal.Ink : has || can ? Pal.Good : Pal.Dim, on); x += 222; var one = q;
                    var u = r.gameObject.AddComponent<Button>(); u.transition = Selectable.Transition.None; u.onClick.AddListener(() => { bool had = m.Has(one); if (had) g.Choose(one.id); bool ok = had || m.Buy(one); AudioHub.Play(ok ? had ? "ui_click" : "rare_card" : "ui_back", .7f); if (ok) ShowPrizes(); }); r.gameObject.AddComponent<Hover>().Init(1.03f);
                }
            }
            Head("Колір меча Веспер", 40, -108); Goods("look", 40, -142); Head("Зброя Веспер", 944, -108); Goods("blade", 944, -142);
            Head("Таємні комбінації стихій: " + m.Mixes.Count + " із " + b.nodes.Count(n => n.branch == Sim.Mix), 40, -392); float at = 40; foreach (var n in b.nodes) if (n.branch == Sim.Mix) { bool seen = m.Mixes.Contains(n.id); Tile(at, -426, seen ? "node_" + n.id : "icon_lock", seen ? Pal.Yellow : new Color(1, 1, 1, .1f), seen ? n.name : "???", seen ? n.text : "Збери дві стихії в одному забігу", "", Pal.Dim, false); at += 222; }
            Ui.Text(p, "Обране діє з наступної нової ночі.", 20, Pal.Dim, TL, new Vector2(1040, -696), new Vector2(560, 30)); Ui.Button(p, "Готово", TL, new Vector2(660, -672), new Vector2(320, 76), () => { prizes.gameObject.SetActive(false); }, 30);
        }
        void BuildCards()
        {
            var r = Screen("cards"); Dim(r, .62f); cardsTitle = Ui.Text(r, "", 58, Pal.Cream, T, new Vector2(0, -192), new Vector2(1400, 80), bold: true); cardsRoot = Ui.Fill(r, "row"); reroll = Ui.Button(r, "", B, new Vector2(0, 96), new Vector2(420, 74), () => { if (S.Reroll()) ShowCards(); }, 26); rerollT = reroll.GetComponentInChildren<TextMeshProUGUI>(); if (S.B.shops) { skip = Ui.Button(r, "", B, new Vector2(9999, 0), Vector2.one, () => { }, 1); skipT = skip.GetComponentInChildren<TextMeshProUGUI>(); banT = Ui.Text(r, "", 1, Pal.Dim, B, Vector2.zero, Vector2.one); return; }
            reroll.GetComponent<RectTransform>().anchoredPosition = new Vector2(-215, 110); skip = Ui.Button(r, "", B, new Vector2(215, 110), new Vector2(420, 74), Skip, 26); skipT = skip.GetComponentInChildren<TextMeshProUGUI>(); banT = Ui.Text(r, "", 23, Pal.Dim, B, new Vector2(0, 38), new Vector2(900, 32));
        }
        void ShowCards()
        {
            foreach (Transform t in cardsRoot) UnityEngine.Object.Destroy(t.gameObject); cardRects.Clear(); cardsTitle.text = S.Cards.Count > 0 && S.Cards[0].Kind == 2 ? S.BoxOffer ? "У скрині лежало" : S.B.shops ? "Дар місяця. Обери один" : "Нагорода. Обери одну" : S.ChestOffer ? "Дар місячного вівтаря" : "Рівень " + S.Level + ". Обери одне"; bool rare = false;
            for (int i = 0; i < S.Cards.Count; i++)
            {
                int k = i; var c = S.Cards[i]; bool skill = c.Kind == 1, gift = c.Kind == 2, arm = c.Kind == 4, buff = c.Kind == 5; int have = arm ? S.Arm[c.Index] : buff ? S.BuffLv[c.Index] : 0; bool blade = arm && c.Index > 0 && c.Index <= Sim.Wind; var r = Ui.Box(cardsRoot, "card", C, new Vector2((i - (S.Cards.Count - 1) / 2f) * 430, -10), new Vector2(390, 585), C); var im = Ui.Img(r, skill ? "card_skill" : "card_" + c.Rarity, Color.white); im.raycastTarget = true; Color col = arm && have == 0 ? Tone(c.Index) : skill ? Pal.Yellow : Pal.Rarity[c.Rarity]; if (blade) im.color = Color.Lerp(Color.white, Tone(c.Index), .55f); rare |= !skill && c.Rarity >= 2;
                string icon = skill ? S.B.skills[c.Index].icon : gift || arm || buff ? "" : S.B.stats[c.Index].icon; Ui.Icon(r, "circle_soft", C, new Vector2(0, 106), blade ? 330 : 250, blade ? Tone(c.Index) * new Color(1, 1, 1, .8f) : new Color(col.r, col.g, col.b, .35f)); Ui.Round(r, arm ? c.Trick > 0 ? "node_" + S.B.nodes[c.Trick].id : S.IconOf(S.B.weapons[c.Index].id, S.B.weapons[c.Index].icon) : buff ? S.IconOf(S.B.buffs[c.Index].id, S.B.buffs[c.Index].icon) : gift ? Pic(S.B.rewards[c.Index]) : "icon_" + icon, C, new Vector2(0, arm && c.Trick > 0 ? 122 : 106), arm && c.Trick > 0 ? 150 : 170);
                string top = skill ? (S.SkillLv[c.Index] == 0 ? "Новий помічник" : "Помічник, рівень " + (S.SkillLv[c.Index] + 1)) : arm || buff ? have == 0 ? arm ? blade ? S.Ranged ? "Нова стихія" : "Нова стихія меча" : "Нова зброя" : "Новий баф" : S.B.rarities[c.Rarity].name + ", рівень " + (have + 1) : gift ? S.B.shops ? "Лише з вівтаря" : S.B.rarities[c.Rarity].name + (S.Items[c.Index] > 0 ? ", вже є " + S.Items[c.Index] : "") : S.B.rarities[c.Rarity].name; Ui.Text(r, top, 24, col, C, new Vector2(skill ? 30 : 0, 218), new Vector2(330, 34), bold: true);
                Ui.Text(r, skill ? S.B.skills[c.Index].name : arm ? c.Trick > 0 ? S.NameOf(S.B.nodes[c.Trick].id, S.B.nodes[c.Trick].name) : S.NameOf(S.B.weapons[c.Index].id, S.B.weapons[c.Index].name) : buff ? S.NameOf(S.B.buffs[c.Index].id, S.B.buffs[c.Index].name) : gift ? S.NameOf(S.B.rewards[c.Index].id, S.B.rewards[c.Index].name) : S.B.stats[c.Index].name, 34, Pal.Cream, C, new Vector2(0, -16), new Vector2(330, 84), bold: true); string body = S.CardText(c); if (arm && have > 0) body = (c.Trick > 0 ? "<size=24>" + body + "</size>" : "").Trim() + Rise(c, c.U1) + Rise(c, c.U2); body = body.Trim(); if (arm && S.DroneNews(c.Index) is var news && news != "") body += "\n<color=#ffd24a>" + news + "</color>"; if (arm && have > 0 && c.Trick > 0) Ui.Text(r, S.NameOf(S.B.weapons[c.Index].id, S.B.weapons[c.Index].name) + ": новий трюк", 22, Tone(c.Index), C, new Vector2(0, 28), new Vector2(330, 30), bold: true);
                if (skill) { var d = S.B.skills[c.Index]; int lv = S.SkillLv[c.Index]; body = lv == 0 ? body : (d.damage[lv] > d.damage[lv - 1] ? "Шкода " + d.damage[lv - 1] + " > <color=#8fe06a>" + d.damage[lv] + "</color>" : "Їжа падає частіше") + (d.count[lv] > d.count[lv - 1] ? "\nКількість " + d.count[lv - 1] + " > <color=#8fe06a>" + d.count[lv] + "</color>" : "") + (d.cooldown[lv] < d.cooldown[lv - 1] ? "\nПауза " + F(d.cooldown[lv - 1]) + " > <color=#8fe06a>" + F(d.cooldown[lv]) + " с</color>" : ""); }
                Ui.Text(r, body, arm && have > 0 ? 25 : 27, Pal.Cream, C, new Vector2(0, -124), new Vector2(arm && have > 0 ? 324 : 292, 140)); Ui.Text(r, (i + 1).ToString(), 30, col, C, new Vector2(0, -238), new Vector2(60, 40), bold: true);
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => Pick(k)); var h = r.gameObject.AddComponent<Hover>(); h.Init(1.07f); h.Base = .01f; cardRects.Add(r);
            }
            shownAt = Time.unscaledTime; if (rare) AudioHub.Play("rare_card", .7f); reroll.gameObject.SetActive(S.Rerolls > 0); rerollT.text = "R  Інші картки: " + S.Rerolls; bool deck = S.Cards.Count > 0 && S.Cards[0].Kind > 3; skip.gameObject.SetActive(deck && S.Skips > 0); skipT.text = "Q  Пропустити: " + S.Skips; banT.gameObject.SetActive(deck && S.Bans > 0); banT.text = "Shift + 1, 2, 3: більше не показувати картку. Лишилось " + S.Bans; if (deck) cardsTitle.text = "Рівень " + S.Level + ". Обери одне";
        }
        static string F(float v) => v.ToString("0.##", Uk);
        public void Pick(int i) { if (shown != "cards" || i >= S.Cards.Count || Time.unscaledTime - shownAt < .3f) return; AudioHub.Play("card_pick", .8f); S.Pick(i); shown = null; }
        public void Fresh() => ShowCards(); // tests
        public void Skip() { if (shown == "cards" && Time.unscaledTime - shownAt > .3f && S.Skip()) { AudioHub.Play("ui_back", .7f); shown = null; } }
        public void Ban(int i) { if (shown != "cards" || Time.unscaledTime - shownAt < .3f || !S.Ban(i)) return; AudioHub.Play("ui_back", .8f); if (S.Phase == Phase.Cards) ShowCards(); else shown = null; }
        public void Reroll() { if (S.Reroll()) { AudioHub.Play("ui_click", .7f); ShowCards(); } }
        // ---------- shops: the same circle of upgrades in each, see SkillTree ----------
        public SkillTree Tree { get; private set; }
        void BuildShop() { if (S.B.shops) Tree = new SkillTree(g, Screen("shop")); }
        public void LeaveShop() { if (S.Phase == Phase.Shop && Time.unscaledTime - shownAt > .3f) { S.LeaveShop(); shown = null; } }
        public void BuyNode(string id)
        {
            if (shown != "shop" || S.Phase != Phase.Shop || Time.unscaledTime - shownAt < .3f) return; if (!S.Buy(id)) { AudioHub.Play("ui_back", .5f); Tree.Refused(id); return; }
            g.Greet(); Tree.Bought(id);
        }
        void BuildPause()
        {
            var r = Screen("pause"); Dim(r, .7f); var p = Ui.Box(r, "panel", C, Vector2.zero, new Vector2(760, 875), C); Ui.Img(p, "panel", Color.white, true); Ui.Text(p, "Пауза", 56, Pal.Cream, C, new Vector2(0, 357), new Vector2(500, 70), bold: true); pauseT = Ui.Text(p, "", 24, Pal.Dim, C, new Vector2(0, 313), new Vector2(680, 34)); Settings(p, 252);
            Ui.Button(p, "Далі", C, new Vector2(0, -30), new Vector2(400, 84), () => g.Pause(false), 34); Twice(p, "Спочатку", C, -130, 76, () => g.Restart(true)); Ui.Button(p, "Головне меню", C, new Vector2(0, -223), new Vector2(400, 76), () => g.Restart(false), 28); // room for one more button at y -316
        }
        // Beside the pause panel: the build in numbers. Below it the tricks of the elements.
        void ShowHave()
        {
            if (S.B.shops) return; if (!haveBig) { haveBig = Ui.Box(screens["pause"], "build", new Vector2(0, .5f), new Vector2(24, 0), new Vector2(530, 900)); Ui.Img(haveBig, "panel", Color.white, true); }
            foreach (Transform k in haveBig) UnityEngine.Object.Destroy(k.gameObject); Ui.Text(haveBig, "Твоя збірка", 36, Pal.Cream, T, new Vector2(0, -44), new Vector2(460, 46), bold: true); float y = -92;
            void Line(string icon, Color c, string name, int lv, string text, int high = 58) { Ui.Round(haveBig, icon, TL, new Vector2(62, y - 24), 50); Ui.Text(haveBig, name + "  <color=#ffefd2>" + lv + "</color>", 23, c, TL, new Vector2(100, y), new Vector2(415, 28), TextAlignmentOptions.Left, true, TL); var t = Ui.Text(haveBig, text, 18, Pal.Dim, TL, new Vector2(100, y - 28), new Vector2(415, 46), TextAlignmentOptions.TopLeft, false, TL); y -= Mathf.Max(high, 34 + t.GetPreferredValues(text, 415, 0).y); /* two lines need more room */ }
            for (int w = 0; w < S.B.weapons.Length; w++) if (S.Arm[w] > 0) { string all = ""; foreach (var u in S.B.weapons[w].ups) all += (all == "" ? "" : "  ") + Short[(int)u.W] + " " + Amount(w, u.W, 0); Line(S.IconOf(S.B.weapons[w].id, S.B.weapons[w].icon), Tone(w), S.NameOf(S.B.weapons[w].id, S.B.weapons[w].name), S.Arm[w], all, 78); }
            y -= 8; for (int b = 0; b < S.B.buffs.Length; b++) if (S.BuffLv[b] > 0) Line(S.IconOf(S.B.buffs[b].id, S.B.buffs[b].icon), Pal.Good, S.NameOf(S.B.buffs[b].id, S.B.buffs[b].name), S.BuffLv[b], S.BuffText(b, S.Summed(S.B.buffs[b].S, S[S.B.buffs[b].S] - Start(S.B.buffs[b].S)), 0));
            int n = 0; for (int i = 0; i < S.B.rewards.Length; i++) if (S.Items[i] > 0) { var rw = S.B.rewards[i]; var at = new Vector2(52 + n % 9 * 53, y - 34 - n / 9 * 53); n++; Ui.Icon(haveBig, "dot", TL, at, 50, Pal.Rarity[rw.rarity]); Ui.Icon(haveBig, Pic(rw), TL, at, 43); if (S.Items[i] > 1) Ui.Text(haveBig, "x" + S.Items[i], 18, Pal.Cream, TL, at + new Vector2(14, -16), new Vector2(40, 22), bold: true); }
            n = (n + 8) / 9 * 9; foreach (var d in S.B.nodes) if (d.branch > 0 && S.Has(d.id)) { var at = new Vector2(52 + n % 9 * 53, y - 34 - n / 9 * 53); n++; Ui.Icon(haveBig, "dot", TL, at, 50, Pal.Element[d.branch]); Ui.Round(haveBig, "node_" + d.id, TL, at, 43); }
        }
        float Start(Stat s) => s == Stat.MaxHp ? S.B.hero.hp : s == Stat.Regen ? S.B.hero.regen : s == Stat.Crit ? S.B.hero.crit : s == Stat.CritDmg ? S.B.hero.critDmg : s == Stat.Armor || s == Stat.Evade || s == Stat.Extra || s == Stat.Leech || s == Stat.Luck || s == Stat.Curse || s == Stat.Dashes || s == Stat.Moths || s == Stat.MothJump || s == Stat.MothBurst || s == Stat.Sting ? 0 : 1;
        string Pic(Balance.Reward x) => S.IconOf(x.id, string.IsNullOrEmpty(x.icon) ? x.id.Replace("r_", "reward_") : x.icon);
        static readonly string[] Short = { "шкода", "розмір", "к-сть", "швидк.", "крит", "сила криту", "відкид.", "трив." }, Long = { "Шкода", "Розмір", "Кількість", "Швидкість", "Шанс криту", "Сила криту", "Відкидання", "Тривалість" };
        string Amount(int w, WS u, float plus) { if (u == WS.Size) return Mathf.RoundToInt(S.SizeOf(w, plus) * 100) + "%"; /* as it really is, with all that widens it and its ceiling */ float v = S.W(w, u) + plus * (w == 0 && u == WS.Dmg ? S.Kit.damage : 1); return u == WS.Dmg ? v.ToString("0.#", Uk) : u == WS.Count ? ((int)v).ToString() : Mathf.RoundToInt(((u == WS.Crit ? S[Stat.Crit] : u == WS.CritDmg ? S[Stat.CritDmg] : 0) + v) * 100) + "%"; }
        string Rise(Card c, int u) { if (u == 0) return ""; var up = S.B.weapons[c.Index].ups[u - 1]; return "\n" + S.NameOf(S.B.weapons[c.Index].id + "." + up.stat, string.IsNullOrEmpty(up.name) ? Long[(int)up.W] : up.name) + " " + Amount(c.Index, up.W, 0) + " > <color=#8fe06a>" + Amount(c.Index, up.W, S.UpgradeOf(c, u)) + "</color>"; }
        // An hour of play must not be lost by one wrong click.
        const string Sure = "Точно? Забіг зникне"; readonly List<(TextMeshProUGUI t, string label)> twice = new List<(TextMeshProUGUI, string)>();
        void Twice(Transform p, string label, Vector2 anchor, float y, float high, Action go) { TextMeshProUGUI t = null; t = Ui.Button(p, label, anchor, new Vector2(0, y), new Vector2(400, high), () => { if (t.text == Sure) go(); else t.text = Sure; }, 28).GetComponentInChildren<TextMeshProUGUI>(); twice.Add((t, label)); }
        void ShowPause() { ShowHave(); foreach (var (t, label) in twice) t.text = label; pauseT.text = "Місто " + (S.Stage + 1) + " із " + S.B.levels.Length + ", " + Clock(S.Total) + ". Забіг збережено, ніч зачекає"; }
        void BuildEnd()
        {
            var r = Screen("end"); Dim(r, .5f); var p = Ui.Box(r, "panel", C, Vector2.zero, new Vector2(980, 880), C); Ui.Img(p, "panel", Color.white, true); endTitle = Ui.Text(p, "", 62, Pal.Cream, C, new Vector2(0, 325), new Vector2(880, 80), bold: true); endText = Ui.Text(p, "", 28, Pal.Moon, C, new Vector2(0, 262), new Vector2(880, 40)); endRows = Ui.Box(p, "rows", C, Vector2.zero, Vector2.one, C);
            Ui.Button(p, "Ще раз", C, new Vector2(0, -278), new Vector2(420, 84), () => g.Restart(true), 38); Ui.Button(p, "Головне меню", C, new Vector2(0, -366), new Vector2(340, 70), () => g.Restart(false), 26);
        }
        void ShowEnd()
        {
            bool won = S.LastStage && S.BossDead; int step = Mathf.Clamp((int)(g.MaxDanger * 5), 0, 5), after = g.AfterBoss, row = 0; endTitle.text = won ? S.B.heroes[S.Hero].id == "coat" ? "Світанок! Ти дожила" : "Світанок! Ти дожив" : "Ніч забрала тебе"; endTitle.color = won ? Pal.Yellow : Pal.Danger;
            endText.text = Story.I.End(S); foreach (Transform t in endRows) UnityEngine.Object.Destroy(t.gameObject);
            // One line: this run and the best one before it. True when the old best is beaten.
            bool Row(string label, string value, float v = 0, float old = -1, string best = "")
            {
                float y = 205 - 44 * row++; Ui.Text(endRows, label, 28, Pal.Dim, C, new Vector2(-215, y), new Vector2(430, 38), TextAlignmentOptions.Left); Ui.Text(endRows, value, 30, Pal.Cream, C, new Vector2(95, y), new Vector2(330, 38), TextAlignmentOptions.Left, true);
                if (old > 0) Ui.Text(endRows, v > old ? "рекорд!" : "рекорд " + best, 24, v > old ? Pal.Yellow : Pal.Dim, C, new Vector2(335, y), new Vector2(210, 38), TextAlignmentOptions.Right, v > old); return v > old;
            }
            float time = PlayerPrefs.GetFloat("best", 0), hot = PlayerPrefs.GetFloat("bestdanger", 0); int kills = PlayerPrefs.GetInt("bestkills", 0), city = PlayerPrefs.GetInt("bestcity", 0), level = PlayerPrefs.GetInt("bestlevel", 0), boss = PlayerPrefs.GetInt("bestafter", 0);
            bool t1 = Row("Уся ніч", Clock(S.Total), S.Total, time, Clock(time)), t2 = Row("Місто", S.Stage + 1 + " із " + S.B.levels.Length, S.Stage + 1, city, city.ToString()), t3 = Row("Убито ворогів", S.Kills.ToString(), S.Kills, kills, kills.ToString()), t4 = Row("Рівень", S.Level.ToString(), S.Level, level, level.ToString()), t5 = Row("Найгарячіше", DangerNames[step], g.MaxDanger, hot, Mathf.RoundToInt(hot * 100) + "%"), t6 = won && Row("Убито після боса", after.ToString(), after, boss, boss.ToString()); Row("Вівтарів", S.Deliveries.ToString()); Row(S.B.shops ? "Покупок для меча" : "Карток зброї", S.Bought.ToString());
            var m = g.Meta; int got = m.Finish(S); var next = m.Next(S.B); Ui.Icon(endRows, "icon_star", C, new Vector2(-395, -199), 54); Ui.Text(endRows, "+" + got + ", разом " + m.Stars, 32, Pal.Yellow, C, new Vector2(-225, -199), new Vector2(290, 40), TextAlignmentOptions.Left, true);
            if (next != null) Ui.Text(endRows, m.Stars >= next.price ? "Можна відкрити: " + next.name + ". Зазирни в Нагороди" : "До нагороди «" + next.name + "» ще " + (next.price - m.Stars), 24, m.Stars >= next.price ? Pal.Good : Pal.Moon, C, new Vector2(195, -199), new Vector2(530, 60), TextAlignmentOptions.Left);
            if (g.Testing) return; // bot runs must not touch the player's records
            if (t1) PlayerPrefs.SetFloat("best", S.Total); if (t2) PlayerPrefs.SetInt("bestcity", S.Stage + 1); if (t3) PlayerPrefs.SetInt("bestkills", S.Kills); if (t4) PlayerPrefs.SetInt("bestlevel", S.Level); if (t5) PlayerPrefs.SetFloat("bestdanger", g.MaxDanger); if (t6) PlayerPrefs.SetInt("bestafter", after); if (S.BossDead || S.Stage > 0) PlayerPrefs.SetInt("wins", PlayerPrefs.GetInt("wins", 0) + S.Stage + (S.BossDead ? 1 : 0)); PlayerPrefs.Save();
        }
        public static string Clock(float t) => t < 3600 ? (int)(t / 60) + ":" + ((int)t % 60).ToString("00") : (int)(t / 3600) + ":" + ((int)t / 60 % 60).ToString("00") + ":" + ((int)t % 60).ToString("00");
        public void Say(string t, Color c) => Say(t, c, 3);
        void Say(string t, Color c, float len) { banner.text = t; banner.color = c; bannerAt = Time.unscaledTime; bannerFor = len; }
        // Lines of the story wait for a quiet moment: no other banner, no boss, no cards.
        readonly Queue<string> tale = new Queue<string>(); float bannerFor = 3;
        public void Tell(string line) => tale.Enqueue(line);
        void Tale(bool live)
        {
            if (live && tale.Count > 0 && S.BossIndex < 0 && Time.unscaledTime - bannerAt > bannerFor + .3f) Say(tale.Dequeue(), Pal.Moon, 4.2f);
        }
        public bool Open(string n) => shown == n;
        public void NewMap() => mapImg.texture = null;

        public void Update(float dt)
        {
            string want = g.State == Game.St.Title ? "title" : g.State == Game.St.Paused ? "pause" : g.Rig.IntroT > 0 ? "intro" : g.State == Game.St.Grid || S.Phase == Phase.Shop ? "shop" : S.Phase == Phase.Cards ? "cards" : (S.Phase == Phase.Won || S.Phase == Phase.Lost) && g.EndAge > 1.9f ? "end" : "hud";
            if (want != shown)
            {
                foreach (var k in screens) k.Value.gameObject.SetActive(k.Key == want || (k.Key == "hud" && want != "title" && want != "end" && want != "intro" && want != "shop")); bool again = shown == null; shown = want; shownAt = Time.unscaledTime; if (want == "cards") ShowCards(); if (want == "shop") Tree.Open(); else Tree?.Close(); if (want == "end") ShowEnd(); if (want == "pause") ShowPause();
            }
            if (want == "shop") Tree.Update(dt); float age = Time.unscaledTime - shownAt; for (int i = 0; i < cardRects.Count; i++) if (cardRects[i]) { float a = Mathf.Clamp01((age - i * .07f) / .28f), b = 1 + 2.2f * Mathf.Pow(a - 1, 3) + 1.2f * Mathf.Pow(a - 1, 2); cardRects[i].GetComponent<Hover>().Base = Mathf.Max(.01f, b); }
            fade.color = new Color(Pal.Ink.r, Pal.Ink.g, Pal.Ink.b, Mathf.MoveTowards(fade.color.a, g.Leaving || g.Traveling ? 1 : 0, dt * 3)); fade.gameObject.SetActive(fade.color.a > 0);
            if (want == "title") return; if (want == "intro") { float ia = Mathf.Clamp01((Time.unscaledTime - introAt) * 3), na = Mathf.Clamp01((Time.unscaledTime - introAt - .7f) * 4); bars1.localScale = bars2.localScale = new Vector3(1, ia, 1); nameBox.localScale = new Vector3(na, 1, 1); return; } var s = S; if (want == "hud") Tip(dt); else hintBox.gameObject.SetActive(false); float max = s[Stat.MaxHp], h = Mathf.Clamp01(s.Hp / max);
            hp.fillAmount = h; hpShown = Mathf.MoveTowards(hpShown, h, dt * .6f); if (hpShown < h) hpShown = h; hpGhost.fillAmount = hpShown; hpT.text = Mathf.CeilToInt(s.Hp) + " / " + Mathf.CeilToInt(max); st.fillAmount = s.Stamina / s[Stat.Stamina]; st.color = s.Stamina >= s.DashCost ? Pal.Yellow : Pal.Hex("#8a7a5a"); int free = (int)s[Stat.Dashes]; for (int i = 0; i < pips.Length; i++) { pipsBack[i].enabled = i < free; pips[i].enabled = i < free && i <= s.Charges; if (i < free) pips[i].rectTransform.localScale = Vector3.one * (i < s.Charges ? 1 : i == s.Charges ? s.ChargePart * .8f : 0); }
            float x = s.Xp / (float)s.B.XpFor(s.Level); xpShown = x < xpShown - .01f ? 0 : Mathf.Lerp(xpShown, x, 1 - Mathf.Exp(-10 * dt)); xp.fillAmount = xpShown; lvl.text = s.Level.ToString(); time.text = Clock(s.Total); Meter(dt, want == "hud" && s.Phase == Phase.Running); Tale(want == "hud" && s.Phase == Phase.Running); kills.text = s.Kills.ToString(); goal.text = Goal(s); if (coinsShown != s.Coins) { if (s.Coins > coinsShown) coinPop = 1; coinsShown = s.Coins; int first = int.MaxValue; if (s.B.shops && s.Bought == 0) foreach (var n in s.B.nodes) if (s.CanTake(n)) first = Mathf.Min(first, s.Price(n)); coins.text = s.B.shops && s.Bought == 0 && s.Coins < first ? s.Coins + " / " + first : s.Coins.ToString(); } /* before the first purchase: how much is still missing */ coinPop = Mathf.MoveTowards(coinPop, 0, dt * 5); coinIcon.transform.localScale = Vector3.one * (1 + .3f * coinPop); bossT.text = s.Foes[4].name;
            spell.color = Color.Lerp(spell.color, s.EclipseOn > 0 ? new Color(.05f, .02f, .16f, .5f) : s.SlowT > 0 ? new Color(.35f, .25f, .8f, .2f) : new Color(.1f, .05f, .2f, 0), 1 - Mathf.Exp(-6 * dt));
            hurt.color = new Color(1, 1, 1, Mathf.Max(Mathf.Clamp01(s.HurtT * 2.4f) * .4f, h < .3f ? .3f + .18f * Mathf.Sin(Time.unscaledTime * 6) : 0)); AudioHub.Danger = h < .3f && s.Phase == Phase.Running && g.State == Game.St.Play ? 1 : 0;
            for (int i = 0; i < skillIcons.Count; i++) { int l = s.SkillLv[i]; skillIcons[i].color = l > 0 ? Color.white : new Color(.5f, .45f, .65f, .28f); skillLv[i].text = l > 0 ? l.ToString() : ""; }
            if (have) { int sum = Sum(); if (sum != haveShown) { haveShown = sum; Have(have, 64); } }
            bossBox.gameObject.SetActive(s.BossIndex >= 0); if (s.BossMax > 0) bossBar.fillAmount = s.BossHp / s.BossMax; bool clear = want == "hud" || want == "pause"; goal.gameObject.SetActive(s.BossIndex < 0 && clear); meter.gameObject.SetActive(clear); goalBox.gameObject.SetActive(clear); xp.transform.parent.gameObject.SetActive(clear); map.parent.parent.gameObject.SetActive(clear);
            float ba = Time.unscaledTime - bannerAt; bannerBox.gameObject.SetActive(ba < bannerFor && want == "hud"); if (s.BossIndex >= 0) bannerBox.anchoredPosition = new Vector2(0, -232); else bannerBox.anchoredPosition = new Vector2(0, -192); bool tr = s.QuestStage > 0; trackBox.gameObject.SetActive(tr && clear); if (tr) trackT.text = "Добіжи до вівтаря" + "   " + Mathf.CeilToInt(s.QuestT) + " с"; if (ba < bannerFor) bannerBox.localScale = Vector3.one * (ba < .3f ? Mathf.Lerp(.3f, 1, 1 - Mathf.Pow(1 - ba / .3f, 3)) : ba > bannerFor - .3f ? (bannerFor - ba) / .3f : 1);
            Vector2 mp = s.Pos; if (mapImg.texture == null) mapImg.texture = g.MapTexture; float zoom = 74; float w = zoom / (s.Map.W * CityMap.Cell); mapImg.uvRect = new Rect((mp.x - s.Map.Origin.x) / (s.Map.W * CityMap.Cell) - w / 2, (mp.y - s.Map.Origin.y) / (s.Map.H * CityMap.Cell) - w / 2, w, w); float yaw = g.Rig.Yaw; map.localRotation = Quaternion.Euler(0, 0, yaw);
            bool rides = s.TramOut || s.Lv.tram > 0 && s.TramIn < s.B.tram.bell; tramPin.gameObject.SetActive(rides); // the tram on the small map: from the bell until it is back in the hangar
            if (rides) { Vector2 car = s.TramOut ? Sim.Car(s.TramAt, out _) : TramWay.At(TramWay.Mouth, out _); tramPin.rectTransform.anchoredPosition = Vector2.ClampMagnitude(Turn(car - mp, yaw) / zoom * 214, 92); float due = s.TramDue(mp, 2); tramPin.color = due < 3 ? Pal.Danger : Pal.Yellow; tramPin.transform.localScale = Vector3.one * (1 + (due < 3 ? .35f : .12f) * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7))); }
            placed.Clear(); bool q = s.QuestStage > 0; questBox.gameObject.SetActive(q && want == "hud"); mapPin.gameObject.SetActive(q);
            if (q)
            {
                Vector2 to = s.QuestFrom - mp; float dist = to.magnitude; Vector2 local = Turn(to, yaw); mapPin.anchoredPosition = Vector2.ClampMagnitude(local / zoom * 214, 92); Vector2 dir = local.normalized; questBox.anchoredPosition = Edge(dir); questArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.x, dir.y) * Mathf.Rad2Deg); questArrow.color = Color.white; questT.text = "Вівтар\n" + Mathf.RoundToInt(dist) + " м"; questT.color = s.QuestT < 15 ? Pal.Danger : Pal.Cream;
            }
            Cold(s, mp, yaw, zoom, dt);
            // the boss is easy to lose behind the crowd: point at him while he is out of the picture. In the last city also at the place where he sleeps
            bool sleeps = s.LastStage && s.BossAsleep; Vector2 chief = s.BossIndex >= 0 ? Turn(s.E[s.BossIndex].Pos - mp, yaw) : Turn(s.DoorPos - mp, yaw); bossArrow.Set(want == "hud" && (sleeps && Aside(chief) || s.BossIndex >= 0 && chief.magnitude > 5 && (chief.magnitude > 22 || chief.y < Mathf.Abs(chief.x))), chief, sleeps ? .85f : 1);
            int nearShop = -1; for (int i = 0; i < s.Map.Shops.Count; i++) if (s.CanAfford() && (nearShop < 0 || (s.Map.Shops[i].Pos - s.Pos).sqrMagnitude < (s.Map.Shops[nearShop].Pos - s.Pos).sqrMagnitude)) nearShop = i;
            for (int i = 0; i < chestPins.Count; i++) { bool on = i < s.Chests.Count; chestPins[i].gameObject.SetActive(on); if (!on) continue; bool can = s.Coins >= s.ChestPrice; chestPins[i].rectTransform.anchoredPosition = Vector2.ClampMagnitude(Turn(s.Chests[i].Pos - mp, yaw) / zoom * 214, 92); chestPins[i].color = can ? Color.white : new Color(.6f, .58f, .68f, .8f); }
            for (int i = 0; i < 4; i++)
            {   // shops and the door on the map; an arrow on the screen to the door and to the nearest shop with something to buy
                bool on = i < 3 ? s.B.shops && i < s.Map.Shops.Count : !s.LastStage || sleeps, can = i < 3 ? s.CanAfford() : s.DoorOpen || s.DangerStep >= 5; shopPins[i].gameObject.SetActive(on); if (!on) { arrows[i].Set(false, default); continue; }
                Vector2 to = Turn((i < 3 ? s.Map.Shops[i].Pos : s.DoorPos) - mp, yaw); shopPins[i].rectTransform.anchoredPosition = Vector2.ClampMagnitude(to / zoom * 214, 90); shopPins[i].color = can ? Color.white : new Color(.62f, .6f, .7f, .9f); shopPins[i].transform.localScale = Vector3.one * (can ? 1 + .12f * Mathf.Sin(Time.unscaledTime * 5) : .8f); if (i == 3) arrows[3].Pic.sprite = shopPins[3].sprite = Ui.Spr(sleeps ? "icon_skull" : s.DoorOpen ? "icon_door" : "icon_lock");
                arrows[i].Set(want == "hud" && (i == 3 ? !s.LastStage && s.BossIndex < 0 && Aside(to) : i == nearShop && to.magnitude > 7), to, can ? 1 : .8f);
            }
        }
        // The winter square: ice grows from the edges of the screen, the lanterns are on the small map (bright: burns, pale: she can light it, dark: still too hot), and an arrow shows the closest one when she freezes.
        float ice; void Cold(Sim s, Vector2 mp, float yaw, float zoom, float dt)
        {
            ice = Mathf.MoveTowards(ice, s.Icy && s.Phase != Phase.Lost ? Mathf.Clamp01((s.Chill - .15f) / .85f) : 0, dt * .8f); frost.color = new Color(1, 1, 1, ice * (.85f + .06f * Mathf.Sin(Time.unscaledTime * 2))); frost.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1, ice);
            for (int i = 0; i < lampPins.Count; i++)
            {
                Vector2 at = Turn(Lanterns.At[i] - mp, yaw) / zoom * 214; bool on = s.Icy && at.magnitude < 100, lit = on && s.Lit(i); lampPins[i].gameObject.SetActive(on); if (!on) continue; lampPins[i].rectTransform.anchoredPosition = at; float blink = lit && s.LampT[i] < 8 ? .55f + .45f * Mathf.Sin(Time.unscaledTime * 9) : 1;
                lampPins[i].color = lit ? new Color(1, 1, 1, blink) : s.Ready(i) ? new Color(.62f, .72f, .95f, .95f) : new Color(.3f, .32f, .42f, .8f); lampPins[i].transform.localScale = Vector3.one * (lit ? 1.1f : .8f);
            }
            int near = s.Icy && !s.InWarmth && s.Chill > .4f ? s.LampNear(mp, 130, false) : -1; Vector2 to = near < 0 ? default : Turn(Lanterns.At[near] - mp, yaw); lampArrow.Set(shown == "hud" && near >= 0 && to.magnitude > 6, to);
        }
        static bool Aside(Vector2 to) => to.magnitude > 32 || to.magnitude > 7 && to.y < Mathf.Abs(to.x); // close ahead the player sees the place without an arrow
        static Vector2 Turn(Vector2 v, float yaw) { float a = yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
    }
}

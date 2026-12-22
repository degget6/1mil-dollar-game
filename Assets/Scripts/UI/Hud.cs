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
        RectTransform cardsRoot; TextMeshProUGUI cardsTitle, rerollT, forgeName, forgeText, forgeTitle, endTitle, endText; Button reroll; float bannerAt = -99, hpShown = 1, xpShown; 
        readonly List<RectTransform> cardRects = new List<RectTransform>();
        static readonly Vector2 C = Vector2.one / 2, TL = new Vector2(0, 1), TR = Vector2.one, T = new Vector2(.5f, 1), B = new Vector2(.5f, 0), BL = Vector2.zero, BR = new Vector2(1, 0);

        public Hud(Game game, Camera uiCam)
        {
            g = game; var o = new GameObject("Hud", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); canvas = o.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
        void BuildHud()
        {
            var r = Screen("hud"); spell = Ui.Img(Ui.Fill(r, "spell"), null, new Color(0, 0, 0, 0)); hurt = Ui.Img(Ui.Fill(r, "hurt"), "vignette_hurt", new Color(1, 1, 1, 0));
            xp = Bar(r, T, new Vector2(0, -8), new Vector2(1880, 26), Pal.Xp, out var gx); gx.gameObject.SetActive(false);
            var hpF = Bar(r, TL, new Vector2(118, -52), new Vector2(430, 42), Pal.Danger, out hpGhost); hp = hpF; hpT = Ui.Text(hp.transform.parent, "", 24, Pal.Cream, C, Vector2.zero, new Vector2(400, 36), bold: true);
            st = Bar(r, TL, new Vector2(118, -98), new Vector2(330, 26), Pal.Yellow, out var gs); gs.gameObject.SetActive(false); 
            Ui.Icon(r, "hex_on", TL, new Vector2(66, -84), 104); lvl = Ui.Text(r, "1", 40, Pal.Cream, TL, new Vector2(66, -82), new Vector2(100, 60), bold: true);
            Ui.Img(Ui.Box(r, "goal", new Vector2(.5f, 1), new Vector2(0, -78), new Vector2(760, 150), C), "brush_line", Pal.Hex("#14121f", .8f)); time = Ui.Text(r, "0:00", 58, Pal.Cream, T, new Vector2(0, -72), new Vector2(300, 70), bold: true); goal = Ui.Text(r, "", 24, Pal.Moon, T, new Vector2(0, -114), new Vector2(700, 34));
            var m = Ui.Box(r, "map", TR, new Vector2(-34, -52), Vector2.one * 230); var mask = Ui.Box(m, "mask", C, Vector2.zero, Vector2.one * 214); Ui.Img(mask, "dot", Color.white); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; map = Ui.Box(mask, "turn", C, Vector2.zero, Vector2.one * 214); mapImg = Ui.Fill(map, "img").gameObject.AddComponent<RawImage>(); mapImg.raycastTarget = false; mapPin = Ui.Icon(mask, "icon_pin", C, Vector2.zero, 40).rectTransform; Ui.Icon(mask, "icon_arrow", C, Vector2.zero, 30, Pal.Yellow); Ui.Icon(m, "ring_white", C, Vector2.zero, 234, Pal.Violet);
            Ui.Img(Ui.Box(r, "kills", TR, new Vector2(-140, -318), new Vector2(250, 62), C), "brush_line", Pal.Hex("#14121f", .72f)); Ui.Icon(r, "icon_skull", TR, new Vector2(-200, -318), 46); kills = Ui.Text(r, "0", 34, Pal.Cream, TR, new Vector2(-98, -318), new Vector2(150, 44), TextAlignmentOptions.Left, true);
            Ui.Img(Ui.Box(r, "coins", TR, new Vector2(-140, -388), new Vector2(250, 62), C), "brush_line", Pal.Hex("#14121f", .72f)); coinIcon = Ui.Icon(r, "icon_coin", TR, new Vector2(-200, -388), 46); coins = Ui.Text(r, "0", 34, Pal.Yellow, TR, new Vector2(-98, -388), new Vector2(150, 44), TextAlignmentOptions.Left, true);
            for (int i = 0; i < 4; i++) { shopPins.Add(Ui.Icon(mask, i < 3 ? ShopIcon[i] : "icon_door", C, Vector2.zero, i < 3 ? 34 : 44)); arrows.Add(new Arrow(r, i < 3 ? ShopIcon[i] : "icon_door", i < 3 ? "Крамниця" : "Двері")); }
            bossArrow = new Arrow(r, "icon_skull", "Бос");
            for (int i = 0; i < S.B.skills.Length; i++) { var ic = Ui.Icon(r, "icon_" + S.B.skills[i].icon, BL, new Vector2(54 + i * 68, 58), 62); skillIcons.Add(ic); skillLv.Add(Ui.Text(ic.transform, "", 24, Pal.Yellow, BR, new Vector2(-8, 10), new Vector2(40, 30), bold: true)); }
            questBox = Ui.Box(r, "quest", C, Vector2.zero, Vector2.one * 90, C); questArrow = Ui.Icon(questBox, "icon_arrow", C, Vector2.zero, 50, Pal.Yellow); Ui.Img(Ui.Box(questBox, "back", C, new Vector2(0, -62), new Vector2(170, 64), C), "brush_line", Pal.Hex("#14121f", .7f)); questT = Ui.Text(questBox, "", 24, Pal.Cream, C, new Vector2(0, -62), new Vector2(200, 56), bold: true);
            bossBox = Ui.Box(r, "boss", T, new Vector2(0, -150), new Vector2(900, 76)); bossBar = Bar(bossBox, T, new Vector2(0, -34), new Vector2(880, 34), Pal.Danger, out var gb); gb.gameObject.SetActive(false); bossT = Ui.Text(bossBox, "Мер", 30, Pal.Cream, T, new Vector2(0, -14), new Vector2(500, 36), bold: true);
            bannerBox = Ui.Box(r, "banner", T, new Vector2(0, -178), new Vector2(820, 60), C); Ui.Img(Ui.Fill(bannerBox, "line"), "brush_line", Pal.Hex("#14121f", .82f)); banner = Ui.Text(bannerBox, "", 30, Pal.Cream, C, Vector2.zero, new Vector2(800, 44), bold: true);
            trackBox = Ui.Box(r, "track", TL, new Vector2(24, -146), new Vector2(520, 58)); Ui.Img(Ui.Fill(trackBox, "line"), "brush_line", Pal.Hex("#14121f", .72f)); Ui.Icon(trackBox, "icon_parcel", new Vector2(0, .5f), new Vector2(36, 0), 46); trackT = Ui.Text(trackBox, "", 24, Pal.Cream, C, new Vector2(38, 0), new Vector2(420, 40), TextAlignmentOptions.Left, true);
            hintBox = Ui.Box(r, "hint", B, new Vector2(0, 72), new Vector2(880, 76), C); Ui.Img(Ui.Fill(hintBox, "line"), "panel", Color.white, true); hintKey = Ui.Text(hintBox, "", 28, Pal.Yellow, new Vector2(0, .5f), new Vector2(136, 0), new Vector2(180, 44), bold: true); hint = Ui.Text(hintBox, "", 26, Pal.Cream, C, new Vector2(118, 0), new Vector2(630, 44), TextAlignmentOptions.Left);
            hintsDone = g.Testing ? 0 : PlayerPrefs.GetInt("hints2", 0);
        }
        static readonly string[] ShopIcon = { "icon_shop_bolt", "icon_shop_flame", "icon_shop_moon" }; readonly List<Image> shopPins = new List<Image>(); readonly List<Arrow> arrows = new List<Arrow>(); Arrow bossArrow; Image coinIcon; TextMeshProUGUI coins; int coinsShown = -1; float coinPop;
        // An icon with an arrow at the edge of the screen: where to go and how far.
        class Arrow
        {
            readonly RectTransform box, arrow; readonly TextMeshProUGUI text; readonly string name;
            public Arrow(Transform p, string icon, string label) { name = label + "\n"; box = Ui.Box(p, "arrow", C, Vector2.zero, Vector2.one * 90, C); Ui.Icon(box, icon, C, Vector2.zero, 62); arrow = Ui.Box(box, "turn", C, Vector2.zero, Vector2.one, C); Ui.Icon(arrow, "icon_arrow", C, new Vector2(0, 52), 30, Pal.Yellow); Ui.Img(Ui.Box(box, "back", C, new Vector2(0, -60), new Vector2(170, 64), C), "brush_line", Pal.Hex("#14121f", .7f)); text = Ui.Text(box, "", 22, Pal.Cream, C, new Vector2(0, -60), new Vector2(200, 56), bold: true); }
            public bool On => box.gameObject.activeSelf; public Vector2 Pos => box.anchoredPosition;
            public void Set(bool on, Vector2 local, float shift = 0, Arrow beside = null)
            {
                box.gameObject.SetActive(on); if (!on) return; Vector2 d = local.normalized; box.anchoredPosition = new Vector2(d.x * (640 + shift), Mathf.Max(d.y * (350 + shift * .5f) - 20, -270)); if (beside != null && beside.On && Mathf.Abs(Pos.x - beside.Pos.x) < 150 && Mathf.Abs(Pos.y - beside.Pos.y) < 130) box.anchoredPosition = new Vector2(beside.Pos.x + (beside.Pos.x > 0 ? -150 : 150), Pos.y); /* labels never overlap */ arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-d.x, d.y) * Mathf.Rad2Deg); text.text = name + Mathf.RoundToInt(local.magnitude) + " м"; box.localScale = Vector3.one * (1 + .06f * Mathf.Sin(Time.unscaledTime * 5));
            }
        }
        // First run: one short tip at a time, gone as soon as the player has done it. Remembered between runs.
        int hintsDone, hintNow = -1; float hintT, moved, turned, lastYaw; Vector2 lastPos;
        static readonly (string key, string text)[] Tips = { ("WASD", "Біжи вулицями"), ("Миша", "Озирнись навколо"), ("Меч", "Б'є сам. Підійди ближче до ворогів"), ("Shift", "Ривок. У ривку тебе не можна поранити"), ("Кристали", "Збирай їх: це досвід і нові картки"), ("Стрілка", "Веде до посилки. За доставку дають сильну нагороду"), ("Червоне", "Сюди зараз вдарять. Відбіжи!"), ("Tab", "Показує бафи твого меча"), ("Монети", "Випадають із ворогів. За них крамниці покращують меч"), ("Крамниця", "Вистачає на баф! Іди за стрілкою до теплого променя"), ("Бос", "Відбігай із червоного, а потім бий"), ("Двері", "За ними нове місто. Меч, монети й бафи лишаться"), ("Пробіл", "Стрибок. Перестрибуй удари по землі") }; // a new tip goes to the end: its place is its bit in the saved number
        void Tip(float dt)
        {
            var s = S; moved += Mathf.Min(1, (s.Pos - lastPos).magnitude); lastPos = s.Pos; turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, g.Rig.Yaw)); lastYaw = g.Rig.Yaw; if (s.DashT > 0) dashed = true; if (!s.Grounded) jumped = true; if (hintNow == 7 && g.State == Game.St.Grid) hintT = 99;
            bool Due(int i) => i switch { 0 => true, 1 => true, 2 => s.EN > 0, 3 => s.Kills > 4, 4 => s.Gems.Count > 0, 5 => s.QuestStage > 0, 6 => s.Warns.Count > 0, 7 => s.Bought > 0, 8 => s.Coins > 0, 9 => s.Map.Shops.Count > 0 && s.CanAfford(), 10 => s.BossIndex >= 0, 11 => s.DoorOpen, _ => s.Kills > 9 };
            bool Did(int i) => i switch { 0 => moved > 6, 1 => turned > 70, 2 => s.Kills > 1, 3 => dashed, 4 => s.Level > 1, 5 => s.Deliveries > 0, 9 => s.ShopVisits > 0, 10 => s.BossDead, 11 => s.Stage > 0, 12 => jumped, _ => false };
            if (hintNow < 0) { for (int i = 0; i < Tips.Length && hintNow < 0; i++) if ((hintsDone & 1 << i) == 0 && Due(i)) { hintNow = i; hintT = 0; hintKey.text = Tips[i].key; hint.text = Tips[i].text; if (i == 3) dashed = false; if (i == 12) jumped = false; } }
            else if ((hintT += dt) > (hintNow > 4 && hintNow < 9 ? 6 : 12) || (hintT > 1.6f && Did(hintNow))) { hintsDone |= 1 << hintNow; hintNow = -1; if (!g.Testing) { PlayerPrefs.SetInt("hints2", hintsDone); PlayerPrefs.Save(); } }
            hintBox.gameObject.SetActive(hintNow >= 0); hintBox.localScale = Vector3.one * Mathf.Clamp01(hintT * 5 + .01f);
        }
        bool dashed, jumped; public void OpenSetup() => setup.gameObject.SetActive(true);
        void BuildIntro()
        {
            var r = Screen("intro"); RectTransform Bar(float y) { var b = Ui.Box(r, "bar", new Vector2(.5f, y), Vector2.zero, new Vector2(4000, 120)); Ui.Img(b, null, Pal.Ink); return b; } bars1 = Bar(0); bars2 = Bar(1);
            nameBox = Ui.Box(r, "name", new Vector2(0, 0), new Vector2(110, 175), new Vector2(760, 190)); Ui.Img(Ui.Fill(nameBox, "line"), "brush_line", Pal.Hex("#14121f", .85f)); introName = Ui.Text(nameBox, "", 80, Pal.Danger, C, new Vector2(0, 26), new Vector2(740, 110), bold: true); introLine = Ui.Text(nameBox, "", 28, Pal.Cream, C, new Vector2(0, -48), new Vector2(700, 40));
        }
        float introAt; TextMeshProUGUI introName, introLine; static readonly string[] BossLines = { "Він не хоче, щоб ніч закінчилась", "Твій час вийшов", "Тебе звільнено" }; public void Entrance() { introAt = Time.unscaledTime; introName.text = S.Foes[4].name; introName.fontSize = introName.text.Length > 12 ? 54 : 88; introLine.text = BossLines[Mathf.Min(S.Stage, 2)]; }
        void Settings(Transform p, float y)
        {
            void Row(string label, float v, Action<float> set, int k)
            {
                Ui.Text(p, label, 28, Pal.Cream, C, new Vector2(-165, y - k * 62), new Vector2(300, 40), TextAlignmentOptions.Left); var r = Ui.Box(p, "slider", C, new Vector2(140, y - k * 62), new Vector2(330, 34), C); var bg = Ui.Img(Ui.Fill(r, "bg"), "bar_back", Color.white, true); bg.raycastTarget = true;
                var fa = Ui.Fill(r, "fill area"); fa.offsetMin = new Vector2(6, 6); fa.offsetMax = new Vector2(-6, -6); var f = Ui.Fill(fa, "fill"); Ui.Img(f, "bar_fill", Pal.Yellow, true); var ha = Ui.Fill(r, "handle area"); var h = Ui.Box(ha, "handle", C, Vector2.zero, new Vector2(34, 6)); h.anchorMin = Vector2.zero; h.anchorMax = new Vector2(0, 1); h.pivot = C; var hi = Ui.Img(h, "dot", Pal.Cream); hi.raycastTarget = true; hi.preserveAspect = true;
                var s = r.gameObject.AddComponent<Slider>(); s.fillRect = f; s.handleRect = h; s.targetGraphic = hi; s.value = v; s.onValueChanged.AddListener(x => { set(x); PlayerPrefs.Save(); });
            }
            Row("Музика", AudioHub.Music, v => { AudioHub.Music = v; PlayerPrefs.SetFloat("music", v); }, 0); Row("Звуки", AudioHub.Sfx, v => { AudioHub.Sfx = v; PlayerPrefs.SetFloat("sfx", v); }, 1); Row("Чутливість миші", CameraRig.Sens / 2, v => { CameraRig.Sens = Mathf.Max(.1f, v * 2); PlayerPrefs.SetFloat("sens", CameraRig.Sens); }, 2);
        }
        void BuildTitle()
        {
            var r = Screen("title"); var logo = Ui.Icon(r, "logo", new Vector2(.29f, .7f), Vector2.zero, 10); logo.rectTransform.sizeDelta = new Vector2(930, 410);
            Ui.Img(Ui.Box(r, "tagline", new Vector2(.29f, .475f), Vector2.zero, new Vector2(760, 64), C), "brush_line", Pal.Hex("#14121f", .8f)); Ui.Text(r, "Одна ніч. Один меч. Ціле місто зомбі.", 32, Pal.Cream, new Vector2(.29f, .475f), Vector2.zero, new Vector2(800, 44));
            Ui.Button(r, "Почати ніч", new Vector2(.29f, .375f), Vector2.zero, new Vector2(420, 96), g.Begin, 40); Ui.Button(r, "Налаштування", new Vector2(.29f, .285f), Vector2.zero, new Vector2(340, 68), () => setup.gameObject.SetActive(true), 28); Ui.Button(r, "Вийти", new Vector2(.29f, .21f), Vector2.zero, new Vector2(240, 60), g.Quit, 26); float best = PlayerPrefs.GetFloat("best", 0);
            if (best > 0) Ui.Text(r, "Найдовша ніч: " + Clock(best) + (PlayerPrefs.GetInt("wins", 0) > 0 ? "     Подолано босів: " + PlayerPrefs.GetInt("wins") : ""), 26, Pal.Moon, new Vector2(.29f, .15f), Vector2.zero, new Vector2(700, 36));
            Ui.Text(r, "WASD рух     Миша огляд     Пробіл стрибок     Shift ривок     1, 2, 3 вибір картки     Esc пауза", 24, Pal.Dim, B, new Vector2(0, 40), new Vector2(1400, 34));
            setup = Ui.Fill(r, "setup"); Dim(setup, .7f); var p = Ui.Box(setup, "panel", C, Vector2.zero, new Vector2(760, 600), C); Ui.Img(p, "panel", Color.white, true).raycastTarget = true; Ui.Text(p, "Налаштування", 50, Pal.Cream, C, new Vector2(0, 215), new Vector2(600, 70), bold: true); Settings(p, 110);
            Button tips = null; tips = Ui.Button(p, "Показати підказки знову", C, new Vector2(0, -105), new Vector2(460, 64), () => { hintsDone = 0; hintNow = -1; if (!g.Testing) PlayerPrefs.SetInt("hints2", 0); tips.interactable = false; tips.GetComponentInChildren<TextMeshProUGUI>().text = "Підказки ввімкнено"; }, 24); Ui.Button(p, "Готово", C, new Vector2(0, -195), new Vector2(320, 76), () => setup.gameObject.SetActive(false), 30); setup.gameObject.SetActive(false);
        }
        void BuildCards()
        {
            var r = Screen("cards"); Dim(r, .62f); cardsTitle = Ui.Text(r, "", 58, Pal.Cream, T, new Vector2(0, -120), new Vector2(1400, 80), bold: true); cardsRoot = Ui.Fill(r, "row"); reroll = Ui.Button(r, "", B, new Vector2(0, 96), new Vector2(420, 74), () => { if (S.Reroll()) ShowCards(); }, 26); rerollT = reroll.GetComponentInChildren<TextMeshProUGUI>();
        }
        void ShowCards()
        {
            foreach (Transform t in cardsRoot) UnityEngine.Object.Destroy(t.gameObject); cardRects.Clear(); cardsTitle.text = S.Cards.Count > 0 && S.Cards[0].Kind == 2 ? "Нагорода за доставку. Обери одну" : S.ChestOffer ? "Нагорода за доставку" : "Рівень " + S.Level + ". Обери одне"; bool rare = false;
            for (int i = 0; i < S.Cards.Count; i++)
            {
                int k = i; var c = S.Cards[i]; bool skill = c.Kind == 1, gift = c.Kind == 2; var r = Ui.Box(cardsRoot, "card", C, new Vector2((i - (S.Cards.Count - 1) / 2f) * 430, -10), new Vector2(390, 585), C); var im = Ui.Img(r, skill ? "card_skill" : "card_" + c.Rarity, Color.white); im.raycastTarget = true; Color col = skill ? Pal.Yellow : Pal.Rarity[c.Rarity]; rare |= !skill && c.Rarity >= 2;
                string icon = skill ? S.B.skills[c.Index].icon : gift ? "" : S.B.stats[c.Index].icon; Ui.Icon(r, "circle_soft", C, new Vector2(0, 106), 250, new Color(col.r, col.g, col.b, .35f)); Ui.Icon(r, gift ? S.B.rewards[c.Index].id.Replace("r_", "reward_") : "icon_" + icon, C, new Vector2(0, 106), 170);
                string top = skill ? (S.SkillLv[c.Index] == 0 ? "Новий помічник" : "Помічник, рівень " + (S.SkillLv[c.Index] + 1)) : gift ? "Лише за доставку" : S.B.rarities[c.Rarity].name; Ui.Text(r, top, 24, col, C, new Vector2(skill ? 30 : 0, 218), new Vector2(330, 34), bold: true);
                Ui.Text(r, skill ? S.B.skills[c.Index].name : gift ? S.B.rewards[c.Index].name : S.B.stats[c.Index].name, 34, Pal.Cream, C, new Vector2(0, -16), new Vector2(330, 84), bold: true); string body = S.CardText(c);
                if (skill) { var d = S.B.skills[c.Index]; int lv = S.SkillLv[c.Index]; body = lv == 0 ? body : (d.damage[lv] > d.damage[lv - 1] ? "Шкода " + d.damage[lv - 1] + " > <color=#8fe06a>" + d.damage[lv] + "</color>" : "Їжа падає частіше") + (d.count[lv] > d.count[lv - 1] ? "\nКількість " + d.count[lv - 1] + " > <color=#8fe06a>" + d.count[lv] + "</color>" : "") + (d.cooldown[lv] < d.cooldown[lv - 1] ? "\nПауза " + F(d.cooldown[lv - 1]) + " > <color=#8fe06a>" + F(d.cooldown[lv]) + " с</color>" : ""); }
                Ui.Text(r, body, 27, Pal.Cream, C, new Vector2(0, -124), new Vector2(292, 140)); Ui.Text(r, (i + 1).ToString(), 30, col, C, new Vector2(0, -238), new Vector2(60, 40), bold: true);
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => Pick(k)); var h = r.gameObject.AddComponent<Hover>(); h.Init(1.07f); h.Base = .01f; cardRects.Add(r);
            }
            shownAt = Time.unscaledTime; if (rare) AudioHub.Play("rare_card", .7f); reroll.gameObject.SetActive(S.Rerolls > 0); rerollT.text = "R  Інші картки: " + S.Rerolls;
        }
        static string F(float v) => v.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("uk-UA"));
        public void Pick(int i) { if (shown != "cards" || i >= S.Cards.Count || Time.unscaledTime - shownAt < .3f) return; AudioHub.Play("card_pick", .8f); S.Pick(i); shown = null; }
        public void Reroll() { if (S.Reroll()) { AudioHub.Play("ui_click", .7f); ShowCards(); } }
        // ---------- shops: one element on each shelf, opened at the counter to buy or with Tab to look ----------
        class Shelf { public RectTransform Root; public readonly Dictionary<string, (Image frame, Image icon, RectTransform tag, TextMeshProUGUI price)> Nodes = new Dictionary<string, (Image, Image, RectTransform, TextMeshProUGUI)>(); public readonly List<(Image img, string a, string b)> Links = new List<(Image, string, string)>(); }
        readonly Shelf[] shelves = new Shelf[3]; int shelf; readonly List<Image> tabs = new List<Image>(); RectTransform keeperBox, edgeBox, lookBox, tabBox; TextMeshProUGUI keeperName, keeperText, lookText, purse; string chosen;
        static readonly string[] ElementName = { "", "Блискавка", "Вогонь", "Місяць", "Мікс" }, ShopName = { "Грім", "Жар", "Місяць" };
        static readonly string[][] Lines = { new[] { "Обережно, усе під напругою! Крім цін. Ціни стабільні", "Блискавка двічі в одне місце не б'є. Твій меч про це не знає", "Лампочка горить, отже, ідея хороша. Бери!" }, new[] { "Свіже полум'я, щойно з пательні!", "Гостре не лише лезо. Обслужу гаряче", "Зомбі середнього просмаження? Зробимо" }, new[] { "Зірки казали, що ти прийдеш. І що без здачі", "Не поспішай. Час у мене теж продається", "Тінь у подарунок не кладу. Вона сама ходить" } };
        static Vector2 At(Balance.Node n) => new Vector2(n.x * 158 + 250, n.y * 140 - 262);
        void BuildShop()
        {
            var r = Screen("shop"); var back = Ui.Box(r, "back", new Vector2(1, .5f), Vector2.zero, new Vector2(1240, 1400)); Ui.Img(back, null, Pal.Hex("#0f0d1c", .86f)).raycastTarget = true; edgeBox = Ui.Fill(r, "edge"); for (int i = 0; i < 24; i++) Ui.Img(Ui.Box(edgeBox, "strip", new Vector2(1, .5f), new Vector2(-1240 - i * 8, 0), new Vector2(8, 1400)), null, Pal.Hex("#0f0d1c", .86f * Mathf.SmoothStep(1, 0, (i + 1) / 25f))); // the shelf melts into the shop
            lookBox = Ui.Fill(r, "look"); var ld = Ui.Fill(lookBox, "dim"); ld.offsetMax = new Vector2(-1240, 0); Ui.Img(ld, null, Pal.Hex("#0f0d1c", .86f)); lookText = Ui.Text(lookBox, "", 30, Pal.Cream, C, new Vector2(-640, 20), new Vector2(520, 760), TextAlignmentOptions.TopLeft);
            forgeTitle = Ui.Text(r, "", 50, Pal.Cream, T, new Vector2(300, -62), new Vector2(900, 70), bold: true); Ui.Icon(r, "icon_coin", TR, new Vector2(-190, -62), 58); purse = Ui.Text(r, "0", 44, Pal.Yellow, TR, new Vector2(-85, -62), new Vector2(150, 60), TextAlignmentOptions.Left, true);
            for (int e = 1; e < 4; e++)
            {
                var sh = shelves[e - 1] = new Shelf { Root = Ui.Fill(r, "shelf") }; var list = Array.FindAll(S.B.nodes, n => n.branch == e); Color el = Pal.Element[e];
                foreach (var n in list) foreach (var q in n.need) { var m = Array.Find(list, x => x.id == q); if (m == null) continue; Vector2 a = At(m), b = At(n); var l = Ui.Box(sh.Root, "link", C, (a + b) / 2, new Vector2((b - a).magnitude, 14), C); l.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg); sh.Links.Add((Ui.Img(l, "brush_line", Pal.Violet), q, n.id)); }
                foreach (var n in list)
                {
                    var node = n; float size = n.big ? 132 : 108; var box = Ui.Box(sh.Root, n.id, C, At(n), Vector2.one * size, C); var f = Ui.Img(box, n.big ? "hex_big" : "hex", Color.white); f.raycastTarget = true; f.preserveAspect = true; var ic = Ui.Icon(box, "node_" + n.id, C, Vector2.zero, size * .64f);
                    var tag = Ui.Box(box, "tag", B, new Vector2(0, -8), new Vector2(92, 32), C); Ui.Img(tag, "brush_line", Pal.Hex("#14121f", .92f)); Ui.Icon(tag, "icon_coin", new Vector2(0, .5f), new Vector2(20, 0), 26); var price = Ui.Text(tag, "", 23, Pal.Yellow, C, new Vector2(12, 0), new Vector2(60, 30), bold: true);
                    var h = box.gameObject.AddComponent<Hover>(); h.Init(1.1f); h.In = () => Describe(node); var b = box.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { Describe(node); BuyNode(node.id); }); sh.Nodes[n.id] = (f, ic, tag, price);
                }
            }
            tabBox = Ui.Fill(r, "tabs"); for (int i = 0; i < 3; i++) { int k = i; var t = Ui.Icon(tabBox, ShopIcon[i], new Vector2(.5f, 1), new Vector2(-150 + i * 96, -64), 84); t.raycastTarget = true; var b = t.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => { AudioHub.Play("ui_click", .6f); OpenShelf(k); }); t.gameObject.AddComponent<Hover>().Init(1.1f); tabs.Add(t); }
            var p = Ui.Box(r, "info", C, new Vector2(300, -442), new Vector2(1120, 150), C); Ui.Img(p, "panel", Color.white, true); forgeName = Ui.Text(p, "", 34, Pal.Yellow, C, new Vector2(0, 40), new Vector2(1040, 44), bold: true); forgeText = Ui.Text(p, "", 26, Pal.Cream, C, new Vector2(0, -20), new Vector2(1040, 76));
            keeperBox = Ui.Box(r, "keeper", BL, new Vector2(24, 24), new Vector2(600, 270)); var kp = Ui.Box(keeperBox, "says", BL, new Vector2(0, 96), new Vector2(600, 170)); Ui.Img(kp, "panel", Color.white, true); keeperName = Ui.Text(kp, "", 32, Pal.Yellow, C, new Vector2(0, 46), new Vector2(540, 40), bold: true); keeperText = Ui.Text(kp, "", 25, Pal.Cream, C, new Vector2(0, -18), new Vector2(540, 80)); Ui.Button(keeperBox, "До бою  (Esc)", BL, new Vector2(300, 42), new Vector2(420, 78), LeaveShop, 30);
        }
        public void LeaveShop() { if (S.Phase == Phase.Shop && Time.unscaledTime - shownAt > .3f) { S.LeaveShop(); shown = null; } }
        void Describe(Balance.Node n)
        {
            chosen = n.id; forgeName.text = n.name; forgeName.color = Pal.Element[n.branch]; string need = ""; if (!S.Has(n.id)) foreach (var q in n.need) if (!S.Has(q)) need += (need == "" ? "Спершу: " : ", ") + Array.Find(S.B.nodes, x => x.id == q).name; bool can = S.Coins >= S.Price(n);
            forgeText.text = n.text + (S.Has(n.id) ? "\n<color=#8fe06a>Вже твоє</color>" : need != "" ? "\n<color=#b9add0>" + need + "</color>" : S.Phase != Phase.Shop ? "\n<color=#ffc65a>Ціна " + S.Price(n) + ". Купи в крамниці</color>" : can ? "\n<color=#ffc65a>Натисни, щоб купити за " + S.Price(n) + "</color>" : "\n<color=#ff9a7a>Бракує монет: " + (S.Price(n) - S.Coins) + "</color>");
        }
        public void BuyNode(string id)
        {
            if (shown != "shop" || S.Phase != Phase.Shop || Time.unscaledTime - shownAt < .3f) return; if (!S.Buy(id)) { AudioHub.Play("ui_back", .5f); return; }
            keeperText.text = "Гарний вибір! Меч задоволений"; g.Greet(); OpenShelf(shelf); var f = shelves[shelf].Nodes[id].frame; f.transform.localScale = Vector3.one * 1.4f;
        }
        void ShowShop()
        {
            bool shop = S.Phase == Phase.Shop; keeperBox.gameObject.SetActive(shop); edgeBox.gameObject.SetActive(shop); lookBox.gameObject.SetActive(!shop); tabBox.gameObject.SetActive(!shop);
            if (shop) { var l = Lines[S.ShopIndex]; keeperName.text = "Крамниця \"" + ShopName[S.ShopIndex] + "\""; keeperText.text = l[S.ShopVisits % l.Length]; }
            else
            {
                string t = "<b><size=44>Твій меч</size></b>\n\nКуплено бафів: <color=#ffc65a>" + S.Bought + "</color>\nШкода меча: <color=#ffc65a>+" + Mathf.RoundToInt((S[Stat.SwordDmg] - 1) * 100) + "%</color>\n\n<b>Нагороди за доставки</b>\n"; int c = 0; foreach (var w in S.B.rewards) if (S.Has(w.id)) { t += "<color=#ffc23a>" + w.name + "</color>\n<size=23>" + w.text + "</size>\n"; c++; } if (c == 0) t += "<color=#b9add0>Ще жодної. Довези посилку</color>"; lookText.text = t;
            }
            OpenShelf(shop ? S.ShopIndex : Mathf.Max(0, S.Element - 1)); if (UnityEngine.InputSystem.Gamepad.current != null && chosen != null) UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(shelves[shelf].Nodes[chosen].frame.gameObject);
        }
        void OpenShelf(int k)
        {
            shelf = k; bool shop = S.Phase == Phase.Shop; forgeTitle.text = shop ? ElementName[k + 1] : ""; forgeTitle.color = Pal.Element[k + 1]; purse.text = S.Coins.ToString(); Balance.Node first = null; int best = -1; for (int i = 0; i < 3; i++) { shelves[i].Root.gameObject.SetActive(i == k); tabs[i].color = i == k ? Color.white : new Color(.5f, .48f, .6f, .8f); }
            foreach (var (id, v) in shelves[k].Nodes)
            {
                var n = Array.Find(S.B.nodes, x => x.id == id); bool own = S.Has(id), can = S.CanTake(n), pay = S.Coins >= S.Price(n); v.frame.sprite = Ui.Spr((n.big ? "hex_big" : "hex") + (own ? "_on" : "")); v.frame.color = own ? Color.white : can ? Color.Lerp(Color.white, Pal.Element[n.branch], .35f) : new Color(.55f, .52f, .65f, .9f); v.icon.color = own || can ? Color.white : new Color(.75f, .75f, .85f, .75f); v.tag.gameObject.SetActive(!own); v.price.text = S.Price(n).ToString(); v.price.color = pay ? Pal.Yellow : Pal.Hex("#a08a7a"); int score = own ? -1 : (can ? 2 : 0) + (pay ? 1 : 0); if (score > best) { best = score; first = n; }
            }
            foreach (var (img, a, b) in shelves[k].Links) img.color = S.Has(a) && S.Has(b) ? Pal.Element[k + 1] : S.Has(a) ? Pal.Hex("#9a86c8") : Pal.Hex("#4a3f66"); if (first != null) Describe(first); else { forgeName.text = "Усе куплено"; forgeText.text = "Цей меч уже легенда"; }
        }
        void BuildPause()
        {
            var r = Screen("pause"); Dim(r, .7f); var p = Ui.Box(r, "panel", C, Vector2.zero, new Vector2(760, 720), C); Ui.Img(p, "panel", Color.white, true); Ui.Text(p, "Пауза", 56, Pal.Cream, C, new Vector2(0, 280), new Vector2(500, 70), bold: true); Settings(p, 185);
            Ui.Button(p, "Далі", C, new Vector2(0, -45), new Vector2(400, 84), () => g.Pause(false), 34); Ui.Button(p, "Спочатку", C, new Vector2(0, -145), new Vector2(400, 76), () => g.Restart(true), 28); Ui.Button(p, "Головне меню", C, new Vector2(0, -238), new Vector2(400, 76), () => g.Restart(false), 28);
        }
        void BuildEnd()
        {
            var r = Screen("end"); Dim(r, .5f); var p = Ui.Box(r, "panel", C, new Vector2(0, -10), new Vector2(860, 700), C); Ui.Img(p, "panel", Color.white, true); endTitle = Ui.Text(p, "", 62, Pal.Cream, C, new Vector2(0, 252), new Vector2(800, 80), bold: true); endText = Ui.Text(p, "", 32, Pal.Cream, C, new Vector2(0, 42), new Vector2(720, 320));
            Ui.Button(p, "Ще раз", C, new Vector2(0, -170), new Vector2(420, 92), () => g.Restart(true), 38); Ui.Button(p, "Головне меню", C, new Vector2(0, -270), new Vector2(340, 70), () => g.Restart(false), 26);
        }
        void ShowEnd()
        {
            float best = PlayerPrefs.GetFloat("best", 0); int most = PlayerPrefs.GetInt("bestkills", 0); bool record = S.Total > best, killer = S.Kills > most, won = S.Phase == Phase.Won || S.LastStage && S.BossDead; endTitle.text = won ? "Легендарна зміна!" : "Зміну закінчено"; endTitle.color = won ? Pal.Yellow : Pal.Danger; const string New = "  <color=#ffc65a>рекорд</color>";
            endText.text = (won ? "Три міста позаду" : S.BossIndex >= 0 ? S.Foes[4].name + ": цього разу сильніший" : S.Lv.name + ": тебе наздогнали") + "\n\nЧас  <b>" + Clock(S.Total) + "</b>" + (record ? New : "") + "\nУбито ворогів  <b>" + S.Kills + "</b>" + (killer ? New : "") + "\nРівень  <b>" + S.Level + "</b>\nДоставок  <b>" + S.Deliveries + "</b>\nБафів меча  <b>" + S.Bought + "</b>";
            if (g.Testing) return; // bot runs must not touch the player's records
            if (record) PlayerPrefs.SetFloat("best", S.Total); if (killer) PlayerPrefs.SetInt("bestkills", S.Kills); if (S.BossDead || S.Stage > 0) PlayerPrefs.SetInt("wins", PlayerPrefs.GetInt("wins", 0) + S.Stage + (S.BossDead ? 1 : 0)); PlayerPrefs.Save();
        }
        public static string Clock(float t) => (int)(t / 60) + ":" + ((int)t % 60).ToString("00");
        public void Say(string t, Color c) { banner.text = t; banner.color = c; bannerAt = Time.unscaledTime; }
        public bool Open(string n) => shown == n;
        public void NewMap() => mapImg.texture = null;

        public void Update(float dt)
        {
            string want = g.State == Game.St.Title ? "title" : g.State == Game.St.Paused ? "pause" : g.Rig.IntroT > 0 ? "intro" : g.State == Game.St.Grid || S.Phase == Phase.Shop ? "shop" : S.Phase == Phase.Cards ? "cards" : (S.Phase == Phase.Won || S.Phase == Phase.Lost) && g.EndAge > 1.9f ? "end" : "hud";
            if (want != shown)
            {
                foreach (var k in screens) k.Value.gameObject.SetActive(k.Key == want || (k.Key == "hud" && want != "title" && want != "end" && want != "intro" && want != "shop")); bool again = shown == null; shown = want; shownAt = Time.unscaledTime; if (want == "cards") ShowCards(); if (want == "shop") ShowShop(); if (want == "end") ShowEnd();
            }
            float age = Time.unscaledTime - shownAt; for (int i = 0; i < cardRects.Count; i++) if (cardRects[i]) { float a = Mathf.Clamp01((age - i * .07f) / .28f), b = 1 + 2.2f * Mathf.Pow(a - 1, 3) + 1.2f * Mathf.Pow(a - 1, 2); cardRects[i].GetComponent<Hover>().Base = Mathf.Max(.01f, b); }
            fade.color = new Color(Pal.Ink.r, Pal.Ink.g, Pal.Ink.b, Mathf.MoveTowards(fade.color.a, g.Leaving || g.Traveling ? 1 : 0, dt * 3)); fade.gameObject.SetActive(fade.color.a > 0);
            if (want == "title") return; if (want == "intro") { float ia = Mathf.Clamp01((Time.unscaledTime - introAt) * 3), na = Mathf.Clamp01((Time.unscaledTime - introAt - .7f) * 4); bars1.localScale = bars2.localScale = new Vector3(1, ia, 1); nameBox.localScale = new Vector3(na, 1, 1); return; } var s = S; if (want == "hud") Tip(dt); else hintBox.gameObject.SetActive(false); float max = s[Stat.MaxHp], h = Mathf.Clamp01(s.Hp / max);
            hp.fillAmount = h; hpShown = Mathf.MoveTowards(hpShown, h, dt * .6f); if (hpShown < h) hpShown = h; hpGhost.fillAmount = hpShown; hpT.text = Mathf.CeilToInt(s.Hp) + " / " + Mathf.CeilToInt(max); st.fillAmount = s.Stamina / s[Stat.Stamina]; st.color = s.Stamina >= s.DashCost ? Pal.Yellow : Pal.Hex("#8a7a5a");
            float x = s.Xp / (float)s.B.XpFor(s.Level); xpShown = x < xpShown - .01f ? 0 : Mathf.Lerp(xpShown, x, 1 - Mathf.Exp(-10 * dt)); xp.fillAmount = xpShown; lvl.text = s.Level.ToString(); time.text = Clock(s.Time); kills.text = s.Kills.ToString(); goal.text = s.DoorOpen ? "Іди у відчинені двері. Можна ще зайти в крамницю" : s.Lv.endless && s.BossDead ? "Нескінченна зміна! Убито: " + s.Kills + ", рекорд: " + Mathf.Max(s.Kills, PlayerPrefs.GetInt("bestkills", 0)) : string.Format(s.Lv.goal, Clock(s.Lv.length)); if (coinsShown != s.Coins) { if (s.Coins > coinsShown) coinPop = 1; coinsShown = s.Coins; int first = int.MaxValue; if (s.Bought == 0) foreach (var n in s.B.nodes) if (s.CanTake(n)) first = Mathf.Min(first, s.Price(n)); coins.text = s.Bought == 0 && s.Coins < first ? s.Coins + " / " + first : s.Coins.ToString(); } /* before the first purchase: how much is still missing */ coinPop = Mathf.MoveTowards(coinPop, 0, dt * 5); coinIcon.transform.localScale = Vector3.one * (1 + .3f * coinPop); bossT.text = s.Foes[4].name;
            spell.color = Color.Lerp(spell.color, s.EclipseOn > 0 ? new Color(.05f, .02f, .16f, .5f) : s.SlowT > 0 ? new Color(.35f, .25f, .8f, .2f) : new Color(.1f, .05f, .2f, 0), 1 - Mathf.Exp(-6 * dt));
            hurt.color = new Color(1, 1, 1, Mathf.Max(Mathf.Clamp01(s.HurtT * 2.4f) * .4f, h < .3f ? .3f + .18f * Mathf.Sin(Time.unscaledTime * 6) : 0)); AudioHub.Danger = h < .3f && s.Phase == Phase.Running && g.State == Game.St.Play ? 1 : 0;
            for (int i = 0; i < skillIcons.Count; i++) { int l = s.SkillLv[i]; skillIcons[i].color = l > 0 ? Color.white : new Color(.5f, .45f, .65f, .28f); skillLv[i].text = l > 0 ? l.ToString() : ""; }
            bossBox.gameObject.SetActive(s.BossIndex >= 0); if (s.BossMax > 0) bossBar.fillAmount = s.BossHp / s.BossMax; bool clear = want == "hud" || want == "pause"; goal.gameObject.SetActive(s.BossIndex < 0 && clear); time.gameObject.SetActive(clear); xp.transform.parent.gameObject.SetActive(clear); map.parent.parent.gameObject.SetActive(clear);
            float ba = Time.unscaledTime - bannerAt; bannerBox.gameObject.SetActive(ba < 3 && want == "hud"); if (s.BossIndex >= 0) bannerBox.anchoredPosition = new Vector2(0, -262); bool tr = s.QuestStage > 0; trackBox.gameObject.SetActive(tr && clear); if (tr) trackT.text = (s.QuestStage == 1 ? "Забери посилку" : "Довези посилку") + "   " + Mathf.CeilToInt(s.QuestT) + " с"; if (ba < 3) bannerBox.localScale = Vector3.one * (ba < .3f ? Mathf.Lerp(.3f, 1, 1 - Mathf.Pow(1 - ba / .3f, 3)) : ba > 2.7f ? (3 - ba) / .3f : 1);
            Vector2 mp = s.Pos; if (mapImg.texture == null) mapImg.texture = g.MapTexture; float zoom = 74; float w = zoom / (s.Map.W * CityMap.Cell); mapImg.uvRect = new Rect((mp.x - s.Map.Origin.x) / (s.Map.W * CityMap.Cell) - w / 2, (mp.y - s.Map.Origin.y) / (s.Map.H * CityMap.Cell) - w / 2, w, w); float yaw = g.Rig.Yaw; map.localRotation = Quaternion.Euler(0, 0, yaw);
            int nearShop = -1; for (int i = 0; i < s.Map.Shops.Count; i++) if (s.CanAfford() && (nearShop < 0 || (s.Map.Shops[i].Pos - s.Pos).sqrMagnitude < (s.Map.Shops[nearShop].Pos - s.Pos).sqrMagnitude)) nearShop = i;
            for (int i = 0; i < 4; i++)
            {   // shops and the open door on the map; an arrow on the screen only to the nearest shop with something to buy
                bool on = i < 3 ? i < s.Map.Shops.Count : s.DoorOpen; shopPins[i].gameObject.SetActive(on); if (!on) { arrows[i].Set(false, default); continue; }
                Vector2 to = Turn((i < 3 ? s.Map.Shops[i].Pos : s.DoorPos) - mp, yaw); shopPins[i].rectTransform.anchoredPosition = Vector2.ClampMagnitude(to / zoom * 214, 90); bool can = i == 3 || s.CanAfford(); shopPins[i].color = can ? Color.white : new Color(.62f, .6f, .7f, .9f); shopPins[i].transform.localScale = Vector3.one * (can ? 1 + .12f * Mathf.Sin(Time.unscaledTime * 5) : .8f); arrows[i].Set(want == "hud" && (i == 3 || i == nearShop) && to.magnitude > 7, to, i * 34, i == 3 && nearShop >= 0 ? arrows[nearShop] : null);
            }
            // the boss is easy to lose behind the crowd: point at him while he is out of the picture
            Vector2 chief = s.BossIndex >= 0 ? Turn(s.E[s.BossIndex].Pos - mp, yaw) : default; bossArrow.Set(want == "hud" && s.BossIndex >= 0 && chief.magnitude > 5 && (chief.magnitude > 22 || chief.y < Mathf.Abs(chief.x)), chief, 0, nearShop >= 0 ? arrows[nearShop] : null);
            bool q = s.QuestStage > 0; questBox.gameObject.SetActive(q && want == "hud"); mapPin.gameObject.SetActive(q);
            if (q)
            {
                Vector2 to = (s.QuestStage == 1 ? s.QuestFrom : s.QuestTo) - mp; float dist = to.magnitude; Vector2 local = Turn(to, yaw); mapPin.anchoredPosition = Vector2.ClampMagnitude(local / zoom * 214, 92); Vector2 dir = local.normalized; questBox.anchoredPosition = new Vector2(dir.x * 560, Mathf.Max(dir.y * 330 - 20, -250)); questArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.x, dir.y) * Mathf.Rad2Deg); questArrow.color = s.QuestStage == 1 ? Pal.Yellow : Pal.Good; questT.text = (s.QuestStage == 1 ? "Посилка\n" : "Клієнт\n") + Mathf.RoundToInt(dist) + " м"; questT.color = s.QuestT < 15 ? Pal.Danger : Pal.Cream;
            }
        }
        static Vector2 Turn(Vector2 v, float yaw) { float a = yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
    }
}

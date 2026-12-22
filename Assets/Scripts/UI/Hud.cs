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
        Image hp, hpGhost, st, xp, bossBar, hurt, fade, questArrow; TextMeshProUGUI hpT, lvl, time, goal, kills, banner, questT, bossT, hint, dashT; RectTransform bossBox, questBox, map, mapPin, bannerBox, trackBox, hintBox, setup, bars1, bars2, nameBox; TextMeshProUGUI trackT, hintKey; RawImage mapImg; readonly List<Image> skillIcons = new List<Image>(); readonly List<TextMeshProUGUI> skillLv = new List<TextMeshProUGUI>();
        RectTransform cardsRoot, forgeRoot; TextMeshProUGUI cardsTitle, rerollT, forgeName, forgeText, forgeTitle, endTitle, endText; Button reroll; float bannerAt = -99, hpShown = 1, xpShown; string picked; readonly Dictionary<string, (Image frame, Image icon)> nodes = new Dictionary<string, (Image, Image)>(); readonly List<(Image img, string a, string b)> links = new List<(Image, string, string)>();
        readonly List<RectTransform> cardRects = new List<RectTransform>();
        static readonly Vector2 C = Vector2.one / 2, TL = new Vector2(0, 1), TR = Vector2.one, T = new Vector2(.5f, 1), B = new Vector2(.5f, 0), BL = Vector2.zero, BR = new Vector2(1, 0);

        public Hud(Game game, Camera uiCam)
        {
            g = game; var o = new GameObject("Hud", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); canvas = o.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = o.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 1;
            BuildHud(); BuildTitle(); BuildCards(); BuildForge(); BuildPause(); BuildEnd(); BuildIntro();
            fade = Ui.Img(Ui.Fill(canvas.transform, "fade"), null, Pal.Ink); foreach (var r in screens.Values) r.gameObject.SetActive(false);
        }
        public void DrawInto(Camera cam) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = cam.nearClipPlane + .02f; } // tests without a window
        RectTransform Screen(string n) { var r = Ui.Fill(canvas.transform, n); screens[n] = r; return r; }
        void Dim(RectTransform r, float a) { var i = Ui.Img(Ui.Fill(r, "dim"), null, Pal.Hex("#0f0d1c", a)); i.raycastTarget = true; }
        Image Bar(Transform p, Vector2 anchor, Vector2 pos, Vector2 size, Color c, out Image ghost)
        {
            var back = Ui.Box(p, "bar", anchor, pos, size); Ui.Img(back, "bar_back", Color.white, true); Image F(Color k) { var r = Ui.Fill(back, "fill"); r.offsetMin = new Vector2(5, 5); r.offsetMax = new Vector2(-5, -5); var i = Ui.Img(r, "bar_fill", k); i.type = Image.Type.Filled; i.fillMethod = Image.FillMethod.Horizontal; return i; }
            ghost = F(Pal.Cream * new Color(1, 1, 1, .7f)); return F(c);
        }
        void BuildHud()
        {
            var r = Screen("hud"); hurt = Ui.Img(Ui.Fill(r, "hurt"), "vignette_hurt", new Color(1, 1, 1, 0));
            xp = Bar(r, T, new Vector2(0, -8), new Vector2(1880, 26), Pal.Xp, out var gx); gx.gameObject.SetActive(false);
            var hpF = Bar(r, TL, new Vector2(118, -52), new Vector2(430, 42), Pal.Danger, out hpGhost); hp = hpF; hpT = Ui.Text(hp.transform.parent, "", 24, Pal.Cream, C, Vector2.zero, new Vector2(400, 36), bold: true);
            st = Bar(r, TL, new Vector2(118, -98), new Vector2(330, 26), Pal.Yellow, out var gs); gs.gameObject.SetActive(false); 
            Ui.Icon(r, "hex_on", TL, new Vector2(66, -84), 104); lvl = Ui.Text(r, "1", 40, Pal.Cream, TL, new Vector2(66, -82), new Vector2(100, 60), bold: true);
            time = Ui.Text(r, "0:00", 58, Pal.Cream, T, new Vector2(0, -72), new Vector2(300, 70), bold: true); Ui.Img(Ui.Box(r, "goal", new Vector2(.5f, 1), new Vector2(0, -78), new Vector2(760, 150), C), "brush_line", Pal.Hex("#14121f", .5f)); goal = Ui.Text(r, "", 24, Pal.Moon, T, new Vector2(0, -114), new Vector2(700, 34));
            var m = Ui.Box(r, "map", TR, new Vector2(-34, -52), Vector2.one * 230); var mask = Ui.Box(m, "mask", C, Vector2.zero, Vector2.one * 214); Ui.Img(mask, "dot", Color.white); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; map = Ui.Box(mask, "turn", C, Vector2.zero, Vector2.one * 214); mapImg = Ui.Fill(map, "img").gameObject.AddComponent<RawImage>(); mapImg.raycastTarget = false; mapPin = Ui.Icon(mask, "icon_pin", C, Vector2.zero, 40).rectTransform; Ui.Icon(mask, "icon_arrow", C, Vector2.zero, 30, Pal.Yellow); Ui.Icon(m, "ring_white", C, Vector2.zero, 234, Pal.Violet);
            Ui.Img(Ui.Box(r, "kills", TR, new Vector2(-140, -318), new Vector2(250, 62), C), "brush_line", Pal.Hex("#14121f", .72f)); Ui.Icon(r, "icon_skull", TR, new Vector2(-200, -318), 46); kills = Ui.Text(r, "0", 34, Pal.Cream, TR, new Vector2(-98, -318), new Vector2(150, 44), TextAlignmentOptions.Left, true);
            for (int i = 0; i < S.B.skills.Length; i++) { var ic = Ui.Icon(r, "icon_" + S.B.skills[i].icon.Replace("bolt", "thunder"), BL, new Vector2(60 + i * 80, 58), 66); skillIcons.Add(ic); skillLv.Add(Ui.Text(ic.transform, "", 24, Pal.Yellow, BR, new Vector2(-8, 10), new Vector2(40, 30), bold: true)); }
            questBox = Ui.Box(r, "quest", C, Vector2.zero, Vector2.one * 90, C); questArrow = Ui.Icon(questBox, "icon_arrow", C, Vector2.zero, 50, Pal.Yellow); questT = Ui.Text(questBox, "", 24, Pal.Cream, C, new Vector2(0, -52), new Vector2(200, 30), bold: true);
            bossBox = Ui.Box(r, "boss", T, new Vector2(0, -150), new Vector2(900, 76)); bossBar = Bar(bossBox, T, new Vector2(0, -34), new Vector2(880, 34), Pal.Danger, out var gb); gb.gameObject.SetActive(false); bossT = Ui.Text(bossBox, "Мер", 30, Pal.Cream, T, new Vector2(0, -14), new Vector2(500, 36), bold: true);
            bannerBox = Ui.Box(r, "banner", T, new Vector2(0, -178), new Vector2(820, 60), C); Ui.Img(Ui.Fill(bannerBox, "line"), "brush_line", Pal.Hex("#14121f", .82f)); banner = Ui.Text(bannerBox, "", 30, Pal.Cream, C, Vector2.zero, new Vector2(800, 44), bold: true);
            trackBox = Ui.Box(r, "track", TL, new Vector2(24, -146), new Vector2(520, 58)); Ui.Img(Ui.Fill(trackBox, "line"), "brush_line", Pal.Hex("#14121f", .72f)); Ui.Icon(trackBox, "icon_parcel", new Vector2(0, .5f), new Vector2(36, 0), 46); trackT = Ui.Text(trackBox, "", 24, Pal.Cream, C, new Vector2(38, 0), new Vector2(420, 40), TextAlignmentOptions.Left, true);
            hintBox = Ui.Box(r, "hint", B, new Vector2(0, 72), new Vector2(880, 76), C); Ui.Img(Ui.Fill(hintBox, "line"), "panel", Color.white, true); hintKey = Ui.Text(hintBox, "", 28, Pal.Yellow, new Vector2(0, .5f), new Vector2(136, 0), new Vector2(180, 44), bold: true); hint = Ui.Text(hintBox, "", 26, Pal.Cream, C, new Vector2(118, 0), new Vector2(630, 44), TextAlignmentOptions.Left);
            hintsDone = g.Testing ? 0 : PlayerPrefs.GetInt("hints", 0);
        }
        // First run: one short tip at a time, gone as soon as the player has done it. Remembered between runs.
        int hintsDone, hintNow = -1; float hintT, moved, turned, lastYaw; Vector2 lastPos;
        static readonly (string key, string text)[] Tips = { ("WASD", "Біжи вулицями"), ("Миша", "Озирнись навколо"), ("Меч", "Б'є сам. Підійди ближче до зомбі"), ("Shift", "Ривок. У ривку тебе не можна поранити"), ("Кристали", "Збирай їх: це досвід і нові картки"), ("Стрілка", "Веде до посилки. Доставка дає бонусну картку"), ("Червоне", "Сюди зараз вдарять. Відбіжи!"), ("Tab", "Показує сітку твого меча") };
        void Tip(float dt)
        {
            var s = S; moved += Mathf.Min(1, (s.Pos - lastPos).magnitude); lastPos = s.Pos; turned += Mathf.Abs(Mathf.DeltaAngle(lastYaw, g.Rig.Yaw)); lastYaw = g.Rig.Yaw; if (s.DashT > 0) dashed = true; if (hintNow == 7 && g.State == Game.St.Grid) hintT = 99;
            bool Due(int i) => i switch { 0 => true, 1 => true, 2 => s.EN > 0, 3 => s.Kills > 4, 4 => s.Gems.Count > 0, 5 => s.QuestStage > 0, 6 => s.Warns.Count > 0, _ => s.Nodes.Count > 1 };
            bool Did(int i) => i switch { 0 => moved > 6, 1 => turned > 70, 2 => s.Kills > 1, 3 => dashed, 4 => s.Level > 1, 5 => s.Deliveries > 0, _ => false };
            if (hintNow < 0) { for (int i = 0; i < Tips.Length && hintNow < 0; i++) if ((hintsDone & 1 << i) == 0 && Due(i)) { hintNow = i; hintT = 0; hintKey.text = Tips[i].key; hint.text = Tips[i].text; if (i == 3) dashed = false; } }
            else if ((hintT += dt) > (hintNow > 4 ? 6 : 12) || (hintT > 1.6f && Did(hintNow))) { hintsDone |= 1 << hintNow; hintNow = -1; if (!g.Testing) { PlayerPrefs.SetInt("hints", hintsDone); PlayerPrefs.Save(); } }
            hintBox.gameObject.SetActive(hintNow >= 0); hintBox.localScale = Vector3.one * Mathf.Clamp01(hintT * 5 + .01f);
        }
        bool dashed; public void OpenSetup() => setup.gameObject.SetActive(true);
        void BuildIntro()
        {
            var r = Screen("intro"); RectTransform Bar(float y) { var b = Ui.Box(r, "bar", new Vector2(.5f, y), Vector2.zero, new Vector2(4000, 120)); Ui.Img(b, null, Pal.Ink); return b; } bars1 = Bar(0); bars2 = Bar(1);
            nameBox = Ui.Box(r, "name", new Vector2(0, 0), new Vector2(110, 175), new Vector2(760, 190)); Ui.Img(Ui.Fill(nameBox, "line"), "brush_line", Pal.Hex("#14121f", .85f)); Ui.Text(nameBox, "Мер", 92, Pal.Danger, C, new Vector2(0, 26), new Vector2(700, 110), bold: true); Ui.Text(nameBox, "Він не хоче, щоб ніч закінчилась", 28, Pal.Cream, C, new Vector2(0, -48), new Vector2(700, 40));
        }
        float introAt; public void Entrance() => introAt = Time.unscaledTime;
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
            if (best > 0) Ui.Text(r, "Найдовша ніч: " + Clock(best) + (PlayerPrefs.GetInt("wins", 0) > 0 ? "     Перемог: " + PlayerPrefs.GetInt("wins") : ""), 26, Pal.Moon, new Vector2(.29f, .15f), Vector2.zero, new Vector2(700, 36));
            Ui.Text(r, "WASD рух     Миша огляд     Shift ривок     1, 2, 3 вибір картки     Esc пауза", 24, Pal.Dim, B, new Vector2(0, 40), new Vector2(1400, 34));
            setup = Ui.Fill(r, "setup"); Dim(setup, .7f); var p = Ui.Box(setup, "panel", C, Vector2.zero, new Vector2(760, 600), C); Ui.Img(p, "panel", Color.white, true).raycastTarget = true; Ui.Text(p, "Налаштування", 50, Pal.Cream, C, new Vector2(0, 215), new Vector2(600, 70), bold: true); Settings(p, 110);
            Button tips = null; tips = Ui.Button(p, "Показати підказки знову", C, new Vector2(0, -105), new Vector2(460, 64), () => { hintsDone = 0; hintNow = -1; if (!g.Testing) PlayerPrefs.SetInt("hints", 0); tips.interactable = false; tips.GetComponentInChildren<TextMeshProUGUI>().text = "Підказки ввімкнено"; }, 24); Ui.Button(p, "Готово", C, new Vector2(0, -195), new Vector2(320, 76), () => setup.gameObject.SetActive(false), 30); setup.gameObject.SetActive(false);
        }
        void BuildCards()
        {
            var r = Screen("cards"); Dim(r, .62f); cardsTitle = Ui.Text(r, "", 58, Pal.Cream, T, new Vector2(0, -120), new Vector2(1400, 80), bold: true); cardsRoot = Ui.Fill(r, "row"); reroll = Ui.Button(r, "", B, new Vector2(0, 96), new Vector2(420, 74), () => { if (S.Reroll()) ShowCards(); }, 26); rerollT = reroll.GetComponentInChildren<TextMeshProUGUI>();
        }
        void ShowCards()
        {
            foreach (Transform t in cardsRoot) UnityEngine.Object.Destroy(t.gameObject); cardRects.Clear(); cardsTitle.text = S.ChestOffer ? "Нагорода за доставку" : "Рівень " + S.Level + ". Обери одне"; bool rare = false;
            for (int i = 0; i < S.Cards.Count; i++)
            {
                int k = i; var c = S.Cards[i]; bool skill = c.Kind == 1; var r = Ui.Box(cardsRoot, "card", C, new Vector2((i - (S.Cards.Count - 1) / 2f) * 430, -10), new Vector2(390, 585), C); var im = Ui.Img(r, skill ? "card_skill" : "card_" + c.Rarity, Color.white); im.raycastTarget = true; Color col = skill ? Pal.Yellow : Pal.Rarity[c.Rarity]; rare |= !skill && c.Rarity >= 2;
                string icon = skill ? S.B.skills[c.Index].icon.Replace("bolt", "thunder") : S.B.stats[c.Index].icon; Ui.Icon(r, "circle_soft", C, new Vector2(0, 106), 250, new Color(col.r, col.g, col.b, .35f)); Ui.Icon(r, "icon_" + icon, C, new Vector2(0, 106), 170);
                string top = skill ? (S.SkillLv[c.Index] == 0 ? "Нова навичка" : "Навичка, рівень " + (S.SkillLv[c.Index] + 1)) : S.B.rarities[c.Rarity].name; Ui.Text(r, top, 24, col, C, new Vector2(0, 218), new Vector2(330, 34), bold: true);
                Ui.Text(r, skill ? S.B.skills[c.Index].name : S.B.stats[c.Index].name, 34, Pal.Cream, C, new Vector2(0, -16), new Vector2(330, 84), bold: true); string body = S.CardText(c);
                if (skill) { var d = S.B.skills[c.Index]; int lv = S.SkillLv[c.Index]; body = lv == 0 ? body : "Шкода " + d.damage[lv - 1] + " > <color=#8fe06a>" + d.damage[lv] + "</color>" + (d.count[lv] > d.count[lv - 1] ? "\nКількість " + d.count[lv - 1] + " > <color=#8fe06a>" + d.count[lv] + "</color>" : "") + (d.cooldown[lv] < d.cooldown[lv - 1] ? "\nПауза " + F(d.cooldown[lv - 1]) + " > <color=#8fe06a>" + F(d.cooldown[lv]) + " с</color>" : ""); }
                Ui.Text(r, body, 28, Pal.Cream, C, new Vector2(0, -124), new Vector2(320, 130)); Ui.Text(r, (i + 1).ToString(), 30, col, C, new Vector2(0, -238), new Vector2(60, 40), bold: true);
                var b = r.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => Pick(k)); var h = r.gameObject.AddComponent<Hover>(); h.Init(1.07f); h.Base = .01f; cardRects.Add(r);
            }
            shownAt = Time.unscaledTime; if (rare) AudioHub.Play("rare_card", .7f); reroll.gameObject.SetActive(S.Rerolls > 0); rerollT.text = "R  Інші картки: " + S.Rerolls;
        }
        static string F(float v) => v.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("uk-UA"));
        public void Pick(int i) { if (shown != "cards" || i >= S.Cards.Count || Time.unscaledTime - shownAt < .3f) return; AudioHub.Play("card_pick", .8f); S.Pick(i); shown = null; }
        public void Reroll() { if (S.Reroll()) { AudioHub.Play("ui_click", .7f); ShowCards(); } }
        Vector2 At(Balance.Node n) => new Vector2(n.x * 178, n.y * 126 + 74);
        void BuildForge()
        {
            var r = Screen("forge"); Dim(r, .74f); forgeTitle = Ui.Text(r, "", 50, Pal.Cream, T, new Vector2(0, -62), new Vector2(1500, 70), bold: true); forgeRoot = Ui.Fill(r, "grid");
            foreach (var n in S.B.nodes) foreach (var q in n.need) { var m = Array.Find(S.B.nodes, x => x.id == q); Vector2 a = At(m), b = At(n); var l = Ui.Box(forgeRoot, "link", C, (a + b) / 2, new Vector2((b - a).magnitude, 16), C); l.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg); links.Add((Ui.Img(l, "brush_line", Pal.Violet), q, n.id)); }
            foreach (var n in S.B.nodes)
            {
                var node = n; var box = Ui.Box(forgeRoot, n.id, C, At(n), Vector2.one * (n.big || n.id == "core" ? 140 : 112), C); var f = Ui.Img(box, n.big ? "hex_big" : "hex", Color.white); f.raycastTarget = true; f.preserveAspect = true; var ic = Ui.Icon(box, "node_" + n.id, C, Vector2.zero, n.big || n.id == "core" ? 86 : 68);
                var h = box.gameObject.AddComponent<Hover>(); h.Init(1.12f); h.In = () => Describe(node); var b = box.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => TakeNode(node.id)); nodes[n.id] = (f, ic);
            }
            void Tag(string t, Vector2 p, string hex) => Ui.Text(forgeRoot, t, 28, Pal.Hex(hex), C, p, new Vector2(300, 40), bold: true); Tag("Лезо", new Vector2(-712, 285), "#ff8a6a"); Tag("Темп", new Vector2(712, 285), "#ffc65a"); Tag("Вітер", new Vector2(0, -330), "#9be8ff");
            var p2 = Ui.Box(r, "info", B, new Vector2(0, 20), new Vector2(980, 138)); Ui.Img(p2, "panel", Color.white, true); forgeName = Ui.Text(p2, "", 34, Pal.Yellow, C, new Vector2(0, 32), new Vector2(900, 44), bold: true); forgeText = Ui.Text(p2, "", 28, Pal.Cream, C, new Vector2(0, -20), new Vector2(900, 66));
        }
        void Describe(Balance.Node n) { forgeName.text = n.name; string need = ""; if (!S.Has(n.id)) foreach (var q in n.need) if (!S.Has(q)) need += (need == "" ? "  Спершу: " : ", ") + Array.Find(S.B.nodes, x => x.id == q).name; forgeText.text = n.text + (S.Has(n.id) ? "\n<color=#8fe06a>Вже твоє</color>" : need != "" ? "\n<color=#b9add0>" + need + "</color>" : S.Phase == Phase.Forge ? "\n<color=#ffc65a>Натисни, щоб узяти</color>" : ""); }
        public void TakeNode(string id) { if (shown != "forge" || Time.unscaledTime - shownAt < .3f) return; if (S.Take(id)) { shown = null; } else AudioHub.Play("ui_back", .5f); }
        void ShowForge()
        {
            forgeTitle.text = S.Phase == Phase.Forge ? "Кузня. Обери вузол для меча" : "Сітка меча"; Balance.Node first = null;
            foreach (var n in S.B.nodes) { bool own = S.Has(n.id), can = S.CanTake(n); var (f, ic) = nodes[n.id]; f.sprite = Ui.Spr((n.big ? "hex_big" : "hex") + (own ? "_on" : "")); f.color = own ? Color.white : can ? new Color(1.0f, .95f, 1f) : new Color(.55f, .52f, .65f, .9f); ic.color = own || can ? Color.white : new Color(.6f, .6f, .7f, .55f); if (can && first == null) first = n; f.GetComponent<Button>().interactable = can && S.Phase == Phase.Forge; }
            foreach (var (img, a, b) in links) img.color = S.Has(a) && S.Has(b) ? Pal.Yellow : S.Has(a) || S.Has(b) ? Pal.Hex("#9a86c8") : Pal.Hex("#4a3f66"); Describe(first ?? S.B.nodes[0]);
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
            bool win = S.Phase == Phase.Won; float best = PlayerPrefs.GetFloat("best", 0); bool record = S.Time > best; endTitle.text = win ? "Місто врятовано!" : "Зміну закінчено"; endTitle.color = win ? Pal.Yellow : Pal.Danger;
            endText.text = (win ? "Мер більше не прокинеться" : S.BossCame ? "Мер виявився сильнішим" : "Зомбі тебе наздогнали") + "\n\nЧас  <b>" + Clock(S.Time) + "</b>" + (record ? "  <color=#ffc65a>рекорд</color>" : "") + "\nУбито зомбі  <b>" + S.Kills + "</b>\nРівень  <b>" + S.Level + "</b>\nДоставок  <b>" + S.Deliveries + "</b>\nВузлів меча  <b>" + (S.Nodes.Count - 1) + "</b>";
            if (g.Testing) return; // bot runs must not touch the player's records
            if (record) PlayerPrefs.SetFloat("best", S.Time); if (win) PlayerPrefs.SetInt("wins", PlayerPrefs.GetInt("wins", 0) + 1); PlayerPrefs.Save();
        }
        public static string Clock(float t) => (int)(t / 60) + ":" + ((int)t % 60).ToString("00");
        public void Say(string t, Color c) { banner.text = t; banner.color = c; bannerAt = Time.unscaledTime; }
        public bool Open(string n) => shown == n;

        public void Update(float dt)
        {
            string want = g.State == Game.St.Title ? "title" : g.State == Game.St.Paused ? "pause" : g.Rig.IntroT > 0 ? "intro" : g.State == Game.St.Grid || S.Phase == Phase.Forge ? "forge" : S.Phase == Phase.Cards ? "cards" : (S.Phase == Phase.Won || S.Phase == Phase.Lost) && g.EndAge > 1.9f ? "end" : "hud";
            if (want != shown)
            {
                foreach (var k in screens) k.Value.gameObject.SetActive(k.Key == want || (k.Key == "hud" && want != "title" && want != "end" && want != "intro")); bool again = shown == null; shown = want; shownAt = Time.unscaledTime; if (want == "cards") ShowCards(); if (want == "forge") ShowForge(); if (want == "end") ShowEnd();
            }
            float age = Time.unscaledTime - shownAt; for (int i = 0; i < cardRects.Count; i++) if (cardRects[i]) { float a = Mathf.Clamp01((age - i * .07f) / .28f), b = 1 + 2.2f * Mathf.Pow(a - 1, 3) + 1.2f * Mathf.Pow(a - 1, 2); cardRects[i].GetComponent<Hover>().Base = Mathf.Max(.01f, b); }
            fade.color = new Color(Pal.Ink.r, Pal.Ink.g, Pal.Ink.b, Mathf.MoveTowards(fade.color.a, g.Leaving ? 1 : 0, dt * 3)); fade.gameObject.SetActive(fade.color.a > 0);
            if (want == "title") return; if (want == "intro") { float ia = Mathf.Clamp01((Time.unscaledTime - introAt) * 3), na = Mathf.Clamp01((Time.unscaledTime - introAt - .7f) * 4); bars1.localScale = bars2.localScale = new Vector3(1, ia, 1); nameBox.localScale = new Vector3(na, 1, 1); return; } var s = S; if (want == "hud") Tip(dt); else hintBox.gameObject.SetActive(false); float max = s[Stat.MaxHp], h = Mathf.Clamp01(s.Hp / max);
            hp.fillAmount = h; hpShown = Mathf.MoveTowards(hpShown, h, dt * .6f); if (hpShown < h) hpShown = h; hpGhost.fillAmount = hpShown; hpT.text = Mathf.CeilToInt(s.Hp) + " / " + Mathf.RoundToInt(max); st.fillAmount = s.Stamina / s[Stat.Stamina]; st.color = s.Stamina >= s.DashCost ? Pal.Yellow : Pal.Hex("#8a7a5a");
            float x = s.Xp / (float)s.B.XpFor(s.Level); xpShown = x < xpShown - .01f ? 0 : Mathf.Lerp(xpShown, x, 1 - Mathf.Exp(-10 * dt)); xp.fillAmount = xpShown; lvl.text = s.Level.ToString(); time.text = Clock(s.Time); kills.text = s.Kills.ToString(); goal.text = s.BossCame ? "Переможи Мера" : "Протримайся до " + Clock(s.B.run.length) + ", потім переможи Мера";
            hurt.color = new Color(1, 1, 1, Mathf.Max(Mathf.Clamp01(s.HurtT * 2.4f) * .4f, h < .3f ? .3f + .18f * Mathf.Sin(Time.unscaledTime * 6) : 0)); AudioHub.Danger = h < .3f && s.Phase == Phase.Running && g.State == Game.St.Play ? 1 : 0;
            for (int i = 0; i < skillIcons.Count; i++) { int l = s.SkillLv[i]; skillIcons[i].color = l > 0 ? Color.white : new Color(.5f, .45f, .65f, .28f); skillLv[i].text = l > 0 ? l.ToString() : ""; }
            bossBox.gameObject.SetActive(s.BossIndex >= 0); if (s.BossMax > 0) bossBar.fillAmount = s.BossHp / s.BossMax; bool clear = want == "hud" || want == "pause"; goal.gameObject.SetActive(s.BossIndex < 0 && clear); time.gameObject.SetActive(clear); xp.transform.parent.gameObject.SetActive(clear); map.parent.parent.gameObject.SetActive(clear);
            float ba = Time.unscaledTime - bannerAt; bannerBox.gameObject.SetActive(ba < 3 && want == "hud"); if (s.BossIndex >= 0) bannerBox.anchoredPosition = new Vector2(0, -262); bool tr = s.QuestStage > 0; trackBox.gameObject.SetActive(tr && clear); if (tr) trackT.text = (s.QuestStage == 1 ? "Забери посилку" : "Довези посилку") + "   " + Mathf.CeilToInt(s.QuestT) + " с"; if (ba < 3) bannerBox.localScale = Vector3.one * (ba < .3f ? Mathf.Lerp(.3f, 1, 1 - Mathf.Pow(1 - ba / .3f, 3)) : ba > 2.7f ? (3 - ba) / .3f : 1);
            Vector2 mp = s.Pos; if (mapImg.texture == null) mapImg.texture = g.MapTexture; float zoom = 74; float w = zoom / (s.Map.W * CityMap.Cell); mapImg.uvRect = new Rect((mp.x - s.Map.Origin.x) / (s.Map.W * CityMap.Cell) - w / 2, (mp.y - s.Map.Origin.y) / (s.Map.H * CityMap.Cell) - w / 2, w, w); float yaw = g.Rig.Yaw; map.localRotation = Quaternion.Euler(0, 0, yaw);
            bool q = s.QuestStage > 0; questBox.gameObject.SetActive(q && want == "hud"); mapPin.gameObject.SetActive(q);
            if (q)
            {
                Vector2 to = (s.QuestStage == 1 ? s.QuestFrom : s.QuestTo) - mp; float dist = to.magnitude; Vector2 local = Turn(to, yaw); mapPin.anchoredPosition = Vector2.ClampMagnitude(local / zoom * 214, 92); Vector2 dir = local.normalized; questBox.anchoredPosition = new Vector2(dir.x * 560, dir.y * 330 - 20); questArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.x, dir.y) * Mathf.Rad2Deg); questArrow.color = s.QuestStage == 1 ? Pal.Yellow : Pal.Good; questT.text = Mathf.RoundToInt(dist) + " м"; questT.color = s.QuestT < 15 ? Pal.Danger : Pal.Cream;
            }
        }
        static Vector2 Turn(Vector2 v, float yaw) { float a = yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
    }
}

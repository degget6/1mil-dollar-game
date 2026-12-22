using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Night
{
    // The upgrade circle: her katana in the middle, lightning above, fire on the right, moon below, wind on the left, mixes between them.
    // Opened at a counter to buy or with Tab to look. Everything moves by real time, the game stands still behind it.
    public class SkillTree
    {
        const float Rim = 527, In = .81f; // outer edge of the disc; the solid ring of a frame inside its picture
        static readonly float[] Ring = { 138, 228, 322, 412, 458 }, Step = { 0, 20, 14.5f }; const float Between = 274, Above = 373, MixR = 400; // free orbits for paths that go sideways
        static readonly float[] Axis = { 0, 90, 0, -90, 180 };
        static readonly string[] Name = { "", "Блискавка", "Вогонь", "Місяць", "Вітер", "Мікс" }, ShopName = { "Грім", "Жар", "Місяць" };
        static readonly string[][] Lines = { new[] { "Чотири стихії, одна каса! Ціни стабільні, струм не дуже", "Я за грім, але меч твій. Обирай будь-яку сторону", "Лампочка горить, отже, ідея хороша. Бери!" }, new[] { "Усе свіже, щойно з пательні! Навіть вітер", "Гостре не лише лезо. Обирай стихію, загорну гарячою", "Змішай дві стихії. Так колись винайшли борщ" }, new[] { "Зірки казали, що ти прийдеш. І що без здачі", "Не поспішай. Час у мене теж продається", "Чотири сторони, один меч. Куди тягне, туди й іди" } };
        static readonly string[] Thanks = { "Дзинь! Тепер і комара навпіл", "Аж волосся дибки! Гарний вибір", "Обережно, ще гаряче!", "Гарна ніч для такої покупки", "Тримай капелюха!", "Дві стихії в одному мечі. Оце шана!" };
        static readonly Vector2 C = Vector2.one / 2, TL = new Vector2(0, 1), BL = Vector2.zero, B = new Vector2(.5f, 0);
        static readonly Color Dark = Pal.Hex("#14121f", .92f), Dimmed = Pal.Hex("#a99cbc"), Dear = Pal.Hex("#ff9a7a");

        class Nd { public Balance.Node N; public Vector2 At; public float Size, Pop, Fill; public RectTransform Box, Tag; public Image Pic, Frame, Glow, Lock; public TextMeshProUGUI Price, Level; public TreeRing Ring; public Image Star; public int State = -1, Rank, Max; public bool Lit, Sale, Rich; public bool Core => N.branch == 0; public bool Full => Lit && !Sale; }
        readonly Game g; Sim S => g.Sim; readonly List<Nd> nodes = new List<Nd>(); readonly Dictionary<string, Nd> by = new Dictionary<string, Nd>(); readonly HashSet<Nd> route = new HashSet<Nd>();
        readonly RectTransform wheel, left, info, shopBox, core; readonly TreePaths paths; readonly Material disc; readonly Material[] pic = new Material[4]; readonly Material steady, pulse, burst, gauge; readonly TreeRing bigRing; readonly Image aim, bladeGlow, bladeGlow2, heart, bigPic, bigFrame, priceIcon; readonly RectTransform blade; readonly List<Image> bursts = new List<Image>(); readonly TextMeshProUGUI[] count = new TextMeshProUGUI[5];
        readonly TextMeshProUGUI purse, bought, body, price, hint, look, says; Nd sel; bool shop; float age, beat, hold, noScale; Vector2 held; Vector4 hot = Vector4.one * .5f; int mask;
        public readonly RectTransform Root; readonly Camera eye; readonly RawImage face; float faceAt;

        static Material Mat(int mode, int state = 0) { var m = new Material(Resources.Load<Material>("UI/tree")); m.SetFloat("_Mode", mode); m.SetFloat("_State", state); return m; }
        static Vector2 Polar(float a, float r) => new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * r;
        static float Angle(Balance.Node n)
        {
            if (n.branch == Sim.Mix) return Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg; int y = (int)n.y; float turn = y == 4 ? 0 : y == 3 ? Mathf.Sign(n.x) * 19.5f : n.x * Step[y];
            return Axis[n.branch] + (n.branch == Sim.Moon ? turn : -turn); // sideways goes clockwise, only the moon is mirrored: her tide has to stand next to the wind
        }
        static float Radius(Balance.Node n) => n.branch == 0 ? 0 : n.branch == Sim.Mix ? MixR : Ring[(int)n.y];

        public SkillTree(Game game, RectTransform root)
        {
            g = game; Root = root; root.GetComponentInParent<Canvas>(true).gameObject.layer = 5; for (int i = 0; i < 4; i++) pic[i] = Mat(2, i); steady = Mat(3); pulse = Mat(3, 1); burst = Mat(5); gauge = Mat(6); disc = Mat(0);
            var back = Ui.Img(Ui.Box(root, "city", C, Vector2.zero, Vector2.zero), "tree_back", new Color(.62f, .6f, .72f)); var fit = back.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1.6f;
            wheel = Ui.Box(root, "wheel", C, Vector2.zero, Vector2.one * 1080, C); Ui.Img(Ui.Box(wheel, "shade", C, Vector2.zero, Vector2.one * 1330, C), "circle_soft", Pal.Hex("#0a0818", .85f)); Ui.Img(Ui.Fill(wheel, "disc"), "tree_disc", Color.white).material = disc;
            for (int e = 1; e < 5; e++) Label(e); paths = Ui.Box(wheel, "paths", C, Vector2.zero, Vector2.one * 1080).gameObject.AddComponent<TreePaths>(); paths.raycastTarget = false; paths.material = Mat(1);
            heart = Light(wheel, "circle_soft", Vector2.zero, 420, steady); core = Ui.Box(wheel, "core", C, Vector2.zero, Vector2.one * 190, C); var plate = Ui.Icon(core, "tree_core", C, Vector2.zero, 226); blade = Ui.Box(core, "blade", C, Vector2.zero, Vector2.one * 250, C); bladeGlow = Light(blade, "tree_katana_glow", Vector2.zero, 250, steady); bladeGlow2 = Light(blade, "tree_katana_glow", Vector2.zero, 268, pulse); Ui.Icon(blade, "tree_katana", C, Vector2.zero, 250);
            foreach (var n in S.B.nodes) if (n.branch > 0) Make(n); else Heart(n, plate); foreach (var d in nodes) foreach (var q in d.N.need) paths.Ways.Add(Way(q, d));
            aim = Ui.Img(Ui.Box(wheel, "aim", C, Vector2.zero, Vector2.one, C), null, Color.white); aim.material = Mat(4);
            for (int i = 0; i < 4; i++) { var b = Ui.Img(Ui.Box(wheel, "burst", C, Vector2.zero, Vector2.one, C), null, Color.clear); b.material = burst; b.gameObject.SetActive(false); bursts.Add(b); }

            left = Ui.Box(root, "left", new Vector2(0, .5f), new Vector2(16, 0), new Vector2(400, 1048)); Ui.Text(left, "Коло меча", 42, Pal.Cream, TL, new Vector2(6, -4), new Vector2(330, 56), TextAlignmentOptions.Left, true, TL);
            Ui.Icon(left, "icon_coin", TL, new Vector2(34, -92), 62); purse = Ui.Text(left, "0", 50, Pal.Yellow, TL, new Vector2(74, -62), new Vector2(200, 60), TextAlignmentOptions.Left, true, TL); bought = Ui.Text(left, "", 24, Pal.Cream, TL, new Vector2(8, -130), new Vector2(320, 34), TextAlignmentOptions.Left, false, TL);
            look = Ui.Text(left, "", 24, Pal.Cream, TL, new Vector2(8, -164), new Vector2(0, 860), TextAlignmentOptions.TopLeft, false, TL);
            shopBox = Ui.Fill(left, "keeper"); var bubble = Ui.Box(shopBox, "says", BL, new Vector2(0, 312), new Vector2(0, 178)); Wide(bubble); Ui.Img(bubble, "panel", Color.white, true); says = Ui.Text(bubble, "", 24, Pal.Cream, C, Vector2.zero, Vector2.zero); Inside(says, 30, 16);
            face = Ui.Box(shopBox, "face", B, new Vector2(0, 196), Vector2.one * 158, C).gameObject.AddComponent<RawImage>(); face.raycastTarget = false; face.material = pic[3]; face.color = Pal.Hex("#5a3c20"); Ui.Icon(shopBox, "frame_bx1", B, new Vector2(0, 196), 232);
            var go = Ui.Button(shopBox, "До бою  (Esc)", B, new Vector2(0, 38), new Vector2(312, 72), () => g.Hud.LeaveShop(), 28); go.navigation = new Navigation { mode = Navigation.Mode.None };

            info = Ui.Box(root, "info", new Vector2(1, .5f), new Vector2(-16, 0), new Vector2(400, 960)); Ui.Img(info, "panel", Color.white, true); bigPic = Ui.Icon(info, "node_l1", new Vector2(.5f, 1), new Vector2(0, -142), 142); bigPic.material = pic[3]; bigFrame = Ui.Icon(info, "frame_bl1", new Vector2(.5f, 1), new Vector2(0, -142), 216); bigRing = Gauge(info, new Vector2(.5f, 1), new Vector2(0, -142), 216);
            body = Ui.Text(info, "", 25, Pal.Cream, C, Vector2.zero, Vector2.zero, TextAlignmentOptions.Top); Inside(body, 24, 0); body.rectTransform.offsetMax = new Vector2(-24, -256); body.rectTransform.offsetMin = new Vector2(24, 186); body.enableAutoSizing = true; body.fontSizeMin = 17;
            priceIcon = Ui.Icon(info, "icon_coin", B, new Vector2(-52, 142), 50); price = Ui.Text(info, "", 24, Pal.Yellow, B, new Vector2(0, 126), new Vector2(380, 116)); hint = Ui.Text(info, "", 22, Pal.Cream, B, new Vector2(0, 58), new Vector2(300, 56));

            eye = new GameObject("KeeperEye", typeof(Camera)).GetComponent<Camera>(); eye.enabled = false; eye.clearFlags = CameraClearFlags.SolidColor; eye.backgroundColor = Pal.Hex("#231a58"); eye.fieldOfView = 30; eye.nearClipPlane = .1f; eye.farClipPlane = 8; eye.cullingMask = ~(1 << 5); eye.allowMSAA = true; var ed = eye.GetUniversalAdditionalCameraData(); ed.renderShadows = false; ed.renderPostProcessing = false;
        }
        static void Wide(RectTransform r) { r.anchorMin = new Vector2(0, r.anchorMin.y); r.anchorMax = new Vector2(1, r.anchorMax.y); r.sizeDelta = new Vector2(0, r.sizeDelta.y); }
        static void Inside(TextMeshProUGUI t, float x, float y) { var r = t.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(x, y); r.offsetMax = new Vector2(-x, -y); }
        static Image Light(Transform p, string sprite, Vector2 at, float size, Material m) { var i = Ui.Icon(p, sprite, C, at, size); i.material = m; return i; }

        // The name of a side is written along the rim, how much of it is bought on the other side of the last emblem.
        void Label(int e)
        {
            float size = 25, r = 508, dir = e == Sim.Moon ? 1 : -1, w = 0; string s = Name[e].ToUpper(); var l = new List<(TextMeshProUGUI t, float w)>();
            foreach (char ch in s) { var t = Ui.Text(wheel, ch.ToString(), size, Color.Lerp(Pal.Element[e], Color.white, .35f), C, Vector2.zero, new Vector2(40, 36), bold: true); float k = t.GetPreferredValues(ch.ToString()).x + 2.5f; l.Add((t, k)); w += k; }
            void Put(RectTransform t, float a) { t.anchoredPosition = Polar(a, r); t.localRotation = Quaternion.Euler(0, 0, e == Sim.Moon ? a + 90 : a - 90); }
            float at = -w / 2; foreach (var (t, k) in l) { Put(t.rectTransform, Axis[e] - dir * 25.5f + dir * (at + k / 2) / r * Mathf.Rad2Deg); at += k; }
            count[e] = Ui.Text(wheel, "", size, Pal.Cream, C, Vector2.zero, new Vector2(120, 36), bold: true); Put(count[e].rectTransform, Axis[e] + dir * 25.5f);
        }
        void Make(Balance.Node n)
        {
            bool last = n.y == 4, big = n.big; var d = new Nd { N = n, At = Polar(Angle(n), Radius(n)), Size = last ? 156 : big ? 120 : n.y == 0 ? 108 : 98 }; d.Box = Ui.Box(wheel, n.id, C, d.At, Vector2.one * d.Size, C); string e = "lfmwx".Substring(n.branch - 1, 1);
            d.Glow = Light(d.Box, "circle_soft", Vector2.zero, d.Size * 1.55f, steady); d.Pic = Ui.Icon(d.Box, "node_" + n.id, C, Vector2.zero, d.Size * (last ? .61f : .67f)); d.Pic.raycastTarget = true; d.Frame = Ui.Icon(d.Box, "frame_" + (last ? "z" : big ? "b" : "s") + e + "0", C, Vector2.zero, d.Size);
            d.Ring = Gauge(d.Box, C, Vector2.zero, d.Size * (last ? .91f : 1)); d.Star = Ui.Icon(d.Box, "icon_star", B, new Vector2(0, d.Size * .13f), last ? 40 : 32);
            d.Lock = Ui.Icon(d.Box, "icon_lock", B, new Vector2(0, d.Size * .13f), last ? 34 : 27); Finish(d, B, new Vector2(0, d.Size * .13f));
        }
        // The blade in the middle is a node too: it has no end, so it shows a number instead of a ring.
        void Heart(Balance.Node n, Image plate)
        {
            var d = new Nd { N = n, Size = 190, Box = core, Pic = plate, Glow = heart }; plate.raycastTarget = true; plate.raycastPadding = Vector4.one * 28;
            d.Level = Ui.Text(core, "", 42, Pal.Yellow, C, new Vector2(-32, 30), new Vector2(90, 80), bold: true); d.Level.lineSpacing = -30; Finish(d, C, new Vector2(30, -48));
        }
        TreeRing Gauge(Transform p, Vector2 anchor, Vector2 at, float size) { var x = Ui.Box(p, "ring", anchor, at, Vector2.one * size, C).gameObject.AddComponent<TreeRing>(); x.raycastTarget = false; x.material = gauge; return x; }
        void Finish(Nd d, Vector2 anchor, Vector2 at)
        {
            var n = d.N; d.Tag = Ui.Box(d.Box, "tag", anchor, at, new Vector2(92, 28), C); Ui.Img(d.Tag, "brush_line", Dark); Ui.Icon(d.Tag, "icon_coin", new Vector2(0, .5f), new Vector2(17, 0), 24); d.Price = Ui.Text(d.Tag, "", 25, Pal.Yellow, C, new Vector2(12, 1), new Vector2(76, 28), bold: true); d.Price.textWrappingMode = TextWrappingModes.NoWrap;
            var h = d.Pic.gameObject.AddComponent<TreeHit>(); h.In = () => { if (sel != d) Select(d); }; h.Click = () => { Select(d); g.Hud.BuyNode(n.id); }; nodes.Add(d); by[n.id] = d;
        }
        // Straight up a side the path bends softly; to a mix, or across a side, it follows a free orbit.
        TreePaths.Line Way(string from, Nd to)
        {
            var n = to.N; float r1 = Radius(n), a1 = Angle(n); if (from == "core") return new TreePaths.Line(from, n.id, Pal.Element[n.branch], new[] { Polar(a1, 60), Polar(a1, r1) }, 0);
            var f = by[from]; float r0 = Radius(f.N), a0 = Angle(f.N); a1 = a0 + Mathf.DeltaAngle(a0, a1); bool mix = n.branch == Sim.Mix, cross = n.y == 3 && Mathf.Sign(f.N.x) != Mathf.Sign(n.x); var p = new List<Vector2>();
            if (mix || cross) { float o = mix ? Between : Above; p.Add(Polar(a0, r0)); p.Add(Polar(a0, o)); for (int i = 1; i <= 10; i++) p.Add(Polar(Mathf.Lerp(a0, a1, i / 10f), o)); p.Add(Polar(a1, r1)); }
            else for (int i = 0; i <= 12; i++) { float t = i / 12f; p.Add(Polar(Mathf.Lerp(a0, a1, Mathf.SmoothStep(0, 1, t)), Mathf.Lerp(r0, r1, t))); }
            return new TreePaths.Line(from, n.id, Pal.Element[mix ? f.N.branch : n.branch], p.ToArray(), mix || cross ? 3 : 0);
        }

        public void Open()
        {
            shop = S.Phase == Phase.Shop; age = 0; beat = 0; hold = 1e9f; held = Dir(); shopBox.gameObject.SetActive(shop); look.gameObject.SetActive(!shop); EventSystem.current?.SetSelectedGameObject(null);
            float half = ((RectTransform)wheel.parent).rect.width / 2, w = Mathf.Clamp(half - Rim - 24, 284, 400); left.sizeDelta = new Vector2(w, 1048); info.sizeDelta = new Vector2(w, 960); float letters = Mathf.Lerp(21.5f, 25, Mathf.InverseLerp(312, 400, w)); body.fontSizeMax = letters; hint.fontSize = letters - 2.5f; says.fontSize = letters - 1; noScale = Mathf.Min(1, (half - w - 24) / Rim); look.rectTransform.sizeDelta = new Vector2(w - 8, 860);
            foreach (var l in paths.Ways) l.Lit = S.Has(l.B) ? 1 : 0; foreach (var b in bursts) b.gameObject.SetActive(false);
            if (shop && S.ShopIndex >= 0)
            {
                var l = Lines[S.ShopIndex]; Say(l[S.ShopVisits % l.Length]); var q = S.Map.Shops[S.ShopIndex]; Vector2 d = q.Keeper - q.Pos; d = d.sqrMagnitude < .1f ? Vector2.up : d.normalized; float h = S.Map.Height(q.Pos.x, q.Pos.y); Vector3 at = new Vector3(q.Keeper.x, Mathf.Max(h + 1.2f, Keepers.Head[S.ShopIndex] - (S.ShopIndex == 2 ? .66f : .36f)), q.Keeper.y); eye.transform.position = at + new Vector3(-d.x * 1.75f + d.y * .35f, .1f, -d.y * 1.75f - d.x * .35f); eye.transform.LookAt(at); faceAt = -1;
                if (!eye.targetTexture) face.texture = eye.targetTexture = new RenderTexture(320, 320, 16) { antiAliasing = 4 };
            }
            else look.text = Look();
            if (mask == 0) { mask = g.Cam.cullingMask; g.Cam.cullingMask = 1 << 5; Post(false); } // the street is hidden anyway, the graphics chip is needed here
            Refresh(); Nd best = null; int bs = -1; foreach (var d in nodes) { d.Fill = d.Rank; if (!d.Core) Gauge(d); int v = !d.Sale ? 0 : (d.Rich ? 8 : 4) - (d.Core ? 1 : 0) + (d.N.branch == S.Element ? 2 : 0) + (d.N.big ? 1 : 0); if (v > bs) { bs = v; best = d; } } Select(sel != null && sel.Sale ? sel : best ?? nodes[0], false);
        }
        public void Close() { if (mask == 0) return; g.Cam.cullingMask = mask; mask = 0; Post(true); }
        void Post(bool on) => g.Cam.GetUniversalAdditionalCameraData().renderPostProcessing = on;
        void Say(string t) => says.text = "<color=#ffc65a><b><size=106%>Крамниця \"" + ShopName[S.ShopIndex] + "\"</size></b></color>\n" + t;
        string Look()
        {
            string t = "<color=#b9add0>Tab: назад до бою</color>\n\n<b><size=32>Твій меч</size></b>\nШкода меча <color=#ffc65a>" + Pct(S[Stat.SwordDmg]) + "</color>\n\n<b>Нагороди за доставки</b>\n"; int c = 0;
            foreach (var w in S.B.rewards) if (S.Has(w.id)) { t += "<color=#ffc23a>" + w.name + "</color>\n<size=20>" + w.text + "</size>\n"; c++; } return c > 0 ? t : t + "<color=#b9add0>Ще жодної. Довези посилку</color>";
        }
        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";
        static string F(float v) => v.ToString("0.#", System.Globalization.CultureInfo.GetCultureInfo("uk-UA"));

        void Gauge(Nd d) => d.Ring.Set(d.Max, d.Fill, d.Full ? 3 : d.Rich ? 2 : d.State > 0 ? 1 : 0);
        void Refresh()
        {
            int got = 0, total = 0; var have = new int[6]; var all = new int[6]; foreach (var l in paths.Ways) l.From = S.Has(l.A);
            foreach (var d in nodes)
            {
                var n = d.N; int cost = S.Price(n); d.Rank = S.Rank(n.id); d.Max = S.MaxRank(n); d.Sale = S.CanTake(n); d.Rich = d.Sale && S.Coins >= cost; if (!d.Core) { have[n.branch] += d.Rank; all[n.branch] += d.Max; got += d.Rank; total += d.Max; }
                d.Lit = d.Rank > 0 && paths.Ways.TrueForAll(l => l.B != n.id || l.Lit >= 1); // the light has to arrive first
                int st = d.State = d.Lit ? 3 : d.Rank > 0 || d.Rich ? 2 : d.Sale ? 1 : 0; d.Tag.gameObject.SetActive(d.Sale);
                if (d.Sale) { d.Price.text = cost.ToString(); d.Price.color = d.Rich ? Pal.Yellow : Dear; float w = d.Price.GetPreferredValues(d.Price.text).x; d.Tag.sizeDelta = new Vector2(w + 46, 31); }
                if (d.Core) { d.Level.text = "<size=19><color=#f4ead6>рівень</color></size>\n" + d.Rank; continue; }
                Color e = Pal.Element[n.branch]; d.Pic.material = pic[st]; d.Pic.color = e; d.Lock.enabled = st == 0; d.Lock.color = new Color(.72f, .7f, .85f); d.Star.enabled = d.Full; Gauge(d);
                d.Frame.sprite = Ui.Spr(d.Frame.sprite.name.Substring(0, 8) + (st == 3 ? "1" : "0")); d.Frame.color = st == 3 ? Color.white : st == 2 ? Color.Lerp(Color.white, e, .25f) * 1.25f : st == 1 ? new Color(.95f, .92f, 1) : new Color(.6f, .58f, .7f);
                d.Glow.material = d.Rich ? pulse : steady; d.Glow.color = d.Rich ? new Color(1, .7f, .22f, 1) : new Color(e.r, e.g, e.b, .45f); d.Glow.enabled = st > 1; // gold light: the coins are enough
            }
            purse.text = S.Coins.ToString(); bought.text = "Рівнів узято: " + got + " з " + total;
            for (int e = 1; e < 5; e++) count[e].text = have[e] + "/" + all[e]; Color c = Pal.Element[S.Element]; bladeGlow.color = bladeGlow2.color = c; heart.color = new Color(c.r, c.g, c.b, .75f); paths.SetVerticesDirty(); if (!shop) look.text = Look();
        }

        void Select(Nd d, bool sound = true)
        {
            if (sel != d && sound) AudioHub.Play("card_hover", .35f); if (sel != null && sel != d && !sel.Core) sel.Box.SetSiblingIndex(core.GetSiblingIndex() + 1); sel = d; aim.transform.SetAsLastSibling(); if (!d.Core) d.Box.SetAsLastSibling(); /* its spikes would cover the prices around */ foreach (var b in bursts) b.transform.SetAsLastSibling(); var n = d.N; Color c = Pal.Element[n.branch]; string hex = ColorUtility.ToHtmlStringRGB(Color.Lerp(c, Color.white, .15f));
            aim.rectTransform.anchoredPosition = d.At; aim.color = Color.Lerp(c, Color.white, .4f); foreach (var r in route) if (r.State == 0) Shine(r, false); route.Clear(); var way = new List<Nd>(); if (d.State == 0) Missing(d, way); foreach (var l in paths.Ways) l.Want = d.State == 0 && route.Contains(by[l.B]); paths.SetVerticesDirty(); foreach (var r in route) if (r.State == 0) Shine(r, true);
            bigRing.gameObject.SetActive(!d.Core); bigPic.material = d.Core ? null : pic[3]; bigPic.color = d.Core ? Color.white : c;
            if (d.Core) { bigPic.sprite = Ui.Spr("tree_core"); bigFrame.sprite = Ui.Spr("tree_katana"); bigPic.rectTransform.sizeDelta = Vector2.one * 210; }
            else { string f = d.Frame.sprite.name; bigPic.sprite = Ui.Spr("node_" + n.id); bigFrame.sprite = Ui.Spr("frame_" + (f[6] == 's' ? 'b' : f[6]) + f[7] + "1"); bigPic.rectTransform.sizeDelta = Vector2.one * (f[6] == 'z' ? 130 : 142); bigRing.rectTransform.sizeDelta = Vector2.one * (f[6] == 'z' ? 197 : 216); bigRing.Set(d.Max, d.Rank, d.Full ? 3 : d.Rich ? 2 : 1); }
            const string Head = "\n\n<size=88%><b><color=#ffc65a>", End = "</color></b></size>\n"; string title = d.Core ? "Гострення меча" : n.name; int more = d.Rank - 1;
            string t = "<size=" + (title.Length > 13 ? 120 : 140) + "%><b><color=#" + hex + ">" + title + "</color></b></size>\n<size=86%><color=#b9add0>" + (d.Core ? "Серце кола" : n.branch == Sim.Mix ? "Мікс: " + Sides(n) : Name[n.branch] + (n.y == 4 ? ", вершина" : "")) + "</color></size>\n<size=112%><b>" + (d.Core ? "Рівень " + d.Rank + ", без межі" : d.Max > 1 ? "Рівень " + d.Rank + " з " + d.Max : d.Rank > 0 ? "Взято" : "Має один рівень") + "</b></size>";
            t += Head + (d.Rank > 0 ? "Зараз" : "Що дає") + End + n.text + (more > 0 ? "\n<color=#8fe06a>" + (d.Core ? "Нагострено " : "Підсилено ") + more + Form(more, " раз", " рази", " разів") + "</color>" : "");
            if (n.up != "" && (d.Rank == 0 || d.Sale)) t += Head + (d.Rank > 0 ? "Наступний рівень" : "Кожен наступний рівень") + End + n.up; t += "\n\n<size=90%>";
            if (d.State > 0) t += Numbers(d) + "</size>"; else { string need = ""; foreach (var q in n.need) need += (need == "" ? "" : ", ") + (S.Has(q) ? "<color=#8fe06a>" : "<color=#ff9a7a>") + by[q].N.name + "</color>"; t += "Спершу потрібно: " + need + "</size>"; }
            body.text = t; int cost = S.Price(n), rest = S.Coins - cost; priceIcon.gameObject.SetActive(d.Sale);
            if (d.Sale) price.text = "<size=44><b><indent=20%>" + (rest >= 0 ? "" : "<color=#b8a78c>") + cost + (rest >= 0 ? "" : "</color>") + "</indent></b></size>\n" + (rest >= 0 ? "<color=#f4ead6>Лишиться " + rest + "</color>" : "<color=#ff9a7a>Бракує " + -rest + Form(-rest, " монети", " монет", " монет") + "</color>");
            else if (d.Rank > 0) price.text = "<size=30><b><color=#ffc65a>" + (d.Max > 1 ? "Усі рівні взято" : "Вже твоє") + "</color></b></size>";
            else { float sum = 0; for (int i = 0; i < way.Count; i++) sum += Mathf.Round(way[i].N.price * (1 + S.B.magic.priceStep * (S.Bought + i))); price.text = "<color=#b9add0>Ще закрито</color>\n<color=#f4ead6>Увесь шлях: " + way.Count + Form(way.Count, " крок", " кроки", " кроків") + ",\n" + sum + Form((int)sum, " монета", " монети", " монет") + "</color>"; }
            hint.text = !shop ? "Купити можна в крамниці" : d.Rich ? "Клік або Enter: купити" : d.Sale ? "Монети падають із зомбі" : "Стрілки: інший баф"; hint.color = shop && d.Rich ? Pal.Yellow : Dimmed;
        }
        static string Form(int n, string one, string few, string many) { int a = n % 10, b = n % 100; return a == 1 && b != 11 ? one : a > 1 && a < 5 && (b < 12 || b > 14) ? few : many; }
        static void Shine(Nd d, bool on) { d.Frame.color = on ? new Color(1, .93f, .74f) : new Color(.6f, .58f, .7f); d.Glow.enabled = on; d.Glow.color = new Color(1, .76f, .3f, .9f); }
        // What is still to be bought on the way to a locked node, in a possible order.
        void Missing(Nd d, List<Nd> way) { if (S.Has(d.N.id) || !route.Add(d)) return; foreach (var q in d.N.need) if (by.TryGetValue(q, out var m)) Missing(m, way); way.Add(d); }
        string Sides(Balance.Node n) { string t = ""; foreach (var q in n.need) t += (t == "" ? "" : " і ") + Name[by[q].N.branch].ToLower(); return t; }
        string Numbers(Nd d)
        {
            var n = d.N; float part = d.Rank > 0 ? .5f : 1, now = S[Stat.SwordDmg]; string Row(string label, float a, float b, Func<float, string> f) => label + " " + (d.Rank > 0 && !d.Sale ? "<color=#8fe06a>" + f(a) + "</color>" : f(a) + " > <color=#8fe06a>" + f(b) + "</color>") + "\n"; // the same halves as in Sim.Own
            string t = Row("Шкода меча", now, now + S.B.magic.swordStep + (d.Core ? S.B.magic.coreStep : 0), Pct);
            if (n.stat == "DashCost") t += Row("Ривок коштує", S.DashCost, S.DashCost + S.B.hero.dashCost * n.add * part, F); if (n.stat == "Magnet") t += Row("Магніт, м", S.MagnetR, S.MagnetR + S.B.hero.magnet * n.add * part, F); if (n.stat == "Speed") t += Row("Швидкість", S.B.hero.speed * S[Stat.Speed], S.B.hero.speed * (S[Stat.Speed] + n.add * part), F); return t;
        }

        public void Bought(string id)
        {
            var d = by[id]; beat = 1; if (S.ShopIndex >= 0) Say(d.N.y == 4 ? "Вершина! Про такий меч складають пісні" : Thanks[d.N.branch]); bool first = S.Rank(id) == 1; if (first) foreach (var l in paths.Ways) if (l.B == id) l.Lit = .001f; Refresh(); if (!first && d.Lit) Burst(d); Select(d, false); // the next ranks flash at once, their path is already lit
        }
        public void Refused(string id) { by[id].Pop = -1; }
        void Burst(Nd d) { var b = bursts.Find(x => x.gameObject.activeSelf && x.rectTransform.anchoredPosition == d.At) ?? bursts.Find(x => !x.gameObject.activeSelf) ?? bursts[0]; /* quick purchases restart one flash, not pile up white */ Color c = Pal.Element[d.N.branch]; b.rectTransform.anchoredPosition = d.At; b.rectTransform.sizeDelta = Vector2.one * d.Size * (d.N.y == 4 ? 5 : 3.6f); b.color = new Color(c.r, c.g, c.b, 0); b.gameObject.SetActive(true); d.Pop = 1; if (d.N.big) AudioHub.Play("rare_card", .6f); }

        static Vector2 Dir()
        {
            Vector2 v = default; var k = Keyboard.current; if (k != null) { if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y++; if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y--; if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x++; if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x--; }
            var p = Gamepad.current; if (p != null) { Vector2 s = p.leftStick.ReadValue(); if (s.magnitude > .55f) v += Polar(Mathf.Round(Mathf.Atan2(s.y, s.x) * Mathf.Rad2Deg / 45) * 45, 1); v += p.dpad.ReadValue(); } return v.sqrMagnitude > .1f ? v.normalized : Vector2.zero;
        }
        // The nearest node in that direction: sideways distance counts more, so "up" never jumps to a neighbour side.
        int Next(int from, Vector2 dir) { int best = from; float bd = 1e9f; for (int i = 0; i < nodes.Count; i++) { Vector2 o = nodes[i].At - nodes[from].At; float m = o.magnitude, c = Vector2.Dot(o, dir); if (i == from || c < m * .5f) continue; float v = m * (1 + 2.2f * (1 - c / m)); if (v < bd) { bd = v; best = i; } } return best; }
        void Keys(float dt)
        {
            Vector2 v = Dir(); if ((v - held).sqrMagnitude > .01f) { held = v; hold = .34f; if (v != Vector2.zero) Move(v); } else if (v != Vector2.zero && (hold -= dt) < 0) { hold = .13f; Move(v); }
            var k = Keyboard.current; var p = Gamepad.current; if (shop && sel != null && age > .5f && (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || p != null && p.buttonSouth.wasPressedThisFrame)) g.Hud.BuyNode(sel.N.id);
        }
        void Move(Vector2 v) { var to = nodes[Next(nodes.IndexOf(sel), v)]; if (to != sel) Select(to); }

        public void Update(float dt)
        {
            age += dt; float t = Time.unscaledTime; Shader.SetGlobalFloat("_NightUi", t % 900); Keys(dt); bool grew = false;
            foreach (var l in paths.Ways) if (l.Lit > 0 && l.Lit < 1) { l.Lit = Mathf.Min(1, l.Lit + dt / .32f); grew = true; } if (grew) paths.SetVerticesDirty();
            if (grew) { bool new_ = false; foreach (var d in nodes) if (!d.Lit && S.Has(d.N.id) && paths.Ways.TrueForAll(l => l.B != d.N.id || l.Lit >= 1)) { d.Lit = new_ = true; Burst(d); } if (new_) { Refresh(); if (sel != null) Select(sel, false); } }
            foreach (var b in bursts) if (b.gameObject.activeSelf) { var c = b.color; c.a += dt / .75f; b.color = c; if (c.a >= 1) b.gameObject.SetActive(false); }
            foreach (var d in nodes)
            {
                if (!d.Core && d.Fill != (d.Lit ? d.Rank : 0)) { d.Fill = Mathf.MoveTowards(d.Fill, d.Lit ? d.Rank : 0, dt * 4); Gauge(d); }
                float was = d.Box.localScale.x, want = d == sel && d.N.y < 4 && !d.Core ? 1.22f : 1, now = Mathf.Lerp(was, want, 1 - Mathf.Exp(-16 * dt)); if (d.Pop != 0) { d.Pop = Mathf.MoveTowards(d.Pop, 0, dt * 3.5f); now += d.Pop > 0 ? d.Pop * dt * 5 : 0; d.Box.anchoredPosition = d.At + (d.Pop < 0 ? new Vector2(Mathf.Sin(d.Pop * 26) * 7 * -d.Pop, 0) : Vector2.zero); } if (Mathf.Abs(now - was) > .0005f) d.Box.localScale = Vector3.one * now;
                if (d == sel) aim.rectTransform.sizeDelta = Vector2.one * d.Size * now * (d.N.y == 4 || d.Core ? 1.04f : 1.1f);
            }
            beat = Mathf.MoveTowards(beat, 0, dt * 1.6f); float b2 = beat * beat; blade.localScale = Vector3.one * (1 + .16f * b2 + .012f * Mathf.Sin(t * 1.8f)); blade.localRotation = Quaternion.Euler(0, 0, b2 * Mathf.Sin(beat * 22) * 5); var gc = bladeGlow.color; gc.a = .7f + .25f * Mathf.Sin(t * 2.2f) + b2; bladeGlow.color = gc;
            int side = sel == null || sel.N.branch == Sim.Mix ? -1 : sel.N.branch - 1; for (int i = 0; i < 4; i++) hot[i] = Mathf.Lerp(hot[i], (side < 0 || side == i ? 1 : .42f) + .3f * S.Owned[i + 1] / 11, 1 - Mathf.Exp(-7 * dt)); disc.SetVector("_Hot", hot);
            float e = Mathf.Clamp01(age / .28f), q = 1 + 2.2f * Mathf.Pow(e - 1, 3) + 1.2f * Mathf.Pow(e - 1, 2); wheel.localScale = Vector3.one * noScale * Mathf.Lerp(.82f, 1, q);
            if (shop && face.texture && t - faceAt > .033f) { faceAt = t; eye.Render(); }
        }

        // ---------- for tests ----------
        public bool Shown(string id) => by[id].Lit && (by[id].Core || by[id].Ring.Fill == by[id].Rank); public string Chosen => sel.N.id; public RectTransform BoxOf(string id) => by[id].Box;
        // Every text of the panel with the present purchases: the smallest letters and what does not fit.
        public string Texts() { string bad = ""; float min = 99; var was = sel; foreach (var d in nodes) { Select(d, false); foreach (var x in new[] { body, price, hint }) { x.ForceMeshUpdate(); if (x.isTextOverflowing || x.preferredHeight > x.rectTransform.rect.height + 1) bad += d.N.id + " "; } min = Mathf.Min(min, body.fontSize); } Select(was, false); return $"panel texts, smallest letters {min:0.0}: " + (bad == "" ? "ok" : "FAIL " + bad); } public void Point(string id) => Select(by[id], false);
        public string Check()
        {
            string bad = ""; float gap = 1e9f; for (int i = 0; i < nodes.Count; i++) { var a = nodes[i]; if (Mathf.Max(Mathf.Abs(a.At.x), Mathf.Abs(a.At.y)) + a.Size / 2 > 540) bad += a.N.id + " leaves the screen; "; for (int j = i + 1; j < nodes.Count; j++) { var b = nodes[j]; float d = (a.At - b.At).magnitude - (a.Size + b.Size) / 2 * In; gap = Mathf.Min(gap, d); if (d < 4) bad += a.N.id + " touches " + b.N.id + "; "; } }
            for (int from = 0; from < nodes.Count; from++) { var seen = new HashSet<int> { from }; var q = new Queue<int>(seen); while (q.Count > 0) { int i = q.Dequeue(); for (int k = 0; k < 8; k++) { int n = Next(i, Polar(k * 45, 1)); if (seen.Add(n)) q.Enqueue(n); } } for (int i = 0; i < nodes.Count; i++) if (!seen.Contains(i)) bad += "keys do not reach " + nodes[i].N.id + " from " + nodes[from].N.id + "; "; }
            Vector3[] w = new Vector3[4]; info.GetWorldCorners(w); float edge = wheel.InverseTransformPoint(w[0]).x; if (edge < Rim) bad += "the panel covers the circle; "; return $"smallest gap {gap:0} units, panel {edge - Rim:0} units away from the rim. " + (bad == "" ? "ok" : "FAIL " + bad);
        }
    }

    public class TreeHit : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler { public Action In, Click; public void OnPointerEnter(PointerEventData e) => In(); public void OnPointerClick(PointerEventData e) => Click(); }

    // Ranks round a medallion: segments over the top, a closed gold ring when all are taken. The numbers ride in the vertices, so all rings share one material.
    public class TreeRing : MaskableGraphic
    {
        float ranks = 1, fill, look; public float Fill => fill; public void Set(int max, float f, int state) { ranks = Mathf.Min(max, 15); fill = f; look = state; SetVerticesDirty(); } // state: 0 locked, 1 waits, 2 the next rank can be bought, 3 finished
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (ranks < 2 && look < 3) return; var r = rectTransform.rect; for (int i = 0; i < 4; i++) { float x = i == 1 || i == 2 ? 1 : 0, y = i > 1 ? 1 : 0; var v = UIVertex.simpleVert; v.position = new Vector3(r.xMin + r.width * x, r.yMin + r.height * y); v.color = color; v.uv0 = new Vector4(x, y, ranks + look * 16, fill); vh.AddVert(v); } vh.AddTriangle(0, 1, 2); vh.AddTriangle(0, 2, 3);
        }
    }

    // All paths of the circle in one mesh. Across: -1..1, along: 0..1 and how far the light has run; the rest is in the shader.
    public class TreePaths : MaskableGraphic
    {
        public class Line
        {
            public readonly string A, B; public readonly Color C; public readonly Vector2[] P; public readonly float[] L; public float Lit; public bool From, Want;
            public Line(string a, string b, Color c, Vector2[] p, int soft)
            {
                A = a; B = b; C = c; for (; soft > 0; soft--) { var q = new List<Vector2> { p[0] }; for (int i = 0; i < p.Length - 1; i++) { q.Add(Vector2.Lerp(p[i], p[i + 1], .25f)); q.Add(Vector2.Lerp(p[i], p[i + 1], .75f)); } q.Add(p[p.Length - 1]); p = q.ToArray(); } // corners are cut twice, that makes them round
                P = p; L = new float[p.Length]; for (int i = 1; i < p.Length; i++) L[i] = L[i - 1] + (p[i] - p[i - 1]).magnitude;
            }
        }
        public readonly List<Line> Ways = new List<Line>(); const float Half = 13;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); for (int layer = 0; layer < 3; layer++) foreach (var w in Ways) if ((w.Lit > 0 ? 2 : w.Want ? 1 : 0) == layer) // light lies on top
            {
                int k = vh.currentVertCount; Color32 c = new Color(w.C.r, w.C.g, w.C.b, w.From ? 1 : 0); float all = w.L[w.L.Length - 1];
                for (int i = 0; i < w.P.Length; i++)
                {
                    Vector2 d = (w.P[Mathf.Min(i + 1, w.P.Length - 1)] - w.P[Mathf.Max(i - 1, 0)]).normalized, n = new Vector2(-d.y, d.x) * Half; for (int s = -1; s < 2; s += 2) { var v = UIVertex.simpleVert; v.position = w.P[i] + n * s; v.color = c; v.uv0 = new Vector4(w.L[i], s, w.L[i] / all, w.Lit + (w.Want ? 2 : 0)); vh.AddVert(v); }
                    if (i > 0) { int q = k + i * 2; vh.AddTriangle(q - 2, q - 1, q + 1); vh.AddTriangle(q - 2, q + 1, q); }
                }
            }
        }
    }
}

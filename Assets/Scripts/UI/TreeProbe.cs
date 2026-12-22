using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Night
{
    // Test of the upgrade circle in a built app: add -tree to a -probe run. Walks through the states of the screen, presses real keys, takes pictures, measures frames. Never made in a normal launch.
    [DefaultExecutionOrder(-100)]
    public class TreeProbe : MonoBehaviour
    {
        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot() { if (Arg("-probe") != null && Array.IndexOf(Environment.GetCommandLineArgs(), "-tree") >= 0) new GameObject("TreeProbe").AddComponent<TreeProbe>(); }
        Game g; Sim S => g.Sim; bool shop = true, on; string dir, log = ""; int shot; readonly List<float> ms = new List<float>(); bool measure; Texture2D page;
        // The bot buys and leaves as soon as it sees a shop in Update, so the shop exists only while the interface looks.
        void Update() { if (on && g) { g.State = Game.St.Grid; S.Phase = Phase.Running; } }
        void LateUpdate() { if (on && g) { Now(); Asset.renderScale = 1; Asset.msaaSampleCount = 1; /* in a window the interface is drawn at full size, without smoothing */ if (measure) ms.Add(Time.unscaledDeltaTime * 1000); } }
        void Now() => S.Phase = shop ? Phase.Shop : Phase.Running; // coroutines run between Update and LateUpdate
        void Open() { Now(); g.Hud.Tree.Open(); } void Buy(string id) { Now(); g.Hud.BuyNode(id); }
        static UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset Asset => (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        void Say(string t) { log += t + "\n"; File.WriteAllText(Path.Combine(dir, "tree.txt"), log); }
        void Photo(string n) { var rt = g.Cam.targetTexture; var old = RenderTexture.active; RenderTexture.active = rt; if (!page) page = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); page.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); page.Apply(); RenderTexture.active = old; File.WriteAllBytes(Path.Combine(dir, $"tree_{shot++:00}_{n}.png"), page.EncodeToPNG()); }
        void Give(string ids) { foreach (var n in S.B.nodes) foreach (var w in ids.Split(' ')) { int k = ids == "all" ? n.branch > 0 ? S.MaxRank(n) : 0 : w.StartsWith(n.id + "*") ? w[w.Length - 1] - '0' : w == n.id ? 1 : 0; for (; k > 0 && S.CanTake(n); k--) { S.Give(n.id); S.Bought++; } } } // "l1*3" gives three ranks
        void Need(bool ok, string what) => Say((ok ? "ok   " : "FAIL ") + what);
        void Pad(GamepadState s) => InputSystem.QueueStateEvent(Gamepad.current ?? InputSystem.AddDevice<Gamepad>(), s);
        System.Collections.IEnumerator Tap(Key k) { Press(k); yield return null; yield return null; Press(); yield return null; yield return null; }
        System.Collections.IEnumerator Tap(GamepadButton b) { Pad(new GamepadState().WithButton(b)); yield return null; yield return null; Pad(new GamepadState()); yield return null; yield return null; }
        // What the pointer would hit in the middle of a node, asked the same way as the interface does it.
        GameObject Under(string id) { var box = g.Hud.Tree.BoxOf(id); var e = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(g.Cam, box.position) }; var l = new List<RaycastResult>(); box.GetComponentInParent<UnityEngine.UI.GraphicRaycaster>().Raycast(e, l); return l.Count > 0 ? l[0].gameObject : null; }
        void Press(params Key[] k) => InputSystem.QueueStateEvent(Keyboard.current ?? InputSystem.AddDevice<Keyboard>(), new KeyboardState(k));
        static WaitForSecondsRealtime W(float t) => new WaitForSecondsRealtime(t);
        // One part of the screen switched off at a time, in short rounds: a busy moment on the Mac hits every case alike.
        System.Collections.IEnumerator Costs(string name)
        {
            string[] what = { name, "  no effects on disc", "  no glows", "  no keeper", "  nothing at all" }; var all = new List<float>[what.Length]; var disc = GameObject.Find("disc").GetComponent<UnityEngine.UI.Image>(); var mat = disc.material; var canvas = disc.GetComponentInParent<Canvas>(); var glows = Array.FindAll(g.Hud.Tree.Root.GetComponentsInChildren<UnityEngine.UI.Image>(), x => x.name == "circle_soft");
            for (int k = 0; k < what.Length * 6; k++)
            {
                int c = k % what.Length; disc.material = c == 1 ? null : mat; foreach (var x in glows) x.enabled = c != 2; if (shop != (c != 3)) { shop = c != 3; Open(); } canvas.enabled = c != 4; yield return W(.15f); ms.Clear(); measure = true; yield return W(.5f); measure = false; (all[c] ??= new List<float>()).AddRange(ms);
            }
            canvas.enabled = true; for (int c = 0; c < what.Length; c++) { all[c].Sort(); Say($"{what[c],-22} frames {all[c].Count}: best quarter {all[c][all[c].Count / 4]:0.0} ms, median {all[c][all[c].Count / 2]:0.0}"); }
        }
        System.Collections.IEnumerator Start()
        {
            dir = Arg("-probe"); yield return W(3); g = FindFirstObjectByType<Game>(); var tree = g.Hud.Tree; S.ShopIndex = int.Parse(Arg("-shop") ?? "0"); S.Coins = 20; on = true; float worst = 0; for (int i = 0; i < 12; i++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime * 1000); } Say($"worst of the first 12 frames {worst:0} ms"); yield return W(1);
            Say(g.Cam.pixelWidth + "x" + g.Cam.pixelHeight + ", " + tree.Check()); Say(tree.Texts()); Photo("fresh"); yield return Costs("fresh");
            Give("l1"); S.Coins = 9; Open(); yield return W(.8f); Photo("poor"); int bank = S.Coins; yield return Tap(Key.Enter); Need(S.Coins == bank && S.Rank(tree.Chosen) <= 1, "no coins, no purchase");
            // the middle by real keys and a real gamepad
            tree.Point("l1"); yield return Tap(Key.DownArrow); Need(tree.Chosen == "core", "Down from the first lightning node chooses the blade"); yield return Tap(Key.DownArrow); Need(tree.Chosen == "m1", "Down again chooses the first moon node");
            yield return Tap(GamepadButton.DpadUp); Need(tree.Chosen == "core", "the gamepad comes back to the blade"); S.Coins = 1000; Open(); tree.Point("core"); yield return W(.6f); int was = S.Rank("core"); yield return Tap(GamepadButton.South); Need(S.Rank("core") == was + 1, "the gamepad sharpens the blade");
            was = S.Rank("core"); bank = S.Coins; for (int i = 0; i < 4; i++) { Photo("core_buy" + i); yield return Tap(Key.Enter); } Need(S.Rank("core") == was + 4 && S.Coins < bank, "four sharpenings in a row, a key press each"); yield return W(1); Photo("core");
            foreach (var n in S.B.nodes) { var hit = Under(n.id); if (hit == null || !hit.GetComponent<TreeHit>() || !hit.transform.IsChildOf(tree.BoxOf(n.id))) Say("FAIL the pointer misses " + n.id); } { var hit = Under("core"); was = S.Rank("core"); tree.Point("l1"); var e = new PointerEventData(EventSystem.current); ExecuteEvents.Execute(hit, e, ExecuteEvents.pointerEnterHandler); bool chosen = tree.Chosen == "core"; Now(); ExecuteEvents.Execute(hit, e, ExecuteEvents.pointerClickHandler); Need(chosen && S.Rank("core") == was + 1, "the pointer chooses and sharpens the blade"); }
            Give("l1*4 l2*2 l3 l7*3 l9*2 f1*3 f3*2 f4 f5*4 w1*2 w3*4 w4 m1*4 m3*2 m7*2"); S.Coins = 400; Open(); yield return W(.6f); Need(Array.TrueForAll("l1 l2 l7 f3 w1 m1 m3".Split(' '), tree.Shown), "all rings show their ranks right after opening"); Say(tree.Texts()); tree.Point("m11"); yield return W(.4f); Photo("locked"); tree.Point("m1"); yield return W(.4f); Photo("half"); tree.Point("l1"); yield return W(.4f); Photo("full_node"); tree.Point("w4"); yield return W(.4f); Photo("single");
            bank = S.Coins; tree.Point("l1"); yield return Tap(Key.Enter); Need(S.Coins == bank && S.Rank("l1") == 5, "the last rank is the last");
            S.Coins = 5000; Open(); tree.Point("w8"); yield return W(.6f); Press(Key.Enter); yield return null; yield return null; Press(); for (int i = 0; i < 6; i++) { yield return W(.09f); if (i > 0) Photo("buy" + i); } Need(S.Rank("w8") == 1 && S.Coins < 5000, "Enter buys the chosen node"); yield return W(.5f); Need(tree.Shown("w8"), "the light reaches it");
            float from = Time.unscaledTime; for (int i = 0; i < 3; i++) { yield return Tap(Key.Enter); Photo("rank" + i); } Need(S.Rank("w8") == 4, $"three more ranks in a row, {Time.unscaledTime - from:0.00} s with pictures"); yield return W(.8f); Photo("ranked"); Need(tree.Shown("w8"), "its ring is full"); bank = S.Coins; yield return Tap(Key.Enter); Need(S.Rank("w8") == 4 && S.Coins == bank, "a full node takes no more coins");
            tree.Point("m2"); yield return Tap(Key.Enter); yield return Tap(Key.Enter); Need(S.Rank("m2") == 2, "the second rank does not wait for the light"); yield return W(1); Need(tree.Shown("m2"), "both ranks are shown after the light");
            S.Coins = 60; Open(); tree.Point("m1"); yield return W(.6f); Photo("dear_rank"); Say(tree.Texts());
            Give("l8 l4 l5 l10*2 l6 l9 l5"); S.Coins = 2000; Open(); yield return W(.5f); Buy("l11"); yield return W(.5f); Photo("final_burst"); yield return W(1.2f); Photo("final"); Buy("x1"); yield return W(1.4f); Photo("mix"); Need(tree.Shown("l11") && tree.Shown("x1"), "a last node and a mix light up");
            shop = false; Open(); yield return null; Open(); yield return W(.7f); Photo("tab"); shop = true; yield return null;
            for (int i = 0; i < 4; i++) Give("all"); S.Coins = 9999; Open(); Say(tree.Texts()); tree.Point("f11"); yield return W(1); Photo("all"); tree.Point("core"); yield return W(.5f); Photo("all_core"); yield return Costs("all bought"); Say("done"); on = false; shop = false;
        }
    }
}

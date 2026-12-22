using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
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
        void Give(string ids) { foreach (var n in S.B.nodes) if (ids == "all" || Array.IndexOf(ids.Split(' '), n.id) >= 0) if (n.branch > 0 && !S.Has(n.id)) { S.Give(n.id); S.Bought++; } }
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
            Say(g.Cam.pixelWidth + "x" + g.Cam.pixelHeight + ", " + tree.Check()); Photo("fresh"); yield return Costs("fresh");
            Give("l1"); S.Coins = 9; Open(); yield return W(.8f); Photo("poor");
            Give("l2 l3 l7 l9 f1 f3 f4 f5 w1 w3 w4 m1 m3 m7"); S.Coins = 400; Open(); yield return W(.6f); tree.Point("m11"); yield return W(.4f); Photo("locked"); tree.Point("w8"); yield return W(.4f); Photo("half");
            int had = S.Coins; Press(Key.Enter); yield return null; yield return null; Press(); for (int i = 0; i < 6; i++) { yield return W(.09f); if (i > 0) Photo("buy" + i); } Say((S.Has("w8") && S.Coins < had ? "ok   " : "FAIL ") + "Enter buys the chosen node"); yield return W(.5f); Say((tree.Shown("w8") ? "ok   " : "FAIL ") + "the light reaches it");
            tree.Point("l1"); Press(Key.DownArrow); yield return null; yield return null; Press(); yield return W(.5f); Photo("moved"); Press(Key.Space); yield return null; yield return null; Press(); yield return W(1);
            Give("l8 l4 l5 l10 l6"); S.Coins = 900; Open(); yield return W(.5f); Buy("l11"); yield return W(.5f); Photo("final_burst"); yield return W(1.2f); Photo("final"); Buy("x1"); yield return W(1.4f); Photo("mix"); Say((tree.Shown("l11") && tree.Shown("x1") ? "ok   " : "FAIL ") + "a last node and a mix light up");
            shop = false; Open(); yield return null; Open(); yield return W(.7f); Photo("tab"); shop = true; yield return null;
            Give("all"); S.Coins = 77; Open(); tree.Point("f11"); yield return W(1); Photo("all"); yield return Costs("all bought"); Say("done"); on = false; shop = false;
        }
    }
}

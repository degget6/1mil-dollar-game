using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Night.EditorTools
{
    // Dev only: close pictures of the menu heroine in the real scene without building the game.
    public static class HeroShots
    {
        public static void Run()
        {
            var args = System.Environment.GetCommandLineArgs(); if (args.Contains("-bake")) typeof(NightBuild).GetMethod("Assets", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null); string outDir = args[System.Array.IndexOf(args, "-out") + 1]; EditorSceneManager.OpenScene("Assets/Scenes/Main.unity"); EditorSceneManager.OpenScene("Assets/Scenes/City0.unity", OpenSceneMode.Additive); var cam = Camera.main; string path = "Assets/Art/Baked/MenuHero.prefab"; bool game = args.Contains("-game"); if (game) path = "Assets/Art/Baked/" + (args.Contains("-model") ? args[System.Array.IndexOf(args, "-model") + 1] : "Hero") + ".prefab";
            var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); g.transform.SetPositionAndRotation(new Vector3(-3, 0, 52), Quaternion.identity); var eyes = g.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Eye_")).Select(t => (t, Quaternion.Inverse(t.rotation) * Vector3.forward)).ToArray(); g.transform.rotation = Quaternion.Euler(0, 182, 0); Shader.SetGlobalVector("_HeroPos", g.transform.position); /* the city fades props near the camera with a dot pattern: keep the cameras clear of props */ foreach (var c in g.GetComponentsInChildren<Animation>()) { var clip = c.GetClip("Idle"); if (clip) clip.SampleAnimation(g, 0); }
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = r.forceMatrixRecalculationPerRender = true; MenuHero.Lamps(g.transform.rotation); int bi = System.Array.IndexOf(args, "-blink"); if (bi >= 0) { float shut = float.Parse(args[bi + 1], System.Globalization.CultureInfo.InvariantCulture); Transform hd = g.GetComponentsInChildren<Transform>().First(t => t.name == "Head"); var right = Vector3.Cross(Vector3.up, g.transform.forward); foreach (var t in g.GetComponentsInChildren<Transform>()) { if (t.name.StartsWith("Lid_")) t.rotation = Quaternion.AngleAxis(41 * shut, right) * t.rotation; if (t.name.StartsWith("Eye_")) t.position -= g.transform.forward * .0022f * shut; } }
            void Gaze() { foreach (var (t, axis) in eyes) if (Vector3.Angle(cam.transform.position - t.position, g.transform.forward) < 60) MenuHero.Aim(t, axis, g.transform.forward, cam.transform.position); }
            cam.fieldOfView = 24; int k = 0; var body = g.transform; cam.nearClipPlane = .05f;
            bool swing = args.Contains("-swing"); if (swing || args.Contains("-poses"))
            {   // the small heroine in every clip, front row and back row; -swing: every frame of the three slashes one after another
                var list = new[] { ("Idle", 0f), ("Idle", 1f), ("Run", 0f), ("Run", .14f), ("Run", .28f), ("Run", .42f), ("Dash", .12f), ("Jump", .1f), ("Jump", .4f), ("Fall", .3f), ("Land", .06f), ("Slash1", .06f), ("Slash1", .13f), ("Slash2", .06f), ("Slash2", .14f), ("Slash3", .08f), ("Slash3", .18f), ("Hurt", .08f), ("Death", .4f), ("Death", 1.2f), ("Victory", .7f), ("Victory", 1.6f) }; if (swing) list = Enumerable.Range(0, 48).Select(i => ("Slash" + (i / 16 + 1), Mathf.Min(i % 16 / 30f, i < 32 ? .4f : .5f))).ToArray();
                const int W = 260, H = 340; int cols = swing ? 16 : 11, rows = list.Length * 2 / cols; var sheet = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false); var clips = g.GetComponentInChildren<Animation>(); cam.fieldOfView = 26; var small = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = small;
                for (int i = 0; i < list.Length * 2; i++)
                {
                    var (n, t) = list[i % list.Length]; clips.GetClip(n).SampleAnimation(clips.gameObject, t); var from = body.position + Vector3.up * 1.5f + body.rotation * Quaternion.Euler(0, i < list.Length ? 30 : 205, 0) * Vector3.forward * 5; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(body.position + Vector3.up * .95f - from));
                    for (int w = 0; w < (i == 0 ? 5 : 2); w++) cam.Render(); RenderTexture.active = small; sheet.ReadPixels(new Rect(0, 0, W, H), i % cols * W, (rows - 1 - i / cols) * H);
                }
                sheet.Apply(); File.WriteAllBytes(Path.Combine(outDir, swing ? "swing.png" : "poses.png"), sheet.EncodeToPNG()); Debug.Log("NIGHT shots poses"); EditorApplication.Exit(0); return;
            }
            if (args.Contains("-portraits"))
            {   // big pictures for the owner: face, front, back; height of the camera, height it looks at, distance, turn, lens
                foreach (var (n, h, at, d, yaw, fov) in new[] { ("1_face", 1.60f, 1.575f, 1.25f, -8f, 22f), ("2_front", 1.05f, .90f, 5.2f, 3f, 25f), ("2b_threequarter", 1.05f, .90f, 5.2f, -35f, 25f), ("2c_left", 1.05f, .90f, 5.2f, -90f, 25f), ("2d_right", 1.05f, .90f, 5.2f, 90f, 25f), ("3_back", 1.15f, .90f, 5.2f, 205f, 25f), ("5_model", .98f, .90f, 4.62f, 3f, 25f) })
                {
                    cam.fieldOfView = fov; var look = body.position + Vector3.up * at; var from = body.position + Vector3.up * h + body.rotation * Quaternion.Euler(0, yaw, 0) * Vector3.forward * d; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(look - from)); Gaze(); var rt = new RenderTexture(1200, 1600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                    cam.targetTexture = rt; for (int w = 0; w < 5; w++) cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1200, 1600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1200, 1600), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(outDir, n + ".png"), t.EncodeToPNG()); cam.targetTexture = null;
                }
                var hands = new Texture2D(3 * 700, 2 * 700, TextureFormat.RGB24, false); var hr = new RenderTexture(700, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 }; cam.targetTexture = hr; cam.fieldOfView = 20;
                for (int i = 0; i < 6; i++)
                {   // each hand from the front, from outside, from behind
                    var hand = g.GetComponentsInChildren<Transform>().First(t => t.name == (i < 3 ? "Hand_R" : "Hand_L")); var at = hand.position + Vector3.down * .07f; float yaw = new[] { 0f, i < 3 ? 90f : -90f, 180f }[i % 3]; var from = at + body.rotation * Quaternion.Euler(0, yaw, 0) * new Vector3(0, .1f, 1.15f); cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
                    cam.Render(); cam.Render(); RenderTexture.active = hr; hands.ReadPixels(new Rect(0, 0, 700, 700), i % 3 * 700, (1 - i / 3) * 700);
                }
                hands.Apply(); File.WriteAllBytes(Path.Combine(outDir, "7_hands.png"), hands.EncodeToPNG()); cam.targetTexture = null;
                Debug.Log("NIGHT shots portraits"); EditorApplication.Exit(0); return;
            }
            foreach (var (h, d, yaw, side) in new[] { (1.60f, 1.35f, 12f, 0f), (1.60f, 1.35f, -32f, 0f), (1.60f, bi >= 0 ? .6f : 1.35f, bi >= 0 ? 8f : 60f, 0f), (1.02f, 4.6f, 12f, 0f), (1.02f, 4.6f, -35f, 0f), (1.02f, 4.6f, 180f, 0f), (1.28f, 2.3f, 12f, 0f), (1.28f, 2.3f, 200f, 0f), (.95f, 1.5f, 15f, -.33f), (.95f, 1.5f, -15f, .33f) })
            {
                var rot = body.rotation * Quaternion.Euler(0, 180 + yaw, 0); cam.transform.SetPositionAndRotation(body.position + Vector3.up * h + body.right * -side + rot * new Vector3(0, 0, -d), rot); Gaze();
                var rt = new RenderTexture(620, 760, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; if (k == 0) for (int w = 0; w < 4; w++) cam.Render(); cam.Render(); /* the editor binds stale textures in its first frames */ RenderTexture.active = rt; var t = new Texture2D(620, 760, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 620, 760), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(outDir, $"u{k++}.png"), t.EncodeToPNG()); cam.targetTexture = null;
            }
            Debug.Log("NIGHT shots " + k); EditorApplication.Exit(0);
        }
    }
}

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
            var args = System.Environment.GetCommandLineArgs(); if (args.Contains("-bake")) typeof(NightBuild).GetMethod("Assets", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null); string outDir = args[System.Array.IndexOf(args, "-out") + 1]; EditorSceneManager.OpenScene("Assets/Scenes/Main.unity"); EditorSceneManager.OpenScene("Assets/Scenes/City0.unity", OpenSceneMode.Additive); var cam = Camera.main; string path = "Assets/Art/Baked/MenuHero.prefab"; bool game = args.Contains("-game"); if (game) path = "Assets/Art/Baked/Hero.prefab";
            var g = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)); g.transform.SetPositionAndRotation(new Vector3(-3, 0, 52), Quaternion.Euler(0, 182, 0)); foreach (var c in g.GetComponentsInChildren<Animation>()) { var clip = c.GetClip("Idle"); if (clip) clip.SampleAnimation(g, 0); }
            foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true; MenuHero.Lamps(g.transform.rotation); int bi = System.Array.IndexOf(args, "-blink"); if (bi >= 0) { float shut = float.Parse(args[bi + 1], System.Globalization.CultureInfo.InvariantCulture); Transform hd = g.GetComponentsInChildren<Transform>().First(t => t.name == "Head"); var right = Vector3.Cross(Vector3.up, g.transform.forward); foreach (var t in g.GetComponentsInChildren<Transform>()) { if (t.name.StartsWith("Lid_")) t.rotation = Quaternion.AngleAxis(41 * shut, right) * t.rotation; if (t.name.StartsWith("Eye_")) t.position -= g.transform.forward * .0022f * shut; } }
            cam.fieldOfView = 24; int k = 0; var body = g.transform; cam.nearClipPlane = .05f;
            if (args.Contains("-portraits"))
            {   // big pictures for the owner: face, front, back; height of the camera, height it looks at, distance, turn, lens
                foreach (var (n, h, at, d, yaw, fov) in new[] { ("1_face", 1.60f, 1.575f, 1.25f, -8f, 22f), ("2_front", 1.05f, .90f, 5.2f, 28f, 25f), ("3_back", 1.15f, .90f, 5.2f, 205f, 25f), ("5_model", .98f, .90f, 4.62f, 10f, 25f) })
                {
                    cam.fieldOfView = fov; var look = body.position + Vector3.up * at; var from = body.position + Vector3.up * h + body.rotation * Quaternion.Euler(0, yaw, 0) * Vector3.forward * d; cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(look - from)); var rt = new RenderTexture(1200, 1600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
                    cam.targetTexture = rt; for (int w = 0; w < 5; w++) cam.Render(); RenderTexture.active = rt; var t = new Texture2D(1200, 1600, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1200, 1600), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(outDir, n + ".png"), t.EncodeToPNG()); cam.targetTexture = null;
                }
                Debug.Log("NIGHT shots portraits"); EditorApplication.Exit(0); return;
            }
            foreach (var (h, d, yaw, side) in new[] { (1.60f, 1.35f, 12f, 0f), (1.60f, 1.35f, -32f, 0f), (1.60f, bi >= 0 ? .6f : 1.35f, bi >= 0 ? 8f : 60f, 0f), (1.02f, 4.6f, 12f, 0f), (1.02f, 4.6f, -35f, 0f), (1.02f, 4.6f, 180f, 0f), (1.28f, 2.3f, 12f, 0f), (1.28f, 2.3f, 200f, 0f), (.95f, 1.5f, 15f, -.33f), (.95f, 1.5f, -15f, .33f) })
            {
                var rot = body.rotation * Quaternion.Euler(0, 180 + yaw, 0); cam.transform.SetPositionAndRotation(body.position + Vector3.up * h + body.right * -side + rot * new Vector3(0, 0, -d), rot);
                var rt = new RenderTexture(620, 760, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; if (k == 0) for (int w = 0; w < 4; w++) cam.Render(); cam.Render(); /* the editor binds stale textures in its first frames */ RenderTexture.active = rt; var t = new Texture2D(620, 760, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 620, 760), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(outDir, $"u{k++}.png"), t.EncodeToPNG()); cam.targetTexture = null;
            }
            Debug.Log("NIGHT shots " + k); EditorApplication.Exit(0);
        }
    }
}

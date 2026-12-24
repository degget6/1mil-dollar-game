using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Night.City
{
    // Pictures from the hero camera and a map with the grid over it, into Logs/city.
    public static class CityShots
    {
        // name, hero x, z, yaw, distance
        static readonly (string, float, float, float, float)[] Spots = CityGenerator.LevelArg() == 8 ? CityGenerator.WinterSpots : CityGenerator.LevelArg() == 7 ? CityGenerator.DepotSpots : CityGenerator.LevelArg() == 6 ? CityGenerator.MallSpots : CityGenerator.LevelArg() == 5 ? CityGenerator.MoonSpots : CityGenerator.LevelArg() == 4 ? CityGenerator.ParkSpots : CityGenerator.LevelArg() == 3 ? CityGenerator.CyberSpots : CityGenerator.LevelArg() == 2 ? CityGenerator.OldSpots : new (string, float, float, float, float)[] {
            ("square_moon", 0, -15, 0, 3), ("square_play", 0, -15, 0, 17), ("square_back", 3, 14, 200, 8), ("moon_avenue", -3, 52, 4, 4), ("tram_avenue", 72, -4.5f, 82, 9), ("station_avenue", -72, 4.5f, 265, 9), ("side_street", 1, -58, 172, 12), ("park", -83, 21, 300, 12), ("market", -47, -64, 215, 14), ("parking", 92, -26, 200, 14), ("map_edge", 90, 112, 95, 9), ("playground", -84, 91, 285, 12), ("building_site", 81, 58, 50, 9), ("cinema", 18, -68, 75, 6), ("diagonal", 58, 57, 225, 9), ("alley", -35, 42, 0, 9), ("old_town", -62, -57, 90, 9), ("behind_tree", -55.9f, 1.9f, 45, 17),
            ("wheel_square", 1, 13, 180, 4), ("wheel_street", 0, -60, 180, 3), ("fair_gate", 0, -112, 180, 2), ("fair", 2, -140, 185, 4), ("fair_carousel", -10, -136, 225, 6), ("fair_tent", 6, -152, 65, 6), ("fair_wheel", 14, -160, 215, -2), ("garden", -79.5f, -122, 180, 6), ("garden_side", -61, -138, 235, 8), ("neon", 79.5f, -126, 180, 6), ("neon_mid", 77, -170, 10, 6), ("stadium", 140, -140, 130, 9), ("canal", 151.5f, 34, 20, 7), ("canal_east", 172, -20, 195, 7), ("canal_bridge", 161, 69.5f, 180, 8), ("stand_back", 175, -112, 200, 4), ("tram_far", 140, -4.5f, 85, 6),
            ("shop0", 114, 13.6f, 90, 5), ("shop0_far", 52, -3, 84, 3), ("shop1", -13.2f, -110, 180, 5), ("shop1_far", -1, -46, 182, 3), ("shop1_side", 50, -112, 268, 3), ("shop2", -88, 0, 270, 5), ("shop2_far", -32, 4.2f, 270, 3), ("wheel_canal", 174, -108, 250, 2), ("wheel_parking", 100, -42, 215, 2), ("door", 204, 0, 90, 2), ("door_far", 120, 0, 90, 3), ("door_open", 204, 0, 90, 2), ("door_open_far", 60, -5, 88, 2), ("door_half", 208, -4, 75, 2) };

        // name, camera, what it looks at
        static readonly (string, Vector3, Vector3)[] Close = CityGenerator.LevelArg() == 8 ? CityGenerator.WinterClose : CityGenerator.LevelArg() == 7 ? CityGenerator.DepotClose : CityGenerator.LevelArg() == 6 ? CityGenerator.MallClose : CityGenerator.LevelArg() == 5 ? CityGenerator.MoonClose : CityGenerator.LevelArg() == 4 ? CityGenerator.ParkClose : CityGenerator.LevelArg() == 3 ? CityGenerator.CyberClose : new (string, Vector3, Vector3)[] {
            ("car_hatch", new(-24.2f, 1.5f, 17.0f), new(-27.2f, 0.7f, 14)), ("car_taxi", new(-24.0f, 1.5f, -8.6f), new(-27.2f, 0.7f, -12)), ("car_sedan", new(16.6f, 1.5f, 28.6f), new(13, 0.7f, 31.6f)), ("car_sedan_back", new(9.6f, 1.6f, 28.8f), new(13, 0.7f, 31.6f)), ("car_van", new(-14.2f, 1.7f, -28.2f), new(-18, 0.9f, -31.6f)), ("car_bus", new(-75.5f, 1.9f, -1.8f), new(-81, 1.2f, -6.0f)), ("car_open", new(86.6f, 1.7f, -48.8f), new(82.9f, 0.7f, -52)), ("car_smashed", new(95.2f, 1.7f, -48.4f), new(91.7f, 0.7f, -52)), ("billboard", new(105, 2.2f, -43.5f), new(114.4f, 4.6f, -40)), ("pond", new(-92, 3.0f, 23.5f), new(-96, 0.5f, 37)), ("parking_gate", new(91, 3.0f, -5.5f), new(95, 1.4f, -20)), ("parking_wide", new(80, 5.5f, -57), new(101, 1.5f, -34)) };

        public static void RenderBatch() { try { Render(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); } }
        public static void Render()
        {
            var args = Environment.GetCommandLineArgs(); int ix = Array.IndexOf(args, "-only"); var only = ix >= 0 ? args[ix + 1].Split(',') : null;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); var city = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CityGenerator.PrefabPath(CityGenerator.LevelArg()))); city.GetComponent<CityLight>().Apply(); if (args.Contains("-bare")) { ShopHouses.Hide(); ShopHouses.Hide(); } foreach (var lg in city.GetComponentsInChildren<LODGroup>()) lg.animateCrossFading = false; /* the camera jumps, a fade would be caught half way */ Directory.CreateDirectory("Logs/city");
            var map = CityMap.Load(File.ReadAllBytes(CityGenerator.MapPath(CityGenerator.LevelArg()))); var spots = Spots.Concat(map.Shops.SelectMany((q, i) => new[] { ("front", 0f, -7f, 0f, 6f), ("wide", -5, -14, 12, 4), ("left", -11, 1, 80, 7), ("right", 11, 1, -80, 7), ("high", 0, -5, 0, 22), ("back", 0, 9, 180, 7), ("far", 0, -40, 0, 3) }.Select(o => { var p = CityGenerator.Off(q.Pos, q.Yaw, o.Item2, o.Item3); return ($"house{i}_{o.Item1}", p.x, p.y, q.Yaw + o.Item4, o.Item5); }))).ToArray(); if (args.Contains("-bare")) map.DropShops(); var rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline; float sd = rp.shadowDistance; int sc = rp.shadowCascadeCount; rp.shadowDistance = 52; rp.shadowCascadeCount = 2;
            var ssao = AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset").OfType<ScriptableRendererFeature>().ToArray(); var was = ssao.Select(f => f.isActive).ToArray(); foreach (var f in ssao) f.SetActive(false);
            var vol = new GameObject("Volume").AddComponent<Volume>(); vol.isGlobal = true; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile = prof; var bloom = prof.Add<Bloom>(true); bloom.threshold.value = 1.05f; bloom.intensity.value = 0.55f; bloom.scatter.value = 0.62f; prof.Add<Tonemapping>(true).mode.value = TonemappingMode.Neutral; var ca = prof.Add<ColorAdjustments>(); ca.saturation.Override(12); ca.contrast.Override(8); ca.postExposure.Override(0.12f); var vg = prof.Add<Vignette>(true); vg.intensity.value = 0.22f;
            var cam = new GameObject("Camera").AddComponent<Camera>(); cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600; cam.allowHDR = true; cam.useOcclusionCulling = false; var ad = cam.GetUniversalAdditionalCameraData(); ad.renderPostProcessing = true; ad.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var hero = GameObject.CreatePrimitive(PrimitiveType.Capsule); hero.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f); var hm = new Material(Shader.Find("Night/CityProp")); var mesh = UnityEngine.Object.Instantiate(hero.GetComponent<MeshFilter>().sharedMesh); mesh.colors = Enumerable.Repeat(new Color(0.94f, 0.69f, 0.12f, 1), mesh.vertexCount).ToArray(); hero.GetComponent<MeshFilter>().sharedMesh = mesh; hero.GetComponent<MeshRenderer>().sharedMaterial = hm;
            try
            {
                var rt = new RenderTexture(1600, 900, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
                foreach (var (name, x, z, yaw, pitch) in spots)
                {
                    if (only != null && !only.Any(o => o.EndsWith("*") ? name.StartsWith(o[..^1]) : o == name)) continue; Vector2 p = new Vector2(x, z), f = new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)); var door = city.GetComponentInChildren<LevelDoor>(); if (door != null) { door.Open = name.StartsWith("door_open") ? 1 : name == "door_half" ? 0.45f : 0; door.Show(); } if ((map.At(x, z) & 1) != 0) Debug.Log("NIGHT shot spot is blocked: " + name);
                    float y = map.Height(x, z) + (name.StartsWith("jump_") ? 6 : 0); hero.transform.position = new Vector3(x, y + 0.85f, z); Shader.SetGlobalVector("_HeroPos", new Vector4(x, y, z, 0)); var rot = Quaternion.Euler(pitch, yaw, 0); Vector3 back = rot * Vector3.back; float fl = new Vector2(back.x, back.z).magnitude, want = 6.6f + pitch * 0.035f; // the game's CameraRig
                    want = Mathf.Min(want, (map.Ray(p, -f, want * fl + 0.6f, CityMap.Tall) - 0.45f) / fl); cam.transform.SetPositionAndRotation(new Vector3(x, y > 1 ? y + 1.75f : 1.75f, z) + back * want + rot * Vector3.right * 0.55f, rot); Save(cam, rt, name);
                }
                hero.transform.position = new Vector3(0, -50, 0); Shader.SetGlobalVector("_HeroPos", new Vector4(0, -500, 0, 0));
                foreach (var (name, at, to) in Close) if (only == null || only.Contains(name)) { cam.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at)); cam.fieldOfView = 60; Save(cam, rt, name); }
                if (only == null || only.Contains("map"))
                {
                    int W = map.W, S = W * 3; float mid = W * CityMap.Cell / 2; foreach (var lg in city.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0); var px = new Color32[W * W]; for (int i = 0; i < px.Length; i++) { byte b = map.Flags[i]; px[i] = (b & 2) != 0 ? new Color32(255, 60, 60, 70) : (b & 1) != 0 ? new Color32(255, 220, 0, 130) : new Color32(0, 0, 0, 0); }
                    var top = new RenderTexture(S, S, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.orthographic = true; cam.orthographicSize = mid; cam.farClipPlane = 300; cam.transform.position = new Vector3(map.Origin.x + mid, 150, map.Origin.y + mid); cam.transform.rotation = Quaternion.Euler(90, 0, 0); hero.transform.position = new Vector3(0, 1, -15); RenderSettings.fog = false; Shader.SetGlobalVector("_HeroPos", new Vector4(0, -500, 0, 0)); Save(cam, top, "map_plain");
                    var plain = new Texture2D(2, 2); plain.LoadImage(File.ReadAllBytes("Logs/city/map_plain.png")); var pp = plain.GetPixels32(); for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { var c = px[y / 3 * W + x / 3]; pp[y * S + x] = Color32.Lerp(pp[y * S + x], new Color32(c.r, c.g, c.b, 255), c.a / 255f); }
                    foreach (var q in map.Places.Append(map.Spawn).Concat(map.Shops.Select(k => k.Pos))) for (int y = -9; y <= 9; y++) for (int x = -9; x <= 9; x++) { int a = (int)((q.x - map.Origin.x) * 6) + x, b = (int)((q.y - map.Origin.y) * 6) + y; if (x * x + y * y < 81 && a >= 0 && b >= 0 && a < S && b < S) pp[b * S + a] = q == map.Spawn ? new Color32(255, 255, 255, 255) : map.Shops.Any(k => k.Pos == q) ? new Color32(255, 60, 255, 255) : new Color32(90, 216, 255, 255); }
                    plain.SetPixels32(pp); File.WriteAllBytes("Logs/city/map_grid.png", plain.EncodeToPNG());
                }
            }
            finally { rp.shadowDistance = sd; rp.shadowCascadeCount = sc; for (int i = 0; i < ssao.Length; i++) ssao[i].SetActive(was[i]); }
        }
        // Triangles in the picture from the same street spots: frustum culling per mesh, and the LOD each group shows at that distance.
        public static void CountBatch() { try { Count(); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); } }
        static void Count()
        {
            var city = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CityGenerator.PrefabPath(CityGenerator.LevelArg()))); var cam = new GameObject("Count").AddComponent<Camera>(); cam.fieldOfView = 60; cam.aspect = 16 / 9f; cam.nearClipPlane = 0.12f; cam.farClipPlane = 700;
            Debug.Log($"NIGHT whole city: {city.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.GetIndexCount(0) / 3)} tris, {city.GetComponentsInChildren<MeshRenderer>().Length} meshes"); var lod = new System.Collections.Generic.Dictionary<Renderer, (LODGroup, int)>(); foreach (var gr in city.GetComponentsInChildren<LODGroup>()) { var ls = gr.GetLODs(); for (int i = 0; i < ls.Length; i++) foreach (var r in ls[i].renderers) lod[r] = (gr, i); }
            foreach (var (name, x, z, yaw, pitch) in Spots)
            {
                var rot = Quaternion.Euler(pitch, yaw, 0); cam.transform.SetPositionAndRotation(new Vector3(x, 1.75f, z) + rot * new Vector3(0.55f, 0, -6.8f), rot); var planes = GeometryUtility.CalculateFrustumPlanes(cam); int sum = 0, calls = 0; var by = new System.Collections.Generic.SortedDictionary<string, int>();
                foreach (var r in city.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue; if (lod.TryGetValue(r, out var q)) { float h = q.Item1.size * QualitySettings.lodBias / (2 * (q.Item1.transform.TransformPoint(q.Item1.localReferencePoint) - cam.transform.position).magnitude * Mathf.Tan(30 * Mathf.Deg2Rad)); var ls = q.Item1.GetLODs(); int on = 0; while (on < ls.Length && h < ls[on].screenRelativeTransitionHeight) on++; if (on != q.Item2) continue; }
                    int t = (int)(r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3); sum += t; calls++; string k = r.name.Split(' ')[0]; by.TryGetValue(k, out int o); by[k] = o + t;
                }
                Debug.Log($"NIGHT visible {name}: {sum} tris, {calls} meshes, {string.Join(" ", by.Select(b => b.Key + " " + b.Value))}");
            }
        }
        static void Save(Camera cam, RenderTexture rt, string name)
        {
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply(); File.WriteAllBytes($"Logs/city/{name}.png", t.EncodeToPNG()); cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(t);
        }
    }
}

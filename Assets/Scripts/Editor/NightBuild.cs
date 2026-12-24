using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Night.EditorTools
{
    // Import rules for our own generated art.
    public class NightImport : AssetPostprocessor
    {
        public override uint GetVersion() => 12;
        static bool Trio(string path, string end) => new[] { "vesper", "volt", "raven" }.Any(x => path.EndsWith("/" + x + end)); // the owner's own three: rich and fine models
        void OnPreprocessModel()
        {
            bool rich = assetPath.StartsWith("Assets/Art/Hero") || assetPath.EndsWith("/hero.fbx") || assetPath.EndsWith("/heroine.fbx") || assetPath.EndsWith("/nichnytsia.fbx") || Trio(assetPath, ".fbx"); if (!rich && !assetPath.StartsWith("Assets/Art/Characters")) return; var m = (ModelImporter)assetImporter; m.animationType = ModelImporterAnimationType.Legacy; m.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations; m.materialImportMode = ModelImporterMaterialImportMode.None; m.isReadable = true; m.importBlendShapes = false; m.importCameras = m.importLights = false; m.animationCompression = ModelImporterAnimationCompression.Off; m.removeConstantScaleCurves = false; /* a blob that stays at zero is still hidden */ m.importNormals = ModelImporterNormals.Import; m.importTangents = rich ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.None; m.optimizeMeshVertices = true; m.generateMeshLods = Trio(assetPath, ".fbx"); m.maximumMeshLod = 1; /* half the triangles for the street, see HeroView.Near */
        }
        void OnPostprocessModel(GameObject g)
        {
            if (!assetPath.StartsWith("Assets/Art/Characters") && !assetPath.StartsWith("Assets/Art/Hero")) return; foreach (var c in AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<AnimationClip>()) c.name = c.name.Split('|').Last();
        }
        void OnPostprocessAnimation(GameObject g, AnimationClip c) { if (assetPath.StartsWith("Assets/Art/Characters") || assetPath.StartsWith("Assets/Art/Hero")) c.name = c.name.Split('|').Last(); }
        void OnPreprocessTexture()
        {
            if (assetPath.StartsWith("Assets/Art/Hero") || assetPath.StartsWith("Assets/Art/Characters"))
            {   // _n = normals, _m = masks (numbers, not colours), hair = streaks and coverage
                var h = (TextureImporter)assetImporter; string f = Path.GetFileNameWithoutExtension(assetPath); bool nrm = f.EndsWith("_n"); h.textureType = nrm ? TextureImporterType.NormalMap : TextureImporterType.Default; h.sRGBTexture = !nrm && !f.EndsWith("_m") && !f.EndsWith("hair"); h.alphaIsTransparency = false; h.mipmapEnabled = true; h.mipMapsPreserveCoverage = f.EndsWith("hair"); h.alphaTestReferenceValue = .4f; h.filterMode = FilterMode.Trilinear; h.anisoLevel = 8; h.maxTextureSize = Trio(assetPath, "_col.png") ? 4096 : 2048; h.textureCompression = TextureImporterCompression.CompressedHQ; h.wrapMode = f.EndsWith("hair") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; return;
            }
            if (!assetPath.StartsWith("Assets/Resources/UI")) return; var t = (TextureImporter)assetImporter; t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.filterMode = FilterMode.Trilinear; t.maxTextureSize = 2048; t.textureCompression = TextureImporterCompression.CompressedHQ;
            string bj = "Assets/Resources/UI/borders.json"; if (!File.Exists(bj)) return; var hit = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(bj), "\"" + Path.GetFileNameWithoutExtension(assetPath) + "\"\\s*:\\s*\\[([^\\]]+)\\]"); if (!hit.Success) return; var v = hit.Groups[1].Value.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); t.spriteBorder = new Vector4(v[0], v[1], v[2], v[3]);
        }
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio")) return; var a = (AudioImporter)assetImporter; string n = Path.GetFileName(assetPath); bool longOne = n.StartsWith("music") || n.StartsWith("ambience"); var s = a.defaultSampleSettings; s.loadType = longOne ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = longOne ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .7f; a.defaultSampleSettings = s;
        }
    }

    public static class NightBuild
    {
        const string Out = "Assets/Art/Baked/"; const string ScenePath = "Assets/Scenes/Main.unity"; const string Live = "Builds/Vesper Last Night.app"; static string App = Live; // the owner plays Live: tests never write there

        [MenuItem("Night/Build everything")] public static void All() { Settings(); Assets(); Scene(); }
        public static void Batch() => Guard(All);
        public static void BatchApp() => Guard(() => { All(); Player(); });
        // For tests: another bundle id, so settings, records and the journal of the owner stay untouched. Never ship this one.
        public static void BatchTest() => Guard(() => { All(); Id("com.degget.nightdelivery.test"); App = "Builds/test/Vesper Last Night.app"; try { Player(); } finally { Id("com.degget.nightdelivery"); } });
        // A playable build for the owner, beside the one he plays now.
        public static void BatchReady() => Guard(() => { All(); App = "Builds/build3_ready/Vesper Last Night.app"; Player(); });
        static void Id(string id) => PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, id);
        static void Guard(Action a) { try { a(); AssetDatabase.SaveAssets(); Debug.Log("NIGHT ok"); EditorApplication.Exit(0); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); } }

        static T Save<T>(T o, string path) where T : UnityEngine.Object
        {   // keep the same asset file so references stay valid
            var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old == null) { AssetDatabase.CreateAsset(o, path); return o; } EditorUtility.CopySerialized(o, old); old.name = Path.GetFileNameWithoutExtension(path); EditorUtility.SetDirty(old); return old;
        }
        static Material Mat(string name, string shader, Action<Material> set = null) { var sh = Shader.Find(shader); if (sh == null) throw new Exception("no shader " + shader); var m = new Material(sh) { enableInstancing = true }; set?.Invoke(m); return Save(m, Out + name + ".mat"); }

        static void Settings()
        {
            PlayerSettings.enableFrameTimingStats = true; PlayerSettings.companyName = "Degget"; PlayerSettings.productName = "Vesper Last Night"; /* the identifier stays: his saves and records lie in the folder of this name */ PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.degget.nightdelivery"); PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = false; PlayerSettings.SplashScreen.backgroundColor = Pal.Night;
            foreach (var path in new[] { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" })
            {
                var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path)); void I(string p, int v) { var x = so.FindProperty(p); if (x != null) x.intValue = v; } void F(string p, float v) { var x = so.FindProperty(p); if (x != null) x.floatValue = v; } void Bo(string p, bool v) { var x = so.FindProperty(p); if (x != null) x.boolValue = v; }
                Bo("m_RequireDepthTexture", false); Bo("m_RequireOpaqueTexture", false); I("m_MSAA", 4); F("m_ShadowDistance", 52); I("m_ShadowCascadeCount", 2); F("m_Cascade2Split", .3f); I("m_MainLightShadowmapResolution", 2048); I("m_AdditionalLightsRenderingMode", 0); Bo("m_AdditionalLightShadowsSupported", false); I("m_SoftShadowQuality", 2); Bo("m_ReflectionProbeBlending", false); Bo("m_ReflectionProbeBoxProjection", false); Bo("m_SupportsLightCookies", false); so.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var path in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
            {
                var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path); foreach (var f in r.rendererFeatures) if (f) f.SetActive(false); r.renderingMode = RenderingMode.Forward; EditorUtility.SetDirty(r);
            }
        }

        static void Assets()
        {
            Directory.CreateDirectory(Out); AssetDatabase.Refresh();
            string gp = "Assets/Resources/GameAssets.asset"; var a = AssetDatabase.LoadAssetAtPath<GameAssets>(gp); if (a == null) { a = ScriptableObject.CreateInstance<GameAssets>(); AssetDatabase.CreateAsset(a, gp); }
            a.toon = Mat("Toon", "Night/Toon", m => m.SetFloat("_OutlineWidth", 1.6f)); a.toonBold = Mat("ToonHero", "Night/Toon", m => { m.SetFloat("_OutlineWidth", 1.9f); m.SetFloat("_Rim", 1.9f); }); a.toonBold.renderQueue = 2450; a.seeThrough = Mat("SeeThrough", "Night/SeeThrough"); a.toonGlow = Mat("ToonGlow", "Night/Toon", m => { m.SetFloat("_OutlineWidth", 0); m.SetFloat("_Glow", 1.15f); m.SetFloat("_Cull", 0); }); a.partAdd = Mat("PartAdd", "Night/Particle", m => m.SetFloat("_Add", 1)); a.partSolid = Mat("PartSolid", "Night/Particle", m => m.SetFloat("_Add", 0));
            a.fx = Enumerable.Range(0, 6).Select(i => Mat("Fx" + i, "Night/Fx", m => { m.SetFloat("_Mode", i); m.SetFloat("_ZT", 4); m.renderQueue = i == 1 || i == 4 ? 3001 : 3005; })).Append(Mat("Ghost", "Night/Ghost")).Append(Mat("Fx7", "Night/Fx", m => { m.SetFloat("_Mode", 7); m.SetFloat("_ZT", 4); m.renderQueue = 3000; })).Append(Mat("Fx8", "Night/Fx", m => { m.SetFloat("_Mode", 8); m.SetFloat("_ZT", 4); m.renderQueue = 3004; })).Append(Mat("Fx9", "Night/Fx", m => { m.SetFloat("_Mode", 9); m.SetFloat("_ZT", 4); m.renderQueue = 3000; })).ToArray();
            a.font = Font(); a.fontPlain = Save(new Material(a.font.material), Out + "NightFontPlain.mat"); a.fontPlain.DisableKeyword("OUTLINE_ON"); a.fontPlain.SetFloat("_OutlineWidth", 0); string[] ids = { "walker", "runner", "brute", "spitter", "boss" }, tint = { "#7fa06a", "#5f8fa0", "#a0654a", "#8f6aa0", "#523a5c" }; float[] scale = { 1, .95f, 1.45f, 1, 2.4f };
            // Five bodies of a city, then its own extras in the order of Lv.extra. A model that is not there yet is played by a body from "from".
            var baked = new Dictionary<string, GameAssets.Crowd>(); bool Has(string id) => File.Exists($"Assets/Art/Characters/{id}.fbx"); GameAssets.Crowd One(string id, int i) { if (!baked.TryGetValue(id, out var c)) baked[id] = c = Bake(id, tint[i], scale[i]); return c; }
            GameAssets.Set People(string pre, string from = "", string more = "") => new GameAssets.Set { kinds = ids.Select((id, i) => One(Has(pre + id) ? pre + id : from + id, i)).Concat(more.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).Select(x => One(Has(pre + x[0]) ? pre + x[0] : from + ids[int.Parse(x[1])], int.Parse(x[1])))).ToArray() };
            a.crowds = new[] { People(""), People("old_"), People("robot_"), People("park_", "", "stilt:0 mime:0 doll:1 balloon:1"), People("moon_", "robot_", "leaper:1"), Borrowed("zombie_office", "zombie_racer", "zombie_butcher", "spitter", "mall_boss"), Borrowed("old_walker", "zombie_racer", "brute", "old_spitter", "depot_boss"), Borrowed("old_walker", "old_runner", "brute", "old_spitter", "winter_boss") };
            // The shopping centre, the tram depot and the winter square borrow their people from the cities until they have their own (then People("mall_"), People("depot_") and People("winter_") do it).
            GameAssets.Set Borrowed(params string[] bodies) => new GameAssets.Set { kinds = bodies.Select((id, i) => One(id, i)).ToArray() };
            // The people of the pack Cast02: half of the crowd wears the second body, the champions and the boss of the park get theirs whole.
            GameAssets.Twin Second(int of, float share, string id, bool champ = false) => new GameAssets.Twin { of = of, share = share, champ = champ, body = One(id, Mathf.Min(of, 4)) }; foreach (var set in a.crowds) set.twins = new GameAssets.Twin[0];
            a.crowds[0].twins = new[] { Second(0, .5f, "zombie_office"), Second(1, .5f, "zombie_racer"), Second(2, .5f, "zombie_butcher") }; a.crowds[3].twins = new[] { Second(1, .5f, "circus_harlequin"), Second(2, 1, "circus_titan", true), Second(2, .5f, "circus_boxer"), Second(6, .5f, "circus_mime"), Second(4, 1, "circus_director") }; a.crowds[5].twins = new[] { Second(0, .5f, "walker") }; a.crowds[6].twins = new[] { Second(0, .5f, "zombie_office"), Second(1, .4f, "old_runner"), Second(2, .5f, "zombie_butcher") }; a.crowds[7].twins = new[] { Second(0, .5f, "walker"), Second(1, .5f, "zombie_racer"), Second(2, .5f, "zombie_butcher") };
            a.hurled = new[] { "night", "old", "cyber", "park", "moon", "mall", "depot", "winter" }.Select(x => Thing("throw_" + x)).ToArray();
            a.keepers = new[] { "shop_grim", "shop_zhar", "shop_misyats" }.Select(x => Person(x, a.toonBold)).ToArray();
            Material Ink(string n, string tex, bool relief) => Mat(n, "Night/HeroToon", m => { m.enableInstancing = false; m.renderQueue = 2450; m.SetFloat("_Matte", tex.StartsWith("vesper") || tex.StartsWith("volt") || tex.StartsWith("raven") ? 1 : 0); /* cotton and skin, only what is glossy shines */ m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Characters/{tex}.png")); if (relief) { m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Characters/{tex}_n.png")); var lit = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Characters/{tex.Replace("_col", "_glow")}.png"); if (lit) m.SetTexture("_GlowMap", lit); } });
            a.heroes = Balance.Parse(File.ReadAllText("Assets/Resources/balance.json")).heroes.Select(h => Person(h.model, Ink(h.model == "hero" ? "HeroBody" : h.model + "Body", h.model + "_col", true), Ink(h.model == "hero" ? "HeroHair" : h.model + "Hair", h.model + "_locks", false))).ToArray(); a.menuHero = MenuHero();
            EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
        }
        // Someone who moves by bones: the heroine and the shopkeepers.
        static GameObject Person(string id, Material mat, Material hair = null)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Characters/{id}.fbx"); if (!fbx) return null;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); foreach (var r in g.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = Enumerable.Repeat(hair && r.name == "Hair" ? hair : mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray(); r.shadowCastingMode = ShadowCastingMode.On; }
            var an = g.GetComponentInChildren<Animation>(); if (!an) an = g.AddComponent<Animation>(); foreach (var c in Clips(id)) an.AddClip(c, c.name); Debug.Log("NIGHT " + id + " clips: " + string.Join(", ", Clips(id).Select(c => c.name + " " + c.length.ToString("0.00"))) + " tris " + g.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(r => r.sharedMesh.triangles.Length / 3));
            var p = PrefabUtility.SaveAsPrefabAsset(g, Out + (id == "hero" ? "Hero" : id) + ".prefab"); UnityEngine.Object.DestroyImmediate(g); return p;
        }
        // The rich one for the title screen: six meshes, one shader in six modes.
        static GameObject MenuHero()
        {
            const string dir = "Assets/Art/Hero/"; var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "hero_menu.fbx"); if (!fbx) return null; Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(dir + n + ".png");
            Material M(string n, float mode, string tex, bool maps = false, Action<Material> more = null) => Mat("Menu" + n, "Night/HeroMenu", m => { m.enableInstancing = false; m.SetFloat("_Mode", mode); if (tex != null) m.SetTexture("_BaseMap", T(tex)); if (maps) { m.SetTexture("_NormalMap", T(tex + "_n")); m.SetTexture("_MaskMap", T(tex + "_m")); } more?.Invoke(m); });
            var mats = new Dictionary<string, Material> { ["Cloth"] = M("Cloth", 0, "hero_cloth", true), ["Skin"] = M("Skin", 1, "hero_skin", true), ["Hair"] = M("Hair", 2, "hero_hair", false, m => { m.SetFloat("_Cull", 0); m.SetFloat("_A2C", 1); m.renderQueue = 2450; }), ["Eyes"] = M("Eyes", 3, "hero_eye"), ["Ink"] = M("Ink", 4, null, false, m => { m.SetFloat("_Cull", 0); m.SetColor("_Tint", Pal.Hex("#110d12")); }), ["Lens"] = M("Lens", 5, null, false, m => { m.SetFloat("_ZW", 0); m.SetFloat("_Src", 1); m.SetFloat("_Dst", 10); m.renderQueue = 3000; }) };
            var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx); PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); int tris = 0; foreach (var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) { r.sharedMaterial = mats[r.name]; r.shadowCastingMode = r.name == "Lens" || r.name == "Ink" ? ShadowCastingMode.Off : ShadowCastingMode.On; r.receiveShadows = false; tris += r.sharedMesh.triangles.Length / 3; }
            var an = g.GetComponentInChildren<Animation>(); if (!an) an = g.AddComponent<Animation>(); foreach (var c in AssetDatabase.LoadAllAssetsAtPath(dir + "hero_menu.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__"))) an.AddClip(c, c.name); Debug.Log("NIGHT menu heroine tris " + tris); var p = PrefabUtility.SaveAsPrefabAsset(g, Out + "MenuHero.prefab"); UnityEngine.Object.DestroyImmediate(g); return p;
        }
        // Unity gives the clips of a file in another order after every import. Fixed order: the resting pose first (the crowd has no Idle, it stands in the first frame of Move), then by name. Row 0 of a bake gives the height, the hats and the simpler bodies.
        // The moves of the pack Cast02 lie in Moves/<id>.fbx, on the same bones (Tools/blender/cast02); whoever has none keeps those of his model.
        static List<AnimationClip> Clips(string id) => AssetDatabase.LoadAllAssetsAtPath(File.Exists($"Assets/Art/Characters/Moves/{id}.fbx") ? $"Assets/Art/Characters/Moves/{id}.fbx" : $"Assets/Art/Characters/{id}.fbx").OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).OrderBy(c => c.name == "Idle" ? 0 : c.name == "Move" ? 1 : 2).ThenBy(c => c.name, StringComparer.Ordinal).ToList();

        // Something to throw: one mesh, 1 m across, painted by the colours of its vertices.
        static Mesh Thing(string id)
        {
            var g = (GameObject)UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Characters/{id}.fbx")); var f = g.GetComponentInChildren<MeshFilter>(); var m = UnityEngine.Object.Instantiate(f.sharedMesh); var t = f.transform.localToWorldMatrix; m.vertices = m.vertices.Select(t.MultiplyPoint3x4).ToArray(); m.normals = m.normals.Select(n => t.MultiplyVector(n).normalized).ToArray(); m.RecalculateBounds(); m.name = id; UnityEngine.Object.DestroyImmediate(g); return Save(m, Out + id + ".asset");
        }

        // How fast the feet that stand on the street go back under him: at this speed a clip does not slide.
        static float Pace(List<Vector3[]> feet, float step)
        {
            var v = new List<float>(); for (int k = 0; k < 2; k++) { float lo = feet.Min(f => f[k].y), hi = feet.Max(f => f[k].y); for (int i = 1; i < feet.Count; i++) if (Mathf.Max(feet[i][k].y, feet[i - 1][k].y) < lo + .3f * (hi - lo) + .004f && feet[i][k].z < feet[i - 1][k].z) v.Add((feet[i - 1][k].z - feet[i][k].z) / step); }
            v.Sort(); return v.Count > 0 ? v[v.Count / 2] : 0;
        }

        static GameAssets.Crowd Bake(string id, string tint, float scale)
        {
            var c = new GameAssets.Crowd { id = id }; string fbx = $"Assets/Art/Characters/{id}.fbx"; var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var pos = new List<Vector3[]>(); var nrm = new List<Vector3[]>(); var clips = new List<CrowdClip>(); Mesh mesh;
            if (src == null)
            {
                mesh = Shapes.Capsule(tint, "#c6ff5a"); var v = mesh.vertices; for (int i = 0; i < v.Length; i++) v[i] *= scale; mesh.vertices = v; pos.Add(v); nrm.Add(mesh.normals); clips.Add(new CrowdClip { name = "Move", start = 0, frames = 1, length = 1, loop = true });
            }
            else
            {
                var g = UnityEngine.Object.Instantiate(src); g.transform.position = Vector3.zero; g.transform.rotation = src.transform.rotation; var r = g.GetComponentInChildren<SkinnedMeshRenderer>(); var t = new Mesh(); var sm = r.sharedMesh; mesh = new Mesh { indexFormat = sm.vertexCount > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                var bone = g.GetComponentsInChildren<Transform>().GroupBy(x => x.name).ToDictionary(x => x.Key, x => x.First()); bool right = id == "circus_director"; float big = 0;
                foreach (var clip in Clips(id).Where(x => x.name is not ("Dash" or "Jump"))) // nobody in the crowd jumps or dashes
                {
                    bool loop = clip.name is "Move" or "Run" or "Charge" or "Hold" or "Freeze"; int n = Mathf.Max(2, Mathf.CeilToInt(clip.length * 18) + 1); var said = new CrowdClip { name = clip.name, start = pos.Count, frames = n, length = clip.length, loop = loop }; clips.Add(said);
                    if (clip.name is "Move" or "Run") { var feet = new List<Vector3[]>(); int many = Mathf.RoundToInt(clip.length * 30); for (int f = 0; f <= many; f++) { clip.SampleAnimation(g, clip.length * f / many); feet.Add(new[] { bone["Foot_L"].position, bone["Foot_R"].position }); } said.pace = Pace(feet, clip.length / many); }
                    if (clip.name == "Throw") { said.hand = new Vector3[n]; big = pos[0].Max(v => v.y); } // where the pack holds the thing: a little beside the left hand, the Director's over his right one
                    for (int f = 0; f < n; f++) { clip.SampleAnimation(g, Mathf.Min(clip.length, clip.length * f / (n - 1f))); if (said.hand != null) said.hand[f] = bone[right ? "Hand_R" : "Hand_L"].position + (right ? new Vector3(0, .25f, .15f) : new Vector3(-.079f, .043f, .044f) * big); r.BakeMesh(t, true); var m = r.transform.localToWorldMatrix; pos.Add(t.vertices.Select(m.MultiplyPoint3x4).ToArray()); nrm.Add(t.normals.Select(q => m.MultiplyVector(q).normalized).ToArray()); }
                }
                mesh.vertices = pos[0]; mesh.normals = nrm[0]; mesh.colors32 = sm.colors32; if (sm.colors32.Length == 0) throw new Exception(id + " has no vertex colours"); if (Sheet(id) != null) mesh.uv = sm.uv; mesh.triangles = sm.triangles; UnityEngine.Object.DestroyImmediate(g);
            }
            int w = pos[0].Length, h = pos.Count; Texture2D Tex(List<Vector3[]> d, string n)
            {
                var x = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var px = new Color[w * h]; for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { var v = d[j][i]; px[j * w + i] = new Color(v.x, v.y, v.z, 1); } x.SetPixels(px); x.Apply(false, true); AssetDatabase.DeleteAsset(Out + n + ".asset"); AssetDatabase.CreateAsset(x, Out + n + ".asset"); return x;
            }
            var pt = Tex(pos, id + "_pos"); var nt = Tex(nrm, id + "_nrm"); c.height = pos[0].Max(v => v.y); mesh.bounds = new Bounds(Vector3.up * c.height / 2, Vector3.one * c.height * 3); mesh.name = id; int full = mesh.triangles.Length / 3; Simplify(mesh); c.mesh = Save(mesh, Out + id + ".asset"); c.clips = clips.ToArray();
            c.mat = Mat(id, "Night/Crowd", m => { m.SetTexture("_PosTex", pt); m.SetTexture("_NrmTex", nt); m.SetFloat("_OutlineWidth", 1.7f); m.SetFloat("_Rim", .8f); m.SetColor("_FlashColor", new Color(1, .95f, .8f)); if (Sheet(id) != null) { m.EnableKeyword("_SKIN"); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet(id))); } }); Debug.Log($"NIGHT crowd {id}: verts {w} tris {full} / {mesh.GetIndexCount(1) / 3} / {mesh.GetIndexCount(2) / 3} rows {h} height {c.height:0.00} clips " + string.Join(", ", clips.Select(x => x.name + " " + x.length.ToString("0.00") + (x.pace > 0 ? $" at {x.pace:0.0} m/s" : "")))); return c;
        }
        // Four of the pack share one picture. The others are painted by the colours of their vertices.
        static string Sheet(string id) => id == "winter_boss" ? "Assets/Art/Characters/cast_winter_col.png" : id.StartsWith("zombie_") || id is "circus_titan" or "mall_boss" or "depot_boss" ? "Assets/Art/Characters/cast_city_col.png" : id.StartsWith("circus_") ? "Assets/Art/Characters/cast_circus_col.png" : null;

        // Parts 1 and 2 of the mesh: the same body with about a half and a quarter (when it still looks whole) of the triangles. They use the same vertices, so the baked poses fit them too.
        static void Simplify(Mesh mesh)
        {
            var m = UnityEngine.Object.Instantiate(mesh); MeshLodUtility.GenerateMeshLods(m, -1); var lods = m.GetLods(0); var full = mesh.triangles; int[] half = full, few = full;
            using (var d = Mesh.AcquireReadOnlyMeshData(m))
            {
                int[] all = m.indexFormat == IndexFormat.UInt16 ? d[0].GetIndexData<ushort>().ToArray().Select(x => (int)x).ToArray() : d[0].GetIndexData<int>().ToArray();
                foreach (var l in lods) { int n = (int)l.indexCount; var t = all.Skip((int)l.indexStart).Take(n).ToArray(); if (n >= full.Length * .4f) half = t; if (n >= full.Length * .24f) few = t; }
            }
            UnityEngine.Object.DestroyImmediate(m); var b = mesh.bounds; mesh.subMeshCount = 3; mesh.SetTriangles(half, 1, false); mesh.SetTriangles(few, 2, false); mesh.bounds = b;
        }

        static TMP_FontAsset Font()
        {
            string p = Out + "NightFont.asset"; var f = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p); if (f != null) { Outline(f.material); return f; } var src = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>("Assets/Fonts/Inter-SemiBold.ttf");
            f = TMP_FontAsset.CreateFontAsset(src, 72, 10, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true); string all = ""; for (char c = ' '; c < 127; c++) all += c; for (char c = 'Ѐ'; c < 'ѐ' + 16; c++) all += c; all += "ҐґІіЇїЄє°«»—–’…•×"; f.TryAddCharacters(all, out string miss); Debug.Log("NIGHT font missing: '" + miss + "'");
            AssetDatabase.CreateAsset(f, p); f.material.name = "NightFont Material"; AssetDatabase.AddObjectToAsset(f.material, f); foreach (var t in f.atlasTextures) { t.name = "NightFont Atlas"; AssetDatabase.AddObjectToAsset(t, f); } Outline(f.material); EditorUtility.SetDirty(f); AssetDatabase.SaveAssets(); return f;
        }
        static void Outline(Material m) { m.EnableKeyword("OUTLINE_ON"); m.SetFloat("_OutlineWidth", .2f); m.SetFloat("_FaceDilate", .12f); m.SetColor("_OutlineColor", Pal.Ink); EditorUtility.SetDirty(m); }

        static void Scene()
        {
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) }; // every city is a scene of its own, the game lays one over the main scene
            for (int i = 0; i < 8; i++) { var pre = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/City/Generated/City{(i == 0 ? "" : (i + 1).ToString())}.prefab"); if (!pre && i > 0) continue; var cs = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); if (pre) PrefabUtility.InstantiatePrefab(pre); else StandIn(); string cp = $"Assets/Scenes/City{i}.unity"; EditorSceneManager.SaveScene(cs, cp); list.Add(new EditorBuildSettingsScene(cp, true)); }
            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>(); cam.nearClipPlane = .12f; cam.farClipPlane = 700; cam.fieldOfView = 60; cam.allowHDR = true; cam.allowMSAA = true; cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = Pal.Violet; var ud = cam.GetUniversalAdditionalCameraData(); ud.renderPostProcessing = true; ud.renderShadows = true;
            string vp = Out + "Look.asset"; AssetDatabase.DeleteAsset(vp); var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp); T V<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
            var bl = V<Bloom>(); bl.intensity.Override(.55f); bl.threshold.Override(1.05f); bl.scatter.Override(.62f); bl.highQualityFiltering.Override(false); V<Tonemapping>().mode.Override(TonemappingMode.Neutral); var vg = V<Vignette>(); vg.intensity.Override(.24f); vg.smoothness.Override(.5f); vg.color.Override(Pal.Ink); var ca = V<ColorAdjustments>(); ca.saturation.Override(12); ca.contrast.Override(8); ca.postExposure.Override(.12f); EditorUtility.SetDirty(prof);
            var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof; new GameObject("Game").AddComponent<Game>().Cam = cam; EditorSceneManager.SaveScene(sc, ScenePath); EditorBuildSettings.scenes = list.ToArray();
        }
        static void StandIn()
        {   // plain blocks until the generated city is there
            var l = new GameObject("Moon light").AddComponent<Light>(); l.type = LightType.Directional; l.color = Pal.Blue; l.intensity = 1.2f; l.shadows = LightShadows.Soft; l.transform.rotation = Quaternion.Euler(40, -35, 0); RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Pal.Hex("#4a4a8a"); RenderSettings.ambientEquatorColor = Pal.Hex("#4a3a6a"); RenderSettings.ambientGroundColor = Pal.Hex("#2a2038");
        }

        static void Player()
        {
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Select(x => x.path).ToArray(), target = BuildTarget.StandaloneOSX, locationPathName = App, options = BuildOptions.None }); Debug.Log($"NIGHT build {r.summary.result} errors {r.summary.totalErrors} size {r.summary.totalSize / 1048576} MB time {r.summary.totalTime.TotalSeconds:0} s"); if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("build failed");
        }
    }
}

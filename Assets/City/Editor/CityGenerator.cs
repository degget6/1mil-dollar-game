using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Night.City
{
    // Builds the prefab, meshes and grid of one level. Same seed, same city. Level 1 keeps the plain names City.prefab, CityData*.asset, citymap.bytes; level 2 gets City2.prefab, CityData2*.asset, citymap2.bytes.
    public static partial class CityGenerator
    {
        const string Dir_ = "Assets/City/Generated", FontPath = Dir_ + "/Inter-SemiBold.ttf";
        // One playable city: a square of the world and the functions that fill it. A new city = a new entry here and its own layout file; the houses, props, streets and shops are shared.
        class Level
        {
            public Vector2 min, spawn; public float size; public int minPlaces; public Vector2[] places; // places: wishes for delivery spots
            public Action build; public Func<Vector2, Zone> zone; public Func<Vector2, (string[] walls, int min, int max, float residential)> district;
            public Action doorFrame; public Action<int> doorLeaf; public string doorLight, doorLight2; // the door to the next level, see Door()
            public Action<Dictionary<Mat, Material>> materials; public Action<CityLight> mood; // optional: own shaders, own sky, fog and light
            public Color ground = Asphalt; public float groundType; // street surface
            public Vector2 sun = new(38, 180 + 28); public float outside = 18, arena; // way of the big light (pitch, yaw), height of what stands outside the grid for its shadow, free space round the place farthest from the spawn (the last boss): it has to be places[0]
        }
        static Level[] Levels => new[] { NightLevel, OldLevel, CyberLevel, ParkLevel, MoonLevel, MallLevel, DepotLevel, WinterLevel };
        static Level level; static int levelId;
        public static string Suffix(int id) => id == 1 ? "" : id.ToString();
        public static string PrefabPath(int id) => $"{Dir_}/City{Suffix(id)}.prefab";
        public static string MapPath(int id) => $"Assets/Resources/citymap{Suffix(id)}.bytes";
        public static int LevelArg() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-level"); return i < 0 ? 1 : int.Parse(a[i + 1]); }
        public const float MoonElevation = 16;
        static Geo g; static CityMap map; static bool[] keep; static HeightMap heights;

        // Building heights on the grid, for the baked moon shadow.
        class HeightMap
        {
            public float[] h; public void Stamp(Vector2[] p, float y)
            {
                Vector2 lo = p[0], hi = p[0]; foreach (var q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                for (int j = 0; j < map.H; j++) for (int i = 0; i < map.W; i++) { var c = map.Origin + new Vector2(i + 0.5f, j + 0.5f) * CityMap.Cell; if (c.x > lo.x && c.x < hi.x && c.y > lo.y && c.y < hi.y && Inside(p, c)) h[j * map.W + i] = Mathf.Max(h[j * map.W + i], y); }
            }
            public float At(Vector2 p) { int i = Mathf.FloorToInt((p.x - map.Origin.x) / CityMap.Cell), j = Mathf.FloorToInt((p.y - map.Origin.y) / CityMap.Cell); return i < 0 || j < 0 || i >= map.W || j >= map.H ? level.outside : h[j * map.W + i]; }
        }

        public static void GenerateBatch()
        {
            try { Generate(LevelArg()); if (Environment.GetCommandLineArgs().Contains("-shots")) CityShots.Render(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [MenuItem("Night/Generate city")]
        public static void Generate() => Generate(1);
        public static void Generate(int id)
        {
            level = Levels[id - 1]; levelId = id; string data = $"{Dir_}/CityData{Suffix(id)}"; int cells = Mathf.RoundToInt(level.size / CityMap.Cell); Geo.Corner = level.min - Vector2.one * 15; Geo.Count = Mathf.CeilToInt((level.size + 30) / Geo.Chunk);
            Directory.CreateDirectory(Dir_); Directory.CreateDirectory("Assets/Resources");
            void Fresh(bool without) { shopless = without; houses = new List<Geo>(); if (without) instead = new List<Geo>(); g = new Geo(); map = new CityMap(cells, cells, level.min) { Spawn = level.spawn }; keep = new bool[cells * cells]; heights = new HeightMap { h = new float[cells * cells] }; movers = new List<Mover>(); gate = null; lights = new List<Lamp>(); shopNext = roofSign = carMax = carCount = cyAd = 0; }
            var files = new Dictionary<string, (CityMeshes holder, Dictionary<string, UnityEngine.Object> pool)>();
            (CityMeshes holder, Dictionary<string, UnityEngine.Object> pool) File_(string path)
            {
                if (files.TryGetValue(path, out var f)) return f; var h = AssetDatabase.LoadAssetAtPath<CityMeshes>(path); if (h == null) { h = ScriptableObject.CreateInstance<CityMeshes>(); AssetDatabase.CreateAsset(h, path); }
                return files[path] = (h, AssetDatabase.LoadAllAssetsAtPath(path).Where(o => o != h).ToDictionary(o => o.name)); // reuse sub-assets so that references stay valid
            }
            T Keep_<T>(T fresh, string name, string path) where T : UnityEngine.Object
            {
                var (h, pool) = File_(path); fresh.name = name; if (pool.Remove(name, out var o) && o is T t) { EditorUtility.CopySerialized(fresh, t); UnityEngine.Object.DestroyImmediate(fresh); return t; }
                AssetDatabase.AddObjectToAsset(fresh, h); return fresh;
            }
            var atlas = Keep_(BakeGlyphs(), "Letters", Dir_ + "/CityLetters.asset");

            // twice: first without the shops, to know the ground, the light and the way through where they stand
            var moonLight = Quaternion.Euler(level.sun.x, level.sun.y, 0) * Vector3.forward; // by default light comes from the moon side, a little from the east
            Fresh(true); level.build(); CloseGaps(); var (bare, bareGeo, (bareLamp, bareShade)) = (map.Flags, g, Bake(-moonLight));
            Fresh(false); level.build(); foreach (var k in g.Bufs.Keys.Union(bareGeo.Bufs.Keys)) if (!g.Bufs.TryGetValue(k, out var x) || !bareGeo.Bufs.TryGetValue(k, out var y) || !x.v.SequenceEqual(y.v) || !x.c.SequenceEqual(y.c)) throw new Exception("something outside the shops hangs on them: " + k);
            int filled = CloseGaps(); PickPlaces(); for (int k = 0; k < bare.Length; k++) if (bare[k] != map.Flags[k]) map.Bare.Add((k, bare[k])); SelfCheck();
            {   // the same rules without the shops
                var with = map; map = CityMap.Load(with.Save()); map.DropShops(); if (!map.Flags.SequenceEqual(bare)) throw new Exception("the shops leave something on the grid"); SelfCheck(); map = with;
            }

            var (lamp, shade) = Bake(-moonLight); var patches = Patches(lamp, shade, bareLamp, bareShade); lamp = Keep_(lamp, "Lamp map", data + ".asset"); shade = Keep_(shade, "Shade map", data + ".asset");

            var mats = new Dictionary<Mat, Material>();
            foreach (var (m, sh) in new[] { (Mat.Prop, "Night/CityProp"), (Mat.Facade, "Night/Facade"), (Mat.Ground, "Night/CityGround"), (Mat.Glow, "Night/CityGlow"), (Mat.Skyline, "Night/Skyline") }) mats[m] = Material_("City " + m, sh);
            mats[Mat.Prop].SetFloat("_Glow", 1.35f); mats[Mat.Small] = mats[Mat.Solid] = mats[Mat.Far] = mats[Mat.Prop]; mats[Mat.Glow].SetTexture("_Glyphs", atlas); var sky = Material_("City Sky", "Night/Sky"); level.materials?.Invoke(mats);

            var root = new GameObject("City"); int tris = 0, verts = 0; var parts = new Dictionary<(Mat, int, int), GameObject>();
            GameObject Part(string name, Mat m, Buf buf, int cx, int cz, Transform parent)
            {
                var mesh = Keep_(ToMesh(buf, m), name, $"{data} {cx / 4}{cz / 4}.asset"); tris += buf.t.Count / 3; verts += buf.v.Count; // one file per 160 m square, GitHub refuses big ones
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[m];
                mr.shadowCastingMode = m == Mat.Prop || m == Mat.Solid || m == Mat.Facade ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; return go;
            }
            foreach (var kv in g.Bufs.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2).ThenBy(k => k.Key.Item3))
            {
                if (kv.Value.t.Count == 0) continue; var (m, cx, cz) = kv.Key; var go = Part(m == Mat.Skyline ? "Skyline" : $"{m} {cx}{cz}", m, kv.Value, cx, cz, root.transform); parts[kv.Key] = go;
                // no BatchingStatic: the chunks are already merged and Unity would store every mesh twice
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            }
            void Details(Dictionary<(Mat, int, int), GameObject> parts, bool alone = false) { foreach (var kv in parts) if (kv.Key.Item1 == Mat.Prop || kv.Key.Item1 == Mat.Small)
            {   // details of a chunk disappear with distance, trees and cars keep a cheap outline
                var (m, cx, cz) = kv.Key; var l_ = kv.Value.AddComponent<LODGroup>(); l_.localReferencePoint = V3(Geo.Corner.x + (cx + 0.5f) * Geo.Chunk, 2, Geo.Corner.y + (cz + 0.5f) * Geo.Chunk); l_.size = 20; l_.fadeMode = LODFadeMode.CrossFade; l_.animateCrossFading = true;
                float At_(float metres) => 20 * 2 / (2 * metres * Mathf.Tan(30 * Mathf.Deg2Rad)); // at the 60 degree game camera and lod bias 2 of the PC quality level
                var lods = new List<LOD> { new LOD(At_(m == Mat.Prop ? 85 : 58), new Renderer[] { kv.Value.GetComponent<MeshRenderer>() }) }; if (m == Mat.Prop && parts.TryGetValue((Mat.Far, cx, cz), out var far)) lods.Add(new LOD(0.0001f, new Renderer[] { far.GetComponent<MeshRenderer>() })); l_.SetLODs(lods.ToArray());
                if (alone) { l_.localReferencePoint = V3(Geo.Corner.x + (cx + 0.5f) * Geo.Chunk, 2, Geo.Corner.y + (cz + 0.5f) * Geo.Chunk); l_.size = Geo.Chunk; } // SetLODs measures the mesh itself: a small one would be gone much sooner than the full chunks round it
            } }
            Details(parts);
            Transform Apart(string name, Geo b, bool on)
            {   // not in the merged meshes and no occluder: ShopHouses.Hide switches it
                var top = new GameObject(name).transform; top.SetParent(root.transform, false); var own = new Dictionary<(Mat, int, int), GameObject>(); foreach (var kv in b.Bufs) if (kv.Value.t.Count > 0) { var (m, cx, cz) = kv.Key; own[kv.Key] = Part($"{name} {m} {cx}{cz}", m, kv.Value, cx, cz, top); }
                Details(own, true); top.gameObject.SetActive(on); return top;
            }
            var shops = houses.Select((b, i) => Apart(ShopHouses.House + i, b, true)).ToArray(); for (int i = 0; i < instead.Count; i++) Apart(ShopHouses.Instead + i, instead[i], false);
            if (gate != null)
            {
                int cx = Mathf.FloorToInt((gate.p.x - Geo.Corner.x) / Geo.Chunk), cz = Mathf.FloorToInt((gate.p.y - Geo.Corner.y) / Geo.Chunk); var top = new GameObject("Level door"); top.transform.SetParent(root.transform, false); top.transform.SetPositionAndRotation(V3(gate.p.x, 0, gate.p.y), Quaternion.Euler(0, gate.yaw, 0));
                Transform Body(Geo b, string n, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(top.transform, false); t.localPosition = at; foreach (var kv in b.Bufs) if (kv.Value.t.Count > 0) Part($"Door {n} {kv.Key.Item1}", kv.Key.Item1, kv.Value, cx, cz, t); return t; }
                var d = top.AddComponent<LevelDoor>(); Body(gate.frame, "frame", Vector3.zero); d.left = Body(gate.left, "left", V3(-3, 0, 0.2f)); d.right = Body(gate.right, "right", V3(3, 0, 0.2f)); d.glow = Body(gate.glow, "glow", Vector3.zero); d.beam = Body(gate.beam, "beam", V3(0, 10.6f, -4));
                d.lamp = new GameObject("lamp").AddComponent<Light>(); d.lamp.transform.SetParent(top.transform, false); d.lamp.transform.localPosition = V3(0, 4, 2.5f); d.lamp.type = LightType.Point; d.lamp.range = 16; d.lamp.color = gate.lamp; d.lamp.shadows = LightShadows.None; d.Show();
            }
            foreach (var mv in movers)
            {
                int cx = Mathf.FloorToInt((mv.at.x - Geo.Corner.x) / Geo.Chunk), cz = Mathf.FloorToInt((mv.at.z - Geo.Corner.y) / Geo.Chunk); var top = new GameObject(mv.name); top.transform.SetParent(mv.shop < 0 ? root.transform : shops[mv.shop], false); top.transform.SetPositionAndRotation(mv.at, Quaternion.Euler(0, mv.yaw, 0));
                Transform Body(Geo b, string n) { var t = new GameObject(n).transform; t.SetParent(top.transform, false); foreach (var kv in b.Bufs) if (kv.Value.t.Count > 0) Part($"{n} {kv.Key.Item1}", kv.Key.Item1, kv.Value, cx, cz, t); return t; }
                var w = top.AddComponent<FerrisWheel>(); w.wheel = Body(mv.turn, mv.name + " turn"); w.axis = mv.axis; w.speed = mv.speed; var kinds = mv.cabins?.Select((c, i) => Body(c, $"{mv.name} cabin {i}")).ToArray();
                w.cabins = (mv.hang ?? new Vector3[0]).Select((h, i) => { var k = kinds[i % kinds.Length]; var t = i < kinds.Length ? k : UnityEngine.Object.Instantiate(k, w.wheel); t.name = "Cabin " + i; t.SetParent(w.wheel, false); t.localPosition = h; return t; }).ToArray();
            }
            foreach (var f in files.Values) foreach (var o in f.pool.Values) UnityEngine.Object.DestroyImmediate(o, true);

            var moon = new GameObject("Moon light"); moon.transform.SetParent(root.transform, false); moon.transform.rotation = Quaternion.LookRotation(moonLight); var l = moon.AddComponent<Light>(); l.type = LightType.Directional; l.color = C("#9db4ff"); l.intensity = 1.15f; l.shadows = LightShadows.Soft; l.shadowStrength = 1; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
            var cl = root.AddComponent<CityLight>(); cl.lampMap = lamp; cl.shadeMap = shade; cl.bare = patches.Select((q, i) => new CityLight.Patch { x = q.x, y = q.y, lamp = Keep_(q.lamp, "Lamp patch " + i, data + " Bare.asset"), shade = Keep_(q.shade, "Shade patch " + i, data + " Bare.asset") }).ToArray(); cl.mapST = new Vector4(level.min.x, level.min.y, 1 / level.size, 1 / level.size); cl.sky = sky; cl.moon = l; cl.moonDir = Quaternion.Euler(-MoonElevation, 0, 0) * Vector3.forward;
            cl.ambientSky = C("#7486bc") * 1.0f; cl.ambientSide = C("#667090") * 1.0f; cl.ambientGround = C("#4a4a56") * 1.0f; cl.fog = C("#3d3b60"); cl.fogStart = 60; cl.fogEnd = 340;
            level.mood?.Invoke(cl);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(id)); UnityEngine.Object.DestroyImmediate(root);
            File.WriteAllBytes(MapPath(id), map.Save()); foreach (var f in files.Values) EditorUtility.SetDirty(f.holder); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            long size = new DirectoryInfo("Assets/City").GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
            Debug.Log($"NIGHT city: {tris} tris, {verts} verts, {g.Bufs.Count(b => b.Value.t.Count > 0)} meshes, {lights.Count} baked lights, {size / 1048576f:0.0} MB, {filled} cells closed, {map.Places.Count} places, walkable {map.Flags.Count(f => (f & 1) == 0)}");
            foreach (var f in new DirectoryInfo(Dir_).GetFiles()) if (f.Length > 45 << 20) throw new Exception($"{f.Name} is too big for GitHub: {f.Length >> 20} MB");
            Debug.Log($"NIGHT door {map.Door.Pos} yaw {map.Door.Yaw}, biggest file {new DirectoryInfo(Dir_).GetFiles().Max(f => f.Length) / 1048576f:0.0} MB; shops {string.Join(" ", map.Shops.Select(q => q.Pos + " yaw " + q.Yaw + " keeper " + q.Keeper))}");
            Debug.Log($"NIGHT cars: {carCount}, at most {carMax} tris each");
            foreach (Mat m in Enum.GetValues(typeof(Mat))) Debug.Log($"NIGHT   {m}: {g.Bufs.Where(b => b.Key.Item1 == m).Sum(b => b.Value.t.Count / 3)} tris");
        }

        static Material Material_(string name, string shader)
        {
            string p = $"{Dir_}/{name}.mat"; var s = Shader.Find(shader); if (s == null) throw new Exception("no shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) m.shader = s;
            EditorUtility.SetDirty(m); return m;
        }

        static Mesh ToMesh(Buf b, Mat m)
        {   // compact vertices: 20 bytes plus the uvs a material really reads
            bool fac = m == Mat.Facade, uv = m > Mat.Far, uv1 = fac || m == Mat.Glow, big = fac || m == Mat.Skyline; int n = b.v.Count;
            var d = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
            if (uv) d.Add(new(VertexAttribute.TexCoord0, big ? VertexAttributeFormat.Float32 : VertexAttributeFormat.Float16, 4)); if (uv1) d.Add(new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4));
            int st = 20 + (uv ? big ? 16 : 8 : 0) + (uv1 ? 8 : 0); var ms = new MemoryStream(n * st); var w = new BinaryWriter(ms); void H4(Vector4 q) { for (int k = 0; k < 4; k++) w.Write(Mathf.FloatToHalf(q[k])); }
            for (int i = 0; i < n; i++)
            {
                var p = b.v[i]; if (!(p.sqrMagnitude < 1e7f) || !(b.n[i].sqrMagnitude > 0.5f)) throw new Exception($"bad vertex {i} of {n} in {m}: {p} normal {b.n[i]} near {(i > 0 ? b.v[i - 1] : default)}"); w.Write(p.x); w.Write(p.y); w.Write(p.z); for (int k = 0; k < 3; k++) w.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(b.n[i][k], -1, 1) * 127)); w.Write((sbyte)0); var c = b.c[i]; w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a);
                if (uv) { if (big) for (int k = 0; k < 4; k++) w.Write(b.a[i][k]); else H4(b.a[i]); } if (uv1) H4(b.b[i]);
            }
            var mesh = new Mesh(); mesh.SetVertexBufferParams(n, d.ToArray()); mesh.SetVertexBufferData(ms.ToArray(), 0, 0, n * st); mesh.indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetTriangles(b.t, 0, true);
            mesh.Optimize(); mesh.RecalculateBounds(); var bb = mesh.bounds; if (m == Mat.Glow) { bb.Expand(Mathf.Max(6, b.b.Max(q => q.x) * 2)); mesh.bounds = bb; } /* billboards grow in the shader */ if (bb.size.magnitude < 0.5f) throw new Exception("mesh without bounds: " + m);
            return mesh;
        }

        // --- grid
        // Everything a 0.9 m wide body cannot reach from the spawn becomes solid, so there are no traps and no pockets.
        static int CloseGaps()
        {
            int W = map.W, H = map.H; var f = map.Flags; const float R = 0.9f; var off = new List<(int, int)>(); int m = 2; for (int y = -m; y <= m; y++) for (int x = -m; x <= m; x++) if (new Vector2(x, y).magnitude * CityMap.Cell <= R + 0.1f) off.Add((x, y));
            bool Ok(int i, int j) { foreach (var (x, y) in off) { int a = i + x, b = j + y; if (a < 0 || b < 0 || a >= W || b >= H || (f[b * W + a] & 1) != 0) return false; } return true; }
            var seen = new bool[W * H]; var cover = new bool[W * H]; int s = Cell(map.Spawn); var q = new Queue<int>(); if (!Ok(s % W, s / W)) throw new Exception("spawn is blocked"); q.Enqueue(s); seen[s] = true;
            while (q.Count > 0) { int c = q.Dequeue(), i = c % W, j = c / W; foreach (var (x, y) in off) cover[(j + y) * W + i + x] = true; foreach (var (x, y) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int k = (j + y) * W + i + x; if (!seen[k] && Ok(i + x, j + y)) { seen[k] = true; q.Enqueue(k); } } }
            int n = 0; for (int k = 0; k < f.Length; k++) if ((f[k] & 1) == 0 && !cover[k]) { f[k] |= 1; n++; } return n;
        }
        static int Cell(Vector2 p) => Mathf.FloorToInt((p.y - map.Origin.y) / CityMap.Cell) * map.W + Mathf.FloorToInt((p.x - map.Origin.x) / CityMap.Cell);
        static bool Clear(Vector2 p, float r) { var q = p; return !map.Resolve(ref q, r); }
        static void PickPlaces()
        {   // wishes in every district, moved to the nearest open spot
            foreach (var w in level.places)
            {
                Vector2 best = default; float bd = 99; for (float x = -8; x <= 8; x += 0.5f) for (float y = -8; y <= 8; y += 0.5f) { var o = new Vector2(x, y); if (o.magnitude < bd && Clear(w + o, 1.6f)) { bd = o.magnitude; best = w + o; } }
                if (bd < 99 && map.Places.All(p => (p - best).magnitude >= 25)) map.Places.Add(best);
            }
        }
        static void SelfCheck()
        {
            int W = map.W; var f = map.Flags; var seen = new bool[f.Length]; var q = new Queue<int>(); int s = Cell(map.Spawn), n = 1; q.Enqueue(s); seen[s] = true; while (q.Count > 0) { int c = q.Dequeue(); foreach (int k in new[] { c + 1, c - 1, c + W, c - W }) if (k >= 0 && k < f.Length && !seen[k] && (f[k] & 1) == 0) { seen[k] = true; n++; q.Enqueue(k); } }
            int all = f.Count(v => (v & 1) == 0); if (n != all) throw new Exception($"grid not connected: {n} of {all}"); for (int i = 0; i < W; i++) foreach (int k in new[] { i, i * W, i * W + W - 1, (map.H - 1) * W + i }) if ((f[k] & 3) != 3) throw new Exception("the edge is open at cell " + k);
            if (map.Places.Count < level.minPlaces) throw new Exception("too few places: " + map.Places.Count); foreach (var p in map.Places) if (!Clear(p, 1.5f) || !seen[Cell(p)]) throw new Exception("bad place " + p);
            {   // a 3 m wide body walks from the start to every shop, and the 8 x 8 m in front of the counter are open
                var wide = new bool[f.Length]; bool Fits(int k) => Clear(map.Origin + new Vector2(k % W + 0.5f, k / W + 0.5f) * CityMap.Cell, 1.5f); q.Enqueue(s); wide[s] = true; while (q.Count > 0) { int c = q.Dequeue(); foreach (int k in new[] { c + 1, c - 1, c + W, c - W }) if (!wide[k] && Fits(k)) { wide[k] = true; q.Enqueue(k); } }
                foreach (var p in map.Shops) { if (!wide[Cell(p.Pos)]) throw new Exception("shop out of reach " + p.Pos); for (float x = -3.7f; x <= 3.8f; x += 0.5f) for (float z = 1.4f; z >= -6; z -= 0.5f) { var o = Off(p.Pos, p.Yaw, x, z); if (Is(o, 1)) throw new Exception("something stands in front of a shop at " + o); } }
                if (gate != null) { var p = map.Door; if (!wide[Cell(p.Pos)]) throw new Exception("level door out of reach"); for (float x = -3; x <= 3; x += 0.5f) for (float z = 2; z >= -6; z -= 0.5f) { var o = Off(p.Pos, p.Yaw, x, z); if (Is(o, 1)) throw new Exception("something stands in front of the level door at " + o); } if (!Is(Off(p.Pos, p.Yaw, 0, 4), 1)) throw new Exception("the level door is not solid"); }
                if (level.arena > 0) { var p = map.Places.OrderBy(q => (q - map.Spawn).sqrMagnitude).Last(); if (!Clear(p, level.arena) || (p - level.places[0]).magnitude > 1) throw new Exception("the last boss would sleep at " + p); }
                foreach (var p in map.Places) if (!wide[Cell(p)]) Debug.Log("NIGHT narrow way to place " + p);
            }
            var back = CityMap.Load(map.Save()); if (!back.Flags.SequenceEqual(f) || back.Places.Count != map.Places.Count || !back.Shops.SequenceEqual(map.Shops) || !back.Door.Equals(map.Door)) throw new Exception("citymap does not survive saving"); Debug.Log($"NIGHT grid: {n} walkable cells, all connected, edge closed, {map.Places.Count} places reachable");
        }

        // --- light on the ground
        static (Texture2D, Texture2D) Bake(Vector3 toMoon)
        {
            int N = Mathf.RoundToInt(level.size * 512 / 250 / 4) * 4; float px = level.size / N, ox = level.min.x, oz = level.min.y; var sum = new Color[N * N];
            foreach (var l in lights)
            {
                int i0 = Mathf.Max(0, (int)((l.p.x - l.r - ox) / px)), i1 = Mathf.Min(N - 1, (int)((l.p.x + l.r - ox) / px)), j0 = Mathf.Max(0, (int)((l.p.y - l.r - oz) / px)), j1 = Mathf.Min(N - 1, (int)((l.p.y + l.r - oz) / px));
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    var q = new Vector2((i + 0.5f) * px + ox, (j + 0.5f) * px + oz); Vector2 d = q - l.p; float len = d.magnitude, wob = len * (0.88f + 0.24f * Mathf.PerlinNoise(q.x * 0.6f + 40, q.y * 0.6f + 40)); if (wob >= l.r) continue; Vector2 u = d / Mathf.Max(len, 1e-3f);
                    bool hid = false; for (float t = 0.9f; t < len - 0.9f && !hid; t += 0.4f) hid = Is(l.p + u * t, CityMap.Tall); if (hid) continue;
                    float x = 1 - wob / l.r, k = l.k * x * x * (1.5f - 0.5f * x); if (l.dir != default) k *= Mathf.Clamp01(0.4f + 0.6f * Vector2.Dot(u, l.dir)); sum[j * N + i] += l.col * k;
                }
            }
            for (int i = 0; i < sum.Length; i++) { var c = sum[i]; float m = c.maxColorComponent; float s = m > 1.6f ? (1.6f + (m - 1.6f) * 0.35f) / m : 1; sum[i] = new Color(c.r * s, c.g * s, c.b * s, 1); } // soft limit where many lamps meet
            var lamp = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp }; lamp.SetPixels(sum); lamp.Apply();

            var shade = new Color[N * N]; float[] bl = new float[N * N], tmp = new float[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) bl[j * N + i] = Is(new Vector2((i + 0.5f) * px + ox, (j + 0.5f) * px + oz), 1) ? 1 : 0;
            for (int pass = 0; pass < 2; pass++) { void Blur(int step) { for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float s = 0; for (int k = -2; k <= 2; k++) { int a = step == 1 ? j * N + Mathf.Clamp(i + k, 0, N - 1) : Mathf.Clamp(j + k, 0, N - 1) * N + i; s += bl[a]; } tmp[j * N + i] = s / 5; } (bl, tmp) = (tmp, bl); } Blur(1); Blur(N); }
            var dir = new Vector2(toMoon.x, toMoon.z).normalized; float tan = toMoon.y / new Vector2(toMoon.x, toMoon.z).magnitude;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { var q = new Vector2((i + 0.5f) * px + ox, (j + 0.5f) * px + oz); float top = 0; for (float t = 1.2f; t < 50; t += 0.6f) top = Mathf.Max(top, heights.At(q + dir * t) - t * tan); shade[j * N + i] = new Color(1 - bl[j * N + i], top / 64, 0, 1); }
            var st = new Texture2D(N, N, TextureFormat.RGHalf, false, true) { wrapMode = TextureWrapMode.Clamp }; st.SetPixels(shade); st.Apply(); return (lamp, st);
        }

        // The light where it differs without the shops: one small piece round each of them.
        static List<(int x, int y, Texture2D lamp, Texture2D shade)> Patches(Texture2D lamp, Texture2D shade, Texture2D lamp0, Texture2D shade0)
        {
            int N = lamp.width; Color[] a = lamp.GetPixels(), b = lamp0.GetPixels(), c = shade.GetPixels(), d = shade0.GetPixels(); var list = new List<(int, int, Texture2D, Texture2D)>(); var box = map.Shops.Select(_ => (x0: N, y0: N, x1: -1, y1: -1)).ToArray();
            for (int k = 0; k < a.Length; k++)
            {
                if (((Vector4)(a[k] - b[k])).magnitude < 0.004f && ((Vector4)(c[k] - d[k])).magnitude < 0.002f) continue; int i = k % N, j = k / N, s = 0; var p = level.min + new Vector2(i + 0.5f, j + 0.5f) * level.size / N; for (int q = 1; q < box.Length; q++) if ((map.Shops[q].Pos - p).sqrMagnitude < (map.Shops[s].Pos - p).sqrMagnitude) s = q;
                if ((map.Shops[s].Pos - p).magnitude > 30) throw new Exception("a shop changes the light far away, at " + p); var o = box[s]; box[s] = (Mathf.Min(o.x0, i), Mathf.Min(o.y0, j), Mathf.Max(o.x1, i), Mathf.Max(o.y1, j));
            }
            foreach (var o in box)
            {
                int w = o.x1 - o.x0 + 1, h = o.y1 - o.y0 + 1; Texture2D Cut(Texture2D t) { var q = new Texture2D(w, h, t.format, false, true); q.SetPixels(t.GetPixels(o.x0, o.y0, w, h)); q.Apply(); return q; }
                list.Add((o.x0, o.y0, Cut(lamp0), Cut(shade0)));
            }
            return list;
        }

        // --- letters: Inter from the Unity editor, repacked with a soft glow channel
        static Texture2D BakeGlyphs()
        {
            if (!File.Exists(FontPath)) { File.Copy(Path_(EditorApplication.applicationContentsPath, "Resources/Fonts/Inter-SemiBold.ttf"), FontPath); File.Copy(Path_(EditorApplication.applicationContentsPath, "Resources/Fonts/Inter-LICENSE.txt"), Dir_ + "/Inter-LICENSE.txt", true); AssetDatabase.ImportAsset(FontPath); }
            const string chars = "АБВГДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯ0123456789P№/':+—.- "; const int size = 88, pad = 14, N = 1024; var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath); font.RequestCharactersInTexture(chars, size); var src = font.material.mainTexture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(src, rt); var act = RenderTexture.active; RenderTexture.active = rt; var rd = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true); rd.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); rd.Apply(); RenderTexture.active = act; RenderTexture.ReleaseTemporary(rt);
            glyphs = new Glyphs(); var a = new float[N * N]; int cx = 0, cy = 0, row = 0; float peak = 0;
            foreach (char ch in chars)
            {
                if (!font.GetCharacterInfo(ch, out var ci, size)) throw new Exception("no glyph " + ch); int w = ci.glyphWidth, h = ci.glyphHeight, bw = w + pad * 2, bh = h + pad * 2; if (cx + bw > N) { cx = 0; cy += row; row = 0; } if (cy + bh > N) throw new Exception("letter atlas is full");
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float fx = (x + 0.5f) / w, fy = (y + 0.5f) / h; var uv = ci.uvBottomLeft + (ci.uvBottomRight - ci.uvBottomLeft) * fx + (ci.uvTopLeft - ci.uvBottomLeft) * fy; var p = rd.GetPixelBilinear(uv.x, uv.y); peak = Mathf.Max(peak, p.a); a[(cy + pad + y) * N + cx + pad + x] = p.a; }
                glyphs.d[ch] = (new Rect((float)cx / N, (float)cy / N, (float)bw / N, (float)bh / N), (ci.minX - pad) / (float)size, (ci.minY - pad) / (float)size, w == 0 ? 0 : bw / (float)size, bh / (float)size, ci.advance / (float)size + 0.03f); cx += bw; row = Mathf.Max(row, bh);
            }
            if (peak < 0.5f) throw new Exception("letters came out empty"); float[] b = (float[])a.Clone(), t = new float[N * N];
            for (int pass = 0; pass < 2; pass++) foreach (int step in new[] { 1, N }) { for (int y = 6; y < N - 6; y++) for (int x = 6; x < N - 6; x++) { float s = 0; int c = y * N + x; for (int k = -6; k <= 6; k++) s += b[c + k * step]; t[c] = s / 13; } (b, t) = (t, b); }
            var o = new Color32[N * N]; for (int i = 0; i < o.Length; i++) o[i] = new Color(a[i], Mathf.Clamp01(b[i] * 1.4f), 0, 1); var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 }; tex.SetPixels32(o); tex.Apply(); return tex;
        }
        static string Path_(string a, string b) => System.IO.Path.Combine(a, b);
    }
}

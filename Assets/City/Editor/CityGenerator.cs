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
    // Builds Assets/City/Generated/City.prefab and Assets/Resources/citymap.bytes. Same seed, same city.
    public static partial class CityGenerator
    {
        const string Dir_ = "Assets/City/Generated", Prefab = Dir_ + "/City.prefab", Data = Dir_ + "/CityData.asset", FontPath = Dir_ + "/Inter-SemiBold.ttf";
        public const float MoonElevation = 20;
        static Geo g; static CityMap map; static bool[] keep; static HeightMap heights;

        // Building heights on the grid, for the baked moon shadow.
        class HeightMap
        {
            public float[] h; public void Stamp(Vector2[] p, float y)
            {
                Vector2 lo = p[0], hi = p[0]; foreach (var q in p) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
                for (int j = 0; j < map.H; j++) for (int i = 0; i < map.W; i++) { var c = map.Origin + new Vector2(i + 0.5f, j + 0.5f) * CityMap.Cell; if (c.x > lo.x && c.x < hi.x && c.y > lo.y && c.y < hi.y && Inside(p, c)) h[j * map.W + i] = Mathf.Max(h[j * map.W + i], y); }
            }
            public float At(Vector2 p) { int i = Mathf.FloorToInt((p.x - map.Origin.x) / CityMap.Cell), j = Mathf.FloorToInt((p.y - map.Origin.y) / CityMap.Cell); return i < 0 || j < 0 || i >= map.W || j >= map.H ? 18 : h[j * map.W + i]; }
        }

        public static void GenerateBatch()
        {
            try { Generate(); if (Environment.GetCommandLineArgs().Contains("-shots")) CityShots.Render(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        [MenuItem("Night/Generate city")]
        public static void Generate()
        {
            Directory.CreateDirectory(Dir_); Directory.CreateDirectory("Assets/Resources");
            g = new Geo(); map = new CityMap(500, 500, new Vector2(-125, -125)) { Spawn = new Vector2(0, -15) }; keep = new bool[500 * 500]; heights = new HeightMap { h = new float[500 * 500] }; lights = new List<Lamp>(); shopNext = roofSign = 0;
            var old = AssetDatabase.LoadAssetAtPath<CityMeshes>(Data); if (old == null) { old = ScriptableObject.CreateInstance<CityMeshes>(); AssetDatabase.CreateAsset(old, Data); }
            var pool = AssetDatabase.LoadAllAssetsAtPath(Data).Where(o => o != old).ToDictionary(o => o.name); // reuse sub-assets so that references stay valid
            T Keep_<T>(T fresh, string name) where T : UnityEngine.Object
            {
                fresh.name = name; if (pool.Remove(name, out var o) && o is T t) { EditorUtility.CopySerialized(fresh, t); UnityEngine.Object.DestroyImmediate(fresh); return t; }
                AssetDatabase.AddObjectToAsset(fresh, old); return fresh;
            }
            var atlas = Keep_(BakeGlyphs(), "Letters");

            Plan(); GroundMeshes();
            foreach (var b in blocks) Block(b.p, new Rnd(b.seed), b.depth); EdgeRows(); ClockTower(V2(-15.6f, 40.6f), 17); heights.Stamp(RectP(-19, 37.4f, -12.4f, 44), 34);
            Skyline(); SquareAndAvenues(); Cinema(); Market(); Parking(); Construction(); Park(); Play(); Streets();
            int filled = CloseGaps(); PickPlaces(); SelfCheck();

            var moonLight = Quaternion.Euler(38, 180 + 28, 0) * Vector3.forward; // light comes from the moon side, a little from the east
            var (lamp, shade) = Bake(-moonLight); lamp = Keep_(lamp, "Lamp map"); shade = Keep_(shade, "Shade map");

            var mats = new Dictionary<Mat, Material>();
            foreach (var (m, sh) in new[] { (Mat.Prop, "Night/CityProp"), (Mat.Facade, "Night/Facade"), (Mat.Ground, "Night/CityGround"), (Mat.Glow, "Night/CityGlow"), (Mat.Skyline, "Night/Skyline") }) mats[m] = Material_("City " + m, sh);
            mats[Mat.Small] = mats[Mat.Prop]; mats[Mat.Glow].SetTexture("_Glyphs", atlas); var sky = Material_("City Sky", "Night/Sky");

            var root = new GameObject("City"); int tris = 0, verts = 0;
            foreach (var kv in g.Bufs.OrderBy(k => k.Key.Item1).ThenBy(k => k.Key.Item2).ThenBy(k => k.Key.Item3))
            {
                if (kv.Value.t.Count == 0) continue; var (m, cx, cz) = kv.Key; string name = m == Mat.Skyline ? "Skyline" : $"{m} {cx}{cz}"; var mesh = Keep_(ToMesh(kv.Value, m), name); tris += kv.Value.t.Count / 3; verts += kv.Value.v.Count;
                var go = new GameObject(name); go.transform.SetParent(root.transform, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mats[m];
                mr.shadowCastingMode = m == Mat.Prop || m == Mat.Facade ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.reflectionProbeUsage = ReflectionProbeUsage.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                // no BatchingStatic: the chunks are already merged and Unity would store every mesh twice
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            }
            foreach (var o in pool.Values) UnityEngine.Object.DestroyImmediate(o, true);

            var moon = new GameObject("Moon light"); moon.transform.SetParent(root.transform, false); moon.transform.rotation = Quaternion.LookRotation(moonLight); var l = moon.AddComponent<Light>(); l.type = LightType.Directional; l.color = C("#9db4ff"); l.intensity = 1.15f; l.shadows = LightShadows.Soft; l.shadowStrength = 1; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
            var cl = root.AddComponent<CityLight>(); cl.lampMap = lamp; cl.shadeMap = shade; cl.mapST = new Vector4(-125, -125, 1 / 250f, 1 / 250f); cl.sky = sky; cl.moon = l; cl.moonDir = Quaternion.Euler(-MoonElevation, 0, 0) * Vector3.forward;
            cl.ambientSky = C("#7f7cc8") * 1.0f; cl.ambientSide = C("#7a609c") * 1.0f; cl.ambientGround = C("#5a4058") * 1.0f; cl.fog = C("#4a3566"); cl.fogStart = 60; cl.fogEnd = 340;
            PrefabUtility.SaveAsPrefabAsset(root, Prefab); UnityEngine.Object.DestroyImmediate(root);
            File.WriteAllBytes("Assets/Resources/citymap.bytes", map.Save()); EditorUtility.SetDirty(old); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            long size = new DirectoryInfo("Assets/City").GetFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
            Debug.Log($"NIGHT city: {tris} tris, {verts} verts, {g.Bufs.Count(b => b.Value.t.Count > 0)} meshes, {lights.Count} baked lights, {size / 1048576f:0.0} MB, {filled} cells closed, {map.Places.Count} places, walkable {map.Flags.Count(f => (f & 1) == 0)}");
            Debug.Log("NIGHT who: " + string.Join(", ", Geo.Who.OrderByDescending(k => k.Value).Take(24).Select(k => k.Key + " " + k.Value / 1000 + "k"))); Geo.Who.Clear();
            foreach (Mat m in Enum.GetValues(typeof(Mat))) Debug.Log($"NIGHT   {m}: {g.Bufs.Where(b => b.Key.Item1 == m).Sum(b => b.Value.t.Count / 3)} tris");
        }

        static Material Material_(string name, string shader)
        {
            string p = $"{Dir_}/{name}.mat"; var s = Shader.Find(shader); if (s == null) throw new Exception("no shader " + shader); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } else if (m.shader != s) m.shader = s;
            EditorUtility.SetDirty(m); return m;
        }

        static Mesh ToMesh(Buf b, Mat m)
        {   // compact vertices: 20 bytes plus the uvs a material really reads
            bool fac = m == Mat.Facade, uv = m != Mat.Prop && m != Mat.Small, uv1 = fac || m == Mat.Glow, big = fac || m == Mat.Skyline; int n = b.v.Count;
            var d = new List<VertexAttributeDescriptor> { new(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4) };
            if (uv) d.Add(new(VertexAttribute.TexCoord0, big ? VertexAttributeFormat.Float32 : VertexAttributeFormat.Float16, 4)); if (uv1) d.Add(new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4));
            int st = 20 + (uv ? big ? 16 : 8 : 0) + (uv1 ? 8 : 0); var ms = new MemoryStream(n * st); var w = new BinaryWriter(ms); void H4(Vector4 q) { for (int k = 0; k < 4; k++) w.Write(Mathf.FloatToHalf(q[k])); }
            for (int i = 0; i < n; i++)
            {
                var p = b.v[i]; if (!(p.sqrMagnitude < 1e7f) || !(b.n[i].sqrMagnitude > 0.5f)) throw new Exception($"bad vertex {i} of {n} in {m}: {p} normal {b.n[i]} near {(i > 0 ? b.v[i - 1] : default)}"); w.Write(p.x); w.Write(p.y); w.Write(p.z); for (int k = 0; k < 3; k++) w.Write((sbyte)Mathf.RoundToInt(Mathf.Clamp(b.n[i][k], -1, 1) * 127)); w.Write((sbyte)0); var c = b.c[i]; w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a);
                if (uv) { if (big) for (int k = 0; k < 4; k++) w.Write(b.a[i][k]); else H4(b.a[i]); } if (uv1) H4(b.b[i]);
            }
            var mesh = new Mesh(); mesh.SetVertexBufferParams(n, d.ToArray()); mesh.SetVertexBufferData(ms.ToArray(), 0, 0, n * st); mesh.indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetTriangles(b.t, 0, true);
            mesh.Optimize(); mesh.RecalculateBounds(); var bb = mesh.bounds; if (bb.size.magnitude < 0.5f) throw new Exception("mesh without bounds: " + m); if (m == Mat.Glow) { bb.Expand(6); mesh.bounds = bb; } // billboards grow in the shader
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
            foreach (var w in new[] { V2(0, 24), V2(0, 98), V2(-5, 60), V2(102, 5), V2(54, -5), V2(-106, 4), V2(-66, 5), V2(-85, 35), V2(-104, 56), V2(-95, 92), V2(-36, 68), V2(48, 48), V2(90, 90), V2(88, 70), V2(73, 40), V2(-30, -72), V2(-54, -88), V2(93, -45), V2(28, -72), V2(100, -112), V2(-90, -57), V2(-70, -111), V2(0, -98), V2(20, 112) })
            {
                Vector2 best = default; float bd = 99; for (float x = -8; x <= 8; x += 0.5f) for (float y = -8; y <= 8; y += 0.5f) { var o = new Vector2(x, y); if (o.magnitude < bd && Clear(w + o, 1.6f)) { bd = o.magnitude; best = w + o; } }
                if (bd < 99 && map.Places.Count < 20 && map.Places.All(p => (p - best).magnitude >= 25)) map.Places.Add(best);
            }
        }
        static void SelfCheck()
        {
            int W = map.W; var f = map.Flags; var seen = new bool[f.Length]; var q = new Queue<int>(); int s = Cell(map.Spawn), n = 1; q.Enqueue(s); seen[s] = true; while (q.Count > 0) { int c = q.Dequeue(); foreach (int k in new[] { c + 1, c - 1, c + W, c - W }) if (k >= 0 && k < f.Length && !seen[k] && (f[k] & 1) == 0) { seen[k] = true; n++; q.Enqueue(k); } }
            int all = f.Count(v => (v & 1) == 0); if (n != all) throw new Exception($"grid not connected: {n} of {all}"); for (int i = 0; i < W; i++) foreach (int k in new[] { i, i * W, i * W + W - 1, (map.H - 1) * W + i }) if ((f[k] & 3) != 3) throw new Exception("the edge is open at cell " + k);
            if (map.Places.Count < 14) throw new Exception("too few places: " + map.Places.Count); foreach (var p in map.Places) if (!Clear(p, 1.5f) || !seen[Cell(p)]) throw new Exception("bad place " + p);
            var back = CityMap.Load(map.Save()); if (!back.Flags.SequenceEqual(f) || back.Places.Count != map.Places.Count) throw new Exception("citymap does not survive saving"); Debug.Log($"NIGHT grid: {n} walkable cells, all connected, edge closed, {map.Places.Count} places reachable");
        }

        // --- light on the ground
        static (Texture2D, Texture2D) Bake(Vector3 toMoon)
        {
            const int N = 512; float px = 250f / N; var sum = new Color[N * N];
            foreach (var l in lights)
            {
                int i0 = Mathf.Max(0, (int)((l.p.x - l.r + 125) / px)), i1 = Mathf.Min(N - 1, (int)((l.p.x + l.r + 125) / px)), j0 = Mathf.Max(0, (int)((l.p.y - l.r + 125) / px)), j1 = Mathf.Min(N - 1, (int)((l.p.y + l.r + 125) / px));
                for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
                {
                    var q = new Vector2((i + 0.5f) * px - 125, (j + 0.5f) * px - 125); Vector2 d = q - l.p; float len = d.magnitude, wob = len * (0.88f + 0.24f * Mathf.PerlinNoise(q.x * 0.6f + 40, q.y * 0.6f + 40)); if (wob >= l.r) continue; Vector2 u = d / Mathf.Max(len, 1e-3f);
                    bool hid = false; for (float t = 0.9f; t < len - 0.9f && !hid; t += 0.4f) hid = Is(l.p + u * t, CityMap.Tall); if (hid) continue;
                    float x = 1 - wob / l.r, k = l.k * x * x * (1.5f - 0.5f * x); if (l.dir != default) k *= Mathf.Clamp01(0.4f + 0.6f * Vector2.Dot(u, l.dir)); sum[j * N + i] += l.col * k;
                }
            }
            for (int i = 0; i < sum.Length; i++) { var c = sum[i]; float m = c.maxColorComponent; float s = m > 1.6f ? (1.6f + (m - 1.6f) * 0.35f) / m : 1; sum[i] = new Color(c.r * s, c.g * s, c.b * s, 1); } // soft limit where many lamps meet
            var lamp = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { wrapMode = TextureWrapMode.Clamp }; lamp.SetPixels(sum); lamp.Apply();

            var shade = new Color[N * N]; float[] bl = new float[N * N], tmp = new float[N * N]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) bl[j * N + i] = Is(new Vector2((i + 0.5f) * px - 125, (j + 0.5f) * px - 125), 1) ? 1 : 0;
            for (int pass = 0; pass < 2; pass++) { void Blur(int step) { for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { float s = 0; for (int k = -2; k <= 2; k++) { int a = step == 1 ? j * N + Mathf.Clamp(i + k, 0, N - 1) : Mathf.Clamp(j + k, 0, N - 1) * N + i; s += bl[a]; } tmp[j * N + i] = s / 5; } (bl, tmp) = (tmp, bl); } Blur(1); Blur(N); }
            var dir = new Vector2(toMoon.x, toMoon.z).normalized; float tan = toMoon.y / new Vector2(toMoon.x, toMoon.z).magnitude;
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { var q = new Vector2((i + 0.5f) * px - 125, (j + 0.5f) * px - 125); float top = 0; for (float t = 1.2f; t < 50; t += 0.6f) top = Mathf.Max(top, heights.At(q + dir * t) - t * tan); shade[j * N + i] = new Color(1 - bl[j * N + i], top / 64, 0, 1); }
            var st = new Texture2D(N, N, TextureFormat.RGHalf, false, true) { wrapMode = TextureWrapMode.Clamp }; st.SetPixels(shade); st.Apply(); return (lamp, st);
        }

        // --- letters: Inter from the Unity editor, repacked with a soft glow channel
        static Texture2D BakeGlyphs()
        {
            if (!File.Exists(FontPath)) { File.Copy(Path_(EditorApplication.applicationContentsPath, "Resources/Fonts/Inter-SemiBold.ttf"), FontPath); File.Copy(Path_(EditorApplication.applicationContentsPath, "Resources/Fonts/Inter-LICENSE.txt"), Dir_ + "/Inter-LICENSE.txt", true); AssetDatabase.ImportAsset(FontPath); }
            const string chars = "АБВГДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯ0123456789P№/':+—. "; const int size = 88, pad = 14, N = 1024; var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath); font.RequestCharactersInTexture(chars, size); var src = font.material.mainTexture;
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

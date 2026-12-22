using UnityEngine;
using UnityEngine.Rendering;

namespace Night.City
{
    // Hands the baked lamp light, moon, fog, ambient and sky of the city to every shader. Lives on the City prefab.
    [ExecuteAlways]
    public class CityLight : MonoBehaviour
    {
        public Texture2D lampMap;   // rgb = lamp and neon light on the ground (HDR, linear)
        public Texture2D shadeMap;  // r = contact shade, g = height of the building moon shadow / 64 m
        public Vector4 mapST;       // world min XZ, 1 / world size
        public Material sky;
        public Light moon;
        public Vector3 moonDir = Vector3.forward; // direction to the visible moon disc
        [ColorUsage(false, true)] public Color ambientSky, ambientSide, ambientGround;
        public Color fog;
        public float fogStart = 60, fogEnd = 330;

        [System.Serializable] public struct Patch { public int x, y; public Texture2D lamp, shade; }
        public Patch[] bare = new Patch[0]; // the light round every shop as it is without the house

        void OnEnable() => Apply();

        // The light without the shop houses, for good: copies, so that the files stay as they are.
        public void Bare()
        {
            if (bare.Length == 0) return; Texture2D Copy(Texture2D t) { var c = new Texture2D(t.width, t.height, t.format, false, true) { name = t.name, wrapMode = t.wrapMode, filterMode = t.filterMode }; c.Apply(false, true); Graphics.CopyTexture(t, c); return c; }
            lampMap = Copy(lampMap); shadeMap = Copy(shadeMap); foreach (var p in bare) { Graphics.CopyTexture(p.lamp, 0, 0, 0, 0, p.lamp.width, p.lamp.height, lampMap, 0, 0, p.x, p.y); Graphics.CopyTexture(p.shade, 0, 0, 0, 0, p.shade.width, p.shade.height, shadeMap, 0, 0, p.x, p.y); }
            bare = new Patch[0]; Apply();
        }

        public void Apply()
        {
            Shader.SetGlobalTexture("_LampMap", lampMap);
            Shader.SetGlobalTexture("_CityShade", shadeMap);
            Shader.SetGlobalVector("_LampMapST", mapST);
            Shader.SetGlobalVector("_MoonDir", moonDir.normalized);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientSide;
            RenderSettings.ambientGroundColor = ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.skybox = sky;
            RenderSettings.sun = moon;
        }
    }
}

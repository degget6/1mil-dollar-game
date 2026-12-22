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

        void OnEnable() => Apply();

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

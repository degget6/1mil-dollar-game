// Shared look of the whole game: moon bands, violet shadows, painted strokes, baked street-lamp light, flashes.
#ifndef NIGHT_TOON_INCLUDED
#define NIGHT_TOON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Top-down map of lamp/neon light over the city. rgb = colour * strength, a = unused. Set globally by CityLight.
TEXTURE2D(_LampMap); SAMPLER(sampler_LampMap);
float4 _LampMapST;           // xy = world min XZ, zw = 1 / world size
float4 _FlashPos[4];         // xyz, w = radius (0 = off)
float4 _FlashCol[4];
float4 _HeroPos;             // xyz

float NHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float NNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(NHash(i), NHash(i + float2(1, 0)), f.x), lerp(NHash(i + float2(0, 1)), NHash(i + 1), f.x), f.y);
}
// Slanted, stretched noise that reads as brush strokes. ~0..1, mean 0.5
float BrushUV(float2 uv)
{
    float2 r = float2(uv.x * 0.866 + uv.y * 0.5, -uv.x * 0.5 + uv.y * 0.866);
    return NNoise(r * float2(0.9, 5.0)) * 0.6 + NNoise(r * float2(2.3, 13.0) + 7.7) * 0.4;
}
float BrushWS(float3 p, float3 n)
{
    float3 a = abs(n);
    float2 uv = a.y > a.x && a.y > a.z ? p.xz : (a.x > a.z ? p.zy : p.xy);
    return BrushUV(uv);
}
// 0 keep .. 1 remove: things between the camera and the hero step aside
float InTheWay(float3 p, float radius)
{
    float3 c = GetCameraPositionWS(), h = _HeroPos.xyz + float3(0, 1.1, 0), d = h - c; float len = max(length(d), 0.01); d /= len;
    float t = dot(p - c, d); float off = length(p - c - d * clamp(t, 0, len));
    return saturate((radius - off) / (radius * 0.45)) * saturate((len - 0.9 - t) / 0.7);
}
float3 SRGBToLin(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float3 LampLight(float3 pos, float3 n)
{
    float2 uv = (pos.xz + n.xz * 0.6 - _LampMapST.xy) * _LampMapST.zw;
    float3 l = SAMPLE_TEXTURE2D_LOD(_LampMap, sampler_LampMap, uv, 0).rgb;
    float h = saturate(1 - pos.y / 9.0);
    return l * h * h * (0.75 + 0.25 * n.y);
}
float3 FlashLight(float3 pos, float3 n)
{
    float3 sum = 0;
    for (int i = 0; i < 4; i++)
    {
        float3 d = _FlashPos[i].xyz - pos;
        float r = max(_FlashPos[i].w, 0.001);
        float a = saturate(1 - length(d) / r);
        sum += _FlashCol[i].rgb * a * a * (0.6 + 0.4 * saturate(dot(n, normalize(d + 0.0001))));
    }
    return sum;
}

// albedo linear. gloss 0..1. brush 0..1 (pass BrushWS or object-space strokes). glow = emissive amount 0..1
float3 NightLit(float3 albedo, float3 pos, float3 n, float3 v, float4 shadowCoord, float gloss, float brush, float rimAmount)
{
    Light sun = GetMainLight(shadowCoord);
    float sh = sun.shadowAttenuation;
    float ndl = dot(n, sun.direction) * 0.5 + 0.5;
    float t = ndl + (brush - 0.5) * 0.14;
    float band = smoothstep(0.50, 0.57, t) * 0.55 + smoothstep(0.74, 0.81, t) * 0.45;
    band *= smoothstep(0.25, 0.75, sh);
    float3 amb = SampleSH(n);
    float3 lamp = LampLight(pos, n) + FlashLight(pos, n);
    float3 col = albedo * (1 + (brush - 0.5) * 0.22) * (amb + sun.color * band + lamp);
    float3 hv = normalize(sun.direction + v);
    float spec = smoothstep(0.90, 0.95, pow(saturate(dot(n, hv)), 4) + (brush - 0.5) * 0.05);
    float fres = pow(1 - saturate(dot(n, v)), 2); // wide and soft, a thin rim breaks into dots
    col += gloss * (spec * sun.color * 0.7 * smoothstep(0.25, 0.75, sh) + smoothstep(0.2, 0.75, fres) * (amb * 0.45 + lamp * 0.35));
    col += rimAmount * smoothstep(0.22, 0.62, fres * (0.35 + 0.65 * saturate(ndl))) * sun.color * 0.38;
    return col;
}
#endif

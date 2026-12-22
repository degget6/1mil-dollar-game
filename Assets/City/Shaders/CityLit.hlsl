// City side of the shared look: same bands as NightLit plus a baked moon shadow that also works past the shadow distance.
#ifndef CITY_LIT_INCLUDED
#define CITY_LIT_INCLUDED
#include "Assets/Shaders/NightToon.hlsl"
TEXTURE2D(_CityShade); SAMPLER(sampler_CityShade); // r = contact shade, g = moon shadow height / 64
float3 _MoonDir;
CBUFFER_START(UnityPerMaterial)
    float _Glow;
CBUFFER_END

struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };
struct I { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 col : COLOR; float fog : TEXCOORD2; float4 a : TEXCOORD3; float4 b : TEXCOORD4; };
I V(A a)
{
    I o; o.ws = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(a.n);
    o.col = a.col; o.fog = ComputeFogFactor(o.pos.z); o.a = a.a; o.b = a.b; return o;
}
float2 MapUV(float2 xz) { return (xz - _LampMapST.xy) * _LampMapST.zw; }
float2 ShadeAt(float3 pos, float3 n) { return SAMPLE_TEXTURE2D_LOD(_CityShade, sampler_CityShade, MapUV(pos.xz + n.xz * 0.6), 0).rg; }
float MoonShadow(float3 pos, float3 n)
{
    float baked = smoothstep(-0.5, 0.5, pos.y + 0.55 - ShadeAt(pos, n).g * 64);
    return min(GetMainLight(TransformWorldToShadowCoord(pos)).shadowAttenuation, baked);
}
float3 CityLit(float3 albedo, float3 pos, float3 n, float3 v, float gloss, float brush)
{
    Light sun = GetMainLight();
    float sh = smoothstep(0.25, 0.75, MoonShadow(pos, n));
    float ndl = dot(n, sun.direction) * 0.5 + 0.5;
    float t = ndl + (brush - 0.5) * 0.14;
    float band = (smoothstep(0.50, 0.57, t) * 0.55 + smoothstep(0.74, 0.81, t) * 0.45) * sh;
    float3 amb = SampleSH(n), lamp = LampLight(pos, n) + FlashLight(pos, n);
    float3 col = albedo * (1 + (brush - 0.5) * 0.3) * (amb + sun.color * band + lamp);
    float3 hv = normalize(sun.direction + v);
    float spec = smoothstep(0.90, 0.95, pow(saturate(dot(n, hv)), 4) + (brush - 0.5) * 0.05);
    float fres = pow(1 - saturate(dot(n, v)), 3);
    col += gloss * (spec * sun.color * 0.6 * sh + smoothstep(0.35, 0.55, fres) * (amb * 0.45 + lamp * 0.3));
    return col;
}
float3 _LightDirection;
float4 VShadow(A a) : SV_POSITION
{
    float3 ws = TransformObjectToWorld(a.pos.xyz);
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(a.n), _LightDirection)));
}
float4 VDepth(A a) : SV_POSITION { return TransformObjectToHClip(a.pos.xyz); }
half4 FDepth(float4 p : SV_POSITION) : SV_Target { return p.z; }
#endif

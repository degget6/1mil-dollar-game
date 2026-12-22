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
    float fres = pow(1 - saturate(dot(n, v)), 2);
    col += gloss * (spec * sun.color * 0.6 * sh + smoothstep(0.2, 0.75, fres) * (amb * 0.45 + lamp * 0.3));
    return col;
}
// 0 = solid, 1 = gone: things between the camera and the hero, and things right in front of the lens. Low things (cars, kerbs) stay.
float SeeThrough(float3 ws)
{
    float3 cam = GetCameraPositionWS(), ab = _HeroPos.xyz + float3(0, 1.1, 0) - cam;
    float t = saturate(dot(ws - cam, ab) / max(dot(ab, ab), 0.01));
    float high = smoothstep(2.4, 3.2, ws.y - _HeroPos.y); // tree crowns need a wider hole than poles
    float tunnel = smoothstep(1.75 + 1.2 * high, 1.15 + 0.9 * high, length(ws - cam - ab * t)) * smoothstep(0.95, 0.85, t) * smoothstep(1.2, 1.8, ws.y - _HeroPos.y);
    return max(tunnel, smoothstep(2.5, 1.9, length(ws - cam)));
}
void ClipSeeThrough(float3 ws, float2 px)
{
    float cut = SeeThrough(ws);
    if (cut <= 0) return;
    float grain = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715)))), stroke = NNoise(float2(px.x * 0.10 + px.y * 0.05, px.y * 0.30 - px.x * 0.15));
    clip(grain * 0.45 + stroke * 0.55 + 0.001 - cut * 1.05);
}
float3 _LightDirection;
float4 VShadow(A a) : SV_POSITION
{
    float3 ws = TransformObjectToWorld(a.pos.xyz);
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(a.n), _LightDirection)));
}
float4 VDepth(A a) : SV_POSITION { return TransformObjectToHClip(a.pos.xyz); }
struct IDepth { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; };
IDepth VDepthCut(A a) { IDepth o; o.ws = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.ws); return o; }
half4 FDepthCut(IDepth i) : SV_Target { ClipSeeThrough(i.ws, i.pos.xy); return i.pos.z; }
half4 FDepth(float4 p : SV_POSITION) : SV_Target { return p.z; }
#endif

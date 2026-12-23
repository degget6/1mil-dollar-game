// Upper parts of towers and far silhouettes: grids of light that dissolve in the haze above. uv0 = metres across, metres up (below 0 = no windows), seed, haze.
Shader "Night/CyberSkyline"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_fog
            #include "Assets/Shaders/NightToon.hlsl"
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float4 a : TEXCOORD0; };
            struct I { float4 pos : SV_POSITION; float4 a : TEXCOORD0; float3 col : TEXCOORD1; float3 ws : TEXCOORD2; float3 n : TEXCOORD3; float fog : TEXCOORD4; };
            I V(A a) { I o; o.ws = a.pos.xyz; o.pos = TransformWorldToHClip(o.ws); o.a = a.a; o.col = SRGBToLin(a.col.rgb); o.n = a.n; o.fog = ComputeFogFactor(o.pos.z); return o; }
            half4 F(I i) : SV_Target
            {
                float seed = i.a.z, style = fmod(floor(seed), 3); float2 cs = style < 0.5 ? float2(2.4, 3.2) : style < 1.5 ? float2(1.6, 12.8) : float2(9.6, 3.2), gap = style < 0.5 ? float2(0.42, 0.65) : style < 1.5 ? float2(0.42, 0.25) : float2(0.2, 1.0);
                float2 q = i.a.xy / cs, id = floor(q) + seed, f = (0.5 - abs(frac(q) - 0.5)) * cs - gap; float2 aa = fwidth(i.a.xy) + 0.02;
                float h = NHash(id), on = step(style < 1.5 ? 0.62 : 0.52, h * 0.62 + NNoise(floor(q) * 0.27 + seed) * 0.5), win = smoothstep(-aa.x, aa.x, f.x) * smoothstep(-aa.y, aa.y, f.y) * step(0.01, i.a.y);
                float moon = saturate(dot(normalize(i.n), normalize(float3(0.3, 0.2, 0.9))) * 0.5 + 0.5), br = BrushUV(i.a.xy * 0.12 + seed);
                float3 c = i.col * (0.45 + 0.75 * moon) * (0.75 + 0.5 * br), glass = lerp(float3(0.012, 0.018, 0.055), float3(0.04, 0.06, 0.16), br); c = lerp(c, glass, win * 0.8);
                float k = NHash(id + 3); float3 l = k < 0.62 ? float3(0.22, 0.62, 1) : k < 0.86 ? float3(0.62, 0.80, 1) : k < 0.95 ? float3(1, 0.26, 0.72) : float3(1, 0.6, 0.25);
                c = lerp(c, l * (0.65 + 0.35 * br) * (1 - i.a.w * 0.55), win * on);
                float belt = step(0.5, NHash(seed + 0.5)) * smoothstep(0.35, 0.15, abs(frac(i.a.y / 26) - 0.5) * 26) * step(0.01, i.a.y); c += belt * (frac(seed * 0.37) > 0.5 ? float3(0.1, 0.7, 1) : float3(1, 0.2, 0.75)) * (1 - i.a.w * 0.6);
                float up = saturate((i.ws.y - 30) / 85); c = lerp(c, unity_FogColor.rgb * 1.15, saturate(max(i.a.w * (0.55 + 0.45 * saturate(1 - i.ws.y / 70)), up * 0.92)));
                return half4(Blackout(MixFog(c, i.fog), i.ws), 1);
            }
            ENDHLSL
        }
    }
}

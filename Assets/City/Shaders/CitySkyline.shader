// Far silhouettes behind the playable city. Vertex colour = layer colour (sRGB), uv0 = metres across, metres up, seed, haze.
Shader "Night/Skyline"
{
    Properties { _Haze("Haze", Vector) = (0.30,0.125,0.17,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Assets/Shaders/NightToon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Haze;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float4 a : TEXCOORD0; };
            struct I { float4 pos : SV_POSITION; float4 a : TEXCOORD0; float3 col : TEXCOORD1; float3 ws : TEXCOORD2; };
            I V(A a) { I o; o.ws = a.pos.xyz; o.pos = TransformWorldToHClip(o.ws); o.a = a.a; o.col = SRGBToLin(a.col.rgb); return o; }
            half4 F(I i) : SV_Target
            {
                float2 cs = float2(2.6, 3.4), q = i.a.xy / cs, id = floor(q) + i.a.z, f = abs(frac(q) - 0.5) * cs;
                float h = NHash(id), blockOn = NNoise(floor(q) * 0.31 + i.a.z);
                float aa = fwidth(i.a.x) + 0.02;
                float win = smoothstep(0.62 + aa, 0.62 - aa, f.x) * smoothstep(0.8 + aa, 0.8 - aa, f.y) * step(0.72, h * 0.6 + blockOn * 0.5) * saturate(3 - aa) * step(0.01, i.a.y);
                float3 c = i.col * (0.85 + 0.3 * BrushUV(i.a.xy * 0.12 + i.a.z));
                c = lerp(c, _Haze.rgb, i.a.w * saturate(1 - i.ws.y / 60));
                c = lerp(c, lerp(float3(1, 0.55, 0.2), float3(1, 0.75, 0.45), NHash(id + 3)) * (0.75 - i.a.w * 0.5), win * 0.85);
                return half4(Blackout(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}

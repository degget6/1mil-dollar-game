// The heroine's silhouette where something stands in front of her. Drawn after the crowd and before her own body, so it only stays where she is hidden.
// Drawn twice by HeroView: first grown by _Grow pixels in ink, then the icy figure itself. Nothing in the crowd is that colour, so she is found at once.
Shader "Night/SeeThrough"
{
    Properties { _Grow("Ink border px, 0 = the figure", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+400" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZTest Greater ZWrite Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "NightToon.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Grow; CBUFFER_END
            struct I { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; };
            I V(float4 p : POSITION, float3 n : NORMAL)
            {
                I o; o.ws = TransformObjectToWorld(p.xyz); o.n = TransformObjectToWorldNormal(n); o.ws += normalize(o.n) * 0.012;
                o.pos = TransformWorldToHClip(o.ws + normalize(GetCameraPositionWS() - o.ws) * 0.35); float2 e = mul((float3x3)UNITY_MATRIX_VP, o.n).xy; o.pos.xy += normalize(e + 1e-5) * _Grow * o.pos.w * 2 / _ScreenParams.xy * (_ScreenParams.y / 1080.0); return o; // 0.35 m nearer: the ground and her own feet do not count as cover
            }
            half4 F(I i) : SV_Target { if (_Grow > 0) return half4(0.012, 0.01, 0.05, 1); float f = 1 - saturate(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.ws))); return half4(lerp(float3(0.1, 0.75, 0.95), float3(1.3, 1.9, 2.0), smoothstep(0.35, 0.6, f)), 1); }
            ENDHLSL
        }
    }
}

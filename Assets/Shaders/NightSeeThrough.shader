// The heroine's silhouette where something stands in front of her. Drawn after the crowd and before her own body, so it only stays where she is hidden.
Shader "Night/SeeThrough"
{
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
            struct I { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; };
            I V(float4 p : POSITION, float3 n : NORMAL)
            {
                I o; o.ws = TransformObjectToWorld(p.xyz); o.n = TransformObjectToWorldNormal(n); o.ws += normalize(o.n) * 0.012;
                o.pos = TransformWorldToHClip(o.ws + normalize(GetCameraPositionWS() - o.ws) * 0.35); return o; // 0.35 m nearer: the ground and her own feet do not count as cover
            }
            half4 F(I i) : SV_Target { float f = 1 - saturate(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.ws))); return half4(lerp(float3(0.62, 0.24, 0.05), float3(1.5, 0.95, 0.35), smoothstep(0.35, 0.6, f)), 1); }
            ENDHLSL
        }
    }
}

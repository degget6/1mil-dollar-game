Shader "Night/Ghost"
{
    Properties { _Tint("Tint", Color) = (0.4,0.7,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "NightToon.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; CBUFFER_END
            struct I { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 ws : TEXCOORD1; };
            I V(float4 p : POSITION, float3 n : NORMAL) { I o; o.ws = TransformObjectToWorld(p.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(n); return o; }
            half4 F(I i) : SV_Target { float f = 1 - saturate(dot(normalize(i.n), normalize(GetCameraPositionWS() - i.ws))); return half4(_Tint.rgb * (0.12 + smoothstep(0.4, 0.7, f) * 0.8), 0); }
            ENDHLSL
        }
    }
}

// Painted dabs for sparks, dust and confetti. Vertex colour; alpha 0 adds light, alpha 1 covers.
Shader "Night/Particle"
{
    Properties { _Add("Additive 0..1", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "NightToon.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Add; CBUFFER_END
            struct A { float4 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct I { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            I V(A a) { I o; o.pos = TransformObjectToHClip(a.pos.xyz); o.col = a.col; o.uv = a.uv; return o; }
            half4 F(I i) : SV_Target
            {
                float2 q = i.uv * 2 - 1; float r = length(q) + (NNoise(i.uv * float2(3, 9)) - 0.5) * 0.35; float m = smoothstep(0.95, lerp(0.75, 0.2, 1 - _Add), r) * i.col.a;
                return half4(i.col.rgb * m * lerp(1, 2.2, _Add), m * (1 - _Add));
            }
            ENDHLSL
        }
    }
}

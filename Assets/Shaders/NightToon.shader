// Vertex-coloured painterly toon. Vertex colour = sRGB rgb; alpha: 1 matte, 0.5 glossy, 0 glowing.
Shader "Night/Toon"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Glow("Glow strength", Float) = 2.5
        _Rim("Rim", Range(0,2)) = 0.6
        _OutlineWidth("Outline px", Float) = 2
        _OutlineColor("Outline", Color) = (0.055,0.045,0.09,1)
        [Enum(Off,0,Back,2)] _Cull("Cull", Float) = 2
        _Flash("Hit flash", Range(0,1)) = 0
        _FlashColor("Flash colour", Color) = (1,0.35,0.25,1)
    }
    HLSLINCLUDE
    #include "NightToon.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor, _OutlineColor, _FlashColor;
        float _Glow, _Rim, _OutlineWidth, _Flash, _Cull;
    CBUFFER_END
    struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            struct I { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 col : COLOR; float fog : TEXCOORD2; float3 os : TEXCOORD3; float3 on : TEXCOORD4; };
            I V(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                I o; o.ws = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(a.n); o.col = a.col; o.fog = ComputeFogFactor(o.pos.z); o.os = a.pos.xyz; o.on = a.n; return o;
            }
            half4 F(I i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
                float3 alb = SRGBToLin(i.col.rgb) * _BaseColor.rgb;
                float glow = saturate(1 - i.col.a * 2.5), gloss = saturate(1 - abs(i.col.a - 0.5) * 4);
                float3 c = NightLit(alb, i.ws, n, v, TransformWorldToShadowCoord(i.ws), gloss, BrushWS(i.ws * 1.3, n), _Rim);
                c = lerp(Blackout(c, i.ws), alb * _Glow, glow);
                c = lerp(c, _FlashColor.rgb * 1.6, _Flash);
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" } Cull Front
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            struct I { float4 pos : SV_POSITION; float fog : TEXCOORD0; };
            I V(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a);
                I o; o.pos = TransformObjectToHClip(a.pos.xyz);
                float3 nc = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(a.n));
                float w = _OutlineWidth * min(o.pos.w, 14) * _ScreenParams.y / 1080.0;
                o.pos.xy += normalize(nc.xy + 1e-5) * w * 2 / _ScreenParams.xy * step(0.01, _OutlineWidth);
                float3 ws = TransformObjectToWorld(a.pos.xyz); float4 far = TransformWorldToHClip(ws + normalize(ws - _WorldSpaceCameraPos) * 0.02); o.pos.z = far.z / far.w * o.pos.w; // 2 cm deeper: no ink spots under the nose and the lip
                o.fog = ComputeFogFactor(o.pos.z); if (_OutlineWidth < 0.01) o.pos = float4(2, 2, 2, 1); return o;
            }
            half4 F(I i) : SV_Target { return half4(MixFog(_OutlineColor.rgb, i.fog), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            float3 _LightDirection;
            float4 V(A a) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(a);
                float3 ws = TransformObjectToWorld(a.pos.xyz);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(a.n), _LightDirection)));
            }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            float4 V(A a) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(a); return TransformObjectToHClip(a.pos.xyz); }
            half4 F(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}

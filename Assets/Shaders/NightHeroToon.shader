// The heroine of the game: Night/Toon with painted textures. Colour: rgb, alpha = gloss. Normal map gives folds and features to the light bands.
Shader "Night/HeroToon"
{
    Properties
    {
        _BaseMap("Colour, gloss", 2D) = "white" {}
        [Normal] _NormalMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _GlowMap("What shines by itself", 2D) = "black" {}
        _Rim("Rim", Range(0,2)) = 1.5
        _OutlineWidth("Outline px", Float) = 1.7
        _OutlineColor("Outline", Color) = (0.055,0.045,0.09,1)
        _Matte("Soft title sheen, weakest on dull cloth", Range(0,1)) = 0
        _Flash("Hit flash", Range(0,1)) = 0
        _FlashColor("Flash colour", Color) = (1,0.35,0.25,1)
    }
    HLSLINCLUDE
    #include "NightToon.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap); TEXTURE2D(_GlowMap);
    CBUFFER_START(UnityPerMaterial)
        float4 _OutlineColor, _FlashColor; float _Rim, _OutlineWidth, _Flash, _Matte;
    CBUFFER_END
    float _TitleLight; // 1 on the title screen, set by Game
    struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; };
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            struct I { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; float2 uv : TEXCOORD3; float fog : TEXCOORD4; };
            I V(A a) { I o; o.ws = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(a.n); o.t = float4(TransformObjectToWorldDir(a.t.xyz), a.t.w * GetOddNegativeScale()); o.uv = a.uv; o.fog = ComputeFogFactor(o.pos.z); return o; }
            half4 F(I i, bool face : SV_IsFrontFace) : SV_Target
            {
                float3 ng = normalize(i.n), tn = normalize(i.t.xyz), bn = cross(ng, tn) * i.t.w; float3 q = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv)); float3 n = normalize(lerp(ng, normalize(tn * q.x + bn * q.y + ng * q.z), 0.6)); if (!face) { n = -n; ng = -ng; }
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); float3 v = normalize(GetCameraPositionWS() - i.ws);
                float3 c = NightLit(tex.rgb, i.ws, n, v, TransformWorldToShadowCoord(i.ws), smoothstep(0.4, 0.75, tex.a) * 0.3, BrushUV(i.uv * 40), 0);
                float rf = pow(1 - saturate(dot(ng, v)), 2) * (0.35 + 0.65 * saturate(dot(ng, _MainLightPosition.xyz) * 0.5 + 0.5)); c += _Rim * smoothstep(0.22, 0.62, rf) * _MainLightColor.rgb * 0.38 * lerp(0.3, 1, saturate(dot(tex.rgb, 1))) * lerp(1, tex.rgb, 0.6); // the rim ignores the folds, or they turn into white stripes; weak on black cloth
                // two soft lamps of the title screen, cool from the left and warm from the right, and a sheen on the folds: black leather needs them, hair, skin and coloured cloth hardly
                float edge = pow(1 - saturate(dot(n, v)), 1.6), right = dot(n, UNITY_MATRIX_V[0].xyz) * 0.5 + 0.5; float3 lamp = normalize(mul(normalize(float3(-0.45, 0.65, 0.6)), (float3x3)UNITY_MATRIX_V));
                c += _TitleLight * lerp(1, lerp(0.3, 0.45, smoothstep(0.5, 0.75, tex.a)), _Matte) * lerp(0.85, 0.12, smoothstep(0.006, 0.02, max(tex.r, max(tex.g, tex.b)))) * (smoothstep(0.12, 0.7, edge) * lerp(float3(0.20, 0.27, 0.50), float3(0.55, 0.30, 0.16), smoothstep(0.35, 0.65, right)) + pow(saturate(dot(n, normalize(lamp + v))), lerp(28, 15, _Matte)) * float3(0.42, 0.44, 0.55));
                c += SAMPLE_TEXTURE2D(_GlowMap, sampler_BaseMap, i.uv).rgb * 1.5;
                // the flash keeps the shading, or she turns into a red cut-out
                c = lerp(c, _FlashColor.rgb * (0.4 + 1.6 * dot(c, 0.333)), saturate(_Flash * 1.6)); return half4(MixFog(c, i.fog), 1);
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
            struct I { float4 pos : SV_POSITION; float fog : TEXCOORD0; };
            I V(A a)
            {
                I o; o.pos = TransformObjectToHClip(a.pos.xyz); float3 nc = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(a.n)); float w = _OutlineWidth * min(o.pos.w, 14) * _ScreenParams.y / 1080.0;
                o.pos.xy += normalize(nc.xy + 1e-5) * w * 2 / _ScreenParams.xy; float3 ws = TransformObjectToWorld(a.pos.xyz); float4 far = TransformWorldToHClip(ws + normalize(ws - _WorldSpaceCameraPos) * 0.025); o.pos.z = far.z / far.w * o.pos.w; o.fog = ComputeFogFactor(o.pos.z); return o;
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
            float3 _LightDirection;
            float4 V(A a) : SV_POSITION { float3 ws = TransformObjectToWorld(a.pos.xyz); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(a.n), _LightDirection))); }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float4 V(A a) : SV_POSITION { return TransformObjectToHClip(a.pos.xyz); }
            half4 F(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}

// Same look as Night/Toon for the zombie crowd: poses come from a texture, one draw per type. Vertex colour = sRGB rgb; alpha: 1 matte, 0.5 glossy, 0 glowing.
Shader "Night/Crowd"
{
    Properties
    {
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Glow("Glow strength", Float) = 2.5
        _Rim("Rim", Range(0,2)) = 0.6
        _OutlineWidth("Outline px", Float) = 2
        _OutlineColor("Outline", Color) = (0.055,0.045,0.09,1)
        _Flash("Hit flash", Range(0,1)) = 0
        _FlashColor("Flash colour", Color) = (1,0.95,0.8,1)
        [HideInInspector] _A2C("Soft edges", Float) = 1
        [NoScaleOffset] _BaseMap("Picture (with _SKIN)", 2D) = "white" {}
        [NoScaleOffset] _PosTex("Poses", 2D) = "black" {}
        [NoScaleOffset] _NrmTex("Normals", 2D) = "black" {}
    }
    HLSLINCLUDE
    #include "NightToon.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor, _OutlineColor, _FlashColor;
        float _Glow, _Rim, _OutlineWidth, _Flash, _A2C;
    CBUFFER_END
    TEXTURE2D(_PosTex); TEXTURE2D(_NrmTex); TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    // _Anim: row a, row b, blend, hit flash. _Look: rgb tint, a = dissolve 0..1, below 0 = see-through amount
    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Anim)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Look)
    UNITY_INSTANCING_BUFFER_END(Props)
    struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float2 uv : TEXCOORD0; uint id : SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID };
    void Pose(inout A a)
    {
        float4 k = UNITY_ACCESS_INSTANCED_PROP(Props, _Anim);
        int3 pa = int3(a.id, k.x, 0), pb = int3(a.id, k.y, 0);
        a.pos.xyz = LOAD_TEXTURE2D(_PosTex, pa.xy).xyz; a.n = LOAD_TEXTURE2D(_NrmTex, pa.xy).xyz;
        UNITY_BRANCH if (k.z > 0) { a.pos.xyz = lerp(a.pos.xyz, LOAD_TEXTURE2D(_PosTex, pb.xy).xyz, k.z); a.n = normalize(lerp(a.n, LOAD_TEXTURE2D(_NrmTex, pb.xy).xyz, k.z)); } // the far ones stand in whole baked poses
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } AlphaToMask [_A2C]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_local_fragment _ _SOLID // whole bodies: no holes, so the chip skips everything hidden behind others
            #pragma shader_feature_local_fragment _ _SKIN // painted by a picture, not by the colours of the vertices
            #pragma multi_compile_fog
            struct I { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 col : COLOR; float fog : TEXCOORD2; float4 look : TEXCOORD3; float flash : TEXCOORD4; float2 uv : TEXCOORD5; };
            I V(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a); Pose(a);
                I o; o.ws = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(a.n); o.col = a.col; o.fog = ComputeFogFactor(o.pos.z); o.look = UNITY_ACCESS_INSTANCED_PROP(Props, _Look); o.flash = UNITY_ACCESS_INSTANCED_PROP(Props, _Anim).w; o.uv = a.uv; return o;
            }
            half4 F(I i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
                float3 alb = SRGBToLin(i.col.rgb) * _BaseColor.rgb * i.look.rgb;
            #ifdef _SKIN
                alb *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
            #endif
            #ifdef _SOLID
                float gone = 0, see = 1, dis = 1;
            #else
                float gone = max(i.look.a, 0), see = SmoothAlpha(1 + min(i.look.a, 0), i.pos.xy), dis = BrushWS(i.ws * 3, n) - gone * 1.1; clip(min(dis, see - 0.02));
            #endif
                float glow = saturate(1 - i.col.a * 2.5), gloss = saturate(1 - abs(i.col.a - 0.5) * 4);
                float3 c = NightLit(alb, i.ws, n, v, TransformWorldToShadowCoord(i.ws), gloss, BrushWS(i.ws * 1.3, n), _Rim);
                c = lerp(Blackout(c, i.ws), alb * _Glow, glow);
                float edge = 1 - saturate(dot(n, v)); c = lerp(c, c * 0.7 + _FlashColor.rgb * (0.06 + 0.9 * smoothstep(0.4, 0.8, edge)), i.flash); // a hit lights the edges, the body keeps its colours
                c += step(dis, 0.07) * step(0.001, gone) * float3(0.8, 2.2, 0.25) * step(3.3, distance(GetCameraPositionWS(), i.ws));
                return half4(MixFog(c, i.fog), see);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" } Cull Front AlphaToMask [_A2C]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile_local_fragment _ _SOLID
            struct I { float4 pos : SV_POSITION; float fog : TEXCOORD0; float dis : TEXCOORD1; };
            I V(A a)
            {
                UNITY_SETUP_INSTANCE_ID(a); Pose(a);
                I o; o.pos = TransformObjectToHClip(a.pos.xyz);
                float3 nc = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(a.n));
                float w = _OutlineWidth * min(o.pos.w, 14) * saturate((34 - o.pos.w) / 12) * // gone by 34 m, where CrowdView stops drawing it
                    _ScreenParams.y / 1080.0;
                o.pos.xy += normalize(nc.xy + 1e-5) * w * 2 / _ScreenParams.xy * step(0.01, _OutlineWidth);
                o.fog = ComputeFogFactor(o.pos.z); o.dis = UNITY_ACCESS_INSTANCED_PROP(Props, _Look).a; return o;
            }
            half4 F(I i) : SV_Target
            {
            #ifdef _SOLID
                return half4(MixFog(_OutlineColor.rgb, i.fog), 1);
            #endif
                float see = 1 + min(i.dis, 0) * 3; clip(min(0.05 - i.dis, see - 0.02)); return half4(MixFog(_OutlineColor.rgb, i.fog), see);
            }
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
                UNITY_SETUP_INSTANCE_ID(a); Pose(a); float3 root = TransformObjectToWorld(float3(0, 0, 0)); a.pos.y *= saturate((36 - distance(root.xz, _HeroPos.xz)) / 8); // far shadows sink into the street, CrowdView stops drawing them at 36 m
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
            float4 V(A a) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(a); Pose(a); return TransformObjectToHClip(a.pos.xyz); }
            half4 F(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}

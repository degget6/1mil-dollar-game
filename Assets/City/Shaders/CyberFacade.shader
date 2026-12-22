// Procedural painted walls with windows. uv0 = window cells, floors, seed, kind; uv1 = cell size in metres, lit share, bay type.
Shader "Night/CyberFacade"
{
    Properties { _Glow("Glow strength", Float) = 2 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "CityLit.hlsl"
            #include "CyberFacade.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex VShadow
            #pragma fragment FDepth
            #include "CityLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex VDepth
            #pragma fragment FDepth
            #include "CityLit.hlsl"
            ENDHLSL
        }
    }
}

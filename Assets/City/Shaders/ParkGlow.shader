// Everything additive in one material: neon letters, halos round lamps, light cones.
// uv0 = uv, kind (0 letters, 1 billboard halo, 2 cone, 3 flat soft quad), strength; uv1.x = halo size
// Glow of the old park: the same as Night/CityGlow, but every fourth halo flickers like a dying bulb.
Shader "Night/ParkGlow"
{
    Properties { _Glyphs("Letters: r sharp, g soft", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_fog
            #include "Assets/Shaders/NightToon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Glyphs_ST;
            CBUFFER_END
            TEXTURE2D(_Glyphs); SAMPLER(sampler_Glyphs);
            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 col : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; };
            struct I { float4 pos : SV_POSITION; float4 a : TEXCOORD0; float3 col : TEXCOORD1; float fog : TEXCOORD2; float3 ws : TEXCOORD3; float3 n : TEXCOORD4; };
            I V(A a)
            {
                I o; o.ws = TransformObjectToWorld(a.pos.xyz);
                float live = 1; if (a.a.z > 0.5 && a.a.z < 1.5)
                {   // all four corners share the centre, so they agree
                    float h = NHash(floor(o.ws.xz * 7) + 0.5), t = _Time.y * (0.7 + h * 2); if (h > 0.75) live = lerp(0.12, 1, step(0.3, NNoise(float2(floor(t * 9) * 0.37, h * 90)))) * (0.85 + 0.15 * sin(t * 40));
                    float3 r = UNITY_MATRIX_V[0].xyz, u = UNITY_MATRIX_V[1].xyz;
                    o.ws += (r * a.a.x + u * a.a.y) * a.b.x + normalize(GetCameraPositionWS() - o.ws) * a.b.x * 0.45;
                }
                o.pos = TransformWorldToHClip(o.ws); o.a = a.a; o.col = SRGBToLin(a.col.rgb) * a.a.w * live; o.fog = ComputeFogFactor(o.pos.z); o.n = a.n; return o;
            }
            half4 F(I i) : SV_Target
            {
                float k; float3 c = i.col; float side = ddx(i.a.x);
                if (i.a.z < 0.5)
                {
                    float2 g = SAMPLE_TEXTURE2D(_Glyphs, sampler_Glyphs, i.a.xy).rg;
                    float core = smoothstep(0.35, 0.6, g.r);
                    c = c * (core * 1.25 + g.g * 0.55) + core * 0.22 * dot(c, 0.33); k = step(0, side); // from behind letters would read backwards
                }
                else if (i.a.z < 1.5) { float r = saturate(1 - length(i.a.xy)); k = r * r * r * 0.72; }
                else if (i.a.z < 2.5)
                {
                    float3 v = normalize(GetCameraPositionWS() - i.ws);
                    float e = abs(dot(normalize(i.n), v)); k = e * e * (1 - i.a.y) * (1 - i.a.y) * (0.8 + 0.4 * BrushUV(i.ws.xy + i.ws.z));
                }
                else { float2 q = 1 - abs(i.a.xy * 2 - 1); k = smoothstep(0, 1, q.x) * smoothstep(0, 1, q.y); }
                float3 cam = GetCameraPositionWS(), ab = _HeroPos.xyz + float3(0, 1.1, 0) - cam; float t = saturate(dot(i.ws - cam, ab) / max(dot(ab, ab), 0.01));
                k *= smoothstep(1.2, 2.6 + 1.9 * smoothstep(0.95, 0.7, t) * smoothstep(3.8, 5.5, length(ab)), length(i.ws - cam)) * lerp(1, smoothstep(0.6, 1.8, length(i.ws - cam - ab * t)), smoothstep(0.95, 0.85, t)); // same rule as SeeThrough in CityLit.hlsl
                c *= k;
                c = Blackout(MixFogColor(c, 0, i.fog), i.ws);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

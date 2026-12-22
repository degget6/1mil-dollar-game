// The heroine on the title screen: painted textures, soft skin, silky hair, shiny trousers. Her own three lamps come from MenuHero.cs, the city light does not touch her.
Shader "Night/HeroMenu"
{
    Properties
    {
        _BaseMap("Colour", 2D) = "white" {}
        [Normal] _NormalMap("Normal", 2D) = "bump" {}
        _MaskMap("AO, smoothness, metal or thinness, key light", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Mode("0 cloth, 1 skin, 2 hair, 3 eye, 4 ink, 5 glass", Float) = 0
        [Enum(Off,0,Back,2)] _Cull("Cull", Float) = 2
        _A2C("Alpha to mask", Float) = 0
        _ZW("Depth write", Float) = 1
        _Src("Src", Float) = 1
        _Dst("Dst", Float) = 0
    }
    HLSLINCLUDE
    #include "NightToon.hlsl"
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap); TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
    CBUFFER_START(UnityPerMaterial)
        float4 _Tint; float _Mode, _Cull, _A2C, _ZW, _Src, _Dst;
    CBUFFER_END
    float4 _HKeyDir, _HKeyCol, _HRimDir, _HRimCol, _HFillDir, _HFillCol, _HSky, _HGround; // set by MenuHero.cs, directions point to the lamp
    struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; float4 col : COLOR; };
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Forward" Tags { "LightMode"="UniversalForward" } Cull [_Cull] AlphaToMask [_A2C] ZWrite [_ZW] Blend [_Src] [_Dst]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            struct I { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 t : TEXCOORD2; float2 uv : TEXCOORD3; float4 col : COLOR; };
            I V(A a) { I o; o.ws = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(a.n); o.t = float4(TransformObjectToWorldDir(a.t.xyz), a.t.w * GetOddNegativeScale()); o.uv = a.uv; o.col = a.col; return o; }
            float GGX(float3 n, float3 v, float3 l, float r)
            {
                float3 h = normalize(l + v); float a = r * r, a2 = a * a, nh = saturate(dot(n, h)), nl = saturate(dot(n, l)), lh = saturate(dot(l, h)); float d = nh * nh * (a2 - 1) + 1.00001;
                return a2 / (d * d * max(0.1, lh * lh) * (a * 4 + 2)) * nl;
            }
            // What shines back from the night around her: violet above, warm street behind, two long lamps that draw the stripes on the trousers.
            float3 Around(float3 r, float rough)
            {
                float k = rough * 0.55 + 0.04; float3 c = lerp(_HGround.rgb, _HSky.rgb, smoothstep(-0.5, 0.6, r.y));
                float3 side = normalize(cross(float3(0, 1, 0), _HKeyDir.xyz)); float x = dot(r, side), z = dot(r, normalize(float3(_HKeyDir.x, 0, _HKeyDir.z)));
                c += _HKeyCol.rgb * 0.50 * smoothstep(0.16 + k, 0.10 - k * 0.3, abs(x + 0.12)) * smoothstep(0.1, 0.5, z) * smoothstep(-0.75, -0.2, r.y);
                float x2 = dot(r, normalize(cross(float3(0, 1, 0), _HRimDir.xyz))), z2 = dot(r, normalize(float3(_HRimDir.x, 0, _HRimDir.z))); c += _HRimCol.rgb * 0.45 * smoothstep(0.34 + k, 0.20 - k * 0.3, abs(x2)) * smoothstep(0.0, 0.6, z2);
                return c;
            }
            float Lum(float3 c) { return dot(c, float3(0.3, 0.6, 0.1)); }
            half4 F(I i, bool face : SV_IsFrontFace) : SV_Target
            {
                float3 v = normalize(GetCameraPositionWS() - i.ws), ng = normalize(i.n); if (!face) ng = -ng;
                float3 tn = normalize(i.t.xyz), bn = cross(ng, tn) * i.t.w * (face ? 1 : -1); float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 kl = _HKeyDir.xyz, rl = _HRimDir.xyz, fl = _HFillDir.xyz;
                if (_Mode > 4.5) // glass: only what it mirrors
                {
                    float3 r = reflect(-v, ng); float f = 0.05 + 0.6 * pow(1 - saturate(dot(ng, v)), 4); float g = GGX(ng, v, kl, 0.12); return half4((Around(r, 0.05) * f + _HKeyCol.rgb * g * 0.04), 0.06);
                }
                if (_Mode > 3.5) return half4(_Tint.rgb * (0.6 + 0.8 * saturate(dot(ng, kl))) + _HSky.rgb * 0.02, 1); // the orange rim would turn black brows brown
                if (_Mode > 2.5) // eyes: soft ball, clear cornea with the lamp and the sky in it
                {
                    float ao = i.col.r, sh = lerp(0.65, 1, i.col.a); float3 el = normalize(kl + v * 0.7); /* pulled to the viewer, so the lamp sits on the iris */ float d = saturate(dot(ng, kl) * 0.5 + 0.5); float3 c = tex.rgb * (_HKeyCol.rgb * d * sh * 0.62 + _HFillCol.rgb * saturate(dot(ng, fl) * 0.5 + 0.5) + _HSky.rgb * 0.6) * lerp(0.6, 1, ao);
                    float3 up = float3(0, 1, 0), sd = normalize(cross(up, v)); float3 r = reflect(-v, ng); float2 w = float2(dot(r, normalize(cross(up, el))), r.y - el.y - 0.05); float lamp = smoothstep(0.25, 0.19, abs(w.x)) * smoothstep(0.31, 0.24, abs(w.y)) * step(0, dot(r, kl));
                    c += _HKeyCol.rgb * lamp * 1.6 + _HRimCol.rgb * smoothstep(0.955, 0.985, dot(r, normalize(fl * float3(1, 0.4, 1) - up * 0.2))) * 0.10; return half4(c, 1);
                }
                if (_Mode > 1.5) // hair: two silky bands that slide along the strands
                {
                    float a = tex.a; clip(a - 0.18); float ao = i.col.r, sh = lerp(0.25, 1, smoothstep(0.1, 0.8, i.col.a)); float s = tex.r - 0.32 + (i.col.g - 0.5) * 0.18; float3 st = normalize(bn);
                    float3 t1 = normalize(st + ng * (0.10 + s * 0.30)), t2 = normalize(st + ng * (-0.12 + s * 0.40)); float3 alb = lerp(float3(0.0032, 0.0028, 0.0044), float3(0.0115, 0.0105, 0.0165), saturate(tex.r * 1.2)) * (0.75 + 0.5 * i.col.g); alb = lerp(alb, float3(0.005, 0.022, 0.105) * (0.4 + tex.r), step(0.02, i.col.g) * step(frac(i.col.g * 7.3), 0.09)); // a few blue locks
                    float3 hk = normalize(kl + v), hr = normalize(rl + v), hf = normalize(fl + v); 
                    #define KK(t,h,p) pow(saturate(sqrt(saturate(1 - dot(t, h) * dot(t, h)))), p)
                    float nk = saturate(dot(ng, kl) * 0.75 + 0.25), nr = saturate(dot(ng, rl) * 0.7 + 0.3); float3 c = alb * (_HKeyCol.rgb * nk * sh + _HSky.rgb * 2 + _HFillCol.rgb * saturate(dot(ng, fl) * 0.5 + 0.5)) * lerp(0.5, 1, ao);
                    float3 cool = float3(0.36, 0.42, 0.66); c += _HKeyCol.rgb * cool * (KK(t1, hk, 220) * 0.21 + KK(t2, hk, 60) * 0.018) * nk * sh * ao * (0.45 + tex.r * 1.5);
                    float3 rc = lerp(_HRimCol.rgb, Lum(_HRimCol.rgb) * float3(0.62, 0.74, 1.15), 0.75); /* an orange rim turns black hair brown */ c += rc * (KK(t1, hr, 60) * 0.06 + 0.06 * pow(1 - saturate(dot(ng, v)), 3)) * nr * (0.4 + tex.r) + _HFillCol.rgb * cool * KK(t2, hf, 70) * 0.15 * ao * (0.4 + tex.r);
                    float3 r = reflect(-v, normalize(ng + st * (s * 0.35))); c += cool * _HSky.rgb * smoothstep(0.35, 0.85, r.y) * 0.10 * ao; return half4(c, saturate((a - 0.18) / 0.35));
                }
                float4 m = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv); float3 q = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv)); float3 n = normalize(tn * q.x + bn * q.y + ng * q.z);
                float brush = BrushUV(i.uv * 34) - 0.5; float ao = m.r, sh = smoothstep(0.06, 0.85, m.a), nv = saturate(dot(n, v)), fr = pow(1 - nv, 5);
                if (_Mode > 0.5) // skin: light sinks in, so red spreads further than blue and shadow edges glow
                {
                    float rough = 1 - m.g, thin = m.b; float3 soft = normalize(lerp(n, ng, 0.65)), sn = normalize(lerp(n, ng, 0.5)); // broad soft shine, no wet dots on the nose
                    float3 ndl = float3(dot(soft, kl), dot(lerp(soft, n, 0.6), kl), dot(n, kl)) + brush * 0.05; float3 w = float3(0.42, 0.24, 0.17) * (0.7 + thin * 0.6); float3 d = saturate((ndl + w) / (1 + w)); d *= lerp(pow(max(sh, 1e-3), float3(0.55, 0.95, 1.1)), 1, 0.04);
                    float3 c = _HKeyCol.rgb * d + _HFillCol.rgb * saturate(dot(soft, fl) * 0.55 + 0.45) * lerp(0.4, 1, ao) + lerp(_HGround.rgb, _HSky.rgb, n.y * 0.5 + 0.5) * pow(max(ao, 1e-3), float3(0.8, 1.15, 1.25));
                    c += _HRimCol.rgb * saturate((dot(soft, rl) + 0.25) / 1.25) * 0.55 * lerp(0.35, 1, ao) + _HKeyCol.rgb * float3(0.9, 0.22, 0.10) * thin * pow(saturate(dot(v, -rl)), 2) * 0.10; c *= tex.rgb;
                    c += _HKeyCol.rgb * sh * (GGX(sn, v, kl, rough) * 0.030) + _HRimCol.rgb * (GGX(sn, v, rl, rough) * 0.016 + 0.32 * pow(1 - nv, 3) * saturate(dot(n, rl) + 0.35)) * ao + Around(reflect(-v, sn), rough) * (0.028 + fr * 0.25) * ao * 0.5; return half4(c, 1);
                }
                {
                    float rough = max(1 - m.g, 0.07) , metal = m.b; float nk = dot(n, kl) + brush * 0.10; float d = saturate((nk + 0.12) / 1.12) * lerp(sh, 1, 0.05); float3 f0 = lerp(0.04, tex.rgb, metal); float black = smoothstep(0.045, 0.012, Lum(tex.rgb)) * (1 - metal); float3 cold = float3(0.66, 0.78, 1.15); /* black leather mirrors cold light, or the warm lamps turn it brown */ float3 c = _HKeyCol.rgb * d + _HFillCol.rgb * saturate(dot(n, fl) * 0.6 + 0.4) * ao + lerp(_HGround.rgb, _HSky.rgb, n.y * 0.5 + 0.5) * ao + _HRimCol.rgb * saturate(dot(n, rl) * 0.8 + 0.2) * 0.45 * ao;
                    c *= tex.rgb * (1 - metal * 0.85); float3 body = c; c += f0 * (_HKeyCol.rgb * GGX(n, v, kl, rough) * sh * 0.8 + _HRimCol.rgb * GGX(n, v, rl, rough) * 0.8 * ao + _HFillCol.rgb * GGX(n, v, fl, rough) * ao);
                    c += Around(reflect(-v, n), rough) * (f0 + (1 - rough) * fr * 0.6) * lerp(0.45, 2.4, saturate(m.g * 1.6 - 0.5)) * ao; c += _HRimCol.rgb * 0.16 * pow(1 - nv, 3) * saturate(dot(n, rl) + 0.4) * ao * (1 - metal); float3 shine = c - body; c = body + lerp(shine, Lum(shine) * cold, black * 0.85); return half4(c, 1);
                }
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            float3 _LightDirection;
            float4 V(A a) : SV_POSITION { float3 ws = TransformObjectToWorld(a.pos.xyz); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(a.n), _LightDirection))); }
            half4 F() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}

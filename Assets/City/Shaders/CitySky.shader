// Painted night sky: slanted strokes over a violet gradient, warm city glow, sparse stars, one huge moon.
Shader "Night/Sky"
{
    Properties
    {
        _Top("Zenith", Color) = (0.102,0.094,0.22,1)
        _Mid("Middle", Color) = (0.29,0.173,0.369,1)
        _Hor("Horizon glow", Color) = (0.80,0.42,0.40,1)
        _MoonCol("Moon", Color) = (1,0.914,0.722,1)
        _MoonRadius("Moon radius, degrees", Float) = 8.5
        _Halo("Moon halo", Vector) = (0.62,0.36,0.30,0)
        _CloudA("Cloud, dark", Vector) = (0.20,0.085,0.20,0)
        _CloudB("Cloud, lit", Vector) = (0.62,0.30,0.27,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Assets/Shaders/NightToon.hlsl"
            float3 _MoonDir;
            CBUFFER_START(UnityPerMaterial)
                float4 _Top, _Mid, _Hor, _MoonCol, _Halo, _CloudA, _CloudB; float _MoonRadius;
            CBUFFER_END
            struct I { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            I V(float4 p : POSITION) { I o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            // one layer of flat brush marks. returns alpha, tone in t
            float Marks(float2 p, float2 size, float seed, float amount, out float t)
            {
                p.y += p.x * 0.33 + 0.06 * sin(p.x * 2.1 + seed);                       // slant and bend
                float2 q = p / size; float row = floor(q.y); q.x += NHash(float2(row, seed)) * 7;
                float2 id = float2(floor(q.x), row); float2 f = frac(q);
                float h = NHash(id + seed), h2 = NHash(id + seed + 13.1);
                float l = 0.25 + 0.3 * h2, c = 0.5 + (h - 0.5) * 0.3, th = 0.28 + 0.2 * h;
                float rag = (NNoise(float2(p.x * 40, p.y * 300)) - 0.5) * 0.10;
                float m = smoothstep(0.03, 0, abs(f.x - c) - l + rag * 0.6) * smoothstep(0.10, 0, abs(f.y - 0.5) - th + rag);
                t = h2; return m * step(1 - amount, h) * (0.35 + 0.65 * NHash(id + seed + 5));
            }
            half4 F(I i) : SV_Target
            {
                float3 d = normalize(i.d); float az = atan2(d.x, d.z), el = asin(clamp(d.y, -1, 1));
                float y = saturate(el / 1.1);
                float seam = smoothstep(3.14, 2.9, abs(az)) * smoothstep(1.35, 1.0, el);
                float wob = (BrushUV(float2(az * 3, el * 6)) - 0.5) * 0.16;
                float3 hor = _Hor.rgb, c = lerp(hor, _Mid.rgb, smoothstep(0.0, 0.40, y + wob * 0.6));
                c = lerp(c, _Top.rgb, smoothstep(0.34, 0.95, y + wob));
                float t, a;
                a = Marks(float2(az, el), float2(0.62, 0.060), 1.7, 0.55, t) * seam;
                c = lerp(c, t > 0.6 ? c * 1.35 + 0.012 : t > 0.3 ? c * 0.72 : lerp(c, hor, 0.35), a * 0.55);
                a = Marks(float2(az, el) + 3.3, float2(0.36, 0.034), 4.1, 0.5, t) * seam;
                c = lerp(c, t > 0.55 ? c * 1.45 + float3(0.012, 0.012, 0.03) : t > 0.35 ? c * 0.7 : lerp(c, hor * 0.9, 0.3), a * 0.55);
                a = Marks(float2(az, el) + 7.1, float2(0.20, 0.016), 8.3, 0.4, t) * seam;
                c = lerp(c, t > 0.5 ? c * 1.6 + float3(0.02, 0.018, 0.04) : c * 0.75, a * 0.45);
                // stars
                float2 sp = float2(az * cos(el), el) * 26; float2 sid = floor(sp); float sh = NHash(sid + 0.37);
                float2 sc = frac(sp) - 0.5 - (float2(NHash(sid + 7), NHash(sid + 9)) - 0.5) * 0.7;
                float star = smoothstep(0.05 + 0.05 * frac(sh * 91), 0.02, length(sc)) * step(0.80, sh) * smoothstep(0.22, 0.6, el);
                c += star * float3(1, 0.86, 0.66) * (0.35 + 0.6 * frac(sh * 37));
                // moon
                float3 md = normalize(_MoonDir), mr = normalize(cross(float3(0, 1, 0), md)), mu = cross(md, mr);
                float ca = dot(d, md); float2 m = float2(dot(d, mr), dot(d, mu)) / max(ca, 0.05) / tan(radians(_MoonRadius)); float r = ca > 0 ? length(m) : 99;
                float halo = exp(-max(r - 1, 0) * 1.5) * 0.42 + 0.16 * smoothstep(2.6 + wob * 3, 2.35 + wob * 3, r) + 0.12 * smoothstep(1.65 + wob * 3, 1.5 + wob * 3, r);
                c += halo * _Halo.rgb * (0.85 + wob);
                float aa = fwidth(r) + 0.004;
                float disc = smoothstep(1 + aa, 1 - aa, r + (NNoise(float2(atan2(m.y, m.x) * 9, 1)) - 0.5) * 0.012);
                float mb = BrushUV(m * 2.2);
                float3 mc = _MoonCol.rgb * (1.02 + 0.30 * (mb - 0.5));
                float maria = 0; 
                float3 cr[9] = { float3(-0.35, 0.35, 0.34), float3(0.12, 0.48, 0.22), float3(-0.50, -0.12, 0.24), float3(0.38, 0.08, 0.27), float3(-0.05, -0.02, 0.17), float3(0.22, -0.45, 0.15), float3(-0.30, -0.58, 0.12), float3(0.62, -0.30, 0.10), float3(0.58, 0.45, 0.12) };
                float rag = (NNoise(m * 7) - 0.5) * 0.12 + (mb - 0.5) * 0.10;
                [unroll] for (int k = 0; k < 9; k++) { float q = length((m - cr[k].xy) * float2(1, 1.12)) - cr[k].z + rag; maria = max(maria, smoothstep(0.03, -0.03, q) * (k < 5 ? 0.8 : 1)); }
                float rim = 0; [unroll] for (int j = 5; j < 9; j++) { float q = abs(length(m - cr[j].xy) - cr[j].z - 0.03 + rag * 0.3); rim = max(rim, smoothstep(0.03, 0.01, q)); }
                mc = lerp(mc, mc * float3(0.80, 0.70, 0.66), maria * 0.75); mc += rim * 0.06;
                mc *= lerp(float3(0.70, 0.60, 0.72), 1, smoothstep(-1.25, -0.1, dot(m, float2(0.55, 0.55)) + (mb - 0.5) * 0.3));
                c = lerp(c, mc * 1.45, disc);
                // cloud strokes over the moon
                float cl = 0;
                float2 cp[6] = { float2(-0.75, -0.42), float2(0.55, -0.62), float2(0.85, 0.12), float2(-1.35, -0.05), float2(0.15, -0.86), float2(1.5, -0.4) };
                [unroll] for (int s = 0; s < 6; s++)
                {
                    float2 q = m - cp[s]; q.y += q.x * 0.10 + 0.05 * sin(q.x * 2.4 + s);
                    float len = 0.75 + 0.25 * (s % 3), th = 0.055 + 0.02 * (s % 2);
                    float e = smoothstep(len, len * 0.55, abs(q.x)) * smoothstep(0.045, 0, abs(q.y) - th * (1 - 0.5 * abs(q.x) / len) + (NNoise(float2(q.x * 5, q.y * 40 + s)) - 0.5) * 0.06);
                    cl = max(cl, e * (0.62 + 0.2 * (s % 2)));
                }
                float3 cc = lerp(_CloudA.rgb, _CloudB.rgb, smoothstep(0.8, -0.3, r - 0.6) * 0.6 + 0.2);
                c = lerp(c, cc, cl * smoothstep(3, 2, r));
                c = lerp(c, hor * 0.55, smoothstep(0.02, -0.25, el));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

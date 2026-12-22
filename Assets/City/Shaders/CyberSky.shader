// Night over the future city: blue-violet haze lit by neon from below, flat brush marks, a cold moon with a thin ring of lights round it.
Shader "Night/CyberSky"
{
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
            struct I { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            I V(float4 p : POSITION) { I o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Marks(float2 p, float2 size, float seed, float amount, out float t)
            {
                p.y += p.x * 0.12 + 0.05 * sin(p.x * 2.1 + seed); float2 q = p / size; float row = floor(q.y); q.x += NHash(float2(row, seed)) * 7; float2 id = float2(floor(q.x), row), f = frac(q);
                float h = NHash(id + seed), h2 = NHash(id + seed + 13.1), rag = (NNoise(float2(p.x * 40, p.y * 300)) - 0.5) * 0.10; t = h2;
                return smoothstep(0.03, 0, abs(f.x - 0.5) - 0.25 - 0.2 * h2 + rag * 0.6) * smoothstep(0.10, 0, abs(f.y - 0.5) - 0.28 - 0.2 * h + rag) * step(1 - amount, h);
            }
            half4 F(I i) : SV_Target
            {
                float3 d = normalize(i.d); float az = atan2(d.x, d.z), el = asin(clamp(d.y, -1, 1)), seam = smoothstep(3.14, 2.9, abs(az)) * smoothstep(1.35, 1.0, el), wob = (BrushUV(float2(az * 3, el * 6)) - 0.5) * 0.16, y = saturate(el / 1.1), t, a;
                float3 hor = lerp(float3(0.052, 0.075, 0.26), float3(0.20, 0.055, 0.27), 0.5 + 0.5 * sin(az * 2 + 0.8)), c = lerp(hor, float3(0.030, 0.034, 0.135), smoothstep(0.02, 0.42, y + wob * 0.6)); c = lerp(c, float3(0.009, 0.011, 0.045), smoothstep(0.34, 0.95, y + wob));
                a = Marks(float2(az, el), float2(0.62, 0.060), 1.7, 0.55, t) * seam; c = lerp(c, t > 0.6 ? c * 1.5 + 0.006 : t > 0.3 ? c * 0.72 : lerp(c, hor, 0.4), a * 0.5);
                a = Marks(float2(az, el) + 3.3, float2(0.36, 0.034), 4.1, 0.5, t) * seam; c = lerp(c, t > 0.55 ? c * 1.5 + float3(0.004, 0.012, 0.03) : c * 0.7, a * 0.5);
                float2 sp = float2(az * cos(el), el) * 26, sid = floor(sp), sc = frac(sp) - 0.5; float sh = NHash(sid + 0.37); c += smoothstep(0.07, 0.02, length(sc)) * step(0.86, sh) * smoothstep(0.3, 0.7, el) * float3(0.6, 0.8, 1) * 0.6;
                float3 md = normalize(_MoonDir), mr = normalize(cross(float3(0, 1, 0), md)), mu = cross(md, mr); float ca = dot(d, md); float2 m = float2(dot(d, mr), dot(d, mu)) / max(ca, 0.05) / tan(radians(8.0)); float r = ca > 0 ? length(m) : 99, aa = fwidth(m.x) + 0.004;
                c += float3(0.16, 0.26, 0.55) * (exp(-max(r - 1, 0) * 1.3) * 0.5 + 0.14 * smoothstep(2.4 + wob * 3, 2.2 + wob * 3, r));
                float mb = BrushUV(m * 2.2), dark = smoothstep(0.42, 0.62, NNoise(m * 2.3 + 5) + (mb - 0.5) * 0.4); float3 mc = lerp(float3(0.62, 0.80, 1.0), float3(0.33, 0.45, 0.78), dark * 0.8) * (1 + 0.3 * (mb - 0.5)) * lerp(0.6, 1, smoothstep(-1.2, 0, m.x * 0.5 + m.y * 0.6));
                float2 o = float2(m.x * 0.94 + m.y * 0.34, (m.y * 0.94 - m.x * 0.34) * 4.2); float ro = length(o), ring = smoothstep(0.05 + aa, 0.02, abs(ro - 1.62)) , bead = step(0.45, frac(atan2(o.y, o.x) * 9.55)); bool front = o.y < 0;
                c = lerp(c, mc, smoothstep(1 + aa, 1 - aa, r)); if (front || r > 1) c += ring * (0.25 + bead) * float3(0.25, 0.8, 1) * 0.8;
                c = lerp(c, float3(0.030, 0.034, 0.12), smoothstep(0.02, -0.25, el)); return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

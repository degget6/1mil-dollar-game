// Black sky without air: hard stars, a faint painted band, the small white sun and a big Earth with clouds and city lights.
Shader "Night/MoonSky"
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
            float3 _MoonDir; // here the way to the Earth
            struct I { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            I V(float4 p : POSITION) { I o; o.pos = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float3 Stars(float3 d, float n, float amount, float size, float seed)
            {   // cells on the faces of a cube
                float3 a = abs(d); float2 q = a.x > a.y && a.x > a.z ? d.yz / d.x : a.y > a.z ? d.xz / d.y : d.xy / d.z; q = q * n + seed + (a.x > a.y && a.x > a.z ? 31 : a.y > a.z ? 67 : 0) + 200; float2 id = floor(q), f = frac(q) - 0.5;
                float h = NHash(id + 0.37), h2 = NHash(id + 5.1); f -= (float2(h2, NHash(id + 8.9)) - 0.5) * 0.7; float r = length(f), s = size * (0.5 + h2); float on = step(1 - amount, h);
                float3 col = h2 > 0.8 ? float3(1, 0.78, 0.5) : h2 > 0.35 ? float3(0.85, 0.92, 1) : float3(0.55, 0.75, 1); return col * on * (smoothstep(s, s * 0.35, r) + 0.12 * smoothstep(s * 3.5, 0, r));
            }
            float Fbm(float3 p) { float s = 0, a = 0.5; [unroll] for (int k = 0; k < 4; k++) { s += a * (NNoise(p.xy + p.z * 1.7 + 50) + NNoise(p.yz * 1.1 + p.x * 1.3 + 90)) * 0.5; p = p.yzx * 2.05 + 3.1; a *= 0.5; } return s / 0.94; }
            half4 F(I i) : SV_Target
            {
                float3 d = normalize(i.d), sun = normalize(_MainLightPosition.xyz); float el = asin(clamp(d.y, -1, 1));
                float3 bn = normalize(float3(0.55, 0.62, -0.30)); float lane = dot(d, bn), br = BrushUV(float2(atan2(d.x, d.z) * 3, el * 5)), haze = Fbm(d * 3.5);
                float band = smoothstep(0.42, 0, abs(lane + (haze - 0.5) * 0.3)) * smoothstep(0.30, 0.75, haze + (br - 0.5) * 0.25);
                float3 c = lerp(float3(0.006, 0.008, 0.020), float3(0.012, 0.016, 0.042), smoothstep(0.5, 0, abs(el))) + band * lerp(float3(0.030, 0.034, 0.095), float3(0.075, 0.040, 0.095), smoothstep(0.45, 0.7, haze));
                c += Stars(d, 34, 0.10 + 0.25 * band, 0.085, 1) * 0.75 + Stars(d, 13, 0.06, 0.042, 7) * 1.6 + Stars(d, 70, 0.12 + 0.4 * band, 0.11, 3) * 0.30;
                // the sun: a hard disc with a short flare
                float sd = dot(d, sun), sr = acos(clamp(sd, -1, 1)); float3 sx = normalize(cross(sun, float3(0, 1, 0))), sy = cross(sx, sun); float2 sp = float2(dot(d, sx), dot(d, sy)); float ray = pow(saturate(1 - abs(sp.x * sp.y) * 900), 6) * saturate(1 - sr * 4.5);
                if (sd > 0) c += float3(1, 0.96, 0.88) * (smoothstep(0.030, 0.026, sr) * 6 + exp(-sr * 24) * 0.7 + ray * ray * 0.35);
                // the Earth
                float3 md = normalize(_MoonDir), mr = normalize(cross(float3(0, 1, 0), md)), mu = cross(md, mr); float ca = dot(d, md); float2 m = float2(dot(d, mr), dot(d, mu)) / max(ca, 0.05) / tan(radians(11.5)); float r = ca > 0 ? length(m) : 99, aa = fwidth(m.x) + 0.003;
                if (r < 2.2)
                {
                    float3 s = float3(m, -sqrt(saturate(1 - r * r))), ls = normalize(float3(-0.62, 0.42, -0.66)); // light from the side of the real sun, turned a little to us so that most of the disc shows
                    float3 g = s; g.xy = float2(s.x * 0.92 + s.y * 0.39, s.y * 0.92 - s.x * 0.39); float t = _Time.y * 0.006; g.xz = float2(g.x * cos(t) - g.z * sin(t), g.x * sin(t) + g.z * cos(t));
                    float land = Fbm(g * 1.55 + 7.3), cl = Fbm(g * float3(1.8, 4.2, 1.8) + 21.7 + haze * 0.3), bb = BrushUV(m * 2.4 + 3), lit = smoothstep(-0.10, 0.34, dot(s, ls) + (bb - 0.5) * 0.12), hi = smoothstep(0.45, 0.8, dot(s, ls) + (bb - 0.5) * 0.1);
                    float3 sea = lerp(float3(0.020, 0.115, 0.36), float3(0.045, 0.30, 0.62), smoothstep(0.38, 0.51, land)), gr = lerp(float3(0.10, 0.30, 0.10), float3(0.46, 0.34, 0.15), smoothstep(0.53, 0.62, land + (bb - 0.5) * 0.06)); float isl = smoothstep(0.515, 0.525, land); float3 e = lerp(sea, gr, isl); e = lerp(e, float3(0.80, 0.88, 0.95), smoothstep(0.86, 0.92, abs(g.y) + (land - 0.5) * 0.3));
                    float cloud = smoothstep(0.53, 0.60, cl + (bb - 0.5) * 0.08); e = lerp(e, float3(0.86, 0.92, 1.0), cloud * 0.92); e *= (0.80 + 0.4 * bb) * (0.018 + 0.72 * lit + 0.42 * hi);
                    e += isl * (1 - cloud) * (1 - lit) * smoothstep(0.42, 0.16, length(frac(g.xy * 70) - 0.5)) * step(0.62, NHash(floor(g.xy * 70) + 3)) * 1.5 * smoothstep(0.5, 0.62, NNoise(g.xy * 7)) * float3(1, 0.62, 0.22) * 0.9;
                    float rim = pow(saturate(r), 7); e = lerp(e, float3(0.25, 0.62, 1.0), rim * 0.75 * (0.12 + lit));
                    float side = saturate(dot(normalize(m + 1e-4), normalize(ls.xy)) * 0.55 + 0.5); c += float3(0.10, 0.34, 0.80) * exp(-max(r - 1, 0) * 9) * 0.75 * side + float3(0.05, 0.12, 0.30) * exp(-max(r - 1, 0) * 2.6) * 0.32;
                    c = lerp(c, e, smoothstep(1 + aa, 1 - aa, r));
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}

// uv0.x = type: 0 asphalt, 1 plates, 2 rings round the core, 3 grass, 4 path, 5 paint, 7 coat, 8 water, 9 kerb, 10 faint light line
float Line(float d, float w, float aa) { return smoothstep(w + aa, w - aa, d); }
half4 F(I i) : SV_Target
{
    float3 n = normalize(i.n); float3 toCam = GetCameraPositionWS() - i.ws; float dist = length(toCam); float3 v = toCam / dist;
    float2 w = i.ws.xz; int type = (int)round(i.a.x);
    float aa = max(fwidth(w.x), fwidth(w.y)) * 0.75, near = saturate(1.3 - aa * 9);
    float br = BrushUV(w * 0.55), brF = BrushUV(w * 2.1 + 3), mid = NNoise(w * 0.45 + 11);
    float3 base = SRGBToLin(i.col.rgb) * (type < 5 || type == 7 ? 0.74 : 1), alb = base, emis = 0; float wet = 0, pool = NNoise(w * 0.16 + 31) * 0.72 + mid * 0.28 + (brF - 0.5) * 0.07;
    if (n.y > 0.5)
    {
        if (type == 0 || type == 5)
        {
            float3 asph = type == 0 ? base * float3(0.72, 0.74, 0.95) : float3(0.022, 0.028, 0.055);
            asph *= 0.72 + 0.34 * br + 0.26 * mid; wet = 0.42 + 0.58 * smoothstep(0.44, 0.60, pool); alb = asph;
            if (type == 5) { alb = lerp(asph, base * (0.8 + 0.35 * brF), smoothstep(0.30, 0.48, brF * 0.6 + mid * 0.4 + 0.1) * 0.9); wet *= 0.5; }
        }
        else if (type == 1)
        {   // big plates, some split in two
            float2 sz = float2(3, 3), id = floor(w / sz), q = frac(w / sz); float hh = NHash(id + 2.7);
            if (hh > 0.62) { sz.x = 1.5; id.x = floor(w.x / sz.x); q.x = frac(w.x / sz.x); } else if (hh < 0.25) { sz.y = 1.5; id.y = floor(w.y / sz.y); q.y = frac(w.y / sz.y); }
            float2 f = (0.5 - abs(q - 0.5)) * sz; float edge = min(f.x, f.y), h2 = NHash(id + 7.1);
            alb *= (0.78 + 0.3 * br + 0.14 * brF) * lerp(1, 0.86 + 0.26 * h2, near) * (1 - 0.5 * Line(edge, 0.028, aa) * near) * (1 + 0.22 * Line(abs(edge - 0.07), 0.02, aa) * near);
            float2 c = float2(f.x - 0.2, f.y - 0.2); alb *= 1 - 0.4 * near * Line(length(c), 0.035, aa);
            wet = 0.18 + 0.7 * smoothstep(0.56, 0.68, pool);
        }
        else if (type == 2)
        {
            float r = length(w), an = atan2(w.y, w.x) / 6.28318 + 0.5, ring = r / 2.2, rid = floor(ring), cnt = max(8, floor(rid * 1.5) * 4);
            float2 q = float2(an * cnt + rid * 0.5, ring), f = 0.5 - abs(frac(q) - 0.5); float hh = NHash(floor(q) + 0.7);
            float gap = max(Line(f.x * r * 6.28318 / cnt, 0.03, aa), Line(f.y * 2.2, 0.03, aa));
            alb *= (0.76 + 0.34 * br + 0.14 * brF) * lerp(1, 0.86 + 0.28 * hh, near) * (1 - 0.45 * gap * near);
            float ray = Line(abs(r - 30.8), 0.07, aa) + Line(abs(r - 11), 0.07, aa); emis = float3(0.02, 0.16, 0.24) * saturate(ray);
            wet = 0.18 + 0.7 * smoothstep(0.56, 0.68, pool);
        }
        else if (type == 3)
        {
            float bl = NNoise(float2(w.x * 6 + w.y * 1.5, w.y * 2.2)), b2 = NNoise(float2(w.x * 13 - w.y * 3, w.y * 5));
            alb *= 0.55 + 0.5 * br + 0.45 * lerp(0.5, bl, near) + 0.2 * b2 * near;
        }
        else if (type == 4) alb *= 0.62 + 0.4 * br + 0.2 * brF;
        else if (type == 7) { alb *= 0.8 + 0.3 * br + 0.12 * brF; wet = 0.12 + 0.6 * smoothstep(0.60, 0.70, pool); }
        else if (type == 8) { wet = 0.8; emis = base * 0.35 * (0.7 + 0.5 * mid); alb *= 0.3; }
        else if (type == 10) { emis = base * 0.42; alb *= 0.2; }
    }
    else alb *= 0.75 + 0.5 * br;
    alb = lerp(alb, alb * float3(0.5, 0.52, 0.62), wet * 0.8);
    float ao = n.y > 0.5 ? ShadeAt(i.ws, 0).r : 0.8; alb *= lerp(0.42, 1, ao);
    float3 c = CityLit(alb, i.ws, n, v, 0, br) + emis;
    if (wet > 0.01)
    {   // fake mirror: haze glow and neon stretched away from the camera into long streaks
        float2 rip = (float2(NNoise(w * 3.1 + _Time.y * 0.25), NNoise(w * 3.1 + 19 - _Time.y * 0.2)) - 0.5) * (type == 8 ? 0.22 : 0.05);
        float3 r = reflect(-v, normalize(float3(rip.x, 1, rip.y))); float2 away = normalize(-toCam.xz + 1e-4), side = float2(away.y, -away.x);
        float3 ref = lerp(float3(0.060, 0.065, 0.16), float3(0.014, 0.020, 0.065), saturate(r.y * 2.2));
        float3 l = 0; [unroll] for (int k = 0; k < 5; k++) l += SAMPLE_TEXTURE2D_LOD(_LampMap, sampler_LampMap, MapUV(w + away * (0.6 + k * 1.9) + rip * 9), 0).rgb * (1 - k * 0.16);
        float streak = 0.35 + 1.1 * smoothstep(0.35, 0.75, NNoise(float2(dot(w, side) * 1.9, dot(w, away) * 0.22) + rip * 6));
        ref += min(max(l - 0.5, 0) * 0.075 * streak, 0.30);
        c += ref * wet * lerp(0.30, 1, pow(1 - saturate(v.y), 2.2));
    }
    return half4(Blackout(MixFog(c, i.fog), i.ws), 1);
}

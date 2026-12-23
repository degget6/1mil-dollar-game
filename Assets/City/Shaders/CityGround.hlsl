float Line(float d, float w, float aa) { return smoothstep(w + aa, w - aa, d); }
half4 F(I i) : SV_Target
{
    float3 n = normalize(i.n); float3 toCam = GetCameraPositionWS() - i.ws; float dist = length(toCam); float3 v = toCam / dist;
    float2 w = i.ws.xz; int type = (int)round(i.a.x);
    float aa = max(fwidth(w.x), fwidth(w.y)) * 0.75, near = saturate(1.3 - aa * 9);
    float br = BrushUV(w * 0.55), brF = BrushUV(w * 2.1 + 3), big = NNoise(w * 0.13), mid = NNoise(w * 0.45 + 11);
    float3 base = SRGBToLin(i.col.rgb), alb = base; float wet = 0;
    if (n.y > 0.5)
    {
        if (type == 0 || type == 5)
        {
            float3 asph = type == 0 ? base : SRGBToLin(float3(0.2, 0.231, 0.278));
            asph *= 0.72 + 0.34 * br + 0.26 * mid;
            asph *= lerp(float3(0.94, 0.98, 1.08), float3(1.05, 1.0, 0.96), big);
            float cr = abs(NNoise(w * 0.7 + 4) - 0.5) + abs(NNoise(w * 2.3) - 0.5) * 0.35;
            asph *= 1 - 0.4 * near * smoothstep(0.035, 0.01, cr) * step(0.55, big);
            float patch_ = smoothstep(0.62, 0.64, NNoise(floor(w * 0.25) * 3.7)) * 0.07; asph *= 1 - patch_;
            wet = 0.8 * smoothstep(0.65, 0.74, NNoise(w * 0.21 + 31) * 0.75 + mid * 0.25 + (brF - 0.5) * 0.07);
            alb = asph;
            if (type == 5) { float worn = smoothstep(0.30, 0.48, brF * 0.6 + mid * 0.4 + 0.06); alb = lerp(asph, base * (0.8 + 0.35 * brF), worn * 0.92); wet *= 0.5; }
        }
        else if (type == 1 || type == 6 || type == 10) // 10: cobbles after rain
        {
            float2 sz = type == 1 ? float2(1.2, 0.8) : float2(0.42, 0.3);
            float2 q = w / sz; q.x += 0.5 * fmod(abs(floor(q.y)), 2);
            float2 f = abs(frac(q) - 0.5) * sz; float hh = NHash(floor(q) + 2.7);
            float gap = max(Line(sz.x * 0.5 - f.x, 0.022, aa), Line(sz.y * 0.5 - f.y, 0.022, aa));
            float det = type == 1 ? near : saturate(1.2 - aa * 14);
            alb *= (0.78 + 0.3 * br + 0.14 * brF) * lerp(1, 0.82 + 0.36 * hh, det);
            alb *= lerp(float3(0.95, 0.98, 1.06), float3(1.05, 1, 0.95), mid);
            alb *= 1 - 0.42 * gap * det;
            wet = type == 10 ? 0.35 + 0.6 * smoothstep(0.40, 0.62, NNoise(w * 0.24 + 57) * 0.75 + mid * 0.25 + (hh - 0.5) * 0.12) : 0.6 * smoothstep(0.69, 0.78, NNoise(w * 0.24 + 57) * 0.75 + mid * 0.25);
        }
        else if (type == 2)
        {   // square: fan paving round the monument with two rings of light stone
            float r = length(w), an = atan2(w.y, w.x);
            float ring = r / 1.1, rid = floor(ring), cnt = max(6, floor(rid * 4.4));
            float2 q = float2((an / 6.28318 + 0.5) * cnt + rid * 0.5, ring); float2 f = abs(frac(q) - 0.5);
            float hh = NHash(floor(q) + 0.7);
            float gap = max(Line((0.5 - f.x) * r * 6.28318 / cnt, 0.03, aa), Line((0.5 - f.y) * 1.1, 0.03, aa));
            float ray = Line(abs(r - 23), 0.5, aa) + Line(abs(r - 8), 0.35, aa);
            alb = lerp(base, SRGBToLin(float3(0.52, 0.48, 0.40)), saturate(ray) * 0.75);
            alb *= (0.76 + 0.34 * br + 0.14 * brF) * lerp(1, 0.84 + 0.32 * hh, near) * (1 - 0.42 * gap * near);
            wet = 0.6 * smoothstep(0.70, 0.80, NNoise(w * 0.2 + 77) * 0.75 + mid * 0.25);
        }
        else if (type == 3)
        {
            float bl = NNoise(float2(w.x * 6 + w.y * 1.5, w.y * 2.2)), b2 = NNoise(float2(w.x * 13 - w.y * 3, w.y * 5));
            alb *= 0.55 + 0.5 * br + 0.45 * lerp(0.5, bl, near) + 0.2 * b2 * near;
            alb = lerp(alb, alb * float3(1.7, 1.25, 0.6), smoothstep(0.55, 0.8, mid) * 0.6);
        }
        else if (type == 4) alb *= lerp(float3(0.82, 0.8, 0.95), float3(1.2, 1.0, 0.82), mid) * 0.62 + 0.4 * br + 0.25 * mid + 0.2 * brF;
        else if (type == 7) { alb *= 0.8 + 0.3 * br + 0.12 * brF; wet = 0.6 * smoothstep(0.68, 0.76, NNoise(w * 0.24 + 5) * 0.75 + mid * 0.25); }
        else if (type == 8) { wet = 1; alb *= 0.16; }
    }
    else alb *= 0.75 + 0.5 * br;
    alb = lerp(alb, alb * float3(0.5, 0.52, 0.62), wet * 0.8);
    float ao = n.y > 0.5 ? ShadeAt(i.ws, 0).r : 0.8;
    alb *= lerp(0.42, 1, ao);
    float3 c = CityLit(alb, i.ws, n, v, 0, br);
    if (wet > 0.01)
    {   // fake mirror: sky glow, the moon road and lamp light pulled away from the camera
        float2 rip = (float2(NNoise(w * 3.1 + _Time.y * 0.25), NNoise(w * 3.1 + 19 - _Time.y * 0.2)) - 0.5) * (type == 8 ? 0.22 : 0.07);
        float3 r = reflect(-v, normalize(float3(rip.x, 1, rip.y)));
        float2 away = normalize(-toCam.xz + 1e-4) ;
        float3 ref = lerp(float3(0.075, 0.075, 0.11), float3(0.02, 0.03, 0.075), saturate(r.y * 2.2));
        if (type == 10) ref = lerp(float3(0.035, 0.085, 0.085), float3(0.01, 0.035, 0.045), saturate(r.y * 2.2));
        if (type == 8) ref = lerp(float3(0.07, 0.12, 0.26), float3(0.012, 0.075, 0.17), saturate(r.y * 1.6)) + float3(0.10, 0.15, 0.22) * smoothstep(0.66, 0.74, NNoise(w * float2(0.9, 4.6) + _Time.y * 0.15));
        float2 md = normalize(_MoonDir.xz); float ang = dot(normalize(r.xz), md);
        float ragged = (NNoise(float2(w.x * 2.2, w.y * 5.5)) - 0.5) * 0.012;
        ref += float3(1, 0.74, 0.38) * 0.65 * smoothstep(0.988, 0.9995, ang + ragged) * smoothstep(0.02, 0.2, r.y) * smoothstep(0.70, 0.30, r.y);
        float deep = type == 8 && i.ws.y < -0.5; // the long canal needs a thinner moon road and weaker lamps than the small pond
        if (type == 8) ref += float3(1, 0.80, 0.46) * (deep ? 0.8 : 1.5) * smoothstep(deep ? 0.978 : 0.93, 0.995, ang + ragged * 3) * smoothstep(0.42, 0.62, NNoise(float2(w.x * 1.3, w.y * 5.2) + rip * 5)) * smoothstep(0.75, 0.25, r.y); // broken moon road
        float3 l = 0; [unroll] for (int k = 0; k < 4; k++) l += SAMPLE_TEXTURE2D_LOD(_LampMap, sampler_LampMap, MapUV(w + away * (0.8 + k * 2.1) + rip * 9), 0).rgb * (1 - k * 0.2);
        ref += max(l - 0.8, 0) * (deep ? 0.04 : 0.13) * (0.6 + 0.8 * NNoise(float2(dot(w, float2(away.y, -away.x)) * 1.3, dot(w, away) * 0.7) + rip * 14));
        float fr = lerp(0.35, 1, pow(1 - saturate(v.y), 2.5));
        c += ref * wet * fr;
    }
    return half4(Blackout(MixFog(c, i.fog), i.ws), 1);
}

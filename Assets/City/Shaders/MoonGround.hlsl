// uv0.x = type: 0 dust, 1 metal plates half under dust, 9 kerb, 10 faint light line, 11 the pizza pad (yz = place on it, radius 1), 12 a big drawn crater (yz = place in it, rim at 1), 13 rover tracks (y = across -1..1, z = treads along)
float Line(float d, float w, float aa) { return smoothstep(w + aa, w - aa, d); }
// Slope dh/dr of a bowl with a rim at r = 1, flat outside 1.6. The craters are only light and shade: feet stay on the flat grid.
float Bowl(float r) { return r < 1 ? smoothstep(0.30, 0.80, r) * smoothstep(1.0, 0.90, r) * 0.95 : -smoothstep(1.0, 1.10, r) * smoothstep(1.6, 1.12, r) * 0.42; }
float BowlTone(float r) { return 0.13 * smoothstep(0.80, 1.0, r) * smoothstep(1.45, 1.05, r) - 0.10 * smoothstep(0.85, 0.35, r); }
void Pits(float2 w, float cell, float seed, float amount, float aa, inout float2 slope, inout float tone)
{   // at most one crater per cell of a turned grid, always inside its cell
    float2 ax = float2(cos(seed), sin(seed)), q = float2(dot(w, ax), dot(w, float2(-ax.y, ax.x))) / cell, id = floor(q), f = frac(q) - 0.5; float h = NHash(id + seed);
    float R = lerp(0.09, 0.29, h / amount * NHash(id + seed + 3.1)), room = 0.5 - R * 1.62; float2 o = (float2(NHash(id + seed + 5.3), NHash(id + seed + 9.7)) - 0.5) * 2 * room, d = f - o;
    float len = length(d), an = atan2(d.y, d.x), r = len / R * (1 + 0.05 * sin(an * 3 + h * 90) + 0.03 * sin(an * 7 + h * 40)), k = step(h, amount) * saturate(1.4 - aa / (R * cell) * 5); d /= max(len, 1e-4);
    slope += (ax * d.x + float2(-ax.y, ax.x) * d.y) * Bowl(r) * k; tone += BowlTone(r) * k;
}
half4 F(I i) : SV_Target
{
    float3 n = normalize(i.n), toCam = GetCameraPositionWS() - i.ws, v = toCam / length(toCam); float2 w = i.ws.xz; int type = (int)round(i.a.x);
    float aa = max(fwidth(w.x), fwidth(w.y)) * 0.75, near = saturate(1.3 - aa * 9), br = BrushUV(w * 0.45), brF = BrushUV(w * 1.9 + 3), mid = NNoise(w * 0.32 + 11), big = NNoise(w * 0.045 + 5);
    float3 base = SRGBToLin(i.col.rgb), alb = base, emis = 0; float brush = br, ao = n.y > 0.5 ? ShadeAt(i.ws, 0).r : 0.8;
    if (n.y > 0.5)
    {
        // soft dust with craters of three sizes
        float2 slope = 0; float tone = 0; Pits(w, 3.1, 1.3, 0.34, aa, slope, tone); 
        Pits(w, 9.7, 0.55, 0.55, aa, slope, tone); Pits(w, 27, 2.1, 0.50, aa, slope, tone);
        if (type == 12) { float r = length(i.a.yz), an = atan2(i.a.z, i.a.y); r *= 1 + (0.03 * sin(an * 5 + 1) + 0.02 * sin(an * 11)) * smoothstep(1.6, 1.2, r); slope = slope * smoothstep(1.2, 1.5, r) + i.a.yz / max(length(i.a.yz), 1e-4) * Bowl(r) * 1.1; tone = tone * smoothstep(1.2, 1.5, r) + BowlTone(r) * 1.5 + 0.10 * smoothstep(0.62, 0.7, NNoise(float2(an * 5, 3))) * smoothstep(1.0, 1.08, r) * smoothstep(1.6, 1.2, r); }
        slope += (float2(NNoise(w * 0.5 + 3), NNoise(w * 0.5 + 41)) - 0.5) * 0.34 + (float2(NNoise(w * 2.3 + 9), NNoise(w * 2.3 + 77)) - 0.5) * 0.26 * near;
        float3 dust = lerp(base * float3(0.84, 0.88, 1.02), base * float3(1.12, 1.06, 0.98), smoothstep(0.35, 0.68, big + (br - 0.5) * 0.25)) * (0.84 + 0.22 * br + 0.10 * brF + tone) * lerp(1, 0.86, smoothstep(0.58, 0.66, mid + (brF - 0.5) * 0.12));
        float3 dn = normalize(float3(-slope.x, 1, -slope.y));
        if (type == 0 || type == 12) { alb = dust; n = dn; }
        else if (type == 13)
        {   // two ruts with treads
            float d = abs(abs(i.a.y) - 0.62), rut = smoothstep(0.24, 0.13, d + (brF - 0.5) * 0.10) * smoothstep(0.30, 0.52, mid * 0.6 + br * 0.4 + 0.12), tread = Line(abs(frac(i.a.z) - 0.5), 0.20, aa * 1.6 + 0.10); alb = dust * (1 - rut * (0.15 + 0.13 * tread * near)); n = dn; n.xz += rut * 0.10 * near * (tread - 0.5);  n = normalize(n);
        }
        else if (type == 1)
        {
            float2 sz = float2(3, 3), id = floor(w / sz), q = frac(w / sz); float hh = NHash(id + 2.7); if (hh > 0.6) { sz.x = 1.5; id.x = floor(w.x / sz.x); q.x = frac(w.x / sz.x); }
            float2 f = (0.5 - abs(q - 0.5)) * sz; float edge = min(f.x, f.y); alb *= (0.80 + 0.26 * br + 0.12 * brF) * lerp(1, 0.86 + 0.26 * NHash(id + 7.1), near) * (1 - 0.5 * Line(edge, 0.03, aa) * near) * (1 + 0.2 * Line(abs(edge - 0.08), 0.02, aa) * near) * (1 - 0.4 * near * Line(length(f - 0.22), 0.04, aa));
            float drift = smoothstep(0.55, 0.66, mid * 0.6 + br * 0.4 + (1 - ao) * 0.35); alb = lerp(alb, SRGBToLin(float3(0.443, 0.475, 0.565)) * (0.84 + 0.22 * br), drift * 0.85); // Dust in CityGeneratorMoon.cs
        }
        else if (type == 10) { emis = base * 0.5; alb *= 0.2; }
        else if (type == 11)
        {   // crust, sauce, cheese, salami, olives and eight cuts
            float2 p = i.a.yz; float r = length(p) + (br - 0.5) * 0.02, an = atan2(p.y, p.x) / 6.28318 + 0.5; float3 cheese = SRGBToLin(float3(0.93, 0.68, 0.27)), sauce = SRGBToLin(float3(0.72, 0.20, 0.11)), crust = SRGBToLin(float3(0.72, 0.44, 0.20));
            alb = cheese * (0.80 + 0.30 * br + 0.16 * mid); alb = lerp(alb, sauce, smoothstep(0.62, 0.70, NNoise(p * 9 + 4)) * 0.6);
            float3 ring = float3(0.30, 0.58, 0.45), cnt = float3(5, 11, 8), size = float3(0.095, 0.095, 0.03);
            [unroll] for (int k = 0; k < 3; k++) { float a = an * cnt[k] + k * 0.31, h = NHash(float2(floor(a), k + 3.3)), rr = ring[k] + (h - 0.5) * 0.10, t = (frac(a) - 0.5) / cnt[k] * 6.28318; float d = length(float2(sin(t) * r, cos(t) * r - rr)), e = smoothstep(size[k] + 0.004, size[k] - 0.004, d); alb = lerp(alb, k < 2 ? SRGBToLin(float3(0.70, 0.17, 0.13)) * (0.75 + 0.4 * brF + 0.5 * smoothstep(0.075, 0.09, d)) : SRGBToLin(float3(0.13, 0.15, 0.14)) * (d < 0.012 ? 5 : 1), e); }
            float cut = abs(frac(an * 8) - 0.5); alb *= 1 - 0.6 * smoothstep(0.018, 0.010, (0.5 - cut) / 8 * 6.28318 * r) * step(r, 0.9);
            alb = lerp(alb, sauce * (0.8 + 0.4 * br), smoothstep(0.78, 0.80, r)); alb = lerp(alb, crust * (0.72 + 0.4 * br + 0.3 * smoothstep(0.84, 0.9, r) * smoothstep(1.0, 0.93, r)), smoothstep(0.83, 0.85, r));
        }
    }
    else alb *= 0.75 + 0.5 * br;
    alb *= lerp(0.45, 1, ao);
    float3 c = CityLit(alb, i.ws, n, v, 0, brush) + emis;
    return half4(Blackout(MixFog(c, i.fog), i.ws), 1);
}

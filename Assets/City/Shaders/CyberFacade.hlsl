// Walls of the future city. uv0 = column, floor, seed, kind; uv1 = cell width, floor height, share of lit cells, type.
// kinds: 0 square cells, 1 upright slots, 2 ribbons, 3 shop bay (type 0 window, 1 sliding door, 2 shutter; lit = colour), 4 blind technical wall
float Box2(float2 p, float2 c, float2 h) { float2 q = abs(p - c) - h; return max(q.x, q.y); }
float Aa(float s, float aa) { return smoothstep(aa, -aa, s); }
float3 Tint(float k) { return k < 0.5 ? float3(0.16, 0.72, 1) : k < 1.5 ? float3(1, 0.22, 0.72) : k < 2.5 ? float3(1, 0.62, 0.24) : k < 3.5 ? float3(0.55, 0.36, 1) : float3(0.30, 1, 0.66); }
// robot clerk: head with an antenna, square shoulders
float Robot(float2 f) { return min(min(Box2(f, float2(0, 1.32), float2(0.17, 0.13)), Box2(f, float2(0, 1.52), float2(0.018, 0.09))), min(Box2(f, float2(0, 0.72), float2(0.27, 0.38)), length(f - float2(0, 1.63)) - 0.04)); }
half4 F(I i) : SV_Target
{
    float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws), right = normalize(cross(float3(0, 1, 0), -n));
    float3 vt = float3(dot(v, right), v.y, max(dot(v, n), 0.22)); float2 par = -vt.xy / vt.z;
    float2 cs = i.b.xy, cell = floor(i.a.xy), p = (frac(i.a.xy) - float2(0.5, 0)) * cs;
    float aa = max(fwidth(i.a.x) * cs.x, fwidth(i.a.y) * cs.y) * 0.75 + 0.002, kind = round(i.a.w), seed = i.a.z, lit = i.b.z, type = round(i.b.w);
    float2 id = cell + seed * float2(1.37, 2.71); float h = NHash(id), h2 = NHash(id + 17.3), h3 = NHash(id + 41.9), hb = NHash(float2(seed, 3.1));
    float near = saturate(1.5 - aa * 14), brL = BrushWS(i.ws * 0.5, n), br = BrushWS(i.ws * 1.7, n);
    // painted metal panels with seams, rain streaks and a few status lamps
    float2 wp = float2(dot(i.ws, right), i.ws.y), ps = float2(2.4, 1.6), pq = wp / ps; pq.x += 0.5 * fmod(abs(floor(pq.y)), 2); float ph = NHash(floor(pq) + seed);
    float2 pf = (0.5 - abs(frac(pq) - 0.5)) * ps; float seam = Aa(min(pf.x, pf.y) - 0.025, aa);
    float3 base = SRGBToLin(i.col.rgb), wall = base * (0.70 + 0.6 * brL) * (0.82 + 0.36 * ph) * (1 - 0.5 * seam * near);
    wall *= 1 - 0.28 * smoothstep(0.55, 0.8, NNoise(wp * float2(2.4, 0.18) + seed)); wall *= lerp(0.6, 1, saturate(i.ws.y / 6));
    float3 alb = wall, emis = 0; float mask = 0;
    float3 cool = h2 < 0.55 ? float3(0.24, 0.66, 1) : h2 < 0.82 ? float3(0.62, 0.82, 1) : h2 < 0.92 ? float3(1, 0.30, 0.75) : float3(1, 0.62, 0.26);
    if (kind == 4)
    {
        float vent = step(ph, 0.16) * Aa(Box2(frac(pq) * ps, ps * 0.5, float2(0.8, 0.42)), aa), sl = frac(wp.y / 0.14);
        alb = lerp(alb, base * (0.25 + 0.5 * sl), vent * near); float led = step(0.86, ph) * Aa(length(pf - 0.25) - 0.05, aa); emis = Tint(floor(ph * 97) % 5); mask = led;
    }
    else if (kind != 3)
    {
        float2 q = p; float4 d = float4(cs.x * 0.5 - 0.24, 0.55, cs.y - 0.45, 0);
        if (kind == 1) { float w3 = cs.x / 3; q.x = (frac(i.a.x * 3) - 0.5) * w3; d = float4(w3 * 0.5 - 0.2, 0.12, cs.y - 0.12, 0); h = NHash(float2(floor(i.a.x * 3), floor(i.a.y * 0.5)) + seed); }
        else if (kind == 2) d = float4(cs.x * 0.5 + 0.1, 1.05, cs.y - 0.75, 0);
        float2 c = float2(0, (d.y + d.z) * 0.5), hw = float2(d.x, (d.z - d.y) * 0.5); float s = Box2(q, c, hw), win = Aa(s, aa); float2 pr = q + par * 0.14; float sr = Box2(pr, c, hw), inner = win * Aa(sr, aa);
        float vy = saturate((pr.y - d.y) / (d.z - d.y)), on = step(1 - lit, h); alb = lerp(alb, wall * 0.35, win - inner);
        float bars = Aa(-sr - 0.05, aa); if (kind == 2) bars = max(Aa(abs(abs(p.x) - cs.x * 0.5) - 0.04, aa), 0); else if (kind == 0) bars = max(bars, Aa(abs(pr.y - lerp(d.y, d.z, 0.32)) - 0.03, aa));
        float2 pi = p + par * 0.7; float g = 0.30 + 0.38 * vy + (br - 0.5) * 0.25 + 0.5 * exp(-30 * pow(pi.y - d.z + 0.35, 2)); // ceiling tube
        float2 f = pi - float2((h3 - 0.5) * cs.x * 0.5, 0.35); if (h3 < 0.3) g *= lerp(1, 0.2, Aa(Robot(f), aa)); else if (h3 > 0.8) g *= 0.55 + 0.45 * step(0.25, frac(pr.y / 0.24)); // blinds
        float gl = frac((pr.x * 0.8 + pr.y * 0.45) * 0.4 + h2 + dot(v.xz, right.xz) * 0.8);
        float3 cold = lerp(float3(0.010, 0.014, 0.045), float3(0.035, 0.055, 0.16), vy * 0.8 + br * 0.3) + float3(0.07, 0.11, 0.28) * Aa(abs(gl - 0.5) - 0.06 - 0.06 * h3, 0.02 + aa) * step(0.4, h3);
        mask = inner * (1 - bars); emis = lerp(cold, cool * g * 1.05, on); alb = lerp(alb, base * 0.35, inner * bars); alb += cool * on * 0.10 * exp(-max(s, 0) * 5) * (1 - win);
    }
    else
    {
        float W = cs.x * 0.5 - 0.10, top = cs.y - 1.55; float3 tint = Tint(lit); float2 c = float2(0, type == 0 ? (0.55 + top) * 0.5 : top * 0.5), hw = float2(W, type == 0 ? (top - 0.55) * 0.5 : top * 0.5 - 0.02);
        float s = Box2(p, c, hw), win = Aa(s, aa); float2 pr = p + par * 0.16; float sr = Box2(pr, c, hw), inner = win * Aa(sr, aa); alb = base * (0.6 + 0.4 * br); alb = lerp(alb, base * 0.25, win - inner);
        if (type == 2)
        {
            float sl = frac(pr.y / 0.22); float3 m = float3(0.05, 0.055, 0.10) * (0.55 + 0.7 * sl) * (0.8 + 0.4 * br); float haz = step(0.5, frac((pr.x + pr.y) * 1.1)) * step(pr.y, 0.75);
            m = lerp(m, float3(0.30, 0.20, 0.03) * (0.6 + 0.6 * br), haz * 0.8); float a1 = NNoise(pr * 1.7 + seed); m = lerp(m, float3(0.05, 0.32, 0.42), Aa(abs(a1 - 0.5) - 0.045, 0.02) * step(1.0, pr.y) * step(pr.y, 2.6)); alb = lerp(alb, m, inner);
        }
        else
        {
            float bars = Aa(-sr - 0.05, aa); bars = max(bars, type == 1 ? Aa(abs(pr.x) - 0.03, aa) : Aa(abs(pr.y - top + 0.55) - 0.03, aa));
            float2 back = pr + par * 2.0, mid = pr + par * 0.8, sc = float2(0.42, 0.62), sid = floor(back / sc), sf = frac(back / sc); float sh = NHash(sid + seed * 1.9), sh2 = NHash(sid + 31.7 + seed);
            float goods = step(0.14, sf.x) * step(sf.x, 0.86) * step(0.16, sf.y) * step(sf.y, 0.4 + 0.5 * sh) * step(back.y, 2.5) * step(0.2, sh2);
            float3 room = tint * (0.26 + 0.26 * saturate(back.y / 3) + (br - 0.5) * 0.2); room = lerp(room, room * 0.4, step(sf.y, 0.10) * step(back.y, 2.5)); room = lerp(room, lerp(tint, Tint(floor(sh2 * 5)), 0.6) * (0.25 + 0.6 * sh), goods * 0.8);
            float ly = pr.y + par.y * 1.1 - (top - 0.3); room += tint * (0.75 * exp(-ly * ly * 60) + 0.25 * exp(-abs(ly) * 2)) + 0.25 * exp(-ly * ly * 160);
            float ix = floor(mid.x / 1.3 + hb * 3), hx = NHash(float2(ix, seed + 2.2)); float2 mp = float2((frac(mid.x / 1.3 + hb * 3) - 0.5) * 1.3, mid.y - 0.55); if (type == 0 && hx < 0.5) { float rb = Robot(mp); room = lerp(room, tint * 0.10, Aa(rb, aa + 0.005) * 0.9); float eye = Aa(length(float2(abs(mp.x) - 0.07, mp.y - 1.33)) - 0.03, aa); room += eye * tint; }
            mask = inner * (1 - bars); emis = room * 1.1; alb = lerp(alb, base * 0.25, inner * bars); alb += tint * 0.05 * exp(-max(s, 0) * 5) * (1 - win);
        }
    }
    float3 c0 = CityLit(alb, i.ws, n, v, 0.35, lerp(brL, br, 0.5)); c0 = lerp(c0, emis, saturate(mask));
    return half4(Blackout(MixFog(c0, i.fog), i.ws), 1);
}

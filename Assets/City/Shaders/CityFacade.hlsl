float Box2(float2 p, float2 c, float2 h) { float2 q = abs(p - c) - h; return max(q.x, q.y); }
float Aa(float s, float aa) { return smoothstep(aa, -aa, s); }
// signed distance to the window opening. p.x centred, p.y from the floor. d = half width, bottom, top, arched
float SdWin(float2 p, float4 d)
{
    float s = Box2(p, float2(0, (d.y + d.z) * 0.5), float2(d.x, (d.z - d.y) * 0.5));
    float ys = d.z - d.x;
    float r = p.y > ys ? length(float2(p.x, p.y - ys)) - d.x : s;
    return d.w > 0.5 ? r : s;
}
float3 ShopTint(float k)
{
    return k < 0.5 ? float3(1, 0.54, 0.17) : k < 1.5 ? float3(1, 0.36, 0.62) : k < 2.5 ? float3(0.32, 0.8, 1) : k < 3.5 ? float3(0.45, 1, 0.58) : float3(1, 0.70, 0.36);
}
half4 F(I i) : SV_Target
{
    float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
    float3 right = normalize(cross(float3(0, 1, 0), -n));
    float3 vt = float3(dot(v, right), v.y, max(dot(v, n), 0.22));
    float2 par = -vt.xy / vt.z;                      // shift per metre of depth
    float2 cs = i.b.xy, cell = floor(i.a.xy), p = (frac(i.a.xy) - float2(0.5, 0)) * cs;
    float aa = max(fwidth(i.a.x) * cs.x, fwidth(i.a.y) * cs.y) * 0.75 + 0.002;
    float kind = round(i.a.w), seed = i.a.z, lit = i.b.z, type = round(i.b.w);
    float2 id = cell + seed * float2(1.37, 2.71);
    float h = NHash(id), h2 = NHash(id + 17.3), h3 = NHash(id + 41.9);
    float hb = NHash(float2(seed, 3.1)), hb2 = NHash(float2(seed, 9.7));
    float near = saturate(1.5 - aa * 14);           // fine detail fades with distance
    float brL = BrushWS(i.ws * 0.5, n), br = BrushWS(i.ws * 1.7, n);

    // --- wall paint
    float3 wall = SRGBToLin(i.col.rgb);
    float3 base = wall;
    wall *= 0.72 + 0.6 * brL;
    float2 wp = float2(dot(i.ws, right), i.ws.y);
    float drift = NNoise(wp * float2(0.16, 0.22) + seed);
    wall *= lerp(float3(0.88, 0.95, 1.08), float3(1.12, 1.0, 0.9), drift);
    float brick = kind == 1 ? smoothstep(0.30, 0.42, NNoise(wp * 0.35 + seed * 3)) : kind == 4 ? smoothstep(0.46, 0.52, NNoise(wp * 0.4 + seed * 5)) : smoothstep(0.70, 0.74, NNoise(wp * float2(0.5, 0.7) + seed * 5)) * (hb > 0.35);
    {
        float2 bp = wp / float2(0.46, 0.2); bp.x += 0.5 * fmod(abs(floor(bp.y)), 2);
        float2 bf = abs(frac(bp) - 0.5); float bh = NHash(floor(bp) + 5.3);
        float line_ = smoothstep(0.44, 0.49, bf.x) + smoothstep(0.36, 0.46, bf.y);
        float3 bc = (kind == 1 ? wall : wall * float3(1.15, 0.88, 0.8)) * (0.8 + 0.45 * bh) * (1 - 0.4 * saturate(line_));
        wall = lerp(wall, bc, brick * near);
    }
    if (kind == 2) wall *= 1 - 0.35 * near * Aa(abs(p.y - 0.05) - 0.03, aa);
    wall *= lerp(0.55, 1, saturate(i.ws.y / 6));

    float3 alb = wall, emis = 0; float glassMask = 0, gloss = 0;
    if (kind != 3)
    {
        float4 d = kind == 1 ? float4(0.62, 0.8, 2.5, 0) : kind == 2 ? float4(cs.x * 0.5 - 0.32, 0.8, 2.55, 0) : kind == 5 ? float4(cs.x * 0.5 - 0.55, 0.9, cs.y - 0.8, 1)
                 : float4(0.56, 0.7, 2.6, hb2 > 0.6);
        d.x = min(d.x, cs.x * 0.5 - 0.22);
        float exists = kind == 4 ? step(h, 0.22) * step(1, cell.y) : 1;
        float s = exists > 0 ? SdWin(p, d) : 9;
        float win = Aa(s, aa);
        float2 pr = p + par * 0.17; float sr = SdWin(pr, d);
        float inner = win * Aa(sr, aa);
        float on = step(1 - lit, h);
        // surround, sill, lintel
        float3 trim = lerp(base * 1.5, float3(0.36, 0.35, 0.34), 0.35) * (0.8 + 0.4 * br);
        float trimM = (kind == 0 || kind == 5) ? Aa(s - 0.13, aa) : kind == 1 ? Aa(Box2(p, float2(0, d.z + 0.12), float2(d.x + 0.12, 0.12)), aa) : 0;
        float sill = Aa(Box2(p, float2(0, d.y - 0.09), float2(d.x + 0.2, 0.07)), aa) * exists;
        float under = Aa(Box2(p, float2(0, d.y - 0.45), float2(d.x + 0.12, 0.32)), 0.25) * exists;
        alb *= 1 - 0.4 * under;
        alb = lerp(alb, trim, max(trimM * exists, sill));
        alb = lerp(alb, wall * (par.y > 0 ? 0.35 : 0.6), win - inner);             // reveal
        // frame bars
        float3 frame = hb > 0.5 ? float3(0.33, 0.33, 0.33) : hb > 0.25 ? float3(0.05, 0.045, 0.08) : float3(0.17, 0.07, 0.08);
        float bars = Aa(-sr - 0.07, aa);
        float2 q = pr;
        if (kind == 2) { float w3 = d.x * 2 / 3; q.x = abs(frac((pr.x + d.x) / w3 + 0.5) - 0.5) * w3; }
        bars = max(bars, Aa(abs(q.x) - 0.03, aa));
        bars = max(bars, Aa(abs(pr.y - lerp(d.y, d.z, kind == 1 ? 0.5 : 0.7)) - 0.03, aa));
        if (kind == 5) bars = max(bars, Aa(abs(frac(pr.y / 0.9) - 0.5) * 0.9 - 0.025, aa));
        // glass
        float vy = saturate((pr.y - d.y) / (d.z - d.y)), sx = pr.x / d.x;
        float3 tint = lerp(float3(1, 0.40, 0.085), float3(1, 0.60, 0.22), h2);
        tint = h3 > 0.93 ? float3(0.26, 0.5, 1) : h3 > 0.89 ? float3(1, 0.32, 0.5) : h3 > 0.86 ? float3(0.3, 0.85, 0.75) : tint;
        float2 pi = pr + par * 0.7;
        float2 lamp = float2((h2 - 0.5) * d.x, lerp(d.y, d.z, 0.72));
        float g = 0.34 + 0.4 * vy + 0.7 * exp(-3.2 * dot(pi - lamp, pi - lamp)) + (br - 0.5) * 0.25;
        float open = lerp(0.35, 0.95, frac(h2 * 7.3)) - 0.18 * sin(vy * 3.1);
        float cur = Aa((open - abs(sx)) * d.x, max(aa, 0.03));
        g *= lerp(1, 0.55 + 0.12 * sin(pr.x * 34) * near, cur);
        float fig = 9;                                                           // somebody at home
        if (h3 < 0.22) { float2 f = pi - float2((h2 - 0.5) * d.x * 1.2, d.y); fig = min(length(f - float2(0, 1.02)) - 0.15, max(length((f - float2(0, 0.35)) * float2(1, 0.55)) - 0.28, f.y - 0.9)); }
        else if (h3 < 0.5) { float2 f = pr - float2((h2 - 0.5) * d.x, d.y); fig = min(max(abs(f.x) - 0.12, f.y - 0.2), length((f - float2(0, 0.42)) * float2(1, 0.8)) - 0.2 - 0.07 * sin(atan2(f.y - 0.42, f.x) * 7)); }
        g *= lerp(1, 0.22, Aa(fig, aa));
        float3 warm = tint * min(g, 1.15) * 1.2;
        float gl = frac((pr.x * 0.8 + pr.y * 0.45) * 0.55 + h2 + dot(v.xz, right.xz) * 0.8);
        float3 cold = lerp(float3(0.012, 0.018, 0.05), float3(0.045, 0.07, 0.17), vy * 0.8 + br * 0.3)
                    + float3(0.10, 0.14, 0.30) * Aa(abs(gl - 0.5) - 0.07 - 0.05 * h3, 0.02 + aa) * step(0.4, h3);
        cold *= lerp(1, 0.6, cur) + 0.25 * cur;
        glassMask = inner * (1 - bars);
        emis = lerp(cold, warm, on);
        alb = lerp(alb, frame, inner * bars);
        alb += base * tint * on * 1.2 * exp(-max(s, 0) * 4.5) * (1 - win) * exists; // light spilling on the reveal and trim
    }
    else
    {   // shop bay: type 0 window, 1 glass door, 2 shutter, 3 house entrance. lit = colour index of the shop
        float W = cs.x * 0.5 - 0.16, top = cs.y - 1.05;
        float3 tint = ShopTint(lit);
        float3 panel = base * (0.8 + 0.4 * br) * lerp(0.6, 1, saturate(i.ws.y / 1.5));
        alb = panel;
        alb *= 1 - 0.45 * near * Aa(abs(Box2(p, float2(0, 0.34), float2(W - 0.12, 0.15))) - 0.02, aa);
        float4 d = type == 1 ? float4(0.62, 0.10, top, 0) : type == 3 ? float4(0.85, 0.05, top + 0.1, 1) : type == 2 ? float4(W, 0.08, top, 0) : float4(W, 0.62, top, 0);
        float s = SdWin(p, d); float win = Aa(s, aa);
        float2 pr = p + par * 0.14; float sr = SdWin(pr, d); float inner = win * Aa(sr, aa);
        alb = lerp(alb, panel * 0.35, win - inner);
        if (type == 2)
        {
            float sl = frac(pr.y / 0.14);
            float3 m = float3(0.11, 0.11, 0.17) * (0.55 + 0.6 * sl) * (0.8 + 0.4 * br);
            float2 gp = pr * float2(1.1, 1.3) + seed;                             // graffiti
            float a1 = NNoise(gp * 1.6), a2 = NNoise(gp * 1.6 + 9);
            float tag = Aa(abs(a1 - 0.5) - 0.05, 0.02) * step(0.5, pr.y) * step(pr.y, 2.0);
            float fill = smoothstep(0.55, 0.6, a2) * step(0.6, pr.y) * step(pr.y, 1.9);
            m = lerp(m, float3(0.5, 0.08, 0.28) * (0.6 + a1), fill * 0.8); m = lerp(m, float3(0.12, 0.5, 0.55), tag);
            alb = lerp(alb, m, inner);
        }
        else if (type == 3)
        {
            float tr = step(2.15, pr.y);
            float leaf = Aa(abs(Box2(float2(abs(pr.x) - 0.42, frac(pr.y / 0.72) * 0.72), float2(0, 0.36), float2(0.27, 0.26))) - 0.025, aa) + Aa(abs(pr.x) - 0.02, aa);
            float3 wood = lerp(float3(0.13, 0.05, 0.045), float3(0.03, 0.09, 0.10), step(0.5, hb)) * (0.7 + 0.6 * br) * (1 - 0.55 * saturate(leaf));
            float knob = Aa(length(float2(abs(pr.x) - 0.1, pr.y - 1.05)) - 0.045, aa);
            alb = lerp(alb, lerp(wood, float3(0.9, 0.6, 0.2), knob), inner * (1 - tr));
            float fan = Aa(abs(frac(atan2(pr.y - 2.15, pr.x) / 0.52) - 0.5) * 0.3 - 0.02, aa) + Aa(-sr - 0.05, aa) + Aa(abs(pr.y - 2.15) - 0.05, aa);
            glassMask = inner * tr * (1 - saturate(fan)); emis = float3(1, 0.48, 0.13);
            alb = lerp(alb, float3(0.05, 0.03, 0.05), inner * tr * saturate(fan));
            alb = lerp(alb, lerp(base * 1.6, float3(0.36, 0.35, 0.34), 0.4), Aa(s - 0.2, aa) * (1 - win));
        }
        else
        {
            float bars = Aa(-sr - 0.055, aa); bars = max(bars, Aa(abs(pr.y - (type == 1 ? 2.2 : top - 0.55)) - 0.035, aa));
            if (type == 0) bars = max(bars, Aa(abs(pr.x) - 0.03, aa)); else bars = max(bars, Aa(Box2(pr, float2(0, 0.35), float2(0.6, 0.12)), aa));
            float2 back = pr + par * 1.9, mid = pr + par * 0.75;
            // shelves with goods
            float2 sc = float2(0.24, 0.5); float2 sid = floor(back / sc), sf = frac(back / sc);
            float sh = NHash(sid + seed * 1.9), sh2 = NHash(sid + 31.7 + seed);
            float goods = step(sf.y, 0.35 + 0.45 * sh) * step(0.1, sf.x) * step(0.14, sf.y) * step(back.y, 2.3) * step(0.15, sh2);
            float3 gc = lerp(float3(1.0, 0.35, 0.22), float3(0.25, 0.65, 0.75), sh2) * (0.35 + 0.65 * sh);
            float3 room = tint * (0.40 + 0.35 * saturate(back.y / 3) + (br - 0.5) * 0.3);
            room = lerp(room, room * 0.45, step(sf.y, 0.12) * step(back.y, 2.3));
            room = lerp(room, gc * tint * 0.9, goods * 0.75);
            // hanging lamps
            float lx = (frac((pr.x + par.x * 1.1) / 1.1 + hb) - 0.5) * 1.1, ly = pr.y + par.y * 1.1 - (top - 0.35);
            float ld = length(float2(lx, ly));
            room += tint * (0.9 * exp(-ld * ld * 14) + 1.0 * Aa(ld - 0.09, 0.03)) + tint * 0.25 * exp(-ld * 1.6);
            // things standing in the window
            float ix = floor(mid.x / 0.62 + hb * 3), hx = NHash(float2(ix, seed + 2.2)); float2 mp = float2((frac(mid.x / 0.62 + hb * 3) - 0.5) * 0.62, mid.y - d.y);
            float thing = hx < 0.3 ? max(abs(mp.x) - 0.17, mp.y - 0.25 - hx) : hx < 0.55 ? min(length(mp - float2(0, 1.22)) - 0.12, max(length((mp - float2(0, 0.55)) * float2(1, 0.42)) - 0.21, mp.y - 1.05)) : hx < 0.8 ? length((mp - float2(0, 0.2)) * float2(1, 1.1)) - 0.21 : 9;
            if (type == 0) room = lerp(room, tint * float3(0.16, 0.08, 0.13), Aa(thing, aa + 0.005) * 0.85);
            float st = frac((pr.x * 0.7 + pr.y * 0.4) * 0.45 + dot(v.xz, right.xz) * 0.6 + hb);
            room += 0.05 * Aa(abs(st - 0.5) - 0.06, 0.01 + aa);
            glassMask = inner * (1 - bars); emis = room * 1.15;
            alb = lerp(alb, lerp(base * 0.5, float3(0.03, 0.025, 0.05), 0.6), inner * bars);
            alb += tint * 0.05 * exp(-max(s, 0) * 5) * (1 - win);
        }
    }
    float3 c = CityLit(alb, i.ws, n, v, 0, lerp(brL, br, 0.5));
    c = lerp(c, emis, glassMask);
    return half4(Blackout(MixFog(c, i.fog), i.ws), 1);
}

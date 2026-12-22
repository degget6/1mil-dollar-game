half4 F(I i) : SV_Target
{
    float see = SmoothAlpha(SeeThrough(i.ws), i.pos.xy); clip(see - 0.02);
    float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
    float3 alb = SRGBToLin(i.col.rgb);
    float glow = saturate(1 - i.col.a * 2.5), gloss = saturate(1 - abs(i.col.a - 0.5) * 4);
    float leaf = saturate(1 - abs(i.col.a - 0.75) * 10), br = BrushWS(i.ws * 1.3, n);
    if (leaf > 0.5)
    {   // clumps of painted leaves: light tips over dark gaps
        float3 q = i.ws * 4.5; float a = NNoise(q.xy + q.z * 0.7), b = NNoise(q.zy * 1.9 + q.x * 1.1);
        float d = a * 0.6 + b * 0.4; alb *= 0.62 + 0.5 * smoothstep(0.30, 0.42, d) + 0.42 * smoothstep(0.54, 0.62, d);
        n = normalize(n + (float3(a, b, d) - 0.5) * 0.9); br = d;
    }
    float3 c = CityLit(alb, i.ws, n, v, gloss, br);
    c = lerp(c, alb * _Glow, glow);
    return half4(MixFog(c, i.fog), see);
}

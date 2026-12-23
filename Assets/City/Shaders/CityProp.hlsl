half4 F(I i) : SV_Target
{
    float vis = SeeThrough(i.ws);
#ifdef LOD_FADE_CROSSFADE
    vis *= unity_LODFade.x > 0 ? unity_LODFade.x : 1 + unity_LODFade.x; // far and near version of a district swap softly
#endif
    float see = SmoothAlpha(vis, i.pos.xy); clip(see - 0.02);
    float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
    float3 alb = SRGBToLin(i.col.rgb);
    float glow = saturate(1 - i.col.a * 2.5), gloss = saturate(1 - abs(i.col.a - 0.5) * 4);
    float leaf = saturate(1 - abs(i.col.a - 0.75) * 10), br = BrushWS(i.ws * 1.3, n);
    if (leaf > 0.5)
    {   // clumps of painted leaves: light tips over dark gaps
        float3 q = i.ws * 3.4; float a = NNoise(float2(q.x + q.y * 0.6 + q.z * 0.7, q.y * 1.7 - q.x * 0.5)), b = NNoise(float2(q.z + q.y * 0.8, q.y * 3.1 - q.z) * 1.4 + q.x * 1.1);
        float d = a * 0.6 + b * 0.4; alb *= 0.70 + 0.26 * smoothstep(0.28, 0.44, d) + 0.30 * smoothstep(0.54, 0.66, d);
        n = normalize(n + (float3(a, b, d) - 0.5) * 0.9); br = d;
    }
    float3 c = CityLit(alb, i.ws, n, v, gloss, br);
    c = lerp(c, alb * _Glow, glow);
    return half4(Blackout(MixFog(c, i.fog), i.ws), see);
}

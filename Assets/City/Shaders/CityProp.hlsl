half4 F(I i) : SV_Target
{
    float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
    float3 alb = SRGBToLin(i.col.rgb);
    float glow = saturate(1 - i.col.a * 2.5), gloss = saturate(1 - abs(i.col.a - 0.5) * 4);
    float3 c = CityLit(alb, i.ws, n, v, gloss, BrushWS(i.ws * 1.3, n));
    c = lerp(c, alb * _Glow, glow);
    return half4(MixFog(c, i.fog), 1);
}

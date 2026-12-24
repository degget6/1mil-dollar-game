// All flat effects in one instanced shader. Premultiplied output: alpha 0 adds light, alpha 1 covers.
Shader "Night/Fx"
{
    Properties { _Mode("Mode", Float) = 0 [Enum(Off,0,On,8)] _ZT("ZTest off=0, on=4", Float) = 4 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma multi_compile_instancing
            #include "NightToon.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Mode; float _ZT; CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Col)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Par)   // x progress 0..1, y angle/length, z seed, w inner radius. Mode 7 = heroine's ring, 9 = the light of a lantern on the snow
            UNITY_INSTANCING_BUFFER_END(Props)
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct I { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            I V(A a)
            {
                I o; UNITY_SETUP_INSTANCE_ID(a); UNITY_TRANSFER_INSTANCE_ID(a, o);
                float4 k = UNITY_ACCESS_INSTANCED_PROP(Props, _Par); float3 p = a.pos.xyz;
                if (_Mode < 0.5)
                {   // slash: strip bent into an arc in the XZ plane
                    float ang = (a.uv.x - 0.5) * radians(k.y); float r = lerp(k.w, 1, a.uv.y);
                    p = float3(sin(ang) * r, 0.12 * sin(a.uv.x * 6.283 + k.z) , cos(ang) * r);
                }
                if (_Mode > 1.5 && _Mode < 2.5)
                {   // glow: always faces the camera
                    float3 c = TransformObjectToWorld(float3(0,0,0)); float s = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                    o.ws = c + (UNITY_MATRIX_V[0].xyz * p.x + UNITY_MATRIX_V[1].xyz * p.y) * s; o.pos = TransformWorldToHClip(o.ws); o.uv = a.uv; return o;
                }
                if (_Mode > 2.5 && _Mode < 3.5 && k.w > 2.5)
                {   // Volt's bolt: one ribbon that turns round its axis to the camera
                    float3 c = TransformObjectToWorld(float3(0, p.y, 0)); float3 side = normalize(cross(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21), GetCameraPositionWS() - c) + 1e-5);
                    o.ws = c + side * p.x * length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)); o.pos = TransformWorldToHClip(o.ws); o.uv = a.uv; return o;
                }
                if (_Mode > 7.5 && _Mode < 8.5)
                {   // flame: upright, turns to the camera, stands on its origin
                    float3 c = TransformObjectToWorld(float3(0,0,0)), side = normalize(float3(UNITY_MATRIX_V[0].x, 0, UNITY_MATRIX_V[0].z));
                    o.ws = c + side * p.x * length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)) + float3(0, a.uv.y * length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)), 0); o.pos = TransformWorldToHClip(o.ws); o.uv = a.uv; return o;
                }
                o.ws = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(o.ws); o.uv = a.uv; return o;
            }
            // How far a broken line stands off its axis: straight pieces between random corners, both ends pinned.
            float Jag(float y, float n, float seed) { float s = y * n, i = floor(s); return (lerp(NHash(float2(i, seed)), NHash(float2(i + 1, seed)), s - i) - 0.5) * saturate(y * 5) * saturate((1 - y) * 5); }
            half4 F(I i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _Col), k = UNITY_ACCESS_INSTANCED_PROP(Props, _Par); float2 u = i.uv; float a = 0;
                if (_Mode < 0.5)
                {
                    float head = k.x * 1.7, d = head - u.x; float body = smoothstep(0, 0.04, d) * saturate(1 - d / 0.75) * saturate((1 - k.x) * 4);
                    float st = NNoise(float2(u.y * 16 + k.z * 7, u.x * 3.5)); float edge = smoothstep(0, 0.35, u.y) * smoothstep(1.0, 0.93, u.y);
                    a = body * edge * smoothstep(0.62 - u.y * 0.55, 0.75 - u.y * 0.4, st + 0.12);
                    float hot = smoothstep(0.72, 0.95, u.y) * body;
                    return half4((c.rgb * a * 0.72 + hot * lerp(c.rgb, saturate(c.a), 0.45) * 0.8), saturate(a * c.a));
                }
                float2 q = u * 2 - 1; float r = length(q);
                if (_Mode < 1.5)
                {   // warning circle: rim, filling centre, moving strokes
                    float n = BrushUV(i.ws.xz * 1.4 + _Time.y * 0.5); float rim = smoothstep(0.9, 0.93, r) * smoothstep(1.0, 0.97, r); float fill = smoothstep(k.x + 0.02, k.x - 0.02, r);
                    a = rim + (0.16 + fill * 0.32) * step(r, 0.97) * (0.55 + 0.9 * n); a *= smoothstep(1.02, 0.98, r); return half4(c.rgb * a, a * c.a);
                }
                if (_Mode < 2.5) { a = saturate(1 - r); a = a * a * (1 + smoothstep(0.75, 1, a)); return half4(c.rgb * a, a * c.a); }
                if (_Mode < 3.5)
                {   // beam / lightning: uv.x across, uv.y along
                    if (k.w > 2.5)
                    {   // k.y corners, k.z seed; the line jumps to another shape four times in its life, a thinner fork leaves it on the way
                        float seed = k.z + floor(k.x * 4) * 7.3, at = Jag(u.y, k.y, seed) * 1.3, fork = at + Jag(u.y, k.y * 2.3, seed + 31) * 1.1 * smoothstep(0.1, 0.5, u.y); float x1 = abs(q.x - at), x2 = abs(q.x - fork), ends = smoothstep(0, 0.06, u.y) * smoothstep(1, 0.94, u.y);
                        float core = smoothstep(0.075, 0.03, x1) + 0.55 * smoothstep(0.045, 0.015, x2), halo = pow(saturate(1 - x1 * 2.4), 2) * 0.55 * ends, fade = saturate((1 - k.x) * 1.6); float hot = max(c.r, max(c.g, c.b));
                        return half4((lerp(c.rgb, hot.xxx, 0.6) * core + c.rgb * halo) * fade, 0);
                    }
                    float w = (NNoise(float2(u.y * k.y, k.z)) - 0.5) * 0.55 * step(0.001, k.w); float x = abs(q.x + w * 1.4);
                    a = smoothstep(1, 0, x) * 0.35 + smoothstep(0.28, 0.05, x) * 1.4; a *= saturate((1 - k.x) * 1.5) * (k.w > 0 ? 1 : (1 - u.y) * (0.75 + 0.25 * sin(_Time.y * 4 - u.y * 9)));
                    return half4(c.rgb * a, a * c.a);
                }
                if (_Mode < 4.5)
                {   // warning lane, arrows run forward
                    float ar = frac(u.y * k.y * 0.4 - _Time.y * 1.6 + abs(q.x) * 0.6); float rim = smoothstep(0.86, 0.92, abs(q.x));
                    a = rim * 0.9 + 0.16 + 0.35 * step(0.5, ar) + 0.3 * step(u.y, k.x); a *= 0.8; return half4(c.rgb * a, a * c.a);
                }
                if (_Mode > 8.5)
                {   // light of a fire on the ground: soft pool (k.w) and a rim of the same width at every size (k.z), k.y dashes that crawl along it, k.x how much of the circle is there
                    float R = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), e = 0.26 / R, an = atan2(q.x, q.y) / 6.2832 + 0.5; float rim = smoothstep(1 - e, 1 - e * 0.75, r) * smoothstep(1, 1 - e * 0.25, r) * step(an, k.x); if (k.y > 0) rim *= step(0.38, frac(an * k.y + _Time.y * 0.25));
                    a = pow(saturate(1 - r), 1.3) * k.w * (0.8 + 0.4 * NNoise(i.ws.xz * 0.9 + _Time.y * 0.2)) + rim * k.z; return half4(c.rgb * a, a * c.a);
                }
                if (_Mode > 7.5)
                {   // tongue of fire: orange outside, yellow heart, the tip licks sideways
                    float n = NNoise(float2(u.x * 2.5 + k.z * 7, u.y * 2.2 - _Time.y * 2.6 + k.z)), n2 = NNoise(float2(u.x * 6 + k.z * 3, u.y * 5 - _Time.y * 4)); float x = abs(q.x + (n - 0.5) * 1.5 * u.y);
                    float w = pow(saturate(1 - u.y), 0.75) * 0.72 * smoothstep(-0.12, 0.16, u.y) + (n2 - 0.5) * 0.3 * u.y; float body = smoothstep(0, 0.09, w - x), heart = smoothstep(0, 0.1, w * 0.5 - x - u.y * 0.22);
                    return half4(lerp(c.rgb, float3(1.9, 0.62, 0.04), heart) * body * k.w, body * 0.8 * k.w);
                }
                if (_Mode > 6.5)
                {   // where the heroine stands: soft shade, thin bright ring, a notch in the running direction
                    float an = abs(atan2(q.x, q.y)); float ring = smoothstep(0.80, 0.84, r) * smoothstep(0.93, 0.89, r) * (0.75 + 0.25 * NNoise(i.ws.xz * 5)); float tip = smoothstep(0.30, 0.0, an) * smoothstep(0.80, 0.86, r) * smoothstep(1.0, 0.92, r);
                    return half4(c.rgb * (ring + tip), saturate(smoothstep(0.85, 0.2, r) * 0.38 + ring * 0.4));
                }
                // 5 shock ring
                float w2 = 0.11 * (1 - k.x) + 0.01; float rr = lerp(0.15, 0.98, 1 - (1 - k.x) * (1 - k.x));
                a = smoothstep(w2, 0, abs(r - rr)) * (1 - k.x) * (0.5 + NNoise(float2(atan2(q.y, q.x) * 9, k.z)));
                return half4(c.rgb * a, a * c.a);
            }
            ENDHLSL
        }
    }
}

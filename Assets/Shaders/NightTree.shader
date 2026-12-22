// The skill circle: living disc, glowing paths, node pictures, light. One shader, a mode per material. Time comes from the script, the game is paused here.
// Premultiplied output: alpha 0 adds light, alpha 1 covers.
Shader "Night/Tree"
{
    Properties { [PerRendererData] _MainTex("Sprite", 2D) = "white" {} _Mode("0 disc, 1 paths, 2 picture, 3 light, 4 aim, 5 burst, 6 ranks", Float) = 0 _State("0 locked, 1 poor, 2 can, 3 own", Float) = 3 _Hot("light of the sides", Vector) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex V
            #pragma fragment F
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Mode, _State, _NightUi; float4 _Hot;
            struct A { float4 pos : POSITION; float4 col : COLOR; float4 uv : TEXCOORD0; };
            struct I { float4 pos : SV_POSITION; float4 col : COLOR; float4 uv : TEXCOORD0; };
            I V(A a) { I o; o.pos = UnityObjectToClipPos(a.pos); o.col = a.col; o.uv = a.uv; return o; }
            float H(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float N(float2 p) { float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            float Fbm(float2 p) { return N(p) * .55 + N(p * 2.07 + 7.3) * .3 + N(p * 4.3 + 3.1) * .15; }
            float3 L(float3 c) { return c * c * (c * .3 + .7); } // sRGB numbers to light

            // one stroke of lightning that lives for a moment: x wanders along y
            float Arc(float2 p, float seed, float t)
            {
                float k = t * .55 + seed * 3.7, n = floor(k), f = frac(k); if (f > .32) return 0; float h = H(float2(n, seed * 17.1)), x0 = (h - .5) * 1.5, lean = (H(float2(seed, n)) - .5) * .9;
                float path = x0 + (1 - p.y) * lean + (Fbm(float2(p.y * 5 + n * 3, seed * 9 + floor(t * 18) * .37)) - .5) * .42, d = abs(p.x - path), len = smoothstep(.12, .3, p.y);
                return (.0045 / (d + .003) + exp(-d * 26) * .22) * len * (1 - f / .32) * (.55 + .45 * step(.4, H(float2(floor(t * 24), seed))));
            }
            // specks that travel inside cells: p already carries the motion
            float Speck(float2 p, float2 size, float r, float seed) { float2 c = floor(p), f = p - c, o = float2(H(c + seed), H(c.yx + seed * 2.3)) * .6 + .2; float on = step(.62, H(c + seed * 5.1)); float2 d = (f - o) * size; return on * smoothstep(r, r * .15, length(d)); }

            float4 Disc(I i)
            {
                float2 p = i.uv.xy * 2 - 1; float r = length(p) * 540, aa = fwidth(r); float edge = 1 - smoothstep(526 - aa, 526 + aa, r); clip(edge - .002);
                float t = _NightUi; float3 c = tex2D(_MainTex, i.uv.xy).rgb; if (r > 489) return float4(c * edge * 1.05, edge) * i.col.a;
                float wob = (N(p * 7) - .5) * .06; float ax = abs(p.x) + wob, ay = abs(p.y); int side = ay > ax ? (p.y > 0 ? 0 : 2) : (p.x > 0 ? 1 : 3); float hot = _Hot[side], seam = smoothstep(.0, .09, abs(ay - ax)), far = smoothstep(.16, .5, r / 540); float3 add = 0;
                c *= lerp(.5, .92, hot);
                if (side == 0)
                {   // storm: rolling light inside the clouds, arcs
                    float sheet = pow(saturate(Fbm(float2(p.x * 2.4 - t * .05, p.y * 3.4 + t * .03)) * 1.3 - .25), 2); float fl = H(floor(t * 9)) * step(.86, H(floor(t * 1.3) + 3)); c *= .8 + sheet * .9 + fl * .5;
                    add = L(float3(.42, .78, 1)) * (Arc(p, 1, t) + Arc(p, 2.3, t + .9) + Arc(p, 4.1, t + 1.7)) * (.35 + .75 * hot);
                }
                else if (side == 1)
                {   // fire: licking flames from below, embers
                    float2 q = float2(p.x * 4.6, p.y * 2.4 - t * .75); q.x += (N(float2(p.y * 5 - t * 1.4, 3)) - .5) * .7; float f = Fbm(q) + Fbm(q * 2.1 + 4) * .35; float h = f + (p.x - .55) * .16 - p.y * .2;
                    add = (L(float3(.6, .13, .06)) * smoothstep(.62, .67, h) + L(float3(.74, .3, .07)) * smoothstep(.77, .81, h) + L(float3(.72, .5, .2)) * smoothstep(.91, .95, h)) * (.22 + .4 * hot); // three flat tones, like cut paper
                    float e = 0; for (int k = 0; k < 3; k++) { float s = 7 + k * 4; e += Speck(float2(p.x * s + sin(t * .9 + p.y * 5 + k) * .35, p.y * s * .8 - t * (1.1 + k * .35)), 1, .11, k + 1) * (.8 - k * .2); } add += L(float3(1, .62, .2)) * e * (.6 + .9 * hot);
                }
                else if (side == 2)
                {   // moon: dust hangs and twinkles, the tide moves
                    float d = 0; for (int k = 0; k < 3; k++) { float s = 9 + k * 5; float2 q = float2(p.x * s + t * (.07 + k * .05), p.y * s + sin(t * .3 + k) * .2); d += Speck(q, 1, .08, k + 7) * (.45 + .55 * sin(t * 1.7 + H(floor(q)) * 40)); } add = L(float3(.86, .78, 1)) * max(0, d) * (.5 + .7 * hot);
                    float sea = smoothstep(-.6, -.66, p.y); float w = sin(p.y * 74 + sin(p.x * 9 + t * .8) * 1.5 + t * 1.5) * .5 + .5; w = pow(w, 7) * N(float2(p.x * 9 - t * .5, p.y * 22)); add += L(float3(.62, .56, 1)) * sea * w * (.5 + .6 * hot);
                    float glint = exp(-pow(p.x * 5.5, 2)) * sea * pow(N(float2(p.x * 7, p.y * 40 + t * 1.6)), 3); add += L(float3(1, .88, .7)) * glint * 1.3; float2 m = p - float2(0, -.484); c += L(float3(.6, .48, .95)) * exp(-dot(m, m) * 26) * (.16 + .07 * sin(t * .9)) * (.4 + .6 * hot);
                }
                else
                {   // wind: streaks and leaves
                    float2 q = float2(p.x * 1.7 - t * .62, p.y * 15 + sin(p.x * 4 - t * .8) * 1.3); float s = smoothstep(.66, .95, N(q) * .75 + N(q * float2(2.3, 1.9) - float2(t * .5, 0)) * .4); add = L(float3(.6, 1, .84)) * s * (.18 + .3 * hot);
                    for (int k = 0; k < 2; k++) { float z = 5 + k * 2.5; float2 g = float2(p.x * z - t * (.75 + k * .3), p.y * z + sin(p.x * 3 + t + k) * .35), cell = floor(g), f = g - cell; float h = H(cell + k * 9.7); if (h > .7) { float2 o = f - (float2(H(cell.yx + 2), H(cell + 4)) * .5 + .25); float an = t * (1.4 + h) + h * 30, cs = cos(an), sn = sin(an); o = float2(o.x * cs - o.y * sn, o.x * sn + o.y * cs); o.y /= .32 + .3 * abs(sin(t * 2.1 + h * 50)); float leaf = smoothstep(.17, .13, length(o) + abs(o.x) * .25); float3 lc = lerp(L(float3(.45, .85, .32)), L(float3(.95, .78, .25)), step(.86, h)) * (.55 + .5 * step(0, o.y)); c = lerp(c, lc * lerp(.55, 1, hot), leaf * .9); } }
                }
                c += add * seam * far; c *= .7 + .3 * seam; float ring = smoothstep(489, 470, r); return float4(c * (.55 + .45 * ring), 1) * i.col.a;
            }
            // uv: x units along, y -1..1 across (13 units half width), z 0..1 along, w how far the light has run (+2 = this way leads to the wanted node)
            float4 Path(I i)
            {
                float want = step(1.5, i.uv.w), lit = i.uv.w - want * 2, d = abs(i.uv.y) * 13, t = _NightUi, on = lit > .001 ? smoothstep(lit + .012, lit - .012, i.uv.z) : 0;
                float3 e = i.col.rgb; float aa = fwidth(d) + .4, casing = 1 - smoothstep(4.6, 4.6 + aa, d), core = 1 - smoothstep(1.8, 1.8 + aa, d); float n = N(float2(i.uv.x * .06 - t * 1.5, i.uv.y * 2 + i.uv.x * .013)), run = pow(frac(i.uv.x * .008 - t * .55), 6);
                float3 off = lerp(L(float3(.1, .08, .18)), L(float3(.42, .37, .6)), core) ; off += e * core * i.col.a * .55; float dash = smoothstep(.35, .5, abs(frac(i.uv.x * .045 - t * 1.1) - .5) * 2);
                off = lerp(off, lerp(L(float3(.16, .1, .1)), L(float3(1, .86, .5)), core * dash) , want); float4 o = float4(off * casing, casing * .92);
                float glow = exp(-d * d * .035) * (.55 + .5 * n); float3 l = e * glow * .9 + (e * .9 + .35) * (1 - smoothstep(2.4, 2.4 + aa, d)) * (.75 + .5 * n + run * 1.6); o = lerp(o, float4(l, casing * .9), on);
                float head = lit > .001 && lit < .995 ? exp(-pow((i.uv.z - lit) * 26, 2)) * exp(-d * d * .03) : 0; o.rgb += (e + .6) * head * 1.6; return o;
            }
            float4 Picture(I i)
            {
                float2 q = i.uv.xy * 2 - 1; float r = length(q), aa = fwidth(r), m = 1 - smoothstep(1 - aa * 1.5, 1, r); clip(m - .002); float4 x = tex2D(_MainTex, .5 + q * .485); float3 e = i.col.rgb, c = x.rgb; float s = saturate(x.a * 2 - 1), g = dot(c, float3(.3, .59, .11)), t = _NightUi;
                if (_State < .5) c = lerp(e * .025 + L(float3(.05, .04, .1)), e * (.06 + .2 * g) + L(float3(.13, .11, .22)) * (.6 + g), s); // only its shape in the dark
                else if (_State < 1.5) c = lerp(g.xxx, c, .55) * .5;
                else if (_State < 2.5) c = c * (.9 + .16 * sin(t * 4)) ;
                else { float w = frac(t * .16 + (i.pos.x - i.pos.y) * .0002), sh = smoothstep(.09, 0, abs((q.x + q.y) * .3 - (w * 5 - 2.5))); c += (c * .6 + .08) * sh * .7; }
                c += e * smoothstep(.72, 1, r) * (_State > 2.5 ? .55 : _State > 1.5 ? .3 : 0); c *= 1 - .55 * smoothstep(.8, 1, r) * (_State > 2.5 ? .4 : 1); return float4(c * m, m) * i.col.a;
            }
            // uv.z: number of ranks + 16 * state (0 locked, 1 waits, 2 next can be bought, 3 finished), uv.w: ranks taken. One unit is a unit of a small medallion.
            float4 Gauge(I i)
            {
                float2 q = i.uv.xy * 2 - 1; float r = length(q) * 49, aa = fwidth(r), look = floor(i.uv.z / 16 + .01), n = round(i.uv.z - look * 16), fill = i.uv.w, t = _NightUi, dr = abs(r - 39) - 4.2; float3 gold = lerp(L(float3(1, .62, .14)), L(float3(1, .9, .48)), smoothstep(-.9, .9, q.y)), ink = L(float3(.07, .05, .13));
                if (look > 2.5) { float g = pow(saturate(cos(atan2(q.y, q.x) - t * 1.3)), 24), b = smoothstep(aa, -aa, dr), k = smoothstep(aa, -aa, dr - 1.8); return float4(lerp(ink, gold * (1 + .25 * sin(r * 1.1)) + g * .8, b) * k, k) * i.col.a; }
                float th = frac((210 - degrees(atan2(q.y, q.x))) / 360) * 360; if (th > 300) th -= 360; float s = 240 / n, k = clamp(floor(th / s), 0, n - 1), al = (abs(th - (k + .5) * s) - s * .5) * .01745 * r + 1.9; float2 o = float2(dr, al) + 1.6; float sd = length(max(o, 0)) + min(max(o.x, o.y), 0) - 1.6;
                float on = step(th / s, fill) * step(.001, fill), next = look > 1.5 ? step(abs(k - floor(fill + .01)), .1) : 0; float3 slot = L(float3(.36, .32, .5)) * (look < .5 ? .45 : 1); slot = lerp(slot, L(float3(1, .95, .85)), next * (.3 + .3 * sin(t * 4)));
                float body = smoothstep(aa, -aa, sd), casing = smoothstep(aa, -aa, sd - 2.2); return float4(lerp(ink, lerp(slot, gold * 1.1, on), body) * casing, casing) * i.col.a;
            }
            float4 F(I i) : SV_Target
            {
                if (_Mode > 5.5) return Gauge(i);
                if (_Mode < .5) return Disc(i); if (_Mode < 1.5) return Path(i); if (_Mode < 2.5) return Picture(i); float t = _NightUi;
                if (_Mode < 3.5) { float4 x = tex2D(_MainTex, i.uv.xy); float p = _State > .5 ? .78 + .22 * sin(t * 4) : 1; return float4(i.col.rgb * x.a * i.col.a * p, 0); }
                float2 q = i.uv.xy * 2 - 1; float r = length(q);
                if (_Mode < 4.5) { float a = atan2(q.y, q.x), aa = fwidth(r), z = frac(a / 6.2832 * 4 + t * .12), seg = smoothstep(.1, .13, z) * smoothstep(.9, .87, z), b = smoothstep(.86 - aa, .86, r) * smoothstep(.93 + aa, .93, r), g = exp(-abs(r - .895) * 26) * .5; return float4(i.col.rgb * (b * seg * 1.3 + g * (.75 + .25 * sin(t * 5))), b * seg * .5) * i.col.a; }
                float k = i.col.a, rr = 1 - pow(1 - k, 3), ring = exp(-pow((r - rr * .92) * lerp(9, 22, k), 2)) * (1 - k), ray = pow(N(q / max(r, .001) * 6 + 9 - k * 2) , 3) * smoothstep(rr + .05, rr * .3, r) * (1 - k) * 2.2, core = exp(-r * r * 22) * pow(1 - k, 3) * 2.5; return float4((i.col.rgb * (ring * 1.6 + ray) + core) * smoothstep(1, .9, r), 0);
            }
            ENDCG
        }
    }
}

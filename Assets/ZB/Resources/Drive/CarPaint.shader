// Paints blood, scrapes, soot and cracks onto a car while the game runs. The car's own mesh is drawn flat, laid out by its texture coordinates, into a copy of
// its pictures; each texel knows where on the car it sits, so a splash falls across panel gaps as it would in life. Plain enough for every renderer.
Shader "Hidden/ZB/CarPaint"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off
        HLSLINCLUDE
        #pragma target 3.0
        #include "UnityCG.cginc"
        sampler2D _Was; float4x4 _ToCar; float4 _Tint, _Fit; float4 _At[8], _Way[8]; float _Count, _Kind;   // _Kind 0 colour, 1 mask, 2 window
        struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
        struct V { float4 c : SV_POSITION; float2 uv : TEXCOORD0; float3 p : TEXCOORD1; };
        V vert(A a)
        {
            V o; o.uv = a.uv * _Fit.xy + _Fit.zw; float2 q = o.uv * 2 - 1;
            #if UNITY_UV_STARTS_AT_TOP
            q.y = -q.y;
            #endif
            o.c = float4(q, .5, 1); o.p = mul(_ToCar, float4(a.p.xyz, 1)).xyz; return o;
        }
        float hash(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
        float noise(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(hash(i), hash(i + float3(1, 0, 0)), f.x), lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x), lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z); }
        float fbm(float3 p) { return noise(p) * .55 + noise(p * 2.1 + 7) * .28 + noise(p * 4.3 + 3) * .17; }
        // small round drops scattered through space; thinner the higher the bar
        float drops(float3 p, float bar) { float3 i = floor(p), f = frac(p); float best = 0; for (int x = 0; x < 2; x++) for (int y = 0; y < 2; y++) for (int z = 0; z < 2; z++) { float3 c = float3(x, y, z), k = i + c; float h = hash(k + 5); if (h < bar) continue; float3 m = c + .35 * (float3(hash(k + 11), hash(k + 17), hash(k + 23)) - .5) - f; best = max(best, smoothstep(.40 * h, .28 * h, length(m))); } return best; }

        // x how much is covered, y how thick
        float2 Blood(float3 p, float4 at, float3 way, float seed)
        {
            float3 v = p - at.xyz; float along = dot(v, way); float3 side = v - way * along; float r = at.w, l = along > 0 ? along / (r * 2.6) : -along / (r * .8), s = length(side) / (r * (.55 + .30 * saturate(along / r))), d = sqrt(l * l + s * s); if (d > 1.7) return 0;
            float n = fbm(p * 13 + seed * 3.1), fine = fbm(p * 46 + seed); float body = smoothstep(1.02, .72, d + (n - .5) * 1.5 + (fine - .5) * .25); float3 q = p * 34 + seed; float dots = drops(q, .62 + .30 * saturate(d - .35)) * step(d, 1.65) + drops(p * 71 + seed, .72 + .2 * saturate(d - .5));
            return float2(saturate(body + dots * .95), body * (.4 + n));
        }
        float2 Scrape(float3 p, float4 at, float3 way, float seed)
        {
            float3 v = p - at.xyz; float d = length(v) / at.w; if (d > 1.3) return 0; float3 a = normalize(cross(way, float3(.31, .92, .23))), b = normalize(cross(way, a)); float lines_ = noise(float3(dot(v, b) * 95, dot(v, a) * 7, seed)), chips = fbm(p * 30 + seed), spot = smoothstep(1, .25, d);
            return float2(saturate(smoothstep(.70 - .30 * spot, .80 - .28 * spot, lines_) * spot * 1.2 + smoothstep(.66, .74, chips + spot * .16) * spot), smoothstep(.55, .75, lines_));
        }
        // A struck pane: a pale bruise, spokes that wander, broken rings between them.
        float Crack(float2 v, float r, float seed)
        {
            float d = length(v) / r; if (d > 1) return 0; float a = atan2(v.y, v.x) / 6.2831853 + .5; float spokes = 11 + floor(hash(float3(seed, 1, 2)) * 6), wander = (noise(float3(v * 14, seed)) - .5) * .30 * d; float t = (a + wander / spokes * 2) * spokes, i = floor(t), f = abs(frac(t) - .5), reach = .35 + .65 * hash(float3(i, seed, 4)); float w = .0016 / max(length(v) * 6.28 / spokes, .002);
            float k = smoothstep(w * 2, w, abs(f - .5 + .5 * 0) * 1 + 0) * step(d, reach); k = max(k, smoothstep(w * 2.2, w * .9, f) * step(d, reach)); float ring = abs(frac(d * 5 + (hash(float3(i, seed, 9)) - .5) * .7 + f * .35) - .5) * r / 5; k = max(k, smoothstep(.0022, .0010, ring) * step(d, reach * .8) * step(.35, hash(float3(i, floor(d * 5), seed)))); return saturate(k + smoothstep(.085, .015, d) * .9);
        }
        float4 frag(V i) : SV_Target
        {
            float4 c = tex2D(_Was, i.uv); int n = (int)_Count;
            for (int k = 0; k < 8; k++)
            {
                if (k >= n) break; float4 at = _At[k]; float3 way = _Way[k].xyz; float type = _Way[k].w, seed = dot(at.xyz, float3(17.3, 9.1, 23.7)) + at.w * 40;
                if (_Kind > 1.5)
                {
                    if (type < .5) { float2 b = Blood(i.p, at, way, seed); c = lerp(c, float4(.055, .0045, .0035, saturate(.62 + b.y * .5)), b.x * .95); }
                    else if (type > 2.5 && type < 3.5) { float3 v = i.p - at.xyz; float3 up = normalize(float3(0, .72, -.62)); float x = Crack(float2(v.x, dot(v, up)), at.w, seed); c = lerp(c, float4(.62, .67, .66, .90), x * .85); }
                    else if (type > 3.5)
                    {   // the wipers have gone over it once: two fans, dragged clean but not quite
                        float2 q = float2(i.p.x, i.p.y); float wiped = 0, rim = 0, turn = 0; for (int s = 0; s < 2; s++) { float2 o = q - float2(at.x + s * at.z, at.y); float l = length(o * float2(1, 1.25)); float on = smoothstep(at.w, at.w - .012, l) * smoothstep(.10, .14, l) * step(-.01, o.y); if (on > wiped) { wiped = on; turn = l; } rim = max(rim, smoothstep(.030, .004, abs(l - at.w - .008)) * step(0, o.y)); }
                        float streak = noise(float3(turn * 105, i.p.x * 1.5, seed)), smear = smoothstep(.48, .78, streak) * .55 + .16; c = lerp(c, lerp(float4(.10, .13, .13, .30), float4(.060, .008, .006, .72), smear), wiped * .94);
                        c = lerp(c, float4(.050, .0045, .0035, .88), rim * smoothstep(.30, .62, noise(float3(q * 24, seed))));      // what the blade pushed aside
                    }
                    continue;
                }
                if (type < .5) { float2 b = Blood(i.p, at, way, seed); c = _Kind < .5 ? lerp(c, float4(lerp(float3(.085, .0055, .004), float3(.035, .003, .0025), saturate(b.y)), 1), b.x * .94) : lerp(c, float4(0, c.g, c.b, lerp(.86, .70, saturate(b.y))), b.x * .94); }
                else if (type < 1.5) { float2 s = Scrape(i.p, at, way, seed); c = _Kind < .5 ? lerp(c, float4(lerp(float3(.115, .108, .10), float3(.36, .355, .35), s.y), 1), s.x * .9) : lerp(c, float4(s.y, c.g, c.b, lerp(.30, .56, s.y)), s.x * .9); }
                else if (type < 2.5) { float d = length(i.p - at.xyz) / at.w + (fbm(i.p * 9 + seed) - .5) * .7; float s = smoothstep(1, .35, d); c = _Kind < .5 ? lerp(c, float4(.012, .011, .010, 1), s * .92) : lerp(c, float4(0, c.g, c.b, .12), s * .9); }
            }
            return c;
        }
        float4 tint(V i) : SV_Target { return tex2D(_Was, i.uv) * _Tint; }
        float4 fill(V i) : SV_Target { return _Tint; }
        ENDHLSL
        Pass { Name "splash" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL }
        Pass { Name "tint" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment tint
            ENDHLSL }
        Pass { Name "fill" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fill
            ENDHLSL }
    }
}

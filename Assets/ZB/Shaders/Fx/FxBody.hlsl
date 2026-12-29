// What every effect looks like. FxHd.shader (Mac) and the browser version give it the few things that differ between pipelines:
//   FxDepth(pixel)  depth of the solid scene    FxHaze(...)  fog in front of a point
// Colours are screen brightness: 1 is white on screen, more than 1 blooms. Lights come from FxLight.cs in the same scale.

TEXTURE2D(_Tex); SAMPLER(sampler_Tex); TEXTURE2D(_Tex2); SAMPLER(sampler_Tex2);
CBUFFER_START(UnityPerMaterial)
    float4 _Tex_ST, _Tex2_ST;
    float _Mode, _Gain, _Soft, _Near, _Flip, _Albedo, _Heat, _Haze, _ZTest;
CBUFFER_END
#define MAXL 8
float4 _FxLP[MAXL], _FxLC[MAXL], _FxLD[MAXL];   // place and reach; colour; spot direction and edge
float4 _FxAmb; float _FxLN;

struct A { float3 p : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V { float4 p : SV_POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; float3 w : TEXCOORD2; };

float h21(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float vn(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(h21(i), h21(i + float2(1, 0)), f.x), lerp(h21(i + float2(0, 1)), h21(i + 1), f.x), f.y); }
float fb(float2 p) { return vn(p) * .55 + vn(p * 2.13 + 7) * .29 + vn(p * 4.4 + 3) * .16; }

// what burning gas looks like from how hot it is: deep red, orange, yellow, nearly white
float3 Burn(float h)
{
    float3 c = lerp(float3(.20, .010, .000), float3(1.0, .165, .012), smoothstep(.0, .30, h));
    c = lerp(c, float3(1.55, .50, .060), smoothstep(.26, .62, h)); c = lerp(c, float3(2.3, 1.15, .32), smoothstep(.60, 1.0, h));
    return c * smoothstep(0, .10, h) * (.35 + 1.5 * h);
}

// light reaching a point from every lamp and flash nearby, sorted by the side it comes from
struct Six { float3 rt, lf, up, dn, fr, bk; };
Six Gather(float3 P, float3 T, float3 U, float3 F)
{
    Six g; float3 a = _FxAmb.rgb; g.rt = g.lf = g.fr = g.bk = a; g.up = a * 1.35; g.dn = a * .55;
    for (int i = 0; i < (int)_FxLN; i++)
    {
        float3 d = _FxLP[i].xyz - P; float q = dot(d, d), r = _FxLP[i].w; float k = saturate(1 - q * q / (r * r * r * r)); k *= k / (q + .7);   // softened close by: a flash inside smoke should not make a second sun
        d *= rsqrt(q + 1e-4); if (_FxLD[i].w > -1) { float e = saturate((dot(-d, _FxLD[i].xyz) - _FxLD[i].w) / max(_FxLC[i].w - _FxLD[i].w, .001)); k *= e * e; }
        float3 L = _FxLC[i].rgb * k, o = float3(dot(d, T), dot(d, U), dot(d, F)), s = o * o;
        if (o.x > 0) g.rt += L * s.x; else g.lf += L * s.x;
        if (o.y > 0) g.up += L * s.y; else g.dn += L * s.y;
        if (o.z > 0) g.fr += L * s.z; else g.bk += L * s.z;
    }
    // the lens clips long before thin smoke in a torch beam would turn to snow
    float3 t = g.rt + g.lf + g.up + g.dn + g.fr + g.bk; float q = 1 / (1 + .30 * max(t.r, max(t.g, t.b))); g.rt *= q; g.lf *= q; g.up *= q; g.dn *= q; g.fr *= q; g.bk *= q; return g;
}
float3 Sum(Six g) { return g.rt + g.lf + g.up + g.dn + g.fr + g.bk; }

V vert(A i)
{
    V o; UNITY_SETUP_INSTANCE_ID(i);
    o.w = FxWorld(i.p); o.p = FxClip(o.w); o.c = i.c; o.uv = i.uv; o.uv1 = i.uv1; return o;
}
float4 Sheet1(V i) { float4 a = SAMPLE_TEXTURE2D(_Tex, sampler_Tex, i.uv.xy); return _Flip > .5 ? lerp(a, SAMPLE_TEXTURE2D(_Tex, sampler_Tex, i.uv.zw), i.uv1.x) : a; }
float4 Sheet2(V i) { float4 a = SAMPLE_TEXTURE2D(_Tex2, sampler_Tex2, i.uv.xy); return _Flip > .5 ? lerp(a, SAMPLE_TEXTURE2D(_Tex2, sampler_Tex2, i.uv.zw), i.uv1.x) : a; }

// smoke and dust (0), the same with fire inside (1)
void Smoke(V i, bool fire, float3 T, float3 U, float3 P, float3 eye, out float3 col, out float al)
{
    float4 a = Sheet1(i), b = Sheet2(i); Six g = Gather(P, T, U, eye);
    col = (g.rt * a.r + g.lf * a.g + g.up * a.b + g.dn * b.r + g.bk * b.g * 1.25 + g.fr * b.b) * i.c.rgb * _Albedo; al = saturate(a.a * i.c.a);
    if (fire) { float h = b.a * b.a, lobes = smoothstep(.30, .95, (a.r + a.g + a.b) * .62); h *= lerp(1.05, .20, lobes); /* the fire shows in the clefts, the lobes in front of it have cooled */ col += Burn(saturate(h * 1.55) * _Heat) * _Gain * i.c.a / max(al, .05); al = saturate(al + h * .35 * i.c.a); }
}
// blood in the air (6): a wet film, dark where it is thick. Sheet: rg slope, b thickness, a cover
void Wet(V i, float3 T, float3 U, float3 P, float3 eye, out float3 col, out float al)
{
    float4 t = SAMPLE_TEXTURE2D(_Tex, sampler_Tex, i.uv.xy); float2 n = t.rg * 2 - 1; float3 N = normalize(T * n.x + U * n.y + eye * .55); Six g = Gather(P, T, U, eye);
    float3 o = float3(dot(N, T), dot(N, U), dot(N, eye)); float3 E = (o.x > 0 ? g.rt : g.lf) * abs(o.x) + (o.y > 0 ? g.up : g.dn) * abs(o.y) + g.fr * saturate(o.z);
    float shine = pow(saturate(o.x * .5 + o.y * .62 + o.z * .25), 14);
    col = i.c.rgb * lerp(1.0, .38, t.b) * (E + g.bk * (1 - t.b) * .8) * _Albedo + Sum(g) * shine * .10; al = saturate(t.a * i.c.a * lerp(.72, 1, t.b));
}
// the path of a blade (7): air dragged along by steel. v runs from hilt 0 to tip 1, u from old 0 to new 1; uv.w is heat
void Blade(V i, float3 P, float3 eye, out float3 col, out float al)
{
    float x = saturate(i.uv.x), y = i.uv.y; float st = vn(float2(y * 38, x * 1.3 + i.uv.z)) * .55 + vn(float2(y * 120 + 7, x * 2.1)) * .45; st = smoothstep(.36, .92, st);
    float veil = pow(y, 1.6) * x * x * (.10 + .60 * st) * smoothstep(1, .94, y), lip = smoothstep(.90, .985, y) * smoothstep(1, .992, y) * pow(x, 2.4), front = pow(x, 9) * pow(y, 1.4) * smoothstep(1, .97, y);
    float3 E = Sum(Gather(P, float3(1, 0, 0), float3(0, 1, 0), eye)) * .55 + _FxAmb.rgb * 3;
    al = saturate(veil * .55 + lip * .45 + front * .35) * i.c.a; col = i.c.rgb * E * (1 + 2.2 * lip) + float3(1.2, .42, .10) * i.uv.w * (lip * 2 + veil * .8) * _Gain;
}

float4 frag(V i) : SV_Target
{
    int m = (int)(_Mode + .5); float3 P = FxAbs(i.w); float2 u = i.uv.xy; float4 c = i.c; float3 col = 0; float al = 0; float kind = 0;   // kind 0 covers, 1 only brightens, 2 brightens and covers a little
    float3 eye = normalize(FxEye() - P);
    // the sheet's own right and up, found from how the picture lies on the screen, so any turn or mirror still lights properly
    float3 dx = ddx(P), dy = ddy(P); float2 ux = ddx(u), uy = ddy(u); float s = (ux.x * uy.y - ux.y * uy.x) < 0 ? -1 : 1;
    float3 T = normalize((dx * uy.y - dy * ux.y) * s + 1e-9), U = normalize((dy * ux.x - dx * uy.x) * s + 1e-9);

    if (m <= 1) Smoke(i, m == 1, T, U, P, eye, col, al);
    else if (m == 2)
    {   // flame: light, but thick flame hides a little of what is behind it. Blue above .5 turns it into a gas jet
        float h = Sheet1(i).a; h *= h; float k = h * _Heat; float3 f = Burn(saturate(k)); f = lerp(f, f.bbr * float3(1.1, 1.6, 2.4) + float3(.05, .22, .9) * k, saturate(c.b * 2 - 1));
        col = f * _Gain * c.r * c.a; al = saturate(h * 1.2) * .55 * c.a; kind = 2;
    }
    else if (m == 3)
    {   // spark or tracer: brightest at the leading end
        float k = pow(saturate(1 - abs(u.x * 2 - 1)), 1.5) * smoothstep(0, .15, u.y) * smoothstep(0, .06, 1 - u.y) * lerp(.25, 1, u.y); col = (c.rgb + pow(k, 3) * .6 * dot(c.rgb, .4)) * k * _Gain * c.a; kind = 1;
    }
    else if (m == 4) { col = c.rgb * pow(saturate(1 - length(u * 2 - 1)), 2.4) * _Gain * c.a; kind = 1; }                                  // soft glow
    else if (m == 5) { float h = SAMPLE_TEXTURE2D(_Tex, sampler_Tex, u).r; col = (Burn(saturate(h * 1.25)) + pow(h, 3) * 1.6) * c.rgb * _Gain * c.a; kind = 1; }   // muzzle flash
    else if (m == 6) Wet(i, T, U, P, eye, col, al);
    else if (m == 7) Blade(i, P, eye, col, al);
    else if (m == 8) { float d = abs(u.x * 2 - 1); col = (c.rgb * pow(saturate(1 - d), 3.2) * .55 + lerp(c.rgb, 1, .75) * pow(saturate(1 - d * 2.6), 1.6) * 2.4) * _Gain * c.a; kind = 1; }   // electric arc
    else if (m == 9)
    {   // pressure running over the ground: dust lifted in a thin wall, seen from above
        float2 q = u * 2 - 1; float d = length(q); float br = fb(float2(atan2(q.y, q.x) * 4, d * 3)); al = saturate(pow(smoothstep(.62, .96, d), 2) * smoothstep(1, .92, d) * smoothstep(.35, .85, br) * c.a); col = c.rgb * Sum(Gather(P + float3(0, .3, 0), float3(1, 0, 0), float3(0, 1, 0), eye)) * .5;
    }
    else { float3 E = Sum(Gather(P, T, U, eye)); al = smoothstep(1, .55, length(u * 2 - 1)) * c.a; col = c.rgb * E * .6 + E * pow(saturate(1 - length(u * 2 - 1 - float2(-.25, .35)) * 2.2), 2) * .8; }   // 10 drop of water

    float dep = FxOwnDepth(i.p), fade = saturate((dep - .16) / max(_Near, .001));
    if (_Soft > 0) fade *= saturate((FxDepth(i.p.xy) - dep) / _Soft);
    float3 hz; float ho; FxHaze(i.p, i.w, dep, hz, ho); ho *= _Haze; hz *= _Haze;
    if (kind > 0) return float4(max(col, 0) * fade * (1 - ho), kind == 2 ? al * fade : 0);
    al *= fade; return float4(max(col * (1 - ho) + hz, 0) * al, al);
}

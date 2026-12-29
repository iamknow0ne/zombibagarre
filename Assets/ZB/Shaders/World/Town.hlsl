// Every surface of the town, for the shader graphs Tools/world/graphs.py makes.
// Each graph is one call into a Surf... function here, so the whole look lives in this file.
#ifndef ZB_TOWN
#define ZB_TOWN
#ifdef SHADERGRAPH_PREVIEW
#define ZB_PREVIEW 1
#else
#define ZB_PREVIEW 0
#endif

float4 _ZBClimate;      // x how soaked the town is, y rain falling now, z seconds, w lightning
float _ZBGarden;        // 1 in Les Serres: cut gravel with wheel marks, and pools that show the sky from above
float _ZBPort;          // 1 at the harbour, whose ground is wet nearly everywhere
float4 _ZBHero;         // xyz the hero's chest, w 0 off, 1 top camera, 2 shoulder camera
float4 _ZBWorld;        // x width of the maps in metres, y half of it, z wound field: height in metres, w its floor
float4 _ZBWind;         // xz direction, w strength
float4 _ZBHall, _ZBHallK; // a hall one fights in: its rectangle (x0, z0, x1, z1); x height above which it opens to the top camera, y how far it has opened
#if !ZB_PREVIEW
TEXTURE2D(_ZBCtl);      // ground: puddles, dirt, leaves, tone
TEXTURE2D(_ZBHeight);   // ground height
TEXTURE3D(_ZBWound);    // r masonry gone, g soot, b oil or blood, a glowing heat
TEXTURE2D(_ZBCoreD); TEXTURE2D(_ZBCoreN); // brick behind the render
TEXTURE2D(_ZBLeafD); TEXTURE2D(_ZBLeafN); // fallen leaves
TEXTURE2D(_ZBRubD); TEXTURE2D(_ZBRubN);   // rubble
SAMPLER(zb_trilinear_repeat_aniso8_sampler); SAMPLER(zb_linear_clamp_sampler);
#define REP zb_trilinear_repeat_aniso8_sampler
#define CLA zb_linear_clamp_sampler
#endif

// ---------------------------------------------------------------- noise
float zhash(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float zhash3(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float znoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(zhash(i), zhash(i + float2(1, 0)), f.x), lerp(zhash(i + float2(0, 1)), zhash(i + 1), f.x), f.y); }
float zfbm(float2 p) { return znoise(p) * .5 + znoise(p * 2.03 + 7.1) * .27 + znoise(p * 4.1 + 3.7) * .15 + znoise(p * 8.3 + 1.3) * .08; }
float3 zunpack(float4 n, float s) { float3 r; n.a *= n.r; r.xy = n.ag * 2 - 1; r.z = sqrt(saturate(1 - dot(r.xy, r.xy))); r.xy *= s; return normalize(r + float3(0, 0, 1e-4)); }

#if !ZB_PREVIEW
float zdither(float2 pixel) { return frac(52.9829189 * frac(dot(pixel + _TaaFrameInfo.z * 5.588238, float2(.06711056, .00583715)))); }
float2 zpixel(float3 P) { float4 h = TransformWorldToHClip(GetCameraRelativePositionWS(P)); return floor((h.xy / h.w * .5 + .5) * _ScreenSize.xy); }
float2 zmap(float2 xz) { return (xz + _ZBWorld.y) / _ZBWorld.x; }
float zground(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_ZBHeight, CLA, zmap(xz), 0).r; }
float4 zwound(float3 P) { float3 u = float3(zmap(P.xz), (P.y - _ZBWorld.w) / _ZBWorld.z); return u.z > 1 ? 0 : SAMPLE_TEXTURE3D_LOD(_ZBWound, CLA, u, 0); }

// Whatever hides the hero is stippled away: 1 keep, 0 cut. Shadows stay whole.
float zsee(float3 P)
{
#if defined(SHADERPASS) && defined(SHADERPASS_SHADOWS)
#if SHADERPASS == SHADERPASS_SHADOWS
    return 1;
#endif
#endif
    if (_ZBHero.w < .5) return 1;
    float3 eye = _WorldSpaceCameraPos, d = _ZBHero.xyz - eye; float L = length(d); d /= max(L, .01);
    float3 q = P - eye; float t = dot(q, d), r = length(q - d * t), keep;
    if (_ZBHero.w < 1.5)
    {
        // from above: a cone that widens towards the hero, and nothing at all right under the lens
        if (P.y < _ZBHero.y - .75) return 1;
        float R = lerp(2.2, 3.7, saturate(t / L)); keep = smoothstep(R * .72, R, r + (znoise(P.xz * 1.3 + P.y) - .5) * .5);
        if (P.y > _ZBHero.y + 2.4) { float W = 7.2 * saturate(t / L + .1); keep = min(keep, smoothstep(W * .5, W, r + (znoise(P.xz * .8) - .5) * 1.4)); }     // roofs and upper floors open wider than walls, and softly
        keep = max(keep, smoothstep(L - 1.5, L - .5, t)); keep = min(keep, smoothstep(3.5, 7, length(q)));
    }
    else
    {
        if (t > L - .55) return 1;
        float R = lerp(.55, .75, saturate(t / L)); if (_ZBHero.w > 2.5) R = lerp(.8, 1.9, saturate(t / L)); /* a car */ keep = max(smoothstep(R * .6, R, r), smoothstep(L - .9, L - .55, t)); keep = min(keep, smoothstep(.25, .7, length(q)));
    }
    if (_ZBHallK.y > 0 && P.y > _ZBHallK.x && all(P.xz > _ZBHall.xy - .9) && all(P.xz < _ZBHall.zw + .9)) keep = min(keep, 1 - _ZBHallK.y);
    if (keep >= .999) return 1;
    return keep > zdither(zpixel(P)) ? 1 : 0;
}

// From above, the crowns of trees near the fight thin out to a hint of leaves: the infected walk under them too.
float zcrown(float3 P)
{
#if defined(SHADERPASS) && defined(SHADERPASS_SHADOWS)
#if SHADERPASS == SHADERPASS_SHADOWS
    return 1;
#endif
#endif
    if (_ZBHero.w > 2.5)
    {   // behind a car: branches between the lens and the car, and any right at the lens, thin out
        float3 d = _ZBHero.xyz - _WorldSpaceCameraPos; float L = length(d); d /= max(L, .01); float3 q = P - _WorldSpaceCameraPos; float t = dot(q, d), r = length(q - d * t), R = lerp(2.6, 3.4, saturate(t / L)); float away = max(smoothstep(R * .6, R, r), smoothstep(L + .5, L + 3, t)); away = min(away, smoothstep(2.5, 6, length(q))); return lerp(.05, 1, away) > zdither(zpixel(P)) ? 1 : 0;
    }
    if (_ZBHero.w < .5 || _ZBHero.w > 1.5 || P.y < _ZBHero.y + 1.2) return 1;
    float keep = lerp(.1, 1, smoothstep(8, 13, length(P.xz - _ZBHero.xz))); return keep > zdither(zpixel(P)) ? 1 : 0;
}

// Over the shoulder no leaf may hang in front of the lens.
float znear(float3 P)
{
#if defined(SHADERPASS) && defined(SHADERPASS_SHADOWS)
#if SHADERPASS == SHADERPASS_SHADOWS
    return 1;
#endif
#endif
    if (_ZBHero.w < 1.5) return 1; float keep = smoothstep(1.5, 2.9, length(P - _WorldSpaceCameraPos)); return keep >= 1 || keep > zdither(zpixel(P)) ? 1 : 0;
}

// From above one looks at the backs of the houses this side of the street. Their walls are not drawn from behind, so nothing may hang there on its own.
// `front` is the way the facade looks; fittings know it from their own axis, wall details carry it in the second uv.
float zback(float2 front)
{
#if defined(SHADERPASS) && defined(SHADERPASS_SHADOWS)
#if SHADERPASS == SHADERPASS_SHADOWS
    return 1;
#endif
#endif
    if (_ZBHero.w < .5 || _ZBHero.w > 1.5) return 1; float2 look = -UNITY_MATRIX_V[2].xz; return dot(front, normalize(look + 1e-4)) > .12 ? 0 : 1;
}

// Fine bumps far away would sparkle: spread them into roughness instead.
float zcalm(float3 N, float smooth)
{
    float3 a = ddx(N), b = ddy(N); float v = min(.25 * (dot(a, a) + dot(b, b)), .18), r = (1 - smooth) * (1 - smooth);
    return 1 - sqrt(sqrt(saturate(r * r + v)));
}

// Rings where drops hit. Returns a slope.
float2 zrings(float2 p, float amount)
{
    float2 s = 0; float t = _ZBClimate.z;
    [unroll] for (int k = 0; k < 3; k++)
    {
        float2 q = p * (2.6 + k * 1.7) + k * 17.3, c = floor(q), f = frac(q) - .5; float h = zhash(c + k * 7), cyc = t * (1.1 + h * .7) + h * 9, life = frac(cyc);
        float hit = step(zhash(c + floor(cyc) * 1.7), amount);
        float2 o = f - (float2(zhash(c + 3.1 + floor(cyc)), zhash(c + 8.4 + floor(cyc))) - .5) * .5; float d = length(o), ring = life * .42;
        s += hit * o / max(d, .01) * sin((d - ring) * 70) * smoothstep(.09, .0, abs(d - ring)) * (1 - life) * (1 - life);
    }
    return s;
}

// Texture reads: flat on the mesh, or from three sides.
void zread(Texture2D A, Texture2D N, Texture2D M, float2 u, float s, out float4 a, out float3 n, out float4 m) { a = SAMPLE_TEXTURE2D(A, REP, u); m = SAMPLE_TEXTURE2D(M, REP, u); n = zunpack(SAMPLE_TEXTURE2D(N, REP, u), s); }
void zbox(Texture2D A, Texture2D N, float3 P, float3 gN, float tile, float s, out float3 a, out float3 n)
{
    float3 w = pow(abs(gN), 6), q = P * tile; w /= dot(w, 1); a = 0; n = 0; float2 xa = ddx(q.zy), xb = ddy(q.zy), ya = ddx(q.xz), yb = ddy(q.xz), za = ddx(q.xy), zb = ddy(q.xy); float3 t;
    [branch] if (w.x > .02) { a += SAMPLE_TEXTURE2D_GRAD(A, REP, q.zy, xa, xb).rgb * w.x; t = zunpack(SAMPLE_TEXTURE2D_GRAD(N, REP, q.zy, xa, xb), s); n += float3(gN.x, gN.y + t.y, gN.z + t.x) * w.x; }
    [branch] if (w.y > .02) { a += SAMPLE_TEXTURE2D_GRAD(A, REP, q.xz, ya, yb).rgb * w.y; t = zunpack(SAMPLE_TEXTURE2D_GRAD(N, REP, q.xz, ya, yb), s); n += float3(gN.x + t.x, gN.y, gN.z + t.y) * w.y; }
    [branch] if (w.z > .02) { a += SAMPLE_TEXTURE2D_GRAD(A, REP, q.xy, za, zb).rgb * w.z; t = zunpack(SAMPLE_TEXTURE2D_GRAD(N, REP, q.xy, za, zb), s); n += float3(gN.x + t.x, gN.y + t.y, gN.z) * w.z; }
    n = normalize(n);
}
#endif

// ---------------------------------------------------------------- walls, roofs, joinery, ironwork, props
// Kind: 0 thing, 1 rendered or cut-stone wall, 2 brick or rubble wall, 3 roof, 4 brick core behind a wall, 5 small part of a facade, 6 car paint, 7 painted steel by the sea, 8 pane of a glasshouse
// Kind 8, see Garden.cs: uv is metres within the pane, uv1.xy its size, vertex colour r its number, g 0 whole .5 cracked 1 broken, b 1 seen from inside, a how much lamp light reaches it from behind.
// Never see-through by blending: steamed glass that glows with what burns inside, clear only where drops have run down.
#if !ZB_PREVIEW
void zpane(float3 POS, float3 gN, float2 p, float2 sz, float4 v, float3 lamp, float wet, out float3 c, out float3 N, out float Metal, out float Smooth, out float AO, out float3 Emis, out float Alp)
{
    float2 f = abs(gN.x) > abs(gN.z) ? POS.zy : POS.xy; if (abs(gN.y) > .8) f = POS.xz; float id = v.r * 57.3, in_ = step(.5, v.b), t = _ZBClimate.z; float2 e2 = min(p, sz - p); float e = min(e2.x, e2.y), mid = zfbm(f * .8 + id), big = zfbm(f * .19 + 7), fine = znoise(p * 41 + id * 9);
    Metal = 0; AO = 1; Alp = 1; Emis = 0; float3 T = normalize(cross(float3(0, 1, .01), gN));
    float bar = step(e, .024); // the glazing bar this pane sits in
    // steam lies thick on some panes and hardly on others; hands and leaves have wiped it, drops have run through it here and there
    float own = frac(id * 5.3), own2 = frac(id * 11.7), thick = lerp(.25, 1, own); float2 w0 = p - sz * float2(.2 + .6 * own2, .25 + .5 * frac(id * 2.9)); float wipe = step(.62, own2) * smoothstep(.10, -.04, length(w0 * float2(1, .62)) - .20 - .30 * frac(id * 8.1) - .10 * znoise(p * 5 + id));
    float run = step(.55, frac(id * 3.3)) * smoothstep(.74, .82, znoise(float2((p.x + (znoise(float2(p.y * 2.3, id)) - .5) * .12) * 17 + id, p.y * .7 + id * 3 + t * .012))) * smoothstep(sz.y * (.2 + .7 * own2), 0, sz.y - p.y - .1);
    float steam = saturate(thick * (.55 + .9 * (mid - .45) + .45 * smoothstep(.5, 0, p.y)) + .35 * smoothstep(.16, 0, e + (mid - .5) * .12)) * (1 - .8 * run) * (1 - .92 * wipe);
    // algae creep out of the bars, grime lies in the corners, moss on the lowest edge
    float cr = e - .20 * zfbm(p * 3.1 + id) * (.3 + 1.3 * frac(id * 6.1)) - .16 * smoothstep(.5, 0, p.y) * big, algae = smoothstep(.05, -.07, cr + (fine - .5) * .05) * smoothstep(.25, .6, big + .25), dirt = smoothstep(.40, .75, zfbm(f * .45 + 13)) * (.5 + .5 * smoothstep(.3, .7, mid));
    c = lerp(.012, lerp(.10, .30, in_), steam); c = lerp(c, float3(.050, .060, .024) * (.6 + .8 * fine), algae * .9); c = lerp(c, c * float3(.50, .46, .36), dirt * .7); Smooth = lerp(.90, .55, max(steam * .8, algae)); /* smoother, a whole roof turned into one white glare of the moon */ N = normalize(gN + (float3(znoise(f * 1.3), znoise(f * 1.7 + 9), znoise(f * 1.5 + 4)) - .5) * .06);
    // what grows behind it throws its shadow on the steam: broad blades and their gaps, sharper where the plant touches the glass
    float2 lf = f + (float2(znoise(f * .9), znoise(f * .9 + 7)) - .5) * 1.1; float leaf = smoothstep(.34, .58, zfbm(lf * .75 + 3)) * lerp(1, smoothstep(.36, .50, znoise(lf * 3.1 + 17) * .65 + znoise(float2(lf.x + lf.y, lf.x - lf.y) * 4.3) * .35), .75);
    float back = v.a * v.a * lerp(.08, 1, leaf) * lerp(.16, 1.2, steam) * lerp(1, .16, algae) * lerp(1, .5, dirt) * lerp(.55, 1.3, big) * (.55 + .9 * frac(id * 9.1));
    Emis = lerp(lamp * lamp, lamp, saturate(back * 1.3)) * back * lerp(1, .22, in_);
    // low down thin steam lets the eye through: people and plants inside show as shapes
    float low = 1 - smoothstep(2.6, 4.2, POS.y - zground(POS.xz)); Alp = lerp(1, smoothstep(.02, .55, steam + algae * 1.2) * .75 + .10, low) > zdither(zpixel(POS)) ? 1 : 0;
    float bead = wet * smoothstep(.74, .80, znoise(float2(p.x * 47, p.y * 33 - t * .3 * _ZBClimate.y))); N = normalize(N + bead * (float3(zhash(floor(p * 44)), .4, zhash(floor(p * 45))) - .5) * .5);
    [branch] if (v.g > .25)
    {
        float2 q = p - sz * float2(.35 + .3 * frac(id * 3.7), .35 + .3 * frac(id * 7.1)); float a = atan2(q.y, q.x) * 2.55 + id, r = length(q), ray = abs(frac(a + .25 * znoise(q * 6 + id)) - .5); float crk = smoothstep(.03 / (r * 6 + .4), 0, ray) + smoothstep(.012, 0, abs(r - .16 - .07 * znoise(float2(floor(a), id)))) ; c = lerp(c, .34, saturate(crk) * .6); Smooth = lerp(Smooth, .4, saturate(crk)); N = normalize(N + T * (zhash(float2(floor(a), id)) - .5) * .16); // cracks, and facets between them
        [branch] if (v.g > .75) { float a2 = a * .62 + .3 * znoise(q * 4 + id), h3 = zhash(float2(floor(a2), id + 3)); float tooth = .012 + .035 * znoise(p * 11 + id) + (.10 + .42 * frac(id * 4.7)) * h3 * h3 * h3 * (1.15 - abs(frac(a2) - .3 - .4 * h3) * 1.7); if (e > tooth) Alp = 0; else { c = lerp(c, .10, .5); Emis *= .55; Alp = 1; } }
    }
    if (bar > .5) { float ru = smoothstep(.45, .7, zfbm(f * 3.1 + 2)); c = lerp(float3(.105, .125, .105), float3(.105, .045, .020), ru) * (.7 + .5 * fine); Smooth = lerp(.5, .25, ru); Emis = 0; Alp = 1; N = gN; }
}
// a clipped hedge seen as a mass: three layers of small leaves, each turned and tilted its own way, over the dark between them
void zhedge(float3 POS, float3 gN, float3 tint, out float3 c, out float3 N, out float Smooth, out float AO)
{
    float3 an = abs(gN), T = an.y > .7 ? float3(1, 0, 0) : an.x > an.z ? float3(0, 0, 1) : float3(1, 0, 0), B = an.y > .7 ? float3(0, 0, 1) : float3(0, 1, 0); float2 f = float2(dot(POS, T), dot(POS, B)); float best = -1, who = 0, rib = 0, far = saturate(max(length(ddx(f)), length(ddy(f))) * 30 - .35); float2 lean = 0;
    [unroll] for (int L = 0; L < 3; L++)
    {
        float2 g = f * (21 - L * 2.5) + L * float2(3.37, 5.71), b = floor(g - .5);
        [unroll] for (int k = 0; k < 4; k++)
        {
            float2 id = b + float2(k & 1, k >> 1), h = float2(zhash(id + L * 17.3), zhash(id.yx + 5.1 + L * 9.7)), d = g - id - .5 - (h - .5) * .8; float a = h.x * 6.283 + h.y * 9, sa = sin(a), ca = cos(a); d = float2(d.x * ca + d.y * sa, d.y * ca - d.x * sa);
            float w = .40 * (1 - .55 * d.x) * sqrt(saturate(1 - d.x * d.x * 1.55)), m = 1 - abs(d.y) / max(w, .02), hgt = L * .42 + h.y * .55 + .12 * m; // height of this leaf over the core
            if (m > 0 && hgt > best) { best = hgt; who = frac(h.x * 7.7 + h.y * 3.3); rib = smoothstep(.10, .0, abs(d.y)); float2 e = float2(h.y - .5, h.x - .5) * 1.5 + float2(-sa, ca) * sign(d.y) * .38; lean = e; }
        }
    }
    float big = zfbm(f * .55 + 3), mid = zfbm(f * 2.1 + 9), leaf = step(0, best); leaf = lerp(leaf, .85, far); best = lerp(saturate(best / 1.5), .55, far); who = lerp(who, .5, far); lean *= 1 - far;
    c = tint * lerp(.45, 1.5, who * .6 + mid * .4) * lerp(.35, 1.1, best); c = lerp(c, c * float3(1.9, 1.5, .8), smoothstep(.80, .92, who) * .7 + smoothstep(.60, .74, big) * .5); c = lerp(c, c * 1.6 + .01, rib * (1 - far) * .6); c = lerp(tint * .10, c, leaf);
    N = normalize(gN + (T * lean.x + B * lean.y) + (T * (big - .5) + B * (mid - .5)) * .9 + float3(0, .18, 0)); AO = lerp(.18, 1, best) * lerp(.5, 1, leaf); Smooth = lerp(.10, .42, leaf * (.4 + .6 * who));
}
// canvas: panels sewn together, slack folds, rain marks and mould; with a lamp hanging inside, whoever stands there shows on the cloth
void zcanvas(float3 O, float3 gN, float3 TAN, float3 BIT, float4 lamp, inout float3 c, inout float3 N, out float Smooth, out float AO, out float3 Emis)
{
    float side = step(O.y, 1.68), z = O.z, y = O.y, sg = O.x > 0 ? 1 : -1, n1 = zfbm(float2(z * 1.1 + sg * 9, y * .8)), n2 = znoise(float2(z * 9, y * 7 + sg * 5));
    float fold = znoise(float2(z * 4.3 + y * .7 + sg * 3, y * .5)) * .65 + znoise(float2(z * 11 - y * 1.1, y * .9 + 4)) * .35, f2 = znoise(float2((z + .03) * 4.3 + y * .7 + sg * 3, y * .5)) * .65 + znoise(float2((z + .03) * 11 - y * 1.1, y * .9 + 4)) * .35; float3 Z = TransformObjectToWorldDir(float3(0, 0, 1)); N = normalize(N - Z * (f2 - fold) * 7);
    float sz = abs(frac(z / 1.03 + .5) - .5) * 1.03, seam = smoothstep(.012, .004, sz) + smoothstep(.014, .005, abs(y - 1.62)), hem = smoothstep(.055, .045, sz) * step(.012, sz) + smoothstep(.07, .06, abs(y - 1.62)); float stitch = hem * step(.5, frac((y + abs(O.x)) * 38 + z * 38)) * smoothstep(.006, .002, abs(sz - .045));
    float damp = smoothstep(.62, .05, y - .35 * n1) , runs = smoothstep(.56, .80, znoise(float2(z * 6.1 + sg * 7, y * .45)) * .7 + n1 * .4) * side, mould = smoothstep(.60, .72, zfbm(float2(z * 2.7 + 8, y * 2.3 + sg * 6))) * smoothstep(.45, .7, n2 * .5 + n1 * .5);
    float dark = (1 - .62 * damp) * (1 - .38 * runs) * (1 - .55 * mould) * lerp(.72, 1.1, fold) * (1 - .55 * saturate(seam)); c *= dark * lerp(float3(1, 1, 1), float3(.92, .80, .58), saturate(damp + runs * .6)); c = lerp(c, c * 1.25, stitch); Smooth = lerp(.16, .55, _ZBClimate.x * (.4 + .6 * n1)); AO = lerp(1, .7, damp); Emis = 0;
    [branch] if (lamp.a > .001)
    {
        float3 q = O - float3(.25, 2.2, .3); float d2 = dot(q, q * float3(1, 1, .8)), soft = .07 + .05 * n1; float2 p = float2(z, y); float man = 0;
        if (sg > 0) { float2 b = p - float2(1.15, .72); man = smoothstep(soft, -soft, length(b * float2(1, .30)) - .24); man = max(man, smoothstep(soft, -soft, length(p - float2(1.08, 1.53)) - .13)); man = max(man, smoothstep(soft, -soft, abs(p.y - 1.05 - (p.x - 1.15) * .6) - .05) * step(abs(p.x - .85), .34)); }
        else { float2 b = p - float2(-1.2, .55); man = smoothstep(soft, -soft, length(b * float2(1, .45)) - .30); man = max(man, smoothstep(soft, -soft, length(p - float2(-1.42, 1.06)) - .14)); }
        man = max(man, smoothstep(soft, -soft, abs(y - .42) - .07) * step(abs(z + .2 * sg), 1.0)); man *= side; float pole = smoothstep(.05, .02, abs(abs(z) - 3.0)) * .5;
        float g = 1 / (1 + 1.15 * d2); Emis = lamp.rgb * lerp(float3(1, .72, .46), 1, saturate(g * 2)) * lamp.a * g * (1 - .82 * man) * (1 - pole) * dark * dark * lerp(.80, 1.1, n2) * (gN.y < -.2 || N.y < -.5 ? 0 : 1);
    }
}
// mushrooms: uv.y runs 0..1 over the cap, 1..2 under it along the gills, 2..3 down the stem; uv.x goes round
void zfungus(float2 q, float3 O, float3 TAN, float3 BIT, float3 gN, float4 glow, out float3 c, out float3 N, out float Smooth, out float AO, out float3 Emis)
{
    float n = znoise(O.xz * 13 + O.y * 7), big = znoise(O.xz * 2.3 + 5), fine = znoise(float2(q.x * 60, q.y * 5)); AO = 1; Emis = 0; N = gN;
    if (q.y < 1)
    {
        float r = q.y, wart = smoothstep(.62, .74, znoise(O.xz * 37 + O.y * 21)) * smoothstep(.95, .3, r), streak = znoise(float2(q.x * 46 + n * 3, r * 2.5 + n)); c = lerp(float3(.085, .042, .022), float3(.27, .205, .130), smoothstep(.05, .85, r + (n - .5) * .3)) * lerp(.65, 1.15, streak * .6 + big * .4); c = lerp(c, float3(.42, .38, .30), wart * .8); c = lerp(c, float3(.050, .060, .025), smoothstep(.62, .8, znoise(O.xz * 5 + 31)) * .6);
        N = normalize(gN + (TAN * (streak - .5) * smoothstep(.4, 1, r) * .9 + (n - .5) * BIT * .35)); c *= lerp(.75, 1.1, fine); Smooth = lerp(.26, .58, _ZBClimate.x * n) * (1 - .5 * wart); Emis = glow.rgb * glow.a * .30 * smoothstep(.80, 1, r); // the thin rim lets the light of the gills through
    }
    else if (q.y < 2)
    {
        float r = q.y - 1, k = abs(frac(q.x * 38) - .5) * 2, k2 = abs(frac(q.x * 76 + .25) - .5) * 2, gill = lerp(k, min(k, k2 + .2), step(r, .45)); c = lerp(float3(.10, .075, .05), float3(.46, .40, .30), gill); N = normalize(gN + TAN * (k - .5) * 1.4); AO = lerp(.35, 1, gill) * lerp(1, .55, r); Smooth = .3; Emis = glow.rgb * glow.a * (.18 + .82 * gill * gill) * lerp(.55, 1, r) * lerp(.4, 1.2, big);
    }
    else { float r = q.y - 2; c = lerp(float3(.34, .29, .21), float3(.10, .07, .045), smoothstep(.45, 1, r + (n - .5) * .4)) * lerp(.6, 1.1, fine); N = normalize(gN + TAN * (fine - .5) * .8); Smooth = .38; AO = lerp(.6, 1, saturate(r * 3)); Emis = glow.rgb * glow.a * .10 * smoothstep(.35, 0, r); }
}
#endif
// Wear: x runs under sills, y splash and grime at the foot, z how much it drinks (1 porous, 0 sealed), w bare patches, moss or rust
// Smo: x, y range of smoothness; z occlusion strength; w cut-out threshold (0 none)
void SurfTown_float(float3 POS, float3 NRM, float3 TAN, float3 BIT, float4 UV, float4 UV1, float4 VC, float3 OPOS, UnityTexture2D Alb, UnityTexture2D Nor, UnityTexture2D Msk, float4 Tint, float Tile, float Tri, float NStr, float Kind, float4 Glow, float4 Wear, float4 Smo,
    out float3 oAlb, out float3 oN, out float Metal, out float Smooth, out float AO, out float3 Emis, out float Alp)
{
#if ZB_PREVIEW
    oAlb = Tint.rgb; oN = NRM; Metal = 0; Smooth = .4; AO = 1; Emis = 0; Alp = 1;
#else
    float3 gN = normalize(NRM); float4 a, m; float3 n, N; Emis = 0;
    [branch] if (Kind > 7.5 && Kind < 8.5) { zpane(POS, gN, UV.xy, UV1.xy, VC, Glow.rgb, _ZBClimate.x, oAlb, N, Metal, Smooth, AO, Emis, Alp); Emis *= Glow.a; Alp *= zsee(POS); Smooth = zcalm(N, saturate(Smooth)); oN = N; return; }
    if (Tri > .5) { float3 c3; zbox(Alb.tex, Nor.tex, POS, gN, Tile, NStr, c3, N); a = float4(c3, 1); m = SAMPLE_TEXTURE2D(Msk.tex, REP, (abs(gN.y) > .6 ? POS.xz : abs(gN.x) > abs(gN.z) ? POS.zy : POS.xy) * Tile); }
    else { zread(Alb.tex, Nor.tex, Msk.tex, UV.xy * Tile, NStr, a, n, m); N = normalize(n.x * TAN + n.y * BIT + n.z * gN); }
    float3 c = lerp(dot(a.rgb, float3(.3, .5, .2)).xxx, a.rgb, Tint.a) * Tint.rgb * VC.rgb;
    Metal = m.r; Smooth = lerp(Smo.x, Smo.y, m.a); AO = lerp(1, m.g, Smo.z) * VC.a; Alp = Smo.w > 0 ? step(Smo.w, a.a) : 1;
    bool wall = Kind > .5 && Kind < 2.5; float up = saturate(gN.y), side = 1 - abs(gN.y); float2 f = abs(gN.x) > abs(gN.z) ? POS.zy : POS.xy;
    float h = POS.y - zground(POS.xz + gN.xz * .3), big = zfbm(f * .16 + 3), mid = zfbm(f * .9 + 11), fine = znoise(f * 17);

    [branch] if (Kind > 8.5) // things that grew, and cloth
    {
        if (Kind < 9.5) { zhedge(POS, gN, Tint.rgb, c, N, Smooth, AO); Metal = 0; Alp = znear(POS); } else if (Kind < 10.5) { Metal = 0; zcanvas(OPOS, gN, TAN, BIT, Glow, c, N, Smooth, AO, Emis); } else { Metal = 0; zfungus(UV.xy, OPOS, TAN, BIT, gN, Glow, c, N, Smooth, AO, Emis); }
        float4 w9 = zwound(POS - gN * .12); float so = saturate(w9.g * 1.4); c *= 1 - .9 * so; Emis = Emis * (1 - so) + float3(1, .22, .04) * 260 * w9.a * w9.a * smoothstep(.45, .8, zfbm(f * 5 + _ZBClimate.z * .2)); if (Kind < 10.5 && w9.r > .45 + .2 * (mid - .5)) Alp = 0;
        float ws9 = _ZBClimate.x * saturate(up + .4); c *= 1 - .30 * ws9; Smooth = lerp(Smooth, max(Smooth, .62), ws9 * .5); Alp *= zsee(POS); Smooth = zcalm(N, saturate(Smooth)); oAlb = c; oN = N; return;
    }
    // tone drifts over a facade, repairs show, nothing is one flat colour
    c *= lerp(.80, 1.16, big) * lerp(.90, 1.08, mid);
    [branch] if (wall)
    {
        float mend = smoothstep(.61, .63, zfbm(f * .33 + 31)); c = lerp(c, c * float3(.86, .88, .92) + .02, mend * .55); Smooth *= 1 - .2 * mend;
        float run = znoise(float2(f.x * 2.1, f.y * .13 + big * 2)) * .6 + znoise(float2(f.x * 7.3, f.y * .31)) * .4; run = smoothstep(.52, .84, run) * smoothstep(.3, .6, znoise(f * float2(.35, .12) + 21)); c *= 1 - .42 * run * Wear.x;
        // render that has blown off in places shows what is under it
        float bare0 = zfbm(f * .52 + 57) + (fine - .5) * .06 + .13 * smoothstep(1.3, .1, h) * Wear.y, on = step(Kind, 1.5) * Wear.w, bare = smoothstep(.715, .725, bare0) * on;
        [branch] if (bare > .01) { float3 bc, bn; zbox(_ZBCoreD, _ZBCoreN, POS, gN, .55, 1.2, bc, bn); c = lerp(c, bc * .8, bare); N = normalize(lerp(N, bn, bare)); Smooth = lerp(Smooth, .12, bare); }
        c *= 1 - .25 * smoothstep(.69, .716, bare0) * on * (1 - bare);
    }
    // splash, moss and street dirt at the foot of things
    float foot = smoothstep(.95, .0, h + (mid - .5) * .9) * Wear.y * side; c = lerp(c, c * float3(.38, .36, .32), foot * .85); Smooth = lerp(Smooth, .35, foot * .5);
    float moss = smoothstep(.60, .76, zfbm(f * 1.4 + 5) + .22 * smoothstep(.5, 0, h) + .10 * (1 - m.g)) * smoothstep(2.2, .2, h) * Wear.y * .7; if (Kind > 2.5 && Kind < 3.5) moss = smoothstep(.56, .74, zfbm(POS.xz * .7 + 9) * .8 + (1 - m.g) * .35) * Wear.w;
    c = lerp(c, float3(.045, .055, .020) * (.7 + fine * .7), moss * .8); Smooth = lerp(Smooth, .15, moss);
    [branch] if (Kind < .5 && Wear.w > .01) { float ru = smoothstep(.50, .72, zfbm(UV.xy * 3.1 + OPOS.xy * 2) * .7 + zfbm(OPOS.xz * 9 + OPOS.y * 5) * .3) * Wear.w; c = lerp(c, float3(.13, .055, .025) * (.5 + fine), ru); Metal *= 1 - ru; Smooth = lerp(Smooth, .2, ru); }

    // car paint: weeks of dust, washed into runs, and beads of water standing on it
    // painted steel after years of salt: chalky coat, chips down to rust with a stained rim, rust weeping from them. uv is metres
    [branch] if (Kind > 6.5)
    {
        float3 O = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0))); float id = zhash(floor(O.xz * 2 + .5)), w7 = Wear.w; float2 u = UV.xy + id * 37; float lum = dot(a.rgb, float3(.3, .5, .2)), n2 = znoise(u * 9), n3 = znoise(u * 33 + 7), e = zfbm(u * 1.15) * .66 + n2 * .20 + n3 * .14, wide = zfbm(u * .24 + 5);
        c = Tint.rgb * VC.rgb * lerp(.78, 1.18, saturate(lum * 3)) * lerp(.66, 1.12, wide); c = lerp(c, dot(c, .333) * 1.2 + .010, .35 * znoise(u * .5 + 17) + .22 * up); Metal = 0; Smooth = lerp(Smo.x, Smo.y, .45 + .55 * znoise(u * 1.7));
        float t0 = .84 - .30 * w7 + .10 * (wide - .5), rim = smoothstep(t0 - .11, t0, e), chip = smoothstep(t0, t0 + .008, e), scratch = smoothstep(.93, .96, znoise(float2(u.x * 1.3, u.y * 27)) * (.75 + .4 * n2)), run = smoothstep(.58, .84, znoise(float2(u.x * 6.5, u.y * .33 + id * 9))) * smoothstep(.40, .72, znoise(float2(u.x * 1.1, u.y * .16 + 9))) * side * saturate(w7 * 1.5);
        float3 rust = lerp(float3(.150, .055, .020), float3(.036, .017, .011), znoise(u * 5 + 3) * .6 + n3 * .4); float soot7 = smoothstep(.45, .85, znoise(float2(u.x * 3.7 + 5, u.y * .21))) * side * .55 + up * .45 * smoothstep(.35, .7, zfbm(u * .7 + 31)); c *= 1 - soot7 * (.4 + .4 * n2); // years of rain, soot and gulls
        c = lerp(c, c * float3(.60, .40, .28), rim * .75); c = lerp(c, rust * 1.1, run * .72); c = lerp(c, rust, max(chip, scratch * .6)); Smooth = lerp(Smooth, .22, max(chip, max(run, soot7) * .6)); N = normalize(lerp(N, gN, .4 * (1 - chip)));
    }
    else if (Kind > 5.5)
    {
        float dust = saturate(zfbm(OPOS.xz * 1.9 + OPOS.y * 2.3) * 1.5 - .45) * (.35 + .5 * smoothstep(.9, .3, OPOS.y)); c = lerp(c, float3(.085, .072, .055), dust * .75); Smooth *= 1 - .55 * dust; Metal *= 1 - dust;
        float2 bq = (abs(gN.y) > .5 ? OPOS.xz : abs(gN.x) > abs(gN.z) ? OPOS.zy : OPOS.xy) * 55, bc = floor(bq), bf = frac(bq) - .5; float br = zhash(bc), bd = length(bf - (float2(br, frac(br * 7.7)) - .5) * .4); float bead = step(.45, frac(br * 3.3)) * smoothstep(.30, .12, bd) * _ZBClimate.x; N = normalize(N + bead * (bf.x * TAN + bf.y * BIT) * 1.6); Smooth = lerp(Smooth, .95, bead);
    }
    // rain: soaked on top, in runs down the sides
    float drink = Wear.z, wet = _ZBClimate.x, ws = wet * saturate(up * 1.4 + side * (.30 + .55 * smoothstep(.35, .75, znoise(float2(f.x * 3.3, f.y * .22 + _ZBClimate.z * .05 * _ZBClimate.y))) + .3 * smoothstep(1.2, 0, h)));
    c *= 1 - .48 * ws * drink * (1 - Metal); Smooth = lerp(Smooth, max(Smooth, lerp(.90, .50, drink * drink)), ws * (.85 - .35 * drink * side)); N = normalize(lerp(N, gN, ws * up * .35));

    // blasts: soot, render off, holes with ragged edges
    float4 w = zwound(POS - gN * .12);
    [branch] if (w.r + w.g > .01)
    {
        float r1 = (zfbm(f * 1.35 + POS.z * .13) - .5) * .62 + (znoise(f * 9) - .5) * .16, e = w.r + r1 * smoothstep(.02, .3, w.r);
        [branch] if (Kind > .5 && Kind < 1.5)
        {
            float spall = smoothstep(.20, .23, e); float3 bc, bn; zbox(_ZBCoreD, _ZBCoreN, POS, gN, .55, 1.4, bc, bn);
            c = lerp(c * (1 - .45 * smoothstep(.16, .20, e)), bc * .85, spall); N = normalize(lerp(N, bn, spall)); Smooth = lerp(Smooth, .12, spall); if (e > .50) Alp = 0;
        }
        else if (Kind > 3.5 && Kind < 4.5) { if (e > .66 + .06 * znoise(floor(f * float2(4.2, 13)))) Alp = 0; }
        else if (Kind > 1.5 && Kind < 3.5) { if (e > .48) Alp = 0; }
        else if (Kind > 4.5 && Kind < 5.5) { if (w.r > .15) Alp = 0; }
        float soot = saturate(w.g * 1.25 + (mid - .5) * .8 * w.g); c = lerp(c, c * float3(.09, .08, .075), soot); Smooth *= 1 - .5 * soot; Emis += float3(1, .22, .04) * 260 * w.a * w.a * smoothstep(.45, .8, zfbm(f * 5 + _ZBClimate.z * .2));
    }
    if (Glow.a > 0) Emis += Glow.rgb * Glow.a; else if (Glow.a < 0) Emis += a.rgb * Glow.rgb * -Glow.a;
    Alp *= zsee(POS); if (UV1.z > 5) { if (dot(UV1.xy, UV1.xy) > .5) Alp *= zback(UV1.xy); } // the 9 in z marks a wall mesh: others lend their first uv
    else if (Kind > 4.5 && Kind < 5.5) Alp *= zback(TransformObjectToWorldDir(float3(0, 0, -1)).xz);
    Smooth = zcalm(N, saturate(Smooth)); oAlb = c; oN = N;
#endif
}

// ---------------------------------------------------------------- windows: a real room behind every pane
// Room: x share of windows with a light on, y depth, z 1 = shop front, w 1 = broken
void SurfGlass_float(float3 POS, float3 NRM, float3 TAN, float3 BIT, float4 UV, float3 OPOS, UnityTexture2D Alb, float4 Tint, float4 Room,
    out float3 oAlb, out float3 oN, out float Metal, out float Smooth, out float AO, out float3 Emis, out float Alp)
{
#if ZB_PREVIEW
    oAlb = Tint.rgb; oN = NRM; Metal = 0; Smooth = .9; AO = 1; Emis = 0; Alp = 1;
#else
    float3 gN = normalize(NRM), V = -normalize(POS - _WorldSpaceCameraPos), O = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0)));
    float id = zhash3(floor(O * 3.1)), id2 = frac(id * 17.31), id3 = frac(id * 91.7); bool shop = Room.z > .5; float3 T = normalize(cross(float3(0, 1, 0), gN));
    float2 p = float2(dot(POS - O, T), POS.y - O.y); float3 d = float3(dot(-V, T), -V.y, max(dot(-V, -gN), .02));
    // walk the ray into a box: the room
    float3 size = shop ? float3(4.6, 3.1, Room.y) : float3(3.4, 2.75, Room.y), q = float3(p.x + (shop ? 0 : (id2 - .5) * 1.2), p.y + (shop ? .5 : .55), 0);
    float dx = abs(d.x) < 1e-4 ? 1e-4 : d.x, dy = abs(d.y) < 1e-4 ? 1e-4 : d.y, tx = ((dx > 0 ? size.x * .5 : -size.x * .5) - q.x) / dx, ty = ((dy > 0 ? size.y : 0) - q.y) / dy, tz = size.z / d.z, t = min(tx, min(ty, tz)); float3 r = q + d * t;
    float3 c = lerp(float3(.34, .29, .21), id2 < .5 ? float3(.24, .27, .22) : float3(.36, .22, .17), id3) * (.85 + .3 * step(.5, frac(r.x * 3.3 + r.z * 3.3))), face = float3(0, 0, -1);
    if (t == ty) { c = dy > 0 ? float3(.42, .40, .37) : float3(.12, .075, .045) * (.7 + .5 * znoise(float2(r.x * 9, r.z * 1.2))); face = float3(0, dy > 0 ? -1 : 1, 0); }
    else if (t == tx) { c *= .8; face = float3(dx > 0 ? -1 : 1, 0, 0); }
    else if (shop) { float2 su = float2(r.x / size.x + .5, saturate(r.y / 2.9)); c = SAMPLE_TEXTURE2D_LOD(Alb.tex, CLA, float2((floor(id * 4) + clamp(su.x, .02, .98)) * .25, su.y * .8), 0).rgb * 3 + .02; }
    else { float2 k = float2(r.x - (id3 - .5) * 1.6, r.y); if (abs(k.x) < .45 && k.y < 2.05) c = float3(.10, .06, .035); if (abs(k.x + 1.15) < .32 && abs(k.y - 1.65) < .25) c = float3(.05, .06, .05) + .10 * znoise(k * 7); if (k.y < 1.0 && abs(k.x - 1.1) < .5) c = float3(.07, .045, .03); }
    // light in the room
    float on = step(1 - Room.x, frac(id * 7.77)), flick = on * (id3 > .86 ? .55 + .45 * step(.35, znoise(float2(_ZBClimate.z * 9, id * 50))) : 1); float3 lampc = id2 > .82 && !shop ? float3(.35, .55, 1) : lerp(float3(1, .56, .24), float3(1, .74, .46), id3);
    float3 L = float3(0, size.y - .45, size.z * .55), l = L - r; float fall = saturate(dot(normalize(l), face) * .7 + .3) / (1 + dot(l, l) * .32), bulb = smoothstep(.20, .13, length(q + d * max(0, dot(L - q, d) / dot(d, d)) - L));
    float3 inside = c * lampc * flick * fall * (shop ? 60 : 34) + lampc * flick * bulb * 90 + c * float3(.05, .06, .08) * .4;
    // net curtains and drapes in the plane of the glass
    [branch] if (!shop)
    {
        float2 cu = float2((floor(id2 * 4) + clamp(p.x / 1.15 + .5, .02, .98)) * .25, saturate(p.y / 2.2)); float3 ct = SAMPLE_TEXTURE2D_LOD(Alb.tex, CLA, cu, 0).rgb;
        float drape = saturate(dot(ct, 1) * 5) * step(.25, id3), folds = .6 + .4 * sin(p.x * 46 + sin(p.x * 13) * 2); inside = lerp(inside, (ct * 2.2 + .05) * lampc * flick * 13 * folds + ct * .12, drape * .93);
    }
    float4 w = zwound(POS); float dirt = smoothstep(.35, .9, zfbm(POS.xy * 1.7 + POS.z * 1.7) * .8 + .35 * smoothstep(.5, 0, p.y));
    oN = normalize(gN + (float3(znoise(POS.xz * 1.3 + POS.y * 1.1), znoise(POS.zy * 1.7), znoise(POS.xy * 1.5)) - .5) * .035); Smooth = lerp(.965, .80, dirt * .7); oAlb = lerp(.004, .035, dirt); AO = 1; Metal = 0; Emis = inside * lerp(1, .6, dirt) * Tint.rgb;
    // beads and runs of rain
    float bead = _ZBClimate.x * smoothstep(.72, .80, znoise(float2(p.x * 42, p.y * 30 - _ZBClimate.z * .3 * _ZBClimate.y * znoise(floor(p.xx * 42))))); oN = normalize(oN + bead * (float3(zhash(floor(p * 40)), .4, zhash(floor(p * 41))) - .5) * .5);
    [branch] if (max(Room.w, smoothstep(.05, .08, w.r)) > .5)
    {
        // jagged teeth stay in the frame; the rest is open to the room
        float2 e = shop ? float2(1.15 - abs(p.x), min(p.y, 2.3 - p.y)) : float2((.25 - abs(abs(p.x) - .27)) * 2, min(p.y - .05, 2.15 - p.y)); float edge = max(min(e.x, e.y), 0), ang = zfbm(p * (shop ? 2.1 : 4.3) + id * 40); float2 sp = p * (shop ? 5 : 9) + id * 31;
        float tooth = abs(frac(sp.x + sp.y * .37) - .5) * .5 + abs(frac(sp.y - sp.x * .41) - .5) * .4;
        if (edge > .03 + ang * (shop ? .55 : .34) * tooth * 2.2) { oAlb = 0; Smooth = 0; AO = 0; Emis = inside * Tint.rgb; oN = gN; }
        else { oAlb = .05; Smooth = .93; oN = normalize(gN + T * (zhash(floor(p * 31)) - .5) * .25); }
    }
    float so = saturate(w.g * 1.5); oAlb = lerp(oAlb, .01, so); Smooth *= 1 - .5 * so; Emis *= 1 - so; Alp = (w.r > .17 ? 0 : 1) * zsee(POS) * zback(gN.xz);
#endif
}

// ---------------------------------------------------------------- leaves
void SurfLeaf_float(float3 POS, float3 NRM, float3 TAN, float3 BIT, float4 UV, float4 VC, float3 OPOS, UnityTexture2D Alb, UnityTexture2D Nor, UnityTexture2D Msk, float4 Tint, float Cut,
    out float3 oAlb, out float3 oN, out float Metal, out float Smooth, out float AO, out float3 Emis, out float Alp, out float Trans)
{
#if ZB_PREVIEW
    oAlb = Tint.rgb; oN = NRM; Metal = 0; Smooth = .3; AO = 1; Emis = 0; Alp = 1; Trans = .5;
#else
    [branch] if (Cut < -.5) // a leaf made of triangles: uv runs across it and along it, the rest is drawn here
    {
        float2 q = UV.xy; float3 g0 = normalize(NRM), O = GetAbsolutePositionWS(TransformObjectToWorld(float3(0, 0, 0))); float who = zhash(floor(O.xz * 3)), side = q.x - .5, half_ = abs(side) * 2, n1 = znoise(OPOS.xz * 3.1 + OPOS.y * 2.3 + who * 9), n2 = znoise(float2(q.x * 9, q.y * 21) + n1 * 5), age = saturate(znoise(OPOS.zx * 1.3 + OPOS.y + who * 31) * 1.2 - .35);
        float vein = abs(frac(q.y * 15 - half_ * 2.4) - .5) * 2, rib = smoothstep(.10, .02, half_), ridge = smoothstep(.80, 1, vein) * (1 - half_ * .5); float rim = half_ + smoothstep(.72, 1, q.y) * .8, brown = smoothstep(1.10 - .55 * age, 1.32 - .55 * age, rim + (n2 - .5) * .55);
        float3 lc = lerp(dot(Tint.rgb, .333).xxx, Tint.rgb, .75 + .5 * n1) * lerp(.55, 1.35, who * .5 + n1 * .5); lc = lerp(lc, lc * float3(1.9, 1.65, .75) + .01, smoothstep(.55, .85, znoise(OPOS.xz * .9 + 40 + who * 7)) * .55); lc *= lerp(1, .72, vein * vein * (1 - brown)); lc = lerp(lc, lc * 1.7 + .02, rib * .7 + ridge * .25); lc = lerp(lc, float3(.105, .062, .028) * (.5 + n2), brown);
        oAlb = lc * VC.rgb; oN = normalize(g0 + (TAN * side * 1.1 + BIT * ((vein - .5) * .55 * (1 - rib))) * (1 - .4 * brown) + (n2 - .5) * .15); Metal = 0; float wetl = _ZBClimate.x * (1 - brown * .6); Smooth = lerp(.34, .80, wetl * (.55 + .45 * n2)); AO = lerp(.55, 1, saturate(q.y * 1.6)) * VC.a; Emis = 0; Trans = .22 + .35 * brown; float4 w1 = zwound(POS); oAlb *= 1 - .9 * saturate(w1.g * 1.4);
        Alp = step(rim * age * (.6 + .8 * n2), 1.02) * step(w1.r, .45) * zsee(POS) * zcrown(POS) * znear(POS); return;
    }
    float4 a = SAMPLE_TEXTURE2D(Alb.tex, REP, UV.xy), m = SAMPLE_TEXTURE2D(Msk.tex, REP, UV.xy); float3 n = zunpack(SAMPLE_TEXTURE2D(Nor.tex, REP, UV.xy), 1), gN = normalize(NRM);
    oN = normalize(n.x * TAN + n.y * BIT + n.z * gN); float v = znoise(POS.xz * 1.7 + POS.y); oAlb = lerp(dot(a.rgb, .333).xxx, a.rgb, Tint.a) * Tint.rgb * lerp(.7, 1.25, v) * VC.rgb; oAlb = lerp(oAlb, oAlb * float3(1.5, 1.0, .45), smoothstep(.62, .8, znoise(POS.xz * .9 + POS.y * 1.3 + 4)) * .7);
    float4 w = zwound(POS); oAlb *= 1 - .9 * saturate(w.g * 1.4); Metal = 0; oAlb *= float3(.80, .82, .62); Smooth = lerp(.22, lerp(.40, .26, _ZBGarden), _ZBClimate.x); AO = m.g * VC.a; Emis = 0; Trans = lerp(.10, .05, _ZBGarden); Alp = step(Cut, a.a) * step(w.r, .45) * zsee(POS) * zcrown(POS) * znear(POS);
#endif
}
void VertLeaf_float(float3 OPOS, float3 ONRM, float Sway, out float3 oP, out float3 oNr)
{
#if ZB_PREVIEW
    oP = OPOS; oNr = ONRM;
#else
    float3 w = GetAbsolutePositionWS(TransformObjectToWorld(OPOS)); float t = _ZBClimate.z, g = _ZBWind.w, bend = saturate(OPOS.y * .16) * Sway;
    float gust = .4 + 1.3 * znoise(w.xz * .05 - _ZBWind.xz * t * .5); w.xz += _ZBWind.xz * (sin(t * 1.3 + w.x * .3 + w.z * .2) * .5 + .7) * bend * g * gust * .16; w += float3(sin(t * 5.1 + w.x * 7 + w.y * 3), sin(t * 6.3 + w.z * 5) * .6, cos(t * 4.7 + w.y * 6 + w.z * 4)) * .012 * g * gust * Sway;
    oP = TransformWorldToObject(GetCameraRelativePositionWS(w)); oNr = ONRM;
#endif
}

// ---------------------------------------------------------------- harbour water
// Short chop from many sharp-crested waves, each bending the next, so that lamps draw long broken streaks. Returns the slope.
#if !ZB_PREVIEW
float2 zchop(float2 p, float t, float wind, float dist)
{
    float2 s = 0, q = p + (float2(znoise(p * .037 + 3), znoise(p * .037 + 40)) - .5) * 9; float f = 1.05, a = .034 + .046 * wind;
    [unroll] for (int i = 0; i < 8; i++)
    {
        float ang = i * 2.4 + .7 + .9 * sin(i * 5.1); float2 d = float2(cos(ang), sin(ang)) + _ZBWind.xz * .55; d = normalize(d); float x = dot(d, q) * f + t * sqrt(9.8 * f) * .62 + i * 3.7, w = exp(sin(x) - 1), dx = -w * cos(x);
        s += d * dx * a * saturate(3.2 - dist * f * .012); q += d * dx * .33 / f; f *= 1.62; a *= i < 3 ? 1.12 : .92;
    }
    float2 r = p * 2.3 + _ZBWind.xz * t * .5; float n0 = znoise(r), k = .30 * (.4 + wind) * saturate(1.3 - dist * .035); s += float2(znoise(r + float2(.35, 0)) - n0, znoise(r + float2(0, .35)) - n0) * k; r = p * 6.1 - _ZBWind.zx * t * .8; n0 = znoise(r); s += float2(znoise(r + float2(.35, 0)) - n0, znoise(r + float2(0, .35)) - n0) * k * .8; // small cross chop breaks the long lines
    return s;
}
void zwater(float2 P, float dist, float4 g, out float3 c, out float3 N, out float Metal, out float Smooth, out float AO)
{
    float t = _ZBClimate.z, big = zfbm(P * .045 + 3), fine = znoise(P * 13), mid = zfbm(P * .9 + float2(t * .02, 0)), wind = saturate(g.a * 1.25 + (big - .5) * 1.1) * (.55 + .6 * _ZBWind.w); // calm lanes lie between ruffled ones
    float2 s = zchop(P, t, wind, dist) * lerp(.35, 1.35, wind) * (1 + .5 * _ZBClimate.y); [branch] if (_ZBClimate.y > .02 && dist < 34) s += zrings(P, _ZBClimate.y) * saturate(1.4 - dist / 24) * .42;
    float oil = saturate(g.g * 1.5 + (mid - .55) * g.g * 2); s *= 1 - .55 * oil; N = normalize(float3(s.x, 1, s.y)); c = float3(.0050, .0135, .0150) * (.6 + .9 * big); Metal = 0; Smooth = lerp(.955, .93, wind); AO = 1;
    // a film of fuel: bands of dull colour
    [branch] if (oil > .02) { float ph = (mid * 3.1 + big * 5 + dot(s, 1) * 2) * 6.283; float3 film = .5 + .5 * cos(ph + float3(0, 2.1, 4.2)); c = lerp(c, lerp(dot(film, .333).xxx, film, .4) * .11, oil * .4); Metal = oil * .3; Smooth = lerp(Smooth, .97, oil); }
    // scum along the walls, and what floats in it
    float foam = saturate(g.r * 1.35 + (mid - .5) * .9 + (fine - .5) * .35 - .42), k = smoothstep(.04, .34, foam); c = lerp(c, lerp(float3(.030, .032, .022), float3(.115, .112, .088), smoothstep(.3, .8, foam) * fine), k * .85); Smooth = lerp(Smooth, .52, k); Metal *= 1 - k; N = normalize(lerp(N, float3(0, 1, 0), k * .6));
    [branch] if (g.b > .05) { float4 lf = SAMPLE_TEXTURE2D(_ZBLeafD, REP, P * .33 + s * .02); float l = saturate(g.b * 1.2 - .12) * lerp(.6, 1.2, mid), cover = smoothstep(1 - l - .05, 1 - l + .05, lf.a) * step(.02, l) * step(.02, lf.a); c = lerp(c, dot(lf.rgb, .33) * float3(1.0, .95, .72), cover); Smooth = lerp(Smooth, .5, cover); Metal *= 1 - cover; }
}
#endif

// ---------------------------------------------------------------- the ground
// Kind: 0 asphalt, 1 setts, 2 slabs and concrete, 3 grass, 4 gravel and earth, 5 road paint, 6 harbour water. Mesh uv is world x, z in metres.
void SurfGround_float(float3 POS, float3 NRM, float4 UV, UnityTexture2D Alb, UnityTexture2D Nor, UnityTexture2D Msk, float4 Tint, float Tile, float Kind, float NStr, float4 Smo,
    out float3 oAlb, out float3 oN, out float Metal, out float Smooth, out float AO, out float3 Emis, out float Alp)
{
#if ZB_PREVIEW
    oAlb = Tint.rgb; oN = NRM; Metal = 0; Smooth = .4; AO = 1; Emis = 0; Alp = 1;
#else
    float3 gN = normalize(NRM); bool upright = gN.y < .5; float2 P = POS.xz, uv = (upright ? UV.xy : P) * Tile; float4 a, m; float3 n; zread(Alb.tex, Nor.tex, Msk.tex, uv, NStr, a, n, m);
    float dist = length(POS - _WorldSpaceCameraPos), big = zfbm(P * .11 + 3), mid = zfbm(P * .8 + 5), fine = znoise(P * 23);
    [branch] if (Kind > 5.5) { zwater(P, dist, SAMPLE_TEXTURE2D_LOD(_ZBCtl, CLA, zmap(P), 0), oAlb, oN, Metal, Smooth, AO); Emis = 0; Alp = 1; Smooth = zcalm(oN, saturate(Smooth)); return; }
    [branch] if ((Kind < .5 || Kind > 2.5) && Kind < 4.5) // loose or poured ground: a second, turned layer hides the repeat
    {
        float k = smoothstep(.36, .64, zfbm(P * .23 + 9)); float2 v = float2(uv.x * .8 - uv.y * .6, uv.x * .6 + uv.y * .8) * .73 + .37; float4 a2, m2; float3 n2; zread(Alb.tex, Nor.tex, Msk.tex, v, NStr, a2, n2, m2);
        n2.xy = float2(n2.x * .8 + n2.y * .6, -n2.x * .6 + n2.y * .8); a = lerp(a, a2, k); m = lerp(m, m2, k); n = normalize(lerp(n, n2, k));
    }
    float4 g = SAMPLE_TEXTURE2D(_ZBCtl, CLA, zmap(P)); if (upright) { g.r = 0; g.b *= .3; }
    float hgt = m.b, tone = (g.a - .5) * 2; float3 c = lerp(dot(a.rgb, float3(.3, .5, .2)).xxx, a.rgb, Tint.a) * Tint.rgb; Smooth = lerp(Smo.x, Smo.y, m.a); AO = lerp(1, m.g, Smo.z); Metal = 0; Emis = 0; Alp = 1;
    c *= (1 + tone * (Kind < .5 ? .95 : .55)) * lerp(.84, 1.14, big) * lerp(.92, 1.07, mid);
    // cracks, and tar poured into some of them
    [branch] if (Kind < .5 && !upright)
    {
        float cr = abs(zfbm(P * .37 + zfbm(P * 1.3) * .5) - .5), crack = smoothstep(.005, .001, cr) * smoothstep(.60, .72, znoise(P * .07 + 2)); c *= 1 - .5 * crack; AO *= 1 - .4 * crack; hgt -= crack * .4;
        float tar = smoothstep(.0075, .0055, abs(znoise(P * .13 + 40 + znoise(P * .9) * .12) - .5)) * smoothstep(.62, .66, znoise(P * .045 + 11)); c = lerp(c, .012, tar * .85); Smooth = lerp(Smooth, .62, tar); n = normalize(lerp(n, float3(0, 0, 1), tar));
    }
    // street dirt settles in the joints and along the walls
    float d = saturate(g.g * 1.15 + (mid - .5) * .5), sil = saturate(d * 1.3 - hgt * .75); c = lerp(c, lerp(float3(.055, .045, .034), float3(.10, .085, .065), fine), sil * .72); Smooth = lerp(Smooth, .25, sil * .6);
    float moss = saturate((1 - hgt) * 1.3 - .45) * smoothstep(.42, .70, zfbm(P * .31 + 21) + g.g * .25) * (Kind > .5 && Kind < 2.5 ? 1 - Smo.w : .15); c = lerp(c, float3(.040, .052, .018) * (.6 + .8 * fine), moss * .75);
    if (Kind > 4.5) { Alp = step(.5, a.a * .55 + (zfbm(P * 1.9) - .5) * .9 + .22 - Smo.w * (.10 + .22 * mid + .12 * d)); c = float3(.50, .49, .45) * lerp(.5, 1, mid) * (1 - .6 * d); }
    // blown leaves
    float leaves = 0;
    [branch] if (g.b > .05 && !upright)
    {
        float2 lu = P * .40; float4 lf = SAMPLE_TEXTURE2D(_ZBLeafD, REP, lu); float above = _ZBHero.w > .5 && _ZBHero.w < 1.5 ? 1 : 0; /* from above dead leaves are litter, not the subject */ float l = lerp(1, .55, above) * saturate(g.b * 1.35 - .16) * lerp(.7, 1.2, znoise(P * 1.7)), cover = smoothstep(1 - l - .06, 1 - l + .06, lf.a) * step(.02, l) * step(.02, lf.a);
        c = lerp(c, lf.rgb * lerp(1, .42, above), cover); n = normalize(lerp(n, zunpack(SAMPLE_TEXTURE2D(_ZBLeafN, REP, lu), 1.2), cover)); leaves = cover; hgt = lerp(hgt, .8, cover); Smooth = lerp(Smooth, .25, cover); AO *= lerp(1, .85, cover);
    }

    // water: first the surface darkens, then the hollows fill
    float wet = _ZBClimate.x, soak = saturate(wet * 1.25 - .10 * hgt), level = g.r * 1.75 * smoothstep(.25, 1, wet) + (big - .44) * .16 * wet, grit = _ZBGarden * (Kind > 3.5 && Kind < 4.5 ? 1 : 0), brink = level - hgt * lerp(lerp(.42, .55, _ZBGarden), .13, grit) - lerp(lerp(.22, .17, _ZBGarden), .38, grit) + grit * (zfbm(P * 1.7 + 31) - .5) * .10, pool = smoothstep(.0, lerp(lerp(.13, .045, _ZBGarden), .075, grit), brink) * (upright ? 0 : 1); /* on gravel the water has a soft, wandering edge: single stones would spray it */ if (Kind > 2.5 && Kind < 3.5) pool *= .35;
    float dry = _ZBPort * (_ZBHero.w > .5 && _ZBHero.w < 1.5 ? 1 : 0); /* from above, black water would swallow the fight */ c *= lerp(1, lerp(.60, .80, dry), soak); Smooth = lerp(Smooth, lerp(.66, .86, saturate(1 - hgt * .7 + g.r * .5)) * (Kind > 2.5 && Kind < 4.5 ? .80 : 1), soak); c = lerp(c, c * lerp(.42, .70, dry) + float3(.0035, .0032, .0028) * (1 + 3 * dry), pool); Smooth = lerp(Smooth, .975, pool); AO = lerp(AO, 1, pool);
    Smooth = lerp(Smooth, .42, leaves * (1 - pool)); float3 s = normalize(lerp(n, float3(0, 0, 1), saturate(pool * 1.05))); s.xy *= lerp(1, .8, soak);
    [branch] if (_ZBGarden > .5 && !upright && pool < .98)
    {
        // wheel marks and scuffed gravel: the slope of the dirt map, and of a slow noise
        float e = .13; float2 rut = float2(SAMPLE_TEXTURE2D_LOD(_ZBCtl, CLA, zmap(P + float2(e, 0)), 0).g, SAMPLE_TEXTURE2D_LOD(_ZBCtl, CLA, zmap(P + float2(0, e)), 0).g) - float2(SAMPLE_TEXTURE2D_LOD(_ZBCtl, CLA, zmap(P - float2(e, 0)), 0).g, SAMPLE_TEXTURE2D_LOD(_ZBCtl, CLA, zmap(P - float2(0, e)), 0).g);
        float loose = Kind > 3.5 && Kind < 4.5 ? 1 : .25; float2 q9 = P * 3.1; float h9 = znoise(q9), rl = znoise(q9 * 2.7); s.xy += (rut * 2.6 * loose - (float2(znoise(q9 + float2(.3, 0)), znoise(q9 + float2(0, .3))) - h9) * .6 * loose - (float2(znoise(q9 * 2.7 + float2(.3, 0)), znoise(q9 * 2.7 + float2(0, .3))) - rl) * .35 * loose) * (1 - pool); Smooth *= lerp(1, .74, max(loose, Kind > 2.5 && Kind < 3.5 ? 1 : 0) * (1 - pool)); c *= lerp(1, lerp(.72, 1.16, h9 * .6 + rl * .4), loose * (1 - pool) * .8);
        float brim = smoothstep(-.16, 0, brink) * (1 - pool); c *= 1 - .45 * brim; Smooth = lerp(Smooth, .80, brim * .7); // the soaked rim round a pool
    }
    [branch] if (_ZBGarden > .5 && pool > .02 && _ZBHero.w > .5 && _ZBHero.w < 1.5)
    {
        // seen from above a pool mirrors the zenith: torn clouds with the moon behind them, sliding as the camera moves
        float3 r9 = reflect(normalize(POS - _WorldSpaceCameraPos), normalize(float3(s.x * 1.6, 1, s.y * 1.6))); float2 u9 = r9.xz / max(r9.y, .2) * 2.1 + _WorldSpaceCameraPos.xz * .012 + _ZBClimate.z * .004; float cl = zfbm(u9 + 3); Emis += pool * (1 - leaves) * lerp(.30, 1.1, smoothstep(.02, .30, brink)) * lerp(float3(.004, .008, .012), float3(.15, .20, .22), smoothstep(.40, .74, cl + (mid - .5) * .25)) * 1.05;
    }
    [branch] if (_ZBClimate.y > .02 && dist < 34 && !upright) s.xy += zrings(P, _ZBClimate.y) * saturate(1.4 - dist / 24) * lerp(.10, .34, pool);
    s.xy += (float2(znoise(P * 2.7 + _ZBClimate.z * .5), znoise(P * 2.7 + 9 - _ZBClimate.z * .5)) - .5) * .018 * pool * (1 + 2 * _ZBWind.w);
    float3 T = upright ? normalize(cross(float3(0, 1, 0), gN)) : float3(1, 0, 0), Bt = upright ? float3(0, 1, 0) : float3(0, 0, 1), N = normalize(s.x * T + s.y * Bt + max(s.z, .05) * gN);

    // blood that nobody washed away: dark and glossy in the middle, brown at the rim
    float4 w = zwound(POS + float3(0, .25, 0));
    [branch] if (w.b > .02) { float e = w.b + (zfbm(P * 2.3 + 17) - .5) * .75 + (fine - .5) * .10, k = smoothstep(.30, .36, e), deep = smoothstep(.36, .75, e); c = lerp(c, lerp(float3(.022, .0055, .0035), float3(.0085, .0008, .0006), deep), k * .94); Smooth = lerp(Smooth, lerp(.45, .90, deep), k); N = normalize(lerp(N, gN, k * deep * .8)); }
    // what blasts leave
    [branch] if (w.r + w.g > .01)
    {
        float e = saturate(w.r * 1.5 + (mid - .5) * .7 * smoothstep(0, .2, w.r)), rub = smoothstep(.35, .5, e); float3 rn = zunpack(SAMPLE_TEXTURE2D(_ZBRubN, REP, P * .45), 1.4);
        c = lerp(c, SAMPLE_TEXTURE2D(_ZBRubD, REP, P * .45).rgb * .55, rub); N = normalize(lerp(N, normalize(float3(rn.x, rn.z, rn.y)), rub)); Smooth = lerp(Smooth, .3, rub);
        float so = saturate(w.g * 1.3 + (mid - .5) * w.g); c = lerp(c, c * float3(.12, .11, .10), so); Smooth = lerp(Smooth, Smooth * .6, so * (1 - pool)); Emis += float3(1, .22, .04) * 200 * w.a * w.a * smoothstep(.45, .8, zfbm(P * 5 + _ZBClimate.z * .2));
    }
    Smooth = zcalm(N, saturate(Smooth)); oAlb = c; oN = N;
#endif
}
#endif

#ifndef ZB_CAST
#define ZB_CAST
// Everything a body can look like: skin, cloth, leather, hair, eyes; sick, wet, dirty, bleeding, shot, cut, burnt, frozen.
// What differs between two people lives in one row of _ZBBodies (see Cast/Rows.cs), so all of them share a handful of materials.

#define K_SKIN 0
#define K_CLOTH 1
#define K_LEATHER 2
#define K_METAL 3
#define K_HAIR 4
#define K_EYE 5
#define K_RUBBER 6
#define K_FLESH 7
#define ZB_RIM (float3(.55, .78, 1.0) * .035 * GetInverseCurrentExposureMultiplier())

#ifndef SHADERGRAPH_PREVIEW
TEXTURE2D(_ZBBodies);
TEXTURE3D(_ZBNoise); SAMPLER(sampler_ZBNoise);   // r: soft clouds, g: ridges, b: fine grain, a: cells. Tiles every metre.
float _ZBWet;                                     // the town's rain, 0..1

float4 zbRow(float body, int i) { return LOAD_TEXTURE2D_LOD(_ZBBodies, int2(i, (int)(body + .5)), 0); }
float4 zbNoise(float3 p) { return SAMPLE_TEXTURE3D_LOD(_ZBNoise, sampler_ZBNoise, p, 0); }

// raw meat: wet fibres, fat, dark clots
void zbFlesh(float3 r, float deep, inout float3 alb, inout float smooth, inout float3 bump)
{
    float4 n = zbNoise(r * 9), m = zbNoise(r * 27 + .3);
    float3 meat = lerp(float3(.16, .012, .008), float3(.31, .042, .028), n.g);
    meat = lerp(meat, float3(.36, .17, .09), smoothstep(.66, .88, m.r) * .40);          // fat
    meat = lerp(meat, float3(.045, .004, .003), smoothstep(.45, .8, n.r) * .7);         // clots
    alb = lerp(meat, float3(.02, .001, .001), deep); smooth = .72 + .18 * m.g; bump += (m.rgb - .5) * .8;
}

// frayed rims, cut limbs, fading. Returns opacity; stump says how close we are to a cut.
float zbMissing(float Row, float Piece, float3 rest, int kind, float edge, float alpha, float4 n2, float4 n3, float tatter, int cuts, out float stump)
{
    float a = kind == K_HAIR ? alpha - (1 - edge) * .75 : (alpha > .5 ? 1 : 0); stump = 0;   // stacked fur layers get thinner outwards
    if (kind == K_CLOTH && tatter > .01) a = min(a, smoothstep(-.004, .004, edge - tatter * (.012 + .06 * saturate(n2.r * 1.7 - .55 + (n3.g - .5) * .6))));
    [loop] for (int i = 0; i < cuts; i++)
    {
        float4 p = zbRow(Row, 33 + i), q = zbRow(Row, 39 + i), s = zbRow(Row, 45 + i);   // point, clean | direction, reach | how wide
        float ragged = lerp(.035, .002, p.w), d = dot(rest - p.xyz, q.xyz) + (n3.r - .5) * ragged * 2 + (n2.g - .5) * ragged;
        float3 v = rest - p.xyz; bool gone = d > 0 && d < q.w && length(v - q.xyz * dot(v, q.xyz)) < s.x;
        if (Piece > .5) { if (i == (int)(Piece - .5)) { if (!gone) a = 0; stump = max(stump, smoothstep(.05, .0, d)); } }
        else { if (gone) a = 0; stump = max(stump, smoothstep(-.06 - .05 * n2.r, 0, d) * step(length(v), s.x)); }
    }
    return a;
}
#endif

void CastSurf_float(float3 POS, float3 NRM, float3 TAN, float3 BIT, float4 UV0, float4 UV1, float4 UV2, float4 VC, bool FACE,
    UnityTexture2DArray Sheet, UnityTexture2DArray Nrm, UnityTexture2DArray Msk, UnityTexture2DArray Det, float Row, float Cards, float Piece,
    out float3 oAlb, out float3 oN, out float Metal, out float Smooth, out float AO, out float3 Emis, out float Alp, out float Cut, out float Sss)
{
    oAlb = .5; oN = NRM; Metal = 0; Smooth = .4; AO = 1; Emis = 0; Alp = 1; Cut = .5; Sss = 0;
#ifndef SHADERGRAPH_PREVIEW
    float3 rest = UV1.xyz; int kind = (int)(UV2.w + .5); float slice = floor(UV0.z + .5), edge = UV2.y, vao = UV2.z;
    float4 r0 = zbRow(Row, 0), r2 = zbRow(Row, 2), r8 = zbRow(Row, 8); float living = r2.w < -.5 ? 1 : 0; r2.w = max(r2.w, 0);     // sick, blood, dirt, seed | tatter, wet, fade, infected | cuts, wounds, mouth height
    int cuts = (int)(r8.x + .5), wounds = (int)(r8.y + .5);
    float3 seed = float3(r0.w, r0.w * 1.7, r0.w * 2.3) * 7.13;
    float4 n2 = zbNoise(rest * 3.7 + seed.zxy), n3 = zbNoise(rest * 13 + seed);
    float4 c = slice >= 0 ? SAMPLE_TEXTURE2D_ARRAY(Sheet.tex, Sheet.samplerstate, UV0.xy, slice) : float4(.5, .5, .5, 1);
    float stump; Alp = zbMissing(Row, Piece, rest, kind, edge, c.a, n2, n3, r2.x, cuts, stump); Cut = kind == K_HAIR ? .22 : .5;

    float ghost = r2.z;
#if !(defined(SHADERPASS) && defined(SHADERPASS_SHADOWS) && SHADERPASS == SHADERPASS_SHADOWS)
    if (r2.y > 1.01)   // giants: seen from above, what stands between the eye and the hero thins out (row 54: where the hero is)
    {
        float4 who = zbRow(Row, 54); if (who.w > .5) { float3 ray = who.xyz - _WorldSpaceCameraPos, me = POS - _WorldSpaceCameraPos; float len = length(ray), along = dot(me, ray) / len; float off = length(me - ray * (along / len)); ghost = max(ghost, .86 * smoothstep(1.55, .85, off) * step(along, len - .8)); }
    }
#endif
    if (kind == K_HAIR || ghost > .001)   // hair and fading bodies are stippled; the frame blending smooths it
    {
        float4 h = TransformWorldToHClip(GetCameraRelativePositionWS(POS)); float2 sp = floor((h.xy / h.w * .5 + .5) * _ScreenSize.xy);
        float g = frac(52.9829189 * frac(dot(sp + _TaaFrameInfo.z * 5.588238, float2(.06711056, .00583715))));
        if (kind == K_HAIR) Cut = lerp(.14, .52, g);
        if (ghost > g * .999 + .0005) Alp = 0;
    }
#if defined(SHADERPASS) && defined(SHADERPASS_SHADOWS)
#if SHADERPASS == SHADERPASS_SHADOWS
    #define ZB_ONLY_SHAPE
#endif
#endif
#ifndef ZB_ONLY_SHAPE
    float4 n1 = zbNoise(rest * 1.0 + seed);

    // ---- the cloth or skin itself ----
    float3 N = normalize(NRM); if (!FACE) N = -N;
    float3 bump = 0; float2 nx = 0; float4 m = float4(0, 1, 0, .4);
    if (slice >= 0) { nx = SAMPLE_TEXTURE2D_ARRAY(Nrm.tex, Nrm.samplerstate, UV0.xy, slice).xy * 2 - 1; m = SAMPLE_TEXTURE2D_ARRAY(Msk.tex, Msk.samplerstate, UV0.xy, slice); }
    if (living > .5 && kind == K_SKIN && slice >= 0)   // a townsperson who never fell ill wears the same face without its sores: colour from far away, only a hint of the marks
    {
        float3 soft = SAMPLE_TEXTURE2D_ARRAY_LOD(Sheet.tex, Sheet.samplerstate, UV0.xy, slice, 5).rgb; float far = dot(soft, float3(.3, .59, .11)), near = dot(c.rgb, float3(.3, .59, .11)); c.rgb = lerp(far.xxx, soft, .8) / max(far, .01) * lerp(far, max(near, far * .72), .34);
    }
    float3 alb = c.rgb; float sm = m.a, met = m.r, ao = m.g * vao; float sss = 0;
    if (kind != K_EYE && kind != K_HAIR)
    {
        float4 d = SAMPLE_TEXTURE2D_ARRAY(Det.tex, Det.samplerstate, UV0.xy * UV2.x, UV0.w); float k = kind == K_SKIN ? .45 : 1;
        nx += (d.xy * 2 - 1) * k; alb *= lerp(1, d.b * 2, kind == K_SKIN ? .55 : .8); sm += (d.a - .5) * (kind == K_SKIN ? .35 : .5);
    }
    int tint = (int)(VC.a * 8 + .5); if (tint > 0) { float4 t = zbRow(Row, 2 + tint); alb = lerp(alb, t.rgb * alb / .36, t.a); }
    if (kind == K_CLOTH || kind == K_LEATHER)   // what a survivor has put on: cloth dyed by height, its folds and seams kept
    {
        float4 dye = zbRow(Row, rest.y > 1.52 ? 57 : rest.y > .93 ? 55 : 56); if (dye.a > .01) { float l = dot(alb, float3(.3, .59, .11)); alb = lerp(alb, dye.rgb * (.30 + 5.5 * l), dye.a * (kind == K_LEATHER ? .45 : 1)); }
    }
    alb *= VC.rgb * 2; float4 r7 = zbRow(Row, 7);
    if (kind == K_LEATHER) sm += .18;
    if (kind == K_METAL && slice < 0) { met = saturate(1 - smoothstep(.45, .75, n2.r + n3.b * .3 - .1)); sm = lerp(.25, .62, met) + (n3.b - .5) * .3; }

    // ---- sickness ----
    float sick = r0.x;
    if (kind == K_SKIN)
    {
        sss = 1; alb *= r7.rgb; float l = dot(alb, float3(.3, .59, .11));
        alb = lerp(alb, l * float3(1.02, 1.02, .90), .25 * sick);
        float bruise = smoothstep(.52, .78, n1.r + .25 * (n2.r - .5)); alb = lerp(alb, alb * float3(.60, .45, .62), bruise * .8 * sick);
        float vein = smoothstep(.80, .97, n2.g) * smoothstep(.35, .6, n1.g); alb = lerp(alb, alb * float3(.42, .40, .55), vein * .75 * sick);
        float sore = smoothstep(.74, .80, n2.a * .6 + n1.b * .5) * sick; alb = lerp(alb, float3(.20, .035, .022), sore * .8); sm += sore * .25; bump += (n3.rgb - .5) * sore * .8;
        sm += .06 * sick * n2.r;
        alb = lerp(alb, dot(alb, float3(.3, .59, .11)) * float3(1.12, 1.28, 1.36) + float3(.018, .024, .028), .34 * r2.w);   // pale and cold, so they read on dark cobbles
    }
    if (kind == K_CLOTH && r2.x > .01)   // rips show what is under the cloth
    {
        float t = n2.g * .62 + n1.g * .5 + (n3.r - .5) * .10, at = 1.24 - .20 * r2.x, rip = smoothstep(at, at + .012, t), rim = smoothstep(at - .05, at, t) * (1 - rip);
        float3 sk = r7.rgb * float3(.40, .33, .28) * (.7 + .6 * n3.r); sk = lerp(sk, float3(.16, .02, .014), smoothstep(.45, .7, n3.b + r0.y * .2));
        alb = lerp(alb * (1 - .35 * rim), sk * .55, rip); sss = max(sss, rip); sm = lerp(sm, .5, rip); bump += (n3.rgb - .5) * rim * 1.5;
    }

    // ---- dirt: mud from the street up, grime where cloth rubs, old stains ----
    float dirt = r0.z;
    if (kind != K_EYE && kind != K_FLESH)
    {
        float mud = saturate(smoothstep(.75, .02, rest.y + (n2.r - .5) * .55) * 1.1 - .12) * dirt, grime = smoothstep(.42, .80, n1.r * .55 + n2.r * .35 + n3.b * .25) * dirt;
        float take = kind == K_SKIN ? .6 : kind == K_HAIR ? .35 : 1;
        alb = lerp(alb, float3(.055, .042, .030) * (.7 + n3.r * .6), saturate(mud * .85 + grime * .55) * take); sm = lerp(sm, .22, saturate(mud * .7 + grime * .4) * take); met *= 1 - .8 * mud;
        alb *= 1 - .30 * dirt * smoothstep(.75, .35, ao);
    }

    // ---- old blood: down from the mouth, on the hands, in splashes ----
    float bl = r0.y, drip = zbNoise(float3(rest.x * 7, rest.y * .9, rest.z * 7) + seed).r;
    if (bl > .01 && kind != K_EYE)
    {
        float my = r8.z, w = .035 + .10 * saturate((my - rest.y) * 2.2);
        float front = step(0, rest.z) * exp(-rest.x * rest.x / (w * w)) * smoothstep(my + .02, my - .015, rest.y) * smoothstep(my - .75, my - .15, rest.y);
        float b = front * 1.25 * bl + smoothstep(.62, .74, n1.r * .75 + n2.b * .3) * bl * .85; b = saturate(b * (.35 + 1.3 * drip) + (n3.r - .5) * .35 * saturate(b * 3));
        float th = smoothstep(.22, .62, b), core = smoothstep(.5, .9, b), soak = kind == K_CLOTH ? .25 : 0;
        alb = lerp(alb, lerp(float3(.115, .016, .010), float3(.045, .004, .003), core), th * (.93 - soak * .3)); sm = lerp(sm, .42 + .33 * core - soak * .4, th); sss *= 1 - th * .7;
    }

    // ---- fresh wounds, in the place that was hit ----
    float hole = 0, wet = 0;
    [loop] for (int j = 0; j < wounds; j++)
    {
        float4 p = zbRow(Row, 9 + j), q = zbRow(Row, 21 + j); float3 d = rest - p.xyz; float L;
        if (q.w > .5)   // a slash
        { float t = clamp(dot(d, q.xyz), -p.w, p.w), s = length(d - q.xyz * t); L = s / (.026 * (1.15 - abs(t) / p.w)) + (n3.r - .5) * .35; wet = max(wet, smoothstep(.10, .01, s + (drip - .5) * .10)); }
        else { float l = length(d); L = l / p.w + (n3.r - .5) * .9; wet = max(wet, smoothstep(p.w * 4.2, p.w * .8, l + (n2.r - .5) * p.w * 3)); }
        float run = length(d.xz) + abs(drip - .5) * .06; wet = max(wet, step(d.y, 0) * smoothstep(.030 + p.w * .5, .008, run) * smoothstep(-.42, -.02, d.y) * .95);   // it runs down
        hole = max(hole, smoothstep(1.05, .60, L));
    }
    wet = max(wet, stump);
    if (kind != K_EYE)
    {
        float k = smoothstep(.30, .55, wet + (n3.b - .5) * .3 * saturate(wet * 4));
        alb = lerp(alb, lerp(float3(.19, .010, .007), float3(.075, .003, .002), smoothstep(.5, 1, wet)), k * .95); sm = lerp(sm, .84, k); met *= 1 - k; sss *= 1 - k * .5;
        if (hole > .01) { float3 f = alb; float fs = sm; float3 fb = 0; zbFlesh(rest, smoothstep(.7, 1, hole) * .6, f, fs, fb); alb = lerp(alb, f, hole); sm = lerp(sm, fs, hole); bump += fb * hole; ao *= 1 - .55 * hole; }
    }
    if (kind == K_FLESH && slice < 0) { zbFlesh(rest * 1.7, 0, alb, sm, bump); sss = .5; if (VC.r < .25) { alb = lerp(float3(.46, .35, .23), float3(.17, .02, .012), smoothstep(.35, .65, n3.r)); sm = .55; } }
    if (!FACE && cuts > 0 && kind != K_HAIR) { zbFlesh(rest, .35, alb, sm, bump); met = 0; }

    float4 r1 = zbRow(Row, 1);   // burnt, frost, shock, glow
    if (kind == K_EYE) { ao = 1; sm = .94; Emis += alb * r7.w; }
    if (kind == K_HAIR) { float s = frac(UV0.x * 90 + n3.r); alb *= .55 + .9 * s; sm = .30 + .22 * s; ao *= .6 + .4 * vao; }

    // ---- rain ----
    float own = saturate(r2.y - 1), rain = saturate(max(_ZBWet * min(r2.y, 1), own));   // some bring their own water
    if (own > .01 && kind != K_EYE)
    {   // rivulets running down him
        float4 f = zbNoise(float3(rest.x * 6 + n2.r * .3, rest.y * .8 + _TimeParameters.x * .55, rest.z * 6)); float run = smoothstep(.55, .92, f.g) * own * saturate(1.2 - abs(N.y)); alb *= 1 - .35 * run; sm = lerp(sm, .93, run * .9); bump += (f.gbr - .5) * run * .9;
    }
    if (rain > .01 && kind != K_EYE)
    {
        float up = saturate(N.y * .5 + .6), w = rain * saturate(up + .35 * n2.r), drink = kind == K_CLOTH ? .50 : kind == K_SKIN ? .12 : kind == K_HAIR ? .45 : .22;
        alb *= 1 - drink * w; sm = lerp(sm, kind == K_CLOTH ? .58 : kind == K_HAIR ? .52 : .80, w * (kind == K_CLOTH ? .7 : .8) * (.55 + .6 * n2.r));
    }

    // ---- light bursting through the volatile ones ----
    if (r1.w > .01 && kind != K_EYE)
    {
        float4 gc = zbRow(Row, 51); float4 gn = zbNoise(rest * 2.1 + seed + (n2.rgb - .5) * .06); float cr = smoothstep(.86, 1.0, gn.g - (1 - n3.g) * .10) * smoothstep(.50, .70, n1.r + (n2.r - .5) * .4);
        if (kind == K_SKIN) { Emis += gc.rgb * cr * cr * r1.w * 9; alb = lerp(alb, float3(.06, .02, .01), smoothstep(.1, .6, cr) * .7); }
        else Emis += gc.rgb * cr * cr * r1.w * 1.6;
        float4 lp = zbRow(Row, 52);   // a lamp inside the body lights what is around it, as strongly by day as by night
        if (lp.w > .01)
        {
            float3 to = lp.xyz - rest; float q = dot(to, to), big = zbRow(Row, 53).x;
            if (big < .15) Emis += gc.rgb * (alb + .03) * lp.w * 7 / (1 + q * 150) * saturate(1.15 - q * 7) * GetInverseCurrentExposureMultiplier();
            else Emis += lerp(gc.rgb, 1, .10) * (alb + .012) * lp.w * (kind == K_SKIN ? 7 : 2.3) * vao / (.55 + q * 6.5) * saturate(dot(N, to) / sqrt(q + 1e-5) * .8 + .25) * saturate(1.25 - q * .9) * GetInverseCurrentExposureMultiplier();   // a heart: it lights her ribs, her face from below, the hat and the corolla
        }
    }
    if (r1.w > .01 && kind == K_EYE) { float4 lp = zbRow(Row, 52); float3 to = lp.xyz - rest; float4 beat = zbRow(Row, 53); float reach = max(.14, beat.x), q = dot(to, to); if (lp.w > .01 && q < reach * reach)
        {
            float3 gc2 = zbRow(Row, 51).rgb + .01;
            if (reach < .15) Emis += gc2 * lp.w * .85 * GetInverseCurrentExposureMultiplier();
            else
            {   // wet flesh with a light inside: bright where it is thin, dark along the vessels and the walls between its chambers
                float t = _TimeParameters.x; float4 cv = zbNoise(rest * 2.3 + float3(.13, .4, .7)), cf = zbNoise(rest * 6.5 + float3(0, t * .02, 0)); float3 V2 = normalize(GetWorldSpaceNormalizeViewDir(GetCameraRelativePositionWS(POS))); float rim = 1 - saturate(dot(N, V2));
                float room = smoothstep(.32, .72, cv.r + (cf.r - .5) * .35) * (1 - .75 * smoothstep(.70, .95, cv.g)); float wave = saturate(beat.y * 1.4 - abs(to.y * 5 + .4 - beat.y) * .35); float thin = room * (.45 + .75 * wave) + rim * rim * .55; float3 skin2 = c.rgb * c.rgb;
                Emis += gc2 * skin2 * thin * lp.w * 1.9 * GetInverseCurrentExposureMultiplier(); alb = lerp(alb, alb * float3(.80, .52, .50), smoothstep(.55, .9, cv.g) * .6); bump += (zbNoise(rest * 4 + float3(0, -t * .10, t * .06)).rgb - .5) * .55; sm = .90;
                if (beat.z > .001)
                {   // a sac with something in it: dark and bright below the line where the sap stands, a thin lit skin above
                    float line_ = lp.y + beat.w + .006 * sin(rest.x * 60 + t * 3) + (cv.b - .5) * .03, full = smoothstep(line_ + .012, line_ - .012, rest.y), brim = exp(-abs(rest.y - line_) * 90);
                    Emis = gc2 * (.05 + skin2 * 1.4) * lp.w * GetInverseCurrentExposureMultiplier() * (lerp(.10, .55 + .75 * thin, full) + brim * .35); alb = lerp(alb * float3(1.15, 1.1, .9), alb * float3(.55, .50, .25), full);
                }
            }
        } }
    // ---- charred, frozen, electrified ----
    if (r1.x > .01)
    {
        float k = smoothstep(1.02 - r1.x * 1.1, 1.22 - r1.x * 1.0, n2.r * .7 + n1.r * .5);
        alb = lerp(alb, float3(.012, .010, .009) * (.5 + n3.r), k); sm = lerp(sm, .28 + .3 * n3.g, k); sss *= 1 - k; bump += (n3.rgb - .5) * k * 1.2; met *= 1 - k;
        // embers: a few patches that glow and fade, not a net over the whole body
        float br = zbNoise(rest * .9 + seed.yzx + float3(0, _TimeParameters.x * .05, _TimeParameters.x * .03)).r; Emis += float3(1, .17, .012) * smoothstep(.90, 1.0, n2.g + n3.g * .10) * smoothstep(.50, .72, br) * k * r1.x * 1.6 * GetInverseCurrentExposureMultiplier();
    }
    if (r1.y > .01)
    {
        float k = smoothstep(1.0 - r1.y * 1.05, 1.25 - r1.y, n2.g * .5 + n1.r * .4 + saturate(N.y) * .25 + n3.g * .15);
        alb = lerp(alb, float3(.62, .74, .82) * (.75 + .4 * n3.g), k * .88); sm = lerp(sm, .55 + .35 * n3.a, k); bump += (n3.gab - .5) * k; met *= 1 - k;
    }
    if (r1.z > .01) { float z = zbNoise(rest * 2.3 + float3(0, _TimeParameters.x * 3.1, _TimeParameters.x * 2.3)).g; float on = smoothstep(.42, .60, zbNoise(rest * 1.1 + floor(_TimeParameters.x * 14) * .37).r); Emis += float3(.30, .62, 1.5) * smoothstep(.90, .995, z) * on * r1.z * 2.2 * GetInverseCurrentExposureMultiplier(); }

    // ---- hand over ----
    nx = clamp(nx, -1.4, 1.4); float3 T = normalize(TAN), B = normalize(BIT);
    oN = normalize(N + (T * nx.x + B * nx.y) * (kind == K_HAIR ? .8 : 1) + bump * .55);
    // a breath of cold light along the outline of the infected, from the sky side; ZB_RIM is how much
    if (r2.w > .01 && kind != K_EYE)
    {
        float3 Vw = normalize(GetWorldSpaceNormalizeViewDir(GetCameraRelativePositionWS(POS))); float e = 1 - saturate(dot(normalize(lerp(N, oN, .5)), Vw));
        Emis += ZB_RIM * r2.w * e * e * e * saturate(.55 + .6 * N.y) * ao;
    }
    oAlb = saturate(alb); Metal = saturate(met); Smooth = clamp(sm, .04, .96); AO = saturate(ao); Sss = saturate(sss);
#endif
#endif
}
#endif

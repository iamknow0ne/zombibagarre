# BERLINE: a tired family saloon of the eighties. Long flat bonnet, slim pillars, big glass, grey plastic bumpers. Our own design, no make.
from common import *

ZF, ZR, R, ARCH = 1.35, -1.35, .305, .352
plan = curve((-2.30, .800), (-2.0, .838), (-1.2, .858), (0, .862), (1.2, .852), (1.9, .828), (2.17, .788))
belt = curve((-2.30, .912), (-1.6, .930), (-.3, .908), (.95, .872), (1.6, .822), (2.15, .748))
flank = curve((.18, -.080), (.26, -.036), (.36, -.011), (.50, 0), (.612, .002), (.626, -.008), (.70, -.010), (.80, -.021), (.93, -.048))
taper = curve((-1.6, -.050), (-.9, -.012), (-.2, 0), (.3, -.012), (.99, -.055))
def width(z, y):
    b = belt(z); h = np.maximum(y - b, 0); cab = ss(-1.60, -1.50, z) * ss(1.02, .94, z); return plan(z) + flank(np.minimum(y, b)) - cab * (.014 * ss(0, .012, h) - taper(z) * ss(0, .10, h)) - (.27 * h + .30 * h * h)
def coach():
    return Coach([(2.085, .215, 0, 'lip'), (2.150, .36, .03, 'apron'), (2.178, .55, .03, 'bar'), (2.150, .750, .045, 'nose'), (1.60, .824, .25, 'bonnet'), (.985, .888, .03, 'cowl'), (.265, 1.345, .10, 'head'), (-.35, 1.388, .3, 'roof'), (-.93, 1.352, .10, 'back'), (-1.50, .960, .05, 'shelf'), (-2.245, .918, .045, 'boot'), (-2.290, .62, .03, 'tail'), (-2.275, .36, .03, 'skirt'), (-2.22, .24, 0, 'end')], width,
        [('lip', .03), ('apron', .045), ('bar', .05), ('nose', .045), ('bonnet', .030), ('cowl', .045), ('head', .040), ('roof', .045), ('back', .040), ('shelf', .040), ('boot', .026), ('tail', .035), ('end', .02)],
        [('lip', .05), ('bar', .060), ('nose', .045), ('bonnet', .030), ('cowl', .028), ('head', .034), ('roof', .045), ('back', .034), ('shelf', .028), ('boot', .034), ('tail', .05), ('end', .05)])

def build(paintwork='paint'):
    C = coach(); at = C.at; gap = .0045; n_ = lambda y, front=True: C.near(2.17 if front else -2.29, y); PAINT = paintwork
    crease = [[(z, y) for z in np.arange(-2.28, 2.16, .07)] for y in (.585, .612, .626, .655, .50)]
    arches = disc(ZF, R, ARCH).union(disc(ZR, R, ARCH)).union(box2(ZF - ARCH, 0, ZF + ARCH, R)).union(box2(ZR - ARCH, 0, ZR + ARCH, R)); side = C.flank - arches; inner = C.flank.buffer(-.034)
    above = poly([(z, float(belt(z)) + .030) for z in np.linspace(-2.3, 2.1, 60)] + [(2.1, 2), (-2.3, 2)])
    fd = rounded(box2(-.155, .262, .868, 1.6) & inner, .014); rd = rounded((poly([(-.160, .262), (-.160, 1.6), (-.80, 1.6), (-.945, 1.31), (-1.13, .94), (-1.13, .262)]) & inner) - disc(ZR, R, ARCH + .048), .014); wing = side & box2(.868 + gap, 0, 2.4, 2) & poly([(z, float(belt(z)) + (.004 if z < .985 else 1)) for z in np.linspace(.8, 2.3, 120)] + [(2.3, 0), (.8, 0)])
    w1 = rounded(fd.buffer(-.036) & above, .022); w2 = rounded(rd.buffer(-.036) & above, .022); post = box2(-.835, 0, -.860, 2); w2, w3 = sorted([g for g in rounded(w2 - post, .010).geoms], key=lambda g: -g.area)[:2]
    lampY = (.582, .716); blinkS = box2(2.055, lampY[0], 2.3, lampY[1]); tailY = (.640, .812); tailS = box2(-2.185, tailY[0], -2.4, tailY[1])
    # ---- flanks
    into('shell'); use(PAINT); sheet(C, 'side', wing - blinkS, lines=crease, mirror='shell'); sheet(C, 'side', side - wing.buffer(gap) - fd.buffer(gap) - rd.buffer(gap) - tailS, lines=crease, mirror='shell'); sheet(C, 'side', rd - w2 - w3, lines=crease, mirror='shell')
    for a in (ZF, ZR): sheet(C, 'side', (disc(a, R, ARCH + .017) - disc(a, R, ARCH - .001)) & box2(-3, .27, 3, 2), .2, .012, .0065, mirror='shell')
    into('doorR'); pivot('doorR', (.80, .5, .86)); pivot('doorL', (-.80, .5, .86)); sheet(C, 'side', fd - w1, lines=crease, mirror='doorL')
    strip = lambda z0, z1: box2(z0, .470, z1, .516); use('plastic')
    for g, m, a, b in (('doorR', 'doorL', .855, -.142), ('shell', 'shell', -.172, -.955), ('shell', 'shell', .994, .882), ('shell', 'shell', -1.760, -2.02)): into(g); sheet(C, 'side', strip(a, b), .2, .010, .009, mirror=m)
    into('doorR'); ring(C, 'side', w1, 'doorL'); into('shell'); ring(C, 'side', w2, 'shell'); ring(C, 'side', w3, 'shell'); pane(C, 'side', w1, 'glassR', 'glassL'); pane(C, 'side', w2, 'glassR', 'glassL'); pane(C, 'side', w3, 'glassR', 'glassL')
    use('chrome'); into('doorR'); band = lambda a, b: poly([(z, float(belt(z)) + .006) for z in np.linspace(a, b, 24)] + [(z, float(belt(z)) + .019) for z in np.linspace(b, a, 24)]); sheet(C, 'side', band(.85, -.148), .3, .006, .004, mirror='doorL'); into('shell'); sheet(C, 'side', band(-.166, -1.10), .3, .006, .004, mirror='shell')
    use('plastic'); louvre = [poly([(-1.175 - i * .034, .985), (-1.150 - i * .034 + .030, 1.06 + .0), (-1.137 - i * .034 + .030, 1.06), (-1.162 - i * .034, .985)]) for i in range(4)]; [sheet(C, 'side', l, .2, .006, .003, mirror='shell') for l in louvre]
    # ---- above
    into('hood'); pivot('hood', (0, .88, 1.02)); use(PAINT); hood = rounded(C.strip(at['nose'] + .012, at['cowl'] - .050, .050), .018); q = np.linspace(at['nose'], at['cowl'], 30); sheet(C, 'top', hood, .085, lines=[np.stack([q, np.full(30, k * v)], -1) for k in (-1, 1) for v in (.34, .36)])
    into('shell'); body = C.strip(at['nose'] + .008, at['cowl'] - .002, 0) - hood.buffer(gap); vent = body & box2(at['cowl'] - .050, -.70, at['cowl'], .70); sheet(C, 'top', body - vent.buffer(.001)); use('plastic'); sheet(C, 'top', vent, .2, off=-.004); [sheet(C, 'top', box2(at['cowl'] - .040 + k * .011, a, at['cowl'] - .035 + k * .011, a + .34), .3, .003, .0) for k in range(3) for a in (-.60, -.17, .26)]
    use(PAINT); ws = rounded(C.strip(at['cowl'] + .030, at['head'] - .034, .046), .040); rw = rounded(C.strip(at['back'] + .034, at['shelf'] - .036, .052), .045); q = np.linspace(at['head'], at['back'], 24); sheet(C, 'top', C.strip(at['cowl'] - .002, at['shelf'] + .002, 0) - ws - rw, .09)
    for w, g in ((ws, 'glassF'), (rw, 'glassB')): ring(C, 'top', w, None, .013); pane(C, 'top', w, g)
    s0, s1 = n_(tailY[1], False), n_(tailY[0], False); lid = rounded(C.strip(at['shelf'] + .040, at['boot'] + .010, .046).union(box2(at['boot'] - .02, -.400, n_(.585, False), .400)), .014); lampT = [sg.box(s0, min(k * .414, k * .9), s1, max(k * .414, k * .9)) & C.strip(s0 - .05, s1 + .05, 0) for k in (-1, 1)]
    use(PAINT); into('boot'); pivot('boot', (0, .95, -1.55)); sheet(C, 'top', lid, .085); into('shell'); sheet(C, 'top', C.strip(at['shelf'] + .002, at['skirt'], 0) - lid.buffer(gap) - lampT[0] - lampT[1])
    # ---- face
    f0, f1 = n_(lampY[1]), n_(lampY[0]); f0, f1 = min(f0, f1), max(f0, f1); mouth = rounded(box2(f0, -.385, f1, .385), .008); eye = [rounded(sg.box(f0, min(k * .402, k * .716), f1, max(k * .402, k * .716)), .010) for k in (-1, 1)]; blink = [sg.box(f0, min(k * .728, k * .9), f1, max(k * .728, k * .9)) & C.strip(f0 - .05, f1 + .05, 0) for k in (-1, 1)]
    use(PAINT); sheet(C, 'top', C.strip(at['apron'], at['nose'] + .008, 0) - mouth - eye[0] - eye[1] - blink[0] - blink[1]); use('grey'); sheet(C, 'top', C.strip(0, at['apron'], 0) - box2(.05, -.42, at['apron'] - .05, .42), .1); use('under'); sheet(C, 'top', C.strip(.03, at['apron'] - .03, .30), .3, 0, -.05); use('grey'); sheet(C, 'top', C.strip(at['skirt'], C.s[-1], 0), .1)
    use('under'); sheet(C, 'top', mouth.buffer(.01), .3, 0, -.045); use('plastic'); sheet(C, 'top', mouth - mouth.buffer(-.009), .2, .04, .002)
    for i in range(6): a = f0 + (f1 - f0) * (i + .75) / 6.5; sheet(C, 'top', box2(a, -.378, a + .0085, .378), .3, .024, -.004)
    use('chrome'); m = (f0 + f1) / 2; sheet(C, 'top', box2(m - .006, -.378, m + .006, .378), .3, .012, .004)
    use('plastic'); [sheet(C, 'top', e - e.buffer(-.008), .2, .050, .002) for e in eye]
    for k in (-1, 1):
        into('shell'); use('reflect'); ym = (lampY[0] + lampY[1]) / 2; z = 2.170; sheet(C, 'top', eye[(k + 1) // 2].buffer(.002), .2, 0, -.052); into('lampH'); [lathe([(-.050, 0), (-.048, .020), (-.030, .048), (0, .061), (.002, .058)], (k * x, ym, z - .012), 'z', 18) for x in (.480, .628)]; use('clear.bulb'); [rod(-.045, -.020, .010, (k * x, ym, z - .012), 'z', n=8) for x in (.480, .628)]
    into('lens'); [(use('seelens'), sheet(C, 'top', e.buffer(-.006), .12, 0, -.002)) for e in eye]
    into('lampI'); use('amber'); [sheet(C, 'top', b.buffer(-.002), .06, .012, .001) for b in blink]; sheet(C, 'side', (blinkS & C.flank).buffer(-.002), .06, .012, .001, mirror='lampI')
    # ---- tail
    cell = lambda k, a, b: sg.box(s0, min(k * a, k * b), s1, max(k * a, k * b))
    for i, k in enumerate((-1, 1)):
        L = lampT[i]; low = box2(s0 + (s1 - s0) * .60, -1, s1 + 1, 1); into('lampB'); use('red.b'); sheet(C, 'top', (L & cell(k, .414, .60) - low).buffer(-.003), .06, .012, .002); into('lampT'); use('red'); sheet(C, 'top', (L & cell(k, .604, .9) - low).buffer(-.003), .06, .012, .002)
        into('lampR'); use('clear'); sheet(C, 'top', (L & cell(k, .414, .60) & low).buffer(-.003), .06, .012, .002); into('lampI'); use('amber'); sheet(C, 'top', (L & cell(k, .604, .9) & low).buffer(-.003), .06, .012, .002); into('shell'); use('plastic'); sheet(C, 'top', L, .2, .02, -.006)
    into('lampT'); use('red'); sheet(C, 'side', (tailS & C.flank).buffer(-.002), .06, .012, .001, mirror='lampT')
    # ---- bumpers
    sec = [(-.030, -.085), (.022, -.088), (.040, -.070), (.044, -.020), (.034, -.014), (.034, .012), (.044, .018), (.042, .066), (.024, .086), (-.030, .086)]; half = [(.838, 1.735), (.846, 1.95), (.836, 2.07), (.795, 2.165), (.700, 2.205), (.36, 2.222)]
    into('bumpF'); use('grey'); sweep([(x, .455, z) for x, z in half] + [(0, .455, 2.226)] + [(-x, .455, z) for x, z in half[::-1]], sec); half = [(.838, -1.735), (.846, -2.05), (.832, -2.19), (.79, -2.285), (.700, -2.322), (.36, -2.336)]; into('bumpB'); sweep([(-x, .455, z) for x, z in half] + [(0, .455, -2.340)] + [(x, .455, z) for x, z in half[::-1]], sec)
    paint.marks['plate.f'] = [paint.print_on(-.24, .405, .24, .505, smear('plate_a'), 1, (.03, .03, .035), 'z')]; paint.marks['plate.b'] = [paint.print_on(-.24, .605, .24, .705, smear('plate_a'), -1, (.03, .03, .035), 'z')]
    into('bumpF'); use('plate.f'); box(0, .455, 2.276, .50, .105, .006, .002); into('boot'); use('plastic'); box(0, .655, -2.325, .56, .15, .020, .008); use('plate.b'); box(0, .655, -2.338, .50, .105, .006, .002)
    # ---- small things
    into('shell'); use('chrome'); 
    for k in (-1, 1): q = np.linspace(at['cowl'] + .05, at['shelf'] - .05, 34); o = C.out(q) - C.nor(q) * .011; E = C.side_p(o); tube([(k * (p[0] + .003), p[1] + .002, p[2]) for p in E], 0, 6, flat=(.0055, .0075), up=(1, 0, 0))
    for g, k in (('doorR', 1), ('doorL', -1)):
        into(g); x = lambda y, z: k * float(width(np.array(z), np.array(y))); use('plastic'); box(x(.785, -.03) , .785, -.035, .020, .034, .165, .006, [('Z', k * -6)]); use('chrome'); box(x(.785, -.03) + k * .011, .790, -.040, .012, .016, .125, .004)
        use('plastic'); tube([(k * .795, .915, .742), (k * .835, .925, .745), (k * .865, .930, .735)], .017, 8); loft([(.775, .955, .052, .032, 3, 0, k * .915), (.750, .960, .088, .062, 3.4, 0, k * .915), (.700, .962, .096, .068, 3.6, 0, k * .915), (.690, .962, .090, .062, 3.6, 0, k * .915)], 18, 2); use('reflect'); box(k * .915, .962, .6895, .168, .108, .004, .001)
        into('shell'); use('plastic'); box(x(.785, -1.0), .795, -1.005, .020, .034, .145, .006, [('Z', k * -6)]); use('chrome'); box(x(.785, -1.0) + k * .011, .800, -1.005, .012, .016, .110, .004)
    into('shell'); wiper((.30, .912, 1.01), (-.34, 1.03, .80)); wiper((-.28, .912, 1.01), (-.62, 1.05, .74)); use('chrome'); tube([(.70, .86, 1.10), (.71, 1.45, .98)], .0018, 4); use('steel'); tube([(-.42, .235, -1.9), (-.42, .235, -2.33)], .024, 10); use('plastic'); rod(-.004, .010, .030, (.842, .70, -1.80), 'x')
    # ---- below and within
    use('under'); box(0, .235, 0, 1.36, .05, 4.05, .01); box(0, .50, 1.55, .98, .30, .86, .02); box(0, .60, 1.02, 1.42, .54, .06, .01); box(0, .55, -1.85, 1.0, .44, .55, .02); box(0, .70, -1.46, 1.36, .40, .04, .01); well(ZF, .345, .52, .815); well(ZR, .345, .52, .815)
    use('trim'); inner_side = (C.flank & box2(-1.50, .28, 1.0, 1.6)) - w1 - w2 - w3 - arches.buffer(.03); inside_out(sheet(C, 'side', inner_side, .22, 0, -.040, mirror='shell')); inside_out(sheet(C, 'top', C.strip(at['cowl'], at['shelf'], .04) - ws - rw, .25, 0, -.022)); box(0, .905, -1.32, 1.24, .02, .34, .004)
    loft([(1.02, .80, .66, .10, 6, 0), (.86, .80, .67, .115, 6, 0), (.72, .755, .665, .10, 6, 0), (.67, .72, .64, .07, 5, 0)], 24, 2); use('plastic'); box(-.36, .895, .735, .36, .055, .10, .02, [('X', 24)]); box(0, .60, .62, .20, .34, .16, .02); box(0, .42, .25, .17, .14, .60, .02); tube([(0, .48, .34), (0, .64, .30)], .010, 6); rod(-.02, .02, .024, (0, .65, .298), 'y')
    seat(-.36, .02); seat(.36, .02); bench(-.86); steering(-.36, .86, .50); into('shell'); use('reflect'); box(0, 1.265, .36, .20, .05, .012, .004)
    wheel(R); return dict(zf=ZF, zr=ZR, R=R, track=.735, seat=(-.36, .42, 0), size=(4.62, 1.72, 1.43))

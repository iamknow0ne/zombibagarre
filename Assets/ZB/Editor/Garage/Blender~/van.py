# FOURGON: a delivery van of the eighties. Short blunt nose, upright glass, a tall ribbed box, sliding door on the right, two doors behind. Our own design, no make.
from common import *

ZF, ZR, R, ARCH = 1.50, -1.45, .325, .378
plan = curve((-2.55, .935), (-2.2, .965), (-1, .975), (.6, .972), (1.4, .955), (1.9, .925), (2.22, .860))
belt = curve((-2.6, 1.17), (.4, 1.17), (1.3, 1.150), (2.2, 1.04))
flank = curve((.26, -.060), (.36, -.018), (.50, 0), (.700, .002), (.716, -.010), (.80, -.012), (1.14, -.018), (1.40, -.028), (1.9, -.062), (2.10, -.098), (2.28, -.150))
def width(z, y): return plan(z) + flank(y) - ss(.9, 1.7, z) * .10 * np.maximum(y - 1.15, 0)
def coach():
    return Coach([(2.100, .245, 0, 'lip'), (2.170, .40, .03, 'apron'), (2.200, .60, .03, 'bar'), (2.170, .960, .07, 'nose'), (1.640, 1.150, .05, 'cowl'), (.905, 2.085, .16, 'head'), (.20, 2.225, .5, 'front'), (-1.2, 2.250, .6, 'roof'), (-2.44, 2.200, .09, 'back'), (-2.520, 1.17, .3, 'gate'), (-2.500, .46, .03, 'tail'), (-2.46, .33, .03, 'skirt'), (-2.40, .27, 0, 'end')], width,
        [('lip', .03), ('apron', .045), ('bar', .055), ('nose', .055), ('cowl', .060), ('head', .055), ('front', .050), ('roof', .045), ('back', .035), ('gate', .020), ('tail', .020), ('end', .01)],
        [('lip', .05), ('bar', .065), ('nose', .060), ('cowl', .045), ('head', .060), ('front', .090), ('roof', .095), ('back', .075), ('gate', .045), ('tail', .045), ('end', .04)])

def build(paintwork='paint'):
    paint.marks[paintwork] = [paint.print_on(-1.00, .800, .26, 1.115, stamp_text('van_name', ['PRIMEURS', 'DU MARCHÉ'], (1024, 256), align='c'), s, (.10, .16, .09), 'x') for s in (1, -1)] if paintwork == 'paint' else []
    C = coach(); at = C.at; gap = .005; PAINT = paintwork; paint.HEIGHT.update(low=.24, high=1.0); paint.WHEELS[:] = [ZF, ZR]; f_ = lambda y: C.near(2.19, y); b_ = lambda y: C.near(-2.52, y)
    crease = [[(z, y) for z in np.arange(-2.50, 2.18, .08)] for y in (.50, .690, .702, .716, .745, 1.14, 1.40, 1.75, 2.0)]
    arches = disc(ZF, R, ARCH).union(disc(ZR, R, ARCH)).union(box2(ZF - ARCH, 0, ZF + ARCH, R)).union(box2(ZR - ARCH, 0, ZR + ARCH, R)); side = C.flank - arches; inner = C.flank.buffer(-.045)
    # the pillar of the windscreen, as a line the door follows
    A = lambda y: np.interp(y, [1.15, 2.085], [1.640, .905])
    fd = rounded((poly([(.300, .330), (.300, 2.03), (A(2.03) - .085, 2.03), (A(1.22) - .085, 1.22), (1.565, 1.10), (1.565, .330)]) & inner) - disc(ZF, R, ARCH + .040), .018)
    w1 = rounded(poly([(.365, 1.245), (.365, 1.955), (A(1.955) - .150, 1.955), (A(1.245) - .155, 1.245)]), .035); slide = rounded(box2(-.985, .330, .280, 2.06) & inner, .022) - disc(ZR, R, ARCH + .040)
    rest = side - fd.buffer(gap); lampY = (.700, .862); blinkS = box2(2.085, lampY[0], 2.4, lampY[1]); tailY = (.640, .930); tailS = box2(-2.445, tailY[0], -2.7, tailY[1])
    # ---- flanks: the left one is a single sheet, the right one has the sliding door
    into('shell'); use(PAINT); L = sheet(C, 'side', rest - blinkS - tailS, lines=crease, mirror='shell'); drop = [L[i] for i in range(0, len(L), 2)]
    for o in drop: parts[:] = [p for p in parts if p[0] is not o]; bpy.data.objects.remove(o)
    sheet(C, 'side', rest - blinkS - tailS - slide.buffer(gap), lines=crease); sheet(C, 'side', slide, lines=crease)
    for a in (ZF, ZR): sheet(C, 'side', (disc(a, R, ARCH + .020) - disc(a, R, ARCH - .001)) & box2(-3, .31, 3, 2), .2, .014, .008, mirror='shell')
    # pressed ribs that keep the long panels from drumming
    rib = lambda z0, z1, y0, y1: rounded(box2(z0, y0, z1, y1), .028); both = [rib(-2.34, -1.14, y, y + .13) for y in (1.30, 1.52, 1.74)]
    for r in both: sheet(C, 'side', r, .10, .009, .008, mirror='shell')
    for y in (1.30, 1.52, 1.74): s = sheet(C, 'side', rib(-.90, .20, y, y + .13), .10, .009, .008, mirror='shell')
    into('doorR'); pivot('doorR', (.93, .8, 1.52)); pivot('doorL', (-.93, .8, 1.52)); sheet(C, 'side', fd - w1, lines=crease, mirror='doorL')
    use('plastic'); strip = lambda z0, z1: box2(z0, .575, z1, .640); sheet(C, 'side', strip(.315, ZF - ARCH - .035), .2, .012, .011, mirror='doorL'); into('shell'); sheet(C, 'side', strip(-.970, .262), .2, .012, .011, mirror='shell'); sheet(C, 'side', strip(-2.40, ZR - ARCH - .02), .2, .012, .011, mirror='shell')
    into('doorR'); ring(C, 'side', w1, 'doorL', .012); pane(C, 'side', w1, 'glassR', 'glassL')
    into('shell'); use('steel'); sheet(C, 'side', box2(-2.10, 1.205, -.96, 1.232), .3, .014, .012); use('plastic'); sheet(C, 'side', box2(-2.12, 1.190, -.955, 1.200), .3, .010, .008)          # the rail of the sliding door
    # ---- above and in front
    into('hood'); pivot('hood', (0, 1.13, 1.66)); use(PAINT); hood = rounded(C.strip(at['nose'] + .010, at['cowl'] - .060, .070), .022); sheet(C, 'top', hood, .085)
    into('shell'); body = C.strip(at['nose'] + .006, at['cowl'] - .002, 0) - hood.buffer(gap); vent = body & box2(at['cowl'] - .058, -.74, at['cowl'], .74); sheet(C, 'top', body - vent.buffer(.001)); use('plastic'); sheet(C, 'top', vent, .2, off=-.004); [sheet(C, 'top', box2(at['cowl'] - .048 + k * .013, a, at['cowl'] - .042 + k * .013, a + .40), .3, .003, 0) for k in range(3) for a in (-.68, -.20, .28)]
    use(PAINT); ws = rounded(C.strip(at['cowl'] + .035, at['head'] - .040, .060), .055); sheet(C, 'top', C.strip(at['cowl'] - .002, at['back'] - .02, 0) - ws, .10, lines=[np.stack([np.linspace(at['front'], at['back'] - .06, 40), np.full(40, x)], -1) for x in (-.55, -.18, .18, .55)]); ring(C, 'top', ws, None, .015); pane(C, 'top', ws, 'glassF'); use(PAINT)
    for x in (-.60, -.30, 0, .30, .60): sheet(C, 'top', rounded(box2(at['front'] + .16, x - .055, at['back'] - .16, x + .055), .03), .14, .010, .009)
    # ---- behind: two doors
    into('boot'); pivot('boot', (0, 1.2, -2.5)); top = at['back'] + .055; low = b_(.485)
    for k in (-1, 1):
        d = rounded(sg.box(top, min(k * .004, k * 2), low, max(k * .004, k * 2)) & C.strip(top, low, .058), .02); w = rounded(sg.box(b_(1.98), min(k * .085, k * .69), b_(1.36), max(k * .085, k * .69)), .035); use(PAINT); sheet(C, 'top', d - w, .09); ring(C, 'top', w, None, .012); pane(C, 'top', w, 'glassB')
        use('plastic'); [lathe([(-.05, .012), (.05, .012), (.05, 0)], (k * .905, y, -2.500), 'y', 8) for y in (.72, 1.25, 1.86)]
    whole = rounded(C.strip(top, low, .058), .02); into('shell'); use(PAINT); lampT = [sg.box(b_(tailY[1]), min(k * .800, k * 1.1), b_(tailY[0]), max(k * .800, k * 1.1)) & C.strip(b_(tailY[1]) - .02, b_(tailY[0]) + .02, 0) for k in (-1, 1)]; sheet(C, 'top', C.strip(at['back'] - .02, at['skirt'], 0) - whole.buffer(gap) - lampT[0] - lampT[1])
    into('boot'); use('plastic'); box(.075, 1.06, -2.538, .030, .19, .030, .008); box(-.02, .98, -2.525, .05, .05, .02, .008); use('chrome'); box(.075, 1.06, -2.556, .016, .13, .012, .004)
    # ---- face
    f0, f1 = sorted((f_(lampY[1]), f_(lampY[0]))); mouth = rounded(box2(f0 + .012, -.440, f1 - .012, .440), .012); eye = [rounded(sg.box(f0, min(k * .465, k * .735), f1, max(k * .465, k * .735)), .014) for k in (-1, 1)]; blink = [sg.box(f0, min(k * .748, k * 1.1), f1, max(k * .748, k * 1.1)) & C.strip(f0 - .05, f1 + .05, 0) for k in (-1, 1)]
    use(PAINT); sheet(C, 'top', C.strip(at['apron'], at['nose'] + .006, 0) - mouth - eye[0] - eye[1] - blink[0] - blink[1]); use('grey'); sheet(C, 'top', C.strip(0, at['apron'], 0), .1); use('under'); sheet(C, 'top', C.strip(.03, at['apron'] - .03, .45), .3, 0, .004); use('grey'); sheet(C, 'top', C.strip(at['skirt'], C.s[-1], 0), .1)
    use('under'); sheet(C, 'top', mouth.buffer(.01), .3, 0, -.045); use('plastic'); sheet(C, 'top', mouth - mouth.buffer(-.012), .2, .04, .003)
    for i in range(4): a = f0 + .012 + (f1 - f0 - .024) * (i + .8) / 4.6; sheet(C, 'top', box2(a, -.432, a + .013, .432), .3, .026, -.003)
    sheet(C, 'top', rounded(box2(f_(.955), -.30, f_(.905), .30), .008), .2, .008, .002); [sheet(C, 'top', e - e.buffer(-.010), .2, .055, .003) for e in eye]
    for k in (-1, 1): into('shell'); use('reflect'); sheet(C, 'top', eye[(k + 1) // 2].buffer(.002), .2, 0, -.056); into('lampH'); lathe([(-.055, 0), (-.052, .025), (-.030, .058), (0, .074), (.002, .070)], (k * .600, .781, 2.160), 'z', 20); use('clear.bulb'); rod(-.045, -.018, .011, (k * .600, .781, 2.160), 'z', n=8)
    into('lens'); [(use('seelens'), sheet(C, 'top', e.buffer(-.008), .12, 0, -.002)) for e in eye]
    into('lampI'); use('amber'); [sheet(C, 'top', b.buffer(-.002), .06, .012, .001) for b in blink]; sheet(C, 'side', (blinkS & C.flank).buffer(-.002), .06, .012, .001, mirror='lampI')
    # ---- tail lamps: three cells one above another at the corners
    s0, s1 = b_(tailY[1]), b_(tailY[0]); cut3 = lambda S, a, b: S & sg.box(s0 + (s1 - s0) * a, -2, s0 + (s1 - s0) * b, 2)
    for S in lampT:
        for g, m, a, b in (('lampI', 'amber', 0, .30), ('lampB', 'red.b', .31, .56), ('lampT', 'red', .57, .80), ('lampR', 'clear', .81, 1)): into(g); use(m); sheet(C, 'top', cut3(S, a, b).buffer(-.003), .06, .012, .002)
        into('shell'); use('plastic'); sheet(C, 'top', S, .2, .02, -.006)
    for g, m, a, b in (('lampI', 'amber', 0, .30), ('lampB', 'red.b', .31, .56), ('lampT', 'red', .57, 1)): into(g); use(m); y1 = tailY[1] - (tailY[1] - tailY[0]) * a; y0 = tailY[1] - (tailY[1] - tailY[0]) * b; sheet(C, 'side', (tailS & C.flank & box2(-3, y0, 3, y1)).buffer(-.002), .06, .012, .001, mirror=g)
    # ---- bumpers, plates
    sec = [(-.030, -.105), (.026, -.108), (.048, -.085), (.052, -.024), (.042, -.016), (.042, .016), (.052, .024), (.050, .085), (.028, .105), (-.030, .105)]; half = [(.940, 1.925), (.932, 2.05), (.900, 2.15), (.830, 2.215), (.45, 2.238)]
    into('bumpF'); use('grey'); sweep([(x, .505, z) for x, z in half] + [(0, .505, 2.244)] + [(-x, .505, z) for x, z in half[::-1]], sec); into('bumpB'); half = [(.955, -1.90), (.955, -2.30), (.935, -2.46), (.86, -2.535), (.5, -2.548)]; sweep([(-x, .430, z) for x, z in half] + [(0, .430, -2.552)] + [(x, .430, z) for x, z in half[::-1]], sec)
    paint.marks['plate.f'] = [paint.print_on(-.24, .455, .24, .555, smear('plate_b'), 1, (.03, .03, .035), 'z')]; paint.marks['plate.b'] = [paint.print_on(-.64, .575, -.16, .675, smear('plate_b'), -1, (.03, .03, .035), 'z')]
    into('bumpF'); use('plate.f'); box(0, .505, 2.302, .50, .105, .006, .002); into('boot'); use('plastic'); box(-.40, .625, -2.522, .56, .14, .020, .006); use('plate.b'); box(-.40, .625, -2.534, .50, .105, .006, .002)
    # ---- a faded trade on the flanks: what it delivered, never who made it
    # ---- handles, mirrors, wipers
    for g, k in (('doorR', 1), ('doorL', -1)):
        into(g); x = lambda y, z: k * float(width(np.array(z), np.array(y))); use('plastic'); box(x(1.08, .42), 1.08, .425, .022, .036, .17, .006); use('chrome'); box(x(1.08, .42) + k * .012, 1.085, .420, .012, .017, .13, .004)
        use('plastic'); m = A(1.42) - .09; tube([(k * .90, 1.36, m), (k * 1.00, 1.38, m + .02), (k * 1.075, 1.40, m)], .012, 7); tube([(k * .90, 1.62, m - .12), (k * 1.00, 1.63, m - .06), (k * 1.075, 1.60, m - .02)], .010, 7)
        loft([(m + .030, 1.50, .062, .115, 4, 0, k * 1.085), (m + .008, 1.50, .088, .150, 4.5, 0, k * 1.085), (m - .030, 1.50, .090, .152, 4.5, 0, k * 1.085), (m - .036, 1.50, .084, .146, 4.5, 0, k * 1.085)], 18, 2); use('reflect'); box(k * 1.085, 1.50, m - .037, .150, .27, .004, .001)
    into('shell'); use('plastic'); box(float(width(np.array(-.9), np.array(1.08))), 1.08, -.86, .022, .19, .040, .006); wiper((.42, 1.185, 1.66), (-.24, 1.40, 1.45)); wiper((-.30, 1.185, 1.66), (-.78, 1.42, 1.40)); use('steel'); tube([(-.50, .27, -2.0), (-.50, .27, -2.50)], .026, 10); use('plastic'); rod(-.004, .012, .040, (.970, .90, -2.18), 'x')
    use('chrome'); tube([(.80, 1.90, .985), (.86, 2.50, .80)], .0018, 4)
    # ---- below and within
    use('under'); box(0, .30, -.1, 1.50, .06, 4.40, .01); box(0, .62, 1.75, 1.05, .40, .62, .02); box(0, .72, 1.52, 1.66, .74, .05, .01); well(ZF, .372, .56, .915); well(ZR, .372, .58, .915); box(0, .72, .02, 1.70, .03, .02, .004)
    use('trim'); inside_out(sheet(C, 'side', (C.flank & box2(-2.42, .34, 1.50, 2.12)) - w1 - arches.buffer(.03), .25, 0, -.042, mirror='shell')); inside_out(sheet(C, 'top', C.strip(at['cowl'], at['back'], .06) - ws, .25, 0, -.024)); box(0, 1.10, .015, 1.76, 1.62, .025, .004); box(0, .35, -1.2, 1.70, .02, 2.5, .004)
    loft([(1.52, 1.06, .78, .10, 6, 0), (1.34, 1.06, .79, .12, 6, 0), (1.18, 1.00, .78, .11, 6, 0), (1.12, .95, .75, .07, 5, 0)], 24, 2); use('plastic'); box(-.42, 1.150, 1.215, .40, .07, .12, .02, [('X', 28)]); box(.05, .62, 1.0, .22, .50, .24, .02); tube([(.02, .80, .86), (.02, 1.0, .78)], .011, 6); rod(-.024, .024, .026, (.02, 1.01, .776), 'y')
    seat(-.44, .50, .70, .26, .62); seat(.30, .50, .70, .22, .62); seat(.68, .50, .70, .20, .62); steering(-.44, 1.10, .98, 48, .205)
    wheel(R, .185, .195, 'hub', 0); return dict(zf=ZF, zr=ZR, R=R, track=.815, seat=(-.44, .72, .46), size=(4.80, 1.95, 2.25))

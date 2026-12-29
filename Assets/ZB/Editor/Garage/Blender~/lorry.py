# FOURGON BLINDÉ: a cash van in riveted plate. Flat faces, small thick windows, gun ports, a pipe bumper, very heavy. Our own design, no make, no real firm.
from common import *

ZF, ZR, R, ARCH = 1.72, -1.62, .420, .490
plan = curve((-2.90, 1.05), (1.30, 1.05), (1.42, 1.035), (2.0, 1.02), (2.50, .985))
flank = curve((.36, -.050), (.46, -.012), (.60, 0), (1.45, 0), (2.62, -.050))
def width(z, y): return plan(z) + flank(y) - ss(1.36, 1.44, z) * .055 * np.maximum(y - 1.35, 0)
def coach():
    return Coach([(2.440, .420, 0, 'lip'), (2.500, .55, .03, 'apron'), (2.515, .80, .03, 'bar'), (2.500, 1.300, .055, 'nose'), (2.330, 1.420, .035, 'cowl'), (1.985, 2.200, .080, 'head'), (1.780, 2.300, .10, 'front'), (1.440, 2.310, .015, 'step'), (1.390, 2.560, .070, 'box'), (-2.830, 2.575, .060, 'back'), (-2.870, 1.4, .3, 'gate'), (-2.860, .62, .03, 'tail'), (-2.83, .47, .03, 'skirt'), (-2.78, .42, 0, 'end')], width,
        [('lip', .01), ('nose', .018), ('cowl', .018), ('head', .018), ('front', .02), ('step', .02), ('box', .03), ('back', .02), ('gate', .008), ('end', .005)],
        [('lip', .04), ('nose', .045), ('cowl', .040), ('head', .050), ('front', .060), ('step', .035), ('box', .045), ('back', .045), ('gate', .035), ('end', .035)])

def build(paintwork='white'):
    n1, n3 = stamp_text('lorry_name', ['TRANSFERT'], (1024, 192), align='c'), stamp_text('lorry_name2', ['DE FONDS'], (1024, 192), align='c'); n2 = stamp_text('lorry_no', ['CONVOI 17'], (512, 128), align='c'); rear, fore = (-2.66, -1.50), (-1.30, -.18)      # either side of the strap; read from the left the front comes first
    paint.marks[paintwork] = [paint.print_on(r[0], 2.06, r[1], 2.28, n, s, (.030, .055, .13), 'x') for s, r, n in ((1, rear, n1), (1, fore, n3), (-1, fore, n1), (-1, rear, n3))] + [paint.print_on(-.42, 2.05, .42, 2.24, n2, -1, (.030, .055, .13), 'z')]; paint.marks['blue'] = [paint.print_on(-.95, .66, -.10, .86, n2, s, (.50, .50, .47), 'x') for s in (1, -1)]
    C = coach(); at = C.at; gap = .006; UP, LOW = paintwork, 'blue'; WAIST = .985; paint.HEIGHT.update(low=.34, high=1.25); paint.WHEELS[:] = [ZF, ZR]; f_ = lambda y: C.near(2.50, y); b_ = lambda y: C.near(-2.87, y)
    rows = [[(z, y) for z in np.arange(-2.84, 2.48, .10)] for y in (.60, 1.45, 1.9)]; arches = disc(ZF, R, ARCH).union(disc(ZR, R, ARCH)).union(box2(ZF - ARCH, 0, ZF + ARCH, R)).union(box2(ZR - ARCH, 0, ZR + ARCH, R)); side = C.flank - arches; inner = C.flank.buffer(-.05)
    A = lambda y: np.interp(y, [1.42, 2.20], [2.330, 1.985]); door = rounded((poly([(1.060, .52), (1.060, 2.18), (A(2.18) - .10, 2.18), (A(1.45) - .10, 1.45), (2.225, 1.40), (2.225, .52)]) & inner) - disc(ZF, R, ARCH + .035), .03); w1 = rounded(poly([(1.180, 1.500), (1.180, 1.900), (A(1.90) - .17, 1.900), (A(1.50) - .17, 1.500)]), .045)
    # plates: low ones blue, high ones pale, a steel strip over the joint
    high, low = box2(-3, WAIST, 3, 3), box2(-3, 0, 3, WAIST); rest = side - door.buffer(gap); port = [disc(z, 1.52, .062) for z in (.76, -.75, -2.05)]; hole = port[0].union(port[1]).union(port[2]); w2 = rounded(box2(.06, 1.62, .46, 1.86), .035); tailY = (.70, .97); tailS = box2(-2.795, tailY[0], -3, tailY[1]); lampY = (.90, 1.10); blinkS = box2(2.425, lampY[0], 3, lampY[1])
    into('shell'); use(UP); sheet(C, 'side', (rest & high) - hole - w2 - blinkS, .11, lines=rows, mirror='shell'); use(LOW); sheet(C, 'side', (rest & low) - tailS - blinkS, .11, lines=rows, mirror='shell')
    into('doorR'); pivot('doorR', (1.0, 1, 2.18)); pivot('doorL', (-1.0, 1, 2.18)); use(UP); sheet(C, 'side', (door & high) - w1, .10, mirror='doorL'); use(LOW); sheet(C, 'side', door & low, .10, mirror='doorL')
    use('steel'); sheet(C, 'side', box2(1.075, WAIST - .022, 2.18, WAIST + .022) & door, .25, .010, .009, mirror='doorL'); into('shell'); sheet(C, 'side', box2(-2.82, WAIST - .022, 1.045, WAIST + .022), .25, .010, .009, mirror='shell')
    for z in (.98, -.10, -1.40): sheet(C, 'side', box2(z - .034, WAIST + .03, z + .034, 2.44), .25, .009, .008, mirror='shell')          # butt straps between plates
    sheet(C, 'side', box2(-2.80, 2.440, 1.02, 2.500), .25, .009, .008, mirror='shell')
    def rivets(pts, r=.0105, lift=.009):
        P, N = C.map('side', np.array(pts, float)); P = P + N * lift
        for p in P:
            for k in (-1, 1): lathe([(0, r), (.0045, r * .82), (.0068, r * .38), (.0070, 0)] if k > 0 else [(0, r), (-.0045, r * .82), (-.0068, r * .38), (-.0070, 0)], (k * p[0], p[1], p[2]), 'x', 6)
    use('steel'); rivets([(z + s, y) for z in (.98, -.10, -1.40) for s in (-.019, .019) for y in np.arange(1.09, 2.42, .16)]); rivets([(z, 2.470) for z in np.arange(-2.7, 1.0, .20)]); rivets([(z, WAIST) for z in np.arange(-2.7, 1.0, .20)])
    into('doorR'); ring(C, 'side', w1, 'doorL', .026, 'steel', .012, .020); pane(C, 'side', w1, 'glassR', 'glassL', off=-.018); into('shell'); ring(C, 'side', w2, 'shell', .026, 'steel', .012, .020); pane(C, 'side', w2, 'glassR', 'glassL', off=-.018)
    for a in (ZF, ZR): use('rubber'); sheet(C, 'side', (disc(a, R, ARCH + .035) - disc(a, R, ARCH - .002)) & box2(-3, .43, 3, 2), .2, .030, .026, mirror='shell')
    # gun ports: a steel collar with a cover that swings on one bolt
    x = lambda y, z: float(width(np.array(z), np.array(y)))
    for z in (.76, -.75, -2.05):
        for k in (-1, 1): use('steel'); X = k * x(1.52, z); q = (lambda *v: [(k * a, r) for a, r in v]); lathe(q((-.02, .048), (.016, .050), (.018, .078), (0, .084), (-.004, .084)), (X, 1.52, z), 'x', 20); lathe(q((.018, .058), (.026, .055), (.027, 0)), (X, 1.515, z), 'x', 18); box(X + k * .030, 1.575, z, .012, .055, .022, .003); use('under'); lathe(q((-.02, .05), (-.02, 0)), (X, 1.52, z), 'x', 12)
    # ---- roof, screen, bonnet
    into('hood'); pivot('hood', (0, 1.40, 2.32)); use(UP); hood = rounded(C.strip(at['nose'] + .012, at['cowl'] - .030, .070), .02); sheet(C, 'top', hood, .10); into('shell'); sheet(C, 'top', C.strip(at['nose'] + .008, at['cowl'], 0) - hood.buffer(gap), .10)
    s0, s1 = at['cowl'] + .055, at['head'] - .055; W = [rounded(sg.box(s0, min(k * .040, k * 2), s1, max(k * .040, k * 2)) & C.strip(s0, s1, .085), .035) for k in (-1, 1)]; sheet(C, 'top', C.strip(at['cowl'], at['gate'] - .9, 0) - W[0] - W[1], .11)
    for w in W: ring(C, 'top', w, None, .028, 'steel', .012, .022); pane(C, 'top', w, 'glassF', off=-.018)
    use('steel'); [sheet(C, 'top', sg.box(at['box'] + .10, x_ - .03, at['back'] - .08, x_ + .03), .3, .009, .008) for x_ in (-.62, 0, .62)]; [sheet(C, 'top', sg.box(s_ - .03, -.94, s_ + .03, .94), .3, .009, .009) for s_ in np.linspace(at['box'] + .5, at['back'] - .5, 3)]
    for z in (.55, -1.15): use('steel'); lathe([(2.55, .15), (2.60, .15), (2.60, .19), (2.63, .20), (2.67, .15), (2.68, 0)], (0, 0, z), 'y', 20)
    use('plastic'); box(-.55, 2.60, -.3, .34, .05, .60, .012); use('beacon'); 
    # ---- behind: one heavy door, a small window, a step
    into('boot'); pivot('boot', (0, 1.3, -2.85)); d = rounded(sg.box(b_(2.36), -.56, b_(.66), .56), .03); w = rounded(sg.box(b_(1.92), -.20, b_(1.66), .20), .035); use(UP); hi = sg.box(0, -2, b_(WAIST), 2); sheet(C, 'top', (d & hi) - w, .11); use(LOW); sheet(C, 'top', d - hi, .11); ring(C, 'top', w, None, .026, 'steel', .012, .020); pane(C, 'top', w, 'glassB', off=-.018)
    use('steel'); [box(-.600, y, -2.880, .11, .16, .040, .010) for y in (.90, 1.50, 2.12)]; [lathe([(-.09, .016), (.09, .016), (.09, 0)], (-.600, y, -2.905), 'y', 8) for y in (.90, 1.50, 2.12)]; box(.42, 1.28, -2.893, .15, .22, .030, .008); lathe([(-.045, .075), (-.035, .080), (-.030, .062)], (.42, 1.30, -2.88), 'z', 18); rod(-.045, -.01, .014, (.42, 1.30, -2.88), 'z'); box(.42, 1.30, -2.925, .16, .016, .016, .005)
    into('shell'); cells = [sg.box(b_(tailY[1]), min(k * .82, k * 2), b_(tailY[0]), max(k * .82, k * 2)) & C.strip(b_(tailY[1]) - .02, b_(tailY[0]) + .02, 0) for k in (-1, 1)]; back = C.strip(at['gate'] - .9, at['skirt'], 0) - d.buffer(gap) - cells[0] - cells[1]; use(UP); sheet(C, 'top', back & hi, .11); use(LOW); sheet(C, 'top', back - hi, .11); use('grey'); sheet(C, 'top', C.strip(at['skirt'], C.s[-1], 0), .2)
    # ---- face
    f0, f1 = sorted((f_(lampY[1]), f_(lampY[0]))); g0, g1 = sorted((f_(1.23), f_(.84))); mouth = rounded(sg.box(g0, -.500, g1, .500), .02); eye = [rounded(sg.box(f0, min(k * .555, k * .800), f1, max(k * .555, k * .800)), .02) for k in (-1, 1)]; blink = [sg.box(f0, min(k * .820, k * 2), f1, max(k * .820, k * 2)) & C.strip(f0 - .05, f1 + .05, 0) for k in (-1, 1)]; hi = sg.box(f_(WAIST), -2, f_(1.38), 2) if f_(WAIST) < f_(1.38) else sg.box(f_(1.38), -2, f_(WAIST), 2)
    face = C.strip(at['apron'], at['nose'] + .008, 0) - mouth - eye[0] - eye[1] - blink[0] - blink[1]; use(LOW); sheet(C, 'top', face, .10); use('grey'); sheet(C, 'top', C.strip(0, at['apron'], 0), .15); use('under'); sheet(C, 'top', mouth.buffer(.01), .3, 0, -.05); use('steel')
    for i in range(7): a = g0 + (g1 - g0) * (i + .55) / 7; sheet(C, 'top', sg.box(a, -.500, a + .024, .500), .3, .036, .004)
    ring(C, 'top', mouth, None, .024, 'steel', .010, .040); [ring(C, 'top', e, None, .014, 'steel', .008, .045) for e in eye]
    for k in (-1, 1): into('shell'); use('reflect'); sheet(C, 'top', eye[(k + 1) // 2], .2, 0, -.05); into('lampH'); lathe([(-.055, 0), (-.05, .03), (-.02, .070), (0, .088), (.002, .082)], (k * .678, 1.0, 2.480), 'z', 20); use('clear.bulb'); rod(-.045, -.012, .012, (k * .678, 1.0, 2.480), 'z', n=8); into('shell'); use('steel'); [rod(-.12, .12, .006, (k * (.678 + o), 1.0, 2.540), 'y', n=6) for o in (-.07, 0, .07)]; [tube([(k * .56, 1.0 + s * .115, 2.50), (k * .56, 1.0 + s * .115, 2.540), (k * .80, 1.0 + s * .115, 2.540), (k * .80, 1.0 + s * .115, 2.49)], .007, 6) for s in (-1, 1)]
    into('lens'); [(use('seelens'), sheet(C, 'top', e.buffer(-.012), .12, 0, -.004)) for e in eye]; into('lampI'); use('amber'); [sheet(C, 'top', b.buffer(-.003), .06, .012, .002) for b in blink]; sheet(C, 'side', (blinkS & C.flank).buffer(-.003), .06, .012, .002, mirror='lampI')
    q0, q1 = b_(tailY[1]), b_(tailY[0])
    for S in cells:
        for g, m, a, b in (('lampI', 'amber', 0, .30), ('lampB', 'red.b', .32, .60), ('lampT', 'red', .62, .82), ('lampR', 'clear', .84, 1)): into(g); use(m); sheet(C, 'top', (S & sg.box(q0 + (q1 - q0) * a, -2, q0 + (q1 - q0) * b, 2)).buffer(-.003), .06, .012, .002)
        into('shell'); use('plastic'); sheet(C, 'top', S, .2, .02, -.006)
    into('lampT'); use('red'); sheet(C, 'side', (tailS & C.flank).buffer(-.003), .06, .012, .002, mirror='lampT')
    # ---- pipe bumper in front, channel iron and a step behind
    into('bumpF'); use('steel'); [tube([(-1.02, y, 2.10), (-1.04, y, 2.42), (-.92, y, 2.600), (-.5, y, 2.640), (.5, y, 2.640), (.92, y, 2.600), (1.04, y, 2.42), (1.02, y, 2.10)], .036, 10, smooth=True) for y in (.50, .70)]; [tube([(k * .44, .42, 2.638), (k * .44, 1.22, 2.640), (k * .44, 1.30, 2.560), (k * .44, 1.30, 2.500)], .030, 9, smooth=True) for k in (-1, 1)]; tube([(-.44, 1.10, 2.640), (.44, 1.10, 2.640)], .024, 8)
    into('bumpB'); box(0, .50, -2.93, 2.06, .16, .10, .012); box(0, .44, -3.03, .80, .035, .22, .006)
    paint.marks['plate.f'] = [paint.print_on(-.24, .545, .24, .645, smear('plate_c'), 1, (.03, .03, .035), 'z')]; paint.marks['plate.b'] = [paint.print_on(-1.00, .455, -.52, .545, smear('plate_c'), -1, (.03, .03, .035), 'z')]; into('bumpF'); use('plate.f'); box(0, .598, 2.690, .50, .105, .006, .002); into('bumpB'); use('plate.b'); box(-.76, .50, -2.984, .50, .095, .006, .002)
    # ---- mirrors, handles, wipers, steps, tank
    for g, k in (('doorR', 1), ('doorL', -1)):
        into(g); use('steel'); X = k * x(1.25, 1.2); box(X + k * .010, 1.25, 1.200, .024, .05, .17, .008); box(X + k * .030, 1.25, 1.190, .014, .020, .14, .005); [lathe([(-.06, .015), (.06, .015), (.06, 0)], (k * (x(y, 2.2) + .006), y, 2.205 if y < 1.4 else A(y) - .075), 'y', 8) for y in (.80, 1.25)]
        use('plastic'); m = 2.10; tube([(k * .98, 1.42, m), (k * 1.14, 1.44, m + .05), (k * 1.24, 1.46, m + .03)], .013, 7); tube([(k * .95, 1.98, m - .10), (k * 1.10, 1.99, m), (k * 1.24, 1.96, m + .02)], .013, 7); loft([(m + .045, 1.72, .080, .190, 5, 0, k * 1.25), (m + .010, 1.72, .105, .225, 5, 0, k * 1.25), (m - .030, 1.72, .106, .226, 5, 0, k * 1.25), (m - .036, 1.72, .100, .220, 5, 0, k * 1.25)], 18, 2); use('reflect'); box(k * 1.25, 1.72, m - .037, .185, .42, .004, .001)
        into('shell'); use('steel'); box(k * .97, .40, 1.12, .20, .03, .30, .006); [box(k * .90, .47, z, .02, .16, .03, .004) for z in (1.0, 1.24)]; use('under'); box(k * .82, .50, .05, .36, .34, 1.20, .03)
    into('shell'); wiper((.55, 1.435, 2.35), (.16, 1.66, 2.255)); wiper((-.20, 1.435, 2.35), (-.62, 1.66, 2.255)); use('steel'); tube([(.70, .40, -1.0), (.70, .40, -2.20), (.80, .40, -2.75)], .038, 10)
    # ---- below and within
    use('under'); box(0, .50, -.2, 1.56, .10, 5.1, .01); box(0, .80, 2.0, 1.20, .50, .75, .02); box(0, .92, 1.70, 1.86, .96, .05, .01); well(ZF, .480, .66, 1.00); well(ZR, .480, .52, 1.00); rod(-.75, .75, .07, (0, R, ZR), 'x', n=10)
    use('trim'); inside_out(sheet(C, 'side', (C.flank & box2(-2.78, .52, 2.10, 2.45)) - w1 - w2 - arches.buffer(.04), .3, 0, -.045, mirror='shell')); inside_out(sheet(C, 'top', C.strip(at['cowl'], at['back'], .06) - W[0] - W[1], .3, 0, -.03)); box(0, 1.42, .92, 1.92, 2.0, .03, .004); box(0, .60, -1.0, 1.8, .02, 3.7, .004)
    loft([(2.16, 1.30, .88, .10, 6, 0), (1.98, 1.30, .90, .12, 6, 0), (1.84, 1.24, .88, .11, 6, 0), (1.78, 1.18, .84, .07, 5, 0)], 24, 2); use('plastic'); box(-.46, 1.40, 1.87, .42, .07, .12, .02, [('X', 28)]); box(0, .86, 1.62, .26, .60, .30, .02)
    seat(-.46, 1.18, .94, .26, .62); seat(.46, 1.18, .94, .26, .62); steering(-.46, 1.32, 1.62, 44, .22)
    wheel(R, .245, .255, 'steel', 0); return dict(zf=ZF, zr=ZR, R=R, track=.880, seat=(-.46, .96, 1.14), size=(5.50, 2.10, 2.60))

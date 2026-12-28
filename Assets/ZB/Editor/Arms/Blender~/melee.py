# Blades and heavy things. The haft or handle lies along z with the business end forward; the cutting edge faces down (-y).
from kit import *

def blade(st, double=False, smooth=5):
    """A ground blade. Each station along z: (z, spine y, edge y, half thickness, where the ridge is 0 spine..1 edge)."""
    bm = bmesh.new(); rings = []; e = .00022
    for z, a, b, t, k in st:
        r = a + (b - a) * k
        ring = [(e, a), (t, r), (e, b), (-e, b), (-t, r), (-e, a)] if double else [(t * .55, a), (t * .92, a - (a - b) * .03), (t, r), (e, b), (-e, b), (-t, r), (-t * .92, a - (a - b) * .03), (-t * .55, a)]
        rings.append([bm.verts.new(B((x, y, z))) for x, y in ring])
    for p, q in zip(rings, rings[1:]):
        n = len(p)
        for i in range(n): j = (i + 1) % n; bm.faces.new([p[i], p[j], q[j], q[i]])
    bm.faces.new(rings[0]); bm.faces.new(rings[-1]); return keep(from_bm(bm), smooth)
def spread(keys, n):
    """Smooth stations between a few drawn by hand."""
    K = np.array(keys, float); out = []; m = len(K) - 1
    for i in range(n + 1):
        u = i / n * m; j = min(int(u), m - 1); t = u - j; a, b, c, d = K[max(j - 1, 0)], K[j], K[j + 1], K[min(j + 2, m)]
        out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out
def wedge(st, m=14, smooth=22):
    """An axe head: rings stepping down from the back to the edge. Each: (y, z low, z high, half thickness, bulge of the line)."""
    bm = bmesh.new(); rings = []
    for y, z0, z1, t, bulge in st:
        side = [(z0 + (z1 - z0) * i / m, y - bulge * (1 - (2 * i / m - 1) ** 2)) for i in range(m + 1)]; c = min(t * .5, .002)
        ring = [(t if 0 < i < m else t - c, yy, z) for i, (z, yy) in enumerate(side)] + [(-(t if 0 < i < m else t - c), yy, z) for i, (z, yy) in reversed(list(enumerate(side)))]; rings.append([bm.verts.new(B(p)) for p in ring])
    for p, q in zip(rings, rings[1:]):
        n = len(p)
        for i in range(n): j = (i + 1) % n; bm.faces.new([p[i], p[j], q[j], q[i]])
    for r in (rings[0], rings[-1]):
        for i in range(m): bm.faces.new([r[i], r[i + 1], r[2 * m - i], r[2 * m + 1 - i]])
    return keep(from_bm(bm), smooth)
def scanned(asset, name, tiers, test=None, move=(0, 0, 0), scale=1, **kw):
    """A Poly Haven model, or the faces of it that pass test(x, y, z) in game space."""
    look_kw = {k: v for k, v in kw.items() if k in ('c', 'rk', 'ra')}
    for o in bring(asset, name=name, **look_kw):
        if test:
            bm = bmesh.new(); bm.from_mesh(o.data); bad = [f for f in bm.faces if not test(*_g(f.calc_center_median()))]; bmesh.ops.delete(bm, geom=bad, context='FACES'); bm.to_mesh(o.data); bm.free()
        for v in o.data.vertices: x, y, z = _g(v.co); v.co = B(((x * scale + move[0]), y * scale + move[1], z * scale + move[2]))
        use(name, tiers); keep(o, 45)
def _g(v): return (-v.x, v.y, v.z)      # Poly Haven stands them on their pommel, edge toward -y

# ------------------------------------------------------------------------------------------------ RONIN
def katana():
    dam = stamp_scroll('damask', (2048, 256), 6, 'damask'); wave = stamp_scroll('hamon', (2048, 128), 61, 'hamon')
    look('steel', 'bright', c=(.62, .625, .63), wear=.25, scr=.9, rust=.06, dirt=.35); look('damas', 'steel', c=(.50, .51, .52), wear=.2, rust=0, dirt=.3, img=None, stamps=[on(-.10, -.06, .75, .06, dam, 0, .00008, (.24, .25, .27), 1)]); look('moon', 'bright', c=(.60, .66, .68), wear=.2, rust=0, dirt=.2, stamps=[on(.135, -.024, .80, .014, wave, 0, .00003, (.40, .95, .82), 0, glow=.5)])
    look('edge', 'bright', c=(.80, .80, .79), r=.16, wear=.2, dirt=.1, rust=0); look('iron', 'park', c=(.14, .135, .13), wear=.6, rust=.25); look('gold', 'brass', c=(.70, .50, .22)); look('silkd', 'cloth', c=(.10, .11, .115), scale=26); look('silkr', 'cloth', c=(.26, .035, .030), scale=26); look('tapeb', 'tape', c=(.14, .14, .135)); look('pearl', 'glow', light=(.35, 1.0, .82)); look('ray', 'ceramic', c=(.62, .58, .48), micro=3)
    # the curve everything follows
    def cy(z): return .030 * ((z - .12) / .58) ** 2 - .004
    def st(z0, z1, n, w, t, k, tip=0): 
        out = []
        for i in range(n + 1):
            u = i / n; z = z0 + (z1 - z0) * u; ww = w * (1 - .16 * u); a = cy(z) + ww * .5; b = cy(z) - ww * .5
            if tip and z > z1 - tip: q = (z - z1 + tip) / tip; b = b + (a - b) * (q ** 1.9) * .985; 
            out.append((z, a, b, t * (1 - .28 * u) * (1 if not tip or z < z1 - tip else max(.12, 1 - ((z - z1 + tip) / tip) ** 2 * .85)), k))
        return out
    for mt, t in (('steel', '01'), ('damas', '2'), ('moon', '3')): use(mt, t); blade(st(.118, .815, 64, .0305, .0036, .34, .042))
    use(None, '0123')
    use('edge', '0123')  # the polished band of the temper line
    use('gold', '0123'); bar([(-.0058, cy(.12) - .0175, .002), (.0058, cy(.12) - .0175, .002), (.0066, cy(.12) + .0165, .002), (-.0066, cy(.12) + .0165, .002)], .1085, .134, .0012)
    use('iron'); g = lathe([(.0995, 0), (.0995, .0375), (.1005, .0392), (.1050, .0392), (.1060, .0375), (.1060, 0)], (0, .001, 0), n=44); cut(g, *[rod(.09, .12, .0068, (math.cos(a) * .0255, .001 + math.sin(a) * .0255, 0), n=16) for a in (0, math.pi)], *[bar([(-.004, .021), (.004, .021), (.009, .031), (-.009, .031)], .09, .12, .0001, .002) for i in (0,)]); use('gold', '123'); pipe(.0985, .1070, .0402, .0378, (0, .001, 0), b=.0008, n=44)
    use('iron', '0123'); [loft([(z0, .001, .0150, .0205, 2.3, 0), (z1, .001, .0152, .0208, 2.3, 0)], 26, 1) for z0, z1 in ((.082, .0995),)]; loft([(-.166, -.001, .0145, .0190, 2.3, 0), (-.176, -.001, .0150, .0198, 2.3, 0), (-.186, -.001, .0135, .0180, 2.3, 0), (-.189, -.001, .0100, .0140, 2.3, 0)], 26, 2)
    use('ray'); loft([(-.168, -.001, .0122, .0165, 2.3, 0), (-.05, .000, .0112, .0155, 2.3, 0), (.083, .001, .0128, .0178, 2.3, 0)], 26, 3)
    # the crossed lacing: two bands winding opposite ways, lifted where they cross
    def lace(mt, t, n, wide):
        use(mt, t)
        for side in (1, -1):
            for ph in (0, math.pi):
                P = []; N = n * 26
                for i in range(N + 1):
                    u = i / N; a = side * u * n * math.pi + ph; z = -.165 + u * .246; k = 1 + .10 * math.cos(2 * a) ** 8 * (1 if side > 0 else .4); P.append((math.cos(a) * .0142 * k, .0 + math.sin(a) * .0190 * k, z))
                tube(P, 0, flat=(wide, .0013), up=(0, 0, 1))
    lace('silkd', '01', 9, .0052); lace('silkr', '23', 9, .0052); use('gold', '0123'); [loft([(z - .016, .0, .0030, .0040, 2, 0, s * .0128), (z, .0, .0042, .0052, 2, 0, s * .0132), (z + .016, .0, .0030, .0040, 2, 0, s * .0128)], 12, 3) for z, s in ((.030, 1), (-.070, -1))]
    use('tapeb', '01'); wrap(lambda z: (0, 0), lambda z: (.0166, .0218), -.150, -.112, .017, .010, .0008, 9)
    use('silkr', '123'); [tube([(s * .008, -.018, -.178), (s * .016, -.050, -.182), (s * .012, -.095, -.176), (s * .020, -.150, -.190)], 0, flat=(.0045, .0009), up=(0, 0, 1), smooth=7) for s in (-1, 1)]; use('pearl', '3'); pipe(.0988, .1068, .0352, .0342, (0, .001, 0), b=.0002, n=40)
    point('tipA', (0, cy(.16) - .015, .16)); point('tipB', (0, cy(.815) + .008, .815)); point('gripL', (0, 0, -.115)); point('muzzle', (0, cy(.8), .81))

# ------------------------------------------------------------------------------------------------ GEMINI
def dual():
    vine = stamp_scroll('fissure', (1400, 160), 71, 'cracks'); num = stamp_text('gem', ['GÉMEAUX  II'], (1024, 160))
    look('steel', 'steel', c=(.42, .415, .40), wear=.5, rust=.22, stamps=[on(.10, -.004, .24, .012, num, 1, .0003), on(.10, -.004, .24, .012, num, -1, .0003)]); look('dark', 'park', c=(.11, .108, .105), wear=.85, stamps=[]); look('ecl', 'blued', c=(.10, .095, .10), wear=.5, dirt=.3, stamps=[on(.085, -.012, .40, .012, vine, 0, .0005, (1.0, .30, .06), 0, glow=1.2)])
    look('edge', 'bright', c=(.78, .77, .75), r=.2, wear=.3, scr=.9); look('iron', 'park', rust=.25); look('brass2', 'brass'); look('lea', 'leather', c=(.75, .60, .50)); look('cord', 'cloth', c=(.20, .19, .15), scale=20); look('tapeb', 'tape', c=(.14, .14, .135))
    def prof(w): return [(.070, .0170, -.0170, .0030, .30), (.15, .0172, -.0178, .0029, .30), (.27, .0175, -.0205, .0028, .30), (.36, .0178, -.0225, .0026, .32), (.42, .0150, -.0205, .0024, .38), (.462, .0070, -.0130, .0018, .45), (.490, -.0030, -.0050, .0006, .5)]
    for mt, t in (('steel', '0'), ('dark', '12'), ('ecl', '3')): use(mt, t); b = blade(spread(prof(0), 44)); t in ('0', '12') and cut(b, *[lathe([(-.01, .0045), (.01, .0045)], (0, .004, z), 'x', n=16) for z in ((.415,) if t == '0' else ())])
    use(None, '0123')
    use('dark', '23'); s = [plate([(.150 + i * .013, .0165), (.163 + i * .013, .0165), (.1615 + i * .013, .0232), (.1555 + i * .013, .0205)], .0048, b=.0006) for i in range(11)]
    use('iron', '0123'); plate([(.058, .034, .004), (.070, .034, .004), (.072, .018), (.072, -.018), (.074, -.030, .003), (.066, -.040, .004), (.056, -.034, .004)], .013, b=.003); use('brass2', '123'); plate([(.0555, .030, .003), (.0595, .030), (.0595, -.031), (.0555, -.031, .003)], .017, b=.0015)
    use('iron', '0123'); tube([(0, -.036, .060), (0, -.044, .030), (0, -.043, -.030), (0, -.034, -.060), (0, -.016, -.070)], 0, flat=(.0062, .0020), smooth=6); loft([(-.072, 0, .0125, .0175, 2.6, 0), (-.080, 0, .0150, .0200, 2.6, 0), (-.088, 0, .0140, .0185, 2.6, 0)], 22, 2)
    use('lea', '0123'); loft([(-.073, 0, .0120, .0165, 2.4, 0), (-.045, 0, .0135, .0185, 2.4, 0), (-.005, 0, .0125, .0170, 2.4, 0), (.030, 0, .0130, .0178, 2.4, 0), (.057, 0, .0122, .0165, 2.4, 0)], 26, 4); [pipe(-.064 + i * .0135, -.0605 + i * .0135, .0152, .0122, (0, 0, 0), b=.0014, n=22) for i in range(0)]
    use('cord', '01'); wrap(lambda z: (0, 0), lambda z: (.0135, .0185), -.050, .034, .0062, .0066, .0014, 3); use('brass2', '23'); wrap(lambda z: (0, 0), lambda z: (.0138, .0187), -.060, .050, .0024, .0105, .0012, 3)
    point('tipA', (0, -.018, .09)); point('tipB', (0, -.006, .488)); point('gripL', (0, 0, -.03)); point('muzzle', (0, 0, .49))

# ------------------------------------------------------------------------------------------------ HATCHET
def axe():
    vine = stamp_scroll('vine_i', (1024, 700), 81); num = stamp_text('axe', ['BOURREAU', '1793'], (1024, 420), align='c')
    look('head', 'steel', c=(.30, .295, .285), wear=.7, rust=.45, dirt=1.0, stamps=[on(.548, -.075, .640, -.035, num, 1, .0006), on(.548, -.075, .640, -.035, num, -1, .0006)]); look('head2', 'park', c=(.20, .20, .195), wear=.95, rust=.2); look('head3', 'blued', c=(.13, .13, .14), wear=.55, rust=0, stamps=[on(.500, -.150, .700, -.030, vine, 0, .0007, (.85, .55, .20))]); look('edge', 'bright', c=(.72, .71, .69), r=.26, wear=.4, scr=1.0, dirt=.3); look('ash', 'wood', img='Wood049', c=(.95, .80, .62), wear=.55, dirt=1.0); look('blackw', 'wood', img='Wood060', c=(.55, .42, .36), wear=.5); look('iron', 'park', rust=.3); look('lea', 'leather', c=(.62, .46, .36)); look('cloth', 'cloth', c=(.33, .30, .22)); look('ember', 'glow', light=(1.0, .33, .06)); look('brass2', 'brass')
    haft = [(-.345, -.012, .0165, .0250, 2.4, 0), (-.325, -.010, .0160, .0215, 2.3, 0), (-.26, -.003, .0145, .0185, 2.2, 0), (-.10, .004, .0148, .0190, 2.2, 0), (.10, .004, .0150, .0195, 2.2, 0), (.35, .000, .0152, .0205, 2.2, 0), (.52, .000, .0150, .0225, 2.3, 0), (.690, .000, .0140, .0225, 2.4, 0)]
    for mt, t in (('ash', '012'), ('blackw', '3')): use(mt, t); rough_up(loft(haft, 26, 5), .0010, .05, 2)
    use(None, '0123')
    cz = .600
    # head: eye, poll, cheek; the lower corner of the edge hangs down like a beard toward the hand
    def head(edge, beard, wide): return [(.050, cz - .036, cz + .036, .0190, 0), (.030, cz - .040, cz + .040, .0265, 0), (.000, cz - .042, cz + .042, .0275, 0), (-.030, cz - .036, cz + .040, .0225, 0), (-.060, cz - .040, cz + .046, .0125, .002), (-.095, cz - .070 - beard * .4, cz + .064 + wide * .4, .0078, .006), (-.125, cz - .105 - beard, cz + .086 + wide, .0050, .012)]
    for mt, t, bd, wd in (('head', '01', .0, .0), ('head2', '2', .035, .012), ('head3', '3', .045, .022)):
        use(mt, t); wedge(head(0, bd, wd), smooth=30); use('edge', t); wedge([(-.1245, cz - .1052 - bd, cz + .0862 + wd, .0051, .012), (-.151, cz - .118 - bd * 1.1, cz + .098 + wd * 1.1, .0004, .026)], smooth=20)
    use(None, '0123')
    use('iron', '0123'); box(0, .010, .6935, .006, .030, .006, .001); [plate([(.40, y - .007, .003), (.565, y - .009), (.565, y + .009), (.40, y + .007, .003)], .0032, x=s * .0165, b=.0008) for s in (-1, 1) for y in (0,)]; [screw(s * .0180, 0, z, s, .0042, .0018) for s in (-1, 1) for z in (.425, .480, .535)]
    use('cloth', '0'); wrap(lambda z: (0, .002), lambda z: (.0155, .0200), -.215, -.090, .026, .0190, .0016, 5); use('lea', '123'); wrap(lambda z: (0, .002), lambda z: (.0152, .0196), -.300, -.075, .020, .0150, .0018, 5); wrap(lambda z: (0, .003), lambda z: (.0155, .0200), -.040, .060, .020, .0150, .0018, 6)
    use('iron', '123'); pipe(.505, .520, .0245, .015, (0, 0, 0), b=.002); use('head2', '23'); wedge([(.110, cz - .006, cz + .006, .0012, 0), (.085, cz - .016, cz + .016, .0075, 0), (.048, cz - .030, cz + .030, .0150, 0)], 6)
    use('iron', '23'); loft([(-.345, -.012, .0180, .0270, 2.6, 0), (-.365, -.014, .0190, .0280, 2.6, 0), (-.375, -.015, .0150, .0220, 2.6, 0)], 24, 2)
    use('brass2', '3'); [pipe(z, z + .006, .0260, .0150, (0, 0, 0), b=.0015) for z in (.300, .322)]
    point('tipA', (0, -.150, .49)); point('tipB', (0, -.150, .70)); point('gripL', (0, .002, -.225)); point('muzzle', (0, -.15, .60))

# ------------------------------------------------------------------------------------------------ PILGRIM
def spear():
    vine = stamp_scroll('hamon2', (1024, 160), 91, 'hamon')
    look('ash', 'wood', img='Wood060', c=(1.0, .82, .66), wear=.5, dirt=1.0); look('pipe', 'steel', c=(.36, .36, .35), rust=.35); look('steel', 'steel', c=(.44, .435, .42), wear=.5, rust=.25); look('steel2', 'bright', c=(.56, .56, .55), wear=.4, scr=1); look('star', 'bright', c=(.52, .60, .62), dirt=.3, rust=0, stamps=[on(.66, -.022, .92, .022, vine, 0, .0002, (.35, .95, 1.0), 0, glow=.7)]); look('iron', 'park', rust=.35); look('cloth', 'cloth', c=(.42, .38, .28)); look('red', 'cloth', c=(.30, .045, .035)); look('lea', 'leather', c=(.55, .42, .34)); look('cyan', 'glow', light=(.35, .90, 1.0)); look('brass2', 'brass')
    for mt, t in (('ash', '01'), ('pipe', '23')): use(mt, t); rough_up(loft([(-.98, 0, .0135, .0135, 2, 0), (-.5, 0, .0148, .0148, 2, 0), (0, 0, .0150, .0150, 2, 0), (.40, 0, .0142, .0142, 2, 0), (.585, 0, .0130, .0130, 2, 0)], 20, 5), .0009 if t == '01' else .0002, .05, 4)
    use(None, '0123')
    use('iron', '0123'); lathe([(.520, .0150), (.522, .0172), (.590, .0165), (.625, .0140), (.650, .0095), (.650, 0)], n=24); [rod(-.0185, .0185, .0038, (0, 0, z), 'x') for z in (.542, .575)]; lathe([(-1.085, 0), (-1.070, .0040), (-1.010, .0120), (-1.000, .0165), (-.955, .0160), (-.953, .0140)], n=20)
    leaf = lambda w, L, t: [(.630, .0085, -.0085, .0060, .5), (.652, .0110, -.0110, .0062, .5), (.690, w * .72, -w * .72, t, .5), (.725, w, -w, t, .5), (.77, w * .92, -w * .92, t * .95, .5), (.70 + L * .62, w * .62, -w * .62, t * .8, .5), (.70 + L * .90, w * .24, -w * .24, t * .5, .5), (.70 + L, .0006, -.0006, .0006, .5)]
    use('steel', '01'); blade(spread(leaf(.0230, .225, .0056), 34), True, 8); use('steel2', '2'); blade(spread(leaf(.0310, .270, .0062), 38), True, 8); use('star', '3'); blade(spread(leaf(.0320, .290, .0064), 38), True, 8)
    use('steel2', '2'); [plate([(.612, s * .012), (.628, s * .012), (.668, s * .052, .003), (.655, s * .056, .003)], .007, b=.0022) for s in (-1, 1)]; use('star', '3'); [plate([(.606, s * .012), (.630, s * .012), (.690, s * .062, .003), (.676, s * .066, .003), (.640, s * .040, .010)], .007, b=.0022) for s in (-1, 1)]; use('cyan', '3'); [pipe(z, z + .0022, .0178, .015, b=.0003) for z in (.530, .556, .600)]
    use('cloth', '01'); wrap(lambda z: (0, 0), lambda z: (.0170, .0170), .455, .520, .024, .014, .0018, 3); use('red', '0123'); [tube([(s * .012, -.010, .500), (s * .022, -.040, .492), (s * .016 + .006, -.085, .478), (s * .030, -.140 - s * .02, .470)], 0, flat=(.0095, .0008), up=(0, 0, 1), smooth=7) for s in (-1, 1)]; wrap(lambda z: (0, 0), lambda z: (.0165, .0165), .490, .512, .016, .010, .0016, 8)
    use('lea', '0123'); wrap(lambda z: (0, 0), lambda z: (.0150, .0150), -.085, .085, .018, .0135, .0016, 5); wrap(lambda z: (0, 0), lambda z: (.0149, .0149), -.560, -.370, .018, .0135, .0016, 6)
    use('iron', '123'); lathe([(-.905, .0150), (-.900, .0215), (-.860, .0230), (-.820, .0215), (-.815, .0150)], n=22, closed=True); use('brass2', '23'); [pipe(z, z + .006, .0175, .0140, b=.0015) for z in (.110, -.110, -.345)]
    point('tipA', (0, -.03, .70)); point('tipB', (0, 0, .985)); point('gripL', (0, 0, -.465)); point('muzzle', (0, 0, .985))

# ------------------------------------------------------------------------------------------------ GRAVEMAKER
def hammer():
    cr = stamp_scroll('cracks', (1024, 1024), 5, 'cracks'); num = stamp_text('ham', ['FOSSOYEUR', '9 kg'], (1024, 480), align='c')
    look('head', 'steel', c=(.27, .265, .255), wear=.85, rust=.45, dirt=1.0, stamps=[on(.560, -.040, .650, .030, num, 1, .0008), on(.560, -.040, .650, .030, num, -1, .0008)]); look('head3', 'burnt', heat=None, c=(.15, .145, .14), img='Metal062C', wear=.6, rust=.1, stamps=[on(.530, -.105, .685, -.010, cr, 0, .0016, (1.0, .34, .06), 0, glow=1.6), on(.530, .010, .685, .105, cr, 0, .0016, (1.0, .34, .06), 0, glow=1.6)]); mats['head3'].pop('heat')
    look('face', 'bright', c=(.52, .51, .49), r=.34, wear=.4, scr=1.0, rust=.15); look('hick', 'wood', img='Wood049', c=(1.0, .82, .60), wear=.6, dirt=1.0); look('iron', 'park', rust=.35, wear=.8); look('lea', 'leather', c=(.55, .42, .34)); look('tapey', 'tape', c=(.36, .27, .03)); look('rebar', 'steel', c=(.30, .22, .17), rust=.7); look('brass2', 'brass')
    use('hick', '0123'); rough_up(loft([(-.345, 0, .0185, .0225, 2.4, 0), (-.325, 0, .0170, .0205, 2.3, 0), (-.20, 0, .0158, .0190, 2.2, 0), (.10, 0, .0160, .0195, 2.2, 0), (.45, 0, .0165, .0205, 2.2, 0), (.665, 0, .0160, .0210, 2.3, 0)], 26, 5), .0010, .05, 3)
    cz = .607
    def block(h, w, L, b): return loft([(0, 0, 0, 0, 2, 0)] * 2, 4, 1) if False else None
    for mt, t, w in (('head', '012', .0430), ('head3', '3', .0470)):
        use(mt, t); oc = lambda r: [(-r, -r * .45), (-r * .45, -r), (r * .45, -r), (r, -r * .45), (r, r * .45), (r * .45, r), (-r * .45, r), (-r, r * .45)]
        secs = [(-.118, .94), (-.112, 1.0), (-.082, 1.0), (-.070, .86), (-.030, .84), (-.022, 1.0), (.022, 1.0), (.030, .84), (.070, .86), (.082, 1.0), (.112, 1.0), (.118, .94)]
        bm = bmesh.new(); rings = [[bm.verts.new(B((x * k, y, cz + z * k))) for x, z in oc(w)] for y, k in secs]
        for p, q in zip(rings, rings[1:]):
            for i in range(8): j = (i + 1) % 8; bm.faces.new([p[i], p[j], q[j], q[i]])
        bm.faces.new(rings[0]); bm.faces.new(rings[-1]); o = keep(from_bm(bm), 30); soften(o, .0032, 2, 20); rough_up(o, .0012, .018, 6)
        use('face', t); [lathe([(s * .1165, w * .84), (s * .1215, w * .80), (s * .1245, w * .60), (s * .1255, 0)], (0, 0, cz), 'y', n=24) for s in (-1, 1)]
    use(None, '0123')
    use('iron', '0123'); box(0, 0, .668, .008, .034, .008, .001); pipe(.535, .552, .0255, .0165, b=.002, n=24); [plate([(.44, -.008, .003), (.558, -.010), (.558, .010), (.44, .008, .003)], .0035, x=s * .0178, b=.0008) for s in (-1, 1)]; [screw(s * .0195, 0, z, s, .0042, .0018) for s in (-1, 1) for z in (.460, .510)]
    use('tapey', '0'); wrap(lambda z: (0, 0), lambda z: (.0165, .0200), .300, .390, .024, .016, .0012, 5); use('lea', '123'); wrap(lambda z: (0, 0), lambda z: (.0160, .0195), -.310, -.080, .021, .0155, .0019, 5); wrap(lambda z: (0, 0), lambda z: (.0160, .0195), -.045, .070, .021, .0155, .0019, 6); use('tapey', '0'); wrap(lambda z: (0, 0), lambda z: (.0160, .0192), -.300, -.200, .024, .017, .0012, 7)
    use('iron', '2'); [plate([(cz - .040, -.104, .004), (cz + .040, -.104, .004), (cz + .040, .104, .004), (cz - .040, .104, .004)], .010, x=s * .0480, b=.0028, holes=[circle(cz, 0, .012, 18)]) for s in (-1, 1)]; [screw(s * .0530, y, z, s, .0068, .0045, 'nut') for s in (-1, 1) for y in (-.085, -.045, .045, .085) for z in (cz - .026, cz + .026)]
    use('rebar', '23'); [tube([(s * .030, y, cz - .050), (s * .046, y, cz - .058), (s * .010, y * .4, cz - .115), (s * .016, y * .12, cz - .190)], .0050, 9, smooth=5) for s in (-1, 1) for y in (-.055, .055)]
    use('brass2', '3'); [pipe(z, z + .007, .0245, .0160, b=.0015) for z in (.250, .275)]; use('iron', '123'); loft([(-.345, 0, .0205, .0245, 2.6, 0), (-.362, 0, .0215, .0255, 2.6, 0), (-.372, 0, .0170, .0200, 2.6, 0)], 24, 2)
    point('tipA', (0, -.125, cz)); point('tipB', (0, -.125, cz + .04)); point('gripL', (0, 0, -.225)); point('muzzle', (0, -.125, cz))

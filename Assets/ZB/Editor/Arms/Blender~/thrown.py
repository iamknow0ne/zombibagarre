# Things to throw, standing upright, zero where the hand closes. One look each.
from kit import *

def fuze(y, mat='steel'):
    """Striker head, safety lever and ring."""
    use(mat); lathe([(y, .0125), (y + .010, .0125), (y + .012, .0095), (y + .026, .0095), (y + .028, .0080), (y + .028, 0)], axis='y'); box(0, y + .023, .001, .012, .009, .022, .0015); rod(-.010, .010, .0022, (0, y + .023, .006), 'x')
    use('lever'); tube([(0, y + .0285, -.004), (0, y + .0305, .008), (0, y + .024, .018), (0, y + .004, .0245), (0, y - .030, .0285), (0, y - .046, .0275)], 0, flat=(.0058, .0009), smooth=5)
    use(mat); P = [(-.0165 + math.cos(a) * .0135, y + .013 + math.sin(a) * .0135, -.004 + math.sin(a) * .004) for a in [i * 2 * math.pi / 26 for i in range(27)]]; tube(P, .00125, 7)

def frag():
    band = stamp_text('frag', ['EXPLOSIF', 'LOT 12-B'], (1024, 420), align='c')
    look('od', 'paint', c=(.155, .165, .090), wear=.95, scr=.7, rust=.3, stamps=[on(-.022, -.012, .022, .010, band, 0, .0002, (.62, .52, .12), 0)]); look('steel', 'park', c=(.30, .30, .29), wear=.8); look('lever', 'park', c=(.26, .26, .24), wear=.9); look('tapey', 'tape', c=(.42, .32, .04))
    use('od', '0123'); b = lathe([(-.048, 0), (-.048, .017), (-.044, .0225), (-.030, .0275), (.000, .0290), (.026, .0270), (.040, .0205), (.046, .0135), (.046, 0)], axis='y', n=40)
    cut(b, *[pipe(y - .0014, y + .0014, .04, .0262, axis='y', n=40, b=0) for y in (-.036, -.018, .017, .030)], *[box(math.cos(a) * .030, -.004 + dy, math.sin(a) * .030, .0068, .017, .0026, 0, [('Y', -math.degrees(a))]) for a in [i * math.pi / 6 for i in range(12)] for dy in (-.023, .0275)])
    fuze(.046); use('tapey'); pipe(-.0135, -.0105, .0296, .027, axis='y', b=.0006, n=40); point('muzzle', (0, .07, 0))

def wildfire():
    lab = stamp_text('gnole', ['GNÔLE', 'EAU-DE-VIE 62°'], (1024, 520), align='c', font='/System/Library/Fonts/Supplemental/Didot.ttc')
    look('bottle', 'glow', see='bottle', c=(.12, .20, .05)); look('fuel', 'poly', c=(.32, .13, .012), r=.12, micro=0, wear=0, scr=0, dirt=.1); look('paper', 'ceramic', c=(.60, .53, .38), r=.8, wear=.5, u=(.35, .30, .2), stamps=[on(-.030, -.050, .030, -.012, lab, 0, .00002, (.10, .03, .02), 0)]); look('rag', 'cloth', c=(.46, .42, .34), dirt=1.0); look('burn', 'cloth', c=(.05, .04, .035)); look('cork', 'cloth', c=(.36, .24, .14)); look('tapeb', 'tape', c=(.12, .12, .12)); look('hot', 'glow', light=(1.0, .36, .06))
    use('bottle', '0123'); lathe([(-.095, 0), (-.097, .020), (-.100, .034), (-.094, .0372), (.030, .0372), (.052, .0335), (.072, .0190), (.086, .0145), (.140, .0138), (.142, .0160), (.154, .0160), (.156, .0135), (.156, .0100)], axis='y', n=34)
    use('fuel'); lathe([(-.093, 0), (-.093, .0345), (.006, .0345), (.006, 0)], axis='y', n=30); use('paper'); pipe(-.060, -.004, .0377, .0372, axis='y', b=.0001, n=40)
    use('rag'); rough_up(loft([(0, .146, .0098, .0098, 2, 90), (0, .160, .0120, .0105, 2, 90), (.002, .178, .0150, .0100, 2, 90), (.008, .196, .0130, .0085, 2, 90), (.018, .205, .0110, .0075, 2, 60)], 18, 4), .0040, .012, 3); rough_up(tube([(.004, .176, .004), (.012, .168, .018), (.016, .138, .026), (.014, .104, .024)], 0, flat=(.013, .0014), smooth=6), .0035, .016, 2)
    use('burn'); rough_up(loft([(.018, .205, .0112, .0078, 2, 60), (.030, .210, .0085, .0060, 2, 40), (.040, .210, .0040, .0030, 2, 20)], 14, 3), .0030, .010, 5); use('hot'); rough_up(loft([(.026, .2085, .0098, .0070, 2, 50), (.029, .2098, .0092, .0066, 2, 45)], 14, 1), .0030, .010, 5); use('tapeb'); wrap(lambda z: (0, 0), lambda z: (.0145, .0145), .120, .146, .013, .007, .0008, 2, axis='y')
    point('muzzle', (0, .210, .034)); point('pilot', (0, .212, .034))

def whiteout():
    lab = stamp_text('froid', ['AZOTE', 'FROID INTENSE  −196°'], (1024, 420), align='c')
    look('can', 'paint', c=(.42, .47, .50), wear=.8, stamps=[on(-.030, -.030, .030, .000, lab, 0, .0001, (.05, .12, .25), 0)]); look('steel', 'steel', rust=.1); look('lever', 'park', c=(.26, .26, .24), wear=.9); look('ice', 'ceramic', c=(.78, .84, .88), r=.35, micro=2, dirt=.1); look('blue', 'paint', c=(.03, .10, .26), wear=.7); look('glow', 'glow', light=(.45, .85, 1.0))
    use('can', '0123'); lathe([(-.070, 0), (-.070, .0240), (-.066, .0285), (-.060, .0300), (.044, .0300), (.052, .0270), (.060, .0150), (.060, 0)], axis='y', n=36); use('steel'); [pipe(y, y + .005, .0312, .029, axis='y', b=.001, n=36) for y in (-.062, .040)]; use('blue'); [pipe(y, y + .008, .0304, .029, axis='y', b=.0002, n=36) for y in (.022, -.050)]
    use('steel'); [tube([(math.cos(a) * .0325, -.064, math.sin(a) * .0325), (math.cos(a) * .0335, .040, math.sin(a) * .0335), (math.cos(a) * .020, .062, math.sin(a) * .020)], .0020, 8, smooth=4) for a in [i * math.pi / 2 + .78 for i in range(4)]]
    use('ice'); [rough_up(loft([(0, -.069, .0300, .0300, 2, 90), (0, -.060, .0312, .0312, 2, 90), (0, -.048, .0304, .0304, 2, 90)], 30, 4), .0022, .006, 4)]; use('glow'); pipe(.0535, .0560, .0262, .020, axis='y', b=.0002, n=30); fuze(.060); point('muzzle', (0, .085, 0))

def blackout():
    lab = stamp_text('choc', ['CHOC', '50 000 V'], (1024, 420), align='c')
    look('case', 'poly', c=(.05, .052, .055), wear=.8, stamps=[]); look('yel', 'paint', c=(.50, .36, .03), wear=.9, stamps=[on(-.024, -.022, .024, .008, lab, 1, .0002, (.03, .03, .03), 0)]); look('steel', 'steel'); look('lever', 'park', c=(.26, .26, .24), wear=.9); look('copper2', 'copper'); look('cap', 'poly', c=(.03, .05, .14), r=.3); look('wire', 'rubber', c=(.25, .02, .015)); look('wireb', 'rubber'); look('arcl', 'glow', light=(.45, .62, 1.0)); look('tapeb', 'tape', c=(.13, .13, .125)); look('glass', 'glow', see='glass', c=(.7, .85, .9))
    use('case', '0123'); plate([(-.030, -.055, .006), (.030, -.055, .006), (.030, .040, .006), (-.030, .040, .006)], .044, b=.005, seg=2); use('yel'); plate([(-.026, -.026, .003), (.026, -.026, .003), (.026, .012, .003), (-.026, .012, .003)], .0465, b=.001)
    use('cap'); [rod(-.050, .002, .0085, (-.0285, 0, z), 'y') for z in (-.012, .010)]; use('steel'); [lathe([(.001, .0082), (.0022, .0070), (.0022, 0)], (-.0285, 0, z), 'y') for z in (-.012, .010)]
    use('copper2'); N = 9 * 18; tube([(math.cos(i / 18 * 2 * math.pi) * .0125, .044 + i / N * .026, math.sin(i / 18 * 2 * math.pi) * .0125) for i in range(N + 1)], .0014, 6); use('steel'); rod(.036, .074, .0095, axis='y'); use('arcl'); rod(.0735, .0765, .0088, axis='y', n=20); use('glass'); lathe([(.038, .0170), (.074, .0170), (.084, .0110), (.087, 0)], axis='y', n=24)
    use('wire'); tube([(-.028, .003, -.012), (-.034, .022, -.014), (-.020, .044, -.014), (-.010, .046, -.010)], .0016, 8, smooth=6); use('wireb'); tube([(-.028, .003, .010), (-.036, .018, .014), (-.020, .040, .016), (-.008, .044, .010)], .0016, 8, smooth=6); use('tapeb'); plate([(-.0315, -.046), (.0315, -.046), (.0315, -.036), (-.0315, -.036)], .066, x=-.006, b=.004); use('steel'); box(.0235, .028, 0, .004, .008, .016, .001); use('arcl'); box(.0255, .028, .004, .0012, .003, .003, 0); point('muzzle', (0, .08, 0))

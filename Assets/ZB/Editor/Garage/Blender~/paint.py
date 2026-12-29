# What a car is made of, after thirty winters outdoors: paint, road film, chips, rust, rain. Everything is worked out from where a point sits on the car
# (height above the road, behind a wheel, in a fold, facing the sky), so the dirt has a reason.
import kit; from kit import *

KIND = dict(
    #             colour             metal rough  dirt rust wear beads  chip colour
    paint=   dict(c=(.94, .94, .94), m=0, r=.26, dirt=.9, rust=.75, wear=.55, bead=1, chip=(.21, .19, .17)),
    white=   dict(c=(.62, .62, .59), m=0, r=.30, dirt=.9, rust=.6, wear=.5, bead=1, chip=(.21, .19, .17)),
    blue=    dict(c=(.022, .052, .16), m=0, r=.30, dirt=.8, rust=.5, wear=.5, bead=1, chip=(.21, .19, .17)),
    olive=   dict(c=(.105, .115, .065), m=0, r=.62, dirt=1.0, rust=.7, wear=.8, bead=.6, chip=(.24, .22, .19)),
    plastic= dict(c=(.050, .051, .052), m=0, r=.52, dirt=.9, rust=0, wear=.45, bead=.8, chip=(.12, .12, .115), grain=1),
    grey=    dict(c=(.16, .162, .165), m=0, r=.55, dirt=.9, rust=0, wear=.5, bead=.8, chip=(.24, .24, .235), grain=1),
    rubber=  dict(c=(.026, .026, .027), m=0, r=.62, dirt=.6, rust=0, wear=.2, bead=.3, chip=(.06, .058, .055), grain=.6),
    tyre=    dict(c=(.034, .033, .033), m=0, r=.70, dirt=.9, rust=0, wear=.3, bead=.2, chip=(.07, .066, .06), grain=.8, wheel=1),
    chrome=  dict(c=(.60, .60, .59), m=1, r=.16, dirt=.7, rust=.35, wear=.35, bead=.8, chip=(.30, .22, .16)),
    steel=   dict(c=(.34, .335, .33), m=1, r=.42, dirt=.9, rust=.8, wear=.5, bead=.4, chip=(.28, .17, .11)),
    hub=     dict(c=(.40, .40, .41), m=.55, r=.38, dirt=1.0, rust=.2, wear=.7, bead=.5, chip=(.10, .10, .10), wheel=1),
    reflect= dict(c=(.80, .80, .79), m=1, r=.13, dirt=.15, rust=.05, wear=0, bead=0, chip=(.5, .5, .5)),
    red=     dict(c=(.30, .010, .006), m=0, r=.16, dirt=.55, rust=0, wear=.15, bead=.8, chip=(.35, .08, .06)),
    amber=   dict(c=(.52, .16, .010), m=0, r=.16, dirt=.55, rust=0, wear=.15, bead=.8, chip=(.5, .25, .08)),
    clear=   dict(c=(.42, .42, .41), m=0, r=.14, dirt=.5, rust=0, wear=.1, bead=.8, chip=(.5, .5, .5)),
    beacon=  dict(c=(.012, .050, .30), m=0, r=.12, dirt=.4, rust=0, wear=.1, bead=.8, chip=(.2, .3, .5)),
    under=   dict(c=(.018, .017, .016), m=0, r=.85, dirt=1.0, rust=.6, wear=0, bead=0, chip=(.05, .04, .035)),
    trim=    dict(c=(.060, .056, .052), m=0, r=.72, dirt=.5, rust=0, wear=.3, bead=0, chip=(.10, .095, .09), grain=1),
    cloth=   dict(c=(.115, .098, .082), m=0, r=.92, dirt=.7, rust=0, wear=.3, bead=0, chip=(.16, .145, .125), img='Fabric061', tile=9),
    plate=   dict(c=(.60, .60, .56), m=0, r=.40, dirt=1.3, rust=.3, wear=.5, bead=.6, chip=(.45, .45, .43)),
    canvas=  dict(c=(.115, .110, .075), m=0, r=.90, dirt=.9, rust=0, wear=.3, bead=.2, chip=(.17, .16, .12), img='Fabric061', tile=6),
)
HEIGHT = dict(low=.20, high=.78)          # where road film starts to thin out and where it ends; a lorry sets its own
WHEELS = [1.35, -1.35]                    # spray lands behind these
marks = {}                                # kind -> list of kit.on(...) stamps

def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True
    if name.startswith('see'): m['see'] = name[3:]; return m
    base, _, part = name.partition('.'); d = dict(KIND[base]); d['name'] = name; build(m, d, marks.get(name, ())); return m

def build(m, d, stamps):
    g = G(m); g.n.clear(); obj = g.node('ShaderNodeTexCoord').outputs['Object']; sep = g.node('ShaderNodeSeparateXYZ'); g.put(sep.inputs[0], obj); gx, gz, gy = g.mul(sep.outputs[0], -1), g.mul(sep.outputs[1], -1), sep.outputs[2]
    nrm = g.node('ShaderNodeNewGeometry').outputs['True Normal']; sn = g.node('ShaderNodeSeparateXYZ'); g.put(sn.inputs[0], nrm); up = sn.outputs[2]
    def scaled(sx, sy, sz, shift=0): q = g.node('ShaderNodeMapping'); g.put(q.inputs[0], obj); q.inputs['Scale'].default_value = (sx, sy, sz); q.inputs['Location'].default_value = (shift, shift * .7, 0); return q.outputs[0]
    P = obj; big, mid, fine = g.noise(P, 2.3, 4), g.noise(P, 11, 7, .64), g.noise(P, 95, 5, .62); runs = g.noise(scaled(26, 26, 1.5, 3), 1, 6, .62)
    col, rgh, met, hgt = d['c'], d['r'], d['m'], 0
    if d.get('img'):
        t = d['tile']; ci = g.lum(g.image(tex(d['img'], 'Color'), scaled(t, t, t)).outputs[0]); k = g.m('MINIMUM', g.m('DIVIDE', ci, .36), 2); cb = g.node('ShaderNodeCombineXYZ'); [g.put(cb.inputs[i], k) for i in range(3)]; col = g.tint(col, cb.outputs[0]); hgt = g.mul(ci, .0012)
    if d.get('grain'): hgt = g.add(hgt, g.mul(g.noise(P, 900, 2, .5), .00025 * d['grain']))
    col = g.mix(g.step(big, .35, .70, 0, .35), col, g.tint(col, (.80, .80, .79))); rgh = g.m('ADD', rgh, g.mul(g.sub(mid, .5), .22), clamp=True)   # sun and hands have not been even
    # knocks: along folded edges, and stone chips low down
    edge = g.sub(1, g.ao(.006, True)); w = d['wear']; low = g.step(gy, .95, .25); hit = g.add(g.mul(edge, 1.7), g.add(g.mul(g.sub(mid, .5), 1.9), g.mul(g.sub(big, .5), 1.2))); chip = g.step(hit, 1.16 - w * .62, 1.24 - w * .5)
    stone = g.m('MULTIPLY', g.step(g.add(fine, g.mul(low, .10)), .80 - w * .10, .83 - w * .10), g.step(mid, .40, .60), clamp=True); chip = g.m('MAXIMUM', chip, g.mul(stone, min(1, w * 1.6)), clamp=True)
    s1 = g.lum(g.image(tex('Scratches005', 'Opacity'), scaled(1.1, 1.1, 1.1, .3), True).outputs[0]); s2 = g.lum(g.image(tex('Scratches003', 'Opacity'), scaled(.55, .55, .55, .7), True).outputs[0]); scr = g.mul(g.m('MAXIMUM', s1, s2), g.step(big, .42, .62)); chip2 = g.mul(scr, .55 * min(1, w * 1.5))
    col = g.mix(chip2, col, g.mix(.5, col, d['chip'])); rgh = g.mixf(chip2, rgh, .5); col = g.mix(chip, col, d['chip']); rgh = g.mixf(chip, rgh, .55); met = g.mixf(chip, met, .3 if d['m'] < .5 else d['m']); hgt = g.sub(hgt, g.mul(chip, .0005))
    # rust starts at chips and folds near the road, and weeps downward
    cav = g.sub(1, g.ao(.045)); 
    if d['rust']:
        seed = g.add(g.mul(chip, .42), g.add(g.mul(low, .30), g.add(g.mul(mid, .75), g.mul(cav, .28)))); rs = g.step(seed, 1.14 - d['rust'] * .28, 1.30 - d['rust'] * .28); rc = g.mix(fine, (.115, .036, .012), (.27, .095, .028)); weep = g.m('MULTIPLY', g.step(g.add(runs, g.mul(low, .16)), .66, .80), .42 * d['rust'], clamp=True)
        col = g.mix(weep, col, g.tint(col, (.62, .38, .22))); col = g.mix(rs, col, rc); met = g.mixf(rs, met, 0); rgh = g.mixf(rs, rgh, .88); hgt = g.add(hgt, g.mul(g.mul(rs, fine), .0016))
    # what is painted or pressed on
    for s in stamps:
        cb = g.node('ShaderNodeCombineXYZ'); a = {'x': gz, 'y': gx, 'z': gx}[s['plane']]; b = {'x': gy, 'y': gz, 'z': gy}[s['plane']]; u = g.m('DIVIDE', g.sub(a, s['z0']), s['z1'] - s['z0']); u = g.sub(1, u) if (s['plane'], s['side']) in (('x', -1), ('z', 1)) else u; v = g.m('DIVIDE', g.sub(b, s['y0']), s['y1'] - s['y0']); g.put(cb.inputs[0], u); g.put(cb.inputs[1], v)
        k = g.lum(g.image(s['img'], cb.outputs[0], True, False, True).outputs[0]); axis = {'x': g.mul(sn.outputs[0], -1), 'y': up, 'z': g.mul(sn.outputs[1], -1)}[s['plane']]; k = g.mul(k, g.step(g.mul(axis, s['side']), .3, .5)); f = g.mul(k, g.sub(1, g.mul(chip, .8))); col = g.mix(f, col, s['fill']); rgh = g.mixf(f, rgh, .38)
    # road film: thick at the sills, thrown up behind the wheels, washed into runs by the rain
    if d.get('wheel'): film = g.m('MULTIPLY', g.step(g.add(mid, g.mul(cav, .8)), .42, .85), .85 * d['dirt'], clamp=True)
    else:
        h = g.step(g.add(gy, g.mul(g.sub(mid, .5), .30)), HEIGHT['high'], HEIGHT['low']); spray = 0
        for z in WHEELS: near = g.mul(g.step(gz, z - 1.15, z - .30), g.step(gz, z + .12, z - .22)); spray = g.m('MAXIMUM', spray, g.mul(near, g.step(g.add(gy, g.mul(g.sub(fine, .5), .5)), HEIGHT['high'] + .22, HEIGHT['low'] + .12)))
        film = g.mul(g.m('MAXIMUM', g.mul(h, .85), g.mul(spray, .80)), g.step(g.add(g.mul(runs, .7), g.mul(mid, .5)), .34, .74, .25, 1)); film = g.m('MAXIMUM', film, g.mul(g.step(g.add(cav, g.mul(g.sub(mid, .5), .8)), .30, .85), .75)); film = g.m('MULTIPLY', film, d['dirt'], clamp=True)
        streak = g.mul(g.step(runs, .56, .80), g.mul(g.step(up, .55, .2), .30 * d['dirt'])); film = g.m('MAXIMUM', film, streak, clamp=True)
    col = g.mix(g.mul(film, .86), col, g.mix(fine, (.052, .042, .031), (.105, .088, .066))); met = g.mixf(g.mul(film, .85), met, 0); rgh = g.mixf(g.mul(film, .8), rgh, .74); hgt = g.add(hgt, g.mul(g.mul(film, fine), .0007))
    # rain: beads on what faces the sky, some on the flanks
    if d['bead']:
        for sc, r0, amt in ((46, .33, 1), (82, .36, .8)):
            v = g.node('ShaderNodeTexVoronoi'); g.put(v.inputs['Vector'], obj); v.inputs['Scale'].default_value = sc; rnd = g.lum(v.outputs['Color']); keep_ = g.step(g.add(rnd, g.mul(g.step(up, .1, .8), .34)), .62, .66); r = g.mul(g.add(.45, g.mul(rnd, .6)), r0); q = g.m('DIVIDE', v.outputs['Distance'], r); dome = g.mul(g.m('SQRT', g.m('MAXIMUM', g.sub(1, g.mul(q, q)), 0)), keep_)
            hgt = g.add(hgt, g.mul(dome, .0021 * amt * d['bead'] * 46 / sc)); rgh = g.mixf(g.mul(g.step(dome, .05, .4), .9), rgh, .06)
    rgh = g.m('MAXIMUM', rgh, .05); bv = g.node('ShaderNodeBevel', samples=5); bv.inputs[0].default_value = .0035; bp = g.node('ShaderNodeBump'); bp.inputs['Strength'].default_value = 1; bp.inputs['Distance'].default_value = 1; g.put(bp.inputs['Height'], hgt); g.put(bp.inputs['Normal'], bv.outputs[0])
    kit._finish(g, m, col, met, rgh, bp.outputs[0], (0, 0, 0))
def print_on(z0, y0, z1, y1, img, side, fill, plane='x'): return dict(z0=z0, y0=y0, z1=z1, y1=y1, img=img, side=side, fill=fill, plane=plane)
kit.material = material

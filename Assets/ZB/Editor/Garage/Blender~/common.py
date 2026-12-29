# Parts every vehicle shares: wheels, seats, steering wheel, mirrors, wipers, window seals.
from body import *
import paint

def wheel(R=.305, W=.175, rim=.185, hub='hub', slots=9, face=.055):
    """Lies on its axle along x, outside toward +x, middle of the tyre at 0."""
    into('wheel'); pivot('wheel', (0, 0, 0)); h = W / 2; use('tyre'); prof = [(-h * .80, rim), (-h * .98, rim + (R - rim) * .30), (-h, rim + (R - rim) * .62), (-h * .90, R * .965), (-h * .78, R * .992)]
    for a in (-.52, -.18, .18, .52): prof += [(h * (a - .055), R), (h * (a - .045), R - .008), (h * (a + .045), R - .008), (h * (a + .055), R)]
    prof += [(h * .78, R * .992), (h * .90, R * .965), (h, rim + (R - rim) * .62), (h * .98, rim + (R - rim) * .30), (h * .80, rim)]; lathe(prof, axis='x', n=36, closed=True)
    use('steel' if slots else 'hub'); lathe([(-h * .80, rim), (-h * .2, rim * .93), (-h * .2, 0)], axis='x', n=20)
    if slots: lathe([(h * .80, rim * 1.02), (h * .86, rim * 1.0), (h * .84, rim * .95), (h * .40, rim * .90), (h * .30, rim * .70), (h * .36, rim * .30), (h * .36, 0)], axis='x', n=32)
    if slots:   # a pressed cap with slots round it
        use(hub); c = lathe([(h * .60, rim * .97), (h * .80, rim * .965), (h * .90, rim * .90), (h * .82, rim * .76), (h * .84, rim * .52), (h * .98, rim * .34), (h * .98, 0)], axis='x', n=40)
        cut(c, *[box(h * .84, math.cos(i / slots * 2 * math.pi) * rim * .70, math.sin(i / slots * 2 * math.pi) * rim * .70, h * .9, rim * .20, rim * .16, 0, [('X', -i / slots * 360)]) for i in range(slots)])
    else:       # bare painted steel: a dish with round holes, a hub and its nuts
        c = lathe([(h * .80, rim * 1.02), (h * .86, rim * 1.0), (h * .84, rim * .95), (h * .56, rim * .91), (h * .50, rim * .80), (h * .74, rim * .56), (h * .76, rim * .30), (h * .74, 0)], axis='x', n=40)
        cut(c, *[lathe([(h * .2, rim * .085), (h * 1.2, rim * .085)], (0, math.cos(i * math.pi / 4) * rim * .70, math.sin(i * math.pi / 4) * rim * .70), 'x', 14) for i in range(8)])
        lathe([(h * .70, rim * .27), (h * .98, rim * .25), (h * 1.02, rim * .20), (h * 1.02, 0)], axis='x', n=24); use('steel'); [lathe([(h * .70, rim * .065), (h * .90, rim * .062), (h * .92, 0)], (0, math.cos(i * math.pi / 3) * rim * .42, math.sin(i * math.pi / 3) * rim * .42), 'x', 6) for i in range(6)]

def seat(x, z, y=.40, w=.24, back=.58, mat='cloth'):
    use(mat); loft([(z + .24, y, w * .92, .055, 3, 0, x), (z + .20, y + .02, w, .075, 3.2, 0, x), (z, y, w, .075, 3.2, 0, x), (z - .22, y - .01, w * .96, .07, 3, 0, x)], 14, 2)
    loft([(z - .20, y + .02, w * .95, .055, 3, 78, x), (z - .25, y + .20, w, .062, 3.2, 78, x), (z - .33, y + back * .86, w * .88, .05, 3, 76, x), (z - .345, y + back, w * .70, .035, 2.6, 76, x)], 14, 2); loft([(z - .36, y + back + .05, .10, .04, 3, 78, x), (z - .375, y + back + .16, .115, .042, 3, 78, x), (z - .38, y + back + .20, .08, .03, 3, 78, x)], 12, 2)
def bench(z, y=.40, w=.60, back=.55):
    use('cloth'); loft([(z + .24, y, w * .97, .06, 5, 0), (z + .18, y + .02, w, .08, 6, 0), (z - .20, y, w, .08, 6, 0)], 20, 2); loft([(z - .18, y + .03, w * .98, .06, 6, 78), (z - .26, y + .30, w, .065, 6, 76), (z - .33, y + back, w * .94, .045, 5, 76)], 20, 2)
def steering(x, y, z, tilt=62, r=.185):
    into('helm'); pivot('helm', (x, y, z)); use('plastic'); a = math.radians(tilt); u = Vector((0, math.sin(a), math.cos(a))); s = Vector((1, 0, 0)); c = Vector((x, y, z)); n = s.cross(u) * -1
    tube([tuple(c + s * math.cos(t) * r + u * math.sin(t) * r) for t in [i / 28 * 2 * math.pi for i in range(29)]], .0145, 7, caps=False); [tube([tuple(c), tuple(c + s * dx * r * .95 + u * dy * r)], 0, flat=(.022, .008), up=tuple(u if dy == 0 else s)) for dx, dy in ((1, 0), (-1, 0), (0, -.95))]; box(x, y, z, .11, .07, .09, .012, [('X', 90 - tilt)]); into('shell'); tube([tuple(c), tuple(c - n * .30)], .026, 8)

def ring(C, face, hole, mirror=None, w=.010, mat='rubber', off=.0035, fold=.014): use(mat); return sheet(C, face, hole.buffer(w) - hole.buffer(-w), .2, fold, off, mirror=mirror, edge=.06)
def pane(C, face, hole, group, mirror=None, off=-.006, grid=.14):
    g, m = Now.group, Now.mat; into(group); use('seeglass'); r = sheet(C, face, hole.buffer(.005), grid, 0, off, mirror=mirror, edge=.09); into(g); use(m); return r
def inside_out(objs):
    """The same sheet seen from the cabin."""
    for o in objs:
        n = [tuple(-Vector(c.vector)) for c in o.data.corner_normals]; me = o.data; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.reverse_faces(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.shade_smooth()
def well(z, R, x0, x1):
    """The dark arch a wheel turns in."""
    use('under'); a = [math.radians(k) for k in range(-6, 187, 12)]
    for s in (-1, 1): sweep([(s * (x0 + x1) / 2, .305 + math.sin(t) * R, z + math.cos(t) * R) for t in a], [(-.004, -(x1 - x0) / 2), (.004, -(x1 - x0) / 2), (.004, (x1 - x0) / 2), (-.004, (x1 - x0) / 2)], up=(1, 0, 0), sub=0); rod(s * x0 - .006, s * x0 + .006, R, (0, .305, z), 'x', n=22)
def wiper(p0, p1): use('plastic'); a, b = Vector(p0), Vector(p1); m = a.lerp(b, .55) + Vector((0, .014, .014)); tube([p0, tuple(m), p1], .0045, 5); d = (b - a).normalized(); tube([tuple(b - d * .24), tuple(b + d * .16)], 0, flat=(.004, .009), up=(0, .7, .7))
def smear(name, seed=3):
    """A number plate nobody can read any more."""
    import subprocess, json
    return stamp_text(name, ['▖▌▗▘▖▚▌▗▌▖'], (512, 128), '/System/Library/Fonts/Menlo.ttc', align='c')

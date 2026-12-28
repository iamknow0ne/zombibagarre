# Blender -b --factory-startup -P make.py -- look <id> [tiers] [views] [zoom]    quick pictures in Tools/dl/look
# Blender -b --factory-startup -P make.py -- make <id> ...                       bake and export for the game
import sys, os; sys.dont_write_bytecode = True; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit; from kit import *
a = sys.argv[sys.argv.index('--') + 1:]
def model(i):
    reset(); random.seed(7)
    for f in ('guns', 'melee', 'thrown'):
        if os.path.exists(HERE + '/%s.py' % f):
            m = __import__(f)
            if hasattr(m, i): return getattr(m, i)()
    raise SystemExit('no such weapon: ' + i)
if a[0] == 'look':
    model(a[1]); d = ROOT + '/Tools/dl/look/'; os.makedirs(d, exist_ok=True)
    for t in (a[2] if len(a) > 2 else '0'):
        for v in (a[3] if len(a) > 3 else 'r'): studio(d + '%s_%s%s.jpg' % (a[1], t, v), t, v, zoom=float(a[4]) if len(a) > 4 else 1, at=tuple(map(float, a[5].split(','))) if len(a) > 5 else None)
    print('LOOKED', sum(len(o.data.polygons) for o, t, g in parts))
else:
    for i in a[1:]:
        import time; t0 = time.time(); model(i); o = assemble(); bake(o, i, ROOT + '/Assets/ZB/Art/Arms/Tex'); export(o, ROOT + '/Assets/ZB/Art/Arms/Mesh/%s.fbx' % i); print('MADE', i, int(time.time() - t0), 's', flush=True)

# Contact sheets of every downloaded clothing item with its name, size and licence
import glob, os, sys, re
from PIL import Image, ImageDraw
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../dl/mh/x'); pat = sys.argv[1]; out = sys.argv[2]
L = []
for t in sorted(glob.glob(D + '/*/*/*/*.mhclo')):
    pack = t.split('/x/')[1].split('/')[0]
    if not re.search(pat, pack): continue
    s = open(t, errors='replace').read(); n = len(re.findall(r'(?m)^\s*\d+\s+\d+\s+\d+\s+[-\d.]+\s', s))
    lic = 'cc0' if 'cc0' in pack else 'BY'
    L.append((os.path.basename(os.path.dirname(t)), t[:-6] + '.thumb', n, lic))
C = 11; S = 128; R = (len(L) + C - 1) // C; im = Image.new('RGB', (C * S, R * (S + 22)), 'white'); d = ImageDraw.Draw(im)
for i, (n, t, v, lic) in enumerate(L):
    x, y = i % C * S, i // C * (S + 22)
    try: im.paste(Image.open(t).convert('RGB').resize((S, S)), (x, y))
    except Exception: pass
    d.text((x + 2, y + S), n[:21], fill='black'); d.text((x + 2, y + S + 10), (n[21:36] + ' %d %s' % (v, lic)), fill='red' if lic != 'cc0' else 'blue')
im.save(out, quality=85); print(len(L), im.size)

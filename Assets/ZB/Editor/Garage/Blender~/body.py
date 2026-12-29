# Coachwork. A car body is two smooth surfaces that meet along its silhouette:
#   Side(z, y)  the flank, from the sill up over the door glass to the gutter
#   Top(s, x)   everything seen from in front, above and behind: s runs along the silhouette from the front lip over bonnet, screen, roof, boot to the rear lip
# Panels are cut out of them as flat outlines, so doors, wings and bonnet are separate sheets with real gaps and folded edges.
# Game space: x right, y up, z forward, metres, y 0 on the road, z 0 halfway between the axles.
import sys, os; sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.abspath(HERE + '/../../Arms/Blender~')]; sys.path.append(os.path.abspath(HERE + '/../../../../../Tools/dl/py'))
import kit; from kit import *
from mathutils.geometry import delaunay_2d_cdt
import shapely, shapely.geometry as sg
from shapely.prepared import prep

def curve(*keys):
    """A smooth function through (position, value) pairs, flat beyond the ends (monotone cubic, never overshoots)."""
    k = np.array(sorted(keys), float); x, y = k[:, 0], k[:, 1]; h = np.diff(x); d = np.diff(y) / h; m = np.zeros(len(x)); m[1:-1] = np.where(d[1:] * d[:-1] > 0, 2 * d[1:] * d[:-1] / np.where(d[1:] + d[:-1] == 0, 1, d[1:] + d[:-1]), 0); m[0], m[-1] = d[0], d[-1]
    def f(q):
        q = np.clip(np.asarray(q, float), x[0], x[-1]); i = np.clip(np.searchsorted(x, q, side='right') - 1, 0, len(h) - 1); t = (q - x[i]) / h[i]; t2, t3 = t * t, t * t * t
        return (2 * t3 - 3 * t2 + 1) * y[i] + (t3 - 2 * t2 + t) * h[i] * m[i] + (-2 * t3 + 3 * t2) * y[i + 1] + (t3 - t2) * h[i] * m[i + 1]
    return f
def ss(a, b, x): t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

class Coach:
    """silhouette: (z, y, corner radius, name) from the front lip to the rear lip. width(z, y): half width of the flank.
    crown: (name, bulge) how far the middle of the top surface stands proud there. edge: (name, radius) how round the meeting of the two is."""
    def __init__(s, silhouette, width, crown, edge):
        P = np.array(fillet([(p[0], p[1], p[2]) for p in silhouette], n=8)); q = [P[0]]
        for a, b in zip(P[:-1], P[1:]):
            n = max(1, int(np.linalg.norm(b - a) / .008)); q += [a + (b - a) * (i + 1) / n for i in range(n)]
        s.o = np.array(q); s.s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(s.o, axis=0), axis=1))]); t = np.gradient(s.o, s.s, axis=0)
        t = np.stack([np.convolve(np.pad(t[:, i], 2, 'edge'), np.ones(5) / 5, 'valid') for i in (0, 1)], 1); t /= np.linalg.norm(t, axis=1, keepdims=True); s.n = np.stack([t[:, 1], -t[:, 0]], 1)
        if s.n[len(s.n) // 2, 1] < 0: s.n *= -1
        an = np.unwrap(np.arctan2(s.n[:, 1], s.n[:, 0])); turn = np.concatenate([[0], np.cumsum(np.abs(np.diff(an)))]); s.bends = np.interp(np.arange(.12, turn[-1], .24), turn, s.s)      # where the top surface turns a corner
        s.width = width; s.at = {p[3]: float(s.s[np.argmin(np.linalg.norm(s.o - np.array(p[:2]), axis=1))]) for p in silhouette if len(p) > 3}
        s.crown = curve(*[(s.at[k], v) for k, v in crown]); s.edge = curve(*[(s.at[k], v) for k, v in edge]); s.flank = sg.Polygon(s.o).buffer(0)
    def out(s, q): return np.stack([np.interp(q, s.s, s.o[:, i]) for i in (0, 1)], -1)
    def nor(s, q): n = np.stack([np.interp(q, s.s, s.n[:, i]) for i in (0, 1)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
    def half(s, q): p = s.out(q); return s.width(p[..., 0], p[..., 1])
    def near(s, z, y): return float(s.s[np.argmin((s.o[:, 0] - z) ** 2 + (s.o[:, 1] - y) ** 2)])
    # ---- the two surfaces before their meeting is rounded
    def side0(s, p): return np.stack([s.width(p[:, 0], p[:, 1]), p[:, 1], p[:, 0]], -1)
    def top0(s, q, x): p = s.out(q); n = s.nor(q); w = s.width(p[:, 0], p[:, 1]); c = s.crown(q) * (1 - (x / w) ** 2); return np.stack([x, p[:, 1] + n[:, 1] * c, p[:, 0] + n[:, 0] * c], -1)
    @staticmethod
    def bez(A, E, C, t): t = t[:, None]; return (1 - t) ** 2 * A + 2 * t * (1 - t) * E + t * t * C
    def corner(s, q): r = s.edge(q); f = s.out(q); n = s.nor(q); w = s.width(f[:, 0], f[:, 1]); return s.side0(f - n * r[:, None]), s.side0(f), s.top0(q, w - r), r
    def side_p(s, p):
        i = np.concatenate([((c[:, None, :] - s.o[None, ::2, :]) ** 2).sum(-1).argmin(1) for c in np.array_split(p, 1 + len(p) // 4000)]) * 2
        k = np.clip(i, 1, len(s.o) - 2); tg = s.o[k + 1] - s.o[k - 1]; tg /= np.linalg.norm(tg, axis=1)[:, None]; q = np.clip(s.s[i] + ((p - s.o[i]) * tg).sum(1), 0, s.s[-1]); f = s.out(q); d = -((p - f) * s.nor(q)).sum(1); far = np.linalg.norm(p - f, axis=1); d = np.where(d > 0, far, d)      # negative just beyond the silhouette, so slopes stay true at the rim
        P = s.side0(p); A, E, C, r = s.corner(q); m = d < r; t = .5 * (1 - d / r); P[m] = s.bez(A, E, C, np.clip(t, 0, 1))[m]; return P
    def top_p(s, p):
        q, x = p[:, 0], p[:, 1]; w = s.half(q); ax = np.abs(x); P = s.top0(q, ax); A, E, C, r = s.corner(q); u = w - ax; m = u < r; t = .5 + .5 * u / r; P[m] = s.bez(A, E, C, np.clip(t, 0, 1))[m]; P[:, 0] *= np.where(x < 0, -1, 1); return P
    def map(s, face, p):
        """Points and outward normals for flat coordinates on 'side' or 'top'."""
        f = s.side_p if face == 'side' else s.top_p; e = 1.5e-3; P = f(p); u = f(p + [e, 0]) - f(p - [e, 0]); v = f(p + [0, e]) - f(p - [0, e]); n = np.cross(u, v); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-12
        if face == 'side': ref = np.tile([1., 0, 0], (len(p), 1))
        else: k = s.nor(p[:, 0]); ref = np.stack([p[:, 1] * .4, k[:, 1], k[:, 0]], -1)
        return P, n * np.where((n * ref).sum(1) < 0, -1, 1)[:, None]
    def strip(s, a, b, inset=0, n=60):
        """An outline on the top surface between two places on the silhouette, up to `inset` metres from the flank."""
        q = np.linspace(a, b, n); w = s.half(q) - inset; return sg.Polygon(np.concatenate([np.stack([q, w], -1), np.stack([q, -w], -1)[::-1]])).buffer(0)

def poly(p): return p if hasattr(p, 'geom_type') else sg.Polygon(p)
def rounded(p, r): return poly(p).buffer(-r, quad_segs=5).buffer(r, quad_segs=5)
def disc(z, y, r): return sg.Point(z, y).buffer(r, quad_segs=14)
def box2(z0, y0, z1, y1): return sg.box(min(z0, z1), min(y0, y1), max(z0, z1), max(y0, y1))

def raw(P, F, UV, N, group):
    """Numbers straight to a mesh, with its own flat coordinates and exact normals (0 where a face should be flat)."""
    F = F[:, [0, 2, 1]]      # Blender's space is the mirror of the game's
    me = bpy.data.meshes.new('p'); Q = np.stack([-P[:, 0], -P[:, 2], P[:, 1]], -1); M = np.stack([-N[:, 0], -N[:, 2], N[:, 1]], -1); me.from_pydata([tuple(p) for p in Q], [], [tuple(int(i) for i in f) for f in F])
    me.uv_layers.new(name='bake'); me.uv_layers['bake'].data.foreach_set('uv', UV[F.reshape(-1)].astype(np.float32).ravel()); me.shade_smooth(); me.update()
    c = M[F.reshape(-1)]; z = np.linalg.norm(c, axis=1) < .1; T = Q[F]; fn = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12; c[z] = np.repeat(fn, 3, 0)[z]; me.normals_split_custom_set([tuple(v) for v in c])
    o = link('p', me); o['flat'] = 1; o.data.materials.append(kit.material(Now.mat)); parts.append((o, Now.tiers, group)); return o

def sheet(C, face, shape, grid=.075, fold=.016, off=0, lines=(), mirror=None, edge=.045):
    """One pressed sheet: the outline laid on the body, its rim folded inward. off lifts it off the body.
    mirror: the group of the same sheet on the other flank ('side' faces only)."""
    shape = poly(shape).buffer(0); res = []
    for g in (shape.geoms if hasattr(shape, 'geoms') else [shape]):
        if g.area < 2e-5: continue
        g = shapely.segmentize(g.simplify(.0004), edge); pts, edges, rings = [], [], []
        for ring in [g.exterior] + list(g.interiors):
            c = np.array(ring.coords)[:-1]; b = len(pts); pts += list(map(tuple, c)); edges += [(b + i, b + (i + 1) % len(c)) for i in range(len(c))]; rings.append((b, len(c)))
        # rows of points where the body bends: beside the silhouette and along pressed lines
        rows = [np.array(l, float) for l in lines]; q = np.linspace(0, C.s[-1], max(8, int(C.s[-1] / .06)))
        for k in (.34, .67, 1.0):
            r = C.edge(q) * k
            if face == 'side': rows.append(C.out(q) - C.nor(q) * r[:, None])
            else: rows += [np.stack([q, C.half(q) - r], -1), np.stack([q, r - C.half(q)], -1)]
        if face == 'top': rows += [np.stack([np.full(21, b), np.linspace(-1, 1, 21) * (C.half(b) - .055)], -1) for b in C.bends]
        inner = prep(g.buffer(-.006))
        for l in rows:      # kept as edges, so the bend is a clean fold and not a zigzag
            last = None
            for p in l:
                if not inner.contains(sg.Point(p)): last = None; continue
                pts.append(tuple(p)); n = len(pts) - 1
                if last is not None and inner.contains(sg.LineString([pts[last], p])): edges.append((last, n))
                last = n
        x0, y0, x1, y1 = g.bounds; far = prep(g.buffer(-grid * .45)); j = 0; y = y0 + grid * .5
        while y < y1: pts += [(x, y) for x in np.arange(x0 + grid * (.5 + .5 * (j % 2)), x1, grid) if far.contains(sg.Point(x, y))]; y += grid * .87; j += 1
        V, _, F, orig, _, _ = delaunay_2d_cdt([Vector(p) for p in pts], edges, [], 0, 1e-6); V = np.array([tuple(v) for v in V]); F = np.array([list(f) for f in F if len(f) == 3]); F = F[shapely.contains_xy(g.buffer(1e-6), *V[F].mean(1).T)]
        first = {o: i for i, os_ in enumerate(orig) for o in os_}; P, N = C.map(face, V); P = P + N * off
        n = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); bad = (n * N[F].mean(1)).sum(1) < 0; F[bad] = F[bad][:, [0, 2, 1]]; Vs, Ns, UV, Fs, m = [P], [N], [V.copy()], [F], len(P)
        for b, c in rings if fold else ():
            i = np.array([first[b + k] for k in range(c)]); d = np.roll(V[i], -1, 0) - np.roll(V[i], 1, 0); d = np.stack([d[:, 1], -d[:, 0]], -1); d /= np.linalg.norm(d, axis=1, keepdims=True) + 1e-9     # d: away from the sheet, in the flat
            h = int(np.argmax(np.linalg.norm(np.roll(V[i], -1, 0) - V[i], axis=1))); mid = (V[i[h]] + V[i[(h + 1) % c]]) / 2
            if shapely.contains_xy(g, *(mid + d[h] * .002)): d = -d
            k = np.arange(c); a, z = k, (k + 1) % c; Q = np.concatenate([P[i], P[i] - N[i] * fold]); f = np.concatenate([np.stack([a, z, z + c], -1), np.stack([a, z + c, a + c], -1)])
            away = C.map(face, (mid + d[h] * .01)[None])[0][0] - C.map(face, mid[None])[0][0]; t = f[h]
            if np.cross(Q[t[1]] - Q[t[0]], Q[t[2]] - Q[t[0]]) @ away < 0: f = f[:, [0, 2, 1]]
            Vs.append(Q); Ns.append(np.zeros_like(Q)); UV.append(np.concatenate([V[i] + d * .0004, V[i] + d * (fold + .0004)])); Fs.append(f + m); m += 2 * c
        P, U, F, N = map(np.concatenate, (Vs, UV, Fs, Ns)); res.append(raw(P, F, U, N, Now.group))
        if mirror: res.append(raw(P * [-1, 1, 1], F[:, [0, 2, 1]], U * [-1, 1], N * [-1, 1, 1], mirror))
    return res

def sweep(path, section, up=(0, 1, 0), caps=True, sub=4, smooth=32):
    """Draws a section (outward, up) along a path; outward is to the right of travel seen from above."""
    P = [Vector(p) for p in path]
    if sub:
        q = []
        for i in range(len(P) - 1):
            a, b, c, d = P[max(i - 1, 0)], P[i], P[i + 1], P[min(i + 2, len(P) - 1)]
            for k in range(sub): t = k / sub; q.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
        P = q + [P[-1]]
    bm = bmesh.new(); rings = []; U = Vector(up); n = len(section)
    for i, p in enumerate(P):
        t = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); o = U.cross(t).normalized(); v = t.cross(o); rings.append([bm.verts.new(B(p + o * a + v * b)) for a, b in section])
    for a, b in zip(rings, rings[1:]):
        for i in range(n): j = (i + 1) % n; bm.faces.new([a[i], a[j], b[j], b[i]])
    if caps: bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    return keep(from_bm(bm), smooth)
def into(group): Now.group = group

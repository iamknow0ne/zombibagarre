"""Small mesh kit shared by the town tools. World: x east, y up, z north, metres. 2D points are (x, z).
Grown out of Pave's Tools/geo_lib.py and geo_kit.py."""
import math, struct
import numpy as np, shapely, mapbox_earcut as ec
from shapely.geometry import Polygon
from shapely.geometry.polygon import orient

TILE = 45.          # ground meshes are cut into squares this wide, so the camera can skip what it does not see
FULL = [(0, 0), (1, 0), (1, 1), (0, 1)]
K0 = (0, 0, 0)


def polys(g):
    if g is None or g.is_empty: return []
    if g.geom_type == 'Polygon': return [g]
    return [p for q in getattr(g, 'geoms', []) for p in polys(q)]


def lines(g):
    if g is None or g.is_empty: return []
    if g.geom_type in ('LineString', 'LinearRing'): return [g]
    return [p for q in getattr(g, 'geoms', []) for p in lines(q)]


def finer(p, step):
    """Adds points along the outline. (GEOS has its own, which sometimes loses the polygon.)"""
    def ring(r):
        c = np.asarray(r.coords)[:, :2]; out = []
        for a, b in zip(c[:-1], c[1:]):
            n = max(1, int(np.ceil(np.hypot(*(b - a)) / step - 1e-6))); out += [a + (b - a) * k / n for k in range(n)]
        return out
    return Polygon(ring(p.exterior), [ring(h) for h in p.interiors])


def triangulate(p):
    rings = [np.asarray(p.exterior.coords)[:-1]] + [np.asarray(h.coords)[:-1] for h in p.interiors]
    v = np.concatenate(rings)[:, :2]; ends = np.cumsum([len(r) for r in rings]).astype(np.uint32)
    return v, ec.triangulate_float64(v, ends).reshape(-1, 3)


class Bag:
    """Triangles grouped by (tile, material), and placed objects."""
    def __init__(s): s.d = {}; s.inst = {}

    def add(s, mat, V, N, U, T, key=None):
        V = np.asarray(V, np.float32); c = key if key is not None else V.mean(0)
        L = s.d.setdefault((int(c[0] // TILE), int(c[2] // TILE), mat), [[], [], [], [], 0])
        L[0].append(V); L[1].append(np.asarray(N, np.float32)); L[2].append(np.asarray(U, np.float32))
        L[3].append(np.asarray(T, np.int32).reshape(-1, 3) + L[4]); L[4] += len(V)

    def quad(s, mat, a, b, c, d, n, uv=None, key=None):
        """a, b, c, d round the face; n is the way it faces. uv defaults to metres along the face."""
        P = np.array([a, b, c, d], float); n = np.asarray(n, float)
        if uv is None:
            u = P[1] - P[0]; lu = np.linalg.norm(u) or 1; w = P[3] - P[0]; lw = np.linalg.norm(w) or 1
            o = P[0] @ (u / lu); q = P[0][1] if abs(w[1]) > .01 else P[0] @ (w / lw); uv = [(o, q), (o + lu, q), (o + lu, q + lw), (o, q + lw)]
        T = [[0, 1, 2], [0, 2, 3]]
        if np.cross(P[1] - P[0], P[2] - P[0]) @ n < 0: T = [[0, 2, 1], [0, 3, 2]]
        s.add(mat, P, np.tile(n / np.linalg.norm(n), (4, 1)), uv, T, key)

    def flat(s, mat, p, height, cell=3., seg=1., key=None):
        """A polygon laid on a height function, cut into cells so that it follows the slope."""
        got = []                                    # (points, triangles) of every cell; heights are worked out once for all of them
        for q in polys(p):
            if q.area < .004: continue
            if cell and max(q.bounds[2] - q.bounds[0], q.bounds[3] - q.bounds[1]) > cell:
                x0, y0, x1, y1 = q.bounds; gx = np.arange(np.floor(x0 / cell), np.ceil(x1 / cell)) * cell; gy = np.arange(np.floor(y0 / cell), np.ceil(y1 / cell)) * cell
                A, B = [k.ravel() for k in np.meshgrid(gx, gy)]; bx = shapely.box(A, B, A + cell, B + cell); shapely.prepare(q)
                inn = shapely.contains_properly(q, bx); hit = shapely.intersects(q, bx) & ~inn
                parts = list(bx[inn]) + list(shapely.intersection(q, bx[hit]))
            else: parts = [q]
            for z in (z for g in parts for z in polys(g)):
                if z.area < .002: continue
                if seg: z = finer(z, seg)
                v, t = triangulate(z)
                if len(t): got.append((v, t))
        if not got: return
        W = np.concatenate([v for v, _ in got]); X, Y = W[:, 0], W[:, 1]; e = .15; H = height(X, Y); hx = (height(X + e, Y) - height(X - e, Y)) / (2 * e); hy = (height(X, Y + e) - height(X, Y - e)) / (2 * e)
        VN = np.stack([-np.clip(hx, -.2, .2), np.ones(len(W)), -np.clip(hy, -.2, .2)], 1); VN /= np.linalg.norm(VN, axis=1, keepdims=True); PP = np.stack([X, H, Y], 1); o = 0
        for v, t in got:
            P, vn = PP[o:o + len(v)], VN[o:o + len(v)]; o += len(v); nn = np.cross(P[t[:, 1]] - P[t[:, 0]], P[t[:, 2]] - P[t[:, 0]]); down = nn[:, 1] < 0; t = t.copy(); t[down] = t[down][:, [0, 2, 1]]; s.add(mat, P, vn, v, t, key)

    def wall(s, mat, pts, lo, hi, out=1, key=None):
        """Upright strip under a 2D line. lo, hi: functions or numbers. out=1 faces right of travel."""
        p = np.asarray(pts, float)[:, :2]; f = lambda h: h(p[:, 0], p[:, 1]) if callable(h) else np.full(len(p), float(h))
        a, b = f(lo), f(hi); L = 0
        for i in range(len(p) - 1):
            d = p[i + 1] - p[i]; l = np.hypot(*d)
            if l < .003: continue
            n = np.array([d[1], 0, -d[0]]) / l * out
            P = [(p[i][0], a[i], p[i][1]), (p[i + 1][0], a[i + 1], p[i + 1][1]), (p[i + 1][0], b[i + 1], p[i + 1][1]), (p[i][0], b[i], p[i][1])]
            s.quad(mat, *P, n, [(L, a[i]), (L + l, a[i + 1]), (L + l, b[i + 1]), (L, b[i])], key); L += l

    def prism(s, mat, p, lo, hi, top=None, key=None, cell=3.):
        """Solid block with footprint p."""
        for q in polys(p):
            q = orient(q, 1.); s.flat(top or mat, q, hi if callable(hi) else (lambda x, y: np.full(len(x), float(hi))), cell, 1., key)
            for r in [q.exterior, *q.interiors]: s.wall(mat, shapely.segmentize(r, 2.).coords, lo, hi, 1, key)

    def box(s, mat, c, ax, sx, sy, sz, key=None, skip=''):
        """Box standing on c (bottom centre), ax = 2D unit direction of its x side."""
        c = np.asarray(c, float); X = np.array([ax[0], 0, ax[1]]); Z = np.array([-ax[1], 0, ax[0]]); Y = np.array([0, 1., 0]); X2, Z2 = X * sx / 2, Z * sz / 2; k = c if key is None else key
        q = lambda n, a, b, cc, d: s.quad(mat, a, b, cc, d, n, None, k)
        if 't' not in skip: q(Y, c - X2 - Z2 + Y * sy, c + X2 - Z2 + Y * sy, c + X2 + Z2 + Y * sy, c - X2 + Z2 + Y * sy)
        if 'd' not in skip: q(-Y, c - X2 - Z2, c + X2 - Z2, c + X2 + Z2, c - X2 + Z2)
        for n, h, w in ((Z, Z2, X2), (-Z, -Z2, X2), (X, X2, Z2), (-X, -X2, Z2)): q(n, c + h - w, c + h + w, c + h + w + Y * sy, c + h - w + Y * sy)

    def arrays(s, k): return [np.concatenate(a) for a in s.d[k][:4]]

    def save(s, path):
        with open(path, 'wb') as f:
            f.write(struct.pack('<i', len(s.d))); n = 0
            for k in sorted(s.d):
                V, N, U, T = s.arrays(k); n += len(T); b = k[2].encode()
                f.write(struct.pack('<iii', k[0], k[1], len(b)) + b + struct.pack('<ii', len(V), len(T) * 3) + blob(V, N, U, T))
        return len(s.d), n


def blob(V, N, U, T): return V.astype('<f4').tobytes() + N.astype('<f4').tobytes() + U.astype('<f4').tobytes() + T.astype('<i4').tobytes()


class Part(Bag):
    """One object of the kit, built round its own origin. Fronts face -z, x runs along the wall."""
    def bx(s, mat, x, y, z, sx, sy, sz, skip='', yaw=0):
        a = math.radians(yaw); s.box(mat, (x, y, z), (math.cos(a), math.sin(a)), sx, sy, sz, K0, skip)

    def raw(s, mat, V, N, U, T):
        """Adds triangles, turned so that they face along their normals."""
        V, N, T = np.asarray(V, float), np.asarray(N, float), np.asarray(T, int).reshape(-1, 3).copy()
        f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); bad = np.einsum('ij,ij->i', f, N[T].sum(1)) < 0
        T[bad] = T[bad][:, [0, 2, 1]]; s.add(mat, V, N, U, T, K0)

    def grid(s, mat, P, U=None, flip=False, closed=False):
        """A bent sheet: P is (rows, columns, 3). Smooth normals from its own shape. U defaults to metres."""
        P = np.asarray(P, float); r, c = P.shape[:2]
        du, dv = np.gradient(P, axis=1), np.gradient(P, axis=0)
        if closed: du[:, 0] = du[:, -1] = (P[:, 1] - P[:, -2]) / 2
        N = np.cross(dv, du); N /= np.linalg.norm(N, axis=2, keepdims=True) + 1e-9
        if flip: N = -N
        if U is None:
            a = np.concatenate([np.zeros((r, 1)), np.cumsum(np.linalg.norm(np.diff(P, axis=1), axis=2), 1)], 1); b = np.concatenate([np.zeros((1, c)), np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=2), 0)], 0); U = np.dstack([a.mean(0, keepdims=True).repeat(r, 0), b])
        i = np.arange(r * c).reshape(r, c); T = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[:-1, :-1], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 3)
        s.raw(mat, P.reshape(-1, 3), N.reshape(-1, 3), np.asarray(U).reshape(-1, 2), T)

    def lathe(s, mat, prof, n=16, c=(0, 0), start=0., turn=2 * np.pi):
        th = np.linspace(start, start + turn, n + 1); L = 0
        for (r0, y0), (r1, y1) in zip(prof[:-1], prof[1:]):
            dr, dy = r1 - r0, y1 - y0; l = math.hypot(dr, dy)
            if l < 1e-6: continue
            V, N, U = [], [], []
            for r, y, v in ((r0, y0, L), (r1, y1, L + l)):
                for t in th: V.append((c[0] + r * np.cos(t), y, c[1] + r * np.sin(t))); N.append((np.cos(t) * dy / l, -dr / l, np.sin(t) * dy / l)); U.append((t * max(r0, r1), v))
            k = n + 1; T = [q for i in range(n) for q in ([i, i + k, i + 1], [i + 1, i + k, i + k + 1])]
            T = np.array(T); V = np.array(V); f = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); bad = np.einsum('ij,ij->i', f, np.array(N)[T[:, 0]]).sum() < 0
            s.add(mat, V, N, U, T[:, [0, 2, 1]] if bad else T, K0); L += l

    def tube(s, mat, path, r, n=8, uv=1.):
        P = np.array(path, float); r = np.broadcast_to(np.asarray(r, float), (len(P),)); th = np.linspace(0, 2 * np.pi, n + 1)
        D = np.gradient(P, axis=0); D /= np.linalg.norm(D, axis=1, keepdims=True) + 1e-9; up = np.array([0, 1., 0]) if abs(D[0][1]) < .9 else np.array([1., 0, 0]); V, N, U = [], [], []; L = 0
        for i in range(len(P)):
            a = np.cross(up, D[i]); a /= np.linalg.norm(a) + 1e-9; b = np.cross(D[i], a); up = b
            if i: L += np.linalg.norm(P[i] - P[i - 1])
            for t in th: d = a * np.cos(t) + b * np.sin(t); V.append(P[i] + d * r[i]); N.append(d); U.append((t / (2 * np.pi) * uv, L))
        k = n + 1; T = [q for i in range(len(P) - 1) for j in range(n) for q in ([i * k + j, i * k + j + 1, (i + 1) * k + j], [i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j])]
        s.raw(mat, V, N, U, T)

    def card(s, mat, a, b, c, d, uv=FULL, two=True):
        n = np.cross(np.subtract(b, a), np.subtract(d, a)); n = n / np.linalg.norm(n); s.quad(mat, a, b, c, d, n, uv, K0)
        if two: s.quad(mat, a, b, c, d, -n, uv, K0)

    def slab(s, mat, pts, y0, y1):
        """Upright-sided block over a 2D outline (x, z)."""
        s.prism(mat, Polygon(pts), y0, y1, None, K0, 0)

    def plate(s, mat, pts, z0, z1):
        """Block cut from an outline seen from the front (x, y), between two depths."""
        q = orient(Polygon(pts), 1.); v, t = triangulate(q)
        for z, n in ((z0, -1), (z1, 1)): s.raw(mat, np.c_[v, np.full(len(v), z)], np.tile((0, 0, n), (len(v), 1)), v, t)
        for ring in [q.exterior, *q.interiors]:
            c = np.asarray(ring.coords)
            for a, b in zip(c[:-1], c[1:]):
                d = b - a; l = np.hypot(*d)
                if l > 1e-5: s.quad(mat, (*a, z0), (*b, z0), (*b, z1), (*a, z1), (d[1], -d[0], 0), None, K0)

    def place(s, other, x=0, y=0, z=0, yaw=0, scale=1.):
        """Copies another part into this one."""
        a = math.radians(yaw); R = np.array([[math.cos(a), 0, math.sin(a)], [0, 1, 0], [-math.sin(a), 0, math.cos(a)]])
        for k in other.d:
            V, N, U, T = other.arrays(k); s.add(k[2], (V * scale) @ R.T + (x, y, z), N @ R.T, U, T, K0)


def save_kit(parts, path):
    n = 0
    with open(path, 'wb') as f:
        f.write(struct.pack('<i', len(parts)))
        for name, o in parts.items():
            b = name.encode(); f.write(struct.pack('<i', len(b)) + b + struct.pack('<i', len(o.d)))
            for k in sorted(o.d):
                V, N, U, T = o.arrays(k); b = k[2].encode(); n += len(T); f.write(struct.pack('<i', len(b)) + b + struct.pack('<ii', len(V), len(T) * 3) + blob(V, N, U, T))
    return len(parts), n

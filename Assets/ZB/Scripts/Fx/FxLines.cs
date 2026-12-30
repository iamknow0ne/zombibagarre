using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Flat shapes with a direction of their own, rebuilt every frame into one mesh per material:
// muzzle flashes, tracers, thrown blood, electric arcs, the path of a blade, dust rings.
namespace ZB
{
    public class FxLines : MonoBehaviour
    {
        static FxLines I;

        // ---------- one growing mesh per material ----------
        class Batch
        {
            public readonly Mesh mesh = new Mesh(); public Material mat; readonly Vector3[] p; readonly Vector4[] uv; readonly Color32[] c; public int n; readonly int most; bool shown;
            static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 4000);
            public Batch(Material m, int quads)
            {
                mat = m; most = quads * 4; p = new Vector3[most]; uv = new Vector4[most]; c = new Color32[most]; var t = new int[quads * 6];
                for (int i = 0; i < quads; i++) { int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3; }
                mesh.MarkDynamic(); mesh.indexFormat = most > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetVertices(p); mesh.SetUVs(0, uv); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.bounds = Everywhere;
            }
            public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector4 ua, Vector4 ub, Vector4 ud, Vector4 ue, Color32 ca, Color32 cb)   // a b the start edge, d e the end edge
            {
                if (n + 4 > most) return; p[n] = a; p[n + 1] = b; p[n + 2] = d; p[n + 3] = e; uv[n] = ua; uv[n + 1] = ub; uv[n + 2] = ud; uv[n + 3] = ue; c[n] = ca; c[n + 1] = ca; c[n + 2] = cb; c[n + 3] = cb; n += 4;
            }
            int drawn;
            public void Draw()
            {
                if (n == 0 && !shown) return;
                for (int i = n; i < drawn; i++) p[i] = Vector3.zero;       // fold away what is no longer used
                int k = Mathf.Max(n, drawn); mesh.SetVertices(p, 0, most); mesh.SetUVs(0, uv, 0, most); mesh.SetColors(c, 0, most); mesh.bounds = Everywhere; drawn = n; shown = n > 0;
                if (n > 0) { var rp = new RenderParams(mat) { worldBounds = Everywhere, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }; Graphics.RenderMesh(rp, mesh, 0, Matrix4x4.identity); }
                n = 0;
            }
        }
        Batch flash, blood, streak, arc, blade, ring;

        public static void Begin(Transform parent)
        {
            var g = new GameObject("lines"); g.transform.SetParent(parent, false); I = g.AddComponent<FxLines>();
            Material M(string n) => Resources.Load<Material>("Fx/fx_" + n);
            I.flash = new Batch(M("flash"), 64); I.blood = new Batch(M("spurt"), 128); I.streak = new Batch(M("tracer"), 128); I.arc = new Batch(M("arc"), 1400); I.blade = new Batch(M("blade"), 400); I.ring = new Batch(M("ring"), 16);
        }

        // ---------- muzzle flashes and thrown blood: a picture laid along a direction, turned to face the eye ----------
        struct Card { public Vector3 at, along, drift; public float size, t, life, aspect; public int row, kind, col; public bool flip; public Color32 c; }
        const int Cards = 96; readonly Card[] cards = new Card[Cards]; int nextCard;

        /// form: 0 rifle with a brake, 1 plain, 2 shotgun, 3 revolver
        public static void Muzzle(Vector3 p, Vector3 d, float size, int form, Color c)
        {
            I?.Put(new Card { at = p, along = d.normalized, size = size, life = .050f, row = form, col = Random.Range(0, 8), kind = 0, flip = Random.value < .5f, c = c }); I?.Put(new Card { at = p + d * size * .10f, along = d.normalized, size = size * .62f, life = .042f, row = form + 4, col = Random.Range(0, 8), kind = 1, flip = Random.value < .5f, c = c });
        }
        public static void Spurt(Vector3 p, Vector3 d, float size, float life, Vector3 drift, Color c)
        {
            I?.Put(new Card { at = p, along = d.normalized, size = size, life = life, row = Random.Range(0, 8), kind = 2, flip = Random.value < .5f, drift = drift, c = c });
        }
        void Put(Card k) { cards[nextCard] = k; nextCard = (nextCard + 1) % Cards; }

        void DrawCards(Vector3 eye, float dt)
        {
            for (int i = 0; i < Cards; i++)
            {
                ref var k = ref cards[i]; if (k.life <= 0) continue; float u = k.t / k.life; if (u >= 1) { k.life = 0; continue; }
                int col = k.kind == 2 ? Mathf.Min(7, (int)(u * 8)) : k.col;
                float x0 = col / 8f, y1 = 1 - k.row / 8f, y0 = y1 - 1 / 8f, x1 = x0 + 1 / 8f; if (k.flip) (y0, y1) = (y1, y0);
                Vector3 at = k.at + k.drift * k.t + (k.kind == 2 ? Vector3.down * 2.6f * k.t * k.t : Vector3.zero), view = (at - eye).normalized; var c = k.c; if (k.kind != 2) c.a = (byte)(c.a * (1 - u * .75f));
                if (k.kind == 1)
                {   // seen from the front the gas is a star; it fades out when looked at from the side
                    float face = Mathf.Abs(Vector3.Dot(view, k.along)); c.a = (byte)(c.a * Mathf.Clamp01(face * 1.5f - .35f)); if (c.a > 2) { var r = Vector3.Cross(k.along, Vector3.up).normalized * k.size * .5f; var w = Vector3.Cross(r, k.along); Tile(flash, at - r - w, at + r - w, at + r + w, at - r + w, x0, x1, y0, y1, c); }
                }
                else
                {
                    var side = Vector3.Cross(k.along, view); float l = side.magnitude; if (l < .03f) side = Vector3.Cross(k.along, Vector3.up); side = side.normalized * k.size * .5f; var len = k.along * k.size; var a = at - k.along * k.size * (k.kind == 0 ? .055f : .06f);
                    Tile(k.kind == 0 ? flash : blood, a - side, a + len - side, a + len + side, a + side, x0, x1, y0, y1, c);
                    // a second sheet crossed with the first keeps its body when looked at along the barrel
                    if (k.kind == 0) { var up = Vector3.Cross(side.normalized, k.along) * k.size * .5f; Tile(flash, a - up, a + len - up, a + len + up, a + up, x0, x1, y0, y1, new Color32(c.r, c.g, c.b, (byte)(c.a / 2))); }
                }
                k.t += dt;
            }
        }
        static void Tile(Batch b, Vector3 p00, Vector3 p10, Vector3 p11, Vector3 p01, float x0, float x1, float y0, float y1, Color32 c)
        {
            b.Quad(p00, p10, p11, p01, new Vector4(x0, y0), new Vector4(x1, y0), new Vector4(x1, y1), new Vector4(x0, y1), c, c);
        }

        // ---------- tracers ----------
        struct Shot { public Vector3 a, d; public float len, t, speed, width, tail; public Color32 c; }
        readonly Shot[] shots = new Shot[64]; int nextShot;
        public static void Tracer(Vector3 a, Vector3 b, Color c, float width = .022f, float tail = 3.2f, float speed = 210)
        {
            if (!I) return; var d = b - a; float l = d.magnitude; if (l < .4f) return;
            I.shots[I.nextShot] = new Shot { a = a, d = d / l, len = l, speed = speed, width = width, tail = tail, c = c, t = .0001f }; I.nextShot = (I.nextShot + 1) % I.shots.Length;
        }
        void DrawShots(Vector3 eye, float dt)
        {
            for (int i = 0; i < shots.Length; i++)
            {
                ref var s = ref shots[i]; if (s.t <= 0) continue; s.t += dt; float head = Mathf.Min(s.len, s.t * s.speed), back = Mathf.Max(0, s.t * s.speed - s.tail); if (back >= s.len) { s.t = 0; continue; }
                Strip(streak, s.a + s.d * back, s.a + s.d * head, s.width, eye, s.c);
            }
        }
        static void Strip(Batch b, Vector3 p, Vector3 q, float w, Vector3 eye, Color32 c)
        {   // never thinner than about a pixel and a half, so far streaks do not crawl
            float dp = Vector3.Distance(p, eye), dq = Vector3.Distance(q, eye); var s = Vector3.Cross(q - p, (p + q) * .5f - eye).normalized; var sp = s * Mathf.Max(w, dp * .0011f); var sq = s * Mathf.Max(w, dq * .0011f);
            b.Quad(p - sp, p + sp, q + sq, q - sq, new Vector4(0, 0), new Vector4(1, 0), new Vector4(1, 1), new Vector4(0, 1), c, c);
        }

        // ---------- electric arcs ----------
        struct Bolt { public Vector3 a, b; public float t, life, width, wild; public int seed, forks; public Color c; }
        readonly Bolt[] bolts = new Bolt[24]; int nextBolt; static readonly Vector3[] path = new Vector3[33];
        public static void Arc(Vector3 a, Vector3 b, float life, float width, float wild, int forks, Color c)
        {
            if (!I) return; I.bolts[I.nextBolt] = new Bolt { a = a, b = b, life = life, width = width, wild = wild, forks = forks, seed = Random.Range(0, 9999), c = c }; I.nextBolt = (I.nextBolt + 1) % I.bolts.Length;
        }
        void DrawBolts(Vector3 eye, float dt)
        {
            for (int i = 0; i < bolts.Length; i++)
            {
                ref var k = ref bolts[i]; if (k.life <= 0) continue; float u = k.t / k.life; if (u >= 1) { k.life = 0; continue; }
                // it strikes a new way several times, each fainter than the last
                int beat = (int)(k.t / .045f); float since = k.t - beat * .045f; float lit = Mathf.Pow(1 - u, 1.3f) * Mathf.Lerp(1, .35f, since / .045f); var r = new FxRandom((uint)(k.seed + beat * 77)); Fork(k.a, k.b, k.width, k.wild, k.forks, k.c * lit, eye, ref r); k.t += dt;
            }
        }
        void Fork(Vector3 a, Vector3 b, float w, float wild, int forks, Color c, Vector3 eye, ref FxRandom r)
        {
            int n = forks > 0 ? 32 : 16; float L = Vector3.Distance(a, b); var d = (b - a) / Mathf.Max(L, .01f); var x = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(d, x);
            path[0] = a; path[n] = b;
            for (int s = n; s > 1; s /= 2) { float amp = wild * L * s / n * .28f; for (int j = 0; j < n; j += s) path[j + s / 2] = (path[j] + path[j + s]) * .5f + x * (r.Next() - .5f) * amp + y * (r.Next() - .5f) * amp; }
            var col = (Color32)Clamp(c);
            for (int j = 0; j < n; j++) Strip(arc, path[j], path[j + 1] + (path[j + 1] - path[j]) * .08f, w * Mathf.Lerp(1, .55f, (float)j / n), eye, col);
            if (forks <= 0) return;
            int i0 = 4 + (int)(r.Next() * 10), i1 = 14 + (int)(r.Next() * 12); Vector3 p0 = path[i0], p1 = path[i1];
            for (int f = 0; f < forks; f++) { var p = f % 2 == 0 ? p0 : p1; var to = p + (d * (.4f + r.Next()) + x * (r.Next() - .5f) * 2.2f + y * (r.Next() - .5f) * 2.2f).normalized * L * (.16f + r.Next() * .24f); Fork(p, to, w * .5f, wild * 1.25f, 0, c * .55f, eye, ref r); }
        }
        static Color Clamp(Color c) { return new Color(Mathf.Min(c.r, 1), Mathf.Min(c.g, 1), Mathf.Min(c.b, 1), 1); }

        // ---------- the path of a blade ----------
        public class Trail { public Transform hilt, tip; public bool on; public float heat, strength = 1; public Color c = new Color(.82f, .86f, .90f); internal readonly Vector3[] h = new Vector3[Keep], t = new Vector3[Keep]; internal readonly float[] at = new float[Keep]; internal int n; internal float seed; }
        const int Keep = 14; const float TrailLife = .11f; static readonly List<Trail> trails = new List<Trail>();
        public static Trail Follow(Transform hilt, Transform tip) { var k = new Trail { hilt = hilt, tip = tip, seed = Random.value * 50 }; trails.Add(k); return k; }
        void DrawTrails()
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var k = trails[i]; if (!k.tip) { trails.RemoveAt(i); continue; }
                float now = Time.time; while (k.n > 0 && now - k.at[k.n - 1] > TrailLife) k.n--;
                if (k.on && (k.n == 0 || (k.t[0] - k.tip.position).sqrMagnitude > .0009f)) { int m = Mathf.Min(k.n, Keep - 1); for (int j = m; j > 0; j--) { k.h[j] = k.h[j - 1]; k.t[j] = k.t[j - 1]; k.at[j] = k.at[j - 1]; } k.h[0] = k.hilt.position; k.t[0] = k.tip.position; k.at[0] = now; k.n = m + 1; }
                if (k.n < 3) continue;
                float path_ = 0; for (int j = 1; j < k.n; j++) path_ += Vector3.Distance(k.t[j], k.t[j - 1]); float speed = path_ / Mathf.Max(.02f, now - k.at[k.n - 1]); float a = Mathf.Clamp01((speed - 4) / 9) * k.strength; if (a <= .01f) continue;
                Color32 c = new Color(k.c.r, k.c.g, k.c.b, a); const int Cut = 3;
                for (int j = 0; j < k.n - 1; j++) for (int s = 0; s < Cut; s++)
                {   // rounded between the frames, so fast cuts stay curved
                    float u0 = j + (float)s / Cut, u1 = j + (float)(s + 1) / Cut; Vector3 h0 = Curve(k.h, k.n, u0), h1 = Curve(k.h, k.n, u1), t0 = Curve(k.t, k.n, u0), t1 = Curve(k.t, k.n, u1); float x0 = 1 - u0 / (k.n - 1), x1 = 1 - u1 / (k.n - 1);
                    blade.Quad(h1, h0, t0, t1, new Vector4(x1, 0, k.seed, k.heat), new Vector4(x0, 0, k.seed, k.heat), new Vector4(x0, 1, k.seed, k.heat), new Vector4(x1, 1, k.seed, k.heat), c, c);
                }
            }
        }
        static Vector3 Curve(Vector3[] p, int n, float u)
        {
            int i = Mathf.Min((int)u, n - 2); float t = u - i; Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, n - 1)]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
        }

        // ---------- rings of dust ----------
        struct Ring { public Vector3 at; public float t, life, size; public Color32 c; }
        readonly Ring[] rings = new Ring[8]; int nextRing;
        public static void Wave(Vector3 p, float size, float life, Color c) { if (!I) return; I.rings[I.nextRing] = new Ring { at = p, size = size, life = life, c = c }; I.nextRing = (I.nextRing + 1) % I.rings.Length; }
        void DrawRings(float dt)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                ref var k = ref rings[i]; if (k.life <= 0) continue; float u = k.t / k.life; if (u >= 1) { k.life = 0; continue; } k.t += dt;
                float r = k.size * (1 - Mathf.Pow(1 - u, 2.6f)); var c = k.c; c.a = (byte)(c.a * (1 - u) * (1 - u)); Vector3 x = Vector3.right * r, z = Vector3.forward * r, p = k.at + Vector3.up * .08f;
                ring.Quad(p - x - z, p + x - z, p + x + z, p - x + z, new Vector4(0, 0), new Vector4(1, 0), new Vector4(1, 1), new Vector4(0, 1), c, c);
            }
        }

        void LateUpdate()
        { using var part_ = GameDev.Within("fxlines late");
            var cam = Camera.main; if (!cam) return; using var meter = Fx.Meter.Auto(); var eye = cam.transform.position; float dt = Time.deltaTime;
            DrawCards(eye, dt); DrawShots(eye, dt); DrawBolts(eye, dt); DrawTrails(); DrawRings(dt);
            flash.Draw(); blood.Draw(); streak.Draw(); arc.Draw(); blade.Draw(); ring.Draw();
        }
        public static void Clear() { if (!I) return; System.Array.Clear(I.cards, 0, Cards); System.Array.Clear(I.shots, 0, I.shots.Length); System.Array.Clear(I.bolts, 0, I.bolts.Length); System.Array.Clear(I.rings, 0, I.rings.Length); }
    }

    // A tiny repeatable random, so a bolt keeps its shape between two frames.
    public struct FxRandom
    {
        uint s; public FxRandom(uint seed) { s = seed * 747796405u + 2891336453u; }
        public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; }
    }
}

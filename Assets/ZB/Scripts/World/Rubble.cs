using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB
{
    // Everything that flies off and lies about afterwards. Big pieces are pooled rigid bodies; crumbs and glass are drawn in one go and bounce by hand.
    public class Rubble : MonoBehaviour
    {
        const int Bodies = 170, Crumbs = 1400; static Rubble I;
        class Block { public GameObject g; public MeshFilter f; public MeshRenderer r; public BoxCollider c; public Rigidbody b; public float age; public bool live; }
        readonly List<Block> blocks = new(); int next;
        struct Crumb { public Vector3 p, v, axis; public float spin, size, floor; public bool rest; }
        class Swarm { public Mesh mesh; public Material mat; public readonly Crumb[] c = new Crumb[Crumbs]; public readonly Matrix4x4[] m = new Matrix4x4[Crumbs]; public readonly Quaternion[] q = new Quaternion[Crumbs]; public int head, count, moving; public Bounds b; }
        Swarm glass, stone, wood; static Mesh[] stones, planks; static readonly string[] stoneMats = { "brique", "gravats", "pignon", "gravats" };

        public static void Begin(Transform parent)
        {
            if (I) Destroy(I.gameObject); I = new GameObject("rubble").AddComponent<Rubble>(); I.transform.SetParent(parent, false); if (stones == null || !stones[0]) { stones = new Mesh[5]; for (int i = 0; i < 5; i++) stones[i] = Stone(i + 3, .38f); planks = new Mesh[2]; for (int i = 0; i < 2; i++) planks[i] = Plank(i); }
            for (int i = 0; i < Bodies; i++) I.blocks.Add(I.NewBlock());
            I.glass = new Swarm { mesh = Shard(), mat = Kit.Mat("verre_clair") }; I.stone = new Swarm { mesh = stones[1], mat = Kit.Mat("gravats") }; I.wood = new Swarm { mesh = planks[0], mat = Kit.Mat("bois") };
        }
        Block NewBlock()
        {
            var g = new GameObject("block") { layer = Layer.Debris }; g.transform.SetParent(transform, false); var b = new Block { g = g, f = g.AddComponent<MeshFilter>(), r = g.AddComponent<MeshRenderer>(), c = g.AddComponent<BoxCollider>(), b = g.AddComponent<Rigidbody>() };
            b.b.isKinematic = true; b.b.maxDepenetrationVelocity = 4; b.b.interpolation = RigidbodyInterpolation.Interpolate; g.SetActive(false); return b;
        }
        // What the rehearsal behind the loading page threw about must not lie in the square.
        public static void Tidy() { if (!I) return; foreach (var b in I.blocks) { b.live = false; b.b.isKinematic = true; b.g.SetActive(false); } foreach (var s in new[] { I.glass, I.stone, I.wood }) s.count = s.head = s.moving = 0; }
        Block Take() { var b = blocks[next]; next = (next + 1) % blocks.Count; b.g.SetActive(true); b.live = true; b.age = 0; b.b.isKinematic = false; b.c.enabled = true; return b; }

        // A part of a house or a prop goes flying as it is.
        public static void Throw(Renderer from, Vector3 push, float mass)
        {
            if (!I) return; var b = I.Take(); var t = from.transform; b.f.sharedMesh = from.GetComponent<MeshFilter>().sharedMesh; b.r.sharedMaterials = from.sharedMaterials; b.g.transform.SetPositionAndRotation(t.position, t.rotation); b.g.transform.localScale = t.lossyScale; var lb = b.f.sharedMesh.bounds; b.c.center = lb.center; b.c.size = Vector3.Max(lb.size * .92f, Vector3.one * .05f);
            b.b.mass = mass; b.b.linearVelocity = push * Random.Range(.7f, 1.15f); b.b.angularVelocity = Random.insideUnitSphere * 4;
        }

        public static void Chunks(Bounds from, Vector3 push, Surf s, int n)
        {
            if (!I) return; bool wd = s == Surf.Wood; for (int i = 0; i < n; i++)
            {
                var b = I.Take(); b.f.sharedMesh = wd ? planks[Random.Range(0, 2)] : stones[Random.Range(0, 5)]; b.r.sharedMaterial = Kit.Mat(wd ? "bois" : s == Surf.Metal ? "rouille" : stoneMats[Random.Range(0, 4)]); float k = wd ? Random.Range(.5f, 1.1f) : Random.Range(.35f, 1.25f); b.g.transform.localScale = Vector3.one * k; b.g.transform.SetPositionAndRotation(Inside(from), Random.rotation);
                b.c.center = b.f.sharedMesh.bounds.center; b.c.size = b.f.sharedMesh.bounds.size * .85f; b.b.mass = wd ? 4 : 30 * k; b.b.linearVelocity = push * Random.Range(.5f, 1.2f) + Random.insideUnitSphere * 2; b.b.angularVelocity = Random.insideUnitSphere * 7;
            }
            Spill(wd ? I.wood : I.stone, from, push * .7f, n * 5, .06f, .26f);
        }
        public static void Glass(Bounds from, Vector3 outward, int n) { if (I) Spill(I.glass, from, outward * 1.6f, n * 2, .05f, .22f); }
        static Vector3 Inside(Bounds b) => b.center + Vector3.Scale(new Vector3(Random.Range(-1f, 1), Random.Range(-1f, 1), Random.Range(-1f, 1)), b.extents);

        static void Spill(Swarm s, Bounds from, Vector3 push, int n, float small, float big)
        {
            for (int i = 0; i < n; i++)
            {
                var p = Inside(from); s.c[s.head] = new Crumb { p = p, v = push * Random.Range(.3f, 1.3f) + Random.insideUnitSphere * 1.6f + Vector3.up * Random.value, axis = Random.onUnitSphere, spin = Random.Range(3f, 14f), size = Random.Range(small, big), floor = Town.I ? Town.I.Height(p) + .015f : 0 }; s.q[s.head] = Random.rotation; s.head = (s.head + 1) % Crumbs; s.count = Mathf.Min(Crumbs, s.count + 1); s.moving = Mathf.Max(s.moving, 300);
            }
        }

        void Update()
        { using var part_ = GameDev.Within("rubble");
            float dt = Mathf.Min(Time.deltaTime, .05f); foreach (var s in new[] { glass, stone, wood }) Fly(s, dt);
            foreach (var b in blocks) { if (!b.live) continue; b.age += dt; if (b.age > 3 && !b.b.isKinematic && (b.b.IsSleeping() || b.age > 9)) { b.b.isKinematic = true; b.c.enabled = false; } if (b.g.transform.position.y < -20) { b.live = false; b.g.SetActive(false); } }
        }
        void Fly(Swarm s, float dt)
        {
            if (s.count == 0) return; if (s.moving > 0)
            {
                s.moving--; for (int i = 0; i < s.count; i++)
                {
                    ref var c = ref s.c[i]; if (!c.rest) { c.v.y -= 9.8f * dt; c.p += c.v * dt; s.q[i] = Quaternion.AngleAxis(c.spin * dt * 57, c.axis) * s.q[i]; if (c.p.y < c.floor) { c.p.y = c.floor; c.v = new Vector3(c.v.x * .5f, -c.v.y * .28f, c.v.z * .5f); c.spin *= .5f; if (c.v.sqrMagnitude < .25f) { c.rest = true; c.p.y = c.floor; s.q[i] = Quaternion.Euler(0, s.q[i].eulerAngles.y, 0); } } }
                    s.m[i] = Matrix4x4.TRS(c.p, s.q[i], Vector3.one * c.size); if (i == 0) s.b = new Bounds(c.p, Vector3.one); else s.b.Encapsulate(c.p);
                }
            }
            var rp = new RenderParams(s.mat) { worldBounds = s.b, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = Layer.Debris }; for (int o = 0; o < s.count; o += 400) Graphics.RenderMeshInstanced(rp, s.mesh, 0, s.m, Mathf.Min(400, s.count - o), o);
        }

        // ---------------------------------------------------------------- where a house stood
        public static Transform Heap(House h, List<Vector2> foot, float floor, int floors, int seed)
        {
            var r = new System.Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); Vector2 lo = foot[0], hi = foot[0]; foreach (var q in foot) { lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); } lo -= Vector2.one * 2.2f; hi += Vector2.one * 2.2f; float ox = F(0, 99), oz = F(0, 99), tall = .75f + floors * .42f;
            float Inner(Vector2 p) { float m = 1e9f; for (int i = 0; i < foot.Count; i++) { Vector2 a = foot[i], d = (foot[(i + 1) % foot.Count] - a).normalized; m = Mathf.Min(m, Vector2.Dot(a - p, new Vector2(d.y, -d.x))); } return m; }
            float Y(float x, float z) { float m = Inner(new Vector2(x, z)) + 1.9f + (Mathf.PerlinNoise(x * .6f + ox, z * .6f + oz) - .5f) * 1.6f; float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(m / 4.2f)); return k * tall * (.55f + .75f * Mathf.PerlinNoise(x * .45f + oz, z * .45f + ox)) + k * .30f * (Mathf.PerlinNoise(x * 2.1f, z * 2.1f) - .5f); }
            var root = new GameObject("heap").transform; root.SetParent(h.transform, false); root.position = new Vector3(0, floor - .12f, 0); int nx = Mathf.CeilToInt((hi.x - lo.x) / .5f), nz = Mathf.CeilToInt((hi.y - lo.y) / .5f); var v = new List<Vector3>(); var t = new List<int>(); var id = new int[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++) for (int j = 0; j <= nz; j++) { float x = lo.x + i * .5f, z = lo.y + j * .5f; id[i, j] = v.Count; v.Add(new Vector3(x, Y(x, z) - .10f, z)); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { int a = id[i, j], b = id[i + 1, j], c = id[i + 1, j + 1], d = id[i, j + 1]; if (Mathf.Max(v[a].y, v[b].y, v[c].y, v[d].y) < -.05f) continue; t.Add(a); t.Add(d); t.Add(c); t.Add(a); t.Add(c); t.Add(b); }
            var mound = new Mesh { name = "heap" }; mound.SetVertices(v); mound.SetTriangles(t, 0); mound.RecalculateNormals(); mound.RecalculateTangents(); mound.RecalculateBounds(); var g = new GameObject("mound") { layer = Layer.Ground }; g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = mound; g.AddComponent<MeshRenderer>().sharedMaterial = Kit.Mat("gravats"); g.AddComponent<MeshCollider>().sharedMesh = mound;
            // stones, beams, tiles, all in one mesh per material
            var by = new Dictionary<string, List<CombineInstance>>(); void Lay(string mat, Mesh m, Vector3 at, Quaternion q, Vector3 s) { if (!by.TryGetValue(mat, out var l)) by[mat] = l = new(); l.Add(new CombineInstance { mesh = m, transform = Matrix4x4.TRS(at, q, s) }); }
            int n = Mathf.RoundToInt((hi.x - lo.x) * (hi.y - lo.y) * 1.5f); for (int i = 0; i < n; i++) { float x = F(lo.x, hi.x), z = F(lo.y, hi.y), y = Y(x, z); if (y < .04f && F(0, 1) > .25f) continue; var q = Quaternion.Euler(F(0, 360), F(0, 360), F(0, 360)); bool beam = F(0, 1) < .06f; if (beam) Lay("bois", stones[0], new Vector3(x, y + .2f, z), Quaternion.Euler(F(-28, 28), F(0, 360), 0), new Vector3(.42f, .42f, F(5, 9))); else Lay(stoneMats[r.Next(4)], stones[r.Next(5)], new Vector3(x, y, z), q, Vector3.one * F(.25f, 1.15f) * (F(0, 1) < .08f ? 1.9f : 1)); }
            foreach (var kv in by) { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(kv.Value.ToArray(), true, true); var o = new GameObject("rubble " + kv.Key); o.transform.SetParent(root, false); o.AddComponent<MeshFilter>().sharedMesh = m; o.AddComponent<MeshRenderer>().sharedMaterial = Kit.Mat(kv.Key); }
            return root;
        }

        // A rolling cloud of dust: real fog that the lamps light up.
        public static IEnumerator Dust(Bounds b, float seconds)
        {
#if !ZB_WEB
            var g = new GameObject("dust"); g.transform.position = new Vector3(b.center.x, b.min.y + 2.5f, b.center.z); var f = g.AddComponent<LocalVolumetricFog>(); f.parameters.albedo = new Color(.62f, .56f, .48f); f.parameters.blendingMode = LocalVolumetricFogBlendingMode.Additive; f.parameters.positiveFade = f.parameters.negativeFade = Vector3.one * .45f; f.parameters.size = b.size; float t = 0, life = seconds + 9;
            while (t < life) { t += Time.deltaTime; float grow = Mathf.Sqrt(Mathf.Clamp01(t / (seconds + 1.5f))), fade = Mathf.Clamp01(1 - (t - seconds) / 9); f.parameters.meanFreePath = Mathf.Lerp(60, 2.6f, grow * fade * fade); f.parameters.size = new Vector3(b.size.x + 14 * grow, 6 + 4 * grow, b.size.z + 14 * grow); yield return null; }
            Destroy(g);
#else
            yield break;
#endif
        }

        // ---------------------------------------------------------------- plain shapes
        // A broken stone: a box whose corners have been knocked in, flat faces.
        static Mesh Stone(int seed, float size)
        {
            var r = new System.Random(seed); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); var p = new Vector3[8]; for (int i = 0; i < 8; i++) p[i] = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1) * .5f; var s = new Vector3(F(.7f, 1.2f), F(.45f, .85f), F(.7f, 1.3f)) * size; for (int i = 0; i < 8; i++) p[i] = Vector3.Scale(p[i] + new Vector3(F(-.2f, .2f), F(-.2f, .2f), F(-.2f, .2f)), s);
            int[][] f = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 6, 7, 3 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 } }; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            foreach (var q in f) { int k = v.Count; foreach (int i in q) { v.Add(p[i]); } u.Add(new(0, 0)); u.Add(new(.3f, 0)); u.Add(new(.3f, .3f)); u.Add(new(0, .3f)); t.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
            var m = new Mesh { name = "stone" }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        static Mesh Plank(int seed) { var m = Stone(seed + 20, 1); var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] = Vector3.Scale(v[i], new Vector3(.12f, .04f, .95f)); m.vertices = v; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
        static Mesh Shard() { var m = new Mesh { name = "shard" }; m.SetVertices(new[] { new Vector3(-.4f, 0, -.3f), new Vector3(.5f, 0, -.1f), new Vector3(-.1f, 0, .55f), new Vector3(-.4f, 0, -.3f), new Vector3(.5f, 0, -.1f), new Vector3(-.1f, 0, .55f) }); m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(.05f, 0), new Vector2(0, .05f), new Vector2(0, 0), new Vector2(.05f, 0), new Vector2(0, .05f) }); m.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.down, Vector3.down, Vector3.down }); m.SetTriangles(new[] { 0, 2, 1, 3, 4, 5 }, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m; }
    }
}

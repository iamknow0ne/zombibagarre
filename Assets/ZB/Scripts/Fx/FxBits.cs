using System;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

// Small hard things that fly, bounce and stay: brass, hulls, chips of stone, splinters, glass, lumps, ice.
// Not rigidbodies: each has a position, a spin and one ray ahead of it when it is about to land. Drawn in batches.
namespace ZB
{
    public enum Bit { Brass, Magnum, Pistol, Hull, Big, Stone, Wood, Glass, Metal, Flesh, Ice, Ember }

    public class FxBits : MonoBehaviour
    {
        static FxBits I; const int Each = 180; const float Still = .35f;
        class Kind
        {
            public Mesh mesh; public Material mat; public float bounce, size = 1, stays; public Matrix4x4[] m = new Matrix4x4[Each]; public B[] b = new B[Each]; public int next, count;
        }
        struct B { public Vector3 p, v, w; public Quaternion q; public float scale, half, t, floor; public bool moving, dead; public Vector3 stretch; public byte hits; }
        Kind[] kinds;
        /// Raised when a case or a chip strikes something, for the sound: what, where, how hard 0..1.
        public static event Action<Bit, Vector3, float> Clink;

        public static void Begin(Transform parent)
        {
            var g = new GameObject("bits"); g.transform.SetParent(parent, false); I = g.AddComponent<FxBits>(); I.kinds = new Kind[Enum.GetValues(typeof(Bit)).Length];
            Material M(string n) => Resources.Load<Material>("Fx/bit_" + n);
            void K(Bit b, Mesh m, string mat, float bounce, float stays) => I.kinds[(int)b] = new Kind { mesh = m, mat = M(mat), bounce = bounce, stays = stays };
            K(Bit.Brass, FxShapes.Case(.0445f, .0048f, .0032f), "brass", .42f, 0); K(Bit.Magnum, FxShapes.Case(.033f, .0060f, .0058f), "brass", .42f, 0); K(Bit.Pistol, FxShapes.Case(.0195f, .0050f, .0048f), "brass", .42f, 0);
            K(Bit.Hull, FxShapes.Case(.062f, .0103f, .0100f), "hull", .30f, 0); K(Bit.Big, FxShapes.Case(.062f, .0200f, .0198f), "steel", .32f, 0); K(Bit.Stone, FxShapes.Rock(3), "stone", .28f, 0); K(Bit.Wood, FxShapes.Splinter(), "wood", .22f, 0);
            K(Bit.Glass, FxShapes.Shard(), "glass", .18f, 0); K(Bit.Metal, FxShapes.Shard(), "steel", .35f, 0); K(Bit.Flesh, FxShapes.Rock(9), "flesh", .10f, 0); K(Bit.Ice, FxShapes.Crystal(), "ice", .22f, 5); K(Bit.Ember, FxShapes.Rock(5), "stone", .25f, 3);
        }

        public static void Throw(Bit k, Vector3 p, Vector3 v, float scale, Vector3 stretch = default)
        {
            if (!I) return; var d = I.kinds[(int)k]; int i = d.next; d.next = (i + 1) % Each; if (d.count < Each) d.count++;
            d.b[i] = new B { p = p, v = v, w = Random.insideUnitSphere * 28, q = Random.rotationUniform, scale = scale, stretch = stretch == default ? Vector3.one : stretch, half = d.mesh.bounds.extents.y * scale, moving = true, floor = float.NaN }; d.m[i] = Matrix4x4.TRS(p, d.b[i].q, d.b[i].stretch * scale);
        }

        /// Sets one down where it stays, standing as told: ice growing out of the ground.
        public static void Plant(Bit k, Vector3 p, Quaternion q, float scale)
        {
            if (!I) return; var d = I.kinds[(int)k]; int i = d.next; d.next = (i + 1) % Each; if (d.count < Each) d.count++;
            d.b[i] = new B { p = p, q = q, scale = scale, stretch = Vector3.one }; d.m[i] = Matrix4x4.TRS(p, q, Vector3.one * scale);
        }

        /// The spent case of a weapon, thrown out of its port.
        public static void Eject(string weapon, Transform port, Vector3 carried)
        {
            if (!port) return; Bit k = weapon == "shotgun" ? Bit.Hull : weapon == "revolver" ? Bit.Magnum : weapon == "smg" ? Bit.Pistol : weapon == "launcher" ? Bit.Big : Bit.Brass; float s = weapon == "marksman" ? 1.25f : 1;
            Throw(k, port.position, carried + port.forward * Random.Range(1.5f, 2.6f) + Vector3.up * Random.Range(.7f, 1.7f) + Random.insideUnitSphere * .35f, s); FxDust.Emit(Puff.Smoke, port.position, port.forward * .4f + Vector3.up * .3f, .07f, .45f, new Color(.5f, .5f, .5f, .22f));
        }

        void Update()
        { using var part_ = GameDev.Within("fxbits");
            float dt = Mathf.Min(Time.deltaTime, .04f); if (dt <= 0) return; using var meter = Fx.Meter.Auto();
            foreach (var k in kinds)
            {
                for (int i = 0; i < k.count; i++) { ref var b = ref k.b[i]; if (b.dead) continue; b.t += dt; if (b.moving) Step(k, ref b, ref k.m[i], dt); if (k.stays > 0 && b.t > k.stays) { float s = Mathf.Clamp01(1 - (b.t - k.stays) * .7f); if (s <= 0) b.dead = true; k.m[i] = Matrix4x4.TRS(b.p, b.q, b.stretch * b.scale * s); } }
            }
        }
        void Step(Kind k, ref B b, ref Matrix4x4 m, float dt)
        {
            b.v += Vector3.down * 9.81f * dt; b.v *= 1 - .15f * dt; var step = b.v * dt; float l = step.magnitude;
            if (l > 1e-5f && Physics.Raycast(b.p, step / l, out var h, l + b.half, Layer.Solid, QueryTriggerInteraction.Ignore))
            {
                float hard = Mathf.Clamp01(-Vector3.Dot(b.v, h.normal) / 4); b.p = h.point + h.normal * b.half; b.hits++;
                if (b.hits < 5 && hard > .08f) Clink?.Invoke((Bit)Array.IndexOf(kinds, k), b.p, hard);
                b.v = Vector3.Reflect(b.v, h.normal); float into = Vector3.Dot(b.v, h.normal); b.v = (b.v - h.normal * into) * .62f + h.normal * into * k.bounce * Random.Range(.7f, 1.2f) + Random.insideUnitSphere * hard * .5f; b.w = Random.insideUnitSphere * (6 + 22 * hard);
                if (h.normal.y > .6f && b.v.sqrMagnitude < Still * Still || b.hits > 9) Rest(ref b, h.normal);
            }
            else { b.p += step; if (b.p.y < -30) { b.moving = false; b.dead = true; } }
            if (b.moving) b.q = Quaternion.AngleAxis(b.w.magnitude * dt * Mathf.Rad2Deg, b.w.normalized) * b.q;
            m = Matrix4x4.TRS(b.p, b.q, b.stretch * b.scale);
        }
        // cases lie along the ground: their long axis is z
        static void Rest(ref B b, Vector3 n) { b.moving = false; var f = Vector3.ProjectOnPlane(b.q * Vector3.forward, n); if (f.sqrMagnitude < .01f) f = Vector3.Cross(n, Vector3.right); b.q = Quaternion.LookRotation(f, n); }

        void LateUpdate()
        { using var part_ = GameDev.Within("fxbits late");
            using var meter = Fx.Meter.Auto();
            foreach (var k in kinds)
            {
                if (k.count == 0 || !k.mat) continue;
                var rp = new RenderParams(k.mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 2000), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = Layer.Debris }; Graphics.RenderMeshInstanced(rp, k.mesh, 0, k.m, k.count);
            }
        }
        public static void Clear() { if (I) foreach (var k in I.kinds) k.count = k.next = 0; }
    }

    // The few simple meshes the bits need, made once.
    static class FxShapes
    {
        /// A spent cartridge along z: rim, groove, body, neck, open mouth with a dark inside.
        public static Mesh Case(float len, float r, float neck)
        {
            bool bottle = neck < r * .9f; float h = len * .5f;
            var prof = bottle
                ? new[] { new Vector2(-h, 0), new Vector2(-h, r * .95f), new Vector2(-h + .0012f, r), new Vector2(-h + .0020f, r * .82f), new Vector2(-h + .0034f, r * .98f), new Vector2(h * .52f, r * .92f), new Vector2(h * .68f, neck), new Vector2(h, neck), new Vector2(h, neck * .86f), new Vector2(h * .2f, neck * .8f), new Vector2(h * .2f, 0) }
                : new[] { new Vector2(-h, 0), new Vector2(-h, r * 1.04f), new Vector2(-h + .0013f, r * 1.07f), new Vector2(-h + .0022f, r * .92f), new Vector2(-h + .0034f, r), new Vector2(h, neck), new Vector2(h, neck * .90f), new Vector2(-h * .4f, neck * .88f), new Vector2(-h * .4f, 0) };
            return Turned(prof, 12);
        }
        static Mesh Turned(Vector2[] prof, int n)
        {
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            for (int s = 0; s < prof.Length - 1; s++) for (int i = 0; i < n; i++)
            {   // every facet band has its own vertices, so edges stay crisp; round shading comes from averaging within a band below
                int a = v.Count; for (int e = 0; e < 2; e++) for (int j = 0; j < 2; j++) { float an = (i + j) * 2 * Mathf.PI / n; var p = prof[s + e]; v.Add(new Vector3(Mathf.Cos(an) * p.y, Mathf.Sin(an) * p.y, p.x)); }
                t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); var no = m.normals;
            for (int s = 0; s < prof.Length - 1; s++) for (int i = 0; i < n; i++) for (int e = 0; e < 2; e++) { int a = (s * n + i) * 4 + e * 2 + 1, b = (s * n + (i + 1) % n) * 4 + e * 2; var q = (no[a] + no[b]).normalized; no[a] = no[b] = q; }
            m.normals = no; m.RecalculateBounds(); return m;
        }
        public static Mesh Rock(int seed)
        {
            var r = new System.Random(seed); var pts = new Vector3[8]; for (int i = 0; i < 8; i++) pts[i] = Vector3.Scale(new Vector3((i & 1) - .5f, ((i >> 1) & 1) - .5f, ((i >> 2) & 1) - .5f), new Vector3(1, .62f, .85f)) + new Vector3((float)r.NextDouble() - .5f, (float)r.NextDouble() - .5f, (float)r.NextDouble() - .5f) * .42f;
            return Flat(pts, new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 });
        }
        public static Mesh Splinter() { return Flat(new[] { new Vector3(-.10f, -.05f, -.5f), new Vector3(.12f, -.04f, -.42f), new Vector3(.02f, .06f, -.46f), new Vector3(-.03f, -.02f, .5f), new Vector3(.05f, -.02f, .38f), new Vector3(.01f, .03f, .44f) }, new[] { 0, 2, 1, 3, 4, 5, 0, 1, 3, 1, 4, 3, 1, 2, 4, 2, 5, 4, 2, 0, 5, 0, 3, 5 }); }
        public static Mesh Shard() { const float h = .05f; return Flat(new[] { new Vector3(-.5f, -h, -.35f), new Vector3(.42f, -h, -.48f), new Vector3(.12f, -h, .5f), new Vector3(-.5f, h, -.35f), new Vector3(.42f, h, -.48f), new Vector3(.12f, h, .5f) }, new[] { 0, 1, 2, 3, 5, 4, 0, 4, 1, 0, 3, 4, 1, 5, 2, 1, 4, 5, 2, 3, 0, 2, 5, 3 }); }
        public static Mesh Crystal()
        {
            var p = new Vector3[12]; for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; p[i] = new Vector3(Mathf.Cos(a) * .16f, Mathf.Sin(a) * .16f, -.30f); p[i + 6] = new Vector3(0, 0, .5f) + p[i] * .10f; }
            var t = new System.Collections.Generic.List<int>(); for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; t.AddRange(new[] { i, j, i + 6, j, j + 6, i + 6 }); if (i > 1) t.AddRange(new[] { 0, i, i - 1 }); } return Flat(p, t.ToArray());
        }
        static Mesh Flat(Vector3[] p, int[] t) { var v = new Vector3[t.Length]; var k = new int[t.Length]; for (int i = 0; i < t.Length; i++) { v[i] = p[t[i]]; k[i] = i; } var m = new Mesh { vertices = v, triangles = k }; m.RecalculateNormals(); m.RecalculateBounds(); return m; }
    }
}

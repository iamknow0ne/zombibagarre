using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB
{
    // Builds meshes piece by piece, one list of triangles per material. Walls take x along the wall, y up, out = away from it.
    public class Weld
    {
        class Skin { public readonly List<Vector3> v = new(), n = new(); public readonly List<Vector2> u = new(); public readonly List<Vector3> f = new(); public readonly List<Color32> c = new(); public readonly List<int> t = new(); }
        readonly Dictionary<string, Skin> skins = new();
        public Color32 tint = new(255, 255, 255, 255);    // colour multiplier, alpha is occlusion
        public Vector2 front;                                 // the way the facade being built looks, for the see-through rule in Town.hlsl
        public bool Empty => skins.Count == 0;

        Skin Of(string mat) { if (!skins.TryGetValue(mat, out var s)) skins[mat] = s = new Skin(); return s; }

        public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var s = Of(mat); int k = s.v.Count; s.v.Add(a); s.v.Add(b); s.v.Add(c); s.v.Add(d); s.u.Add(ua); s.u.Add(ub); s.u.Add(uc); s.u.Add(ud);
            for (int i = 0; i < 4; i++) { s.n.Add(n); s.c.Add(tint); s.f.Add(new Vector3(front.x, front.y, 9)); }
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0;
            s.t.Add(k); s.t.Add(flip ? k + 2 : k + 1); s.t.Add(flip ? k + 1 : k + 2); s.t.Add(k); s.t.Add(flip ? k + 3 : k + 2); s.t.Add(flip ? k + 2 : k + 3);
        }

        // uv in metres: along a..b, and height (or distance) along a..d
        public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float u0 = 0)
        {
            float l = (b - a).magnitude, w = (d - a).magnitude; bool up = Mathf.Abs(d.y - a.y) > .01f && Mathf.Abs(n.y) < .5f; float v0 = up ? a.y : 0, v1 = up ? d.y : w;
            Quad(mat, a, b, c, d, n, new Vector2(u0, v0), new Vector2(u0 + l, v0), new Vector2(u0 + l, v1), new Vector2(u0, v1));
        }

        // A flat convex shape. uv: metres along `along` and across it.
        public void Fan(string mat, IList<Vector3> p, Vector3 n, Vector3 along, Vector3 across, Vector2 origin = default)
        {
            var s = Of(mat); int k = s.v.Count; for (int i = 0; i < p.Count; i++) { s.v.Add(p[i]); s.n.Add(n); s.c.Add(tint); s.f.Add(new Vector3(front.x, front.y, 9)); s.u.Add(new Vector2(Vector3.Dot(p[i], along), Vector3.Dot(p[i], across)) - origin); }
            bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) < 0;
            for (int i = 1; i < p.Count - 1; i++) { s.t.Add(k); s.t.Add(flip ? k + i + 1 : k + i); s.t.Add(flip ? k + i : k + i + 1); }
        }

        public void Box(string mat, Vector3 foot, Vector3 x, Vector3 z, Vector3 size, bool bottom = true)
        {
            Vector3 X = x * size.x * .5f, Z = z * size.z * .5f, Y = Vector3.up * size.y;
            Quad(mat, foot - X - Z + Y, foot + X - Z + Y, foot + X + Z + Y, foot - X + Z + Y, Vector3.up); if (bottom) Quad(mat, foot - X - Z, foot + X - Z, foot + X + Z, foot - X + Z, Vector3.down);
            Quad(mat, foot - Z - X, foot - Z + X, foot - Z + X + Y, foot - Z - X + Y, -z); Quad(mat, foot + Z - X, foot + Z + X, foot + Z + X + Y, foot + Z - X + Y, z);
            Quad(mat, foot - X - Z, foot - X + Z, foot - X + Z + Y, foot - X - Z + Y, -x); Quad(mat, foot + X - Z, foot + X + Z, foot + X + Z + Y, foot + X - Z + Y, x);
        }

        // A moulding from a to b. profile: (out, up) from bottom to top.
        public void Sweep(string mat, Vector3 a, Vector3 b, Vector3 n, params Vector2[] profile)
        {
            for (int i = 0; i < profile.Length - 1; i++)
            {
                Vector2 p = profile[i], q = profile[i + 1], e = q - p; if (e.sqrMagnitude < 1e-7f) continue;
                var nn = (n * e.y - Vector3.up * e.x).normalized; Vector3 lo = n * p.x + Vector3.up * p.y, hi = n * q.x + Vector3.up * q.y;
                float l = (b - a).magnitude, v = a.y + p.y; Quad(mat, a + lo, b + lo, b + hi, a + hi, nn, new Vector2(0, v), new Vector2(l, v), new Vector2(l, v + e.magnitude), new Vector2(0, v + e.magnitude));
            }
            foreach (var (o, dir) in new[] { (a, (a - b).normalized), (b, (b - a).normalized) })
            {
                var cap = new List<Vector3>(); foreach (var p in profile) cap.Add(o + n * p.x + Vector3.up * p.y);
                if (cap.Count > 2) Fan(mat, cap, dir, n, Vector3.up);
            }
        }

        public Mesh Bake(string name, out Material[] mats)
        {
            var list = new List<string>(skins.Keys); list.Sort(); mats = new Material[list.Count]; var m = new Mesh { name = name };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var f = new List<Vector3>(); var c = new List<Color32>(); var start = new int[list.Count];
            for (int i = 0; i < list.Count; i++) { var s = skins[list[i]]; start[i] = v.Count; v.AddRange(s.v); n.AddRange(s.n); u.AddRange(s.u); f.AddRange(s.f); c.AddRange(s.c); mats[i] = Kit.Mat(list[i]); }
            m.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetUVs(1, f); m.SetColors(c); m.subMeshCount = list.Count;
            for (int i = 0; i < list.Count; i++) m.SetTriangles(skins[list[i]].t, i, false, start[i]);
            m.RecalculateBounds(); m.RecalculateTangents(); return m;
        }

        // Everything as one shape without materials, for collisions.
        public Mesh BakeShape(string name, params string[] only)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var kv in skins) { if (only.Length > 0 && System.Array.IndexOf(only, kv.Key) < 0) continue; int k = v.Count; v.AddRange(kv.Value.v); foreach (int i in kv.Value.t) t.Add(i + k); }
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetTriangles(t, 0); return m;
        }

        public GameObject Show(string name, Transform parent, bool shadow = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); var m = Bake(name, out var mats); g.AddComponent<MeshFilter>().sharedMesh = m;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats; r.shadowCastingMode = shadow ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; r.staticShadowCaster = true; return g;
        }

        // ---------------------------------------------------------------- flat shapes
        // Keeps the part of a convex outline where dot(p, n) <= c. The outline lies in the ground plane.
        public static List<Vector2> Clip(List<Vector2> p, Vector2 n, float c)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Count]; float da = Vector2.Dot(a, n) - c, db = Vector2.Dot(b, n) - c;
                if (da <= 1e-5f) o.Add(a); if (da < -1e-5f && db > 1e-5f || da > 1e-5f && db < -1e-5f) o.Add(a + (b - a) * (da / (da - db)));
            }
            return o;
        }
    }
}

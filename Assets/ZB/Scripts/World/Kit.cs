using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB
{
    // What Tools/world/plan.py decided: streets, houses, and where things stand.
    [Serializable] public class PlanHouse { public float[][] p; public int[] street; public int floors, tone, seed, area; public float gf, fh, pitch; public string style, roof; public Dictionary<string, string> shops; public bool ruin, weak; public int ivy; }
    [Serializable] public class PlanStreet { public float[][] p; public float w; }
    [Serializable] public class PlanWall { public float[][] p; public float h; }
    [Serializable] public class Plan
    {
        public float size; public PlanHouse[] buildings; public object[][] props, lamps, cars; public Dictionary<string, PlanStreet> streets; public PlanWall[] walls; public float[][] ends, gates, caches, start, probes, papers, blood; public PlanPort port; public PlanGarden garden; public Dictionary<string, float[]> folk;     // folk is optional: where the three keep their counters
    }

    // Loads the parts the town is made of: the facade kit, cars, street things and scanned props.
    public static class Kit
    {
        public class Part { public string name; public Mesh mesh; public Material[] mats; }
        public static readonly Dictionary<string, Part> Parts = new();
        static readonly Dictionary<string, Material> mats = new();

        public static string Folder => Path.Combine(Application.streamingAssetsPath, "Town/");
        public static byte[] Bytes(string file) => File.ReadAllBytes(Folder + file);

        public static Material Mat(string n)
        {
            if (mats.TryGetValue(n, out var m) && m) return m;
            m = Resources.Load<Material>("World/M/" + n); if (!m) m = Resources.Load<Material>("World/M/P/" + n);
            if (!m) { Debug.LogWarning("town: no material " + n); m = Resources.Load<Material>("World/M/gris_mat"); }
            return mats[n] = m;
        }

        public static void Load(string town = "") { Parts.Clear(); kinds.Clear(); mats.Clear(); foreach (var f in new[] { "kit.bin", "cars.bin", "kit_zb.bin", town + "/kit.bin" }) if (File.Exists(Folder + f)) Read(Bytes(f)); }

        // Many scans hold several versions of a thing side by side (four shrubs, a clean bin and a rusty one). Each becomes a part of its own.
        static readonly Dictionary<string, List<Part>> kinds = new();
        static string Kind(string child)
        {
            var m = System.Text.RegularExpressions.Regex.Match(child, "_([a-h])(_LOD0)?$"); if (m.Success) return m.Groups[1].Value; if (child.Contains("rust")) return "rust"; m = System.Text.RegularExpressions.Regex.Match(child, "_(0[1-9])_"); return m.Success ? m.Groups[1].Value : "";
        }
        public static Part Get(string n, int pick = 0)
        {
            if (Parts.TryGetValue(n, out var p)) return p; if (kinds.TryGetValue(n, out var l)) return l.Count == 0 ? null : l[Mathf.Abs(pick) % l.Count];
            kinds[n] = l = new(); var pf = Resources.Load<GameObject>("World/P/" + n); if (!pf) { Debug.LogWarning("town: no part " + n); return null; }
            var found = new SortedSet<string>(); foreach (var f in pf.GetComponentsInChildren<MeshFilter>()) found.Add(Kind(f.name)); foreach (var k in found) { var q = Join(n, pf, k); if (q != null) l.Add(q); } return Get(n, pick);
        }
        static Part Join(string name, GameObject pf, string kind)
        {
            var by = new Dictionary<Material, List<CombineInstance>>(); var inv = Matrix4x4.Translate(-pf.transform.position); // the root's own turn and scale belong to the object
            foreach (var f in pf.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.sharedMesh || Kind(f.name) != kind || System.Text.RegularExpressions.Regex.IsMatch(f.name, "_LOD[1-9]$")) continue; var r = f.GetComponent<MeshRenderer>(); if (!r) continue;
                for (int s = 0; s < f.sharedMesh.subMeshCount; s++) { var m = r.sharedMaterials[Mathf.Min(s, r.sharedMaterials.Length - 1)]; if (!m) continue; if (!by.TryGetValue(m, out var l)) by[m] = l = new(); l.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = inv * f.transform.localToWorldMatrix }); }
            }
            if (by.Count == 0) return null;
            var outer = new List<CombineInstance>(); var list = new List<Material>();
            foreach (var kv in by) { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.CombineMeshes(kv.Value.ToArray(), true, true); outer.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity }); list.Add(kv.Key); }
            var o = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; o.CombineMeshes(outer.ToArray(), false, false); foreach (var c in outer) UnityEngine.Object.Destroy(c.mesh);
            // foot in the middle, on the ground
            var b = o.bounds; { var v = o.vertices; var off = new Vector3(b.center.x, b.min.y, b.center.z); for (int i = 0; i < v.Length; i++) v[i] -= off; o.vertices = v; }
            o.RecalculateBounds(); return new Part { name = name, mesh = o, mats = list.ToArray() };
        }

        public static GameObject Put(Part p, Transform parent, Vector3 at, Quaternion q, Vector3 scale, bool shadow = true)
        {
            var g = new GameObject(p.name); var t = g.transform; t.SetParent(parent, false); t.SetPositionAndRotation(at, q); t.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = p.mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = p.mats; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; r.staticShadowCaster = true; if (!shadow) r.shadowCastingMode = ShadowCastingMode.Off; return g;
        }

        // ---------------------------------------------------------------- the binary files
        public class Reader
        {
            readonly byte[] b; int o; public Reader(byte[] bytes) { b = bytes; }
            public int Int() { int v = BitConverter.ToInt32(b, o); o += 4; return v; }
            public string Text() { int n = Int(); var s = Encoding.UTF8.GetString(b, o, n); o += n; return s; }
            public NativeArray<T> Array<T>(int n) where T : struct
            {
                int one = Marshal.SizeOf<T>(), z = one * n; var a = new NativeArray<T>(n, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                NativeArray<byte>.Copy(b, o, a.Reinterpret<byte>(one), 0, z); o += z; return a;
            }
            public Mesh Mesh(string name)
            {
                int nv = Int(), ni = Int(); var m = new Mesh { name = name, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(Array<Vector3>(nv)); m.SetNormals(Array<Vector3>(nv)); m.SetUVs(0, Array<Vector2>(nv)); m.SetIndices(Array<int>(ni), MeshTopology.Triangles, 0); return m;
            }
        }
        static void Read(byte[] bytes)
        {
            var r = new Reader(bytes); int n = r.Int();
            for (int i = 0; i < n; i++)
            {
                string name = r.Text(); int k = r.Int(); var ms = new CombineInstance[k]; var mm = new Material[k];
                bool spare = name == "metro";     // a sign that no street uses: read past it, without its two materials
                for (int j = 0; j < k; j++) { string mat = r.Text(); mm[j] = spare ? null : Mat(mat); ms[j] = new CombineInstance { mesh = r.Mesh(name), transform = Matrix4x4.identity }; }
                if (spare) { foreach (var c in ms) UnityEngine.Object.Destroy(c.mesh); continue; }
                var o = new Mesh { name = name }; o.CombineMeshes(ms, false, false); foreach (var c in ms) UnityEngine.Object.Destroy(c.mesh); o.RecalculateTangents(); o.RecalculateBounds(); Parts[name] = new Part { name = name, mesh = o, mats = mm };
            }
        }
    }
}

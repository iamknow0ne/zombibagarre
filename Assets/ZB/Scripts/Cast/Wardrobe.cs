using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB.Cast
{
    // Loads and keeps looks, texture sheets and the materials cut from them.
    public static class Wardrobe
    {
        static readonly Dictionary<string, CastLook> looks = new Dictionary<string, CastLook>();
        static readonly Dictionary<string, Material[]> cloth = new Dictionary<string, Material[]>();
        static Texture3D noise;
        static readonly int RowId = Shader.PropertyToID("_Row"), PieceId = Shader.PropertyToID("_Piece"), WetId = Shader.PropertyToID("_ZBWet");

        public static void Ready()
        {
            Rows.Ready(); if (!noise) noise = MakeNoise(64); Shader.SetGlobalTexture("_ZBNoise", noise); SkinProfile();
        }

        public static void Forget() { looks.Clear(); cloth.Clear(); worn.Clear(); district = ""; Burn(joined); joined = null; }   // after an import
        public static void Rain(float wet) { Shader.SetGlobalFloat(WetId, wet); }

        public static CastLook Look(string id)
        {
            if (looks.TryGetValue(id, out var l) && l) return l;
            l = Resources.Load<CastLook>("Cast/Looks/" + id); if (!l) Debug.LogError("cast: no look called " + id); else if (CastSlim.For(l.set)) l = CastSlim.Look(l); return looks[id] = l;
        }

        // [0] solid, [1] see-through cards. One pair per body because the row number sits in the material.
        public static Material[] Dress(string set, int row, int piece = 0)
        {
            var b = Base(set); var m = new[] { new Material(b[0]), new Material(b[1]) };
            foreach (var x in m) { x.hideFlags = HideFlags.HideAndDontSave; x.SetFloat(RowId, row); x.SetFloat(PieceId, piece); if (set == "foe") worn.Add(x); }
            return m;
        }

        // as many materials as the mesh has parts: some people have no hair
        public static Material[] Fit(Mesh m, Material[] a) { return m.subMeshCount >= a.Length ? a : new[] { a[0] }; }

        public static void Assign(Material[] m, int row, int piece) { foreach (var x in m) { x.SetFloat(RowId, row); x.SetFloat(PieceId, piece); } }

        static Material[] Base(string set)
        {
            if (cloth.TryGetValue(set, out var m) && m[0]) return m;
            var s = Sheets(set); m = new Material[2];
            for (int i = 0; i < 2; i++)
            {
                var src = Resources.Load<Material>("Cast/ZBCast"); m[i] = new Material(src) { name = "cast " + set + (i == 0 ? "" : " cards"), hideFlags = HideFlags.HideAndDontSave };
                Put(m[i], s);
            }
            return cloth[set] = m;
        }

        static void Put(Material m, CastSheets s) { m.SetTexture("_Sheet", s.colour); m.SetTexture("_Nrm", s.normal); m.SetTexture("_Msk", s.mask); m.SetTexture("_Det", s.detail); }

        // ---- districts: a few pictures of their own, stacked behind the shared ones while somebody walks there, and thrown away afterwards ----
        static readonly Dictionary<string, string> Of = new Dictionary<string, string> { ["les-serres"] = "garden" };
        static readonly List<Material> worn = new List<Material>(); static string district = ""; static CastSheets joined;
        public static string District => district;
        public static System.Func<string, CastSheets> Both;   // for a machine that cannot copy pictures between stacks (a browser): give it the district, get the shared pictures with the district's behind them
        public static void Town(string town) { Move(town != null && Of.TryGetValue(town, out var d) ? d : ""); }
        public static void Need(CastLook l) { if (!string.IsNullOrEmpty(l.district) && l.district != district) Move(l.district); }
        static void Move(string to)
        {
            if (to == district) return; district = to; var old = joined; joined = null; if (cloth.TryGetValue("foe", out var b) && b[0]) { var s = Sheets("foe"); foreach (var m in b) Put(m, s); worn.RemoveAll(x => !x); foreach (var m in worn) Put(m, s); }
            Burn(old);
        }
        // a look or a set nobody needs any more; its files go with the next Resources.UnloadUnusedAssets
        public static void Drop(CastLook l, bool sheets) { looks.Remove(l.id); if (sheets && cloth.TryGetValue(l.set, out var m)) { foreach (var x in m) Gone(x); cloth.Remove(l.set); } }
        static CastSheets Load(string set) { return Resources.Load<CastSheets>("Cast/sheets_" + set); }
        static CastSheets Sheets(string set)
        {
            if (set != "foe" || district == "") { var s = Load(set); if (!CastSlim.For(set)) return s; int n = CastSlim.Depth(set, s.colour.depth); return Stack(s, null, n); }
            if (joined) return joined; if (Both != null) return joined = Both(district); var a = Load("foe"); var d = Load(district); if (!d) { Debug.LogError("cast: no sheets for " + district); return a; } return joined = Stack(a, d, a.colour.depth);
        }
        static CastSheets Stack(CastSheets a, CastSheets b, int keep)
        {
            var s = ScriptableObject.CreateInstance<CastSheets>(); s.hideFlags = HideFlags.HideAndDontSave; s.detail = a.detail; s.colour = One(a.colour, b ? b.colour : null, keep); s.normal = One(a.normal, b ? b.normal : null, keep); s.mask = One(a.mask, b ? b.mask : null, keep); return s;
        }
        static Texture2DArray One(Texture2DArray a, Texture2DArray b, int keep)
        {
            var t = new Texture2DArray(a.width, a.height, keep + (b ? b.depth : 0), a.format, a.mipmapCount, !a.isDataSRGB) { name = a.name + (b ? " and " + b.name : " cut"), hideFlags = HideFlags.HideAndDontSave, wrapMode = a.wrapMode, filterMode = a.filterMode, anisoLevel = a.anisoLevel }; t.Apply(false, true);
            for (int i = 0; i < t.depth; i++) for (int m = 0; m < a.mipmapCount; m++) Graphics.CopyTexture(i < keep ? a : b, i < keep ? i : i - keep, m, t, i, m); return t;
        }
        static void Gone(Object o) { if (!o) return; if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
        static void Burn(CastSheets s) { if (!s) return; Gone(s.colour); Gone(s.normal); Gone(s.mask); Gone(s); }
        public static string Weigh() { long all = 0; var sb = new System.Text.StringBuilder(); foreach (var kv in cloth) if (kv.Value[0]) { long n = 0; foreach (var k in new[] { "_Sheet", "_Nrm", "_Msk" }) { var t = (Texture2DArray)kv.Value[0].GetTexture(k); long one = 0; for (int m = 0; m < t.mipmapCount; m++) { int q = Mathf.Max(1, (Mathf.Max(1, t.width >> m) + 3) / 4); one += q * q * 16; } n += one * t.depth; } all += n; sb.Append(kv.Key + " " + ((Texture2DArray)kv.Value[0].GetTexture("_Sheet")).depth + " pictures " + (n / 1e6).ToString("0") + " MB; "); } return (district == "" ? "" : "[" + district + "] ") + sb + "together " + (all / 1e6).ToString("0") + " MB"; }

        // Skin needs its light-bleeding profile registered in a volume; the town's own volumes know nothing about it.
        static Volume skin;
        static void SkinProfile()
        {
#if !ZB_WEB
            if (skin) return; var p = Resources.Load<DiffusionProfileSettings>("Cast/Skin"); if (!p) return;
            var g = new GameObject("cast skin profile") { hideFlags = HideFlags.HideAndDontSave }; skin = g.AddComponent<Volume>(); skin.isGlobal = true; skin.priority = 50;
            skin.profile = ScriptableObject.CreateInstance<VolumeProfile>(); var l = skin.profile.Add<DiffusionProfileList>(true); l.diffusionProfiles.Override(new[] { p });
#endif
        }

        // clouds, ridges, grain and cells in one small box that repeats without a seam
        static Texture3D MakeNoise(int n)
        {
            var r = new System.Random(5); float[] Lattice(int c) { var a = new float[c * c * c]; for (int i = 0; i < a.Length; i++) a[i] = (float)r.NextDouble(); return a; }
            float Smooth(float t) { return t * t * (3 - 2 * t); }
            float At(float[] a, int c, float x, float y, float z)
            {
                x *= c; y *= c; z *= c; int i = (int)x, j = (int)y, k = (int)z; float u = Smooth(x - i), v = Smooth(y - j), w = Smooth(z - k);
                float V(int p, int q, int s) { return a[(p % c) + c * ((q % c) + c * (s % c))]; }
                float L(float p, float q, float t) { return p + (q - p) * t; }
                return L(L(L(V(i, j, k), V(i + 1, j, k), u), L(V(i, j + 1, k), V(i + 1, j + 1, k), u), v), L(L(V(i, j, k + 1), V(i + 1, j, k + 1), u), L(V(i, j + 1, k + 1), V(i + 1, j + 1, k + 1), u), v), w);
            }
            float[] a3 = Lattice(3), a6 = Lattice(6), a12 = Lattice(12), a24 = Lattice(24), b4 = Lattice(4), b8 = Lattice(8), b16 = Lattice(16);
            var pts = new Vector3[60]; for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble());
            var px = new Color32[n * n * n];
            for (int z = 0, o = 0; z < n; z++) for (int y = 0; y < n; y++) for (int x = 0; x < n; x++, o++)
            {
                float X = (x + .5f) / n, Y = (y + .5f) / n, Z = (z + .5f) / n;
                float c = At(a3, 3, X, Y, Z) * .42f + At(a6, 6, X, Y, Z) * .30f + At(a12, 12, X, Y, Z) * .18f + At(a24, 24, X, Y, Z) * .10f; c = Mathf.Clamp01((c - .5f) * 1.7f + .5f);
                float g = 1 - Mathf.Abs(At(b4, 4, X, Y, Z) * .55f + At(b8, 8, X, Y, Z) * .30f + At(b16, 16, X, Y, Z) * .15f - .5f) * 4.2f;
                float d = 9; foreach (var p in pts) { float dx = Mathf.Abs(p.x - X), dy = Mathf.Abs(p.y - Y), dz = Mathf.Abs(p.z - Z); dx = Mathf.Min(dx, 1 - dx); dy = Mathf.Min(dy, 1 - dy); dz = Mathf.Min(dz, 1 - dz); d = Mathf.Min(d, dx * dx + dy * dy + dz * dz); }
                px[o] = new Color(c, Mathf.Clamp01(g), (float)r.NextDouble() * .5f + At(a24, 24, X, Y, Z) * .5f, Mathf.Clamp01(1 - Mathf.Sqrt(d) * 5.5f));
            }
            var t = new Texture3D(n, n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave }; t.SetPixels32(px); t.Apply(true, true); return t;
        }
    }
}

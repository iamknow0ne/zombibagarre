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

        public static void Forget() { looks.Clear(); cloth.Clear(); }   // after an import
        public static void Rain(float wet) { Shader.SetGlobalFloat(WetId, wet); }

        public static CastLook Look(string id)
        {
            if (looks.TryGetValue(id, out var l) && l) return l;
            l = Resources.Load<CastLook>("Cast/Looks/" + id); if (!l) Debug.LogError("cast: no look called " + id); return looks[id] = l;
        }

        // [0] solid, [1] see-through cards. One pair per body because the row number sits in the material.
        public static Material[] Dress(string set, int row, int piece = 0)
        {
            var b = Base(set); var m = new[] { new Material(b[0]), new Material(b[1]) };
            foreach (var x in m) { x.hideFlags = HideFlags.HideAndDontSave; x.SetFloat(RowId, row); x.SetFloat(PieceId, piece); }
            return m;
        }

        // as many materials as the mesh has parts: some people have no hair
        public static Material[] Fit(Mesh m, Material[] a) { return m.subMeshCount >= a.Length ? a : new[] { a[0] }; }

        public static void Assign(Material[] m, int row, int piece) { foreach (var x in m) { x.SetFloat(RowId, row); x.SetFloat(PieceId, piece); } }

        static Material[] Base(string set)
        {
            if (cloth.TryGetValue(set, out var m) && m[0]) return m;
            var s = Resources.Load<CastSheets>("Cast/sheets_" + set); m = new Material[2];
            for (int i = 0; i < 2; i++)
            {
                var src = Resources.Load<Material>("Cast/ZBCast"); m[i] = new Material(src) { name = "cast " + set + (i == 0 ? "" : " cards"), hideFlags = HideFlags.HideAndDontSave };
                m[i].SetTexture("_Sheet", s.colour); m[i].SetTexture("_Nrm", s.normal); m[i].SetTexture("_Msk", s.mask); m[i].SetTexture("_Det", s.detail);
            }
            return cloth[set] = m;
        }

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

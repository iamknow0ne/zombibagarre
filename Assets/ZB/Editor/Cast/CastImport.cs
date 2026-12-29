using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB.Cast.Ed
{
    // Turns what Tools/Cast wrote into Unity assets under Resources/Cast.
    public static class CastImport
    {
        const string Res = "Assets/ZB/Resources/Cast/", Tex = "Tools/out/tex/", Raw = "Tools/out/";

        [Serializable] class Head
        {
            public string id, set, district; public int verts; public int[] tris; public string[] bones; public float[] joints, rot; public float height, jaw;
            public string[] extraNames; public int[] extraParents;
        }

        public static string Looks(string filter = "")
        {
            Directory.CreateDirectory(Res + "Looks"); var sb = new StringBuilder(); int n = 0;
            foreach (var f in Directory.GetFiles(Raw, "*.zbm").OrderBy(x => x)) if (filter == "" || filter.Split(' ').Contains(Path.GetFileNameWithoutExtension(f))) { var w = System.Diagnostics.Stopwatch.StartNew(); sb.Append(One(f) + " " + w.ElapsedMilliseconds + "ms; "); n++; }
            AssetDatabase.SaveAssets(); Wardrobe.Forget(); return n + " looks: " + sb;
        }

        static string One(string file)
        {
            using (var r = new BinaryReader(File.OpenRead(file)))
            {
                r.ReadInt32(); var h = JsonUtility.FromJson<Head>(Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()))); int n = h.verts;
                Vector3[] V3() { var a = new Vector3[n]; for (int i = 0; i < n; i++) a[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
                Vector4[] V4() { var a = new Vector4[n]; for (int i = 0; i < n; i++) a[i] = new Vector4(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); return a; }
                string p = Res + "Looks/" + h.id + ".asset"; var look = AssetDatabase.LoadAssetAtPath<CastLook>(p); bool fresh = !look; if (fresh) look = ScriptableObject.CreateInstance<CastLook>();
                var m = look.mesh ? look.mesh : new Mesh(); m.Clear(); m.name = h.id; m.indexFormat = IndexFormat.UInt32;
                m.vertices = V3(); m.normals = V3(); m.SetUVs(0, V4()); m.SetUVs(1, V4()); m.SetUVs(2, V4());
                var col = new Color32[n]; for (int i = 0; i < n; i++) col[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); m.colors32 = col;
                var bi = r.ReadBytes(n * 4); var bw = new BoneWeight[n];
                for (int i = 0; i < n; i++) bw[i] = new BoneWeight { boneIndex0 = bi[i * 4], boneIndex1 = bi[i * 4 + 1], boneIndex2 = bi[i * 4 + 2], boneIndex3 = bi[i * 4 + 3], weight0 = r.ReadSingle(), weight1 = r.ReadSingle(), weight2 = r.ReadSingle(), weight3 = r.ReadSingle() };
                m.boneWeights = bw; int parts = h.tris[1] > 0 ? 2 : 1; m.subMeshCount = parts;   // an empty submesh crashes Unity's LOD builder
                for (int s = 0; s < parts; s++) { var t = new int[h.tris[s]]; for (int i = 0; i < t.Length; i++) t[i] = r.ReadInt32(); m.SetTriangles(t, s, false); }
                Spots(look, m); Bones(look, h); var bp = new Matrix4x4[look.joints.Length]; for (int i = 0; i < bp.Length; i++) bp[i] = Matrix4x4.TRS(look.joints[i], look.bind[i], Vector3.one).inverse; m.bindposes = bp;
                m.RecalculateBounds(); m.RecalculateTangents(); string lod = Lods(m);
                look.id = h.id; look.set = string.IsNullOrEmpty(h.set) ? "foe" : h.set; look.district = h.district ?? ""; look.height = h.height; look.jaw = h.jaw; look.mesh = m;
                if (fresh) AssetDatabase.CreateAsset(look, p); if (!AssetDatabase.Contains(m)) AssetDatabase.AddObjectToAsset(m, look);
                EditorUtility.SetDirty(look); EditorUtility.SetDirty(m); return h.id + " " + n + lod;
            }
        }

        static void Bones(CastLook l, Head h)
        {
            int n = h.joints.Length / 3; l.joints = new Vector3[n]; l.bind = new Quaternion[n]; l.offsets = new Vector3[n]; l.extraNames = h.extraNames ?? new string[0]; l.extraParents = h.extraParents ?? new int[0];
            for (int i = 0; i < n; i++)
            {
                l.joints[i] = new Vector3(h.joints[i * 3], h.joints[i * 3 + 1], h.joints[i * 3 + 2]); var q = h.rot; int k = i * 9;
                l.bind[i] = Quaternion.LookRotation(new Vector3(q[k + 2], q[k + 5], q[k + 8]), new Vector3(q[k + 1], q[k + 4], q[k + 7]));
            }
            for (int i = 0; i < Rig.Count; i++) if (h.bones[i] != Rig.Names[i]) throw new Exception("bone order differs: " + h.bones[i] + " / " + Rig.Names[i]);
            for (int i = 0; i < n; i++) { int p = i < Rig.Count ? Rig.Parent[i] : l.extraParents[i - Rig.Count]; l.offsets[i] = p < 0 ? l.joints[i] : Quaternion.Inverse(l.bind[p]) * (l.joints[i] - l.joints[p]); }
            l.legs = l.offsets[Rig.ShinL].magnitude + l.offsets[Rig.FootL].magnitude; l.sole = l.joints[Rig.FootL].y;
        }

        // about 1800 points spread over the solid part, remembered with the limb they belong to
        static void Spots(CastLook l, Mesh m)
        {
            var rest = new List<Vector4>(); m.GetUVs(1, rest); var kind = new List<Vector4>(); m.GetUVs(2, kind); var id = m.GetTriangles(0).Distinct().Where(i => Mathf.RoundToInt(kind[i].w) != 5 && Mathf.RoundToInt(kind[i].w) != 7).ToArray();
            int step = Mathf.Max(1, id.Length / 1800); var a = new List<Vector3>(); var b = new List<byte>(); for (int i = 0; i < id.Length; i += step) { a.Add(rest[id[i]]); b.Add((byte)Mathf.RoundToInt(rest[id[i]].w)); }
            l.spots = a.ToArray(); l.spotLimb = b.ToArray();
        }

        static string Lods(Mesh m)
        {
#if UNITY_6000_2_OR_NEWER
            UnityEditor.MeshLodUtility.GenerateMeshLods(m, 5); var s = " lod"; for (int i = 0; i < m.lodCount; i++) s += "/" + (m.GetLod(0, i).indexCount + (m.subMeshCount > 1 ? m.GetLod(1, i).indexCount : 0)) / 3; return s;
#else
            return "";
#endif
        }

        // the one material everything is cut from
        public static string Material()
        {
            Directory.CreateDirectory(Res); var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ZB/Shaders/Cast/ZBCast.shadergraph"); string p = Res + "ZBCast.mat"; var m = AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(p);
            if (!m) { m = new UnityEngine.Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh; m.SetFloat("_AlphaCutoffEnable", 1); m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 2); m.SetFloat("_MaterialID", 0); m.SetFloat("_ReceivesSSR", 1); UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(m);
            string sk = Res + "Skin.asset"; if (!AssetDatabase.LoadMainAssetAtPath(sk)) AssetDatabase.CopyAsset("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/SkinDiffusionProfile.asset", sk);
            EditorUtility.SetDirty(m); AssetDatabase.SaveAssets(); return sh.name + " passes " + sh.passCount + " keywords " + string.Join(" ", m.shaderKeywords);
        }

        public static string ShaderErrors()
        {
            var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/ZB/Shaders/Cast/ZBCast.shadergraph"); var d = ShaderUtil.GetShaderData(sh); var sb = new StringBuilder(); var il = AssetImporter.GetImportLog("Assets/ZB/Shaders/Cast/ZBCast.shadergraph"); if (il) foreach (var e in il.logEntries) sb.Append(e.message + "\n"); var su = d.ActiveSubshader; for (int i = 0; su != null && i < su.PassCount; i++) sb.Append(su.GetPass(i).Name + " ");
            foreach (var m in ShaderUtil.GetShaderMessages(sh).Take(12)) sb.Append("\n" + m.severity + " " + m.message + " " + Path.GetFileName(m.file) + ":" + m.line + " " + m.messageDetails.Split('\n')[0]); return sb.ToString();
        }

        // PNG slices -> compressed texture arrays. Sizes may differ per map.
        public static string Sheets(string set = "foe")
        {
            Directory.CreateDirectory(Res); string p = Res + "sheets_" + set + ".asset"; var s = AssetDatabase.LoadAssetAtPath<CastSheets>(p); bool fresh = !s; if (fresh) { s = ScriptableObject.CreateInstance<CastSheets>(); AssetDatabase.CreateAsset(s, p); }
            bool small = set == "foe" || set == "garden" || set == "dredger" || set == "bloom"; int big = small ? 1024 : 2048;
            Put(ref s.colour, s, set + "_a_", big, TextureFormat.BC7, true); Put(ref s.normal, s, set + "_n_", small ? 512 : big, TextureFormat.BC5, false); Put(ref s.mask, s, set + "_m_", big / 2, TextureFormat.BC7, false);
            string dp = Res + "detail.asset"; var det = AssetDatabase.LoadAssetAtPath<Texture2DArray>(dp); if (!det) { det = Pack("detail_", 512, TextureFormat.BC7, false); AssetDatabase.CreateAsset(det, dp); }
            s.detail = det; EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); Wardrobe.Forget(); return set + " sheets " + s.colour.depth;
        }

        static void Put(ref Texture2DArray slot, UnityEngine.Object owner, string prefix, int size, TextureFormat f, bool srgb)
        {
            var a = Pack(prefix, size, f, srgb);
            if (slot) { AssetDatabase.RemoveObjectFromAsset(slot); UnityEngine.Object.DestroyImmediate(slot, true); }
            AssetDatabase.AddObjectToAsset(a, owner); slot = a;
        }

        static Texture2DArray Pack(string prefix, int size, TextureFormat f, bool srgb)
        {
            var files = Directory.GetFiles(Tex, prefix + "*.png").OrderBy(x => x.Length).ThenBy(x => x, StringComparer.Ordinal).ToArray(); if (files.Length == 0) throw new Exception("no slices " + prefix);
            var arr = new Texture2DArray(size, size, files.Length, f, true, !srgb) { name = prefix.Trim('_'), wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 6 };
            for (int i = 0; i < files.Length; i++)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, !srgb); t.LoadImage(File.ReadAllBytes(files[i]));
                if (t.width != size)
                {   // box down on the GPU
                    var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear); Graphics.Blit(t, rt); UnityEngine.Object.DestroyImmediate(t);
                    t = new Texture2D(size, size, TextureFormat.RGBA32, true, !srgb); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply(true); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt);
                }
                EditorUtility.CompressTexture(t, f, UnityEditor.TextureCompressionQuality.Fast);
                for (int mip = 0; mip < t.mipmapCount; mip++) arr.SetPixelData(t.GetPixelData<byte>(mip), mip, i);
                UnityEngine.Object.DestroyImmediate(t);
            }
            arr.Apply(false, false); var so = new SerializedObject(arr); var ir = so.FindProperty("m_IsReadable"); if (ir != null) { ir.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } return arr;
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Makes every effect material from the sheets in Art/Fx. ZB.Ed.FxImport.All() after new sheets arrive.
namespace ZB.Ed
{
    public static class FxImport
    {
        const string Res = "Assets/ZB/Resources/Fx/", Art = "Assets/ZB/Art/Fx/";
        static Texture2D T(string p) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + p + ".png"); }
        static Material Mat(string name, string shader, System.Action<Material> set)
        {
            string path = Res + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool fresh = !m; if (fresh) m = new Material(Shader.Find(shader)); else m.shader = Shader.Find(shader);
            set(m); if (shader.StartsWith("HDRP")) HDMaterial.ValidateMaterial(m); if (fresh) AssetDatabase.CreateAsset(m, path); EditorUtility.SetDirty(m); return m;
        }
        static void Fx(string name, int mode, string a = null, string b = null, float gain = 1, float soft = .4f, float near = .5f, bool flip = false, float albedo = 1, float heat = 1, int queue = 3000)
        {
            Mat("fx_" + name, "ZB/Fx", m => { m.SetFloat("_Mode", mode); m.SetTexture("_Tex", a == null ? null : T(a)); m.SetTexture("_Tex2", b == null ? null : T(b)); m.SetFloat("_Gain", gain); m.SetFloat("_Soft", soft); m.SetFloat("_Near", near); m.SetFloat("_Flip", flip ? 1 : 0); m.SetFloat("_Albedo", albedo); m.SetFloat("_Heat", heat); m.renderQueue = queue; });
        }
        static void Solid(string name, Color c, float metal, float smooth, bool clear = false) { Mat("bit_" + name, "HDRP/Lit", m => { m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); m.SetFloat("_DoubleSidedEnable", clear ? 1 : 0); m.enableInstancing = true; }); }
        static void Decal(string name, string sheet, float order)
        {
            Mat("mark_" + name, "HDRP/Decal", m =>
            {
                m.SetTexture("_BaseColorMap", T("Tex/" + sheet + "_d")); m.SetTexture("_NormalMap", T("Tex/" + sheet + "_n")); m.SetTexture("_MaskMap", T("Tex/" + sheet + "_k")); m.SetColor("_BaseColor", Color.white); m.SetFloat("_NormalScale", 1); m.SetFloat("_AffectAlbedo", 1); m.SetFloat("_AffectNormal", 1); m.SetFloat("_AffectMetal", 1); m.SetFloat("_AffectSmoothness", 1); m.SetFloat("_AffectAO", 0); m.SetFloat("_AffectEmission", 0);
                m.SetFloat("_NormalBlendSrc", 0); m.SetFloat("_MaskBlendSrc", 0); m.SetFloat("_Metallic", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_DecalBlend", 1); m.SetFloat("_DrawOrder", order); m.enableInstancing = true;
            });
        }
        [MenuItem("ZB/Arms/Rebuild effect materials")]
        public static string All()
        {
            Directory.CreateDirectory(Res);
            foreach (var p in Directory.GetFiles(Art + "Sheets", "*.png")) { var t = (TextureImporter)AssetImporter.GetAtPath(p); if (t.wrapMode == TextureWrapMode.Clamp && t.alphaSource == TextureImporterAlphaSource.FromInput && !t.streamingMipmaps) continue; t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = false; t.streamingMipmaps = false; t.mipmapEnabled = true; t.sRGBTexture = false; t.SaveAndReimport(); }
            foreach (var n in new[] { "blood", "holes" }) foreach (var k in new[] { "d", "n", "k" }) { var t = (TextureImporter)AssetImporter.GetAtPath(Art + "Tex/" + n + "_" + k + ".png"); if (!t || t.wrapMode == TextureWrapMode.Clamp && !t.streamingMipmaps) continue; t.wrapMode = TextureWrapMode.Clamp; t.streamingMipmaps = false; t.alphaIsTransparency = k == "d"; t.SaveAndReimport(); }
            Fx("smoke", 0, "Sheets/puff_a_k", "Sheets/puff_b_k", soft: .35f, near: .7f, flip: true); Fx("plume", 0, "Sheets/plume_a_k", "Sheets/plume_b_k", soft: .8f, near: 1.4f, flip: true); Fx("mist", 0, "Sheets/puff_a_k", "Sheets/puff_b_k", soft: .15f, near: .5f, flip: true);
            Fx("blast", 1, "Sheets/blast_a_k", "Sheets/blast_b_k", gain: 1.0f, soft: .5f, near: 1.2f, flip: true, heat: 1.15f, queue: 3010); Fx("fire", 2, "Sheets/fire_b_k", gain: 1.25f, soft: .25f, near: .6f, flip: true, heat: 1.05f, queue: 3020); Fx("lick", 2, "Sheets/lick_b_k", gain: 1.35f, soft: .25f, near: .6f, flip: true, heat: 1.1f, queue: 3021);
            Fx("spark", 3, gain: 5, soft: 0, near: .2f, queue: 3030); Fx("ember", 3, gain: 3.2f, soft: 0, near: .2f, queue: 3030); Fx("tracer", 3, gain: 4, soft: 0, near: .6f, queue: 3031); Fx("glow", 4, gain: .55f, soft: .5f, near: .5f, queue: 3032); Fx("flash", 5, "Sheets/flash_k", gain: 2.4f, soft: .08f, near: .12f, queue: 3033);
            Fx("spurt", 6, "Tex/spurt_k", soft: .08f, near: .4f, queue: 3015); Fx("drop", 10, soft: 0, near: .25f, queue: 3016); Fx("water", 10, soft: 0, near: .25f, queue: 3016); Fx("blade", 7, gain: 1, soft: .10f, near: .3f, queue: 3025); Fx("arc", 8, gain: 2.2f, soft: 0, near: .2f, queue: 3034); Fx("ring", 9, soft: 0, near: .5f, queue: 3002);
            Solid("brass", new Color(.80f, .55f, .24f), 1, .74f); Solid("hull", new Color(.34f, .030f, .022f), 0, .56f); Solid("steel", new Color(.42f, .41f, .40f), 1, .55f); Solid("stone", new Color(.26f, .25f, .235f), 0, .22f); Solid("wood", new Color(.40f, .26f, .14f), 0, .2f); Solid("flesh", new Color(.13f, .010f, .008f), 0, .78f);
            Solid("ice", new Color(.62f, .74f, .82f), 0, .88f); Solid("glass", new Color(.42f, .50f, .50f), 0, .95f, true); Decal("blood", "blood", 2); Decal("holes", "holes", 1);
            AssetDatabase.SaveAssets(); return "effect materials made";
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

// One button that sets up the interface's pictures and (re)makes its font and panel assets.
// Deliberately no AssetPostprocessor: adding one makes Unity import every texture of the project again.
namespace ZB.Ed
{
    public static class UiSetup
    {
        const string Dir = "Assets/ZB/Resources/Ui/";

        [MenuItem("Zombie Bagarre/Interface assets")]
        public static string Make()
        {
            if (!AssetDatabase.IsValidFolder(Dir + "Photos")) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Photos"); Pictures(); Font("affiche", "LeagueGothic", 150, 14); Font("stencil", "BigShouldersStencil-Black", 130, 12); Font("text", "B612-Regular", 90, 9); Font("textbold", "B612-Bold", 90, 9); Font("mono", "B612Mono-Regular", 90, 9); Font("monobold", "B612Mono-Bold", 90, 9); Font("type", "CourierPrime-Regular", 90, 9); Font("typebold", "CourierPrime-Bold", 90, 9);
            if (!File.Exists(Dir + "theme.tss")) { File.WriteAllText(Dir + "theme.tss", "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(Dir + "theme.tss"); }
            var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(Dir + "Panel.asset"); if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, Dir + "Panel.asset"); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Dir + "theme.tss"); p.scaleMode = PanelScaleMode.ConstantPixelSize; p.scale = 1; p.sortingOrder = 100; p.targetTexture = null; EditorUtility.SetDirty(p); AssetDatabase.SaveAssets(); return "made";
        }

        // Pictures are drawn at many sizes and must stay crisp: mipmaps, no power-of-two stretching, line art uncompressed. Kept in the .meta files.
        [MenuItem("Zombie Bagarre/Interface pictures")]
        public static string Pictures()
        {
            int n = 0; AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir + "Art", Dir + "Icons", Dir + "Guns", Dir + "Photos" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(id); if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) continue; bool line = path.Contains("/Icons/") || path.Contains("/Guns/") || path.Contains("shade") || path.Contains("vignette") || path.Contains("soft");
                    t.textureType = TextureImporterType.Default; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = path.EndsWith("board.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.mipmapFilter = TextureImporterMipFilter.KaiserFilter; t.filterMode = FilterMode.Trilinear;
                    t.maxTextureSize = 2048; t.sRGBTexture = true; t.anisoLevel = 1; t.textureCompression = line ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; if (EditorUtility.IsDirty(t)) { t.SaveAndReimport(); n++; }
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            return n + " pictures";
        }

        static void Font(string name, string source, int size, int pad)
        {
            string path = Dir + "Fonts/" + name + ".asset"; if (File.Exists(path)) return;
            var f = AssetDatabase.LoadAssetAtPath<Font>(Dir + "Fonts/" + source + ".ttf"); var a = FontAsset.CreateFontAsset(f, size, pad, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true); a.name = name;
            AssetDatabase.CreateAsset(a, path); a.atlasTexture.name = name + " atlas"; a.material.name = name + " material"; AssetDatabase.AddObjectToAsset(a.atlasTexture, a); AssetDatabase.AddObjectToAsset(a.material, a);
            // the letters both languages use, so nothing is rasterised in the middle of a fight
            a.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 ÀÂÇÉÈÊËÎÏÔŒÙÛÜàâçéèêëîïôœùûü.,;:!?'’“”«»()/+-–×%&…·°\u00A0", out _); EditorUtility.SetDirty(a);
        }
    }
}

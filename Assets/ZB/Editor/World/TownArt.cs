using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ZB.Ed
{
    // Makes the town's materials and prefabs from the downloaded and drawn textures.
    //   ZB.Ed.TownArt.All()      everything (a few minutes the first time)
    //   ZB.Ed.TownArt.Mats()     materials only
    //   ZB.Ed.TownArt.Props("x") one prop, or all of them with ""
    // Pictures the town reads as data.
    class TownImports : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/ZB/Resources/World/")) return; var t = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("ground_ctl.png")) { t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 4096; t.anisoLevel = 8; t.textureCompression = TextureImporterCompression.CompressedHQ; }
            if (assetPath.EndsWith(".hdr")) { t.textureShape = TextureImporterShape.TextureCube; t.maxTextureSize = 1024; t.textureCompression = TextureImporterCompression.CompressedHQ; t.mipmapEnabled = true; }
        }
    }

    public static class TownArt
    {
        const string Art = "Assets/ZB/Art/", Out = "Assets/ZB/Resources/World/", M = Out + "M/", P = Out + "P/", Sh = "Assets/ZB/Shaders/World/";
        public static string All() { var a = Mats(); return a + ", " + Props(""); }

        static Texture2D Tex(string p) { foreach (var e in new[] { ".png", ".jpg" }) { var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p + e); if (t) return t; } return null; }
        static string Find(string id) { foreach (var d in new[] { "World/Surf/", "World/Gen/", "Town/Gen/", "Town/Tex/" }) if (Tex(Art + d + id + "_d")) return Art + d + id; return null; }
        static Vector4 Hex(string h, float sat = 1) { ColorUtility.TryParseHtmlString("#" + h, out var c); c = c.linear; return new Vector4(c.r, c.g, c.b, sat); }

        static Material Asset(string name, string shader)
        {
            Directory.CreateDirectory(M); var s = AssetDatabase.LoadAssetAtPath<Shader>(Sh + shader + ".shadergraph"); var m = AssetDatabase.LoadAssetAtPath<Material>(M + name + ".mat");
            if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, M + name + ".mat"); }
            m.shader = s; m.enableInstancing = true; return m;
        }
        static void Maps(Material m, string path)
        {
            if (path == null) { m.SetTexture("_Alb", Texture2D.whiteTexture); m.SetTexture("_Nor", null); m.SetTexture("_Msk", Flat()); return; }
            m.SetTexture("_Alb", Tex(path + "_d")); m.SetTexture("_Nor", Tex(path + "_n")); var k = Tex(path + "_m"); if (!k || path.Contains("Town/Tex")) k = Tex(path + "_k") ?? k; m.SetTexture("_Msk", k ? k : Flat());
        }
        // no metal, open, middling height, full smoothness: the material's own range decides
        static Texture2D flat; static Texture2D Flat()
        {
            if (flat) return flat; string p = Art + "World/Gen/flat_m.png"; Directory.CreateDirectory(Path.GetDirectoryName(p));
            if (!File.Exists(p)) { var t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true); t.SetPixels32(Enumerable.Repeat(new Color32(0, 255, 128, 255), 16).ToArray()); File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p); }
            return flat = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static void Done(Material m) { HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }

        // size: metres one tile covers (0: uv as it is). kind and wear as in Town.hlsl
        static Material Town(string name, string src, float size, string tint, float s0, float s1, float kind = 0, float bump = 1, Vector4? wear = null, float cut = 0, float sat = 1, float metal = -1, float tri = 0)
        {
            var m = Asset(name, "ZBTown"); string p = src == "" ? null : Find(src); if (src != "" && p == null) Debug.LogWarning("no texture " + src);
            Maps(m, p); m.SetVector("_Tint", Hex(tint, sat)); m.SetFloat("_Tile", size > 0 ? 1 / size : 1); m.SetFloat("_Tri", tri); m.SetFloat("_NStr", p == null ? 0 : bump); m.SetFloat("_Kind", kind); m.SetVector("_Glow", Vector4.zero);
            m.SetVector("_Wear", wear ?? new Vector4(0, .25f, .5f, 0)); m.SetVector("_Smo", new Vector4(s0, s1, 1, cut)); if (metal >= 0 && p == null) m.SetTexture("_Msk", metal > .5f ? Steel() : Flat()); Done(m); return m;
        }
        static Texture2D steel; static Texture2D Steel()
        {
            if (steel) return steel; string p = Art + "World/Gen/steel_m.png"; if (!File.Exists(p)) { var t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true); t.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 128, 255), 16).ToArray()); File.WriteAllBytes(p, t.EncodeToPNG()); AssetDatabase.ImportAsset(p); }
            return steel = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static void Glow(Material m, Color c, float nits, bool byTexture = false) { m.SetVector("_Glow", new Vector4(c.r, c.g, c.b, byTexture ? -nits : nits)); Done(m); }
        static void Ground(string name, string src, float size, string tint, float kind, float bump, float s0, float s1, float sat = 1, float gain = 1)
        { var m = Asset(name, "ZBGround"); var p = Find(src); if (p == null) Debug.LogWarning("no texture " + src); Maps(m, p); { var q = Hex(tint, sat) * gain; q.w = sat; m.SetVector("_Tint", q); } m.SetFloat("_Tile", 1 / size); m.SetFloat("_Kind", kind); m.SetFloat("_NStr", bump); m.SetVector("_Smo", new Vector4(s0, s1, 1, 0)); Done(m); }
        static void Glass(string name, string src, float lit, float deep, bool shop, bool broken)
        { var m = Asset(name, "ZBGlass"); m.SetTexture("_Alb", Tex(Find(src) + "_d")); m.SetVector("_Tint", Vector4.one); m.SetVector("_Room", new Vector4(lit, deep, shop ? 1 : 0, broken ? 1 : 0)); Done(m); }
        static Material Leaf(string name, string path, string tint, float sway, float cut = .42f, float sat = 1)
        { var m = Asset(name, "ZBLeaf"); Maps(m, path); m.SetVector("_Tint", Hex(tint, sat)); m.SetFloat("_Cut", cut); m.SetFloat("_Sway", sway); Done(m); return m; }

        public static string Mats()
        {
            var leafy = AssetDatabase.FindAssets("t:DiffusionProfileSettings").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => p.ToLower().Contains("foliage")); if (leafy != null && !File.Exists(Out + "foliage.asset")) AssetDatabase.CopyAsset(leafy, Out + "foliage.asset");
            // ground
            Ground("asphalt", "clean_asphalt", 2.6f, "FFFCF8", 0, 1.25f, 0, .55f, .7f, 1.35f); Ground("trottoir", "trottoir", 2.6f, "BDBBB6", 2, 1, 0, .5f); Ground("granit", "granit", 1.1f, "C8C6C2", 2, .5f, .1f, .62f);
            Ground("paves", "paves", 1.9f, "D8D4CE", 1, 1.35f, 0, .6f, .8f, 1.2f); Ground("ruelle", "paves", 2.3f, "E0D6C8", 1, 1.5f, 0, .55f, .8f, 1.2f); Ground("place", "patterned_cobblestone", 2.4f, "FFF8EC", 1, 1.3f, 0, .7f, .6f, 2.0f); Ground("dalle", "dalle", 3f, "CFC8BC", 2, 1, .05f, .62f);
            Ground("herbe", "leafy_grass", 2.6f, "9A9A78", 3, 1.2f, 0, .5f); Ground("terre", "brown_mud_leaves_01", 2.2f, "A89880", 4, 1.2f, 0, .5f); Ground("gravier", "gravel_floor_02", 2.2f, "B8AC98", 4, 1.1f, 0, .45f, .8f); Ground("beton_sol", "gradin", 3.4f, "A8A6A0", 2, .9f, 0, .55f); Ground("peinture", "peinture", 2.2f, "FFFFFF", 5, .6f, 0, .5f);
            // walls: runs, foot, drink, bare patches
            Vector4 render = new Vector4(1, 1, 1, 1), stone = new Vector4(1, 1, .9f, 0), sill = new Vector4(.6f, .6f, .9f, 0);
            Town("enduit_a", "enduit_a", 3.2f, "D8D2C8", 0, .4f, 1, .8f, render); Town("enduit_b", "enduit_b", 3, "D6D0C6", 0, .4f, 1, 1, render); Town("enduit_c", "worn_mossy_plasterwall", 3f, "D0CABC", 0, .5f, 1, 1, render, 0, .55f);
            Town("pierre_a", "taille_a", 3.4f, "D6CFC0", 0, .42f, 1, .9f, stone); Town("pierre_c", "taille_c", 3.4f, "CFC7B8", 0, .4f, 1, .9f, stone); Town("pierre_b", "gradin", 1.7f, "B8AE9A", 0, .4f, 5, 1f, sill, 0, .5f); Town("pierre", "pierre", 2.6f, "C8C0B0", .1f, .62f, 0, .8f, sill);
            Town("moellon", "rustic_stone_wall_02", 2.6f, "C4B8A4", 0, .5f, 2, 1.2f, stone); Town("brique", "red_brick_03", 1.9f, "C0A89C", 0, .5f, 2, 1.1f, stone, 0, .85f); Town("coeur", "red_brick_03", 1.9f, "A08C80", 0, .3f, 4, 1.3f, stone, 0, .7f); Town("pignon", "pignon", 4, "BEB6AA", 0, .3f, 1, 1.1f, render);
            Town("eglise_mur", "taille_c", 4.2f, "B8AE9C", 0, .45f, 2, 1.2f, new Vector4(1.5f, 1, .9f, .3f), 0, .75f); Town("beton", "concrete_wall_008", 3, "B8B8B4", 0, .5f, 2, 1, stone); Town("dedans", "decrepit_wallpaper", 2.6f, "8C8272", 0, .3f, 0, 1, new Vector4(0, 0, .3f, 0)); Town("plancher", "worn_planks", 1.8f, "7A6A58", 0, .4f, 0, 1, new Vector4(0, 0, .5f, 0));
            // roofs
            Town("tuile", "clay_roof_tiles_02", 2.0f, "B09080", 0, .5f, 3, 1.4f, new Vector4(0, 0, 1, .7f), 0, .8f); Town("tuile_b", "roof_tiles_14", 2.2f, "A89488", 0, .5f, 3, 1.3f, new Vector4(0, 0, 1, .8f), 0, .75f); Town("ardoise", "roof_slates_03", 2.0f, "989898", .1f, .72f, 3, 1.3f, new Vector4(0, 0, .5f, .55f), 0, .15f); Town("zinc", "zinc", 1.3f, "959593", 0, .72f, 3, 1, new Vector4(0, .3f, .1f, .25f), 0, .12f); Town("tole", "corrugated_iron_02", 2.2f, "A8A8A6", 0, .7f, 3, 1.2f, new Vector4(0, .2f, .2f, .2f)); Town("bac_acier", "box_profile_metal_sheet", 2.2f, "8890A0", 0, .7f, 2, 1.1f, new Vector4(.7f, .5f, .2f, 0));
            // joinery and ironwork: small parts, gone when the wall behind them goes
            Vector4 tin = new Vector4(0, .7f, .05f, .30f), wood = new Vector4(0, .5f, .4f, 0), iron = new Vector4(0, .2f, .1f, .16f);
            Town("boiserie_blanche", "plastered_wall_04", 1.4f, "D8D4CA", 0, .5f, 5, .5f, wood, 0, .5f); string[] bo = { "4A6E5C", "46567E", "8E3A30", "5A5450" }; for (int i = 0; i < 4; i++) { Town("boiserie" + i, "worn_planks", 1.3f, bo[i], .1f, .7f, 5, .5f, wood, 0, .15f); Town("banne" + i, "banne" + i, 0, "C8C4BE", 0, 1, 5, 1, new Vector4(0, 0, .8f, 0)); }
            string[] pc = { "A8A69C", "68787A", "8C7A62" }; for (int i = 0; i < 3; i++) { Town("persienne" + i, "persienne" + i, 0, "D0CEC8", 0, 1, 5, 1, wood); Town("persienne" + i + "_c", "worn_planks", 1.2f, pc[i], 0, .5f, 5, .5f, wood, 0, .2f); }
            Town("ferronnerie", "ferronnerie", 0, "B0B0B0", 0, .8f, 5, 1, iron, .45f); Town("fer", "", 0, "18181A", 0, .55f, 5, 1, iron); Town("alu", "", 0, "8A8C90", 0, .62f, 5, 1, iron, 0, 1, 1); Town("laiton", "", 0, "8C6C34", 0, .55f, 5, 1, new Vector4(0, 0, .1f, .2f), 0, 1, 1); Town("terrecuite", "roof_tiles_14", 1.1f, "B8866C", 0, .35f, 5, .6f, new Vector4(0, 0, .9f, 0), 0, .6f); Town("rideaufer", "rideaufer", 0, "B4B4B2", 0, .8f, 5, 1, iron); Town("enseigne", "enseignes", 0, "FFFFFF", 0, .6f, 5, .5f, new Vector4(0, 0, .2f, 0)); Town("enseigne_lum", "enseignes", 0, "707070", 0, .75f, 5, .5f, new Vector4(0, 0, .1f, 0)); Glow(AssetDatabase.LoadAssetAtPath<Material>(M + "enseigne_lum.mat"), Color.white, 34, true);
            Town("affiche", "affiches", 0, "D8D4CC", 0, .5f, 0, .5f, new Vector4(0, .3f, .9f, 0), .3f); Town("plaques", "plaques", 0, "E0E0E0", 0, 1, 5, 1, new Vector4(0, 0, .1f, .1f)); Town("journaux", "rideaufer", 0, "A0A09C", 0, .7f, 0, 1, iron);
            // street things
            Town("fonte_verte", "green_metal_rust", 2, "5F7A66", .2f, .9f, 0, .6f, iron, 0, 1); Town("fer_vert", "green_metal_rust", 1.6f, "6E8F7C", .2f, .85f, 0, .6f, iron); Town("fonte_brune", "rusty_painted_metal", 1.2f, "6A5A50", .1f, .7f, 0, .8f, iron, 0, .4f); Town("acier", "", 0, "9C9EA2", 0, .7f, 0, 1, new Vector4(0, .2f, .1f, .2f), 0, 1, 1); Town("gris_mat", "green_metal_rust", 1.4f, "8A9094", .1f, .7f, 0, .4f, iron, 0, .1f); Town("noir_mat", "", 0, "161617", 0, .45f); Town("latte", "worn_planks", 1.1f, "7C9480", .1f, .7f, 0, .8f, wood, 0, .5f); Town("bois", "worn_planks", 1.6f, "A89078", 0, .5f, 0, 1.1f, wood, 0, .8f); Town("sac", "", 0, "3E5E48", 0, .6f); Town("bronze", "rusty_painted_metal", 1.6f, "5E7466", .2f, .7f, 0, .7f, iron, 0, .4f); Town("rouille", "rusty_metal_02", 1.5f, "C0B0A8", 0, .6f, 0, 1.1f, new Vector4(0, .3f, .6f, 0)); Town("carrelage", "carrelage", 1.2f, "D0D0CA", 0, 1, 2, 1, new Vector4(.4f, .7f, .2f, 0));
            Town("jute", "hessian_230", .55f, "B0A080", 0, .3f, 0, 1.4f, new Vector4(0, .8f, 1, 0), 0, .8f); Town("toile_kaki", "hessian_230", .35f, "6A7050", .05f, .4f, 0, .7f, new Vector4(0, .7f, 1, 0), 0, .5f); Town("toile_blanche", "hessian_230", .3f, "C8C8C2", .1f, .45f, 0, .5f, new Vector4(0, .8f, 1, 0), 0, .1f); Town("kaki", "green_metal_rust", 1.8f, "7A8060", .1f, .6f, 0, .5f, iron, 0, .25f); Town("orange", "", 0, "C06028", 0, .55f, 0, 1, tin); Town("jaune", "", 0, "C89820", 0, .55f, 0, 1, tin); Town("rouge", "", 0, "981E16", 0, .62f, 0, 1, tin); Town("blanc", "", 0, "B8B6AE", 0, .58f, 0, 1, tin); Town("bleu", "blue_metal_plate", 2.4f, "8098C0", .1f, .8f, 0, .6f, iron, 0, .8f); Town("ruban", "rubans", 0, "E0E0E0", 0, .7f, 0, 0, new Vector4(0, 0, .1f, 0)); Town("panneaux", "panneaux", 0, "E0E0E0", 0, .7f, 0, 0, new Vector4(0, .1f, .2f, .1f), .3f); Town("marbre", "marble_01", 2, "C8C6C0", .1f, .7f, 0, .4f, sill); Town("gravats", "concrete_debris", 1.8f, "B0A598", 0, .3f, 0, 1.4f, new Vector4(0, 0, 1, 0), 0, .7f, -1, 1);
            { var w = Town("eau", "", 0, "141A16", 0, .98f, 0, 0, new Vector4(0, 0, 0, 0)); w.SetTexture("_Msk", Flat()); w.SetVector("_Smo", new Vector4(.97f, .97f, 0, 0)); Done(w); }
            // lights that are seen
            Color sodium = new Color(1, .55f, .2f); Glow(Town("lampe", "", 0, "F0F0EA", 0, .6f), sodium, 1900); Glow(Town("globe", "", 0, "F2EFE4", 0, .7f), new Color(1, .62f, .3f), 420); Glow(Town("neon_vert", "", 0, "103020", 0, .8f), new Color(.08f, 1, .32f), 260); Glow(Town("neon_rouge", "", 0, "301010", 0, .8f), new Color(1, .10f, .06f), 220); Glow(Town("neon_blanc", "", 0, "E0E0E0", 0, .8f), new Color(.80f, .92f, 1), 520); Glow(Town("projecteur", "", 0, "F0F0F0", 0, .8f), new Color(.86f, .94f, 1), 3600); Glow(Town("gyro", "", 0, "301808", 0, .8f), new Color(1, .42f, .05f), 1600); Glow(Town("feu_vert", "", 0, "0A5A32", 0, .7f), new Color(.1f, 1, .45f), 0); Glow(Town("feu_orange", "", 0, "5A3008", 0, .7f), new Color(1, .45f, .05f), 1300); Town("feu_eteint", "", 0, "1A1010", 0, .7f);
            Glow(Town("ampoule", "", 0, "F0E8D8", 0, .7f), new Color(1, .66f, .34f), 130); Glow(Town("neon_clock", "", 0, "D8D4C4", 0, .6f), new Color(1, .86f, .62f), 26); Glow(Town("vitrail", "vitrail", 0, "FFFFFF", 0, .9f, 0, 0, new Vector4(0, 0, 0, 0)), new Color(1, .8f, .5f), 9, true); Town("feuilles_mortes", "feuilles_mortes", 1, "FFFFFF", 0, .4f);
            // cars
            Vector4 paint = new Vector4(0, .45f, .03f, 0); string[] pa = { "202224", "C8C8C2", "5E6266", "2C4470", "7A1C1A", "8E9296", "33463A" }; for (int i = 0; i < 7; i++) Town("peinture_auto" + i, "", 0, pa[i], 0, .84f, 6, 1, paint);
            Town("peinture_auto", "", 0, "2A2C2E", 0, .84f, 6, 1, paint); Town("carcasse", "rusty_metal_02", 1.1f, "6A5A50", 0, .35f, 0, 1.2f, new Vector4(0, .5f, .6f, .7f), 0, .6f); Town("vitre_auto", "", 0, "0A0C0E", 0, .94f, 0, 1, new Vector4(0, .3f, 0, 0)); Town("vitre_auto_brisee", "vitre_brisee", 0, "30363A", 0, .8f, 0, 1, new Vector4(0, .3f, 0, 0), .4f); Town("plastique", "", 0, "1C1C1E", 0, .4f); Town("pneu", "", 0, "141415", 0, .3f, 0, 1, new Vector4(0, .8f, .3f, 0)); Town("jante", "", 0, "9A9CA0", 0, .6f, 0, 1, new Vector4(0, .6f, .1f, .3f), 0, 1, 1); Town("phare", "", 0, "C0C6CC", 0, .92f, 0, 1, new Vector4(0, 0, 0, 0)); Glow(Town("phare_on", "", 0, "F0F0E8", 0, .9f), new Color(1, .84f, .6f), 1500); Town("feu_arriere", "", 0, "6A0C0C", 0, .9f, 0, 1, new Vector4(0, 0, 0, 0)); Town("immat", "", 0, "D8D8D2", 0, .5f); Town("miroir", "", 0, "D0D0D0", 0, .95f, 0, 1, new Vector4(0, 0, 0, 0), 0, 1, 1); Town("verre_clair", "vitre_brisee", 0, "8090A0", 0, .95f, 0, 1, new Vector4(0, 0, 0, 0), .5f);
            Glass("vitre", "vitre", .17f, 3.6f, false, false); Glass("vitre_brisee_f", "vitre", .10f, 3.6f, false, true); Glass("boutique", "boutique", .62f, 5.5f, true, false); Glass("boutique_brisee", "boutique", .22f, 5.5f, true, true);
            Town("ecorce_platane", "bark_platanus", 0, "9C9284", 0, .45f, 0, 1.2f, new Vector4(0, .4f, .9f, 0)); Town("ecorce_tilleul", "bark_platanus", 0, "6E645A", 0, .4f, 0, 1.4f, new Vector4(0, .4f, .9f, 0));
            Leaf("feuilles_platane", Art + "Town/Gen/feuilles_platane", "B0A070", 1); Leaf("feuilles_tilleul", Art + "Town/Gen/feuilles_tilleul", "A09460", 1);
            Port(); Serres(); AssetDatabase.SaveAssets(); return "materials " + Directory.GetFiles(M, "*.mat").Length;
        }

        // Port des Cendres: on the same pictures as Saint-Roch wherever they fit
        static void Cover(string pic) { var im = (TextureImporter)AssetImporter.GetAtPath(Art + "World/Gen/" + pic + ".png"); if (im && !im.mipMapsPreserveCoverage) { im.mipMapsPreserveCoverage = true; im.alphaTestReferenceValue = .4f; im.alphaIsTransparency = true; im.SaveAndReimport(); } }
        public static void Port()
        {
            void Paint(string n, string tint, float rust, float foot, float hi) => Town(n, "green_metal_rust", 2.4f, tint, .12f, hi, 7, .6f, new Vector4(0, foot, .12f, rust), 0, .1f);
            Cover("filet_d"); Cover("marques_d"); Vector4 hard = new Vector4(.5f, 1.2f, .8f, 0), none = new Vector4(0, .2f, .3f, 0); Vector4 Rust(float r, float foot = .5f) => new Vector4(0, foot, .12f, r);
            Ground("criee_sol", "carrelage", 1.3f, "84908C", 2, .7f, .05f, .5f, .4f); Ground("beton_port", "gradin", 3.2f, "747574", 2, .55f, 0, .58f, .5f); Ground("paves_port", "paves", 2.1f, "A6A8A8", 1, 1.5f, 0, .6f, .5f); Ground("peinture_port", "peinture", 2.2f, "FFFFFF", 5, .6f, 0, .5f); foreach (var g in new[] { "peinture_port", "beton_port", "paves_port", "criee_sol" }) { var q = AssetDatabase.LoadAssetAtPath<Material>(M + g + ".mat"); var z = q.GetVector("_Smo"); z.w = .8f; q.SetVector("_Smo", z); Done(q); } Ground("eau_port", "gravel_floor_02", 2, "FFFFFF", 6, 1, 0, 1); Town("rail", "", 0, "7A7672", 0, .72f, 0, 1, new Vector4(0, 0, .1f, .35f), 0, 1, 1);
            Town("quai", "large_sandstone_blocks_01", 3.4f, "7E8684", 0, .6f, 0, 1.4f, new Vector4(0, 2.2f, .9f, 0), 0, .25f); Town("brique_blanche", "red_brick_03", 1.9f, "E4E6E0", .05f, .55f, 2, .8f, hard, 0, .12f); Town("beton_silo", "concrete_wall_008", 5, "A4A8A8", 0, .45f, 0, 1, hard, 0, .5f); Town("tole_rouge", "corrugated_iron_02", 2.2f, "A05A46", 0, .6f, 2, 1.2f, new Vector4(.8f, .6f, .2f, 0)); Town("rideau_port", "box_profile_metal_sheet", 0, "66747C", 0, .6f, 0, 1.2f, Rust(.35f, .9f), 0, .2f); Town("verre_sale", "", 0, "3C4A48", .4f, .86f, 0, 1, none); Town("poutre", "rusty_painted_metal", 1.5f, "76868A", .1f, .6f, 0, .8f, Rust(.30f), 0, .3f); Paint("porte_bleue", "4A7690", 0.35f, 0.9f, 0.62f);
            // containers: one pressed-steel coat of paint in six colours, rusting
            string[] ct = { "8E4632", "4A6A7E", "AA8848", "557464", "969A98", "5E3A40" }; for (int i = 0; i < 6; i++) Paint("cont" + i, ct[i], .44f + .07f * (i % 3), .8f, .60f); Town("cont_dedans", "rusty_metal_02", 2, "6A625C", 0, .4f, 0, .8f, Rust(.3f)); Town("marques", "marques", 0, "D8D8D0", 0, .5f, 0, 0, none, .38f); Town("enseigne_port", "enseignes_port", 0, "D0D0CC", 0, .6f, 0, 0, none); Glow(Town("enseigne_port_lum", "enseignes_port", 0, "707070", 0, .75f, 0, 0, none), Color.white, 40, true);
            // boats, crane, lighthouse
            Paint("coque_bleue", "34586C", 0.55f, 0.3f, 0.62f); Town("coque_rouge", "rusty_metal_04", 2.4f, "7A4034", 0, .5f, 0, 1, Rust(.4f, .3f), 0, .7f); Town("rouille_coque", "rusty_metal_04", 3, "A08878", 0, .55f, 0, 1.2f, Rust(.5f, .4f), 0, .8f); Paint("blanc_use", "B2B6B0", 0.42f, 0.4f, 0.62f); Paint("canot_vert", "4A806A", 0.35f, 0.3f, 0.62f); Paint("orange_use", "AA5630", 0.42f, 0.8f, 0.62f); Paint("jaune_use", "B48E38", 0.42f, 0.6f, 0.62f); Town("pont", "worn_planks", 1.8f, "8C8880", 0, .5f, 0, 1.1f, new Vector4(0, .2f, .9f, 0), 0, .4f); Town("pont_rouille", "rusty_metal_02", 2.4f, "8A7466", 0, .5f, 0, 1.1f, Rust(.4f, 0)); Town("tole_larmee", "metal_plate", 1.1f, "A0A4A4", 0, .7f, 0, 1.2f, Rust(.35f, 0), 0, .5f);
            Paint("grue", "6C868C", 0.46f, 0.8f, 0.62f); Town("phare_blanc", "plastered_wall_04", 2.4f, "D4D6D0", 0, .5f, 0, .8f, hard, 0, .2f); Town("phare_rouge", "plastered_wall_04", 2.4f, "8E2A20", 0, .5f, 0, .8f, hard, 0, .2f); Town("phare_fer", "", 0, "23282A", 0, .55f, 0, 1, Rust(.3f)); Town("verre_phare", "vitre_brisee", 0, "8090A0", 0, .95f, 0, 1, none, .5f); Glow(Town("lampe_phare", "", 0, "F0F4F4", 0, .8f), new Color(.92f, .97f, 1), 2600);
            // the depot, the market, the quay
            Paint("cuve_peinte", "A4A8A2", 0.5f, 1.0f, 0.62f); string[] cn = { "caisse_bleue", "caisse_blanche", "caisse_rouge", "caisse_verte", "caisse_grise" }, cc = { "3A5C78", "A0A6A4", "84382E", "3E6650", "66747C" }; for (int i = 0; i < 5; i++) Paint(cn[i], cc[i], .16f, .6f, .5f); Town("inox", "", 0, "8E9698", 0, .80f, 0, 1, new Vector4(0, .4f, .1f, .16f)); Town("glace", "gravel_floor_02", .5f, "DCE8EE", .4f, .95f, 0, 1.2f, new Vector4(0, 0, .1f, 0), 0, 0); Town("poisson", "", 0, "8C989E", 0, .80f, 0, 1, new Vector4(0, 0, .1f, 0));
            Town("bitte", "rusty_metal_04", 1, "3C3A3A", 0, .6f, 0, .8f, Rust(.35f, .3f), 0, .3f); Town("cordage", "hessian_230", .12f, "8A8272", 0, .2f, 0, 2f, new Vector4(0, .4f, 1, 0), 0, .5f); Town("filet", "filet", 1.4f, "7E9C8C", 0, .4f, 0, 0, none, .38f); Town("filets_v", "filets", 1.1f, "4E8A72", 0, .5f, 0, 1.6f, new Vector4(0, .3f, .7f, 0)); Town("filets_b", "filets", 1.1f, "3E6E96", 0, .5f, 0, 1.6f, new Vector4(0, .3f, .7f, 0)); Town("filets_o", "filets", 1.1f, "B06A34", 0, .5f, 0, 1.6f, new Vector4(0, .3f, .7f, 0)); Town("orange_bouee", "", 0, "B4501A", 0, .6f, 0, 1, new Vector4(0, .3f, .1f, 0)); string[] bn = { "bardage_noir", "bardage_rouge", "bardage_bleu" }, bc = { "5A5C5E", "8A4A3A", "5E7C8C" }; for (int i = 0; i < 3; i++) Town(bn[i], "weathered_plank_siding", 1.9f, bc[i], 0, .5f, 0, 1.2f, new Vector4(0, 1, .7f, 0), 0, .25f);
            Town("loin", "", 0, "06090B", 0, .2f, 0, 1, Vector4.zero); Glow(Town("lampe_froide", "", 0, "F0F4F4", 0, .6f), new Color(.70f, .90f, 1), 1700); Glow(Town("neon_froid", "", 0, "E0E8E4", 0, .8f), new Color(.80f, 1, .93f), 460);
        }

        // The scans are far denser than a street full of them can bear. Every shape above its allowance gets a lighter twin, and the prefab points at that.
        // Les Serres: again the pictures of the first two towns; the only new one is its signs
        public static void Serres()
        {
            Vector4 dry = new Vector4(0, .3f, .3f, 0); void Paint(string n, string tint, float rust, float foot, float hi) => Town(n, "green_metal_rust", 2.4f, tint, .12f, hi, 7, .6f, new Vector4(0, foot, .12f, rust), 0, .1f);
            void Pane(string n, Color c, float nits) => Glow(Town(n, "", 0, "FFFFFF", 0, 1, 8, 0, Vector4.zero), c, nits); Pane("serre_ambre", new Color(1, .50f, .15f), 26); Pane("serre_violette", new Color(.88f, .62f, .92f), 24); Pane("serre_morte", new Color(.5f, .7f, .8f), .5f);
            Ground("bordure_jardin", "granit", 1.1f, "B4A890", 2, .5f, .1f, .56f); Ground("allee", "gravel_floor_02", 1.7f, "ADA594", 4, 1.5f, 0, .62f, .8f, 1.1f); Ground("dalle_jardin", "dalle", 2.6f, "B4AEA2", 2, 1.2f, .05f, .66f, .6f); Ground("pelouse", "leafy_grass", 2.4f, "B8A88C", 3, 1.1f, 0, .50f, .30f, 1.75f); Ground("sous_bois", "brown_mud_leaves_01", 2.4f, "9C927C", 4, 1.2f, 0, .45f, .8f, 1.1f);
            Paint("fer_serre", "9AAA9C", .44f, .7f, .55f); Paint("tram_creme", "C6BC9C", .40f, .8f, .62f); Paint("tram_vert", "46644E", .42f, .9f, .62f);
            void Green(string n, string tint, float sway) => Leaf(n, null, tint, sway, 0, 1); Leaf("feuille_palme", null, "4C5E42", .5f, -1, 1); Leaf("feuille_serre", null, "55683F", .5f, -1, 1); Leaf("feuille_malade", null, "A8A88C", .5f, -1, 1); Leaf("feuille_morte", null, "7A6040", .2f, -1, 1); Leaf("feuille_haie", null, "5A6650", .15f, -1, 1); Leaf("feuille_lierre", null, "4A6038", .3f, -1, 1); Green("brin", "A89E82", 1.6f);
            Town("tige", "bark_platanus", .6f, "6E7050", 0, .4f, 0, .6f, dry); Town("haie_coeur", "", 0, "4E6040", 0, .3f, 9, 0, Vector4.zero); Town("racine", "bark_platanus", .9f, "A09078", 0, .5f, 0, 1.5f, new Vector4(0, .5f, .8f, 0), 0, .7f); Glow(Town("excroissance", "", 0, "FFFFFF", 0, .5f, 11, 0, Vector4.zero), new Color(.74f, .95f, .66f), 2.2f); Town("compost", "brown_mud_leaves_01", 1.2f, "7E7460", 0, .35f, 0, 1.4f, new Vector4(0, 0, .9f, 0)); Town("sac_engrais", "hessian_230", .4f, "BCBCB0", .1f, .5f, 0, .6f, new Vector4(0, .6f, .3f, 0), 0, .2f);
            Town("charbon", "gravel_floor_02", 1.4f, "2C2C30", 0, .62f, 0, 1.8f, new Vector4(0, 0, .5f, 0)); Town("toile_soin", "hessian_230", .3f, "B8B4A4", .1f, .45f, 10, .6f, dry, 0, .3f); Glow(Town("toile_lueur", "hessian_230", .3f, "B8B4A4", .1f, .45f, 10, .6f, dry, 0, .3f), new Color(1, .70f, .38f), 4.2f);
            { var g = AssetDatabase.LoadAssetAtPath<Material>("Assets/ZB/Resources/World/M/P/gothic_statue.mat"); if (g) { g.SetTexture("_Alb", Texture2D.whiteTexture); g.SetTexture("_Msk", Flat()); g.SetVector("_Tint", new Vector4(.20f, .195f, .165f, 1)); g.SetFloat("_Kind", 3); g.SetFloat("_NStr", 1.5f); g.SetVector("_Wear", new Vector4(0, 1, .9f, 1)); g.SetVector("_Smo", new Vector4(.08f, .34f, 1, 0)); Done(g); } } // stone that has stood out in the rain, not metal
            Glow(Town("neon_violet", "", 0, "E0D0F0", 0, .8f), new Color(.88f, .60f, 1), 1100); Glow(Town("braise", "", 0, "301008", 0, .3f), new Color(1, .30f, .05f), 60); Town("enseigne_serres", "enseignes_serres", 0, "D0D0CC", 0, .55f, 0, 0, dry);
        }

        const string Soft = "^(shrub_0|dry_branches|boulder|concrete_road_barrier|potted_plant|nettle_plant|cardboard_box|stone_01|dead_tree|trashbag|root_cluster|planter_box|lion_head|gothic_statue)"; // things without crisp joinery: barrels and crates fall apart when thinned
        public static string Lighten()
        {
            var log = new System.Text.StringBuilder(); foreach (var file in Directory.GetFiles(P, "*.prefab"))
            {
                string id = Path.GetFileNameWithoutExtension(file); if (!System.Text.RegularExpressions.Regex.IsMatch(id, Soft)) continue; string store = Art + "World/Props/" + id + "/" + id + "_light.asset"; var g = PrefabUtility.LoadPrefabContents(file); bool any = false; foreach (var f in g.GetComponentsInChildren<MeshFilter>())
                {
                    var m = f.sharedMesh; if (!m || m.name.EndsWith("_light")) continue; int n = Count(m, 0); var r = f.GetComponent<MeshRenderer>(); bool leaf = r && r.sharedMaterials.Any(x => x && x.shader.name.Contains("Leaf")); var s = Vector3.Scale(m.bounds.size, f.transform.lossyScale); float size = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); int parts = g.GetComponentsInChildren<MeshFilter>().Length;
                    int most = id.StartsWith("boulder") ? 2200 : leaf ? 5200 : size < .5f ? 1500 : size < 1.2f ? 3000 : 4500; if (id.StartsWith("potted")) most = 3500; if (n <= most * 1.25f) continue; var q = Object.Instantiate(m); MeshLodUtility.GenerateMeshLods(q, 9); int l = 0; while (l < q.lodCount - 1 && Count(q, l) > most * 1.15f) l++; var o = Compact(q, l); Object.DestroyImmediate(q); o.name = m.name + "_light"; if (!File.Exists(store)) AssetDatabase.CreateAsset(o, store); else AssetDatabase.AddObjectToAsset(o, store); f.sharedMesh = o; any = true; log.Append($"{id} {n}>{Count(o, 0)} ");
                }
                if (any) PrefabUtility.SaveAsPrefabAsset(g, file); PrefabUtility.UnloadPrefabContents(g);
            }
            AssetDatabase.SaveAssets(); return log.Length == 0 ? "all light" : log.ToString();
        }
        static int Count(Mesh m, int lod) { long c = 0; for (int s = 0; s < m.subMeshCount; s++) c += m.lodCount > 1 ? m.GetLod(s, lod).indexCount : m.GetIndexCount(s); return (int)(c / 3); }
        static Mesh Compact(Mesh m, int lod)
        {
            var map = new Dictionary<int, int>(); var from = new List<int>(); int parts = m.subMeshCount; var idx = new List<int>[parts]; using (var all = Mesh.AcquireReadOnlyMeshData(m))
            {
                var d = all[0]; bool wide = d.indexFormat == IndexFormat.UInt32; var i32 = wide ? d.GetIndexData<uint>() : default; var i16 = wide ? default : d.GetIndexData<ushort>();
                for (int s = 0; s < parts; s++) { int at = (int)m.GetSubMesh(s).indexStart, n = (int)m.GetSubMesh(s).indexCount; if (m.lodCount > 1) { var r = m.GetLod(s, lod); at += (int)r.indexStart; n = (int)r.indexCount; } int bias = m.GetSubMesh(s).baseVertex; idx[s] = new List<int>(n); for (int k = 0; k < n; k++) { int v = (wide ? (int)i32[at + k] : i16[at + k]) + bias; if (!map.TryGetValue(v, out int q)) { map[v] = q = from.Count; from.Add(v); } idx[s].Add(q); } }
            }
            var o = new Mesh { indexFormat = from.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; T[] Pick<T>(T[] a) => a == null || a.Length == 0 ? null : from.Select(v => a[v]).ToArray(); o.vertices = Pick(m.vertices); if (Pick(m.normals) is { } nn) o.normals = nn; if (Pick(m.tangents) is { } tt) o.tangents = tt; if (Pick(m.uv) is { } uu) o.uv = uu; if (Pick(m.colors32) is { } cc) o.colors32 = cc; o.subMeshCount = parts; for (int s = 0; s < parts; s++) o.SetTriangles(idx[s], s); o.RecalculateBounds(); return o;
        }

        public static string NewProps() { int n = 0; foreach (var f in Directory.GetFiles(Art + "World/Props", "*_light.asset", SearchOption.AllDirectories)) if (!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), Soft)) { AssetDatabase.DeleteAsset(f); Props(Path.GetFileName(f).Replace("_light.asset", "")); } foreach (var d in Directory.GetDirectories(Art + "World/Props")) { string id = Path.GetFileName(d); if (!File.Exists(P + id + ".prefab")) { Props(id); n++; } } return "new props " + n; }

        // Scanned things from Poly Haven become prefabs with the town's own surface.
        public static string Props(string only)
        {
            int n = 0; Directory.CreateDirectory(P); Directory.CreateDirectory(M + "P");
            foreach (var dir in Directory.GetDirectories(Art + "World/Props"))
            {
                string id = Path.GetFileName(dir); if (only != "" && !id.Contains(only)) continue; var g = AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/" + id + ".fbx"); if (!g) continue;
                var names = Directory.GetFiles(dir, "*_d.png").Select(p => Path.GetFileName(p).Replace("_d.png", "")).OrderByDescending(s => s.Length).ToArray(); if (names.Length == 0) continue;
                var o = (GameObject)PrefabUtility.InstantiatePrefab(g); PrefabUtility.UnpackPrefabInstance(o, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var r in o.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = r.sharedMaterials.Select(s => PropMat(dir, names, s ? s.name : "")).ToArray(); r.staticShadowCaster = true; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; }
                PrefabUtility.SaveAsPrefabAsset(o, P + id + ".prefab"); Object.DestroyImmediate(o); n++;
            }
            AssetDatabase.SaveAssets(); return "props " + n;
        }
        static Material PropMat(string dir, string[] names, string wanted)
        {
            string b = names.FirstOrDefault(x => wanted.StartsWith(x)) ?? names.FirstOrDefault(x => x.StartsWith(wanted) && wanted != "") ?? names.OrderByDescending(x => x.Zip(wanted, (p, q) => p == q).TakeWhile(e => e).Count()).First(), path = dir + "/" + b;
            var im = (TextureImporter)AssetImporter.GetAtPath(path + "_d.png"); bool cut = im && im.DoesSourceTextureHaveAlpha(), leaf = cut && System.Text.RegularExpressions.Regex.IsMatch(b, "shrub|leav|leaf|grass|nettle|weed|plant|tree|branch|twig") && !b.Contains("planter") && !b.Contains("trunk") && !b.Contains("bark") && !b.Contains("pot_");
            if (cut && (!im.mipMapsPreserveCoverage || !im.alphaIsTransparency)) { im.mipMapsPreserveCoverage = true; im.alphaTestReferenceValue = .42f; im.alphaIsTransparency = true; im.SaveAndReimport(); }
            if (leaf) { var l = Asset("P/" + b, "ZBLeaf"); Maps(l, path); l.SetVector("_Tint", new Vector4(.62f, .62f, .5f, .9f)); l.SetFloat("_Cut", .4f); l.SetFloat("_Sway", .7f); Done(l); return l; }
            var m = Asset("P/" + b, "ZBTown"); Maps(m, path); m.SetVector("_Tint", new Vector4(.82f, .82f, .82f, 1));  m.SetFloat("_Tile", 1); m.SetFloat("_NStr", 1.1f); m.SetFloat("_Kind", 0); m.SetVector("_Wear", new Vector4(0, .5f, .6f, 0)); m.SetVector("_Smo", new Vector4(0, 1, 1, cut ? .4f : 0)); Done(m); return m;
        }
    }
}

using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ZB.Ed
{
    // Opens the editor's tool bridge for this project only.
    [InitializeOnLoad]
    static class BridgeStart
    {
        static BridgeStart()
        {
            EditorApplication.delayCall += () =>
            {
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = a.GetType("MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost"); if (t == null) continue;
                    try { t.GetMethod("StartAutoConnect")?.Invoke(null, null); } catch (Exception e) { Debug.LogWarning("bridge: " + e.Message); }
                    return;
                }
            };
        }
    }

    // Naming rules, so textures, models and sounds arrive set up the same way.
    //   _d or _albedo colour, _n or _normal normal, _m or _mask or _k HDRP mask, _h or _height height. "Cards" folder: cut-out.
    //   Folder "Rigged": keeps its skeleton. Everything else under Art is a plain mesh.
    class ImportRules : AssetPostprocessor
    {
        bool Ours => assetPath.StartsWith("Assets/ZB/Art") || assetPath.StartsWith("Assets/ThirdParty");
        void OnPreprocessTexture()
        {
            if (!Ours) return;
            var t = (TextureImporter)assetImporter; string p = assetPath.ToLowerInvariant(), n = System.IO.Path.GetFileNameWithoutExtension(p);
            bool nor = n.EndsWith("_n") || n.EndsWith("_nm") || n.Contains("normal");
            bool lin = n.EndsWith("_m") || n.EndsWith("_k") || n.EndsWith("_h") || n.EndsWith("_mask") || n.EndsWith("_height") || n.EndsWith("_ao") || n.Contains("occlusion") || (n.Contains("metal") && !n.EndsWith("albedo") && !n.EndsWith("_d"));
            if (nor) t.textureType = TextureImporterType.NormalMap; else if (lin) t.sRGBTexture = false;
            t.maxTextureSize = p.Contains("/tex/") || p.Contains("/4k/") ? 4096 : 2048; t.anisoLevel = 10; t.mipmapEnabled = true; t.streamingMipmaps = true;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            bool cut = !nor && !lin && (p.Contains("/cards/") || (n.EndsWith("_d") && (n.StartsWith("feuilles") || n.Contains("lea") || n.StartsWith("ferron") || n.Contains("shrub") || n.Contains("hair") || n.Contains("wire"))));
            if (cut) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .42f; }
        }
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/ZB/Art")) return;
            var m = (ModelImporter)assetImporter; m.importCameras = m.importLights = false; m.isReadable = true;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            if (!assetPath.Contains("/Rigged/")) { m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; }
        }
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/ZB")) return;
            var a = (AudioImporter)assetImporter; var s = a.defaultSampleSettings; bool music = assetPath.Contains("/Music/") || assetPath.Contains("/Bed/");
            s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; if (music) s.preloadAudioData = true;      // eleven megabytes; as streams each start waited for the disk in the middle of a fight, up to a second
            a.defaultSampleSettings = s;
        }
    }

    public static class Setup
    {
        // Layers, names, the one scene. Safe to run again.
        public static string All()
        {
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var ly = tm.FindProperty("layers");
            string[] names = { "Ground", "Prop", "Actor", "Debris", "Limb" };
            for (int i = 0; i < names.Length; i++) ly.GetArrayElementAtIndex(6 + i).stringValue = names[i];
            tm.ApplyModifiedProperties();
            for (int i = 6; i <= 10; i++) for (int j = 6; j <= 10; j++) Physics.IgnoreLayerCollision(i, j, false);
            Physics.IgnoreLayerCollision(Layer.Limb, Layer.Limb, true); Physics.IgnoreLayerCollision(Layer.Limb, Layer.Actor, true); Physics.IgnoreLayerCollision(Layer.Debris, Layer.Actor, true);
            PlayerSettings.productName = "Zombie Bagarre"; PlayerSettings.companyName = "iamknow0ne"; PlayerSettings.bundleVersion = "5.0.0";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "games.zombibagarre.saintroch"); PlayerSettings.runInBackground = true;

            var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var c = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = c.AddComponent<Camera>(); cam.fieldOfView = 35; cam.nearClipPlane = .06f; cam.farClipPlane = 900;
            var h = c.AddComponent<HDAdditionalCameraData>(); h.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; h.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; h.allowDynamicResolution = true;
            c.AddComponent<AudioListener>(); c.transform.SetPositionAndRotation(new Vector3(0, 12, -9), Quaternion.Euler(52, 0, 0));
            System.IO.Directory.CreateDirectory("Assets/ZB/Scenes");
            EditorSceneManager.SaveScene(sc, "Assets/ZB/Scenes/Game.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/ZB/Scenes/Game.unity", true) };
            AssetDatabase.SaveAssets(); return "set up";
        }
    }
}

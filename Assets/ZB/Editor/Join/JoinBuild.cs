using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZB.Ed
{
    // The Mac app: Builds/Mac/Zombie Bagarre.app. From the menu, or gd.sh mac.
    public static class JoinBuild
    {
        [MenuItem("ZB/Join/Build Mac app")] public static void Menu() { Debug.Log(Mac()); }
        public static string Mac(bool codeOnly = false)
        {
            Keep("unlit", "HDRP/Unlit"); Keep("lit", "HDRP/Lit"); Icon(); var to = NamedBuildTarget.Standalone;
            PlayerSettings.SetScriptingBackend(to, ScriptingImplementation.IL2CPP); PlayerSettings.SetIl2CppCompilerConfiguration(to, Il2CppCompilerConfiguration.Release); PlayerSettings.SetManagedStrippingLevel(to, ManagedStrippingLevel.Low); EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "ARM64");
            PlayerSettings.graphicsJobs = true; PlayerSettings.enableFrameTimingStats = true; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.macRetinaSupport = false; PlayerSettings.captureSingleScreen = false; PlayerSettings.SplashScreen.show = false; AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Builds/New"); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/ZB/Scenes/Game.unity" }, target = BuildTarget.StandaloneOSX, targetGroup = BuildTargetGroup.Standalone, locationPathName = "Builds/New/Zombie Bagarre.app", options = BuildOptions.CompressWithLz4HC | (codeOnly ? BuildOptions.BuildScriptsOnly : 0) });
            string said = r.summary.result + ", " + r.summary.totalSize / 1048576 + " MB, " + (int)r.summary.totalTime.TotalSeconds + " s, errors " + r.summary.totalErrors; File.WriteAllText("Builds/New/build.txt", said); return said;
        }
        // Shaders that are only asked for by name would be left out of a build.
        static void Keep(string name, string shader) { string p = "Assets/ZB/Resources/Join/" + name + ".mat"; if (!File.Exists(p)) AssetDatabase.CreateAsset(new Material(Shader.Find(shader)), p); }
        // The enamel plate on a night-blue tile.
        static void Icon()
        {
            const string p = "Assets/ZB/Art/Join/icon.png"; if (!File.Exists(p)) return; AssetDatabase.ImportAsset(p); var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application); var all = new Texture2D[sizes.Length]; for (int i = 0; i < all.Length; i++) all[i] = t; PlayerSettings.SetIcons(NamedBuildTarget.Standalone, all, IconKind.Application);
        }
    }
}

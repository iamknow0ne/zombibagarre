using UnityEditor;
using UnityEditor.Build;

namespace ZB.Ed
{
    // The Mac app of this workshop, for measuring. It carries a name of its own while it is built, so that it keeps its saves and its bot folder apart from the player's app.
    // Unity -batchmode -quit -projectPath . -executeMethod ZB.Ed.WorldApp.Build    result: Builds/Mac/build.txt (see Tools/world/app.sh)
    public static class WorldApp
    {
        public const string Name = "Zombie Bagarre Atelier";
        // The same app as a development build: only for Warmth, which can record nothing in a released one. Builds/Dev, beside the other.
        public static void Dev()
        {
            Named(() =>
            {
                System.IO.Directory.CreateDirectory("Builds/Dev"); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/ZB/Scenes/Game.unity" }, target = BuildTarget.StandaloneOSX, targetGroup = BuildTargetGroup.Standalone, locationPathName = "Builds/Dev/Zombie Bagarre.app", options = BuildOptions.CompressWithLz4 | BuildOptions.Development });
                string said = r.summary.result + ", " + (int)r.summary.totalTime.TotalSeconds + " s, errors " + r.summary.totalErrors; System.IO.File.WriteAllText("Builds/Dev/build.txt", said); return said;
            });
        }
        public static void Build() { Named(() => JoinBuild.Mac()); }
        static void Named(System.Func<string> build)
        {
            var to = NamedBuildTarget.Standalone; string name = PlayerSettings.productName, id = PlayerSettings.GetApplicationIdentifier(to);
            try { PlayerSettings.productName = Name; PlayerSettings.SetApplicationIdentifier(to, id + ".atelier"); UnityEngine.Debug.Log("APP " + build()); }
            finally { PlayerSettings.productName = name; PlayerSettings.SetApplicationIdentifier(to, id); AssetDatabase.SaveAssets(); }
        }
    }
}

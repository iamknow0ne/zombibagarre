using UnityEditor;
using UnityEditor.Build;

// A Mac app for test drives: Builds/Mac of this copy, under another name, so that its saves and results never mix with those of the real game.
namespace ZB.Ed
{
    public static class DriveBuild
    {
        public static string Mac()
        {
            string name = PlayerSettings.productName, id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Standalone);
            try { PlayerSettings.productName = "ZB test drive"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, id + ".testdrive"); return JoinBuild.Mac(); }
            finally { PlayerSettings.productName = name; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, id); AssetDatabase.SaveAssets(); }
        }
    }
}

using UnityEditor;
using UnityEditor.Build;

namespace ZB.Ed
{
    // The Mac app of this workshop, for measuring. It carries a name of its own while it is built, so that it keeps its saves and its bot folder apart from the player's app.
    // Unity -batchmode -quit -projectPath . -executeMethod ZB.Ed.WorldApp.Build    result: Builds/Mac/build.txt (see Tools/world/app.sh)
    public static class WorldApp
    {
        public const string Name = "Zombie Bagarre Atelier";
        public static void Build()
        {
            var to = NamedBuildTarget.Standalone; string name = PlayerSettings.productName, id = PlayerSettings.GetApplicationIdentifier(to);
            try { PlayerSettings.productName = Name; PlayerSettings.SetApplicationIdentifier(to, id + ".atelier"); UnityEngine.Debug.Log("APP " + JoinBuild.Mac()); }
            finally { PlayerSettings.productName = name; PlayerSettings.SetApplicationIdentifier(to, id); AssetDatabase.SaveAssets(); }
        }
    }
}

using System.Reflection;
using UnityEditor;

namespace ZB.Ed
{
    // Lighter copies of heavy meshes for when they are small on screen, and for their shadows. Unity keeps them inside the mesh and picks by itself.
    // Run again after taking new bodies or props: menu ZB > Join > Mesh LODs, or gd.sh lods.
    public static class JoinLods
    {
        [MenuItem("ZB/Join/Mesh LODs")] public static void Menu() { UnityEngine.Debug.Log(Make()); }
        public static string Make()
        {
            int bodies = 0, props = 0; long before = 0;
            foreach (var path in System.IO.Directory.GetFiles("Assets/ZB/Resources/Cast/Looks", "*.asset")) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is UnityEngine.Mesh m && m.lodCount < 2 && m.vertexCount > 3000) { before += m.GetIndexCount(0) / 3; MeshLodUtility.GenerateMeshLods(m, 5); EditorUtility.SetDirty(m); bodies++; }
            AssetDatabase.SaveAssets();
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/ZB/Art/World", "Assets/ZB/Art/Town", "Assets/ZB/Art/Arms" }))
                if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) is ModelImporter im && !im.generateMeshLods) { im.generateMeshLods = true; im.maximumMeshLod = 4; im.SaveAndReimport(); props++; }
            return bodies + " bodies (" + before / 1000 + "k triangles), " + props + " props";
        }
    }

    // The GPU Resident Drawer and the town want static batching off on the Mac.
    [InitializeOnLoad]
    static class JoinSetup
    {
        static JoinSetup()
        {
            const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static; var get = typeof(PlayerSettings).GetMethod("GetBatchingForPlatform", any); var set = typeof(PlayerSettings).GetMethod("SetBatchingForPlatform", any); if (get == null || set == null) return;
            var a = new object[] { BuildTarget.StandaloneOSX, 0, 0 }; get.Invoke(null, a); if ((int)a[1] != 0) set.Invoke(null, new object[] { BuildTarget.StandaloneOSX, 0, a[2] });
        }
    }
}

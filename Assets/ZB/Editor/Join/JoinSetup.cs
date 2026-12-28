using System.Reflection;
using UnityEditor;

namespace ZB.Ed
{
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

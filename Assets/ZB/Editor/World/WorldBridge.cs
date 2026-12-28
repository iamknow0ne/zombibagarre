using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ZB.Ed
{
    // Takes orders from Temp/world_ed.txt without compiling anything: refresh | play | stop | TownArt.Props bin
    [InitializeOnLoad]
    static class WorldBridge
    {
        const string In = "Temp/world_ed.txt", Out = "Temp/world_ed_out.txt"; static double next;
        static WorldBridge() { EditorApplication.update += Tick; }
        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling || EditorApplication.isUpdating) return; next = EditorApplication.timeSinceStartup + .2; if (!File.Exists(In)) return;
            string s = File.ReadAllText(In).Trim(), r; File.Delete(In); try { r = Do(s); } catch (Exception e) { r = "ERR " + (e.InnerException ?? e); } File.WriteAllText(Out, r + "\n");
        }
        static string Do(string s)
        {
            switch (s) { case "refresh": AssetDatabase.Refresh(); return EditorUtility.scriptCompilationFailed ? "scripts are broken" : "refreshed"; case "play": EditorApplication.isPlaying = true; return "play"; case "stop": EditorApplication.isPlaying = false; return "stop"; case "open": const string bench = "Assets/ZB/Editor/World/Bench.unity"; if (!File.Exists(bench)) AssetDatabase.CopyAsset("Assets/ZB/Scenes/Game.unity", bench); UnityEditor.SceneManagement.EditorSceneManager.OpenScene(bench); return "open"; /* a copy of the game's scene under another name: the camera and nothing that starts a run */ case "game": UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/ZB/Scenes/Game.unity"); return "game"; case "state": return (EditorApplication.isPlaying ? "playing" : "still") + (EditorUtility.scriptCompilationFailed ? " broken" : ""); }
            int sp = s.IndexOf(' '); string m = sp < 0 ? s : s.Substring(0, sp); var a = sp < 0 ? new object[0] : new object[] { s.Substring(sp + 1) }; int d = m.LastIndexOf('.'); var f = typeof(WorldBridge).Assembly.GetType("ZB.Ed." + m.Substring(0, d)).GetMethod(m.Substring(d + 1), (BindingFlags)56); return (f.Invoke(null, f.GetParameters().Length == 0 ? null : a) ?? "ok").ToString();
        }
    }
}

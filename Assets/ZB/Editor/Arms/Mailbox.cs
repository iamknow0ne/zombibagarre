using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// A second way to drive this editor from outside: a file with "Class.Method arg arg" is run and answered with a file.
// It needs no compiler, so it keeps working when the Mac is very busy. Used by Blender~/drive.py.
namespace ZB.Ed
{
    [InitializeOnLoad]
    static class Mailbox
    {
        const string In = "Temp/arms_in.txt", Out = "Temp/arms_out.txt", Beat = "Temp/arms_beat.txt"; static double beat;
        static Mailbox() { EditorApplication.update += Tick; }
        static void Tick()
        {
            if (EditorApplication.timeSinceStartup - beat > .5) { beat = EditorApplication.timeSinceStartup; File.WriteAllText(Beat, (EditorApplication.isCompiling || EditorApplication.isUpdating ? "busy" : "ready") + (EditorApplication.isPlaying ? " playing" : "") + (EditorUtility.scriptCompilationFailed ? " broken" : "")); }
            if (!File.Exists(In) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var a = File.ReadAllText(In).Trim().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries); File.Delete(In); string r;
            try { r = Run(a); } catch (Exception e) { e = e.InnerException ?? e; r = "ERROR " + e.GetType().Name + " " + e.Message + "\n" + e.StackTrace; }
            File.WriteAllText(Out + "~", r); File.Move(Out + "~", Out);
        }
        static string Run(string[] a)
        {
            switch (a[0]) { case "refresh": AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate); return "ok"; case "play": if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/ZB/Scenes/Game.unity") UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/ZB/Scenes/Game.unity"); EditorApplication.isPlaying = true; return "ok"; case "stop": EditorApplication.isPlaying = false; return "ok"; }
            int dot = a[0].LastIndexOf('.'); string type = a[0].Substring(0, dot), name = a[0].Substring(dot + 1);
            var t = AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetType("ZB." + type) ?? x.GetType("ZB.Ed." + type) ?? x.GetType(type)).First(x => x != null);
            var m = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).First(x => x.Name == name); var p = m.GetParameters();
            var v = p.Select((q, i) => i + 1 < a.Length ? Convert.ChangeType(a[i + 1], q.ParameterType, System.Globalization.CultureInfo.InvariantCulture) : q.DefaultValue).ToArray(); return m.Invoke(null, v)?.ToString() ?? "ok";
        }
    }
}

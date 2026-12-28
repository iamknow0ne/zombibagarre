using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// A quick line into the editor for tests: Tools/gd.sh writes one command to Temp/gd.in, the answer lands in Temp/gd.out.
// Calls static methods by name, so nothing has to be compiled for each question.
//   play | stop | refresh | GameDev.Jump 4 | Bot.Go top carbine 0.7 2 3 | get Run.health
namespace ZB.Ed
{
    [InitializeOnLoad]
    static class Remote
    {
        const string ask = "Temp/gd.in", answer = "Temp/gd.out"; static double next;
        static Remote() { EditorApplication.update += Poll; }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < next) return; next = EditorApplication.timeSinceStartup + .05; if (!File.Exists(ask)) return;
            string line = File.ReadAllText(ask).Trim(); File.Delete(ask); string said;
            try { said = Run(line); } catch (Exception e) { said = "failed: " + (e.InnerException ?? e); }
            File.WriteAllText(answer + ".tmp", said ?? "null"); if (File.Exists(answer)) File.Delete(answer); File.Move(answer + ".tmp", answer);
        }
        static string Run(string line)
        {
            switch (line)
            {
                case "play": if (!UnityEngine.SceneManagement.SceneManager.GetActiveScene().path.EndsWith("Game.unity")) UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/ZB/Scenes/Game.unity"); EditorApplication.isPlaying = true; return "ok"; case "stop": EditorApplication.isPlaying = false; return "ok";
                case "mac": return JoinBuild.Mac(); case "maccode": return JoinBuild.Mac(true); case "lods": return JoinLods.Make(); case "refresh": AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate); return "ok"; case "status": return "playing " + EditorApplication.isPlaying + " compiling " + EditorApplication.isCompiling + " failed " + EditorUtility.scriptCompilationFailed;
            }
            var p = line.Split(' '); if (p[0] == "get") return Get(p[1]); if (p[0] == "set") { int k = p[1].LastIndexOf('.'); var o = Find(p[1].Substring(0, k)).GetField(p[1].Substring(k + 1), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static); o.SetValue(null, Read(p[2], o.FieldType)); return p[1] + " = " + p[2]; } if (p[0] == "shot") { Eye.file = "Captures/" + p[1] + ".jpg"; return "ok"; }
            int dot = p[0].LastIndexOf('.'); var t = Find(p[0].Substring(0, dot)); string name = p[0].Substring(dot + 1); var args = p.Skip(1).ToArray();
            var m = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Where(x => x.Name == name && x.GetParameters().Length >= args.Length).OrderBy(x => x.GetParameters().Length).First(); var ps = m.GetParameters();
            return Convert.ToString(m.Invoke(null, ps.Select((q, i) => i < args.Length ? Read(args[i], q.ParameterType) : q.DefaultValue).ToArray()), CultureInfo.InvariantCulture);
        }
        static Type Find(string n) { return typeof(Game).Assembly.GetType("ZB." + n) ?? typeof(Game).Assembly.GetType("ZB.Play." + n) ?? typeof(Game).Assembly.GetType("ZB.Joined." + n); }
        static object Read(string s, Type t) { if (s == "null") return null; return t.IsEnum ? Enum.Parse(t, s) : Convert.ChangeType(s, t, CultureInfo.InvariantCulture); }
        static string Get(string path)
        {
            var p = path.Split('.'); var t = Find(p[0]); object o = null;
            for (int i = 1; i < p.Length; i++) { const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance; var f = t.GetField(p[i], all); if (f != null) o = f.GetValue(o); else { var q = t.GetProperty(p[i], all); if (q == null) return "no " + p[i]; o = q.GetValue(o); } if (o == null) return "null"; t = o.GetType(); }
            return Convert.ToString(o, CultureInfo.InvariantCulture);
        }
    }
}

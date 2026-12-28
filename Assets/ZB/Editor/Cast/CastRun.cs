using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ZB.Cast.Ed
{
    // Runs a static method named in Tools/out/run.txt ("CastImport.All foe") and answers in run.out.
    // Much quicker than compiling a snippet for every call. Used by Tools/Cast/run.py.
    [InitializeOnLoad]
    static class CastRun
    {
        const string In = "Tools/out/run.txt", Out = "Tools/out/run.out";
        static double next; static IEnumerator going; static string said; static int wait;   // photo sessions yield so the renderer sees a new frame between poses
        static CastRun() { EditorApplication.update += Tick; }

        static void Tick()
        {
            if (going != null)
            {
                EditorApplication.QueuePlayerLoopUpdate(); if (wait++ < 2) return; wait = 0; bool more; try { more = going.MoveNext(); } catch (Exception e) { said = "FAILED " + e; more = false; }
                if (more) { if (going.Current is string c) said = c; } else { going = null; Say(said); } return;
            }
            if (EditorApplication.timeSinceStartup < next || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            next = EditorApplication.timeSinceStartup + .1;
            if (!File.Exists(In)) return;
            string line = File.ReadAllText(In).Trim(); File.Delete(In);
            string r; try { r = Call(line); } catch (Exception e) { r = "FAILED " + (e.InnerException ?? e); }
            if (r != null) Say(r);
        }
        static void Say(string r) { File.WriteAllText(Out + ".tmp", r ?? "done"); if (File.Exists(Out)) File.Delete(Out); File.Move(Out + ".tmp", Out); }

        static string Call(string line)
        {
            if (line == "refresh") { AssetDatabase.Refresh(); return "refreshed"; }
            if (line == "play") { EditorApplication.isPlaying = true; return "play"; }
            if (line == "stop") { EditorApplication.isPlaying = false; return "stop"; }
            var q = line.Split(' '); int d = q[0].LastIndexOf('.'); string type = q[0].Substring(0, d), name = q[0].Substring(d + 1);
            var t = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).First(x => x.Name == type && (x.Namespace ?? "").StartsWith("ZB"));
            var m = t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).First(x => x.Name == name);
            var p = m.GetParameters(); var a = new object[p.Length];
            for (int i = 0; i < p.Length; i++) a[i] = i + 1 < q.Length ? Convert.ChangeType(i == p.Length - 1 && p[i].ParameterType == typeof(string) ? string.Join(" ", q.Skip(i + 1)) : q[i + 1], p[i].ParameterType, System.Globalization.CultureInfo.InvariantCulture) : p[i].DefaultValue;
            var r = m.Invoke(null, a);
            if (r is IEnumerator e) { going = e; said = null; wait = 0; return null; } return r == null ? "ok" : r.ToString();
        }
    }
}

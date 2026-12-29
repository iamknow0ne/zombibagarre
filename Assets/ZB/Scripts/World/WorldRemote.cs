#if !ZB_WEB
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ZB
{
    // Takes orders from a text file while the game runs, so looking round needs no compiling. Tools/world/look.sh writes them.
    // One per line:  Top place | wait 1.5 | shot name | Climate.EV=4 | WorldDev.BlastAt 1 2 3
    // In the built app the same orders are taken from the bot's folder, only when it was started with -zbbot (Tools/world/app.sh).
    public class WorldRemote : MonoBehaviour
    {
        static bool App => !Application.isEditor; static string Bots => Application.persistentDataPath + "/bot/"; static string In, Out; public static string Stills => App ? Bots : "Captures/"; bool busy;
        [RuntimeInitializeOnLoadMethod] static void Go() { In = App ? Bots + "world_in.txt" : "Temp/world_in.txt"; Out = App ? Bots + "world_out.txt" : "Temp/world_out.txt"; if (Application.isBatchMode && !App || App && Bot.Asked) DontDestroyOnLoad(new GameObject("world remote").AddComponent<WorldRemote>().gameObject); }
        // Temp/town.txt names the town the game itself should build in the workshop
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Where() { if (!App && Application.isBatchMode && File.Exists("Temp/town.txt")) { Run.town = File.ReadAllText("Temp/town.txt").Trim(); foreach (var d in Play.Campaign.Districts) if (d.id == Run.town) d.built = true; } }    // in the workshop a town may be played before the campaign offers it
        float quiet; // nobody is looking: draw seldom and leave the machine to others
        void Update() { if (busy || Run.loading < 1) quiet = Time.realtimeSinceStartup; if (!App) Application.targetFrameRate = Time.realtimeSinceStartup - quiet > 2 ? 6 : 60; if (busy || Time.frameCount % 2 != 0 || !File.Exists(In)) return; string[] lines; try { lines = File.ReadAllLines(In); File.Delete(In); } catch (IOException) { return; } StartCoroutine(Run_(lines)); }

        IEnumerator Run_(string[] lines)
        {
            busy = true; var log = new StringWriter();
            foreach (var l in lines)
            {
                var s = l.Trim(); if (s == "") continue; if (s.StartsWith("wait ")) { float t = float.Parse(s.Substring(5), CultureInfo.InvariantCulture); float end = Time.realtimeSinceStartup + t; int f = App ? 0 : Time.frameCount + (int)(t * 25); while (Time.realtimeSinceStartup < end || Time.frameCount < f) yield return null; continue; }
                if (s.StartsWith("shot ")) { string p = Stills + s.Substring(5) + ".jpg"; if (File.Exists(p)) File.Delete(p); Eye.file = p; float end = Time.realtimeSinceStartup + 20; while (!File.Exists(p) && Time.realtimeSinceStartup < end) yield return null; continue; }
                string r; try { r = Do(s); } catch (Exception e) { r = "ERR " + (e.InnerException ?? e).Message; } log.WriteLine(s + " -> " + r);
            }
            File.WriteAllText(Out, log + "done\n"); busy = false;
        }

        static Type Find(string n) => typeof(WorldRemote).Assembly.GetType("ZB." + n) ?? typeof(WorldRemote).Assembly.GetType("ZB.Play." + n);
        static string Do(string s)
        {
            int eq = s.IndexOf('='); if (eq > 0 && !s.Substring(0, eq).Contains(' '))
            {
                var path = s.Substring(0, eq).Split('.'); var type = Find(path[0]); object on = null; for (int i = 1; i < path.Length - 1; i++) { on = Get(type, on, path[i]); type = on.GetType(); }
                var f = type.GetField(path[^1], (BindingFlags)62); var p = f == null ? type.GetProperty(path[^1], (BindingFlags)62) : null; var t = f?.FieldType ?? p.PropertyType; var cur = f?.GetValue(on); string v = s.Substring(eq + 1);
                if (cur is UnityEngine.Rendering.VolumeParameter<float> vp) { vp.Override(float.Parse(v, CultureInfo.InvariantCulture)); return v; } var o = t.IsEnum ? Enum.Parse(t, v) : Convert.ChangeType(v, t, CultureInfo.InvariantCulture); if (f != null) f.SetValue(on, o); else p.SetValue(on, o); return v;
            }
            var a = s.Split(' ', StringSplitOptions.RemoveEmptyEntries); string name = a[0]; int d = name.LastIndexOf('.'); var c = d < 0 ? typeof(WorldDev) : Find(name.Substring(0, d)); var m = c.GetMethod(name.Substring(d + 1), (BindingFlags)62); if (m == null) return "no such method";
            return (m.Invoke(null, m.GetParameters().Select((p, i) => i + 1 < a.Length ? Convert.ChangeType(a[i + 1], p.ParameterType, CultureInfo.InvariantCulture) : p.DefaultValue).ToArray()) ?? "ok").ToString();
        }
        static object Get(Type t, object on, string n) => t.GetField(n, (BindingFlags)62)?.GetValue(on) ?? t.GetProperty(n, (BindingFlags)62)?.GetValue(on);
    }
}
#endif

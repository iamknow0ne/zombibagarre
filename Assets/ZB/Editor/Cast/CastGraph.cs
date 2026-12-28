using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;

namespace ZB.Cast.Ed
{
    // Asks Shader Graph what it thinks of our generated graph; its importer keeps quiet in batch mode.
    public static class CastGraph
    {
        const BindingFlags All = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        public static string Check(string path = "Assets/ZB/Shaders/Cast/ZBCast.shadergraph")
        {
            var asm = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Unity.ShaderGraph.Editor"); Type T(string n) { return asm.GetTypes().First(t => t.Name == n); }
            var gd = Activator.CreateInstance(T("GraphData"), true); var mm = Activator.CreateInstance(T("MessageManager"), true); gd.GetType().GetProperty("messageManager", All).SetValue(gd, mm); gd.GetType().GetProperty("assetGuid", All).SetValue(gd, AssetDatabase.AssetPathToGUID(path));
            var de = T("MultiJson").GetMethods(All).First(m => m.Name == "Deserialize"); de.MakeGenericMethod(gd.GetType()).Invoke(null, new[] { gd, File.ReadAllText(path), null, false }); gd.GetType().GetMethods(All).First(m => m.Name == "OnEnable" && m.GetParameters().Length == 0).Invoke(gd, null); gd.GetType().GetMethods(All).First(m => m.Name == "ValidateGraph" && m.GetParameters().Length == 0).Invoke(gd, null);
            var sb = new StringBuilder(); foreach (var kv in (IEnumerable)mm.GetType().GetMethod("GetNodeMessages", All).Invoke(mm, null)) { var v = kv.GetType().GetProperty("Value").GetValue(kv); foreach (var m in (IEnumerable)v) sb.Append(kv.GetType().GetProperty("Key").GetValue(kv) + ": " + m.GetType().GetProperty("message").GetValue(m) + "\n"); }
            var mi = T("ShaderGraphImporter").GetMethods(All).Where(m => m.Name == "GetShaderText").First(m => m.GetParameters().Length == 4); var a = new object[] { path, null, null, null }; var text = (string)mi.Invoke(null, a); File.WriteAllText("Tools/out/graph.shader", text ?? "null"); sb.Append("text " + (text?.Length ?? 0)); return sb.ToString();
        }
    }
}

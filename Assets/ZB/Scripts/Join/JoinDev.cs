#if UNITY_EDITOR && !ZB_WEB
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Looking for what the frame is spent on.
namespace ZB.Joined
{
    public static class JoinDev
    {
        // Which lights cast shadows now and how often they are redrawn; which things are drawn again into them every time.
        public static string Casters()
        {
            var b = new StringBuilder(); foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.enabled && l.shadows != LightShadows.None) { var h = l.GetComponent<HDAdditionalLightData>(); b.AppendLine(l.type + " " + l.transform.parent?.name + "/" + l.name + " range " + l.range.ToString("0") + " " + (h ? h.shadowUpdateMode + " dynamic " + h.alwaysDrawDynamicShadows : "")); }
            var by = new Dictionary<string, (int n, long t)>(); foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.Off || r.staticShadowCaster) continue; Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; if (!m) continue; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += (long)m.GetIndexCount(i) / 3;
                string k = r.GetType().Name + " " + r.transform.root.name + "/" + (r.transform.parent ? r.transform.parent.name : "") + "/" + m.name; by.TryGetValue(k, out var o); by[k] = (o.n + 1, o.t + t);
            }
            b.AppendLine("redrawn every time:"); foreach (var kv in by.OrderByDescending(x => x.Value.t).Take(22)) b.AppendLine("  " + kv.Value.n + " x " + kv.Key + " " + kv.Value.t / 1000 + "k"); return b.ToString();
        }
        // Try things: -1 lets Unity choose the lighter copies, 0 and up forces one.
        public static string ForceLod(int n, bool props = false) { int c = 0; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r is SkinnedMeshRenderer || props) { r.forceMeshLod = (short)n; c++; } return c + " at " + n + ", threshold " + QualitySettings.meshLodThreshold; }
        public static string Threshold(float t) { QualitySettings.meshLodThreshold = t; return "threshold " + t; }
        public static string CastShadows(bool on) { foreach (var r in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off; return "bodies cast " + on; }
        public static string PropShadows(bool on) { foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (!r.staticShadowCaster && r.shadowCastingMode != ShadowCastingMode.Off || !on) r.forceRenderingOff = false; return "ok"; }
        // The heaviest meshes on screen, whatever they are.
        public static string Heavy()
        {
            var by = new Dictionary<string, (int n, long t)>(); foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!r.isVisible || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue; long t = 0; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) t += (long)f.sharedMesh.GetIndexCount(i) / 3; by.TryGetValue(f.sharedMesh.name, out var o); by[f.sharedMesh.name] = (o.n + 1, o.t + t); }
            return "visible " + by.Sum(x => x.Value.t) / 1000 + "k\n" + string.Join("\n", by.OrderByDescending(x => x.Value.t).Take(16).Select(x => x.Value.n + " x " + x.Key + " " + x.Value.t / 1000 + "k"));
        }
    }
}
#endif

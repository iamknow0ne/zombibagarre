using System.Collections.Generic;
using UnityEngine;

namespace ZB.Cast
{
    // The phone's smaller wardrobe. `on` is the switch: off, nothing changes. On, a set keeps its first `keep` pictures,
    // and whatever used one of the rest reads the picture named in `stand` instead. The colours are in the vertices, so the difference is small.
    // Playing: set it before the first body is made. Building the light files: ask Depth and Slice while writing sheets and meshes, and leave it off in the game itself.
    public static class CastSlim
    {
        public static bool on;
        public static readonly Dictionary<string, (int keep, int[] stand)> Cut = new Dictionary<string, (int, int[])> { ["bloom"] = (13, new[] { 2, 10 }) };   // weathered wood reads pale root, iron reads leather
        public static bool For(string set) { return on && Cut.ContainsKey(set); }
        public static int Depth(string set, int depth) { return For(set) ? Mathf.Min(depth, Cut[set].keep) : depth; }
        public static float Slice(string set, float z) { if (!For(set)) return z; var (keep, stand) = Cut[set]; int i = Mathf.RoundToInt(z) - keep; return i < 0 || i >= stand.Length ? z : stand[i]; }

        // the same body with its picture numbers changed
        internal static CastLook Look(CastLook l)
        {
            var c = Object.Instantiate(l); c.name = l.name; c.hideFlags = HideFlags.HideAndDontSave; c.mesh = Object.Instantiate(l.mesh); c.mesh.name = l.mesh.name; c.mesh.hideFlags = HideFlags.HideAndDontSave;
            var uv = new List<Vector4>(); c.mesh.GetUVs(0, uv); for (int i = 0; i < uv.Count; i++) { var v = uv[i]; v.z = Slice(l.set, v.z); uv[i] = v; } c.mesh.SetUVs(0, uv); return c;
        }
    }
}

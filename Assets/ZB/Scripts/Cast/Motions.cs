using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace ZB.Cast
{
    public struct Clip { public int start, frames, loop; public float speed, hit; public float Length => (loop == 1 ? frames : frames - 1) / 30f; }

    // All movements, as rotations on our skeleton. Baked by Tools/Cast/motion_bake.py.
    public static class Motions
    {
        public static NativeArray<Clip> clips; public static NativeArray<quaternion> rot; public static NativeArray<float4> hips; // hips: position in leg lengths, w = feet on the ground (1 left, 2 right)
        static readonly Dictionary<string, int> index = new Dictionary<string, int>(); static readonly List<string> names = new List<string>();
        public static bool Loaded => clips.IsCreated;

        public static void Load()
        {
            if (Loaded) return; index.Clear(); names.Clear();
            var b = Resources.Load<TextAsset>("Cast/motion").bytes; int n = System.BitConverter.ToInt32(b, 8), at = 12, frames = 0;
            clips = new NativeArray<Clip>(n, Allocator.Persistent); var from = new int[n];
            for (int i = 0; i < n; i++)
            {
                string s = Encoding.ASCII.GetString(b, at, 24).TrimEnd('\0'); index[s] = i; names.Add(s);
                clips[i] = new Clip { start = frames, frames = System.BitConverter.ToInt32(b, at + 24), loop = System.BitConverter.ToInt32(b, at + 28), speed = System.BitConverter.ToSingle(b, at + 32), hit = System.BitConverter.ToSingle(b, at + 36) };
                from[i] = at + 40; int f = clips[i].frames; frames += f; at += 40 + f * 16 + f * Rig.Count * 8;
            }
            rot = new NativeArray<quaternion>(frames * Rig.Count, Allocator.Persistent, NativeArrayOptions.UninitializedMemory); hips = new NativeArray<float4>(frames, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < n; i++)
            {
                var c = clips[i]; int p = from[i];
                for (int f = 0; f < c.frames; f++, p += 16) hips[c.start + f] = new float4(System.BitConverter.ToSingle(b, p), System.BitConverter.ToSingle(b, p + 4), System.BitConverter.ToSingle(b, p + 8), System.BitConverter.ToSingle(b, p + 12));
                for (int k = 0; k < c.frames * Rig.Count; k++, p += 8) rot[c.start * Rig.Count + k] = math.normalize(new quaternion(System.BitConverter.ToInt16(b, p) / 32767f, System.BitConverter.ToInt16(b, p + 2) / 32767f, System.BitConverter.ToInt16(b, p + 4) / 32767f, System.BitConverter.ToInt16(b, p + 6) / 32767f));
            }
        }

        public static void Unload() { if (!Loaded) return; clips.Dispose(); rot.Dispose(); hips.Dispose(); }
        public static int Id(string name) { Load(); return index.TryGetValue(name, out int i) ? i : -1; }
        public static bool Has(string name) { Load(); return index.ContainsKey(name); }
        public static string Name(int i) { return names[i]; }

        // every clip called prefix0, prefix1, ... in order
        public static int[] Family(string prefix) { Load(); var l = new List<int>(); for (int i = 0; index.TryGetValue(prefix + i, out int k); i++) l.Add(k); return l.ToArray(); }
    }
}

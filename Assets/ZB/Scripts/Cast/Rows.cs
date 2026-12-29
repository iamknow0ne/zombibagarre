using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace ZB.Cast
{
    // One line of numbers per body, read by ZBCast.hlsl. Keeps every body on the same shader without extra material setup.
    //  0 sick, old blood, dirt, seed        1 burnt, frost, shock, glow       2 tatter, takes rain (above 1: always streaming), fading, rim
    //  3..6 tints 1..4 (rgb, strength)      7 skin tone, eye shine            8 cuts, wounds, mouth height, -
    //  9..20 wound (rest position, radius)  21..32 (direction, 1 = slash)
    //  33..38 cut (point, 1 = clean)  39..44 (direction, reach)  45..50 (middle of the lost part)   51 glow colour   52 a lamp or a heart in the body (rest position, strength)   53 how big it is   55..57 what a survivor wears, dyed: top, legs, head
    public static class Rows
    {
        public const int Width = 64, Max = 224, Wounds = 12, Cuts = 6;
        static Texture2D tex; static NativeArray<Vector4> px; static bool dirty; static readonly Stack<int> free = new Stack<int>();
        static readonly int Bodies = Shader.PropertyToID("_ZBBodies");

        public static void Ready()
        {
            if (tex) { Shader.SetGlobalTexture(Bodies, tex); return; }
            tex = new Texture2D(Width, Max, TextureFormat.RGBAFloat, false, true) { name = "cast bodies", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            px = tex.GetPixelData<Vector4>(0); for (int i = 0; i < px.Length; i++) px[i] = Vector4.zero;
            free.Clear(); for (int i = Max - 1; i >= 0; i--) free.Push(i);
            Shader.SetGlobalTexture(Bodies, tex); dirty = true;
        }

        public static int Take() { Ready(); return free.Count > 0 ? free.Pop() : Max - 1; }
        public static void Give(int r) { free.Push(r); }
        public static void Set(int row, int i, Vector4 v) { px[row * Width + i] = v; dirty = true; }
        public static Vector4 Get(int row, int i) { return px[row * Width + i]; }
        public static void Clear(int row) { for (int i = 0; i < Width; i++) px[row * Width + i] = Vector4.zero; dirty = true; }
        public static void Upload() { if (!dirty || !tex) return; tex.Apply(false); dirty = false; }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ZB
{
    // The wound field: one coarse 3D texture over the whole town. Every wall, roof, window and paving stone reads it,
    // so a blast costs one small compute job, whatever it hits.
    public static class Wounds
    {
        const int N = 450, Tall = 40; const float Height = 24f;
        static RenderTexture field; static ComputeShader cs; static Vector3 origin; static float width, heatLeft, tick;
        static readonly Vector4[] planes = new Vector4[8]; static int ball, slab, cool, clear;
        static readonly int Field = Shader.PropertyToID("_Field"), Size = Shader.PropertyToID("_Size"), Origin = Shader.PropertyToID("_Origin"), P = Shader.PropertyToID("_P"), Add = Shader.PropertyToID("_Add"), TallId = Shader.PropertyToID("_Tall"), From = Shader.PropertyToID("_From"), Planes = Shader.PropertyToID("_Plane"), Count = Shader.PropertyToID("_Planes");

        public static void Begin(float half, float low)
        {
            width = half * 2; origin = new Vector3(-half, low, -half); cs = Resources.Load<ComputeShader>("World/Wounds"); if (!cs || !SystemInfo.supportsComputeShaders) { cs = null; Shader.SetGlobalTexture("_ZBWound", Blank()); }
            else
            {
                if (!field) { field = new RenderTexture(N, N, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { dimension = UnityEngine.Rendering.TextureDimension.Tex3D, volumeDepth = Tall, enableRandomWrite = true, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "wounds" }; field.Create(); }
                ball = cs.FindKernel("Ball"); slab = cs.FindKernel("Slab"); cool = cs.FindKernel("Cool"); clear = cs.FindKernel("Clear"); cs.SetVector(Size, new Vector4(N, N, Tall, 0)); cs.SetVector(Origin, new Vector4(origin.x, origin.y, origin.z, width)); cs.SetVector(TallId, new Vector4(Height, 0, 0, 0)); foreach (int k in new[] { ball, slab, cool, clear }) cs.SetTexture(k, Field, field);
                cs.Dispatch(clear, N / 8 + 1, N / 8 + 1, Tall / 4); Shader.SetGlobalTexture("_ZBWound", field);
            }
            Shader.SetGlobalVector("_ZBWorld", new Vector4(width, half, Height, low)); heatLeft = 0;
        }
        static Texture3D blank; static Texture3D Blank() { if (blank) return blank; blank = new Texture3D(2, 2, 2, TextureFormat.RGBA32, false); blank.SetPixels32(new Color32[8]); blank.Apply(); return blank; }

        static bool Window(Bounds b, out Vector3Int from, out Vector3Int groups)
        {
            Vector3 Q(Vector3 p) => new((p.x - origin.x) / width * N, (p.z - origin.z) / width * N, (p.y - origin.y) / Height * Tall); Vector3 lo = Q(b.min), hi = Q(b.max);
            from = Vector3Int.Max(Vector3Int.FloorToInt(lo), Vector3Int.zero); var to = Vector3Int.Min(Vector3Int.CeilToInt(hi), new Vector3Int(N, N, Tall)); var s = to - from; groups = new Vector3Int((s.x + 3) / 4, (s.y + 3) / 4, (s.z + 3) / 4); return s.x > 0 && s.y > 0 && s.z > 0;
        }

        // hole: how much masonry goes at the middle, soot: how black, heat: how long it glows (0..1)
        public static void Ball(Vector3 p, float radius, float hole, float soot, float heat)
        {
            if (!cs || !Window(new Bounds(p, Vector3.one * radius * 3.8f), out var f, out var g)) return;
            cs.SetVector(P, new Vector4(p.x, p.y, p.z, radius)); cs.SetVector(Add, new Vector4(hole, soot, 0, heat)); cs.SetInts(From, f.x, f.y, f.z); cs.Dispatch(ball, g.x, g.y, g.z); heatLeft = Mathf.Max(heatLeft, heat);
        }

        // Old blood on the ground.
        public static void Stain(Vector3 p, float radius)
        {
            if (!cs || !Window(new Bounds(p, new Vector3(radius * 3.8f, 1, radius * 3.8f)), out var f, out var g)) return; cs.SetVector(P, new Vector4(p.x, p.y, p.z, radius)); cs.SetVector(Add, new Vector4(0, 0, 1, 0)); cs.SetInts(From, f.x, f.y, f.z); cs.Dispatch(ball, g.x, g.y, g.z);
        }

        // Eats everything between two heights inside a house's outline.
        public static void Slab(List<Vector2> foot, int[] open, Bounds b, float y0, float y1, float eaves)
        {
            b.min = new Vector3(b.min.x - 1, y0 - 1, b.min.z - 1); b.max = new Vector3(b.max.x + 1, y1, b.max.z + 1); if (!cs || !Window(b, out var f, out var g)) return; int n = Mathf.Min(8, foot.Count);
            for (int i = 0; i < n; i++) { Vector2 a = foot[i], d = (foot[(i + 1) % foot.Count] - a).normalized, o = new Vector2(d.y, -d.x); planes[i] = new Vector4(o.x, o.y, Vector2.Dot(a, o), open[i] != 0 ? 1.1f : -.55f); }
            cs.SetVectorArray(Planes, planes); cs.SetInt(Count, n); cs.SetVector(P, new Vector4(y0, y1, eaves, 0)); cs.SetInts(From, f.x, f.y, f.z); cs.Dispatch(slab, g.x, g.y, g.z);
        }

        public static void Tick(float dt)
        {
            if (!cs || heatLeft <= 0) return; tick += dt; if (tick < .25f) return; float step = tick * .2f; tick = 0; heatLeft -= step; cs.SetVector(Add, new Vector4(0, 0, 0, Mathf.Max(step, .005f))); cs.Dispatch(cool, N / 8 + 1, N / 8 + 1, Tall / 4);
        }
    }
}

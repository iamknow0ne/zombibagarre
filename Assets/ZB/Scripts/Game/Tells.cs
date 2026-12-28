using System.Collections.Generic;
using UnityEngine;

// Warnings on the ground before a heavy blow, and the marks that move with the Warden's bell.
namespace ZB.Play
{
    public sealed class Tell
    {
        public Transform box; public Renderer renderer; public object owner; public Vector3 at, dir; public int shape;
        public float radius, length, width, half, time, total, fade; public bool live, moving; public Color colour;
        // Is this spot (with some room) inside the danger? Used by the bot and by the Warden's blows.
        public bool Covers(Vector3 p, float room)
        {
            var d = Geo.Flat(p - at); float r = d.magnitude;
            if (shape == 0) return r < radius + room;
            if (shape == 1) return Mathf.Abs(r - radius) < width + room;
            if (shape == 2) { float f = Vector3.Dot(d, dir), s = Mathf.Abs(Vector3.Dot(d, new Vector3(dir.z, 0, -dir.x))); return f > -room && f < length + room && s < width / 2 + room; }
            return r < radius + room && (r < 1 || Vector3.Angle(dir, d) < half + room * 20);
        }
    }

    public static class Tells
    {
        public static readonly List<Tell> live = new List<Tell>(16);
        static readonly Stack<Tell> spare = new Stack<Tell>(); static Transform root; static Material material; static MaterialPropertyBlock block; static Mesh cube;
        static readonly int tint = Shader.PropertyToID("_Tint"), shapeId = Shader.PropertyToID("_Shape"), fill = Shader.PropertyToID("_Fill"), size = Shader.PropertyToID("_Size"), power = Shader.PropertyToID("_Power");
        static readonly Color danger = new Color(1, .23f, .07f);

        public static Tell Disc(object owner, Vector3 at, float radius, float seconds) { return New(owner, 0, at, Vector3.forward, seconds, radius, 0, 0, 0); }
        public static Tell Lane(object owner, Vector3 from, Vector3 dir, float length, float width, float seconds) { return New(owner, 2, from, dir, seconds, 0, length, width, 0); }
        public static Tell Fan(object owner, Vector3 at, Vector3 dir, float radius, float half, float seconds) { return New(owner, 3, at, dir, seconds, radius, 0, 0, half); }
        // A wave of dust and sound that spreads; the owner moves its radius.
        public static Tell Ring(object owner, Vector3 at, float width, Color colour) { var t = New(owner, 1, at, Vector3.forward, 99, .1f, 0, width, 0); t.moving = true; t.colour = colour; return t; }
        // A quiet mark, for where a throw will land.
        public static Tell Mark(object owner, float radius, Color colour) { var t = New(owner, 0, Vector3.zero, Vector3.forward, 99, radius, 0, 0, 0); t.moving = true; t.colour = colour; return t; }

        static Tell New(object owner, int shape, Vector3 at, Vector3 dir, float seconds, float radius, float length, float width, float half)
        {
            var t = spare.Count > 0 ? spare.Pop() : Build(); if (!t.box) t = Build();
            t.owner = owner; t.shape = shape; t.at = at; t.dir = dir; t.total = seconds; t.time = 0; t.radius = radius; t.length = length; t.width = width; t.half = half; t.fade = 1; t.live = true; t.moving = false; t.colour = danger;
            t.box.gameObject.SetActive(true); live.Add(t); Place(t); return t;
        }
        static Tell Build()
        {
            if (!root) root = new GameObject("tells").transform;
            if (!material) { material = new Material(Resources.Load<Shader>("Game/Tell")) { name = "tell" }; block = new MaterialPropertyBlock(); }
            if (!cube) { var g0 = GameObject.CreatePrimitive(PrimitiveType.Cube); cube = g0.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(g0); }
            var g = new GameObject("tell"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = cube;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return new Tell { box = g.transform, renderer = r };
        }

        // Owner turned or walked while winding up.
        public static void Aim(object owner, Vector3 at, Vector3 dir) { foreach (var t in live) if (t.owner == owner && t.live) { t.at = at; t.dir = dir; } }
        public static void Cancel(object owner) { for (int i = 0; i < live.Count; i++) if (live[i].owner == owner) live[i].live = false; }
        public static void Clear() { foreach (var t in live) if (t.box) { t.box.gameObject.SetActive(false); spare.Push(t); } live.Clear(); }

        public static void Tick(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var t = live[i]; t.time += dt; if (t.time >= t.total) t.live = false;
                if (!t.live) t.fade -= dt * 6;
                if (t.fade <= 0) { t.box.gameObject.SetActive(false); live.RemoveAt(i); spare.Push(t); continue; }
                Place(t);
            }
        }
        static void Place(Tell t)
        {
            const float tall = 3;
            Vector3 half = t.shape == 2 ? new Vector3(t.width / 2, tall / 2, t.length / 2) : new Vector3(t.radius + t.width, tall / 2, t.radius + t.width), centre = t.shape == 2 ? t.at + t.dir * half.z : t.at;
            t.box.SetPositionAndRotation(centre, Quaternion.LookRotation(t.dir)); t.box.localScale = half * 2;
            float u = Mathf.Clamp01(t.time / t.total), show = Mathf.Clamp01(t.time * 8) * t.fade;
            block.SetColor(tint, t.colour); block.SetFloat(shapeId, t.shape); block.SetFloat(fill, t.moving ? 0 : u); block.SetFloat(power, show * (t.moving ? .7f : .45f + .6f * u));
            block.SetVector(size, new Vector4(half.x, half.z, t.shape == 3 ? t.half * Mathf.Deg2Rad : t.width, tall)); t.renderer.SetPropertyBlock(block);
        }
    }
}

using UnityEngine;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

// What stays behind on ground and walls: blood, bullet holes, scorch, frost, bloody footprints.
// Two sheets of sixteen pictures, projected as decals from a fixed pool; the oldest make room for the newest.
namespace ZB
{
    // pictures on the sheets, in reading order
    public enum Mark
    {
        Throw0, Throw1, Throw2, Throw3, Burst0, Burst1, Burst2, Burst3, Pool0, Pool1, Pool2, Pool3, Drops, Drag, Sole, Runs,
        Asphalt, Plaster, Wood, Metal, Glass, Dirt, Scorch0, Scorch1, Char, Frost, Slash, Stone, Shock, Wet, Chip, Broken
    }

    public class FxMarks : MonoBehaviour
    {
        static FxMarks I;
        struct Slot
        {
            public Transform tr;
#if !ZB_WEB
            public DecalProjector d;
#endif
            public float born, grow, from, life, fade; public Vector2 size; public float depth; public bool live;
        }
        const int Blood = 260, Holes = 170; readonly Slot[] slot = new Slot[Blood + Holes]; int nextBlood, nextHole; Material blood, holes;

        public static void Begin(Transform parent)
        {
            var g = new GameObject("marks"); g.transform.SetParent(parent, false); I = g.AddComponent<FxMarks>(); I.blood = Resources.Load<Material>("Fx/mark_blood"); I.holes = Resources.Load<Material>("Fx/mark_holes");
        }

        /// Presses a mark onto a surface. along: where the picture's +x points; stretch its length against its width. grow: seconds to reach full size. life 0 stays until its place is needed.
        public static int Put(Mark m, Vector3 p, Vector3 normal, Vector3 along, float size, float stretch = 1, float fade = 1, float grow = 0, float life = 0, bool mirror = true)
        {
            if (!I || size <= 0) return -1; bool red = (int)m < 16; int i = red ? I.nextBlood : Blood + I.nextHole; if (red) I.nextBlood = (I.nextBlood + 1) % Blood; else I.nextHole = (I.nextHole + 1) % Holes;
            ref var s = ref I.slot[i];
#if !ZB_WEB
            if (!s.tr) { var g = new GameObject("mark"); g.SetActive(false); g.transform.SetParent(I.transform, false); s.tr = g.transform; s.d = g.AddComponent<DecalProjector>(); s.d.material = red ? I.blood : I.holes; s.d.drawDistance = 46; s.d.fadeScale = .85f; s.d.startAngleFade = 60; s.d.endAngleFade = 85; g.SetActive(true); }
            // the projector looks along its z; its x and y are the picture's
            along = Vector3.ProjectOnPlane(along, normal); if (along.sqrMagnitude < 1e-4f) along = Vector3.Cross(normal, Mathf.Abs(normal.y) > .9f ? Vector3.forward : Vector3.up); along.Normalize();
            var up = Vector3.Cross(along, -normal); s.tr.SetPositionAndRotation(p, Quaternion.LookRotation(-normal, -up)); int c = (int)m % 16; bool flip = mirror && Random.value < .5f;
            s.d.uvScale = new Vector2(.25f, flip ? -.25f : .25f); s.d.uvBias = new Vector2((c % 4) * .25f, 1 - (c / 4 + (flip ? 0 : 1)) * .25f); s.size = new Vector2(size * stretch, size); s.depth = .20f;   // thin, so what lies on the ground does not climb up legs
            s.fade = fade; s.born = Time.time; s.grow = grow; s.life = life; s.live = grow > 0 || life > 0; s.from = .22f;
            s.d.fadeFactor = grow > 0 ? 0 : fade; Size(ref s, grow > 0 ? s.from : 1); if (!s.d.enabled) s.d.enabled = true;
#endif
            return i;
        }
        static void Size(ref Slot s, float k)
        {
#if !ZB_WEB
            s.d.size = new Vector3(s.size.x * k, s.size.y * k, s.depth); s.d.pivot = Vector3.zero;
#endif
        }
        void Update()
        { using var part_ = GameDev.Within("fxmarks");
#if !ZB_WEB
            using var meter = Fx.Meter.Auto();
            for (int i = 0; i < slot.Length; i++)
            {
                ref var s = ref slot[i]; if (!s.live) continue; float t = Time.time - s.born;
                if (s.grow > 0) { float k = 1 - Mathf.Pow(1 - Mathf.Clamp01(t / s.grow), 2.4f); Size(ref s, Mathf.Lerp(s.from, 1, k)); s.d.fadeFactor = s.fade * Mathf.Clamp01(t * 2.5f); if (t >= s.grow && s.life <= 0) s.live = false; }
                if (s.life > 0) { float left = s.life - t; s.d.fadeFactor = s.fade * Mathf.Clamp01(left / Mathf.Min(4, s.life * .5f)) * (s.grow > 0 ? Mathf.Clamp01(t * 2.5f) : 1); if (left <= 0) { s.d.enabled = false; s.live = false; } }
            }
#endif
        }
        public static int Count { get { int n = 0; if (I) foreach (var s in I.slot) if (s.tr) n++; return n; } }
        public static void Clear()
        {
            if (!I) return;
#if !ZB_WEB
            foreach (var s in I.slot) if (s.d) s.d.enabled = false;
#endif
        }
    }
}

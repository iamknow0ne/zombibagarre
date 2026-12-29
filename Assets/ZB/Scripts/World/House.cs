using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZB
{
    // One house: its walls, its hundreds of small parts, how it breaks and how it comes down.
    // Bullets find the nearest pane. Blasts paint the wound field (holes, soot), knock parts off, and wear the house down.
    public class House : MonoBehaviour, IHurt
    {
        class Piece { public string name; public Renderer r; public Vector3 at, size; public Quaternion q; public float mass; public int glass; public bool gone, broken; } // glass: 0 none, 1 window, 2 shop front
        public PlanHouse plan; public Color tint = Color.white; public float floor, top, peak; public List<Vector2> foot;
        public readonly List<Vector3> doors = new(), shape = new(); public readonly List<(Vector3 at, Vector3 along, Vector3 outward, float length)> terraces = new(); public readonly List<(Vector3 at, string name)> signs = new();
        readonly List<Piece> pieces = new(); readonly List<Piece> toBreak = new(); GameObject walls, roof, core, inside; MeshCollider solid; Transform parts;
        public float health, healthMax; public bool Fallen { get; private set; } public float Sunk { get; private set; }   // 0 to 1 while it comes down
        public Vector3 Centre => solid ? solid.bounds.center : transform.position;
        public Bounds Bounds => solid ? solid.bounds : new Bounds(transform.position, Vector3.one);
        public Surf Surface => plan != null && plan.style == "enduit" ? Surf.Plaster : Surf.Stone;
        public bool Alive => !Fallen;

        public static House Make(PlanHouse p, Transform parent, System.Func<Vector2, float> ground)
        {
            var g = new GameObject("house " + p.style + " " + p.floors); g.transform.SetParent(parent, false); var h = g.AddComponent<House>(); h.plan = p; h.parts = new GameObject("parts").transform; h.parts.SetParent(g.transform, false);
            h.healthMax = h.health = p.area * (p.floors + 1) * (p.weak ? 1.1f : 3f); new Architect(h, p, ground).Build(); return h;
        }

        public void Add(string name, Vector3 at, float yaw, Vector3 size, float mass = 0, float pitch = 0)
        {
            var part = Kit.Get(name, (int)(at.x * 7 + at.y * 3 + at.z * 13)); if (part == null) return; var q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, 0); bool trim = name == "chambranle" || name.StartsWith("fenetre") || name.StartsWith("bandeau") || name.StartsWith("vitrine") || name.StartsWith("porte") || name == "rideau";
            var g = Kit.Put(part, parts, at, q, size, !trim); if (name.StartsWith("cheminee")) { g.layer = Layer.Prop; g.AddComponent<BoxCollider>(); }      // cover up there, and nobody walks through one
            pieces.Add(new Piece { name = name, r = g.GetComponent<Renderer>(), at = at, q = q, size = size, mass = mass, glass = name.StartsWith("fenetre") ? 1 : name.StartsWith("vitrine") ? 2 : 0 });
        }
        public void BreakLater() { toBreak.Add(pieces[^1]); }

        public void Finish(Weld w, Weld r, Weld c)
        {
            walls = w.Show("walls", transform); if (!r.Empty) roof = r.Show("roof", transform); core = c.Show("core", transform, false); core.SetActive(false);
            var v = new List<Vector3>(); foreach (var q in foot) { v.Add(new Vector3(q.x, floor - .6f, q.y)); v.Add(new Vector3(q.x, top - .1f, q.y)); } foreach (var s in shape) v.Add(s);
            var m = new Mesh { name = "solid" }; m.SetVertices(v); var t = new List<int>(); for (int i = 0; i + 2 < v.Count; i++) { t.Add(i); t.Add(i + 1); t.Add(i + 2); } m.SetTriangles(t, 0); // a convex collider only looks at the points
            solid = gameObject.AddComponent<MeshCollider>(); solid.convex = true; solid.sharedMesh = m; gameObject.layer = 0;
            foreach (var p in toBreak) Smash(p, false); toBreak.Clear();
        }

        // ---------------------------------------------------------------- being hurt
        public void Hurt(in Hit h)
        {
            if (Fallen) return; if (h.type is Dmg.Bullet or Dmg.Pellet or Dmg.Blade or Dmg.Blunt)
            {
                Piece pane = null, part = null; float near = 1.7f; foreach (var p in pieces)
                {
                    if (p.gone) continue; var d = Quaternion.Inverse(p.q) * (h.point - p.at); var half = p.r.localBounds.extents; var c = p.r.localBounds.center; float x = Mathf.Abs(d.x - c.x * p.size.x) - half.x * p.size.x, y = Mathf.Abs(d.y - c.y * p.size.y) - half.y * p.size.y; if (x > .10f || y > .10f || Mathf.Abs(d.z) > near) continue;
                    if (p.glass == 0 && p.mass <= 0) continue; if (p.glass > 0) pane = p; else part = p;
                }
                bool shield = part != null && (part.name == "volets_clos" || part.name == "planches"); if (pane != null && !shield) Smash(pane, true); if (part != null) { wear.TryGetValue(part, out float used); used += h.amount; wear[part] = used; if (used > part.mass * 7) Drop(part, h.dir * 2 + Vector3.up); }
                return;
            }
            Struck(h.point, 1.5f, h.amount);
        }
        readonly Dictionary<Piece, float> wear = new();

        // A blast near the house. The town has already marked the wound field.
        public void Struck(Vector3 p, float radius, float amount)
        {
            if (Fallen) return; float reach = radius * 2.1f; core.SetActive(true); if (!inside) inside = Rooms();
            foreach (var q in pieces)
            {
                if (q.gone) continue; float d = Vector3.Distance(q.r.bounds.ClosestPoint(p), p); if (d > reach) continue; var away = (q.r.bounds.center - p).normalized * Mathf.Lerp(9, 2, d / reach) + Vector3.up * 2;
                if (d < radius * .62f) Drop(q, away); else if (q.glass > 0) Smash(q, true); else if (q.mass > 0 && Random.value < .7f - d / reach * .5f) Drop(q, away);
            }
            health -= amount; if (health <= 0 && plan.weak) StartCoroutine(Fall());
        }

        void Smash(Piece p, bool loud)
        {
            if (p.broken || p.gone) return; p.broken = true; var ms = p.r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i].name == "vitre") ms[i] = Kit.Mat("vitre_brisee_f"); else if (ms[i].name == "boutique") ms[i] = Kit.Mat("boutique_brisee"); p.r.sharedMaterials = ms;
            if (!loud) return; var c = p.r.bounds.center; Ev.Broke(c, Surf.Glass, p.glass == 2 ? 2.4f : 1.2f); Rubble.Glass(p.r.bounds, p.q * Vector3.back, p.glass == 2 ? 26 : 12);
        }
        static void Away(Piece p) { p.r.enabled = false; if (p.name.StartsWith("cheminee") && p.r.TryGetComponent<Collider>(out var c)) c.enabled = false; }
        void Drop(Piece p, Vector3 push)
        {
            if (p.gone) return; if (p.glass > 0) Smash(p, true); p.gone = true; var c = p.r.bounds.center; Away(p); bool wood = p.name.StartsWith("volet") || p.name == "planches" || p.name.StartsWith("porte") || p.name.StartsWith("fenetre");
            if (p.mass > 0) Rubble.Throw(p.r, push, p.mass); else Rubble.Chunks(p.r.bounds, push, wood ? Surf.Wood : Surf.Stone, 3); Ev.Broke(c, wood ? Surf.Wood : p.name.StartsWith("cheminee") ? Surf.Stone : Surf.Metal, p.r.bounds.size.magnitude);
        }

        // Floors, papered walls and a stair of rubble inside, made the first time someone opens the house.
        GameObject Rooms()
        {
            var w = new Weld { tint = new Color(.75f, .72f, .68f) }; var c = Vector2.zero; foreach (var q in foot) c += q; c /= foot.Count; var inner = new List<Vector2>(); foreach (var q in foot) inner.Add(Vector2.MoveTowards(q, c, .42f));
            List<Vector3> At(float y) { var l = new List<Vector3>(); foreach (var q in inner) l.Add(new Vector3(q.x, y, q.y)); return l; }
            for (int f = 0; f <= plan.floors; f++) { float y = f == 0 ? floor + .02f : floor + plan.gf + plan.fh * (f - 1); w.Fan("plancher", At(y), Vector3.up, Vector3.right, Vector3.forward); if (f > 0) { w.Fan("dedans", At(y - .24f), Vector3.down, Vector3.right, Vector3.forward); for (int i = 0; i < inner.Count; i++) { Vector2 a = inner[i], b = inner[(i + 1) % inner.Count]; if ((b - a).magnitude < .1f) continue; var n = new Vector2(b.y - a.y, a.x - b.x).normalized; w.Quad("coeur", new(a.x, y - .24f, a.y), new(b.x, y - .24f, b.y), new(b.x, y, b.y), new(a.x, y, a.y), new(n.x, 0, n.y)); } } }
            // one wall down the middle each way
            for (int k = 0; k < 2; k++) { var d = (foot[(k + 1) % foot.Count] - foot[k]).normalized; float lo = 0, hi = 0; foreach (var q in inner) { float s = Vector2.Dot(q - c, d); lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s); } var a = c + d * lo * .85f; var b = c + d * hi * .85f; var n = new Vector2(d.y, -d.x); foreach (int s in new[] { 1, -1 }) w.Quad("dedans", new Vector3(a.x + n.x * s * .06f, floor, a.y + n.y * s * .06f), new Vector3(b.x + n.x * s * .06f, floor, b.y + n.y * s * .06f), new Vector3(b.x + n.x * s * .06f, top - .3f, b.y + n.y * s * .06f), new Vector3(a.x + n.x * s * .06f, top - .3f, a.y + n.y * s * .06f), new Vector3(n.x * s, 0, n.y * s)); }
            var g = w.Show("rooms", transform, false); return g;
        }

        // ---------------------------------------------------------------- coming down
        public IEnumerator Fall(bool quiet = false)
        {
            if (Fallen) yield break; Fallen = true; var b = solid.bounds; core.SetActive(true); if (!inside) inside = Rooms(); var c = b.center; float T = quiet ? .01f : 1.7f + plan.floors * .5f, t = 0, shown = peak; var heap = Rubble.Heap(this, foot, floor, plan.floors, plan.seed); heap.localScale = new Vector3(1, .02f, 1);
            if (!quiet) { Ev.Broke(c, Surf.Stone, b.size.magnitude); Town.I.StartCoroutine(Rubble.Dust(b, T)); }
            var tilt = Quaternion.AngleAxis(R(-1, 1), new Vector3(R(-1, 1), 0, R(-1, 1)).normalized); int n = 0;
            while (t < T)
            {
                t += Time.deltaTime; float k = Mathf.Clamp01(t / T); k *= k; Sunk = Mathf.Min(k, .99f); float y = Mathf.Lerp(peak + 1, floor + 1.1f, k); if (shown - y > .5f || k >= 1) { Wounds.Slab(foot, plan.street, b, y, shown + 1, top - .8f); shown = y; }
                foreach (var p in pieces) if (!p.gone && p.at.y > y - .4f) { if (quiet || n++ % 3 != 0 || p.mass <= 0) { p.gone = true; Away(p); if (!quiet && n % 4 == 0) Rubble.Chunks(p.r.bounds, Vector3.down * 2, Surf.Stone, 2); } else Drop(p, Random.insideUnitSphere * 2.5f); }
                // the house leans and sinks into itself as its top is eaten away
                foreach (var g in new[] { walls, roof, core, inside }) if (g) { g.transform.position = Vector3.down * k * 1.4f; g.transform.rotation = Quaternion.Slerp(Quaternion.identity, tilt, k); }
                if (!quiet && Random.value < .6f) Rubble.Chunks(new Bounds(new Vector3(c.x, y, c.z), new Vector3(b.size.x * .8f, .6f, b.size.z * .8f)), Vector3.down * 3 + Random.insideUnitSphere * 3, Surf.Stone, 3);
                heap.localScale = new Vector3(1, Mathf.Lerp(.02f, 1, Mathf.InverseLerp(.35f, 1, k)), 1); yield return null;
            }
            Wounds.Slab(foot, plan.street, b, floor + 1.1f, peak + 2, top - .8f); foreach (var p in pieces) if (!p.gone && p.at.y > floor + .7f) { p.gone = true; Away(p); }
            if (roof) roof.SetActive(false); if (inside) inside.SetActive(false); Stump(walls); Stump(core); heap.localScale = Vector3.one; solid.enabled = false; Sunk = 1; Ways.Changed(b); foreach (var s in signs) Lamps.Out(s.at, 1.5f);
        }
        // Once the dust has settled only the foot of the walls is kept; the rest was cut away by the wound field and need not be drawn.
        void Stump(GameObject g)
        {
            var f = g.GetComponent<MeshFilter>(); var m = Instantiate(f.sharedMesh); var v = m.vertices; float cut = floor + 2f; var keep = new List<int>();
            for (int s = 0; s < m.subMeshCount; s++) { keep.Clear(); var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) if (Mathf.Min(v[t[i]].y, v[t[i + 1]].y, v[t[i + 2]].y) < cut) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); } m.SetTriangles(keep, s, false); }
            f.sharedMesh = m;
        }
        static float R(float a, float b) => Random.Range(a, b);
    }
}

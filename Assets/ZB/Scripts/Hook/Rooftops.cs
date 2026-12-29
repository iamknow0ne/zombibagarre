using System.Collections.Generic;
using UnityEngine;

// What can be stood on up there, and what the hook may bite. Nothing is listed beforehand: the town is felt from above with rays,
// so roofs, containers and lorries all count, and a house that fell no longer does.
namespace ZB.Play
{
    public struct Anchor { public Vector3 at, land, dir; public Collider on; public House house; public float length; public bool far; public bool Good => on && on.enabled && (!house || !house.Fallen); }

    public static class Rooftops
    {
        // The whole of the hook and the roofs hangs on this. On for the Mac ("-zbnohook" leaves it out), off in the browser until it has been tried there.
#if ZB_WEB
        public static bool on = false;
#else
        public static bool on = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zbnohook") < 0;
#endif
        public const float Range = 23, Steep = .64f, Slippery = .75f;                // how far the line goes; the steepest slope the feet hold on (50 degrees); from 41 on one slides down when standing still

        // The highest solid thing above this spot. Invisible walls do not count.
        public static bool Top(Vector3 p, float from, out RaycastHit h, float down = 60)
        {
            return Physics.Raycast(new Vector3(p.x, from, p.z), Vector3.down, out h, down, Layer.Solid, QueryTriggerInteraction.Ignore) && Real(h.collider);
        }
        static readonly Dictionary<Collider, bool> known = new Dictionary<Collider, bool>();
        static bool Real(Collider c) { if (known.TryGetValue(c, out bool yes)) return yes; if (known.Count > 4000) known.Clear(); return known[c] = c.GetComponent<House>() || c.GetComponentInChildren<Renderer>() || c.name == "wall"; }

        // Room for two feet and a head.
        public static bool Standable(RaycastHit h)
        {
            if (h.normal.y < Steep) return false; float slope = Mathf.Sqrt(1 - h.normal.y * h.normal.y) / h.normal.y;
            for (int i = 0; i < 4; i++) { var o = Quaternion.Euler(0, i * 90 + 45, 0) * Vector3.forward * .34f; if (!Physics.Raycast(h.point + o + Vector3.up * 1.2f, Vector3.down, out var g, 2.2f, Layer.Solid, QueryTriggerInteraction.Ignore) || Mathf.Abs(g.point.y - h.point.y) > .34f * slope + .22f) return false; }
            return !Physics.CheckCapsule(h.point + Vector3.up * .75f, h.point + Vector3.up * 1.55f, .26f, Layer.Solid, QueryTriggerInteraction.Ignore);
        }
        // How high above the street.
        public static float Above(Vector3 p) { return Town.I ? p.y - Town.I.Height(p) : 0; }

        // ---------- choosing ----------
        // When nothing will do: the edge that comes nearest to it, to be marked as out of reach.
        public static Anchor refused; public static bool No => refused.on;
        static void Refuse(in Anchor c, float s, ref float least) { if (s < least) { least = s; refused = c; } }
        static readonly float[] fan = { 0, 9, -9, 18, -18, 28, -28 };
        // From above: the best edge in the direction one faces.
        public static bool Find(Vector3 pos, Vector3 dir, out Anchor best)
        {
            best = refused = default; float least = 1e9f, less = 1e9f;
            foreach (float a in fan) foreach (var c in Along(pos, Quaternion.Euler(0, a, 0) * dir)) { float s = Mathf.Abs(a) * .16f + c.length * .22f + (Above(c.land) < 2.2f ? 4 : 0); if (s < least && !c.far && Clear(pos, c)) { least = s; best = c; } else if (Mathf.Abs(a) < 12) Refuse(c, s, ref less); }
            return least < 1e9f;
        }
        // Over the shoulder: the edge nearest to the middle of the picture, or the one above the wall that is looked at.
        static readonly float[] narrow = { 0, 4, -4 };
        public static bool Find(Vector3 pos, Ray sight, out Anchor best)
        {
            best = refused = default; float least = 1e9f, less = 1e9f; var dir = Geo.Flat(sight.direction).normalized; bool wall = Physics.Raycast(sight, out var hit, 45, Layer.Solid, QueryTriggerInteraction.Ignore);
            foreach (float a in narrow) foreach (var c in Along(pos, Quaternion.Euler(0, a, 0) * dir))
            {
                float off = Vector3.Angle(sight.direction, c.at - sight.origin); if (wall && hit.collider == c.on) off = Mathf.Min(off, 5 + Mathf.Max(0, c.at.y - hit.point.y) * .6f); off += Mathf.Abs(a) * .3f;
                if (off > 15) continue; if (off < least && !c.far && Clear(pos, c)) { least = off; best = c; } else Refuse(c, off, ref less);
            }
            return least < 1e9f;
        }

        // Every edge in one direction, near to far.
        static readonly List<Anchor> found = new List<Anchor>(8);
        static List<Anchor> Along(Vector3 pos, Vector3 dir)
        {
            found.Clear(); const float step = .7f; float from = pos.y + 24, before = pos.y, own = Above(pos);
            for (float t = 1.4f; t < Range + 7; t += step)
            {
                var p = pos + dir * t; if (!Top(p, from, out var h)) { before = -99; continue; }
                float y = h.point.y, rise = y - pos.y, was = before; before = y;
                if (y - was < 1.2f) continue;                                         // the same surface goes on, or a step down
                if (rise > 17 || rise < -6 || Above(h.point) < 1.9f || rise < 1.3f && own < 2) continue;
                // where exactly the edge is
                float a = t - step, b = t; for (int i = 0; i < 5; i++) { float m = (a + b) / 2; if (Top(pos + dir * m, from, out var g) && g.point.y > was + 1.2f && g.point.y > y - 1.6f) { b = m; h = g; } else a = m; }
                var edge = h.point; bool ok = false; RaycastHit spot = default; for (float inward = .75f; inward < 2.6f && !ok; inward += .45f) ok = Top(edge + dir * inward, from, out spot) && Mathf.Abs(spot.point.y - edge.y) < 2.4f && Standable(spot);
                if (!ok) continue; float length = Vector3.Distance(pos + Vector3.up * 1.3f, edge); if (length < 1.5f) continue;
                found.Add(new Anchor { at = edge + Vector3.up * .06f, land = spot.point, dir = dir, on = h.collider, house = h.collider.GetComponent<House>(), length = length, far = length > Range });
            }
            return found;
        }

        // Nothing between, neither for the line nor for the body that follows it.
        public static string stoppedBy = "";                                          // the last thing that came between him and the roof
        public static bool Clear(Vector3 pos, in Anchor a)
        {
            var hand = pos + Vector3.up * 1.4f; var to = a.at + Vector3.up * .12f - a.dir * .1f - hand; float L = to.magnitude; if (Physics.Raycast(hand, to / L, out var h, L - .35f, Layer.Solid, QueryTriggerInteraction.Ignore)) return false;
            var way = Brink(a) - pos; L = way.magnitude; if (L < .1f) return true; return !Physics.CapsuleCast(pos + Vector3.up * .55f, pos + Vector3.up * 1.5f, .24f, way / L, out h, L, Layer.Solid, QueryTriggerInteraction.Ignore);
        }
        // Where the feet are when the line is wound in: just outside the edge and a little over it.
        public static Vector3 Brink(in Anchor a) { return a.at + Vector3.up * .3f - a.dir * .52f; }

        // ---------- on foot, up there ----------
        // The next roof across a gap or a drop: where one lands.
        public static bool Across(Vector3 pos, Vector3 dir, float most, out Vector3 land)
        {
            land = pos; bool gap = false;
            for (float t = .5f; t < most; t += .3f)
            {
                var p = pos + dir * t; if (Physics.Raycast(pos + Vector3.up * 1.1f, dir, t, Layer.Solid, QueryTriggerInteraction.Ignore)) return false;
                if (!Top(p, pos.y + 1.6f, out var h, 4.4f) || h.point.y < pos.y - 2.6f) { gap = true; continue; }
                if (!gap && h.point.y < pos.y - 1.2f) gap = true; if (!gap) continue;
                if (Above(h.point) > 1.9f && Top(p + dir * .45f, pos.y + 1.6f, out h, 4.4f) && Standable(h)) { land = h.point; return true; }
            }
            return false;
        }
        // A wall or a higher roof within reach of the hands.
        public static bool Climb(Vector3 pos, Vector3 dir, float highest, out Vector3 land)
        {
            land = pos; if (!Physics.SphereCast(pos + Vector3.up * .7f, .2f, dir, out var w, .8f, Layer.Solid, QueryTriggerInteraction.Ignore) || w.normal.y > .5f) return false;
            if (!Top(pos + dir * (w.distance + .75f), pos.y + highest + .3f, out var h, highest + .2f) || h.point.y - pos.y < .4f || !Standable(h)) return false;
            if (Physics.CheckCapsule(pos + Vector3.up * 1.2f, new Vector3(pos.x, h.point.y + 1.4f, pos.z), .22f, Layer.Solid, QueryTriggerInteraction.Ignore)) return false; land = h.point; return true;
        }
    }
}

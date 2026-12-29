#if !ZB_WEB
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ZB.Play;

namespace ZB
{
    // Walks the hero through the town with the same stick a player has, to prove that the way is free. Only from the test tools (WorldRemote).
    public static class WorldWalk
    {
        public static string said = "not walked"; public static string Said() => said; static bool busy; static readonly Feed feed = new Feed { alone = true, device = "gamepad" };
        // The cars with keys that this night laid out.
        public static string Cars() => $"{Car.all.Count} cars: " + string.Join(", ", Car.all.Where(c => c).Select(c => $"{c.name} {c.transform.position:0} heading {c.transform.eulerAngles.y:0}"));
        static Vector2 ToStick(Vector3 w) { var f = Cams.Forward; return new Vector2(w.x * f.z - w.z * f.x, w.x * f.x + w.z * f.z); }
        static void Alone() { GameDev.Quiet(); GameDev.God(true); feed.Clear(); Controls.feed = feed; }
        static void Sprint(bool on) => feed.Hold(Do.Sprint, on && Time.frameCount % 60 < 2);

        // Once round the road the vehicles will take, on foot; and a box of a car's size is pushed along ahead of the hero, to name whatever would stop one.
        public static string Loop(string street = "ceinture", float half = 1.1f) { if (busy) return "already walking"; if (!Hero.I) return "no hero"; busy = true; said = "walking"; Town.I.StartCoroutine(Round(street, half)); return "off"; }
        static IEnumerator Round(string street, float half)
        {
            Alone(); var way = SaintRoch.S.plan.streets[street].p.Select(q => On(q[0], q[1])).ToList(); if ((way[0] - way[^1]).sqrMagnitude > 1) way.Add(way[0]); Hero.I.Place(way[0]); yield return null;
            var stops = new List<string>(); var blocks = new Dictionary<string, Vector3>(); float t0 = Time.time, metres = 0; Vector3 last = Hero.I.Pos;
            for (int i = 1; i < way.Count; i++)
            {
                var a = way[i - 1]; var b = way[i]; var d = b - a; d.y = 0; float L = d.magnitude; d /= L; for (float s = 0; s < L; s += 1) { var c = On(a.x + d.x * s, a.z + d.z * s) + Vector3.up * 1.05f; foreach (var h in Physics.OverlapBox(c, new Vector3(half, .6f, .5f), Quaternion.LookRotation(d), Layer.Solid, QueryTriggerInteraction.Ignore)) if (h.gameObject.layer != Layer.Ground) blocks.TryAdd(h.name + " " + h.GetEntityId(), h.bounds.center); }
                float stuck = 0, dodge = 0, since = Time.time; while (Geo.FlatDistance(Hero.I.Pos, b) > 1.2f && Time.time - since < L)
                {
                    var p = Hero.I.Pos; float along = Mathf.Clamp(Vector3.Dot(p - a, d) + 5, 0, L); var to = a + d * along - p; to.y = 0; feed.move = ToStick(to.normalized); Sprint(true); feed.Hold(Do.Dodge, dodge > 0); dodge -= Time.deltaTime; metres += Geo.FlatDistance(last, p); if (Geo.FlatDistance(last, p) < .5f * Time.deltaTime) stuck += Time.deltaTime; else stuck = 0; last = p;
                    if (stuck > 1) { stops.Add($"held at {p:0.0}" + (Physics.SphereCast(p + Vector3.up * .9f, .3f, to.normalized, out var h, 2, Layer.Solid) ? " by " + h.collider.name : "")); dodge = .1f; stuck = 0; if (stops.Count > 12) break; }
                    yield return null;
                }
                if (Geo.FlatDistance(Hero.I.Pos, b) > 1.3f) { stops.Add($"never reached {b:0}"); Hero.I.Place(b); yield return null; }
            }
            feed.Clear(); Controls.feed = null; busy = false; said = $"{street}: {metres:0} m in {Time.time - t0:0} s, {stops.Count} stops {string.Join("; ", stops)} | in the way of something {half * 2:0.0} m wide: " + (blocks.Count == 0 ? "nothing" : string.Join(", ", blocks.Select(x => $"{x.Key.Split(' ')[0]} {x.Value:0}")));
        }
        static Vector3 On(float x, float z) { var p = new Vector3(x, 0, z); p.y = Town.I.Height(p); return p; }

        // Shoots the lower panes of a glass wall out and runs at the hole.
        public static string Through(float x, float z, float heading, bool shoot = true) { if (busy) return "already walking"; if (!Hero.I) return "no hero"; busy = true; said = "climbing"; Town.I.StartCoroutine(Hole(x, z, heading, shoot)); return "off"; }
        static IEnumerator Hole(float x, float z, float heading, bool shoot)
        {
            Alone(); var from = On(x, z); Hero.I.Place(from); var d = Quaternion.Euler(0, heading, 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, d); yield return new WaitForSeconds(.4f); from = Hero.I.Pos; int shots = 0;
            if (shoot) for (int k = 0; k < 3; k++) for (float y = .9f; y < 2.5f; y += .35f) for (float s = -.7f; s < .8f; s += .35f)
            {
                if (!Physics.Raycast(from + Vector3.up * y + side * s, d, out var h, 6, Layer.Solid, QueryTriggerInteraction.Ignore) || !h.collider.TryGetComponent<GlassSide>(out var g)) continue; g.Hurt(new Hit { amount = 30, force = 40, type = Dmg.Bullet, point = h.point, dir = d, normal = h.normal, weapon = "carbine" }); shots++; yield return null;
            }
            yield return new WaitForSeconds(.3f); float t = 0; bool vaulted = false; float top = from.y; var ahead = Physics.SphereCast(from + Vector3.up * .9f, .2f, d, out var w, 6, Layer.Solid) ? w.collider.name + " at " + w.distance.ToString("0.0") + " m" : "nothing";
            while (t < 4 && Vector3.Dot(Hero.I.Pos - from, d) < 6) { t += Time.deltaTime; feed.move = ToStick(d); Sprint(true); feed.Hold(Do.Dodge, t > 2.2f && t < 2.3f); vaulted |= Hero.I.Untouchable; top = Mathf.Max(top, Hero.I.Pos.y); yield return null; }
            feed.Clear(); Controls.feed = null; busy = false; said = $"through at ({x:0.0}, {z:0.0}) towards {heading:0}: {shots} hits on glass, breast height before the run {ahead}; went {Vector3.Dot(Hero.I.Pos - from, d):0.0} m in {t:0.0} s, {(vaulted ? "climbed" : "did not climb")}, highest {top - from.y:0.0} m, stands at {Hero.I.Pos:0.0}, roofed {Garden.Roofed(Hero.I.Pos)}";
        }
    }
}
#endif

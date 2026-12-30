using System.Collections.Generic;
using UnityEngine;

// What happens in the street besides the waves: a supply drop, a radio to hold, a marked enforcer, someone behind a shutter. One surprise a wave at most.
// Also keeps the marks that the compass, the map and the picture show.
namespace ZB
{
    // Something worth walking to. `main`: the thing being followed. `live`: it will not wait.
    public sealed class WayMark { public string icon, name; public Vector3 at; public bool main, live, person; public float left = -1; }
    public static class Marks
    {
        public static readonly List<WayMark> all = new List<WayMark>(); public static Vector3? way; public static string task = ""; public static int done, of;
    }
}

namespace ZB.Play
{
    public static class Street
    {
        public static readonly string[] Kinds = { "cache", "relay", "hunt", "rescue" };
        static string kind = "", last = ""; static float startIn = -1, left, held, holdFor, refreshIn, quietIn; static Vector3 spot; static GameObject thing, lamp; static Foe marked; static Civil guest; static bool taken; static readonly Dictionary<string, GameObject> fetches = new Dictionary<string, GameObject>(); static readonly object key = new object(); static Tell ring; static string nearFetch = "";
        public static string Now => kind;

        // ---------- waves ----------
        public static void WaveBegan(int w, bool boss) { Quests.Reach(w); End(); startIn = w >= 2 && !boss && Town.I.caches.Count > 3 ? Rng.Range(9f, 18f) : -1; }
        public static void WaveOver() { startIn = -1; if (kind == "hunt" || kind == "relay") End(); }
        public static void Clear() { End(); startIn = -1; foreach (var g in fetches.Values) if (g) Object.Destroy(g); fetches.Clear(); Marks.all.Clear(); Marks.task = ""; refreshIn = 0; Folk.Hide(); }

        public static string Force(string what) { End(); Start(what); return kind == "" ? "no place for it" : kind + " at " + spot; }
        static string Choose()
        {
            foreach (var k in Kinds) if (k != last && Quests.Wanted(k)) return k; foreach (var k in Kinds) if (Quests.Wanted(k)) return k; if (Rng.Chance(.25f)) return ""; string pick = Kinds[Rng.Range(0, Kinds.Length)]; return pick == last ? Kinds[Rng.Range(0, Kinds.Length)] : pick;
        }
        // Neither beside the hero nor at the other end of town, and a place one can walk to.
        static bool Place(float near, float far, out Vector3 at)
        {
            at = Vector3.zero; float best = 9999; foreach (var c in Town.I.caches) { float d = Geo.FlatDistance(c, Hero.I.Pos); if (d < near || d > far || Supplies.NearestCrate(c, out var box) && Geo.FlatDistance(box, c) < 4) continue; bool asked = false; foreach (var g in fetches.Values) asked |= g && Geo.FlatDistance(g.transform.position, c) < 4; if (asked) continue; float s = Mathf.Abs(d - (near + far) / 2) + Rng.Range(0f, 26f); if (s < best) { best = s; at = c; } } if (best > 9998) return false; if (Geo.Ground(at, out var p)) at = p; return true;
        }
        static void Start(string what)
        {
            if (what == "" || !Place(18, 62, out spot) && !Place(12, 95, out spot)) return; bool up = Launcher.Roofs && (what == "cache" || what == "relay") && Rng.Chance(.45f) && Launcher.Spot(spot, out var roof) && (spot = roof) == roof; kind = last = what; held = holdFor = 0; taken = false; left = what == "hunt" ? 999 : what == "rescue" ? 100 : 75;
            if (what == "cache") { thing = Supplies.Look("crate"); thing.transform.position = spot; lamp = Supplies.Beacon(spot, new Color(1, .25f, .15f), 8); for (int i = 0; i < 4; i++) { var by = spot + Geo.FromYaw(i * 90) * (up ? 8 : 5); if (up) by.y = Town.I.Height(by); Waves.Call(i % 3 == 2 ? "runner" : "walker", by); } }
            if (what == "relay") { thing = Supplies.Look("shock"); if (!thing) thing = Supplies.Look("crate"); thing.transform.position = spot; lamp = Supplies.Beacon(spot, new Color(.5f, .8f, 1), 8); ring = Tells.Mark(key, 4, new Color(.35f, .6f, .75f)); ring.at = spot; }
            if (what == "hunt") { string who = Run.wave < 5 ? "armored" : "brute"; marked = Horde.Spawn(who, spot, (1 + Run.wave * .085f) * Difficulty.Now.health * (who == "brute" ? 2.2f : 3)); if (!marked) { kind = ""; return; } Run.foesTotal++; marked.body.transform.localScale *= 1.12f; marked.marked = true; marked.Wake(); }
            if (what == "rescue") { guest = Civil.Make(spot); if (!guest) { kind = ""; return; } lamp = Supplies.Beacon(spot, new Color(1, .7f, .35f), 8); }
            Ev.Note("event." + what, "event." + what + (up ? ".up" : ".t")); Ev.Ui("alarm"); Refresh();
        }
        static void End() { kind = ""; if (thing) Object.Destroy(thing); if (lamp) Object.Destroy(lamp); if (guest) Object.Destroy(guest.gameObject); if (ring != null) ring.live = false; thing = lamp = null; guest = null; ring = null; if (marked) marked.marked = false; marked = null; Refresh(); }
        static void Won(int coins, int xp)
        {
            string k = kind; Progress.GainCoins(coins); Progress.GainXp(xp); Run.score += coins * 10; Progress.AddCount("did." + k, 1); Ev.Note("event." + k + ".won", "+" + coins + " coins||+" + coins + " pièces"); Ev.Ui("level"); Quests.Count(k); if (k == "rescue" && guest) { guest.Free(); guest = null; } End();
        }
        static void Lost() { Ev.Note("event.lost", "event." + kind + ".lost"); End(); }
        public static void Killed(Foe f) { Quests.Killed(f); if (kind == "hunt" && f == marked) { Supplies.Drop(f.Pos, null); marked = null; Won(45, 40); } }

        // ---------- each frame of play. Answers true while it owns the prompt ----------
        public static bool Tick(float dt)
        {
            var h = Hero.I; if (startIn > 0 && (startIn -= dt) <= 0 && Waves.Fighting && kind == "") Start(Choose()); Quarters.Look(h.Pos); if ((quietIn -= dt) <= 0) { quietIn = .5f; Quests.Look(); Fetches(); } if ((refreshIn -= dt) <= 0) Refresh();
            bool owns = false; if (kind != "" && kind != "hunt" && !(guest && guest.following) && (left -= dt) <= 0) { Lost(); return false; }
            float d = Geo.Near(h.Pos, spot); switch (kind)
            {
                case "cache": if (d < 2.2f) { owns = true; if (Hold(1.1f, dt, "prompt.crate")) { Ev.Pickup("crate", spot); Supplies.Drop(spot + Vector3.right * .8f, "ammo"); Supplies.Drop(spot - Vector3.right * .8f, "shield"); Won(60, 35); } } break;
                case "relay": if (d < 4.2f) { owns = true; float was = held; held += dt; Run.hint = "{none} event.relay.hold|" + Mathf.RoundToInt(Mathf.Clamp01(held / 14) * 100); if ((int)(was / 3) != (int)(held / 3)) { Horde.Hear(spot, 40); if (Horde.alive.Count < Horde.Most - 6 && Waves.Fighting) Waves.Call(Rng.Chance(.3f) ? "runner" : "walker", Waves.Gate(14, 40)); } if (ring != null) ring.radius = 4 - 3 * held / 14; if (held > 14) Won(55, 40); } else held = Mathf.Max(0, held - dt * .5f); break;
                case "hunt": if (marked && marked.Alive) spot = marked.Pos; else if (!marked) End(); break;
                case "rescue": if (!guest) { End(); break; } if (!guest.following) { if (d < 2.2f) { owns = true; if (Hold(.6f, dt, "event.rescue.hold")) { guest.following = true; if (lamp) Object.Destroy(lamp); Ev.Note("event.rescue.follow", "event.rescue.follow.t"); Refresh(); } } } else { guest.Tick(dt); spot = Home(); if (Geo.FlatDistance(guest.transform.position, spot) < 4.5f) Won(55, 45); } break;
            }
            return owns || Fetch(dt);
        }
        // Somebody else owns the prompt this frame: time goes on all the same.
        public static void Rest(float dt) { if ((refreshIn -= dt) <= 0) Refresh(); Quarters.Look(Hero.I.Pos); if (guest && guest.following) guest.Tick(dt); else if (kind != "" && kind != "hunt" && (left -= dt) <= 0) Lost(); }
        static bool Hold(float seconds, float dt, string words)
        {
            if (!Controls.Held(Do.Interact)) { holdFor = 0; Run.hint = "{use} " + words; return false; } if (holdFor == 0) Hero.I.body.Act("interact"); holdFor += dt; Run.hint = "{use} prompt.work|" + Mathf.RoundToInt(Mathf.Clamp01(holdFor / seconds) * 100); if (holdFor < seconds) return false; holdFor = 0; Run.hint = ""; return true;
        }
        // Where the rescued are taken: the doctor, or wherever the night began.
        static Vector3 Home() { return Folk.Where("lenoir", out var at) ? at : Town.I.start; }

        // ---------- things somebody left somewhere ----------
        public static Vector3 SpotOf(Quest q)
        {
            Vector3 at = Vector3.zero; if (q.street == null || !Quarters.Point(q.street, out at)) { float far = 0; foreach (var c in Town.I.caches) { float d = Geo.FlatDistance(c, Town.I.start); if (d > far) { far = d; at = c; } } } if (Nav.Sample(at, out var p, 8)) at = p; return at;
        }
        static void Fetches()
        {
            foreach (var q in Quests.All)
            {
                if (q.metric != "fetch") continue; bool want = Quests.Active(q) && !Quests.Done(q) && Quests.Local(q), has = fetches.TryGetValue(q.id, out var g) && g; if (want == has) continue;
                if (!want) { Object.Destroy(g); fetches.Remove(q.id); continue; } g = Supplies.Look(q.npc == "lenoir" ? "health" : "grenade"); g.transform.position = SpotOf(q); g.transform.localScale *= 1.25f; var l = Supplies.Beacon(g.transform.position, new Color(1, .8f, .5f), 4); l.transform.SetParent(g.transform, true); fetches[q.id] = g;
            }
        }
        static bool Fetch(float dt)
        {
            foreach (var p in fetches) if (p.Value && Geo.FlatDistance(p.Value.transform.position, Hero.I.Pos) < 2) { if (nearFetch != p.Key) { nearFetch = p.Key; holdFor = 0; } if (!Hold(.7f, dt, "prompt.take")) return true; Object.Destroy(p.Value); fetches.Remove(p.Key); Ev.Pickup("q." + p.Key, Hero.I.Pos); Quests.Count("fetch", 1, p.Key); return true; }
            nearFetch = ""; return false;
        }

        // ---------- marks ----------
        public static bool Where(string what, out Vector3 at, out string icon) { at = spot; icon = Icon(kind); return kind != "" && (what == null || what == kind); }
        static string Icon(string k) { return k == "cache" ? "crate" : k == "relay" ? "radio" : k == "hunt" ? "skull" : k == "rescue" ? "heart" : "target"; }
        public static void Refresh()
        {
            refreshIn = .3f; var l = Marks.all; l.Clear(); if (!Hero.I || !Town.I) { Marks.task = ""; return; }
            if (kind != "") l.Add(new WayMark { icon = Icon(kind), name = "event." + kind, at = guest && !guest.following ? guest.transform.position : spot, live = true, left = kind == "hunt" || guest && guest.following ? -1 : left });
            if (Match.extracting) l.Add(new WayMark { icon = "wheel", name = "map.exit", at = Match.exit, main = true });
            var q = Quests.Tracked; Marks.task = q == null ? "" : q.Name; if (q != null) { (Marks.done, Marks.of) = Quests.Progressed(q); if (!Match.extracting && Quests.Where(q, out var at, out var icon)) { bool same = l.Exists(m => Geo.FlatDistance(m.at, at) < 3); if (!same) l.Add(new WayMark { icon = icon, name = q.Name, at = at, main = Marks.way == null }); } }
            if (Marks.way is Vector3 w) { if (Geo.FlatDistance(w, Hero.I.Pos) < 4) Marks.way = null; else l.Add(new WayMark { icon = "arrow", name = "map.way", at = w, main = true }); }
            if (Folk.Out) foreach (var id in Folk.Ids) if (Folk.Where(id, out var p) && !l.Exists(m => Geo.FlatDistance(m.at, p) < 3)) l.Add(new WayMark { icon = Folk.icons[id], name = "folk." + id, at = p, person = true });
        }
    }

    // Someone who waited behind a shutter. Follows the hero home; the infected are after louder things.
    public sealed class Civil : MonoBehaviour
    {
        public bool following; Body body; float yaw, pathIn, leaveIn = -1; Vector3 corner; UnityEngine.AI.NavMeshPath path; static readonly string[] looks = { "dress", "postman", "farmer", "priest", "gendarme" };
        public static Civil Make(Vector3 at)
        {
            var b = Folk.Living(looks[Rng.Range(0, looks.Length)], ""); if (!b) return null; foreach (var c in b.GetComponentsInChildren<Collider>(true)) c.enabled = false; b.transform.position = at; b.name = "someone"; var v = b.gameObject.AddComponent<Civil>(); v.body = b; v.corner = at; v.path = new UnityEngine.AI.NavMeshPath(); b.Drive(Vector3.zero, Vector3.forward, at + Vector3.forward * 5, 0); return v;
        }
        public void Tick(float dt) { Walk(dt, Hero.I.Pos, 2.2f); }
        void Walk(float dt, Vector3 to, float stop)
        {
            if (dt <= 0) return; if ((pathIn -= dt) <= 0) { pathIn = .35f; corner = to; var f = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = Nav.TypeFor(.34f), areaMask = -1 }; if (Nav.Sample(transform.position, out var a, 4) && Nav.Sample(to, out var b, 6) && UnityEngine.AI.NavMesh.CalculatePath(a, b, f, path) && path.corners.Length > 1) corner = path.corners[1]; }
            float far = Geo.FlatDistance(transform.position, to); var dir = Geo.FlatDir(transform.position, corner, transform.forward); float speed = far < stop ? 0 : Mathf.Min(6.2f, 2.5f + far * .5f); var v = dir * speed; var p = transform.position + v * dt; if (Nav.Sample(p, out var on, 1.2f)) p = on; if (Geo.Ground(p, out var g, 1, 2)) p.y = g.y; if (far > 34) { if (Nav.Sample(Hero.I.Pos - Hero.I.facing * 6, out var near, 4)) p = near; }     // lost somewhere: catches up out of sight
            transform.position = p; var face = speed > 0 ? dir : Geo.FlatDir(p, to, dir); body.Drive(v, face, p + face * 6 + Vector3.up * 1.4f, 0);
        }
        // Safe: a last look, then through the door.
        public void Free() { following = false; leaveIn = 3; }
        void Update() { using var part_ = GameDev.Within("street"); if (leaveIn < 0 || Time.deltaTime <= 0) return; if ((leaveIn -= Time.deltaTime) <= 0) { Destroy(gameObject); return; } if (Hero.I) body.Drive(Vector3.zero, Geo.FlatDir(transform.position, Hero.I.Pos, transform.forward), Hero.I.Chest, 0); }
    }
}

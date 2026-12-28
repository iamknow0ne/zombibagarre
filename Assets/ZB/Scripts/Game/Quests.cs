using System.Collections.Generic;
using UnityEngine;

// Contracts and the survivors' own stories, adapted from the old game's quests (RPG.js, SurvivorStories.js) to the streets of whatever town stands.
// Words: "q.<id>" and "q.<id>.t", for chapters also "q.<id>.end". Progress is kept in the profile, so a contract lasts longer than a night.
namespace ZB.Play
{
    public sealed class Quest
    {
        public string id, npc, metric, gear, relic, requires, hero, recruits, street, town; public int target = 1, coins, xp; public bool late;   // late: offered and counted from the fifth wave on
        public string Name => "q." + id; public string Text => "q." + id + ".t";
    }

    public static class Quests
    {
        public const int LateWave = 5;
        public static readonly List<Quest> All = new List<Quest>();
        static Quest Add(string npc, string id, string metric, int target, int coins, int xp, string gear = null, string requires = null, bool late = false, string street = null, string relic = null) { var q = new Quest { npc = npc, id = id, metric = metric, target = target, coins = coins, xp = xp, gear = gear, requires = requires, late = late, street = street, relic = relic }; All.Add(q); return q; }
        static void Chapter(string hero, string id, string npc, string metric, int target, int coins, int xp, string recruits = null, string street = null) { var q = Add(npc, id, metric, target, coins, xp, null, null, false, street); q.hero = hero; q.recruits = recruits; }

        static Quests()
        {
            Chapter("rook", "scout-contacts", "lenoir", "contacts", 3, 60, 100); Chapter("rook", "scout-districts", "nocturne", "quarters", 4, 80, 120); Chapter("rook", "scout-signal", "lenoir", "relay", 1, 100, 160, "saint");
            Chapter("saint", "medic-cases", "lenoir", "crates", 2, 70, 120); Chapter("saint", "medic-runners", "lenoir", "runner", 12, 90, 160); Chapter("saint", "medic-watch", "mara", "wave", 6, 120, 200, "torque");
            Chapter("torque", "biker-tools", "mara", "fetch", 1, 80, 140, null, "tanneurs"); Chapter("torque", "biker-convoy", "mara", "cache", 1, 100, 180); Chapter("torque", "biker-blockade", "nocturne", "heavy", 6, 130, 220, "vesper");
            Chapter("vesper", "ronin-enforcer", "nocturne", "hunt", 1, 100, 180); Chapter("vesper", "ronin-confessor", "nocturne", "boss", 1, 150, 250); Chapter("vesper", "ronin-covenant", "nocturne", "rescue", 2, 200, 320);

            Add("lenoir", "mercy", "kills", 20, 120, 160, "scout-legs-1"); Add("lenoir", "lamp", "rescue", 1, 110, 150); Add("lenoir", "medicine", "fetch", 1, 140, 200, null, "mercy", false, "gare"); Add("lenoir", "runner", "deliver", 1, 60, 90, null, "mercy", false, "mara");
            Add("lenoir", "hunters", "runner", 12, 120, 170, "scout-head-1", "mercy"); Add("lenoir", "nightshift", "wave", 6, 160, 220, "scout-legs-2", "hunters"); Add("lenoir", "night-hunt", "kills", 18, 170, 240, null, null, true); Add("lenoir", "watch", "events", 3, 240, 300, null, "lamp", false, null, "void");
            Add("mara", "salvage", "crates", 2, 90, 140, "warden-chest-1"); Add("mara", "tools", "fetch", 1, 80, 120, "warden-head-0", null, false, "moulin"); Add("mara", "convoy", "cache", 1, 120, 170, "warden-head-1", "salvage"); Add("mara", "enforcer", "hunt", 1, 140, 190, "reaper-head-1", "convoy");
            Add("mara", "armoured", "heavy", 6, 180, 240, "warden-legs-2", "enforcer"); Add("mara", "wardrobe", "outfit", 3, 70, 110); Add("mara", "night-courier", "deliver", 1, 130, 200, null, null, true, "lenoir");
            Add("nocturne", "signal", "relay", 1, 110, 160); Add("nocturne", "atlas", "quarters", 4, 120, 180); Add("nocturne", "survey", "quarters", 9, 200, 280, "scout-chest-2", "atlas"); Add("nocturne", "bell", "boss", 1, 260, 320, null, "signal", false, null, "ash");
            Add("nocturne", "night-atlas", "latequarters", 3, 190, 280, null, null, true); Add("nocturne", "covenant", "boss", 2, 400, 460, "reaper-chest-3", "bell", false, null, "storm");

            foreach (var q in All) if (q.metric == "fetch") q.town = "saint-roch";      // these name its streets
            Add("mara", "port-engine", "fetch", 1, 170, 230, "warden-legs-3", null, false, "hangars").town = "port-des-cendres"; Add("lenoir", "port-spit", "spitter", 10, 180, 240, "scout-legs-3").town = "port-des-cendres"; Add("lenoir", "port-lamp", "rescue", 2, 190, 250, null, "port-spit").town = "port-des-cendres"; Add("nocturne", "port-dredger", "boss:dredger", 1, 320, 380, "reaper-legs-3").town = "port-des-cendres";
        }
        // Can anything be done about it in the town that stands?
        public static bool Local(Quest q) { return q.town == null || Town.I && Town.I.id == q.town; }
        public static Quest Get(string id) { foreach (var q in All) if (q.id == id) return q; return null; }

        // ---------- where each stands ----------
        static Profile P => Progress.P;
        public static bool Accepted(string id) { return P.accepted.Contains(id); }
        public static bool Claimed(string id) { return P.claimed.Contains(id); }
        public static Quest ChapterOf(string hero) { foreach (var q in All) if (q.hero == hero && !Claimed(q.id)) return q; return null; }
        public static bool Offered(Quest q)
        {
            if (Claimed(q.id) || Accepted(q.id)) return false; if (q.hero != null) return ChapterOf(Run.hero) == q; return (q.requires == null || Claimed(q.requires)) && Local(q) && (!q.late || Run.wave >= LateWave);
        }
        public static (int done, int of) Progressed(Quest q)
        {
            int n = 0; switch (q.metric)
            {
                case "contacts": foreach (var f in Folk.Ids) if (Progress.Saw(f)) n++; break; case "quarters": n = Quarters.Seen; break; case "outfit": n = Gear.Outfit; break;
                case "events": foreach (var e in Street.Kinds) if (Progress.CountOf("did." + e) > 0) n++; break; default: n = Progress.CountOf(q.id); break;
            }
            return (Mathf.Min(n, q.target), q.target);
        }
        public static bool Done(Quest q) { var (n, of) = Progressed(q); return n >= of; }
        public static bool Ready(Quest q) { return Accepted(q.id) && !Claimed(q.id) && Done(q); }
        public static bool Active(Quest q) { return Accepted(q.id) && !Claimed(q.id) && (q.hero == null || q.hero == Run.hero); }
        public static bool Wanted(string metric) { foreach (var q in All) if (Active(q) && q.metric == metric && !Done(q)) return true; return false; }
        public static Quest Tracked { get { var q = Get(P.tracked); if (q != null && Active(q) && Local(q)) return q; foreach (var o in All) if (Active(o) && Local(o)) return o; return null; } }

        // ---------- what the player does about them ----------
        public static void Accept(Quest q) { if (!Offered(q)) return; P.accepted.Add(q.id); P.tracked = q.id; Progress.Save(true); if (q.metric == "wave") Reach(Run.wave); Street.Refresh(); }
        public static void Track(string id) { P.tracked = id; Marks.way = null; Progress.Save(); Street.Refresh(); }
        public static bool Claim(Quest q)
        {
            if (!Ready(q)) return false; P.claimed.Add(q.id); P.accepted.Remove(q.id); if (P.tracked == q.id) P.tracked = ""; Progress.GainCoins(q.coins); if (q.gear != null) Gear.Give(q.gear); if (q.relic != null) Gear.GiveRelic(q.relic); Progress.GainXp(q.xp);
            if (q.recruits != null) { if (!P.recruits.Contains(q.recruits)) P.recruits.Add(q.recruits); Ev.Note("quest.recruit", "meet." + q.recruits); }
            if (q.hero != null) Story(); Progress.Save(true); Progress.Changed(); Street.Refresh(); return true;
        }
        // The chapter of whoever is out tonight is always in their pocket.
        public static void Story() { var q = ChapterOf(Run.hero); if (q == null || Accepted(q.id)) return; P.accepted.Add(q.id); if (Get(P.tracked) == null || !Active(Get(P.tracked))) P.tracked = q.id; }

        // ---------- what happens in the street ----------
        public static void Count(string metric, int n = 1, string only = null)
        {
            foreach (var q in All)
            {
                if (q.metric != metric || !Active(q) || !Local(q) || only != null && q.id != only || q.late && Run.wave < LateWave) continue; if (Done(q)) continue; Progress.AddCount(q.id, n); Tell(q);
            }
        }
        public static void Reach(int wave) { foreach (var q in All) if (q.metric == "wave" && Active(q) && !Done(q)) { Progress.SetCount(q.id, Mathf.Max(Progress.CountOf(q.id), wave)); if (Done(q)) Tell(q); } }
        public static void Tell(Quest q) { if (Done(q)) { Ev.Note("quest.ready", "quest.back." + q.npc); Street.Refresh(); } }
        // Quarters, outfit and acquaintances are not counted but looked up: say so once when they are complete.
        static readonly HashSet<string> told = new HashSet<string>();
        public static void Look() { foreach (var q in All) if ((q.metric == "contacts" || q.metric == "quarters" || q.metric == "outfit" || q.metric == "events") && Active(q)) { if (Done(q)) { if (told.Add(q.id)) Tell(q); } else told.Remove(q.id); } }
        public static void Killed(Foe f)
        {
            Count("kills"); if (f.kind.id == "runner") Count("runner"); if (f.kind.id == "brute" || f.kind.id == "armored") Count("heavy"); if (f.kind.id == "spitter") Count("spitter"); if (f.kind.boss) { Count("boss"); Count("boss:" + f.kind.id); }
        }

        // ---------- where to go for it ----------
        public static bool Where(Quest q, out Vector3 at, out string icon)
        {
            at = Vector3.zero; icon = "target"; if (q == null || !Town.I) return false; if (Done(q)) { icon = "check"; return Folk.Where(q.npc, out at); } if (!Local(q)) return false;
            switch (q.metric)
            {
                case "contacts": foreach (var f in Folk.Ids) if (!Progress.Saw(f) && Folk.Where(f, out at)) return true; return false;
                case "deliver": return Folk.Where(q.street, out at); case "fetch": icon = "pack"; at = Street.SpotOf(q); return at != Vector3.zero;
                case "quarters": case "latequarters": return Quarters.Nearest(Hero.I ? Hero.I.Pos : Town.I.start, q, out at); case "crates": icon = "crate"; return Supplies.NearestCrate(Hero.I ? Hero.I.Pos : Town.I.start, out at);
                case "relay": case "cache": case "hunt": case "rescue": case "events": return Street.Where(q.metric == "events" ? null : q.metric, out at, out icon); default: return false;
            }
        }
        public static void Clean(Profile p)
        {
            p.accepted ??= new List<string>(); p.claimed ??= new List<string>(); p.counts ??= new List<Pair>(); p.recruits ??= new List<string>(); p.accepted.RemoveAll(i => Get(i) == null || p.claimed.Contains(i)); p.claimed.RemoveAll(i => Get(i) == null);
        }
    }

    // ---------- the quarters of a town are its streets ----------
    public static class Quarters
    {
        public struct Street_ { public string id; public Vector2[] p; public float w; }
        public static readonly List<Street_> all = new List<Street_>(); static string town;
        public static System.Func<List<Street_>> Read = () => null;                   // the town's own streets, or nothing
        public static void Begin() { all.Clear(); town = Town.I ? Town.I.id : ""; var l = Read(); if (l != null) all.AddRange(l); }
        static string Key(string id) { return town + "/" + id; }
        public static bool Known(string id) { return Progress.Saw(Key(id)); }
        public static int Seen { get { int n = 0; foreach (var s in Progress.P.seen) if (s.IndexOf('/') > 0 && !s.StartsWith("late/")) n++; return n; } }
        public static Vector2 Middle(Street_ s) { float all = 0; for (int i = 0; i + 1 < s.p.Length; i++) all += (s.p[i + 1] - s.p[i]).magnitude; float t = all / 2; for (int i = 0; i + 1 < s.p.Length; i++) { float d = (s.p[i + 1] - s.p[i]).magnitude; if (t <= d) return Vector2.Lerp(s.p[i], s.p[i + 1], t / Mathf.Max(.01f, d)); t -= d; } return s.p[0]; }
        static float Far(Street_ s, Vector2 q) { float best = 999; for (int i = 0; i + 1 < s.p.Length; i++) { var d = s.p[i + 1] - s.p[i]; float t = Mathf.Clamp01(Vector2.Dot(q - s.p[i], d) / Mathf.Max(.01f, d.sqrMagnitude)); best = Mathf.Min(best, (s.p[i] + d * t - q).magnitude); } return best; }
        // A street counts once its heart has been reached, not when its corner is brushed.
        public static void Look(Vector3 hero)
        {
            var q = new Vector2(hero.x, hero.z); foreach (var s in all)
            {
                bool late = Run.wave >= Quests.LateWave && !Progress.Saw("late/" + s.id); if (Known(s.id) && !late || (Middle(s) - q).magnitude > 24 || Far(s, q) > s.w + 1.5f) continue;
                if (!Known(s.id)) { Progress.See(Key(s.id)); Ev.Note("rue." + s.id, "quest.quarter"); } if (late && Quests.Wanted("latequarters")) { Progress.See("late/" + s.id); Quests.Count("latequarters"); } Street.Refresh();
            }
        }
        public static bool Nearest(Vector3 from, Quest quest, out Vector3 at)
        {
            at = from; float best = 9999; bool late = quest.metric == "latequarters"; foreach (var s in all) { if (late ? Progress.Saw("late/" + s.id) : Known(s.id)) continue; var m = Middle(s); float d = (m - new Vector2(from.x, from.z)).magnitude; if (d < best) { best = d; at = new Vector3(m.x, 0, m.y); } } if (best > 9998) return false; at.y = Town.I.Height(at); return true;
        }
        public static bool Point(string id, out Vector3 at) { at = Vector3.zero; foreach (var s in all) if (s.id == id) { var m = Middle(s); at = new Vector3(m.x, 0, m.y); at.y = Town.I.Height(at); return true; } return false; }
    }
}

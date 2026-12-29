using System;
using System.Collections.Generic;
using UnityEngine;

// The three who stayed: Mara the armourer, Dr Lenoir the medic, Nocturne the relic dealer. They come out when the street is clear.
// The town says where their counters are (Town.fronts); the interface asks here what they say, sell and want done.
namespace ZB.Play
{
    // One line on a counter. `take` answers true when it went through.
    public sealed class Offer { public string icon = "book", gun, title, note = "", text = "", act = "talk.buy"; public int price; public bool can = true, done, hot; public Func<bool> take; public object[] args; }

    public static class Folk
    {
        public static readonly string[] Ids = { "mara", "lenoir", "nocturne" };
        static readonly Dictionary<string, string> looks = new Dictionary<string, string> { ["mara"] = "waiter", ["lenoir"] = "granny", ["nocturne"] = "hoodie" }; public static readonly Dictionary<string, string> icons = new Dictionary<string, string> { ["mara"] = "wrench", ["lenoir"] = "medical", ["nocturne"] = "crystal" };
        static readonly Dictionary<string, Body> bodies = new Dictionary<string, Body>(); static readonly Dictionary<string, string> lines = new Dictionary<string, string>();
        public static string near = ""; static int filed, rumours, envelopes, tonics; static float awayFor; static bool asked;
        // A townsperson in the flesh. The cast paints the skin (see Join).
        public static Action<Body, string> Paint = delegate { };
        public static Body Living(string look, string who) { var b = Make.Hero(look); if (b) Paint(b, who); return b; }
        public static string LookOf(string id) { return looks[id]; }

        // ---------- in the street ----------
        public static bool Where(string id, out Vector3 at) { at = Vector3.zero; if (!Town.I || id == null || !Town.I.fronts.TryGetValue(id, out var f)) return false; at = f.at; return true; }
        public static bool Any => Town.I && Town.I.fronts.Count > 0;
        // Bodies are made once, while the town loads; afterwards they only step out and in.
        public static System.Collections.IEnumerator Arrive()
        {
            Quarters.Begin(); foreach (var b in bodies.Values) if (b) UnityEngine.Object.Destroy(b.gameObject); bodies.Clear();
            foreach (var id in Ids) { if (!Where(id, out var at)) continue; Body b = null; try { b = Living(looks[id], id); } catch (Exception e) { Debug.LogException(e); } yield return null; if (!b) continue; b.transform.SetPositionAndRotation(at, Quaternion.Euler(0, Town.I.fronts[id].yaw, 0)); foreach (var c in b.GetComponentsInChildren<Collider>(true)) c.enabled = false; b.name = id; bodies[id] = b; b.gameObject.SetActive(false); yield return null; }
        }
        public static void Leave() { foreach (var b in bodies.Values) if (b) UnityEngine.Object.Destroy(b.gameObject); bodies.Clear(); }
        public static void Begin() { filed = rumours = envelopes = tonics = 0; lines.Clear(); near = ""; Quests.Story(); Marks.way = null; Show(false); }
        public static float Tonic => tonics * 25;
        public static bool Out => Run.lull > 0 && Run.wave > 0;                       // the street is clear
        static void Show(bool on) { foreach (var b in bodies.Values) if (b && b.gameObject.activeSelf != on) b.gameObject.SetActive(on); }
        public static void Hide() { near = ""; Show(false); }

        // Answers true while someone is within reach and owns the prompt.
        public static bool Tick(float dt)
        {
            bool open = Out; awayFor = open ? 0 : awayFor + dt; if (open) Show(true); else if (awayFor > .2f) foreach (var b in bodies.Values) if (b && b.gameObject.activeSelf && (awayFor > 5 || !Waves.Seen(b.transform.position))) b.gameObject.SetActive(false);
            near = ""; var h = Hero.I; float best = 2.7f; foreach (var id in Ids) if (Where(id, out var at)) { float d = Geo.Near(at, h.Pos); if (d < best) { best = d; near = id; } }
            foreach (var p in bodies) { var b = p.Value; if (!b || !b.gameObject.activeSelf) continue; bool close = Geo.FlatDistance(b.transform.position, h.Pos) < 7; var face = close ? Geo.FlatDir(b.transform.position, h.Pos, Vector3.forward) : Geo.FromYaw(Town.I.fronts[p.Key].yaw); b.Drive(Vector3.zero, face, close ? h.Chest + Vector3.up * .3f : b.transform.position + face * 6 + Vector3.up * 1.5f, 0); }
            if (near == "") { asked = false; return false; } if (!open) { Run.hint = "{none} folk.shut"; return true; }
            Run.hint = "{use} talk." + near; bool held = Controls.Held(Do.Interact); if (held && !asked) { asked = true; Meet(near); Game.I.OpenPage(near); } else if (!held) asked = false; return true;
        }
        public static void Meet(string id)
        {
            if (Progress.See(id)) { lines[id] = id + ".hello"; Quests.Look(); } else lines[id] = Say(id); foreach (var q in Quests.All) if (q.metric == "deliver" && q.street == id && Quests.Active(q) && !Quests.Done(q)) { Quests.Count("deliver", 1, q.id); lines[id] = "q." + q.id + ".given"; }
        }
        static string Say(string id)
        {
            foreach (var q in Quests.All) if (q.npc == id && Quests.Ready(q)) return id + ".ready"; if (Run.wave == 4 || Run.wave == 8) return id + ".bell"; if (Run.health < Run.healthMax * .35f) return id + ".hurt"; return id + "." + (1 + (Run.wave * 7 + Progress.P.runs) % 4);
        }
        public static string Line(string id) { return lines.TryGetValue(id, out var s) ? s : id + ".1"; }

        // ---------- the counter ----------
        static int Fair(float price) { return Mathf.RoundToInt(price / 5) * 5; }
        static bool Pay(int price) { if (Progress.P.coins < price) { Ev.Ui("deny"); return false; } Progress.GainCoins(-price); Progress.Save(true); Ev.Ui("buy"); return true; }
        static Offer Sell(string icon, string title, int price, Func<bool> what, bool can = true, params object[] args) { return new Offer { icon = icon, title = title, text = title + ".t", price = price, can = can, args = args, take = () => can && Pay(price) && what() }; }

        public static List<Offer> Wares(string id)
        {
            var l = new List<Offer>(); var h = Hero.I; if (!h) return l;
            if (id == "mara")
            {
                var gun = h.hands[0].def; float m = h.mastery[gun.index]; l.Add(Sell("rounds", "ware.ammo", 20, () => { h.RefillAll(); h.grenades += 2; return true; })); l.Add(Sell("plates", "ware.plates", 30, () => { h.armour = Mathf.Min(120, h.armour + 60); return true; }, h.armour < 119));
                var f = Sell("wrench", "ware.file", 60 + 45 * filed, () => { filed++; h.Learn(gun.id, 650); return true; }, m < Arsenal.MasterySteps[3]); f.gun = gun.id; l.Add(f); if (Rooftops.on && !Launcher.Owned) l.Insert(0, Sell("hook", "ware.hook", 45, () => { Launcher.Give(); return true; })); Cloth(l, "warden");
            }
            else if (id == "lenoir")
            {
                l.Add(Sell("medical", "ware.dress", 25, () => { h.health = h.stats.maxHealth; return true; }, h.health < h.stats.maxHealth - .5f)); l.Add(Sell("heart", "ware.tonic", 80 + 60 * tonics, () => { tonics++; h.Rebuild(); h.Heal(25); return true; }, tonics < 3)); Cloth(l, "scout");
            }
            else
            {
                l.Add(Sell("reload", "ware.rumour", 40 + 20 * rumours, () => { rumours++; Match.rerolls++; return true; }, Match.rerolls < 6)); l.Add(Sell("book", "ware.envelope", 120 + 70 * envelopes, Envelope)); Cloth(l, "reaper");
                foreach (var r in Gear.Relics) { var it = r; bool has = Gear.HasRelic(r.id); var o = Sell(r.icon, "relic." + r.id, r.price, () => { Gear.GiveRelic(it.id); return true; }, !has && Progress.Level >= r.level); o.gun = r.weapon; o.done = has; o.note = has ? "talk.owned" : Progress.Level < r.level ? "talk.level" : ""; o.args = new object[] { r.level }; l.Add(o); }
            }
            return l;
        }
        // An upgrade nobody chose: one of the cards this hero could be offered now.
        static bool Envelope()
        {
            var kept = new List<Card>(Run.offer); Cards.Roll(Mathf.Max(3, Run.wave), Hero.I.Equipped, Hero.I.stats, w => Hero.I.mastery[Arsenal.Get(w).index]); var c = Run.offer.Count > 0 ? Run.offer[Rng.Range(0, Run.offer.Count)] : null; Run.offer.Clear(); Run.offer.AddRange(kept); if (c == null) return false; envelopes++; Match.Give(c.id); lastCard = c; return true;
        }
        public static Card lastCard;
        static void Cloth(List<Offer> l, string family)
        {
            foreach (var slot in Gear.Slots)
            {
                var g = Gear.Next(family, slot); if (g == null) continue; bool open = Progress.Level >= g.level; var o = Sell(GearIcon(slot), "gear." + family + "." + slot, g.price, () => { Gear.Give(g.id); return true; }, open); o.text = GearText(g); o.note = open ? "rar." + g.tier : "talk.level"; o.args = new object[] { g.level }; l.Add(o);
            }
        }
        public static string GearIcon(string slot) { return slot == "head" ? "skull" : slot == "chest" ? "shield" : "boot"; }
        // "+12 health  +3% resistance": numbers are the game's, words the table's.
        public static string GearText(GearPiece g)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture; string e = "", f = ""; void Add(string en, string fr) { e += (e == "" ? "" : "\n") + en; f += (f == "" ? "" : "\n") + fr; } string N(float v, string how) { return (v > 0 ? "+" : "−") + Mathf.Abs(v).ToString(how, inv); }
            if (g.health > 0) Add(N(g.health, "0") + " health", N(g.health, "0") + " de santé"); if (g.resistance > 0) Add(N(g.resistance * 100, "0.#") + "% damage resistance", N(g.resistance * 100, "0.#").Replace('.', ',') + " % de résistance"); if (g.damage > 0) Add(N(g.damage * 100, "0.#") + "% weapon damage", N(g.damage * 100, "0.#").Replace('.', ',') + " % de dégâts"); if (g.speed != 0) Add(N(g.speed, "0.00") + " m/s", N(g.speed, "0.00").Replace('.', ',') + " m/s"); return e + "||" + f;
        }

        // ---------- what they want done ----------
        public static List<Offer> Jobs(string id)
        {
            var l = new List<Offer>(); void Row(Quest q, bool ready, bool active)
            {
                var (n, of) = Quests.Progressed(q); var o = new Offer { icon = ready ? "check" : active ? "clock" : "book", title = q.Name, text = q.Text, note = ready ? "quest.done" : active ? "quest.count" : q.late ? "quest.late" : q.hero != null ? "quest.story" : "quest.new", hot = ready, price = 0, args = new object[] { n, of }, act = ready ? "quest.claim" : active ? "quest.follow" : "quest.accept", done = active && !ready && Quests.Tracked == q };
                o.take = () => { if (ready) { bool ok = Quests.Claim(q); if (ok) { Ev.Ui("level"); lines[id] = q.hero != null ? "q." + q.id + ".end" : id + ".thanks"; } return ok; } if (active) Quests.Track(q.id); else Quests.Accept(q); Ev.Ui("click"); return true; }; l.Add(o);
            }
            foreach (var q in Quests.All) if (q.npc == id && Quests.Ready(q)) Row(q, true, true); foreach (var q in Quests.All) if (q.npc == id && Quests.Active(q) && !Quests.Done(q)) Row(q, false, true); foreach (var q in Quests.All) if (q.npc == id && Quests.Offered(q)) Row(q, false, false); return l;
        }
        // What a contract pays, for the slip beside it.
        public static Quest Of(Offer o) { return Quests.Get(o.title.StartsWith("q.") ? o.title.Substring(2) : ""); }
    }
}

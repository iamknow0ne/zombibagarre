using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using ZB.Play;

// Paper that is handed over in the street: the counter of someone who stayed, what the hero wears, the plan of the town.
namespace ZB.Ui
{
    // A page opened from the fight closes back into it; the same page opened from a menu goes back there.
    public abstract class StreetPage : Page
    {
        float openedAt; protected bool Young => Time.unscaledTime - openedAt < .25f;
        protected override void Build(VisualElement top) { openedAt = Time.unscaledTime; Fill(top); }
        protected abstract void Fill(VisualElement top);
        public override void Back() { if (Run.phase == "page") { Ev.Ui("back"); Cmd.Resume(); } else UiRoot.I.Pop(); }
        public static Page Of(string page) { return page == "map" ? new MapPage() : page == "outfit" ? new OutfitPage() : (Page)new PersonPage(page); }
    }

    // A list with tabs, somebody's card on the left, and a slip that says what the chosen line is about.
    public abstract class CounterPage : StreetPage
    {
        VisualElement list, slip, act, first, pic, mast; Label title, text, price, actText, coins, words; Offer shown; protected int tab; int lastRow; readonly List<VisualElement> rows = new List<VisualElement>(); List<Offer> offers;
        protected override VisualElement FirstChoice => first;
        protected abstract string Plate { get; } protected abstract string[] Tabs { get; } protected abstract List<Offer> Offers(int tab); protected abstract void Card(VisualElement card); protected virtual string Words => ""; protected virtual string Empty => "talk.nothing";

        protected override void Fill(VisualElement top)
        {
            var r = Parts.Head(top, Plate); if (Tabs.Length > 1) { var tabs = Kit.Div(r, "tabs"); if (Nav.Device != "touch") Kit.Key(tabs, "prev"); for (int i = 0; i < Tabs.Length; i++) { int to = i; var t = Kit.Div(tabs, "tab" + (i == tab ? " now" : "")); Kit.Text(t, Txt.T(Tabs[i]), "tab-text"); t.pickingMode = PickingMode.Position; t.RegisterCallback<ClickEvent>(_ => Go(to)); } if (Nav.Device != "touch") Kit.Key(tabs, "next"); }
            var purse = Kit.Div(r, "purse"); Kit.Icon(purse, "coins", "purse-icon"); coins = Kit.Text(purse, "", "purse-text");
            var main = Kit.Div(top, "split counter"); var card = Kit.Div(main, "file"); Card(card); var mid = Kit.Pic(main, "Art/board", "tray wares"); words = Kit.Text(mid, "", "wares-words"); list = Kit.Scroll(mid, "wares-scroll");
            slip = Kit.Pic(main, "Art/slip", "skillslip wareslip"); var h = Kit.Div(slip, "skill-head"); pic = Kit.Div(h, "icon skill-icon"); title = Kit.Text(h, "", "skill-name"); text = Kit.Text(slip, "", "skill-text"); price = Kit.Text(slip, "", "skill-state"); act = Parts.InkButton(slip, "", Take); actText = act.Q<Label>(); act.RemoveFromClassList("can"); act.AddToClassList("learn"); Parts.Foot(top); Deal(false);
        }
        void Deal(bool stay)
        {
            offers = Offers(tab); list.Clear(); rows.Clear(); first = null; coins.Say(Txt.Number(Progress.P.coins)); string w = Words; words.Say(w); words.Seen(w != "");
            for (int i = 0; i < offers.Count; i++)
            {
                var o = offers[i]; int n = i; var e = Kit.Div(list, "crate ware" + (o.can ? "" : " locked") + (o.done ? " worn" : "")); Kit.Pic(e, "Art/swipe_row", "swipe"); if (o.gun != null) Kit.Gun(e, o.gun, "ware-gun"); else Kit.Icon(e, o.icon, "ware-icon"); var t = Kit.Div(e, "crate-words"); Kit.Text(t, Name(o), "crate-name"); if (o.note != "") Kit.Text(t, Put(o.note, o.args), "crate-tier" + (o.hot ? " hot" : ""));
                if (o.price > 0 && !o.done) { var c = Kit.Div(e, "ware-price"); Kit.Text(c, Txt.Number(o.price), "ware-coins"); Kit.Icon(c, "coins", "ware-coin"); c.On("dear", o.price > Progress.P.coins); } else if (o.done) Kit.Icon(e, "check", "ware-check");
                rows.Add(e); Kit.Press(e, () => { if (Nav.Device == "touch" && shown != o) { Look(o, n); return; } Look(o, n); Take(); }, null, () => Look(o, n));
            }
            if (offers.Count == 0) { Kit.Text(list, Txt.T(Empty), "wares-none"); slip.Seen(false); return; } slip.Seen(true); int at = stay ? Mathf.Clamp(lastRow, 0, rows.Count - 1) : 0; first = rows[at]; Look(offers[at], at); if (stay) Nav.Point(first, false);
        }
        static string Name(Offer o) { return Txt.T(o.title); }
        public static string Put(string key, object[] args) { string s = Txt.Any(key); if (args == null || s.IndexOf('{') < 0) return s; return string.Format(Txt.Culture, s, args); }
        void Look(Offer o, int row)
        {
            shown = o; lastRow = row; if (o.gun != null) Kit.Show(pic, "Guns/" + o.gun); else Kit.Show(pic, "Icons/" + o.icon); title.Say(Name(o)); string s = Kit.Ink(Put(o.text, o.args)); var q = Folk.Of(o); if (q != null) s += "\n\n" + Kit.Ink(Pay(q)); text.Say(s); bool dear = o.price > Progress.P.coins && !o.done; price.Say(!o.can && o.note != "" ? Put(o.note, o.args) : dear ? Txt.T("talk.dear", Txt.Number(o.price - Progress.P.coins)) : ""); price.Seen(price.text != "");
            act.Seen(o.can && !dear && !o.done && o.take != null || o.done && o.act == "outfit.off"); actText.Say(o.price > 0 ? Txt.T(o.act) + "  " + Txt.Number(o.price) : Txt.T(o.act));
        }
        static string Pay(Quest q) { string s = Txt.T("quest.pays") + " " + Txt.Number(q.coins) + " " + Txt.T("quest.coins") + ", " + q.xp + " XP"; if (q.gear != null) { var g = Gear.Get(q.gear); s += "\n" + Txt.T("gear." + g.family + "." + g.slot) + " (" + Txt.T("rar." + g.tier) + ")"; } if (q.relic != null) s += "\n" + Txt.T("relic." + q.relic); return s; }
        void Take()
        {
            if (shown == null || Young || shown.take == null) return; string was = shown.title; if (!shown.take()) { Ev.Ui("deny"); return; } Took(shown); Deal(true); if (rows.Count > 0) { var e = rows[Mathf.Clamp(lastRow, 0, rows.Count - 1)]; Kit.Play(e, 160, t => e.Move((1 - t) * 14, 0)); }
        }
        protected virtual void Took(Offer o) { }
        void Go(int to) { if (to == tab) return; tab = to; lastRow = 0; Ev.Ui("click"); UiRoot.Rebuild(); }
        public override void Tab(int d) { if (Tabs.Length > 1) Go((tab + d + Tabs.Length) % Tabs.Length); }
        protected static void Photo(VisualElement card, Texture2D t, string name, string role) { var p = Kit.Div(card, "file-photo"); if (t) p.style.backgroundImage = Background.FromTexture2D(t); Kit.Pic(card, "Art/tape", "file-tape"); var w = Kit.Div(card, "file-words"); Kit.Text(w, name, "file-name"); Kit.Text(w, role, "file-level"); }
    }

    public class PersonPage : CounterPage
    {
        readonly string who; static string lastWho; static int lastTab; string note = "";
        public PersonPage(string who) { this.who = who; tab = lastWho == who ? lastTab : 0; foreach (var o in Folk.Jobs(who)) if (o.hot) tab = 1; }
        protected override string Plate => Txt.T("folk." + who); protected override string[] Tabs => new[] { "talk.wares", "talk.jobs" };
        protected override List<Offer> Offers(int t) { lastWho = who; lastTab = t; return t == 0 ? Folk.Wares(who) : Folk.Jobs(who); }
        protected override string Words => note != "" ? note : Txt.T(Folk.Line(who));
        protected override void Card(VisualElement card) { Photo(card, UiPhotos.Get(who), Txt.T("folk." + who + ".full"), Txt.T("folk." + who + ".role")); }
        protected override void Took(Offer o) { note = o.title == "ware.envelope" && Folk.lastCard != null ? Txt.T("ware.envelope.got", Txt.CardName(Folk.lastCard)) : tab == 1 ? "" : Txt.T(who + ".thanks"); }
    }

    // What the hero wears, and what the shelter has learned: the coins of every night end up here.
    public class OutfitPage : CounterPage
    {
        static int last = 1; public OutfitPage() { tab = last; }
        protected override string Empty => "outfit.nothing"; protected override string Plate => Txt.T("menu.outfit"); protected override string[] Tabs => new[] { "outfit.head", "outfit.chest", "outfit.legs", "outfit.relic", "outfit.dye", "outfit.camp" };
        protected override void Card(VisualElement card)
        {
            string hero = Hero.I ? Run.hero : UiData.LastHero(); Photo(card, UiPhotos.Get("hero_" + hero), Txt.T("hero." + hero + ".full"), Txt.T("surv.level", Progress.Level)); var s = Hero.I ? Hero.I.stats : Progress.Build(hero); var b = Kit.Div(card, "outfit-stats"); void Row(string id, string v) { var r = Kit.Div(b, "outfit-row"); Kit.Text(r, Txt.T(id), "outfit-label"); r.Add(new Dots()); Kit.Text(r, v, "outfit-value"); }
            Row("outfit.health", Mathf.RoundToInt(s.maxHealth).ToString()); Row("outfit.guard", Mathf.RoundToInt(s.TotalResistance * 100) + (Txt.French ? "\u00A0%" : "%")); Row("outfit.damage", "×" + s.damage.ToString("0.00", Txt.Culture)); Row("outfit.speed", s.speed.ToString("0.0", Txt.Culture) + " m/s");
        }
        protected override List<Offer> Offers(int t)
        {
            last = t; var l = new List<Offer>();
            if (t < 3) { string slot = Gear.Slots[t]; foreach (var g in Gear.All) if (g.slot == slot && Gear.Owns(g.id)) { var it = g; bool on = Gear.Worn(slot) == g.id; l.Add(new Offer { icon = Folk.GearIcon(slot), title = "gear." + g.family + "." + slot, note = "rar." + g.tier, text = Folk.GearText(g), done = on, act = on ? "outfit.off" : "outfit.wear", take = () => { Ev.Ui("click"); return Gear.Wear(it.id); } }); } }
            else if (t == 3) foreach (var r in Gear.Relics) { var it = r; bool has = Gear.HasRelic(r.id), on = Progress.P.relic == r.id; l.Add(new Offer { icon = r.icon, gun = r.weapon, title = "relic." + r.id, text = "relic." + r.id + ".t", note = has ? "" : "outfit.missing", can = has, done = on, act = on ? "outfit.off" : "outfit.carry", take = () => { Ev.Ui("click"); return Gear.Carry(it.id); } }); }
            else if (t == 4) foreach (var d in Gear.Dyes) { var it = d; l.Add(new Offer { icon = "drop", title = "dye." + d, text = "outfit.dye.t", done = Progress.P.dye == d, act = "outfit.wear", take = () => { Ev.Ui("click"); return Gear.Dye(it); } }); }
            else foreach (var w in Skills.Shop) { var it = w; int rank = Progress.WareOf(w.id); bool full = rank >= w.max; l.Add(new Offer { icon = w.id == "vitality" ? "heart" : w.id == "firepower" ? "rounds" : w.id == "mobility" ? "boot" : "bomb", title = "camp." + w.id, text = "camp." + w.id + ".t", note = "camp.rank", args = new object[] { rank, w.max }, price = full ? 0 : w.Cost(rank), done = full, act = "camp.build", take = () => { bool ok = Progress.Buy(it.id); if (ok && Hero.I) Hero.I.Rebuild(); return ok; } }); }
            return l;
        }
        protected override void Took(Offer o) { UiRoot.Rebuild(); }
    }

    // ---------- the plan of the town, drawn by hand on the back of a notice ----------
    public class MapPage : StreetPage
    {
        VisualElement field, paper, first; readonly List<VisualElement> pins = new List<VisualElement>(); VisualElement me; bool close; float scale; Vector2 mid; static readonly Color ink = new Color(.095f, .082f, .066f), red = new Color(.66f, .18f, .06f); Label note;
        protected override VisualElement FirstChoice => first; public static Func<PlanOfTown> Plan = () => null;

        protected override void Fill(VisualElement top)
        {
            Street.Refresh(); var r = Parts.Head(top, Txt.T("map.title")); Kit.Text(r, Txt.T("town." + (Town.I ? Town.I.id : Run.town)), "map-town"); var main = Kit.Div(top, "split map-split"); paper = Kit.Pic(main, UiRoot.Phone && !UiRoot.Tall ? "Art/sheet_wide" : "Art/sheet", "mapsheet"); var clip = Kit.Div(paper, "map-clip"); field = Kit.Div(clip, "map-field"); clip.RegisterCallback<GeometryChangedEvent>(_ => Lay(clip));
            var side = Kit.Pic(main, "Art/slip", "skillslip mapslip"); Kit.Text(side, Txt.T("map.jobs"), "skill-name"); var l = Kit.Scroll(side, "mapjobs"); first = null; int n = 0;
            var mine = Quests.All.FindAll(Quests.Active); int lead = mine.IndexOf(Quests.Tracked); if (lead > 0) { var q0 = mine[lead]; mine.RemoveAt(lead); mine.Insert(0, q0); } foreach (var q in mine)
            {
                n++; var it = q; bool on = Quests.Tracked == q; var e = Kit.Div(l, "mapjob" + (on ? " followed" : "")); Kit.Pic(e, "Art/swipe_row", "swipe"); var (d, of) = Quests.Progressed(q); Kit.Text(e, Kit.Ink(Txt.T(q.Name)), "mapjob-name"); Kit.Text(e, Quests.Done(q) ? Txt.T("quest.done") : d + " / " + of, "mapjob-count" + (Quests.Done(q) ? " hot" : "")); Kit.Press(e, () => { Quests.Track(it.id); Ev.Ui("click"); UiRoot.Rebuild(); }, null, () => note.Say(Kit.Ink(CounterPage.Put(it.Text, null)))); if (on || first == null) first = e;
            }
            if (n == 0) Kit.Text(l, Txt.T("map.nojobs"), "skill-text"); note = Kit.Text(side, "", "skill-text map-note"); var f = Parts.Foot(top, false); var z = Kit.Hint(f, "reroll", Txt.T("map.zoom"), Extra); if (Nav.Device == "touch") { z.AddToClassList("tapword"); z.RemoveFromHierarchy(); r.Add(z); }
        }
        public override void Extra() { close = !close; Ev.Ui("click"); var clip = field.parent; Lay(clip); }
        public override void Tick(float dt) { if (!Young && Run.phase == "page" && Controls.Down(Do.Map)) Back(); }

        void Lay(VisualElement clip)
        {
            float w = clip.contentRect.width, h = clip.contentRect.height; if (float.IsNaN(w) || w < 20) return; var plan = Plan(); field.Clear(); pins.Clear(); if (plan == null) { Kit.Text(field, Txt.T("map.none"), "skill-text"); return; }
            scale = Mathf.Min(w, h) / (plan.radius * 2 + 8) * (close ? 2.6f : 1); var hero = Hero.I ? new Vector2(Hero.I.Pos.x, Hero.I.Pos.z) : Vector2.zero; float room = Mathf.Max(0, plan.radius - Mathf.Min(w, h) / 2 / scale); mid = close ? new Vector2(Mathf.Clamp(hero.x, -room, room), Mathf.Clamp(hero.y, -room, room)) : Vector2.zero; mid -= new Vector2(w / 2, -h / 2) / scale;
            // four sheets of pen work: one element may only hold so many strokes
            for (int k = 0; k < 6; k++) { int part = k; var e = Kit.Div(field, "fill"); e.generateVisualContent += c => Pen(c, plan, part, w, h); }
            foreach (var s in plan.streets) { if (!close && s.p.Length < 3 && !UiRoot.Tall && UiRoot.Phone) continue; var m = Quarters.Middle(s); var p = At(m); if (p.x < 10 || p.y < 6 || p.x > w - 10 || p.y > h - 6) continue; bool known = Quarters.Known(s.id); float turn = Lean(s, m); var t = Kit.Text(field, known ? Kit.Ink(Txt.T("rue." + s.id)) : "?", "rue" + (known ? "" : " unknown")); t.style.left = p.x - 90; t.style.top = p.y - 12; t.Turn(turn); }
            foreach (var c in Supplies.CratePlaces()) Pin("crate", "map.crate", c, false); foreach (var id in Folk.Ids) if (Folk.Where(id, out var at) && !Marks.all.Exists(m => Geo.FlatDistance(m.at, at) < 3)) Pin(Folk.icons[id], "folk." + id, at, false);
            foreach (var m in Marks.all) Pin(m.icon, m.name, m.at, m.main || m.live); if (Hero.I) { me = new Wedge(field); me.AddToClassList("map-me"); var p = At(hero); me.Move(p.x - 20, p.y - 17); var f = Hero.I.facing; me.Turn(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg); }
        }
        Vector2 At(Vector2 q) { return new Vector2((q.x - mid.x) * scale, (mid.y - q.y) * scale); }
        void Pin(string icon, string name, Vector3 at, bool hot)
        {
            var p = At(new Vector2(at.x, at.z)); if (p.x < 0 || p.y < 0 || p.x > field.parent.contentRect.width || p.y > field.parent.contentRect.height) return; var e = Kit.Div(field, "pin" + (hot ? " hot" : "")); Kit.Icon(e, icon, "pin-icon"); e.style.left = p.x; e.style.top = p.y; pins.Add(e); Kit.Press(e, () => { Marks.way = at; Ev.Ui("click"); Street.Refresh(); note.Say(Kit.Ink(Txt.T("map.set"))); }, null, () => note.Say(Kit.Ink(Txt.T(name))));
        }
        static float Lean(Quarters.Street_ s, Vector2 m) { float best = 999, a = 0; for (int i = 0; i + 1 < s.p.Length; i++) { var c = (s.p[i] + s.p[i + 1]) / 2; float d = (c - m).magnitude; if (d < best) { best = d; var v = s.p[i + 1] - s.p[i]; a = -Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; } } if (a > 90) a -= 180; if (a < -90) a += 180; return a; }

        // A shaky pen: every wall is two strokes that do not quite meet, houses are hatched, streets stay paper.
        void Pen(MeshGenerationContext c, PlanOfTown plan, int part, float w, float h)
        {
            var p = c.painter2D; p.lineCap = LineCap.Round; float thin = UiRoot.Phone ? .8f : 1.3f; bool In(Vector2 q) => q.x > -4 && q.y > -4 && q.x < w + 4 && q.y < h + 4;
            for (int i = part; i < plan.houses.Count; i += 6)
            {
                var b = plan.houses[i]; var r = new System.Random(i * 31 + 7); float J() => ((float)r.NextDouble() - .5f) * (close ? 2.2f : 1.3f); var q = new Vector2[b.p.Length]; bool any = false; for (int k = 0; k < q.Length; k++) { q[k] = At(b.p[k]); any |= In(q[k]); } if (!any) continue;
                p.fillColor = new Color(ink.r, ink.g, ink.b, b.ruin ? .06f : .17f + .07f * (float)r.NextDouble()); p.BeginPath(); p.MoveTo(q[0]); for (int k = 1; k < q.Length; k++) p.LineTo(q[k]); p.ClosePath(); p.Fill();
                p.strokeColor = new Color(ink.r, ink.g, ink.b, b.ruin ? .4f : .82f); p.lineWidth = thin; p.BeginPath(); for (int k = 0; k < q.Length; k++) { var a = q[k] + new Vector2(J(), J()); var z = q[(k + 1) % q.Length] + new Vector2(J(), J()); p.MoveTo(a); p.LineTo(Vector2.Lerp(a, z, .5f) + new Vector2(J(), J()) * .5f); p.LineTo(z); } p.Stroke();
            }
            if (part != 0) return; p.fillColor = new Color(ink.r, ink.g, ink.b, .34f); foreach (var t in plan.trees) { var q = At(t); if (!In(q)) continue; p.BeginPath(); p.Arc(q, Mathf.Max(1.4f, 1.5f * scale), 0, 360); p.Fill(); }
            // the edge of the water: one firm line, and behind it three that fade away
            foreach (var l in plan.shore) for (int k = 0; k < 4; k++) { p.strokeColor = new Color(.13f, .24f, .30f, k == 0 ? .95f : .42f - k * .1f); p.lineWidth = k == 0 ? thin * 2.2f : thin; p.BeginPath(); bool pen = false; for (int i = 0; i + 1 < l.Length; i++) { var d = (l[i + 1] - l[i]).normalized; var o = new Vector2(-d.y, d.x) * (k * 2.1f * plan.sea); p.MoveTo(At(l[i] + o)); p.LineTo(At(l[i + 1] + o)); pen = true; } if (pen) p.Stroke(); }
            p.strokeColor = red; p.lineWidth = thin * 2; float R = plan.radius + 1; var corner = new[] { new Vector2(-R, -R), new Vector2(R, -R), new Vector2(R, R), new Vector2(-R, R) }; p.BeginPath(); for (int s = 0; s < 4; s++) for (int k = 0; k < 22; k++) { Vector2 a = corner[s], z = corner[(s + 1) % 4]; p.MoveTo(At(Vector2.Lerp(a, z, k / 22f))); p.LineTo(At(Vector2.Lerp(a, z, (k + .58f) / 22f)) + new Vector2(0, (k * 7 % 3 - 1) * .8f)); } p.Stroke();     // the cordon
        }
    }
    public class PlanOfTown { public float radius = 112, sea = 1; public readonly List<(Vector2[] p, bool ruin)> houses = new List<(Vector2[], bool)>(); public readonly List<Vector2> trees = new List<Vector2>(); public readonly List<Vector2[]> shore = new List<Vector2[]>(); public readonly List<Quarters.Street_> streets = new List<Quarters.Street_>(); }

    // ---------- pins in the picture: people, the contract being followed, whatever will not wait ----------
    public class Pins
    {
        readonly VisualElement host; readonly Label task; readonly VisualElement taskRow, taskIcon; readonly View_[] all = new View_[7]; class View_ { public VisualElement e, icon; public Label far; public string shown = ""; } string said = null; int seen = -1;
        public Pins(VisualElement marks, VisualElement night)
        {
            host = marks; for (int i = 0; i < all.Length; i++) { var v = new View_ { e = Kit.Div(host, "waypin") }; v.icon = Kit.Icon(Kit.Div(v.e, "waypin-disc"), "target", "waypin-icon"); v.far = Kit.Text(v.e, "", "waypin-far"); v.e.usageHints = UsageHints.DynamicTransform; v.e.Seen(false); all[i] = v; }
            taskRow = Kit.Div(night, "task"); taskIcon = Kit.Icon(taskRow, "target", "task-icon"); task = Kit.Text(taskRow, "", "task-text"); taskRow.Seen(false);
        }
        public void Tick(Camera cam, bool on)
        {
            int n = 0; bool top = Run.view == View.Top; var hero = Run.heroBody ? Run.heroBody.transform.position : Vector3.zero;
            if (on && cam) foreach (var m in Marks.all)
            {
                if (n >= all.Length || !(m.main || m.live || m.person)) continue; float far = Vector2.Distance(new Vector2(m.at.x, m.at.z), new Vector2(hero.x, hero.z)); if (far < 3.2f && !m.live) continue; var s = cam.WorldToViewportPoint(m.at + Vector3.up * (top ? 1.2f : 2.5f)); bool inside = s.z > 0 && s.x > .06f && s.x < .94f && s.y > .1f && s.y < .86f; if (!inside && !top) { if (!m.main && !m.live) continue; if (s.z < 0 || s.x < 0 || s.x > 1) continue; }
                Vector2 p; if (inside) p = new Vector2(s.x, 1 - s.y) * UiRoot.Size; else { var d = m.at - hero; var up = cam.transform.forward; up.y = 0; float a = Mathf.Atan2(d.x, d.z) - Mathf.Atan2(up.x, up.z); var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); var half = UiRoot.Size / 2; var room = half - (UiRoot.Phone ? new Vector2(38, UiRoot.Tall ? 190 : 78) : new Vector2(78, 150)); float k = Mathf.Min(room.x / Mathf.Max(.001f, Mathf.Abs(dir.x)), room.y / Mathf.Max(.001f, Mathf.Abs(dir.y))); p = half + dir * k; }
                var v = all[n++]; if (v.shown != m.icon) { v.shown = m.icon; Kit.Show(v.icon, "Icons/" + m.icon); } v.e.On("main", m.main); v.e.On("live", m.live); v.e.Seen(true); v.e.Move(p.x - 45, p.y - 40); v.far.Say(m.left > 0 && m.left < 40 ? Mathf.CeilToInt(m.left) + " s" : Mathf.RoundToInt(far) + " m"); v.e.style.opacity = inside && far < 12 && !m.live ? .75f : 1;
            }
            for (; n < all.Length; n++) all[n].e.Seen(false); int code = Marks.done * 100 + Marks.of; if (said == Marks.task && seen == code) return; said = Marks.task; seen = code; taskRow.Seen(said != ""); if (said != "") { task.Say(Txt.T(said) + (Marks.of > 1 ? "  " + Marks.done + " / " + Marks.of : "")); Kit.Show(taskIcon, Marks.done >= Marks.of ? "Icons/check" : "Icons/target"); }
        }
    }
}

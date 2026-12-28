using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Paperwork: the survivor's training, the dossier, the settings form.
namespace ZB.Ui
{
    // ---------- training: twenty skills in four branches, each a tree that grows downwards ----------
    public class SurvivorPage : Page
    {
        readonly Dictionary<string, VisualElement> nodes = new Dictionary<string, VisualElement>(); Label points, sName, sText, sState, learnText; VisualElement sIcon, learn, slip; SkillInfo shown; static string last;
        protected override VisualElement FirstChoice => last != null && nodes.TryGetValue(last, out var e) ? e : null;

        protected override void Build(VisualElement top)
        {
            nodes.Clear(); var skills = UiData.Skills(); var hero = UiData.LastHero(); var info = UiData.Heroes().Find(h => h.id == hero) ?? UiData.Heroes()[0];
            var right = Parts.Head(top, Txt.T("menu.survivor")); points = Kit.Text(right, "", "points"); var main = Kit.Div(top, "split survivor-split");
            var card = Kit.Div(main, "file"); var photo = Kit.Pic(card, "Art/hero_" + hero, "file-photo"); Kit.Pic(card, "Art/tape", "file-tape"); var w = Kit.Div(card, "file-words"); Kit.Text(w, Txt.T("hero." + hero + ".full"), "file-name"); Kit.Text(w, Txt.T("surv.level", Mathf.Max(info.level, Run.level)), "file-level"); var xp = new Paint(w, "xp"); xp.Set(Run.xpNext > 0 ? Run.xp / Run.xpNext : 0);
            var attrs = Kit.Div(card, "attrs"); foreach (var a in UiData.Attributes()) Attribute(attrs, a);
            var scroll = Kit.Scroll(Kit.Pic(main, "Art/board", "tray tree"), "tree-scroll"); var tree = Kit.Div(scroll, "tree-row"); foreach (var b in new[] { "survival", "hunter", "elemental", "arsenal" }) Branch(tree, b, skills);
            slip = Kit.Pic(main, "Art/slip", "skillslip"); var h2 = Kit.Div(slip, "skill-head"); sIcon = Kit.Div(h2, "icon skill-icon"); sName = Kit.Text(h2, "", "skill-name"); sText = Kit.Text(slip, "", "skill-text"); sState = Kit.Text(slip, "", "skill-state"); learn = Parts.InkButton(slip, "", Learn); learnText = learn.Q<Label>(); learn.RemoveFromClassList("can"); learn.AddToClassList("learn");
            Parts.Foot(top); Refresh(); Look(skills.Find(s => s.id == last) ?? skills.Find(s => !s.learned) ?? skills[0]); last = shown.id;
        }

        void Attribute(VisualElement p, AttrInfo a)
        {
            var e = Kit.Div(p, "attr"); Kit.Pic(e, "Art/swipe_row", "swipe"); Kit.Text(e, Txt.T("attr." + a.id), "attr-name"); var d = Kit.Div(e, "attr-pips"); for (int i = 0; i < 10; i++) Kit.Div(d, "pip" + (i < a.value / 2 ? " have" : i * 2 < a.value ? " have half" : "")); Kit.Text(e, a.value.ToString(), "attr-value");
            Kit.Press(e, () => { bool ok = UiData.Raise(a.id); Ev.Ui(ok ? "buy" : "deny"); if (ok) UiRoot.Rebuild(); });
        }

        // Roots side by side, children under their parent.
        void Branch(VisualElement tree, string id, List<SkillInfo> all)
        {
            var b = Kit.Div(tree, "branch branch-" + id); Kit.Text(b, Txt.T("branch." + id), "branch-name"); Kit.Div(b, "branch-rule"); var row = Kit.Div(b, "branch-row"); foreach (var s in all) if (s.branch == id && string.IsNullOrEmpty(s.parent)) Limb(row, s, all);
        }
        void Limb(VisualElement p, SkillInfo s, List<SkillInfo> all)
        {
            var col = Kit.Div(p, "limb"); var e = Kit.Div(col, "skill"); Kit.Icon(e, s.icon, "skill-pic"); nodes[s.id] = e; Kit.Press(e, () => { if (Nav.Device == "touch" && shown != s) Look(s); else { Look(s); Learn(); } }, null, () => Look(s));
            var kids = all.FindAll(k => k.parent == s.id); if (kids.Count == 0) return; var stem = Kit.Div(col, "stem"); stem.On("live", s.learned); var row = Kit.Div(col, "limb-row"); if (kids.Count > 1) { row.AddToClassList("fork"); var bar = Kit.Div(row, "fork-bar"); bar.style.left = bar.style.right = Length.Percent(50f / kids.Count); } foreach (var k in kids) Limb(row, k, all);
        }

        string Why(SkillInfo s)
        {
            var parent = UiData.Skills().Find(k => k.id == s.parent); if (s.learned) return Txt.T("surv.learned"); if (parent != null && !parent.learned) return Txt.T("surv.needs", Txt.T("skill." + parent.id));
            if (Level() < s.level) return Txt.T("surv.needlevel", s.level); if (UiData.Points() < s.cost) return Txt.T("surv.short", s.cost - UiData.Points()); return "";
        }
        static int Level() { var h = UiData.Heroes().Find(k => k.id == UiData.LastHero()); return Mathf.Max(Run.level, h == null ? 1 : h.level); }

        void Look(SkillInfo s)
        {
            shown = s; last = s.id; Kit.Show(sIcon, "Icons/" + s.icon); sName.Say(Txt.T("skill." + s.id)); sText.Say(Kit.Ink(Txt.T("skill." + s.id + ".t"))); string why = Why(s); sState.Say(why != "" ? Kit.Ink(why) : Txt.T("surv.cost", s.cost)); learn.Seen(why == ""); learnText.Say(Txt.T("surv.learn")); slip.On("have", s.learned);
        }
        void Learn()
        {
            if (shown == null) return; if (Why(shown) != "" || !UiData.Learn(shown.id)) { Ev.Ui("deny"); return; }
            Ev.Ui("buy"); var e = nodes[shown.id]; Refresh(); Look(shown); Kit.Play(e, 200, t => e.Size(1.3f - .3f * t));
        }
        void Refresh()
        {
            int n = UiData.Points(); points.Say(n == 0 ? Txt.T("surv.points.0") : n == 1 ? Txt.T("surv.points.1") : Txt.T("surv.points", n)); points.On("hot", n > 0);
            foreach (var s in UiData.Skills()) if (nodes.TryGetValue(s.id, out var e)) { e.On("have", s.learned); bool open = Why(s) == ""; e.On("open", open); e.On("closed", !open && !s.learned); }
        }
    }

    // ---------- dossier: photographs and typed notes ----------
    public class DossierPage : Page
    {
        public static string group = "town"; static string last; static readonly string[] groups = { "town", "people", "foes", "wardens" }; VisualElement tabs, list, photo, nophoto, first; Label name, text; ScrollView reading;
        protected override VisualElement FirstChoice => first;
        protected override void Build(VisualElement top)
        {
            var r = Parts.Head(top, Txt.T("menu.dossier")); tabs = Kit.Div(r, "tabs"); if (Nav.Device != "touch") Kit.Key(tabs, "prev"); foreach (var g in groups) { var t = Kit.Div(tabs, "tab" + (g == group ? " now" : "")); Kit.Text(t, Txt.T("dos." + g), "tab-text"); t.pickingMode = PickingMode.Position; string to = g; t.RegisterCallback<ClickEvent>(_ => Go(to)); } if (Nav.Device != "touch") Kit.Key(tabs, "next");
            var main = Kit.Div(top, "split dossier-split"); list = Kit.Scroll(Kit.Pic(main, "Art/board", "tray names"), "names-scroll"); var mid = Kit.Div(main, "evidence"); photo = Kit.Div(mid, "evidence-photo"); nophoto = Kit.Icon(photo, "skull", "nophoto"); Kit.Pic(mid, "Art/tape", "evidence-tape"); Kit.Pic(mid, "Art/tape", "evidence-tape evidence-tape-2");
            var page = Kit.Pic(main, "Art/sheet", "typed"); reading = Kit.Scroll(page, "typed-scroll"); name = Kit.Text(reading, "", "typed-name"); Kit.Div(reading, "rule"); text = Kit.Text(reading, "", "typed-text"); Parts.Foot(top, false); Fill();
        }
        void Fill()
        {
            list.Clear(); first = null; foreach (var l in UiData.Lore()) if (l.group == group)
            {
                var it = l; var e = Kit.Div(list, "name" + (l.unseen ? " locked" : "")); Kit.Pic(e, "Art/swipe_row", "swipe"); Kit.Text(e, l.unseen ? Txt.T("dos.unseen") : Title(l), "name-text"); Kit.Press(e, () => Ev.Ui(it.unseen ? "deny" : "click"), null, () => Show(it)); if (first == null || l.id == last) first = e;
            }
            Show((first.userData as Choice) == null ? null : UiData.Lore().Find(l => l.group == group && (l.id == last)) ?? UiData.Lore().Find(l => l.group == group && !l.unseen) ?? UiData.Lore().Find(l => l.group == group));
        }
        static string Title(LoreInfo l) { return Txt.Has(l.id + ".full") ? Txt.T(l.id + ".full") : Txt.T(l.id); }
        void Show(LoreInfo l)
        {
            if (l == null) return; last = l.id; name.Say(l.unseen ? Txt.T("dos.unseen") : Title(l)); text.Say(l.unseen ? "" : Txt.Has(l.id + ".lore") ? Txt.T(l.id + ".role") + "\n\n" + Txt.T(l.id + ".lore") + "\n\n" + Txt.T(l.id + ".perk") : Txt.T(l.id + ".t")); reading.scrollOffset = Vector2.zero;
            var pic = UiPhotos.Get(l.picture); photo.style.backgroundImage = pic ? Background.FromTexture2D(pic) : new StyleBackground(StyleKeyword.None); photo.On("unseen", l.unseen); nophoto.Seen(!pic || l.unseen); if (photo.panel != null) Kit.Play(photo, 140, t => photo.style.opacity = .2f + .8f * t);
        }
        void Go(string g) { group = g; last = null; Ev.Ui("click"); UiRoot.Rebuild(); }
        public override void Tab(int d) { Go(groups[(System.Array.IndexOf(groups, group) + d + 4) % 4]); }
    }

    // ---------- settings: any list of entries becomes a printed form ----------
    public class SettingsPage : Page
    {
        public static string group = "play"; VisualElement first; List<string> names; protected override VisualElement FirstChoice => first;
        protected override void Build(VisualElement top)
        {
            var all = UiData.Settings(); names = new List<string>(); foreach (var s in all) if (!names.Contains(s.group) && (s.group != "touch" || Nav.Device == "touch" || Application.isMobilePlatform) && (s.group != "controls" || Nav.Device != "touch")) names.Add(s.group); if (!names.Contains(group)) group = names[0];
            var r = Parts.Head(top, Txt.T("set.title")); var tabs = Kit.Div(r, "tabs"); if (Nav.Device != "touch") Kit.Key(tabs, "prev"); foreach (var g in names) { var t = Kit.Div(tabs, "tab" + (g == group ? " now" : "")); Kit.Text(t, Txt.T("set." + g), "tab-text"); t.pickingMode = PickingMode.Position; string to = g; t.RegisterCallback<ClickEvent>(_ => Go(to)); } if (Nav.Device != "touch") Kit.Key(tabs, "next");
            var form = Kit.Pic(top, "Art/board", "form"); var list = Kit.Scroll(form, "form-scroll"); first = null; foreach (var s in all) if (s.group == group) { var e = Line(list, s); first = first ?? e; }
            var f = Parts.Foot(top, false); if (Nav.Device != "touch") Kit.Hint(f, "reroll", Txt.T("set.reset"), Extra); else { var b = Kit.Hint(f, "reroll", Txt.T("set.reset"), Extra); b.AddToClassList("tapword"); }
        }
        public override void Extra() { UiData.ResetSettings(); Ev.Ui("click"); UiRoot.Rebuild(); }
        void Go(string g) { group = g; Ev.Ui("click"); UiRoot.Rebuild(); }
        public override void Tab(int d) { Go(names[(names.IndexOf(group) + d + names.Count) % names.Count]); }

        static VisualElement Line(VisualElement list, Setting s)
        {
            var e = Kit.Div(list, "line"); Kit.Pic(e, "Art/swipe_row", "swipe"); Kit.Text(e, Txt.T(s.kind == SettingKind.Key ? "act." + s.id.Substring(s.id.IndexOf('.') + 1) : "opt." + s.id), "line-label"); e.Add(new Dots()); var box = Kit.Div(e, "line-value"); Label value = null; Paint bar = null; System.Action show;
            if (s.kind == SettingKind.Slider)
            {
                bar = new Paint(box, "slider"); bar.pickingMode = PickingMode.Position; value = Kit.Text(box, "", "line-text line-number"); show = () => { float v = s.get(); bar.Set((v - s.min) / (s.max - s.min)); value.Say(Mathf.RoundToInt(v * 100) + (Txt.French ? "\u00A0%" : "%")); };
                void Drag(Vector2 at) { float t = Mathf.Clamp01(bar.WorldToLocal(at).x / Mathf.Max(1, bar.layout.width)); s.set(Mathf.Round(Mathf.Lerp(s.min, s.max, t) / s.step) * s.step); show(); }
                bar.RegisterCallback<PointerDownEvent>(ev => { bar.CapturePointer(ev.pointerId); Drag(ev.position); ev.StopPropagation(); }); bar.RegisterCallback<PointerMoveEvent>(ev => { if (bar.HasPointerCapture(ev.pointerId)) Drag(ev.position); }); bar.RegisterCallback<PointerUpEvent>(ev => { bar.ReleasePointer(ev.pointerId); Ev.Ui("click"); });
                Kit.Press(e, null, d => { s.set(Mathf.Clamp(Mathf.Round((s.get() + d * s.step) / s.step) * s.step, s.min, s.max)); show(); Ev.Ui("hover"); });
            }
            else if (s.kind == SettingKind.Key)
            {
                var k = Kit.Div(box, "key-slot"); show = () => { k.Clear(); string n = s.keyName(); if (n.StartsWith("@")) Kit.Icon(Kit.Div(k, "key key-bare"), n.Substring(1), "key-icon"); else Kit.Text(Kit.Div(k, "key key-cap"), n, "key-text"); };
                Kit.Press(e, () => { k.Clear(); Kit.Text(k, Txt.T("set.press"), "line-text hot"); s.listen(ok => { show(); Ev.Ui(ok ? "click" : "deny"); }); });
            }
            else
            {
                bool toggle = s.kind == SettingKind.Toggle; int n = toggle ? 2 : s.choices.Length; var words = new Label[n];
                for (int i = 0; i < n; i++) { words[i] = Kit.Text(box, toggle ? Txt.T(i == 1 ? "set.on" : "set.off") : Txt.T(s.choices[i]), "option"); int v = i; words[i].pickingMode = PickingMode.Position; words[i].RegisterCallback<ClickEvent>(ev => { ev.StopPropagation(); Nav.Point(e); s.set(v); Ev.Ui("click"); Show(); }); }
                void Show() { int now = Mathf.RoundToInt(s.get()); for (int i = 0; i < n; i++) words[i].On("now", i == now); } show = Show;
                void Step(int d, bool round) { int now = Mathf.RoundToInt(s.get()) + d; now = round ? (now + n) % n : Mathf.Clamp(now, 0, n - 1); s.set(now); show(); Ev.Ui("click"); } Kit.Press(e, () => Step(1, true), d => Step(d, n == 2 && false));
            }
            show(); return e;
        }
    }

    // Pictures for the dossier. A photograph taken by UiDev.RenderPortraits wins over the painted stand-in.
    public static class UiPhotos
    {
        public static Texture2D Get(string name) { return Kit.Tex("Photos/" + name) ?? Kit.Tex("Art/" + name); }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Before the night: loading, title, mission order, arsenal.
namespace ZB.Ui
{
    public class LoadingPage : Page
    {
        Paint bar;
        protected override void Build(VisualElement top)
        {
            Kit.Pic(top, "Art/logo", "logo"); var foot = Kit.Div(top, "load-foot"); Kit.Text(foot, Txt.T("load.town"), "load-title"); bar = new Paint(foot, "load-bar");
            Kit.Text(foot, Txt.T("load.tip." + (1 + (int)(Time.realtimeSinceStartup * 7) % 4)), "load-tip");
        }
        public override void Tick(float dt) { bar.Set(Run.loading); }
        public override void Back() { }
    }

    public class TitlePage : Page
    {
        VisualElement first; public override bool Dim => false;
        protected override VisualElement FirstChoice => first;

        protected override void Build(VisualElement top)
        {
            Kit.Pic(top, UiRoot.Tall ? "Art/shade_down" : "Art/shade_left", "title-shade"); var left = Kit.Div(top, "title-left"); Kit.Pic(left, "Art/logo", "logo"); var menu = Kit.Div(left, "menu");
            first = Item(menu, "play", () => UiRoot.I.Push(new PlayPage())); Item(menu, "arsenal", () => UiRoot.I.Push(new ArsenalPage())); Item(menu, "survivor", () => UiRoot.I.Push(new SurvivorPage())); Item(menu, "outfit", () => UiRoot.I.Push(new OutfitPage()));
            Item(menu, "dossier", () => UiRoot.I.Push(new DossierPage())); Item(menu, "settings", () => UiRoot.I.Push(new SettingsPage())); if (Application.platform != RuntimePlatform.WebGLPlayer) Item(menu, "quit", () => UiRoot.I.Push(new QuitPage()));
            Notice(top);
        }

        static int count;
        static VisualElement Item(VisualElement menu, string id, System.Action act)
        {
            var e = Kit.Div(menu, "menu-item"); Kit.Pic(e, "Art/swipe_" + (count++ % 3), "swipe"); Kit.Text(e, Txt.T("menu." + id), "menu-word");
            return Kit.Press(e, () => { Ev.Ui("click"); act(); });
        }

        // The curfew notice pasted on the wall; under it, the best night so far on a thermal slip.
        static void Notice(VisualElement top)
        {
            var n = Kit.Pic(top, "Art/sheet", "notice"); Kit.Text(n, Txt.T("notice.sub"), "notice-sub"); Kit.Text(n, Txt.T("notice.head"), "notice-head"); Kit.Div(n, "rule"); Kit.Text(n, Txt.T("notice.body"), "notice-body"); Kit.Text(n, Txt.T("notice.sign"), "notice-sign");
            var s = Kit.Pic(top, "Art/slip", "best"); var b = UiData.Best(); Kit.Text(s, Txt.T("menu.best"), "slip-title");
            if (b == null || b.wave <= 0) Kit.Text(s, Txt.T("menu.best.none"), "slip-text"); else { Kit.Text(s, Txt.T("menu.best.wave", b.wave), "best-wave"); Kit.Text(s, Txt.T("menu.best.kills", Txt.Number(b.kills)), "slip-text"); }
        }
        public override void Back() { if (Application.platform != RuntimePlatform.WebGLPlayer) UiRoot.I.Push(new QuitPage()); }
    }

    public class QuitPage : Page
    {
        VisualElement stay; protected override VisualElement FirstChoice => stay;
        protected override void Build(VisualElement top)
        {
            var s = Kit.Pic(top, "Art/slip", "ask"); Kit.Text(s, Txt.T("menu.quit.ask"), "ask-head"); Kit.Text(s, Txt.T("menu.quit.text"), "slip-text"); var row = Kit.Div(s, "ask-row");
            stay = Parts.InkButton(row, Txt.T("menu.no"), () => Back()); Parts.InkButton(row, Txt.T("menu.yes"), () => UiData.ExitGame());
        }
    }

    // Pieces shared by several pages.
    static class Parts
    {
        // Ink on paper; the chosen one is painted over.
        public static VisualElement InkButton(VisualElement p, string text, System.Action act)
        {
            var e = Kit.Div(p, "inkbutton"); Kit.Pic(e, "Art/swipe_1", "swipe"); Kit.Text(e, text, "inkbutton-text"); return Kit.Press(e, () => { Ev.Ui("click"); act(); });
        }
        // Page head: enamel plate on the left, whatever the page wants on the right.
        public static VisualElement Head(VisualElement top, string title)
        {
            var h = Kit.Div(top, "head"); if (Nav.Device == "touch") { var b = Kit.Div(h, "backbutton"); Kit.Icon(b, "back", "back-icon"); b.pickingMode = PickingMode.Position; b.RegisterCallback<ClickEvent>(_ => UiRoot.I.Current.Back()); }
            Kit.Plate(h, title); return Kit.Div(h, "head-right");
        }
        public static VisualElement Foot(VisualElement top, bool choose = true)
        {
            var f = Kit.Div(top, "foot"); if (choose) Kit.Hint(f, "ok", Txt.T("nav.ok"), Nav.Submit); Kit.Hint(f, "back", Txt.T("nav.back"), () => UiRoot.I.Current?.Back()); return f;
        }
        public static void Tiers(VisualElement p, int tier)
        {
            var t = Kit.Div(p, "tiers"); for (int i = 0; i < 4; i++) { var b = Kit.Div(t, "tier" + (i <= tier ? " have" : "") + (i == tier ? " now" : "")); Kit.Div(b, "tier-bar"); Kit.Text(b, Txt.T("tier." + i), "tier-name"); }
        }
    }

    // ---------- mission order: who, with what, how hard ----------
    public class PlayPage : Page
    {
        string hero, gun, level, town; List<string> towns; Label townName, townText; readonly Dictionary<string, VisualElement> heads = new Dictionary<string, VisualElement>(); VisualElement go, gunPic; Label gunName, gunKind, levelName, levelText, orderName, orderPerk, levelPill; List<GunInfo> guns; string[] levels;
        protected override VisualElement FirstChoice => heads.TryGetValue(hero, out var e) ? e : go;

        protected override void Build(VisualElement top)
        {
            var heroes = UiData.Heroes(); hero = UiData.LastHero(); if (!heroes.Exists(h => h.id == hero && !h.locked)) hero = heroes[0].id;
            guns = UiData.Guns().FindAll(g => !g.locked); gun = UiData.LastGun(); if (!guns.Exists(g => g.id == gun)) gun = guns[0].id; levels = UiData.Difficulties(); level = Run.difficulty;
            Parts.Head(top, Txt.T("play.title")); var scroll = Kit.Scroll(top, "play-main"); if (!UiRoot.Tall) scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden; var main = Kit.Div(scroll, "play-row"); var row = Kit.Div(main, "heroes"); heads.Clear();
            foreach (var h in heroes) Portrait(row, h);
            var sheet = Kit.Pic(main, "Art/sheet", "order"); Kit.Text(sheet, Txt.T("play.order"), "order-head"); Kit.Div(sheet, "rule"); orderName = Kit.Text(sheet, "", "order-name"); orderPerk = Kit.Text(sheet, "", "order-perk");
            towns = Play.Campaign.Open; town = Play.Campaign.Chosen; if (towns.Count > 1) { sheet.AddToClassList("withtown"); var t = Field(sheet, "play.town", d => { town = towns[(towns.IndexOf(town) + d + towns.Count) % towns.Count]; Progress.P.town = town; Progress.Save(); Ev.Ui("click"); Refresh(); }); townName = Kit.Text(t, "", "order-value"); townText = Kit.Text(t, "", "order-note order-kind"); } else townName = townText = null;
            var g = Field(sheet, "play.weapon", d => Step(d)); gunPic = Kit.Div(g, "gun order-gun"); gunName = Kit.Text(g, "", "order-value"); gunKind = Kit.Text(g, "", "order-note order-kind");
            var l = Field(sheet, "play.level", d => Level(d)); levelName = Kit.Text(l, "", "order-value"); levelText = Kit.Text(l, "", "order-note order-note-tall");
            go = Kit.Div(sheet, "go"); Kit.Pic(go, "Art/swipe_0", "swipe always"); Kit.Text(go, Txt.T("play.go"), "go-text"); Kit.Press(go, Leave);
            if (Nav.Device != "touch") Parts.Foot(top); Refresh();
        }

        void Portrait(VisualElement row, HeroInfo h)
        {
            var e = Kit.Div(row, "hero" + (h.locked ? " locked" : "")); var photo = Kit.Pic(e, "Art/hero_" + h.id, "hero-photo"); Kit.Pic(photo, "Art/shade_down", "hero-shade"); Kit.Pic(e, "Art/tape", "hero-tape");
            var c = Kit.Div(e, "hero-words"); Kit.Text(c, Txt.T("hero." + h.id), "hero-name"); Kit.Text(c, h.locked ? Txt.T("play.locked") : Txt.T("hero." + h.id + ".role"), "hero-role"); if (h.locked) Kit.Icon(e, "lock", "hero-lock");
            heads[h.id] = e; Kit.Press(e, () => { if (h.locked) { Ev.Ui("deny"); return; } if (hero == h.id && Nav.Device != "touch") { Nav.Point(go); return; } hero = h.id; Ev.Ui("click"); Refresh(); });
        }

        // A field of the form with an arrow on each side; left and right change it.
        VisualElement Field(VisualElement sheet, string label, System.Action<int> step)
        {
            var f = Kit.Div(sheet, "field"); Kit.Text(f, Txt.T(label), "field-label"); var r = Kit.Div(f, "field-row"); Arrow(r, -1, step); var mid = Kit.Div(r, "field-mid"); Arrow(r, 1, step); Kit.Press(f, () => step(1), step); return mid;
        }
        static void Arrow(VisualElement r, int d, System.Action<int> step)
        {
            var a = Kit.Div(r, "arrow" + (d < 0 ? " arrow-left" : "")); Kit.Icon(a, "arrow", "arrow-icon"); a.pickingMode = PickingMode.Position; a.RegisterCallback<ClickEvent>(ev => { ev.StopPropagation(); step(d); });
        }
        void Step(int d) { int i = guns.FindIndex(g => g.id == gun); gun = guns[(i + d + guns.Count) % guns.Count].id; Ev.Ui("click"); Refresh(); }
        void Level(int d) { int i = System.Array.IndexOf(levels, level); level = levels[(i + d + levels.Length) % levels.Length]; UiData.SetDifficulty(level); Ev.Ui("click"); Refresh(); }

        void Refresh()
        {
            foreach (var h in heads) h.Value.On("picked", h.Key == hero); orderName.Say(Txt.T("hero." + hero + ".full")); orderPerk.Say(Txt.T("hero." + hero + ".perk")); Kit.Show(gunPic, "Guns/" + gun); gunName.Say(Txt.T("gun." + gun)); gunKind.Say(Txt.T("gun." + gun + ".kind"));
            levelName.Say(Txt.T("diff." + level)); if (townName != null) { townName.Say(Txt.T("town." + town)); townText.Say(Txt.T("town." + town + ".t")); } levelText.Say(Txt.T("diff." + level + ".t"));
        }
        void Leave() { Ev.Ui("go"); PlayerPrefs.SetString("zb.hero", hero); PlayerPrefs.SetString("zb.gun", gun); Cmd.Start(hero, gun); }
    }

    // ---------- arsenal: crates on the left, the open one on the right ----------
    public class ArsenalPage : Page
    {
        VisualElement plate, tiers, seal, first; Label name, kind, text, masteryText; Paint mastery; readonly List<(Paint bar, Label value, VisualElement row, Label label)> stats = new List<(Paint, Label, VisualElement, Label)>(); static string last;
        protected override VisualElement FirstChoice => first;

        protected override void Build(VisualElement top)
        {
            stats.Clear(); Parts.Head(top, Txt.T("menu.arsenal")); var main = Kit.Div(top, "split arsenal-split"); var list = Kit.Scroll(Kit.Pic(main, "Art/board", "tray crates"), "crates-scroll"); var guns = UiData.Guns();
            foreach (var g in guns)
            {
                var e = Kit.Div(list, "crate" + (g.locked ? " locked" : "")); Kit.Pic(e, "Art/swipe_row", "swipe"); Kit.Gun(e, g.id, "crate-gun"); var w = Kit.Div(e, "crate-words"); Kit.Text(w, Txt.T("gun." + g.id), "crate-name");
                Kit.Text(w, g.locked ? Txt.T("gun.locked") : Txt.T("tier." + g.tier), "crate-tier"); if (g.locked) Kit.Icon(e, "lock", "crate-lock"); Kit.Press(e, () => Ev.Ui(g.locked ? "deny" : "click"), null, () => Show(g)); if (first == null || g.id == last) first = e;
            }
            var right = Kit.Pic(main, "Art/board", "tray bench"); var pic = Kit.Div(right, "bench-board"); Rules(pic); plate = Kit.Div(pic, "gun bench-gun"); seal = Kit.Div(pic, "seal"); Kit.Icon(seal, "lock", "seal-icon"); Kit.Text(seal, Txt.T("gun.locked"), "seal-text");
            var words = Kit.Div(right, "bench-words"); var a = Kit.Div(words, "bench-left"); name = Kit.Text(a, "", "bench-name"); kind = Kit.Text(a, "", "bench-kind"); text = Kit.Text(a, "", "bench-text"); tiers = Kit.Div(a, "bench-tiers"); var m = Kit.Div(a, "mastery"); masteryText = Kit.Text(m, "", "mastery-text"); mastery = new Paint(m, "mastery-paint");
            var s = Kit.Div(words, "stats"); foreach (var id in new[] { "damage", "rate", "reach", "mag", "reload" }) { var r = Kit.Div(s, "stat"); var l = Kit.Text(r, Txt.T("gun." + id), "stat-label"); var b = new Paint(r, "stat-paint"); stats.Add((b, Kit.Text(r, "", "stat-value"), r, l)); }
            Parts.Foot(top, false); var pick = guns.Find(g => g.id == last) ?? guns[0]; Show(pick);
        }

        // Measuring rules along two sides of the drawing board.
        static void Rules(VisualElement pic)
        {
            pic.generateVisualContent += c =>
            {
                var p = c.painter2D; var r = pic.contentRect; p.strokeColor = new Color(.85f, .82f, .73f, .20f); p.lineWidth = 1.2f;
                for (int i = 0; i * 14 < r.width - 40; i++) { float x = 20 + i * 14, l = i % 10 == 0 ? 16 : i % 5 == 0 ? 11 : 6; p.BeginPath(); p.MoveTo(new Vector2(x, r.height - 12)); p.LineTo(new Vector2(x, r.height - 12 - l)); p.Stroke(); }
                for (int i = 0; i * 14 < r.height - 40; i++) { float y = r.height - 26 - i * 14, l = i % 10 == 0 ? 16 : i % 5 == 0 ? 11 : 6; p.BeginPath(); p.MoveTo(new Vector2(8, y)); p.LineTo(new Vector2(8 + l, y)); p.Stroke(); }
            };
        }

        void Show(GunInfo g)
        {
            last = g.id; Kit.Show(plate, "Guns/" + g.id); plate.On("dark", g.locked); seal.Seen(g.locked); name.Say(Txt.T("gun." + g.id)); kind.Say(Txt.T("gun." + g.id + ".kind")); text.Say(Txt.T("gun." + g.id + ".t")); tiers.Clear(); Parts.Tiers(tiers, g.locked ? -1 : g.tier);
            bool full = g.tier >= 3; mastery.Set(full ? 1 : (g.mastery - g.tierFrom) / Mathf.Max(1, g.tierTo - g.tierFrom)); masteryText.Say(Txt.T("gun.mastery") + "  " + (full ? Txt.Number((int)g.mastery) : Txt.Number((int)g.mastery) + " / " + Txt.Number((int)g.tierTo)));
            Set(0, g.damage / 190, Mathf.RoundToInt(g.damage).ToString()); Set(1, Mathf.Sqrt(g.rate / 16), g.rate.ToString("0.#", Txt.Culture) + " /s"); Set(2, g.reach / 30, g.reach.ToString("0.#", Txt.Culture) + " m"); Set(3, Mathf.Sqrt(g.magazine / 90f), g.magazine.ToString()); Set(4, 1 - g.reload / 3.2f, g.reload.ToString("0.0", Txt.Culture) + " s");
            stats[1].label.Say(Txt.T(g.melee ? "gun.speed" : "gun.rate")); stats[3].row.style.visibility = stats[4].row.style.visibility = g.melee ? Visibility.Hidden : Visibility.Visible; if (plate.panel != null) Kit.Play(plate, 130, t => plate.Move((1 - t) * 26, 0));
        }
        void Set(int i, float v, string s) { stats[i].bar.Set(Mathf.Clamp(v, .04f, 1)); stats[i].value.Say(s); }
    }
}

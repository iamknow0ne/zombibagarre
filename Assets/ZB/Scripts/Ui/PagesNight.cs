using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// During and after the night: coupons between waves, pause, death, the end of the quarantine.
namespace ZB.Ui
{
    // ---------- three ration coupons, one each ----------
    public class CardsPage : Page
    {
        VisualElement row; bool taken; float openedAt; Label left; readonly List<VisualElement> coupons = new List<VisualElement>(); string seen = "";
        static readonly string[] rarities = { "common", "rare", "epic", "legendary" };
        protected override VisualElement FirstChoice => coupons.Count > 1 && !UiRoot.Tall ? coupons[1] : coupons.Count > 0 ? coupons[0] : null;

        protected override void Build(VisualElement top)
        {
            taken = false; openedAt = Time.unscaledTime; var h = Kit.Div(top, "cards-head"); Kit.Text(h, Txt.T("cards.title"), "cards-title"); Kit.Text(h, Txt.T("cards.sub", Run.wave), "cards-sub"); row = Kit.Div(top, "coupons"); Deal();
            var f = Kit.Div(top, "foot"); Kit.Hint(f, "ok", Txt.T("cards.take"), Nav.Submit).Seen(Nav.Device != "touch"); var b = Kit.Hint(f, "reroll", Txt.T("cards.reroll"), Extra); left = Kit.Text(b, "", "hint-left"); if (Nav.Device == "touch") b.AddToClassList("tapword"); Count();
        }
        static string Print() { string s = ""; foreach (var c in Run.offer) s += c.id + c.rank + ";"; return s; }

        void Deal()
        {
            row.Clear(); coupons.Clear(); seen = Print();
            for (int i = 0; i < Run.offer.Count; i++)
            {
                var c = Run.offer[i]; int n = i, r = Mathf.Max(0, System.Array.IndexOf(rarities, (c.rarity ?? "").ToLowerInvariant())); var slot = Kit.Div(row, "coupon-slot"); var e = Kit.Pic(slot, (UiRoot.Tall ? "Art/coupon_wide_" : "Art/coupon_") + r, "coupon rarity-" + r); coupons.Add(e);
                Kit.Text(e, Txt.T("cards.coupon"), "coupon-head"); var pic = Kit.Div(e, "coupon-pic"); Kit.Icon(pic, string.IsNullOrEmpty(c.icon) ? "book" : c.icon, "coupon-icon"); var w = Kit.Div(e, "coupon-words"); Kit.Text(w, Txt.CardName(c), "coupon-name"); Kit.Text(w, Txt.CardText(c), "coupon-text");
                var f = Kit.Div(e, "coupon-foot"); var bars = Kit.Div(f, "rarity-bars"); for (int k = 0; k <= r; k++) Kit.Div(bars, "rarity-bar"); Kit.Text(f, Txt.T("rar." + r), "rarity-name"); Kit.Text(f, c.max > 1 ? Txt.T("cards.rank", Mathf.Max(1, c.rank), c.max) : "", "coupon-rank");
                Kit.Press(e, () => Take(n)); int late = i * 55; slot.style.opacity = 0; slot.schedule.Execute(() => { slot.style.opacity = 1; Kit.Play(slot, 170, t => slot.Move(0, (1 - t) * 60)); }).StartingIn(late);
            }
        }
        void Count() { int n = UiData.Rerolls(); left.Say(Txt.T("cards.rerolls", n)); left.parent.On("spent", n < 1); }
        public override void Tick(float dt) { if (!taken && Print() != seen) { Deal(); Nav.Begin(FirstChoice); } Count(); }

        public override void Extra() { if (taken) return; if (UiData.Rerolls() < 1) { Ev.Ui("deny"); return; } Ev.Ui("click"); UiData.Reroll(); }
        public override void Back() { }

        // The stamp comes down, the coupon is gone.
        void Take(int n)
        {
            if (taken || Time.unscaledTime - openedAt < .3f) return; taken = true; Ev.Ui("stamp"); var e = coupons[n]; var s = Kit.Pic(e, "Art/stamp_issued_" + (Txt.French ? "fr" : "en"), "stamp"); foreach (var o in coupons) if (o != e) o.AddToClassList("left-behind");
            Kit.Play(s, 90, t => { s.Size(1.9f - .9f * t); s.style.opacity = t; }, () => e.schedule.Execute(() => Run.Pick(n)).StartingIn(UiData.LessMotion() ? 60 : 200));
        }
    }

    // ---------- pause ----------
    public class PausePage : Page
    {
        VisualElement first; public override bool PauseCloses => true; protected override VisualElement FirstChoice => first;
        protected override void Build(VisualElement top)
        {
            Kit.Pic(top, UiRoot.Tall ? "Art/shade_down" : "Art/shade_left", "title-shade"); var l = Kit.Div(top, "pause-left"); Kit.Plate(l, Txt.T("pause.title")); var m = Kit.Div(l, "menu");
            first = Item(m, Txt.T("pause.resume"), Back); Item(m, Txt.T(Run.view == View.Top ? "pause.view.shoulder" : "pause.view.top"), () => { Cmd.SwitchView(Run.view == View.Top ? "shoulder" : "top"); UiRoot.Rebuild(); });
            Item(m, Txt.T("pause.map"), () => UiRoot.I.Push(new MapPage())); Item(m, Txt.T("pause.outfit"), () => UiRoot.I.Push(new OutfitPage())); Item(m, Txt.T("pause.settings"), () => UiRoot.I.Push(new SettingsPage())); Item(m, Txt.T("pause.restart"), () => Cmd.Restart()); Item(m, Txt.T("pause.quit"), () => Cmd.Quit());
            var s = Kit.Pic(top, "Art/slip", "pockets"); Kit.Text(s, Txt.T("hud.wave", Run.wave) + ", " + Txt.Clock(Run.time), "slip-title"); Kit.Text(s, Txt.T("pause.build"), "pockets-head"); var list = Kit.Scroll(s, "pockets-list");
            if (Run.owned.Count == 0) Kit.Text(list, Txt.T("pause.build.none"), "slip-text"); foreach (var c in Run.owned) { var r = Kit.Div(list, "pocket"); Kit.Icon(r, string.IsNullOrEmpty(c.icon) ? "book" : c.icon, "pocket-icon"); Kit.Text(r, Txt.CardName(c), "pocket-name"); r.Add(new Dots()); Kit.Text(r, Roman(c.rank), "pocket-rank"); }
        }
        static string Roman(int n) { return n <= 1 ? "I" : n == 2 ? "II" : n == 3 ? "III" : "IV"; }
        static VisualElement Item(VisualElement m, string text, System.Action act) { var e = Kit.Div(m, "menu-item menu-small"); Kit.Pic(e, "Art/swipe_" + (m.childCount % 3), "swipe"); Kit.Text(e, text, "menu-word"); return Kit.Press(e, () => { Ev.Ui("click"); act(); }); }
        public override void Back() { Ev.Ui("back"); Cmd.Resume(); }
    }

    // ---------- the black-edged card French towns paste on the wall when someone dies ----------
    public class DeathPage : Page
    {
        VisualElement again, card, stamp; Label big; float t; bool shown; public override bool Dim => true; protected override VisualElement FirstChoice => null;
        protected override void Build(VisualElement top)
        {
            shown = t > 2.2f; var who = UiData.Heroes().Find(h => h.id == Run.hero); big = Kit.Text(top, Txt.T(who != null && who.she ? "end.dead.f" : "end.dead"), "dead-word"); card = Kit.Pic(top, UiRoot.Tall ? "Art/sheet" : "Art/sheet_wide", "deathcard"); var edge = Kit.Div(card, "black-edge"); var a = Kit.Div(edge, "death-left"); bool she = who != null && who.she;
            Kit.Text(a, Txt.T("end.notice"), "death-head"); Kit.Text(a, Txt.T("hero." + Run.hero + ".full"), "death-name"); int m = 187 + (int)(Run.time / 60); Kit.Text(a, VictoryPage.Here(Txt.T(she ? "end.dead.line.f" : "end.dead.line", Run.wave, Txt.French ? (m / 60) + "\u00A0h\u00A0" + (m % 60).ToString("00") : (m / 60) + ":" + (m % 60).ToString("00"))), "death-line"); Kit.Text(a, Txt.T("end.no"), "death-line death-no"); Kit.Pic(edge, "Art/hero_" + Run.hero, "death-photo");
            var b = Kit.Div(edge, "death-right"); EndParts.Summary(b); var row = Kit.Div(b, "death-row"); again = Parts.InkButton(row, Txt.T("end.again"), () => Cmd.Restart()); Parts.InkButton(row, Txt.T("end.home"), () => Cmd.Quit());
            stamp = Kit.Pic(card, "Art/stamp_dead_" + (Txt.French ? "fr" : "en"), "stamp death-stamp"); card.Seen(shown); if (shown) { big.AddToClassList("up"); Nav.Begin(again); }
        }
        public override void Tick(float dt)
        {
            t += dt; if (!shown) { float k = Mathf.Clamp01(t / .9f); big.style.opacity = k; big.style.letterSpacing = 2 + 10 * Mathf.Min(1, t / 2.4f); }
            bool hurry = t > .7f && (UnityEngine.InputSystem.Keyboard.current?.anyKey.wasPressedThisFrame ?? false); if (shown || (t < 2.2f && !hurry)) return; shown = true; t = 3; big.style.opacity = 1; big.AddToClassList("up"); card.Seen(true); Nav.Begin(again); Ev.Ui("paper");
            stamp.style.opacity = 0; Kit.Play(card, 190, k => { card.style.opacity = k; card.Move(0, (1 - k) * 90); }, () => card.schedule.Execute(() => { Ev.Ui("stamp"); Kit.Play(stamp, 90, k => { stamp.style.opacity = k * .85f; stamp.Size(1.8f - .8f * k); }); }).StartingIn(260));
        }
        public override void Back() { }
    }

    static class EndParts
    {
        public static void Summary(VisualElement p)
        {
            var s = Kit.Div(p, "summary"); Kit.Row(s, Txt.T("end.wave"), Run.wave + " / " + Run.waves); Kit.Row(s, Txt.T("end.kills"), Txt.Number(Run.kills)); Kit.Row(s, Txt.T("end.time"), Txt.Clock(Run.time)); Kit.Row(s, Txt.T("end.score"), Txt.Number(Run.score)); if (Run.right != null) Kit.Row(s, Txt.T("end.weapon"), Txt.T("gun." + Run.right.id));
            var b = UiData.Best(); if (b != null && Run.wave > b.wave) Kit.Text(s, Txt.T("end.best"), "summary-best");
        }
    }

    // ---------- the notice everyone was waiting for ----------
    public class VictoryPage : Page
    {
        // The table says Saint-Roch; the night may have been somewhere else.
        public static string Here(string s) { return Town.I ? s.Replace("Saint-Roch", Txt.T("town." + Town.I.id)) : s; }
        public static string Sub => Town.I && Txt.Has("notice.sub." + Town.I.id) ? Txt.T("notice.sub." + Town.I.id) : Here(Txt.T("notice.sub"));
        VisualElement again; protected override VisualElement FirstChoice => again;
        protected override void Build(VisualElement top)
        {
            var n = Kit.Pic(top, UiRoot.Phone && !UiRoot.Tall ? "Art/sheet_wide" : "Art/sheet", "lifted"); var a = Kit.Div(n, "lifted-a"); Kit.Text(a, Sub, "notice-sub"); Kit.Text(a, Txt.T("end.won"), "lifted-head"); Kit.Div(a, "rule"); Kit.Text(a, Here(Txt.T(Town.I && Txt.Has("end.won.line." + Town.I.id) ? "end.won.line." + Town.I.id : "end.won.line")), "notice-body"); Kit.Text(a, Txt.T("notice.sign"), "notice-sign");
            var b = Kit.Div(n, "lifted-b"); EndParts.Summary(b); var row = Kit.Div(b, "death-row"); var onward = Play.Campaign.Next; if (onward != null) again = Parts.InkButton(row, Txt.T("end.onward", Txt.T("town." + onward.id)), () => { Progress.P.town = onward.id; Progress.Save(); Cmd.Start(Run.hero, Progress.P.weapon); }); var home = Parts.InkButton(row, Txt.T("end.home"), () => Cmd.Quit()); if (onward == null) again = home; Parts.InkButton(row, Txt.T("end.again"), () => Cmd.Restart()); Kit.Pic(n, "Art/stamp_post_" + (Txt.French ? "fr" : "en"), "stamp lifted-stamp");
        }
        public override void Back() { }
    }
}

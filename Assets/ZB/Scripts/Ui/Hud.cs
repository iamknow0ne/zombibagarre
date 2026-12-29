using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// What the player sees while fighting. Almost nothing: each part shows itself when it matters and steps back when it does not.
namespace ZB.Ui
{
    public partial class Hud
    {
        readonly VisualElement top; float clock, optionsAt; bool numbers = true, hitMarks = true, markers = true, calm;

        // A part that comes forward when woken and fades to `rest` after a while.
        class Part
        {
            public VisualElement e; public float rest, stay, until, a = -1;
            public Part(VisualElement e, float rest, float stay) { this.e = e; this.rest = rest; this.stay = stay; }
            public void Wake(float now) { until = now + stay; }
            public void Tick(float now, float dt, bool on = true)
            {
                float want = !on ? 0 : now < until ? 1 : rest; if (a < 0) a = want;
                float next = Mathf.MoveTowards(a, want, dt * (want > a ? 9 : 1.8f)); if (next == a && e.style.opacity.keyword != StyleKeyword.Null) return;
                a = next; e.style.opacity = a; e.Seen(a > .004f);
            }
        }

        // left: the body
        Part body, effectsPart; Paint health, armour; Label healthText; VisualElement armourRow, focusIcon, dodgeIcon; Ring focusRing, dodgeRing; float seenHealth = -1, seenArmour = -1;
        // right: the hands
        Part hands; readonly HandView[] hand = new HandView[2]; VisualElement throwBox, throwIcon; Label throwCount; int seenThrow = -1;
        // top: the night
        Part night; Label waveText, leftText; Dial dial; int seenWave = -1, seenLeft = -1; float bannerUntil; Label banner, bannerSub; VisualElement bannerBox;
        // middle
        Part combo; Label comboCount, comboWord; Paint comboPaint; int seenStreak; VisualElement promptBox, promptKey; Label promptText; string seenHint = "";
        // warden
        Part warden; Label wardenName, wardenPhase; Paint wardenPaint; VisualElement wardenNotches; int seenPhase;
        // slips and pickups
        VisualElement slips, picks; VisualElement wound, focusVeil; float woundA, veilA;

        public Hud(VisualElement host)
        {
            top = host; var s = UiRoot.Safe;
            wound = Kit.Pic(host, "Art/wound", "fill wound"); focusVeil = Kit.Pic(host, "Art/vignette", "fill veil");
            BuildMarks(host); pinHost = Kit.Div(host, "fill");
            var frame = Kit.Div(host, "fill frame"); frame.style.left = s.x; frame.style.top = s.y; frame.style.right = s.z; frame.style.bottom = s.w;
            BuildNight(frame); BuildBody(frame); BuildHands(frame); BuildMiddle(frame);
            slips = Kit.Div(frame, "slips"); pins = new Pins(pinHost, night.e); Dashboard(frame); Listen(true);
        }
        public void Shut() { Listen(false); }

        void Listen(bool on)
        {
            if (on) { Ev.Note += OnNote; Ev.Pickup += OnPickup; Ev.WaveStart += OnWave; Ev.WaveClear += OnClear; Ev.HeroHurt += OnHurt; Ev.FoeHit += OnFoeHit; Ev.FoeDied += OnFoeDied; Ev.Shot += OnShot; Ev.Weapon += OnWeapon; Ev.BossStart += OnBoss; }
            else { Ev.Note -= OnNote; Ev.Pickup -= OnPickup; Ev.WaveStart -= OnWave; Ev.WaveClear -= OnClear; Ev.HeroHurt -= OnHurt; Ev.FoeHit -= OnFoeHit; Ev.FoeDied -= OnFoeDied; Ev.Shot -= OnShot; Ev.Weapon -= OnWeapon; Ev.BossStart -= OnBoss; }
        }

        // ---------- building ----------
        void BuildNight(VisualElement f)
        {
            var box = Kit.Div(f, "night"); Kit.Pic(box, "Art/soft", "soft"); night = new Part(box, .72f, 5);
            var line = Kit.Div(box, "night-line"); waveText = Kit.Text(line, "", "night-wave"); leftText = Kit.Text(line, "", "night-left");
            dial = new Dial(box);
            bannerBox = Kit.Div(f, "banner"); banner = Kit.Text(bannerBox, "", "banner-text"); bannerSub = Kit.Text(bannerBox, "", "banner-sub"); bannerBox.Seen(false);
            var w = Kit.Div(f, "warden"); warden = new Part(w, 1, 1); var head = Kit.Div(w, "warden-head"); wardenName = Kit.Text(head, "", "warden-name"); wardenPhase = Kit.Text(head, "", "warden-phase");
            wardenPaint = new Paint(w, "warden-paint", true); wardenNotches = Kit.Div(wardenPaint, "notches"); warden.a = 0; w.style.opacity = 0; w.Seen(false);
        }

        void BuildBody(VisualElement f)
        {
            var box = Kit.Div(f, "body"); Kit.Pic(box, "Art/soft", "soft"); body = new Part(box, .42f, 4);
            var icons = Kit.Div(box, "body-icons"); dodgeIcon = Kit.Div(icons, "disc"); dodgeRing = new Ring(dodgeIcon, "fill"); Kit.Icon(dodgeIcon, "dodge", "disc-icon"); focusIcon = Kit.Div(icons, "disc disc-focus"); focusRing = new Ring(focusIcon, "fill"); Kit.Icon(focusIcon, "focus", "disc-icon");
            var bars = Kit.Div(box, "body-bars"); armourRow = Kit.Div(bars, "armour-row"); armour = new Paint(armourRow, "armour"); var line = Kit.Div(bars, "health-row"); healthText = Kit.Text(line, "", "health-text"); health = new Paint(line, "health", true);
            var e = Kit.Div(f, "effects"); effectsPart = new Part(e, 1, 1); picks = Kit.Div(f, "picks");
        }

        class HandView
        {
            public VisualElement box, gun, reload; public Label ammo, magazine; public Paint bar; public string id = null; public int seen = -1, mag = -1; public bool melee;
            public HandView(VisualElement parent, string classes)
            {
                box = Kit.Div(parent, "hand " + classes); gun = Kit.Div(box, "gun hand-gun"); var n = Kit.Div(box, "hand-count"); ammo = Kit.Text(n, "", "ammo"); magazine = Kit.Text(n, "", "magazine");
                reload = Kit.Div(box, "hand-reload"); bar = new Paint(reload, "reload-paint");
            }
        }
        void BuildHands(VisualElement f)
        {
            var box = Kit.Div(f, "hands"); Kit.Pic(box, "Art/soft", "soft"); hands = new Part(box, .5f, 5);
            throwBox = Kit.Div(box, "throw"); throwIcon = Kit.Icon(throwBox, "frag", "throw-icon"); throwCount = Kit.Text(throwBox, "", "throw-count");
            hand[1] = new HandView(box, "hand-left"); hand[0] = new HandView(box, "hand-right");
        }

        void BuildMiddle(VisualElement f)
        {
            var c = Kit.Div(f, "combo"); combo = new Part(c, 0, 3.5f); comboCount = Kit.Text(c, "", "combo-count"); comboWord = Kit.Text(c, "", "combo-word"); comboPaint = new Paint(c, "combo-paint"); combo.a = 0; c.style.opacity = 0; c.Seen(false);
            promptBox = Kit.Div(Kit.Div(f, "prompt-row"), "prompt" + (Nav.Device == "touch" ? " prompt-touch" : "")); Kit.Pic(promptBox, "Art/board", "prompt-back"); promptKey = Kit.Div(promptBox, "prompt-key"); promptText = Kit.Text(promptBox, "", "prompt-text"); promptBox.Seen(false);
        }

        // ---------- each frame ----------
        public void Tick(float dt, bool shown, bool playing)
        {
            top.Seen(shown); if (!shown) return; if (playing) clock += dt;
            if (clock > optionsAt || optionsAt > clock + 1) { optionsAt = clock + .5f; numbers = UiData.ShowNumbers(); hitMarks = UiData.ShowHitMarks(); markers = UiData.ShowMarkers(); calm = UiData.LessMotion(); }
            TickBody(dt); TickHands(dt); TickNight(dt); TickMiddle(dt); TickMarks(dt, playing); pins.Tick(Eye(), markers);
        }
        readonly Pins pins; readonly VisualElement pinHost;

        void TickBody(float dt)
        {
            float h = Run.healthMax > 0 ? Run.health / Run.healthMax : 0; if (Run.health != seenHealth) { seenHealth = Run.health; healthText.Say(Mathf.CeilToInt(Mathf.Max(0, Run.health)).ToString()); body.Wake(clock); }
            if (Run.armour != seenArmour) { seenArmour = Run.armour; body.Wake(clock); }
            health.Set(h); body.e.On("hurt", h < .35f); if (h < .35f) body.Wake(clock);
            armourRow.Seen(Run.armourMax > 0 && Run.armour > .5f); if (Run.armourMax > 0) armour.Set(Run.armour / Run.armourMax);
            if (Run.dodge < .999f || Run.focus < .999f || Run.focusOn) body.Wake(clock);
            dodgeRing.Set(Run.dodge); focusRing.Set(Run.focus); dodgeIcon.On("spent", Run.dodge < .999f); focusIcon.On("spent", Run.focus < .25f && !Run.focusOn); focusIcon.On("lit", Run.focusOn);
            body.Tick(clock, dt); TickEffects();
            float beat = h < .35f ? Mathf.Lerp(1, .35f, h / .35f) * (calm ? 1 : .86f + .14f * Mathf.Sin(clock * 6.2f)) : 0; woundA = Mathf.MoveTowards(woundA, Mathf.Max(beat, woundKick), dt * 4); woundKick = Mathf.MoveTowards(woundKick, 0, dt * 1.6f); Fade(wound, woundA);
            veilA = Mathf.MoveTowards(veilA, Run.focusOn ? 1 : 0, dt * 6); Fade(focusVeil, veilA);
        }
        float woundKick;
        static void Fade(VisualElement e, float a) { bool on = a > .004f; e.Seen(on); if (on && Mathf.Abs(e.style.opacity.value - a) > .003f) e.style.opacity = a; }

        readonly List<(string id, VisualElement e, Ring ring)> effectViews = new List<(string, VisualElement, Ring)>();
        static readonly Dictionary<string, string> effectIcons = new Dictionary<string, string> { ["health"] = "medical", ["overdrive"] = "rounds", ["shield"] = "shield", ["freeze"] = "snow", ["ammo"] = "magazine", ["grenade"] = "bomb", ["double"] = "coins", ["nova"] = "blast" };
        void TickEffects()
        {
            var now = Run.effects; bool same = now.Count == effectViews.Count; for (int i = 0; same && i < now.Count; i++) same = now[i].id == effectViews[i].id;
            if (!same)
            {
                effectsPart.e.Clear(); effectViews.Clear();
                foreach (var f in now) { var d = Kit.Div(effectsPart.e, "disc disc-effect"); var r = new Ring(d, "fill"); Kit.Icon(d, effectIcons.TryGetValue(f.id, out var n) ? n : f.id, "disc-icon"); effectViews.Add((f.id, d, r)); }
            }
            for (int i = 0; i < now.Count; i++) effectViews[i].ring.Set(now[i].total > 0 ? now[i].left / now[i].total : 1);
        }

        void TickHands(float dt)
        {
            Hand(hand[0], Run.right); Hand(hand[1], Run.left); bool any = Run.right != null || Run.left != null;
            if (Run.throwables != seenThrow) { seenThrow = Run.throwables; throwCount.Say(seenThrow.ToString()); throwBox.On("none", seenThrow == 0); hands.Wake(clock); }
            if (throwBox.userData as string != Run.throwable) { throwBox.userData = Run.throwable; Kit.Show(throwIcon, "Icons/" + Run.throwable); }
            if (Run.aiming) hands.Wake(clock); hands.Tick(clock, dt, any);
        }
        void Hand(HandView v, Slot s)
        {
            v.box.Seen(s != null); if (s == null) { v.id = null; return; }
            if (v.id != s.id) { v.id = s.id; Kit.Show(v.gun, "Guns/" + s.id); v.melee = s.magazine <= 1; v.seen = -1; v.box.On("melee", v.melee); hands.Wake(clock); }
            if (v.melee) { v.reload.Seen(false); return; }
            if (v.seen != s.ammo || v.mag != s.magazine) { v.seen = s.ammo; v.mag = s.magazine; v.ammo.Say(s.ammo.ToString()); v.magazine.Say(s.magazine.ToString()); hands.Wake(clock); v.box.On("low", s.ammo <= Mathf.Max(1, s.magazine / 4)); }
            bool r = s.reload >= 0; v.box.On("reloading", r); v.reload.Seen(r); if (r) { v.bar.Set(s.reload); hands.Wake(clock); }
        }

        void TickNight(float dt)
        {
            bool lull = Run.lull > 0, boss = Run.boss && Run.bossMax > 0;
            if (Run.wave != seenWave) { seenWave = Run.wave; waveText.Say(Txt.T("hud.wave", Run.wave)); night.Wake(clock); }
            int left = lull ? -Mathf.CeilToInt(Run.lull) : Run.foesLeft;
            if (left != seenLeft) { seenLeft = left; leftText.Say(lull ? Txt.T("hud.next") + "  " + Txt.Clock(Run.lull) : left == 1 ? Txt.T("hud.left.1") : Txt.T("hud.left", left)); leftText.On("hot", lull && Run.lull <= 5.01f); if (lull || left <= 5) night.Wake(clock); }
            var cam = Eye(); dial.Tick(Run.view == View.Shoulder, cam ? cam.transform.eulerAngles.y : 0, lull ? 1 - Run.lull / 20f : Run.foesTotal > 0 ? 1 - (float)Run.foesLeft / Run.foesTotal : 0, Run.heroBody ? Run.heroBody.transform.position : Vector3.zero, markers);
            night.Tick(clock, dt, Run.wave > 0); if (bannerUntil > 0 && clock > bannerUntil) { bannerUntil = 0; bannerBox.AddToClassList("gone"); }
            warden.Tick(clock, dt, boss); bool under = boss && Run.view == View.Top; warden.e.parent.On("masterbelow", under); if (!boss) return; warden.e.On("under", under);            // seen from above, the top of the picture is where he stands
            wardenName.Say(Txt.Any(Txt.Has("boss." + Run.bossName) ? "boss." + Run.bossName : Run.bossName)); wardenPaint.Set(Run.bossHealth / Run.bossMax);
            if (Run.bossPhase != seenPhase) { seenPhase = Run.bossPhase; wardenPhase.Say(Txt.T("hud.phase", Run.bossPhase)); wardenNotches.Clear(); int n = UiData.BossPhases(); for (int i = 1; i < n; i++) { var k = Kit.Div(wardenNotches, "notch"); k.style.left = Length.Percent(100f * i / n); } if (seenPhase > 1) Kit.Play(wardenPhase, 200, t => wardenPhase.Size(1.8f - .8f * t)); }
        }

        void TickMiddle(float dt)
        {
            if (Run.streak != seenStreak)
            {
                bool up = Run.streak > seenStreak; seenStreak = Run.streak; if (seenStreak >= 5)
                {
                    comboCount.Say("×" + seenStreak); comboWord.Say(seenStreak >= 100 ? Txt.T("hud.combo.100") : seenStreak >= 50 ? Txt.T("hud.combo.50") : seenStreak >= 25 ? Txt.T("hud.combo.25") : seenStreak >= 10 ? Txt.T("hud.combo.10") : ""); combo.e.On("hot", seenStreak >= 25);
                    if (up) { combo.Wake(clock); comboSize = calm ? 1 : 1.22f; }
                }
            }
            if (comboSize > 1) { comboSize = Mathf.MoveTowards(comboSize, 1, dt * 2); comboCount.Size(comboSize); }
            combo.Tick(clock, dt, seenStreak >= 5); comboPaint.Set(UiData.StreakLeft());
            if (promptDevice != Nav.Device) { promptDevice = Nav.Device; seenHint = "\n"; } string hint = Run.hint ?? ""; if (hint == seenHint) return; bool sameWords = seenHint != "" && hint != "" && Head(seenHint) == Head(hint); seenHint = hint; promptBox.Seen(hint != ""); if (hint == "") return;
            // "{use} Open the crate": the word in braces is the action whose key is shown
            string act = "use", words = hint; if (hint[0] == '{') { int e = hint.IndexOf('}'); act = hint.Substring(1, e - 1); words = hint.Substring(e + 1).Trim(); }
            promptKey.Clear(); promptKey.Seen(act != "none"); if (act != "none") Kit.Key(promptKey, act); promptText.Say(Txt.Prompt(words)); if (sameWords) return; Kit.Play(promptBox, 110, t => { promptBox.style.opacity = t; promptBox.Move(0, (1 - t) * 10); });
        }
        static string Head(string s) { int i = s.IndexOf('|'); return i < 0 ? s : s.Substring(0, i); }
        float comboSize = 1; string promptDevice = "";

        // ---------- events ----------
        public void Phase(string now, string was)
        {
            if (was == "menu" || was == "loading" || was == "dead" || was == "won") { slips.Clear(); picks.Clear(); seenHealth = -1; seenWave = -1; seenStreak = 0; }
        }
        void OnWave(int n) { Announce(Txt.T("hud.wave", n), ""); }
        void OnClear(int n) { Announce(Txt.T("hud.cleared"), ""); }
        void OnBoss(Body b) { seenPhase = 0; warden.Wake(clock); }
        void Announce(string big, string small)
        {
            banner.Say(big); bannerSub.Say(small); bannerSub.Seen(small != ""); bannerBox.Seen(true); bannerBox.RemoveFromClassList("gone"); bannerUntil = clock + 2.6f;
            Kit.Play(bannerBox, 180, t => { bannerBox.style.opacity = t; bannerBox.Size(1.12f - .12f * t); }, () => bannerBox.style.opacity = StyleKeyword.Null);
        }
        void OnShot(string id, Vector3 at, Vector3 dir) { hands.Wake(clock); }
        void OnWeapon(string id, string what)
        {
            hands.Wake(clock); if (what != "empty") return;
            var v = hand[1].id == id && hand[1].seen == 0 ? hand[1] : hand[0]; Kit.Play(v.ammo, 160, t => v.ammo.Move(Mathf.Sin(t * 18) * 5 * (1 - t), 0));
        }

        // A thermal slip that comes out of its slot line by line.
        void OnNote(string title, string text)
        {
            int room = UiRoot.Phone ? 0 : 2; while (slips.childCount > room) slips.RemoveAt(0);
            var clip = Kit.Div(slips, "slip-clip"); var s = Kit.Pic(clip, "Art/slip", "slip"); Kit.Text(s, Kit.Ink(Txt.Any(title)), "slip-title"); if (!string.IsNullOrEmpty(text)) Kit.Text(s, Kit.Ink(Txt.Any(text)), "slip-text"); Ev.Ui("print");
            s.RegisterCallbackOnce<GeometryChangedEvent>(_ => Kit.Play(clip, 200, t => clip.style.height = Mathf.Ceil(s.layout.height * t / 9) * 9, () => { s.AddToClassList("out"); clip.style.height = StyleKeyword.Auto; }));      // once out, the slip is as tall as its words, whatever happens to them
            clip.schedule.Execute(() => clip.AddToClassList("gone")).StartingIn(5200); clip.schedule.Execute(clip.RemoveFromHierarchy).StartingIn(5600);
        }

        void OnPickup(string id, Vector3 at)
        {
            while (picks.childCount > 3) picks.RemoveAt(0);
            var p = Kit.Div(picks, "pick"); Kit.Icon(p, effectIcons.TryGetValue(id, out var n) ? n : id, "pick-icon"); Kit.Text(p, Txt.Has("pick." + id) ? Txt.T("pick." + id) : Txt.Any(id), "pick-text");
            Kit.Play(p, 120, t => { p.style.opacity = t; p.Move((1 - t) * -16, 0); }, () => p.style.opacity = StyleKeyword.Null); p.schedule.Execute(() => p.AddToClassList("gone")).StartingIn(2200); p.schedule.Execute(p.RemoveFromHierarchy).StartingIn(2600);
        }

        static Camera eye; static Camera Eye() { if (!eye || !eye.isActiveAndEnabled) eye = Camera.main; return eye; }
    }

    // The tuning dial of a field radio. From above, its needle travels as the wave thins out; over the shoulder it turns into a compass.
    public class Dial : VisualElement
    {
        bool compass; float heading, needle, shown; Vector3 hero; bool foes; float redrawAt;
        readonly Label[] letters = new Label[4]; static readonly string[] fr = { "N", "E", "S", "O" }, en = { "N", "E", "S", "W" };
        public Dial(VisualElement parent)
        {
            AddToClassList("dial"); pickingMode = PickingMode.Ignore; generateVisualContent += Draw; parent.Add(this);
            for (int i = 0; i < 4; i++) { letters[i] = Kit.Text(this, (Txt.French ? fr : en)[i], "dial-letter"); letters[i].Seen(false); }
        }
        public void Tick(bool compass, float heading, float needle, Vector3 hero, bool foes)
        {
            shown = Mathf.Lerp(shown, needle, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 5));
            bool move = compass != this.compass || (compass ? Mathf.Abs(Mathf.DeltaAngle(heading, this.heading)) > .15f || Time.unscaledTime > redrawAt : Mathf.Abs(shown - this.needle) > .001f);
            if (!move) return; this.compass = compass; this.heading = heading; this.needle = shown; this.hero = hero; this.foes = foes; redrawAt = Time.unscaledTime + .1f; MarkDirtyRepaint();
            float w = layout.width; for (int i = 0; i < 4; i++) { float x = At(i * 90, w); bool on = compass && x > 14 && x < w - 14; letters[i].Seen(on); if (on) { letters[i].Move(x - 15, 0); letters[i].style.opacity = Edge(x, w); } }
        }
        float At(float bearing, float w) { return w / 2 + Mathf.DeltaAngle(heading, bearing) / 100f * w; }
        static float Edge(float x, float w) { return Mathf.Clamp01(Mathf.Min(x, w - x) / (w * .16f)); }

        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; float w = contentRect.width, h = contentRect.height, y = h - 2; var ink = resolvedStyle.color; var hot = new Color(1, .29f, .12f);
            void Tick_(float x, float len, float wide, Color k) { float a = Edge(x, w); if (a <= 0) return; k.a *= a; p.strokeColor = new Color(0, 0, 0, .8f * a); p.lineWidth = wide + 3; Line(p, x, y + 1, y - len - 1); p.strokeColor = k; p.lineWidth = wide; Line(p, x, y, y - len); }
            if (compass)
            {
                for (int b = 0; b < 360; b += 10) { float x = At(b, w); if (x > 0 && x < w) Tick_(x, b % 90 == 0 ? 0 : b % 30 == 0 ? 10 : 6, 1.6f, ink); }
                if (foes) foreach (var f in Run.foeSpots) { var d = f - hero; float x = At(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, w), far = new Vector2(d.x, d.z).magnitude; if (x > 0 && x < w && far < 45) Tick_(x, Mathf.Lerp(18, 7, far / 45), 3, hot); }
                foreach (var m in Marks.all) { if (!(m.main || m.live || m.person)) continue; var d = m.at - hero; float x = At(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, w); if (x > 0 && x < w) Tick_(x, m.main ? 22 : 15, 4, m.live ? new Color(1, .55f, .2f) : new Color(.97f, .82f, .46f)); }
                Tick_(w / 2, 4, 2, ink); return;
            }
            for (int i = 0; i <= 40; i++) Tick_(w * i / 40f, i % 10 == 0 ? 13 : i % 5 == 0 ? 9 : 5, 1.6f, ink);
            float nx = Mathf.Lerp(w * .14f, w * .86f, needle); Tick_(nx, h - 6, 3, hot);
        }
        static void Line(Painter2D p, float x, float a, float b) { p.BeginPath(); p.MoveTo(new Vector2(x, a)); p.LineTo(new Vector2(x, b)); p.Stroke(); }
    }
}

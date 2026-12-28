using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Small parts every page is made of.
namespace ZB.Ui
{
    public static class Kit
    {
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        public static Texture2D Tex(string path)
        {
            if (pictures.TryGetValue(path, out var t)) return t;
            return pictures[path] = Resources.Load<Texture2D>("Ui/" + path);
        }

        static T Add<T>(VisualElement parent, T e, string classes) where T : VisualElement
        {
            foreach (var c in classes.Split(' ')) if (c != "") e.AddToClassList(c);
            e.pickingMode = PickingMode.Ignore; e.focusable = false; parent?.Add(e); return e;
        }

        public static VisualElement Div(VisualElement parent, string classes = "") { return Add(parent, new VisualElement(), classes); }

        public static Label Text(VisualElement parent, string text, string classes)
        {
            var l = Add(parent, new Label(text), classes); l.enableRichText = false; return l;
        }

        // Ticket printers have no curly apostrophe, and the mono font's is easily read as an accent.
        public static string Ink(string s) { return s.Replace('\u2019', '\''); }

        // A picture, coloured by -unity-background-image-tint-color in the style sheet.
        public static VisualElement Pic(VisualElement parent, string path, string classes)
        {
            var e = Add(parent, new VisualElement(), classes); Show(e, path); return e;
        }
        public static void Show(VisualElement e, string path)
        {
            var t = Tex(path); e.style.backgroundImage = t ? new StyleBackground(t) : new StyleBackground(StyleKeyword.None);
        }
        public static VisualElement Icon(VisualElement parent, string name, string classes = "") { return Pic(parent, "Icons/" + name, "icon " + classes); }
        public static VisualElement Gun(VisualElement parent, string id, string classes = "") { return Pic(parent, "Guns/" + id, "gun " + classes); }

        // Something that can be chosen with any device. Hover, arrows and pad all land on the same "on" state.
        public static VisualElement Press(VisualElement e, Action act, Action<int> adjust = null, Action seen = null)
        {
            e.AddToClassList("can"); e.pickingMode = PickingMode.Position; e.userData = new Choice { act = act, adjust = adjust, seen = seen };
            e.RegisterCallback<PointerEnterEvent>(ev => { if (ev.pointerType != "touch") Nav.Point(e); });
            e.RegisterCallback<ClickEvent>(ev => { Nav.Point(e); Nav.Submit(); });
            return e;
        }

        // The key, button or finger that does something, drawn as the thing itself.
        public static VisualElement Key(VisualElement parent, string act, string classes = "")
        {
            string dev = Nav.Device; var e = Div(parent, "key " + classes);
            if (dev == "touch") { e.AddToClassList("key-touch"); if (Tex("Icons/" + act)) Icon(e, act, "key-icon"); return e; }
            string s = UiData.KeyName(act, dev);
            if (s.StartsWith("@")) { e.AddToClassList(s.StartsWith("@mouse") || s.StartsWith("@dpad") || s == "@stick" ? "key-bare" : "key-round"); Icon(e, s.Substring(1), "key-icon"); }
            else { e.AddToClassList(dev == "gamepad" && s.Length == 1 ? "key-round" : dev == "gamepad" ? "key-pill" : "key-cap"); Text(e, s, "key-text"); }
            return e;
        }

        // Key and what it does, side by side, for the foot of a page. It can also be clicked or tapped.
        public static VisualElement Hint(VisualElement parent, string act, string words, Action press)
        {
            var e = Div(parent, "hint"); if (Nav.Device != "touch") Key(e, act); Text(e, words, "hint-text");
            e.pickingMode = PickingMode.Position; e.RegisterCallback<ClickEvent>(_ => press?.Invoke()); return e;
        }

        // An enamel street sign with the page's name on it.
        public static VisualElement Plate(VisualElement parent, string text)
        {
            var e = Pic(parent, "Art/plate", "plate"); Text(e, text, "plate-text"); return e;
        }

        // Label ....... value, as on a printed form
        public static Label Row(VisualElement parent, string label, string value, string classes = "")
        {
            var r = Div(parent, "row " + classes); Text(r, label, "row-label"); r.Add(new Dots()); return Text(r, value, "row-value");
        }

        public static ScrollView Scroll(VisualElement parent, string classes)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic, mouseWheelScrollSize = 60 };
            foreach (var c in ("scroll " + classes).Split(' ')) if (c != "") s.AddToClassList(c);
            s.focusable = false; s.verticalScroller.focusable = false; s.verticalScroller.slider.focusable = false; parent.Add(s); return s;
        }

        // Runs f over `ms` with a quick start and a soft stop. Returns nothing to hold on to: the element's own scheduler owns it.
        public static void Play(VisualElement e, int ms, Action<float> f, Action done = null)
        {
            if (UiData.LessMotion() || ms <= 0) { f(1); done?.Invoke(); return; }
            f(0); long start = -1; IVisualElementScheduledItem item = null; float t0 = Time.unscaledTime;
            item = e.schedule.Execute(() =>
            {
                if (start < 0) start = 1;
                float t = Mathf.Clamp01((Time.unscaledTime - t0) * 1000 / ms); f(1 - (1 - t) * (1 - t) * (1 - t));
                if (t >= 1) { item.Pause(); done?.Invoke(); }
            }).Every(1);
        }
        public static void Move(this VisualElement e, float x, float y) { e.style.translate = new Translate(x, y); }
        public static void Turn(this VisualElement e, float degrees) { e.style.rotate = new Rotate(degrees); }
        public static void Size(this VisualElement e, float s) { e.style.scale = new Scale(new Vector2(s, s)); }
        public static void On(this VisualElement e, string c, bool on) { if (e.ClassListContains(c) != on) e.EnableInClassList(c, on); }
        public static void Seen(this VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }
        public static void Say(this Label l, string s) { if (l.text != s) l.text = s; }
    }

    public class Choice { public Action act, seen; public Action<int> adjust; }

    // Dotted leader of a printed form.
    public class Dots : VisualElement
    {
        public Dots() { AddToClassList("dots"); pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; var r = contentRect; p.fillColor = resolvedStyle.color;
            for (float x = r.width - 3; x > 4; x -= 7) { p.BeginPath(); p.Arc(new Vector2(x, r.height - 3), 1.1f, 0, 360); p.Fill(); }
        }
    }

    // A strip of paint that is wiped away from one end: health, progress, statistics.
    public class Paint : VisualElement
    {
        readonly VisualElement clip, fill, lost, lostClip; float shown = -1, lag = -1;
        public Paint(VisualElement parent, string classes, bool withLoss = false)
        {
            foreach (var c in ("paint " + classes).Split(' ')) AddToClassList(c);
            pickingMode = PickingMode.Ignore; Kit.Div(this, "paint-bed");
            if (withLoss) { lostClip = Kit.Div(this, "paint-clip"); lost = Kit.Pic(lostClip, "Art/strip", "paint-lost"); }
            clip = Kit.Div(this, "paint-clip"); fill = Kit.Pic(clip, "Art/strip", "paint-fill"); parent.Add(this);
            RegisterCallback<GeometryChangedEvent>(_ => { float w = resolvedStyle.width; fill.style.width = w; if (lost != null) lost.style.width = w; });
        }
        public void Set(float v)
        {
            v = Mathf.Clamp01(v); if (Mathf.Abs(v - shown) > .0015f) { shown = v; clip.style.width = Length.Percent(v * 100); }
            if (lostClip == null) return;
            float to = v >= lag || lag < 0 ? v : Mathf.MoveTowards(lag, v, Time.unscaledDeltaTime * .35f);
            if (to != lag) { lag = to; lostClip.style.width = Length.Percent(lag * 100); }
        }
    }

    // A thin ring that fills clockwise from the top.
    public class Ring : VisualElement
    {
        float v = 1; public float thick = 3;
        public Ring(VisualElement parent, string classes) { foreach (var c in ("ring " + classes).Split(' ')) AddToClassList(c); pickingMode = PickingMode.Ignore; generateVisualContent += Draw; parent.Add(this); }
        public void Set(float x) { x = Mathf.Clamp01(x); if (Mathf.Abs(x - v) < .004f) return; v = x; MarkDirtyRepaint(); }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; var r = contentRect; float R = Mathf.Min(r.width, r.height) / 2 - thick / 2 - 1; if (R <= 0) return; p.lineWidth = thick; var col = resolvedStyle.color;
            p.strokeColor = new Color(0, 0, 0, .55f); p.BeginPath(); p.Arc(r.center, R, 0, 360); p.Stroke();
            if (v <= 0) return; p.strokeColor = col; p.BeginPath(); p.Arc(r.center, R, -90, -90 + 360 * v); p.Stroke();
        }
    }
}

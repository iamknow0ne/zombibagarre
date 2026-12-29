using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UIElements;
using Finger = UnityEngine.InputSystem.EnhancedTouch.Touch;

// Thumbs on glass. Left thumb walks, right thumb aims and shoots; round buttons sit on an arc the right thumb can reach.
// Reads fingers directly (no interface events in between) and writes UiData.Touch.
namespace ZB.Ui
{
    public partial class TouchPad
    {
        class Stick
        {
            public VisualElement e, knob; public Vector2 home, centre, value; public int finger = -1; public float r;
            public void Place(Vector2 c) { centre = c; e.style.width = e.style.height = r * 2; e.Move(c.x - r, c.y - r); knob.style.width = knob.style.height = r * .86f; Knob(); }
            public void Knob() { float k = r * .57f; knob.Move(r + value.x * r * .62f - r * .43f, r - value.y * r * .62f - r * .43f); }
        }
        class Button { public string act; public VisualElement e; public Label note; public Ring ring; public Vector2 at; public float r; public int finger = -1; }

        readonly VisualElement host; readonly Stick move, aim; readonly List<Button> buttons = new List<Button>(); bool on, wasShoulder; float alpha = -1;

        public TouchPad(VisualElement host)
        {
            this.host = host; host.Seen(false); move = Make("stick-move"); aim = Make("stick-aim"); foreach (var a in new[] { "dodge", "throw", "reload", "swap", "focus", "fire", "use", "view", "map", "pause", "hook" }) Add(a); Layout();
        }
        Stick Make(string c) { var s = new Stick { e = Kit.Div(host, "stick " + c) }; s.knob = Kit.Div(s.e, "knob"); return s; }
        void Add(string act)
        {
            var b = new Button { act = act, e = Kit.Div(host, "tap tap-" + act) }; Kit.Icon(b.e, act == "use" ? "crate" : act, "tap-icon"); if (act == "dodge" || act == "focus" || act == "reload") b.ring = new Ring(b.e, "fill"); if (act == "throw") b.note = Kit.Text(b.e, "", "tap-note"); buttons.Add(b);
        }

        // Everything hangs off the right stick's centre, so it scales and moves as one hand-shaped group.
        void Layout()
        {
            var size = UiRoot.Size; var safe = UiRoot.Safe; float k = UiData.StickSize(), q = UiData.ButtonSize(), r = 52 * k, m = 20; bool shoulder = Run.view == View.Shoulder; wasShoulder = shoulder;
            float low = size.y - safe.w - m - r - (UiRoot.Tall ? 18 : 4); move.r = aim.r = r; move.home = new Vector2(safe.x + m + r, low); aim.home = new Vector2(size.x - safe.z - m - r, low); move.Place(move.home); aim.Place(aim.home);
            float far = r + 40 * q; void Arc(string act, float degrees, float dist, float rad) { float a = degrees * Mathf.Deg2Rad; Put(act, aim.home + new Vector2(-Mathf.Cos(a), -Mathf.Sin(a)) * dist, rad * q); }
            Arc("dodge", 2, far, 27); Arc("throw", 41, far + 2, 24); Arc("reload", 80, far, 24); Arc("swap", 24, far + 58 * q, 20); Arc("focus", 57, far + 58 * q, 20); Arc("hook", 92, far + 60 * q, 24); Arc("fire", 122, far, 28); Get("fire").e.Seen(shoulder);
            Put("use", new Vector2(size.x / 2, size.y - safe.w - (UiRoot.Tall ? 255 : 33)), 58); Put("pause", new Vector2(size.x - safe.z - 22, safe.y + 24), 20); Put("view", UiRoot.Tall ? new Vector2(size.x - safe.z - 22, safe.y + 76) : new Vector2(size.x - safe.z - 70, safe.y + 24), 20); Put("map", UiRoot.Tall ? new Vector2(size.x - safe.z - 22, safe.y + 128) : new Vector2(size.x - safe.z - 118, safe.y + 24), 20);
        }
        void Put(string act, Vector2 at, float r) { var b = Get(act); b.at = at; b.r = r; b.e.style.width = b.e.style.height = r * 2; b.e.Move(at.x - r, at.y - r); }
        Button Get(string act) { return buttons.Find(b => b.act == act); }

        public void Tick(bool use)
        {
            UiData.Touch.pressed.Clear(); if (use != on) { on = use; host.Seen(on); if (on) { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); Layout(); } else { Release(move); Release(aim); UiData.Touch.fire = UiData.Touch.aiming = false; UiData.Touch.move = UiData.Touch.aim = Vector2.zero; } }
            if (!on) return; bool shoulder = Run.view == View.Shoulder; if (shoulder != wasShoulder) Layout(); float a = UiData.TouchAlpha(); if (a != alpha) { alpha = a; host.style.opacity = a; }
            Get("hook").e.Seen(UiData.Hook() == 1); var useButton = Get("use"); useButton.e.Seen(!string.IsNullOrEmpty(Run.hint) && !Run.hint.StartsWith("{none}")); Get("dodge").ring.Set(Run.dodge); Get("focus").ring.Set(Run.focus); Get("focus").e.On("lit", Run.focusOn); var s = Run.right; bool blade = s != null && s.magazine <= 1; Get("reload").e.Seen(!blade); if (s != null && !blade) Get("reload").ring.Set(s.reload >= 0 ? s.reload : (float)s.ammo / Mathf.Max(1, s.magazine)); Get("throw").note.Say(Run.throwables.ToString());

            AtTheWheel();      // Drive/HudDrive.cs
            foreach (var f in Finger.activeTouches)
            {
                var p = new Vector2(f.screenPosition.x / UiRoot.Scale, UiRoot.Size.y - f.screenPosition.y / UiRoot.Scale); int id = f.touchId;
                if (f.began) Down(p, id); else if (f.ended) Up(id); else { if (move.finger == id) Drag(move, p); if (aim.finger == id) { if (shoulder) Look(f); else Drag(aim, p); } }
            }
            if (Finger.activeTouches.Count == 0) { if (move.finger >= 0) Release(move); if (aim.finger >= 0) Release(aim); foreach (var b in buttons) Free(b); }
            if (Get("use").finger >= 0) UiData.Touch.pressed.Add("use"); UiData.Touch.move = move.value; UiData.Touch.aim = aim.value; UiData.Touch.fire = shoulder ? Get("fire").finger >= 0 : aim.value.magnitude > .3f; UiData.Touch.aiming = shoulder ? aim.finger >= 0 && Get("fire").finger >= 0 : aim.value.magnitude > .1f;
        }

        void Down(Vector2 p, int id)
        {
            Button best = null; float d0 = 14; foreach (var b in buttons) { if (b.e.resolvedStyle.display == DisplayStyle.None) continue; float d = (p - b.at).magnitude - b.r; if (d < d0) { d0 = d; best = b; } }
            if (best != null) { best.finger = id; best.e.AddToClassList("down"); UiData.Touch.pressed.Add(best.act); if (best.act == "fire" && aim.finger < 0) { aim.finger = id; aim.value = Vector2.zero; } if (best.act == "pause") Cmd.Pause(); if (best.act == "view") Cmd.SwitchView(Run.view == View.Top ? "shoulder" : "top"); return; }
            // a stick comes to the thumb, as long as it stays near its corner
            if (p.x < UiRoot.Size.x * .45f && move.finger < 0) Grab(move, p, id); else if (p.x > UiRoot.Size.x * .5f && aim.finger < 0) Grab(aim, p, id);
        }
        static void Grab(Stick s, Vector2 p, int id) { s.finger = id; s.e.AddToClassList("down"); s.Place(s.home + Vector2.ClampMagnitude(p - s.home, s.r * 1.4f)); Drag(s, p); }
        static void Drag(Stick s, Vector2 p) { var v = (p - s.centre) / (s.r * .62f); v.y = -v.y; s.value = Vector2.ClampMagnitude(v, 1); if (s.value.magnitude < .12f) s.value = Vector2.zero; s.Knob(); }
        void Look(Finger f) { aim.value = Vector2.ClampMagnitude(f.delta / UiRoot.Scale / (14f * Mathf.Clamp(Time.unscaledDeltaTime * 60, .5f, 4)), 1); aim.Knob(); }   // shoulder view: the thumb drags the camera
        static void Release(Stick s) { s.finger = -1; s.value = Vector2.zero; s.e.RemoveFromClassList("down"); s.Place(s.home); }
        static void Free(Button b) { if (b.finger < 0) return; b.finger = -1; b.e.RemoveFromClassList("down"); }
        void Up(int id) { if (move.finger == id) Release(move); if (aim.finger == id) Release(aim); foreach (var b in buttons) if (b.finger == id) Free(b); }
    }
}

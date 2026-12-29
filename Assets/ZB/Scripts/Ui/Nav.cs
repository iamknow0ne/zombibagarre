using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// Moves through menus with keyboard, pad, mouse or finger. One element is "on" at a time, whatever the device.
namespace ZB.Ui
{
    public static class Nav
    {
        public static VisualElement Cur { get; private set; }
        public static string Device => string.IsNullOrEmpty(Run.device) ? "keyboard" : Run.device;
        static readonly List<VisualElement> all = new List<VisualElement>();
        static float again; static Vector2Int held; static int quietUntil;

        // The first choice of a page that has just opened.
        public static void Begin(VisualElement e) { Cur?.RemoveFromClassList("on"); Cur = null; if (e != null) Point(e, false); quietUntil = Time.frameCount + 2; }

        public static void Point(VisualElement e, bool sound = true)
        {
            if (e == null || e == Cur) return;
            Cur?.RemoveFromClassList("on"); Cur = e; e.AddToClassList("on"); (e.userData as Choice)?.seen?.Invoke();
            if (sound && Time.frameCount > quietUntil) Ev.Ui("hover");
        }

        public static void Submit()
        {
            if (Cur?.userData is Choice c && c.act != null) c.act();
        }

        public static void Tick(Page page)
        {
            var root = page?.Top; if (root == null) { Cur = null; return; } Sniff(); if (Time.frameCount <= quietUntil) return;      // the press that opened a page must not also act on it
            if (Cur != null && (Cur.panel == null || !root.Contains(Cur))) { Cur = null; }
            bool deaf = GameDev.deaf; var kb = deaf ? null : Keyboard.current; var pad = deaf ? null : Gamepad.current;
            bool ok = Hit(kb, Key.Enter) || Hit(kb, Key.NumpadEnter) || Hit(kb, Key.Space) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool back = Hit(kb, Key.Escape) || Hit(kb, Key.Backspace) || (pad != null && (pad.buttonEast.wasPressedThisFrame || (page.PauseCloses && pad.startButton.wasPressedThisFrame)));
            bool extra = Hit(kb, Key.R) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
            int tab = Hit(kb, Key.E) || Hit(kb, Key.PageDown) || (pad != null && pad.rightShoulder.wasPressedThisFrame) ? 1 : Hit(kb, Key.Q) || Hit(kb, Key.PageUp) || (pad != null && pad.leftShoulder.wasPressedThisFrame) ? -1 : 0;
            if (back) { page.Back(); return; }
            if (tab != 0) { page.Tab(tab); return; }
            if (extra) { page.Extra(); return; }
            if (ok) { if (Cur == null) First(root); else Submit(); return; }
            var d = Direction(kb, pad); if (d == Vector2Int.zero) { held = d; return; }
            if (d != held) { held = d; again = Time.unscaledTime + .36f; } else if (Time.unscaledTime < again) return; else again = Time.unscaledTime + .085f;
            Go(root, d);
        }

        static bool Hit(Keyboard kb, Key k) { return kb != null && kb[k].wasPressedThisFrame; }

        static Vector2Int Direction(Keyboard kb, Gamepad pad)
        {
            int x = 0, y = 0;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) x--; if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) x++;
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) y--; if (kb.downArrowKey.isPressed || kb.sKey.isPressed) y++;
            }
            if (pad != null && x == 0 && y == 0)
            {
                var v = pad.dpad.ReadValue(); if (v == Vector2.zero) { v = pad.leftStick.ReadValue(); if (v.magnitude < .55f) v = Vector2.zero; }
                if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) x = v.x > 0 ? 1 : -1; else if (v.y != 0) y = v.y > 0 ? -1 : 1;
            }
            return new Vector2Int(x, x != 0 ? 0 : y);
        }

        public static void First(VisualElement root) { Gather(root); if (all.Count > 0) Point(all[0]); }

        static void Gather(VisualElement root)
        {
            all.Clear(); root.Query<VisualElement>(className: "can").ForEach(e => { if (Shown(e, root)) all.Add(e); });
        }
        static bool Shown(VisualElement e, VisualElement root)
        {
            if (e.ClassListContains("off")) return false;
            for (var p = e; p != null; p = p.parent) { if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) return false; if (p == root) break; }
            return true;
        }

        // The nearest choice in that direction: distance along it, plus a stiff price for sliding sideways.
        public static void Go(VisualElement root, Vector2Int d)
        {
            if (Cur == null) { First(root); return; }
            if (d.x != 0 && Cur.userData is Choice c && c.adjust != null) { c.adjust(d.x); return; }
            Gather(root); var from = Cur.worldBound; VisualElement best = null; float cost = float.MaxValue;
            foreach (var e in all)
            {
                if (e == Cur) continue; var r = e.worldBound; Vector2 v = r.center - from.center; float along = v.x * d.x + v.y * d.y; if (along < 4) continue;
                // overlap on the other axis counts as straight ahead
                float side = d.x != 0 ? Mathf.Max(0, Mathf.Max(r.yMin - from.yMax, from.yMin - r.yMax)) + Mathf.Abs(v.y) * .25f : Mathf.Max(0, Mathf.Max(r.xMin - from.xMax, from.xMin - r.xMax)) + Mathf.Abs(v.x) * .25f;
                float edge = d.x > 0 ? r.xMin - from.xMax : d.x < 0 ? from.xMin - r.xMax : d.y > 0 ? r.yMin - from.yMax : from.yMin - r.yMax;
                float k = Mathf.Max(edge, 0) + along * .2f + side * 2.6f; if (k < cost) { cost = k; best = e; }
            }
            if (best == null) return; Point(best);
            for (var p = best.parent; p != null && p != root.parent; p = p.parent) if (p is ScrollView s) { s.ScrollTo(best); break; }
        }

        // While a menu is open the game may not be reading input, so the device in use is noticed here too.
        static void Sniff()
        {
            if (GameDev.deaf) return; var pad = Gamepad.current; string now = null;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed) now = "touch";
            else if (pad != null && pad.wasUpdatedThisFrame && (pad.leftStick.ReadValue().magnitude > .4f || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.dpad.ReadValue() != Vector2.zero || pad.startButton.isPressed)) now = "gamepad";
            else if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4)) now = "keyboard";
            if (now != null && now != Run.device) Run.device = now;
        }
    }
}

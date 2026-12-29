using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;

// One place where keyboard, mouse, pads, touch and the bot become the same thing: a move, a look, an aim and a set of buttons.
// Keys are physical (Key.W is the key above S on every keyboard), so AZERTY and QWERTY both work untouched.
namespace ZB
{
    // What the player can ask for.
    public enum Do { Up, Down, Left, Right, Fire, Aim, Dodge, Sprint, Reload, Melee, Throw, NextThrow, Focus, Interact, NextWeapon, PrevWeapon, LastWeapon, OffHand, View, Side, Pause, Map, Hook }

    // Fill one of these every frame to play the game from somewhere else: touch controls, the bot, a replay.
    public sealed class Feed
    {
        public Vector2 move;            // -1..1
        public Vector2 look;            // degrees this frame, right and up
        public Vector2 aim;             // from above: where to point, like a right stick
        public ulong held;              // one bit for each Do
        public bool alone;              // true: real devices are ignored
        public string device = "touch";
        public void Hold(Do a, bool on) { if (on) held |= 1ul << (int)a; else held &= ~(1ul << (int)a); }
        public void Clear() { move = look = aim = Vector2.zero; held = 0; }
    }

    public static class Controls
    {
        const int Mouse0 = 1000, Pad0 = 2000;
        static readonly int count = Enum.GetValues(typeof(Do)).Length;

        // ---------- this frame ----------
        public static Vector2 move, look, stick, pointer;     // stick: right stick or touch aim. pointer: pixels
        public static bool usesPointer = true;                // aiming with the mouse rather than a stick
        public static float zoomWheel; public static int weaponKey = -1;   // 0..9 when a number was pressed
        public static Feed feed; public static bool leftTriggerFires;   // two guns or a blade: the aim button strikes instead
        static ulong held, before;
        static readonly float[] pressedAt = new float[count]; static float clock;      // does not run through a hitch: a press is not lost because the picture stood still
        static bool aimLatch, sprintLatch;
        static float lookHeld;

        public static bool Held(Do a) { return (held >> (int)a & 1) != 0; }
        public static bool Down(Do a) { return Held(a) && (before >> (int)a & 1) == 0; }
        public static bool Released(Do a) { return !Held(a) && (before >> (int)a & 1) != 0; }
        // A press is remembered until it is used, so nothing asked for during another move is lost.
        public static bool Wants(Do a, float window = .28f) { return clock - pressedAt[(int)a] <= window; }
        public static void Used(Do a) { pressedAt[(int)a] = -9; }
        public static bool Take(Do a, float window = .28f) { if (!Wants(a, window)) return false; Used(a); return true; }
        public static void Forget() { for (int i = 0; i < count; i++) pressedAt[i] = -9; aimLatch = sprintLatch = false; }

        // ---------- bindings ----------
        struct Bind { public int a, b, pad; }
        static readonly Bind[] binds = new Bind[count];
        static readonly Bind[] defaults = new Bind[count];

        static int K(Key k) { return (int)k; }
        static int M(int button) { return Mouse0 + button; }
        static int G(GamepadButton b) { return Pad0 + (int)b; }
        static void Default(Do a, int k, int k2, int pad) { defaults[(int)a] = new Bind { a = k, b = k2, pad = pad }; }

        static Controls()
        {
            Default(Do.Up, K(Key.W), K(Key.UpArrow), 0); Default(Do.Down, K(Key.S), K(Key.DownArrow), 0);
            Default(Do.Left, K(Key.A), K(Key.LeftArrow), 0); Default(Do.Right, K(Key.D), K(Key.RightArrow), 0);
            Default(Do.Fire, M(0), 0, G(GamepadButton.RightTrigger)); Default(Do.Aim, M(1), 0, G(GamepadButton.LeftTrigger));
            Default(Do.Dodge, K(Key.Space), 0, G(GamepadButton.South)); Default(Do.Sprint, K(Key.LeftShift), 0, G(GamepadButton.LeftStick));
            Default(Do.Reload, K(Key.R), 0, G(GamepadButton.West)); Default(Do.Melee, K(Key.F), M(2), G(GamepadButton.RightShoulder));
            Default(Do.Throw, K(Key.G), M(4), G(GamepadButton.LeftShoulder)); Default(Do.NextThrow, K(Key.T), 0, G(GamepadButton.DpadUp));
            Default(Do.Focus, K(Key.C), M(3), G(GamepadButton.East)); Default(Do.Interact, K(Key.E), 0, G(GamepadButton.North));
            Default(Do.NextWeapon, K(Key.RightBracket), M(6), G(GamepadButton.DpadRight)); Default(Do.PrevWeapon, 0, M(5), 0);
            Default(Do.LastWeapon, K(Key.Q), 0, 0); Default(Do.OffHand, K(Key.B), 0, G(GamepadButton.DpadLeft));
            Default(Do.View, K(Key.V), 0, G(GamepadButton.RightStick)); Default(Do.Side, K(Key.X), 0, G(GamepadButton.DpadDown));
            Default(Do.Pause, K(Key.Escape), K(Key.P), G(GamepadButton.Start));
            Default(Do.Map, K(Key.M), 0, G(GamepadButton.Select));
            Default(Do.Hook, K(Key.Z), 0, 0);
            ResetKeys(false); Forget();
        }

        public static string Label(Do a)
        {
            switch (a)
            {
                case Do.Up: return "Move forward"; case Do.Down: return "Move back"; case Do.Left: return "Move left"; case Do.Right: return "Move right";
                case Do.Aim: return "Aim, or fire the left gun"; case Do.Melee: return "Strike, or finish a staggered foe"; case Do.Throw: return "Throw (hold to see the arc)";
                case Do.NextThrow: return "Next throwable"; case Do.NextWeapon: return "Next weapon"; case Do.PrevWeapon: return "Previous weapon"; case Do.LastWeapon: return "Last weapon used";
                case Do.OffHand: return "Second gun"; case Do.View: return "Switch camera"; case Do.Side: return "Swap shoulder"; default: return a.ToString();
            }
        }

        public static void ResetKeys(bool tell = true) { Array.Copy(defaults, binds, count); if (tell) { Settings.Changed("keys"); Progress.Save(); } }
        public static bool IsDefault(Do a) { return binds[(int)a].Equals(defaults[(int)a]); }
        public static string Write(Do a) { var b = binds[(int)a]; return b.a + " " + b.b + " " + b.pad; }
        public static void Parse(string action, string text)
        {
            if (!Enum.TryParse(action, out Do a) || string.IsNullOrEmpty(text)) return;
            var p = text.Split(' '); if (p.Length == 3 && int.TryParse(p[0], out int x) && int.TryParse(p[1], out int y) && int.TryParse(p[2], out int z)) binds[(int)a] = new Bind { a = x, b = y, pad = z };
        }
        // Other actions that share a key or a pad button with this one. Empty when there is no conflict.
        public static List<Do> Conflicts(Do a)
        {
            var l = new List<Do>(); var m = binds[(int)a];
            for (int i = 0; i < count; i++)
            {
                if (i == (int)a) continue; var o = binds[i];
                if (Same(m.a, o.a) || Same(m.a, o.b) || Same(m.b, o.a) || Same(m.b, o.b) || Same(m.pad, o.pad)) l.Add((Do)i);
            }
            return l;
        }
        static bool Same(int x, int y) { return x != 0 && x == y; }

        // Waits for the next key, button or pad button and gives it to this action. Escape cancels. slot: 0 first key, 1 second key.
        public static bool Listening => listenFor.HasValue;
        static Do? listenFor; static int listenSlot; static Action<bool> listenDone; static int listenFrame;
        public static void Listen(Do a, int slot, Action<bool> done) { listenFor = a; listenSlot = slot; listenDone = done; listenFrame = Time.frameCount; }

        static void Capture()
        {
            if (Time.frameCount <= listenFrame + 1) return;
            var a = listenFor.Value; int code = 0;
            var kb = Keyboard.current; if (kb != null) { if (kb.escapeKey.wasPressedThisFrame) { Finish(false); return; } foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) { code = K(k.keyCode); break; } }
            for (int i = 0; i < 7 && code == 0; i++) if (Pressed(M(i))) code = M(i);
            if (code == 0 && Gamepad.current != null) foreach (GamepadButton b in Enum.GetValues(typeof(GamepadButton))) if (Gamepad.current[b].wasPressedThisFrame) { code = G(b); break; }
            if (code == 0) return;
            ref var m = ref binds[(int)a]; if (code >= Pad0) m.pad = code; else if (listenSlot == 0) m.a = code; else m.b = code;
            Finish(true);
        }
        static void Finish(bool ok) { var d = listenDone; listenFor = null; listenDone = null; if (ok) { Settings.Changed("keys"); Progress.Save(); } d?.Invoke(ok); }

        // ---------- names on screen ----------
        public static string Name(int code)
        {
            if (code == 0) return "";
            if (code >= Pad0) return PadName((GamepadButton)(code - Pad0));
            if (code >= Mouse0) return new[] { "Left mouse", "Right mouse", "Middle mouse", "Mouse back", "Mouse forward", "Wheel up", "Wheel down" }[Mathf.Clamp(code - Mouse0, 0, 6)];
            var kb = Keyboard.current; string n = kb != null ? kb[(Key)code]?.displayName : null; return string.IsNullOrEmpty(n) ? ((Key)code).ToString() : n;
        }
        static string PadName(GamepadButton b)
        {
            bool sony = Gamepad.current is DualShockGamepad;
            switch (b)
            {
                case GamepadButton.South: return sony ? "Cross" : "A"; case GamepadButton.East: return sony ? "Circle" : "B";
                case GamepadButton.West: return sony ? "Square" : "X"; case GamepadButton.North: return sony ? "Triangle" : "Y";
                case GamepadButton.LeftShoulder: return sony ? "L1" : "LB"; case GamepadButton.RightShoulder: return sony ? "R1" : "RB";
                case GamepadButton.LeftTrigger: return sony ? "L2" : "LT"; case GamepadButton.RightTrigger: return sony ? "R2" : "RT";
                case GamepadButton.LeftStick: return sony ? "L3" : "LS"; case GamepadButton.RightStick: return sony ? "R3" : "RS";
                case GamepadButton.Start: return sony ? "Options" : "Menu"; case GamepadButton.Select: return sony ? "Create" : "View";
                case GamepadButton.DpadUp: return "Up"; case GamepadButton.DpadDown: return "Down"; case GamepadButton.DpadLeft: return "Left"; default: return "Right";
            }
        }
        // Raw code of what is bound: 0 nothing, below 1000 a Key, 1000 on a mouse button, 2000 on a pad button.
        public static int CodeOf(Do a, bool pad) { var b = binds[(int)a]; return pad ? b.pad : b.a != 0 ? b.a : b.b; }
        // For prompts: the button of the device in hand.
        // On touch a button has no name, only a picture: that is what the notes speak of.
        static string Drawn(Do a) { bool fr = Ui.Txt.French; return a == Do.Dodge ? fr ? "Le coureur" : "The runner" : a == Do.View ? fr ? "la caméra" : "the camera" : a == Do.Focus ? fr ? "L’œil" : "The eye" : a == Do.Melee ? fr ? "le poing" : "the fist" : null; }
        public static string Prompt(Do a) { if (Run.device == "touch" && Drawn(a) is string drawn) return drawn; var b = binds[(int)a]; return Run.device == "gamepad" ? Name(b.pad) : Name(b.a != 0 ? b.a : b.b); }
        public static string NameOf(Do a)
        {
            var b = binds[(int)a]; string s = Name(b.a); if (b.b != 0) s += (s == "" ? "" : ", ") + Name(b.b); if (b.pad != 0) s += (s == "" ? "" : ", ") + Name(b.pad); return s;
        }

        // ---------- reading ----------
        static bool Pressed(int code)
        {
            if (code == 0) return false;
            if (code >= Pad0) { var g = Gamepad.current; if (g == null) return false; var b = g[(GamepadButton)(code - Pad0)]; return b.isPressed || b.wasPressedThisFrame; }
            if (code >= Mouse0)
            {
                var m = Mouse.current; if (m == null) return false; int i = code - Mouse0;
                if (i == 5) return m.scroll.ReadValue().y > .01f; if (i == 6) return m.scroll.ReadValue().y < -.01f;
                ButtonControl b = i == 0 ? m.leftButton : i == 1 ? m.rightButton : i == 2 ? m.middleButton : i == 3 ? m.backButton : m.forwardButton; return b.isPressed || b.wasPressedThisFrame;
            }
            var kb = Keyboard.current; if (kb == null) return false; var k = kb[(Key)code]; return k.isPressed || k.wasPressedThisFrame;
        }

        // Called once at the start of every frame, before anything moves.
        public static void Read(bool aiming)
        {
            before = held; ulong now = 0; move = look = stick = Vector2.zero; weaponKey = -1;
            if (listenFor.HasValue) { Capture(); held = 0; return; }
            if (!GameDev.deaf && (feed == null || !feed.alone)) ReadDevices(ref now, aiming);
            if (feed != null) ReadFeed(ref now);
            held = now; if (leftTriggerFires) aimLatch = false; else Latch(Do.Aim, "aimHold", ref aimLatch); Latch(Do.Sprint, "sprintHold", ref sprintLatch);
            clock += Mathf.Min(Time.unscaledDeltaTime, .034f); for (int i = 0; i < count; i++) if (Down((Do)i)) pressedAt[i] = clock;
            move = Vector2.ClampMagnitude(move, 1); if (sprintLatch && move.sqrMagnitude < .02f) sprintLatch = false; if (Held(Do.Fire) || Held(Do.Aim)) sprintLatch = false;
        }

        static ulong raw;
        static void Latch(Do a, string setting, ref bool on)
        {
            ulong bit = 1ul << (int)a; bool real = (held & bit) != 0, was = (raw & bit) != 0; raw = real ? raw | bit : raw & ~bit;
            bool toggles = Settings.Get(setting) > .5f || a == Do.Sprint && Run.device == "gamepad";
            if (!toggles) { on = false; return; }
            if (real && !was) on = !on;
            held = on ? held | bit : held & ~bit;
        }

        static void ReadDevices(ref ulong now, bool aiming)
        {
            for (int i = 0; i < count; i++) if (Pressed(binds[i].a) || Pressed(binds[i].b) || Pressed(binds[i].pad)) now |= 1ul << i;
            Vector2 keys = new Vector2((now >> (int)Do.Right & 1) - (float)(now >> (int)Do.Left & 1), (now >> (int)Do.Up & 1) - (float)(now >> (int)Do.Down & 1));
            move = keys.sqrMagnitude > 1 ? keys.normalized : keys;
            ReadMouse(aiming); ReadPad(aiming);
            var kb = Keyboard.current; if (kb == null) return;
            for (int i = 0; i < 10; i++) if (kb[Key.Digit1 + i].wasPressedThisFrame) weaponKey = i;
            if (kb.anyKey.wasPressedThisFrame) Run.device = "keyboard";
        }

        static void ReadMouse(bool aiming)
        {
            var m = Mouse.current; if (m == null) return;
            var d = m.delta.ReadValue(); pointer = m.position.ReadValue(); pointer = new Vector2(Mathf.Clamp(pointer.x, 0, Screen.width), Mathf.Clamp(pointer.y, 0, Screen.height)); zoomWheel = m.scroll.ReadValue().y;
            if (d.sqrMagnitude > 4 || m.leftButton.wasPressedThisFrame) { Run.device = "keyboard"; usesPointer = true; }
            float k = .055f * Settings.Get("mouse") * (aiming ? Settings.Get("mouseAim") : 1);
            look = new Vector2(d.x * k, d.y * k * (Settings.On("mouseInvert") ? -1 : 1));
        }

        static void ReadPad(bool aiming)
        {
            var g = Gamepad.current; if (g == null) return;
            Vector2 l = Dead(g.leftStick.ReadUnprocessedValue(), Settings.Get("deadMove")), r = Dead(g.rightStick.ReadUnprocessedValue(), Settings.Get("deadLook"));
            if (l.sqrMagnitude > .01f) move = l;
            stick = r;
            if (l.sqrMagnitude + r.sqrMagnitude > .06f || AnyPadButton(g)) { Run.device = "gamepad"; usesPointer = false; }
            if (Run.device != "gamepad") return;
            // Slow and exact near the centre, quick at the edge, quicker still when held there.
            float mag = r.magnitude; lookHeld = mag > .94f ? Mathf.Min(1, lookHeld + Time.unscaledDeltaTime / .45f) : 0;
            float curve = mag > 0 ? (mag * mag * .75f + mag * .25f) / mag : 0, speed = (aiming ? 105 * Settings.Get("stickAim") / .55f : 195 + 95 * lookHeld) * Settings.Get("stick");
            var v = r * (curve * speed * Time.unscaledDeltaTime);
            look += new Vector2(v.x, v.y * .68f * (Settings.On("stickInvert") ? -1 : 1));
        }
        static Vector2 Dead(Vector2 v, float zone) { float m = v.magnitude; return m <= zone ? Vector2.zero : v / m * Mathf.Min(1, (m - zone) / (.96f - zone)); }
        static bool AnyPadButton(Gamepad g)
        {
            return g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed || g.leftTrigger.isPressed || g.rightTrigger.isPressed || g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.startButton.isPressed;
        }

        static void ReadFeed(ref ulong now)
        {
            now |= feed.held; if (feed.move.sqrMagnitude > 0) move = feed.move; look += feed.look; if (feed.aim.sqrMagnitude > .001f) stick = feed.aim;
            if (feed.alone || feed.held != 0 || feed.move.sqrMagnitude > 0) { Run.device = feed.device; usesPointer = false; }
        }
    }
}

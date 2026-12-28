using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Utilities;

// What the hands feel: motors for every pad, trigger resistance and the light bar for DualSense (after Gloamreach's Pad.cs).
namespace ZB.Play
{
    // Trigger resistance in the DualSense's own terms: ten zones along the pull.
    public struct Trigger
    {
        public byte[] bytes;
        static Trigger Of(params byte[] v) { var r = new byte[11]; Array.Copy(v, r, Mathf.Min(v.Length, 11)); return new Trigger { bytes = r }; }
        static int Strength(int f) { return Mathf.Clamp(Mathf.RoundToInt(f * Settings.Get("triggers")), 0, 8); }
        public static readonly Trigger Off = Of(0x05);

        // A click that gives way, like a trigger breaking. start 2..7, end start+1..8.
        public static Trigger Break(int start, int end, int force)
        {
            force = Strength(force); if (force < 1) return Off;
            start = Mathf.Clamp(start, 2, 7); end = Mathf.Clamp(end, start + 1, 8); int zones = 1 << start | 1 << end;
            return Of(0x25, (byte)zones, (byte)(zones >> 8), (byte)(force - 1));
        }
        // A buzz from one point on: automatic fire, flame.
        public static Trigger Buzz(int from, int force, int hertz)
        {
            force = Strength(force); if (force < 1) return Off;
            uint z = 0; int zones = 0; for (int i = from; i < 10; i++) { z |= (uint)(force - 1) << (3 * i); zones |= 1 << i; }
            return Of(0x26, (byte)zones, (byte)(zones >> 8), (byte)z, (byte)(z >> 8), (byte)(z >> 16), (byte)(z >> 24), 0, 0, (byte)hertz);
        }
    }

    public sealed class Rumble
    {
        struct Pulse { public float t, length, low, high; }
        readonly List<Pulse> pulses = new List<Pulse>(16);
        Trigger left = Trigger.Off, right = Trigger.Off; string leftKey = "", rightKey = "";
        Color bar = Color.blue; byte[] last; float next, keep; int sequence; Gamepad pad; InputDevice sized; int reportSize;
        public static float Low, High;          // for tests: what the motors were last told

        public void Play(float low, float high, float ms)
        {
            if (Run.device != "gamepad" || pulses.Count > 12) return;
            pulses.Add(new Pulse { length = ms / 1000f, low = low, high = high });
        }

        // Standing resistance for the guns in hand; rebuilt only when it changes.
        public void Hold(WeaponDef r, WeaponDef l, bool firingR, bool firingL, bool dry)
        {
            Set(ref right, ref rightKey, r, firingR && !dry); Set(ref left, ref leftKey, l, firingL && !dry);
        }
        static void Set(ref Trigger t, ref string key, WeaponDef w, bool firing)
        {
            bool buzz = w != null && firing && (w.interval < .2f || w.id == "arc"); string k = w == null ? "" : w.id;
            if (key == k && t.bytes != null && (t.bytes[0] == 0x26) == buzz) return;
            key = k; t = w == null ? Trigger.Off : buzz ? Trigger.Buzz(w.trigFrom, w.trigForce, w.buzz) : Trigger.Break(w.trigFrom, Mathf.Max(w.trigTo, w.trigFrom + 1), w.trigForce);
        }

        public void Tick(bool paused)
        {
            float dt = Time.unscaledDeltaTime, low = 0, high = 0;
            for (int i = pulses.Count - 1; i >= 0; i--)
            {
                var p = pulses[i]; p.t += dt; if (p.t >= p.length) { pulses.RemoveAt(i); continue; }
                pulses[i] = p; float fade = Mathf.Pow(1 - p.t / p.length, 1.5f); low = Mathf.Max(low, p.low * fade); high = Mathf.Max(high, p.high * fade);
            }
            float g = paused ? 0 : Settings.Get("rumble"); Low = Mathf.Clamp01(low * g); High = Mathf.Clamp01(high * g);
            var now = Gamepad.current; if (now != pad) { pad = now; last = null; } if (now == null || Run.device != "gamepad") return;
            if ((next -= dt) > 0) return; next = .012f;
            float health = Run.health / Mathf.Max(1, Run.healthMax); bar = Settings.On("light") ? Color.Lerp(new Color(.8f, .05f, .02f), new Color(.1f, .35f, .25f), health) : Color.black;
#if (UNITY_EDITOR || UNITY_STANDALONE) && !ZB_WEB
            if (now is DualSenseGamepadHID sense) { Send(sense, paused); return; }
#endif
            now.SetMotorSpeeds(Low, High);
        }

        public void Quiet()
        {
            pulses.Clear(); Low = High = 0; left = right = Trigger.Off; leftKey = rightKey = ""; last = null; if (pad == null) return;
#if (UNITY_EDITOR || UNITY_STANDALONE) && !ZB_WEB
            if (pad is DualSenseGamepadHID sense) { Send(sense, true); return; }
#endif
            pad.ResetHaptics();
        }

#if (UNITY_EDITOR || UNITY_STANDALONE) && !ZB_WEB
        [Serializable] class Caps { public int outputReportSize; }
        // Over Bluetooth the report is longer, numbered and signed.
        bool Bluetooth(InputDevice d)
        {
            if (d != sized) { sized = d; try { reportSize = JsonUtility.FromJson<Caps>(d.description.capabilities).outputReportSize; } catch (ArgumentException) { reportSize = 48; } }
            return reportSize > 64;
        }

        void Send(DualSenseGamepadHID d, bool rest)
        {
            var b = Common(Low, High, rest ? Trigger.Off : left, rest ? Trigger.Off : right, bar); keep += .012f;
            bool same = last != null && keep < 1; for (int i = 0; same && i < 47; i++) same = b[i] == last[i];
            if (same) return; keep = 0; last = b; Write(d, Report(b, Bluetooth(d), sequence++));
        }

        // The 47 bytes both kinds of report share.
        static byte[] Common(float low, float high, Trigger l, Trigger r, Color c)
        {
            var b = new byte[47]; b[0] = 0x0F; b[1] = 0x14; b[2] = (byte)(high * 255); b[3] = (byte)(low * 255);
            Array.Copy(r.bytes ?? Trigger.Off.bytes, 0, b, 10, 11); Array.Copy(l.bytes ?? Trigger.Off.bytes, 0, b, 21, 11);
            b[38] = 2; b[41] = 2; b[44] = (byte)(c.r * 255); b[45] = (byte)(c.g * 255); b[46] = (byte)(c.b * 255); return b;
        }
        static uint Crc(byte[] d, int n)
        {
            uint c = Step(0xFFFFFFFF, 0xA2); for (int i = 0; i < n; i++) c = Step(c, d[i]); return ~c;
        }
        static uint Step(uint c, byte x) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? c >> 1 ^ 0xEDB88320 : c >> 1; return c; }
        static byte[] Report(byte[] common, bool bt, int seq)
        {
            if (!bt) { var u = new byte[48]; u[0] = 2; Array.Copy(common, 0, u, 1, 47); return u; }
            var r = new byte[78]; r[0] = 0x31; r[1] = (byte)((seq & 15) << 4); r[2] = 0x10; Array.Copy(common, 0, r, 3, 47);
            uint c = Crc(r, 74); for (int i = 0; i < 4; i++) r[74 + i] = (byte)(c >> 8 * i); return r;
        }
        static unsafe void Write(InputDevice d, byte[] r)
        {
            int head = InputDeviceCommand.BaseCommandSize; byte* p = stackalloc byte[head + r.Length]; var c = (InputDeviceCommand*)p;
            *c = new InputDeviceCommand(new FourCC('H', 'I', 'D', 'O'), head + r.Length); for (int i = 0; i < r.Length; i++) p[head + i] = r[i];
            d.ExecuteCommand(ref *c);
        }
#endif
    }
}

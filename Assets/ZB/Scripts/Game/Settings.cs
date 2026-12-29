using System;
using System.Collections.Generic;
using UnityEngine;

// Every option in one list. The interface draws its pages from Settings.All, group by group; key bindings are entries of type "binding".
namespace ZB
{
    public sealed class Entry
    {
        public string id, name, text = "", group, type;     // type: "toggle" "slider" "choice" "binding"
        public float min, max = 1, step = 1, def, value; public string unit = "";
        public string[] choices;                            // for "choice": value is an index
        public Do action;                                   // for "binding"
        public string Shown => type == "toggle" ? (value > .5f ? "On" : "Off") : type == "choice" ? choices[Mathf.Clamp((int)value, 0, choices.Length - 1)]
            : type == "binding" ? Controls.NameOf(action) : value.ToString(step < 1 ? "0.0#" : "0") + unit;
    }

    public static class Settings
    {
        public static readonly List<Entry> All = new List<Entry>();
        public static readonly string[] Groups = { "Game", "Camera", "Mouse and keyboard", "Controller", "Picture", "Sound", "Comfort", "Interface", "Keys" };
        public static Action<string> Changed = delegate { };          // id of what changed
        static readonly Dictionary<string, Entry> byId = new Dictionary<string, Entry>();

        static Settings()
        {
            const string game = "Game", cam = "Camera", mouse = "Mouse and keyboard", pad = "Controller", pic = "Picture", snd = "Sound", ease = "Comfort";
            Pick("difficulty", "Difficulty", "How strong and how bold the infected are. Applies to the next run.", game, 1, "Curfew", "Quarantine", "State of siege", "Last night");
            Flip("sandbox", "Everything unlocked", "All weapons, throwables and survivors, whatever your level.", game, false);
            Flip("autofire", "Automatic fire", "Shoots the nearest target in reach when you are not aiming yourself.", game, false);
            Flip("tips", "Tips", "Short explanations the first time something matters.", game, true);

            Pick("view", "Starting view", "Switch at any moment while playing.", cam, 0, "From above", "Over the shoulder");
            Slide("fov", "Field of view", "Over the shoulder, in degrees.", cam, 50, 75, 1, 58, "°");
            Slide("zoom", "Height from above", "How far the camera stands in the view from above.", cam, .85f, 1.25f, .05f, 1, "x");
            Pick("turn", "Direction from above", "Keep your heading to the nearest quarter turn when you switch, or always face north.", cam, 0, "Keeps your heading", "Always north");
            Pick("side", "Shoulder", "Which shoulder the camera looks over at the start.", cam, 0, "Right", "Left");

            Slide("mouse", "Mouse speed", "", mouse, .2f, 3, .05f, 1, "x");
            Slide("mouseAim", "Mouse speed while aiming", "", mouse, .2f, 1.5f, .05f, .65f, "x");
            Flip("mouseInvert", "Invert vertical", "", mouse, false);
            Pick("aimHold", "Aiming", "", mouse, 0, "Hold", "Toggle");
            Pick("sprintHold", "Sprinting", "", mouse, 0, "Hold", "Toggle");

            Slide("stick", "Camera speed", "", pad, .3f, 2.5f, .05f, 1, "x");
            Slide("stickAim", "Camera speed while aiming", "", pad, .2f, 1.5f, .05f, .55f, "x");
            Flip("stickInvert", "Invert vertical", "", pad, false);
            Slide("deadMove", "Left stick dead zone", "", pad, .05f, .4f, .01f, .16f);
            Slide("deadLook", "Right stick dead zone", "", pad, .05f, .4f, .01f, .12f);
            Slide("assist", "Aim assist", "Steadies the aim near a target on a controller or a touch screen. 0 turns it off.", pad, 0, 1, .05f, .7f);
            Slide("rumble", "Vibration", "", pad, 0, 1, .05f, .8f);
            Slide("triggers", "Trigger resistance", "DualSense only.", pad, 0, 1, .05f, 1);
            Flip("light", "Controller light", "Shows your health on the light bar.", pad, true);

            Pick("quality", "Quality", "", pic, 1, "Performance", "Balanced", "High");
            Slide("brightness", "Brightness", "", pic, -1, 1, .05f, 0);
            Flip("motionBlur", "Motion blur", "", pic, true);
            Flip("grain", "Film grain", "", pic, true);
            Slide("gore", "Blood", "", pic, 0, 1, .25f, 1);

            Slide("volume", "Overall volume", "", snd, 0, 1, .05f, .9f);
            Slide("music", "Music", "", snd, 0, 1, .05f, .7f);
            Slide("effects", "Effects", "", snd, 0, 1, .05f, 1);
            Slide("ambience", "Ambience", "", snd, 0, 1, .05f, .8f);
            Slide("voices", "Voices", "", snd, 0, 1, .05f, 1);

            Slide("shake", "Camera shake", "0 turns it off.", ease, 0, 1, .05f, .8f);
            Flip("sway", "Camera sway", "Breathing and weight in the view over the shoulder.", ease, true);
            Flip("hitstop", "Impact pauses", "Time catches for an instant when a blow lands.", ease, true);
            Slide("textSize", "Text size", "", ease, .8f, 1.6f, .1f, 1, "x");
            Flip("flashes", "Bright flashes", "", ease, true);
            Flip("focusFx", "Focus effects", "Picture and sound changes while time is slowed.", ease, true);

            // Obeyed by the interface; kept here so that everything is saved in one place.
            const string ui = "Interface"; Flip("autoreload", "Reload when empty", "", game, true); Flip("numbers", "Damage numbers", "", ui, true); Flip("hitmark", "Hit marks", "", ui, true); Flip("markers", "Threats out of view", "", ui, true); Flip("tinnitus", "Ringing after blasts", "", snd, true); Flip("fullscreen", "Full screen", "", pic, true);
            Slide("uiscale", "Interface size", "", ui, .8f, 1.3f, .05f, 1); Flip("contrast", "Stronger contrast", "", ui, false); Flip("motion", "Less motion", "", ui, false); Slide("sticksize", "Stick size", "", ui, .7f, 1.5f, .05f, 1); Slide("buttonsize", "Button size", "", ui, .7f, 1.5f, .05f, 1); Slide("touchalpha", "Button opacity", "", ui, .2f, 1, .05f, .8f);

            foreach (Do a in Enum.GetValues(typeof(Do))) if (a != Do.Hook || Play.Rooftops.on) Add(new Entry { id = "key." + a, name = Controls.Label(a), group = "Keys", type = "binding", action = a });
        }

        static void Add(Entry e) { e.value = e.def; All.Add(e); byId[e.id] = e; }
        static void Flip(string id, string name, string text, string group, bool on) { Add(new Entry { id = id, name = name, text = text, group = group, type = "toggle", def = on ? 1 : 0 }); }
        static void Slide(string id, string name, string text, string group, float min, float max, float step, float def, string unit = "") { Add(new Entry { id = id, name = name, text = text, group = group, type = "slider", min = min, max = max, step = step, def = def, unit = unit }); }
        static void Pick(string id, string name, string text, string group, int def, params string[] choices) { Add(new Entry { id = id, name = name, text = text, group = group, type = "choice", def = def, max = choices.Length - 1, choices = choices }); }

        public static Entry Find(string id) { return byId.TryGetValue(id, out var e) ? e : null; }
        public static float Get(string id) { return byId[id].value; }
        public static bool On(string id) { return byId[id].value > .5f; }
        public static void Set(string id, float v)
        {
            var e = Find(id); if (e == null || e.type == "binding") return;
            v = Mathf.Clamp(e.step > 0 ? Mathf.Round((v - e.min) / e.step) * e.step + e.min : v, e.min, e.max);
            if (Mathf.Approximately(v, e.value)) return;
            e.value = v; Changed(id); Progress.Save();
        }
        // One step left or right, for a pad or arrow keys. Choices and toggles wrap round.
        public static void Nudge(string id, int dir)
        {
            var e = Find(id); if (e == null || e.type == "binding") return;
            float v = e.value + dir * e.step; if (e.type != "slider") v = v > e.max ? e.min : v < e.min ? e.max : v;
            Set(id, v);
        }
        public static void Reset(string group)
        {
            foreach (var e in All) if (e.group == group && e.type != "binding") Set(e.id, e.def);
            if (group == "Keys") Controls.ResetKeys();
        }

        // ---------- save file ----------
        public static void Take(Profile p)
        {
            foreach (var s in p.settings) { var e = Find(s.k); if (e != null && e.type != "binding") e.value = Mathf.Clamp(s.v, e.min, e.max); }
            Controls.ResetKeys(false); foreach (var b in p.binds) Controls.Parse(b.k, b.v);
            Changed("");
        }
        public static void Give(Profile p)
        {
            p.settings.Clear(); foreach (var e in All) if (e.type != "binding" && !Mathf.Approximately(e.value, e.def)) p.settings.Add(new Pair { k = e.id, v = e.value });
            p.binds.Clear(); foreach (Do a in Enum.GetValues(typeof(Do))) if (!Controls.IsDefault(a)) p.binds.Add(new BindPair { k = a.ToString(), v = Controls.Write(a) });
        }
    }
}

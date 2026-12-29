using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using ZB.Play;
using ZB.Ui;

// The interface's questions, answered by the game. One list of settings: the game's, under the interface's names.
namespace ZB.Joined
{
    public sealed partial class Join
    {
        static readonly HashSet<string> women = new HashSet<string> { "saint", "vesper" }; static List<Setting> options;
        static readonly string[] levels = { "story", "standard", "hard", "nightmare" };

        static void PlugUi()
        {
            options = null; UiData.Heroes = HeroList; UiData.Guns = GunList; UiData.Skills = SkillList; UiData.Attributes = TraitList; UiData.Points = () => Progress.Points; UiData.Learn = Progress.Learn; UiData.Raise = Progress.Raise;
            UiData.Settings = () => options ??= Options(); UiData.ResetSettings = () => { foreach (var g in Settings.Groups) Settings.Reset(g); };
            UiData.Difficulties = () => levels; UiData.SetDifficulty = d => { Run.difficulty = d; Settings.Set("difficulty", Array.IndexOf(levels, d)); };
            UiData.LastHero = () => Progress.P.hero; UiData.LastGun = () => Progress.P.weapon; UiData.Best = () => new Records { wave = Progress.P.bestWave, kills = Progress.P.kills };
            UiData.Hook = () => Play.Rooftops.on && Hero.I && Hero.I.Alive && Hero.I.hookReady ? 1 : 0; UiData.HookAt = () => Hero.I.hookAt.land; UiData.Height = () => Run.view == View.Top && Hero.I && Hero.I.Alive && Hero.I.OnRoof ? Play.Rooftops.Above(Hero.I.Pos) : 0;
            UiData.Lore = LoreList; UiData.Rerolls = () => Match.rerolls; UiData.Reroll = () => Match.Pick(-1); UiData.StreakLeft = () => Match.StreakLeft; UiData.BossPhases = () => 2;
            UiData.Spread = Spread; UiData.AimPoint = () => Hero.I && Run.view == View.Top && Run.device != "keyboard" ? Hero.I.aimPoint : (Vector3?)null;
            var usual = UiData.KeyName; UiData.KeyName = (act, device) => KeyName(act, device, usual);
        }

        static List<HeroInfo> HeroList() { var l = new List<HeroInfo>(); foreach (var s in Survivors.All) l.Add(new HeroInfo { id = s.id, level = Progress.Level, locked = Survivors.LockOf(s.id) != "", she = women.Contains(s.id) }); return l; }
        // The dossier fills up with what the player has really met.
        static List<LoreInfo> LoreList()
        {
            var l = new List<LoreInfo>(); var p = Progress.P; void Add(string group, string id, string picture, bool known) { l.Add(new LoreInfo { group = group, id = id, picture = picture, unseen = !known && !Settings.On("sandbox") }); }
            Add("town", "lore.town", "town", true); foreach (var who in new[] { "mara", "lenoir", "nocturne" }) Add("town", "lore." + who, who, Progress.Saw(who)); if (Campaign.Playable("port-des-cendres")) Add("town", "lore.port", "town", p.towns.Contains("port-des-cendres")); Add("town", "lore.lamps", "town", p.runs >= 2 || p.bestWave >= 3); Add("town", "lore.cordon", "town", p.bestWave >= 4);
            foreach (var s in Survivors.All) Add("people", "hero." + s.id, "hero_" + s.id, Survivors.LockOf(s.id) == "");
            foreach (var f in new[] { "walker", "runner", "spitter", "brute", "armored", "volatile" }) Add("foes", "foe." + f, "foe_" + f, Progress.Saw(f)); foreach (var b in new[] { "warden", "dredger", "bloom", "cinder" }) Add("wardens", "boss." + b, "boss_" + b, Progress.Saw(b)); return l;
        }
        static List<GunInfo> GunList()
        {
            var l = new List<GunInfo>();
            foreach (var w in Arsenal.All)
            {
                // Mastery belongs to a run: in the menu every gun is as it leaves the crate.
                float m = Hero.I ? Hero.I.mastery[w.index] : 0; int t = Arsenal.TierFor(m); var d = Arsenal.At(w.id, t);
                l.Add(new GunInfo { id = w.id, melee = w.melee, locked = Progress.WeaponLock(w.id) != "", damage = d.damage * Mathf.Max(1, d.pellets), rate = 1 / d.interval, reach = d.range, reload = d.reload, magazine = d.magazine, tier = t, mastery = m, tierFrom = Arsenal.MasterySteps[t], tierTo = Arsenal.MasterySteps[Mathf.Min(3, t + 1)] });
            }
            return l;
        }
        static List<SkillInfo> SkillList() { var l = new List<SkillInfo>(); foreach (var s in Skills.All) l.Add(new SkillInfo { id = s.id, branch = s.branch, parent = s.parent, icon = s.icon, level = s.level, cost = s.cost, learned = Progress.P.skills.Contains(s.id) }); return l; }
        static List<AttrInfo> TraitList() { var l = new List<AttrInfo>(); foreach (var a in Skills.Attributes) l.Add(new AttrInfo { id = a.id, max = a.max, value = Progress.AttributeOf(a.id) }); return l; }
        static float Spread()
        {
            var g = Hero.I ? Hero.I.hands[0] : null; if (g == null || g.def.melee) return .012f; if (Run.view == View.Top) return (g.def.spread + g.bloom) * .35f + .003f;     // from above the marks frame a body, they do not cover it
            return (g.def.spread + g.bloom) * (Run.aiming ? .45f : 1) + (Hero.I.velocity.sqrMagnitude > 9 ? .008f : 0);
        }

        // ---------- keys ----------
        static readonly Dictionary<string, Do> acts = new Dictionary<string, Do>
        {
            ["fire"] = Do.Fire, ["aim"] = Do.Aim, ["reload"] = Do.Reload, ["dodge"] = Do.Dodge, ["throw"] = Do.Throw, ["swap"] = Do.NextWeapon, ["focus"] = Do.Focus, ["view"] = Do.View, ["use"] = Do.Interact, ["melee"] = Do.Melee, ["sprint"] = Do.Sprint,
            ["nextthrow"] = Do.NextThrow, ["last"] = Do.LastWeapon, ["offhand"] = Do.OffHand, ["side"] = Do.Side, ["map"] = Do.Map, ["hook"] = Do.Hook, ["up"] = Do.Up, ["down"] = Do.Down, ["left"] = Do.Left, ["right"] = Do.Right,
        };
        static string KeyName(string act, string device, Func<string, string, string> usual)
        {
            if (!acts.TryGetValue(act, out var a)) return usual(act, device); int code = Controls.CodeOf(a, device == "gamepad"); if (code == 0) return usual(act, device);
            if (code >= 1000 && code < 1003) return code == 1000 ? "@mouse_l" : code == 1001 ? "@mouse_r" : "@mouse_m";
            if (code >= 2000 && UiData.Playstation) switch ((GamepadButton)(code - 2000)) { case GamepadButton.South: return "@ps_x"; case GamepadButton.East: return "@ps_o"; case GamepadButton.West: return "@ps_s"; case GamepadButton.North: return "@ps_t"; }
            if (code == 2000 + (int)GamepadButton.DpadUp) return "@dpad_u"; if (code == 2000 + (int)GamepadButton.DpadDown) return "@dpad_d";
            string n = Controls.Name(code); return Txt.French && n == "Space" ? "Espace" : n.Length < 3 ? n.ToUpperInvariant() : n;
        }

        // ---------- settings ----------
        static List<Setting> Options()
        {
            var l = new List<Setting>
            {
                new Setting { group = "play", id = "language", kind = SettingKind.Choice, choices = new[] { "English", "Français" }, max = 1, step = 1, unit = "", get = () => Txt.Lang, set = v => { Txt.Lang = Mathf.RoundToInt(v); UiRoot.Rebuild(); } },
                new Setting { group = "play", id = "view", kind = SettingKind.Choice, choices = new[] { "opt.view.0", "opt.view.1" }, max = 1, step = 1, get = () => Hero.I ? (int)Run.view : Settings.Get("view"), set = v => { Settings.Set("view", v); if (Hero.I) Cmd.SwitchView(v < .5f ? "top" : "shoulder"); } },
            };
            Flip(l, "play", "tips", "autoreload", "autofire", "numbers", "hitmark", "markers", "sandbox"); Slide(l, "play", "aimassist", "assist");
            l.Add(new Setting { group = "play", id = "gore", kind = SettingKind.Choice, choices = new[] { "opt.gore.0", "opt.gore.1", "opt.gore.2" }, max = 2, step = 1, get = () => Mathf.Round(Settings.Get("gore") * 2), set = v => Settings.Set("gore", v / 2) });
            Pick(l, "view", "quality", 3); l.Add(new Setting { group = "view", id = "brightness", kind = SettingKind.Slider, get = () => Settings.Get("brightness") * .5f + .5f, set = v => Settings.Set("brightness", v * 2 - 1) });
            Slide(l, "view", "fov", "fov", "°"); Slide(l, "view", "zoom", "zoom"); Pick(l, "view", "turn", 2); Pick(l, "view", "side", 2); Flip(l, "view", "fullscreen", "motionBlur", "grain");
            Slide(l, "sound", "master", "volume"); foreach (var s in new[] { "effects", "voices", "ambience", "music" }) Slide(l, "sound", s, s); Flip(l, "sound", "tinnitus");
            Slide(l, "controls", "sensitivity", "mouse"); Slide(l, "controls", "mouseAim", "mouseAim"); Slide(l, "controls", "stick", "stick"); Slide(l, "controls", "stickAim", "stickAim");
            l.Add(new Setting { group = "controls", id = "inverty", kind = SettingKind.Toggle, step = 1, get = () => Settings.Get("mouseInvert"), set = v => { Settings.Set("mouseInvert", v); Settings.Set("stickInvert", v); } });
            Pick(l, "controls", "aimHold", 2); Pick(l, "controls", "sprintHold", 2); Slide(l, "controls", "vibration", "rumble"); Slide(l, "controls", "triggers", "triggers"); Slide(l, "controls", "deadMove", "deadMove"); Slide(l, "controls", "deadLook", "deadLook"); Flip(l, "controls", "light");
            foreach (var a in acts) { var act = a.Key; var what = a.Value; l.Add(new Setting { group = "controls", id = "key." + act, kind = SettingKind.Key, keyName = () => UiData.KeyName(act, Run.device == "gamepad" ? "gamepad" : "keyboard"), listen = done => Controls.Listen(what, 0, done) }); }
            Slide(l, "touch", "sticksize", "sticksize"); Slide(l, "touch", "buttonsize", "buttonsize"); Slide(l, "touch", "touchalpha", "touchalpha");
            Slide(l, "access", "uiscale", "uiscale"); Slide(l, "access", "shake", "shake"); Flip(l, "access", "contrast", "motion", "sway", "hitstop", "flashes", "focusFx"); return l;
        }
        static void Slide(List<Setting> l, string group, string id, string mine, string unit = "%") { var e = Settings.Find(mine); l.Add(new Setting { group = group, id = id, kind = SettingKind.Slider, min = e.min, max = e.max, step = e.step, unit = unit, get = () => e.value, set = v => Settings.Set(mine, v) }); }
        static void Flip(List<Setting> l, string group, params string[] ids) { foreach (var id in ids) { var e = Settings.Find(id); l.Add(new Setting { group = group, id = id, kind = SettingKind.Toggle, step = 1, get = () => e.value, set = v => Settings.Set(e.id, v) }); } }
        static void Pick(List<Setting> l, string group, string id, int n)
        {
            var c = new string[n]; for (int i = 0; i < n; i++) c[i] = "opt." + id + "." + i; var e = Settings.Find(id); l.Add(new Setting { group = group, id = id, kind = SettingKind.Choice, choices = c, max = n - 1, step = 1, get = () => e.value, set = v => Settings.Set(id, v) });
        }

        // Words the interface does not have yet. They go into its own table.
        static void Words()
        {
            Txt.Has(""); if (!(typeof(Txt).GetField("table", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) is Dictionary<string, string[]> t)) return;
            var file = Resources.Load<TextAsset>("Join/words"); if (!file) return; foreach (var line in file.text.Split('\n')) { var c = line.Trim('\r').Split('\t'); if (c.Length == 3) t[c[0]] = new[] { c[1].Replace("\\n", "\n"), Txt.Spaces(c[2].Replace("\\n", "\n")) }; }
        }
    }
}

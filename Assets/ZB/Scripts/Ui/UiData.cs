using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// What the interface needs to know beyond Contracts.cs. Everything here is a plain delegate with sample values behind it:
// the game replaces the ones it can answer, in any order, and the pages show the truth from then on.
// Words are looked up by id in Resources/Ui/strings.txt ("gun.<id>", "skill.<id>", "hero.<id>", "foe.<id>", "card.<id>").
namespace ZB.Ui
{
    public class HeroInfo { public string id; public bool locked; public int level = 1; public bool she; }
    public class GunInfo
    {
        public string id; public bool melee, locked;
        public float damage, rate, reach, reload;   // hit points, blows a second, metres, seconds
        public int magazine, tier;                  // tier 0..3
        public float mastery, tierFrom, tierTo;     // points earned, and the span of the current tier
    }
    public class SkillInfo { public string id, branch, parent, icon; public int level, cost; public bool learned; }
    public class AttrInfo { public string id; public int value, max = 20; }
    public class LoreInfo { public string id, group, picture; public bool unseen; }   // group: town people foes wardens

    // One line of the settings page. Labels are "opt.<id>", groups "set.<group>", choices "opt.<id>.<n>".
    public enum SettingKind { Toggle, Slider, Choice, Key }
    public class Setting
    {
        public string group, id; public SettingKind kind; public float min, max = 1, step = .05f; public string[] choices;
        public Func<float> get; public Action<float> set;
        public Func<string> keyName; public Action<Action<bool>> listen;   // Key: what is bound now; start listening, answer true when bound
        public string unit = "%";
    }

    public class Records { public int wave, kills; }

    public static class UiData
    {
        // ---------- asked by the pages ----------
        public static Func<List<HeroInfo>> Heroes = () => Sample.Heroes;
        public static Func<List<GunInfo>> Guns = () => Sample.Guns;
        public static Func<List<SkillInfo>> Skills = () => Sample.Skills;
        public static Func<List<AttrInfo>> Attributes = () => Sample.Attributes;
        public static Func<List<LoreInfo>> Lore = () => Sample.Lore;
        public static Func<int> Points = () => Sample.points;
        public static Func<string, bool> Learn = id => Sample.Learn(id);                 // spend points on a skill; false if refused
        public static Func<string, bool> Raise = id => Sample.Raise(id);                 // spend a point on an attribute
        public static Func<List<Setting>> Settings = () => Sample.Settings;
        public static Action ResetSettings = () => Sample.settings = null;
        public static Func<string[]> Difficulties = () => new[] { "story", "standard", "hard", "nightmare" };
        public static Action<string> SetDifficulty = d => Run.difficulty = d;
        public static Func<string> LastHero = () => PlayerPrefs.GetString("zb.hero", "rook"), LastGun = () => PlayerPrefs.GetString("zb.gun", "carbine");
        public static Func<Records> Best = () => Sample.best;
        public static Func<int> Rerolls = () => Sample.rerolls;
        public static Action Reroll = () => Sample.Reroll();
        public static Action ExitGame = () => Application.Quit();

        // ---------- asked by the HUD, every frame ----------
        public static Func<float> Spread = () => Run.aiming ? .010f : .035f;             // half angle of the shots, in radians
        public static Func<Vector3?> AimPoint = () => null;                              // where a pad or a finger aims in the world (top view)
        public static Func<float> StreakLeft = () => 1;                                  // 0..1 until the combo is lost
        public static Func<int> BossPhases = () => 2;
        public static Func<bool> LockCursor = () => true;                                // false while something else owns the mouse
        // options the HUD obeys
        public static Func<bool> ShowNumbers = () => On("numbers", true), ShowHitMarks = () => On("hitmark", true), ShowMarkers = () => On("markers", true), LessMotion = () => On("motion", false), MoreContrast = () => On("contrast", false);
        public static Func<float> UiScale = () => Value("uiscale", 1), StickSize = () => Value("sticksize", 1), ButtonSize = () => Value("buttonsize", 1), TouchAlpha = () => Value("touchalpha", .8f);

        // ---------- the words on keys. device: "keyboard" "gamepad"; answers an icon name with '@' in front, or the text on the key ----------
        public static Func<string, string, string> KeyName = DefaultKey;

        // Written by the touch controls each frame, read by the game when Run.device is "touch".
        public static class Touch
        {
            public static Vector2 move, aim;                    // -1..1
            public static bool fire, aiming;                    // held
            public static readonly HashSet<string> pressed = new HashSet<string>();   // "dodge" "throw" "reload" "swap" "focus" "view" "use" "pause": this frame only
        }

        public static bool Playstation => Gamepad.current is UnityEngine.InputSystem.DualShock.DualShockGamepad;

// The grappling hook: 0 nothing to say, 1 there is something to bite, at HookAt.
        public static System.Func<int> Hook = () => 0; public static System.Func<Vector3> HookAt = () => Vector3.zero;
        // How high above the street he stands when seen from above; 0 when there is nothing to say.
        public static System.Func<float> Height = () => 0;
        static string DefaultKey(string act, string device)
        {
            if (device == "gamepad")
            {
                bool ps = Playstation;
                switch (act)
                {
                    case "ok": return ps ? "@ps_x" : "A";
                    case "back": return ps ? "@ps_o" : "B";
                    case "dodge": return ps ? "@ps_o" : "B";
                    case "reload": return ps ? "@ps_s" : "X";
                    case "use": return ps ? "@ps_x" : "A";
                    case "swap": return ps ? "@ps_t" : "Y";
                    case "reroll": return ps ? "@ps_t" : "Y";
                    case "fire": return ps ? "R2" : "RT";
                    case "aim": return ps ? "L2" : "LT";
                    case "throw": return ps ? "R1" : "RB";
                    case "focus": return ps ? "L1" : "LB";
                    case "prev": return ps ? "L1" : "LB";
                    case "next": return ps ? "R1" : "RB";
                    case "view": return "@dpad_u";
                    case "move": return "@stick";
                    case "pause": return ps ? "OPTIONS" : "MENU";
                }
                return "";
            }
            switch (act)
            {
                case "ok": return Txt.French ? "Entrée" : "Enter";
                case "back": case "pause": return Txt.French ? "Échap" : "Esc";
                case "reroll": return "R";
                case "prev": return KeyLabel(Key.Q); case "next": return KeyLabel(Key.E);
                case "fire": return "@mouse_l"; case "aim": return "@mouse_r"; case "swap": return "@mouse_m";
                case "dodge": return Txt.French ? "Espace" : "Space";
                case "reload": return KeyLabel(Key.R); case "throw": return KeyLabel(Key.G); case "focus": return KeyLabel(Key.F);
                case "view": return KeyLabel(Key.V); case "use": return KeyLabel(Key.E);
                case "move": return KeyLabel(Key.W) + KeyLabel(Key.A) + KeyLabel(Key.S) + KeyLabel(Key.D);
            }
            return "";
        }

        // Physical keys, shown as they are printed on this keyboard (AZERTY gives A where QWERTY has Q).
        static string KeyLabel(Key k)
        {
            var kb = Keyboard.current; string s = kb == null ? null : kb[k].displayName;
            return string.IsNullOrEmpty(s) ? k.ToString() : s.ToUpperInvariant();
        }

        // ---------- reading one setting ----------
        static readonly Dictionary<string, Setting> byId = new Dictionary<string, Setting>(); static List<Setting> read;
        public static float Value(string id, float other)
        {
            var all = Settings();
            if (!ReferenceEquals(all, read)) { read = all; byId.Clear(); foreach (var s in all) byId[s.id] = s; }
            return byId.TryGetValue(id, out var it) && it.get != null ? it.get() : other;
        }
        public static bool On(string id, bool other) { return Value(id, other ? 1 : 0) > .5f; }
    }

    // Believable values, so that every page can be drawn before the game is connected.
    public static class Sample
    {
        public static int points = 3, rerolls = 2; public static Records best = new Records { wave = 14, kills = 1284 };

        public static readonly List<HeroInfo> Heroes = new List<HeroInfo>
        {
            new HeroInfo { id = "rook", level = 7 }, new HeroInfo { id = "saint", level = 7, she = true }, new HeroInfo { id = "torque", level = 7 }, new HeroInfo { id = "vesper", level = 7, she = true, locked = true },
        };

        static GunInfo Gun(string id, float dmg, float interval, int mag, float reload, float reach, int tier = 0, float mastery = 0, bool locked = false, int pellets = 1)
        {
            float[] at = { 0, 1000, 3500, 8000, 8000 };
            return new GunInfo { id = id, damage = dmg * pellets, rate = 1 / interval, magazine = mag, reload = reload, reach = reach, melee = mag == 1 && reload == 0, tier = tier, mastery = mastery, tierFrom = at[tier], tierTo = at[tier + 1], locked = locked };
        }
        public static readonly List<GunInfo> Guns = new List<GunInfo>
        {
            Gun("carbine", 25, .17f, 24, 1.45f, 20, 2, 5120), Gun("shotgun", 18, .72f, 7, 1.85f, 13, 1, 1820, false, 6), Gun("smg", 13, .075f, 40, 1.3f, 16, 0, 640),
            Gun("revolver", 95, .48f, 6, 1.5f, 21, 1, 2900), Gun("marksman", 125, .85f, 8, 2.1f, 30), Gun("flame", 18, .065f, 90, 2.3f, 7, 0, 0, true),
            Gun("launcher", 110, 1.05f, 4, 2.4f, 20, 0, 0, true), Gun("arc", 43, .48f, 16, 1.8f, 14, 0, 0, true),
            Gun("katana", 95, .6f, 1, 0, 3.3f, 3, 8000), Gun("dual", 52, .32f, 1, 0, 2.7f, 0, 0, true), Gun("axe", 132, .82f, 1, 0, 2.9f, 0, 410), Gun("spear", 82, .52f, 1, 0, 4.6f, 0, 0, true), Gun("hammer", 185, 1.05f, 1, 0, 2.8f, 0, 0, true),
        };

        static SkillInfo S(string id, string branch, string parent, string icon, int level, int cost, bool learned = false) { return new SkillInfo { id = id, branch = branch, parent = parent, icon = icon, level = level, cost = cost, learned = learned }; }
        public static readonly List<SkillInfo> Skills = new List<SkillInfo>
        {
            S("mender", "survival", null, "pulse", 3, 2, true), S("bulwark", "survival", "mender", "shield", 8, 3), S("vampire", "survival", null, "drop", 5, 2, true), S("lifeline", "survival", "vampire", "medical", 12, 3),
            S("quickstep", "hunter", null, "ghost", 2, 2, true), S("ambush", "hunter", "quickstep", "arrow", 5, 2), S("swordsaint", "hunter", "ambush", "swords", 8, 3), S("giantkiller", "hunter", "swordsaint", "crown", 12, 3),
            S("winter", "elemental", null, "snow", 7, 3), S("shatter", "elemental", "winter", "crystal", 12, 3), S("pyre", "elemental", null, "flame", 10, 3), S("inferno", "elemental", "pyre", "bolt", 15, 3),
            S("closequarters", "arsenal", null, "axe", 2, 1, true), S("polearms", "arsenal", "closequarters", "fist", 4, 2), S("demolition", "arsenal", "closequarters", "bomb", 6, 2),
            S("automatic", "arsenal", null, "rounds", 2, 1, true), S("duelist", "arsenal", "automatic", "dualgun", 5, 2),
            S("precision", "arsenal", null, "target", 3, 1, true), S("ignition", "arsenal", "precision", "embers", 4, 2), S("conduction", "arsenal", "ignition", "shock", 7, 2),
        };
        public static bool Learn(string id) { var s = Skills.Find(k => k.id == id); if (s.learned || points < s.cost) return false; points -= s.cost; s.learned = true; return true; }

        public static readonly List<AttrInfo> Attributes = new List<AttrInfo> { new AttrInfo { id = "vigor", value = 4 }, new AttrInfo { id = "might", value = 3 }, new AttrInfo { id = "agility", value = 2 }, new AttrInfo { id = "focus", value = 1 }, new AttrInfo { id = "fortune", value = 0 } };
        public static bool Raise(string id) { var a = Attributes.Find(k => k.id == id); if (points < 1 || a.value >= a.max) return false; points--; a.value++; return true; }

        static LoreInfo L(string group, string id, string picture, bool unseen = false) { return new LoreInfo { group = group, id = id, picture = picture, unseen = unseen }; }
        public static readonly List<LoreInfo> Lore = new List<LoreInfo>
        {
            L("town", "lore.town", "town"), L("town", "lore.mara", "town"), L("town", "lore.lenoir", "town"), L("town", "lore.nocturne", "town"), L("town", "lore.lamps", "town"), L("town", "lore.cordon", "town"),
            L("people", "hero.rook", "hero_rook"), L("people", "hero.saint", "hero_saint"), L("people", "hero.torque", "hero_torque"), L("people", "hero.vesper", "hero_vesper"),
            L("foes", "foe.walker", "foe_walker"), L("foes", "foe.runner", "foe_runner"), L("foes", "foe.brute", "foe_brute"), L("foes", "foe.spitter", "foe_spitter"), L("foes", "foe.armored", "foe_armored"), L("foes", "foe.volatile", "foe_volatile", true),
            L("wardens", "boss.warden", "boss_warden"), L("wardens", "boss.dredger", "boss_dredger"), L("wardens", "boss.bloom", "boss_bloom"), L("wardens", "boss.cinder", "boss_cinder", true),
        };

        public static void Reroll()
        {
            if (rerolls < 1) return; rerolls--; Offer(UnityEngine.Random.Range(0, 1000));
        }
        // three coupons as the old game would word them
        public static void Offer(int seed)
        {
            (string id, string text, string icon)[] all =
            {
                ("damage", "+25% base weapon damage.", "rounds"), ("speed", "Move 12% faster. Dodge recovers 12% faster.", "boot"), ("health", "+42 maximum health. Fully recover.", "heart"), ("reload", "Reload 28% faster. Fire 11.2% faster.", "reload"),
                ("incendiary", "Shots burn enemies for 1.7 additional seconds.", "flame"), ("critical", "+12 percentage points of critical chance. Total chance is capped at 80%.", "target"), ("brawler", "Direct weapon hits within 4m deal +18% damage.", "fist"), ("afterimage", "Dodge-shield allowance +8. Each dodge refills to this allowance.", "ghost"), ("executioner", "Critical hits gain +0.28× damage (base 2×).", "skull"),
            };
            string[] rarity = { "common", "rare", "epic", "legendary" };
            Run.offer.Clear();
            for (int i = 0; i < 3; i++) { var a = all[(seed + i * 4) % all.Length]; int r = (seed + i) % 4; Run.offer.Add(new Card { id = a.id, name = a.id, text = a.text, icon = a.icon, rarity = rarity[r], rank = r + 1, max = 4 }); }
        }

        // ---------- settings, kept in PlayerPrefs until the game brings its own ----------
        public static List<Setting> settings;
        public static List<Setting> Settings => settings ?? (settings = Build());

        static Setting Kept(string group, string id, SettingKind kind, float normal, float min = 0, float max = 1, float step = .05f, params string[] choices)
        {
            string key = "zb.set." + id;
            return new Setting { group = group, id = id, kind = kind, min = min, max = max, step = step, choices = choices, get = () => PlayerPrefs.GetFloat(key, normal), set = v => PlayerPrefs.SetFloat(key, v) };
        }
        static Setting Bind(string act) { return new Setting { group = "controls", id = "key." + act, kind = SettingKind.Key, keyName = () => UiData.KeyName(act, "keyboard"), listen = done => done(false) }; }

        static List<Setting> Build()
        {
            const SettingKind T = SettingKind.Toggle, L = SettingKind.Slider, C = SettingKind.Choice;
            var list = new List<Setting>
            {
                new Setting { group = "play", id = "language", kind = C, choices = new[] { "English", "Français" }, max = 1, step = 1, get = () => Txt.Lang, set = v => { Txt.Lang = Mathf.RoundToInt(v); UiRoot.Rebuild(); } },
                new Setting { group = "play", id = "view", kind = C, choices = new[] { "opt.view.0", "opt.view.1" }, max = 1, step = 1, get = () => (int)Run.view, set = v => { Run.view = (View)Mathf.RoundToInt(v); Cmd.SwitchView(v < .5f ? "top" : "shoulder"); } },
                Kept("play", "aimassist", L, .4f), Kept("play", "autoreload", T, 1), Kept("play", "numbers", T, 1), Kept("play", "hitmark", T, 1), Kept("play", "markers", T, 1),
                Kept("play", "gore", C, 1, 0, 2, 1, "opt.gore.0", "opt.gore.1", "opt.gore.2"),
                Kept("view", "quality", C, 2, 0, 2, 1, "opt.quality.0", "opt.quality.1", "opt.quality.2"), Kept("view", "brightness", L, .5f), Kept("view", "shake", L, 1), Kept("view", "fullscreen", T, 1),
                Kept("sound", "master", L, .8f), Kept("sound", "effects", L, .8f), Kept("sound", "voices", L, .8f), Kept("sound", "ambience", L, .8f), Kept("sound", "music", L, .75f), Kept("sound", "tinnitus", T, 1),
                Kept("controls", "sensitivity", L, .5f), Kept("controls", "inverty", T, 0), Kept("controls", "vibration", T, 1),
                Bind("reload"), Bind("dodge"), Bind("throw"), Bind("swap"), Bind("focus"), Bind("view"), Bind("use"),
                Kept("touch", "sticksize", L, 1, .7f, 1.5f), Kept("touch", "buttonsize", L, 1, .7f, 1.5f), Kept("touch", "touchalpha", L, .8f, .2f, 1),
                Kept("access", "uiscale", L, 1, .8f, 1.3f), Kept("access", "contrast", T, 0), Kept("access", "motion", T, 0),
            };
            foreach (var s in list) if (s.id == "language") s.unit = "";
            return list;
        }
    }
}

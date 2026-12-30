using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// What survives a run: experience, skills, coins, unlocks, settings. One JSON file, versioned, with a backup of the last good one.
namespace ZB
{
    [Serializable] public class Pair { public string k; public float v; }
    [Serializable] public class BindPair { public string k; public string v; }

    [Serializable]
    public class Profile
    {
        public int version = Progress.Version;
        public int xp, coins, kills, wins, bosses, runs, bestWave, bestScore; public float seconds;
        public string hero = "rook", weapon = "carbine", difficulty = "standard";
        public List<string> skills = new List<string>();
        public List<Pair> attributes = new List<Pair>(), shop = new List<Pair>(), settings = new List<Pair>();
        public List<BindPair> binds = new List<BindPair>();
        // what the player has met: kinds of infected, wardens, people, quarters of a town ("saint-roch/halles")
        public List<string> seen = new List<string>();
        // clothes, relics, contracts, people who joined
        public List<string> owned = new List<string>(), relics = new List<string>(), accepted = new List<string>(), claimed = new List<string>(), recruits = new List<string>(), towns = new List<string>(); public List<Pair> counts = new List<Pair>();
        public string head = "", chest = "scout-chest-0", legs = "", relic = "", dye = "olive", tracked = "", town = "saint-roch";
    }

    public static class Progress
    {
        public const int Version = 1, TopLevel = 30;
        public static Profile P { get; private set; } = new Profile();
        public static string problem = "";                  // shown once if the save had to be recovered
        public static Action Changed = delegate { };
        static bool dirty; static float saveAt;

        // The editor keeps its saves inside the project, so copies of the project never share one.
        static string Folder => Application.isEditor ? Path.GetFullPath(Application.dataPath + "/../UserSettings/Saves") : Application.persistentDataPath + (Bot.Asked || DriveTrials.Asked ? "/bot" : "");     // a test run never touches the player's own save
        public static string FilePath => Folder + "/zombie-bagarre.json";
        static string Backup => Folder + "/zombie-bagarre.backup.json";

        // ---------- file ----------
        // A test run as somebody who has never played: nothing is read, nothing is written.
        static readonly bool Fresh = Bot.Asked && Array.IndexOf(Environment.GetCommandLineArgs(), "-zbfresh") >= 0;
        public static void Load()
        {
            problem = ""; if (Fresh) { P = new Profile(); Settings.Take(P); Changed(); return; }
            if (!TryRead(FilePath, out var p))
            {
                bool had = File.Exists(FilePath);
                if (TryRead(Backup, out p)) problem = "Your save could not be read. The previous one was restored.||Sauvegarde illisible. La précédente a été reprise.";
                else { p = new Profile(); if (had) { problem = "Your save could not be read. It was kept aside and a new one started.||Sauvegarde illisible. Elle est mise de côté, une nouvelle commence."; Keep(FilePath); } }
            }
            P = Clean(p); Settings.Take(P); Changed();
        }
        static bool TryRead(string f, out Profile p)
        {
            p = null;
            try { if (!File.Exists(f)) return false; p = JsonUtility.FromJson<Profile>(File.ReadAllText(f)); return p != null && p.version > 0; }
            catch (Exception e) { Debug.LogWarning("save: " + e.Message); return false; }
        }
        static void Keep(string f) { try { File.Copy(f, f + ".unreadable", true); } catch (IOException) { } }

        public static void Save(bool now = false) { if (Fresh) return; dirty = true; saveAt = Time.unscaledTime + (now ? 0 : 2); if (now) Flush(); }
        public static void Tick() { if (dirty && Time.unscaledTime >= saveAt) Flush(); }
        static void Flush()
        {
            dirty = false; Settings.Give(P); P.version = Version;
            try
            {
                Directory.CreateDirectory(Folder); string next = FilePath + ".new"; File.WriteAllText(next, JsonUtility.ToJson(P, true));
                if (File.Exists(FilePath)) { File.Copy(FilePath, Backup, true); File.Delete(FilePath); }
                File.Move(next, FilePath);
            }
            catch (Exception e) { Debug.LogWarning("save: " + e.Message); }
        }

        // Whatever the file says, the result must be a legal profile: budgets respected, parents before children.
        static Profile Clean(Profile p)
        {
            p.xp = Mathf.Clamp(p.xp, 0, 1000000); p.coins = Mathf.Clamp(p.coins, 0, 1000000);
            p.skills ??= new List<string>(); p.attributes ??= new List<Pair>(); p.shop ??= new List<Pair>(); p.settings ??= new List<Pair>(); p.binds ??= new List<BindPair>(); p.seen ??= new List<string>(); Gear.Clean(p); Play.Quests.Clean(p); p.towns ??= new List<string>(); if (string.IsNullOrEmpty(p.town)) p.town = "saint-roch"; if (p.wins > 0 && !p.towns.Contains("port-des-cendres")) p.towns.Add("port-des-cendres");     // whoever left Saint-Roch before the harbour was built

            // a save from before the dossier was kept: what that night must have shown
            void Must(string id, bool so) { if (so && !p.seen.Contains(id)) p.seen.Add(id); } Must("walker", p.kills > 0); Must("runner", p.bestWave >= 2); Must("spitter", p.bestWave >= 3); Must("warden", p.bestWave >= 4 || p.bosses > 0); Must("brute", p.bestWave >= 5); Must("armored", p.bestWave >= 5); Must("volatile", p.bestWave >= 6);
            int budget = Earned(LevelOf(p.xp).level);
            foreach (var a in p.attributes) { a.v = Mathf.Clamp(Mathf.Floor(a.v), 0, Mathf.Min(20, budget)); budget -= (int)a.v; }
            var learned = new HashSet<string>(p.skills); p.skills.Clear(); int level = LevelOf(p.xp).level;
            foreach (var s in Skills.All)
                if (learned.Contains(s.id) && level >= s.level && budget >= s.cost && (s.parent == null || p.skills.Contains(s.parent))) { p.skills.Add(s.id); budget -= s.cost; }
            foreach (var w in p.shop) w.v = Mathf.Clamp(Mathf.Floor(w.v), 0, 5);
            return p;
        }

        // ---------- levels and points ----------
        public static (int level, int into, int next) LevelOf(int xp)
        {
            int level = 1, spent = 0;
            while (level < TopLevel && xp >= spent + 120 + level * 60) { spent += 120 + level * 60; level++; }
            return (level, xp - spent, level == TopLevel ? 0 : 120 + level * 60);
        }
        static int Earned(int level) { return 3 + (level - 1) * 2; }
        public static int Level => LevelOf(P.xp).level;
        public static int Points
        {
            get
            {
                int n = Earned(Level);
                foreach (var a in P.attributes) n -= (int)a.v;
                foreach (var id in P.skills) n -= Skills.Get(id)?.cost ?? 0;
                return n;
            }
        }
        static float Value(List<Pair> l, string id) { foreach (var p in l) if (p.k == id) return p.v; return 0; }
        static void SetValue(List<Pair> l, string id, float v) { foreach (var p in l) if (p.k == id) { p.v = v; return; } l.Add(new Pair { k = id, v = v }); }
        public static int AttributeOf(string id) { return (int)Value(P.attributes, id); }
        public static int WareOf(string id) { return (int)Value(P.shop, id); }

        public static void GainXp(int n)
        {
            int before = Level; P.xp = Mathf.Min(1000000, P.xp + n); int after = Level; Mirror();
            if (after > before) { Ev.Ui("level"); Ev.Note("Level " + after + "||Niveau " + after, "+" + (after - before) * 2 + " skill points||+" + (after - before) * 2 + " points de compétence"); Save(); }
        }
        public static void GainCoins(int n) { P.coins += n; Run.coins = P.coins; }
        public static void Mirror() { var l = LevelOf(P.xp); Run.level = l.level; Run.xp = l.into; Run.xpNext = Mathf.Max(1, l.next); Run.coins = P.coins; }

        // ---------- what the interface calls ----------
        // Empty when it can be learned, otherwise the reason.
        public static string LockOf(string skill)
        {
            var s = Skills.Get(skill); if (s == null) return "Unknown skill";
            if (P.skills.Contains(skill)) return "Learned";
            if (s.parent != null && !P.skills.Contains(s.parent)) return "Requires " + Skills.Get(s.parent).name;
            if (Level < s.level) return "Requires level " + s.level;
            return Points < s.cost ? "Needs " + s.cost + " points" : "";
        }
        public static bool Learn(string skill) { if (LockOf(skill) != "") return No(); P.skills.Add(skill); return Yes(); }
        public static bool Raise(string attribute)
        {
            var a = Array.Find(Skills.Attributes, x => x.id == attribute); int v = AttributeOf(attribute);
            if (a == null || Points < 1 || v >= a.max) return No();
            SetValue(P.attributes, attribute, v + 1); return Yes();
        }
        public static bool Buy(string ware)
        {
            var w = Array.Find(Skills.Shop, x => x.id == ware); if (w == null) return No();
            int rank = WareOf(ware), cost = w.Cost(rank); if (rank >= w.max || P.coins < cost) return No();
            P.coins -= cost; SetValue(P.shop, ware, rank + 1); return Yes();
        }
        public static void Respec() { P.skills.Clear(); P.attributes.Clear(); Yes(); }
        public static int CountOf(string id) { return (int)Value(P.counts, id); }
        public static void SetCount(string id, int n) { SetValue(P.counts, id, n); Save(); }
        public static void AddCount(string id, int n) { SetCount(id, CountOf(id) + n); }
        public static bool Saw(string id) { return P.seen.Contains(id); }
        public static bool See(string id) { if (P.seen.Contains(id)) return false; P.seen.Add(id); Save(); return true; }
        static bool Yes() { Ev.Ui("buy"); Mirror(); Save(true); Changed(); return true; }
        static bool No() { Ev.Ui("deny"); return false; }

        // ---------- what is unlocked ----------
        public static bool Knows(string skill) { return Settings.On("sandbox") || P.skills.Contains(skill); }
        public static bool TwoGuns => Knows("duelist");
        public static string WeaponLock(string id)
        {
            if (!Arsenal.Has(id)) return "Unknown weapon";
            if (Settings.On("sandbox") || id == "carbine" || id == "katana" || Gear.IsRelic(id)) return "";
            foreach (var s in Skills.All) if (Array.IndexOf(s.weapons, id) >= 0) return P.skills.Contains(s.id) ? "" : "Learn " + s.name + ", level " + s.level;
            return "";
        }
        public static string ThrowableLock(string id)
        {
            if (Settings.On("sandbox") || id == "frag") return "";
            foreach (var s in Skills.All) if (Array.IndexOf(s.throwables, id) >= 0) return P.skills.Contains(s.id) ? "" : "Learn " + s.name + ", level " + s.level;
            return "";
        }

        // ---------- the hero's numbers ----------
        public static Stats Build(string hero)
        {
            var s = new Stats();
            foreach (var w in Skills.Shop) w.apply(s, WareOf(w.id));
            foreach (var a in Skills.Attributes) a.apply(s, AttributeOf(a.id));
            foreach (var id in P.skills) Skills.Get(id)?.apply?.Invoke(s);
            Gear.Apply(s); s.maxHealth += Play.Folk.Tonic; Survivors.Get(hero).apply(s);
            foreach (var c in Run.owned) { var f = Cards.Get(c.id); for (int r = 1; r <= c.rank; r++) f.apply(s, Cards.Boost[r - 1]); }
            return s;
        }
    }
}

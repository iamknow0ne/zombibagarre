using System;
using System.Collections.Generic;
using UnityEngine;

// The hero's numbers, and everything that changes them: 32 upgrade families, 20 skills, attributes, shop ranks, survivors.
// Stats are always rebuilt from nothing in one place, so nothing can be applied twice or left behind.
namespace ZB
{
    public sealed class Stats
    {
        public float maxHealth = 100, speed = 5.2f, damage = 1, dodgeWait = 1.5f, reload = 1, fire = 1, resistance, regen, lifeSteal, crit, critPower;
        public float magazine, burn, frost, blast = 1, blastRadius = 1, pickup = 1.35f;
        public int pierce, grenades = 3, waveGrenades;
        public float waveShield, elite, close, far, wounded, slice, finisherHeal, fireDamage, electric, slowed, dodgeShield, ambush, reloadHeal, supplyHeal, mastery, cacheBonus, relicDamage, relicBurn; public string relic = "";

        // Card caps apply to what cards give; skills may go past them.
        public float cardCrit, cardResistance;
        public float TotalCrit => Mathf.Min(.8f, crit + cardCrit);
        public float TotalResistance => Mathf.Clamp(resistance + cardResistance, 0, .8f);
    }

    // ---------- upgrade cards ----------
    public sealed class Family
    {
        public string id, name, tag, group, icon;
        public Func<int, string> text;                 // rank 1..4
        public Action<Stats, float> apply;             // called once for each rank owned, with that rank's strength
        public Func<string[], Stats, bool> needs;      // equipped weapon ids
    }

    public static class Cards
    {
        public static readonly string[] Rarity = { "common", "rare", "epic", "legendary" };
        public static readonly float[] Boost = { 1, 1.2f, 1.4f, 1.7f };
        public static readonly List<Family> All = new List<Family>();

        // The interface translates these sentences by their numbers: keep wording, points and count of numbers as they are.
        static readonly System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        static string Pct(float v) { return (Mathf.Round(v * 1000) / 10).ToString("0.#", inv); }
        static bool Blade(string[] e) { return e.Length > 0 && Arsenal.Get(e[0]).melee; }
        static bool Gun(string[] e) { return !Blade(e); }
        static bool Any(string[] e, Func<string, bool> test) { foreach (var k in e) if (test(k)) return true; return false; }

        static void Add(string id, string name, string tag, string group, string icon, Func<float, string> text, Action<Stats, float> apply, Func<string[], Stats, bool> needs = null)
        {
            All.Add(new Family { id = id, name = name, tag = tag, group = group, icon = icon, text = r => text(Boost[r - 1]), apply = apply, needs = needs });
        }

        static Cards()
        {
            Add("damage", "Hollow points", "Firepower", "attack", "rounds", b => $"+{Pct(.25f * b)}% base weapon damage.", (s, b) => s.damage += .25f * b);
            Add("speed", "Light on your feet", "Mobility", "utility", "boot", b => $"Move {Pct(.1f * b)}% faster. Dodge recovers {Pct(.1f * b)}% faster.", (s, b) => { s.speed *= 1 + .1f * b; s.dodgeWait *= 1 - .1f * b; });
            Add("health", "Second skin", "Survival", "survival", "heart", b => $"+{Mathf.Round(30 * b)} maximum health. Fully recover.", (s, b) => s.maxHealth += Mathf.Round(30 * b));
            Add("reload", "Sleight of hand", "Handling", "utility", "reload", b => $"Reload {Pct(.2f * b)}% faster. Fire {Pct(.08f * b)}% faster.", (s, b) => { s.reload *= 1 - .2f * b; s.fire *= 1 - .08f * b; });
            Add("magnet", "Field medic", "Recovery", "survival", "magnet", b => $"+{(1.2f * b).ToString("0.0", inv)}m pickup reach. Heal {b.ToString("0.0", inv)} HP per kill.", (s, b) => { s.pickup += 1.2f * b; s.lifeSteal += b; });
            Add("ordnance", "More bang", "Ordnance", "attack", "bomb", b => $"Gain 2 grenades. Grenades deal {Pct(.3f * b)}% more damage.", (s, b) => s.blast *= 1 + .3f * b);
            Add("workshop", "Field armourer", "Evolution", "utility", "wrench", b => $"+{Mathf.Round(650 * b)} mastery to each equipped weapon type.", (s, b) => { });
            Add("armour", "Ballistic weave", "Defence", "survival", "shield", b => "+15 percentage points of damage resistance, up to 60%.", (s, b) => s.cardResistance = Mathf.Min(.6f, s.cardResistance + .15f), (e, s) => s.cardResistance < .6f - 1e-4f);
            Add("regeneration", "Keep breathing", "Recovery", "survival", "pulse", b => $"Recover {b.ToString("0.0", inv)} HP each second.", (s, b) => s.regen += b);
            Add("piercing", "Through and through", "Ballistics", "attack", "pierce", b => "Projectiles pierce one more enemy. +5% base weapon damage.", (s, b) => { s.pierce++; s.damage += .05f; }, (e, s) => Any(e, k => !Arsenal.Get(k).melee && k != "arc" && k != "launcher"));
            Add("critical", "Deadeye", "Precision", "attack", "target", b => "+12 percentage points of critical chance. Total chance is capped at 80%.", (s, b) => s.cardCrit = Mathf.Min(.8f, s.cardCrit + .12f), (e, s) => s.cardCrit < .8f - 1e-4f);
            Add("magazine", "Extended magazines", "Capacity", "utility", "magazine", b => $"+{Pct(.25f * b)}% base magazine capacity for both guns.", (s, b) => s.magazine += .25f * b, (e, s) => Gun(e));
            Add("incendiary", "Dragon's breath", "Incendiary", "attack", "flame", b => $"Shots burn enemies for {b.ToString("0.0", inv)} additional seconds.", (s, b) => s.burn += b, (e, s) => Any(e, k => !Arsenal.Get(k).melee && k != "launcher"));
            Add("frost", "Cold shoulder", "Control", "attack", "snow", b => $"Shots slow enemies by 45% for {(1.5f * b).ToString("0.0", inv)} additional seconds.", (s, b) => s.frost += 1.5f * b, (e, s) => Any(e, k => !Arsenal.Get(k).melee && k != "arc" && k != "launcher"));
            Add("blast", "Wide destruction", "Area control", "attack", "blast", b => $"+{Pct(.15f * b)}% explosion and melee radius.", (s, b) => s.blastRadius *= 1 + .15f * b);
            Add("aegis", "Fresh plates", "Wave armour", "survival", "plates", b => $"Wave-start shield +{Mathf.Round(15 * b)}. Refills to this allowance at every new wave.", (s, b) => s.waveShield += Mathf.Round(15 * b));
            Add("quartermaster", "Supply line", "Wave supply", "utility", "crate", b => "Gain one extra grenade after each cleared wave.", (s, b) => s.waveGrenades++);
            Add("executioner", "Vital strike", "Critical power", "attack", "skull", b => $"Critical hits gain +{(.2f * b).ToString("0.00", inv)}× damage (base 2×).", (s, b) => s.critPower += .2f * b);
            Add("headhunter", "Giant killer", "Boss hunter", "attack", "crown", b => $"Weapon damage against bosses and brutes +{Pct(.2f * b)}%.", (s, b) => s.elite += .2f * b);
            Add("brawler", "Point blank", "Close range", "attack", "fist", b => $"Direct weapon hits within 4m deal +{Pct(.15f * b)}% damage.", (s, b) => s.close += .15f * b);
            Add("longshot", "Distant thunder", "Long range", "attack", "scope", b => $"Direct weapon hits beyond 10m deal +{Pct(.2f * b)}% damage.", (s, b) => s.far += .2f * b, (e, s) => Any(e, k => !Arsenal.Get(k).melee && k != "flame"));
            Add("bloodhound", "Blood in the water", "Finishing", "attack", "drop", b => $"Direct weapon hits against enemies below half health deal +{Pct(.2f * b)}% damage.", (s, b) => s.wounded += .2f * b);
            Add("cuts", "Sword saint", "Bladecraft", "attack", "swords", b => $"Blade damage +{Pct(.2f * b)}%. Three-hit finishers heal {Mathf.Round(3 * b)} HP on contact.", (s, b) => { s.slice += .2f * b; s.finisherHeal += Mathf.Round(3 * b); }, (e, s) => Blade(e));
            Add("pyromaniac", "Cinder heart", "Fire specialist", "attack", "embers", b => $"Weapon fire damage and burn ticks +{Pct(.25f * b)}%.", (s, b) => s.fireDamage += .25f * b, (e, s) => s.burn > 0 || Any(e, k => k == "flame"));
            Add("conductor", "High voltage", "Arc specialist", "attack", "bolt", b => $"Electric weapon damage +{Pct(.25f * b)}%.", (s, b) => s.electric += .25f * b, (e, s) => Any(e, k => k == "arc"));
            Add("shatter", "Brittle bones", "Frost specialist", "attack", "crystal", b => $"Direct weapon hits against slowed enemies deal +{Pct(.2f * b)}% damage.", (s, b) => s.slowed += .2f * b, (e, s) => s.frost > 0 || Any(e, k => k == "arc"));
            Add("afterimage", "Ghost step", "Dodge defence", "survival", "ghost", b => $"Dodge-shield allowance +{Mathf.Round(6 * b)}. Each dodge refills to this allowance.", (s, b) => s.dodgeShield += Mathf.Round(6 * b));
            Add("dashpower", "Ambush", "Dodge attack", "attack", "arrow", b => $"After a dodge, direct weapon damage +{Pct(.15f * b)}% for 3 seconds.", (s, b) => s.ambush += .15f * b);
            Add("medicreload", "Breathe between shots", "Reload recovery", "survival", "medical", b => $"Completing a reload heals {Mathf.Round(2 * b)} HP.", (s, b) => s.reloadHeal += Mathf.Round(2 * b), (e, s) => Gun(e));
            Add("scavenger", "Waste nothing", "Supply recovery", "survival", "pack", b => $"Every collected supply heals {Mathf.Round(3 * b)} extra HP.", (s, b) => s.supplyHeal += Mathf.Round(3 * b));
            Add("student", "Quick study", "Mastery", "utility", "book", b => $"Earn {Pct(.15f * b)}% more mastery from enemy damage.", (s, b) => s.mastery += .15f * b);
            // The old card repaired your car. There are no cars to drive here yet, so the engineer opens better crates.
            Add("engineer", "Roadside repair", "Salvage", "utility", "wheel", b => $"Supply crates mend {Mathf.Round(10 * b)} armour and pay {Mathf.Round(10 * b)} more coins.||Les caisses rendent {Mathf.Round(10 * b)} d’armure et {Mathf.Round(10 * b)} pièces de plus.", (s, b) => s.cacheBonus += 10 * b);
        }

        public static Family Get(string id) { foreach (var f in All) if (f.id == id) return f; return null; }
        public static int RankOf(string id) { foreach (var c in Run.owned) if (c.id == id) return c.rank; return 0; }
        public static int MaxRank(int wave) { return wave >= 12 ? 4 : wave >= 7 ? 3 : wave >= 3 ? 2 : 1; }

        static readonly List<(Family f, float score)> pool = new List<(Family, float)>();
        static readonly List<string> previous = new List<string>();

        // Three cards: one attack, one survival, one utility when possible; families already owned come back 2.4 times as often.
        public static void Roll(int wave, string[] equipped, Stats stats, Func<string, float> masteryOf)
        {
            int max = MaxRank(wave); pool.Clear();
            foreach (var f in All)
            {
                int rank = RankOf(f.id); if (rank >= max) continue;
                if (f.needs != null && !f.needs(equipped, stats)) continue;
                if (f.id == "workshop" && Array.TrueForAll(equipped, k => masteryOf(k) >= 8000)) continue;
                pool.Add((f, -Mathf.Log(Mathf.Max(1e-6f, UnityEngine.Random.value)) / (rank > 0 ? 2.4f : 1)));
            }
            if (pool.FindAll(p => !previous.Contains(p.f.id)).Count >= 3) pool.RemoveAll(p => previous.Contains(p.f.id));
            pool.Sort((a, b) => a.score.CompareTo(b.score));

            var picks = new List<Family>();
            foreach (var g in new[] { "attack", "survival", "utility" }) foreach (var p in pool) if (p.f.group == g) { picks.Add(p.f); break; }
            foreach (var p in pool) if (picks.Count < 3 && !picks.Contains(p.f)) picks.Add(p.f);

            Run.offer.Clear(); previous.Clear();
            foreach (var f in picks) { Run.offer.Add(Offer(f, RankOf(f.id) + 1)); previous.Add(f.id); }
        }
        public static Card Offer(Family f, int rank) { return new Card { id = f.id, name = f.name, text = f.text(rank), rarity = Rarity[rank - 1], icon = f.icon, rank = rank, max = 4 }; }
        public static void Forget() { previous.Clear(); }
    }

    // ---------- permanent skills ----------
    public sealed class Skill
    {
        public string id, name, text, branch, icon, parent; public int level, cost;
        public string[] weapons = { }, throwables = { }; public Action<Stats> apply;
    }
    public sealed class Trait { public string id, name, text; public int max = 20; public Action<Stats, int> apply; }
    public sealed class Ware { public string id, name, text; public int max = 5; public Action<Stats, int> apply; public int Cost(int rank) { return 100 + rank * 100; } }

    public static class Skills
    {
        // The four branches of the tree.
        public static readonly (string id, string name, string text)[] Branches =
        {
            ("survival", "Survivor", "Endure. Recover. Hold the street."), ("hunter", "Hunter", "Dodge into danger. Finish the fight."),
            ("elemental", "Artificer", "Control the horde. Shape the battlefield."), ("arsenal", "Arsenal", "Train. Unlock. Master your loadout."),
        };

        public static readonly List<Skill> All = new List<Skill>
        {
            new Skill { id = "mender", name = "Second breath", text = "Recover 0.6 health per second.", level = 3, cost = 2, branch = "survival", icon = "pulse", apply = s => s.regen += .6f },
            new Skill { id = "vampire", name = "Blood pact", text = "Recover 2 health per kill.", level = 5, cost = 2, branch = "survival", icon = "drop", apply = s => s.lifeSteal += 2 },
            new Skill { id = "bulwark", name = "Living bastion", text = "+8% damage resistance. Each wave grants 15 armour.", level = 8, cost = 3, parent = "mender", branch = "survival", icon = "shield", apply = s => { s.resistance += .08f; s.waveShield += 15; } },
            new Skill { id = "lifeline", name = "Last light", text = "Reloading restores 3 health. Supplies restore 5 more.", level = 12, cost = 3, parent = "vampire", branch = "survival", icon = "medical", apply = s => { s.reloadHeal += 3; s.supplyHeal += 5; } },

            new Skill { id = "quickstep", name = "Ghost step", text = "Each dodge grants 6 armour.", level = 2, cost = 2, branch = "hunter", icon = "ghost", apply = s => s.dodgeShield += 6 },
            new Skill { id = "ambush", name = "Ambush", text = "+20% weapon damage for 3 seconds after dodging.", level = 5, cost = 2, parent = "quickstep", branch = "hunter", icon = "arrow", apply = s => s.ambush += .2f },
            new Skill { id = "swordsaint", name = "Sword saint", text = "+20% blade damage. Combo finishers restore 4 health.", level = 8, cost = 3, parent = "ambush", branch = "hunter", icon = "swords", apply = s => { s.slice += .2f; s.finisherHeal += 4; } },
            new Skill { id = "giantkiller", name = "Giant killer", text = "+25% weapon damage against bosses and brutes.", level = 12, cost = 3, parent = "swordsaint", branch = "hunter", icon = "crown", apply = s => s.elite += .25f },

            new Skill { id = "winter", name = "Winter rounds", text = "Your bullets slow the targets that survive them.", level = 7, cost = 3, branch = "elemental", icon = "snow", apply = s => s.frost += 1 },
            new Skill { id = "pyre", name = "Ember oath", text = "Your bullets set dry enemies on fire.", level = 10, cost = 3, branch = "elemental", icon = "flame", apply = s => s.burn += 2 },
            new Skill { id = "shatter", name = "Fracture", text = "+25% weapon damage against slowed targets.", level = 12, cost = 3, parent = "winter", branch = "elemental", icon = "crystal", apply = s => s.slowed += .25f },
            new Skill { id = "inferno", name = "Flashpoint", text = "+25% fire damage and burning. +20% electric damage.", level = 15, cost = 3, parent = "pyre", branch = "elemental", icon = "bolt", apply = s => { s.fireDamage += .25f; s.electric += .2f; } },

            new Skill { id = "closequarters", name = "Breach training", text = "Unlocks the M12 shotgun and the HATCHET axe.", level = 2, cost = 1, branch = "arsenal", icon = "axe", weapons = new[] { "shotgun", "axe" } },
            new Skill { id = "automatic", name = "Automatic discipline", text = "Unlocks the VX-9 SMG.", level = 2, cost = 1, branch = "arsenal", icon = "rounds", weapons = new[] { "smg" } },
            new Skill { id = "precision", name = "Precision training", text = "Unlocks the JUDGEMENT revolver and the LONGSHOT rifle.", level = 3, cost = 1, branch = "arsenal", icon = "target", weapons = new[] { "revolver", "marksman" } },
            new Skill { id = "duelist", name = "Two hands, two guns", text = "Carry two guns, matching pairs included. Each keeps its own magazine.", level = 5, cost = 2, parent = "automatic", branch = "arsenal", icon = "dualgun" },
            new Skill { id = "polearms", name = "Weapons of the old world", text = "Unlocks the GEMINI swords, PILGRIM spear and GRAVEMAKER hammer.", level = 4, cost = 2, parent = "closequarters", branch = "arsenal", icon = "swords", weapons = new[] { "dual", "spear", "hammer" } },
            new Skill { id = "demolition", name = "Demolition licence", text = "Unlocks the THUMPER grenade launcher.", level = 6, cost = 2, parent = "closequarters", branch = "arsenal", icon = "bomb", weapons = new[] { "launcher" } },
            new Skill { id = "ignition", name = "Controlled ignition", text = "Unlocks the CINDER flamethrower and WILDFIRE bottles.", level = 4, cost = 2, parent = "precision", branch = "arsenal", icon = "flame", weapons = new[] { "flame" }, throwables = new[] { "molotov" } },
            new Skill { id = "conduction", name = "Conductive warfare", text = "Unlocks the VOLTA arc projector, WHITEOUT canisters and BLACKOUT charges.", level = 7, cost = 2, parent = "ignition", branch = "arsenal", icon = "bolt", weapons = new[] { "arc" }, throwables = new[] { "frost", "shock" } },
        };

        public static readonly Trait[] Attributes =
        {
            new Trait { id = "vigor", name = "Vigor", text = "+8 maximum health", apply = (s, n) => s.maxHealth += 8 * n },
            new Trait { id = "might", name = "Might", text = "+3% weapon damage", apply = (s, n) => s.damage += .03f * n },
            new Trait { id = "agility", name = "Agility", text = "+0.08 m/s", apply = (s, n) => s.speed += .08f * n },
            new Trait { id = "focus", name = "Focus", text = "1.5% faster reloads", apply = (s, n) => s.reload -= .015f * n },
            new Trait { id = "fortune", name = "Fortune", text = "+0.5% critical chance", apply = (s, n) => s.crit += .005f * n },
        };

        // Bought with coins, kept forever.
        public static readonly Ware[] Shop =
        {
            new Ware { id = "vitality", name = "Hardened survivor", text = "+10 starting health per rank.", apply = (s, n) => s.maxHealth += 10 * n },
            new Ware { id = "firepower", name = "Weapons training", text = "+5% weapon damage per rank.", apply = (s, n) => s.damage += .05f * n },
            new Ware { id = "mobility", name = "Endurance training", text = "+4% movement speed per rank.", apply = (s, n) => s.speed *= 1 + .04f * n },
            new Ware { id = "supply", name = "Supply network", text = "+1 throwable at the start per rank.", apply = (s, n) => s.grenades += n },
        };

        public static Skill Get(string id) { foreach (var s in All) if (s.id == id) return s; return null; }
    }

    // ---------- survivors ----------
    public sealed class Survivor
    {
        public string id, name, role, story, ability, abilityText, unlock; public Action<Stats> apply;
        public Func<Profile, bool> open;
    }
    public static class Survivors
    {
        public static readonly Survivor[] All =
        {
            new Survivor { id = "rook", name = "Rook", role = "Courier, scout", story = "Lucien Moreau used to carry messages out of quarantine. Now he must find someone worth bringing back.",
                ability = "Recon opening", abilityText = "Dodge to prime your next bullet hit: +50% damage for 3 seconds. Rearms every 5 seconds.", unlock = "", apply = s => { }, open = p => true },
            new Survivor { id = "saint", name = "Saint", role = "Field medic", story = "Inès Laurent keeps a list of people she could not reach. Her next rounds are a promise to stop that list growing.",
                ability = "Last responder", abilityText = "+15 maximum health. Dressings heal 12 more. Below 30% health, recover 18 once every 30 seconds.", unlock = "Bring down the Bell Warden once.", apply = s => s.maxHealth += 15, open = p => p.bosses >= 1 },
            new Survivor { id = "torque", name = "Torque", role = "Mechanic, rider", story = "Malik Diallo built a rescue engine from abandoned machines. Getting it moving again means learning who was left behind.",
                ability = "Breach and clear", abilityText = "Reload 12% faster. Explosions deal 20% more damage; landing one grants 8 armour once every 8 seconds.", unlock = "Reach the extraction once.", apply = s => s.reload -= .12f, open = p => p.wins >= 1 },
            new Survivor { id = "vesper", name = "Vesper", role = "Blade duelist", story = "Aya Kuroda came to Saint-Roch with two blades and a list of names. The town will force her to decide what those names deserve.",
                ability = "Crimson cadence", abilityText = "+0.3 m/s. Blade finishers deal 25% more damage; landing one heals 4 and recovers half a second of dodge, every 2.5 seconds.", unlock = "Put down 600 of the infected.", apply = s => s.speed += .3f, open = p => p.kills >= 600 },
        };
        public static Survivor Get(string id) { foreach (var s in All) if (s.id == id) return s; return All[0]; }
        public static string LockOf(string id) { var s = Get(id); return Settings.On("sandbox") || s.open(Progress.P) || Progress.P.recruits.Contains(id) ? "" : s.unlock; }
    }
}

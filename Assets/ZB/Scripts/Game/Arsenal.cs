using System.Collections.Generic;
using UnityEngine;

// Every weapon: numbers from the old game (config.js, Evolution.js, Combat.js, MeleeWeapons.js, WeaponHaptics.js),
// plus what the new one needs to feel right: kick, bloom, shove, trigger resistance.
namespace ZB
{
    public sealed class WeaponDef
    {
        public string id, name, label, text, signature = "", feature = "";
        public string[] mods = { "", "", "" };
        public float damage, interval, reload, range, spread, speed, burn, explosive;
        public int magazine = 1, pellets = 1, pierce, chain, ricochet, tier, index;
        public bool melee, oneHand;

        // Odds of a critical, and in the top view (where nobody can aim at a head with a stick) of a shot going to the head.
        public float crit, headLuck;

        // Feel. kick: degrees of muzzle climb. bloom: spread gained per shot. shove: newton-seconds into the body.
        public float kick, settle = .2f, bloom, shove, trauma;

        // Pad. Motors 0..1, milliseconds. Trigger: where it starts, where it breaks, how hard (0..8), buzz in hertz.
        public float low, high; public int ms, trigFrom, trigTo, trigForce, buzz;

        // Blades. Seconds for a cut and for the third, half angles of the sweep in radians.
        public float cut, finish, arc, finishArc; public bool blunt;

        // Projectiles fly; the rest hit at once.
        public bool Flies => id == "launcher" || id == "flame";
        public WeaponDef Copy() { return (WeaponDef)MemberwiseClone(); }
    }

    public static class Arsenal
    {
        public static readonly int[] MasterySteps = { 0, 1000, 3500, 8000 };
        public static readonly string[] TierNames = { "Field", "Modified", "Elite", "Signature" };
        public static readonly List<WeaponDef> All = new List<WeaponDef>();
        static readonly Dictionary<string, WeaponDef> byId = new Dictionary<string, WeaponDef>();
        static readonly Dictionary<string, WeaponDef[]> tiers = new Dictionary<string, WeaponDef[]>();

        static Arsenal()
        {
            Gun("carbine", "AR-26", "Assault carbine", "Precise, dependable fire at medium range.", 25, .17f, 24, 1.45f, 20, 1, .018f, .06f, .07f);
            Feel(.55f, .17f, .006f, 9, .05f); Pad(.24f, .52f, 58, 2, 5, 3, 6);
            Sign("Vanguard", "Armour-piercing ammunition", "Muzzle brake: tighter grouping", "Penetrator barrel: +1 penetration", "Vanguard receiver: +2 penetration");

            Gun("shotgun", "M12", "Breach shotgun", "Six-pellet spread. Devastating up close.", 18, .72f, 7, 1.85f, 13, 6, .115f, .05f, .04f);
            Feel(2.6f, .4f, 0, 22, .2f); Pad(.88f, .48f, 170, 3, 7, 6, 9);
            Sign("Doorbreaker", "Eight-pellet incendiary breach", "Heat shield: +1 pellet", "Breaching crown: +2 pellets", "Dragon shells: burning impacts");

            Gun("smg", "VX-9", "Compact SMG", "High fire rate, large magazine, wide spread.", 13, .075f, 40, 1.3f, 16, 1, .04f, .04f, .07f);
            Feel(.32f, .11f, .0045f, 5, .028f); Pad(.09f, .42f, 25, 1, 4, 2, 13); Last.oneHand = true;
            Sign("Ricochet", "Rounds deflect from hard surfaces", "Compensator: faster handling", "Angled armour: ricochets", "Twin-port receiver: reinforced rounds");

            Gun("revolver", "JUDGEMENT", "Heavy revolver", "Six decisive shots. High damage and a fast draw.", 95, .48f, 6, 1.5f, 21, 1, .009f, .12f, .22f);
            Feel(3f, .31f, .02f, 38, .13f); Pad(.58f, .72f, 105, 3, 6, 5, 18); Last.oneHand = true;
            Sign("Verdict", "Every fourth round detonates", "Heavy cylinder: tuned action", "Ported barrel: penetrator rounds", "Verdict chambers: explosive fourth shot");

            Gun("marksman", "LONGSHOT", "Piercing rifle", "Long-range rounds punch through three enemies.", 125, .85f, 8, 2.1f, 30, 1, .002f, .16f, .32f);
            Feel(2.8f, .48f, .02f, 48, .17f); Pad(.76f, .32f, 145, 4, 7, 5, 12); Last.pierce = 2;
            Sign("Horizon", "Penetrating rounds with a terminal burst", "Precision optic: stabilised bolt", "Rail shroud: deeper penetration", "Horizon core: terminal airburst");

            Gun("flame", "CINDER", "Flamethrower", "A short cone of fire. Burning targets take lingering damage.", 9, .065f, 90, 2.3f, 7, 2, .13f, .02f, 0);
            Feel(.05f, .12f, 0, 1, .012f); Pad(.13f, .24f, 85, 2, 0, 2, 32); Last.speed = 15; Last.pierce = 5; Last.burn = 3;
            Sign("Hellfire", "Longer blue-core jet and fire pools", "Pressure regulator: longer jet", "Dual tanks: sustained ignition", "Ceramic nozzle: fire pools");

            Gun("launcher", "THUMPER", "Grenade launcher", "Explosive rounds break tightly packed hordes.", 110, 1.05f, 4, 2.4f, 20, 1, .012f, .05f, 0);
            Feel(3.4f, .58f, 0, 60, .2f); Pad(1, .55f, 230, 4, 8, 7, 7); Last.speed = 24; Last.explosive = 3;
            Sign("Aftershock", "Three delayed secondary charges", "Reinforced tube: larger blast", "Rotary drum: heavy ordnance", "Aftershock warhead: secondary charges");

            Gun("arc", "VOLTA", "Arc projector", "Electric bolts jump between up to four nearby targets.", 43, .48f, 16, 1.8f, 14, 1, 0, .06f, 0);
            Feel(1.1f, .3f, 0, 8, .07f); Pad(.16f, .9f, 115, 3, 0, 3, 60); Last.chain = 3;
            Sign("Tempest", "Seven-target electrical cascade", "Copper capacitors: +1 chain", "Split electrodes: +2 chains", "Tempest cage: +3 chains");

            Blade("katana", "RONIN", "Katana", "Three-hit cuts with a heavy finishing sweep. Slices limbs, timber and glass.", 95, 2.6f, .1f, .6f, .72f, 1.15f, 1.8f, 34, false);
            Pad(.28f, .7f, 85, 2, 5, 3, 24);
            Sign("Moonfall", "The finisher releases a cutting wave", "Braided grip: faster recovery", "Damascus edge: wider reach", "Moonfall steel: finisher shockwave");

            Blade("dual", "GEMINI", "Twin swords", "Fast footwork and alternating cuts. Finish the combo to recover your dodge.", 52, 2.2f, .08f, .32f, .43f, 1.15f, 1.8f, 22, false);
            Pad(.16f, .56f, 52, 1, 4, 2, 36);
            Sign("Eclipse", "The paired finisher releases a crosscut", "Balanced guards: faster recovery", "Serrated spines: wider reach", "Eclipse pair: finisher crosscut");

            Blade("axe", "HATCHET", "Execution axe", "Wide, weighty cleaves. The third blow tears through a crowd.", 132, 2.4f, .12f, .82f, 1.02f, 1.35f, 2.1f, 58, false);
            Pad(.73f, .38f, 155, 3, 7, 6, 11);
            Sign("Headsman", "The finishing cleave releases a wide cutting wave", "Wrapped haft: faster recovery", "Reinforced beard: extended edge", "Headsman crest: execution wave");

            Blade("spear", "PILGRIM", "War spear", "Long, precise thrusts. Line up enemies for a piercing three-strike sequence.", 82, 3.6f, .14f, .52f, .7f, .36f, .55f, 26, false);
            Pad(.2f, .8f, 65, 2, 6, 4, 29);
            Sign("Starlance", "The finisher sends a piercing lance wave", "Counterweight: faster thrust", "Leaf blade: longer reach", "Starlance core: piercing wave");

            Blade("hammer", "GRAVEMAKER", "Demolition hammer", "Slow overhead blows stagger enemies. Heavy finishers crush cover.", 185, 2.3f, .07f, 1.05f, 1.28f, .85f, 1.35f, 95, true);
            Pad(.98f, .26f, 220, 4, 8, 7, 6);
            Sign("Faultline", "The finisher sends a stunning ground shockwave", "Leather grip: faster recovery", "Steel cheeks: extended reach", "Faultline head: ground shockwave");

            for (int i = 0; i < All.Count; i++) { All[i].index = i; tiers[All[i].id] = Tiers(All[i]); }
        }

        public static WeaponDef Get(string id) { return id != null && byId.TryGetValue(id, out var w) ? w : byId["carbine"]; }
        public static bool Has(string id) { return id != null && byId.ContainsKey(id); }
        public static WeaponDef At(string id, int tier) { return tiers[Has(id) ? id : "carbine"][Mathf.Clamp(tier, 0, 3)]; }
        public static int TierFor(float mastery) { return mastery >= 8000 ? 3 : mastery >= 3500 ? 2 : mastery >= 1000 ? 1 : 0; }

        // 0..1 toward the next tier.
        public static float Progress(float mastery)
        {
            int t = TierFor(mastery); return t == 3 ? 1 : (mastery - MasterySteps[t]) / (MasterySteps[t + 1] - MasterySteps[t]);
        }

        // ---------- the table ----------
        static WeaponDef Last => All[All.Count - 1];
        static void Gun(string id, string name, string label, string text, float damage, float interval, int magazine, float reload, float range, int pellets, float spread, float crit, float headLuck)
        {
            Add(new WeaponDef { id = id, name = name, label = label, text = text, damage = damage, interval = interval, magazine = magazine, reload = reload, range = range, pellets = pellets, spread = spread, crit = crit, headLuck = headLuck });
        }
        static void Blade(string id, string name, string label, string text, float damage, float range, float crit, float cut, float finish, float arc, float finishArc, float shove, bool blunt)
        {
            Add(new WeaponDef { id = id, name = name, label = label, text = text, damage = damage, interval = cut, range = range, crit = crit, cut = cut, finish = finish, arc = arc, finishArc = finishArc, shove = shove, blunt = blunt, melee = true, pellets = 0, trauma = .12f });
        }
        static void Add(WeaponDef w) { All.Add(w); byId[w.id] = w; }
        static void Feel(float kick, float settle, float bloom, float shove, float trauma) { var w = Last; w.kick = kick; w.settle = settle; w.bloom = bloom; w.shove = shove; w.trauma = trauma; }
        static void Pad(float low, float high, int ms, int from, int to, int force, int buzz) { var w = Last; w.low = low; w.high = high; w.ms = ms; w.trigFrom = from; w.trigTo = to; w.trigForce = force; w.buzz = buzz; }
        static void Sign(string signature, string feature, string a, string b, string c) { var w = Last; w.signature = signature; w.feature = feature; w.mods = new[] { a, b, c }; }

        static WeaponDef[] Tiers(WeaponDef w)
        {
            var r = new WeaponDef[4];
            for (int t = 0; t < 4; t++) r[t] = Evolve(w, t);
            return r;
        }

        // What mastery changes, tier by tier.
        static WeaponDef Evolve(WeaponDef b, int t)
        {
            var w = b.Copy(); w.tier = t;
            w.damage *= 1 + t * .16f; w.reload *= 1 - t * .045f; w.magazine = Mathf.RoundToInt(b.magazine * (1 + t * .08f)); w.crit += t * .02f;
            switch (b.id)
            {
                case "carbine": w.spread *= 1 - t * .15f; w.pierce = t >= 2 ? t - 1 : 0; break;
                case "shotgun": w.pellets += Mathf.Min(t, 2); if (t == 3) w.burn = 1.8f; break;
                case "smg": w.interval *= 1 - t * .045f; w.ricochet = t >= 2 ? 1 : 0; break;
                case "revolver": w.pierce = t >= 2 ? 1 : 0; break;
                case "marksman": w.pierce += t; w.range += t * 2; break;
                case "flame": w.range += t * .65f; w.burn += t * .6f; break;
                case "launcher": w.explosive += t * .35f; break;
                case "arc": w.chain += t; break;
            }
            if (b.melee) { w.range += t * .12f; w.cut *= 1 - t * .04f; w.finish *= 1 - t * .04f; w.interval = w.cut; }
            return w;
        }
    }

    // ---------- things to throw ----------
    public sealed class ThrowDef { public string id, name, text; public float radius, damage, fuse; public Dmg type; public Color colour; public bool shatters; }
    public static class Ordnance
    {
        public static readonly ThrowDef[] All =
        {
            new ThrowDef { id = "frag", name = "Fragmentation", text = "High blast damage, knockback and structural destruction.", radius = 4.3f, damage = 180, fuse = 1.1f, type = Dmg.Blast, colour = new Color(.95f, .72f, .4f) },
            new ThrowDef { id = "molotov", name = "Wildfire", text = "Shatters on impact. Ignites enemies and leaves seven seconds of fire.", radius = 3.5f, damage = 45, fuse = 4, type = Dmg.Fire, colour = new Color(1, .5f, .2f), shatters = true },
            new ThrowDef { id = "frost", name = "Whiteout", text = "Quenches flames and slows nearby enemies for five seconds.", radius = 4.8f, damage = 35, fuse = .95f, type = Dmg.Frost, colour = new Color(.6f, .85f, 1) },
            new ThrowDef { id = "shock", name = "Blackout", text = "Electrical discharge that stuns. 50% extra damage to wet targets, farther reach in water.", radius = 4.2f, damage = 90, fuse = 1, type = Dmg.Shock, colour = new Color(.5f, .95f, .95f) },
        };
        public static ThrowDef Get(string id) { foreach (var t in All) if (t.id == id) return t; return All[0]; }
        public static int Index(string id) { for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i; return 0; }
    }
}

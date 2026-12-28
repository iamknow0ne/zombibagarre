using System.Collections.Generic;
using UnityEngine;

// What the hero wears and the three relics. Numbers from the old game (RPG.js): three families, three places on the body, four qualities.
namespace ZB
{
    public sealed class GearPiece { public string id, family, slot; public int tier, price, level; public float health, resistance, speed, damage; }
    public sealed class Relic { public string id, weapon, icon; public int price, level, chain; public float damage, burn, radius; public Color colour; }

    public static class Gear
    {
        public static readonly string[] Families = { "scout", "warden", "reaper" }, Slots = { "head", "chest", "legs" }, Dyes = { "olive", "ivory", "rust", "slate" };
        public static readonly List<GearPiece> All = new List<GearPiece>();
        public static readonly Relic[] Relics =
        {
            new Relic { id = "ash", weapon = "katana", icon = "flame", price = 650, level = 6, damage = .35f, burn = 3, colour = new Color(.94f, .62f, .36f) },
            new Relic { id = "storm", weapon = "arc", icon = "bolt", price = 800, level = 8, damage = .2f, chain = 3, colour = new Color(.51f, .86f, .90f) },
            new Relic { id = "void", weapon = "launcher", icon = "blast", price = 950, level = 9, damage = .25f, radius = .35f, colour = new Color(.80f, .64f, .93f) },
        };

        static Gear()
        {
            float[] share = { .24f, .5f, .26f }; int[] price = { 95, 230, 480, 800 }, level = { 1, 3, 6, 10 };
            foreach (var f in Families) for (int s = 0; s < 3; s++) for (int t = 0; t < 4; t++)
            {
                float k = share[s] * (t + 1); All.Add(new GearPiece { id = f + "-" + Slots[s] + "-" + t, family = f, slot = Slots[s], tier = t, level = level[t], price = Mathf.RoundToInt(price[t] * (s == 1 ? 1 : .7f) / 5) * 5,
                    health = Mathf.Round((f == "warden" ? 24 : f == "scout" ? 12 : 8) * k), resistance = (f == "warden" ? .07f : .025f) * k, speed = (f == "scout" ? .3f : f == "warden" ? -.15f : .1f) * k, damage = f == "reaper" ? .05f * k : 0 });
            }
        }
        public static GearPiece Get(string id) { foreach (var g in All) if (g.id == id) return g; return null; }
        public static Relic RelicOf(string id) { foreach (var r in Relics) if (r.id == id) return r; return null; }

        // ---------- in the profile ----------
        static Profile P => Progress.P;
        public static bool Owns(string id) { return P.owned.Contains(id); }
        public static bool HasRelic(string id) { return P.relics.Contains(id); }
        public static string Worn(string slot) { return slot == "head" ? P.head : slot == "chest" ? P.chest : P.legs; }
        static void Put(string slot, string id) { if (slot == "head") P.head = id; else if (slot == "chest") P.chest = id; else P.legs = id; }
        public static int Outfit { get { int n = 0; foreach (var s in Slots) if (Worn(s) != "") n++; return n; } }
        public static void Give(string id) { if (Get(id) != null && !Owns(id)) { P.owned.Add(id); var g = Get(id); var now = Get(Worn(g.slot)); if (now == null || now.tier < g.tier) Put(g.slot, id); Changed(); } }
        public static void GiveRelic(string id) { if (RelicOf(id) != null && !HasRelic(id)) { P.relics.Add(id); if (P.relic == "") P.relic = id; Changed(); } }
        // Pressing what is worn takes it off.
        public static bool Wear(string id) { var g = Get(id); if (g == null || !Owns(id)) return false; Put(g.slot, Worn(g.slot) == id ? "" : id); Changed(); return true; }
        public static bool Carry(string relic) { if (!HasRelic(relic)) return false; P.relic = P.relic == relic ? "" : relic; Changed(); return true; }
        public static bool Dye(string id) { if (System.Array.IndexOf(Dyes, id) < 0) return false; P.dye = id; Changed(); return true; }
        static void Changed() { Progress.Save(true); Progress.Changed(); if (Play.Hero.I) { Play.Hero.I.Refit(); } }

        // The next piece of a family for a place on the body: what a merchant puts on the counter.
        public static GearPiece Next(string family, string slot) { foreach (var g in All) if (g.family == family && g.slot == slot && !Owns(g.id)) return g; return null; }

        public static void Clean(Profile p)
        {
            p.owned ??= new List<string>(); p.relics ??= new List<string>(); p.owned.RemoveAll(i => Get(i) == null); p.relics.RemoveAll(i => RelicOf(i) == null); if (!p.owned.Contains("scout-chest-0")) p.owned.Add("scout-chest-0");
            string Fit(string id, string slot) { var g = Get(id); return g != null && g.slot == slot && p.owned.Contains(id) ? id : ""; }
            p.head = Fit(p.head, "head"); p.chest = Fit(p.chest, "chest"); p.legs = Fit(p.legs, "legs"); if (!p.relics.Contains(p.relic ?? "")) p.relic = ""; if (System.Array.IndexOf(Dyes, p.dye) < 0) p.dye = "olive";
        }

        // ---------- what it does ----------
        public static void Apply(Stats s)
        {
            foreach (var slot in Slots) { var g = Get(Worn(slot)); if (g == null) continue; s.maxHealth += g.health; s.resistance += g.resistance; s.speed += g.speed; s.damage += g.damage; }
            var r = RelicOf(P.relic); if (r == null) return; s.relic = r.weapon; s.relicDamage = r.damage; s.relicBurn = r.burn;
        }
        // The weapon as the relic makes it: longer chains, wider blasts. Everything else goes through Stats.
        public static WeaponDef Tuned(WeaponDef d)
        {
            var r = RelicOf(P.relic); if (r == null || r.weapon != d.id || r.chain == 0 && r.radius == 0) return d; var c = d.Copy(); c.chain += r.chain; c.explosive *= 1 + r.radius; return c;
        }
        public static bool IsRelic(string weapon) { var r = RelicOf(P.relic); return r != null && r.weapon == weapon; }
        // Cloth colour for the body the hero wears: the dye, darker and heavier for the Bastion, almost black for the Revenant.
        public static Color Cloth(string slot)
        {
            Color c = P.dye == "ivory" ? new Color(.44f, .41f, .34f) : P.dye == "rust" ? new Color(.27f, .10f, .07f) : P.dye == "slate" ? new Color(.12f, .17f, .22f) : new Color(.15f, .17f, .10f);
            var g = Get(Worn(slot)); return g == null ? c * 1.25f : g.family == "warden" ? c * .8f : g.family == "reaper" ? Color.Lerp(c, new Color(.03f, .03f, .035f), .72f) : c;
        }
    }
}

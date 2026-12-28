using System;
using System.Collections.Generic;
using UnityEngine;

// Who hurts whom, by how much, and what follows: criticals, perks, weapon pairings, fire, frost, shock, mastery, blasts.
namespace ZB.Play
{
    // One blow on its way to a foe.
    public struct Blow
    {
        public float amount, shove;
        public Vector3 point, dir, normal;
        public Dmg type; public Limb limb; public string weapon; public int tier;
        public bool finisher;               // third cut of a chain
        public bool periodic;               // burning: never critical, never staggers
        public bool execution;              // must kill
        public bool direct;                 // from a weapon in hand: perks about distance and so on apply
    }

    public static class Combat
    {
        public static readonly Dictionary<Collider, Foe> bodies = new Dictionary<Collider, Foe>();

        // The living foe a collider belongs to, or null.
        public static Foe FoeOf(Collider c)
        {
            if (bodies.TryGetValue(c, out var f)) return f;
            f = c.GetComponentInParent<Foe>(); bodies[c] = f; return f;
        }
        public static Limb LimbOf(Collider c) { return Body.Zones.TryGetValue(c, out var l) ? l : Limb.Chest; }

        static float Zone(Limb l)
        {
            switch (l)
            {
                case Limb.Head: return 1.65f;
                case Limb.ArmL: case Limb.ArmR: case Limb.ForearmL: case Limb.ForearmR: return .8f;
                case Limb.ThighL: case Limb.ThighR: case Limb.ShinL: case Limb.ShinR: return .8f;
                default: return 1;
            }
        }

        // ---------- a blow lands on a foe ----------
        public static float Strike(Foe f, Blow b)
        {
            if (!f.Alive || b.amount <= 0 || f.Untouchable) return 0;
            var hero = Hero.I; var s = hero.stats;
            bool critical = false;
            if (!b.periodic) b.amount *= Zone(b.limb);
            b.amount *= hero.traits.Against(ref b);
            if (b.weapon != null) b.amount *= 1 + Perks(f, b, s, hero);
            if (b.weapon != null && !b.periodic && !b.execution)
            {
                float chance = Mathf.Min(.8f, Arsenal.At(b.weapon, b.tier).crit + s.TotalCrit);
                if (Rng.Chance(chance)) { critical = true; b.amount *= 2 + s.critPower; }
            }
            b.amount = f.Soak(b.amount, ref b); if (b.amount <= 0) return 0;

            float dealt = Mathf.Min(f.health, b.amount); f.health -= b.amount; bool killing = f.health <= 0;
            if (b.weapon != null) hero.Learn(b.weapon, dealt * (1 + s.mastery));
            GameDev.Dealt(f, b.weapon, dealt);

            var h = new Hit { amount = b.amount, force = b.shove, type = b.type, point = b.point, dir = b.dir, normal = b.normal, crit = critical, killing = killing, weapon = b.weapon ?? "", by = hero.body, limb = b.limb };
            if (!b.periodic || killing) f.React(h, b); else f.Smoulder(b.amount);
            if (killing) Kill(f, h, b, critical);
            return dealt;
        }

        static float Perks(Foe f, in Blow b, Stats s, Hero hero)
        {
            float k = 0; var w = Arsenal.Get(b.weapon);
            if (f.kind.elite) k += s.elite;
            if (b.type == Dmg.Fire) k += s.fireDamage;
            if (b.type == Dmg.Shock) k += s.electric;
            if (w.melee) k += s.slice; if (b.weapon == s.relic) k += s.relicDamage;
            if (!b.direct || b.execution) return k;
            float d = Geo.FlatDistance(hero.Pos, f.Pos);
            if (d < 4) k += s.close; if (d > 10) k += s.far;
            if (f.health < f.maxHealth * .5f) k += s.wounded;
            if (f.Slowed) k += s.slowed;
            if (hero.ambushFor > 0) k += s.ambush;
            return k;
        }

        static void Kill(Foe f, in Hit h, in Blow b, bool critical)
        {
            Focus.Reward(critical || b.limb == Limb.Head || b.finisher);
            Match.Killed(f, h);
            // Bodies drop where they are killed; only blasts and the hammer send them anywhere.
            var last = h; last.force = Mathf.Min(h.force, b.type == Dmg.Blast ? 105 : b.type == Dmg.Blunt ? 80 : 45); f.Fall(last);
        }

        // ---------- pairings: what one weapon does after another ----------
        public static void Pairings(Foe f, ref Blow b)
        {
            var s = Hero.I.stats; string last = Time.time - f.lastHitAt < 3 ? f.lastHitBy : null;
            if (last != null && last != b.weapon)
            {
                if (b.weapon == "marksman" && last == "shotgun") { b.amount *= 1.5f; Combo("Shattershot||Coup de grâce"); }
                if (b.weapon == "revolver" && last == "carbine" || b.weapon == "carbine" && last == "revolver") { b.amount *= 1.3f; Hero.I.crossfireFor = 3; Combo("Double tap||Double frappe"); }
            }
            if (b.weapon == "smg" && f.exposed > 0) { b.amount *= 1.35f; Combo("Breach and clear||Brèche ouverte"); }
            f.lastHitBy = b.weapon; f.lastHitAt = Time.time;
            // Piercing rounds with a taste for weak points finish what is nearly dead.
            if (s.TotalCrit > 0 && s.pierce > 0 && !f.kind.boss && f.health < f.maxHealth * .2f) { b.execution = true; b.amount = Mathf.Max(b.amount, f.health * 2 + 1); }
        }

        public static void Afflict(Foe f, float burn, float frost, string weapon)
        {
            if (!f.Alive) return;
            if (burn > 0) f.Ignite(burn, weapon);
            if (frost > 0) f.slow = Mathf.Max(f.slow, frost);
            if (Hero.I.stats.frost > 0 && f.burning > 0 && f.Slowed && f.thermalWait <= 0)
            {
                f.thermalWait = 2; Combo("Thermal shock||Choc thermique"); Blast(f.Chest, 2.2f, 45 * Hero.I.stats.damage, Dmg.Blast, weapon, 0);
            }
        }

        static float comboAt; static string comboName;
        static void Combo(string name)
        {
            if (name == comboName && Time.unscaledTime - comboAt < 6) return;
            comboName = name; comboAt = Time.unscaledTime; Ev.Note(name, "");
        }

        // ---------- blasts ----------
        static readonly List<Foe> reached = new List<Foe>(64);

        static bool raising;
        // A car or a barrel of the town goes up: it told everyone, we hurt the bodies.
        public static void Foreign(Vector3 at, float radius, Dmg type)
        {
            if (raising || type != Dmg.Blast || !Hero.I) return; Cams.Bump(at, radius, 1); Horde.Hear(at, 34); reached.Clear(); foreach (var f in Horde.alive) if (f.Alive && Reach(at, f) < radius + f.kind.radius) reached.Add(f);
            foreach (var f in reached) BlastFoe(f, at + Vector3.up * .5f, radius, 150, type, null); if (Hero.I.Alive) BlastHero(Hero.I, at + Vector3.up * .3f, radius, 34, type);
        }
        // type Blast throws and breaks; Fire, Frost and Shock leave their mark. toHero: share of the damage the hero takes when inside.
        public static void Blast(Vector3 at, float radius, float damage, Dmg type, string weapon, float toHero, bool fromFoe = false)
        {
            var hero = Hero.I; var s = hero ? hero.stats : null;
            if (!fromFoe && type == Dmg.Blast && s != null && s.blast > 1 && s.blastRadius > 1) damage *= 1.25f;
            raising = true; Ev.Blast(at, radius, type); raising = false; Cams.Bump(at, radius, type == Dmg.Blast ? 1 : .4f); Horde.Hear(at, 34);
            reached.Clear(); foreach (var f in Horde.alive) if (Reach(at, f) < radius + f.kind.radius) reached.Add(f);
            foreach (var f in reached) BlastFoe(f, at, radius, damage, type, weapon);
            BlastProps(at, radius, damage, type);
            if (toHero > 0 && hero && hero.Alive) BlastHero(hero, at, radius, damage * toHero, type);
        }
        static float Reach(Vector3 at, Foe f)
        {
            var feet = f.Pos; return Geo.ToSegment(at, feet, feet + Vector3.up * f.body.height, out _);
        }

        static void BlastFoe(Foe f, Vector3 at, float radius, float damage, Dmg type, string weapon)
        {
            var c = f.Chest; float d = Reach(at, f); if (d > 1 && !Geo.Clear(at + Vector3.up * .15f, c)) return;
            var dir = Geo.FlatDir(at, c, f.transform.forward); float k = 1 - .45f * d / (radius + f.kind.radius);
            if (type == Dmg.Shock && (f.wet > 0 || Damp(f.Pos))) damage *= 1.5f;
            if (type == Dmg.Blast) f.exposed = 3;
            Strike(f, new Blow { amount = damage * k, shove = type == Dmg.Blast ? 260 * k : 30, point = c - dir * f.kind.radius, dir = (dir + Vector3.up * .45f).normalized, normal = -dir, type = type, limb = Limb.Chest, weapon = weapon });
            if (!f.Alive) return;
            switch (type)
            {
                case Dmg.Fire: if (f.wet <= 0) f.Ignite(5, null); break;
                case Dmg.Frost: f.Quench(); f.wet = Mathf.Max(f.wet, 4); f.chill = Mathf.Max(f.chill, 5); break;
                case Dmg.Shock: f.Shock(2.5f); break;
            }
        }

        static void BlastProps(Vector3 at, float radius, float damage, Dmg type)
        {
            var h = new Hit { amount = damage * .85f, force = type == Dmg.Blast ? 900 : 60, type = type, point = at, dir = Vector3.up, normal = Vector3.up, weapon = "" };
            if (Town.I) Town.I.Damage(at, radius, h);
        }

        static void BlastHero(Hero hero, Vector3 at, float radius, float damage, Dmg type)
        {
            var c = hero.Pos + Vector3.up; float d = Vector3.Distance(at, c); if (d > radius || !Geo.Clear(at + Vector3.up * .2f, c)) return;
            var dir = Geo.FlatDir(at, c, Vector3.back); hero.Hurt(new Hit { amount = damage * (1 - .5f * d / radius), force = 160, type = type, point = c - dir * .3f, dir = dir, normal = -dir, weapon = "" });
        }

        // ---------- everything that is not a foe ----------
        // A round, a blade or a jet meets a wall or a prop.
        public static void HitWorld(in RaycastHit r, Vector3 dir, float amount, float shove, Dmg type, string weapon)
        {
            var o = r.collider.GetComponentInParent<IHurt>(); var surf = o != null ? o.Surface : Town.I ? Town.I.SurfaceAt(r.point) : Surf.Stone;
            Ev.Impact(r.point, r.normal, dir, surf, type);
            o?.Hurt(new Hit { amount = amount, force = shove, type = type, point = r.point, dir = dir, normal = r.normal, weapon = weapon ?? "", by = Hero.I ? Hero.I.body : null });
        }

        public static bool Damp(Vector3 p) { return Town.I && Town.I.SurfaceAt(p) == Surf.Water; }
    }
}

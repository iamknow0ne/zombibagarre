using UnityEngine;

// Focus: a few seconds of slowed time, paid for with precise kills. Charge runs on real seconds, the fight on slowed ones.
// Numbers from BULLET-TIME-4.35.
namespace ZB.Play
{
    public static class Focus
    {
        const float least = 25, drain = 22, back = 5, delay = 2, rearm = 1.2f, longest = 6, scale = .32f; public const float DiveCost = 10;
        public static float charge = 100; public static bool on; static float held, wait, rest, blend;

        public static void Reset() { charge = 100; if (on) End(); held = wait = rest = blend = 0; Clock.focus = 1; Mirror(); }

        public static void Toggle()
        {
            if (on) { End(); return; }
            if (rest > 0 || charge < least || !Hero.I.Alive) { Ev.Ui("deny"); return; }
            on = true; held = 0; Ev.Focus(true); Hero.I.rumble.Play(.15f, .45f, 130);
        }
        public static void End() { if (!on) return; on = false; rest = rearm; wait = delay; Ev.Focus(false); }

        public static void Tick(float real)
        {
            rest -= real;
            if (on) { charge = Mathf.Max(0, charge - real * drain); held += real; if (charge <= 0 || held > longest || !Hero.I.Alive) End(); }
            else if ((wait -= real) <= 0) charge = Mathf.Min(100, charge + back * real);
            blend = Mathf.Lerp(blend, on ? 1 : 0, Geo.Ease(on ? 16 : 10, real)); if (!on && blend < .002f) blend = 0;
            Clock.focus = Hero.I.Alive ? 1 - (1 - scale) * blend : .35f; Mirror();             // the last moment is slow
        }
        // Little is earned while it runs, so a crowd cannot feed it forever.
        public static void Reward(bool precise) { charge = Mathf.Min(100, charge + (on ? 3 : precise ? 16 : 10)); }
        public static bool PayDive() { if (!on || charge < DiveCost) return false; charge -= DiveCost; return true; }
        static void Mirror() { Run.focus = charge / 100; Run.focusOn = on; }
    }

    // The survivor's own ability (SurvivorAbilities.js).
    public sealed class Traits
    {
        readonly string who; readonly Hero hero; float opening, recon, recovery, breach, cadence;
        public Traits(Hero h, string id) { hero = h; who = id; }
        public void Tick(float dt)
        {
            opening -= dt; recon -= dt; recovery -= dt; breach -= dt; cadence -= dt;
            if (who == "saint" && recovery <= 0 && hero.health <= hero.stats.maxHealth * .3f && hero.Alive) { recovery = 30; hero.Heal(18); Ev.Note("Last responder||Dernier secours", "+18"); }
        }
        public void Dodged() { if (who == "rook" && recon <= 0) { opening = 3; recon = 5; } }
        public float Against(ref Blow b)
        {
            if (b.periodic || b.execution) return 1;
            if (who == "rook" && opening > 0 && b.direct && (b.type == Dmg.Bullet || b.type == Dmg.Pellet)) { opening = 0; return 1.5f; }
            if (who == "torque" && b.type == Dmg.Blast) { if (breach <= 0) { breach = 8; hero.armour = Mathf.Max(hero.armour, 8); } return 1.2f; }
            return who == "vesper" && b.finisher ? 1.25f : 1;
        }
        public void Finisher() { if (who != "vesper" || cadence > 0) return; cadence = 2.5f; hero.Heal(4); hero.dodgeWait = Mathf.Max(0, hero.dodgeWait - .5f); }
        public float Dressing => who == "saint" ? 12 : 0;
        public bool Primed => opening > 0;
    }
}

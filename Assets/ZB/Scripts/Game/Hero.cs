using System.Collections.Generic;
using UnityEngine;

// The survivor the player controls. This file: life, wounds, timers, what the interface sees.
// HeroMove: feet. HeroGuns: aiming and shooting. HeroBlade: blades, shoves, finishers. HeroThrow: ordnance.
namespace ZB.Play
{
    public sealed partial class Hero : MonoBehaviour, IHurt
    {
        public static Hero I;
        public Body body; public Stats stats; public Traits traits; public Rumble rumble; public string who;
        public float health, armour, dodgeWait, ambushFor, crossfireFor, overdriveFor, doubleFor, mired;
        public Vector3 velocity, facing = Vector3.forward; public bool god;
        float hurtWait, staggerFor, regenTick; CharacterController feet;
        static readonly Dictionary<string, float> clips = new Dictionary<string, float>();

        public Vector3 Pos => transform.position;
        public Vector3 Chest => body.chest ? body.chest.position : Pos + Vector3.up * 1.25f;
        public bool Alive => health > 0;
        public Surf Surface => Surf.Flesh;
        public bool LastHurtLanded { get; private set; }

        // ---------- arriving ----------
        public static Hero Create(string id, string weapon, Vector3 at, Rumble rumble)
        {
            var b = Make.Hero(id); b.transform.SetPositionAndRotation(at, Quaternion.identity);
            // The hero's own body never stops the hero's own bullets.
            foreach (var c in b.GetComponentsInChildren<Collider>(true)) if (c.gameObject.layer == Layer.Limb) c.gameObject.layer = Layer.Actor;
            var h = b.gameObject.AddComponent<Hero>(); I = h; h.body = b; h.who = id; h.rumble = rumble; h.Rebuild(); h.traits = new Traits(h, id);
            h.health = h.stats.maxHealth; h.armour = h.stats.waveShield; h.grenades = h.stats.grenades; h.SetUpFeet(); h.Arm(weapon); Run.heroBody = b; Dressed(b); h.Publish(); return h;
        }

        // Numbers change with cards, skills and shop: rebuild them and keep the wounds.
        public static System.Action<Body> Dressed = delegate { };                    // the cast colours the clothes
        public void Refit() { Rebuild(); Dressed(body); if (hands[0] != null) { int w = 0; foreach (var g in hands) if (g != null) { g.def = Gear.Tuned(Arsenal.At(g.def.id, g.def.tier)); w++; } } }
        public void Rebuild() { stats = Progress.Build(who); health = Mathf.Min(health, stats.maxHealth); }

        // ---------- every frame ----------
        public void Tick(float dt)
        {
            if (!Alive) { Publish(); return; }
            if (car) { Ride(dt); return; }                                          // Drive/HeroDrive.cs
            Timers(dt); traits.Tick(dt); Aim();
            Choices(); Feet(dt); Blade(dt); Guns(dt); Throwing(dt);
            if (Hooking) { body.Hang(hookAt.at); body.Drive(Vector3.zero, facing, hookAt.at, 0); } else body.Drive(velocity, facing, aimPoint, aimAmount); Publish();
        }

        void Timers(float dt)
        {
            dodgeWait = Mathf.Max(0, dodgeWait - dt); hurtWait -= dt; ambushFor -= dt; crossfireFor -= dt; overdriveFor -= dt; doubleFor -= dt; mired -= dt; staggerFor -= dt; shoveWait -= dt; busy -= dt;
            if (stats.regen > 0 && (regenTick += dt) > .25f) { health = Mathf.Min(stats.maxHealth, health + stats.regen * regenTick * (stats.lifeSteal > 0 ? 2 : 1)); regenTick = 0; }
        }

        // Buttons that start something. Each press waits in Controls until it can be honoured.
        void Choices()
        {
            if (Controls.Down(Do.Focus)) Focus.Toggle();
            if (Controls.Down(Do.NextThrow)) NextThrowable();
            if (move == Move.Free && busy <= 0) WeaponKeys();
            if (CanDodge && Controls.Take(Do.Dodge, .3f)) StartDodge();
            if (move != Move.Free || staggerFor > 0) return;
            if (Controls.Wants(Do.Melee, .25f)) StartMelee();
        }

        // ---------- wounds ----------
        public void Hurt(in Hit h)
        {
            LastHurtLanded = false; if (!Alive || god || GameDev.god || Run.phase != "play") return;
            if (Untouchable) { if (Dodging) Slipped(); return; }
            if (hurtWait > 0) return; float share = Shielded(h); if (share <= 0) return;      // a car takes most of it: Drive/HeroDrive.cs
            LastHurtLanded = true; hurtWait = .5f; float left = Absorb(h.amount * share * (1 - stats.TotalResistance));
            health = Mathf.Max(0, health - left); var told = h; told.killing = health <= 0; Match.Struck(left);
            Ev.HeroHurt(told); body.Flinch(told); velocity += Vector3.ClampMagnitude(Geo.Flat(h.dir) * (h.force / 75), 6);
            Cams.Struck(h.dir, Mathf.Clamp01(.3f + left / 45)); rumble.Play(.85f, .45f, 210); if (h.force > 230) staggerFor = .3f;
            if (health <= 0) Die(told);
        }
        // Burning ground and acid: slow, steady, no flinch.
        public void Seep(float amount, Dmg type)
        {
            if (!Alive || god || GameDev.god || Run.phase != "play") return; float left = Absorb((car ? amount * .15f : amount) * Difficulty.Now.damage * (1 - stats.TotalResistance)); Match.damageTaken += left; health = Mathf.Max(0, health - left);
            var h = new Hit { amount = amount, type = type, point = Pos, dir = Vector3.up, normal = Vector3.up, weapon = "", killing = health <= 0 }; Ev.HeroHurt(h); if (health <= 0) Die(h);
        }
        float Absorb(float amount) { float a = Mathf.Min(armour, amount); armour -= a; return amount - a; }
        public void Heal(float n) { if (Alive) health = Mathf.Min(stats.maxHealth, health + n); }

        void Die(in Hit h)
        {
            if (swing != null) EndSwing(); StopPreview(); Focus.End(); velocity = Vector3.zero; body.Hidden(false); body.Die(h); feet.enabled = false; Publish(); Match.HeroFell();
        }

        // Something passed through the space the hero just left: that is worth a little Focus.
        public void Slipped()
        {
            if (slipped) return; slipped = true; GameDev.slipped++; Focus.charge = Mathf.Min(100, Focus.charge + 12); Clock.Catch(.07f, .25f); rumble.Play(.05f, .4f, 60);
        }

        // Plays one of the body's actions so that it lasts exactly this long.
        float Play(string action, float seconds)
        {
            string key = who + action + (hands[0] != null ? hands[0].def.id : ""); if (!clips.TryGetValue(key, out float natural)) clips[key] = natural = Mathf.Max(.05f, body.Act(action));
            body.Act(action, natural / Mathf.Max(.05f, seconds)); return seconds;
        }

        // Seconds until the blow of an action lasting this long: from the cast when it knows, else the usual share.
        public static System.Func<Body, string, float> ContactOf;
        float Contact(string action, float seconds, float usual)
        {
            string key = who + action + (hands[0] != null ? hands[0].def.id : ""); if (ContactOf == null || !clips.TryGetValue(key, out float natural)) return usual; return Mathf.Clamp(ContactOf(body, action) * seconds / natural, seconds * .12f, seconds * .6f);
        }

        // ---------- what the interface reads ----------
        public void Publish()
        {
            Run.health = health; Run.healthMax = stats.maxHealth; Run.armour = armour; Run.armourMax = Mathf.Max(60, stats.waveShield); Run.dodge = 1 - Mathf.Clamp01(dodgeWait / DodgeWait);
            Run.aiming = aimAmount > .5f; Run.throwables = grenades; Run.throwable = throwable;
            Show(ref Run.right, hands[0]); Show(ref Run.left, hands[1]);
            Run.effects.Clear(); Effect("overdrive", overdriveFor, 12); Effect("double", doubleFor, 15); Effect("freeze", Match.coldFor, 8); Effect("ambush", stats.ambush > 0 ? ambushFor : 0, 3); Effect("primed", traits != null && traits.Primed ? 1 : 0, 1);
        }
        static void Effect(string id, float left, float total) { if (left > 0) Run.effects.Add((id, left, total)); }
        void Show(ref Slot slot, Gun g)
        {
            if (g == null) { slot = null; return; } slot ??= new Slot();
            slot.id = g.def.id; slot.tier = g.def.tier; slot.mastery = Arsenal.Progress(mastery[g.def.index]); slot.ammo = g.def.melee ? 0 : g.ammo; slot.magazine = g.def.melee ? 0 : Magazine(g.def); slot.reload = g.reload > 0 ? 1 - g.reload / g.reloadTotal : -1;
        }
    }
}

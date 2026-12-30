using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The seams between systems. Everyone reads this file; only the lead changes it.
// Systems talk through Ev (events), the abstract classes below, and the factories in Make.
namespace ZB
{
    public static class Layer
    {
        public const int Ground = 6, Prop = 7, Actor = 8, Debris = 9, Limb = 10;
        public const int Solid = (1 << 0) | (1 << Ground) | (1 << Prop);
        public const int Shootable = Solid | (1 << Limb);
    }

    public enum Surf { Asphalt, Stone, Plaster, Wood, Metal, Glass, Flesh, Water, Dirt, Cloth }
    public enum Dmg { Bullet, Pellet, Blade, Blunt, Fire, Frost, Shock, Blast }
    public enum View { Top, Shoulder }

    public struct Hit
    {
        public float amount, force;     // force in newton-seconds, for shoves and ragdolls
        public Dmg type;
        public Vector3 point, dir, normal;
        public bool crit, killing;
        public string weapon;           // id in Arsenal, "" for the world
        public Component by;            // who did it, may be null
        public Limb limb;               // Limb.None when it was not a body
    }

    public enum Limb { None, Head, Chest, Belly, ArmL, ArmR, ForearmL, ForearmR, ThighL, ThighR, ShinL, ShinR }

    // Anything a weapon can reach: foes, the hero, walls, props. Found with GetComponentInParent<IHurt>().
    public interface IHurt { Surf Surface { get; } bool Alive { get; } void Hurt(in Hit h); }

    // ---------- events: raised by the game, listened to by effects, sound and interface ----------
    public static class Ev
    {
        public static Action<string, Vector3, Vector3> Shot = delegate { };             // weapon id, muzzle, direction
        public static Action<Vector3, Vector3, Vector3> Tracer = delegate { };          // from, to, direction
        public static Action<Vector3, Vector3, Vector3, Surf, Dmg> Impact = delegate { };// point, normal, incoming dir, surface, type
        public static Action<Body, Hit> FoeHit = delegate { };
        public static Action<Body, Hit> FoeDied = delegate { };
        public static Action<Hit> HeroHurt = delegate { };
        public static Action HeroDied = delegate { };
        public static Action<Vector3, float, Dmg> Blast = delegate { };                 // centre, radius, type
        public static Action<Vector3, float, float> Fire = delegate { };                // centre, radius, seconds: burning ground
        public static Action<string, Vector3, float> Swing = delegate { };              // melee weapon id, position, 0..1 weight
        public static Action<string, string> Weapon = delegate { };                     // weapon id, "reload" "reloaded" "empty" "draw" "holster"
        public static Action<Surf, Vector3, float> Step = delegate { };                 // surface, foot position, loudness 0..1
        public static Action<Body, string> Voice = delegate { };                        // body, "idle" "alert" "attack" "pain" "death" "roar"
        public static Action<int> WaveStart = delegate { };
        public static Action<int> WaveClear = delegate { };
        public static Action<Body> BossStart = delegate { };
        public static Action<string, Vector3> Pickup = delegate { };
        public static Action<string, Vector3, float> Cue = delegate { };                // one sound by its name, where, how loud (nothing happens when there is no such sound)
        public static Action<string, string> Note = delegate { };                       // title, text: a short message on screen
        public static Action<string> Phase = delegate { };                              // Run.phase changed
        public static Action<bool> Focus = delegate { };                                // bullet time on or off
        public static Action<Vector3, Surf, float> Broke = delegate { };                // a piece of the town broke: where, what, how big in metres
        public static Action<string> Ui = delegate { };                                 // "hover" "click" "back" "buy" "deny" "level"
    }

    // ---------- the shape the game and the art agree on ----------
    // A character. The cast supplies it; the game drives it. +Z is forward, the pivot is between the feet.
    public abstract class Body : MonoBehaviour
    {
        public string id = "";           // "rook" "walker" "warden" ...
        public int seed;
        public float height = 1.8f, radius = .32f;
        public Transform head, chest, handR, handL;
        // velocity in world space, where the chest should face, what the weapon points at, how much it aims (0 relaxed .. 1 sighted)
        public abstract void Drive(Vector3 velocity, Vector3 face, Vector3 aimAt, float aim);
        // "reload" "throw" "dodge" "melee1".."melee3" "swap" "interact" for heroes; "attack" "attack2" "roar" "rise" "leap" "spit" for foes. Returns its length in seconds
        public abstract float Act(string action, float speed = 1);
        public abstract void Hold(WeaponModel right, WeaponModel left);  // either may be null
        public abstract void Flinch(in Hit h);                           // a reaction laid over whatever is playing
        public abstract bool Sever(Limb limb, in Hit h);                 // true if something came off
        public abstract void Die(in Hit h);                              // falls, stays, is cleaned up by the cast's own budget
        public virtual void Tint(Dmg type, float amount) { }             // charred, frosted, electrified: 0..1
        public virtual float Recoil { set { } }                          // a kick, 0..1
        public virtual void Stoop(float metres) { }                      // this frame: under something low, so much lower than he stands
        public virtual void Hang(Vector3 from) { }                       // this frame: on a line, one arm up to that point
        public virtual void Land(float weight) { }                       // came down on the feet: 0..1
        public virtual void Cling(Vector3 wall) { }                      // this frame: climbing; the way out of the wall
        public virtual void Hidden(bool on) { }                          // hero seen too close by the camera
        public static readonly Dictionary<Collider, Limb> Zones = new Dictionary<Collider, Limb>(); // colliders on Layer.Limb
    }

    // A weapon in the hand. +Z is the barrel, +Y up, the pivot is the right hand's grip.
    public class WeaponModel : MonoBehaviour
    {
        public string id = "";
        public int tier;                                   // 0 field, 1 modified, 2 elite, 3 signature
        public Transform muzzle, eject, gripL, sight, tipA, tipB, magazine; // tipA..tipB is a blade's edge. Any may be null
        public bool melee, oneHand;
        public virtual void Fire() { }                     // bolt, slide, shell
        public virtual void Reload(float t) { }            // 0..1 through the reload; negative when not reloading
        public virtual void Heat(float t) { }              // 0..1 barrel glow
    }

    // The town. World supplies it; everyone asks it.
    public abstract class Town : MonoBehaviour
    {
        public static Town I;
        public string id = "saint-roch";
        public Bounds bounds;
        public Vector3 start = Vector3.zero;                // where the hero begins
        public readonly List<Vector3> gates = new List<Vector3>();   // where the infected come in, out of sight
        public readonly Dictionary<string, (Vector3 at, float yaw)> fronts = new Dictionary<string, (Vector3, float)>();   // where the people who stayed keep their counters
        public readonly List<Vector3> caches = new List<Vector3>();  // where supplies may appear
        public float wet = 1;                               // 0 dry .. 1 soaked
        public abstract IEnumerator Build(string townId, int seed);  // yields while it works
        public abstract Surf SurfaceAt(Vector3 p);
        public abstract float Height(Vector3 p);
        public abstract void Damage(Vector3 p, float radius, in Hit h);  // blasts and heavy blows; single bullets arrive through IHurt
        public abstract void Hour(float hour);              // 0..24
        public abstract void Weather(string kind);          // "clear" "rain" "storm" "fog"
        public abstract void SeeThrough(Vector3 hero, View view); // called each frame: open up what hides the hero from the camera
    }

    // ---------- run state: written by the game, read by the interface ----------
    public class Card { public string id, name, text, rarity, icon; public int rank, max; }
    public class Slot { public string id; public int ammo, magazine; public float reload = -1; public int tier; public float mastery; }
    public static class Run
    {
        public static string phase = "boot";               // boot loading menu play pause cards page dead won
        public static string hero = "rook", town = "saint-roch", difficulty = "standard";
        public static int wave, waves = 32, foesLeft, foesTotal, kills, score, streak, level = 1, coins;
        public static float health = 100, healthMax = 100, armour, armourMax, focus = 1, dodge = 1, xp, xpNext = 100, time, loading;
        public static float lull;                          // seconds until the next wave, 0 while fighting
        public static bool focusOn, aiming;
        public static View view = View.Top;
        public static Slot right, left;                    // left is null with one weapon or a blade
        public static int throwables; public static string throwable = "frag";
        public static Body heroBody, boss; public static float bossHealth, bossMax; public static string bossName = ""; public static int bossPhase = 1;
        public static readonly List<Card> offer = new List<Card>();
        public static Action<int> Pick = delegate { };     // the interface calls this with the chosen card
        public static readonly List<Card> owned = new List<Card>();
        public static readonly List<(string id, float left, float total)> effects = new List<(string, float, float)>();
        public static string page = "";                    // with phase "page": whose counter, "map" or "outfit"
        public static string hint = "";                    // context prompt, "" for none
        public static string device = "keyboard";          // keyboard gamepad touch
        public static readonly List<Vector3> foeSpots = new List<Vector3>(); // for the compass, refreshed a few times a second
    }

    // Commands the interface gives the game.
    public static class Cmd
    {
        public static Action<string, string> Start = delegate { };   // hero id, first weapon id
        public static Action Resume = delegate { }, Pause = delegate { }, Quit = delegate { }, Restart = delegate { };
        public static Action<string> SwitchView = delegate { };      // "top" "shoulder"
    }

    // ---------- factories: each system plugs its own in at load; the stand-ins keep everyone else working ----------
    public static class Make
    {
        public static Func<string, Body> Hero = id => StandIn.Body(id, new Color(.25f, .4f, .6f), 1.8f);
        public static Func<string, int, Body> Foe = (kind, seed) => StandIn.Body(kind, new Color(.4f, .5f, .3f), kind == "brute" ? 2.3f : kind == "warden" ? 4.2f : 1.75f);
        public static Func<string, int, WeaponModel> Weapon = (id, tier) => StandIn.Weapon(id);
        public static Func<Town> Town = () => StandIn.Town();
    }
}

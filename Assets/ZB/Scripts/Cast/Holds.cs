using UnityEngine;

namespace ZB.Cast
{
    // How each sort of weapon is carried. Positions are in metres from the right shoulder joint, x right, y up, z towards the target.
    public class Hold
    {
        public string name; public bool melee, pair, oneHand;
        public Vector3 aimed, ready, run;               // where the right grip is: on target, at the ready, sprinting
        public Vector3 readyTurn, runTurn;              // how the weapon is turned there: pitch down, yaw left, roll
        public float blade;                             // how far the chest turns side-on, degrees
        public float crouch, lean;                      // weight in the stance
        public Vector3 kick;                            // recoil: back (m), up (degrees), shoulder push
        public string strike;                           // melee: name of its three-hit chain
        public float strikeRate = 1.5f;
        public Vector3 carry, carryTurn;                // melee at rest: angles of the right hand
        public float holsterAt;                         // 0 hip, 1 back

        public static readonly Hold Pistol = new Hold { name = "pistol", oneHand = true, aimed = new Vector3(-.13f, .115f, .50f), ready = new Vector3(-.12f, -.24f, .33f), run = new Vector3(-.02f, -.20f, .24f), readyTurn = new Vector3(38, -14, 0), runTurn = new Vector3(22, -30, 0), blade = 10, crouch = .012f, lean = 5, kick = new Vector3(.035f, 9, .6f) };
        public static readonly Hold Pair = new Hold { name = "pair", oneHand = true, pair = true, aimed = new Vector3(-.03f, .055f, .50f), ready = new Vector3(.02f, -.27f, .30f), run = new Vector3(.05f, -.22f, .18f), readyTurn = new Vector3(34, 4, 0), runTurn = new Vector3(20, 0, 0), blade = 0, crouch = .015f, lean = 6, kick = new Vector3(.045f, 11, .6f) };
        public static readonly Hold Rifle = new Hold { name = "rifle", aimed = new Vector3(-.020f, .062f, .265f), ready = new Vector3(-.09f, -.23f, .20f), run = new Vector3(-.06f, -.20f, .20f), readyTurn = new Vector3(30, -36, 8), runTurn = new Vector3(-24, -58, 16), blade = 17, crouch = .015f, lean = 7, kick = new Vector3(.030f, 2.6f, 1) };
        public static readonly Hold Shotgun = new Hold { name = "shotgun", aimed = new Vector3(-.020f, .052f, .260f), ready = new Vector3(-.08f, -.25f, .19f), run = new Vector3(-.06f, -.21f, .20f), readyTurn = new Vector3(26, -34, 6), runTurn = new Vector3(-26, -58, 16), blade = 18, crouch = .02f, lean = 9, kick = new Vector3(.075f, 9, 1.7f) };
        public static readonly Hold Launcher = new Hold { name = "launcher", aimed = new Vector3(-.03f, .02f, .24f), ready = new Vector3(-.02f, -.30f, .16f), run = new Vector3(-.05f, -.26f, .18f), readyTurn = new Vector3(18, -24, 0), runTurn = new Vector3(-16, -50, 10), blade = 22, crouch = .025f, lean = 6, kick = new Vector3(.085f, 11, 1.9f) };
        public static readonly Hold Flame = new Hold { name = "flame", aimed = new Vector3(-.02f, -.34f, .16f), ready = new Vector3(-.02f, -.40f, .12f), run = new Vector3(-.03f, -.36f, .12f), readyTurn = new Vector3(14, -26, 0), runTurn = new Vector3(4, -44, 0), blade = 20, crouch = .02f, lean = 6, kick = new Vector3(.010f, .8f, .4f) };
        public static readonly Hold Katana = new Hold { name = "katana", melee = true, strike = "katana", crouch = .05f, lean = 4, strikeRate = 1.55f, holsterAt = 0 };
        public static readonly Hold Twin = new Hold { name = "twin", melee = true, pair = true, strike = "twin", crouch = .06f, lean = 6, strikeRate = 1.7f, holsterAt = 1 };
        public static readonly Hold Axe = new Hold { name = "axe", melee = true, strike = "axe", crouch = .04f, lean = 5, strikeRate = 1.5f, holsterAt = 1 };
        public static readonly Hold Spear = new Hold { name = "spear", melee = true, strike = "spear", crouch = .06f, lean = 5, strikeRate = 1.6f, holsterAt = 1 };
        public static readonly Hold Hammer = new Hold { name = "hammer", melee = true, strike = "hammer", crouch = .05f, lean = 4, strikeRate = 1.35f, holsterAt = 1 };

        public static Hold For(WeaponModel r, WeaponModel l)
        {
            if (!r) return null; string id = (r.id + " " + r.name).ToLowerInvariant(); bool Is(params string[] w) { foreach (var x in w) if (id.Contains(x)) return true; return false; }
            if (r.melee || Is("katana", "dual", "twin", "axe", "spear", "hammer"))
            { if (l || Is("dual", "twin")) return Twin; if (Is("axe", "hache")) return Axe; if (Is("spear", "lance", "pike")) return Spear; if (Is("hammer", "masse", "sledge")) return Hammer; return Katana; }
            if (l) return Pair; if (Is("flame")) return Flame; if (Is("launcher", "grenade", "rocket")) return Launcher; if (Is("shotgun", "pump")) return Shotgun; if (r.oneHand || Is("pistol", "revolver")) return Pistol; return Rifle;
        }
    }

    // Finger bends, degrees per joint. x = thumb side ... closed around something of a given thickness.
    public static class Grip
    {
        // first, middle, last joint of index..little finger
        static readonly Vector3 Fist = new Vector3(62, 88, 50), Trigger = new Vector3(28, 52, 26), Support = new Vector3(38, 52, 30), Open = new Vector3(14, 22, 14), Flat = new Vector3(4, 8, 6);
        public enum Shape { Relaxed, Handle, Trigger, Support, Open }

        // rotation of finger f (0 thumb .. 4 little), joint i, on side s (-1 left, +1 right)
        public static Quaternion Bend(Shape shape, int f, int i, float s)
        {
            if (f == 0) return Thumb(shape, i, s);
            Vector3 v = shape == Shape.Handle ? Fist : shape == Shape.Trigger ? (f == 1 ? Trigger : Fist * .97f) : shape == Shape.Support ? Support * (1 + .06f * f) : shape == Shape.Open ? Flat : Open * (1 + .12f * f);
            float spread = shape == Shape.Open ? (f - 2.4f) * 5 : shape == Shape.Support ? (f - 2.4f) * 3 : (f - 2.4f) * 1.5f; return Quaternion.Euler(0, i == 0 ? spread * s : 0, 0) * Quaternion.Euler(0, 0, -v[i] * s);
        }
        static Quaternion Thumb(Shape shape, int i, float s)
        {
            Vector3 a; switch (shape)
            {   // x: roll about the thumb, y: across the palm, z: bend towards it
                case Shape.Handle: a = i == 0 ? new Vector3(38, -14, -34) : i == 1 ? new Vector3(0, 24, -22) : new Vector3(0, 34, -10); break;
                case Shape.Trigger: a = i == 0 ? new Vector3(34, -10, -26) : i == 1 ? new Vector3(0, 14, -12) : new Vector3(0, 16, -4); break;
                case Shape.Support: a = i == 0 ? new Vector3(26, -22, -10) : i == 1 ? new Vector3(0, 6, -8) : new Vector3(0, 12, 0); break;
                default: a = i == 0 ? new Vector3(14, -8, -10) : i == 1 ? new Vector3(0, 8, -8) : new Vector3(0, 10, 0); break;
            }
            return Quaternion.Euler(a.x, a.y * s, a.z * s);
        }
    }
}

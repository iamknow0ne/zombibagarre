using System.Collections.Generic;
using UnityEngine;

namespace ZB.Cast
{
    // The one skeleton everybody shares. In its T-pose every bone is unrotated, so a rotation in a
    // motion clip means the same thing on a child-sized waiter and on a 2.3 m brute.
    // Names and order must match BONES in Tools/Cast/mh.py.
    public static class Rig
    {
        public const int Hips = 0, Spine = 1, Chest = 2, Upper = 3, Neck = 4, Head = 5, Jaw = 6, EyeL = 7, EyeR = 8;
        // each arm: clavicle, arm, upper-arm twist, forearm, forearm twist, hand, then 5 fingers of 3
        public const int ArmBlock = 21, L = 9, R = 30;
        public const int Clav = 0, Arm = 1, ArmT = 2, Fore = 3, ForeT = 4, Hand = 5, Fingers = 6;
        public const int ThighL = 51, ShinL = 52, FootL = 53, ToeL = 54, ThighR = 55, ShinR = 56, FootR = 57, ToeR = 58;
        public const int Count = 59;

        public static readonly string[] Names;
        public static readonly int[] Parent;

        static Rig()
        {
            var n = new List<string> { "hips", "spine", "chest", "upper", "neck", "head", "jaw", "eyeL", "eyeR" };
            var p = new List<int> { -1, 0, 1, 2, 3, 4, 5, 5, 5 };
            foreach (var s in new[] { "L", "R" })
            {
                int b = n.Count;
                n.AddRange(new[] { "clav" + s, "arm" + s, "armT" + s, "fore" + s, "foreT" + s, "hand" + s });
                p.AddRange(new[] { Upper, b, b, b + Arm, b + Fore, b + Fore });
                foreach (var f in new[] { "thumb", "index", "mid", "ring", "pinky" })
                    for (int i = 1; i <= 3; i++) { p.Add(i == 1 ? b + Hand : n.Count - 1); n.Add(f + i + s); }
            }
            foreach (var s in new[] { "L", "R" })
            {
                int b = n.Count;
                n.AddRange(new[] { "thigh" + s, "shin" + s, "foot" + s, "toe" + s });
                p.AddRange(new[] { Hips, b, b + 1, b + 2 });
            }
            Names = n.ToArray(); Parent = p.ToArray();
        }

        // which part of the body a bone belongs to, for hit zones and severed limbs
        public static Limb LimbOf(int b)
        {
            if (b == Hips || b == Spine) return Limb.Belly;
            if (b == Chest || b == Upper) return Limb.Chest;
            if (b <= EyeR) return Limb.Head;
            if (b < ThighL)
            {
                bool left = b < R; int k = b - (left ? L : R);
                if (k == Clav) return Limb.Chest;
                if (k <= ArmT) return left ? Limb.ArmL : Limb.ArmR;
                return left ? Limb.ForearmL : Limb.ForearmR;
            }
            if (b == ThighL) return Limb.ThighL;
            if (b == ThighR) return Limb.ThighR;
            return b < ThighR ? Limb.ShinL : Limb.ShinR;
        }

        // the bone at which a limb comes off
        public static int RootOf(Limb l)
        {
            switch (l)
            {
                case Limb.Head: return Neck;
                case Limb.ArmL: return L + Arm;
                case Limb.ArmR: return R + Arm;
                case Limb.ForearmL: return L + Fore;
                case Limb.ForearmR: return R + Fore;
                case Limb.ThighL: return ThighL;
                case Limb.ThighR: return ThighR;
                case Limb.ShinL: return ShinL;
                case Limb.ShinR: return ShinR;
                case Limb.Chest: return Chest;
                default: return Hips;
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ZB.Cast
{
    // The Bloom Mother. Nothing recorded moves her: six feet that stay where they stepped, and a trunk, arms, petals and cage
    // that go through a few key poses per action. A blow lands at 45 % of its action. See docs/JOIN-Bloom.md.
    //   "arrive" "roar" "roots" "seeds" "brood" "sweep" "stagger" "reel" "opening"
    public class BloomMother
    {
        // hip: how far the trunk moves; back and head: bend, turn, lean in degrees; r, l: the hands, in body space, model metres; reach: how much the arms grow;
        // flare: petals, 1 raised, 0 at rest, -1 closed down; tilt: all petals to one side; cage: ribs parted; round, whip: the left arm as a lash; depth: under the ground
        struct State { public Vector3 hip, back, head, r, l; public float rr, rl, curl, flare, tilt, cage, round, whip, depth, wide, jaw; }
        struct Key { public float t; public State s; public bool snap; }
        public const float Contact = .45f;

        readonly FoeBody b; readonly CastLook look; readonly Quaternion[] rest; readonly Leg[] legs = new Leg[6]; readonly List<Leaf> petals = new List<Leaf>(), ribs = new List<Leaf>(); readonly Vector3 heartAt;
        class Leg { public int b0, b1, b2, b3; public Vector3 home, ankle, j1, j2, j3, d12, d23; public float l1, l2, yaw; public Vector3 foot, from, to; public float t = 1, time = .3f; public bool set; }
        class Leaf { public Transform a, b; public Vector3 axis; public float side, phase; public bool low; }
        State cur; Key[] keys = new Key[12]; int n; string act = ""; float time, length = 1, rate = 1, clock, beat, pulse, rage, dying = -1, hold, light = 1; Vector3 was, lag, lagV; float lastYaw, turning; int struck; bool shown, buried;

        public Transform heart;                             // the weak point: Limb.Chest belongs to it alone
        public float Rage = -1;                             // 0..1 to force the second phase, below 0 to follow Run.bossPhase
        public float Bare => Mathf.Clamp01(hold);           // how far the cage stands open right now, 0..1
        public bool Busy => act != ""; public string Doing => act; public float Hit => act == "" ? .4f : length * Contact / rate;
        public System.Action<string, int, Vector3> Beat;    // an action's moments as they happen: name, which one, where. See the table in docs/JOIN-Bloom.md
        public System.Action<Vector3> Footfall;

        public BloomMother(FoeBody body)
        {
            b = body; look = b.look; heart = Bone("heart"); heartAt = look.joints[At("heart")]; b.chest = heart; b.skin.localBounds = new Bounds(new Vector3(0, .3f, 0), new Vector3(5.4f, 5.4f, 5.4f));
            rest = new Quaternion[b.bones.Length]; for (int i = 0; i < rest.Length; i++) { int p = i < Rig.Count ? Rig.Parent[i] : look.extraParents[i - Rig.Count]; rest[i] = p < 0 ? look.bind[i] : Quaternion.Inverse(look.bind[p]) * look.bind[i]; }
            for (int k = 0; k < 6; k++)
            {
                var g = legs[k] = new Leg { b0 = At("leg" + k + "0"), b1 = At("leg" + k + "1"), b2 = At("leg" + k + "2"), b3 = At("leg" + k + "3") }; var J = look.joints; g.j1 = J[g.b1]; g.j2 = J[g.b2]; g.j3 = J[g.b3]; var o = new Vector3(g.j3.x, 0, g.j3.z).normalized; g.home = o * .99f; g.ankle = g.j3 - g.home; g.d12 = g.j2 - g.j1; g.d23 = g.j3 - g.j2; g.l1 = g.d12.magnitude; g.l2 = g.d23.magnitude; g.yaw = Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg;
            }
            for (int i = 0; At("petal" + i) >= 0; i++) petals.Add(Make("petal" + i, "petaltip" + i, i >= 7, i)); for (int i = 0; At("cage" + i) >= 0; i++) ribs.Add(Make("cage" + i, "cagetip" + i, false, i));
        }
        int At(string s) { int i = System.Array.IndexOf(look.extraNames, s); return i < 0 ? -1 : i + Rig.Count; }
        Transform Bone(string s) { int i = At(s); return i < 0 ? null : b.bones[i]; }
        Leaf Make(string a, string t, bool low, int i) { var j = look.joints[At(a)]; var o = new Vector3(j.x, 0, j.z + (a[0] == 'p' && !low ? .04f : 0)).normalized; return new Leaf { a = Bone(a), b = Bone(t), axis = Vector3.Cross(Vector3.up, o), side = o.x, phase = i * 1.7f, low = low }; }

        // where she can be hit; called while the body is built, instead of a person's twelve capsules
        public static void Zones(Person p)
        {
            var l = p.look; int X(string s) { return System.Array.IndexOf(l.extraNames, s) + Rig.Count; } var J = l.joints; const Limb Wood = Limb.ThighL;
            p.Block(Limb.Belly, Limb.Belly, Rig.Chest, new Vector3(0, 1.22f, -.10f), new Vector3(0, 1.78f, -.10f), .25f); p.Block(Limb.Chest, Limb.Chest, X("heart"), J[X("heart")] + new Vector3(0, -.05f, .03f), J[X("heart")] + new Vector3(0, .05f, .03f), .205f); p.Block(Limb.Head, Limb.Head, Rig.Head, J[Rig.Head] + new Vector3(0, .02f, .03f), J[Rig.Head] + new Vector3(0, .16f, .03f), .15f);
            for (int s = 0; s < 2; s++) { int o = s == 0 ? Rig.L : Rig.R; p.Block(s == 0 ? Limb.ArmL : Limb.ArmR, s == 0 ? Limb.ArmL : Limb.ArmR, o + Rig.Arm, J[o + Rig.Arm], J[o + Rig.Fore], .075f); p.Block(s == 0 ? Limb.ForearmL : Limb.ForearmR, s == 0 ? Limb.ForearmL : Limb.ForearmR, o + Rig.Fore, J[o + Rig.Fore], J[o + Rig.Hand] + (J[o + Rig.Hand] - J[o + Rig.Fore]).normalized * .22f, .075f); }
            for (int k = 0; k < 6; k++) { var side = J[X("leg" + k + "1")].x < 0 ? Limb.ThighL : Limb.ThighR; var low = side == Limb.ThighL ? Limb.ShinL : Limb.ShinR; p.Block(side, Wood, X("leg" + k + "1"), J[X("leg" + k + "0")], J[X("leg" + k + "2")], .085f); p.Block(low, Wood, X("leg" + k + "2"), J[X("leg" + k + "2")], new Vector3(J[X("leg" + k + "3")].x * 1.08f, .06f, J[X("leg" + k + "3")].z * 1.08f), .07f); }
        }

        public void Rise()
        {
            var s = b.transform.localScale.x; b.height = 2.45f * s; b.radius = .55f * s; b.posing = false; for (int i = 0; i < b.bones.Length; i++) { b.bones[i].localPosition = look.offsets[i]; b.bones[i].localRotation = rest[i]; b.bones[i].localScale = Vector3.one; }
            buried = false; act = ""; Rage = -1; rage = hold = 0; dying = -1; light = 1; clock = b.seed * 3.7f % 20; beat = 0; cur = Idle(); foreach (var g in legs) { g.set = false; g.t = 1; } was = b.transform.position; lag = lagV = Vector3.zero; lastYaw = b.transform.eulerAngles.y; shown = false; Pose(0); Paint();
        }

        // ---------- poses ----------
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        State Idle()
        {
            float a = clock * .9f; return new State { hip = V(.012f * Mathf.Sin(a * .7f), -.03f + .014f * Mathf.Sin(a), 0), back = V(9 - 17 * rage + 2.2f * Mathf.Sin(a + .6f), 4 * Mathf.Sin(a * .43f), 2.4f * Mathf.Sin(a * .61f)), head = V(6 + 3 * Mathf.Sin(a * .8f), 7 * Mathf.Sin(a * .37f + 1), 7 * Mathf.Sin(a * .29f)), r = V(.70f + .16f * rage, 1.02f + .03f * Mathf.Sin(a + 1), .42f - .30f * rage), l = V(-.72f - .16f * rage, 1.00f + .03f * Mathf.Sin(a + 2.2f), .40f - .30f * rage), rr = 1, rl = 1, curl = 26 + 9 * Mathf.Sin(a * 1.3f), flare = .30f * rage + .06f * Mathf.Sin(a * .9f), round = -150 };
        }
        static State Mix(State a, State c, float t)
        {
            float L(float x, float y) { return x + (y - x) * t; }
            return new State { hip = Vector3.LerpUnclamped(a.hip, c.hip, t), back = Vector3.LerpUnclamped(a.back, c.back, t), head = Vector3.LerpUnclamped(a.head, c.head, t), r = Vector3.LerpUnclamped(a.r, c.r, t), l = Vector3.LerpUnclamped(a.l, c.l, t), rr = L(a.rr, c.rr), rl = L(a.rl, c.rl), curl = L(a.curl, c.curl), flare = L(a.flare, c.flare), tilt = L(a.tilt, c.tilt), cage = L(a.cage, c.cage), round = L(a.round, c.round), whip = L(a.whip, c.whip), depth = L(a.depth, c.depth), wide = L(a.wide, c.wide), jaw = L(a.jaw, c.jaw) };
        }
        void K(float t, State s, bool snap = false) { keys[n++] = new Key { t = t, s = s, snap = snap }; }
        static State S(Vector3 hip, Vector3 back, Vector3 head, Vector3 r, Vector3 l, float reach, float curl, float flare, float tilt = 0, float cage = 0, float jaw = 0, float wide = 0, float depth = 0)
        { return new State { hip = hip, back = back, head = head, r = r, l = l, rr = reach, rl = reach, curl = curl, flare = flare, tilt = tilt, cage = cage, jaw = jaw, wide = wide, depth = depth, round = -150 }; }

        static State Below() { return S(V(0, 0, 0), V(20, 0, 0), V(40, 0, 0), V(.30f, .9f, .25f), V(-.30f, .9f, .25f), 1, 60, -.9f, 0, 0, 0, -.85f, 1); }
        public float Act(string a, float speedUp = 1)
        {
            if (dying >= 0) return .5f; n = 0; time = 0; struck = 0; rate = Mathf.Max(.05f, speedUp); K(0, cur); var end = Idle(); State s;
            switch (a)
            {
                case "arrive":      // the flower first, then the hands on the rim, then all of her
                    act = "arrive"; length = 5.6f; n = 0; s = S(V(0, 0, 0), V(20, 0, 0), V(40, 0, 0), V(.30f, .9f, .25f), V(-.30f, .9f, .25f), 1, 60, -.9f, 0, 0, 0, -.85f, 1); K(0, s); s.depth = .80f; s.flare = -.7f; K(.12f, s); s.depth = .66f; s.flare = .7f; s.back.y = 10; K(.24f, s); K(.30f, s);
                    s = S(V(0, 0, 0), V(26, -8, 0), V(20, 0, 0), V(.62f, 0, .62f), V(-.62f, 0, .56f), 1.15f, 10, .2f, 0, 0, 0, -.8f, .60f); K(.40f, s, true); s.depth = .52f; s.back = V(34, 6, 0); K(Contact, s); s.depth = .26f; s.wide = -.45f; s.back = V(38, -8, 4); s.flare = .3f; K(.60f, s); s.depth = .06f; s.wide = -.08f; s.back = V(30, 6, -3); K(.72f, s); s.depth = 0; s.wide = 0; K(.77f, s);
                    K(.86f, S(V(0, .04f, 0), V(-14, 0, 0), V(-16, 0, 0), V(1.02f, 1.75f, .05f), V(-1.02f, 1.75f, .05f), 1.05f, -10, 1.2f, 0, .12f, 26)); K(.93f, S(V(0, .04f, 0), V(-15, 5, 0), V(-14, 8, 0), V(1.04f, 1.78f, .02f), V(-1.04f, 1.78f, .02f), 1.05f, -12, 1.25f, 0, .12f, 26)); break;
                case "sink":        // she lets the ground have her: arms in, the corolla shuts, and down
                    act = "sink"; length = 1.5f; K(.22f, S(V(0, -.20f, .04f), V(24, 0, 0), V(20, 0, 0), V(.95f, .30f, .55f), V(-.95f, .30f, .55f), 1.2f, 0, .3f, 0, 0, 16, .10f)); K(.62f, S(V(0, 0, 0), V(30, 8, 0), V(30, 0, 0), V(.55f, .70f, .50f), V(-.55f, .70f, .50f), 1.1f, 30, -.4f, 0, 0, 0, -.6f, .62f), true); end = Below(); K(.94f, end); buried = true; break;
                case "rise":        // and gives her back: first the flower, then all of her at once
                    act = "rise"; length = 2.6f; n = 0; buried = false; s = Below(); K(0, s); s.depth = .82f; s.flare = -.5f; K(.12f, s); s.depth = .74f; s.flare = .8f; s.back.y = 12; K(.28f, s); s.back.y = -8; K(.36f, s); K(Contact, S(V(0, .02f, 0), V(-12, 0, 0), V(-14, 0, 0), V(1.02f, 1.70f, .10f), V(-1.02f, 1.70f, .10f), 1.05f, -10, 1.1f, 0, .08f, 26, 0, .06f), true); K(.56f, S(V(0, .03f, 0), V(-14, 0, 0), V(-14, 0, 0), V(1.04f, 1.74f, .06f), V(-1.04f, 1.74f, .06f), 1.05f, -10, 1.2f, 0, .10f, 24)); K(.72f, S(V(0, -.04f, .02f), V(10, 0, 0), V(6, 0, 0), V(.80f, 1.10f, .45f), V(-.80f, 1.10f, .45f), 1, 14, .2f)); break;
                case "roots":       // the right arm goes up behind the corolla, and into the ground to the elbow
                    act = "roots"; length = 2.8f; s = S(V(-.08f, .03f, -.03f), V(-2, 14, 13), V(-4, -12, -8), V(.86f, 2.75f, .10f), V(-.34f, .84f, .42f), 1, 4, .10f, 0, 0, 6); s.rr = 1.45f; K(.17f, s); s = S(V(-.12f, .05f, -.05f), V(-5, 18, 18), V(-6, -16, -10), V(.98f, 3.10f, -.02f), V(-.30f, .80f, .40f), 1, -6, .18f, 0, 0, 16); s.rr = 1.75f; K(.36f, s); K(Contact, S(V(.03f, -.20f, .14f), V(46, -14, -4), V(-26, 6, 0), V(.52f, .10f, 1.30f), V(-.72f, .92f, .02f), 1.45f, 0, .10f, 0, 0, 20), true);
                    K(.54f, S(V(.03f, -.24f, .16f), V(51, -18, -5), V(-28, 8, 0), V(.52f, -.20f, 1.32f), V(-.74f, .96f, -.02f), 1.52f, 0, -.10f, 0, 0, 10)); K(.66f, S(V(.02f, -.22f, .15f), V(48, -8, -3), V(-26, 4, 0), V(.53f, -.12f, 1.30f), V(-.72f, .94f, .0f), 1.48f, 0, .0f, 0, 0, 8)); K(.80f, S(V(.02f, -.20f, .12f), V(45, -12, -4), V(-22, 6, 0), V(.53f, -.14f, 1.29f), V(-.72f, .96f, .04f), 1.46f, 0, .02f)); break;
                case "seeds":       // the corolla opens flat, she leans back, and everything snaps forward
                    act = "seeds"; length = 2.6f; K(.20f, S(V(0, .0f, -.06f), V(-20, 0, 0), V(-10, 0, 0), V(.72f, 1.10f, -.60f), V(-.72f, 1.10f, -.60f), 1.05f, 6, 1.10f, 0, .12f, 4)); K(.37f, S(V(0, -.02f, -.12f), V(-31, 0, 0), V(-16, 0, 0), V(.62f, 1.00f, -.85f), V(-.62f, 1.00f, -.85f), 1.15f, 0, 1.45f, 0, .22f, 10)); K(Contact, S(V(0, -.08f, .14f), V(38, 0, 0), V(-20, 0, 0), V(.70f, 1.30f, .98f), V(-.70f, 1.30f, .98f), 1.15f, -10, -.55f, 0, 0, 24), true); K(.56f, S(V(0, -.09f, .12f), V(33, 0, 0), V(-18, 0, 0), V(.74f, 1.18f, .90f), V(-.74f, 1.18f, .90f), 1.1f, 4, -.35f, 0, 0, 10)); K(.72f, S(V(0, -.05f, .05f), V(20, 0, 0), V(-6, 0, 0), V(.74f, 1.05f, .6f), V(-.74f, 1.05f, .6f), 1, 20, .0f)); break;
                case "brood":       // both hands in the soil, the corolla shut like a bud; three heaves
                    act = "brood"; length = 3.6f; s = S(V(0, -.26f, .06f), V(34, 0, 0), V(8, 0, 0), V(1.10f, .55f, .60f), V(-1.10f, .55f, .60f), 1.3f, -14, -.55f, 0, 0, 14); s.wide = .22f; K(.13f, s); s = S(V(0, -.40f, .08f), V(46, 0, 0), V(12, 0, 0), V(1.12f, -.02f, .78f), V(-1.12f, -.02f, .78f), 1.42f, -8, -.90f, 0, 0, 0); s.wide = .28f; K(.25f, s, true); s = S(V(0, -.44f, .08f), V(50, 0, 0), V(16, 0, 0), V(1.08f, -.18f, .80f), V(-1.08f, -.18f, .80f), 1.42f, -8, -1f, 0, .0f, 0); s.wide = .28f; K(.38f, s);
                    for (int i = 0; i < 3; i++) { var u = s; u.hip.y = -.26f; u.back.x = 38; u.flare = -.35f; u.cage = .10f; u.jaw = 18; K(Contact + i * .15f, u, true); if (i < 2) K(Contact + i * .15f + .08f, s); } K(.84f, S(V(0, -.16f, .05f), V(34, 0, 0), V(0, 0, 0), V(.66f, .20f, .84f), V(-.66f, .20f, .84f), 1.1f, 10, -.2f)); break;
                case "sweep": case "attack": case "attack2":   // the left arm grows into a lash, from behind her left round to her right
                    act = "sweep"; length = 2.6f; s = S(V(.05f, -.04f, -.02f), V(8, -44, 14), V(0, 30, 0), V(.30f, 1.00f, .62f), V(-.9f, 1.0f, -.7f), 1, 14, .35f, 1, 0, 6); s.hip = V(-.10f, -.10f, -.02f); s.whip = 1; s.rl = 1.60f; s.round = -96; keys[0].s.round = -80; K(.20f, s); s.back = V(10, -62, 22); s.head.y = 40; s.round = -106; s.rl = 1.80f; s.hip = V(-.16f, -.13f, -.03f); s.tilt = 1.3f; s.flare = .45f; K(.36f, s); s.back = V(24, 12, 3); s.head = V(-10, -4, 0); s.round = 0; s.rl = 1.75f; s.tilt = 0; s.flare = .2f; s.hip = V(0, -.16f, .08f); s.jaw = 18; K(Contact, s, true); s.back = V(20, 46, 9); s.head.y = -24; s.round = 128; s.tilt = -.8f; K(.57f, s); s.round = 150; s.rl = 1.35f; s.whip = .8f; s.back = V(16, 40, 7); K(.68f, s); s.whip = 0; s.rl = 1; s.l = V(-.40f, 1.2f, .70f); s.back = V(12, 14, 2); s.tilt = -.2f; K(.84f, s); break;
                case "stagger":
                    act = "stagger"; length = 2.2f; K(.12f, S(V(-.10f, -.10f, -.16f), V(-22, -16, 15), V(-20, 18, 10), V(.98f, 1.60f, -.10f), V(-.92f, 1.34f, .30f), 1, -10, .8f, .4f, .22f, 24), true); K(.36f, S(V(-.06f, -.20f, -.10f), V(16, 8, 11), V(24, -6, 12), V(.80f, .86f, .42f), V(-.84f, .80f, .30f), 1, 30, -.5f, .2f, .12f, 10)); K(.62f, S(V(.0f, -.14f, -.03f), V(20, 4, 4), V(20, 4, 4), V(.72f, .86f, .5f), V(-.76f, .84f, .4f), 1, 36, -.25f, 0, .05f)); break;
                case "reel": case "open":   // her rest after a miss: the ribs gape, the heart shows
                    act = "reel"; length = 3.4f; K(.10f, S(V(0, -.10f, -.10f), V(-16, -8, 6), V(-18, 10, 6), V(1.00f, 1.05f, -.26f), V(-1.00f, 1.05f, -.26f), 1, 10, -.30f, 0, .62f, 18)); K(.40f, S(V(.03f, -.14f, -.09f), V(-10, 9, -5), V(-10, -8, -7), V(.96f, .92f, -.20f), V(-.98f, .96f, -.22f), 1, 24, -.45f, 0, .52f, 12)); K(.74f, S(V(-.02f, -.12f, -.09f), V(-14, -5, 4), V(-14, 6, 5), V(.98f, .98f, -.22f), V(-.98f, .94f, -.20f), 1, 18, -.35f, 0, .60f, 14)); break;
                case "opening":     // THE HEART OPENS: she folds over it, and the ribs burst
                    act = "opening"; length = 4.4f; K(.16f, S(V(0, -.22f, .02f), V(38, 0, 0), V(30, 0, 0), V(.16f, 1.42f, .52f), V(-.16f, 1.38f, .54f), 1, 50, -1f)); K(.38f, S(V(0, -.28f, .02f), V(46, 5, 3), V(36, 0, 0), V(.12f, 1.40f, .48f), V(-.12f, 1.36f, .50f), 1, 64, -1.1f, 0, .03f)); K(Contact, S(V(0, .05f, -.06f), V(-20, 0, 0), V(-24, 0, 0), V(1.08f, 1.92f, -.16f), V(-1.08f, 1.92f, -.16f), 1.12f, -16, 1.35f, 0, 1.15f, 34), true); K(.55f, S(V(0, .04f, -.05f), V(-16, 0, 0), V(-20, 6, 0), V(1.06f, 1.86f, -.12f), V(-1.06f, 1.86f, -.12f), 1.1f, -12, 1.15f, 0, .92f, 30)); K(.76f, S(V(0, .03f, -.05f), V(-18, 4, 0), V(-22, -6, 0), V(1.06f, 1.88f, -.14f), V(-1.06f, 1.88f, -.14f), 1.1f, -14, 1.25f, 0, 1f, 32)); break;
                default:            // "roar" and whatever else is asked for
                    act = "roar"; length = 2.6f; K(.22f, S(V(0, -.08f, .02f), V(26, 0, 0), V(20, 0, 0), V(.60f, .95f, .55f), V(-.60f, .95f, .55f), 1, 40, -.6f)); K(Contact, S(V(0, .04f, -.05f), V(-15, 0, 0), V(-20, 0, 0), V(1.02f, 1.74f, .02f), V(-1.02f, 1.74f, .02f), 1.05f, -12, 1.2f, 0, .12f, 30), true); K(.74f, S(V(0, .03f, -.05f), V(-16, 5, 0), V(-18, 8, 0), V(1.04f, 1.78f, .0f), V(-1.04f, 1.78f, .0f), 1.05f, -12, 1.25f, 0, .10f, 30)); break;
            }
            K(1.0001f, end); return length / rate;
        }
        State Eval(float t)
        {
            int i = 1; while (i < n - 1 && t > keys[i].t) i++; var a = keys[i - 1]; var c = keys[i]; float u = Mathf.Clamp01((t - a.t) / Mathf.Max(1e-4f, c.t - a.t)); return Mix(a.s, c.s, c.snap ? u * u * (.25f + .75f * u) : Mathf.SmoothStep(0, 1, u));
        }
        // moments worth a sound, a blow or a cloud of dust, as shares of the action
        static readonly Dictionary<string, float[]> Moments = new Dictionary<string, float[]> { ["arrive"] = new[] { .14f, .40f, .80f }, ["sink"] = new[] { .45f }, ["rise"] = new[] { .12f, .45f }, ["roots"] = new[] { .45f, .80f }, ["seeds"] = new[] { .45f }, ["brood"] = new[] { .25f, .45f, .60f, .75f }, ["sweep"] = new[] { .45f }, ["stagger"] = new[] { .12f }, ["reel"] = new[] { .10f }, ["opening"] = new[] { .45f }, ["roar"] = new[] { .45f } };

        // ---------- every frame ----------
        public void After(float dt)
        {
            if (dt <= 0) return; clock += dt; var T = b.transform;
            if (!shown) { was = T.position; lastYaw = T.eulerAngles.y; shown = true; }
            if (dying < 0 && !buried) { b.Turn(dt, act == "" ? 74 : act == "sweep" || act == "seeds" || act == "roots" ? (time < Contact - .08f ? 46 : 0) : 0); }
            float want = b.dead ? 0 : Rage >= 0 ? Rage : Run.boss == b && Run.bossPhase > 1 ? 1 : 0; rage = Mathf.MoveTowards(rage, act == "opening" && time < Contact ? 0 : want, dt * (act == "opening" ? 4 : 1));
            if (dying >= 0) Dying(dt);
            else if (act != "") { float before = time; time += dt * rate / length; Events(before, time); if (time >= 1) act = ""; else cur = Eval(time); }
            if (act == "" && dying < 0) cur = Mix(cur, buried ? Below() : Idle(), 1 - Mathf.Exp(-4.5f * dt));
            // weight: the trunk lags behind the legs
            var v = (T.position - was) / dt; was = T.position; if (v.sqrMagnitude > 400) v = Vector3.zero; var lv = Quaternion.Inverse(T.rotation) * v; for (float left = dt; left > 0; left -= .015f) { float st = Mathf.Min(left, .015f); lagV += ((lv - lag) * 26 - lagV * 7) * st; lag += lagV * st; }
            float yaw = T.eulerAngles.y; turning = Mathf.Lerp(turning, Mathf.DeltaAngle(lastYaw, yaw) / dt, 1 - Mathf.Exp(-8 * dt)); lastYaw = yaw;
            Feet(dt, v); hold = Mathf.Max(cur.cage, rage * (.86f + .10f * pulse) * (act == "opening" ? Mathf.Clamp01((time - Contact) * 8) : 1)); Pose(dt); Heart(dt); Paint();
        }

        void Events(float a, float c)
        {
            if (!Moments.TryGetValue(act, out var m)) return; for (int i = struck; i < m.Length; i++)
            {
                if (c < m[i]) return; struck = i + 1; var at = act == "roots" || act == "brood" ? (act == "roots" ? b.handR.position : (b.handR.position + b.handL.position) * .5f) : act == "sweep" ? b.handL.position : act == "seeds" ? heart.position : b.transform.position; Beat?.Invoke(act, i, at); if (!Application.isPlaying) continue; float y = b.transform.position.y; at.y = y;
                if (act == "sink" || act == "rise") { Soil(b.transform.position, 1.6f + i, 9); if (act == "rise" && i == 0) Soil(b.transform.position, .8f, 5); else Fx.Slam(b.transform.position, 2.2f); }
                else if (act == "arrive") { if (i < 2) { Soil(b.transform.position, 1.4f + i, 10); Fx.Slam(b.transform.position, 2 + i); } else Soil(b.transform.position, 2.4f, 5); }
                else if (act == "roots") { Soil(b.handR.position, .7f, i == 0 ? 7 : 4); if (i == 0) Fx.Slam(at, 1.3f); }
                else if (act == "brood") { Soil(b.handR.position, .7f, 5); Soil(b.handL.position, .7f, 5); if (i == 0) { Fx.Slam(b.handR.position, 1); Fx.Slam(b.handL.position, 1); } }
                else if (act == "opening") Spores(heart.position, 40, 5); else if (act == "seeds") Spores(heart.position, 14, 3);
            }
        }

        // ---------- six feet: three carry her while three step ----------
        void Feet(float dt, Vector3 v)
        {
            var T = b.transform; float k = T.localScale.x, y = T.position.y; var q = Quaternion.Euler(0, T.eulerAngles.y, 0); float speed = new Vector2(v.x, v.z).magnitude, spin = Mathf.Abs(turning) * Mathf.Deg2Rad * .99f * k; float go = Mathf.Max(speed, spin * .8f); bool buried = cur.depth > .02f;
            float spread = 1 + cur.wide - cur.hip.y * .10f; bool[] busy = { false, false }; foreach (var g in legs) if (g.t < 1) busy[Group(g)] = true;
            for (int i = 0; i < 6; i++)
            {
                var g = legs[i]; var home = T.position + q * (g.home * spread) * k; home.y = y; if (!g.set || (g.foot - home).sqrMagnitude > 36 * k) { g.foot = g.from = g.to = home; g.t = 1; g.set = true; }
                if (buried) { g.foot = home; g.foot.y = y - cur.depth * 2.9f * k * Mathf.Clamp01(1.15f - (i % 3) * .22f) + Mathf.Max(0, Mathf.Sin(cur.depth * 9 + i * 1.9f)) * .10f * k * (1 - cur.depth); g.to = g.foot; g.t = 1; continue; }
                g.foot.y = g.t >= 1 ? y : g.foot.y; var gap = g.foot - home; gap.y = 0; var going = v + Vector3.Cross(Vector3.up * (turning * Mathf.Deg2Rad), home - T.position); going.y = 0; float ahead = going.sqrMagnitude > .01f ? Vector3.Dot(gap, going.normalized) : 0; if (ahead > 0) gap -= going.normalized * ahead;   // a root set down ahead has not been left behind
                float off = gap.magnitude, allow = Mathf.Lerp(.10f, .19f, Mathf.Clamp01(go / 2.4f)) * k; int me = Group(g);
                if (g.t >= 1 && off > allow && !busy[1 - me] && (me != lastGroup || !Behind(1 - me, allow * .8f, v))) { g.from = g.foot; g.time = Mathf.Lerp(.44f, .21f, Mathf.Clamp01(go / 2.6f)); g.t = 0; busy[me] = true; lastGroup = me; foreach (var o in legs) if (o != g && Group(o) == me && o.t >= 1) { o.from = o.foot; o.time = g.time; o.t = 0; } }
                if (g.t < 1)
                {
                    var lead = v * (g.time * (1 - g.t) + .80f * allow * 2 / Mathf.Max(go, .5f)); lead.y = 0; lead = Vector3.ClampMagnitude(lead, .52f * k); var turnLead = Quaternion.Euler(0, Mathf.Clamp(turning * g.time * (1 - g.t) + Mathf.Sign(turning) * Mathf.Min(Mathf.Abs(turning) * .3f, allow / k * 46), -34, 34), 0); g.to = T.position + turnLead * q * (g.home * spread) * k + lead; g.to.y = y; g.t = Mathf.Min(1, g.t + dt / g.time); float u = Mathf.SmoothStep(0, 1, g.t); g.foot = Vector3.Lerp(g.from, g.to, u); g.foot.y = y + Mathf.Sin(Mathf.PI * Mathf.Pow(g.t, .8f)) * Mathf.Lerp(.16f, .26f, Mathf.Clamp01(go / 3)) * k;
                    if (g.t >= 1) { g.foot.y = y; Footfall?.Invoke(g.foot); if (Application.isPlaying && b.skin.isVisible) { Fx.Dust(g.foot, Vector3.up, .9f, new Color(.24f, .19f, .14f), .26f, 3); } }
                }
            }
        }
        int lastGroup = 1;
        bool Behind(int group, float far, Vector3 v)
        {
            var T = b.transform; foreach (var g in legs) { if (Group(g) != group) continue; var home = T.position + Quaternion.Euler(0, T.eulerAngles.y, 0) * g.home * T.localScale.x; var gap = g.foot - home; gap.y = 0; var going = v + Vector3.Cross(Vector3.up * (turning * Mathf.Deg2Rad), home - T.position); going.y = 0; if (gap.magnitude > far && Vector3.Dot(gap, going) <= 0) return true; } return false;
        }
        int Group(Leg g) { int i = System.Array.IndexOf(legs, g); return i == 0 || i == 3 || i == 4 ? 0 : 1; }   // front left, middle right, back left | the others

        // ---------- the whole body from the state ----------
        static Quaternion Aim(Vector3 dir, Vector3 z, float s) { var x = dir * s; z = Vector3.ProjectOnPlane(z, x); if (z.sqrMagnitude < 1e-6f) z = Vector3.ProjectOnPlane(Vector3.up, x); z.Normalize(); return Quaternion.LookRotation(z, Vector3.Cross(z, x)); }
        static Quaternion E(Vector3 v) { return Quaternion.Euler(v.x, v.y, v.z); }
        void Pose(float dt)
        {
            var B = b.bones; var T = b.transform; var Q = T.rotation; float k = T.localScale.x; bool live = dying < 0; float walk = Mathf.Clamp01(lag.magnitude / 2.5f), bob = 0, tip = 0, rollF = 0; foreach (var g in legs) { float up = (g.foot.y - T.position.y) / k; bob += up; tip += up * g.home.z; rollF += up * g.home.x; }
            if (cur.depth > .02f) bob = tip = rollF = 0; var hip = look.joints[0] + cur.hip + V(0, -bob * .10f - .03f * walk - cur.depth * 2.95f, 0) + V(lag.x, 0, lag.z) * -.012f;
            var H = Quaternion.Euler(Mathf.Clamp(lag.z * 2.4f, -8, 10) + tip * 14, 0, Mathf.Clamp(-lag.x * 2.4f, -8, 8) - rollF * 14); B[0].localPosition = hip; B[0].localRotation = H * rest[0]; var part = Quaternion.Slerp(Quaternion.identity, E(cur.back + V(walk * 4, Mathf.Clamp(turning * .16f, -14, 14), 0)), 1 / 3f); B[Rig.Spine].localRotation = part; B[Rig.Chest].localRotation = part; B[Rig.Upper].localRotation = part;
            Vector3 look3 = Vector3.zero; if (live && act != "arrive" && cur.depth < .02f) { var d = Quaternion.Inverse(Q) * (b.target - B[Rig.Head].position); look3 = V(Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -10, 38), Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -55, 55), 0) * (act == "" ? .75f : .35f); }
            var hd = cur.head + look3 - V(cur.back.x * .45f, cur.back.y * .4f, 0); B[Rig.Neck].localRotation = E(hd * .45f); B[Rig.Head].localRotation = E(hd * .55f); B[Rig.Jaw].localRotation = Quaternion.Euler(cur.jaw * .8f + 3 + 2 * Mathf.Sin(clock * 1.7f), 0, 0);
            // legs
            for (int i = 0; i < 6; i++)
            {
                var g = legs[i]; if (!g.set) { B[g.b0].localRotation = Quaternion.identity; continue; }
                var root = B[0].TransformPoint(look.offsets[g.b0]); var base0 = B[0].rotation; var flat = Quaternion.Inverse(Q) * (g.foot - T.position); float fy = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, dy = Mathf.Clamp(Mathf.DeltaAngle(g.yaw, fy), -34, 34); float lift = (g.foot.y - T.position.y) / k;
                var r0 = base0 * Quaternion.Euler(0, dy * .8f, 0); if (cur.depth < .02f) r0 = Quaternion.AngleAxis(Mathf.Clamp(-lift * 60 + Mathf.Max(0, look.joints[0].y - hip.y) * -46, -40, 20), Q * Vector3.Cross(Vector3.up, flat.normalized)) * r0; B[g.b0].rotation = r0; var a = B[g.b1].position; var fr = Q * Quaternion.Euler(Mathf.Clamp(lift * 40, 0, 26) * Mathf.Cos(fy * Mathf.Deg2Rad), dy, 0); var goal = g.foot + fr * g.ankle * k;
                float l1 = g.l1 * k, l2 = g.l2 * k; var d = goal - a; float D = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + .02f, (l1 + l2) * .998f); d.Normalize(); float x = (l1 * l1 - l2 * l2 + D * D) / (2 * D), h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); var pole = Vector3.ProjectOnPlane(Vector3.up + Q * flat.normalized * .55f, d).normalized; var e = a + d * x + pole * h; var c = a + d * D;
                var r1 = Quaternion.FromToRotation(r0 * g.d12, e - a) * r0; B[g.b1].rotation = r1; var r2 = Quaternion.FromToRotation(r1 * g.d23, c - e) * r1; B[g.b2].rotation = r2; B[g.b3].SetPositionAndRotation(c + Vector3.ClampMagnitude(goal - c, .28f * k), fr);   // a root gives a little rather than slide
            }
            // arms
            var rh = cur.r; var lh = cur.l; if (cur.whip > .01f) { float a = cur.round * Mathf.Deg2Rad, up = Mathf.Abs(Mathf.DeltaAngle(cur.round, 0)); lh = Vector3.Lerp(lh, V(Mathf.Sin(a) * 1.75f, Mathf.Lerp(.42f, 1.55f, Mathf.SmoothStep(0, 1, (up - 40) / 110)), Mathf.Cos(a) * 1.75f), cur.whip); }
            if (act == "" || act == "arrive" || act == "roar") { rh += V(0, 0, -lag.z * .02f) + V(0, .05f, .10f) * Mathf.Sin(clock * 2.1f) * walk; lh += V(0, 0, -lag.z * .02f) - V(0, .05f, .10f) * Mathf.Sin(clock * 2.1f) * walk; }
            Arm(Rig.R, 1, rh, cur.rr, cur.curl, k); Arm(Rig.L, -1, lh, cur.rl, cur.whip > .3f ? -8 : cur.curl, k);
            // petals: raised, they glow at the rim of what stands above; closed, they hang like a skirt
            for (int i = 0; i < petals.Count; i++)
            {
                var p = petals[i]; float f = cur.flare + .05f * Mathf.Sin(clock * 1.3f + p.phase) + (cur.flare > .8f || act == "seeds" && time < Contact ? .06f * Mathf.Sin(clock * 21 + p.phase * 3) : 0) - lag.magnitude * .02f; f += cur.tilt * -p.side * .7f; float up = f >= 0 ? f * (p.low ? 26 : 44) : f * (p.low ? 30 : 52); p.a.localRotation = Quaternion.AngleAxis(-up, p.axis); p.b.localRotation = Quaternion.AngleAxis(-(f >= 0 ? f * 34 : f * 38) + 5 * Mathf.Sin(clock * 1.6f + p.phase + 1), p.axis);
            }
            for (int i = 0; i < ribs.Count; i++) { var p = ribs[i]; float o = Mathf.Max(0, hold) * (.88f + .16f * Mathf.Sin(p.phase * 2.3f)); p.a.localRotation = Quaternion.AngleAxis(o * 58, p.axis) * Quaternion.Euler(0, p.side * o * 14, 0); p.b.localRotation = Quaternion.AngleAxis(o * 34 + o * 3 * Mathf.Sin(clock * 2 + p.phase), p.axis); }
        }

        void Arm(int o, float s, Vector3 goal, float grow, float curl, float k)
        {
            var B = b.bones; var T = b.transform; var J = look.offsets; float la = J[o + Rig.Fore].magnitude * grow, lb = J[o + Rig.Hand].magnitude * grow; B[o + Rig.Fore].localPosition = J[o + Rig.Fore] * grow; B[o + Rig.ForeT].localPosition = J[o + Rig.ForeT] * grow; B[o + Rig.Hand].localPosition = J[o + Rig.Hand] * grow; la *= k; lb *= k;
            var a = B[o + Rig.Arm].position; var g = T.TransformPoint(goal - V(0, cur.depth * (act == "arrive" && time > .3f ? 0 : 2.2f), 0)); var d = g - a; float D = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + .02f, (la + lb) * .998f); d.Normalize(); float x = (la * la - lb * lb + D * D) / (2 * D), h = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); var pole = Vector3.ProjectOnPlane(T.rotation * V(s * .75f, .55f, -.55f), d).normalized; Vector3 e = a + d * x + pole * h, c = a + d * D; var z = T.rotation * V(0, .25f, 1);
            var clav = B[o + Rig.Clav].rotation; var plain = Quaternion.FromToRotation(clav * V(s, 0, 0), e - a) * clav; var q = Aim((e - a).normalized, z, s); B[o + Rig.Arm].rotation = q; B[o + Rig.ArmT].rotation = Quaternion.Slerp(plain, q, .6f); q = Aim((c - e).normalized, z, s); B[o + Rig.Fore].rotation = q; B[o + Rig.ForeT].localRotation = Quaternion.identity; B[o + Rig.Hand].rotation = q;
            for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) { int i = o + Rig.Fingers + f * 3 + j; float w = curl + 7 * Mathf.Sin(clock * 1.9f + f * 1.3f + s); B[i].localRotation = rest[i] * Quaternion.Euler(0, 0, -s * w * (j == 0 ? .6f : 1) * (f == 0 ? .5f : 1)); }
        }

        // ---------- the heart: two strokes, never quite in time ----------
        void Heart(float dt)
        {
            float pace = (dying >= 0 ? Mathf.Lerp(1.6f, .3f, Mathf.Clamp01(dying / 3)) : 1 + .35f * rage + (act != "" ? .25f : 0)); beat += dt * pace * (.92f + .30f * Mathf.PerlinNoise(clock * .6f, 4)); float u = beat % 1, skip = Mathf.PerlinNoise(Mathf.Floor(beat) * .73f, 9) > .70f ? .35f : 1; float Stroke(float at, float w) { float d = (u - at) / w; return d < 0 ? 0 : d * Mathf.Exp(1 - d); }
            pulse = Mathf.Clamp01(Stroke(.04f, .055f) + .62f * skip * Stroke(.34f, .07f)); float swell = (.045f + .06f * hold) * pulse; heart.localScale = V(1 + swell, 1 - swell * .35f, 1 + swell * 1.2f) * (1 + .16f * Mathf.Min(1, hold)); heart.localRotation = Quaternion.Euler(-6 * pulse, 5 * Mathf.Sin(clock * .8f), 4 * pulse); heart.localPosition = look.offsets[At0] + V(0, 0, .05f * Mathf.Min(1, hold));
        }
        int at0 = -1; int At0 => at0 >= 0 ? at0 : at0 = At("heart");

        void Paint()
        {
            int row = b.row; if (dying >= 0) light = Mathf.Lerp(1, 0, Mathf.Clamp01((dying - .7f) / 2.6f)); var v = Rows.Get(row, 2); v.x = .5f; v.y = 1.5f; v.w = .5f; Rows.Set(row, 2, v); v = Rows.Get(row, 7); v.w = .10f + .25f * rage; Rows.Set(row, 7, v); v = Rows.Get(row, 1); v.w = .02f; Rows.Set(row, 1, v);
            Rows.Set(row, 51, new Vector4(1, .34f, .06f, 1)); Rows.Set(row, 52, new Vector4(heartAt.x, heartAt.y, heartAt.z, light * (.95f + .85f * pulse) * (1 + .25f * Mathf.Min(1, hold)))); Rows.Set(row, 53, new Vector4(.30f, pulse, 0, 0));
            // seen from above, whoever stands behind her shows through
            var hero = Run.heroBody; Rows.Set(row, 54, Application.isPlaying && hero && Run.view == View.Top ? new Vector4(hero.transform.position.x, hero.transform.position.y + 1, hero.transform.position.z, 1) : Vector4.zero);
        }

        // ---------- death: the heart goes out, the legs give way, she folds over the hollow ----------
        public void Die() { act = ""; dying = 0; time = 0; n = 0; K(0, cur); K(.10f, S(V(0, .02f, -.10f), V(-24, 6, 5), V(-28, 0, 0), V(1.02f, 1.90f, -.10f), V(-1.02f, 1.86f, -.10f), 1.05f, -16, 1.2f, 0, 1f, 34), true); K(.30f, S(V(.02f, -.10f, -.06f), V(-12, -8, -7), V(-16, 14, 9), V(.92f, 1.50f, .22f), V(-.94f, 1.40f, .10f), 1, 10, .5f, 0, .85f, 26, .10f)); K(.52f, S(V(.05f, -.44f, .04f), V(24, 10, 9), V(22, 10, 14), V(.70f, .60f, .66f), V(-.84f, .62f, .46f), 1, 30, -.4f, 0, .6f, 16, .26f)); K(.70f, S(V(.08f, -.72f, .10f), V(58, 14, 16), V(30, 8, 20), V(.62f, .10f, .98f), V(-.78f, .10f, .80f), 1.05f, 30, -.9f, .2f, .45f, 12, .34f), true); K(.77f, S(V(.08f, -.69f, .10f), V(54, 13, 15), V(27, 8, 20), V(.62f, .12f, .97f), V(-.78f, .12f, .80f), 1.05f, 28, -.8f, .2f, .5f, 14, .34f)); K(1, S(V(.08f, -.74f, .10f), V(61, 14, 17), V(33, 9, 22), V(.62f, .07f, 1f), V(-.78f, .07f, .82f), 1.05f, 38, -1f, .2f, .42f, 10, .36f)); }
        void Dying(float dt)
        {
            float was_ = dying; dying += dt; cur = Eval(Mathf.Min(1, dying / 4.8f)); if (Application.isPlaying) { if (was_ < 3.36f && dying >= 3.36f) { Fx.Slam(b.transform.position + b.transform.forward, 3.2f); Soil(b.transform.position, 2, 6); Beat?.Invoke("death", 0, b.transform.position); } if (was_ < .48f && dying >= .48f) Spores(heart.position, 60, 6); }
            if (dying > 5.4f) b.Rested();
        }

        // ---------- soil and spores ----------
        static float R(float a, float c) { return Random.Range(a, c); }
        static void Soil(Vector3 p, float r, int n_) { for (int i = 0; i < n_; i++) { float a = R(0, 6.283f); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = p + o * r * R(.3f, 1); q.y = p.y; Fx.Surface(q, Vector3.up, Vector3.down, Surf.Dirt, 2.2f); FxDust.Emit(Puff.Smoke, q + Vector3.up * .2f, o * R(.6f, 2.2f) + Vector3.up * R(.6f, 2), R(.5f, 1.1f), R(.9f, 1.9f), new Color(.20f, .15f, .10f, .34f)); } }
        static void Spores(Vector3 p, int n_, float speed) { for (int i = 0; i < n_; i++) FxDust.Emit(i % 4 == 0 ? Puff.Glow : Puff.Ember, p + Random.insideUnitSphere * .5f, Random.insideUnitSphere * speed + Vector3.up * R(0, 1.5f), i % 4 == 0 ? R(.10f, .22f) : R(.012f, .03f), R(.6f, 1.8f), new Color(1, .66f, .28f, i % 4 == 0 ? .18f : .9f)); }

        // ---------- what she throws and what she sends up ----------
        // Where one of `count` pods leaves the corolla and which way it flies: a fan `degrees` wide around her front.
        public void Seed(int i, int count, float degrees, out Vector3 from, out Vector3 way) { float a = count < 2 ? 0 : (i / (count - 1f) - .5f) * degrees; way = b.transform.rotation * Quaternion.Euler(0, a, 0) * Vector3.forward; var c = b.bones[Rig.Upper].position; from = c + way * 1.15f * b.transform.localScale.x * .5f + Vector3.up * .1f; }
        public static GameObject Pod() { return Thing("bloompod", 2.25f); }
        // The root breaks the ground at `at` now, stands for `seconds`, and sinks again. Looks only: the blow is the game's.
        public static BloomRoot Erupt(Vector3 at, float seconds = 1.1f, float size = 1) { return BloomRoot.Send(at, seconds, size); }

        static Material[] coat; static int coatRow = -1;
        internal static void Forget() { BloomRoot.Forget(); if (coat != null) foreach (var m in coat) if (m) Object.Destroy(m); coat = null; }
        // for measuring: where root k ends, and whether it stands
        public bool Stands(int k, out Vector3 tip) { var g = legs[k]; tip = b.bones[g.b3].TransformPoint(Quaternion.Inverse(look.bind[g.b3]) * (g.home - g.j3)); return legs[k].t >= 1; }
        internal static GameObject Thing(string id, float scale)
        {
            var l = Wardrobe.Look(id); if (coat == null || !coat[0]) { if (coatRow < 0) coatRow = Rows.Take(); Rows.Clear(coatRow); Rows.Set(coatRow, 0, new Vector4(.3f, 0, .3f, .4f)); Rows.Set(coatRow, 1, new Vector4(0, 0, 0, .02f)); Rows.Set(coatRow, 2, new Vector4(0, 1.5f, 0, .5f)); Rows.Set(coatRow, 7, new Vector4(1, 1, 1, .4f)); Rows.Set(coatRow, 51, new Vector4(1, .34f, .06f, 1)); Rows.Set(coatRow, 52, new Vector4(0, 0, 0, .9f)); Rows.Set(coatRow, 53, new Vector4(.14f, 0, 0, 0)); coat = Wardrobe.Dress("bloom", coatRow); }
            var g = new GameObject(id); var m = new GameObject("mesh"); m.transform.SetParent(g.transform, false); m.transform.localScale = Vector3.one * scale; m.AddComponent<MeshFilter>().sharedMesh = l.mesh; m.AddComponent<MeshRenderer>().sharedMaterials = Wardrobe.Fit(l.mesh, coat); return g;
        }
    }

    // One eruption. A handful are kept and used again.
    public class BloomRoot : MonoBehaviour
    {
        static readonly List<BloomRoot> all = new List<BloomRoot>(); static Transform home; float t = 9, stay = 1, size = 1, turn; Vector3 at;
        public static BloomRoot Send(Vector3 p, float seconds, float big)
        {
            CastSystem.Ready(); all.RemoveAll(x => !x); BloomRoot r = null; foreach (var x in all) if (!x.gameObject.activeSelf) { r = x; break; }
            if (!r) { if (all.Count >= 12) { r = all[0]; foreach (var x in all) if (x.t > r.t) r = x; } else { r = BloomMother.Thing("bloomroot", 2.25f).AddComponent<BloomRoot>(); all.Add(r); } }
            r.at = p; r.t = 0; r.stay = seconds; r.size = big; r.turn = Random.value * 360; r.gameObject.SetActive(true); r.Move(0); if (Application.isPlaying) { Fx.Slam(p, 1.3f); for (int i = 0; i < 4; i++) Fx.Surface(p + new Vector3(Random.Range(-.6f, .6f), .05f, Random.Range(-.6f, .6f)), Vector3.up, Vector3.down, Surf.Dirt, 2.5f); } return r;
        }
        internal static void Forget() { foreach (var x in all) if (x) Destroy(x.gameObject); all.Clear(); }
        void Update() { using var part_ = GameDev.Within("bloommother"); Move(Time.deltaTime); }
        public void Move(float dt)
        {
            t += dt; const float Up = .15f, Down = .55f; float u = t < Up ? 1 - Mathf.Pow(1 - t / Up, 3) : t < Up + stay ? 1 : 1 - Mathf.SmoothStep(0, 1, (t - Up - stay) / Down); if (t > Up + stay + Down) { gameObject.SetActive(false); return; }
            float over = t < Up + .18f && t >= Up ? Mathf.Sin((t - Up) / .18f * Mathf.PI) * .07f : 0; transform.SetPositionAndRotation(at + Vector3.up * Mathf.Lerp(-3.1f, 0, u) * size, Quaternion.Euler(3 * Mathf.Sin(t * 9) * u, turn, 3 * Mathf.Sin(t * 7 + 1) * u)); transform.localScale = new Vector3(1 - over * .5f, 1 + over, 1 - over * .5f) * size;
        }
    }
}

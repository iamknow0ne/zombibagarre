using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace ZB.Cast
{
    // A survivor: legs from recorded walks and runs in eight directions, everything above the belt built around the weapon.
    public class HeroBody : Person
    {
        Hold hold; WeaponModel right, left; WeaponModel nextR, nextL; bool swapping, swapped; readonly Transform[] holster = new Transform[4];
        // legs
        float phase, move, running, sprint, angle, idleAt, turnLeft; Vector3 pace;
        // arms
        float aimW, hot, armed, breath; Vector3 kick, kickVel; float weaponYaw, weaponPitch; Vector3 gunPos; Quaternion gunRot = Quaternion.identity;
        // actions
        string acting = ""; bool striking; int act = -1; float actAt, actRate = 1, actW, actLen; bool full; float landing, hang, hung; Vector3 line;
        float stoop, stoopTo; public override void Stoop(float metres) { stoopTo = metres; }
        public override void Hang(Vector3 from) { line = from; hung = .2f; }
        public override void Land(float weight) { landing = Mathf.Max(landing, weight); }
        readonly Quaternion[] G = new Quaternion[Rig.Count]; readonly Vector3[] P = new Vector3[Rig.Count]; readonly Quaternion[] Q = new Quaternion[Rig.Count];
        Sway[] sways; Transform magazine; Transform magParent; Vector3 magPos, magHome; Quaternion magRot;

        public static Body Make(string id)
        {
            CastSystem.Ready(); var g = new GameObject(id); var h = g.AddComponent<HeroBody>(); h.id = id; h.Build(Wardrobe.Look(id)); h.Begin(); return h;
        }

        void Begin()
        {
            radius = .32f; facing = transform.forward; Rows.Set(row, 0, new Vector4(0, 0, .55f, .37f)); Rows.Set(row, 7, new Vector4(1, 1, 1, 0)); var hair = id == "rook" ? new Vector4(.075f, .040f, .020f, 1) : new Vector4(.014f, .011f, .010f, 1); Rows.Set(row, 6, hair);
            foreach (var z in zones) z.t.gameObject.layer = Layer.Limb; slot = CastSystem.Join(this); posing = true; sways = Sway.Find(this);
            string[] n = { "hip", "back", "backL", "thigh" }; for (int i = 0; i < 4; i++) { holster[i] = new GameObject("holster " + n[i]).transform; holster[i].SetParent(bones[i == 0 || i == 3 ? Rig.Hips : Rig.Upper], false); }
            holster[0].localPosition = new Vector3(-.16f, .06f, .02f); holster[0].localRotation = Quaternion.Euler(38, 170, 0); holster[1].localPosition = new Vector3(.10f, .16f, -.21f); holster[1].localRotation = Quaternion.LookRotation(new Vector3(-.55f, -1, 0), Vector3.back);
            holster[2].localPosition = new Vector3(-.10f, .16f, -.21f); holster[2].localRotation = Quaternion.LookRotation(new Vector3(.55f, -1, 0), Vector3.back); holster[3].localPosition = new Vector3(.17f, -.10f, .02f); holster[3].localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
        }

        // One of the town who never fell ill: the same clothes, a warm skin, clean hands.
        public void Living(Color skin, Color hair) { Rows.Set(row, 0, new Vector4(0, 0, .25f, .37f)); Rows.Set(row, 7, new Vector4(skin.r, skin.g, skin.b, 0)); Rows.Set(row, 6, new Vector4(hair.r, hair.g, hair.b, 1)); Rows.Set(row, 2, new Vector4(0, 1, 0, -1)); }
        public void Dye(Color upper, Color lower, Color head, bool on)
        {
            float k = on ? .8f : 0; Vector4 Worn(Color c) { float g = c.r * .3f + c.g * .59f + c.b * .11f; return new Vector4(Mathf.Lerp(g, c.r, .5f) * .72f, Mathf.Lerp(g, c.g, .5f) * .72f, Mathf.Lerp(g, c.b, .5f) * .72f, k); }     // a colour that has been out in the rain
            Rows.Set(row, 55, Worn(upper)); Rows.Set(row, 56, Worn(lower)); Rows.Set(row, 57, Worn(head));
        }

        // ---- what the game asks for ----
        public override void Hold(WeaponModel r, WeaponModel l)
        {
            if (acting == "swap" && right) { nextR = r; nextL = l; swapping = true; return; }
            Give(r, l);
        }
        void Give(WeaponModel r, WeaponModel l)
        {
            Stow(right, 0); Stow(left, 1); right = r; left = l; hold = ZB.Cast.Hold.For(r, l); armed = r ? 1 : 0; swapping = false; magazine = r ? r.magazine : null; if (magazine) magHome = r.transform.InverseTransformPoint(magazine.position);
            foreach (var w in new[] { r, l }) if (w) { w.gameObject.SetActive(true); w.transform.SetParent(transform, false); }
        }
        void Stow(WeaponModel w, int side) { if (w && w != nextR && w != nextL && w.transform.IsChildOf(transform)) w.gameObject.SetActive(false); }

        public override float Recoil { set { if (hold == null) return; hot = 1.3f; float v = Mathf.Clamp(value, 0, 1.5f); kickVel += new Vector3(hold.kick.x * 26, hold.kick.y * 22, hold.kick.z * 60) * v; weaponYaw += (UnityEngine.Random.value - .5f) * hold.kick.y * .35f * v; } }

        public override float Act(string a, float rate = 1)
        {
            if (dead) return 0; float len; act = -1; full = false; acting = a; striking = a.StartsWith("melee", System.StringComparison.Ordinal); actAt = 0; actW = 0; actRate = rate;
            switch (a)
            {
                case "reload": len = (hold == null || hold.melee ? .5f : hold.name == "shotgun" ? 2.2f : hold.name == "launcher" ? 2.6f : hold.name == "pistol" || hold.name == "pair" ? 1.6f : 2.0f); break;
                case "swap": len = .62f; swapped = false; break;
                case "dodge": Clip("hroll", 1.9f, out len); full = true; Roll(); break;
                case "throw": Clip("hthrow", 1.7f, out len); break;
                case "interact": Clip("hpick", 1.8f, out len); full = true; break;
                case "kick": Clip("hkick", 1.6f, out len); full = true; break;
                case "melee1": case "melee2": case "melee3":
                    { string n = hold != null && hold.melee ? hold.strike + a[5] : "hkick"; Clip(n, hold != null && hold.melee ? hold.strikeRate : 1.6f, out len); full = true; hot = 2; break; }
                default: Clip(a, 1, out len); full = true; break;
            }
            actLen = len; return len / rate;
        }
        void Clip(string n, float quick, out float len) { act = Motions.Id(n); if (act < 0) { len = .5f; return; } actRate *= quick; len = Motions.clips[act].Length / quick; }
        // Every recorded swing lands somewhere else in its take. Here the blow always falls at the same share of the action: a short, quick wind-up, then the follow-through.
        float Share => hold.pair ? .29f : .34f;
        float Blow(float t, float len, float hit) { if (hit <= 0) return t; float c = Share * len, from = Mathf.Max(0, hit - c * 2.1f); return t < c ? Mathf.Lerp(from, hit, Mathf.Pow(t / c, 1.2f)) : Mathf.Lerp(hit, len, (t - c) / (len - c)); }
        // when a throw leaves the hand or a blow lands, in seconds from the start of the action
        public float ContactTime(string a)
        {
            string n = a == "throw" ? "hthrow" : a.StartsWith("melee") && hold != null && hold.melee ? hold.strike + a[5] : a; int c = Motions.Id(n); if (c < 0) return .25f; if (hold != null && hold.melee && a != "throw" && Motions.clips[c].hit > 0) return Share * Motions.clips[c].Length / hold.strikeRate; return Motions.clips[c].hit / (a == "throw" ? 1.7f : hold != null && hold.melee ? hold.strikeRate : 1);
        }
        void Roll() { var v = speed; v.y = 0; if (v.sqrMagnitude > .1f) transform.rotation = Quaternion.LookRotation(v); }   // the dive goes where the hero is going

        // ---- legs ----
        static readonly int[] walks = new int[8], runs = new int[8]; static int idle = -1, ready, sprinting;
        static void Learn() { if (idle >= 0 && Motions.Loaded) return; for (int i = 0; i < 8; i++) { walks[i] = Motions.Id("hwalk" + i); runs[i] = Motions.Id("hrun" + i); } idle = Motions.Id("hidle"); ready = Motions.Id("hready"); sprinting = Motions.Id("hsprint"); }

        public override void Prepare(float dt, ref Pose p, NativeArray<Lay> l)
        {
            stoop = Mathf.MoveTowards(stoop, stoopTo, dt * 1.6f); hung -= dt; hang = Mathf.MoveTowards(hang, hung > 0 ? 1 : 0, dt * (hung > 0 ? 9 : 5)); landing = Mathf.MoveTowards(landing, 0, dt * 2.6f);
            Learn(); var c = Motions.clips; float legs = look.legs; bool rolling = acting == "dodge" && actAt < actLen * .8f;
            Vector3 v = speed; v.y = 0; pace = Vector3.Lerp(pace, v, 1 - Mathf.Exp(-13 * dt)); float sp = pace.magnitude; hot -= dt; bool free = aiming < .05f && hot <= 0;
            sprint = Mathf.MoveTowards(sprint, free && sp > 4.6f && Vector3.Dot(pace.normalized, transform.forward) > .8f ? 1 : 0, dt * 4);
            aimW = Mathf.MoveTowards(aimW, Mathf.Max(aiming, hot > 0 ? .85f : 0) * (1 - sprint), dt * 6.5f);
            // standing still the chest turns first; the feet follow with a step once it is far enough round
            if (!rolling)
            {
                float a = Vector3.SignedAngle(transform.forward, facing, Vector3.up); if (sp > .3f) { TurnToFace(dt, 720); turnLeft = 0; }
                else { if (Mathf.Abs(a) > 52) turnLeft = Mathf.Sign(a); if (turnLeft != 0) { TurnToFace(dt, 300); if (Mathf.Abs(a) < 7) turnLeft = 0; } }
            }
            var local = transform.InverseTransformDirection(pace); float want = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg; angle = sp > .15f ? move < .05f ? want : Mathf.LerpAngle(angle, want, 1 - Mathf.Exp(-12 * dt)) : angle;
            float stepping = turnLeft != 0 ? .55f : 0; move = Mathf.MoveTowards(move, Mathf.Max(Mathf.Clamp01(sp / .9f), stepping), dt * 6);
            float s8 = Mathf.Repeat(angle, 360) / 45; int i0 = (int)s8 % 8, i1 = (i0 + 1) % 8; float f = s8 - (int)s8; float vw = Mathf.Lerp(c[walks[i0]].speed, c[walks[i1]].speed, f) * legs, vr = Mathf.Lerp(c[runs[i0]].speed, c[runs[i1]].speed, f) * legs;
            running = Mathf.MoveTowards(running, Mathf.Clamp01((sp - vw) / Mathf.Max(.3f, vr - vw)), dt * 5);
            float a1 = (1 - running) * (1 - f), a2 = (1 - running) * f, a3 = running * (1 - f), a4 = running * f; float lenW = c[walks[i0]].Length, lenR = c[runs[i0]].Length, lenS = c[sprinting].Length; float own = Mathf.Lerp(Mathf.Lerp(vw, vr, running), c[sprinting].speed * legs, sprint), len = Mathf.Lerp(Mathf.Lerp(lenW, lenR, running), lenS, sprint);
            phase += dt / len * (sp > .2f ? Mathf.Clamp(sp / Mathf.Max(.3f, own), .45f, 1.6f) : stepping > 0 ? .9f : 0); idleAt += dt;
            int n = 0; float sum = 0; void Leg(int clip, float w) { sum += w; if (w < .003f) return; l[n] = new Lay { clip = clip, time = Mathf.Repeat(phase, 1) * c[clip].Length, weight = n == 0 ? 1 : w / sum, mask = Mask.All }; n++; }
            Leg(walks[i0], a1); Leg(walks[i1], a2); Leg(runs[i0], a3); Leg(runs[i1], a4); if (sprint > .01f) l[n++] = new Lay { clip = sprinting, time = Mathf.Repeat(phase, 1) * lenS, weight = sprint, mask = Mask.All };
            if (move < .999f) { l[n++] = new Lay { clip = idle, time = idleAt, weight = 1 - move, mask = Mask.All }; float st = hold == null ? 0 : hold.melee ? .8f : aimW * .42f; if (st > .01f) l[n++] = new Lay { clip = ready, time = idleAt, weight = (1 - move) * st, mask = Mask.All }; }
            if (acting != "") Action(dt, l, ref n);
            p.layers = n; float busy = full ? actW : 0; p.lockFeet = rolling || hang > .05f ? 0 : 1; p.hitBack = backPush * .7f; p.hitHead = headPush * .6f; p.seed = 7; p.sway = 1.2f * (1 - busy); p.drop = hold == null ? 0 : hold.crouch * Mathf.Max(aimW, hold.melee ? .6f : 0) * (1 - busy) + Mathf.SmoothStep(0, 1, landing) * .34f + stoop;
            var lean = transform.InverseTransformDirection(speed - pace); p.spine = new Vector3(Mathf.Clamp(lean.z * 3, -9, 9) + (hold != null ? hold.lean * aimW : 0) + sprint * 7 + landing * 26, 0, Mathf.Clamp(-lean.x * 3, -9, 9)) * (1 - busy);
        }

        void Action(float dt, NativeArray<Lay> l, ref int n)
        {
            actAt += dt * (act >= 0 ? 1 : actRate); float t = act >= 0 ? actAt * actRate : actAt, len = act >= 0 ? Motions.clips[act].Length : actLen, left = act >= 0 ? (len - t) / actRate : (actLen - actAt) / actRate;
            bool strike = striking; float tail = strike ? .2f : .16f; actW = Mathf.MoveTowards(actW, left > tail ? 1 : 0, dt * (left > tail ? (acting == "dodge" ? 14 : strike ? 11 : 8) : 1 / tail));
            if (left <= 0) { acting = ""; striking = false; act = -1; actW = 0; full = false; return; }
            if (act < 0) return; bool legs = full && !(strike && pace.magnitude > 1.2f); l[n++] = new Lay { clip = act, time = strike && hold != null && hold.melee ? Blow(Mathf.Min(t, len), len, Motions.clips[act].hit) : Mathf.Min(t, len), weight = Mathf.SmoothStep(0, 1, actW), mask = legs ? Mask.All : Mask.Upper };
        }

        // ---- above the belt ----
        void Model(NativeArray<quaternion> q, float3 hips) { G[0] = q[0]; P[0] = hips; for (int i = 1; i < Rig.Count; i++) { int r = Rig.Parent[i]; Q[i] = q[i]; G[i] = G[r] * Q[i]; P[i] = P[r] + G[r] * look.offsets[i]; } Q[0] = q[0]; }
        void From(int b) { for (int i = b; i < Rig.Count; i++) { int r = Rig.Parent[i]; if (r < 0) continue; G[i] = G[r] * Q[i]; P[i] = P[r] + G[r] * look.offsets[i]; } }
        void Set(int b, Quaternion world) { Q[b] = Quaternion.Inverse(G[Rig.Parent[b]]) * world; }

        public override void Refine(float dt, NativeArray<quaternion> q, ref float3 hips)
        {
            Model(q, hips); if (hang > .01f) { Legs(); hips = P[0]; } breath += dt; for (float rest = dt; rest > 0; rest -= .012f) { float step = Mathf.Min(rest, .012f); kickVel += (-420 * kick - 26 * kickVel) * step; kick += kickVel * step; } weaponYaw *= Mathf.Exp(-9 * dt); weaponPitch *= Mathf.Exp(-9 * dt);
            float whole = full ? 1 - actW : 1; Quaternion body = transform.rotation; Vector3 aimLocal = Quaternion.Inverse(body) * (target - transform.position) - (P[Rig.R + Rig.Arm] + Vector3.up * .06f); if (aimLocal.sqrMagnitude < .3f) aimLocal = Vector3.forward * 5;
            float yaw = Mathf.Clamp(Mathf.Atan2(aimLocal.x, aimLocal.z) * Mathf.Rad2Deg, -80, 80), pitch = Mathf.Clamp(-Mathf.Asin(aimLocal.normalized.y) * Mathf.Rad2Deg, -55, 60);
            float faceYaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, facing, Vector3.up), -70, 70), w = aimW * whole; if (aiming < .02f && hot <= 0) { yaw = faceYaw; pitch *= .3f; }
            bool gun = hold != null && !hold.melee && right;
            // chest: takes most of the turn and some of the tilt, side-on for long guns
            float side = gun ? hold.blade * w : 0; var chestWant = Quaternion.Euler(pitch * .45f + 4, yaw + side, 0); float k = (gun ? Mathf.Lerp(.35f, .92f, w) : .30f) * whole * (1 - .6f * sprint);
            Vector3 b0 = P[Rig.Spine]; for (int i = Rig.Spine; i <= Rig.Upper; i++) { float s = (i - Rig.Spine + 1) / 3f; var g = Quaternion.Slerp(G[i], Quaternion.Slerp(G[0], chestWant, s) , k); G[i] = g; }
            for (int i = Rig.Spine; i <= Rig.Upper; i++) { var g = G[i]; Set(i, g); G[i] = g; }
            Q[Rig.Upper] = Q[Rig.Upper] * Quaternion.Euler(-kick.z * .9f, -kick.z * .7f, 0); From(Rig.Spine);
            // head: looks where the aim is, cheek to the stock
            var headWant = Quaternion.Euler(pitch * .9f + (gun && !hold.oneHand ? 4 * w : 0), yaw * .96f, gun && !hold.oneHand ? -9 * w : 0); Idle(ref headWant, w); float hk = (.55f + .4f * w) * whole; var hg = Quaternion.Slerp(G[Rig.Head], headWant, hk); Set(Rig.Neck, Quaternion.Slerp(G[Rig.Neck], headWant, .45f * hk)); From(Rig.Neck); Set(Rig.Head, hg); From(Rig.Neck);
            float reach = acting == "dodge" || acting == "interact" || acting == "throw" || acting == "kick" ? 1 - actW : 1;
            if (gun) Gun(dt, yaw, pitch, w, reach); else if (hold != null && right) Blade(dt, whole); else Empty();
            if (hang > .01f) Reach();
            for (int s = 0; s < 2; s++) Fingers(s == 0 ? Rig.L : Rig.R, s == 0 ? -1 : 1, reach, gun);
            for (int i = 0; i < Rig.Count; i++) q[i] = Q[i]; q[0] = (quaternion)Q[0]; PoseJob.Twist(q);
        }

        // ---- on the line: the body leans into the pull, the legs trail and swing, the left arm goes up along the rope ----
        Vector3 Rope() { var d = Quaternion.Inverse(transform.rotation) * (line - transform.position) - P[Rig.L + Rig.Arm]; return d.sqrMagnitude < .1f ? Vector3.up : d.normalized; }
        void Legs()
        {
            float k = Mathf.SmoothStep(0, 1, hang), t = breath * 5; var d = Rope(); float over = Mathf.SmoothStep(0, 1, Mathf.Clamp01((.55f - d.y) / .9f)); if (d.y < .75f) d = new Vector3(d.x * (1 - over), .75f, Mathf.Abs(d.z) * (1 - over * .55f)).normalized;      // over the gutter: a vault on the left hand, knees up
            var tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, d), .62f * k) * Quaternion.Euler(0, 14 * k, 0);
            var mid = P[Rig.Upper]; G[0] = tilt * G[0]; Q[0] = G[0]; P[0] = mid + tilt * (P[0] - mid); From(Rig.Spine);
            void Bone(int b, Vector3 way, Vector3 rest) { var g = tilt * Quaternion.FromToRotation(rest.normalized, way.normalized); Set(b, Quaternion.Slerp(G[b], g, k)); From(b); }
            float a = Mathf.Sin(t) * .10f, c = Mathf.Sin(t * .9f + 1.4f) * .12f;
            Bone(Rig.ThighL, Vector3.Lerp(new Vector3(-.10f, -.86f, .42f + a), new Vector3(-.16f, -.30f, .95f), over), look.offsets[Rig.ShinL]); Bone(Rig.ShinL, new Vector3(-.04f, -.62f, -.74f + a), look.offsets[Rig.FootL]); Bone(Rig.FootL, new Vector3(0, -.75f, .55f), new Vector3(0, -.35f, 1));
            Bone(Rig.ThighR, Vector3.Lerp(new Vector3(.12f, -.98f, -.10f + c), new Vector3(.14f, -.62f, .70f), over), look.offsets[Rig.ShinR]); Bone(Rig.ShinR, new Vector3(.06f, -.80f, -.58f + c), look.offsets[Rig.FootR]); Bone(Rig.FootR, new Vector3(0, -.85f, .40f), new Vector3(0, -.35f, 1));
        }
        void Reach()
        {
            var d = Rope(); float len = (look.offsets[Rig.L + Rig.Fore].magnitude + look.offsets[Rig.L + Rig.Hand].magnitude) * .97f; var hr = HandFrom(Vector3.ProjectOnPlane(Vector3.right, d), d, -1); IK(Rig.L, -1, P[Rig.L + Rig.Arm] + d * len, hr, Mathf.SmoothStep(0, 1, hang));
        }

        // breathing and a slow look around when nothing happens
        void Idle(ref Quaternion head, float w)
        {
            float calm = (1 - move) * (1 - w) * (acting == "" ? 1 : 0); Q[Rig.Chest] = Q[Rig.Chest] * Quaternion.Euler(-Mathf.Sin(breath * 1.7f) * 1.1f, 0, 0); if (calm < .05f) return;
            float a = Mathf.PerlinNoise(breath * .11f, 3) - .5f, b = Mathf.PerlinNoise(breath * .09f, 9) - .5f; head = head * Quaternion.Euler(b * 18 * calm, Mathf.Clamp(a * 150, -42, 42) * calm, 0);
        }

        // the frame of a hand closed on a grip: its position and turn from the weapon's
        static readonly Quaternion HandOnGun = Quaternion.Inverse(Quaternion.LookRotation(Vector3.right, Vector3.forward));   // weapon +Z along the fingers, +Y to the thumb side
        static readonly Vector3 PalmR = new Vector3(.078f, -.030f, .012f), PalmL = new Vector3(-.080f, -.034f, .004f);

        void Gun(float dt, float yaw, float pitch, float w, float reach)
        {
            var sh = P[Rig.R + Rig.Arm]; var aimRot = Quaternion.Euler(pitch, yaw, 0); var easy = Quaternion.Euler(pitch * .25f, yaw * .8f, 0); float sprintW = sprint * (1 - w);
            var pos = Vector3.Lerp(sh + easy * Vector3.Lerp(hold.ready, hold.run, sprintW), sh + aimRot * hold.aimed, Mathf.SmoothStep(0, 1, w));
            var low = Vector3.Lerp(hold.readyTurn, hold.runTurn, sprintW); var rot = Quaternion.Slerp(easy * Quaternion.Euler(low), aimRot, Mathf.SmoothStep(0, 1, w));
            // point exactly at the target from where the gun is
            if (w > .5f) { var d = Quaternion.Inverse(transform.rotation) * (target - transform.position) - (pos + aimRot * new Vector3(0, .06f, 0)); if (d.sqrMagnitude > .6f) rot = Quaternion.Slerp(rot, Quaternion.LookRotation(d), (w - .5f) * 2); }
            float bob = Mathf.Sin(phase * Mathf.PI * 4) * .012f * move * (1 - .6f * w), roll = Mathf.Sin(phase * Mathf.PI * 2) * 2.5f * move * (1 - .5f * w); pos += new Vector3(Mathf.Sin(phase * Mathf.PI * 2) * .010f * move, bob + Mathf.Sin(breath * 1.7f) * .003f, 0); rot *= Quaternion.Euler(-kick.y, weaponYaw, roll); pos -= rot * Vector3.forward * kick.x;
            float lag = 1 - Mathf.Exp(-(26 + 30 * w) * dt); gunPos = gunPos == Vector3.zero ? pos : Vector3.Lerp(gunPos, pos, lag); gunRot = Quaternion.Slerp(gunRot, rot, lag); pos = gunPos; rot = gunRot;
            float reload = acting == "reload" ? Mathf.Clamp01(actAt / actLen) : -1; var leftPos = Vector3.zero; var leftRot = Quaternion.identity; float leftOwn = 0; Swap(ref pos, ref rot);
            if (reload >= 0) Reload(reload, ref pos, ref rot, out leftPos, out leftRot, out leftOwn); else if (right) right.Reload(-1);
            Arm(Rig.R, 1, pos, rot, reach); PlaceWeapon(right, pos, rot, Rig.R, reach);
            if (hold.pair && left)
            {
                var lsh = P[Rig.L + Rig.Arm]; Vector3 M(Vector3 v) { return new Vector3(-v.x, v.y, v.z); } var lp = Vector3.Lerp(lsh + easy * M(Vector3.Lerp(hold.ready, hold.run, sprintW)), lsh + aimRot * M(hold.aimed), Mathf.SmoothStep(0, 1, w)); var lt = Quaternion.Inverse(transform.rotation) * (target - transform.position) - lp; var lr = Quaternion.Slerp(easy * Quaternion.Euler(low.x, -low.y, 0), Quaternion.LookRotation(lt), Mathf.SmoothStep(0, 1, w)) * Quaternion.Euler(-kick.y * .8f, 0, -roll); lp -= lr * Vector3.forward * kick.x * .8f;
                if (reload >= 0) { float dip = Mathf.Sin(reload * Mathf.PI); lp += new Vector3(.05f, -.20f, -.12f) * dip; lr *= Quaternion.Euler(30 * dip, 20 * dip, 0); }
                Arm(Rig.L, -1, lp, lr, reach); PlaceWeapon(left, lp, lr, Rig.L, reach); return;
            }
            // left hand: under the barrel, or wrapped round the other hand
            Vector3 gp; Vector3 palm, fingers; if (right.gripL) { gp = pos + rot * right.transform.InverseTransformPoint(right.gripL.position); palm = rot * new Vector3(.22f, 1, 0); fingers = rot * new Vector3(.62f, 0, .78f); }
            else if (hold.oneHand) { gp = pos + rot * new Vector3(-.030f, -.022f, .024f); palm = rot * new Vector3(1, .10f, -.25f); fingers = rot * new Vector3(.25f, -.45f, .86f); }
            else { gp = pos + rot * new Vector3(0, .03f, .34f); palm = rot * new Vector3(.22f, 1, 0); fingers = rot * new Vector3(.62f, 0, .78f); }
            var hr = HandFrom(palm, fingers, -1); var hp = gp - hr * PalmL; if (leftOwn > 0) { hp = Vector3.Lerp(hp, leftPos, leftOwn); hr = Quaternion.Slerp(hr, leftRot, leftOwn); }
            float two = hold.oneHand ? Mathf.Lerp(.0f, 1, Mathf.Max(w * 1.6f, reload >= 0 ? 1 : 0)) * (1 - sprint) : 1; IK(Rig.L, -1, hp, hr, reach * Mathf.Clamp01(two));
        }
        static Quaternion HandFrom(Vector3 palm, Vector3 fingers, float s) { var y = -palm.normalized; var x = Vector3.ProjectOnPlane(fingers, y).normalized * s; return Quaternion.LookRotation(Vector3.Cross(x, y), y); }

        void Arm(int o, float s, Vector3 grip, Quaternion rot, float reach)
        {
            // right hand: fingers forward along the gun, back of the hand outwards, tipped with the rake of the grip
            var y = rot * new Vector3(s, 0, 0); var x = rot * Quaternion.Euler(14, 0, 0) * Vector3.forward * s; var hr = Quaternion.LookRotation(Vector3.Cross(x, y), y); IK(o, s, grip - hr * (s > 0 ? PalmR : PalmL), hr, reach);
        }

        void IK(int o, float s, Vector3 hand, Quaternion hr, float w)
        {
            if (w < .01f) return; int a = o + Rig.Arm, f = o + Rig.Fore, h = o + Rig.Hand; Vector3 sh = P[a]; float la = look.offsets[f].magnitude, lb = look.offsets[h].magnitude; var d = hand - sh; float D = d.magnitude, max = (la + lb) * .985f;
            // shoulders give a little before the elbow locks
            if (D > max * .93f) { var c = o + Rig.Clav; var g = G[c] * Quaternion.identity; var to = Quaternion.FromToRotation(sh - P[c], sh - P[c] + d.normalized * Mathf.Min(.07f, D - max * .93f)); Set(c, Quaternion.Slerp(Quaternion.identity, to, w) * g); From(c); sh = P[a]; d = hand - sh; D = d.magnitude; }
            D = Mathf.Clamp(D, .12f, max); d.Normalize(); var chest = G[Rig.Upper]; var pole = chest * new Vector3(s * .55f, -1, -.25f); pole = Vector3.ProjectOnPlane(pole, d).normalized; float x = (la * la - lb * lb + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); var el = sh + d * x + pole * y; var wrist = sh + d * D;
            // bones run along x; the hinge of the elbow is y, bending towards the front
            Quaternion Along(Vector3 dir, Vector3 hinge) { var X = dir.normalized * s; var Y = Vector3.ProjectOnPlane(hinge, X).normalized; return Quaternion.LookRotation(Vector3.Cross(X, Y), Y); }
            var hingeY = Vector3.Cross(wrist - el, el - sh) * -s; if (hingeY.sqrMagnitude < 1e-7f) hingeY = chest * Vector3.up;
            var ga = Along(el - sh, hingeY); var gf = Along(wrist - el, hingeY);
            Set(a, Quaternion.Slerp(G[a], ga, w)); From(a); Set(f, Quaternion.Slerp(G[f], gf, w)); From(f); Set(h, Quaternion.Slerp(G[h], hr, w)); From(h);
        }

        void PlaceWeapon(WeaponModel m, Vector3 pos, Quaternion rot, int o, float reach)
        {
            if (!m) return; if (reach < .999f)
            {   // the hand has gone off to do something else: the weapon goes with it
                float s = o == Rig.R ? 1 : -1; var hr = G[o + Rig.Hand]; var hp = P[o + Rig.Hand] + hr * (s > 0 ? PalmR : PalmL); var X = hr * new Vector3(s, 0, 0); var Y = hr * Vector3.up; var own = Quaternion.LookRotation(Quaternion.AngleAxis(-14 * s, Y * s) * X, Vector3.Cross(X, Y * s) * 1f); pos = Vector3.Lerp(hp, pos, reach); rot = Quaternion.Slerp(own, rot, reach);
            }
            if (m.transform.parent == transform) m.transform.SetLocalPositionAndRotation(pos, rot);
        }

        // ---- blades: the recorded swing leads, the weapon sits in the fist, the left hand finds the handle ----
        void Blade(float dt, float whole)
        {
            float s = striking ? actW : 0, rest = 1 - s;
            if (rest > .01f && !(full && acting != ""))
            {   // guard: hilt at the hip, point up and forward; trailing low when sprinting
                var hip = P[0]; Vector3 at, dir; var turn = Quaternion.Euler(0, Mathf.Clamp(Vector3.SignedAngle(transform.forward, facing, Vector3.up), -60, 60) * .5f, 0); float run = Mathf.Max(sprint, running * move);
                switch (hold.name)
                {
                    case "twin": at = new Vector3(.27f, .10f, .24f); dir = new Vector3(-.12f, .42f, 1); break; case "axe": at = new Vector3(.17f, .06f, .22f); dir = new Vector3(-.55f, .75f, .62f); break;
                    case "spear": at = new Vector3(.21f, .14f, .02f); dir = new Vector3(-.22f, .10f, 1); break; case "hammer": at = new Vector3(.19f, .02f, .20f); dir = new Vector3(-.60f, .62f, .55f); break; default: at = new Vector3(.12f, .10f, .28f); dir = new Vector3(-.10f, .72f, .95f); break;
                }
                at = Vector3.Lerp(at, new Vector3(.27f, .04f, -.02f), run); dir = Vector3.Slerp(dir.normalized, new Vector3(.18f, -.28f, -1).normalized, run * (hold.name == "spear" ? 0 : 1)); at += new Vector3(0, Mathf.Sin(breath * 1.7f) * .004f + Mathf.Sin(phase * Mathf.PI * 4) * .012f * move, 0);
                BladeHand(Rig.R, 1, hip + turn * at, turn * dir, rest); if (hold.pair) BladeHand(Rig.L, -1, hip + turn * new Vector3(-at.x, at.y, at.z), turn * new Vector3(-dir.x, dir.y, dir.z), rest);
            }
            InFist(right, Rig.R, 1); if (hold.pair) { if (left) InFist(left, Rig.L, -1); return; }
            // left hand on the handle: its marker, or a hand's width behind the right one
            bool both = acting == "" || striking; float bw = both ? Mathf.Lerp(1, .15f, Mathf.Max(sprint, running * move) * rest) : 1 - actW; if (bw < .01f || !right) return; var wp = right.transform.localPosition; var wr = right.transform.localRotation;
            var g = right.gripL ? right.transform.InverseTransformPoint(right.gripL.position) : new Vector3(0, 0, hold.name == "spear" ? .42f : hold.name == "katana" ? -.11f : -.22f); var hr = FistOn(wr, -1); var hp = wp + wr * g - hr * PalmL; float far = (hp - P[Rig.L + Rig.Arm]).magnitude / (look.offsets[Rig.L + Rig.Fore].magnitude + look.offsets[Rig.L + Rig.Hand].magnitude); IK(Rig.L, -1, hp, hr, bw * Mathf.Clamp01((1.45f - far) * 5));
        }
        // fist around a handle: weapon +Z leaves on the thumb side, the edge (-Y) faces the knuckles
        static Quaternion FistOn(Quaternion weapon, float s) { var z = weapon * Vector3.forward; var x = weapon * Vector3.down * s; var y = Vector3.Cross(z, x); return Quaternion.LookRotation(z, y); }
        void BladeHand(int o, float s, Vector3 at, Vector3 dir, float w) { var wr = Quaternion.LookRotation(dir, Vector3.up); if (Mathf.Abs(dir.normalized.y) > .9f) wr = Quaternion.LookRotation(dir, Vector3.back); var hr = FistOn(wr, s); IK(o, s, at - hr * (s > 0 ? PalmR : PalmL), hr, w); }
        void InFist(WeaponModel m, int o, float s)
        {
            if (!m || m.transform.parent != transform) return; var hr = G[o + Rig.Hand]; var z = hr * Vector3.forward; var y = hr * new Vector3(-s, 0, 0); var rot = Quaternion.LookRotation(z, y) * Quaternion.Euler(striking ? 14 * actW : 0, 0, 0); var pos = P[o + Rig.Hand] + hr * (s > 0 ? PalmR : PalmL); Swap(ref pos, ref rot); m.transform.SetLocalPositionAndRotation(pos, rot);
        }
        void Empty() { }

        // ---- changing weapons: down to the holster or over the shoulder, and up again with the other one ----
        void Swap(ref Vector3 pos, ref Quaternion rot)
        {
            if (acting != "swap") return; float t = Mathf.Clamp01(actAt / actLen); if (t > .5f && !swapped) { swapped = true; if (swapping) { Give(nextR, nextL); nextR = nextL = null; } }
            float k = Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(t - .5f) * 2); bool back = hold == null || !(hold.name == "pistol" || hold.name == "pair" || hold.name == "katana"); var h = P[0] + G[0] * new Vector3(.20f, -.02f, .0f); var over = P[Rig.Upper] + G[Rig.Upper] * new Vector3(.17f, .26f, -.10f);
            pos = Vector3.Lerp(pos, back ? over : h, k); rot = Quaternion.Slerp(rot, back ? G[Rig.Upper] * Quaternion.Euler(-70, 0, 20) : Quaternion.Euler(75, 10, 0), k);
        }

        // ---- reloading: hand to the magazine, down to the belt, back up, slap, rack ----
        void Reload(float t, ref Vector3 pos, ref Quaternion rot, out Vector3 lp, out Quaternion lr, out float own)
        {
            // the gun tips over and comes in while the left hand works
            float tip = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 7)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - t) * 6)); bool shells = hold.name == "shotgun"; var chest = P[Rig.Upper] + G[Rig.Upper] * new Vector3(.10f, -.10f, .30f); pos = Vector3.Lerp(pos, chest, tip * .75f); rot = Quaternion.Slerp(rot, G[Rig.Upper] * (shells ? Quaternion.Euler(-12, -28, -65) : hold.oneHand ? Quaternion.Euler(-28, -16, -12) : Quaternion.Euler(-20, -26, 26)), tip * .9f);
            float bump = Pulse(t, .16f, .05f) * .6f + Pulse(t, .66f, .05f) + Pulse(t, .86f, .04f) * .7f; pos += rot * new Vector3(0, bump * .012f, -bump * .008f); rot *= Quaternion.Euler(-bump * 5, 0, 0);
            if (right) right.Reload(t); var gp = pos; var gr = rot; Vector3 At(Vector3 w) { return gp + gr * w; }
            Vector3 mag = magazine && right ? At(magHome) : At(hold.oneHand ? new Vector3(0, -.09f, -.01f) : new Vector3(0, -.08f, .13f)), belt = P[0] + G[0] * new Vector3(-.17f, .07f, .09f), bolt = At(new Vector3(0, .075f, hold.oneHand ? -.03f : .06f));
            var up = HandFrom(rot * new Vector3(.35f, 1, 0), rot * new Vector3(.8f, 0, .5f), -1); var down = HandFrom(G[0] * new Vector3(1, .1f, 0), G[0] * new Vector3(0, -1, .25f), -1); var pull = HandFrom(rot * new Vector3(.4f, -1, 0), rot * new Vector3(.9f, 0, .2f), -1); own = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 9)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - t) * 8));
            if (shells)
            {   // four shells from the belt, one after the other
                float c = t * 4.6f; int n = Mathf.Min(3, (int)c); float u = Mathf.Clamp01(c - n); var port = At(new Vector3(0, -.015f, .10f)); float go = Mathf.SmoothStep(0, 1, Mathf.PingPong(u * 2, 1)); if (c >= 4) { lp = Vector3.Lerp(port, bolt, Mathf.SmoothStep(0, 1, Mathf.Clamp01((c - 4) * 3))); lr = up; } else { lp = Vector3.Lerp(port, belt, go); lr = Quaternion.Slerp(up, down, go); } lp -= lr * PalmL; return;
            }
            Vector3 a; Quaternion r; float S(float x0, float x1) { return Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - x0) / (x1 - x0))); }
            if (t < .16f) { a = mag; r = up; } else if (t < .38f) { float u = S(.16f, .38f); a = Vector3.Lerp(mag, belt, u) + gr * Vector3.down * Mathf.Sin(u * Mathf.PI) * .06f; r = Quaternion.Slerp(up, down, u); } else if (t < .46f) { a = belt; r = down; } else if (t < .66f) { float u = S(.46f, .66f); a = Vector3.Lerp(belt, mag, u) - gr * Vector3.up * Mathf.Sin(u * Mathf.PI) * .05f; r = Quaternion.Slerp(down, up, Mathf.Clamp01(u * 1.6f)); } else if (t < .74f) { a = mag; r = up; } else { float u = S(.74f, .84f), z = S(.84f, .90f); a = Vector3.Lerp(mag, bolt, u) - gr * Vector3.forward * .06f * z; r = Quaternion.Slerp(up, pull, u); }
            lp = a - r * PalmL; lr = r; if (magazine) { bool gone = t > .16f && t < .66f; magInHand = gone; }
        }
        bool magInHand; static float Pulse(float t, float at, float w) { float x = (t - at) / w; return x < 0 || x > 1 ? 0 : Mathf.Sin(x * Mathf.PI); }

        void Fingers(int o, float s, float reach, bool gun)
        {
            var shape = Grip.Shape.Relaxed; bool r = s > 0; if (hold != null && right) { if (hold.melee) shape = r || hold.pair || acting == "" || striking ? Grip.Shape.Handle : Grip.Shape.Relaxed; else if (r || hold.pair) shape = Grip.Shape.Trigger; else shape = acting == "reload" ? Grip.Shape.Support : hold.oneHand && aimW < .4f ? Grip.Shape.Relaxed : hold.oneHand ? Grip.Shape.Handle : Grip.Shape.Support; }
            if (!r && acting == "throw") shape = Grip.Shape.Open; for (int f = 0; f < 5; f++) for (int i = 0; i < 3; i++) Q[o + Rig.Fingers + f * 3 + i] = Grip.Bend(shape, f, i, s);
        }

        public override void After(float dt)
        {
            base.After(dt); if (dead) return;
            if (magazine)
            {   // the magazine travels with the left hand between the pouch and the gun
                if (magInHand && acting == "reload") { if (!magParent) { magParent = magazine.parent; magPos = magazine.localPosition; magRot = magazine.localRotation; } var h = bones[Rig.L + Rig.Hand]; magazine.position = h.TransformPoint(PalmL); magazine.rotation = right.transform.rotation; }
                else if (magParent) { magazine.SetParent(magParent, false); magazine.localPosition = magPos; magazine.localRotation = magRot; magParent = null; }
                if (acting != "reload") magInHand = false;
            }
            if (sways != null) foreach (var s in sways) s.Move(this, dt);
        }
        public override void Flinch(in Hit h) { base.Flinch(h); if (!dead && h.force > 60 && acting == "") Act("hhit", 1.3f); }
        protected override void Fell() { if (right) right.transform.SetParent(bones[Rig.R + Rig.Hand], true); if (left) left.transform.SetParent(bones[Rig.L + Rig.Hand], true); }
        public override void Hidden(bool on) { Fade(on ? 1 : 0); }
        public override bool Sever(Limb limb, in Hit h) { return false; }   // the survivors stay in one piece

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Plug() { ZB.Make.Hero = Make; }
    }

    // Coat tails, scarves, braids and straps: chains of extra bones on springs, kept out of the legs and back.
    public class Sway
    {
        public int[] bones; Vector3[] at, vel; float stiff, damp, heavy; bool cloth; bool ready;
        public static Sway[] Find(Person p)
        {
            var l = p.look; var done = new HashSet<int>(); var all = new List<Sway>();
            for (int i = 0; i < l.extraNames.Length; i++)
            {
                int b = Rig.Count + i; if (done.Contains(b) || l.extraNames[i].StartsWith("rope") || l.extraNames[i].StartsWith("flap") || l.extraNames[i] == "lamp" || l.extraNames[i] == "glow" || l.extraNames[i].StartsWith("puff") || l.extraNames[i].StartsWith("cap") || l.id == "bloom" && !l.extraNames[i].StartsWith("vine")) continue; var c = new List<int> { b }; done.Add(b); for (int j = i + 1; j < l.extraNames.Length; j++) if (l.extraParents[j] == c[c.Count - 1]) { c.Add(Rig.Count + j); done.Add(Rig.Count + j); }
                string n = l.extraNames[i]; bool tail = n.StartsWith("tail"); all.Add(new Sway { bones = c.ToArray(), at = new Vector3[c.Count], vel = new Vector3[c.Count], cloth = tail, stiff = tail ? 38 : n.StartsWith("kit") ? 160 : 34, damp = tail ? 5.5f : n.StartsWith("kit") ? 14 : 5, heavy = tail ? 7 : 6 });
            }
            return all.ToArray();
        }
        public void Move(Person p, float dt)
        {
            dt = Mathf.Min(dt, 1 / 30f); for (int i = 0; i < bones.Length; i++)
            {
                var t = p.bones[bones[i]]; t.localRotation = Quaternion.identity; Vector3 axis = i + 1 < bones.Length ? p.look.offsets[bones[i + 1]] : p.look.offsets[bones[i]].magnitude > .02f && i > 0 ? p.look.offsets[bones[i]] : Vector3.down * .12f; var rest = t.TransformPoint(axis); float len = axis.magnitude;
                if (!ready) { at[i] = rest; vel[i] = Vector3.zero; }
                vel[i] += ((rest - at[i]) * stiff + Vector3.down * heavy * .35f) * dt; vel[i] *= Mathf.Exp(-damp * dt); at[i] += vel[i] * dt; if (cloth) at[i] = OutOfLegs(p, at[i], .035f);
                var d = at[i] - t.position; if (d.sqrMagnitude > 1e-6f) { var q = d.normalized * len; at[i] = t.position + q; t.rotation = Quaternion.FromToRotation(t.TransformDirection(axis), q) * t.rotation; }
            }
            ready = true;
        }
        static Vector3 OutOfLegs(Person p, Vector3 x, float gap)
        {
            for (int s = 0; s < 2; s++) for (int k = 0; k < 2; k++) { int b = (s == 0 ? Rig.ThighL : Rig.ThighR) + k; Vector3 a = p.bones[b].position, e = p.bones[b + 1].position, d = e - a; float u = Mathf.Clamp01(Vector3.Dot(x - a, d) / d.sqrMagnitude), r = (k == 0 ? Mathf.Lerp(.10f, .075f, u) : .065f) + gap; var n = x - (a + d * u); float m = n.magnitude; if (m < r && m > 1e-4f) x += n * (r / m - 1); }
            return x;
        }
    }
}

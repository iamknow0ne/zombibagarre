using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB.Cast
{
    // What heroes and infected share: the skeleton, the dressed mesh, hit zones, wounds, lost limbs, the fall.
    public abstract class Person : Body
    {
        public CastLook look; public Transform[] bones; public SkinnedMeshRenderer skin; public Material[] mats;
        public int slot = -1, row = -1; public bool posing, dead;
        protected float jolt;                                // time left of a stagger
        protected Vector3 backPush, backVel, headPush, headVel;   // springs that hits shove, degrees
        internal Vector3 speed, facing = Vector3.forward, target; internal float aiming;
        readonly HashSet<Limb> lost = new HashSet<Limb>(); int wounds, cuts; readonly List<GameObject> stumps = new List<GameObject>();
        internal readonly List<Zone> zones = new List<Zone>();
        internal readonly List<(Collider c, Limb l)> more = new List<(Collider, Limb)>();   // colliders of their own on somebody's kit: a lamp, a bucket
        internal class Zone { public Limb limb, part; public int bone; public Transform t; public CapsuleCollider c; public Rigidbody rb; public ConfigurableJoint joint; public Vector3 was, wasV; public Quaternion wasQ; }

        // ---- building ----
        protected void Build(CastLook l)
        {
            look = l; height = l.height; int n = l.joints.Length; bones = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                int p = i < Rig.Count ? Rig.Parent[i] : l.extraParents[i - Rig.Count]; var t = new GameObject(i < Rig.Count ? Rig.Names[i] : l.extraNames[i - Rig.Count]).transform;
                t.SetParent(p < 0 ? transform : bones[p], false); t.localPosition = l.offsets[i]; bones[i] = t;
            }
            row = Rows.Take(); Rows.Clear(row); mats = Wardrobe.Dress(l.set, row); skin = Mesh("skin", l.mesh, bones, mats);
            head = bones[Rig.Head]; chest = bones[Rig.Upper]; handL = bones[Rig.L + Rig.Hand]; handR = bones[Rig.R + Rig.Hand];
            Zones(); Rows.Set(row, 2, new Vector4(0, 1, 0, 0)); Rows.Set(row, 7, new Vector4(1, 1, 1, 0)); Rows.Set(row, 8, new Vector4(0, 0, l.joints[Rig.Jaw].y - .02f, 0));
        }

        SkinnedMeshRenderer Mesh(string name, Mesh m, Transform[] b, Material[] mat)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.bones = b; r.rootBone = b[0]; r.sharedMaterials = Wardrobe.Fit(m, mat);
            r.localBounds = new Bounds(new Vector3(0, -.05f, 0), new Vector3(1.9f, 2.4f, 1.9f)); r.shadowCastingMode = ShadowCastingMode.On; r.updateWhenOffscreen = false; r.skinnedMotionVectors = true; r.quality = SkinQuality.Bone4; return r;
        }

        // Capsules measured from the joints. They double as the falling body.
        // one place she can be hit, for bodies that are no people: a capsule from a to b, given in the modelled pose
        internal Zone Block(Limb limb, Limb part, int bone, Vector3 a, Vector3 b, float r)
        {
            var t = bones[bone]; t.gameObject.layer = Layer.Limb; var turn = Quaternion.Inverse(look.bind[bone]); a = turn * (a - look.joints[bone]); b = turn * (b - look.joints[bone]); var d = b - a; var g = new GameObject("zone") { layer = Layer.Limb }; g.transform.SetParent(t, false); g.transform.localPosition = (a + b) / 2; g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d); var c = g.AddComponent<CapsuleCollider>(); c.radius = r; c.height = d.magnitude + 2 * r; c.direction = 1;
            var rb = t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; var z = new Zone { limb = limb, part = part, bone = bone, t = t, c = c, rb = rb }; zones.Add(z); Body.Zones[c] = limb; return z;
        }
        void Zones()
        {
            if (look.id == "bloom") { BloomMother.Zones(this); return; }
            float k = look.legs / .85f; var o = look.offsets;
            Zone Z(Limb limb, int bone, Vector3 a, Vector3 b, float r, float mass)
            {
                var t = bones[bone]; t.gameObject.layer = Layer.Limb; var c = t.gameObject.AddComponent<CapsuleCollider>(); var d = b - a; c.center = (a + b) / 2; c.radius = r; c.height = d.magnitude + 2 * r;
                c.direction = Mathf.Abs(d.x) > Mathf.Abs(d.y) && Mathf.Abs(d.x) > Mathf.Abs(d.z) ? 0 : Mathf.Abs(d.y) > Mathf.Abs(d.z) ? 1 : 2;
                var rb = t.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = mass; rb.interpolation = RigidbodyInterpolation.None; rb.angularDamping = 1.2f; rb.linearDamping = .35f; rb.maxAngularVelocity = 11; rb.excludeLayers = NotCorpses; rb.solverIterations = 10; rb.maxDepenetrationVelocity = 2.5f;
                var z = new Zone { limb = limb, part = limb, bone = bone, t = t, c = c, rb = rb }; zones.Add(z); Body.Zones[c] = limb; return z;
            }
            float w = Mathf.Abs(o[Rig.L + Rig.Arm].x + o[Rig.L + Rig.Clav].x);
            var hips = Z(Limb.Belly, Rig.Hips, new Vector3(-.055f, .02f, 0) * k, new Vector3(.055f, .02f, 0) * k, .135f * k, 14);
            var up = Z(Limb.Chest, Rig.Chest, new Vector3(-w * .42f, .11f * k, .015f), new Vector3(w * .42f, .11f * k, .015f), .145f * k, 18);
            var he = Z(Limb.Head, Rig.Head, new Vector3(0, .045f, .03f), new Vector3(0, .10f, .03f), .098f, 5);
            Join(up, hips, -30, 50, 30, 25); Join(he, up, -35, 45, 45, 30);
            for (int s = 0; s < 2; s++)
            {
                int A = s == 0 ? Rig.L : Rig.R, T = s == 0 ? Rig.ThighL : Rig.ThighR; float g = s == 0 ? -1 : 1; var f = o[A + Rig.Fore]; var h = o[A + Rig.Hand];
                var ar = Z(s == 0 ? Limb.ArmL : Limb.ArmR, A + Rig.Arm, f * .1f, f * .92f, .052f * k, 2.4f); var fo = Z(s == 0 ? Limb.ForearmL : Limb.ForearmR, A + Rig.Fore, h * .05f, h * 1.32f, .043f * k, 1.8f);
                var th = Z(s == 0 ? Limb.ThighL : Limb.ThighR, T, o[T + 1] * .12f, o[T + 1] * .93f, .080f * k, 8); var sh = Z(s == 0 ? Limb.ShinL : Limb.ShinR, T + 1, o[T + 2] * .05f, o[T + 2] * .98f, .056f * k, 4);
                Join(ar, up, -80, 80, 85, 80); Join(fo, ar, 0, 140, 12, 3, new Vector3(0, -g, 0)); Join(th, hips, -100, 30, 40, 30); Join(sh, th, 0, 135, 8, 3, Vector3.right);
            }
        }

        static void Join(Zone a, Zone b, float lo, float hi, float y, float z, Vector3 axis = default)
        {
            var j = a.t.gameObject.AddComponent<ConfigurableJoint>(); a.joint = j; j.connectedBody = b.rb; j.anchor = Vector3.zero; j.axis = axis == default ? Vector3.right : axis; j.secondaryAxis = axis == default || axis == Vector3.right ? Vector3.up : Vector3.forward;
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited;
            // the joint counts its angle the other way round
            j.lowAngularXLimit = new SoftJointLimit { limit = -hi, bounciness = .05f }; j.highAngularXLimit = new SoftJointLimit { limit = -lo, bounciness = .05f }; j.angularYLimit = new SoftJointLimit { limit = y }; j.angularZLimit = new SoftJointLimit { limit = z };
            j.rotationDriveMode = RotationDriveMode.Slerp; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .02f; j.projectionAngle = 8; j.enablePreprocessing = false;
        }

        // ---- each frame ----
        public abstract void Prepare(float dt, ref Pose p, NativeArray<Lay> l);
        public virtual void Refine(float dt, NativeArray<quaternion> q, ref float3 hips) { }
        public virtual void After(float dt)
        {
            if (dead) { Falling(dt); return; }
            Spring(ref backPush, ref backVel, dt); Spring(ref headPush, ref headVel, dt); if (jolt > 0) jolt -= dt;
            if (dt > 0) for (int i = 0; i < zones.Count; i++) { var z = zones[i]; z.wasV = Vector3.Lerp(z.wasV, (z.t.position - z.was) / dt, .6f); z.was = z.t.position; }
        }
        static void Spring(ref Vector3 x, ref Vector3 v, float dt) { for (float rest = dt; rest > 0; rest -= .015f) { float step = Mathf.Min(rest, .015f); v += (-190 * x - 17 * v) * step; x += v * step; } }

        public override void Drive(Vector3 velocity, Vector3 face, Vector3 aimAt, float aim) { speed = velocity; face.y = 0; if (face.sqrMagnitude > .001f) facing = face.normalized; target = aimAt; aiming = aim; }

        protected float TurnToFace(float dt, float degreesPerSecond)
        {
            float a = Vector3.SignedAngle(transform.forward, facing, Vector3.up), s = Mathf.Clamp(a * (1 - Mathf.Exp(-11 * dt)), -degreesPerSecond * dt, degreesPerSecond * dt); transform.Rotate(0, s, 0, Space.World); return a - s;
        }

        // ---- being hit ----
        public override void Flinch(in Hit h)
        {
            var d = transform.InverseTransformDirection(h.dir); float f = Mathf.Clamp(h.force * .055f + .25f, .25f, 1.6f) * (h.type == Dmg.Blade || h.type == Dmg.Blunt ? 1.3f : 1);
            float side = Side(h.limb); backVel += new Vector3(d.z * 330, side * -d.z * 420 + d.x * 90, -d.x * 300) * f; headVel += (h.limb == Limb.Head ? new Vector3(d.z * 900, d.x * 500, -d.x * 700) : new Vector3(-d.z * 200, d.x * 200, d.x * 160)) * f;
            Mark(h);
        }
        static float Side(Limb l) { switch (l) { case Limb.ArmL: case Limb.ForearmL: return -1; case Limb.ArmR: case Limb.ForearmR: return 1; default: return 0; } }

        // a hole or a slash where it landed, in the mesh's own rest space
        void Mark(in Hit h)
        {
            if (h.type == Dmg.Frost || h.type == Dmg.Shock || h.type == Dmg.Fire) return;
            int zone = ZoneOf(h.limb, h.point); if (zone < 0) return; int b = zones[zone].bone; var t = bones[b];
            Vector3 p = Rest(b, t.InverseTransformPoint(h.point)), d = look.bind[b] * t.InverseTransformDirection(h.dir); p = look.Surface(p, d, zones[zone].part);
            bool cut = h.type == Dmg.Blade; float r = cut ? Mathf.Lerp(.09f, .17f, Mathf.Clamp01(h.amount / 80)) : h.type == Dmg.Pellet ? .020f : h.type == Dmg.Blunt ? .045f : h.type == Dmg.Blast ? .07f : Mathf.Lerp(.022f, .045f, Mathf.Clamp01(h.amount / 90));
            Vector3 along = Vector3.zero; if (cut) { along = Vector3.Cross(d, h.normal.sqrMagnitude > .1f ? look.bind[b] * t.InverseTransformDirection(h.normal) : Vector3.up); if (along.sqrMagnitude < .05f) along = Vector3.Cross(d, Vector3.up); along = (along.normalized + Vector3.up * .35f * (UnityEngine.Random.value - .5f)).normalized; }
            int i = wounds % Rows.Wounds; wounds++; Rows.Set(row, 9 + i, new Vector4(p.x, p.y, p.z, r)); Rows.Set(row, 21 + i, new Vector4(along.x, along.y, along.z, cut ? 1 : 0)); Counts();
        }
        void Counts() { var v = Rows.Get(row, 8); v.x = cuts; v.y = Mathf.Min(wounds, Rows.Wounds); Rows.Set(row, 8, v); }
        internal Vector3 Rest(int b, Vector3 inBone) { return look.joints[b] + look.bind[b] * inBone; }
        int ZoneOf(Limb l, Vector3 at)
        {
            int best = -1; float bd = 9e9f; for (int i = 0; i < zones.Count; i++) { float d = (zones[i].c.transform.TransformPoint(zones[i].c.center) - at).sqrMagnitude; if (zones[i].limb == l) d -= 1e6f; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        // ---- losing a limb ----
        public bool Lost(Limb l) { return lost.Contains(l); }
        public bool Legless => lost.Contains(Limb.ThighL) || lost.Contains(Limb.ThighR) || lost.Contains(Limb.ShinL) || lost.Contains(Limb.ShinR);
        static Limb Below(Limb l) { switch (l) { case Limb.ArmL: return Limb.ForearmL; case Limb.ArmR: return Limb.ForearmR; case Limb.ThighL: return Limb.ShinL; case Limb.ThighR: return Limb.ShinR; default: return Limb.None; } }

        public override bool Sever(Limb limb, in Hit h)
        {
            if (limb == Limb.None || limb == Limb.Chest || limb == Limb.Belly || lost.Contains(limb) || cuts >= Rows.Cuts) return false;
            int b = Rig.RootOf(limb); var j = look.joints; Vector3 from = j[b], to; float reach, wide;
            bool blade = h.type == Dmg.Blade; float along = blade ? .30f : .22f; int tipBone;
            switch (limb)
            {
                case Limb.Head: to = j[Rig.Head] + Vector3.up * .1f; tipBone = Rig.Head; reach = .5f; wide = .30f; along = .30f; break;
                case Limb.ArmL: case Limb.ArmR: tipBone = b - Rig.Arm + Rig.Fore; to = j[tipBone]; reach = 1; wide = .19f; break;
                case Limb.ForearmL: case Limb.ForearmR: tipBone = b - Rig.Fore + Rig.Hand; to = j[tipBone]; reach = .7f; wide = .17f; break;
                default: tipBone = b + 1; to = j[tipBone]; reach = 1.2f; wide = .17f; break;
            }
            Vector3 p = Vector3.Lerp(from, to, along), d = (to - from).normalized; var below = Below(limb);
            int c = cuts++; Rows.Set(row, 33 + c, new Vector4(p.x, p.y, p.z, blade ? 1 : 0)); Rows.Set(row, 39 + c, new Vector4(d.x, d.y, d.z, reach)); Rows.Set(row, 45 + c, new Vector4(wide, 0, 0, 0)); Counts();
            float r = look.Girth(p, d, wide); var local = Quaternion.Inverse(look.bind[b]); stumps.Add(Gore.Stump(bones[b], local * (p - j[b]), local * d, r, mats, blade));
            Gore.Throw(this, limb, b, tipBone, c, p, d, r, h);
            foreach (var z in zones) if (z.limb == limb || z.limb == below) { z.c.enabled = false; Body.Zones.Remove(z.c); }
            lost.Add(limb); if (below != Limb.None) lost.Add(below); OnLost(limb); return true;
        }
        protected virtual void OnLost(Limb l) { }
        public override void Hold(WeaponModel right, WeaponModel left) { }

        // ---- the fall ----
        // Nobody is thrown faster than this. A corpse meets the world and other corpses, never the living, or it would ride on their shoulders.
        const float Launch = 5, BlastLaunch = 9, Drop = 11; const int NotCorpses = 1 << Layer.Actor | 1 << Layer.Limb;
        float fallen, still, muscle, cap, sinking, floor; public bool Settled { get; private set; }
        public override void Die(in Hit h)
        {
            if (dead) return; dead = true; posing = false; fallen = still = sinking = 0; Settled = false; cap = h.type == Dmg.Blast ? BlastLaunch : Launch; floor = transform.position.y; muscle = h.limb == Limb.Head ? .35f : 1; Mark(h);
            var push = h.dir.normalized * Mathf.Clamp(h.force, 0, 160); int hit = ZoneOf(h.limb, h.point);
            for (int i = 0; i < zones.Count; i++)
            {
                var z = zones[i]; Body.Zones.Remove(z.c); z.t.gameObject.layer = Layer.Debris; if (!z.c.enabled) { continue; }
                z.rb.isKinematic = false; z.rb.excludeLayers = NotCorpses; z.rb.maxLinearVelocity = cap; z.rb.linearVelocity = Vector3.ClampMagnitude(z.wasV, cap); z.rb.angularVelocity = Vector3.zero;
                if (z.joint) { z.joint.slerpDrive = Drive(muscle); z.joint.targetRotation = Hold(z); }
            }
            foreach (var (c, _) in more) { Body.Zones.Remove(c); c.gameObject.layer = Layer.Debris; }
            if (hit >= 0 && zones[hit].c.enabled) zones[hit].rb.AddForceAtPosition(Vector3.ClampMagnitude(push * .55f, zones[hit].rb.mass * cap * 1.6f), h.point, ForceMode.Impulse);
            foreach (var z in zones) if (z.c.enabled && (z.part == Limb.Chest || z.part == Limb.Belly)) z.rb.AddForce(push * .32f + Vector3.up * push.magnitude * .05f, ForceMode.Impulse);
            CastPool.Fell(this); Fell();
        }
        protected virtual void Fell() { }
        static JointDrive Drive(float m) { return new JointDrive { positionSpring = 260 * m, positionDamper = 9 * m + .4f, maximumForce = 400 * m }; }
        static Quaternion Hold(Zone z)   // the pose it had, as the joint sees it
        {
            var j = z.joint; var x = j.axis; var f = Vector3.Cross(j.axis, j.secondaryAxis).normalized; var up = Vector3.Cross(f, x).normalized; var space = Quaternion.LookRotation(f, up); var rel = Quaternion.Inverse(j.connectedBody.transform.rotation) * z.t.rotation;
            return Quaternion.Inverse(space) * Quaternion.Inverse(rel) * space;
        }

        // bodies whose fall is acted, not simulated
        protected void Fall(in Hit h) { if (dead) return; dead = true; posing = false; Settled = false; Mark(h); foreach (var z in zones) { Body.Zones.Remove(z.c); z.c.gameObject.layer = Layer.Debris; } foreach (var (c, _) in more) { Body.Zones.Remove(c); c.gameObject.layer = Layer.Debris; } CastPool.Fell(this); acted = true; }
        bool acted; internal void Rested() { Settled = true; } internal float Turn(float dt, float speed) { return TurnToFace(dt, speed); }

        void Falling(float dt)
        {
            if (Settled || acted) return; fallen += dt;
            if (fallen < .8f) { float m = muscle * Mathf.Pow(1 - fallen / .8f, 2); foreach (var z in zones) if (z.joint && z.c.enabled) z.joint.slerpDrive = Drive(m); }
            if (sinking > 0) { Sink(dt); return; }
            // after the launch it may fall as fast as things fall, but not fly any faster sideways or up
            float v = 0; foreach (var z in zones) if (z.c.enabled)
            {
                var w = z.rb.linearVelocity; v = Mathf.Max(v, w.sqrMagnitude); if (fallen < .3f) continue; z.rb.maxLinearVelocity = Drop;
                var f = new Vector3(w.x, Mathf.Max(0, w.y), w.z); if (f.sqrMagnitude > cap * cap) { f *= cap / f.magnitude; z.rb.linearVelocity = new Vector3(f.x, w.y > 0 ? f.y : w.y, f.z); }
            }
            still = v < .012f ? still + dt : 0; if (fallen < 1 || still < .35f && fallen < 5) return;
            float g = Gap(); if (g > -.4f && g < .30f * transform.localScale.x) { if (still >= .35f || fallen > 7) Settle(); return; }
            // caught on something: first let go of the other corpses, then bring it down whatever it hangs on
            if (fallen < 6.5f) { foreach (var z in zones) { z.rb.excludeLayers = NotCorpses | 1 << Layer.Debris; if (z.c.enabled) z.rb.WakeUp(); } }
            else { foreach (var z in zones) if (!z.rb.isKinematic) z.rb.isKinematic = true; sinking = .5f; }
        }

        // how far the hips are above whatever is solid below them
        internal float Gap()
        {
            var z = zones[0]; var p = z.t.TransformPoint(z.c.center); float r = z.c.radius * transform.localScale.x;
            if (Physics.Raycast(p + Vector3.up * .25f, Vector3.down, out var h, 60, Layer.Solid, QueryTriggerInteraction.Ignore)) return h.distance - .25f - r;
            return p.y - r - floor;   // nothing there: the street it stood on
        }
        void Sink(float dt)
        {
            sinking += 9.8f * dt; float g = Gap(); if (Mathf.Abs(g) < .03f) { Settle(); return; } bones[Rig.Hips].position += Vector3.down * (g > 0 ? Mathf.Min(g, sinking * dt) : g);
        }
        void Settle() { Settled = true; foreach (var z in zones) if (!z.rb.isKinematic) z.rb.isKinematic = true; }
        // a blast can throw a body that already lies there
        public void Disturb(Vector3 impulse) { if (!dead) return; Settled = false; fallen = still = sinking = 0; muscle = 0; cap = BlastLaunch; floor = Mathf.Min(floor, transform.position.y); var v = Vector3.ClampMagnitude(impulse / 60, cap); v.y = Mathf.Min(v.y, 4); foreach (var z in zones) if (z.c.enabled) { z.rb.isKinematic = false; z.rb.maxLinearVelocity = cap; z.rb.AddForce(v * z.rb.mass, ForceMode.Impulse); } }

        // ---- looks that come from what happened ----
        public override void Tint(Dmg type, float amount)
        {
            var v = Rows.Get(row, 1); if (type == Dmg.Fire || type == Dmg.Blast) v.x = amount; else if (type == Dmg.Frost) v.y = amount; else if (type == Dmg.Shock) v.z = amount; Rows.Set(row, 1, v);
        }
        public void Fade(float gone) { var v = Rows.Get(row, 2); v.z = gone; Rows.Set(row, 2, v); }
        public override void Hidden(bool on) { Fade(on ? 1 : 0); }

        // back to a whole, standing body, ready for its next life
        public void Mend()
        {
            dead = Settled = acted = false; lost.Clear(); wounds = cuts = 0; backPush = backVel = headPush = headVel = Vector3.zero; jolt = 0; Counts(); Rows.Set(row, 1, Vector4.zero); Fade(0);
            foreach (var s in stumps) Gore.Return(s); stumps.Clear();
            for (int i = 0; i < bones.Length; i++) { bones[i].localPosition = look.offsets[i]; bones[i].localRotation = Quaternion.identity; }
            foreach (var z in zones) { z.rb.isKinematic = true; z.c.enabled = true; z.t.gameObject.layer = z.c.gameObject.layer = Layer.Limb; Body.Zones[z.c] = z.limb; z.wasV = Vector3.zero; z.was = z.t.position; }
            foreach (var (c, l) in more) { c.gameObject.layer = Layer.Limb; Body.Zones[c] = l; }
        }
        protected virtual void OnDestroy()
        {
            CastSystem.Leave(this); foreach (var (c, _) in more) if (c) Body.Zones.Remove(c); foreach (var z in zones) if (z.c) Body.Zones.Remove(z.c); if (row >= 0) Rows.Give(row); if (mats != null) foreach (var m in mats) DestroyImmediate(m);
        }
    }
}

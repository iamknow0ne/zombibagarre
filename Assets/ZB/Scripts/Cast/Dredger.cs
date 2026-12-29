using UnityEngine;

namespace ZB.Cast
{
    // What only the Dredger does. His legs walk like any heavy one's; his back, the steel arm with the great bucket and the hand with the chain
    // are posed here, from a few key poses per action, so a blow lands exactly at 45 % whatever the speed.
    //   "attack" or "slam"    the bucket comes down in front         "attack2" or "sweep"   the grapnel on its chain, all round the front, left to right
    //   "charge"              crouches, sets off at 45 %; while he moves fast the bucket drags behind and throws sparks
    //   "open"                reels with his ribs wide open, 3.4 s: for the rest after a miss or a wall
    //   "roar" or "wave"      harbour water leaps out in a ring      "summon"               beats the ground with the bucket
    // Second phase: by itself when Run.bossPhase is 2, or set `Rage`.
    public class Dredger
    {
        struct State { public Vector3 r, l, back; public float th, yaw, drop, whip, round, jaw; }   // hands in body space (metres of the model), bend/twist/lean of the back; bucket pitch: 0 points ahead, 90 up, 218 trails behind
        struct Key { public float t; public State s; public bool snap; }

        const int Rope = 8; const float Contact = .45f; static readonly Vector3 Drip = new Vector3(.70f, .76f, .80f);
        readonly FoeBody b; readonly int[] rope = new int[Rope]; readonly int[] flaps = new int[8]; readonly Vector3[] at = new Vector3[Rope + 1], was = new Vector3[Rope + 1]; float seg; bool roped;
        State cur; Key[] keys; int n; string act = ""; float time, length = 1, rate = 1, walked, speed, rage, lampDie, fxDrip, fxDrag, wave = -1, pour; bool struck; Vector3 waveAt; float clock;
        public float Rage = -1;        // 0..1 to force it, below 0 to follow the game
        public Transform lamp;         // the weak point: Limb.Chest belongs to it alone, the rest of the trunk is Limb.Belly

        public Dredger(FoeBody body)
        {
            b = body; var l = b.look; for (int i = 0; i < l.extraNames.Length; i++) { string e = l.extraNames[i]; if (e.StartsWith("rope")) rope[e[4] - '0'] = Rig.Count + i; else if (e.StartsWith("flap")) flaps[e[4] - '0'] = Rig.Count + i; else if (e == "lamp") { lamp = b.bones[Rig.Count + i]; Lamp = l.joints[Rig.Count + i]; } }
            seg = l.offsets[rope[1]].magnitude; b.skin.localBounds = new Bounds(Vector3.zero, new Vector3(5.5f, 3.4f, 5.5f));
            foreach (var z in b.zones) { if (z.limb == Limb.Chest) z.limb = Limb.Belly; if (z.limb == Limb.ForearmR) z.rb.mass = 12; if (z.limb == Limb.ArmR) z.rb.mass = 6; }
            foreach (var z in b.zones) Body.Zones[z.c] = z.limb;
            // the lamp behind the ribs, and the bucket, which is a shield
            lamp.gameObject.layer = Layer.Limb; var s = lamp.gameObject.AddComponent<SphereCollider>(); s.radius = .15f; b.more.Add((s, Limb.Chest)); Body.Zones[s] = Limb.Chest;
            var k = new GameObject("bucket") { layer = Layer.Limb }; k.transform.SetParent(b.bones[Rig.R + Rig.Hand], false); var x = k.AddComponent<BoxCollider>(); x.center = new Vector3(.47f, 0, -.03f); x.size = new Vector3(.72f, .74f, .46f); b.more.Add((x, Limb.ForearmR)); Body.Zones[x] = Limb.ForearmR;
        }
        Vector3 Lamp;   // where it sits in the modelled pose

        public void Rise()
        {
            act = ""; time = 0; rage = 0; Rage = -1; lampDie = 0; wave = -1; pour = 0; struck = roped = false; cur = Stand(0); b.height = 1.75f * b.transform.localScale.x; b.radius = .52f * b.transform.localScale.x; Paint();
        }

        // ---- poses ----
        static State S(float rx, float ry, float rz, float th, float lx, float ly, float lz, float bend, float twist, float lean, float drop, float yaw = 0, float whip = 0, float round = 0, float jaw = 0)
        { return new State { r = new Vector3(rx, ry, rz), th = th, l = new Vector3(lx, ly, lz), back = new Vector3(bend, twist, lean), drop = drop, yaw = yaw, whip = whip, round = round, jaw = jaw }; }
        static State Stand(float haul) { return Mix(S(.60f, .74f, -.16f, 222, -.60f, .74f, .26f, 24, 8, -5, .12f), S(.50f, .66f, -.52f, 210, -.58f, .82f, .02f, 40, 20, -7, .17f), haul); }
        static State Mix(State a, State c, float t)
        {
            return new State { r = Vector3.Lerp(a.r, c.r, t), l = Vector3.Lerp(a.l, c.l, t), back = Vector3.Lerp(a.back, c.back, t), th = Mathf.Lerp(a.th, c.th, t), yaw = Mathf.Lerp(a.yaw, c.yaw, t), drop = Mathf.Lerp(a.drop, c.drop, t), whip = Mathf.Lerp(a.whip, c.whip, t), round = Mathf.Lerp(a.round, c.round, t), jaw = Mathf.Lerp(a.jaw, c.jaw, t) };
        }
        void K(float t, State s, bool snap = false) { keys[n++] = new Key { t = t, s = s, snap = snap }; }

        public float Act(string a, float speedUp)
        {
            if (keys == null) keys = new Key[10]; cur.th = Mathf.Repeat(cur.th - 38, 360) + 38; n = 0; K(0, cur); var end = Stand(0);
            switch (a)
            {
                case "attack2": case "sweep": case "hook":
                    act = "sweep"; length = 2.4f; cur.round = keys[0].s.round = -120;
                    K(.24f, S(.62f, .80f, .10f, 232, -.52f, 1.12f, -.52f, 14, -46, -10, .16f, 0, 1, -165)); K(.32f, S(.64f, .80f, .14f, 234, -.56f, 1.18f, -.56f, 12, -52, -12, .18f, 0, 1, -175)); K(Contact, S(.52f, .78f, -.30f, 226, -.18f, .98f, .84f, 30, 16, 2, .22f, 0, 1, 0), true); K(.58f, S(.48f, .78f, -.40f, 222, .40f, 1.00f, .60f, 26, 46, 9, .20f, 0, 1, 120)); K(.72f, S(.50f, .76f, -.34f, 222, .30f, .96f, .50f, 24, 38, 6, .16f, 0, .2f, 150)); end.round = 150; break;
                case "charge":
                    act = "charge"; length = 2; K(.30f, S(.58f, .80f, -.46f, 200, -.56f, .66f, -.18f, 52, 26, -8, .34f, 0, 0, 0, 10)); K(.38f, S(.58f, .78f, -.50f, 200, -.56f, .62f, -.24f, 56, 28, -8, .38f, 0, 0, 0, 12)); K(Contact, Stand(1), true); K(1, Stand(1)); break;
                case "roar": case "wave": case "spit":
                    act = "wave"; length = 3; K(.18f, S(.50f, .62f, .55f, 300, -.62f, .80f, .30f, 46, 0, 0, .26f)); K(.34f, S(.60f, .74f, .72f, 344, -.60f, .90f, .36f, 34, -8, 0, .24f, 0, 0, 0, 4)); K(Contact, S(.92f, 1.62f, .30f, 392, -.98f, 1.56f, .16f, -20, 0, 0, .06f, 42, 0, 0, 34), true); K(.56f, S(.96f, 1.68f, .16f, 400, -1.00f, 1.62f, .08f, -24, 4, 0, .05f, 50, 0, 0, 36)); K(.78f, S(.94f, 1.62f, .20f, 396, -.98f, 1.56f, .10f, -20, -4, 0, .06f, 46, 0, 0, 32)); break;
                case "summon":
                    act = "summon"; length = 2.6f; K(.12f, S(.52f, 1.42f, .52f, 262, -.60f, 1.30f, .30f, 4, -6, 0, .06f)); K(.22f, S(.50f, .84f, .56f, 266, -.60f, 1.50f, .34f, 26, 4, 0, .16f), true); K(.35f, S(.52f, 1.56f, .50f, 262, -.62f, 1.60f, .30f, -4, -8, 0, .05f, 0, 0, 0, 14)); K(Contact, S(.48f, .80f, .60f, 268, -.62f, 1.70f, .34f, 34, 6, 0, .22f, 0, 0, 0, 24), true); K(.60f, S(.50f, 1.36f, .54f, 264, -.62f, 1.60f, .30f, 4, -4, 0, .08f, 0, 0, 0, 10)); K(.70f, S(.48f, .82f, .58f, 268, -.62f, 1.50f, .30f, 28, 4, 0, .18f, 0, 0, 0, 16), true); break;
                case "open": case "stagger":   // reeling, the ribs wide open: the moment to aim for the lamp
                    act = "open"; length = 3.4f; K(.10f, S(.86f, .84f, -.10f, 236, -.90f, .96f, .02f, -16, -12, 7, .16f, 20, 0, 0, 22)); K(.40f, S(.84f, .78f, -.16f, 232, -.86f, .90f, -.02f, -10, 8, -6, .20f, 16, 0, 0, 18)); K(.70f, S(.82f, .80f, -.12f, 234, -.88f, .92f, .02f, -13, -7, 6, .19f, 16, 0, 0, 20)); break;
                default:
                    act = "slam"; length = 2.3f; K(.24f, S(.40f, 1.78f, -.26f, 152, -.66f, 1.05f, .40f, -12, 16, 6, .04f)); K(.35f, S(.36f, 1.92f, -.16f, 134, -.70f, 1.10f, .42f, -20, 18, 7, .02f, 0, 0, 0, 16)); K(Contact, S(.16f, .40f, 1.06f, -6, -.66f, .92f, -.10f, 60, -12, 0, .28f, -6, 0, 0, 26), true); K(.50f, S(.16f, .46f, 1.04f, -2, -.66f, .92f, -.06f, 57, -12, 0, .27f, -6, 0, 0, 24)); K(.70f, S(.18f, .40f, 1.02f, -8, -.64f, .88f, .0f, 56, -10, 0, .27f, -6, 0, 0, 10)); K(.84f, S(.46f, .86f, .50f, -84, -.62f, .80f, .12f, 38, 0, -2, .20f)); end.th -= 360; break;
            }
            K(1.0001f, act == "charge" ? Stand(1) : end); time = 0; rate = Mathf.Max(.05f, speedUp); struck = false; return length / rate;
        }
        public bool Busy => act != ""; public float Hit => act == "" ? .4f : length * Contact / rate;

        State Eval(float t)
        {
            int i = 1; while (i < n - 1 && t > keys[i].t) i++; var a = keys[i - 1]; var c = keys[i]; float u = Mathf.Clamp01((t - a.t) / Mathf.Max(1e-4f, c.t - a.t)); u = c.snap ? u * u * (.35f + .65f * u) : Mathf.SmoothStep(0, 1, u); return Mix(a.s, c.s, u);
        }

        // before the pose job: the back, the hips, the head
        public void Prepare(float dt, float v, ref Pose p)
        {
            speed = v; float haul = Mathf.Clamp01((v - 1.0f) / 1.2f);
            if (act != "") { time += dt * rate / length; if (time >= 1) { act = ""; cur.th = Mathf.Repeat(cur.th - 38, 360) + 38; cur.whip = 0; } else cur = Eval(time); }
            if (act == "") { var want = Stand(haul); want.round = cur.round; cur = Mix(cur, want, 1 - Mathf.Exp(-6 * dt)); }
            float w = act == "" ? 1 : .25f; walked += dt * (1.2f + v * 2.2f); float roll = Mathf.Sin(walked * 1.6f) * w;
            p.spine = cur.back + new Vector3(2.2f * Mathf.Sin(clock * 1.5f), 3 * roll * Mathf.Min(1, v), 4 * roll * Mathf.Min(1, v)) + (Vector3)p.spine * .08f; p.neck = new Vector3(-cur.back.x * .62f, -cur.back.y * .45f, -cur.back.z * .5f); p.side = new Vector3(4, 4, 0); p.drop = cur.drop * .8f; p.jaw = 14 + 4 * Mathf.Sin(clock * 1.5f) + cur.jaw + rage * 6; p.sway *= .4f; p.twitch *= .4f;
        }

        // after it: arms, chain, bucket line, water
        static Quaternion Aim(Vector3 dir, Vector3 z, float s) { var x = dir * s; z = Vector3.ProjectOnPlane(z, x); if (z.sqrMagnitude < 1e-6f) z = Vector3.ProjectOnPlane(Vector3.forward + Vector3.up * .1f, x); z.Normalize(); return Quaternion.LookRotation(z, Vector3.Cross(z, x)); }
        void Arm(int o, float s, Vector3 goal, Vector3 pole, Vector3 fwd)
        {
            var B = b.bones; float k = b.transform.localScale.x, la = b.look.offsets[o + Rig.Fore].magnitude * k, lb = b.look.offsets[o + Rig.Hand].magnitude * k; Vector3 a = B[o + Rig.Arm].position, d = goal - a; float D = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + .02f, (la + lb) * .998f); d.Normalize();
            float x = (la * la - lb * lb + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); pole = Vector3.ProjectOnPlane(pole, d).normalized; Vector3 e = a + d * x + pole * y, h = a + d * D; var clav = B[o + Rig.Clav].rotation; var axis = new Vector3(s, 0, 0); var plain = Quaternion.FromToRotation(clav * axis, e - a) * clav;
            var q = Aim((e - a).normalized, -pole + fwd * .15f, s); B[o + Rig.Arm].rotation = q; B[o + Rig.ArmT].rotation = Quaternion.Slerp(plain, q, .5f); q = Aim((h - e).normalized, -pole + fwd * .15f, s); B[o + Rig.Fore].rotation = q; B[o + Rig.ForeT].localRotation = Quaternion.identity; if (s < 0) B[o + Rig.Hand].localRotation = Quaternion.identity;
        }

        public void After(float dt)
        {
            clock += dt; var T = b.transform; float k = T.localScale.x; bool play = Application.isPlaying;
            float want = b.dead ? rage : Rage >= 0 ? Rage : Run.boss == b && Run.bossPhase > 1 ? 1 : 0; rage = Mathf.MoveTowards(rage, want, dt * .8f); if (b.dead) lampDie = Mathf.Min(1, lampDie + dt * .7f);
            for (int i = 0; i < flaps.Length; i++) b.bones[flaps[i]].localRotation = Quaternion.Euler(rage * (-16 - 5 * Mathf.Sin(clock * 5 + i * .8f)) + 1.5f * Mathf.Sin(clock * 1.5f + i), 0, 0);
            Paint(); if (b.dead) { if (!b.Settled) Chain(dt, k); return; }
            // the steel arm: the bucket never goes under the street
            var turn = T.rotation; var r = cur.r; r.y *= .88f; bool drag = act == "" || act == "charge"; if (drag) r += new Vector3(.012f, .020f, .015f) * (Mathf.PerlinNoise(clock * (4 + speed * 9), 3.1f) - .5f) * 2 * Mathf.Min(1.5f, speed);
            var pitch = turn * Quaternion.Euler(0, cur.yaw, 0); float th = cur.th * Mathf.Deg2Rad; Vector3 d = pitch * new Vector3(0, Mathf.Sin(th), Mathf.Cos(th)), m = pitch * new Vector3(0, Mathf.Cos(th), -Mathf.Sin(th)); var goal = T.TransformPoint(r);
            Vector3 lip = d * .84f + m * .28f, heel = d * .62f - m * .30f, near = d * .20f - m * .20f; float low = Mathf.Min(lip.y, Mathf.Min(heel.y, near.y)) * k + goal.y - T.position.y; if (low < .02f) goal.y += .02f - low;
            Arm(Rig.R, 1, goal, turn * new Vector3(.55f, .45f, -.70f), turn * Vector3.forward); var H = b.bones[Rig.R + Rig.Hand]; H.rotation = Aim(d, m, 1); lip = H.position + lip * k;
            Arm(Rig.L, -1, T.TransformPoint(new Vector3(cur.l.x, cur.l.y * .88f, cur.l.z) + new Vector3(0, .02f * Mathf.Sin(clock * 1.5f + 1), 0)), turn * new Vector3(-.50f, -.25f, -.80f), turn * Vector3.forward); Chain(dt, k);
            if (play) Effects(dt, k, lip, drag);
        }

        // eight links on a string; in the sweep they are thrown outwards
        void Chain(float dt, float k)
        {
            float L = seg * k, floor = b.transform.position.y + .07f * k; var hand = b.bones[rope[0]].position; dt = Mathf.Min(dt, 1 / 30f); if (!roped || (at[0] - hand).sqrMagnitude > 9) { for (int i = 0; i <= Rope; i++) { var q = hand + Vector3.down * L * i; if (q.y < floor) q = new Vector3(hand.x, floor, hand.z) - b.transform.forward * (floor - q.y); at[i] = was[i] = q; } roped = true; }
            at[0] = hand; float whip = b.dead ? 0 : cur.whip; for (int i = 1; i <= Rope; i++) { var v = Vector3.ClampMagnitude((at[i] - was[i]) * Mathf.Exp(-1.8f * dt), 16 * dt); was[i] = at[i]; if (at[i].y < floor + .02f) { v.x *= .82f; v.z *= .82f; } at[i] += v + Vector3.down * 9.8f * dt * dt; }
            if (whip > .01f) for (int i = 1; i <= Rope; i++) { float a = (cur.round - i * 3.5f * (time < Contact ? 1.6f : 1)) * Mathf.Deg2Rad; var o = b.transform.rotation * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var q = hand + o * L * i; q.y = Mathf.Lerp(hand.y, floor + .32f * k, Mathf.Min(1, i / 5f)); at[i] = Vector3.Lerp(at[i], q, whip * whip * .85f); }
            for (int it = 0; it < 10; it++) { at[0] = hand; for (int i = 1; i <= Rope; i++) { var v = at[i] - at[i - 1]; float g = v.magnitude; if (g < 1e-5f) continue; v *= (g - L) / g; if (i == 1) at[i] -= v; else { at[i - 1] += v * .5f; at[i] -= v * .5f; } if (at[i].y < floor) at[i].y = floor; } }
            var up = b.bones[rope[0]].parent; for (int i = 0; i < Rope; i++) { var t = b.bones[rope[i]]; var v = at[i + 1] - t.position; if (v.sqrMagnitude < 1e-7f) continue; var basis = i == 0 ? up.rotation : b.bones[rope[i - 1]].rotation; t.rotation = Quaternion.FromToRotation(basis * Vector3.down, v) * basis; }
        }

        // ---- lamp, wet, fury: numbers for the shader ----
        int tick; void Paint()
        {
            if (tick++ % 2 == 1 && !b.dead) return; int row = b.row; float gutter = .75f + .25f * Mathf.PerlinNoise(clock * 7, 1) - (Mathf.PerlinNoise(clock * 2.3f, 9) > .72f ? .35f : 0); float on = (1 - lampDie) * Mathf.Lerp(gutter, .9f + .3f * Mathf.Sin(clock * 11), rage);
            var v = Rows.Get(row, 2); v.x = Mathf.Lerp(.55f, 1.5f, rage); v.y = 1 + (b.dead ? .5f : 1) * .85f; v.w = .7f; Rows.Set(row, 2, v); v = Rows.Get(row, 7); v.w = on * Mathf.Lerp(1.2f, 3, rage); Rows.Set(row, 7, v); v = Rows.Get(row, 1); v.w = (1 - lampDie) * Mathf.Lerp(.02f, 1.6f, rage); Rows.Set(row, 1, v);
            Rows.Set(row, 51, Vector4.Lerp(new Vector4(1, .27f, .03f, 1), new Vector4(1, .13f, .015f, 1), rage)); Rows.Set(row, 52, new Vector4(Lamp.x, Lamp.y, Lamp.z, on * Mathf.Lerp(1, 2.4f, rage)));
        }

        // ---- water and sparks ----
        static float R(float a, float c) { return Random.Range(a, c); }
        static void Drop(Vector3 p, Vector3 v, float size, float life, float a = .8f) { FxDust.Emit(Puff.Water, p, v, size, life, new Color(Drip.x, Drip.y, Drip.z, a)); }
        void Effects(float dt, float k, Vector3 lip, bool drag)
        {
            if (!b.skin.isVisible) return; var T = b.transform; var H = b.bones[Rig.R + Rig.Hand]; Vector3 side = H.up;
            for (fxDrip += dt * Mathf.Lerp(34, 60, rage); fxDrip > 1; fxDrip--)
            {   // from the bucket, the small ones, the brim, the sleeves
                int w = Random.Range(0, 5); Vector3 p = w < 2 ? Vector3.Lerp(H.position, lip, R(0, 1)) + side * R(-.36f, .36f) * k : w == 2 ? b.bones[flaps[Random.Range(0, 8)]].position + Random.insideUnitSphere * .1f * k : w == 3 ? b.head.position + T.rotation * new Vector3(R(-.2f, .2f), .05f, R(-.2f, .2f)) * k : b.handL.position + Random.insideUnitSphere * .1f * k; Drop(p, new Vector3(R(-.2f, .2f), -.6f, R(-.2f, .2f)), R(.008f, .018f), R(.4f, .8f));
            }
            if (H.position.y - T.position.y > 1.25f * k) pour = 1; else pour = Mathf.Max(0, pour - dt * 1.4f);   // lifted, the bucket empties
            if (pour > 0) for (int i = 0; i < 3; i++) Drop(lip + side * R(-.36f, .36f) * k, new Vector3(R(-.5f, .5f), R(-1.5f, 0), R(-.5f, .5f)), R(.012f, .028f), R(.5f, 1), .8f * pour);
            float v = speed * k; if (drag && v > .5f) for (fxDrag += dt * Mathf.Min(40, v * 7); fxDrag > 1; fxDrag--)
            {   // teeth on stone
                var p = lip + side * R(-.36f, .36f) * k; p.y = T.position.y + .04f; if (v > 2.2f) Fx.Sparks(p, (-T.forward + Vector3.up * .5f).normalized, 4); else if (Random.value < .25f) Fx.Sparks(p, (-T.forward + Vector3.up).normalized, 2); Drop(p, -T.forward * R(.5f, 2) + Vector3.up * R(.6f, 2), R(.008f, .016f), .5f);
            }
            if (act != "" && !struck && time >= Contact)
            {
                struck = true; if (act == "slam" || act == "summon") Fx.Surface(new Vector3(lip.x, T.position.y + .05f, lip.z), Vector3.up, Vector3.down, Surf.Water, 3); if (act == "wave") { wave = 0; waveAt = T.position; }
            }
            if (act == "sweep" && cur.whip > .5f && time > .36f && Random.value < .5f) { var p = at[Rope]; p.y = T.position.y + .05f; Fx.Sparks(p, Vector3.up, 3); }
            if (wave >= 0)
            {   // a wall of water running outwards
                wave += dt; float far = 1.2f + 11 * wave; for (int i = 0; i < 16; i++) { float a = R(0, 6.283f); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var p = waveAt + o * far; Drop(p, o * R(4, 8) + Vector3.up * R(1, 4.2f), R(.014f, .034f), R(.4f, .8f)); if (i % 3 == 0) FxDust.Emit(Puff.Frost, p + Vector3.up * .2f, o * 4 + Vector3.up, R(.5f, .9f), R(.4f, .8f), new Color(.70f, .76f, .80f, .22f)); }
                if (wave > .75f) wave = -1;
            }
        }
    }
}

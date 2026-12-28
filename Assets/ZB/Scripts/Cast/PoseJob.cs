using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.Jobs;

namespace ZB.Cast
{
    public struct Lay { public int clip, mask; public float time, weight; }   // weight: how far this one covers those below it

    public struct Foot { public float3 planted, err; public int on; }

    // What the main thread tells the pose job about one body this frame.
    public struct Pose
    {
        public int alive, layers; public float legs, sole, hipOff, dt, scale;
        public float3 root; public quaternion turn;
        public float3 spine, side;              // posture: bend forward, lean sideways, twist, in degrees, spread over the back | shoulders L, R, and arm droop
        public float3 neck;                     // posture of the head
        public float3 hitBack, hitHead;         // shoves from being hit, degrees
        public float3 look; public float lookW; // where to look, seen from the body; how much
        public float jaw, claw, limp, time, twitch, drop, lockFeet, sway;
        public uint seed;
    }

    public static class Mask { public const int All = 0, Upper = 1, Legs = 2, Arms = 3, ArmR = 4, ArmL = 5, NoHead = 6, Count = 7; }

    [BurstCompile(FloatMode = FloatMode.Fast)]
    public struct PoseJob : IJobParallelFor
    {
        public const int MaxLayers = 9, N = Rig.Count;
        [ReadOnly] public NativeArray<Clip> clips; [ReadOnly] public NativeArray<quaternion> clipRot; [ReadOnly] public NativeArray<float4> clipHips;
        [ReadOnly] public NativeArray<int> parent; [ReadOnly] public NativeArray<float> masks;
        [ReadOnly] public NativeArray<Pose> poses; [ReadOnly] public NativeArray<Lay> lays; [ReadOnly, NativeDisableParallelForRestriction] public NativeArray<float3> offsets;
        [NativeDisableParallelForRestriction] public NativeArray<quaternion> local; [NativeDisableParallelForRestriction] public NativeArray<Foot> feet;
        [NativeDisableParallelForRestriction] public NativeArray<float3> hips;

        public void Execute(int b)
        {
            var p = poses[b]; if (p.alive == 0) return;
            var q = new NativeArray<quaternion>(N, Allocator.Temp, NativeArrayOptions.UninitializedMemory); float4 h = default;
            for (int l = 0; l < p.layers; l++) Blend(lays[b * MaxLayers + l], l == 0, q, ref h);
            Posture(p, q);
            var G = new NativeArray<quaternion>(N, Allocator.Temp, NativeArrayOptions.UninitializedMemory); var P = new NativeArray<float3>(N, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            float3 hip = new float3(h.x, h.y, h.z) * p.legs + new float3(0, p.sole + p.hipOff - p.drop, 0);
            Forward(b, q, hip, G, P); if (p.lookW > .01f) { Look(p, q, G); Forward(b, q, hip, G, P); }
            Feet(b, p, (int)(h.w + .5f), q, G, P); Twist(q);
            for (int i = 0; i < N; i++) local[b * N + i] = q[i]; hips[b] = hip;
        }

        void Blend(Lay l, bool first, NativeArray<quaternion> q, ref float4 h)
        {
            var c = clips[l.clip]; float f = l.time * 30; int i0, i1;
            if (c.loop == 1) { f = f % c.frames; if (f < 0) f += c.frames; i0 = (int)f; i1 = (i0 + 1) % c.frames; } else { f = math.clamp(f, 0, c.frames - 1.001f); i0 = (int)f; i1 = i0 + 1; }
            float t = f - (int)f; int a = (c.start + i0) * N, d = (c.start + i1) * N, m = l.mask * N; float4 A = clipHips[c.start + i0], B = clipHips[c.start + i1];
            var hh = new float4(math.lerp(A.xyz, B.xyz, t), A.w); float w0 = first ? 1 : l.weight * masks[m];
            h = new float4(math.lerp(h.xyz, hh.xyz, w0), w0 > .5f ? hh.w : h.w);
            for (int i = 0; i < N; i++)
            {
                float w = first ? 1 : l.weight * masks[m + i]; if (w < .001f) continue;
                var s = math.nlerp(clipRot[a + i], clipRot[d + i], t); q[i] = w > .999f ? s : math.nlerp(q[i], s, w);
            }
        }

        static quaternion Deg(float x, float y, float z) { return quaternion.EulerZXY(math.radians(new float3(x, y, z))); }
        static float Wave(float t, float s) { return noise.snoise(new float2(t, s * 17.3f)); }

        // The person's own way of carrying themselves, laid over whatever is playing.
        void Posture(in Pose p, NativeArray<quaternion> q)
        {
            float s = p.seed % 1000, t = p.time; float3 sp = p.spine + p.hitBack; sp.z += p.sway * Wave(t * .45f, s + 1); sp.x += p.sway * .5f * Wave(t * .37f, s + 2);
            // a sudden jerk now and then: silence most of the time, then a quick spasm
            float j = math.pow(math.saturate(Wave(t * .8f, s + 3) * 1.4f - .35f), 2) * p.twitch; float jx = Wave(t * 13, s + 4) * j, jy = Wave(t * 11, s + 5) * j, jz = Wave(t * 15, s + 6) * j;
            for (int i = Rig.Spine; i <= Rig.Upper; i++) q[i] = math.mul(q[i], Deg(sp.x / 3 + jx * 5, sp.y / 3 + jy * 5, sp.z / 3 + jz * 4));
            float3 n = p.neck + p.hitHead; n.x += p.sway * 1.2f * Wave(t * .5f, s + 7); n.z += p.sway * 1.6f * Wave(t * .41f, s + 8);
            q[Rig.Neck] = math.mul(q[Rig.Neck], Deg(n.x * .5f + jz * 10, n.y * .5f + jx * 14, n.z * .5f + jy * 12)); q[Rig.Head] = math.mul(q[Rig.Head], Deg(n.x * .5f + jy * 12, n.y * .5f + jz * 16, n.z * .5f + jx * 14));
            q[Rig.Jaw] = Deg(p.jaw * (1 + .25f * Wave(t * 1.3f, s + 9)) + math.abs(jx) * 8, 0, jy * 6);
            for (int k = 0; k < 2; k++)
            {
                int o = k == 0 ? Rig.L : Rig.R; float sg = k == 0 ? -1 : 1, up = k == 0 ? p.side.x : p.side.y;
                q[o + Rig.Clav] = math.mul(q[o + Rig.Clav], Deg(0, jy * 6 * sg, (up + jx * 7) * sg));
                if (p.side.z > .01f)   // let the arms hang: T-pose arm turned down, elbow a little bent
                { q[o + Rig.Arm] = math.nlerp(q[o + Rig.Arm], math.mul(Deg(0, 0, -72 * sg), Deg(0, -20 * sg, 0)), p.side.z); q[o + Rig.Fore] = math.nlerp(q[o + Rig.Fore], Deg(0, -24 * sg, 0), p.side.z); }
                if (p.claw > .01f) for (int f = 1; f < 5; f++) for (int i = 0; i < 3; i++)
                { float c = (i == 0 ? 12 : i == 1 ? 46 : 30) * (1 + .35f * Wave(t * .3f + f, s + 10 + k)) + j * 20; q[o + Rig.Fingers + f * 3 + i] = math.nlerp(q[o + Rig.Fingers + f * 3 + i], Deg(0, i == 0 ? (f - 2.4f) * -5 * sg : 0, -c * sg), p.claw); }
            }
        }

        void Forward(int b, NativeArray<quaternion> q, float3 hip, NativeArray<quaternion> G, NativeArray<float3> P)
        {
            int o = b * N; G[0] = q[0]; P[0] = hip;
            for (int i = 1; i < N; i++) { int r = parent[i]; G[i] = math.mul(G[r], q[i]); P[i] = P[r] + math.mul(G[r], offsets[o + i]); }
        }

        static void Look(in Pose p, NativeArray<quaternion> q, NativeArray<quaternion> G)
        {
            var d = math.normalizesafe(p.look, new float3(0, 0, 1)); float yaw = math.clamp(math.degrees(math.atan2(d.x, d.z)), -75, 75), pitch = math.clamp(-math.degrees(math.asin(math.clamp(d.y, -1, 1))), -40, 45);
            var want = Deg(pitch, yaw, 0); var g = math.nlerp(G[Rig.Head], want, .75f * p.lookW); var ng = math.nlerp(G[Rig.Neck], want, .4f * p.lookW);
            q[Rig.Neck] = math.mul(math.conjugate(G[Rig.Upper]), ng); q[Rig.Head] = math.mul(math.conjugate(ng), g);
        }

        // Feet that are down stay where they came down; the knee takes up the difference.
        void Feet(int b, in Pose p, int down, NativeArray<quaternion> q, NativeArray<quaternion> G, NativeArray<float3> P)
        {
            for (int k = 0; k < 2; k++)
            {
                int th = k == 0 ? Rig.ThighL : Rig.ThighR, sh = th + 1, fo = th + 2; var f = feet[b * 2 + k]; float3 a = P[fo];
                float3 w = p.root + math.mul(p.turn, a * p.scale); bool plant = (down & (k + 1)) != 0 && p.lockFeet > .5f;
                if (plant && f.on == 0) { f.on = 1; f.planted = w + f.err; }
                if (f.on == 1) { float3 e = f.planted - w; e.y = 0; if (!plant || math.length(e) > .30f * p.legs * p.scale) f.on = 0; else f.err = e; }
                if (f.on == 0) f.err *= math.exp(-14 * p.dt);
                feet[b * 2 + k] = f;
                float3 goal = a + math.mul(math.conjugate(p.turn), f.err) / p.scale; if (p.lockFeet > .01f && goal.y < p.sole) goal.y = math.lerp(goal.y, p.sole, p.lockFeet);
                if (math.lengthsq(goal - a) < 1e-7f) continue;
                Reach(P[th], P[sh], P[fo], goal, G[th], G[sh], out var gt, out var gs);
                var keep = G[fo]; q[th] = math.mul(math.conjugate(G[Rig.Hips]), gt); q[sh] = math.mul(math.conjugate(gt), gs); q[fo] = math.mul(math.conjugate(gs), keep);
                G[th] = gt; G[sh] = gs;
            }
        }

        // two-bone reach: turns the upper and lower bone so the end lands on the goal, keeping the bend's plane
        public static void Reach(float3 a, float3 b, float3 c, float3 goal, quaternion ga, quaternion gb, out quaternion oa, out quaternion ob)
        {
            float la = math.length(b - a), lb = math.length(c - b); float3 d = goal - a; float D = math.clamp(math.length(d), math.abs(la - lb) + .01f, (la + lb) * .999f); d = math.normalizesafe(d, new float3(0, -1, 0));
            float3 pole = b - a; pole -= d * math.dot(pole, d); if (math.lengthsq(pole) < 1e-6f) pole = math.mul(ga, new float3(0, 0, 1)); pole = math.normalizesafe(pole - d * math.dot(pole, d), new float3(0, 0, 1));
            float x = (la * la - lb * lb + D * D) / (2 * D), y = math.sqrt(math.max(0, la * la - x * x)); float3 nb = a + d * x + pole * y, nc = a + d * D;
            oa = math.mul(Turn(b - a, nb - a), ga); ob = math.mul(Turn(c - b, nc - nb), gb);
        }

        public static quaternion Turn(float3 from, float3 to)
        {
            from = math.normalizesafe(from); to = math.normalizesafe(to); float d = math.dot(from, to); if (d < -.9999f) return quaternion.AxisAngle(math.normalizesafe(math.cross(from, new float3(.3f, .7f, .1f))), math.PI);
            return math.normalize(new quaternion(new float4(math.cross(from, to), 1 + d)));
        }

        // rolls of the arm shared out along its length, so shoulders and wrists do not wring like a towel
        public static void Twist(NativeArray<quaternion> q)
        {
            for (int k = 0; k < 2; k++) { int o = k == 0 ? Rig.L : Rig.R; Roll(q[o + Rig.Arm], .4f, out var a); q[o + Rig.ArmT] = a; q[o + Rig.ForeT] = Only(q[o + Rig.Hand], .62f); }
        }
        static void Roll(quaternion r, float keep, out quaternion o) { var tw = math.normalizesafe(new quaternion(r.value.x, 0, 0, r.value.w)); var sw = math.mul(r, math.conjugate(tw)); o = math.mul(sw, math.slerp(quaternion.identity, tw, keep)); }
        static quaternion Only(quaternion r, float k) { var tw = math.normalizesafe(new quaternion(r.value.x, 0, 0, r.value.w)); if (tw.value.w < 0) tw.value = -tw.value; return math.slerp(quaternion.identity, tw, k); }
    }

    [BurstCompile]
    public struct WriteJob : IJobParallelForTransform
    {
        [ReadOnly] public NativeArray<quaternion> local; [ReadOnly] public NativeArray<float3> hips; [ReadOnly] public NativeArray<Pose> poses; [ReadOnly] public NativeArray<int> parent;
        public void Execute(int i, TransformAccess t)
        {
            int b = i / Rig.Count, k = i - b * Rig.Count; if (poses[b].alive == 0 || !t.isValid) return;
            if (k == 0) t.SetLocalPositionAndRotation(hips[b], local[i]); else t.localRotation = local[i];
        }
    }
}

using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;
using UnityEngine.Profiling;

namespace ZB.Cast
{
    // Poses every body once per frame, all together, on worker threads. Runs after the game has moved them.
    [DefaultExecutionOrder(5000)]
    public class CastSystem : MonoBehaviour
    {
        public const int Max = 160;
        static CastSystem me;
        static readonly Person[] who = new Person[Max]; static int top;           // slots in use are below top
        static NativeArray<Pose> poses; static NativeArray<Lay> lays; static NativeArray<quaternion> local; static NativeArray<float3> hips, offsets; static NativeArray<Foot> feet;
        static NativeArray<int> parent; static NativeArray<float> masks; static TransformAccessArray bones; static bool ready;
        public static float devWet = -1;                                            // CastDev can pretend it rains
        static int frame; public static float now;                                                    // our own clock, so film strips can step it

        public static void Ready()
        {
            if (ready) return; ready = true; Wardrobe.Ready(); Motions.Load();
            const int N = Rig.Count; poses = new NativeArray<Pose>(Max, Allocator.Persistent); lays = new NativeArray<Lay>(Max * PoseJob.MaxLayers, Allocator.Persistent); local = new NativeArray<quaternion>(Max * N, Allocator.Persistent);
            hips = new NativeArray<float3>(Max, Allocator.Persistent); offsets = new NativeArray<float3>(Max * N, Allocator.Persistent); feet = new NativeArray<Foot>(Max * 2, Allocator.Persistent);
            parent = new NativeArray<int>(Rig.Parent, Allocator.Persistent); masks = Masks(); bones = new TransformAccessArray(new Transform[Max * N], 6); top = 0; for (int i = 0; i < Max; i++) who[i] = null;
            Physics.IgnoreLayerCollision(Layer.Limb, Layer.Limb, true); Physics.IgnoreLayerCollision(Layer.Limb, Layer.Actor, true); Physics.IgnoreLayerCollision(Layer.Debris, Layer.Limb, true); Physics.IgnoreLayerCollision(Layer.Debris, Layer.Actor, true);
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Free;
#endif
            if (Application.isPlaying && !me) { me = new GameObject("cast").AddComponent<CastSystem>(); DontDestroyOnLoad(me.gameObject); }
        }

        static NativeArray<float> Masks()
        {
            const int N = Rig.Count; var m = new NativeArray<float>(Mask.Count * N, Allocator.Persistent);
            for (int i = 0; i < N; i++)
            {
                bool leg = i == Rig.Hips || i >= Rig.ThighL, left = i >= Rig.L && i < Rig.R, right = i >= Rig.R && i < Rig.ThighL; float back = i == Rig.Spine ? .5f : 1;
                m[Mask.All * N + i] = 1; m[Mask.Upper * N + i] = leg ? 0 : back; m[Mask.Legs * N + i] = leg ? 1 : 0; m[Mask.Arms * N + i] = left || right ? 1 : 0; m[Mask.ArmL * N + i] = left ? 1 : 0; m[Mask.ArmR * N + i] = right ? 1 : 0;
                m[Mask.NoHead * N + i] = i >= Rig.Neck && i <= Rig.EyeR ? .25f : 1;
            }
            return m;
        }

        public static void Free()
        {
            if (!ready) return; ready = false; poses.Dispose(); lays.Dispose(); local.Dispose(); hips.Dispose(); offsets.Dispose(); feet.Dispose(); parent.Dispose(); masks.Dispose(); bones.Dispose(); Motions.Unload();
        }
        void OnDestroy() { if (me == this) { me = null; Free(); } }

        // ---- joining and leaving ----
        public static int Join(Person p)
        {
            Ready(); int s = 0; while (s < Max && who[s]) s++; if (s == Max) { Debug.LogWarning("cast: too many bodies"); return -1; }
            who[s] = p; top = Mathf.Max(top, s + 1); for (int i = 0; i < Rig.Count; i++) { bones[s * Rig.Count + i] = p.bones[i]; offsets[s * Rig.Count + i] = p.look.offsets[i]; local[s * Rig.Count + i] = quaternion.identity; }
            feet[s * 2] = feet[s * 2 + 1] = default; poses[s] = default; return s;
        }
        public static void Leave(Person p)
        {
            if (!ready || p.slot < 0 || who[p.slot] != p) return; int s = p.slot; who[s] = null; poses[s] = default; for (int i = 0; i < Rig.Count; i++) bones[s * Rig.Count + i] = null;
            while (top > 0 && !who[top - 1]) top--; p.slot = -1;
        }
        public static bool Planted(int s, int foot) { return s >= 0 && feet[s * 2 + foot].on != 0; }   // 0 left, 1 right
        public static void ForgetFeet(int s) { if (s < 0) return; feet[s * 2] = feet[s * 2 + 1] = default; }

        void LateUpdate() { using var part_ = GameDev.Within("castsystem late"); if (me == this && Time.deltaTime > 0) Step(Time.deltaTime); }

        public static void Step(float dt)
        {
            frame++;
            if (!ready) return; now += dt; Profiler.BeginSample("Cast");
            Wardrobe.Rain(devWet >= 0 ? devWet : Town.I ? Town.I.wet : 0);
            for (int s = 0; s < top; s++)
            {
                var p = who[s]; if (!p) continue; var pose = default(Pose);
                bool off = Application.isPlaying && !p.skin.isVisible; float step = off ? dt * 3 : dt;   // out of sight: a third of the work
                if (p.posing && !(off && (frame + s) % 3 != 0)) { pose.alive = 1; pose.dt = step; pose.legs = p.look.legs; pose.sole = p.look.sole; pose.hipOff = -p.look.offsets[Rig.ThighL].y; pose.scale = p.transform.localScale.x; pose.time = now; pose.lockFeet = 1; p.Prepare(step, ref pose, lays.GetSubArray(s * PoseJob.MaxLayers, PoseJob.MaxLayers)); pose.root = p.transform.position; pose.turn = p.transform.rotation; }
                poses[s] = pose;
            }
            new PoseJob { clips = Motions.clips, clipRot = Motions.rot, clipHips = Motions.hips, parent = parent, masks = masks, poses = poses, lays = lays, offsets = offsets, local = local, feet = feet, hips = hips }.Schedule(top, 2).Complete();
            for (int s = 0; s < top; s++) if (who[s] && poses[s].alive == 1) { var h = hips[s]; who[s].Refine(dt, local.GetSubArray(s * Rig.Count, Rig.Count), ref h); hips[s] = h; }
            new WriteJob { local = local, hips = hips, poses = poses, parent = parent }.Schedule(bones).Complete();
            for (int s = 0; s < top; s++) if (who[s]) who[s].After(dt);
            CastPool.Tick(dt); Rows.Upload(); Profiler.EndSample();
        }
    }
}

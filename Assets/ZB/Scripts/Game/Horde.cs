using System.Collections.Generic;
using UnityEngine;

// All the infected together: who thinks this frame, who may attack now, where the others wait.
namespace ZB.Play
{
    public static class Horde
    {
        public static int Most = 45;                                                 // alive at once; a phone or a browser may ask for fewer
        public static readonly List<Foe> alive = new List<Foe>(64);
        public static bool frozen; public static float millis;                     // cost of the last frame, for the profiler
        static int turn; static float spotsIn; static int melee, ranged; static float quietFor, lastThought; static double slowest; static string slowName = "";
        public static float spawnWorst;                                              // making one body: the cast's cost, counted apart
        static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        // Time this thread really worked: on a busy Mac the wall clock also counts the moments it was put to sleep.
        [System.Runtime.InteropServices.DllImport("libSystem.dylib")] static extern ulong clock_gettime_nsec_np(int clock);
        static double Worked() { return clock_gettime_nsec_np(16) / 1e6; }
#else
        static double Worked() { return System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
#endif

        public static Foe Spawn(string id, Vector3 at, float healthScale = 1)
        {
            var kind = FoeKind.Get(id); if (!Nav.Sample(at, out at, 5, kind.radius) || !Nav.Reaches(at, kind.radius)) return null;
            int seed = Rng.Range(1, 1000000); double from = Worked(); var body = Make.Foe(FoeKind.BodyOf(id), seed); if (!body) return null;
            var f = body.GetComponent<Foe>(); if (f && f is Warden != kind.boss) { Object.Destroy(f); f = null; }     // bodies come back from the pool with their old mind
            if (!f) f = kind.boss ? body.gameObject.AddComponent<Warden>() : body.gameObject.AddComponent<Foe>(); f.enabled = true;
            f.Begin(kind, seed, at, healthScale); alive.Add(f); if (Run.time > 3) spawnWorst = Mathf.Max(spawnWorst, (float)(Worked() - from)); return f;
        }

        // ---------- each frame ----------
        public static void Tick(float dt)
        {
            watch.Restart(); double from = Worked(); alive.RemoveAll(dead); if (!frozen) quietFor += dt;
            if (!frozen && dt > 0)
            {
                // Everyone moves every frame; decisions are shared out so each foe thinks about eight times a second.
                int n = alive.Count, thinkers = Mathf.Min(n, Mathf.Max(1, Mathf.CeilToInt(n * dt * 8)));
                for (int i = 0; i < thinkers; i++) { turn = (turn + 1) % n; if (alive[turn].Alive) alive[turn].Think(); }
                lastThought = (float)watch.Elapsed.TotalMilliseconds; slowest = 0;
                for (int i = 0; i < alive.Count; i++) { var f = alive[i]; if (!f.Alive) continue; double t0 = Worked(); var was = f.mind; f.Tick(dt); t0 = Worked() - t0; if (t0 > slowest) { slowest = t0; slowName = f.kind.id + " " + was + " to " + f.mind; } }
            }
            float all = (float)(Worked() - from); if (all > 3 && Run.time > 3) GameDev.slow = "alive " + alive.Count + " (" + slowName + " " + slowest.ToString("0.0") + ") thinking " + lastThought.ToString("0.0") + " of " + all.ToString("0.0") + " ms at " + Run.time.ToString("0") + " s";
            if ((spotsIn -= dt) <= 0) { spotsIn = .25f; Run.foeSpots.Clear(); foreach (var f in alive) if (f.Alive) Run.foeSpots.Add(f.Pos); }
            millis = (float)(Worked() - from);
        }
        static readonly System.Predicate<Foe> dead = f => !f || !f.Alive;

        public static System.Action<Body> TakeAway = b => Object.Destroy(b.gameObject);
        public static void Clear()
        {
            foreach (var f in alive) if (f) { f.Leave(); TakeAway(f.body); }
            alive.Clear(); Combat.bodies.Clear(); melee = ranged = 0; frozen = false; Run.foeSpots.Clear();
        }

        // ---------- taking turns ----------
        // Only a few attack at once. The longer nobody has, the more are let in, so standing still is never safe.
        public static bool TakeTurn(Foe f)
        {
            if (f.token) return true; var d = Difficulty.Now;
            if (f.kind.ranged) { if (ranged >= d.ranged) return false; ranged++; return true; }
            int most = d.melee + (Run.wave >= 6 ? 1 : 0) + (quietFor > 2 ? 2 : 0); if (melee >= most) return false;
            melee++; quietFor = 0; return true;
        }
        public static void GiveTurn(Foe f) { if (f.kind.ranged) ranged = Mathf.Max(0, ranged - 1); else melee = Mathf.Max(0, melee - 1); }

        // A place in the ring around the hero, away from neighbours, drifting toward the hero's back.
        public static Vector3 Slot(Foe f)
        {
            var hero = Hero.I; var out1 = Geo.FlatDir(hero.Pos, f.Pos, Vector3.forward); float mine = Geo.Yaw(out1), push = 0;
            foreach (var o in alive)
            {
                if (o == f || !o.Alive) continue; var d = o.Pos - hero.Pos; if (d.x * d.x + d.z * d.z > 49) continue;
                float diff = Mathf.DeltaAngle(Geo.Yaw(d), mine); if (Mathf.Abs(diff) < 30) push += (diff >= 0 ? 1 : -1) * (30 - Mathf.Abs(diff));
            }
            float behind = Mathf.DeltaAngle(mine, Geo.Yaw(-hero.facing)); push += Mathf.Clamp(behind, -14, 14);
            float r = 2.5f + (f.GetHashCode() & 3) * .55f + f.kind.radius; return hero.Pos + Geo.FromYaw(mine + Mathf.Clamp(push, -50, 50)) * r;
        }

        public static void Hear(Vector3 at, float loud) { foreach (var f in alive) f.Heard(at, loud); }

        // Closest foe the hero could reach along a direction: aim help, blade lunges, finishers.
        public static Foe Best(Vector3 from, Vector3 dir, float range, float cone, bool mustSee, System.Predicate<Foe> only = null)
        {
            Foe best = null; float score = float.MaxValue;
            foreach (var f in alive)
            {
                if (!f.Alive || only != null && !only(f)) continue; var to = Geo.Flat(f.Pos - from); float d = to.magnitude - f.kind.radius; if (d > range) continue;
                float a = d < .4f ? 0 : Vector3.Angle(dir, to); if (a > cone) continue;
                float s = d + a * .09f; if (s >= score || mustSee && !Geo.Clear(from + Vector3.up * 1.3f, f.Chest)) continue; best = f; score = s;
            }
            return best;
        }
    }
}

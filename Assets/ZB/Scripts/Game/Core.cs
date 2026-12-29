using System.Collections.Generic;
using UnityEngine;

// Small things everything else leans on: time, chance, geometry.
namespace ZB.Play
{
    // The only place that touches Time.timeScale: pause, Focus, impact pauses and the test pace meet here.
    public static class Clock
    {
        public static float pace = 1;                       // the bot plays faster than life
        public static float focus = 1;                      // set by Focus, 1 is normal speed
        public static float real;                           // seconds since the last frame, whatever time is doing
        static float stopFor, stopDepth = 1;

        // A blow lands: time catches for an instant. The longest request wins, they never add up.
        public static void Catch(float seconds, float depth = .04f)
        {
            if (!Settings.On("hitstop") || seconds <= stopFor) return;
            stopFor = Mathf.Min(seconds, .16f); stopDepth = depth;
        }
        public static void Tick(bool paused)
        {
            real = Mathf.Min(Time.unscaledDeltaTime, .1f); stopFor -= real * pace;
            float s = paused ? 0 : pace * focus * (stopFor > 0 ? stopDepth : 1);
            if (!Mathf.Approximately(Time.timeScale, s)) Time.timeScale = s;
            Time.fixedDeltaTime = Mathf.Clamp(.02f * focus, .008f, .02f);
        }
        public static void Reset() { stopFor = 0; focus = 1; }
    }

    // Fast, repeatable, no garbage.
    public static class Rng
    {
        static uint s = 2463534242;
        public static void Seed(int seed) { s = (uint)seed * 2654435761u | 1; }
        public static float Value { get { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / 16777216f; } }
        public static float Range(float a, float b) { return a + (b - a) * Value; }
        public static int Range(int a, int b) { return a + (int)(Value * (b - a)); }
        public static bool Chance(float p) { return Value < p; }
        public static float Sign => Value < .5f ? -1 : 1;
        // Bell-shaped, -1..1: shots gather near the middle of the cone.
        public static float Bell => (Value + Value + Value) * (2f / 3) - 1;
    }

    public static class Geo
    {
        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        // Within arm's reach of something: flat distance, and never from another storey.
        public static float Near(Vector3 a, Vector3 b) { return Mathf.Abs(a.y - b.y) > 2.2f ? 99 : FlatDistance(a, b); }
        public static float FlatDistance(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }
        public static Vector3 FlatDir(Vector3 from, Vector3 to, Vector3 otherwise) { var d = Flat(to - from); float m = d.magnitude; return m > .001f ? d / m : otherwise; }
        public static float Yaw(Vector3 d) { return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        public static Vector3 FromYaw(float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        // Same speed of approach at any frame rate.
        public static float Ease(float rate, float dt) { return 1 - Mathf.Exp(-rate * dt); }

        // Closest approach of a point to a segment.
        public static float ToSegment(Vector3 p, Vector3 a, Vector3 b, out Vector3 on)
        {
            var d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); on = a + d * t; return Vector3.Distance(p, on);
        }

        // Is the way clear of walls and props between two points?
        public static bool Clear(Vector3 a, Vector3 b) { return !Physics.Linecast(a, b, Layer.Solid, QueryTriggerInteraction.Ignore); }

        // The ground under a point, looking from a little above it. False over a hole or outside the town.
        public static bool Ground(Vector3 p, out Vector3 at, float above = 1.2f, float below = 3)
        {
            if (Physics.Raycast(p + Vector3.up * above, Vector3.down, out var h, above + below, Layer.Solid, QueryTriggerInteraction.Ignore)) { at = h.point; return true; }
            at = p; return false;
        }
        static readonly RaycastHit[] hits = new RaycastHit[32];
        static readonly IComparer<RaycastHit> near = Comparer<RaycastHit>.Create((x, y) => x.distance.CompareTo(y.distance));

        // Everything along a line, nearest first, without garbage. radius 0 is a plain ray.
        public static int Along(Vector3 from, Vector3 dir, float length, float radius, int mask, out RaycastHit[] list)
        {
            int n = radius > 0 ? Physics.SphereCastNonAlloc(from, radius, dir, hits, length, mask, QueryTriggerInteraction.Ignore) : Physics.RaycastNonAlloc(from, dir, hits, length, mask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, 0, n, near); list = hits; return n;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// Things that burn for a while: spreading patches on the ground, wrecks, bodies. Flames are many small overlapping sheets
// with their own size and age, fed from a point list, so no two fires look alike.
namespace ZB
{
    public class FxFire : MonoBehaviour
    {
        public class Burn
        {
            public Transform on; public Vector3 at; public float radius, until, born, height = 1, smoke = 1, acc, accE, accS, phase; public bool body; internal Vector3[] spots; internal int light = -1;
            public void Out() { until = Mathf.Min(until, Time.time + .7f); }
            internal float Level => Mathf.Clamp01((Time.time - born) * 1.6f) * Mathf.Clamp01((until - Time.time) / 1.4f);
            internal Vector3 Middle => on ? on.position + at : at;
        }
        static FxFire I; static readonly List<Burn> burns = new List<Burn>();
        public static void Begin(Transform parent) { var g = new GameObject("fires"); g.transform.SetParent(parent, false); I = g.AddComponent<FxFire>(); burns.Clear(); }

        /// Fire on the ground. It starts in the middle and eats outward.
        public static Burn Ground(Vector3 p, float radius, float seconds)
        {
            if (!I) return null; int n = Mathf.Clamp((int)(radius * radius * 7), 4, 34); var b = new Burn { at = p, radius = radius, born = Time.time, until = Time.time + seconds, phase = Random.value * 50, spots = new Vector3[n] };
            for (int i = 0; i < n; i++)
            {   // sunflower order: evenly spread, first ones in the middle
                float a = i * 2.39996f, r = radius * Mathf.Sqrt((i + .3f) / n); var q = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r) + Random.insideUnitSphere * radius * .10f; b.spots[i] = Fx.Floor(q + Vector3.up * .8f, 2.4f, out var g, out _) ? g : new Vector3(q.x, p.y, q.z);
            }
            FxMarks.Put(Mark.Char, p, Vector3.up, Random.onUnitSphere, radius * 2.3f, 1, .95f, Mathf.Min(5, seconds * .7f)); burns.Add(b); return b;
        }
        /// Fire that rides on something moving: a burning body, a wreck. size is its rough height in metres.
        public static Burn Attach(Transform on, Vector3 offset, float size, float seconds)
        {
            if (!I) return null; var b = new Burn { on = on, at = offset, body = true, radius = size, height = size, born = Time.time, until = Time.time + seconds, phase = Random.value * 50 }; burns.Add(b); return b;
        }

        void Update()
        { using var part_ = GameDev.Within("fxfire");
            var cam = Camera.main; if (!cam) return; var eye = cam.transform.position; float dt = Time.deltaTime; if (dt <= 0) return; using var meter = Fx.Meter.Auto();
            for (int i = burns.Count - 1; i >= 0; i--)
            {
                var b = burns[i]; if (Time.time > b.until || (b.body && !b.on)) { burns.RemoveAt(i); continue; }
                float d2 = (b.Middle - eye).sqrMagnitude; if (d2 > 70 * 70) continue; float near = d2 > 30 * 30 ? .5f : 1;
                if (b.body) Rider(b, dt, near); else Patch(b, dt, near);
            }
            Lights(eye);
        }

        static readonly Color White = Color.white;
        void Patch(Burn b, float dt, float near)
        {
            float lv = b.Level, spread = Mathf.Clamp01((Time.time - b.born) / 1.6f + .25f); int open = Mathf.Max(3, (int)(b.spots.Length * spread)); b.acc += dt * open * .95f * near * Mathf.Lerp(.4f, 1, lv);
            while (b.acc > 1)
            {
                b.acc -= 1; int k = Random.Range(0, open); float middle = 1 - (float)k / b.spots.Length; var p = b.spots[k] + new Vector3(Random.Range(-.12f, .12f), 0, Random.Range(-.12f, .12f));
                float s = Random.Range(1.2f, 2.1f) * Mathf.Lerp(.65f, 1.2f, middle) * Mathf.Clamp(b.radius, .55f, 1.3f) * Mathf.Lerp(.35f, 1, lv); FxDust.Emit(Puff.Fire, p, Vector3.zero, s * (Random.value < .5f ? 1 : 1.25f), Random.Range(1.3f, 2.0f), new Color(1, 1, 0, 1), Random.Range(-7f, 7f));
            }
            Wisps(b, dt * near, b.radius, lv);
        }
        void Rider(Burn b, float dt, float near)
        {
            float lv = b.Level; b.acc += dt * 24 * near; var m = b.Middle;
            while (b.acc > 1)
            {
                b.acc -= 1; var p = m + new Vector3(Random.Range(-.16f, .16f) * b.height, Random.Range(-.42f, .34f) * b.height, Random.Range(-.16f, .16f) * b.height); if (Random.value < .34f) FxDust.Emit(Puff.Fire, p, Vector3.up * .3f, Random.Range(.6f, 1.1f) * b.height * .7f * lv, Random.Range(.5f, .8f), new Color(1, 1, 0, .8f), Random.Range(-12f, 12f)); FxDust.Emit(Puff.Lick, p, Vector3.up * Random.Range(.7f, 1.6f), Random.Range(.24f, .44f) * b.height * .62f * Mathf.Lerp(.5f, 1, lv), Random.Range(.35f, .65f), new Color(1, 1, 0, 1), Random.Range(-25f, 25f));
            }
            Wisps(b, dt * near * .8f, .3f * b.height, lv);
        }
        // sparks carried up, and smoke starting where the flames end
        void Wisps(Burn b, float dt, float r, float lv)
        {
            var m = b.Middle; b.accE += dt * (3 + r * 5) * lv; b.accS += dt * (1.1f + r * 1.1f) * b.smoke;
            while (b.accE > 1) { b.accE -= 1; var o = Random.insideUnitCircle * r; FxDust.Emit(Puff.Ember, m + new Vector3(o.x, Random.Range(.2f, .8f), o.y), new Vector3(Random.Range(-.3f, .3f), Random.Range(.9f, 2.4f), Random.Range(-.3f, .3f)), Random.Range(.008f, .020f), Random.Range(.8f, 2.4f), new Color(1, .50f, .16f)); }
            while (b.accS > 1) { b.accS -= 1; var o = Random.insideUnitCircle * r * .5f; FxDust.Emit(Puff.Plume, m + new Vector3(o.x, .9f + r * .3f, o.y), new Vector3(.25f, Random.Range(.8f, 1.3f), .1f), Random.Range(.9f, 1.5f) * Mathf.Clamp(r, .7f, 2), Random.Range(3f, 4.6f), new Color(.10f, .095f, .09f, .34f * Mathf.Lerp(.5f, 1, lv)), Random.Range(-20f, 20f)); }
        }

        // a few real lights shared by all fires: each takes the strongest cluster not yet lit
        static readonly Burn[] lit = new Burn[4];
        void Lights(Vector3 eye)
        {
            for (int k = 0; k < lit.Length; k++) lit[k] = null;
            foreach (var b in burns)
            {
                float w = Weight(b, eye); bool taken = false; for (int k = 0; k < lit.Length; k++) if (lit[k] != null && (lit[k].Middle - b.Middle).sqrMagnitude < 5) { if (w > Weight(lit[k], eye)) lit[k] = b; taken = true; break; }
                if (taken) continue; int low = 0; for (int k = 1; k < lit.Length; k++) if (lit[k] == null || lit[low] != null && Weight(lit[k], eye) < Weight(lit[low], eye)) low = k; if (lit[low] == null || w > Weight(lit[low], eye)) lit[low] = b;
            }
            for (int k = 0; k < lit.Length; k++)
            {
                var b = lit[k]; if (b == null) continue; float t = Time.time * 7 + b.phase, f = .78f + .34f * (Mathf.PerlinNoise(t, 1) - .5f) * 2 + .10f * Mathf.Sin(t * 2.7f), r = Mathf.Clamp(b.radius, .6f, 3);
                FxLight.Hold(k, b.Middle + new Vector3(Mathf.PerlinNoise(t, 5) - .5f, b.body ? .3f : .55f + r * .25f, Mathf.PerlinNoise(t, 9) - .5f) * .35f + Vector3.up * .35f, new Color(1, .50f, .17f), 3.4f * r * f * b.Level, 5 + r * 4.5f);
            }
        }
        static float Weight(Burn b, Vector3 eye) { return b.Level * b.radius / ((b.Middle - eye).sqrMagnitude + 30); }
        public static void Clear() { burns.Clear(); }
        public static int Count => burns.Count;
    }
}

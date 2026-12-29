using UnityEngine;

namespace ZB.Cast
{
    // The warnings of the two gardeners' plagues: the spitter's cap folds back and her throat lights up; the volatile's balls swell until they split.
    public class Garden
    {
        readonly FoeBody b; readonly Transform[] puff; readonly Transform capA, capB; readonly Vector3 glow; readonly bool spits; float swell, clock, lit;
        public Garden(FoeBody f)
        {
            b = f; var l = f.look; spits = l.id == "mildew"; Transform B(string n) { int i = System.Array.IndexOf(l.extraNames, n); return i < 0 ? null : f.bones[Rig.Count + i]; }
            capA = B("capA"); capB = B("capB"); int k = 0; while (B("puff" + k)) k++; puff = new Transform[k]; for (int i = 0; i < k; i++) puff[i] = B("puff" + i); glow = l.joints[System.Array.IndexOf(l.extraNames, "glow") + Rig.Count];
        }
        public void Rise() { swell = lit = 0; clock = b.seed * 1.3f; Show(); }
        public void After(float dt, string act, float t)
        {
            clock += dt; bool now = !b.dead && (spits ? act == "spit" : act == "burst" || act.StartsWith("attack")); float want = now ? Mathf.Clamp01(t / .42f) : 0; swell = Mathf.MoveTowards(swell, want, dt * (want > swell ? 5 : 1.6f)); lit = b.dead ? Mathf.MoveTowards(lit, 0, dt) : 1;
            if (capB) { float s = swell; capA.localRotation = Quaternion.Euler(-26 * s + 2 * Mathf.Sin(clock * 1.7f), 0, 3 * Mathf.Sin(clock * 1.1f)); capB.localRotation = Quaternion.Euler(-14 * s, 0, 0); float p = 1 + .03f * Mathf.Sin(clock * 2.6f) + .16f * s; capB.localScale = new Vector3(p, 1 - .20f * s, p); }
            for (int i = 0; i < puff.Length; i++) { float p = 1 + .04f * Mathf.Sin(clock * (1.6f + i * .13f) + i) + swell * (.42f + .05f * Mathf.Sin(clock * 38 + i * 2)); puff[i].localScale = Vector3.one * (b.dead ? Mathf.Lerp(p, .55f, 1 - lit) : p); } Show();
        }
        void Show()
        {
            var c = spits ? new Vector4(.42f, .95f, .06f, 1) : new Vector4(1, .40f, .06f, 1); float p = .5f + .5f * Mathf.Sin(clock * (3 + 9 * swell)); Rows.Set(b.row, 51, c); Rows.Set(b.row, 52, new Vector4(glow.x, glow.y, glow.z, lit * ((spits ? .55f : .35f) + .18f * p + 1.5f * swell))); Rows.Set(b.row, 53, new Vector4(spits ? .16f : .60f, p * .5f + swell * .5f, 0, 0)); var v = Rows.Get(b.row, 1); v.w = Mathf.Max(v.w, .02f); Rows.Set(b.row, 1, v);
        }
    }
}

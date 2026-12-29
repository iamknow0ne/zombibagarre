using UnityEngine;

namespace ZB.Cast
{
    // The warnings of the two gardeners' plagues: what has eaten the spitter's shoulder and skull swells, and the sac at the throat lights up; the volatile's balls swell until they split.
    public class Garden
    {
        readonly FoeBody b; readonly Transform[] puff; readonly Transform capA, capB; readonly Vector3 glow; readonly bool spits; float swell, clock, lit, dust;
        public Garden(FoeBody f)
        {
            b = f; var l = f.look; spits = l.id == "mildew"; Transform B(string n) { int i = System.Array.IndexOf(l.extraNames, n); return i < 0 ? null : f.bones[Rig.Count + i]; }
            capA = B("capA"); capB = B("capB"); int k = 0; while (B("puff" + k)) k++; puff = new Transform[k]; for (int i = 0; i < k; i++) puff[i] = B("puff" + i); glow = l.joints[System.Array.IndexOf(l.extraNames, "glow") + Rig.Count];
        }
        public void Rise() { swell = lit = 0; clock = b.seed * 1.3f; Show(); }
        public void After(float dt, string act, float t)
        {
            clock += dt; bool now = !b.dead && (spits ? act == "spit" : act == "burst" || act.StartsWith("attack")); float want = now ? Mathf.Clamp01(t / .42f) : 0; swell = Mathf.MoveTowards(swell, want, dt * (want > swell ? 5 : 1.6f)); lit = b.dead ? Mathf.MoveTowards(lit, 0, dt) : 1;
            if (capB) { float q = swell * (.20f + .04f * Mathf.Sin(clock * 34)); capA.localScale = Vector3.one * (1 + .02f * Mathf.Sin(clock * 1.9f) + q); capB.localScale = Vector3.one * (1 + .025f * Mathf.Sin(clock * 2.6f + 1) + q * 1.3f); }
            if (Application.isPlaying && !b.dead && b.skin.isVisible && (dust -= dt * (1 + 4 * swell)) < 0)
            {   // spores hang round them wherever they go: a pale haze that gives them away from above
                dust = .30f; var o = Random.insideUnitSphere * .38f; FxDust.Emit(Puff.Smoke, b.chest.position + o + Vector3.up * .15f, o * (.35f + swell) + Vector3.up * .10f, Random.Range(.35f, .60f), Random.Range(1.4f, 2.4f), spits ? new Color(.52f, .50f, .34f, .11f) : new Color(.55f, .47f, .36f, .15f));
            }
            for (int i = 0; i < puff.Length; i++) { float p = 1 + .04f * Mathf.Sin(clock * (1.6f + i * .13f) + i) + swell * (.42f + .05f * Mathf.Sin(clock * 38 + i * 2)); puff[i].localScale = Vector3.one * (b.dead ? Mathf.Lerp(p, .55f, 1 - lit) : p); } Show();
        }
        void Show()
        {
            var c = spits ? new Vector4(.72f, .62f, .30f, 1) : new Vector4(1, .40f, .06f, 1); float p = .5f + .5f * Mathf.Sin(clock * (3 + 9 * swell)); Rows.Set(b.row, 51, c); Rows.Set(b.row, 52, new Vector4(glow.x, glow.y, glow.z, lit * ((spits ? .55f : .35f) + .18f * p + (spits ? 1.9f : 2.2f) * swell))); Rows.Set(b.row, 53, new Vector4(spits ? .16f + .05f * swell : .60f, p * .5f + swell * .5f, 0, 0)); var v = Rows.Get(b.row, 1); v.w = Mathf.Max(v.w, .02f); Rows.Set(b.row, 1, v);
        }
    }
}

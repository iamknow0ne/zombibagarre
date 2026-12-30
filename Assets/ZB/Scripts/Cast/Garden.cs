using System.Collections.Generic;
using UnityEngine;

namespace ZB.Cast
{
    // The warnings of the gardens' two special cases. The spitter leans back while the sac at her throat fills with lit sap, then snaps forward and it is empty; she leaves a wet trail.
    // The volatile's balls swell until they split; spores hang round him.
    public class Garden
    {
        readonly FoeBody b; readonly Transform[] puff; readonly Transform sac; readonly Vector3 glow; readonly bool spits; float swell, clock, lit, dust, empty, lean; Vector3 last; bool filling, blown;
        public Garden(FoeBody f)
        {
            b = f; var l = f.look; spits = l.id == "mildew"; Transform B(string n) { int i = System.Array.IndexOf(l.extraNames, n); return i < 0 ? null : f.bones[Rig.Count + i]; }
            sac = B("sac"); int k = 0; while (B("puff" + k)) k++; puff = new Transform[k]; for (int i = 0; i < k; i++) puff[i] = B("puff" + i); glow = l.joints[System.Array.IndexOf(l.extraNames, "glow") + Rig.Count];
        }
        public const float Snap = .30f;   // and this far into the clip she has thrown herself forward
        public float Wait => spits ? .75f : 0;   // she fills before the clip begins
        static void Sound(string n, Vector3 at, float loud = 1) { if (Audio.Mixer.I && Audio.Bank.Has(n)) Audio.Mixer.I.Play(n, at, loud, Audio.Group.Effects, 6, .05f, .05f); }
        public void Rise() { filling = blown = false; swell = lit = empty = lean = 0; clock = b.seed * 1.3f; last = b.transform.position; Show(); }
        // t: how far the action has come, hit: where in it the blow falls, both 0..1
        public void After(float dt, string act, float t, float hit)
        {
            clock += dt; lit = b.dead ? Mathf.MoveTowards(lit, 0, dt) : 1; if (spits) Sap(dt, act == "spit" && !b.dead, t, hit);
            else
            {
                bool now = !b.dead && (act == "burst" || act == "roar" || act.StartsWith("attack")); if (now && !filling && !act.StartsWith("attack")) Sound("sac_swell", b.chest.position); filling = now; if (b.dead && !blown) { blown = true; Sound("sac_burst", b.chest.position, .8f); }
                float want = now ? Mathf.Clamp01(t / .42f) : 0; swell = Mathf.MoveTowards(swell, want, dt * (want > swell ? 5 : 1.6f));
                if (Application.isPlaying && !b.dead && b.skin.isVisible && (dust -= dt * (1 + 4 * swell)) < 0)
                {   // a pale haze that gives him away from above
                    dust = .30f; var o = Random.insideUnitSphere * .38f; FxDust.Emit(Puff.Smoke, b.chest.position + o + Vector3.up * .15f, o * (.35f + swell) + Vector3.up * .10f, Random.Range(.35f, .60f), Random.Range(1.4f, 2.4f), new Color(.55f, .47f, .36f, .15f));
                }
                for (int i = 0; i < puff.Length; i++) { float p = 1 + .04f * Mathf.Sin(clock * (1.6f + i * .13f) + i) + swell * (.42f + .05f * Mathf.Sin(clock * 38 + i * 2)); puff[i].localScale = Vector3.one * (b.dead ? Mathf.Lerp(p, .55f, 1 - lit) : p); }
            }
            Show();
        }
        void Sap(float dt, bool now, float t, float hit)
        {
            float u = t / Mathf.Max(.05f, hit); bool fills = now && u < 1; if (fills && !filling) Sound("sac_fill", b.chest.position); if (filling && now && !fills) Sound("sac_spit", b.chest.position); filling = fills; if (now && !fills) { empty = 1; swell = Mathf.MoveTowards(swell, 0, dt * 7); } else { swell = Mathf.MoveTowards(swell, fills ? Mathf.SmoothStep(0, 1, u / .85f) : 0, dt * 4); if (!now) empty = Mathf.MoveTowards(empty, 0, dt * .35f); }
            lean = fills ? Mathf.SmoothStep(0, 1, u / .55f) * (1 - Mathf.SmoothStep(0, 1, (u - .84f) / .16f)) : 0; var side = b.transform.right; var up = b.bones[Rig.Upper].position - b.bones[0].position; float bent = Mathf.Atan2(Vector3.Dot(up, b.transform.forward), up.y) * Mathf.Rad2Deg, back = b.dead ? 0 : lean * Mathf.Max(0, bent + 27);   // however bent she stands, she comes up and over backwards
            if (back > .1f) { var q = Quaternion.AngleAxis(-back / 3, side); foreach (int i in new[] { Rig.Spine, Rig.Chest, Rig.Upper }) b.bones[i].rotation = q * b.bones[i].rotation; }
            if (lean > .01f && !b.dead) { b.bones[Rig.Neck].rotation = Quaternion.AngleAxis(8 * lean, side) * b.bones[Rig.Neck].rotation; }
            if (!b.dead) b.bones[Rig.Jaw].rotation = Quaternion.AngleAxis(8 + 17 * swell + (now && !fills ? 14 * (1 - Mathf.Clamp01((u - 1) * 1.5f)) : 0), side) * b.bones[Rig.Jaw].rotation;
            float s = 1 + .025f * Mathf.Sin(clock * 2.1f) + .30f * swell + .02f * swell * Mathf.Sin(clock * 31) - .20f * empty * (1 - swell) - .12f * (1 - lit); sac.localScale = new Vector3(s, 1 + (s - 1) * .6f, s);
            if (!Application.isPlaying || b.dead) return; var p = b.transform.position; if ((p - last).sqrMagnitude > .20f) { last = p; if (b.skin.isVisible) SapDrop.Fall(p + b.transform.right * Random.Range(-.16f, .16f), Random.Range(.16f, .38f)); }
        }
        void Show()
        {
            float p = .5f + .5f * Mathf.Sin(clock * (3 + 9 * swell)); Rows.Set(b.row, 51, spits ? new Vector4(.45f, .62f, .06f, 1) : new Vector4(1, .40f, .06f, 1)); Rows.Set(b.row, 52, new Vector4(glow.x, glow.y, glow.z, lit * (spits ? .80f + .12f * p + 2.6f * swell - .45f * empty * (1 - swell) : .35f + .18f * p + 2.2f * swell)));
            Rows.Set(b.row, 53, spits ? new Vector4(.24f, p * .5f + swell * .5f, 1, Mathf.Lerp(Mathf.Lerp(-.02f, -.085f, empty), .125f, swell)) : new Vector4(.60f, p * .5f + swell * .5f, 0, 0)); var v = Rows.Get(b.row, 1); v.w = Mathf.Max(v.w, .02f); Rows.Set(b.row, 1, v);
        }
    }

    // What runs off her: a small dark wet puddle that spreads, stays a while and dries up.
    public class SapDrop : MonoBehaviour
    {
        static readonly Queue<SapDrop> all = new Queue<SapDrop>(); static Material[] coat; static int row = -1; float t, size, stay;
        public static void Fall(Vector3 at, float size, float seconds = 13)
        {
            if (!Fx.Floor(at + Vector3.up * .4f, 1.2f, out var g, out var n)) return; SapDrop d = null; while (all.Count > 0 && !all.Peek()) all.Dequeue();
            if (all.Count < 60) { var l = Wardrobe.Look("sap"); if (coat == null || !coat[0]) { if (row < 0) row = Rows.Take(); Rows.Clear(row); Rows.Set(row, 2, new Vector4(0, 1, 0, 0)); Rows.Set(row, 7, new Vector4(1, 1, 1, .35f)); coat = Wardrobe.Dress("foe", row); } var o = new GameObject("sap"); o.AddComponent<MeshFilter>().sharedMesh = l.mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = Wardrobe.Fit(l.mesh, coat); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; d = o.AddComponent<SapDrop>(); } else d = all.Dequeue();
            all.Enqueue(d); d.gameObject.SetActive(true); d.t = 0; d.size = size; d.stay = seconds; d.transform.SetPositionAndRotation(g, Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, Random.value * 360, 0)); d.Update();
        }
        void Update() { using var part_ = GameDev.Within("garden"); t += Time.deltaTime; float s = size * Mathf.SmoothStep(.25f, 1, t / .7f) * (1 - Mathf.SmoothStep(0, 1, (t - stay) / Mathf.Min(5, stay * .4f))); if (t > stay + 5) { gameObject.SetActive(false); return; } transform.localScale = new Vector3(s, .6f, s); }
    }
}

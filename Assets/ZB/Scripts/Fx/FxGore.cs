using System.Collections.Generic;
using UnityEngine;

// Blood: thrown along the blow, landing where it would land, pooling under the fallen, carried off on shoes.
// Also the big moments: explosion, fire bottle, frost, shock.
namespace ZB
{
    public static partial class Fx
    {
        static readonly Color Red = new Color(.068f, .0038f, .0028f);

        /// Blood leaving a wound along d. amount: .35 a graze, 1 a rifle round, 2 a limb gone.
        public static void Blood(Vector3 p, Vector3 d, float amount)
        {
            float g = Gore; if (g <= .01f || amount <= 0) return; d.Normalize(); float k = amount * Mathf.Lerp(.55f, 1, g);
            // out of the far side: a sheet that tears into drops, and a fine mist; a little comes back toward the shooter
            FxLines.Spurt(p, Cone(d + Vector3.up * .10f, .16f), R(.95f, 1.45f) * Mathf.Sqrt(k), R(.32f, .46f), d * .8f, Red); if (k > .6f) FxLines.Spurt(p, Cone(d, .45f), R(.6f, 1.0f) * Mathf.Sqrt(k), R(.26f, .36f), d * .5f, Red); FxLines.Spurt(p, Cone(-d + Vector3.up * .3f, .3f), .34f * Mathf.Sqrt(k), .22f, Vector3.zero, Red);
            int mist = Mathf.RoundToInt((2 + k) * g); for (int i = 0; i < mist; i++) FxDust.Emit(Puff.Mist, p, Cone(d, .35f) * R(1, 4.5f), R(.22f, .42f) * Mathf.Sqrt(k), R(.35f, .75f), new Color(.050f, .0052f, .0042f, R(.22f, .40f)));
            int drops = (int)(13 * k * g); for (int i = 0; i < drops; i++) FxDust.Emit(Puff.Drop, p, Cone(d + Vector3.up * .18f, .55f) * R(1.4f, 7.5f), Mathf.Lerp(.005f, .017f, Mathf.Pow(Random.value, 3)), R(.35f, .8f), Red);
            Land(p, d, k, g);
        }

        // decals along the throw: on the ground ahead, and on a wall if one is near
        static void Land(Vector3 p, Vector3 d, float k, float g)
        {
            var flat = new Vector3(d.x, 0, d.z); float run = flat.magnitude; if (run < .05f) { flat = Rnd; flat.y = 0; } flat.Normalize();
            if (Physics.Raycast(p, d, out var w, 3.4f, Layer.Solid, QueryTriggerInteraction.Ignore) && w.normal.y < .6f)
            {
                float far = w.distance; bool runs = Random.value < .45f && far < 2; var down = Vector3.ProjectOnPlane(Vector3.down, w.normal);
                loop.Later(far / 8, runs ? Mark.Runs : (Mark)((int)Mark.Burst0 + Random.Range(0, 4)), w.point, w.normal, runs ? Vector3.Cross(down, w.normal) : Vector3.ProjectOnPlane(d, w.normal) + down * .4f, (runs ? R(.7f, 1.1f) : R(.5f, .95f)) * Mathf.Sqrt(k) * (1 + far * .15f), runs ? 1 : R(1, 1.35f), Mathf.Lerp(.5f, 1, g), !runs);
            }
            if (Random.value > .35f + .65f * Mathf.Min(1, k) * g) return;
            float reach = R(.35f, .9f) * Mathf.Sqrt(k); if (Floor(p + flat * Mathf.Min(reach, w.collider ? w.distance * .7f : 9), 3.2f, out var f, out var n)) loop.Later(.22f, (Mark)((int)Mark.Throw0 + Random.Range(0, 4)), f, n, flat + Rnd * .15f, R(1.0f, 1.7f) * Mathf.Sqrt(k), R(1, 1.5f), Mathf.Lerp(.5f, 1, g), true);
            if (k > .8f && Floor(p + flat * R(1.2f, 2.4f) + Rnd * .4f, 3.6f, out f, out n)) loop.Later(.40f, Mark.Drops, f, n, Rnd, R(1, 1.7f), 1, Mathf.Lerp(.4f, 1, g), true);
        }

        /// A pool that spreads under something lying still. size: how wide it gets, in metres.
        public static void Pool(Vector3 p, float size, float seconds = 7)
        {
            if (Gore <= .01f || !Floor(p + Vector3.up * .3f, 3, out var g, out var n)) return; size *= Mathf.Lerp(.5f, 1, Gore);
            FxMarks.Put((Mark)((int)Mark.Pool0 + Random.Range(0, 4)), g, n, Rnd, size * 1.35f, R(.9f, 1.15f), .97f, seconds); loop.Puddle(g, size * .48f, seconds);
        }
        /// A dragged smear between two points on the ground.
        public static void Smear(Vector3 a, Vector3 b, float width)
        {
            var d = b - a; d.y = 0; float l = d.magnitude; if (Gore <= .01f || l < .15f) return; if (Floor((a + b) * .5f + Vector3.up * .5f, 3, out var g, out var n)) FxMarks.Put(Mark.Drag, g, n, d, width * 2, l / (width * 2) * 1.25f, .85f * Mathf.Lerp(.5f, 1, Gore));
        }
        /// An open vessel: blood in beats from a moving point, along its forward.
        public static void Gush(Transform from, float seconds, float amount = 1) { if (Gore > .01f) loop.Gush(from, seconds, amount); }

        static void FoeHit(Body b, Hit h)
        {
            float a = Mathf.Clamp(h.amount / 55, .35f, 1.5f) * (h.crit ? 1.35f : 1);
            switch (h.type)
            {
                case Dmg.Bullet: Blood(h.point, h.dir, a); break;
                case Dmg.Pellet: Blood(h.point, h.dir, a * .55f); break;
                case Dmg.Blade: Blood(h.point, h.dir + Vector3.up * .15f, a * 1.25f); break;
                case Dmg.Blunt: Blood(h.point, h.dir, a * .8f); Dust(h.point, -h.dir, .6f, new Color(.30f, .27f, .23f), .22f, 2); break;
                case Dmg.Fire: if (b) loop.Ignite(b, 2.6f); break;
                case Dmg.Frost: for (int i = 0; i < 3; i++) FxDust.Emit(Puff.Frost, h.point + Rnd * .2f, Rnd * .4f, R(.3f, .6f), R(.7f, 1.2f), new Color(.78f, .87f, .95f, .26f)); for (int i = 0; i < 4; i++) FxBits.Throw(Bit.Ice, h.point, Rnd * 2 + Vector3.up, R(.02f, .05f)); break;
                case Dmg.Shock: if (b) loop.Jolt(b, .5f); break;
                case Dmg.Blast: Blood(h.point, h.dir + Vector3.up * .5f, a * 1.2f); break;
            }
        }
        static void FoeDied(Body b, Hit h)
        {
            if (!b) return; bool burnt = h.type == Dmg.Fire || h.type == Dmg.Frost || h.type == Dmg.Shock;
            if (h.type == Dmg.Blast && Gore > .01f) { var c = b.chest ? b.chest.position : h.point; for (int i = 0; i < 8 * Gore; i++) FxBits.Throw(Bit.Flesh, c, (h.dir * 2 + Rnd * 2.4f + Vector3.up * 2.4f) * R(.6f, 1.5f), R(.025f, .075f)); for (int i = 0; i < 3; i++) Blood(c, h.dir + Rnd, 1.1f); }
            else if (!burnt && h.crit) Blood(h.point, h.dir, 1.6f);
            if (!burnt && Gore > .01f) loop.Bleed(b, Mathf.Clamp(b.height * .55f, .6f, 2.2f));
        }

        // ---------- the big moments ----------
        static void Blast(Vector3 p, float r, Dmg type)
        {
            switch (type) { case Dmg.Fire: FireBomb(p, r); break; case Dmg.Frost: FrostBurst(p, r); break; case Dmg.Shock: ShockBurst(p, r); break; case Dmg.Blunt: Slam(p, r); break; default: Explode(p, r); break; }
        }
        static void Burning(Vector3 p, float r, float s) { FxFire.Ground(p, r, s); }

        /// Flash, fireball, pressure over the ground, dust and debris, then smoke that hangs.
        public static void Explode(Vector3 p, float r)
        {
            bool ground = Floor(p + Vector3.up * .5f, 2.5f, out var g, out var n); if (!ground) g = p; float k = r / 3;
            FxLight.Pop(p + Vector3.up * .6f, new Color(1, .82f, .60f), 70 * Mathf.Sqrt(k), .09f, 24 * Mathf.Sqrt(k)); FxLight.Pop(p + Vector3.up * 1.1f, new Color(1, .42f, .13f), 26 * Mathf.Sqrt(k), .70f, 17 * Mathf.Sqrt(k)); FxDust.Emit(Puff.Glow, p + Vector3.up * .4f, Vector3.zero, r * 1.1f, .05f, new Color(1, .74f, .42f, .7f));
            FxDust.Emit(Puff.Blast, g, Vector3.up * .25f, r * 2.5f, 2.6f, new Color(.050f, .047f, .044f, 1), R(-8, 8)); FxDust.Emit(Puff.Blast, g + Vector3.up * .1f + Rnd * r * .18f, Vector3.up * .4f, r * 1.8f, 2.0f, new Color(.040f, .037f, .034f, .95f), R(-25, 25));
            for (int i = 0; i < 9; i++) { var o = Rnd; o.y = Mathf.Abs(o.y); FxDust.Emit(Puff.Lick, p + o * r * .16f, o * r * R(1.6f, 3), r * R(.28f, .5f), R(.32f, .6f), new Color(1, 1, 0, 1)); }
            for (int i = 0; i < 46; i++) { var o = Rnd.normalized; o.y = Mathf.Abs(o.y) * .8f + .1f; FxDust.Emit(Puff.Spark, p, o * R(6, 24), R(.010f, .024f), R(.25f, .9f), new Color(1, .60f, .24f)); }
            for (int i = 0; i < 26; i++) { var o = Rnd; o.y = Mathf.Abs(o.y); FxDust.Emit(Puff.Ember, p + o * r * .3f, o * R(1.5f, 6), R(.012f, .028f), R(1.2f, 3.2f), new Color(1, .48f, .15f)); }
            for (int i = 0; i < 5; i++) FxDust.Emit(Puff.Plume, p + Rnd * r * .3f + Vector3.up * r * .3f, Vector3.up * R(.5f, 1.2f) + Rnd * .4f, r * R(.6f, 1), R(3, 5), new Color(.13f, .125f, .12f, .30f), R(-30, 30));
            for (int i = 0; i < 6; i++) { var o = Rnd; o.y = Mathf.Abs(o.y) + .3f; FxDust.Emit(Puff.Smoke, p + o * r * .30f, o * r * R(.9f, 2), r * R(.45f, .8f), R(1.2f, 2.4f), new Color(.030f, .028f, .026f, R(.55f, .8f))); }      // black oil smoke from the first moment, so the fire has something to burn against
            if (!ground) return; FxLines.Wave(g, r * 2.0f, .42f, new Color(.42f, .40f, .37f, .22f));
            for (int i = 0; i < 26; i++) { float a = i * .2417f + R(-.12f, .12f); var o = new Vector3(Mathf.Cos(a), .06f, Mathf.Sin(a)); FxDust.Emit(Puff.Smoke, g + o * r * .3f + Vector3.up * .15f, o * r * R(2.2f, 4.2f), r * R(.75f, 1.2f), R(1, 2.6f), new Color(.34f, .32f, .29f, R(.09f, .18f))); }
            for (int i = 0; i < 24; i++) { var o = Rnd; o.y = Mathf.Abs(o.y) + .4f; FxBits.Throw(Bit.Stone, g + Vector3.up * .1f, o * R(3, 10), R(.02f, .085f)); } for (int i = 0; i < 8; i++) FxBits.Throw(Bit.Metal, p, Rnd * 8 + Vector3.up * 4, R(.02f, .05f));
            FxMarks.Put(Random.value < .5f ? Mark.Scorch0 : Mark.Scorch1, g, n, Rnd, r * 1.7f); FxMarks.Put(Mark.Broken, g, n, Rnd, r * .75f); FxFire.Ground(g, r * .32f, R(3, 5)); if (Wet > .3f) for (int i = 0; i < 40; i++) Splash(g + new Vector3(R(-1f, 1), 0, R(-1f, 1)) * r * .7f, 2.4f);
        }

        /// A bottle of spirits breaking: glass, a low rolling flame, then a burning patch. The patch itself comes with Ev.Fire if the game raises it.
        public static void FireBomb(Vector3 p, float r)
        {
            Floor(p + Vector3.up * .5f, 2.5f, out var g, out _); FxLight.Pop(g + Vector3.up * .7f, new Color(1, .56f, .22f), 90, .5f, 16); for (int i = 0; i < 16; i++) { float a = R(0, 6.283f); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float q = R(.1f, .8f); FxDust.Emit(Puff.Lick, g + o * r * q * .4f + Vector3.up * .2f, o * r * R(.9f, 2) + Vector3.up * R(.6f, 2.2f), r * R(.32f, .55f), R(.45f, .95f), new Color(1, 1, 0, 1), R(-30, 30)); }
            for (int i = 0; i < 14; i++) FxBits.Throw(Bit.Glass, g + Vector3.up * .1f, Rnd * 3.4f + Vector3.up * 2, R(.012f, .045f)); for (int i = 0; i < 22; i++) FxDust.Emit(Puff.Ember, g + Vector3.up * .3f, Rnd * 3 + Vector3.up * 2.4f, R(.010f, .024f), R(.8f, 2), new Color(1, .50f, .16f)); FxFire.Ground(g, r * .55f, 3);
        }

        /// Cold gas let out at once: a low white roll, rime on the ground, ice standing where it was wettest.
        public static void FrostBurst(Vector3 p, float r)
        {
            Floor(p + Vector3.up * .5f, 2.5f, out var g, out var n); var c = new Color(.46f, .66f, .92f); FxLight.Pop(g + Vector3.up * .8f, new Color(.62f, .82f, 1), 60, .30f, 14); FxDust.Emit(Puff.Glow, g + Vector3.up * .4f, Vector3.zero, r * 1.3f, .12f, new Color(.55f, .78f, 1, .6f));
            for (int i = 0; i < 22; i++) { float a = i * .2856f + R(-.1f, .1f); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); c.a = R(.14f, .25f); FxDust.Emit(Puff.Frost, g + o * r * .15f + Vector3.up * R(.1f, .4f), o * r * R(.8f, 2.6f) + Vector3.up * R(0, .6f), r * R(.55f, .95f), R(1.6f, 3.6f), c); }
            for (int i = 0; i < 26; i++) FxBits.Throw(Bit.Ice, g + Vector3.up * .15f, Rnd * 4 + Vector3.up * 2.6f, R(.02f, .07f)); for (int i = 0; i < 40; i++) FxDust.Emit(Puff.Ember, g + Vector3.up * .3f, Rnd * r * 1.3f + Vector3.up * .8f, R(.004f, .009f), R(.8f, 2.4f), new Color(.55f, .75f, 1, .5f));
            for (int i = 0; i < 30; i++) { float a = i * 2.39996f, q = r * Mathf.Sqrt(i / 30f) * .92f; var at = g + new Vector3(Mathf.Cos(a) * q, 0, Mathf.Sin(a) * q); float s = R(.16f, .60f) * (1.15f - .6f * i / 30f); var lean = (Vector3.up * 1.6f + (at - g).normalized * R(.1f, 1) + Rnd * .5f).normalized; FxBits.Plant(Bit.Ice, at + lean * s * .22f, Quaternion.LookRotation(lean, Rnd), s); }
            FxMarks.Put(Mark.Frost, g, n, Rnd, r * 2.1f, 1, .95f, .5f, 9); FxMarks.Put(Mark.Frost, g, n, Rnd, r * 1.3f, 1, .8f, .35f, 8);
        }

        /// Stored charge let go: arcs that feel along the ground for a second.
        public static void ShockBurst(Vector3 p, float r)
        {
            Floor(p + Vector3.up * .5f, 2.5f, out var g, out var n); var c = new Color(.52f, .66f, 1); FxLight.Pop(g + Vector3.up * .6f, c, 120, .20f, 18); FxDust.Emit(Puff.Glow, g + Vector3.up * .3f, Vector3.zero, r * 1.1f, .10f, c); Sparks(g + Vector3.up * .2f, Vector3.up, 36, true); FxMarks.Put(Mark.Shock, g, n, Rnd, r * 1.3f); FxLines.Wave(g, r * 1.4f, .30f, new Color(.45f, .55f, .8f, .14f));
            for (int i = 0; i < 6; i++) FxDust.Emit(Puff.Smoke, g + Rnd * .3f, Rnd + Vector3.up, R(.4f, .7f), R(.8f, 1.6f), Grey(.3f, .2f)); loop.Storm(g + Vector3.up * .25f, r, 1.0f);
        }

        /// Sets a body alight for a while; calling again keeps it burning. Used for Fire hits by itself.
        public static void Burn(Body b, float seconds) { loop.Ignite(b, seconds); }
        /// What a thrown thing leaves in the air: "frag" and "shell" a thread of smoke, "wildfire" flame, "whiteout" cold, "blackout" sparks.
        public static void Trace(Transform thing, string id) { loop.Trace(thing, id); }
    }

    // Everything that happens a little later or goes on for a while. Fixed lists, no garbage.
    public class FxLoop : MonoBehaviour
    {
        // ---------- decals that land after the blood has flown ----------
        struct Due { public float at; public Mark m; public Vector3 p, n, along; public float size, stretch, fade; public bool mirror; }
        readonly Due[] due = new Due[96]; int nextDue;
        public void Later(float s, Mark m, Vector3 p, Vector3 n, Vector3 along, float size, float stretch, float fade, bool mirror) { due[nextDue] = new Due { at = Time.time + s, m = m, p = p, n = n, along = along, size = size, stretch = stretch, fade = fade, mirror = mirror }; nextDue = (nextDue + 1) % due.Length; }

        // ---------- bodies ----------
        struct Wound { public Transform t; public Vector3 from, last; public float at, size; }
        readonly List<Wound> wounds = new List<Wound>(); readonly Dictionary<Body, FxFire.Burn> burning = new Dictionary<Body, FxFire.Burn>();
        struct Jolted { public Body b; public float until, next; } readonly List<Jolted> jolted = new List<Jolted>();
        struct Vessel { public Transform t; public float until, amount, beat; } readonly List<Vessel> vessels = new List<Vessel>();
        public void Bleed(Body b, float size) { var t = b.chest ? b.chest : b.transform; wounds.Add(new Wound { t = t, from = t.position, last = t.position, at = Time.time + 1.25f, size = size }); }
        public void Gush(Transform t, float s, float k) { vessels.Add(new Vessel { t = t, until = Time.time + s, amount = k }); }
        public void Jolt(Body b, float s) { for (int i = 0; i < jolted.Count; i++) if (jolted[i].b == b) { var j = jolted[i]; j.until = Time.time + s; jolted[i] = j; return; } jolted.Add(new Jolted { b = b, until = Time.time + s }); }
        public void Ignite(Body b, float s)
        {
            if (!b) return; if (burning.TryGetValue(b, out var f) && f != null && Time.time < f.until) { f.until = Mathf.Max(f.until, Time.time + s); return; }
            var on = b.chest ? b.chest : b.transform; burning[b] = FxFire.Attach(on, Vector3.zero, b.height, s);
        }

        // ---------- thrown things ----------
        struct Thrown { public Transform t; public string id; public float acc; public Vector3 last; } readonly List<Thrown> thrown = new List<Thrown>();
        public void Trace(Transform t, string id) { thrown.Add(new Thrown { t = t, id = id, last = t.position }); }

        // ---------- charge crawling over the ground ----------
        struct Crawl { public Vector3 p; public float r, until, next; } readonly List<Crawl> storms = new List<Crawl>();
        public void Storm(Vector3 p, float r, float s) { storms.Add(new Crawl { p = p, r = r, until = Time.time + s }); }

        // ---------- shoes ----------
        struct Pond { public Vector3 p; public float r, born, grow; } readonly Pond[] ponds = new Pond[32]; int nextPond;
        struct Shoe { public Vector3 p, before; public float ink, at; public bool left; } readonly Shoe[] shoes = new Shoe[24]; int nextShoe;
        public void Puddle(Vector3 p, float r, float grow) { ponds[nextPond] = new Pond { p = p, r = r, born = Time.time, grow = grow }; nextPond = (nextPond + 1) % ponds.Length; }
        public void Tread(Vector3 p)
        {
            if (Fx.Gore <= .01f) return;
            foreach (var w in ponds)
            {   // stepping in it wets the shoe
                if (w.r <= 0) continue; float r = w.r * Mathf.Clamp01(.3f + (Time.time - w.born) / Mathf.Max(.1f, w.grow)); if ((w.p - p).sqrMagnitude > r * r) continue;
                int at = Near(p, .9f); if (at < 0) { at = nextShoe; nextShoe = (nextShoe + 1) % shoes.Length; } shoes[at] = new Shoe { p = p, before = shoes[at].ink > 0 ? shoes[at].p : p, ink = 1, at = Time.time, left = !shoes[at].left }; return;
            }
            int i = Near(p, 1.5f); if (i < 0) return; var s = shoes[i]; var d = p - s.p; d.y = 0; if (d.sqrMagnitude < .04f) return; if (s.before != s.p) d = p - s.before; d.y = 0; d.Normalize();   // measured over two steps, or the feet would turn with the hips
            if (Fx.Floor(p + Vector3.up * .3f, 1, out var g, out var n)) FxMarks.Put(Mark.Sole, g + Vector3.Cross(Vector3.up, d) * (s.left ? -.05f : .05f), n, Vector3.Cross(Vector3.up, d), .40f, 1, s.ink * .9f, 0, 0, false);
            s.ink -= .13f; s.before = s.p; s.p = p; s.at = Time.time; s.left = !s.left; if (s.ink <= .1f) s.ink = 0; shoes[i] = s;
        }
        int Near(Vector3 p, float r) { int best = -1; float q = r * r; for (int i = 0; i < shoes.Length; i++) { if (shoes[i].ink <= 0 || Time.time - shoes[i].at > 2.5f) continue; float e = (shoes[i].p - p).sqrMagnitude; if (e < q) { q = e; best = i; } } return best; }

        public void Forget() { System.Array.Clear(due, 0, due.Length); wounds.Clear(); burning.Clear(); jolted.Clear(); vessels.Clear(); thrown.Clear(); storms.Clear(); System.Array.Clear(ponds, 0, ponds.Length); System.Array.Clear(shoes, 0, shoes.Length); }

        void Update()
        { using var part_ = GameDev.Within("fxgore");
            float now = Time.time, dt = Time.deltaTime; if (dt <= 0) return; using var meter = Fx.Meter.Auto();
            for (int i = 0; i < due.Length; i++) { ref var d = ref due[i]; if (d.size <= 0 || now < d.at) continue; FxMarks.Put(d.m, d.p, d.n, d.along, d.size, d.stretch, d.fade, 0, 0, d.mirror); d.size = 0; }
            for (int i = wounds.Count - 1; i >= 0; i--)
            {
                var w = wounds[i]; if (w.t) w.last = w.t.position; wounds[i] = w; if (now < w.at) continue; var a = w.from; var b = w.last; a.y = b.y; if ((a - b).sqrMagnitude > .5f && (a - b).sqrMagnitude < 9) Fx.Smear(a, b, .30f); Fx.Pool(w.last, w.size); wounds.RemoveAt(i);
            }
            for (int i = vessels.Count - 1; i >= 0; i--) { var v = vessels[i]; if (!v.t || now > v.until) { vessels.RemoveAt(i); continue; } v.beat -= dt; if (v.beat <= 0) { v.beat = .20f; float left = Mathf.Clamp01((v.until - now) * .8f); Fx.Blood(v.t.position, v.t.forward + Vector3.up * .3f, .8f * v.amount * left); } vessels[i] = v; }
            for (int i = jolted.Count - 1; i >= 0; i--) { var j = jolted[i]; if (!j.b || now > j.until) { jolted.RemoveAt(i); continue; } if (now >= j.next) { j.next = now + Random.Range(.03f, .08f); Jolts(j.b); } jolted[i] = j; }
            for (int i = storms.Count - 1; i >= 0; i--) { var s = storms[i]; if (now > s.until) { storms.RemoveAt(i); continue; } if (now >= s.next) { s.next = now + Random.Range(.03f, .07f); Crawls(s); } storms[i] = s; }
            for (int i = thrown.Count - 1; i >= 0; i--) { var t = thrown[i]; if (!t.t || !t.t.gameObject.activeInHierarchy) { thrown.RemoveAt(i); continue; } t.acc += dt; Follow(ref t); thrown[i] = t; }
            if (burning.Count > 60) burning.Clear();
        }

        static readonly Color Blue = new Color(.52f, .66f, 1);
        static void Jolts(Body b)
        {
            var c = b.chest ? b.chest.position : b.transform.position + Vector3.up; float h = b.height; Vector3 A() => c + Vector3.Scale(Random.insideUnitSphere, new Vector3(.22f, .42f, .22f) * h); var p = A(); FxLines.Arc(p, A(), .08f, .005f, 1.6f, 1, Blue); if (Random.value < .3f) { FxLight.Pop(p, Blue, 5, .09f, 7); FxDust.Emit(Puff.Spark, p, Random.insideUnitSphere * 5, .008f, .3f, Blue); }
        }
        static void Crawls(Crawl s)
        {
            float a = Random.value * 6.283f, q = s.r * Random.Range(.35f, 1); var to = s.p + new Vector3(Mathf.Cos(a) * q, .2f, Mathf.Sin(a) * q); if (Fx.Floor(to + Vector3.up * .4f, 2, out var g, out _)) to = g + Vector3.up * .03f;
            var from = Random.value < .6f ? s.p : s.p + new Vector3(Mathf.Cos(a + .5f) * q * .5f, -.1f, Mathf.Sin(a + .5f) * q * .5f); FxLines.Arc(from, to, .12f, .009f, 1.2f, 3, Blue); FxLight.Pop((from + to) * .5f + Vector3.up * .3f, Blue, Random.Range(8f, 26f), .10f, 12); for (int i = 0; i < 3; i++) FxDust.Emit(Puff.Spark, to, new Vector3(Random.Range(-2f, 2), Random.Range(1f, 4), Random.Range(-2f, 2)), .008f, .35f, Blue);
        }
        static void Follow(ref Thrown t)
        {
            var p = t.t.position; var v = (p - t.last) / Mathf.Max(Time.deltaTime, .001f);
            switch (t.id)
            {
                case "wildfire": while (t.acc > .035f) { t.acc -= .035f; FxDust.Emit(Puff.Lick, t.t.TransformPoint(0, .21f, .03f), v * .25f + Vector3.up * .6f, Random.Range(.13f, .22f), Random.Range(.25f, .42f), new Color(1, 1, 0, 1), Random.Range(-30f, 30f)); } FxLight.Hold(3, p + Vector3.up * .25f, new Color(1, .52f, .18f), 1.4f, 6); break;
                case "whiteout": while (t.acc > .05f) { t.acc -= .05f; FxDust.Emit(Puff.Frost, p, v * .12f, .18f, .8f, new Color(.80f, .88f, .96f, .20f)); } break;
                case "blackout": while (t.acc > .06f) { t.acc -= .06f; FxLines.Arc(p, p + Random.insideUnitSphere * .22f, .07f, .004f, 1.6f, 0, Blue); if (Random.value < .3f) FxLight.Pop(p, Blue, 2.4f, .08f, 5); } break;
                default: while (t.acc > .03f) { t.acc -= .03f; FxDust.Emit(Puff.Smoke, Vector3.Lerp(p, t.last, Random.value), Random.insideUnitSphere * .15f, t.id == "shell" ? .16f : .09f, Random.Range(.5f, 1.1f), new Color(.55f, .55f, .55f, t.id == "shell" ? .22f : .13f)); } break;
            }
            t.last = p;
        }
    }
}

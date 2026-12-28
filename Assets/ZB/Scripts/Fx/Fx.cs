using UnityEngine;

// The front door of all effects. It listens to Ev, and the game may also call the small functions here directly.
//   Fx.Gore 0..1        how much blood; 0 removes it
//   Fx.Blood, Fx.Pool, Fx.Gush, Fx.Smear       Fx.Surface, Fx.Sparks, Fx.Dust
//   Fx.Explode, Fx.FireBomb, Fx.FrostBurst, Fx.ShockBurst     Fx.Burn(body), Fx.Trace(thrown thing)
//   Fx.Clear()          wipe everything, for a new run
// The parts: FxDust (particles), FxLines (flashes, tracers, arcs, blades), FxMarks (decals), FxBits (debris), FxFire, FxLight, FxScreen.
namespace ZB
{
    public static partial class Fx
    {
        public static float Gore = 1;
        /// What all effect scripts cost, for the profiler: marker "ZB.Fx".
        public static readonly Unity.Profiling.ProfilerMarker Meter = new Unity.Profiling.ProfilerMarker("ZB.Fx");
        static FxLoop loop;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Plug()
        {
            Ev.Shot -= Shot; Ev.Shot += Shot; Ev.Tracer -= Tracer; Ev.Tracer += Tracer; Ev.Impact -= Impact; Ev.Impact += Impact; Ev.FoeHit -= FoeHit; Ev.FoeHit += FoeHit; Ev.FoeDied -= FoeDied; Ev.FoeDied += FoeDied;
            Ev.HeroHurt -= HeroHurt; Ev.HeroHurt += HeroHurt; Ev.Blast -= Blast; Ev.Blast += Blast; Ev.Fire -= Burning; Ev.Fire += Burning; Ev.Swing -= Swing; Ev.Swing += Swing; Ev.Step -= Step; Ev.Step += Step; Ev.Focus -= FxScreen.Focus; Ev.Focus += FxScreen.Focus; Ev.Broke -= Broke; Ev.Broke += Broke;
            var g = new GameObject("fx"); Object.DontDestroyOnLoad(g); loop = g.AddComponent<FxLoop>(); var t = g.transform;
            FxLight.Begin(t); FxDust.Begin(t); FxLines.Begin(t); FxMarks.Begin(t); FxBits.Begin(t); FxFire.Begin(t); FxScreen.Begin(t);
        }

        public static void Clear() { FxDust.Clear(); FxLines.Clear(); FxMarks.Clear(); FxBits.Clear(); FxFire.Clear(); FxScreen.Clear(); loop.Forget(); }

        // ---------- small helpers ----------
        static float R(float a, float b) { return Random.Range(a, b); }
        static Vector3 Rnd { get { return Random.insideUnitSphere; } }
        static Color Grey(float v, float a) { return new Color(v, v, v, a); }
        static float Wet { get { return Town.I ? Town.I.wet : 1; } }

        /// The ground below a point. False if there is none within reach.
        public static bool Floor(Vector3 p, float reach, out Vector3 point, out Vector3 normal)
        {
            if (Physics.Raycast(p, Vector3.down, out var h, reach, Layer.Solid, QueryTriggerInteraction.Ignore)) { point = h.point; normal = h.normal; return true; }
            if (Town.I) { float y = Town.I.Height(p); if (y <= p.y + .1f && p.y - y < reach) { point = new Vector3(p.x, y, p.z); normal = Vector3.up; return true; } }
            point = p; normal = Vector3.up; return false;
        }
        static Vector3 Cone(Vector3 d, float spread) { return (d + Random.insideUnitSphere * spread).normalized; }

        // ---------- shots ----------
        static string lastShot = ""; static float lastAt; static int flameCount;
        struct Bang { public float size, light; public int form, smoke, sparks; }
        static Bang BangOf(string id)
        {
            switch (id)
            {
                case "shotgun": return new Bang { size = 1.35f, light = 34, form = 2, smoke = 4, sparks = 9 };
                case "smg": return new Bang { size = .55f, light = 11, form = 1, smoke = 1, sparks = 1 };
                case "revolver": return new Bang { size = 1.10f, light = 30, form = 3, smoke = 3, sparks = 5 };
                case "marksman": return new Bang { size = 1.30f, light = 36, form = 0, smoke = 3, sparks = 3 };
                case "launcher": return new Bang { size = .50f, light = 12, form = 1, smoke = 6, sparks = 2 };
                default: return new Bang { size = .85f, light = 19, form = 0, smoke = 1, sparks = 2 };
            }
        }

        static void Shot(string id, Vector3 p, Vector3 d)
        {
            lastShot = id; lastAt = Time.time; if (Armoury.Melee(id)) return; d.Normalize();
            if (id == "flame") { Flame(p, d); return; }
            if (id == "arc") { FxLight.Pop(p + d * .2f, new Color(.50f, .66f, 1), 16, .16f, 13); FxDust.Emit(Puff.Glow, p, Vector3.zero, .55f, .09f, new Color(.45f, .60f, 1)); for (int i = 0; i < 3; i++) FxLines.Arc(p, p + Cone(d, 1.1f) * R(.10f, .28f), .10f, .004f, 1.2f, 0, new Color(.55f, .68f, 1)); return; }
            var b = BangOf(id); float k = R(.80f, 1.15f);
            FxLines.Muzzle(p, d, b.size * k, b.form, new Color(1, 1, 1, R(.8f, 1))); FxLight.Pop(p + d * .35f + Vector3.up * .05f, new Color(1, .66f, .34f), b.light * k, .075f, 16); FxDust.Emit(Puff.Glow, p + d * .06f, Vector3.zero, b.size * .9f, .05f, new Color(1, .55f, .22f, .35f));
            for (int i = 0; i < b.smoke; i++) FxDust.Emit(Puff.Smoke, p + d * R(.05f, .3f), d * R(1.2f, 4.5f) + Vector3.up * R(.1f, .5f) + Rnd * .4f, R(.22f, .42f) * b.size, R(.9f, 2.0f), Grey(.62f, R(.13f, .24f)));
            for (int i = 0; i < b.sparks; i++) FxDust.Emit(Puff.Spark, p, Cone(d, .30f) * R(6, 20), R(.006f, .012f), R(.05f, .16f), new Color(1, .62f, .25f));
            if (b.light > 28 && Floor(p, 2.2f, out var g, out _)) { for (int i = 0; i < 3; i++) FxDust.Emit(Puff.Smoke, g + new Vector3(R(-.4f, .4f), .05f, R(-.4f, .4f)) + d * .5f, d * R(.4f, 1.4f) + Rnd * .5f, R(.3f, .55f), R(.6f, 1.2f), Grey(.45f, .12f)); if (Wet > .3f) for (int i = 0; i < 8; i++) Splash(g + d * R(.2f, 1.2f) + Rnd * .5f, .6f); }
        }

        /// The jet of the flamethrower; one call per shot event, about fifteen a second.
        public static void Flame(Vector3 p, Vector3 d)
        {
            flameCount++; float w = R(.8f, 1.2f);
            FxLines.Muzzle(p - d * .02f, d, .75f * w, 2, new Color(.55f, .75f, 1, .55f)); FxDust.Emit(Puff.Lick, p + d * .10f, d * R(15, 18), .20f, .20f, new Color(1, 1, .82f, .9f), Turn(d));
            for (int i = 0; i < 6; i++) FxDust.Emit(Puff.Lick, p + d * (.04f + i * .17f + R(0, .12f)), Cone(d, .075f) * R(11.5f, 16) + Vector3.up * R(.0f, .5f), R(.8f, 1.2f) * (.20f + i * .13f), R(.42f, .82f), new Color(R(.75f, 1), 1, R(0, .3f), 1), Turn(d) + R(-30, 30));
            if (flameCount % 2 == 0) FxDust.Emit(Puff.Ember, p + d * R(.5f, 3), Cone(d, .25f) * R(3, 9) + Vector3.up * R(.3f, 1.6f), R(.010f, .022f), R(.6f, 1.6f), new Color(1, .50f, .16f));
            if (flameCount % 3 == 0) FxDust.Emit(Puff.Plume, p + d * R(3.5f, 6) + Vector3.up * .8f, d * 1.5f + Vector3.up * R(.8f, 1.5f), R(.8f, 1.4f), R(1.6f, 2.8f), Grey(.08f, .20f), R(-20, 20));
            float reach = 5.5f; bool hit = Physics.Raycast(p, d, out var h, 7, Layer.Solid, QueryTriggerInteraction.Ignore); if (hit) reach = Mathf.Min(reach, h.distance);
            float t = Time.time * 24, f = .85f + .3f * Mathf.PerlinNoise(t, 3); FxLight.Hold(4, p + d * Mathf.Min(1.1f, reach * .5f), new Color(1, .52f, .20f), 7 * f, 9); FxLight.Hold(5, p + d * Mathf.Max(.4f, reach * .75f) + Vector3.up * .3f, new Color(1, .44f, .13f), 6.5f * f, 12);
            // where it strikes, burning fuel spreads and sometimes stays
            if (hit && flameCount % 2 == 0) { var side = Vector3.ProjectOnPlane(d, h.normal) + Rnd * .8f; FxDust.Emit(Puff.Lick, h.point + h.normal * .12f, side * R(1, 3) + Vector3.up * .8f, R(.6f, 1.1f), R(.35f, .6f), new Color(1, 1, 0, 1)); }
            if (flameCount % 7 == 0) { var at = hit ? h.point : p + Cone(d, .16f) * R(3.2f, 6); if (Floor(at + Vector3.up * .5f, 4, out var g, out _)) FxFire.Ground(g, R(.25f, .45f), R(1.6f, 3)); }
        }
        // turns a flame sheet so that its rising end points down the stream as seen on screen
        static float Turn(Vector3 d) { var c = Camera.main; if (!c) return 0; var v = c.transform.InverseTransformDirection(d); return Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg; }

        static void Tracer(Vector3 a, Vector3 b, Vector3 d)
        {
            string id = Time.time - lastAt < .06f ? lastShot : "";
            switch (id)
            {
                case "flame": case "launcher": return;
                case "arc": Bolt(a, b); return;
                case "shotgun": FxLines.Tracer(a, b, new Color(1, .60f, .28f, .55f), .008f, 1.6f, 170); return;
                case "marksman": FxLines.Tracer(a, b, new Color(1, .80f, .52f, 1), .014f, 9, 340); for (int i = 0; i < 5; i++) FxDust.Emit(Puff.Smoke, Vector3.Lerp(a, b, R(.02f, .35f)), Rnd * .12f, .14f, R(.5f, .9f), Grey(.7f, .10f)); return;
                case "smg": if (Random.value < .6f) FxLines.Tracer(a, b, new Color(1, .66f, .34f, .7f), .008f, 2.2f, 200); return;
                default: FxLines.Tracer(a, b, new Color(1, .70f, .38f, .85f), .011f, 3.6f, 240); return;
            }
        }
        /// Lightning between two points, with a flicker of light at both ends and in the middle.
        public static void Bolt(Vector3 a, Vector3 b)
        {
            var c = new Color(.50f, .64f, 1); FxLines.Arc(a, b, .22f, .020f, .8f, 5, c); FxLines.Arc(a, b, .14f, .009f, 1.7f, 2, c * .8f); FxLight.Pop((a + b) * .5f, c, 13, .15f, 14); FxLight.Pop(b, c, 14, .22f, 10); FxDust.Emit(Puff.Glow, b, Vector3.zero, .7f, .12f, c); Sparks(b, (a - b).normalized, 8, true);
        }

        // ---------- impacts ----------
        static void Impact(Vector3 p, Vector3 n, Vector3 d, Surf s, Dmg type)
        {
            switch (type)
            {
                case Dmg.Fire: if (Random.value < .3f) FxDust.Emit(Puff.Lick, p + n * .1f, n * .5f + Vector3.up, R(.3f, .5f), R(.3f, .5f), new Color(1, 1, 0, 1), R(-20, 20)); return;
                case Dmg.Shock: Sparks(p, n, 10, true); FxMarks.Put(Mark.Shock, p, n, Rnd, .7f, 1, .8f); return;
                case Dmg.Frost: FxDust.Emit(Puff.Frost, p, n * .6f, .4f, .9f, new Color(.80f, .88f, .95f, .3f)); FxMarks.Put(Mark.Frost, p, n, Rnd, .6f, 1, .7f, 0, 6); return;
                case Dmg.Blade: Cut(p, n, d, s); return;
                case Dmg.Blunt: Smash(p, n, d, s); return;
                default: Surface(p, n, d, s, type == Dmg.Pellet ? .68f : 1); return;
            }
        }

        /// A bullet arriving. k scales it: 1 a rifle round, .7 a pellet.
        public static void Surface(Vector3 p, Vector3 n, Vector3 d, Surf s, float k = 1)
        {
            d.Normalize(); var back = Vector3.Reflect(d, n); var off = (n + back * .6f).normalized; var side = Rnd;
            switch (s)
            {
                case Surf.Asphalt: Dust(p, off, k, new Color(.30f, .29f, .28f), .32f, 3); Chips(Bit.Stone, p, off, (int)(5 * k + 1), .013f); Sparks(p, back, (int)(4 * k)); FxMarks.Put(Mark.Asphalt, p, n, side, .55f * k); break;
                case Surf.Stone: Dust(p, off, k * 1.15f, new Color(.50f, .48f, .44f), .38f, 4); Chips(Bit.Stone, p, off, (int)(6 * k + 1), .016f); Sparks(p, back, (int)(5 * k)); FxMarks.Put(Random.value < .5f ? Mark.Stone : Mark.Chip, p, n, side, .50f * k); break;
                case Surf.Plaster: Dust(p, off, k * 1.5f, new Color(.62f, .58f, .50f), .48f, 6); Chips(Bit.Stone, p, off, (int)(7 * k + 1), .015f); FxMarks.Put(Mark.Plaster, p, n, side, R(.42f, .66f) * k); break;
                case Surf.Wood: Dust(p, off, k * .8f, new Color(.36f, .27f, .18f), .26f, 2); for (int i = 0; i < 6 * k; i++) FxBits.Throw(Bit.Wood, p + n * .02f, Cone(off, .7f) * R(1.5f, 5), R(.03f, .09f), new Vector3(.35f, .35f, 1)); FxMarks.Put(Mark.Wood, p, n, Vector3.Cross(Vector3.up, n) + Rnd * .05f, .34f * k); break;
                case Surf.Metal: Sparks(p, back, (int)(16 * k)); FxLight.Pop(p + n * .1f, new Color(1, .68f, .34f), 2.6f * k, .06f, 5); FxDust.Emit(Puff.Smoke, p, n * .5f, .12f, .5f, Grey(.4f, .2f)); FxMarks.Put(Mark.Metal, p, n, side, .20f * k); break;
                case Surf.Glass: for (int i = 0; i < 9 * k; i++) FxBits.Throw(Bit.Glass, p + n * .02f, Cone(i % 3 == 0 ? d : off, .8f) * R(1, 4), R(.008f, .035f)); Dust(p, off, k * .6f, new Color(.75f, .80f, .82f), .22f, 2); for (int i = 0; i < 6; i++) FxDust.Emit(Puff.Water, p, Cone(off, .7f) * R(1, 4), R(.004f, .009f), R(.3f, .6f), new Color(.85f, .92f, .95f)); FxMarks.Put(Mark.Glass, p, n, side, R(.4f, .7f) * k); break;
                case Surf.Dirt: Dust(p, off, k * 1.1f, new Color(.22f, .17f, .12f), .42f, 3); for (int i = 0; i < 7 * k; i++) FxBits.Throw(Bit.Stone, p + n * .02f, Cone(off + Vector3.up, .6f) * R(1, 3.6f), R(.006f, .020f)); FxMarks.Put(Mark.Dirt, p, n, side, .42f * k); break;
                case Surf.Water: for (int i = 0; i < 16 * k; i++) FxDust.Emit(Puff.Water, p, new Vector3(R(-.8f, .8f), R(2, 4.4f), R(-.8f, .8f)), R(.007f, .018f), R(.4f, .8f), new Color(.70f, .76f, .80f, .8f)); FxDust.Emit(Puff.Frost, p, Vector3.up * 1.6f, .35f, .5f, new Color(.7f, .75f, .8f, .22f)); break;
                case Surf.Cloth: Dust(p, off, k * .7f, new Color(.40f, .37f, .33f), .24f, 2); break;
                case Surf.Flesh: Blood(p, d, .5f * k); break;
            }
            if (n.y > .6f && Wet > .3f && s != Surf.Dirt && s != Surf.Cloth) for (int i = 0; i < 7 * k; i++) Splash(p, 1.3f);
        }

        static void Splash(Vector3 p, float k) { FxDust.Emit(Puff.Water, p + Vector3.up * .02f, new Vector3(R(-.9f, .9f), R(.8f, 2.4f), R(-.9f, .9f)) * k, R(.004f, .010f), R(.25f, .5f), new Color(.70f, .76f, .80f, .7f)); }

        /// A puff thrown off a surface, first a jet, then a cloud that hangs.
        public static void Dust(Vector3 p, Vector3 d, float k, Color c, float alpha, int n)
        {
            for (int i = 0; i < n; i++) { float f = (float)i / n; c.a = alpha * R(.6f, 1); FxDust.Emit(Puff.Smoke, p + d * .04f, Cone(d, .28f) * R(1, 4.6f) * (1 - f * .6f) * Mathf.Sqrt(k), R(.16f, .34f) * k * (1 + f), R(.6f, 1.7f), c); }
        }
        static void Chips(Bit b, Vector3 p, Vector3 d, int n, float size) { for (int i = 0; i < n; i++) FxBits.Throw(b, p + d * .03f, Cone(d, .75f) * R(1.4f, 5.5f) + Vector3.up * R(0, 1.4f), size * R(.4f, 1.5f)); }

        public static void Sparks(Vector3 p, Vector3 d, int n, bool blue = false)
        {
            var c = blue ? new Color(.60f, .74f, 1) : new Color(1, .64f, .28f); for (int i = 0; i < n; i++) FxDust.Emit(Puff.Spark, p, Cone(d, .85f) * R(2, 11), R(.005f, .013f), R(.12f, .55f), c);
            if (n > 6) FxDust.Emit(Puff.Glow, p, Vector3.zero, .22f, .06f, c);
        }
        static void Cut(Vector3 p, Vector3 n, Vector3 d, Surf s)
        {
            bool hard = s == Surf.Metal || s == Surf.Stone || s == Surf.Asphalt; if (hard) { Sparks(p, (n + d.normalized * .8f).normalized, 18); FxLight.Pop(p + n * .1f, new Color(1, .70f, .38f), 3.4f, .07f, 5); }
            if (s == Surf.Wood) for (int i = 0; i < 9; i++) FxBits.Throw(Bit.Wood, p, Cone(n + d.normalized * .5f, .6f) * R(1.5f, 4.5f), R(.04f, .12f), new Vector3(.35f, .35f, 1));
            if (s == Surf.Glass) { Surface(p, n, d, s, 1.4f); return; }
            if (s != Surf.Metal) Dust(p, n, .7f, s == Surf.Wood ? new Color(.36f, .27f, .18f) : new Color(.45f, .43f, .40f), .24f, 2); FxMarks.Put(Mark.Slash, p, n, Vector3.ProjectOnPlane(d, n), .34f, 2.4f);
        }
        static void Smash(Vector3 p, Vector3 n, Vector3 d, Surf s)
        {
            Surface(p, n, d, s, 1.5f); Chips(Bit.Stone, p, n, 8, .024f); Dust(p, n, 1.6f, new Color(.42f, .40f, .37f), .32f, 5); if (s == Surf.Stone || s == Surf.Asphalt || s == Surf.Plaster) FxMarks.Put(Mark.Broken, p, n, Rnd, R(.7f, 1.1f));
        }
        /// The hammer brought down on the street: cracks, a skirt of dust, chips jumping.
        public static void Slam(Vector3 p, float r)
        {
            FxMarks.Put(Mark.Broken, p, Vector3.up, Rnd, r * 1.5f); FxLines.Wave(p, r * 1.3f, .40f, new Color(.40f, .38f, .35f, .55f)); for (int i = 0; i < 16; i++) { float a = i * .3927f; var o = new Vector3(Mathf.Cos(a), .12f, Mathf.Sin(a)); FxDust.Emit(Puff.Smoke, p + o * r * .25f, o * r * R(2, 3.4f), R(.4f, .7f), R(.7f, 1.5f), new Color(.38f, .36f, .33f, .26f)); }
            Chips(Bit.Stone, p, Vector3.up, 18, .028f); if (Wet > .3f) for (int i = 0; i < 26; i++) Splash(p + new Vector3(R(-.5f, .5f), 0, R(-.5f, .5f)) * r, 1.8f);
        }

        /// A piece of the town giving way.
        static void Broke(Vector3 p, Surf s, float size)
        {
            float k = Mathf.Clamp(size, .3f, 6); var c = s == Surf.Wood ? new Color(.34f, .27f, .19f) : s == Surf.Metal ? new Color(.26f, .25f, .24f) : s == Surf.Glass ? new Color(.60f, .64f, .66f) : new Color(.52f, .49f, .43f); int n = (int)(5 + k * 5);
            for (int i = 0; i < n; i++) { c.a = R(.18f, .36f); FxDust.Emit(Puff.Smoke, p + Rnd * k * .4f, Rnd * R(.6f, 2.4f) + Vector3.up * .4f, R(.5f, 1.1f) * Mathf.Sqrt(k), R(1.2f, 3), c); }
            var b = s == Surf.Wood ? Bit.Wood : s == Surf.Glass ? Bit.Glass : s == Surf.Metal ? Bit.Metal : Bit.Stone; for (int i = 0; i < n * 2; i++) FxBits.Throw(b, p + Rnd * k * .3f, Rnd * 3.4f + Vector3.up * 2, R(.02f, .07f) * (s == Surf.Wood ? 3 : 1), s == Surf.Wood ? new Vector3(.35f, .35f, 1) : Vector3.one);
            if (s == Surf.Metal) Sparks(p, Vector3.up, 14);
        }

        // ---------- blades ----------
        static readonly System.Collections.Generic.Dictionary<string, float> swinging = new System.Collections.Generic.Dictionary<string, float>();
        static void Swing(string id, Vector3 p, float weight) { swinging[id] = Time.time + .30f + .25f * weight; }
        /// True while a melee weapon should draw its path; Gun asks.
        public static bool Swinging(string id) { return swinging.TryGetValue(id, out var t) && Time.time < t; }

        // ---------- the hero ----------
        static void HeroHurt(Hit h) { FxScreen.Hurt(h.amount / Mathf.Max(1, Run.healthMax)); if (h.type == Dmg.Bullet || h.type == Dmg.Blade || h.type == Dmg.Blunt) Blood(h.point, h.dir, .35f); }

        // ---------- feet ----------
        static void Step(Surf s, Vector3 p, float loud)
        {
            if (Wet > .3f && s != Surf.Dirt && loud > .25f) for (int i = 0; i < 2 + loud * 5; i++) Splash(p + new Vector3(R(-.06f, .06f), 0, R(-.06f, .06f)), .55f + loud * .5f);
            else if (loud > .5f) FxDust.Emit(Puff.Smoke, p + Vector3.up * .04f, Rnd * .4f, R(.2f, .35f), R(.5f, .9f), new Color(.35f, .32f, .28f, .12f)); loop.Tread(p);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

// The Bloom Mother, mistress of Les Serres. The Warden presses, the Dredger pulls and floods: she takes the ground away.
//   Roots   come up where you are heading, and stay a while: change your mind. Walls do not stop them.
//   Seeds   a fan of pods that lie a moment, burst, and leave sap that holds the feet.
//   Brood   both hands in the soil: the garden's dead rise round her, never more than four.
//   Sweep   the long arm, for whoever comes too close.
//   Dive    whoever stays away or out of the picture: she sinks, and comes up where the flower shows.
// The cage stops little and the bark nearly everything: shoot at the heart from the front. At half health the cage bursts, the heart is bare,
// blows come in pairs, roots three in a row, and after each pair she is spent for a moment.
namespace ZB.Play
{
    public sealed class Bloom : Boss
    {
        enum Step { Arrive, Stalk, Roots, Seeds, Brood, Sweep, Sink, Under, Rise, Rest, Crack }
        const float Claw = 1.65f, Arm = 5.2f, Wide = 112, Maw = 2.7f, Reach = 16;
        Step step, last; int count, chain, pair, beat; float whole, away, diveWait, barked; Vector3 spot; bool under; readonly List<Foe> brood = new List<Foe>(6); readonly object seeds = new object(); readonly List<Vector3> beds = new List<Vector3>(8);
        ZB.Cast.BloomMother Rig => (body as ZB.Cast.FoeBody)?.bloom;

        protected override bool Idle => step == Step.Stalk; protected override string Ram => "sweep";
        public override bool Untouchable => step == Step.Arrive || step == Step.Crack || step == Step.Under || step == Step.Rise || step == Step.Sink && t < .5f;

        // ---------- what the tests ask ----------
        static readonly string[] moves = { "roots", "seeds", "brood", "sweep", "rise" }; static readonly int[] thrown = new int[5], landed = new int[5]; static float began, broke, hurtBefore; public static string report = "";
        void Threw(int m, bool caught) { thrown[m]++; if (caught && (m == 1 || m == 2 || Hero.I.LastHurtLanded)) landed[m]++; }
        static void Report(string how)
        {
            report = how + " after " + (Time.time - began).ToString("0") + " s, cage closed for " + ((broke > 0 ? broke : Time.time) - began).ToString("0") + " s, hero hurt " + (Match.damageTaken - hurtBefore).ToString("0") + ";"; for (int i = 0; i < 5; i++) report += " " + moves[i] + " " + landed[i] + "/" + thrown[i]; Debug.Log("BLOOM wave " + Run.wave + " " + Run.view + " " + report);
        }

        public override void Begin(FoeKind k, int seed, Vector3 at, float healthScale)
        {
            base.Begin(k, seed, at, healthScale); step = Step.Arrive; last = Step.Rest; t = 3.2f; body.Act("arrive", 5.6f / t); count = chain = beat = 0; pair = 2; away = barked = 0; diveWait = 5; brood.Clear(); beds.Clear(); under = false; agent.baseOffset = 0;
            began = Time.time + t; broke = 0; hurtBefore = Match.damageTaken; for (int i = 0; i < 5; i++) thrown[i] = landed[i] = 0; BloomGround.Ready();
        }

        public override void Think()
        {
            sees = Geo.Clear(pos + Vector3.up * 2.6f, Hero.I.Chest); if (siege == 1) Go(SiegeFoot); else if (siege == 0 && step == Step.Stalk) Go(Hero.I.Pos);
        }

        protected override void Act(float dt)
        {
            t -= dt; diveWait -= dt; Run.bossHealth = Mathf.Max(0, health); if (!under) Tread(2.2f); if (Besiege(dt)) return;
            var to = Geo.FlatDir(pos, Hero.I.Pos, face); float d = Geo.FlatDistance(pos, Hero.I.Pos);
            switch (step)
            {
                case Step.Arrive: if (t <= 0) Stalk(.6f); break;
                case Step.Stalk:
                    Turn(to, 74); away = d > 12.5f || !Shown || !sees && d > 7 ? away + dt : Mathf.Max(0, away - dt * 2);
                    wantSpeed = d < 4.4f ? .2f : d > 9 || !Shown ? kind.rush : kind.speed * (Raging ? 1.25f : 1); if (t <= 0) Choose(d); break;
                case Step.Roots: Turn(to, 46); if (t > .55f && Bed(Heading(t), out var next)) { spot = Vector3.MoveTowards(spot, next, 3.2f * dt); Tells.Aim(this, spot, Vector3.forward); } if (t <= 0) Rooted(); break;
                case Step.Seeds: if (t <= 0) Sown(); break;
                case Step.Brood: if (beat < 3 && whole - t >= whole * (.45f + .15f * beat)) Heave(); if (t <= whole * .1f) Done(); break;
                case Step.Sweep: if (t > .3f) { Turn(to, 46); Tells.Aim(this, pos, face); } if (t <= 0) { Threw(3, Sweeps(Arm, Wide, "chain")); Done(); } break;
                case Step.Sink: if (t <= 0) { step = Step.Under; under = true; t = .35f; agent.baseOffset = -6; } break;
                case Step.Under: if (t <= 0) Surface(); break;
                case Step.Rise: Turn(to, 74); if (t <= 0) Surfaced(); break;
                case Step.Rest: if (!open) Turn(to, 30); if (t <= 0) Stalk(cracked ? .15f : returned ? .25f : .4f); break;
                case Step.Crack: if (t <= 0) Stalk(.2f); break;
            }
        }
        // She turns like something with six feet, and what the marks say is where she really looks.
        void Turn(Vector3 way, float degrees) { face = Vector3.RotateTowards(face, way, degrees * Mathf.Deg2Rad * Time.deltaTime, 0); }

        // Is she in the picture? From above nothing may come from outside it; over the shoulder her roots are always seen, they rise where one is going.
        bool Shown { get { if (Run.view != View.Top) return true; var v = Cams.cam.WorldToViewportPoint(pos + Vector3.up * 2); return v.x > .03f && v.x < .97f && v.y > .02f && v.y < 1.02f; } }
        static bool Watched(Vector3 p) { var v = Cams.cam.WorldToViewportPoint(p + Vector3.up); return v.z > 0 && v.x > .06f && v.x < .94f && v.y > .06f && v.y < .94f; }

        // ---------- choosing ----------
        void Stalk(float seconds) { open = false; step = Step.Stalk; t = seconds; mind = Mind.Hunt; }
        void Done()
        {
            last = step; Tells.Cancel(this); if (cracked && --pair <= 0) { Spent(returned ? 1.8f : 2.1f); return; }
            open = false; step = Step.Rest; t = cracked ? .2f : returned ? .7f : 1; mind = Mind.Recover;
        }
        void Spent(float seconds)
        {
            pair = 2; step = Step.Rest; t = seconds; open = true; mind = Mind.Recover; body.Act("reel", 3.4f / (seconds + .3f)); Ev.Voice(body, "pain");
            if (!taught) { taught = true; Ev.Note("She is spent||Elle est à bout", "Now, at the heart||Maintenant, au cœur"); }
        }

        void Choose(float d)
        {
            if (diveWait <= 0 && away > (Raging ? 1.2f : 2)) { Dive(); return; }
            if (!Shown || d > Reach) { t = .2f; return; }                                    // walk, or dive when the time comes
            count++; for (int i = brood.Count - 1; i >= 0; i--) if (!brood[i] || !brood[i].Alive) brood.RemoveAt(i);
            if (d < Arm - .5f && last != Step.Sweep) { step = Step.Sweep; Tell("sweep", Raging ? .95f : 1.08f); Tells.Fan(this, pos, face, Arm, Wide, t); return; }
            int turn = count % 5; if (turn == 3 && last != Step.Brood && brood.Count < 3 && Horde.alive.Count < 11) { Brood(); return; }
            if ((turn == 2 || turn == 4 || last == Step.Roots && cracked) && sees && last != Step.Seeds) { Sow(); return; }
            Root(Raging ? .95f : 1.1f, cracked ? 2 : returned ? 1 : 0);
        }

        // Ground the hero can stand on and she can reach from below. No bed, no blow.
        bool Bed(Vector3 p, out Vector3 at) { return Nav.Sample(p, out at, 1.1f) && Mathf.Abs(at.y - pos.y) < 1.5f && Geo.FlatDistance(at, pos) < Reach + 3 && !Combat.Damp(at); }
        static Vector3 Heading(float seconds) { var h = Hero.I; return h.Pos + Vector3.ClampMagnitude(Geo.Flat(h.velocity) * (seconds * .75f), 4); }

        // For looking at one thing at a time.
        public void Force(string what)
        {
            Tells.Cancel(this); switch (what) { case "roots": Root(1.1f, 0); break; case "three": Root(.95f, 2); break; case "seeds": Sow(); break; case "brood": Brood(); break; case "sweep": step = Step.Sweep; Tell("sweep", 1.08f); Tells.Fan(this, pos, face, Arm, Wide, t); break; case "dive": Dive(); break; case "spent": Spent(3); break; case "stalk": Stalk(9); break; }
        }

        // ---------- the roots ----------
        void Root(float seconds, int more)
        {
            if (!Bed(Heading(seconds), out spot) && !Bed(Hero.I.Pos, out spot)) { Stalk(.4f); return; }
            step = Step.Roots; chain = more; Tell("roots", seconds); Tells.Disc(this, spot, Claw, t);
        }
        void Rooted()
        {
            Tells.Cancel(this); float stay = Raging ? 4.5f : 3.4f; ZB.Cast.BloomMother.Erupt(spot, stay, .9f); Threw(0, Slam(spot, Claw, damage)); BloomGround.Thorn(spot, stay); Ev.Blast(spot, 1.3f, Dmg.Blunt); Cams.Bump(spot, 4, .5f);
            if (chain > 0) Root(.9f, chain - 1); else Done();
        }

        // ---------- the seeds ----------
        void Sow()
        {
            step = Step.Seeds; Tell("seeds", Raging ? 1 : 1.15f); var aim = Heading(.9f); face = Geo.FlatDir(pos, aim, face); int n = Raging ? 7 : 5; float d = Mathf.Clamp(Geo.FlatDistance(pos, aim), 5, 13), apart = Mathf.Min(27, 3.8f / d * Mathf.Rad2Deg); beds.Clear();
            for (int i = 0; i < n; i++) { var p = pos + Geo.FromYaw(Geo.Yaw(face) + (i - (n - 1) / 2f) * apart) * (d + (i % 2 == 0 ? -.4f : 1.9f)); if (!Bed(p, out p)) continue; beds.Add(p); Tells.Disc(seeds, p, BloomGround.Burst, t + BloomGround.Flight + BloomGround.Fuse); }
        }
        void Sown()
        {
            for (int i = 0; i < beds.Count; i++) { Vector3 from = pos + face * 1.4f + Vector3.up * 3.4f; if (Rig != null) Rig.Seed(i, beds.Count, 100, out from, out _); BloomGround.Pod(this, from, beds[i], damage * .75f, Raging ? 10 : 7.5f); }
            beds.Clear(); Done();
        }
        public void Popped(bool caught) { Threw(1, caught); }

        // ---------- the brood ----------
        void Brood() { step = Step.Brood; beat = 0; Tell("brood", 1.4f, "roar"); t = whole = t / FoeKind.Contact; }
        void Heave()
        {
            beat++; Cams.Bump(pos, 5, .35f); if (beat == 1 && !Raging) return; if (brood.Count >= 4 || Horde.alive.Count >= Horde.Most) return;      // two, or three when she is angry
            for (int i = 0; i < 6; i++)
            {
                var p = pos + Geo.FromYaw(Geo.Yaw(face) + (beat - 2) * 80 + Rng.Range(-35f, 35f) + i * 50) * Rng.Range(3f, 5f); if (!Nav.Sample(p, out p, 1) || Geo.FlatDistance(p, Hero.I.Pos) < 3.5f) continue;
                var f = Waves.Extra(beat == 3 && Raging ? "runner" : "walker", p); if (!f) continue; brood.Add(f); f.Wake(); Ev.Impact(p, Vector3.up, Vector3.down, Surf.Dirt, Dmg.Blunt); Ev.Blast(p, .8f, Dmg.Blunt); Threw(2, true); break;
            }
        }

        // ---------- under the ground ----------
        void Dive() { step = Step.Sink; Tells.Cancel(this); t = 1.25f; mind = Mind.Charge; body.Act("sink", 1.5f / t); Ev.Voice(body, "attack"); }
        void Surface()
        {
            var h = Hero.I; var way = Run.view == View.Shoulder ? Cams.Forward : h.velocity.sqrMagnitude > 4 ? Geo.Flat(h.velocity).normalized : Geo.FlatDir(h.Pos, pos, h.facing); spot = pos; bool found = false;
            for (int pass = 0; pass < 2 && !found; pass++) for (int i = 0; i < 9 && !found; i++)
            {
                var p = h.Pos + Quaternion.Euler(0, (i + 1) / 2 * (i % 2 == 0 ? -36 : 36), 0) * way * (pass == 0 ? 5.5f : 7.5f); if (!Nav.Sample(p, out p, 1.5f, kind.radius) || Geo.FlatDistance(p, h.Pos) < 3.6f || Mathf.Abs(p.y - h.Pos.y) > 1.2f || !Watched(p) || !Nav.Reaches(p, kind.radius)) continue; spot = p; found = true;
            }
            under = false; agent.baseOffset = 0; agent.Warp(spot); pos = spot; face = Geo.FlatDir(spot, h.Pos, face); transform.rotation = Quaternion.LookRotation(face);
            step = Step.Rise; Tell("rise", 1.3f); Tells.Disc(this, spot, Maw, t); diveWait = Raging ? 7 : 9; away = 0;
        }
        
        void Surfaced() { Tells.Cancel(this); Threw(4, Slam(pos, Maw, damage * 1.1f)); Ev.Blast(pos, 2.4f, Dmg.Blunt); Cams.Bump(pos, 7, .7f); last = Step.Rise; step = Step.Rest; t = Raging ? .9f : 1.2f; mind = Mind.Recover; }

        // ---------- being hit ----------
        // One rule for rounds, blades and blasts: the heart is reached from the front; from anywhere else it is bark.
        bool Bark(Limb limb, Vector3 dir) { return limb != Limb.Chest || Vector3.Dot(Geo.Flat(dir).normalized, body.transform.forward) > .15f; }
        public bool Rather(Limb behind, Limb front, Vector3 dir) { return !Bark(behind, dir); }     // an arm or a root on the same line does not save the heart
        protected override float Bite(ref Blow b)
        {
            if (b.type == Dmg.Fire) return cracked ? open ? 2.4f : 1.7f : 1.35f;
            if (!Bark(b.limb, b.dir)) return cracked ? open ? 2 : 1.25f : .8f;
            if (!b.periodic) { Ev.Impact(b.point, b.normal, b.dir, Surf.Wood, b.type); if (!cracked && (barked += b.amount) > 260 && barked < 9999) { barked = 99999; Ev.Note("Bark stops everything||L’écorce arrête tout", "The heart, between the ribs||Le cœur, entre les côtes"); } }
            return b.limb == Limb.Head ? .55f : .3f;
        }
        protected override void Crack()
        {
            step = Step.Crack; t = 3; pair = 2; count = 0; last = Step.Rest; if (beds.Count > 0) { Tells.Cancel(seeds); beds.Clear(); } body.Act("opening", 4.4f / t); broke = Time.time; Ev.Note("The heart opens||Le cœur s’ouvre", "");
        }
        public override void Fall(in Hit h) { if (beds.Count > 0) { Tells.Cancel(seeds); beds.Clear(); } agent.baseOffset = 0; BloomGround.Wither(); Report("fell"); base.Fall(h); }
        public static void HeroFell() { if (Run.boss && Run.bossName == "bloom") Report("won"); }
    }

    // What she leaves on the ground, and what is still in the air: pods, sap that holds the feet, roots that stand and scratch.
    public sealed class BloomGround : MonoBehaviour
    {
        public const float Burst = 1.45f, Flight = .75f, Fuse = .65f; const float Sap = 1.9f, Scratch = 1.15f;
        struct Seed { public Bloom by; public GameObject look; public Vector3 from, to, spin; public float t, damage, stay; }
        struct Patch { public Vector3 at; public float radius, left, tick; public bool thorns; public Tell mark; }
        static BloomGround I; static readonly List<Seed> seeds = new List<Seed>(16); static readonly List<Patch> patches = new List<Patch>(16); static readonly Stack<GameObject> spare = new Stack<GameObject>(); static readonly object key = new object();

        public static void Ready() { if (!I) { I = new GameObject("bloom ground").AddComponent<BloomGround>(); Ev.HeroDied -= Bloom.HeroFell; Ev.HeroDied += Bloom.HeroFell; } Clear(); }
        public static void Wither() { for (int i = seeds.Count - 1; i >= 0; i--) Drop(i); for (int i = 0; i < patches.Count; i++) { var p = patches[i]; p.left = Mathf.Min(p.left, .6f); patches[i] = p; } }
        static void Clear() { for (int i = seeds.Count - 1; i >= 0; i--) Drop(i); for (int i = patches.Count - 1; i >= 0; i--) Lift(i); }
        static void Drop(int i) { var g = seeds[i].look; if (g) { g.SetActive(false); spare.Push(g); } seeds.RemoveAt(i); }
        static void Lift(int i) { var m = patches[i].mark; if (m != null && m.owner == key) m.live = false; patches.RemoveAt(i); }

        public static void Pod(Bloom by, Vector3 from, Vector3 to, float damage, float stay)
        {
            GameObject g = null; while (spare.Count > 0 && !g) g = spare.Pop(); if (!g) g = ZB.Cast.BloomMother.Pod(); g.transform.localScale = Vector3.one; g.transform.position = from; g.SetActive(true);
            seeds.Add(new Seed { by = by, look = g, from = from, to = to, damage = damage, stay = stay, spin = new Vector3(Rng.Range(200f, 520f), Rng.Range(-200f, 200f), 0) });
        }
        public static void Thorn(Vector3 at, float stay) { Lay(at, Scratch, stay, true); }
        static void Lay(Vector3 at, float radius, float stay, bool thorns)
        {
            if (patches.Count > 13) Lift(0); var m = Tells.Mark(key, radius, thorns ? new Color(.55f, .16f, .05f) : new Color(.80f, .52f, .06f)); m.at = at; patches.Add(new Patch { at = at, radius = radius, left = stay, thorns = thorns, mark = m });
        }
        // For the bot, as Shots.Hot is for acid and fire.
        public static bool Foul(Vector3 at, float room) { foreach (var p in patches) if (Geo.FlatDistance(at, p.at) < p.radius + room) return true; return false; }

        void Update()
        {
            var h = Hero.I; if (!h || Run.phase == "menu") { Clear(); return; } float dt = Time.deltaTime; if (dt <= 0 || Horde.frozen) return;
            for (int i = seeds.Count - 1; i >= 0; i--) { var s = seeds[i]; s.t += dt; seeds[i] = s; if (!Fly(s)) continue; Pop(s, h); Drop(i); }
            for (int i = patches.Count - 1; i >= 0; i--)
            {
                var p = patches[i]; p.left -= dt; p.tick -= dt; if (p.left <= 0 || p.mark.owner != key) { Lift(i); continue; }
                if (p.tick <= 0 && h.Alive && !h.Untouchable && Geo.FlatDistance(h.Pos, p.at) < p.radius && Mathf.Abs(h.Pos.y - p.at.y) < .8f) { p.tick = .3f; if (p.thorns) h.Seep(3, Dmg.Blunt); else h.mired = .35f; }
                patches[i] = p;
            }
        }
        // Up and over, then it lies there and swells. True when it is ripe.
        static bool Fly(in Seed s)
        {
            float u = s.t / Flight; var g = s.look.transform; if (u < 1) { g.position = Vector3.Lerp(s.from, s.to + Vector3.up * .25f, u) + Vector3.up * (4 * u * (1 - u) * 1.9f); g.Rotate(s.spin * Time.deltaTime); return false; }
            float f = (s.t - Flight) / Fuse; g.position = s.to + Vector3.up * .25f; g.localScale = Vector3.one * (1 + .45f * f * f + .06f * Mathf.Sin(s.t * 46) * f); return f >= 1;
        }
        static void Pop(in Seed s, Hero h)
        {
            bool caught = h.Alive && Geo.FlatDistance(h.Pos, s.to) < Burst && Mathf.Abs(h.Pos.y - s.to.y) < 1.4f; if (caught) { var way = Geo.FlatDir(s.to, h.Pos, h.facing); bool safe = h.Untouchable; h.Hurt(new Hit { amount = s.damage, force = 120, type = Dmg.Blunt, point = h.Pos + Vector3.up * .6f, dir = way, normal = -way, weapon = "", by = s.by ? s.by.body : null }); caught = !safe && h.LastHurtLanded; } if (s.by) s.by.Popped(caught);
            Ev.Blast(s.to, 1.2f, Dmg.Blunt); Ev.Impact(s.to, Vector3.up, Vector3.down, Surf.Flesh, Dmg.Blunt);
            for (int i = 0; i < 16; i++) { var o = Geo.FromYaw(Rng.Range(0f, 360f)); FxDust.Emit(i % 5 == 0 ? Puff.Glow : Puff.Drop, s.to + Vector3.up * .3f, o * Rng.Range(1.5f, 4.5f) + Vector3.up * Rng.Range(1.5f, 4.5f), i % 5 == 0 ? .16f : Rng.Range(.03f, .08f), Rng.Range(.35f, .8f), new Color(.95f, .62f, .14f, .9f)); }
            ZB.Cast.SapDrop.Fall(s.to, Sap * 1.9f, s.stay); Lay(s.to, Sap, s.stay, false);
        }
    }
}

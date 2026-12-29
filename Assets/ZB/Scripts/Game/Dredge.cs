using UnityEngine;

// The Dredger, master of Port des Cendres: slower and heavier than the Warden, shielded by its bucket, with one small lamp behind its ribs.
//   Slam    the bucket on one spot: step aside, and it stays bent over the blow with its ribs open.
//   Sweep   the grapnel, from its left to its right: step back, or roll in behind.
//   Wave    harbour water in a ring: dodge through it and it reels.
//   Charge  the bucket dragging behind: lure it into a wall, or to the edge of the quay.
//   Summon  three beats on the ground, and the drowned come up.
// At half health the cable snaps: slams, waves and charges come twice.
namespace ZB.Play
{
    public sealed class Dredge : Boss
    {
        enum Step { Arrive, Stalk, Slam, Sweep, Wave, Ebb, Charge, Run, Summon, Rest, Crack }
        Step step; int count, beat; bool again; float whole, dragIn, far; Vector3 crest; float Ahead = 3; const float Bucket = 2.4f, Splash = 2.6f, Surge = 11, Reach = 13.5f;
        ZB.Cast.Dredger Rig => (body as ZB.Cast.FoeBody)?.dredger;

        protected override bool Idle => step == Step.Stalk; protected override string Ram => "slam";
        public override bool Untouchable => step == Step.Arrive || step == Step.Crack;
        // Bare, it is the lamp that draws the shots; from above nobody can choose the height.
        public override Vector3 Chest => open && Rig != null && Rig.lamp ? Rig.lamp.position : base.Chest;

        public override void Begin(FoeKind k, int seed, Vector3 at, float healthScale) { base.Begin(k, seed, at, healthScale); step = Step.Arrive; t = 2.6f; count = 0; far = 0; again = false; }

        public override void Think()
        {
            sees = Geo.Clear(pos + Vector3.up * 2.4f, Hero.I.Chest); if (siege == 1) Go(SiegeFoot); else if (siege == 0 && step == Step.Stalk) Go(Hero.I.Pos);
        }

        protected override void Act(float dt)
        {
            t -= dt; Run.bossHealth = Mathf.Max(0, health); MoveRings(dt); if (Tread(2.1f)) Ev.Impact(pos + Vector3.up * .05f, Vector3.up, Vector3.down, Surf.Water, Dmg.Blunt);
            if (Besiege(dt)) return;
            var to = Geo.FlatDir(pos, Hero.I.Pos, face); float d = Geo.FlatDistance(pos, Hero.I.Pos);
            switch (step)
            {
                case Step.Arrive: Look(to); if (t <= 0) Stalk(.7f); break;
                case Step.Stalk: far = d > 7.5f ? Mathf.Min(6, far + dt) : Mathf.Max(0, far - dt * 3); wantSpeed = d < 3.2f ? .4f : d > 7.5f ? Mathf.Lerp(kind.rush, kind.rush * 1.75f, Mathf.Max(far / 4, (d - 9) / 5)) : kind.speed * (Raging ? 1.3f : 1); Look(to); if (t <= 0) Choose(d); break;
                case Step.Slam: if (t > .32f) { Ahead = Mathf.Clamp(d, 2.2f, 3.8f); Look(to); Tells.Aim(this, pos + face * Ahead, face); } if (t <= 0) Slammed(); break;
                case Step.Sweep: if (t > .3f) { Look(to); Tells.Aim(this, pos, face); } if (t <= 0) { Sweeps(5.4f, 108, "chain"); Rest(1.2f); } break;
                case Step.Wave: if (t <= 0) Waved(); break;
                case Step.Ebb: Crest(dt); if (t <= 0) { if (soaked) Rest(.7f); else if (Raging && again) Wave(.95f, false); else Open(2.6f); } break;
                case Step.Charge: if (t > .35f) { Look(Geo.FlatDir(pos, Hero.I.Pos + Vector3.ClampMagnitude(Geo.Flat(Hero.I.velocity) * Mathf.Min(.9f, .3f + d / 14), 4), face)); dir = face; Tells.Aim(this, pos, face); } if (t <= 0) { step = Step.Run; t = 3; hit = false; } break;
                case Step.Run: Drag(dt); break;
                case Step.Summon: if (beat < 3 && whole - t >= whole * (beat == 0 ? .22f : beat == 1 ? .45f : .70f)) Beat(); if (t <= 0) Stalk(.5f); break;
                case Step.Rest: if (t <= 0) Stalk(Raging ? .35f : .6f); break;
                case Step.Crack: if (t <= 0) Wave(1.1f, true); break;
            }
        }

        // ---------- choosing ----------
        void Stalk(float seconds) { open = false; step = Step.Stalk; t = seconds; mind = Mind.Hunt; }
        void Rest(float seconds) { open = false; step = Step.Rest; t = seconds * (Raging ? .8f : 1); mind = Mind.Recover; }
        void Open(float seconds)
        {
            step = Step.Rest; t = seconds * (Raging ? .85f : 1); open = true; mind = Mind.Recover; body.Act("open", 3.4f / t); Ev.Voice(body, "pain");
            if (!taught) { taught = true; Ev.Note("Its lamp is bare||Sa lampe est à nu", "Aim between the ribs||Visez entre les côtes"); }
        }

        void Choose(float d)
        {
            count++;
            if (count % 6 == 4 && Horde.alive.Count < 6) { step = Step.Summon; beat = 0; Tell("summon", 1.17f, "roar"); t = whole = t / FoeKind.Contact; return; }
            if (d < 5.6f) { if (count % 3 == 1) Slam(1.05f, Raging); else if (count % 3 == 2) { step = Step.Sweep; Tell("sweep", Raging ? .92f : 1.08f); Ev.Cue("chain_whirl", pos + Vector3.up * 2, 1); Tells.Fan(this, pos, face, 5.4f, 108, t); } else Wave(1.3f, Raging); return; }
            // Far away is no shelter: he charges, the water runs further than he does, and he comes faster the longer he is kept waiting.
            if (d < 23 && sees && count % 3 != 0) { Charge(d, Raging ? .85f : .95f, Raging); return; }
            if (d < 12.5f) { Wave(1.2f, Raging); return; }
            Stalk(.7f); if (d > 23) count--;
        }

        // For looking at one thing at a time.
        public void Force(string what)
        {
            var to = Geo.FlatDistance(pos, Hero.I.Pos); Tells.Cancel(this); switch (what) { case "slam": Slam(1.05f, false); break; case "sweep": step = Step.Sweep; Tell("sweep", 1.08f); Tells.Fan(this, pos, face, 5.4f, 108, t); break; case "wave": Wave(1.3f, false); break; case "charge": Charge(to, 1, false); break; case "open": Open(3.4f); break; case "summon": count = 3; Choose(to); break; case "stalk": Stalk(9); break; }
        }

        // ---------- the bucket ----------
        void Slam(float seconds, bool twice) { step = Step.Slam; again = twice; Ahead = Mathf.Clamp(Geo.FlatDistance(pos, Hero.I.Pos), 2.2f, 3.8f); Tell("slam", seconds); Tells.Disc(this, pos + face * Ahead, Bucket, t); }
        void Slammed()
        {
            Tells.Cancel(this); var at = pos + face * Ahead; bool caught = Slam(at, Bucket, damage * 1.15f); Ev.Blast(at, 2, Dmg.Blunt); Ev.Cue("chain_hit", at, 1); Ev.Impact(at, Vector3.up, Vector3.down, Surf.Metal, Dmg.Blunt); Ev.Impact(at, Vector3.up, Vector3.down, Surf.Water, Dmg.Blunt); Cams.Bump(at, 6, .7f);
            if (caught) Rest(1.3f); else if (again && Geo.FlatDistance(pos, Hero.I.Pos) < 6.5f) Slam(.85f, false); else Open(2.3f);
        }

        // ---------- the water ----------
        void Wave(float seconds, bool twice) { step = Step.Wave; again = twice; Tell("wave", seconds, "roar"); Tells.Disc(this, pos, Splash, t); }
        void Waved()
        {
            Tells.Cancel(this); Ev.Cue("dredge_wave", pos, 1); bool caught = Slam(pos, Splash, damage * .9f); Ringing(new Color(1.1f, 2.1f, 2.6f), Surge, Reach); for (int i = 0; i < 6; i++) Ev.Impact(pos + Geo.FromYaw(i * 60) * 1.6f, Vector3.up, Geo.FromYaw(i * 60), Surf.Water, Dmg.Blunt);
            step = Step.Ebb; t = 1.2f; crest = pos; mind = Mind.Recover; soaked = caught;
        }

        // The crest of the ring as it runs out: heavy spray, so that it can be read from any side.
        void Crest(float dt)
        {
            float far = 1.2f + Surge * (1.2f - t); if (far > Reach) return;
            for (float n = dt * 900 * Mathf.Lerp(.4f, 1, far / Reach); n > 0; n--)
            {
                var o = Geo.FromYaw(Rng.Range(0f, 360f)); var p = crest + o * far; if (Rng.Value > n) continue;
                FxDust.Emit(Puff.Water, p + Vector3.up * .1f, o * Rng.Range(3f, 7f) + Vector3.up * Rng.Range(2f, 5f), Rng.Range(.03f, .07f), Rng.Range(.35f, .7f), new Color(.75f, .84f, .88f, .9f)); if (Rng.Chance(.4f)) FxDust.Emit(Puff.Frost, p + Vector3.up * .35f, o * 4 + Vector3.up * 1.6f, Rng.Range(1.1f, 1.9f), Rng.Range(.5f, .9f), new Color(.80f, .90f, .95f, .5f));
            }
        }

        // ---------- the charge ----------
        void Charge(float d, float seconds, bool twice)
        {
            step = Step.Charge; again = twice; Tell("charge", seconds); dir = face; runLeft = Mathf.Clamp(d + 6, 9, 27); Tells.Lane(this, pos, face, runLeft, 2.9f, t);
        }
        void Drag(float dt)
        {
            if ((dragIn -= dt) <= 0) { dragIn = .21f; Ev.Impact(pos - dir * 1.6f + Vector3.up * .1f, Vector3.up, -dir, Surf.Metal, Dmg.Blunt); }
            switch (Rush(dt, 12.5f))
            {
                case Ran.Wall: Open(3.4f); break;
                case Ran.Stuck: Cams.Bump(pos, 5, .4f); Open(2.8f); break;                          // the edge of the quay, or something that would not break
                case Ran.Done: float d = Geo.FlatDistance(pos, Hero.I.Pos); if (again && !hit && d > 3) Charge(d, .8f, false); else Rest(.9f); break;
            }
        }

        // ---------- the drowned ----------
        void Beat()
        {
            beat++; var at = pos + face * 2.4f; Ev.Blast(at, 1.2f, Dmg.Blunt); Ev.Impact(at, Vector3.up, Vector3.down, Surf.Water, Dmg.Blunt); Cams.Bump(at, 5, .4f); int n = Raging ? 2 : beat == 2 ? 2 : 1;
            for (int i = 0; i < n && Horde.alive.Count < Horde.Most; i++)
            {
                var p = Geo.FlatDistance(pos, Hero.I.Pos) > 8 ? Hero.I.Pos + Geo.FromYaw(Geo.Yaw(-face) + (beat - 2) * 70 + i * 50 + Rng.Range(-15f, 15f)) * Rng.Range(6f, 8f) : pos + Geo.FromYaw(Geo.Yaw(face) + 60 + (beat * 70 + i * 120) + Rng.Range(-15f, 15f)) * Rng.Range(4f, 7f);   // whoever keeps away finds them on that side
                if (Geo.FlatDistance(p, Hero.I.Pos) >= 3.5f) Waves.Call(beat == 3 ? "runner" : "walker", p);
            }
        }

        // ---------- being hit ----------
        // Which of two parts on the same line takes the shot: steel in front stops it, unless the ribs are open and the lamp behind it shows.
        public bool Rather(Limb behind, Limb front) { return open ? behind == Limb.Chest : front != Limb.ForearmR && behind == Limb.Head; }
        protected override float Bite(ref Blow b)
        {
            if (b.limb == Limb.ForearmR && !b.periodic) { Ev.Impact(b.point, b.normal, b.dir, Surf.Metal, b.type); return .3f; }         // the bucket is a shield
            if (b.limb == Limb.Chest) return open ? 2 : 1; return open ? 1.2f : .85f;
        }
        protected override void Crack() { step = Step.Crack; body.Act("open", 1.7f); Ev.Cue("dredger_open", Chest, 1); Ev.Note("The cable snaps||Le câble lâche", ""); }
    }
}

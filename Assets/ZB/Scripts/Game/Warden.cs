using UnityEngine;

// The Bell Warden, master of Saint-Roch. Four attacks, each with its own warning and its own answer:
//   Toll    rings of sound spread along the ground: dodge through them.
//   Sweep   the chain, all round its front: step back, or roll in behind.
//   Charge  a straight line that breaks what stands there: lure it into a wall and its heart is open.
//   Summon  the bell calls the dead: a moment to reload, or to hit it freely.
// At half health the bell cracks: everything comes in doubles.
namespace ZB.Play
{
    public sealed class Warden : Boss
    {
        enum Step { Arrive, Stalk, Toll, Sweep, Back, Charge, Run, Summon, Rest, Crack }
        Step step; int count, ringsLeft; float ringIn;
        protected override bool Idle => step == Step.Stalk; protected override string Ram => "attack";
        public override bool Untouchable => step == Step.Arrive || step == Step.Crack;

        public override void Begin(FoeKind k, int seed, Vector3 at, float healthScale) { base.Begin(k, seed, at, healthScale); step = Step.Arrive; t = 2.4f; count = ringsLeft = 0; }

        public override void Think()
        {
            sees = Geo.Clear(pos + Vector3.up * 2.4f, Hero.I.Chest); if (siege == 1) Go(SiegeFoot); else if (siege == 0 && step == Step.Stalk) Go(Hero.I.Pos);
        }

        protected override void Act(float dt)
        {
            t -= dt; Run.bossHealth = Mathf.Max(0, health); MoveRings(dt); Tread(1.9f);
            if (Besiege(dt)) return;
            var to = Geo.FlatDir(pos, Hero.I.Pos, face); float d = Geo.FlatDistance(pos, Hero.I.Pos);
            switch (step)
            {
                case Step.Arrive: Look(to); if (t <= 0) Stalk(.8f); break;
                case Step.Stalk: wantSpeed = d < 3 ? .4f : d > 11 ? kind.rush * 1.5f : kind.speed * (Raging ? 1.25f : 1); Look(to); if (t <= 0) Choose(d); break;
                case Step.Toll: if (t <= 0) Toll(); break;
                case Step.Sweep: if (t > .3f) { Look(to); Tells.Aim(this, pos, face); } if (t <= 0) Sweep(5.4f, 108, Raging); break;
                case Step.Back: if (t <= 0) Sweep(5.8f, 180, false); break;
                case Step.Charge: if (t > .35f) { Look(to); dir = face; Tells.Aim(this, pos, face); } if (t <= 0) { step = Step.Run; t = 3; hit = false; } break;
                case Step.Run: var ran = Rush(dt, 11.5f); if (ran == Ran.Wall) Rest(3.4f, true); else if (ran != Ran.On) Rest(1.2f, false); break;
                case Step.Summon: if (t <= 0) { Summon(); Rest(1.4f, false); } break;
                case Step.Rest: if (t <= 0 && ringsLeft == 0) Stalk(Raging ? .5f : .9f); break;
                case Step.Crack: if (t <= 0) { Ev.Blast(pos, 7, Dmg.Blunt); Cams.Bump(pos, 9, .9f); ringsLeft = 2; ringIn = 0; Rest(.9f, false); } break;
            }
            // Later strokes of the same toll.
            if (ringsLeft > 0 && step != Step.Toll && (ringIn -= dt) <= 0) { Bell(); ringsLeft--; ringIn = .72f; }
        }

        // ---------- choosing ----------
        void Stalk(float seconds) { open = false; step = Step.Stalk; t = seconds; mind = Mind.Hunt; }
        void Rest(float seconds, bool bare) { step = Step.Rest; t = seconds * (Raging ? .8f : 1); open = bare; mind = Mind.Recover; if (bare && !taught) { taught = true; Ev.Note("Its heart is open||Son cœur est à nu", "Aim for the chest||Visez la poitrine"); } }

        void Choose(float d)
        {
            count++; int adds = Horde.alive.Count - 1;
            if (count % 5 == 4 && adds < 5) { step = Step.Summon; Tell("roar", 1.1f, "roar"); return; }
            if (d < 5.6f && count % 3 != 0) { step = Step.Sweep; Tell("attack", Raging ? .9f : 1); Tells.Fan(this, pos, face, 5.4f, 108, t); return; }
            if (d > 6 && sees && count % 2 == 0) { step = Step.Charge; Tell("attack2", 1.15f); dir = face; runLeft = Mathf.Clamp(d + 6, 9, 21); Tells.Lane(this, pos, face, runLeft, 2.7f, t); return; }
            if (d > 15) { Stalk(1.2f); count--; return; }
            step = Step.Toll; Tell("roar", 1.2f, "roar"); Tells.Disc(this, pos, 3.4f, 1.2f);
        }

        void Toll() { Tells.Cancel(this); Slam(pos, 3.4f, damage * 1.1f); Bell(); ringsLeft = returned && cracked ? 2 : Raging ? 1 : 0; ringIn = .72f; Rest(2.1f, true); }
        void Bell() { Ringing(new Color(1, .62f, .25f), 8.6f, 18); }
        void Sweep(float radius, float half, bool again)
        {
            Sweeps(radius, half, "chain"); if (!again) { Rest(1.25f, false); return; }
            step = Step.Back; Tell("attack", .8f); Tells.Disc(this, pos, 5.8f, t);
        }
        void Summon()
        {
            int n = Raging ? 6 : 4; Ev.Voice(body, "roar");
            for (int i = 0; i < n && Horde.alive.Count < Horde.Most; i++)
            {
                var p = pos + Geo.FromYaw(Geo.Yaw(face) + 90 + i * 180f / n + Rng.Range(-15f, 15f)) * Rng.Range(4f, 7f); if (Geo.FlatDistance(p, Hero.I.Pos) < 3.5f) continue;
                Waves.Call(i % 3 == 2 ? "runner" : "walker", p);
            }
        }

        // ---------- being hit ----------
        protected override float Bite(ref Blow b)
        {
            bool heart = b.limb == Limb.Chest || b.limb == Limb.Head; if (!open && heart && !b.periodic) Ev.Impact(b.point, b.normal, b.dir, Surf.Metal, b.type);
            return open ? (heart ? 1.85f : 1.25f) : heart ? .8f : .9f;
        }
        protected override void Crack() { step = Step.Crack; ringsLeft = 0; body.Act("roar"); Ev.Note("The bell breaks||La cloche se brise", ""); }
    }
}

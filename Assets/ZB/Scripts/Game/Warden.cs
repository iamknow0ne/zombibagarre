using UnityEngine;

// The Bell Warden. Four attacks, each with its own warning and its own answer:
//   Toll    rings of sound spread along the ground: dodge through them.
//   Sweep   the chain, all round its front: step back, or roll in behind.
//   Charge  a straight line that breaks what stands there: lure it into a wall and its heart is open.
//   Summon  the bell calls the dead: a moment to reload, or to hit it freely.
// At half health the bell cracks: everything comes in doubles.
namespace ZB.Play
{
    public sealed class Warden : Foe
    {
        enum Step { Arrive, Stalk, Toll, Sweep, Back, Charge, Run, Summon, Rest, Crack }
        Step step; float t, footed, breakIn; int count, ringsLeft; float ringIn; bool returned, cracked, hit; Vector3 dir; float runLeft; public bool open; bool taught;
        struct Ring { public Tell mark; public float r; public bool spent; }
        readonly Ring[] rings = new Ring[4]; int ringCount;

        public override bool Untouchable => step == Step.Arrive || step == Step.Crack;
        bool Raging => cracked || returned;

        public override void Begin(FoeKind k, int seed, Vector3 at, float healthScale)
        {
            base.Begin(k, seed, at, healthScale); returned = Run.wave > 4; speedScale = Difficulty.Now.speed; awake = true; mind = Mind.Hunt; step = Step.Arrive; t = 2.4f; body.Act("roar"); Ev.Voice(body, "roar");
            Run.boss = body; Run.bossHealth = Run.bossMax = maxHealth; Run.bossPhase = 1; Run.bossName = k.id; Ev.BossStart(body); Cams.Bump(at, 8, .8f);
        }

        public override void Think()
        {
            float d = Geo.FlatDistance(pos, Hero.I.Pos); sees = Geo.Clear(pos + Vector3.up * 2.4f, Hero.I.Chest);
            if (step == Step.Stalk) Go(Hero.I.Pos);
        }

        protected override void Act(float dt)
        {
            t -= dt; Run.bossHealth = Mathf.Max(0, health); MoveRings(dt); Tread();
            var to = Geo.FlatDir(pos, Hero.I.Pos, face); float d = Geo.FlatDistance(pos, Hero.I.Pos);
            switch (step)
            {
                case Step.Arrive: Look(to); if (t <= 0) Stalk(.8f); break;
                case Step.Stalk: wantSpeed = d < 3 ? .4f : d > 11 ? kind.rush * 1.5f : kind.speed * (Raging ? 1.25f : 1); Look(to); if (t <= 0) Choose(d); break;
                case Step.Toll: if (t <= 0) Toll(); break;
                case Step.Sweep: if (t > .3f) { Look(to); Tells.Aim(this, pos, face); } if (t <= 0) Sweep(5.4f, 108, Raging); break;
                case Step.Back: if (t <= 0) Sweep(5.8f, 180, false); break;
                case Step.Charge: if (t > .35f) { Look(to); dir = face; Tells.Aim(this, pos, face); } if (t <= 0) { step = Step.Run; t = 3; hit = false; } break;
                case Step.Run: Rush(dt); break;
                case Step.Summon: if (t <= 0) { Summon(); Rest(1.4f, false); } break;
                case Step.Rest: if (t <= 0 && ringsLeft == 0) Stalk(Raging ? .5f : .9f); break;
                case Step.Crack: if (t <= 0) { Ev.Blast(pos, 7, Dmg.Blunt); Cams.Bump(pos, 9, .9f); ringsLeft = 2; ringIn = 0; Rest(.9f, false); } break;
            }
            // Later strokes of the same toll.
            if (ringsLeft > 0 && step != Step.Toll && (ringIn -= dt) <= 0) { Ringing(); ringsLeft--; ringIn = .72f; }
        }

        // ---------- choosing ----------
        void Stalk(float seconds) { open = false; step = Step.Stalk; t = seconds; mind = Mind.Hunt; }
        void Rest(float seconds, bool bare) { step = Step.Rest; t = seconds * (Raging ? .8f : 1); open = bare; mind = Mind.Recover; if (bare && !taught) { taught = true; Ev.Note("Its heart is open||Son cœur est à nu", "Aim for the chest||Visez la poitrine"); } }

        void Choose(float d)
        {
            count++; int adds = Horde.alive.Count - 1;
            if (count % 5 == 4 && adds < 5) { step = Step.Summon; Tell("roar", 1.1f); return; }
            if (d < 5.6f && count % 3 != 0) { step = Step.Sweep; Tell("attack", Raging ? .82f : .98f); Tells.Fan(this, pos, face, 5.4f, 108, t); return; }
            if (d > 6 && sees && count % 2 == 0) { step = Step.Charge; Tell("attack2", 1.15f); dir = face; runLeft = Mathf.Clamp(d + 6, 9, 21); Tells.Lane(this, pos, face, runLeft, 2.7f, t); return; }
            if (d > 15) { Stalk(1.2f); count--; return; }
            step = Step.Toll; Tell("roar", 1.2f); Tells.Disc(this, pos, 3.4f, 1.2f);
        }
        void Tell(string action, float seconds) { mind = Mind.Wind; open = false; t = Play(action, seconds); Say(action == "roar" ? "roar" : "attack", 3); }

        // ---------- toll ----------
        void Toll()
        {
            Tells.Cancel(this); Slam(3.4f, damage * 1.1f); Ringing(); ringsLeft = returned && cracked ? 2 : Raging ? 1 : 0; ringIn = .72f; Rest(2.1f, true);
        }
        void Ringing()
        {
            Ev.Blast(pos, 3, Dmg.Blunt); Cams.Bump(pos, 7, .55f); if (ringCount == rings.Length) return;
            rings[ringCount++] = new Ring { mark = Tells.Ring(rings, pos, .55f, new Color(1, .62f, .25f)), r = 1.2f };
        }
        void MoveRings(float dt)
        {
            for (int i = ringCount - 1; i >= 0; i--)
            {
                var g = rings[i]; g.r += 8.6f * dt; g.mark.radius = g.r; var h = Hero.I; float d = Geo.FlatDistance(g.mark.at, h.Pos);
                if (!g.spent && Mathf.Abs(d - g.r) < .5f)
                {
                    g.spent = true; var away = Geo.FlatDir(g.mark.at, h.Pos, face);
                    if (h.Untouchable) h.Slipped(); else h.Hurt(new Hit { amount = damage * .8f, force = 240, type = Dmg.Blunt, point = h.Chest, dir = away, normal = -away, weapon = "", by = body });
                }
                rings[i] = g; if (g.r < 18) continue; g.mark.live = false; rings[i] = rings[--ringCount];
            }
        }

        // ---------- chain ----------
        void Sweep(float radius, float half, bool again)
        {
            Tells.Cancel(this); var h = Hero.I; Cams.Bump(pos + face * 3, 5, .5f); Ev.Swing("chain", pos + face * 2 + Vector3.up, 1);
            if (Town.I) Town.I.Damage(pos + face * 3 + Vector3.up, 2.6f, new Hit { amount = 220, force = 900, type = Dmg.Blunt, point = pos + face * 3 + Vector3.up, dir = Vector3.Cross(Vector3.up, face), normal = Vector3.up, weapon = "", by = body });
            float d = Geo.FlatDistance(pos, h.Pos); var to = Geo.FlatDir(pos, h.Pos, face);
            if (d < radius + h.body.radius && Vector3.Angle(face, to) < half + 6) h.Hurt(new Hit { amount = damage, force = 380, type = Dmg.Blunt, point = h.Chest, dir = to, normal = -to, weapon = "", by = body });
            if (again) { step = Step.Back; Tell("attack", .68f); Tells.Disc(this, pos, 5.8f, t); } else Rest(1.25f, false);
        }
        void Slam(float radius, float amount)
        {
            var h = Hero.I; Town.I.Damage(pos, radius, new Hit { amount = 260, force = 900, type = Dmg.Blunt, point = pos, dir = Vector3.down, normal = Vector3.up, weapon = "", by = body });
            if (Geo.FlatDistance(pos, h.Pos) < radius) h.Hurt(new Hit { amount = amount, force = 420, type = Dmg.Blunt, point = h.Chest, dir = Geo.FlatDir(pos, h.Pos, face), normal = Vector3.up, weapon = "", by = body });
        }

        // ---------- charge ----------
        void Rush(float dt)
        {
            float speed = 11.5f * speedScale, go = speed * dt; runLeft -= go; face = dir; thrust = dir * speed; mind = Mind.Charge;
            if ((breakIn -= dt) <= 0) { breakIn = .12f; var p = pos + dir * 1.8f + Vector3.up; Town.I.Damage(p, 1.6f, new Hit { amount = 400, force = 1600, type = Dmg.Blunt, point = p, dir = dir, normal = -dir, weapon = "", by = body }); Cams.Bump(pos, 6, .16f); }
            foreach (var o in Horde.alive) if (o != this && o.Alive && Geo.FlatDistance(o.Pos, pos) < 1.7f) o.Hurt(new Hit { amount = 60, force = 400, type = Dmg.Blunt, point = o.Chest, dir = dir, normal = -dir, limb = Limb.Chest, weapon = "" });
            if (!hit && Touches(.5f, 80)) { hit = true; var h = Hero.I; h.Hurt(new Hit { amount = damage * 1.3f, force = 620, type = Dmg.Blunt, point = h.Chest, dir = dir, normal = -dir, weapon = "", by = body }); }
            if (Physics.SphereCast(pos + Vector3.up * 1.6f, .5f, dir, out var r, kind.radius + .7f, Layer.Solid, QueryTriggerInteraction.Ignore) && Vector3.Dot(r.normal, -dir) > .4f)
            {
                Cams.Bump(r.point, 7, 1); Ev.Impact(r.point, r.normal, dir, Town.I.SurfaceAt(r.point), Dmg.Blunt); Ev.Blast(r.point, 2.2f, Dmg.Blunt); Town.I.Damage(r.point, 3, new Hit { amount = 900, force = 3000, type = Dmg.Blunt, point = r.point, dir = dir, normal = r.normal, weapon = "", by = body });
                agent.velocity = Vector3.zero; body.Flinch(new Hit { amount = 200, force = 900, type = Dmg.Blunt, point = r.point, dir = -dir, normal = dir, weapon = "" }); Rest(3.4f, true); return;
            }
            if (runLeft <= 0 || t <= 0 || Velocity.sqrMagnitude < 1 && t < 2.7f) Rest(1.2f, false);
        }

        // ---------- summon ----------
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
        public override float Soak(float amount, ref Blow b)
        {
            if (Untouchable) return 0;
            bool heart = b.limb == Limb.Chest || b.limb == Limb.Head; amount *= open ? (heart ? 1.85f : 1.25f) : heart ? .8f : .9f;
            if (!open && heart && !b.periodic) Ev.Impact(b.point, b.normal, b.dir, Surf.Metal, b.type);
            if (!cracked && health - amount <= maxHealth * .5f) { amount = Mathf.Max(0, health - maxHealth * .5f); Crack(); }
            return amount;
        }
        void Crack()
        {
            cracked = true; Tells.Cancel(this); open = false; step = Step.Crack; t = 2; mind = Mind.Wind; agent.velocity = Vector3.zero; Run.bossPhase = 2; ringsLeft = 0;
            body.Act("roar"); Ev.Voice(body, "roar"); Ev.Broke(Chest, Surf.Metal, 1.5f); Ev.Note(kind.id == "dredger" ? "The cable snaps||Le câble lâche" : "The bell breaks||La cloche se brise", ""); Clock.Catch(.14f); Cams.Bump(pos, 9, .7f);
        }
        public override void React(in Hit h, in Blow b)
        {
            Ev.FoeHit(body, h); if (b.periodic || h.killing) return; if (b.amount > 30) body.Flinch(h);
        }
        public override void Fall(in Hit h)
        {
            for (int i = 0; i < ringCount; i++) rings[i].mark.live = false; ringCount = 0; Run.boss = null; Run.bossHealth = 0; Clock.Catch(.16f, .02f); Cams.Bump(pos, 10, 1); base.Fall(h);
        }
        void Tread()
        {
            if ((footed += Geo.Flat(Velocity).magnitude * Time.deltaTime) < 1.9f) return; footed = 0; Ev.Step(Town.I.SurfaceAt(pos), pos, 1); Cams.Bump(pos, 5, .1f);
        }
    }
}

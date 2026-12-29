using UnityEngine;

// What the masters of the towns share: an entrance, rings that run along the ground, a charge that breaks what stands there,
// a second half that starts at half health, and one place that hurts more while it is bare. See Warden.cs, Dredge.cs and Bloom.cs.
namespace ZB.Play
{
    public abstract class Boss : Foe
    {
        protected float t, footed, breakIn, runLeft; protected bool returned, cracked, hit, taught; protected Vector3 dir; public bool open;
        struct Ring { public Tell mark; public float r, speed, far; public bool spent; }
        readonly Ring[] rings = new Ring[4]; int ringCount; protected bool soaked;               // the last ring caught the hero
        protected bool Raging => cracked || returned;

        // A body comes back from the pool with its old mind: is it the right one for this kind?
        public static bool Fits(Foe f, FoeKind k) { return k.id == "dredger" ? f is Dredge : k.id == "bloom" ? f is Bloom : k.boss ? f is Warden : !(f is Boss); }
        public static Foe Awaken(GameObject g, FoeKind k) { return k.id == "dredger" ? g.AddComponent<Dredge>() : k.id == "bloom" ? g.AddComponent<Bloom>() : k.boss ? g.AddComponent<Warden>() : g.AddComponent<Foe>(); }

        public override void Begin(FoeKind k, int seed, Vector3 at, float healthScale)
        {
            base.Begin(k, seed, at, healthScale); returned = Run.wave > 4; siege = 0; cracked = open = hit = false; footed = 0; ringCount = 0; speedScale = Difficulty.Now.speed; awake = true; mind = Mind.Hunt; body.Act("roar"); Ev.Voice(body, "roar");
            Run.boss = body; Run.bossHealth = Run.bossMax = maxHealth; Run.bossPhase = 1; Run.bossName = k.id; Ev.BossStart(body); Cams.Bump(at, 8, .8f);
        }

        // ---------- the hero on a roof ----------
        // It cannot follow him up there: it goes to the wall under him and strikes it. Whoever stands in the mark when the blow lands is thrown off.
        protected Vector3 SiegeFoot => siegeFoot; protected int siege; float siegeFor; Vector3 siegeFoot, siegeWay, siegeMark; protected abstract bool Idle { get; } protected abstract string Ram { get; }
        protected bool Besiege(float dt)
        {
            if (siege == 0) { if (!Siege.On || Siege.held < 1.2f || !Idle || !Siege.Wall(pos, kind.radius, out siegeFoot, out siegeWay)) return false; siege = 1; siegeFor = 0; open = false; mind = Mind.Hunt; }
            if (siege == 1)
            {
                if (!Siege.On) { siege = 0; return false; } if ((siegeFor -= dt) < 0) { siegeFor = .8f; Siege.Wall(pos, kind.radius, out siegeFoot, out siegeWay); } wantSpeed = kind.rush * 1.6f; Look(agent.velocity.sqrMagnitude > .2f ? agent.velocity : -siegeWay);
                if (Geo.FlatDistance(pos, siegeFoot) > 1.7f) return true; siege = 2; face = -siegeWay; Tell(Ram, 1.2f); siegeMark = Hero.I.Pos; Tells.Disc(this, siegeMark, 3, t); return true;
            }
            if (siege == 2)
            {
                if (t > .4f && Siege.On) { siegeMark = Vector3.MoveTowards(siegeMark, Hero.I.Pos, dt * 3); Tells.Aim(this, siegeMark, face); } if (t > 0) return true;
                Tells.Cancel(this); var p = pos - siegeWay * (kind.radius + .4f) + Vector3.up * 1.6f; Break(p, 2.4f, 420, 2600, -siegeWay, siegeWay); Ev.Blast(p, 2, Dmg.Blunt); Cams.Bump(p, 9, .9f); var h = Hero.I;
                if (h.OnRoof && !h.Untouchable && Geo.FlatDistance(h.Pos, siegeMark) < 3.3f) { Struck(damage * .7f, 60, siegeWay, Vector3.up); h.Unseat(siegeWay * 8.5f); } siege = 3; t = 1.3f; mind = Mind.Recover; return true;
            }
            if (t <= 0) { siege = 0; mind = Mind.Hunt; } return true;
        }

        // ---------- blows ----------
        protected void Tell(string action, float seconds, string cry = "attack") { mind = Mind.Wind; open = false; t = Play(action, seconds); Say(cry, 3); }
        protected void Struck(float amount, float force, Vector3 way, Vector3 normal) { var h = Hero.I; h.Hurt(new Hit { amount = amount, force = force, type = Dmg.Blunt, point = h.Chest, dir = way, normal = normal, weapon = "", by = body }); }
        protected void Break(Vector3 p, float radius, float amount, float force, Vector3 way, Vector3 normal) { if (Town.I) Town.I.Damage(p, radius, new Hit { amount = amount, force = force, type = Dmg.Blunt, point = p, dir = way, normal = normal, weapon = "", by = body }); }
        protected bool Slam(Vector3 at, float radius, float amount)
        {
            var h = Hero.I; Break(at, radius, 260, 900, Vector3.down, Vector3.up); if (Geo.FlatDistance(at, h.Pos) >= radius || Mathf.Abs(h.Pos.y - pos.y) > 1.6f) return false;
            Struck(amount, 420, Geo.FlatDir(pos, h.Pos, face), Vector3.up); return true;
        }
        // Everything within reach and half an angle of its front.
        protected bool Sweeps(float radius, float half, string sound)
        {
            Tells.Cancel(this); var h = Hero.I; Cams.Bump(pos + face * 3, 5, .5f); Ev.Swing(sound, pos + face * 2 + Vector3.up, .74f); Break(pos + face * 3 + Vector3.up, 2.6f, 220, 900, Vector3.Cross(Vector3.up, face), Vector3.up);
            float d = Geo.FlatDistance(pos, h.Pos); var to = Geo.FlatDir(pos, h.Pos, face); if (Mathf.Abs(h.Pos.y - pos.y) > 2.4f || d >= radius + h.body.radius || Vector3.Angle(face, to) >= half + 6) return false;
            Struck(damage, 380, to, -to); return true;
        }

        // ---------- rings ----------
        protected void Ringing(Color colour, float speed, float far)
        {
            soaked = false; Ev.Blast(pos, 3, Dmg.Blunt); Cams.Bump(pos, 7, .55f); if (ringCount == rings.Length) return;
            rings[ringCount++] = new Ring { mark = Tells.Ring(rings, pos, .55f, colour), r = 1.2f, speed = speed, far = far };
        }
        protected void MoveRings(float dt)
        {
            for (int i = ringCount - 1; i >= 0; i--)
            {
                var g = rings[i]; g.r += g.speed * dt; g.mark.radius = g.r; var h = Hero.I; float d = Mathf.Abs(h.Pos.y - g.mark.at.y) > 2 ? 999 : Geo.FlatDistance(g.mark.at, h.Pos);       // a wave does not climb a roof
                if (!g.spent && Mathf.Abs(d - g.r) < Mathf.Max(.5f, g.speed * dt * .6f))
                {
                    g.spent = true; var away = Geo.FlatDir(g.mark.at, h.Pos, face); if (h.Untouchable) h.Slipped(); else { soaked = true; Struck(damage * .8f, 240, away, -away); }
                }
                rings[i] = g; if (g.r < g.far) continue; g.mark.live = false; rings[i] = rings[--ringCount];
            }
        }

        // ---------- charge ----------
        protected enum Ran { On, Wall, Stuck, Done }
        protected Ran Rush(float dt, float speed)
        {
            speed *= speedScale; runLeft -= speed * dt; face = dir; thrust = dir * speed; mind = Mind.Charge;
            if ((breakIn -= dt) <= 0) { breakIn = .12f; Break(pos + dir * 1.8f + Vector3.up, 1.6f, 400, 1600, dir, -dir); Cams.Bump(pos, 6, .16f); }
            foreach (var o in Horde.alive) if (o != this && o.Alive && Geo.FlatDistance(o.Pos, pos) < 1.7f) o.Hurt(new Hit { amount = 60, force = 400, type = Dmg.Blunt, point = o.Chest, dir = dir, normal = -dir, limb = Limb.Chest, weapon = "" });
            if (!hit && Touches(.5f, 80)) { hit = true; Struck(damage * 1.3f, 620, dir, -dir); }
            if (Physics.SphereCast(pos + Vector3.up * 1.6f, .5f, dir, out var r, kind.radius + .7f, Layer.Solid, QueryTriggerInteraction.Ignore) && Vector3.Dot(r.normal, -dir) > .4f)
            {
                Cams.Bump(r.point, 7, 1); Ev.Impact(r.point, r.normal, dir, Town.I.SurfaceAt(r.point), Dmg.Blunt); Ev.Blast(r.point, 2.2f, Dmg.Blunt); Break(r.point, 3, 900, 3000, dir, r.normal);
                agent.velocity = Vector3.zero; body.Flinch(new Hit { amount = 200, force = 900, type = Dmg.Blunt, point = r.point, dir = -dir, normal = dir, weapon = "" }); return Ran.Wall;
            }
            return Velocity.sqrMagnitude < 1 && t < 2.7f ? Ran.Stuck : runLeft <= 0 || t <= 0 ? Ran.Done : Ran.On;
        }

        // ---------- being hit ----------
        protected abstract float Bite(ref Blow b);        // how much of a blow counts, given where it lands
        protected abstract void Crack();
        public override float Soak(float amount, ref Blow b)
        {
            if (Untouchable) return 0; amount *= Bite(ref b);
            if (!cracked && health - amount <= maxHealth * .5f) { amount = Mathf.Max(0, health - maxHealth * .5f); Halve(); }
            return amount;
        }
        void Halve()
        {
            cracked = true; Tells.Cancel(this); open = false; t = 2; mind = Mind.Wind; agent.velocity = Vector3.zero; Run.bossPhase = 2; Crack();
            Ev.Voice(body, "roar"); Ev.Broke(Chest, Surf.Metal, 1.5f); Clock.Catch(.14f); Cams.Bump(pos, 9, .7f);
        }
        public override void React(in Hit h, in Blow b) { Ev.FoeHit(body, h); if (b.periodic || h.killing) return; if (b.amount > 30) body.Flinch(h); }
        public override void Fall(in Hit h)
        {
            for (int i = 0; i < ringCount; i++) rings[i].mark.live = false; ringCount = 0; Run.boss = null; Run.bossHealth = 0; Clock.Catch(.16f, .02f); Cams.Bump(pos, 10, 1); base.Fall(h);
        }
        protected bool Tread(float stride)
        {
            if ((footed += Geo.Flat(Velocity).magnitude * Time.deltaTime) < stride) return false; footed = 0; Ev.Step(Town.I.SurfaceAt(pos), pos, 1); Cams.Bump(pos, 5, .1f); return true;
        }
    }
}

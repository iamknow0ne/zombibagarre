using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// One of the infected. It senses and decides a few times a second (Think), and moves and strikes every frame (Tick).
// Attacks live in FoeAttacks.cs, the Bell Warden in Warden.cs.
namespace ZB.Play
{
    public partial class Foe : MonoBehaviour, IHurt
    {
        public bool marked;                                  // the one an event is about
        public enum Mind { Rise, Roam, Hunt, Wind, Strike, Recover, Stagger, Down, Leap, Charge, Dead, Climb }

        public FoeKind kind; public Body body; public Mind mind;
        public float health, maxHealth;
        public float burning, slow, chill, stun, wet, exposed, thermalWait;  // seconds left of each
        public string lastHitBy; public float lastHitAt = -9;
        public float held;                          // gripped by a finishing move
        public bool crawl, armLost, awake, token, veiled; public float plates; public bool Plated => plates > 0;
        protected float damage, speedScale = 1, clock, wait, poiseHit, legHit, armHit, attentionFor, voiceWait, flank, stuckFor, lostFor, pocketFor, wantSpeed;
        protected NavMeshAgent agent; protected Vector3 pos, face, knock, goal, thrust;            // thrust: throwing itself forward, on top of walking
        protected bool sees;
        string burnWeapon; float burnTick, spreadTick, flinch, tintLevel; Dmg tintType; int seed; Vector3 lastPos;
        static readonly Dictionary<string, float> clipLength = new Dictionary<string, float>();

        public Vector3 Pos => pos;
        public virtual Vector3 Chest => body && body.chest ? body.chest.position : pos + Vector3.up * (crawl ? .35f : body.height * .62f);
        public Vector3 Head => body && body.head ? body.head.position : pos + Vector3.up * (crawl ? .4f : body.height * .92f);
        public bool Slowed => slow > 0 || chill > 0;
        public bool Staggered => mind == Mind.Stagger || mind == Mind.Down || stun > 0 || held > 0;
        public bool Winding => mind == Mind.Wind || mind == Mind.Charge;
        public virtual bool Untouchable => false;
        public bool Alive => mind != Mind.Dead && health > 0;
        public Surf Surface => Surf.Flesh;
        public Vector3 Velocity => (pos - lastPos) / Mathf.Max(.001f, Time.deltaTime);

        // ---------- arriving ----------
        public virtual void Begin(FoeKind k, int seed, Vector3 at, float healthScale)
        {
            kind = k; body = GetComponent<Body>(); this.seed = seed; var d = Difficulty.Now;
            maxHealth = health = k.health * healthScale; damage = k.damage * d.damage; speedScale = d.speed * Rng.Range(.9f, 1.15f);
            held = 0; burning = slow = chill = stun = wet = exposed = thermalWait = poiseHit = legHit = armHit = 0; lastHitBy = null; crawl = armLost = awake = token = false;
            knock = Vector3.zero; flank = Rng.Range(-7f, 7f); voiceWait = Rng.Range(1, 6); wait = Rng.Range(.2f, .8f); plates = k.id == "armored" ? 130 * healthScale : 0;
            face = Geo.FlatDir(at, Hero.I.Pos, Vector3.forward); transform.SetPositionAndRotation(at, Quaternion.LookRotation(face)); pos = lastPos = goal = at;
            agent = GetComponent<NavMeshAgent>(); if (!agent) agent = gameObject.AddComponent<NavMeshAgent>();
            agent.enabled = false; agent.agentTypeID = Nav.TypeFor(k.radius); agent.radius = k.radius; agent.height = body.height; agent.updateRotation = false; agent.updateUpAxis = false;
            agent.autoTraverseOffMeshLink = false; agent.autoBraking = false; agent.autoRepath = false; agent.angularSpeed = 0; agent.acceleration = 16; agent.stoppingDistance = 0;
            agent.obstacleAvoidanceType = k.boss ? ObstacleAvoidanceType.NoObstacleAvoidance : ObstacleAvoidanceType.LowQualityObstacleAvoidance; agent.avoidancePriority = k.elite ? 20 : Rng.Range(35, 70);
            agent.enabled = true; if (!agent.isOnNavMesh) agent.Warp(at);
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (c.gameObject.layer == Layer.Limb) Combat.bodies[c] = this;
            veiled = false; tintLevel = 0; thrust = Vector3.zero; stuckFor = lostFor = pocketFor = 0; high = 0; ladder = null; blind = atFoot = climbWait = aloftFor = lostUp = 0; flinch = 0; attentionFor = 0; goal = at;
            mind = Mind.Rise; clock = Mathf.Clamp(body.Act("rise"), .2f, 1.4f);
        }

        // ---------- every frame ----------
        public virtual void Tick(float dt)
        {
            lastPos = pos; pos = transform.position;
            Afflictions(dt); if (!Alive) return;
            clock -= dt; wait -= dt; voiceWait -= dt; attentionFor -= dt; flinch = Mathf.Max(0, flinch - dt); poiseHit = Mathf.Max(0, poiseHit - kind.poise * .6f * dt);
            wantSpeed = 0; thrust = Vector3.zero; Act(dt); Walk(dt); Shove(dt); Aloft(dt);
            if (voiceWait <= 0) Say("idle", Rng.Range(5f, 11f));
            float aim = mind == Mind.Wind || mind == Mind.Strike ? 1 : 0;
            body.Drive(agent.enabled ? agent.velocity + knock + thrust : Velocity, face, Hero.I.Chest, aim);
        }

        protected virtual void Act(float dt)
        {
            if ((stun > 0 || held > 0) && mind != Mind.Leap) { Drop(); return; }
            switch (mind)
            {
                case Mind.Rise: if (clock <= 0) mind = Mind.Roam; break;
                case Mind.Roam: wantSpeed = kind.speed * .55f; break;
                case Mind.Hunt: Hunt(); break;
                case Mind.Wind: Wind(dt); break;
                case Mind.Strike: if (clock <= 0) { mind = Mind.Recover; clock = kind.recover; } break;
                case Mind.Recover: if (clock <= 0) Finish(); break;
                case Mind.Stagger: case Mind.Down: if (clock <= 0) { mind = Mind.Hunt; wait = Mathf.Max(wait, .25f); } break;
                case Mind.Leap: Leaping(dt); break;
                case Mind.Charge: Charging(dt); break;
                case Mind.Climb: Climbing(dt); break;
            }
        }

        // Cross the town, keep an eye on the hero, close in when it is this one's turn.
        void Hunt()
        {
            float d = Geo.FlatDistance(pos, Hero.I.Pos);
            wantSpeed = d < 10 && sees ? kind.rush : kind.speed;
            // Far away and unseen they hurry, so a wave never drags.
            if (d > 15 && !sees) wantSpeed = Mathf.Max(wantSpeed * 1.9f, 3.8f);
            if (!token && d < 3.3f) wantSpeed = kind.speed * .7f; if (Siege.On && high == 0) wantSpeed = Mathf.Max(wantSpeed, kind.rush);
            Look(d < 6 || agent.velocity.sqrMagnitude < .05f ? Geo.FlatDir(pos, Hero.I.Pos, face) : agent.velocity);
            if (wait <= 0 && Hero.I.Alive) TryAttack(d);
        }

        protected void Look(Vector3 dir) { dir.y = 0; if (dir.sqrMagnitude > .01f) face = Vector3.RotateTowards(face, dir.normalized, 9 * Time.deltaTime, 1); }

        void Walk(float dt)
        {
            if (!agent.enabled) return;
            float s = wantSpeed * speedScale * (crawl ? .38f : 1) * (Match.coldFor > 0 ? .3f : chill > 0 ? .3f : slow > 0 ? .55f : 1) * (flinch > 0 ? .35f : 1);
            agent.speed = s; agent.acceleration = s < .1f ? 26 : 14;
            if (s < .05f && agent.velocity.sqrMagnitude < .01f) agent.velocity = Vector3.zero;
            if (thrust != Vector3.zero) agent.Move(thrust * dt);
            if (knock.sqrMagnitude > .02f) { agent.Move(knock * dt); knock *= Mathf.Exp(-7 * dt); } else knock = Vector3.zero;
        }

        // Bodies do not overlap the hero: the small give way, the big do not.
        void Shove(float dt)
        {
            var h = Hero.I; var away = Geo.Flat(pos - h.Pos); float gap = kind.radius + h.body.radius, d = away.magnitude;
            if (d >= gap || d < .001f || !agent.enabled || Mathf.Abs(pos.y - h.Pos.y) > 1.3f) return;
            float share = kind.mass > 2 ? .15f : h.Dodging ? 1 : .6f; agent.Move(away / d * (gap - d) * share);
        }

        // ---------- a few times a second ----------
        public virtual void Think()
        {
            var h = Hero.I; float d = Geo.FlatDistance(pos, h.Pos);
            sees = d < 34 && Geo.Clear(pos + Vector3.up * (crawl ? .5f : 1.5f), h.Chest);
            if (!awake && mind == Mind.Roam) Notice(d);
            if (HighThink(d) || mind != Mind.Hunt || !agent.enabled || !agent.isOnNavMesh) return;
            if (kind.ranged && !crawl) { ThinkRanged(d); return; }
            if (!token && d < 7 && wait <= .3f) token = Horde.TakeTurn(this);
            if (token && d > 11) Drop();
            var ahead = h.Pos + Geo.Flat(h.velocity) * Mathf.Min(.7f, d / 8);        // cut the corner instead of trailing behind
            goal = token || d < 1.4f ? (d > 2.5f ? ahead : h.Pos) : d < 6 ? Horde.Slot(this) : h.Pos + Vector3.Cross(Vector3.up, Geo.FlatDir(pos, h.Pos, face)) * (flank * Mathf.Clamp01((d - 6) / 12));
            if (!Nav.Sample(goal, out goal, 1.5f, kind.radius)) goal = h.Pos;
            Unstick(d); if (mind == Mind.Hunt && agent.enabled) Go(goal);               // in this order: just after Go the path is still being looked for
        }

        void Notice(float d)
        {
            attentionFor -= .12f; bool front = Vector3.Dot(face, Geo.FlatDir(pos, Hero.I.Pos, face)) > .2f;
            if (d < 5 || sees && d < (front ? 22 : 9) || attentionFor < -6) Wake();
            else if (Geo.FlatDistance(pos, goal) < 1.5f || goal == pos) Go(goal = pos + Quaternion.Euler(0, Rng.Range(-70f, 70f), 0) * Geo.FlatDir(pos, Hero.I.Pos, face) * Rng.Range(4f, 8f));
        }
        public void Wake() { if (awake) return; awake = true; if (mind == Mind.Roam || mind == Mind.Rise) mind = Mind.Hunt; Say("alert", Rng.Range(3f, 7f)); }
        public void Heard(Vector3 at, float loud) { if (!awake && mind != Mind.Rise && Geo.FlatDistance(at, pos) < loud) Wake(); }

        protected void Go(Vector3 to)
        {
            if (!agent.isOnNavMesh) { if (Nav.Sample(pos, out var p, 6, kind.radius)) agent.Warp(p); return; }
            agent.SetDestination(to);
        }

        // Something low in the way of a much shorter route: go over it. Otherwise, after a while, slip to open ground.
        void Unstick(float d)
        {
            if (agent.pathPending) return;
            float way = agent.hasPath && !float.IsInfinity(agent.remainingDistance) ? agent.remainingDistance : 999; bool slowWay = agent.pathStatus != NavMeshPathStatus.PathComplete || way > d * 1.7f + 4;
            var to = Geo.FlatDir(pos, Hero.I.Pos, face);
            if (slowWay && d > 1.6f && !crawl && !kind.elite && Nav.Over(pos, to, 1.3f, 1.35f, out var top, out var land)) { Vault(top, land); return; }
            stuckFor = agent.velocity.sqrMagnitude < .04f && wantSpeed > .5f && d > 3 ? stuckFor + .12f : 0;
            // The hero stands in a pocket no path leads into, between a car and a wall: come as near as one can, then clamber over what is left.
            if (d > 5.5f || d < 1.5f || Nav.Straight(pos, Nav.Sample(Hero.I.Pos, out var foot, 1) ? foot : Hero.I.Pos, kind.radius)) pocketFor = 0; else if (agent.velocity.sqrMagnitude < 1) pocketFor += .12f;
            if (pocketFor > .8f && !crawl && !kind.elite && Mathf.Abs(Hero.I.Pos.y - pos.y) < .8f && Nav.Sample(Hero.I.Pos - to * 1.1f, out var beside, 1.2f, kind.radius)) { pocketFor = 0; Vault(Vector3.Lerp(pos, beside, .5f) + Vector3.up * .9f, beside); return; }
            lostFor = agent.velocity.sqrMagnitude < .3f && (agent.pathStatus != NavMeshPathStatus.PathComplete || !agent.hasPath && d > 5 && wantSpeed > .5f) && (d > 6 || !sees && d > 3) ? lostFor + .12f : 0;
            // No way through, or wedged: turn up somewhere sensible, where nobody is looking.
            if ((stuckFor > 3 || lostFor > 5) && (!Waves.Seen(pos) || lostFor > 9)) { if (Free(out var free)) agent.Warp(free); stuckFor = lostFor = 0; }
        }

        // A place from which the hero can really be reached: a gate, or some corner out of view.
        bool Free(out Vector3 at)
        {
            if (Nav.Sample(Waves.Gate(16, 40), out at, 4, kind.radius) && Nav.Reaches(at, kind.radius)) return true; var h = Hero.I.Pos;
            for (int i = 0; i < 10; i++) { var p = h + Geo.FromYaw(Rng.Range(0f, 360f)) * Rng.Range(14f, 30f); if (Nav.Sample(p, out at, 4, kind.radius) && !Waves.Seen(at) && Nav.Reaches(at, kind.radius)) return true; } return false;
        }

        // ---------- fire, frost, shock ----------
        void Afflictions(float dt)
        {
            slow -= dt; chill -= dt; stun -= dt; held -= dt; wet -= dt; exposed -= dt; thermalWait -= dt;
            if (burning > 0) Burn(dt);
            var type = burning > 0 ? Dmg.Fire : stun > 0 ? Dmg.Shock : chill > 0 ? Dmg.Frost : tintType; float want = burning > 0 || stun > 0 || chill > 0 ? 1 : 0;
            if (want == 0 && tintLevel == 0) return;
            if (type != tintType && tintLevel > 0) { body.Tint(tintType, 0); tintLevel = 0; }
            tintType = type; float next = Mathf.MoveTowards(tintLevel, want, dt * 1.6f); if (next != tintLevel) body.Tint(tintType, tintLevel = next);
        }
        void Burn(float dt)
        {
            burning -= dt; burnTick += dt; spreadTick += dt;
            if (spreadTick > .4f) { spreadTick = 0; foreach (var o in Horde.alive) if (o != this && o.Alive && o.wet <= 0 && o.burning < 1.5f && Geo.FlatDistance(o.pos, pos) < kind.radius + o.kind.radius + .5f) o.Ignite(2.8f, burnWeapon); }
            if (burnTick < .25f) return;
            float t = burnTick; burnTick = 0;
            Combat.Strike(this, new Blow { amount = 18 * t, type = Dmg.Fire, weapon = burnWeapon, periodic = true, point = Chest, dir = Vector3.up, normal = Vector3.up, limb = Limb.Chest });
        }
        public static System.Action<Body, float> Lit = delegate { }; public static System.Action<Body, Limb> Cut = delegate { };      // for effects
        public void Ignite(float seconds, string weapon) { if (wet > 0 || seconds <= burning + .4f) return; burning = seconds; Lit(body, seconds); burnWeapon = weapon; }
        public void Quench() { burning = 0; }
        public void Shock(float seconds) { slow = Mathf.Max(slow, seconds); if (!kind.boss) { stun = Mathf.Max(stun, seconds * (kind.elite ? .35f : .7f)); Drop(); } }
        // Taken off the street without dying.
        public void Leave() { Quit(); Tells.Cancel(this); if (agent) agent.enabled = false; if (veiled) { veiled = false; body.Hidden(false); } mind = Mind.Dead; health = 0; }
        public void Hold(float seconds) { Drop(); held = Mathf.Max(held, seconds); }
        public virtual void Smoulder(float amount) { }

        // ---------- being hit ----------
        // Armour, plates, phases: what is left of a blow. 0 means it did nothing.
        public virtual float Soak(float amount, ref Blow b)
        {
            if (!Plated || b.periodic) return amount;
            bool front = Vector3.Dot(b.dir, face) < -.25f, covered = b.limb == Limb.Chest || b.limb == Limb.Belly || b.limb == Limb.Head;
            if (b.type == Dmg.Fire || b.type == Dmg.Shock || b.type == Dmg.Frost || !front || !covered) return amount;
            float bite = b.type == Dmg.Blast ? 2 : b.type == Dmg.Blunt ? 3 : b.weapon == "marksman" || b.weapon == "axe" ? 1.6f : 1; plates -= amount * bite;
            Ev.Impact(b.point, b.normal, b.dir, Surf.Metal, b.type);
            if (plates > 0) return amount * (b.limb == Limb.Head ? .45f : .18f);
            Ev.Broke(b.point, Surf.Metal, .5f); body.Act("plates"); Stagger(1.1f); Clock.Catch(.05f); return amount * .5f;
        }

        public virtual void React(in Hit h, in Blow b)
        {
            Ev.FoeHit(this.body, h); if (b.periodic) return;
            body.Flinch(h); Wake(); flinch = Mathf.Max(flinch, .16f);
            knock += Geo.Flat(b.dir) * (b.shove / (70 * kind.mass)); knock = Vector3.ClampMagnitude(knock, 11);
            if (h.killing) return;
            if (voiceWait > -99 && Rng.Chance(.25f)) Say("pain", Rng.Range(2f, 5f));
            Maim(h, b);
            // A heavy blow breaks off whatever was being wound up: the body shows it, so the attack must not come out of nowhere.
            if (b.shove >= (kind.elite || Plated ? 90 : 26) && mind == Mind.Wind) Stagger(.5f);
            poiseHit += b.amount * .55f + b.shove * .35f;
            if (b.shove > 150 && kind.mass < 2 && b.type == Dmg.Blast) KnockDown(); else if (poiseHit > kind.poise || b.finisher && !kind.elite) Stagger(b.finisher ? 1.1f : .75f);
        }

        // Enough damage to a leg takes it off; from then on it crawls.
        void Maim(in Hit h, in Blow b)
        {
            if (kind.boss || b.amount < 10) return; bool cuts = b.type == Dmg.Blade, blast = b.type == Dmg.Blast && b.amount > 55;
            bool leg = b.limb >= Limb.ThighL, arm = b.limb >= Limb.ArmL && b.limb <= Limb.ForearmR;
            if (leg) legHit += b.amount; if (arm) armHit += b.amount;
            if (!crawl && (legHit > maxHealth * .38f || leg && cuts && Rng.Chance(.45f) || blast && Rng.Chance(.5f))) { var l = leg ? b.limb : Rng.Chance(.5f) ? Limb.ThighL : Limb.ThighR; body.Sever(l, h); Cut(body, l); Crawl(); }
            else if (!armLost && (armHit > maxHealth * .34f || arm && cuts && Rng.Chance(.5f))) { armLost = true; damage *= .7f; body.Sever(arm ? b.limb : Limb.ForearmL, h); }
        }
        void Crawl()
        {
            crawl = true; damage *= .7f; agent.radius = .3f; agent.height = .7f; agent.avoidancePriority = 75; if (mind != Mind.Leap) { Drop(); mind = Mind.Stagger; clock = .9f; }
        }

        public void Stagger(float seconds)
        {
            if (kind.boss || mind == Mind.Leap || mind == Mind.Rise) return;
            Drop(); poiseHit = 0; mind = Mind.Stagger; clock = Mathf.Max(clock, seconds); wait = Mathf.Max(wait, seconds);
        }
        void KnockDown() { Drop(); poiseHit = 0; mind = Mind.Down; clock = 1.5f; }

        // Give up the turn and whatever was being wound up.
        protected void Drop()
        {
            if (token) { token = false; Horde.GiveTurn(this); }
            Tells.Cancel(this); if (mind == Mind.Wind || mind == Mind.Charge || mind == Mind.Strike) { mind = Mind.Hunt; wait = Mathf.Max(wait, .5f); }
        }

        public virtual void Hurt(in Hit h)
        {
            Combat.Strike(this, new Blow { amount = h.amount, shove = h.force, type = h.type, point = h.point, dir = h.dir, normal = h.normal, limb = h.limb, weapon = null });
        }

        public virtual void Fall(in Hit h)
        {
            if (veiled) { veiled = false; body.Hidden(false); }
            Quit(); Drop(); mind = Mind.Dead; health = 0; Say("death", 99);
            if (agent) agent.enabled = false;
            bool tears = h.type == Dmg.Blade && h.amount > 45 || h.type == Dmg.Blast || h.limb == Limb.Head && h.amount > 40;
            if (tears) { body.Sever(h.limb == Limb.None || h.limb == Limb.Chest || h.limb == Limb.Belly ? (h.type == Dmg.Blade ? Limb.Head : Rng.Chance(.5f) ? Limb.ForearmL : Limb.ShinR) : h.limb, h); if (h.limb == Limb.Head || h.type == Dmg.Blade) Cut(body, Limb.Head); }
            if (kind.id == "volatile") Shots.Later(pos, .35f, 2.6f, damage * 2.4f, .42f);
            Ev.FoeDied(body, h); body.Die(h);
        }

        protected void Say(string what, float quiet) { voiceWait = quiet; Ev.Voice(body, what); }

        // Plays an attack at a speed that lands its blow about when wanted, and answers when it really will.
        // The cast knows where the blow is in each clip; without it, it is taken to be at FoeKind.Contact.
        public static System.Func<Body, string, float> ContactOf;
        protected float Play(string action, float want)
        {
            string key = kind.id + action; bool knows = ContactOf != null;
            if (!clipLength.TryGetValue(key, out float natural)) { float length = body.Act(action); clipLength[key] = natural = Mathf.Max(.08f, knows ? ContactOf(body, action) : length * FoeKind.Contact); }
            float rate = Mathf.Clamp(natural / Mathf.Max(.05f, want), .5f, 2.2f); body.Act(action, rate); if (!knows || action == "roar") return want;
            float real = ContactOf(body, action); clipLength[key] = Mathf.Lerp(natural, real * rate, .5f); return Mathf.Clamp(real, want * .7f, want * 1.4f);
        }
    }
}

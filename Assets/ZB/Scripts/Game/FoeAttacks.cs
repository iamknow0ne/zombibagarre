using UnityEngine;

// How each kind attacks. The order is always the same: a tell long enough to read, a blow, a moment of weakness.
namespace ZB.Play
{
    public partial class Foe
    {
        enum Move { Swipe, Slam, Charge, Spit, Leap, Burst, Ram }
        Move move; Vector3 leapFrom, leapTo, chargeDir, spot; float leapTop, leapTime, leapLength, special, chargeLeft; bool vaulting, landed, struckHero;

        // ---------- choosing ----------
        void TryAttack(float d)
        {
            float gap = d - kind.radius - Hero.I.body.radius; bool level = Mathf.Abs(pos.y - Hero.I.Pos.y) < 1.4f;
            if (kind.ranged && !crawl) { if (!sees && !LobsBlind(d) || d > 14 || d < 3.5f && gap > .8f) return; if (gap < .8f) { if (Horde.TakeTurn(this)) { token = true; Swipe(); } return; } if (Horde.TakeTurn(this)) { token = true; Spit(); } return; }
            if (!level) return;
            if (kind.id == "volatile") { if (gap < 1.1f) Burst(); return; }
            if (gap < kind.reach * .8f + (crawl ? 0 : kind.lunge * .75f) && (token || Horde.TakeTurn(this))) { token = true; if (kind.id == "brute") Slam(); else Swipe(); return; }
            if (Time.time < special || !sees || crawl) return;
            if (kind.id == "runner" && token && d > 3.2f && d < 6.5f && Nav.Straight(pos, Hero.I.Pos)) Pounce();
            if (kind.id == "brute" && d > 6 && d < 15 && Nav.Straight(pos, Hero.I.Pos, kind.radius) && Horde.TakeTurn(this)) { token = true; StartCharge(); }
        }

        void ThinkRanged(float d)
        {
            var h = Hero.I; var away = Geo.FlatDir(h.Pos, pos, face);
            if (sees && d < 5) Go(goal = pos + away * 4);
            else if (sees && d < 10.5f) Go(goal = pos + Vector3.Cross(Vector3.up, away) * Mathf.Sign(flank) * 1.2f);
            else Go(goal = sees ? h.Pos + away * 8 : h.Pos);                                  // no line of fire: come round the corner
        }

        void Prepare(Move m, float seconds, string action)
        {
            move = m; mind = Mind.Wind; struckHero = false; clock = Play(action, seconds); if (Rng.Chance(.7f)) Say("attack", Rng.Range(2f, 5f));
        }
        void Finish() { if (token) { token = false; Horde.GiveTurn(this); } mind = Mind.Hunt; wait = kind.wait * Rng.Range(.8f, 1.4f); }

        void Swipe() { Prepare(Move.Swipe, kind.windup * Rng.Range(.92f, 1.12f), Rng.Chance(.5f) && kind.id != "runner" ? "attack2" : "attack"); }
        void Slam() { Prepare(Move.Slam, kind.windup, "attack"); spot = pos + face * 1.1f; Tells.Disc(this, spot, 2.9f, clock); }
        void Burst() { Prepare(Move.Burst, kind.windup, "roar"); Tells.Disc(this, pos, 2.9f, kind.windup); }
        void Spit()
        {
            Prepare(Move.Spit, body is ZB.Cast.FoeBody f && f.look.id == "mildew" ? .9f : kind.windup, "spit"); var h = Hero.I;       // the garden's spitter leans back and fills first
            // Aims where the hero is going, a little short of perfect.
            spot = h.Pos + Vector3.ClampMagnitude(Geo.Flat(h.velocity) * .55f, 3); if (Geo.Ground(spot, out var g)) spot = g; Tells.Disc(this, spot, 1.7f, clock + Shots.AcidTime(pos, spot));
        }
        void StartCharge()
        {
            special = Time.time + 9; Prepare(Move.Charge, 1.05f, "roar"); chargeDir = Geo.FlatDir(pos, Hero.I.Pos, face); chargeLeft = Mathf.Min(16, Geo.FlatDistance(pos, Hero.I.Pos) + 4.5f);
            Tells.Lane(this, pos, chargeDir, chargeLeft, kind.radius * 2 + .5f, 1.05f);
        }
        void Pounce() { special = Time.time + Rng.Range(4f, 7f); Prepare(Move.Leap, .42f, "roar"); }

        // ---------- winding up ----------
        void Wind(float dt)
        {
            var to = Geo.FlatDir(pos, Hero.I.Pos, face);
            switch (move)
            {
                case Move.Swipe:
                    if (clock > .14f) Look(to);                                           // the last instant is committed: sidestep it
                    if (clock < .3f && !crawl && Geo.FlatDistance(pos, Hero.I.Pos) > kind.radius + .75f) thrust = face * Mathf.Max(kind.lunge / .3f, 2);
                    break;
                case Move.Charge: if (clock > .3f) { Look(to); chargeDir = face; Tells.Aim(this, pos, face); } break;
                case Move.Leap: Look(to); break;
                case Move.Spit: if (clock > .25f) Look(Geo.FlatDir(pos, spot, face)); break;
                case Move.Burst: if (clock > .3f) { wantSpeed = 1.6f; Look(to); Go(Hero.I.Pos); Tells.Aim(this, pos, face); } body.Tint(Dmg.Fire, .5f + .5f * Mathf.Sin(clock * 40)); break;
            }
            if (clock > 0) return;
            Release();
        }

        void Release()
        {
            mind = Mind.Strike; clock = .12f;
            switch (move)
            {
                case Move.Swipe: Claw(); break;
                case Move.Slam: SlamDown(); break;
                case Move.Spit: Shots.Acid(this, Head + face * .2f, spot, damage); break;
                case Move.Charge: mind = Mind.Charge; clock = 2.5f; struckHero = false; break;
                case Move.Leap: LeapAt(); break;
                case Move.Burst: SelfDestruct(); break;
                case Move.Ram: Rammed(); break;
            }
        }

        // The blow of an arm: near enough, in front, on the same floor.
        void Claw()
        {
            var h = Hero.I; GameDev.clawed++; if (!Touches(kind.reach + .15f, 65)) return; GameDev.clawLanded++;
            h.Hurt(new Hit { amount = damage, force = 45 * kind.mass, type = Dmg.Blunt, point = h.Chest - face * .25f, dir = face, normal = -face, weapon = "", by = body, limb = Limb.Chest });
        }
        protected bool Touches(float reach, float halfAngle)
        {
            var h = Hero.I; var to = Geo.Flat(h.Pos - pos); float d = to.magnitude - kind.radius - h.body.radius;
            return h.Alive && d < reach && Mathf.Abs(h.Pos.y - pos.y) < 1.4f && (d < .15f || Vector3.Angle(face, to) < halfAngle);
        }

        void SlamDown()
        {
            Cams.Bump(spot, 3, .55f); Ev.Blast(spot, 1.2f, Dmg.Blunt); var h = Hero.I;
            var hit = new Hit { amount = 60, force = 500, type = Dmg.Blunt, point = spot, dir = Vector3.down, normal = Vector3.up, weapon = "" }; if (Town.I) Town.I.Damage(spot, 1.6f, hit);
            if (Geo.FlatDistance(h.Pos, spot) < 2.9f && Mathf.Abs(h.Pos.y - pos.y) < 1.2f) h.Hurt(new Hit { amount = damage, force = 260, type = Dmg.Blunt, point = h.Pos, dir = Geo.FlatDir(spot, h.Pos, face), normal = Vector3.up, weapon = "", by = body });
        }

        void SelfDestruct()
        {
            var at = pos; health = 0; var h = new Hit { amount = 200, force = 300, type = Dmg.Blast, point = Chest, dir = Vector3.up, normal = Vector3.up, killing = true, weapon = "", by = body, limb = Limb.Chest };
            Match.Gone(this); Drop(); mind = Mind.Dead; agent.enabled = false; Ev.FoeDied(body, h); body.Sever(Limb.Head, h); body.Die(h);
            Combat.Blast(at + Vector3.up * .8f, 2.9f, damage * 2.4f, Dmg.Blast, null, .42f, true);
        }

        // ---------- the brute's charge ----------
        void Charging(float dt)
        {
            float step = 9 * speedScale * dt; chargeLeft -= step; face = chargeDir; thrust = chargeDir * 9 * speedScale;
            foreach (var o in Horde.alive) if (o != this && o.kind.mass < 2 && Geo.FlatDistance(o.pos + chargeDir * -.2f, pos) < kind.radius + o.kind.radius + .1f) o.Push(Quaternion.Euler(0, 65 * Mathf.Sign(Vector3.Cross(chargeDir, o.pos - pos).y), 0) * chargeDir * 6);
            var h = Hero.I;
            if (!struckHero && Touches(.35f, 80))
            {
                struckHero = true; h.Hurt(new Hit { amount = damage * 1.25f, force = 420, type = Dmg.Blunt, point = h.Chest, dir = chargeDir, normal = -chargeDir, weapon = "", by = body }); if (h.LastHurtLanded) chargeLeft = Mathf.Min(chargeLeft, 1);
            }
            bool wall = Physics.SphereCast(pos + Vector3.up * 1.1f, .35f, chargeDir, out var r, kind.radius + .45f, Layer.Solid, QueryTriggerInteraction.Ignore);
            if (wall) { Crash(r); return; }
            if (chargeLeft <= 0 || clock <= 0) { mind = Mind.Recover; clock = kind.recover * .7f; }
        }
        void Crash(in RaycastHit r)
        {
            Cams.Bump(r.point, 3, .7f); Ev.Impact(r.point, r.normal, chargeDir, Town.I.SurfaceAt(r.point), Dmg.Blunt);
            Town.I.Damage(r.point, 1.8f, new Hit { amount = 260, force = 1400, type = Dmg.Blunt, point = r.point, dir = chargeDir, normal = r.normal, weapon = "", by = body });
            agent.velocity = Vector3.zero; Drop(); poiseHit = 0; mind = Mind.Stagger; clock = 1.7f; Say("pain", 3);
        }
        public void Push(Vector3 v) { knock = Vector3.ClampMagnitude(knock + v, 8); flinch = .3f; }

        // ---------- in the air: pouncing on the hero, or over a car ----------
        void LeapAt()
        {
            var h = Hero.I; var to = h.Pos + Geo.Flat(h.velocity) * .18f - Geo.FlatDir(pos, h.Pos, face) * .5f;
            if (!Nav.Sample(to, out to, 1.5f, kind.radius) || !Nav.Straight(pos, to, kind.radius)) { mind = Mind.Recover; clock = .2f; return; }
            Jump(to, 1.05f, .46f); body.Act("leap"); vaulting = false;
        }
        void Vault(Vector3 top, Vector3 land)
        {
            GameDev.climbed++; float height = top.y - pos.y + .35f; bool quick = kind.id == "runner" || kind.id == "volatile"; Jump(land, height, quick ? .5f : 1.05f); body.Act("leap", quick ? 1 : .6f); vaulting = true;
        }
        void Jump(Vector3 to, float top, float seconds)
        {
            leapFrom = pos; leapTo = to; leapTop = top; leapLength = seconds; leapTime = 0; mind = Mind.Leap; landed = false; agent.enabled = false; face = Geo.FlatDir(pos, to, face);
        }
        void Leaping(float dt)
        {
            leapTime += dt; float u = Mathf.Clamp01(leapTime / leapLength); var p = Vector3.Lerp(leapFrom, leapTo, u); p.y += 4 * u * (1 - u) * leapTop; transform.position = p; pos = p;
            if (!vaulting && !landed && u > .55f && Touches(.35f, 90)) { landed = true; Claw(); }
            if (u < 1) return;
            if (high != 2) { agent.enabled = true; agent.Warp(leapTo); } mind = Mind.Recover; clock = vaulting ? .15f : .55f; Dragged();
        }
    }
}

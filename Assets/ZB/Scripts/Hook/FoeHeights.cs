using UnityEngine;

// The infected off the ground. They climb after whoever sits on a roof: up walls and over each other, then across the tiles, and down again when he is gone.
// A foe up there has no path to follow: the roofs are small, so it walks straight, feels for the edge, leaps gaps and pulls itself over ledges.
namespace ZB.Play
{
    public partial class Foe
    {
        int high;                                                                     // 0 in the street, 1 on a wall, 2 on a roof, 3 falling
        Ladder ladder; float atFoot; public bool AtFoot => atFoot > 0 && high == 0; public bool Able => Climbs && mind != Mind.Dead; float climbGone, climbWait, aloftFor, lostUp, drop; Vector3 climbAt; float climbLean; public bool High => high > 0;
        protected virtual bool Climbs => kind.id != "brute" && !kind.boss && (!kind.ranged || blind > 8 || crawl); float blind;
        float ClimbSpeed => (kind.id == "runner" ? 3.6f : kind.id == "volatile" ? 2.6f : kind.id == "armored" ? 1.5f : 2.0f) * (crawl ? .6f : 1) * (slow > 0 || chill > 0 ? .5f : 1);

        // Instead of the usual thinking while the hero is up. True when it has been dealt with.
        bool HighThink(float d)
        {
            if (high > 0) return true; if (!Rooftops.on) return false; climbWait -= .12f;
            if (!Siege.On || mind != Mind.Hunt) { Quit(); return false; }
            if (!Climbs && kind.ranged) { Snipe(d); return true; } if (kind.id == "brute") { Batter(); return true; } if (!Climbs) return false;
            if (ladder == null || !Siege.ladders.Contains(ladder) || climbWait <= 0) { Quit(); ladder = Siege.For(pos, true); climbWait = 4; if (ladder != null) ladder.taken++; }
            if (ladder == null)
            {   // no wall anyone can walk to: after a while they come over an edge that is out of sight
                aloftFor += .12f; if (aloftFor > 3 && !Waves.Seen(pos)) { ladder = Siege.For(pos, false); if (ladder != null && !Waves.Seen(ladder.edge) && StartClimb()) { ladder.taken++; return true; } ladder = null; aloftFor = 1.5f; } Go(Hero.I.Pos); return true;
            }
            if (Geo.FlatDistance(pos, ladder.foot) > 1.3f || Mathf.Abs(pos.y - ladder.foot.y) > 1.6f) { atFoot = 0; Go(ladder.foot); return true; }
            climbWait = 4; if (!(((atFoot += .12f) > 5.5f || Siege.Go) && StartClimb())) { face = -ladder.way; if (Rng.Chance(.06f)) body.Act("attack", .8f); if (Rng.Chance(.03f)) Say("attack", 2); } return true;
        }
        void Quit() { atFoot = 0; if (ladder != null) ladder.taken = Mathf.Max(0, ladder.taken - 1); ladder = null; }

        bool StartClimb()
        {
            if (high == 0 && Siege.Full || !ladder.Room(ClimbSpeed * speedScale, out float side)) return false; Drop(); high = 1; mind = Mind.Climb; agent.enabled = false; aloftFor = lostUp = climbGone = 0; climbAt = ladder.foot + Vector3.Cross(Vector3.up, ladder.way) * side; if (!ladder.street) { pos = climbAt; transform.position = pos; } Say("attack", 3); return true;
        }
        void Climbing(float dt)
        {
            if (ladder == null) { FallOff(); return; } face = -ladder.way; float rise = ladder.edge.y - climbAt.y; climbGone += ClimbSpeed * speedScale * (Match.coldFor > 0 ? .3f : 1) * dt; float u = Mathf.Clamp01(climbGone / Mathf.Max(.5f, rise));
            var on = climbAt + Vector3.up * climbGone; var top = ladder.edge + ladder.way * .34f; on.x = Mathf.Lerp(climbAt.x, top.x, u); on.z = Mathf.Lerp(climbAt.z, top.z, u); pos = Vector3.Lerp(transform.position, on, 1 - Mathf.Exp(-12 * dt)); transform.position = pos; body.Cling(ladder.way);
            if (climbGone < rise + .15f) return; var land = ladder.land; Quit(); high = 2; Jump(land, .55f, kind.id == "runner" ? .3f : .5f); body.Act("leap", 1); vaulting = true;
        }

        // On a wall or on the tiles, once a frame, when nothing else moves it.
        void Aloft(float dt)
        {
            if (high == 0 || mind == Mind.Leap || mind == Mind.Dead) return; if (high == 3) { Falling(dt); return; }
            if (high == 1) { if (mind != Mind.Climb) FallOff(); return; }                    // hit hard enough to lose its grip
            var h = Hero.I; float s = wantSpeed * speedScale * (crawl ? .38f : 1) * (Match.coldFor > 0 ? .3f : chill > 0 ? .3f : slow > 0 ? .55f : 1) * (flinch > 0 ? .35f : 1); float d = Geo.FlatDistance(pos, h.Pos);
            bool level = h.OnRoof && Mathf.Abs(h.Pos.y - pos.y) < 9; bool under = h.Pos.y - pos.y > 1.7f && d < 3.2f; var goal = level && !under && !token && d < 5 && d > 1.3f ? Horde.Slot(this) : h.Pos; var way = Geo.FlatDir(pos, goal, face); if (Geo.FlatDistance(pos, goal) < .35f) s = 0;
            var v = way * s; foreach (var o in Horde.alive) { if (o == this || o.high != 2 || !o.Alive) continue; var off = Geo.Flat(pos - o.pos); float gap = kind.radius + o.kind.radius + .12f, m = off.magnitude; if (m < gap && m > .001f) v += off / m * (gap - m) * 6; }
            { var off = Geo.Flat(pos - h.Pos); float gap = kind.radius + h.body.radius, m = off.magnitude; if (m < gap && m > .001f && Mathf.Abs(h.Pos.y - pos.y) < 1.3f) v += off / m * (gap - m) * 9; }
            v += thrust + knock; if (knock.sqrMagnitude > .02f) knock *= Mathf.Exp(-6 * dt); else knock = Vector3.zero;
            if (!Step(v * dt, knock.sqrMagnitude > 9)) { if (mind == Mind.Hunt) Onward(way, level, dt); } else if (under) { lostUp += dt; if (mind == Mind.Hunt) Onward(way, level, 0); } else lostUp = Mathf.Max(0, lostUp - dt); if (high != 2 || mind == Mind.Leap) return;
            aloftFor += dt; if (!level && mind == Mind.Hunt && d < 30 || lostUp > 3.5f) Down(way);
        }
        // One step on the tiles. False at an edge or against a wall. Pushed hard it goes over.
        bool Step(Vector3 by, bool pushed)
        {
            var p = pos + by; if (by.sqrMagnitude > 1e-8f && Physics.Raycast(pos + Vector3.up * .8f, by.normalized, kind.radius + by.magnitude, Layer.Solid, QueryTriggerInteraction.Ignore)) p = pos;
            if (!Physics.Raycast(p + Vector3.up * 1.1f, Vector3.down, out var h, 2.4f, Layer.Solid, QueryTriggerInteraction.Ignore) || h.normal.y < .5f) { if (pushed || !Physics.Raycast(pos + Vector3.up * 1.1f, Vector3.down, 2.6f, Layer.Solid, QueryTriggerInteraction.Ignore)) FallOff(); return false; }
            if (h.point.y < Town.I.Height(p) + 1)
            {   // stepped down to the ground: back to ordinary walking, or, where no path leads (a yard, under a roof), not down there at all
                if (Nav.Sample(h.point, out var street, 1.2f, kind.radius) && Nav.Reaches(street, kind.radius)) { high = 0; lostUp = 0; pos = street; transform.position = street; agent.enabled = true; agent.Warp(street); return true; }
                if (pos.y > h.point.y + .5f) return false;
            }
            bool moved = p != pos || by.sqrMagnitude < 1e-7f; p.y = Mathf.MoveTowards(pos.y, h.point.y, Time.deltaTime * 7); pos = p; transform.position = p; return moved;
        }
        void Onward(Vector3 way, bool level, float dt)
        {
            float h9 = Hero.I.Pos.y; lostUp += dt; if (climbWait > 0) { climbWait -= dt; return; } climbWait = .35f; bool quick = kind.id == "runner" || kind.id == "volatile";
            if (level && Rooftops.Across(pos, way, quick ? 4.6f : 3.2f, out var land)) { vaulting = true; Jump(land, .8f, quick ? .5f : .8f); body.Act("leap", quick ? 1 : .7f); return; }
            if (level && Rooftops.Climb(pos, way, 2.7f, out land)) { vaulting = true; Jump(land, .5f + Mathf.Max(0, land.y - pos.y) * .3f, .75f); body.Act("leap", .8f); return; }
            if (level && h9 > pos.y + 1.5f && Rooftops.Climb(pos, way, 7.5f, out land)) { ladder = new Ladder { foot = pos, edge = land - way * .75f, land = land, way = -way, street = true }; StartClimb(); return; }
            // round the chimney, or along the gutter
            for (int i = 0; i < 4; i++) { var side = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (45 + i / 2 * 40) * Mathf.Sign(flank), 0) * way; if (Step(side * .12f, false)) return; if (high != 2) return; }
        }
        // Nobody left up here to eat: over the edge and down to the street, or to the next roof on the way.
        void Down(Vector3 way)
        {
            if (climbWait > 0) return; climbWait = .5f; for (int i = 0; i < 9; i++)
            {
                var dir = Quaternion.Euler(0, (i + 1) / 2 * 22 * (i % 2 == 0 ? 1 : -1), 0) * way; for (float t = 1; t < 3.4f; t += .8f)
                {
                    var p = pos + dir * t; float g = Town.I.Height(p); if (Rooftops.Top(p, pos.y + 1.5f, out var h, 40) && h.point.y > g + 1.4f) continue; if (!Nav.Sample(new Vector3(p.x, g, p.z), out var land, 1.6f, kind.radius) || !Nav.Reaches(land, kind.radius)) continue;
                    high = 0; lostUp = 0; vaulting = true; Jump(land, .6f, .45f + Mathf.Sqrt(Mathf.Max(0, pos.y - land.y)) * .24f); body.Act("leap", .8f); return;
                }
            }
            if (lostUp < 9 || Waves.Seen(pos) && !(lostUp > 14 && Physics.Raycast(pos + Vector3.up * 1.9f, Vector3.up, 30, Layer.Solid, QueryTriggerInteraction.Ignore))) return; if (Free(out var free)) { high = 0; lostUp = 0; pos = free; transform.position = free; agent.enabled = true; agent.Warp(free); }          // shut in up there, and nobody looking
        }

        void FallOff() { Quit(); high = 3; drop = 0; climbGone = pos.y; agent.enabled = false; if (mind != Mind.Dead) { Drop(); mind = Mind.Down; clock = 9; } }
        void Falling(float dt)
        {
            drop += 20 * dt; float g = Town.I.Height(pos); var p = pos + (knock * .6f + Vector3.down * drop) * dt; bool roof = Physics.Raycast(pos + Vector3.up * .4f, Vector3.down, out var h, .5f + drop * dt, Layer.Solid, QueryTriggerInteraction.Ignore) && h.normal.y > .5f && h.point.y > g + 1.4f;
            if (!roof && p.y > g) { pos = p; transform.position = p; return; } float far = climbGone - (roof ? h.point.y : g); mind = Mind.Down; clock = 1.4f; Ev.Step(Town.I.SurfaceAt(pos), pos, 1);
            if (roof) { pos = h.point; transform.position = pos; high = 2; } else { high = 0; p.y = g; if (!Nav.Sample(p, out var land, 5, kind.radius)) land = p; pos = land; transform.position = land; agent.enabled = true; agent.Warp(land); }
            if (far > 3) Hurt(new Hit { amount = (far - 2.5f) * 9, force = 60, type = Dmg.Blunt, point = pos + Vector3.up * .3f, dir = Vector3.down, normal = Vector3.up, limb = Limb.ThighL, weapon = "" });
        }

        // ---------- those who do not climb ----------
        float stanceIn; Vector3 stance;
        // The spitter looks for a place from which the edge does not hide him, and lobs over it if there is none.
        void Snipe(float d)
        {
            blind = sees ? Mathf.Max(0, blind - .5f) : blind + .12f; if (sees && d < 13) { if (d < 5) Go(goal = pos + Geo.FlatDir(Hero.I.Pos, pos, face) * 5); else Go(goal = pos); return; }
            if ((stanceIn -= .12f) <= 0) { stanceIn = 2.2f; stance = Hero.I.Pos; float best = -99; for (int i = 0; i < 10; i++) { var p = Hero.I.Pos + Geo.FromYaw(Rng.Range(0f, 360f)) * Rng.Range(8f, 14.5f); p.y = Town.I.Height(p); if (!Nav.Sample(p, out p, 3) || !Nav.Reaches(p)) continue; float s = (Geo.Clear(p + Vector3.up * 1.5f, Hero.I.Chest) ? 20 : 0) - Geo.FlatDistance(p, pos) * .5f; if (s > best) { best = s; stance = p; } } }
            Go(goal = stance);
        }
        bool LobsBlind(float d) { return Rooftops.on && Siege.On && Siege.held > 3 && d < 14 && d > 3; }

        // The brute goes for the house itself. A weak one comes down; a sound one shakes, and so does whoever stands on it.
        void Batter()
        {
            if (!Siege.Wall(pos, kind.radius, out var foot, out var way)) { Go(Hero.I.Pos); return; } if (Geo.FlatDistance(pos, foot) > 1.5f) { Go(foot); return; } face = -way; if (wait > 0) return;
            wait = 2.6f; mind = Mind.Wind; move = Move.Ram; ram = -way; clock = Play("attack2", .95f); Say("attack", 2);
        }
        Vector3 ram;
        void Rammed()
        {
            var p = pos + ram * (kind.radius + .5f) + Vector3.up * 1.2f; Cams.Bump(p, 5, .6f); Ev.Impact(p, -ram, ram, Surf.Stone, Dmg.Blunt); Town.I.Damage(p, 1.4f, new Hit { amount = 170, force = 1200, type = Dmg.Blunt, point = p, dir = ram, normal = -ram, weapon = "", by = body });
            if (Hero.I.OnRoof && Geo.FlatDistance(pos, Hero.I.Pos) < 9) Hero.I.Shaken(.22f);
        }
    }
}

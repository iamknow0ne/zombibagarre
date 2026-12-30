using System.Collections.Generic;
using UnityEngine;

// Blades: three-cut chains with real edges, a shove when holding a gun, and finishing moves on foes that reel.
namespace ZB.Play
{
    public sealed class Swing
    {
        public WeaponDef def; public int combo; public float t, contact, cutEnd, length, from, to; public Vector3 dir; public bool finisher, waved, hasWall; public int landed;
        public readonly HashSet<Foe> hit = new HashSet<Foe>(); public readonly HashSet<IHurt> props = new HashSet<IHurt>(); public Vector3 lastA, lastB; public bool hasLast;
    }

    public sealed partial class Hero
    {
        public float Due => swing != null ? swing.contact : -1;                      // seconds from the press to the blow, for the trials
        Swing swing; readonly Swing cut = new Swing(); int chain; float lastSwing = -9, shoveWait, shoveAt = -1; Foe victim; Vector3 finishFrom, finishTo; bool struck; bool heavy;
        static readonly Collider[] touched = new Collider[24];

        // Melee button: finish what reels; otherwise cut with a blade or shove with a gun.
        // A thumb on a button does not aim: on touch the blow turns to whoever stands closest, one who reels first.
        Vector3 Closest(Vector3 otherwise)
        {
            if (Run.device != "touch") return otherwise; float best = 2.4f; var to = otherwise; foreach (var f in Horde.alive) { if (!f || !f.Alive) continue; var d = f.Pos - Pos; if (Mathf.Abs(d.y) > 1.2f) continue; d.y = 0; float far = d.magnitude - (f.kind.radius - .34f) - (f.Staggered && !f.kind.boss ? 1 : 0); if (far < best && d.sqrMagnitude > .001f) { best = far; to = d.normalized; } } return to;
        }
        void StartMelee()
        {
            if (Run.device == "touch") facing = flatAim = Closest(flatAim);
            var weak = Horde.Best(Pos, flatAim.sqrMagnitude > 0 ? flatAim : facing, 1.9f, 80, true, Finishable);
            if (weak) { Controls.Used(Do.Melee); StartFinish(weak); return; }
            if (HoldsBlade) { if (swing == null || swing.t > swing.cutEnd + .02f) { Controls.Used(Do.Melee); StartSwing(false); } return; }
            if (shoveWait > 0 || busy > 0) return; Controls.Used(Do.Melee); foreach (var g in hands) if (g != null) StopReload(g);
            shoveWait = .75f; shoveAt = .12f; busy = .34f; facing = flatAim; velocity += facing * 2.5f; Play("melee1", .42f); Ev.Swing(hands[0].def.id, Chest, .35f);
        }
        static readonly System.Predicate<Foe> Finishable = f => f.Staggered && !f.kind.boss && f.mind != Foe.Mind.Leap && (!f.kind.elite || f.health < f.maxHealth * .35f);

        void Blade(float dt)
        {
            if (shoveAt > 0 && (shoveAt -= dt) <= 0) Shove();
            if (HoldsBlade && move == Move.Free && busy <= 0 && staggerFor <= 0 && !throwing)
            {
                bool ready = swing == null || swing.t > swing.cutEnd + (swing.finisher ? .12f : .02f), ask = Controls.Wants(Do.Fire, .28f) || Controls.Held(Do.Fire) && swing == null;
                if (ready && ask) { Controls.Used(Do.Fire); StartSwing(false); } else if (ready && Controls.Wants(Do.Aim, .28f)) { Controls.Used(Do.Aim); StartSwing(true); }
            }
            if (swing != null) Cutting(dt);
        }

        // ---------- a cut ----------
        void StartSwing(bool strong)
        {
            var d = hands[0].def; chain = Time.time - lastSwing < 1.3f ? (chain + 1) % 3 : 0; if (strong) chain = 2; heavy = strong; lastSwing = Time.time;
            var s = swing = cut; s.def = d; s.combo = chain; s.finisher = chain == 2; s.length = (s.finisher ? d.finish : d.cut) * Mathf.Max(.45f, stats.fire) * (strong ? 1.2f : 1); s.contact = s.length * (d.id == "dual" ? .29f : .34f); s.cutEnd = s.length * .57f;
            s.t = 0; s.landed = 0; s.waved = s.hasWall = false; s.hit.Clear(); s.props.Clear(); s.hasLast = false;
            // Step toward the one we mean, stop an arm short of it.
            var foe = Horde.Best(Pos, flatAim, d.range + 1.6f, 55, true); s.dir = foe ? Geo.FlatDir(Pos, foe.Pos, flatAim) : flatAim; facing = s.dir;
            float gap = foe ? Geo.FlatDistance(Pos, foe.Pos) - foe.kind.radius - Mathf.Min(1.1f, d.range * .4f) : .5f; velocity = s.dir * Mathf.Clamp(gap / Mathf.Max(.08f, s.contact), 0, 9.5f);
            float half = (s.finisher ? d.finishArc : d.arc) * Mathf.Rad2Deg, side = chain == 1 ? -1 : 1; s.from = -half * side; s.to = half * side;
            Play("melee" + (chain + 1), s.length); s.contact = Contact("melee" + (chain + 1), s.length, s.contact); s.cutEnd = Mathf.Max(s.contact + s.length * .16f, s.length * .5f); Ev.Swing(d.id, Pos + Vector3.up * 1.2f + s.dir * .6f, s.finisher ? 1 : .6f); GameDev.Began("melee");
        }

        void Cutting(float dt)
        {
            var s = swing; s.t += dt; if (s.t < s.contact) velocity = s.dir * Vector3.Dot(velocity, s.dir);
            if (s.t >= s.contact * .85f && s.t <= s.cutEnd + dt) { Edge(s); Sweep(s); }
            if (s.t >= s.contact && s.finisher && !s.waved) Finale(s);
            if (s.t >= s.length || s.t > s.cutEnd && Controls.move.sqrMagnitude > .1f && !Controls.Held(Do.Fire)) EndSwing();
        }
        void EndSwing() { lastSwing = Time.time; if (swing != null && swing.landed > 0) lastSwing += .1f; swing = null; }
        void CancelSwing() { if (swing != null) EndSwing(); }

        // The real edge, from where it was last frame to where it is now, in small steps.
        void Edge(Swing s)
        {
            var m = hands[0].model; if (!m || !m.tipA || !m.tipB) return; Vector3 a = m.tipA.position, b = m.tipB.position;
            if (s.hasLast)
            {
                int steps = Mathf.Clamp(Mathf.CeilToInt((b - s.lastB).magnitude / .22f), 1, 6);
                for (int i = 1; i <= steps; i++)
                {
                    float u = (float)i / steps; Vector3 p = Vector3.Lerp(s.lastA, a, u), q = Vector3.Lerp(s.lastB, b, u);
                    int n = Physics.OverlapCapsuleNonAlloc(p, q, .09f, touched, 1 << Layer.Limb, QueryTriggerInteraction.Ignore); for (int k = 0; k < n; k++) { var f = Combat.FoeOf(touched[k]); if (f && f.Alive && !s.hit.Contains(f)) Cut(s, f, touched[k].bounds.ClosestPoint((p + q) / 2), Combat.LimbOf(touched[k])); }
                }
                if (Physics.Linecast(a, b, out var wall, 1 | 1 << Layer.Prop, QueryTriggerInteraction.Ignore)) Clink(s, wall);
            }
            s.lastA = a; s.lastB = b; s.hasLast = true;
        }

        // The rule behind the picture: as the cut passes a foe's bearing, it lands, even if the drawn blade missed by a hand.
        void Sweep(Swing s)
        {
            var d = s.def; float range = d.range * stats.blastRadius * (s.finisher ? 1.2f : 1), u = Mathf.InverseLerp(s.contact * .85f, s.cutEnd, s.t), now = Mathf.Lerp(s.from, s.to, u), lo = Mathf.Min(s.from, now), hi = Mathf.Max(s.from, now); bool thrust = d.id == "spear";
            for (int i = 0; i < Horde.alive.Count; i++)
            {
                var f = Horde.alive[i]; if (!f.Alive || s.hit.Contains(f) || Mathf.Abs(f.Pos.y - Pos.y) > 1.6f) continue; var to = Geo.Flat(f.Pos - Pos); float dist = to.magnitude; if (dist > range + f.kind.radius) continue;
                float at = dist < .5f ? now : Vector3.SignedAngle(s.dir, to, Vector3.up), room = Mathf.Rad2Deg * Mathf.Atan2(f.kind.radius, Mathf.Max(.3f, dist));
                if (thrust ? Mathf.Abs(at) > Mathf.Abs(s.to) + room || dist > range * Mathf.Clamp01(u * 2.2f + .3f) + f.kind.radius : at < lo - room || at > hi + room) continue;
                if (!Geo.Clear(Pos + Vector3.up * 1.2f, f.Chest)) continue;
                var limb = f.crawl ? Limb.Chest : s.finisher ? (Rng.Chance(.3f) ? Limb.Head : Limb.ThighL) : Rng.Chance(.35f) ? Limb.ArmR : Limb.Chest; Cut(s, f, f.Chest - to.normalized * f.kind.radius, limb);
            }
        }

        void Cut(Swing s, Foe f, Vector3 point, Limb limb)
        {
            s.hit.Add(f); s.landed++; var d = s.def; if (s.finisher && s.landed == 1) FinisherLanded(); var across = Vector3.Cross(Vector3.up, s.dir) * Mathf.Sign(s.to - s.from); var dir = d.id == "spear" || d.blunt ? s.dir : (s.dir * .6f + across * .8f).normalized;
            var type = d.blunt ? Dmg.Blunt : Dmg.Blade;
            Combat.Strike(f, new Blow { amount = d.damage * stats.damage * (s.finisher ? 1.6f : 1) * (heavy ? 1.15f : 1), shove = d.shove * (s.finisher ? 2.2f : 1), point = point, dir = dir, normal = -s.dir, type = type, limb = limb, weapon = d.id, tier = d.tier, finisher = s.finisher, direct = true });
            if (d.blunt && f.Alive) f.slow = Mathf.Max(f.slow, s.finisher ? 1.2f : .6f); float hot = stats.burn + (d.id == stats.relic ? stats.relicBurn : 0); if (f.Alive && hot > 0) f.Ignite(hot, d.id);
            // One pause for the first body, shorter ones for those behind it, so a wide cut drags through a crowd.
            Clock.Catch((s.landed == 1 ? .055f : .025f) * (d.blunt ? 1.6f : d.id == "dual" ? .7f : 1) * (s.finisher ? 1.5f : 1)); Cams.Hit(dir, s.finisher ? .34f : .18f);
            float k = s.finisher ? 1.3f : 1; bool swapHands = d.id == "dual" && s.combo % 2 == 1; rumble.Play(Mathf.Min(1, (swapHands ? d.high * .7f : d.low) * k), Mathf.Min(1, (swapHands ? d.low : d.high) * k), d.ms);
        }
        void Clink(Swing s, in RaycastHit wall)
        {
            var o = wall.collider.GetComponentInParent<IHurt>(); if (s.hasWall || o != null && !s.props.Add(o)) return; if (o == null) s.hasWall = true;
            Combat.HitWorld(wall, s.dir, s.def.damage * (s.def.blunt ? 1.2f : .6f), s.def.shove, s.def.blunt ? Dmg.Blunt : Dmg.Blade, s.def.id); rumble.Play(.3f, .6f, 70); Cams.Hit(-s.dir, .12f);
        }

        // The third cut: gives back some dodge, heals if trained, breaks cover, and at Signature sends a wave.
        void Finale(Swing s)
        {
            s.waved = true; dodgeWait = Mathf.Max(0, dodgeWait - .45f); safeFor = Mathf.Max(safeFor, .12f); var d = s.def; float range = d.range * stats.blastRadius * 1.2f;
            var at = Pos + s.dir * Mathf.Min(range, 1.8f) + Vector3.up * .6f; if (d.blunt || d.id == "axe") { Town.I.Damage(at, 1.4f, new Hit { amount = d.damage * 1.2f, force = d.shove * 5, type = d.blunt ? Dmg.Blunt : Dmg.Blade, point = at, dir = s.dir, normal = Vector3.up, weapon = d.id, by = body }); if (d.blunt) { Ev.Blast(at, 1.4f, Dmg.Blunt); Cams.Bump(at, 3, .4f); } }
            if (d.tier < 3) return; Ev.Blast(Pos + s.dir * range, d.blunt ? 3 : 2, d.blunt ? Dmg.Blunt : Dmg.Blade);
            foreach (var f in Horde.alive)
            {
                if (!f.Alive || s.hit.Contains(f)) continue; var to = Geo.Flat(f.Pos - Pos); float m = to.magnitude; if (m > range + 2.6f || Vector3.Angle(s.dir, to) > d.finishArc * Mathf.Rad2Deg || !Geo.Clear(Pos + Vector3.up * 1.2f, f.Chest)) continue;
                Combat.Strike(f, new Blow { amount = d.damage * stats.damage * .88f, shove = d.shove, point = f.Chest, dir = to.normalized, normal = -s.dir, type = d.blunt ? Dmg.Blunt : Dmg.Blade, limb = Limb.Chest, weapon = d.id, tier = 3, finisher = true });
            }
        }
        public void FinisherLanded() { traits.Finisher(); Heal(stats.finisherHeal); }

        // ---------- a shove with the gun ----------
        void Shove()
        {
            facing = Closest(facing);
            int n = 0;
            for (int i = 0; i < Horde.alive.Count; i++)
            {
                var f = Horde.alive[i]; if (!f.Alive) continue; var to = Geo.Flat(f.Pos - Pos); if (to.magnitude > 1.55f + f.kind.radius || Vector3.Angle(facing, to) > 65) continue; n++; var dir = Geo.FlatDir(Pos, f.Pos, facing);
                Combat.Strike(f, new Blow { amount = 16 * stats.damage, shove = 230, point = f.Chest - dir * f.kind.radius, dir = dir, normal = -dir, type = Dmg.Blunt, limb = Limb.Chest }); if (f.Alive && !f.kind.elite) f.Stagger(1);
            }
            if (n == 0) return; Clock.Catch(.045f); Cams.Hit(facing, .2f); rumble.Play(.6f, .4f, 110);
        }

        // ---------- finishing ----------
        void StartFinish(Foe f)
        {
            CancelSwing(); foreach (var g in hands) if (g != null) StopReload(g); victim = f; struck = false; move = Move.Finish; moveT = 0; moveLength = .72f; facing = Geo.FlatDir(Pos, f.Pos, facing); finishFrom = Pos; finishTo = f.Pos - facing * (f.kind.radius + .62f);
            if (!Nav.Sample(finishTo, out finishTo, .8f)) finishTo = Pos; velocity = Vector3.zero; feet.enabled = false; f.Hold(.6f); Play("melee3", moveLength); Cams.Finish(f); Ev.Swing(hands[0].def.id, Chest, 1);
        }
        void Finishing(float dt)
        {
            moveT += dt; transform.position = Vector3.Lerp(finishFrom, finishTo, Mathf.SmoothStep(0, 1, moveT / .14f));
            if (!struck && moveT > .3f)
            {
                struck = true; if (victim && victim.Alive)
                {
                    bool blade = HoldsBlade && !hands[0].def.blunt; var head = victim.Head;
                    Combat.Strike(victim, new Blow { amount = victim.health * 6 + 50, shove = 170, point = head, dir = facing, normal = -facing, type = blade ? Dmg.Blade : Dmg.Blunt, limb = Limb.Head, weapon = HoldsBlade ? hands[0].def.id : null, finisher = true, execution = true });
                    Clock.Catch(.13f); Cams.Hit(facing, .5f); rumble.Play(1, .6f, 200); Heal(8); Focus.charge = Mathf.Min(100, Focus.charge + 12); Match.Finished();
                }
            }
            if (moveT < moveLength) return; feet.enabled = true; move = Move.Free; safeFor = .35f; victim = null;
        }
    }
}

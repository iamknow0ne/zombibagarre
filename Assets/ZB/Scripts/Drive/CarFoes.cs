using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// A car among the infected. It hurts by speed and weight and loses some of both with every body, so a crowd stops it.
// Whoever is not thrown aside climbs on, beats the sheet metal and breaks the panes. The big ones do not move.
namespace ZB.Play
{
    public sealed partial class Car
    {
        class Rider { public Foe f; public int place; public float t, beat; public Vector3 from; public Quaternion turn; }
        readonly List<Rider> riders = new List<Rider>(); readonly Dictionary<Foe, float> knocked = new Dictionary<Foe, float>(); float climbAt, lastV; Vector3 lastVel;
        public int Riders => riders.Count; public static int runOver;

        // Where they hold on: two on the bonnet against the windscreen, one on the boot. Right, up, forward; then how far they lean and where they look.
        (Vector3 at, float lean, float look) Place(int i)
        {
            float z = Half.z, top = kind.id == "van" || kind.id == "lorry" ? 1.02f : .84f; if (i == 2) return (new Vector3(.1f, top + .02f, -z * .93f), 42, 0);
            return (new Vector3(i == 0 ? -.40f : .42f, top - .06f, z * (i == 0 ? .86f : .80f)), i == 0 ? 50 : 44, 180);
        }

        void Foes(float dt)
        {
            var q = Quaternion.Euler(0, -yaw, 0); var h = Half; float drag = 0; var start = velocity;
            for (int i = Horde.alive.Count - 1; i >= 0; i--)
            {
                var f = Horde.alive[i]; if (!f.Alive || Rides(f)) continue; var flat = Geo.Flat(f.Pos - at); if (flat.sqrMagnitude > 16 || Mathf.Abs(f.Pos.y - at.y) > 1.4f) continue;
                var o = q * flat; float r = f.kind.radius, dx = h.x + r - Mathf.Abs(o.x), dz = h.z + r - Mathf.Abs(o.z); if (dx <= 0 || dz <= 0) continue;
                // out through the nearer side of the car
                var way = Quaternion.Euler(0, yaw, 0) * (dx < dz ? new Vector3(Mathf.Sign(o.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(o.z))); float deep = Mathf.Min(dx, dz), hit = Vector3.Dot(velocity, way);
                if (dx >= dz && Mathf.Abs(speed) > 2) hit = Mathf.Max(hit, Mathf.Abs(speed) * (Mathf.Sign(o.z) == Mathf.Sign(speed) ? 1 : 0)); if (hit > 2.4f && Strike(f, way, hit)) continue;
                Aside(f, way, deep); if (Vector3.Dot(way, velocity) > 0 || velocity.sqrMagnitude < 1) drag += f.kind.mass * (f.kind.mass > 2 ? 3 : 1); if (driven && f.kind.mass < 1.6f && !f.crawl && !f.kind.ranged && Mathf.Abs(speed) < 6.5f) Climb(f, o);
            }
            if (drag > 0) velocity = Vector3.MoveTowards(velocity, Vector3.zero, drag * 1.7f / kind.mass * dt); speed = Vector3.Dot(velocity, Heading); Ride(dt); lastVel = velocity;
        }

        // One body meets the car. True when it is out of the way (dead or thrown).
        bool Strike(Foe f, Vector3 way, float hit)
        {
            if (knocked.TryGetValue(f, out var until) && Time.time < until) return false; knocked[f] = Time.time + .4f; bool big = f.kind.mass > 2, boss = f.kind.boss; var dir = Vector3.Lerp(velocity.normalized, way, .45f).normalized; var p = f.Chest - way * f.kind.radius; p.y = Mathf.Min(p.y, at.y + 1);
            float dealt = Mathf.Pow(Mathf.Max(0, hit - 1.4f), 1.35f) * 7.5f * Mathf.Pow(kind.mass, .55f); var person = f.body as Cast.Person; Combat.Strike(f, new Blow { amount = dealt, shove = 240, point = p, dir = (dir + Vector3.up * .3f).normalized, normal = -dir, type = Dmg.Blunt, limb = big ? Limb.Belly : hit > 11 ? Limb.Chest : Limb.ThighR, weapon = null });
            float k = hit / kind.top; Thud(p, hit, big); Shake(-way, Mathf.Min(6, hit * .35f * f.kind.mass)); if (hit > 5) { Dent(p, -way, Mathf.Min(8, hit * .5f * Mathf.Min(2, f.kind.mass))); Fx.Blood(p, dir + Vector3.up * .3f, .5f + k); } if (hit > 3) Bloody(p, hit); if (driven) { Hero.I.rumble.Play(.4f + .5f * k, .3f, 90); Cams.Hit(-dir * .5f, .10f + .22f * k * Mathf.Min(2, f.kind.mass)); }
            if (boss) { velocity = -way * 2.2f; Wear(40 + hit * 6); Dent(p, -way, 14); Shatter(way); LetGo(false); Fling(9); return false; }
            Wear((6.5f + hit * .5f) * (big ? 5 : f.kind.mass > 1.5f ? 2 : 1)); velocity *= 1 - Mathf.Clamp((big ? .22f : .085f) * f.kind.mass / kind.mass, .02f, .8f);
            if (!f.Alive) { runOver++; if (person && hit > 5) person.Disturb(dir * hit * 34 + Vector3.up * hit * 13); if (Rng.Chance(.5f)) { bodyV += .5f; if (hit > 6) Fx.Smear(f.Pos, f.Pos + velocity.normalized * Rng.Range(.8f, 2), .45f); } return true; }
            f.Push(dir * Mathf.Min(8, hit * .8f / Mathf.Max(1, f.kind.mass * .6f))); if (!big) f.Stagger(.7f + k); return false;
        }
        void Aside(Foe f, Vector3 way, float deep) { var a = f.GetComponent<NavMeshAgent>(); if (a && a.enabled && a.isOnNavMesh) a.Move(way * Mathf.Min(deep, .5f)); }

        // ---------- climbing ----------
        bool Rides(Foe f) { foreach (var r in riders) if (r.f == f) return true; return false; }
        void Climb(Foe f, Vector3 o)
        {
            if (Time.time < climbAt || riders.Count >= 3 || f.held > 0) return; bool front = o.z > 0; int place = front ? Free(0) ? 0 : Free(1) ? 1 : -1 : Free(2) ? 2 : -1; if (place < 0 || Mathf.Abs(o.z) < Half.z * .55f) return; if (!Rng.Chance(.35f)) { climbAt = Time.time + .4f; return; }
            climbAt = Time.time + Rng.Range(1.6f, 3.2f); var a = f.GetComponent<NavMeshAgent>(); if (a) a.enabled = false; f.Hold(.5f); f.body.Act("leap", 1.3f); Ev.Voice(f.body, "attack"); riders.Add(new Rider { f = f, place = place, beat = Rng.Range(.9f, 1.3f), from = f.transform.position, turn = f.transform.rotation });
        }
        bool Free(int place) { foreach (var r in riders) if (r.place == place) return false; return true; }

        void Ride(float dt)
        {
            if (riders.Count == 0) return; float shake = Mathf.Abs(turning * speed), jolt = (velocity - lastVel).magnitude / Mathf.Max(dt, .005f); for (int i = riders.Count - 1; i >= 0; i--)
            {
                var r = riders[i]; if (!r.f || !r.f.Alive) { riders.RemoveAt(i); continue; } r.t += dt; r.f.held = .3f; if ((r.beat -= dt) > 0 || r.t < .5f) { if (r.t > .5f && (shake > 8.5f && Rng.Chance(dt * 2.2f) || jolt > 26)) Drop(i, true); continue; }
                r.beat = Rng.Range(.95f, 1.5f); r.f.body.Act(Rng.Chance(.5f) ? "attack" : "attack2", 1.25f); var p = transform.TransformPoint(new Vector3(r.place == 1 ? .4f : -.4f, 1.12f, Half.z * (r.place == 2 ? -.5f : .28f))); Ev.Impact(p, Vector3.up, Vector3.down, broken.Contains(r.place == 2 ? "glassB" : "glassF") ? Surf.Metal : Surf.Glass, Dmg.Blunt); Shake(Vector3.down + Heading * .5f, 1.6f); Wear(9); if (r.place != 2) { Cracked(p.x == 0 ? 0 : (r.place == 1 ? .4f : -.4f) * Half.x); Paint(Mark_.Blood, p + Vector3.down * .15f + Heading * .5f, Heading, .10f); }
                if (r.t > 4.2f) Shatter(Heading * (r.place == 2 ? -1 : 1)); if (broken.Contains("glassF") && r.place != 2 && driven) Hero.I.Clawed(r.f.kind.damage * .30f, -Heading);
            }
        }
        // Thrown off by a hard turn or a crash, or let go because the driver has left.
        void Drop(int i, bool thrown)
        {
            var r = riders[i]; riders.RemoveAt(i); var f = r.f; if (!f) return; f.held = 0; var side = Quaternion.Euler(0, yaw, 0) * new Vector3(r.place == 1 || turning < 0 ? 1 : -1, 0, r.place == 2 ? -.6f : .5f); var to = at + side.normalized * (Half.x + 1.1f) + (r.place == 2 ? -1 : 1) * Heading * Half.z * .7f;
            if (!Nav.Sample(to, out var g, 4, f.kind.radius)) g = at; f.transform.SetPositionAndRotation(g, Quaternion.LookRotation(Geo.FlatDir(g, at, Heading))); var a = f.GetComponent<NavMeshAgent>(); if (a) { a.enabled = true; if (!a.isOnNavMesh) a.Warp(g); } knocked[f] = Time.time + .7f;
            if (!thrown || !f.Alive) return; float v = velocity.magnitude; Combat.Strike(f, new Blow { amount = 12 + v * 4, shove = 160, point = f.Chest, dir = side.normalized, normal = -side.normalized, type = Dmg.Blunt, limb = Limb.Chest, weapon = null }); if (f.Alive) { f.Push(side.normalized * 5); f.Stagger(1.2f); }
        }
        void LetGo(bool all) { for (int i = riders.Count - 1; i >= 0; i--) if (all || Rng.Chance(.5f)) Drop(i, all); }
        void Fling(float strength) { if (strength > 6) for (int i = riders.Count - 1; i >= 0; i--) if (riders[i].t > .4f) Drop(i, true); }

        // After the horde has moved and before the bodies are posed: those on board go where the car goes.
        void LateUpdate()
        { using var part_ = GameDev.Within("carfoes late");
            foreach (var r in riders)
            {
                if (!r.f || !r.f.Alive) continue; var (o, lean, look) = Place(r.place); var turn = transform.rotation * Quaternion.Euler(0, look, 0) * Quaternion.Euler(lean, 0, 0); var p = transform.TransformPoint(o); float k = Mathf.SmoothStep(0, 1, r.t / .5f); if (k < 1) { p = Vector3.Lerp(r.from, p, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .5f; turn = Quaternion.Slerp(r.turn, turn, k); }
                r.f.transform.SetPositionAndRotation(p, turn); r.f.body.Drive(Vector3.zero, turn * Vector3.forward, Hero.I ? Hero.I.Chest : p, 0);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

// Everything that leaves a hand or a mouth: bullets (instant), shells, flame, thrown ordnance, acid; and what they leave behind.
namespace ZB.Play
{
    public static class Shots
    {
        // Effects can replace these plain shapes: "shell" "acid" "frag" "molotov" "frost" "shock".
        public static Func<string, GameObject> Look = PlainLook; public static Action<Transform, string> Launched = delegate { };

        // ---------- bullets ----------
        static readonly List<Foe> passed = new List<Foe>(12);
        static readonly List<(Foe foe, RaycastHit hit, Limb limb)> line = new List<(Foe, RaycastHit, Limb)>(12);

        // One pellet or round. Goes through as many foes as it can pierce, then stops or skips off a wall.
        public static void Bullet(Vector3 from, Vector3 dir, WeaponDef w, float damage, float pad, bool explodes, Foe meantFor)
        {
            var s = Hero.I.stats; int pierce = w.pierce + s.pierce, bounces = w.ricochet; float left = 95, gone = 0; passed.Clear();
            for (int leg = 0; leg < 3; leg++)
            {
                bool wall = Physics.Raycast(from, dir, out var stone, left, Layer.Solid, QueryTriggerInteraction.Ignore);
                float reach = wall ? stone.distance : left; Gather(from, dir, reach, pad, meantFor);
                bool stopped = false; Vector3 end = from + dir * reach;
                foreach (var (foe, hit, limb) in line)
                {
                    HitFoe(foe, hit, limb, dir, w, damage * Falloff(w, gone + hit.distance)); passed.Add(foe); damage *= .86f;
                    if (explodes || pierce-- <= 0) { end = hit.point; stopped = true; break; }
                }
                Ev.Tracer(from, end, dir);
                if (stopped || !wall) { if (stopped && (explodes || w.id == "marksman" && w.tier == 3)) Burst(end, w, damage, explodes); return; }
                Combat.HitWorld(stone, dir, damage, w.shove, Kind(w), w.id);
                if (explodes || w.id == "marksman" && w.tier == 3) { Burst(stone.point + stone.normal * .1f, w, damage, explodes); return; }
                if (bounces-- <= 0 || Vector3.Dot(-dir, stone.normal) > .7f) return;
                gone += stone.distance; left -= stone.distance; damage *= .65f; from = stone.point + stone.normal * .05f; dir = Vector3.Reflect(dir, stone.normal);
            }
        }
        static Dmg Kind(WeaponDef w) { return w.id == "shotgun" ? Dmg.Pellet : Dmg.Bullet; }
        static void Burst(Vector3 at, WeaponDef w, float damage, bool full) { Combat.Blast(at, 1.6f * Hero.I.stats.blastRadius, damage * (full ? 1 : .35f), Dmg.Blast, w.id, .15f); }

        // Full damage to 60% of the weapon's range, then down to 40% at 1.8 times.
        public static float Falloff(WeaponDef w, float d) { return Mathf.Lerp(1, .4f, Mathf.InverseLerp(w.range * .6f, w.range * 1.8f, d)); }

        // Foes along the way, nearest first, each once, with the most vital part the line goes through: raised arms do not shield a chest.
        static void Gather(Vector3 from, Vector3 dir, float reach, float pad, Foe meantFor)
        {
            line.Clear(); Collect(from, dir, reach, 0); if (line.Count == 0 && pad > 0) Collect(from, dir, reach, pad);
        }
        static void Collect(Vector3 from, Vector3 dir, float reach, float radius)
        {
            int n = Geo.Along(from, dir, reach, radius, 1 << Layer.Limb, out var hits);
            for (int i = 0; i < n; i++)
            {
                var f = Combat.FoeOf(hits[i].collider); if (!f || !f.Alive || passed.Contains(f)) continue;
                var h = hits[i]; if (h.distance <= 0) { h.point = hits[i].collider.bounds.ClosestPoint(from); h.normal = -dir; }
                var limb = Combat.LimbOf(h.collider); int at = line.FindIndex(x => x.foe == f);
                if (at < 0) line.Add((f, h, limb)); else if (f is Dredge d ? d.Rather(limb, line[at].limb) : f is Bloom m ? m.Rather(limb, line[at].limb, dir) : Vital(limb) > Vital(line[at].limb)) line[at] = (f, h, limb);
            }
        }
        static int Vital(Limb l) { return l == Limb.Head ? 3 : l == Limb.Chest || l == Limb.Belly ? 2 : 1; }

        static void HitFoe(Foe f, in RaycastHit r, Limb limb, Vector3 dir, WeaponDef w, float damage)
        {
            var s = Hero.I.stats; var b = new Blow { amount = damage, shove = w.shove, point = r.point, dir = dir, normal = r.normal, type = Kind(w), limb = limb, weapon = w.id, tier = w.tier, direct = true };
            Combat.Pairings(f, ref b); Combat.Strike(f, b); Combat.Afflict(f, w.burn + s.burn, s.frost, w.id);
        }

        // ---------- the arc projector ----------
        static readonly List<Foe> linked = new List<Foe>(10);
        public static void Arc(Vector3 from, Vector3 dir, WeaponDef w, float damage, Foe first)
        {
            var s = Hero.I.stats; linked.Clear(); var f = first && Vector3.Distance(from, first.Chest) < w.range * 1.3f && Geo.Clear(from, first.Chest) ? first : Horde.Best(from, Geo.Flat(dir), w.range, 14, true);
            if (!f)
            {
                bool wall = Physics.Raycast(from, dir, out var r, w.range, Layer.Solid, QueryTriggerInteraction.Ignore); Ev.Tracer(from, wall ? r.point : from + dir * w.range, dir);
                if (wall) Combat.HitWorld(r, dir, damage * .4f, 5, Dmg.Shock, w.id); return;
            }
            for (int i = 0; f && i <= w.chain; i++)
            {
                var to = f.Chest; var d = (to - from).normalized; linked.Add(f); Ev.Tracer(from, to, d);
                float k = Mathf.Pow(.83f, i) * (f.burning > 0 ? 1.4f : f.wet > 0 || Combat.Damp(f.Pos) ? 1.25f : 1);
                Combat.Strike(f, new Blow { amount = damage * k, shove = w.shove, point = to - d * f.kind.radius, dir = d, normal = -d, type = Dmg.Shock, limb = Limb.Chest, weapon = w.id, tier = w.tier, direct = i == 0 });
                if (f.Alive) { f.slow = Mathf.Max(f.slow, .6f); f.Shock(.22f); Combat.Afflict(f, s.burn, 0, w.id); }
                from = to; f = Next(f);
            }
        }
        static Foe Next(Foe f)
        {
            Foe best = null; float near = 4.5f;
            foreach (var o in Horde.alive) { if (!o.Alive || linked.Contains(o)) continue; float d = Vector3.Distance(o.Chest, f.Chest); if (d < near && Geo.Clear(f.Chest, o.Chest)) { near = d; best = o; } }
            return best;
        }

        // ---------- things that fly ----------
        sealed class Flying
        {
            public string id; public Vector3 pos, vel; public float gravity, life, age, damage, radius, spin; public int pierce; public WeaponDef weapon; public ThrowDef thrown; public GameObject look; public Foe from; public bool rests;
            public readonly List<Foe> hits = new List<Foe>(6);
        }
        static readonly List<Flying> flying = new List<Flying>(64); static readonly Stack<Flying> spare = new Stack<Flying>();
        static readonly Dictionary<string, Stack<GameObject>> looks = new Dictionary<string, Stack<GameObject>>();

        static Flying Launch(string id, Vector3 at, Vector3 vel, float gravity, float life, float damage, bool visible)
        {
            var f = spare.Count > 0 ? spare.Pop() : new Flying(); f.id = id; f.pos = at; f.vel = vel; f.gravity = gravity; f.life = life; f.age = 0; f.damage = damage; f.hits.Clear(); f.weapon = null; f.thrown = null; f.from = null; f.rests = false; f.pierce = 0; f.spin = Rng.Range(300f, 700f);
            f.look = visible ? Take(id, at) : null; flying.Add(f); return f;
        }
        static GameObject Take(string id, Vector3 at)
        {
            if (!looks.TryGetValue(id, out var pool)) looks[id] = pool = new Stack<GameObject>();
            GameObject g = null; while (pool.Count > 0 && !g) g = pool.Pop();
            if (!g) g = Look(id); g.transform.position = at; g.SetActive(true); Launched(g.transform, id); return g;
        }
        static void Finish(int i) { var f = flying[i]; if (f.look) { f.look.SetActive(false); looks[f.id].Push(f.look); f.look = null; } flying.RemoveAt(i); spare.Push(f); }

        public static void Flame(Vector3 from, Vector3 dir, WeaponDef w, float damage)
        {
            var f = Launch("flame", from, dir * w.speed * Rng.Range(.9f, 1.1f), 0, w.range / w.speed, damage, false); f.weapon = w; f.pierce = w.pierce; f.radius = .3f;
        }
        public static void Shell(Vector3 from, Vector3 dir, WeaponDef w, float damage)
        {
            var f = Launch("shell", from, dir * w.speed + Vector3.up * 1.6f, 9, 4, damage, true); f.weapon = w; f.radius = .12f;
        }
        // Up to a roof it goes in a high lob, over the eaves.
        public static float AcidTime(Vector3 from, Vector3 to) => to.y - from.y > 2 ? 1.5f : .75f;
        public static void Acid(Foe by, Vector3 from, Vector3 to, float damage)
        {
            const float g = 13; float time = AcidTime(from - Vector3.up * 1.6f, to); var f = Launch("acid", from, (to - from) / time + Vector3.up * (g * time / 2), g, time + .4f, damage, true); f.from = by; f.radius = .35f;
        }

        public static void Tick(float dt)
        {
            if (dt <= 0) return;
            for (int i = flying.Count - 1; i >= 0; i--) if (Fly(flying[i], dt)) Finish(i);
            Delayed(dt); Burning(dt); Puddles(dt);
        }

        // True when it is over.
        static bool Fly(Flying f, float dt)
        {
            f.age += dt; f.life -= dt;
            if (f.thrown != null) return FlyThrown(f, dt);
            var a = f.pos; f.vel.y -= f.gravity * dt; var b = a + f.vel * dt; var step = b - a; float len = step.magnitude; var dir = len > 1e-5f ? step / len : Vector3.forward;
            bool wall = Physics.Raycast(a, dir, out var r, len + .02f, Layer.Solid, QueryTriggerInteraction.Ignore); f.pos = wall ? r.point + r.normal * .03f : b;
            if (f.look) f.look.transform.SetPositionAndRotation(f.pos, Quaternion.LookRotation(dir));
            if (f.id == "acid") return FlyAcid(f, wall);
            float radius = f.id == "flame" ? Mathf.Lerp(.18f, .75f, f.age * f.weapon.speed / f.weapon.range) : f.radius;
            int n = Geo.Along(a, dir, Mathf.Max(.01f, (f.pos - a).magnitude), radius, 1 << Layer.Limb, out var hits);
            for (int i = 0; i < n; i++)
            {
                var foe = Combat.FoeOf(hits[i].collider); if (!foe || !foe.Alive || f.hits.Contains(foe)) continue; f.hits.Add(foe);
                if (f.id == "shell") { f.pos = foe.Chest - dir * .3f; Detonate(f); return true; }
                Scorch(f, foe, dir); if (f.pierce-- <= 0) return true;
            }
            if (!wall) return f.life <= 0 && (f.id != "shell" || Detonate(f));
            if (f.id == "shell") Detonate(f); else Combat.HitWorld(r, dir, f.damage, 1, Dmg.Fire, "flame");
            return true;
        }
        static void Scorch(Flying f, Foe foe, Vector3 dir)
        {
            var w = f.weapon; Combat.Strike(foe, new Blow { amount = f.damage, shove = w.shove, point = foe.Chest - dir * .2f, dir = dir, normal = -dir, type = Dmg.Fire, limb = Limb.Chest, weapon = w.id, tier = w.tier, direct = true });
            Combat.Afflict(foe, w.burn + Hero.I.stats.burn, Hero.I.stats.frost, w.id);
            if (w.tier == 3 && Time.time > poolAt) { poolAt = Time.time + .6f; AddFire(foe.Pos, 1.2f, 5); }
        }
        static float poolAt;
        static bool Detonate(Flying f)
        {
            var w = f.weapon; float r = w.explosive * Hero.I.stats.blastRadius; Combat.Blast(f.pos, r, f.damage, Dmg.Blast, w.id, .22f);
            if (w.tier == 3) for (int i = 0; i < 3; i++) Later(f.pos + Geo.FromYaw(i * 120 + Rng.Range(0f, 60f)) * 1.8f, .22f + i * .13f, 1.7f, f.damage * .3f, 0, "launcher");
            return true;
        }
        static bool FlyAcid(Flying f, bool wall)
        {
            var h = Hero.I; bool direct = h.Alive && !h.Untouchable && Geo.ToSegment(f.pos, h.Pos + Vector3.up * .2f, h.Pos + Vector3.up * 1.6f, out _) < f.radius + h.body.radius;
            if (!wall && !direct && f.life > 0) return false;
            var at = f.pos; if (Geo.Ground(at, out var g, .5f, 4)) at = g;
            if (direct || Geo.FlatDistance(at, h.Pos) < 1.35f && Mathf.Abs(at.y - h.Pos.y) < 1) h.Hurt(new Hit { amount = f.damage, force = 30, type = Dmg.Fire, point = f.pos, dir = f.vel.normalized, normal = Vector3.up, weapon = "", by = f.from ? f.from.body : null });
            AddPuddle(at); return true;
        }

        // ---------- thrown by hand ----------
        const float throwGravity = 15;
        public static Vector3 ThrowVelocity(Vector3 from, Vector3 to)
        {
            float t = Mathf.Lerp(.42f, .95f, Geo.FlatDistance(from, to) / 16); return (to - from) / t + Vector3.up * (throwGravity * t / 2);
        }
        public static void Throw(string id, Vector3 from, Vector3 vel)
        {
            var d = Ordnance.Get(id); var f = Launch(id, from, vel, throwGravity, d.fuse, d.damage * Hero.I.stats.blast, true); f.thrown = d;
        }
        // The same steps move the real thing and draw its arc, so the arc never lies.
        static bool StepThrown(ref Vector3 pos, ref Vector3 vel, float dt, out RaycastHit r)
        {
            vel.y -= throwGravity * dt; var step = vel * dt; float len = step.magnitude;
            if (len < 1e-5f || !Physics.SphereCast(pos, .06f, step / len, out r, len, Layer.Solid, QueryTriggerInteraction.Ignore)) { pos += step; r = default; return false; }
            pos += step / len * Mathf.Max(0, r.distance - .005f); float into = Vector3.Dot(vel, r.normal);
            var along = vel - r.normal * into; vel = along * .55f - r.normal * (into * .28f); if (vel.sqrMagnitude < .25f) vel = Vector3.zero; return true;
        }
        static bool FlyThrown(Flying f, float dt)
        {
            for (float left = dt; left > 1e-5f; left -= 1 / 60f)
            {
                float t = Mathf.Min(left, 1 / 60f); if (f.rests && f.vel == Vector3.zero) break;
                if (!StepThrown(ref f.pos, ref f.vel, t, out var r)) continue;
                if (Harbour.Sea(r.point)) { Harbour.Sank(r.point, f.vel); return true; }      // gone, and its fuse with it
                if (f.thrown.shatters) { Ev.Impact(r.point, r.normal, f.vel, Surf.Glass, Dmg.Fire); Explode(f.thrown, f.pos, f.damage); return true; }
                if (f.age > .1f) Ev.Impact(r.point, r.normal, f.vel, Surf.Metal, Dmg.Blunt); f.rests = true;
            }
            if (f.thrown.shatters) foreach (var foe in Horde.alive) if (foe.Alive && Vector3.Distance(foe.Chest, f.pos) < foe.kind.radius + .35f) { Explode(f.thrown, f.pos, f.damage); return true; }
            if (f.look) { f.look.transform.position = f.pos; f.look.transform.Rotate(f.spin * dt * Mathf.Min(1, f.vel.magnitude / 5), 0, 0, Space.Self); }
            if (f.life > 0) return false; Explode(f.thrown, f.pos, f.damage); return true;
        }
        static void Explode(ThrowDef d, Vector3 at, float damage)
        {
            bool water = Combat.Damp(at); float r = d.radius * Hero.I.stats.blastRadius * (d.id == "shock" && water ? 1.3f : 1);
            Combat.Blast(at + Vector3.up * .15f, r, damage, d.type, null, d.id == "frag" ? .3f : d.id == "molotov" ? .2f : 0);
            if (d.id == "molotov" && !water) { if (Geo.Ground(at, out var g)) at = g; AddFire(at, r * .72f, 7); }
        }

        static readonly Vector3[] arc = new Vector3[90];
        // Points of the arc for the preview; returns how many. The last one is where it goes off.
        public static int Trace(string id, Vector3 from, Vector3 vel, out Vector3[] points)
        {
            var d = Ordnance.Get(id); points = arc; int n = 0; float t = 0; arc[n++] = from;
            while (n < arc.Length && t < d.fuse) { t += 1 / 60f; bool hit = StepThrown(ref from, ref vel, 1 / 60f, out _); arc[n++] = from; if (hit && d.shatters || vel == Vector3.zero) break; }
            return n;
        }

        // ---------- what stays: fire, acid, charges about to go ----------
        struct Patch { public Vector3 at; public float radius, left, tick; public Tell mark; }
        struct Charge { public Vector3 at; public float delay, radius, damage, toHero; public string weapon; }
        static readonly List<Patch> fires = new List<Patch>(24), puddles = new List<Patch>(16); static readonly List<Charge> charges = new List<Charge>(16);

        public static void Later(Vector3 at, float delay, float radius, float damage, float toHero, string weapon = null) { charges.Add(new Charge { at = at + Vector3.up * .5f, delay = delay, radius = radius, damage = damage, toHero = toHero, weapon = weapon }); }
        static void Delayed(float dt)
        {
            for (int i = charges.Count - 1; i >= 0; i--) { var c = charges[i]; c.delay -= dt; charges[i] = c; if (c.delay > 0) continue; charges.RemoveAt(i); Combat.Blast(c.at, c.radius, c.damage, Dmg.Blast, c.weapon, c.toHero, c.weapon == null); }
        }

        public static void AddFire(Vector3 at, float radius, float seconds)
        {
            if (Combat.Damp(at) || Harbour.Sea(at)) return; foreach (var f in fires) if (Geo.FlatDistance(f.at, at) < radius * .6f) return;
            if (fires.Count > 20) fires.RemoveAt(0); fires.Add(new Patch { at = at, radius = radius, left = seconds }); Ev.Fire(at, radius, seconds);
        }
        static void Burning(float dt)
        {
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                var p = fires[i]; p.left -= dt; p.tick -= dt; if (p.left <= 0) { fires.RemoveAt(i); continue; }
                if (p.tick <= 0) { p.tick = .25f; foreach (var f in Horde.alive) if (f.Alive && Geo.FlatDistance(f.Pos, p.at) < p.radius + f.kind.radius * .5f && Mathf.Abs(f.Pos.y - p.at.y) < 1) f.Ignite(2.8f, null); if (On(Hero.I, p)) Hero.I.Seep(2.2f, Dmg.Fire); }
                fires[i] = p;
            }
        }
        static bool On(Hero h, in Patch p) { return h.Alive && !h.Untouchable && Geo.FlatDistance(h.Pos, p.at) < p.radius && Mathf.Abs(h.Pos.y - p.at.y) < .8f; }

        static void AddPuddle(Vector3 at)
        {
            if (puddles.Count > 12) { puddles[0].mark.live = false; puddles.RemoveAt(0); }
            puddles.Add(new Patch { at = at, radius = 1.55f, left = 5, mark = Mark(at) });
        }
        static Tell Mark(Vector3 at) { var t = Tells.Mark(puddles, 1.55f, new Color(.42f, .8f, .12f)); t.at = at; return t; }
        static void Puddles(float dt)
        {
            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var p = puddles[i]; p.left -= dt; p.tick -= dt; if (p.left <= 0) { p.mark.live = false; puddles.RemoveAt(i); continue; }
                if (p.tick <= 0 && On(Hero.I, p)) { p.tick = .3f; Hero.I.Seep(3.2f, Dmg.Fire); Hero.I.mired = .35f; }
                puddles[i] = p;
            }
        }
        public static bool Hot(Vector3 at, float room)
        {
            if (BloomGround.Foul(at, room)) return true; foreach (var p in fires) if (Geo.FlatDistance(at, p.at) < p.radius + room) return true; foreach (var p in puddles) if (Geo.FlatDistance(at, p.at) < p.radius + room) return true; return false;
        }

        public static void Clear()
        {
            for (int i = flying.Count - 1; i >= 0; i--) Finish(i); fires.Clear(); charges.Clear(); foreach (var p in puddles) p.mark.live = false; puddles.Clear();
        }

        // ---------- plain shapes until the effects arrive ----------
        static GameObject PlainLook(string id)
        {
            var g = GameObject.CreatePrimitive(id == "acid" ? PrimitiveType.Sphere : PrimitiveType.Capsule); UnityEngine.Object.Destroy(g.GetComponent<Collider>()); g.name = id;
            g.transform.localScale = id == "acid" ? Vector3.one * .28f : id == "shell" ? new Vector3(.06f, .07f, .06f) : new Vector3(.09f, .09f, .09f);
            g.GetComponent<Renderer>().sharedMaterial = Plain.Mat(id == "acid" ? new Color(.35f, .6f, .1f) : id == "molotov" ? new Color(.3f, .16f, .06f) : id == "frost" ? new Color(.5f, .7f, .8f) : id == "shock" ? new Color(.2f, .5f, .5f) : new Color(.16f, .18f, .12f)); return g;
        }
    }

    public static class Plain
    {
        static readonly Dictionary<Color, Material> made = new Dictionary<Color, Material>();
        public static Material Mat(Color c, bool glow = false)
        {
            var key = glow ? c * 3 : c; if (made.TryGetValue(key, out var m) && m) return m;
#if ZB_WEB
            m = new Material(Shader.Find(glow ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c);
#else
            var kept = Resources.Load<Material>(glow ? "Join/unlit" : "Join/lit"); m = kept ? new Material(kept) : new Material(Shader.Find(glow ? "HDRP/Unlit" : "HDRP/Lit"));     // kept in Resources so that a build has the shaders
            m.SetColor(glow ? "_UnlitColor" : "_BaseColor", c);
#endif
            return made[key] = m;
        }
    }
}

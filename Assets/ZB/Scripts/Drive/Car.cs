using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// A vehicle that can be driven. This file: what the kinds are, and how one moves.
// CarBody: parts, lamps, dents, smoke. CarFoes: running over and being climbed on. CarSound: engine, tyres, horn. HeroDrive: getting in and out.
//
// The movement is written by hand instead of with wheel colliders: a street five metres wide, a thumb on glass and forty bodies ask for something
// that always answers the same way, never rolls over, and never leaves the street through a wall.
namespace ZB.Play
{
    // Measured by the workshop, one file per model in Resources/Drive.
    [System.Serializable] public class CarInfo { public float zf, zr, R, track; public float[] seat, size; public string name; }

    // How a kind drives. Metres, seconds, kilograms over a thousand.
    public sealed class CarKind
    {
        public string id, name; public float top, accel, brake, mass, health, fuel, lat, turn; public bool siren;
        public static readonly CarKind[] All =
        {
            new CarKind { id = "saloon", name = "Old saloon||Vieille berline",        top = 17, accel = 8.5f, brake = 17, mass = 1.0f, health = 620, fuel = 55, lat = 13, turn = 2.3f },
            new CarKind { id = "van",    name = "Delivery van||Fourgon de livraison", top = 14.5f, accel = 6.5f, brake = 14, mass = 1.7f, health = 900, fuel = 60, lat = 10, turn = 1.9f },
            new CarKind { id = "patrol", name = "Patrol car||Voiture de patrouille",  top = 20, accel = 10.5f, brake = 19, mass = 1.15f, health = 700, fuel = 50, lat = 14.5f, turn = 2.5f, siren = true },
            new CarKind { id = "lorry",  name = "Armoured van||Fourgon blindé",       top = 12.5f, accel = 5.2f, brake = 11, mass = 4.2f, health = 1700, fuel = 50, lat = 8.5f, turn = 1.5f },
        };
        public static CarKind Get(string id) { foreach (var k in All) if (k.id == id) return k; return All[0]; }
    }

    public sealed partial class Car : MonoBehaviour, IHurt
    {
        public static readonly List<Car> all = new List<Car>();
        public CarKind kind; public CarInfo info; public float health, fuel; public bool driven, wrecked;
        public float speed, slip, turning;                                         // forwards, sideways to the right, radians a second
        public Vector3 velocity; public float steer, throttle; public bool braking, hand;
        public Vector3 Pos => at; public Vector3 Heading => Geo.FromYaw(yaw);
        public Vector3 Half => new Vector3(info.size[0 + 1] / 2, info.size[2] / 2, info.size[0] / 2);
        public Surf Surface => Surf.Metal; public bool Alive => !wrecked; public bool Runs => !wrecked && dying < 0 && fuel > 0;
        public Vector3 Seat => transform.TransformPoint(new Vector3(info.seat[0], 0, info.seat[2]));

        Vector3 at, dry; float yaw; BoxCollider low, high; NavMeshObstacle block; float still, gripNow = 1;
        static readonly Collider[] near = new Collider[48]; static readonly RaycastHit[] rays = new RaycastHit[8];
        const float Step = .28f, Lift = .40f;                                      // longest move between two looks at the walls; what the wheels climb by themselves

        // ---------- arriving ----------
        public static Car Create(string id, Vector3 where, float heading, Color colour)
        {
            var prefab = Resources.Load<GameObject>("Drive/" + id); var text = Resources.Load<TextAsset>("Drive/" + id); if (!prefab || !text) return null;
            var g = Instantiate(prefab); g.name = "ride " + id; var c = g.AddComponent<Car>(); c.kind = CarKind.Get(id); c.info = JsonUtility.FromJson<CarInfo>(text.text); c.health = c.kind.health; c.fuel = c.kind.fuel;
            c.at = c.dry = where; c.yaw = heading; c.Dress(colour); c.Shapes(); c.Settle(1); c.Pose(0); all.Add(c); return c;
        }
        void OnDestroy() { all.Remove(this); Silence(); Unpaint(); foreach (var g in loose) if (g) Destroy(g); }

        void Shapes()
        {
            // Moved by hand, but known to the physics as something that moves: otherwise every frame it rebuilds its picture of the whole town.
            var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.interpolation = RigidbodyInterpolation.None;
            var h = Half; low = gameObject.AddComponent<BoxCollider>(); low.center = new Vector3(0, Lift + .26f, 0); low.size = new Vector3(h.x * 1.86f, .52f, h.z * 1.88f);     // a hand narrower than the bodywork: a scrape instead of a jam
            high = gameObject.AddComponent<BoxCollider>(); bool box = kind.id == "van" || kind.id == "lorry"; high.center = new Vector3(0, (.92f + h.y * 2) / 2, box ? -h.z * .1f : -h.z * .1f); high.size = new Vector3(h.x * 1.66f, h.y * 2 - .92f, h.z * (box ? 1.75f : 1.1f));
            // Bodies walk round it whether it stands or rolls; when it has stood a while it is cut out of the walking map.
            block = gameObject.AddComponent<NavMeshObstacle>(); block.shape = NavMeshObstacleShape.Box; block.center = new Vector3(0, .8f, 0); block.size = new Vector3(h.x * 2, 1.6f, h.z * 2); block.carving = true; block.carveOnlyStationary = true; block.carvingTimeToStationary = .8f; block.carvingMoveThreshold = .3f;
            Layers(false);
        }
        // Driven, it stops nothing that comes from inside it; standing, it is a piece of the street like any other.
        void Layers(bool drive) { int l = drive ? Layer.Actor : Layer.Prop; gameObject.layer = l; }

        // ---------- one frame ----------
        // want: where to go, in the world, length 0..1 (a thumb, the view from above). pedals: x steers, y drives (over the shoulder).
        public void Drive(float dt, bool pointing, Vector3 want, Vector2 pedals, bool handbrake)
        {
            double began = Time.realtimeSinceStartupAsDouble; hand = handbrake; float gas = 0, wheel = 0; if (!Runs) { want = Vector3.zero; pedals = Vector2.zero; }
            if (pointing) Point(want, dt, out gas, out wheel); else Pedals(pedals, out gas, out wheel);
            steer = Mathf.MoveTowards(steer, wheel, dt * (Mathf.Abs(wheel) < Mathf.Abs(steer) ? 7 : 4.6f)); throttle = Mathf.MoveTowards(throttle, gas, dt * 5); if (Mathf.Abs(gas) > .05f) fuel = Mathf.Max(0, fuel - dt * (.35f + .65f * Mathf.Abs(gas)));
            Push(gas, pointing, dt); Roll(dt); still = velocity.sqrMagnitude < .2f ? still + dt : 0; Foes(dt); Settle(dt); Pose(dt); Trouble(dt); Sound(dt); double took = Time.realtimeSinceStartupAsDouble - began; cost += took; worst = System.Math.Max(worst, took); counted++;
        }
        // Nobody at the wheel: rolls to a stop.
        public void Coast(float dt) { if (velocity.sqrMagnitude > .01f || Mathf.Abs(turning) > .01f) { hand = false; throttle = 0; Push(0, false, dt); Roll(dt); Foes(dt); Settle(dt); } Pose(dt); Trouble(dt); Sound(dt); }

        // Go where the thumb points. Turns even from rest, eases off before a corner it could not take, backs out when the way is behind and close.
        float backing;
        void Point(Vector3 want, float dt, out float gas, out float wheel)
        {
            gas = wheel = 0; float m = Mathf.Min(1, want.magnitude); braking = false; if (m < .12f) { backing = 0; braking = speed > .5f; gas = 0; return; }
            float angle = Mathf.DeltaAngle(yaw, Geo.Yaw(want)); backing = Mathf.Max(0, backing - dt);
            if (blockedFor > .35f && Mathf.Abs(angle) < 80) backing = .75f;       // nose against something: give it room first
            if (Mathf.Abs(angle) > 125 && speed < 4 && backing <= 0 && !Roomy()) backing = .5f;
            if (backing > 0) { gas = -.7f; wheel = Mathf.Clamp(-angle / 40, -1, 1); return; }
            float corner = Mathf.Max(.24f, Mathf.Pow(Mathf.Clamp01(Mathf.Cos(angle * Mathf.Deg2Rad * .8f)), 1.4f)), aim = kind.top * m * corner; wheel = Mathf.Clamp(angle / 26, -1, 1);
            if (speed > aim + 1) { braking = true; gas = -Mathf.Clamp01((speed - aim) / 5); } else gas = Mathf.Clamp01((aim - speed) / 2.5f);
        }
        bool Roomy() { var h = Half; return !Physics.CheckBox(at + Vector3.up * (Lift + .5f), new Vector3(h.z, .3f, h.z), Quaternion.Euler(0, yaw, 0), Layer.Solid & ~(1 << Layer.Ground), QueryTriggerInteraction.Ignore); }
        void Pedals(Vector2 p, out float gas, out float wheel) { gas = p.y; braking = p.y < -.1f && speed > .6f || p.y > .1f && speed < -.6f; wheel = p.x * (speed < -.4f ? -1 : 1); }

        void Push(float gas, bool pointing, float dt)
        {
            var f = Heading; var r = new Vector3(f.z, 0, -f.x); speed = Vector3.Dot(velocity, f); slip = Vector3.Dot(velocity, r); float fast = Mathf.Abs(speed), wet = .92f;
            // engine and brakes
            float reverse = kind.top * .38f; if (braking) speed = Mathf.MoveTowards(speed, 0, kind.brake * wet * Mathf.Max(.45f, Mathf.Abs(gas)) * dt);
            else if (gas > 0) speed += kind.accel * gas * Mathf.Clamp01(1.25f * (1 - speed / (kind.top * Mathf.Max(.35f, gas)))) * dt; else if (gas < 0 && speed > -reverse) speed += kind.accel * .7f * gas * dt;
            speed = Mathf.MoveTowards(speed, 0, (Mathf.Abs(gas) < .05f ? 2.6f : .25f) * dt); if (hand) speed = Mathf.MoveTowards(speed, 0, 8.5f * dt);
            // the front wheels ask for a turn, the tyres allow so much of it; at walking pace they get a car round the corner of a four metre alley in one go
            float most = kind.lat * wet * gripNow * (hand ? 1.35f : 1), low = kind.turn, turn; if (pointing) turn = steer * Mathf.Min(low, most / Mathf.Max(fast, 1)) * Mathf.Clamp01(.55f + fast / 3); else { float lockTo = Mathf.Lerp(.95f, .13f, Mathf.Pow(Mathf.Clamp01(fast / 19), .8f)); turn = (Mathf.Abs(gas) > .2f && fast < 2.4f ? Mathf.Sign(gas) * Mathf.Max(fast, 1.8f) : speed) * Mathf.Tan(steer * lockTo) / (info.zf - info.zr); if (Mathf.Abs(steer) > .75f && fast > 6.5f && !hand) speed = Mathf.MoveTowards(speed, 0, (Mathf.Abs(steer) - .5f) * 14 * dt); turn = Mathf.Clamp(turn, -Mathf.Min(low, most / Mathf.Max(fast, 1)), Mathf.Min(low, most / Mathf.Max(fast, 1))); if (hand && fast > 4) turn *= 1.55f; }
            turning = Mathf.Lerp(turning, turn, Geo.Ease(pointing ? 14 : 11, dt));
            // sideways: the tyres take it away, less so on the handbrake, and what they take comes back as speed
            float hold = kind.lat * (hand && !pointing ? .42f : pointing ? 4 : 1.9f) * wet * dt, before = Mathf.Abs(slip); slip = Mathf.MoveTowards(slip, 0, hold); if (!hand && !braking && fast > 2) speed += Mathf.Sign(speed) * (before - Mathf.Abs(slip)) * .35f;
            speed = Mathf.Clamp(speed, -reverse * 1.2f, kind.top * 1.08f); velocity = f * speed + r * slip;
        }

        // ---------- moving, never through a wall ----------
        float blockedFor;
        void Roll(float dt)
        {
            float far = velocity.magnitude * dt + Mathf.Abs(turning) * dt * Half.z; int n = Mathf.Clamp(Mathf.CeilToInt(far / Step), 1, 8); bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                var from = at; float was = yaw; yaw += turning * Mathf.Rad2Deg * dt / n; at += velocity * dt / n;
                float deep = Clear(4, true); if (deep > .06f)
                {   // it does not fit: first without the turn, then without the move
                    yaw = was; if (Clear(3, false) > .06f) { at = from; velocity *= .3f; } turning *= .2f; blocked = true;
                }
                blocked |= touched; Edge(from); if (wrecked) return;
            }
            speed = Vector3.Dot(velocity, Heading); blockedFor = blocked && Mathf.Abs(speed) < 1.2f && Mathf.Abs(throttle) > .3f ? blockedFor + dt : 0; if (!blocked && !Harbour.Sea(at)) dry = at; var b = Town.I.bounds; at.x = Mathf.Clamp(at.x, b.min.x + 2, b.max.x - 2); at.z = Mathf.Clamp(at.z, b.min.z + 2, b.max.z - 2);
        }

        // Pushes the body out of whatever it overlaps. Returns how deep it still is afterwards.
        public Collider against; public static double cost, worst; public static int counted;      // for the test drives
        bool touched; readonly Dictionary<Thing, float> struck = new Dictionary<Thing, float>();
        float Clear(int tries, bool crash)
        {
            touched = false; float deep = 0; var q = Quaternion.Euler(0, yaw, 0); int mask = Layer.Solid & ~(1 << Layer.Ground);
            for (int k = 0; k < tries; k++)
            {
                deep = 0; var middle = at + q * low.center; int n = Physics.OverlapBoxNonAlloc(middle, low.size / 2, near, q, mask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var c = near[i]; if (c.transform == transform) continue;
                    if (!Physics.ComputePenetration(low, at, q, c, c.transform.position, c.transform.rotation, out var way, out float by) || by < .001f) continue;
                    if (way.y > .72f) continue;                                    // the ground, a kerb, a slab: the wheels see to those
                    way.y = 0; if (way.sqrMagnitude < .01f) continue; way.Normalize(); if (crash && Break(c, way)) continue;
                    touched = true; against = c; deep = Mathf.Max(deep, by); at += way * (by + .002f); float into = -Vector3.Dot(velocity, way); if (into > 0) { if (crash) Crash(c, way, into); velocity += way * (into * (into > 5 ? 1.18f : 1)); velocity *= 1 - Mathf.Min(.5f, into * .02f); Straighten(way, into); }
                }
                if (deep < .004f) return 0;
            }
            return deep;
        }
        // Scraping along a wall turns the nose along it: that is what keeps a tight street from being a trap.
        void Straighten(Vector3 way, float into)
        {
            var along = Vector3.Cross(Vector3.up, way); if (Vector3.Dot(along, Heading) < 0) along = -along; float a = Mathf.DeltaAngle(yaw, Geo.Yaw(along)); if (Mathf.Abs(a) < 62 && speed > 1) turning = Mathf.Lerp(turning, Mathf.Clamp(a * .06f, -1.8f, 1.8f), .5f);
        }

        // Bins, benches, crates and fences give way and cost some speed.
        Thing leant; float leaning;
        bool Break(Collider c, Vector3 way)
        {
            var t = c.GetComponentInParent<Thing>(); if (!t || !t.Alive) return false; float into = -Vector3.Dot(velocity, way); if (into < 2.2f) { if (Mathf.Abs(throttle) < .4f || t.name.StartsWith("car ")) return false; if (leant != t) { leant = t; leaning = 0; } if ((leaning += Time.deltaTime) < .45f) return false; leaning = 0; into = 7; }     // leaned on for a while, a fence gives way too
            if (struck.TryGetValue(t, out var last) && Time.time < last) return false; struck[t] = Time.time + .4f;
            var b = c.bounds; float strong = into * into * 1.5f * Mathf.Sqrt(kind.mass), size = b.size.magnitude; if (t.name.StartsWith("car ")) strong *= .22f; var p = c.ClosestPoint(at + Vector3.up * .7f + velocity.normalized * Half.z); t.Hurt(new Hit { amount = strong, force = 900 * kind.mass, type = Dmg.Blunt, point = p, dir = velocity.normalized, normal = way, weapon = "", by = Hero.I ? Hero.I.body : null });
            if (t.Alive) return false; velocity *= 1 - Mathf.Clamp(size * .05f / Mathf.Sqrt(kind.mass), .03f, .28f); Dent(p, way, into * .5f); Wear(into * 1.1f); Cams.Bump(at, 1, .18f); return true;
        }
        float crashAt;
        void Crash(Collider c, Vector3 way, float into)
        {
            if (into < 2.5f) { if (into > .8f) Scrape(way); return; } if (Time.time < crashAt) return; crashAt = Time.time + .22f;
            var p = Physics.ClosestPoint(at + Vector3.up * .6f - way * .5f, low, at, Quaternion.Euler(0, yaw, 0)); p = at + Quaternion.Euler(0, yaw, 0) * Edgewise(-way) + Vector3.up * .55f; var surf = c.GetComponentInParent<IHurt>() is IHurt h ? h.Surface : Surf.Stone;
            Dent(p, way, into); Wear(Mathf.Max(0, into - 5) * Mathf.Max(0, into - 5) * .75f + into * .7f); Fx.Sparks(p, way, (int)(into * 3)); Ev.Impact(p, way, -way, surf, Dmg.Blunt); Thump(p, into); if (driven) { Cams.Hit(-way, Mathf.Clamp01(into / 14)); Hero.I.rumble.Play(Mathf.Clamp01(into / 12), .4f, 160); } if (into > 9) Shatter(-way); Shake(way, into); Fling(into);
        }
        // The point of the bumper or flank that looks this way.
        Vector3 Edgewise(Vector3 world) { var d = Quaternion.Euler(0, -yaw, 0) * world; var h = Half; float k = Mathf.Min(h.x / Mathf.Max(.001f, Mathf.Abs(d.x)), h.z / Mathf.Max(.001f, Mathf.Abs(d.z))); return d * k; }

        // ---------- the quay ----------
        void Edge(Vector3 from)
        {
            if (!Harbour.Sea(at + Heading * (Half.z * .35f * Mathf.Sign(speed)))) return; if (driven) Hero.I.ThrownClear(dry - velocity.normalized * 1.5f); StartCoroutine(Sink());
        }
        System.Collections.IEnumerator Sink()
        {
            if (wrecked) yield break; wrecked = true; dying = -1; Dark(); Silence(); low.enabled = high.enabled = block.enabled = false; float fall = 0, t = 0, water = float.NaN; var v = velocity; velocity = Vector3.zero; bool wet = false;
            while (t < 4) { float dt = Time.deltaTime; t += dt; fall += (wet ? -fall * 2.4f + 1.1f : 9.8f) * dt; var p = transform.position + v * dt + Vector3.down * fall * dt; v *= Mathf.Exp(-(wet ? 2 : .2f) * dt); transform.position = p; transform.Rotate((wet ? 4 : 26) * dt, 0, 5 * dt); if (!wet && Harbour.Sea(p) && p.y < Harbour.I.plan.water + .3f) { wet = true; water = p.y; for (int i = 0; i < 7; i++) Ev.Impact(p + Quaternion.Euler(0, i * 51, 0) * Vector3.forward * 1.3f, Vector3.up, Vector3.down, Surf.Water, Dmg.Blunt); } yield return null; }
            Destroy(gameObject);
        }

        // ---------- standing on the ground: four wheels feel for it, the body leans and bounces on them ----------
        readonly float[] wheelY = new float[4]; float bodyY, bodyV, pitch, pitchV, roll, rollV, lastSpeed;
        void Settle(float dt)
        {
            var q = Quaternion.Euler(0, yaw, 0); float mid = 0; for (int i = 0; i < 4; i++) { var p = at + q * new Vector3(i % 2 == 0 ? -info.track : info.track, 0, i < 2 ? info.zf : info.zr); float y = Under(p); wheelY[i] = dt >= 1 ? y : Mathf.Lerp(wheelY[i], y, Geo.Ease(26, dt)); mid += wheelY[i] / 4; }
            at.y = mid; float push = dt > 0 && dt < 1 ? Mathf.Clamp((speed - lastSpeed) / dt, -16, 12) : 0; lastSpeed = speed; float base_ = info.zf - info.zr, wide = info.track * 2;
            float toPitch = Mathf.Atan2((wheelY[2] + wheelY[3] - wheelY[0] - wheelY[1]) / 2, base_) * Mathf.Rad2Deg - push * .20f, toRoll = Mathf.Atan2((wheelY[1] + wheelY[3] - wheelY[0] - wheelY[2]) / 2, wide) * Mathf.Rad2Deg + Mathf.Clamp(turning * speed, -12, 12) * .28f;
            if (dt >= 1) { bodyY = mid; pitch = toPitch; roll = toRoll; bodyV = pitchV = rollV = 0; return; }
            for (float left = dt; left > 0; left -= .01f) { float s = Mathf.Min(left, .01f); bodyV += ((mid - bodyY) * 260 - bodyV * 20) * s; bodyY += bodyV * s; pitchV += ((toPitch - pitch) * 120 - pitchV * 13) * s; pitch += pitchV * s; rollV += ((toRoll - roll) * 120 - rollV * 12) * s; roll += rollV * s; }
            bodyY = Mathf.Clamp(bodyY, mid - .09f, mid + .22f);
        }
        float Under(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * .75f, Vector3.down, rays, 3, Layer.Solid, QueryTriggerInteraction.Ignore); float best = -99; for (int i = 0; i < n; i++) if (rays[i].collider.transform != transform && rays[i].normal.y > .5f && rays[i].point.y > best && rays[i].point.y < at.y + .5f) best = rays[i].point.y; return best > -98 ? best : at.y;
        }
        // Something hit it: it rocks on its springs.
        void Shake(Vector3 way, float strength) { var d = Quaternion.Euler(0, -yaw, 0) * way; pitchV += d.z * strength * 3.2f; rollV -= d.x * strength * 3.6f; bodyV += strength * .05f; }

        // Stuck for good is not allowed: after a while without leaving a spot the car is lifted to the nearest free piece of street.
        public bool Free()
        {
            for (int ring = 1; ring < 7; ring++) for (int i = 0; i < 12; i++) { var p = at + Geo.FromYaw(yaw + i * 30) * ring * 1.1f; if (!Nav.Sample(p, out var g, 1, .8f) || Mathf.Abs(g.y - at.y) > 1) continue; foreach (float a in new[] { 0f, 90f, 45f, -45f }) if (Fits(g, yaw + a)) { at = g; yaw += a; velocity = Vector3.zero; turning = speed = slip = 0; Settle(1); Pose(0); return true; } }
            return false;
        }
        public bool Fits(Vector3 p, float heading) { var q = Quaternion.Euler(0, heading, 0); int n = Physics.OverlapBoxNonAlloc(p + q * low.center, low.size / 2 + Vector3.one * .06f, near, q, Layer.Solid & ~(1 << Layer.Ground), QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (near[i].transform != transform) return false; return true; }
        // Bodies all round it are a reason to be slow, not to be stuck.
        public bool Pressed { get { int n = 0; foreach (var f in Horde.alive) if (f.Alive && Geo.FlatDistance(f.Pos, at) < Half.z + 1.2f) n++; return n > 2; } }
        public void Taken() { Layers(true); block.carving = false; Ways.Changed(new Bounds(at, Vector3.one * 5)); }
        public void Left() { Layers(false); block.carving = true; LetGo(true); lights = true; }
        public void PutAt(Vector3 p, float heading) { at = dry = p; yaw = heading; velocity = Vector3.zero; turning = speed = slip = 0; Settle(1); Pose(0); Physics.SyncTransforms(); }
    }
}

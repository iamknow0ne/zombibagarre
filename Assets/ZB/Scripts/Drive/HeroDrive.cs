using UnityEngine;

// The hero at the wheel: getting in, driving, shooting out of the window, getting out or being thrown out.
// While riding, the hero's body stays in its seat and moves with the car, so everything that looks for the hero (foes, cameras, sound) still finds them.
namespace ZB.Play
{
    public sealed partial class Hero
    {
        public Car car { get; private set; } public bool Riding => car; public bool Seated => car && boarding >= BoardTime;
        static bool told; const float BoardTime = .55f; float boarding, ownRadius, stuckIn; Vector3 boardFrom; Quaternion boardTurn; Vector3 stuckAt;
        public bool Shooting => sinceShot < 1.1f;
        public float Boarded => Mathf.Clamp01(boarding / BoardTime);

        // ---------- in ----------
        // No line can be thrown from the seat: Heights, which looks for the hook, is not called while riding.
        public bool Board(Car c)
        {
            if (car || !Alive || !c || !c.Runs || c.driven || move != Move.Free || swing != null || throwing || OnRoof || sinking) return false; hookReady = false; Mark(false, false); car = c; c.driven = true; boarding = 0; boardFrom = Pos; boardTurn = transform.rotation; velocity = Vector3.zero; aimAmount = 0; StopPreview(); feet.enabled = false; stuckIn = 0; stuckAt = c.Pos;
            ownRadius = body.radius; body.radius = c.Half.x + .12f; c.Door(DoorSide(c), true); c.hazards = false; c.lights = true; body.Act("interact"); c.Taken(); Sitting.Down(this); rumble.Play(.1f, .3f, 80); return true;
        }
        float DoorSide(Car c) { return Vector3.Dot(Pos - c.Pos, c.transform.right) < 0 ? -1 : 1; }

        // Called instead of walking and fighting on foot. The order is the same as in Tick.
        void Ride(float dt)
        {
            var c = car; Timers(dt); traits.Tick(dt); if (Controls.Down(Do.Focus)) Focus.Toggle(); boarding += dt;
            if (boarding < BoardTime)
            {
                float k = Mathf.SmoothStep(0, 1, Boarded); transform.SetPositionAndRotation(Vector3.Lerp(boardFrom, c.Seat, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .12f, Quaternion.Slerp(boardTurn, c.transform.rotation, k)); facing = c.Heading; Aim(); body.Drive(Vector3.zero, facing, aimPoint, 0); c.Drive(dt, true, Vector3.zero, Vector2.zero, false); Publish();
                if (boarding + dt >= BoardTime) { c.Door(0, false); c.Slam(); c.StartUp(); if (!told) { told = true; if (Run.device == "touch") Ev.Note(c.kind.name, "P is the handbrake. The open door lets you out.||P est le frein à main. La porte ouverte vous fait descendre."); else Ev.Note(c.kind.name, Controls.Prompt(Do.Dodge) + " handbrake, " + Controls.Prompt(Do.Melee) + " horn, " + Controls.Prompt(Do.Interact) + " to get out||" + Controls.Prompt(Do.Dodge) + " frein à main, " + Controls.Prompt(Do.Melee) + " klaxon, " + Controls.Prompt(Do.Interact) + " pour descendre"); } }
                return;
            }
            bool pointing = Run.view == View.Top || Run.device == "touch"; var v = Controls.move; c.Drive(dt, pointing, pointing ? Cams.Flatten(v) : Vector3.zero, v, Controls.Held(Do.Dodge)); if (!car) { Publish(); return; }      // it went into the harbour or blew up under us
            if (Controls.Take(Do.Melee, .1f) | Controls.Take(Do.Throw, .1f)) c.Horn(); transform.SetPositionAndRotation(c.Seat, c.transform.rotation); velocity = c.velocity; Aim(); facing = c.Heading; Window(dt); body.Drive(Vector3.zero, facing, aimPoint, sinceShot < .8f ? 1 : aimAmount); Publish();
            if (!Unstick(dt, v) && Controls.Take(Do.Interact, .2f)) Leave();
        }

        // Shooting from the seat: the same guns, a good deal less steady, worse the faster the car goes.
        void Window(float dt)
        {
            if (hands[0] == null || hands[0].def.melee) return; float loose = .030f + Mathf.Abs(car.speed) * .0016f; foreach (var g in hands) if (g != null) g.bloom = Mathf.Max(g.bloom, loose); move = Move.Free; busy = Mathf.Min(busy, 0); Guns(dt); if (sinceShot < .02f) car.ShotOut(flatAim);
        }

        // Wedged between two walls: after two seconds of trying in vain the car finds itself a free spot nearby.
        bool Unstick(float dt, Vector2 v)
        {
            if (v.magnitude < .4f || !car.Runs || Geo.FlatDistance(car.Pos, stuckAt) > 1.3f) { stuckIn = 0; stuckAt = car.Pos; return false; } if ((stuckIn += dt) < 2.6f) return false; stuckIn = 0; if (car.Riders > 0 || car.Pressed) return false; GameDev.Problem("car wedged at " + car.Pos + " by " + (car.against ? car.against.name : "nothing")); car.Free(); return false;
        }

        // ---------- out ----------
        public void Leave()
        {
            var c = car; if (!c) return; float quick = c.velocity.magnitude; c.Door(-1, true); c.Slam(); Step(c, OutOf(c)); velocity = Vector3.ClampMagnitude(c.velocity * .5f, 5); if (quick > 7) Hurt(new Hit { amount = quick * 1.1f, force = 60, type = Dmg.Blunt, point = Pos, dir = c.velocity.normalized, normal = Vector3.up, weapon = "" }); c.Left();
        }
        void Step(Car c, Vector3 to) { car = null; c.driven = false; body.radius = ownRadius; body.Hidden(false); transform.rotation = Quaternion.LookRotation(facing); Place(to); safeFor = Mathf.Max(safeFor, .5f); move = Move.Free; boarding = 0; }
        // Beside the driver's door, else the other side, else behind, else the nearest piece of street.
        Vector3 OutOf(Car c)
        {
            var h = c.Half; foreach (var o in new[] { new Vector3(-h.x - .55f, 0, .1f), new Vector3(h.x + .55f, 0, .1f), new Vector3(-h.x - .55f, 0, -1.2f), new Vector3(h.x + .55f, 0, -1.2f), new Vector3(0, 0, -h.z - .6f), new Vector3(0, 0, h.z + .6f) })
            {
                var p = c.Pos + Quaternion.Euler(0, Geo.Yaw(c.Heading), 0) * o; if (!Geo.Ground(p, out var g) || Mathf.Abs(g.y - c.Pos.y) > .9f || Harbour.Sea(g)) continue; if (Physics.CheckCapsule(g + Vector3.up * .45f, g + Vector3.up * 1.5f, .3f, Layer.Solid & ~(1 << Layer.Ground), QueryTriggerInteraction.Ignore) || !Geo.Clear(c.Pos + Vector3.up * 1.1f, g + Vector3.up * 1.1f)) continue; return g;
            }
            return Nav.Sample(c.Pos, out var n, 9) ? n : Town.I.start;
        }
        // The car goes off the quay: the driver does not.
        public void ThrownClear(Vector3 dry) { var c = car; if (!c) return; if (!Nav.Sample(dry, out var p, 6)) p = dry; Step(c, p); Knocked(18, (p - c.Pos).normalized); }
        // The car goes up: the driver is out of it a moment earlier, and not unharmed.
        public void BlownOut() { var c = car; if (!c) return; Step(c, OutOf(c)); velocity = Geo.FlatDir(c.Pos, Pos, -c.Heading) * 7; safeFor = 0; Knocked(26, velocity.normalized); safeFor = .4f; }
        void Knocked(float amount, Vector3 dir) { hurtWait = 0; safeFor = 0; Hurt(new Hit { amount = Mathf.Min(amount, Mathf.Max(1, health - 1)), force = 240, type = Dmg.Blunt, point = Chest, dir = dir, normal = Vector3.up, weapon = "" }); }

        // ---------- wounds while inside ----------
        // Hooked in Hurt and Seep: the car takes the blow; what gets through a broken window comes back as a smaller one.
        bool clawing; float Shielded(in Hit h) { if (!car || clawing) return 1; float share = car.Shield(h); return car ? share : 1; }
        public void Clawed(float amount, Vector3 dir) { clawing = true; Hurt(new Hit { amount = amount, force = 20, type = Dmg.Blade, point = Chest, dir = dir, normal = -dir, weapon = "" }); clawing = false; }
    }
}

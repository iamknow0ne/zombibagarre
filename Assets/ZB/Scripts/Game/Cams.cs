using UnityEngine;

// One camera, two ways of looking, and a blend between them: from above (heavy, leads toward the aim) and over the shoulder.
// Both are described by the same few numbers (a point, two angles, a distance, a lens), so switching is a swoop and never a cut.
namespace ZB.Play
{
    public static partial class Cams
    {
        struct Shot { public Vector3 focus; public float yaw, pitch, side, back, lens; }

        public static Camera cam; static Transform rig;
        static float yaw, pitch, topYaw, blend, side = 1, sideNow = 1, trauma, dip, dipSpeed, sway;     // blend: 0 above, 1 shoulder
        static Vector2 recoil, recoilSpeed; static Vector3 follow, followSpeed, lead, leadSpeed, push, pushSpeed; static float height, heightSpeed, distance = 15, distanceSpeed, back = 2.1f, sideRoom = 1, lens = 58, lensSpeed, aimed;
        static float finishFor; static Foe finishOn, tracked; static float trackedYaw; static readonly Shot[] shots = new Shot[2];

        // ---------- what the hero asks ----------
        public static Vector3 Forward => Geo.FromYaw(ShownYaw);
        static float ShownYaw => Mathf.LerpAngle(topYaw, yaw, Soft(blend));
        public static Vector3 Flatten(Vector2 v) { var f = Forward; return f * v.y + new Vector3(f.z, 0, -f.x) * v.x; }
        // Straight through the middle of the picture, with this frame's input already in it.
        public static Ray Sight() { return new Ray(rig.position, Quaternion.Euler(pitch - recoil.y, yaw + recoil.x, 0) * Vector3.forward); }
        public static Ray PointerRay(Vector2 pixels) { return cam.ScreenPointToRay(pixels); }
        static float Soft(float t) { return t * t * t * (t * (t * 6 - 15) + 10); }

        // ---------- starting, switching ----------
        public static void SetUp()
        {
            cam = Camera.main; if (!cam) { cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); }
            rig = cam.transform; cam.nearClipPlane = .06f;
        }
        public static void Behind(Hero h)
        {
            Run.view = Settings.Get("view") > .5f ? View.Shoulder : View.Top; blend = Run.view == View.Shoulder ? 1 : 0; side = sideNow = Settings.Get("side") > .5f ? -1 : 1;
            yaw = Geo.Yaw(h.facing); topYaw = Settings.Get("turn") > .5f ? 0 : Mathf.Round(yaw / 90) * 90; pitch = 6; follow = h.Pos; height = h.Pos.y; lead = push = Vector3.zero; recoil = recoilSpeed = Vector2.zero; trauma = dip = 0; distance = 15; back = 2.1f; Place(0);
        }
        public static void Switch(View v)
        {
            if (v == Run.view) return; Run.view = v; var h = Hero.I; if (!h) return; follow = h.Pos;
            if (v == View.Top) { topYaw = Settings.Get("turn") > .5f ? 0 : Mathf.Round(yaw / 90) * 90; topYaw = yaw + Mathf.DeltaAngle(yaw, topYaw); }
            else { yaw = Geo.Yaw(h.flatAim); pitch = 7; back = 2.1f; }
        }
        public static void Face(float to) { yaw = to; pitch = 6; follow = Hero.I.Pos; height = Hero.I.Pos.y; topYaw = Mathf.Round(to / 90) * 90; }      // stills
        public static Vector3? stand; public static Vector3 standAt;                    // stills: from here, looking there
        public static void SwapSide() { side = -side; }

        // ---------- turning, before anything else this frame ----------
        public static void Look(float real)
        {
            blend = Mathf.MoveTowards(blend, Run.view == View.Shoulder ? 1 : 0, real / .7f);
            // One number that is none would stay for the rest of the night: nothing on the picture, no aim, no step.
            if (float.IsNaN(yaw + pitch + topYaw + height + distance + back + follow.sqrMagnitude + lead.sqrMagnitude + recoil.x + recoil.y) && Hero.I) { GameDev.Problem("the camera lost its numbers"); Behind(Hero.I); }
            if (Run.view != View.Shoulder) return; var v = Controls.look; if (Run.device != "keyboard") v = Assist(v);
            yaw += v.x; pitch = Mathf.Clamp(pitch - v.y, -58, 62);
        }
        // A stick near a target turns slower, and follows it a little when either moves.
        static Vector2 Assist(Vector2 v)
        {
            float k = Settings.Get("assist"); var h = Hero.I; if (k <= 0 || !h) return v; var ray = Sight(); Foe best = null; float near = 6.5f;
            foreach (var f in Horde.alive) { if (!f.Alive) continue; var to = f.Chest - ray.origin; if (to.magnitude > 32) continue; float a = Vector3.Angle(ray.direction, to); if (a < near) { near = a; best = f; } }
            if (!best || !Geo.Clear(ray.origin, best.Chest)) { tracked = null; return v; }
            float at = Geo.Yaw(best.Chest - ray.origin); if (tracked == best && (v.sqrMagnitude > 1e-6f || Controls.move.sqrMagnitude > .04f || Controls.Held(Do.Fire))) yaw += Mathf.DeltaAngle(trackedYaw, at) * .55f * k; tracked = best; trackedYaw = at;
            return v * Mathf.Lerp(1, .45f, k * (1 - near / 6.5f));
        }

        // ---------- placing, after everything has moved ----------
        public static void Place(float dt)
        {
            float real = Clock.real; var h = Hero.I; if (!h) return; finishFor -= real; for (float left = real; left > 0; left -= .012f) Springs(Mathf.Min(left, .012f));
            shots[0] = Above(h, real); shots[1] = Shoulder(h, real); Ride(h, real); float b = Soft(blend); var a = shots[0]; var s = shots[1];
            var focus = Vector3.Lerp(a.focus, s.focus, b); float y = Mathf.LerpAngle(a.yaw, s.yaw, b), p = Mathf.Lerp(a.pitch, s.pitch, b), d = a.back * Mathf.Pow(s.back / a.back, b), l = Mathf.Lerp(a.lens, s.lens, b), off = s.side * b;
            var turn = Quaternion.Euler(p, y, 0); var at = focus + turn * new Vector3(off, 0, -d);
            Shake(b, out var shakeTurn, out var shakeMove); rig.SetPositionAndRotation(at + turn * shakeMove + push * (1 - b), turn * shakeTurn); cam.fieldOfView = l * (1 - .035f * (1 - Clock.focus) / .68f);
            if (stand.HasValue) rig.SetPositionAndRotation(stand.Value, Quaternion.LookRotation(standAt - stand.Value));
            Feet(h, b < .5f && !h.Riding); Veil(b > .5f);
            h.body.Hidden(b > .5f && Vector3.Distance(rig.position, h.Pos + Vector3.up * 1.5f) < .5f && h.Alive);
        }

        // From above, a thin pale ring at the hero's feet: the eye never has to search for it.
        static Tell ring; static readonly object ringKey = new object();
        static void Feet(Hero h, bool on)
        {
            if (ring != null && (!ring.live || !ring.box)) ring = null; if (!on || !h.Alive) { if (ring != null) ring.live = false; ring = null; return; }
            ring ??= Tells.Ring(ringKey, h.Pos, .07f, new Color(.62f, .80f, .92f)); ring.time = Mathf.Min(ring.time, 1); ring.at = h.Pos; ring.radius = .62f;
        }

        // Over the shoulder, a body right in front of the lens would fill the picture: it steps out of it.
        static void Veil(bool on)
        {
            Vector3 lens = rig.position, heart = Hero.I.Pos; heart.y = lens.y; heart = Vector3.Lerp(lens, heart, .82f);      // from the lens nearly to the hero's back
            foreach (var f in Horde.alive) { var p = f.Pos; p.y = lens.y; bool close = on && f.Alive && Mathf.Abs(rig.position.y - f.Pos.y) < f.body.height + .5f && (Geo.ToSegment(p, lens, heart, out _) < f.kind.radius + .28f || Geo.FlatDistance(f.Pos, lens) < f.kind.radius + 1f); if (close == f.veiled) continue; f.veiled = close; f.body.Hidden(close); }
        }

        static Shot Above(Hero h, float real)
        {
            follow = Vector3.SmoothDamp(follow, h.Pos, ref followSpeed, .13f, 99, Mathf.Max(real, 1e-4f));
            var to = Geo.Flat(h.aimPoint - h.Pos); float reach = Run.aiming ? 4.2f : 2.3f; var want = Vector3.ClampMagnitude(to * (Run.aiming ? .42f : .24f), reach) + Vector3.ClampMagnitude(h.velocity * .12f, .9f);
            int near = 0; foreach (var f in Horde.alive) if (Geo.FlatDistance(f.Pos, h.Pos) < 15) near++; float far = Mathf.Lerp(13, 17, near / 22f);
            var boss = Run.boss; if (boss) { var gap = Geo.Flat(boss.transform.position - h.Pos); if (gap.magnitude < 26) { want = want * .4f + gap * .4f; far = Mathf.Clamp(15.5f + gap.magnitude * .48f, 16.5f, 25); } }
            // However far the lead goes, the hero stays well inside the picture: less room up and down than sideways.
            var fwd = Geo.FromYaw(topYaw); var right = new Vector3(fwd.z, 0, -fwd.x); float along = Vector3.Dot(want, fwd), across = Vector3.Dot(want, right), tall = distance * .13f, broad = distance * .24f; want = fwd * Mathf.Clamp(along, -tall, boss ? tall * 1.6f : tall) + right * Mathf.Clamp(across, -broad, broad);
            if (finishFor > 0) { far = 9.5f; want = finishOn ? Geo.Flat(finishOn.Pos - h.Pos) * .5f : Vector3.zero; }
            lead = Vector3.SmoothDamp(lead, want, ref leadSpeed, finishFor > 0 ? .12f : .38f, 60, Mathf.Max(real, 1e-4f)); distance = Mathf.SmoothDamp(distance, far * Settings.Get("zoom"), ref distanceSpeed, finishFor > 0 ? .16f : .9f, 60, Mathf.Max(real, 1e-4f));
            return new Shot { focus = follow + lead + Vector3.up * .9f, yaw = topYaw, pitch = 54, back = distance, lens = 35 };
        }

        static Shot Shoulder(Hero h, float real)
        {
            float aim = Run.aiming ? 1 : 0; aimed = Mathf.MoveTowards(aimed, aim, real / .17f); float k = Mathf.SmoothStep(0, 1, aimed);
            height = Mathf.SmoothDamp(height, h.Pos.y, ref heightSpeed, .07f, 99, Mathf.Max(real, 1e-4f)); sideNow = Mathf.MoveTowards(sideNow, side, real * 7);
            float wide = Settings.Get("fov") + (h.Sprinting ? 5 : 0), want = finishFor > 0 ? 46 : Mathf.Lerp(wide, Settings.Get("fov") * 47 / 58, k); float far = Mathf.Lerp(2.85f, 2.2f, k) + (h.Sprinting ? .25f : 0);
            if (Run.boss) { var gap = Run.boss.transform.position - h.Pos; if (gap.magnitude < 24) { far += .75f * (1 - k * .6f); want += 4 * (1 - k); } } if (finishFor > 0) far = 1.6f;
            lens = Mathf.SmoothDamp(lens, want, ref lensSpeed, .09f, 999, Mathf.Max(real, 1e-4f));
            var turn = Quaternion.Euler(pitch, yaw, 0); var neck = new Vector3(h.Pos.x, height + Mathf.Lerp(1.98f, 1.84f, k) + dip, h.Pos.z); float room = Room(neck, turn, far, sideNow * Mathf.Lerp(.82f, .88f, k), real, out float beside); float tight = 1 - Mathf.Clamp01((room - .45f) / 1.35f); if (tight > 0) { beside *= Mathf.Lerp(1, .42f, tight); neck.y += .24f * tight; room = Mathf.Min(room, Reach(neck + turn * Vector3.right * beside, turn * Vector3.back, room, .15f)); }     // a wall behind: look over the shoulder from close by, never lose the hero
            float bob = 0, breathe = 0; if (Settings.On("sway")) { sway += real * (1.2f + h.velocity.magnitude * 1.35f); bob = Mathf.Sin(sway * 2) * .012f * Mathf.Min(1, h.velocity.magnitude / 5); breathe = Mathf.Sin(Time.unscaledTime * 1.3f) * .22f * (1 - k * .5f); }
            return new Shot { focus = neck + Vector3.up * bob, yaw = yaw + recoil.x, pitch = pitch - recoil.y + breathe, side = beside, back = room, lens = lens };
        }

        // Never inside a wall, never a jump: feelers beside the camera notice corners before the camera reaches them.
        static float Room(Vector3 neck, Quaternion turn, float want, float beside, float real, out float sideways)
        {
            var right = turn * Vector3.right; float free = Physics.SphereCast(neck, .16f, right * Mathf.Sign(beside), out var w, Mathf.Abs(beside) + .1f, Layer.Solid, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, w.distance - .06f) : Mathf.Abs(beside);
            sideRoom = Mathf.MoveTowards(sideRoom, Mathf.Min(1, free / Mathf.Max(.01f, Mathf.Abs(beside))), real * (free < Mathf.Abs(beside) * sideRoom ? 9 : 2.5f)); sideways = beside * sideRoom;
            var from = neck + right * sideways; float hard = Reach(from, turn * Vector3.back, want, .17f), soft = hard;
            for (int i = 0; i < 4; i++) { var tilt = turn * Quaternion.Euler(i == 2 ? 14 : i == 3 ? -10 : 0, i == 0 ? 24 : i == 1 ? -24 : 0, 0); soft = Mathf.Min(soft, Mathf.Lerp(want, Reach(from, tilt * Vector3.back, want, .1f), .55f)); }
            float target = Mathf.Min(hard, Mathf.Max(soft, .55f)); back = target < back ? Mathf.Lerp(back, target, Geo.Ease(22, real)) : Mathf.MoveTowards(back, target, real * 2.6f);
            if (back > hard && Physics.CheckSphere(from + turn * Vector3.back * back, .12f, Layer.Solid, QueryTriggerInteraction.Ignore)) back = hard; return Mathf.Max(.32f, back);
        }
        static float Reach(Vector3 from, Vector3 dir, float want, float radius) { return Physics.SphereCast(from, radius, dir, out var r, want + .05f, Layer.Solid, QueryTriggerInteraction.Ignore) ? Mathf.Min(want, r.distance) : want; }

        // ---------- weight ----------
        static void Springs(float dt)
        {
            trauma = Mathf.Max(0, trauma - dt * 1.5f);
            recoilSpeed += (-recoil * 210 - recoilSpeed * 23) * dt; recoil += recoilSpeed * dt;
            dipSpeed += (-dip * 190 - dipSpeed * 20) * dt; dip += dipSpeed * dt;
            pushSpeed += (-push * 170 - pushSpeed * 22) * dt; push += pushSpeed * dt;
        }
        static void Shake(float b, out Quaternion turn, out Vector3 move)
        {
            float k = trauma * trauma * Settings.Get("shake"), t = Time.unscaledTime * 19; float N(float s) { return (Mathf.PerlinNoise(t, s) - .5f) * 2; }
            float angle = Mathf.Lerp(.55f, 1.5f, b); turn = Quaternion.Euler(N(1) * angle * k, N(9) * angle * k, N(17) * angle * 1.4f * k); move = new Vector3(N(25), N(33), 0) * (Mathf.Lerp(.32f, .05f, b) * k);
        }
        static void Add(float t) { trauma = Mathf.Min(1, Mathf.Max(trauma, t) + t * .35f); }

        public static void Kick(WeaponDef d, Vector3 dir, bool sighted, int hand)
        {
            float k = Mathf.Lerp(.35f, 1, Settings.Get("shake")) * (sighted ? .8f : 1); recoilSpeed += new Vector2(Rng.Range(-.32f, .32f) + (hand == 1 ? -.1f : .1f), 1) * (d.kick * 25 * k); pushSpeed -= Geo.Flat(dir) * (d.kick * .85f * k); Add(d.trauma * (sighted ? .7f : 1));
        }
        public static void Hit(Vector3 dir, float strength) { pushSpeed += dir * (strength * 3); recoilSpeed += new Vector2(Rng.Sign * strength * 22, -strength * 26); Add(strength); }
        public static void Struck(Vector3 dir, float strength) { pushSpeed += Geo.Flat(dir) * (strength * 5); float s = Vector3.Dot(dir, rig ? rig.right : Vector3.right); recoilSpeed += new Vector2(s * 60, -40) * strength; Add(.25f + strength * .5f); }
        public static void Bump(Vector3 at, float size, float strength) { var h = Hero.I; if (!h) return; float d = Vector3.Distance(at, h.Pos); Add(strength * Mathf.Clamp01(1.25f - d / (size * 3 + 6))); if (d < size + 3) dipSpeed -= strength * .7f; }
        public static void Dodged(Vector3 dir) { dipSpeed -= .9f; pushSpeed += dir * .6f; }
        public static void Landed(float k) { dipSpeed -= 2.2f * k; Add(.12f * k); }
        public static void Finish(Foe f) { finishOn = f; finishFor = .6f; }

        // ---------- the menu: a slow drift through the town ----------
        static float driftT = 99; static Vector3 driftA, driftB, driftLook; static int driftN;
        // Behind the loading page: the pictures the night begins with, from both cameras and all round, so that nothing has to be fetched when it starts.
        public static void Preview(Vector3 start, int i)
        {
            var turn = Quaternion.Euler(i % 2 == 0 ? 54 : 8, i * 45, 0); rig.SetPositionAndRotation(start + Vector3.up * (i % 2 == 0 ? .9f : 1.8f) + turn * new Vector3(0, 0, i % 2 == 0 ? -15 : -2.6f), turn); if (Town.I) Town.I.SeeThrough(start, i % 2 == 0 ? View.Top : View.Shoulder);
        }
        public static void Drift(float real)
        {
            if (Town.I == null || !rig) return; driftT += real; const float length = 15; if (driftT > length) NextDrift();
            float u = driftT / length; var p = Vector3.Lerp(driftA, driftB, u); rig.position = p; rig.rotation = Quaternion.LookRotation(driftLook - p) * Quaternion.Euler(Mathf.Sin(Time.unscaledTime * .31f) * .35f, Mathf.Sin(Time.unscaledTime * .23f) * .5f, 0); cam.fieldOfView = 42;
        }
        static void NextDrift()
        {
            driftT = 0; var t = Town.I; int places = t.caches.Count + 1;
            for (int tries = 0; tries < 24; tries++)
            {
                driftN++; var c = driftN % places == 0 ? t.start : t.caches[driftN % places - 1]; float a = Rng.Range(0f, 360f), up = driftN % 3 == 0 ? 6.5f : 2.1f; driftA = c + Geo.FromYaw(a) * Rng.Range(6f, 9f); driftB = driftA + Geo.FromYaw(a + 90) * 3.2f;
                if (!Geo.Ground(driftA, out var g, 12, 20) || !Geo.Ground(driftB, out var g2, 12, 20)) continue; driftA = g + Vector3.up * up; driftB = g2 + Vector3.up * (up + .3f); driftLook = c + Vector3.up * 1.7f;
                if (Mathf.Abs(g.y - c.y) < 2 && Geo.Clear(driftA, driftB) && Geo.Clear(driftA, driftLook) && Geo.Clear(driftB, driftLook) && !Physics.CheckSphere(driftA, .5f, Layer.Solid)) return;
            }
        }
        public static void ForgetDrift() { driftT = 99; }
    }
}

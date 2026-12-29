using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// What is seen of a car: its parts, its lamps, what blows and age do to it, and how it ends.
namespace ZB.Play
{
    public sealed partial class Car
    {
        // Colours of an old town: nothing bright, all of it a little tired.
        public static readonly Color[] Paints = { new Color(.19f, .034f, .026f), new Color(.045f, .075f, .145f), new Color(.38f, .33f, .23f), new Color(.105f, .145f, .100f), new Color(.42f, .43f, .41f), new Color(.17f, .088f, .040f), new Color(.075f, .080f, .088f) };

        readonly Dictionary<string, Renderer> part = new Dictionary<string, Renderer>(); readonly List<Renderer> shown = new List<Renderer>(); Renderer far; readonly Transform[] wheel = new Transform[4]; readonly Quaternion[] wheelRest = new Quaternion[4]; readonly float[] spin = new float[4];
        Material skin; readonly Dictionary<string, Material> glow = new Dictionary<string, Material>(); Light beam, blue; bool detail = true; float hazard, beacon; public bool lights, hazards;
        static readonly int Glow = Shader.PropertyToID("_EmissiveColor"), Base = Shader.PropertyToID("_BaseColor"); static Texture2D twin;

        void Dress(Color colour)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                part[r.name] = r; if (r.name == "far") { far = r; r.gameObject.SetActive(false); } else shown.Add(r); if (r.name.StartsWith("wheel")) { int i = r.name[5] - '0'; wheel[i] = r.transform; wheelRest[i] = r.transform.localRotation; }
                var ms = r.sharedMaterials; bool any = false; for (int i = 0; i < ms.Length; i++) if (ms[i] && ms[i].name.EndsWith("_paint")) { if (!skin) { skin = new Material(ms[i]); if (kind.id == "saloon" || kind.id == "van") skin.SetColor(Base, colour); } ms[i] = skin; any = true; }
                if (r.name.StartsWith("lamp") || r.name == "beacon") { var m = new Material(ms[0]); glow[r.name] = m; for (int i = 0; i < ms.Length; i++) ms[i] = m; any = true; } if (any) r.sharedMaterials = ms;
            }
        }
        // Far from the eye the whole car is one light mesh.
        public void Detail(bool near)
        {
            if (near == detail || !far) return; detail = near; far.gameObject.SetActive(!near); foreach (var r in shown) if (r && !broken.Contains(r.name)) r.gameObject.SetActive(near);
        }

        void Pose(float dt)
        {
            var q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, roll); var t = transform; t.SetPositionAndRotation(new Vector3(at.x, bodyY, at.z), q);
            for (int i = 0; i < 4; i++)
            {
                if (!wheel[i]) continue; bool front = i < 2; float v = hand && !front ? 0 : speed; spin[i] = Mathf.Repeat(spin[i] + v * dt / info.R * Mathf.Rad2Deg, 360); var p = new Vector3(i % 2 == 0 ? -info.track : info.track, 0, front ? info.zf : info.zr); var w = t.TransformPoint(p); w.y = wheelY[i]; p = t.InverseTransformPoint(w); p.y += info.R;
                p.y = Mathf.Clamp(p.y, info.R - .10f, info.R + .11f); wheel[i].localPosition = p; wheel[i].localRotation = Quaternion.Euler(0, front ? steer * Mathf.Lerp(33, 12, Mathf.Clamp01(Mathf.Abs(speed) / 19)) : 0, 0) * Quaternion.AngleAxis(spin[i], Vector3.right) * wheelRest[i];
            }
            if (part.TryGetValue("helm", out var h) && h) h.transform.localRotation = Quaternion.AngleAxis(0, Vector3.up) * HelmTurn(h.transform); Doors(dt); Lamps_(dt); if (dt > 0) { Spray(dt); Smoke(dt); PaintNow(); }
        }
        Quaternion helmRest; bool helmKnown;
        Quaternion HelmTurn(Transform h) { if (!helmKnown) { helmKnown = true; helmRest = h.localRotation; } return Quaternion.AngleAxis(-steer * 130, new Vector3(0, .42f, -.91f)) * helmRest; }

        // ---------- doors ----------
        float doorWant, doorNow, doorSide = -1;
        public void Door(float side, bool open) { if (side != 0) { if (side != doorSide && part.TryGetValue(doorSide < 0 ? "doorL" : "doorR", out var d)) d.transform.localRotation = Quaternion.identity; doorSide = side; } doorWant = open ? 1 : 0; }
        void Doors(float dt)
        {
            if (doorNow == doorWant && doorNow == 0) return; doorNow = Mathf.MoveTowards(doorNow, doorWant, dt * 4.5f); if (!driven && doorWant > 0 && doorNow == 1) doorWant = .55f; string n = doorSide < 0 ? "doorL" : "doorR"; if (!part.TryGetValue(n, out var d)) return; float a = Mathf.SmoothStep(0, 1, doorNow) * 58 * (doorSide < 0 ? 1 : -1); d.transform.localRotation = Quaternion.Euler(0, a, 0);
        }

        // ---------- lamps ----------
        bool headless; float dieLamp;
        void Lamps_(float dt)
        {
            bool alive = !wrecked && dying < 0 || dying > 0 && Mathf.Repeat(Time.time * 9, 1) < .4f; hazard += dt; bool blink = hazards && Mathf.Repeat(hazard, .9f) < .45f; float weak = headless ? .45f : 1; if (stage >= 2 && Mathf.PerlinNoise(Time.time * 7, 3) < .3f) weak *= .3f;
            Shine("lampH", alive && lights ? new Color(1, .86f, .62f) * 9 * weak : Color.black); Shine("lampT", alive && lights ? new Color(1, .9f, .9f) * 4.5f : Color.black); Shine("lampB", alive && driven && braking | hand ? Color.white * 9 : Color.black); Shine("lampR", alive && driven && speed < -.5f ? Color.white * 4 : Color.black); Shine("lampI", alive && blink ? Color.white * 9 : Color.black);
            bool on = alive && lights && detail; if (on && !beam) Beam(); if (beam) { if (beam.enabled != on) beam.enabled = on; if (on) FxLight.Set(beam, Bright * weak); }
            if (!kind.siren) return; beacon += dt; float turn = beacon * 420; Shine("beacon", alive && (driven || hazards) ? Color.white * (3 + 12 * Mathf.Pow(Mathf.Max(0, Mathf.Sin(turn * Mathf.Deg2Rad)), 6)) : Color.black);
            bool whirl = alive && driven; if (whirl && !blue) { blue = FxLight.Make(transform, LightType.Spot, "beacon light"); blue.color = new Color(.12f, .30f, 1); blue.spotAngle = 74; blue.innerSpotAngle = 20; blue.range = 24; blue.transform.localPosition = new Vector3(0, info.size[2] + .12f, 0); FxLight.Shadows(blue, false, 1); }
            if (blue) { blue.enabled = whirl; if (whirl) { FxLight.Set(blue, 7); blue.transform.localRotation = Quaternion.Euler(11, turn, 0); } }
        }
        readonly Dictionary<string, Color> shines = new Dictionary<string, Color>();
        void Shine(string n, Color c) { if (!glow.TryGetValue(n, out var m) || shines.TryGetValue(n, out var was) && was == c) return; shines[n] = c; m.SetColor(Glow, c); }

        public static float Bright = 620;
        // Both headlamps are one light with two pools in it: half the cost, and only one shadow to draw.
        void Beam()
        {
            beam = FxLight.Make(transform, LightType.Spot, "headlights"); beam.color = new Color(1, .84f, .62f); beam.spotAngle = 60; beam.innerSpotAngle = 50; beam.range = 48; beam.transform.localPosition = new Vector3(0, kind.mass > 1.5f ? .98f : .80f, Half.z - 2.1f); beam.transform.localRotation = Quaternion.Euler(3.2f, 0, 0); FxLight.Pattern(beam, Twin()); FxLight.Shadows(beam, true, .10f); Clip(beam, 2.25f);
        }
        // Shadows begin beyond the bumper: the car must not stand in its own light.
        static void Clip(Light l, float near)
        {
#if !ZB_WEB
            var h = l.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>(); h.shadowNearPlane = near; h.volumetricDimmer = .05f;
#else
            l.shadowNearPlane = near;
#endif
        }
        static Texture2D Twin()
        {
            if (twin) return twin; const int n = 128; twin = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, name = "headlights" }; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1, k = 0; foreach (float s in new[] { -.20f, .23f }) { float a = (u - s) / .34f, b = (v + .02f) / .17f; k += Mathf.Exp(-(a * a + b * b)) * .85f; a = (u - s * 1.7f) / .62f; b = (v + .22f) / .36f; k += Mathf.Exp(-(a * a + b * b)) * .26f; }
                k *= Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.10f, .30f, v - u * .10f)); k *= Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.72f, .98f, Mathf.Sqrt(u * u + v * v))); px[y * n + x] = new Color(k, k, k, k);
            }
            twin.SetPixels(px); twin.Apply(true, false); return twin;
        }

        // ---------- wear ----------
        public int stage; float smokeAt, sprayAt, markAt; float dying = -1; readonly HashSet<string> broken = new HashSet<string>(); public bool Open => broken.Contains("glassL") || broken.Contains("glassF"); public bool Burning => stage >= 3; public float Fuse => dying;
        public void Wear(float n)
        {
            if (wrecked || dying >= 0 || GameDev.god) return; health = Mathf.Max(0, health - n); float k = health / kind.health; int s = health <= 0 ? 4 : k < .22f ? 3 : k < .45f ? 2 : k < .70f ? 1 : 0; if (k < .88f && cracks == 0) Cracked(); if (k < .60f && cracks < 3) Cracked(); if (s <= stage) return; stage = s;
            if (s >= 2) { headless = true; Paint(Mark_.Soot, transform.TransformPoint(Nose + Vector3.up * .05f), Vector3.up, s == 2 ? .45f : .85f); } if (s == 2) Lift_("hood"); if (s == 3) { fire = Fire(Nose, .75f); if (driven) Ev.Note("Engine on fire||Moteur en feu", "It will not last||Elle ne tiendra pas"); }
            if (s == 4) { dying = 3.4f; fire ??= Fire(Nose, .9f); if (driven) Ev.Note("Get out!||Sortez !", "It is going to blow||Elle va exploser"); }
        }
        Vector3 Nose => new Vector3(0, kind.mass > 1.5f ? 1.05f : .80f, Half.z * .74f); object fire; object Fire(Vector3 off, float size) { var t = new GameObject("fire").transform; t.SetParent(transform, false); t.localPosition = off + Vector3.up * .06f; return FxFire.Attach(t, Vector3.zero, size, 999); }
        void Lift_(string n) { if (part.TryGetValue(n, out var r)) r.transform.localRotation = Quaternion.Euler(n == "hood" ? -7 : 0, 0, 1.6f); }

        // Bullets, claws, blasts.
        public void Hurt(in Hit h)
        {
            if (wrecked) return; if (h.type == Dmg.Bullet || h.type == Dmg.Pellet) { if (h.point.y > at.y + .85f) Shatter(-h.dir); else Paint(Mark_.Scrape, h.point, h.dir, .06f); Wear(h.amount * .25f); return; }
            Wear(h.type == Dmg.Blast ? h.amount * 1.6f : h.amount * .8f); if (h.type == Dmg.Blast) { Shatter(h.dir); Shake(h.dir, 9); }
        }
        // What was meant for the driver lands on the car first. Returns the share that reaches the driver.
        public float Shield(in Hit h)
        {
            bool blast = h.type == Dmg.Blast, soak = h.type == Dmg.Fire || h.type == Dmg.Frost; Wear(h.amount * (blast ? 2.6f : h.force > 300 ? 1.5f : 1.1f)); if (soak) return .15f; var p = at + Quaternion.Euler(0, yaw, 0) * Edgewise(-Geo.Flat(h.dir).normalized); p.y = at.y + 1; Shake(h.dir, Mathf.Clamp(h.force / 45, 1.5f, 8)); if (h.force > 300) { velocity += Geo.Flat(h.dir).normalized * Mathf.Min(9, h.force / 52) / Mathf.Sqrt(kind.mass); turning += Rng.Sign * 1.4f / kind.mass; LetGo(true); } Ev.Impact(p, -h.dir, h.dir, Surf.Metal, Dmg.Blunt); Dent(p, h.dir, Mathf.Max(4.4f, h.force / 38)); if (Rng.Chance(.6f)) Paint(Mark_.Blood, p, Vector3.down, Rng.Range(.07f, .14f)); beaten += h.amount; if (cracks < 1) Cracked(-Half.x * .4f); else if (beaten > 16 && Rng.Chance(.4f)) Cracked();
            if (beaten > 55 || blast) { beaten = 0; Shatter(-h.dir); } return (Open ? .24f : .06f) * (kind.mass > 3 ? .5f : 1);
        }
        float beaten;

        // The pane that looks this way (all of them for a blast from below).
        public void Shatter(Vector3 toward)
        {
            var d = Quaternion.Euler(0, -yaw, 0) * Geo.Flat(toward); string n = Mathf.Abs(d.z) > Mathf.Abs(d.x) * 1.1f ? d.z > 0 ? "glassF" : "glassB" : d.x > 0 ? "glassR" : "glassL"; if (!part.TryGetValue(n, out var r) || !broken.Add(n)) return; var b = r.bounds; r.gameObject.SetActive(false);
            for (int i = 0; i < 22; i++) FxBits.Throw(Bit.Glass, new Vector3(Rng.Range(b.min.x, b.max.x), Rng.Range(b.min.y, b.max.y), Rng.Range(b.min.z, b.max.z)), velocity * .8f + toward * Rng.Range(.2f, 2) + Random.insideUnitSphere * 1.6f, Rng.Range(.012f, .045f)); Ev.Broke(b.center, Surf.Glass, 1.2f);
        }

        // Firing forwards goes through the windscreen; at the side the window is simply down.
        public void ShotOut(Vector3 dir) { float a = Vector3.Dot(dir, Heading); if (Mathf.Abs(a) > .62f) { Shatter(dir); return; } string n = Vector3.Dot(dir, transform.right) > 0 ? "glassR" : "glassL"; if (part.TryGetValue(n, out var r) && r.gameObject.activeSelf && !broken.Contains(n)) r.gameObject.SetActive(false); }
        // Where the steering wheel is, turned as it is.
        public bool Wheel(out Vector3 hub, out Quaternion turn) { hub = default; turn = default; if (!part.TryGetValue("helm", out var h) || !h) return false; hub = h.transform.position; turn = transform.rotation * Quaternion.AngleAxis(-steer * 38, new Vector3(0, .42f, -.91f)); return true; }

        // ---------- dents: the sheet itself is pushed in ----------
        class Sheet { public Mesh mesh; public Vector3[] p, p0, n; public Transform t; } readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>(); static readonly string[] soft = { "shell", "hood", "boot", "doorL", "doorR", "bumpF", "bumpB" };
        // A panel's own copy, made the first time it is needed. While the engine starts they are made one a frame, so the first crash costs nothing.
        Sheet Soft(string n, Renderer r)
        {
            if (sheets.TryGetValue(n, out var s)) return s; var mf = r.GetComponent<MeshFilter>(); s = sheets[n] = new Sheet { mesh = Instantiate(mf.sharedMesh), t = r.transform }; s.mesh.MarkDynamic(); s.p = s.mesh.vertices; s.p0 = (Vector3[])s.p.Clone(); s.n = s.mesh.normals; mf.sharedMesh = s.mesh; return s;
        }
        IEnumerator Soften() { foreach (var n in soft) { if (wrecked || !part.TryGetValue(n, out var r) || !r) continue; Soft(n, r); yield return null; } }
        float dentAt;
        void Dent(Vector3 where, Vector3 way, float strength)
        {
            if (strength > 2.2f) Paint(Mark_.Scrape, where, way, Mathf.Lerp(.10f, .55f, strength / 15));
            float deep = Mathf.Clamp(strength * .017f, .02f, .20f), wide = Mathf.Lerp(.45f, .95f, strength / 16); if (strength < 3 || Time.time < dentAt && strength < 9) return; dentAt = Time.time + .10f; var d = Vector3.ClampMagnitude(way, 1);
            foreach (var n in soft)
            {
                if (!part.TryGetValue(n, out var r) || !r.gameObject.activeInHierarchy || r.bounds.SqrDistance(where) > wide * wide) continue;
                var s = Soft(n, r);
                Vector3 c = s.t.InverseTransformPoint(where), w = s.t.InverseTransformDirection(d); float inv = 1 / (wide * wide); bool any = false;
                for (int i = 0; i < s.p.Length; i++)
                {
                    var o = s.p[i] - c; float q = 1 - o.sqrMagnitude * inv; if (q <= 0) continue; var rest = s.p0[i]; float crumple = .65f + .7f * Mathf.PerlinNoise(rest.x * 6.1f + rest.y * 4.3f + 9, rest.z * 5.7f + rest.y * 2.9f + 9); var to = s.p[i] + w * (deep * q * q * crumple);
                    if ((to - rest).sqrMagnitude > .075f) continue; s.p[i] = to; s.n[i] = (s.n[i] - o * (q * deep * 5 * (crumple - .3f)) + w * (Mathf.PerlinNoise(rest.z * 11, rest.x * 11 + rest.y * 9) - .5f) * deep * 4).normalized; any = true;
                }
                if (any) { s.mesh.vertices = s.p; s.mesh.normals = s.n; }
            }
            if (strength > 7) { float side = Vector3.Dot(way, Heading); if (side < -.7f) { headless = true; if (stage < 1 && health < kind.health * .8f) Lift_("hood"); } }
        }

        // ---------- smoke, spray, tyres ----------
        void Smoke(float dt)
        {
            if (stage < 1 || Time.time < smokeAt || wrecked) return; smokeAt = Time.time + (stage == 1 ? .15f : .10f); float dark = stage == 1 ? .42f : stage == 2 ? .14f : .05f; var p = transform.TransformPoint(Nose + new Vector3(Rng.Range(-.4f, .4f), .10f, Rng.Range(-.2f, .3f)));
            FxDust.Emit(Puff.Plume, p, velocity * .30f + Vector3.up * Rng.Range(1.0f, 1.9f), Rng.Range(.9f, 1.5f) * (stage == 1 ? .8f : 1.15f), Rng.Range(1.8f, 3), new Color(dark, dark, dark * 1.02f, stage == 1 ? .34f : .62f), Rng.Range(-30f, 30f)); if (stage >= 3 && Rng.Chance(.3f)) FxDust.Emit(Puff.Ember, p, velocity * .5f + Vector3.up * 2 + Random.insideUnitSphere, .012f, 1, new Color(1, .5f, .15f));
        }
        void Spray(float dt)
        {
            float v = velocity.magnitude; if (v < 4 || Time.time < sprayAt || !detail) return; bool damp = Town.I && Town.I.wet > .25f; sprayAt = Time.time + .045f; bool slides = Mathf.Abs(slip) > 2.2f || hand && v > 5; float k = Mathf.Clamp01(v / 16);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = transform.TransformPoint(new Vector3(s * info.track, .12f, info.zr - .25f)); if (damp) FxDust.Emit(Puff.Mist, p, velocity * .45f + Vector3.up * Rng.Range(.4f, 1.3f) + Random.insideUnitSphere * .5f, Rng.Range(.35f, .8f) * (.5f + k), Rng.Range(.35f, .7f), new Color(.52f, .55f, .60f, .05f + .11f * k));
                if (slides) FxDust.Emit(Puff.Smoke, p, velocity * .2f + Vector3.up * .5f, Rng.Range(.4f, .8f), Rng.Range(.5f, 1.1f), new Color(.5f, .5f, .52f, damp ? .10f : .22f));
            }
        }
        void Scrape(Vector3 way) { if (Time.time < markAt || velocity.sqrMagnitude < 6) return; markAt = Time.time + .05f; var p = at + Quaternion.Euler(0, yaw, 0) * Edgewise(-way) + Vector3.up * Rng.Range(.45f, .8f); Fx.Sparks(p, way - velocity.normalized * .6f, 4); Wear(.12f); Screech(); }

        // ---------- the end ----------
        void Trouble(float dt)
        {
            if (wrecked) return; if (stage == 3 && !driven) { if ((alone += dt) > 1) { alone = 0; Wear(kind.health * .012f); } } if (dying < 0) return; dying -= dt; if (dying > 0) return; Explode();
        }
        float alone;
        void Dark() { Shine("lampH", Color.black); foreach (var n in new List<string>(glow.Keys)) Shine(n, Color.black); if (beam) beam.enabled = false; if (blue) blue.enabled = false; }
        void Explode()
        {
            if (wrecked) return; wrecked = true; dying = -1; Silence(); LetGo(true); if (driven) Hero.I.BlownOut(); velocity = Vector3.zero; speed = turning = 0; Dark(); Layers(false); foreach (var n in new[] { "glassF", "glassB", "glassL", "glassR" }) if (part.TryGetValue(n, out var g) && broken.Add(n)) g.gameObject.SetActive(false);
            var p = at + Vector3.up * .8f; for (int i = 0; i < 4; i++) Dent(at + Quaternion.Euler(0, yaw + i * 90 + 30, 0) * Vector3.forward * 1.1f + Vector3.up * .9f, Quaternion.Euler(0, yaw + i * 90 + 30, 0) * Vector3.forward, 11);
            var coal = Kit.Mat("carcasse"); var black = Kit.Mat("noir_mat"); foreach (var r in shown) { if (!r) continue; var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = r.name.StartsWith("wheel") ? black : coal; r.sharedMaterials = ms; } if (far) { var ms = far.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = coal; far.sharedMaterials = ms; }
            StartCoroutine(Fly("hood", new Vector3(Rng.Range(-1.5f, 1.5f), 9, 2.5f))); StartCoroutine(Fly(Rng.Chance(.5f) ? "doorL" : "doorR", new Vector3(0, 5.5f, -.5f))); for (int i = 0; i < 26; i++) { var o = Random.onUnitSphere; o.y = Mathf.Abs(o.y); FxBits.Throw(i % 3 == 0 ? Bit.Glass : Bit.Metal, p + o * .8f, o * Rng.Range(5f, 13f) + Vector3.up * 3, Rng.Range(.05f, .20f)); } Ev.Blast(p, 5, Dmg.Blast); Ev.Fire(at, 3.2f, 9); if (Town.I) Town.I.Damage(p, 5, new Hit { amount = 170, force = 1400, type = Dmg.Blast, point = p, dir = Vector3.up, normal = Vector3.up, weapon = "", by = this }); Flames.Light(at + Vector3.up * .7f, 1.15f, 75, transform); StartCoroutine(Jump());
        }
        // A panel torn off by the blast: up, over, and down flat on the street with a clang.
        IEnumerator Fly(string n, Vector3 v)
        {
            if (!part.TryGetValue(n, out var r) || !r) yield break; shown.Remove(r); var t = r.transform; t.SetParent(transform.parent, true); v = transform.rotation * v; if (n != "hood") v += transform.right * (n == "doorL" ? -5 : 5); var spin = Random.onUnitSphere * Rng.Range(260f, 520f); var mid = r.GetComponent<MeshFilter>().sharedMesh.bounds.center; float life = 40; bool down = false; loose.Add(t.gameObject);
            while (t && (life -= Time.deltaTime) > 0)
            {
                if (down) { yield return null; continue; } float dt = Time.deltaTime; v += Vector3.down * 9.8f * dt; var c = t.TransformPoint(mid); if (v.y < 0 && Physics.Raycast(c, Vector3.down, out var g, .25f - v.y * dt, Layer.Solid, QueryTriggerInteraction.Ignore)) { down = true; var flat = n == "hood" ? Quaternion.LookRotation(Vector3.ProjectOnPlane(t.forward, g.normal), g.normal) : Quaternion.LookRotation(Vector3.ProjectOnPlane(t.forward, g.normal), g.normal) * Quaternion.Euler(0, 0, n == "doorL" ? 90 : -90); t.rotation = flat; t.position += g.point + g.normal * .06f - t.TransformPoint(mid); Ev.Impact(g.point, g.normal, Vector3.down, Surf.Metal, Dmg.Blunt); Thump(g.point, 6); Fx.Sparks(g.point, g.normal, 10); continue; }
                t.position += v * dt; t.RotateAround(t.TransformPoint(mid), spin, spin.magnitude * dt); yield return null;
            }
            if (t) Destroy(t.gameObject);
        }
        readonly List<GameObject> loose = new List<GameObject>();
        IEnumerator Jump() { float v = 3.6f, y = 0; while (y > 0 || v > 0) { v -= 9.8f * Time.deltaTime; y = Mathf.Max(0, y + v * Time.deltaTime); transform.SetPositionAndRotation(new Vector3(at.x, bodyY + y, at.z), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-y * 11, 0, y * 8)); yield return null; } Thump(at, 12); Ev.Broke(at, Surf.Metal, 2.5f); Ways.Changed(new Bounds(at, Vector3.one * 5)); }
    }
}

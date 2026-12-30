using System;
using System.Collections.Generic;
using UnityEngine;

// One weapon in the hand: shows the parts of its tier and moves bolt, slide, pump, cylinder, drum and magazine.
// The prefabs are made by Editor/Arms/ArmsImport.cs from the Blender files; every part of every tier is inside.
namespace ZB
{
    public class Gun : WeaponModel
    {
        [Serializable] public class Part { public string group, tiers, see; public bool far; public MeshRenderer mesh; }
        public List<Part> parts = new List<Part>();
        public Transform light1, pilot;

        // how each weapon works; metres and seconds
        public enum Load { None, Magazine, Tube, Cylinder, Drum }
        [Serializable] public class Works
        {
            public Load load; public float slide, slideTime = .07f, pump, pumpAt = .16f, pumpTime = .34f, turn; public bool boltAction;
            public Vector3 magOut = new Vector3(0, -.24f, -.03f), magTilt = new Vector3(14, 0, 0);
        }
        public Works works = new Works();

        readonly Dictionary<string, Transform> joint = new Dictionary<string, Transform>();
        readonly Dictionary<string, Vector3> rest = new Dictionary<string, Vector3>();
        readonly List<Renderer> hot = new List<Renderer>();
        static MaterialPropertyBlock block;
        static readonly int Emissive = Shader.PropertyToID("_EmissiveColor");
        float fired = 99, turned, turnFrom, heat = -1, reload = -1;
        float caseAt = -1, barrel, wisp; bool dropped; FxLines.Trail trail; Vector3 was, carried;

        public WeaponLight Torch { get; private set; }

        void Awake() { Collect(); }

        void Collect()
        {
            if (joint.Count > 0) return;
            foreach (Transform t in transform) if (t.name.StartsWith("j_")) { string n = t.name.Substring(2); joint[n] = t; rest[n] = t.localPosition; }
            // the cylinder carries its rounds, so both turn and swing together
            if (joint.TryGetValue("round", out var r) && (joint.TryGetValue("cyl", out var c) || joint.TryGetValue("drum", out c))) { r.SetParent(c, true); rest["round"] = r.localPosition; }
            if (joint.TryGetValue("mag", out var m)) magazine = m;      // the moving part itself, so a hand can follow it
        }

        /// Keeps the parts of one tier, drops the rest.
        public void Dress(int t)
        {
            Collect(); tier = Mathf.Clamp(t, 0, 3); char k = (char)('0' + tier);
            var near = new List<Renderer>(); var far = new List<Renderer>();
            foreach (var p in parts)
            {
                if (p.tiers.IndexOf(k) < 0) { if (p.mesh) Destroy(p.mesh.gameObject); continue; }
                (p.far ? far : near).Add(p.mesh); if (p.group == "heat") hot.Add(p.mesh);
            }
            var lod = GetComponent<LODGroup>(); if (!lod) lod = gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.11f, near.ToArray()), new LOD(.004f, far.ToArray()) }); lod.RecalculateBounds();
            if (light1 && !Torch) Torch = light1.gameObject.AddComponent<WeaponLight>();
            if (melee && tipA && tipB) trail = FxLines.Follow(tipA, tipB);
            Heat(0); Pose(); was = transform.position;
        }

        public override void Fire()
        {
            if (works.turn != 0) { turnFrom = turned; turned += works.turn; }
            fired = 0; barrel = Mathf.Min(1, barrel + Smokes(id));
            caseAt = id == "carbine" || id == "smg" ? 0 : id == "shotgun" ? works.pumpAt + works.pumpTime * .38f : id == "marksman" ? .33f : -1;
        }
        static float Smokes(string id) { return id == "smg" ? .035f : id == "carbine" ? .06f : id == "launcher" ? .5f : id == "flame" || id == "arc" ? 0 : .3f; }

        /// 0..1 through a reload, called every frame; anything negative or past 1 ends it.
        public override void Reload(float t)
        {
            float before = reload; reload = t < 0 || t >= 1 ? -1 : t; if (reload < 0) { dropped = false; return; }
            if (dropped || before < 0) return;
            if (works.load == Load.Magazine && t > .22f) { dropped = true; Drop(); }
            if ((works.load == Load.Cylinder || works.load == Load.Drum) && t > .27f) { dropped = true; for (int i = 0; i < (works.load == Load.Drum ? 4 : 6); i++) FxBits.Eject(id, eject, carried); }
        }

        // the empty magazine falls and stays a while
        void Drop()
        {
            if (!joint.TryGetValue("mag", out var m) || !m.gameObject.activeInHierarchy) return;
            var g = Instantiate(m.gameObject, m.position, m.rotation); g.name = "magazine"; g.layer = Layer.Debris; var b = new Bounds(); bool any = false;
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { if (r.name.EndsWith("~")) { Destroy(r.gameObject); continue; } r.gameObject.layer = Layer.Debris; var q = r.localBounds; q.center = r.transform.localPosition + q.center; if (any) b.Encapsulate(q); else { b = q; any = true; } }
            var c = g.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size; var body = g.AddComponent<Rigidbody>(); body.mass = .5f; body.linearVelocity = carried + transform.TransformVector(works.magOut).normalized * 1.2f; body.angularVelocity = UnityEngine.Random.insideUnitSphere * 5; Destroy(g, 14);
        }

        public override void Heat(float t)
        {
            if (Mathf.Abs(t - heat) < .01f) return; heat = t;
            // steel starts to show dull red at about half of the scale and never gets past orange
            float g = Mathf.Clamp01((t - .35f) / .65f); var c = new Color(1f, .16f + .20f * g, .02f + .03f * g) * (g * g * 1.6f);
            block ??= new MaterialPropertyBlock(); block.Clear(); block.SetColor(Emissive, c);
            foreach (var r in hot) if (r) r.SetPropertyBlock(block);
        }

        void LateUpdate()
        { using var part_ = GameDev.Within("gun late");
            float dt = Time.deltaTime; if (dt <= 0) return;
            if (trail != null) { trail.on = Fx.Swinging(id); return; }
            carried = Vector3.Lerp(carried, (transform.position - was) / dt, .3f); was = transform.position;
            fired += dt; if (reload >= 0 || fired < 1.4f) Pose();
            if (caseAt >= 0 && fired >= caseAt) { caseAt = -1; FxBits.Eject(id, eject, carried); }
            Wisps(dt);
        }

        // a hot barrel goes on smoking after the last shot
        void Wisps(float dt)
        {
            barrel = Mathf.Max(0, barrel - dt * .28f); if (barrel < .12f || fired < .10f || !muzzle) return; wisp += dt * 16; if (wisp < 1) return; wisp = 0;
            FxDust.Emit(Puff.Smoke, muzzle.position, Vector3.up * UnityEngine.Random.Range(.25f, .5f) + carried * .2f, UnityEngine.Random.Range(.10f, .18f), UnityEngine.Random.Range(.9f, 1.7f), new Color(.6f, .6f, .6f, .16f * barrel));
        }

        // ---------- moving parts ----------
        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        static float Span(float t, float a, float b) { return Ease((t - a) / (b - a)); }
        static float There(float t, float a, float b, float c, float d) { return Span(t, a, b) * (1 - Span(t, c, d)); }   // out and back

        void Move(string n, Vector3 by, Quaternion turn)
        {
            if (!joint.TryGetValue(n, out var j)) return;
            j.localPosition = rest[n] + by; j.localRotation = turn;
        }

        void Pose()
        {
            float f = fired, r = reload; var none = Quaternion.identity;
            Move("trigger", Vector3.zero, Quaternion.Euler(-16 * (1 - Span(f, .05f, .16f)) * (f < .16f ? 1 : 0), 0, 0));
            float rack = r >= 0 && works.load == Load.Magazine ? There(r, .80f, .87f, .89f, .94f) : 0;
            float blow = f < works.slideTime ? Mathf.Sin(f / works.slideTime * Mathf.PI) : 0;
            Move("bolt", new Vector3(0, 0, -works.slide * Mathf.Max(blow, rack)), none);
            Pump(f, r); BoltAction(f, r); Hammer(f); Magazine(r); Cylinder(f, r); Tube(r);
        }

        void Pump(float f, float r)
        {
            if (works.pump == 0) return;
            float k = There(f, works.pumpAt, works.pumpAt + works.pumpTime * .42f, works.pumpAt + works.pumpTime * .5f, works.pumpAt + works.pumpTime);
            if (r >= 0) k = Mathf.Max(k, There(r, .86f, .91f, .92f, .97f));
            Move("pump", new Vector3(0, 0, -works.pump * k), Quaternion.identity); Move("bolt", new Vector3(0, 0, -works.pump * .85f * k), Quaternion.identity);
        }

        void BoltAction(float f, float r)
        {
            if (!works.boltAction) return;
            float lift = There(f, .14f, .24f, .52f, .62f), pull = There(f, .24f, .36f, .40f, .52f);
            if (r >= 0) { lift = Mathf.Max(lift, There(r, .04f, .10f, .90f, .96f)); pull = Mathf.Max(pull, There(r, .10f, .16f, .82f, .90f)); }
            Move("handle", new Vector3(0, 0, -.085f * pull), Quaternion.Euler(0, 0, 62 * lift));
        }

        void Hammer(float f) { Move("hammer", Vector3.zero, Quaternion.Euler(f < .04f ? 0 : -38 * There(f, .06f, .16f, .9f, 1.1f), 0, 0)); }

        void Magazine(float r)
        {
            if (works.load != Load.Magazine || !joint.TryGetValue("mag", out var m)) return;
            float o = r < 0 ? 0 : There(r, .08f, .26f, .50f, .70f); if (r > .5f) o = Mathf.Max(o, 0);
            // the last centimetres seat with a push
            float seat = r > .66f && r < .74f ? -.004f * Mathf.Sin((r - .66f) / .08f * Mathf.PI) : 0;
            Move("mag", works.magOut * o + works.magOut.normalized * seat, Quaternion.Euler(works.magTilt * o));
            m.gameObject.SetActive(!(r > .27f && r < .44f));
        }

        void Cylinder(float f, float r)
        {
            if (works.load != Load.Cylinder && works.load != Load.Drum) return;
            string n = works.load == Load.Cylinder ? "cyl" : "drum"; if (!joint.TryGetValue(n, out var c)) return;
            float a = Mathf.Lerp(turnFrom, turned, Span(f, .02f, works.load == Load.Drum ? .30f : .14f));
            float open = r < 0 ? 0 : There(r, .06f, .18f, .80f, .92f), spin = r > .80f ? 720 * (1 - Mathf.Pow(1 - Mathf.Clamp01((r - .80f) / .2f), 3)) : 0;
            // swings out to the left about a pin low on the frame
            var pin = works.load == Load.Cylinder ? new Vector3(-.006f, -.026f, 0) : new Vector3(-.035f, -.050f, 0); float deg = (works.load == Load.Cylinder ? 82 : 58) * open;
            var swing = Quaternion.Euler(0, 0, deg); Move(n, pin + swing * -pin, swing * Quaternion.Euler(0, 0, -a - spin));
            if (!joint.TryGetValue("round", out var q)) return;
            float outk = r < 0 ? 0 : r < .45f ? Span(r, .22f, .30f) : 1 - Span(r, .52f, .70f); q.localPosition = rest["round"] + new Vector3(0, 0, -.075f * outk * (works.load == Load.Drum ? 1.9f : 1));
            q.gameObject.SetActive(!(r > .30f && r < .52f));
        }

        // the shotgun takes shells one at a time from below
        void Tube(float r)
        {
            if (!joint.TryGetValue("shell", out var s)) return;
            bool on = r >= .06f && r < .84f; if (s.gameObject.activeSelf != on) s.gameObject.SetActive(on); if (!on) return;
            float k = (r - .06f) / .78f * 6 % 1; Move("shell", Vector3.Lerp(new Vector3(-.03f, -.085f, -.07f), new Vector3(0, -.012f, -.01f), Ease(k * 1.5f)) + new Vector3(0, .004f, .075f) * Span(k, .66f, .95f), Quaternion.Euler(-22 * (1 - Ease(k * 1.5f)), 0, 0));
        }
    }

    // The small torch fixed to a gun. On by default; the game may switch every one of them with Wanted.
    public class WeaponLight : MonoBehaviour
    {
        public static bool Wanted = true;
        public static float Power = 1;      // 1 suits a night street
        public Light beam; bool on = true; float level, room = 12;
        public bool On { get => on; set => on = value; }

        void Start()
        {
            beam = FxLight.Make(transform, LightType.Spot, "beam"); beam.color = new Color(1f, .93f, .82f); beam.range = 24; beam.spotAngle = 58; beam.innerSpotAngle = 58;
            FxLight.Shadows(beam, true, 1.1f); FxLight.Pattern(beam, Lens());
        }
        // a cheap reflector: hot in the middle, a soft skirt, one faint ring, nothing even about it
        static Texture2D lens;
        static Texture2D Lens()
        {
            if (lens) return lens; const int N = 256; lens = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp }; var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = (x + .5f) / N * 2 - 1, v = (y + .5f) / N * 2 - 1, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u); float dirt = .90f + .20f * Mathf.PerlinNoise(u * 5 + 9, v * 5 + 3);
                float k = .92f * Mathf.Exp(-r * r * 34) + .19f * Mathf.Exp(-r * r * 5.5f) +   .013f * Mathf.Exp(-Mathf.Pow((r - .62f - .012f * Mathf.Sin(a * 3)) / .045f, 2)) + .022f; k *= dirt * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.70f, .98f, r)); byte b = (byte)(Mathf.Clamp01(k) * 255); p[y * N + x] = new Color32(b, b, b, b);
            }
            lens.SetPixels32(p); lens.Apply(true, false); return lens;
        }
        void LateUpdate()
        { using var part_ = GameDev.Within("gun late");
            level = Mathf.MoveTowards(level, on && Wanted ? 1 : 0, Time.deltaTime * 14); bool lit = level > .01f; if (beam.enabled != lit) beam.enabled = lit;
            if (!lit) return; float d = Physics.Raycast(beam.transform.position, beam.transform.forward, out var h, 12, Layer.Solid, QueryTriggerInteraction.Ignore) ? h.distance : 12; room = Mathf.Lerp(room, d, 1 - Mathf.Exp(-14 * Time.deltaTime));
            // Right against a wall or the tiles the beam opens and dims, as the eye would make of it: no burnt disc.
            float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.6f, 7, room)); beam.spotAngle = beam.innerSpotAngle = Mathf.Lerp(104, 58, k); FxLight.Set(beam, Mathf.Lerp(20, 150, k) * level * Power);
        }
    }
}

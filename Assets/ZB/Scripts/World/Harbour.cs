using System;
using System.Collections.Generic;
using UnityEngine;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB
{
    // What Tools/world/plan_port.py adds to a plan when the town lies on the water.
    [Serializable] public class PlanPort { public float water; public float[][][] barrier; public float[] hall, lighthouse, crane, boss; public object[][] lights; }

    // The sea at Port des Cendres: nobody walks into it, everything that falls in splashes and sinks. Also the lighthouse, the boats' slow roll,
    // the cold hour before dawn, and the market roof that opens when the hero is under it.
    public class Harbour : MonoBehaviour
    {
        public static Harbour I; public PlanPort plan; SaintRoch town; public Vector3 bossGate; const int Rail = 4;   // the built-in "Water" layer: bodies that walk stop at it, bullets, limbs and grenades do not
        Light beam, back; Transform turning; float fade, lastSplash; readonly List<(Transform t, Vector3 p, Quaternion q, float seed, float roll)> boats = new(); readonly Dictionary<Rigidbody, (float, float)> sunk = new();
        static readonly int Hall = Shader.PropertyToID("_ZBHall"), HallK = Shader.PropertyToID("_ZBHallK");
        public static bool Sea(Vector3 p) => I && I.town.SeaAt(p);

        public static Harbour Begin(SaintRoch town, PlanPort p) { I = new GameObject("harbour").AddComponent<Harbour>(); I.transform.SetParent(town.transform, false); I.town = town; I.plan = p; Shader.SetGlobalVector(Hall, new Vector4(p.hall[0], p.hall[1], p.hall[2], p.hall[3])); Mood(true); I.Edges(); Ev.Impact += I.Struck; Ev.Blast += I.Blown; return I; }
        void OnDestroy() { Ev.Impact -= Struck; Ev.Blast -= Blown; Shader.SetGlobalVector(HallK, Vector4.zero); if (I == this) I = null; }

        // ---------------------------------------------------------------- the edge of the quay and the water
        void Edges()
        {
            foreach (var l in plan.barrier) for (int i = 0; i + 1 < l.Length; i++)
            {
                Vector3 a = new(l[i][0], 0, l[i][1]), b = new(l[i + 1][0], 0, l[i + 1][1]); float L = (b - a).magnitude; if (L < .02f) continue; var g = new GameObject("quay edge") { layer = Rail }; g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation((a + b) / 2, Quaternion.LookRotation(Vector3.Cross((b - a) / L, Vector3.up)));
                var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(L + .1f, 8, .12f); c.excludeLayers = (1 << Layer.Debris) | (1 << Layer.Limb);
            }
            // The surface answers bullets and thrown things, but carries nobody. Under it a bed, so that what sinks comes to rest.
            void Slab(string name, float top, LayerMask through) { var g = new GameObject(name) { layer = Layer.Ground }; g.transform.SetParent(transform, false); g.transform.position = new Vector3(0, top - .25f, 0); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(420, .5f, 420); c.excludeLayers = through; }
            Slab("water", plan.water, ~0); Slab("sea bed", plan.water - 5, 0); var w = gameObject.AddComponent<BoxCollider>(); w.isTrigger = true; w.center = new Vector3(0, plan.water - 2.6f, 0); w.size = new Vector3(420, 5, 420); gameObject.layer = 2;
        }
        void OnTriggerEnter(Collider c)
        {
            var r = c.attachedRigidbody; if (!r || r.isKinematic || sunk.ContainsKey(r)) return; sunk[r] = (r.linearDamping, r.angularDamping); float v = -r.linearVelocity.y; r.linearDamping = 3.4f; r.angularDamping = 2.5f; if (v > 1.2f && Time.time - lastSplash > .06f) { lastSplash = Time.time; Splash(r.worldCenterOfMass, r.linearVelocity, r.mass > 12 ? 3 : 1); }
        }
        void OnTriggerExit(Collider c) { var r = c.attachedRigidbody; if (r && sunk.TryGetValue(r, out var d)) { r.linearDamping = d.Item1; r.angularDamping = d.Item2; sunk.Remove(r); } }
        void Splash(Vector3 p, Vector3 v, int n) { p.y = plan.water + .02f; for (int i = 0; i < n; i++) { var o = UnityEngine.Random.insideUnitCircle * .16f * n; Ev.Impact(p + new Vector3(o.x, 0, o.y), Vector3.up, v, Surf.Water, Dmg.Blunt); } }
        // A grenade rings like metal wherever it lands; here it has to splash.
        // Something thrown went in. (Splash raises Ev.Impact on water itself: never answer that one here.)
        public static void Sank(Vector3 p, Vector3 v) { if (I) I.Splash(p, v, 3); }
        void Struck(Vector3 p, Vector3 n, Vector3 d, Surf s, Dmg t) { if (s == Surf.Metal && t == Dmg.Blunt && p.y < plan.water + .2f && town.SeaAt(p)) Splash(p, d, 2); }
        void Blown(Vector3 p, float r, Dmg t) { if (p.y > plan.water + 2.2f || !town.SeaAt(p)) return; for (int i = 0; i < 5; i++) { var o = UnityEngine.Random.insideUnitCircle * r * .5f; Splash(p + new Vector3(o.x, 0, o.y), Vector3.down * 6, 2); } }

        // ---------------------------------------------------------------- once everything stands
        static readonly HashSet<string> Afloat = new() { "chalutier", "canot0", "canot1", "vedette", "chaland", "ocean_buoy", "lateral_sea_marker" };
        // The roof over the fish market was only to be seen: one can stand on it now. The infected find no path up there by themselves.
        void Cover()
        {
            var h = plan.hall; foreach (var m in town.GetComponentsInChildren<MeshFilter>())
            {
                if (m.gameObject.layer != Layer.Prop || !m.sharedMesh || !m.name.StartsWith("bac_acier") || m.GetComponent<Collider>()) continue; var b = m.sharedMesh.bounds; if (b.center.x < h[0] || b.center.x > h[2] || b.center.z < h[1] || b.center.z > h[3] || b.min.y < h[4]) continue;
                var c = new GameObject("hall roof") { layer = Layer.Prop }; c.transform.SetParent(m.transform, false); c.AddComponent<MeshCollider>().sharedMesh = m.sharedMesh; c.AddComponent<Standing>().surf = Surf.Metal;
            }
        }
        public void Settle()
        {
            Cover();
            var b = plan.boss; bossGate = new Vector3(b[0], 0, b[1]); bossGate.y = town.Height(bossGate); if (Ways.Near(bossGate, 3, out var on, true)) bossGate = on;
            foreach (var l in plan.lights) { var at = new Vector3(Convert.ToSingle(l[1]), Convert.ToSingle(l[2]), Convert.ToSingle(l[3])); if ((string)l[0] == "point") { Lamps.Point(at, new Color(Convert.ToSingle(l[4]), Convert.ToSingle(l[5]), Convert.ToSingle(l[6])), Convert.ToSingle(l[7]), Convert.ToSingle(l[8]), true); continue; } if ((string)l[0] == "feu") { Flames.Light(at, Convert.ToSingle(l[4]), 1e9f, transform); continue; } var n = Lamps.Spot(at, Quaternion.Euler(90, 0, 0), new Color(.86f, 1, .95f), 900, 13, 156, true, (string)l[4] == "tired" ? Lamps.Mood.Tired : Lamps.Mood.Steady);
#if !ZB_WEB
                if (n) n.shapeRadius = .7f;
#endif
            }
            var k = plan.crane; Lamps.Spot(new Vector3(k[0], k[1], k[2]), Quaternion.Euler(74, 160, 0), new Color(1, .86f, .66f), 9000, 34, 76);
            foreach (var t in Thing.All) if (Afloat.Contains(t.name) && t.transform.position.y < plan.water + .6f) boats.Add((t.transform, t.transform.position, t.transform.rotation, UnityEngine.Random.value * 9, t.name == "chalutier" ? .5f : t.name.EndsWith("buoy") || t.name.EndsWith("marker") ? 6 : 1.6f));
            Lighthouse(); Mist();
        }

        // ---------------------------------------------------------------- the lighthouse: a slow double beam through the haze
        void Lighthouse()
        {
            var p = plan.lighthouse; turning = new GameObject("lantern").transform; turning.SetParent(transform, false); turning.position = new Vector3(p[0], p[1], p[2]); beam = Ray(0); back = Ray(180); var sh = Resources.Load<Shader>("Sh/TownBeam"); if (!sh) return; var m = Cone();
            for (int i = 0; i < 2; i++) { var g = new GameObject("beam"); g.transform.SetParent(turning, false); g.transform.localRotation = Quaternion.Euler(1.2f, i * 180, 0); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(sh); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; }
        }
        Light Ray(float yaw)
        {
            var g = new GameObject("lantern light"); g.transform.SetParent(turning, false); g.transform.localRotation = Quaternion.Euler(5.5f, yaw, 0); var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.color = new Color(.92f, .97f, 1); l.range = 170; l.spotAngle = 11; l.innerSpotAngle = 3; l.shadows = LightShadows.None;
#if !ZB_WEB
            var d = g.AddComponent<HDAdditionalLightData>(); l.lightUnit = UnityEngine.Rendering.LightUnit.Candela; l.shapeRadius = .3f; d.volumetricDimmer = .5f; d.fadeDistance = 400; d.volumetricFadeDistance = 400; d.affectsVolumetric = true;
#endif
            l.intensity = 15000; return l;
        }
        // An open cone along +z. uv.x runs round it, uv.y from the lamp outwards.
        static Mesh Cone()
        {
            const int N = 20, K = 12; const float Long = 150, Near = .5f, Far = 9; var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k <= K; k++) { float s = k / (float)K; s *= s; float r = Mathf.Lerp(Near, Far, s); for (int i = 0; i <= N; i++) { float a = i * Mathf.PI * 2 / N; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, s * Long)); n.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -(Far - Near) / Long)); u.Add(new Vector2(i / (float)N, s)); } }
            for (int k = 0; k < K; k++) for (int i = 0; i < N; i++) { int a = k * (N + 1) + i, b = a + N + 1; t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
            var m = new Mesh { name = "beam" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        // Low fog that lies on the water and creeps over the quay.
        void Mist()
        {
#if !ZB_WEB
            void Bank(Vector3 at, Vector3 size, float path, float soft) { var g = new GameObject("mist"); g.transform.SetParent(transform, false); g.transform.position = at; var f = g.AddComponent<LocalVolumetricFog>(); var q = f.parameters; q.albedo = new Color(.78f, .88f, 1); q.meanFreePath = path; q.size = size; q.blendingMode = LocalVolumetricFogBlendingMode.Additive; q.positiveFade = new Vector3(soft, .75f, soft); q.negativeFade = new Vector3(soft, .02f, soft); q.distanceFadeStart = 90; q.distanceFadeEnd = 140; f.parameters = q; }
            Bank(new Vector3(10, plan.water + 1.7f, 98), new Vector3(290, 3.4f, 84), 30, .1f); Bank(new Vector3(-12, plan.water + 1.3f, 36), new Vector3(42, 2.8f, 70), 42, .2f);
#endif
        }

        // ---------------------------------------------------------------- the hour before dawn. Every number goes back when another town is built
        static float[] home;
        public static void Mood(bool port)
        {
            home ??= new[] { Climate.EV, Climate.Moon, Climate.SkyNits, Climate.Ambient, Climate.FogLength }; Climate.EV = port ? .55f : home[0]; Climate.Moon = port ? 6 : home[1]; Climate.SkyNits = port ? 1.15f : home[2]; Climate.Ambient = port ? 2.7f : home[3]; Climate.FogLength = port ? 46 : home[4]; Shader.SetGlobalFloat("_ZBPort", port ? 1 : 0); Shader.SetGlobalFloat("_ZBGarden", 0); Climate.TopLift = port ? 1.45f : 1.05f;
#if !ZB_WEB
            Climate.I.Air(port ? "World/sky_port" : "World/sky_night", port ? 262 : 200, port ? new Color(.66f, .84f, 1f) : new Color(.80f, .87f, 1f), port ? new Color(.52f, .74f, 1f) : new Color(.70f, .82f, 1f));
#endif
        }

        void Update()
        { using var part_ = GameDev.Within("harbour");
            float t = Time.time; if (turning) turning.rotation = Quaternion.Euler(0, t * 17, 0);
#if !ZB_WEB
            foreach (var b in boats) if (b.t) b.t.SetPositionAndRotation(b.p + Vector3.up * (.035f * b.roll * Mathf.Min(1, .5f + b.roll * .1f) * Mathf.Sin(t * .7f + b.seed)), Quaternion.Euler(b.roll * .4f * Mathf.Sin(t * .53f + b.seed), 0, b.roll * Mathf.Sin(t * .61f + b.seed * 2)) * b.q);
#endif
        }

        public static bool Roofed(Vector3 p) { if (!I) return Garden.Roofed(p); var h = I.plan.hall; return p.x > h[0] - .4f && p.z > h[1] - .4f && p.x < h[2] + .4f && p.z < h[3] + .4f; }
        // Under the market roof seen from above: the roof and the tops of the walls thin away.
        public void Look(Vector3 hero, bool top) { var h = plan.hall; bool under = top && hero.x > h[0] - .4f && hero.z > h[1] - .4f && hero.x < h[2] + .4f && hero.z < h[3] + .4f; fade = Mathf.MoveTowards(fade, under ? 1 : 0, Time.deltaTime * 3.5f); Shader.SetGlobalVector(HallK, new Vector4(h[4], top ? fade : 0, 0, 0)); }
    }

    // A wall, shed or pipe that stands for good: it takes marks, never falls, and tells bullets what it is made of.
    public class Standing : MonoBehaviour, IHurt
    {
        public Surf surf; public Surf Surface => surf; public bool Alive => true; public void Hurt(in Hit h) { }
        public static Surf Of(string mat) => mat.StartsWith("br") || mat.StartsWith("be") || mat.StartsWith("pi") || mat.StartsWith("qu") || mat.StartsWith("ca") || mat.StartsWith("ard") ? Surf.Stone : mat.StartsWith("ve") || mat.StartsWith("vi") ? Surf.Glass : mat.StartsWith("po") && mat != "poutre" && mat != "porte_bleue" ? Surf.Wood : Surf.Metal;
    }
}

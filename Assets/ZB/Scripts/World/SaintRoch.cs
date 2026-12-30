using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB
{
    // The town of Saint-Roch. Reads the plan that Tools/world/plan.py made, puts up the houses, dresses the streets, lights them,
    // and answers the questions of the other systems.
    public class SaintRoch : Town
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Plug() => Make.Town = () => new GameObject("town").AddComponent<SaintRoch>();

        public static SaintRoch S; public Plan plan; public readonly List<House> houses = new(); public readonly List<Vector3> wideGates = new(); public Climate climate; public bool Ready { get; private set; } public float loadSeconds; public string clock = "";
        float[] heights; byte[] surfaces; int cells; const float Cell = .25f; float half; int fallen; float t0;
        static readonly HashSet<string> Flat = new() { "asphalt", "trottoir", "dalle", "place", "paves", "ruelle", "granit", "herbe", "terre", "gravier", "beton_sol", "peinture" }; string dir;

        public override IEnumerator Build(string townId, int seed)
        {
            I = S = this; id = townId; t0 = Time.realtimeSinceStartup; Run.loading = 0; UnityEngine.Random.InitState(seed); dir = Kit.Folder + townId + "/";
            var read = Task.Run(() => (JsonConvert.DeserializeObject<Plan>(File.ReadAllText(dir + "plan.json")), File.ReadAllBytes(dir + "height.raw"), File.ReadAllBytes(dir + "surface.raw"), File.ReadAllBytes(dir + "ground.bin")));
            while (!read.IsCompleted) yield return null; plan = read.Result.Item1; surfaces = read.Result.Item3; heights = new float[read.Result.Item2.Length / 4]; Buffer.BlockCopy(read.Result.Item2, 0, heights, 0, read.Result.Item2.Length); cells = Mathf.RoundToInt(Mathf.Sqrt(heights.Length)); half = plan.size; bounds = new Bounds(new Vector3(0, 8, 0), new Vector3(224, 40, 224)); Mark("read");
            Shared(); Wounds.Begin(half, -2.5f); Kit.Load(townId); Mark("kit"); Run.loading = .1f; yield return null;
#if !ZB_WEB
            Warmth.Begin(townId);      // prepared by other threads while the town goes up
#endif
            Lamps.Begin(transform); Flames.Begin(transform); Rubble.Begin(transform); climate = Climate.Begin(transform); climate.Weather("clear", true); Harbour.Mood(false); if (plan.port != null) Harbour.Begin(this, plan.port); if (plan.garden != null) Garden.Begin(this, plan.garden); if (Own) yield return Ground(File.ReadAllBytes(dir + "solid.bin"), true); yield return Ground(read.Result.Item4); Mark("ground"); Run.loading = .3f;
            int n = 0; foreach (var b in plan.buildings) { houses.Add(House.Make(b, transform, HouseGround)); if (++n % 14 == 0) { Run.loading = .3f + .35f * n / plan.buildings.Length; yield return null; } } Mark("houses");
            Walls(); if (Garden.I) Garden.I.Glaze(); Dress(); Mark("dress"); yield return null; foreach (var h in houses) { if (h.plan.ruin) StartCoroutine(h.Fall(true)); Terrace(h); Neon(h); } Run.loading = .8f; yield return null;
            Physics.SyncTransforms(); yield return Ways.Begin(transform, new Bounds(new Vector3(0, 1.5f, 0), new Vector3(232, 9, 232))).Rebuild(); Mark("ways"); Points(); Probes(); if (Harbour.I) Harbour.I.Settle(); if (Garden.I) Garden.I.Settle(); Hour(climate.hour);
#if !ZB_WEB
            yield return Warmth.Wait(); Mark("warmth");
#endif
            Run.loading = 1; loadSeconds = Time.realtimeSinceStartup - t0; Ready = true; Debug.Log($"TOWN ready in {loadSeconds:0.0}s:{clock}, {houses.Count} houses, {Thing.All.Count} things");
        }
        bool Own => plan.port != null || plan.garden != null;      // brings its own solid walls and ground map as files
        void Mark(string s) => clock += $" {s} {Time.realtimeSinceStartup - t0:0.0}";

        // pictures every surface shares
        void Shared()
        {
            var h = new Texture2D(cells, cells, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Clamp, name = "height" }; h.SetPixelData(heights, 0); h.Apply(false, true); Shader.SetGlobalTexture("_ZBHeight", h); Shader.SetGlobalTexture("_ZBCtl", !Own ? Resources.Load<Texture2D>("World/ground_ctl") : Picture(File.ReadAllBytes(dir + "ctl.png")));
            void Pair(string mat, string a, string b) { var m = Kit.Mat(mat); Shader.SetGlobalTexture(a, m.GetTexture("_Alb")); Shader.SetGlobalTexture(b, m.GetTexture("_Nor")); } Pair("coeur", "_ZBCoreD", "_ZBCoreN"); Pair("gravats", "_ZBRubD", "_ZBRubN"); Pair("feuilles_mortes", "_ZBLeafD", "_ZBLeafN");
        }

        // A district that is fetched on demand brings its own ground map as a file.
        static Texture2D Picture(byte[] png)
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, true, true) { name = "ground map" }; t.LoadImage(png); t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 8;
#if !ZB_WEB
            t.Compress(true);
#endif
            t.Apply(false, true); return t;
        }

        // solid: walls and sheds instead of streets. A material with ~ behind its name is only to be seen, not to be touched.
        IEnumerator Ground(byte[] bytes, bool solid = false)
        {
            var r = new Kit.Reader(bytes); int n = r.Int(); var root = new GameObject(solid ? "solid" : "ground").transform; root.SetParent(transform, false); var made = new List<(GameObject, Mesh)>();
            for (int i = 0; i < n; i++)
            {
                r.Int(); r.Int(); string mat = r.Text(); bool air = mat[^1] == '~'; if (air) mat = mat[..^1]; var m = r.Mesh(mat); m.RecalculateTangents(); m.RecalculateBounds(); var g = new GameObject(mat) { layer = solid ? Layer.Prop : Layer.Ground }; g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Kit.Mat(mat); mr.shadowCastingMode = solid && !air ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off; if (solid) { mr.staticShadowCaster = true; g.AddComponent<Standing>().surf = Standing.Of(mat); } mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera; if (!air && mat is not ("peinture" or "peinture_port" or "eau_port" or "rail")) made.Add((g, m)); if (i % 60 == 0) yield return null;
            }
            yield return Bake(made);
        }

        // Cooks the ground's collision shapes on all cores.
        struct Cook : Unity.Jobs.IJobParallelFor { public Unity.Collections.NativeArray<EntityId> id; public void Execute(int i) => Physics.BakeMesh(id[i], false, Options); }
        const MeshColliderCookingOptions Options = MeshColliderCookingOptions.UseFastMidphase | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices;
        static IEnumerator Bake(List<(GameObject g, Mesh m)> list)
        {
            var id = new Unity.Collections.NativeArray<EntityId>(list.Count, Unity.Collections.Allocator.Persistent); for (int i = 0; i < list.Count; i++) id[i] = list[i].m.GetEntityId();
            var h = Unity.Jobs.IJobParallelForExtensions.Schedule(new Cook { id = id }, list.Count, 4); while (!h.IsCompleted) yield return null; h.Complete(); id.Dispose();
            foreach (var (g, m) in list) { var c = g.AddComponent<MeshCollider>(); c.cookingOptions = Options; c.sharedMesh = m; } yield return null;
        }

        // garden walls and yard walls close what the houses leave open; behind the street ends stands a wall nobody sees
        void Walls()
        {
            var w = new Weld(); var root = new GameObject("walls").transform; root.SetParent(transform, false); int k = 0;
            foreach (var l in plan.walls)
            {
                float tall = l.h; string mat = (k++ % 3) switch { 0 => "moellon", 1 => "enduit_b", _ => "brique" }; for (int i = 0; i + 1 < l.p.Length; i++)
                {
                    Vector2 a = new(l.p[i][0], l.p[i][1]), b = new(l.p[i + 1][0], l.p[i + 1][1]); float L = (b - a).magnitude; if (L < .3f) continue; var d = (b - a) / L; var c = (a + b) / 2; float y = Mathf.Min(HeightAt(a), HeightAt(b)) - .3f; var x = new Vector3(d.x, 0, d.y); var z = new Vector3(-d.y, 0, d.x); w.tint = Color.white * UnityEngine.Random.Range(.75f, .95f);
                    w.Box(mat, new Vector3(c.x, y, c.y), x, z, new Vector3(L, tall + .3f, .34f), false); w.Box("pierre_b", new Vector3(c.x, y + tall + .3f, c.y), x, z, new Vector3(L + .05f, .10f, .46f));
                    var g = new GameObject("wall"); g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(new Vector3(c.x, y + tall / 2 + .15f, c.y), Quaternion.LookRotation(z)); var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(L, tall + .4f, .36f);
                }
            }
            w.Show("garden walls", root); foreach (var e in plan.ends) { var g = new GameObject("end") { layer = Layer.Prop }; g.transform.SetParent(root, false); g.transform.SetPositionAndRotation(new Vector3(e[0], 6, e[1]), Quaternion.Euler(0, e[2], 0)); g.AddComponent<BoxCollider>().size = new Vector3(e[3], 16, 1); }
        }

        // boats and buoys lie as the water leaves them
        static void Lean(Transform root, string name, Vector3 at, float yaw, float s, float pitch, float roll) { var t = Thing.Make(name, root, at, yaw, s); if (t && (pitch != 0 || roll != 0)) t.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(roll, 0, pitch); }
        static float F(object o) => Convert.ToSingle(o, CultureInfo.InvariantCulture);
        void Dress()
        {
            var root = new GameObject("things").transform; root.SetParent(transform, false); int k = 0;
            foreach (var p in plan.props)
            {
                string name = (string)p[0]; var at = new Vector3(F(p[1]), F(p[2]), F(p[3])); float yaw = F(p[4]), s = F(p[5]); if (p.Length > 7) { Lean(root, name, at, yaw, s, F(p[6]), F(p[7])); k++; continue; }
                switch (name)
                {
                    case "tree": Tree(root, k % 2 == 0 ? "platane" + k % 3 : "tilleul" + k % 3, at, yaw, s * .8f); break; case "pollard": Tree(root, "tilleul" + k % 3, at, yaw, s * .72f); break; case "young": Tree(root, "jeune" + k % 3, at, yaw, s); break;
                    case "brasero": Thing.Make(name, root, at, yaw, s); Flames.Light(at + Vector3.up * .75f, .42f, 1e9f, root, false); break;
                    case "projecteur_mat": Thing.Make(name, root, at, yaw, s); foreach (float o in new[] { -.42f, .42f }) Lamps.Spot(at + Quaternion.Euler(0, yaw, 0) * new Vector3(o, 5.05f, -.3f) * s, Quaternion.Euler(33, yaw + 180 + o * 20, 0), new Color(.84f, .93f, 1), 5200, 30, 62, o < 0); break;
                    case "auvent": Thing.Make(name, root, at, yaw, s); foreach (float o in new[] { -3.2f, 3.2f }) Lamps.Spot(at + Quaternion.Euler(0, yaw, 0) * new Vector3(o, 4.5f, 0), Quaternion.Euler(90, 0, 0), new Color(.78f, .92f, 1), o < 0 ? 1500 : 1300, 13, 140, true, o < 0 ? Lamps.Mood.Steady : Lamps.Mood.Tired); break;
                    case "gyro": Lamps.Spot(at, Quaternion.identity, new Color(1, .42f, .06f), 1500, 18, 46, false, Lamps.Mood.Beacon); break;
                    default: Thing.Make(name, root, at, yaw, s); break;
                }
                k++;
            }
            foreach (var l in plan.lamps) Lamp(root, (string)l[0], new Vector3(F(l[1]), 0, F(l[2])), F(l[3]));
            Papers(root); Blood(); int c = 0; foreach (var q in plan.cars) { var at = new Vector3(F(q[1]), 0, F(q[2])); at.y = Height(at); float yaw = F(q[3]); var up = Slope(at); Thing.Car((string)q[0], root, at, yaw, (string)q[4], c++ * 7 + 3, up); }
        }
        // notices and leaflets trodden into the wet: one mesh for the whole town
        void Papers(Transform root)
        {
            var w = new Weld(); foreach (var p in plan.papers)
            {
                int k = UnityEngine.Random.Range(0, 8); float a = UnityEngine.Random.Range(0, 6.283f), s = UnityEngine.Random.Range(.16f, .34f), u = k % 4 * .25f, v = k < 4 ? .5f : 0; var c = new Vector3(p[0], 0, p[1]); Vector3 x = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s, z = new Vector3(-x.z, 0, x.x) * 1.41f; Vector3 On(Vector3 q) { q.y = Height(q) + .014f; return q; }
                w.tint = Color.white * UnityEngine.Random.Range(.35f, .8f); w.Quad("affiche", On(c - x - z), On(c + x - z), On(c + x + z), On(c - x + z), Vector3.up, new Vector2(u, v), new Vector2(u + .25f, v), new Vector2(u + .25f, v + .5f), new Vector2(u, v + .5f));
            }
            w.Show("papers", root, false);
        }
        void Blood() { foreach (var b in plan.blood) { var p = new Vector3(b[0], 0, b[1]); p.y = Height(p) + .2f; Wounds.Stain(p, b[2]); } }
        public bool Grass(Vector3 p) { int i = (int)((p.x + half) / Cell), j = (int)((p.z + half) / Cell); return i >= 0 && j >= 0 && i < cells && j < cells && (surfaces[j * cells + i] & 16) != 0; }   // long grass grows here
        public Vector3 Slope(Vector3 p) { const float e = .9f; return new Vector3(Height(p - Vector3.right * e) - Height(p + Vector3.right * e), 2 * e, Height(p - Vector3.forward * e) - Height(p + Vector3.forward * e)).normalized; }

        void Tree(Transform root, string part, Vector3 at, float yaw, float s)
        {
            var p = Kit.Get(part); if (p == null) return; var g = Kit.Put(p, root, at, Quaternion.Euler(0, yaw, 0), Vector3.one * s); g.layer = Layer.Prop; var c = g.AddComponent<CapsuleCollider>(); c.radius = .24f; c.height = 5; c.center = new Vector3(0, 2.4f, 0);
        }

        // Street lamps: sodium on the poles, warmer and weaker lanterns on walls and in the square. A few are dying.
        void Lamp(Transform root, string kind, Vector3 at, float yaw)
        {
            at.y = Height(at); var q = Quaternion.Euler(0, yaw, 0); float r = UnityEngine.Random.value; var mood = r < .13f ? Lamps.Mood.Tired : Lamps.Mood.Steady; bool dark = r > .93f; bool led = UnityEngine.Random.value < .28f; var sodium = led ? new Color(.86f, .93f, 1) : new Color(1, .66f + .06f * UnityEngine.Random.value, .36f); // the town had begun to change its lamps
            if (kind == "quai") { Thing.Make("mat_quai", root, at, yaw, 1); if (!dark) Lamps.Spot(at + Vector3.up * 9.2f + q * new Vector3(0, 0, -.6f), Quaternion.Euler(84, yaw + 180, 0), new Color(.70f, .90f, 1), 4300, 27, 138, true, mood, true); }
            else if (kind == "mur") // over the doors of the sheds: caged bulbs that nobody changed for colder ones
            {
                at.y += 4.9f; Thing.Make("industrial_wall_lamp", root, at, yaw + 180, 1); if (r < .9f) Lamps.Spot(at + q * new Vector3(0, -.1f, -.55f), Quaternion.Euler(62, yaw + 180, 0), new Color(1, .62f, .30f), 1500, 17, 118, true, r < .2f ? Lamps.Mood.Tired : Lamps.Mood.Steady, true);
            }
            else if (kind == "lampadaire") { Thing.Make("candelabre_zb", root, at, yaw, 1); if (!dark) Lamps.Spot(at + q * new Vector3(0, 6.05f, -1.55f), Quaternion.Euler(90, yaw, 0), sodium, 2300, 21, 144, true, mood, true); }
            else if (kind == "lanterne") { Thing.Make("lanterne", root, at, yaw, 1); Lamps.Point(at + Vector3.up * 3.55f, new Color(1, .64f, .32f), 620, 16, true, mood, true); }
            else { Thing.Make("console_zb", root, at + Vector3.up * 3.5f, yaw, 1); if (!dark) Lamps.Point(at + Vector3.up * 3.7f + q * new Vector3(0, 0, -.72f), sodium, 560, 15, true, mood, true); }
        }

        void Terrace(House h)
        {
            foreach (var t in h.terraces) for (int i = 0; i < Mathf.Max(1, (int)(t.length / 2.1f)); i++) for (int row = 0; row < 1; row++)
            {
                var p = t.at + t.along * ((i + .5f) * 2.1f - t.length / 2) + t.outward * (1.35f + row * 1.6f); p.y = Height(p); if (UnityEngine.Random.value < .3f) { var g = Thing.Make("plastic_monobloc_chair_01", transform, p + Vector3.up * .28f, UnityEngine.Random.Range(0, 360), 1); if (g) g.transform.rotation *= Quaternion.Euler(88, 0, 0); }
                else Thing.Make("outdoor_table_chair_set_01", transform, p, UnityEngine.Random.Range(0, 360), 1);
            }
        }
        void Neon(House h) { foreach (var s in h.signs) { bool cross = s.name == "PHARMACIE"; Lamps.Point(s.at + (cross ? Vector3.up * 1.1f : Vector3.zero), cross ? new Color(.12f, 1, .38f) : s.name == "TABAC" ? new Color(1, .16f, .10f) : new Color(1, .72f, .46f), cross ? 420 : 130, cross ? 14 : 8, false, cross ? Lamps.Mood.Tired : Lamps.Mood.Steady); } }

        void Points()
        {
            gates.Clear(); wideGates.Clear(); caches.Clear(); start = Ways.Near(On(plan.start[0]), 4, out var s) ? s : On(plan.start[0]);
            foreach (var g in plan.gates) { if (Ways.Near(On(g), 3, out var p) && Ways.Reach(start, p)) gates.Add(p); if (Ways.Near(On(g), 3, out p, true) && Ways.Reach(start, p, true)) wideGates.Add(p); }
            foreach (var c in plan.caches) if (Ways.Near(On(c), 3, out var p) && Ways.Reach(start, p)) caches.Add(p); Fronts();
        }
        // The people who stayed keep their counters in front of a house: the nearest honest wall to where they would like to be.
        void Fronts()
        {
            fronts.Clear(); var s = new Vector2(start.x, start.z); var wish = plan.folk ?? (id == "saint-roch" ? new Dictionary<string, float[]> { ["mara"] = new[] { -18f, -23f }, ["lenoir"] = new[] { -44f, 0f }, ["nocturne"] = new[] { 46f, -1f } } : id == "port-des-cendres" ? new Dictionary<string, float[]> { ["mara"] = new[] { -52f, 11f }, ["lenoir"] = new[] { 9f, 13f }, ["nocturne"] = new[] { -64f, 20f } } : new Dictionary<string, float[]> { ["mara"] = new[] { s.x, s.y - 26 }, ["lenoir"] = new[] { s.x - 34, s.y }, ["nocturne"] = new[] { s.x + 34, s.y } });
            foreach (var w in wish)
            {
                var want = new Vector2(w.Value[0], w.Value[1]); float best = 9999; Vector3 at = start; Vector2 face = Vector2.up; foreach (var b in plan.buildings)
                {
                    if (b.ruin) continue; var c = Vector2.zero; foreach (var q in b.p) c += new Vector2(q[0], q[1]) / b.p.Length; for (int i = 0; i < b.p.Length; i++)
                    {
                        if (b.street[i] == 0) continue; Vector2 p = new(b.p[i][0], b.p[i][1]), r = new(b.p[(i + 1) % b.p.Length][0], b.p[(i + 1) % b.p.Length][1]); if ((r - p).magnitude < 4.2f) continue; var m = (p + r) / 2; float d = (m - want).magnitude; if (d >= best) continue; var n = new Vector2(-(r - p).y, (r - p).x).normalized; if (Vector2.Dot(n, m - c) < 0) n = -n;
                        var spot = On(new[] { m.x + n.x * 1.25f, m.y + n.y * 1.25f }); if (!Ways.Near(spot, 1.6f, out var on) || !Ways.Reach(start, on)) continue; best = d; at = on; face = n;
                    }
                }
                if (best > 60) continue; fronts[w.Key] = (at, Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg); var side = new Vector3(face.y, 0, -face.x); var back = -new Vector3(face.x, 0, face.y) * .35f; Lamps.Point(at + Vector3.up * 2.35f + back, new Color(1, .70f, .38f), 330, 8, false);
                string[] goods = w.Key == "mara" ? new[] { "wooden_military_crate", "hand_truck" } : w.Key == "lenoir" ? new[] { "medical_box", "old_military_crate" } : new[] { "vintage_suitcase", "television_02" }; for (int i = 0; i < 2; i++) { var g = at + back + side * (i == 0 ? 1.15f : -1.2f); g.y = Height(g); Thing.Make(goods[i], transform, g, Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg + (i == 0 ? 8 : -14), 1); }
            }
        }
        Vector3 On(float[] p) { var q = new Vector3(p[0], 0, p[1]); q.y = Height(q); return q; }

        // Stills of the surroundings for what the screen cannot reflect, one per quarter, taken once.
        void Probes()
        {
#if !ZB_WEB
            foreach (var p in plan.probes)
            {
                var g = new GameObject("probe"); g.transform.SetParent(transform, false); g.transform.position = new Vector3(p[0], HeightAt(new Vector2(p[0], p[1])) + 3.2f, p[1]); var r = g.AddComponent<ReflectionProbe>(); var d = g.AddComponent<HDAdditionalReflectionData>(); d.mode = ProbeSettings.Mode.Realtime; d.realtimeMode = ProbeSettings.RealtimeMode.OnDemand;
                d.influenceVolume.shape = InfluenceShape.Box; d.influenceVolume.boxSize = new Vector3(p[2], 26, p[3]); d.influenceVolume.boxBlendDistancePositive = d.influenceVolume.boxBlendDistanceNegative = Vector3.one * 6; r.resolution = 128; d.settingsRaw.proxySettings.useInfluenceVolumeAsProxyVolume = true; probes.Add(d);
            }
#endif
        }

#if !ZB_WEB
        readonly List<HDAdditionalReflectionData> probes = new(); float shot = -99;
        // The stills belong to the light they were taken in: take them again when the hour has moved on.
        IEnumerator Retake() { yield return new WaitForSeconds(.4f); foreach (var p in probes) { p.RequestRenderNextUpdate(); yield return null; yield return null; } }
#else
        float shot = -99; IEnumerator Retake() { yield break; }
#endif

        // ---------------------------------------------------------------- what the others ask
        public bool SeaAt(Vector3 p) => plan.port != null && HeightAt(new Vector2(p.x, p.z)) < plan.port.water + .1f && surfaces[Mathf.Clamp((int)((p.z + half) / Cell), 0, cells - 1) * cells + Mathf.Clamp((int)((p.x + half) / Cell), 0, cells - 1)] == (byte)Surf.Water;
        float HouseGround(Vector2 p) => HeightAt(p);
        float HeightAt(Vector2 p)
        {
            float x = Mathf.Clamp((p.x + half) / Cell - .5f, 0, cells - 1.001f), z = Mathf.Clamp((p.y + half) / Cell - .5f, 0, cells - 1.001f); int i = (int)x, j = (int)z; float fx = x - i, fz = z - j; int k = j * cells + i; return Mathf.Lerp(Mathf.Lerp(heights[k], heights[k + 1], fx), Mathf.Lerp(heights[k + cells], heights[k + cells + 1], fx), fz);
        }
        public override float Height(Vector3 p)
        {
            float y = HeightAt(new Vector2(p.x, p.z)); if (plan.port != null && SeaAt(p)) return y - 1.5f; if (fallen == 0) return y; return Physics.Raycast(new Vector3(p.x, y + 5, p.z), Vector3.down, out var h, 6, 1 << Layer.Ground) ? h.point.y : y;
        }
        public override Surf SurfaceAt(Vector3 p)
        {
            int i = Mathf.Clamp((int)((p.x + half) / Cell), 0, cells - 1), j = Mathf.Clamp((int)((p.z + half) / Cell), 0, cells - 1); var s = (Surf)(surfaces[j * cells + i] & 15); if (s != Surf.Water) return s; if (SeaAt(p)) return Surf.Water; return wet > .4f ? Surf.Water : Surf.Asphalt;
        }

        static readonly Collider[] near = new Collider[512]; static readonly HashSet<IHurt> done = new();
        // A blast or a heavy blow: marks the wound field, then everything it reaches takes its share.
        public override void Damage(Vector3 p, float radius, in Hit h)
        {
            bool blast = h.type is Dmg.Blast or Dmg.Fire; float k = Mathf.Clamp01(h.amount / 120f); Wounds.Ball(p, radius * .62f, blast ? .75f * k + .1f : .25f * k, blast ? .85f : .05f, blast ? .8f : 0); done.Clear(); if (blast || h.amount > 60) Glasshouse.Blast(p, radius * (blast ? 1.7f : .8f)); if (houses.Exists(x => x.Fallen)) fallen = 1;
            int n = Physics.OverlapSphereNonAlloc(p, radius * 1.6f, near, Layer.Solid | (1 << Layer.Debris)); for (int i = 0; i < n; i++)
            {
                var c = near[i]; if (c.attachedRigidbody && !c.attachedRigidbody.isKinematic) { bool body = c.GetComponentInParent<Body>(); c.attachedRigidbody.AddExplosionForce(Mathf.Min(h.force * .02f, body ? 2.4f : 9), p, radius * 1.6f, body ? .15f : .5f, ForceMode.VelocityChange); continue; }     // the dead are shoved, never launched
                var t = c.GetComponentInParent<IHurt>(); if (t is GlassSide || t == null || (object)t == h.by || !done.Add(t)) continue; float d = Vector3.Distance(c.bounds.ClosestPoint(p), p), share = h.amount * Mathf.Clamp01(1.25f - d / radius); if (share < 1) continue;
                if (t is House house) house.Struck(p, radius, share); else { var x = h; x.amount = share; x.point = c.bounds.ClosestPoint(p); x.dir = (c.bounds.center - p).normalized; x.type = h.type; t.Hurt(x); }
            }
            Lamps.Out(p, radius * .8f); Lamps.Redraw(p, radius);
        }

        public override void Hour(float h) { if (!climate) return; climate.hour = h; if (Mathf.Abs(h - shot) < .7f) return; shot = h; StartCoroutine(Retake()); }
        public override void Weather(string kind) { if (climate) climate.Weather(kind); }
        void Update() { using var part_ = GameDev.Within("saintroch"); if (climate) wet = climate.wet; }

        static readonly int HeroId = Shader.PropertyToID("_ZBHero");
        Light fill;
        public override void SeeThrough(Vector3 hero, View view)
        {
            bool top = view == View.Top; if (Harbour.I) Harbour.I.Look(hero, top); if (Garden.I) Garden.I.Look(hero, top); Shader.SetGlobalVector(HeroId, new Vector4(hero.x, hero.y + 1.1f, hero.z, top ? 1 : 2));
#if !ZB_WEB
            Climate.FromAbove = top; if (!fill) { fill = new GameObject("fill").AddComponent<Light>(); fill.transform.SetParent(transform, false); fill.type = LightType.Point; fill.color = new Color(.74f, .84f, 1); fill.range = 15; var d = fill.gameObject.AddComponent<HDAdditionalLightData>(); fill.lightUnit = LightUnit.Candela; d.affectSpecular = false; d.affectsVolumetric = false; }
            bool high = hero.y - HeightAt(new Vector2(hero.x, hero.z)) > 2.5f && Play.Rooftops.on; Climate.High = high ? 1 : 0; fill.enabled = top && Lamps.Night > .1f; fill.intensity = Fill; fill.transform.position = hero + new Vector3(0, 6.5f, -1.5f); Pool(hero, top, high); Glow(hero, high); // a breath of light over the fight, so that nobody is lost between two lamps
#endif
        }
        // From above the hero stands in a soft pool that also draws a bright edge on the side away from the lens: found at a glance, whatever the street is doing.
#if !ZB_WEB
        Light pool;
        // The street lamps from below: a warm breath over the nearest eave.
        Light glow; float glowIn; Vector3 glowAt;
        void Glow(Vector3 hero, bool high)
        {
            if (!high) { if (glow) glow.enabled = false; return; } if (!glow) { glow = new GameObject("street glow").AddComponent<Light>(); glow.transform.SetParent(transform, false); glow.type = LightType.Point; glow.color = new Color(1, .62f, .28f); glow.range = 12; var d = glow.gameObject.AddComponent<HDAdditionalLightData>(); glow.lightUnit = LightUnit.Candela; d.affectsVolumetric = true; d.volumetricDimmer = .5f; glow.shapeRadius = .8f; glowIn = 0; }
            if ((glowIn -= Time.deltaTime) <= 0)
            {
                glowIn = .5f; float near = 99; for (int i = 0; i < 12; i++) { var o = Quaternion.Euler(0, i * 30, 0) * Vector3.forward; for (float t = 1; t < 12 && t < near; t += .8f) { var p = hero + o * t; if (Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 5.6f, Layer.Solid, QueryTriggerInteraction.Ignore)) continue; near = t; glowAt = hero + o * (t + 1.1f) + Vector3.down * 3.2f; break; } }
                if (near > 90) glowAt = hero + Vector3.down * 50;
            }
            glow.enabled = Lamps.Night > .1f; glow.intensity = 260; glow.transform.position = Vector3.Lerp(glow.transform.position, glowAt, (glow.transform.position - glowAt).sqrMagnitude > 400 ? 1 : 1 - Mathf.Exp(-4 * Time.deltaTime));
        }
        // Over the shoulder in the rain too: an edge on him, or he is a black shape against the sky.
        void Pool(Vector3 hero, bool top, bool high)
        {
            if (!pool) { pool = new GameObject("pool").AddComponent<Light>(); pool.transform.SetParent(transform, false); pool.type = LightType.Spot; pool.spotAngle = 40; pool.innerSpotAngle = 12; pool.range = 11; pool.color = new Color(.80f, .90f, 1); var d = pool.gameObject.AddComponent<HDAdditionalLightData>(); pool.lightUnit = LightUnit.Candela; d.affectsVolumetric = false; d.affectSpecular = false; pool.shapeRadius = .3f; }
            float storm = top || high ? 0 : Mathf.Clamp01(wet * 1.6f - .3f); pool.enabled = (top || high || storm > .02f) && Lamps.Night > .1f; pool.intensity = Halo * (high ? 1.7f : top ? 1 : 1.25f * storm); var cam = Camera.main; if (!cam) return; var away = cam.transform.forward; away.y = 0; pool.transform.position = hero + away.normalized * (top ? 2.2f : 3.4f) + Vector3.up * (top ? 5.2f : 4.2f); pool.transform.rotation = Quaternion.LookRotation(hero + Vector3.up * .8f - pool.transform.position);
        }
#endif
        public static float Halo = 620;
        public static float Fill = 125;
        void OnDestroy() { Shader.SetGlobalVector(HeroId, Vector4.zero); if (I == this) I = null; }
    }
}

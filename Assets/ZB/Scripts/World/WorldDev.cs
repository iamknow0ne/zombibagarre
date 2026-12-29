using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ZB
{
    // For looking round the town quickly, from C# in the editor:
    //   ZB.WorldDev.Boot()                      builds the town when nothing else has
    //   ZB.WorldDev.Top("place"), Eye("place")  stands at a named spot, from above or over the shoulder of a stand-in
    //   ZB.WorldDev.At(x, z, yaw, true)         anywhere; true for the top camera
    //   ZB.WorldDev.Blast("place"), Fall("x")   breaks things there
    //   ZB.WorldDev.Spots()                     the names
    public static class WorldDev
    {
        // where the hero would stand, and which way they face (0 north, 90 east)
        static readonly Dictionary<string, Vector3> spots = new()
        {
            ["place"] = new(-8, 0, 20), ["eglise"] = new(3, 24, -8), ["fontaine"] = new(8, 2, -40), ["pharmacie"] = new(-33, -9, -60), ["grande"] = new(-20, -16, 268), ["cafe"] = new(36, 6, 100), ["tabac"] = new(-24, -13, 190), ["barrage"] = new(66, -13, 92), ["station"] = new(66, -68, 130), ["parc"] = new(-66, -70, 210), ["lilas"] = new(10, -95, 262), ["tanneurs"] = new(-62, 42, 265), ["cloitre"] = new(-18, 58, 10), ["chat"] = new(-2, -40, 190), ["mail"] = new(-39, 60, 185), ["nord"] = new(20, 95, 95), ["levant"] = new(95, 20, 190), ["couchant"] = new(-99, 0, 5), ["ruine"] = new(-58, -13, 330), ["cour"] = new(-101, 12, 270), ["gare"] = new(41, -78, 5),
            // Les Serres
            ["pelouse"] = new(-14, -44, 20), ["allee_centrale"] = new(0, -50, 0), ["vasque"] = new(9, -34, 330), ["palmiers"] = new(3.4f, 28, 340), ["aile"] = new(-17, 33.4f, 270), ["semis"] = new(26.7f, 50, 4), ["semis_dehors"] = new(21, 49, 6), ["ruelle_verre"] = new(32.3f, 52, 350), ["orangerie"] = new(-54, 4.5f, 320), ["orangers"] = new(-50, 14, 280), ["maze"] = new(55.5f, -29.5f, 0), ["bosquet"] = new(-52, -40, 330), ["terrasse"] = new(-30, 19.6f, 60), ["jardiniers"] = new(-34, 58, 285), ["chaudieres"] = new(53, 25, 0), ["chaufferie"] = new(43, 18.6f, 50), ["chateau"] = new(60, 42, 40), ["tram"] = new(12, -88, 75), ["grille"] = new(-2, -84, 5), ["ceinture"] = new(-80, 20, 190), ["premiere"] = new(-9.5f, -3.2f, 20), ["seuil"] = new(4.2f, 16.2f, 330), ["devant"] = new(-7, 12.5f, 40), ["parterre"] = new(12, 5, 60), ["champignons"] = new(59, -31.6f, 20), ["tente"] = new(-14, -53, 325),
            // Port des Cendres
            ["bassin"] = new(-14, 1.5f, 352), ["maree"] = new(-61, 3.2f, 318), ["bars"] = new(-58, 4.5f, 60), ["quai"] = new(-33, 30, 20), ["filets"] = new(-54, 41, 300), ["phare"] = new(-68, 68, 330), ["pont"] = new(-10, 55.6f, 75), ["grue"] = new(37, 40, 340), ["grand"] = new(20, 34, 40), ["cale"] = new(77, 49, 350), ["armee"] = new(67.5f, 41.4f, 78), ["allee"] = new(50.8f, -3.4f, 5), ["conteneurs"] = new(69.2f, 4, 10), ["depot"] = new(73, -44.5f, 60), ["criee"] = new(-44, -31.6f, 74), ["criee_nord"] = new(-36, -14, 200), ["route"] = new(-20, -54, 268), ["hangars"] = new(-60, -64, 120), ["rails"] = new(32.4f, -30, 5), ["capitainerie"] = new(16, 3, 340), ["chantier"] = new(-82, -32, 30)
        };
        static GameObject stand; public static Vector3 hero; public static float yaw; public static bool above = true, follow = true;

        public static string Spots() => string.Join(" ", spots.Keys);
        public static string Boot(string town = "saint-roch") { if (Town.I) return "already there"; var t = Make.Town(); t.StartCoroutine(t.Build(town, 1789)); return "building"; }
        public static string State() => SaintRoch.S && SaintRoch.S.Ready ? "ready " + SaintRoch.S.loadSeconds.ToString("0.0") + "s" + SaintRoch.S.clock : "not yet " + Run.loading;
        public static string Top(string spot) { var s = spots[spot]; return At(s.x, s.y, s.z, true); }
        public static string Eye(string spot) { var s = spots[spot]; return At(s.x, s.y, s.z, false); }

        public static string At(float x, float z, float heading, bool top, bool body = true)
        {
            look = true; var t = Town.I; hero = new Vector3(x, 0, z); hero.y = t.Height(hero); yaw = heading; above = top; if (!stand) { stand = GameObject.CreatePrimitive(PrimitiveType.Capsule); stand.name = "stand-in"; Object.Destroy(stand.GetComponent<Collider>()); stand.transform.localScale = new Vector3(.5f, .9f, .4f); stand.GetComponent<Renderer>().sharedMaterial = Kit.Mat("boiserie1"); }
            if (!man) try { man = Make.Hero("rook"); man.Hold(Make.Weapon("carbine", 1), null); } catch (System.Exception e) { Debug.Log("no hero to stand in: " + e.Message); man = null; } if (man) { man.gameObject.SetActive(body); man.transform.SetPositionAndRotation(hero, Quaternion.Euler(0, heading, 0)); t.StartCoroutine(Pose()); } stand.SetActive(body && !man); stand.transform.position = hero + Vector3.up * .9f; var c = Camera.main.transform; var cam = Camera.main;
            if (top) { cam.fieldOfView = 35; c.rotation = Quaternion.Euler(54, 0, 0); c.position = hero + Vector3.up * 1.1f - c.forward * 15; }
            else { var q = Quaternion.Euler(4, heading, 0); cam.fieldOfView = 58; c.rotation = q; c.position = hero + Vector3.up * 1.62f + q * new Vector3(.52f, 0, -2.1f); }
            t.SeeThrough(hero, top ? View.Top : View.Shoulder); return "at " + hero;
        }
        static Body man; static bool look; static int posing; static IEnumerator Pose() { int me = ++posing; while (me == posing && man) { var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; man.Drive(Vector3.zero, f, hero + Vector3.up * 1.4f + f * 9, .8f); if (Camera.main && look) Town.I.SeeThrough(hero, above ? View.Top : View.Shoulder); yield return null; } }
        // A few infected standing about, for scale and for stills.
        static readonly List<Body> crowd = new(); public static string Crowd(int n, float x, float z, float spread = 5, string kind = "walker") { foreach (var b in crowd) if (b) Object.Destroy(b.gameObject); crowd.Clear(); for (int i = 0; i < n; i++) { var p = new Vector3(x + Random.Range(-spread, spread), 0, z + Random.Range(-spread, spread)); p.y = Town.I.Height(p); if (!Ways.Near(p, 2, out p)) continue; var b = Make.Foe(kind, i * 7 + 3); b.transform.position = p; var f = hero - p; f.y = 0; b.transform.rotation = Quaternion.LookRotation(f); crowd.Add(b); Town.I.StartCoroutine(Shamble(b, f.normalized)); } return crowd.Count + " up"; }
        static IEnumerator Shamble(Body b, Vector3 f) { for (float t = 0; t < 2.5f && b; t += Time.deltaTime) { b.Drive(f * .9f, f, hero + Vector3.up * 1.4f, 0); yield return null; } while (b) { b.Drive(Vector3.zero, f, hero + Vector3.up * 1.4f, 0); yield return null; } }
        // A free camera, nothing cut away.
        public static string Free(float x, float y, float z, float pitch, float heading, float fov = 60) { look = false; Shader.SetGlobalVector("_ZBHero", Vector4.zero); Shader.SetGlobalVector("_ZBHallK", Vector4.zero); if (stand) stand.SetActive(false); Camera.main.fieldOfView = fov; Camera.main.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(pitch, heading, 0)); return "ok"; }

        public static string Hour(float h) { Town.I.Hour(h); return "hour " + h; }
        public static string Weather(string k) { SaintRoch.S.climate.Weather(k, true); return k; }
        public static string Blast(string spot, float amount = 140, float radius = 4) { var s = spots[spot]; var p = new Vector3(s.x, 0, s.y); p.y = Town.I.Height(p) + 1; return BlastAt(p.x, p.y, p.z, amount, radius); }
        public static string BlastAt(float x, float y, float z, float amount = 140, float radius = 4) { var p = new Vector3(x, y, z); Ev.Blast(p, radius, Dmg.Blast); Town.I.Damage(p, radius, new Hit { amount = amount, force = 1500, type = Dmg.Blast, point = p, dir = Vector3.up, normal = Vector3.up, weapon = "" }); return "boom"; }
        // One bullet from the camera through a point of the picture (0..1). Says what it met and what broke.
        public static string Shoot(float u, float v, float amount = 30)
        {
            string log = ""; void Heard(Vector3 p, Surf f, float size) => log += $" broke {f} {size:0.0}"; Ev.Broke += Heard; var ray = Camera.main.ViewportPointToRay(new Vector3(u, v)); if (!Physics.Raycast(ray, out var h, 90, Layer.Shootable)) { Ev.Broke -= Heard; return "nothing"; }
            var t = h.collider.GetComponentInParent<IHurt>(); t?.Hurt(new Hit { amount = amount, force = 8, type = Dmg.Bullet, point = h.point, dir = ray.direction, normal = h.normal, weapon = "dev" }); Ev.Broke -= Heard; return $"{h.collider.name} at {h.point:0.0}, {(t == null ? "no IHurt" : t.Surface.ToString())}{log}";
        }
        public static string Fall(float x, float z) { var h = SaintRoch.S.houses.Where(q => !q.Fallen).OrderBy(q => (new Vector2(q.Centre.x, q.Centre.z) - new Vector2(x, z)).sqrMagnitude).First(); Town.I.StartCoroutine(h.Fall()); return h.name + " " + h.Centre; }

        // Can everyone get everywhere? Gates and caches from the start, for both sizes, and whether anyone could leave the town.
        public static string Check()
        {
            var t = SaintRoch.S; var log = $"start {t.start}, {t.gates.Count} gates, {t.caches.Count} caches"; var path = new UnityEngine.AI.NavMeshPath();
            bool Go(Vector3 to, bool large) { var f = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = large ? Ways.Large : Ways.Small, areaMask = -1 }; return Ways.Near(t.start, 4, out var a, large) && Ways.Near(to, 3, out var b, large) && UnityEngine.AI.NavMesh.CalculatePath(a, b, f, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete; }
            foreach (var g in t.gates) { bool s = Go(g, false), l = Go(g, true); if (!s || !l) log += $"\n  gate {g:0} small {s} large {l}"; } foreach (var c in t.caches) if (!Go(c, false)) log += $"\n  cache {c:0} cut off";
            if (Garden.I) foreach (var r in Garden.I.plan.roofs) if (r.by == "escalier") log += $"\n  roof {r.name}: on foot {Go(new Vector3((r.p[0] + r.p[2]) / 2, r.y, (r.p[1] + r.p[3]) / 2 + 2), false)}"; int free = 0, all = 0, outside = 0; string lost = ""; for (int x = -132; x <= 132; x += 6) for (int z = -132; z <= 132; z += 6) { var p = new Vector3(x, 0, z); p.y = t.Height(p); if (!Ways.Near(p, 1, out var q)) continue; bool far = Mathf.Abs(x) > 117 || Mathf.Abs(z) > 117; bool ok = Go(q, false); if (ok && far) { outside++; log += $"\n  one can get out to {q:0}"; } if (!far) { all++; if (ok) free++; else lost += $" {x},{z}"; } } return log + $"\n  {free} of {all} walkable samples inside can be reached, {outside} outside; not:{lost}";
        }

        // Throws a body-sized block into the sea and reports the splashes and where it lies after a while.
        public static string Drown(float x, float z) { Town.I.StartCoroutine(Sinking(x, z)); return "thrown"; }
        static IEnumerator Sinking(float x, float z) { int n = 0; void Heard(Vector3 p, Vector3 a, Vector3 b, Surf s, Dmg d) { if (s == Surf.Water) n++; } Ev.Impact += Heard; var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.layer = Layer.Limb; g.transform.position = new Vector3(x, 3, z); g.transform.localScale = Vector3.one * .5f; var r = g.AddComponent<Rigidbody>(); r.mass = 60; float t = 0; while (t < 3) { t += Time.deltaTime; yield return null; } bool ray = Physics.Raycast(new Vector3(x, 3, z), Vector3.down, out var h, 20, Layer.Solid); Ev.Impact -= Heard; Debug.Log($"COST drown: {n} splashes, lies at {g.transform.position.y:0.0}, a bullet meets {(ray ? h.collider.name : "nothing")} at {h.point.y:0.0} which is {Town.I.SurfaceAt(h.point)}"); Object.Destroy(g); }
        // Pushes a walker's capsule in a direction for some metres: does the quay's edge hold it?
        public static string Walk(float x, float z, float heading, float metres) { var g = new GameObject("walker") { layer = Layer.Actor }; var p = new Vector3(x, 0, z); p.y = Town.I.Height(p) + .05f; g.transform.position = p; var c = g.AddComponent<CharacterController>(); c.height = 1.8f; c.radius = .32f; c.center = Vector3.up * .93f; c.stepOffset = .38f; var d = Quaternion.Euler(0, heading, 0) * Vector3.forward; for (int i = 0; i < metres * 20; i++) c.Move(d * .05f + Vector3.down * .1f); var q = g.transform.position; Object.Destroy(g); return $"from {p:0.0} to {q:0.0} on {Town.I.SurfaceAt(q)}"; }
        // Can somebody walk from the start to this point, and if not, where does the way end?
        public static string Reach(float x, float y, float z) { var f = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = Ways.Small, areaMask = -1 }; if (!Ways.Near(new Vector3(x, y, z), 1, out var p)) return "nothing to stand on"; var path = new UnityEngine.AI.NavMeshPath(); UnityEngine.AI.NavMesh.CalculatePath(SaintRoch.S.start, p, f, path); return $"stands at {p:0.0}, way {path.status}, ends at {(path.corners.Length > 0 ? path.corners[^1] : Vector3.zero):0.0}"; }
        // Is anything drawn with the colour of a missing shader? Every material of the town is asked, and so is the last still, dot by dot.
        public static string Pink(string still = "")
        {
            var bad = new HashSet<string>(); int n = 0; foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) { n++; if (!m) bad.Add(r.name + ": none"); else if (!m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalError")) bad.Add(r.name + ": " + m.name); }
#if UNITY_EDITOR
            foreach (var m in Resources.LoadAll<Material>("World/M")) if (UnityEditor.ShaderUtil.ShaderHasError(m.shader)) bad.Add("does not compile: " + m.shader.name);
#endif
            string dots = ""; if (still != "") { var t = new Texture2D(2, 2); t.LoadImage(System.IO.File.ReadAllBytes(WorldRemote.Stills + still + ".jpg")); int k = 0; var px = t.GetPixels32(); foreach (var c in px) if (c.r > 70 && c.b > 70 && c.g < c.r / 3 && c.g < c.b / 3) k++; dots = $", {100f * k / px.Length:0.0}% of the still is magenta"; Object.Destroy(t); }
            return $"{n} materials asked, {(bad.Count == 0 ? "all sound" : string.Join(" | ", bad.Take(12)))}{dots}";
        }
        public static string Tufts(bool cull) { var l = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None); foreach (var g in l) g.enabled = cull; return l.Length + " groups " + (cull ? "cull" : "always drawn"); }
        // Which shapes cost most: triangles of one, how many stand about, all together.
        public static string Heavy(int n = 24) { long all = 0; var by = new Dictionary<string, (long one, int count)>(); foreach (var f in Town.I.GetComponentsInChildren<MeshFilter>()) { var m = f.sharedMesh; if (!m) continue; long t = 0; for (int i = 0; i < m.subMeshCount; i++) t += m.GetIndexCount(i) / 3; by.TryGetValue(m.name, out var q); by[m.name] = (System.Math.Max(t, q.one), q.count + 1); all += t; } return $"{all / 1000}k in {by.Values.Sum(x => x.count)}: " + string.Join(", ", by.OrderByDescending(x => x.Value.one * x.Value.count).Take(n).Select(x => $"{x.Key} {x.Value.one}x{x.Value.count}")); }

        // Where the frame goes: total milliseconds per frame of the busiest profiler markers.
        public static string Busy(int frames = 40) { Town.I.StartCoroutine(Listen(frames)); return "listening"; }
        static IEnumerator Listen(int n)
        {
            var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all); var rs = new List<(string, Unity.Profiling.ProfilerRecorder)>();
            foreach (var h in all) { var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (d.UnitType != Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) continue; rs.Add((d.Name, new Unity.Profiling.ProfilerRecorder(h, n, Unity.Profiling.ProfilerRecorderOptions.StartImmediately | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread))); }
            for (int i = 0; i < n + 2; i++) yield return null; var list = new List<(double ms, string name)>(); foreach (var (name, r) in rs) { double s = 0; for (int i = 0; i < r.Count; i++) s += r.GetSample(i).Value; if (r.Count > 0) list.Add((s / r.Count / 1e6, name)); r.Dispose(); }
            Debug.Log("COST busy " + string.Join(", ", list.OrderByDescending(x => x.ms).Take(46).Select(x => $"{x.name} {x.ms:0.0}")));
        }

        // Waits for frames longer than a tenth of a second and writes down what filled them, on every thread.
        public static string Catch(float seconds = 40) { Town.I.StartCoroutine(Catching(seconds)); return "waiting for long frames"; }
        static IEnumerator Catching(float seconds)
        {
            var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all); var rs = new List<(string, Unity.Profiling.ProfilerRecorder)>();
            foreach (var h in all) { var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (d.UnitType == Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds) rs.Add((d.Name, new Unity.Profiling.ProfilerRecorder(h, 2, Unity.Profiling.ProfilerRecorderOptions.StartImmediately | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached))); }
            float end = Time.realtimeSinceStartup + seconds; for (int i = 0; i < 5; i++) yield return null; int n = 0, long_ = 0; var times = new List<float>();
            while (Time.realtimeSinceStartup < end)
            {
                yield return null; n++; times.Add(Time.unscaledDeltaTime * 1000); if (Time.unscaledDeltaTime < .1f) continue; long_++;
                Debug.Log($"COST long frame {Time.unscaledDeltaTime * 1000:0} ms at {Time.time:0.0}: " + string.Join(", ", rs.Select(r => (ms: r.Item2.LastValue / 1e6, name: r.Item1)).Where(x => x.ms > 8 && x.ms < 60000).OrderByDescending(x => x.ms).Take(22).Select(x => $"{x.name} {x.ms:0}")));
            }
            foreach (var r in rs) r.Item2.Dispose(); times.Sort(); Debug.Log($"COST {n} frames in {seconds} s, median {times[n / 2]:0.0}, one in twenty over {times[n * 19 / 20]:0.0}, one in a hundred over {times[n * 99 / 100]:0.0}, worst {times[n - 1]:0}, {long_} over 100 ms");
        }

        // Average milliseconds over a while, for the budget.
        public static string cost = ""; static readonly FrameTiming[] ft = new FrameTiming[1]; // draws and triangles come from the profiler
        public static string Measure(int frames = 90) { Town.I.StartCoroutine(Count(frames)); return "measuring"; }
        static IEnumerator Count(int n) { var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); var rt = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal, "Render Thread", 30); double g = 0, c = 0, m = 0; int k = 0; for (int i = 0; i < n; i++) { FrameTimingManager.CaptureFrameTimings(); yield return null; if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { g += ft[0].gpuFrameTime; c += ft[0].cpuFrameTime; m += ft[0].cpuMainThreadFrameTime; k++; } } cost = k == 0 ? "no timings" : $"gpu {g / k:0.0} cpu {c / k:0.0} main {m / k:0.0} ms over {k}, {draws.LastValue} draws, {tris.LastValue / 1e6:0.0} M tris"; draws.Dispose(); tris.Dispose(); rt.Dispose(); Debug.Log("COST " + cost); }
    }
}

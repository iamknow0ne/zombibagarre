using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZB.Play;

// For trying the cars from the editor's tool bridge, in play mode.
//   DriveDev.Ride("saloon")              puts one beside the hero and sits them in it
//   DriveDev.Lap("top" | "shoulder", 40)  the bot routine: gets in, drives a lap of the town, runs a group over, gets out. DriveDev.Report() tells how it went
//   DriveDev.Film("name", 6, .5f)        stills while it goes, Captures/name0.jpg ...
namespace ZB
{
    public static class DriveDev
    {
        static readonly Feed feed = new Feed { alone = true, device = "gamepad" }; static string report = "nothing yet"; static MonoBehaviour Host => Game.I; static Coroutine lap;

        public static string Ride(string id = "saloon", int colour = 0)
        {
            var h = Hero.I; if (!h) return "no hero"; Garage.on = true; if (h.Riding) h.Leave(); if (!Spot(h.Pos, 4, 14, out var p, out float yaw)) return "no room"; var c = Car.Create(id, p, yaw, Car.Paints[colour % Car.Paints.Length]); if (!c) return "no model"; h.Place(c.Pos - c.transform.right * (c.Half.x + .7f)); return h.Board(c) + " " + p;
        }
        // A free piece of street, with the direction in which it runs furthest.
        static bool Spot(Vector3 from, float near, float far, out Vector3 at, out float yaw)
        {
            float best = 0; at = from; yaw = 0; for (int i = 0; i < 60; i++) { if (!Nav.Sample(from + Geo.FromYaw(i * 47) * Mathf.Lerp(near, far, (i % 10) / 9f), out var g, 2, .8f)) continue; for (int a = 0; a < 12; a++) { float y = a * 30, run = Reach(g, y); if (run <= best) continue; if (Physics.CheckBox(g + Vector3.up * .95f, new Vector3(1, .35f, 2.4f), Quaternion.Euler(0, y, 0), Layer.Solid & ~(1 << Layer.Ground))) continue; best = run; at = g; yaw = y; } }
            return best > 4;
        }
        static float Reach(Vector3 g, float yaw) { return Physics.SphereCast(g + Vector3.up * 1.1f, .7f, Geo.FromYaw(yaw), out var r, 60, Layer.Solid & ~(1 << Layer.Ground)) ? r.distance : 60; }

        public static string On(bool yes = true) { Garage.on = yes; return "driving " + yes; }
        public static string Device(string d) { Run.device = d; return d; }
        public static string Ready() { return Game.Ready ? "ready" : "loading"; }
        public static string Cars() { string s = ""; foreach (var c in Car.all) s += c.kind.id + " " + c.Pos.ToString("0.0") + " " + (int)c.health + "/" + (int)c.fuel + " stage " + c.stage + (c.driven ? " driven" : "") + (c.wrecked ? " wrecked" : "") + "\n"; return s; }
        public static string To(int i) { if (i >= Car.all.Count) return "only " + Car.all.Count; var c = Car.all[i]; Hero.I.Place(c.Pos - c.transform.right * (c.Half.x + .6f)); Hero.I.facing = c.transform.right; Cams.Face(Geo.Yaw(c.Heading)); return c.Pos.ToString("0.0"); }
        // A camera that walks round the car: angle from its nose, height, distance, point looked at (forwards, up, to the right). Look(0,0,0) gives the picture back.
        [DefaultExecutionOrder(200)] sealed class Round_ : MonoBehaviour { public float a, up, d, fov; public Vector3 at; void LateUpdate() { if (Time.unscaledTime < quick) Application.targetFrameRate = 60; var c = Hero.I ? Hero.I.car : null; if (!c && Car.all.Count > 0) c = Car.all[Car.all.Count - 1]; if (!c || d <= 0) return; var t = Cams.cam.transform; var m = c.transform.TransformPoint(at); t.position = m + Quaternion.Euler(0, Geo.Yaw(c.Heading) + a, 0) * Vector3.forward * d + Vector3.up * up; t.rotation = Quaternion.LookRotation(m - t.position); Cams.cam.fieldOfView = fov; } }
        static float quick;      // the world's own test bridge holds an idle editor at six frames a second; not while something is being measured
        static void Quick(float seconds) { if (!eye) eye = new GameObject("round").AddComponent<Round_>(); quick = Mathf.Max(quick, Time.unscaledTime + seconds); }
        static Round_ eye;
        public static string Look(float a, float up, float d, float fov = 35, float z = 0, float y = .7f, float x = 0) { if (!eye) { eye = new GameObject("round").AddComponent<Round_>(); } eye.a = a; eye.up = up; eye.d = d; eye.fov = fov; eye.at = new Vector3(x, y, z); return "ok"; }
        public static string Blood(int n) { Hero.I.car.Test(n); return "ok"; }
        public static string Hit(float n) { var c = Hero.I.car; if (!c) return "on foot"; c.Wear(n); return c.health + " stage " + c.stage; }
        public static string Drive(float x, float y, float seconds, bool brake = false) { Host.StartCoroutine(Hold(x, y, seconds, brake)); return "ok"; }
        static IEnumerator Hold(float x, float y, float s, bool brake) { Controls.feed = feed; for (float t = 0; t < s; t += Time.deltaTime) { feed.Clear(); feed.move = new Vector2(x, y); feed.Hold(Do.Dodge, brake); yield return null; } feed.Clear(); Controls.feed = null; }

        public static string Line(string kind = "walker", int n = 6, float ahead = 14) { var c = Hero.I.car; if (!c) return "on foot"; int made = 0; for (int i = 0; i < n; i++) if (Waves.Extra(kind, c.Pos + c.Heading * (ahead + i * 1.3f) + c.transform.right * ((i % 3 - 1) * .8f))) made++; return made + " made"; }
        // Straight ahead whatever the view, for so many seconds; then pictures from the first blow on.
        public static string Ram(float seconds, string name = "ram", int n = 6, float every = .12f) { Quick(seconds * 3 + 8); Host.StartCoroutine(Ramming(seconds)); if (n > 0) Host.StartCoroutine(OnBlow(name, n, every)); return "ok"; }
        static IEnumerator Ramming(float s) { Controls.feed = feed; for (float t = 0; t < s && Hero.I && Hero.I.car; t += Time.deltaTime) { feed.Clear(); var d = Hero.I.car.Heading; var f = Cams.Forward; feed.move = Run.view == View.Top ? new Vector2(d.x * f.z - d.z * f.x, d.x * f.x + d.z * f.z) : Vector2.up; yield return null; } feed.Clear(); Controls.feed = null; }
        static IEnumerator OnBlow(string name, int n, float every) { float was = Hero.I.car.health; int k = Car.runOver; for (float t = 0; t < 8 && Hero.I.car && Hero.I.car.health > was - 3 && Car.runOver == k; t += Time.deltaTime) yield return null; yield return Rolling(name, n, every); }
        public static string Still(string file) { Eye.file = file; return file; }
        public static string Film(string name, int n, float every) { Quick(n * every * 3 + 5); Host.StartCoroutine(Rolling(name, n, every)); return "rolling"; }
        static IEnumerator Rolling(string name, int n, float every) { for (int i = 0; i < n; i++) { Eye.file = "Captures/" + name + i + ".jpg"; for (float t = 0; t < every; t += Time.deltaTime) yield return null; while (!string.IsNullOrEmpty(Eye.file)) yield return null; } }

        // ---------- the lap ----------
        static readonly Dictionary<string, int> jams = new Dictionary<string, int>(); static string trail = ""; public static string Trail() { return trail; }
        public static string Report() { return report; }
        public static string Lap(string view = "top", float seconds = 40, string id = "", int crowd = 8) { if (lap != null) Host.StopCoroutine(lap); lap = Host.StartCoroutine(Round(view, seconds, id, crowd)); return "driving"; }
        static readonly FrameTiming[] clock = new FrameTiming[1]; static double mainSum, mainWorst, gpuSum; static int timed;
        static IEnumerator Round(string view, float seconds, string id, int crowd)
        {
            Quick(900); report = "driving"; trail = ""; jams.Clear(); mainSum = mainWorst = gpuSum = timed = 0; Car.cost = Car.worst = 0; Car.counted = 0; float trailAt = 0; var h = Hero.I; Cmd.SwitchView(view); Controls.feed = feed; feed.Clear(); if (id != "") { Ride(id); yield return new WaitForSeconds(.8f); } else yield return Fetch(h); if (!h.Riding) { Controls.feed = null; report = "never got in"; yield break; }
            float t = 0, far = 0, top = 0, worst = 0, stood = 0, longest = 0, sum = 0; int turns = 0, frames = 0, killed = Car.runOver; var goals = Goals(h.Pos); int g = 0; var last = h.Pos; NavPath(h.Pos, goals[0]); bool spawned = false; float reverse = 0, stuck = 0; var car = h.car; float full = car.health; int wedged = 0;
            while (t < seconds && h && h.Riding && h.Alive)
            {
                if (Run.phase == "pause") Cmd.Resume(); float dt = Time.deltaTime; t += dt; if (dt <= 0) { yield return null; continue; } frames++; sum += Time.unscaledDeltaTime; if (t > 1) worst = Mathf.Max(worst, Time.unscaledDeltaTime); if (t > .2f && Time.unscaledDeltaTime > .1f) trail += "SLOW " + (Time.unscaledDeltaTime * 1000).ToString("0") + " ms at " + t.ToString("0.00") + "; "; FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, clock) > 0) { double m = clock[0].cpuMainThreadFrameTime; mainSum += m; gpuSum += clock[0].gpuFrameTime; if (t > 1) mainWorst = System.Math.Max(mainWorst, m); timed++; } far += Geo.FlatDistance(h.car.Pos, last); last = h.car.Pos; float v = Mathf.Abs(h.car.speed); top = Mathf.Max(top, v); if (v < .4f) { stood += dt; longest = Mathf.Max(longest, stood); } else stood = 0;
                if (!spawned && t > seconds * .4f) { spawned = true; for (int i = 0; i < crowd; i++) GameDev.Spawn(i % 4 == 3 ? "runner" : "walker", 1, 14); }
                while (at < path.Count && Geo.FlatDistance(path[at], h.car.Pos) < 4.5f + v * .25f) at++; for (int i = path.Count - 1; i > at; i--) { var from = h.car.Pos + Vector3.up * 1.05f; var way = path[i] + Vector3.up * 1.05f - from; if (way.magnitude < 50 && !Physics.SphereCast(from, .85f, way.normalized, out _, way.magnitude, Layer.Solid & ~(1 << Layer.Ground), QueryTriggerInteraction.Ignore)) { at = i; break; } } if (at >= path.Count) { g = (g + 1) % goals.Count; turns++; NavPath(h.car.Pos, goals[g]); }
                var to = at < path.Count ? Geo.FlatDir(h.car.Pos, path[at], h.car.Heading) : h.car.Heading; float gap = at < path.Count ? Geo.FlatDistance(path[at], h.car.Pos) : 9, easy = Mathf.Min(Easy(h.car.Pos, to, h.car.kind.brake * .55f), Mathf.Lerp(16, 4.2f, Vector3.Angle(h.car.Heading, to) / 80)); if (reverse <= 0) to = Way(h.car, to, gap); stuck = v < .6f ? stuck + dt : 0; if (stuck > 1.2f) { reverse = 1.7f; stuck = 0; wedged++; { var o = h.car.against; string what = o ? o.name + (o.transform.parent && o.name.Length < 4 ? "/" + o.transform.parent.name : "") : Horde.alive.Count > 5 ? "bodies" : "nothing"; jams[what] = jams.TryGetValue(what, out int many) ? many + 1 : 1; trail += "JAM " + what + " at " + h.car.Pos.ToString("0") + "; "; h.car.against = null; } if (wedged % 2 == 0) { g = (g + 1) % goals.Count; NavPath(h.car.Pos, goals[g]); } } reverse -= dt;
                if (t > trailAt) { trailAt += 1; trail += t.ToString("0") + "s " + h.car.Pos.x.ToString("0") + "," + h.car.Pos.z.ToString("0") + " v" + h.car.speed.ToString("0") + " to " + (at < path.Count ? path[at].x.ToString("0") + "," + path[at].z.ToString("0") : "-") + (reverse > 0 ? " back" : "") + (h.car.Riders > 0 ? " riders " + h.car.Riders : "") + "; "; }
                feed.Clear(); if (Run.view == View.Top) { var f = Cams.Forward; feed.move = new Vector2(to.x * f.z - to.z * f.x, to.x * f.x + to.z * f.z) * (reverse > 0 ? -1 : Mathf.Clamp(easy / h.car.kind.top, .3f, 1)); }
                else { float a = Mathf.DeltaAngle(Geo.Yaw(h.car.Heading), Geo.Yaw(to)); float want = Mathf.Lerp(h.car.kind.top, 4, Mathf.Clamp01(Mathf.Abs(a) / 55)); want = Mathf.Min(want, easy); feed.move = reverse > 0 ? new Vector2(-Mathf.Sign(a), -1) : new Vector2(Mathf.Clamp(a / 24, -1, 1), v > want + 1.5f ? -.8f : .95f); }
                yield return null;
            }
            bool blew = !h.Riding; feed.Clear(); if (h && h.Riding) { for (int i = 0; i < 90 && h.car && Mathf.Abs(h.car.speed) > .5f; i++) { feed.Hold(Do.Dodge, true); yield return null; } feed.Clear(); yield return null; feed.Hold(Do.Interact, true); yield return null; yield return null; feed.Clear(); yield return new WaitForSeconds(.3f); }
            Controls.feed = null; report = view + ": " + t.ToString("0") + " s, " + far.ToString("0") + " m, top " + top.ToString("0.0") + " m/s, goals " + turns + ", standing at most " + longest.ToString("0.0") + " s, backed out " + wedged + ", run over " + (Car.runOver - killed) + ", car " + (car ? (int)car.health + " of " + (int)full + " stage " + car.stage + " fuel " + (int)car.fuel : "gone") + ", hero " + (h ? (int)h.health : 0) + ", out " + (h && !h.Riding) + (blew ? " (thrown out)" : "") + ", frame " + (sum / Mathf.Max(1, frames) * 1000).ToString("0.0") + " ms, worst " + (worst * 1000).ToString("0") + " ms, main thread " + (mainSum / Mathf.Max(1, timed)).ToString("0.0") + " worst " + mainWorst.ToString("0") + ", graphics " + (gpuSum / Mathf.Max(1, timed)).ToString("0.0") + " ms, the car itself " + (Car.cost / Mathf.Max(1, Car.counted) * 1000).ToString("0.00") + " ms, worst " + (Car.worst * 1000).ToString("0.0") + ", backed out from: " + string.Join(", ", jams); report = Run.town + " " + (car ? car.kind.id : id) + " " + report; quick = 0; Directory.CreateDirectory("Captures"); File.AppendAllText("Captures/laps.txt", report + "\n");
        }
        // The speed that still lets every bend of the next stretch be taken, not only the first one.
        static float Easy(Vector3 from, Vector3 dir, float brake)
        {
            float gone = 0, best = 99; var p = from; for (int i = at; i < path.Count && i < at + 5; i++) { gone += Geo.FlatDistance(p, path[i]); p = path[i]; float bend = i + 1 < path.Count ? Vector3.Angle(dir, Geo.FlatDir(path[i], path[i + 1], dir)) : 50; if (i + 1 < path.Count) dir = Geo.FlatDir(path[i], path[i + 1], dir); best = Mathf.Min(best, Mathf.Sqrt(Mathf.Max(0, gone - 4.5f) * brake + Mathf.Pow(Mathf.Lerp(16, 4.2f, bend / 80), 2))); } return best;
        }
        // What a driver's eyes do: of the ways near the one wanted, the one with the most room.
        static Vector3 Way(Car c, Vector3 to, float gap)
        {
            float far = Mathf.Min(gap + 2, 5 + Mathf.Abs(c.speed) * 1.1f), best = -99, yaw = Geo.Yaw(to); var pick = to; foreach (float a in angles)
            {
                var d = Geo.FromYaw(yaw + a); float free = Physics.BoxCast(c.Pos + Vector3.up * .95f, new Vector3(1.02f, .3f, .2f), d, out var r, Quaternion.LookRotation(d), far, Layer.Solid & ~(1 << Layer.Ground), QueryTriggerInteraction.Ignore) ? r.distance : far; float score = free / far * 1.7f - Mathf.Abs(a) / 75 - Mathf.Abs(Mathf.DeltaAngle(Geo.Yaw(c.Heading), yaw + a)) / 400; if (score > best) { best = score; pick = d; }
            }
            return pick;
        }
        static readonly float[] angles = { 0, 12, -12, 25, -25, 40, -40, 60, -60, 85, -85 };
        // Walks to the nearest car with keys and presses the button, as a player would.
        static IEnumerator Fetch(Hero h)
        {
            Car c = null; foreach (var x in Car.all) if (x.Runs && !x.driven && (!c || Geo.FlatDistance(x.Pos, h.Pos) < Geo.FlatDistance(c.Pos, h.Pos))) c = x; if (!c) yield break; var side = c.Pos - c.transform.right * (c.Half.x + .8f); if (!Nav.Sample(side, out var s, 1, .34f)) s = c.Pos + c.transform.right * (c.Half.x + .8f); if (Geo.FlatDistance(h.Pos, s) > 25) h.Place(Nav.Sample(s + c.Heading * 8, out var n, 8) ? n : s);
            NavPath(h.Pos, s, .34f); for (float t = 0; t < 14 && !h.Riding; t += Time.deltaTime) { while (at < path.Count - 1 && Geo.FlatDistance(path[at], h.Pos) < .6f) at++; feed.Clear(); var o = c.transform.InverseTransformPoint(h.Pos); bool there = Mathf.Abs(o.x) < c.Half.x + 1 && Mathf.Abs(o.z) < c.Half.z + 1; var f = Cams.Forward; if (there) feed.Hold(Do.Interact, true); else if (at < path.Count) { var to = Geo.FlatDir(h.Pos, path[at], h.facing); feed.move = new Vector2(to.x * f.z - to.z * f.x, to.x * f.x + to.z * f.z); } yield return null; } feed.Clear(); yield return new WaitForSeconds(.7f);
        }
        static readonly List<Vector3> path = new List<Vector3>(); static int at; static UnityEngine.AI.NavMeshPath nav;
        static void NavPath(Vector3 a, Vector3 b, float radius = .8f) { nav ??= new UnityEngine.AI.NavMeshPath(); path.Clear(); at = 1; if (!Nav.Sample(a, out var s, 5, radius)) s = a; if (!Nav.Sample(b, out var e, 6, radius)) e = b; UnityEngine.AI.NavMesh.CalculatePath(s, e, new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = Nav.TypeFor(radius), areaMask = -1 }, nav); path.AddRange(nav.corners); if (path.Count < 2) path.Add(e); }
        static List<Vector3> Goals(Vector3 from) { var l = new List<Vector3>(); foreach (var p in Town.I.caches) if (Nav.Sample(p, out var g, 4, .8f)) l.Add(g); l.Add(Town.I.start); l.Sort((a, b) => Geo.Yaw(a - Town.I.start).CompareTo(Geo.Yaw(b - Town.I.start))); return l; }
    }
}

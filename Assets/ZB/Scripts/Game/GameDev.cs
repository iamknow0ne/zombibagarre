using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using ZB.Play;

// The workshop: jump about, hand out weapons, and measure how the game feels in numbers.
// From the outside: Tools/zb.py cs 'return ZB.GameDev.Jump(4);'
namespace ZB
{
    public static class GameDev
    {
        public static bool god; public static int hitsTaken, shots, clawed, clawLanded, slipped, climbed; public static readonly float[] perWave = new float[16]; public static float worstHorde; public static string slow = ""; public static readonly List<string> problems = new List<string>();

        // An editor without a window, and an app that plays by itself, still hear the real keyboard, mouse and pads of the Mac: somebody at work, or another game, would steer them.
        // So they are deaf unless told otherwise. Controls, the pause key, the menus and the shortcuts all ask here.
        public static bool deaf = Application.isBatchMode || Bot.Asked || DriveTrials.Asked;
        public static string Hands(bool off = true) { deaf = off; if (off && Run.phase == "pause") Cmd.Resume(); return off ? "deaf" : "listening"; }
        // ---------- shortcuts ----------
        public static string Start(string hero = "rook", string weapon = "carbine", string view = "top") { Settings.Find("view").value = view == "shoulder" ? 1 : 0; Cmd.Start(hero, weapon); return Run.phase; }
        public static string Jump(int wave) { Match.Forget(); Run.offer.Clear(); Horde.Clear(); Shots.Clear(); Tells.Clear(); Run.boss = null; Run.lull = 0; Waves.Begin(wave); if (Run.phase == "cards") Game.I.Enter("play"); return "wave " + wave; }
        public static string Spawn(string kind, int n = 1, float distance = 8) { int made = 0; for (int i = 0; i < n; i++) if (Waves.Extra(kind, Hero.I.Pos + Geo.FromYaw(Geo.Yaw(Hero.I.flatAim) + (i - (n - 1) * .5f) * 14) * (distance + i % 3))) made++; return made + " " + kind; }
        public static string Give(string weapon, int tier = 0, string left = null)
        {
            bool open = Settings.On("sandbox"); Settings.Find("sandbox").value = 1; Hero.I.mastery[Arsenal.Get(weapon).index] = Arsenal.MasterySteps[tier]; if (left != null) Hero.I.mastery[Arsenal.Get(left).index] = Arsenal.MasterySteps[tier]; Hero.I.Carry(weapon, left); Hero.I.RefillAll(); Settings.Find("sandbox").value = open ? 1 : 0; return weapon + " " + tier;
        }
        public static string Card(string id, int times = 1) { for (int i = 0; i < times; i++) Match.Give(id); return id + " " + Cards.RankOf(id); }
        // Small picture, no frame limit: soak runs go several times faster.
        public static string Fast(bool on = true) { Eye.width = on ? 480 : 1920; Eye.height = on ? 270 : 1080; Application.targetFrameRate = on ? 400 : 60; QualitySettings.vSyncCount = 0; return "fast " + on; }
        public static string Blind(bool on = true) { Cams.cam.enabled = !on; return "blind " + on; }          // no picture: long trials on a busy machine
        public static string Size(int w, int h) { Eye.width = w; Eye.height = h; return w + " x " + h; }
        // Another town, open or not: GameDev.Go port-des-cendres
        public static string Go(string town, string hero = "rook", string weapon = "carbine") { if (!Progress.P.towns.Contains(town)) Progress.P.towns.Add(town); Progress.P.town = town; Cmd.Start(hero, weapon); return "on the road to " + town; }
        public static string Memory() { return "meshes " + Resources.FindObjectsOfTypeAll<Mesh>().Length + ", textures " + Resources.FindObjectsOfTypeAll<Texture>().Length + ", materials " + Resources.FindObjectsOfTypeAll<Material>().Length + ", objects " + UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length + ", allocated " + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576 + " MB, graphics " + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576 + " MB, things " + Thing.All.Count; }
        public static string At(float x, float z, float yaw = 0) { var p = new Vector3(x, 0, z); p.y = Town.I.Height(p); if (Nav.Sample(p, out var q, 6)) p = q; Hero.I.Place(p); Hero.I.facing = Geo.FromYaw(yaw); Cams.Face(yaw); return p.ToString(); }
        public static string View(string v) { Cmd.SwitchView(v); return v; }
        public static string Boss(string what) { foreach (var f in Horde.alive) if (f is Dredge d) { d.Force(what); return what; } else if (f is Bloom m) { m.Force(what); return what; } return "no such boss"; }
        // What a shot at chest height meets first, all round the boss.
        public static string Lamp()
        {
            Foe b = null; foreach (var f in Horde.alive) if (f.kind.boss) b = f; if (!b) return "nobody"; var s = ""; foreach (float y in new[] { 1.35f, 1.7f }) foreach (int a in new[] { -60, -30, -10, 0, 10, 30, 60 }) { var from = b.Pos + Quaternion.Euler(0, a, 0) * b.transform.forward * 6 + Vector3.up * y; s += a + ":" + (Physics.Raycast(from, b.Chest - from, out var h, 12, Layer.Solid | 1 << Layer.Limb, QueryTriggerInteraction.Collide) ? h.collider.gameObject.layer == Layer.Limb ? Combat.LimbOf(h.collider) + "" : h.collider.name : "nothing") + "  "; }
            return s + " chest at " + (b.Chest - b.Pos).ToString("0.00");
        }
        // Nobody at the controls: a pad left on the desk moves the hero even in a window nobody sees.
        public static string Alone() { Controls.feed = new Feed { alone = true, device = "gamepad" }; return "alone"; }
        public static string Hook(bool on = true) { Rooftops.on = Launcher.lent = on; return "hook " + on; }
        public static string Fly(float yaw) { Hero.I.facing = Geo.FromYaw(yaw); return Hero.I.Hook(Geo.FromYaw(yaw)); }
        public static string Turn(float yaw) { Hero.I.facing = Geo.FromYaw(yaw); Cams.Face(yaw); return "turned"; }
        public static string Stand(float x, float y, float z, float tx, float ty, float tz) { Cams.stand = new Vector3(x, y, z); Cams.standAt = new Vector3(tx, ty, tz); return "standing"; }
        public static string Unstand() { Cams.stand = null; return "back"; }
        public static string Put(float x, float y, float z) { Hero.I.Place(new Vector3(x, y, z)); return "put"; }
        public static string Rewire() { AudioSettings.Reset(AudioSettings.GetConfiguration()); return "sound starts afresh"; }
        public static string Silent() { string r = ""; int on = 0; foreach (var a in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (a.isPlaying) on++; else if (a.loop && a.clip && a.volume > .01f) r += a.clip.name + " "; return on + " play, silent loops: " + r; }
        public static string God(bool on = true) { god = on; return "god " + on; }
        public static string Freeze(bool on = true) { Horde.frozen = on; return "frozen " + on; }
        public static string Quiet() { Match.Forget(); Waves.Stop(); Horde.Clear(); Shots.Clear(); Tells.Clear(); Run.lull = 0; return "quiet"; }

        // F2 gets on with it: starts, takes the first card, restarts. F5 next wave, F6 no damage, F7 foes stop, F8 everything unlocked. Editor and test builds only.
        public static void Keys()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return; var k = Keyboard.current; if (k == null || Bot.on || deaf) return;
            if (k.f2Key.wasPressedThisFrame) { if (Run.phase == "menu") Cmd.Start(Progress.P.hero, Progress.P.weapon); else if (Run.phase == "cards") Run.Pick(0); else if (Run.phase == "dead") Cmd.Restart(); else if (Run.phase == "won") Cmd.Resume(); }
            if (!Hero.I) return; if (k.f5Key.wasPressedThisFrame) Jump(Run.wave + 1); if (k.f6Key.wasPressedThisFrame) Ev.Note(God(!god), ""); if (k.f7Key.wasPressedThisFrame) Freeze(!Horde.frozen); if (k.f8Key.wasPressedThisFrame) Settings.Set("sandbox", 1 - Settings.Get("sandbox"));
        }

        // ---------- keeping count ----------
        static GameDev() { Ev.Shot += (a, b, c) => Happens(0); Ev.Blast += (a, b, c) => Happens(1); Ev.FoeDied += (a, b) => Happens(2); Ev.Voice += (a, b) => Happens(3); Ev.Fire += (a, b, c) => Happens(4); Ev.Swing += (a, b, c) => Happens(5); Ev.Broke += (a, b, c) => Happens(6); Ev.Pickup += (a, b) => Happens(7); Ev.Note += (a, b) => Happens(8); Ev.WaveStart += a => Happens(9); Ev.Impact += (a, b, c, d, e) => Happens(10); Ev.Tracer += (a, b, c) => Happens(11); Ev.HeroHurt += h => { if (h.force > 0) hitsTaken++; if (Run.wave > 0 && Run.wave < perWave.Length) perWave[Run.wave] += h.amount; }; Ev.Phase += p => { if (p == "play" && Run.time < 1) { hitsTaken = shots = clawed = clawLanded = slipped = climbed = 0; System.Array.Clear(perWave, 0, 16); worstHorde = Horde.spawnWorst = 0; slow = ""; } }; }
        public static void Fired(string weapon) { shots++; } public static void Dealt(Foe f, string weapon, float amount) { Trials.dealt += amount; }
        public static void Problem(string text) { problems.Add(Run.time.ToString("0") + "s " + text); Debug.LogWarning("game: " + text); }
        static readonly Dictionary<string, (float t, int frame, Vector3 at)> began = new Dictionary<string, (float, int, Vector3)>(); static readonly Dictionary<string, (float s, float m)> took = new Dictionary<string, (float, float)>();
        public static void Began(string what) { if (Hero.I) began[what] = (Time.time, Time.frameCount, Hero.I.Pos); } public static void Ended(string what) { if (began.TryGetValue(what, out var b)) took[what] = (Time.time - b.t, Geo.FlatDistance(b.at, Hero.I.Pos)); }
        public static void Measure(float dt) { if (Run.time > 3) worstHorde = Mathf.Max(worstHorde, Horde.millis); if (sampling) Sample(dt); }
        static Unity.Profiling.ProfilerRecorder garbage, frame; public static long worstGarbage, sumGarbage; public static int frames, over; static float topHorde; public static float sumHorde;
        static bool askedGarbage;                                                    // a release build has no such counter: ask once
        public static void LateMeasure() { if (!askedGarbage) { askedGarbage = true; garbage = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame"); } if (Run.phase != "play") return; frames++; long g = garbage.Valid ? garbage.LastValue : 0; sumGarbage += g; sumHorde += Horde.millis; if (Horde.millis > 2) over++; topHorde = Mathf.Max(topHorde, Horde.millis); if (g > worstGarbage) worstGarbage = g; }
        // Main-thread milliseconds the engine spends on walking the crowd (paths, avoidance), averaged over the last frames.
        static readonly List<(string name, Unity.Profiling.ProfilerRecorder rec)> walkers = new List<(string, Unity.Profiling.ProfilerRecorder)>();
        public static string NavCost()
        {
            if (walkers.Count == 0)
            {
                var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
                foreach (var h in all) { var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (d.Name.Contains("NavMesh") || d.Name.Contains("Crowd") || d.Name == "Physics.SyncTransforms" || d.Name.Contains("Game.Update")) walkers.Add((d.Name, new Unity.Profiling.ProfilerRecorder(h, 120, Unity.Profiling.ProfilerRecorderOptions.Default | Unity.Profiling.ProfilerRecorderOptions.StartImmediately))); }
                return "listening to " + walkers.Count;
            }
            var b = new StringBuilder(); foreach (var (name, rec) in walkers) { double sum = 0; int n = rec.Count; for (int i = 0; i < n; i++) sum += rec.GetSample(i).Value; if (n > 0 && sum / n > 5000) b.AppendLine(name + " " + (sum / n / 1e6).ToString("0.000") + " ms"); } return b.ToString();
        }

        // Averages since the last call: cost of the horde, garbage a frame.
        public static string Cost() { string s = "horde " + (sumHorde / Mathf.Max(1, frames)).ToString("0.00") + " ms on average, worst " + topHorde.ToString("0.00") + ", over 2 ms in " + over + " frames, garbage " + sumGarbage / Mathf.Max(1, frames) + " bytes a frame, worst " + worstGarbage + ", " + frames + " frames, alive " + Horde.alive.Count; worstGarbage = sumGarbage = 0; frames = over = 0; sumHorde = topHorde = 0; return s; }

        // ---------- feel ----------
        struct Point { public float t, v, x, z, cam, fov; public bool push; }
        static bool sampling; static readonly List<Point> points = new List<Point>(2000); static float sampleT; public static string report = "";
        static void Sample(float dt) { sampleT += dt; var h = Hero.I; points.Add(new Point { t = sampleT, v = Geo.Flat(h.velocity).magnitude, x = h.Pos.x, z = h.Pos.z, cam = Vector3.Distance(Cams.cam.transform.position, h.Pos + Vector3.up * 1.5f), fov = Cams.cam.fieldOfView, push = Controls.move.sqrMagnitude > .01f }); }

        // Runs, stops, turns back, dodges and switches view on its own, then leaves the numbers in report.
        public static string Feel(string view = "top") { Game.I.StartCoroutine(FeelRun(view)); return "measuring"; }
        static IEnumerator FeelRun(string view)
        {
            report = ""; var feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Start("rook", "carbine", view); yield return null; Run.lull = 0; Horde.Clear(); god = true; var say = new StringBuilder(); yield return new WaitForSeconds(.5f);
            IEnumerator Record(float seconds) { points.Clear(); sampleT = 0; sampling = true; yield return new WaitForSeconds(seconds); sampling = false; }
            float yaw = OpenWay(); feed.move = Stick(yaw); points.Clear(); yield return Record(.7f); float top = Hero.I.stats.speed; int first = points.FindIndex(p => p.v > .05f), press = points.FindIndex(p => p.push); say.AppendLine("press to motion: " + (first - press) + " frames; first-frame speed " + points[Mathf.Max(0, first)].v.ToString("0.00") + " m/s");
            say.AppendLine("to 95% of top speed (" + top.ToString("0.0") + "): " + Until(p => p.v > top * .95f, points[press].t - Time.deltaTime).ToString("0.000") + " s");
            feed.move = Vector2.zero; yield return Record(.6f); var last = points[points.Count - 1]; say.AppendLine("to a stop: " + Until(p => p.v < .1f, 0).ToString("0.000") + " s, sliding " + Vector2.Distance(new Vector2(points[0].x, points[0].z), new Vector2(last.x, last.z)).ToString("0.00") + " m");
            feed.move = Stick(yaw + 180); yield return new WaitForSeconds(.5f); feed.move = Stick(yaw); yield return Record(.5f); say.AppendLine("full turn back to 95%: " + Until(p => p.v > top * .95f && (Hero.I.Pos.x - p.x) * Geo.FromYaw(yaw).x >= -.01f, .0f).ToString("0.000") + " s");
            feed.move = Vector2.zero; yield return new WaitForSeconds(1.6f); Hero.I.Place(Town.I.start); yield return null; feed.move = Stick(OpenWay()); yield return new WaitForSeconds(.2f); feed.Hold(Do.Dodge, true); yield return null; yield return null; feed.Hold(Do.Dodge, false); yield return Record(.7f); if (took.TryGetValue("dodge", out var d)) say.AppendLine("dodge: " + d.m.ToString("0.00") + " m in " + d.s.ToString("0.000") + " s");
            feed.move = Vector2.zero; yield return new WaitForSeconds(.4f); Cmd.SwitchView(""); yield return Record(1.2f); float jump = 0; for (int i = 1; i < points.Count; i++) jump = Mathf.Max(jump, Mathf.Abs(points[i].cam - points[i - 1].cam)); float end = points[points.Count - 1].cam; say.AppendLine("view switch settles in " + Until(p => Mathf.Abs(p.cam - end) < .3f, 0).ToString("0.00") + " s, largest step " + jump.ToString("0.00") + " m a frame");
            Controls.feed = null; god = false; report = say.ToString(); Debug.Log("feel " + view + "\n" + report);
        }
        static float Until(System.Predicate<Point> yes, float from) { int i = points.FindIndex(yes); return i < 0 ? -1 : points[i].t - from; }
        static float OpenWay() { float best = 0, far = 0; for (int i = 0; i < 24; i++) { float d = 0; while (d < 14 && Nav.Straight(Hero.I.Pos, Hero.I.Pos + Geo.FromYaw(i * 15) * (d + 1))) d++; if (d > far) { far = d; best = i * 15; } } return best; }
        static Vector2 Stick(float yaw) { var w = Geo.FromYaw(yaw); var f = Cams.Forward; return new Vector2(w.x * f.z - w.z * f.x, w.x * f.x + w.z * f.z); }

        // ---------- film strips: n stills, every so many frames, in Captures ----------
        public static string Strip(string name, int n, int every) { Game.I.StartCoroutine(Film(name, n, every)); return "rolling"; }
        static IEnumerator Film(string name, int n, int every) { for (int i = 0; i < n; i++) { Eye.file = "Captures/" + name + i.ToString("00") + ".jpg"; for (int k = 0; k < every; k++) yield return null; } }

        public static string Foes()
        {
            var b = new StringBuilder(); foreach (var f in Horde.alive) { var a = f.GetComponent<UnityEngine.AI.NavMeshAgent>(); b.AppendLine(f.kind.id + " " + f.mind + (f.token ? " turn" : "") + (f.awake ? "" : " unaware") + " " + f.health.ToString("0") + " at " + f.Pos.ToString("0.0") + " " + Geo.FlatDistance(f.Pos, Hero.I.Pos).ToString("0.0") + " m, v " + a.velocity.magnitude.ToString("0.0") + "/" + a.speed.ToString("0.0") + " path " + a.pathStatus + " " + a.hasPath + " mesh " + a.isOnNavMesh); }
            return b.ToString();
        }

        // The light version: threads, triangles, draws, over the last 60 frames. Costs nothing itself.
        static readonly string[] counts = { "Triangles Count", "Draw Calls Count", "SetPass Calls Count", "Shadow Casters Count", "Visible Skinned Meshes Count" }; static Unity.Profiling.ProfilerRecorder[] counting;
        public static string Times()
        {
            if (counting == null) { counting = new Unity.Profiling.ProfilerRecorder[counts.Length]; for (int i = 0; i < counts.Length; i++) counting[i] = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, counts[i], 60); return "again in a second"; }
            UnityEngine.FrameTimingManager.CaptureFrameTimings(); uint n = UnityEngine.FrameTimingManager.GetLatestTimings(60, timings); var cpu = new List<double>(); double main = 0, render = 0, gpu = 0; for (int i = 0; i < n; i++) { cpu.Add(timings[i].cpuFrameTime); main += timings[i].cpuMainThreadFrameTime; render += timings[i].cpuRenderThreadFrameTime; gpu += timings[i].gpuFrameTime; }
            if (n == 0) return "no timings"; cpu.Sort(); var b = new StringBuilder("median frame " + cpu[(int)n / 2].ToString("0.0") + " best " + cpu[(int)n / 10].ToString("0.0") + " main " + (main / n).ToString("0.0") + " render " + (render / n).ToString("0.0") + " gpu " + (gpu / n).ToString("0.0") + " alive " + Horde.alive.Count); for (int i = 0; i < counts.Length; i++) b.Append(", " + counts[i].Replace(" Count", "") + " " + counting[i].LastValue); return b.ToString();
        }

        // Where a frame goes: threads first, then the dearest things on the main thread. Call once to listen, again some seconds later for the answer.
        static readonly List<(string name, Unity.Profiling.ProfilerRecorder rec)> all = new List<(string, Unity.Profiling.ProfilerRecorder)>(); static readonly UnityEngine.FrameTiming[] timings = new UnityEngine.FrameTiming[60];
        // A long frame says where it went, once: to hunt the stalls of the finished app.
        static double lateAt; static int hitches, gcs; static string heavy = ""; static int happened; static double lapAt;
        static readonly string[] happenings = { "shot", "blast", "death", "voice", "fire", "swing", "broke", "pickup", "note", "wave", "impact", "tracer" };
        static void Happens(int what) { happened |= 1 << what; }
        static string Happened() { string s = ""; for (int i = 0; i < happenings.Length; i++) if ((happened >> i & 1) != 0) s += happenings[i] + " "; return s; }
        // Around a whole method, first line of it: using var _ = GameDev.Within("rubble");
        public readonly struct Part : System.IDisposable { readonly string name; public Part(string n) { name = n; Lap("others till ", n); } public void Dispose() { Lap(name); } }
        public static Part Within(string name) { return new Part(name); }
        // Between two parts of a frame: a part of more than 25 ms is written down.
        public static void Lap(string what, string more = "") { double now = Time.realtimeSinceStartupAsDouble; if (now - lapAt > .025) heavy += what + more + " " + ((now - lapAt) * 1000).ToString("0") + " "; lapAt = now; }
        public static void Watch()
        {
            float dt = Time.unscaledDeltaTime; int g = System.GC.CollectionCount(0); if (dt > .1f && hitches < 60 && Run.phase != "loading" && Run.phase != "boot" && Time.frameCount > 5) { hitches++; UnityEngine.FrameTimingManager.CaptureFrameTimings(); uint n = UnityEngine.FrameTimingManager.GetLatestTimings(1, timings); Debug.Log("HITCH " + (dt * 1000).ToString("0") + " ms in " + Run.phase + " wave " + Run.wave + " at " + Run.time.ToString("0.0") + " s, scripts before it " + (lateAt * 1000).ToString("0") + " ms, collections " + (g - gcs) + ", alive " + Horde.alive.Count + (n > 0 ? ", main " + timings[0].cpuMainThreadFrameTime.ToString("0") + " render " + timings[0].cpuRenderThreadFrameTime.ToString("0") + " wait " + timings[0].cpuMainThreadPresentWaitTime.ToString("0") : "") + ", in it: " + heavy + "| " + Happened()); } if (heavy != "") heavy = ""; happened = 0; lapAt = Time.realtimeSinceStartupAsDouble;
            gcs = g; began0 = Time.realtimeSinceStartupAsDouble;
        }
        static double began0; public static void Watched() { lateAt = Time.realtimeSinceStartupAsDouble - began0; }
        public static string Frame()
        {
            if (all.Count == 0)
            {
                var l = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>(); Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(l);
                foreach (var h in l) { var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h); if (d.UnitType == Unity.Profiling.ProfilerMarkerDataUnit.TimeNanoseconds && !d.Name.Contains("Editor") && !d.Name.Contains("Idle") && !d.Name.Contains("WaitFor")) all.Add((d.Name, new Unity.Profiling.ProfilerRecorder(h, 60, Unity.Profiling.ProfilerRecorderOptions.StartImmediately | Unity.Profiling.ProfilerRecorderOptions.WrapAroundWhenCapacityReached | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame | Unity.Profiling.ProfilerRecorderOptions.CollectOnlyOnCurrentThread))); } return "listening to " + all.Count;
            }
            var b = new StringBuilder(); UnityEngine.FrameTimingManager.CaptureFrameTimings(); uint n = UnityEngine.FrameTimingManager.GetLatestTimings(60, timings); double cpu = 0, main = 0, render = 0, gpu = 0; for (int i = 0; i < n; i++) { cpu += timings[i].cpuFrameTime; main += timings[i].cpuMainThreadFrameTime; render += timings[i].cpuRenderThreadFrameTime; gpu += timings[i].gpuFrameTime; }
            n = System.Math.Max(1, n); b.AppendLine("frame " + (cpu / n).ToString("0.0") + " ms, main " + (main / n).ToString("0.0") + ", render " + (render / n).ToString("0.0") + ", gpu " + (gpu / n).ToString("0.0") + ", alive " + Horde.alive.Count);
            var costs = new List<(double ms, string name)>(); foreach (var (name, rec) in all) { int c = rec.Count; double sum = 0; for (int i = 0; i < c; i++) sum += rec.GetSample(i).Value; if (c > 0) costs.Add((sum / c / 1e6, name)); rec.Dispose(); } all.Clear();
            costs.Sort((x, y) => y.ms.CompareTo(x.ms)); for (int i = 0; i < Mathf.Min(48, costs.Count); i++) b.Append(costs[i].name + " " + costs[i].ms.ToString("0.00") + (i % 3 == 2 ? "\n" : " | ")); return b.ToString();
        }

        public static string State()
        {
            var h = Hero.I; return Run.phase + " wave " + Run.wave + " left " + Run.foesLeft + "/" + Run.foesTotal + " alive " + Horde.alive.Count + " health " + Run.health.ToString("0") + " kills " + Run.kills + " time " + Run.time.ToString("0") + " lull " + Run.lull.ToString("0.0") + " view " + Run.view + " at " + (h ? h.Pos.ToString("0.0") : "-") + " horde " + Horde.millis.ToString("0.00") + " ms (worst " + worstHorde.ToString("0.00") + ") hits " + hitsTaken + " claws " + clawLanded + "/" + clawed + " slipped " + slipped + " climbed " + climbed + " errors " + Bot.errors + " " + Bot.lastError + " spawn " + Horde.spawnWorst.ToString("0.0") + " slow [" + slow + "] problems " + problems.Count + (problems.Count > 0 ? " " + problems[problems.Count - 1] : "") + " | " + Bot.lastLine;
        }
    }
}

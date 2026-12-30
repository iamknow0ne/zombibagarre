using System.Collections.Generic;
using UnityEngine;

// Which cars of the town can be driven, and where they wait. Watches the game from outside, so nothing has to call it when a night begins.
// The parked cars wear the same bodywork as the ones that drive. A few of them have their keys: their indicators blink, which is how they are found from either camera.
namespace ZB.Play
{
    [DefaultExecutionOrder(50)]
    public sealed class Garage : MonoBehaviour
    {
        // The whole of the driving hangs on this, like the roofs on Rooftops.on. On for the Mac ("-zbnodrive" leaves it out), off in the browser until it has been tried there.
#if ZB_WEB
        public static bool on = false;
#else
        public static bool on = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zbnodrive") < 0;
#endif
        public static Garage I; Hero seen; Town dressed; Car near; float nearFor, checkAt, tipped; readonly List<GameObject> hidden = new List<GameObject>(); static readonly Dictionary<string, (Mesh mesh, Material[] mats)> still = new Dictionary<string, (Mesh, Material[])>();
        // the town's own models and what stands in for them
        static readonly (string town, string ours)[] same = { ("berline", "saloon"), ("fourgon", "van") };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (on) Game.Loading.Add(Warm); if (I) return; I = new GameObject("garage").AddComponent<Garage>(); DontDestroyOnLoad(I.gameObject); }

        // Whatever is drawn for the first time costs a pause, up to three quarters of a second for a first crash. So everything is shown once behind the loading page: each car near and far with its lamps,
        // marks, dents and smoke, and the pieces that things break into.
        static System.Collections.IEnumerator Warm()
        {
            var lens = Cams.cam.transform; foreach (var k in CarKind.All)
            {
                Cams.ForgetDrift(); Cams.Drift(.02f); var c = Car.Create(k.id, lens.position + Geo.Flat(lens.forward).normalized * 8 + Vector3.down * 1.4f, Geo.Yaw(lens.forward) + 150, Car.Paints[1]); if (!c) continue; yield return null; var show = c.Rehearse(); while (show.MoveNext()) { Cams.Drift(.005f); yield return null; } Destroy(c.gameObject); yield return null;
            }
            var b = new Bounds(lens.position + lens.forward * 7, Vector3.one); foreach (Surf s in System.Enum.GetValues(typeof(Surf))) { Rubble.Chunks(b, Vector3.up, s, 3); yield return null; } Rubble.Glass(b, Vector3.up, 6); for (int i = 0; i < 12; i++) { Cams.Drift(.005f); yield return null; } Rubble.Tidy(); Fx.Clear();
        }

        void Update()
        { using var part_ = GameDev.Within("garage");
            if (!on) { if (Car.all.Count > 0 && !(Hero.I && Hero.I.Riding)) Clear(); seen = null; return; }
            if (Town.I && Game.Ready && dressed != Town.I) { dressed = Town.I; Dress(); } if (Hero.I != seen) { seen = Hero.I; Clear(); if (seen) Open(); }
            if (Run.phase != "play" || !Hero.I) return; float dt = Time.deltaTime; if (dt <= 0) return; bool check = Time.time > checkAt; if (check) checkAt = Time.time + .3f; for (int i = Car.all.Count - 1; i >= 0; i--) { var c = Car.all[i]; if (!c) continue; if (check) c.Detail(c.driven || Geo.FlatDistance(c.Pos, Cams.cam.transform.position) < 26); if (!c.driven && !c.wrecked) c.Coast(dt); }
        }

        // The town opens what hides the hero from the lens; a car needs a wider gap, and leaves that thin out altogether. After Game's own LateUpdate.
        static readonly int HeroId = Shader.PropertyToID("_ZBHero");
        void LateUpdate() { using var part_ = GameDev.Within("garage late"); var h = Hero.I; if (h && h.Riding && Run.view == View.Shoulder && Run.phase != "menu") { var p = h.car.Pos; Shader.SetGlobalVector(HeroId, new Vector4(p.x, p.y + 1.1f, p.z, 3)); } }

        // ---------- the prompt: hooked into Match.Tick, before the shops and the people ----------
        public static bool Tick(float dt)
        {
            var h = Hero.I; if (!on || !I || !h || !h.Alive || h.Hooking || h.OnRoof) return false; if (h.Riding) { I.nearFor += dt; Run.hint = h.car.fuel <= 0 ? Key("getout") + " Tank empty, get out||Réservoir vide, descendez" : I.nearFor < 5 || Run.device == "touch" || h.car.stage >= 3 ? Key("getout") + " Get out||Descendre" : ""; return true; }
            I.near = null; float best = 1.25f; foreach (var c in Car.all) { if (!c.Runs || c.driven) continue; var o = c.transform.InverseTransformPoint(h.Pos); var half = c.Half; float dx = Mathf.Max(0, Mathf.Abs(o.x) - half.x), dz = Mathf.Max(0, Mathf.Abs(o.z) - half.z), d = Mathf.Sqrt(dx * dx + dz * dz); if (d < best && Mathf.Abs(o.y) < 1.3f) { best = d; I.near = c; } }
            if (!I.near) return false; Teach(); I.nearFor = 0; Run.hint = Key("car") + " Drive||Conduire"; if (Controls.Take(Do.Interact, .2f)) { h.Board(I.near); Run.hint = ""; } return true;
        }

        // The first time he stands beside a car that runs: what one has to know, once and never again.
        static void Teach() { if (Bot.on || Progress.CountOf("tip.car") > 0) return; Progress.AddCount("tip.car", 1); Lesson(); }
        public static void Lesson()
        {
            bool touch = Run.device == "touch"; string go = Controls.Prompt(Do.Interact), brake = Controls.Prompt(Do.Dodge);
            Ev.Note("The keys are in it||Les clés sont dessus", touch ? "Tap the car to drive. Run them down, but fuel is short.||Touchez la voiture pour conduire. Foncez dedans, mais l’essence est rare." : go + " to drive and to get out, " + brake + " for the handbrake. Run them down, but fuel is short.||" + go + " pour conduire et pour descendre, " + brake + " pour le frein à main. Foncez dedans, mais l’essence est rare.");
        }
        // On touch the prompt is the button, so it carries a picture; elsewhere the key that does it.
        static string Key(string picture) { return Run.device == "touch" ? "{" + picture + "}" : "{use}"; }

        // ---------- parked cars in our bodywork ----------
        public static (Mesh mesh, Material[] mats) Still(string id)
        {
            if (still.TryGetValue(id, out var s) && s.mesh) return s; var p = Resources.Load<GameObject>("Drive/" + id); if (!p) return default; var far = p.transform.Find("far"); var src = far.GetComponent<MeshFilter>().sharedMesh; var q = Quaternion.Euler(0, 90, 0) * far.localRotation; var m = Instantiate(src); m.name = id + " parked"; var v = m.vertices; var n = m.normals; var t = m.tangents;
            for (int i = 0; i < v.Length; i++) { v[i] = q * Vector3.Scale(v[i], far.localScale); n[i] = q * n[i]; if (t.Length > 0) { var x = q * (Vector3)t[i]; t[i] = new Vector4(x.x, x.y, x.z, t[i].w); } } m.vertices = v; m.normals = n; if (t.Length > 0) m.tangents = t; m.RecalculateBounds(); return still[id] = (m, far.GetComponent<MeshRenderer>().sharedMaterials);
        }
        static readonly Dictionary<string, Material> dyed = new Dictionary<string, Material>();
        void Dress()
        {
            foreach (var t in Thing.All)
            {
                if (!t) continue; foreach (var (town, ours) in same)
                {
                    if (t.name != "car " + town) continue; var s = Still(ours); if (!s.mesh) continue; var r = t.GetComponent<MeshRenderer>(); var ms = (Material[])s.mats.Clone(); bool burnt = !t.Alive; int colour = Colour(t.transform.position); for (int i = 0; i < ms.Length; i++) if (burnt) ms[i] = Kit.Mat(ms[i].name.StartsWith("vitre") ? "vitre_auto_brisee" : "carcasse"); else if (ms[i].name.EndsWith("_paint")) ms[i] = Dyed(ms[i], colour); t.GetComponent<MeshFilter>().sharedMesh = s.mesh; r.sharedMaterials = ms;
                }
            }
        }
        static int Colour(Vector3 p) { return Mathf.Abs((int)(p.x * 7.3f + p.z * 3.1f)) % Car.Paints.Length; }
        static Material Dyed(Material m, int colour) { string k = m.name + colour; if (dyed.TryGetValue(k, out var d) && d) return d; d = new Material(m) { name = m.name }; d.SetColor("_BaseColor", Car.Paints[colour]); return dyed[k] = d; }

        // ---------- a new night ----------
        void Clear() { foreach (var c in new List<Car>(Car.all)) if (c) { c.gameObject.SetActive(false); Destroy(c.gameObject); } foreach (var g in hidden) if (g) g.SetActive(true); hidden.Clear(); near = null; }

        // Takes a few parked cars with room to pull out, the first not far from the start, the others well apart.
        void Open()
        {
            var free = new List<(Thing t, string ours, float d)>(); foreach (var t in Thing.All) { if (!t || !t.Alive || !t.gameObject.activeInHierarchy) continue; foreach (var (town, ours) in same) if (t.name == "car " + town && Resources.Load<GameObject>("Drive/" + ours) && Vector3.Angle(t.transform.up, Vector3.up) < 8) free.Add((t, ours, Geo.FlatDistance(t.transform.position, seen.Pos))); }
            free.Sort((a, b) => a.d.CompareTo(b.d)); var used = new List<Vector3>(); var wanted = new List<string>(Wanted); foreach (var f in free)
            {
                if (wanted.Count == 0) break; var at = f.t.transform.position; if (f.d < 7 || used.Exists(u => Geo.FlatDistance(u, at) < 30)) continue; float yaw = f.t.transform.eulerAngles.y + 90; f.t.gameObject.SetActive(false); Physics.SyncTransforms(); Car made = null;
                for (int i = 0; i < wanted.Count && !made; i++) { string id = wanted[i]; if (f.ours != (id == "van" || id == "lorry" ? "van" : "saloon") || id == "lorry" && f.d < 40 || !Room(at, yaw, id == "lorry" ? 2.6f : 2.1f, id == "lorry" ? .98f : .8f)) continue; made = Car.Create(id, at, yaw, Car.Paints[Colour(at)]); if (made) wanted.RemoveAt(i); }
                if (!made) { f.t.gameObject.SetActive(true); continue; } made.hazards = true; hidden.Add(f.t.gameObject); used.Add(at);
            }
        }
        // One of each where the town has room for it, and two more ordinary ones.
        static readonly string[] Wanted = { "saloon", "van", "patrol", "lorry", "saloon", "van" };
        // Something to drive into: three metres clear ahead or behind, or a lane beside it.
        static bool Room(Vector3 at, float yaw, float half, float wide)
        {
            var q = Quaternion.Euler(0, yaw, 0); bool Free(Vector3 o, Vector3 half) { return !Physics.CheckBox(at + q * o + Vector3.up * .95f, half, q, Layer.Solid & ~(1 << Layer.Ground), QueryTriggerInteraction.Ignore); }
            if (!Free(Vector3.zero, new Vector3(wide, .35f, half))) return false; float o_ = half - 2.1f; return Free(new Vector3(0, 0, 4 + o_), new Vector3(wide + .1f, .35f, 1.6f)) || Free(new Vector3(2, 0, 1), new Vector3(1, .35f, 3)) && Free(new Vector3(0, 0, 2.9f), new Vector3(.9f, .35f, .5f)) || Free(new Vector3(-2, 0, 1), new Vector3(1, .35f, 3)) && Free(new Vector3(0, 0, 2.9f), new Vector3(.9f, .35f, .5f));
        }
    }
}

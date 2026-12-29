using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine; using UnityEngine.UIElements;

// Workbench for the interface: made-up fights, stills at any size, and photographs of the real models for portraits and icons.
// Nothing here runs unless it is called (UiDev.Start() from Tools/zb.py cs).
namespace ZB.Ui
{
    public class UiDev : MonoBehaviour
    {
        public static Texture2D Backdrop;                   // a picture behind the interface instead of the camera
        public static Vector2? Mouse;                       // pretend cursor, 0..1 from the top left
        public static string done = "";
        static UiDev it; static RenderTexture rt;

        static UiDev It { get { if (!it) { it = new GameObject("ui workbench").AddComponent<UiDev>(); DontDestroyOnLoad(it.gameObject); } return it; } }

        public static void Later(System.Action a, float s = .1f) { It.StartCoroutine(It.Wait(a, s)); }
        IEnumerator Wait(System.Action a, float s) { yield return new WaitForSecondsRealtime(s); a(); }
        // opens the dossier ("group") or the settings ("settings") at a given tab
        public static void Open(string what, string tab) { if (what == "group") DossierPage.group = tab; else SettingsPage.group = tab; }

        // Chooses what bears these words, as a click does.
        public static string Click(string words)
        {
            foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) foreach (var l in d.rootVisualElement.Query<Label>().ToList()) { if (!l.text.ToLower().Contains(words.Replace('_', ' ').ToLower())) continue; VisualElement e = l; while (e != null && !(e.userData is Choice)) e = e.parent; if (e == null) continue; ((Choice)e.userData).act?.Invoke(); return "chose " + l.text; } return "nothing says that";
        }
        // What stands in the corner for messages: size, place, visibility.
        public static string Slips()
        {
            string r = ""; foreach (var d in FindObjectsByType<UIDocument>(FindObjectsSortMode.None)) d.rootVisualElement?.Query(className: "slips").ForEach(e => { r += e.worldBound + " " + e.resolvedStyle.opacity + " " + e.resolvedStyle.display + " " + e.childCount; foreach (var c in e.Children()) { r += "\n  clip " + c.worldBound + " h " + c.resolvedStyle.height + " o " + c.resolvedStyle.opacity; foreach (var k in c.Children()) r += "\n    " + k.worldBound + " " + string.Join(",", k.GetClasses()) + " pic " + k.resolvedStyle.backgroundImage.texture; } }); return r;
        }

        // ---------- made-up night ----------
        public static void Fight(View view = View.Top, string right = "carbine", string left = null)
        {
            Run.view = view; Run.wave = 7; Run.waves = 32; Run.foesLeft = 23; Run.foesTotal = 41; Run.kills = 312; Run.score = 48250; Run.streak = 14; Run.level = 7; Run.xp = 420; Run.xpNext = 900; Run.time = 1086;
            Run.health = 64; Run.healthMax = 100; Run.armour = 32; Run.armourMax = 60; Run.focus = .7f; Run.dodge = .55f; Run.lull = 0; Run.throwables = 3; Run.throwable = "frag"; Run.aiming = false; Run.hint = "{use} prompt.crate";
            Run.right = new Slot { id = right, ammo = right == "katana" ? 1 : 17, magazine = right == "katana" ? 1 : 24 }; Run.left = left == null ? null : new Slot { id = left, ammo = 1, magazine = 6, reload = .6f }; if (!Run.heroBody) Run.heroBody = Make.Hero("rook");
            Run.effects.Clear(); Run.effects.Add(("overdrive", 8, 12)); Run.effects.Add(("double", 4, 15)); Run.boss = null; Run.bossMax = 0; Run.foeSpots.Clear(); var r = new System.Random(4); for (int i = 0; i < 23; i++) Run.foeSpots.Add(Quaternion.Euler(0, r.Next(360), 0) * Vector3.forward * r.Next(6, 36));
            Run.owned.Clear(); foreach (var (id, icon, rank) in new[] { ("damage", "rounds", 2), ("incendiary", "flame", 1), ("health", "heart", 3), ("reload", "reload", 1), ("executioner", "skull", 1) }) Run.owned.Add(new Card { id = id, name = id, icon = icon, rank = rank, max = 4 });
            Sample.Offer(1); Run.Pick = n => { Run.phase = "play"; }; Cmd.Resume = () => Run.phase = "play"; Cmd.Quit = () => Run.phase = "menu"; Cmd.Pause = () => Run.phase = "pause"; Cmd.SwitchView = v => Run.view = v == "top" ? View.Top : View.Shoulder; Run.phase = "play";
        }
        public static void Warden() { Run.boss = Make.Foe("warden", 1); Run.boss.transform.position = new Vector3(0, 0, 9); Run.bossMax = 1950; Run.bossHealth = 1190; Run.bossName = "warden"; Run.bossPhase = 1; Ev.BossStart(Run.boss); }
        // one busy moment: hits, a wound, a pickup, a note
        public static void Busy()
        {
            var cam = Camera.main.transform; Vector3 At(float x, float y, float d) => Camera.main.ViewportToWorldPoint(new Vector3(x, y, d)); var hero = Run.heroBody;
            Ev.FoeHit(null, new Hit { amount = 38, point = At(.62f, .62f, 12), weapon = "carbine", by = hero }); Ev.FoeHit(null, new Hit { amount = 25, point = At(.58f, .55f, 12), weapon = "carbine", by = hero }); Ev.FoeHit(hero, new Hit { amount = 146, crit = true, killing = true, point = At(.40f, .66f, 12), weapon = "carbine", by = hero }); Ev.FoeDied(null, new Hit { weapon = "carbine", crit = true });
            Ev.HeroHurt(new Hit { amount = 14, dir = Quaternion.Euler(0, 40, 0) * Vector3.forward }); Ev.Pickup("health", Vector3.zero); Ev.Pickup("grenade", Vector3.zero); Ev.Note("surv.learned", "skill.quickstep.t"); Ev.Note("pick.ammo", "load.tip.4");
        }

        // ---------- stills ----------
        public static bool Live;                            // show what the main camera sees behind the interface
        // The running game exactly as a player would see it, HUD and all, from a windowless editor:  UiDev.Frame("Captures/x.jpg")
        public static void Frame(string file) { Live = true; Backdrop = null; UiRoot.Rebuild(); Shot(file, Eye.width, Eye.height, 1, .25f); }

        public static void Sized(string file, int w, int h, float dense) { Live = true; Backdrop = null; Eye.width = Mathf.RoundToInt(w * dense); Eye.height = Mathf.RoundToInt(h * dense); Run.device = w < 1000 ? "touch" : "keyboard"; UiRoot.Rebuild(); Shot(file, w, h, dense, .6f); }
        // The interface at w x h points, drawn `dense` times finer, over `Backdrop` (or the camera), written as a JPEG.
        public static void Shot(string file, int w, int h, float dense = 1, float wait = .5f) { done = ""; It.StartCoroutine(It.Take(file, w, h, dense, wait)); }
        IEnumerator Take(string file, int w, int h, float dense, float wait)
        {
            int W = Mathf.RoundToInt(w * dense), H = Mathf.RoundToInt(h * dense); var ps = UiRoot.I.doc.panelSettings;
            if (!rt || rt.width != W || rt.height != H) { if (rt) rt.Release(); rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create(); }
            ps.targetTexture = rt; ps.clearColor = true; ps.colorClearValue = Color.black; UiRoot.dense = dense; UiRoot.force = new Vector2Int(W, H); yield return new WaitForSecondsRealtime(wait); yield return null; yield return null;
            var old = RenderTexture.active; RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); RenderTexture.active = old;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))); File.WriteAllBytes(file, t.EncodeToJPG(91)); Destroy(t); done = file;
        }

        public static void Behind(string imageFile)
        {
            if (string.IsNullOrEmpty(imageFile)) Backdrop = null; else { Backdrop = new Texture2D(2, 2, TextureFormat.RGB24, true); Backdrop.LoadImage(File.ReadAllBytes(imageFile)); } UiRoot.Rebuild();
        }

        // ---------- photographs of the real models ----------
        // Survivors and infected from Make.Hero and Make.Foe, weapons from Make.Weapon, lit like identity photographs on a dark wall.
        // Writes PNGs into Assets/ZB/Resources/Ui/Photos (hero_rook.png, foe_walker.png, gun_carbine.png ...). Dossier and pages take them over the paintings.
        public static void RenderPortraits(int size = 1024) { done = ""; It.StartCoroutine(It.Photograph(size, null, null)); }
        // The same studio for any model: give it an object, a name and how much of it to frame (0 whole, 1 head and shoulders).
        public static void Photograph(GameObject model, string name, float close, int size = 1024) { done = ""; It.StartCoroutine(It.Photograph(size, model, name, close)); }

#if UNITY_EDITOR
        // Until the cast arrives: the same studio, with any prefab of the project. "Assets/x.prefab|foe_walker|1"
        public static IEnumerator Prefab(string job)
        {
            var a = job.Split('|'); var p = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(a[0].Replace("%20", " ")); var g = Instantiate(p); g.name = a[1]; Dress(g); if (a.Length > 3) g.transform.localScale = Vector3.one * float.Parse(a[3], System.Globalization.CultureInfo.InvariantCulture); done = ""; yield return It.Photograph(1024, g, a[1], float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture));
        }
#endif
#if UNITY_EDITOR
        // Store prefabs come with old materials: the same pictures on this pipeline's own shader.
        static void Dress(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>())
            {
                var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++)
                {
                    if (!ms[i]) continue; var o = ms[i]; var m = new Material(Shader.Find("HDRP/Lit")); var so = new UnityEditor.SerializedObject(o); Texture Find(params string[] names) { foreach (var n in names) { var env = so.FindProperty("m_SavedProperties.m_TexEnvs"); for (int k = 0; k < env.arraySize; k++) { var e = env.GetArrayElementAtIndex(k); if (e.FindPropertyRelative("first").stringValue == n) { var t = e.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture; if (t) return t; } } } return null; }
                    var c = Find("_MainTex", "_BaseMap", "_BaseColorMap", "_Albedo"); var b = Find("_BumpMap", "_NormalMap", "_Normal"); if (c) m.SetTexture("_BaseColorMap", c); if (b) { m.SetTexture("_NormalMap", b); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_NORMALMAP_TANGENT_SPACE"); } m.SetFloat("_Smoothness", .52f); ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
        }
#endif
        // Faces of the living, to cast somebody: "worker,nurse" into Captures/faces.
        public static void Faces(string looks) { It.StartCoroutine(It.Cast_(looks.Split(','))); }
        IEnumerator Cast_(string[] looks) { Studio.Exposure = 7.7f; foreach (var l in looks) { done = ""; bool known = System.Array.IndexOf(ZB.Play.Folk.Ids, l) >= 0; var b = ZB.Play.Folk.Living(known ? ZB.Play.Folk.LookOf(l) : l, l).gameObject; yield return Photograph(640, b, known ? l : "face_" + l, 1.75f); } done = "faces"; Studio.Exposure = 8.3f; Run.hint = "faces"; }
        IEnumerator Photograph(int size, GameObject only, string onlyName, float onlyClose = 1)
        {
            var far = new Vector3(0, 400, 0); var g = new GameObject("studio"); g.transform.position = far; var c = new GameObject("lens").AddComponent<Camera>(); c.transform.SetParent(g.transform, false); c.fieldOfView = 24; c.nearClipPlane = .05f; c.farClipPlane = 60; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(.012f, .015f, .017f, 1); Studio.Prepare(c, g.transform);
            var tex = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = tex; string dir = "Assets/ZB/Resources/Ui/Photos/"; Directory.CreateDirectory(dir);
            var jobs = new List<(string name, System.Func<GameObject> make, float close, bool gun)>();
            if (only) jobs.Add((onlyName, () => only, onlyClose, false));
            else
            {
                foreach (var h in UiData.Heroes()) jobs.Add(("hero_" + h.id, () => Make.Hero(h.id).gameObject, 1, false));
                foreach (var f in new[] { "walker", "runner", "brute", "spitter", "armored", "volatile" }) jobs.Add(("foe_" + f, () => Make.Foe(f, 3).gameObject, 1, false)); jobs.Add(("boss_warden", () => Make.Foe("warden", 1).gameObject, 0, false));
                foreach (var w in UiData.Guns()) jobs.Add(("gun_" + w.id, () => Make.Weapon(w.id, w.tier).gameObject, 0, true));
            }
            foreach (var j in jobs)
            {
                var m = j.make(); m.transform.SetPositionAndRotation(far, Quaternion.Euler(0, j.gun ? 90 : 198, 0)); for (int i = 0; i < 6; i++) { var body = m.GetComponent<Body>(); if (body) body.Drive(Vector3.zero, m.transform.forward, far + Vector3.up * 1.5f + m.transform.forward * 5, 0); yield return null; }
                var b = new Bounds(far, Vector3.zero); bool any = false; foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                Vector3 look = b.center; float span = Mathf.Max(b.size.y, new Vector2(b.size.x, b.size.z).magnitude * (j.gun ? 1 : .6f)); if (j.close > 0) { look = new Vector3(b.center.x, b.max.y - b.size.y * .17f, b.center.z); span = b.size.y * .42f / j.close; look.y = b.max.y - span * .42f; }
                var bd = m.GetComponent<Body>(); if (onlyClose > 1.5f && bd && bd.head) { look = bd.head.position + Vector3.up * .02f; span = .50f; }
                c.transform.position = look + new Vector3(0, span * .04f, -span * .5f / Mathf.Tan(12 * Mathf.Deg2Rad) * 1.08f); c.transform.LookAt(look); for (int i = 0; i < 14; i++) yield return null; yield return null; yield return null;
                var old = RenderTexture.active; RenderTexture.active = tex; var t = new Texture2D(size, size, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply(); RenderTexture.active = old; File.WriteAllBytes(dir + j.name + ".png", t.EncodeToPNG()); Destroy(t); Destroy(m); yield return null;
            }
            c.targetTexture = null; tex.Release(); Destroy(g); done = "photographs";
        }
    }

    // The lamps of the little studio: warm key from the left, cold rim from behind, almost no fill.
    static class Studio
    {
        public static float Exposure = 8.3f;
        public static void Prepare(Camera c, Transform root)
        {
            Lamp(root, new Vector3(-1.6f, 2.6f, -2.0f), new Color(1, .74f, .48f), 900); Lamp(root, new Vector3(1.9f, 2.5f, 1.7f), new Color(.50f, .70f, 1), 1500); Lamp(root, new Vector3(.8f, 1.1f, -3.0f), new Color(.62f, .74f, .86f), 110);
#if !ZB_WEB
            var d = c.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>(); d.clearColorMode = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.ClearColorMode.Color; d.backgroundColorHDR = new Color(.012f, .015f, .017f, 1); d.antialiasing = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; d.volumeLayerMask = 1 << 31;
            var v = new GameObject("studio volume") { layer = 31 }.AddComponent<UnityEngine.Rendering.Volume>(); v.transform.SetParent(root, false); v.isGlobal = true; v.profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var e = v.profile.Add<UnityEngine.Rendering.HighDefinition.Exposure>(); e.mode.Override(UnityEngine.Rendering.HighDefinition.ExposureMode.Fixed); e.fixedExposure.Override(Exposure); var tone = v.profile.Add<UnityEngine.Rendering.HighDefinition.Tonemapping>(); tone.mode.Override(UnityEngine.Rendering.HighDefinition.TonemappingMode.ACES); var fog = v.profile.Add<UnityEngine.Rendering.HighDefinition.Fog>(); fog.enabled.Override(false);
#endif
        }
        static void Lamp(Transform root, Vector3 at, Color colour, float power)
        {
            var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = at; l.transform.LookAt(root.position + Vector3.up * 1.5f); l.type = LightType.Spot; l.spotAngle = 60; l.range = 14; l.color = colour; l.intensity = power; l.shadows = LightShadows.Soft;
        }
    }
}

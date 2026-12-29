#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ZB.Cast
{
    // A small photo studio for the cast. Works in the editor without entering play mode:
    //   Tools/Cast/run.py CastDev.LineUp night top "postman suit"      stills go to Captures/cast_*.jpg
    //   Tools/Cast/run.py CastDev.Strip shoulder walker 3 attack 12    one action as a film strip
    //   Tools/Cast/run.py CastDev.Gait walker 24                       how far planted feet slip
    public static class CastDev
    {
        static GameObject set; static Camera cam; static readonly List<Body> on = new List<Body>(); static string mood = "";

        // The studio is not saved with a scene, so Unity would carry it into play mode, floor, lamps, exposure and all: its floor has lain over a town before, magenta, because its material was already gone.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] public static void Strike() { foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g && g.transform.parent == null && g.name.StartsWith("castdev")) Object.DestroyImmediate(g); set = null; mood = null; }
        // ---- lights ----
        public static string Studio(string light = "day")
        {
            CastSystem.Ready(); if (set && mood == light) return light; if (set) Object.DestroyImmediate(set);
            foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>()) if (g && g.transform.parent == null && g.name.StartsWith("castdev")) Object.DestroyImmediate(g);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            mood = light; set = new GameObject("castdev studio") { hideFlags = HideFlags.DontSave }; bool night = light == "night";
            var fl = GameObject.CreatePrimitive(PrimitiveType.Cube); fl.transform.SetParent(set.transform); fl.transform.position = new Vector3(0, -.5f, 0); fl.transform.localScale = new Vector3(60, 1, 60); fl.layer = Layer.Ground;
            var m = new Material(Shader.Find("HDRP/Lit")) { hideFlags = HideFlags.DontSave }; m.SetColor("_BaseColor", night ? new Color(.10f, .10f, .11f) : new Color(.32f, .32f, .33f)); m.SetFloat("_Smoothness", night ? .72f : .25f); fl.GetComponent<Renderer>().sharedMaterial = m;
            Light L(LightType t, Vector3 at, Vector3 aim, float lux, Color c, float range = 14, float angle = 70)
            {
                var g = new GameObject("l"); g.transform.SetParent(set.transform); g.transform.position = at; g.transform.rotation = Quaternion.LookRotation(aim - at); var l = g.AddComponent<Light>(); l.type = t; var h = g.AddComponent<HDAdditionalLightData>(); l.range = range; l.spotAngle = angle; l.color = c; l.lightUnit = t == LightType.Directional ? LightUnit.Lux : LightUnit.Candela; l.intensity = lux; l.shadows = LightShadows.Soft; h.EnableShadows(true); h.SetShadowResolutionOverride(true); h.SetShadowResolution(1024); return l;
            }
            if (night)
            {   // a sodium lamp ahead, cold moon from behind, a red sign to one side
                L(LightType.Spot, new Vector3(-2.6f, 5.2f, 2.2f), new Vector3(0, 0, 0), 300, new Color(1, .68f, .38f), 14, 110); L(LightType.Directional, Vector3.zero, new Vector3(.45f, -.8f, 1f), 1.6f, new Color(.60f, .74f, 1)); L(LightType.Spot, new Vector3(4.5f, 2.6f, -1.5f), new Vector3(0, 1, 0), 26, new Color(1, .20f, .12f), 10, 80); L(LightType.Spot, new Vector3(-4.8f, 2.5f, -3f), new Vector3(0, 1.1f, 0), 24, new Color(.35f, 1, .65f), 10, 80);
            }
            else if (light == "tall")
            {   // for giants: a low sun through cloud, cold sky behind, nothing that sits at the height of a street lamp
                L(LightType.Directional, Vector3.zero, new Vector3(.75f, -.62f, -.7f), 4.2f, new Color(1, .86f, .68f)); L(LightType.Directional, Vector3.zero, new Vector3(-.7f, -.45f, .75f), 3.4f, new Color(.55f, .72f, 1)).shadows = LightShadows.None; L(LightType.Directional, Vector3.zero, new Vector3(-.9f, -.2f, -.3f), .5f, new Color(.6f, .85f, .7f)).shadows = LightShadows.None;
            }
            else { L(LightType.Directional, Vector3.zero, new Vector3(.55f, -.75f, -.6f), 9, new Color(1, .95f, .88f)); L(LightType.Directional, Vector3.zero, new Vector3(-.7f, -.25f, -.35f), 2.2f, new Color(.7f, .82f, 1)).shadows = LightShadows.None; L(LightType.Directional, Vector3.zero, new Vector3(-.3f, -.5f, 1), 5f, new Color(.95f, .97f, 1)).shadows = LightShadows.None; }
            var v = set.AddComponent<Volume>(); v.isGlobal = true; v.priority = 40; var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var env = p.Add<VisualEnvironment>(true); env.skyType.Override((int)SkyType.Gradient); env.skyAmbientMode.Override(SkyAmbientMode.Dynamic); var sky = p.Add<GradientSky>(true); float k = night ? .055f : light == "tall" ? .28f : 1.1f; sky.top.Override(new Color(.45f, .55f, .75f) * k); sky.middle.Override(new Color(.42f, .45f, .52f) * k); sky.bottom.Override(new Color(.20f, .19f, .19f) * k);
            var ex = p.Add<Exposure>(true); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(night ? -2.3f : light == "tall" ? -1.1f : .3f); var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES); p.Add<Bloom>(true).intensity.Override(.12f); p.Add<MotionBlur>(true).intensity.Override(0);
            var ao = p.Add<ScreenSpaceAmbientOcclusion>(true); ao.intensity.Override(1.1f); ao.radius.Override(.6f); var sh = p.Add<HDShadowSettings>(true); sh.maxShadowDistance.Override(40); if (night) { var r = p.Add<ScreenSpaceReflection>(true); r.enabled.Override(true); }
            CastSystem.devWet = night ? .85f : light == "tall" ? .4f : 0; var cg = new GameObject("cam"); cg.transform.SetParent(set.transform); cam = cg.AddComponent<Camera>(); cam.allowHDR = true; cam.nearClipPlane = .05f; cam.farClipPlane = 120; var hd = cg.AddComponent<HDAdditionalCameraData>(); hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing; hd.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High; hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = night ? new Color(.010f, .013f, .02f) : new Color(.16f, .165f, .175f); cam.enabled = false; return light;
        }

        // ---- cameras: the two the game has, and a portrait lens ----
        public static void Look(string view, Vector3 at, float yaw = 0, float extra = 1)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            switch (view)
            {
                case "top": { cam.fieldOfView = 35; var d = Quaternion.Euler(54, yaw, 0) * Vector3.forward; cam.transform.position = at + Vector3.up - d * 15 * extra; cam.transform.rotation = Quaternion.LookRotation(d); break; }
                case "shoulder": cam.fieldOfView = 58; cam.transform.position = at + q * new Vector3(.55f, 1.62f, -2.1f * extra); cam.transform.rotation = q * Quaternion.Euler(6, 0, 0); break;
                case "front": cam.fieldOfView = 30; cam.transform.position = at + q * new Vector3(0, 1.0f + .15f * extra, 4.4f * extra); cam.transform.LookAt(at + Vector3.up * .93f); break;
                case "back": cam.fieldOfView = 30; cam.transform.position = at + q * new Vector3(0, 1.25f, -4.4f * extra); cam.transform.LookAt(at + Vector3.up * .93f); break;
                case "side": cam.fieldOfView = 30; cam.transform.position = at + q * new Vector3(4.6f * extra, 1.15f, 0); cam.transform.LookAt(at + Vector3.up * .9f); break;
                case "quarter": cam.fieldOfView = 30; cam.transform.position = at + q * new Vector3(-2.4f, 1.35f, 3.9f) * extra; cam.transform.LookAt(at + Vector3.up * .9f); break;
                default: cam.fieldOfView = 24; cam.transform.position = at + q * new Vector3(.22f, .06f, 1.25f * extra); cam.transform.LookAt(at); break;   // portrait of a point
            }
        }

        static Texture2D Take(int w, int h, int warm = 10)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; for (int i = 0; i < warm; i++) cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); return t;
        }
        static string Save(Texture2D t, string name) { Directory.CreateDirectory("Captures"); string p = "Captures/cast_" + name + ".jpg"; File.WriteAllBytes(p, t.EncodeToJPG(90)); Object.DestroyImmediate(t); return p; }
        public static string Snap(string name, int w = 1440, int h = 810) { return Save(Take(w, h), name); }

        // ---- people ----
        public static void Clear() { foreach (var x in Resources.FindObjectsOfTypeAll<CapsuleBody>()) if (x.gameObject.scene.IsValid()) Object.DestroyImmediate(x.gameObject); foreach (var x in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) if (x.name == "severed" || x.name == "lump") x.gameObject.SetActive(false); foreach (var x in Resources.FindObjectsOfTypeAll<WeaponModel>()) if (x.gameObject.scene.IsValid() && !x.transform.parent) Object.DestroyImmediate(x.gameObject); foreach (var p in Resources.FindObjectsOfTypeAll<Person>()) if (p && p.gameObject.scene.IsValid() && !on.Contains(p)) { CastSystem.Leave(p); Object.DestroyImmediate(p.gameObject); } foreach (var b in on) if (b) { if (b is FoeBody f) { f.gameObject.SetActive(true); CastSystem.Leave(f); Object.DestroyImmediate(f.gameObject); } else Object.DestroyImmediate(b.gameObject); } on.Clear(); CastPool.Clear(); }
        static Body Bring(string who, int seed, Vector3 at, float yaw)
        {
            if (who.StartsWith("hero:")) { var w = who.Substring(5).Split('+'); var h = (HeroBody)HeroBody.Make(w[0]); h.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); h.Drive(Vector3.zero, h.transform.forward, at + h.transform.forward * 8 + Vector3.up * 1.4f, 0); if (w.Length > 1) h.Hold(Prop(w[1]), w[1] == "pair" || w[1] == "dual" ? Prop(w[1]) : null); on.Add(h); return h; }
            Body b; var q = who.Split(':'); if (new[] { "rook", "saint", "torque", "vesper" }.Contains(who)) b = HeroBody.Make(who); else if (CastPool.Kinds.ContainsKey(q[0]) && q.Length == 1) b = CastPool.Foe(who, seed); else b = CastPool.Exact(q[0], q.Length > 1 ? q[1] : "walker", seed);
            b.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); b.Drive(Vector3.zero, b.transform.forward, at + b.transform.forward * 8 + Vector3.up * 1.4f, 0); on.Add(b); return b;
        }
        // plain weapons with the markers the real ones will have: hero:rook+carbine
        public static WeaponModel Prop(string id)
        {
            var g = new GameObject(id); var w = g.AddComponent<WeaponModel>(); w.id = id; var steel = new Material(Shader.Find("HDRP/Lit")); steel.SetColor("_BaseColor", new Color(.05f, .05f, .055f)); steel.SetFloat("_Smoothness", .6f); steel.SetFloat("_Metallic", .7f); var wood = new Material(steel); wood.SetColor("_BaseColor", new Color(.16f, .08f, .035f)); wood.SetFloat("_Metallic", 0);
            Transform B(Vector3 at, Vector3 size, Material m, PrimitiveType t = PrimitiveType.Cube) { var c = GameObject.CreatePrimitive(t); Object.DestroyImmediate(c.GetComponent<Collider>()); c.transform.SetParent(g.transform, false); c.transform.localPosition = at; c.transform.localScale = size; c.GetComponent<Renderer>().sharedMaterial = m; return c.transform; }
            Transform Mark(string n, Vector3 at) { var t = new GameObject(n).transform; t.SetParent(g.transform, false); t.localPosition = at; return t; }
            void Pole(float a, float b, float r) { B(new Vector3(0, 0, (a + b) / 2), new Vector3(r * 2, (b - a) / 2, r * 2), wood, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90, 0, 0); }
            switch (id)
            {
                case "revolver": case "pistol": case "pair": w.oneHand = true; B(new Vector3(0, -.03f, -.012f), new Vector3(.028f, .10f, .045f), wood).localRotation = Quaternion.Euler(14, 0, 0); B(new Vector3(0, .045f, .06f), new Vector3(.028f, .034f, .20f), steel); w.magazine = B(new Vector3(0, -.085f, -.022f), new Vector3(.02f, .02f, .035f), steel); w.muzzle = Mark("muzzle", new Vector3(0, .05f, .17f)); break;
                case "katana": w.melee = true; Pole(-.17f, .10f, .016f); B(new Vector3(0, 0, .46f), new Vector3(.006f, .030f, .70f), steel); w.gripL = Mark("gripL", new Vector3(0, 0, -.11f)); break;
                case "dual": w.melee = true; Pole(-.07f, .08f, .015f); B(new Vector3(0, 0, .32f), new Vector3(.006f, .034f, .46f), steel); break;
                case "axe": w.melee = true; Pole(-.32f, .52f, .017f); B(new Vector3(0, -.06f, .47f), new Vector3(.025f, .20f, .10f), steel); w.gripL = Mark("gripL", new Vector3(0, 0, -.22f)); break;
                case "hammer": w.melee = true; Pole(-.34f, .55f, .018f); B(new Vector3(0, 0, .55f), new Vector3(.08f, .20f, .08f), steel); w.gripL = Mark("gripL", new Vector3(0, 0, -.24f)); break;
                case "spear": w.melee = true; Pole(-.75f, .95f, .015f); B(new Vector3(0, 0, 1.05f), new Vector3(.01f, .05f, .24f), steel); w.gripL = Mark("gripL", new Vector3(0, 0, .42f)); break;
                default: B(new Vector3(0, -.03f, -.015f), new Vector3(.03f, .11f, .045f), wood).localRotation = Quaternion.Euler(16, 0, 0); B(new Vector3(0, .055f, .10f), new Vector3(.04f, .065f, .30f), steel); B(new Vector3(0, .055f, .42f), new Vector3(.022f, .022f, .36f), steel); B(new Vector3(0, .045f, .33f), new Vector3(.045f, .05f, .22f), wood); B(new Vector3(0, .03f, -.19f), new Vector3(.034f, .09f, .22f), wood);
                    if (id != "shotgun") w.magazine = B(new Vector3(0, -.055f, .13f), new Vector3(.026f, .17f, .055f), steel); w.gripL = Mark("gripL", new Vector3(0, .018f, .34f)); w.muzzle = Mark("muzzle", new Vector3(0, .055f, .6f)); break;
            }
            return w;
        }
        // Holds day shoulder "carbine shotgun revolver" 1    the same person with each weapon, at the ready (0) or on target (1)
        public static IEnumerator Holds(string light, string view, string who, float aim, string weapons)
        {
            Studio(light); Clear(); var l = weapons.Split(' '); for (int i = 0; i < l.Length; i++) Bring("hero:" + who + "+" + l[i], 1, new Vector3((i - (l.Length - 1) / 2f) * 1.25f, 0, 0), 0);
            Run(1, _ => { foreach (var b in on) b.Drive(Vector3.zero, Vector3.forward, b.transform.position + Vector3.forward * 9 + Vector3.up * 1.35f, aim); }); yield return null; Look(view, Vector3.zero, 0, view == "top" ? .7f : Mathf.Max(1, l.Length / 2.9f)); yield return Snap("holds_" + view + "_" + aim);
        }
        static void Run(float seconds, System.Action<float> each = null) { for (float t = 0; t < seconds; t += 1 / 60f) { each?.Invoke(t); CastSystem.Step(1 / 60f); } }

        static bool Big(string names) { return names.Contains("warden") || names.Contains("dredger") || names.Contains("bloom"); }
        // LineUp night front "postman suit:runner rook"
        public static IEnumerator LineUp(string light, string view, string names)
        {
            Studio(light); Clear(); var l = names.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); float gap = Big(names) ? 2.6f : view == "top" ? 1.5f : .95f;
            for (int i = 0; i < l.Length; i++) { var t = l[i].Split('@'); Bring(t[0], i + 1, new Vector3((i - (l.Length - 1) / 2f) * gap, 0, 0), t.Length > 1 ? float.Parse(t[1]) : 0); }   // name@degrees turns someone round
            Run(.6f); yield return null; Look(view, names.Contains("bloom") && view != "top" ? Vector3.up * 2.2f : Big(names) ? Vector3.up : Vector3.zero, 0, view == "top" ? 1 : l.Length > 6 ? l.Length / 6.3f : Mathf.Max(names.Contains("bloom") ? 4.6f : Big(names) ? 3 : 1, l.Length / 3.6f)); yield return l.Length > 6 && view != "top" ? Snap("lineup_" + light + "_" + view, 1600, 520) : Snap("lineup_" + light + "_" + view);
        }
        // Close day head "postman" 20
        public static IEnumerator Close(string light, string part, string who, float yaw = 0, float far = 1)
        {
            Studio(light); Clear(); var b = Bring(who, 1, Vector3.zero, 0); if (part == "lamp") b.Act("open"); Run(part == "lamp" ? 1.2f : .5f); yield return null; var t = part == "head" ? b.head.position + Vector3.up * .07f : part == "hand" ? b.handR.position : part == "handL" ? b.handL.position : part == "heart" ? ((FoeBody)b).bloom.heart.position : part == "lamp" ? ((FoeBody)b).dredger.lamp.position : part == "feet" ? new Vector3(0, .15f, 0) : b.chest.position; Look("portrait", part == "face" ? b.head.position : t, yaw, far); if (part == "face") { var e = b.head.position; cam.transform.position = e + Quaternion.Euler(0, yaw, 0) * new Vector3(0, -1.5f, 1.9f) * far; cam.transform.LookAt(e); } yield return Snap("close_" + part + "_" + who.Replace(':', '_'), 1200, 900);
        }

        // Strip day side walker 3 attack 10
        public static IEnumerator Strip(string light, string view, string who, int seed, string action, int frames = 10)
        {
            Studio(light); Clear(); var b = Bring(who, seed, Vector3.zero, 0); Run(.5f); var hit = new Hit { amount = 40, force = 60, dir = -Vector3.forward, normal = Vector3.forward, limb = Limb.Chest };
            if (action.StartsWith("rage-")) { action = action.Substring(5); ((FoeBody)b).dredger.Rage = 1; Run(1.5f); } float len = 1.4f; Vector3 v = Vector3.zero; bool dies = false;
            if (action == "crawl") { hit.type = Dmg.Blade; b.Sever(Limb.ThighL, hit); v = Vector3.forward * .35f; Run(1.6f, _ => Go(b, v)); len = 2.4f; } else if (action.StartsWith("walk") || action.StartsWith("run")) { v = Vector3.forward * (action.StartsWith("walk") ? .8f : 3.6f); Run(.8f, _ => Go(b, v)); }
            else if (action == "die") { Go(b, v = Vector3.forward * 1.2f); Run(.8f, _ => Go(b, v)); hit.point = b.chest.position; hit.force = 90; b.Die(hit); dies = true; len = 1.8f; }
            else if (action == "flinch") { hit.point = b.chest.position; hit.limb = Limb.ArmL; b.Flinch(hit); len = 1; }
            else len = b.Act(action);
            int W = Big(who) ? 420 : 300, H = 400; var all = new Texture2D(W * frames, H, TextureFormat.RGB24, false); float at = 0;
            for (int i = 0; i < frames; i++)
            {
                float until = len * i / (frames - 1); while (at < until) { Go(b, v); if (dies) Simulate(1 / 60f); CastSystem.Step(1 / 60f); at += 1 / 60f; }
                yield return null; Look(view, dies ? new Vector3(b.chest.position.x, 0, b.chest.position.z) : b.transform.position + (Big(who) ? Vector3.up * .9f : Vector3.zero), 0, .82f * (Big(who) ? 3.4f : 1)); cam.fieldOfView *= 1.1f; var t = Take(W, H, 5); all.SetPixels(i * W, 0, W, H, t.GetPixels()); Object.DestroyImmediate(t);
            }
            all.Apply(); yield return Save(all, "strip_" + who.Replace(':', '_') + "_" + action + "_" + view) + "  " + len.ToString("0.00") + " s";
        }
        // Falls: hits people far too hard next to walls, ledges and poles. How fast do they fly, how high, and does everyone end up lying on something?
        public static string Falls()
        {
            Studio("day"); Clear(); var made = new List<GameObject>(); void Block(Vector3 at, Vector3 size) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.layer = Layer.Prop; g.transform.position = at; g.transform.localScale = size; made.Add(g); }
            string[] kinds = { "walker", "runner", "brute", "spitter", "armored", "volatile" }; var all = new List<Person>(); var from = new List<Vector3>(); const int N = 24;
            for (int i = 0; i < N; i++)
            {
                var at = new Vector3((i % 6) * 5 - 12, 0, (i / 6) * 9 - 13); all.Add((Person)Bring(kinds[i % 6], i + 1, at, i * 40)); from.Add(at); int k = i / 6;
                if (k == 1) Block(at + new Vector3(0, .5f, -1.4f), new Vector3(1.6f, 1, .5f)); if (k == 2) Block(at + new Vector3(0, 1.5f, -1.6f), new Vector3(3, .12f, .12f)); if (k == 3) Block(at + new Vector3(.1f, 1.5f, -1), new Vector3(.12f, 3, .12f));
            }
            Run(.4f); foreach (var p in all) { bool blast = p.slot % 2 == 0; var limb = p.slot % 3 == 0 ? Limb.ForearmL : p.slot % 3 == 1 ? Limb.Chest : Limb.Head; p.Die(new Hit { amount = 200, force = 400, type = blast ? Dmg.Blast : Dmg.Blunt, dir = new Vector3(0, .3f, -1), normal = Vector3.forward, limb = limb, point = limb == Limb.Head ? p.head.position : p.chest.position }); }
            float fast = 0, high = 0, far = 0; int again = 0; float late = 0;
            for (int f = 0; f < 60 * 11; f++)
            {
                if (f == 100) foreach (var p in all) if (again++ % 3 == 0) p.Disturb(new Vector3(0, 500, -900));
                Simulate(1 / 60f); CastSystem.Step(1 / 60f); foreach (var p in all) foreach (var z in p.zones) if (z.c.enabled) { fast = Mathf.Max(fast, z.rb.linearVelocity.magnitude); high = Mathf.Max(high, z.t.position.y); if (!p.Settled) late = f / 60f; }
            }
            int bad = 0, open = 0; float worst = 0; for (int i = 0; i < N; i++) { var p = all[i]; float g = p.Gap(); worst = Mathf.Max(worst, Mathf.Abs(g)); if (Mathf.Abs(g) > .32f * p.transform.localScale.x) bad++; if (!p.Settled) open++; var d = p.bones[0].position - from[i]; d.y = 0; far = Mathf.Max(far, d.magnitude); }
            Look("shoulder", new Vector3(0, 0, -6), 0, 5); Snap("falls"); foreach (var g in made) Object.DestroyImmediate(g);
            return $"{N} thrown: fastest limb {fast:0.0} m/s, highest joint {high:0.0} m, farthest {far:0.0} m, last came to rest {late:0.0} s, not resting {open}, in the air {bad}, worst gap {worst:0.00} m";
        }
        // Moments tall 180 bloom 4 17 "roots:.36 roots:.48 seeds:.36"    one picture per moment of an action, from the game's own height; the yaw turns the camera. "walk:1.2" is seconds of walking, "die:3" seconds of dying
        public static IEnumerator Moments(string light, float yaw, string who, int across, float far, string list)
        {
            Studio(light); var l = list.Split(' '); const int W = 480, H = 420; int rows = (l.Length + across - 1) / across; var all = new Texture2D(W * across, H * rows, TextureFormat.RGB24, false); var extra = new List<GameObject>();
            for (int i = 0; i < l.Length; i++)
            {
                Clear(); foreach (var g in extra) if (g) Object.DestroyImmediate(g); extra.Clear(); var q = l[i].Split(':'); float t = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); var b = Bring(who, 1, Vector3.zero, 0); var f = b as FoeBody; Run(1.2f); if (q.Length > 2 && f.bloom != null) { f.bloom.Rage = 1; Run(1.5f); }
                Vector3 v = Vector3.zero; if (q[0] == "walk" || q[0] == "run") { v = Vector3.forward * (q[0] == "run" ? 3.6f : 1.7f); Run(t, _ => Go(b, v)); } else if (q[0] == "turn") { Run(t, _ => b.Drive(Vector3.zero, Vector3.back, Vector3.back * 9, 0)); } else if (q[0] == "die") { b.Die(new Hit { amount = 90, force = 120, dir = Vector3.back, normal = Vector3.forward, limb = Limb.Chest, point = b.chest.position }); Run(t); } else if (q[0] != "idle") { float len = b.Act(q[0]); Run(len * t); } else Run(t);
                if (f.bloom != null && q[0] == "roots" && t > .45f && t < .8f) { var r = BloomMother.Erupt(new Vector3(.8f, 0, 4.7f)); r.Move(.45f); extra.Add(r.gameObject); }
                if (f.bloom != null && q[0] == "seeds" && t >= .45f && t < .7f) for (int k = 0; k < 7; k++) { f.bloom.Seed(k, 7, 100, out var p0, out var way); var p = BloomMother.Pod(); p.transform.position = p0 + way * ((t - .45f) * 26 + .4f) - Vector3.up * (t - .45f) * 9; p.transform.rotation = Quaternion.LookRotation(Vector3.up, way); extra.Add(p); }
                yield return null; var c = b.transform.position + Quaternion.Euler(0, yaw, 0) * Vector3.back * (f && f.bloom != null ? .5f : 0); Look("top", c + Vector3.up * .9f, yaw, far / 15); var s = Take(W, H, 6); all.SetPixels((i % across) * W, (rows - 1 - i / across) * H, W, H, s.GetPixels()); Object.DestroyImmediate(s);
            }
            foreach (var g in extra) if (g) Object.DestroyImmediate(g); all.Apply(); yield return Save(all, "moments_" + who + "_" + l[0].Split(':')[0]);
        }
        static void Go(Body b, Vector3 v) { b.transform.position += v / 60f; b.Drive(v, v.sqrMagnitude > .01f ? v : b.transform.forward, b.transform.position + b.transform.forward * 8 + Vector3.up * 1.4f, 0); }
        static void Simulate(float dt) { var was = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script; Physics.SyncTransforms(); Physics.Simulate(dt); Physics.simulationMode = was; }


        // Bench 45 25: milliseconds the cast's own code takes per frame with so many alive and dead, and what a spawn costs
        public static string Bench(int alive = 45, int dead = 25)
        {
            Studio("night"); Clear(); var sb = new StringBuilder(); var w = new System.Diagnostics.Stopwatch(); var it = CastPool.Warm(3); while (it.MoveNext()) { } string[] kinds = { "walker", "walker", "walker", "runner", "spitter", "brute", "armored", "volatile" };
            var hit = new Hit { amount = 40, force = 60, dir = Vector3.back, limb = Limb.Chest }; float worst = 0; for (int i = 0; i < alive + dead; i++) { w.Restart(); var b = CastPool.Foe(kinds[i % kinds.Length], i + 1); worst = Mathf.Max(worst, (float)w.Elapsed.TotalMilliseconds); sb.Append(i == 0 ? "first spawn " + w.Elapsed.TotalMilliseconds.ToString("0.00") + " ms, " : ""); b.transform.position = new Vector3(i % 10 - 4.5f, 0, i / 10 * 1.3f - 4); on.Add(b); }
            sb.Append("worst spawn " + worst.ToString("0.00") + " ms; "); for (int i = 0; i < 20; i++) CastSystem.Step(1 / 60f); for (int i = 0; i < dead; i++) { hit.point = on[alive + i].chest.position; on[alive + i].Die(hit); } for (int i = 0; i < 90; i++) { Simulate(1 / 60f); CastSystem.Step(1 / 60f); }
            long mem = System.GC.GetTotalMemory(false); w.Restart(); for (int i = 0; i < 200; i++) { for (int k = 0; k < alive; k++) on[k].Drive(on[k].transform.forward * (k % 3 == 0 ? 3.5f : .7f), on[k].transform.forward, Vector3.up, 0); CastSystem.Step(1 / 60f); } sb.Append("pose " + (w.Elapsed.TotalMilliseconds / 200).ToString("0.000") + " ms a frame, garbage " + (System.GC.GetTotalMemory(false) - mem) / 200 + " bytes a frame"); Look("top", Vector3.zero); Snap("crowd_top"); Look("shoulder", new Vector3(0, 0, -6)); Snap("crowd_shoulder"); return sb.ToString();
        }
        // Wounds day quarter postman    shot, slashed, an arm and a head off
        public static IEnumerator Wounds(string light, string view, string who)
        {
            Studio(light); Clear(); var l = new List<Person>(); for (int i = 0; i < 5; i++) l.Add((Person)Bring(who, 3, new Vector3((i - 2) * 1.05f, 0, 0), 0)); Run(.4f); Physics.SyncTransforms();
            Hit H(Person p, Limb limb, Dmg t, float amount, float force, Vector3 dir) { Vector3 at = p.chest.position; foreach (var kv in Body.Zones) if (kv.Value == limb && kv.Key.transform.IsChildOf(p.transform)) at = kv.Key.bounds.center; return new Hit { limb = limb, type = t, amount = amount, force = force, dir = dir.normalized, point = at + new Vector3(Random.Range(-.05f, .05f), Random.Range(-.08f, .08f), .1f), normal = -dir.normalized }; }
            for (int k = 0; k < 6; k++) l[0].Flinch(H(l[0], k < 3 ? Limb.Chest : k == 3 ? Limb.ThighL : k == 4 ? Limb.Belly : Limb.ArmR, Dmg.Bullet, 60, 5, Vector3.back)); for (int k = 0; k < 9; k++) l[1].Flinch(H(l[1], k < 5 ? Limb.Chest : Limb.Belly, Dmg.Pellet, 12, 4, Vector3.back)); l[2].Flinch(H(l[2], Limb.Chest, Dmg.Blade, 90, 8, new Vector3(-.8f, -.5f, -.6f))); l[2].Flinch(H(l[2], Limb.ThighR, Dmg.Blade, 60, 8, new Vector3(.8f, -.2f, -.6f)));
            var a = H(l[3], Limb.ForearmL, Dmg.Bullet, 90, 60, Vector3.back); l[3].Sever(Limb.ForearmL, a); a = H(l[3], Limb.Head, Dmg.Blade, 90, 60, Vector3.left); l[3].Sever(Limb.Head, a); a = H(l[4], Limb.ArmR, Dmg.Blade, 90, 60, new Vector3(-1, -.3f, -.2f)); l[4].Sever(Limb.ArmR, a); a = H(l[4], Limb.ShinL, Dmg.Blast, 90, 60, Vector3.up); l[4].Sever(Limb.ShinL, a);
            for (int i = 0; i < 22; i++) { Simulate(1 / 60f); CastSystem.Step(1 / 60f); } yield return null; Look(view, Vector3.zero, 0, 1.25f); yield return Snap("wounds_" + who + "_" + view);
        }
        // Tints day front postman    charred, frosted, shocked, half gone
        public static IEnumerator Tints(string light, string view, string who) { Studio(light); Clear(); for (int i = 0; i < 5; i++) { var b = Bring(who, 3, new Vector3((i - 2) * 1.05f, 0, 0), 0); if (i == 0) b.Tint(Dmg.Fire, 1); if (i == 1) b.Tint(Dmg.Fire, .5f); if (i == 2) b.Tint(Dmg.Frost, .9f); if (i == 3) b.Tint(Dmg.Shock, 1); if (i == 4) ((Person)b).Fade(.5f); } Run(.4f); yield return null; Look(view, Vector3.zero, 0, 1.25f); yield return Snap("tints"); }

        public static string Probe(string who, string action)
        {
            Studio("day"); Clear(); var b = (Person)Bring(who, 1, Vector3.zero, 0); Run(.5f); var sb = new StringBuilder(); foreach (var g in Object.FindObjectsByType<WeaponModel>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.Append(g.name + " under " + (g.transform.parent ? g.transform.parent.name : "nothing") + "; "); float len = b.Act(action);
            for (int i = 0; i < 6; i++) { Run(len / 6); var w = b.GetComponentInChildren<WeaponModel>(); sb.Append("\n" + b.handR.position.ToString("0.00") + " L" + b.handL.position.ToString("0.00") + " fore" + b.bones[Rig.R + Rig.Fore].position.ToString("0.00") + " gun" + (w ? w.transform.position.ToString("0.00") : "-") + " hips" + b.bones[0].position.ToString("0.00")); } return sb.ToString();
        }
        // In play mode, through the same doors the game uses: warm up, a wave of every kind, wounds, limbs, deaths, pool, and a survivor's every action.
        public static string smoke = "not run";
        public static string Smoke(string hero = "rook", string town = "port-des-cendres") { if (!Application.isPlaying) return "enter play mode first"; smoke = "running"; CastPool.theme = town; Clear(); CastSystem.Ready(); Object.FindAnyObjectByType<CastSystem>().StartCoroutine(Smoking(hero)); return "started"; }
        public static string SmokeResult() { return smoke; }
        static IEnumerator Smoking(string heroId)
        {
            var sb = new StringBuilder(); var w = new System.Diagnostics.Stopwatch(); int errors = 0; Application.LogCallback note = (m, t, k) => { if (k == LogType.Error || k == LogType.Exception) { errors++; if (errors < 4) sb.Append("\n! " + m + " " + t.Split('\n')[0]); } }; Application.logMessageReceived += note;
            if (!Camera.main) { var c = new GameObject("eye").AddComponent<Camera>(); c.tag = "MainCamera"; c.transform.SetPositionAndRotation(new Vector3(0, 12, -9), Quaternion.Euler(54, 0, 0)); } GameObject fl = null; if (!Town.I) { fl = GameObject.CreatePrimitive(PrimitiveType.Cube); fl.layer = Layer.Ground; fl.transform.localScale = new Vector3(80, 1, 80); fl.transform.position = Vector3.down * .5f; fl.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("HDRP/Lit")); }
            w.Restart(); float slow = 0; var it = CastPool.Warm(); while (it.MoveNext()) { slow = Mathf.Max(slow, (float)w.Elapsed.TotalMilliseconds); yield return null; w.Restart(); } sb.Append("warm: longest step " + slow.ToString("0.0") + " ms");
            var h = Make.Hero(heroId); h.Hold(Prop("carbine"), null); var foes = new List<Body>(); string[] kinds = { "walker", "runner", "brute", "spitter", "armored", "volatile" }; float worst = 0, sum = 0; int n = 0;
            for (int round = 0; round < 3; round++)
            {
                for (int i = 0; i < 42; i++) { w.Restart(); var f = Make.Foe(kinds[i % 6], round * 100 + i); f.transform.position = Quaternion.Euler(0, i * 26, 0) * Vector3.forward * (6 + i % 4 * 2); double ms = w.Elapsed.TotalMilliseconds; if (round > 0) { worst = Mathf.Max(worst, (float)ms); sum += (float)ms; n++; } foes.Add(f); if (i % 6 == 0) yield return null; }
                string[] acts = { "reload", "dodge", "throw", "swap", "interact", "melee1" }; float t0 = Time.time; int a = 0;
                while (Time.time < t0 + 3)
                {
                    foreach (var f in foes) { var d = -f.transform.position; d.y = 0; var v = d.magnitude > 1.6f ? d.normalized * (f.id == "runner" ? 3.8f : .8f) : Vector3.zero; f.transform.position += v * Time.deltaTime; f.Drive(v, d, Vector3.up * 1.5f, 0); }
                    var go = Quaternion.Euler(0, Time.time * 90, 0) * Vector3.forward * 3; h.Drive(go, foes[0].transform.position, foes[0].chest.position, 1); if (Time.time > t0 + a * .5f && a < 6) { h.Act(acts[a++]); foes[a].Act("attack"); foes[a + 6].Act("roar"); } if (Time.frameCount % 7 == 0) h.Recoil = 1; yield return null;
                }
                for (int i = 0; i < foes.Count; i++) { var f = foes[i]; var hit = new Hit { amount = 50, force = 70, type = (Dmg)(i % 8), dir = f.transform.position.normalized, normal = -f.transform.position.normalized, point = f.chest.position, limb = Limb.Chest }; f.Flinch(hit); if (i % 5 == 0) f.Sever((Limb)(i % 11 + 1), hit); if (i % 3 == 0) f.Sever(Limb.Head, hit); f.Die(hit); if (i % 7 == 0) yield return null; } foes.Clear(); yield return new WaitForSeconds(3);
            }
            bool garden = CastPool.theme == "les-serres"; if (garden) { h.transform.position = new Vector3(0, 0, -1); } foreach (var who in garden ? new[] { "bloom", "bloom" } : new[] { "warden", "dredger" })
            {
                w.Restart(); var boss = Make.Foe(who, 1); sb.Append("; " + who + " " + w.Elapsed.TotalMilliseconds.ToString("0.0") + " ms"); boss.transform.position = new Vector3(0, 0, 7); ZB.Run.boss = boss; ZB.Run.bossPhase = 1; float low = 9;
                foreach (var x in who == "bloom" ? new[] { "arrive", "roots", "seeds", "brood", "sweep", "stagger", "reel", "opening", "roots", "sweep" } : who == "warden" ? new[] { "roar", "attack", "attack2" } : new[] { "slam", "sweep", "charge", "wave", "summon", "open", "slam" })
                {
                    float end = Time.time + boss.Act(x), hitAt = Time.time + ((FoeBody)boss).ContactTime(x); if (x == "open" || x == "opening") ZB.Run.bossPhase = 2; if (x == "roots") for (int i = 0; i < 6; i++) BloomMother.Erupt(new Vector3(i - 3, 0, 1 + i % 3), 1.6f); if (x == "seeds") { ((FoeBody)boss).bloom.Seed(1, 7, 100, out var p0, out _); var pod = BloomMother.Pod(); pod.transform.position = p0; Object.Destroy(pod, 2); } while (Time.time < end) { boss.Drive(x == "charge" && Time.time > hitAt ? boss.transform.forward * 6 : Vector3.zero, -boss.transform.position, Vector3.up, 0); if (x == "charge" && Time.time > hitAt) boss.transform.position += boss.transform.forward * 6 * Time.deltaTime; low = Mathf.Min(low, boss.chest.position.y); yield return null; }
                }
                int parts = 0; foreach (var kv in Body.Zones) if (kv.Key && kv.Key.transform.IsChildOf(boss.transform) && kv.Value == Limb.Chest) parts++; sb.Append(" chest zones " + parts + " lowest chest " + low.ToString("0.0"));
                boss.Flinch(new Hit { amount = 60, force = 40, dir = Vector3.back, normal = Vector3.forward, point = boss.chest.position, limb = Limb.Chest }); boss.Die(new Hit { force = 300, dir = Vector3.forward, point = boss.chest.position, limb = Limb.Chest }); float t1 = Time.time; while (Time.time < t1 + 9 && !((Person)boss).Settled) yield return null; sb.Append(" at rest after " + (Time.time - t1).ToString("0.0") + " s, gap " + ((Person)boss).Gap().ToString("0.00")); ZB.Run.boss = null;
            }
            CastPool.theme = ""; if (fl) Object.Destroy(fl, 4); h.Die(new Hit { force = 90, dir = Vector3.forward, point = h.chest.position, limb = Limb.Chest }); yield return new WaitForSeconds(2);
            Application.logMessageReceived -= note; smoke = sb + "; pooled spawn mean " + (sum / n).ToString("0.00") + " worst " + worst.ToString("0.00") + " ms; corpses " + CastPool.Corpses + "; errors " + errors; Debug.Log("cast smoke: " + smoke);
        }

        // In play mode, before Smoke or instead of it: from town to town, as a player would; SmokeResult tells what each carried
        public static string Journey() { smoke = "running"; CastSystem.Ready(); Object.FindAnyObjectByType<CastSystem>().StartCoroutine(Travelling()); return "started"; }
        static IEnumerator Travelling()
        {
            var sb = new StringBuilder(); int errors = 0; Application.LogCallback note = (m, t, k) => { if (k == LogType.Error || k == LogType.Exception) { errors++; if (errors < 4) sb.Append("\n! " + m + " " + t.Split('\n')[0]); } }; Application.logMessageReceived += note;
            foreach (var town in new[] { "saint-roch", "les-serres", "port-des-cendres", "les-serres", "saint-roch" })
            {
                CastPool.theme = town; float t0 = Time.realtimeSinceStartup; var it = CastPool.Warm(); while (it.MoveNext()) yield return it.Current; var foes = new List<Body>(); foreach (var k in new[] { "walker", "runner", "spitter", "volatile", "brute", "armored", town == "les-serres" ? "bloom" : town == "saint-roch" ? "warden" : "dredger" }) for (int i = 0; i < (k == "walker" ? 14 : 2); i++) { if (i > 0 && k is "bloom" or "warden" or "dredger") break; var f = Make.Foe(k, i); f.transform.position = new Vector3(i * 1.5f - 9, 0, foes.Count % 5 * 2); foes.Add(f); }
                yield return new WaitForSeconds(.5f); if (town == "les-serres") BloomMother.Erupt(Vector3.zero); foreach (var f in foes) CastPool.Return((Person)f); yield return new WaitForSeconds(1); long tex = 0; foreach (var x in Resources.FindObjectsOfTypeAll<Texture2DArray>()) tex += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(x); sb.Append("\n" + town + " in " + (Time.realtimeSinceStartup - t0).ToString("0.0") + " s: " + Wardrobe.Weigh() + "; all stacks in memory " + (tex / 1e6).ToString("0") + " MB");
            }
            CastPool.theme = ""; Application.logMessageReceived -= note; smoke = "journey, errors " + errors + sb.ToString().Replace("\n", " | ");
        }
        // In play mode, in a town: March spitter -8 10 -8 6 spit    one of this kind walks from here to there and then does this over and over
        public static string March(string kind, float x, float z, float tx, float tz, string action) { if (ZB.Garden.I) CastPool.theme = "les-serres"; var f = CastPool.Foe(kind, 5) as FoeBody; f.StartCoroutine(Marching(f, new Vector3(x, 0, z), new Vector3(tx, 0, tz), action)); return f.id; }
        static IEnumerator Marching(FoeBody f, Vector3 a, Vector3 b, string action)
        {
            float H(Vector3 p) { return Physics.Raycast(p + Vector3.up * 3, Vector3.down, out var h, 6, 1 << Layer.Ground) ? h.point.y : 0; } var way = (b - a).normalized; float far = (b - a).magnitude;
            for (float t = 0; t < far; t += Time.deltaTime * .9f) { var p = a + way * t; p.y = H(p); f.transform.position = p; f.Drive(way * .9f, way, p + way * 8 + Vector3.up * 1.4f, 0); yield return null; }
            float next = 0; while (f && !f.dead) { if (Time.time > next) next = Time.time + f.Act(action) + 1; f.Drive(Vector3.zero, way, f.transform.position + way * 8 + Vector3.up * 1.4f, 0); yield return null; }
        }

        // In play mode, in a town: the boss who stands there does this over and over ("" stops)
        public static string Loop(string action = "")
        {
            foreach (var f in Object.FindObjectsByType<FoeBody>(FindObjectsSortMode.None)) if (f.bloom != null && !f.dead) { f.StopAllCoroutines(); f.bloom.Rage = action == "opening" ? 1 : f.bloom.Rage; if (action != "") f.StartCoroutine(Looping(f, action)); return f.name + " " + f.transform.position; }
            return "nobody";
        }
        static IEnumerator Looping(FoeBody f, string action) { while (f && !f.dead) { if (!f.bloom.Busy) f.Act(action); yield return null; } }

        // Slip bloom walk 1.7 | turn 60: how far what stands on the ground slides, centimetres for each second it stands. walk: metres a second; turn: degrees a second, on the spot
        public static string Slip(string who, string how = "walk", float speed = 1)
        {
            Studio("day"); float sum = 0, worst = 0, time = 0, most = 0, round = 0; int seeds = who == "bloom" ? 3 : 8; bool bm_ = who == "bloom";
            for (int s = 1; s <= seeds; s++)
            {
                Clear(); var b = (Person)Bring(who, s, Vector3.zero, 0); var bm = (b as FoeBody)?.bloom; int n = bm != null ? 6 : 2; var was = new Vector3[n]; var on_ = new bool[n]; var run = new float[n]; float slid = 0, stood = 0, yaw = b.transform.eulerAngles.y;
                for (float t = 0; t < 7; t += 1 / 60f)
                {
                    if (how == "walk") Go(b, Vector3.forward * speed); else { var d = Quaternion.Euler(0, t * speed, 0) * Vector3.forward; b.Drive(Vector3.zero, d, b.transform.position + d * 8 + Vector3.up * 1.4f, 0); } CastSystem.Step(1 / 60f); if (t > 1.5f) round += Mathf.Abs(Mathf.DeltaAngle(yaw, b.transform.eulerAngles.y)); yaw = b.transform.eulerAngles.y;
                    for (int k = 0; k < n; k++)
                    {
                        Vector3 p; bool stands; if (bm != null) stands = bm.Stands(k, out p); else { p = b.bones[k == 0 ? Rig.FootL : Rig.FootR].position; stands = CastSystem.Planted(b.slot, k); }
                        if (t > 1.5f && stands && on_[k]) { float q = new Vector2(p.x - was[k].x, p.z - was[k].z).magnitude; slid += q; stood += 1 / 60f; run[k] += q; most = Mathf.Max(most, run[k]); } else run[k] = 0; on_[k] = stands; was[k] = p;
                    }
                }
                float c = stood > 0 ? slid / stood * 100 : 0; sum += c; worst = Mathf.Max(worst, c); time += stood;
            }
            Clear(); return who + " " + how + " " + speed + ": mean " + (sum / seeds).ToString("0.0") + " worst " + worst.ToString("0.0") + " cm/s, longest slide in one stand " + (most * 100).ToString("0.0") + " cm; each foot stands " + (time / seeds / (bm_ ? 6 : 2) / 5.5f * 100).ToString("0") + " % of the time, body turned " + (round / seeds / 5.5f).ToString("0") + " degrees a second";
        }
        // Sizes: what the pictures in use weigh on the graphics card, here and in each town
        public static string Sizes() { var sb = new StringBuilder(); foreach (var t in new[] { "saint-roch", "les-serres", "port-des-cendres" }) { Studio("day"); Clear(); Wardrobe.Forget(); Wardrobe.Town(t); CastPool.theme = t; for (int i = 0; i < 40; i++) CastPool.Foe(i % 3 == 0 ? "spitter" : "walker", i); CastPool.Foe(t == "saint-roch" ? "warden" : t == "les-serres" ? "bloom" : "dredger", 1); sb.Append(t + ": " + Wardrobe.Weigh() + "\n"); } CastPool.theme = ""; Clear(); return sb.ToString(); }
        public static string Slim(string onoff) { Studio("day"); Clear(); Wardrobe.Forget(); CastSlim.on = onoff == "on"; return "slim " + CastSlim.on; }

        // Cost bloom roots: milliseconds one body takes per frame, and how far the soles of a boss stand from the ground
        public static string Cost(string who, string action = "")
        {
            Studio("day"); Clear(); var b = Bring(who, 1, Vector3.zero, 0); Run(1); string lands = ""; if (action == "walk") Run(1, _ => Go(b, Vector3.forward * 1.7f)); else if (action != "") { float len = b.Act(action); lands = " lands at " + ((FoeBody)b).ContactTime(action).ToString("0.00") + " of " + len.ToString("0.00") + " s"; }
            var w = System.Diagnostics.Stopwatch.StartNew(); Run(2, _ => Go(b, action == "walk" ? Vector3.forward * 1.7f : Vector3.zero)); double ms = w.Elapsed.TotalMilliseconds / 120; Clear(); w.Restart(); Run(2); return who + " " + action + " " + (ms - w.Elapsed.TotalMilliseconds / 120).ToString("0.000") + " ms per frame" + lands;
        }

        // how far a planted foot slips, for many seeds: centimetres per second of contact
        public static string Gait(string who, int seeds = 12, float speed = -1)
        {
            Studio("day"); var sb = new StringBuilder(who); float sum = 0, worst = 0;
            for (int s = 1; s <= seeds; s++)
            {
                Clear(); var b = (Person)Bring(who, s, Vector3.zero, 0); float sp = speed > 0 ? speed : .5f + .06f * s; var v = Vector3.forward * sp; float slip = 0, time = 0; var was = new Vector3[2]; for (float t = 0; t < 4; t += 1 / 60f)
                {
                    Go(b, v); CastSystem.Step(1 / 60f); if (t < 1) { was[0] = b.bones[Rig.FootL].position; was[1] = b.bones[Rig.FootR].position; continue; }
                    for (int k = 0; k < 2; k++) { var p = b.bones[k == 0 ? Rig.FootL : Rig.FootR].position; if (p.y < b.look.sole * 1.18f && was[k].y < b.look.sole * 1.18f) { slip += new Vector2(p.x - was[k].x, p.z - was[k].z).magnitude; time += 1 / 60f; } was[k] = p; }
                }
                float q = time > 0 ? slip / time * 100 : 0; sum += q; worst = Mathf.Max(worst, q); sb.Append(" " + q.ToString("0"));
            }
            Clear(); return sb + "  mean " + (sum / seeds).ToString("0.0") + " worst " + worst.ToString("0.0") + " cm/s";
        }
    }
}
#endif

using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

// Settings that change the picture, and what thrown things and supplies look like.
namespace ZB.Joined
{
    public sealed partial class Join
    {
        // ---------- picture ----------
        static void ApplyAll() { foreach (var id in new[] { "quality", "gore", "brightness" }) OnSetting(id); }
        static void OnSetting(string id)
        {
            switch (id)
            {
                case "": ApplyAll(); break;
                case "gore": Fx.Gore = Settings.Get("gore"); break;
                case "quality": if (Climate.I) Climate.I.Quality((int)Settings.Get("quality")); FxDust.Amount = Settings.Get("quality") < 1 ? .55f : 1; break;
                case "fullscreen": if (!Application.isEditor && Screen.fullScreen != Settings.On("fullscreen")) Screen.fullScreen = Settings.On("fullscreen"); break;
                case "brightness": case "motionBlur": case "grain": Picture(); break;
            }
        }

#if !ZB_WEB
        // A volume above the town's own: it only overrides what the player asked to change.
        static LiftGammaGain gamma; static MotionBlur blur; static FilmGrain grain;
        static void Picture()
        {
            if (!gamma)
            {
                var v = I.gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 500; var p = ScriptableObject.CreateInstance<VolumeProfile>(); v.sharedProfile = p; gamma = p.Add<LiftGammaGain>(); blur = p.Add<MotionBlur>(); grain = p.Add<FilmGrain>();
            }
            float b = Settings.Get("brightness"); gamma.gamma.overrideState = Mathf.Abs(b) > .01f; gamma.gamma.value = new Vector4(1, 1, 1, b * .45f);
            blur.intensity.overrideState = !Settings.On("motionBlur"); blur.intensity.value = 0; grain.intensity.overrideState = !Settings.On("grain"); grain.intensity.value = 0;
        }
        // Finer or coarser drawing, from 100 % of the screen down to a floor, so that a heavy fight stays smooth. It drops quickly, climbs back slowly, and does not try again at once a size that was too much.
        public static float sharp = 100; static float smooth = .016f, stepAt, tooMuch = 101, forgetAt; static bool scaled;
        static void Sharpness()
        {
            if (Application.isBatchMode || !Camera.main) return; var d = Camera.main.GetComponent<HDAdditionalCameraData>(); if (!d) return;
            if (!scaled) { scaled = true; DynamicResolutionHandler.SetDynamicResScaler(() => sharp, DynamicResScalePolicyType.ReturnsPercentage); } d.allowDynamicResolution = true;
            int q = (int)Settings.Get("quality"); float floor = q == 0 ? 55 : q == 1 ? 62 : 75, top = q == 0 ? 80 : 100, dt = Time.unscaledDeltaTime; if (dt < .1f) smooth = Mathf.Lerp(smooth, dt, .06f); sharp = Mathf.Clamp(sharp, floor, top); if (Time.unscaledTime < stepAt || Run.phase == "loading") return;
            if (Time.unscaledTime > forgetAt) tooMuch = 101;
            if (smooth > .0195f && sharp > floor) { tooMuch = sharp; forgetAt = Time.unscaledTime + 25; sharp = Mathf.Max(floor, sharp - 6); stepAt = Time.unscaledTime + .5f; }
            else if (smooth < .0175f && sharp + 3 < tooMuch && sharp < top) { sharp = Mathf.Min(top, sharp + 3); stepAt = Time.unscaledTime + 2; }
        }
#else
        static void Picture() { }
        static void Sharpness() { }
#endif

        // ---------- things in the air ----------
        static string ArmsName(string id) { return id == "molotov" ? "wildfire" : id == "frost" ? "whiteout" : id == "shock" ? "blackout" : id; }
        static GameObject LookOfShot(string id)
        {
            if (id == "acid") return Spittle.Make();
            if (id == "shell")
            {
                var g = GameObject.CreatePrimitive(id == "acid" ? PrimitiveType.Sphere : PrimitiveType.Capsule); Destroy(g.GetComponent<Collider>()); g.name = id; g.transform.localScale = id == "acid" ? Vector3.one * .2f : new Vector3(.04f, .05f, .04f);
                g.GetComponent<Renderer>().sharedMaterial = Play.Plain.Mat(id == "acid" ? new Color(.35f, .62f, .1f) : new Color(.3f, .28f, .2f), id == "acid"); return g;
            }
            var m = Make.Weapon(ArmsName(id), 0); return m ? m.gameObject : GameObject.CreatePrimitive(PrimitiveType.Sphere);
        }

        // ---------- supplies: real things from the town, small, each with its own light ----------
        static (string prop, float size) PropOf(string kind)
        {
            switch (kind)
            {
                case "crate": return ("old_military_crate", 0); case "health": return ("medical_box", .38f); case "ammo": return ("wooden_military_crate", .42f); case "shield": return ("industrial_pastic_container", .4f); case "grenade": return ("old_military_crate", .42f);
                case "freeze": return ("small_lpg_tank", .42f); case "nova": return ("propane_tank", .42f); case "overdrive": return ("portable_generator", .42f); default: return ("vintage_suitcase", .45f);
            }
        }
        static GameObject LookOfSupply(string kind)
        {
            var root = new GameObject("supply " + kind); var (prop, size) = PropOf(kind); var prefab = Resources.Load<GameObject>("World/P/" + prop); var colour = new Color(1, .8f, .5f); foreach (var k in Play.Supplies.Kinds) if (k.id == kind) colour = k.colour;
            if (prefab)
            {
                var g = Instantiate(prefab, root.transform); g.transform.localPosition = Vector3.zero; foreach (var b in g.GetComponentsInChildren<MonoBehaviour>()) Destroy(b);
                foreach (var c in g.GetComponentsInChildren<Collider>()) if (size > 0) { c.enabled = false; Destroy(c); } else c.gameObject.layer = Layer.Prop;
                var box = new Bounds(); bool any = false; foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!any) box = r.bounds; else box.Encapsulate(r.bounds); any = true; }
                float s = size > 0 && any ? size / Mathf.Max(.05f, Mathf.Max(box.size.x, box.size.y, box.size.z)) : 1; g.transform.localScale *= s; g.transform.localPosition = new Vector3(-box.center.x * s, -box.min.y * s, -box.center.z * s);
            }
            var l = FxLight.Make(root.transform, LightType.Point, "glow"); l.transform.localPosition = Vector3.up * (size > 0 ? .55f : 1.1f); l.color = colour; l.range = size > 0 ? 2.6f : 4; l.intensity = size > 0 ? 14 : 26; return root;
        }
    }
}

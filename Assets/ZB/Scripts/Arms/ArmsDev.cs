using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

// For looking at the weapons and effects alone: a wet street at night with one sodium lamp and moonlight, a wall, a table.
//   ArmsDev.Night()                       build the street (play mode)
//   ArmsDev.Table("carbine", 0..3)        one weapon close up, on the table
//   ArmsDev.LineUp("near" | "shoulder" | "top", tier)     all of them in a row
//   ArmsDev.Hand("carbine", tier, "shoulder" | "aim" | "top" | "side")    held by the hero at the game's distances
//   ArmsDev.Strip("carbine", 6)           a reload in six moments
namespace ZB
{
    public static class ArmsDev
    {
#if !ZB_WEB
        static GameObject stage; static readonly List<GameObject> shown = new List<GameObject>(); public static Transform wall;
        static Material Lit(Color c, float smooth, float metal = 0) { var m = new Material(Shader.Find("HDRP/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); return m; }
        static Material Town(string n, Color c, float smooth) { var m = Resources.Load<Material>("Town/M/" + n); if (!m) return Lit(c, smooth); m = new Material(m);
            if (m.shader.name == "HDRP/Lit") { m.SetFloat("_UVBase", 5); m.SetFloat("_TexWorldScale", .33f); m.SetTextureScale("_BaseColorMap", Vector2.one); if (n == "asphalt") { m.SetFloat("_SmoothnessRemapMin", .60f); m.SetFloat("_SmoothnessRemapMax", 1); m.SetColor("_BaseColor", new Color(.55f, .55f, .58f)); } HDMaterial.ValidateMaterial(m); } return m; }

        static GameObject Box(Vector3 at, Vector3 size, Material m, int layer) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(stage.transform); g.transform.position = at; g.transform.localScale = size; g.layer = layer; g.GetComponent<Renderer>().sharedMaterial = m; return g; }

        public static string Night()
        {
            if (stage) return "there";
            stage = new GameObject("night"); foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.gameObject.SetActive(false);
            var v = stage.AddComponent<Volume>(); v.isGlobal = true; v.priority = 5; var p = v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var ex = p.Add<Exposure>(); ex.mode.Override(ExposureMode.Fixed); ex.fixedExposure.Override(3f); var env = p.Add<VisualEnvironment>(); env.skyType.Override((int)SkyType.Gradient); env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            var sky = p.Add<GradientSky>(); sky.top.Override(new Color(.10f, .15f, .28f)); sky.middle.Override(new Color(.16f, .18f, .24f)); sky.bottom.Override(new Color(.05f, .05f, .06f)); sky.skyIntensityMode.Override(SkyIntensityMode.Exposure); sky.exposure.Override(2.2f);
            var fog = p.Add<Fog>(); fog.enabled.Override(true); fog.meanFreePath.Override(90); fog.baseHeight.Override(0); fog.maximumHeight.Override(22); fog.enableVolumetricFog.Override(true); fog.albedo.Override(new Color(.75f, .80f, .9f)); fog.depthExtent.Override(40);
            var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES); var bl = p.Add<Bloom>(); bl.intensity.Override(.18f); bl.scatter.Override(.68f); bl.threshold.Override(.9f); var ssr = p.Add<ScreenSpaceReflection>(); ssr.enabled.Override(true); ssr.tracing.Override(RayCastingMode.RayMarching); var ao = p.Add<ScreenSpaceAmbientOcclusion>(); ao.intensity.Override(1.4f);

            var ground = Town("asphalt", new Color(.045f, .045f, .048f), .72f); var plaster = Town("enduit_a", new Color(.42f, .38f, .30f), .25f);
            Box(new Vector3(0, -.5f, 0), new Vector3(60, 1, 60), ground, Layer.Ground); wall = Box(new Vector3(0, 2.6f, 7), new Vector3(16, 5.2f, .4f), plaster, Layer.Prop).transform; Box(new Vector3(-7.5f, 2, 0), new Vector3(.4f, 4, 14), plaster, Layer.Prop);
            Lamp(new Vector3(2.3f, 4.7f, 3.4f), new Color(1, .60f, .26f), 26000, 78, 60); Lamp(new Vector3(-1.2f, 5.2f, 2.2f), new Color(1, .78f, .55f), 9000, 78, 60); Lamp(new Vector3(-6, 4.8f, -4), new Color(1, .60f, .26f), 26000, 78, 60); Lamp(new Vector3(6.5f, 2.6f, 6.4f), new Color(.30f, 1, .55f), 200, 0, 0);
            var moon = new GameObject("moon"); moon.transform.SetParent(stage.transform); moon.transform.rotation = Quaternion.Euler(48, -38, 0); moon.AddHDLight(LightType.Directional); var ml = moon.GetComponent<Light>(); ml.color = new Color(.58f, .72f, 1); ml.intensity = 7; ml.shadows = LightShadows.Soft; moon.GetComponent<HDAdditionalLightData>().EnableShadows(true);
            Shader.SetGlobalFloat("_Wet", 1); var cam = Camera.main; cam.allowHDR = true; cam.nearClipPlane = .03f; View("shoulder"); return "night";
        }
        static void Lamp(Vector3 p, Color c, float lumen, float angle, float down)
        {
            var g = new GameObject("lamp"); g.transform.SetParent(stage.transform); g.transform.position = p; g.transform.rotation = Quaternion.Euler(90, 0, 0); bool spot = angle > 0; g.AddHDLight(spot ? LightType.Spot : LightType.Point); var l = g.GetComponent<Light>(); if (spot) { l.spotAngle = 120; l.innerSpotAngle = 40; }
            l.color = c; l.intensity = lumen / (4 * Mathf.PI); l.range = 18; var h = g.GetComponent<HDAdditionalLightData>(); h.EnableShadows(spot); h.affectsVolumetric = true;
        }

        /// The game's cameras, for something standing at the origin and facing the wall.
        public static string View(string v)
        {
            var c = Camera.main; var t = c.transform;
            switch (v)
            {
                case "top": c.fieldOfView = 35; t.rotation = Quaternion.Euler(54, 0, 0); t.position = new Vector3(0, 1, 1.5f) - t.forward * 15; break;
                case "topnear": c.fieldOfView = 35; t.rotation = Quaternion.Euler(54, 0, 0); t.position = new Vector3(0, 1, 0) - t.forward * 5; break;
                case "aim": c.fieldOfView = 44; t.position = new Vector3(.45f, 1.62f, -1.25f); t.rotation = Quaternion.Euler(4, -3, 0); break;
                case "side": c.fieldOfView = 34; t.position = new Vector3(2.1f, 1.5f, .9f); t.rotation = Quaternion.LookRotation(new Vector3(0, 1.32f, .42f) - t.position); break;
                case "wide": c.fieldOfView = 50; t.position = new Vector3(4.6f, 2.0f, -3.2f); t.rotation = Quaternion.LookRotation(new Vector3(0, 1.0f, 2.6f) - t.position); break;
                case "hit": c.fieldOfView = 40; t.position = new Vector3(3.0f, 1.7f, 1.9f); t.rotation = Quaternion.LookRotation(new Vector3(0, .85f, 3.9f) - t.position); break;
                case "wall": c.fieldOfView = 40; t.position = new Vector3(1.6f, 1.6f, 4.4f); t.rotation = Quaternion.LookRotation(new Vector3(0, 1.3f, 6.8f) - t.position); break;
                case "ground": c.fieldOfView = 44; t.position = new Vector3(1.5f, 1.7f, .2f); t.rotation = Quaternion.LookRotation(new Vector3(0, 0, 2.2f) - t.position); break;
                default: c.fieldOfView = 58; t.position = new Vector3(.62f, 1.75f, -2.05f); t.rotation = Quaternion.Euler(5, -2, 0); break;
            }
            return v;
        }
        public static string Wipe() { foreach (var g in shown) if (g) Object.Destroy(g); shown.Clear(); return "ok"; }
        static T Keep<T>(T c) where T : Component { shown.Add(c.gameObject); return c; }

        /// One weapon lying close to the lens under a warm lamp, for judging the surface. turn walks round it.
        public static string Table(string id, int tier = 0, float turn = 0, float zoom = 1)
        {
            Night(); Wipe(); WeaponLight.Wanted = false; var w = Keep(Make.Weapon(id, tier)); w.transform.position = new Vector3(0, 1.2f, 0); w.transform.rotation = Quaternion.Euler(0, 90 + turn, 0); var b = Bounds(w); w.transform.position += new Vector3(0, 1.2f, 0) - b.center; b = Bounds(w);
            var c = Camera.main; c.fieldOfView = 24; float size = Mathf.Max(b.size.x, b.size.y * 1.5f, b.size.z * .6f); c.transform.position = new Vector3(0, 1.2f, 0) + new Vector3(0, .28f, -1).normalized * size / zoom * 1.72f; c.transform.LookAt(new Vector3(0, 1.2f, 0));
            var k = Keep(new GameObject("key").transform); Studio(k, new Vector3(-1.1f, 2.3f, -1.0f), new Color(1, .74f, .48f), 60); Studio(k, new Vector3(1.3f, 1.6f, .8f), new Color(.55f, .72f, 1), 45); Studio(k, new Vector3(.4f, .5f, -1.3f), new Color(.8f, .9f, 1), 8); return b.size.ToString("F2");
        }
        static void Studio(Transform parent, Vector3 p, Color c, float cd) { var g = new GameObject("l"); g.transform.SetParent(parent); g.transform.position = p; g.AddHDLight(LightType.Point); var l = g.GetComponent<Light>(); l.color = c; l.intensity = cd; l.range = 6; l.shapeRadius = .12f; }
        static Bounds Bounds(Component w) { var b = new Bounds(); bool any = false; foreach (var r in w.GetComponentsInChildren<MeshRenderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } return b; }

        static readonly string[] Everything = { "carbine", "smg", "shotgun", "marksman", "launcher", "flame", "arc", "revolver", "katana", "dual", "axe", "hammer", "spear", "frag", "wildfire", "whiteout", "blackout" };
        /// All weapons in two columns on a dark board, or lying on the street for the top camera.
        public static string LineUp(string how = "near", int tier = 0)
        {
            Night(); Wipe(); WeaponLight.Wanted = false; var c = Camera.main; int i = 0;
            foreach (var id in Everything)
            {
                var w = Keep(Make.Weapon(id, tier)); if (how == "top") { w.transform.position = new Vector3((i % 6 - 2.5f) * 1.25f, 1.1f, (i / 6) * 1.8f - .6f); w.transform.rotation = Quaternion.Euler(0, 0, 0); }
                else { int col = i % 3, row = i / 3; w.transform.rotation = Quaternion.Euler(0, 90, 0); w.transform.position = Vector3.zero; var b = Bounds(w); float s = Mathf.Min(1.05f / b.size.x, .52f / b.size.y, 1.6f); w.transform.localScale = Vector3.one * s; b = Bounds(w); w.transform.position += new Vector3((col - 1) * 1.22f, 3.0f - row * .46f, 2) - b.center; }
                i++;
            }
            if (how == "top") View("top"); else { c.fieldOfView = 30; c.transform.position = new Vector3(0, 1.88f, -3.4f); c.transform.rotation = Quaternion.identity; var k = Keep(new GameObject("key").transform); Studio(k, new Vector3(-2.2f, 4.2f, -.4f), new Color(1, .76f, .52f), 150); Studio(k, new Vector3(2.6f, 2.0f, .4f), new Color(.55f, .72f, 1), 90); Studio(k, new Vector3(0, .2f, -1), new Color(.8f, .9f, 1), 30); }
            return "ok";
        }

        /// Held in front of a stand-in, as the game shows it.
        public static WeaponModel held;
        public static string Hand(string id, int tier = 0, string view = "shoulder", bool torch = true)
        {
            Night(); Wipe(); WeaponLight.Wanted = torch; held = Keep(Make.Weapon(id, tier)); bool blade = Armoury.Melee(id); held.transform.position = new Vector3(.16f, blade ? 1.05f : 1.38f, .34f); held.transform.rotation = blade ? Quaternion.Euler(-38, -14, 0) : Quaternion.identity;
            var body = Keep(StandIn.Body("rook", new Color(.10f, .11f, .10f), 1.78f)); body.gameObject.layer = 0; foreach (var col in body.GetComponentsInChildren<Collider>()) col.enabled = false; View(view); return "ok";
        }

        /// Asks Make.Weapon for every id in every tier and says what is missing.
        public static string Check()
        {
            string r = ""; int n = 0;
            foreach (var id in Everything) for (int t = 0; t < 4; t++)
            {
                var w = Make.Weapon(id, t); n++; if (!(w is Gun)) { r += id + " is a stand-in\n"; Object.Destroy(w.gameObject); continue; }
                var g = (Gun)w; string miss = ""; if (!w.muzzle) miss += " muzzle"; bool thrown = System.Array.IndexOf(Armoury.Thrown, id) >= 0; if (w.melee && (!w.tipA || !w.tipB)) miss += " tips"; if (!thrown && !w.gripL) miss += " gripL"; if (!thrown && !w.melee && !w.sight) miss += " sight"; if (!thrown && !w.melee && !w.magazine) miss += " magazine"; if (!thrown && !w.melee && !g.Torch) miss += " torch";
                w.Fire(); w.Reload(.3f); w.Heat(1); w.Reload(-1); var b = Bounds(w); if (t == 0) r += id + " " + (b.size * 100).ToString("F0") + "cm "; if (miss != "") r += "[t" + t + " lacks" + miss + "] "; Object.Destroy(w.gameObject);
            }
            return n + " asked\n" + r;
        }

        /// A reload seen at n moments, side by side.
        public static string Strip(string id, int tier = 0, int n = 6)
        {
            Table(id, tier); var first = shown[0]; var b = Bounds(first.transform); first.SetActive(false); float gap = b.size.x * 1.12f, h = b.size.y * 1.35f;
            for (int i = 0; i < n; i++) { var w = Keep(Make.Weapon(id, tier)); w.transform.rotation = Quaternion.Euler(0, 90, 0); w.transform.position = first.transform.position + new Vector3((i % 3 - 1) * gap, -(i / 3) * h * 1.5f, 0); w.Reload(i == 0 ? .001f : (float)i / n + .04f); }
            var c = Camera.main; c.transform.position = new Vector3(0, 1.2f - h * .75f, -gap * 3.4f); c.transform.LookAt(new Vector3(0, 1.2f - h * .75f, 0)); c.fieldOfView = 50; return "ok";
        }
        public static string Shoot(float heat = 0) { held.Fire(); held.Heat(heat); Ev.Shot(held.id, held.muzzle.position, held.muzzle.forward); return "ok"; }

        /// Saves what the camera sees. Used by drive.py: name without folder or ending.
        public static string Pic(string name) { Eye.file = "Captures/" + name + ".jpg"; return "Captures/" + name + ".jpg"; }
#endif
    }
}

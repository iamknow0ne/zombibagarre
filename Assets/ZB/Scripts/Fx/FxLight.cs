using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

// Lights for effects, and the list of nearby lamps that smoke, dust and blood are lit by.
// Strength is given as "how bright a grey wall one metre away looks, 1 being white", so effects keep their punch at any exposure.
namespace ZB
{
    public class FxLight : MonoBehaviour
    {
        // ---------- one place that knows the pipeline ----------
        static float gain = 1; static float gainAt = -9;
        const float Wall = 15.7f;       // pi over the grey of the wall

        /// Luminance that shows as white on screen with the exposure in use.
        public static float Gain
        {
            get
            {
                if (Time.unscaledTime - gainAt < .25f) return gain;
                gainAt = Time.unscaledTime; gain = 1;
#if !ZB_WEB
                var e = VolumeManager.instance.stack?.GetComponent<Exposure>(); if (e == null) return gain;
                float ev = e.mode.value == ExposureMode.Fixed ? e.fixedExposure.value - e.compensation.value : e.mode.value == ExposureMode.UsePhysicalCamera ? 8 : (e.limitMin.value + e.limitMax.value) * .5f - e.compensation.value;
                gain = 1.2f * Mathf.Pow(2, ev);
#endif
                return gain;
            }
        }

        public static Light Make(Transform parent, LightType type, string name)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
#if !ZB_WEB
            g.AddHDLight(type); var l = g.GetComponent<Light>();
#else
            var l = g.AddComponent<Light>(); l.type = type;
#endif
            l.shadows = LightShadows.None; l.enabled = false; return l;
        }
        public static void Set(Light l, float strength)
        {
#if !ZB_WEB
            l.intensity = strength * Gain * Wall;      // candela
#else
            l.intensity = strength * 5;
#endif
        }
        /// The same measure for a lamp somebody else placed.
        static float Strength(Light l)
        {
#if !ZB_WEB
            return l.intensity / (Gain * Wall);
#else
            return l.intensity / 5;
#endif
        }
        public static void Shadows(Light l, bool on, float haze = 1)
        {
            l.shadows = on ? LightShadows.Hard : LightShadows.None;
#if !ZB_WEB
            var h = l.GetComponent<HDAdditionalLightData>(); h.EnableShadows(on); if (on) { h.SetShadowResolutionOverride(true); h.SetShadowResolution(512); h.shadowNearPlane = .24f; }
            h.affectsVolumetric = haze > 0; h.volumetricDimmer = haze;
#endif
        }

        /// A picture held in front of a spot light.
        public static void Pattern(Light l, Texture t)
        {
#if !ZB_WEB
            l.GetComponent<HDAdditionalLightData>().SetCookie(t);
#else
            l.cookie = t;
#endif
        }

        // ---------- flashes ----------
        struct Flash { public Light l; public float t, life, k; public bool steady; public Transform on; public Vector3 off; }
        const int Most = 10;                                       // lights alive at once; a new one takes over the weakest
        static FxLight I; readonly Flash[] flash = new Flash[Most];

        public static void Begin(Transform parent)
        {
            var g = new GameObject("lights"); g.transform.SetParent(parent, false); I = g.AddComponent<FxLight>();
            for (int i = 0; i < Most; i++) { I.flash[i].l = Make(g.transform, LightType.Point, "flash"); Shadows(I.flash[i].l, false, .6f); I.flash[i].t = 99; }
        }
        /// A light that jumps up and dies away. Strength as above.
        public static void Pop(Vector3 p, Color c, float strength, float life, float range) { Put(p, c, strength, life, range, false); }
        /// A light that has to be asked for again every frame or it goes out: burning ground, the flamethrower's jet.
        public static void Hold(int slot, Vector3 p, Color c, float strength, float range) { if (I && slot < held.Length) held[slot] = new Held { p = p, c = c, k = strength, r = range, until = Time.time + .12f }; }

        struct Held { public Vector3 p; public Color c; public float k, r, until; }
        static readonly Held[] held = new Held[6]; readonly Light[] heldL = new Light[6];

        static void Put(Vector3 p, Color c, float k, float life, float range, bool steady)
        {
            if (!I) return; int at = 0; float worst = 1e9f;
            for (int i = 0; i < Most; i++) { float now = I.flash[i].t >= I.flash[i].life ? -1 : I.flash[i].k * (1 - I.flash[i].t / I.flash[i].life); if (now < worst) { worst = now; at = i; } }
            ref var f = ref I.flash[at]; f.t = 0; f.life = life; f.k = k; f.steady = steady; f.l.transform.position = p; f.l.color = c; f.l.range = range; f.l.enabled = true; Set(f.l, k);
        }

        void Update()
        { using var part_ = GameDev.Within("fxlight");
            using var meter = Fx.Meter.Auto(); float dt = Time.deltaTime;
            for (int i = 0; i < Most; i++)
            {
                ref var f = ref flash[i]; if (!f.l.enabled) continue;
                f.t += dt; float q = 1 - f.t / f.life; if (q <= 0) { f.l.enabled = false; continue; }
                Set(f.l, f.k * q * q);
            }
            for (int i = 0; i < held.Length; i++)
            {
                bool on = Time.time < held[i].until; if (!on) { if (heldL[i] && heldL[i].enabled) heldL[i].enabled = false; continue; }
                if (!heldL[i]) { heldL[i] = Make(transform, LightType.Point, "held"); Shadows(heldL[i], false, .7f); }
                var l = heldL[i]; l.transform.position = held[i].p; l.color = held[i].c; l.range = held[i].r; Set(l, held[i].k); if (!l.enabled) l.enabled = true;
            }
        }

        // ---------- what lights the smoke ----------
        static readonly List<Light> lamps = new List<Light>(); float listed = -9;
        const int Max = 8; static readonly Vector4[] P = new Vector4[Max], C = new Vector4[Max], D = new Vector4[Max]; readonly Light[] best = new Light[Max]; readonly float[] bestK = new float[Max];
        static readonly int idP = Shader.PropertyToID("_FxLP"), idC = Shader.PropertyToID("_FxLC"), idD = Shader.PropertyToID("_FxLD"), idN = Shader.PropertyToID("_FxLN"), idA = Shader.PropertyToID("_FxAmb");
        /// Faint light from the sky, in screen brightness. World may set it; night by default.
        public static Color Ambient = new Color(.016f, .020f, .028f);

        void LateUpdate()
        { using var part_ = GameDev.Within("fxlight late");
            using var meter = Fx.Meter.Auto();
            if (Time.unscaledTime - listed > 1) { listed = Time.unscaledTime; lamps.Clear(); foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) lamps.Add(l); }
            var cam = Camera.main; if (!cam) return;
            // what the camera looks at matters most, not the camera itself
            var at = cam.transform.position + cam.transform.forward * (cam.transform.forward.y < -.5f ? Mathf.Min(16, cam.transform.position.y / -cam.transform.forward.y) : 6); int n = 0;
            foreach (var l in lamps)
            {
                if (!l || !l.enabled || !l.gameObject.activeInHierarchy || l.type == LightType.Rectangle || l.type == LightType.Disc) continue;
                if (l.type == LightType.Directional) continue;
                float q = (l.transform.position - at).sqrMagnitude, reach = l.range + 12; if (q > reach * reach) continue;
                float k = Strength(l) * l.color.maxColorComponent / (q + 4); if (n < Max) { best[n] = l; bestK[n++] = k; continue; }
                int low = 0; for (int i = 1; i < Max; i++) if (bestK[i] < bestK[low]) low = i; if (k > bestK[low]) { best[low] = l; bestK[low] = k; }
            }
            for (int i = 0; i < n; i++)
            {
                var l = best[i]; var p = l.transform.position; P[i] = new Vector4(p.x, p.y, p.z, l.range); var c = l.color.linear * (Strength(l) * 5);     // the wall was one fifth grey; smoke brings its own colour
                if (l.useColorTemperature) c *= Mathf.CorrelatedColorTemperatureToRGB(l.colorTemperature); var e = (Vector4)c; e.w = l.type == LightType.Spot ? Mathf.Cos(l.innerSpotAngle * .5f * Mathf.Deg2Rad) : 1; C[i] = e; var f = l.transform.forward; D[i] = new Vector4(f.x, f.y, f.z, l.type == LightType.Spot ? Mathf.Cos(l.spotAngle * .5f * Mathf.Deg2Rad) : -2);
            }
            Shader.SetGlobalVectorArray(idP, P); Shader.SetGlobalVectorArray(idC, C); Shader.SetGlobalVectorArray(idD, D); Shader.SetGlobalFloat(idN, n); Shader.SetGlobalColor(idA, Ambient);
        }
        void OnDisable() { Shader.SetGlobalFloat(idN, 0); }
    }
}

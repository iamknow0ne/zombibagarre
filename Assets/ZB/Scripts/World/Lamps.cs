using System.Collections.Generic;
using UnityEngine;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB
{
    // Every light in the streets. Only the ones near the camera burn, and only the nearest few throw shadows;
    // the shadows of walls are kept, those of bodies are drawn anew each frame.
    public class Lamps : MonoBehaviour
    {
        public enum Mood { Steady, Tired, Fire, Beacon }
        class Lamp
        {
            public Light l; public Vector3 at; public float power, seed, reach, fade; public Mood mood; public bool night, wantsShadow, shadowed, dead, lit;
#if !ZB_WEB
            public HDAdditionalLightData hd;
#endif
        }
        static Lamps I; readonly List<Lamp> all = new(); readonly List<Lamp> order = new(); public static int Shadows = 5, Budget = 26; public static float Night = 1, Gain = 1; float next;
        static readonly Vector4[] pos = new Vector4[10], col = new Vector4[10];

        public static void Begin(Transform parent) { if (I) Destroy(I.gameObject); I = new GameObject("lamps").AddComponent<Lamps>(); I.transform.SetParent(parent, false); }

        // power in candela
        public static Light Spot(Vector3 at, Quaternion q, Color c, float power, float reach, float angle, bool shadow = true, Mood mood = Mood.Steady, bool nightOnly = false) => I ? I.Add(LightType.Spot, at, q, c, power, reach, angle, shadow, mood, nightOnly) : null;
        public static Light Point(Vector3 at, Color c, float power, float reach, bool shadow = false, Mood mood = Mood.Steady, bool nightOnly = false) => I ? I.Add(LightType.Point, at, Quaternion.identity, c, power, reach, 0, shadow, mood, nightOnly) : null;

        Light Add(LightType type, Vector3 at, Quaternion q, Color c, float power, float reach, float angle, bool shadow, Mood mood, bool nightOnly)
        {
            var g = new GameObject(type == LightType.Spot ? "spot" : "point"); g.transform.SetParent(transform, false); g.transform.SetPositionAndRotation(at, q); var l = g.AddComponent<Light>(); l.type = type; l.color = c; l.useColorTemperature = false; l.range = reach; if (type == LightType.Spot) { l.spotAngle = angle; l.innerSpotAngle = angle * .25f; }
            l.shadows = LightShadows.None; l.enabled = false; var a = new Lamp { l = l, at = at, power = power, reach = reach, seed = Random.value * 99, mood = mood, night = nightOnly, wantsShadow = shadow };
#if !ZB_WEB
            var hd = a.hd = g.AddComponent<HDAdditionalLightData>(); l.lightUnit = UnityEngine.Rendering.LightUnit.Candela; l.shapeRadius = .09f; hd.volumetricDimmer = type == LightType.Spot ? 1.5f : .8f; if (mood == Mood.Fire) hd.volumetricDimmer = .18f; hd.fadeDistance = 95; // fire lights what is near it, not the air of the whole street
            hd.shadowFadeDistance = 60; hd.volumetricFadeDistance = 60; hd.SetShadowResolutionOverride(true); hd.SetShadowResolution(1024); hd.normalBias = .9f; hd.shadowNearPlane = type == LightType.Point ? .62f : .3f; hd.affectsVolumetric = true;
            if (mood is Mood.Steady or Mood.Tired) { hd.shadowUpdateMode = ShadowUpdateMode.OnDemand; hd.alwaysDrawDynamicShadows = true; hd.preserveCachedShadow = false; }
#endif
            l.intensity = power; all.Add(a); return l;
        }
        public static void Remove(Light l) { if (!I || !l) return; I.all.RemoveAll(a => a.l == l); I.order.Clear(); Destroy(l.gameObject); }

        // Shot out, or the wall it hung on is gone.
        public static bool Out(Vector3 p, float r)
        {
            if (!I) return false; bool any = false; foreach (var a in I.all) if (!a.dead && a.l && a.mood != Mood.Fire && (a.at - p).sqrMagnitude < r * r) { a.dead = true; a.l.enabled = false; any = true; } return any;
        }
        // Walls have moved: the kept shadows nearby are stale.
        public static void Redraw(Vector3 p, float r)
        {
#if !ZB_WEB
            if (I) foreach (var a in I.all) if (a.shadowed && a.l && a.hd.shadowUpdateMode == ShadowUpdateMode.OnDemand && (a.at - p).magnitude < r + a.reach) a.hd.RequestShadowMapRendering();
#endif
        }

        void LateUpdate()
        { using var part_ = GameDev.Within("lamps late");
            var cam = Camera.main; if (!cam) return; var eye = cam.transform; Vector3 look = eye.position + eye.forward * 9; if (Run.heroBody) look = Vector3.Lerp(look, Run.heroBody.transform.position, .5f); next -= Time.deltaTime;
            if (next <= 0 || order.Count == 0)
            {
                next = .2f; order.Clear(); foreach (var a in all) if (a.l && !a.dead && (!a.night || Night > .01f)) { a.fade = (a.at - look).magnitude - a.reach * .4f; order.Add(a); } order.Sort((x, y) => x.fade.CompareTo(y.fade)); int s = 0;
                for (int i = 0; i < order.Count; i++) { var a = order[i]; a.lit = i < Budget && a.fade < 70; a.l.enabled = a.lit; bool sh = a.lit && a.wantsShadow && s < Shadows; if (sh) s++; if (sh == a.shadowed) continue; a.shadowed = sh; a.l.shadows = sh ? LightShadows.Soft : LightShadows.None;
#if !ZB_WEB
                    a.hd.EnableShadows(sh); if (sh && a.hd.shadowUpdateMode == ShadowUpdateMode.OnDemand) a.hd.RequestShadowMapRendering();
#endif
                }
            }
            float t = Time.time; int n = 0; bool someone = Run.heroBody; Vector3 chest = someone ? Run.heroBody.transform.position + Vector3.up * 1.3f : Vector3.zero;
            for (int i = 0; i < order.Count; i++)
            {
                var a = order[i]; if (!a.lit || !a.l) continue; float k = a.night ? Night : 1, x = t + a.seed;
                if (a.mood == Mood.Tired) k *= Mathf.PerlinNoise(x * 7, a.seed) > .32f ? 1 - .08f * Mathf.PerlinNoise(x * 31, 0) : .12f; else if (a.mood == Mood.Fire) k *= .62f + .55f * Mathf.PerlinNoise(x * 6.5f, a.seed) + .18f * Mathf.PerlinNoise(x * 19, a.seed); else if (a.mood == Mood.Beacon) a.l.transform.rotation = Quaternion.Euler(8, x * 210, 0);
                // The eye would close a little for someone right under a lamp; the picture must not burn there either.
                if (someone) k *= Mathf.Lerp(.30f, 1, Mathf.Clamp01(((a.at - chest).magnitude - 1.4f) / 4.6f));
                a.l.intensity = a.power * k * Gain * Mathf.Clamp01((70 - a.fade) / 12); if (n < 10) { pos[n] = new Vector4(a.at.x, a.at.y, a.at.z, a.reach); var c = a.l.color * a.l.intensity; col[n++] = new Vector4(c.r, c.g, c.b, a.l.type == LightType.Spot ? 1 : 0); }
            }
            for (; n < 10; n++) col[n] = Vector4.zero; Shader.SetGlobalVectorArray("_ZBLampP", pos); Shader.SetGlobalVectorArray("_ZBLampC", col);
        }
    }
}

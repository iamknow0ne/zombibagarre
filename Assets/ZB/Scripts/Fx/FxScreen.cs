using UnityEngine;
#if !ZB_WEB
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
#endif

// What the hero's own state does to the picture: a hit that closes in at the edges, low health that drains colour, and bullet time.
namespace ZB
{
    public class FxScreen : MonoBehaviour
    {
        static FxScreen I; float hurt, focus, focusTo, kick;
#if !ZB_WEB
        Volume pain, slow; Vignette painV, slowV; ColorAdjustments painC, slowC; ChromaticAberration painA, slowA;
#endif
        public static void Begin(Transform parent)
        {
            var g = new GameObject("screen"); g.transform.SetParent(parent, false); I = g.AddComponent<FxScreen>(); I.Build();
        }
        void Build()
        {
#if !ZB_WEB
            pain = Make("hurt", 60); painV = pain.profile.Add<Vignette>(); painV.color.Override(new Color(.16f, .004f, .002f)); painV.intensity.Override(.46f); painV.smoothness.Override(.62f);
            painC = pain.profile.Add<ColorAdjustments>(); painC.saturation.Override(-42); painC.contrast.Override(14); painA = pain.profile.Add<ChromaticAberration>(); painA.intensity.Override(.22f);
            slow = Make("focus", 61); slowV = slow.profile.Add<Vignette>(); slowV.color.Override(new Color(.004f, .010f, .018f)); slowV.intensity.Override(.27f); slowV.smoothness.Override(.75f);
            slowC = slow.profile.Add<ColorAdjustments>(); slowC.saturation.Override(-34); slowC.contrast.Override(4); slowC.postExposure.Override(.45f); slowC.colorFilter.Override(new Color(.88f, .97f, 1.06f)); slowA = slow.profile.Add<ChromaticAberration>(); slowA.intensity.Override(.10f);
#endif
        }
#if !ZB_WEB
        Volume Make(string n, float priority) { var g = new GameObject(n); g.transform.SetParent(transform, false); var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = priority; v.weight = 0; v.profile = ScriptableObject.CreateInstance<VolumeProfile>(); return v; }
#endif
        /// 0..1: how much a blow took, against full health.
        public static void Hurt(float part) { if (!I) return; I.hurt = Mathf.Clamp01(I.hurt + .35f + part * 1.6f); I.kick = 1; }
        public static void Focus(bool on) { if (I) I.focusTo = on ? 1 : 0; }

        void Update()
        { using var part_ = GameDev.Within("fxscreen");
            float dt = Time.unscaledDeltaTime; hurt = Mathf.MoveTowards(hurt, 0, dt * .75f); kick = Mathf.MoveTowards(kick, 0, dt * 4); focus = Mathf.MoveTowards(focus, focusTo, dt * (focusTo > focus ? 6 : 2.5f));
            // under a third of health the edges stay closed and beat slowly
            float part = Run.healthMax > 0 ? Run.health / Run.healthMax : 1; float low = Run.phase == "play" || Run.phase == "boot" ? Mathf.Clamp01((.34f - part) / .34f) : 0; float beat = low > 0 ? .5f + .5f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.unscaledTime * 5.2f)), 6) : 0;
#if !ZB_WEB
            float w = Mathf.Clamp01(Mathf.Max(hurt * .85f, low * (.40f + .25f * beat))); Weigh(pain, w); painA.intensity.value = .10f + .45f * kick; float f = focus * focus * (3 - 2 * focus); Weigh(slow, f);
#endif
        }
#if !ZB_WEB
        static void Weigh(Volume v, float w) { if (v.enabled != w > .002f) v.enabled = w > .002f; v.weight = w; }
#endif
        public static void Clear() { if (I) { I.hurt = I.kick = I.focusTo = 0; } }
    }
}

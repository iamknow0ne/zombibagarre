using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB
{
    // Sky, moon and sun, fog, rain, lightning, exposure and the film look.
    public class Climate : MonoBehaviour
    {
        public static Climate I; public float hour = 3, wet = 1, rain, storm, mist, wind = .35f; float toRain, toStorm, toMist, toWet = 1, flash, nextFlash = 6; public string kind = "clear";
        Transform fall; static readonly Vector2 Wind = new(.82f, .57f);
        static readonly int ClimateId = Shader.PropertyToID("_ZBClimate"), WindId = Shader.PropertyToID("_ZBWind"), SkyId = Shader.PropertyToID("_ZBSky");
        public static System.Action<float> Lightning = delegate { };   // seconds until the thunder

        public static Climate Begin(Transform parent) { if (I) Destroy(I.gameObject); I = new GameObject("climate").AddComponent<Climate>(); I.transform.SetParent(parent, false); I.Build(); return I; }

        public void Weather(string k, bool now = false)
        {
            kind = k; toRain = k == "rain" ? .55f : k == "storm" ? 1 : 0; toStorm = k == "storm" ? 1 : 0; toMist = k == "fog" ? 1 : k == "clear" ? 0 : .35f; toWet = k == "clear" ? .86f : k == "fog" ? .9f : 1; if (now) { rain = toRain; storm = toStorm; mist = toMist; wet = toWet; }
        }

        void Update()
        { using var part_ = GameDev.Within("climate");
            float d = Time.deltaTime; rain = Mathf.MoveTowards(rain, toRain, d * .12f); storm = Mathf.MoveTowards(storm, toStorm, d * .1f); mist = Mathf.MoveTowards(mist, toMist, d * .08f); wet = Mathf.MoveTowards(wet, toWet, d * (toWet > wet ? .05f : .008f)); wind = Mathf.Lerp(.3f, 1f, storm);
            if (storm > .5f) { nextFlash -= d; if (nextFlash < 0) { nextFlash = Random.Range(5f, 16f); flash = Random.Range(.6f, 1); Lightning(Random.Range(.4f, 3.5f)); } }
            flash = Mathf.MoveTowards(flash, 0, d * 2.2f); Wounds.Tick(d); Apply();
        }
        float Flash => flash <= 0 ? 0 : flash * (Mathf.PerlinNoise(Time.time * 26, 0) > .42f ? 1 : .2f);

#if !ZB_WEB
        float high; public VolumeProfile look; HDRISky sky; PhysicallyBasedSky day; VisualEnvironment env; Fog fog; Exposure ex; ColorAdjustments grade; WhiteBalance white; IndirectLightingController ambient; Bloom bloom; FilmLens lens; ScreenSpaceReflection ssr; ShadowsMidtonesHighlights smh; Light sun; HDAdditionalLightData sunData; Vignette vig; ScreenSpaceAmbientOcclusion ssao; GlobalIllumination gi;
        T Add<T>() where T : VolumeComponent => look.Add<T>(false);
        // numbers one may want to turn while looking
        public static float EV = .75f, Moon = 12f, SkyNits = 2.4f, Ambient = 2.1f, FogLength = 52; public static float TopLift = 1.05f; public static bool FromAbove; public static float High;      // 0 in the street, 1 on the roofs: up there the moon is what one sees by

        void Build()
        {
            look = ScriptableObject.CreateInstance<VolumeProfile>(); var v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10; v.profile = look;
            env = Add<VisualEnvironment>(); env.skyType.Override((int)SkyType.HDRI); env.cloudType.Override(0); env.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            sky = Add<HDRISky>(); sky.hdriSky.Override(Resources.Load<Cubemap>("World/sky_night")); sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier); sky.rotation.Override(200); sky.updateMode.Override(EnvironmentUpdateMode.OnChanged);
            day = Add<PhysicallyBasedSky>(); day.updateMode.Override(EnvironmentUpdateMode.OnChanged);
            fog = Add<Fog>(); fog.enabled.Override(true); fog.enableVolumetricFog.Override(true); fog.baseHeight.Override(-1); fog.maximumHeight.Override(16); fog.meanFreePath.Override(FogLength); fog.maxFogDistance.Override(700); fog.albedo.Override(new Color(.80f, .87f, 1f)); fog.anisotropy.Override(.35f); fog.depthExtent.Override(46); fog.fogControlMode = FogControl.Manual; fog.screenResolutionPercentage.Override(12.5f); fog.volumeSliceCount.Override(64); fog.denoisingMode.Override(FogDenoisingMode.Reprojection); fog.colorMode.Override(FogColorMode.SkyColor); fog.globalLightProbeDimmer.Override(.35f); fog.multipleScatteringIntensity.Override(0);
            ex = Add<Exposure>(); ex.mode.Override(ExposureMode.Fixed);
            ssr = Add<ScreenSpaceReflection>(); ssr.enabled.Override(true); ssr.usedAlgorithm.Override(ScreenSpaceReflectionAlgorithm.PBRAccumulation); ssr.quality.Override(1); ssr.minSmoothness = .52f; ssr.smoothnessFadeStart = .66f;
            ssao = Add<ScreenSpaceAmbientOcclusion>(); ssao.intensity.Override(1.5f); ssao.radius.Override(1.6f); ssao.directLightingStrength.Override(.2f); ssao.quality.Override(1);
            var cs = Add<ContactShadows>(); cs.enable.Override(true); cs.length.Override(.12f); cs.maxDistance.Override(30); var ms = Add<MicroShadowing>(); ms.enable.Override(true); ms.opacity.Override(.8f);
            var sh = Add<HDShadowSettings>(); sh.maxShadowDistance.Override(56); sh.cascadeShadowSplitCount.Override(2); sh.cascadeShadowSplit0.Override(.36f);
            gi = Add<GlobalIllumination>(); gi.enable.Override(false); gi.quality.Override(1); gi.fullResolutionSS.Override(false);
            bloom = Add<Bloom>(); bloom.intensity.Override(.17f); bloom.scatter.Override(.70f); bloom.threshold.Override(0); bloom.quality.Override(1); var tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.External); tone.lutTexture.Override(Film.Lut()); tone.lutContribution.Override(1);
            lens = Add<FilmLens>(); foreach (var p in lens.parameters) p.overrideState = true; lens.amount.value = 1; lens.highlight.value = .62f; lens.shadow.value = .80f; lens.detail.value = 1.15f; lens.halation.value = .16f; lens.night.value = .35f;
            grade = Add<ColorAdjustments>(); grade.contrast.Override(9); grade.saturation.Override(-6); white = Add<WhiteBalance>(); white.temperature.Override(1); smh = Add<ShadowsMidtonesHighlights>(); smh.shadows.Override(new Vector4(.97f, .99f, 1.04f, 0)); smh.highlights.Override(new Vector4(1.03f, 1, .96f, 0));
            vig = Add<Vignette>(); vig.intensity.Override(.24f); vig.smoothness.Override(.55f); var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin2); grain.intensity.Override(.16f); var mb = Add<MotionBlur>(); mb.intensity.Override(.25f); mb.maximumVelocity.Override(70); mb.cameraMotionBlur.Override(false); var ca = Add<ChromaticAberration>(); ca.intensity.Override(.03f);
            ambient = Add<IndirectLightingController>(); ambient.indirectDiffuseLightingMultiplier.Override(1); ambient.reflectionLightingMultiplier.Override(1);
            var foliage = Resources.Load<DiffusionProfileSettings>("World/foliage"); if (foliage) { var dl = Add<DiffusionProfileList>(); dl.diffusionProfiles.Override(new[] { foliage }); }
            var g = new GameObject("moon"); g.transform.SetParent(transform, false); sun = g.AddComponent<Light>(); sun.type = LightType.Directional; sun.useColorTemperature = false; sunData = g.AddComponent<HDAdditionalLightData>(); sunData.angularDiameter = 1.1f; sunData.EnableShadows(true); sun.shadows = LightShadows.Soft; sunData.SetShadowResolutionOverride(true); sunData.SetShadowResolution(2048); sunData.useContactShadow.useOverride = true; sunData.useContactShadow.@override = true; sunData.interactsWithSky = true; sunData.volumetricDimmer = 1; sun.lightUnit = LightUnit.Lux;
            Rain(); Apply();
        }

        // another town, another sky
        Color moonlight = new(.70f, .82f, 1f); public void Air(string picture, float turn, Color haze, Color moon) { var c = Resources.Load<Cubemap>(picture); if (c) sky.hdriSky.Override(c); sky.rotation.Override(turn); fog.albedo.Override(haze); moonlight = moon; }

        static float SS(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        void Apply()
        {
            high = Mathf.MoveTowards(high, High, Time.deltaTime * 1.4f); float up1 = Mathf.SmoothStep(0, 1, high);
            float up = Mathf.Sin((hour - 6.2f) / 12 * Mathf.PI) * 42, light = SS(-4, 10, up); bool isDay = light > .02f && hour > 5 && hour < 20; Lamps.Night = 1 - SS(-2, 5, up); float night = 1 - light;
            env.skyType.value = (int)(isDay ? SkyType.PhysicallyBased : SkyType.HDRI); sky.active = !isDay; day.active = isDay; sky.multiplier.Override(SkyNits * (1 - .35f * storm) * (1 + 9 * Flash)); float sunK = isDay ? 1 : 0;
            sun.transform.rotation = isDay ? Quaternion.Euler(Mathf.Max(up, 2), Mathf.Lerp(80, 280, (hour - 6) / 12), 0) : Quaternion.Euler(44, 38, 0); sun.color = isDay ? Color.Lerp(new Color(1, .62f, .36f), new Color(1, .96f, .9f), SS(0, 18, up)) : Color.Lerp(moonlight, new Color(.82f, .90f, 1), Flash);
            sun.intensity = isDay ? Mathf.Lerp(400, 70000, SS(-1, 25, up)) * (1 - .85f * Mathf.Max(rain, mist)) : Mathf.Lerp(Moon, Mathf.Min(Moon * 4.2f, 46), up1) * (1 - .45f * Mathf.Max(storm, mist)) + 300 * Flash;
            ex.fixedExposure.Override(Mathf.Lerp(EV - (FromAbove ? TopLift : 0) - (FromAbove ? .15f : .55f) * up1, 9.9f - 1.2f * Mathf.Max(rain, mist), Mathf.Pow(sunK * SS(-4, 25, up), .35f))); ambient.indirectDiffuseLightingMultiplier.value = Mathf.Lerp(Ambient, 2.2f, light);
            fog.meanFreePath.value = Mathf.Lerp(FogLength * (FromAbove ? Mathf.Lerp(2.1f, .95f, up1) : Mathf.Lerp(1, 1.5f, up1)), FromAbove ? 30 : 17, mist) / (1 + .25f * rain) * Mathf.Lerp(1, 7, light); fog.maximumHeight.value = Mathf.Lerp(15, 26, mist); lens.night.value = .12f * night; grade.saturation.value = Mathf.Lerp(-3, -7, night);
            Shader.SetGlobalVector(ClimateId, new Vector4(wet, rain, Time.time, Flash)); Shader.SetGlobalVector(WindId, new Vector4(Wind.x, 0, Wind.y, wind)); Shader.SetGlobalVector(SkyId, isDay ? new Vector4(900, 960, 1000, 0) : new Vector4(.55f, .72f, 1.0f, 0) * (1.5f + 40 * Flash));
            var cam = Camera.main; if (fall && cam) { fall.gameObject.SetActive(rain > .01f); fall.position = cam.transform.position; }
        }

        // three settings for the menu: 0 light, 1 normal, 2 everything
        public void Quality(int q)
        {
            ssr.quality.value = q == 2 ? 2 : 1; ssr.enabled.value = q > 0; ssao.quality.value = q; fog.volumeSliceCount.value = q == 0 ? 40 : q == 1 ? 64 : 96; gi.enable.value = q == 2; Lamps.Shadows = q == 0 ? 1 : q == 1 ? 2 : 3; QualitySettings.meshLodThreshold = q == 0 ? 8 : q == 1 ? 5 : 3; Lamps.Budget = q == 0 ? 16 : 26; sunData.SetShadowResolution(q == 0 ? 1024 : 2048);
        }
#else
        void Build() { Rain(); } void Apply() { Shader.SetGlobalVector(ClimateId, new Vector4(wet, rain, Time.time, Flash)); Shader.SetGlobalVector(WindId, new Vector4(Wind.x, 0, Wind.y, wind)); }
        public void Quality(int q) { }
#endif

        // One mesh of streaks that the shader wraps round the camera.
        void Rain()
        {
            var sh = Resources.Load<Shader>("Sh/TownRain"); if (!sh) return; const int n = 15000; var v = new Vector3[n * 4]; var u = new Vector2[n * 4]; var c = new Color[n * 4]; var t = new int[n * 6]; var r = new System.Random(5); float F() => (float)r.NextDouble();
            for (int i = 0; i < n; i++) { var p = new Vector3(F(), F(), F()); var k = new Color(F(), F(), F(), (i + .5f) / n); for (int j = 0; j < 4; j++) { v[i * 4 + j] = p; c[i * 4 + j] = k; u[i * 4 + j] = new Vector2(j == 1 || j == 2 ? 1 : -1, j > 1 ? 1 : -1); } int q = i * 4, w = i * 6; t[w] = q; t[w + 1] = q + 1; t[w + 2] = q + 2; t[w + 3] = q; t[w + 4] = q + 2; t[w + 5] = q + 3; }
            var m = new Mesh { name = "rain", indexFormat = IndexFormat.UInt32, vertices = v, uv = u, colors = c, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 60) }; var g = new GameObject("rain"); fall = g.transform; fall.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = new Material(sh); mr.shadowCastingMode = ShadowCastingMode.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }
}

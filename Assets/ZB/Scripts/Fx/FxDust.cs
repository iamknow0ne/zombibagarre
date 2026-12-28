using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Everything that floats: smoke, dust, flame, sparks, embers, droplets. One particle system per kind, all fed from code,
// so a hundred effects at once are still a dozen draw calls.
namespace ZB
{
    public enum Puff { Smoke, Plume, Blast, Fire, Lick, Spark, Ember, Glow, Drop, Mist, Water, Frost }

    public class FxDust : MonoBehaviour
    {
        static FxDust I; readonly ParticleSystem[] kinds = new ParticleSystem[System.Enum.GetValues(typeof(Puff)).Length];
        static ParticleSystem.EmitParams ep;
        /// Turned down by the game when a frame gets heavy: 1 everything .. .3 the essentials.
        public static float Amount = 1;

        // how a kind behaves; sizes are multiples over life, times fractions of life
        struct Way
        {
            public string mat; public int max, sheet; public float gravity, stretch, grow0, grow1, fadeIn, fadeOut, drag, wander; public bool blend, loop, foot; public float skip, rush;   // skip: where on the sheet it starts; rush: how far it has got after a tenth of its life
        }

        public static void Begin(Transform parent)
        {
            var g = new GameObject("dust"); g.transform.SetParent(parent, false); I = g.AddComponent<FxDust>();
            I.Add(Puff.Smoke, new Way { mat = "smoke", max = 320, sheet = 8, blend = true, skip = .30f, rush = .50f, gravity = -.012f, grow0 = .55f, grow1 = 1.35f, fadeIn = .02f, fadeOut = .75f, drag = 2.4f, wander = .10f });
            I.Add(Puff.Plume, new Way { mat = "plume", max = 160, sheet = 8, blend = true, loop = true, gravity = -.02f, grow0 = .45f, grow1 = 1.7f, fadeIn = .22f, fadeOut = .75f, drag = .25f, wander = .22f });
            I.Add(Puff.Blast, new Way { mat = "blast", max = 24, sheet = 8, blend = true, foot = true, skip = .045f, rush = .17f, gravity = 0, grow0 = 1, grow1 = 1.12f, fadeIn = 0, fadeOut = .45f, drag = 1 });
            I.Add(Puff.Fire, new Way { mat = "fire", max = 260, sheet = 8, blend = true, loop = true, foot = true, grow0 = .85f, grow1 = 1.05f, fadeIn = .20f, fadeOut = .28f });
            I.Add(Puff.Lick, new Way { mat = "lick", max = 260, sheet = 8, blend = true, skip = .05f, rush = .17f, gravity = -.10f, grow0 = .55f, grow1 = 1.5f, fadeIn = 0, fadeOut = .3f, drag = 1.6f, wander = .25f });
            I.Add(Puff.Spark, new Way { mat = "spark", max = 900, gravity = 1.1f, stretch = .030f, grow0 = 1, grow1 = .35f, fadeOut = .5f, drag = 1.2f });
            I.Add(Puff.Ember, new Way { mat = "ember", max = 500, gravity = -.06f, stretch = .012f, grow0 = 1, grow1 = .3f, fadeOut = .6f, drag = .9f, wander = .9f });
            I.Add(Puff.Glow, new Way { mat = "glow", max = 80, grow0 = 1, grow1 = .7f, fadeOut = .9f });
            I.Add(Puff.Drop, new Way { mat = "drop", max = 900, gravity = 1, stretch = .020f, grow0 = 1, grow1 = .8f, fadeOut = .2f, drag = .25f });
            I.Add(Puff.Mist, new Way { mat = "mist", max = 160, sheet = 8, blend = true, skip = .32f, rush = .52f, gravity = .10f, grow0 = .4f, grow1 = 1.5f, fadeIn = .02f, fadeOut = .85f, drag = 3.2f });
            I.Add(Puff.Water, new Way { mat = "water", max = 500, gravity = 1, stretch = .016f, grow0 = 1, grow1 = .7f, fadeOut = .3f, drag = .2f });
            I.Add(Puff.Frost, new Way { mat = "smoke", max = 160, sheet = 8, blend = true, skip = .45f, rush = .60f, gravity = .06f, grow0 = .5f, grow1 = 1.9f, fadeIn = .03f, fadeOut = .8f, drag = 1.8f, wander = .12f });
        }

        void Add(Puff kind, Way w)
        {
            var g = new GameObject(kind.ToString()); g.transform.SetParent(transform, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = w.max; m.gravityModifier = w.gravity; m.playOnAwake = false; m.loop = true; m.startSpeed = 0; m.ringBufferMode = ParticleSystemRingBufferMode.PauseUntilReplaced; m.ringBufferMode = ParticleSystemRingBufferMode.Disabled;
            var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false;
            var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, w.grow0, 0, (w.grow1 - w.grow0) * 2.2f), new Keyframe(1, w.grow1, 0, 0)));
            var gr = new Gradient(); var ak = w.fadeIn > 0 ? new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, w.fadeIn), new GradientAlphaKey(1, 1 - w.fadeOut), new GradientAlphaKey(0, 1) } : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1 - w.fadeOut), new GradientAlphaKey(0, 1) };
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, ak); var cl = p.colorOverLifetime; cl.enabled = true; cl.color = gr;
            if (w.drag > 0) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = 1000; l.dampen = 0; l.drag = w.drag; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false; }
            if (w.wander > 0) { var n = p.noise; n.enabled = true; n.strength = w.wander; n.frequency = .7f; n.scrollSpeed = .3f; n.quality = ParticleSystemNoiseQuality.Medium; }
            if (w.sheet > 1)
            {
                var ts = p.textureSheetAnimation; ts.enabled = true; ts.numTilesX = ts.numTilesY = w.sheet; ts.animation = ParticleSystemAnimationType.WholeSheet; ts.frameOverTime = new ParticleSystem.MinMaxCurve(1, w.loop ? AnimationCurve.Linear(0, 0, 1, 1) : Frames(w.skip, w.rush)); ts.cycleCount = 1;
                if (w.loop) ts.startFrame = new ParticleSystem.MinMaxCurve(0, .999f);
            }
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Resources.Load<Material>("Fx/fx_" + w.mat); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; r.maxParticleSize = 1.4f; r.allowRoll = true; r.sortMode = ParticleSystemSortMode.Distance;
            if (w.stretch > 0) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = w.stretch; r.lengthScale = 1.2f; r.sortMode = ParticleSystemSortMode.None; }
            if (w.foot) r.pivot = new Vector3(0, .42f, 0);     // flames stand on their base
            if (w.blend) r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend });
            p.Play(); kinds[(int)kind] = p;
        }

        // things that burst go fast at first and then linger
        static AnimationCurve Frames(float skip, float rush)
        {
            var c = new AnimationCurve(new Keyframe(0, skip), new Keyframe(.10f, Mathf.Max(rush, skip + .08f)), new Keyframe(.40f, Mathf.Max(rush, skip) + (.985f - rush) * .42f), new Keyframe(1, .985f)); for (int i = 0; i < 4; i++) c.SmoothTangents(i, 0); return c;
        }

        /// One particle. turn in degrees, under -999 for a random one; frames mirrored at random when flip is on.
        public static void Emit(Puff k, Vector3 p, Vector3 v, float size, float life, Color c, float turn = -9999)
        {
            if (!I) return; if (Amount < 1 && k != Puff.Blast && k != Puff.Fire && Random.value > Amount) return;
            ep = default; ep.position = p; ep.velocity = v; ep.startSize = k == Puff.Smoke || k == Puff.Mist || k == Puff.Frost ? size * 1.6f : size;   // that sheet leaves a wide margin
            ep.startLifetime = life; ep.startColor = c; ep.rotation = turn < -999 ? Random.value * 360 : turn; ep.randomSeed = (uint)Random.Range(1, int.MaxValue);
            I.kinds[(int)k].Emit(ep, 1);
        }
        public static int Alive { get { int n = 0; if (I) foreach (var p in I.kinds) n += p.particleCount; return n; } }
        public static void Clear() { if (I) foreach (var p in I.kinds) p.Clear(); }
    }
}

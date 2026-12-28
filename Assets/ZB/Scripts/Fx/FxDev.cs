using System.Collections;
using System.IO;
using UnityEngine;

// Fires any effect on the dev street and photographs it as it unfolds, at exact moments whatever the frame rate.
//   FxDev.Sheet("explode", "wide", 8, .06)   eight moments .06 s apart, into Captures/fx_explode_wide.jpg
//   FxDev.Do("bullet_stone")                 just does it
//   FxDev.Speed(.2)                          slow motion
//   FxDev.Fight(20)                          a heavy fight for the profiler, 20 seconds
namespace ZB
{
    public class FxDev : MonoBehaviour
    {
#if !ZB_WEB
        static FxDev I; static FxDev Me { get { if (!I) { I = new GameObject("fxdev").AddComponent<FxDev>(); DontDestroyOnLoad(I.gameObject); } return I; } }
        static Body target; static Transform box;

        static Vector3 Wall(float x = 0, float y = 1.4f) { return new Vector3(x, y, 6.8f); }
        static Vector3 Gun { get { return ArmsDev.held && ArmsDev.held.muzzle ? ArmsDev.held.muzzle.position : new Vector3(.16f, 1.45f, .9f); } }
        static Body Target(float z = 3)
        {
            if (!target) { target = Make.Foe("walker", 3); foreach (var c in target.GetComponentsInChildren<Collider>()) c.gameObject.layer = Layer.Limb; }
            target.transform.position = new Vector3(0, 0, z); target.transform.rotation = Quaternion.Euler(0, 180, 0); return target;
        }
        public static string Speed(float k) { Time.timeScale = k; return "ok"; }

        /// Runs one effect by name. A few take the gun held by ArmsDev.Hand.
        public static string Do(string what)
        {
            ArmsDev.Night(); var f = Vector3.forward; var part = what.Split('_'); string arg = part.Length > 1 ? part[1] : "";
            switch (part[0])
            {
                case "shot": if (!ArmsDev.held || ArmsDev.held.id != arg) ArmsDev.Hand(arg, 0, ""); var g = ArmsDev.held; g.Fire(); Ev.Shot(arg, g.muzzle.position, f); Ev.Tracer(g.muzzle.position, Wall(.16f), f); if (arg != "flame" && arg != "launcher" && arg != "arc") Ev.Impact(Wall(.16f), Vector3.back, f, Surf.Plaster, Dmg.Bullet); break;
                case "bullet": var s = (Surf)System.Enum.Parse(typeof(Surf), arg, true); if (part.Length > 2) Ev.Impact(new Vector3(0, 0, 2.2f), Vector3.up, new Vector3(0, -.5f, 1).normalized, s, Dmg.Bullet); else Ev.Impact(Wall(Random.Range(-.6f, .6f), Random.Range(1, 1.8f)), Vector3.back, f, s, Dmg.Bullet); break;
                case "blade": Ev.Impact(Wall(), Vector3.back, Vector3.right, Surf.Stone, Dmg.Blade); break;
                case "blood": var b = Target(arg == "wall" ? 5.6f : 3); Ev.FoeHit(b, new Hit { amount = arg == "big" ? 120 : 55, dir = f, point = new Vector3(0, 1.35f, b.transform.position.z), type = arg == "big" ? Dmg.Blade : Dmg.Bullet, crit = arg == "big" }); break;
                case "pool": Fx.Pool(new Vector3(0, .1f, 2.2f), 1.1f, .8f); Fx.Smear(new Vector3(-1.4f, 0, 1.6f), new Vector3(-.3f, 0, 2.1f), .3f); break;
                case "steps": Fx.Pool(new Vector3(0, .1f, 1), .9f, .1f); Me.StartCoroutine(Walk()); break;
                case "explode": Ev.Blast(new Vector3(0, .2f, 3), 3, Dmg.Blast); break;
                case "firebomb": Ev.Blast(new Vector3(0, .1f, 3), 2.6f, Dmg.Fire); Ev.Fire(new Vector3(0, .1f, 3), 1.9f, 6); break;
                case "ground": Ev.Fire(new Vector3(0, .1f, 3), 1.6f, 12); break;
                case "frost": Ev.Blast(new Vector3(0, .1f, 3), 2.8f, Dmg.Frost); break;
                case "shock": Ev.Blast(new Vector3(0, .1f, 3), 2.8f, Dmg.Shock); break;
                case "slam": Fx.Slam(new Vector3(0, 0, 2.6f), 1.6f); break;
                case "burn": Fx.Burn(Target(), 6); break;
                case "jolt": Ev.FoeHit(Target(), new Hit { type = Dmg.Shock, amount = 40 }); break;
                case "bolt": Fx.Bolt(Gun, new Vector3(.6f, 1.3f, 6)); break;
                case "flame": Me.StartCoroutine(Me.Hose(3)); break;
                case "swing": Me.StartCoroutine(Me.Cut(arg == "" ? "katana" : arg)); break;
                case "hurt": Run.healthMax = 100; Ev.HeroHurt(new Hit { amount = 30, point = Vector3.up, dir = f, type = Dmg.Shock }); break;
                case "focus": Ev.Focus(true); break;
                case "unfocus": Ev.Focus(false); break;
                case "brass": for (int i = 0; i < 24; i++) { FxBits.Throw((Bit)(i % 5), new Vector3(Random.Range(-.3f, .3f), 1.2f, 1.4f), Random.insideUnitSphere * 1.4f + Vector3.up, 1); } break;
                case "broke": Ev.Broke(new Vector3(0, 1.6f, 6.4f), Surf.Plaster, 1.6f); break;
                case "clear": Fx.Clear(); if (target) Destroy(target.gameObject); break;
                default: return "no such effect";
            }
            return "ok";
        }
        static IEnumerator Walk() { yield return new WaitForSeconds(.2f); for (int i = 0; i < 9; i++) { Ev.Step(Surf.Asphalt, new Vector3(i % 2 == 0 ? -.10f : .10f, 0, 1 + i * .38f), .5f); yield return new WaitForSeconds(.02f); } }
        IEnumerator Hose(float s) { if (!ArmsDev.held || ArmsDev.held.id != "flame") ArmsDev.Hand("flame", 0, ""); float end = Time.time + s, next = 0; while (Time.time < end) { if (Time.time >= next) { next = Time.time + .065f; if (!ArmsDev.held) yield break; var m = ArmsDev.held.muzzle; Ev.Shot("flame", m.position, Quaternion.Euler(3, Mathf.Sin(Time.time * 2) * 10, 0) * Vector3.forward); } yield return null; } }
        IEnumerator Cut(string id)
        {
            ArmsDev.Hand(id, 2, ""); var w = ArmsDev.held.transform; Ev.Swing(id, w.position, .6f); float t = 0; while (t < .24f) { t += Time.deltaTime; float u = Mathf.SmoothStep(0, 1, t / .22f); w.rotation = Quaternion.Euler(Mathf.Lerp(-38, 34, u), Mathf.Lerp(82, -78, u), 0); w.position = new Vector3(Mathf.Lerp(.3f, -.1f, u), 1.35f, .4f); yield return null; }
        }

        // ---------- photographs of an effect as it unfolds ----------
        static string busy = "";
        public static string Busy() { return busy; }
        /// Plays an effect at a fixed clock and puts n moments, step seconds apart, on one sheet. first: seconds before the first picture.
        public static string Sheet(string what, string view = "wide", int n = 8, float step = .06f, float first = .02f, int cols = 4)
        {
            busy = what; Me.StartCoroutine(Me.Shoot(what, view, n, step, first, cols)); return "started";
        }
        IEnumerator Shoot(string what, string view, int n, float step, float first, int cols)
        {
            ArmsDev.Night(); Do("clear"); if (what.StartsWith("shot_")) ArmsDev.Hand(what.Substring(5), 0, view); else if (what != "flame" && !what.StartsWith("swing")) ArmsDev.Wipe(); ArmsDev.View(view); yield return new WaitForSeconds(.4f);
            Time.captureDeltaTime = Mathf.Min(1 / 60f, step); for (int i = 0; i < 6; i++) yield return null;
            Do(what); if (what == "flame" || what.StartsWith("swing")) ArmsDev.View(view); const int W = 800, H = 450; int rows = (n + cols - 1) / cols; var sheet = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false); float t0 = Time.time;
            for (int i = 0; i < n; i++)
            {
                while (Time.time - t0 < first + i * step - .001f) yield return null; yield return null; var rt = Camera.main.targetTexture; if (!rt) { yield return null; rt = Camera.main.targetTexture; }
                var small = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(rt, small); RenderTexture.active = small; sheet.ReadPixels(new Rect(0, 0, W, H), (i % cols) * W, sheet.height - (i / cols + 1) * H); RenderTexture.active = null; RenderTexture.ReleaseTemporary(small);
            }
            Time.captureDeltaTime = 0; sheet.Apply(); Directory.CreateDirectory("Captures"); File.WriteAllBytes("Captures/fx_" + what + "_" + view + ".jpg", sheet.EncodeToJPG(86)); Destroy(sheet); busy = "";
        }

        // ---------- load ----------
        static Unity.Profiling.ProfilerRecorder meter, garbage; static readonly FrameTiming[] times = new FrameTiming[1];
        /// Average cost of the effect scripts and the whole frame over the last seconds. Call once to start, again to read.
        public static string Cost()
        {
            FrameTimingManager.CaptureFrameTimings(); if (!meter.Valid) { meter = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Scripts, "ZB.Fx", 240, Unity.Profiling.ProfilerRecorderOptions.Default | Unity.Profiling.ProfilerRecorderOptions.SumAllSamplesInFrame); garbage = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 240); return "started"; }
            double a = 0, m = 0, g = 0; int n = meter.Count; for (int i = 0; i < n; i++) { double v = meter.GetSample(i).Value / 1e6; a += v; m = System.Math.Max(m, v); } for (int i = 0; i < garbage.Count; i++) g += garbage.GetSample(i).Value; FrameTimingManager.GetLatestTimings(1, times);
            return "scripts " + (a / System.Math.Max(1, n)).ToString("F2") + " ms, worst " + m.ToString("F2") + ", garbage " + (g / System.Math.Max(1, garbage.Count)).ToString("F0") + " B a frame, gpu " + times[0].gpuFrameTime.ToString("F1") + " ms, particles " + FxDust.Alive + ", marks " + FxMarks.Count + ", fires " + FxFire.Count;
        }
        public static string Fight(float seconds) { Me.StartCoroutine(Me.War(seconds)); return "ok"; }
        IEnumerator War(float seconds)
        {
            ArmsDev.Night(); ArmsDev.Wipe(); ArmsDev.View("top"); float end = Time.time + seconds, shot = 0, big = 0; int n = 0; var foes = new Body[12]; for (int i = 0; i < foes.Length; i++) { foes[i] = Make.Foe("walker", i); foes[i].transform.position = new Vector3(Random.Range(-5f, 5), 0, Random.Range(1f, 6)); }
            while (Time.time < end)
            {
                if (Time.time > shot)
                {
                    shot = Time.time + .075f; n++; var b = foes[n % foes.Length]; var at = b.transform.position + Vector3.up * 1.3f; var from = new Vector3(0, 1.4f, -1); var d = (at - from).normalized; Ev.Shot(n % 9 == 0 ? "shotgun" : "smg", from + d * .5f, d); Ev.Tracer(from + d * .5f, at, d); Ev.FoeHit(b, new Hit { amount = 35, dir = d, point = at, type = Dmg.Bullet });
                    if (n % 3 == 0) Ev.Impact(Wall(Random.Range(-4f, 4), Random.Range(.5f, 3)), Vector3.back, d, (Surf)(n % 5), Dmg.Bullet); FxBits.Throw(Bit.Pistol, from, Random.insideUnitSphere + Vector3.right, 1); if (n % 6 == 0) Fx.Pool(b.transform.position, 1);
                }
                if (Time.time > big) { big = Time.time + 1.6f; var p = new Vector3(Random.Range(-4f, 4), .1f, Random.Range(1f, 5)); Ev.Blast(p, 2.8f, (n / 21 % 4) switch { 0 => Dmg.Blast, 1 => Dmg.Fire, 2 => Dmg.Frost, _ => Dmg.Shock }); Ev.Fire(p, 1.4f, 5); }
                yield return null;
            }
            foreach (var b in foes) if (b) Destroy(b.gameObject);
        }
#endif
    }
}

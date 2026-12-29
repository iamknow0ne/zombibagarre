using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;

namespace ZB.Play
{
    // Questions to the built app while the bot plays (-zbbot): write a line into the bot folder's in.txt, read out.txt. Never listens otherwise.
    public static class BotAsk
    {
        static float next; static string Dir => Application.persistentDataPath + "/bot/";
        public static void Poll()
        {
            if (Time.realtimeSinceStartup < next) return; next = Time.realtimeSinceStartup + .2f; string f = Dir + "in.txt"; if (!File.Exists(f)) return; string q = File.ReadAllText(f).Trim(); File.Delete(f); string a; try { a = Answer(q.Split(' ')); } catch (System.Exception e) { a = e.ToString(); } File.WriteAllText(Dir + "out.txt", a);
        }
        static string Answer(string[] p)
        {
            var b = new StringBuilder(); var cam = Camera.main; var vols = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            switch (p[0])
            {
                case "pic": Eye.file = Dir + p[1] + ".jpg"; return Eye.file;
                case "frame": return GameDev.Frame();
                case "times": return GameDev.Times() + ", drawn at " + Joined.Join.sharp + " %";
                case "state": return GameDev.State(); case "foes": return GameDev.Foes(); case "click": return Ui.UiDev.Click(p[1]); case "stay": Bot.Stop(); return "the bot lets go"; case "win": return Trials.Victory(); case "tip": Run.device = p[2]; if (p[1] == "car") Garage.Lesson(); else Launcher.Teach(); return "told"; case "sit": return Trials.Sit(int.Parse(p[1]), int.Parse(p[2])); case "report": return (Trials.running ? "running\n" : "done\n") + Trials.report; case "at": return GameDev.At(float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
                case "wave": return GameDev.Jump(int.Parse(p[1]));
                case "view": return GameDev.View(p[1]);
                case "set": Settings.Set(p[1], float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture)); return "ok";
                case "god": return GameDev.God(true);
                case "vol": foreach (var v in vols) { var pr = v.profile; if (pr) foreach (var c in pr.components) if (c && c.GetType().Name == p[1]) { c.active = p[2] == "1"; b.Append(v.name + " "); } } return b.ToString();
                case "feature": { var d = cam.GetComponent<HDAdditionalCameraData>(); var fs = (FrameSettingsField)System.Enum.Parse(typeof(FrameSettingsField), p[1]); d.customRenderingSettings = true; d.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)fs] = true; d.renderingPathCustomFrameSettings.SetEnabled(fs, p[2] == "1"); return "ok"; }
                case "info":
                    void Say(string what, System.Func<object> f) { try { b.AppendLine(what + ": " + f()); } catch (System.Exception e) { b.AppendLine(what + ": failed, " + e.Message); } }
                    Say("pipeline", () => GraphicsSettings.currentRenderPipeline + ", live " + RenderPipelineManager.currentPipeline + ", quality " + QualitySettings.GetQualityLevel() + ", batch " + Application.isBatchMode);
                    Say("global settings", () => { GraphicsSettings.TryGetCurrentRenderPipelineGlobalSettings(out var g); return g; });
                    Say("cameras", () => { string t = ""; foreach (var c in Camera.allCameras) t += c.name + " at " + c.transform.position + " mask " + c.cullingMask + " target " + c.targetTexture + " fov " + c.fieldOfView + " hd " + (bool)c.GetComponent<HDAdditionalCameraData>() + "; "; return t; });
                    Say("volumes managed", () => VolumeManager.instance.isInitialized); Say("stack", () => VolumeManager.instance.stack);
                    foreach (var v in vols) Say("volume " + v.name, () => { string t = v.weight + " prio " + v.priority + " shared " + v.sharedProfile + " "; foreach (var c in v.profile.components) t += c ? c.GetType().Name + (c.active ? " " : "(off) ") : "null "; return t; });
                    Say("exposure", () => { var e = VolumeManager.instance.stack.GetComponent<Exposure>(); return e.mode.value + " " + e.fixedExposure.value; }); Say("tone", () => { var e = VolumeManager.instance.stack.GetComponent<Tonemapping>(); return e.mode.value + " " + e.lutTexture.value; });
                    Say("sky", () => VolumeManager.instance.stack.GetComponent<VisualEnvironment>().skyType.value); Say("lens", () => VolumeManager.instance.stack.GetComponent<FilmLens>().amount.value + " active " + VolumeManager.instance.stack.GetComponent<FilmLens>().IsActive());
                    Say("lens shader", () => Resources.Load<Shader>("Sh/FilmLens").isSupported + " " + Resources.Load<ComputeShader>("Sh/FilmLens")); Say("lights", () => Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length + ", renderers " + Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length); return b.ToString();
            }
            return "?";
        }
    }
}
#endif

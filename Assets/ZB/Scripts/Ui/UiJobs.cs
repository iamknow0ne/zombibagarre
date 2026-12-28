#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

// In a windowless editor, does what Logs/ui_jobs.txt asks, one line after another, and writes "done" to Logs/ui_done.txt.
// Compiling a line of C# per still takes seconds on a busy Mac; reading a line of text does not.
//   still <page> <width> <height> <density> <en|fr> <file>        photo        call <type> <static method>
namespace ZB.Ui
{
    public class UiJobs : MonoBehaviour
    {
        const string Todo = "Logs/ui_jobs.txt", Done = "Logs/ui_done.txt";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Go()
        {
            if (!Application.isBatchMode) return; var g = new GameObject("interface jobs"); DontDestroyOnLoad(g); g.AddComponent<UiJobs>();
        }

        IEnumerator Start()
        {
            while (true)
            {
                yield return new WaitForSecondsRealtime(.25f); if (!File.Exists(Todo)) continue;
                var lines = File.ReadAllLines(Todo); File.Delete(Todo); File.WriteAllText(Done, "");
                foreach (var l in lines) { if (l.Trim() == "") continue; var job = One(l.Trim().Split(' ')); while (true) { object now; try { if (!job.MoveNext()) break; now = job.Current; } catch (Exception e) { Debug.LogException(e); File.AppendAllText(Done, l + ": " + e.Message + "\n"); break; } yield return now; } }
                File.AppendAllText(Done, "done\n");
            }
        }

        static IEnumerator One(string[] a)
        {
            switch (a[0])
            {
                case "still":
                    int w = int.Parse(a[2]), h = int.Parse(a[3]); float dense = float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture); bool phone = Mathf.Min(w, h) <= 620; Txt.Lang = a[5] == "fr" ? 1 : 0;
                    if (!UiDev.Backdrop) UiDev.Behind("Tools/dl/behind.jpg"); Run.phase = "boot"; UiDev.Shot(a[6], w, h, dense, a[1] == "dead" ? 4.2f : 1.3f); yield return new WaitForSecondsRealtime(.15f); Set(a[1], phone);
                    float late = Time.realtimeSinceStartup + 30; while (UiDev.done == "" && Time.realtimeSinceStartup < late) yield return null; break;
                case "call": var r = Type.GetType(a[1]).GetMethod(a[2]).Invoke(null, a.Length > 3 ? new object[] { a[3] } : null); if (r is IEnumerator it) while (it.MoveNext()) yield return it.Current; break;
            }
        }

        static void Open(Page p) { Run.phase = "menu"; UiDev.Later(() => UiRoot.I.Push(p)); }
        static void Files(string tab) { DossierPage.group = tab; Open(new DossierPage()); }
        static void Form(string tab) { SettingsPage.group = tab; Open(new SettingsPage()); }

        static void Set(string page, bool phone)
        {
            Run.device = phone ? "touch" : "keyboard"; Run.hero = "rook"; UiDev.Mouse = new Vector2(.6f, .42f); void Busy() { UiDev.Later(UiDev.Busy, .5f); }
            switch (page)
            {
                case "title": Run.phase = "menu"; break; case "loading": Run.loading = .62f; Run.phase = "loading"; break;
                case "play": Open(new PlayPage()); break; case "arsenal": Open(new ArsenalPage()); break; case "survivor": Open(new SurvivorPage()); break; case "quit": Open(new QuitPage()); break;
                case "dossier": Files("town"); break; case "people": Files("people"); break; case "foes": Files("foes"); break; case "wardens": Files("wardens"); break;
                case "settings": Form("play"); break; case "sound": Form("sound"); break; case "keys": Form("controls"); break;
                case "pad": UiDev.Fight(); Run.device = "gamepad"; Run.phase = "cards"; break;
                case "cards": UiDev.Fight(); Run.phase = "cards"; break; case "pause": UiDev.Fight(); Run.phase = "pause"; break; case "dead": UiDev.Fight(); Run.phase = "dead"; break; case "won": UiDev.Fight(); Run.phase = "won"; break;
                case "hud": UiDev.Fight(View.Top, "carbine", "revolver"); Busy(); break;
                case "shoulder": UiDev.Fight(View.Shoulder); Run.aiming = true; Busy(); break;
                case "boss": UiDev.Fight(); Run.effects.Clear(); Run.hint = ""; UiDev.Warden(); Busy(); break;
                case "quiet": UiDev.Fight(View.Top, "katana"); Run.streak = 0; Run.hint = ""; Run.effects.Clear(); Run.health = 100; Run.armour = 0; Run.dodge = Run.focus = 1; break;
                case "low": UiDev.Fight(); Run.health = 17; Run.armour = 0; Run.focusOn = true; UiDev.Later(() => Run.focusOn = false, 3); Busy(); break;
                case "lull": UiDev.Fight(); Run.lull = 11.4f; Run.foesLeft = 0; Run.streak = 0; Run.hint = ""; UiDev.Later(() => Ev.WaveClear(7), .4f); break;
            }
        }
    }
}
#endif

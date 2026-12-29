using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZB.Play;

// The built app drives by itself and writes down how it went, then quits. Everything in one go, so that one start of the app answers all questions:
//   -zbtrial "lap saint-roch top saloon 45;circle saint-roch 3;boss port-des-cendres lorry"
// lap: DriveDev.Lap. circle: can a wave be won by driving round and running them over, without a shot? boss: the master of the town against a car.
// Results: <saves>/bot/trials.txt, a line each; pictures beside it.
namespace ZB
{
    public sealed class DriveTrials : MonoBehaviour
    {
        static string Plan { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-zbtrial"); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; } }
        public static readonly bool Asked = Plan != null; static Feed feed = new Feed { alone = true, device = "gamepad" };
        static string Dir => Application.isEditor ? "Captures/trials/" : Application.persistentDataPath + "/bot/"; static string plan;
        // The same from the tool bridge of an editor, where words are told apart by blanks: DriveTrials.Try("circle_saint-roch_3,boss_saint-roch_saloon").
        public static string Try(string what) { plan = what.Replace(',', ';').Replace('_', ' '); new GameObject("drive trials").AddComponent<DriveTrials>(); return plan; }
        public static string Said() { return File.Exists(Dir + "trials.txt") ? File.ReadAllText(Dir + "trials.txt") : ""; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (!Asked) return; var g = new GameObject("drive trials"); DontDestroyOnLoad(g); g.AddComponent<DriveTrials>(); }

        static void Say(string s) { Debug.Log("TRIAL " + s); File.AppendAllText(Dir + "trials.txt", s + "\n"); }
        IEnumerator Start()
        {
            plan ??= Plan; Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "trials.txt", ""); Garage.on = true; GameDev.deaf = true; while (!Game.Ready) yield return null; if (!Application.isEditor) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; } GameDev.Times(); yield return new WaitForSeconds(2);
            foreach (var one in plan.Split(';'))
            {
                var p = one.Trim().Split(' '); if (p.Length < 2) continue; yield return Night(p[1]); if (!Hero.I) { Say(one + ": the night did not begin"); continue; }
                if (p[0] == "lap") yield return Lap(p); else if (p[0] == "circle") yield return Circle(p[1], int.Parse(p[2])); else if (p[0] == "boss") yield return Against(p[1], p.Length > 2 ? p[2] : "saloon");
            }
            Say("done"); yield return null; if (Application.isEditor) Destroy(gameObject); else Application.Quit();
        }
        void LateUpdate() { if (Application.isEditor) Application.targetFrameRate = 60; }        // the world's test bridge holds an idle editor at six
        static IEnumerator Night(string town)
        {
            Controls.feed = feed; feed.Clear(); if (Run.phase != "menu") { Cmd.Quit(); yield return null; } GameDev.Go(town); for (float t = 0; t < 90 && !(Run.phase == "play" && Hero.I && Town.I && Town.I.id == town); t += Time.unscaledDeltaTime) yield return null; GameDev.god = false; yield return new WaitForSeconds(1);
        }

        static IEnumerator Lap(string[] p)
        {
            GameDev.Quiet(); yield return new WaitForSeconds(1.5f); DriveDev.Lap(p[2], p.Length > 4 ? float.Parse(p[4]) : 45, p.Length > 3 ? p[3] : "saloon", 12); yield return new WaitForSeconds(20); ScreenCapture.CaptureScreenshot(Dir + p[1] + "_" + p[2] + ".png");
            while (DriveDev.Report() == "driving") yield return null; Say(DriveDev.Report()); Say("   " + DriveDev.Trail()); Say("   " + GameDev.Times());
        }

        // ---------- can one win from behind the wheel? ----------
        static IEnumerator Circle(string town, int wave)
        {
            Cmd.SwitchView("top"); GameDev.Jump(wave); int kills0 = Run.kills, over0 = Car.runOver, cars = 0; float t = 0, driven = 0; string how = "time ran out"; Car last = null; yield return null; int total = Run.foesTotal; float picture = 25;
            while (t < 300)
            {
                float dt = Time.deltaTime; t += dt; if (t > picture) { ScreenCapture.CaptureScreenshot(Dir + "circle_" + town + "_" + wave + ".png"); picture = 999; } var h = Hero.I; if (!h || !h.Alive) { how = "the driver died"; break; } if (Run.phase == "cards" || Run.lull > 0) { how = "the wave is WON"; break; } if (Run.phase == "pause") Cmd.Resume(); if (dt <= 0) { yield return null; continue; }
                feed.Clear(); if (!h.Riding) { var c = Next(h); if (!c) { how = "no car left that runs"; break; } Walk(h, c); yield return null; continue; }
                if (h.car != last) { last = h.car; cars++; } driven += dt; if (h.car.Fuse >= 0 && h.car.Fuse < 1.6f || h.car.fuel <= 0 && Mathf.Abs(h.car.speed) < 1) { feed.Hold(Do.Interact, true); yield return null; feed.Clear(); yield return null; continue; }
                Hunt(h); yield return null;
            }
            feed.Clear(); Say("circle " + town + " wave " + wave + ": " + how + " after " + t.ToString("0") + " s, " + driven.ToString("0") + " of them at the wheel, " + cars + " cars, run over " + (Car.runOver - over0) + ", killed " + (Run.kills - kills0) + " of " + total + ", left " + Run.foesLeft + ", hero " + (Hero.I ? (int)Hero.I.health : 0) + " of " + (Hero.I ? (int)Hero.I.stats.maxHealth : 0) + ", last car " + (last ? (int)last.health + " of " + (int)last.kind.health + ", fuel " + (int)last.fuel : "gone") + (Hero.I && Hero.I.Riding ? ", died in the seat" : ""));
        }
        // The ordinary bot at the wheel for a while: walks to the nearest car, then hunts with it. False when there is none.
        public static bool Turn(Hero h, Feed with, float reach) { feed = with; if (h.Riding) { if (h.car.Fuse >= 0 && h.car.Fuse < 1.6f || h.car.fuel <= 0 || h.car.stage >= 3) return false; Hunt(h); return true; } var c = Next(h); if (!c || Geo.FlatDistance(c.Pos, h.Pos) > reach) return false; Walk(h, c); return true; }
        static Car Next(Hero h) { Car best = null; float d = 1e9f; foreach (var c in Car.all) if (c.Runs && !c.driven && c.stage < 3) { float x = Geo.FlatDistance(c.Pos, h.Pos); if (x < d) { d = x; best = c; } } return best; }
        static UnityEngine.AI.NavMeshPath nav; static readonly Vector3[] corners = new Vector3[64]; static float seek; static int count, at;
        static Vector3 Along(Vector3 from, Vector3 to, float radius)
        {
            nav ??= new UnityEngine.AI.NavMeshPath(); if (Time.time > seek || at >= count) { seek = Time.time + .7f; if (Nav.Sample(from, out var a, 5, radius) && Nav.Sample(to, out var b, 6, radius)) { UnityEngine.AI.NavMesh.CalculatePath(a, b, new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = Nav.TypeFor(radius), areaMask = -1 }, nav); count = nav.GetCornersNonAlloc(corners); at = 1; } }
            while (at < count - 1 && Geo.FlatDistance(corners[at], from) < (radius > .5f ? 5 : .8f)) at++; return at < count ? corners[at] : to;
        }
        static void Push(Vector3 way, float m = 1) { var f = Cams.Forward; feed.move = new Vector2(way.x * f.z - way.z * f.x, way.x * f.x + way.z * f.z) * m; }
        static void Walk(Hero h, Car c)
        {
            var o = c.transform.InverseTransformPoint(h.Pos); if (Mathf.Abs(o.x) < c.Half.x + 1 && Mathf.Abs(o.z) < c.Half.z + 1) { feed.Hold(Do.Interact, Time.frameCount % 6 < 3); return; } var side = c.Pos - c.transform.right * (c.Half.x + .8f); feed.Hold(Do.Sprint, true); Push(Geo.FlatDir(h.Pos, Along(h.Pos, side, .34f), h.facing));
        }
        // What a player who wants to win this way would do: at the nearest of them at full speed, through, round, and at the next.
        static Foe aim; static float aimFor;
        static void Hunt(Hero h)
        {
            var c = h.car; if ((aimFor -= Time.deltaTime) <= 0 || !aim || !aim.Alive) { aimFor = 2.5f; aim = null; float best = 1e9f; foreach (var f in Horde.alive) { if (!f.Alive || f.kind.mass > 2 && c.kind.mass < 3) continue; float d = Geo.FlatDistance(f.Pos, c.Pos), a = Vector3.Angle(c.Heading, f.Pos - c.Pos), s = d < 5 ? 40 + d : d + a * .12f; if (s < best) { best = s; aim = f; } } }
            if (!aim) { Push(Geo.FlatDir(c.Pos, Along(c.Pos, Town.I.start, .8f), c.Heading), .6f); return; } bool clear = Geo.Clear(c.Pos + Vector3.up, aim.Pos + Vector3.up); Push(Geo.FlatDir(c.Pos, clear ? aim.Pos : Along(c.Pos, aim.Pos, .8f), c.Heading));
        }

        // ---------- the master of the town against a car ----------
        static IEnumerator Against(string town, string id)
        {
            Cmd.SwitchView("top"); GameDev.Jump(4); Foe boss = null; for (float t = 0; t < 14 && !boss; t += Time.deltaTime) { foreach (var f in Horde.alive) if (f.kind.boss) boss = f; yield return null; } if (!boss) { Say("boss " + town + ": it never came"); yield break; } for (float t = 0; t < 12 && boss.Untouchable; t += Time.deltaTime) yield return null;
            var h = Hero.I; if (Nav.Sample(boss.Pos + Geo.FlatDir(boss.Pos, h.Pos, Vector3.back) * 22, out var near, 12, .8f)) h.Place(near); DriveDev.Ride(id); Controls.feed = feed; yield return new WaitForSeconds(.8f); if (!h.Riding) { Say("boss " + town + ": no room for the car"); yield break; }
            var c = h.car; float full = c.health, whole = boss.health, hero = h.health, clock = 0, top = 0, thrown = 0; int rams = 0; bool was = false; string end = "a minute passed"; var notes = new List<string>(); float lastCar = c.health, lastBoss = boss.health, hurtAt = 0;
            while (clock < 60)
            {
                clock += Time.deltaTime; if (!h || !h.Alive) { end = "the driver died"; break; } if (!h.Riding) { end = c && c.wrecked ? "the car was destroyed" : "the driver was out of it"; break; } if (!boss || !boss.Alive) { end = "the boss is DEAD"; break; }
                feed.Clear(); if (c.fuel <= 0) { end = "out of fuel"; break; } bool clear = Geo.Clear(c.Pos + Vector3.up, boss.Pos + Vector3.up); float d = Geo.FlatDistance(c.Pos, boss.Pos); Push(Geo.FlatDir(c.Pos, clear ? boss.Pos : Along(c.Pos, boss.Pos, .8f), c.Heading)); top = Mathf.Max(top, c.velocity.magnitude); bool touch = d < c.Half.z + boss.kind.radius + .5f; if (touch && !was) rams++; was = touch;
                if (Vector3.Dot(c.velocity, c.Heading) < -5) thrown += Time.deltaTime; if (lastCar - c.health > 45 && notes.Count < 10) { notes.Add(clock.ToString("0") + "s car -" + (lastCar - c.health).ToString("0") + " boss -" + (lastBoss - boss.health).ToString("0")); lastCar = c.health; lastBoss = boss.health; } if (clock - hurtAt > .5f) { hurtAt = clock; lastCar = c.health; lastBoss = boss.health; }
                if (rams == 2 && thrown >= 0 && touch) ScreenCapture.CaptureScreenshot(Dir + "boss_" + town + "_" + id + ".png"); yield return null;
            }
            feed.Clear(); Say("boss " + town + " " + id + ": " + end + " after " + clock.ToString("0") + " s, " + rams + " meetings, top " + top.ToString("0") + " m/s, car " + (c ? (int)c.health : 0) + " of " + (int)full + ", boss " + (boss ? (int)boss.health : 0) + " of " + (int)whole + ", hero " + (h ? (int)h.health : 0) + " of " + (int)hero + "; " + string.Join(", ", notes));
        }
    }
}

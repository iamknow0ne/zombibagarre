using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using ZB.Play;

// The heart of it: starts by itself in the Game scene, builds the town, and runs every system in one fixed order each frame.
namespace ZB
{
    public sealed class Game : MonoBehaviour
    {
        // Others add their loading work here (each gets a share of the bar), and things to do when a new run starts.
        public static readonly List<Func<IEnumerator>> Loading = new List<Func<IEnumerator>>(); public static Action Swept = delegate { };
        public static bool ownsPause = true, ownsPointer = true;       // false once an interface handles them
        public static Game I; public static bool Ready { get; private set; }
        readonly Rumble rumble = new Rumble(); bool building, repairing; string wantedHero = "rook", wantedWeapon = "carbine"; float phaseFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (SceneManager.GetActiveScene().name == "Game" && !I) new GameObject("game").AddComponent<Game>(); }

        void Awake()
        {
            I = this; Ready = false; Application.runInBackground = true; Physics.queriesHitTriggers = false; Physics.IgnoreLayerCollision(Layer.Actor, Layer.Actor, true); Time.maximumDeltaTime = .06f;
            Progress.Load(); Progress.Mirror(); Run.difficulty = Difficulty.All[(int)Settings.Get("difficulty")].id;
            Cmd.Start += StartRun; Cmd.Resume += Resume; Cmd.Pause += Pause; Cmd.Quit += Quit; Cmd.Restart += Restart; Cmd.SwitchView += SwitchView; Run.Pick += Match.Pick; Ev.Broke += OnBroke; Settings.Changed += OnSetting;
            Cams.SetUp(); Clock.Reset(); StartCoroutine(BuildTown());
        }
        void OnDestroy()
        {
            Cmd.Start -= StartRun; Cmd.Resume -= Resume; Cmd.Pause -= Pause; Cmd.Quit -= Quit; Cmd.Restart -= Restart; Cmd.SwitchView -= SwitchView; Run.Pick -= Match.Pick; Ev.Broke -= OnBroke; Settings.Changed -= OnSetting;
            rumble.Quiet(); Nav.Clear(); Time.timeScale = 1; Progress.Save(true); if (I == this) I = null; Ready = false;
        }
        static void OnBroke(Vector3 at, Surf s, float size) { Nav.Broken(size); }
        static void OnSetting(string id) { if (id == "difficulty" && Run.phase != "play") Run.difficulty = Difficulty.All[(int)Settings.Get("difficulty")].id; }

        // ---------- loading ----------
        // One failing step must not leave the player in front of a loading bar for ever.
        static bool Step(IEnumerator e) { try { return e.MoveNext(); } catch (Exception x) { Debug.LogException(x); return false; } }
        IEnumerator BuildTown()
        {
            building = true; Enter("loading"); Run.loading = 0; yield return null; Run.town = Campaign.Chosen; yield return Raise(.6f); var town = Town.I;
            for (int i = 0; i < Loading.Count; i++) { var step = Loading[i](); int beat = 0; while (Step(step)) { Run.loading = .65f + .34f * (i + 1 - Mathf.Exp(-beat++ / 60f)) / Loading.Count; yield return step.Current; } } yield return Rehearse(); Run.loading = 1; building = false; Ready = true; Cams.ForgetDrift(); Enter("menu"); if (Progress.problem != "") Ev.Note("Save", Progress.problem);
        }

        // Puts up the town in Run.town with its paths and people. `share` is how much of the bar that is worth.
        IEnumerator Raise(float share)
        {
            var town = Town.I ? Town.I : Make.Town(); Town.I = town; var work = town.Build(Run.town, 73); float shown = 0, real = 0; Run.loading = 0;
            while (work.MoveNext()) { if (Run.loading != shown) real = Run.loading; else real = Mathf.Min(1, real + .006f); shown = Run.loading = Mathf.Min(share, real * share); yield return work.Current; }
            Physics.SyncTransforms(); Run.loading = share; yield return Nav.Bake(town); yield return Folk.Arrive(); town.Hour(Campaign.Now.hour);
        }
        // Leaves one town for another: the old one is taken down and its memory given back before the new one is read.
        public static Func<IEnumerator> Newcomers;                                   // the people and the master of the new town
        IEnumerator Travel(string to, string hero, string weapon)
        {
            building = true; Ready = false; Sweep(); Enter("loading"); Run.loading = 0; yield return null; Folk.Leave(); Nav.Clear(); if (Town.I) Destroy(Town.I.gameObject); yield return null; yield return null; Town.I = null; yield return Resources.UnloadUnusedAssets(); GC.Collect(); yield return null;
            Run.town = to; yield return Raise(.88f); if (Newcomers != null) yield return Newcomers(); Run.loading = .94f; for (int i = 0; i < 16; i++) { Cams.Preview(Town.I.start, i); yield return null; } Cams.ForgetDrift(); Cams.Drift(.02f); for (int i = 0; i < 8; i++) yield return null; Run.loading = 1; building = false; Ready = true; if (hero != null) StartRun(hero, weapon); else Enter("menu");
        }

        // Everything that appears for the first time costs a pause: let it happen once behind the loading page, in front of the real lens.
        IEnumerator Rehearse()
        {
            var cast = new List<GameObject>(); Body b = null; try { b = Make.Hero(Survivors.LockOf(Progress.P.hero) == "" ? Progress.P.hero : "rook"); } catch (Exception x) { Debug.LogException(x); } if (b) cast.Add(b.gameObject); Cams.ForgetDrift(); Cams.Drift(.02f); yield return null;
            var foes = new List<Body>(); foreach (var k in new[] { "walker", "runner", "armored" }) { var f = Make.Foe(k, 5); if (f) foes.Add(f); yield return null; } var w = Make.Weapon("carbine", 0); if (w) cast.Add(w.gameObject); Supplies.Drop(Town.I.start, "ammo"); var c = Cams.cam.transform;
            for (int i = 0; i < 14; i++) { Cams.Drift(.02f); int n = 0; if (b) { b.transform.position = c.position + c.forward * 4 - Vector3.up; b.Drive(Vector3.zero, -c.forward, c.position, 0); } if (w) w.transform.position = c.position + c.forward * 2; foreach (var f in foes) { f.transform.position = c.position + c.forward * 6 + c.right * (n++ - 1) - Vector3.up; f.Drive(Vector3.zero, -c.forward, c.position, 0); } if (i == 4 && foes.Count > 0) Ev.Impact(foes[0].transform.position + Vector3.up, -c.forward, c.forward, Surf.Flesh, Dmg.Bullet); if (i == 6) Ev.Impact(c.position + c.forward * 3, Vector3.up, Vector3.down, Surf.Stone, Dmg.Bullet); yield return null; }
            if (foes.Count > 1) { var last = foes[foes.Count - 1]; foes.RemoveAt(foes.Count - 1); var h = new Hit { amount = 99, force = 40, type = Dmg.Bullet, point = last.transform.position + Vector3.up * 1.6f, dir = c.forward, normal = -c.forward, killing = true, weapon = "carbine", limb = Limb.Head }; last.Sever(Limb.Head, h); last.Die(h); for (int i = 0; i < 6; i++) yield return null; Swept(); }     // the first death
            for (int i = 0; i < 16; i++) { Cams.Preview(Town.I.start, i); yield return null; } Cams.ForgetDrift(); Cams.Drift(.02f); foreach (var f in foes) Horde.TakeAway(f); foreach (var g in cast) Destroy(g); Supplies.Clear(); Tells.Clear(); yield return null;
        }

        // ---------- phases ----------
        public void Enter(string phase)
        {
            if (Run.phase == phase) return; Run.phase = phase; phaseFor = 0; Controls.Forget(); if (phase != "play") { rumble.Quiet(); Focus.End(); } Pointer(); Ev.Phase(phase);
        }
        static void Pointer()
        {
            if (!ownsPointer) return; bool play = Run.phase == "play"; Cursor.lockState = !play ? CursorLockMode.None : Run.view == View.Shoulder ? CursorLockMode.Locked : CursorLockMode.Confined; Cursor.visible = !play;
        }

        void StartRun(string hero, string weapon)
        {
            if (!Ready || building) return; string town = Campaign.Chosen; if (Town.I.id != town) { StartCoroutine(Travel(town, hero, weapon)); return; } wantedHero = Survivors.LockOf(hero) == "" ? hero : "rook"; wantedWeapon = Arsenal.Has(weapon) && Progress.WeaponLock(weapon) == "" ? weapon : "carbine"; Progress.P.hero = wantedHero; Progress.P.weapon = wantedWeapon; Sweep();
            Run.hero = wantedHero; Run.difficulty = Difficulty.All[(int)Settings.Get("difficulty")].id; Match.Begin(); var at = Town.I.start; if (Nav.Sample(at, out var p, 8)) at = p; var h = Hero.Create(wantedHero, wantedWeapon, at + Vector3.up * .03f, rumble);
            Physics.SyncTransforms(); Focus.Reset(); Cams.Behind(h); Controls.Forget(); Enter("play"); Run.lull = 3.5f; Supplies.Crates(2); Supplies.RoofCrate();
        }
        // Empty the street. The town itself keeps its scars.
        void Sweep()
        {
            Match.Clear(); Horde.Clear(); Shots.Clear(); Tells.Clear(); Clock.Reset(); if (Hero.I) { var g = Hero.I.gameObject; Hero.I = null; Destroy(g); } Run.heroBody = null; Run.boss = null; Swept();
        }
        void Restart() { if (Ready) StartRun(wantedHero, wantedWeapon); }
        void Quit() { if (!Ready) return; Sweep(); Cams.ForgetDrift(); Enter("menu"); Progress.Save(true); }
        void Pause() { if (Run.phase == "play") Enter("pause"); }
        void Resume() { if (Run.phase == "pause" || Run.phase == "page") Enter("play"); else if (Run.phase == "won") Match.Endless(); }
        public void OpenPage(string page) { if (Run.phase != "play" || !Hero.I || !Hero.I.Alive) return; Run.page = page; Enter("page"); }
        void SwitchView(string to) { Cams.Switch(to == "shoulder" ? View.Shoulder : to == "top" ? View.Top : Run.view == View.Top ? View.Shoulder : View.Top); Pointer(); }

        // ---------- one frame, always in this order ----------
        void Update()
        {
            GameDev.Watch(); bool play = Run.phase == "play"; phaseFor += Time.unscaledDeltaTime; Clock.Tick(Run.phase == "pause" || Run.phase == "cards" || Run.phase == "won" || Run.phase == "page"); Bot.Drive(); Controls.Read(Run.aiming); GameDev.Keys(); GameDev.Lap("start");
            if (ownsPause && Controls.Down(Do.Pause)) { if (play) Pause(); else if (Run.phase == "pause" && phaseFor > .1f) Resume(); } if (Controls.Down(Do.Map) && play) OpenPage("map"); if (Controls.Down(Do.View) && play) SwitchView(""); if (Controls.Down(Do.Side) && play) Cams.SwapSide();
            play = Run.phase == "play"; if (play && Hero.I) Play(Time.deltaTime); else if (play) Enter("dead"); else if (Run.phase == "dead" && Hero.I) { Horde.Tick(Time.deltaTime); Shots.Tick(Time.deltaTime); Tells.Tick(Time.deltaTime); }
            rumble.Tick(!play); Progress.Tick(); if (Nav.WantsRepair && !repairing && (Run.lull > 0 || Horde.alive.Count < 6)) StartCoroutine(Mend());
        }

        void Play(float dt)
        {
            Focus.Tick(Clock.real * Clock.pace); Cams.Look(Clock.real); if (dt <= 0) return; Physics.SyncTransforms();
            GameDev.Lap("look"); Hero.I.Tick(dt); if (!Hero.I) return; GameDev.Lap("hero"); Horde.Tick(dt); GameDev.Lap("horde"); Shots.Tick(dt); GameDev.Lap("shots"); Match.Tick(dt); GameDev.Lap("match"); Tells.Tick(dt); GameDev.Lap("tells"); GameDev.Measure(dt);
        }

        void LateUpdate()
        {
            GameDev.Lap("others"); if (Hero.I && Run.phase != "menu") { Cams.Place(Time.deltaTime); if (Town.I) Town.I.SeeThrough(Hero.I.Pos, Run.view); } else if (Ready && Run.phase != "dead") Cams.Drift(Mathf.Min(.05f, Time.unscaledDeltaTime)); GameDev.LateMeasure(); GameDev.Lap("camera"); GameDev.Watched();
        }

        IEnumerator Mend() { repairing = true; yield return Nav.Repair(); repairing = false; }
        void OnApplicationFocus(bool on) { if (!on && Run.phase == "play" && !Application.isEditor && !Bot.on && !GameDev.deaf) Pause(); }
        void OnApplicationQuit() { rumble.Quiet(); Progress.Save(true); }
    }
}

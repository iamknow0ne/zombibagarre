using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZB.Audio;
using ZB.Cast;
using ZB.Play;
using ZB.Ui;

// Where the systems meet. Nobody else knows about anybody else: the game's hooks are given to the cast, the effects, the town and the sound here.
// The interface's data is in JoinUi.cs, the picture and the props on the ground in JoinLook.cs.
namespace ZB.Joined
{
    public sealed partial class Join : MonoBehaviour
    {
        static Join I; static readonly List<Vector3> lamps = new List<Vector3>(), fires = new List<Vector3>(); float refreshIn; static readonly Feed touch = new Feed { device = "touch" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Plug()
        {
            var g = new GameObject("join"); DontDestroyOnLoad(g); I = g.AddComponent<Join>();
            Game.ownsPause = Game.ownsPointer = false; Game.Loading.Clear(); Game.Loading.Add(WarmCast); Game.Loading.Add(WarmArms); Game.Swept = Swept;
            Play.Nav.Adopt = () => (Ways.Small, Ways.Large);

            Horde.TakeAway = b => { if (b is Person p) CastPool.Return(p); else Destroy(b.gameObject); };
            Foe.ContactOf = (b, a) => b is FoeBody f ? f.ContactTime(a) : .4f; Hero.ContactOf = (b, a) => b is HeroBody h ? h.ContactTime(a) : .2f;
            Foe.Lit = (b, s) => Fx.Burn(b, s); Foe.Cut = Gush;
            Ev.Blast += Combat.Foreign; Ev.Weapon += OnWeapon; Ev.Phase += OnPhase; Ev.FoeDied += (b, h) => cooling.Enqueue((b, Time.time + 5)); wrapped = false; cooling.Clear(); Settings.Changed += OnSetting;

            Shots.Look = LookOfShot; Shots.Launched = (t, id) => { if (id != "acid") Fx.Trace(t, ArmsName(id)); }; Supplies.Look = LookOfSupply;
            AudioData.Rain = () => Climate.I ? Climate.I.rain : 0; AudioData.Lamps = () => lamps; AudioData.Fires = () => fires;
            Words(); PlugUi();
        }

        // ---------- loading and new runs ----------
        static IEnumerator WarmCast()
        {
            var make = Make.Foe; if (!wrapped) { wrapped = true; Make.Foe = (kind, seed) => { var b = make(kind, seed); Shadow(b, true); return b; }; } return CastPool.Warm(2);
        }
        static bool wrapped;

        // The dead lie flat: after a few seconds nobody misses their shadow, and every lamp is spared drawing them.
        static readonly Queue<(Body b, float at)> cooling = new Queue<(Body, float)>();
        static void Shadow(Body b, bool on) { if (b is Person p && p.skin) p.skin.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; }
        static void Cool() { while (cooling.Count > 0 && Time.time > cooling.Peek().at) { var (b, _) = cooling.Dequeue(); if (b && !(b.GetComponent<Foe>() is Foe f && f.Alive)) Shadow(b, false); } }
        // Every gun is made once, so that picking one up never stalls the fight.
        static IEnumerator WarmArms()
        {
            foreach (var w in Arsenal.All) { var m = Make.Weapon(w.id, 0); yield return null; if (m) Destroy(m.gameObject); }
            foreach (var id in new[] { "acid", "shell", "frag", "molotov", "frost", "shock" }) { var g = LookOfShot(id); yield return null; Destroy(g); }
            foreach (var k in Supplies.Kinds) { var g = LookOfSupply(k.id); yield return null; Destroy(g); }
            FindBeds(); ApplyAll();
        }
        static void Swept() { CastPool.Clear(); Fx.Clear(); }

        static void OnPhase(string phase) { if (phase == "menu") { FindBeds(); ApplyAll(); } }
        static void FindBeds()
        {
            lamps.Clear(); var l = FindAnyObjectByType<Lamps>(); if (l) foreach (Transform t in l.transform) if (t.name == "spot") lamps.Add(t.position); FindFires();
        }
        static void FindFires() { fires.Clear(); var f = FindAnyObjectByType<Flames>(); if (f) foreach (Transform t in f.transform) if (t.gameObject.activeSelf) fires.Add(t.position); }

        // ---------- bodies ----------
        static void Gush(Body b, Limb l) { if (l == Limb.Head && b.head && b.head.parent) Fx.Gush(b.head.parent, 2.4f); }

        // One torch, on the gun in the hero's right hand.
        static int torchIn;
        static void OnWeapon(string id, string what) { if (what == "draw") torchIn = 2; }
        static void Torches() { var h = Hero.I; if (!h) return; for (int i = 0; i < 2; i++) if (h.hands[i] != null && h.hands[i].model is ZB.Gun g && g.Torch) g.Torch.On = i == 0; }

        void Update()
        {
            Cool(); Sharpness(); if (torchIn > 0 && --torchIn == 0) Torches(); Fingers();
            if ((refreshIn -= Time.unscaledDeltaTime) > 0) return; refreshIn = 4; if (Run.phase == "play") FindFires();
        }

        // ---------- fingers ----------
        static readonly Dictionary<string, Do> buttons = new Dictionary<string, Do> { ["dodge"] = Do.Dodge, ["throw"] = Do.Throw, ["reload"] = Do.Reload, ["swap"] = Do.NextWeapon, ["focus"] = Do.Focus, ["use"] = Do.Interact };
        static void Fingers()
        {
            if (Bot.on || Trials.running) return; if (Run.device != "touch") { if (Controls.feed == touch) Controls.feed = null; return; }
            Controls.feed = touch; touch.Clear(); var t = UiData.Touch.aim; touch.move = UiData.Touch.move;
            if (Run.view == View.Shoulder) touch.look = new Vector2(t.x * Mathf.Abs(t.x), t.y * Mathf.Abs(t.y) * .6f) * (200 * Time.unscaledDeltaTime); else touch.aim = t;
            touch.Hold(Do.Fire, UiData.Touch.fire); touch.Hold(Do.Aim, UiData.Touch.aiming); foreach (var p in UiData.Touch.pressed) if (buttons.TryGetValue(p, out var a)) touch.Hold(a, true);
        }
    }
}

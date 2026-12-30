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
            Game.ownsPause = Game.ownsPointer = false; Game.Loading.Clear(); Game.Loading.Add(WarmCast); Game.Loading.Add(WarmArms); Game.Swept = Swept; Game.Newcomers = () => CastPool.Warm(2);
            Play.Nav.Adopt = () => (Ways.Small, Ways.Large);

            Horde.TakeAway = b => { if (b is Person p) CastPool.Return(p); else Destroy(b.gameObject); };
            Foe.ContactOf = (b, a) => b is FoeBody f ? f.ContactTime(a) : .4f; Hero.ContactOf = (b, a) => b is HeroBody h ? h.ContactTime(a) : .2f;
            Foe.Lit = (b, s) => Fx.Burn(b, s); Foe.Cut = Gush;
            Ev.Blast += Combat.Foreign; Ev.Weapon += OnWeapon; Ev.Phase += OnPhase; Ev.FoeDied += (b, h) => cooling.Enqueue((b, Time.time + 5)); wrapped = false; cooling.Clear(); Settings.Changed += OnSetting;

            Shots.Look = LookOfShot; Shots.Launched = (t, id) => { if (id != "acid") Fx.Trace(t, ArmsName(id)); }; Supplies.Look = LookOfSupply;
            AudioData.Rain = () => Climate.I ? Climate.I.rain : 0; AudioData.Lamps = () => lamps; AudioData.Fires = () => fires;
            Words(); PlugUi(); Hero.Dressed = DressHero; Folk.Paint = PaintFolk;
            Quarters.Read = () => { var s = SaintRoch.S; if (!s || s.plan == null) return null; var l = new List<Quarters.Street_>(); if (s.plan.streets == null || s.plan.streets.Count == 0) return Drawn(s.id); foreach (var k in s.plan.streets) l.Add(new Quarters.Street_ { id = k.Key, w = k.Value.w, p = System.Array.ConvertAll(k.Value.p, q => new Vector2(q[0], q[1])) }); return l; };
            MapPage.Plan = TownPlan; FoeKind.BodyOf = id => CastPool.Kinds.ContainsKey(id) ? id : FoeKind.Get(id).boss ? "warden" : "walker";      // a body of its own is used as soon as the cast has one
        }

        // ---------- loading and new runs ----------
        static IEnumerator WarmCast()
        {
            var make = Make.Foe; if (!wrapped) { wrapped = true; Make.Foe = (kind, seed) => { var b = make(kind, seed); Shadow(b, true); return b; }; } return CastPool.Warm(2);
        }
        static bool wrapped;
        static void PaintFolk(Body b, string who)
        {
            if (!(b is HeroBody h)) return; Color skin = new Color(.93f, .69f, .55f), hair = new Color(.06f, .045f, .035f); if (who == "mara") hair = new Color(.17f, .055f, .025f); if (who == "lenoir") hair = new Color(.30f, .29f, .27f); if (who == "nocturne") { skin = new Color(.86f, .66f, .55f); hair = new Color(.012f, .012f, .014f); } h.Living(skin, hair);
        }
        static PlanOfTown drawn; static string drawnOf;
        // Quarters of a town whose plan names no streets: Resources/Join/towns.txt, "town, id, width, points".
        static List<Quarters.Street_> Drawn(string town)
        {
            var l = new List<Quarters.Street_>(); var f = Resources.Load<TextAsset>("Join/towns"); if (!f) return l; var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var line in f.text.Split('\n')) { var c = line.Trim().Split('\t'); if (c.Length < 4 || c[0] != town) continue; var n = System.Array.ConvertAll(c[3].Split(' '), x => float.Parse(x, inv)); var p = new Vector2[n.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(n[i * 2], n[i * 2 + 1]); l.Add(new Quarters.Street_ { id = c[1], w = float.Parse(c[2], inv), p = p }); } return l;
        }
        static PlanOfTown TownPlan()
        {
            var s = SaintRoch.S; if (!s || s.plan == null) return null; if (drawn != null && drawnOf == s.id) return drawn; drawnOf = s.id; drawn = new PlanOfTown { radius = Mathf.Max(60, s.bounds.extents.x + 2) }; float far = drawn.radius + 6;
            foreach (var b in s.plan.buildings) { var c = b.p[0]; if (Mathf.Abs(c[0]) < far && Mathf.Abs(c[1]) < far) drawn.houses.Add((System.Array.ConvertAll(b.p, q => new Vector2(q[0], q[1])), b.ruin)); }
            foreach (var p in s.plan.props) if ((string)p[0] is "tree" or "pollard" or "young") drawn.trees.Add(new Vector2(System.Convert.ToSingle(p[1]), System.Convert.ToSingle(p[3]))); drawn.streets.AddRange(Quarters.all);
            if (s.plan.port != null)
            {
                foreach (var l in s.plan.port.barrier) drawn.shore.Add(System.Array.ConvertAll(l, q => new Vector2(q[0], q[1]))); var h = s.plan.port.hall; drawn.houses.Add((new[] { new Vector2(h[0], h[1]), new Vector2(h[2], h[1]), new Vector2(h[2], h[3]), new Vector2(h[0], h[3]) }, false));
                foreach (var p in s.plan.props) { string n = (string)p[0]; var size = n.StartsWith("conteneur") ? new Vector2(2.5f, 6.1f) : n.StartsWith("wagon") ? new Vector2(3, 9) : n == "chalutier" ? new Vector2(5.5f, 19) : n == "phare" ? new Vector2(7, 7) : n.StartsWith("cuve") ? new Vector2(5, 5) : Vector2.zero; if (size.x == 0) continue; float a = System.Convert.ToSingle(p[4]) * Mathf.Deg2Rad; Vector2 at = new Vector2(System.Convert.ToSingle(p[1]), System.Convert.ToSingle(p[3])), x = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * size.x / 2, z = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * size.y / 2; drawn.houses.Add((new[] { at - x - z, at + x - z, at + x + z, at - x + z }, false)); }
            }
            return drawn;
        }
        // The clothes take the colour of what is worn: upper body, belt and legs have their own tint in the cast's sheets.
        static void DressHero(Body b) { if (b is HeroBody h) h.Dye(Gear.Cloth("chest"), Gear.Cloth("legs"), Gear.Cloth("head"), Gear.Worn("chest") != "scout-chest-0" || Gear.Outfit > 1 || Progress.P.dye != "olive"); }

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

        static Climate sky; static void OnPhase(string phase) { if (phase == "menu" || phase == "play" && sky != Climate.I) { sky = Climate.I; FindBeds(); ApplyAll(); } }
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
        { using var part_ = GameDev.Within("join");
            Cool(); Sharpness(); if (torchIn > 0 && --torchIn == 0) Torches(); Fingers();
            if ((refreshIn -= Time.unscaledDeltaTime) > 0) return; refreshIn = 4; if (Run.phase == "play") FindFires();
        }

        // ---------- fingers ----------
        static readonly Dictionary<string, Do> buttons = new Dictionary<string, Do> { ["dodge"] = Do.Dodge, ["melee"] = Do.Melee, ["throw"] = Do.Throw, ["reload"] = Do.Reload, ["swap"] = Do.NextWeapon, ["focus"] = Do.Focus, ["use"] = Do.Interact, ["map"] = Do.Map, ["hook"] = Do.Hook };
        static void Fingers()
        {
            if (Bot.on || Trials.running) return; if (Run.device != "touch") { if (Controls.feed == touch) Controls.feed = null; return; }
            Controls.feed = touch; touch.Clear(); var t = UiData.Touch.aim; touch.move = UiData.Touch.move;
            if (Run.view == View.Shoulder) touch.look = new Vector2(t.x * Mathf.Abs(t.x), t.y * Mathf.Abs(t.y) * .6f) * (200 * Time.unscaledDeltaTime); else touch.aim = t;
            touch.Hold(Do.Fire, UiData.Touch.fire); touch.Hold(Do.Aim, UiData.Touch.aiming); foreach (var p in UiData.Touch.pressed) if (buttons.TryGetValue(p, out var a)) touch.Hold(a, true);
        }
    }
}

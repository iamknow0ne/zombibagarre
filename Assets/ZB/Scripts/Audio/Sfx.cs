using System.Collections.Generic;
using UnityEngine;

// Turns events into sounds. Nothing in here decides anything about the game; it only listens to Ev and Run.
namespace ZB.Audio
{
    public class Sfx : MonoBehaviour
    {
        // ---------- weapons ----------
        class Gun
        {
            public string tail = "light"; public float level = 1, tailLevel = 1, after; public string mech, hull = "case_brass"; public (float at, string what)[] reload;
            public Gun(params (float, string)[] r) { reload = r; }
        }
        static readonly Dictionary<string, Gun> guns = new Dictionary<string, Gun>
        {
            ["carbine"] = new Gun((.07f, "mag_out"), (.52f, "mag_in"), (.82f, "bolt")) { level = .72f, tailLevel = .8f },
            ["smg"] = new Gun((.07f, "mag_out"), (.50f, "mag_in"), (.80f, "bolt")) { level = .60f, tailLevel = .55f },
            ["shotgun"] = new Gun((.08f, "shell_in"), (.24f, "shell_in"), (.40f, "shell_in"), (.56f, "shell_in"), (.86f, "pump")) { tail = "heavy", mech = "pump", after = .24f, hull = "case_hull", level = .92f },
            ["revolver"] = new Gun((.05f, "cyl_open"), (.34f, "shell_in"), (.46f, "shell_in"), (.58f, "shell_in"), (.72f, "cyl_spin"), (.88f, "cyl_close")) { tail = "heavy", hull = null, level = .88f },
            ["marksman"] = new Gun((.05f, "bolt"), (.18f, "mag_out"), (.58f, "mag_in"), (.86f, "bolt")) { tail = "heavy", mech = "bolt", after = .34f, level = .95f, tailLevel = 1.2f },
            ["launcher"] = new Gun((.06f, "cyl_open"), (.28f, "shell_in"), (.44f, "shell_in"), (.60f, "shell_in"), (.86f, "cyl_close")) { hull = null, level = .85f, tailLevel = .5f },
            ["arc"] = new Gun((.08f, "mag_out"), (.60f, "cell_in")) { hull = null, level = .75f, tailLevel = .45f },
            ["flame"] = new Gun((.08f, "can_out"), (.66f, "can_in")) { hull = null },
        };
        static readonly HashSet<string> heavyBlades = new HashSet<string> { "axe", "hammer" };

        Mixer mix; readonly Dictionary<string, float> shotAt = new Dictionary<string, float>(); Voice tailOpen, tailStreet; Voice flame; float flameUntil, flameLevel; readonly float[] reloadWas = { -1, -1 }; int shots, hitsThisFrame, hitFrame; float dodgeWas = 1, heartAt, bossWalk; Vector3 bossWas; readonly List<(Voice v, float until, float level)> fires = new List<(Voice, float, float)>();

        void Awake()
        {
            mix = GetComponent<Mixer>(); Ev.Shot += Shot; Ev.Weapon += Weapon; Ev.Swing += Swing; Ev.Impact += Impact; Ev.FoeHit += FoeHit; Ev.FoeDied += FoeDied; Ev.HeroHurt += HeroHurt; Ev.HeroDied += HeroDied; Ev.Blast += Blast; Ev.Fire += Fire; Ev.Step += Step; Ev.Voice += Voice_; Ev.Broke += Broke; Ev.Pickup += Pickup; Ev.Focus += Focus; Ev.Ui += Interface; Ev.WaveStart += WaveStart; Ev.WaveClear += WaveClear; Ev.BossStart += BossStart; Ev.Cue += Cue;
        }
        void OnDestroy()
        {
            Ev.Shot -= Shot; Ev.Weapon -= Weapon; Ev.Swing -= Swing; Ev.Impact -= Impact; Ev.FoeHit -= FoeHit; Ev.FoeDied -= FoeDied; Ev.HeroHurt -= HeroHurt; Ev.HeroDied -= HeroDied; Ev.Blast -= Blast; Ev.Fire -= Fire; Ev.Step -= Step; Ev.Voice -= Voice_; Ev.Broke -= Broke; Ev.Pickup -= Pickup; Ev.Focus -= Focus; Ev.Ui -= Interface; Ev.WaveStart -= WaveStart; Ev.WaveClear -= WaveClear; Ev.BossStart -= BossStart; Ev.Cue -= Cue;
        }

        // Recent gunfire, 0..1, for the music.
        public static float Heat;

        void Shot(string id, Vector3 at, Vector3 dir)
        {
            if (shotAt.TryGetValue(id, out float last) && Time.unscaledTime - last < .012f) return; shotAt[id] = Time.unscaledTime; Heat = Mathf.Min(1, Heat + (id == "smg" || id == "flame" ? .05f : .14f)); shots++;
            if (id == "flame") { Flame(at); return; } if (!guns.TryGetValue(id, out var g)) { if (!Bank.Has("gun_" + id)) return; g = guns["carbine"]; }
            mix.Play("gun_" + id, at, g.level, Group.Effects, 8, .03f);
            // the place answers: both rooms, weighed by how far the walls are. A new shot takes over from the echo of the last
            tailOpen?.Out(.12f); tailStreet?.Out(.08f); float o = Mixer.Open; string t = "tail_" + (id == "launcher" ? "heavy" : g.tail); tailOpen = o > .08f ? mix.Play(t + "_open", at, g.tailLevel * Mathf.Sqrt(o), Group.Effects, 6, .04f, 0, 0, .55f) : null; tailStreet = o < .92f ? mix.Play(t + "_street", at, g.tailLevel * Mathf.Sqrt(1 - o), Group.Effects, 6, .04f, 0, 0, .35f) : null;
            if (g.mech != null) mix.Play(g.mech, at, .55f, Group.Effects, 6, .04f, 0, g.after); if (g.hull != null && (id != "smg" || shots % 2 == 0)) mix.Play(g.hull, at + Vector3.down * 1.1f, .6f, Group.Effects, 2, .08f, 0, Random.Range(.36f, .52f) + g.after);
        }

        void Flame(Vector3 at)
        {
            if (flame == null) { flame = mix.Hold(Clip("flame_loop"), Group.Effects, .25f, 40); mix.Play("flame_start", at, .8f, Group.Effects, 7); } else if (Time.time > flameUntil && flameLevel < .2f) mix.Play("flame_start", at, .8f, Group.Effects, 7);
            flame.s.transform.position = at; flameUntil = Time.time + .16f;
        }
        static AudioClip Clip(string n) { return Bank.Next(n); }

        void Weapon(string id, string what)
        {
            bool blade = Bank.Has("gun_" + id) == false && id != "flame"; var at = Hand();
            if (what == "empty") mix.Play("dry", at, .9f, Group.Effects, 6, .04f, .12f, 0, .4f); else if (what == "draw") mix.Play(blade ? "draw_blade" : "draw_gun", at, .8f, Group.Effects, 5, .04f, .1f, 0, .4f); else if (what == "holster") mix.Play("cloth", at, .8f, Group.Effects, 3, .05f, .1f, 0, .4f);
        }
        static Vector3 Hand() { return Run.heroBody ? (Run.heroBody.handR ? Run.heroBody.handR.position : Run.heroBody.transform.position + Vector3.up) : Mixer.Ears.position; }

        void Reloads(int i, Slot s)
        {
            float now = s == null ? -1 : s.reload, was = reloadWas[i]; reloadWas[i] = now; if (now < 0 || !guns.TryGetValue(s.id, out var g)) return; if (was < 0) was = 0;
            foreach (var r in g.reload) if (r.at > was && r.at <= now || (was == 0 && r.at <= now && r.at > 0)) mix.Play(r.what, Hand(), .85f, Group.Effects, 7, .04f, 0, 0, .4f);
        }

        void Cue(string n, Vector3 at, float loud) { if (Bank.Has(n)) mix.Play(n, at, loud, Group.Effects, 7, .03f, .03f, 0, .15f); }
        void Swing(string id, Vector3 at, float weight)
        {
            string n = heavyBlades.Contains(id) ? "swing_heavy" : id == "spear" ? "swing_thrust" : id == "chain" && Bank.Has("swing_chain") ? "swing_chain" : "swing_blade"; mix.Play(n, at, .6f + .4f * weight, Group.Effects, 6, .06f, .03f, 0, 0, Mathf.Lerp(1.06f, .92f, weight)); if (weight > .75f) mix.Play(Hero("effort"), at, .8f, Group.Voices, 6, .04f, .5f);
        }

        // ---------- what is hit ----------
        void Impact(Vector3 p, Vector3 n, Vector3 dir, Surf surf, Dmg type)
        {
            if (hitFrame != Time.frameCount) { hitFrame = Time.frameCount; hitsThisFrame = 0; } if (++hitsThisFrame > 4) return; float v = type == Dmg.Pellet ? .55f : .8f;
            if (type == Dmg.Fire || type == Dmg.Frost || type == Dmg.Shock) { if (type != Dmg.Fire) mix.Play(type == Dmg.Shock ? "gun_arc" : "imp_glass", p, .22f, Group.Effects, 2, .15f, .12f); return; }
            if (type == Dmg.Blade || type == Dmg.Blunt)
            {
                string s = surf == Surf.Flesh ? (type == Dmg.Blade ? "cut_flesh" : "blunt_flesh") : surf == Surf.Metal ? "blade_metal" : surf == Surf.Wood ? "imp_wood" : surf == Surf.Glass ? "imp_glass" : surf == Surf.Dirt || surf == Surf.Cloth ? "imp_dirt" : "blade_stone"; mix.Play(s, p, 1, Group.Effects, 7, .06f, .025f); return;
            }
            string k = surf == Surf.Flesh || surf == Surf.Cloth ? "imp_flesh" : surf == Surf.Metal ? "imp_metal" : surf == Surf.Wood ? "imp_wood" : surf == Surf.Glass ? "imp_glass" : surf == Surf.Plaster ? "imp_plaster" : surf == Surf.Dirt ? "imp_dirt" : surf == Surf.Water ? "imp_water" : "imp_stone";
            mix.Play(k, p, v, Group.Effects, 4, .08f, .018f); if ((surf == Surf.Metal || surf == Surf.Stone || surf == Surf.Asphalt) && type == Dmg.Bullet && Random.value < .11f) mix.Play("ricochet", p, .7f, Group.Effects, 3, .1f, .4f, .02f);
        }
        void FoeHit(Body b, Hit h) { if (h.limb == Limb.Head && h.crit) mix.Play("head", h.point, .9f, Group.Effects, 7, .06f, .05f); }
        void FoeDied(Body b, Hit h)
        {
            if (h.type == Dmg.Blade) mix.Play("sever", h.point, .9f, Group.Effects, 7, .06f, .06f); if (b) mix.Play("fall", b.transform.position, b.height > 2 ? 1 : .7f, Group.Effects, 3, .08f, .05f, Random.Range(.45f, .7f), 0, b.height > 2.1f ? .78f : 1);
        }

        // ---------- blasts and fire ----------
        // A blast carries: it loses less with distance than anything else, and is heard before the ears go.
        void Blast(Vector3 p, float radius, Dmg type)
        {
            float far = (p - Mixer.Ears.position).magnitude; string n = type == Dmg.Fire ? "blast_fire" : type == Dmg.Frost ? "blast_frost" : type == Dmg.Shock ? "blast_shock" : "blast"; mix.Play(n, p, 1, Group.Effects, 9, .05f, .03f, 0, Mathf.Lerp(.7f, .3f, far / 25)); float o = Mixer.Open; Heat = Mathf.Min(1, Heat + .3f);
            if (type != Dmg.Frost) { mix.Play("tail_boom_open", p, Mathf.Sqrt(o), Group.Effects, 7, .04f, 0, .03f, .55f); mix.Play("tail_boom_street", p, Mathf.Sqrt(1 - o), Group.Effects, 7, .04f, 0, .02f, .4f); }
            if (type == Dmg.Blast) mix.Play("debris", p, .8f, Group.Effects, 4, .08f, .1f, .55f); mix.Duck(far < 14 ? .35f : .6f, .22f); if (type != Dmg.Blast || far > 6.5f) return;
            float close = 1 - far / 6.5f; mix.Muffle(.55f + .5f * close); if (AudioData.Tinnitus()) mix.Flat("tinnitus", .5f + .5f * close, Group.Effects, 8, 0, 2.5f);
        }
        void Fire(Vector3 p, float radius, float seconds)
        {
            if (fires.Count >= 5) { mix.Release(fires[0].v); fires.RemoveAt(0); } var v = mix.Hold(Beds.Loop(radius > 1.6f ? "fire_big" : "fire_small"), Group.Effects, 0, 24); v.s.transform.position = p; fires.Add((v, Time.time + seconds, Mathf.Clamp(.45f + radius * .14f, .5f, 1)));
        }

        void Broke(Vector3 p, Surf s, float size)
        {
            string n = s == Surf.Glass ? "break_glass" : s == Surf.Wood ? "break_wood" : s == Surf.Metal ? "break_metal" : s == Surf.Plaster ? "break_plaster" : "break_stone"; mix.Play(n, p, Mathf.Clamp(.45f + size * .3f, .5f, 1), Group.Effects, 6, .08f, .04f, 0, 0, Mathf.Lerp(1.15f, .8f, size / 3)); if (size > 1.6f) mix.Play("debris", p, .9f, Group.Effects, 4, .1f, .2f, .4f);
        }

        // ---------- feet, breath, voices ----------
        void Step(Surf s, Vector3 p, float loud)
        {
            string n = s == Surf.Wood ? "step_wood" : s == Surf.Metal ? "step_metal" : s == Surf.Dirt || s == Surf.Cloth ? "step_dirt" : s == Surf.Glass ? "step_glass" : "step_stone"; bool hero = Run.heroBody && (p - Run.heroBody.transform.position).sqrMagnitude < 1.5f; if (hero && n == "step_stone" && Play.Hero.I && Play.Hero.I.OnRoof && Bank.Has("step_slate")) n = "step_slate"; if (!hero && mix.Named("step_stone") + mix.Named("step_dirt") > 7) return;
            float v = Mathf.Lerp(.35f, 1, loud) * (hero ? .9f : .7f); if (s != Surf.Water) mix.Play(n, p, v, Group.Effects, hero ? 4 : 1, .07f, .02f); float wet = s == Surf.Water ? 1 : Town.I && s != Surf.Wood ? Town.I.wet : 0; if (wet > .15f) mix.Play("step_wet", p, v * wet * (s == Surf.Water ? 1.2f : .7f), Group.Effects, hero ? 3 : 1, .1f, .03f);
        }
        static bool She() { return Run.hero == "saint" || Run.hero == "vesper"; }
        static string Hero(string what) { return (She() ? "f_" : "m_") + what; }
        void HeroHurt(Hit h) { mix.Play(Hero("hurt"), Hand(), 1, Group.Voices, 9, .04f, .28f, .03f, .4f); mix.Play(h.type == Dmg.Blunt || h.type == Dmg.Blast ? "blunt_flesh" : "imp_flesh", Hand(), .8f, Group.Effects, 8, .06f, .06f, 0, .3f); if (h.amount > Run.healthMax * .2f) mix.Duck(.7f, .08f); }
        void HeroDied() { mix.Play(Hero("die"), Hand(), 1, Group.Voices, 9, .02f, 1, 0, .5f); mix.Play("fall", Hand(), 1, Group.Effects, 9, .05f, 0, .7f, .5f); mix.Muffle(1.4f); mix.Duck(.4f, 1.2f); }

        static readonly Dictionary<string, string> kin = new Dictionary<string, string> { ["armoured"] = "armored", ["boss"] = "warden", ["dredger"] = "warden", ["bloom"] = "warden", ["cinder"] = "warden" };
        // At most ten throats at once. A new cry from the same body replaces the old; deaths and attacks come before idle talk; the near before the far.
        void Voice_(Body b, string mood)
        {
            if (!b) return; string who = Bank.Has(b.id + "_idle") ? b.id : kin.TryGetValue(b.id, out var k) ? k : "walker"; bool boss = who == "warden" || who == "dredger" || who == "bloom"; string n = who + "_" + mood; if (!Bank.Has(n)) n = who + "_" + (mood == "roar" ? "alert" : "attack"); var at = b.head ? b.head.position : b.transform.position + Vector3.up * b.height;
            float far = (at - Mixer.Ears.position).magnitude; if (!boss) { if (mood == "idle" && (far > 32 || mix.Named("_idle") >= 3)) return; if (mood == "alert" && mix.Named("_alert") >= 3) return; if (mix.Playing(Group.Voices) >= 10 && mood != "death" && mood != "attack") return; }
            int p = boss ? 9 : mood == "death" || mood == "attack" ? 6 : mood == "pain" ? 5 : mood == "idle" ? 2 : 4; var old = mix.Of(b); if (old != null) { if (old.priority > p && mood != "death") return; old.Out(.06f); }
            float own = 1 + (((b.seed * 7919) & 255) / 255f - .5f) * .22f; mix.Play(n, at, boss ? 1 : mood == "idle" ? .8f : 1, Group.Voices, p, .025f, mood == "pain" ? .07f : .05f, 0, boss ? .25f : 0, boss ? 1 : own, b); if (boss && mood == "roar") mix.Duck(.55f, .7f);
        }
        void BossStart(Body b) { string own = !b ? "" : Bank.Has(b.id + "_arrive") ? b.id + "_arrive" : b.id + "_rise"; mix.Play(Bank.Has(own) ? own : "warden_bell", b ? b.transform.position : Mixer.Ears.position, 1, Group.Voices, 9, .01f, 1, 0, .6f); mix.Duck(.5f, 1.2f); bossWas = b ? b.transform.position : Vector3.zero; }

        // ---------- the rest ----------
        void Pickup(string id, Vector3 p) { mix.Play(id == "health" ? "pick_health" : id == "ammo" || id == "overdrive" ? "pick_ammo" : id == "grenade" ? "pin" : "pick", p, 1, Group.Effects, 7, .04f, .05f, 0, .5f); }
        void Focus(bool on) { mix.Flat(on ? "focus_in" : "focus_out", .9f, Group.Effects, 8, 0); }
        void WaveStart(int n) { mix.Flat("wave_start", .9f, Group.Effects, 9, .02f, 2); }
        void WaveClear(int n) { mix.Flat("wave_clear", .9f, Group.Effects, 9, .02f, 2); }
        void Interface(string what) { mix.Flat("ui_" + what, 1, Group.Interface, 9, .04f, what == "hover" ? .035f : 0); }

        // Three loops that only live while something moves: the winch, tiles under sliding feet, the Dredger's chain on the stones.
        readonly Voice[] drones = new Voice[3]; readonly float[] droneAt = new float[3]; float bossSpeed; static readonly string[] droneNames = { "hook_reel", "slide_tiles", "chain_drag" };
        void Drone(int i, Vector3 at, float level, float pitch, float flat, float reach, float dt)
        {
            droneAt[i] = Mathf.MoveTowards(droneAt[i], level, dt * (level > droneAt[i] ? 8 : 5)); if (droneAt[i] <= 0) { if (drones[i] != null) { mix.Release(drones[i]); drones[i] = null; } return; }
            if (drones[i] == null) { var c = Beds.Loop(droneNames[i]); if (!c) return; drones[i] = mix.Hold(c, Group.Effects, flat, reach); } drones[i].level = droneAt[i]; drones[i].pitch = pitch; drones[i].s.transform.position = at;
        }
        void Drones(float dt, bool play)
        {
            var h = Play.Hero.I; bool up = play && h; Drone(0, Hand(), up && h.Reeling ? .8f : 0, up ? Mathf.Lerp(.9f, 1.15f, h.Reeled) : 1, .4f, 26, dt); Drone(1, Hand(), up && h.Sliding ? .7f : 0, 1, .4f, 20, dt);
            var b = Run.boss; bool drags = play && b && b.id == "dredger"; Drone(2, b ? b.transform.position : Vector3.zero, drags ? Mathf.Clamp01(bossSpeed / 6) * .7f : 0, 1, .2f, 30, dt);
        }

        void Update()
        { using var part_ = GameDev.Within("sfx");
            float dt = Time.deltaTime; Heat = Mathf.MoveTowards(Heat, 0, dt * .22f); bool play = Run.phase == "play"; Reloads(0, play ? Run.right : null); Reloads(1, play ? Run.left : null);
            if (flame != null) { bool on = Time.time < flameUntil && play; if (!on && flameLevel >= .99f) mix.Play("flame_end", flame.s.transform.position, .8f, Group.Effects, 6); flameLevel = Mathf.MoveTowards(flameLevel, on ? 1 : 0, dt * (on ? 9 : 6)); flame.level = flameLevel * .8f; flame.pitch = .92f + .08f * flameLevel; }
            for (int i = fires.Count - 1; i >= 0; i--) { var f = fires[i]; bool on = Time.time < f.until; f.v.level = Mathf.MoveTowards(f.v.level, on ? f.level : 0, dt * (on ? 2.5f : .8f)); if (!on && f.v.level <= 0) { mix.Release(f.v); fires.RemoveAt(i); } }
            Drones(dt, play); if (!play) return;
            if (Run.dodge < dodgeWas - .3f) { var at = Hand(); mix.Play("dodge", at + Vector3.down, .9f, Group.Effects, 6, .05f, .1f, 0, .3f); if (Random.value < .5f) mix.Play(Hero("effort"), at, .7f, Group.Voices, 5, .04f, .8f, 0, .4f); } dodgeWas = Run.dodge;
            float h = Run.healthMax > 0 ? Run.health / Run.healthMax : 1; if (h < .35f && h > 0 && Time.unscaledTime > heartAt) { heartAt = Time.unscaledTime + Mathf.Lerp(.62f, 1.0f, h / .35f); mix.Flat("heart", Mathf.Lerp(1, .45f, h / .35f), Group.Effects, 8, .02f); if (Random.value < .22f) mix.Play("breath_low", Hand(), .8f, Group.Voices, 5, .04f, 2.5f, 0, .5f, She() ? 1.18f : .95f); }
            var b = Run.boss; if (b) { var p = b.transform.position; bossWalk += (p - bossWas).magnitude; if (dt > 0) bossSpeed = Mathf.Lerp(bossSpeed, (p - bossWas).magnitude / dt, 6 * dt); bossWas = p; if (bossWalk > 2.3f) { bossWalk = 0; if (b.id != "bloom" || !Bank.Has("bloom_step")) mix.Play(Bank.Has(b.id + "_step") ? b.id + "_step" : "warden_step", p, 1, Group.Effects, 7, .05f, .2f, 0, .2f); } }
        }
    }
}

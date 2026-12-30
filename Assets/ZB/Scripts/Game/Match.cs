using System.Collections.Generic;
using UnityEngine;

// One run from the first wave to extraction or death: score, streak, breathers, cards, supplies.
namespace ZB.Play
{
    public static class Match
    {
        public static float coldFor; public static int rerolls; public static bool endless, extracting; public static float extraction;   // 0..1
        public static float StreakLeft => Mathf.Clamp01(streakLeft / 3.5f); static float streakLeft, clearedIn = -1, deadFor; static int dropCount, cratesWanted; static readonly HashSet<string> told = new HashSet<string>();
        public static float damageTaken; public static int finishers; public static Vector3 exit;

        // ---------- start ----------
        public static void Begin()
        {
            Run.wave = Run.kills = Run.score = Run.streak = 0; Run.waves = Campaign.TownWaves; Run.time = 0; Run.lull = 0; Run.owned.Clear(); Run.offer.Clear(); Run.hint = ""; Run.boss = null; Run.effects.Clear(); Cards.Forget(); told.Clear(); Folk.Begin(); Street.Clear();
            coldFor = streakLeft = deadFor = damageTaken = extraction = 0; clearedIn = -1; dropCount = finishers = 0; rerolls = 2; endless = extracting = false; Progress.P.runs++; Progress.Mirror();
        }

        // ---------- every frame of play ----------
        public static void Tick(float dt)
        {
            Run.time += dt; coldFor -= dt; if ((streakLeft -= dt) <= 0) Run.streak = 0;
            if (deadFor > 0 && (deadFor -= Clock.real * Clock.pace) <= 0) Game.I.Enter("dead");
            if (!Hero.I.Alive) return; Waves.Tick(dt); Supplies.Tick(dt); bool asked = Garage.Tick(dt) || Supplies.Busy || extracting; if (!asked) asked = Street.Tick(dt); else Street.Rest(dt); if (!asked) asked = Folk.Tick(dt); if (!asked) Skip(dt);
            if (clearedIn > 0 && (clearedIn -= dt) <= 0) AfterWave();
            if (Run.lull > 0 && (Run.lull -= dt) <= 0) { Run.lull = 0; NextWave(); }
            if (extracting) Extract(dt);
        }

        // Nobody has to wait for the counters to close.
        static float skipFor; static bool skipFresh;
        static void Skip(float dt)
        {
            if (Run.lull < 4 || Run.wave == 0 || clearedIn > 0) { skipFor = 0; skipFresh = false; return; } if (!Controls.Held(Do.Interact)) { skipFor = 0; skipFresh = true; Run.hint = "{use} street.skip"; return; } if (!skipFresh) return;
            skipFor += dt; Run.hint = "{use} prompt.work|" + Mathf.RoundToInt(Mathf.Clamp01(skipFor / .8f) * 100); if (skipFor > .8f) { Run.lull = 3; skipFor = 0; Run.hint = ""; Ev.Ui("click"); }
        }
        static float Lull => Folk.Any ? Run.wave == 1 ? 40 : 32 : Run.wave % 4 == 3 ? 12 : 8;      // time to reach a counter and back
        public static void NextWave()
        {
            var h = Hero.I; h.armour = Mathf.Max(h.armour, h.stats.waveShield); if (Run.wave > 0) h.grenades += h.stats.waveGrenades; Waves.Begin(Run.wave + 1); Street.WaveBegan(Run.wave, Waves.Plan.boss != null);
            if (Run.wave == 1) Tip("start", "Hold together||Tenez bon", Run.device == "touch" ? "Aim for the head. Tap the running figure to dodge, the camera to change the view.||Visez la tête. Touchez la silhouette qui court pour esquiver, la caméra pour changer de vue." : "Aim for the head. " + Controls.Prompt(Do.Dodge) + " to dodge, " + Controls.Prompt(Do.View) + " to change the camera.||Visez la tête. " + Controls.Prompt(Do.Dodge) + " pour esquiver, " + Controls.Prompt(Do.View) + " pour changer de vue."); if (Run.wave == 2) Tip("focus", "Focus||Sang-froid", Run.device == "touch" ? "Tap the eye: everything slows down but your aim. Kills refill it.||Touchez l’œil : tout ralentit, sauf votre visée. Tuer le recharge." : Controls.Prompt(Do.Focus) + " slows everything but your aim. Kills refill it.||" + Controls.Prompt(Do.Focus) + " ralentit tout, sauf votre visée. Tuer le recharge."); if (Run.wave == 3) Tip("finish", "Staggered||Sonné", Run.device == "touch" ? "A foe is reeling and the fist appears: tap it to finish him.||Un ennemi titube et le poing apparaît : touchez-le pour l’achever." : "Strike a reeling foe with " + Controls.Prompt(Do.Melee) + " to finish it.||Frappez un ennemi sonné avec " + Controls.Prompt(Do.Melee) + " pour l’achever.");
        }
        public static void Tip(string id, string title, string text) { if (Settings.On("tips") && told.Add(id)) Ev.Note(title, text); }

        // ---------- kills ----------
        public static void Killed(Foe f, in Hit h)
        {
            var hero = Hero.I; Gone(f); Street.Killed(f); Progress.See(f.kind.id); Run.kills++; Run.streak++; streakLeft = 3.5f; Progress.P.kills++; float many = 1 + Mathf.Min(4, Run.streak / 5) * .25f; if (h.limb == Limb.Head) many += .25f;
            Run.score += Mathf.RoundToInt(f.kind.score * many * (hero.doubleFor > 0 ? 2 : 1) * Difficulty.Now.reward); hero.Heal(hero.stats.lifeSteal * (hero.stats.regen > 0 ? 2 : 1)); Progress.GainXp(f.kind.xp); Progress.GainCoins(Mathf.RoundToInt(f.kind.coins * Difficulty.Now.reward));
            dropCount++; if (f.kind.boss) { Progress.P.bosses++; for (int i = 0; i < 3; i++) Supplies.Drop(f.Pos + Geo.FromYaw(i * 120) * 1.6f, i == 0 ? "health" : null); Progress.Save(); } else if (dropCount % 6 == 0 || f.kind.id == "brute") Supplies.Drop(f.Pos, null);
        }
        public static void Gone(Foe f) { }
        public static void Finished() { finishers++; Run.score += 50; }
        public static void Struck(float amount) { damageTaken += amount; Run.streak = 0; }

        // ---------- between waves ----------
        public static void Cleared()
        {
            Ev.WaveClear(Run.wave); Street.WaveOver(); clearedIn = 1.7f; Focus.End(); Progress.P.bestWave = Mathf.Max(Progress.P.bestWave, Run.wave); Progress.GainCoins(10 + Run.wave * 5); Progress.Save();
        }
        static void AfterWave()
        {
            if (Run.wave == Campaign.TownWaves && !endless) { OpenExit(); return; }
            if (Run.wave % 4 == 0) rerolls = Mathf.Min(5, rerolls + 1); Deal(); Game.I.Enter("cards");
        }
        static void Deal() { var h = Hero.I; Cards.Roll(Run.wave, h.Equipped, h.stats, id => h.mastery[Arsenal.Get(id).index]); }

        // The interface calls Run.Pick: 0, 1, 2 for a card, -1 to draw three others.
        public static void Pick(int i)
        {
            if (Run.phase != "cards") return; if (i < 0) { if (rerolls <= 0) { Ev.Ui("deny"); return; } rerolls--; Deal(); Ev.Ui("click"); return; }
            if (i >= Run.offer.Count) return; var c = Run.offer[i]; Give(c.id); Run.offer.Clear(); Ev.Ui("level"); var h = Hero.I; h.Heal(Run.wave % 4 == 3 ? h.stats.maxHealth * .6f : 25);           // a real rest before the Warden
            h.grenades++; h.RefillAll(); Run.lull = Lull; if (Run.wave == 1 && Folk.Any) Tip("folk", "tip.folk", "tip.folk.t"); cratesWanted = 2; Supplies.Crates(cratesWanted); Supplies.RoofCrate(); Nav.Broken(0); Game.I.Enter("play");
        }
        public static void Give(string id)
        {
            int rank = Mathf.Min(4, Cards.RankOf(id) + 1); Run.owned.RemoveAll(c => c.id == id); Run.owned.Add(Cards.Offer(Cards.Get(id), rank)); var h = Hero.I; h.Rebuild(); float k = Cards.Boost[rank - 1];
            if (id == "health") h.health = h.stats.maxHealth; if (id == "ordnance") h.grenades += 2; if (id == "workshop") foreach (var w in new HashSet<string>(h.Equipped)) h.Learn(w, Mathf.Round(650 * k));
        }

        // ---------- the end ----------
        static void OpenExit()
        {
            extracting = true; extraction = 0; exit = Town.I.start; float far = 0; foreach (var g in Town.I.caches) { float d = Geo.FlatDistance(g, Hero.I.Pos); if (d > far && d < 60) { far = d; exit = g; } }
            WayOut.Open(); Light(exit); Ev.Note("Extraction", "The truck is waiting. Reach the light.||Le camion attend. Rejoignez la lumière.");
        }
        static void Light(Vector3 at) { if (Geo.Ground(at, out var p)) at = p; exit = at; if (mark != null) mark.live = false; if (beacon) Object.Destroy(beacon); mark = Tells.Mark(extractKey, 3, new Color(.35f, .75f, .5f)); mark.at = exit; beacon = Supplies.Beacon(exit, new Color(.45f, 1, .65f), 14); }
        // For trials: the end of the night, with the light at a chosen place.
        public static void Extraction(Vector3 at) { CloseExit(); extracting = true; extraction = 0; WayOut.Open(); Light(at); }
        static Tell mark; static GameObject beacon; static readonly object extractKey = new object();
        static void Extract(float dt)
        {
            bool there = WayOut.There(Hero.I.Pos, exit); if (WayOut.Tick(dt, there, exit, out var to, out bool here)) { Light(to); Ev.Note("The truck moves||Le camion se déplace", here ? "It comes to where you are. Stay in the light.||Il vient jusqu’à vous. Restez dans la lumière." : "The way is shut. It waits where you can get to it.||Le passage est bloqué. Il vous attend là où vous pouvez aller."); Ev.Ui("alarm"); }
            extraction = Mathf.Clamp01(extraction + (there ? dt / 4 : -dt / 8)); Run.hint = there ? "Extracting " + Mathf.RoundToInt(extraction * 100) + "%||Évacuation " + Mathf.RoundToInt(extraction * 100) + " %" : WayOut.Words(Hero.I.Pos, exit);
            if (extraction >= 1) Won();
        }
        public static void Won()
        {
            CloseExit(); Run.score += 5000 + Mathf.RoundToInt(Hero.I.health * 10); Progress.P.wins++; Progress.GainCoins(250); Progress.GainXp(300); Record(); Campaign.Left(); Game.I.Enter("won");
        }
        static void CloseExit() { extracting = false; Run.hint = ""; if (mark != null) mark.live = false; mark = null; if (beacon) Object.Destroy(beacon); }
        // From the victory screen: stay in town, for as long as it lasts.
        public static void Endless() { endless = true; Run.waves = 0; Deal(); Game.I.Enter("cards"); }

        public static void HeroFell() { deadFor = 2.2f; Ev.HeroDied(); Record(); }
        static void Record() { var p = Progress.P; p.bestScore = Mathf.Max(p.bestScore, Run.score); p.seconds += Run.time; Progress.Save(true); }
        public static void Forget() { clearedIn = -1; }                                   // the wave just cleared deals no cards any more
        public static void Clear() { CloseExit(); Street.Clear(); Supplies.Clear(); Waves.Stop(); clearedIn = -1; deadFor = 0; Run.lull = 0; }
    }

    // ---------- things to pick up ----------
    public static class Supplies
    {
        public static readonly (string id, string name, string text, Color colour)[] Kinds =
        {
            ("health", "Field dressing", "+30 health", new Color(.55f, .95f, .6f)), ("overdrive", "Overdrive", "Double rate of fire, 12 seconds", new Color(1, .6f, .25f)), ("shield", "Riot armour", "Absorbs 60 damage", new Color(.45f, .7f, 1)),
            ("freeze", "Cold front", "The horde slows for 8 seconds", new Color(.6f, .95f, 1)), ("ammo", "Ammo cache", "Every weapon refilled", new Color(.95f, .85f, .5f)), ("grenade", "Ordnance", "+2 throwables", new Color(1, .7f, .4f)),
            ("double", "Bounty", "Double score, 15 seconds", new Color(1, .9f, .35f)), ("nova", "Shockwave", "Blasts everything near", new Color(1, .45f, .3f)),
        };
        // World art can replace these: a kind above, or "crate".
        public static System.Func<string, GameObject> Look = PlainLook;
        sealed class Item { public string kind; public GameObject go; public float left; public bool crate; }
        static readonly List<Item> items = new List<Item>(); static float opening; static Item near;

        public static bool Busy => near != null;
        public static IEnumerable<Vector3> CratePlaces() { foreach (var i in items) if (i.crate && i.go) yield return i.go.transform.position; }
        public static bool NearestCrate(Vector3 from, out Vector3 at) { at = from; float best = 9999; foreach (var p in CratePlaces()) { float d = Geo.FlatDistance(p, from); if (d < best) { best = d; at = p; } } return best < 9999; }
        public static void Drop(Vector3 at, string kind)
        {
            kind ??= Hero.I.health < 45 ? "health" : Kinds[Rng.Range(0, Kinds.Length)].id; if (!Geo.Ground(at, out at)) return; var g = Look(kind); g.transform.position = at; items.Add(new Item { kind = kind, go = g, left = 40 });
        }
        public static void Crates(int n)
        {
            if (Town.I.caches.Count == 0) return; int first = Rng.Range(0, Town.I.caches.Count);
            for (int i = 0; i < Town.I.caches.Count && n > 0; i++) { var c = Town.I.caches[(first + i) % Town.I.caches.Count]; if (items.Exists(x => x.crate && Geo.FlatDistance(x.go.transform.position, c) < 1)) continue; if (Geo.Ground(c, out var p)) c = p; var g = Look("crate"); g.transform.position = c; items.Add(new Item { kind = "crate", go = g, left = 9999, crate = true }); n--; }
        }

        // One more on a roof, for those who can get there: the best things are where nobody else has been.
        public static void RoofCrate()
        {
            if (!Launcher.Roofs || Town.I.caches.Count == 0 || items.Exists(x => x.crate && Rooftops.Above(x.go.transform.position) > 1.9f)) return;
            for (int i = 0; i < 5; i++) { if (!Launcher.Spot(Town.I.caches[Rng.Range(0, Town.I.caches.Count)], out var p)) continue; var g = Look("crate"); g.transform.position = p; items.Add(new Item { kind = "crate", go = g, left = 9999, crate = true }); return; }
        }

        public static void Tick(float dt)
        {
            var h = Hero.I; near = null;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i]; if ((it.left -= dt) <= 0) { Object.Destroy(it.go); items.RemoveAt(i); continue; }
                var at = it.go.transform.position; float d = Geo.Near(at, h.Pos); if (it.crate) { if (d < 1.9f) near = it; continue; }
                if (it.kind == "health" && h.health >= h.stats.maxHealth) continue;
                // The last metre comes to you.
                if (d < h.stats.pickup * 2.2f) it.go.transform.position = Vector3.MoveTowards(at, h.Pos, dt * Mathf.Lerp(9, 2, d / (h.stats.pickup * 2.2f))); it.go.transform.Rotate(0, 40 * dt, 0); if (d < h.stats.pickup * .6f) { Take(it.kind, at); Object.Destroy(it.go); items.RemoveAt(i); }
            }
            Open(dt);
        }
        static void Open(float dt)
        {
            if (near == null) { opening = 0; if (!Match.extracting) Run.hint = ""; return; }
            Run.hint = opening > 0 ? "Opening " + Mathf.RoundToInt(opening * 100) + "%||Ouverture " + Mathf.RoundToInt(opening * 100) + " %" : "{use} prompt.crate"; if (!Controls.Held(Do.Interact)) { opening = 0; return; } if (opening == 0) Hero.I.body.Act("interact");
            if ((opening += dt / .55f) < 1) return; var at = near.go.transform.position; bool up = Rooftops.on && Rooftops.Above(at) > 1.9f; Launcher.Give(); if (up) { Drop(at - Vector3.forward * .6f, "shield"); Hero.I.grenades += 2; Progress.GainCoins(40); } Object.Destroy(near.go); items.Remove(near); opening = 0; float extra = Hero.I.stats.cacheBonus; Hero.I.armour = Mathf.Min(120, Hero.I.armour + extra); Progress.GainCoins(35 + Mathf.RoundToInt(extra)); Progress.GainXp(20); Ev.Pickup("crate", at); Quests.Count("crates"); Drop(at + Vector3.right * .6f, "ammo"); Drop(at - Vector3.right * .6f, null); Drop(at + Vector3.forward * .7f, "grenade");
        }

        static void Take(string kind, Vector3 at)
        {
            var h = Hero.I; h.Heal(h.stats.supplyHeal);
            switch (kind)
            {
                case "health": h.Heal(30 + h.traits.Dressing); break; case "shield": h.armour = Mathf.Min(120, h.armour + 60); break; case "overdrive": h.overdriveFor = 12; break; case "freeze": Match.coldFor = 8; break;
                case "double": h.doubleFor = 15; break; case "grenade": h.grenades += 2; break; case "ammo": h.RefillAll(); break; case "nova": Combat.Blast(h.Pos + Vector3.up * .3f, 8, 220, Dmg.Blast, null, 0); break;
            }
            Ev.Pickup(kind, at); h.rumble.Play(.2f, .5f, 140); 
        }
        public static void Clear() { foreach (var i in items) if (i.go) Object.Destroy(i.go); items.Clear(); near = null; opening = 0; Run.hint = ""; }
        public static bool Nearest(Vector3 from, float reach, out Vector3 at, out bool crate)
        {
            at = from; crate = false; float best = reach; foreach (var i in items) { float d = Geo.FlatDistance(i.go.transform.position, from); if (d < best && !(i.kind == "health" && Hero.I.health >= Hero.I.stats.maxHealth)) { best = d; at = i.go.transform.position; crate = i.crate; } } return best < reach;
        }

        // ---------- plain looks ----------
        static GameObject PlainLook(string kind)
        {
            var root = new GameObject(kind); bool crate = kind == "crate"; var c = Color.white; foreach (var k in Kinds) if (k.id == kind) c = k.colour; var size = crate ? new Vector3(.95f, .5f, .6f) : new Vector3(.34f, .2f, .24f);
            Box(root, Vector3.up * (size.y / 2 + (crate ? 0 : .02f)), size, Plain.Mat(crate ? new Color(.16f, .19f, .13f) : new Color(.12f, .13f, .13f)), crate); Box(root, Vector3.up * (size.y * .55f), new Vector3(size.x * 1.02f, size.y * .16f, size.z * 1.02f), Plain.Mat(crate ? new Color(.95f, .78f, .4f) : c, true), false); return root;
        }
        static void Box(GameObject root, Vector3 at, Vector3 size, Material m, bool solid)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(root.transform, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m; if (solid) g.layer = Layer.Prop; else Object.Destroy(g.GetComponent<Collider>());
        }
        public static GameObject Beacon(Vector3 at, Color c, float height)
        {
            var g = new GameObject("beacon"); g.transform.position = at + Vector3.up * 3; var l = g.AddComponent<Light>(); l.type = LightType.Point;
            // A flare lights smoke and ground, it does not paint walls: paler than its mark, and much weaker under a roof, where every wall would throw it back.
            bool roofed = Harbour.Roofed(at) || Physics.Raycast(at + Vector3.up * 1.2f, Vector3.up, 30, Layer.Solid, QueryTriggerInteraction.Ignore); l.color = Color.Lerp(c, new Color(1, .96f, .86f), .35f); l.range = roofed ? 8 : 14; l.intensity = roofed ? 1100 : 4200; return g;
        }
    }
}

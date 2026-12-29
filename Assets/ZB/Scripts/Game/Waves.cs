using System.Collections.Generic;
using UnityEngine;

// The campaign as data, and the director that decides who comes, from where and when.
namespace ZB.Play
{
    // A town of the campaign. Names are "town.<id>" in the interface's table; waves are in Waves.Of; `level` is how many waves harder it starts.
    public sealed class District { public string id, boss; public int level; public float hour = 3; public bool built; }

    public static class Campaign
    {
        // Each town: eight waves, a warden in the fourth and the eighth, extraction, then the next town opens and this one can be held for ever.
        public const int TownWaves = 8;
        // The third town: false in everything that is published until it is ready. "-zbserres" opens it in a built app.
#if ZB_WEB
        public static readonly bool Serres = false;                                  // until it has been tried in a browser
#else
        public static readonly bool Serres = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zbnoserres") < 0;
#endif
        public static readonly District[] Districts =
        {
            new District { id = "saint-roch", boss = "warden", built = true }, new District { id = "port-des-cendres", boss = "dredger", level = 3, built = true },
            new District { id = "les-serres", boss = "bloom", level = 6, built = Serres }, new District { id = "la-fonderie", boss = "cinder", level = 9 }, new District { id = "canopee-noire", boss = "root", level = 12 },
            new District { id = "les-dents-blanches", boss = "avalanche", level = 15 }, new District { id = "terres-rouges", boss = "reaper", level = 18 }, new District { id = "marais-mort", boss = "fen", level = 21 },
        };
        // Can this build show that town? A browser that has not brought its files yet says no.
#if ZB_WEB
        public static System.Func<string, bool> Here = id => id == "saint-roch";
#else
        public static System.Func<string, bool> Here = id => true;
#endif
        public static District Get(string id) { foreach (var d in Districts) if (d.id == id) return d; return Districts[0]; }
        public static District Now => Get(Town.I ? Town.I.id : Run.town);
        public static bool Playable(string id) { var d = Get(id); return d.id == id && d.built && Here(id); }
        public static District Next { get { int i = System.Array.IndexOf(Districts, Now) + 1; return i < Districts.Length && Playable(Districts[i].id) ? Districts[i] : null; } }
        public static bool Opened(string id) { return Playable(id) && (id == Districts[0].id || Progress.P.towns.Contains(id) || Settings.On("sandbox")); }
        public static List<string> Open { get { var l = new List<string>(); foreach (var d in Districts) if (Opened(d.id)) l.Add(d.id); return l; } }
        // Where the next night begins: the town last chosen, as long as it stands and is open.
        public static string Chosen => Opened(Progress.P.town) ? Progress.P.town : Districts[0].id;
        public static void Left() { var n = Next; if (n == null || Progress.P.towns.Contains(n.id)) return; Progress.P.towns.Add(n.id); Progress.Save(true); Ev.Note("camp.opened", "town." + n.id); }
    }

    public sealed class WavePlan
    {
        public string title, note = ""; public int count, together; public float gap, health = 1; public string boss; public string weather = "clear";
        public (string kind, float share, int most)[] mix;    // most: how many of this kind may be alive together
    }

    public static class Waves
    {
        static WavePlan plan; static int left, extras; static float next, stragglers; static readonly List<string> bag = new List<string>(80); static Vector3 packGate; static int packLeft;
        public static WavePlan Plan => plan; public static bool Fighting { get; private set; }

        // Saint-Roch, wave by wave. Each brings one new idea and leaves room to learn it.
        static WavePlan Of(int w) { return Campaign.Now.id == "port-des-cendres" && w <= 8 ? Port(w) : Campaign.Now.id == "les-serres" && w <= 8 ? Glasshouses(w) : w <= 8 ? Quarter(w) : Endless(w); }
        // Port des Cendres: fewer of the slow, more that run and spit, and nowhere to stand with one's back to the water.
        static WavePlan Port(int w)
        {
            switch (w)
            {
                case 1: return new WavePlan { title = "Low tide||Marée basse", count = 26, together = 15, gap = .85f, weather = "fog", mix = new[] { ("walker", .68f, 45), ("runner", .32f, 7) } };
                case 2: return new WavePlan { title = "Ropes in the fog||Des cordes dans la brume", note = "They spit from the containers||Ils crachent depuis les conteneurs", count = 36, together = 21, gap = .7f, weather = "fog", mix = new[] { ("walker", .48f, 45), ("runner", .38f, 10), ("spitter", .14f, 4) } };
                case 3: return new WavePlan { title = "Fish market||La criée", note = "Fuel burns longer than they do||Le carburant brûle plus longtemps qu’eux", count = 46, together = 27, gap = .6f, weather = "rain", mix = new[] { ("walker", .38f, 45), ("runner", .38f, 12), ("spitter", .2f, 5), ("volatile", .04f, 2) } };
                case 4: return new WavePlan { title = "The Dredger||La Drague", note = "It comes up from the water||Elle remonte de l’eau", count = 20, together = 12, gap = 2.2f, boss = "dredger", weather = "storm", mix = new[] { ("walker", .4f, 6), ("runner", .42f, 5), ("spitter", .18f, 2) } };
                case 5: return new WavePlan { title = "Rust||Rouille", note = "Dockers in harness, brutes behind them||Des dockers harnachés, des brutes derrière", count = 58, together = 34, gap = .46f, weather = "clear", mix = new[] { ("walker", .32f, 45), ("runner", .34f, 13), ("spitter", .16f, 5), ("armored", .1f, 4), ("brute", .08f, 3) } };
                case 6: return new WavePlan { title = "Night tide||Marée de nuit", count = 70, together = 40, gap = .4f, weather = "rain", mix = new[] { ("walker", .3f, 45), ("runner", .34f, 14), ("spitter", .16f, 6), ("volatile", .1f, 5), ("armored", .06f, 3), ("brute", .04f, 2) } };
                case 7: return new WavePlan { title = "Nobody sails||Personne n’appareille", count = 88, together = 45, gap = .32f, weather = "fog", mix = new[] { ("walker", .28f, 45), ("runner", .36f, 16), ("spitter", .15f, 6), ("volatile", .09f, 5), ("armored", .07f, 4), ("brute", .05f, 3) } };
                default: return new WavePlan { title = "The cable snaps||Le câble lâche", count = 26, together = 14, gap = 2, boss = "dredger", health = 1.45f, weather = "storm", mix = new[] { ("walker", .25f, 45), ("runner", .4f, 6), ("spitter", .2f, 3), ("volatile", .15f, 3) } };
            }
        }
        // Les Serres: they lie in the grass and under the benches. Few heavy ones; many that spit, and gas that goes up among the glass.
        static WavePlan Glasshouses(int w)
        {
            switch (w)
            {
                case 1: return new WavePlan { title = "Closing time||L’heure de la fermeture", count = 28, together = 16, gap = .8f, mix = new[] { ("walker", .74f, 45), ("runner", .26f, 6) } };
                case 2: return new WavePlan { title = "Something in the grass||Quelque chose dans l’herbe", note = "Runners||Des coureurs", count = 38, together = 22, gap = .68f, weather = "fog", mix = new[] { ("walker", .5f, 45), ("runner", .36f, 10), ("spitter", .14f, 4) } };
                case 3: return new WavePlan { title = "Sap||La sève", note = "They lean back before they spit||Elles se cambrent avant de cracher", count = 48, together = 28, gap = .58f, weather = "rain", mix = new[] { ("walker", .42f, 45), ("runner", .28f, 10), ("spitter", .22f, 6), ("volatile", .08f, 3) } };
                case 4: return new WavePlan { title = "The Bloom Mother||La Mère-Fleur", note = "The ground is hers||La terre est à elle", count = 20, together = 11, gap = 2.3f, boss = "bloom", weather = "storm", mix = new[] { ("walker", .52f, 7), ("runner", .32f, 4), ("spitter", .16f, 2) } };
                case 5: return new WavePlan { title = "Heavy soil||Terre lourde", note = "Brutes charge in a straight line||Les brutes chargent tout droit", count = 60, together = 35, gap = .45f, weather = "clear", mix = new[] { ("walker", .4f, 45), ("runner", .24f, 11), ("spitter", .18f, 6), ("brute", .09f, 3), ("armored", .09f, 4) } };
                case 6: return new WavePlan { title = "Under glass||Sous verre", note = "Gas and fertiliser burst together||Gaz et engrais sautent ensemble", count = 72, together = 40, gap = .39f, weather = "rain", mix = new[] { ("walker", .36f, 45), ("runner", .26f, 12), ("spitter", .17f, 6), ("volatile", .13f, 6), ("brute", .04f, 2), ("armored", .04f, 2) } };
                case 7: return new WavePlan { title = "Nobody waters them||Personne ne les arrose", count = 90, together = 45, gap = .32f, weather = "fog", mix = new[] { ("walker", .36f, 45), ("runner", .28f, 15), ("spitter", .16f, 6), ("volatile", .1f, 6), ("brute", .05f, 3), ("armored", .05f, 3) } };
                default: return new WavePlan { title = "Second flowering||Seconde floraison", note = "She has not forgotten||Elle n’a pas oublié", count = 20, together = 10, gap = 2.4f, boss = "bloom", health = .95f, weather = "storm", mix = new[] { ("walker", .45f, 45), ("runner", .3f, 4), ("spitter", .13f, 2), ("volatile", .12f, 2) } };
            }
        }
        static WavePlan Quarter(int w)
        {
            switch (w)
            {
                case 1: return new WavePlan { title = "The first signs||Les premiers signes", count = 22, together = 13, gap = .95f, mix = new[] { ("walker", 1f, 45) } };
                case 2: return new WavePlan { title = "Fast company||Mauvaises rencontres", note = "Runners||Des coureurs", count = 32, together = 19, gap = .75f, mix = new[] { ("walker", .66f, 45), ("runner", .34f, 8) } };
                case 3: return new WavePlan { title = "Bad blood||Sang noir", note = "Spitters keep their distance||Les cracheurs gardent leurs distances", count = 42, together = 25, gap = .65f, weather = "rain", mix = new[] { ("walker", .56f, 45), ("runner", .28f, 9), ("spitter", .16f, 4) } };
                case 4: return new WavePlan { title = "The Bell Warden||Le Sonneur", count = 18, together = 11, gap = 2.4f, boss = "warden", weather = "storm", mix = new[] { ("walker", .7f, 8), ("runner", .3f, 3) } };
                case 5: return new WavePlan { title = "Heavy footsteps||Des pas lourds", note = "Brutes charge in a straight line||Les brutes chargent tout droit", count = 54, together = 33, gap = .5f, weather = "fog", mix = new[] { ("walker", .52f, 45), ("runner", .25f, 11), ("spitter", .11f, 4), ("brute", .07f, 2), ("armored", .05f, 2) } };
                case 6: return new WavePlan { title = "No way back||Plus de retour", note = "Volatiles burst: keep them away, or among their own||Les instables explosent : loin de vous, ou parmi les leurs", count = 66, together = 39, gap = .42f, weather = "rain", mix = new[] { ("walker", .46f, 45), ("runner", .24f, 12), ("spitter", .1f, 4), ("brute", .05f, 3), ("armored", .07f, 3), ("volatile", .08f, 4) } };
                case 7: return new WavePlan { title = "The last bagarre||La dernière bagarre", count = 84, together = 45, gap = .34f, weather = "storm", mix = new[] { ("walker", .48f, 45), ("runner", .24f, 14), ("spitter", .09f, 4), ("brute", .05f, 3), ("armored", .08f, 4), ("volatile", .08f, 5) } };
                case 8: return new WavePlan { title = "The bell tolls twice||La cloche sonne deux fois", count = 24, together = 13, gap = 2.2f, boss = "warden", health = 1.3f, weather = "storm", mix = new[] { ("walker", .5f, 45), ("runner", .28f, 5), ("armored", .12f, 2), ("volatile", .1f, 2) } };
                default: return Endless(w);
            }
        }
        // After extraction: every fourth wave the bell comes back, and everything grows a little.
        static WavePlan Endless(int w)
        {
            int n = w - 8; bool bell = w % 4 == 0; float heavy = Mathf.Min(.16f, .06f + n * .008f);
            return new WavePlan
            {
                title = "Endless, " + n + "||Sans fin, " + n, count = bell ? 20 + n : Mathf.Min(150, 84 + n * 5), together = bell ? 16 : Horde.Most, gap = Mathf.Max(.28f, .5f - n * .012f), boss = bell ? Campaign.Now.boss : null, health = bell ? 1.8f + n * .12f : 1, weather = n % 3 == 0 ? "storm" : n % 3 == 1 ? "rain" : "fog",
                mix = new[] { ("walker", Campaign.Now.level > 0 ? .3f : .4f, 45), ("runner", Campaign.Now.level > 0 ? .3f : .24f, 13), ("spitter", Campaign.Now.level > 0 ? .13f : .09f, 5), ("brute", heavy, 4), ("armored", .11f, 6), ("volatile", .1f, 6) }
            };
        }
        static float HealthOf(int w) { return (1 + (w - 1 + Campaign.Now.level) * .085f) * Difficulty.Now.health; }

        // ---------- starting ----------
        public static void Begin(int w)
        {
            plan = Of(w); called.Clear(); Fighting = true; extras = 0; next = 1.2f; stragglers = 0; packLeft = 0; Fill(); left = plan.count; Run.wave = w; Run.lull = 0; Run.foesTotal = plan.count + (plan.boss != null ? 1 : 0); Count();
            if (Town.I) Town.I.Weather(plan.weather); Ev.WaveStart(w); Ev.Note(plan.title, plan.note); if (plan.boss != null) { Progress.See(plan.boss); Boss(); }
        }
        public static void Stop() { called.Clear(); Fighting = false; left = 0; bag.Clear(); }

        // The whole wave is drawn at once and shuffled, easier faces first, so the mix is what the plan says and not luck.
        static void Fill()
        {
            bag.Clear(); foreach (var (kind, share, _) in plan.mix) for (int i = 0; i < Mathf.RoundToInt(plan.count * share); i++) bag.Add(kind);
            while (bag.Count < plan.count) bag.Add("walker"); if (bag.Count > plan.count) bag.RemoveRange(0, bag.Count - plan.count);
            for (int i = bag.Count - 1; i > 0; i--) { int j = Rng.Range(0, i + 1); (bag[i], bag[j]) = (bag[j], bag[i]); }
            for (int i = 0; i < Mathf.Min(4, bag.Count); i++) if (bag[i] != "walker") { int j = bag.LastIndexOf("walker"); if (j > i) (bag[i], bag[j]) = (bag[j], bag[i]); }
        }
        static void Boss()
        {
            var at = Harbour.I ? Harbour.I.bossGate : Garden.I ? Garden.I.bossGate : Gate(18, 40); if (!Nav.Sample(at, out at, 12, 1.15f)) at = Town.I.start; var f = Horde.Spawn(plan.boss, at, plan.health * Difficulty.Now.health); if (!f) f = Horde.Spawn(plan.boss, Town.I.start, plan.health * Difficulty.Now.health); if (!f) GameDev.Problem("the boss found no place to stand");
        }
        // Called by the Warden and by GameDev: one more, outside the plan.
        public static Foe Extra(string kind, Vector3 at) { var f = Horde.Spawn(kind, at, HealthOf(Mathf.Max(1, Run.wave))); if (f && Fighting) { extras++; Run.foesTotal++; } return f; }

        // The Warden calls several at once; bodies are costly to make, so they rise one after another, a tenth of a second apart.
        static readonly Queue<(string kind, Vector3 at)> called = new Queue<(string, Vector3)>(); static float callIn;
        public static void Call(string kind, Vector3 at) { called.Enqueue((kind, at)); }
        static void Answer(float dt) { if (called.Count == 0 || (callIn -= dt) > 0) return; callIn = .1f; var (kind, at) = called.Dequeue(); if (Horde.alive.Count < Horde.Most) Extra(kind, at); }

        // ---------- running ----------
        public static void Tick(float dt)
        {
            if (!Fighting || Horde.frozen) return; Answer(dt); int alive = called.Count; foreach (var f in Horde.alive) if (f.Alive) alive++; Run.foesLeft = left + alive;
            if (left > 0 && (next -= dt) <= 0) Release(alive);
            if (left == 0 && alive == 0) { Fighting = false; Run.foesLeft = 0; Match.Cleared(); return; }
            if (left == 0 && alive <= 3 && !Run.boss) { stragglers += dt; if (stragglers > 4) foreach (var f in Horde.alive) f.Wake(); }
        }
        static void Count() { Run.foesLeft = left + (plan.boss != null ? 1 : 0); }

        // They come in packs from one gate, then a short quiet, then the next pack from another side.
        static void Release(int alive)
        {
            if (alive >= Mathf.Min(plan.together, Horde.Most) || Run.boss && alive > 0 && plan.boss != null && Run.wave > 0 && BossArriving()) { next = .4f; return; }
            string kind = bag[left - 1]; if (Alive(kind) >= Most(kind)) { int swap = bag.FindIndex(0, left, k => Alive(k) < Most(k)); if (swap < 0) { next = .6f; return; } (bag[swap], bag[left - 1]) = (bag[left - 1], bag[swap]); kind = bag[left - 1]; }
            if (packLeft <= 0) { packLeft = Rng.Range(2, 4 + Mathf.Min(6, Run.wave)); packGate = Gate(16, 46); }
            var at = packGate + new Vector3(Rng.Range(-2.2f, 2.2f), 0, Rng.Range(-2.2f, 2.2f)); if (Seen(at)) { packLeft = 0; next = .15f; return; }
            float wide = FoeKind.Get(kind).radius; if (wide > .5f && !Fits(at, wide) && !BigGate(wide, out at)) { Another(kind); return; }
            if (!Horde.Spawn(kind, at, HealthOf(Run.wave))) { packLeft = 0; next = .2f; if (++turnedAway >= 6) Another(kind); return; } turnedAway = 0; left--; packLeft--;
            // Hard-pressed players get a little air; those doing well get none.
            float ease = Run.health < Run.healthMax * .3f ? 1.6f : 1; next = (packLeft > 0 ? plan.gap * .35f : plan.gap * 2.4f) * Difficulty.Now.pace * ease * Rng.Range(.8f, 1.2f); if (alive < plan.together / 3) next *= .4f;
        }
        // Somebody no way in lets through must not hold up the wave: another goes first, and he waits at the end of the line. Only when he is the last does a walker come instead.
        static int turnedAway; public static int swapped, afar;
        static void Another(string kind)
        {
            turnedAway = 0; packLeft = 0; next = .2f; swapped++; int other = bag.FindIndex(0, left, k => FoeKind.Get(k).radius <= .5f); if (other >= 0) (bag[other], bag[left - 1]) = (bag[left - 1], bag[other]); else bag[left - 1] = "walker";
        }
        // A way in for the big ones, however far away: they walk the rest, and are heard coming.
        static bool BigGate(float radius, out Vector3 at)
        {
            var hero = Hero.I.Pos; at = hero; ways.Clear(); foreach (var g in Town.I.gates) { float d = Geo.FlatDistance(g, hero); if (d > 14 && !Seen(g)) ways.Add((Mathf.Abs(d - 24) + Rng.Range(0f, 10f), g)); } ways.Sort((a, b) => a.score.CompareTo(b.score));
            for (int i = 0; i < Mathf.Min(8, ways.Count); i++) if (Fits(ways[i].at, radius)) { at = ways[i].at; afar++; return true; }
            for (int i = 0; i < 8; i++) { var p = hero + Geo.FromYaw(Rng.Range(0f, 360f)) * Rng.Range(22f, 60f); if (!Town.I.bounds.Contains(new Vector3(p.x, Town.I.bounds.center.y, p.z)) || Seen(p) || !Fits(p, radius)) continue; at = p; afar++; return true; } return false;
        }
        static readonly List<(float score, Vector3 at)> ways = new List<(float, Vector3)>();
        static bool Fits(Vector3 p, float radius) { return Nav.Sample(p, out p, 5, radius) && !Seen(p) && Nav.Reaches(p, radius); }
        static bool BossArriving() { foreach (var f in Horde.alive) if (f.kind.boss && f.Untouchable) return true; return false; }
        static int Alive(string kind) { int n = 0; foreach (var f in Horde.alive) if (f.Alive && f.kind.id == kind) n++; return n; }
        static int Most(string kind) { foreach (var (k, _, m) in plan.mix) if (k == kind) return m; return 45; }

        // ---------- where ----------
        // Out of sight, not too near, not too far, and preferably not where the last pack came from.
        public static Vector3 Gate(float near, float far)
        {
            var hero = Hero.I.Pos; var best = Vector3.zero; float score = float.MaxValue;
            foreach (var g in Town.I.gates) { float d = Geo.FlatDistance(g, hero), s = Mathf.Abs(d - near * 1.35f) + (d < near ? 60 : 0) + (Seen(g) ? 200 : 0) + (Geo.FlatDistance(g, packGate) < 6 ? 14 : 0) + Rng.Range(0f, 16f); if (s < score) { score = s; best = g; } }
            if (score < 60) return best;
            // Every gate is far or in view: come from behind some corner instead.
            int routes = 4; for (int i = 0; i < 24 && routes > 0; i++) { var p = hero + Geo.FromYaw(Rng.Range(0f, 360f)) * Rng.Range(near + 2, far * .75f); if (!Nav.Sample(p, out p, 3) || Seen(p) || !Town.I.bounds.Contains(new Vector3(p.x, Town.I.bounds.center.y, p.z))) continue; routes--; if (Nav.Reaches(p)) return p; }   // finding a route is the costly part: four at most
            return score < 200 ? best : Town.I.gates.Count > 0 ? best : Town.I.start;
        }
        // Would the player see someone appear there?
        public static bool Seen(Vector3 p)
        {
            var c = Cams.cam; var v = c.WorldToViewportPoint(p + Vector3.up); if (v.z < 0 || v.x < -.08f || v.x > 1.08f || v.y < -.12f || v.y > 1.08f) return false; if (Run.view == View.Top) return v.z < 60;
            return v.z < 120 && (Geo.Clear(c.transform.position, p + Vector3.up * 1.6f) || Geo.Clear(c.transform.position, p + Vector3.up * .4f));
        }
    }
}

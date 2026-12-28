using System.Collections.Generic;
using UnityEngine;

// The campaign as data, and the director that decides who comes, from where and when.
namespace ZB.Play
{
    public sealed class District { public string id, name, subtitle, boss, condition, bias; public bool built; }

    public static class Campaign
    {
        // Eight towns of four waves in the old game. Only Saint-Roch stands today; it is played twice through (waves 1 to 8), then extraction, then endless.
        public const int TownWaves = 8, AllWaves = 32;
        public static readonly District[] Districts =
        {
            new District { id = "saint-roch", name = "Saint-Roch", subtitle = "The quarantined quarter", boss = "warden", condition = "A quiet street. Until it isn't.", bias = "walker", built = true },
            new District { id = "port-des-cendres", name = "Port des Cendres", subtitle = "The abandoned docks", boss = "dredger", condition = "Fast packs. Ranged fire. Nowhere to hide.", bias = "runner" },
            new District { id = "les-serres", name = "Les Serres", subtitle = "The infected gardens", boss = "bloom", condition = "Acid spitters and volatile growth.", bias = "spitter" },
            new District { id = "la-fonderie", name = "La Fonderie", subtitle = "The last furnace", boss = "cinder", condition = "Armoured hordes. One final extraction.", bias = "armored" },
            new District { id = "canopee-noire", name = "Canopée Noire", subtitle = "The lost jungle", boss = "root", condition = "Dense growth. Burning paths.", bias = "volatile" },
            new District { id = "les-dents-blanches", name = "Les Dents Blanches", subtitle = "The mountain pass", boss = "avalanche", condition = "Rock faces and frozen switchbacks.", bias = "armored" },
            new District { id = "terres-rouges", name = "Terres Rouges", subtitle = "The badlands", boss = "reaper", condition = "Open ground. Volatile fuel.", bias = "runner" },
            new District { id = "marais-mort", name = "Marais Mort", subtitle = "The drowned frontier", boss = "fen", condition = "One final stand beyond the marsh.", bias = "spitter" },
        };
        public static District ForWave(int wave) { return Districts[Mathf.Clamp((wave - 1) / 4, 0, Districts.Length - 1)]; }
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
        static WavePlan Of(int w)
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
                case 8: return new WavePlan { title = "The bell tolls twice||La cloche sonne deux fois", count = 24, together = 13, gap = 2.2f, boss = "warden", health = 1.45f, weather = "storm", mix = new[] { ("walker", .5f, 45), ("runner", .28f, 5), ("armored", .12f, 2), ("volatile", .1f, 2) } };
                default: return Endless(w);
            }
        }
        // After extraction: every fourth wave the bell comes back, and everything grows a little.
        static WavePlan Endless(int w)
        {
            int n = w - 8; bool bell = w % 4 == 0; float heavy = Mathf.Min(.16f, .06f + n * .008f);
            return new WavePlan
            {
                title = "Endless, " + n + "||Sans fin, " + n, count = bell ? 20 + n : Mathf.Min(150, 84 + n * 5), together = bell ? 16 : Horde.Most, gap = Mathf.Max(.28f, .5f - n * .012f), boss = bell ? "warden" : null, health = bell ? 1.8f + n * .12f : 1, weather = n % 3 == 0 ? "storm" : n % 3 == 1 ? "rain" : "fog",
                mix = new[] { ("walker", .4f, 45), ("runner", .24f, 13), ("spitter", .09f, 5), ("brute", heavy, 4), ("armored", .11f, 6), ("volatile", .1f, 6) }
            };
        }
        static float HealthOf(int w) { return (1 + (w - 1) * .085f) * Difficulty.Now.health; }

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
            var at = Gate(18, 40); if (!Nav.Sample(at, out at, 12, 1.15f)) at = Town.I.start; var f = Horde.Spawn(plan.boss, at, plan.health * Difficulty.Now.health); if (!f) GameDev.Problem("the boss found no place to stand");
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
            if (!Horde.Spawn(kind, at, HealthOf(Run.wave))) { packLeft = 0; next = .2f; return; } left--; packLeft--;
            // Hard-pressed players get a little air; those doing well get none.
            float ease = Run.health < Run.healthMax * .3f ? 1.6f : 1; next = (packLeft > 0 ? plan.gap * .35f : plan.gap * 2.4f) * Difficulty.Now.pace * ease * Rng.Range(.8f, 1.2f); if (alive < plan.together / 3) next *= .4f;
        }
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

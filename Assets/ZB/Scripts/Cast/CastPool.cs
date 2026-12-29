using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ZB.Cast
{
    // Keeps bodies ready, hands them out, and clears the street of the dead.
    public static class CastPool
    {
        public static int corpseBudget = 25;
        static readonly Dictionary<string, Stack<FoeBody>> free = new Dictionary<string, Stack<FoeBody>>();
        static readonly List<Person> fallen = new List<Person>(); static readonly List<(Person p, float t)> leaving = new List<(Person, float)>();

        static readonly Vector4 Ember = new Vector4(1, .32f, .05f, 1), Bile = new Vector4(.45f, .9f, .12f, 1);
        public static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
        {
            ["walker"] = new Kind { looks = new[] { "postman", "suit", "dress", "worker", "waiter", "baker", "hoodie", "pyjamas", "robe", "gendarme", "nurse", "casual", "office", "jogger", "granny", "grandpa", "priest", "biker", "shirtless", "patient", "evening", "jumper", "banker", "lawyer", "flapper", "farmer" } },
            ["runner"] = new Kind { looks = new[] { "sprinter", "racer", "lean", "hoodie", "shirtless", "jogger" }, crooked = .7f, nerves = 1.8f, blood = 1.25f, tatter = 1, eyes = .5f },
            ["brute"] = new Kind { looks = new[] { "butcher", "docker" }, scale = 1.08f, width = 1.4f, heavy = true, crooked = .5f, nerves = .5f, tatter = 1.1f },
            ["spitter"] = new Kind { looks = new[] { "bloated", "gorged" }, scale = 1.04f, width = 1.15f, glow = .35f, glowColour = Bile, blood = .7f },
            ["armored"] = new Kind { looks = new[] { "riot", "soldier" }, scale = 1.02f, width = 1.15f, uniform = true, tatter = .5f, crooked = .6f },
            ["volatile"] = new Kind { looks = new[] { "swollen", "blister" }, scale = 1.08f, width = 1.25f, glow = 1, glowColour = Ember, nerves = 2, blood = .6f },
            ["warden"] = new Kind { looks = new[] { "warden" }, scale = 2.05f, width = 1.5f, heavy = true, uniform = true, crooked = .25f, nerves = .4f, tatter = .9f, blood = .8f, sick = .8f, eyes = 1.4f, glow = .07f, glowColour = Ember },
            ["bloom"] = new Kind { looks = new[] { "bloom" }, scale = 2.25f, width = 1.7f, heavy = true, uniform = true, crooked = 0, nerves = 0, tatter = .5f, blood = .2f, sick = .8f, eyes = .4f, glow = .02f, glowColour = Ember },
            ["dredger"] = new Kind { looks = new[] { "dredger" }, scale = 2.1f, width = 1.7f, heavy = true, uniform = true, crooked = .1f, nerves = .4f, tatter = .6f, blood = .25f, sick = 1, eyes = 1, glow = .02f, glowColour = Ember },
        };

        // Who walks the streets of each town. A town that is not listed gets everybody's usual looks.
        //   CastPool.theme = "port-des-cendres"   to choose; left empty, the town being played (Run.town) decides.
        public static string theme = "";
        static readonly Dictionary<string, string[]> Local = new Dictionary<string, string[]>
        {
            ["port-des-cendres/walker"] = new[] { "oilskin", "waders", "sailor", "stevedore", "hivis", "customs", "oilskin", "waders", "sailor", "stevedore", "hivis", "customs", "worker", "jumper", "farmer", "biker", "grandpa", "casual", "shirtless", "jogger" },
            ["les-serres/walker"] = new[] { "gardener", "watchman", "botanist", "visitor", "courier", "groundsman", "gardener", "watchman", "botanist", "visitor", "courier", "groundsman", "worker", "priest", "suit", "grandpa", "farmer", "nurse" },
            ["les-serres/runner"] = new[] { "courier", "lean", "sprinter", "racer" }, ["les-serres/spitter"] = new[] { "mildew" }, ["les-serres/volatile"] = new[] { "puffball" },
            ["port-des-cendres/runner"] = new[] { "sailor", "stevedore", "lean", "sprinter", "racer" },
        };
        public static string[] Looks(string kind) { return Local.TryGetValue((theme != "" ? theme : Run.town) + "/" + kind, out var l) ? l : Kinds[kind].looks; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Plug() { free.Clear(); fallen.Clear(); leaving.Clear(); Make.Foe = Foe; }

        public static Body Foe(string kind, int seed)
        {
            CastSystem.Ready(); if (!Kinds.TryGetValue(kind, out var k)) { Debug.LogError("cast: no such kind " + kind); k = Kinds[kind = "walker"]; }
            var l = Looks(kind); var b = Take(l[(int)((uint)(seed * 2654435761u) % (uint)l.Length)]); b.gameObject.SetActive(true); b.Rise(kind, seed, k); return b;
        }
        // for line-ups: this very look
        public static FoeBody Exact(string look, string kind, int seed) { CastSystem.Ready(); var b = Take(look); b.gameObject.SetActive(true); b.Rise(kind, seed, Kinds[kind]); return b; }

        static FoeBody Take(string look)
        {
            if (free.TryGetValue(look, out var s)) while (s.Count > 0) { var b = s.Pop(); if (b) return b; }
            return FoeBody.Make(Wardrobe.Look(look), 0);
        }
        public static void Return(Person p)
        {
            if (!(p is FoeBody f)) { if (p) Object.Destroy(p.gameObject); return; }
            CastSystem.Leave(f); f.posing = false; f.gameObject.SetActive(false); f.transform.SetParent(null); if (!free.TryGetValue(f.look.id, out var s)) free[f.look.id] = s = new Stack<FoeBody>(); s.Push(f);
        }

        // Builds everything a wave needs, a little per frame.
        public static IEnumerator Warm(int perLook = 2)
        {
            string here = theme != "" ? theme : Run.town, master = here == "port-des-cendres" ? "dredger" : here == "les-serres" ? "bloom" : "warden";
            CastSystem.Ready(); if (Leave(master)) yield return Resources.UnloadUnusedAssets(); Wardrobe.Town(here); Gore.Warm(); yield return null; var done = new HashSet<string>();
            foreach (var kv in Kinds) if (kv.Key == master || kv.Key != "warden" && kv.Key != "dredger" && kv.Key != "bloom") foreach (var l in Looks(kv.Key))   // each town warms its own boss
            { if (!done.Add(l)) continue; Wardrobe.Look(l); yield return null; int n = l == master ? 1 : Looks(kv.Key).Length > 6 ? perLook : perLook * 2 + 1; for (int i = free.TryGetValue(l, out var ready) ? ready.Count : 0; i < n; i++)   // rare looks turn up more often each; asked again after a journey, it only adds who is missing
                { Return(FoeBody.Make(Wardrobe.Look(l), 0)); yield return null; } }
        }

        // Those who only live in the town left behind go, with their pictures: another town's boss, another district's people.
        static bool Leave(string master)
        {
            string here = Wardrobe.District, to = master == "bloom" ? "garden" : ""; var ids = new List<string>(); bool any = here != to && here != "";
            foreach (var kv in free) { CastLook l = null; foreach (var b in kv.Value) if (b) { l = b.look; break; } if (!l) continue; bool boss = kv.Key == "warden" || kv.Key == "dredger" || kv.Key == "bloom"; if (boss ? kv.Key != master : !string.IsNullOrEmpty(l.district) && l.district != to) ids.Add(kv.Key); }
            foreach (var id in ids) { CastLook l = null; foreach (var b in free[id]) if (b) { l = b.look; Object.Destroy(b.gameObject); } free.Remove(id); if (id == "bloom") BloomMother.Forget(); if (l) Wardrobe.Drop(l, l.set != "foe"); any = true; } return any;
        }

        // ---- the dead ----
        public static void Fell(Person p) { fallen.Add(p); }
        public static int Corpses => fallen.Count;
        public static void Tick(float dt)
        {
            for (int i = fallen.Count - 1; i >= 0; i--) if (!fallen[i]) fallen.RemoveAt(i);
            if (fallen.Count > corpseBudget)
            {   // first one nobody is looking at; if all are in view, the oldest fades
                int pick = -1; for (int i = 0; i < fallen.Count - 4 && pick < 0; i++) if (fallen[i].Settled && !fallen[i].skin.isVisible) pick = i; if (pick >= 0) { var p = fallen[pick]; fallen.RemoveAt(pick); Return(p); }
                else if (fallen.Count > corpseBudget + leaving.Count && fallen[0].Settled) { leaving.Add((fallen[0], 0)); fallen.RemoveAt(0); }
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var (p, t) = leaving[i]; if (!p) { leaving.RemoveAt(i); continue; } t += dt; leaving[i] = (p, t); p.transform.position += Vector3.down * dt * .10f; p.Fade(Mathf.Clamp01(t / 2.2f)); if (t > 2.3f) { leaving.RemoveAt(i); Return(p); }
            }
        }
        // a new run: everyone goes back
        public static void Clear() { foreach (var p in fallen) if (p) Return(p); foreach (var (p, _) in leaving) if (p) Return(p); fallen.Clear(); leaving.Clear(); }
    }
}

using System.Collections.Generic;

// The infected, in numbers. Health, damage and score come from the old game; speeds and timings are set for the new cameras.
namespace ZB.Play
{
    public sealed class FoeKind
    {
        public string id, name;
        public float health, damage, radius = .34f, mass = 1;
        public float speed, rush;                 // metres a second: crossing the town, and closing in
        public float poise;                       // punishment it takes before it staggers
        public float windup, reach, recover, wait, lunge;// seconds until the blow lands, metres, seconds after, seconds until the next, metres it throws itself forward
        public int score, xp = 10, coins = 3;
        public bool elite, boss, ranged;

        // An attack clip must land its blow this far through (0..1). The game stretches the clip so the moment matches windup.
        public const float Contact = .45f;

        public static readonly Dictionary<string, FoeKind> All = new Dictionary<string, FoeKind>();
        static void Add(FoeKind k) { All[k.id] = k; }
        static FoeKind()
        {
            Add(new FoeKind { id = "walker", name = "Walker", health = 72, damage = 13, speed = 1.9f, rush = 3.2f, poise = 34, windup = .5f, lunge = 1.25f, reach = .85f, recover = .5f, wait = .9f, score = 100 });
            Add(new FoeKind { id = "runner", name = "Runner", health = 46, damage = 10, speed = 4.4f, rush = 5.7f, poise = 22, windup = .38f, lunge = 1.9f, reach = .75f, recover = .4f, wait = .9f, score = 140, mass = .85f, radius = .32f });
            Add(new FoeKind { id = "brute", name = "Brute", health = 280, damage = 24, speed = 1.9f, rush = 2.9f, poise = 190, windup = .85f, reach = 1.5f, recover = 1.1f, wait = 1.8f, score = 350, mass = 3, radius = .62f, elite = true, xp = 25, coins = 9 });
            Add(new FoeKind { id = "spitter", name = "Spitter", health = 95, damage = 14, speed = 1.9f, rush = 2.6f, poise = 40, windup = .7f, lunge = .6f, reach = .8f, recover = .7f, wait = 2.6f, score = 220, ranged = true });
            Add(new FoeKind { id = "armored", name = "Armoured", health = 185, damage = 18, speed = 1.9f, rush = 3.1f, poise = 95, windup = .62f, lunge = 1.35f, reach = .85f, recover = .7f, wait = 1.3f, score = 300, mass = 1.8f, radius = .38f, xp = 18, coins = 6 });
            Add(new FoeKind { id = "volatile", name = "Volatile", health = 55, damage = 24, speed = 3.0f, rush = 5.6f, poise = 45, windup = .65f, reach = 1.3f, recover = 9, wait = 9, score = 200 });
            Add(new FoeKind { id = "dredger", name = "The Dredger", health = 6400, damage = 32, speed = 1.7f, rush = 3.5f, poise = 9999, windup = 1.15f, reach = 3.1f, recover = 1.8f, wait = .5f, score = 3200, mass = 9, radius = 1.1f, elite = true, boss = true, xp = 230, coins = 90 });
            Add(new FoeKind { id = "bloom", name = "The Bloom Mother", health = 6600, damage = 30, speed = 1.5f, rush = 2.4f, poise = 9999, windup = 1.1f, reach = 5, recover = 1.8f, wait = .5f, score = 3800, mass = 9, radius = 1.1f, elite = true, boss = true, xp = 280, coins = 110 });
            Add(new FoeKind { id = "warden", name = "The Bell Warden", health = 5000, damage = 30, speed = 1.9f, rush = 2.7f, poise = 9999, windup = 1.1f, reach = 3, recover = 1.8f, wait = .5f, score = 2500, mass = 8, radius = 1.05f, elite = true, boss = true, xp = 180, coins = 70 });
        }
        // Bodies the cast does not have yet are lent by another (see Join).
        public static System.Func<string, string> BodyOf = id => id;
        public static FoeKind Get(string id) { return All.TryGetValue(id, out var k) ? k : All["walker"]; }
    }

    // How hard the night is.
    public sealed class Difficulty
    {
        public string id, name; public float health, damage, speed, reward; public int melee, ranged; public float pace;
        // Falling costs this much a metre (with a roll), going down with a house that much; so many may be on his roof at once in the first three waves.
        public float fall = 6.5f, roll = 2.5f, house = 28; public int climbers = 99;
        public static readonly Difficulty[] All =
        {
            new Difficulty { id = "story", name = "Curfew", health = .7f, damage = .65f, speed = .95f, melee = 2, ranged = 1, pace = 1.2f, reward = .8f, fall = 2.5f, roll = 1, house = 14, climbers = 2 },
            new Difficulty { id = "standard", name = "Standard", health = 1, damage = 1, speed = 1, melee = 4, ranged = 2, pace = 1, reward = 1, fall = 4.5f, roll = 2, climbers = 4 },
            new Difficulty { id = "hard", name = "State of siege", health = 1.15f, damage = 1.2f, speed = 1.06f, melee = 5, ranged = 3, pace = .88f, reward = 1.2f },
            new Difficulty { id = "nightmare", name = "Nightmare", health = 1.3f, damage = 1.35f, speed = 1.12f, melee = 6, ranged = 4, pace = .75f, reward = 1.4f },
        };
        public static Difficulty Now => All[Get(Run.difficulty)];
        static int Get(string id) { for (int i = 0; i < All.Length; i++) if (All[i].id == id) return i; return 1; }
    }
}

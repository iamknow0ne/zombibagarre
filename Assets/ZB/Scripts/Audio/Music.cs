using UnityEngine;

// The score follows the night: a waltz in the menu, almost nothing in the lull, stems that join one after another as a fight thickens,
// the warden's own piece, and an end for each way it can end.
namespace ZB.Audio
{
    public class Music : MonoBehaviour
    {
        class Piece { public float gain = 1; public AudioSource[] s; public float[] want, now; public bool on; public float quiet; }
        Mixer mix; Piece menu, lull, fight, boss; AudioSource ending; float heat, endLevel; string phase = "";
        public static float Intensity { get; private set; }

        void Start()
        {
            mix = GetComponent<Mixer>(); menu = Load("menu"); lull = Load("lull_a", "lull_b"); fight = Load("fight_a", "fight_b", "fight_c", "fight_d"); boss = Load("boss_a", "boss_b"); ending = Source();
            fight.gain = .42f; boss.gain = .5f; lull.gain = .8f;        // measured on a rehearsal: shots stand 10 to 14 dB above the score, footsteps and reloads are not buried by it
        }
        AudioSource Source() { var s = new GameObject("music").AddComponent<AudioSource>(); s.transform.SetParent(transform, false); s.playOnAwake = false; s.spatialBlend = 0; s.reverbZoneMix = 0; s.priority = 0; s.volume = 0; return s; }
        Piece Load(params string[] names)
        {
            var p = new Piece { s = new AudioSource[names.Length], want = new float[names.Length], now = new float[names.Length] }; for (int i = 0; i < names.Length; i++) { p.s[i] = Source(); p.s[i].clip = Resources.Load<AudioClip>("Audio/Music/" + names[i]); p.s[i].loop = true; } return p;
        }

        int heardOf;
        // All stems of a piece start on the same sample, and only ever change in level.
        void Begin(Piece p) { if (p.on) return; p.on = true; p.quiet = 0; StartCoroutine(Open(p)); }
        // One a frame, ahead of the sample they all start on.
        static System.Collections.IEnumerator Open(Piece p) { double at = AudioSettings.dspTime + .3; foreach (var s in p.s) { GameDev.Lap("others till music"); s.timeSamples = 0; s.PlayScheduled(at); GameDev.Lap("music starts"); yield return null; } }
        void Tick(Piece p, float dt, float up, float down)
        {
            float sum = 0, g = p.gain * mix.GroupLevel(Group.Music); for (int i = 0; i < p.s.Length; i++) { float w = p.want[i]; p.now[i] = Mathf.MoveTowards(p.now[i], w, dt / (w > p.now[i] ? up : down)); p.s[i].volume = Mathf.Sin(p.now[i] * Mathf.PI * .5f) * g; sum += p.want[i] + p.now[i]; }
            if (sum > 0) { Begin(p); p.quiet = 0; } else if (p.on && (p.quiet += dt) > 1.5f) { p.on = false; GameDev.Lap("others till music"); foreach (var s in p.s) s.Stop(); GameDev.Lap("music stops"); }
        }

        // How hard it is right now: who is near, how much is being fired, how much blood is left.
        float Measure()
        {
            float near = 0; if (Run.heroBody) { var h = Run.heroBody.transform.position; foreach (var f in Run.foeSpots) near += Mathf.InverseLerp(22, 5, (f - h).magnitude); } else near = Run.foesLeft * .3f; float hp = Run.healthMax > 0 ? Run.health / Run.healthMax : 1;
            return Mathf.Clamp01(.12f + near / 9 * .62f + Sfx.Heat * .34f + (1 - hp) * .14f);
        }

        void Update()
        { using var part_ = GameDev.Within("music");
            if (heardOf != Mixer.rewired) { heardOf = Mixer.rewired; foreach (var p in new[] { menu, lull, fight, boss }) p.on = false; }
            float dt = Time.unscaledDeltaTime; if (phase != Run.phase) { if (Run.phase == "dead") End("dead"); else if (Run.phase == "won") End("won"); else if (phase == "dead" || phase == "won") endLevel = -1; phase = Run.phase; }
            bool play = phase == "play" || phase == "pause", hush = Run.lull > 0 || Run.wave == 0, big = play && Run.boss && Run.bossMax > 0; float m = play && !hush ? Measure() : 0; heat = Mathf.MoveTowards(heat, m, dt * (m > heat ? .45f : .10f)); Intensity = heat; float dim = phase == "pause" ? .5f : 1;
            menu.want[0] = phase == "menu" ? 1 : phase == "loading" || phase == "boot" ? .0f : 0; bool quiet = (play && hush && !big) || phase == "cards"; lull.want[0] = quiet ? dim : play && !big ? Mathf.Clamp01(.5f - heat * 1.6f) * dim : 0; lull.want[1] = quiet ? dim : 0;
            bool war = play && !hush && !big; fight.want[0] = war ? dim * Ramp(.10f, .24f) : 0; fight.want[1] = war ? dim * Ramp(.24f, .42f) : 0; fight.want[2] = war ? dim * Ramp(.42f, .60f) : 0; fight.want[3] = war ? dim * Ramp(.60f, .82f) : 0;
            boss.want[0] = big ? dim : 0; boss.want[1] = big && (Run.bossPhase > 1 || Run.bossHealth < Run.bossMax * .4f) ? dim : 0;
            Tick(menu, dt, 2.5f, 1.8f); Tick(lull, dt, 4, 3); Tick(fight, dt, 1.4f, 4.5f); Tick(boss, dt, .8f, 3); if (endLevel < 0) { endLevel = Mathf.MoveTowards(endLevel, -2, dt * .8f); ending.volume = Mathf.Max(0, 2 + endLevel) * mix.GroupLevel(Group.Music); if (endLevel <= -2) { ending.Stop(); endLevel = 0; } } else if (ending.isPlaying) ending.volume = endLevel * mix.GroupLevel(Group.Music);
        }
        float Ramp(float a, float b) { return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, heat)); }
        void End(string name) { GameDev.Lap("others till music"); ending.clip = Resources.Load<AudioClip>("Audio/Music/" + name); ending.Play(); GameDev.Lap("music ends"); endLevel = 1; heat = 0; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Go()
        {
            var g = new GameObject("sound"); DontDestroyOnLoad(g); g.AddComponent<Mixer>(); g.AddComponent<Sfx>(); g.AddComponent<Beds>(); g.AddComponent<Music>();
        }
    }
}

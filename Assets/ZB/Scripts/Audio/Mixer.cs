using System;
using System.Collections.Generic;
using UnityEngine;

// The desk: a bank of clips, a fixed set of voices shared by priority, groups with their own levels, and the last stage before the ears.
namespace ZB.Audio
{
    // What sound needs to know beyond Contracts.cs. Plain delegates with sensible defaults; the game or the town may replace any of them.
    public static class AudioData
    {
        public static Func<string, float> Level = id => Ui.UiData.Value(id, .8f);          // "master" "effects" "voices" "ambience" "music", 0..1
        public static Func<float> Rain = () => .45f;                                       // 0 dry .. 1 downpour
        public static Func<IReadOnlyList<Vector3>> Lamps = () => Array.Empty<Vector3>();   // buzzing street lamps
        public static Func<IReadOnlyList<Vector3>> Fires = () => Array.Empty<Vector3>();   // things that burn all night: cars, barrels
        public static Func<IReadOnlyList<Vector3>> Spouts = () => Array.Empty<Vector3>();  // gutters and drainpipes running
        public static Func<bool> Tinnitus = () => Ui.UiData.On("tinnitus", true);
    }

    public enum Group { Effects, Voices, Ambience, Music, Interface }

    // Clips by name: "gun_carbine~0", "gun_carbine~1" ... are takes of one sound, dealt like cards so that none comes back soon.
    public static class Bank
    {
        class Takes { public AudioClip[] clips; public int[] order; public int at; }
        static readonly Dictionary<string, Takes> all = new Dictionary<string, Takes>();
        public static int Count => all.Count;

        public static void Load()
        {
            if (all.Count > 0) return; var lists = new Dictionary<string, List<AudioClip>>();
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Fx")) { int cut = c.name.IndexOf('~'); string n = cut < 0 ? c.name : c.name.Substring(0, cut); if (!lists.TryGetValue(n, out var l)) lists[n] = l = new List<AudioClip>(); l.Add(c); }
            foreach (var l in lists) { var t = new Takes { clips = l.Value.ToArray(), order = new int[l.Value.Count] }; for (int i = 0; i < t.order.Length; i++) t.order[i] = i; Shuffle(t); all[l.Key] = t; }
        }
        static void Shuffle(Takes t)
        {
            int last = t.order[t.order.Length - 1]; for (int i = t.order.Length - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (t.order[i], t.order[j]) = (t.order[j], t.order[i]); }
            if (t.order.Length > 1 && t.order[0] == last) (t.order[0], t.order[1]) = (t.order[1], t.order[0]); t.at = 0;
        }
        public static bool Has(string name) { return all.ContainsKey(name); }
        public static AudioClip Next(string name)
        {
            if (!all.TryGetValue(name, out var t)) return null; if (t.at >= t.order.Length) Shuffle(t); return t.clips[t.order[t.at++]];
        }
    }

    public class Voice
    {
        public AudioSource s; public AudioLowPassFilter low; public Group group; public int priority; public float level, pitch, born, fade = 1, fadeSpeed; public Component owner; public string name = ""; public bool own;   // own: belongs to a loop, never stolen
        public bool Busy => s.isPlaying || Time.unscaledTime < born + .05f;
        public void Out(float seconds) { fadeSpeed = 1 / Mathf.Max(.01f, seconds); }
    }

    public class Mixer : MonoBehaviour
    {
        public static Mixer I; public static float Open { get; private set; } = .6f;       // 0 narrow street .. 1 square
        const int Voices = 44; readonly List<Voice> voices = new List<Voice>(); readonly float[] level = new float[5]; readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        Transform ears; Master master; AudioReverbZone zone; float duck = 1, duckHold, levelsAt, focus = 1; int ray; readonly float[] walls = new float[8]; AudioListener mine;

        public static Transform Ears => I.ears;
        public Master Out => master;

        void Awake()
        {
            AudioSettings.OnAudioConfigurationChanged -= Rewired; AudioSettings.OnAudioConfigurationChanged += Rewired; I = this; Bank.Load(); var e = new GameObject("ears"); DontDestroyOnLoad(e); ears = e.transform; mine = e.AddComponent<AudioListener>(); master = e.AddComponent<Master>();
            for (int i = 0; i < Voices; i++) voices.Add(NewVoice()); for (int i = 0; i < 8; i++) walls[i] = 14; ReadLevels();
#if !UNITY_WEBGL
            zone = e.AddComponent<AudioReverbZone>(); zone.minDistance = 400; zone.maxDistance = 500; zone.reverbPreset = AudioReverbPreset.User; zone.room = -900; zone.roomLF = 0;
#endif
        }
        // Headphones in or out: the engine starts its sound afresh and everything that was playing is silent. Loops and music begin again.
        public static int rewired; static void Rewired(bool device) { rewired++; if (I) I.StartCoroutine(I.Again()); }
        System.Collections.IEnumerator Again() { yield return null; foreach (var v in voices) if (v.own && v.s && v.s.clip && !v.s.isPlaying) v.s.Play(); }
        Voice NewVoice()
        {
            var g = new GameObject("voice"); g.transform.SetParent(transform, false); var s = g.AddComponent<AudioSource>(); s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Custom; s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Rolloff);
            var v = new Voice { s = s }; v.low = g.AddComponent<AudioLowPassFilter>(); v.low.enabled = false; return v;
        }
        // full up close, then a little steeper than nature so a far crowd stays behind a near one; silent at the far end
        static readonly AnimationCurve Rolloff = Curve();
        static AnimationCurve Curve() { var c = new AnimationCurve(); for (int i = 0; i <= 24; i++) { float x = i / 24f, d = Mathf.Max(0, x * 70 - 4); c.AddKey(new Keyframe(x, Mathf.Clamp01(1 / (1 + d * .16f)) * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(.7f, 1, x)))); } for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0); return c; }

        void ReadLevels()
        {
            float m = Curve01(AudioData.Level("master")); level[0] = m * Curve01(AudioData.Level("effects")); level[1] = m * Curve01(AudioData.Level("voices")); level[2] = m * Curve01(AudioData.Level("ambience")); level[3] = m * Curve01(AudioData.Level("music")); level[4] = level[0];
        }
        static float Curve01(float v) { return v <= .001f ? 0 : Mathf.Pow(v / .8f, 1.7f); }   // sliders that feel even; 80 % is as mixed, above it a little louder
        public float GroupLevel(Group g) { return level[(int)g] * (g == Group.Interface ? 1 : g == Group.Music ? Mathf.Lerp(1, duck, .75f) : duck); }

        // ---------- playing ----------
        // gap: the same sound is not started twice within this many seconds. Returns null when it was refused.
        public Voice Play(string name, Vector3 at, float volume = 1, Group group = Group.Effects, int priority = 5, float vary = .05f, float gap = 0, float delay = 0, float flat = 0, float pitch = 1, Component owner = null)
        {
            if (gap > 0) { if (lastAt.TryGetValue(name, out float t) && Time.unscaledTime - t < gap) return null; lastAt[name] = Time.unscaledTime; }
            var clip = Bank.Next(name); if (!clip) return null; float far = flat >= 1 ? 0 : (at - ears.position).magnitude; if (far > 72) return null;
            var v = Free(priority, volume / (1 + far * .12f)); if (v == null) return null;
            v.name = name; v.group = group; v.priority = priority; v.level = volume; v.pitch = pitch * UnityEngine.Random.Range(1 - vary, 1 + vary); v.born = Time.unscaledTime + delay; v.fade = 1; v.fadeSpeed = 0; v.owner = owner; v.own = false;
            var s = v.s; s.transform.position = at; s.clip = clip; s.loop = false; s.spatialBlend = 1 - flat; s.maxDistance = 70; s.spread = Mathf.Lerp(70, 10, far / 20); s.reverbZoneMix = group == Group.Interface ? 0 : flat >= 1 ? .3f : 1;
            // walls between, and air: both take the top off
            float cut = 22000; if (flat < 1) { cut = Mathf.Lerp(20000, 3200, Mathf.InverseLerp(8, 55, far)); if (far > 3 && Physics.Linecast(ears.position, at + Vector3.up * .8f, out var h, Layer.Solid, QueryTriggerInteraction.Ignore) && (h.point - at).sqrMagnitude > 2.2f) cut = Mathf.Min(cut, 1500); }
            v.low.enabled = cut < 15000; if (v.low.enabled) v.low.cutoffFrequency = cut; Apply(v); if (delay > 0) s.PlayDelayed(delay / Mathf.Max(.2f, Time.timeScale > .01f ? Mathf.Lerp(1, Time.timeScale, .6f) : 1)); else s.Play(); return v;
        }
        public Voice Flat(string name, float volume = 1, Group group = Group.Interface, int priority = 9, float vary = .03f, float gap = 0, float delay = 0) { return Play(name, ears.position, volume, group, priority, vary, gap, delay, 1); }

        // A free voice, or the least important one that matters less than the newcomer.
        Voice Free(int priority, float loud)
        {
            Voice worst = null; float w = float.MaxValue;
            foreach (var v in voices) { if (v.own) continue; if (!v.Busy) return v; float left = v.s.clip ? 1 - v.s.time / v.s.clip.length : 0, k = v.priority * 10 + v.level * left * 5; if (k < w) { w = k; worst = v; } }
            if (worst == null || worst.priority > priority) return null; worst.s.Stop(); return worst;
        }

        // A voice kept for a loop (fire, lamps, beds). It is the caller's until given back.
        public Voice Hold(AudioClip clip, Group group, float flat, float reach = 26)
        {
            var v = NewVoice(); voices.Add(v); v.own = true; v.group = group; v.pitch = 1; v.level = 0; v.priority = 9; v.name = clip ? clip.name : "loop"; v.s.clip = clip; v.s.loop = true; v.s.spatialBlend = 1 - flat; v.s.maxDistance = reach; v.s.reverbZoneMix = flat > .5f ? 0 : .5f; if (clip) v.s.time = UnityEngine.Random.value * clip.length * .9f; Apply(v); v.s.Play(); return v;
        }
        public void Release(Voice v) { if (v == null) return; voices.Remove(v); if (v.s) Destroy(v.s.gameObject); }

        public int Playing(Group g) { int n = 0; foreach (var v in voices) if (!v.own && v.group == g && v.Busy) n++; return n; }
        public Voice Of(Component owner) { foreach (var v in voices) if (v.owner == owner && owner && v.Busy) return v; return null; }
        public int Named(string start) { int n = 0; foreach (var v in voices) if (v.Busy && v.name.EndsWith(start, StringComparison.Ordinal)) n++; return n; }

        // Everything but the explosion steps back for a moment.
        public void Duck(float to, float hold) { duck = Mathf.Min(duck, to); duckHold = Mathf.Max(duckHold, hold); }
        // Deaf for a moment, but only once the bang itself has been heard.
        public void Muffle(float amount, float after = .09f) { deaf = Mathf.Max(deaf, amount); deafAt = Time.unscaledTime + after; }
        float deaf, deafAt;

        void Apply(Voice v)
        {
            v.s.volume = Mathf.Clamp01(v.level * v.fade * (v.priority >= 9 && !v.own ? level[(int)v.group] : GroupLevel(v.group)));      // what caused the ducking is not ducked
            v.s.pitch = v.pitch * (v.group == Group.Interface || v.group == Group.Music ? 1 : focus);
        }

        void LateUpdate()
        { using var part_ = GameDev.Within("mixer late");
            float dt = Time.unscaledDeltaTime; if (deaf > 0 && Time.unscaledTime > deafAt) { master.Muffle(deaf); deaf = 0; } if (Time.unscaledTime > levelsAt) { levelsAt = Time.unscaledTime + .25f; ReadLevels(); }
            duckHold -= dt; if (duckHold <= 0) duck = Mathf.MoveTowards(duck, 1, dt * .9f); focus = Mathf.MoveTowards(focus, Run.focusOn && Run.phase == "play" ? .62f : 1, dt * 3.5f);
            foreach (var v in voices) { if (v.fadeSpeed > 0) { v.fade -= v.fadeSpeed * dt; if (v.fade <= 0) { v.s.Stop(); v.fadeSpeed = 0; } } if (v.own || v.s.isPlaying) Apply(v); }
            Follow(); Feel();
        }

        // From above, the ears stay with the survivor and only the direction comes from the camera; over the shoulder they are at the lens.
        void Follow()
        {
            var c = Camera.main; if (!c) return; if (c.TryGetComponent(out AudioListener other) && other.enabled) other.enabled = false; var hero = Run.heroBody && Run.phase != "menu" ? Run.heroBody.transform : null;
            if (!hero) { ears.SetPositionAndRotation(c.transform.position, c.transform.rotation); return; }
            var head = hero.position + Vector3.up * 1.7f; bool top = Run.view == View.Top; var f = c.transform.forward; f.y = 0; if (f.sqrMagnitude < .01f) f = c.transform.up; ears.SetPositionAndRotation(Vector3.Lerp(head, c.transform.position, top ? .22f : .7f), top ? Quaternion.LookRotation(f) : c.transform.rotation);
        }

        // One ray a frame tells how far the walls are; the reverb and the gunshots' tails listen to it.
        void Feel()
        {
            ray = (ray + 1) % 8; var from = ears.position + Vector3.up * .5f; var d = Quaternion.Euler(0, ray * 45, 0) * Vector3.forward; walls[ray] = Physics.Raycast(from, d, out var h, 45, Layer.Solid, QueryTriggerInteraction.Ignore) ? h.distance : 45;
            float sum = 0; foreach (var w in walls) sum += Mathf.Min(w, 32); Open = Mathf.MoveTowards(Open, Mathf.InverseLerp(6, 21, sum / 8), Time.unscaledDeltaTime * .8f);
            if (!zone || ray != 0) return; zone.decayTime = Mathf.Lerp(1.05f, 2.3f, Open); zone.decayHFRatio = .55f; zone.reflections = (int)Mathf.Lerp(-900, -2600, Open); zone.reflectionsDelay = Mathf.Lerp(.012f, .07f, Open); zone.reverb = (int)Mathf.Lerp(-900, -1300, Open); zone.reverbDelay = Mathf.Lerp(.02f, .09f, Open); zone.room = -1100; zone.roomHF = -700; zone.diffusion = 100; zone.density = 100;
        }
    }

    // Last stage: rumble out, a deaf moment after a blast, and a limiter so that a bad minute never distorts. Sits with the ears.
    public class Master : MonoBehaviour
    {
        readonly float[] rumble = new float[2], dull1 = new float[2], dull2 = new float[2]; float gain = 1, kRumble, kDull = 1, release, wantDull = 1; float muffle; float[] ahead; int at, look;
        public bool silent;                                 // tests on someone else's Mac: measure, do not play
        public float[] tape; public int tapeAt; public float peak, squeeze = 1;
        int rate;

        void Awake()
        {
            rate = AudioSettings.outputSampleRate; kRumble = 1 - Mathf.Exp(-2 * Mathf.PI * 28 / rate); release = 1 - Mathf.Exp(-1f / (rate * .16f)); look = Mathf.Max(8, rate / 700); ahead = new float[look * 2]; silent = Application.isBatchMode;
        }
        public void Muffle(float amount) { muffle = Mathf.Max(muffle, amount); }
        void Update()
        { using var part_ = GameDev.Within("mixer");
            muffle = Mathf.MoveTowards(muffle, 0, Time.unscaledDeltaTime * .42f); float base_ = Run.phase == "pause" ? 1500 : Run.focusOn && Run.phase == "play" ? 5200 : 22000, hz = Mathf.Lerp(base_, 480, Mathf.Clamp01(muffle)); wantDull = hz > 20000 ? 1 : 1 - Mathf.Exp(-2 * Mathf.PI * hz / rate);
        }
        void OnAudioFilterRead(float[] d, int c)
        {
            if (c > 2 || ahead == null) return;
            for (int i = 0; i < d.Length; i += c)
            {
                kDull += (wantDull - kDull) * .0006f; float loud = 0;
                for (int j = 0; j < c; j++)
                {
                    float x = d[i + j]; rumble[j] += (x - rumble[j]) * kRumble; x -= rumble[j]; dull1[j] += (x - dull1[j]) * kDull; dull2[j] += (dull1[j] - dull2[j]) * kDull; x = kDull > .995f ? x : dull2[j]; if (x < 1e-15f && x > -1e-15f) x = 0;
                    int k = at * 2 + j; float old = ahead[k]; ahead[k] = x; d[i + j] = old; float a = x < 0 ? -x : x; if (a > loud) loud = a;
                }
                at = (at + 1) % look; float need = loud > .86f ? .86f / loud : 1; if (need < gain) gain += (need - gain) * .12f; else gain += (1 - gain) * release;     // a millisecond and a half of warning, so the first instant survives
                for (int j = 0; j < c; j++) { float y = d[i + j] * gain; y = y > .95f ? .95f : y < -.95f ? -.95f : y; d[i + j] = y; float a = y < 0 ? -y : y; if (a > peak) peak = a; }
                if (gain < squeeze) squeeze = gain;
            }
            var t = tape; if (t != null) for (int i = 0; i < d.Length && tapeAt < t.Length; i++) t[tapeAt++] = d[i]; if (silent) Array.Clear(d, 0, d.Length);
        }
    }
}

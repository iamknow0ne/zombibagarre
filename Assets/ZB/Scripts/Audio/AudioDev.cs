#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// A rehearsal nobody hears: plays a whole made-up night through the real mixer with the speakers muted, and keeps the tape.
// Logs/rehearsal.wav and Logs/rehearsal.txt (what happened when) are then measured by Editor/Audio/Tools~/listen.py.
// Run with: stills.py do "call ZB.Audio.AudioDev Rehearse"
namespace ZB.Audio
{
    public static class AudioDev
    {
        static readonly List<string> log = new List<string>(); static float t0; static Master master;
        static void Mark(string what) { log.Add((master.tapeAt / 2f / AudioSettings.outputSampleRate).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "\t" + what); }
        static WaitForSecondsRealtime S(float s) { return new WaitForSecondsRealtime(s); }

        public static IEnumerator Rehearse()
        {
            master = Mixer.I.Out; master.silent = true; int rate = AudioSettings.outputSampleRate; master.tape = new float[rate * 2 * 170]; master.tapeAt = 0; master.peak = 0; master.squeeze = 1; log.Clear(); Mark("rate " + rate + " clips " + Bank.Count);
            Ui.UiDev.Fight(); Run.phase = "menu"; Mark("menu"); yield return S(9); Mark("ui"); foreach (var u in new[] { "hover", "click", "back", "buy", "deny", "stamp", "paper", "print", "go" }) { Ev.Ui(u); yield return S(.55f); }
            Run.phase = "play"; Run.lull = 10; Run.foesLeft = 0; Run.foeSpots.Clear(); Run.boss = null; Run.bossMax = 0; Run.health = 100; Mark("lull"); yield return S(9); Run.lull = 0; Run.foesLeft = 20; Ev.WaveStart(7); Mark("wave"); yield return S(3);
            var hero = Run.heroBody.transform; var walkers = new List<Body>(); for (int i = 0; i < 12; i++) { var b = Make.Foe("walker", i); b.transform.position = hero.position + Quaternion.Euler(0, i * 30, 0) * Vector3.forward * (5 + i % 4 * 4); walkers.Add(b); }
            Mark("voices"); foreach (var m in new[] { "idle", "alert", "attack", "pain", "death" }) { Mark("voice " + m); for (int i = 0; i < 6; i++) { Ev.Voice(walkers[(i * 5) % 12], m); yield return S(.35f); } yield return S(.8f); }
            foreach (var w in walkers) Run.foeSpots.Add(w.transform.position);
            foreach (var (id, shots, gap) in new[] { ("carbine", 12, .17f), ("smg", 24, .075f), ("shotgun", 3, .72f), ("revolver", 4, .48f), ("marksman", 2, .95f), ("launcher", 2, 1.0f), ("arc", 4, .48f), ("flame", 28, .065f) })
            {
                Run.right = new Slot { id = id, ammo = 10, magazine = 24 }; Mark("gun " + id); for (int i = 0; i < shots; i++) { var at = hero.position + Vector3.up * 1.4f; Ev.Shot(id, at, hero.forward); var p = at + hero.forward * 9; Ev.Impact(p, -hero.forward, hero.forward, i % 3 == 0 ? Surf.Stone : Surf.Flesh, Dmg.Bullet); if (i % 5 == 0) Ev.Voice(walkers[i % 12], "pain"); if (id == "launcher") Later(.5f, () => Ev.Blast(p, 4, Dmg.Blast)); yield return S(gap); }
                yield return S(1.1f); Mark("reload " + id); for (float r = 0; r < 1; r += Time.unscaledDeltaTime / 1.6f) { Run.right.reload = r; yield return null; } Run.right.reload = -1; yield return S(.3f);
            }
            Mark("blades"); foreach (var id in new[] { "katana", "axe", "spear", "hammer", "dual" }) { for (int i = 0; i < 3; i++) { Ev.Swing(id, hero.position + Vector3.up, i / 2f); yield return S(.12f); Ev.Impact(hero.position + hero.forward + Vector3.up, Vector3.up, hero.forward, i == 1 ? Surf.Stone : Surf.Flesh, id == "hammer" ? Dmg.Blunt : Dmg.Blade); yield return S(.38f); } }
            Mark("thrown"); foreach (var d in new[] { Dmg.Blast, Dmg.Fire, Dmg.Frost, Dmg.Shock }) { Mark("blast " + d); Ev.Blast(hero.position + new Vector3(5, 0, 8), 4, d); if (d == Dmg.Fire) Ev.Fire(hero.position + new Vector3(5, 0, 5), 2.4f, 3); yield return S(2.6f); }
            Mark("broke"); foreach (var s in new[] { Surf.Glass, Surf.Wood, Surf.Stone, Surf.Plaster, Surf.Metal }) { Ev.Broke(hero.position + new Vector3(3, 1, 4), s, 2); yield return S(1.1f); }
            Mark("steps"); for (int i = 0; i < 12; i++) { Ev.Step(i < 6 ? Surf.Stone : Surf.Water, hero.position, .7f); yield return S(.32f); } Mark("near blast"); Ev.Blast(hero.position + Vector3.forward * 2, 4, Dmg.Blast); yield return S(4);
            Mark("boss"); Run.boss = Make.Foe("warden", 1); Run.boss.transform.position = hero.position + Vector3.forward * 12; Run.bossMax = 1000; Run.bossHealth = 1000; Ev.BossStart(Run.boss); yield return S(4); Ev.Voice(Run.boss, "roar"); yield return S(5); for (int i = 0; i < 10; i++) { Ev.Shot("carbine", hero.position + Vector3.up, hero.forward); yield return S(.17f); } Run.bossPhase = 2; Mark("boss 2"); yield return S(7);
            Mark("dead"); Ev.HeroDied(); Run.phase = "dead"; yield return S(12); Mark("end"); Write(rate); Run.boss = null; Run.bossMax = 0; Run.phase = "menu"; foreach (var w in walkers) Object.Destroy(w.gameObject);
        }
        static void Later(float s, System.Action a) { Ui.UiDev.Later(a, s); }

        static void Write(int rate)
        {
            int n = master.tapeAt; var tape = master.tape; master.tape = null; log.Add("peak " + master.peak + " limiter " + (20 * Mathf.Log10(master.squeeze)).ToString("0.0") + " dB"); File.WriteAllLines("Logs/rehearsal.txt", log);
            using (var w = new BinaryWriter(File.Create("Logs/rehearsal.wav")))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                for (int i = 0; i < n; i++) w.Write((short)(Mathf.Clamp(tape[i], -1, 1) * 32767));
            }
        }
    }
}
#endif

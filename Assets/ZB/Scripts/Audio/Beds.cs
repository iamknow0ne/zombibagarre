using System.Collections.Generic;
using UnityEngine;

// The town at night: wind, rain, lamps, gutters, fires, and whatever happens three streets away.
namespace ZB.Audio
{
    public class Beds : MonoBehaviour
    {
        static readonly Dictionary<string, AudioClip> loops = new Dictionary<string, AudioClip>();
        public static AudioClip Loop(string n) { if (!loops.TryGetValue(n, out var c)) loops[n] = c = Resources.Load<AudioClip>("Audio/Bed/" + n); return c; }

        Mixer mix; Voice wind, town, soft, street, roof; float rain, calm = 1;
        // the nearest few of each kind of fixed sound follow the ears round the town
        class Near { public string loop; public float reach, level; public Voice[] v; public Vector3[] at; public System.Func<IReadOnlyList<Vector3>> where; }
        Near[] near; float nearAt;

        // name, seconds between (from, to), level
        static readonly (string n, float a, float b, float v)[] distant = { ("far_dog", 22, 70, 1), ("far_siren", 70, 190, .9f), ("far_gun", 35, 110, .9f), ("far_metal", 26, 80, .9f), ("far_glass", 45, 140, .8f), ("far_crowd", 18, 55, 1), ("far_thunder", 40, 120, 1) }; readonly float[] due = new float[7]; float hour = 40; int strikes; float strikeAt;

        void Start()
        {
            mix = GetComponent<Mixer>(); wind = mix.Hold(Loop("wind"), Group.Ambience, 1); town = mix.Hold(Loop("town"), Group.Ambience, 1); soft = mix.Hold(Loop("rain_soft"), Group.Ambience, 1); street = mix.Hold(Loop("rain_street"), Group.Ambience, 1); roof = mix.Hold(Loop("rain_roof"), Group.Ambience, 1);
            near = new[] { Make("lamp", 11, .5f, 2, () => AudioData.Lamps()), Make("fire_big", 24, .75f, 2, () => AudioData.Fires()), Make("spout", 15, .6f, 2, () => AudioData.Spouts()) }; for (int i = 0; i < due.Length; i++) due[i] = Time.unscaledTime + Random.Range(distant[i].a * .3f, distant[i].b * .7f);
        }
        Near Make(string loop, float reach, float level, int n, System.Func<IReadOnlyList<Vector3>> where)
        {
            var k = new Near { loop = loop, reach = reach, level = level, where = where, v = new Voice[n], at = new Vector3[n] }; for (int i = 0; i < n; i++) { k.v[i] = mix.Hold(Loop(loop), Group.Ambience, 0, reach); k.v[i].pitch = Random.Range(.94f, 1.06f); } return k;
        }

        void Update()
        { using var part_ = GameDev.Within("beds");
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime; bool loading = Run.phase == "boot" || Run.phase == "loading"; calm = Mathf.MoveTowards(calm, loading ? 0 : Run.phase == "play" && Run.lull <= 0 ? .62f : 1, dt * .4f); rain = Mathf.MoveTowards(rain, AudioData.Rain(), dt * .15f);
            float gust = .75f + .25f * Mathf.PerlinNoise(t * .07f, 3), narrow = 1 - Mixer.Open; wind.level = calm * gust * .9f; town.level = calm * .9f; soft.level = calm * Mathf.Sqrt(Mathf.Clamp01(rain * 2)) * Mathf.Clamp01(1.6f - rain) * .9f; street.level = calm * Mathf.Clamp01(rain * 1.25f - .15f) * .9f; roof.level = calm * Mathf.Clamp01(rain * 1.2f - .2f) * narrow * .8f;
            if (t > nearAt) { nearAt = t + .4f; foreach (var n in near) Place(n); } foreach (var n in near) for (int i = 0; i < n.v.Length; i++) { bool here = n.at[i].y > -999; n.v[i].level = Mathf.MoveTowards(n.v[i].level, here ? n.level * calm * (n.loop == "spout" ? Mathf.Clamp01(rain * 2) : 1) : 0, dt * 1.6f); }
            if (loading) return; Distance(t);
        }

        void Place(Near n)
        {
            var all = n.where(); var ears = Mixer.Ears.position; for (int i = 0; i < n.v.Length; i++)
            {
                int best = -1; float d = n.reach * n.reach; for (int k = 0; k < all.Count; k++) { float q = (all[k] - ears).sqrMagnitude; if (q >= d) continue; bool taken = false; for (int j = 0; j < i; j++) if ((n.at[j] - all[k]).sqrMagnitude < .01f) taken = true; if (!taken) { d = q; best = k; } }
                var to = best < 0 ? new Vector3(0, -9999, 0) : all[best]; if ((to - n.at[i]).sqrMagnitude > .01f && best >= 0) { n.v[i].level = 0; n.v[i].s.transform.position = to; } n.at[i] = to;
            }
        }

        // Far things come from a direction, without getting nearer when you walk towards them. They hold their breath in the thick of a fight.
        void Distance(float t)
        {
            bool busy = Sfx.Heat > .35f || (Run.boss && Run.bossMax > 0); for (int i = 0; i < due.Length; i++)
            {
                if (t < due[i]) continue; due[i] = t + Random.Range(distant[i].a, distant[i].b); if (busy || (distant[i].n == "far_thunder" && rain < .4f)) continue; var d = Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * 7; mix.Play(distant[i].n, Mixer.Ears.position + d, distant[i].v * Random.Range(.7f, 1), Group.Ambience, 1, .06f, 0, 0, .4f);
            }
            if (t > hour) { hour = t + Random.Range(170, 260); if (!busy) { strikes = 3; strikeAt = t; } } if (strikes > 0 && t > strikeAt) { strikes--; strikeAt = t + 2.9f; mix.Play("far_bell", Mixer.Ears.position + new Vector3(0, 3, 7), .8f, Group.Ambience, 3, .001f, 0, 0, .5f); }
        }
    }
}

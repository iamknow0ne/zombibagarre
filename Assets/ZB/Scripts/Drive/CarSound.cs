using UnityEngine;
using ZB.Audio;

// The noise of a car: three loops of the engine that hand over to each other, tyres, wind of the wet road, horn. The loops are made by Editor/Garage/sounds.py.
namespace ZB.Play
{
    public sealed partial class Car
    {
        Voice low_, high_, road, squeal, siren; float revs, noisyAt, screechFor; int gear; bool pulled;
        static AudioClip Clip(string n) { return Resources.Load<AudioClip>("Drive/Sound/" + n); }

        public void StartUp() { Prepare(); StartCoroutine(Soften()); if (!Mixer.I) return; Mixer.I.Play("car_start", at, .8f, Group.Effects, 7, .04f, 0, 0, .3f); Loops(); }
        void Loops()
        {
            if (low_ != null || !Mixer.I) return; low_ = Hold("engine_low"); high_ = Hold("engine_high"); road = Hold("road"); squeal = Hold("squeal"); if (kind.siren) siren = Hold("radio");
        }
        static Voice Hold(string n) { var c = Clip(n); return c ? Mixer.I.Hold(c, Group.Effects, .35f, 45) : null; }
        void Silence() { if (!Mixer.I) return; foreach (var v in new[] { low_, high_, road, squeal, siren }) if (v != null) Mixer.I.Release(v); low_ = high_ = road = squeal = siren = null; }

        void Sound(float dt)
        {
            if (low_ == null) return; if (!driven && velocity.sqrMagnitude < .1f) { Silence(); return; }
            // four gears: the note climbs, drops, climbs again
            float v = Mathf.Abs(speed) / kind.top, span = 1f / 3.4f; int g = speed < -.3f ? 0 : Mathf.Clamp((int)(v / span), 0, 3); if (g > gear || v / span < gear - .25f) gear = g; float within = Mathf.Clamp01((v - gear * span) / span), pull = Mathf.Abs(throttle); float want = Runs ? .16f + within * .72f + pull * .16f : 0; if (hand && pull > .2f) want = Mathf.Max(want, .8f); revs = Mathf.Lerp(revs, want, Geo.Ease(7, dt));
            float cough = fuel < 6 || stage >= 2 ? 1 - .5f * Mathf.Clamp01(Mathf.PerlinNoise(Time.time * 6, 8) * 2 - 1) : 1; float heavy = kind.mass > 1.5f ? .74f : 1; Put(low_, (.50f + pull * .2f) * (1 - revs * .75f) * cough * (Runs ? 1 : 0), (.62f + revs * 1.35f) * heavy); Put(high_, revs * (.35f + pull * .45f) * cough * (Runs ? 1 : 0), (.42f + revs * .80f) * heavy);
            Put(road, Mathf.Clamp01(velocity.magnitude / 15) * .5f, .8f + velocity.magnitude * .02f); if (hand && !pulled && Mathf.Abs(speed) > 1.5f && Mixer.I) Mixer.I.Play("car_handbrake", at + Vector3.up * .5f, .8f, Group.Effects, 6, .04f, .3f, 0, .3f); pulled = hand; screechFor -= dt; bool slides = Mathf.Abs(slip) > 2 || hand && Mathf.Abs(speed) > 4 || braking && Mathf.Abs(speed) > 9; Put(squeal, Mathf.Clamp01((slides ? .30f : 0) + (screechFor > 0 ? .25f : 0)), 1 + Mathf.Abs(slip) * .02f); Put(siren, driven && Runs ? .22f : 0, 1);
            if (driven && Time.time > noisyAt) { noisyAt = Time.time + .5f; Horde.Hear(at, 12 + revs * 22); }
        }
        void Put(Voice v, float loud, float pitch) { if (v == null || !v.s) return; v.level = Mathf.MoveTowards(v.level, loud, Time.deltaTime * 3.5f); v.pitch = pitch; v.s.transform.position = at + Vector3.up * .7f; }
        void Screech() { screechFor = .12f; }

        public void Horn() { if (!Mixer.I || wrecked) return; Mixer.I.Play("car_horn", at + Vector3.up, .9f, Group.Effects, 7, .01f, .35f, 0, .2f, kind.mass > 3 ? .72f : 1); Horde.Hear(at, 48); }
        void Thump(Vector3 p, float strength) { if (Mixer.I) Mixer.I.Play("car_crash", p, Mathf.Clamp01(.25f + strength / 13), Group.Effects, 7, .1f, .08f, 0, .15f); }
        void Thud(Vector3 p, float hit, bool big) { if (Mixer.I) Mixer.I.Play("car_thud", p, Mathf.Clamp01(.35f + hit / 14), Group.Effects, 6, .14f, .05f, 0, .15f, big ? .75f : 1); }
        public void Slam() { if (Mixer.I) Mixer.I.Play("car_door", Seat, .7f, Group.Effects, 6, .05f, .1f, 0, .2f); }
    }
}

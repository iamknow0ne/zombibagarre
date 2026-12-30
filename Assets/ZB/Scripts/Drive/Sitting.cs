using UnityEngine;
using ZB.Cast;

// Puts the hero's body in the seat. Runs after the cast has posed everybody: the chest and the arms keep their aim, the hips, the legs and,
// when nothing is being shot at, the hands on the wheel are decided here.
namespace ZB.Play
{
    [DefaultExecutionOrder(5001)]
    public sealed class Sitting : MonoBehaviour
    {
        Hero hero; Person body; float hands = 1, lean; readonly System.Collections.Generic.List<Renderer> gun = new System.Collections.Generic.List<Renderer>(); bool gunSeen = true;
        public static void Down(Hero h) { var s = h.GetComponent<Sitting>(); if (!s) s = h.gameObject.AddComponent<Sitting>(); s.hero = h; s.body = h.body as Person; s.enabled = true; s.hands = 0; }
        void OnDisable() { Gun(true); }

        void LateUpdate()
        { using var part_ = GameDev.Within("sitting late");
            var c = hero ? hero.car : null; if (!c || !body || body.dead) { enabled = false; return; } if (Time.deltaTime <= 0) return;
            float dt = Time.deltaTime, k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, 1, hero.Boarded)); bool fights = hero.Shooting; hands = Mathf.MoveTowards(hands, fights || !hero.Seated ? 0 : 1, dt * 4); var b = body.bones; var t = c.transform; var q = t.rotation;
            // leaning out a little on the side being shot at
            float side = fights ? Vector3.Dot(hero.flatAim, t.right) : 0; lean = Mathf.Lerp(lean, side < -.35f ? -.10f : side > .35f ? .12f : 0, Geo.Ease(8, dt)); var hips = b[Rig.Hips]; var was = hips.position; var seat = t.TransformPoint(new Vector3(c.info.seat[0] + lean, c.info.seat[1] + .05f, c.info.seat[2] - .06f)); var to = Vector3.Lerp(was, seat, k); var move = to - was;
            hips.position = to; hips.rotation = Quaternion.Slerp(hips.rotation, q * Quaternion.Euler(-9 * hands, 0, 0) * (Quaternion.Inverse(hero.transform.rotation) * hips.rotation), k);
            foreach (var g in hero.hands) if (g != null && g.model && g.model.transform.parent == hero.transform) g.model.transform.position += move;
            for (int s = -1; s <= 1; s += 2)
            {
                int th = s < 0 ? Rig.ThighL : Rig.ThighR; Turn(b[th], q * Quaternion.Euler(-80, s * 7, 0), k); Turn(b[th + 1], q * Quaternion.Euler(-28, s * 3, 0), k); Turn(b[th + 2], q * Quaternion.Euler(-34 + (s > 0 ? 14 * Mathf.Abs(c.throttle) : 0), 0, 0), k);
            }
            float grip = hands * k; if (grip > .01f && c.Wheel(out var hub, out var spin)) for (int s = -1; s <= 1; s += 2) Reach(b, s < 0 ? Rig.L : Rig.R, s, hub + spin * new Vector3(s * .175f, .05f, -.02f), q, grip);
            Gun(!hero.Seated ? false : hands < .6f);
        }
        static void Turn(Transform b, Quaternion to, float k) { b.rotation = Quaternion.Slerp(b.rotation, to, k); }

        // Two bones to a point, the elbow hanging down and out. In the shared skeleton an arm at rest lies along x and is not rotated.
        static void Reach(Transform[] b, int o, float s, Vector3 hand, Quaternion q, float k)
        {
            Transform a = b[o + Rig.Arm], f = b[o + Rig.Fore], h = b[o + Rig.Hand]; Vector3 sh = a.position, d = hand - q * new Vector3(0, .015f, .075f) - sh; float la = Vector3.Distance(a.position, f.position), lb = Vector3.Distance(f.position, h.position), D = Mathf.Clamp(d.magnitude, .15f, (la + lb) * .985f); d.Normalize();
            var pole = Vector3.ProjectOnPlane(q * new Vector3(s * .6f, -1, -.1f), d).normalized; float x = (la * la - lb * lb + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, la * la - x * x)); var el = sh + d * x + pole * y; var wrist = sh + d * D;
            Turn(a, Along(el - sh, pole, s), k); Turn(f, Along(wrist - el, pole, s), k);
            Turn(h, Along(q * new Vector3(-s * .25f, .35f, .9f), q * new Vector3(s, .25f, 0), s), k);
        }
        // An arm bone that points this way, its back turned away from the inside of the elbow.
        static Quaternion Along(Vector3 dir, Vector3 back, float s) { var X = dir.normalized * s; var Y = Vector3.ProjectOnPlane(back, X).normalized; return Quaternion.LookRotation(Vector3.Cross(X, Y), Y); }

        // The weapon lies out of sight until it is needed.
        void Gun(bool on)
        {
            if (on == gunSeen && on) return; gunSeen = on; if (!hero) return; foreach (var g in hero.hands) { if (g == null || !g.model) continue; g.model.GetComponentsInChildren(true, gun); foreach (var r in gun) r.forceRenderingOff = !on; var l = g.model.GetComponentInChildren<WeaponLight>(true); if (l) l.On = !hero.Riding; }
        }
    }
}

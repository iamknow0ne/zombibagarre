using UnityEngine;

// The two cameras with a car in the picture. Works on the finished shots, so nothing changes on foot.
// From above: higher, and looking ahead by as much as the speed asks for. Over the shoulder: behind the car, never inside a house.
namespace ZB.Play
{
    public static partial class Cams
    {
        static float ride, rideSpeed, chaseBack = 5.8f, chaseLens, idleLook, rise, bend; static Vector3 ahead, aheadSpeed, chaseAt, chaseSpeed;

        // Called from Place, just after the shots of the walking hero have been made.
        static void Ride(Hero h, float real)
        {
            bool on = h.Riding; ride = Mathf.SmoothDamp(ride, on ? 1 : 0, ref rideSpeed, .22f, 9, Mathf.Max(real, 1e-4f)); if (ride < .002f && !on) { ride = 0; ahead = aheadSpeed = Vector3.zero; chaseAt = h.Pos; chaseSpeed = Vector3.zero; chaseLens = 0; return; }
            float k = Mathf.Clamp01(ride), dt = Mathf.Max(real, 1e-4f); var c = h.car; var v = c ? Geo.Flat(c.velocity) : Vector3.zero; float fast = v.magnitude;

            // above
            var a = shots[0]; var fwd = Geo.FromYaw(topYaw); var right = new Vector3(fwd.z, 0, -fwd.x); var want = v * .62f; want = fwd * Mathf.Clamp(Vector3.Dot(want, fwd), -4.6f, 2.6f) + right * Mathf.Clamp(Vector3.Dot(want, right), -7.5f, 7.5f);
            ahead = Vector3.SmoothDamp(ahead, c ? want : Vector3.zero, ref aheadSpeed, .42f, 60, dt); a.focus = Vector3.Lerp(a.focus, follow + ahead + Vector3.up * .9f, k); rise = Mathf.Lerp(rise, 3.2f + fast * .36f, Geo.Ease(1.6f, real)); a.back = Mathf.Lerp(a.back, Mathf.Max(a.back, 14.5f) + rise, k); shots[0] = a;

            // behind: the picture turns back to the road when the player has not looked round for a while
            if (!on && k < .98f && !c) { var w = shots[1]; shots[1] = w; chaseLens = Mathf.Lerp(chaseLens, 0, Geo.Ease(6, real)); } var s = shots[1];
            if (c)
            {
                bool looks = Controls.look.sqrMagnitude > .0004f || h.Shooting || Run.aiming; idleLook = looks ? 0 : idleLook + real; float into = Mathf.Clamp(c.turning * Mathf.Rad2Deg * .26f, -26, 26) * Mathf.Clamp01(Mathf.Abs(c.speed) / 3); if (c.speed < 0) into = 0; bend = Mathf.Lerp(bend, into, Geo.Ease(4, real));      // looks into the turn
                float heading = bend + Geo.Yaw(c.speed > 3 && fast > 1 ? Vector3.Slerp(c.Heading, v / fast, .35f) : c.Heading);
                float pull = idleLook > .55f ? Mathf.Clamp01((idleLook - .55f) * 1.6f) * Mathf.Clamp01(.25f + fast / 7) : 0; if (Run.view == View.Shoulder) { yaw = Mathf.LerpAngle(yaw, heading, Geo.Ease((3.4f + Mathf.Abs(bend) * .07f) * pull, real)); pitch = Mathf.Lerp(pitch, 11, Geo.Ease(2 * pull, real)); }
                chaseAt = Vector3.SmoothDamp(chaseAt, c.Pos, ref chaseSpeed, .05f, 200, dt); chaseLens = Mathf.Lerp(chaseLens, fast, Geo.Ease(2.2f, real));
            }
            else chaseAt = Vector3.SmoothDamp(chaseAt, h.Pos, ref chaseSpeed, .15f, 60, dt);
            float tall = c ? c.info.size[2] : 1.6f, longer = c ? c.info.size[0] : 4.5f; float tip = Mathf.Max(pitch, -14); var turn = Quaternion.Euler(tip, yaw, 0); var from = chaseAt + Vector3.up * (tall + .42f); if (Physics.CheckSphere(from, .2f, Layer.Solid, QueryTriggerInteraction.Ignore)) from = chaseAt + Vector3.up * tall * .8f; float far = longer * 1.12f + .5f + Mathf.Min(1.5f, chaseLens * .08f); if (Run.aiming) far *= .74f;
            float free = Reach(from, turn * Vector3.back, far, .24f); for (int i = 0; i < 2; i++) free = Mathf.Min(free, Mathf.Lerp(far, Reach(from, turn * Quaternion.Euler(0, i == 0 ? 17 : -17, 0) * Vector3.back, far, .15f), .5f)); free = Mathf.Min(Mathf.Max(free, 1.1f), Mathf.Max(.8f, Reach(from, turn * Vector3.back, far, .24f)));
            chaseBack = free < chaseBack ? Mathf.Lerp(chaseBack, free, Geo.Ease(16, real)) : Mathf.MoveTowards(chaseBack, free, real * 4.5f); float close = 1 - Mathf.Clamp01((chaseBack - 1.5f) / 3); from.y += close * .55f;
            s.focus = Vector3.Lerp(s.focus, from, k); s.yaw = yaw + recoil.x; s.pitch = Mathf.Lerp(s.pitch, tip - recoil.y, k); s.side = Mathf.Lerp(s.side, 0, k); s.back = Mathf.Lerp(s.back, chaseBack, k); s.lens = Mathf.Lerp(s.lens, (Run.aiming ? 50 : 60) + Mathf.Min(12, chaseLens * .7f), k); shots[1] = s;
        }
    }
}

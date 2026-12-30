using UnityEngine;

// The hero off the ground: the hook that pulls up to a roof, edges, gaps, long falls, and a house that goes down with someone on it.
// Everything here waits for Rooftops.on. HeroMove calls Heights, Reel, Aloft and Air; nothing else of the hero knows about roofs.
namespace ZB.Play
{
    public sealed partial class Hero
    {
        const float LineSpeed = 75, PullSpeed = 14.5f, HopTime = .30f, SafeDrop = 4.2f;
        public Anchor hookAt; public bool hookReady { get; private set; }                                // what the interface marks
        public bool Hooking => move == Move.Hook; public bool OnRoof { get; private set; }
        public bool Reeling => move == Move.Hook && hookPart == 1; public float Reeled => hookGone / Mathf.Max(1, Vector3.Distance(hookFrom, hookBrink)); public bool Sliding { get; private set; }      // for the sound
        float hookT, hookWait, hookGone, seekIn, airTop, sinkFrom; int hookPart; Vector3 hookFrom, hookBrink, hopFrom; House under, sinking; RaycastHit footing; HookLine rope; Tell hookMark; static readonly object hookKey = new object();

        // ---------- each frame, before the feet ----------
        void Heights(float dt)
        {
            if (!Rooftops.on) return; hookWait -= dt; unseated -= dt; rope ??= new HookLine(); under = null; OnRoof = Sliding = false;
            if (Physics.Raycast(Pos + Vector3.up * .5f, Vector3.down, out footing, 1.6f, Layer.Solid, QueryTriggerInteraction.Ignore)) { under = footing.collider.GetComponent<House>(); OnRoof = under || Rooftops.Above(Pos) > 1.9f; }
            if (move == Move.Hook) { Mark(false, false); if (Controls.Down(Do.Hook) && hookPart == 1) LetGo(true); return; }
            if (sinking || under && under.Fallen) Sink(dt);
            if ((seekIn -= dt) <= 0) { seekIn = .09f; hookReady = Launcher.Owned && move == Move.Free && hookWait <= 0 && !sinking && (Run.view == View.Top ? Rooftops.Find(Pos, HookWay(), out hookAt) : Rooftops.Find(Pos, Cams.Sight(), out hookAt)); }
            if (hookReady && !hookAt.Good || hookNone) hookReady = false; Mark(hookReady, !hookReady && Launcher.Owned && move == Move.Free && hookWait <= 0 && !sinking && Rooftops.No); Snatching(dt);
            // On a pad every button is taken: the one that opens and takes also throws the hook when there is nothing to open.
            bool ask = Controls.Down(Do.Hook) || Run.device == "gamepad" && string.IsNullOrEmpty(Run.hint) && Controls.Down(Do.Interact); if (!ask || !Launcher.Owned || move != Move.Free || staggerFor > 0) return;
            if (hookReady && Rooftops.Clear(Pos, hookAt)) ThrowHook(); else if (hookWait <= 0 && !Snatch()) { hookWait = .25f; Ev.Ui("deny"); }
        }
        // From above the stick that walks says where to, else the one that aims.
        Vector3 HookWay() { var wish = Cams.Flatten(Controls.move); return wish.sqrMagnitude > .1f ? wish.normalized : flatAim.sqrMagnitude > .1f ? flatAim : facing; }
        // Gold where one would land; red on an edge that is out of reach or behind something. The answer is there before the question.
        void Mark(bool yes, bool no)
        {
            if (hookMark != null && (!hookMark.live || !hookMark.box)) hookMark = null; if (!yes && !no) { if (hookMark != null) hookMark.live = false; hookMark = null; return; }
            hookMark ??= Tells.Mark(hookKey, .55f, Color.white); hookMark.time = Mathf.Min(hookMark.time, 1); hookMark.colour = yes ? new Color(1.5f, 1.25f, .7f) : new Color(1.3f, .14f, .08f); hookMark.radius = yes ? .55f : .34f; hookMark.at = yes ? hookAt.land : Rooftops.refused.land;
        }
        // For stills and trials: throws it that way, if there is something to bite.
        public string Hook(Vector3 dir) { if (!Rooftops.Find(Pos, dir, out hookAt)) return "nothing to bite"; ThrowHook(); return "rise " + (hookAt.land.y - Pos.y).ToString("0.0") + ", line " + hookAt.length.ToString("0.0") + " m to " + hookAt.on.name; }

        // ---------- the line ----------
        void ThrowHook()
        {
            CancelSwing(); StopPreview(); throwing = false; foreach (var g in hands) if (g != null) StopReload(g); move = Move.Hook; hookPart = 0; hookT = 0; velocity = Vector3.zero; facing = hookAt.dir; hookReady = false;
            hookFrom = Pos; hookBrink = Rooftops.Brink(hookAt); rope.Out(this, hookAt.at); Ev.Cue("hook_launch", Chest, 1); Ev.Cue("hook_line", Chest, .8f); rumble.Play(.2f, .5f, 90); GameDev.Began("hook");
        }
        void Reel(float dt)
        {
            hookT += dt; facing = Vector3.Slerp(facing, hookAt.dir, Geo.Ease(18, dt)); if (!hookAt.Good) { LetGo(false); return; }
            if (hookPart == 0)
            {
                float u = hookT * LineSpeed / Mathf.Max(1, hookAt.length); rope.Fly(Mathf.Clamp01(u)); if (!feet.isGrounded) { fall -= 22 * dt; feet.Move(Vector3.up * fall * dt); hookFrom = Pos; } if (u < 1) return;
                hookPart = 1; hookT = 0; hookGone = 0; hookFrom = Pos; feet.enabled = false; rope.Bite(); Ev.Cue(hookAt.house ? "hook_bite_stone" : "hook_bite_metal", hookAt.at, 1); Ev.Impact(hookAt.at, -hookAt.dir, hookAt.dir, Surf.Metal, Dmg.Blunt); rumble.Play(.5f, .3f, 120); return;
            }
            if (hookPart == 1)
            {
                float far = Vector3.Distance(hookFrom, hookBrink), v = PullSpeed * Mathf.Clamp01(.25f + hookT / .14f); var dir = (hookBrink - hookFrom) / Mathf.Max(.01f, far); float step = Mathf.Min(v * dt, far - hookGone);
                if (step > 0 && Physics.CapsuleCast(Pos + Vector3.up * .55f, Pos + Vector3.up * 1.5f, .22f, dir, out var h, step + .02f, Layer.Solid, QueryTriggerInteraction.Ignore) && h.collider != hookAt.on) { Rooftops.stoppedBy = h.collider.name + " at " + h.point.ToString("0.0") + " after " + hookGone.ToString("0.0") + " m"; LetGo(false); return; }      // something came into the way
                hookGone += step; velocity = dir * v; transform.position = hookFrom + dir * hookGone; rope.Pull(); if (hookGone < far - .01f) return;
                hookPart = 2; hookT = 0; hopFrom = Pos; rope.In(); Ev.Cue("hook_release", Chest, .9f); return;
            }
            float k = Mathf.Clamp01(hookT / HopTime); var p = Vector3.Lerp(hopFrom, hookAt.land, k); p.y += .42f * Mathf.Sin(Mathf.PI * k); velocity = Geo.Flat(hookAt.land - hopFrom) / HopTime; transform.position = p; if (k < 1) return;
            transform.position = hookAt.land + Vector3.up * .04f; feet.enabled = true; move = Move.Free; fall = -3; airTop = Pos.y; velocity = Controls.move.sqrMagnitude > .04f ? Cams.Flatten(Controls.move) * stats.speed * .7f : Vector3.zero; hookWait = .5f; Physics.SyncTransforms();
            body.Land(1); Ev.Cue("land_tiles", Pos, .9f); Cams.Landed(.7f); Ev.Step(Town.I.SurfaceAt(Pos), Pos, 1); rumble.Play(.5f, .2f, 90); GameDev.Ended("hook");
        }
        // Let go, by choice or because the anchor is no more: the way already gone carries on for a moment.
        void LetGo(bool chosen)
        {
            var v = hookPart == 1 ? velocity : Vector3.zero; rope.In(); Ev.Cue("hook_release", Chest, .9f); move = Move.Free; feet.enabled = true; Physics.SyncTransforms(); airTop = Pos.y; fall = Mathf.Clamp(v.y * .45f, -3, 6); velocity = Vector3.ClampMagnitude(Geo.Flat(v), 8); hookWait = chosen ? .35f : .6f; GameDev.Ended("hook"); if (!chosen) Cams.Bump(Pos, 3, .3f);
        }

        // ---------- edges ----------
        // Walking stops at the edge of a roof; running and dodging go over it: across to the next one if it is near enough, else down.
        Vector3 Brinked(Vector3 v)
        {
            if (!OnRoof || Sprinting || unseated > 0 || v.sqrMagnitude < .05f || !feet.isGrounded && footing.distance > 1.1f || Held(v)) return v;
            foreach (float a in slips) { var w = Quaternion.Euler(0, a, 0) * v * Mathf.Cos(a * Mathf.Deg2Rad); if (Held(w)) return w; } return Vector3.zero;
        }
        static readonly float[] slips = { 35, -35, 65, -65, 85, -85 };
        bool Held(Vector3 v) { return Physics.Raycast(Pos + v.normalized * (move == Move.Dodge ? .42f + v.magnitude * .035f : .42f) + Vector3.up * .9f, Vector3.down, 2.3f, Layer.Solid, QueryTriggerInteraction.Ignore); }
        // Over a gap, or up something within reach of the hands. True when the feet have been taken over.
        bool Aloft(Vector3 dir, bool dodging)
        {
            if (!Rooftops.on || !OnRoof || !feet.isGrounded) return false;
            if (Rooftops.Across(Pos, dir, dodging ? 4.4f : 3.8f, out var land)) { StartVault(Pos + Vector3.up * (.9f + Mathf.Max(0, land.y - Pos.y)), land); moveLength = Mathf.Clamp(Geo.FlatDistance(Pos, land) / 6.6f, .4f, .72f); return true; }
            if (Rooftops.Climb(Pos, dir, 2.1f, out land)) { StartVault(new Vector3(Pos.x, land.y + .35f, Pos.z), land); moveLength = Mathf.Clamp((land.y - Pos.y) * .32f, .38f, .7f); return true; }
            if (!dodging && Rail(dir, out land)) { StartVault(new Vector3(Pos.x, Pos.y + 1.45f, Pos.z), land); moveLength = .5f; return true; }
            return false;
        }
        // A railing or a parapet with nothing behind it: whoever runs at it goes over, and down. Nobody stays shut in on a tower.
        bool Rail(Vector3 dir, out Vector3 land)
        {
            land = Pos + dir * 1.5f; if (!Physics.SphereCast(Pos + Vector3.up * .6f, .15f, dir, out var w, .75f, Layer.Solid, QueryTriggerInteraction.Ignore) || Mathf.Abs(w.normal.y) > .5f) return false;
            if (Physics.SphereCast(Pos + Vector3.up * 1.75f, .22f, dir, out _, 1.6f, Layer.Solid, QueryTriggerInteraction.Ignore)) return false; land = Pos + dir * (w.distance + 1.05f);
            return !Physics.Raycast(land + Vector3.up * 1.2f, Vector3.down, 2.4f, Layer.Solid, QueryTriggerInteraction.Ignore) && !Physics.CheckCapsule(land + Vector3.up * .4f, land + Vector3.up * 1.4f, .28f, Layer.Solid, QueryTriggerInteraction.Ignore);
        }

        // ---------- falling ----------
        void Air()
        {
            if (!Rooftops.on) return; if (!feet.isGrounded) { airTop = Mathf.Max(airTop, Pos.y); return; }
            float drop = airTop - Pos.y; airTop = Pos.y; if (drop < 1.6f) return; body.Land(Mathf.Clamp01(drop / 5)); if (OnRoof) Ev.Cue("land_tiles", Pos, 1); Cams.Landed(Mathf.Clamp(drop * .22f, .4f, 1.6f)); Ev.Step(Town.I.SurfaceAt(Pos), Pos, 1); rumble.Play(.7f, .3f, 130); if (drop < SafeDrop) return;
            bool rolls = Controls.Take(Do.Dodge, .35f); float hurt = (drop - SafeDrop) * (rolls ? Difficulty.Now.roll : Difficulty.Now.fall); if (rolls) StartDodge(); else { staggerFor = .35f; velocity *= .3f; }
            Seep(hurt / Mathf.Max(.1f, Difficulty.Now.damage), Dmg.Blunt);
        }
        // Too steep to stand on: slates in the rain.
        // Slowly up, freely along and down, and as soon as one stands still the feet slip, as far as the gutter.
        Vector3 Slates(Vector3 v)
        {
            if (!OnRoof || footing.normal.y > Rooftops.Slippery || footing.normal.y < .3f || !feet.isGrounded) return v; var down = Geo.Flat(footing.normal).normalized; float up = -Vector3.Dot(v, down); if (up > 0) v += down * up * .45f;
            if (Controls.move.sqrMagnitude < .04f) { var slip = down * 1.5f; if (Held(slip)) { v = Vector3.MoveTowards(v, slip, .5f); Sliding = true; } } return v;
        }
        // A push that nobody can stand against: over the edge with him.
        public void Shaken(float seconds) { if (!Alive || Untouchable) return; staggerFor = Mathf.Max(staggerFor, seconds); Cams.Bump(Pos, 4, .45f); }
        float unseated; public void Unseat(Vector3 push) { if (!Alive || move == Move.Hook) return; CancelSwing(); if (move == Move.Dodge) move = Move.Free; unseated = .8f; velocity = Geo.Flat(push); fall = 4.5f; staggerFor = Mathf.Max(staggerFor, .45f); airTop = Pos.y; }

        // The house gives way under the feet: down with it, slower than a fall, and off it if one is quick.
        void Sink(float dt)
        {
            if (!sinking) { if (move != Move.Free && move != Move.Dodge) return; sinking = under; sinkFrom = Pos.y; Cams.Bump(Pos, 9, .8f); rumble.Play(.9f, .6f, 500); }
            var b = sinking.Bounds; if (Pos.x < b.min.x || Pos.x > b.max.x || Pos.z < b.min.z || Pos.z > b.max.z || under && under != sinking) { sinking = null; airTop = Pos.y; return; }
            float to = Mathf.Lerp(sinkFrom, sinking.floor + 1, sinking.Sunk); feet.enabled = false; transform.position = new Vector3(Pos.x, Mathf.Min(Pos.y, to), Pos.z) + velocity * dt * .55f; feet.enabled = true; if (Rng.Chance(.2f)) Cams.Bump(Pos, 5, .25f);
            if (sinking.Sunk < 1) return; sinking = null; airTop = Pos.y; fall = -3; staggerFor = .8f; Seep(Difficulty.Now.house / Mathf.Max(.1f, Difficulty.Now.damage), Dmg.Blunt); Cams.Landed(1.5f);
        }
    }
}

using UnityEngine;

// Feet: running, sprinting, stopping, dodging, going over low walls. The stick is obeyed in the frame it moves.
namespace ZB.Play
{
    public sealed partial class Hero
    {
        // Metres and seconds. GameDev measures what these really give.
        const float speedUp = 40, slowDown = 52, turnBoost = 1.7f, kickOff = .3f;
        const float dodgeTime = .36f, dodgeSafe = .3f, dodgeFrom = 16.5f, dodgeTo = 6, dodgeFireAt = .6f, diveTime = .52f;
        enum Move { Free, Dodge, Vault, Finish, Hook }
        Move move; float moveT, moveLength, fall, stride, busy; Vector3 dodgeDir, vaultFrom, vaultTo; float vaultTop; bool slipped, dive, leftFoot; public bool Sprinting { get; private set; }

        public bool Dodging => move == Move.Dodge;
        public bool Untouchable => move == Move.Dodge && moveT < (dive ? diveTime * .8f : dodgeSafe) || move == Move.Vault || move == Move.Finish || safeFor > 0;
        float safeFor;
        bool CanDodge => dodgeWait <= 0 && (move == Move.Free || move == Move.Dodge && moveT > moveLength * .85f) && !Committed;
        bool HoldsBlade => hands[0] != null && hands[0].def.melee;
        float DodgeWait => stats.dodgeWait * (HoldsBlade ? .5f : 1);

        void SetUpFeet()
        {
            // The walking map is made for 1.80 m. Whoever is taller stopped at doors the map calls open: the engine lifts him by a step before it moves him.
            feet = gameObject.AddComponent<CharacterController>(); Shape(feet, body.height, body.radius); feet.slopeLimit = Rooftops.on ? 54 : 48; feet.skinWidth = .03f; feet.minMoveDistance = 0;
            gameObject.layer = Layer.Actor;
        }

        void Feet(float dt)
        {
            safeFor -= dt; Heights(dt);
            switch (move)
            {
                case Move.Dodge: Dodge(dt); break;
                case Move.Vault: Vault(dt); return;
                case Move.Finish: Finishing(dt); return;
                case Move.Hook: Reel(dt); return;                // Hook/HeroHook.cs
                default: Walk(dt); break;
            }
            if (move == Move.Vault) return;                 // the wall was there: the vault has the feet now
            Go(dt); Elbow(); Footsteps(dt); Shut(dt);
        }

        // ---------- running ----------
        float TopSpeed(Vector3 wish)
        {
            bool shooting = sinceShot < .35f || Run.view == View.Shoulder && aimAmount > .4f; float s = stats.speed;
            Sprinting = Controls.Held(Do.Sprint) && wish.sqrMagnitude > .3f && !sighted && sinceShot > .25f && swing == null && !throwing && staggerFor <= 0 && (Run.view == View.Top || Vector3.Dot(wish, Cams.Forward) > .25f * wish.magnitude);
            if (Sprinting) s *= 1.36f;
            if (HoldsBlade) s *= 1.1f;
            if (sighted) s *= Run.view == View.Top ? .72f : .52f; else if (shooting) s *= .84f;
            if (Run.view == View.Shoulder && Vector3.Dot(wish, Cams.Forward) < -.2f && (sighted || shooting)) s *= .85f;
            if (swing != null) s *= .38f; if (throwing) s *= .7f; if (mired > 0) s *= .55f; if (staggerFor > 0) s *= .25f; return s;
        }

        void Walk(float dt)
        {
            var wish = Cams.Flatten(Controls.move); var want = wish * TopSpeed(wish);
            float speed = velocity.magnitude, asked = want.magnitude;
            // From rest the first frame already moves at a third of full speed: the body answers before the eye can doubt it.
            if (asked > .5f && speed < asked * kickOff) velocity = want * kickOff;
            float rate = asked < .1f ? slowDown : Vector3.Dot(velocity, want) < 0 ? speedUp * turnBoost : speed > asked + .3f ? slowDown * .6f : speedUp;
            velocity = Vector3.MoveTowards(velocity, want, rate * dt);
            Face(wish, dt); if (OnRoof) velocity = Brinked(Slates(velocity)); if (Sprinting && (speed > 4 || OnRoof) && Aloft(wish.normalized, false)) return;
            if (Sprinting && speed > 4.5f && Nav.Over(Pos, wish.normalized, .75f, 1.25f, out var top, out var land)) StartVault(top, land);
        }

        // Turn toward the aim when there is one, else toward the way we go.
        void Face(Vector3 wish, float dt)
        {
            if (swing != null && swing.t < swing.cutEnd) return;
            bool aimed = Run.view == View.Top ? Controls.usesPointer && !Sprinting || Controls.stick.sqrMagnitude > .09f || sinceShot < .8f || sighted || throwing : sighted || sinceShot < 1.1f || throwing;
            var to = aimed ? flatAim : wish; if (to.sqrMagnitude < .02f) return;
            float rate = aimed ? 26 : 16; facing = Vector3.Slerp(facing, to.normalized, Geo.Ease(rate, dt)); facing.y = 0; facing.Normalize();
        }

        public const float StepUp = .38f;
        public static void Shape(CharacterController c, float height, float radius) { float tall = Mathf.Min(height, 1.8f); c.height = tall; c.radius = radius; c.center = Vector3.up * (tall / 2 + .03f); c.stepOffset = StepUp; c.skinWidth = .03f; c.minMoveDistance = 0; }
        // Under a door head or a low beam only as much of a step as fits, or the engine lifts him against it.
        static float beam;                                                          // how high the lowest thing just ahead hangs over the feet
        public static float StepFor(Vector3 pos, Vector3 way) { beam = 99; way = Geo.Flat(way); if (way.sqrMagnitude > .01f) way.Normalize(); for (int i = 0; i < 3; i++) if (Physics.Raycast(pos + way * (i * .35f) + Vector3.up * 1.2f, Vector3.up, out var over, 1.25f, Layer.Solid, QueryTriggerInteraction.Ignore)) beam = Mathf.Min(beam, 1.2f + over.distance); return Mathf.Clamp(beam - 1.86f, .12f, StepUp); }
        void Go(float dt)
        {
            if (dt <= 0) return; feet.stepOffset = StepFor(Pos, velocity); body.Stoop(Mathf.Clamp(body.height + .10f - beam, 0, .26f)); fall = feet.isGrounded && fall <= 0 ? OnRoof ? -6 : -3 : fall - 22 * dt;
            var before = Pos; feet.Move((velocity + Vector3.up * fall) * dt);
            if (move == Move.Free) { var real = Geo.Flat(Pos - before) / dt; if (real.magnitude < velocity.magnitude * .6f) velocity = Vector3.Lerp(velocity, real, .5f); }
            var b = Town.I.bounds; var p = Pos; float x = Mathf.Clamp(p.x, b.min.x + .6f, b.max.x - .6f), z = Mathf.Clamp(p.z, b.min.z + .6f, b.max.z - .6f); if (x != p.x || z != p.z) feet.Move(new Vector3(x - p.x, 0, z - p.z));   // the edge of the world
            if (Pos.y < b.min.y - 6) Rescue(); Air();
        }
        // Fell out of the world: that is our fault, not the player's.
        void Rescue() { if (!Nav.Sample(new Vector3(Pos.x, Town.I.start.y, Pos.z), out var p, 40)) p = Town.I.start; Place(p); GameDev.Problem("hero fell out of the town"); }
        public void Place(Vector3 p) { feet.enabled = false; transform.position = p + Vector3.up * .05f; feet.enabled = true; fall = 0; velocity = Vector3.zero; airTop = p.y; sinking = null; if (move == Move.Hook) { move = Move.Free; rope?.In(); } Physics.SyncTransforms(); }

        // Pushing through a crowd costs speed; the big ones do not move at all.
        void Elbow()
        {
            var push = Vector3.zero;
            foreach (var f in Horde.alive)
            {
                if (!f.Alive || f.crawl || f.mind == Foe.Mind.Leap) continue; var d = Geo.Flat(Pos - f.Pos); float gap = f.kind.radius + body.radius, m = d.magnitude;
                if (m >= gap || m < .001f || Mathf.Abs(f.Pos.y - Pos.y) > 1.3f) continue;
                push += d / m * ((gap - m) * (f.kind.mass > 2 ? .85f : move == Move.Dodge ? 0 : .35f));
            }
            if (push.sqrMagnitude > 1e-6f) feet.Move(Vector3.ClampMagnitude(push, .25f));
        }

        // ---------- dodge ----------
        void StartDodge()
        {
            var wish = Cams.Flatten(Controls.move); dodgeDir = wish.sqrMagnitude > .04f ? wish.normalized : Run.view == View.Shoulder && sighted ? -flatAim : facing;
            if (Aloft(dodgeDir, true)) { dodgeWait = DodgeWait * .5f; return; }
            if (Nav.Over(Pos, dodgeDir, 1.15f, 1.25f, out var top, out var land)) { dodgeWait = DodgeWait * .5f; StartVault(top, land); return; }
            CancelSwing(); StopPreview(); staggerFor = 0; dive = !HoldsBlade && Focus.PayDive();
            move = Move.Dodge; moveT = 0; moveLength = dive ? diveTime : dodgeTime; dodgeWait = DodgeWait; slipped = false; ambushFor = 3; armour = Mathf.Max(armour, stats.dodgeShield); traits.Dodged(); mired = 0;
            if (!dive) facing = Vector3.Dot(dodgeDir, facing) > -.3f ? dodgeDir : facing;
            Play("dodge", moveLength + .08f); Ev.Step(Town.I.SurfaceAt(Pos), Pos, .9f); rumble.Play(.1f, .45f, 90); Cams.Dodged(dodgeDir); GameDev.Began("dodge");
        }
        void Dodge(float dt)
        {
            moveT += dt; float u = Mathf.Clamp01(moveT / moveLength); velocity = dodgeDir * Mathf.Lerp(dodgeFrom, dodgeTo, u * u * (3 - 2 * u)) * (dive ? .82f : 1);
            if (OnRoof) velocity = Brinked(velocity);                       // a dodge in a fight never goes over an edge
            if (dive) facing = Vector3.Slerp(facing, flatAim, Geo.Ease(20, dt));
            if (moveT < moveLength) return;
            // Roll straight into a run, or stop dead when nothing is held.
            move = Move.Free; var wish = Cams.Flatten(Controls.move); velocity = wish.sqrMagnitude > .04f ? wish * Mathf.Min(dodgeTo, stats.speed) : dodgeDir * 1.5f; if (OnRoof) velocity = Brinked(velocity); GameDev.Ended("dodge");
        }

        // ---------- over a low wall ----------
        void StartVault(Vector3 top, Vector3 land)
        {
            CancelSwing(); move = Move.Vault; moveT = 0; vaultFrom = Pos; vaultTo = land; vaultTop = top.y - Pos.y; moveLength = Mathf.Clamp(Geo.FlatDistance(Pos, land) / 5.5f, .36f, .6f); facing = Geo.FlatDir(Pos, land, facing); velocity = facing * 4;
            feet.enabled = false; Play("vault", moveLength); Ev.Step(Town.I.SurfaceAt(Pos), Pos, .7f);
        }
        void Vault(float dt)
        {
            moveT += dt; float u = Mathf.Clamp01(moveT / moveLength); var p = Vector3.Lerp(vaultFrom, vaultTo, u); float lift = vaultTop * .75f + .1f; p.y += lift * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.05f)); transform.position = p;
            if (u < 1) return; feet.enabled = true; move = Move.Free; velocity = facing * (Controls.move.sqrMagnitude > .04f ? stats.speed : 1); fall = -3; Cams.Landed(.4f); Ev.Step(Town.I.SurfaceAt(Pos), Pos, .8f);
        }

        // ---------- sound of feet ----------
        void Footsteps(float dt)
        {
            float v = Geo.Flat(velocity).magnitude; if (v < .6f || !feet.isGrounded || move != Move.Free) return;
            stride += v * dt; if (stride < Mathf.Lerp(.7f, 1.75f, v / 7.5f)) return;
            stride = 0; leftFoot = !leftFoot; var side = Vector3.Cross(Vector3.up, facing) * (leftFoot ? -.12f : .12f); Ev.Step(Town.I.SurfaceAt(Pos), Pos + side, Mathf.Clamp01(.2f + v / 9));
        }
    }
}

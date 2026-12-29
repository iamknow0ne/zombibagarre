using UnityEngine;

// The launcher: where one gets it, what waits on the roofs for those who have it, and its second use, pulling the infected off their feet.
namespace ZB.Play
{
    public static class Launcher
    {
        public static bool lent;                                                     // trials and stills: as if he had it
        public static bool Owned => Rooftops.on && (lent || Progress.CountOf("launcher") > 0);
        // Nothing waits up there for someone who cannot go: the bot stays in the street.
        public static bool Roofs => Owned && !Bot.on;

        public static void Give()
        {
            if (!Rooftops.on || Progress.CountOf("launcher") > 0) return; Progress.AddCount("launcher", 1); Ev.Ui("level"); Teach();
        }
        public static void Teach()
        {
            string key = Controls.Prompt(Run.device == "gamepad" ? Do.Interact : Do.Hook); bool touch = Run.device == "touch";
            Ev.Note("hook.found", touch ? "Turn to a roof. When the gold mark shows, tap the hook. Tap again to let go.||Tournez-vous vers un toit. Quand la marque dorée paraît, touchez le grappin. Touchez encore pour lâcher." : "Turn to a roof. When the gold mark shows, " + key + " takes you up. Again to let go.||Tournez-vous vers un toit. Quand la marque dorée paraît, " + key + " vous y hisse. Encore pour lâcher.");
        }
        // A roof one can reach from around here: gentle enough to stand on, high enough to be one, with room around it.
        public static bool Spot(Vector3 around, out Vector3 at)
        {
            at = around; if (!Nav.Sample(around, out var street, 3)) return false; float turn = Rng.Range(0f, 360f), best = 0; for (int i = 0; i < 12; i++)
            {
                if (!Rooftops.Find(street, Geo.FromYaw(turn + i * 30), out var a) || a.far) continue; var p = a.land; float up = Rooftops.Above(p); if (up < 2.5f || up > 15) continue;
                // further in, as far as the tiles allow
                for (float t = .6f; t < 4; t += .6f) { if (!Rooftops.Top(a.land + a.dir * t, a.land.y + 3, out var h, 5) || !Rooftops.Standable(h) || h.normal.y < Rooftops.Slippery) break; p = h.point; }
                if (!Rooftops.Top(p, p.y + 1, out var flat, 2) || flat.normal.y < Rooftops.Slippery) continue; float s = Mathf.Min(up, 9) + Rng.Range(0f, 4f); if (s > best) { best = s; at = flat.point; }
            }
            return best > 0;
        }
    }

    public sealed partial class Hero
    {
        // Nothing to bite, but somebody in the way: the claw takes him, and he comes along. Plates fly off, the heavy do not move.
        Foe caught; float caughtT; public bool hookNone { get; set; }                 // hookNone: trials, as if no roof were near
        bool Snatch()
        {
            var way = Run.view == View.Top ? HookWay() : Geo.Flat(Cams.Sight().direction).normalized; Foe best = null; float least = 9; foreach (var f in Horde.alive)
            {
                if (!f.Alive || f.High || f.kind.boss || f.mind == Foe.Mind.Rise || f.mind == Foe.Mind.Climb) continue; float d = Geo.FlatDistance(f.Pos, Pos); if (d < 2.6f || d > 13 || Mathf.Abs(f.Pos.y - Pos.y) > 6) continue;
                float off = Vector3.Angle(way, Geo.FlatDir(Pos, f.Pos, way)); if (off > 9 || off + d * .3f > least || !Geo.Clear(Chest, f.Chest)) continue; least = off + d * .3f; best = f;
            }
            if (!best) return false; caught = best; caughtT = 0; facing = Geo.FlatDir(Pos, best.Pos, facing); hookWait = 2.2f; rope.Out(this, best.Chest); Ev.Cue("hook_launch", Chest, 1); rumble.Play(.2f, .5f, 90); body.Act("interact"); return true;
        }
        void Snatching(float dt)
        {
            if (caught == null) return; if (!caught || !caught.Alive || !Alive || move == Move.Hook) { caught = null; if (move != Move.Hook) rope.In(); return; }
            caughtT += dt; float d = Vector3.Distance(Chest, caught.Chest), u = caughtT * LineSpeed / Mathf.Max(1, d); rope.Aim(caught.Chest); if (u < 1) { rope.Fly(u); return; }
            rope.Bite(); Ev.Impact(caught.Chest, -facing, facing, Surf.Flesh, Dmg.Blunt); rumble.Play(.5f, .3f, 120); caught.Yank(this); rope.In(); caught = null;
        }
    }

    public partial class Foe
    {
        // On the line: light ones land in front of him, flat on their face. Armour comes off instead. A brute only turns his head.
        public void Yank(Hero h)
        {
            Wake(); var way = Geo.FlatDir(pos, h.Pos, face); Hurt(new Hit { amount = 12, force = 60, type = Dmg.Blunt, point = Chest, dir = way, normal = -way, limb = Limb.Chest, weapon = "" }); if (!Alive || kind.id == "brute" || kind.boss) return;
            if (Plated) { plates = 0; Ev.Broke(Chest, Surf.Metal, .5f); body.Act("plates"); Stagger(1.4f); return; }
            var land = h.Pos - way * 1.7f; if (!Nav.Sample(land, out land, 1.2f, kind.radius)) return; Drop(); vaulting = true; Jump(land, .5f, Mathf.Clamp(Geo.FlatDistance(pos, land) / 15, .15f, .7f)); dragged = true; body.Act("leap", 1);
        }
        bool dragged;
        void Dragged() { if (!dragged) return; dragged = false; KnockDown(); clock = 1.9f; }
    }
}

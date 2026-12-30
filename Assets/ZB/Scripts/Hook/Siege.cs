using System.Collections.Generic;
using UnityEngine;

// The hero is on a roof: where the horde can go up after him, shared by everyone. Found by feeling outwards from him for the places where the roofs end.
namespace ZB.Play
{
    public sealed class Ladder { public Vector3 foot, edge, land, way; public bool street; public int taken; public float height;
        // Three abreast, and each waits until the one before is a body's length up: nobody climbs through anybody.
        readonly float[] free = new float[3]; public bool Room(float speed, out float side) { int k = 0; for (int i = 1; i < 3; i++) if (free[i] < free[k]) k = i; side = (k - 1) * .85f; if (free[k] > Time.time) return false; free[k] = Time.time + 1.9f / Mathf.Max(.5f, speed); return true; }
    }      // way: out of the wall. street: one can walk to its foot

    public static class Siege
    {
        public static readonly List<Ladder> ladders = new List<Ladder>(32); static Vector3 around; static float due, goUntil; public static float held;      // held: how long he has been up there
        public static bool On => Rooftops.on && Hero.I && Hero.I.Alive && Hero.I.OnRoof;
        public static bool Go => held < goUntil;
        // In the first three waves the gentler levels let only a few up at a time; from the fourth on nobody counts. Whoever stays up for more than forty seconds gets two more: no roof is a place to sit.
        public static bool Full { get { if (Run.wave > 3 || Difficulty.Now.climbers > 50) return false; int n = 0; foreach (var f in Horde.alive) if (f.Alive && f.High) n++; return n >= Difficulty.Now.climbers + (held > 40 ? 2 : 0); } }
        public static bool Loose => Hero.I && (Hero.I.Hooking || !Hero.I.OnRoof);

        public static void Tick(float dt)
        {
            if (!Rooftops.on || !Hero.I) return; if (!Hero.I.OnRoof) { held = Mathf.Max(0, held - dt * 2); if (held <= 0) { ladders.Clear(); goUntil = 0; } return; }
            held += dt; int below = 0, able = 0; foreach (var f in Horde.alive) if (f.Alive && f.Able) { able++; if (f.AtFoot) below++; }
            if (below >= Mathf.Min(6, 1 + able / 2)) goUntil = held + 2.5f;             // enough of them at the walls: all at once, from every side
            if ((due -= dt) > 0 && Geo.FlatDistance(around, Hero.I.Pos) < 5) return; due = 2.5f; around = Hero.I.Pos; Find();
        }
        static void Find()
        {
            ladders.Clear(); var c = Hero.I.Pos;
            for (int i = 0; i < 20; i++)
            {
                var dir = Geo.FromYaw(i * 18); float y = c.y; Vector3 last = c; bool roof = true;
                for (float t = 1; t < 24; t += .8f)
                {
                    var p = c + dir * t; bool top = Rooftops.Top(p, y + 3.2f, out var h, 7.5f); if (top && Rooftops.Above(h.point) > 1.9f) { y = h.point.y; last = h.point; continue; }
                    roof = false; float a = t - .8f, b = t; for (int k = 0; k < 4; k++) { float m = (a + b) / 2; if (Rooftops.Top(c + dir * m, y + 3.2f, out h, 7.5f) && Rooftops.Above(h.point) > 1.9f) { a = m; last = h.point; } else b = m; }
                    Add(last, dir); break;
                }
                if (roof) continue;
            }
        }
        static void Add(Vector3 edge, Vector3 dir)
        {
            foreach (var l in ladders) if (Geo.FlatDistance(l.edge, edge) < 1.6f) return; if (!Rooftops.Top(edge - dir * .7f, edge.y + 2.6f, out var on, 6) || !Rooftops.Standable(on)) return;
            var below = edge + dir * .9f; float ground = Town.I.Height(below); below.y = ground; var way = dir; bool street = Nav.Sample(below, out var foot, 1.4f) && Mathf.Abs(foot.y - ground) < 1.5f && Nav.Reaches(foot);
            if (street && Physics.Raycast(foot + Vector3.up * 1.2f, -dir, out var wall, 3.2f, Layer.Solid, QueryTriggerInteraction.Ignore) && Mathf.Abs(wall.normal.y) < .4f) { way = Geo.Flat(wall.normal).normalized; var at = wall.point + way * .42f; at.y = foot.y; foot = at; }
            ladders.Add(new Ladder { foot = street ? foot : new Vector3(edge.x, edge.y - 3.2f, edge.z) + dir * .4f, edge = edge, land = on.point, way = way, street = street, height = edge.y - ground });
        }

        // For someone at this place: the nearest one that is not yet full. Nobody queues for ever: a crowd spreads round the house.
        public static Ladder For(Vector3 pos, bool walks)
        {
            Ladder best = null; float least = 1e9f, sly = Mathf.Lerp(3, 14, held / 45); var eyes = Hero.I.facing;        // the longer he sits there, the more of them come up behind him
            foreach (var l in ladders) { if (l.street != walks) continue; float s = Geo.FlatDistance(pos, l.foot) + l.taken * 2.2f + Geo.FlatDistance(l.edge, Hero.I.Pos) * .35f + Vector3.Dot(Geo.FlatDir(Hero.I.Pos, l.edge, eyes), eyes) * sly; if (s < least) { least = s; best = l; } } return best;
        }
        // The foot of the wall closest to him, for those who batter it.
        public static bool Wall(Vector3 pos, float radius, out Vector3 foot, out Vector3 way)
        {
            foot = way = default; float least = 1e9f; foreach (var l in ladders) { if (!l.street) continue; float s = Geo.FlatDistance(l.edge, Hero.I.Pos) + Geo.FlatDistance(pos, l.foot) * .4f; if (s < least && Nav.Sample(l.foot + l.way * radius, out var p, 2.2f, radius)) { least = s; foot = p; way = l.way; } } return least < 1e9f;
        }
    }
}

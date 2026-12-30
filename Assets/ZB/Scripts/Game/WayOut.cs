using UnityEngine;
using UnityEngine.AI;

// Nobody may be left standing at the end of a night, or anywhere else. The light of the extraction moves when the town no longer lets him through,
// says plainly when it is above or below him, and comes to him at last. And whoever is shut in, on a roof or behind rubble, is let out when he pushes.
namespace ZB.Play
{
    public static class WayOut
    {
        public static float Patience = 90, Blocked = 10;                             // shorter in trials
        static float lookIn, shut, idle, best; static int moved;
        public static void Open() { lookIn = shut = idle = 0; best = 9999; moved = 0; }

        // The truck stands under its roof as well: a canopy or a low house over the light belongs to it.
        public static bool There(Vector3 hero, Vector3 exit) { return Geo.FlatDistance(hero, exit) < 3 && Mathf.Abs(hero.y - exit.y) < 6; }
        public static string Words(Vector3 hero, Vector3 exit)
        {
            float d = Geo.FlatDistance(hero, exit), up = exit.y - hero.y; string m = Mathf.RoundToInt(d).ToString(), h = Mathf.RoundToInt(Mathf.Abs(up)).ToString(); if (Mathf.Abs(up) < 2.2f || d > 15) return "Extraction: " + m + " m||Évacuation : " + m + " m";
            return up < 0 ? "Extraction: " + m + " m, " + h + " m below you||Évacuation : " + m + " m, " + h + " m plus bas" : "Extraction: " + m + " m, " + h + " m above you||Évacuation : " + m + " m, " + h + " m plus haut";
        }

        // Every frame of an extraction. True when the light has to go somewhere else.
        public static bool Tick(float dt, bool there, Vector3 exit, out Vector3 to, out bool here)
        {
            to = exit; here = false; var h = Hero.I; if (there) { idle = shut = 0; return false; }
            float d = Geo.FlatDistance(h.Pos, exit); if (d < best - 2) { best = d; idle = 0; } else if (Horde.alive.Count == 0) idle += dt;
            if ((lookIn -= dt) <= 0) { lookIn = 2; shut = Route(Foot(), exit) ? 0 : shut + 2; }
            if (shut < Blocked && idle < Patience) return false;
            GameDev.Problem("extraction moved: hero " + h.Pos.ToString("0.0") + (h.OnRoof ? " on a roof" : "") + ", exit " + exit.ToString("0.0") + ", shut " + shut.ToString("0") + " s, idle " + idle.ToString("0") + " s");
            var from = Foot(); float least = 9999; bool found = false;
            // The first time the nearest place he can walk to, after that right where he stands.
            if (moved == 0) { foreach (var c in Town.I.caches) Try(c); Try(Town.I.start); } void Try(Vector3 c) { float far = Geo.FlatDistance(c, from); if (far < least && Geo.FlatDistance(c, exit) > 4 && Route(from, c)) { least = far; found = true; best = far; } if (found && least == far) spot = c; }
            here = !found; to = found ? spot : Standing(h.Pos); moved++; shut = idle = 0; if (here) best = 0; return true;
        }
        static Vector3 spot;
        static Vector3 Standing(Vector3 p) { return Geo.Ground(p, out var g) ? g : p; }
        // Where his feet are on the walking map; from a roof, the street beside it.
        static Vector3 Foot()
        {
            var p = Hero.I.Pos; if (Nav.Sample(p, out var at, 1.5f) && Mathf.Abs(at.y - p.y) < 1.6f) return at; p.y = Town.I.Height(p);
            // the floor of the house under him is on the map too, and leads nowhere
            for (float r = 0; r < 14; r += 1.5f) for (int i = 0; i < 8; i++) if (Nav.Sample(p + Geo.FromYaw(i * 45) * r, out at, 1) && Nav.Reaches(at)) return at; return p;
        }
        static NavMeshPath path;
        public static bool Route(Vector3 a, Vector3 b)
        {
            path ??= new NavMeshPath(); var f = new NavMeshQueryFilter { agentTypeID = Nav.TypeFor(.34f), areaMask = NavMesh.AllAreas }; return Nav.Sample(a, out a, 2.5f) && Nav.Sample(b, out b, 2.5f) && NavMesh.CalculatePath(a, b, f, path) && path.status == NavMeshPathStatus.PathComplete;
        }
    }

    public sealed partial class Hero
    {
        // Pushing against something with no way out anywhere: over it, however high it is. An ordinary wall in an open street stays a wall, and so does the open edge of a roof.
        float pushing; Vector3 pushedFrom; public static int letOut;
        void Shut(float dt)
        {
            var wish = Cams.Flatten(Controls.move); if (move != Move.Free || Riding || sinking || !feet.isGrounded || wish.sqrMagnitude < .2f || Geo.FlatDistance(Pos, pushedFrom) > .6f) { pushing = 0; pushedFrom = Pos; return; }
            if ((pushing += dt) < 1.4f) return; pushing = .7f; wish.Normalize();
            if (!Physics.SphereCast(Pos + Vector3.up * .6f, .15f, wish, out _, .9f, Layer.Solid, QueryTriggerInteraction.Ignore) || Nav.Sample(Pos, out var on, 1.2f) && Mathf.Abs(on.y - Pos.y) < 1.3f && Nav.Reaches(on)) return;
            for (float r = 1.5f; r < 24; r += .7f) for (int i = 0; i < 9; i++)
            {
                var p = Pos + Quaternion.Euler(0, (i + 1) / 2 * (i % 2 == 0 ? -1 : 1) * (r < 6 ? 15 : 40), 0) * wish * r; p.y = Town.I.Height(p); if (!Nav.Sample(p, out var land, .8f) || Mathf.Abs(land.y - p.y) > 1.5f || !Nav.Reaches(land)) continue;
                letOut++; StartVault(new Vector3(Pos.x, Mathf.Max(Pos.y, land.y) + 1.7f, Pos.z), land); moveLength = Mathf.Clamp(r / 6, .55f, 1); airTop = land.y; pushing = 0; return;
            }
        }
    }
}

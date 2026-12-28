using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Walkable ground, baked from the town's colliders at load and again when enough of the town has fallen down.
namespace ZB.Play
{
    public static class Nav
    {
        // Three sizes of walker: people, the big ones, the Warden.
        static readonly float[] radii = { .34f, .62f, 1.15f }, heights = { 1.7f, 2.2f, 3.4f };
        static readonly NavMeshBuildSettings[] settings = new NavMeshBuildSettings[3];
        static readonly NavMeshData[] data = new NavMeshData[3];
        static readonly NavMeshDataInstance[] placed = new NavMeshDataInstance[3];
        static readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
        static readonly List<NavMeshBuildMarkup> none = new List<NavMeshBuildMarkup>();
        static Bounds area; static float damage; public static bool Ready { get; private set; }
        public static float bakeSeconds;

        // The town may bring its own walkable mesh: two agent types, small and large. Then nothing is baked here.
        public static Func<(int small, int large)> Adopt; static bool adopted; static int smallType, largeType;
        public static int TypeFor(float radius) { return adopted ? radius < .5f ? smallType : largeType : settings[SizeFor(radius)].agentTypeID; }
        static int SizeFor(float radius) { return radius < .5f ? 0 : radius < 1 ? 1 : 2; }

        public static IEnumerator Bake(Town town)
        {
            NavMesh.pathfindingIterationsPerFrame = 400; adopted = false; Ready = false; Clear(); float t0 = Time.realtimeSinceStartup;
            if (Adopt != null) { (smallType, largeType) = Adopt(); if (smallType != 0 || largeType != 0) { adopted = Ready = true; yield break; } }
            area = town.bounds; area.Expand(new Vector3(2, 10, 2)); Collect();
            for (int i = 0; i < 3; i++)
            {
                if (settings[i].agentTypeID == 0) settings[i] = NavMesh.CreateSettings();
                var s = settings[i]; s.agentRadius = radii[i]; s.agentHeight = heights[i]; s.agentClimb = .42f; s.agentSlope = 42; s.minRegionArea = 3; s.overrideTileSize = true; s.tileSize = 128;
                s.overrideVoxelSize = true; s.voxelSize = Mathf.Max(.11f, radii[i] / 3); settings[i] = s;
                data[i] = new NavMeshData(s.agentTypeID); placed[i] = NavMesh.AddNavMeshData(data[i]);
                var op = NavMeshBuilder.UpdateNavMeshDataAsync(data[i], s, sources, area); while (!op.isDone) yield return null;
            }
            NavMesh.pathfindingIterationsPerFrame = 400; Ready = true; bakeSeconds = Time.realtimeSinceStartup - t0;
        }
        static void Collect() { sources.Clear(); NavMeshBuilder.CollectSources(area, Layer.Solid, NavMeshCollectGeometry.PhysicsColliders, 0, none, sources); Fill(); }
        // The inside of a solid block is no floor, though its collider is hollow: mark it so.
        static void Fill()
        {
            for (int i = sources.Count - 1; i >= 0; i--)
            {
                var s = sources[i]; if (s.shape != NavMeshBuildSourceShape.Box) continue; var size = Vector3.Scale(s.size, s.transform.lossyScale); if (Mathf.Min(Mathf.Abs(size.x), Mathf.Abs(size.z)) < 1.6f || Mathf.Abs(size.y) < 2) continue;
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(Mathf.Abs(size.x) - .1f, Mathf.Abs(size.y) - .3f, Mathf.Abs(size.z) - .1f), transform = Matrix4x4.TRS(s.transform.GetColumn(3), s.transform.rotation, Vector3.one) });
            }
        }
        public static void Clear() { for (int i = 0; i < 3; i++) { if (placed[i].valid) placed[i].Remove(); if (data[i]) UnityEngine.Object.Destroy(data[i]); data[i] = null; } damage = 0; }

        // The town tells us what fell. Rebuilding costs a few milliseconds, so it waits for a quiet moment.
        public static void Broken(float size) { if (size > .6f && !adopted) damage += size; }
        public static bool WantsRepair => damage > 2;
        public static IEnumerator Repair()
        {
            damage = 0; Collect();
            for (int i = 0; i < 3; i++) { var op = NavMeshBuilder.UpdateNavMeshDataAsync(data[i], settings[i], sources, area); while (!op.isDone) yield return null; yield return null; }
        }

        public static bool Sample(Vector3 p, out Vector3 at, float reach = 3, float radius = .34f)
        {
            var f = new NavMeshQueryFilter { agentTypeID = TypeFor(radius), areaMask = NavMesh.AllAreas };
            if (NavMesh.SamplePosition(p, out var h, reach, f)) { at = h.position; return true; }
            at = p; return false;
        }
        // Can someone walk there in a straight line?
        public static bool Straight(Vector3 a, Vector3 b, float radius = .34f)
        {
            var f = new NavMeshQueryFilter { agentTypeID = TypeFor(radius), areaMask = NavMesh.AllAreas };
            return !NavMesh.Raycast(a, b, out _, f);
        }

        // Is there a way from here to the heart of town? Floors inside closed buildings are walkable but lead nowhere.
        static NavMeshPath route;
        public static bool Reaches(Vector3 p, float radius = .34f)
        {
            route ??= new NavMeshPath(); var f = new NavMeshQueryFilter { agentTypeID = TypeFor(radius), areaMask = NavMesh.AllAreas };
            return Sample(Town.I.start, out var home, 14, radius) && NavMesh.CalculatePath(p, home, f, route) && route.status == NavMeshPathStatus.PathComplete;
        }

        // A low obstacle ahead that can be climbed or jumped: where the top is and where one lands on the far side.
        public static bool Over(Vector3 from, Vector3 dir, float ahead, float maxHeight, out Vector3 top, out Vector3 land)
        {
            top = land = from; var waist = from + Vector3.up * .45f;
            if (!Physics.SphereCast(waist, .12f, dir, out var face, ahead, Layer.Solid, QueryTriggerInteraction.Ignore)) return false;
            if (Vector3.Dot(face.normal, -dir) < .45f || face.normal.y > .5f) return false;
            var above = face.point + dir * .18f; above.y = from.y + maxHeight + .5f;
            if (!Physics.Raycast(above, Vector3.down, out var t, maxHeight + .4f, Layer.Solid, QueryTriggerInteraction.Ignore)) return false;
            float h = t.point.y - from.y; if (h < .42f || h > maxHeight || t.normal.y < .7f) return false;
            top = t.point; float reach = face.distance;
            for (float d = reach + .55f; d < reach + 2.3f; d += .25f)
            {
                var p = from + dir * d;
                if (!Physics.Raycast(new Vector3(p.x, top.y + .5f, p.z), Vector3.down, out var g, 3.2f, Layer.Solid, QueryTriggerInteraction.Ignore)) continue;
                if (g.point.y > from.y + .4f || g.point.y < from.y - 1.4f) continue;
                if (Physics.CheckCapsule(g.point + Vector3.up * .5f, g.point + Vector3.up * 1.5f, .3f, Layer.Solid, QueryTriggerInteraction.Ignore)) continue;
                if (Physics.Linecast(top + Vector3.up * .8f - dir * .3f, g.point + Vector3.up * 1.2f, Layer.Solid, QueryTriggerInteraction.Ignore)) return false;
                land = g.point; return true;
            }
            return false;
        }
    }
}

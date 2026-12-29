using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ZB
{
    // Where bodies can walk. Two navigation meshes over the streets, one for people, one for the big ones, rebuilt in the background when the town changes.
    public class Ways : MonoBehaviour
    {
        public static int Small, Large;    // agent type ids: put them in NavMeshAgent.agentTypeID or NavMeshQueryFilter.agentTypeID
        static Ways I; readonly NavMeshData[] data = new NavMeshData[2]; readonly NavMeshDataInstance[] placed = new NavMeshDataInstance[2]; readonly NavMeshBuildSettings[] set = new NavMeshBuildSettings[2]; readonly AsyncOperation[] work = new AsyncOperation[2]; Bounds area; float due = -1; bool busy; Transform town;
        readonly List<NavMeshBuildSource> sources = new(); readonly List<NavMeshBuildMarkup> marks = new();

        public static Ways Begin(Transform town, Bounds area)
        {
            if (I) Destroy(I.gameObject); I = new GameObject("ways").AddComponent<Ways>(); I.transform.SetParent(town, false); I.town = town; I.area = area;
            if (Small == 0) { Small = NavMesh.CreateSettings().agentTypeID; Large = NavMesh.CreateSettings().agentTypeID; }
            for (int i = 0; i < 2; i++) { var s = NavMesh.GetSettingsByID(i == 0 ? Small : Large); s.agentRadius = i == 0 ? .35f : .8f; s.agentHeight = i == 0 ? 1.8f : 2.6f; s.agentClimb = .32f; s.agentSlope = 42; s.minRegionArea = 6; s.overrideVoxelSize = true; s.voxelSize = i == 0 ? .17f : .26f; s.overrideTileSize = true; s.tileSize = 128; I.set[i] = s; }
            return I;
        }
        void OnDestroy() { foreach (var p in placed) p.Remove(); }

        // Something moved or broke: catch up shortly, once for several changes.
        public static void Changed(Bounds where) { if (I && I.due < 0) I.due = Time.time + .6f; Lamps.Redraw(where.center, where.extents.magnitude); }
        void Update() { if (due > 0 && Time.time > due && !busy) { due = -1; StartCoroutine(Rebuild()); } }

        public IEnumerator Rebuild()
        {
            busy = true; marks.Clear(); foreach (var h in town.GetComponentsInChildren<House>()) marks.Add(new NavMeshBuildMarkup { root = h.transform, overrideArea = true, area = 1, ignoreFromBuild = false });
            foreach (var h in town.GetComponentsInChildren<House>()) if (h.Fallen) marks.RemoveAll(m => m.root == h.transform); // rubble may be walked on
            sources.Clear(); NavMeshBuilder.CollectSources(area, (1 << 0) | (1 << Layer.Ground) | (1 << Layer.Prop), NavMeshCollectGeometry.PhysicsColliders, 0, marks, sources); sources.RemoveAll(s => s.component is Collider c && (!c.enabled || c.isTrigger || c.name is "water" or "sea bed" or "glass" or "hall roof")); yield return null;
            for (int i = 0; i < 2; i++)
            {
                if (!data[i]) { data[i] = new NavMeshData(set[i].agentTypeID); placed[i] = NavMesh.AddNavMeshData(data[i]); }
                work[i] = NavMeshBuilder.UpdateNavMeshDataAsync(data[i], set[i], sources, area);
            }
            while (!work[0].isDone || !work[1].isDone) yield return null;
            busy = false;
        }

        static NavMeshPath path; public static bool Reach(Vector3 from, Vector3 to, bool large = false)
        {
            var f = new NavMeshQueryFilter { agentTypeID = large ? Large : Small, areaMask = NavMesh.AllAreas }; path ??= new NavMeshPath(); return Near(from, 4, out var a, large) && Near(to, 3, out var b, large) && NavMesh.CalculatePath(a, b, f, path) && path.status == NavMeshPathStatus.PathComplete;
        }
        public static bool Near(Vector3 p, float within, out Vector3 spot, bool large = false)
        {
            spot = p; var f = new NavMeshQueryFilter { agentTypeID = large ? Large : Small, areaMask = NavMesh.AllAreas }; if (!NavMesh.SamplePosition(p, out var h, within, f)) return false; spot = h.position; return true;
        }
    }
}

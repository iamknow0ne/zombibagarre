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
        // Asking the whole town for its colliders took a fifth of a second. It is asked by squares, one a frame, and only where something changed.
        const int Squares = 6; readonly List<NavMeshBuildSource>[] square = new List<NavMeshBuildSource>[Squares * Squares]; readonly bool[] stale = new bool[Squares * Squares]; readonly List<Vector3> parked = new(); readonly HashSet<Component> taken = new(); bool first = true;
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
        public static void Changed(Bounds where) { if (I) I.Stale(where); if (I && I.due < 0) I.due = Time.time + .6f; Lamps.Redraw(where.center, where.extents.magnitude); }
        void Stale(Bounds b)
        {
            float w = area.size.x / Squares, d = area.size.z / Squares; int x0 = Mathf.Clamp((int)((b.min.x - 1 - area.min.x) / w), 0, Squares - 1), x1 = Mathf.Clamp((int)((b.max.x + 1 - area.min.x) / w), 0, Squares - 1), z0 = Mathf.Clamp((int)((b.min.z - 1 - area.min.z) / d), 0, Squares - 1), z1 = Mathf.Clamp((int)((b.max.z + 1 - area.min.z) / d), 0, Squares - 1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++) stale[z * Squares + x] = true;
        }
        // Vehicles move without a word: where they stood and where they stand.
        void Cars() { foreach (var p in parked) Stale(new Bounds(p, Vector3.one * 7)); parked.Clear(); foreach (var c in Play.Car.all) if (c) { parked.Add(c.transform.position); Stale(new Bounds(c.transform.position, Vector3.one * 7)); } }
        void Update() { using var part_ = GameDev.Within("ways"); if (due > 0 && Time.time > due && !busy) { due = -1; StartCoroutine(Rebuild()); } }

        public IEnumerator Rebuild()
        {
            GameDev.Lap("others till ways"); busy = true; marks.Clear(); foreach (var h in town.GetComponentsInChildren<House>()) marks.Add(new NavMeshBuildMarkup { root = h.transform, overrideArea = true, area = 1, ignoreFromBuild = false });
            foreach (var h in town.GetComponentsInChildren<House>()) if (h.Fallen) marks.RemoveAll(m => m.root == h.transform); // rubble may be walked on
            GameDev.Lap("ways houses"); Cars(); var size = new Vector3(area.size.x / Squares, area.size.y, area.size.z / Squares); for (int k = 0; k < square.Length; k++)
            {
                if (!first && !stale[k]) continue; stale[k] = false; GameDev.Lap("others till square"); var l = square[k] ??= new List<NavMeshBuildSource>(); l.Clear(); var b = new Bounds(new Vector3(area.min.x + (k % Squares + .5f) * size.x, area.center.y, area.min.z + (k / Squares + .5f) * size.z), size + new Vector3(.4f, 0, .4f));
                NavMeshBuilder.CollectSources(b, (1 << 0) | (1 << Layer.Ground) | (1 << Layer.Prop), NavMeshCollectGeometry.PhysicsColliders, 0, marks, l); l.RemoveAll(s => s.component is Collider c && (c.isTrigger || c.name is "water" or "sea bed" or "glass" or "hall roof")); GameDev.Lap("ways square " + k + " of " + l.Count); if (!first || k % Squares == 0) yield return null;
            }
            GameDev.Lap("others till sum"); first = false; sources.Clear(); taken.Clear(); foreach (var l in square) foreach (var s in l) { if (s.component is Collider c ? !c || !c.enabled || !c.gameObject.activeInHierarchy : !s.component && s.shape != NavMeshBuildSourceShape.Terrain) continue; if (taken.Add(s.component)) sources.Add(s); } GameDev.Lap("ways sum"); yield return null; GameDev.Lap("others till build");
            // Some of the big ones are wider than their radius on the map: round these spots (x, z, radius) only they keep away. Two crossed boxes make the ring.
            var wide = sources; if (Garden.I && Garden.I.plan.shun != null) { wide = new List<NavMeshBuildSource>(sources); foreach (var s in Garden.I.plan.shun) for (int k = 0; k < 2; k++) wide.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(s[2] * 1.85f, 6, s[2] * 1.85f), transform = Matrix4x4.TRS(new Vector3(s[0], 1, s[1]), Quaternion.Euler(0, k * 45, 0), Vector3.one) }); }
            for (int i = 0; i < 2; i++)
            {
                if (!data[i]) { data[i] = new NavMeshData(set[i].agentTypeID); placed[i] = NavMesh.AddNavMeshData(data[i]); }
                work[i] = NavMeshBuilder.UpdateNavMeshDataAsync(data[i], set[i], i == 0 ? sources : wide, area);
            }
            GameDev.Lap("ways build " + sources.Count); while (!work[0].isDone || !work[1].isDone) yield return null;
            busy = false;
        }

        // How long each step of a repair holds up the frame, in milliseconds: every square, the sum, the order to build.
        public static string Cost()
        {
            var w = I; var r = new System.Text.StringBuilder(); var c = new System.Diagnostics.Stopwatch(); void Say(string what) { c.Stop(); double ms = c.Elapsed.TotalMilliseconds; if (ms > 4) r.Append(what + " " + ms.ToString("0") + ", "); c.Restart(); }
            c.Start(); var size = new Vector3(w.area.size.x / Squares, w.area.size.y, w.area.size.z / Squares); var l = new List<NavMeshBuildSource>(); int all = 0;
            for (int k = 0; k < w.square.Length; k++) { var b = new Bounds(new Vector3(w.area.min.x + (k % Squares + .5f) * size.x, w.area.center.y, w.area.min.z + (k / Squares + .5f) * size.z), size + new Vector3(.4f, 0, .4f)); NavMeshBuilder.CollectSources(b, (1 << 0) | (1 << Layer.Ground) | (1 << Layer.Prop), NavMeshCollectGeometry.PhysicsColliders, 0, w.marks, l); all += l.Count; Say("square " + k + " (" + l.Count + ")"); }
            var names = new Dictionary<string, int>(); for (int i = 0; i < 2; i++) { NavMeshBuilder.UpdateNavMeshDataAsync(w.data[i], w.set[i], w.sources, w.area); Say("order " + i); } return r + "sources " + w.sources.Count + ", in squares " + all + ", marks " + w.marks.Count;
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

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB
{
    // Fires that stand for a while: burning cars, barrels, braziers. Flame and smoke cards plus a flickering light. Short bursts are the effects system's work.
    public class Flames : MonoBehaviour
    {
        class Fire { public GameObject g; public Light l; public float left; public Material flame, smoke; public float size; }
        static Flames I; readonly List<Fire> fires = new(); static Mesh cards; static Shader sh;

        public static void Begin(Transform parent) { if (I) Destroy(I.gameObject); I = new GameObject("flames").AddComponent<Flames>(); I.transform.SetParent(parent, false); sh = Resources.Load<Shader>("Sh/TownFlame"); }

        // size: 1 is a burning car
        public static void Light(Vector3 at, float size, float seconds, Transform on, bool smoky = true)
        {
            if (!I || !sh) return; if (!cards) cards = Cards(4); var f = new Fire { left = seconds, size = size, g = new GameObject("fire") }; f.g.transform.SetParent(I.transform, false); f.g.transform.position = at; float seed = Random.value * 50;
            f.flame = new Material(sh); f.flame.SetVector("_Size", new Vector4(.95f * size, 1.9f * size, 1, 0)); f.flame.SetFloat("_Seed", seed); Show(f.g.transform, f.flame, Vector3.down * .25f * size); if (smoky) { f.smoke = new Material(sh); f.smoke.SetVector("_Size", new Vector4(1.9f * size, 6.5f * size, 1, .8f)); f.smoke.SetFloat("_Seed", seed + 9); Show(f.g.transform, f.smoke, Vector3.up * .7f * size); }
            f.l = Lamps.Point(at + Vector3.up * (.9f * size + .25f), new Color(1, .50f, .19f), 300 * size * size + 45, 6 + 7 * size, size > .8f, Lamps.Mood.Fire); I.fires.Add(f);
        }
        static void Show(Transform t, Material m, Vector3 off) { var g = new GameObject("cards"); g.transform.SetParent(t, false); g.transform.localPosition = off; g.AddComponent<MeshFilter>().sharedMesh = cards; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; }
        static Mesh Cards(int n)
        {
            var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i < n; i++) { int k = v.Count; v.Add(new(-1, 0, i)); v.Add(new(1, 0, i)); v.Add(new(1, 1, i)); v.Add(new(-1, 1, i)); u.Add(new(0, 0)); u.Add(new(1, 0)); u.Add(new(1, 1)); u.Add(new(0, 1)); t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 }); }
            var m = new Mesh { name = "cards" }; m.SetVertices(v); m.SetUVs(0, u); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.up * 3, new Vector3(8, 9, 8)); return m;
        }
        void Update()
        { using var part_ = GameDev.Within("flames");
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                var f = fires[i]; f.left -= Time.deltaTime; if (f.left < 3) { float k = Mathf.Max(0, f.left / 3); f.flame.SetVector("_Size", new Vector4(.95f * f.size * k, 1.9f * f.size * k, k, 0)); if (f.l) f.l.range = 1 + (8 + 8 * f.size) * k; }
                if (f.left > 0) continue; Lamps.Remove(f.l); Destroy(f.flame); if (f.smoke) Destroy(f.smoke); Destroy(f.g); fires.RemoveAt(i);
            }
        }
    }
}

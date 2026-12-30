using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if !ZB_WEB
using UnityEngine.Rendering.HighDefinition;
#endif

namespace ZB
{
    // What Tools/world/plan_serres.py adds to a plan when the town is a garden.
    [Serializable] public class PlanGlass { public string mat; public float[][] f; }                       // f: four corners seen from outside (12 numbers), panes along, panes up, share already broken
    [Serializable] public class PlanRoof { public string name, by; public float[] p; public float y; }    // a flat roof one can stand on: x0, z0, x1, z1, its height, and how one gets up
    [Serializable] public class PlanGarden { public PlanGlass[] glass; public float[][] halls, meadow; public float[] boss; public float arena; public float[][] shun; public object[][] lights, vehicles; public PlanRoof[] roofs; }

    // Les Serres: glasshouses that break pane by pane, long grass, pollen, a green moon, and roofs that open when the hero is under them.
    public class Garden : MonoBehaviour
    {
        public static Garden I; public PlanGarden plan; public Vector3 bossGate; SaintRoch town; int under = -1; float fade; Transform dust;
        static readonly int Hall = Shader.PropertyToID("_ZBHall"), HallK = Shader.PropertyToID("_ZBHallK");

        public static Garden Begin(SaintRoch town, PlanGarden p) { I = new GameObject("garden").AddComponent<Garden>(); I.transform.SetParent(town.transform, false); I.town = town; I.plan = p; Mood(); return I; }
        void OnDestroy() { Shader.SetGlobalVector(HallK, Vector4.zero); if (I == this) I = null; }

        // Glass comes before the walking mesh is made, so that shots and bodies meet it from the start.
        public void Glaze() { foreach (var g in plan.glass) Glasshouse.Make(g, transform, Lights()); }
        List<Vector4> Lights() { var l = new List<Vector4>(); foreach (var q in plan.lights) if ((string)q[0] != "feu") { Vector4 v = At(q); v.w = (string)q[0] == "sodium" ? .05f : .24f; l.Add(v); } return l; }    // w: how fast its light dies on the glass
        static float F(object o) => Convert.ToSingle(o, System.Globalization.CultureInfo.InvariantCulture);
        static Vector3 At(object[] l) => new(F(l[1]), F(l[2]), F(l[3]));

        public void Settle()
        {
            bossGate = new Vector3(plan.boss[0], 0, plan.boss[1]); bossGate.y = town.Height(bossGate); if (Ways.Near(bossGate, 4, out var on, true)) bossGate = on; var down = Quaternion.Euler(90, 0, 0);
            foreach (var l in plan.lights)
            {
                var at = At(l); if ((string)l[0] == "feu") { Flames.Light(at, F(l[4]), 1e9f, transform, false); continue; } var mood = (string)l[4] == "tired" ? Lamps.Mood.Tired : Lamps.Mood.Steady; switch ((string)l[0])
                {
                    case "violet": Lamps.Spot(at, down, new Color(.88f, .66f, 1), 1100, 11, 154, true, mood); break;
                    case "sodium": Lamps.Spot(at, down, new Color(1, .70f, .40f), 1500, 14, 140, true, mood); break;
                    default: Lamps.Point(at, new Color(1, .74f, .44f), 300, 9, true, mood); break;
                }
            }
            Mist(); Pollen(); gameObject.AddComponent<Meadow>().Begin(town);
        }

        // ---------------------------------------------------------------- the air
        static void Mood()
        {
            Shader.SetGlobalFloat("_ZBGarden", 1); Climate.EV = .72f; Climate.Moon = 21; Climate.SkyNits = 2.3f; Climate.Ambient = 2.9f; Climate.FogLength = 48; Climate.TopLift = 1.3f;
#if !ZB_WEB
            Climate.I.Air("World/sky_night", 40, new Color(.80f, .92f, .92f), new Color(.70f, .88f, .97f));
#endif
        }
        void Mist()
        {
#if !ZB_WEB
            void Bank(Vector3 at, Vector3 size, float path, Color c, float soft) { var g = new GameObject("mist"); g.transform.SetParent(transform, false); g.transform.position = at; var f = g.AddComponent<LocalVolumetricFog>(); var q = f.parameters; q.albedo = c; q.meanFreePath = path; q.size = size; q.blendingMode = LocalVolumetricFogBlendingMode.Additive; q.positiveFade = new Vector3(soft, .7f, soft); q.negativeFade = new Vector3(soft, .02f, soft); q.distanceFadeStart = 70; q.distanceFadeEnd = 110; f.parameters = q; }
            var pale = new Color(.86f, .95f, .88f); Bank(new Vector3(0, 1.1f, -30), new Vector3(84, 2.8f, 82), 34, pale, .15f); Bank(new Vector3(58, 1.4f, -29), new Vector3(36, 3, 52), 30, pale, .15f); Bank(new Vector3(0, 4, 33), new Vector3(73, 8, 21), 70, new Color(.90f, .96f, .90f), .06f);
#endif
        }
        // Motes that hang in the light: the rain's trick of one mesh wrapped round the camera, hardly moving.
        void Pollen()
        {
            var sh = Resources.Load<Shader>("Sh/TownPollen"); if (!sh) return; const int n = 2600; var v = new Vector3[n * 4]; var u = new Vector2[n * 4]; var c = new Color[n * 4]; var t = new int[n * 6]; var r = new System.Random(7); float R() => (float)r.NextDouble();
            for (int i = 0; i < n; i++) { var p = new Vector3(R(), R(), R()); var k = new Color(R(), R(), R(), 1); int q = i * 4, w = i * 6; for (int j = 0; j < 4; j++) { v[q + j] = p; c[q + j] = k; u[q + j] = new Vector2(j == 1 || j == 2 ? 1 : -1, j > 1 ? 1 : -1); } t[w] = q; t[w + 1] = q + 1; t[w + 2] = q + 2; t[w + 3] = q; t[w + 4] = q + 2; t[w + 5] = q + 3; }
            var m = new Mesh { name = "pollen", vertices = v, uv = u, colors = c, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 60) }; var g = new GameObject("pollen"); dust = g.transform; dust.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = new Material(sh); mr.shadowCastingMode = ShadowCastingMode.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
        void LateUpdate() { using var part_ = GameDev.Within("garden late"); var c = Camera.main; if (dust && c) dust.position = c.transform.position; }

        // ---------------------------------------------------------------- roofs
        public static bool Roofed(Vector3 p) => I && p.y < 5 && I.Under(p) >= 0;
        int Under(Vector3 p) { for (int i = 0; i < plan.halls.Length; i++) { var h = plan.halls[i]; if (p.x > h[0] && p.z > h[1] && p.x < h[2] && p.z < h[3] && p.y < h[4] - .4f) return i; } return -1; }
        // One roof at a time opens to the top camera: the one the hero is under.
        public void Look(Vector3 hero, bool top)
        {
            int now = top ? Under(hero) : -1; if (now >= 0 && now != under) { if (under < 0 || fade <= .01f || Touch(under, now)) { under = now; var h = plan.halls[now]; Shader.SetGlobalVector(Hall, new Vector4(h[0], h[1], h[2], h[3])); } else now = -1; }
            fade = Mathf.MoveTowards(fade, now >= 0 ? 1 : 0, Time.deltaTime * 4); if (fade <= 0) under = -1; Shader.SetGlobalVector(HallK, new Vector4(under < 0 ? 9 : plan.halls[under][4], top ? fade : 0, 0, 0));
        }
        bool Touch(int a, int b) { float[] p = plan.halls[a], q = plan.halls[b]; return p[0] < q[2] + 1 && q[0] < p[2] + 1 && p[1] < q[3] + 1 && q[1] < p[3] + 1; }   // from the middle of the palm house into a wing: no blink
    }

    // The panes of one glasshouse: one mesh, one shape to hit for every pane. A pane that breaks changes four corners of paint and loses its shape.
    public class Glasshouse : MonoBehaviour
    {
        class Pane { public BoxCollider c; public int v; public Vector3 at, n; public float size; public bool gone; }
        static readonly List<Glasshouse> all = new(); static readonly List<(float at, Glasshouse g, int i, Vector3 push)> due = new(); static int loud;
        readonly List<Pane> panes = new(); Color32[] paint; Mesh mesh; Bounds box; bool dirty; public int Whole; public int Count => panes.Count;

        public static Glasshouse Make(PlanGlass p, Transform parent, List<Vector4> lights)
        {
            var g = new GameObject("glasshouse"); g.transform.SetParent(parent, false); var h = g.AddComponent<Glasshouse>(); h.Build(p, lights); all.Add(h); return h;
        }
        void OnDestroy() { all.Remove(this); due.RemoveAll(d => d.g == this); }

        void Build(PlanGlass p, List<Vector4> lights)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t4 = new List<Vector4>(); var u = new List<Vector2>(); var s = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); var r = new System.Random(p.f.Length * 7 + p.mat.Length);
            foreach (var f in p.f)
            {
                Vector3 a = new(f[0], f[1], f[2]), b = new(f[3], f[4], f[5]), e = new(f[6], f[7], f[8]), d = new(f[9], f[10], f[11]); int nu = (int)f[12], nv = (int)f[13]; var normal = Vector3.Cross(d - a, b - a).normalized; if (normal == Vector3.zero) normal = Vector3.Cross(e - b, b - a).normalized;
                var up = Vector3.ProjectOnPlane(d + e - a - b, normal).normalized; var side = new GameObject("glass") { layer = Layer.Prop }; side.transform.SetParent(transform, false); side.transform.SetPositionAndRotation(a, Quaternion.LookRotation(-normal, up)); var hit = side.AddComponent<GlassSide>(); hit.house = this; hit.first = panes.Count;
                for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                {
                    Vector3 P(float x, float y) => Vector3.Lerp(Vector3.Lerp(a, b, x), Vector3.Lerp(d, e, x), y); Vector3 q0 = P(i / (float)nu, j / (float)nv), q1 = P((i + 1f) / nu, j / (float)nv), q2 = P((i + 1f) / nu, (j + 1f) / nv), q3 = P(i / (float)nu, (j + 1f) / nv), m = (q0 + q1 + q2 + q3) / 4; float w = ((q1 - q0).magnitude + (q2 - q3).magnitude) / 2, l = ((q3 - q0).magnitude + (q2 - q1).magnitude) / 2; if (w < .12f || l < .12f) continue;
                    float glow = 0; foreach (var q in lights) { float dd = ((Vector3)q - m).sqrMagnitude; if (dd < 180) glow += 1 / (1 + dd * q.w); } bool gone = r.NextDouble() < f[14]; byte id = (byte)r.Next(256), state = (byte)(gone ? 255 : r.NextDouble() < .08 ? 128 : 0); int k = v.Count; var pane = new Pane { v = k, at = m, n = normal, size = Mathf.Max(w, l), gone = gone };
                    foreach (int face in new[] { 0, 1 }) { var nn = face == 0 ? normal : -normal; var tan = (q1 - q0).normalized; int o = v.Count; v.Add(q0 + nn * .004f); v.Add(q1 + nn * .004f); v.Add(q2 + nn * .004f); v.Add(q3 + nn * .004f); u.Add(new(0, 0)); u.Add(new(w, 0)); u.Add(new(w, l)); u.Add(new(0, l)); for (int z = 0; z < 4; z++) { n.Add(nn); t4.Add(new Vector4(tan.x, tan.y, tan.z, face == 0 ? -1 : 1)); s.Add(new Vector3(w, l, 0)); c.Add(new Color32(id, state, (byte)(face * 255), (byte)(255 * Mathf.Clamp01(glow)))); } if (face == 0) { t.Add(o); t.Add(o + 3); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 1); } else { t.Add(o); t.Add(o + 2); t.Add(o + 3); t.Add(o); t.Add(o + 1); t.Add(o + 2); } }
                    if (!gone) { var bc = side.AddComponent<BoxCollider>(); bc.center = side.transform.InverseTransformPoint(m); bc.size = new Vector3(w, l, .05f); pane.c = bc; Whole++; }
                    panes.Add(pane);
                }
                hit.count = panes.Count - hit.first;
            }
            mesh = new Mesh { name = "panes", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(t4); mesh.SetUVs(0, u); mesh.SetUVs(1, s); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); mesh.MarkDynamic(); paint = c.ToArray(); box = mesh.bounds;
            var g = new GameObject("panes"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = Kit.Mat(p.mat); mr.shadowCastingMode = ShadowCastingMode.Off; mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }

        // ---------------------------------------------------------------- breaking
        public void Shot(int first, int count, Vector3 p, Vector3 dir) { int best = -1; float near = 2.2f; for (int i = first; i < first + count; i++) { if (panes[i].gone) continue; float d = (panes[i].at - p).magnitude / panes[i].size; if (d < near) { near = d; best = i; } } if (best >= 0) Break(best, dir * 2.5f, true); }
        void Break(int i, Vector3 push, bool heard)
        {
            var q = panes[i]; if (q.gone) return; q.gone = true; Whole--; if (q.c) Destroy(q.c); for (int k = 0; k < 8; k++) paint[q.v + k].g = 255; dirty = true; if (heard) Ev.Broke(q.at, Surf.Glass, q.size); Rubble.Glass(new Bounds(q.at, Vector3.one * q.size * .7f), push, heard ? 7 : 3);
        }
        // A blast runs along the glass at the speed of its wave: never everything in one frame.
        public static void Blast(Vector3 p, float r)
        {
            foreach (var g in all) if (g.box.SqrDistance(p) < r * r) for (int i = 0; i < g.panes.Count; i++) { var q = g.panes[i]; if (q.gone) continue; float d = (q.at - p).magnitude; if (d < r) due.Add((Time.time + d * .035f + UnityEngine.Random.value * .05f, g, i, (q.at - p).normalized * 5)); }
        }
        void LateUpdate()
        { using var part_ = GameDev.Within("garden late");
            if (all.Count > 0 && all[0] == this && due.Count > 0) { int n = 0; for (int i = due.Count - 1; i >= 0 && n < 16; i--) { var d = due[i]; if (d.at > Time.time) continue; due.RemoveAt(i); if (d.g) d.g.Break(d.i, d.push, ++loud % 4 == 0); n++; } }
            if (dirty) { dirty = false; mesh.SetColors(paint); }
        }
    }

    // One flat side of a glasshouse, for bullets to find.
    public class GlassSide : MonoBehaviour, IHurt
    {
        public Glasshouse house; public int first, count; public Surf Surface => Surf.Glass; public bool Alive => true;
        public void Hurt(in Hit h) { if (h.type is Dmg.Blast) return; house.Shot(first, count, h.point, h.dir); }
    }

    // Long grass round the hero: one patch of blades, drawn many times at once, only where the plan says lawn.
    public class Meadow : MonoBehaviour
    {
        public static float Reach = 21; const float Size = 2.4f; const int Kinds = 3; SaintRoch town; readonly Mesh[] patch = new Mesh[Kinds]; Material mat; readonly Matrix4x4[][] m = new Matrix4x4[Kinds][]; readonly int[] n = new int[Kinds]; Vector3 last = Vector3.one * 999;
        public void Begin(SaintRoch t) { town = t; mat = Kit.Mat("brin"); for (int i = 0; i < Kinds; i++) { patch[i] = Patch(i); m[i] = new Matrix4x4[400]; } }

        static Mesh Patch(int seed)
        {
            var r = new System.Random(seed + 5); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); var v = new List<Vector3>(); var nn = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); var u = new List<Vector2>();
            for (int i = 0; i < 230; i++)
            {
                float x = R(-.55f, .55f) * Size, z = R(-.55f, .55f) * Size, a = R(0, 6.283f), h = R(.10f, .30f) * (R(0, 1) < .12f ? 1.7f : 1), w = R(.007f, .013f); var s = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w; var lean = new Vector3(-s.z, 0, s.x) / w * h * R(.1f, .55f); int k = v.Count; var p = new Vector3(x, -.02f, z); v.Add(p - s); v.Add(p + s); v.Add(p + lean * .35f + Vector3.up * h * .6f + s * .8f); v.Add(p + lean + Vector3.up * h);
                byte g = (byte)R(120, 255); for (int j = 0; j < 4; j++) { nn.Add((Vector3.up * 1.4f + lean.normalized * .5f).normalized); u.Add(new Vector2(.5f, .5f)); byte q = (byte)(g * (j < 2 ? .45f : 1)); c.Add(new Color32(q, q, (byte)(q * .92f), 255)); } t.Add(k); t.Add(k + 2); t.Add(k + 1); t.Add(k); t.Add(k + 3); t.Add(k + 2);
            }
            var m = new Mesh { name = "grass" }; m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, u); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
        void LateUpdate()
        { using var part_ = GameDev.Within("garden late");
            if (Reach <= 0 || !mat) return; var cam = Camera.main; if (!cam) return; var e = cam.transform; var mid = e.position + Vector3.ProjectOnPlane(e.forward, Vector3.up).normalized * 9; if (Run.heroBody) mid = Vector3.Lerp(mid, Run.heroBody.transform.position, .6f); mid.y = 0; if ((mid - last).sqrMagnitude > 1.4f) Lay(last = mid);
            var box = new Bounds(mid, new Vector3(Reach * 2 + 4, 8, Reach * 2 + 4)); for (int i = 0; i < Kinds; i++) if (n[i] > 0) Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = box, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, patch[i], 0, m[i], n[i]);
        }
        void Lay(Vector3 mid)
        {
            for (int i = 0; i < Kinds; i++) n[i] = 0; int k = Mathf.CeilToInt(Reach / Size), cx = Mathf.RoundToInt(mid.x / Size), cz = Mathf.RoundToInt(mid.z / Size);
            for (int a = -k; a <= k; a++) for (int b = -k; b <= k; b++)
            {
                if (a * a + b * b > k * k) continue; int x = cx + a, z = cz + b; uint h = (uint)(x * 73856093 ^ z * 19349663); var p = new Vector3(x * Size, 0, z * Size); if (!town.Grass(p)) continue; int i = (int)(h % Kinds); if (n[i] >= m[i].Length) continue; p.y = town.Height(p); float far = Mathf.Sqrt(a * a + b * b) / k; m[i][n[i]++] = Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, town.Slope(p)) * Quaternion.Euler(0, h / 7 % 4 * 90, 0), new Vector3(1, (.8f + h / 31 % 7 * .09f) * Mathf.Clamp01((1 - far) * 5), 1));
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What a night leaves on a car: blood on the bonnet, bare metal where it scraped, soot, a windscreen that cracks before it goes and is wiped once too often.
// It is how the player reads what is left of the car. The first mark gives the car its own copy of its pictures; Resources/Drive/CarPaint.shader draws into them.
namespace ZB.Play
{
    public sealed partial class Car
    {
#if ZB_WEB
        const string ColourMap = "_BaseMap", MaskMap = "_MaskMap"; const int Fine = 1024;
#else
        const string ColourMap = "_BaseColorMap", MaskMap = "_MaskMap"; const int Fine = 2048;
#endif
        enum Mark_ { Blood, Scrape, Soot, Crack, Wipe }
        struct Splash { public Vector4 at, way; }
        readonly List<Splash> waiting = new List<Splash>(8), glassWaiting = new List<Splash>(8); static readonly Vector4[] ats = new Vector4[8], ways = new Vector4[8];
        RenderTexture colour, mask, pane; Material ownRest, ownPane; Vector4 paneFit; static Material brush; static CommandBuffer cb; int cracks, splashes; float bloodied, wipeAt = -1, paintAt;
        static readonly int Was = Shader.PropertyToID("_Was"), ToCar = Shader.PropertyToID("_ToCar"), TintId = Shader.PropertyToID("_Tint"), Fit = Shader.PropertyToID("_Fit"), AtId = Shader.PropertyToID("_At"), WayId = Shader.PropertyToID("_Way"), CountId = Shader.PropertyToID("_Count"), KindId = Shader.PropertyToID("_Kind"), Copy = Shader.PropertyToID("_CarCopy");

        // where and way in the world.
        void Paint(Mark_ kind, Vector3 where, Vector3 way, float size) { Add(waiting, kind, transform.InverseTransformPoint(where), transform.InverseTransformDirection(way), size); }
        static void Add(List<Splash> to, Mark_ kind, Vector3 p, Vector3 way, float size) { if (to.Count < 8) to.Add(new Splash { at = new Vector4(p.x, p.y, p.z, size), way = new Vector4(way.x, way.y, way.z, (int)kind) }); }

        // A body burst against the front: over the bonnet, and if it was fast enough up the windscreen.
        void Bloody(Vector3 where, float hit)
        {
            var p = transform.InverseTransformPoint(where); bool front = p.z > Half.z * .5f; float size = Mathf.Lerp(.30f, .62f, hit / 13) / (1 + splashes++ * .16f); if (front) p.y = Mathf.Max(p.y, info.size[2] * .52f); Add(waiting, Mark_.Blood, p, front ? new Vector3(-p.x * .12f, .18f, -1).normalized : new Vector3(0, -.25f, -.97f), size);
            if (!front || hit < 6 || broken.Contains("glassF")) return; var w = Screen_(Mathf.Clamp(p.x, -Half.x * .7f, Half.x * .7f), Rng.Range(.15f, .75f)); Add(glassWaiting, Mark_.Blood, w, new Vector3(Rng.Range(-.2f, .2f), .75f, -.62f).normalized, Rng.Range(.08f, .20f)); bloodied += 1; if (bloodied > 1.5f && wipeAt < 0) wipeAt = Time.time + Rng.Range(1.2f, 2.2f);
        }
        public void Test(int n) { for (int i = 0; i < n; i++) { Bloody(transform.TransformPoint(new Vector3(Rng.Range(-.6f, .6f), .8f, Half.z)), 9); PaintNow(); paintAt = 0; } }
        // A point of the windscreen: across in metres, up from 0 to 1.
        Vector3 Screen_(float x, float up) { if (!part.TryGetValue("glassF", out var r)) return Vector3.up; var b = r.GetComponent<MeshFilter>().sharedMesh.bounds; var o = r.transform.localPosition; return new Vector3(x, o.y + Mathf.Lerp(b.min.y, b.max.y, up), o.z + Mathf.Lerp(b.max.z, b.min.z, up)); }
        public void Cracked(float x = 99) { if (broken.Contains("glassF")) return; cracks++; Add(glassWaiting, Mark_.Crack, Screen_(x > 9 ? Rng.Range(-.6f, .6f) * Half.x : x, Rng.Range(.3f, .75f)), Vector3.up, Rng.Range(.26f, .46f)); }

        // Everything that happened since the last look goes on in one go, at most ten times a second.
        void PaintNow()
        {
            if (wipeAt > 0 && Time.time > wipeAt) { wipeAt = -1; bloodied = 0; if (driven && !broken.Contains("glassF")) { var w = Screen_(0, 0); Add(glassWaiting, Mark_.Wipe, new Vector3(-Half.x * .55f, w.y, Half.x * .80f), Vector3.up, .46f); } }
            if (waiting.Count + glassWaiting.Count == 0 || Time.time < paintAt || !detail) return; paintAt = Time.time + .1f; if (!Brush()) { waiting.Clear(); glassWaiting.Clear(); return; }
            if (waiting.Count > 0) { if (!colour) Own(); Splashes(waiting); Draw(colour, 0); Draw(mask, 1); waiting.Clear(); }
            if (glassWaiting.Count > 0) { if (!broken.Contains("glassF") && (pane || OwnPane())) { Splashes(glassWaiting); DrawPane(); } glassWaiting.Clear(); }
        }
        // The copies are made while the engine is being started, not in the middle of the first blow.
        void Prepare() { if (!Brush()) return; if (!colour) Own(); if (!pane) OwnPane(); }
        // Shows itself in every state it can be in, a frame each. For the loading page only.
        public System.Collections.IEnumerator Rehearse()
        {
            lights = hazards = driven = true; braking = hand = true; Prepare(); yield return null; var s = Soften(); while (s.MoveNext()) yield return null; var nose = at + Heading * Half.z + Vector3.up * .8f; speed = 1;
            foreach (Mark_ m in System.Enum.GetValues(typeof(Mark_))) { Paint(m == Mark_.Crack || m == Mark_.Wipe ? Mark_.Blood : m, nose, -Heading, .3f); Add(glassWaiting, m, Screen_(0, .5f), Vector3.up, .4f); paintAt = 0; Pose(.016f); yield return null; }
            Dent(nose, -Heading, 6); Fx.Sparks(nose, Vector3.up, 12); foreach (Puff p in System.Enum.GetValues(typeof(Puff))) FxDust.Emit(p, nose + Vector3.up, Vector3.up, .4f, .5f, Color.gray); stage = 3; fire = Fire(Nose, .75f); for (int i = 0; i < 4; i++) { smokeAt = 0; Pose(.016f); yield return null; }
            Loops(); yield return null; Silence(); part["glassF"].gameObject.SetActive(false); Detail(false); yield return null; Dark(); driven = false;
        }
        static bool Brush() { if (brush) return true; var s = Resources.Load<Shader>("Drive/CarPaint"); if (!s || !s.isSupported) return false; brush = new Material(s); cb = new CommandBuffer { name = "car marks" }; return true; }
        static void Splashes(List<Splash> l) { for (int i = 0; i < l.Count; i++) { ats[i] = l[i].at; ways[i] = l[i].way; } brush.SetVectorArray(AtId, ats); brush.SetVectorArray(WayId, ways); brush.SetFloat(CountId, l.Count); }

        static RenderTexture Sheet_(int w, int h, bool srgb) { var t = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear) { useMipMap = true, autoGenerateMips = false, anisoLevel = 8, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.Create(); return t; }
        void Own()
        {
            Material rest = null; foreach (var r in shown) if (r) foreach (var m in r.sharedMaterials) if (m && m.name.EndsWith("_rest")) rest = m; if (!rest) return; colour = Sheet_(Fine, Fine, true); mask = Sheet_(Fine, Fine, false); Graphics.Blit(rest.GetTexture(ColourMap), colour); if (rest.HasProperty(MaskMap) && rest.GetTexture(MaskMap)) Graphics.Blit(rest.GetTexture(MaskMap), mask);
            // the paint's colour goes into the picture, so that blood on red paint is still the colour of blood
            if (skin) { cb.Clear(); cb.GetTemporaryRT(Copy, colour.descriptor); cb.CopyTexture(colour, Copy); cb.SetGlobalTexture(Was, Copy); cb.SetGlobalVector(TintId, skin.GetColor(Base).linear); cb.SetRenderTarget(colour); Spread(1, true); cb.ReleaseTemporaryRT(Copy); cb.GenerateMips(colour); Graphics.ExecuteCommandBuffer(cb); skin.SetColor(Base, Color.white); Wear_(skin); }
            ownRest = new Material(rest); Wear_(ownRest); foreach (var r in shown) { if (!r) continue; var ms = r.sharedMaterials; bool any = false; for (int i = 0; i < ms.Length; i++) if (ms[i] == rest) { ms[i] = ownRest; any = true; } if (any) r.sharedMaterials = ms; }
        }
        void Wear_(Material m) { m.SetTexture(ColourMap, colour); if (m.HasProperty(MaskMap)) m.SetTexture(MaskMap, mask); }
        // Drawn a little shifted to four sides first: the picture must run past the edge of every panel, or the seams stay pale.
        void Spread(int pass, bool paintOnly) { const float o = 2.2f / Fine; for (int i = 0; i < 5; i++) { cb.SetGlobalVector(Fit, new Vector4(1, 1, i == 4 ? 0 : i % 2 == 0 ? o : -o, i == 4 ? 0 : i < 2 ? o : -o)); foreach (var r in shown) Parts(r, pass, paintOnly); } }
        void Parts(Renderer r, int pass, bool paintOnly)
        {
            if (!r || r.name.StartsWith("glass") || r.name == "lens" || r.name.StartsWith("wheel") || r.name == "helm") return; var mesh = r.GetComponent<MeshFilter>().sharedMesh; cb.SetGlobalMatrix(ToCar, transform.worldToLocalMatrix * r.transform.localToWorldMatrix); var ms = r.sharedMaterials;
            for (int i = 0; i < mesh.subMeshCount && i < ms.Length; i++) if (!paintOnly || ms[i] == skin) cb.DrawMesh(mesh, Matrix4x4.identity, brush, i, pass);
        }
        void Draw(RenderTexture t, float kind)
        {
            if (!t) return; cb.Clear(); cb.GetTemporaryRT(Copy, t.descriptor); cb.CopyTexture(t, Copy); cb.SetGlobalTexture(Was, Copy); cb.SetGlobalFloat(KindId, kind); cb.SetRenderTarget(t); Spread(0, false); cb.ReleaseTemporaryRT(Copy); cb.GenerateMips(t); Graphics.ExecuteCommandBuffer(cb);
        }
        bool OwnPane()
        {
            if (!part.TryGetValue("glassF", out var r)) return false; var mesh = r.GetComponent<MeshFilter>().sharedMesh; var uv = mesh.uv; if (uv.Length == 0) return false; Vector2 a = uv[0], b = uv[0]; foreach (var u in uv) { a = Vector2.Min(a, u); b = Vector2.Max(b, u); } var s = b - a; paneFit = new Vector4(1 / s.x, 1 / s.y, -a.x / s.x, -a.y / s.y);
            pane = Sheet_(1024, 1024, true); var from = r.sharedMaterial; var c = from.GetColor(Base); cb.Clear(); cb.SetRenderTarget(pane); cb.ClearRenderTarget(false, true, c.linear); cb.GenerateMips(pane); Graphics.ExecuteCommandBuffer(cb); ownPane = new Material(from) { name = "vitre_auto" }; ownPane.SetColor(Base, Color.white); ownPane.SetTexture(ColourMap, pane); ownPane.SetTextureScale(ColourMap, new Vector2(paneFit.x, paneFit.y)); ownPane.SetTextureOffset(ColourMap, new Vector2(paneFit.z, paneFit.w)); r.sharedMaterial = ownPane; return true;
        }
        void DrawPane()
        {
            var r = part["glassF"]; cb.Clear(); cb.GetTemporaryRT(Copy, pane.descriptor); cb.CopyTexture(pane, Copy); cb.SetGlobalTexture(Was, Copy); cb.SetGlobalFloat(KindId, 2); cb.SetGlobalVector(Fit, paneFit); cb.SetGlobalMatrix(ToCar, transform.worldToLocalMatrix * r.transform.localToWorldMatrix); cb.SetRenderTarget(pane); cb.DrawMesh(r.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.identity, brush, 0, 0); cb.ReleaseTemporaryRT(Copy); cb.GenerateMips(pane); Graphics.ExecuteCommandBuffer(cb);
        }
        void Unpaint() { foreach (var t in new[] { colour, mask, pane }) if (t) { t.Release(); Destroy(t); } if (ownRest) Destroy(ownRest); if (ownPane) Destroy(ownPane); if (skin) Destroy(skin); foreach (var m in glow.Values) if (m) Destroy(m); foreach (var s in sheets.Values) if (s.mesh) Destroy(s.mesh); }
    }
}

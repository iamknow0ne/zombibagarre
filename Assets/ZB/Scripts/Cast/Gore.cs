using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZB.Cast
{
    // Stumps, thrown limbs and torn lumps. All pooled, all on the cast's own shader.
    public static class Gore
    {
        const int MaxPieces = 22, MaxLumps = 40;
        static Mesh stump, stumpClean; static readonly Mesh[] lumps = new Mesh[3]; static readonly Stack<GameObject> stumpPool = new Stack<GameObject>();
        static readonly List<Piece> pieces = new List<Piece>(); static readonly List<Rigidbody> lumpPool = new List<Rigidbody>(); static int nextPiece, nextLump; static Material[] lumpMat;

        class Piece { public Transform root; public Transform[] bones; public SkinnedMeshRenderer skin; public Material[] mats; public string set; public Rigidbody rb; public CapsuleCollider c; public int row; public GameObject cap; }

        public static void Warm() { Meshes(); for (int i = 0; i < 24; i++) Return(NewStump()); while (pieces.Count < 10) pieces.Add(NewPiece()); Lumps(); }

        // ---- the raw end left on the body ----
        public static GameObject Stump(Transform bone, Vector3 at, Vector3 dir, float r, Material[] mats, bool clean)
        {
            Meshes(); var g = stumpPool.Count > 0 ? stumpPool.Pop() : NewStump(); if (!g) g = NewStump(); g.SetActive(true); var t = g.transform; t.SetParent(bone, false); t.localPosition = at - dir * r * .12f;
            t.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0, Random.value * 360, 0); t.localScale = new Vector3(r * 1.02f, r * (clean ? .8f : 1), r * 1.02f); g.GetComponent<MeshFilter>().sharedMesh = clean ? stumpClean : stump; g.GetComponent<MeshRenderer>().sharedMaterial = lumpMat[0]; return g;
        }
        public static void Return(GameObject g) { if (!g) return; g.transform.SetParent(Home(), false); g.SetActive(false); stumpPool.Push(g); }
        static GameObject NewStump() { Meshes(); var g = new GameObject("stump"); g.AddComponent<MeshFilter>().sharedMesh = stump; g.AddComponent<MeshRenderer>(); g.transform.SetParent(Home(), false); return g; }

        static Transform home; static Transform Home() { if (!home) { home = new GameObject("cast gore").transform; if (Application.isPlaying) Object.DontDestroyOnLoad(home.gameObject); } return home; }

        // ---- the part that flies off: the same dressed mesh, showing only what is past the cut ----
        public static void Throw(Person who, Limb limb, int bone, int next, int cut, Vector3 restAt, Vector3 restDir, float r, in Hit h)
        {
            bool burst = limb == Limb.Head && h.type != Dmg.Blade && h.type != Dmg.Frost; var at = who.bones[bone].TransformPoint(Quaternion.Inverse(who.look.bind[bone]) * (restAt - who.look.joints[bone]));
            if (h.type == Dmg.Blast || burst) Splatter(at + (burst ? Vector3.up * .1f : Vector3.zero), h.dir, burst ? 9 : 5, burst ? 1 : .8f); else Splatter(at, h.dir, 2, .5f);
            if (burst) return;
            if (pieces.Count < MaxPieces) { pieces.Add(NewPiece()); nextPiece = pieces.Count - 1; }
            var p = pieces[nextPiece++ % pieces.Count]; Dress(p, who, cut); p.root.gameObject.SetActive(true);
            p.root.SetPositionAndRotation(who.bones[bone].position, who.bones[bone].rotation); p.root.localScale = who.transform.localScale;
            for (int i = 0; i < Rig.Count; i++) p.bones[i].SetPositionAndRotation(who.bones[i].position, who.bones[i].rotation);
            Vector3 a = who.bones[next].position, tip = limb == Limb.Head ? a + who.bones[next].up * .12f : limb == Limb.ForearmL || limb == Limb.ForearmR ? a + (a - who.bones[bone].position) * .5f : Tip(who, limb, a);
            var la = p.root.InverseTransformPoint(limb == Limb.Head ? a : Vector3.Lerp(who.bones[bone].position, a, .3f)); var lb = p.root.InverseTransformPoint(tip); var d = lb - la; p.c.transform.localPosition = (la + lb) / 2; p.c.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d); p.c.radius = limb == Limb.Head ? .095f : r * .8f; p.c.height = d.magnitude + p.c.radius;
            if (p.cap) Return(p.cap); p.cap = Stump(p.bones[bone], Quaternion.Inverse(who.look.bind[bone]) * (restAt - who.look.joints[bone]), Quaternion.Inverse(who.look.bind[bone]) * -restDir, r, p.mats, h.type == Dmg.Blade);
            p.rb.isKinematic = false; p.rb.mass = limb == Limb.Head ? 5 : 4; p.rb.linearVelocity = Vector3.ClampMagnitude(who.speed * .5f + h.dir.normalized * Mathf.Clamp(h.force * .035f, 1.2f, h.type == Dmg.Blast ? 7 : 4) + Vector3.up * Random.Range(1.2f, 2.4f), h.type == Dmg.Blast ? 9 : 5); p.rb.angularVelocity = Random.insideUnitSphere * 11;
        }
        static Vector3 Tip(Person w, Limb l, Vector3 a) { int b = l == Limb.ArmL ? Rig.L + Rig.Hand : l == Limb.ArmR ? Rig.R + Rig.Hand : l == Limb.ThighL || l == Limb.ShinL ? Rig.FootL : Rig.FootR; return w.bones[b].position; }

        static void Dress(Piece p, Person who, int cut)
        {
            if (p.set != who.look.set) { if (p.mats != null) foreach (var m in p.mats) Object.Destroy(m); p.mats = Wardrobe.Dress(who.look.set, p.row, 1); p.set = who.look.set; }
            Wardrobe.Assign(p.mats, p.row, cut + 1); for (int i = 0; i < Rows.Width; i++) Rows.Set(p.row, i, Rows.Get(who.row, i)); p.skin.sharedMesh = who.look.mesh; p.skin.sharedMaterials = Wardrobe.Fit(who.look.mesh, p.mats);
            if (who.look.joints.Length > Rig.Count) p.skin.bones = Padded(p, who.look.joints.Length);
        }
        static Transform[] Padded(Piece p, int n) { var b = new Transform[n]; for (int i = 0; i < n; i++) b[i] = p.bones[Mathf.Min(i, Rig.Count - 1)]; return b; }

        static Piece NewPiece()
        {
            var g = new GameObject("severed"); g.transform.SetParent(Home(), false); g.SetActive(false); var p = new Piece { root = g.transform, row = Rows.Take(), bones = new Transform[Rig.Count] };
            p.rb = g.AddComponent<Rigidbody>(); p.rb.isKinematic = true; p.rb.angularDamping = 1.2f; p.rb.linearDamping = .25f; p.rb.excludeLayers = 1 << Layer.Actor | 1 << Layer.Limb; var cg = new GameObject("hull") { layer = Layer.Debris }; cg.transform.SetParent(g.transform, false); p.c = cg.AddComponent<CapsuleCollider>();
            for (int i = 0; i < Rig.Count; i++) { p.bones[i] = new GameObject(Rig.Names[i]).transform; p.bones[i].SetParent(g.transform, false); }
            var s = new GameObject("skin"); s.transform.SetParent(g.transform, false); p.skin = s.AddComponent<SkinnedMeshRenderer>(); p.skin.bones = p.bones; p.skin.rootBone = g.transform; p.skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 1.6f); p.skin.quality = SkinQuality.Bone2; return p;
        }

        // ---- lumps ----
        public static void Splatter(Vector3 at, Vector3 dir, int n, float size)
        {
            Lumps(); for (int i = 0; i < n; i++)
            {
                var b = lumpPool[nextLump++ % lumpPool.Count]; b.gameObject.SetActive(true); b.transform.SetPositionAndRotation(at + Random.insideUnitSphere * .07f, Random.rotation); float s = Random.Range(.018f, .045f) * size; b.transform.localScale = new Vector3(s * Random.Range(.7f, 1.5f), s * Random.Range(.4f, .9f), s);
                b.isKinematic = false; b.linearVelocity = Vector3.ClampMagnitude(dir.normalized * Random.Range(1f, 4f) + Random.insideUnitSphere * 2 + Vector3.up * Random.Range(.8f, 2.4f), 5); b.angularVelocity = Random.insideUnitSphere * 15;
            }
        }
        static void Lumps()
        {
            Meshes(); if (lumpPool.Count > 0 && lumpPool[0]) return; lumpPool.Clear();
            for (int i = 0; i < MaxLumps; i++)
            {
                var g = new GameObject("lump") { layer = Layer.Debris }; g.transform.SetParent(Home(), false); g.AddComponent<MeshFilter>().sharedMesh = lumps[i % 3]; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = lumpMat[0]; var c = g.AddComponent<SphereCollider>(); c.radius = .7f;
                var b = g.AddComponent<Rigidbody>(); b.mass = .3f; b.linearDamping = .3f; b.angularDamping = 1.5f; b.excludeLayers = 1 << Layer.Actor | 1 << Layer.Limb; b.isKinematic = true; g.SetActive(false); lumpPool.Add(b);
            }
        }

        // ---- shapes ----
        static void Meshes()
        {
            if (stump && lumpMat != null && lumpMat[0]) return; int row = Rows.Take(); Rows.Clear(row); Rows.Set(row, 2, new Vector4(0, 1, 0, 0)); lumpMat = Wardrobe.Dress("foe", row);
            stump = EndMesh(1, 11); stumpClean = EndMesh(.12f, 12); for (int i = 0; i < 3; i++) lumps[i] = LumpMesh(20 + i);
        }

        // a ragged dome of meat, radius 1, facing +Y, with the broken bone standing out of it
        static Mesh EndMesh(float rough, int seed)
        {
            var r = new System.Random(seed); float R() { return (float)r.NextDouble() * 2 - 1; } const int A = 22, K = 5; var v = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>(); var meat = new Color32(128, 128, 128, 0); var bone = new Color32(0, 0, 0, 0);
            void Tube(float[] rad, float[] hgt, Color32 col, float jr, float jh)
            {
                int b = v.Count; for (int k = 0; k < rad.Length; k++) for (int a = 0; a <= A; a++) { float f = a % A * Mathf.PI * 2 / A; var rr = new System.Random(seed * 977 + k * 61 + a % A); float x = rad[k] * (1 + jr * ((float)rr.NextDouble() * 2 - 1)); v.Add(new Vector3(Mathf.Cos(f) * x, hgt[k] + jh * ((float)rr.NextDouble() * 2 - 1), Mathf.Sin(f) * x)); c.Add(col); }
                for (int k = 0; k + 1 < rad.Length; k++) for (int a = 0; a < A; a++) { int i = b + k * (A + 1) + a, j = i + A + 1; t.AddRange(new[] { i, j, i + 1, i + 1, j, j + 1 }); }
            }
            var ra = new float[K + 2]; var ha = new float[K + 2]; for (int k = 0; k < K + 2; k++) { ra[k] = 1.03f - k / (K + 1f); ha[k] = k == 0 ? -.35f : (.04f + .16f * rough * Mathf.Sin(k * 1.9f)); }
            Tube(ra, ha, meat, .10f * rough, .13f * rough); float bh = Mathf.Lerp(.06f, .55f, rough); Tube(new[] { .27f, .25f, .23f, .12f, .10f, .001f }, new[] { 0f, bh * .6f, bh, bh * .96f, bh * .55f, bh * .5f }, bone, .10f * rough + .03f, .13f * rough);
            return Finish(v, c, t, .06f);
        }
        static Mesh LumpMesh(int seed)
        {
            var r = new System.Random(seed); var v = new List<Vector3>(); var t = new List<int>(); const int U = 9, V = 6; var off = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()) * 9;
            for (int j = 0; j <= V; j++) for (int i = 0; i <= U; i++) { float a = i % U * Mathf.PI * 2 / U, b = j * Mathf.PI / V; var d = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); v.Add(d * (.75f + .7f * (Mathf.PerlinNoise(d.x * 1.7f + off.x, d.y * 1.7f + d.z + off.y) - .3f))); }
            for (int j = 0; j < V; j++) for (int i = 0; i < U; i++) { int a = j * (U + 1) + i, b = a + U + 1; t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
            var c = new List<Color32>(); for (int i = 0; i < v.Count; i++) c.Add(new Color32((byte)(seed == 21 ? 0 : 128), 128, 128, 0)); return Finish(v, c, t, .05f);
        }
        static Mesh Finish(List<Vector3> v, List<Color32> c, List<int> t, float size)
        {
            var m = new Mesh { hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); var a = new List<Vector4>(); var b = new List<Vector4>(); var d = new List<Vector4>();
            foreach (var p in v) { a.Add(new Vector4(p.x, p.z, -1, 0)); b.Add(new Vector4(p.x * size, p.y * size, p.z * size, 0)); d.Add(new Vector4(1, 1, 1, 7)); }
            m.SetUVs(0, a); m.SetUVs(1, b); m.SetUVs(2, d); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}

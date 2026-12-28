using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Turns the files Blender wrote (Art/Arms/Mesh, Art/Arms/Tex) into materials and prefabs in Resources/Arms.
//   ZB.Ed.ArmsImport.All()  or  ZB.Ed.ArmsImport.One("carbine")
namespace ZB.Ed
{
    public static class ArmsImport
    {
        const string Art = "Assets/ZB/Art/Arms/", Res = "Assets/ZB/Resources/Arms/";

        [MenuItem("ZB/Arms/Rebuild weapon prefabs")]
        public static string All()
        {
            var made = new List<string>();
            foreach (var f in Directory.GetFiles(Art + "Mesh", "*.fbx")) made.Add(One(Path.GetFileNameWithoutExtension(f)));
            AssetDatabase.SaveAssets(); return string.Join(" ", made);
        }

        static Material Mat(string path, System.Action<Material> set)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool fresh = !m;
            if (fresh) m = new Material(Shader.Find("HDRP/Lit"));
            set(m); HDMaterial.ValidateMaterial(m); if (fresh) AssetDatabase.CreateAsset(m, path); EditorUtility.SetDirty(m); return m;
        }
        static Texture2D Tex(string id, string k) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Tex/" + id + "_" + k + ".png"); }

        static Material Body(string id, bool hot)
        {
            return Mat(Art + "M/" + id + (hot ? "_hot" : "") + ".mat", m =>
            {
                m.SetTexture("_BaseColorMap", Tex(id, "d")); m.SetTexture("_NormalMap", Tex(id, "n")); m.SetTexture("_MaskMap", Tex(id, "k")); m.SetColor("_BaseColor", Color.white); m.SetFloat("_NormalScale", 1.1f);
                m.SetFloat("_Metallic", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
                m.SetFloat("_EnableGeometricSpecularAA", 1); m.SetFloat("_SpecularAAScreenSpaceVariance", .08f); m.SetFloat("_SpecularAAThreshold", .15f);
                // glow is written as a screen brightness, not a real-world one, so it reads the same whatever the exposure
                m.SetFloat("_EmissiveExposureWeight", 0); m.SetFloat("_UseEmissiveIntensity", 0); var g = Tex(id, "g");
                m.SetTexture("_EmissiveColorMap", hot ? null : g); m.SetColor("_EmissiveColor", !hot && g ? Color.white * 2.2f : Color.black); m.enableInstancing = true;
            });
        }
        static Material Clear(string name, Color c, float smooth, float alpha, bool coat) => Mat(Art + "M/" + name + ".mat", m =>
        {
            m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha)); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0);
            m.SetFloat("_DoubleSidedEnable", 0); m.SetFloat("_CoatMask", coat ? 1 : 0); m.SetFloat("_TransparentZWrite", 0); m.SetFloat("_ReceivesSSRTransparent", 0);
        });
        static Material Lens() => Mat(Art + "M/lens.mat", m =>
        {
            // coated optics: a dark mirror with a tinted sheen
            m.SetFloat("_MaterialID", 4); m.SetColor("_BaseColor", new Color(.006f, .008f, .012f)); m.SetColor("_SpecularColor", new Color(.10f, .16f, .30f)); m.SetFloat("_Smoothness", .95f); m.EnableKeyword("_MATERIAL_FEATURE_SPECULAR_COLOR");
        });

        static Gun.Works WorksOf(string id)
        {
            var w = new Gun.Works();
            switch (id)
            {
                case "carbine": w.load = Gun.Load.Magazine; w.slide = .050f; break;
                case "smg": w.load = Gun.Load.Magazine; w.slide = .046f; w.slideTime = .055f; w.magOut = new Vector3(0, -.26f, -.055f); w.magTilt = Vector3.zero; break;
                case "marksman": w.load = Gun.Load.Magazine; w.boltAction = true; w.magOut = new Vector3(0, -.22f, 0); break;
                case "shotgun": w.load = Gun.Load.Tube; w.pump = .082f; break;
                case "revolver": w.load = Gun.Load.Cylinder; w.turn = 60; break;
                case "launcher": w.load = Gun.Load.Drum; w.turn = 60; break;
                case "flame": w.load = Gun.Load.Magazine; w.magOut = new Vector3(-.04f, -.10f, -.34f); w.magTilt = new Vector3(18, 0, 0); break;
                case "arc": w.load = Gun.Load.Magazine; w.magOut = new Vector3(-.03f, -.16f, -.22f); w.magTilt = new Vector3(20, 0, 0); break;
            }
            return w;
        }

        public static string One(string id)
        {
            Directory.CreateDirectory(Art + "M"); Directory.CreateDirectory(Res);
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Mesh/" + id + ".fbx"); if (!src) return id + " missing";
            Material body = Body(id, false), hot = Body(id, true), lens = Lens(), glass = Clear("glass", new Color(.75f, .85f, .9f), .96f, .10f, true), bottle = Clear("bottle", new Color(.10f, .16f, .05f), .95f, .55f, true);
            var root = new GameObject(id); var gun = root.AddComponent<Gun>(); gun.id = id; gun.works = WorksOf(id);
            gun.melee = Armoury.Melee(id); gun.oneHand = id == "revolver" || id == "smg" || id == "dual" || id == "katana" || System.Array.IndexOf(Armoury.Thrown, id) >= 0;
            var made = Object.Instantiate(src); var kids = new List<Transform>(); foreach (var t in made.GetComponentsInChildren<Transform>()) if (t != made.transform) kids.Add(t);
            var joints = new Dictionary<string, Transform>();
            foreach (var t in kids)
            {
                if (t.name[0] == '+') { var p = new GameObject(t.name.Substring(1)).transform; p.SetParent(root.transform, false); p.SetPositionAndRotation(t.position, t.rotation); Point(gun, p); continue; }
                var mf = t.GetComponent<MeshFilter>(); if (!mf) continue;
                bool far = t.name.EndsWith("~"); var k = t.name.TrimEnd('~').Split('@'); string group = k[0], tiers = k.Length > 1 ? k[1] : "0123", see = k.Length > 2 ? k[2] : "";
                Transform into = root.transform;
                if (group != "body" && group != "heat" && !joints.TryGetValue(group, out into)) { into = joints[group] = new GameObject("j_" + group).transform; into.SetParent(root.transform, false); into.position = t.position; }
                var g = new GameObject(t.name); g.transform.SetParent(into, false); g.transform.SetPositionAndRotation(t.position, t.rotation); g.transform.localScale = t.lossyScale; g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = see == "lens" ? lens : see == "glass" ? glass : see == "bottle" ? bottle : group == "heat" ? hot : body; r.shadowCastingMode = see == "" ? ShadowCastingMode.On : ShadowCastingMode.Off;
                gun.parts.Add(new Gun.Part { group = group, tiers = tiers, see = see, far = far, mesh = r });
            }
            Object.DestroyImmediate(made); PrefabUtility.SaveAsPrefabAsset(root, Res + id + ".prefab"); Object.DestroyImmediate(root); return id;
        }

        static void Point(Gun g, Transform p)
        {
            switch (p.name)
            {
                case "muzzle": g.muzzle = p; break; case "eject": g.eject = p; break; case "gripL": g.gripL = p; break; case "sight": g.sight = p; break; case "magazine": g.magazine = p; break;
                case "tipA": g.tipA = p; break; case "tipB": g.tipB = p; break; case "light": g.light1 = p; break; case "pilot": g.pilot = p; break;
            }
        }
    }
}

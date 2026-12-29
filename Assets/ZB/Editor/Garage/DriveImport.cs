using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Turns what the workshop wrote (Art/Drive/Mesh, Art/Drive/Tex) into materials and prefabs in Resources/Drive.
//   ZB.Ed.DriveImport.All()  or  ZB.Ed.DriveImport.One("saloon")
// A prefab holds every part under its own name (shell, doorL, hood, lampH...), four wheels, and "far": the whole car as one light mesh, for cars that only stand there.
namespace ZB.Ed
{
    public static class DriveImport
    {
        const string Art = "Assets/ZB/Art/Drive/", Res = "Assets/ZB/Resources/Drive/";

        [MenuItem("ZB/Vehicles/Rebuild prefabs")]
        public static string All()
        {
            var made = new List<string>(); foreach (var f in Directory.GetFiles(Art + "Mesh", "*.fbx")) made.Add(One(Path.GetFileNameWithoutExtension(f)));
            AssetDatabase.SaveAssets(); return string.Join(" ", made);
        }

        static Material Mat(string name, System.Action<Material> set)
        {
            string path = Art + "M/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); bool fresh = !m;
            if (fresh) m = new Material(Shader.Find("HDRP/Lit"));
            set(m); HDMaterial.ValidateMaterial(m); if (fresh) AssetDatabase.CreateAsset(m, path); EditorUtility.SetDirty(m); return m;
        }
        static Texture2D Tex(string id, string k) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Tex/" + id + "_" + k + ".png"); }

        // One atlas for the whole car. The paint is a second material only so that it can take a colour and a coat of varnish.
        static Material Skin(string id, bool paint) => Mat(id + (paint ? "_paint" : "_rest"), m =>
        {
            m.SetTexture("_BaseColorMap", Tex(id, "d")); m.SetTexture("_NormalMap", Tex(id, "n")); m.SetTexture("_MaskMap", Tex(id, "k")); m.SetColor("_BaseColor", Color.white); m.SetFloat("_NormalScale", 1);
            m.SetFloat("_Metallic", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            m.SetFloat("_CoatMask", paint ? .55f : 0); m.SetFloat("_EnableGeometricSpecularAA", 1); m.SetFloat("_SpecularAAScreenSpaceVariance", .1f); m.SetFloat("_SpecularAAThreshold", .2f); m.enableInstancing = true;
        });
        // The lamps: the same atlas, able to glow in the colour of their own glass.
        static Material Lamp(string id) => Mat(id + "_lamp", m =>
        {
            m.CopyPropertiesFromMaterial(Skin(id, false)); m.SetFloat("_EmissiveExposureWeight", 0); m.SetFloat("_UseEmissiveIntensity", 0); m.SetFloat("_AlbedoAffectEmissive", 1); m.SetColor("_EmissiveColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });
        static Material Clear(string name, Color c, float alpha, bool both) => Mat(name, m =>
        {
            m.SetFloat("_SurfaceType", 1); m.SetFloat("_BlendMode", 0); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1); m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha)); m.SetFloat("_Smoothness", .94f); m.SetFloat("_Metallic", 0);
            m.SetFloat("_CoatMask", 1); m.SetFloat("_TransparentZWrite", 0); m.SetFloat("_ReceivesSSRTransparent", 0); m.SetFloat("_DoubleSidedEnable", both ? 1 : 0);
        });

        public static string One(string id)
        {
            Directory.CreateDirectory(Art + "M"); Directory.CreateDirectory(Res); var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Mesh/" + id + ".fbx"); if (!src) return id + " missing";
            Material paint = Skin(id, true), rest = Skin(id, false), lamp = Lamp(id), glass = Clear("vitre_auto", new Color(.10f, .13f, .13f), .30f, false), lens = Clear("car_lens", new Color(.75f, .80f, .82f), .10f, false);
            var info = JsonUtility.FromJson<ZB.Play.CarInfo>(File.ReadAllText(Res + id + ".json")); var root = new GameObject(id); var made = Object.Instantiate(src);
            foreach (var mf in made.GetComponentsInChildren<MeshFilter>())
            {
                string n = mf.name; var mats = new List<Material>();
                foreach (var m in mf.GetComponent<MeshRenderer>().sharedMaterials) { string k = m ? m.name : ""; mats.Add(k.Contains("glass") ? glass : k.Contains("lens") ? lens : n.StartsWith("lamp") || n == "beacon" ? lamp : k.Contains("paint") ? paint : rest); }
                if (n != "wheel") { Part(root.transform, n, mf, mats, mf.transform.position, Quaternion.identity); continue; }
                for (int i = 0; i < 4; i++) Part(root.transform, "wheel" + i, mf, mats, new Vector3(i % 2 == 0 ? -info.track : info.track, info.R, i < 2 ? info.zf : info.zr), Quaternion.Euler(0, i % 2 == 0 ? 180 : 0, 0));
            }
            Object.DestroyImmediate(made); PrefabUtility.SaveAsPrefabAsset(root, Res + id + ".prefab"); Object.DestroyImmediate(root); return id;
        }
        static void Part(Transform root, string name, MeshFilter mf, List<Material> mats, Vector3 at, Quaternion q)
        {
            var g = new GameObject(name); g.transform.SetParent(root, false); g.transform.localPosition = at; g.transform.localRotation = q * mf.transform.rotation; g.transform.localScale = mf.transform.lossyScale;
            g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); bool see = name.StartsWith("glass") || name == "lens"; r.shadowCastingMode = see || name == "helm" ? ShadowCastingMode.Off : ShadowCastingMode.On; if (name == "far") g.SetActive(false);
        }
    }
}

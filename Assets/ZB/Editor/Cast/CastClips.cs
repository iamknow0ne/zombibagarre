using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ZB.Cast.Ed
{
    // Plays the store packs' humanoid clips on our own skeleton and writes the poses down for Tools/Cast/motion_bake.py.
    public static class CastClips
    {
        const string Out = "Tools/dl/clips/";

        static readonly (HumanBodyBones h, string b)[] Map = Build().ToArray();
        static IEnumerable<(HumanBodyBones, string)> Build()
        {
            yield return (HumanBodyBones.Hips, "hips"); yield return (HumanBodyBones.Spine, "spine"); yield return (HumanBodyBones.Chest, "chest");
            yield return (HumanBodyBones.UpperChest, "upper"); yield return (HumanBodyBones.Neck, "neck"); yield return (HumanBodyBones.Head, "head");
            foreach (var (s, n) in new[] { ("L", "Left"), ("R", "Right") })
            {
                HumanBodyBones H(string k) { return (HumanBodyBones)System.Enum.Parse(typeof(HumanBodyBones), n + k); }
                yield return (H("Shoulder"), "clav" + s); yield return (H("UpperArm"), "arm" + s); yield return (H("LowerArm"), "fore" + s); yield return (H("Hand"), "hand" + s);
                foreach (var (f, g) in new[] { ("thumb", "Thumb"), ("index", "Index"), ("mid", "Middle"), ("ring", "Ring"), ("pinky", "Little") })
                { yield return (H(g + "Proximal"), f + "1" + s); yield return (H(g + "Intermediate"), f + "2" + s); yield return (H(g + "Distal"), f + "3" + s); }
                yield return (H("UpperLeg"), "thigh" + s); yield return (H("LowerLeg"), "shin" + s); yield return (H("Foot"), "foot" + s); yield return (H("Toes"), "toe" + s);
            }
        }

        // an average adult, T-pose, feet at 0
        static Vector3 Joint(string n)
        {
            float x = n.EndsWith("L") && n != "L" ? -1 : 1; string k = n.TrimEnd('L', 'R');
            switch (k)
            {
                case "hips": return new Vector3(0, .95f, 0); case "spine": return new Vector3(0, 1.05f, 0); case "chest": return new Vector3(0, 1.17f, 0);
                case "upper": return new Vector3(0, 1.30f, -.01f); case "neck": return new Vector3(0, 1.48f, -.01f); case "head": return new Vector3(0, 1.58f, .01f);
                case "jaw": return new Vector3(0, 1.6f, .03f); case "eye": return new Vector3(.03f * x, 1.65f, .08f);
                case "clav": return new Vector3(.03f * x, 1.42f, 0); case "arm": case "armT": return new Vector3(.17f * x, 1.42f, -.02f);
                case "fore": return new Vector3(.45f * x, 1.42f, -.02f); case "foreT": return new Vector3(.58f * x, 1.42f, -.02f); case "hand": return new Vector3(.71f * x, 1.42f, -.02f);
                case "thigh": return new Vector3(.095f * x, .91f, 0); case "shin": return new Vector3(.095f * x, .50f, 0); case "foot": return new Vector3(.095f * x, .085f, -.03f); case "toe": return new Vector3(.095f * x, .03f, .10f);
            }
            int i = k[k.Length - 1] - '1'; k = k.Substring(0, k.Length - 1); int f = System.Array.IndexOf(new[] { "index", "mid", "ring", "pinky" }, k);
            if (k == "thumb") return new Vector3((.735f + .035f * i) * x, 1.405f - (i > 0 ? .015f : 0), .015f + (i > 0 ? .015f : 0));
            return new Vector3((.80f + .035f * i) * x, 1.42f, .01f - .02f * f);
        }

        public static GameObject Dummy()
        {
            var root = new GameObject("dummy"); var T = new Transform[Rig.Count]; var sk = new List<SkeletonBone> { new SkeletonBone { name = "dummy", rotation = Quaternion.identity, scale = Vector3.one } };
            for (int i = 0; i < Rig.Count; i++)
            {
                T[i] = new GameObject(Rig.Names[i]).transform; T[i].SetParent(Rig.Parent[i] < 0 ? root.transform : T[Rig.Parent[i]], false); T[i].position = Joint(Rig.Names[i]);
                sk.Add(new SkeletonBone { name = Rig.Names[i], position = T[i].localPosition, rotation = Quaternion.identity, scale = Vector3.one });
            }
            var d = new HumanDescription
            {
                skeleton = sk.ToArray(), upperArmTwist = 0, lowerArmTwist = 0, upperLegTwist = 0, lowerLegTwist = 0, armStretch = .02f, legStretch = .02f,
                human = Map.Select(m => new HumanBone { boneName = m.b, humanName = HumanTrait.BoneName[(int)m.h], limit = new HumanLimit { useDefaultValues = true } }).ToArray()
            };
            var a = root.AddComponent<Animator>(); a.avatar = AvatarBuilder.BuildHumanAvatar(root, d); a.applyRootMotion = true;
            if (!a.avatar.isValid) Debug.LogError("cast dummy avatar is not valid");
            return root;
        }

        public static string Export()
        {
            Directory.CreateDirectory(Out); var g = Dummy(); var t = Rig.Names.Select(n => g.GetComponentsInChildren<Transform>().First(x => x.name == n)).ToArray(); int k = 0;
            var dirs = new[] { "Assets/ThirdParty/DoubleL/FBX Unity", "Assets/ThirdParty/Kevin Iglesias/Human Animations/Animations", "Assets/ThirdParty/Zombie/Animations", "Assets/ZB/Art/Cast/Clips" }.Where(AssetDatabase.IsValidFolder).ToArray();
            foreach (var p in AssetDatabase.FindAssets("t:AnimationClip", dirs).Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                if (p.Contains("Ladder") || p.Contains("Dialogue") || p.Contains("Bow") || p.EndsWith(".anim")) continue;
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                {
                    if (c.name.StartsWith("__") || !c.humanMotion) continue;
                    int n = Mathf.Max(2, Mathf.RoundToInt(c.length * 30) + 1); string name = Path.GetFileNameWithoutExtension(p); if (p.Contains("Clips/")) name += "_" + c.name;
                    using (var w = new BinaryWriter(File.Create(Out + name.Replace(' ', '_') + ".raw")))
                    {
                        w.Write(n); w.Write(Rig.Count);
                        for (int f = 0; f < n; f++)
                        {
                            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); c.SampleAnimation(g, Mathf.Min(f / 30f, c.length));
                            var h = t[0].position; w.Write(h.x); w.Write(h.y); w.Write(h.z);
                            for (int i = 0; i < Rig.Count; i++) { var q = i == 0 ? t[0].rotation : t[i].localRotation; w.Write(q.x); w.Write(q.y); w.Write(q.z); w.Write(q.w); }
                        }
                    }
                    k++;
                }
            }
            Object.DestroyImmediate(g); return "clips " + k;
        }
    }
}

using UnityEngine;

namespace ZB.Cast
{
    // One dressed body, ready to be worn by a Person. Made by CastImport from Tools/out/*.zbm.
    [PreferBinarySerialization] public class CastLook : ScriptableObject
    {
        public string id, set;          // set = which texture sheets it uses: "foe" or the hero's name
        public string district;         // whose own pictures it needs behind the shared ones; empty for most
        public Mesh mesh;               // submesh 0 solid, submesh 1 hair and other see-through cards
        public Vector3[] joints;        // where our bones sit in the modelled pose, metres
        public Quaternion[] bind;       // how they are turned there, away from the T-pose
        public float height, sole;      // sole: ankle height above the ground
        public float legs;              // thigh + shin, metres
        public string[] extraNames;     // coat tails, braids, straps that swing: after the shared bones
        public int[] extraParents;
        public float jaw;               // how far the mouth hangs open
        public Vector3[] offsets;       // each bone from its parent in the T-pose, filled in at import
        public Vector3[] spots; public byte[] spotLimb;   // a few points of the surface, to find where a bullet really went in

        // The outermost point of this limb along the shot's line.
        public Vector3 Surface(Vector3 p, Vector3 dir, Limb limb)
        {
            float best = 9e9f, near = 9e9f; int bi = -1, ni = -1; byte l = (byte)limb;
            for (int i = 0; i < spots.Length; i++)
            {
                if (spotLimb[i] != l) continue; Vector3 v = spots[i] - p; float a = Vector3.Dot(v, dir), side = (v - dir * a).sqrMagnitude;
                if (side < near) { near = side; ni = i; }
                if (side < .0014f && a < best) { best = a; bi = i; }
            }
            if (bi < 0) bi = ni; return bi < 0 ? p : spots[bi];
        }

        // how thick the body is where a plane cuts it
        public float Girth(Vector3 p, Vector3 dir, float wide)
        {
            float sum = 0; int n = 0; for (int i = 0; i < spots.Length; i++) { Vector3 v = spots[i] - p; float a = Vector3.Dot(v, dir); if (Mathf.Abs(a) > .035f) continue; float r = (v - dir * a).magnitude; if (r < wide) { sum += r; n++; } }
            return n > 2 ? Mathf.Clamp(sum / n, .03f, .14f) : .05f;
        }
    }

}

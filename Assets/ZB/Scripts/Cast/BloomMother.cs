using UnityEngine;

namespace ZB.Cast
{
    // The Bloom Mother. Nothing recorded moves her: every pose starts from the way she was modelled.
    public class BloomMother
    {
        readonly FoeBody b; readonly Vector3 heartAt; float clock;
        public Transform heart;        // the weak point: Limb.Chest belongs to it alone

        public BloomMother(FoeBody body)
        {
            b = body; var l = b.look; heart = Bone("heart"); heartAt = l.joints[System.Array.IndexOf(l.extraNames, "heart") + Rig.Count]; b.skin.localBounds = new Bounds(new Vector3(0, .4f, 0), new Vector3(3.6f, 4, 3.6f));
        }
        Transform Bone(string n) { int i = System.Array.IndexOf(b.look.extraNames, n); return i < 0 ? null : b.bones[Rig.Count + i]; }

        public void Rise() { var s = b.transform.localScale.x; b.height = 2.3f * s; b.radius = .50f * s; b.posing = false; Rest(); Paint(); }

        // as modelled, on her feet
        void Rest()
        {
            var l = b.look; var q = b.transform.rotation; for (int i = 0; i < b.bones.Length; i++) { b.bones[i].localPosition = l.offsets[i]; b.bones[i].rotation = q * l.bind[i]; }
        }

        public void After(float dt) { clock += dt; Paint(); }

        void Paint()
        {
            int row = b.row; float p = .5f + .5f * Mathf.Sin(clock * 5.2f); p = p * p * p; var v = Rows.Get(row, 2); v.x = .5f; v.y = 1.55f; v.w = .5f; Rows.Set(row, 2, v); v = Rows.Get(row, 7); v.w = .4f; Rows.Set(row, 7, v); v = Rows.Get(row, 1); v.w = .02f; Rows.Set(row, 1, v);
            Rows.Set(row, 51, new Vector4(1, .34f, .06f, 1)); Rows.Set(row, 52, new Vector4(heartAt.x, heartAt.y, heartAt.z, .75f + .45f * p)); Rows.Set(row, 53, new Vector4(.30f, 0, 0, 0));
        }
    }
}

using UnityEngine;

// The steel line and its claw, unlit: the town's own materials thin away between the hero and the lens, and by night a lit one would be lost. One thin tube, bent a little while it is slack, tight as soon as it bites.
namespace ZB.Play
{
    public sealed class HookLine
    {
        const int Links = 14, Sides = 5; const float Thick = .017f;
        readonly GameObject g, claw; readonly Mesh mesh; readonly Vector3[] v = new Vector3[(Links + 1) * Sides], n = new Vector3[(Links + 1) * Sides];
        Hero hero; Vector3 at, tip; float slack, life; int state;                    // 0 away, 1 flying, 2 biting, 3 coming back

        sealed class Runner : MonoBehaviour { public HookLine rope; void LateUpdate() { using var part_ = GameDev.Within("hookline late"); rope.Draw(Time.deltaTime); } }

        public HookLine()
        {
            g = new GameObject("hook line"); mesh = new Mesh { name = "hook line" }; mesh.MarkDynamic(); mesh.vertices = v; var t = new int[Links * Sides * 6]; int k = 0;
            for (int i = 0; i < Links; i++) for (int s = 0; s < Sides; s++) { int a = i * Sides + s, b = i * Sides + (s + 1) % Sides, c = a + Sides, d = b + Sides; t[k++] = a; t[k++] = b; t[k++] = c; t[k++] = b; t[k++] = d; t[k++] = c; }
            mesh.triangles = t; g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = Plain.Mat(new Color(.20f, .205f, .21f), true); var own = new MaterialPropertyBlock(); own.SetFloat("_Own", 1); g.GetComponent<MeshRenderer>().SetPropertyBlock(own);      // drawn one by one: the drawer that sorts out hidden things on the card would go by where this mesh was when it was made
            claw = Claw(g.transform); g.AddComponent<Runner>().rope = this; g.SetActive(false);
        }

        // Three bent fingers on a short shank, along +Z.
        static GameObject Claw(Transform parent)
        {
            var c = new GameObject("claw"); c.transform.SetParent(parent, false); void Bar(Vector3 a, Vector3 b, float r)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.Destroy(p.GetComponent<Collider>()); p.GetComponent<MeshRenderer>().sharedMaterial = Plain.Mat(new Color(.10f, .10f, .105f), true); p.transform.SetParent(c.transform, false); p.transform.localPosition = (a + b) / 2; p.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a); p.transform.localScale = new Vector3(r * 2, (b - a).magnitude / 2, r * 2);
            }
            Bar(new Vector3(0, 0, -.16f), new Vector3(0, 0, .03f), .017f); for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0, 0, i * 120); Vector3 a = new Vector3(0, 0, .02f), b = q * new Vector3(0, .085f, .055f), d = q * new Vector3(0, .115f, -.06f); Bar(a, b, .012f); Bar(b, d, .010f); }
            return c;
        }

        public void Out(Hero h, Vector3 to) { hero = h; at = to; tip = Hand; slack = 1; state = 1; life = 0; g.SetActive(true); Draw(0); }
        public void Fly(float u) { tip = Vector3.Lerp(Hand, at, u); slack = 1 - u * .6f; }
        public void Bite() { state = 2; tip = at; }
        public void Aim(Vector3 to) { at = to; }
        public void Pull() { slack = Mathf.MoveTowards(slack, 0, Time.deltaTime * 6); }
        public void In() { if (state != 0) state = 3; }
        Vector3 Hand => hero && hero.body.handL ? hero.body.handL.position : hero ? hero.Chest : tip;

        void Draw(float dt)
        {
            if (state == 0) return; if (!hero) { state = 0; g.SetActive(false); return; } life += dt; var from = Hand;
            if (state == 3) { tip = Vector3.MoveTowards(tip, from, dt * 38); slack = Mathf.MoveTowards(slack, .5f, dt * 3); if ((tip - from).sqrMagnitude < .05f) { state = 0; g.SetActive(false); return; } }
            var d = tip - from; float L = d.magnitude; if (L < .01f) return; d /= L; var x = Vector3.Cross(d, Mathf.Abs(d.y) > .95f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(x, d); float thick = Thick * Mathf.Max(1, Vector3.Distance(Cams.cam ? Cams.cam.transform.position : from, from) / 6);   // never thinner than the eye can hold
            for (int i = 0; i <= Links; i++)
            {
                float u = i / (float)Links, bow = Mathf.Sin(u * Mathf.PI); var c = Vector3.Lerp(from, tip, u) + Vector3.down * bow * slack * L * .06f + x * Mathf.Sin(u * 11 - life * 34) * bow * slack * .16f;
                for (int s = 0; s < Sides; s++) { float a = s * Mathf.PI * 2 / Sides; var o = x * Mathf.Cos(a) + y * Mathf.Sin(a); v[i * Sides + s] = c + o * thick; n[i * Sides + s] = o; }
            }
            mesh.vertices = v; mesh.normals = n; mesh.RecalculateBounds(); claw.transform.SetPositionAndRotation(tip, Quaternion.LookRotation(d, Vector3.up));
        }
    }
}

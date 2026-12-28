using System.Collections;
using UnityEngine;

// Plain shapes that stand in for art that is not there yet, so every system can run alone.
namespace ZB
{
    public static class StandIn
    {
        static Material Mat(Color c)
        {
            var m = new Material(Shader.Find("HDRP/Lit") ? Shader.Find("HDRP/Lit") : Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); return m;
        }

        public static Body Body(string id, Color c, float height)
        {
            var g = new GameObject(id); var b = g.AddComponent<CapsuleBody>();
            b.id = id; b.height = height; b.radius = height * .18f;
            Transform Part(PrimitiveType t, Vector3 at, Vector3 size, Limb limb)
            {
                var p = GameObject.CreatePrimitive(t); p.transform.SetParent(g.transform, false);
                p.transform.localPosition = at * height; p.transform.localScale = size * height;
                p.GetComponent<Renderer>().sharedMaterial = Mat(c); p.layer = Layer.Limb;
                ZB.Body.Zones[p.GetComponent<Collider>()] = limb; return p.transform;
            }
            b.chest = Part(PrimitiveType.Capsule, new Vector3(0, .42f, 0), new Vector3(.26f, .42f, .2f), Limb.Chest);
            b.head = Part(PrimitiveType.Sphere, new Vector3(0, .92f, 0), Vector3.one * .14f, Limb.Head);
            b.handR = new GameObject("handR").transform; b.handR.SetParent(g.transform, false); b.handR.localPosition = new Vector3(.12f, .72f, .2f) * height;
            b.handL = new GameObject("handL").transform; b.handL.SetParent(g.transform, false); b.handL.localPosition = new Vector3(-.12f, .72f, .2f) * height;
            return b;
        }

        public static WeaponModel Weapon(string id)
        {
            var g = new GameObject(id); var w = g.AddComponent<WeaponModel>(); w.id = id;
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(g.transform, false); p.transform.localScale = new Vector3(.05f, .09f, .7f); p.transform.localPosition = new Vector3(0, .05f, .2f);
            p.GetComponent<Renderer>().sharedMaterial = Mat(new Color(.08f, .08f, .09f));
            w.muzzle = new GameObject("muzzle").transform; w.muzzle.SetParent(g.transform, false); w.muzzle.localPosition = new Vector3(0, .06f, .56f);
            return w;
        }

        public static Town Town() { return new GameObject("town").AddComponent<FlatTown>(); }
    }

    public class CapsuleBody : Body
    {
        public override void Drive(Vector3 velocity, Vector3 face, Vector3 aimAt, float aim)
        {
            face.y = 0;
            if (face.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), 1 - Mathf.Exp(-14 * Time.deltaTime));
        }
        public override float Act(string action, float speed = 1) { return .6f / speed; }
        public override void Hold(WeaponModel right, WeaponModel left)
        {
            foreach (var (w, h) in new[] { (right, handR), (left, handL) })
                if (w) { w.transform.SetParent(h, false); w.transform.localPosition = Vector3.zero; w.transform.localRotation = Quaternion.identity; }
        }
        public override void Flinch(in Hit h) { }
        public override bool Sever(Limb limb, in Hit h) { return false; }
        public override void Die(in Hit h)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            transform.rotation = Quaternion.LookRotation(Vector3.up, -h.dir); Destroy(gameObject, 6);
        }
    }

    public class FlatTown : Town
    {
        public override IEnumerator Build(string townId, int seed)
        {
            I = this; bounds = new Bounds(Vector3.zero, new Vector3(120, 40, 120));
            var r = new System.Random(seed);
            GameObject Box(Vector3 at, Vector3 size, int layer)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(transform);
                g.transform.position = at; g.transform.localScale = size; g.layer = layer; return g;
            }
            Box(new Vector3(0, -.5f, 0), new Vector3(120, 1, 120), Layer.Ground);
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(r.Next(-55, 55), 0, r.Next(-55, 55)); if (p.magnitude < 10) continue;
                var s = new Vector3(r.Next(2, 12), r.Next(1, 9), r.Next(2, 12)); Box(p + Vector3.up * s.y / 2, s, Layer.Prop);
            }
            for (int i = 0; i < 8; i++) gates.Add(Quaternion.Euler(0, i * 45, 0) * new Vector3(0, 0, 52));
            for (int i = 0; i < 6; i++) caches.Add(Quaternion.Euler(0, i * 60 + 20, 0) * new Vector3(0, 0, 22));
            if (!FindAnyObjectByType<Light>()) { var l = new GameObject("sun").AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.Euler(50, 30, 0); l.intensity = 20000; l.shadows = LightShadows.Soft; }
            yield return null;
        }
        public override Surf SurfaceAt(Vector3 p) { return Surf.Asphalt; }
        public override float Height(Vector3 p) { return 0; }
        public override void Damage(Vector3 p, float radius, in Hit h) { }
        public override void Hour(float hour) { }
        public override void Weather(string kind) { }
        public override void SeeThrough(Vector3 hero, View view) { }
    }
}

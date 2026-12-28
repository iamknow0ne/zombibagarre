#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using ZB.Play;

// A plain street to test on while the real town is being built: blocks, kerbs, low barriers, cars, a ramp, lamps, a square.
// Used only in the editor and only when the file UserSettings/proving exists. The game itself always asks Make.Town.
namespace ZB
{
    public sealed class ProvingGround : Town
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Plug() { if (File.Exists("UserSettings/proving")) Make.Town = () => new GameObject("proving ground").AddComponent<ProvingGround>(); }

        sealed class Barrel : MonoBehaviour, IHurt
        {
            float health = 42; public Surf Surface => Surf.Metal; public bool Alive => health > 0;
            public void Hurt(in Hit h) { if (!Alive) return; health -= h.amount; if (health > 0) return; var at = transform.position; Destroy(gameObject); Shots.Later(at, .05f, 3.6f, 120, .3f, "launcher"); }
        }

        Material asphalt, stone, wall, metal, wood;
        GameObject Box(string name, Vector3 at, Vector3 size, Material m, int layer = Layer.Prop, float yaw = 0)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(transform); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); g.transform.localScale = size; g.layer = layer; g.GetComponent<Renderer>().sharedMaterial = m; return g;
        }

        public override IEnumerator Build(string townId, int seed)
        {
            I = this; bounds = new Bounds(new Vector3(0, 8, 0), new Vector3(96, 40, 96)); var r = new System.Random(seed); wet = .8f;
            asphalt = Plain.Mat(new Color(.055f, .058f, .062f)); stone = Plain.Mat(new Color(.2f, .19f, .175f)); wall = Plain.Mat(new Color(.3f, .27f, .23f)); metal = Plain.Mat(new Color(.12f, .14f, .16f)); wood = Plain.Mat(new Color(.2f, .13f, .08f));
            Box("ground", new Vector3(0, -.5f, 0), new Vector3(100, 1, 100), asphalt, Layer.Ground);
            // Nine blocks with streets 9 m wide between them; the middle one is an open square with a fountain.
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                var c = new Vector3(x * 30, 0, z * 30); if (x == 0 && z == 0) { Box("fountain", c + Vector3.up * .35f, new Vector3(3, .7f, 3), stone); continue; }
                Box("pavement", c + Vector3.up * .07f, new Vector3(21, .14f, 21), stone, Layer.Ground); float h = 7 + r.Next(0, 5); Box("house", c + Vector3.up * h / 2, new Vector3(17, h, 17), wall);
            }
            foreach (int s in new[] { -1, 1 }) { Box("edge", new Vector3(s * 48.5f, 3, 0), new Vector3(1, 6, 98), wall); Box("edge", new Vector3(0, 3, s * 48.5f), new Vector3(98, 6, 1), wall); }
            Vector3[] cars = { new Vector3(-13.5f, 0, 7), new Vector3(14, 0, -9), new Vector3(5, 0, 15), new Vector3(-6, 0, -16), new Vector3(16, 0, 26), new Vector3(-16, 0, -27), new Vector3(27, 0, 15), new Vector3(-28, 0, -14.5f) };
            foreach (var p in cars) { float yaw = r.Next(-25, 25) + (Mathf.Abs(p.x) > Mathf.Abs(p.z) ? 0 : 90); Box("car", p + Vector3.up * .5f, new Vector3(1.8f, 1, 4.3f), metal, Layer.Prop, yaw); Box("roof", p + Vector3.up * 1.2f, new Vector3(1.5f, .5f, 2), metal, Layer.Prop, yaw); }
            for (int i = 0; i < 9; i++) { var p = new[] { new Vector3(-4, 0, 7), new Vector3(4, 0, -7), new Vector3(8, 0, 4), new Vector3(-8, 0, -3), new Vector3(0, 0, 22), new Vector3(0, 0, -24), new Vector3(24, 0, 0), new Vector3(-23, 0, 1), new Vector3(15, 0, 13) }[i]; Box("barrier", p + Vector3.up * .45f, new Vector3(2.6f, .9f, .45f), stone, Layer.Prop, r.Next(0, 180)); }
            foreach (var p in new[] { new Vector3(9, 0, -4), new Vector3(-9, 0, 9), new Vector3(15, 0, 2), new Vector3(-15, 0, -20), new Vector3(2, 0, 17) }) Box("barrel", p + Vector3.up * .5f, new Vector3(.65f, 1, .65f), wood).AddComponent<Barrel>();
            var ramp = Box("ramp", new Vector3(-14.5f, .55f, 20), new Vector3(4, .3f, 8), stone, Layer.Ground); ramp.transform.rotation = Quaternion.Euler(-9, 0, 0); yield return null;
            Lights(); start = new Vector3(0, .1f, -5); foreach (int a in new[] { -1, 0, 1 }) foreach (int s in new[] { -1, 1 }) { gates.Add(new Vector3(a * 15 + (a == 0 ? 15 : 0), 0, s * 45)); gates.Add(new Vector3(s * 45, 0, a * 15 + (a == 0 ? 15 : 0))); }
            caches.AddRange(new[] { new Vector3(-10, 0, 10), new Vector3(11, 0, -11), new Vector3(15, 0, 30), new Vector3(-15, 0, -33), new Vector3(32, 0, -15), new Vector3(-33, 0, 15) });
        }
        void Lights()
        {
            var moon = new GameObject("moon").AddComponent<Light>(); moon.type = LightType.Directional; moon.transform.rotation = Quaternion.Euler(48, 32, 0); moon.color = new Color(.6f, .75f, 1); moon.intensity = 9000; moon.shadows = LightShadows.Soft;
            foreach (var p in new[] { new Vector3(-10, 5.5f, 0), new Vector3(10, 5.5f, 9), new Vector3(0, 5.5f, -15), new Vector3(15, 5.5f, 22), new Vector3(-15, 5.5f, -24), new Vector3(26, 5.5f, -15) }) { var l = new GameObject("lamp").AddComponent<Light>(); l.type = LightType.Point; l.transform.position = p; l.range = 16; l.color = new Color(1, .68f, .36f); l.intensity = 60000; Box("post", new Vector3(p.x, 2.7f, p.z), new Vector3(.14f, 5.4f, .14f), metal); }
        }
        public override Surf SurfaceAt(Vector3 p) { return Mathf.Abs(p.x) < 7 && Mathf.Abs(p.z) < 7 ? Surf.Stone : p.x > 20 && p.x < 24 && Mathf.Abs(p.z - 15) < 4 ? Surf.Water : Surf.Asphalt; }
        public override float Height(Vector3 p) { return Geo.Ground(p, out var g) ? g.y : 0; }
        readonly Collider[] near = new Collider[96];
        public override void Damage(Vector3 p, float radius, in Hit h)
        {
            int n = Physics.OverlapSphereNonAlloc(p, radius, near, 1 | 1 << Layer.Prop, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var o = near[i].GetComponentInParent<IHurt>(); if (o != null && o.Alive) o.Hurt(h); }
        }
        public override void Hour(float hour) { }
        public override void Weather(string kind) { }
        // Roughly what the real town does: whatever stands between the camera and the hero keeps only its shadow.
        readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>(); readonly RaycastHit[] between = new RaycastHit[8];
        public override void SeeThrough(Vector3 hero, View view)
        {
            foreach (var r in hidden) if (r) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; hidden.Clear(); if (view != View.Top) return; var c = Camera.main.transform.position; var to = hero + Vector3.up - c;
            int n = Physics.SphereCastNonAlloc(c - to.normalized * 8, 1.6f, to.normalized, between, to.magnitude + 5, 1 << Layer.Prop); for (int i = 0; i < n; i++) if (between[i].collider.name == "house") { var r = between[i].collider.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly; hidden.Add(r); }
        }
    }
}
#endif

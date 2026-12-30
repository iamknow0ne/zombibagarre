using UnityEngine;
using ZB.Play;

// What a spitter throws: a few wet lumps that tumble and pull threads, with drops and a thin vapour behind them.
namespace ZB.Joined
{
    public sealed class Spittle : MonoBehaviour
    {
        static Material wet; readonly Transform[] lumps = new Transform[5]; Vector3 last; float due, seed;

        public static GameObject Make()
        {
            var g = new GameObject("acid"); g.AddComponent<Spittle>(); return g;
        }
        void Awake()
        {
            seed = Random.value * 9; if (!wet) { wet = new Material(Plain.Mat(new Color(.36f, .38f, .15f))) { name = "spittle" }; wet.SetFloat("_Smoothness", .93f); }
            for (int i = 0; i < lumps.Length; i++) { var l = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(l.GetComponent<Collider>()); lumps[i] = l.transform; l.transform.SetParent(transform, false); var r = l.GetComponent<Renderer>(); r.sharedMaterial = wet; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            last = transform.position; Shape();
        }
        void Shape()
        {
            float t = Time.time * 7 + seed; for (int i = 0; i < lumps.Length; i++)
            {
                float a = t * (.7f + i * .17f) + i * 2.4f, size = i == 0 ? .13f : .095f - i * .013f; lumps[i].localPosition = i == 0 ? Vector3.zero : new Vector3(Mathf.Sin(a) * .05f, Mathf.Cos(a * 1.3f) * .05f, -.035f * i + Mathf.Sin(a * .8f) * .03f);
                lumps[i].localScale = new Vector3(size * (1 + .16f * Mathf.Sin(a * 1.7f)), size * (1 - .16f * Mathf.Sin(a * 1.7f)), size * (1.25f + .2f * Mathf.Cos(a)));
            }
        }
        void LateUpdate()
        { using var part_ = GameDev.Within("spittle late");
            var p = transform.position; var v = (p - last) / Mathf.Max(.001f, Time.deltaTime); last = p; if (v.sqrMagnitude > 1) transform.rotation = Quaternion.LookRotation(v); Shape(); if ((due -= Time.deltaTime) > 0 || v.sqrMagnitude < 1 || v.sqrMagnitude > 3000) return; due = .022f;
            FxDust.Emit(Puff.Drop, p + Random.insideUnitSphere * .05f, v * .55f + Random.insideUnitSphere * .9f, Random.Range(.012f, .03f), Random.Range(.35f, .7f), new Color(.34f, .40f, .09f, .95f));
            if (Random.value < .4f) FxDust.Emit(Puff.Mist, p, v * .2f, Random.Range(.12f, .22f), Random.Range(.3f, .55f), new Color(.30f, .36f, .10f, .16f));
        }
    }
}

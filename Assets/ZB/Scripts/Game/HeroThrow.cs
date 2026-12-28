using UnityEngine;

// Throwing: a tap throws at the sights, holding shows the arc first.
namespace ZB.Play
{
    public sealed partial class Hero
    {
        public int grenades = 3; public string throwable = "frag"; bool throwing; float throwT, releaseIn = -1; Vector3 throwAt; LineRenderer arcLine; Tell landing;

        void NextThrowable()
        {
            int i = Ordnance.Index(throwable); for (int k = 0; k < Ordnance.All.Length; k++) { i = (i + 1) % Ordnance.All.Length; if (Progress.ThrowableLock(Ordnance.All[i].id) == "") break; }
            if (Ordnance.All[i].id == throwable) { Ev.Ui("deny"); return; } throwable = Ordnance.All[i].id; Ev.Ui("click"); StopPreview();
        }

        void Throwing(float dt)
        {
            if (releaseIn > 0 && (releaseIn -= dt) <= 0) Release();
            if (!throwing)
            {
                if (!Controls.Wants(Do.Throw, .3f) || move != Move.Free || busy > 0 || staggerFor > 0 || releaseIn > 0 || swing != null && swing.t < swing.cutEnd) return;
                Controls.Used(Do.Throw); if (grenades <= 0) { Ev.Ui("deny"); return; } throwing = true; throwT = 0;
            }
            throwT += Clock.real; throwAt = Target(); if (throwT > .16f) Preview();
            if (Controls.Held(Do.Throw) && !Controls.Down(Do.Fire)) return;
            throwing = false; StopPreview(); grenades--; busy = .42f; facing = flatAim; foreach (var g in hands) if (g != null) StopReload(g); Play("throw", .5f); releaseIn = Contact("throw", .5f, .2f); rumble.Play(.2f, .3f, 110);
        }

        // Where it should land: under the sights, no farther than an arm can throw.
        Vector3 Target()
        {
            var p = Pos + flatAim * 9;
            if (Run.view == View.Shoulder) { var s = Cams.Sight(); p = Vector3.Distance(aimPoint, Pos) < 24 ? aimPoint : s.origin + s.direction * 20; }
            else if (Controls.usesPointer) p = aimPoint; else { float m = Controls.stick.magnitude; if (m > .25f && m < .93f) p = Pos + flatAim * Mathf.Lerp(3, 14, m); else if (aimFoe) p = aimFoe.Pos + Geo.Flat(aimFoe.Velocity) * .5f; }   // half tilt chooses the distance, full tilt means that one
            var d = Geo.Flat(p - Pos); if (d.magnitude > 15) p = new Vector3(Pos.x + d.normalized.x * 15, p.y, Pos.z + d.normalized.z * 15);
            return Geo.Ground(p, out var g, 1.5f, 6) ? g : new Vector3(p.x, Pos.y, p.z);
        }
        Vector3 Hand => Pos + Vector3.up * 1.55f + Vector3.Cross(Vector3.up, flatAim) * .22f + flatAim * .2f;
        void Release() { releaseIn = -1; throwAt = Target(); Shots.Throw(throwable, Hand, Shots.ThrowVelocity(Hand, throwAt)); }

        void Preview()
        {
            if (!arcLine) BuildLine(); int n = Shots.Trace(throwable, Hand, Shots.ThrowVelocity(Hand, throwAt), out var pts); arcLine.gameObject.SetActive(true); arcLine.positionCount = n; arcLine.SetPositions(pts);
            landing ??= Tells.Mark(this, 1, Color.white); var d = Ordnance.Get(throwable); landing.at = Geo.Ground(pts[n - 1], out var g, .3f, 3) ? g : pts[n - 1]; landing.radius = d.radius * stats.blastRadius; landing.colour = d.colour * .75f;
        }
        void StopPreview() { throwing = false; if (arcLine) arcLine.gameObject.SetActive(false); if (landing != null) { landing.live = false; landing = null; } }
        void BuildLine()
        {
            arcLine = new GameObject("arc").AddComponent<LineRenderer>(); arcLine.sharedMaterial = Plain.Mat(new Color(.9f, .86f, .74f), true); arcLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arcLine.widthCurve = new AnimationCurve(new Keyframe(0, .012f), new Keyframe(.5f, .035f), new Keyframe(1, .05f)); arcLine.numCornerVertices = 2;
        }
        void OnDestroy() { if (arcLine) Destroy(arcLine.gameObject); if (I == this) I = null; }
    }
}

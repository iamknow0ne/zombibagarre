using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

// The marks that live in the picture itself: crosshair, hit marks, damage numbers, where the blow came from, who is out of view.
namespace ZB.Ui
{
    public partial class Hud
    {
        Sight sight; readonly HurtMark[] hurts = new HurtMark[4]; readonly VisualElement[] edges = new VisualElement[8]; readonly Number[] nums = new Number[28]; int nextNum, nextHurt; float edgeAt; readonly float[] sector = new float[16];

        VisualElement level; Label levelWord; float levelA; int levelM = -1;
        // Seen from above a roof is flat: beside his feet stands how far down the street is.
        void TickLevel(Camera cam)
        {
            float up = UiData.Height(); levelA = Mathf.MoveTowards(levelA, up > 2.2f ? 1 : 0, Time.unscaledDeltaTime * 4); level.Seen(levelA > .01f); if (levelA <= .01f) return; level.style.opacity = levelA * .9f; if (Run.heroBody) { var p = Point(cam, Run.heroBody.transform.position, out _); level.Move(p.x + 34, p.y + 6); }
            int n = Mathf.RoundToInt(up); if (up > 2.2f && n != levelM) { levelM = n; levelWord.text = "+" + n + " m"; }
        }
        VisualElement hookTag, hookKey; string hookFor;
        // A roof is often above the picture: then the sign sits at its rim.
        void TickHook(Camera cam)
        {
            bool on = UiData.Hook() == 1; if (on) { var p = Point(cam, UiData.HookAt() + Vector3.up * 1.1f, out bool front); on = front; bool aside = Run.view == View.Shoulder; hookTag.On("aside", aside); if (aside) { var mid = UiRoot.Size / 2; if (Mathf.Abs(p.x - mid.x) < 110 && Mathf.Abs(p.y - mid.y) < 90) p = new Vector2(mid.x + 90, mid.y - 90); } if (on) hookTag.Move(Mathf.Clamp(p.x - 19, 60, UiRoot.Size.x - 130), Mathf.Clamp(p.y - 19, 150, UiRoot.Size.y - 220)); } hookTag.Seen(on);
            if (on && hookFor != Nav.Device) { hookFor = Nav.Device; hookKey.Clear(); if (Nav.Device != "touch") Kit.Key(hookKey, Nav.Device == "gamepad" ? "use" : "hook"); }
        }

        class HurtMark { public VisualElement e; public Vector3 from; public float left; }
        class Number { public Label l; public Vector3 at; public float age = 9, sum, drift; public Component of; public bool crit; }

        void BuildMarks(VisualElement host)
        {
            var m = Kit.Div(host, "fill"); for (int i = 0; i < hurts.Length; i++) { hurts[i] = new HurtMark { e = Kit.Pic(m, "Art/hurt", "hurtmark") }; hurts[i].e.Seen(false); }
            for (int i = 0; i < edges.Length; i++) { edges[i] = new Wedge(m); edges[i].Seen(false); }
            for (int i = 0; i < nums.Length; i++) { nums[i] = new Number { l = Kit.Text(m, "", "number") }; nums[i].l.usageHints = UsageHints.DynamicTransform; nums[i].l.Seen(false); }
            hookTag = Kit.Div(m, "hooktag"); Kit.Icon(hookTag, "hook", "hooktag-icon"); hookKey = Kit.Div(hookTag, "hooktag-key"); hookTag.Seen(false); level = Kit.Div(m, "level"); Kit.Icon(level, "hook", "level-icon"); levelWord = Kit.Text(level, "", "level-word"); level.Seen(false); sight = new Sight(m);
        }

        static Vector2 Point(Camera c, Vector3 world, out bool front)
        {
            var v = c.WorldToViewportPoint(world); front = v.z > 0; return new Vector2(v.x * UiRoot.Size.x, (1 - v.y) * UiRoot.Size.y);
        }

        void TickMarks(float dt, bool playing)
        {
            var cam = Eye(); sight.Seen(playing && cam); if (!cam) return;
            Vector2 at = UiRoot.Size / 2; bool top = Run.view == View.Top;
            if (top) { var p = Nav.Device == "keyboard" ? null : UiData.AimPoint(); if (p.HasValue) at = Point(cam, p.Value, out _); else if (UiDev.Mouse.HasValue) at = UiDev.Mouse.Value * UiRoot.Size; else if (Mouse.current != null) { var m = Mouse.current.position.ReadValue(); at = new Vector2(m.x / UiRoot.Scale, UiRoot.Size.y - m.y / UiRoot.Scale); } else sight.Seen(false); }
            float gap = Mathf.Tan(UiData.Spread()) / Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * UiRoot.Size.y / 2; var s = Run.right; bool blade = s != null && s.magazine <= 1;
            sight.Tick(dt, at, top, blade ? 14 : gap, s == null || blade ? 1 : (float)s.ammo / Mathf.Max(1, s.magazine), s == null ? -1 : s.reload, Run.aiming, blade);

            // up on screen, laid flat on the ground: turns world directions into screen directions for both cameras
            var up = cam.transform.forward; up.y = 0; if (up.sqrMagnitude < .001f) up = cam.transform.up; float yaw = Mathf.Atan2(up.x, up.z) * Mathf.Rad2Deg; var hero = Run.heroBody ? Run.heroBody.transform.position : cam.transform.position;
            foreach (var h in hurts) { if (h.left <= 0) continue; h.left -= dt; if (h.left <= 0) { h.e.Seen(false); continue; } h.e.Turn(Mathf.Atan2(h.from.x, h.from.z) * Mathf.Rad2Deg - yaw); h.e.style.opacity = Mathf.Clamp01(h.left / .7f); }
            if (clock > edgeAt || edgeAt > clock + 1) { edgeAt = clock + .066f; TickEdges(cam, hero, yaw); }
            foreach (var n in nums) TickNumber(n, cam, dt); TickHook(cam); TickLevel(cam);
        }

        // ---------- foes out of view, gathered into sixteen directions so that a crowd is one mark ----------
        void TickEdges(Camera cam, Vector3 hero, float yaw)
        {
            System.Array.Clear(sector, 0, sector.Length); bool on = markers && Run.view == View.Top;
            if (on) foreach (var f in Run.foeSpots)
            {
                var v = cam.WorldToViewportPoint(f + Vector3.up); if (v.z > 0 && v.x > .02f && v.x < .98f && v.y > .02f && v.y < .98f) continue;
                var d = f - hero; float far = new Vector2(d.x, d.z).magnitude; if (far > 40) continue;
                int i = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - yaw, 360) / 22.5f) % 16; sector[i] += Mathf.Lerp(1.2f, .35f, far / 40);
            }
            int used = 0; var half = UiRoot.Size / 2;
            for (int i = 0; i < 16 && used < edges.Length; i++)
            {
                if (sector[i] <= 0) continue; float a = i * 22.5f * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); var room = half - new Vector2(34, 34);
                float k = Mathf.Min(room.x / Mathf.Max(.001f, Mathf.Abs(dir.x)), room.y / Mathf.Max(.001f, Mathf.Abs(dir.y))); var p = half + dir * k; var e = edges[used++];
                e.Seen(true); p.y = Mathf.Max(p.y, !UiRoot.Phone ? 34 : UiRoot.Tall ? 140 : 80); e.Move(p.x - 20, p.y - 20); e.Turn(i * 22.5f); e.Size(Mathf.Clamp(.55f + sector[i] * .2f, .62f, 1.25f)); e.style.opacity = Mathf.Clamp(.45f + sector[i] * .25f, .5f, 1);
            }
            for (; used < edges.Length; used++) edges[used].Seen(false);
        }

        // ---------- numbers ----------
        const float Life = .95f;
        void TickNumber(Number n, Camera cam, float dt)
        {
            if (n.age > Life) return; n.age += dt; if (n.age > Life) { n.l.Seen(false); n.of = null; return; }
            var p = Point(cam, n.at, out bool front); n.l.Seen(front); if (!front) return; float t = n.age / Life, rise = (1 - (1 - t) * (1 - t)) * 46;
            n.l.Move(p.x - 60 + n.drift * t, p.y - 24 - rise); n.l.Size(calm ? 1 : 1 + .45f * Mathf.Clamp01(1 - n.age / .1f)); n.l.style.opacity = Mathf.Clamp01((1 - t) * 4);
        }

        void OnFoeHit(Body b, Hit h)
        {
            if (h.by == null || h.by == (Component)Run.heroBody || h.weapon != "") sight.Hit(h.crit, false);
            if (!numbers || h.amount < 1) return; Number n = null;
            foreach (var q in nums) if (q.of == b && q.age < .12f) n = q;                           // pellets of one shot add up
            if (n == null) { n = nums[nextNum++ % nums.Length]; n.sum = 0; n.drift = Random.Range(-26f, 26f); n.crit = false; }
            n.of = b; n.sum += h.amount; n.age = 0; n.at = h.point; n.crit |= h.crit; n.l.Say(Mathf.RoundToInt(n.sum).ToString()); n.l.On("crit", n.crit); n.l.On("kill", h.killing);
        }
        void OnFoeDied(Body b, Hit h) { if (h.weapon != "") sight.Hit(h.crit, true); }

        void OnHurt(Hit h)
        {
            body.Wake(clock); woundKick = Mathf.Clamp01(.35f + h.amount / Mathf.Max(1, Run.healthMax) * 2.4f); if (h.dir.sqrMagnitude < .01f) return;
            var m = hurts[nextHurt++ % hurts.Length]; m.from = -h.dir; m.left = 1.1f; m.e.Seen(true); m.e.style.opacity = 1;
        }
    }

    // A small arrowhead cut in two, pointing outwards.
    class Wedge : VisualElement
    {
        public Wedge(VisualElement parent) { AddToClassList("wedge"); pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; generateVisualContent += Draw; parent.Add(this); }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; void Half(float s, Color k, float o) { p.fillColor = k; p.BeginPath(); p.MoveTo(new Vector2(20 + s * (1.6f - o), 6 - o * 2)); p.LineTo(new Vector2(20 + s * (15 + o * 2), 28 + o)); p.LineTo(new Vector2(20 + s * (1.6f - o), 22 + o * 2)); p.ClosePath(); p.Fill(); }
            foreach (float s in new[] { -1f, 1f }) Half(s, new Color(0, 0, 0, .85f), 2.6f); foreach (float s in new[] { -1f, 1f }) Half(s, new Color(.95f, .91f, .82f), 1); foreach (float s in new[] { -1f, 1f }) Half(s, new Color(1, .29f, .12f), 0);
        }
    }

    // Crosshair over the shoulder, ring on the cursor from above. Ammunition and reload are written round it, so the eyes stay on the fight.
    class Sight : VisualElement
    {
        bool top, aim, blade; float gap = 20, ammo = 1, reload = -1, hit, drawn = -1; bool kill, crit;
        public Sight(VisualElement parent) { AddToClassList("sight"); pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; generateVisualContent += Draw; parent.Add(this); }
        public void Hit(bool crit, bool kill) { hit = 1; this.crit = crit; this.kill = kill; }
        public void Tick(float dt, Vector2 at, bool top, float gap, float ammo, float reload, bool aim, bool blade)
        {
            this.Move(at.x - 80, at.y - 80); this.gap = Mathf.Lerp(this.gap, Mathf.Clamp(gap, 5, 62), 1 - Mathf.Exp(-dt * 26)); hit = Mathf.MoveTowards(hit, 0, dt * 5);
            this.top = top; this.ammo = ammo; this.reload = reload; this.aim = aim; this.blade = blade; float sum = this.gap + ammo * 77 + reload * 131 + hit * 1013 + (top ? 5000 : 0) + (aim ? 300 : 0); if (Mathf.Abs(sum - drawn) < .02f) return; drawn = sum; MarkDirtyRepaint();
        }
        void Draw(MeshGenerationContext c)
        {
            var p = c.painter2D; var o = new Vector2(80, 80); var ink = new Color(.93f, .90f, .82f, .95f); var dark = new Color(0, 0, 0, .8f); var hot = new Color(1, .29f, .12f); p.lineCap = LineCap.Butt;
            void Line(Vector2 a, Vector2 b, float w, Color k) { var d = (b - a).normalized; bool red = k.g < .5f; p.strokeColor = dark; p.lineWidth = w + (red ? 4.6f : 3); p.BeginPath(); p.MoveTo(a - d * 1.8f); p.LineTo(b + d * 1.8f); p.Stroke(); if (red) { p.strokeColor = new Color(ink.r, ink.g, ink.b, k.a); p.lineWidth = w + 1.8f; p.BeginPath(); p.MoveTo(a - d * .8f); p.LineTo(b + d * .8f); p.Stroke(); } p.strokeColor = k; p.lineWidth = w; p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }
            void Arc(float r, float a, float b, float w, Color k) { bool red = k.g < .5f; p.strokeColor = dark; p.lineWidth = w + (red ? 4.6f : 3); p.BeginPath(); p.Arc(o, r, a - 2, b + 2); p.Stroke(); if (red) { p.strokeColor = ink; p.lineWidth = w + 1.8f; p.BeginPath(); p.Arc(o, r, a - 1, b + 1); p.Stroke(); } p.strokeColor = k; p.lineWidth = w; p.BeginPath(); p.Arc(o, r, a, b); p.Stroke(); }
            float R = top ? Mathf.Max(17, gap + 9) : gap;
            if (top || blade) for (int i = 0; i < 4; i++) Arc(R, i * 90 + 24, i * 90 + 66, 2.2f, ink);
            else foreach (var d in new[] { Vector2.left, Vector2.right, Vector2.down, Vector2.up }) Line(o + d * R, o + d * (R + (aim ? 8 : 11)), 2.2f, ink);
            p.fillColor = dark; p.BeginPath(); p.Arc(o, 2.9f, 0, 360); p.Fill(); p.fillColor = ink; p.BeginPath(); p.Arc(o, 1.8f, 0, 360); p.Fill();
            float q = top ? R + 9 : Mathf.Max(R + 20, 34);
            if (reload >= 0) { Arc(q, -90, 269, 1.4f, new Color(ink.r, ink.g, ink.b, .35f)); Arc(q, -90, -90 + 360 * reload, 3, ink); }
            else if (ammo < .34f) Arc(q, 90 - 50 * Mathf.Max(ammo * 3, .06f), 90 + 50 * Mathf.Max(ammo * 3, .06f), 3, hot);
            if (hit <= 0) return; float far = Mathf.Max(R * .5f, 9) + (1 - hit) * 5, len = kill ? 14 : 9; var hk = kill || crit ? hot : ink; hk.a = Mathf.Clamp01(hit * 2);
            for (int i = 0; i < 4; i++) { float a = (45 + i * 90) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); Line(o + d * far, o + d * (far + len), kill ? 3.4f : 2.4f, hk); }
        }
    }
}

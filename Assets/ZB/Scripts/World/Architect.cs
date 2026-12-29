using System.Collections.Generic;
using UnityEngine;

namespace ZB
{
    // Composes a house from its footprint, storeys and style, by the rules French provincial houses follow:
    // shop or plain ground floor, bays of windows with shutters or iron rails, mouldings, eaves, a slate, tile or mansard roof.
    public class Architect
    {
        readonly House h; readonly PlanHouse p; readonly Weld wall = new(), roof = new(), core = new(); readonly System.Random rng; readonly System.Func<Vector2, float> ground;
        readonly List<Vector2> foot = new(); float floor, top, uvShift; string skin; bool stone;
        const float Overhang = .34f;

        static readonly Color[] Renders = { new(1f, .93f, .80f), new(.96f, .84f, .72f), new(.90f, .90f, .87f), new(1f, .88f, .66f), new(.80f, .82f, .84f), new(.93f, .78f, .68f) };
        static readonly Vector2[] Cornice = { new(0, 0), new(.08f, .04f), new(.08f, .14f), new(.2f, .24f), new(.3f, .27f), new(.4f, .40f), new(.4f, .48f), new(0, .5f) }, Band = { new(0, 0), new(.06f, .03f), new(.08f, .16f), new(0, .2f) };

        public Architect(House house, PlanHouse plan, System.Func<Vector2, float> groundAt)
        {
            h = house; p = plan; ground = groundAt; rng = new System.Random(plan.seed); foreach (var q in p.p) foot.Add(new Vector2(q[0], q[1])); uvShift = R(0, 40);
            stone = p.style == "pierre"; skin = p.style switch { "pierre" => p.tone % 2 == 0 ? "pierre_a" : "pierre_c", "moellon" => "moellon", "brique" => "brique", _ => p.tone % 3 == 0 ? "enduit_a" : p.tone % 3 == 1 ? "enduit_b" : "enduit_c" };
        }
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Chance(float k) => rng.NextDouble() < k;
        static Vector3 V(Vector2 q, float y) => new(q.x, y, q.y);

        public void Build()
        {
            floor = float.MinValue; foreach (var q in foot) floor = Mathf.Max(floor, ground(q)); top = floor + p.gf + p.fh * p.floors;
            Color tint = p.style == "enduit" ? Renders[p.tone] : Color.Lerp(Color.white, new Color(.82f, .80f, .78f), R(0, 1)); tint *= R(.82f, 1f); tint.a = 1; wall.tint = tint; roof.tint = Color.white * R(.75f, 1f); h.tint = tint;
            for (int i = 0; i < foot.Count; i++)
            {
                Vector2 a = foot[i], b = foot[(i + 1) % foot.Count]; if ((b - a).magnitude < .25f) continue;
                var fd = (b - a).normalized; wall.front = core.front = p.street[i] == 0 ? Vector2.zero : new Vector2(fd.y, -fd.x); if (p.street[i] == 1) Facade(a, b, i); else if (p.street[i] == 2) Back(a, b, i); else Party(a, b);
            }
            wall.front = core.front = Vector2.zero; Roof(); h.floor = floor; h.top = top; h.foot = foot; h.Finish(wall, roof, core);
        }

        // ---------------------------------------------------------------- walls
        struct Hole { public float at, wide, lo, hi; }

        // A strip of wall between two heights with openings in it, and the depth of the wall inside each.
        void Pierced(string mat, Vector2 a, Vector2 d, Vector2 n, float length, float lo, float hi, List<Hole> holes, float deep = .24f)
        {
            Vector3 P(float s, float y, float o = 0) => V(a + d * s + n * o, y); var nn = V(n, 0); var dd = V(d, 0); holes.Sort((x, y) => x.at.CompareTo(y.at));
            void Face(float s0, float s1, float y0, float y1) { if (s1 - s0 > .005f && y1 - y0 > .005f) wall.Quad(mat, P(s0, y0), P(s1, y0), P(s1, y1), P(s0, y1), nn, uvShift + s0); }
            float s = 0; var keep = wall.tint; Color inner = (Color)keep; inner *= .82f; inner.a = .55f;
            foreach (var o in holes)
            {
                float l = o.at - o.wide / 2, r = o.at + o.wide / 2; Face(s, l, lo, hi); Face(l, r, lo, o.lo); Face(l, r, o.hi, hi); s = r; wall.tint = inner;
                wall.Quad(mat, P(l, o.lo), P(l, o.lo, -deep), P(l, o.hi, -deep), P(l, o.hi), dd); wall.Quad(mat, P(r, o.lo), P(r, o.lo, -deep), P(r, o.hi, -deep), P(r, o.hi), -dd);
                wall.Quad(mat, P(l, o.hi), P(r, o.hi), P(r, o.hi, -deep), P(l, o.hi, -deep), Vector3.down); wall.Quad(mat, P(l, o.lo), P(r, o.lo), P(r, o.lo, -deep), P(l, o.lo, -deep), Vector3.up); wall.tint = keep;
            }
            Face(s, length, lo, hi);
            // the brick the wall is built of, a hand behind its face: it shows where a blast has opened the render
            core.Quad("coeur", P(0, lo, -.30f), P(length, lo, -.30f), P(length, hi, -.30f), P(0, hi, -.30f), nn, uvShift);
        }

        void Part(string name, Vector2 at, float y, float yaw, float sx = 1, float sy = 1, float sz = 1, float mass = 0) => h.Add(name, V(at, y), yaw, new Vector3(sx, sy, sz), mass);

        void Facade(Vector2 a, Vector2 b, int edge)
        {
            Vector2 d = b - a; float L = d.magnitude; d /= L; var n = new Vector2(d.y, -d.x); float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg; var nn = V(n, 0); Vector2 Q(float s, float o = 0) => a + d * s + n * o;
            float ga = ground(a + n * .5f), gb = ground(b + n * .5f), foot0 = Mathf.Max(ga, gb), lo = Mathf.Min(ga, gb) - .5f, shift = uvShift;
            wall.Quad(skin, V(a, lo), V(b, lo), V(b, foot0), V(a, foot0), nn, shift); core.Quad("coeur", V(Q(0, -.3f), lo), V(Q(L, -.3f), lo), V(Q(L, -.3f), foot0), V(Q(0, -.3f), foot0), nn);
            // a plinth keeps the rain off
            if (L > 2.8f && !(p.shops != null && p.shops.ContainsKey(edge.ToString()))) wall.Sweep(stone ? skin : "pierre_b", V(a, foot0), V(b, foot0), nn, new Vector2(0, -.4f), new Vector2(.05f, -.4f), new Vector2(.05f, .42f), new Vector2(0, .47f));
            if (L < 1.9f) { Pierced(skin, a, d, n, L, foot0, top, new List<Hole>()); Trim(a, b, n, L, foot0); return; }
            float bay = stone ? 2.5f : p.style == "enduit" ? 2.6f : 2.75f, ww = stone ? 1.14f : 1.05f; int nb = Mathf.Max(1, Mathf.RoundToInt(L / bay)); float bw = L / nb; ww = Mathf.Min(ww, bw * .6f); var bays = new List<float>(); for (int i = 0; i < nb; i++) bays.Add(bw * (i + .5f));
            float gf = p.gf + floor - foot0; string shop = null; p.shops?.TryGetValue(edge.ToString(), out shop);
            if (shop != null) Shop(shop, a, d, n, L, foot0, gf, yaw, bays, bw); else Ground(a, d, n, L, foot0, gf, yaw, bays, bw, ww);
            wall.Sweep("pierre_b", V(a, foot0 + gf - .2f), V(b, foot0 + gf - .2f), nn, Band);
            bool shutters = !stone && R(0, 1) < .85f && bw - ww > 1.05f; int colour = p.tone % 3; float rails = R(0, 1);
            for (int f = 0; f < p.floors; f++)
            {
                float y0 = foot0 + gf + f * p.fh, y1 = f == p.floors - 1 ? top : y0 + p.fh, wb = y0 + (stone ? .34f : .62f), wt = y1 - (stone ? .56f : .50f); bool balcony = stone && p.floors > 1 && f == 0 && L > 4; if (balcony) wb = y0 + .12f; var holes = new List<Hole>();
                foreach (float c in bays)
                {
                    holes.Add(new Hole { at = c, wide = ww, lo = wb, hi = wt }); float sy = (wt - wb) / 2.2f, sx = ww / 1.1f, r = R(0, 1); Part("fenetre" + rng.Next(3), Q(c, -.2f), wb, yaw, sx, sy);
                    if (p.style != "enduit" || Chance(.5f)) Part("chambranle", Q(c), wb, yaw, sx, sy); else wall.Box("pierre_b", V(Q(c, .05f), wb - .09f), V(d, 0), nn, new Vector3(ww + .3f, .09f, .2f));
                    if (!balcony && (stone || rails < .5f)) Part("gardecorps", Q(c, .05f), wb, yaw, sx, .9f, 1, 12);
                    if (shutters) { if (r < .22f) Part("volets_clos", Q(c, -.02f), wb, yaw, sx, sy, 1, 14); else if (r < .93f) Part("volets" + colour, Q(c), wb, yaw, sx, sy, 1, 14); }
                    else if (r < .05f) Part("planches", Q(c, .02f), wb + .1f, yaw, sx, sy, 1, 10);
                }
                Pierced(skin, a, d, n, L, y0, y1, holes);
                if (balcony)
                {
                    float deep = .74f; wall.Box(skin, V(Q(L / 2, deep / 2), y0 - .06f), V(d, 0), nn, new Vector3(L - .1f, .16f, deep)); int k = Mathf.Max(1, Mathf.RoundToInt(L));
                    for (int i = 0; i < k; i++) Part("balcon", Q(L * (i + .5f) / k, deep - .05f), y0 + .1f, yaw, L / k, 1, 1, 16); for (int i = 0; i <= nb; i++) Part("console_p", Q(Mathf.Clamp(bw * i, .15f, L - .15f)), y0 - .06f, yaw, 1, 1, deep / .78f);
                }
                else if (stone && f > 0) wall.Sweep(skin, V(a, y0 - .05f), V(b, y0 - .05f), nn, new Vector2(0, 0), new Vector2(.05f, .02f), new Vector2(.05f, .1f), new Vector2(0, .12f));
            }
            if (p.roof == "mansard") for (int i = 0; i < nb; i++) if (nb < 3 || i % 2 == (nb % 2 == 0 ? 1 : 0)) Part("lucarne", Q(bays[i], -.12f), top + .1f, yaw, 1, .92f);
            Trim(a, b, n, L, foot0); Extras(a, d, n, L, foot0, gf, yaw, shop != null, bw);
        }

        // cornice or eaves board, quoins, a drainpipe
        void Trim(Vector2 a, Vector2 b, Vector2 n, float L, float foot0)
        {
            var d = (b - a) / L; var nn = V(n, 0);
            if (stone) wall.Sweep(skin, V(a, top - .5f), V(b, top - .5f), nn, Cornice); else wall.Sweep("pierre_b", V(a, top - .22f), V(b, top - .22f), nn, new Vector2(0, 0), new Vector2(.1f, .05f), new Vector2(.18f, .2f), new Vector2(0, .22f));
            if (p.style is "brique" or "moellon" && L > 2.5f) for (int s = 0; s < 2; s++) for (float y = foot0; y < top - .5f; y += .36f) { float w = Mathf.FloorToInt(y / .36f) % 2 == 0 ? .42f : .28f; var c = s == 0 ? a + d * (w / 2) : b - d * (w / 2); wall.Box("pierre_b", V(c + n * .01f, y + .01f), V(d, 0), nn, new Vector3(w, .335f, .06f), false); }
            if (L > 2.5f) { bool left = Chance(.5f); var at = (left ? a + d * .2f : b - d * .2f) + n * .10f; h.Add("descente", V(at, foot0), Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, new Vector3(1, top - .1f - foot0, 1), 9); }
        }

        void Ground(Vector2 a, Vector2 d, Vector2 n, float L, float y0, float gf, float yaw, List<float> bays, float bw, float ww)
        {
            Vector2 Q(float s, float o = 0) => a + d * s + n * o; float wt = y0 + gf - .72f, wb = y0 + 1.0f; var holes = new List<Hole>(); int door = bays.Count > 1 ? rng.Next(bays.Count) : 0; bool gate = L > 9 && Chance(.3f), shutters = R(0, 1) < .6f && bw - ww > 1.05f && !stone;
            for (int i = 0; i < bays.Count; i++)
            {
                float c = bays[i];
                if (i == door && L > 4)
                {
                    float w = gate ? Mathf.Min(2.5f, bw * .9f) : 1.15f, t = gate ? Mathf.Min(3.3f, gf - .4f) : Mathf.Min(2.6f, gf - .5f); holes.Add(new Hole { at = c, wide = w, lo = y0, hi = y0 + t });
                    if (gate) Part("portail", Q(c, -.22f), y0, yaw, w / 2.5f, t / 3.5f); else { Part("porte" + rng.Next(3), Q(c, -.22f), y0, yaw, w / 1.2f, t / 2.6f); wall.Box("pierre_b", V(Q(c, .16f), y0 - .02f), V(d, 0), V(n, 0), new Vector3(w + .3f, .13f, .42f)); h.doors.Add(V(Q(c, 1.1f), y0)); if (Chance(.5f)) Part("chambranle", Q(c), y0, yaw, w / 1.1f, t / 2.2f); }
                    continue;
                }
                holes.Add(new Hole { at = c, wide = ww, lo = wb, hi = wt }); float sy = (wt - wb) / 2.2f, sx = ww / 1.1f; Part(Chance(.4f) ? "fenetre_basse" : "fenetre1", Q(c, -.2f), wb, yaw, sx, sy); wall.Box("pierre_b", V(Q(c, .05f), wb - .1f), V(d, 0), V(n, 0), new Vector3(ww + .3f, .1f, .22f));
                float r = R(0, 1); if (r < .30f) Part("planches", Q(c, .03f), wb, yaw, sx, sy, 1, 10); else if (shutters) Part(r < .55f ? "volets_clos" : "volets" + p.tone % 3, Q(c, r < .55f ? -.02f : 0), wb, yaw, sx, sy, 1, 14);
            }
            Pierced(skin, a, d, n, L, y0, y0 + gf, holes);
        }

        void Shop(string name, Vector2 a, Vector2 d, Vector2 n, float L, float y0, float gf, float yaw, List<float> bays, float bw)
        {
            Vector2 Q(float s, float o = 0) => a + d * s + n * o; float hs = Mathf.Min(3.0f, gf - .72f); int col = rng.Next(4); var holes = new List<Hole>(); var groups = new List<Vector2>(); int door = bays.Count > 2 && Chance(.6f) ? (Chance(.5f) ? 0 : bays.Count - 1) : -1; bool closed = name == "FERMÉ";
            for (int i = 0; i < bays.Count; i++) { if (i == door) continue; if (groups.Count > 0 && Mathf.Abs(groups[^1].y - (bays[i] - bw)) < .1f && groups[^1].y - groups[^1].x < bw * .5f) groups[^1] = new Vector2(groups[^1].x, bays[i]); else groups.Add(new Vector2(bays[i], bays[i])); }
            if (door >= 0) { holes.Add(new Hole { at = bays[door], wide = 1.15f, lo = y0, hi = y0 + 2.6f }); Part("porte" + rng.Next(3), Q(bays[door], -.22f), y0, yaw, 1.15f / 1.2f); h.doors.Add(V(Q(bays[door], 1.1f), y0)); }
            string awning = "store" + rng.Next(4); bool hasAwning = !closed && name != "BANQUE" && name != "PHARMACIE" && Chance(.62f); float state = closed ? .95f : R(0, .8f);
            for (int g = 0; g < groups.Count; g++)
            {
                float c = (groups[g].x + groups[g].y) / 2, w = groups[g].y - groups[g].x + bw * .84f; holes.Add(new Hole { at = c, wide = w, lo = y0 + .02f, hi = y0 + hs }); bool down = closed ? Chance(.75f) : R(0, 1) < .12f;
                Part(down ? "rideau" : "vitrine" + col, Q(c, -.22f), y0 + .02f, yaw, w / 2.4f, (hs - .02f) / 3f); if (!down && (state > .55f || closed)) h.BreakLater();
                float wide = groups[g].y - groups[g].x + bw * .92f; Part("bandeau" + col, Q(c, .02f), y0 + hs + .03f, yaw, wide);
                if (g == 0 && !closed || closed && g == 0 && Chance(.5f)) Sign(closed ? null : name, V(Q(c, .155f), y0 + hs + .06f), V(d, 0), V(n, 0), Mathf.Min(wide * .82f, 3.4f));
                if (hasAwning) Part(awning, Q(c, .1f), y0 + hs - .02f, yaw, wide, 1, 1, 18);
            }
            Pierced("boiserie" + col, a, d, n, L, y0, y0 + gf, holes);
            var side = Q(L - .35f, .1f); if (name == "PHARMACIE") Part("croix", Q(L * .5f, .12f), y0 + hs + .95f, yaw); if (name == "TABAC") Part("carotte", side, y0 + hs + .25f, yaw);
            if (name is "BAR DE LA MARÉE" or "CAFÉ DE LA HALLE" or "RESTAURANT" or "BAR LE BEFFROI" or "CRÊPERIE" or "HÔTEL DU LION") h.terraces.Add((V(Q(L / 2), y0), V(d, 0), V(n, 0), L));
        }

        // lettered board; the names are cells of one sheet, listed in signs.txt
        static string[] names; static string[] Names => names ??= Resources.Load<TextAsset>("World/signs").text.Split('\n');
        void Sign(string name, Vector3 at, Vector3 d, Vector3 n, float w)
        {
            if (name != null && System.Array.IndexOf(Names, name) < 0 && Port(name, at, d, n, w)) return; int i = name == null ? 24 + rng.Next(6) : System.Array.IndexOf(Names, name); if (i < 0) i = 29; float u = (i % 2) * .5f, v = 1 - (i / 2 + 1) / 16f, t = w / 8f * 1.0f; t = Mathf.Min(t, .46f); var x = d * (w / 2); bool lit = name is "PHARMACIE" or "CAFÉ DE LA HALLE" or "TABAC" or "HÔTEL DU LION" or "BAR LE BEFFROI" or "LAVERIE" or "ÉPICERIE";
            var keep = wall.tint; wall.tint = Color.white; wall.Quad(lit ? "enseigne_lum" : "enseigne", at - x, at + x, at + x + Vector3.up * t, at - x + Vector3.up * t, n, new Vector2(u + .002f, v + .002f), new Vector2(u + .498f, v + .002f), new Vector2(u + .498f, v + .0605f), new Vector2(u + .002f, v + .0605f)); wall.tint = keep;
            if (lit) h.signs.Add((at + n * .5f + Vector3.up * .2f, name));
        }

        // the port has a sheet of its own: two columns, eight rows
        static string[] more; bool Port(string name, Vector3 at, Vector3 d, Vector3 n, float w)
        {
            more ??= (Resources.Load<TextAsset>("World/signs_port")?.text ?? "").Split('\n'); int i = System.Array.IndexOf(more, name); if (i < 0) return false; w = Mathf.Min(w, 2.5f); float u = (i % 2) * .5f, v = 1 - (i / 2 + 1) * .125f, t = w / 4; var x = d * (w / 2); bool lit = name == "BAR DE LA MARÉE"; at += Vector3.down * Mathf.Max(0, t - .46f) * .5f;
            var keep = wall.tint; wall.tint = Color.white; wall.Quad(lit ? "enseigne_port_lum" : "enseigne_port", at - x, at + x, at + x + Vector3.up * t, at - x + Vector3.up * t, n, new Vector2(u + .003f, v + .003f), new Vector2(u + .497f, v + .003f), new Vector2(u + .497f, v + .122f), new Vector2(u + .003f, v + .122f)); wall.tint = keep; if (lit) h.signs.Add((at + n * .6f + Vector3.up * .2f, name)); return true;
        }

        void Extras(Vector2 a, Vector2 d, Vector2 n, float L, float y0, float gf, float yaw, bool shop, float bw)
        {
            Vector2 Q(float s, float o = 0) => a + d * s + n * o; var dd = V(d, 0); var nn = V(n, 0); var keep = wall.tint; wall.tint = Color.white;
            int posters = Chance(.5f) ? 1 + rng.Next(2) : 0, piers = Mathf.RoundToInt(L / bw); if (shop) posters = 0; float s0 = piers < 2 ? .5f : bw * (1 + rng.Next(piers - 1)) - (posters - 1) * .36f; if (bw < 2.3f) posters = Mathf.Min(posters, 1); // on the wall between two windows
            for (int i = 0; i < posters; i++)
            {
                int k = rng.Next(8); float s = s0 + i * .74f; if (s > L - .5f) break; float w = .62f, t = .88f, y = y0 + R(1.15f, 1.35f), tilt = R(-.03f, .03f); if (shop) y = y0 + gf + .2f; var c = V(Q(s, .056f), y); Vector3 x = (dd + Vector3.up * tilt) * w / 2, up = (Vector3.up - dd * tilt) * t; float u = k % 4 * .25f, v = k < 4 ? .5f : 0;
                wall.Quad("affiche", c - x, c + x, c + x + up, c - x + up, nn, new Vector2(u, v), new Vector2(u + .25f, v), new Vector2(u + .25f, v + .5f), new Vector2(u, v + .5f));
            }
            if (p.ivy > 0 && L > 3) for (int i = 0; i < p.ivy + 1; i++) Part("lierre" + rng.Next(3), Q(R(.8f, L - .8f), .02f), y0, yaw, R(1, 1.4f), R(1, 1.5f));   // it goes when the wall goes
            if (L > 4 && Chance(.22f)) Part("exterior_aircon_unit", Q(R(1, L - 1), .28f), y0 + gf + R(.1f, .3f), yaw, 1, 1, 1, 30);
            wall.tint = keep;
        }

        // The side towards the yard: plain, few windows, no ornament.
        void Back(Vector2 a, Vector2 b, int edge)
        {
            Vector2 d = b - a; float L = d.magnitude; d /= L; var n = new Vector2(d.y, -d.x); float yaw = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, lo = Mathf.Min(ground(a), ground(b)) - .4f; string mat = p.style is "brique" or "moellon" ? skin : "pignon";
            wall.Quad(mat, V(a, lo), V(b, lo), V(b, floor), V(a, floor), V(n, 0)); int nb = Mathf.Max(1, Mathf.RoundToInt(L / 3.2f)); float bw = L / nb;
            for (int f = -1; f < p.floors; f++)
            {
                float y0 = f < 0 ? floor : floor + p.gf + f * p.fh, y1 = f < 0 ? floor + p.gf : f == p.floors - 1 ? top : y0 + p.fh; var holes = new List<Hole>();
                if (L > 2.4f) for (int i = 0; i < nb; i++) if (Chance(.75f)) { float c = bw * (i + .5f), wb = y0 + .9f, wt = y1 - .5f; holes.Add(new Hole { at = c, wide = 1, lo = wb, hi = wt }); Part("fenetre" + rng.Next(3), a + d * c - n * .2f, wb, yaw, 1 / 1.1f, (wt - wb) / 2.2f); }
                Pierced(mat, a, d, n, L, y0, y1, holes);
            }
        }
        void Party(Vector2 a, Vector2 b)
        {
            Vector2 d = (b - a).normalized, n = new Vector2(d.y, -d.x); float lo = Mathf.Min(ground(a), ground(b)) - .4f; wall.Quad("pignon", V(a, lo), V(b, lo), V(b, top), V(a, top), V(n, 0), uvShift);
        }

        // ---------------------------------------------------------------- the roof
        // Height above the eaves at a distance from them. Every slope rises from its own eave; they meet where the distances are equal.
        float Rise(float dist) => p.roof == "mansard" ? Mathf.Min(dist * 2.5f, 2.35f + Mathf.Max(0, dist - .94f) * .32f) : dist * p.pitch;

        void Roof()
        {
            int k = foot.Count; var eave = new bool[k]; var nor = new Vector2[k]; var off = new float[k]; bool any = false;
            for (int i = 0; i < k; i++) { var d = (foot[(i + 1) % k] - foot[i]).normalized; nor[i] = new Vector2(d.y, -d.x); eave[i] = p.street[i] == 1 && (foot[(i + 1) % k] - foot[i]).magnitude > 1.2f; any |= eave[i]; }
            for (int i = 0; i < k; i++) if (p.street[i] == 2) for (int j = 0; j < k; j++) if (p.street[j] == 1 && Vector2.Dot(nor[i], nor[j]) < -.7f) eave[i] = true;
            for (int i = 0; i < k; i++) if (!eave[i] && p.street[i] == 0) for (int j = 0; j < k; j++) if (p.street[j] == 1 && Vector2.Dot(nor[i], nor[j]) < -.8f && (foot[(i + 1) % k] - foot[i]).magnitude > 3) eave[i] = true; // back to back with a neighbour: still a ridge, not a lean-to
            float over = p.roof == "mansard" || stone ? .30f : Overhang; for (int i = 0; i < k; i++) off[i] = Vector2.Dot(foot[i], nor[i]) + (eave[i] && p.street[i] != 0 ? over : p.street[i] == 2 ? .12f : 0);
            var full = new List<Vector2> { new(-999, -999), new(999, -999), new(999, 999), new(-999, 999) }; for (int i = 0; i < k; i++) full = Weld.Clip(full, nor[i], off[i]); if (full.Count < 3) return;
            float y0 = top - Rise(over) + .04f; h.peak = y0; string mat = p.roof == "tuile" ? (p.tone % 2 == 0 ? "tuile" : "tuile_b") : "ardoise", upper = p.roof == "mansard" ? "zinc" : mat;
            for (int i = 0; i < k; i++)
            {
                if (!eave[i]) continue; var face = new List<Vector2>(full); for (int j = 0; j < k; j++) if (j != i && eave[j]) { var q = nor[j] - nor[i]; float l = q.magnitude; if (l > .02f) face = Weld.Clip(face, q / l, (off[j] - off[i]) / l); if (face.Count < 3) break; }
                if (face.Count < 3) continue;
                if (p.roof == "mansard") { Slope(mat, Weld.Clip(face, -nor[i], -(off[i] - .94f)), nor[i], off[i], y0, 0, 2.5f); Slope(upper, Weld.Clip(face, nor[i], off[i] - .94f), nor[i], off[i], y0, 2.35f - .94f * .32f, .32f); }
                else Slope(mat, face, nor[i], off[i], y0, 0, p.pitch);
            }
            // gables up to the slopes, gutters along the eaves
            for (int i = 0; i < full.Count; i++)
            {
                Vector2 a = full[i], b = full[(i + 1) % full.Count], d = b - a; float L = d.magnitude; if (L < .05f) continue; d /= L; var n = new Vector2(d.y, -d.x); int src = -1; for (int j = 0; j < k; j++) if (Vector2.Dot(nor[j], n) > .999f && Mathf.Abs(Vector2.Dot(a, nor[j]) - off[j]) < .03f) src = j; if (src < 0) continue;
                wall.front = eave[src] ? n : Vector2.zero; if (eave[src]) { wall.tint = Color.white; if (L > .8f) wall.Sweep("zinc", V(a, y0 - .10f), V(b, y0 - .10f), V(n, 0), new Vector2(-.05f, 0), new Vector2(.04f, -.02f), new Vector2(.11f, .03f), new Vector2(.12f, .11f), new Vector2(.10f, .11f), new Vector2(.03f, .05f)); wall.Quad("boiserie_blanche", V(a, y0 - .02f), V(b, y0 - .02f), V(b - n * over, y0 - .02f), V(a - n * over, y0 - .02f), Vector3.down); wall.tint = h.tint; continue; }
                var cuts = new List<float> { 0, L }; for (int s = 1; s < 24; s++) cuts.Add(L * s / 24f); cuts.Sort(); var line = new List<Vector3>(); float Y(Vector2 q) { float m = 1e9f; for (int j = 0; j < k; j++) if (eave[j]) m = Mathf.Min(m, off[j] - Vector2.Dot(q, nor[j])); return y0 + Rise(Mathf.Max(0, m)); }
                for (int s = 0; s < cuts.Count - 1; s++) { Vector2 q0 = a + d * cuts[s], q1 = a + d * cuts[s + 1]; float h0 = Y(q0), h1 = Y(q1); if (h0 < top - .2f && h1 < top - .2f) continue; wall.Quad("pignon", V(q0, Mathf.Min(top, h0) - .6f), V(q1, Mathf.Min(top, h1) - .6f), V(q1, h1), V(q0, h0), V(n, 0), new Vector2(cuts[s], top - .6f), new Vector2(cuts[s + 1], top - .6f), new Vector2(cuts[s + 1], h1), new Vector2(cuts[s], h0)); wall.Quad("zinc", V(q0 + n * .05f, h0 + .05f), V(q1 + n * .05f, h1 + .05f), V(q1 - n * .16f, h1 + .06f), V(q0 - n * .16f, h0 + .06f), Vector3.up); wall.Quad("zinc", V(q0 + n * .05f, h0 + .05f), V(q1 + n * .05f, h1 + .05f), V(q1 + n * .05f, h1 - .08f), V(q0 + n * .05f, h0 - .08f), V(n, 0)); }
                if (L > 5.5f && Chance(.75f) && p.street[src] == 0) { var c = a + d * L * R(.38f, .62f) - n * .35f; float y = Y(c); Part("cheminee" + rng.Next(2), c, Mathf.Max(y + .55f, top + .8f), Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg, .8f, .8f, 1, 200); }
            }
            Skylights(eave, nor, off, y0, full);
        }

        void Slope(string mat, List<Vector2> face, Vector2 n, float off, float y0, float lift, float pitch)
        {
            if (face.Count < 3) return; var q = new List<Vector3>(); foreach (var f in face) { float dist = off - Vector2.Dot(f, n); q.Add(V(f, y0 + lift + dist * pitch)); h.peak = Mathf.Max(h.peak, q[^1].y); }
            var nn = new Vector3(n.x * pitch, 1, n.y * pitch).normalized; var along = new Vector3(-n.y, 0, n.x); roof.Fan(mat, q, nn, along, Vector3.Cross(along, nn).y > 0 ? Vector3.Cross(along, nn) : -Vector3.Cross(along, nn), new Vector2(uvShift, 0)); foreach (var v in q) h.shape.Add(v);
        }

        void Skylights(bool[] eave, Vector2[] nor, float[] off, float y0, List<Vector2> full)
        {
            if (p.roof == "mansard") return; Vector2 c = Vector2.zero; foreach (var q in full) c += q; c /= full.Count;
            for (int i = 0; i < foot.Count; i++)
            {
                float L = (foot[(i + 1) % foot.Count] - foot[i]).magnitude; if (!eave[i] || L < 5 || !Chance(.55f)) continue; var d = new Vector2(-nor[i].y, nor[i].x); var mid = (foot[i] + foot[(i + 1) % foot.Count]) / 2; int m = 1 + rng.Next(2);
                for (int s = 0; s < m; s++) { var at = mid + d * R(-L * .22f, L * .22f) - nor[i] * R(1.5f, 2.4f); float dist = off[i] - Vector2.Dot(at, nor[i]); bool ok = true; for (int j = 0; j < foot.Count; j++) if (j != i && eave[j] && off[j] - Vector2.Dot(at, nor[j]) < dist + .9f) ok = false; if (!ok) continue; h.Add("velux", V(at, y0 + dist * p.pitch + .02f), Mathf.Atan2(-nor[i].x, -nor[i].y) * Mathf.Rad2Deg, Vector3.one, 25, -Mathf.Atan(p.pitch) * Mathf.Rad2Deg); }
            }
        }
    }
}

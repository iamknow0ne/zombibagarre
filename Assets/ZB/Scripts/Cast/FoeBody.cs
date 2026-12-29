using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace ZB.Cast
{
    // One of the infected. Every seed walks, leans, twitches and bleeds in its own way.
    public class FoeBody : Person
    {
        public string kind = "walker"; public int lookIndex;
        int idle, walk, fast, run, crawl; float walkAt, runAt, idleAt, crawlAt, gone, down;          // clip clocks; how much it moves; how much it crawls
        float wWalk, wFast, wRun;
        Vector3 lean, shoulders, neck; float jaw, claw, twitch, sway, droop, pace; uint oddity; float wait;
        int act = -1, stagger = -1; float actAt, actRate = 1, actW, staggerAt, staggerW; int actMask; string acting = "";

        static readonly Dictionary<string, int[]> fam = new Dictionary<string, int[]>();
        static int[] F(string n) { if (!fam.TryGetValue(n, out var a)) fam[n] = a = Motions.Family(n); return a; }
        static int One(int[] a, System.Random r) { return a.Length == 0 ? 0 : a[r.Next(a.Length)]; }

        public static FoeBody Make(CastLook look, int lookIndex)
        {
            Wardrobe.Need(look); var g = new GameObject(look.id); var b = g.AddComponent<FoeBody>(); b.lookIndex = lookIndex; b.Build(look); b.sways = Sway.Find(b); if (look.id == "dredger") b.dredger = new Dredger(b); else if (look.id == "bloom") b.bloom = new BloomMother(b); else if (look.id == "mildew" || look.id == "puffball") b.garden = new Garden(b); g.SetActive(false); return b;
        }

        public Dredger dredger; public BloomMother bloom; Sway[] sways; Garden garden; float brew; public override void After(float dt) { base.After(dt); if (garden != null && (!dead || !Settled)) garden.After(dt, acting, act >= 0 ? (actAt + brew) / (Motions.clips[act].Length + brew) : 0, act >= 0 ? (Lands + brew) / (Motions.clips[act].Length + brew) : .4f); if (dredger != null && (!dead || !Settled)) dredger.After(dt); if (bloom != null && (!dead || !Settled)) bloom.After(dt); if (sways != null && !Settled) foreach (var s in sways) s.Move(this, dt); }

        // a new life for this body
        public void Rise(string k, int s, Kind d)
        {
            kind = id = k; seed = s; var r = new System.Random(s * 7919 + 13); float R(float a, float b) { return a + (b - a) * (float)r.NextDouble(); }
            Mend(); transform.localScale = Vector3.one * d.scale * R(.99f, 1.06f); height = look.height * transform.localScale.x; radius = .30f * d.scale * d.width; oddity = (uint)r.Next(1, 100000);
            idle = One(F("zidle"), r); walk = One(F(d.heavy ? "bwalk" : "zwalk"), r); fast = One(F(d.heavy ? "bwalk" : "zfast"), r); run = One(F(d.heavy ? "brun" : "zrun"), r); crawl = One(F("zcrawl"), r);
            idleAt = R(0, 9); walkAt = R(0, 9); runAt = R(0, 9); crawlAt = R(0, 9); pace = R(.92f, 1.1f); clingFor = clung = 0; gone = down = wWalk = wFast = wRun = 0; act = stagger = -1; actW = staggerW = 0; wait = 0;
            lean = new Vector3(R(-2, 20), R(-14, 14), R(-9, 9)) * d.crooked; shoulders = new Vector3(R(-10, 14), R(-10, 14), r.NextDouble() < .45 ? R(.45f, .95f) : R(0, .3f)); if (d.reach) shoulders.z = 0;
            neck = new Vector3(R(-16, 22), R(-22, 22), R(-26, 26)) * d.crooked; jaw = R(6, 24); claw = R(.75f, 1); twitch = R(.3f, 1.2f) * d.nerves; sway = R(1.5f, 6);
            Colours(d, r); slot = slot < 0 ? CastSystem.Join(this) : slot; posing = true; facing = transform.forward; if (dredger != null) dredger.Rise(); else if (bloom != null) bloom.Rise(); else if (garden != null) garden.Rise();
        }

        void Colours(Kind d, System.Random r)
        {
            float R(float a, float b) { return a + (b - a) * (float)r.NextDouble(); }
            Rows.Set(row, 0, new Vector4(R(.65f, 1) * d.sick, R(.25f, 1) * d.blood, R(.35f, .95f), R(0, 1))); Rows.Set(row, 1, new Vector4(0, 0, 0, d.glow)); Rows.Set(row, 2, new Vector4(d.tatter * R(.4f, 1.1f), 1, 0, kind == "warden" ? .4f : 1)); Rows.Set(row, 51, d.glowColour);
            // clothes: colours a small French town would wear, already faded
            for (int i = 0; i < 3; i++) { var c = Palette.Cloth[r.Next(Palette.Cloth.Length)] * R(.75f, 1.15f); Rows.Set(row, 3 + i, new Vector4(c.r, c.g, c.b, d.uniform ? 0 : 1)); }
            var h = Palette.Hair[r.Next(Palette.Hair.Length)]; Rows.Set(row, 6, new Vector4(h.r, h.g, h.b, 1));
            var tone = Color.Lerp(Color.white, Palette.Rot[r.Next(Palette.Rot.Length)], R(.35f, .9f) * d.sick) * R(.82f, 1.05f); Rows.Set(row, 7, new Vector4(tone.r, tone.g, tone.b, d.eyes));
        }

        float clingFor, clung; Vector3 wall;
        public override void Cling(Vector3 n) { wall = n; clingFor = .2f; }

        public override void Prepare(float dt, ref Pose p, NativeArray<Lay> l)
        {
            clingFor -= dt; bool grips = clingFor > 0; clung = Mathf.MoveTowards(clung, grips ? 1 : 0, dt * 5);
            var c = Motions.clips; float v = (grips ? speed.magnitude : new Vector2(speed.x, speed.z).magnitude) / transform.localScale.x, legs = look.legs;             float vw = Mathf.Max(.25f, c[walk].speed * legs) * pace, vf = Mathf.Max(vw + .2f, c[fast].speed * legs), vr = Mathf.Max(vf + .4f, c[run].speed * legs);
            down = Mathf.MoveTowards(down, Legless || grips ? 1 : 0, dt * (clung > 0 ? 5 : 1.6f)); if (clung > 0) { var f = facing; f.y = 0; transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(f.sqrMagnitude > .01f ? f : Vector3.forward), Quaternion.LookRotation(Vector3.up, wall), Mathf.SmoothStep(0, 1, clung)); }      // on a wall it crawls straight up
            float turn = clung > 0 ? 0 : TurnToFace(dt, down > .5f ? 110 : v > 2.5f ? 420 : 260);
            // which gait: strolling, hurrying or running, never exactly at the same speed as the next one
            float moving = Mathf.Clamp01(v / (.45f * vw)); if (moving < .1f && Mathf.Abs(turn) > 12) moving = .5f; gone = Mathf.MoveTowards(gone, moving, dt * 3.2f);
            wFast = Mathf.MoveTowards(wFast, v > (vw + vf) * .55f ? 1 : 0, dt * 3); wRun = Mathf.MoveTowards(wRun, v > (vf + vr) * .5f ? 1 : 0, dt * 3);
            float drive = Mathf.Max(v, moving > 0 && v < .1f ? .35f : 0);
            idleAt += dt * pace; walkAt += dt * (wFast > .5f ? Rate(drive, vf) : Rate(drive, vw / pace)); runAt += dt * Rate(drive, vr); crawlAt += dt * (v < .05f ? .25f : Mathf.Clamp(v / Mathf.Max(.15f, c[crawl].speed * legs), .4f, 2.2f));
            int n = 0; Lay Put(int clip, float t, float w, int m = Mask.All) { return new Lay { clip = clip, time = t, weight = w, mask = m }; }
            l[n++] = Put(idle, idleAt, 1); if (gone > 0) { if (wFast < 1) l[n++] = Put(walk, walkAt, gone); if (wFast > 0) l[n++] = Put(fast, walkAt, gone * wFast); if (wRun > 0) l[n++] = Put(run, runAt, gone * wRun); }
            if (down > 0) l[n++] = Put(crawl, crawlAt, Mathf.SmoothStep(0, 1, down));
            if (act >= 0)
            {
                actAt += dt * actRate; float len = c[act].Length, left = (len - actAt) / actRate; actW = Mathf.MoveTowards(actW, left > .22f ? 1 : 0, dt * (left > .22f ? 7 : 4.5f)); if (left <= 0 && actW <= 0) { act = -1; acting = ""; }
                else l[n++] = Put(act, Mathf.Clamp(actAt, 0, len), Mathf.SmoothStep(0, 1, actW), down > .5f || gone > .5f && actMask == Mask.All && acting != "leap" ? Mask.Upper : actMask);
            }
            if (stagger >= 0)
            {
                staggerAt += dt * 1.25f; float left = c[stagger].Length - staggerAt; staggerW = Mathf.MoveTowards(staggerW, left > .3f ? .85f : 0, dt * (left > .3f ? 11 : 4)); if (left <= 0) { stagger = -1; staggerW = 0; } else l[n++] = Put(stagger, staggerAt, staggerW, down > .3f ? Mask.Upper : Mask.All);
            }
            p.layers = n; float calm = 1 - down, busy = 1 - .75f * actW; p.spine = lean * calm * busy; p.neck = neck * (1 - .5f * actW) * (1 - .6f * down); p.side = new Vector3(shoulders.x, shoulders.y, shoulders.z * busy * calm * (1 - .8f * wRun));
            p.hitBack = backPush; p.hitHead = headPush; p.jaw = jaw + actW * 14; p.claw = claw; p.twitch = twitch; p.sway = sway; p.seed = oddity; p.lockFeet = 1 - down;
            var d = transform.InverseTransformPoint(target) - new Vector3(0, height * .88f / transform.localScale.x, 0); p.look = d; p.lookW = aiming > 0 || (target - transform.position).sqrMagnitude < 400 ? .55f * busy : 0; if (dredger != null) { dredger.Prepare(dt, v, ref p); p.lookW *= dredger.Busy ? .3f : 1; }
        }
        static float Rate(float v, float own) { return Mathf.Clamp(v / own, .45f, 1.7f); }

        // "attack" "attack2" "roar" "rise" "leap" "spit" "burst"
        public override float Act(string a, float rate = 1)
        {
            if (dredger != null) return dead ? .5f : dredger.Act(a, rate); if (bloom != null) return dead ? .5f : bloom.Act(a, rate); int c = Choose(a); if (c < 0 || dead) return .5f; act = c; acting = a; actAt = 0; actRate = rate * (kind == "runner" && a.StartsWith("attack") ? 1.25f : 1); brew = garden != null && a == "spit" ? garden.Wait : 0; actAt = -brew; actMask = Mask.All; actW = a == "rise" ? 1 : 0; CastSystem.ForgetFeet(slot); return (Motions.clips[c].Length + brew) / actRate;
        }
        int Choose(string a)
        {
            bool heavy = kind == "brute" || kind == "warden"; switch (a)
            {
                case "attack": return heavy ? Motions.Id("bswipe") : F("zatk")[(int)(oddity + (uint)Random.Range(0, 3)) % F("zatk").Length];
                case "attack2": return heavy ? Motions.Id("bsmash") : F("zatk")[(int)(oddity * 3 + (uint)Random.Range(0, 5)) % F("zatk").Length];
                case "roar": return Motions.Id(heavy ? "broar" : "zroar"); case "rise": return F("zrise")[oddity % F("zrise").Length]; case "leap": return Motions.Id(heavy ? "bleap" : "zleap"); case "stomp": return Motions.Id("bstomp"); case "spit": return Motions.Id("zspit"); case "burst": return Motions.Id("zburst"); default: return Motions.Id(a);
            }
        }
        // when the blow of the action now playing lands, in seconds from its start
        public float ContactTime(string a) { if (dredger != null) return dredger.Hit; if (bloom != null) return bloom.Hit; return act >= 0 && acting == a ? (Lands + brew) / actRate : .4f; }
        float Lands => brew > 0 ? Garden.Snap : Motions.clips[act].hit;

        public override void Flinch(in Hit h)
        {
            base.Flinch(h); if (dead || down > .3f) return; float need = kind == "warden" || dredger != null || bloom != null ? 1e9f : kind == "brute" || kind == "armored" ? 90 : 26;
            if (h.force < need || stagger >= 0 && staggerAt < .35f) return; var z = F("zhit"); if (z.Length < 5) return;
            var d = transform.InverseTransformDirection(h.dir); stagger = h.limb == Limb.Head ? z[1] : h.limb >= Limb.ThighL ? z[4] : Mathf.Abs(d.x) < .4f && h.limb <= Limb.Belly ? z[0] : h.limb == Limb.ArmL || h.limb == Limb.ForearmL || d.x > .4f ? z[2] : z[3]; staggerAt = 0; CastSystem.ForgetFeet(slot);
            if (act >= 0 && actAt < .5f) { act = -1; actW = 0; }
        }
        public override void Die(in Hit h) { if (bloom == null) { base.Die(h); return; } if (dead) return; Fall(h); bloom.Die(); }
        public override bool Sever(Limb limb, in Hit h) { return dredger == null && bloom == null && base.Sever(limb, h); }   // steel, and too much of him
        protected override void OnLost(Limb l) { if (l >= Limb.ThighL && !dead) { act = stagger = -1; actW = staggerW = 0; } }
        protected override void Fell() { act = stagger = -1; }
    }

    // what sets the kinds apart
    public class Kind
    {
        public string[] looks; public float scale = 1, width = 1, crooked = 1, nerves = 1, sick = 1, blood = 1, tatter = .7f, glow, eyes; public bool heavy, uniform, reach; public Vector4 glowColour;
    }

    static class Palette
    {
        static Color H(int h) { return new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f).linear; }
        public static readonly Color[] Cloth = { H(0x3d4a5c), H(0x5b4636), H(0x6b6f63), H(0x7a2f2a), H(0x2f3d34), H(0x8a7f68), H(0x43394a), H(0x25303f), H(0x9a8f80), H(0x5e2a35), H(0x4d5a3a), H(0x35312e), H(0x7d6a3e), H(0x567082) };
        public static readonly Color[] Hair = { H(0x1b1613), H(0x2e221a), H(0x4a3524), H(0x6b5136), H(0x8d8680), H(0x3a3734), H(0x9b8157), H(0x5a2d1c) };
        public static readonly Color[] Rot = { H(0xb9c2a0), H(0xa9b0b4), H(0xc4b48c), H(0x9aa58a), H(0xb09aa6), H(0x8e9a9c) };
    }
}

using System.Collections.Generic;
using UnityEngine;

// Aiming, two hands of guns, magazines, mastery.
namespace ZB.Play
{
    public sealed class Gun
    {
        public WeaponDef def; public WeaponModel model; public int ammo, shots; public float timer, reload = -1, reloadTotal = 1, bloom; public bool dry, eager;
    }

    public sealed partial class Hero
    {
        public Vector3 aimPoint { get; private set; } = Vector3.forward * 8;       // what the guns point at
        public Vector3 flatAim { get; private set; } = Vector3.forward;            // the same, along the ground
        public Foe aimFoe { get; private set; }                                    // under the sights, or null
        public bool blockedAim { get; private set; }                               // something stands between the muzzle and the sights
        public readonly Gun[] hands = new Gun[2]; public readonly float[] mastery = new float[Arsenal.All.Count];
        bool sighted; float aimAmount, sinceShot = 9, heardAt; string lastWeapon;
        readonly Dictionary<string, int> spareAmmo = new Dictionary<string, int>();   // what was left in guns put away

        bool TwoGuns => hands[1] != null;
        bool Committed => swing != null && swing.t > swing.contact - .03f && swing.t < swing.contact + .05f;
        public string[] Equipped => hands[1] != null ? new[] { hands[0].def.id, hands[1].def.id } : new[] { hands[0].def.id };
        public int Magazine(WeaponDef d) { return Mathf.RoundToInt(d.magazine * (1 + stats.magazine)); }

        // ---------- aiming: worked out fresh each frame, after the input and before anything uses it ----------
        void Aim()
        {
            sighted = Controls.Held(Do.Aim) && !TwoGuns && !HoldsBlade && move == Move.Free && busy < .1f; Controls.leftTriggerFires = TwoGuns || HoldsBlade;
            if (Run.view == View.Shoulder) AimFromShoulder(); else AimFromAbove();
            float want = sighted ? 1 : sinceShot < .9f || Controls.Held(Do.Fire) || throwing ? .55f : Run.view == View.Top && !Sprinting ? .35f : 0; if (HoldsBlade || Sprinting || move != Move.Free && !dive) want = 0;
            aimAmount = Mathf.MoveTowards(aimAmount, want, Clock.real * (want > aimAmount ? 9 : 4)); if (sighted && !wasSighted) GameDev.Began("aim"); wasSighted = sighted;
        }
        bool wasSighted;

        void AimFromShoulder()
        {
            var ray = Cams.Sight(); float skip = Mathf.Max(0, Vector3.Dot(Chest - ray.origin, ray.direction)); var from = ray.origin + ray.direction * skip; aimFoe = null; var hit = from + ray.direction * 60;
            int n = Geo.Along(from, ray.direction, 95, 0, Layer.Shootable, out var hits);
            for (int i = 0; i < n; i++)
            {
                if (hits[i].collider.gameObject.layer == Layer.Limb) { var f = Combat.FoeOf(hits[i].collider); if (!f || !f.Alive) continue; aimFoe = f; }
                hit = hits[i].point; break;
            }
            aimPoint = hit; flatAim = Geo.Flat(ray.direction).normalized;
            blockedAim = Physics.Linecast(Chest, Vector3.Lerp(Chest, hit, .97f), out var b, Layer.Solid, QueryTriggerInteraction.Ignore) && b.distance < Vector3.Distance(Chest, hit) - .8f;
        }

        void AimFromAbove()
        {
            var chest = Pos + Vector3.up * 1.2f; aimFoe = null; blockedAim = false; Vector3 dir;
            if (Controls.usesPointer && Run.device == "keyboard")
            {
                var ray = Cams.PointerRay(Controls.pointer); int n = Geo.Along(ray.origin, ray.direction, 60, .12f, 1 << Layer.Limb, out var hits);
                for (int i = 0; i < n; i++) { var f = Combat.FoeOf(hits[i].collider); if (f && f.Alive) { aimFoe = f; aimPoint = hits[i].distance > 0 ? hits[i].point : f.Chest; break; } }
                if (!aimFoe && new Plane(Vector3.up, chest - Vector3.up * .3f).Raycast(ray, out float t)) aimPoint = ray.GetPoint(t);
                dir = Geo.Flat(aimPoint - chest); if (dir.magnitude < .5f) dir = facing;
            }
            else
            {
                dir = Cams.Flatten(Controls.stick); if (dir.magnitude < .25f) dir = sinceShot < .7f || sighted || Controls.Held(Do.Fire) ? flatAim : Controls.move.sqrMagnitude > .04f ? Cams.Flatten(Controls.move) : flatAim;
                dir = Assisted(chest, dir.normalized); aimPoint = chest + dir * 9;
            }
            flatAim = dir.normalized; if (!aimFoe) Settle(chest);
        }

        // From above nobody can choose a height, so the shot takes that of the first foe near its line: crawlers and giants are hit in the body.
        void Settle(Vector3 chest)
        {
            Foe best = null; float near = 30;
            foreach (var f in Horde.alive)
            {
                if (!f.Alive) continue; var to = Geo.Flat(f.Pos - chest); float along = Vector3.Dot(to, flatAim); if (along < .3f || along > near) continue;
                if ((to - flatAim * along).magnitude < f.kind.radius + .3f && Geo.Clear(chest, f.Chest)) { best = f; near = along; }
            }
            aimFoe = best; if (best) { float d = Mathf.Max(near, 1); aimPoint = chest + flatAim * d; aimPoint = new Vector3(aimPoint.x, best.Chest.y, aimPoint.z); }
        }

        // Sticks and thumbs: lean toward the target they obviously mean. Never past a third of the way at full strength far away.
        Vector3 Assisted(Vector3 chest, Vector3 dir)
        {
            float k = Settings.Get("assist"); if (k <= 0) return dir; var f = Horde.Best(chest - Vector3.up * 1.2f, dir, 22, 13, true); if (!f) return dir;
            var to = Geo.FlatDir(chest, f.Pos, dir); float off = Vector3.Angle(dir, to); return Vector3.Slerp(dir, to, k * Mathf.InverseLerp(14, 3, off)).normalized;
        }

        // ---------- carrying ----------
        public void Arm(string id) { if (!Arsenal.Has(id) || Progress.WeaponLock(id) != "") id = "carbine"; Carry(id, null); busy = 0; }

        // The only way weapons change hands. Blades are held alone; a second gun needs its training.
        public void Carry(string right, string left)
        {
            if (Arsenal.Get(right).melee || left != null && (Arsenal.Get(left).melee || !Progress.TwoGuns)) left = null;
            if (swing != null) EndSwing();
            bool first = hands[0] == null; if (!first) body.Act("swap", 2);           // the change happens out of sight, half way through
            foreach (var g in hands) PutAway(g);
            hands[0] = Draw(right, 0); hands[1] = left != null ? Draw(left, 1) : null; body.Hold(hands[0].model, hands[1]?.model); Ev.Weapon(right, "draw"); busy = .26f; sinceShot = 9;
        }
        static string AmmoKey(string id, int hand) { return hand == 1 ? id + "/left" : id; }
        Gun Draw(string id, int hand)
        {
            var d = Gear.Tuned(Arsenal.At(id, Arsenal.TierFor(mastery[Arsenal.Get(id).index]))); int look = Gear.IsRelic(id) ? 3 : d.tier; var g = new Gun { def = d, model = Make.Weapon(id, look) }; if (g.model) { g.model.id = id; g.model.tier = look; }
            g.ammo = spareAmmo.TryGetValue(AmmoKey(id, hand), out int left) ? left : Magazine(d); return g;
        }
        void PutAway(Gun g)
        {
            if (g == null) return; spareAmmo[AmmoKey(g.def.id, g == hands[1] ? 1 : 0)] = g.ammo; if (g.model) { Destroy(g.model.gameObject, .5f); } Ev.Weapon(g.def.id, "holster");
        }
        void WeaponKeys()
        {
            if (swing != null && swing.t < swing.cutEnd) return; string now = hands[0].def.id;
            if (Controls.weaponKey >= 0 && Controls.weaponKey < Arsenal.All.Count) Switch(Arsenal.All[Controls.weaponKey].id);
            else if (Controls.Take(Do.NextWeapon)) Switch(Beside(now, 1)); else if (Controls.Take(Do.PrevWeapon)) Switch(Beside(now, -1));
            else if (Controls.Take(Do.LastWeapon) && lastWeapon != null) Switch(lastWeapon); else if (Controls.Take(Do.OffHand)) CycleLeft();
        }
        public void Switch(string id)
        {
            string now = hands[0].def.id; if (id == now) return; if (Progress.WeaponLock(id) != "") { Ev.Ui("deny"); return; }
            lastWeapon = now; Carry(id, hands[1]?.def.id);
        }
        static string Beside(string id, int dir)
        {
            int i = Arsenal.Get(id).index, n = Arsenal.All.Count; for (int k = 0; k < n; k++) { i = (i + dir + n) % n; if (Progress.WeaponLock(Arsenal.All[i].id) == "") return Arsenal.All[i].id; } return id;
        }
        // Left hand: nothing, then each gun in turn, a twin of the right one included.
        void CycleLeft()
        {
            if (!Progress.TwoGuns || HoldsBlade) { Ev.Ui("deny"); return; } int i = hands[1] == null ? -1 : hands[1].def.index;
            for (i++; i < Arsenal.All.Count; i++) if (!Arsenal.All[i].melee && Progress.WeaponLock(Arsenal.All[i].id) == "") break;
            Carry(hands[0].def.id, i < Arsenal.All.Count ? Arsenal.All[i].id : null);
        }
        public void RefillAll() { spareAmmo.Clear(); foreach (var g in hands) if (g != null) { g.ammo = Magazine(g.def); if (g.reload > 0) { g.reload = -1; if (g.model) g.model.Reload(-1); } } }

        // ---------- mastery ----------
        public void Learn(string weapon, float amount)
        {
            int i = Arsenal.Get(weapon).index, before = Arsenal.TierFor(mastery[i]); mastery[i] = Mathf.Min(8000, mastery[i] + amount); int after = Arsenal.TierFor(mastery[i]); if (after == before) return;
            var d = Arsenal.At(weapon, after); Ev.Note(d.name + ", " + (after == 3 ? d.signature : Arsenal.TierNames[after]) + "||" + d.name + ", " + (after == 3 ? d.signature : after == 2 ? "élite" : "modifiée"), (after == 3 ? d.feature : d.mods[after - 1]) + "||Nouvelles pièces montées"); Ev.Ui("level"); rumble.Play(.15f, .4f, 150); evolved = true;
        }
        bool evolved;
        // New tier: same gun in the hand, new parts. Waits until the hands are free.
        void Evolve()
        {
            if (!evolved || swing != null || move != Move.Free || hands[0].reload > 0 || hands[1] != null && hands[1].reload > 0) return; evolved = false; bool changed = false;
            foreach (var g in hands) { if (g == null) continue; int t = Arsenal.TierFor(mastery[g.def.index]); if (t == g.def.tier) continue; g.def = Gear.Tuned(Arsenal.At(g.def.id, t)); changed = true; }
            if (changed) { float keep = busy; Carry(hands[0].def.id, hands[1]?.def.id); busy = keep; }
        }

        // ---------- shooting ----------
        void Guns(float dt)
        {
            sinceShot += dt; Evolve(); if (hands[0] == null) return;
            bool reloadAll = Controls.Take(Do.Reload); Fire(hands[0], 0, Do.Fire, reloadAll, dt); if (hands[1] != null) Fire(hands[1], 1, Do.Aim, reloadAll, dt);
            var r = hands[0]; var l = hands[1]; rumble.Hold(r.def, l != null ? l.def : r.def.melee ? r.def : null, Controls.Held(Do.Fire), l != null && Controls.Held(Do.Aim), r.reload > 0 || !r.def.melee && r.ammo == 0);
        }

        void Fire(Gun g, int hand, Do trigger, bool askReload, float dt)
        {
            if (g.def.melee) return; g.timer -= dt; g.bloom = Mathf.Max(0, g.bloom - dt * .11f); int size = Magazine(g.def);
            if (g.reload > 0) { Reloading(g, dt, size); if (g.reload > 0 && !(g.ammo > 0 && Controls.Down(trigger) && g.reload > g.reloadTotal * .45f)) { if (Controls.Down(trigger)) g.eager = true; return; } StopReload(g); }
            bool pulled = Controls.Held(trigger) || Controls.Wants(trigger, move == Move.Dodge ? .45f : .16f) || AutoFire(g) || g.eager; g.eager = false; if (!pulled) g.dry = false;
            bool hindered = busy > 0 || staggerFor > 0 || throwing || move == Move.Vault || move == Move.Finish || move == Move.Dodge && !dive && moveT < moveLength * dodgeFireAt;
            if ((askReload && g.ammo < size || g.ammo <= 0 && (pulled || Settings.On("autoreload")) && g.timer < -.12f) && !hindered) { if (g.ammo <= 0 && pulled && !g.dry) { g.dry = true; Ev.Weapon(g.def.id, "empty"); } StartReload(g); return; }
            if (!pulled || hindered || g.timer > 0 || g.ammo <= 0) return;
            float interval = g.def.interval * stats.fire * (overdriveFor > 0 ? .5f : 1); g.timer = g.timer > -dt ? g.timer + interval : interval; Controls.Used(trigger); Shoot(g, hand);
        }
        bool AutoFire(Gun g)
        {
            if (!Settings.On("autofire") || Controls.Held(Do.Sprint)) return false; if (Run.view == View.Shoulder) return aimFoe && Geo.FlatDistance(aimFoe.Pos, Pos) < g.def.range * 1.3f;
            return aimFoe && Geo.FlatDistance(aimFoe.Pos, Pos) < g.def.range;
        }

        void Shoot(Gun g, int hand)
        {
            var d = g.def; g.ammo--; g.shots++; sinceShot = 0; busy = Mathf.Min(busy, 0); if (Run.view == View.Shoulder || sighted) facing = Vector3.Slerp(facing, flatAim, .6f);
            var from = Muzzle(g); var target = aimPoint; if (Run.view == View.Top && aimFoe && d.headLuck > 0 && !aimFoe.kind.boss && Rng.Chance(d.headLuck)) target = aimFoe.Head;
            var dir = target - from; if (Vector3.Dot(dir, flatAim) < .6f) dir = Run.view == View.Shoulder ? Cams.Sight().direction : flatAim; dir.Normalize();
            float damage = d.damage * stats.damage * (crossfireFor > 0 ? 1.25f : 1); bool explodes = d.id == "revolver" && d.tier == 3 && g.shots % 4 == 0; float pad = Run.view == View.Top ? .16f : Run.device == "keyboard" ? .03f : .03f + .07f * Settings.Get("assist");
            if (g.model) g.model.Fire(); Ev.Shot(d.id, from, dir);
            for (int i = 0; i < d.pellets; i++)
            {
                var way = Scatter(dir, g);
                if (d.id == "flame") Shots.Flame(from, way, d, damage); else if (d.id == "launcher") Shots.Shell(from, Run.view == View.Top ? Lob(from, target, d) : way, d, damage); else if (d.id == "arc") Shots.Arc(from, way, d, damage, aimFoe); else Shots.Bullet(from, way, d, damage, pad, explodes, aimFoe);
            }
            g.bloom = Mathf.Min(.07f, g.bloom + d.bloom * (sighted ? .55f : 1)); body.Recoil = Mathf.Clamp01(.18f + d.kick / 3.6f); Cams.Kick(d, dir, sighted, hand); Fumble(d, hand);
            if (Time.time > heardAt) { heardAt = Time.time + .2f; Horde.Hear(Pos, 28); } GameDev.Fired(d.id);
        }
        void Fumble(WeaponDef d, int hand) { float k = 1 + d.tier * .04f; int ms = d.interval < .2f ? Mathf.Min(d.ms, (int)(d.interval * 550)) : d.ms; rumble.Play(Mathf.Min(1, d.low * k), Mathf.Min(1, d.high * k), ms); }

        Vector3 Scatter(Vector3 dir, Gun g)
        {
            float wide = (g.def.spread + g.bloom) * (sighted ? .45f : 1) * (velocity.sqrMagnitude > 9 && Run.view == View.Shoulder ? 1.35f : 1); if (g.def.pellets > 2) wide = g.def.spread * (sighted ? .75f : 1);
            var right = Vector3.Cross(Vector3.up, dir).normalized; var up = Vector3.Cross(dir, right); return (dir + right * (Rng.Bell * wide) + up * (Rng.Bell * wide * (Run.view == View.Top ? .3f : 1))).normalized;
        }
        // From above, a shell is thrown so that it comes down where the sights are.
        static Vector3 Lob(Vector3 from, Vector3 to, WeaponDef d)
        {
            float x = Geo.FlatDistance(from, to), t = Mathf.Max(.05f, x / d.speed); var flat = Geo.FlatDir(from, to, Vector3.forward); float up = (to.y - .6f - from.y) / t + 4.5f * t - 1.6f; return (flat * d.speed + Vector3.up * up) / d.speed;
        }
        // The barrel, unless it pokes through a wall: then the chest, so nobody shoots through masonry.
        Vector3 Muzzle(Gun g)
        {
            var c = Pos + Vector3.up * Mathf.Min(1.25f, body.height * .7f); if (!g.model || !g.model.muzzle) return c + flatAim * .5f;
            var m = g.model.muzzle.position; return (m - c).sqrMagnitude < 2.6f && Geo.Clear(c, m) ? m : c + flatAim * .15f;
        }

        // ---------- reloading ----------
        void StartReload(Gun g)
        {
            g.reload = g.reloadTotal = g.def.reload * Mathf.Max(.2f, stats.reload); Play("reload", g.reloadTotal); Ev.Weapon(g.def.id, "reload"); GameDev.Began("reload");
        }
        void Reloading(Gun g, float dt, int size)
        {
            g.reload -= dt; if (g.model) g.model.Reload(g.reload > 0 ? 1 - g.reload / g.reloadTotal : -1); if (g.reload > 0) return;
            g.reload = -1; g.ammo = size; g.bloom = 0; Heal(stats.reloadHeal); Ev.Weapon(g.def.id, "reloaded"); rumble.Play(.12f, .3f, 65);
        }
        static void StopReload(Gun g) { if (g.reload <= 0) return; g.reload = -1; if (g.model) g.model.Reload(-1); }
    }
}

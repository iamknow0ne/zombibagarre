using System.Collections;
using System.Text;
using UnityEngine;
using ZB.Play;

// Self-checks that play the real game for a few seconds each: every weapon at every tier, every throwable, every card, vaulting, finishing.
// GameDev.State keeps count of errors meanwhile; the outcome lands in Trials.report and Captures/trials.txt.
namespace ZB
{
    public static class Trials
    {
        public static string report = ""; public static bool running; public static float dealt; static readonly StringBuilder say = new StringBuilder(); static Feed feed;

        public static string Go(string what = "all", string view = "top") { Game.I.StartCoroutine(Run_(what, view)); return "running"; }
        static IEnumerator Run_(string what, string view)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Bot.on = false; GameDev.Start("rook", "carbine", view); yield return null; GameDev.Quiet(); GameDev.god = true; Settings.Find("sandbox").value = 1; yield return new WaitForSeconds(.3f);
            if (what == "all" || what == "weapons") yield return Weapons(); if (what == "all" || what == "throw") yield return Throwing(); if (what == "all" || what == "cards") AllCards(); if (what == "all" || what == "moves") yield return Moves(); if (what == "all" || what == "foes") yield return Each(); if (what == "all" || what == "inputs") yield return Taps();
            Settings.Find("sandbox").value = 0; GameDev.god = false; Controls.feed = null; report = say.ToString(); System.IO.File.WriteAllText("Captures/trials.txt", report); running = false; GameDev.Quiet();
        }

        // For stills: the card page and the end of the hero, at once.
        // Any page of the menu, for stills: play, survivor, arsenal, outfit.
        public static string Menu(string p) { Ui.UiRoot.I.Push(p == "play" ? new Ui.PlayPage() : p == "outfit" ? new Ui.OutfitPage() : p == "dossier" ? new Ui.DossierPage() : (Ui.Page)new Ui.SurvivorPage()); return p; }
        public static string Lob(string id) { Shots.Throw(id, Hero.I.Pos + Vector3.up * 1.5f, new Vector3(0, 6, 22)); return id; }       // straight out to sea at the harbour
        // The light of the way out, where the hero stands.
        static GameObject flare; public static string Flare() { if (flare) Object.Destroy(flare); flare = Supplies.Beacon(Hero.I.Pos, new Color(.45f, 1, .65f), 14); var l = flare.GetComponent<Light>(); return l.intensity + " over " + l.range + " m"; }
        public static string Win() { Match.Won(); return Run.phase; }
        public static string Quit() { Cmd.Quit(); return Run.phase; }
        public static string Pause() { Cmd.Pause(); return Run.phase; }
        public static string Greet(string who) { if (System.Array.IndexOf(Folk.Ids, who) >= 0) Folk.Meet(who); return who; }
        public static string Page(string p) { if (p == "none") Cmd.Resume(); else Game.I.OpenPage(p); return Run.phase; }
        public static string Cards() { Match.Cleared(); Run.wave = Mathf.Max(3, Run.wave); ZB.Cards.Roll(Run.wave, Hero.I.Equipped, Hero.I.stats, id => 0); Game.I.Enter("cards"); return Run.offer.Count + " cards"; }
        public static string Kill() { GameDev.god = false; Hero.I.Hurt(new Hit { amount = 9999, force = 60, type = Dmg.Blunt, dir = Vector3.forward, normal = Vector3.back, weapon = "" }); return Run.health + ""; }

        static void Fresh() { GameDev.Quiet(); Hero.I.Place(Town.I.start); Hero.I.RefillAll(); feed.Clear(); dealt = 0; }
        static void Line(string s) { say.AppendLine(s); report = say.ToString(); }

        // Eight walkers coming on, four seconds of trigger: damage a second, kills, and time to the first kill.
        static IEnumerator Weapons()
        {
            foreach (var w in Arsenal.All) for (int tier = 0; tier < 4; tier += 3)
            {
                Fresh(); GameDev.Give(w.id, tier); yield return new WaitForSeconds(.35f); Point(); GameDev.Spawn("walker", 8, w.melee ? 3 : 7); yield return new WaitForSeconds(.4f); foreach (var f in Horde.alive) f.Wake(); int kills = Run.kills; float t = 0, first = -1; dealt = 0; bool tap = false;
                while (t < 4) { t += Time.deltaTime; Aim(); tap = !tap; feed.Hold(Do.Fire, !w.melee || tap); if (first < 0 && Run.kills > kills) first = t; yield return null; }
                feed.Clear(); Line(w.id.PadRight(9) + " tier " + tier + "  " + (dealt / 4).ToString("0").PadLeft(4) + " a second, " + (Run.kills - kills) + " kills, first after " + first.ToString("0.0") + " s"); yield return new WaitForSeconds(.2f);
            }
            Fresh(); GameDev.Give("smg", 0, "smg"); yield return new WaitForSeconds(.35f); GameDev.Spawn("walker", 8, 7); int k = Run.kills; dealt = 0; for (float t = 0; t < 4; t += Time.deltaTime) { Aim(); feed.Hold(Do.Fire, true); feed.Hold(Do.Aim, true); yield return null; } Line("smg twice         " + (dealt / 4).ToString("0") + " a second, " + (Run.kills - k) + " kills");
        }
        static void Point() { feed.aim = new Vector2(0, 1); }
        static void Aim()
        {
            var h = Hero.I; Foe best = null; float near = 99; foreach (var f in Horde.alive) if (f.Alive && !f.Untouchable) { float d = Geo.FlatDistance(f.Pos, h.Pos); if (d < near) { near = d; best = f; } } if (!best) return; var to = Geo.FlatDir(h.Pos, best.Pos, h.facing);
            if (Run.view == View.Top) { var c = Cams.Forward; feed.aim = new Vector2(to.x * c.z - to.z * c.x, to.x * c.x + to.z * c.z); }
            else { var ray = Cams.Sight(); var want = Quaternion.LookRotation(best.Chest - ray.origin).eulerAngles; var now = Quaternion.LookRotation(ray.direction).eulerAngles; feed.look = new Vector2(Mathf.DeltaAngle(now.y, want.y), -Mathf.DeltaAngle(now.x, want.x)) * .3f; }
        }

        static IEnumerator Throwing()
        {
            foreach (var t in Ordnance.All)
            {
                Fresh(); GameDev.Give("carbine"); Hero.I.throwable = t.id; Hero.I.grenades = 5; yield return new WaitForSeconds(.4f); Point(); GameDev.Spawn("walker", 9, 7); yield return new WaitForSeconds(.3f); int kills = Run.kills; for (float s = 0; s < .5f; s += Time.deltaTime) { Aim(); feed.Hold(Do.Throw, true); yield return null; } feed.Hold(Do.Throw, false); yield return new WaitForSeconds(3);
                int slowed = 0, burning = 0; foreach (var f in Horde.alive) { if (f.Slowed) slowed++; if (f.burning > 0) burning++; } Line(t.id.PadRight(9) + " " + dealt.ToString("0") + " damage, " + (Run.kills - kills) + " kills, " + slowed + " slowed, " + burning + " burning, left " + Hero.I.grenades);
            }
        }

        static void AllCards()
        {
            int bad = 0; foreach (var f in ZB.Cards.All) { var before = JsonUtility.ToJson(Copy(Hero.I.stats)); for (int r = 1; r <= 4; r++) { var c = ZB.Cards.Offer(f, r); if (string.IsNullOrEmpty(c.text) || c.text.Contains("NaN")) { bad++; Line("card without text: " + f.id); } Match.Give(f.id); } if (f.id != "workshop" && before == JsonUtility.ToJson(Copy(Hero.I.stats))) { bad++; Line("card changes nothing: " + f.id); } }
            Line(ZB.Cards.All.Count + " cards, " + bad + " faults; health " + Hero.I.stats.maxHealth + ", damage x" + Hero.I.stats.damage.ToString("0.00") + ", speed " + Hero.I.stats.speed.ToString("0.0")); Run.owned.Clear(); Hero.I.Rebuild();
            for (int w = 1; w <= 12; w += 3) { ZB.Cards.Roll(w, Hero.I.Equipped, Hero.I.stats, id => 0); Line("wave " + w + " offers " + string.Join(", ", Run.offer.ConvertAll(c => c.name + " " + c.rarity))); } Run.offer.Clear();
        }
        [System.Serializable] sealed class Sheet { public float a, b, c, d, e, f, g, h, i, j, k, l, m, n, o, p, q, r, s, t, u, v, w, x, y, z, a1, b1, c1, d1, e1; }
        static Sheet Copy(Stats s) { return new Sheet { a = s.maxHealth, b = s.speed, c = s.damage, d = s.dodgeWait, e = s.reload, f = s.fire, g = s.resistance + s.cardResistance, h = s.regen, i = s.lifeSteal, j = s.TotalCrit, k = s.critPower, l = s.magazine, m = s.burn, n = s.frost, o = s.blast, p = s.blastRadius, q = s.pickup, r = s.pierce, s = s.waveGrenades, t = s.waveShield, u = s.elite, v = s.close, w = s.far, x = s.wounded, y = s.slice, z = s.fireDamage, a1 = s.electric, b1 = s.slowed + s.dodgeShield, c1 = s.ambush + s.reloadHeal, d1 = s.supplyHeal, e1 = s.mastery + s.cacheBonus }; }

        public static string OverAt(float x, float z)
        {
            var b = new StringBuilder(); for (int i = 0; i < 12; i++) { var dir = Geo.FromYaw(i * 30); var from = new Vector3(x, 0, z) - dir * 1.1f; bool hit = Physics.SphereCast(from + Vector3.up * .45f, .12f, dir, out var f, 1.2f, Layer.Solid); bool ok = Nav.Over(from, dir, 1.2f, 1.25f, out var top, out var land); b.AppendLine(i * 30 + " hit " + hit + " " + (hit ? f.collider.name + " n " + f.normal + " d " + f.distance.ToString("0.00") : "") + " over " + ok + " top " + top.y.ToString("0.00")); } return b.ToString();
        }

        // One of each kind against a hero who only stands there: every attack has to arrive.
        static IEnumerator Each()
        {
            GameDev.god = false;
            foreach (var kind in new[] { "walker", "runner", "brute", "spitter", "armored", "volatile", Run.town == "port-des-cendres" ? "dredger" : Run.town == "les-serres" ? "bloom" : "warden" })
            {
                Fresh(); GameDev.Give("carbine"); GameDev.hitsTaken = 0; GameDev.Spawn(kind, 1, 9); foreach (var f in Horde.alive) f.Wake(); float t = 0, first = -1, hurt = Match.damageTaken; string moods = ""; Foe.Mind last = Foe.Mind.Rise;
                while (t < (FoeKind.Get(kind).boss ? 32 : 14)) { t += Time.deltaTime; Hero.I.health = 100; foreach (var f in Horde.alive) if (f.mind != last) { last = f.mind; if (moods.Length < 160) moods += last + " "; } if (first < 0 && GameDev.hitsTaken > 0) first = t; yield return null; }
                Line(kind.PadRight(9) + " hits " + GameDev.hitsTaken + ", first after " + first.ToString("0.0") + " s, damage " + (Match.damageTaken - hurt).ToString("0") + "  " + moods);
            }
            GameDev.god = true;
        }

        // The whole road: last wave, extraction, victory, on into endless, death, restart, back to the menu.
        public static string Loop() { Game.I.StartCoroutine(LoopRun()); return "running"; }
        static IEnumerator LoopRun()
        {
            running = true; say.Clear(); Bot.on = false; feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; GameDev.Start(); yield return null; GameDev.god = true; Match.Give("damage"); GameDev.Jump(8); yield return new WaitForSeconds(4);
            for (float t = 0; t < 90 && !Match.extracting; t += Time.deltaTime) { Slay(); yield return null; } Check("wave 8 cleared, exit opens", Match.extracting && Run.kills > 20 && Run.boss == null);
            Hero.I.Place(Match.exit); yield return Wait(8, "won"); Check("extraction leads to victory", Run.phase == "won"); if (Town.I.id == "saint-roch") Check("the next town is open", Campaign.Opened("port-des-cendres") && Campaign.Next?.id == "port-des-cendres"); int score = Run.score;
            Cmd.Resume(); yield return Wait(2, "cards"); Check("endless offers cards", Run.phase == "cards" && Run.offer.Count == 3); int had = Run.owned.Count; Run.Pick(-1); Run.Pick(0); yield return null; Check("card taken, play resumes", Run.phase == "play" && (Run.owned.Count == had + 1 || Run.owned.Count == had) && Run.offer.Count == 0);
            Run.lull = .2f; yield return new WaitForSeconds(4); Check("wave 9 runs", Run.wave == 9 && Waves.Fighting && Horde.alive.Count > 0 && Run.score >= score); for (float t = 0; t < 120 && Waves.Fighting; t += Time.deltaTime) { Slay(); yield return null; } yield return Wait(6, "cards"); Check("endless goes on: cards, no exit", Run.phase == "cards" && !Match.extracting); Run.Pick(1); yield return null;
            Cmd.Pause(); yield return null; Check("pause stops time", Run.phase == "pause" && Time.timeScale == 0); Cmd.Resume(); yield return null; Check("resume", Run.phase == "play");
            GameDev.god = false; Hero.I.Hurt(new Hit { amount = 9999, force = 10, type = Dmg.Blunt, dir = Vector3.forward, normal = Vector3.back, weapon = "" }); yield return Wait(8, "dead"); Check("death", Run.phase == "dead");
            Cmd.Restart(); yield return null; yield return null; Check("restart is clean", Run.phase == "play" && Hero.I.Alive && Run.kills == 0 && Run.wave == 0 && Run.score == 0 && Run.owned.Count == 0 && Horde.alive.Count == 0 && Time.timeScale == 1 && !Match.endless && Run.waves == 8 && Run.boss == null);
            yield return new WaitForSeconds(6); Check("wave 1 after restart", Run.wave == 1 && Waves.Fighting); Cmd.Quit(); yield return null; Check("back to the menu", Run.phase == "menu" && !Hero.I && Horde.alive.Count == 0);
            Controls.feed = null; report = say.ToString(); System.IO.File.WriteAllText("Captures/trials.txt", report); running = false;
        }
        static void Slay() { for (int i = 0; i < Horde.alive.Count; i++) { var f = Horde.alive[i]; if (f.Alive && f.mind != Foe.Mind.Rise) f.Hurt(new Hit { amount = f.maxHealth, force = 50, type = Dmg.Bullet, point = f.Chest, dir = Vector3.forward, normal = Vector3.back, limb = Limb.Chest, weapon = "" }); } }
        static IEnumerator Wait(float seconds, string phase) { for (float t = 0; t < seconds && Run.phase != phase; t += Mathf.Min(.02f, Time.unscaledDeltaTime)) yield return null; }
        static void Check(string what, bool ok) { Line((ok ? "ok    " : "FAILS ") + what + (ok ? "" : "  (" + GameDev.State() + ")")); }

        // From here up to the best roof around, in stills Captures/roof00.. ; says where it went and where the hero stands after.
        public static string Roof(string view, float x, float z, string name = "roof") { Game.I.StartCoroutine(RoofRun(view, x, z, name)); return "running"; }
        static IEnumerator RoofRun(string view, float x, float z, string name)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Rooftops.on = Launcher.lent = true; GameDev.Quiet(); GameDev.At(x, z); yield return null; Anchor best = default; float yaw = 0;
            for (int a = 0; a < 360; a += 15) if (Rooftops.Find(Hero.I.Pos, Geo.FromYaw(a), out var c) && c.house && c.land.y - Hero.I.Pos.y > (best.on ? best.land.y - Hero.I.Pos.y : 2) && c.length > 7) { best = c; yaw = Geo.Yaw(c.dir); }
            if (!best.on) { report = "no roof near " + Hero.I.Pos; running = false; yield break; }
            GameDev.View(view); GameDev.Hook(true); yield return null; GameDev.At(x, z, yaw); yield return new WaitForSeconds(1.2f); Hero.I.hookAt = best; GameDev.Strip(name, 20, 4); yield return null; yield return null; feed.Hold(Do.Hook, true); if (!Hero.I.Hooking) Line(Hero.I.Hook(best.dir)); yield return null; feed.Clear(); float t = 0; while (Hero.I.Hooking && t < 4) { t += Time.deltaTime; yield return null; }
            Line("up in " + t.ToString("0.00") + " s, stands at " + Hero.I.Pos.ToString("0.0") + " on roof " + Hero.I.OnRoof + ", " + Rooftops.Above(Hero.I.Pos).ToString("0.0") + " m above the street, slope of " + best.house.plan.roof + (Hero.I.OnRoof ? "" : ", stopped by " + Rooftops.stoppedBy)); yield return new WaitForSeconds(1.5f); Eye.file = "Captures/" + name + "_up.jpg"; yield return new WaitForSeconds(.4f); Controls.feed = null; report = say.ToString(); running = false;
        }

        // Everything one can do at the edge of a roof: walk, dodge, run over it, let go of the line, lose the wall in between, and the house going down.
        public static string Edges(float x, float z) { Game.I.StartCoroutine(EdgesRun(x, z)); return "running"; }
        static IEnumerator EdgesRun(float x, float z)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Rooftops.on = Launcher.lent = true; GameDev.Quiet(); GameDev.god = false; GameDev.View("top"); GameDev.At(x, z); yield return new WaitForSeconds(.6f); var h = Hero.I; Anchor best = default;
            for (int a = 0; a < 360; a += 15) if (Rooftops.Find(h.Pos, Geo.FromYaw(a), out var c) && c.land.y - h.Pos.y > (best.on ? best.land.y - h.Pos.y : 2)) best = c;
            if (!best.on) { report = "no roof near"; running = false; yield break; } var street = -best.dir; float lost;
            void Way(Vector3 d) { var f = Cams.Forward; feed.move = new Vector2(Vector3.Dot(d, new Vector3(f.z, 0, -f.x)), Vector3.Dot(d, f)); }
            string Now() => "stands at " + h.Pos.ToString("0.0") + ", roof " + h.OnRoof + ", " + (lost - h.health).ToString("0") + " lost";
            IEnumerator Up() { feed.Clear(); h.RefillAll(); h.health = h.stats.maxHealth; h.Place(best.land); yield return new WaitForSeconds(.5f); lost = h.health; }
            lost = 0; yield return Up(); Way(street); yield return new WaitForSeconds(1.6f); Line("walk    " + Now());
            yield return Up(); Way(street); yield return null; feed.Hold(Do.Dodge, true); yield return new WaitForSeconds(.1f); feed.Hold(Do.Dodge, false); string way = ""; for (int i = 0; i < 12; i++) { way += (h.Dodging ? " D" : " ") + (h.Sprinting ? "S" : "") + (h.OnRoof ? "r" : "") + h.Pos.ToString("0.0"); yield return new WaitForSeconds(.1f); } Line("dodge   " + Now() + way);
            yield return Up(); Way(street); feed.Hold(Do.Sprint, true); yield return new WaitForSeconds(2.2f); Line("run     " + Now()); feed.Clear(); yield return new WaitForSeconds(1.5f);
            foreach (bool cut in new[] { false, true })
            {
                h.health = h.stats.maxHealth; lost = h.health; GameDev.At(x, z); yield return new WaitForSeconds(.6f); h.Hook(best.dir); float t = 0; while (h.Hooking && h.Pos.y < best.land.y * .55f && t < 3) { t += Time.deltaTime; yield return null; } GameObject wall = null; float at = h.Pos.y;
                if (cut) { wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = LayerMask.NameToLayer("Default"); wall.transform.position = h.Pos + Vector3.up * 3.2f; wall.transform.localScale = new Vector3(4, .4f, 4); Physics.SyncTransforms(); } else { feed.Hold(Do.Hook, true); yield return null; yield return null; feed.Clear(); }
                yield return new WaitForSeconds(1.6f); Line((cut ? "blocked " : "let go  ") + "at " + at.ToString("0.0") + " m, " + Now() + ", path " + Nav.Sample(h.Pos, out _, 1)); if (wall) Object.Destroy(wall);
            }
            if (!best.house) { feed.Clear(); Controls.feed = null; report = say.ToString(); running = false; yield break; } yield return Up(); Game.I.StartCoroutine(best.house.Fall()); float low = 0; for (float t = 0; t < 6; t += Time.deltaTime) { low = Mathf.Min(low, h.Pos.y); yield return null; } Line("house   " + Now() + ", never below " + low.ToString("0.0")); Way(street); yield return new WaitForSeconds(3); Line("out     " + Now() + ", path " + Nav.Sample(h.Pos, out _, 1));
            feed.Clear(); Controls.feed = null; report = say.ToString(); running = false;
        }

        static void Aim(float yaw) { var d = Geo.FromYaw(yaw); var f = Cams.Forward; feed.aim = new Vector2(Vector3.Dot(d, new Vector3(f.z, 0, -f.x)), Vector3.Dot(d, f)); GameDev.Turn(yaw); }
        // The launcher itself: not there, found, bought, what waits on the roofs, and the second use on each kind.
        public static string Finds(float x, float z, float yaw) { Game.I.StartCoroutine(FindsRun(x, z, yaw)); return "running"; }
        static IEnumerator FindsRun(float x, float z, float yaw)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; int had = Progress.CountOf("launcher"); Progress.SetCount("launcher", 0); Rooftops.on = true; Launcher.lent = false; GameDev.Quiet(); GameDev.god = true; GameDev.View("top"); var h = Hero.I;
            GameDev.At(x, z, yaw); GameDev.Turn(yaw); yield return new WaitForSeconds(.6f); Check("nothing to throw without it", !h.hookReady && !Launcher.Owned); Check("it is for sale", Folk.Wares("mara").Exists(o => o.title == "ware.hook"));
            Supplies.Clear(); Supplies.Crates(1); if (Supplies.NearestCrate(h.Pos, out var box)) { h.Place(box + Vector3.right); yield return new WaitForSeconds(.3f); feed.Hold(Do.Interact, true); yield return new WaitForSeconds(1.2f); feed.Clear(); } Check("the first crate holds it", Launcher.Owned); Check("no longer for sale", !Folk.Wares("mara").Exists(o => o.title == "ware.hook"));
            GameDev.At(x, z, yaw); Aim(yaw); yield return new WaitForSeconds(.6f); Check("now there is something to bite", h.hookReady); Supplies.Clear(); int found = 0; string where = ""; for (int i = 0; i < 6; i++) { Supplies.Clear(); Supplies.RoofCrate(); if (Supplies.NearestCrate(h.Pos, out box)) { found++; where += " " + box.ToString("0") + "+" + Rooftops.Above(box).ToString("0"); } yield return null; } Line("crates on roofs " + found + " of 6:" + where);
            string calls = ""; for (int i = 0; i < 6; i++) { string c = Street.Force(i % 2 == 0 ? "cache" : "relay"); calls += " | " + c; yield return null; } Line("calls" + calls); Street.Force("");
            foreach (var kind in new[] { "walker", "runner", "spitter", "armored", "brute" })
            {
                GameDev.Quiet(); GameDev.At(12, 6, 90); yield return new WaitForSeconds(2.4f); var p = h.Pos + Vector3.right * 8; if (!Nav.Sample(p, out p, 3)) continue; var f = Horde.Spawn(kind, p, 3); if (!f) continue; f.Wake(); float t = 0; while (f.mind == Foe.Mind.Rise && t < 5) { t += Time.deltaTime; yield return null; }
                Aim(Geo.Yaw(Geo.FlatDir(h.Pos, f.Pos, Vector3.right))); h.hookNone = true; yield return new WaitForSeconds(.2f); Aim(Geo.Yaw(Geo.FlatDir(h.Pos, f.Pos, Vector3.right))); yield return null; float d = Geo.FlatDistance(h.Pos, f.Pos); feed.Hold(Do.Hook, true); yield return null; yield return null; feed.Clear(); yield return new WaitForSeconds(.9f); h.hookNone = false; Line("pull " + kind.PadRight(8) + " from " + d.ToString("0.0") + " m to " + Geo.FlatDistance(h.Pos, f.Pos).ToString("0.0") + " m, " + f.mind + (f.Plated ? ", plated" : ""));
            }
            GameDev.Quiet(); Progress.SetCount("launcher", had); feed.Clear(); Controls.feed = null; report = say.ToString(); running = false;
        }

        // A brute from thirteen places in town: how often the gate he is offered lets him through, and how far he then comes.
        public static string Gates() { Game.I.StartCoroutine(GatesRun()); return "running"; }
        static IEnumerator GatesRun()
        {
            running = true; say.Clear(); GameDev.god = true; int came = 0, places = 0; string far = ""; int swaps = Waves.swapped; var from = new System.Collections.Generic.List<Vector3>(Town.I.caches); from.Insert(0, Town.I.start);
            foreach (var p in from) { if (places == 13) break; places++; GameDev.Quiet(); Hero.I.Place(p); yield return new WaitForSeconds(.4f); GameDev.Jump(5); Foe big = null; for (float t = 0; t < 40 && !big; t += Time.deltaTime) { foreach (var f in Horde.alive) if (f.kind.id == "brute") big = f; yield return null; } if (big) { came++; far += " " + Geo.FlatDistance(big.Pos, Hero.I.Pos).ToString("0"); } else far += " -"; }
            Line("brutes in wave 5 from " + places + " places: came at " + came + ", metres" + far + "; sent back in line " + (Waves.swapped - swaps) + ", from a gate further away " + Waves.afar); GameDev.Quiet(); report = say.ToString(); running = false;
        }

        // Clears the last wave and walks out, as far as the page that says so.
        public static string Victory() { Game.I.StartCoroutine(VictoryRun()); return "running"; }
        static IEnumerator VictoryRun()
        {
            running = true; say.Clear(); Bot.on = false; feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; GameDev.god = true; GameDev.Jump(Campaign.TownWaves); for (float t = 0; t < 120 && !Match.extracting; t += Time.deltaTime) { Slay(); yield return null; }
            Hero.I.Place(Match.exit); yield return Wait(12, "won"); Controls.feed = null; Line(Run.phase + " in " + Run.town + ", next " + (Campaign.Next?.id ?? "none") + ", opened " + string.Join(",", Progress.P.towns)); report = say.ToString(); running = false;
        }

        // Nobody is left behind: the light walled in, the light under the house he stands on, nobody gets nearer, and himself shut in.
        public static string Lost(float x, float z) { Game.I.StartCoroutine(LostRun(x, z)); return "running"; }
        static GameObject Ring(Vector3 at, float r, float height)
        {
            var g = new GameObject("ring"); g.transform.SetParent(Town.I.transform, true); for (int i = 0; i < 10; i++) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(g.transform, true); var d = Geo.FromYaw(i * 36); b.transform.position = at + d * r + Vector3.up * height / 2; b.transform.rotation = Quaternion.LookRotation(d); b.transform.localScale = new Vector3(r * .72f, height, .5f); }
            Physics.SyncTransforms(); ZB.Ways.Changed(new Bounds(at, Vector3.one * (r * 2 + 3))); return g;
        }
        static IEnumerator LostRun(float x, float z)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Rooftops.on = Launcher.lent = true; GameDev.Quiet(); GameDev.god = true; GameDev.View("top"); var h = Hero.I; float patience = WayOut.Patience;
            GameDev.At(x, z); yield return new WaitForSeconds(1); var home = h.Pos; Nav.Sample(home + new Vector3(9, 0, 0), out var spot, 4);
            // 1 the light behind rubble
            var ring = Ring(spot, 3.4f, 3); yield return new WaitForSeconds(3); Match.Extraction(spot); var first = Match.exit; float t = 0; while (t < 25 && Geo.FlatDistance(Match.exit, first) < 1) { t += Time.deltaTime; yield return null; } Check("walled in: the light moved after " + t.ToString("0") + " s, " + Geo.FlatDistance(Match.exit, h.Pos).ToString("0") + " m away, a way there " + WayOut.Route(h.Pos, Match.exit), t < 25 && WayOut.Route(h.Pos, Match.exit));
            Object.Destroy(ring); yield return null; ZB.Ways.Changed(new Bounds(spot, Vector3.one * 12)); yield return new WaitForSeconds(3);
            // 2 on a roof, the light at the foot of the house
            Anchor best = default; for (int a = 0; a < 360; a += 15) if (Rooftops.Find(home, Geo.FromYaw(a), out var c) && c.land.y - home.y > (best.on ? best.land.y - home.y : 2)) best = c;
            // 3 himself behind rubble
            GameDev.At(x, z); yield return new WaitForSeconds(.5f); ring = Ring(h.Pos, 2.4f, 3); yield return new WaitForSeconds(3); int before = Hero.letOut; feed.move = new Vector2(0, 1); t = 0; while (t < 8 && Hero.letOut == before) { t += Time.deltaTime; yield return null; } yield return new WaitForSeconds(1.5f); feed.Clear(); Check("shut in: out after " + t.ToString("0.0") + " s, " + Geo.FlatDistance(h.Pos, home).ToString("0.0") + " m from the middle, lost " + (h.stats.maxHealth - h.health).ToString("0"), Hero.letOut > before && Geo.FlatDistance(h.Pos, home) > 2.4f);
            // and an ordinary wall in an open street stays a wall
            Object.Destroy(ring); yield return null; ZB.Ways.Changed(new Bounds(h.Pos, Vector3.one * 12)); yield return new WaitForSeconds(3); GameDev.At(x, z); before = Hero.letOut; var way = best.on ? best.dir : Vector3.forward; var f = Cams.Forward; feed.move = new Vector2(Vector3.Dot(way, new Vector3(f.z, 0, -f.x)), Vector3.Dot(way, f)); yield return new WaitForSeconds(7); feed.Clear(); Check("a wall in an open street stays a wall", Hero.letOut == before);
            GameDev.At(x, z); report = say.ToString();
            if (best.on)
            {
                GameDev.Quiet(); var foot = best.at - best.dir * 1.6f; foot.y = Town.I.Height(foot); Match.Extraction(foot); h.Place(best.land); yield return new WaitForSeconds(1); Line("on the roof over it: '" + Run.hint + "', counts " + WayOut.There(h.Pos, Match.exit)); WayOut.Patience = 6; first = Match.exit; t = 0; int went = 0; while (t < 30 && Run.phase == "play") { t += Time.deltaTime; if (Geo.FlatDistance(Match.exit, first) > 1 || Mathf.Abs(Match.exit.y - first.y) > 1) { went++; first = Match.exit; Line("  after " + t.ToString("0") + " s the light is " + Geo.FlatDistance(Match.exit, h.Pos).ToString("0") + " m away: '" + Run.hint + "'"); } yield return null; } Check("standing still he gets away in the end", Run.phase == "won"); WayOut.Patience = patience;
            }
            Controls.feed = null; report = say.ToString(); running = false;
        }

        // Straight at a door, or anything else one should be able to walk through or up: from here to there, on foot.
        public static string Door(float x, float z, float tox, float toz) { Game.I.StartCoroutine(DoorRun(x, z, tox, toz)); return "running"; }
        static IEnumerator DoorRun(float x, float z, float tox, float toz)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; GameDev.Quiet(); GameDev.god = true; GameDev.View("top"); var h = Hero.I; GameDev.At(x, z); yield return new WaitForSeconds(.5f); var to = new Vector3(tox, 0, toz); float t = 0; while (t < 6 && Geo.FlatDistance(h.Pos, to) > .5f) { t += Time.deltaTime; var d = Geo.FlatDir(h.Pos, to, Vector3.forward); var f = Cams.Forward; feed.move = new Vector2(Vector3.Dot(d, new Vector3(f.z, 0, -f.x)), Vector3.Dot(d, f)); yield return null; }
            feed.Clear(); Check(Run.hero + " " + h.body.height.ToString("0.00") + " m tall, there in " + t.ToString("0.0") + " s, stands at " + h.Pos.ToString("0.00"), t < 6); Controls.feed = null; report = say.ToString(); running = false;
        }

        // A car that is lifted out of a wedge while its wheels still turn: the picture and the aim have to survive it, in both views.
        public static string Lifted() { Game.I.StartCoroutine(LiftedRun()); return "running"; }
        static IEnumerator LiftedRun()
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; GameDev.Quiet(); GameDev.god = true; var h = Hero.I;
            foreach (var view in new[] { "shoulder", "top" })
            {
                GameDev.View(view); Car c = null; foreach (var o in Car.all) if (o.Runs && !o.driven && (!c || Geo.FlatDistance(o.Pos, h.Pos) < Geo.FlatDistance(c.Pos, h.Pos))) c = o; if (!c) { Check("a car", false); break; }
                h.Place(c.Pos + c.transform.right * (c.Half.x + .6f)); yield return null; Check(view + ": in", h.Board(c)); yield return new WaitForSeconds(1); float t = 0, fast = 0; feed.move = view == "top" ? new Vector2(Vector3.Dot(c.Heading, new Vector3(Cams.Forward.z, 0, -Cams.Forward.x)), Vector3.Dot(c.Heading, Cams.Forward)) : Vector2.up; while (t < 4 && c.speed < 5) { t += Time.deltaTime; yield return null; } fast = c.speed; bool free = c.Free(); for (int i = 0; i < 20; i++) yield return null;
                var s = Cams.Sight(); Check(view + ": lifted at " + fast.ToString("0.0") + " m/s " + free + ", sight " + s.direction.ToString("0.00"), s.direction.sqrMagnitude > .9f && s.origin.sqrMagnitude < 1e8f && Cams.Forward.sqrMagnitude > .9f); feed.Clear(); h.Leave(); yield return new WaitForSeconds(.5f);
            }
            Controls.feed = null; report = say.ToString(); running = false;
        }

        // The head under a door head or a beam: the same walk through it in both views and from the side, a still of each in the middle.
        public static string Under(float x, float z, float tox, float toz) { Game.I.StartCoroutine(UnderRun(x, z, tox, toz)); return "running"; }
        static IEnumerator UnderRun(float x, float z, float tox, float toz)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; GameDev.Quiet(); GameDev.god = true; var h = Hero.I; Vector3 to = new Vector3(tox, 0, toz), mid = new Vector3((x + tox) / 2, 0, (z + toz) / 2), along = Geo.FlatDir(new Vector3(x, 0, z), to, Vector3.forward), side = new Vector3(along.z, 0, -along.x);
            foreach (var view in new[] { "shoulder", "top", "side" })
            {
                GameDev.View(view == "side" ? "shoulder" : view); GameDev.At(x, z); GameDev.Turn(Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg); yield return new WaitForSeconds(1); if (view == "side") { var eye = mid + Vector3.up * (h.Pos.y + 1.7f) - along * 2.6f + side * .5f; Cams.stand = eye; Cams.standAt = mid + Vector3.up * (h.Pos.y + 1.6f); yield return null; }
                float t = 0; bool shot = false; while (t < 6 && Geo.FlatDistance(h.Pos, to) > .5f) { t += Time.deltaTime; var d = Geo.FlatDir(h.Pos, to, along); var f = view == "side" ? along : Cams.Forward; if (view == "side") f = Cams.Forward; feed.move = new Vector2(Vector3.Dot(d, new Vector3(f.z, 0, -f.x)), Vector3.Dot(d, f)) * .5f; if (!shot && Vector3.Dot(h.Pos - mid, along) > -.12f) { shot = true; Eye.file = "Captures/under_" + Run.hero + "_" + view + ".jpg"; Line(view + ": head at " + (h.body.head.position.y - h.Pos.y).ToString("0.00") + " m"); } yield return null; }
                feed.Clear(); Cams.stand = null; yield return null; Line(view + " through in " + t.ToString("0.0"));
            }
            Controls.feed = null; report = say.ToString(); running = false;
        }

        static bool Stuffed(Vector3 p, float wide) => Physics.CheckCapsule(p + Vector3.up * (wide + .42f), p + Vector3.up * (1.8f - wide), wide - .03f, Layer.Solid, QueryTriggerInteraction.Ignore);

        // Every low or narrow place in town that the walking map calls open, walked through by pushing, there and back, with the body of the tallest hero and of the smallest. Lists where one stops.
        public static string Gaps() { Game.I.StartCoroutine(GapsRun()); return "running"; }
        static IEnumerator GapsRun()
        {
            running = true; say.Clear(); GameDev.Quiet(); var b = Town.I.bounds; var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = Nav.TypeFor(.34f), areaMask = -1 }; var spots = new System.Collections.Generic.List<(Vector3 at, bool low)>(); int n = 0;
            for (float x = b.min.x; x < b.max.x; x += .7f) for (float z = b.min.z; z < b.max.z; z += .7f)
            {
                if (++n % 1500 == 0) yield return null; var p = new Vector3(x, 0, z); p.y = Town.I.Height(p); if (!Nav.Sample(p, out var at, .3f)) continue; bool low = Physics.Raycast(at + Vector3.up * .9f, Vector3.up, 1.6f, Layer.Solid, QueryTriggerInteraction.Ignore), tight = UnityEngine.AI.NavMesh.FindClosestEdge(at, out var e, filter) && e.distance < .35f; if ((low || tight) && Nav.Reaches(at)) spots.Add((at, low));
            }
            string beams = ""; int under = 0; var known = new System.Collections.Generic.List<Vector3>(); foreach (var (at, low) in spots) { if (!low || !Physics.Raycast(at + Vector3.up * .9f, Vector3.up, out var o, 1.3f, Layer.Solid, QueryTriggerInteraction.Ignore)) continue; under++; bool near = false; foreach (var s in known) near |= Geo.FlatDistance(s, at) < 4; if (near) continue; known.Add(at); if (known.Count <= 16) beams += " " + at.ToString("0.0") + " " + (.9f + o.distance).ToString("0.00") + " " + o.collider.name; } Line("lower than 2.20 m: " + under + " spots, " + known.Count + " places" + beams);
            foreach (var (who, tall, wide) in new[] { ("tall", 1.99f, .34f), ("small", 1.70f, .30f) })
            {
                var g = new GameObject("walker") { layer = Layer.Actor }; var c = g.AddComponent<CharacterController>(); Hero.Shape(c, tall, wide); int ways = 0, stops = 0, inside = 0; var seen = new System.Collections.Generic.List<Vector3>(); string where = "";
                foreach (var (at, low) in spots) for (int i = 0; i < 8; i++)
                {
                    var d = Geo.FromYaw(i * 45); Vector3 a = at - d * 1.1f, to = at + d * 1.1f; if (!Nav.Sample(a, out var an, .25f) || !Nav.Sample(to, out var tn, .25f) || Mathf.Abs(an.y - tn.y) > .5f || !Nav.Straight(an, tn)) continue; if (++ways % 60 == 0) yield return null;
                    c.enabled = false; g.transform.position = an + Vector3.up * .05f; c.enabled = true; float turn = 0; int held = 0; var last = g.transform.position; for (int k = 0; k < 110 && Geo.FlatDistance(g.transform.position, tn) > .15f; k++) { var w = Quaternion.Euler(0, turn, 0) * Geo.FlatDir(g.transform.position, tn, d); if (k % 5 == 4) { if (turn == 0 && Geo.FlatDistance(last, g.transform.position) < .12f) turn = (held++ % 2 == 0 ? 60 : -60) * (1 + held / 3 * .4f); else turn = 0; last = g.transform.position; }      // steers round a post as a person does
                        c.stepOffset = Hero.StepFor(g.transform.position, w); c.Move((w * 5 + Vector3.down * 3) * .02f); }
                    if (Geo.FlatDistance(g.transform.position, tn) < .5f) continue; if (Stuffed(tn, wide) || Stuffed(an, wide)) { inside++; continue; }      // the end itself lies in a wall: the map is a hand too wide there, it is no way through
                    var way = Geo.FlatDir(g.transform.position, tn, d); string by = Physics.CapsuleCast(g.transform.position + Vector3.up * .5f, g.transform.position + Vector3.up * 1.4f, wide - .02f, way, out var hit, 1.5f, Layer.Solid, QueryTriggerInteraction.Ignore) ? hit.collider.name + " " + (hit.point.y - g.transform.position.y).ToString("0.0") + " up" : "?"; stops++; bool near = false; foreach (var s in seen) near |= Geo.FlatDistance(s, at) < 2.5f; if (near) continue; seen.Add(at); if (seen.Count <= 40) where += " " + at.ToString("0.0") + (low ? " low" : " tight") + " to yaw " + i * 45 + " " + by + " left " + Geo.FlatDistance(g.transform.position, tn).ToString("0.0") + "\n     ";
                }
                Object.Destroy(g); Line(who + ": " + spots.Count + " spots, " + ways + " ways, " + inside + " end in a wall, stops " + stops + " at " + seen.Count + " places" + where);
            }
            report = say.ToString(); running = false;
        }

        // Hook and wheel: never both at once; a car under the roof he stands on; the horde climbing past parked cars.
        public static string Wheels(float x, float z) { Game.I.StartCoroutine(WheelsRun(x, z)); return "running"; }
        static IEnumerator WheelsRun(float x, float z)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Rooftops.on = Launcher.lent = true; Garage.on = true; GameDev.Quiet(); GameDev.god = true; GameDev.View("top"); var h = Hero.I; GameDev.At(x, z); yield return new WaitForSeconds(4); if (Car.all.Count == 0) { report = "no cars"; running = false; yield break; }
            Anchor best = default; for (int a = 0; a < 360; a += 15) if (Rooftops.Find(h.Pos, Geo.FromYaw(a), out var c) && c.land.y - h.Pos.y > (best.on ? best.land.y - h.Pos.y : 2)) best = c; if (!best.on) { report = "no roof"; running = false; yield break; }
            // where they stand: on a pad one button drives and throws, the car goes first
            for (int i = 0; i < Mathf.Min(3, Car.all.Count); i++)
            {
                DriveDev.To(i); yield return new WaitForSeconds(.8f); string said = Run.hint; bool roof = h.hookReady; feed.Hold(Do.Interact, true); yield return new WaitForSeconds(.15f); feed.Clear(); yield return new WaitForSeconds(.5f); Check("car " + i + " '" + said + "', roof in reach " + roof + ": gets in", h.Riding && !h.Hooking);
                yield return new WaitForSeconds(1); feed.Hold(Do.Interact, true); yield return new WaitForSeconds(.1f); feed.Clear(); yield return new WaitForSeconds(1.2f);
            }
            Car car = null; foreach (var k in Car.all) if (k.Runs && !k.driven) { car = k; break; } var foot = best.at - best.dir * 2.4f; foot.y = Town.I.Height(foot); car.transform.position = foot + Vector3.up * .05f; Physics.SyncTransforms();
            h.Place(foot - best.dir * (car.Half.x + .75f)); yield return new WaitForSeconds(.3f); bool got = h.Board(car); yield return new WaitForSeconds(.5f); Check("in the car", got && h.Riding); Check("no mark from the seat", !h.hookReady); feed.Hold(Do.Hook, true); yield return new WaitForSeconds(.3f); feed.Clear(); Check("no line from the seat", h.Riding && !h.Hooking);
            feed.Hold(Do.Interact, true); yield return new WaitForSeconds(.1f); feed.Clear(); yield return new WaitForSeconds(1.2f); Check("out again", !h.Riding);
            h.Place(foot - best.dir * 1.9f); yield return new WaitForSeconds(.6f); string rise = h.Hook(best.dir); yield return null; Check("not into the car from the line", !h.Board(car) && h.Hooking); float t = 0; while (h.Hooking && t < 4) { t += Time.deltaTime; yield return null; } yield return new WaitForSeconds(.4f); Line(rise);
            Check("on the roof over the car", h.OnRoof); Check("no car from the roof", !h.Board(car) && !(Run.hint ?? "").Contains("drive")); GameDev.Jump(3); int most = 0; for (t = 0; t < 45; t += Time.deltaTime) { int n = 0; foreach (var f in Horde.alive) if (f.High) n++; most = Mathf.Max(most, n); yield return null; } Line("climbing or up at once: " + most + ", hero on roof " + h.OnRoof);
            GameDev.Quiet(); feed.Clear(); Controls.feed = null; Garage.on = false; report = say.ToString(); running = false;
        }

        // The bot sits on one roof after another for a whole wave, shooting and never moving: no roof may be a safe place. His wounds close at once, so that the wave is played out.
        public static string Sit(int roofs = 8, int wave = 3) { Game.I.StartCoroutine(SitRun(roofs, wave)); return "running"; }
        static IEnumerator SitRun(int roofs, int wave)
        {
            running = true; say.Clear(); Rooftops.on = Launcher.lent = true; GameDev.Quiet(); GameDev.god = false; var spots = new System.Collections.Generic.List<(Vector3 at, string what)>(); var from = new System.Collections.Generic.List<Vector3>(Town.I.caches); from.Insert(0, Town.I.start);
            foreach (var p in from) for (int a = 0; a < 360 && spots.Count < roofs; a += 40) { if (!Rooftops.Find(p, Geo.FromYaw(a), out var c)) continue; bool near = false; foreach (var s in spots) near |= Geo.FlatDistance(s.at, c.land) < 24; if (!near) { spots.Add((c.land, c.house ? c.house.plan.roof + " " + Rooftops.Above(c.land).ToString("0") + " m" : c.on.name + " " + Rooftops.Above(c.land).ToString("0") + " m")); break; } }
            if (roofs <= 0) spots.Add((Town.I.start, "the street"));                   // what the same bot gets for standing still down there
            foreach (var (at, what) in spots)
            {
                GameDev.Quiet(); Hero.I.Place(at); Hero.I.RefillAll(); yield return null; Bot.Sit(); GameDev.hitsTaken = 0; GameDev.Jump(wave); float t = 0, first = -1, hurt = Match.damageTaken, gone = -1; int kills = Run.kills, up = 0; float full = Hero.I.stats.maxHealth;
                while (t < 150 && (gone < 0 || t < gone + 20) && Waves.Fighting && Run.wave == wave) { t += Time.deltaTime; if (first < 0 && Match.damageTaken - hurt > 0) first = t; if (gone < 0 && Match.damageTaken - hurt > full) gone = t; Hero.I.health = full; int n = 0; foreach (var f in Horde.alive) if (f.Alive && f.High && Mathf.Abs(f.Pos.y - Hero.I.Pos.y) < 3) n++; up = Mathf.Max(up, n); if ((roofs <= 0 || !Hero.I.OnRoof) && Geo.FlatDistance(Hero.I.Pos, at) > 4) { Hero.I.Place(at); } yield return null; }
                Line(what.PadRight(16) + (Match.damageTaken - hurt < 1 ? "UNTOUCHED" : "first hurt " + first.ToString("0") + " s, " + GameDev.hitsTaken + " blows, " + (Match.damageTaken - hurt).ToString("0") + " damage" + (gone > 0 ? ", dead at " + gone.ToString("0") + " s" : "")) + "; " + (Run.kills - kills) + " killed in " + t.ToString("0") + " s" + (Waves.Fighting ? " (left " + Run.foesLeft + ": " + Left() + ")" : "") + ", up to " + up + " on the roof, at " + at.ToString("0")); report = say.ToString();
            }
            Bot.sit = false; Bot.Stop(); GameDev.Quiet(); report = say.ToString(); running = false;
        }

        static string Left() { var b = new System.Text.StringBuilder(); foreach (var f in Horde.alive) if (f.Alive) b.Append(f.kind.id + " " + (f.High ? "up " : "") + f.Pos.ToString("0") + " "); return b.ToString().Trim(); }

        // The hero in a pocket no path leads into: they have to come all the same.
        public static string Pocket() { Game.I.StartCoroutine(PocketRun()); return "running"; }
        static IEnumerator PocketRun()
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Fresh(); GameDev.At(-14.8f, -21.1f); yield return null; var ring = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < 16; i++) { var g = new GameObject("fence"); g.transform.SetPositionAndRotation(Hero.I.Pos + Geo.FromYaw(i * 22.5f) * 1.7f, Quaternion.Euler(0, i * 22.5f, 0)); var o = g.AddComponent<UnityEngine.AI.NavMeshObstacle>(); o.size = new Vector3(.8f, 2, .3f); o.carving = true; o.carvingTimeToStationary = 0; ring.Add(g); }
            yield return new WaitForSeconds(1); bool cut = !Nav.Reaches(Hero.I.Pos); GameDev.god = false; GameDev.hitsTaken = 0; for (int i = 0; i < 24 && Horde.alive.Count < 4; i++) Horde.Spawn(i % 3 == 0 ? "runner" : "walker", Hero.I.Pos + Geo.FromYaw(i * 45) * (12 + i * .3f)); foreach (var f in Horde.alive) f.Wake(); float t = 0, first = -1; while (t < 25) { t += Time.deltaTime; Hero.I.health = 100; if (first < 0 && GameDev.hitsTaken > 0) first = t; if ((int)t % 5 == 4 && (int)(t - Time.deltaTime) % 5 != 4) Line(GameDev.Foes()); yield return null; }
            Line("cut off " + cut + ", first blow after " + first.ToString("0.0") + " s, " + GameDev.hitsTaken + " in 25 s"); foreach (var g in ring) Object.Destroy(g); GameDev.god = true; Controls.feed = null; report = say.ToString(); running = false; GameDev.Quiet();
        }

        // One blow of a hand weapon in stills, and when it hurts compared with when the body says it lands.
        public static string Swing(string weapon) { Game.I.StartCoroutine(SwingRun(weapon)); return "running"; }
        static IEnumerator SwingRun(string weapon)
        {
            running = true; say.Clear(); feed = new Feed { alone = true, device = "gamepad" }; Controls.feed = feed; Fresh(); GameDev.Give(weapon); Point(); yield return new WaitForSeconds(.5f); GameDev.Spawn("brute", 1, 2.4f); Horde.frozen = true; yield return new WaitForSeconds(1.2f); var foe = Horde.alive[0];
            for (int blow = 0; blow < 3; blow++)
            {
                float was = foe.health, t = 0, hurt = -1; int shot = 0; feed.Hold(Do.Fire, true); yield return null; feed.Hold(Do.Fire, false); float due = Hero.I.Due;
                while (t < .9f) { if (blow == 0 && t >= shot * .07f && shot < 9) { Eye.file = "Captures/swing" + shot++ + ".jpg"; } yield return null; t += Time.deltaTime; if (hurt < 0 && foe.health < was) hurt = t; }
                Line(weapon + " blow " + (blow + 1) + ": due " + due.ToString("0.00") + " s, hurt after " + hurt.ToString("0.00") + " s, " + (was - foe.health).ToString("0") + " damage"); if (blow == 1) yield return null;
            }
            Horde.frozen = false; Controls.feed = null; report = say.ToString(); running = false;
        }

        // One-frame taps at awkward moments: in the middle of a cut, a reload, a dodge. Every one has to be honoured.
        static IEnumerator Taps()
        {
            foreach (var weapon in new[] { "carbine", "katana", "hammer" })
            {
                Fresh(); GameDev.Give(weapon); yield return new WaitForSeconds(.4f); int asked = 0, given = 0; float worst = 0;
                for (int i = 0; i < 12; i++)
                {
                    feed.Clear(); Point(); Hero.I.Place(Town.I.start); Hero.I.dodgeWait = 0; if (weapon == "carbine") { Hero.I.hands[0].ammo = 5; feed.Hold(Do.Reload, true); } else feed.Hold(Do.Fire, true); yield return null; feed.Clear(); Point();
                    yield return new WaitForSeconds(.05f + i * .05f); feed.Hold(Do.Dodge, true); yield return null; feed.Hold(Do.Dodge, false); asked++; float t = 0; while (!Hero.I.Dodging && t < .5f) { t += Time.deltaTime; yield return null; } if (Hero.I.Dodging) given++; else Line("  lost: " + weapon + " dodge " + i + ", wait " + Hero.I.dodgeWait.ToString("0.00")); worst = Mathf.Max(worst, t);
                    int shots = GameDev.shots; if (weapon != "carbine") { yield return new WaitForSeconds(.6f); continue; } Hero.I.hands[0].ammo = 9; yield return new WaitForSeconds(.1f); feed.Hold(Do.Fire, true); yield return null; feed.Hold(Do.Fire, false); asked++; yield return new WaitForSeconds(.75f); if (GameDev.shots > shots) given++; else Line("  lost: shot " + i + ", ammo " + Hero.I.hands[0].ammo + ", reload " + Hero.I.hands[0].reload.ToString("0.00") + " of " + Hero.I.hands[0].reloadTotal.ToString("0.00") + ", dodging " + Hero.I.Dodging); yield return new WaitForSeconds(.2f);
                }
                Line(weapon.PadRight(9) + " taps honoured " + given + " of " + asked + ", longest wait " + worst.ToString("0.000") + " s");
            }
        }

        // The four stories one after another, relics, clothes, and a save from before any of this. Uses a spare save and puts the player's own back.
        public static string Story()
        {
            say.Clear(); string kept = System.IO.File.Exists(Progress.FilePath) ? System.IO.File.ReadAllText(Progress.FilePath) : null; string hero = Run.hero;
            System.IO.File.WriteAllText(Progress.FilePath, "{\"version\":1,\"xp\":5000,\"coins\":777,\"kills\":900,\"bosses\":0,\"bestWave\":6,\"hero\":\"rook\",\"weapon\":\"carbine\",\"skills\":[\"mender\"],\"attributes\":[{\"k\":\"vigor\",\"v\":3}]}"); Progress.Load(); var p = Progress.P;
            Check("old save: coins, skills and unlocks kept", p.coins == 777 && p.skills.Contains("mender") && Survivors.LockOf("vesper") == "" && Survivors.LockOf("saint") != ""); Check("old save: new fields filled", p.chest == "scout-chest-0" && p.dye == "olive" && p.claimed.Count == 0 && Progress.Saw("spitter") && Progress.Saw("volatile"));
            foreach (var who in new[] { "rook", "saint", "torque", "vesper" })
            {
                Check(who + " can go out", Survivors.LockOf(who) == ""); Run.hero = who; Quests.Story(); for (int i = 0; i < 3; i++) { var q = Quests.ChapterOf(who); if (q == null) { Line("FAILS " + who + " has no chapter " + i); break; } bool early = !Quests.Done(q) && Quests.Claim(q); foreach (var f in Folk.Ids) Progress.See(f); foreach (var st in Quarters.all) Progress.See(Town.I.id + "/" + st.id); Progress.SetCount(q.id, q.target); if (early || !Quests.Accepted(q.id) || !Quests.Claim(q)) Line("FAILS chapter " + q.id); }
            }
            Check("everyone found", p.recruits.Count == 3); Run.hero = "rook"; Gear.GiveRelic("storm"); Check("a relic opens its weapon", Progress.WeaponLock("arc") == "" && Progress.WeaponLock("launcher") != "" && Gear.Tuned(Arsenal.At("arc", 0)).chain == Arsenal.At("arc", 0).chain + 3); Gear.Carry("storm"); Check("put down again", Progress.WeaponLock("arc") != "");
            var bare = Progress.Build("rook"); Gear.Give("warden-chest-3"); Gear.Give("warden-legs-3"); var clad = Progress.Build("rook"); Check("clothes count: " + bare.maxHealth + " to " + clad.maxHealth + " health, " + (clad.resistance * 100).ToString("0") + "% resistance", clad.maxHealth > bare.maxHealth + 50 && clad.resistance > .15f);
            int bad = 0; foreach (var q in Quests.All) { foreach (var k in new[] { q.Name, q.Text }) if (!Ui.Txt.Has(k)) { bad++; Line("FAILS no words for " + k); } if (q.hero != null && !Ui.Txt.Has("q." + q.id + ".end")) { bad++; Line("FAILS no end for " + q.id); } if (q.gear != null && Gear.Get(q.gear) == null) { bad++; Line("FAILS no gear " + q.gear); } } foreach (var st in Quarters.all) if (!Ui.Txt.Has("rue." + st.id)) { bad++; Line("FAILS no name for street " + st.id); } Check(Quests.All.Count + " contracts and chapters have their words", bad == 0);
            Progress.Save(true); Progress.Load(); Check("all of it survives saving", Progress.P.recruits.Count == 3 && Progress.P.claimed.Count == 12 && Progress.P.legs == "warden-legs-3"); if (kept != null) System.IO.File.WriteAllText(Progress.FilePath, kept); else System.IO.File.Delete(Progress.FilePath); Progress.Load(); Run.hero = hero; return say.ToString();
        }

        // Break the save on purpose and see that the last good one comes back.
        public static string Save()
        {
            Progress.P.coins = 1234; Progress.Save(true); Progress.P.coins = 1300; Progress.Save(true); System.IO.File.WriteAllText(Progress.FilePath, "{ half a fi"); Progress.Load(); string a = Progress.P.coins + " " + Progress.problem;
            System.IO.File.Delete(Progress.FilePath); System.IO.File.Delete(Progress.FilePath.Replace(".json", ".backup.json")); Progress.Load(); return "after damage: " + a + " | after losing both: " + Progress.P.coins + " " + Progress.problem;
        }

        static IEnumerator Moves()
        {
            Fresh(); GameDev.Give("carbine"); yield return new WaitForSeconds(.3f); GameDev.Spawn("walker", 1, 1.6f); yield return new WaitForSeconds(.1f); foreach (var f in Horde.alive) { f.mind = Foe.Mind.Hunt; f.Stagger(3); } int before = Match.finishers; Aim(); feed.Hold(Do.Melee, true); yield return null; yield return null; feed.Hold(Do.Melee, false); yield return new WaitForSeconds(1); Line("finisher " + (Match.finishers > before ? "lands" : "FAILS"));
            // Look for a low wall and dodge at it.
            int tried = 0, over = 0; for (int i = 0; i < 20000 && tried < 5; i++)
            {
                var at = Town.I.bounds.center + new Vector3(Random.Range(-40f, 40f), 0, Random.Range(-40f, 40f)); at.y = Town.I.start.y; if (!Nav.Sample(at, out at, 2)) continue; float yaw = Random.Range(0, 24) * 15; if (!Nav.Over(at, Geo.FromYaw(yaw), 1, 1.25f, out _, out var land) || !Nav.Reaches(at)) continue;
                tried++; Fresh(); Hero.I.Place(at); Hero.I.dodgeWait = 0; yield return null; var c = Cams.Forward; var to = Geo.FromYaw(yaw); feed.move = new Vector2(to.x * c.z - to.z * c.x, to.x * c.x + to.z * c.z); feed.Hold(Do.Dodge, true); yield return null; yield return null; feed.Hold(Do.Dodge, false); yield return new WaitForSeconds(.35f); feed.move = Vector2.zero; yield return new WaitForSeconds(.4f); if (Geo.FlatDistance(Hero.I.Pos, land) < 2.2f) over++;
            }
            Line("vaults " + over + " of " + tried);
        }
    }
}

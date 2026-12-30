using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ZB.Play;

// Plays by itself through the same Feed a touch screen would use, in either view, with a person's flaws: slow to react, never quite steady.
// Bot.Go(...) starts it; every run ends as one line in Captures/bot.jsonl.
namespace ZB
{
    public static class Bot
    {
        public static bool on, sit; public static int errors; public static string lastError = "", lastLine = ""; public static int runsLeft;
        static readonly Feed feed = new Feed { alone = true, device = "gamepad" }; static View view; static string hero = "rook", weapon = "carbine"; static float skill = .7f; static int stopAt;
        static float dodgeAt, wander, wanderTo, thinkIn, meleeAt, throwUntil, stuck, cardsFor, switchIn; static Vector3 go, lastPos; static Foe target; static bool logging, fireHeld, bothViews;

        // skill 0..1: reaction and steadiness. pace: how many times faster than life. stopAt: ends the run when this wave is cleared (0 plays to the end).
        public static string Go(string which = "top", string withWeapon = "carbine", float how = .7f, float pace = 1, int runs = 1, int until = 0, string who = "rook")
        {
            view = which == "shoulder" ? View.Shoulder : View.Top; bothViews = which == "both"; weapon = withWeapon; skill = how; Clock.pace = pace; runsLeft = runs; stopAt = until; hero = who; on = true; GameDev.god = false; Controls.feed = feed; errors = 0; lastError = "";
            if (!logging) { logging = true; Application.logMessageReceived += Heard; } if (Run.phase != "menu") Cmd.Quit(); return "bot on";
        }
        public static void Sit() { sit = on = true; view = Run.view; skill = .7f; Controls.feed = feed; stopAt = 0; }
        public static string Stop() { on = false; Controls.feed = null; feed.Clear(); Clock.pace = 1; return lastLine; }
        static void Heard(string text, string trace, LogType type) { if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return; errors++; if (lastError == "") lastError = text + " " + trace.Split('\n')[0]; }

        // The finished app can play by itself to prove that it works:  -zbbot top carbine 0.7 60   (view, weapon, skill, seconds, then if wanted pace, number of nights, town). Stills every 14 s, except when whole nights are counted: each one is a long frame. It writes bot.txt beside its saves and quits.
        public static readonly bool Asked = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zbbot") >= 0; static float quitAt = -1; static int frames, late50, late100; static float clock, slowest, shotAt; static int shots;
        static void Autoplay()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-zbbot"); string Arg(int n, string other) { return i + n < a.Length ? a[i + n] : other; } float F(string s, float o) { return float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : o; }
            if (quitAt < 0 && Run.phase == "menu" && Game.Ready) { string town = Arg(7, ""); if (town != "") { if (!Progress.P.towns.Contains(town)) Progress.P.towns.Add(town); Progress.P.town = town; } int lv = System.Array.IndexOf(a, "-zblevel"); if (lv >= 0) { int at = System.Array.FindIndex(Difficulty.All, x => x.id == a[lv + 1]); Settings.Find("difficulty").value = at; Run.difficulty = Difficulty.All[at].id; } Go(Arg(1, "top"), Arg(2, "carbine"), F(Arg(3, ""), .7f), F(Arg(5, ""), 1), (int)F(Arg(6, ""), 99)); quitAt = Time.realtimeSinceStartup + F(Arg(4, ""), 60); GameDev.Times(); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
            if (quitAt < 0) return; if (!on) quitAt = Mathf.Min(quitAt, Time.realtimeSinceStartup); if (Time.realtimeSinceStartup > shotAt && Arg(6, "") == "") { shotAt = Time.realtimeSinceStartup + 14; if (shots > 0) { if (Application.isBatchMode) Ui.UiDev.Frame(Application.persistentDataPath + "/bot/shot" + shots + ".jpg"); else ScreenCapture.CaptureScreenshot(Application.persistentDataPath + "/bot/shot" + shots + ".png"); } shots++; }
            if (Run.phase == "play") { frames++; clock += Time.unscaledDeltaTime; slowest = Mathf.Max(slowest, Time.unscaledDeltaTime); if (Time.unscaledDeltaTime > .05f) late50++; if (Time.unscaledDeltaTime > .1f) late100++; } if (Time.realtimeSinceStartup < quitAt) return;
            string s = GameDev.State() + "\n" + GameDev.Times() + "\nframes " + frames + ", average " + (clock / Mathf.Max(1, frames) * 1000).ToString("0.0") + " ms, slowest " + (slowest * 1000).ToString("0") + " ms, over 50: " + late50 + ", over 100: " + late100 + "\n"; Debug.Log("BOT " + s); File.WriteAllText(Application.persistentDataPath + "/bot/bot.txt", s); quitAt = float.MaxValue; Application.Quit();
        }

        public static void Drive()
        {
            if (Asked) { Autoplay();
#if !ZB_WEB
                BotAsk.Poll();
#endif
            } if (!on) return; feed.Clear();
            switch (Run.phase)
            {
                case "menu": if (Game.Ready && runsLeft > 0) { Settings.Find("view").value = view == View.Shoulder ? 1 : 0; Cmd.Start(hero, weapon); target = null; if (Hero.I) lastPos = Hero.I.Pos; switchIn = 12; } break;
                case "page": Trade(); break;
                case "cards": if ((cardsFor += Clock.real) > .3f) { cardsFor = 0; Run.Pick(Choose()); } break;
                case "dead": End("dead"); break;
                case "won": if (stopAt > Campaign.TownWaves) Cmd.Resume(); else End("won"); break;
                case "play": if (Hero.I && Hero.I.Alive) { if (stopAt > 0 && Run.wave >= stopAt && (Run.lull > 0 || Match.extracting && stopAt < Campaign.TownWaves)) { End("stopped"); break; } Live(Clock.real * Clock.pace); } break;
            }
        }
        static int Choose() { int best = 0; string[] like = { "damage", "health", "armour", "reload", "critical", "magnet", "regeneration", "speed" }; for (int i = 0; i < Run.offer.Count; i++) if (System.Array.IndexOf(like, Run.offer[i].id) >= 0) { best = i; break; } return best; }

        static void End(string how)
        {
            runsLeft--; int hits = GameDev.hitsTaken; lastLine = "{\"end\":\"" + how + "\",\"view\":\"" + view + "\",\"weapon\":\"" + weapon + "\",\"skill\":" + skill + ",\"difficulty\":\"" + Run.difficulty + "\",\"wave\":" + Run.wave + ",\"seconds\":" + Mathf.RoundToInt(Run.time) + ",\"kills\":" + Run.kills + ",\"hits\":" + hits + ",\"hurt\":" + Mathf.RoundToInt(Match.damageTaken) + ",\"rides\":" + rides + ",\"climbs\":" + climbs + ",\"shots\":" + GameDev.shots + ",\"score\":" + Run.score + ",\"errors\":" + errors + ",\"horde_ms\":" + GameDev.worstHorde.ToString("0.00") + ",\"hurt_by_wave\":\"" + string.Join(" ", System.Array.ConvertAll(GameDev.perWave, x => x.ToString("0"))) + "\",\"spawn_ms\":" + Horde.spawnWorst.ToString("0.00") + "}";
            string folder = Application.isEditor ? "Captures" : Application.persistentDataPath + "/bot"; Directory.CreateDirectory(folder); File.AppendAllText(folder + "/bot.jsonl", lastLine + "\n"); if (bothViews) view = view == View.Top ? View.Shoulder : View.Top; if (runsLeft <= 0) { Stop(); } Cmd.Quit();
        }

        // ---------- playing ----------
        static void Live(float dt)
        {
            var h = Hero.I; if (dt <= 0) return; if (bothViews && (switchIn -= dt) <= 0) { switchIn = Rng.Range(8f, 20f); Cmd.SwitchView(""); }
            if ((thinkIn -= dt) <= 0) { thinkIn = Mathf.Lerp(.55f, .16f, skill); Pick(h); Plan(h); } if ((wanderTo -= dt) <= 0) { wanderTo = .5f; wander = Rng.Bell * (1 - skill) * 7; }
            if (!sit && Asked && Stunt(h, dt)) return;
            // got in by accident, holding "use" for a crate
            if (h.Riding) { feed.Hold(Do.Interact, Time.frameCount % 8 < 3); return; } Point(h, dt); Escape(h); Fight(h); Steer(h, dt); if (!sit && Asked) Up(h, dt);
        }
        // Now and then what a player would try as well: a car that stands near, for a quarter of a minute, and a roof when they press.
        static float carFor, carIn = 40, roofIn = 25, roofFor; static int carWave = -1; public static int rides, climbs; static bool seated; static Vector3 roofWay;
        static bool Stunt(Hero h, float dt)
        {
            if (h.Riding && !seated) rides++; seated = h.Riding;
            if (carFor > 0) { carFor -= dt; if (carFor > 0 && Waves.Fighting && DriveTrials.Turn(h, feed, 30)) return true; if (h.Riding) { feed.Clear(); feed.Hold(Do.Interact, Time.frameCount % 8 < 3); carFor = Mathf.Max(carFor, .01f); return true; } carFor = 0; }
            if ((carIn -= dt) > 0 || !Garage.on || !Waves.Fighting || Run.boss || carWave == Run.wave || h.OnRoof || h.Hooking) return false; carIn = 3; if (!DriveTrials.Turn(h, feed, 22)) return false; carWave = Run.wave; carFor = 18; return true;
        }
        static void Up(Hero h, float dt)
        {
            if (h.Hooking) { feed.Hold(Do.Hook, false); return; }
            if (h.OnRoof && Rooftops.Above(h.Pos) > 1.9f)
            {   // shoots from there for a while, then runs over the edge
                if (roofFor == 0) { climbs++; roofWay = -h.hookAt.dir; } roofFor += dt; feed.Hold(Do.Dodge, false); feed.move = Vector2.zero; if (roofFor > 9 && roofWay != Vector3.zero) { if (roofFor > 14) roofWay = Geo.FromYaw((int)(roofFor / 4) * 77); feed.move = ToStick(roofWay.normalized); feed.Hold(Do.Sprint, true); feed.Hold(Do.Fire, false); feed.Hold(Do.Aim, false); } return;
            }
            if (roofFor > 0) { feed.Hold(Do.Dodge, Time.frameCount % 6 < 3); roofFor += dt; if (roofFor > 1 && Rooftops.Above(h.Pos) < .3f) { roofFor = 0; roofIn = 40; } return; }        // a roll takes most of the fall
            if ((roofIn -= dt) > 0 || !Waves.Fighting || Run.boss || !h.hookReady || !target || Geo.FlatDistance(target.Pos, h.Pos) > 9) return; roofIn = 5; feed.Hold(Do.Hook, true);
        }

        static void Pick(Hero h)
        {
            target = null; float best = 999; foreach (var f in Horde.alive)
            {
                if (!f.Alive || f.Untouchable) continue; float d = Geo.FlatDistance(f.Pos, h.Pos); if (!Geo.Clear(h.Pos + Vector3.up * 1.3f, f.Chest)) d += 40; if (f.kind.ranged) d -= 4; if (f.kind.id == "volatile") d -= 5; if (d < best) { best = d; target = f; }
            }
        }

        // Tries eight ways to go and keeps the one that leads somewhere useful and away from teeth.
        static void Plan(Hero h)
        {
            Vector3 want = Vector3.zero; bool blade = h.hands[0].def.melee, fight = target; float ideal = blade ? 1.2f : 6.5f;
            if (Match.extracting) want = Match.exit; else if (Errand(h, out var there)) want = there; else if (Supplies.Nearest(h.Pos, Run.lull > 0 ? 70 : h.health < 50 ? 25 : 10, out var item, out bool box) && (!box || !target)) want = item; else if (fight && (Geo.FlatDistance(target.Pos, h.Pos) > ideal + 4 || !Geo.Clear(h.Pos + Vector3.up * 1.3f, target.Chest))) want = target.Pos;
            var corner = want; if (want != Vector3.zero) { var path = new UnityEngine.AI.NavMeshPath(); var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = Nav.TypeFor(.34f), areaMask = -1 }; if (Nav.Sample(h.Pos, out var a) && Nav.Sample(want, out var b) && UnityEngine.AI.NavMesh.CalculatePath(a, b, filter, path) && path.corners.Length > 1) corner = path.corners[1]; }
            var foot = Nav.Sample(h.Pos, out var onMesh, 2) ? onMesh : h.Pos; float top = -999; go = Vector3.zero; for (int i = 0; i < 17; i++)
            {
                var dir = i == 16 ? Vector3.zero : Geo.FromYaw(i * 22.5f); var p = h.Pos + dir * 2.6f; if (i < 16 && !Nav.Straight(foot, p, .34f)) continue; float s = 0;
                foreach (var f in Horde.alive) { if (!f.Alive) continue; float d = Geo.FlatDistance(f.Pos, p) - f.kind.radius; if (blade && f == target) { s -= Mathf.Abs(d - ideal) * 1.5f; continue; } float room = f.kind.boss ? 7 : blade ? 1.6f : 4.6f; if (d < room) s -= (room - d) * (f.Winding ? 2.4f : 1.2f); }
                if (Shots.Hot(p, .4f)) s -= 6; foreach (var t in Tells.live) if (t.live && !t.moving && t.Covers(p, .5f)) s -= 7; if (want != Vector3.zero) s += Vector3.Dot(dir, Geo.FlatDir(h.Pos, corner, dir)) * 2.6f; s += Vector3.Dot(dir, h.velocity) * .06f + Rng.Bell * (1 - skill) * 3.5f; if (s > top) { top = s; go = dir; }
            }
            if (go == Vector3.zero && want != Vector3.zero && Geo.FlatDistance(want, h.Pos) > 2) go = Geo.FlatDir(h.Pos, corner, h.facing);      // hemmed in: push
            if (!target && want != Vector3.zero && Geo.FlatDistance(want, h.Pos) < 1.6f) go = errand != "" || Street.Now != "" ? Vector3.zero : Supplies.Nearest(h.Pos, 1.9f, out _, out bool crate) && crate || Match.extracting ? Vector3.zero : Geo.FlatDir(h.Pos, want, Vector3.zero);
        }

        // In the quiet the bot visits whoever owes it something, or whoever it has not met, and buys what it can. During a wave it answers the street's calls.
        static string errand = ""; static int visited = -1;
        static bool Errand(Hero h, out Vector3 at)
        {
            at = Vector3.zero; if (Folk.Out && Run.lull > 5) { if (visited != Run.wave) { if (errand == "") foreach (var id in Folk.Ids) { bool owes = false; foreach (var q in Quests.All) owes |= q.npc == id && Quests.Ready(q); if (owes || !Progress.Saw(id)) { errand = id; break; } } if (errand == "") errand = Folk.Ids[Run.wave % 3]; } if (errand != "" && Folk.Where(errand, out at)) return true; } errand = ""; if (Folk.Out && Run.lull > 14) { var q = Quests.All.Find(x => x.metric == "fetch" && Quests.Active(x) && !Quests.Done(x)); if (q != null && Geo.FlatDistance(at = Street.SpotOf(q), h.Pos) < 70) return true; }
            if (Street.Now != "" && Street.Now != "hunt" && !Run.boss && h.health > 45 && Street.Where(null, out at, out _)) return true; return false;
        }
        public static void Trade()
        {
            string id = Run.page; if (System.Array.IndexOf(Folk.Ids, id) >= 0) { for (int i = 0; i < 12; i++) { var o = Folk.Jobs(id).Find(x => x.act != "quest.follow"); if (o == null || !o.take()) break; } foreach (var o in Folk.Wares(id)) if (o.can && !o.done && o.price > 0 && o.price <= Progress.P.coins && o.title != "ware.ammo") { o.take(); break; } } visited = Run.wave; errand = ""; Cmd.Resume();
        }
        static void Point(Hero h, float dt)
        {
            var at = target ? (Run.view == View.Shoulder && skill > .5f && target.mind == Foe.Mind.Hunt && Geo.FlatDistance(target.Pos, h.Pos) < 9 ? target.Head : target.Chest) : h.Pos + (go.sqrMagnitude > 0 ? go : h.facing) * 8 + Vector3.up * 1.2f;
            if (Run.view == View.Top) { feed.aim = ToStick(Quaternion.Euler(0, wander, 0) * Geo.FlatDir(h.Pos, at, h.facing)); return; }
            var ray = Cams.Sight(); var to = Quaternion.LookRotation(at - ray.origin).eulerAngles; var now = Quaternion.LookRotation(ray.direction).eulerAngles; float dy = Mathf.DeltaAngle(now.y, to.y + wander * .5f), dp = Mathf.DeltaAngle(now.x, to.x), most = Mathf.Lerp(170, 520, skill) * dt, k = Geo.Ease(Mathf.Lerp(7, 16, skill), dt); feed.look = new Vector2(Mathf.Clamp(dy * k, -most, most), Mathf.Clamp(-dp * k, -most, most));
        }
        // From above nobody shoots what is off the picture.
        static bool OnScreen(Foe f) { var v = Cams.cam.WorldToViewportPoint(f.Chest); return v.x > .02f && v.x < .98f && v.y > .02f && v.y < .98f; }
        static Vector2 ToStick(Vector3 w) { var f = Cams.Forward; return new Vector2(w.x * f.z - w.z * f.x, w.x * f.x + w.z * f.z); }

        static void Escape(Hero h)
        { if (sit) return;
            if (Time.time < dodgeAt || h.dodgeWait > 0) return; Vector3 away = Vector3.zero;
            foreach (var f in Horde.alive) if (f.Alive && f.Winding && Geo.FlatDistance(f.Pos, h.Pos) < f.kind.radius + 2.1f && !f.kind.boss) { away = Vector3.Cross(Vector3.up, Geo.FlatDir(f.Pos, h.Pos, h.facing)) * Rng.Sign + Geo.FlatDir(f.Pos, h.Pos, h.facing) * .6f; break; }
            foreach (var t in Tells.live)
            {
                if (!t.live) continue; if (t.shape == 1 && t.width > .2f) { float d = Geo.FlatDistance(t.at, h.Pos); if (t.radius < d && d - t.radius < 1.15f) { away = Geo.FlatDir(h.Pos, t.at, h.facing); break; } continue; }
                if (t.moving || !t.Covers(h.Pos, .3f) || t.total - t.time > .42f) continue; away = t.shape == 2 ? new Vector3(t.dir.z, 0, -t.dir.x) * Mathf.Sign(Vector3.Dot(h.Pos - t.at, new Vector3(t.dir.z, 0, -t.dir.x)) + .01f) : Geo.FlatDir(t.at, h.Pos, h.facing); break;
            }
            if (away == Vector3.zero) return; dodgeAt = Time.time + .35f; if (Rng.Value > .35f + skill * .6f) return; go = away.normalized; feed.Hold(Do.Dodge, true);
        }

        // "use" is held for crates and calls, not for every car he passes
        static void Fight(Hero h) { Fights(h); if (Run.hint != null && Run.hint.Contains("Drive||")) feed.Hold(Do.Interact, false); }
        static void Fights(Hero h)
        {
            if (errand != "" || Street.Now != "") { float close = 99; foreach (var f in Horde.alive) if (f.Alive) close = Mathf.Min(close, Geo.FlatDistance(f.Pos, h.Pos)); if (close > 2.6f && Run.hint.StartsWith("{use}") && Run.hint.IndexOf("street.skip") < 0) feed.Hold(Do.Interact, true); }
            bool blade = h.hands[0].def.melee; if (!target) { if (Run.lull > 0) feed.Hold(Do.Reload, h.hands[0].ammo < h.Magazine(h.hands[0].def) && Time.frameCount % 30 == 0); bool want = Supplies.Nearest(h.Pos, 1.9f, out _, out bool crate) && crate || Folk.near != "" && Folk.near == errand; if (want || Run.lull > 4 && errand == "" && !Supplies.Nearest(h.Pos, 70, out _, out _)) feed.Hold(Do.Interact, true); return; }
            float d = Geo.FlatDistance(target.Pos, h.Pos) - target.kind.radius; bool lined = h.aimFoe && Geo.Clear(h.Chest, h.aimFoe.Chest);
            if (blade) { fireHeld = !fireHeld && d < h.hands[0].def.range + 1; feed.Hold(Do.Fire, fireHeld); }
            else { bool shown = Run.view == View.Shoulder || OnScreen(target); feed.Hold(Do.Fire, lined && shown && d < h.hands[0].def.range * 1.4f); feed.Hold(Do.Aim, Run.view == View.Shoulder && d > 7 && h.hands[1] == null); }
            if (Time.time > meleeAt && (d < 1.4f && !target.kind.elite || target.Staggered && d < 1.8f)) { meleeAt = Time.time + .4f; feed.Hold(Do.Melee, true); }
            int crowd = 0; foreach (var f in Horde.alive) if (f.Alive && Geo.FlatDistance(f.Pos, target.Pos) < 3) crowd++; if (h.grenades > 0 && crowd >= 5 && d > 5 && d < 13 && Time.time > throwUntil) throwUntil = Time.time + 4; feed.Hold(Do.Throw, throwUntil - Time.time > 3.7f);
            if (!Focus.on && Focus.charge > 80 && (crowd >= 6 || Run.boss && Run.health < 50)) feed.Hold(Do.Focus, Time.frameCount % 20 == 0);
        }

        static void Steer(Hero h, float dt)
        { if (sit) { feed.move = Vector2.zero; return; }
            feed.move = go == Vector3.zero ? Vector2.zero : ToStick(go.normalized); bool calm = !target || Geo.FlatDistance(target.Pos, h.Pos) > 16; feed.Hold(Do.Sprint, calm && feed.move.sqrMagnitude > .1f && Time.frameCount % 60 < 2);
            stuck = feed.move.sqrMagnitude > .1f && Geo.FlatDistance(lastPos, h.Pos) < .4f * dt ? stuck + dt : 0; lastPos = h.Pos; if (stuck > 1.5f) { feed.Hold(Do.Dodge, true); go = Geo.FromYaw(Rng.Range(0f, 360f)); thinkIn = .5f; stuck = 0; }
        }
    }
}

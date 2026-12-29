# Joining the Game system

## Take over
- `Assets/ZB/Scripts/Game/` (30 files), `Assets/ZB/Resources/Game/Tell.shader`, `Assets/ZB/Editor/Game/` (`Remote.cs` and test scripts), `docs/JOIN-Game.md`. Keep the `.meta` files.
- `Contracts.cs` and `StandIn.cs` are untouched. No project setting or package was changed. At run time `Game` sets: `Physics.queriesHitTriggers = false`, Actor against Actor collisions ignored, `Time.maximumDeltaTime = .06`, `Time.timeScale` and `fixedDeltaTime` (only `Clock` may touch these), cursor lock.
- Classes in `ZB`: Game, Settings, Controls, Do, Feed, Arsenal, Ordnance, Cards, Skills, Survivors, Progress, Profile, Stats, Bot, GameDev, Trials, ProvingGround, Plain data types beside them. Everything else is in `ZB.Play`, so names like Foe, Hero, Horde do not clash with yours.
- `Game` starts by itself in the scene named `Game`. The proving ground replaces `Make.Town` only in the editor and only if `UserSettings/proving` exists: delete that file when the real town is in.

## Town (World)
- Solid things need colliders on Default, Ground or Prop. The walkable mesh (three sizes: 0.34, 0.62, 1.15 m) is baked from colliders inside `Town.bounds` after `Build` ends. Closed box colliders are filled; closed mesh-collider buildings leave a floor inside, which the game avoids but does better without. Steps up to 0.38 m, slopes up to 42 degrees.
- `start`, `gates` and `caches` must lie on walkable ground connected to each other. The Warden needs streets at least 2.4 m wide. Low walls and cars between 0.42 and 1.25 m high, with room behind, can be vaulted by the hero and climbed by foes.
- Raise `Ev.Broke` when something falls: pieces above 0.6 m make the walkable mesh rebuild at the next quiet moment.
- `Damage` gets blasts, slams and the Warden's charge (every 0.12 s along its line). Bullets and blades come through `IHurt` on props.
- `SeeThrough` is called in LateUpdate, after the camera is placed. Camera `fieldOfView` is ours; do not set it.
- Not yet used: `Height`, `wet`. `SurfaceAt` returning `Water` puts out fire and strengthens shocks.

## Characters (Cast)
- The game moves the root (`CharacterController` on heroes, `NavMeshAgent` on foes, both added by the game). `Drive` and `Act` must not move it: no root motion. `Drive` may turn it toward `face`.
- Limb colliders on `Layer.Limb`, listed in `Body.Zones`, present when `Make.*` returns. Each frame starts with one `Physics.SyncTransforms`, so keep them few (12 a body at most). The game moves the hero's own to `Layer.Actor`.
- `Act` returns the clip's natural length at speed 1, always the same for one action. The game measures it once, then asks for the speed it needs. It calls an unknown action once more at another speed, so starting twice in a frame must be harmless.
- **Contact**: in foe attacks (`attack`, `attack2`, `spit`, `roar`) the blow lands at **45%** of the clip. Resulting times to contact: walker .50 s, runner .38, brute .85, spitter .70, armoured .62, volatile .65; pounce crouch .42; brute charge 1.05; Warden toll 1.2, sweep .98 (.82 enraged), backhand .68, charge 1.15, summon 1.1.
- **Heroes**: whole clip fitted to a length. `melee1..3`: contact at 34% (twin swords 29%), cut ends at 57%. Lengths: katana .60/.60/.72, twin .32/.43, axe .82/1.02, spear .52/.70, hammer 1.05/1.28. `melee1` is also the gun shove (.42 s, contact .12 s in), `melee3` the finisher (.72 s, contact .30 s). `throw` .50 s, leaves the hand at .20. `dodge` .44 s (.60 when diving in Focus; travel ends .08 before). `swap` .30. `reload`: 1.2 to 2.4 s, follows `WeaponModel.Reload(t)`.
- Extra actions to support, or ignore by returning any length: `vault` (hero, .36 to .60 s; the game draws the arc of the root), `plates` (armoured: the front plates come off), `leap` (also used for climbing over walls, at speed .6 for the slow ones).
- After `Sever` of a thigh or shin the foe **crawls** at 38% speed whatever it returned: switch to crawling. `Flinch` with force above 200 is a stagger of about .75 to 1.1 s; standing still follows.
- `Hidden(true)` is also called on foes right in front of the lens over the shoulder.
- A fallen body is yours. If you pool bodies, hand them back active with their colliders on; the game removes its old component.

## Weapons and effects (Arms)
- `muzzle` on guns. `tipA` and `tipB` on blades: they are swept from 85% of contact to the end of the cut; without them the rule still hits by angle, only the contact point is less exact. A twin-sword model may carry both blades; tips on the right one.
- `Ev.Shot` once a shot; `Ev.Tracer` once a pellet and once for each arc link; `Ev.Impact` only on walls, props, plates and the Warden's bell. Blood comes from `Ev.FoeHit`. Burning ticks raise no `FoeHit`.
- `Ev.Blast` type `Blunt`: slams, bell strokes, crashes (dust, no fire). `Blade`: the Signature cutting wave. `Ev.Swing` id `chain`: the Warden.
- Replace plain shapes by setting `Shots.Look` (`shell acid frag molotov frost shock`) and `Supplies.Look` (`crate health overdrive shield freeze ammo grenade double nova`): functions from id to GameObject, pooled for shots.
- There is no event for acid puddles, so the game paints them with `Tells`. Warnings and arcs are painted by `Tell.shader`, HDRP only: the browser build needs a URP twin.

## Interface (Face)
- **Settings**: `Settings.All`, by `Settings.Groups`. Each `Entry` has id, name, text, group, type (`toggle slider choice binding`), min, max, step, value, choices, `Shown`. Use `Set`, `Nudge(id, -1 or 1)`, `Reset(group)`, `Changed(id)`. Picture and sound values are only stored: World and Audio must read `quality brightness motionBlur grain gore volume music effects ambience voices` and listen to `Changed`.
- **Keys**: entries of type `binding`. `Controls.Listen(action, slot, done)` waits for a key, `Controls.Conflicts(action)` lists clashes, `Controls.Prompt(action)` is the button of the device in hand.
- **Commands**: `Cmd.Start(hero, weapon)`, `Pause`, `Resume` (from `won` it goes on into endless), `Restart`, `Quit`, `SwitchView`. `Run.Pick(0..2)` takes a card, `Run.Pick(-1)` draws again while `Match.rerolls` > 0.
- **Data**: `Arsenal.All` (`Progress.WeaponLock(id)` is empty when usable), `Ordnance.All`, `Survivors.All` and `LockOf(id)`, `Skills.All`, `Branches`, `Attributes`, `Shop`, `Campaign.Districts`, `Cards.All`.
- **Progress**: `Level`, `Points`, `P` (coins, kills, best wave), `LockOf`, `Learn`, `Raise`, `Buy`, `Respec`, `problem` (say it if not empty). `Run.effects` ids: `overdrive double freeze ambush primed`.
- **Weapons in play**: `Hero.I.Switch(id)`, `Hero.I.Carry(right, left)`. `Hero.I.blockedAim` is true when a wall stands between muzzle and sights. `Hero.I.aimPoint` places the crosshair from above.
- During extraction: `Match.extracting`, `Match.exit`, `Match.extraction` 0..1. `Run.waves` is 8, and 0 in endless.
- **Touch**: fill a `Feed` and set `Controls.feed`.
- **Saves**: `zombie-bagarre.json` in the persistent folder with `.backup.json` beside it (editor: `UserSettings/Saves`). Version 1.

## Workshop
- Keys, editor and test builds only: F2 start, first card, restart or go on; F5 next wave; F6 no damage; F7 foes stop; F8 everything unlocked.
- An editor without a window, and an app started to play by itself, are **deaf**: `GameDev.deaf` keeps the Mac's real keyboard, mouse and pads out of the game, the pause key and the menus. Otherwise whoever works or plays on the Mac steers the bot. `GameDev.Hands(false)` makes them listen again.
- `Assets/ZB/Editor/Game/up.sh` opens the editor, `gd.sh build | run | shot name | 'GameDev.State'` asks it things without compiling. `gd.sh 'GameDev.Jump 4'`, `Spawn brute 3`, `Give katana 3`, `God`, `Freeze`, `Feel top`, `Cost`, `NavCost`, `Strip name 8 10`.
- `Bot.Go view weapon skill pace runs untilWave` (view `top shoulder both`, skill 0..1) writes one line a run to `Captures/bot.jsonl`. `soak.sh` runs a list. `Trials.Go weapons | throw | cards | moves | foes | inputs | all` writes `Captures/trials.txt`.

## Saint-Roch between the waves (added 29 December)
- `Folk.cs`: Mara, Dr Lenoir, Nocturne. Their counters stand at `Town.fronts` (found by `SaintRoch.Fronts`; a town's plan may name the places itself: `"folk": {"mara": [x, z], ...}`). They come out while `Run.lull > 0`. `Wares(id)` and `Jobs(id)` are what their page lists.
- `Quests.cs`: contracts and the four survivors' chapters as data, and `Quarters` (the streets of the town, from the plan; names are `rue.<id>` in `Resources/Join/words.txt`). `Street.cs`: the four calls during a wave (`cache`, `relay`, `hunt`, `rescue`), things left somewhere, and `Marks` for compass, pins and map.
- `Gear.cs`: clothes, relics, dyes. `Gear.Apply` is part of `Progress.Build`. Everything is saved in `Profile`; old saves are filled in by `Clean`.
- Pages: `Ui/PagesStreet.cs`. Phase `page` with `Run.page` = `mara`, `lenoir`, `nocturne`, `map` or `outfit` pauses the fight (`Game.OpenPage`, closed by `Cmd.Resume`).
- For another town: words `town.<id>` and `rue.<street>`; contracts that fetch something use the streets `moulin`, `gare`, `tanneurs` and fall back to the farthest cache.
- Checks: `gd.sh Trials.Loop`, `gd.sh Trials.Story`, `gd.sh 'Street.Force rescue'`, `pages.sh`, `moments.sh`, and `python3 Tools/webcheck.py` (does the browser project still compile?).
- `Horde.Most` is a plain number now: a phone or a browser sets it.

## Masters of the towns
- `Boss.cs` holds what they share (entrance, rings, charge, half health, `Bite`); `Warden.cs` and `Dredge.cs` choose the moves. `Boss.Awaken` gives a body its mind by `FoeKind.id`: a third master is one class and one line there.
- The Dredger: `gd.sh 'GameDev.Spawn dredger 1 8'`, then `gd.sh 'GameDev.Boss slam | sweep | wave | charge | summon | open'`; `boss.sh view move` takes three stills. `GameDev.Lamp` says what a shot meets first.
- After a journey `Game.Newcomers` warms the people of the new town. Dyes moved to rows 55 to 57 of the cast's table: 52 is the Dredger's lamp.
- `loops.sh` runs the whole road in both towns and the survivors' stories.

## Off the ground (hook and roofs, in progress)
- Everything hangs on `Rooftops.on` (`Scripts/Hook/`), **off** unless the app is started with `-zbhook` or `gd.sh 'GameDev.Hook true'`. With it off nothing changes.
- `Rooftops.cs` feels the town with rays: what can be stood on, what the hook may bite, gaps and ledges. No list to keep: a new roof counts as soon as it has a collider on a Solid layer, a renderer, a slope under 42 degrees and 1.9 m of height.
- `HeroHook.cs` (partial `Hero`): `Heights`, `Reel`, `Aloft`, `Air` are called from `HeroMove`. Public: `Hooking`, `OnRoof`, `hookReady`, `hookAt`. New action `Do.Hook` (at the end of the enum; key Z, touch id `hook`).
- `House.Sunk` goes from 0 to 1 while a house comes down.
- **Colliders the towns must give their roofs.** Chimneys are BoxColliders on the house (`House.cs`, they go with it when it falls). The fish market in the port has one for its zinc roof, made in `Harbour.Cover()` and named "hall roof"; paths leave it out (`Ways`). A new town (Les Serres): glass that carries nobody must not lie on a Solid layer above 1.9 m, everything else needs a collider under what one sees, or he sinks in.
- `Siege.cs` (shared): while he is up there it feels for the places where the roof ends (`ladders`), hands them out so that nobody queues, and opens the assault (`Go`) when enough of them stand at the walls. The longer he sits, the more they choose the edges behind his back. `FoeHeights.cs` (partial `Foe`): climbs, walks on tiles, leaps gaps, comes down again; spitters look for a place or lob over the eaves (`Shots.AcidTime`); brutes and masters ram the wall (`House.Struck`, `Hero.Shaken`, `Hero.Unseat`).
- New virtuals in `HeroBody`/`FoeBody` contracts: `Hang(from)` each frame on the line, `Land(force)`, `Cling(wayOutOfTheWall)` each frame on a wall. `Geo.Near(a, b, r)` is distance that counts height: use it for anything he can reach or take, or he takes it through a roof.
- Interface: `UiData.Hook()` (1: something to bite) and `UiData.HookAt()`; sign `HudMarks.TickHook`, touch button `hook` in `TouchPad`.
- `Launcher.cs`: owned (`Progress` count `launcher`; `Launcher.lent` for trials), from the first crate or from Mara; `Launcher.Spot` finds a roof for a crate or a call (`Street`, never while the bot plays); `Snatch`/`Foe.Yank` pull an infected when no roof is in reach.
- With the vehicles: on a pad Interact drives before it throws; `Trials.Wheels x z` checks that hook and wheel exclude each other.
- Checks: `Trials.Edges x z` (walk, dodge, run over the edge, let go, blocked, house falls), `Trials.Sit` through `Tools/sit.sh town roofs wave` in the built app, stills `roof.sh x z`, `climb.sh x z yaw wave`, `siege.sh`.

## Wanted from the interface and sound builder
- **A voice of his own for the Dredger.** He borrows the Warden's (`Sfx.kin`). Needed: `dredger_roar` (from a chest full of water, no bell in it), `dredger_attack` (effort, two or three takes), `dredger_pain` (when the ribs open), `dredger_death` (long, the lamp going out), `dredger_idle`; the chain (`swing_chain`: links and hook through the air, then on stone); the wave (a wall of water, one second); and an entrance other than `warden_bell` in `BossStart`.
- For the hook: line leaving the launcher, claw biting stone and zinc, winch pulling (loop, about a second), letting go. Icon `Resources/Ui/Icons/hook.png`.

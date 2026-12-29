# The Bloom Mother (boss of Les Serres)

`Make.Foe("bloom", seed)` gives a `FoeBody`; its `bloom` field is `BloomMother.cs`, which poses her in code. She stands about 5.5 m to the hat and 7 m to the branches, `radius` 1.24 m, on six roots that step by themselves. She is pooled, and warmed instead of the Warden when the town is `les-serres`. Everything here is looks and timing: damage, sound, camera shake and the brain are the game's.

## Move her
As any foe: move `transform.position`, call `Drive` every frame. She walks well up to about 2.4 m/s. She turns 74 degrees a second, 46 while she warns, and not at all just before a blow: step aside late and she misses. `Busy` is true and `Doing` names the action while one plays.

## Attacks
`Act(name)` returns the length. Read `((FoeBody)body).ContactTime(name)` right after it rather than copying these numbers.

| `Act` | Length | Lands at | Warning | What to hit |
|---|---|---|---|---|
| `roots` | 2.8 s | 1.26 s | right arm straight up, far above the petals; the other folded in | the arm reaches 2.9 m ahead; the roots come up wherever you call `Erupt` |
| `seeds` | 2.6 s | 1.17 s | petals fold right back, arms swept behind, the heart thrust forward | pods leave along `Seed(i, count, spread, out from, out way)` |
| `brood` | 3.6 s | .90 s hands in the soil, then heaves at 1.62, 2.16, 2.70 s | drops almost to the ground, petals shut, both arms spread wide in the soil | bring one infected out of the ground at each heave |
| `sweep` (also `attack`, `attack2`) | 2.6 s | 1.17 s | wrung round to her left and leaning, that arm stretched far out | an arc from 105 degrees on her left, through the front, to 128 degrees on her right; reach 5 m |

Others: `arrive` 5.6 s (comes out of the soil; beats at .78, 2.24 and 4.48 s, the second is both hands slamming down), `roar` 2.6 s, `stagger` 2.2 s, `reel` (or `open`) 3.4 s, `opening` 4.4 s (the cage bursts at 1.98 s). `Die` plays 4.8 s, she hits the ground at 3.36 s and is at rest at about 5.4 s.

A blow keeps running if you start another `Act`, so wait for `Busy` to end, or use `stagger` and `reel` to break it on purpose.

`sink` 1.5 s lets the ground have her; she then stays under until `rise` 2.6 s (lands at 1.17 s: first the flower shows, then all of her comes up). Move her between the two.

## Her fight
`Scripts/Game/Bloom.cs` (class `Bloom`, a `Boss` like `Warden` and `Dredge`; `BloomGround` in the same file keeps pods, sap and standing roots). Numbers are in `FoeKind` and at the top of the file.
- Roots under where the hero is heading, through walls, never on ground she cannot reach; they stand a few seconds and scratch. Seeds land in a fan, lie .65 s, burst, and leave sap (`Hero.mired`). Brood: three, at most four alive. Sweep within 4.7 m. From above she does nothing while she is out of the picture: she walks, or sinks and comes up 5 to 7 m from the hero where the mark shows.
- One rule for rounds, blades and blasts (`Bark`): the heart counts from the front only; everything else is bark, three tenths. Fire always bites.
- Half health: `opening`. Then blows in pairs, roots three in a row, and after each pair `reel` for 2.1 s, double damage at the heart.
- Try it: `gd.sh 'GameDev.Spawn bloom 1 9'`, then `gd.sh 'GameDev.Boss roots | three | seeds | brood | sweep | dive | spent'`. After a fight, `gd.sh 'get Bloom.report'` says how long it took and what hit.
- In the workshop the town opens with `Temp/town.txt` = `les-serres`, written before play starts. `WorldRemote` slows the editor to 6 frames a second when nobody asks it anything: send it `wait 100000` before a bot run.

## Events on `bloom`
- `Beat(name, index, position)`: every moment above when something lands. Hang sound, shake and damage on it.
- `Footfall(position)`: a root sets down.

## Roots and pods
- `BloomMother.Erupt(at, seconds, size)`: roots break the ground at `at`, stand for `seconds`, and sink. Up in .15 s, down in .55 s. Mark the spot on the ground yourself at the start of `roots`, 1.26 s before.
- `BloomMother.Pod()`: a new seed pod to throw; it is yours to move and to destroy.

## The heart
- `bloom.heart` is its Transform (bone `heart`; `body.chest` is the same).
- **`Limb.Chest` is the heart alone**, a capsule of .46 m radius. The vessel behind it is `Belly`; `Head`, `ArmL/R`, `ForearmL/R` and the six roots (`ThighL/R`, `ShinL/R`) answer for themselves. She cannot be severed.
- `bloom.Bare`, 0 to 1: how far the cage gapes. Suggested damage to the heart: a quarter through the ribs at 0, full from .5 up. It gapes in `reel` (about .6) and stays open in phase two.

## Second phase: the heart opens
Play `opening` and set `Run.bossPhase = 2` in the same frame, with `Run.boss` this body. She then stays open, petals wider, faster beat, more light. Without `Run`, set `bloom.Rage` 0 to 1; -1 follows `Run`.

## Seen from above
When she stands between the top camera and the hero, what is above the hero thins out round them. It uses `Run.heroBody` and `Run.view`; nothing to call.

## Change her look
The table `LOOK` at the top of `Tools/Cast/bloom.py`: length and spread of branches and twigs, blossoms, colours of hat, ribbon, apron, sleeve, glove, petals, how torn they are, how much moss. Then `build.py bloom`, `tex.py bloom`, and in the editor `CastImport.Looks bloom bloomroot bloompod` and `CastImport.Sheets bloom`.

## Take
In git: the Cast folders and `Tools/Cast`. By hand, with their .meta files, from `Assets/ZB/Resources/Cast/`: `Looks/bloom`, `Looks/bloomroot`, `Looks/bloompod`, `sheets_bloom.asset`.

## On a phone: `CastSlim`
Her sheet has 15 pictures. The last two, weathered wood (13) and iron (14), are only on tool handles and hoops. `CastSlim.on = true` is the switch: 13 pictures stay, and those two read pale root (2) and leather (10) instead. Seen side by side in the editor I found no difference.
- **While playing** (any machine): set it before the first body is made. `Wardrobe` then cuts the sheet and renumbers the meshes itself.
- **In the light build** (`CastShrink`): set `CastSlim.on = P` at the start of `Go` and `false` at the end; in `Pictures` loop over and write `CastSlim.Depth("bloom", s.depth)` pictures for `sheets_bloom`; in `Look` write `CastSlim.Slice(l.set, U[0][v].z)` as the third number of the first coordinates. Leave the switch off in the finished game, whose files are then already cut.
- `CastShrink` needs her in the third town's own pack (`bloom bloomroot bloompod`), and about 7000 triangles for a phone, as the other bosses.

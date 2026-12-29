# Joining Les Serres

The third district: `Make.Town().Build("les-serres", seed)`. Same `SaintRoch` class, same contract, damage, NavMesh, gates, caches, hours and weather. Everything said in `JOIN-World.md` and `JOIN-Port.md` still holds. The people and the Bloom Mother are the cast builder's: see `JOIN-Bloom.md`.

## Take over
In git, all in World's folders (with their `.meta` files):
- `Assets/ZB/Scripts/World/`: new `Garden.cs`, `Warmth.cs`, `WorldWalk.cs`; changed `SaintRoch.cs`, `Kit.cs`, `Thing.cs`, `Architect.cs`, `Harbour.cs`, `Ways.cs`, `WorldDev.cs`, `WorldRemote.cs`
- `Assets/ZB/Shaders/World/Town.hlsl`: thing kinds 8 (glasshouse pane), 9 (clipped hedge), 10 (canvas, with or without a lamp inside), 11 (mushrooms), the leaf made of triangles, foliage that thins away in front of the shoulder camera, wet gravel with wheel marks (`_ZBGarden`)
- `Assets/ZB/Resources/World/`: `M` (new materials), `P` (four plant prefabs now point at lighter meshes)
- `Assets/ZB/Resources/Sh/TownPollen.shader`
- `Assets/ZB/Editor/World/TownArt.cs`
- `Tools/world/`: `plan_serres.py`, `kit_serres.py`, `gentex_serres.py`, `turn.sh`, `commit.sh`, `web/TownPollen.shader`; small changes in `look.sh`, `game.sh`, `round.sh`

Not in git: `zsh Tools/world/hand_over.sh <main project>` lists them, with `go` it copies what is missing there and touches nothing else. That is the town, its signs, four lighter plants, the recorded pipelines, and the Bloom Mother's looks, sheets and sounds. `sheets_foe.asset` differs too, but main's is the newer one: leave it. World's own:
- `Assets/StreamingAssets/Town/les-serres/` (kit.bin, ground.bin, solid.bin, height.raw, surface.raw, ctl.png, plan.json; 18 MB)
- `Assets/ZB/Art/World/Gen/enseignes_serres_*.png` (the only new pictures: everything else uses the first two towns' textures)
- `Assets/StreamingAssets/Town/<town>/warm.graphicsstate` for all three towns: the recorded pipelines (see below). Without the file a town plays as before, with long frames in its first night
- the `*_light.asset` of `shrub_01`, `shrub_02`, `shrub_04`, `dry_branches_medium_01` in `Assets/ZB/Art/World/Props/`. Without those the changed prefabs in `P` lose their mesh.

To make the files again: `Tools/.venv/bin/python Tools/world/kit_serres.py`, then `plan_serres.py` (writes `/tmp/zbs_plan.jpg`, a picture of the plan), then `look.sh ed TownArt.Mats`.

## For the game
- The town hangs on one flag, `Campaign.Serres` in `Waves.cs`: **off** unless the app is started with `-zbserres`. Setting it to true opens the third town to the player.
- **The Bloom Mother**: `Garden.I.bossGate` is on the central walk between the lawns (0, -6). Within 14 m of it (`Garden.I.plan.arena`) nothing stops or hides a body; the root heap in the dry basin stands 16 m south as a backdrop. `Waves.Boss` uses it. `Garden.I` is null in every other town. Her open ground: the two lawns, x -35..35, z -66..3.
- `Harbour.Roofed(at)` now also answers for the glasshouses, so the lamp rule in `Match` needs no change.
- Counters: Mara in the gardeners' row, Lenoir further along it, the night pedlar on the tram avenue (`plan.folk`).
- **Glass** breaks by the pane: one bullet takes a pane out, a blast runs through a house as a wave (at most 16 panes a frame). It raises `Ev.Broke` / `Ev.Impact` with `Surf.Glass`. Low walls of 0.6 to 0.7 m stay, so an empty lower pane can be climbed through in the palm house and its wings; in the nurseries the seed tables stand right behind most of the walls. Panes are not part of the walking map: the dead use the doors.
- Things that blow up: gas bottles (5.5 m), fertiliser sacks (6 m), drums, both boilers (420 health, 7.5 m).
- From above, one glass roof opens at a time over the hero (`Garden.Look`); the orangery, the boiler house and the middle shed use `SeeThrough` as before.
- Street names are in `Resources/Join/words.txt` (`rue.*`): avenue, axe, ceinture, palmiers, semis, labyrinthe, kiosque, jardiniers, chaufferie, orangerie.

## Vehicles: where they fit
**Les Serres.** Five parked cars stand where there is room to pull out (`VEHICLES` in `plan_serres.py`), and `Garage` takes them: (40, -74.6) south drive, (-81.6, 8) west drive, (71.5, 21) boiler yard, (2, 88.6) north drive, (-36, -86) avenue. With the flag on, all six vehicles found a place. The loop is the belt drive, 6 m wide, a rounded rectangle (`streets.ceinture`): x ±80, z -73 to 87. It joins the tram avenue (7 m of carriageway, z -95 to -88) through the main gate, which is about 7 m clear between its open leaves, and the boiler yard on the east. The central walk (8 m) and the walk between nurseries and gardeners' row can be driven too. Hedges and glass should give way to a vehicle: panes answer `Hurt`, the low walls do not.

**Saint-Roch.** The ring ouest, nord, est, sud has carriageways of 6.8 to 7.4 m, but wrecks stand on it: they must be pushed or a few taken out of the plan. Places: the petrol station forecourt (70, -71), the barrier in the east (66, -13), the north street (20, 95).

**Port des Cendres.** Loop: the road z -60 to -49, north by x 13 to 28, west along the bars' street, back by the market forecourt. The great quay (x 8 to 66, z 24 to 61) is the open stretch. Places: road (-20, -54), great quay (20, 34), army corner (67, 41). The invisible edge of the quay holds walkers only by layer: a vehicle needs the same mask.

## Grappling hook: where it is worth it
**Les Serres.** `Garden.I.plan.roofs` lists 13 flat places with outline, height and how one gets up ("escalier" stairs, "grappin" hook only):

| Roof | Height | Way up |
|---|---|---|
| Orangery, x -72..-44, z 10.5..20.5 | 6.2 | stairs, north side |
| Boiler house, x 46..60, z 21..34 | 5.3 | stairs, east side |
| Ridge walks of the palm house wings, 1.8 m wide | 7.5 | hook |
| Water tower platform (66.5, 49) | 8.3 | hook |
| Ridge boards of the four nurseries, 1 m wide | 4.6 | hook |
| Middle shed, pump room | 3.4 to 3.5 | hook |
| Lodge by the gate, north of the south drive, tram shelter | 4.1, 3.2 | hook |

Good flights: nursery to nursery (about 11 m between ridges), boiler house to water tower (12 m), pump room to water tower (7.5 m), orangery to the west wing. The orangery stands 13.5 m from the west wing: only for a long rope. Reasons to go up: crates on the orangery, the boiler house, the tower, the pump room, the middle shed and the lodge; long views down the lawns; a glass roof breaks under fire, so the one below is no longer safe.

**Saint-Roch.** Canopy of the petrol station (70.5, -71.2; about 5.4 m, 13 by 7.4) to the garage roof (about 4.6 m), a gap of 7.5 m. Then the tops of the bus, the lorry and the container at the barriers (2.6 to 3.2 m). The tall houses have pitched roofs: nothing to stand on.

**Port des Cendres.** Container stacks in the east (tops at 2.6, 5.2 and 7.8 m, gaps of 3 to 10 m) are the best ground for it in the whole game. Tank tops (7.4 m), the crane's stairs, the hut roofs behind the bars. The market roof slopes 12.6 degrees from 6.4 to 9.3 m: walkable.

Roofs here are solid for bodies and bullets, but the walking map covers only what stairs reach, so the dead will not follow a hero on a hook-only roof. Spitters can still reach them.

## For the browser
`Tools/world/check_web.sh`: these scripts compile with `ZB_WEB` and every patch fits. Nothing has been run in a browser. To do there:
- `Town.hlsl` is shared, so kinds 8 to 11 come along by themselves. They use no textures. `zhedge` calls `ddx`/`ddy` inside the branch on `Kind`, which is the same for a whole draw. If hedges cost too much on a phone, take its three layers down to two.
- `patches.py`: `Garden.Mood` sets `Climate.TopLift = 1.3f`. It needs what `Harbour.cs` got there (about .3 to .4), and perhaps less `Moon`.
- `WebFiles.All`: add `les-serres/` with the same nine names as the port.
- `LightBake.cs`: 52 lamps, 24 lights under glass and in tents. `sync.py`: read this plan for its scans.
- `Tools/world/web/TownPollen.shader` goes to `Assets/Web/Resources/Sh/` (never compiled).
- `Meadow` draws the grass with `Graphics.RenderMeshInstanced` (reach 21 m, `Meadow.Reach`): shorten it or leave it out on a phone, the ground below is painted as grass already.
- Panes are one mesh a house with their state in the vertex colours, one material for each of three colours, opaque with a stipple: no transparency to sort.
- New textures: only the signs. The town's own files are the weight: see `kit.bin`.

## Long frames
The first night on a Mac that never ran the app stopped up to two seconds in the middle of a fight: every new combination of shader and state is compiled when it is first drawn. `Warmth.cs` prepares a recorded list of them while the town loads. To record again after big changes of shaders or materials:
1. `Tools/world/app.sh build dev` (a development build in `Builds/Dev`: Unity records nothing in a released one; half an hour).
2. `DEV=1 Tools/world/app.sh open <town> -zbtrace`, play or let the bot play in both views, then `DEV=1 Tools/world/app.sh do "Warmth.Save <town>"`.
3. Copy the file from the bot's folder to `Assets/StreamingAssets/Town/<town>/warm.graphicsstate`.

`-zbcold` switches the preparation off, to compare. `app.sh build` makes a released app under the name "Zombie Bagarre Atelier" with its own saves; `app.sh do` takes the same orders as `look.sh do`.

## Looking round
`Tools/world/turn.sh "-" "Eye premiere" "Top seuil"` waits for the editor, opens it, makes one sheet and closes it. Spots: pelouse allee_centrale vasque palmiers aile semis semis_dehors ruelle_verre orangerie orangers maze bosquet terrasse jardiniers chaudieres chaufferie chateau tram grille ceinture premiere seuil devant parterre. `game.sh les-serres` runs the whole game here.

Checks: `WorldDev.Check` (gates, crates, roofs with stairs, what can be walked), `Pink <still>` (materials that are missing, magenta dots in a still), `Catch 40` (every frame over a tenth of a second and what filled it), `Reach x y z`, `Tufts false` (draw the small plants at any distance).

One editor for this folder: whoever starts it writes `Logs/zb_editor.owner` ("world" or "cast", and the pid) and removes it after `zb.py down`. Send nothing to an editor signed by somebody else. `turn.sh` does this by itself.

## Known to be weak
- In the built app on a busy Mac: median 11 to 18 ms a frame, main thread 6 to 7 ms, both views, waves 1 and 2. When other programs hold the graphics chip, the picture waits 100 ms and more; that is not the town.
- About 5.8 M triangles are drawn on the lawn in front of the palm house, shadows included, against 5.5 M in the port's heaviest view.
- After a change to `Town.hlsl` the first start in the editor took one to three and a half minutes.
- The low walls of the glasshouses, the roofs and the frames never break; only panes do. Two of the three sheds and the small houses come down under blasts; the middle shed, the lodge, the pump room, the boiler house and the orangery take marks but stand.
- The hook flights follow from the measures, nobody has played them. A hero on foot goes once round the belt drive without a stop, and climbs into the palm house through a broken pane.
- Dusk, dawn and daylight have not been looked at here; rain and fog once each.
- The potting tables are dark, and the park wall is plain where no ivy grows.

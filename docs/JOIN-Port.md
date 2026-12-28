# Joining Port des Cendres

The second district: `Make.Town().Build("port-des-cendres", seed)`. Same `SaintRoch` class, same contract, damage, NavMesh, gates, caches, hours and weather. Everything said in `JOIN-World.md` still holds.

## Take over
In git (all in World's folders, changed or new, with their `.meta` files):
- `Assets/ZB/Scripts/World/`: new `Harbour.cs`; changed `SaintRoch.cs`, `Kit.cs`, `Thing.cs`, `Climate.cs`, `Architect.cs`, `Ways.cs`, `WorldDev.cs`, `WorldRemote.cs`
- `Assets/ZB/Shaders/World/Town.hlsl`: ground kind 6 (water), thing kind 7 (painted steel), the roof that opens
- `Assets/ZB/Resources/World/`: `M` (new materials), `M/P` and `P` (9 new scans; some old prefabs now point at lighter meshes), `sky_port.hdr`, `signs_port.txt`
- `Assets/ZB/Resources/Sh/TownBeam.shader`
- `Assets/ZB/Editor/World/`: `TownArt.cs`, `WorldBridge.cs`, `Bench.unity` (the game's scene without the game, for looking round)
- `Tools/world/`: `plan_port.py`, `kit_port.py`, `gentex_port.py`, `fetch_port.py`, `see.sh`, `game.sh`, `check_web.sh`, `web/`; small changes in `look.sh`, `sheet.sh`, `round.sh`

Not in git, copy them:
- `Assets/StreamingAssets/Town/port-des-cendres/` (kit.bin, ground.bin, solid.bin, height.raw, surface.raw, ctl.png, plan.json; 19 MB)
- `Assets/ZB/Art/World/Surf/`: `container_side`, `rusty_metal_04`, `weathered_plank_siding`, `metal_plate` (`_d _n _m`)
- `Assets/ZB/Art/World/Gen/`: `enseignes_port`, `marques`, `filet`, `filets`
- `Assets/ZB/Art/World/Props/`: `lifebuoy life_jacket ocean_buoy lateral_sea_marker boulder_01 wicker_basket_01 industrial_storage_cart worn_metal_rack plastic_container`, and every `*_light.asset` in the other folders. Without those the changed prefabs in `P` lose their mesh.

The simplest way is to copy the whole of `Assets/ZB/Art/World`.

## For the game
- `Run.town = "port-des-cendres"` before the town is built. `Harbour.I` is null in every other town.
- **The Dredger**: `Harbour.I.bossGate` is the slipway in the north-east, where it should come up. `Waves.Boss` picks the nearest gate today. Its open ground is the great quay, x 8..66, z 24..61.
- **Nobody falls in.** An invisible edge (built-in layer 4) stops whatever walks; bullets, limbs, debris and thrown things pass. The sea answers rays on `Layer.Ground` and `SurfaceAt` says `Water`. Bodies that go over splash, sink and lie on the bed at -6.9 m.
- Thrown weapons are not rigid bodies: a grenade splashes (World answers its `Ev.Impact`) but then lies on the surface until it goes off. If it should sink, let `StepThrown` ignore hits where `Harbour.Sea(point)`.
- `Height` over the sea is 1.5 m under the surface, so crumbs and shells vanish.
- Fuel tanks, tank wagons and the tanker have 260 health, blast 7 to 9.5 m, set each other off, and leave a torn shell that burns for good. They raise `Ev.Blast`, `Ev.Fire` and `Ev.Broke` like every barrel.
- From above, the market roof and the walls over 2.7 m thin away while the hero is inside (`SeeThrough` does it).
- `Town.Hour(3)` is the hour before dawn here. `Harbour.Mood` sets the light; it is undone when another town is built.

## For the browser
`Tools/world/check_web.sh` applies `ZombieBagarre-web/Tools/patches.py` to these scripts in /tmp and compiles them with `ZB_WEB`: every patch fits and these files compile (checked on 29 December at 00:48). Since then the main game made `Horde.Most` changeable and the browser project relies on it: run the check again once these files are in the main game. Nothing has been run in a browser. Still to do there:
- `WebFiles.All` lists Saint-Roch's files only. Add `port-des-cendres/` with `kit.bin plan.json height.raw surface.raw ground.bin solid.bin ctl.png light.bin env.bin`, fetched when that town is wanted.
- `LightBake.cs` writes to `Town/saint-roch/`; the map size (135 m) is the same here. 58 lamps, 12 lights in the market, a few on the boats.
- `sync.py` keeps only the scans named in Saint-Roch's plan: read this plan too. `sky_port.hdr` is not needed there, skip it as `sky_night.hdr` is.
- `Tools/world/web/TownBeam.shader` goes to `Assets/Web/Resources/Sh/` (never compiled); `web/port.jpg` is the sky picture, turn 262.
- Sky light for `Climate`: Up .482 .708 1.018, Around .578 .779 1.020, Under .123 .176 .244.
- All materials use the four known shader graphs, so the builder replaces them as before. The water is a ground material.

## Looking round
`Tools/world/look.sh up`, then `see.sh "start" "Eye pont" "Top quai"` gives one sheet. Spots: bassin maree bars quai filets phare pont grue grand cale armee allee conteneurs depot criee criee_nord route hangars rails capitainerie chantier. `Crowd n x z spread` puts infected about. `TOWN=saint-roch` for the old town. `game.sh` runs the whole game here.

## Known to be weak
- The 7 ms frame is not reached or proven: main thread 10 to 16 ms with the Mac at load 40, against 16 to 17 for Saint-Roch at the same moment.
- No distance levels of detail: shapes are light instead (2.7 M triangles in the whole port, 2 to 2.7 M drawn, shadows included). `nettle_plant`, `weed_plant_02` and `wooden_barrels_01` are the heaviest left.
- From above the water is dark and tells little; the tents are plain; wet patches on the ground read as dark blots.
- Boats, containers, sheds and the crane take marks and soot but never break or move (the boats roll a little). Only the houses fall.
- Dusk and dawn were not looked at; daylight once.

# Joining the World system

## Take over
Code and art made by World (whole folders, with their .meta files):
- `Assets/ZB/Scripts/World`, `Assets/ZB/Editor/World`, `Assets/ZB/Shaders/World`
- `Assets/ZB/Resources/World` (materials `M`, props `P`, `ground_ctl.png`, `sky_night.hdr`, `signs.txt`, `Wounds.compute`, `foliage.asset`)
- `Assets/ZB/Resources/Sh/TownRain.shader`, `Assets/ZB/Resources/Sh/TownFlame.shader` (FilmLens in the same folder is unchanged)
- `Assets/ZB/Art/World` (Poly Haven surfaces and props, drawn signs and posters; not in git, copy it)
- `Assets/StreamingAssets/Town/kit_zb.bin`, `Assets/StreamingAssets/Town/saint-roch/` (not in git, copy them; `kit.bin` and `cars.bin` are unchanged)
- `Tools/world` (plan, kits, textures, graphs, viewing scripts), `docs/JOIN-World.md`

`Assets/ZB/Art/Town` is still needed: many materials use its textures. `Assets/ZB/Resources/Town` is no longer used.
Copy the `.meta` files too: materials point at textures and shader graphs by id.

## Use
`Make.Town()` gives a `SaintRoch`; start its `Build("saint-roch", seed)` as a coroutine. It needs a camera tagged MainCamera and nothing else.
- `Town.I` answers `Height`, `SurfaceAt`, `Damage`, `Hour`, `Weather`, `SeeThrough`. `gates`, `caches`, `start` are on the NavMesh and reachable. `SaintRoch.S.wideGates` are the gates a 0.8 m body can use.
- NavMesh: `Ways.Small` (radius .35) and `Ways.Large` (.8) are the agent type ids for `NavMeshAgent.agentTypeID`. They exist only once `Build` has run. The mesh follows the town when things break, about a second later.
- Call `SeeThrough(heroFeet, view)` every frame. From above it also lifts exposure by .75 stop, thins the fog and adds a faint fill light over the hero.
- Blasts: whoever makes one raises `Ev.Blast` and calls `Town.I.Damage`. Barrels, pumps and cars do both themselves when they go up. **World never hurts bodies**: Game has to hear `Ev.Blast` for that, and must not call `Town.I.Damage` again for a blast it did not make.
- Collapse: houses with one storey above the shop (and small two-storey ones) come down when worn out. `Ev.Broke(centre, Surf.Stone, size > 6)` is the signal for dust, noise and shake.
- `Climate.I.Quality(0..2)` for the settings menu; `Climate.Lightning(seconds until thunder)` for sound.
- Standing fires (cars, braziers) are World's (`Flames`); `Ev.Fire` is raised only for the burst.
- Looking round: `ZB.WorldDev.Spots()`, `Top("place")`, `Eye("place")`, `At(x, z, yaw, fromAbove)`, `BlastAt(...)`, `Fall(x, z)`, `Check()`. Without compiling anything: `Tools/world/look.sh`.

## Settings the lead owns
- Global settings must keep `ZB.FilmLens` in the custom post-process list, as they do now.
- Do not add an AssetPostprocessor that handles textures without need: every texture is imported again (20 minutes here).

## Known to be weak
- The shoulder camera's fade (`SeeThrough` with `View.Shoulder`) is written but was not seen working with something in the way.
- Frame cost was only measured with the Mac overloaded (load 50 to 200). Main thread 16 to 22 ms, about half of it drawing; the GPU figure Unity gives in batch mode (1 to 3 ms) is not to be trusted. Measure again on a quiet machine before believing the 7 ms budget. First things to cut: `Lamps.Shadows`, `Climate` quality 1, moon shadow distance.
- Cars are Pave's generic shapes: fine from above and at 5 m, plain at 1 m. No interiors, no doors.
- The dust cloud of a collapse (`Rubble.Dust`, local fog) could not be seen in stills. The effects system should answer `Ev.Broke` with size over 6.
- Blast holes in facades get lost under their soot at night.
- Closed courtyards inside the blocks can be seen from above but not walked into. One street-end gate (gare, south) is reached only by the small agent.
- Daylight (`Hour` 6 to 20) works but was only looked at once or twice; dusk and dawn never.
- Browser build: HDRP calls are behind `#if !ZB_WEB`, but it has not been compiled that way; the shader graphs are HDRP only.

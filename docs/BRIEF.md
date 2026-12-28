# Zombie Bagarre 5: what we are building

Rebuild of the owner's Three.js game (all of it is in `Ref/old`, including unfinished work from October) in Unity 6000.5.1f1, HDRP 17.5, for Mac first, then a lighter browser and phone build (URP, WebGL 2). The owner asked for "absolutely beautiful, AAA grade", **photorealistic and gritty**, playable with **two switchable cameras**: a close tilted top-down view and over the shoulder.

## The picture
Saint-Roch, a small French town under quarantine. Around 3 in the morning, it has just rained and may start again. Wet asphalt and granite setts mirror sodium street lamps, a green pharmacy cross, a red tabac sign, burning cars and the cold blue of the moon in the haze. Haussmann and provincial façades, shutters, awnings, zinc roofs, a church with a bell tower, a market square with a fountain, a café terrace knocked over, army checkpoints: concrete barriers, floodlights, tape, sandbags, tents, abandoned vans.
References for quality and mood (never copy their designs): The Last of Us Part II, Days Gone, the Resident Evil remakes; from above, The Ascent and Diablo IV.
- **Light tells the story.** Dark, never murky: pools of warm light, cold fill, strong silhouettes, volumetric haze, visible rain in the light cones. The hero and the infected must read at a glance from above.
- **Grime with reason.** Leaks under sills, tyre marks, leaflets, broken glass, moss at kerbs. No clean flat surface anywhere. No tiling that shows from above.
- **Weight.** Hits land: recoil, flinch, stagger, blood on the ground and walls, brass that bounces, windows that break where they are shot.
- No real brands, shop names or logos. Text in the world is French.

## Cameras
| | Top | Shoulder |
|---|---|---|
| Tilt, lens | about 54° down, 35° field of view | follows the aim, 58° (44° aiming) |
| Distance | 13 to 17 m | 2.1 m, right shoulder |
| Must hold up | silhouettes, ground, roofs seen from above, 40+ infected at once | faces, hands, guns and walls from 1 m |

## Who owns what
Code goes in `Assets/ZB/Scripts/<System>`, editor tools in `Assets/ZB/Editor/<System>`, art in `Assets/ZB/Art/<System>`, things loaded at run time in `Assets/ZB/Resources/<System>`. Touch only your own system's folders. If you need something changed elsewhere, say so in your report.

| System | Folder | Delivers |
|---|---|---|
| World | `World` (art also in `Art/Town`, `Resources/Town`) | `Town`: streets, buildings, dressing, damage and collapse, light, weather, sky, film look |
| Cast | `Cast` | `Make.Hero`, `Make.Foe`: bodies, clothes, animation, wounds, falls |
| Arms | `Arms` and `Fx` | `Make.Weapon`; all effects, driven by `Ev` |
| Game | `Game` | hero control, cameras, input, foes' behaviour, combat rules, waves, upgrades, progress, saves, settings values |
| Face | `Ui` and `Audio` | HUD, menus, sound and music, driven by `Ev`, `Run`, `Cmd` |

`Contracts.cs` is the seam between them, `StandIn.cs` has plain shapes for whatever has not arrived. Plug in with `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` and set your `Make.*` delegate or subscribe to `Ev`. Do not edit those two files.

## How to work
- You have your own copy of the project (its own folder, its own editor). `Tools/zb.py` starts the editor without a window, compiles, runs C#, and takes stills. Read its header. Shut your editor down (`zb.py down`) whenever you will not need it for a while, and at the end. The Mac has 64 GB and other work is running on it.
- **Never touch** other Unity editors or projects (Gloamreach, Pave and others are open), `~/vibecoding/jeudelapub`, or anything outside your copy. Never kill a process you did not start. Never push to GitHub.
- `Ref/pave` (photoreal Paris street game: façade kit, materials, sky, props, cars, browser port), `Ref/gloam` (action game: gore, cutting bodies, fire, footprints, sound mixing, controller haptics, finishing moves, film lens) and `Ref/old` are for reading and porting. Take what works, rewrite it readable. Look before inventing.
- `Tools/dl` is scratch for downloads. Free sources we may use: Poly Haven (CC0; API `https://api.polyhaven.com`), ambientCG (CC0), freesound only CC0, and what is already in `Assets/ThirdParty` (Unity Asset Store: may ship in the game, not as files). Blender is `/Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup -P script.py`. Python: make `Tools/.venv` with `python3 -m venv`.
- **Judge by looking.** Take stills from both cameras' distances, open them with Desktop Commander's `read_file` (keep them at 1280 to 1600 px wide, JPEG), be a harsh art director, fix, look again. A passing compile proves nothing. Compare with the references above and name what is still weaker.
- Readable C#: short methods, plain names, comments that say why. No giant one-line files. No per-frame garbage, no `Find` in `Update`. Pool what repeats.
- Frame budget at 1920 x 1080 on the M4 Max: 60 fps in the worst fight, so about 16 ms for everything: world 7, cast 4, effects 2, the rest 3.
- The browser build comes later from the same source: keep HDRP-only calls in few places, behind small wrappers, wrapped in `#if !ZB_WEB`.
- Commit often in your own copy (`git add -A && git commit`). The lead merges.
- Report at the end, short: what works, what you saw with your own eyes, what is weak or missing, frame cost, anything the lead must know to join it up. Do not claim what you did not check.

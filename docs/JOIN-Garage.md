# Joining the vehicles

Everything of mine is in new files. The few lines below are the only changes to files that belong to others.

## Copy
| What | In git? |
|---|---|
| `Assets/ZB/Scripts/Drive/`, `Assets/ZB/Editor/Garage/` | yes |
| `Assets/ZB/Resources/Drive/` (prefabs, measures, sound loops) | yes |
| `Assets/ZB/Resources/Ui/Icons/` car, carhealth, handbrake, horn, getout | yes |
| `Assets/ZB/Art/Drive/` (Mesh, Tex, M) with its `.meta` files | **no, copy by hand** |
| `Assets/ZB/Resources/Audio/Fx/car_*.wav` with their `.meta` files | **no, copy by hand** (21 recordings from `ZombieBagarre-sound`; delete older `car_*.wav` first) |

Copy the `.meta` files too: the prefabs point at the meshes and materials by them. If a prefab ever comes up empty, run `ZB.Ed.DriveImport.All()` (menu ZB / Vehicles / Rebuild prefabs).

## Off until it is good
Everything hangs on `Garage.on`, as the roofs hang on `Rooftops.on`. It is **off** unless the app is started with `-zbdrive`, or `DriveDev.On(true)` is called. With it off there are no cars with keys, no prompt, and the parked cars keep the town's own bodywork. Two things show even then: the new explosions, and `GameDev.deaf` for windowless runs.

## Hooks
| File | Edit |
|---|---|
| `Game/Hero.cs` | `Tick`: `if (car) { Ride(dt); return; }`. `Hurt`: `float share = Shielded(h); if (share <= 0) return;` and `h.amount * share`. `Seep`: `(car ? amount * .15f : amount)` |
| `Game/Cams.cs` | `static partial class`; `Ride(h, real);` after the two shots; `&& !h.Riding` for the ring at the feet |
| `Game/Match.cs` | `Tick`: `bool asked = Garage.Tick(dt) || ...` |
| `Ui/Hud.cs` | End of the constructor: `Dashboard(frame);` |
| `Ui/TouchPad.cs` | `partial class`; `AtTheWheel();` in `Tick`: the dodge, throw and use buttons wear the handbrake, the horn and the way out |
| `Game/GameDev.cs`, `Game/Controls.cs`, `Game/Game.cs`, `Ui/UiRoot.cs`, `Ui/Nav.cs` | `GameDev.deaf` (see `JOIN-Game.md`) |

### With the hook
- No line from the seat: `Hero.Ride` replaces the walking frame, so `Heights` is not called, and `Board` clears the mark.
- No driving off from the line or a roof: `Garage.Tick` gives no prompt and `Board` refuses while `Hooking`, `OnRoof` or `sinking`.

### Changed besides the hooks
| File | What |
|---|---|
| `Shaders/World/Town.hlsl` | Two additions for `_ZBHero.w` above 2.5, which `Garage.LateUpdate` sets over the shoulder while riding: a wider opening round a car, and leaves between lens and car thin out. Values 0 to 2 behave as before. |
| `Scripts/Fx/FxGore.cs` (`Fx.Explode`) | Every explosion: shorter and weaker flash, darker cloud, black smoke from the first moment |
| `Shaders/Fx/FxBody.hlsl` (`Smoke` with fire) | The fire shows in the clefts of the cloud instead of as one flat bright shape |

Nothing else calls the vehicles. `Garage` starts by itself, watches `Hero.I` and `Town.I`, and lays the cars out when a night begins.

## What uses which button
No new `Do`. Interact gets in and out, Dodge is the handbrake, Melee or Throw is the horn, Fire and Aim shoot from the window, move steers.
- From above and on touch, `move` is the direction to go in.
- Over the shoulder with keys or a pad, `move.y` is the pedals and `move.x` the wheel.

## For the browser build
- Compiles with `ZB_WEB`; it has not been run in a browser.
- `Resources/Drive/CarPaint.shader` paints blood, scrapes and cracks at run time. It is plain vertex and fragment code, 1024 pixels in the web build and 2048 on the Mac. It uses `CommandBuffer.CopyTexture` between render textures.
- `CarMarks.cs` names the web material's pictures `_BaseMap` and `_MaskMap`. Check these two names against the web materials.
- `DriveImport` makes HDRP/Lit materials with `_d _n _k` pictures, one 2048 atlas set per vehicle, plus `vitre_auto` and `car_lens`. They need the same treatment as the weapons.

## How strong a car is meant to be
Six cars at most a night, each with 50 to 60 s of fuel, and they do not come back. A bot that only drives and never shoots kills 14 to 34 infected with one or two cars, and then dies: no wave has been won that way (waves 3 and 6, both towns, built app). Numbers: `CarKind.All` (speed, health, fuel), `CarBody.Shield` (what gets through to the driver), `CarFoes.Strike` (what a body costs).

## Trying it
In play mode through the tool bridge: `DriveDev.Ride("saloon"|"van"|"patrol"|"lorry")`, `DriveDev.Lap("top"|"shoulder", seconds, id, crowd)` then `DriveDev.Report()`, `DriveDev.Hit(n)` for damage, `DriveDev.Look(...)` for a camera round the car. Results of laps are added to `Captures/laps.txt`.

In a built app: `ZB.Ed.DriveBuild.Mac()` builds one under another name, with its own saves, and `Tools/testdrive.sh "lap saint-roch top saloon 45;circle saint-roch 3;boss port-des-cendres lorry"` lets it drive by itself.

## Making a car again
`Blender -b --factory-startup -P "Assets/ZB/Editor/Garage/Blender~/make_car.py" -- make saloon 2048`, then `ZB.Ed.DriveImport.One("saloon")`. It needs `Tools/.venv` (numpy, pillow, scipy), `shapely` in `Tools/dl/py` and the ambientCG pictures in `Tools/dl/tex`.

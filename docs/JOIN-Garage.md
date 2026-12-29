# Joining the vehicles

Everything of mine is in new files. The few lines below are the only changes to files that belong to others.

## Copy
| What | In git? |
|---|---|
| `Assets/ZB/Scripts/Drive/`, `Assets/ZB/Editor/Garage/` | yes |
| `Assets/ZB/Resources/Drive/` (prefabs, measures, sound loops) | yes |
| `Assets/ZB/Resources/Ui/Icons/car.png` | yes |
| `Assets/ZB/Art/Drive/` (Mesh, Tex, M) with its `.meta` files | **no, copy by hand** |
| `Assets/ZB/Resources/Audio/Fx/car_*.wav` with their `.meta` files | **no, copy by hand** (or run `Tools/.venv/bin/python Assets/ZB/Editor/Garage/sounds.py`) |

Copy the `.meta` files too: the prefabs point at the meshes and materials by them. If a prefab ever comes up empty, run `ZB.Ed.DriveImport.All()` (menu ZB / Vehicles / Rebuild prefabs).

## Hooks: nine small edits in four files
`Game/Hero.cs`
1. `Tick`, after the `if (!Alive)` line: `if (car) { Ride(dt); return; }`
2. `Hurt`, on the `if (hurtWait > 0) return;` line: `float share = Shielded(h); if (share <= 0) return;`
3. `Hurt`: `Absorb(h.amount * (1 - ...))` becomes `Absorb(h.amount * share * (1 - ...))`
4. `Seep`, before the health line: `if (car) amount *= .15f;`

`Game/Cams.cs`

5. `public static class Cams` becomes `public static partial class Cams`
6. `Place`, after `shots[1] = Shoulder(h, real);`: `Ride(h, real);`
7. `Place`: `Feet(h, b < .5f)` becomes `Feet(h, b < .5f && !h.Riding)`

`Game/Match.cs`

8. `Tick`: `bool asked = Supplies.Busy || extracting;` becomes `bool asked = Garage.Tick(dt) || Supplies.Busy || extracting;`

`Ui/Hud.cs`

9. End of the constructor, before `Listen(true)`: `Dashboard(frame);`

### Changed besides the hooks
| File | What |
|---|---|
| `Shaders/World/Town.hlsl` | Two additions for `_ZBHero.w` above 2.5, which `Garage.LateUpdate` sets over the shoulder while riding: a wider opening round a car, and leaves between lens and car thin out. Values 0 to 2 behave as before. |
| `Scripts/Fx/FxGore.cs` (`Fx.Explode`) | Every explosion: shorter and weaker flash, darker cloud, black smoke from the first moment |
| `Shaders/Fx/FxBody.hlsl` (`Smoke` with fire) | The fire shows in the clefts of the cloud instead of as one flat bright shape |

Nothing else calls the vehicles. `Garage` starts by itself, watches `Hero.I` and `Town.I`, and lays the cars out when a night begins.

### With the grappling hook
`Hero.Riding` is true from the moment the door opens until the feet are on the ground again. The hook should not start while it is true. `Hero.Board` refuses while `move != Move.Free`, so a hero in the air cannot get in.

## What uses which button
No new `Do`. Interact gets in and out, Dodge is the handbrake, Melee is the horn, Fire and Aim shoot from the window, move steers.
- From above and on touch, `move` is the direction to go in.
- Over the shoulder with keys or a pad, `move.y` is the pedals and `move.x` the wheel.

## For the browser build
- Compiles with `ZB_WEB`; it has not been run in a browser.
- `Resources/Drive/CarPaint.shader` paints blood, scrapes and cracks at run time. It is plain vertex and fragment code, 1024 pixels in the web build and 2048 on the Mac. It uses `CommandBuffer.CopyTexture` between render textures.
- `CarMarks.cs` names the web material's pictures `_BaseMap` and `_MaskMap`. Check these two names against the web materials.
- `DriveImport` makes HDRP/Lit materials with `_d _n _k` pictures, one 2048 atlas set per vehicle, plus `vitre_auto` and `car_lens`. They need the same treatment as the weapons.

## Trying it
In play mode through the tool bridge: `DriveDev.Ride("saloon"|"van"|"patrol"|"lorry")`, `DriveDev.Lap("top"|"shoulder", seconds, id, crowd)` then `DriveDev.Report()`, `DriveDev.Hit(n)` for damage, `DriveDev.Look(...)` for a camera round the car. Results of laps are added to `Captures/laps.txt`.

## Making a car again
`Blender -b --factory-startup -P "Assets/ZB/Editor/Garage/Blender~/make_car.py" -- make saloon 2048`, then `ZB.Ed.DriveImport.One("saloon")`. It needs `Tools/.venv` (numpy, pillow, scipy), `shapely` in `Tools/dl/py` and the ambientCG pictures in `Tools/dl/tex`.

# Joining the Cast

## Take
In git:
- `Assets/ZB/Scripts/Cast/`, `Assets/ZB/Editor/Cast/`, `Assets/ZB/Shaders/Cast/` (with their .meta files)
- `Assets/ZB/Resources/Cast/motion.bytes`, `ZBCast.mat`, `Skin.asset` (+ .meta)
- `Tools/Cast/`, this file, and the last lines of `.gitignore`

Not in git because of their size; copy them with rsync from this folder, .meta files included:
- `Assets/ZB/Resources/Cast/Looks/` (the bodies), `sheets_*.asset` (their texture arrays), `detail.asset`

Nothing from `Assets/ThirdParty` is needed at run time. `Tools/out` and `Tools/dl` are only for rebuilding.

## Use
- `Make.Hero("rook" | "saint" | "torque" | "vesper")`, `Make.Foe(kind, seed)` with walker, runner, brute, spitter, armored, volatile, warden. They plug themselves in before the first scene.
- Start `CastPool.Warm()` as a coroutine during loading. Between runs call `CastPool.Clear()`.
- The game moves `transform.position` and calls `Drive` every frame in `Update`. The cast turns the body and poses it in `LateUpdate` (order 5000). Read `muzzle` positions after that, or one frame late.
- Foes are pooled. Do not `Destroy` one: call `Die`, or `CastPool.Return((ZB.Cast.Person)body)` to take it away. Put your brain on the same object with `GetComponent` first, `AddComponent` only if missing.
- `Act` returns seconds. `ContactTime(action)` exists on `FoeBody` and `HeroBody` (cast the Body): seconds from the start until the blow lands or the throw leaves the hand. Ask right after `Act`.
- `Flinch` also draws the wound at `Hit.point`; give it `limb`, `dir`, `normal`, `type`, `force`. A shot that kills needs only `Die`.
- `Sever(limb, hit)` works on living and dead foes. A foe without a leg crawls by itself (`Person.Legless`): slow it down.
- `Recoil = 0..1` also raises the weapon for 1.3 s, so firing from the hip needs no `aim`.
- Swap: `Act("swap")`, then `Hold(newRight, newLeft)` in the same frame: the change happens out of sight, half way.
- Weapons: pivot at the right grip, +Z barrel or blade, +Y up; a blade's edge faces -Y. `gripL` is where the left palm goes. `magazine` is carried by the left hand during a reload. The hold is chosen from `melee`, `oneHand`, `id` in `Holds.cs`.
- Corpses move to `Layer.Debris` and leave `Body.Zones`. `CastPool.corpseBudget` is 25.
- Launch speed of the dead is capped at 5 m/s (9 for `Dmg.Blast` and `Person.Disturb`), whatever `Hit.force` says, and corpses, severed parts and lumps never touch `Layer.Actor` or `Layer.Limb`. Nobody comes to rest without something solid (`Layer.Solid`) within 0.3 m under the hips; whoever still hangs after 5 to 6.5 s is lowered to the ground. So streets, roofs and furniture need colliders on Default, Ground or Prop. `CastDev.Falls` tests it.
- The infected have paler, colder skin and a faint cold rim that follows the exposure: `ZB_RIM` in `ZBCast.hlsl` sets how strong, `Rows` 2.w how much per body (warden 0.4, heroes 0).
- `Resources/Cast/Looks` and `sheets_*.asset` changed on 28 December (Rook's small pack, Saint without epaulettes, Warden's arm chain): copy them again together with their .meta files.
- Zones ignore each other and `Layer.Actor`; this is set in code (`CastSystem.Ready`).

## Look at it
`zsh Tools/Cast/up.sh` starts the editor, then for example
`python3 Tools/Cast/run.py CastDev.LineUp night front "walker runner brute"`,
`CastDev.Holds day shoulder rook 1 "carbine shotgun revolver"`, `CastDev.Strip day side walker 3 attack 10`,
`CastDev.Wounds day quarter postman`, `CastDev.Gait walker 12`, `CastDev.Bench 45 25`. Pictures go to `Captures/cast_*.jpg`.

## Rebuild
`Tools/Cast/build.py all`, `tex.py foe`, `make.sh` (survivors and warden), then `CastImport.Material`, `CastImport.Looks`, `CastImport.Sheets <foe|rook|saint|torque|vesper|warden>`. Motions: `motion_table.py`, `motion_bake.py`.

## Sources
MakeHuman and its community packs marked CC0; Poly Haven fabrics (CC0); Adventure Character and MonsterMutant 7 (Unity Asset Store: ship inside the game only); Kevin Iglesias clips (Asset Store); performances generated on this Mac with NVIDIA Kimodo (NVIDIA Open Model License).

## Known to be weak
- Rock-steady ground only: feet are planted on the height of the body's own position, not on kerbs or stairs under each foot.
- No finger is fitted to a real weapon yet: grips assume a 3 to 4 cm handle at the pivot. Check hands again when the real weapons arrive (`Holds.cs`, `PalmR`, `PalmL` in `HeroBody.cs`).
- The weapon being put away simply disappears behind the back or at the hip; it is not left hanging in a holster.
- Hair is made of solid shells with cut-out edges. Fine at 2 m, plain in a portrait.
- Browser build: the shader graph is HDRP. The function in `ZBCast.hlsl` can be reused from a URP graph; `_ZBBodies` is a plain float texture, so WebGL 2 can read it.

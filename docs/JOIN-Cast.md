# Joining the Cast

## Take
In git:
- `Assets/ZB/Scripts/Cast/`, `Assets/ZB/Editor/Cast/`, `Assets/ZB/Shaders/Cast/` (with their .meta files)
- `Tools/Cast/` and this file

Not in git; copy with rsync, .meta files included. All of `Assets/ZB/Resources/Cast/`, or only what changed on 29 December:
- `motion.bytes`, `sheets_foe.asset`, `sheets_dredger.asset` (new)
- `Looks/`: `dredger oilskin waders sailor stevedore hivis customs` (new), `rook saint vesper` (changed)

Nothing from `Assets/ThirdParty` is needed at run time. `Tools/out` and `Tools/dl` are only for rebuilding.

## Use
- `Make.Hero("rook" | "saint" | "torque" | "vesper")`, `Make.Foe(kind, seed)` with walker, runner, brute, spitter, armored, volatile, warden, dredger. They plug themselves in before the first scene.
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

## The Dredger (boss of Port des Cendres)
- `Make.Foe("dredger", seed)`: a `FoeBody` whose `dredger` field (`Dredger.cs`) poses the back, the bucket arm and the chain. Stands about 3.7 m, `radius` 1.1 m. Pooled; warmed instead of the Warden when the town is `port-des-cendres`.
- `Act`, all landing at 45 %: `slam` (or `attack`) 2.3 s, bucket on the ground 2 to 4 m ahead; `sweep` (or `attack2`) 2.4 s, the grapnel goes round his front from his left to his right, about 5 m; `charge` 2.0 s, crouches and sets off at 45 %; `roar` or `wave` 3.0 s, a ring of water that runs outwards for 0.75 s at 11 m/s from the blow on; `summon` 2.6 s, beats the ground at 22, 45 and 70 %; `open` 3.4 s, reels with his ribs wide open: play it after a miss or a wall.
- While he moves faster than about 2 m/s the bucket drags behind and throws sparks by itself, so for the run after `charge` just keep calling `Drive`.
- **Weak point**: the lamp behind his ribs. `Limb.Chest` is that lamp alone; the rest of the trunk answers `Limb.Belly`, the bucket and the steel arm `Limb.ForearmR`. `dredger.lamp` is its Transform. It cannot be severed (`Sever` returns false).
- **Second phase**: by itself when `Run.boss` is this body and `Run.bossPhase` is 2 (red lamp, cracks of light, raised buckets, more water), or set `dredger.Rage` 0..1. The lamp goes out when he dies.
- Water and sparks use `FxDust.Emit`, `Fx.Sparks` and `Fx.Surface`; damage, dust, sound and camera shake are the game's.

## Whose streets
`CastPool.theme` ("" = `Run.town`) chooses who walks. `port-des-cendres` has six people of its own, `oilskin waders sailor stevedore hivis customs`, mixed with some of the town's. Set it before `CastPool.Warm()`. More towns go into `CastPool.Local`.

`les-serres` has eight: `gardener watchman botanist visitor groundsman` walk, `courier` runs, and two of the usual kinds wear a new body there:
- **`mildew`, the spitter**: a gardener whom the plants have taken, with her face and hair whole. Her throat and upper chest are one taut sac of sap, dimly lit; nettle stems come out along collarbones and forearms. On `spit` she comes up and leans back while the sac fills and brightens, then snaps forward and it is empty for about three seconds. This wind-up is added before the recorded motion, so ask `ContactTime("spit")` and do not copy the town spitter's number. She leaves small wet puddles as she walks (`SapDrop`, looks only).
- **`puffball`, the volatile**: grey fungus balls on back and shoulders, split and faintly glowing, in a thin haze of spores that shows him from above; let him walk slowly. During `burst` they swell by about half and shake. When he bursts, let spores out where you now make the blast; the pale dust is the game's.
Skeleton, motions, kinds and numbers are the same as everywhere: `Make.Foe("spitter", seed)` gives the mildew by itself in this town. The tells are in `Cast/Garden.cs`.
The boss of Les Serres has a page of its own, `docs/JOIN-Bloom.md`. By hand for this town: `Looks/` `gardener watchman botanist visitor courier groundsman mildew puffball sap` and `sheets_garden.asset`, with .meta files. `sheets_foe.asset` is again the 94 pictures it was before Les Serres.

## A district's own pictures
Most of what the garden's people wear is in the shared sheet already. The six pictures only they need (straw, moss, leaves, fungus, iron, flesh) are in `sheets_garden.asset`. `CastPool.Warm()` stacks them behind the shared 94 when the town is `les-serres`, and takes them away, with the other towns' bosses and people, when the next town is warmed. Call `Warm` on every change of town. For another district: a name in `Wardrobe.Of`, `c.meta['district']` in `looks.py`, then `build.py`, `tex.py <district>`, `CastImport.Sheets <district>`.
**Browser**: it cannot copy pictures between stacks. Give `Wardrobe.Both` a function that gets `"garden"` and returns a `CastSheets` with the pictures of `sheets_foe` followed by those of `sheets_garden`, unpacked at the same size (treat `sheets_garden` like `sheets_foe` in `CastShrink`). Without it the garden's people get wrong pictures there. Not tried in a browser.

## Changed on 29 December
- Coats of rook, saint and vesper: cloth laid out at its real size, fine ripples ironed out, turned hems, skirts that bend between the legs.
- **Blows land when they look like it.** The contact times of many recorded strikes were wrong (the brute's and Warden's `attack2` said .30 s and lands at 1.15 s; the hammer never swung). They were read again by eye, `ContactTime` follows, and hero blows always land at 34 % (29 % with two blades). A new `motion.bytes` goes with this.
- Burning and shocked bodies glow in patches and follow the exposure.
- `CastSystem.Max` 160 bodies.

## Look at it
`zsh Tools/Cast/up.sh` starts the editor, then for example
`python3 Tools/Cast/run.py CastDev.LineUp night front "walker runner brute"`,
`CastDev.Holds day shoulder rook 1 "carbine shotgun revolver"`, `CastDev.Strip day side walker 3 attack 10`,
`CastDev.Wounds day quarter postman`, `CastDev.Gait walker 12`, `CastDev.Bench 45 25`. Pictures go to `Captures/cast_*.jpg`.

## Rebuild
`Tools/Cast/build.py all`, `tex.py foe`, `make.sh` (survivors and warden), then `CastImport.Material`, `CastImport.Looks`, `CastImport.Sheets <foe|rook|saint|torque|vesper|warden|dredger>`. Python lives in `Tools/out/venv` (numpy scipy pillow trimesh embreex rtree); `mh_fetch.sh` brings the MakeHuman packs back. Motions: `motion_table.py`, `motion_bake.py`.

## Sources
MakeHuman and its community packs marked CC0; Poly Haven fabrics (CC0); Adventure Character and MonsterMutant 7 (Unity Asset Store: ship inside the game only); Kevin Iglesias clips (Asset Store); performances generated on this Mac with NVIDIA Kimodo (NVIDIA Open Model License).

## Known to be weak
- Rock-steady ground only: feet are planted on the height of the body's own position, not on kerbs or stairs under each foot.
- No finger is fitted to a real weapon yet: grips assume a 3 to 4 cm handle at the pivot. Check hands again when the real weapons arrive (`Holds.cs`, `PalmR`, `PalmL` in `HeroBody.cs`).
- The weapon being put away simply disappears behind the back or at the hip; it is not left hanging in a holster.
- Hair is made of solid shells with cut-out edges. Fine at 2 m, plain in a portrait.
- Browser build: the shader graph is HDRP. The function in `ZBCast.hlsl` can be reused from a URP graph; `_ZBBodies` is a plain float texture, so WebGL 2 can read it.

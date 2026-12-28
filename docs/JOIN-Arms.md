# Joining Arms and Fx

## Take these folders (all of them, with their .meta files)
| Folder | In git? | What |
|---|---|---|
| `Assets/ZB/Scripts/Arms`, `Assets/ZB/Scripts/Fx` | yes | run-time code |
| `Assets/ZB/Shaders/Fx` | yes | `FxHd.shader`, `FxBody.hlsl` |
| `Assets/ZB/Editor/Arms` | yes | importers, `Mailbox.cs` (test driver), `Blender~` (the scripts that make everything) |
| `Assets/ZB/Resources/Arms`, `Assets/ZB/Resources/Fx` | yes | 17 weapon prefabs; effect, decal and debris materials |
| `Assets/ZB/Art/Arms` (`Mesh`, `Tex`, `M`), `Assets/ZB/Art/Fx` (`Sheets`, `Tex`) | **no, git-ignored: copy by hand** | models, 2K textures, weapon materials, flipbooks, decal sheets |

Copy the art together with its `.meta` files, or the prefabs lose their links. If links are lost anyway: menu ZB > Arms > Rebuild weapon prefabs, then Rebuild effect materials.
Nothing else was touched. Nothing here uses `Assets/ThirdParty`. `Mailbox.cs` and `*Dev.cs` are only for testing and can be left out of a release.

## It plugs itself in
`Armoury` sets `Make.Weapon`; `Fx` subscribes to `Ev` before the first scene loads and lives on one object that survives scene changes. `Fx.Clear()` wipes everything for a new run.

## Weapons: `Make.Weapon(id, tier)`
Ids: carbine shotgun smg revolver marksman flame launcher arc / katana dual axe spear hammer / frag wildfire whiteout blackout (thrown things have one look; the tier is ignored).
- Guns: +Z barrel, +Y up, zero at the right hand on the pistol grip. `gripL` is the left palm on the weapon.
- Blades and hafts: the handle lies **along Z**, business end at +Z, cutting edge toward **-Y**. So the fist closes round Z, not round Y as on a gun. `gripL` is behind the right hand (negative Z).
- Thrown: upright, zero where the hand closes.
- `Fire()` on every shot (bolt, pump, cylinder, spent case, barrel smoke). `Reload(t)` every frame with 0..1, then a negative number. `Heat(t)` whenever it changes. The empty magazine really falls (a Rigidbody on `Layer.Debris`, gone after 14 s).
- `Gun.Torch` (`WeaponLight`): `.On` per gun, `WeaponLight.Wanted` for all, `WeaponLight.Power` for strength. One spot light with a shadow and a cookie each: keep it on the hero's gun only.
- `muzzle`, `eject`, `gripL`, `sight`, `magazine`, `tipA`, `tipB` are set where they make sense.

## Events that drive the effects
| Event | Must be raised | Note |
|---|---|---|
| `Shot(id, muzzle, dir)` | once per trigger pull | flame: once per 0.065 s, draws the whole jet |
| `Tracer(from, to, dir)` | after `Shot`, same frame | for `arc` it draws the lightning, so also once per jump between bodies |
| `Impact` | per bullet or blow on the world | `Dmg.Blade` leaves a cut, `Dmg.Blunt` cracks |
| `FoeHit`, `FoeDied` | per hit, once per death | the pool appears 1.25 s after death under `Body.chest` |
| `Blast(centre, radius, type)` | Blast, Fire, Frost, Shock; Blunt = ground slam | Fire also needs `Ev.Fire` for ground that keeps burning |
| `Swing(id, pos, weight)` | at the start of the cut | shows the blade's path for about half a second |
| `Step`, `HeroHurt`, `Focus`, `Broke` | as in Contracts | `Step` makes bloody footprints after a pool |

Extra calls: `Fx.Gore` 0..1, `Fx.Burn(body, seconds)`, `Fx.Gush(neck, seconds)` for cut limbs, `Fx.Trace(thrown, id)` for things in the air ("shell" for the launcher's round), `Fx.Pool`, `Fx.Smear`, `Fx.Slam`, `FxDust.Amount` to thin particles when frames are heavy, `FxBits.Clink` (sound of brass and chips landing).
Brightness follows the exposure of the active volume by itself (`FxLight.Gain`); effect strengths are in screen brightness. `FxLight.Ambient` is the sky light on smoke; World may set it.
Blood and marks are HDRP decals on the default decal layer: actors that should not be painted by ground pools need that layer switched off in their renderer's rendering layers.

## Known to be weak
- Not yet tried with the real hero, foes or town: grip poses, decals on the World's materials and brightness under its exposure need a look together.
- Frame cost has only been watched on a busy Mac; see the report.
- Thrown bottle: the glass is a plain transparent, no refraction. Reload moves parts along simple paths; the hand has to follow `magazine`.
- The browser version of the effect shader is not written; `FxHd.shader` holds the few pipeline calls to replace, decals have no browser path yet.

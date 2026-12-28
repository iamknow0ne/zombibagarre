# Joining Face: interface and sound

Both start by themselves (`RuntimeInitializeOnLoadMethod`, before the scene loads) and stay for the whole session. Nothing to place in a scene, no prefab, no change to `Contracts.cs`. They only read `Run`, `Town.I`, `Ev`, and only call `Cmd`, `Run.Pick`, `Ev.Ui` and the hooks below.

## 1. Files to take
Branch `face` in this copy (one clean commit series on the project's first commit). Copy whole folders **from disk, with their .meta files**, since part of them is not in git:

    F=/Users/hostin/vibecoding/ZombieBagarre-work/Face/Assets/ZB
    for d in Scripts/Ui Scripts/Audio Editor/Ui Editor/Audio Resources/Ui Resources/Audio; do
      rsync -a "$F/$d" "$F/$d.meta" <your project>/Assets/ZB/$(dirname $d)/
    done

| Folder | In git | Size |
|---|---|---|
| `Scripts/Ui`, `Scripts/Audio` | yes | small |
| `Editor/Ui`, `Editor/Audio` (generators in `Tools~`, credits, font licences) | yes | small |
| `Resources/Ui`: `style.uss`, `strings.txt`, `theme.tss`, `Panel.asset`, `Icons`, `Guns`, `Fonts/*.ttf` | yes | 2 MB |
| `Resources/Ui/Art` (paper, coupons, logo, portraits) | **no** | 35 MB |
| `Resources/Ui/Photos` (infected) | **no** | 6 MB |
| `Resources/Ui/Fonts/*.asset` (font atlases) | **no** | 65 MB |
| `Resources/Audio/Fx`, `Bed`, `Music` | **no** | 37 MB |

Not needed: `Tools/dl` (downloaded recordings, scratch), `Captures`.

Making the untracked files again: `Editor/Ui/Tools~/icons.py`, `art.py`, `plaque.py` (Blender), then in Unity the menu *Zombie Bagarre > Interface assets* (atlases, panel, import settings). Sound: `Editor/Audio/Tools~/get.py go`, then `sounds.py`, `voices.py`, `beds.py`, `score.py`. The recordings are read partly from Gloamreach's `Tools/dl/snd`.

## 2. Interface hooks: `ZB.Ui.UiData` (file `Scripts/Ui/UiData.cs`)
Every hook is a public static delegate with sample data behind it. **Until you replace one, the page shows made-up values.** Set them in your own `BeforeSceneLoad` method.

| Hook | Expects |
|---|---|
| `Heroes` | list of `HeroInfo`: id `rook saint torque vesper`, `locked`, `level`, `she` (French agreement) |
| `Guns` | list of `GunInfo`, the 13 ids `carbine shotgun smg revolver marksman flame launcher arc katana dual axe spear hammer`; damage per shot (all pellets), blows a second, metres, seconds; tier 0..3; `mastery` with `tierFrom`/`tierTo` |
| `Skills`, `Learn(id)` | the 20 skills with branch `survival hunter elemental arsenal`, parent, level, cost, learned; `Learn` spends and answers true if accepted |
| `Attributes`, `Raise(id)`, `Points` | `vigor might agility focus fortune`, 0..20 |
| `Lore` | dossier entries; set `unseen` until met |
| `Settings`, `ResetSettings` | list of `Setting` (group `play view sound controls touch access`, id, kind, range, get, set; keys use `keyName` and `listen`). Return the **same list object** each time; it is read every frame by id. Ids the interface itself obeys: `language numbers hitmark markers motion contrast uiscale sticksize buttonsize touchalpha`. A new id needs a line `opt.<id>` in `strings.txt` |
| `Difficulties`, `SetDifficulty` | ids `story standard hard nightmare` |
| `LastHero`, `LastGun`, `Best` | what to preselect; best wave and kills |
| `Rerolls`, `Reroll` | how many are left; refill `Run.offer`, the page redraws itself |
| `ExitGame` | default `Application.Quit` |
| `Spread` | half angle of the shots in radians, every frame: size of the crosshair |
| `AimPoint` | world point aimed at with pad or touch in the top view, null for the mouse |
| `StreakLeft`, `BossPhases` | 0..1 until the combo is lost; number of notches on the bar |
| `LockCursor` | false while something else owns the mouse |
| `KeyName(action, device)` | text on a key, or `@icon`. Default: physical keys as printed on this keyboard, Xbox or PlayStation names |
| `UiData.Touch` | **read** it when `Run.device == "touch"`: `move`, `aim`, `fire`, `aiming`, `pressed` (this frame only) |

What the interface expects in the contract's own fields:
- `Run.phase` picks the page: `boot loading menu play pause cards dead won`. Esc or the pad's menu button calls `Cmd.Pause` while playing: do not toggle on the same key yourself, only pause.
- `Run.device` is set by menus when the device changes; the game sets it while playing.
- `Card`: `rarity` is `common rare epic legendary`, `icon` a file name of `Resources/Ui/Icons`. `text` in the English wording of the old `Upgrades.js`: the French sentence takes its numbers from it. Any other text shows as given.
- `Ev.Note`, `Run.hint`, names: a key of `strings.txt`, `"English||Français"`, or plain text. `Run.hint` may start with the action whose key is shown: `"{use} prompt.crate"`.
- `Run.bossName`: `warden dredger bloom cinder`, or any text. `Run.throwable`: `frag molotov frost shock`. `Run.effects` and `Ev.Pickup` ids: `health overdrive shield freeze ammo grenade double nova`.
- `Ev.FoeHit` with `weapon != ""` draws the hit mark and the number at `point`; `Ev.HeroHurt` needs `dir`, the way the blow travels.

Photographs: when cast and arms are in, call `ZB.Ui.UiDev.RenderPortraits()` in play mode, then the menu *Interface pictures*. It writes `Resources/Ui/Photos`; the dossier takes `foe_*`, `hero_*`, `boss_*` from there before the paintings. The mission order and the arsenal keep the paintings and stencils until you decide otherwise.
A still of the running game with its HUD from a windowless editor: `ZB.Ui.UiDev.Frame("Captures/x.jpg")` (`Eye` alone does not see the interface).

## 3. Sound
`Scripts/Audio/Music.cs` creates the object `sound` with `Mixer` (44 shared voices, groups, ears, limiter), `Sfx` (all of `Ev`), `Beds` and `Music`. The mixer makes its own `AudioListener` and turns off the camera's: do not add another.
Music follows `Run.phase`, `lull`, `wave`, `foeSpots`, `health`, `boss`, `bossPhase`: waltz in the menu, two quiet stems in the lull and cards, four stems that join as a fight thickens, two for the Warden, one for each ending.

Raise these for sound to be complete:
- `Ev.Shot` once per shot (the flamethrower: every tick). Reload sounds come from `Slot.reload` going 0 to 1, not from events; `Ev.Weapon` for `empty draw holster`.
- `Ev.Swing` at the start of a melee blow, `Ev.Impact` with `Dmg.Blade` or `Dmg.Blunt` when it lands.
- `Ev.Voice(body, mood)`: as often as you like, sound limits it (ten throats, three idle). `Body.id` chooses the voice: `walker runner brute spitter armored volatile warden`; `Body.seed` its pitch.
- `Ev.Step` for hero and foes. The dodge is heard when `Run.dodge` drops by more than .3; the Warden's steps from the movement of `Run.boss`.

Hooks in `ZB.Audio.AudioData` (file `Scripts/Audio/Mixer.cs`):

| Hook | Expects | Until then |
|---|---|---|
| `Level(id)` | 0..1 for `master effects voices ambience music`; .8 is as mixed | read from `UiData.Settings` |
| `Rain` | 0 dry .. 1 downpour | .45 |
| `Lamps`, `Fires`, `Spouts` | world positions of buzzing lamps, things that burn all night, running gutters | none: these beds stay silent |
| `Tinnitus` | on or off | the setting |

## 4. Browser build
HDRP calls are only in `UiDev` (portrait studio), inside `#if !ZB_WEB`. **Not tried in a browser.** To check there first: `OnAudioFilterRead` (limiter, deafness after a blast) and `AudioLowPassFilter` (walls, distance), which I expect to do nothing in WebGL, and the size of the font atlases.

## 5. Credits
- Recordings: 426, CC0, listed by author in `Editor/Audio/CREDITS.md`.
- Fonts: League Gothic, Big Shoulders Stencil, B612, B612 Mono, Courier Prime, all SIL OFL 1.1, licences in `Editor/Ui/Licences~`. The licence must travel with the game: put these texts in the credits or beside the build.
- Portraits and the painted town: the old game's own art (`Ref/old`). Photographs of the infected: rendered from the store model in `ThirdParty/Zombie` and `MonsterMutant 7`, meant to be replaced by `RenderPortraits`.

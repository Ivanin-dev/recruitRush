# Recruit Rush: art direction, readability and combat feel

Revised against the code. Every number is tagged:

- `[code]` - the value in the project right now (file named).
- `[preset]` - a starting value for a test on the device (Galaxy A55). Not a rule. Change one parameter at a time and record a screenshot and FPS.
- `[new]` - does not exist in the code yet. The name is a proposal to create, not a reference.

Where a file or class is named without a tag, it exists in the project.

---

## 0. Status of the earlier audit

| # | Item | Status in the code |
|---|---|---|
| 1 | Value hierarchy: sand is the brightest surface | **Open.** Ground `M_World_Sand` = (0.90, 0.82, 0.66) `[code]`, brighter than the road `M_World_Asphalt` = (0.66, 0.67, 0.68) `[code]`. See §4. |
| 2 | Haze over the track | **Partly fixed.** Fog is already 95-175 m `[code]`, not 45-120. Still wrong: fog end (175) is beyond the camera far clip (160) `[code]`; fog colour is cool (0.86, 0.92, 0.98) while the ground is warm; background is a blue `Sky` (0.62, 0.83, 1.0) `[code]`, so fog and background disagree. See §2-3. |
| 3 | Flat lighting | **Open.** Sun 1.55, Trilight ambient, shadows 50 m `[code]`. Needs a device check. See §3. |
| 4 | Three lane colours fight | **Fixed.** Lanes use one `M_World_LaneSlab` value (0.76, 0.76, 0.75) `[code]`; meaning is carried by objects. |
| 5 | Squad and enemies look the same | **Open.** Player and enemy use different prefabs: `TT_ww1_demo_british_A` and `TT_ww1_demo_german_A`, heavy `german_B` `[code, unit prefabs]`. Whether they share a material or atlas is **to verify in the prefabs**. Each unit is a prefab in `Prefabs/Units/` (`SoldierUnit`, `CommanderUnit`) or `Prefabs/Enemies/` (`Enemy*`) with the model nested in it. |
| 6 | Units float, no contact shadows | **Open.** Shadow distance 50, map 1024, one cascade, soft shadows off `[code, Mobile_RPAsset.asset]`. No blob shadows yet. |
| 7 | Random scatter along the road | **Fixed.** `WorldBuilder.Decorate` lays out a field camp: fixed building positions, small props mixed between them `[code]`. See §5. |
| 8 | Gates and crates are boxes with text | **Partly fixed.** The right lane is a prisoner cage and strapped upgrade loads (§6). Gate icons and HP bars are `[new]`. |
| 9 | Weak impact | **Partly fixed.** Bloom works (threshold 1.0, intensity 0.85) `[code, VP_Game.asset]`. Muzzle flashes capped at 12 per frame `[code, PlayerSquad.cs]`. Enemy hit flash exists (0.06 s) `[code, Enemy.cs]`. Still missing: knockback, shockwaves, a pooled debris set. |

---

## 1. Source of truth

Each topic has one owner. Do not set the same value in a second place.

| Topic | Owner | Notes |
|---|---|---|
| Sky/background colour, fog, sun, ambient | `Scenes/Game.unity` (Lighting window, `Sun`, Main Camera) | `Core/SceneLook.cs` only supplies the defaults when `ProjectSetup` creates a new scene. |
| Grading and bloom | `Data/VP_Game.asset` | `SceneLook.Grade` fills a new profile only; an existing one is never overwritten. |
| Camera pose, zoom, shake | `Gameplay/CameraFollow.cs` | The camera pose from `ProjectSetup` (height 12.5, pitch 50) is replaced by `CameraFollow.Snap()`. |
| Shadows, render scale, MSAA | `Settings/Mobile_RPAsset.asset` | |
| Ground, road, lanes, walls, props, colours | `Prefabs/World.prefab`, `Prefabs/Decor/`, `Materials/World/` | `Gameplay/WorldBuilder.cs` keeps the road width used by gameplay and lays out the roadside camp. |
| Unit looks | `Prefabs/Units/` (`SoldierUnit`, `CommanderUnit`), `Prefabs/Enemies/Enemy*`, `Prefabs/Bosses/Boss*` | Model, size, gear and markers are set in the prefab. |
| Interface | `Prefabs/UI/`, `Resources/UiTheme.asset` | See UI-HUD.md. |

---

## 2. Camera and horizon: one geometry

The camera sits at squad + `(0, 27.5, -14.8) × zoom`, where `zoom = 1 + Radius × 0.02`, and looks 17 m ahead of the squad `[code, CameraFollow.cs]`. Vertical FOV is 55 `[code, Main Camera in Game.unity]`.

Derived at zoom 1 (check these on the device):

- Pitch is about **41° down**.
- The top screen ray is about **13° below the horizon**, so the horizon is never in frame. Do not steepen the pitch to hide it. It is not needed, and it would shrink the visible track.
- Visible ground runs from about **11 m** to about **115 m** from the camera: roughly 4 m behind the squad to about 100 m ahead.
- The road runs from world z = -40 to 140, the ground from -70 to 170 and the corridor walls end at 140 `[code, World.prefab]`.

So the road end and the ground edge, which used to show at the top of the screen, are now beyond the visible range `[verify on the device]`. The earlier idea of a backdrop at 70-80 m stays removed: at that distance it would sit in the middle of the playfield, behind the enemies.

Keep in mind:

- Fog and background cover what is left (§3).
- These numbers assume the squad stays near z = 0 while objects travel toward it. **Confirm squad z in the scene** before tuning.

---

## 3. Light, fog and background

One rule: **fog colour = background colour**, always, from one constant. The far ground then fades into exactly the background, so no seam and no horizon line.

| Parameter | Where in `Game.unity` | Now `[code]` | Preset to test `[preset]` |
|---|---|---|---|
| Fog start / end | Lighting → Environment → Fog | 95 / 175 m | **95 / 160 m** (end must not exceed far clip 160) |
| Fog colour | Lighting → Environment → Fog | (0.86, 0.92, 0.98), cool | warm light `#D9C9A6` |
| Background | Main Camera → Background | (0.62, 0.83, 1.0), blue | **same value as fog colour** |
| Sun intensity | `Sun` light | 1.55 | 1.4-1.8 |
| Sun colour / rotation | `Sun` light | (1, 0.95, 0.85); (55, -30, 0) | keep |
| Sun shadow strength | `Sun` light | 0.85 | keep |
| Ambient sky / equator / ground | Lighting → Environment | (0.74, 0.82, 0.96) / (0.70, 0.68, 0.63) / (0.42, 0.38, 0.32) | warmer, lower sky: `#8EA3C2` / `#857E72` / `#463D33`. Target: shade side 45-55% of lit side. |

Why the fog numbers: the top of the screen is about 115 m from the camera, so fog ending at 160 m (the far clip) still leaves the top about 30% tinted. Enemies spawned at 62 m in front of the squad are about 75 m from the camera, so start the fog at **≥ 80 m** to keep the fight zone clean.

### Post-processing (`Data/VP_Game.asset`)

- Tonemapping Neutral `[code]`.
- Bloom: threshold 1.0, intensity 0.85, scatter 0.6 `[code]`. Presets: intensity 0.5-0.85. Only HDR emissives should glow (tracers, muzzle flashes, gate rims), not white surfaces.
- Vignette: intensity 0.14 `[code]`, but colour is navy (0.08, 0.10, 0.28). On a warm palette this reads as a cold frame. **Preset:** warm dark, e.g. `#2A2118`.
- Colour adjustments: post-exposure 0.12, saturation 22, contrast 12 `[code]`. Test lower saturation if the sand is too loud.
- Render scale 0.8, MSAA off, FXAA on the camera `[code, Mobile_RPAsset, ProjectSetup]`.

### Shadows (`Mobile_RPAsset.asset`)

- Current: shadow distance 50, map 1024, 1 cascade, soft off, depth bias 1, normal bias 1 `[code]`.
- Shadow distance is measured from the camera. At 40-50 m it covers the fight zone, roughly the squad area plus the first gates. Objects further up the screen get blob shadows (§7). **Preset:** 40-50 m.
- Map 2048 `[preset]` only if the A55 frame time allows it. Test 1024 first.
- Normal bias 0.6 `[preset]` so small soldiers keep their shadows.

---

## 4. Palette and value layers

### Value layers (unchanged rule)

| Layer | Value (V) | Saturation (S) | Notes |
|---|---|---|---|
| Background (ground beyond the track, props, berm) | 45-60% | ≤ 30% | Must be **darker** than the track. |
| Track (road, lanes, curbs) | 60-75% | ≤ 10% | Current light concrete `[code]`. |
| Gameplay (squad, enemies, gates, crates) | 70-100% | 70-100% on accents | Brightest and most saturated. |
| FX/UI (tracers, flashes, numbers) | HDR > 1 | as needed | Glow via bloom. |

### Colours

| Role | Code now `[code]` | Preset `[preset]` |
|---|---|---|
| Ground near | `M_World_Sand` (0.90, 0.82, 0.66), V ≈ 90%: **brighter than the road, which breaks the rule** | `#8F7752` (V ≈ 57%); far field a step darker, e.g. `#7A6747` |
| Road centre | `M_World_Asphalt` (0.66, 0.67, 0.68), light concrete | keep. Dark asphalt `#3B4048` is a test option if the squad does not read. |
| Lane slabs | `M_World_LaneSlab` (0.76, 0.76, 0.75) | keep |
| Props | prop materials in `Materials/World/` | keep; background palette, S ≤ 30%. No red or blue props. |
| Squad uniform | model texture in `SoldierUnit` | olive, keep |
| Squad helmet | model atlas in `SoldierUnit` | team blue `#2D8CFF` on helmets and shoulders, via a player atlas (§6) `[new]` |
| Commander | no marker (removed at the user's request, do not bring it back); reads by size and, in a skin, by head and back gear | scale ×1.3 `[preset]` |
| Enemy uniform | model texture in `Enemy*` prefabs | accent red armband/helmet on a neutral uniform |
| Gates, crates, rewards | see UI-HUD.md (`UiTheme`) | |

Avoid acid neon: emissives only on small elements, at HDR ×1.5-3, not ×5 and up.

---

## 5. Track and surroundings

### Track

Already in `World.prefab` `[code]`: road, lane slabs, white dashes every 3 m at the walls, concrete `Barrier` blocks along the walls, `WallEnd` posts. Keep these.

Still to add `[new]`:

- Yellow-black hazard stripe across the lane at the corridor entry.
- Floor decals at the lane entrance (blue chevron with a soldier icon on the left, gold with a crate on the right). Add them to `World.prefab`; do not add a new system for this.

### Surroundings: field camp

`WorldBuilder.Decorate(level)` `[code]`. The combat camera on a tall phone sees only |x| < 12 at z = 25 and < 20 at z = 68, so everything hugs the barriers.

- Buildings: `DecorCampTower` and `DecorCampBarracks`, six per side at fixed positions along the whole road (`WorldBuilder.Camp`), each moved up to 1.5 m. A building on one side faces a gap with props on the other, so the two stay mixed at every distance. Even levels swap the sides.
- Between them: crates, tyres, rocks, a brick and a log, dealt from a shuffled deck so they never pile up by kind. Weights and sizes are set on `World.prefab` (`Props`). A few rocks farther out (`Far Rocks`).
- The nearest edge of any object stays at |x| ≥ 11.15 `[code]`; the barriers reach 11.13.
- No mountains: tried and rejected.
- The old `DecorCrates`, `DecorSandbags`, `DecorBarrels`, `DecorTent`, `DecorHedgehog` and `DecorTower` prefabs were removed.
- **Not in the repository:** the small props use meshes from two free Asset Store packs, "LowPoly Environment Pack" (k0rveen) and "Lowpoly Wasteland Props" (Evgenia), and muted crate, tyre and brick textures in `Assets/Lowpoly_Wasteland_Props/RecruitRush/`. Without those folders the camp buildings show and the small props are invisible.

Nothing red or blue in the surroundings: those colours belong to gameplay.

- **Airfield (shop map):** its own decor and ground materials in place of the camp's, dry grass `#77714F` (approved by the user); fog, sky and light stay as they are. Its meshes and textures are the project's own and are in the repository.

---

## 6. Silhouettes and readability

### Squad

- **Team colour** on helmets and shoulders via a player atlas `[new]`. First check whether the player and enemy prefabs share a material. If they do, split them so the player's material can change without touching enemies.
- **Ground disc** under the squad, sized from `PlayerSquad.Radius` (which `CameraFollow` already reads) `[new decal]`. `Formation.Radius(n, spacing)` in `Core/Rules.cs` is the formula used by the layout.
- **Rim light** for player units needs a custom shader `[new, Stage 4]`.
- **Commander**: bigger than a soldier. The yellow marker was removed at the user's request; do not bring it back.

### Squad skins (shop, "Parade regiment")

| Skin | Soldier | Commander |
|---|---|---|
| Recruit (base) | the prefab's own olive uniform | the same |
| Guardsman | low rounded black cap, plum `#6B2D6E`, cream cross belts on the back | white plume and pennant |
| Hussar | shako with a plume, teal `#0F7F7A`, short pelisse | fur cap, long cloak |
| Winged Hussar | rounded steel helmet, deep wine `#4E2433`, two feather wings with dark tips | larger wings and a banner |

- The battle camera looks from behind and above: head gear, shoulders and back carry the difference. Tall head gear hides the uniform, keep it low.
- A skin switches shared meshes and one shared material (`SoldierView.Wear`); at most one added mesh on a soldier's back (about 150 triangles), up to 600 on the commander. No emission; only small dull brass, because gold means reward.
- Only `SoldierUnit` and `CommanderUnit` are dressed (recruits on the road and in cages too). Enemies and `trooperUnit` never are; the build check enforces it.

### Gates

- `ShootableGate` (panel, posts, number) and `MultiplierGate` (gold ×2) exist `[code]`.
- Gate arches are meshes in the gate prefabs (`ArchView`; `ArchKit.cs` rebuilds them for another width). Check them before building a new silhouette.
- Proposed additions `[new]`: chevron beam, fill bar, rim glow at HDR ×1.5-1.8, flip and shatter states. Keep the panels opaque.
- Multiplier gates must differ by shape, not only by digit.

### Crates and destructibles

- Right lane (`UpgradeCrate`) `[code]`: soldiers are prisoners in an iron cage cart with an open top; an upgrade is the thing itself strapped to a pallet (rotary gun, giant cartridges, generator with a bolt). Three damage stages, below 2/3 and 1/3 of the HP. A front sign with a blue or green rim that flares on hits, and a floating plate: reward and HP are both large. Blue and green stay accents; no boxes with text. Meshes and the prefabs' look are built by `Scripts/Editor/Lane/` (menu `Recruit Rush/Lane/Build Right Lane Objects`); approved by the user. A thin HP bar is `[new]`.
- `ExplosiveBarrel`: bright red body with a glowing cap. Read-out at a distance `[new colour pass]`.
- `Barricade`: 3 damage stages at 66% and 33% of HP `[new]`. Its `hp` field exists `[code]`.

### Enemies

`EnemyKind` already has `Grunt, Runner, Heavy, Rifleman, Kamikaze, Shield, Grenadier` `[code, Enemy.cs]`. Bosses are `BossTank`, `BossHelicopter`, `BossJuggernaut`. Also `Turret`, `Apc`, `Drone`.

| Kind | Exists | Readability proposal |
|---|---|---|
| Runner | `EnemyKind.Runner` | short dust trail `[new]` |
| Rifleman | `EnemyKind.Rifleman`; a laser line exists in `Enemy` `[code]` | telegraph: ▲ marker over the head, laser for 0.4 s before firing `[preset]` |
| Heavy | `EnemyKind.Heavy`; armour: damage - armour, min 35% `[code]` | scale ×1.4 `[preset]`; use the existing `HitSpark` colour for armour sparks |
| Shield | `EnemyKind.Shield`, `shieldHp`, `HitShield`/`BreakShield`, shield bar `[code]` | grey ping sparks on shield hits `[new]` |
| Turret | `Turret` class | barrel light `[new]` |
| Boss | `BossTank`, `BossHelicopter`, `BossJuggernaut` | warning circle before strikes. `ArtilleryStrike` already telegraphs `[code]`. |

---

## 7. Combat impact (juice)

Rule: many small, short, bright accents. Heavy effects (hitstop, screen flash) only on important events.

### Shooting

- **Tracers**: `Tracers` is pooled `[code, Effects.cs]`, drawn as a 0.07 × 0.8 box. A billboard with a glow core is `[new]`.
- **Muzzle flash**: `Fx.Muzzle` emits one particle from the `flash` system `[code, Fx.cs]`. A 4-ray star billboard `[new]`. Keep the 12-per-frame cap `[code]`.
- **Recoil**: a 0.04 m z-kick on the gun, procedural `[preset]`.

### Hits

- **Flash**: `Enemy.TakeHit` sets a flash for 0.06 s `[code]`. Keep it.
- **Knockback**: 0.08-0.12 m backward and a 0.08 s squash `[new, preset]`.
- **Sparks**: `Fx.Sparks(pos, color, count)`; defaults 5, upgrades 20, crate hit 2 at 30% chance `[code]`.

### Destruction

- **Debris**: `ExplosionFX.Spawn` creates a new `Art.Box` for each piece and does not pool `[code]`. A pooled set `[new]`.
- **Ground decals**: `GroundSplat` (`Gameplay/Juice.cs`) is already spawned on enemy death `[code, Enemy.cs]`. Reuse it for scorch marks before creating a new decal.
- **Shockwave ring**: `[new]`, a flat ring decal scaled 0 → 3 m with fade over 0.3 s `[preset]`.
- **Hitstop**: none exists `[code]`. See §8 for the rules; there is a conflict with `GameManager.SlowMotion` (below).

### Camera

- `CameraFollow.Shake(amount)` keeps the larger of the current and new value and decays by 1.5 per second `[code]`. It uses `Random.insideUnitSphere` every frame, so it jitters. Replace with low-frequency noise `[new]`.
- Regular shots do not shake the camera `[code]`. Keep it that way.
- The boss-death slow-mo `GameManager.SlowMotion` sets `Time.timeScale = 0.25` for 0.9 s of real time, then forces `1` `[code]`. Any hitstop must not run during it. Only one object may own `Time.timeScale`.

---

## 8. Crowd budgets and limits

The `[code]` rows are the current values. The `[preset]` rows are proposed limits to test on the A55. Their purpose is to stop the crowd turning into mush and to stop frame drops.

| Budget | Value | Source |
|---|---|---|
| Visible soldiers | 200 | `[code]` `PlayerSquad.maxVisible`. Soldiers beyond it still deal damage. |
| Shots per frame | 40 | `[code]` `PlayerSquad.Shoot` |
| Muzzle flashes per frame | 12 | `[code]` |
| Sparks per event | 5 / 20 (upgrade) / 2 (crate hit) | `[code]` |
| Particles per system | 2500 | `[code]` `Fx.prefab` (Max Particles). There are four systems (sparks, flash, fire, smoke). |
| Active tracers | no cap today | `[preset]` 120. Beyond it skip the visual only, keep the damage. |
| Damage numbers | one per target per 0.3 s; 18 active, +8 buffer | `[code]` `UiTheme.damageInterval`, `damageMaxActive`, `WorldText.Spawn` |
| Callouts on screen | no cap today | `[preset]` 3; drop the oldest. Lifetime 1.15 s `[code]`. |
| Shake events | 0.12 upgrade or multiplier gate, 0.15 barricade, 0.25 barrel, 0.3 juggernaut, 0.35 boss hit, 0.7 boss death (GameManager), 0.8 (Boss.cs). Examples; not exhaustive. | `[code]` |
| Shake spacing | none today | `[preset]` at least 0.25 s between shake events; max 0.35 except boss death |
| Hitstop | none | `[preset]` 40 ms, at least 0.5 s apart, only for barrels and boss; never while `SlowMotion` runs; wait with `WaitForSecondsRealtime` |
| Ground decals | unlimited | `[preset]` ≤ 40 alive, fade 0.5 s |
| Debris chunks | new box per piece | `[preset]` ≤ 8 per event; a pool of 48 `[new]` |
| Blob shadows | none | `[new]` one instanced quad material, only for visible units |
| Soldier shadow casting | on | `[preset]` off above 60 soldiers; blobs remain |
| Frame target | - | 60 FPS on Galaxy A55 |

**Fallback chain** `[preset]`: if the A55 drops below 50 FPS for 5 s, reduce in this order: soldier shadows → spark count → tracer cap → decal count. Restore them one by one when the frame time recovers.

Profile with a dev build through `Tools/deploy-android.ps1` (check the `-Dev` switch in the script before relying on it).

---

## 9. Implementation plan

Order is "most effect for least work". File and class names are the existing ones; `[new]` items are created by the change.

### Stage 1: light, fog, track (1-2 days)

| What | Where |
|---|---|
| Fog end ≤ far clip; background = fog colour; warm fog; warm vignette | `Scenes/Game.unity`, `Data/VP_Game.asset` |
| Shadow distance and map | `Settings/Mobile_RPAsset.asset` |
| Darker ground | `Materials/World/` |

### Stage 2: silhouettes and objects (2-3 days)

| What | Where |
|---|---|
| Player atlas with blue helmets; split materials; commander material `[new]` | unit prefabs, `Materials/Units/` |
| Squad ground disc `[new]` | `Gameplay/PlayerSquad.cs` |
| Blob shadows `[new]` | unit prefabs, `Gameplay/Enemy.cs` |
| Gate beam, fill bar, rim `[new]` | `Gameplay/ShootableGate.cs` (check `ArchKit.cs` first) |
| Right lane HP bar `[new]` | `Gameplay/UpgradeCrate.cs`, `Prefabs/Lane/UpgradeCrate*.prefab` |
| Enemy readability: rifleman marker, heavy scale, shield sparks | `Gameplay/Enemy.cs` |
| Barrel colour, barricade stages | `Gameplay/ExplosiveBarrel.cs`, `Gameplay/Barricade.cs` |

### Stage 3: juice (2 days)

| What | Where |
|---|---|
| Tracer billboards with HDR `[new]` | `Gameplay/Effects.cs` (`Tracers`) |
| Muzzle star, sparks against the bullet | `Gameplay/Fx.cs` |
| Knockback and squash | `Gameplay/Enemy.cs` (`TakeHit`) |
| Pooled debris, shock ring; reuse `GroundSplat` | `Gameplay/Effects.cs` (`ExplosionFX`), `Gameplay/Juice.cs` |
| Perlin shake; hitstop with a single owner for `Time.timeScale` | `Gameplay/CameraFollow.cs`, `Core/GameManager.cs` (`SlowMotion`) |

### Stage 4: shader and polish (as time allows)

- One toon shader for all units (2-step ramp, main-light shadows, rim) `[new]`. This replaces the current `M_Lit` material created in `ProjectSetup.MakeMaterial`.
- Baked-animation crowd for 200+ soldiers `[new]`, only if the A55 profile shows skinning as the bottleneck.

### Mobile budget

- No realtime point or spot lights. Glow comes from emissive material and bloom.
- Gate panels are opaque. Particles small and short.
- Instancing for repeated things (blobs, decals, debris). `Art.Lit` already caches materials `[code]`.
- Check each stage on the A55 at 50 and 200 soldiers.

### Tuning protocol

1. Fixed level, fixed squad size (50 and 200 soldiers). Same camera start.
2. Change one `[preset]` value at a time.
3. Record a screenshot and the average and worst FPS.
4. Keep a value only if the screenshot and the FPS both pass.

### What not to do

- No glassy translucent gates, no neon outlines around everything, no fog for "atmosphere" in the play area.
- Do not paint whole lanes in gameplay colours. Colour belongs to objects.
- Do not add detail to the background. The less there is beside the road, the better the road reads.
- Do not set fog or background values anywhere except `Game.unity`.

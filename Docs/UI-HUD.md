# Recruit Rush: UI / HUD spec

Reference canvas is 1080×1920, portrait, `ScaleWithScreenSize` with match 0.5, everything inside the safe area.

The screens are prefabs in `Assets/_Project/Prefabs/UI/`: layout, sizes and type are edited there. Colours, text style and motion timings live in `UiTheme` (`Assets/_Project/Resources/UiTheme.asset`). Numbers are tagged:

- `[code]` - the value in the project right now (file or prefab named).
- `[spec]` - a design target from this document. Not yet checked against the code.
- `[preset]` - a starting value to test on the device (Galaxy A55). Not a rule.
- `[new]` - does not exist yet. The name is a proposal to create.

---

## Visual language

| Role | Face / deep tone (`UiTheme`) | Used for |
|---|---|---|
| Panels | indigo `#2B3A86` / `#161F57`, ink `#141A44` | cards, tiles, tracks, pause |
| Own squad / level | blue `#2A7BFF` / `#2A3FC4` | squad badge, level badge, current road node |
| Positive / main action | green `#3FCB2E` / `#1E8A3A` | PLAY, COLLECT, affordable price, plus gates |
| Damage / enemies | red `#F23D3D` / `#A8173F` | boss marker, banners, losses, defeat |
| Rewards | gold `#FFB21E` / `#D06A0A`, text `#FFE066` | coins, reward, chest, x2 |

- **Blocks:** soft shadow, a deeper lip under the face for the 3D bottom, a face with a hue-shifted gradient and a light top rim. Buttons and chips add a thin rim in their own deep tone, panels a light inner stroke. No black contours, no blur.
- **Text:** the display font (`UiTheme.displayFontResource`) with an outline and a hard drop shadow in the deep tone of the block under it. The prefabs preview it with the project font; the theme swaps it in at runtime (`ThemeText`, `ThemeTitle`, `ThemeWorldText`).
- **Icons:** sprites in `Textures/UI/`, used by the prefabs. A sprite in a `UiTheme` icon slot replaces that icon everywhere. The coins that fly into the counter are still drawn by `UiIcons`.

Note: the blues in this document and in `UiTheme` are the HUD colours. The world's team colour (§World) must match them.

---

## 1. In-run HUD (≈12% of screen height, centre lanes free)

```
┌──────────────────────────────────────────────┐
│ [II]    [LVL 3][████████░░░░](☠)   (●) 1 234 │  ← top bar
│              [gun T2][bullet x1.3][⚡ x1.3]    │  ← buff badges (only active ones)
│                                              │
│                 (lanes: no UI)               │
│                                              │
│              ┌──[👤 32]──┐  ← world-space     │
│                 squad                        │
└──────────────────────────────────────────────┘
```

- **Pause** (top-left, 92×92 `[code, Hud.prefab]`): slate button, kept away from where you drag.
- **Level progress** (top-centre): blue `LVL n` badge, then a thin bar (green, turning gold near the end, red in the final phase), then a red skull boss marker that pulses in the final phase.
- **Coins** (top-right, `CoinCounter`): slate pill; the coin icon pokes out of its left edge. The number is a rolling counter. **Coins come from kills**: one coin per 2 kills `[code, GameManager.KillsPerCoin = 2]`. Each coin bumps the pill (punch, white flash, icon bounce).
- **Buff badges** (`BuffBadge`): square badges with a green multiplier tag under each (`T2`, `x1.3`). A badge only shows once it means something, then flashes white and punches when it levels up. Size: 88×88 `[code, Hud.prefab]`. They replace the old `RIFLE RATE x1 DMG x1` text.
- **Banner** (`HudView`, anchored at 74% of screen height `[code, Hud.prefab]`): solid coloured ribbon, coloured by the event. It pops in, slides up by 60 units and is gone after `bannerDuration` = 1.4 s `[code, UiTheme]`.

### World-space

- **Squad badge** (`SquadBadge.prefab`): blue pill with a soldier icon, a rolling number and a pointer tail. Width follows the digit count. It grows gently with squad size (log scale, up to +45% `[code, SquadBadge]`). It floats 2.9 m over the squad (`height` on the prefab), clear of the tallest shop commander; chosen by the user over drawing it above the 3D. On a gain it pops (`squadPunchGain` 1.3) and flashes green; on a loss it shrinks (`squadPunchLoss` 0.86), shakes and flashes red `[code]`.
- **Damage numbers** (`WorldText.Damage`): hits on one target are summed and shown at most once every `damageInterval` = 0.3 s per target `[code]`. At most `damageMaxActive` = 18 are visible, with a buffer of 8 more before the oldest is recycled `[code, WorldText.Spawn]`. White for normal hits; gold with `!` for heavy commander hits (the commander's stream is the heavy one `[code, PlayerSquad.cs]`). They snap in with overshoot, rise, slow down and fade.
- **Callouts** (`WorldText.Callout`): over the squad on pickups and gates: green for upgrades and plus gates (`+DMG!`, `RATE UP!`, `GUN UP!` a bit bigger, `+12`), red for minus gates, gold for x2. Lifetime `calloutLife` = 1.15 s `[code]`. The three text styles (damage, crit, callout) are templates in `WorldText.prefab`.

### HUD budgets

| Limit | Value | Status |
|---|---|---|
| Damage numbers per target | 1 per 0.3 s | `[code]` |
| Damage numbers on screen | 18 (+8 buffer) | `[code]` |
| Callouts on screen | no cap today | `[preset]` max 3; the oldest is dropped |
| Coin pill bumps | one per coin pickup event | `[code]`; keep it that way, do not bump per kill frame |

---

## 2. Lobby (over the live start scene)

```
 (⚙)                               (●) 180
        (✓)──(4)──(5)──(🎁)──(☠)     ← level road, 5 nodes
               CHEST IN 2
                 (squad)
                                [SHOP] ← 168×168 at the right edge, from level 3
                  ☜ ☞              ← drag hint, levels 1–2 only
         ┌──────────────────┐
         │       PLAY       │      ← 640×176 green, 3D lip, idle hop; thumb zone  [code: Lobby.prefab]
         │     LEVEL 4      │
         └──────────────────┘
 ┌────────┐ ┌────────┐ ┌────────┐
 │ SQUAD  │ │ DAMAGE │ │  RATE  │  ← 320×240 tiles (UpgradeTile.prefab)
 │ Lv.4   │ │ Lv.2   │ │ LOCKED │
 │ [● 95] │ │ [●120] │ │ [LVL 5]│  ← green strip, red dot and hop if affordable; slate strip if not
 └────────┘ └────────┘ └────────┘
```

- PLAY starts the run. Tapping the field does not start it `[spec]`.
- Buying applies right away to the squad waiting on screen (`+1 soldier`, `+% dmg`, `+% rate` per level, from `MetaProgress.NextGain`) `[code]`. Coins fly from the counter into the tile: 6 coins `[code, LobbyView.Buy]`.
- Tapping an upgrade you cannot afford shakes the card `[code, LobbyView.Buy]`.
- Prices, affordability and the level shown come only from `MetaProgress` (see *Single source of truth*).
- **SHOP** (`ShopSlot` in `Lobby.prefab`) appears from level 3 (`Unlocks.Shop`) `[code]`. A gold `NEW` tag until the shop has been opened once; after that a red dot only while something unlocked by level has not been looked at.

---

## 2a. Shop ("Parade ground")

```
 (←)        PARADE GROUND          (●) 1437   ← the shared HUD coin counter
              (showcase: the live scene)
                              [BATTLE VIEW]   ← squad tab only
                   PREVIEW                    ← over anything not owned
                  GUARDSMAN
            [ SQUAD ]   [ MAPS ]
          (card)  [ CARD ]  (card)            ← the centred card is tried on
        [          BUY 400          ]         ← one button
```

Prefabs: `Shop`, `ShopCard` (`Prefabs/UI/`) and `ShopStage` (`Prefabs/`). The bottom dock is a fixed 750 units; on shorter screens only the showcase shrinks `[code]`.

| State | Card | Button | Tap on the button |
|---|---|---|---|
| Locked by level | lock mark, `LV N`; can be tried on | `UNLOCKS AT LV N` | card and button shake |
| Can buy | coin and price | `BUY 400` | `CONFIRM 400` (gold) for 2.5 s; a second tap buys. A tap within 0.35 s is ignored |
| Not enough coins | coin and price, muted | `NEED 120 MORE` | shake and `Earn coins in battle` |
| Owned | `OWNED` | `EQUIP` (`SELECT` for maps) | equips |
| Equipped | green frame, check, `EQUIPPED` / `SELECTED` | `EQUIPPED` / `SELECTED`, slate | small pop |
| Unavailable (empty or lost asset) | `UNAVAILABLE` | `UNAVAILABLE` | shake; the base look is shown and an error logged |

- **Carousel:** drag, flick or tap a side card. The item is tried on 0.15 s after the carousel rests. Leaving, changing tabs and starting a run restore what is equipped.
- **Leaving:** the back button, or Escape / Android's system back.
- **Showcase** (`ShopStage`): the commander and eight soldiers at ease where the squad stood; the battle squad is hidden. A finger turns them; `BATTLE VIEW` shows them from the battle camera. A new skin runs through them from the commander, 40 ms apart, with a white flash. On the maps tab the camera looks across the road and slides along it, or follows the finger.
- **Purchase:** saved before anything animates. Coins fly from the counter into the card, the stamp `ENLISTED` (maps: `UNLOCKED`) lands below the squad, the commander fires a salute and the squad hops. Further taps wait about a second; leaving is always allowed.
- **Refusal** shakes the card and the button, never the camera.
- Sounds: `Sfx.Dress`, `Stamp`, `Deny`; vibration through `Haptics`.

---

## 3. Result

```
   ┌────────── VICTORY! ──────────┐   ← green ribbon (red DEFEAT)
         LEVEL 3 CLEARED
   ┌──────────────────────────────┐
   │ [👤   250]      [☠    90]    │   ← stats count up
   │      (●)  +275               │   ← reward counts up (gold)
   │ NEXT CHEST                   │
   │ [██████████░░░░░░░]  🎁 +150 │   ← fills; chest pops when full
   └──────────────────────────────┘
        [ ▶  x2  (●) ]               ← gold, only while an ad is ready
     [      COLLECT      ]           ← green, primary
```

Reveal is staged `[code, ResultView.Update]`: stats at 0.3 s, reward at 0.7 s, track at 1.15 s, chest after the track fills.

### States

| State | What the player sees | Allowed actions |
|---|---|---|
| `Reveal` | staged count-up (0 → 1.15 s) | none (buttons hidden or inactive) |
| `Ready` | reward N; COLLECT primary; x2 offered if `RewardedAds.IsReady` | COLLECT, x2 |
| `Doubled` | reward rolls to 2N with a punch; x2 becomes a non-tappable "x2 ✓" tag; COLLECT reads **COLLECT +2N** | COLLECT only |
| `Collecting` | 12 coins arc from the reward row into the counter; buttons disabled | none |
| `Done` | next level loads (win) or the run restarts (defeat) | none |

### x2 flow (changed)

Previously, a successful ad collected at once and loaded the next level, so the player never saw the doubled number. The new flow:

1. Tap **x2** → `RewardedAds.Show(...)` `[code, MetaProgress.cs]`. Both buttons are disabled while the ad loads `[code, ResultView.OnDouble]`.
2. **Ad success** → go to `Doubled`. The reward rolls from N to 2N with a punch. Nothing is collected and the level does not change.
3. **Ad closed without reward** or **ad failed** → back to `Ready`. The reward stays N. A short note appears: `No video right now` `[new, preset 1.5 s]`. Today a failed ad re-enables both buttons silently `[code]`; the note replaces that.
4. Tap **COLLECT** (or **COLLECT +2N**) → `Collecting` → `Done`. The next level loads after the flight, as now (0.45 s of real time after the last coin `[code, FinishLater]`).

Banking rule: the ad bonus is credited to `MetaProgress.Coins` **when the ad reports success**, not at COLLECT. A paid ad view must survive a quit or a crash. The HUD counter still shows the old value until COLLECT.

Chest coins are not doubled. Only the level reward is `[code, GameManager.OnBossDied]`.

- **Defeat:** red ribbon, kills, the coins picked up during the run, a tip, and **RETRY**, which reloads instantly `[code]`. No x2 on defeat.
- **RewardedAds without a provider:** the button is shown only in debug builds `[code, RewardedAds.IsReady]`. Release builds hide it until an ads provider is set.

---

## 4. Single source of truth

Balance and economy values have one owner each. UI shows them; it does not store them.

| Value | Owner (write) | Readers |
|---|---|---|
| Coin balance | `MetaProgress.Coins` (PlayerPrefs `rr_coins`) | HUD `CoinCounter`, lobby, result |
| Upgrade levels, prices, affordability | `MetaProgress` (`Cost`, `CostAt`, `CanAfford`, `TryBuy`, `Level`) | `LobbyView.Refresh`, `UpgradeTile` |
| Level reward and chest | `MetaProgress.ChestAt`, `ChestCoins`, `TrackAfter`, `TrackBefore` for the track; **reward formula is in `GameManager`** `[code, OnBossDied]` | `ResultView` through `ResultInfo` |
| Coins from kills | `GameManager.OnEnemyKilled` `[code]`, `KillsPerCoin = 2` | HUD |
| Shop ownership, choice and item state | `MetaProgress` (`TryBuy`, `Equip`, `Equipped`, `StateOf`) | `ShopView`, `ShopCard`, lobby dot |
| Shop prices and unlock levels | the items in `Data/Shop` | `MetaProgress` |

### Rules

1. **Writes go through `MetaProgress`.** Today they happen in four places: `GameManager.OnEnemyKilled` (+1), `GameManager.OnBossDied` (+reward+chest), the ad callback in `GameManager` (+bonus), and `MetaProgress.TryBuy` (−cost). `AutoPilot` writes directly; it is test-only. `[code]`. Proposal `[new]`: one `MetaProgress` method for "add coins" and one for "spend", so the rules live in one place.
2. **UI does not keep a balance.** `ResultInfo.coinsBefore` is a snapshot. Use it only as the start value of the count-up tween, never as a total. The result's final value is always read from `MetaProgress.Coins`.
3. **Animations tween to the truth.** The counter eases from its shown value to `MetaProgress.Coins` when a flight lands. Never write the shown value into anything.
4. **Lobby reads, never computes.** Prices and "can afford" come from `MetaProgress.Cost` and `CanAfford`. No price maths in `LobbyView`.
5. **One refresh.** After any write (buy, kill, ad, collect), call the single `GameUI` path (`SetCoins`, then `LobbyView.Refresh` if the lobby is open). `[code]` `GameUI.SetCoins` and `LobbyView.Refresh` exist; the rule is to call them from one place per event.
6. **Move the reward formula into `MetaProgress`** `[spec]`. The "economy is all in MetaProgress" claim is true only for costs, growth, bonuses and chest coins. The level reward (`20 + Level × 5 + Squad.Count`, times `Config.rewardMul`) and `KillsPerCoin` are in `GameManager` `[code]`.

---

## Micro-interactions (`UiJuice.cs`)

| Component | Behaviour | Theme keys (current values `[code]`) |
|---|---|---|
| `PressFeedback` | scale to `pressScale` in `pressDuration`; release bounces back with `EaseOutBack` (`releaseOvershoot`); light haptic | `pressScale` **0.96**, `pressDuration` 0.08 s, `releaseDuration` 0.26 s, `releaseOvershoot` 2.4 |
| `RollingCounter` | eases to its target (longer for big jumps), punches its container, optional colour flash, compact `12.3K` | `counterDuration` 0.45 s, `counterMaxDuration` 1.1 s; punch scale on the component |
| `Pulse` | idle breathing on a button | amplitude and speed on the component in the prefab |
| `IdleHop` | a short hop every few seconds (PLAY, affordable tiles) | period and height on the component |
| `GraphicFlash` / `Shake` / `Pop` | colour flash, loss shake, scale punch | `flashDuration` 0.35, `badgePunch` 1.4 |

Note: the earlier spec said press scale 0.92. The theme value is **0.96** `[code]`; use it unless a test says otherwise.

---

## Code map

| File | What `[code]` |
|---|---|
| `UI/UiTheme.cs` | palette, text style, motion timings, icon overrides |
| `UI/UiKit.cs` | text materials, colour ramps, flying coin and shine helpers |
| `UI/UiIcons.cs` | SDF-rasterised icons (`UiIcons`) for the flying coins |
| `UI/ThemeGraphic.cs` · `ThemeText.cs` · `ThemeIcon.cs` · `ThemeTitle.cs` · `ThemeWorldText.cs` | give prefab parts the theme's colours, font and icons |
| `UI/UiJuice.cs` · `PressFeedback.cs` · `Pulse.cs` · `IdleHop.cs` · `RollingCounter.cs` | `Ease`, `GraphicFlash`, `Shine`, `Shake` and the other motion components |
| `UI/TactileButton.cs` · `ProgressBar.cs` · `BuffBadge.cs` · `CoinCounter.cs` · `CoinTag.cs` · `UiWidgets.cs` | widgets (`UiWidgets.cs` holds `CoinFlight`) |
| `UI/HudView.cs` · `LobbyView.cs` · `ResultView.cs` · `PauseView.cs` | one class per screen; `UpgradeTile.cs` and `LevelNode.cs` are lobby parts |
| `UI/SquadBadge.cs` · `WorldText.cs` | world-space badge, damage numbers and callouts |
| `UI/GameUI.cs` | facade that gameplay talks to; builds the root canvas |
| `Gameplay/Effects.cs` | `Pop` (scale punch, also used by UI), `DeathFly` |
| `Core/MetaProgress.cs` | coins, lobby upgrades, reward track, shop purchases, `RewardedAds` hook |
| `Core/Shop/` | item definitions, catalog, `Cosmetics` (what is shown right now) |
| `UI/ShopView.cs` · `ShopCard.cs` · `ShopDragArea.cs` · `Gameplay/ShopStage.cs` | shop screen, cards, finger strip, showcase |
| `Core/GameManager.cs` | kill coins, level reward, ad bonus (to be moved, see §4) |

| Prefab (`Prefabs/UI/`) | Slot in `GameAssets` |
|---|---|
| `Hud`, `Lobby`, `Result`, `Pause` | `hud`, `lobby`, `result`, `pause` |
| `UpgradeTile` | nested in `Lobby` three times |
| `SquadBadge`, `WorldText` | `squadBadge`, `worldText` |
| `Shop` (and `ShopCard`, set on it) | `shop` |
| `Prefabs/ShopStage` | `shopStage` |

To restyle a screen, edit its prefab; to change a colour everywhere, edit the theme asset. Keep the fields on each screen's component assigned: a build made through `ProjectSetup` stops if one is missing.

---

## Open items

- Shop: the system back gesture, drag feel and vibration are not checked on a phone.
- x2 flow (§3) and the single write path (§4) are spec only. No code is changed yet.
- Sizes marked `[spec]` are not checked against the prefabs.

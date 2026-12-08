# Game design: stage campaign with fixed roads and build slots

This is the current core design (it replaced the earlier "build a maze with towers and walls" idea).
Engineering rules live in [AGENTS.md](../AGENTS.md); this file describes what the player does and which numbers drive it.

## Pillars

- **Campaign of continuous stages.** Clear a stage to unlock the next one. Each stage gives 1-3 stars (lives left at the end:
  at least 90% = 3 stars, at least 50% = 2, otherwise 1). Progress is saved locally (PlayerPrefs, no account, no network).
- **Fixed enemy road.** Every stage defines its enemy path(s) as waypoints. Enemies follow the polyline from spawn to base;
  the road is drawn on the map (dirt road with an outline and direction arrows, red spawn gate, blue base).
- **Fixed build slots.** Towers can only be built on predefined pads. There is no free placement, no walls and no path blocking.
- **Decisions are tower choice, upgrades and swaps**, not geometry: where to spend gold, which damage type counters which armor,
  and when to start the next wave early for bonus gold.

## Presentation

- **Flat 2D board.** The map is seen straight from above with a fixed camera (no tilt, no orbit). Ground, road, pads, markers and decoration
  are flat shapes merged into one unlit mesh per colour: no terrain relief, no board shadows, very cheap to draw on mid-range phones.
- **3D units.** Towers (with level markers and a scale-up per level) and enemies (with health bars) remain 3D models, so they read well against the flat map.
- **Camera.** Always fitted to the whole stage in portrait or landscape; two-finger pinch zoom (up to 2x) and pan stay for precise pad tapping on small screens.
- Code: `Views/MapView.cs` (board), `Art/FlatMeshBuilder.cs` (flat quads/discs), `Views/CameraRig.cs` (top-down fit, zoom, pan).

## Player actions

| Tap on | Menu | Actions |
|---|---|---|
| Empty pad | Build menu | Machine Gun, Sniper, Mortar (price and short description shown) |
| Built tower | Tower menu | **Upgrade** to the next level, **Change type**, **Sell**, switch targeting (First / Strongest) |
| Tower menu > Change type | Swap menu | Pick the new type; the label shows what you pay or get (net of the refund) |
| Anywhere else | | Deselect |

Rules (all in `IronPerimeter.Core`, unit tested):

- A pad holds at most one tower. Building on an occupied pad is refused.
- Every tower has **3 levels** (the maximum is data, `BalanceData.MaxLevel`). The cost shown for a level is the price to reach it from the previous one.
- **Sell** refunds **70%** of the gold invested in that tower (build price plus upgrades), rounded down.
- **Change type** = sell for 70% of the invested gold, then build the new type at level 1 at full price, in one atomic action.
  It is refused if the player cannot afford the net cost, and swapping to the same type is refused.
- Gold comes from kills, wave-clear bonuses and calling a wave early (1 gold per second of the countdown that is skipped).
- Lives are lost when an enemy reaches the base; 0 lives = stage lost.

## Towers (reference numbers, level 1 / 2 / 3)

| Tower | Damage type | Cost (L1 / upgrade to L2 / L3) | Damage | Range | Fire interval | Notes |
|---|---|---|---|---|---|---|
| Machine Gun | Bullet | 60 / 50 / 90 | 7 / 10 / 15 | 2.8 / 3.0 / 3.3 | 0.18 / 0.17 / 0.15 s | Fast, best against light armor |
| Sniper | Piercing | 120 / 100 / 180 | 85 / 130 / 210 | 6.0 / 6.6 / 7.4 | 1.5 / 1.4 / 1.25 s | Long range, best against heavy armor |
| Mortar | Explosive | 140 / 110 / 200 | 55 / 85 / 135 | 5.0 / 5.5 / 6.0 (min 1.5) | 2.2 / 2.1 / 1.9 s | Lobbed shells with splash 1.1 / 1.25 / 1.45; cannot hit very close targets |

Enemies: Infantry (light armor, fast to kill, 1 life), Jeep (medium, fast), APC (heavy armor, tanky, 2 lives).
Each stage multiplies enemy hit points by its `EnemyHpScale`, so later stages are harder without new enemy types.
Numbers live in `BalanceData.CreateDefault()` (C#) and are exported to ScriptableObjects by `tools/gen-data`; the balance tests
(`BalanceSimTests`) run a scripted player (`GreedyBot`) through every stage to keep the campaign winnable and ordered by difficulty.

## Stages

| # | Name | Map | Roads | Pads | Waves | Start gold | HP scale | Idea |
|---|---|---|---|---|---|---|---|---|
| 1 | Outpost Alpha | 9 x 12 | 1 | 7 | 6 | 180 | 1.0 | Snake road, learn building |
| 2 | River Bend | 9 x 13 | 1 | 7 | 7 | 190 | 1.2 | Diagonal S-curve across the map |
| 3 | Twin Roads | 11 x 13 | 2 (merge) | 8 | 8 | 210 | 1.35 | Two spawns merge into one road, shared pads cover both |
| 4 | Spiral Siege | 11 x 11 | 1 | 8 | 8 | 230 | 2.3 | Long spiral, tougher enemies, pads inside the spiral reach several loops |
| 5 | Hairpin Pass | 9 x 14 | 1 | 7 | 9 | 250 | 1.9 | Zig-zag hairpins, mortars and snipers shine |
| 6 | Last Stand | 11 x 14 | 2 (cross) | 9 | 10 | 340 | 2.1 | Roads cross in an X, finale with many APCs |

Stage 1 is unlocked from the start; stage n needs stage n-1 cleared. The stage-select screen shows a card per stage
(number, name, waves / pads / roads, stars) and locked cards are greyed out.

## Data and code map

- `Assets/Game/Scripts/Core/Stages/StageDef.cs` and `StageLibrary.cs`: stage definition, validation (`StageDef.Validate()`: paths inside the map,
  pads at least 0.9 from any road and 1.1 apart, waves reference existing roads) and the six reference stages.
- `Assets/Game/Scripts/Core/Geometry/EnemyPath.cs`: waypoint polyline sampled by travelled distance. No pathfinding at runtime.
- `Assets/Game/Scripts/Core/Combat/Battle.cs`: the simulation (spawning, movement along the path, targeting, shells, economy, build / upgrade / swap / sell).
- `Assets/Game/Scripts/Core/Build/SlotSession.cs`: the interaction state machine (idle, pad selected, tower selected, swap menu) the UI drives.
- `Assets/Game/Scripts/Core/Campaign/CampaignProgress.cs`: stars per stage, unlock rules, `v1:3,2,0,...` text format used for saving.
- `Assets/Game/Scripts/Gameplay/Data/StageData.cs`, `TowerData.cs`, `GameCatalog.cs`: ScriptableObjects (generated assets in `Assets/Game/Data`).
- `Assets/Game/Scripts/Gameplay/GameController.cs`: stage select vs battle, saving results. `UI/GameUI.cs`: stage select, HUD, action panel, win / lose / pause dialogs.

## How to add a stage

1. Add a `Stage(...)` entry to `StageLibrary.CreateDefaults()` (waypoints, pads, start gold, HP scale, wave count). Keep pads off the road.
2. `dotnet test tools/dotnet-tests/Core.Tests` (validation and balance tests tell you if pads or waves are wrong; adjust HP scale until the bot wins with a few lives lost).
3. `dotnet run --project tools/gen-data` and `python3 tools/gen_meta.py`, commit the new `.asset` files and the updated `GameCatalog.asset`.

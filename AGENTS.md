# AGENTS.md - rules for AI agents working on Iron Perimeter

Iron Perimeter: portrait-first (landscape supported) mobile tower defense with a flat top-down 2D board and 3D towers/enemies, modern-military theme,
stage-based campaign: fixed enemy road per stage, towers only on predefined build pads (build / upgrade / change type / sell).
Android only for now. Design summary: `docs/GAME_DESIGN.md`.
Solo developer, zero budget, AI agents write everything. Product plan lives outside this repo (Thai);
the architecture and gameplay rules below are the engineering summary.

## Engine and versions (do not change without a PR that says why)

- Unity **6000.3.30f1** (Unity 6.3 LTS), pinned in `ProjectSettings/ProjectVersion.txt`
  (CI checks that this file and this paragraph agree: `tools/check_unity_version.py`).
- Render pipeline: URP 17.3.0, mobile quality level only (`Assets/Game/Settings/Mobile_RPAsset.asset`).
- Scripting: C# 9 (Unity 6 default), IL2CPP + ARM64 for Android, min API 26.
- Input: legacy Input Manager (`ProjectSettings` -> `activeInputHandler: 0`). The Input System package is
  NOT installed. UI is uGUI built from code (legacy `UnityEngine.UI.Text`, font
  `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`). No TextMeshPro (needs imported resources).
- Orientation: AutoRotation with portrait + both landscapes allowed, set in `Bootstrap.ApplyOrientationPolicy`.

## Repository layout

```
Assets/Game/
  Scripts/Core/       IronPerimeter.Core      PURE C# (noEngineReferences). Stages, enemy paths, build slots, waves, economy,
                                              battle sim, campaign progress, camera fit, gesture recognizer, slot-session state machine.
  Scripts/Gameplay/   IronPerimeter.Gameplay  MonoBehaviours: data (SOs), art, views, camera, input (Input/), uGUI built in code (UI/).
  Scripts/Editor/     IronPerimeter.Editor    Editor-only tools (build script). Editor platform only.
  Tests/EditMode/     IronPerimeter.Tests.EditMode   Editor tests. Pure-logic tests go in Tests/EditMode/Core/.
  Tests/PlayMode/     IronPerimeter.Tests.PlayMode   Scene smoke tests.
  Scenes/ Settings/ Data/ Art/ Audio/ Prefabs/ Resources/
tools/
  gen_meta.py              creates missing .meta files (deterministic GUIDs)
  gen-data/                writes the ScriptableObject .asset files from Core defaults (`dotnet run --project tools/gen-data`; `check` in CI)
  check_unity_version.py   version pin consistency
  dotnet-tests/Core.Tests  license-free NUnit runner for Core logic
  compile-check/           license-free compile of all Unity C# against a downloaded editor's DLLs
  setup-unity-editor.sh    download/extract the pinned editor on a Linux VM
docs/                      SETUP_TH.md (user instructions, Thai), PIPELINE.md (what works / blocked)
.github/workflows/ci.yml   core tests (always) + Unity tests + Android APK (skipped unless a valid .ulf secret exists)
  build-android.bat/.ps1    Windows one-click helper: import + EditMode tests + debug APK, logs in Builds/logs
```

New asmdefs only when a folder needs its own dependency boundary. Core must never reference UnityEngine.
Dependency direction: Gameplay -> Core. Never Core -> Gameplay. Tests -> anything.

## Architecture rules (from the plan, adapted to Unity)

- **Logic in Core, views in Gameplay.** Stage definitions, enemy paths (waypoint polylines), build slots, wave state machine,
  economy, upgrade/swap/sell rules and campaign progress are plain C# classes/structs with EditMode tests.
  MonoBehaviours only read Core state and render it.
- **Fixed roads, fixed pads.** Enemies follow `EnemyPath` by travelled distance (no flow field, no BFS, no path-blocking, no walls).
  Towers exist only in `Battle.Slots`; `StageDef.Validate()` rejects pads on the road, overlapping pads and paths outside the map.
- **Tower levels are data**: `BalanceData.Tower(kind, level)`; `TowerStats.Cost` is the price to reach that level. Sell and swap refund
  `SellRefundRate` (70%) of `Tower.Invested`. Do not hard-code these numbers in UI or views.
- **Data-driven**: tower/enemy/wave/stage stats in ScriptableObjects (`Gameplay/Data`) that
  convert to plain Core structs; the assets are generated from Core defaults by `tools/gen-data` (edit `StageLibrary` / `BalanceData`, then regenerate). No stats hard-coded in MonoBehaviours.
- **Object pooling** for enemies, projectiles, VFX, damage numbers. No `Instantiate`/`Destroy` during a wave.
- **Centralised updates**: one manager iterates all enemies/towers; no `Update()` per enemy.
- **No per-frame allocations** in hot paths: no LINQ, no `new` collections, no string building, no boxing,
  no `foreach` over `List<T>` of interfaces. Cache `Camera.main`, `Transform`, `WaitForSeconds`.
- **Performance budget (Android mid-range)**: 30 fps baseline, <= 200 draw calls, <= 150k tris, <= 100 enemies,
  textures <= 1024 px, APK <= 80 MB. Share materials (SRP Batcher); never `renderer.material` (clones) - use `sharedMaterial`.
- **Presentation**: the board (ground, road, pads, spawn/base markers, decoration) is a flat top-down 2D map built by `MapView`
  from `FlatMeshBuilder` quads/discs: unlit double-sided materials (`MaterialLibrary.Flat`), merged one mesh per colour, no terrain
  relief, no shadows. Towers and enemies stay 3D primitive-built models. The camera (`CameraRig`) looks straight down (pitch 90,
  narrow perspective so the 3D models keep some depth); it is fitted to the stage and only supports zoom (1-2x) and pan on top of
  that. No tilt/orbit; do not add height to the board. Enemy health bars are camera-facing and sit above the enemy on screen.
- **Art**: placeholder/procedural low-poly, flat colors. Every third-party file must be listed in
  `ASSET_LICENSES.md` (source URL, license, date) in the same PR. No unlicensed or unclear assets.
- **Touch UX**: targets >= 48 dp, ghost offset above the finger, UI vs world input separated, respect
  `Screen.safeArea`, adapt layout when `Screen.width/height` change (portrait: map top + action panel bottom;
  landscape: action panel on the right; stage select is a scrollable card grid with 2 / 3 columns).

## Unity API pitfalls for agents (read before writing C#)

1. **`.meta` files are mandatory.** After adding/moving files under `Assets/`, run `python3 tools/gen_meta.py`
   and commit the `.meta` files. A missing meta = random GUID per checkout = broken scene/prefab references.
   Never delete a `.meta` for a file that still exists; move file and `.meta` together.
2. **`Shader.Find` is stripped from player builds** unless the shader is referenced by an asset or listed in
   Always Included Shaders. Reference shaders/materials through serialized fields (see `Bootstrap.litShader`).
3. **Never use `?.`, `??`, `is null` on `UnityEngine.Object`** - Unity's fake-null is only handled by `==`/`!=`/implicit bool.
4. **Obsolete in Unity 6**: `FindObjectOfType` -> `FindFirstObjectByType`; `FindObjectsOfType` ->
   `FindObjectsByType(FindObjectsSortMode.None)`; `Rigidbody.velocity` -> `linearVelocity`; `Font "Arial.ttf"` -> `LegacyRuntime.ttf`.
5. `GameObject.CreatePrimitive` materials are not reliable in URP player builds; assign your own material
   (created from a serialized shader). Destroy the primitive's collider if not needed.
6. `[SerializeField]` private fields; renaming needs `[FormerlySerializedAs]` or data is lost.
7. Do not hand-edit `.unity`/`.prefab` YAML unless unavoidable; if you must, keep fileIDs unique and keep
   `SceneRoots` in sync. Prefer building objects from code or creating scenes/prefabs with Editor scripts.
8. Game speed (1x/2x/3x) multiplies the simulation clock in `GameController` (`SpeedMultiplier`); `Time.timeScale`
   stays 1 so UI, effects and input timing are unaffected. Use `Time.unscaledTime` for gesture timing.
9. `Screen.orientation`/`Screen.width` change a frame after rotation; recompute layout when the size changes
   (poll in `Update`, compare with last size).
10. Editor-only code (`UnityEditor`) must live in the Editor asmdef or inside `#if UNITY_EDITOR`; otherwise the Android build fails.
11. `Application.targetFrameRate` is ignored if `QualitySettings.vSyncCount > 0` (it is 0 here).
12. Test assemblies need `UNITY_INCLUDE_TESTS` constraint and `nunit.framework.dll` precompiled reference (already set).
13. Unity C# is C# 9: no file-scoped namespaces, no `required`, no collection expressions, no raw string literals.

## How to build and test

Always available (no Unity license, runs in seconds):

```bash
python3 tools/gen_meta.py --check                 # every Assets file has a .meta
dotnet run --project tools/gen-data check          # data assets match Core defaults (drop `check` to regenerate)
python3 tools/check_unity_version.py              # version pin consistent
dotnet test tools/dotnet-tests/Core.Tests         # Core logic + pure tests (needs .NET SDK 8)
```

Compile all Unity C# without a license (needs the editor binaries downloaded once, ~4.5 GB):

```bash
tools/setup-unity-editor.sh                       # downloads/extracts to ~/unity/editor
UNITY_EDITOR_DIR=$HOME/unity/editor/Editor dotnet build tools/compile-check
```

This catches API/typing errors in Gameplay/Editor/Tests code. It does NOT catch asmdef reference mistakes or
asset/YAML problems; a real editor import (the owner runs `tools/build-android.bat`) is the source of truth.

Needs a licensed editor (the owner's Windows PC; CI cannot be licensed for Unity Personal). The owner runs
`tools\build-android.bat`, which does all three steps below and writes `Builds/logs/latest-summary.txt`; the same build is available
in the editor as menu `Iron Perimeter > Build Android Debug APK`. Raw commands:

```bash
# EditMode / PlayMode tests
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults/editmode.xml
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults TestResults/playmode.xml
# Debug APK (IL2CPP, ARM64)
Unity -batchmode -nographics -quit -projectPath . -executeMethod IronPerimeter.EditorTools.BuildScript.BuildAndroidDebug -buildOutput Builds/Android/IronPerimeter-debug.apk
```

On the cloud VM the editor starts but reports `No valid Unity Editor license found` until a license exists;
see `docs/PIPELINE.md`. When Unity cannot run, rely on the license-free checks above and say so in the PR
("Unity import/build NOT verified locally").

## Workflow rules

- Small PRs (one concern each): pipeline, core logic, gameplay, UI, docs, ...
- Branch names: `cursor/<topic>-<suffix>`; never push to `main` directly after bootstrap.
- Every PR states what was verified (which of the commands above) and what was not.
- Do not commit: `Library/`, `Temp/`, `Builds/`, `*.apk`, `*.aab`, keystores, `*.ulf`, `*.alf`, secrets.
- Git LFS is intentionally off (see `.gitattributes`); keep binary assets small and procedural.
- Update this file when you learn a new pitfall.

# Unity pipeline status (M0 spike)

Tested on the Cursor cloud VM (Ubuntu 24.04, 4 vCPU, 16 GB RAM, `/dev/kvm` present, no Docker, no GPU) on 2026-12-07,
with Unity 6000.3.30f1 (Unity 6.3 LTS, latest LTS at the time; revision 2fdaaa454674).

## Summary

| Step | Result | Evidence |
|---|---|---|
| Download + extract Unity editor on the VM | WORKS | `Unity-6000.3.30f1.tar.xz` (4.5 GB) from `download.unity3d.com`, extracts to 8.3 GB, ~4 min. Egress is open. |
| Editor starts headless (`xvfb-run Unity -batchmode -nographics`) | WORKS | Licensing client launches, editor initialises. |
| **Activate a Personal license on the VM** | **BLOCKED (needs the user)** | Log: `[Licensing::Client] Error: Code 404 ... Found 0 entitlement groups and 0 free entitlements`, `'com.unity.editor.headless' was not found`, `No valid Unity Editor license found. Please activate your license.` Personal activation needs a Unity ID login in a browser (Unity Hub, possibly 2FA); no credentials exist on the VM and an agent must not create/handle the user's account. `-createManualActivationFile` does work (produces an `.alf`), but uploading it needs the user's login at license.unity3d.com. |
| Open project / import / compile in the real editor | NOT VERIFIED (blocked by license) | The editor refuses to open any project without a license. |
| EditMode / PlayMode tests in Unity | NOT VERIFIED (blocked by license) | Same. |
| Headless Android build on the VM | NOT VERIFIED (blocked by license) | Android module `.pkg` + OpenJDK were downloaded and the payload verified extractable; build needs a license. |
| **Pure C# logic tests without Unity** | **WORKS** | `dotnet test tools/dotnet-tests/Core.Tests` compiles the same `Assets/Game/Scripts/Core` sources and runs NUnit tests. Runs in CI with no secrets. |
| **Unity C# compile check without a license** | **WORKS (partial)** | `tools/compile-check` compiles all `Assets/Game` scripts (runtime, editor, tests) plus uGUI and the test-framework runner against the editor's real `UnityEngine*.dll`/`UnityEditor*.dll`. Verified it fails on a deliberately wrong API call. Does not catch asmdef reference errors or YAML/asset problems. |
| GitHub Actions workflow (GameCI) | CORE JOB RUNS; UNITY JOBS SKIPPED WITHOUT LICENSE | `.github/workflows/ci.yml`. `core-tests` runs without secrets. `unity-tests` and `android-build` run only when `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` secrets exist (otherwise a notice is shown and they are skipped). |

## Verdict

Unity Personal cannot be licensed for CI (Unity's manual activation does not support Personal and no `.ulf` could be obtained;
see the licence note at the end). Decision: **the owner builds locally on Windows** (Unity 6000.3.30f1 + Android module) with
`tools/build-android.bat` (guide in Thai: `docs/SETUP_TH.md`). CI stays license-free:

- All pure game logic (stages, enemy paths, build slots, waves, economy, upgrade/swap/sell rules, campaign progress, balance bot) is developed and tested license-free with `dotnet test`.
- Unity-facing code is compile-checked license-free against the real editor DLLs (`tools/compile-check`).
- Scene/asset/settings YAML and the Android build are unverified until the owner's first local import. Expect a fix-up round
  (settings files and `Boot.unity` were derived from Unity's own URP template and hand-patched, not produced by the editor).
  The helper writes `Builds/logs/latest-summary.txt` so the owner can paste the first errors back.
- The Unity CI jobs (`unity-tests`, `android-build`) stay in `ci.yml` but are skipped (green) unless a valid `.ulf` is in `UNITY_LICENSE`.

## Known risks / things to watch on the first real Unity run

1. **GameCI image tag (only matters if CI is ever licensed).** Unity 6000.3.30f1 only has `unityci/editor:ubuntu-6000.3.30f1-{base,android}-4` images (Ubuntu 24.04), while
   `unity-builder@v4`/`unity-test-runner@v4` default to `-3`; the workflow sets `containerRegistryImageVersion: 4`. If the action
   scripts misbehave on the 24.04 image, pin Unity to 6000.3.28f1 (has `-3` images) and set `GAMECI_IMAGE_VERSION: "3"`.
   `unity-builder@v6` exists (CLI-based rewrite) but is brand new and its docs still describe v4; we use v4 until proven needed.
2. **Hosted runner disk.** The Android image is ~9 GB; the workflow frees disk first. First run: expect 20-40 min; later runs reuse the `Library` cache.
3. **License seats.** Unity moved Personal licenses to per-organization seats. If a run is cancelled mid-activation a seat can stay
   occupied: release it at id.unity.com (see SETUP_TH.md troubleshooting).
4. **Settings provenance.** `ProjectSettings/*`, `Mobile_RPAsset`, `Mobile_Renderer`, global settings were copied from the
   `com.unity.template.3d-cross-platform` (URP) template shipped inside the editor and patched (portrait/auto-rotate, Android
   package id `com.ironperimeter.game`, ARM64, IL2CPP, min API 26, legacy input). Unity will auto-upgrade them on first open; commit
   the resulting diffs if any.
5. **Legacy Input / legacy UI Text** are used deliberately to avoid extra packages; revisit if Unity removes them.

## Optional: let agents run Unity on the cloud VM too

If a usable license file ever exists and the user stores it as a Cursor cloud-agent secret, an agent can place it at
`~/.local/share/unity3d/Unity/Unity_lic.ulf` and run the commands in AGENTS.md locally. Untested (no license available during M0).
GameCI documents that a `.ulf` is not tied to an OS, but Unity may still bind it to a machine and Personal seats are
limited, so using the same license from CI and the VM may need seat juggling.

## Licence note (checked against current docs)

- Unity's manual-activation docs state it "doesn't support ... Unity Personal"; Personal is activated by signing in to the Hub (Hub 3.7+ does it automatically) and the `.ulf` only appears after an Editor has run once on that machine. In practice the owner could not get a `.ulf` that CI accepted (a 28-byte non-XML secret, then a pasted `.alf`).
- GameCI v4 needs a real `.ulf` in `UNITY_LICENSE` plus `UNITY_EMAIL` and `UNITY_PASSWORD`. `ci.yml` checks the shape of the secret in `unity-license-check` and skips the Unity jobs with a notice when it is absent or not a `.ulf`.
- The earlier `request-activation-file.yml` workflow was removed (its route does not work for Personal). An optional appendix in `docs/SETUP_TH.md` keeps the CI secret steps for anyone with a licence that does issue a `.ulf`.

## Design change: stage campaign with fixed roads (after M1)

The maze/wall mechanic and its pathfinding were replaced by fixed enemy roads plus predefined build pads
(see [GAME_DESIGN.md](GAME_DESIGN.md)). Verification status of that change:

- WORKS license-free: `dotnet test tools/dotnet-tests/Core.Tests` (stage validation, slot occupancy, upgrade, swap refund, sell, path following, campaign progression and saving format, headless balance sim of all stages), `dotnet run --project tools/gen-data check`, `tools/compile-check`.
- NOT verified without a Unity licence: the new scene content built at runtime (road mesh, pads, stage-select UI, scroll view), PlayMode tests (`BootSceneSmokeTests`) and the Android build.
  Expect a fix-up round from the owner's first local run (`tools\build-android.bat`, summary in `Builds\logs\latest-summary.txt`).
- `tools/build-android.bat` / `.ps1` and the editor build menu are unchanged by this refactor.

## Design change: flat 2D board (after the stage campaign)

The board is now a flat top-down 2D map (fixed top-down camera, no terrain relief or board shadows); towers and enemies stay 3D.
Geometry of the flat shapes is covered by license-free-compilable EditMode tests (`FlatMeshBuilderTests`, `CameraFitTests` top-down case);
the rendering itself (colours, layering, unlit double-sided materials, hp bar placement) is NOT verified without a Unity licence and is
the first thing to look at on the owner's next local run. `tools/build-android.bat` / `.ps1` are untouched.

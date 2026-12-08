# Iron Perimeter

Portrait-first (landscape supported) mobile tower defense with a modern-military theme: a flat top-down 2D board with 3D towers and enemies.
Clear a campaign of stages: enemies follow a fixed road, you build, upgrade, swap and sell towers on predefined pads.

- Engine: Unity 6.3 LTS (6000.3.30f1), URP mobile, C#
- Platform: Android only (for now); min API 26, ARM64, IL2CPP
- Built entirely by AI agents; the owner is a solo developer with zero budget

## Status

M0 pipeline spike (scaffold, license-free test harness, CI) and a playable campaign prototype: 6 stages with different roads and
pad layouts, stage select with stars and unlocks saved locally, three towers with 3 upgrade levels, change-type (70% refund) and sell,
three enemy types, waves, economy, touch UI in portrait and landscape. Game design: [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md).
See [docs/PIPELINE.md](docs/PIPELINE.md) for what works and what is blocked, and
[docs/SETUP_TH.md](docs/SETUP_TH.md) (Thai) for the local Windows build guide (`tools/build-android.bat` produces the debug APK).

## Quick checks (no Unity license needed)

```bash
python3 tools/gen_meta.py --check
python3 tools/check_unity_version.py
dotnet test tools/dotnet-tests/Core.Tests
```

## For AI agents

Read [AGENTS.md](AGENTS.md) first (Unity API pitfalls, architecture rules, how to build/test).
Third-party assets must be listed in [ASSET_LICENSES.md](ASSET_LICENSES.md).

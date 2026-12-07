# Iron Perimeter

Portrait-first (landscape supported) 3D mobile tower defense with a modern-military theme.
Build towers and walls to shape the enemy path (maze building) and clear stage-based campaign levels.

- Engine: Unity 6.3 LTS (6000.3.30f1), URP mobile, C#
- Platform: Android only (for now); min API 26, ARM64, IL2CPP
- Built entirely by AI agents; the owner is a solo developer with zero budget

## Status

M0 pipeline spike (scaffold, license-free test harness, CI) and M1 playable prototype (one map, three towers, three enemies,
maze-building with path-block validation, waves, economy, touch UI in portrait and landscape).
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

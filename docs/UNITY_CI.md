# Unity in GitHub Actions (Claude, 2026-10-24)

Goal: compile `UnityLayer/` + `Map/` and run EditMode tests in a real Unity 6 editor without owning a Mac/PC.

## What runs today
| Job | Needs | Proves |
|---|---|---|
| `core-tests` (existing) | nothing | pure-C# core compiles, 47 tests pass |
| `unity-ci / map-check` | nothing | `tools/check_map.py`: every location id the persona cards use exists on the map, no overlaps, chunk ids = formula, buildings >= 15 m from the river bank. Data consistency only, NOT a Unity result |
| `unity-ci / unity-editmode` | 3 repo secrets (below) | Unity 6.3 compiles all asmdefs, runs EditMode tests incl. `MapSceneTests` (builds `Assets/Scenes/Blockout.unity` from the JSON; scene uploaded as artifact) |

Without the secrets the Unity job prints a warning and a "NOT RUN" summary. It never reports a pass.

## One-time license step (needs a desktop, one hour is enough)
Game-ci Personal activation ([docs](https://game.ci/docs/github/activation/)): on any Windows/Mac/Linux machine (a rented cloud Mac/PC works), install Unity Hub, sign in with the owner's Unity ID, Preferences > Licenses > Add > "Get a free personal license", then copy the `.ulf` file
(Mac `/Library/Application Support/Unity/Unity_lic.ulf`, Windows `C:\ProgramData\Unity\Unity_lic.ulf`, Linux `~/.local/share/unity3d/Unity/Unity_lic.ulf`).
Repo Settings > Secrets and variables > Actions: `UNITY_LICENSE` (the whole .ulf text), `UNITY_EMAIL`, `UNITY_PASSWORD`.
Never paste these into a chat. A license is tied to the account; treat the three secrets like passwords.

## UNVERIFIED (written without Unity available)
- Docker image for `6000.3.27f1` (game-ci tag `ubuntu-6000.3.27f1-base-<n>`): Docker Hub listing showed android tags for it; base tag not confirmed.
- That a Personal `.ulf` still activates Unity 6.3 in CI (the game-ci page says nothing about Unity 6).
- `Packages/manifest.json` versions (test-framework 1.5.1, ugui 2.0.0) and a `ProjectVersion.txt` without the revision hash.
- `Valley.Map` scripts and `MapSceneTests` have never been compiled by Unity.
- iOS build: not set up. Needs a macOS runner (billed per minute, check the Billing page) and an Apple signing setup.

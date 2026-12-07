# Unity Build Automation setup (Claude, 2026-11-25)

Everything is merged into one repo (`valley-matrix`). Unity project = folder `UnityProject/`.
**UNVERIFIED:** nothing here has been run in Unity. The first cloud build will show the real errors; send them back and they get fixed.

## Target settings (cloud.unity.com > DevOps > Build automation > Configurations > New)
| Field | Value |
|---|---|
| Branch | `main` (after this PR is merged) |
| Project subfolder path | `UnityProject` |
| Unity version | auto-detect (`ProjectSettings/ProjectVersion.txt` = 6000.3.27f1); if the dropdown lacks it, pick the closest Unity 6.3 and change the txt to match |
| Platform | iOS, builder OS macOS |
| Pre-export method (iOS) | `Valley.EditorTools.ValleyBuild.PrepareForCloud` |
| Env vars (optional) | `VALLEY_BUNDLE_ID` (default `com.valleymatrix.game`), `VALLEY_TEAM_ID`, `VALLEY_BUILD_NUMBER` |
| Credentials | Apple Developer account: signing certificate (.p12) + provisioning profile for the bundle id |

`PrepareForCloud` builds the map scene (`Assets/Scenes/ValleyTest.unity`, via `ValleyMapBuilder`) if it is missing, adds it to Build Settings and sets iOS player settings. The scene is generated, not committed.

## Known gaps
- No `.meta` files in git. Unity regenerates them on import; if the first build complains, open the project once locally and commit them.
- Only `ProjectVersion.txt` + `Packages/manifest.json` exist in `ProjectSettings/`; Unity fills the rest with defaults. Active Input Handling cannot be set from code in a cloud build, so `FollowCamera` mouse/keyboard controls stay off there (touch game, not blocking).
- TextMeshPro ships inside `com.unity.ugui 2.0.0`; the TMP Essential Resources (default font) may need importing once, otherwise the UI toasts log errors.
- Art: placeholders everywhere `Assets/Art` has no model. See `docs/MAP_FULL_BUILD.md` and `Assets/Generated/MapBuildReport.md` after a build.
- Free Personal plan may not include Build Automation minutes/macOS builders: check the dashboard billing page.

## Branches merged into this integration (2026-11-25)
`claude/map-assets-grok` (UI clarity packet, full map builder, textures; includes #8-#11), `claude/bar-and-town-spec`, `claude/unity-ci-map`, `grok/world-art`.
Conflict choices: `OutputGate` kept main's stricter version (the bar branch's "strict-only" beer words are NOT applied: beer/drunk/alcohol stay refused outside the confirmed-adult mature tier); `map_v3_4.json` kept the newer one with `bar`; `tools/world/make_terrain.py` kept Claude's complete v3.4d (Grok's copy on `grok/world-art` was an empty placeholder to be assembled from `_parts`; do not run `assemble_terrain.sh` or it overwrites the full file).

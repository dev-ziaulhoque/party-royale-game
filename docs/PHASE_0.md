# Phase 0: Setup

Date: 2026-11-30 · Status: **BLOCKED on human steps** (Unity not installed, disk nearly full). Scaffolding is written; compile, tests and Android build are **not yet run**.

## What was built
- Folder layout `Assets/_Project/{Scripts/{Core,MiniGames,Players,UI,Net,Backend,Editor},Config,Prefabs,Scenes,Art,Audio,Tests/EditMode}` (`.gitkeep` in empty folders).
- `.gitignore` (Unity, IDE, build output, secrets: `google-services.json`, `*.keystore`, `*.jks`, `Secrets/*.json`).
- `.gitattributes`: Unity YAML as text, LFS for png/jpg/jpeg/psd/wav/ogg/mp3/fbx/ttf/otf.
- `Scripts/Editor/ProjectSetup.cs`: menu **PartyRoyale/Build/Apply Player Settings**. Sets company/product/app id placeholders, portrait only, IL2CPP, ARM64, minSdk 25, targetSdk 36.
- `Scripts/Editor/BuildTools.cs`: `BuildTools.BuildAndroid` for batchmode (`-buildFormat apk|aab`, `-outputPath`), menus **Create Bootstrap Scene**, **Android APK (dev)**, **Android AAB**. Creates `Scenes/Bootstrap.unity` from code if missing. Exits with code 1 on failure in batchmode.
- Assemblies: `PartyRoyale.Core`, `PartyRoyale.Editor` (Editor only), `PartyRoyale.Tests.EditMode` (NUnit, `UNITY_INCLUDE_TESTS`).
- `Core/GameInfo.cs` + `Tests/EditMode/SetupTests.cs`: smoke test and a test that Player Settings apply correctly.

## Decisions (verified against docs, 2026-11-30)
- **minSdk 25**: Unity 6.3 supports "Android 7.1 (API level 25) and above" ([Unity 6.3 Android requirements](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility)). Lowest possible, to reach low-end phones.
- **targetSdk 36**: Google Play requires new apps and updates to target Android 16 (API 36) since 2026-08-31; the extension window closed 2026-11-01 ([Play target API requirements](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en)). Unity 6.3 docs state API 35 and 36 can be targeted.
- SDK levels are set by casting the int to `AndroidSdkVersions` rather than guessing enum member names.
- `BuildTools` lives in the global namespace (thin wrapper) so `-executeMethod BuildTools.BuildAndroid` matches the brief.
- Placeholders to change before release: `ProjectSetup.CompanyName`, `ProductName`, `ApplicationId` (`com.yourcompany.partyroyale`). The app id is permanent once published.
- Release signing is not configured; builds use Unity's debug keystore. Release keystore comes in Phase 8.

## Manual steps for the user (in order)
1. ~~Free disk space~~: 27 GB free as of 2026-11-30 (macOS released purgeable space). Keep at least 20 GB free.
2. ~~Install Git LFS~~: done by Claude (`git-lfs 3.8.1`, `git lfs install`).
3. ~~Install Unity Hub~~: done by Claude (`brew install --cask unity-hub`, Hub 4.0.2). **You** open Hub, sign in and activate a Personal license. Note: Hub 4.0 no longer installs editors from the command line; it points to the standalone Unity CLI (`curl -fsSL https://unity.com/install.sh | bash`), which Claude was not permitted to run. Install the editor from the Hub GUI instead.
4. In Hub → Installs → Install Editor → **Unity 6.3 LTS (6000.3.x)**, tick **Android Build Support** with **OpenJDK** and **Android SDK & NDK Tools**.
5. Hub → New project → template **Universal 2D** (2D URP), name `PartyRoyaleTemplate`, location `/Users/ziaulhqoue/game`. Hub cannot create a project inside this non-empty repo, so it goes next to it. Let it open once, then close Unity.
6. Tell Claude. Claude will move `Assets/`, `Packages/`, `ProjectSettings/` from `PartyRoyaleTemplate` into this repo (keeping `Assets/_Project`), then you open `/Users/ziaulhqoue/game/Party_royal_game` from Hub (Add → Add project from disk).

## How to run / test (after the steps above)
Unity binary on macOS: `/Applications/Unity/Hub/Editor/<6000.3.x>/Unity.app/Contents/MacOS/Unity`. Run from the repo root:

```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -logFile build/compile.log
```
```bash
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
```
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -buildTarget Android -executeMethod BuildTools.BuildAndroid -logFile build/android.log
```
Add `-buildFormat aab` for an app bundle. Single test: `-testFilter "PartyRoyale.Tests.SetupTests.GameInfo_MatchesBuildGuide"`. These commands are **not yet confirmed on this machine**; this section is updated once they run.

## Verification result
- Compile errors: not run (no Unity)
- EditMode tests: not run
- Android build: not run
- Acceptance (zero compile errors; empty scene builds to .apk/.aab): **not met yet**

## TRACEABILITY rows closed
None yet. T01 closes when the acceptance above is met.

## Known issues
- The code above is written against Unity 6 Editor APIs (`NamedBuildTarget`, `PlayerSettings.Android.*`, `BuildPipeline.BuildPlayer`) but has not been compiled. Expect to fix any compile errors in the first run.
- `SetupTests.ApplyPlayerSettings_*` writes ProjectSettings when it runs; this is intentional and idempotent.
- Unity docs now list 6.5–6.7. The brief fixes Unity 6.3 LTS; ask before moving to a newer version.

## Input needed for next phase
Finish manual steps 1–6, then Claude completes Phase 0 verification.

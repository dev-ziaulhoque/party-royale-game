# Phase 0: Setup

Date: 2026-11-30 · Status: **DONE** (acceptance met)

## What was built
- Unity **6000.3.29f1** (6.3 LTS, arm64) project from the **2D URP** template (`unity projects create --template 2d`), moved into the repo root. Template assets kept: `Assets/Settings` (URP asset, 2D renderer, volume profile, Input Actions) and `Assets/Scenes/SampleScene.unity`.
- Folder layout `Assets/_Project/{Scripts/{Core,MiniGames,Players,UI,Net,Backend,Editor},Config,Prefabs,Scenes,Art,Audio,Tests/EditMode}`.
- `.gitignore` (Unity, IDE incl. `.slnx`, build output, `.utmp/`, secrets: `google-services.json`, `*.keystore`, `*.jks`, `Secrets/*.json`) and `.gitattributes` (Unity YAML as text; LFS for png/jpg/jpeg/psd/wav/ogg/mp3/fbx/ttf/otf).
- `Scripts/Editor/ProjectSetup.cs` — menu **PartyRoyale/Build/Apply Player Settings**: company/product/app id placeholders, portrait only, IL2CPP, ARM64, minSdk 25, targetSdk 36.
- `Scripts/Editor/BuildTools.cs` — `BuildTools.BuildAndroid` for batchmode (`-buildFormat apk|aab`, `-outputPath`); menus **Create Bootstrap Scene**, **Android APK (dev)**, **Android AAB**. Creates `Assets/_Project/Scenes/Bootstrap.unity` from code if missing and sets it as the only build scene. Exits 1 on failure in batchmode.
- Assemblies: `PartyRoyale.Core`, `PartyRoyale.Editor` (Editor only), `PartyRoyale.Tests.EditMode`.
- `Core/GameInfo.cs`, `Tests/EditMode/SetupTests.cs` (2 tests).

## Environment set up by Claude on this Mac
- git-lfs 3.8.1 (`brew install git-lfs`, `git lfs install`).
- Unity Hub 4.0.2 (`brew install --cask unity-hub`). Hub 4.0 cannot install editors from the command line; it points to the standalone Unity CLI.
- Unity CLI 1.1.0 at `~/.unity/bin/unity` (official `unity.com/install.sh`, checksum-verified; it adds a PATH line to `~/.zshrc`).
- Editor + modules: Android Build Support, OpenJDK 17.0.21, Android SDK & NDK Tools (NDK r27c, build-tools 36.0.0, platforms 34–37, CMake 3.22.1). Unity uses its own SDK; Android Studio is not needed (the user removed it).
- User signed in (`unity auth login`); Unity Personal license activated with the user's consent to the Personal terms.
- Freed disk: deleted `~/Library/Developer/Xcode/DerivedData` (user approved).

## How to run / test
```bash
UNITY=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity
```
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -logFile build/compile.log
```
```bash
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
```
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -buildTarget Android -executeMethod BuildTools.BuildAndroid -logFile build/android.log
```
Add `-buildFormat aab` for an app bundle. Single test: `-testFilter "PartyRoyale.Tests.SetupTests.GameInfo_MatchesBuildGuide"`. To open in the Editor: `~/.unity/bin/unity open .` or Unity Hub → Add project from disk.

## Verification result (2026-11-30, all commands above, run on this Mac)
- Compile: exit 0, zero `error CS`, all three PartyRoyale assemblies built (31 s).
- EditMode tests: **2/2 passed**.
- Android build: **Succeeded** in 309 s → `build/PartyRoyale.apk`, 35.3 MB. `aapt2 dump badging`: package `com.yourcompany.partyroyale`, `targetSdkVersion 36`, `compileSdkVersion 36`, native code `arm64-v8a` only, label "Party Royale".
- Acceptance (zero compile errors; empty scene builds to .apk/.aab): **met**. AAB path is wired but was not built this phase.

## TRACEABILITY rows closed
T01.

## Decisions (verified against docs, 2026-11-30)
- **minSdk 25**: Unity 6.3 supports Android 7.1 (API 25) and above ([Unity 6.3 Android requirements](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/introducing/requirements-and-compatibility)). Lowest possible, to reach low-end phones.
- **targetSdk 36**: Google Play requires new apps and updates to target Android 16 (API 36) since 2026-08-31 ([Play target API requirements](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en)).
- SDK levels are set by casting the int to `AndroidSdkVersions`, not by guessing enum member names.
- `BuildTools` is a global-namespace wrapper so `-executeMethod BuildTools.BuildAndroid` matches the brief.
- Placeholders to change before release: `ProjectSetup.CompanyName`, `ProductName`, `ApplicationId` (`com.yourcompany.partyroyale`). The app id is permanent once published.
- Release signing not configured; builds use Unity's debug keystore. Release keystore comes in Phase 8.

## Known issues / notes for later phases
- **Input System only**: the template sets `activeInputHandler: 1` (new Input System, package `com.unity.inputsystem` 1.20.1). The Build Guide's `PlayerController` sample uses legacy `Input.*`, which will not work. Phase 2 steering must use the Input System.
- `BuildSummary.totalSize` logs 736 MB (uncompressed content); the real APK on disk is 35.3 MB. Use the file size for the Phase 8 size report.
- `SetupTests.ApplyPlayerSettings_*` writes ProjectSettings when it runs; intentional and idempotent.
- Template also includes `com.unity.visualscripting`, `com.unity.collab-proxy`, `com.unity.multiplayer.center` and `com.unity.pipeline`. Not removed yet; Phase 8 size pass can trim unused packages.
- Disk on this Mac is tight (16 GB free after the build). Keep an eye on it before big builds.
- Unity docs now list 6.5–6.7. The brief fixes 6.3 LTS; ask before upgrading.

## Manual steps for the user
- None required to continue. Optional: run the APK on a phone or emulator later (device testing is Phase 8 per CLAUDE.md).
- Before release: choose the real company name and application id.

## Input needed for next phase
Go-ahead for Phase 1 (core logic and services).

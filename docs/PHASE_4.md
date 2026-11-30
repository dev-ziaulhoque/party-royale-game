# Phase 4: UI and offline progression

Date: 2026-11-30 · Status: **DONE** (acceptance met)

## What was built
| Area | Files | What it does |
| --- | --- | --- |
| Composition root | `UI/GameApp.cs` | Creates the services on one save file (`LocalEconomyService` = economy + settings + friends), `Localization`, wires `MatchController` and `ScreenManager`. Flow: Home → Mode → (Room) → Match → Results → Home / Play again. Sets 60 fps target, applies Sound and Show FPS. |
| Navigation | `UI/ScreenManager.cs`, `UI/UIScreen.cs` | One screen at a time; bottom nav (Home, Shop, Pass, Friends, Settings) only on those five; Android back / Escape. |
| 9 screens | `UI/Screens/{Home,Mode,Room,Match,Results,Shop,Pass,Friends,Settings}Screen.cs` | Prototype layout and copy. Each has a static `Build` (layout, used by the editor builder) and runtime refresh. No game rules in UI; every change goes through `IEconomyService` / `ISettingsService` / `IFriendsService`. |
| Widgets | `UI/UiKit.cs`, `UI/UiTheme.cs`, `UI/Screens/ScreenBuild.cs`, `UI/SafeArea.cs`, `UI/Toast.cs`, `UI/FpsCounter.cs`, `UI/MatchHudBuilder.cs` | uGUI + TextMeshPro kit in the prototype style (sizes in prototype px × 3 on a 1080-wide canvas), safe-area root, top toast (2 s), FPS label, TMP match HUD. |
| Core additions | `Core/Economy/PlayerServices.cs`, `LocalEconomyService.cs`, `SaveData.cs`, `EconomyConfig.cs` | `ISettingsService`, `IFriendsService` (+ friend code generated once, added codes stored as pending), `SeasonClock`, season banner config (`seasonEndDate`, featured game). |
| Match changes | `MiniGames/MatchController.cs`, `MiniGames/MatchHud.cs` | HUD uses TMP and has Quit. Controller: `Configure` (shared services), `Abort` (quit, no rewards), `HideGames`, `showFinalPanel` off in the main game (Results screen instead), `QuitRequested`. |
| Editor | `Editor/UiBuilder.cs`, `Editor/MatchSceneBuilder.cs`, `Editor/BuildHelpers.cs`, `Editor/BuildTools.cs` | **PartyRoyale/Build/Import TMP Essentials** and **PartyRoyale/Build/UI** → `Scenes/Main.unity` (UI + match world + GameApp) set as the only build scene. Match test scenes now use the TMP HUD. Rounded 9-slice sprite generated. |
| Assets | `Assets/TextMesh Pro/` (imported from the ugui package), `Config/UiTheme.asset`, `Art/Generated/rounded.png`, 92 new localization keys | |

## Screen details
- **Home**: avatar in your skin colour, "You", level + XP bar, coins, gems; season banner (Season 1, featured Bazar rush, "Ends in N days" from `EconomyConfig.seasonEndDate`); Play; 7-day daily reward strip + Claim; 3 daily quests with progress and claim; "Ad +50" (demo 3 s ad, daily cap 5).
- **Mode**: Solo (starts at once), Duo, Squad, Custom room.
- **Room**: room code `BD-####`, Facebook / Messenger / WhatsApp buttons (stub: log + toast), Copy link (copies `https://partyroyale.app/j/<code>`), Custom: round chips + team size 1/2/4, player slots (you as Host + waiting seats), "Empty seats are filled with bots", Start match (pinned at the bottom; body scrolls).
- **Match**: game world + HUD (Quit, round, stat, timer, Boost, intro 3-2-1, round results).
- **Results**: Victory / Place #n (team wording in team modes), rewards (+coins, +XP, +gems) paid once via `SubmitMatchResult`, leaderboard (your row gold; teams with members), Challenge a friend (only after a win; stub), Home / Play again. Level-up toast.
- **Shop**: Skins / Trails / Gems tabs; 2-column grid; tap to buy (auto-equips) or equip; gem packs show "Soon" until Phase 7.
- **Season pass**: level and XP, Unlock · 50 gems / Premium on, 8 tiers × Free/Premium with Claimed / Level n / Premium states.
- **Friends**: your code (copy), Share profile (stub), add by 6-character code (validated), list of pending codes.
- **Settings**: Sound, Language (English; Bangla shows "arrives after font testing"), Graphics Low/Med/High, Steering 1-10, Show FPS, Reset progress (tap twice).

## How to run / test
```bash
UNITY=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity
```
One-time on a fresh clone if `Assets/TextMesh Pro` is missing (no `-quit`: the editor exits itself when the async import ends):
```bash
"$UNITY" -batchmode -nographics -projectPath . -executeMethod PartyRoyale.Editor.UiBuilder.ImportTmpEssentials -logFile build/compile.log
```
Rebuild the game scene, then the match test scenes:
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod PartyRoyale.Editor.UiBuilder.BuildMain -logFile build/compile.log
```
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod PartyRoyale.Editor.MatchSceneBuilder.BuildAll -logFile build/compile.log
```
Tests (PlayMode without `-nographics` also writes `build/ui_*.png` screenshots of every screen):
```bash
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
```
```bash
"$UNITY" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults build/playmode.xml -logFile build/playmode.log
```
Play: open `Assets/_Project/Scenes/Main.unity`, press Play (use the Game view's Simulator tab for a phone frame). The save file is `Application.persistentDataPath/partyroyale_save.json`; tests use a temporary file via `GameApp.SavePathOverride`.

## Verification result (2026-11-30, this Mac)
- Compile: zero `error CS`; Main and the four match scenes rebuilt.
- EditMode: **85/85 passed** (new `PlayerServicesTests`: season days, friend code kept, add-friend rules, settings event/persistence, old-save repair).
- PlayMode: **5/5 passed**.
  - `HomeToResults_RewardsPaid_ProgressSurvivesRestart`: Claim daily (300→350), buy Lal in Shop (→150, equipped), Settings FPS on + sensitivity 8, Home → Play → Solo → full match → Results with rewards paid exactly once, Home; then **scene reload with the same save**: coins, XP, skin, daily claimed, quest progress, FPS and sensitivity all kept.
  - `Rooms_DuoAndCustom_Options`: Duo room (2 slots, invite stub toast), Custom room (Bazar only, teams of 4) starts a 1-round team match; Quit returns Home with no rewards.
  - `Screens_AllNine_RenderAndScreenshot` + the Phase 3 match tests.
- Screenshots of all 9 screens checked by eye at 1080×1920; fixed Room overflow (now scrolls with a pinned Start), Results showing the game world behind, stretched shop dots and slider handle, low-contrast chips.
- Android build: **Succeeded**, `build/PartyRoyale.apk` 36.7 MB with `Main.unity`.
- Acceptance (offline game playable Home → Results; progress saves and survives restart): **met**.

## TRACEABILITY rows closed
T09 (modes: logic, flow and Mode/Room UI), T10 (9 screens, nav, toasts, safe area), T12 (save survives restart), G08 (season banner and countdown). T11 (settings) UI and persistence are done; it stays open for the Phase 8 performance side (30/60 fps option, full quality tiers). T24 (challenge button) exists as a stub; it stays open for Phase 6.

## Deviations and decisions
- **One game scene** (`Main.unity`) holds UI and the match world; mini-game roots are hidden outside matches. Match test scenes remain for quick mini-game checks.
- **Layout from code**: each screen's `static Build` is called by the editor builder (scene saved with all references); dynamic rows (days, quests, shop cells, tiers, slots, results, friends) are created at runtime with the same `UiKit`.
- **Touch targets**: every interactive element is at least 44 prototype px (132 canvas units on the 1080 reference). Canvas scales by width (360 px phone = ×3).
- **One primary (jade) button per screen**: Home Play, Room Start match, Results Play again. Other actions use secondary styles.
- **Font**: TMP LiberationSans SDF (from TMP Essentials). Prototype fonts (Baloo Da 2 / Hind Siliguri) and icons are not added yet; simple shapes stand in for icons.
- **Daily ad** is still the prototype's 3-second demo granting +50 through the service (cap 5/day). Phase 7 replaces it with AdMob.
- **Gem packs** are listed but disabled ("Soon"); the prototype gave gems for free, which we do not do.
- **Friends** are local pending codes until Phase 6 accounts; invites, share profile and challenge are stubs that log and toast.
- **Bangla** button shows a toast and stays on English (rule 7).
- **Settings → Reset** keeps settings (decided in Phase 1).
- **Quit** leaves a match with no rewards (prototype behaviour).
- **Player name** is "You" until accounts exist (Phase 6).

## Docs/API checked
- ugui 2.0 (installed source): `TMP_Text.textWrappingMode`, `TextWrappingModes`, `TMP_InputField.textViewport/textComponent/placeholder/characterValidation/fontAsset`, `TMP Essential Resources.unitypackage` location, `AssetDatabase.importPackageCompleted` for the async import.
- Input System 1.20.1: `Keyboard.current.escapeKey` for Android back.

## Known issues
- The Licensing log line "Access token is unavailable" appears in some batch runs; builds and tests are unaffected. If it persists, sign in again with `~/.unity/bin/unity auth login`.
- No sound yet (Phase 8): the Sound toggle mutes `AudioListener` so it will work once sounds exist.
- Graphics quality only affects particles so far (Phase 8 adds more).
- Prototype's simulated friends joining the room are not reproduced (real joining is Phase 5/6).

## Manual steps for the user
- Optional: play `Main.unity` in the editor with the Simulator view and check feel/readability.
- When you have a domain, replace `RoomScreen.linkDomain` (`partyroyale.app` placeholder) — Phase 6 wires real App Links.

## Input needed for next phase
Phase 5 (Photon Fusion 2) needs from you before starting: a Photon account and a **Fusion App ID**. Go-ahead for Phase 5.

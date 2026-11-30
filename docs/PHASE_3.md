# Phase 3: Race, Bazar, match flow

Date: 2026-11-30 · Status: **DONE** (acceptance met)

## What was built
| Area | Files | What it does |
| --- | --- | --- |
| Race rules | `Core/MiniGames/RaceSim.cs`, `Core/Config/RaceConfig.cs` | Port of prototype `mkRace`: goal 118, 24 s, base speed 5, boost ×1.7 (1.6 s, cooldown 3.5), pothole/puddle slow ×0.45 for 1 s, cow stop 1 s, obstacles every 7–12 units from 16, lane 0.1–0.9. Standings: farthest first. |
| Bazar rules | `Core/MiniGames/BazarSim.cs`, `Core/Config/BazarConfig.cs` | Port of `mkBazar`: 13 items on the field, 9 s life, hilsa +3, mango +1, rotten −2 (score ≥ 0), 28 s, speed cap 3.6 (6.5 boosting), boost 1.8 s. Standings: score, then items collected, then seat. |
| Bots | `Core/MiniGames/BotBrain.cs` | Added `RaceTick` (random slow/stop mishaps, random boosts) and `BazarTarget` (best good item by distance − value×10, retarget every 0.5 s). Arena logic unchanged. |
| Views | `MiniGames/RaceGame.cs`, `RaceRickshawView.cs`, `RaceObstacleView.cs`, `BazarGame.cs`, `BazarItemView.cs` | Race: scrolling road, lane dashes, obstacles, checkered finish, your rickshaw with boost flame and "Stuck!", progress bar with every player. Bazar: striped market, pooled items with blink before expiry, players with boost ghost, score pops, top-3 line. |
| Mini-game base | `MiniGames/MiniGame.cs` | Now `Begin` (set up, drawn, not moving) → `Play` → `Finished`. Shared fields (`localController`, `particles`, `pixelsPerUnit`, `maxTicksPerFrame`), `MiniGameOptions` (sensitivity, quality, trail, localization, team colours), `ItemsCollectedBy`, 60 Hz `RunTicks` helper. |
| Match flow | `MiniGames/MatchController.cs`, `MiniGames/MatchHud.cs` | Runs `MatchFlow`: Intro (round label, name, tip, 3-2-1-Go! over 3.4 s) → Playing → RoundEnd overlay (rank, name, +points · total, "Next round"/"Final results") → Final (individual or team list, Victory / Place #n, Play again). Custom mode uses the round list and team size. Produces a `MatchSummary` (placement, round wins, items, rounds) with `ToResultInput()` for the economy. |
| Editor | `Editor/MatchSceneBuilder.cs` (replaces Phase 2's `ArenaSceneBuilder`) | Menus **PartyRoyale/Build/Match Scene**, **Arena Scene**, **Race Scene**, **Bazar Scene**, **All Match Scenes**. Generates prefabs in `Prefabs/{Arena,Race,Bazar}` and scenes `Scenes/{Match,Arena,Race,Bazar}.unity`. All scenes share one layout; Arena/Race/Bazar are Custom single-round matches. |
| Removed | `ArenaSceneBootstrap`, `ArenaDebugHud`, `ArenaSceneBuilder` | Replaced by `MatchController`, `MatchHud`, `MatchSceneBuilder`. |
| Config | `RaceConfig.asset`, `BazarConfig.asset`, `MatchConfig.introSeconds/goSeconds`, 16 new localization keys | Created/merged by Create Default Configs (existing values untouched). |

## How to run / test
```bash
UNITY=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity
```
Rebuild all match scenes and prefabs:
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod PartyRoyale.Editor.MatchSceneBuilder.BuildAll -logFile build/compile.log
```
```bash
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
```
PlayMode (full 3-round match + single Arena round; without `-nographics` it saves `build/match_round*_*.png`):
```bash
"$UNITY" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults build/playmode.xml -logFile build/playmode.log
```
Play it yourself: open `Assets/_Project/Scenes/Match.unity` and press Play. Mouse = steer (Race: left/right picks the lane), Space or the Boost button = boost, tap "Next round" between rounds. `Arena`, `Race` and `Bazar` scenes play one round each. To try teams, select `MatchController` and set `mode` (Duo/Squad) or Custom with `customTeamSize` and `customRounds`.

### Tuning
Same as Arena: edit `RaceConfig.asset` / `BazarConfig.asset` in the Inspector. Race: speeds/durations in units and seconds, chances per second. Bazar: movement per 60 Hz tick (prototype per-frame), times and chances per second. Intro timing is in `MatchConfig.asset`.

## Verification result (2026-11-30, this Mac)
- Compile: exit 0, zero `error CS`; all four scenes built.
- EditMode: **80/80 passed** (new: 9 `RaceSimTests`, 8 `BazarSimTests`).
- PlayMode: **2/2 passed**.
  - `FullMatch_ThreeRounds_EightPlayers_EndsWithFinalStandings`: Match.unity played Arena → Race → Bazar with 1 local + 7 labelled bots, round overlays advanced, final standings and summary produced; total points = 3 × 39 = 117.
  - `ArenaScene_SingleRound_CompletesWithStandings`: one-round custom match ends in Final.
- Screenshots (9:16) checked by eye: Race road, obstacles, rickshaw and progress bar; Bazar stripes, hilsa/mango/rotten items, players, top-3 line.
- Acceptance (full 3-round offline match, 8 players = 1 human + 7 bots, ends with final standings; standings tests for Race and Bazar): **met**.

## TRACEABILITY rows closed
T06, T07, T08. T09 (modes) is now wired into the match flow (team size, custom round list, team final standings) but stays open until the Phase 4 Mode/Room UI.

## Deviations and decisions
- **Obstacles hit every human player**, not only seat 0 (prototype had one human). Bots keep the prototype's random mishaps instead of obstacles.
- **Only your rickshaw is drawn on the road**; others are on the progress bar (prototype look).
- **Round result needs a tap** ("Next round"), as in the prototype. `MatchController.autoAdvanceSeconds` (default −1 = wait) is used by tests.
- **Rewards are not paid yet.** `MatchController` produces a `MatchSummary`; the Phase 4 Results screen will call `IEconomyService.SubmitMatchResult(summary.ToResultInput())`.
- **Standalone mini-game scenes are Custom one-round matches** (one code path for everything).
- Single-round scenes use Custom mode with team size 1.

## Docs/API checked
No new packages. Reused Input System 1.20.1 and URP 17.3 APIs verified in Phase 2.

## Known issues
- In the PlayMode run the idle local player finished last; expected, since nobody steers. Feel still needs human playtesting.
- Bazar bots crowd the same good items, so rotten items pile up late in a round (same as the prototype's bot logic).
- The debug-grade HUD uses legacy `Text`; Phase 4 replaces it with TextMeshPro screens.
- Sounds are not played yet (Phase 8); sims expose events for them.
- Android build not re-run this phase.

## Manual steps for the user
- Optional: play `Match.unity` a few times and note anything that feels off versus the prototype.

## Input needed for next phase
Go-ahead for Phase 4 (all 9 screens, UI flow, offline progression).

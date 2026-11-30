# Phase 1: Core logic and services

Date: 2026-11-30 · Status: **DONE** (acceptance met)

## What was built
All plain C# under `Assets/_Project/Scripts/Core` (assembly `PartyRoyale.Core`), no scenes or visuals.

| Area | Files | What it does |
| --- | --- | --- |
| Config | `Config/EconomyConfig.cs`, `ScoringConfig.cs`, `MatchConfig.cs`, `GameConfigs.cs`, `ConfigTypes.cs` | ScriptableObjects holding every number from the prototype. `GameConfigs` points at all of them. |
| Config assets | `Assets/_Project/Config/*.asset` | Created from code by **PartyRoyale/Build/Create Default Configs** (`ConfigAssetBuilder`). Never overwrites existing assets. |
| Scoring | `Scoring/MatchScoreboard.cs` | Round points 10/8/6/5/4/3/2/1, individual and team ranking, tie-breaks, placement. |
| Match | `Match/MatchSettings.cs`, `MatchFlow.cs`, `PlayerInfo.cs`, `Codes.cs` | Modes and team sizes, custom round list, state machine `Lobby → Intro → Playing → RoundEnd → Final`, offline roster (seat 0 local, 7 bots flagged `IsBot`), room code `BD-####`, 6-char friend code. |
| Economy | `Economy/IEconomyService.cs`, `LocalEconomyService.cs`, `EconomyRules.cs`, `SaveData.cs`, `Persistence.cs` | Async-ready economy interface; offline implementation with JSON save; pure reward formulas. |
| Localization | `Localization/Localization.cs`, `LocalizationTable.cs` | `ILocalization` + English string table (prototype `TR.en`, quest titles, mini-game names). |

## Prototype rules ported (source: `reference/index.html`)
- **Round points** `PTS`: rank r gets `rankPoints[r]`; `lastRank` stored per player.
- **Individual order** (`finishMatch`): points desc, then last-round rank asc, then player index (stable sort like JS `Array.sort`).
- **Teams**: team = index / teamSize; sum of points desc, then best member last-round rank asc, then team index. Placement in team modes = team's place.
- **Match reward**: coins = `[160,110,80,60,45,30,20,10][place-1]` + 10 × rounds won; XP = max(25, 65 − 6 × (place−1)); +2 gems for 1st. 100 XP per level, level = floor(xp/100)+1.
- **New player** (`DEF`): 300 coins, 60 gems, 40 XP, skin Nila, trail None.
- **Daily** `[50,60,80,100,120,150,300]` cycling; **quests** play 1 match (60), win 1 round (80), collect 10 items (100); **ad** +50 coins.
- **Shop**: skin/trail prices as prototype; buying auto-equips; equip only owned items.
- **Pass**: 8 tiers, tier n at level n, premium track needs premium (50 gems); pass items are added to inventory, not equipped.
- **Modes**: Solo 1, Duo 2, Squad 4, Custom default 2 (1/2/4 allowed); room slots Duo 2, Squad/Custom 4; custom rounds any non-empty subset in canonical order.

## How to run / test
```bash
UNITY=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity
```
```bash
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
```
Regenerate missing config assets (existing ones are kept):
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod PartyRoyale.Editor.ConfigAssetBuilder.CreateDefaults -logFile build/compile.log
```

### Tuning values
Open `Assets/_Project/Config/EconomyConfig.asset` (or `ScoringConfig`, `MatchConfig`) in the Inspector and edit. Field defaults in the C# classes are the prototype values; changing the C# defaults does **not** update an existing asset. To reset an asset to prototype values, delete it and run Create Default Configs.

## Verification result (2026-11-30, this Mac)
- Compile: exit 0, zero `error CS`.
- Config assets created; spot-checked serialized values (`matchPlacementCoins`, `dailyRewards`) match the prototype.
- EditMode tests: **51/51 passed** (after the quest reset change) (`ScoringTests`, `MatchFlowTests`, `EconomyTests`, `SetupTests`).
- Acceptance (tests cover scoring, tie-break, rewards, pass and shop rules against prototype numbers): **met**.

## TRACEABILITY rows closed
T02, T03, T04, G09. T09 (modes) logic is done here; its UI is Phase 4, so the row stays open.

## Deviations and decisions
- **Daily reward once per local calendar day.** The prototype only blocked a second claim per app session. Missed days do not reset the cycle (prototype has no reset either).
- **Rewarded ads capped at 5 per day** (Build Guide section 4/10); the prototype had no cap.
- **Quest progress is applied at match end** through `SubmitMatchResult` (rounds won, items), not after each round as in the prototype. Quitting mid-match therefore earns no quest progress. This matches the server model (Build Guide section 9).
- **Quests reset daily (user decision, 2026-11-30).** Quest progress and claims start from zero each local calendar day; the prototype's quests were one-time. Lifetime stats (`LifetimeMatchesPlayed`, `LifetimeRoundsWon`, `LifetimeItemsCollected`) are kept separately and never reset. `EconomyConfig.questsResetDaily` (default true) switches back to one-time quests.
- **Reset keeps settings** (sound, language, quality, sensitivity, FPS); the prototype reset them too.
- **Team tie-break** uses the best member's **last-round** rank (prototype). The Build Guide says "best individual rank"; read as the same thing.
- **`IEconomyService` writes are `Task`-based** so the Firebase version (Phase 6) can drop in without changing callers. Reads are synchronous from the last known state.
- **Settings live in the same save file** as the profile (prototype did the same). `LocalEconomyService.Settings` + `SaveSettings()` is a temporary home; Phase 4 may move them behind a settings service.
- **Save file**: `Application.persistentDataPath/partyroyale_save.json`, written via temp file + replace. A corrupt file starts a fresh profile (keeps settings if readable).
- **Bangla**: `Language.Bangla` exists for the settings toggle, but `Localization.BanglaEnabled = false`, so every language resolves to English. Prototype Bangla strings are not in the table.
- **Not ported (later phases)**: gem pack purchase (prototype demo adds gems for free; real flow is Phase 7 IAP), friend list (Phase 6), `MiniGame` base class (Phase 2).

## Docs/API checked
Only Unity built-ins: `ScriptableObject`, `JsonUtility`, `AssetDatabase`, `Application.persistentDataPath`. No third-party packages.

## Known issues
- `LocalEconomyService` trusts `MatchResultInput` beyond basic sanity checks; real anti-cheat is server-side in Phase 6.

## Manual steps for the user
None.

## Input needed for next phase
Go-ahead for Phase 2 (Arena knockout).

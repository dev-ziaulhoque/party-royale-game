# Phase 2: Arena knockout

Date: 2026-11-30 · Status: **DONE** (acceptance met)

## What was built
| Area | Files | What it does |
| --- | --- | --- |
| Rules (plain C#) | `Core/MiniGames/ArenaSim.cs`, `Core/MiniGames/BotBrain.cs`, `Core/Config/ArenaConfig.cs` | Tick-for-tick port of prototype `mkArena`: steering, damping, dash, collisions with dash knockback, shrinking platform, elimination, rickshaw hazard, standings. Bots: prototype behaviour. No allocations per step. |
| Mini-game base | `MiniGames/MiniGame.cs` | Abstract MonoBehaviour: `Title`, `Tip`, `MaxTime`, `Elapsed`, `Begin(players, seed)`, `IsDone()`, `Standings()`, `GetStat`, `BoostCooldown01`, `Boost()`, `Stop()`, `Finished` event. Race and Bazar implement it in Phase 3. |
| Arena view | `MiniGames/ArenaGame.cs`, `ArenaPlayerView.cs`, `PlatformView.cs`, `RickshawView.cs`, `ParticlePool.cs`, `FieldSpace.cs`, `CameraFit.cs` | Runs the sim at 60 ticks/s, draws players (body, you/team ring, dash ghost), platform (edge turns red under radius 90), rickshaw warning line + label, then vehicle. Pooled particles for eliminations, dash hits and your trail. |
| Input | `Players/PlayerController.cs` | Input System: mouse steers by hovering, touch steers while pressed; presses in the bottom 16% (Boost button) are ignored. Space = Boost. |
| Debug HUD + scene | `MiniGames/ArenaDebugHud.cs`, `MiniGames/ArenaSceneBootstrap.cs` | Title, "Alive n/8", timer, Boost button with cooldown fill, round result panel with Play again. Bootstrap: 1 local + 7 bots, reads sensitivity, quality, skin and trail from the save. |
| Editor | `Editor/ArenaSceneBuilder.cs`, `Editor/BuildHelpers.cs` | Menu **PartyRoyale/Build/Arena Scene** generates `Art/Generated/circle.png` and `square.png`, prefabs `Prefabs/Arena/{Player,Bot,Platform,RickshawHazard}.prefab` and `Scenes/Arena.unity`. Re-running rebuilds prefabs and scene; configs are kept. |
| Assemblies | `PartyRoyale.Players`, `PartyRoyale.MiniGames`, `PartyRoyale.Tests.PlayMode` | New asmdefs; Editor asmdef now references them plus Input System and UI. |

## How to run / test
```bash
UNITY=/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity
```
Rebuild the scene and prefabs from code:
```bash
"$UNITY" -batchmode -nographics -quit -projectPath . -executeMethod PartyRoyale.Editor.ArenaSceneBuilder.Build -logFile build/compile.log
```
EditMode tests:
```bash
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
```
PlayMode test (plays a full round in the Arena scene; without `-nographics` it also saves `build/arena_shot.png`):
```bash
"$UNITY" -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults build/playmode.xml -logFile build/playmode.log
```
Play it yourself: open the project, open `Assets/_Project/Scenes/Arena.unity`, press Play. Move the mouse to steer, Space or the Boost button to dash. Use the Game view's Simulator tab to see a phone screen.

## How to tune (ArenaConfig asset)
Select `Assets/_Project/Config/ArenaConfig.asset` in the Project window and edit in the Inspector; changes apply on the next round. Units are prototype canvas pixels (field 340 × 470) and the sim runs 60 ticks/s, so "per tick" fields equal the prototype's per-frame values.

| Want to change | Field(s) |
| --- | --- |
| Round length, platform size and shrink | `maxTime`, `startRadius`, `shrinkPerSecond`, `minRadius`, `edgeMargin` |
| How fast/slippery players are | `playerAccelBase`, `playerAccelPerSensitivity` (× Settings sensitivity 1–10), `botAccel`, `damping` |
| Bumping | `collisionDistance`, `pushFactor` |
| Dash | `dashImpulse`, `dashCooldown`, `dashDuration`, `dashKnockbackMultiplier` |
| Bot difficulty | `botDashChancePerTick`, `botDashRange`, `botEdgeMargin`, `botDodgeBand`, `botDodgeOffset` |
| Rickshaw | `hazardInterval`, `hazardWarning`, `hazardSpeed`, `hazardHitHalfWidth/Height`, `hazardKnockSpeed`, lane spread fields |
| Effects | particle fields (counts, speeds, life, trail chances, `particleCap`) |

Round points still come from `ScoringConfig.rankPoints`. Field defaults in `ArenaConfig.cs` are the prototype values; to reset, delete the asset and run the Arena Scene (or Create Default Configs) menu.

## Verification result (2026-11-30, this Mac)
- Compile: exit 0, zero `error CS`; scene builder ran cleanly.
- EditMode tests: **63/63 passed** (12 new `ArenaSimTests`: prototype defaults, spawn ring, shrink rate and minimum, elimination time/event, dash impulse/cooldown, 2.6× knockback, rickshaw warning → drive → knock, standings rule, done conditions, bots skip teammates, bots return from the edge, full seeded round is deterministic).
- PlayMode test: **1/1 passed**. A full round in `Arena.unity` ended at t = 31.4 s and logged standings with points (`1. Tanvir (bot) +10 … 8. Nusrat (bot) +1`).
- Screenshot `build/arena_shot.png` (not committed) shows platform, 7 players and the rickshaw driving across.
- Acceptance (compile clean, tests pass, a round completes in the scene and prints standings, tuning documented): **met**.

## TRACEABILITY rows closed
T05.

## Deviations and decisions
- **Custom fixed-step simulation instead of Rigidbody2D.** The Build Guide sample uses Rigidbody2D; the brief requires plain C# logic, and the prototype's feel depends on per-frame damping (×0.9) and pixel units. A deterministic 60 Hz sim reproduces it exactly, is unit-testable, and suits host-authoritative networking in Phase 5.
- **Boost is applied at the start of the next tick** (the prototype applied it immediately on click). At most 16 ms later.
- **Max 3 ticks per rendered frame**, matching the prototype's 0.05 s frame cap; very slow devices slow the game rather than skip.
- **Input System**: mouse hover steering (as the prototype), touch steers only while a finger is down. The bottom 16% of the screen is reserved for the Boost button.
- **Visuals**: generated white circle/square sprites with URP `Sprite-Unlit-Default` (no 2D lights). Player initials and the background grid from the prototype are not drawn yet.
- **Debug HUD uses legacy `UnityEngine.UI.Text`** (built-in font). The real HUD with TextMeshPro is Phase 4.
- **"Bot" label**: the result panel marks bots with "(bot)"; in-arena labels come with the Phase 4 HUD.

## Docs/API checked
- Input System **1.20.1** (installed package source): `Pointer.current`, `Pointer.position`, `Pointer.press.isPressed`, `Touchscreen : Pointer`, `Keyboard.current.spaceKey.wasPressedThisFrame`, `UnityEngine.InputSystem.UI.InputSystemUIInputModule`. Project uses the new Input System only (`activeInputHandler: 1`).
- URP 17.3: `Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat`, shader `Universal Render Pipeline/2D/Sprite-Unlit-Default`.
- uGUI 2.0 assemblies: `UnityEngine.UI`, `Unity.TextMeshPro`.

## Known issues
- Player initials, the background grid and sound effects are not drawn/played yet (sounds are Phase 8; events exist in `ArenaSim.Events`).
- The rickshaw hood is an ellipse, a rough match for the prototype's curve.
- The Android build was not re-run this phase; the Arena scene is not in Build Settings yet (Phase 3/4 wire the real scene flow).
- A white "you" ring on the white platform is hard to see (same as the prototype). Revisit in Phase 4 art.

## Manual steps for the user
- Optional: open `Arena.unity` and play a few rounds to judge the feel; tune `ArenaConfig` if needed (Build Guide Gate 1: "fun with 7 bots").

## Input needed for next phase
Go-ahead for Phase 3 (Race, Bazar, match flow).

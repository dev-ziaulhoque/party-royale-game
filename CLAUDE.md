# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Working agreement

- **Ask the user before implementing any code.** Analysis, planning and docs are fine. Starting a phase needs the user's explicit go-ahead.
- The user writes Banglish. Chat in the same style; keep code, comments and docs in English.
- **One phase at a time, in order.** Phase prompts are in `docs/PHASES.md`. Do not start phase N+1 until phase N passes its Definition of Done (below).
- **Auto-continue (user, 2026-11-30):** from Phase 5 on, after a phase meets its Definition of Done, start the next one without asking. Still stop for human-only blockers (accounts, IDs, keys, signing) and for downloads/installs that need approval; build everything else with placeholders. After Phase 8, hand the user an installable test build plus a step-by-step device test guide.
- Small steps. After each step: compile, run tests, commit with a clear message.
- Verify, do not assume. For every third-party API (Photon Fusion 2, Firebase, AdMob, Unity IAP) read the current official docs and match the installed package version. Never invent API names. If the docs are unreachable or the API is not found, say so and stop at that step; never force code.
- Never commit secrets (`google-services.json`, keystores, API keys, App IDs). Use gitignored files plus committed templates, and document what the user must fill in.
- Test ad unit IDs and Google Play test products only in development.
- If blocked by something only a human can do (account, license, signing key, device test), stop, list exactly what is needed, and continue with what you can.
- No features beyond the current phase. Scope creep goes to `docs/BACKLOG.md`.
- Development runs without a physical phone: Editor Play mode, Device Simulator, Multiplayer Play Mode, Firebase Emulator Suite. A real Android device is used only for testing (performance, touch feel, Billing, App Links), mainly in Phase 8. Never block a phase on a device; list device checks as manual steps in `PHASE_<n>.md`.
- If blocked in a phase, show the user the error log and `docs/PHASE_<n>.md`; the user will fix the next prompt.

## Definition of Done (every phase)

1. Compile log has zero errors and all EditMode tests pass.
2. Phase acceptance criteria in `docs/PHASES.md` are met.
3. `docs/PHASE_<n>.md` exists with: what was built, how to run/test it, known issues, manual steps for the user, deviations from the brief or prototype, and decisions/assumptions.
4. Every row of `docs/TRACEABILITY.md` assigned to this phase is ticked, or moved to `docs/BACKLOG.md` with a reason.
5. `git commit` done; working tree clean.
6. Only then report to the user and wait before the next phase.

## Source of truth

- `reference/index.html` — playable HTML prototype: game rules, numbers, scoring, economy values, screen flow and UI copy. Read it before implementing any feature and port its logic faithfully. Useful names to grep: `mkArena`, `mkRace`, `mkBazar`, `startMatch`, `nextRound`, `endRound`, `finishMatch`, `SKINS`, `TRAILS`, `PASS`, `DAILY`, `QUESTS`, `DEF` (save-state shape).
- `reference/BuildGuide.md` — full design doc (modes, economy, authority, backend, monetization, launch). Where the brief, guide and prototype disagree, **ask the user**.
- `docs/TRACEABILITY.md` — maps every Build Guide feature to a phase so nothing is dropped.

## What is being built

Mobile-first (Android), portrait-only online party game in Unity. 8 players, 3 mini-games per match (Arena knockout, Rickshaw race, Bazar rush), modes Solo/Duo/Squad/Custom room, friend invites via Android share sheet + App Links. Economy: coins, gems, XP, daily reward, quests, shop (skins, trails), 8-tier season pass. Bangladeshi theme. Goals: income, hobby, portfolio. Bar: shippable, 60 fps on 2–3 GB RAM Android. Empty/disconnected seats are bots, visibly labelled as bots.

## Stack (do not swap without asking)

Unity 6.3 LTS, 2D URP template, C#, uGUI + TextMeshPro. Photon Fusion 2 (Host Mode). Firebase (Auth, Firestore, Cloud Functions in TypeScript, Remote Config, Analytics, Crashlytics, App Check). AdMob rewarded ads. Unity IAP (Google Play Billing). Git + Git LFS. Firebase Dynamic Links is shut down; use Android App Links on the user's own domain.

## Architecture rules

1. Game logic lives in plain C# classes (no MonoBehaviour) under `Assets/_Project/Scripts/Core`, unit-testable in EditMode. MonoBehaviours are thin views/controllers.
2. All balance numbers (points, rewards, prices, cooldowns, radii, speeds) live in ScriptableObject configs under `Assets/_Project/Config`, never hard-coded. Keep them mappable to Remote Config later.
3. Create scenes, prefabs and UI from code with Editor scripts (menu `PartyRoyale/Build ...`). Never hand-write `.unity`/`.prefab`/`.meta` files.
4. Mini-games implement abstract `MiniGame` (`Title`, `MaxTime`, `Begin`, `IsDone`, `Standings`). Match flow state machine: `Lobby → Intro → Playing → RoundEnd → Final`.
5. The server owns the economy; the client never grants itself coins/gems/inventory. Until Firebase is wired, use `LocalEconomyService` behind `IEconomyService`.
6. Authority: own movement is client-predicted and host-corrected; Arena collisions/eliminations, Race obstacles/finish, Bazar spawn/score are host-authoritative.
7. Performance: pooling, no per-frame allocations, sprite atlases, quality tier (Low/Med/High) capping particles.
8. All text goes through a Localization layer (English now). Do not ship Bangla strings until TextMeshPro conjunct shaping is verified.

Folder layout: `Assets/_Project/{Scripts/{Core,MiniGames,Players,UI,Net,Backend,Editor},Config,Prefabs,Scenes,Art,Audio,Tests}`.

Additional assemblies: `PartyRoyale.Net` (transport interface, `NetSession`, `RoomService`; Fusion adapter pending) and `PartyRoyale.Backend` (Firebase, AdMob, IAP, invites). `backend/` holds Cloud Functions (`npm run test:unit`, `npm run test:emulator` with JDK 21 on PATH, e.g. `/opt/homebrew/opt/openjdk@21/bin`), Firestore rules, Hosting. Photon Fusion SDK: user must download it in a browser (CDN blocks scripts); `Editor/ApiDump.cs` dumps an installed assembly's real API to `build/api_*.txt` before writing code. Test build for the user: `dist/` (gitignored) + `docs/DEVICE_TEST_GUIDE.md`.

Assemblies: `PartyRoyale.Core` (rules, sims, services; no MonoBehaviours except ScriptableObject configs) ← `PartyRoyale.Players` (input) ← `PartyRoyale.MiniGames` (views, `MiniGame` base, match flow) ← `PartyRoyale.UI` (screens, `GameApp`) ← `PartyRoyale.Editor` (builders). The game is one scene, `Scenes/Main.unity`: `GameApp` is the composition root (one `LocalEconomyService` implements `IEconomyService`, `ISettingsService`, `IFriendsService` on one save file), `ScreenManager` shows one of 9 `UIScreen`s; each screen's static `Build` creates its layout via `UiKit` (sizes in prototype px × 3 on a 1080-wide canvas) and is called by `UiBuilder`. Match flow: `MatchController` drives `MatchFlow` and the three `MiniGame`s (Begin → Play → Finished) and shows `MatchHud`; it outputs a `MatchSummary` for the economy. Mini-game rules are fixed-step (60 ticks/s) sims in prototype pixel units (field 340×470); views map them to world space via `FieldSpace`. Unity requires each MonoBehaviour/ScriptableObject in a file named after the class.

## Verification commands (confirmed in Phase 0)

Editor: Unity 6000.3.29f1 (arm64) at `/Applications/Unity/Hub/Editor/6000.3.29f1/Unity.app/Contents/MacOS/Unity`; set `UNITY` to that path and run from the repo root. Unity CLI 1.1.0 is at `~/.unity/bin/unity`. Close any open Editor on this project before batchmode runs. Disk space on this Mac is tight; check `df -h ~` before builds.

```bash
Unity -batchmode -nographics -quit -projectPath . -logFile build/compile.log
Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults build/editmode.xml -logFile build/tests.log
Unity -batchmode -nographics -quit -projectPath . -buildTarget Android -executeMethod BuildTools.BuildAndroid -logFile build/android.log
```

PlayMode tests (scene smoke tests; omit `-nographics` to also save screenshots to `build/`):

```bash
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults build/playmode.xml -logFile build/playmode.log
```

Single test: add `-testFilter "<Namespace.Class.Method>"` to a test command. On a fresh clone without `Assets/TextMesh Pro`, first run `-executeMethod PartyRoyale.Editor.UiBuilder.ImportTmpEssentials` **without `-quit`** (async import; the editor exits itself). The game scene is built by `PartyRoyale.Editor.UiBuilder.BuildMain`. Scenes and prefabs are generated by `PartyRoyale/Build/...` menus (also callable with `-executeMethod`, e.g. `PartyRoyale.Editor.MatchSceneBuilder.BuildAll` for Match/Arena/Race/Bazar scenes); rebuild them after changing a builder.

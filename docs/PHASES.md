# Phase prompts

Run **one phase at a time**. Start the next only after the previous one meets the Definition of Done in `CLAUDE.md`. Every prompt below is prefixed by this standard opener:

> Read CLAUDE.md, docs/TRACEABILITY.md, the previous docs/PHASE_<n-1>.md and /reference/index.html first. Then do Phase <n>. Before you finish, tick every TRACEABILITY row assigned to this phase (or move it to docs/BACKLOG.md with a reason), write docs/PHASE_<n>.md from docs/PHASE_TEMPLATE.md, and commit.

**Approved 2026-11-30:** the Phase 1 draft and the GAP rows in TRACEABILITY.md (G01-G10) were approved by the user. Each phase below has an "Approved additions" line; those are in scope.

---

## Phase 0: Setup

Read CLAUDE.md and /reference/index.html fully first. Then do Phase 0:
1. Create the Unity 6.3 LTS 2D URP project structure per CLAUDE.md (if the project does not exist yet, tell me the exact steps for me to create it in Unity Hub, then continue).
2. Add .gitignore for Unity, .gitattributes with Git LFS for png/jpg/wav/ogg/fbx/psd.
3. Set Player Settings via an Editor script: Android, Portrait only, IL2CPP, ARM64, minimum API level suitable for current Play requirements (verify), company/product name placeholders.
4. Add BuildTools.BuildAndroid editor method for batchmode builds.
5. Add the Unity Test Framework assembly definitions: Core, Tests (EditMode).
6. Write docs/PHASE_0.md including the verification commands that work on this machine.

Acceptance: compile log has zero errors; an empty scene builds to an .aab/.apk.

## Phase 1: Core logic and services (approved draft)

Port the prototype's non-visual logic into plain C# under Scripts/Core with EditMode tests: ScriptableObject configs for every balance number; rank points (10,8,6,5,4,3,2,1); team scoring and tie-break; MatchState machine; PlayerInfo; economy rules (match rewards, round-win coins, XP/level, gem on win, daily 7-day cycle, quests, rewarded-ad cap, skin/trail prices, 8-tier pass); `IEconomyService` + `LocalEconomyService` with JSON save; `ILocalization` (English). No scenes or visuals.

Acceptance: compile clean, tests cover scoring, tie-break, rewards, pass and shop rules against prototype numbers.

## Phase 2: Arena knockout

Implement Phase 2: the Arena knockout mini-game playable offline, ported from the prototype.
- Editor script PartyRoyale/Build Arena Scene creates the scene, prefabs (Player, Bot, Platform, Rickshaw hazard), camera, and a minimal debug HUD from code.
- PlayerController: pointer/touch steering (accelerate toward the pointer, damping), boost = dash with cooldown. Bots: BotBrain with the prototype's behaviour (chase nearest non-teammate, return to center near the edge, dodge the rickshaw warning, occasional dash).
- Shrinking circular platform, elimination off the edge, dash knockback multiplier, rickshaw hazard with a 1.3 s warning line. Standings per the prototype rule.
- ArenaGame implements MiniGame and uses the Phase 1 scoring.
- Object pooling for particles. No allocations in Update.

Acceptance: compile clean, tests pass, playing the scene in the editor completes a round and prints standings. Document how to tune values in the config asset.

## Phase 3: Race, Bazar, Match flow

Approved additions: T09 modes/team size/custom round list logic.

Implement Phase 3: RaceGame (Rickshaw race) and BazarGame (Bazar rush) as MiniGame implementations ported from the prototype, plus the Match flow controller that runs 3 rounds (Intro with 3-2-1, Playing, RoundEnd overlay, Final) with the custom round list. Editor scripts build their scenes/prefabs from code. Reuse BotBrain where it makes sense. Add EditMode tests for standings logic of both games.

Acceptance: a full 3-round offline match runs from a test scene with 8 players (1 human + 7 bots) and ends with final standings.

## Phase 4: UI

Approved additions: G08 season banner and countdown; T24 "challenge a friend" button after a win (stub until Phase 6).

Implement Phase 4: all 9 screens with uGUI + TextMeshPro, built from code by an Editor script (PartyRoyale/Build UI): Home, Mode select, Room, Match HUD, Results, Shop, Season pass, Friends, Settings, plus bottom navigation and toasts. Follow the prototype's layout, copy and behaviour. A ScreenManager handles navigation. Use the Phase 1 services; no game logic in UI scripts. Portrait, safe-area aware, 44 px minimum touch targets, one primary button per screen. Room screen invite buttons are stubs for now (log + toast). Localization layer with English strings only.

Acceptance: whole offline game is playable from Home to Results, progress saves and survives restart.

## Phase 5: Multiplayer (Photon Fusion 2)

Implement Phase 5: online multiplayer with Photon Fusion 2 (Host Mode).
FIRST: read the current Fusion 2 docs and the installed package's samples; tell me which package version and API surface you will use. Do not guess APIs.
Human prerequisites (tell me before starting): Photon account, Fusion App ID. Put the App ID in a gitignored config; commit a template.
Build: RoomService (create private room with code, join by code, quick match with 10 s timeout then bot fill), player spawn, input sync with local prediction, host-authoritative Arena physics, Race/Bazar state owned by host, round/score sync, disconnect = bot takeover after 15 s, host quit = restart round. Keep the offline mode working through the same interfaces (Fusion GameMode.Single or an offline adapter).
Provide a 2-client test procedure (editor + build, or ParrelSync-style) in docs/PHASE_5.md.

Acceptance: two clients complete a 3-round match with bots filling the rest.

## Phase 6: Firebase backend and invites

Approved additions: G01 Remote Config wiring; G02 account and data deletion; G03 weekly leaderboard; G04 Play Install Referrer deferred deep link; T17 region ping test (if not done in Phase 5).

Implement Phase 6: Firebase Auth (guest first, then link Google and Facebook), Firestore profile/inventory/progress, Cloud Functions (TypeScript): submitMatchResult (sanity caps), buyItem, claimDaily, claimQuest, claimPassTier, verifyPurchase (stub until Phase 7), createFriend by friend code. Replace LocalEconomyService with FirebaseEconomyService behind IEconomyService. Firestore security rules: clients can read their own data and cannot write coins/gems/inventory. Enable App Check (Play Integrity). Use the Firebase emulator for tests.
Invites: build link https://<DOMAIN>/j/<ROOM_CODE>, open the Android share sheet, handle incoming App Link to auto-join a room, generate the assetlinks.json template, and document the signing-certificate fingerprint step.
Human prerequisites (list first): Firebase project, google-services.json, Facebook developer app, domain for App Links, Blaze billing if Functions require it.
Read current docs for every SDK first; never guess APIs.

## Phase 7: Ads, IAP, analytics

Approved additions: G05 interstitial rules (every 3-4 matches, none in first 1-2 weeks, never mid-round); G06 free skin spin via rewarded ad; G07 cosmetic bundle in shop.

Implement Phase 7: AdMob rewarded ads (daily coin, double match reward, daily cap of 5) with TEST ad unit IDs only; Unity IAP for gem packs and premium pass with Google Play test products, server-side verifyPurchase in Cloud Functions; Firebase Analytics events (match_start, match_end, round_end, ad_rewarded, purchase, shop_buy, quest_claim, invite_sent, invite_joined, tutorial_step); Crashlytics. Consent/privacy handling per current AdMob and Play requirements (read docs first). List what I must configure in the AdMob and Play consoles.

## Phase 8: Polish and release

Implement Phase 8: performance pass (Unity Profiler checklist, pooling audit, GC audit, sprite atlases, ASTC, canvas splitting, quality tiers Low/Med/High, 30/60 fps setting), tutorial (3 tips in the first match), sound effects and music hooks, settings persistence, Bangla text evaluation (test TextMeshPro Bangla shaping; propose a solution but do not ship Bangla strings unless verified), AAB build size report, release checklist (privacy policy text template, data safety answers, store listing text, icon/feature-graphic specs). Produce docs/RELEASE_CHECKLIST.md. List remaining manual steps for me.


## After Phase 8 (G10)

Closed test, soft launch and update cadence (Guide section 13) are manual launch steps; Phase 8 lists them in docs/RELEASE_CHECKLIST.md.

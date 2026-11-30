# Traceability: Build Guide feature → phase

Tick a row when done and verified. If a row cannot be done, move it to `docs/BACKLOG.md` with a reason. Rows marked **GAP** are in the Build Guide but were not in the original phase prompts; the user approved them on 2026-11-30 and they are now in scope at the listed phase.

| ID | Feature (Guide section) | Phase | Done |
| --- | --- | --- | --- |
| T01 | Project, Git LFS, Android player settings, batch build (§7 P0) | 0 | [x] |
| T02 | Rank points, team scoring, tie-break (§2) | 1 | [x] |
| T03 | Economy values, XP/level, daily, quests, shop prices, 8-tier pass (§4) | 1 | [x] |
| T04 | Config in ScriptableObjects (Remote Config-ready) (§4, §5) | 1 | [x] |
| T05 | Arena knockout incl. rickshaw hazard, bots (§2) | 2 | [x] |
| T06 | Rickshaw race (§2) | 3 | [x] |
| T07 | Bazar rush (§2) | 3 | [x] |
| T08 | Match flow: intro 3-2-1, round result, final (§2) | 3 | [x] |
| T09 | Modes: Solo, Duo, Squad, Custom (round list, team size) (§2) — logic (Phase 1) and match flow (Phase 3) done, UI pending | 3, 4 | [x] |
| T10 | 9 screens, bottom nav, toasts, safe area (§3) | 4 | [x] |
| T11 | Settings: sound, language, graphics tier, sensitivity, FPS (§3) — UI + persistence done in Phase 4 | 4, 8 | [x] |
| T12 | Offline save survives restart (§7 P3) | 4 | [x] |
| T13 | Room code, private room, join by code (§8) | 5 | [ ] |
| T14 | Quick match, 10 s bot fill, bots labelled as bots (§8) | 5 | [ ] |
| T15 | Host-authoritative Arena, host-owned Race/Bazar (§6) | 5 | [ ] |
| T16 | Disconnect → bot after 15 s; host quit → restart round (§8) | 5 | [ ] |
| T17 | Region ping test, pick lowest (Singapore/India) (§8) | 5 | [ ] |
| T18 | Auth: guest, Google, Facebook link (§5, §8) | 6 | [x] |
| T19 | Firestore schema: users, inventory, progress, friends (§9) | 6 | [x] |
| T20 | Cloud Functions incl. sanity caps and per-hour rate limit (§9) | 6 | [x] |
| T21 | Security rules + App Check (§9) | 6 | [x] |
| T22 | Friend code, add friend, friend list, invite from Friends (§3, §8) | 6 | [x] |
| T23 | Invite link, share sheet, App Link auto-join, assetlinks.json (§8) | 6 | [x] |
| T24 | "Challenge a friend" button after a win (§8) — opens the share sheet from Results/Friends; needs real rooms to complete | 4 or 6 | [ ] |
| T25 | Rewarded ads: daily coin, double match reward, cap 5 (§10) | 7 | [x] |
| T26 | IAP gem packs + premium pass, verifyPurchase (§9, §10) | 7 | [x] |
| T27 | Analytics events, Crashlytics (§9) | 7 | [x] |
| T28 | Ad/data consent handling (§9, §10) | 7 | [x] |
| T29 | Pooling, GC, atlases, ASTC, canvas split, quality tiers, 30/60 fps (§11) | 8 | [x] |
| T30 | Tutorial: 3 tips in first match (§7 P6) | 8 | [x] |
| T31 | SFX and BGM hooks, mute in settings (§11) | 8 | [x] |
| T32 | Bangla shaping test, English-only fallback (§11) | 8 | [x] |
| T33 | AAB size report < 80 MB target (§11) | 8 | [x] |
| T34 | Release checklist, privacy policy, data safety, store listing (§13) | 8 | [x] |
| G01 | **GAP** Remote Config wiring for balance tuning (§4, §5) | 6 | [x] |
| G02 | **GAP** Account and data deletion path (Play policy) (§9) | 6 | [x] |
| G03 | **GAP** Weekly leaderboard `leaderboards/weekly` (§9) | 6 | [x] |
| G04 | **GAP** Play Install Referrer deferred deep link (§8) | 6 | [x] |
| G05 | **GAP** Interstitial ad rules (3–4 matches, none first 1–2 weeks, never mid-round) (§10) | 7 | [x] |
| G06 | **GAP** Free skin spin via rewarded ad (§10) | 7 | [x] |
| G07 | **GAP** Cosmetic bundle in shop (§10) | 7 | [x] |
| G08 | **GAP** Season banner and countdown (§3) | 4 | [x] |
| G09 | Phase 1 prompt drafted (approved) | 1 | [x] |
| G10 | **GAP** Closed test, soft launch, update cadence (§13) | post-8 | [ ] |

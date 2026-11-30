# Party Royale

Mobile-first (Android), portrait-only party game for up to 8 players with a Bangladeshi theme.
Each match plays three mini-games: **Arena** knockout, **Rickshaw Race** and **Bazar Rush**.
Empty or disconnected seats are filled by visibly labelled bots.

Built with Unity 6.3 LTS (2D URP), C#, uGUI + TextMeshPro. Online: Photon Fusion 2 (Host Mode, adapter pending),
Firebase (Auth, Firestore, Cloud Functions, Remote Config, Analytics, Crashlytics), AdMob rewarded ads, Unity IAP.

## Screenshots

Captured from the automated PlayMode tests in the Unity Editor.

| Home | Mode select | Room |
|---|---|---|
| ![Home](docs/screenshots/ui_0_Home.png) | ![Mode](docs/screenshots/ui_1_Mode.png) | ![Room](docs/screenshots/ui_2_Room.png) |

| Arena | Race | Bazar |
|---|---|---|
| ![Arena](docs/screenshots/match_round1_Arena.png) | ![Race](docs/screenshots/match_round2_Race.png) | ![Bazar](docs/screenshots/match_round3_Bazar.png) |

| Results | Shop | Season pass |
|---|---|---|
| ![Results](docs/screenshots/ui_4_Results.png) | ![Shop](docs/screenshots/ui_5_Shop.png) | ![Pass](docs/screenshots/ui_6_Pass.png) |

## Features

- 3 mini-games per match, fixed-step (60 Hz) plain C# simulations with zero per-frame allocations
- Solo / Duo / Squad / Custom room, friend invites via Android share sheet and App Links
- Economy: coins, gems, XP, daily reward, quests, shop (skins, trails), 8-tier season pass, spin wheel, bundles
- Server-owned economy (Cloud Functions in TypeScript, Firestore rules deny client writes); offline fallback with local save
- Rewarded ads (AdMob + UMP consent), Google Play Billing, analytics and crash reporting
- Transport-agnostic, host-authoritative net layer (room codes, quick match, reconnect grace, bot takeover)

## Status

Phases 0-8 are implemented; see [docs/PHASES.md](docs/PHASES.md) and [docs/TRACEABILITY.md](docs/TRACEABILITY.md).
The Photon Fusion adapter is the remaining item ([docs/PHASE_5.md](docs/PHASE_5.md)).
Tests: 117 EditMode, 5 PlayMode, 18 backend.

## Getting started

1. Open the project with Unity **6000.3.29f1**. Build commands and tests are listed in [CLAUDE.md](CLAUDE.md).
2. Secrets are not in the repo: `google-services.json`, keystores and the Photon App ID are gitignored.
   See [docs/PHASE_5.md](docs/PHASE_5.md), [docs/PHASE_6.md](docs/PHASE_6.md) and [docs/RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md).
3. Real-device testing: [docs/DEVICE_TEST_GUIDE.md](docs/DEVICE_TEST_GUIDE.md).

Git LFS is used for large binaries; run `git lfs install` before cloning.

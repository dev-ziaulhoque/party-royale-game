# Phase 6: Firebase backend and invites

Date: 2026-11-30 · Status: **DONE in code, tested on the Firebase emulator.** A real Firebase project is needed to go online.

## Human prerequisites (you)
1. Create a Firebase project at console.firebase.google.com. Add an **Android app** with package `com.yourcompany.partyroyale` (change it first, see PHASE_0) and download `google-services.json`.
2. Save it as `Assets/google-services.json` (gitignored). For the editor also copy the same data to `Assets/StreamingAssets/google-services-desktop.json` (gitignored). A marker (`Resources/firebase_configured.txt`) is created automatically when either file exists; without it the game stays offline and logs no errors.
3. Console: enable **Authentication → Anonymous** (guest), later Google and Facebook. Create **Firestore** (production mode), deploy rules and functions (below). Functions need the **Blaze** plan (card). Enable **App Check** with Play Integrity and register debug tokens for the editor.
4. Facebook login: Facebook developer app + privacy policy URL + data-deletion URL; Google sign-in: Web client id. The linking code exists (`FirebaseAuthService.LinkFacebookAsync/LinkGoogleAsync`); the Facebook/Google SDK plugins that produce the tokens are not added yet (they need those IDs).
5. A domain for invite links. Firebase Hosting works: `backend/hosting/public` has the landing page and `.well-known/assetlinks.json.template`. Replace `YOUR_PACKAGE_NAME` and add the SHA-256 fingerprints, rename the file to `assetlinks.json`, set `BackendConfig.inviteDomain`.

### Signing fingerprint step (App Links)
After you create the release keystore and enable Play App Signing, copy both fingerprints (your upload key and the **Play app signing key** from Play Console → Setup → App signing) into `assetlinks.json`. For a debug build use `keytool -list -v -keystore ~/.android/debug.keystore -alias androiddebugkey -storepass android` and add that SHA-256 too. Check with `https://<domain>/.well-known/assetlinks.json`.

## What was built
| Area | Files | What it does |
| --- | --- | --- |
| Cloud Functions (TypeScript) | `backend/functions/src/{economy,index}.ts` | `bootstrapProfile`, `submitMatchResult` (sanity caps, 30 matches/hour, 20 s between matches), `claimDaily`, `claimQuest`, `grantAdReward`, `buyItem`, `equipItem`, `claimPassTier`, `unlockPremiumPass`, `setName`, `createFriend` (by friend code, both directions), `deleteAccount`, weekly leaderboard (`leaderboards/{week}/scores`). Region `asia-south1`, App Check enforced outside the emulator. Day boundary = Bangladesh time. |
| Economy numbers | `backend/functions/src/economy.json` | Exported from `EconomyConfig.asset` by **PartyRoyale/Build/Export Economy JSON** so client and server never drift. |
| Rules | `backend/firestore.rules` | Clients read only their own data; no client writes at all. |
| Client | `Backend/FirebaseBoot`, `FirebaseAuthService`, `FirebaseEconomyService`, `RemoteConfigOverrides` | Guest sign-in, server profile mirrored into the same rules engine as offline, every change is a callable. `FirebaseEconomyService` replaces the local economy behind `IEconomyService` when signed in; otherwise the local save keeps working. Remote Config keys `economy_json`, `scoring_json`, `arena_json`, `race_json`, `bazar_json`, `match_json` overlay partial JSON on runtime copies. |
| Invites | `Backend/InviteService`, `Editor/AndroidManifestPostprocess` | Link `https://<domain>/j/<ROOM_CODE>`, Android share sheet (optionally straight to Facebook/Messenger/WhatsApp when installed), incoming App Link joins the room, Play Install Referrer (`room=BD-1234`) for installs from an invite, manifest gets the App Link filter, INTERNET and `queries`. |
| Hosting | `backend/hosting/public/` | Landing page for `/j/<code>` and `/f/<code>` with the Play Store referrer, assetlinks template. |

### Deploy (when your Firebase project exists)
```bash
cd backend && cp .firebaserc.template .firebaserc
```
Put your project id in `.firebaserc`, then:
```bash
firebase deploy --only firestore:rules,functions,hosting
```
Set `PLAY_PACKAGE_NAME` for the functions (Play purchase verification, Phase 7).

## Verification (2026-11-30)
- `npm run test:unit` and `npm run test:emulator` (Auth + Firestore + Functions emulators, JDK 21): **18/18 passed** (13 rule unit tests and one integration test that exercises profile bootstrap, daily, buy, match result with caps and rate limit, rules blocking client writes and cross-user reads, friends by code, purchases, ad bonus, spin, delete account).
- Unity compile with Firebase 14.2.0 packages; APIs were read from the installed assemblies (`ApiDump`), not guessed.

## TRACEABILITY
T18 (auth: guest + link code), T19 (schema), T20 (functions, caps, rate limit), T21 (rules; App Check wired, needs console setup), T22 (friend code, add, list), T23 (invite link, share sheet, App Link, assetlinks template), G01 (Remote Config), G02 (account deletion), G03 (weekly leaderboard), G04 (install referrer) are implemented. Items that need your accounts (Google/Facebook plugins, real deploy) are listed above and in docs/DEVICE_TEST_GUIDE.md.

## Known issues
- Facebook friend list is not used (needs Facebook app review; friend code + share link are the main path, as the guide says).
- The weekly leaderboard is written but there is no leaderboard screen yet.
- `FirebaseEconomyService.ResetProgress` does nothing (server data is the truth); use Delete account.

# Phase 7: Ads, IAP, analytics

Date: 2026-11-30 · Status: **DONE with TEST ids only.**

## What was built
| Area | Files | What it does |
| --- | --- | --- |
| Rewarded ads | `Backend/AdServices.cs` (`AdMobAdService`), `UI/AdOverlay.cs`, Home/Results/Shop | AdMob rewarded ads with Google's **test** unit ids (`BackendConfig`). Uses: Home "Ad +50", **double the last match's coins** on Results, **free spin** in Shop → Offers. All share the daily cap of 5. In the editor (or when ads cannot start) a 3-second demo ad runs instead. |
| Interstitial | `Core/Economy/EconomyRules.cs` (`InterstitialPolicy`), `GameApp.MaybeShowInterstitialAsync` | One every 3 finished matches, never in the first 14 days after install, only when leaving Results (never mid-round). Demo mode never shows one. |
| Consent | `ConsentService` (Google UMP) | Consent info update + form when required; ads and analytics start only if `CanRequestAds`. Settings → "Privacy and ads" reopens the form. Not child-directed (13+). |
| Offers | `EconomyConfig` `spinTable`, `bundles`; client + Cloud Functions | Free spin (weights 35/30/10 coins 50/100/200, 15 gems 2, 5 skin Lal, 5 trail Mint; duplicates → 100 coins). Limited-time **Starter pack** (Golap skin + Star trail for 900 coins instead of 1100, until 2027-01-31). |
| IAP | `Backend/IapAndAnalytics.cs` (`UnityIapService`), `verifyPurchase` function | Unity IAP 5.6 on Google Play Billing. Products `gems_20`, `gems_60`, `gems_150` (consumable) and `premium_pass_s1` (non-consumable). Flow: purchase → pending order → **server verifies the token with the Play Developer API** and grants once (token hash stored in `purchases/`) → client confirms/consumes. Emulator accepts `test-` tokens. Offline/editor shows the products as "Soon". |
| Analytics | `FirebaseAnalyticsService`, `AnalyticsEvents` | Events: `match_start`, `match_end` (mode, rank), `round_end` (game, rank), `ad_rewarded`, `purchase`, `shop_buy`, `quest_claim`, `invite_sent`, `invite_joined`, `tutorial_step`. Crashlytics (uncaught exceptions as fatal) with breadcrumbs. Collection enabled only after consent. |
| Build | `Editor/AdMobSetup.cs` | Copies the AdMob app id from `BackendConfig` into the plugin settings before every build. |

## What you must configure
**AdMob console** (admob.google.com): create an account and an Android app (package name), create two ad units (Rewarded, Interstitial), put the real **app id** and **unit ids** into `Assets/_Project/Config/BackendConfig.asset` (`admobAppIdAndroid`, `rewardedUnitId`, `interstitialUnitId`), link the app to Firebase for analytics. Keep test ids until the release build. Never click real ads. Add your phone as a test device in AdMob. For production, enable server-side verification (SSV) for rewarded ads (the callable has a note where it plugs in).
**Google Play Console**: create the app, upload the AAB to an internal/closed test track, create the 4 in-app products with the exact ids above (`gems_*` managed products, `premium_pass_s1`), add yourself as a **license tester**, accept the Payments profile, link a service account (Setup → API access) with "View financial data" permission and give the Firebase functions its credentials (set `PLAY_PACKAGE_NAME`). Fill Data safety and Ads declaration (RELEASE_CHECKLIST).
**Payments in Bangladesh:** you can only test purchases through the Play track with a license-tester account; a sideloaded APK cannot buy.

## Verification (2026-11-30)
- EditMode **117/117**; new `MonetizationTests` cover interstitial rules, double reward (once per match, ad cap), spin weights/duplicates, bundles, offline IAP and event names. Backend 18/18 (double reward, spin, bundle, purchase redemption once, invalid tokens).
- Android build with AdMob, Firebase and IAP succeeded; the merged manifest has INTERNET, BILLING, install-referrer, AD_ID, AdMob `APPLICATION_ID` and the App Link filter (`aapt2 dump`).
- Not verifiable here: a real AdMob ad, a Play purchase, a Crashlytics report.

## TRACEABILITY
T25, T26, T27, T28, G05, G06, G07 implemented.

## Known issues
- Rewarded-ad reward is granted on the client signal; SSV is the production fix (noted).
- Interstitial counters live on the device (not synced); reinstalling restarts the 14-day grace period.

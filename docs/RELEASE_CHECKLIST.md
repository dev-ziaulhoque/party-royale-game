# Release checklist

Everything is in English first (Bangla after the shaping test, see PHASE_8.md). Read each console's current help page before each step: Google Play rules and forms change. Sizes and amounts are not stated here on purpose; look them up in the consoles.

## 1. Accounts and legal
- [ ] Google Play developer account (one-time fee; amount is shown in Play Console). Personal accounts may need a closed test with a minimum number of testers for a minimum number of days before production; check the current numbers in Play Console.
- [ ] Payments profile + bank account linked (Bangladesh supports Play merchant registration; payout minimum US$100 per Google's help page, 2026-11-30).
- [ ] AdMob account, app, 2 ad units; Firebase project (Blaze for functions); Photon account (Fusion App ID).
- [ ] Domain for invite links + Hosting, `assetlinks.json` with both SHA-256 fingerprints.
- [ ] Facebook developer app (login), with privacy policy URL and data deletion URL.
- [ ] Talk to an accountant about tax and bank matters. This is not tax or legal advice.

## 2. Build and signing
- [ ] Change company/product name and application id in `Editor/ProjectSetup.cs` (`com.yourcompany.partyroyale` is a placeholder and is permanent once published).
- [ ] Create the **release keystore**, back it up in two places (losing it blocks updates), enable **Play App Signing**.
- [ ] Put real AdMob ids in `BackendConfig.asset` (keep test ids until this step), `google-services.json` in place.
- [ ] Target API: currently 36 (Play requires API 36 for new apps and updates since 2026-08-31). Re-check each year.
- [ ] Build the AAB: `BuildTools.BuildAndroid -buildFormat aab`. Current size 56.4 MB.
- [ ] Remove debug App Check provider use for release (Play Integrity is used on devices already).
- [ ] Test on 3 devices (low 2 GB, mid, good): frame rate and crashes (Crashlytics).

## 3. Play Console forms
- [ ] App content: privacy policy URL, ads declaration (yes, the app contains ads), target age **13+** (not child-directed; if you choose under 13 the ad and data rules become much stricter), content rating questionnaire (IARC), data safety, news/government/health declarations (no).
- [ ] In-app products: `gems_20`, `gems_60`, `gems_150` (managed), `premium_pass_s1` (managed, one-time). Prices in Play tiers (Bangladesh supports sub-dollar pricing). License testers added.
- [ ] Account deletion: in-app (Settings → Delete account) and the web URL for deletion requests (Play requires both when you have accounts).

## 4. Data safety answers (what the app does, 2026-11-30; confirm against your final build)
| Question | Answer |
| --- | --- |
| Collects data | Yes |
| Personal info | Name (display name), user id (anonymous Firebase id), friend code. No email unless you add Google/Facebook login. |
| App activity | In-app actions (analytics events), game progress. |
| Device or other ids | Advertising id (AdMob), Firebase installation id. |
| App info and performance | Crash logs, diagnostics (Crashlytics). |
| Financial info | Purchase history through Google Play (no card data reaches you). |
| Shared with third parties | Yes: AdMob (ads), Firebase/Google (analytics, crash, backend), Photon (multiplayer, player id and room code). |
| Encrypted in transit | Yes. |
| Users can request deletion | Yes (in-app delete + web form). |
| Ads | Yes, rewarded and interstitial; consent shown where required (UMP). |

## 5. Privacy policy text (template; have it reviewed)
> **Party Royale Privacy Policy** (last updated: DATE)
> **Who we are.** Party Royale is made by NAME (CONTACT EMAIL).
> **What we collect.** An anonymous account id; your display name and friend code; game progress (coins, gems, XP, items); gameplay events and crash reports to improve the game; your advertising id for ads; purchase records provided by Google Play. If you sign in with Google or Facebook we receive the name and email from that provider.
> **Why.** To run the game, save your progress, prevent cheating, show ads, measure what works and fix crashes.
> **Who we share it with.** Google (Firebase, AdMob, Google Play), Photon (online rooms), and Facebook if you choose Facebook login. We do not sell personal data.
> **Ads and consent.** Ads are personalised only if you allow it where the law requires. You can change your choice in Settings → Privacy and ads.
> **Children.** The game is for players aged 13 and over.
> **Your rights.** You can delete your account and data in Settings → Delete account, or by emailing CONTACT EMAIL. Data is deleted from our servers when you do.
> **Retention.** Progress is kept while your account exists. Crash and analytics data follow Google's retention settings.
> **Changes and contact.** We will post changes here. Contact: CONTACT EMAIL.

Host the page on your domain (for example `/privacy`). Use the same URL in Play Console, AdMob and the Facebook app.

## 6. Store listing (English; Bangla later)
- **Name** (30 chars): Party Royale (check trademark and availability first).
- **Short description** (80 chars): Bazar, rickshaws and hilsa. 8-player party games with friends!
- **Full description** (draft):
  > Party Royale is a fast, funny party game for you and your friends. Eight players, three mini-games, one winner.
  > - Arena knockout: shove rivals off a shrinking platform and dodge the rickshaw.
  > - Rickshaw race: weave past potholes and cows to the finish.
  > - Bazar rush: grab hilsa and mangoes, skip the rotten ones.
  > Play solo, in duos, in squads or in your own room. Invite friends with one tap on Messenger, WhatsApp or Facebook. Collect coins, unlock skins and trails, climb the season pass. No pay-to-win: everything you buy is cosmetic.
  > Contains ads. In-app purchases available.
- **Assets**: app icon 512 x 512 PNG (32-bit, no rounded corners, under 1 MB); feature graphic 1024 x 500 JPG/PNG; at least 4 phone screenshots (portrait, 16:9 to 9:16, 320 to 3840 px); optional promo video (YouTube link). Take screenshots from `build/ui_*.png` style captures or on a device. Keep real brand logos out.
- **Category**: Games → Casual (or Party). Tags: multiplayer, party, casual.

## 7. Rollout (Build Guide section 13)
1. Internal test (you and 5-10 friends). 2. Closed test (Facebook group, feedback form). 3. Soft launch in Bangladesh, India, Nepal and watch crash-free rate and day-1/day-7 retention. 4. Fix, then wider release. 5. New skin, event or mini-game every 2 weeks. Growth: Facebook page, short gameplay videos (Reels, TikTok, Shorts), invite loop ("challenge a friend" after a win).

## 8. Pre-launch security
- [ ] Firestore rules deployed (no client writes), App Check enforced on functions, rate limits active.
- [ ] No test ids, debug tokens or keystore in the repo (`git log -p | grep -i keystore` should be empty).

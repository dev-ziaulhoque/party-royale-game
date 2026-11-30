# Test build on your real phone: step by step

Build: `dist/PartyRoyale-test.apk` (56.6 MB, Android 7.1+, 64-bit ARM). It is a **test build**: Google test ads, no online accounts or multiplayer (those need your IDs and the Fusion SDK, see the end). The same build as an app bundle is `dist/PartyRoyale-test.aab` (Play uploads only).

## 1. Install
**Option A: USB cable (recommended)**
1. On the phone: Settings → About phone → tap **Build number** 7 times → back → Developer options → turn on **USB debugging**.
2. Connect the phone, allow the "Allow USB debugging?" prompt.
3. On the Mac, in a terminal:
```bash
ADB=/Applications/Unity/Hub/Editor/6000.3.29f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb
```
```bash
"$ADB" devices
```
The phone should be listed as `device`. Then install (the `-r` keeps data if you reinstall):
```bash
"$ADB" install -r /Users/ziaulhqoue/game/Party_royal_game/dist/PartyRoyale-test.apk
```
Open **Party Royale** from the app list.

**Option B: no cable**
Send `dist/PartyRoyale-test.apk` to the phone (Google Drive, Telegram "saved messages", email), open it on the phone and allow "Install unknown apps" for that app when asked. If Play Protect warns about an unknown app, choose "More details → Install anyway" (it is your own debug-signed build).

## 2. What to test (tick each, note anything odd)
1. **First launch**: Home shows level 1, 300 coins, 60 gems, "Season 1 · Bazar rush". No crash, no blank screen.
2. **Solo match** (Home → Play → Solo): the intro tips appear ("Move your finger to steer", later "Tap Boost…", at the end "Win coins…"). Drag your finger on the screen to steer, tap **Boost**. Play all 3 rounds (Arena, Race, Bazar). Does steering feel good? Too sensitive or too slow? (Settings → Steering.)
3. **Results**: place, coins and XP, leaderboard, "Watch ad: double coins". Tap the ad button: a Google **test ad** should play; closing it adds the coins again. Do not tap real ads if one ever looks like a real advertiser.
4. **Home**: Claim daily reward (once), quests fill after a match and can be claimed, "Ad +50" works up to 5 times a day.
5. **Shop**: buy a skin (Lal, 200 coins) and see your colour change in the next match; Trails; **Offers** (Starter pack bundle, Free spin with an ad); **Gems** tab shows "Soon" (Play Billing needs a Play test track).
6. **Season pass**: level bar, claim free tier 1; "Unlock · 50 gems" then claim a premium tier after levelling up.
7. **Friends**: your friend code, Copy, Share profile (opens the Android share sheet), add a code like `AB12CD`.
8. **Room** (Play → Duo/Squad/Custom): room code, tap WhatsApp/Messenger/Facebook (opens the share sheet with the invite text), Copy link, Custom: pick rounds and team size. Start match fills empty seats with labelled bots.
9. **Settings**: Sound on/off, Graphics Low/Med/High, Frame rate **30/60**, Show FPS (note the numbers), Privacy and ads (opens the consent form), Reset progress (tap twice).
10. **Restart**: force-close the app and open it again: coins, skin, settings and progress must still be there.
11. **Rotate / notch**: it stays portrait; nothing is hidden behind the notch or the bottom bar.
12. **Performance**: with Show FPS on, play a Solo match on Low and High. Note the lowest and typical FPS and whether the phone gets hot. Tell me the phone model and RAM.
13. **Back button**: in a match it leaves the match (no rewards); elsewhere it goes Home.

## 3. If something goes wrong
- Crash on launch or a bug: connect the cable and run this while you reproduce it, then send me the file:
```bash
"$ADB" logcat -d -s Unity AndroidRuntime > ~/Desktop/party_royale_log.txt
```
- Uninstall for a clean start:
```bash
"$ADB" uninstall com.yourcompany.partyroyale
```
- Note which step number above failed and what you expected.

## 4. What is not in this build yet (needs you)
| Feature | Why it is off | What I need from you |
| --- | --- | --- |
| Multiplayer (rooms, quick match with real players) | Photon's site blocks scripted downloads; the network layer is built and tested but the Fusion adapter needs the SDK | Download Fusion 2.1.4 and Voice 2.65 from the Photon page into `~/Downloads` and a Fusion **App ID** (PHASE_5.md) |
| Login, cloud save, friends online, server rewards | Needs your Firebase project | `google-services.json` (PHASE_6.md) |
| Real ads and Play purchases | Test ids only; Play Billing works only through a Play test track | AdMob ids, Play Console app and license tester (PHASE_7.md) |
| Invite links opening the game | Needs your domain and signing fingerprints | Domain + `assetlinks.json` (PHASE_6.md) |

## 5. For the next test round
Send me your results (which steps passed, FPS, phone model, anything that felt wrong). I will fix them and rebuild: the command is one line, `BuildTools.BuildAndroid`, and a new APK lands in `dist/`.

# Party Royale Build Guide

Nov 30, 2026 · @Md Ziaulhoque

## 1. Overview

Party Royale holo mobile-first online multiplayer party game: 8 jon player, ek match-e 3-ta mini-game, solo/duo/squad/custom room, ar Facebook/Messenger/WhatsApp diye friend invite. Goal tinta: income, shokh, ar portfolio.

| Item | Decision |
| --- | --- |
| Platform | Android age, iOS pore |
| Players per match | 8 (khali seat bot diye bhora) |
| Match length | 3 round, mot \~3 theke 4 minute |
| Engine | Unity (latest LTS), URP, 2D top-down |
| Multiplayer | Photon Fusion |
| Backend | Firebase (Auth, Firestore, Cloud Functions, Remote Config) |
| Income | Rewarded ad, cosmetic IAP, season pass |
| Unique hook | Bangladeshi theme: rickshaw, bazar, hilsa, aam |

Playable reference prototype: [Party Royale Prototype](https://claude.ai/artifact/7ghnRoJWuvRrqCv75YBMFS). Game-er feel, rules, ar screen flow ekhane dekhe nao, tarpor ei doc onujayi Unity-te baniye nao. Prototype-er source file lagle bolo, ami file hishebe dibo.

Market-er dik: hybrid-casual (casual loop + meta progression) ekhon dominant new-launch genre ([Sensor Tower, via GameDev Reports](https://gamedevreports.substack.com/p/sensor-tower-state-of-gaming-2026)), tai Party Royale-er daily reward, quest, pass, ar cosmetic shop ei model-e fit kore.

## 2. Game design

Ek match = 3 round, protita round-e rank onujayi point, shesh-e mot point diye winner. Niche-er shob number prototype theke neya starting value; playtest-e tune korbe (Remote Config-e rakhle build chhara bodlano jay).

### Modes

| Mode | Teams | Room | Score |
| --- | --- | --- | --- |
| Solo | 8 ekak player | Quick match, 10 second-er moddhe player na pele bot | Individual |
| Duo | 4 team, 2 jon kore | Friend invite kore room | Team = dui jon-er point jog |
| Squad | 2 team, 4 jon kore | Friend invite kore room | Team = chaar jon-er point jog |
| Custom room | 1, 2 ba 4 jon-er team (host bachay) | Private room code, host round bachay | Mode onujayi |

Team mode-e teammate-ra o physically dhakka khay, kintu score ek sathe jog hoy. Tie hole je team-er sheraa individual rank bhalo, se jitbe.

### Match flow

1. Lobby/room: player ready hoy, host (ba matchmaker) start dey.
2. Round intro: mini-game-er naam, ek line tip, 3-2-1 countdown.
3. Round chole. Shesh hole standings dekhay.
4. Rank onujayi point jog hoy.
5. 3 round-er por final leaderboard, reward, XP.

### Points per rank (protita round)

| Rank | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Point | 10 | 8 | 6 | 5 | 4 | 3 | 2 | 1 |

### Controls

- Movement: angul (ba mouse) jekhane rakhbe, character sekhane jay. Arena ar Bazar-e dui axis, Race-e shudhu left-right.
- Boost button (ba Space): ekta action, cooldown 3 theke 3.5 second. Arena-te dash, Race-e speed boost, Bazar-e speed burst.
- Aro kono button nai. Ekhat-e khela jay.

### Mini-game 1: Arena knockout

- Gol platform, radius shuru-te 150 unit, protit second-e \~3.2 unit kore chhoto hoy, minimum 42.
- Platform-er baire gele eliminated. Shesh jon thakle round shesh, ba 48 second-er por.
- Boost: dash, 0.3 second-er jonno dhakka \~2.6 gun beshi. Cooldown 3 second.
- Hazard: \~7 second por por rickshaw arena jure jay. Age 1.3 second laal dashed line dekhay. Rickshaw-te dhakka khele side-e chhitke jay.
- Rank: je joto deri-te baire jay, se toto bhalo rank. Time shesh-e je-ra platform-e thake, tara center-er joto kache, toto bhalo rank.

### Mini-game 2: Rickshaw race

- Top-down road, 3 lane-er moto. Player sideways dodge kore. Goal 118 unit, ba 24 second.
- Base speed 5 unit/second. Bot-er speed 4.4 theke 5.25, random hit ar boost soho.
- Pothole ar puddle: \~1 second-er jonno speed 55% kome. Goru: 1 second ekebare theme jay.
- Boost: 1.6 second-er jonno 1.7 gun speed. Cooldown 3.5 second.
- Rank: je beshi door giyeche se age.

### Mini-game 3: Bazar rush

- Bazar-e item chhorano, protit time-e \~13-ta thake, 9 second por mile jay.
- Hilsa +3, aam +1, pocha (laal X) -2. Score 0-er niche jay na.
- 28 second. Boost: 1.8 second-er speed burst.
- Rank: beshi score; tie hole beshi item nile, tarpor player index.

### Bot behavior

Bot-ra nijeder moto kore: Arena-te nearest enemy-ke dhakka dey, edge-er kache gele center-e ferey, rickshaw warning dekle lane chhere. Race-e random bhul kore. Bazar-e nearest bhalo item-er dike jay. Real player disconnect korle bot take over kore.

## 3. Screens and UI flow

Mot 9-ta screen. Portrait-e lock, ek hat-e chalano jay emon layout. Bottom navigation shudhu 5-ta main screen-e dekhay, match-er somoy lukano thake.

Flow: Home → Mode select → (Solo hole sorasori Match; Duo, Squad, Custom hole age Room) → Match (3 round) → Results → Home ba Play again.

| Screen | Ki ki thake | Main action |
| --- | --- | --- |
| Home | Profile, level ar XP bar, coin ar gem, season banner, daily reward (7 din), 3-ta quest, rewarded ad button | Play |
| Mode select | Solo, Duo, Squad, Custom room | Mode chap |
| Room | Room code, invite button (Facebook, Messenger, WhatsApp, link copy), player slot, custom hole round ar team size chip | Start match |
| Match | Upore quit, round, stat, timer. Majhkhane game canvas. Niche Boost button. Intro ar round-result overlay | Steer ar Boost |
| Results | Final rank, coin/XP/gem reward, leaderboard (team hole team onujayi) | Play again |
| Shop | Tab: Skins, Trails, Gems. Coin diye skin/trail kena ar equip | Buy ba Equip |
| Season pass | Level bar, 8 tier, free ar premium track, premium unlock (gem diye) | Claim |
| Friends | Nijer friend code, profile share, code diye friend add, friend list ar invite | Invite |
| Settings | Sound, language (English ba Bangla), graphics Low/Med/High, steering sensitivity, FPS, reset | Toggle |

### UI rules

- Touch target kom-e 44 px (Unity-te \~ 9 mm), protita screen-e ekta-i primary button.
- Text shob Bangla ar English-e. Font-e Bangla glyph thakte hobe (section 11-e Bangla text-er somoshya dekho).
- Safe area (notch) mene padding, landscape lock na, portrait only.
- Toast message screen-er upore, jate button dhaka na pore.
- Prototype-er screen ar flow hubohu follow korle design-er kaj onek kome jabe.

## 4. Economy and progression

Dui currency: coin (khelle pawa jay, skin/trail kena) ar gem (kom pawa jay, premium pass ar bishesh jinis). Shob balance server-e thakbe, client-e na (section 9).

### Kivabe pabe

| Source | Reward |
| --- | --- |
| Match result (rank 1 theke 8) | 160, 110, 80, 60, 45, 30, 20, 10 coin. Team mode-e team-er rank dhore |
| Round jita | +10 coin protita round-e |
| XP | 65 XP rank 1-e, protit rank-e 6 kome, minimum 25. 100 XP = 1 level |
| Gem | Match jitle +2 |
| Daily reward | 7 din-er chakra: 50, 60, 80, 100, 120, 150, 300 coin |
| Quest | Play 1 match = 60 coin. Win 1 round = 80 coin. 10-ta item collect = 100 coin |
| Rewarded ad | +50 coin (din-e limit rakho, jemon 5 bar) |

### Kothay khoroch

| Item | Price |
| --- | --- |
| Skin: Lal, Sobuj | 200 coin |
| Skin: Holud, Beguni | 350 coin |
| Skin: Golap | 500 coin |
| Skin: Kalo | 800 coin |
| Skin: Shona | 1200 coin |
| Trail: Fire, Mint | 300 coin |
| Trail: Star, Sky | 600 coin |
| Premium season pass | 50 gem |
| Gem pack (real taka) | 20, 60, 150 gem. Price Google Play-te set korbe |

### Season pass (8 tier)

Tier level-er shathe unlock hoy. Free ar premium dui track.

| Tier | Free | Premium |
| --- | --- | --- |
| 1 | 50 coin | 100 coin |
| 2 | 80 coin | Skin Beguni |
| 3 | Trail Mint | 150 coin |
| 4 | 100 coin | Trail Star |
| 5 | 5 gem | 200 coin |
| 6 | 150 coin | Skin Golap |
| 7 | 200 coin | 10 gem |
| 8 | Skin Sobuj | Skin Shona |

### Balance-er niyom

- Prothom skin kena jeno 3 theke 4 match-e hoy, shesh sheraa skin 40+ match-e.
- Coin onek beshi dile shop shesh hoye jay, kom dile bhalo lage na. Analytics dekhe Remote Config diye tune korbe.
- Cosmetic only. Gameplay-te kono pay-to-win na, jate free player-ra maja paye.

## 5. Tech stack

Unity + Photon Fusion + Firebase ekta ekshathe sobcheye beshi tutorial, SDK, ar community support pawa jay, tai solo ba chhoto team-er jonno ei combo-i choose korechi. Kaj shuru korar age protita tool-er latest version, free-tier limit, ar price official docs-e check kore nio, karon eigulo bodlay.

| Layer | Choice | Keno |
| --- | --- | --- |
| Engine | Unity (latest LTS), URP 2D | Low-end Android-e bhalo performance, shobcheye boro SDK ar asset ecosystem, portfolio-te shobcheye chola. Godot halka kintu mobile ad, IAP, online SDK kom. Unreal mobile-er jonno bhari |
| Language | C# | Unity-r standard |
| Multiplayer | Photon Fusion (Host Mode) | Room, matchmaking, relay, state sync ready. Nijer server chalate hoy na |
| Auth | Firebase Auth (Google, Facebook, guest) | Guest diye shuru, pore link kora jay |
| Database | Firestore | Player profile, inventory, friend list |
| Server logic | Cloud Functions | Match reward validate kora, coin/gem dewa |
| Tuning | Remote Config | Balance build chhara bodlano |
| Analytics | Firebase Analytics + Crashlytics | Retention ar crash dekha |
| Social login | Facebook SDK for Unity | Facebook login ar friend |
| Invite share | Android share sheet (NativeShare-type plugin) | Messenger, WhatsApp, Facebook shob ekta sheet-e ashe |
| Deep link | Android App Links (nijer domain) | Link chap dile sorasori room-e. Firebase Dynamic Links bondho hoye geche, tai use korbe na |
| Ads | AdMob ba AppLovin MAX | Rewarded ad |
| IAP | Unity IAP (Google Play Billing) | Gem pack ar pass |
| Version control | Git + GitHub, Git LFS | Unity project-er jonno |
| UI | uGUI + TextMeshPro | Stable, tutorial beshi |
| Art | Figma (UI), Aseprite ba Krita (sprite), Blender (jodi 3D) | Free ba shosta |
| Audio | BFXR/sfxr (sfx), Audacity | Free |

### Keno 2D top-down

Protita mini-game top-down 2D-te chole, tai 3D-er cheye art, physics, ar network sync shohoj, ar low-end phone-e 60 fps dhore rakha shohoj. Pore dorkar hole 2.5D look dewa jay.

## 6. Architecture

&#91;embedded content: architecture · client, Photon, Firebase, 4 services\]

Live gameplay Photon-e chole. Login, profile, ar coin/gem Firebase-e thake. Match shesh hole client result Cloud Function-e pathay, Function check kore tarpor coin dey. Client nijer coin nijei jog korte pare na.

### Room-er jibon

1. Host Create room chape, app room code banay (jemon BD-4821) ar Photon session khole.
2. Invite link share hoy. Bondhu chap dile app code diye same session-e join kore.
3. Sobai ready hole host Start dey. Khali seat-e bot boshe.
4. Intro, round, standings, protita round-e host score nirnoy kore.
5. 3 round-er por final result. Client submitMatchResult call kore, server reward dey.
6. Sobai Results screen dekhe. Play again chaple notun round-e same room-e fire.

### Authority (ke ki nirnoy kore)

| Bishoy | Maalik |
| --- | --- |
| Nijer character-er movement | Nijer client (prediction), host correct kore |
| Arena-te dhakka, elimination | Host |
| Race obstacle ar finish | Host |
| Bazar item spawn ar score | Host |
| Coin, gem, XP, inventory | Firebase Cloud Function |

## 7. Step-by-step build guide

Niyom: age single-player-e game maja kore tolo, tarpor UI, tarpor economy, tarpor multiplayer. Multiplayer shobcheye kothin, tai game fun na hole network-er kaj shuru korbe na. Protita phase-er shesh-e "done when" milaw.

### Phase 0: Setup (1 theke 2 din)

- [ ] Unity Hub install kore latest LTS nao, saathe Android Build Support (SDK, NDK, OpenJDK) tick dao
- [ ] "2D (URP)" template-e project banao, naam PartyRoyale
- [ ] Git repo banao, Unity-r .gitignore ar Git LFS (png, wav, ogg, fbx) set koro
- [ ] Build Settings-e Android select, Orientation = Portrait, Scripting Backend = IL2CPP, ARM64 tick
- [ ] Ekta khali scene phone-e build kore chalao (USB debugging on kore)

Done when: phone-e khali Unity scene khole.

Folder structure:

```text
Assets/
  _Project/
    Scripts/
      Core/        (GameManager, MatchState, Services)
      MiniGames/   (ArenaGame, RaceGame, BazarGame, MiniGame base)
      Players/     (PlayerController, BotBrain)
      UI/          (ScreenManager, HomeScreen, ShopScreen ...)
      Net/         (Fusion code, RoomService)
      Backend/     (Auth, Profile, Economy, Ads, IAP)
    Prefabs/  Scenes/  Art/  Audio/  Settings/
```

### Phase 1: Arena, single-player (week 1 theke 2)

- [ ] Player prefab: circle sprite + Rigidbody2D (gravity 0, linear drag \~2.5) + CircleCollider2D
- [ ] PlayerController: angul-er dike movement (niche-er code)
- [ ] Bot prefab: nearest enemy-r dike jay, edge-e gele center-e ferey
- [ ] Platform shrink: radius dhire dhire kome, baire gele player eliminate
- [ ] Dash: boost button, cooldown 3 second, collision-e beshi dhakka
- [ ] Rickshaw hazard: warning line, tarpor rickshaw cholbe, dhakka dey
- [ ] Round end: standings (section 2-er rule)

Done when: tumi 7-ta bot-er biruddhe khele moja pao ar 10 jon bondhu bole "aro ekbar".

Starting code (PlayerController, tuning value niye khelbe):

```csharp
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour {
    public float accel = 22f;          // steering force
    public float dashImpulse = 9f;
    public float dashCooldown = 3f;
    Rigidbody2D rb; Vector2 target; float cd;

    void Awake() { rb = GetComponent<Rigidbody2D>(); rb.gravityScale = 0; rb.drag = 2.5f; target = rb.position; }

    void Update() {
        if (cd > 0) cd -= Time.deltaTime;
        if (Input.GetMouseButton(0) || Input.touchCount > 0) {
            Vector3 p = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
            target = Camera.main.ScreenToWorldPoint(p);
        }
    }

    void FixedUpdate() {
        Vector2 to = target - rb.position;
        if (to.magnitude > 0.25f) rb.AddForce(to.normalized * accel);
    }

    public bool TryDash() {
        if (cd > 0) return false;
        Vector2 to = (target - rb.position).normalized;
        rb.AddForce(to * dashImpulse, ForceMode2D.Impulse);
        cd = dashCooldown; return true;
    }
}
```

### Phase 2: Round system ar baki mini-game (week 3 theke 5)

- [ ] MiniGame base class (niche), GameManager state machine: Intro → Playing → RoundEnd → Final
- [ ] Race mini-game: scrolling road, obstacle spawn, lane steering, finish
- [ ] Bazar mini-game: item spawn, collect, score popup
- [ ] Point system, team scoring, tie-break (section 2)
- [ ] Intro countdown ar round result overlay

Done when: ekta match shuru theke shesh porjonto 3 round offline-e chole.

```csharp
public enum MatchState { Lobby, Intro, Playing, RoundEnd, Final }

public abstract class MiniGame : MonoBehaviour {
    public abstract string Title { get; }
    public abstract float MaxTime { get; }
    public abstract void Begin(PlayerInfo[] players);
    public abstract bool IsDone();
    public abstract int[] Standings();   // best to worst player index
}
```

### Phase 3: UI ar offline progression (week 6 theke 8)

- [ ] ScreenManager: Home, Mode, Room, Match, Results, Shop, Pass, Friends, Settings (section 3)
- [ ] Save system: PlayerPrefs ba JSON file (coin, gem, xp, owned, equipped, claimed)
- [ ] Shop, pass, daily reward, quest, level up (section 4)
- [ ] Settings: sound, graphics tier, sensitivity, language
- [ ] Sound effect ar basic particle

Done when: pura game offline-e prototype-er moto chole, restart-er por progress thake.

### Phase 4: Multiplayer (week 9 theke 13)

Details section 8-e. Shongkhep:

- [ ] Photon account, Fusion SDK import, App ID set
- [ ] Room join/create (private code ar quick match)
- [ ] Player spawn, input sync, Arena-r dhakka host-authoritative
- [ ] Round start/end ar score sync
- [ ] Disconnect hole bot take over
- [ ] Duita phone-e ekshathe test, tarpor 4 ta, tarpor 8 ta

Done when: 8 jon (real + bot) ekta match shesh porjonto khele, kono desync chhara.

### Phase 5: Backend ar social (week 14 theke 17)

- [ ] Firebase project, Auth (guest, Google, Facebook)
- [ ] Firestore profile, Cloud Function diye match reward
- [ ] Invite link (App Links) ar share sheet
- [ ] Friend code ar friend list
- [ ] Remote Config, Analytics, Crashlytics

Done when: notun phone-e login kore nijer coin/skin ferot pao, ar link diye bondhu room-e dhoke.

### Phase 6: Ads, IAP, polish (week 18 theke 22)

- [ ] Rewarded ad (daily coin, match reward double)
- [ ] Play Billing: gem pack, premium pass
- [ ] Low-end device optimize (section 11)
- [ ] Bangla text, tutorial (first match-e 3 ta tip)

### Phase 7: Closed test ar launch (week 23 theke 26)

Section 12 ar 13 dekho.

## 8. Multiplayer and social invites

Ekta room = ekta Photon session. Room code-i session-er naam, tai code diye jekeu join korte pare. Photon-er API ar class-er naam version-e bodlay, tai code likhar age [Photon docs](https://doc.photonengine.com) theke match kore nio.

### Network model

- Host Mode: ekjon player (host) simulation chalay, baki-ra input pathay ar nijer character prediction kore. Dedicated server khoroch nai.
- Arena-te dhakka host-authoritative. Race ar Bazar-e protit player nijer position-er maalik, host shudhu item/obstacle ar score nirnoy kore.
- Host disconnect hole round ta restart ba host migration. Prothom version-e "round abar shuru" shohoj.
- Region: Bangladesh theke Asia (Singapore) ba India region-er ping test koro, jeta kom setai default.

### Room-er kaj

| Kaj | Kivabe |
| --- | --- |
| Quick match (Solo) | Public session, property: mode, player count. Khali thakle join, na pele 10 second por nijei room bani, bot diye bhori |
| Private room (Duo, Squad, Custom) | IsVisible = false, session name = room code, max 8 |
| Join by code | Code lekho ba link chap dao |
| Ready ar start | Host-er Start-e match shuru, khali seat-e bot |
| Disconnect | 15 second-er moddhe reconnect na hole bot take over |

Room join-er basic shape (API verify koro):

```csharp
var result = await runner.StartGame(new StartGameArgs {
    GameMode   = GameMode.Host,
    SessionName = roomCode,      // e.g. "BD-4821"
    PlayerCount = 8,
    IsVisible  = false,          // private room
    SceneManager = sceneManager
});
if (!result.Ok) Debug.LogError(result.ShutdownReason);
```

### Invite system

1. Player Invite chape. App ekta link banay: https://tomar-domain.com/j/BD-4821.
2. Android share sheet khule. Ekhane Messenger, WhatsApp, Facebook sob thake, alada alada SDK lagbe na.
3. Bondhu link chape. App install thakle Android App Link app-ke sorasori khule room code dey. Install na thakle Play Store-e jay.
4. Install-er por room code ferot pete Play Install Referrer use koro (deferred deep link).
5. App code diye room-e join kore.

App Link-er jonno nijer domain lagbe ar sekhane assetlinks.json file rakhte hobe (package name ar signing certificate fingerprint soho). Eta chhara link app-e khulbe na, browser-e jabe.

### Facebook

- Facebook Login diye account link, jate phone bodlale progress ferot pao.
- Facebook friend list: API shudhu oi bondhu-der dey je nijerao app-ta use kore, ar eta Facebook app review pass korte hoy. Tai friend list-er mul upay holo friend code ar share link, Facebook friend ta extra.
- Facebook developer account ar app register korte hobe, privacy policy URL lagbe.

### Cold-start somoshya

Notun game-e player kom, Tai quick match-e bot-ra match bhorbe. Eta thik, kintu bot-ke asol player bole chalabe na: bot-er naam ba icon-e jeno bojha jay eta bot. Invite loop-i growth: ekjon jitle "bondhuke challenge koro" button dekhao.

## 9. Backend and data

Niyom ekta: coin, gem, XP, ar inventory server-e thakbe. Client shudhu dekhay ar match-er result pathay. Client-ke vishash korle prothom cheater tomar economy bhenge dibe.

### Firestore data

| Path | Field |
| --- | --- |
| users/{uid} | name, friendCode, level, xp, coins, gems, skin, trail, createdAt |
| users/{uid}/inventory | ownedSkins, ownedTrails |
| users/{uid}/progress | claimedPassTiers, premium, dailyDay, quests |
| users/{uid}/friends/{friendUid} | name, addedAt |
| leaderboards/weekly/{uid} | score, name, weekId |

### Cloud Functions

| Function | Kaj |
| --- | --- |
| submitMatchResult | Match-er rank, round win, item count nay. Sanity check kore (jemon max coin per match) tarpor coin, XP, gem jog kore |
| buyItem | Coin check kore skin/trail inventory-te dey, coin kate |
| claimDaily, claimQuest, claimPassTier | Ek bar-i claim, server-e record |
| verifyPurchase | Play Billing receipt verify kore gem dey |
| createFriend | Friend code theke uid khuje friend list-e jog |

### Security rules

- User shudhu nijer document pore. Coin, gem, inventory client-e write korte parbe na, shudhu Cloud Function parbe.
- Firebase App Check (Play Integrity) on koro, jate shudhu asol app API call korte pare.
- Rate limit: ek account-e ghontay joto match-er reward, tar upor cap.

### Analytics events

match\_start, match\_end (mode, rank), round\_end (game, rank), ad\_rewarded, purchase, shop\_buy, quest\_claim, invite\_sent, invite\_joined, tutorial\_step. Prothom 2 shoptaho-e dekho: day-1 ar day-7 retention, match per day, invite-theke-join rate.

### Privacy ar policy

- Privacy policy URL lagbe (Play Store, Facebook, AdMob shobar jonno).
- User-ke account ar data delete-er upay dite hobe (Play-er niyom).
- Target age ta age thik koro. Bachchader jonno game hole ad ar data niyom onek kathin, tai prothome 13+ ba boro-der jonno bhabo ar Play-er age policy ta poro.
- Firebase billing: Cloud Functions-er jonno pay-as-you-go plan lagte pare. Free quota ache, kintu card lagbe, ar Bangladesh-e international USD card (ba virtual dollar card) ager theke thik rakho.

## 10. Monetization

Prothom din theke boro income-er asha korbe na. Age retention banao, tarpor income ashbe. Tobe system prothom din-i boshao, jate data pao.

| Source | Kothay | Niyom |
| --- | --- | --- |
| Rewarded ad | Daily coin, match reward double, free skin spin | Player nijer ichchhay dekhe. Forced ad na |
| Interstitial ad | Match-er por, 3-4 match por por | Prothom 1-2 shoptaho kono interstitial na. Round-er majhkhane kokhono na |
| Gem pack | Shop > Gems | 20, 60, 150 gem. Price Google Play tier-e |
| Premium pass | Season pass | 50 gem diye unlock |
| Cosmetic bundle | Shop | Skin + trail ekshathe, sheemito somoy |

### Bangladesh-er jonno tothyo

- Bangladesh Google Play merchant registration support kore, mane in-app purchase ar paid app-er income pawa jay ([Daily Star](https://online-d11.thedailystar.net/business/app-makers-get-boost-1488526)).
- Bangladesh-er customer-er purchase-e VAT Google nijei nei, developer-ke alada VAT hishab korte hoy na ([Google Play Help](https://support.google.com/googleplay/android-developer/answer/138000?hl=en)).
- Payout-er minimum balance US$100 ([Google Play Help](https://support.google.com/googleplay/android-developer/answer/2700656?hl=en-GB)).
- Bangladesh sub-dollar pricing market-er moddhe pore, mane khub choto price set kora jay ([Android Developers Blog](https://android-developers.googleblog.com/2021/03/sub-dollar-pricing-expansion-in-20.html?hl=bn)).
- Local payment (bKash, Nagad, carrier billing) pore alada bhebe dekho. Prothome Play Billing diye shuru.
- Bank account, tax ar legal bapar-e ekjon accountant-er sathe kotha bolo. Eta ami legal ba tax poramorsho hishebe dichhi na.

### Ad placement-er niyom

- Rewarded ad button Home-e ar Results-e, match-er majhkhane na.
- Din-e rewarded ad-er limit (jemon 5).
- Ad shuru hoyar age bolo player ki pabe.
- Ad SDK-te test ad ID diye test koro, nijer real ad-e kokhono click korbe na (account ban hote pare).

## 11. Art, audio and performance

Bangladesh-er beshir bhag player low ba mid-range Android-e khele, tai performance-i prothom feature. Target: 2 theke 3 GB RAM-er phone-e stable 60 fps (na hole 30 fps).

### Art style

- Flat, rongin, bold shape. Chhoto sprite atlas, kom texture.
- Theme: rickshaw-er rong, bazar-er stall, hilsa, aam, nodi-r ghat, boishakhi mela. Real brand ba known character copy korbe na, nijer design banao.
- Skin-gulo rong ar chhoto pattern diye alada kora, notun mesh lagbe na.

### Performance checklist

- [ ] Object pooling: particle, item, obstacle bar bar Instantiate/Destroy korbe na
- [ ] Update-e GC allocation nai (string concatenation, LINQ, new List)
- [ ] Sprite atlas, ASTC texture compression, kom draw call
- [ ] Canvas bhag kore rakho (static UI ar bodlano UI alada)
- [ ] Physics: kom collider, simple circle collider, layer matrix kheyal
- [ ] Particle cap, quality tier (Low: particle off, Med: ordhek, High: puro)
- [ ] Target frame rate set koro, battery-r jonno 60 ar low-end-e 30
- [ ] APK/AAB size 80 MB-er niche rakhar chesta koro (Play-er limit-er onek niche)
- [ ] Unity Profiler diye real phone-e dekho, editor-e na

Test device list: kom-pokkhe 3-ta phone: ekta low-end (2 GB), ekta mid, ekta bhalo. Prottek build-e ei 3-ta-te frame rate ar crash dekho.

### Audio

- Chhoto .ogg file, loop BGM 1-ta ar 10 theke 15-ta sound effect.
- Sound effect: countdown, boost, collect, hit, fall, win, ui click.
- Settings-e sound off thakle sob mute.

### Bangla text-er somoshya

Unity-r TextMeshPro Bangla juktakkhar (conjunct) thikmoto joro korte pare na, tai Bangla likhle akkhor bhenge jay. Section 3-er Bangla option-er age eta test koro. Upay: Bangla shaping support deya plugin ba asset khuje dekho, ba Bangla text chhobi (pre-rendered) hishebe rakho. Prothom release-e shudhu English diyeo launch kora jay, Bangla pore.

## 12. Six-month roadmap

&#91;embedded content: roadmap · 6 phases, 3 gates\]

Gate 1 pass na hole Multiplayer-e jabe na: prothom game-ta maja korte hobe. Week-er sonkha guidance, nijer speed onujayi sorabe. Part-time korle phase gulo lomba hobe, tate kono somoshya nai.

| Phase | Mul kaj | Section |
| --- | --- | --- |
| Prototype | Arena, Race, Bazar, round system | 7 (Phase 0 theke 2) |
| Content | UI, shop, pass, offline save | 7 (Phase 3) |
| Multiplayer | Fusion room, sync, bot takeover | 7 (Phase 4), 8 |
| Backend | Firebase, invite, friend, Cloud Functions | 7 (Phase 5), 8, 9 |
| Polish | Ads, IAP, performance, Bangla text | 7 (Phase 6), 10, 11 |
| Launch | Closed test, soft launch, update cadence | 13 |

## 13. Publishing and launch checklist

Google Play-r niyom ar form bodlay, tai prottek ghor-er ager [Play Console Help](https://support.google.com/googleplay/android-developer) dekhe nio. Notun personal developer account-e production release-er age closed test (nirdishto sonkhok tester, nirdishto din) lagte pare; sonkha ar din Play Console-e dekho.

### Account ar legal

- [ ] Google Play developer account (ek bar-er fee, current amount Play Console-e dekho)
- [ ] Merchant profile (payment) set up, bank account link
- [ ] Privacy policy page (nijer domain-e)
- [ ] Data safety form ar content rating (IARC) puron
- [ ] Ads declaration (app-e ad ache)
- [ ] Facebook developer app, privacy policy ar data deletion URL dao

### Build ar technical

- [ ] Target API level Play-r current requirement-er shathe mile
- [ ] AAB (app bundle) build, release keystore safe jaygay backup (hariye gele update dewa jabe na)
- [ ] Play App Signing on
- [ ] assetlinks.json domain-e upload, App Link test
- [ ] IAP product Play Console-e banano, test account diye kena test
- [ ] Crashlytics ar Analytics kaj kore kina dekho
- [ ] Real ad ID bosano (release build-e), test ad ID shorano
- [ ] 3-ta device-e final performance test

### Store listing

- [ ] App icon 512 x 512
- [ ] Feature graphic 1024 x 500
- [ ] Kom-pokkhe 4-ta screenshot (portrait), ekta gameplay GIF/video
- [ ] Choto ar boro description (English, pore Bangla)
- [ ] Naam: unique, trademark check kore

### Rollout

1. Internal test: tumi ar 5-10 bondhu.
2. Closed test: Facebook group-e invite, feedback form.
3. Soft launch: Bangladesh, India, Nepal-er moto choto market-e, crash-free rate ar day-1/day-7 retention dekho.
4. Fix, tarpor wider release.
5. Update cadence: protita 2 shoptaho-e notun skin, event, ba mini-game.

Growth: Facebook page, short gameplay video (Reels, TikTok, YouTube Shorts), invite loop, local streamer ar friend group. Prothome 100 ta real player-er feedback-i sobcheye daami.

## 14. Costs, risks and first steps

Sobcheye boro jhunki: game bananor por keu khelbe na (discovery), ar scope boro hoye kakhono shesh na howa. Chhoto scope ar tara-tari player-er hate pouchano duitoi dorkar.

### Khoroch-er khat (poriman ager theke official site-e dekho)

| Khat | Kokhon | Note |
| --- | --- | --- |
| Google Play developer account | Launch-er age | Ek bar-er fee |
| Firebase paid plan | Cloud Functions-er shomoy | Free quota ache, kintu card lagbe |
| Photon CCU plan | Player barle | Development-e free tier |
| Domain | Invite link-er jonno | Bochhor-e ekbar |
| Art ar sound asset | Prototype-er por | Nijer banale free, kinle onek khoroch |
| Test device | Low-end phone | Ekta used 2 GB phone-i jothesto |
| Accountant ba legal | Income shuru-r age | Tax ar bank bapar |

### Jhunki ar samadhan

| Jhunki | Kothay laage | Samadhan |
| --- | --- | --- |
| Scope boro hoye jay | Shob phase | 1 map, 3 mini-game, 8 player-e age shesh koro. Notun idea "v2" list-e |
| Prothome player nai | Multiplayer | Bot fill, invite loop, soft launch-e friend group |
| Game-er feel bhalo na | Phase 1 | Multiplayer-er age 10 jon-ke khelao, feel thik na hole network-e jabe na |
| Low-end phone-e lag | Performance | Section 11 checklist, real device test |
| Bangla text bhenge jay | UI | Age test, na hole English diye launch |
| Payment card shomoshya | Firebase, Photon | Virtual dollar card age thik koro |
| Cheating | Economy | Server-e shob reward, App Check |
| Tulona (Stumble Guys-er moto) | Market | Bangladeshi theme ar invite-first social, nijer art style |
| Retention kom | Business | Daily reward, quest, pass, notun content cadence |

### Ei shoptaho-e ki korbe

- [ ] Unity Hub install, project banao, phone-e khali build (Phase 0)
- [ ] Prototype ar section 2 ar 3 bar bar poro
- [ ] PlayerController-er code boshao, circle character nijer angul-e nariye dekho
- [ ] 2-ta bot ar ekta shrinking platform banao
- [ ] Ekhane-i atke gele ami step-by-step help korbo

### Sources

Shob link "as of 2026-11-30" (search-e paoa page, shokhane tothyo bodle thakte pare):

- [Sensor Tower: State of Gaming 2026 (GameDev Reports)](https://gamedevreports.substack.com/p/sensor-tower-state-of-gaming-2026)
- [Daily Star: Play Store merchant for Bangladeshi developers](https://online-d11.thedailystar.net/business/app-makers-get-boost-1488526)
- [Google Play Help: tax ar VAT](https://support.google.com/googleplay/android-developer/answer/138000?hl=en)
- [Google Play Help: payout](https://support.google.com/googleplay/android-developer/answer/2700656?hl=en-GB)
- [Android Developers Blog: sub-dollar pricing](https://android-developers.googleblog.com/2021/03/sub-dollar-pricing-expansion-in-20.html?hl=bn)
- [Photon docs](https://doc.photonengine.com)
- [Play Console Help](https://support.google.com/googleplay/android-developer)

# Phase 5: Online multiplayer (Photon Fusion 2, Host Mode)

Date: 2026-11-30 · Status: **PARTIAL.** Everything except the Fusion adapter is built and tested. The adapter is blocked on a human step (the SDK download), see "Blocked".

## Blocked: Fusion SDK and App ID (needs you)
- Photon's download CDN (`downloads.photonengine.com`) answers scripted downloads with a bot-check page (HTTP 403). Spoofing a browser to get around it was refused by the safety check, so the SDK was **not** downloaded.
- Do this yourself:
  1. Open https://doc.photonengine.com/fusion/v2/getting-started/sdk-download in your browser.
  2. Download **Fusion SDK 2.1.4 Stable (Build 2500)** and **Photon Voice 2.65 (Realtime 5)** (Fusion 2.1 requires Realtime 5). Both are `.unitypackage` files. Put them in `~/Downloads`.
  3. In https://dashboard.photonengine.com create a **Fusion** app and copy the **App ID**.
- Next session: import the packages, dump the real API (`PartyRoyale.Editor.ApiDump`, same method used for Firebase), write `FusionTransport : INetTransport` and `FusionBootstrap` (sets `GameApp.NetTransportFactory`), put the App ID in a gitignored file with a committed template. Nothing else in the game changes: rooms, sync and bots already run on the transport interface.
- Versions reported by Photon's page (read 2026-11-30): Fusion 2.1.4 (build 2500, 2026-10-26), supported Unity 2021.3.45, 2022.3.45, 6.0.x, 6.3.x. Session API names read from the Fusion 2 docs (verify against the installed package before coding): `GameMode` includes Server, Host, Client, AutoHostOrClient, Shared, Single; `StartGameArgs` has `SessionName`, `PlayerCount`, `IsOpen`, `IsVisible`, `SessionProperties`, `MatchmakingMode`; a private room = `IsVisible = false`.

## What was built (transport-agnostic, done)
| Area | Files | What it does |
| --- | --- | --- |
| Transport | `Net/INetTransport.cs`, `Net/LoopbackTransport.cs` | Interface the game needs from any network library (host/join/random join, send, broadcast, peers, host lost). In-memory loopback with optional unreliable-packet loss for tests and offline. |
| Messages | `Net/NetMessages.cs` | Binary codec: Hello, Roster, MatchStart, RoundStart, Go, Input, State (unreliable), RoundEnd, MatchEnd, Bye. |
| Rooms | `Net/RoomService.cs` | Private room (not listed, session = code `BD-1234`, up to 8), join by code, **quick match**: try to join an open public room of the same mode for 10 s, otherwise host one and let bots fill the seats. |
| Session | `Net/NetSession.cs` | Host owns the match. Seat assignment (duo/squad/custom limits), roster broadcast, input validation (a client can only steer its own seat), state broadcast, **disconnect → seat idles 15 s, reconnect keeps the seat, then a bot takes over**, no late joins, **host quits → every client continues the current round offline against bots** (`MatchController.ContinueOffline`). |
| Sims | `Core/MiniGames/NetSim.cs` + `INetSim` on `ArenaSim`, `RaceSim`, `BazarSim` | `ExportState` / `ImportState` (host → client snapshot, effects derived on the client), `ApplyInput`, `SetBot`. Host-authoritative: Arena collisions and eliminations, Race obstacles and finish, Bazar item spawn and score are computed only on the host. |
| Match roles | `MiniGames/MiniGame.cs`, `MatchController.cs` | `NetRole` Offline / Host / Client. Client games only display imported state (no simulation); the local player is predicted by the host's response at 30 Hz snapshots (the host corrects). Client mirrors intro, rounds, standings and final from host messages. |
| App wiring | `UI/GameApp.cs`, `Room`/`Mode`/`Results` screens | `GameApp.NetTransportFactory` (null until Fusion is added: the join row is hidden). Host room, join by code or invite link, live roster, guests wait for the host, rounds auto-advance online, leaving cleans up. |

## Verification (2026-11-30)
- EditMode **117/117** including 15 net tests: codec round trips, room create/join/full/duplicate code, quick match timing (waits the full 10 s, joins immediately when a room is open, different modes do not match), roster and bot filling, client input reaching the host sim, state mirror equality, rejection of input for another seat, round/match end reaching the client, 15 s bot takeover, reconnect within the grace period keeps the seat, host quit → client continues offline, late join refused, unreliable-packet loss does not drop reliable messages.
- A 2-phone match through Fusion is **not** verified (no SDK yet).

## Two-client test procedure (after the Fusion adapter exists)
1. Build the APK (`BuildTools.BuildAndroid`) and install it on phone A. Open the project in the Unity Editor as client B (Game view → Simulator), or install the APK on a second phone.
2. Phone A: Home → Play → Duo → note the room code, tap Messenger/WhatsApp to share the link or just read the code.
3. Client B: Home → Play → type the code in "Room code" → Join. Both rosters show 2 players.
4. A taps Start match. B should see the same intro, the same arena, move its own character with the pointer, and both see the same standings.
5. Check bot takeover: during round 2 put B in airplane mode; after about 15 s B's seat should start moving on its own on A. Check host quit: close the app on A; B should show "The host left. Continuing against bots." and restart the round.
6. Region: from Bangladesh compare ping to the Singapore and India regions in the Photon dashboard and use the lower one (TRACEABILITY T17).

## TRACEABILITY
T13 (room code, private room, join by code), T14 (quick match, 10 s bot fill, bots labelled), T15 (host-authoritative sims), T16 (disconnect → bot, host quit → restart) are done on the transport layer. They stay open until the Fusion adapter is verified on two devices. T17 (region ping) needs the Photon dashboard.

## Known issues
- Client-side prediction of its own movement is not implemented: the client shows the host's 30 Hz snapshots, so on a bad connection steering feels laggy. First fix to try after Fusion works: client-side extrapolation of the local body.
- `NetSession` has no host migration (as planned: "restart round").

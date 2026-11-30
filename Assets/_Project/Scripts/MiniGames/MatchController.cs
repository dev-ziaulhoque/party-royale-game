using System;
using System.Text;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Host side of a networked match: MatchController reports what happened so a transport can broadcast it.</summary>
    public interface IMatchNet
    {
        void RoundBegin(int roundIndex, int seed);
        void Go(int roundIndex);
        void State(int roundIndex, float[] state, int count);
        void RoundEnd(int roundIndex, int[] standings);
        void MatchEnd();
    }

    /// <summary>What a network session needs from the local match (implemented by MatchController, faked in tests).</summary>
    public interface IMatchPeer
    {
        void StartMatch(MatchSettings settings, PlayerInfo[] roster, NetRole role, IMatchNet net);
        void ClientRoundStart(int roundIndex, int seed);
        void ClientGo();
        void ClientState(float[] state);
        void ClientRoundEnd(int[] standings);
        void ClientMatchEnd();
        void SetSeatBot(int seat);
        void ContinueOffline();
        /// <summary>Host: input of a remote human seat.</summary>
        void SetRemoteInput(int seat, SeatInput input);
        /// <summary>Client: the local player's input for this frame (pointer and boost).</summary>
        SeatInput SampleLocalInput();
        /// <summary>Floats in the current mini-game's state snapshot (0 when none).</summary>
        int CurrentStateSize { get; }
        bool MatchRunning { get; }
    }

    /// <summary>What the Results screen and economy need after a match.</summary>
    public readonly struct MatchSummary
    {
        public readonly int LocalPlacement;
        public readonly int LocalRoundWins;
        public readonly int LocalItemsCollected;
        public readonly int RoundsPlayed;
        public readonly bool TeamMode;
        public readonly int[] IndividualRanking;
        public readonly TeamStanding[] TeamRanking;

        public MatchSummary(int placement, int wins, int items, int rounds, bool teamMode, int[] individual, TeamStanding[] teams)
        {
            LocalPlacement = placement; LocalRoundWins = wins; LocalItemsCollected = items; RoundsPlayed = rounds;
            TeamMode = teamMode; IndividualRanking = individual; TeamRanking = teams;
        }

        /// <summary>Input for <see cref="IEconomyService.SubmitMatchResult"/> (Phase 4 Results screen).</summary>
        public MatchResultInput ToResultInput() => new MatchResultInput(LocalPlacement, LocalRoundWins, LocalItemsCollected, RoundsPlayed);
    }

    /// <summary>
    /// Runs a whole offline match on <see cref="MatchFlow"/>: for each round in the settings' round list,
    /// Intro (3-2-1-Go!) → Playing (the mini-game) → RoundEnd overlay (standings, +points · total) → next;
    /// after the last round, Final standings (teams in team modes). Prototype: startMatch, nextRound,
    /// showIntro, frame (intro), endRound, finishMatch.
    /// </summary>
    public class MatchController : MonoBehaviour, IMatchPeer
    {
        [Header("References")]
        public GameConfigs configs;
        public ArenaGame arena;
        public RaceGame race;
        public BazarGame bazar;
        public MatchHud hud;
        public ParticlePool particles;

        [Header("Match setup (used when autoStart is on)")]
        public bool autoStart = true;
        public GameMode mode = GameMode.Solo;
        [Tooltip("Custom mode only: rounds to play, any of Arena/Race/Bazar.")]
        public MiniGameId[] customRounds = { MiniGameId.Arena, MiniGameId.Race, MiniGameId.Bazar };
        [Tooltip("Custom mode only: 1, 2 or 4.")]
        public int customTeamSize = 1;
        [Tooltip("0 = random seeds.")]
        public int seed;
        [Tooltip("Seconds before the round result advances by itself; negative = wait for the button.")]
        public float autoAdvanceSeconds = -1f;
        [Tooltip("Show the HUD's final panel. Off in the main game, where the Results screen takes over.")]
        public bool showFinalPanel = true;

        public MatchFlow Flow { get; private set; }
        public MatchSettings Settings { get; private set; }
        public PlayerInfo[] Players { get; private set; }
        public MiniGame Current { get; private set; }
        public MatchSummary? Summary { get; private set; }
        public int LocalIndex { get; private set; }

        /// <summary>Offline (default), Host (simulates and broadcasts) or Client (mirrors the host).</summary>
        public NetRole Role { get; private set; }
        public IMatchNet Net { get; set; }
        public event Action<MatchController> MatchCompleted;
        /// <summary>A round ended: the mini-game and the local player's rank (1-8).</summary>
        public event Action<MiniGameId, int> RoundCompleted;
        /// <summary>A round intro (3-2-1) started; argument is the round index.</summary>
        public event Action<int> IntroStarted;
        /// <summary>The countdown ended and the round is being played.</summary>
        public event Action PlayStarted;
        /// <summary>The player pressed Quit in the HUD. Without a listener the match restarts.</summary>
        public event Action QuitRequested;

        ILocalization loc;
        IEconomyService economy;
        ISettingsService settingsSvc;
        MiniGameOptions options;
        System.Random seeds;
        float introLeft, advanceLeft;
        int lastCountdown = int.MinValue;
        int localItems;
        int lastStatA = int.MinValue, lastStatB = int.MinValue, lastSeconds = -1;
        string lastStatKey;
        readonly StringBuilder sb = new StringBuilder(512);

        void Awake()
        {
            if (hud != null) hud.Bind(() => Current?.Boost(), Next, PlayAgain, OnQuitPressed);
            arena.Finished += OnRoundFinished;
            race.Finished += OnRoundFinished;
            bazar.Finished += OnRoundFinished;
            HideAllGames();
        }

        void Start()
        {
            if (autoStart) StartMatch(BuildSettings(), null);
        }

        /// <summary>Use the app's services (shared save file). Without this, a scene creates its own.</summary>
        public void Configure(IEconomyService economyService, ISettingsService settings, ILocalization localization)
        {
            economy = economyService;
            settingsSvc = settings;
            loc = localization;
        }

        /// <summary>Leave the match without results or rewards (prototype quit button).</summary>
        public void Abort()
        {
            if (Current != null) Current.Stop();
            HideAllGames();
            if (particles != null) particles.Clear();
            if (hud != null) hud.HideAll();
            Flow = null;
            Current = null;
            Summary = null;
        }

        /// <summary>Hide the game world after the final standings (the Results screen keeps Flow and Summary).</summary>
        public void HideGames()
        {
            if (Current != null) Current.Stop();
            HideAllGames();
            if (particles != null) particles.Clear();
            if (hud != null) hud.HideAll();
        }

        // ---------------- client mirroring (messages from the host) ----------------
        /// <summary>Client: the host started a round.</summary>
        public void ClientRoundStart(int roundIndex, int seed)
        {
            if (Flow == null || Role != NetRole.Client) return;
            if (Flow.State == MatchState.RoundEnd) { Current?.Stop(); if (hud != null) hud.HideRoundResult(); Flow.Advance(); }
            else if (Flow.State == MatchState.Playing || Flow.State == MatchState.Intro) Flow.RestartRound();
            BeginRound(seed);
        }

        /// <summary>Client: the host's countdown ended.</summary>
        public void ClientGo()
        {
            if (Flow == null || Role != NetRole.Client || Flow.State != MatchState.Intro) return;
            Flow.BeginPlaying();
            if (hud != null) hud.HideIntro();
            Current.Play();
        }

        /// <summary>Client: a state snapshot from the host.</summary>
        public void ClientState(float[] state)
        {
            if (Current != null && Role == NetRole.Client) Current.ReceiveState(state);
        }

        /// <summary>Client: the host ended the round with these standings.</summary>
        public void ClientRoundEnd(int[] standings)
        {
            if (Flow == null || Role != NetRole.Client || Flow.State != MatchState.Playing) return;
            Current.Stop();
            ApplyRoundEnd(Current, standings);
        }

        /// <summary>Client: the host finished the match.</summary>
        public void ClientMatchEnd()
        {
            if (Flow == null || Role != NetRole.Client) return;
            if (Flow.State == MatchState.RoundEnd) { Current?.Stop(); if (hud != null) hud.HideRoundResult(); Flow.Advance(); }
            if (Flow.State == MatchState.Final) ShowFinal();
        }

        /// <summary>Host: the local copy of a seat becomes a bot (player disconnected for more than the grace period).</summary>
        public void SetSeatBot(int seat)
        {
            if (Players == null || seat < 0 || seat >= Players.Length || Players[seat].IsBot) return;
            var p = Players[seat];
            Players[seat] = new PlayerInfo(p.Index, p.Name, p.IsLocal, true, p.Team, p.ColorHex);
            if (Current != null) Current.SetSeatBot(seat);
        }

        /// <summary>
        /// The host left: keep scores, turn every other seat into a bot and restart the current round offline
        /// ("host quit = restart round", Build Guide section 8).
        /// </summary>
        public void ContinueOffline()
        {
            if (Flow == null) return;
            Role = NetRole.Offline;
            Net = null;
            for (int i = 0; i < Players.Length; i++)
                if (!Players[i].IsLocal && !Players[i].IsBot)
                    Players[i] = new PlayerInfo(i, Players[i].Name, false, true, Players[i].Team, Players[i].ColorHex);
            seeds = seeds ?? new System.Random(Environment.TickCount);
            if (Flow.State == MatchState.RoundEnd) return; // the player taps Next as in an offline match
            if (Flow.State == MatchState.Playing || Flow.State == MatchState.Intro)
            {
                if (Current != null) Current.Stop();
                Flow.RestartRound();
                BeginRound();
            }
        }

        public void SetRemoteInput(int seat, SeatInput input) { if (Current != null) Current.SetRemoteInput(seat, input); }

        public int CurrentStateSize => Current != null && Current.NetSim != null ? Current.NetSim.StateSize : 0;
        public bool MatchRunning => Flow != null && Flow.State != MatchState.Lobby && Flow.State != MatchState.Final;

        /// <summary>
        /// Client: samples pointer and boost for the host. Field pixels (340 x 470) map from world units like
        /// <see cref="FieldSpace"/> (all mini-games share it).
        /// </summary>
        public SeatInput SampleLocalInput()
        {
            var input = new SeatInput();
            var c = Current != null ? Current.localController : null;
            if (c == null) return input;
            float ppu = Current.pixelsPerUnit;
            if (c.HasTarget)
            {
                input.HasTarget = true;
                input.TargetX = c.TargetWorld.x * ppu + 170f;
                input.TargetY = -c.TargetWorld.y * ppu + 235f;
            }
            if (c.ConsumeBoost()) Current.Boost();
            input.Boost = Current.ConsumeClientBoost();
            return input;
        }

        void OnQuitPressed()
        {
            if (QuitRequested != null) QuitRequested();
            else if (Flow != null) PlayAgain();
        }

        /// <summary>Settings from the inspector fields (mode, custom rounds and team size).</summary>
        public MatchSettings BuildSettings()
        {
            var s = MatchSettings.ForMode(mode);
            if (mode == GameMode.Custom)
            {
                s.SetTeamSize(customTeamSize);
                foreach (var g in MatchSettings.AllMiniGames)
                    if (Array.IndexOf(customRounds, g) < 0) s.ToggleRound(g);
            }
            return s;
        }

        /// <summary>Starts a match. Roster defaults to 1 local player + 7 labelled bots, reading look and settings from the save.</summary>
        public void StartMatch(MatchSettings settings, PlayerInfo[] roster) => StartMatch(settings, roster, NetRole.Offline, null);

        /// <summary>Starts a match in a network role. Host: pass the host's roster and its <see cref="IMatchNet"/>. Client: mirrors the host's messages.</summary>
        public void StartMatch(MatchSettings settings, PlayerInfo[] roster, NetRole role, IMatchNet net)
        {
            Role = role;
            Net = net;
            Settings = settings;
            if (economy == null)
            {
                var local = new LocalEconomyService(configs.economy, FileSaveStore.Default(), new SystemClock());
                economy = local;
                settingsSvc = local;
            }
            if (loc == null) loc = new Localization(configs.localization);
            var st = settingsSvc.Settings;
            var skin = configs.economy.Find(CosmeticKind.Skin, economy.EquippedSkin);
            var trail = configs.economy.Find(CosmeticKind.Trail, economy.EquippedTrail);
            options = new MiniGameOptions
            {
                Sensitivity = st.sensitivity,
                Quality = st.quality,
                TrailEnabled = trail != null && trail.id != configs.economy.DefaultItem(CosmeticKind.Trail),
                TrailColor = trail != null && ColorUtility.TryParseHtmlString(trail.colorHex, out var tc) ? tc : Color.clear,
                Localization = loc,
                TeamColors = configs.match.teamColors,
            };
            Players = roster ?? PlayerInfo.CreateOfflineRoster(configs.match, settings.TeamSize, skin != null ? skin.colorHex : "#2F7DE1");
            LocalIndex = 0;
            for (int i = 0; i < Players.Length; i++) if (Players[i].IsLocal) { LocalIndex = i; break; }

            seeds = new System.Random(seed != 0 ? seed : Environment.TickCount);
            Flow = new MatchFlow(settings, configs.scoring, Players.Length);
            localItems = 0;
            Summary = null;
            if (hud != null) hud.HideAll();
            Flow.Start();
            if (Role != NetRole.Client) BeginRound();
        }

        /// <summary>RoundEnd → next round's intro, or the final results after the last round.</summary>
        public void Next()
        {
            if (Flow == null || Flow.State != MatchState.RoundEnd || Role == NetRole.Client) return;
            Current.Stop();
            if (hud != null) hud.HideRoundResult();
            Flow.Advance();
            if (Flow.State == MatchState.Final) ShowFinal();
            else BeginRound();
        }

        /// <summary>Same settings and roster, fresh scores ("Play again").</summary>
        public void PlayAgain()
        {
            if (Flow == null) return;
            if (Current != null) Current.Stop();
            Flow.Reset();
            localItems = 0;
            Summary = null;
            if (hud != null) hud.HideAll();
            Flow.Start();
            BeginRound();
        }

        void BeginRound(int forcedSeed = 0)
        {
            HideAllGames();
            particles.Clear();
            Current = GameFor(Flow.CurrentGame);
            Current.gameObject.SetActive(true);
            Current.Options = options;
            Current.Role = Role;
            int roundSeed = forcedSeed != 0 ? forcedSeed : seeds.Next(1, int.MaxValue);
            Current.StateReady = Role == NetRole.Host ? (buf, n) => Net?.State(Flow.RoundIndex, buf, n) : (Action<float[], int>)null;
            Current.Begin(Players, roundSeed);
            if (Role == NetRole.Host) Net?.RoundBegin(Flow.RoundIndex, roundSeed);
            introLeft = configs.match.introSeconds;
            lastCountdown = int.MinValue;
            IntroStarted?.Invoke(Flow.RoundIndex);
            lastStatKey = null;
            lastSeconds = -1;
            if (hud != null)
            {
                hud.SetTop(RoundLabel(), null, null);
                hud.ShowIntro(RoundLabel(), loc.Get(Current.Title), loc.Get(Current.Tip));
            }
        }

        void Update()
        {
            if (Flow == null) return;
            switch (Flow.State)
            {
                case MatchState.Intro:
                    introLeft -= Time.deltaTime;
                    int n = Mathf.CeilToInt(introLeft - configs.match.goSeconds);
                    if (n != lastCountdown) { lastCountdown = n; Sfx.Play(n > 0 ? SfxId.Countdown : SfxId.Go); }
                    if (hud != null) hud.SetCountdown(n > 0 ? Digit(n) : loc.Get("hud.go"));
                    if (introLeft <= 0f && Role != NetRole.Client)
                    {
                        Flow.BeginPlaying();
                        if (hud != null) hud.HideIntro();
                        Current.Play();
                        PlayStarted?.Invoke();
                        if (Role == NetRole.Host) Net?.Go(Flow.RoundIndex);
                    }
                    break;
                case MatchState.RoundEnd:
                    if (autoAdvanceSeconds >= 0f)
                    {
                        advanceLeft -= Time.deltaTime;
                        if (advanceLeft <= 0f) Next();
                    }
                    break;
            }
            UpdateTopBar();
        }

        void UpdateTopBar()
        {
            if (hud == null || Current == null) return;
            Current.GetStat(out string key, out int a, out int b);
            string stat = null, time = null;
            if (key != lastStatKey || a != lastStatA || b != lastStatB)
            {
                lastStatKey = key; lastStatA = a; lastStatB = b;
                stat = string.Format(loc.Get(key), a, b);
            }
            bool showTime = Flow.State == MatchState.Intro || Flow.State == MatchState.Playing;
            int seconds = showTime ? Mathf.CeilToInt(Current.Remaining) : -2;
            if (seconds != lastSeconds)
            {
                lastSeconds = seconds;
                time = showTime ? seconds + "s" : "";
            }
            hud.SetTop(null, stat, time);
            hud.SetBoost(1f - Current.BoostCooldown01);
        }

        void OnRoundFinished(MiniGame game)
        {
            if (Flow == null || Flow.State != MatchState.Playing || game != Current) return;
            var standings = game.Standings();
            if (Role == NetRole.Host) Net?.RoundEnd(Flow.RoundIndex, standings);
            ApplyRoundEnd(game, standings);
        }

        void ApplyRoundEnd(MiniGame game, int[] standings)
        {
            localItems += game.ItemsCollectedBy(LocalIndex);
            Flow.EndRound(standings);
            advanceLeft = autoAdvanceSeconds;
            RoundCompleted?.Invoke(Flow.CurrentGame, System.Array.IndexOf(standings, LocalIndex) + 1);
            Sfx.Play(standings[0] == LocalIndex ? SfxId.Win : SfxId.Lose);

            sb.Clear();
            for (int r = 0; r < standings.Length; r++)
            {
                int p = standings[r];
                sb.Append(r + 1).Append(".  ").Append(NameOf(p))
                  .Append("   +").Append(Flow.Scoreboard.PointsForRank(r))
                  .Append(" · ").Append(Flow.Scoreboard.PointsOf(p));
                if (p == LocalIndex) sb.Append("   < you");
                sb.AppendLine();
            }
            string header = RoundLabel() + " · " + loc.Get(game.Title);
            string title = standings[0] == LocalIndex ? loc.Get("hud.youWon") : loc.Get("hud.roundOver");
            string button = Flow.IsLastRound ? loc.Get("hud.finalResults") : loc.Get("hud.next");
            Debug.Log($"[PartyRoyale] {header}\n{sb}");
            if (hud != null) hud.ShowRoundResult(header, title, sb.ToString(), button);
        }

        void ShowFinal()
        {
            var board = Flow.Scoreboard;
            bool team = board.IsTeamMode;
            int placement = board.PlacementOf(LocalIndex);
            var individual = board.IndividualRanking();
            var teams = team ? board.TeamRanking() : null;
            Summary = new MatchSummary(placement, Flow.RoundWinsOf(LocalIndex), localItems, Flow.RoundCount, team, individual, teams);

            sb.Clear();
            if (team)
            {
                int myTeam = board.TeamOf(LocalIndex);
                for (int r = 0; r < teams.Length; r++)
                {
                    var t = teams[r];
                    sb.Append(r + 1).Append(".  ")
                      .Append(t.Team == myTeam ? loc.Get("hud.yourTeam") : string.Format(loc.Get("hud.team"), t.Team + 1))
                      .Append("   ").Append(t.Points).Append("\n      ");
                    for (int m = 0; m < t.Members.Length; m++)
                    {
                        if (m > 0) sb.Append(", ");
                        sb.Append(NameOf(t.Members[m]));
                    }
                    sb.AppendLine();
                }
            }
            else
            {
                for (int r = 0; r < individual.Length; r++)
                {
                    int p = individual[r];
                    sb.Append(r + 1).Append(".  ").Append(NameOf(p)).Append("   ").Append(board.PointsOf(p));
                    if (p == LocalIndex) sb.Append("   < you");
                    sb.AppendLine();
                }
            }
            string title = placement == 1
                ? loc.Get(team ? "hud.teamVictory" : "hud.victory")
                : string.Format(loc.Get(team ? "hud.teamPlace" : "hud.place"), placement);
            Debug.Log($"[PartyRoyale] Final: {title}\n{sb}");
            if (hud != null && showFinalPanel) hud.ShowFinal(title, sb.ToString());
            if (Role == NetRole.Host) Net?.MatchEnd();
            MatchCompleted?.Invoke(this);
        }

        string NameOf(int p) => Players[p].IsBot ? Players[p].Name + " (" + loc.Get("hud.bot") + ")" : Players[p].Name;

        string RoundLabel() => string.Format(loc.Get("hud.round"), Flow.RoundIndex + 1, Flow.RoundCount);

        static string Digit(int n) => n == 1 ? "1" : n == 2 ? "2" : n == 3 ? "3" : n.ToString();

        MiniGame GameFor(MiniGameId id) => id == MiniGameId.Arena ? arena : id == MiniGameId.Race ? (MiniGame)race : bazar;

        void HideAllGames()
        {
            arena.gameObject.SetActive(false);
            race.gameObject.SetActive(false);
            bazar.gameObject.SetActive(false);
        }
    }
}

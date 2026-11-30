using System;
using System.Threading.Tasks;
using PartyRoyale.Backend;
using PartyRoyale.Core;
using PartyRoyale.Net;
using PartyRoyale.MiniGames;
using UnityEngine;

namespace PartyRoyale.UI
{
    /// <summary>
    /// Composition root of the game scene: creates the services (offline economy/settings/friends on one save
    /// file, localization), wires the screens and the match, and moves between Home → Match → Results.
    /// </summary>
    public class GameApp : MonoBehaviour
    {
        public GameConfigs configs;
        public UiTheme theme;
        public ScreenManager screens;
        public MatchController match;
        public Toast toast;
        public Toast hint;
        public FpsCounter fps;
        public int targetFrameRate = 60;

        /// <summary>Tests point the save file somewhere else before the scene loads.</summary>
        public static string SavePathOverride;

        public BackendConfig backend;

        /// <summary>Offline save (always present; settings live here, and it is the economy while offline).</summary>
        TutorialFlow tutorial;
        public LocalEconomyService Local { get; private set; }
        /// <summary>The active economy: Firebase when signed in, otherwise the local save.</summary>
        public IEconomyService Eco { get; private set; }
        public ISettingsService SettingsService => Local;
        public IFriendsService Friends { get; private set; }
        public IAuthService Auth { get; private set; }
        public IAdService Ads { get; private set; }
        public IIapService Iap { get; private set; }
        public IAnalytics Analytics { get; private set; } = new NullAnalytics();
        public AdOverlay adOverlay;
        public InviteService Invites { get; private set; }
        public bool Online => Auth != null && Auth.SignedIn && Eco is FirebaseEconomyService;
        /// <summary>Raised when Eco/Friends swap between offline and online so screens refresh.</summary>
        public event System.Action ServicesChanged;
        /// <summary>A room code arrived from an invite link (Phase 5 joins it).</summary>
        public event System.Action<string> RoomInvite;
        public string PendingRoomCode { get; private set; }

        // ---------- online rooms (any INetTransport: Photon Fusion in the real game) ----------
        /// <summary>Set by the transport bootstrap (e.g. FusionBootstrap). Null = online rooms unavailable.</summary>
        public Func<INetTransport> NetTransportFactory { get; set; }
        public bool NetAvailable => NetTransportFactory != null;
        public NetSession Net { get; private set; }
        public bool InRoom => Net != null;
        public event Action RoomChanged;
        INetTransport transport;
        readonly System.Random roomRng = new System.Random();
        public ILocalization Loc { get; private set; }
        public MatchSettings LastMatchSettings { get; private set; }
        /// <summary>Increments each time a match starts; Results pays rewards once per number.</summary>
        public int MatchNumber { get; private set; }

        /// <summary>Mode chosen on the Mode screen, used by the Room screen.</summary>
        public GameMode PendingMode { get; set; } = GameMode.Solo;

        void Awake()
        {
            UiKit.T = theme;
            var store = string.IsNullOrEmpty(SavePathOverride) ? FileSaveStore.Default() : new FileSaveStore(SavePathOverride);
            Local = new LocalEconomyService(configs.economy, store, new SystemClock());
            Eco = Local;
            Friends = Local;
            Loc = new Localization(configs.localization);
            Loc.SetLanguage(Local.Settings.language);
            if (adOverlay != null) adOverlay.localize = Loc.Get;
            Ads = new DemoAdService(() => adOverlay != null ? adOverlay.ShowAsync() : Task.FromResult(true));
            Iap = new OfflineIapService(configs.economy);
            Invites = new InviteService(backend != null ? backend : ScriptableObject.CreateInstance<BackendConfig>());
            Invites.RoomCodeReceived += code =>
            {
                Analytics.Log(AnalyticsEvents.InviteJoined, ("room", code));
                PendingRoomCode = code;
                Toast(L("invite.joining", code));
                RoomInvite?.Invoke(code);
                OnRoomInvite(code);
            };

            match.autoStart = false;
            match.showFinalPanel = false;
            match.Configure(Local, Local, Loc);
            match.MatchCompleted += OnMatchCompleted;
            tutorial = new TutorialFlow(() => Local.TutorialStep, Local.SetTutorialStep);
            match.IntroStarted += i => { if (i == 0) ShowTip(TutorialTip.Steer); };
            match.PlayStarted += () => { if (match.Flow != null && match.Flow.RoundIndex == 0 && !tutorial.Done) StartCoroutine(BoostTipLater(MatchNumber)); };
            match.RoundCompleted += (game, rank) =>
            {
                Analytics.Log(AnalyticsEvents.RoundEnd, ("game", game.ToString()), ("rank", rank));
                ShowTip(TutorialTip.Rewards);
            };
            match.QuitRequested += QuitMatch;

            Local.SettingsChanged += ApplySettings;
            ApplySettings();
            screens.Init(this);
        }

        async void Start()
        {
            screens.Show(ScreenId.Home);
            Invites.Init();
            await StartServicesAsync();
        }

        /// <summary>Ads + store (Android devices) and Firebase. Each part falls back quietly when unavailable.</summary>
        async Task StartServicesAsync()
        {
            bool consent = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            var admob = await AdMobAdService.CreateAsync(backend != null ? backend : ScriptableObject.CreateInstance<BackendConfig>());
            if (admob != null) { Ads = admob; consent = true; }
#endif
            await GoOnlineAsync();
            if (Online)
            {
                Analytics = new FirebaseAnalyticsService(consent);
                Analytics.SetUser(Auth.UserId);
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            var iap = new UnityIapService(configs.economy, VerifyPurchaseAsync);
            Iap = iap;
            iap.ProductsChanged += () => ServicesChanged?.Invoke();
            await iap.InitAsync();
#endif
        }

        async Task<bool> VerifyPurchaseAsync(string productId, string token)
        {
            var r = await Eco.VerifyPurchase(productId, token);
            return r.Ok || r.Result == EconomyResult.AlreadyOwned;
        }

        /// <summary>Shows a rewarded ad (real AdMob on a phone, a 3 s demo elsewhere). True when the reward was earned.</summary>
        public async Task<bool> WatchRewardedAsync(string placement)
        {
            if (!Ads.RewardedReady) { Toast(Loc.Get("home.adNotReady")); return false; }
            bool ok = await Ads.ShowRewardedAsync();
            if (ok) Analytics.Log(AnalyticsEvents.AdRewarded, ("placement", placement));
            return ok;
        }

        /// <summary>Between matches only (never mid-round): an interstitial every few matches, not in the first two weeks.</summary>
        public async Task MaybeShowInterstitialAsync()
        {
            int played = Eco.LifetimeMatchesPlayed;
            if (!Ads.InterstitialReady || !Local.InterstitialDue(played)) return;
            Local.MarkInterstitialShown(played);
            await Ads.ShowInterstitialAsync();
        }

        /// <summary>Shares an invite through the Android share sheet (aimed at an app when its package is given).</summary>
        public void ShareInvite(string roomCode, string package = null)
        {
            string code = string.IsNullOrEmpty(roomCode) ? Friends.MyFriendCode : roomCode;
            string link = string.IsNullOrEmpty(roomCode)
                ? $"https://{(backend != null ? backend.inviteDomain : "example.com")}/f/{Friends.MyFriendCode}"
                : Invites.LinkFor(roomCode);
            Analytics.Log(AnalyticsEvents.InviteSent, ("via", package ?? "sheet"));
            Invites.Share(string.Format(Loc.Get("invite.text"), code, link), package);
        }

        void ShowTip(TutorialTip tip)
        {
            if (tutorial.Trigger(tip) is TutorialTip t)
            {
                string key = t == TutorialTip.Steer ? "tutorial.steer" : t == TutorialTip.Boost ? "tutorial.boost" : "tutorial.rewards";
                if (hint != null) hint.Show(Loc.Get(key));
                Analytics.Log(AnalyticsEvents.TutorialStep, ("step", (int)t));
            }
        }

        System.Collections.IEnumerator BoostTipLater(int matchNumber)
        {
            yield return new WaitForSeconds(TutorialFlow.BoostTipDelaySeconds);
            if (matchNumber == MatchNumber && match.Flow != null && match.Flow.State == MatchState.Playing) ShowTip(TutorialTip.Boost);
        }

        string L(string key, object a) => string.Format(Loc.Get(key), a);

        /// <summary>
        /// Tries Firebase (guest sign-in, server profile, Remote Config). Without a Firebase config or network the
        /// game simply stays offline on the local save.
        /// </summary>
        public async Task GoOnlineAsync()
        {
            if (backend == null || !backend.firebaseEnabled) return;
            var boot = FirebaseBoot.TryInitAsync(backend);
            var done = await Task.WhenAny(boot, Task.Delay((int)(backend.startupTimeout * 1000)));
            if (done != boot || boot.Result == null) return;
            var auth = new FirebaseAuthService(backend.functionsRegion);
            if (!await auth.SignInGuestAsync()) return;
            var online = await FirebaseEconomyService.CreateAsync(configs.economy, backend.functionsRegion, auth.UserId);
            if (online == null) return;
            Auth = auth;
            Eco = online;
            Friends = online;
            online.FriendsChanged += () => ServicesChanged?.Invoke();
            _ = RemoteConfigOverrides.FetchAndApplyAsync(configs);
            ServicesChanged?.Invoke();
            online.NotifyChanged();
            Debug.Log("[PartyRoyale] Online as " + auth.UserId);
        }

        public void Toast(string message)
        {
            if (toast != null) toast.Show(message);
            Debug.Log("[PartyRoyale] Toast: " + message);
        }

        void Update()
        {
            if (Net != null) Net.Tick(Time.unscaledDeltaTime);
        }

        string LocalDisplayName => "P-" + Friends.MyFriendCode;

        string LocalColor
        {
            get
            {
                var skin = configs.economy.Find(CosmeticKind.Skin, Eco.EquippedSkin);
                return skin != null ? skin.colorHex : "#2F7DE1";
            }
        }

        /// <summary>Creates a private room (you are the host) with a fresh code. False when online is unavailable.</summary>
        public async Task<bool> HostRoomAsync(MatchSettings settings)
        {
            if (!NetAvailable) return false;
            await LeaveRoomAsync();
            transport = NetTransportFactory();
            string code = RoomCode.Generate(roomRng, configs.match.roomCodePrefix);
            if (await RoomService.CreatePrivateAsync(transport, code) != RoomRole.Host) { transport = null; return false; }
            AttachSession(new NetSession(transport, match, configs.match, LocalDisplayName, LocalColor));
            Net.BecomeHost(settings.RoomSlots, settings);
            return true;
        }

        /// <summary>Joins a room by code (typed or from an invite link).</summary>
        public async Task<JoinResult> JoinRoomAsync(string code)
        {
            if (!NetAvailable) return JoinResult.Failed;
            await LeaveRoomAsync();
            transport = NetTransportFactory();
            var r = await RoomService.JoinByCodeAsync(transport, code);
            if (r != JoinResult.Joined) { transport = null; return r; }
            AttachSession(new NetSession(transport, match, configs.match, LocalDisplayName, LocalColor));
            Net.SendHello();
            return r;
        }

        void AttachSession(NetSession session)
        {
            Net = session;
            Net.RosterChanged += () => RoomChanged?.Invoke();
            Net.MatchStarted += s =>
            {
                LastMatchSettings = s;
                MatchNumber++;
                screens.Show(ScreenId.Match);
            };
            Net.HostLeft += () => { Toast(Loc.Get("room.hostLeft")); RoomChanged?.Invoke(); };
            RoomChanged?.Invoke();
        }

        /// <summary>Host: start the networked match now (empty seats get bots).</summary>
        public void StartNetMatch()
        {
            if (Net == null || !Net.IsHost) return;
            match.autoAdvanceSeconds = 6f; // online rounds advance on their own so nobody waits for a button
            Net.StartMatchAsHost();
        }

        public async Task LeaveRoomAsync()
        {
            if (Net == null) return;
            var s = Net;
            Net = null;
            match.autoAdvanceSeconds = -1f;
            await s.LeaveAsync();
            transport = null;
            RoomChanged?.Invoke();
        }

        public void StartMatch(MatchSettings settings)
        {
            LastMatchSettings = settings;
            MatchNumber++;
            Analytics.Log(AnalyticsEvents.MatchStart, ("mode", settings.Mode.ToString()));
            screens.Show(ScreenId.Match);
            match.StartMatch(settings, null);
        }

        public void PlayAgain()
        {
            if (Net != null)
            {
                // Rooms: the host starts the next match; guests wait in the room screen.
                if (Net.IsHost) { MatchNumber++; screens.Show(ScreenId.Match); StartNetMatch(); }
                else screens.Show(ScreenId.Room);
                return;
            }
            if (LastMatchSettings == null) { screens.Show(ScreenId.Mode); return; }
            _ = PlayAgainOfflineAsync();
        }

        async Task PlayAgainOfflineAsync()
        {
            await MaybeShowInterstitialAsync();
            StartMatch(LastMatchSettings);
        }

        public void QuitMatch()
        {
            _ = LeaveRoomAsync();
            match.Abort();
            screens.Show(ScreenId.Home);
        }

        public async void LeaveResults()
        {
            _ = LeaveRoomAsync();
            match.Abort();
            screens.Show(ScreenId.Home);
            await MaybeShowInterstitialAsync();
        }

        /// <summary>An invite link was opened: join that room (needs online rooms).</summary>
        async void OnRoomInvite(string code)
        {
            if (!NetAvailable) { Toast(Loc.Get("room.onlineSoon")); return; }
            var r = await JoinRoomAsync(code);
            if (r == JoinResult.Joined) screens.Show(ScreenId.Room);
            else Toast(Loc.Get(r == JoinResult.Full ? "room.full" : "room.notFound"));
        }

        void OnMatchCompleted(MatchController m)
        {
            if (m.Summary.HasValue) Analytics.Log(AnalyticsEvents.MatchEnd, ("mode", m.Settings.Mode.ToString()), ("rank", m.Summary.Value.LocalPlacement));
            m.HideGames();
            screens.Show(ScreenId.Results);
        }

        void ApplySettings()
        {
            var s = Local.Settings;
            if (fps != null) fps.SetVisible(s.showFps);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = s.frameRate == 30 ? 30 : targetFrameRate;
            AudioListener.volume = s.sound ? 1f : 0f;
        }
    }
}

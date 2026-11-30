using System.Threading.Tasks;
using PartyRoyale.Backend;
using PartyRoyale.Core;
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
        public FpsCounter fps;
        public int targetFrameRate = 60;

        /// <summary>Tests point the save file somewhere else before the scene loads.</summary>
        public static string SavePathOverride;

        public BackendConfig backend;

        /// <summary>Offline save (always present; settings live here, and it is the economy while offline).</summary>
        public LocalEconomyService Local { get; private set; }
        /// <summary>The active economy: Firebase when signed in, otherwise the local save.</summary>
        public IEconomyService Eco { get; private set; }
        public ISettingsService SettingsService => Local;
        public IFriendsService Friends { get; private set; }
        public IAuthService Auth { get; private set; }
        public InviteService Invites { get; private set; }
        public bool Online => Auth != null && Auth.SignedIn && Eco is FirebaseEconomyService;
        /// <summary>Raised when Eco/Friends swap between offline and online so screens refresh.</summary>
        public event System.Action ServicesChanged;
        /// <summary>A room code arrived from an invite link (Phase 5 joins it).</summary>
        public event System.Action<string> RoomInvite;
        public string PendingRoomCode { get; private set; }
        public ILocalization Loc { get; private set; }
        public MatchSettings LastMatchSettings { get; private set; }
        /// <summary>Increments each time a match starts; Results pays rewards once per number.</summary>
        public int MatchNumber { get; private set; }

        /// <summary>Mode chosen on the Mode screen, used by the Room screen.</summary>
        public GameMode PendingMode { get; set; } = GameMode.Solo;

        void Awake()
        {
            UiKit.T = theme;
            Application.targetFrameRate = targetFrameRate;

            var store = string.IsNullOrEmpty(SavePathOverride) ? FileSaveStore.Default() : new FileSaveStore(SavePathOverride);
            Local = new LocalEconomyService(configs.economy, store, new SystemClock());
            Eco = Local;
            Friends = Local;
            Loc = new Localization(configs.localization);
            Loc.SetLanguage(Local.Settings.language);
            Invites = new InviteService(backend != null ? backend : ScriptableObject.CreateInstance<BackendConfig>());
            Invites.RoomCodeReceived += code =>
            {
                PendingRoomCode = code;
                Toast(L("invite.joining", code));
                RoomInvite?.Invoke(code);
            };

            match.autoStart = false;
            match.showFinalPanel = false;
            match.Configure(Local, Local, Loc);
            match.MatchCompleted += OnMatchCompleted;
            match.QuitRequested += QuitMatch;

            Local.SettingsChanged += ApplySettings;
            ApplySettings();
            screens.Init(this);
        }

        async void Start()
        {
            screens.Show(ScreenId.Home);
            Invites.Init();
            await GoOnlineAsync();
        }

        /// <summary>Shares an invite through the Android share sheet (aimed at an app when its package is given).</summary>
        public void ShareInvite(string roomCode, string package = null)
        {
            string code = string.IsNullOrEmpty(roomCode) ? Friends.MyFriendCode : roomCode;
            string link = string.IsNullOrEmpty(roomCode)
                ? $"https://{(backend != null ? backend.inviteDomain : "example.com")}/f/{Friends.MyFriendCode}"
                : Invites.LinkFor(roomCode);
            Invites.Share(string.Format(Loc.Get("invite.text"), code, link), package);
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

        public void StartMatch(MatchSettings settings)
        {
            LastMatchSettings = settings;
            MatchNumber++;
            screens.Show(ScreenId.Match);
            match.StartMatch(settings, null);
        }

        public void PlayAgain()
        {
            if (LastMatchSettings == null) { screens.Show(ScreenId.Mode); return; }
            StartMatch(LastMatchSettings);
        }

        public void QuitMatch()
        {
            match.Abort();
            screens.Show(ScreenId.Home);
        }

        public void LeaveResults()
        {
            match.Abort();
            screens.Show(ScreenId.Home);
        }

        void OnMatchCompleted(MatchController m)
        {
            m.HideGames();
            screens.Show(ScreenId.Results);
        }

        void ApplySettings()
        {
            var s = Local.Settings;
            if (fps != null) fps.SetVisible(s.showFps);
            AudioListener.volume = s.sound ? 1f : 0f;
        }
    }
}

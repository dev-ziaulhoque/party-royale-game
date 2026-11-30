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

        public LocalEconomyService Economy { get; private set; }
        public IEconomyService Eco => Economy;
        public ISettingsService SettingsService => Economy;
        public IFriendsService Friends => Economy;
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
            Economy = new LocalEconomyService(configs.economy, store, new SystemClock());
            Loc = new Localization(configs.localization);
            Loc.SetLanguage(Economy.Settings.language);

            match.autoStart = false;
            match.showFinalPanel = false;
            match.Configure(Economy, Loc);
            match.MatchCompleted += OnMatchCompleted;
            match.QuitRequested += QuitMatch;

            Economy.SettingsChanged += ApplySettings;
            ApplySettings();
            screens.Init(this);
        }

        void Start() => screens.Show(ScreenId.Home);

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
            var s = Economy.Settings;
            if (fps != null) fps.SetVisible(s.showFps);
            AudioListener.volume = s.sound ? 1f : 0f;
        }
    }
}

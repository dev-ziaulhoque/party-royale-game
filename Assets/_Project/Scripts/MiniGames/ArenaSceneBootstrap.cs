using System.Text;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Standalone Arena test scene (Phase 2): 1 local player + 7 bots, one round, then standings with
    /// round points are logged and shown. Settings (sensitivity, quality, skin, trail) come from the save file.
    /// </summary>
    public class ArenaSceneBootstrap : MonoBehaviour
    {
        public GameConfigs configs;
        public ArenaGame game;
        public ArenaDebugHud hud;
        public GameMode mode = GameMode.Solo;
        [Tooltip("0 = random seed each round.")]
        public int seed;

        public bool RoundComplete { get; private set; }
        public int[] LastStandings { get; private set; }
        public PlayerInfo[] Players { get; private set; }

        ILocalization loc;

        void Start()
        {
            var economy = new LocalEconomyService(configs.economy, FileSaveStore.Default(), new SystemClock());
            loc = new Localization(configs.localization);
            var settings = economy.Settings;

            var skin = configs.economy.Find(CosmeticKind.Skin, economy.EquippedSkin);
            var trail = configs.economy.Find(CosmeticKind.Trail, economy.EquippedTrail);
            int teamSize = MatchSettings.ForMode(mode).TeamSize;
            Players = PlayerInfo.CreateOfflineRoster(configs.match, teamSize, skin != null ? skin.colorHex : "#2F7DE1");

            game.Sensitivity = settings.sensitivity;
            game.Quality = settings.quality;
            game.TrailEnabled = trail != null && trail.id != configs.economy.DefaultItem(CosmeticKind.Trail);
            if (trail != null && ColorUtility.TryParseHtmlString(trail.colorHex, out var tc)) game.TrailColor = tc;
            game.RickshawLabel = loc.Get("hud.rickshaw");
            game.Finished += OnFinished;

            if (hud != null) hud.Bind(game, loc, Restart);
            game.Begin(Players, seed != 0 ? seed : Random.Range(1, int.MaxValue));
        }

        void OnFinished(MiniGame g)
        {
            LastStandings = g.Standings();
            var board = new MatchScoreboard(configs.scoring, Players.Length, MatchSettings.ForMode(mode).TeamSize);
            board.AddRound(LastStandings);

            var sb = new StringBuilder();
            sb.AppendLine(LastStandings[0] == 0 ? loc.Get("hud.youWon") : loc.Get("hud.roundOver"));
            for (int r = 0; r < LastStandings.Length; r++)
            {
                var p = Players[LastStandings[r]];
                sb.Append(r + 1).Append(". ").Append(p.Name).Append(p.IsBot ? " (bot)" : "")
                  .Append("  +").Append(board.PointsForRank(r)).AppendLine();
            }
            string text = sb.ToString();
            Debug.Log("[PartyRoyale] Arena standings\n" + text);
            if (hud != null) hud.ShowMessage(text);
            RoundComplete = true;
        }

        /// <summary>New round with a fresh seed (no scene reload, so it works without Build Settings).</summary>
        public void Restart()
        {
            RoundComplete = false;
            LastStandings = null;
            if (hud != null) hud.HideMessage();
            game.Begin(Players, seed != 0 ? seed : Random.Range(1, int.MaxValue));
        }
    }
}

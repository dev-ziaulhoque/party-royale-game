using PartyRoyale.MiniGames;
using UnityEngine;

namespace PartyRoyale.UI
{
    /// <summary>Match: transparent screen over the game world with the match HUD (quit, round, stat, timer, Boost, overlays).</summary>
    public class MatchScreen : UIScreen
    {
        public MatchHud hud;

        public override ScreenId Id => ScreenId.Match;

        /// <summary>Android back leaves the match (like the prototype's quit button).</summary>
        public override bool OnBack()
        {
            App.QuitMatch();
            return true;
        }

        public static MatchScreen Build(Transform parent, out MatchHud hud)
        {
            var root = ScreenBuild.Root<MatchScreen>(parent, "Match", false, out var s, transparent: true);
            hud = MatchHudBuilder.Build(root, withQuit: true);
            s.hud = hud;
            return s;
        }
    }
}

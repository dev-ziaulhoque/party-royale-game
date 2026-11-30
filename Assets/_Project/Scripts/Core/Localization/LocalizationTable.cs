using System;
using System.Collections.Generic;
using UnityEngine;

namespace PartyRoyale.Core
{
    [Serializable]
    public class LocalizedEntry
    {
        public string key;
        public string english;

        public LocalizedEntry() { }
        public LocalizedEntry(string key, string english) { this.key = key; this.english = english; }
    }

    /// <summary>
    /// String table. English only for now; the prototype's Bangla strings are not shipped until
    /// TextMeshPro Bangla shaping is verified (Phase 8).
    /// </summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Localization Table", fileName = "LocalizationTable")]
    public class LocalizationTable : ScriptableObject
    {
        public List<LocalizedEntry> entries = new List<LocalizedEntry>
        {
            // Prototype TR.en
            new LocalizedEntry("level", "Level"),
            new LocalizedEntry("season", "Season 1"),
            new LocalizedEntry("seasonEnds", "Ends in 24 days"),
            new LocalizedEntry("play", "Play"),
            new LocalizedEntry("daily", "Daily reward"),
            new LocalizedEntry("claim", "Claim"),
            new LocalizedEntry("quests", "Quests"),
            new LocalizedEntry("adCoins", "Ad +50"),
            new LocalizedEntry("chooseMode", "Choose mode"),
            new LocalizedEntry("solo", "Solo"),
            new LocalizedEntry("duo", "Duo"),
            new LocalizedEntry("squad", "Squad"),
            new LocalizedEntry("custom", "Custom room"),
            new LocalizedEntry("roomCode", "Room code"),
            new LocalizedEntry("players", "Players"),
            new LocalizedEntry("start", "Start match"),
            new LocalizedEntry("boost", "Boost"),
            new LocalizedEntry("final", "Final result"),
            new LocalizedEntry("home", "Home"),
            new LocalizedEntry("again", "Play again"),
            new LocalizedEntry("shop", "Shop"),
            new LocalizedEntry("pass", "Pass"),
            new LocalizedEntry("friends", "Friends"),
            new LocalizedEntry("settings", "Settings"),
            new LocalizedEntry("sound", "Sound"),
            new LocalizedEntry("lang", "Language"),
            new LocalizedEntry("gfx", "Graphics"),
            new LocalizedEntry("sens", "Steering"),
            new LocalizedEntry("fps", "Show FPS"),
            // Prototype QUESTS titles
            new LocalizedEntry("quest.play", "Play 1 match"),
            new LocalizedEntry("quest.win", "Win 1 round"),
            new LocalizedEntry("quest.item", "Collect 10 items"),
            // Prototype GNAMES
            new LocalizedEntry("game.arena", "Arena knockout"),
            new LocalizedEntry("game.race", "Rickshaw race"),
            new LocalizedEntry("game.bazar", "Bazar rush"),
            // Prototype mini-game tips
            new LocalizedEntry("tip.arena", "Shove rivals off the edge. Boost to hit harder. Dodge the rickshaw."),
            new LocalizedEntry("tip.race", "Move sideways to dodge potholes and cows. Boost on clear road."),
            new LocalizedEntry("tip.bazar", "Grab hilsa (+3) and mangoes (+1). Rotten ones cost 2 points."),
            // Match HUD
            new LocalizedEntry("hud.alive", "Alive {0}/{1}"),
            new LocalizedEntry("hud.rickshaw", "! rickshaw"),
            new LocalizedEntry("hud.roundOver", "Round over"),
            new LocalizedEntry("hud.youWon", "You won the round"),
            new LocalizedEntry("hud.position", "Position #{0}"),
            new LocalizedEntry("hud.score", "Score {0}"),
            new LocalizedEntry("hud.stuck", "Stuck!"),
            new LocalizedEntry("hud.round", "Round {0}/{1}"),
            new LocalizedEntry("hud.go", "Go!"),
            new LocalizedEntry("hud.next", "Next round"),
            new LocalizedEntry("hud.finalResults", "Final results"),
            new LocalizedEntry("hud.victory", "Victory"),
            new LocalizedEntry("hud.teamVictory", "Team victory"),
            new LocalizedEntry("hud.place", "Place #{0}"),
            new LocalizedEntry("hud.teamPlace", "Team place #{0}"),
            new LocalizedEntry("hud.yourTeam", "Your team"),
            new LocalizedEntry("hud.team", "Team {0}"),
            new LocalizedEntry("hud.bot", "bot"),
        };

        /// <summary>Adds default entries whose key is missing. Never changes existing text. Returns how many were added.</summary>
        public int MergeMissing(LocalizationTable defaults)
        {
            int added = 0;
            foreach (var e in defaults.entries)
            {
                if (entries.Exists(x => x.key == e.key)) continue;
                entries.Add(new LocalizedEntry(e.key, e.english));
                added++;
            }
            return added;
        }
    }
}

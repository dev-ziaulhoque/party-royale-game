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
            // Home
            new LocalizedEntry("home.player", "You"),
            new LocalizedEntry("home.seasonEnds", "Ends in {0} days"),
            new LocalizedEntry("home.seasonLastDay", "Last day!"),
            new LocalizedEntry("home.dailyClaimed", "Come back tomorrow"),
            new LocalizedEntry("home.adNone", "No ads left today"),
            new LocalizedEntry("home.adTitle", "Rewarded ad (demo)"),
            new LocalizedEntry("home.adNote", "Reward arrives when the ad ends"),
            new LocalizedEntry("quest.done", "Done"),
            new LocalizedEntry("toast.daily", "Daily reward +{0} coins"),
            new LocalizedEntry("toast.coins", "+{0} coins"),
            new LocalizedEntry("toast.adCoins", "+{0} coins from the ad"),
            new LocalizedEntry("toast.adCap", "No more ads today. Come back tomorrow."),
            new LocalizedEntry("toast.levelUp", "Level up! You are level {0}"),
            // Mode and room
            new LocalizedEntry("mode.solo.desc", "8 players, every player for themselves"),
            new LocalizedEntry("mode.duo.desc", "Teams of 2, shared score"),
            new LocalizedEntry("mode.squad.desc", "Teams of 4, two squads"),
            new LocalizedEntry("mode.custom.desc", "Pick rounds and team size"),
            new LocalizedEntry("room.duo", "Duo room"),
            new LocalizedEntry("room.squad", "Squad room"),
            new LocalizedEntry("room.custom", "Custom room"),
            new LocalizedEntry("room.copyLink", "Copy link"),
            new LocalizedEntry("room.copied", "Link copied"),
            new LocalizedEntry("room.inviteHint", "Invite links will open the game straight into this room"),
            new LocalizedEntry("room.inviteSoon", "Invites via {0} arrive in a later update"),
            new LocalizedEntry("room.rounds", "Rounds"),
            new LocalizedEntry("room.teamSize", "Team size"),
            new LocalizedEntry("room.teamsSolo", "Solo"),
            new LocalizedEntry("room.teamsOf", "Teams of {0}"),
            new LocalizedEntry("room.host", "Host"),
            new LocalizedEntry("room.waiting", "Waiting..."),
            new LocalizedEntry("room.botsFill", "Empty seats are filled with bots"),
            // Results
            new LocalizedEntry("results.coins", "+{0} coins"),
            new LocalizedEntry("results.xp", "+{0} XP"),
            new LocalizedEntry("results.gems", "+{0} gems"),
            new LocalizedEntry("results.challenge", "Challenge a friend"),
            new LocalizedEntry("results.challengeSoon", "Challenges arrive with online play"),
            // Shop
            new LocalizedEntry("shop.skins", "Skins"),
            new LocalizedEntry("shop.trails", "Trails"),
            new LocalizedEntry("shop.gems", "Gems"),
            new LocalizedEntry("shop.equipped", "Equipped"),
            new LocalizedEntry("shop.owned", "Owned"),
            new LocalizedEntry("shop.price", "{0} coins"),
            new LocalizedEntry("shop.tap", "Tap to buy or equip"),
            new LocalizedEntry("shop.bought", "Bought {0} and equipped"),
            new LocalizedEntry("shop.equippedMsg", "{0} equipped"),
            new LocalizedEntry("shop.noCoins", "Not enough coins. Win a match to earn more."),
            new LocalizedEntry("shop.gemPack", "{0} gems"),
            new LocalizedEntry("shop.soon", "Soon"),
            new LocalizedEntry("shop.gemsSoon", "Gem packs arrive with Google Play billing"),
            // Pass
            new LocalizedEntry("pass.title", "Season pass"),
            new LocalizedEntry("pass.free", "Free"),
            new LocalizedEntry("pass.premium", "Premium"),
            new LocalizedEntry("pass.unlock", "Unlock · {0} gems"),
            new LocalizedEntry("pass.premiumOn", "Premium on"),
            new LocalizedEntry("pass.claimed", "Claimed"),
            new LocalizedEntry("pass.level", "Level {0}"),
            new LocalizedEntry("pass.needLevel", "Reach level {0} to claim this. Play matches to earn XP."),
            new LocalizedEntry("pass.needPremium", "Unlock premium to claim this reward."),
            new LocalizedEntry("pass.needGems", "You need {0} gems. Get more in Shop."),
            new LocalizedEntry("pass.claimedToast", "Reward claimed"),
            new LocalizedEntry("pass.premiumToast", "Premium unlocked"),
            new LocalizedEntry("reward.coins", "{0} coins"),
            new LocalizedEntry("reward.gems", "{0} gems"),
            new LocalizedEntry("reward.skin", "Skin {0}"),
            new LocalizedEntry("reward.trail", "Trail {0}"),
            // Friends
            new LocalizedEntry("friends.code", "Code {0}"),
            new LocalizedEntry("friends.copy", "Copy my code"),
            new LocalizedEntry("friends.copied", "Code copied"),
            new LocalizedEntry("friends.share", "Share profile"),
            new LocalizedEntry("friends.shareSoon", "Profile sharing arrives with online accounts"),
            new LocalizedEntry("friends.placeholder", "Friend code, e.g. AB12CD"),
            new LocalizedEntry("friends.add", "Add"),
            new LocalizedEntry("friends.invalid", "Enter a 6-character friend code"),
            new LocalizedEntry("friends.already", "Already in your list"),
            new LocalizedEntry("friends.isYou", "That is your own code"),
            new LocalizedEntry("friends.added", "Friend added"),
            new LocalizedEntry("friends.pending", "Pending, online soon"),
            new LocalizedEntry("friends.empty", "No friends yet. Share your code!"),
            new LocalizedEntry("friends.invite", "Invite"),
            new LocalizedEntry("friends.notFound", "No player with that code"),
            new LocalizedEntry("friends.offline", "Connect to the internet to add friends"),
            new LocalizedEntry("settings.account", "Account"),
            new LocalizedEntry("settings.guest", "Guest"),
            new LocalizedEntry("settings.offline", "Offline"),
            new LocalizedEntry("settings.deleteAccount", "Delete account"),
            new LocalizedEntry("settings.deleteWarn", "Deletes your account and progress. Tap again."),
            new LocalizedEntry("settings.deleted", "Account deleted"),
            new LocalizedEntry("room.hostLeft", "The host left. Continuing against bots."),
            new LocalizedEntry("room.onlineSoon", "Online rooms are not available in this build"),
            new LocalizedEntry("room.full", "That room is full"),
            new LocalizedEntry("room.notFound", "Room not found"),
            new LocalizedEntry("room.join", "Join room"),
            new LocalizedEntry("room.codePlaceholder", "Room code, e.g. BD-4821"),
            new LocalizedEntry("room.joinBtn", "Join"),
            new LocalizedEntry("room.waitHost", "Waiting for the host to start..."),
            new LocalizedEntry("room.guest", "Guest"),
            new LocalizedEntry("home.adNotReady", "No ad ready yet. Try again in a moment."),
            new LocalizedEntry("shop.offers", "Offers"),
            new LocalizedEntry("shop.premiumPass", "Premium pass"),
            new LocalizedEntry("shop.gemsHint", "Buy gems with Google Play"),
            new LocalizedEntry("shop.purchased", "Purchase complete"),
            new LocalizedEntry("shop.purchaseFailed", "Purchase failed"),
            new LocalizedEntry("shop.ended", "Ended"),
            new LocalizedEntry("shop.spin", "Free spin"),
            new LocalizedEntry("shop.spinSub", "Watch an ad"),
            new LocalizedEntry("shop.spinWon", "You won {0}"),
            new LocalizedEntry("shop.offersHint", "Limited-time bundle and a free spin"),
            new LocalizedEntry("shop.bundleBought", "Bundle bought and equipped"),
            new LocalizedEntry("bundle.starter", "Starter pack"),
            new LocalizedEntry("results.double", "Watch ad: double coins (+{0})"),
            new LocalizedEntry("results.doubled", "Coins doubled! +{0}"),
            new LocalizedEntry("settings.privacy", "Privacy and ads"),
            new LocalizedEntry("settings.privacyBtn", "Open"),
            new LocalizedEntry("tutorial.steer", "Move your finger to steer your rickshaw"),
            new LocalizedEntry("tutorial.boost", "Tap Boost for a dash. It recharges in a few seconds"),
            new LocalizedEntry("tutorial.rewards", "Win coins, then buy skins in the Shop"),
            new LocalizedEntry("settings.fps", "Frame rate"),
            new LocalizedEntry("invite.text", "Join my Party Royale room {0}: {1}"),
            new LocalizedEntry("invite.joining", "Joining room {0}..."),
            // Settings
            new LocalizedEntry("settings.reset", "Reset"),
            new LocalizedEntry("settings.resetLabel", "Reset progress"),
            new LocalizedEntry("settings.tapAgain", "Tap again"),
            new LocalizedEntry("settings.resetWarn", "This clears coins, skins and pass progress."),
            new LocalizedEntry("settings.cleared", "Progress cleared"),
            new LocalizedEntry("settings.on", "On"),
            new LocalizedEntry("settings.off", "Off"),
            new LocalizedEntry("settings.low", "Low"),
            new LocalizedEntry("settings.med", "Med"),
            new LocalizedEntry("settings.high", "High"),
            new LocalizedEntry("settings.english", "English"),
            new LocalizedEntry("settings.bangla", "Bangla"),
            new LocalizedEntry("settings.banglaSoon", "Bangla arrives after font testing"),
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

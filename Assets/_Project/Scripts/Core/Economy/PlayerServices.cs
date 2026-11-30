using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;

namespace PartyRoyale.Core
{
    /// <summary>Player settings (sound, language, quality, sensitivity, FPS). Edit <see cref="Settings"/>, then call <see cref="SaveSettings"/>.</summary>
    public interface ISettingsService
    {
        GameSettingsData Settings { get; }
        void SaveSettings();
        event Action SettingsChanged;
    }

    public enum FriendAddResult { Added, InvalidCode, AlreadyAdded, IsYou, NotFound, Offline }

    public struct FriendEntry
    {
        public string Code;
        public string Name;
        /// <summary>True while offline: the code is stored but not yet resolved to a player.</summary>
        public bool Pending;
    }

    /// <summary>Friend codes and the friend list (offline: pending codes; online: Firestore, Phase 6).</summary>
    public interface IFriendsService
    {
        string MyFriendCode { get; }
        IReadOnlyList<FriendEntry> Friends { get; }
        Task<FriendAddResult> AddFriendAsync(string code);
        event Action FriendsChanged;
    }

    /// <summary>Sign-in state. Guest first; Google/Facebook link the same account so progress follows the player.</summary>
    public interface IAuthService
    {
        bool SignedIn { get; }
        bool IsGuest { get; }
        string UserId { get; }
        Task<bool> SignInGuestAsync();
        /// <summary>Links a Facebook access token (from the Facebook SDK) to the current account.</summary>
        Task<bool> LinkFacebookAsync(string accessToken);
        /// <summary>Links a Google ID token to the current account.</summary>
        Task<bool> LinkGoogleAsync(string idToken);
        /// <summary>Deletes the server data and the account (Play policy).</summary>
        Task<bool> DeleteAccountAsync();
    }

    public static class SeasonClock
    {
        /// <summary>Calendar days from today to the end date (yyyy-MM-dd, local). 0 on the last day, after it, or if the date is invalid.</summary>
        public static int DaysLeft(DateTime now, string endDate)
        {
            if (!DateTime.TryParseExact(endDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
                return 0;
            return Math.Max(0, (end.Date - now.Date).Days);
        }
    }

    /// <summary>Clock in Bangladesh time (UTC+6), the server's day boundary for daily rewards and quests.</summary>
    public sealed class DhakaClock : IClock
    {
        public DateTime Now => DateTime.UtcNow.AddHours(6);
    }
}

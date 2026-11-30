using System;
using System.Collections.Generic;
using System.Globalization;

namespace PartyRoyale.Core
{
    /// <summary>Player settings (sound, language, quality, sensitivity, FPS). Edit <see cref="Settings"/>, then call <see cref="SaveSettings"/>.</summary>
    public interface ISettingsService
    {
        GameSettingsData Settings { get; }
        void SaveSettings();
        event Action SettingsChanged;
    }

    public enum FriendAddResult { Added, InvalidCode, AlreadyAdded, IsYou }

    /// <summary>Friend codes. Offline it only stores codes; Phase 6 resolves them to accounts.</summary>
    public interface IFriendsService
    {
        string MyFriendCode { get; }
        IReadOnlyList<string> FriendCodes { get; }
        FriendAddResult AddFriend(string code);
        event Action FriendsChanged;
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
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Rewarded and interstitial ads. The real implementation is AdMob (test unit ids until release); the
    /// demo implementation (editor, no consent, no network) fakes a short ad so every flow can be tested.
    /// </summary>
    public interface IAdService
    {
        /// <summary>True for the fake ad (no revenue, no real SDK).</summary>
        bool IsDemo { get; }
        bool RewardedReady { get; }
        bool InterstitialReady { get; }
        /// <summary>Shows a rewarded ad. True only if the player watched it to the end and earned the reward.</summary>
        Task<bool> ShowRewardedAsync();
        Task ShowInterstitialAsync();
    }

    /// <summary>Analytics events (Build Guide section 9) plus crash breadcrumbs.</summary>
    public interface IAnalytics
    {
        void Log(string name, params (string key, object value)[] parameters);
        void SetUser(string userId);
    }

    public static class AnalyticsEvents
    {
        public const string MatchStart = "match_start";
        public const string MatchEnd = "match_end";
        public const string RoundEnd = "round_end";
        public const string AdRewarded = "ad_rewarded";
        public const string Purchase = "purchase";
        public const string ShopBuy = "shop_buy";
        public const string QuestClaim = "quest_claim";
        public const string InviteSent = "invite_sent";
        public const string InviteJoined = "invite_joined";
        public const string TutorialStep = "tutorial_step";
    }

    public sealed class NullAnalytics : IAnalytics
    {
        public readonly List<string> Logged = new List<string>();

        public void Log(string name, params (string key, object value)[] parameters)
        {
            var sb = new System.Text.StringBuilder(name);
            foreach (var (k, v) in parameters) sb.Append(' ').Append(k).Append('=').Append(v);
            Logged.Add(sb.ToString());
            UnityEngine.Debug.Log("[PartyRoyale] analytics " + sb);
        }

        public void SetUser(string userId) { }
    }

    public struct IapProductInfo
    {
        public string Id;
        public string Title;
        public string Price;
        public int Gems;
        public bool PremiumPass;
        public bool Available;
    }

    public struct IapResult
    {
        public bool Success;
        public string Message;
        public static IapResult Fail(string message) => new IapResult { Success = false, Message = message };
    }

    /// <summary>Google Play Billing through Unity IAP. Purchases are only granted after the server verified them.</summary>
    public interface IIapService
    {
        bool StoreConnected { get; }
        IReadOnlyList<IapProductInfo> Products { get; }
        event Action ProductsChanged;
        Task<IapResult> PurchaseAsync(string productId);
    }

    /// <summary>Shown when no store is available (editor, sideloaded build without Play): products listed, purchase disabled.</summary>
    public sealed class OfflineIapService : IIapService
    {
        readonly List<IapProductInfo> products = new List<IapProductInfo>();
        public bool StoreConnected => false;
        public IReadOnlyList<IapProductInfo> Products => products;
        public event Action ProductsChanged;

        public OfflineIapService(EconomyConfig config)
        {
            foreach (var p in config.iapProducts)
                products.Add(new IapProductInfo { Id = p.id, Title = p.id, Price = "-", Gems = p.gems, PremiumPass = p.premiumPass, Available = false });
            ProductsChanged?.Invoke();
        }

        public Task<IapResult> PurchaseAsync(string productId) => Task.FromResult(IapResult.Fail("Store unavailable"));
    }
}

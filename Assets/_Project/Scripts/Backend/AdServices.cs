using System;
using System.Threading.Tasks;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Backend
{
    /// <summary>
    /// Google UMP consent (required in the EEA/UK; harmless elsewhere). Ads and analytics start only when
    /// <see cref="ConsentInformation.CanRequestAds"/> is true. The game is for 13+ (not child-directed).
    /// </summary>
    public static class ConsentService
    {
        public static Task<bool> GatherAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
            try
            {
                var request = new ConsentRequestParameters { TagForUnderAgeOfConsent = false };
                ConsentInformation.Update(request, updateError =>
                {
                    if (updateError != null)
                    {
                        Debug.LogWarning("[PartyRoyale] Consent update failed: " + updateError.Message);
                        tcs.TrySetResult(ConsentInformation.CanRequestAds());
                        return;
                    }
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
                    {
                        if (formError != null) Debug.LogWarning("[PartyRoyale] Consent form: " + formError.Message);
                        tcs.TrySetResult(ConsentInformation.CanRequestAds());
                    });
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Consent unavailable: " + e.Message);
                tcs.TrySetResult(false);
            }
            return tcs.Task;
        }

        /// <summary>Settings → Privacy: lets the player change their ad choices.</summary>
        public static void ShowPrivacyOptions()
        {
            try { ConsentForm.ShowPrivacyOptionsForm(e => { if (e != null) Debug.LogWarning("[PartyRoyale] Privacy form: " + e.Message); }); }
            catch (Exception e) { Debug.LogWarning("[PartyRoyale] Privacy options unavailable: " + e.Message); }
        }
    }

    /// <summary>
    /// AdMob rewarded + interstitial ads. Ids come from BackendConfig and default to Google's published TEST
    /// ids; never click real ads while testing (account ban risk).
    /// </summary>
    public sealed class AdMobAdService : IAdService
    {
        readonly BackendConfig cfg;
        RewardedAd rewarded;
        InterstitialAd interstitial;

        public bool IsDemo => false;
        public bool RewardedReady => rewarded != null && rewarded.CanShowAd();
        public bool InterstitialReady => interstitial != null && interstitial.CanShowAd();

        AdMobAdService(BackendConfig config) { cfg = config; }

        /// <summary>Gathers consent, starts the SDK and preloads ads. Returns null if ads cannot be requested.</summary>
        public static async Task<AdMobAdService> CreateAsync(BackendConfig cfg)
        {
            try
            {
                if (!await ConsentService.GatherAsync()) return null;
                MobileAds.RaiseAdEventsOnUnityMainThread = true;
                MobileAds.SetRequestConfiguration(new RequestConfiguration
                {
                    TagForChildDirectedTreatment = TagForChildDirectedTreatment.False,
                    TagForUnderAgeOfConsent = TagForUnderAgeOfConsent.False,
                    MaxAdContentRating = MaxAdContentRating.T,
                });
                var tcs = new TaskCompletionSource<bool>();
                MobileAds.Initialize(_ => tcs.TrySetResult(true));
                await tcs.Task;
                var svc = new AdMobAdService(cfg);
                svc.LoadRewarded();
                svc.LoadInterstitial();
                return svc;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] AdMob unavailable: " + e.Message);
                return null;
            }
        }

        void LoadRewarded()
        {
            RewardedAd.Load(cfg.rewardedUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { Debug.LogWarning("[PartyRoyale] Rewarded load failed: " + error?.GetMessage()); return; }
                rewarded = ad;
            });
        }

        void LoadInterstitial()
        {
            InterstitialAd.Load(cfg.interstitialUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { Debug.LogWarning("[PartyRoyale] Interstitial load failed: " + error?.GetMessage()); return; }
                interstitial = ad;
            });
        }

        public Task<bool> ShowRewardedAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
            if (!RewardedReady) { tcs.SetResult(false); return tcs.Task; }
            var ad = rewarded;
            rewarded = null;
            bool earned = false;
            ad.OnAdFullScreenContentClosed += () => { tcs.TrySetResult(earned); LoadRewarded(); };
            ad.OnAdFullScreenContentFailed += e => { Debug.LogWarning("[PartyRoyale] Rewarded failed: " + e.GetMessage()); tcs.TrySetResult(false); LoadRewarded(); };
            ad.Show(_ => earned = true);
            return tcs.Task;
        }

        public Task ShowInterstitialAsync()
        {
            var tcs = new TaskCompletionSource<bool>();
            if (!InterstitialReady) { tcs.SetResult(false); return tcs.Task; }
            var ad = interstitial;
            interstitial = null;
            ad.OnAdFullScreenContentClosed += () => { tcs.TrySetResult(true); LoadInterstitial(); };
            ad.OnAdFullScreenContentFailed += e => { tcs.TrySetResult(false); LoadInterstitial(); };
            ad.Show();
            return tcs.Task;
        }
    }

    /// <summary>Fake ad for the editor and for devices where AdMob cannot start. A presenter (the UI overlay) runs the countdown.</summary>
    public sealed class DemoAdService : IAdService
    {
        readonly Func<Task<bool>> presenter;
        public DemoAdService(Func<Task<bool>> presenter) { this.presenter = presenter; }

        public bool IsDemo => true;
        public bool RewardedReady => true;
        public bool InterstitialReady => false; // never interrupt demo/test sessions with fake interstitials
        public Task<bool> ShowRewardedAsync() => presenter != null ? presenter() : Task.FromResult(true);
        public Task ShowInterstitialAsync() => Task.CompletedTask;
    }
}

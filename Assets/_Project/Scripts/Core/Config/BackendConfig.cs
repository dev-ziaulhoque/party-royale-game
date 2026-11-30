using UnityEngine;

namespace PartyRoyale.Core
{
    /// <summary>
    /// Online settings. Secrets are NOT stored here: google-services.json (Firebase) and the Photon App ID live
    /// in gitignored files (see docs/PHASE_5.md and docs/PHASE_6.md).
    /// </summary>
    [CreateAssetMenu(menuName = "PartyRoyale/Backend Config", fileName = "BackendConfig")]
    public class BackendConfig : ScriptableObject
    {
        [Header("Firebase")]
        [Tooltip("Turn off to force the offline (local save) services even when Firebase is configured.")]
        public bool firebaseEnabled = true;
        public string functionsRegion = "asia-south1";
        [Tooltip("Editor/dev only: use the local Firebase Emulator Suite.")]
        public bool useEmulator;
        public string emulatorHost = "127.0.0.1";
        [Tooltip("Seconds to wait for Firebase before staying offline.")]
        public float startupTimeout = 8f;

        [Header("AdMob (Google TEST ids until release; replace in AdMob console ids before publishing)")]
        public string admobAppIdAndroid = "ca-app-pub-3940256099942544~3347511713";
        public string rewardedUnitId = "ca-app-pub-3940256099942544/5224354917";
        public string interstitialUnitId = "ca-app-pub-3940256099942544/1033173712";

        [Header("Invites (Android App Links)")]
        [Tooltip("Your domain, e.g. your-project.web.app (Firebase Hosting works). Must host /.well-known/assetlinks.json.")]
        public string inviteDomain = "YOUR_PROJECT.web.app";
        [Tooltip("Path prefix of room links: https://<domain>/j/<ROOM_CODE>")]
        public string invitePath = "/j/";
    }
}

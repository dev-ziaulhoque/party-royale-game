using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.AppCheck;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Functions;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Backend
{
    /// <summary>
    /// Starts Firebase if it is configured. Without google-services.json (Android) /
    /// google-services-desktop.json (editor) it returns null and the game stays on the offline services.
    /// App Check: Play Integrity on Android devices, the debug provider elsewhere (register its token in the
    /// Firebase console to call functions from the editor).
    /// </summary>
    public static class FirebaseBoot
    {
        /// <summary>Resources marker written by the editor when google-services.json exists (see FirebaseConfigMarker).</summary>
        public const string ConfiguredMarker = "firebase_configured";
        public static FirebaseApp App { get; private set; }

        public static async Task<FirebaseApp> TryInitAsync(BackendConfig cfg)
        {
            if (App != null) return App;
            if (cfg == null || !cfg.firebaseEnabled) return null;
            // Skip quietly (no error logs) unless a Firebase config file was present at build/editor time.
            if (Resources.Load<TextAsset>(ConfiguredMarker) == null) return null;
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                FirebaseAppCheck.SetAppCheckProviderFactory(PlayIntegrityProviderFactory.Instance);
#else
                FirebaseAppCheck.SetAppCheckProviderFactory(DebugAppCheckProviderFactory.Instance);
#endif
                var status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (status != DependencyStatus.Available)
                {
                    Debug.LogWarning("[PartyRoyale] Firebase dependencies unavailable: " + status);
                    return null;
                }
                var app = FirebaseApp.DefaultInstance; // throws when the Firebase config file is missing
                if (app == null || string.IsNullOrEmpty(app.Options?.ProjectId)) return null;
                if (cfg.useEmulator)
                {
                    FirebaseAuth.DefaultInstance.UseEmulator(cfg.emulatorHost, 9099);
                    FirebaseFunctions.GetInstance(cfg.functionsRegion).UseFunctionsEmulator($"http://{cfg.emulatorHost}:5001");
                    var fs = FirebaseFirestore.DefaultInstance;
                    fs.Settings.Host = $"{cfg.emulatorHost}:8080";
                    fs.Settings.SslEnabled = false;
                }
                App = app;
                Debug.Log("[PartyRoyale] Firebase ready: " + app.Options.ProjectId);
                return app;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Firebase not configured, staying offline: " + e.Message);
                return null;
            }
        }
    }
}

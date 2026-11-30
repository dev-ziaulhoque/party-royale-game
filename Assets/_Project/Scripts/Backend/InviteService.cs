using System;
using System.Threading;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Backend
{
    /// <summary>
    /// Room invites (Build Guide section 8):
    /// - link https://&lt;inviteDomain&gt;/j/&lt;ROOM_CODE&gt;, shared through the Android share sheet (optionally aimed at
    ///   Messenger / WhatsApp / Facebook when installed);
    /// - incoming Android App Links (Application.deepLinkActivated / absoluteURL) raise <see cref="RoomCodeReceived"/>;
    /// - first launch after install reads the Play Install Referrer ("room=BD-1234") for deferred deep links.
    /// No third-party plugin: Android intents and the Install Referrer library are called through JNI.
    /// </summary>
    public sealed class InviteService
    {
        public const string Facebook = "com.facebook.katana";
        public const string Messenger = "com.facebook.orca";
        public const string WhatsApp = "com.whatsapp";
        const string ReferrerHandledKey = "pr_referrer_handled";

        readonly BackendConfig cfg;
        SynchronizationContext main;

        public event Action<string> RoomCodeReceived;

        public InviteService(BackendConfig config) { cfg = config; }

        public string LinkFor(string roomCode) => $"https://{cfg.inviteDomain}{cfg.invitePath}{roomCode}";

        public void Init()
        {
            main = SynchronizationContext.Current;
            Application.deepLinkActivated += OnLink;
            if (!string.IsNullOrEmpty(Application.absoluteURL)) OnLink(Application.absoluteURL);
            CheckInstallReferrer();
        }

        /// <summary>Room code from an invite URL, or null.</summary>
        public static string ParseRoomCode(string url, string pathPrefix = "/j/")
        {
            if (string.IsNullOrEmpty(url)) return null;
            int i = url.IndexOf(pathPrefix, StringComparison.OrdinalIgnoreCase);
            string tail = i >= 0 ? url.Substring(i + pathPrefix.Length) : url;
            int cut = tail.IndexOfAny(new[] { '?', '#', '/', '&' });
            if (cut >= 0) tail = tail.Substring(0, cut);
            string code = RoomCode.Normalize(Uri.UnescapeDataString(tail));
            return RoomCode.IsValid(code) ? code : null;
        }

        /// <summary>Room code from a Play Install Referrer string such as "room=BD-1234&amp;utm_source=invite".</summary>
        public static string ParseReferrer(string referrer)
        {
            if (string.IsNullOrEmpty(referrer)) return null;
            foreach (var part in Uri.UnescapeDataString(referrer).Split('&'))
            {
                var kv = part.Split('=');
                if (kv.Length == 2 && kv[0].Trim() == "room")
                {
                    string code = RoomCode.Normalize(kv[1]);
                    if (RoomCode.IsValid(code)) return code;
                }
            }
            return null;
        }

        void OnLink(string url)
        {
            string code = ParseRoomCode(url, cfg.invitePath);
            Debug.Log($"[PartyRoyale] Deep link {url} → room {code ?? "(none)"}");
            if (code != null) RoomCodeReceived?.Invoke(code);
        }

        /// <summary>Opens the share sheet with the invite text. <paramref name="targetPackage"/> picks an app if installed.</summary>
        public void Share(string text, string targetPackage = null)
        {
            Debug.Log("[PartyRoyale] Share: " + text);
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND");
                intent.Call<AndroidJavaObject>("setType", "text/plain");
                intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                if (!string.IsNullOrEmpty(targetPackage) && IsInstalled(activity, targetPackage))
                {
                    intent.Call<AndroidJavaObject>("setPackage", targetPackage);
                    activity.Call("startActivity", intent);
                    return;
                }
                using var chooserClass = new AndroidJavaClass("android.content.Intent");
                using var chooser = chooserClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Invite");
                activity.Call("startActivity", chooser);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Share failed: " + e.Message);
                GUIUtility.systemCopyBuffer = text;
            }
#else
            GUIUtility.systemCopyBuffer = text;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static bool IsInstalled(AndroidJavaObject activity, string package)
        {
            try
            {
                using var pm = activity.Call<AndroidJavaObject>("getPackageManager");
                using var info = pm.Call<AndroidJavaObject>("getPackageInfo", package, 0);
                return info != null;
            }
            catch (Exception) { return false; }
        }
#endif

        void CheckInstallReferrer()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (PlayerPrefs.GetInt(ReferrerHandledKey, 0) == 1) return;
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var builderClass = new AndroidJavaClass("com.android.installreferrer.api.InstallReferrerClient");
                var builder = builderClass.CallStatic<AndroidJavaObject>("newBuilder", activity);
                var client = builder.Call<AndroidJavaObject>("build");
                client.Call("startConnection", new ReferrerListener(client, this));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Install referrer unavailable: " + e.Message);
            }
#endif
        }

        void OnReferrer(string referrer)
        {
            void Handle()
            {
                PlayerPrefs.SetInt(ReferrerHandledKey, 1);
                PlayerPrefs.Save();
                string code = ParseReferrer(referrer);
                Debug.Log($"[PartyRoyale] Install referrer '{referrer}' → room {code ?? "(none)"}");
                if (code != null) RoomCodeReceived?.Invoke(code);
            }
            if (main != null) main.Post(_ => Handle(), null); else Handle();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        sealed class ReferrerListener : AndroidJavaProxy
        {
            readonly AndroidJavaObject client;
            readonly InviteService owner;

            public ReferrerListener(AndroidJavaObject client, InviteService owner)
                : base("com.android.installreferrer.api.InstallReferrerStateListener")
            {
                this.client = client;
                this.owner = owner;
            }

            // InstallReferrerClient.InstallReferrerResponse.OK == 0
            void onInstallReferrerSetupFinished(int responseCode)
            {
                try
                {
                    if (responseCode == 0)
                    {
                        using var details = client.Call<AndroidJavaObject>("getInstallReferrer");
                        owner.OnReferrer(details.Call<string>("getInstallReferrer"));
                    }
                    client.Call("endConnection");
                }
                catch (Exception e) { Debug.LogWarning("[PartyRoyale] Install referrer read failed: " + e.Message); }
            }

            void onInstallReferrerServiceDisconnected() { }
        }
#endif
    }
}

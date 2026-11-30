using System;
using System.Reflection;
using PartyRoyale.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Copies the AdMob app id from BackendConfig into the Google Mobile Ads settings asset before every build
    /// (the plugin refuses to build without one). Default = Google's TEST app id.
    /// </summary>
    public class AdMobSetup : IPreprocessBuildWithReport
    {
        public int callbackOrder => -50;

        public void OnPreprocessBuild(BuildReport report) => Apply();

        [MenuItem("PartyRoyale/Build/Apply AdMob App Id")]
        public static void Apply()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<BackendConfig>(ConfigAssetBuilder.Folder + "/BackendConfig.asset");
            string appId = cfg != null ? cfg.admobAppIdAndroid : "ca-app-pub-3940256099942544~3347511713";
            var type = Type.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings, GoogleMobileAds.Editor");
            if (type == null) { Debug.LogWarning("[PartyRoyale] GoogleMobileAdsSettings type not found"); return; }
            var settings = type.GetMethod("LoadInstance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                ?.Invoke(null, null) as UnityEngine.Object;
            if (settings == null) return;
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("adMobAndroidAppId");
            if (prop != null && prop.stringValue != appId)
            {
                prop.stringValue = appId;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[PartyRoyale] AdMob app id set: " + appId);
        }
    }
}

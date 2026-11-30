using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Applies Android Player Settings from code so the project is reproducible.
    /// Menu: PartyRoyale/Build/Apply Player Settings. Also run by BuildTools before every build.
    /// </summary>
    public static class ProjectSetup
    {
        // Placeholders: replace before release (see docs/PHASE_0.md).
        public const string CompanyName = "YourCompany";
        public const string ProductName = "Party Royale";
        public const string ApplicationId = "com.yourcompany.partyroyale";

        // Unity 6.3 supports Android 7.1 (API 25) and above.
        public const int MinApiLevel = 25;
        // Google Play: new apps and updates must target API 36 (Android 16) since 2026-08-31.
        public const int TargetApiLevel = 36;

        [MenuItem("PartyRoyale/Build/Apply Player Settings")]
        public static void Apply()
        {
            var android = NamedBuildTarget.Android;

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(android, ApplicationId);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)MinApiLevel;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApiLevel;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; // smaller, better quality on modern GPUs

            AssetDatabase.SaveAssets();
            Debug.Log($"[PartyRoyale] Player Settings applied: {ApplicationId}, portrait, IL2CPP, ARM64, minSdk {MinApiLevel}, targetSdk {TargetApiLevel}");
        }
    }
}

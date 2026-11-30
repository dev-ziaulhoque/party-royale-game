using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Keeps Assets/_Project/Resources/firebase_configured.txt in sync with the presence of a Firebase config
    /// file (Assets/google-services.json or StreamingAssets/google-services-desktop.json). Without the file the
    /// game never touches Firebase and stays offline without error logs.
    /// </summary>
    [InitializeOnLoad]
    public class FirebaseConfigMarker : IPreprocessBuildWithReport
    {
        const string Marker = "Assets/_Project/Resources/firebase_configured.txt";
        public int callbackOrder => -100;

        static FirebaseConfigMarker() => EditorApplication.delayCall += Sync;

        public void OnPreprocessBuild(BuildReport report) => Sync();

        static bool ConfigPresent() =>
            File.Exists("Assets/google-services.json") || File.Exists("Assets/StreamingAssets/google-services-desktop.json");

        public static void Sync()
        {
            bool present = ConfigPresent();
            if (present && !File.Exists(Marker))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Marker));
                File.WriteAllText(Marker, "1");
                AssetDatabase.ImportAsset(Marker);
            }
            else if (!present && File.Exists(Marker))
            {
                AssetDatabase.DeleteAsset(Marker);
            }
        }
    }
}

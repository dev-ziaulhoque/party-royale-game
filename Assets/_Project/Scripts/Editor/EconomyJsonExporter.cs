using System.IO;
using PartyRoyale.Core;
using UnityEditor;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Writes EconomyConfig.asset to backend/functions/src/economy.json so the Cloud Functions use exactly the
    /// client's numbers. Run after changing the economy, then rebuild/redeploy functions.
    /// Batchmode: -executeMethod PartyRoyale.Editor.EconomyJsonExporter.Export
    /// </summary>
    public static class EconomyJsonExporter
    {
        public const string OutPath = "backend/functions/src/economy.json";

        [MenuItem("PartyRoyale/Build/Export Economy JSON")]
        public static void Export()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EconomyConfig>(ConfigAssetBuilder.Folder + "/EconomyConfig.asset");
            if (cfg == null) { Debug.LogError("[PartyRoyale] EconomyConfig.asset missing"); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(OutPath));
            File.WriteAllText(OutPath, JsonUtility.ToJson(cfg, true) + "\n");
            Debug.Log("[PartyRoyale] Wrote " + OutPath);
        }
    }
}

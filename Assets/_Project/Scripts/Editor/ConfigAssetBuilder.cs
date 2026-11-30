using PartyRoyale.Core;
using UnityEditor;
using UnityEngine;

namespace PartyRoyale.Editor
{
    /// <summary>
    /// Creates the config assets under Assets/_Project/Config with prototype defaults.
    /// Existing assets are left untouched so tuned values are never overwritten.
    /// Batchmode: -executeMethod PartyRoyale.Editor.ConfigAssetBuilder.CreateDefaults
    /// </summary>
    public static class ConfigAssetBuilder
    {
        public const string Folder = "Assets/_Project/Config";

        [MenuItem("PartyRoyale/Build/Create Default Configs")]
        public static void CreateDefaults()
        {
            var economy = GetOrCreate<EconomyConfig>("EconomyConfig");
            var scoring = GetOrCreate<ScoringConfig>("ScoringConfig");
            var match = GetOrCreate<MatchConfig>("MatchConfig");
            var localization = GetOrCreate<LocalizationTable>("LocalizationTable");
            var arena = GetOrCreate<ArenaConfig>("ArenaConfig");
            var race = GetOrCreate<RaceConfig>("RaceConfig");
            var bazar = GetOrCreate<BazarConfig>("BazarConfig");
            GetOrCreate<BackendConfig>("BackendConfig");

            // New string keys added in code are merged into the existing table (existing text untouched).
            var defaults = ScriptableObject.CreateInstance<LocalizationTable>();
            int added = localization.MergeMissing(defaults);
            Object.DestroyImmediate(defaults);
            if (added > 0)
            {
                EditorUtility.SetDirty(localization);
                Debug.Log($"[PartyRoyale] Added {added} new localization keys");
            }

            var all = GetOrCreate<GameConfigs>("GameConfigs");
            all.economy = economy;
            all.scoring = scoring;
            all.match = match;
            all.localization = localization;
            all.arena = arena;
            all.race = race;
            all.bazar = bazar;
            EditorUtility.SetDirty(all);

            AssetDatabase.SaveAssets();
            Debug.Log("[PartyRoyale] Config assets ready in " + Folder);
        }

        static T GetOrCreate<T>(string name) where T : ScriptableObject
        {
            string path = $"{Folder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log("[PartyRoyale] Created " + path);
            return asset;
        }
    }
}

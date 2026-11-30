using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.RemoteConfig;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.Backend
{
    /// <summary>
    /// Remote Config tuning without a new build (Build Guide sections 4-5). Each key holds partial JSON that is
    /// overwritten onto the runtime copy of a config, e.g. key "economy_json" = {"adRewardCoins":60}.
    /// Keys: economy_json, scoring_json, arena_json, race_json, bazar_json, match_json.
    /// Only runtime clones are changed (never the project's asset files).
    /// </summary>
    public static class RemoteConfigOverrides
    {
        public static async Task<int> FetchAndApplyAsync(GameConfigs runtimeConfigs)
        {
            try
            {
                var rc = FirebaseRemoteConfig.DefaultInstance;
                await rc.SetDefaultsAsync(new Dictionary<string, object>
                {
                    { "economy_json", "" }, { "scoring_json", "" }, { "arena_json", "" },
                    { "race_json", "" }, { "bazar_json", "" }, { "match_json", "" },
                });
                await rc.FetchAndActivateAsync();
                int applied = 0;
                applied += Apply(rc, "economy_json", runtimeConfigs.economy);
                applied += Apply(rc, "scoring_json", runtimeConfigs.scoring);
                applied += Apply(rc, "arena_json", runtimeConfigs.arena);
                applied += Apply(rc, "race_json", runtimeConfigs.race);
                applied += Apply(rc, "bazar_json", runtimeConfigs.bazar);
                applied += Apply(rc, "match_json", runtimeConfigs.match);
                if (applied > 0) Debug.Log($"[PartyRoyale] Remote Config applied {applied} override(s)");
                return applied;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PartyRoyale] Remote Config unavailable: " + e.Message);
                return 0;
            }
        }

        static int Apply(FirebaseRemoteConfig rc, string key, ScriptableObject target)
        {
            if (target == null) return 0;
            string json = rc.GetValue(key).StringValue;
            if (string.IsNullOrWhiteSpace(json)) return 0;
            try
            {
                JsonUtility.FromJsonOverwrite(json, target);
                return 1;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[PartyRoyale] Bad Remote Config {key}: {e.Message}");
                return 0;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace PartyRoyale.Core
{
    public interface ILocalization
    {
        Language Language { get; }
        event Action Changed;
        void SetLanguage(Language language);
        /// <summary>Text for a key in the current language; the key itself if missing (prototype behaviour).</summary>
        string Get(string key);
    }

    public sealed class Localization : ILocalization
    {
        /// <summary>Flip only after Bangla rendering is verified on device (Phase 8).</summary>
        public const bool BanglaEnabled = false;

        readonly Dictionary<string, string> english = new Dictionary<string, string>();

        public Language Language { get; private set; } = Language.English;
        public event Action Changed;

        public Localization(LocalizationTable table)
        {
            if (table == null) throw new ArgumentNullException(nameof(table));
            foreach (var e in table.entries)
                if (!string.IsNullOrEmpty(e.key)) english[e.key] = e.english;
        }

        public void SetLanguage(Language language)
        {
            if (language == Language) return;
            Language = language;
            Changed?.Invoke();
        }

        public string Get(string key)
        {
            // Until Bangla is enabled every language resolves to English.
            return key != null && english.TryGetValue(key, out var s) ? s : key;
        }

        public static string MiniGameKey(MiniGameId id) => "game." + id.ToString().ToLowerInvariant();
    }
}

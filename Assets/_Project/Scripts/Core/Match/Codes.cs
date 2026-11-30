using System;
using System.Text.RegularExpressions;

namespace PartyRoyale.Core
{
    /// <summary>Room codes like "BD-4821" (prototype: 'BD-' + 1000..9999).</summary>
    public static class RoomCode
    {
        static readonly Regex Pattern = new Regex("^[A-Z]{2}-[0-9]{4}$");

        public static string Generate(Random rng, string prefix = "BD-") => prefix + rng.Next(1000, 10000);

        public static string Normalize(string input) => (input ?? string.Empty).Trim().ToUpperInvariant();

        public static bool IsValid(string code) => code != null && Pattern.IsMatch(code);
    }

    /// <summary>Friend codes: 6 characters A-Z/0-9 (prototype add-friend validation).</summary>
    public static class FriendCode
    {
        public const int Length = 6;
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        static readonly Regex Pattern = new Regex("^[A-Z0-9]{6}$");

        public static string Normalize(string input) => (input ?? string.Empty).Trim().ToUpperInvariant();

        public static bool IsValid(string code) => code != null && Pattern.IsMatch(code);

        public static string Generate(Random rng)
        {
            var chars = new char[Length];
            for (int i = 0; i < Length; i++) chars[i] = Alphabet[rng.Next(Alphabet.Length)];
            return new string(chars);
        }
    }
}

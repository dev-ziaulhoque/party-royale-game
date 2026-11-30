namespace PartyRoyale.Core
{
    /// <summary>Sound effects of the game (Build Guide section 11). Played by <c>SfxPlayer</c>; clips are synthesized.</summary>
    public enum SfxId { Click, Countdown, Go, Boost, Collect, Hit, Fall, FallLocal, Win, Lose, Coin }

    /// <summary>Synth parameters per effect (prototype beep(freq, duration, type)).</summary>
    public static class SfxDefs
    {
        public enum Wave { Square, Saw, Sine }
        public struct Def { public float Freq, Duration; public Wave Wave; public float Volume; }

        public static Def Of(SfxId id)
        {
            switch (id)
            {
                case SfxId.Click: return new Def { Freq = 600, Duration = 0.05f, Wave = Wave.Sine, Volume = 0.5f };
                case SfxId.Countdown: return new Def { Freq = 440, Duration = 0.12f, Wave = Wave.Square, Volume = 0.35f };
                case SfxId.Go: return new Def { Freq = 880, Duration = 0.12f, Wave = Wave.Square, Volume = 0.35f };
                case SfxId.Boost: return new Def { Freq = 700, Duration = 0.10f, Wave = Wave.Square, Volume = 0.35f };
                case SfxId.Collect: return new Def { Freq = 880, Duration = 0.08f, Wave = Wave.Square, Volume = 0.35f };
                case SfxId.Hit: return new Def { Freq = 180, Duration = 0.15f, Wave = Wave.Saw, Volume = 0.4f };
                case SfxId.Fall: return new Def { Freq = 220, Duration = 0.20f, Wave = Wave.Saw, Volume = 0.3f };
                case SfxId.FallLocal: return new Def { Freq = 140, Duration = 0.20f, Wave = Wave.Saw, Volume = 0.45f };
                case SfxId.Win: return new Def { Freq = 880, Duration = 0.30f, Wave = Wave.Square, Volume = 0.4f };
                case SfxId.Lose: return new Def { Freq = 330, Duration = 0.30f, Wave = Wave.Square, Volume = 0.4f };
                default: return new Def { Freq = 740, Duration = 0.15f, Wave = Wave.Square, Volume = 0.4f }; // Coin
            }
        }
    }
}

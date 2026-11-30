using System;
using PartyRoyale.Core;
using PartyRoyale.Players;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Player settings and shared scene objects every mini-game needs.</summary>
    public struct MiniGameOptions
    {
        /// <summary>Steering sensitivity 1..10.</summary>
        public int Sensitivity;
        public QualityTier Quality;
        public bool TrailEnabled;
        public Color TrailColor;
        public ILocalization Localization;
        /// <summary>Team ring colours (team modes).</summary>
        public string[] TeamColors;

        public static MiniGameOptions Default => new MiniGameOptions
        {
            Sensitivity = 5,
            Quality = QualityTier.High,
            TeamColors = new[] { "#2F7DE1", "#E8452C", "#14A37F", "#F5B82E" },
        };
    }

    /// <summary>
    /// Base for every mini-game view/controller (Arena, Race, Bazar). The rules live in a plain C# sim in Core;
    /// the MiniGame runs it, reads input and draws it. Lifecycle used by MatchController:
    /// Begin (set up and draw, not moving) → Play (simulate) → Finished event → Stop.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        [Header("Shared scene objects")]
        public PlayerController localController;
        public ParticlePool particles;
        public float pixelsPerUnit = 50f;
        [Tooltip("Like the prototype's dt cap of 0.05 s: at most this many ticks per rendered frame.")]
        public int maxTicksPerFrame = 3;

        /// <summary>Localization key of the mini-game name.</summary>
        public abstract string Title { get; }
        /// <summary>Localization key of the one-line intro tip.</summary>
        public abstract string Tip { get; }
        public abstract float MaxTime { get; }
        public abstract float Elapsed { get; }
        public float Remaining => Mathf.Max(0f, MaxTime - Elapsed);

        public MiniGameOptions Options { get; set; } = MiniGameOptions.Default;

        /// <summary>True while simulating (between Play and the round ending or Stop).</summary>
        public bool IsRunning { get; protected set; }

        /// <summary>Raised once when the round ends.</summary>
        public event Action<MiniGame> Finished;

        /// <summary>Sets up a round for these seats and draws it; does not start moving until <see cref="Play"/>.</summary>
        public abstract void Begin(PlayerInfo[] players, int seed);
        public virtual void Play() => IsRunning = true;
        public abstract bool IsDone();
        /// <summary>Player indices, best to worst.</summary>
        public abstract int[] Standings();

        /// <summary>HUD stat as a localization key with up to two numbers (formatted only when they change).</summary>
        public abstract void GetStat(out string key, out int a, out int b);
        /// <summary>0 = boost ready, 1 = just used.</summary>
        public abstract float BoostCooldown01 { get; }
        /// <summary>Boost for the local player. Returns true if it fired.</summary>
        public abstract bool Boost();
        /// <summary>Stops simulation and hides transient objects.</summary>
        public virtual void Stop() => IsRunning = false;
        /// <summary>Good items the player collected this round (Bazar); 0 elsewhere. Feeds the item quest.</summary>
        public virtual int ItemsCollectedBy(int player) => 0;

        protected int LocalIndex { get; private set; } = -1;

        protected void FindLocal(PlayerInfo[] players)
        {
            LocalIndex = -1;
            for (int i = 0; i < players.Length; i++)
                if (players[i].IsLocal) { LocalIndex = i; break; }
        }

        protected static bool IsTeamMode(PlayerInfo[] players)
        {
            for (int i = 1; i < players.Length; i++)
                if (players[i].Team == players[i - 1].Team) return true;
            return false;
        }

        /// <summary>Runs <paramref name="step"/> at 60 Hz from frame time, capped per frame. Returns ticks run.</summary>
        protected int RunTicks(ref float accumulator, Func<bool> step)
        {
            const float dt = 1f / 60f;
            accumulator += Mathf.Min(Time.deltaTime, maxTicksPerFrame * dt);
            int ticks = 0;
            while (accumulator >= dt && ticks < maxTicksPerFrame)
            {
                accumulator -= dt;
                ticks++;
                if (step())
                {
                    accumulator = 0f;
                    break;
                }
            }
            return ticks;
        }

        protected void RaiseFinished() => Finished?.Invoke(this);

        protected static Color ParseColor(string hex, Color fallback) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;
    }
}

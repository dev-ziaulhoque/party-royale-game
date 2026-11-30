using System;
using PartyRoyale.Core;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>
    /// Base for every mini-game view/controller (Arena, Race, Bazar). The rules live in a plain C# sim in Core;
    /// the MiniGame runs it, reads input and draws it. The match flow (Phase 3) drives it through this API.
    /// </summary>
    public abstract class MiniGame : MonoBehaviour
    {
        /// <summary>Localization key of the mini-game name.</summary>
        public abstract string Title { get; }
        /// <summary>Localization key of the one-line intro tip.</summary>
        public abstract string Tip { get; }
        public abstract float MaxTime { get; }
        public abstract float Elapsed { get; }
        public float Remaining => Mathf.Max(0f, MaxTime - Elapsed);

        /// <summary>True between Begin and the round ending (or Stop).</summary>
        public bool IsRunning { get; protected set; }

        /// <summary>Raised once when the round ends.</summary>
        public event Action<MiniGame> Finished;

        /// <summary>Sets up a round for these seats. Seat 0 is not assumed to be local; see PlayerInfo.IsLocal.</summary>
        public abstract void Begin(PlayerInfo[] players, int seed);
        public abstract bool IsDone();
        /// <summary>Player indices, best to worst.</summary>
        public abstract int[] Standings();

        /// <summary>HUD stat as a localization key with up to two numbers (formatted only when they change).</summary>
        public abstract void GetStat(out string key, out int a, out int b);
        /// <summary>0 = boost ready, 1 = just used.</summary>
        public abstract float BoostCooldown01 { get; }
        /// <summary>Boost for the local player. Returns true if it fired.</summary>
        public abstract bool Boost();
        /// <summary>Stops simulation and hides round objects.</summary>
        public abstract void Stop();

        protected void RaiseFinished() => Finished?.Invoke(this);
    }
}

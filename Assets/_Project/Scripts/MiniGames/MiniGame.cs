using System;
using PartyRoyale.Core;
using PartyRoyale.Players;
using UnityEngine;

namespace PartyRoyale.MiniGames
{
    /// <summary>Offline: simulate locally. Host: simulate and publish state. Client: only display imported state.</summary>
    public enum NetRole { Offline, Host, Client }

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

        // ---------- networking (host-authoritative state sync) ----------
        public NetRole Role { get; set; } = NetRole.Offline;
        /// <summary>The simulation as a net-syncable object (null before Begin).</summary>
        public abstract INetSim NetSim { get; }
        /// <summary>Host: raised every <see cref="StateEveryTicks"/> ticks with the exported state.</summary>
        public Action<float[], int> StateReady;
        public int StateEveryTicks = 2;

        float[] netBuf, pendingBuf;
        bool netPending, clientBoost;
        int netTick;
        SeatInput[] remote;

        /// <summary>Client: latest state from the host; applied on the next frame.</summary>
        public void ReceiveState(float[] src)
        {
            var sim = NetSim;
            if (sim == null || src.Length != sim.StateSize) return;
            if (pendingBuf == null || pendingBuf.Length != src.Length) pendingBuf = new float[src.Length];
            Array.Copy(src, pendingBuf, src.Length);
            netPending = true;
        }

        /// <summary>Client: imports the pending state. Returns true if the sim changed (its events are valid).</summary>
        protected bool PullState()
        {
            if (!netPending || NetSim == null) return false;
            netPending = false;
            NetSim.ImportState(pendingBuf);
            return true;
        }

        /// <summary>Host: call after each sim step.</summary>
        protected void PublishState()
        {
            if (Role != NetRole.Host || StateReady == null || NetSim == null) return;
            if (++netTick % Mathf.Max(1, StateEveryTicks) != 0) return;
            var sim = NetSim;
            if (netBuf == null || netBuf.Length != sim.StateSize) netBuf = new float[sim.StateSize];
            sim.ExportState(netBuf);
            StateReady(netBuf, netBuf.Length);
        }

        /// <summary>Host: latest input of a remote human seat.</summary>
        public void SetRemoteInput(int seat, SeatInput input)
        {
            if (remote == null || seat >= remote.Length) Array.Resize(ref remote, Mathf.Max(8, seat + 1));
            bool boost = remote[seat].Boost || input.Boost; // a boost press is never lost between frames
            remote[seat] = input;
            remote[seat].Boost = boost;
        }

        /// <summary>Host: feeds stored remote inputs to the sim once per frame.</summary>
        protected void ApplyRemoteInputs()
        {
            var sim = NetSim;
            if (remote == null || sim == null) return;
            for (int i = 0; i < remote.Length; i++)
            {
                if (!remote[i].HasTarget && !remote[i].Boost) continue;
                sim.ApplyInput(i, remote[i], Options.Sensitivity);
                remote[i].Boost = false;
            }
        }

        /// <summary>Client: a Boost press waiting to be sent to the host.</summary>
        public bool ConsumeClientBoost() { bool b = clientBoost; clientBoost = false; return b; }
        protected void QueueClientBoost() => clientBoost = true;
        protected void ResetNet() { netPending = false; clientBoost = false; netTick = 0; remote = null; }

        /// <summary>True while simulating (between Play and the round ending or Stop).</summary>
        public bool IsRunning { get; protected set; }

        /// <summary>Raised once when the round ends.</summary>
        public event Action<MiniGame> Finished;

        /// <summary>Sets up a round for these seats and draws it; does not start moving until <see cref="Play"/>.</summary>
        public abstract void Begin(PlayerInfo[] players, int seed);
        /// <summary>Hands one seat to the bot brain (disconnect takeover). Host only.</summary>
        public void SetSeatBot(int seat) { if (NetSim != null) NetSim.SetBot(seat, true); }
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
